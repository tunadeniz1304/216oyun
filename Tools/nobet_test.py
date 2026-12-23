"""python Tools/nobet_test.py"""
import contextlib
import datetime as dt
import io
import random
import socket
import threading
import unittest

import nobet as N

T = dt.datetime(2026, 12, 23, 12, 0, tzinfo=dt.timezone.utc)


def ago(minutes):
    return T - dt.timedelta(minutes=minutes)


def job(number, no, owner, deps=(), branch=None, pushed=None, together=False):
    j = N.Job(number, no, f"İş {no}", [owner] if owner else [], list(deps), together)
    j.branch, j.pushed = branch, pushed
    return j


def person(minutes, off=False):
    return {"seen": ago(minutes), "off": off, "id": 1}


def issue(number, title, body="", owners=(), by="COLLABORATOR", labels=()):
    return {"number": number, "title": title, "body": body, "assignees": [{"login": o} for o in owners], "author_association": by,
            "labels": [{"name": n} for n in labels]}


class Parse(unittest.TestCase):
    def test_reads_dependencies_only(self):
        body = "Amaç.\n\n**Önce bitmeli:** \n- #315\n- #322\n\n**Bunu bekleyenler:** #329, #331\n**Denetleyen:** Berke"
        for text in (body, body.replace("\n", "\r\n")):
            j = N.parse_job(issue(326, "[20] Hedefler ve unvanlar", text, ["a"]))
            self.assertEqual((j.no, j.owner, j.deps), (20, "a", [315, 322]))

    def test_inline_dependencies(self):
        j = N.parse_job(issue(1, "[1] X", "**Önce bitmeli:** #5, #6\n**Bunu bekleyenler:** #7"))
        self.assertEqual(j.deps, [5, 6])

    def test_other_issues_are_not_jobs(self):
        self.assertIsNone(N.parse_job(issue(306, "Yol haritası")))
        self.assertIsNone(N.parse_job({**issue(367, "[16] Işık"), "pull_request": {}}))

    def test_outsiders_cannot_add_jobs(self):
        self.assertIsNone(N.parse_job(issue(400, "[39] Yeni iş", by="NONE")))
        self.assertIsNone(N.parse_job(issue(400, "[39] Yeni iş", by="CONTRIBUTOR")))

    def test_label_marks_shared_job(self):
        self.assertTrue(N.parse_job(issue(329, "[23] Deneme", labels=["size:M", "birlikte"])).together)
        self.assertFalse(N.parse_job(issue(326, "[20] Hedefler", labels=["size:M"])).together)

    def test_branch_name(self):
        j = job(326, 20, "a")
        for title, name in (("Hedefler ve unvanlar", "is-20-hedefler-unvanlar"), ("Isı, devriye, baskın", "is-20-isi-devriye"),
                            ("İngilizce arayüz", "is-20-ingilizce-arayuz")):
            j.title = title
            self.assertEqual(N.branch_name(j), name)

    def test_branch_belongs_to_exact_number(self):
        a, b = job(1, 3, "a"), job(2, 30, "a")
        N.attach_branches([a, b], ["is-30-x"])
        self.assertEqual((a.branch, b.branch), (None, "is-30-x"))


