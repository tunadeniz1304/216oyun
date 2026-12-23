"""House Edge nöbeti: çalıştıran kişi çevrimiçi sayılır, hazır işler çevrimiçi olana gider.

  python Tools/nobet.py                 nöbete gir: izle, elin boşsa sıradaki işi al (Ctrl+C ile çık)
  python Tools/nobet.py --olayda-cik    aynısı, ilk olayda kapanır (arka planda çalıştıran ajanlar için)
  python Tools/nobet.py --izle          yalnız izle, iş alma
  python Tools/nobet.py durum           kim çevrimiçi, hangi iş kimde, sırada ne var
  python Tools/nobet.py al 326          bu işi al
  python Tools/nobet.py birak 326       işi bırak, başkası alabilsin

--deneme eklenirse GitHub'a hiçbir şey yazılmaz. Gerekenler: Python 3.8+ ve giriş yapılmış GitHub CLI (gh auth login).

Nasıl çalışır:
- Herkesin nöbet issue'sunda tek yorumu var, betik onu 5 dakikada bir yeniler. 12 dakika yenilenmezse kişi çevrimdışıdır.
- Uzaktaki `is-NN-...` dalı işin sahibini gösterir. Dalı GitHub'da ilk açan işi alır, iki kişi aynı işi alamaz.
- Sahibi çevrimdışı görünen işe önce haber yazılır, 15 dakika ses çıkmazsa alınır.
"""
import argparse
import datetime as dt
import json
import os
import re
import socket
import subprocess
import sys
import time

REPO = "tunadeniz1304/216oyun"
NOBET = 368  # nöbet issue'sunun numarası
MARK = "<!-- nobet -->"
ASK = "<!-- nobet:haber -->"
TEAM = {"OWNER", "MEMBER", "COLLABORATOR"}  # depo herkese açık: yalnız ekibin yorumu sayılır
EVENTS = {"labeled", "unlabeled", "assigned", "unassigned", "closed", "reopened", "merged", "renamed", "review_requested"}
ONLINE = dt.timedelta(minutes=12)
BEAT = dt.timedelta(minutes=5)
GRACE = dt.timedelta(minutes=15)
STALE = dt.timedelta(hours=2)
PERIOD = 90
PORT = 47216  # bir bilgisayarda tek nöbet


class GhError(RuntimeError):
    pass


def gh(path, method="GET", body=None):
    cmd = ["gh", "api", path, "-X", method] + (["--input", "-"] if body is not None else [])
    try:
        r = subprocess.run(cmd, input=None if body is None else json.dumps(body).encode(), capture_output=True, timeout=60)
    except subprocess.TimeoutExpired:
        raise GhError("GitHub 60 saniyede yanıt vermedi")
    if r.returncode:
        raise GhError((r.stderr or r.stdout).decode("utf-8", "replace").strip()[:300])
    return json.loads(r.stdout.decode("utf-8")) if r.stdout.strip() else None


def pages(path):
    out, n = [], 1
    while True:
        part = gh(f"{path}{'&' if '?' in path else '?'}per_page=100&page={n}")
        out += part
        if len(part) < 100:
            return out
        n += 1


def when(text):
    return dt.datetime.strptime(text, "%Y-%m-%dT%H:%M:%SZ").replace(tzinfo=dt.timezone.utc)


def stamp(d):
    return d.strftime("%Y-%m-%dT%H:%M:%SZ")


def now():
    return dt.datetime.now(dt.timezone.utc)


# ---- Hesap: GitHub'a dokunmaz, nobet_test.py dener

class Job:
    def __init__(self, number, no, title, owners, deps):
        self.number, self.no, self.title, self.owners, self.deps = number, no, title, owners, deps
        self.branch = None  # uzaktaki dal
        self.empty = False  # dalda main'den fazla commit yok (yalnız sahibi uzun süredir yoksa bakılır)

    @property
    def owner(self):
        return self.owners[0] if self.owners else None


def parse_job(issue):
    """`[20] Hedefler` başlıklı, `Önce bitmeli` satırlı issue. İş değilse ya da ekipten biri açmadıysa None."""
    m = re.match(r"\[(\d+)\]\s*(.+)", issue["title"])
    if not m or "pull_request" in issue or issue["author_association"] not in TEAM:
        return None
    dep = re.search(r"Önce bitmeli:\*\*(.*?)(?:\n\s*\n\s*(?!-)|\*\*|\Z)", (issue.get("body") or "").replace("\r", ""), re.S)
    return Job(issue["number"], int(m.group(1)), m.group(2).strip(), [a["login"] for a in issue["assignees"]],
               [int(n) for n in re.findall(r"#(\d+)", dep.group(1))] if dep else [])


