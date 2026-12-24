using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Kapıda üst üste binmeden giriş ve çıkış, birbirini fark eden insanlar (#559).
    public class DoorFlowTests
    {
        World oldWorld, world; Crowd oldCrowd, crowd; Game g; Staff staff;
        const float Dt = .05f;

        [SetUp] public void Up()
        {
            (oldWorld, oldCrowd) = (World.I, Crowd.I);
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            staff = new Staff(); g = Make.Day(staff);
            world.data = g.Venue.hall; world.data.room.w = 16; world.data.room.d = 14; Rebuild(); Random.InitState(559);
        }
        [TearDown] public void Down()
        {
            LogAssert.ignoreFailingMessages = false; Game.Close();
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }
        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));

        PlacedItem Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); (d.id, d.x, d.z) = (500 + world.items.Count, x, z); world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[d.id] = p; Rebuild(); return p;
        }
        Agent Guest(Vector2 at, bool inside = true)
        {
            LogAssert.ignoreFailingMessages = true; // editörde Destroy hata yazar
            var a = new GameObject("Guest").AddComponent<Agent>(); a.transform.SetParent(crowd.transform);
            a.Init(Role.Guest, at, inside); a.brain = x => x.Halt(Act.Look, 1); crowd.all.Add(a); return a;
        }
        void Step() { foreach (var a in crowd.all.ToArray()) if (a) a.Step(Dt); }

        /// Kapıdan geçenlerden en yakın iki kişinin arası. area: kapıya uzaklık.
        string pair;
        float Closest(float area = 3)
        {
            var at = crowd.all.Where(a => a.Passing && (a.Pos - crowd.DoorInside).magnitude < area).ToList(); float best = float.MaxValue;
            for (int i = 0; i < at.Count; i++) for (int j = 0; j < i; j++) if ((at[i].Pos - at[j].Pos).magnitude is var d && d < best) { best = d; if (d < .2f) pair = $"{at[i].role} {at[i].StateName} {at[i].Pos} şerit {at[i].DoorLane}, {at[j].role} {at[j].StateName} {at[j].Pos} şerit {at[j].DoorLane}"; }
            return best;
        }

        [Test] public void Thirty_workers_come_in_one_by_one()
        {
            for (int i = 0; i < 30; i++) staff.ForceHire(i % 3 == 0 ? Role.Waiter : i % 3 == 1 ? Role.Guard : Role.Janitor);
            StaffFloor.Sync();
            Assert.GreaterOrEqual(crowd.all.Count, 30); Assert.IsTrue(crowd.all.All(a => a.Unborn), "sırası gelmeden kimse görünmez");
            float closest = float.MaxValue, t = 0;
            for (; t < 20 && crowd.all.Any(a => a.StateName == "Enter"); t += Dt) { Step(); closest = Mathf.Min(closest, Closest(2.2f)); }
            Assert.Less(t, 12, "hepsi içeride"); Assert.Greater(closest, .25f, "iç içe geçtiler: " + pair);
            Assert.IsTrue(crowd.all.All(a => a.transform.localScale.x > .5f || a.StateName != "Enter"));
        }

        [Test] public void Guests_leave_side_by_side_without_a_jam()
        {
            for (int i = 0; i < 24; i++) Guest(new Vector2(-4 + i % 6 * .8f, -2 + i / 6 * 1.2f));
            Step(); foreach (var a in crowd.all) { a.SendOut(); a.hurry = 1.8f; }
            var lanes = new HashSet<int>(); float closest = float.MaxValue, t = 0;
            for (; t < 20 && crowd.all.Any(a => a.StateName != "Exit"); t += Dt)
            {
                Step(); crowd.all.RemoveAll(a => !a); closest = Mathf.Min(closest, Closest(1.5f));
                foreach (var a in crowd.all) if (a.Passing) lanes.Add(a.DoorLane);
            }
            Assert.Less(t, 7, "kapanış süresine sığar"); Assert.AreEqual(3, lanes.Count); Assert.Greater(closest, .15f, "iç içe geçtiler: " + pair);
        }

        [Test] public void At_closing_players_get_up_a_few_at_a_time()
        {
            var tables = new[] { Put("roulette", 0, 3), Put("roulette", 0, -3) }; foreach (var p in tables) staff.Assign(staff.ForceHire(Role.Dealer), p.data.id);
            var seats = tables.SelectMany(p => p.seats).Where(s => !s.IsStaff && Agent.Reachable(s)).ToList(); Assert.Greater(seats.Count, 7);
            foreach (var s in seats) { var a = Guest(Vector2.zero); a.StartAt(s); a.Stay(100); }
            Step(); g.RoomEmpty = () => false; Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.CloseEarly();
            Assert.AreEqual(Phase.Closing, g.Phase);
            foreach (var a in crowd.all) a.SendOut();
            var up = new List<int>(); for (float t = 0; t < 2; t += Dt) { Step(); up.Add(crowd.all.Count(a => !a.Using)); }
            Assert.Less(up[2], seats.Count / 2, "hep birden kalktılar"); Assert.AreEqual(seats.Count, up[^1], "iki saniyede herkes kalkmış olur");
        }

        [Test] public void Two_people_walking_at_each_other_step_aside_and_look()
        {
            float least = float.MaxValue; int looked = 0;
            for (int n = 0; n < 6; n++)
            {
                var a = Guest(new Vector2(-3, 0)); var b = Guest(new Vector2(3, 0)); a.brain = b.brain = null; a.Step(.0001f); b.Step(.0001f);
                Assert.IsTrue(a.GoNear(new Vector2(3, 0), Act.Look, 9) && b.GoNear(new Vector2(-3, 0), Act.Look, 9));
                bool saw = false; for (int i = 0; i < 200; i++) { a.Step(Dt); b.Step(Dt); least = Mathf.Min(least, (a.Pos - b.Pos).magnitude); saw |= a.Noticing || b.Noticing; }
                if (saw) looked++; Assert.Greater(a.Pos.x, 2.5f); Assert.Less(b.Pos.x, -2.5f);
                crowd.Gone(a); crowd.Gone(b);
            }
            Assert.Greater(least, .35f, "birbirinin içinden geçti"); Assert.Greater(looked, 2, "birbirini görmedi");
        }

        [Test] public void Neighbours_at_a_table_look_at_each_other_now_and_then()
        {
            var seats = Put("roulette", 0, 0).seats.Where(s => !s.IsStaff && Agent.Reachable(s)).Take(3).ToList();
            var all = seats.Select(s => { var a = Guest(Vector2.zero); a.StartAt(s); a.Stay(1000); return a; }).ToList();
            float looking = 0, together = 0;
            for (float t = 0; t < 60; t += Dt)
            {
                foreach (var a in all) { a.Step(Dt); if (a.TryGetComponent(out Glance e) && e.enabled) e.Step(Dt); Assert.IsFalse(a.Glancing, "büyük kazanca bakıyor sanılmasın"); }
                int n = all.Count(a => a.Noticing); if (n > 0) looking += Dt; if (n > 1) together += Dt;
            }
            Assert.That(looking, Is.InRange(5f, 45f), "arada bir"); Assert.Greater(together, 1, "bakılan da döner");
        }

        [Test] public void A_guest_who_claps_or_washes_is_not_frozen()
        {
            foreach (var act in new[] { Act.Cheer, Act.Tend })
            {
                var a = Guest(new Vector2(0, 0)); a.brain = x => x.GoNear(new Vector2(1, 0), act, 8);
                int idle = 0; for (int i = 0; i < 100; i++) { a.Step(Dt); if (i > 40 && a.StateName == "Think" && a.body.act != act) idle++; }
                Assert.AreEqual(0, idle, act + ": boş dikildi"); crowd.Gone(a);
            }
        }

        [Test] public void Hands_played_while_away_from_the_table_do_not_freeze_the_guest()
        {
            var a = Guest(Vector2.zero); int asked = 0; a.brain = x => { asked++; x.Halt(Act.Idle, .1f); };
            for (int i = 0; i < 100; i++) { a.Step(Dt); if (i % 20 == 0) a.Stay(2.4f); }
            Assert.Greater(asked, 20, "hesaptaki eller ayaktakini bekletti");
        }

        [Test] public void Neighbours_are_found_through_the_grid_and_forgotten_when_gone()
        {
            var a = Guest(new Vector2(1, 1)); var b = Guest(new Vector2(1.5f, 1.2f)); var c = Guest(new Vector2(6, -5)); var near = new List<Agent>();
            crowd.Near(a.Pos, near); CollectionAssert.AreEquivalent(new[] { a, b }, near);
            crowd.Gone(b); crowd.Near(a.Pos, near); CollectionAssert.AreEquivalent(new[] { a }, near);
            crowd.Near(c.Pos, near); CollectionAssert.AreEquivalent(new[] { c }, near);
        }

        [Test] public void Old_modes_keep_the_single_door_line()
        {
            Game.Close(); Assert.IsFalse(GameMode.HouseEdge);
            var a = Guest(crowd.DoorOutside, false); var b = Guest(crowd.DoorOutside, false);
            Assert.IsFalse(a.Unborn || b.Unborn); Assert.AreEqual(a.Pos, b.Pos); Assert.AreEqual(crowd.DoorOutside, a.Pos); Assert.AreEqual(0, a.DoorLane);
        }
    }
}