class Order(unittest.TestCase):
    def pick(self, jobs, people=None, me="t"):
        return [j.number for j in N.candidates(jobs, people or {}, me, T)]

    def test_most_blocking_first(self):
        jobs = [job(1, 1, "a"), job(2, 2, "a"), job(3, 3, "t", [2]), job(4, 4, "b", [3])]
        self.assertEqual(self.pick(jobs), [2, 1])
        self.assertEqual(N.waiting(jobs, 2), 2)

    def test_critical_beats_own(self):
        self.assertEqual(self.pick([job(1, 1, "a"), job(2, 2, "b", [1]), job(3, 3, "t")]), [1, 3])

    def test_longer_chain_wins_a_tie(self):
        flat = [job(1, 1, None), job(3, 3, None, [1]), job(4, 4, None, [1])]
        deep = [job(2, 2, None), job(5, 5, None, [2]), job(6, 6, None, [5])]
        self.assertEqual(self.pick(flat + deep), [2, 1])

    def test_shared_and_started_jobs_stay(self):
        self.assertEqual(self.pick([job(1, 1, None, together=True), job(2, 2, "a", branch="is-02-x"), job(3, 3, None)]), [3])

    def test_released_job_with_work_is_free(self):
        self.assertEqual(self.pick([job(2, 2, None, branch="is-02-x")]), [2])

    def test_job_of_a_missing_person_passes_on_after_two_hours(self):
        jobs = [job(1, 1, "a", branch="is-01-x"), job(2, 2, None, [1])]
        self.assertEqual(self.pick(jobs, {"a": person(121)}), [1])
        self.assertEqual(self.pick(jobs, {"a": person(121, off=True)}), [1])
        self.assertEqual(self.pick(jobs, {"a": person(119)}), [])
        self.assertEqual(self.pick(jobs, {"a": person(300)}, me="a"), [])  # kendi işini yeniden almaz
        self.assertEqual(self.pick(jobs), [])  # nöbete hiç girmemiş kişinin dalına dokunulmaz

    def test_recent_push_keeps_the_job(self):
        self.assertEqual(self.pick([job(1, 1, "a", branch="is-01-x", pushed=ago(30))], {"a": person(300)}), [])
        self.assertEqual(self.pick([job(1, 1, "a", branch="is-01-x", pushed=ago(200))], {"a": person(300)}), [1])

    def test_hand_counts_only_started(self):
        jobs = [job(1, 1, "t", branch="is-01-x"), job(2, 2, "t"), job(3, 3, "t", branch="is-03-x", together=True)]
        self.assertEqual([j.number for j in N.in_hand(jobs, "t")], [1])


class Deadlock(unittest.TestCase):
    def test_loop_is_reported_not_fatal(self):
        jobs = [job(1, 1, None), job(2, 2, None, [1, 3]), job(3, 3, None, [2]), job(4, 4, None, [3])]
        self.assertEqual(N.loops(jobs), [2, 3])
        self.assertEqual([j.number for j in N.candidates(jobs, {}, "t", T)], [1])
        self.assertEqual(N.loops([job(1, 1, None), job(2, 2, None, [1])]), [])

    def test_everyone_free_always_reaches_the_end(self):
        r = random.Random(326)
        for _ in range(300):
            jobs = [job(n, n, None, r.sample(range(1, n), min(n - 1, r.randrange(4)))) for n in range(1, 20)]
            hand = {}
            while jobs:
                for who in "abc":
                    free = N.candidates(jobs, {}, who, T)
                    if who not in hand and free:
                        free[0].owners, free[0].branch, hand[who] = [who], "is", free[0]
                self.assertTrue(hand, "iş kaldı ama kimse alamıyor")
                jobs.remove(hand.pop(r.choice(sorted(hand))))


class Fake(N.Nobet):
    """GitHub'a dokunmayan nöbet: yazılanları biriktirir."""
    def __init__(self, me, jobs=(), people=None):
        self.me, self.jobs, self.people = me, list(jobs), people or {}
        self.dry, self.said, self.beat_at, self.alive, self.resting, self.guided, self.sent, self.lines = False, 0, None, N.now(), False, [], [], []
        self.full, self.full_at, self.limit_told = None, None, ""

    def write(self, path, method, body=None):
        self.sent.append((method, path, body))
        return {"id": 9}

    def say(self, text):
        self.lines.append(text)


