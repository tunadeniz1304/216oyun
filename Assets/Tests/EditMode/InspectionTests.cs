using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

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
            Assert.AreEqual(heat - PoliceNumbers.BribeHeat(2), g.Get(Stat.Heat), .001f);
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
            Assert.AreEqual(90 - PoliceNumbers.BribeHeat(2, true), g.Get(Stat.Heat), .001f);
        }

        /// Necmi tehlike kadar kesin konuşur (#445).
        [Test] public void The_rumour_sounds_as_sure_as_the_danger_is()
        {
            var said = new List<string>();
            foreach (var (heat, level) in new[] { (30, 0), (59, 0), (70, 1), (90, 1), (100, 2) })
            {
                Assert.AreEqual(level, PoliceNumbers.RumourLevel(heat), $"ısı {heat}");
                Open(heat: heat); Night(); Rumour(); string first = events.Card.line; Answer("risk");
                Assert.AreEqual(events.Find("5.3").Text.intros[level], first);
                Rumour(); Assert.AreNotEqual(first, events.Card.line, "ikinci gelişinde başka cümle"); said.Add(first); said.Add(events.Card.line); Sim.Hold = false; Game.Close();
            }
            Assert.AreEqual(6, said.Distinct().Count()); StringAssert.Contains("Probably nothing", said[0]); StringAssert.Contains("I am sure", said[^2]);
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
        }

        /// Defterin tutma şansı muhasebecinin yeteneğiyle artar (#1167); tutmazsa iki kat ceza ve ısı gelir (#1235).
        [TestCase(1, .55f)] [TestCase(3, .725f)] [TestCase(5, .9f)] public void The_books_are_as_good_as_the_accountant(int skill, float chance)
        {
            int won = 0; const int runs = 200;
            for (int seed = 0; seed < runs; seed++)
            {
                Open(tier: 2, heat: 50, seed: seed * 31);
                staff.ForceHire(Role.Accountant).skill = skill;
                Assert.IsNull(events.Try("5.5"));
                Assert.AreEqual(chance, Option("books").chance.Value, .001f);
                int cash = g.Cash;
                events.Pick("books");
                bool ok = events.Card.result == EventTexts.Get("5.5").Option("books").result;
                if (ok) won++; else Assert.AreEqual(EventTexts.Get("5.5").Option("books").fail, events.Card.result);
                Assert.AreEqual(cash - (ok ? 0 : 1600), g.Cash);
                Assert.AreEqual(50 + (ok ? 0 : PoliceNumbers.BooksHeat), g.Get(Stat.Heat), .001f);
                Sim.Hold = false;
            }
            Assert.AreEqual(chance, won / (float)runs, .1f);
        }

        /// Tek doğru cevap yok (#1235): acemi muhasebecinin defteri rüşvetten pahalıya gelir, iyisininki ucuza. Süre dolunca kârlı olan seçilir.
        [TestCase(1, false)] [TestCase(2, false)] [TestCase(3, true)] [TestCase(5, true)] public void The_books_pay_only_with_a_good_accountant(int skill, bool books)
        {
            Open(tier: 2, heat: 50); staff.ForceHire(Role.Accountant).skill = skill;
            Assert.IsNull(events.Try("5.5"));
            float Price(string key)
            {
                var o = Option(key); float lost = o.failEffects.Where(e => e.stat == Stat.Cash).Sum(e => -e.amount);
                return o.chance is { } p ? p * o.cost + (1 - p) * lost : o.cost;
            }
            Assert.AreEqual(books, Price("books") < Price("bribe"), $"defter ${Price("books")}, rüşvet ${Price("bribe")}");
            Assert.Less(Price("bribe"), Price("fine")); Assert.IsEmpty(Option("fine").effects, "ceza ısı getirmez, sürprizi yok");
            Assert.AreEqual(books ? "books" : "bribe", events.TimeoutChoice.key);
        }

        /// Haydar yalnız var olan ısıyı indirir: kart gerçek düşüşü yazar, ısı yokken para almaz (#1167).
        [TestCase(0, 0)] [TestCase(4, 4)] [TestCase(50, 10)] public void Haydar_sells_only_the_heat_there_is(float heat, float drop)
        {
            Open(tier: 2, heat: heat);
            Assert.IsNull(events.Open("5.1") ? null : "kart açılmadı");
            var pay = Option("pay");
            Assert.AreEqual(drop == 0 ? "No Heat to lower" : null, pay.why);
            if (drop == 0) // ödenemeyen kartta reddetmek de ısı getirmez (#1235)
            {
                Assert.IsEmpty(pay.effects);
                Assert.IsFalse(Option("refuse").effects.Any(e => e.stat == Stat.Heat));
                events.Pick("refuse");
                Assert.AreEqual(0, g.Get(Stat.Heat)); Assert.AreEqual(CommissionerEvent.ColdResult, events.Card.result);
                return;
            }
            Assert.AreEqual(PoliceNumbers.RefuseHeat, Option("refuse").effects.Single(e => e.stat == Stat.Heat).amount);
            Assert.AreEqual(-drop, pay.effects.Single().amount, .001f);
            events.Pick("pay");
            Assert.AreEqual(heat - drop, g.Get(Stat.Heat), .001f);
        }

        [TestCase(2, 800)] [TestCase(3, 4000)] public void The_fine_is_paid_and_brings_no_heat(int tier, int fine)
        {
            Open(tier: tier, heat: 50);
            Assert.IsNull(events.Try("5.5"));
            int cash = g.Cash;
            Answer("fine");
            Assert.AreEqual(cash - fine, g.Cash);
            Assert.AreEqual(50, g.Get(Stat.Heat), .001f);
        }

        /// Tutan rüşvet cezanın yarısı ve 4 ısı; tutmayanda zarf geri gelir, ceza ve 8 ısı kalır (#418).
        [Test] public void The_bribe_is_a_gamble()
        {
            int won = 0; const int runs = 200;
            for (int seed = 0; seed < runs; seed++)
            {
                Open(tier: 2, heat: 50, seed: seed * 31);
                Assert.IsNull(events.Try("5.5"));
                Assert.AreEqual(.7f, Option("bribe").chance); Assert.AreEqual(400, Option("bribe").cost);
                int cash = g.Cash;
                events.Pick("bribe");
                bool ok = events.Card.result == EventTexts.Get("5.5").Option("bribe").result;
                if (ok) won++; else Assert.AreEqual(EventTexts.Get("5.5").Option("bribe").fail, events.Card.result);
                Assert.AreEqual(cash - (ok ? 400 : 800), g.Cash);
                Assert.AreEqual(50 + (ok ? PoliceNumbers.TaxBribeHeat : PoliceNumbers.TaxRefusedHeat), g.Get(Stat.Heat), .001f);
                Sim.Hold = false;
            }
            Assert.AreEqual(PoliceNumbers.TaxBribeChance, won / (float)runs, .1f);
        }

        /// #402: parası olmayan "Let it go" deyip bedava geçemez.
        [TestCase(0)] [TestCase(399)] [TestCase(400)] public void Without_the_money_the_fine_is_still_paid(int cash)
        {
            Open(tier: 2);
            g.Set(Stat.Cash, cash, "test");
            Assert.IsNull(events.Try("5.5"));
            Assert.IsFalse(events.Card.stuck); Assert.IsNull(Option("fine").why); Assert.AreEqual(cash < 400 ? "Not enough cash" : null, Option("bribe").why);
            events.Continue(); Assert.IsNotNull(events.Card, "cevapsız kapanmaz");
            Answer("fine");
            Assert.AreEqual(cash - 800, g.Cash); Assert.IsNull(events.Card);
        }

        // ---------- 5.2 rozet ----------
        class Brawl : BrawlEvent { public override float Chance => 0; }

        NightShift shift; HiddenGuests hidden;

        /// Kapıları açık, masaları dolu bir 2. mekân; kendiliğinden sivil polis ve hileci gelmez.
        void Hall(int doorman)
        {
            events = new Events(new OfficerEvent(), new Brawl(), new BrawlCard());
            staff = new Staff(); shift = new NightShift(); hidden = new HiddenGuests();
            var mix = new Probe { mods = m => { m.Times(Guests.PullOf(GuestType.Cheat), 0, "test"); m.Times(Guests.PullOf(GuestType.Undercover), 0, "test"); } };
            g = Make.Map(staff, new Wear(), shift, hidden, events, mix);
            g.Core.seed = 1;
            g.MoveIn(Make.Room(2), 0);
            for (int i = 0; i < 12; i++)
            {
                var d = Catalog.Get("slot").NewData();
                d.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(d);
            }
            g.Set(Stat.Cash, 50000, "test");
            if (doorman > 0) staff.ForceHire(Role.Doorman).skill = doorman;
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            Run(30);
            foreach (var x in shift.Sim.Inside) { x.wallet = 100000; x.mood = 100; }
        }

        void Run(float seconds) { for (float t = 0; t < seconds && g.Phase == Phase.Night; t += .05f) g.Tick(.05f); }
        /// Son oturanlardan biri sivil polis olur; kavga ilk oturanlardan çıkar.
        Guest Cop()
        {
            var cop = shift.Sim.Inside.Last(x => x.table != null && x.hands > 0);
            cop.kind = GuestType.Undercover;
            return cop;
        }
        Live Badge() => events.Lives.FirstOrDefault(l => l.what is OfficerEvent);
        float Seen() => Line(Stat.Heat, "Undercover officer");

        [Test] public void A_doorman_spots_the_officer()
        {
            Hall(doorman: 5);
            Assert.IsNull(Badge());
            var cop = Cop();
            Run(1);
            Assert.AreSame(cop, Badge()?.guest);
            Run(5);
            Assert.AreSame(cop, Badge()?.guest, "rozetin süresi dolmaz");
            Assert.AreEqual(1, events.Lives.Count(l => l.what is OfficerEvent));
        }

        [Test] public void Without_a_doorman_no_badge()
        {
            Hall(doorman: 0);
            Cop();
            Run(5);
            Assert.IsNull(Badge());
            CollectionAssert.IsEmpty(hidden.Known);
        }

        [Test] public void A_click_does_not_remove_the_officer()
        {
            Hall(doorman: 5);
            var cop = Cop();
            Run(1);
            var badge = Badge();
            var body = new GameObject("cop").AddComponent<Agent>();
            badge.agent = body;
            events.Attend(badge);
            Assert.IsFalse(events.Clicked(body), "tıklama müşteri kartına geçer");
            Assert.AreSame(badge, Badge());
            Assert.AreEqual(Leave.None, cop.why);
            badge.agent = null;
            Object.DestroyImmediate(body.gameObject);
        }

        [Test] public void The_badge_ends_when_the_officer_leaves()
        {
            Hall(doorman: 5);
            var cop = Cop();
            Run(1);
            shift.Sim.SendAway(cop);
            Run(.1f);
            Assert.IsNull(Badge());
            Assert.AreEqual(0, Seen());
        }

        [Test] public void Trouble_with_the_badge_on_costs_heat_once()
        {
            Hall(doorman: 5);
            var cop = Cop();
            Run(1);
            Assert.IsNotNull(Badge());
            Assert.IsNotNull(events.Start("1.2"));
            Run(HiddenNumbers.SeeSeconds + 1);
            Assert.AreEqual(HiddenNumbers.SeenHeat, Seen());
            Assert.AreEqual(Leave.SentAway, cop.why);
            Assert.IsNull(Badge());
        }

        [Test] public void Other_instant_events_still_answer_clicks()
        {
            Hall(doorman: 5);
            var brawl = events.Start("1.2");
            var body = new GameObject("brawler").AddComponent<Agent>();
            brawl.agent = body;
            Assert.IsTrue(events.Clicked(body));
            CollectionAssert.DoesNotContain(events.Lives.ToList(), brawl);
            Object.DestroyImmediate(body.gameObject);
        }
    }
}
