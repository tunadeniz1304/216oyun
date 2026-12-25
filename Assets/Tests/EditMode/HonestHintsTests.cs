using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Söylentiden sonraki gerçek baskın riski, gece ikonunun söylediği bedel ve bodrumdaki kumarhanenin cümleleri (#597).
    public class HonestHintsTests
    {
        World oldWorld; Crowd oldCrowd;
        Game g; Events events; Police police;

        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); }

        // ---------- baskın riski ----------
        void Rumour(float heat, int tier = 2)
        {
            Game.Close(); Sim.Hold = false;
            events = new Events(new RumourEvent(), new RaidEvent()); police = new Police();
            g = Make.Map(events, police, new Staff()); g.Core.seed = 7; g.MoveIn(Make.Room(tier), 0); g.Core.night = 10;
            g.Set(Stat.Cash, 200000, "test"); g.Set(Stat.Heat, heat, "test"); Assert.IsTrue(g.OpenNight(), g.WhyClosed());
        }

        [TestCase(60, "16%")] [TestCase(100, "70%")] public void Taking_the_risk_shows_the_doubled_chance(float heat, string percent)
        {
            Rumour(heat); float before = RaidRisk.Chance(g);
            Assert.IsNull(events.Try("5.3")); events.Pick("risk"); events.Continue();
            Assert.AreEqual(before * PoliceNumbers.RumourTimes, RaidRisk.Chance(g), .0001f); StringAssert.Contains($"Raid risk tonight: {percent}", RaidRisk.Tip(g));
        }
        [Test] public void Paying_haydar_shows_a_quarter_of_the_new_chance()
        {
            Rumour(100); Assert.IsNull(events.Try("5.3")); events.Pick("pay");
            Assert.Less(g.Get(Stat.Heat), 100); Assert.AreEqual(PoliceNumbers.RaidChance(g.Get(Stat.Heat)) * PoliceNumbers.RumourPaid, RaidRisk.Chance(g), .0001f);
        }
        [Test] public void Closing_early_leaves_no_risk()
        {
            Rumour(100); g.RoomEmpty = () => false; Assert.IsNull(events.Try("5.3")); events.Pick("close");
            Assert.AreEqual(Phase.Closing, g.Phase); Assert.AreEqual("", RaidRisk.Tip(g));
        }
        [Test] public void The_rumour_is_forgotten_by_morning()
        {
            Rumour(60); float normal = RaidRisk.Chance(g); Assert.IsNull(events.Try("5.3")); events.Pick("risk"); events.Continue(); police.Rumour(0); // baskın gelmesin
            Assert.AreEqual(0, RaidRisk.Chance(g)); while (g.Phase == Phase.Night) g.Tick(.5f);
            g.NextDay(); g.Set(Stat.Heat, 60, "test"); Assert.AreEqual(normal, RaidRisk.Chance(g), .0001f);
        }
        /// Gösterilen sayı gerçekten gelen baskınların oranıdır.
        [Test] public void The_number_shown_is_the_number_of_raids()
        {
            int raids = 0; const int Nights = 400; float shown = 0;
            for (int seed = 0; seed < Nights; seed++)
            {
                Rumour(100); g.Core.seed = seed; police.NightStart(); police.Rumour(PoliceNumbers.RumourTimes); shown = RaidRisk.Chance(g);
                while (g.Phase == Phase.Night && !police.Raiding) g.Tick(1);
                if (police.Raiding) raids++;
            }
            Assert.AreEqual(shown, raids / (float)Nights, .08f);
        }

        // ---------- gece ikonunun bedeli ----------
        void Hall(int tier = 1, bool technician = false)
        {
            events = new Events(new BreakdownEvent(), new PipeEvent()); g = Make.Map(new Wear(), new Building(), new NightShift(), new Rooms(), new Renovation(), new VenueStats(), new Staff(), events);
            g.Core.seed = 7; g.MoveIn(VenueDefs.Of(tier).Make(), 0); g.Venue.hall.items.Clear(); g.Set(Stat.Cash, 90000, "test");
            var d = Catalog.Get("jukebox").NewData(); d.id = g.Venue.hall.nextId++; d.wear = 85; g.Venue.hall.items.Add(d);
            g.Venue.hall.rooms.Add(new RoomZone { room = nameof(RoomKind.Bar), x = 0, z = -8, w = 4, d = 4, door = 0 });
            if (technician) g.Find<Staff>().ForceHire(Role.Technician);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); g.Tick(1);
        }
        Live Start(string id) { Assert.IsNull(events.Try(id)); return events.Lives.Single(l => l.what.Id == id); }

        [TestCase("2.1", "Repair for ")] [TestCase("2.5", "Plumber for ")] public void The_hint_says_what_the_click_costs(string id, string word)
        {
            foreach (int tier in new[] { 1, 2, 3 })
            {
                Hall(tier); var e = Start(id); int cost = e.what.Cost(e), cash = g.Cash; Assert.Greater(cost, 0);
                StringAssert.Contains(word + Lang.Money(cost), e.what.Hint(e)); Assert.LessOrEqual(e.what.Hint(e).Length, 60);
                events.Attend(e); Assert.AreEqual(cash - cost, g.Cash); Game.Close();
            }
        }
        [TestCase("2.1")] [TestCase("2.5")] public void A_free_job_names_no_price(string id)
        {
            Hall(technician: true); var e = Start(id); int cash = g.Cash; StringAssert.DoesNotContain("$", e.what.Hint(e)); events.Attend(e); Assert.AreEqual(cash, g.Cash);
        }
        /// Teknisyen o sırada gittiyse ilk tıklama para kesmez.
        [TestCase("2.1")] [TestCase("2.5")] public void A_price_that_appears_later_is_said_first(string id)
        {
            Hall(technician: true); var e = Start(id); int cash = g.Cash;
            var staff = g.Find<Staff>(); staff.Fire(staff.All.Single(w => w.Role == Role.Technician)); cash = g.Cash; int cost = e.what.Cost(e); Assert.Greater(cost, 0);
            events.Attend(e); Assert.AreEqual(cash, g.Cash, "haber vermeden para kesti"); CollectionAssert.Contains(events.Lives.ToArray(), e);
            StringAssert.Contains(Lang.Money(cost), e.what.Hint(e));
            events.Attend(e); Assert.AreEqual(cash - cost, g.Cash); CollectionAssert.DoesNotContain(events.Lives.ToArray(), e);
        }

        // ---------- 3. mekânın cümleleri ----------
        [Test] public void Every_basement_line_replaces_a_line_that_exists()
        {
            var said = new[] { "2.6", "2.8", "5.4", "7.1", "7.2" }.Select(EventTexts.Get).SelectMany(t => t.intros.Concat(t.options.SelectMany(o => new[] { o.label, o.result, o.fail }))).ToList();
            foreach (var (old, there) in EventTexts.Basement.Select(p => (p.Key, p.Value)))
            {
                CollectionAssert.Contains(said, old); Assert.AreEqual(old, EventTexts.At(1, old)); Assert.AreEqual(old, EventTexts.At(2, old)); Assert.AreEqual(there, EventTexts.At(3, old));
                Assert.LessOrEqual(there.Length, 120, there); Assert.IsFalse(LangCheck.IsTurkish(there), there); Assert.LessOrEqual(Regex.Matches(there, @"[.!?]+(?=\s|$)").Count, 2, there);
            }
        }
        [TestCase("2.6", "gift")] [TestCase("5.4", "lawyer")] [TestCase("7.1", "pay")] public void The_casino_has_no_window_and_no_upstairs(string id, string answer)
        {
            events = new Events(new NoiseEvent(), new RaidEvent(), new GangEvent());
            g = Make.Map(events, new Police(), new Building(), new Staff(), new Debt(), new Renovation()); g.MoveIn(Make.Room(3), 0); g.Core.night = 10; g.Set(Stat.Cash, 900000, "test");
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(g.OpenNight() || g.Phase == Phase.Night, g.WhyClosed()); Assert.IsNull(events.Try(id));
                string all = events.Card.line; events.Pick(answer); all += " " + events.Card.result; events.Continue();
                foreach (var word in new[] { "window", "upstairs", "doorstep", "street", "{" }) StringAssert.DoesNotContain(word, all.ToLowerInvariant(), all);
            }
        }
        [Test] public void The_neighbour_is_a_hotel_guest_there()
        {
            foreach (int tier in new[] { 1, 2, 3 })
            {
                Game.Close(); Sim.Hold = false; var noise = new NoiseEvent(); g = Make.Map(new Events(noise), new Building(), new Renovation()); g.MoveIn(Make.Room(tier), 0);
                Assert.AreEqual(tier == 3 ? "The hotel guest" : "The neighbour", noise.SpeakerName);
            }
        }
    }
}
