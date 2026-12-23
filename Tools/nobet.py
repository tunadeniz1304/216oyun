"""House Edge nöbeti: çalıştıran kişi çevrimiçi sayılır, eli boş olan en kritik hazır işi alır.

Kodu Claude yazar, bu betik yalnız işi alır ve haber verir. En kolayı: Claude'u proje klasöründe aç, "nöbete gir" yaz.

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
- Önce en çok işi bekleten iş alınır; eşitse arkasındaki zinciri uzun olan. Atama yalnız işi şu an yapanı gösterir.
- Sahibi 2 saattir çevrimdışı olan iş, dalında commit olsa da sıradaki kişiye geçer. O sırada dala commit geldiyse geçmez.
- Elinde iş varken bilgisayarda 1 saat hiçbir dosya değişmezse (limit bitti, başından kalkıldı) kişi çevrimdışı yazılır;
  2 saat son değişiklikten sayılır.
- Claude limitinin (5 saatlik ya da haftalık) %90'ından fazlası dolu olan yeni iş almaz; elindeki iş sürer, limit açılınca alım kendiliğinden başlar.
- Bir bilgisayarda tek nöbet olur. Elle açılmış nöbet, Claude kendi nöbetini (--olayda-cik) açınca yerini ona bırakır.
- "birlikte" etiketli işler ekibin ortak işidir, kimseye verilmez.
- Kişi listesi yoktur: depoya yazma yetkisi olan herkes nöbete girebilir.
"""
import argparse
import datetime as dt
import glob
import json
import os
import re
import shutil
import socket
import subprocess
import sys
import tempfile
import time

REPO = "tunadeniz1304/216oyun"
NOBET = 368  # nöbet issue'sunun numarası
MARK = "<!-- nobet -->"
TEAM = {"OWNER", "MEMBER", "COLLABORATOR"}  # depo herkese açık: yalnız ekibin yorumu sayılır
TOGETHER = "birlikte"
EVENTS = {"labeled", "unlabeled", "closed", "reopened", "merged", "renamed", "review_requested"}
ONLINE = dt.timedelta(minutes=12)
BEAT = dt.timedelta(minutes=5)
STALE = dt.timedelta(hours=2)  # bu kadar çevrimdışı kalanın işi başkasına geçer
IDLE = dt.timedelta(hours=1)   # elinde iş olanın bilgisayarında bu kadar dosya değişmezse çalışmıyor demektir
PERIOD = 90
LIMIT = 90  # Claude limitinin yüzde kaçı aşılınca yeni iş alınmaz
LIMIT_AGAIN = dt.timedelta(minutes=5)  # limit doluyken bu arayla yeniden bakılır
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


def git(*args):
    r = subprocess.run(["git", *args], capture_output=True, cwd=os.path.dirname(os.path.abspath(__file__)))
    return "" if r.returncode else r.stdout.decode("utf-8", "replace")


def last_work():
    """Bu bilgisayardaki son iş izi: çalışma kopyalarında değişen dosyalar, commit ve çekmeler."""
    last = 0
    for line in git("worktree", "list", "--porcelain").splitlines():
        if not line.startswith("worktree "):
            continue
        tree = line[len("worktree "):]
        files = git("-C", tree, "ls-files", "-m", "-o", "--exclude-standard", "-z").split("\0")
        for f in files + [git("-C", tree, "rev-parse", "--git-path", "logs/HEAD").strip()]:
            try:
                last = max(last, os.path.getmtime(os.path.join(tree, f)) if f else 0)
            except OSError:
                pass  # silinmiş dosya
    return dt.datetime.fromtimestamp(last, dt.timezone.utc)


# ---- Claude kullanım limiti

def find_claude():
    """Claude Code'un yeri: içinde çalıştığımız oturum, terminal kurulumu, yoksa VS Code eklentisi. Bulunamazsa None."""
    own = os.environ.get("CLAUDE_CODE_EXECPATH")
    ext = glob.glob(os.path.expanduser("~/.vscode/extensions/anthropic.claude-code-*/resources/native-binary/claude*"))
    return own if own and os.path.exists(own) else shutil.which("claude") or max(ext, key=os.path.getmtime, default=None)


def read_limits(text):
    """`/usage` çıktısından (yüzde, ad, ne zaman açılacağı). Tek modele ait haftalık satırlar sayılmaz."""
    names = {"session": "5 saatlik", "week (all models)": "haftalık"}
    return [(float(p), names[n], (r or "").strip())
            for n, p, r in re.findall(r"^Current (session|week \(all models\)): ([\d.]+)% used(?:.*?· resets (.*))?", text, re.M)]


