using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Testlerde kullanılan sahte anlık olay.
    public class FakeInstant : InstantEvent
    {
        public string id = "1.5", grows;
        public float seconds = 20, chance;
        public Role[] helpers = new Role[0];
        public bool alone = true, can = true;
        public int cost, solved, missed;
        public Action<Live> place = e => e.spot = new Vector2(3, 2);

        public FakeInstant() { }
        public FakeInstant(string id) => this.id = id;

        public override string Id => id;
        public override Ico Icon => Ico.Bang;
        public override float Seconds => seconds;
        public override float Chance => chance;
        public override Role[] Helpers => helpers;
        public override bool Alone => alone;
        public override Act Work => Act.Fix;
        public override int Cost(Live e) => cost;
        public override string GrowsInto => grows;
        public override bool CanHappen() => can;
        public override bool Place(Live e) { if (e.agent == null && e.spot == default) place(e); return true; }
        public override void Solved(Live e) => solved++;
        public override void Missed(Live e) => missed++;
    }

    public class EventInstantTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd;

        [SetUp] public void Up()
        {
            oldWorld = World.I; oldCrowd = Crowd.I;
            World.I = null; Crowd.I = null;
        }

        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            World.I = oldWorld; Crowd.I = oldCrowd;
        }

        static Events Night(out Game g, params GameEvent[] list)
        {
            var events = new Events(list);
            g = Make.Day(events);
            Assert.IsTrue(g.OpenNight());
            return events;
        }

        /// İnsanları yürütülebilen bir salon ve personelli bir gece.
        Events Hall(out Game g, out Staff staff, Role role, params GameEvent[] list)
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>();
            crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            var events = new Events(list);
            staff = new Staff(); g = Make.Day(staff, events);
            world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
            world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
            staff.ForceHire(role);
            StaffFloor.Sync(true);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            return events;
        }

        void Run(Game g, float seconds)
        {
            for (float t = 0; t < seconds; t += .05f)
            {
                g.Tick(.05f);
                if (!crowd) continue;
                foreach (var a in crowd.all.ToArray()) a.Step(.05f);
            }
        }

        [Test] public void Nobody_helps_so_the_click_solves_it()
        {
            var fake = new FakeInstant { helpers = new[] { Role.Janitor } };
            var e = Night(out var g, fake);
            var live = e.Start("1.5");
            Assert.IsNotNull(live);
            Assert.IsNull(e.Start("1.5"), "aynı olay bir kere");
            Run(g, 5);
            Assert.AreEqual(1, e.Lives.Count);
            e.Attend(live);
            Assert.AreEqual(1, fake.solved);
            Assert.IsEmpty(e.Lives);
            e.Attend(live);
            Assert.AreEqual(1, fake.solved);
        }

        [Test] public void The_nearest_free_worker_goes_and_solves_it()
        {
            var fake = new FakeInstant { helpers = new[] { Role.Technician, Role.Janitor }, alone = false };
            var e = Hall(out var g, out var staff, Role.Janitor, fake);
            var live = e.Start("1.5");
            e.Attend(live);
            Assert.IsNotNull(live.helper);
            Assert.AreEqual(Role.Janitor, live.helper.role);
            e.Attend(live);
            float left = live.left;
            Run(g, 1);
            Assert.AreEqual(left, live.left, "yoldayken süre durur");
            Run(g, 20);
            Assert.AreEqual(1, fake.solved);
            Assert.IsEmpty(e.Lives);
        }

        [Test] public void A_suitable_worker_goes_alone_after_a_moment()
        {
            var fake = new FakeInstant { helpers = new[] { Role.Janitor }, cost = 100 };
            var e = Hall(out var g, out _, Role.Janitor, fake);
            var live = e.Start("1.5");
            int cash = g.Cash;
            Run(g, 2);
            Assert.IsNull(live.helper);
            Run(g, 2);
            Assert.IsNotNull(live.helper);
            Run(g, 20);
            Assert.AreEqual(1, fake.solved);
            Assert.AreEqual(cash, g.Cash, "personel kendisi yaparsa bedel yok");
        }

        [Test] public void Time_runs_out_and_it_is_missed()
        {
            var fake = new FakeInstant { seconds = 10 };
            var e = Night(out var g, fake);
            e.Start("1.5");
            Run(g, 9);
            Assert.AreEqual(0, fake.missed);
            Run(g, 2);
            Assert.AreEqual(1, fake.missed);
            Assert.IsEmpty(e.Lives);
        }

        [Test] public void A_missed_one_grows_into_the_next_and_then_a_card()
        {
            var first = new FakeInstant("1.1") { seconds = 5, grows = "1.2" };
            var second = new FakeInstant("1.2") { seconds = 5, grows = "1.3" };
            var card = new FakeCard("1.3");
            var e = Night(out var g, first, second, card);
            var a = e.Start("1.1");
            Run(g, 6);
            var b = e.Lives.Single();
            Assert.AreSame(second, b.what);
            Assert.AreEqual(a.spot, b.spot);
            Run(g, 6);
            Assert.IsEmpty(e.Lives);
            Assert.AreSame(card, e.Card?.what);
            Assert.IsTrue(Sim.Hold);
        }

        [Test] public void The_timer_goes_on_when_the_helper_is_fired()
        {
            var fake = new FakeInstant { helpers = new[] { Role.Janitor }, alone = false, seconds = 8 };
            var e = Hall(out var g, out var staff, Role.Janitor, fake);
            var live = e.Start("1.5");
            e.Attend(live);
            Run(g, .5f);
            staff.Fire(staff.All.Single(w => w.Role == Role.Janitor));
            StaffFloor.Sync(true);
            // çıkan beden edit modunda yok edilemez, bundan sonra yalnız oyun saati ilerler
            g.Tick(1);
            Assert.IsTrue(live.helper == null);
            Assert.Less(live.left, 8);
            g.Tick(10);
            Assert.AreEqual(0, fake.solved);
            Assert.AreEqual(1, fake.missed);
        }

        [Test] public void Without_the_money_nothing_happens()
        {
            var fake = new FakeInstant { cost = 100000 };
            var e = Night(out var g, fake);
            var live = e.Start("1.5");
            int cash = g.Cash;
            e.Attend(live);
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(0, fake.solved);
            Assert.AreEqual(1, e.Lives.Count);
            fake.cost = 100;
            e.Attend(live);
            Assert.AreEqual(cash - 100, g.Cash);
            Assert.AreEqual(1, fake.solved);
        }

        [Test] public void It_disappears_with_its_guest_and_at_the_end_of_the_night()
        {
            var guest = new GameObject("guest").AddComponent<Agent>();
            var first = new FakeInstant("1.1") { place = x => x.agent = guest };
            var second = new FakeInstant("1.5");
            var e = Night(out var g, first, second);
            e.Start("1.1"); e.Start("1.5");
            Object.DestroyImmediate(guest.gameObject);
            Run(g, .1f);
            Assert.AreSame(second, e.Lives.Single().what);
            g.SkipNight();
            Assert.IsEmpty(e.Lives);
            Assert.AreEqual(0, first.missed + second.missed + first.solved + second.solved);
        }

        [Test] public void A_chance_event_comes_during_the_night_if_it_still_can()
        {
            var sure = new FakeInstant("1.5") { chance = 1, seconds = 100 };
            var never = new FakeInstant("1.1") { chance = 1, can = false };
            var e = Night(out var g, sure, never);
            Run(g, 5);
            Assert.IsEmpty(e.Lives);
            Run(g, 56);
            Assert.AreSame(sure, e.Lives.Single().what);
        }

        [Test] public void Skipped_nights_have_no_instants()
        {
            var fake = new FakeInstant { chance = 1, seconds = 1 };
            var e = new Events(fake);
            var g = Make.Day(e);
            Assert.IsNull(e.Start("1.5"), "gündüz başlamaz");
            g.SkipNight();
            Assert.IsEmpty(e.Lives);
            Assert.AreEqual(0, fake.missed);
        }

        [Test] public void Table_dispute_requires_boss_decision_even_with_full_staff()
        {
            var events = new Events(new TableDisputeEvent(), new TableDisputeCard());
            var staff = new Staff();
            var g = Make.Map(staff, events, new NightShift(), new Guests());
            g.MoveIn(Make.Room(2), 0);
            g.Set(Stat.Cash, 5000, "test");
            var slot = Catalog.Get("slot").NewData(); slot.id = 1;
            g.Venue.hall.items.Add(slot);
            foreach (Role r in new[] { Role.Guard, Role.Waiter, Role.Janitor, Role.Technician, Role.Doorman, Role.Manager })
                staff.ForceHire(r);

            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            var sim = g.Find<NightShift>().Sim;
            var guest = sim.Bring(GuestType.Gambler, 1).Single();
            guest.table = sim.Plan.tables[0];

            var live = events.Start("1.6");
            Assert.IsNotNull(live);
            Assert.IsFalse(live.Quiet, "tam kadro olsa da personel çözemez");
            Assert.IsNull(live.helper);

            Run(g, 5);
            Assert.AreSame(live, events.Lives.Single(), "beklerken kimse otomatik gitmez");

            float trust = g.Get(Stat.Trust);
            events.Attend(live);
            Assert.IsEmpty(events.Lives);
            Assert.IsNotNull(events.Card);
            Assert.AreEqual("1.7", events.Card.what.Id);
            events.Pick("pay");
            events.Continue();
            Assert.Greater(g.Get(Stat.Trust), trust);
        }
    }
}
