"""python Tools/nobet_test.py"""
import datetime as dt
import random
import unittest

import nobet as N

T = dt.datetime(2026, 12, 23, 12, 0, tzinfo=dt.timezone.utc)


def ago(minutes):
    return T - dt.timedelta(minutes=minutes)


def job(number, no, owner, deps=(), branch=None, empty=False, together=False):
    j = N.Job(number, no, f"İş {no}", [owner] if owner else [], list(deps), together)
    j.branch, j.empty = branch, empty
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

    def test_abandoned_empty_branch_is_free(self):
        gone, work = job(1, 1, "a", branch="is-01-x", empty=True), job(2, 2, "a", branch="is-02-x")
        self.assertEqual(self.pick([gone, work], {"a": person(180)}), [1])
        self.assertEqual(self.pick([gone, work], {"a": person(60)}), [])
        self.assertEqual(self.pick([gone, work]), [])  # nöbete hiç girmemiş kişinin dalına dokunulmaz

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


class Online(unittest.TestCase):
    def test_online(self):
        p = {"a": person(5), "b": person(20), "c": person(1, off=True)}
        self.assertEqual([N.is_online(p, w, T) for w in "abcd"], [True, False, False, False])


if __name__ == "__main__":
    unittest.main()