def branch_name(job):
    text = job.title.replace("ı", "i").replace("İ", "i").lower()
    for a, b in zip("çğöşüâîû", "cgosuaiu"):
        text = text.replace(a, b)
    words = [w for w in re.findall(r"[a-z0-9]+", text) if w not in ("ve", "ile", "bir")]
    return f"is-{job.no:02d}-" + "-".join(words[:2])


def attach_branches(jobs, names):
    for j in jobs:
        j.branch = next((n for n in names if re.match(rf"is-0*{j.no}(-|$)", n)), None)


def waiting(jobs, number):
    """Bu iş bitmeden başlayamayan işlerin sayısı, zincirin sonuna kadar."""
    seen, stack = set(), [number]
    while stack:
        n = stack.pop()
        for j in jobs:
            if n in j.deps and j.number not in seen:
                seen.add(j.number)
                stack.append(j.number)
    return len(seen)


def is_ready(jobs, job):
    return len(job.owners) <= 1 and not any(j.number in job.deps for j in jobs)


def is_online(people, who, t):
    return who in people and not people[who]["off"] and t - people[who]["seen"] < ONLINE


def in_hand(jobs, who):
    return [j for j in jobs if j.owners == [who] and j.branch]


def candidates(jobs, people, me, t):
    """Alınabilecek işler, sırayla: önce kendi işlerin, sonra en çok işi bekleten."""
    out = []
    for j in jobs:
        if not is_ready(jobs, j):
            continue
        if j.branch and j.owner:
            gone = j.owner != me and t - people.get(j.owner, {}).get("seen", t) > STALE
            if not (gone and j.empty):
                continue
        out.append(j)
    return sorted(out, key=lambda j: (j.owner != me, -waiting(jobs, j.number), j.number))


def ask_state(comments, owner, me, people, t):
    """Çevrimdışı sahibine haber: 'sor', 'bekle', 'al' ya da 'gec'."""
    asks = [c for c in comments if ASK in c["body"] and t - when(c["created_at"]) < dt.timedelta(hours=24)]
    if not asks:
        return "sor"
    last = asks[-1]
    if any(c["user"]["login"] == owner and c["id"] > last["id"] for c in comments):
        return "gec"  # sahibi yazmış: karar insanların
    who = last["user"]["login"]
    if who != me and is_online(people, who, t):
        return "gec"
    if who != me:
        return "sor"
    return "al" if t - when(last["created_at"]) >= GRACE else "bekle"


# ---- GitHub

