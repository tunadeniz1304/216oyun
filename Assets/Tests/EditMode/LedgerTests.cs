using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Gece defterinin yeni düzeni, fiş grafiği ve müşteri şikâyetleri (#676).
    public class LedgerTests
    {
        Game g;
        [TearDown] public void Down() { Sim.Hold = false; Game.Close(); }

        static NightReport Page(params (string why, float amount, bool day)[] lines)
        {
            var r = new NightReport { night = 4 };
            foreach (var (why, amount, day) in lines) r.lines.Add(new ReportLine { stat = Stat.Cash, why = why, amount = amount, day = day, times = 1 });
            return r;
        }

        // ---------- büyük sayı ----------
        [Test] public void The_big_number_is_only_the_night()
        {
            var r = Page(("Back room", -1500, true), ("Hi-Lo table", -400, true), ("Hi-Lo", 120, false), ("Rent", -411, false));
            var s = new ReportSheet(r);
            Assert.AreEqual((-291, -1900, -2191), (s.Tonight, s.ByDay, s.total));
            Assert.AreEqual(r.Profit, s.Tonight);
        }

        [Test] public void Repairs_gifts_and_loans_are_not_in_it()
        {
            var r = Page(("Hi-Lo", 500, false), ("Repairs", -140, true), ("Maintenance", -10, false), ("Hasan Amca", 300, true), ("Hasan Amca", -40, false), ("Bank loan", 700, true), ("Loan interest", -10, false));
            var s = new ReportSheet(r);
            Assert.AreEqual((440, 160, 700), (s.Tonight, s.ByDay, s.principal));
            Assert.AreEqual(-40, s.ShownEvent(s.events.Single()));
            Assert.AreEqual(s.total, s.Tonight + s.ByDay + s.principal);
            Assert.AreEqual(r.Profit, s.Tonight);
        }

        /// Bütün oyunla: üstteki satırlar büyük sayıyı, üç parça da kasayı verir; sayı grafikteki son sütundur.
        [Test] public void It_is_the_last_stack_of_the_chart()
        {
            for (int seed = 0; seed < 4; seed++)
            {
                g = Game.Open(Game.FindSystems()); g.NewGame(); g.Core.seed = seed; g.MoveIn(VenueDefs.Of(1).Make(), 3000);
                var staff = g.Find<Staff>(); var events = g.Find<Events>();
                void Answer() { while (events.Card != null) { var c = events.Card; if (c.result == null && !c.stuck) events.Pick(c.choices.First(x => x.why == null).key); events.Continue(); } }
                var d = Catalog.Get("hilo").NewData(); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d); g.Find<Shop>().Settle();
                staff.Assign(staff.All[0], d.id);
                for (int night = 0; night < 7; night++)
                {
                    Answer();
                    if (!g.OpenNight()) g.SkipNight();
                    for (int i = 0; i < 1200 && g.Phase == Phase.Night; i++) { Answer(); g.Tick(.1f); }
                    var s = new ReportSheet(g.Report);
                    int rows = s.income.Sum(x => x.amount) + s.costs.Sum(s.Shown) + s.events.Sum(s.ShownEvent) + s.venues.Sum(x => x.amount) + s.loans.Where(x => x.name == Debt.Interest).Sum(x => x.amount);
                    Assert.AreEqual(s.Tonight, rows, $"tohum {seed}, gece {g.Report.night}");
                    Assert.AreEqual(s.total, s.Tonight + s.ByDay + s.principal);
                    if (!g.Report.lines.Exists(l => l.why == "The building")) Assert.AreEqual(g.Core.week[^1], s.Tonight, $"tohum {seed}, gece {g.Report.night}");
                    g.NextDay();
                }
                Game.Close();
            }
        }

        // ---------- göstergeler ----------
        static NightReport Gauge(float a, float b, params float[] why)
        {
            var r = new NightReport(); r.start[(int)Stat.Heat] = a; r.end[(int)Stat.Heat] = b;
            for (int i = 0; i < why.Length; i++) r.lines.Add(new ReportLine { stat = Stat.Heat, why = "R" + i, amount = why[i] });
            return r;
        }
        [TestCase(76.4f, 76f, "76.4  →  76.0")]
        [TestCase(56.9f, 57.2f, "56.9  →  57.2")]
        [TestCase(40f, 52.3f, "40  →  52")]
        [TestCase(50f, 50f, "50  →  50")]
        [TestCase(50f, 50.01f, "50  →  50")]
        public void A_small_change_shows_one_more_digit(float a, float b, string text) => Assert.AreEqual(text, ReportScreen.Span(Gauge(a, b), Stat.Heat));

        [Test] public void Reasons_that_do_not_fit_are_counted()
        {
            Assert.AreEqual("R1 +9, R3 -4, R0 +2 and 2 more", ReportScreen.Why(Gauge(0, 8, 2, 9, 1, -4, .5f, .01f), Stat.Heat));
            Assert.AreEqual("R0 +2", ReportScreen.Why(Gauge(0, 2, 2), Stat.Heat));
            Assert.AreEqual("No change", ReportScreen.Why(Gauge(0, 0), Stat.Heat));
        }

        // ---------- fişler ----------
        [TestCase(new[] { 100, -50, 400 }, 100)]
        [TestCase(new[] { 0, 0 }, 10)]
        [TestCase(new[] { 12650, -9875, 104310 }, 25000)]
        [TestCase(new[] { int.MaxValue, 0 }, 500000000)]
        public void A_chip_is_a_round_amount(int[] week, int chip) => Assert.AreEqual(chip, WeekLine.Chip(week));

        [Test] public void The_height_is_the_real_amount()
        {
            var week = new[] { 100, -50, 400, 0 }; int chip = WeekLine.Chip(week);
            var bars = Enumerable.Range(0, 4).Select(i => WeekLine.Bar(week, i, chip, 20, 72)).ToArray();
            Assert.AreEqual(4, bars[2].height / bars[0].height, .001f);
            Assert.AreEqual(2, bars[0].height / bars[1].height, .001f);
            Assert.AreEqual(bars[0].yMax, bars[1].y, .001f, "kâr çizginin üstünde, zarar altında");
            Assert.AreEqual(0, bars[3].height);
            foreach (var b in bars) { Assert.GreaterOrEqual(b.y, 20); Assert.LessOrEqual(b.yMax, 92.001f); }
        }

        [Test] public void Best_and_worst_are_marked()
        {
            Assert.AreEqual((2, 1), WeekLine.Marks(new[] { 100, -50, 400, 0 }));
            Assert.AreEqual((-1, -1), WeekLine.Marks(new[] { 100, 200 }));
            Assert.AreEqual((-1, -1), WeekLine.Marks(new[] { 5, 5, 5 }));
            var chart = new WeekLine(new[] { 100, -50, 400, 0 }, 9);
            CollectionAssert.AreEqual(new[] { "6", "7, worst", "8, best", "9" }, chart.Query<Label>(className: "rp-day-no").ToList().Select(l => l.text));
            CollectionAssert.AreEqual(new[] { "-$50", "$400", "$0" }, chart.Query<Label>(className: "rp-day-sum").ToList().Select(l => l.text));
        }

        // ---------- şikâyetler ----------
        static Guest One(float mood = 68, float edge = 0, Leave why = Leave.Done, GuestType kind = GuestType.Local) => new() { kind = kind, mood = mood, edgeMood = edge, why = why, hands = 3 };

        [Test] public void The_two_strongest_reasons_come_first()
        {
            var g = One(80, 5, Leave.None); g.table = new GameTable { type = "hilo", near = 4 };
            CollectionAssert.AreEqual(new[] { "Comfortable room", "Fair house edge" }, GuestMind.Of(g, 40).Take(2).Select(r => r.text));
            g = One(57, -20, Leave.None); g.table = new GameTable { type = "hilo", near = 4 };
            CollectionAssert.AreEqual(new[] { "House edge feels high", "Little comfort here" }, GuestMind.Of(g, 0).Take(2).Select(r => r.text));
        }

        [Test] public void A_calm_guest_has_nothing_to_say()
        {
            Assert.IsNull(GuestMind.Complaint(One(), 0));
            Assert.IsNull(GuestMind.Complaint(One(76, 6), 10));
            Assert.IsNull(GuestMind.Complaint(One(63, -5), 0), "payı biraz yüksek buluyor ama mutlu");
            Assert.AreEqual("Happy", GuestPanel.MoodWord(GuestMind.Happy));
            Assert.IsNull(GuestMind.Complaint(One(20, -20, Leave.SentAway), 0), "kapıya konan");
            Assert.IsNull(GuestMind.Complaint(One(20, -20, Leave.Done, GuestType.Cheat), 0), "hileci kendini ele vermez");
        }

        [Test] public void Complaints_say_what_happened()
        {
            Assert.AreEqual("You did not pay my win", GuestMind.Complaint(One(NightNumbers.MoodNotPaid, -10, Leave.NotPaid), 0));
            Assert.AreEqual("I found no free seat", GuestMind.Complaint(One(NightNumbers.MoodNoSeat, 0, Leave.NoSeat), 0));
            Assert.AreEqual("The house edge is too high", GuestMind.Complaint(One(50, -18), 0));
            Assert.AreEqual("This room is not comfortable", GuestMind.Complaint(One(59, 0), -30));
            Assert.AreEqual("A fight spoiled my night", GuestMind.Complaint(One(40, 0), 0));
        }

        [Test] public void They_are_counted_and_the_most_heard_is_first()
        {
            var all = GuestMind.Heard(new[] { One(50, -18), One(), One(NightNumbers.MoodNoSeat, 0, Leave.NoSeat), One(50, -18) }, 0);
            CollectionAssert.AreEqual(new[] { "The house edge is too high 2", "I found no free seat 1" }, all.Select(h => $"{h.text} {h.count}"));
        }

        /// Kavga olmayan gerçek gecede kimse kavgadan söz etmez, tek masaya sığmayanlar yer bulamadığını söyler; rapor kayıttan aynı gelir.
        [Test] public void A_played_night_writes_them_down()
        {
            for (int seed = 0; seed < 8; seed++)
            {
                var sim = new NightSim(new NightPlan { seed = seed, guests = 14, comfort = 6, tables = new() { new GameTable { id = 1, type = "hilo", seats = 2, edge = .16f } } });
                sim.Run(Tuning.NightLength); sim.Close();
                var heard = GuestMind.Heard(sim.Guests, 6);
                Assert.IsFalse(heard.Exists(h => h.text.Contains("fight")), $"tohum {seed}");
                Assert.AreEqual(sim.Guests.Count(x => x.why == Leave.NoSeat && x.kind != GuestType.Cheat), heard.Find(h => h.text.Contains("seat"))?.count ?? 0);
                Assert.IsTrue(heard.Exists(h => h.text.Contains("edge")), $"tohum {seed}");
            }
            var r = new NightReport(); r.heard.Add(new HeardLine { text = "a", count = 3 });
            Assert.AreEqual(3, JsonUtility.FromJson<NightReport>(JsonUtility.ToJson(r)).heard.Single().count);
            Assert.IsEmpty(JsonUtility.FromJson<NightReport>("{\"night\":3}").heard, "eski kayıt");
            Assert.AreEqual("and 2 more", ReportScreen.More(5, 3)); Assert.IsNull(ReportScreen.More(3, 3)); // beş şikâyette kalan yazar (#1166)
        }
    }
}
