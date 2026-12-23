using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Baskın söylentisi, erken kapanış, vergi müfettişi ve sivil polis rozeti (#335).
    public class InspectionTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g; Events events; Police police; Staff staff; Goals goals;

        [SetUp] public void Up() { oldWorld = World.I; oldCrowd = Crowd.I; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; World.I = oldWorld; Crowd.I = oldCrowd; }

        void Open(int tier = 2, int night = 10, int seed = 7, int cash = 20000, float heat = 90, int slots = 0, params GameSystem[] more)
        {
            events = new Events(new RumourEvent(), new TaxEvent(), new RaidEvent(), new CommissionerEvent());
            police = new Police(); staff = new Staff(); goals = new Goals();
            g = Make.Map(more.Concat(new GameSystem[] { events, police, staff, goals }).ToArray());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            g.Core.night = night;
            for (int i = 0; i < slots; i++)
            {
                var d = Catalog.Get("slot").NewData();
                d.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(d);
            }
            g.Set(Stat.Cash, cash, "test");
            g.Set(Stat.Heat, heat, "test");
        }

        void Night() { Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.Tick(1); }
        void Rumour() { Assert.IsNull(events.Try("5.3")); }
        void Answer(string key) { events.Pick(key); events.Continue(); }
        Choice Option(string key) => events.Card.choices.Single(c => c.key == key);

        /// Gecenin sonuna kadar; baskın kartı gelirse true.
        bool Raided()
        {
            while (g.Phase == Phase.Night && events.Card == null) g.Tick(2);
            bool raid = events.Card?.what is RaidEvent;
            Sim.Hold = false;
            return raid;
        }

        /// Ayrı ayrı gecelerde kaç baskın gelir? answer null: söylenti hiç gelmez.
        int Raids(string answer, int nights = 600)
        {
            int raids = 0;
            for (int seed = 0; seed < nights; seed++)
            {
                Open(seed: seed * 7919);
                Night();
                if (answer != null)
                {
                    Rumour();
                    Answer(answer);
                }
                if (Raided()) raids++;
            }
            return raids;
        }

        /// Söylentisiz gecede baskın planlanan bir tohum.
        int RaidSeed()
        {
            for (int seed = 0; ; seed++)
            {
                Open(seed: seed);
                Night();
                if (Raided()) return seed;
            }
        }

        float Line(Stat stat, string why) => g.Core.today.lines.Where(l => l.stat == stat && l.why == why).Sum(l => l.amount);
        static float ReportLine(NightReport r, string why) => r.lines.Where(l => l.stat == Stat.Cash && !l.day && l.why == why).Sum(l => l.amount);

        // ---------- erken kapanış ----------
        [Test] public void Closing_early_ends_the_night_without_a_raid()
        {
            Open(seed: RaidSeed());
            Night();
            Rumour();
            events.Pick("close");
            Assert.AreEqual(Phase.Report, g.Phase);
            Assert.AreEqual(0, g.CountOf(Police.Counter));
            Assert.IsNull(events.Card);
        }

        [Test] public void The_report_adds_up_after_closing_early()
        {
            Open(slots: 8, heat: 50, more: new GameSystem[] { new NightShift(), new Costs(), new Heat() });
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 400; i++) g.Tick(.05f);
            Rumour();
            events.Pick("close");
            Assert.AreEqual(Phase.Report, g.Phase);
            var sheet = new ReportSheet(g.Report);
            Assert.AreEqual(g.Report.end[0] - g.Report.start[0], sheet.total);
            Assert.AreEqual(sheet.total, sheet.income.Concat(sheet.costs).Concat(sheet.events).Sum(r => r.amount) + sheet.shopping);
        }

        [Test] public void Nothing_fires_after_closing_early()
        {
            Open(seed: RaidSeed());
            bool empty = false;
            g.RoomEmpty = () => empty;
            Night();
            Rumour();
            Assert.IsTrue(events.Open("5.5"), "sıraya girmedi");
            events.Pick("close");
            Assert.AreEqual(Phase.Closing, g.Phase);
            Assert.IsNotNull(events.Card.result, "sonuç yazısı görünür");
            events.Continue();
            Assert.IsNull(events.Card);
            for (int i = 0; i < 40; i++)
            {
                g.Tick(.1f);
                Assert.IsNull(events.Card);
                Assert.IsEmpty(events.Lives);
            }
            empty = true;
            g.Tick(.1f);
            Assert.AreEqual(Phase.Report, g.Phase);
            Assert.AreEqual(0, g.CountOf(Police.Counter));
        }

        [Test] public void Rent_is_paid_once()
        {
            Open(more: new GameSystem[] { new Costs() });
            g.RoomEmpty = () => false;
            Night();
            Rumour();
            Answer("close");
            g.CloseEarly();
            for (int i = 0; i < 400 && g.Phase != Phase.Report; i++) g.Tick(.1f);
            Assert.AreEqual(Phase.Report, g.Phase);
            g.CloseEarly();
            Assert.AreEqual(-CostNumbers.Rent[1], ReportLine(g.Report, Costs.Rent));
        }

        // ---------- söylenti ----------
        [Test] public void The_rumour_doubles_the_chance()
        {
            int quiet = Raids(null), risk = Raids("risk");
            Assert.That(quiet, Is.InRange(75, 140)); // %18
            Assert.That(risk, Is.InRange(quiet * 17 / 10, quiet * 23 / 10)); // %36
        }

        [Test] public void Paying_lowers_it_and_the_heat()
        {
            Open();
            Night();
            Rumour();
            float heat = g.Get(Stat.Heat);
            int price = PoliceNumbers.Haydar[1], cash = g.Cash;
            Assert.AreEqual(price, Option("pay").cost);
            events.Pick("pay");
            Assert.AreEqual(cash - price, g.Cash);
            Assert.AreEqual(heat - PoliceNumbers.BribeHeat(price), g.Get(Stat.Heat), .001f);
            // ısı 80'de %18'in çeyreği
            Assert.That(Raids("pay"), Is.InRange(12, 45));
        }

        [Test] public void The_quiet_nights_goal_makes_the_bribe_stronger()
        {
            Open();
            Assert.IsTrue(goals.Reach(VenueDefs.FiveQuietNights));
            g.Set(Stat.Heat, 90, "test");
            Night();
            Rumour();
            events.Pick("pay");
            Assert.AreEqual(90 - PoliceNumbers.BribeHeat(PoliceNumbers.Haydar[1], true), g.Get(Stat.Heat), .001f);
        }

        [Test] public void A_rumour_never_follows_a_raid()
        {
            Open();
            Night();
            Assert.IsNull(events.Try("5.4"));
            Answer("lawyer");
            var rumour = (RumourEvent)events.Find("5.3");
            Assert.IsFalse(police.CanRumour);
            Assert.IsFalse(rumour.CanHappen());
            Assert.AreEqual("This cannot happen now", events.Try("5.3"));
        }

        [Test] public void Nights_without_a_rumour_are_unchanged()
        {
            int raids = 0;
            for (int seed = 0; seed < 100; seed++)
            {
                Open(seed: seed);
                // baskının eski zarı: önce şans, tutarsa saat
                var d = g.Dice("raid");
                float at = d.NextDouble() < PoliceNumbers.RaidChance(90) ? Mathf.Lerp(PoliceNumbers.RaidFrom, PoliceNumbers.RaidTo, (float)d.NextDouble()) : -1;
                g.OpenNight();
                while (g.Phase == Phase.Night && events.Card == null) g.Tick(.5f);
                if (at < 0) Assert.IsNull(events.Card);
                else
                {
                    Assert.IsInstanceOf<RaidEvent>(events.Card.what);
                    Assert.That(g.Clock, Is.InRange(at - .001f, at + .5f));
                    raids++;
                }
                Sim.Hold = false;
            }
            Assert.Greater(raids, 0);
        }

        [Test] public void The_first_venue_hears_no_rumour()
        {
            int Heard(int tier)
            {
                Open(tier: tier, night: 4, heat: 40);
                var alone = new Events(new RumourEvent());
                g = Make.Map(alone, new Police());
                g.Core.seed = 3;
                g.MoveIn(Make.Room(tier), 0);
                for (int night = 0; night < 40; night++)
                {
                    g.Set(Stat.Heat, 40, "test");
                    Make.PlayNight(g);
                    Sim.Hold = false;
                    g.NextDay();
                }
                return alone.TimesSeen("5.3");
            }
            Assert.AreEqual(0, Heard(1));
            Assert.Greater(Heard(2), 0);
        }

        // ---------- vergi müfettişi ----------
        [Test] public void Books_need_an_accountant()
        {
            Open();
            Assert.IsNull(events.Try("5.5"));
            Assert.AreEqual("You need an accountant for this.", Option("books").why);
            Answer("fine");
            staff.ForceHire(Role.Accountant);
            Assert.IsNull(events.Try("5.5"));
            Assert.IsNull(Option("books").why);
            Assert.AreEqual(0, Option("books").cost);
            int cash = g.Cash;
            float heat = g.Get(Stat.Heat);
            events.Pick("books");
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(heat, g.Get(Stat.Heat));
        }

        [TestCase(2, 600)] [TestCase(3, 1500)] public void The_fine_and_the_bribe(int tier, int fine)
        {
            Open(tier: tier, heat: 50);
            Assert.IsNull(events.Try("5.5"));
            int cash = g.Cash;
            Answer("fine");
            Assert.AreEqual(cash - fine, g.Cash);
            Assert.AreEqual(50, g.Get(Stat.Heat), .001f);

            Assert.IsNull(events.Try("5.5"));
            Answer("bribe");
            Assert.AreEqual(cash - fine - fine / 2, g.Cash);
            Assert.AreEqual(50 + PoliceNumbers.TaxBribeHeat, g.Get(Stat.Heat), .001f);
            Assert.AreEqual(PoliceNumbers.TaxBribeHeat, Line(Stat.Heat, "Bribed the inspector"), .001f);
        }
    }
}
