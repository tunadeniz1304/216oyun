"""python Tools/nobet_test.py"""
import datetime as dt
import unittest

import nobet as N

T = dt.datetime(2026, 12, 23, 12, 0, tzinfo=dt.timezone.utc)


def ago(minutes):
    return T - dt.timedelta(minutes=minutes)


def job(number, no, owner, deps=(), branch=None, empty=False):
    j = N.Job(number, no, f"İş {no}", owner if isinstance(owner, list) else [owner] if owner else [], list(deps))
    j.branch, j.empty = branch, empty
    return j


def person(minutes, off=False):
    return {"seen": ago(minutes), "off": off, "id": 1}


def note(i, who, minutes, ask=False):
    return {"id": i, "user": {"login": who}, "created_at": N.stamp(ago(minutes)), "body": N.ASK if ask else "ben yapıyorum"}


def issue(number, title, body="", owners=(), by="COLLABORATOR"):
    return {"number": number, "title": title, "body": body, "assignees": [{"login": o} for o in owners], "author_association": by}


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

    def test_own_ready_job_first(self):
        self.assertEqual(self.pick([job(1, 1, "a"), job(2, 2, "b", [1]), job(3, 3, "t")])[0], 3)

    def test_shared_and_started_jobs_stay(self):
        self.assertEqual(self.pick([job(1, 1, ["a", "t"]), job(2, 2, "a", branch="is-02-x"), job(3, 3, None)]), [3])

    def test_released_job_with_work_is_free(self):
        self.assertEqual(self.pick([job(2, 2, None, branch="is-02-x")]), [2])

    def test_abandoned_empty_branch_is_free(self):
        gone, work = job(1, 1, "a", branch="is-01-x", empty=True), job(2, 2, "a", branch="is-02-x")
        self.assertEqual(self.pick([gone, work], {"a": person(180)}), [1])
        self.assertEqual(self.pick([gone, work], {"a": person(60)}), [])
        self.assertEqual(self.pick([gone, work]), [])  # nöbete hiç girmemiş kişinin dalına dokunulmaz

    def test_hand_counts_only_started(self):
        jobs = [job(1, 1, "t", branch="is-01-x"), job(2, 2, "t"), job(3, 3, ["t", "a"], branch="is-03-x")]
        self.assertEqual([j.number for j in N.in_hand(jobs, "t")], [1])


class Ask(unittest.TestCase):
    def state(self, notes, people=None):
        return N.ask_state(notes, "a", "t", people or {}, T)

    def test_online(self):
        p = {"a": person(5), "b": person(20), "c": person(1, off=True)}
        self.assertEqual([N.is_online(p, w, T) for w in "abcd"], [True, False, False, False])

    def test_ask_then_wait_then_take(self):
        self.assertEqual(self.state([]), "sor")
        self.assertEqual(self.state([note(1, "t", 5, True)]), "bekle")
        self.assertEqual(self.state([note(1, "t", 16, True)]), "al")

    def test_owner_answer_stops_it(self):
        self.assertEqual(self.state([note(1, "t", 16, True), note(2, "a", 3)]), "gec")
        self.assertEqual(self.state([note(1, "a", 60), note(2, "t", 16, True)]), "al")  # eski yorumu yanıt sayılmaz

    def test_other_person_asked_first(self):
        n = [note(1, "b", 16, True)]
        self.assertEqual(self.state(n, {"b": person(2)}), "gec")
        self.assertEqual(self.state(n, {"b": person(40)}), "sor")


if __name__ == "__main__":
    unittest.main()
