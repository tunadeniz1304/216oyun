using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// 9.3 dersin sadakat vermediği, 9.6 payının 6.7 kafilesinden kesilmediği, Necmi'nin mekâna uyan ısı ve kâr sözleri (#646).
    public class LessonHotelNecmiTests
    {
        Game g; Events events;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        // ---------- 9.3 ----------
        [Test] public void The_lesson_says_it_gives_no_loyalty_and_gives_none()
        {
            var staff = new Staff(); events = new Events(new LessonEvent()); g = Make.Map(staff, events); g.MoveIn(Make.Room(2), 0); g.Set(Stat.Cash, 20000, "test");
            var guard = staff.ForceHire(Role.Guard); guard.skill = 2; float loyalty = guard.loyalty;
            Assert.IsNull(events.Try("9.3"));
            StringAssert.EndsWith("no loyalty gain", events.Card.choices.Single(c => c.key == "pay").label);
            events.Pick("pay");
            foreach (var c in events.Card.choices.Where(c => staff.All.Any(w => w.id.ToString() == c.key))) StringAssert.EndsWith(", no loyalty gain", c.label);
            events.Pick(guard.id.ToString());
            Assert.AreEqual(3, guard.skill); Assert.AreEqual(loyalty, guard.loyalty, "ders sadakat vermez");
        }

        // ---------- 9.6 ile 6.7 ----------
        [TestCase("discount")] [TestCase("edge")] public void The_hotel_takes_nothing_from_a_coach_party(string way)
        {
            int party = 0, usual = 0, split = 0;
            for (int seed = 1; seed <= 12; seed++)
            {
                events = new Events(new HotelEvent(), new CoachEvent()); g = Make.Map(events, new CityNights(), new NightShift(), new SpecialGuests());
                g.Core.seed = seed; g.MoveIn(Make.Room(3), 0); g.Set(Stat.Cash, 50000, "test"); g.Set(Stat.Reputation, 70, "test");
                for (int id = 1; id <= 20; id++) { var d = Catalog.Get("slot").NewData(); d.id = id; g.Venue.hall.items.Add(d); }
                Assert.IsNull(events.Try("9.6")); events.Pick("deal"); events.Continue();
                Assert.IsTrue(g.OpenNight(), g.WhyClosed()); var sim = g.Find<NightShift>().Sim;
                for (int i = 0; i < 200; i++) g.Tick(.05f);
                Assert.IsNull(events.Try("6.7")); int before = sim.Plan.guests + sim.Plan.vips; events.Pick(way); events.Continue();
                for (int i = 0; i < 4000 && g.Phase is Phase.Night or Phase.Closing; i++) g.Tick(.05f);
                Assert.AreEqual(Phase.Report, g.Phase);

                var tourists = sim.Guests.Where(x => x.kind == GuestType.Tourist).ToList(); var group = tourists.Where(x => x.no > before).ToList();
                Assert.That(group.Count, Is.InRange(SpecialTuning.GroupLeast, SpecialTuning.GroupMost));
                int theirs = -group.Sum(x => x.Net), left = -tourists.Except(group).Sum(x => x.Net);
                float cut = -g.Report.lines.Where(l => l.stat == Stat.Cash && l.why == CityNights.HotelCut).Sum(l => l.amount);
                Assert.AreEqual(System.Math.Max(0, left) * CityNights.CutOf, cut, .51f, "tohum " + seed);
                party += theirs; usual += left; if (System.Math.Abs(theirs * CityNights.CutOf) > 1) split++;
                Game.Close();
            }
            Assert.Greater(split, 8, "kafile oynadı, payı olsaydı fark ederdi"); TestContext.WriteLine($"{way}: kafile ${party}, öbür turistler ${usual}");
        }

        // ---------- Necmi ----------
        static NightReport Page(int night, int profit, float heat = 0)
        {
            var r = new NightReport { night = night }; r.end[(int)Stat.Heat] = heat; r.end[(int)Stat.Cash] = 1000; r.end[(int)Stat.Satisfaction] = 50;
            r.lines.Add(new ReportLine { stat = Stat.Cash, amount = profit, why = "Hi-Lo" }); return r;
        }

        [Test] public void He_counts_police_cars_only_where_there_is_a_street()
        {
            string[] Hot(int tier) => Enumerable.Range(0, 12).Select(n => Necmi.Line("hot", n, tier)).Distinct().ToArray();
            Assert.AreEqual(1, Hot(1).Count(l => l.Contains("police cars")));
            foreach (int tier in new[] { 2, 3 }) { Assert.AreEqual(6, Hot(tier).Length); Assert.IsFalse(Hot(tier).Any(l => l.Contains("cars") || l.Contains("street"))); Assert.AreEqual(5, Hot(tier).Intersect(Hot(1)).Count()); }
            for (int n = 2; n < 14; n++) { Assert.Contains(Necmi.About(Page(n, 60, 80), 3), Hot(3)); Assert.Contains(Necmi.About(Page(n, 60, 80), 1), Hot(1)); }
        }

        /// Raporun kendisi: kumarhanede art arda sıcak geceler.
        [TestCase(1, true)] [TestCase(2, false)] [TestCase(3, false)] public void The_report_uses_the_lines_of_its_venue(int tier, bool cars)
        {
            var screen = new ReportScreen(); g = Make.Map(screen); g.MoveIn(Make.Room(tier), 0); var said = Enumerable.Range(10, 24).Select(n => screen.Words(Page(n, 60, 80))).ToList();
            Assert.AreEqual(cars, said.Any(l => l.Contains("police cars"))); Assert.AreEqual("hot", screen.Data.told.Single(t => t.topic.StartsWith("hot")).topic, "kayıttaki konu adı değişmez");
        }

        [TestCase(1, 565)] [TestCase(2, 2857)] [TestCase(3, 9735)] public void A_good_night_is_most_of_a_usual_night(int tier, int usual)
        {
            int good = Necmi.GoodNight(tier); Assert.That((float)good / usual, Is.InRange(.55f, .8f));
            Assert.AreEqual("good", Necmi.Topics(Page(5, good), tier)[0]); Assert.AreEqual("calm", Necmi.Topics(Page(5, good - 1), tier)[0]);
        }
        [Test] public void A_weak_casino_night_is_not_called_good() { Assert.AreEqual("calm", Necmi.Topics(Page(5, 1250), 3)[0]); Assert.AreEqual(Necmi.GoodNight(3), Necmi.GoodNight(9)); Assert.AreEqual(Necmi.GoodNight(1), Necmi.GoodNight(0)); }
    }
}