class Handover(unittest.TestCase):
    def setUp(self):
        self.old = N.gh, N.last_work, N.time.sleep, N.usage
        N.usage = lambda: (10, "haftalık", "")
        N.time.sleep = lambda s: None

    def tearDown(self):
        N.gh, N.last_work, N.time.sleep, N.usage = self.old

    def test_work_goes_on_from_the_pushed_branch(self):
        j, answers = job(7, 7, "a", branch="is-07-x"), [["a"], ["t"]]
        N.gh = lambda path, *a: {"state": "open", "assignees": [{"login": x} for x in answers.pop(0)]}
        n = Fake("t", [j])
        self.assertTrue(n.take(j))
        self.assertEqual((j.owners, j.branch), (["t"], "is-07-x"))
        self.assertFalse([p for _, p, _ in n.sent if p.endswith("git/refs")])  # yeni dal açılmadı
        self.assertIn("@a", n.sent[-1][2]["body"])
        self.assertIn("YARIM IS", n.lines[0])

    def test_someone_faster_keeps_it(self):
        j = job(7, 7, "a", branch="is-07-x")
        N.gh = lambda path, *a: {"state": "open", "assignees": [{"login": "b"}]}
        n = Fake("t", [j])
        self.assertFalse(n.take(j))
        self.assertEqual(n.sent, [])

    def test_job_closed_a_moment_ago_is_left_alone(self):
        """#338: PR birleşip dal silindi, liste işi hâlâ açık gösterdi. Dal açılmaz, atama değişmez, kimseye yazılmaz; sıradaki iş alınır."""
        done, following = job(7, 7, "a"), job(8, 8, None)
        def gh(path, *a):
            if path.endswith("git/ref/heads/main"):
                return {"object": {"sha": "abc"}}
            return {"state": "closed" if path.endswith("/7") else "open", "assignees": []}
        N.gh = gh
        n = Fake("t", [done, following], {"a": person(0)})
        self.assertFalse(n.take(done))
        self.assertEqual((n.sent, n.lines, done.owners), ([], [], ["a"]))
        n.flow(1)
        self.assertEqual(following.owners, ["t"])
        self.assertFalse([p for _, p, _ in n.sent if "/issues/7" in p])

    def test_still_computer_with_a_job_goes_offline_from_its_last_work(self):
        n, last = Fake("t", [job(7, 7, "t", branch="is-07-x")]), N.now() - dt.timedelta(minutes=80)
        N.last_work = lambda: last
        self.assertFalse(n.rest())  # nöbet yeni başladı
        n.alive = N.now() - dt.timedelta(minutes=100)
        self.assertTrue(n.rest())
        n.people["t"] = {"seen": N.now(), "off": False, "id": 3}
        n.beat(off=True, since=n.alive)
        body = n.sent[-1][2]["body"]
        self.assertIn("çevrimdışı", body)
        self.assertEqual(N.read_person({"body": body, "updated_at": N.stamp(N.now()), "id": 3})["seen"], last.replace(microsecond=0))
        n.people["t"]["off"] = True
        n.beat(off=True, since=n.alive)
        self.assertEqual(len(n.sent), 1)  # yeniden yazmaz
        n.jobs[0].owners = ["b"]
        self.assertTrue(n.rest())  # işi başkasına geçti: çalışan yokken yeni iş almaz
        N.last_work = N.now
        self.assertFalse(n.rest())
        n.beat()
        self.assertIn("çevrimiçi", n.sent[-1][2]["body"])  # dosya değişince hemen geri gelir

    def test_empty_hand_never_rests(self):
        n = Fake("t")
        n.alive, N.last_work = N.now() - dt.timedelta(hours=5), lambda: T
        self.assertFalse(n.rest())

    def test_last_work_is_read_from_this_computer(self):
        self.assertLess(N.now() - N.last_work(), dt.timedelta(days=3650))