def usage():
    """En dolu limit, okunamazsa None. `/usage` Claude Code'un kendi komutudur, modele istek göndermez ve limitten yemez."""
    exe = find_claude()
    if not exe:
        return None
    try:  # boş klasörde ve ayarsız: projenin kancaları çalışmasın. Bütçe, komutu tanımayan eski sürüm modele sorarsa diye.
        r = subprocess.run([exe, "-p", "/usage", "--setting-sources", "", "--strict-mcp-config", "--no-session-persistence", "--max-budget-usd", "0.01"],
                           stdin=subprocess.DEVNULL, capture_output=True, timeout=60, cwd=tempfile.gettempdir())
    except (OSError, subprocess.TimeoutExpired):
        return None
    return max(read_limits(r.stdout.decode("utf-8", "replace")), default=None)


# ---- Bir bilgisayarda tek nöbet

def take_post(agent):
    """Nöbet yerini tutar. Yer doluysa Claude ister, elle açılmış nöbet bırakır. Alınamazsa None."""
    asked = time.monotonic()
    while True:
        lock = socket.socket()
        if os.name == "posix":
            lock.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
        try:
            lock.bind(("127.0.0.1", PORT))
            lock.listen()
            return lock
        except OSError:
            lock.close()
        if not agent or time.monotonic() - asked > 5:
            return None
        try:
            with socket.create_connection(("127.0.0.1", PORT), timeout=PERIOD) as s:
                if s.recv(1) != b"1":
                    return None
            asked = time.monotonic()
        except OSError:
            pass  # tam o sırada kapanıyor olabilir, birkaç saniye daha denenir
        time.sleep(.2)


def stand(lock, agent):
    """Sıradaki bakışa kadar bekler. Yerini Claude'a bıraktıysa True. Kısa dilimler, Windows'ta Ctrl+C hemen çalışsın diye."""
    end = time.monotonic() + PERIOD
    while time.monotonic() < end:
        lock.settimeout(min(1, max(.01, end - time.monotonic())))
        try:
            who, _ = lock.accept()
        except socket.timeout:
            continue
        with who:
            who.settimeout(5)
            try:
                who.sendall(b"0" if agent else b"1")
                who.recv(1)
            except OSError:
                pass
        if not agent:
            return True
    return False


# ---- Hesap: GitHub'a dokunmaz, nobet_test.py dener

class Job:
    def __init__(self, number, no, title, owners, deps, together=False):
        self.number, self.no, self.title, self.owners, self.deps, self.together = number, no, title, owners, deps, together
        self.branch = None  # uzaktaki dal
        self.pushed = None  # dalın son commit'i (yalnız sahibi uzun süredir yoksa bakılır)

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
               [int(n) for n in re.findall(r"#(\d+)", dep.group(1))] if dep else [],
               any(l["name"] == TOGETHER for l in issue["labels"]))


def branch_name(job):
    text = job.title.replace("ı", "i").replace("İ", "i").lower()
    for a, b in zip("çğöşüâîû", "cgosuaiu"):
        text = text.replace(a, b)
    words = [w for w in re.findall(r"[a-z0-9]+", text) if w not in ("ve", "ile", "bir")]
    return f"is-{job.no:02d}-" + "-".join(words[:2])


def attach_branches(jobs, names):
    for j in jobs:
        j.branch = next((n for n in names if re.match(rf"is-0*{j.no}(-|$)", n)), None)


def behind(jobs, number):
    """Bu iş bitmeden başlayamayan işler, zincirin sonuna kadar."""
    seen, stack = set(), [number]
    while stack:
        n = stack.pop()
        for j in jobs:
            if n in j.deps and j.number not in seen:
                seen.add(j.number)
                stack.append(j.number)
    return seen


def waiting(jobs, number):
    return len(behind(jobs, number))


def chain(jobs, number, path=()):
    """Bu işin arkasındaki en uzun zincir: kritik yol buradan geçer."""
    path += (number,)
    return max((1 + chain(jobs, j.number, path) for j in jobs if number in j.deps and j.number not in path), default=0)


def loops(jobs):
    """Birbirini bekleyen işler. Hiçbiri başlayamaz, issue'daki "Önce bitmeli" satırını insan düzeltmeli."""
    return sorted(j.number for j in jobs if j.number in behind(jobs, j.number))


def is_ready(jobs, job):
    return not job.together and not any(j.number in job.deps for j in jobs)


def is_online(people, who, t):
    return who in people and not people[who]["off"] and t - people[who]["seen"] < ONLINE


def read_person(c):
    """Nöbet yorumu. "son" yazıyorsa kişi o andan beri çalışmıyor, yorum daha geç yazılmış olsa da."""
    m = re.search(r"<!-- son (\S+) -->", c["body"])
    return {"seen": when(m.group(1) if m else c["updated_at"]), "off": "çevrimdışı" in c["body"], "id": c["id"]}