class Nobet:
    def __init__(self, dry):
        self.dry, self.said = dry, 0
        self.me = gh("user")["login"]
        self.beat_at, self.jobs, self.people = None, [], {}
        common = subprocess.run(["git", "rev-parse", "--git-common-dir"], capture_output=True, text=True,
                                cwd=os.path.dirname(os.path.abspath(__file__))).stdout.strip()
        base = os.path.dirname(os.path.abspath(__file__))
        self.file = os.path.join(os.path.normpath(os.path.join(base, common)) if common else base, "nobet.json")
        self.state = {"since": stamp(now()), "comments": [], "event": 0, "issue": 0, "main": ""}
        if os.path.exists(self.file):
            with open(self.file, encoding="utf-8") as f:
                self.state.update(json.load(f))

    def say(self, text):
        self.said += 1
        print(" ".join(str(text).split()), flush=True)

    def write(self, path, method, body=None):
        if self.dry:
            print("DENEME, yazılmadı:", method, path, json.dumps(body, ensure_ascii=False) if body else "", flush=True)
            return None
        return gh(path, method, body)

    def look(self):
        t = now()
        self.jobs = [j for j in map(parse_job, pages(f"repos/{REPO}/issues?state=open")) if j]
        names = [r["ref"][len("refs/heads/"):] for r in gh(f"repos/{REPO}/git/matching-refs/heads/is-")]
        attach_branches(self.jobs, names)
        self.people = {}
        for c in pages(f"repos/{REPO}/issues/{NOBET}/comments") if NOBET else []:
            if MARK in c["body"] and c["author_association"] in TEAM:
                self.people[c["user"]["login"]] = {"seen": when(c["updated_at"]), "off": "çevrimdışı" in c["body"], "id": c["id"]}
        for j in self.jobs:
            if j.branch and j.owner and t - self.people.get(j.owner, {}).get("seen", t) > STALE:
                j.empty = gh(f"repos/{REPO}/compare/main...{j.branch}")["ahead_by"] == 0

    def beat(self, off=False):
        if not off and self.beat_at and now() - self.beat_at < BEAT:
            return
        hand = ", ".join(f"#{j.number}" for j in in_hand(self.jobs, self.me)) or "boş"
        body = f"**{self.me}** {'çevrimdışı' if off else 'çevrimiçi'} · elinde: {hand} · {now():%d.%m.%Y %H:%M} UTC\n{MARK}"
        mine = self.people.get(self.me)
        if mine:
            self.write(f"repos/{REPO}/issues/comments/{mine['id']}", "PATCH", {"body": body})
        else:
            c = self.write(f"repos/{REPO}/issues/{NOBET}/comments", "POST", {"body": body})
            if c:
                self.people[self.me] = {"seen": now(), "off": off, "id": c["id"]}
        self.beat_at = now()

    def comment(self, number, body):
        self.write(f"repos/{REPO}/issues/{number}/comments", "POST", {"body": body})

    def take(self, job):
        """İşi alır. Başkası önce davrandıysa False."""
        before, name = job.owner, job.branch or branch_name(job)
        if not job.branch:
            sha = gh(f"repos/{REPO}/git/ref/heads/main")["object"]["sha"]
            try:
                self.write(f"repos/{REPO}/git/refs", "POST", {"ref": f"refs/heads/{name}", "sha": sha})
            except GhError as e:
                if "already exists" in str(e):
                    return False
                raise
        self.write(f"repos/{REPO}/issues/{job.number}", "PATCH", {"assignees": [self.me]})
        if job.branch and not self.dry:  # dal zaten vardı: iki kişi aynı anda devraldıysa son yazılan kazanır
            time.sleep(5)
            if [a["login"] for a in gh(f"repos/{REPO}/issues/{job.number}")["assignees"]] != [self.me]:
                return False
        if before != self.me or job.branch:
            to = f"@{before} b" if before and before != self.me else "B"
            self.comment(job.number, f"{to}u iş artık bende. Dal: `{name}`")
        job.branch, job.owners = name, [self.me]
        self.beat_at = None
        self.say(f"IS ALINDI #{job.number} [{job.no}] {job.title} | dal: {name} | git fetch origin && git switch {name}")
        return True

    def flow(self, limit):
        """Eli boş olana sıradaki işi verir."""
        if len(in_hand(self.jobs, self.me)) >= limit:
            return
        t = now()
        for j in candidates(self.jobs, self.people, self.me, t):
            if j.owner and j.owner != self.me and not is_online(self.people, j.owner, t):
                notes = [c for c in pages(f"repos/{REPO}/issues/{j.number}/comments") if c["author_association"] in TEAM]
                todo = ask_state(notes, j.owner, self.me, self.people, t)
                if todo == "gec":
                    continue
                if todo == "sor":
                    self.comment(j.number, f"@{j.owner} bu iş hazır ama dalı yok, nöbette de görünmüyorsun. Başladıysan dalını gönder ya da "
                                           f"buraya yaz. {int(GRACE.total_seconds() // 60)} dakika ses çıkmazsa ben alıyorum.\n{ASK}")
                    print(f"HABER VERILDI #{j.number} {j.owner}: {j.title}", flush=True)
                    return
                if todo == "bekle":
                    return
            if self.take(j):
                return

    def news(self):
        s, start = self.state, stamp(now() - dt.timedelta(minutes=2))
        seen, first = set(s["comments"]), not s["event"]
        for kind, path in (("YORUM", "issues"), ("PR SATIR YORUMU", "pulls")):
            for c in pages(f"repos/{REPO}/{path}/comments?since={s['since']}"):
                if c["id"] in seen or MARK in c["body"]:
                    continue
                seen.add(c["id"])
                if c["user"]["login"] == self.me or (ASK in c["body"] and f"@{self.me}" not in c["body"]):
                    continue
                n = (c.get("issue_url") or c.get("pull_request_url")).split("/")[-1]
                out = "" if c["author_association"] in TEAM else " (EKIPTEN DEGIL)"
                self.say(f"{kind} #{n} {c['user']['login']}{out}: {c['body'][:400]} {c['html_url']}")
        events = gh(f"repos/{REPO}/issues/events?per_page=100")
        for e in sorted(events, key=lambda e: e["id"]):
            who, i = (e.get("actor") or {}).get("login"), e.get("issue") or {}
            if first or e["id"] <= s["event"] or e["event"] not in EVENTS or who == self.me:
                continue
            extra = (e.get("label") or {}).get("name") or (e.get("assignee") or {}).get("login") or ""
            self.say(f"OLAY #{i.get('number')} {e['event']} {extra} ({who}): {i.get('title')}")
        s["event"] = max([s["event"]] + [e["id"] for e in events])
        items = gh(f"repos/{REPO}/issues?state=all&sort=created&direction=desc&per_page=20")
        for i in sorted(items, key=lambda i: i["number"]):
            if s["issue"] and i["number"] > s["issue"] and i["user"]["login"] != self.me:
                self.say(f"YENI {'PR' if 'pull_request' in i else 'ISSUE'} #{i['number']} {i['user']['login']}: {i['title']}")
        s["issue"] = max([s["issue"]] + [i["number"] for i in items])
        c = gh(f"repos/{REPO}/commits/main")
        if s["main"] and s["main"] != c["sha"] and (c.get("author") or {}).get("login") != self.me:
            self.say(f"MAIN ILERLEDI {c['sha'][:7]} {c['commit']['author']['name']}: {c['commit']['message'].splitlines()[0]}")
        s["main"], s["comments"], s["since"] = c["sha"], sorted(seen)[-500:], start
        if not self.dry:
            with open(self.file + ".tmp", "w", encoding="utf-8") as f:
                json.dump(s, f)
            os.replace(self.file + ".tmp", self.file)

    def status(self):
        t = now()
        print("KİŞİLER")
        for who, p in sorted(self.people.items()):
            hand = ", ".join(f"#{j.number}" for j in in_hand(self.jobs, who)) or "boş"
            ago = int((t - p["seen"]).total_seconds() // 60)
            print(f"  {who}: {'çevrimiçi' if is_online(self.people, who, t) else 'çevrimdışı'}, {ago} dk önce görüldü, elinde: {hand}")
        if not self.people:
            print("  nöbette kimse yok")
        print("SÜREN İŞLER")
        for j in self.jobs:
            if j.branch:
                print(f"  #{j.number} [{j.no}] {j.title}: {j.owner or 'sahipsiz'}, dal {j.branch}")
        print(f"ALINABİLİR ({self.me} için sırayla)")
        for j in candidates(self.jobs, self.people, self.me, t):
            print(f"  #{j.number} [{j.no}] {j.title}: şimdi {j.owner or 'sahipsiz'}, arkasında {waiting(self.jobs, j.number)} iş")

    def watch(self, args):
        fails = 0
        while True:
            try:
                self.look()
                self.beat()
                self.news()
                if not args.izle:
                    self.flow(args.en_cok)
                fails = 0
            except (GhError, OSError, ValueError, KeyError) as e:
                fails += 1
                if fails == 5:
                    print(f"GitHub'a ulaşılamıyor, denemeye devam: {e}", file=sys.stderr, flush=True)
            if args.bir_kez or (args.olayda_cik and self.said):
                return
            time.sleep(PERIOD)


def main():
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument("komut", nargs="?", choices=["nobet", "durum", "al", "birak"], default="nobet")
    p.add_argument("issue", nargs="?", type=int)
    p.add_argument("--olayda-cik", action="store_true", help="ilk olayda kapan")
    p.add_argument("--bir-kez", action="store_true", help="bir kez bak ve kapan")
    p.add_argument("--izle", action="store_true", help="iş alma")
    p.add_argument("--en-cok", type=int, default=1, help="aynı anda elinde duracak iş sayısı")
    p.add_argument("--deneme", action="store_true", help="GitHub'a yazma")
    args = p.parse_args()
    for s in (sys.stdout, sys.stderr):
        s.reconfigure(encoding="utf-8")

    n = Nobet(args.deneme)
    if args.komut == "nobet":
        lock = socket.socket()
        try:
            lock.bind(("127.0.0.1", PORT))
        except OSError:
            sys.exit("Bu bilgisayarda nöbet zaten açık.")
        try:
            n.watch(args)
        except KeyboardInterrupt:
            if n.people:
                n.beat(off=True)
            print("Nöbet bitti, çevrimdışısın.")
        return

    n.look()
    if args.komut == "durum":
        return n.status()
    job = next((j for j in n.jobs if j.number == args.issue), None)
    if not job:
        sys.exit("Bu numarada açık bir iş yok.")
    if args.komut == "al":
        if not is_ready(n.jobs, job):
            sys.exit(f"#{job.number} hazır değil: önce biten işlerine bak, ortak denemeler de alınmaz.")
        if job.branch and job.owner:
            sys.exit(f"#{job.number} zaten {job.owner} kişisinde, dalı {job.branch}.")
        if not n.take(job):
            sys.exit(f"#{job.number} az önce başkasına gitti.")
    else:
        if job.owner != n.me:
            sys.exit(f"#{job.number} sende değil.")
        empty = job.branch and gh(f"repos/{REPO}/compare/main...{job.branch}")["ahead_by"] == 0
        if empty:
            n.write(f"repos/{REPO}/git/refs/heads/{job.branch}", "DELETE")
        n.write(f"repos/{REPO}/issues/{job.number}", "PATCH", {"assignees": []})
        n.comment(job.number, "Bu işi bıraktım, boşta." + (f" Yaptıklarım `{job.branch}` dalında, alan oradan sürdürsün." if job.branch and not empty else ""))
        print(f"BIRAKILDI #{job.number}")


if __name__ == "__main__":
    main()