class Limit(unittest.TestCase):
    TEXT = ("You are currently using your subscription\n\nCurrent session: 37% used · resets Dec 24, 3:50am (Europe/Istanbul)\n"
            "Current week (all models): 91.5% used · resets Dec 30, 10pm (Europe/Istanbul)\nCurrent week (Opus): 99% used\n\n  82% of your usage was at >150k context\n")

    def setUp(self):
        self.old = N.usage, N.now, N.gh
        self.t, self.asked = T, 0
        N.now = lambda: self.t
        N.gh = lambda path, *a: {"object": {"sha": "abc"}} if path.endswith("main") else {"state": "open", "assignees": []}

    def tearDown(self):
        N.usage, N.now, N.gh = self.old

    def turn(self, n, used):
        def usage():
            self.asked += 1
            return used
        N.usage = usage
        with contextlib.redirect_stdout(io.StringIO()) as out:
            n.flow(1)
        return out.getvalue()

    def test_reads_session_and_week_only(self):
        self.assertEqual(N.read_limits(self.TEXT), [(37, "5 saatlik", "Dec 24, 3:50am (Europe/Istanbul)"), (91.5, "haftalık", "Dec 30, 10pm (Europe/Istanbul)")])
        self.assertEqual(N.read_limits("Current session: 5% used · 2h 34m of 5h · resets 3:50am\nCurrent week (all models): 6% used"), [(5, "5 saatlik", "3:50am"), (6, "haftalık", "")])
        self.assertEqual(N.read_limits("Total cost: $0.00"), [])

    def test_over_ninety_takes_nothing_until_it_opens(self):
        n = Fake("t", [job(7, 7, None)])
        self.assertIn("LIMIT DOLU: haftalık", self.turn(n, (91, "haftalık", "Dec 30")))
        self.assertEqual((n.sent, n.lines), ([], []))  # GitHub'a yazılmadı, Claude uyandırılmadı
        self.turn(n, (5, "haftalık", ""))
        self.assertEqual(self.asked, 1)  # 5 dakika dolmadan yeniden sorulmaz
        self.t += dt.timedelta(minutes=6)
        self.assertEqual(self.turn(n, (92, "haftalık", "Dec 30")), "")  # aynı şey ikinci kez yazılmaz
        self.t += dt.timedelta(minutes=6)
        self.turn(n, (5, "haftalık", ""))
        self.assertIn("IS ALINDI #7", n.lines[0])

    def test_exactly_ninety_still_takes(self):
        n = Fake("t", [job(7, 7, None)])
        self.turn(n, (90, "5 saatlik", ""))
        self.assertIn("IS ALINDI #7", n.lines[0])

    def test_unknown_limit_does_not_stop_the_team(self):
        n = Fake("t", [job(7, 7, None)])
        self.assertIn("okunamadı", self.turn(n, None))
        self.assertIn("IS ALINDI #7", n.lines[0])

    def test_not_asked_without_a_job_to_take(self):
        self.turn(Fake("t"), (99, "haftalık", ""))
        self.turn(Fake("t", [job(7, 7, "t", branch="is-07-x"), job(8, 8, None)]), (99, "haftalık", ""))
        self.assertEqual(self.asked, 0)


class Post(unittest.TestCase):
    def setUp(self):
        self.old = N.PORT, N.PERIOD
        with socket.socket() as s:
            s.bind(("127.0.0.1", 0))
            N.PORT = s.getsockname()[1]
        N.PERIOD = 1.5

    def tearDown(self):
        N.PORT, N.PERIOD = self.old

    def hold(self, agent):
        """Nöbeti başka bir iş parçacığında tutar; bıraktı mı diye result'a yazar."""
        lock, result = N.take_post(agent), []

        def run():
            result.append(N.stand(lock, agent))
            lock.close()
        t = threading.Thread(target=run)
        t.start()
        self.addCleanup(t.join)
        return t, result

    def test_claude_takes_over_from_a_hand_opened_window(self):
        t, left = self.hold(agent=False)
        lock = N.take_post(agent=True)
        t.join()
        self.assertEqual(left, [True])
        self.assertIsNotNone(lock)
        lock.close()

    def test_claude_does_not_push_out_claude(self):
        t, left = self.hold(agent=True)
        self.assertIsNone(N.take_post(agent=True))
        t.join()
        self.assertEqual(left, [False])

    def test_second_hand_window_just_closes(self):
        t, left = self.hold(agent=False)
        self.assertIsNone(N.take_post(agent=False))
        t.join()
        self.assertEqual(left, [False])


class Guide(unittest.TestCase):
    def run_watch(self, agent=False, izle=False, rounds=3):
        n, left = Fake("t", [job(7, 7, None)]), [False] * (rounds - 1) + [True]
        n.look = n.news = n.beat = lambda *a, **k: None

        def take(j):
            j.owners, j.branch = ["t"], "is-07-x"
            return True
        n.take = take
        with contextlib.redirect_stdout(io.StringIO()) as out:
            n.watch(N.argparse.Namespace(izle=izle, en_cok=1, bir_kez=False, olayda_cik=agent), lambda: left.pop(0))
        return out.getvalue()

    def test_hand_window_says_what_to_write_to_claude_once(self):
        out = self.run_watch()
        self.assertEqual(out.count("nöbete gir"), 1)
        self.assertIn("#7 sende", out)
        self.assertIn("devraldı", out)

    def test_claude_and_watchers_are_not_told(self):
        self.assertNotIn("nöbete gir", self.run_watch(agent=True))
        self.assertNotIn("nöbete gir", self.run_watch(izle=True))


class Online(unittest.TestCase):
    def test_online(self):
        p = {"a": person(5), "b": person(20), "c": person(1, off=True)}
        self.assertEqual([N.is_online(p, w, T) for w in "abcd"], [True, False, False, False])


if __name__ == "__main__":
    unittest.main()
