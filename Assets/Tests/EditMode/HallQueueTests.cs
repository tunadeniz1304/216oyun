using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Salon krizleri: 1.4 kapıda kuyruk.
    public class HallQueueTests
    {
        World oldWorld; Crowd oldCrowd; World world; Crowd crowd;
        Game g; Events events; NightShift shift;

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

        NightSim Night => shift.Sim;
        Guest[] Seatless => Night.Inside.Where(x => x.table == null).ToArray();

        /// Kalabalık bir gece açar, sonra bütün yerleri kapatır: gelen herkes bekler.
        void Open(bool bar = true, bool scene = false, bool sceneBar = false)
        {
            if (scene)
            {
                world = World.I = new GameObject("TestWorld").AddComponent<World>();
                crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            }
            events = new Events(new QueueEvent());
            var staff = new Staff();
            shift = new NightShift();
            var more = new Probe { mods = m => m.Times(Mod.Demand, 2, "test") };
            g = scene ? Make.Map(staff, shift, new NightFloor(), events, more) : Make.Map(staff, shift, events, more);
            g.MoveIn(Make.Room(), 0);
            for (int i = 0; i < 12; i++) Add("slot", i + 1);
            if (bar && (!scene || sceneBar)) { Add("bar", 100); staff.ForceHire(Role.Bartender); }
            if (scene)
            {
                world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
                world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
            }
            // kapıya bakan yokken birikmelerin yarısı simge olmaz (#552): ilkinin simge olduğu bir tohum
            for (g.Core.seed = 1; g.Dice("queue 0").NextDouble() >= HallTuning.QueueShownCasino; g.Core.seed++) { }
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Seats(0);
        }

        void Add(string type, int id)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; g.Venue.hall.items.Add(d);
        }

        void Seats(int n) { foreach (var t in Night.Plan.tables) t.seats = n; }

        void Run(float seconds)
        {
            for (float t = 0; t < seconds; t += .05f)
            {
                g.Tick(.05f);
                if (!crowd) continue;
                foreach (var a in crowd.all.ToArray()) a.Step(.05f);
            }
        }

        Live RunUntilQueue()
        {
            for (int i = 0; i < 1200 && events.Lives.Count == 0; i++) g.Tick(.05f);
            Assert.AreEqual(1, events.Lives.Count, "kuyruk olmadı");
            return events.Lives[0];
        }

        [Test] public void Three_waiting_guests_start_a_queue()
        {
            Open();
            var live = RunUntilQueue();
            Assert.AreEqual("1.4", live.what.Id);
            Assert.AreEqual(HallTuning.QueueLeast, Seatless.Length);
        }

        [Test] public void Without_a_bar_there_is_no_queue_event()
        {
            Open(bar: false);
            for (int i = 0; i < 400; i++) { g.Tick(.05f); Assert.IsEmpty(events.Lives); }
            Assert.IsNull(events.Start("1.4"));
        }

        [Test] public void The_queue_goes_to_the_bar_and_buys_a_drink()
        {
            Open();
            var live = RunUntilQueue();
            var waiting = Seatless;
            int drinks = Night.Drinks;
            float reputation = g.Get(Stat.Reputation);
            events.Attend(live);
            Run(.5f);
            Assert.Greater(Night.Drinks, drinks);
            Assert.AreEqual(reputation, g.Get(Stat.Reputation));
            Run(20);
            foreach (var x in waiting) CollectionAssert.Contains(Night.Inside, x, "daha sabrediyor");
        }

        [Test] public void Ignored_guests_leave_and_reputation_drops()
        {
            Open();
            RunUntilQueue();
            var waiting = Seatless;
            float reputation = g.Get(Stat.Reputation);
            Run(HallTuning.QueueSeconds + .5f);
            foreach (var x in waiting) Assert.AreEqual(Leave.NoSeat, x.why);
            Assert.AreEqual(reputation - HallTuning.QueueReputation, g.Get(Stat.Reputation));
        }

        [Test] public void A_free_seat_ends_the_queue()
        {
            Open();
            RunUntilQueue();
            Seats(2);
            Run(.5f);
            Assert.IsEmpty(events.Lives);
        }

        [Test] public void Both_lines_stay_on_the_pavement_after_buying_the_shop()
        {
            Open(scene: true);
            var hall = world.data;
            hall.room.look = 1;
            float left = -hall.room.w / 2;
            float road = Street.RoadAt(hall.room, true);
            Assert.AreEqual(left - 6.05f, road, .001f);
            Assert.AreEqual(road, Street.RoadX);
            Assert.AreEqual(left - 3.45f, Street.RoadAt(hall.room, false), .001f);
            foreach (int tier in new[] { 2, 3 })
            {
                var room = VenueDefs.Of(tier).hall().room;
                Assert.AreEqual(-room.w / 2 - 3.45f, Street.RoadAt(room, true), .001f);
            }
            hall.rooms.Add(RoomEdges.First(hall, "Front", HallPlan.ShopWidth));
            Assert.AreEqual(road, Street.RoadX);
            float door = HallPlan.DoorX(hall);
            void Check(float x) { Assert.Less(x, door); Assert.Greater(x, road + 1.82f); }
            foreach (var offset in HallTuning.Line) Check(crowd.DoorOutside.x + offset.x);
            for (int i = 0; i < FrontQueue.Length(100); i++) Check(FrontQueue.Spot(hall, i).x);
        }

        [Test] public void The_shop_walk_does_not_change_a_seeded_night()
        {
            Open();
            var hall = g.Venue.hall;
            hall.room.look = 1;
            NightSim Play()
            {
                var plan = shift.Plan();
                plan.seed = 988;
                var sim = new NightSim(plan);
                sim.Run(Tuning.NightLength);
                sim.Close();
                return sim;
            }
            var before = Play();
            hall.rooms.Add(RoomEdges.First(hall, "Front", HallPlan.ShopWidth));
            var after = Play();
            Assert.Greater(before.Guests.Count, 0);
            Assert.AreEqual((before.Take, before.Drinks, before.Mood), (after.Take, after.Drinks, after.Mood));
            CollectionAssert.AreEqual(before.Guests.Select(x => (x.hands, x.wallet, x.why)), after.Guests.Select(x => (x.hands, x.wallet, x.why)));
        }

        [TestCase(false)] [TestCase(true)]
        public void Waiting_guests_stand_outside_and_then_come_in(bool shop)
        {
            Open(scene: true);
            if (shop)
            {
                var hall = world.data;
                hall.room.look = 1;
                hall.rooms.Add(RoomEdges.First(hall, "Front", HallPlan.ShopWidth));
                world.nav.Rebuild(HallPlan.All(hall), HallPlan.Blocks(hall));
            }
            Run(12); // sabırları bitmeden: ekran simgesi istenmesin
            var queued = crowd.all.Where(a => a.waitAt != null).ToArray();
            Assert.GreaterOrEqual(queued.Length, 2);
            foreach (var a in queued)
            {
                Assert.AreEqual("Enter", a.StateName);
                Assert.Less(a.Pos.x, HallPlan.DoorX(world.data), "kapının önünde");
            }
            Assert.Greater((queued[0].waitAt.Value - queued[1].waitAt.Value).magnitude, .5f, "yan yana");
            Seats(2);
            Run(5); // ilk el oynanmadan
            for (int i = 0; shop && i < 20 && queued.Any(a => a.StateName == "Enter"); i++) Run(.5f); // dükkânın içi 2,6 m daha yürütür
            foreach (var a in queued)
            {
                Assert.IsNull(a.waitAt);
                // kapıdan geçti; sonra gezerken yine dükkâna uğrayabilir, orası da içerisi
                Assert.AreNotEqual("Enter", a.StateName, "içeride");
                Assert.Greater(a.Pos.x, HallPlan.DoorX(world.data), "içeride");
            }
        }

        [Test] public void An_agent_without_waitAt_walks_in_as_before()
        {
            Open(scene: true);
            var a = crowd.Send(Role.Guest);
            a.brain = _ => { };
            Run(6);
            Assert.AreNotEqual("Enter", a.StateName);
        }

        // ---------- personel (#435) ----------
        /// Ekrandaki salonda barla bir kuyruk: hired işe alınmış olur.
        Live QueueWith(Role hired)
        {
            Open(scene: true, sceneBar: true);
            g.Find<Staff>().ForceHire(hired);
            StaffFloor.Sync(true);
            return RunUntilQueue();
        }

        [TestCase(Role.Doorman)]
        [TestCase(Role.Manager)]
        [TestCase(Role.Waiter)] // #552
        public void A_free_owner_takes_the_queue_without_an_icon(Role role)
        {
            var live = QueueWith(role);
            Assert.IsTrue(live.Quiet, "simge çıkmaz");
            Assert.AreEqual(role, live.helper.role);
        }

        /// 20 gecede kaç kuyruk simgesi çıktı.
        int QueueIcons(int tier)
        {
            Open();
            g.Venue.tier = tier;
            int icons = 0;
            for (int night = 0; night < 20; night++)
            {
                if (night > 0) { g.NextDay(); Make.StayAshore(g); Assert.IsTrue(g.OpenNight(), g.WhyClosed()); Seats(0); }
                var seen = new HashSet<Live>();
                for (int i = 0; i < 4000 && g.Phase != Phase.Report; i++) { g.Tick(.05f); seen.UnionWith(events.Lives); }
                icons += seen.Count;
            }
            return icons;
        }

        [Test] public void In_the_casino_about_half_the_queue_icons_are_left()
        {
            int before = QueueIcons(2);
            Game.Close();
            int casino = QueueIcons(3);
            Assert.That(before, Is.InRange(12, 28), "iki birikmeden biri");
            Assert.That(casino, Is.InRange(before / 4, before * 3 / 4), $"kulüp {before}, kumarhane {casino}");
        }
    }
}
