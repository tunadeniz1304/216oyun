using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    public class StaffFloorTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd; Game g; Staff staff;

        [SetUp] public void Up()
        {
            oldWorld = World.I; oldCrowd = Crowd.I;
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            staff = new Staff(); g = Make.Day(staff);
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
            Rebuild();
        }

        [TearDown] public void Down()
        {
            Game.Close();
            Object.DestroyImmediate(crowd.gameObject); Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        PlacedItem Put(string type, int id, float x, float z)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; d.x = x; d.z = z; world.data.items.Add(d);
            var p = new GameObject(type).AddComponent<PlacedItem>(); p.transform.SetParent(world.transform);
            var (pos, rot) = world.Pose(d); p.Set(d, pos, rot, false); world.items[id] = p; Rebuild(); return p;
        }
        void Rebuild() => world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
        void Run(float seconds) { for (float t = 0; t < seconds; t += .05f) foreach (var a in crowd.all.ToArray()) a.Step(.05f); }
        Agent AgentOf(Worker w) => crowd.all.Single(a => a.worker == w);
        static Seat DealerSeat(PlacedItem p) => p.seats.Single(s => s.spec.kind == SeatKind.Dealer);

        [Test] public void Every_worker_gets_one_body_and_the_fired_one_walks_out()
        {
            var guard = staff.Hire(Role.Guard, 0);
            StaffFloor.Sync(true); StaffFloor.Sync(true);
            Assert.AreEqual(2, crowd.all.Count);
            var a = AgentOf(guard); Assert.AreEqual(Role.Guard, a.role); var worn = a.body.look; Assert.AreEqual(PersonCast.Of(guard.MakeLook()), worn.figure); worn.figure = null; Assert.AreEqual(guard.MakeLook().Key, worn.Key);
            staff.Fire(guard); StaffFloor.Sync(true);
            Assert.IsTrue(a.wantsOut);
        }

        [Test] public void Nearest_picks_the_free_one_that_is_closest()
        {
            var first = staff.Hire(Role.Guard, 0); var second = staff.Hire(Role.Guard, 0); StaffFloor.Sync(true);
            var to = new Vector2(3, 3);
            var near = new[] { AgentOf(first), AgentOf(second) }.OrderBy(a => (a.Pos - to).sqrMagnitude).ToArray();
            Assert.AreSame(near[0], staff.Nearest(Role.Guard, to));
            Assert.IsTrue(staff.Send(near[0], to, Act.Fix, 5));
            Assert.AreSame(near[1], staff.Nearest(Role.Guard, to));
            Assert.IsFalse(staff.Send(near[0], to, Act.Fix, 5), "meşgul");
            Assert.IsTrue(staff.Send(near[1], to, Act.Fix, 5));
            Assert.IsNull(staff.Nearest(Role.Guard, to));
            Assert.IsNull(staff.Nearest(Role.Technician, to));
        }

        [Test] public void Send_calls_done_once_after_the_work()
        {
            var w = staff.Hire(Role.Technician, 0); StaffFloor.Sync(true); var a = AgentOf(w);
            int done = 0; var to = new Vector2(3, 2);
            Assert.IsTrue(staff.Send(a, to, Act.Fix, 2, () => done++));
            Run(1); Assert.AreEqual(0, done);
            Run(20); Assert.AreEqual(1, done);
            Assert.AreSame(a, staff.Nearest(Role.Technician, to), "işi bitince yine boşta");
        }

        [Test] public void Done_is_not_called_when_fired_on_the_way_or_when_the_night_ends()
        {
            var w = staff.Hire(Role.Technician, 0); StaffFloor.Sync(true); var a = AgentOf(w);
            int done = 0;
            g.OpenNight();
            Assert.IsTrue(staff.Send(a, new Vector2(3, 2), Act.Fix, 3, () => done++));
            Run(1); g.SkipNight(); Run(20);
            Assert.AreEqual(0, done, "gece bitti");
            g.NextDay();
            Assert.IsTrue(staff.Send(a, new Vector2(-3, -2), Act.Fix, 3, () => done++));
            Run(.5f); staff.Fire(w); StaffFloor.Sync(true); Run(2);
            Assert.AreEqual(0, done, "kovuldu");
        }

        [Test] public void The_dealer_moves_to_the_new_table()
        {
            var first = Put("blackjack", 1, -2, 2); var second = Put("blackjack", 2, 3, -2);
            var w = staff.All[0]; staff.Assign(w, 1); StaffFloor.Sync(true); var a = AgentOf(w);
            Assert.AreSame(DealerSeat(first), a.seat); Assert.IsTrue(a.Using);
            staff.Assign(w, 2); StaffFloor.Sync(true); Run(25);
            Assert.AreSame(DealerSeat(second), a.seat); Assert.IsTrue(a.Using); Assert.IsNull(DealerSeat(first).user);
            staff.Assign(w, 0); StaffFloor.Sync(true); Run(5);
            Assert.IsNull(a.seat); Assert.IsNull(DealerSeat(second).user);
        }

        [Test] public void Idle_dealers_wait_apart()
        {
            for (int i = 0; i < 5; i++) staff.ForceHire(Role.Dealer);
            StaffFloor.Sync(true); Run(25);
            var spots = crowd.all.Select(a => a.Pos).ToArray(); Assert.AreEqual(6, spots.Length);
            for (int i = 0; i < spots.Length; i++) for (int j = 0; j < i; j++) Assert.Greater((spots[i] - spots[j]).magnitude, .3f, $"{i} ve {j}");
        }

        [Test] public void Guests_are_not_given_seats_at_a_closed_table()
        {
            var table = Put("blackjack", 1, -2, 2); Put("slot", 2, 3, -3);
            var guest = new GameObject("Guest").AddComponent<Agent>(); guest.transform.SetParent(crowd.transform); guest.Init(Role.Guest, new Vector2(0, 0), true);
            for (int i = 0; i < 40; i++) { Assert.AreNotSame(table, crowd.PickSeat(guest)?.item); Assert.AreNotSame(table, crowd.GameSeat()?.item); }
            Assert.IsNull(crowd.FreeSeat("blackjack"));
            staff.Assign(staff.All[0], 1);
            Assert.AreSame(table, crowd.FreeSeat("blackjack").item);
        }
    }
}
