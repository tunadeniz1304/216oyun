using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.Tests
{
    /// Salon krizleri: 1.1 sarhoş, 1.2 kavga, 1.3 masada kavga.
    public class HallEventsTests
    {
        /// Testin ortasında kendiliğinden olay gelmesin.
        class Drunk : DrunkEvent { public override float Chance => 0; }
        class Brawl : BrawlEvent { public override float Chance => 0; }

        World oldWorld; Crowd oldCrowd; World world; Crowd crowd;
        Game g; Events events; Staff staff; NightShift shift;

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

        /// Slotlu bir salonda açılmış gece. scene: insanlar yürür, floor: müşterilerin bedeni olur.
        void Open(bool bar = true, int slots = 12, bool scene = false, bool floor = false, bool guard = false, int tier = 1)
        {
            if (scene)
            {
                world = World.I = new GameObject("TestWorld").AddComponent<World>();
                crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            }
            events = new Events(new Drunk(), new Brawl(), new BrawlCard());
            staff = new Staff();
            shift = new NightShift();
            g = floor ? Make.Map(staff, shift, new NightFloor(), events) : Make.Map(staff, shift, events);
            g.MoveIn(Make.Room(tier), 0);
            var items = g.Venue.hall.items;
            for (int i = 0; i < slots; i++) Add("slot", i + 1);
            if (bar) { Add("bar", 100); staff.ForceHire(Role.Bartender); }
            if (guard) staff.ForceHire(Role.Guard);
            if (scene)
            {
                world.data = g.Venue.hall; world.data.room.w = 14; world.data.room.d = 12;
                world.nav.Rebuild(world.data.room, world.items.Values.SelectMany(p => p.NavBlocks()));
                StaffFloor.Sync(true);
            }
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
        }

        void Add(string type, int id)
        {
            var d = Catalog.Get(type).NewData(); d.id = id; g.Venue.hall.items.Add(d);
        }

        void Run(float seconds)
        {
            for (float t = 0; t < seconds; t += .05f)
            {
                g.Tick(.05f);
                if (!crowd) continue;
                foreach (var a in crowd.all.ToArray()) a.Step(.05f);
            }
        }

        /// Masalarda birkaç kişi otursun.
        void Fill(float seconds = 12)
        {
            Run(seconds);
            Assert.GreaterOrEqual(Night.Inside.Count(x => x.table != null), 2);
        }

        /// Bakılana kadar parası ve keyfi bitmesin.
        static void Keep(Guest x) { x.wallet = 100000; x.mood = 100; }

        [Test] public void No_bar_no_drunk()
        {
            Open(bar: false);
            Fill();
            Assert.IsNull(events.Start("1.1"));
            Assert.IsFalse(events.Find("1.1").CanHappen());
        }

        [Test] public void The_drunk_is_walked_out_when_someone_comes()
        {
            Open();
            Fill();
            var live = events.Start("1.1");
            Assert.IsNotNull(live);
            var who = live.guest;
            events.Attend(live);
            Assert.AreEqual(Leave.SentAway, who.why);
            Assert.IsEmpty(events.Lives);
        }

        [Test] public void A_drunk_left_alone_becomes_a_fight_and_then_a_card()
        {
            Open();
            Fill();
            var live = events.Start("1.1");
            var who = live.guest;
            Keep(who);
            Run(HallTuning.DrunkSeconds + 1);
            var fight = events.Lives.Single();
            Assert.AreEqual("1.2", fight.what.Id);
            Assert.AreEqual(Leave.SentAway, who.why);
            Run(HallTuning.FightSeconds + 1);
            Assert.IsEmpty(events.Lives);
            Assert.AreEqual("1.3", events.Card?.what.Id);
        }

        [Test] public void A_guard_breaks_up_the_fight_alone()
        {
            Open(scene: true, guard: true);
            Fill();
            var live = events.Start("1.2");
            Assert.IsNotNull(live);
            Run(HallTuning.FightSeconds + 15);
            Assert.IsEmpty(events.Lives);
            Assert.IsNull(events.Card);
        }

        [Test] public void Without_a_guard_the_click_breaks_it_up()
        {
            Open(scene: true);
            Fill();
            var live = events.Start("1.2");
            Run(5);
            Assert.AreEqual(1, events.Lives.Count);
            events.Attend(live);
            Assert.IsEmpty(events.Lives);
        }

        [Test] public void A_fight_raises_heat_and_costs_reputation_once_a_night()
        {
            Open();
            Fill();
            float heat = g.Get(Stat.Heat), reputation = g.Get(Stat.Reputation);
            events.Attend(events.Start("1.2"));
            events.Attend(events.Start("1.2"));
            Assert.AreEqual(heat + HallTuning.FightHeat, g.Get(Stat.Heat));
            Assert.AreEqual(reputation - HallTuning.FightReputation, g.Get(Stat.Reputation));
            Assert.AreEqual(2, g.CountOf("fights"));
        }

        [Test] public void Fighters_stop_playing()
        {
            Open();
            Fill();
            var worst = Night.Inside.Where(x => x.table != null).OrderBy(x => x.Net).First();
            var before = Night.Inside.ToArray();
            events.Start("1.2");
            var gone = before.Where(x => !Night.Inside.Contains(x)).ToArray();
            Assert.AreEqual(2, gone.Length);
            CollectionAssert.Contains(gone, worst);
            foreach (var x in gone) Assert.IsNull(x.table);
        }

        [Test] public void A_lonely_drunk_just_leaves()
        {
            Open();
            Fill();
            var live = events.Start("1.1");
            var who = live.guest;
            Keep(who);
            foreach (var x in Night.Inside.ToArray()) if (x != who) Night.SendAway(x);
            // yeni gelen olmadan süre dolsun
            live.left = .01f;
            Run(.1f);
            Assert.IsEmpty(events.Lives);
            Assert.AreEqual(Leave.SentAway, who.why);
            Assert.AreEqual(0, g.CountOf("fights"));
        }

        [TestCase("police", 1)] [TestCase("pay", 1)] [TestCase("ban", 1)] [TestCase("pay", 3)]
        public void Every_answer_on_the_card_costs_something(string key, int tier)
        {
            Open(tier: tier);
            Assert.IsTrue(events.Open("1.3"));
            g.Add(Stat.Cash, 1000, "test");
            int cash = g.Cash;
            float heat = g.Get(Stat.Heat), reputation = g.Get(Stat.Reputation);
            events.Pick(key);
            if (events.Card.result == null) Assert.Fail("cevap işlenmedi");
            Assert.AreEqual(cash - (key == "pay" ? HallTuning.Damage[tier - 1] : 0), g.Cash);
            Assert.AreEqual(heat + (key == "police" ? HallTuning.PoliceHeat : 0), g.Get(Stat.Heat));
            Assert.AreEqual(reputation - (key == "ban" ? HallTuning.BanReputation : 0), g.Get(Stat.Reputation));
        }

        [Test] public void Good_security_makes_fights_rarer()
        {
            var fight = new BrawlEvent();
            staff = new Staff();
            g = Make.Day(staff, new Events(fight));
            float before = fight.Chance;
            staff.ForceHire(Role.Guard);
            Assert.Less(fight.Chance, before);
        }

        [Test] public void The_icon_goes_when_the_drunk_leaves()
        {
            Open();
            Fill();
            var live = events.Start("1.1");
            Night.SendAway(live.guest);
            Run(.1f);
            Assert.IsEmpty(events.Lives);
            Assert.AreEqual(0, g.CountOf("fights"));
        }

        [Test] public void Fighters_leave_when_the_night_ends()
        {
            Open(bar: false, scene: true, floor: true);
            Run(6); // ilk el oynanmadan: ekran simgesi istenmesin
            var before = crowd.all.ToArray();
            Assert.IsNotNull(events.Start("1.2"));
            var fighters = before.Where(a => a.role == Role.Guest && !a.wantsOut && a.brain != null).ToArray();
            Assert.GreaterOrEqual(fighters.Length, 2);
            Run(.3f);
            events.NightEnd(new NightReport());
            Assert.IsEmpty(events.Lives);
            Assert.AreEqual(2, fighters.Count(a => a.wantsOut));
        }
    }
}