def is_gone(people, job, t):
    """İşin sahibi 2 saattir yok mu? Nöbete hiç girmemiş kişinin dalına dokunulmaz."""
    return job.owner in people and t - max(filter(None, (people[job.owner]["seen"], job.pushed))) > STALE


def in_hand(jobs, who):
    return [j for j in jobs if j.owners == [who] and j.branch and not j.together]


def candidates(jobs, people, me, t):
    """Alınabilecek işler, en kritik olan önce. Dalı olmayan iş başlamamıştır, atamasına bakılmaz."""
    out = []
    for j in jobs:
        if not is_ready(jobs, j):
            continue
        if j.branch and j.owner and (j.owner == me or not is_gone(people, j, t)):
            continue
        out.append(j)
    return sorted(out, key=lambda j: (-waiting(jobs, j.number), -chain(jobs, j.number), j.number))


# ---- GitHub

class Nobet:
    def __init__(self, dry):
        self.dry, self.said = dry, 0
        self.me = gh("user")["login"]
        self.beat_at, self.jobs, self.people, self.alive, self.resting, self.guided = None, [], {}, now(), False, []
        self.full, self.full_at, self.limit_told = None, None, ""  # limit_full: doluysa sebebi, ne zaman bakıldı, hangisi yazıldı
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
                self.people[c["user"]["login"]] = read_person(c)
        for j in self.jobs:
            if j.branch and j.owner and is_gone(self.people, j, t):
                j.pushed = when(gh(f"repos/{REPO}/commits/{j.branch}")["commit"]["committer"]["date"])

    def rest(self):
        """Elinde iş varken IDLE süredir ne nöbet başladı ne dosya değişti: çalışan yok. İşi başkasına geçse de öyle kalır, yoksa yenisini kapardı."""
        watch = self.resting or in_hand(self.jobs, self.me)
        if watch and now() - self.alive > IDLE:
            self.alive = max(self.alive, min(last_work(), now()))
        self.resting = bool(watch) and now() - self.alive > IDLE
        return self.resting

    def beat(self, off=False, since=None):
        mine = self.people.get(self.me)
        was_off = bool(mine and mine["off"])
        if off and was_off or not off and not was_off and self.beat_at and now() - self.beat_at < BEAT:
            return
        hand = ", ".join(f"#{j.number}" for j in in_hand(self.jobs, self.me)) or "boş"
        body = f"**{self.me}** {'çevrimdışı' if off else 'çevrimiçi'} · elinde: {hand} · {now():%d.%m.%Y %H:%M} UTC\n{MARK}"
        if since:
            body += f"\n<!-- son {stamp(since)} -->"
        if mine:
            self.write(f"repos/{REPO}/issues/comments/{mine['id']}", "PATCH", {"body": body})
        else:
            c = self.write(f"repos/{REPO}/issues/{NOBET}/comments", "POST", {"body": body})
            if c:
                self.people[self.me] = {"seen": now(), "off": off, "id": c["id"]}
        self.beat_at = now()

    def comment(self, number, body):
        self.write(f"repos/{REPO}/issues/{number}/comments", "POST", {"body": body})

    def limit_full(self):
        """Claude limiti LIMIT'i aştıysa sebebi, yoksa None. Limit okunamazsa iş alınır: betik limiti göremiyor diye ekip durmasın."""
        if self.full and now() - self.full_at < LIMIT_AGAIN:
            return self.full
        u = usage()
        if u is None:
            why = "Claude limiti okunamadı, limite bakılmadan iş alınıyor."
        elif u[0] > LIMIT:
            why = f"LIMIT DOLU: {u[1]} Claude limitinin %{u[0]:.0f} kadarı kullanıldı, yeni iş alınmıyor." + (f" Açılma: {u[2]}." if u[2] else "")
        else:
            why = None
        if why and (u and u[1]) != self.limit_told:  # say değil: Claude'u bunun için uyandırmak kalan limitten yer
            print(why, flush=True)
        self.limit_told = (u and u[1]) if why else ""
        self.full, self.full_at = why if u else None, now()
        return self.full

    def take(self, job):
        """İşi alır. Bu arada kapandıysa ya da başkası önce davrandıysa False."""
        before, name, half = job.owner, job.branch or branch_name(job), bool(job.branch)
        fresh = gh(f"repos/{REPO}/issues/{job.number}")
        if fresh["state"] != "open":  # GitHub'ın listesi geriden gelir: PR birleşince dal hemen silinir, iş birkaç saniye daha açık ve sahipsiz görünür
            return False
        if half and sorted(a["login"] for a in fresh["assignees"]) != sorted(job.owners):
            return False
        if not half:
            sha = gh(f"repos/{REPO}/git/ref/heads/main")["object"]["sha"]
            try:
                self.write(f"repos/{REPO}/git/refs", "POST", {"ref": f"refs/heads/{name}", "sha": sha})
            except GhError as e:
                if "already exists" in str(e):
                    return False
                raise
        self.write(f"repos/{REPO}/issues/{job.number}", "PATCH", {"assignees": [self.me]})
        if half and not self.dry:  # dal zaten vardı: iki kişi aynı anda devraldıysa son yazılan kazanır
            time.sleep(5)
            if [a["login"] for a in gh(f"repos/{REPO}/issues/{job.number}")["assignees"]] != [self.me]:
                return False
        if before and before != self.me:
            self.comment(job.number, f"@{before} {int(STALE.total_seconds() // 3600)} saattir çevrimdışısın, bu işi `{name}` dalından ben sürdürüyorum. "
                                     "Göndermediğin commit varsa bu dala gönderme, buraya yaz.")
        job.branch, job.owners = name, [self.me]
        self.beat_at, self.alive = None, now()
        self.say(f"IS ALINDI #{job.number} [{job.no}] {job.title} | dal: {name} | git fetch origin && git switch {name}"
                 + (" | YARIM IS: önce dalda ve açık PR'da yapılanı oku, oradan sürdür" if half else ""))
        return True

    def flow(self, limit):
        """Eli boş olana sıradaki işi verir."""
        if len(in_hand(self.jobs, self.me)) >= limit:
            return
        free = candidates(self.jobs, self.people, self.me, now())
        if not free or self.limit_full():
            return
        for j in free:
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
                if c["user"]["login"] == self.me:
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
        ring = loops(self.jobs)
        if ring and ring != s.get("ring"):
            self.say("DONGU " + ", ".join(f"#{n}" for n in ring) + " birbirini bekliyor, hiçbiri başlayamaz. 'Önce bitmeli' satırlarını düzeltin.")
        s["ring"] = ring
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
        if loops(self.jobs):
            print("DÖNGÜ, birbirini bekliyor:", ", ".join(f"#{n}" for n in loops(self.jobs)))
        print("ALINABİLİR, sırayla")
        for j in candidates(self.jobs, self.people, self.me, t):
            print(f"  #{j.number} [{j.no}] {j.title}: {waiting(self.jobs, j.number)} iş bunu bekliyor")

    def guide(self, args):
        """Elle açan kişiye: kodu bu pencere yazmaz. Eline geçen her iş için bir kez."""
        hand = [j.number for j in in_hand(self.jobs, self.me)]
        if hand and hand != self.guided and not args.olayda_cik and not args.izle:
            print(f"""
  {", ".join(f"#{n}" for n in hand)} sende, ama bu pencere kod yazmaz. Kodu Claude yazar.
  Claude'u proje klasöründe aç ve yalnız şunu yaz:

      nöbete gir

  Claude işi sürdürür, nöbeti de buradan devralır.
""", flush=True)
        self.guided = hand

    def watch(self, args, wait=lambda: time.sleep(PERIOD)):
        fails = 0
        while True:
            try:
                self.look()
                if self.rest() and not self.people.get(self.me, {}).get("off"):
                    self.say(f"DURGUN {', '.join(f'#{j.number}' for j in in_hand(self.jobs, self.me))}: 1 saattir bu bilgisayarda dosya değişmedi, çevrimdışı yazıldın. "
                             "Çalışıyorsan nöbeti yeniden başlat, yoksa iş 1 saat sonra başkasına geçer.")
                self.beat(off=self.resting, since=self.alive if self.resting else None)
                self.news()
                if not args.izle and not self.resting:
                    self.flow(args.en_cok)
                self.guide(args)
                fails = 0
            except (GhError, OSError, ValueError, KeyError) as e:
                fails += 1
                if fails == 5:
                    print(f"GitHub'a ulaşılamıyor, denemeye devam: {e}", file=sys.stderr, flush=True)
            if args.bir_kez or (args.olayda_cik and self.said):
                return
            if wait():
                print("Nöbeti Claude devraldı, bu pencereyi kapatabilirsin.", flush=True)
                return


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
        lock = take_post(args.olayda_cik)
        if not lock:
            sys.exit("Bu bilgisayarda nöbet zaten açık. Terminalde elle açılmış bir pencere varsa Ctrl+C ile kapat, sonra yeniden dene.")
        try:
            n.watch(args, lambda: stand(lock, args.olayda_cik))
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
            sys.exit(f"#{job.number} alınamaz: önündeki işler bitmedi ya da ekibin birlikte yapacağı iş.")
        if job not in candidates(n.jobs, n.people, n.me, now()):
            sys.exit(f"#{job.number} zaten {job.owner} kişisinde, dalı {job.branch}.")
        if n.limit_full():
            sys.exit(f"#{job.number} alınmadı.")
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
