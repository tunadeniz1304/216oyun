using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gemi gecesi (#844) oyundan kalktı (#936): giriş yok, eski kayıt salonda açılır. Kodu durduğu için anahtar açıkken yine denenir: bir gecelik salon. Asıl salon, defterleri ve kaydı aynen kalır.
    public class BoatNightTests
    {
        Game g; BoatNight boat; Staff staff; Events events;
        bool hold;
        [SetUp] public void Hold() { hold = Sim.Hold; Sim.Hold = false; BoatNight.Open = true; }
        [TearDown] public void Close() { BoatNight.Open = false; Game.Close(); Sim.Hold = hold; }

        void Open(int tier = 2)
        {
            g = Make.Map(Game.FindSystems().ToArray()); boat = g.Find<BoatNight>(); staff = g.Find<Staff>(); events = g.Find<Events>();
            g.MoveIn(VenueDefs.Of(tier).Make(), 0); g.RoomEmpty = () => false; g.Set(Stat.Cash, 50000, "test");
            var hall = g.Venue.hall;
            foreach (var type in new[] { "roulette", "slot", "camera" }) { var d = Catalog.Get(type).NewData(); d.id = hall.nextId++; hall.items.Add(d); }
            foreach (var r in VenueNumbers.Renovations) if (!hall.works.Contains(r.kind.ToString())) hall.works.Add(r.kind.ToString());
            staff.Assign(staff.All.First(w => w.Role == Role.Dealer), hall.items.Find(d => d.type == "roulette").id);
            events.Data.waiting.Clear();
        }
        void Finish() { for (int i = 0; i < 4000 && g.Phase is Phase.Night or Phase.Closing; i++) g.Tick(.05f); }
        string Hall => JsonUtility.ToJson(g.Venue);

        // ---------- oyundan kalktı (#936) ----------
        [Test] public void Nobody_is_invited_to_the_boat_any_more()
        {
            BoatNight.Open = false;
            Assert.IsFalse(EventTexts.All.Any(e => e.id == "9.7"));
            foreach (int tier in new[] { 2, 3 })
            {
                Open(tier);
                for (int i = 0; i < 15; i++)
                {
                    CollectionAssert.DoesNotContain(events.Data.waiting, "9.7", $"{g.Night}. gece");
                    g.SkipNight(); Assert.IsFalse(g.OnBoat); g.NextDay();
                }
            }
        }

        /// Eski kayıt: davet kartı bekliyor ya da gemi seçilmiş. İkisinde de gece kendi salonunda açılır, kirası ödenir.
        [TestCase(true)] [TestCase(false)] public void An_old_save_with_the_boat_opens_in_the_hall(bool chosen)
        {
            Open(); g.Find<HouseWay>().Skip(); string saved = null; g.OnSave = f => saved = JsonUtility.ToJson(f);
            if (chosen) boat.Choose(); else events.Data.waiting.Add("9.7");
            string before = Hall; g.Save(); BoatNight.Open = false;
            Game.Close(); g = Game.Open(Game.FindSystems()); g.Load(JsonUtility.FromJson<SaveFile>(saved)); g.RoomEmpty = () => false;
            Assert.IsFalse(BoatNight.Tonight); Assert.AreEqual(before, Hall); Assert.Greater(g.Find<Costs>().RentDue, 0);
            g.Find<Events>().Step(); // ekranda EventView her kare çağırır
            Assert.IsNull(g.Find<Events>().Card, "davet kartı açılmaz"); CollectionAssert.DoesNotContain(g.Find<Events>().Data.waiting, "9.7");
            var home = g.Venue; Assert.IsTrue(g.OpenNight(), g.WhyClosed()); Assert.IsFalse(g.OnBoat); Assert.AreSame(home, g.Venue);
            Finish(); Assert.IsTrue(g.Report.lines.Any(l => l.why == Costs.Rent && l.amount < 0));
        }

        // ---------- gemi günü (#940) ----------
        [Test] public void The_boat_comes_once_a_week_from_the_second_venue()
        {
            CollectionAssert.AreEqual(new[] { 4, 11, 18, 25, 32 }, Enumerable.Range(1, 35).Where(n => BoatNumbers.Due(n, 2)));
            Assert.IsFalse(Enumerable.Range(1, 60).Any(n => BoatNumbers.Due(n, 1)));
            foreach (int tier in new[] { 2, 3 }) for (int n = 1; n <= 60; n++) if (EventCalendar.Fixed(n, tier) != null) Assert.IsFalse(BoatNumbers.Due(n, tier), $"{n}. gece sabit olayındır");
        }

        [TestCase(2)] [TestCase(3)] public void On_that_night_tourists_come_to_the_hall_and_the_report_says_it_once(int tier)
        {
            BoatNight.Open = false; Open(tier); g.Core.night = 11;
            var shift = g.Find<NightShift>(); int extra = shift.Plan().cruise;
            Assert.That(extra, Is.InRange(BoatNumbers.Least, BoatNumbers.Most)); Assert.AreEqual(extra, shift.Plan().cruise, "sorunca değişmez");
            Assert.Greater(g.Find<Costs>().RentDue, 0);
            Assert.IsTrue(g.SkipNight(), g.WhyClosed()); Assert.IsFalse(g.OnBoat);
            var came = shift.Sim.Guests.Where(x => x.cruise).ToList();
            Assert.AreEqual(extra, came.Count); Assert.IsTrue(came.All(x => x.kind == GuestType.Tourist && x.why != Leave.NoSeat));
            CollectionAssert.AllItemsAreUnique(shift.Sim.Guests.Select(x => x.no));
            Assert.AreEqual(1, g.Report.good.Count(l => l == $"Cruise visitors +{extra}")); Assert.IsTrue(g.Report.lines.Any(l => l.why == Costs.Rent && l.amount < 0));
            g.NextDay(); Assert.AreEqual(0, shift.Plan().cruise, "ertesi gece normal");
            g.SkipNight(); Assert.IsFalse(g.Report.good.Any(l => l.StartsWith("Cruise")));
        }

        [Test] public void The_other_guests_are_the_same_with_or_without_the_boat()
        {
            BoatNight.Open = false; Open(); g.Core.night = 11; var shift = g.Find<NightShift>();
            string Who(int cruise)
            {
                var p = shift.Plan(); p.cruise = cruise; var sim = new NightSim(p); var all = new System.Text.StringBuilder();
                sim.Arrived += x => { if (!x.cruise) all.Append($"{x.no}:{x.kind}:{x.budget}:{sim.Time} "); };
                sim.Run(Tuning.NightLength); sim.Close(); return all.ToString();
            }
            Assert.AreEqual(Who(0), Who(5));
        }

        [Test] public void The_ship_line_is_not_counted_twice()
        {
            BoatNight.Open = false; Open(); var press = g.Find<Press>(); float Tourists() => g.Value(Tycoon.Guests.PullOf(GuestType.Tourist));
            void Say() => press.Data.tonight = new Press.Tip { key = NewsTexts.Ship, night = g.Night, real = true };
            g.Core.night = 10; float plain = Tourists(); Say(); Assert.Greater(Tourists(), plain, "sıradan gün haber çarpanla işler");
            g.Core.night = 11; plain = Tourists(); float demand = g.Value(Mod.Demand); Say(); Assert.AreEqual(plain, Tourists()); Assert.AreEqual(demand, g.Value(Mod.Demand));
        }

        [Test] public void A_paper_on_that_morning_tells_about_the_ship()
        {
            BoatNight.Open = false; Open(); var press = g.Find<Press>(); g.Core.night = 10; g.Venue.opened = 10;
            Assert.IsTrue(g.SkipNight(), g.WhyClosed()); g.NextDay();
            Assert.AreEqual(11, g.Night); Assert.IsNotNull(press.Fresh); Assert.AreEqual(NewsTexts.Ship, press.Tonight?.key); Assert.IsTrue(press.Data.tonight.real);
        }

        // ---------- duran kod: anahtar açıkken ----------
        [TestCase(2)] [TestCase(3)] public void The_hall_comes_back_exactly_as_it_was(int tier)
        {
            Open(tier); boat.Choose(); string before = Hall, book = g.Find<TableBook>().SaveJson(); var home = g.Venue;
            var seats = staff.All.Select(w => w.table).ToArray(); float heat = g.Get(Stat.Heat);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); Assert.IsTrue(g.OnBoat); Assert.AreNotSame(home, g.Venue); Assert.AreEqual(tier, g.Venue.tier);
            var tables = g.Find<NightShift>().Sim.Plan.tables; Assert.IsTrue(tables.Any(t => t.type == "slot" && t.open)); Assert.IsTrue(tables.Any(t => t.type == "roulette" && t.open));
            Finish(); Assert.AreEqual(Phase.Report, g.Phase); Assert.IsFalse(g.OnBoat); Assert.AreSame(home, g.Venue);
            Assert.AreEqual(before, Hall); Assert.AreEqual(book, g.Find<TableBook>().SaveJson());
            CollectionAssert.AreEqual(seats, staff.All.Select(w => w.table).ToArray()); Assert.LessOrEqual(g.Get(Stat.Heat), heat);
        }

        [Test] public void Earnings_are_yours_wages_are_paid_and_there_is_no_rent()
        {
            Open(); int rent = g.Find<Costs>().RentDue; Assert.Greater(rent, 0);
            boat.Choose(); Assert.AreEqual(0, g.Find<Costs>().RentDue); Assert.AreEqual(0, g.Find<Costs>().PowerDue);
            int cash = g.Cash; g.OpenNight(); Finish();
            Assert.AreEqual(g.Report.Profit, g.Cash - cash, 1); Assert.Greater(g.Find<NightShift>().Sim.Guests.Count, 0);
            Assert.IsTrue(g.Report.lines.Any(l => l.why == Costs.Wages && l.amount < 0)); Assert.IsFalse(g.Report.lines.Any(l => l.why == Costs.Rent && l.amount != 0));
        }

        [Test] public void No_police_no_cards_and_no_breakdowns_on_board()
        {
            Open(); g.Set(Stat.Heat, 100, "test"); boat.Choose();
            for (int seed = 0; seed < 8; seed++)
            {
                g.Core.seed = seed; if (g.Phase == Phase.Report) { g.NextDay(); events.Data.waiting.Clear(); boat.Choose(); g.Set(Stat.Heat, 100, "test"); }
                int raids = g.CountOf(Police.Counter); Assert.IsTrue(g.OpenNight(), g.WhyClosed());
                for (int i = 0; i < 4000 && g.Phase is Phase.Night or Phase.Closing; i++) { g.Tick(.05f); Assert.IsNull(events.Card); Assert.AreEqual(0, events.Lives.Count()); }
                Assert.AreEqual(raids, g.CountOf(Police.Counter)); Assert.IsFalse(g.Find<NightShift>().Sim.Guests.Any(x => x.kind == GuestType.Undercover));
            }
        }

        /// Kayıt akşamdandır: gemi salonu yazılmaz, seçim yazılır. Gece ortasında kapatan aynı akşamdan gemiyle açılır.
        [Test] public void Closing_the_game_mid_night_resumes_the_same_boat_evening()
        {
            Open(); string saved = null; g.OnSave = f => saved = JsonUtility.ToJson(f); boat.Choose(); string before = Hall; int cash = g.Cash;
            g.OpenNight(); for (int i = 0; i < 400; i++) g.Tick(.05f); Assert.IsTrue(g.OnBoat); g.Save();
            StringAssert.DoesNotContain("90000", saved);
            Game.Close(); g = Game.Open(Game.FindSystems()); g.Load(JsonUtility.FromJson<SaveFile>(saved)); g.RoomEmpty = () => false;
            Assert.AreEqual(Phase.Day, g.Phase); Assert.AreEqual(before, Hall); Assert.AreEqual(cash, g.Cash); Assert.IsTrue(g.Find<BoatNight>().Chosen);
            Assert.IsTrue(g.OpenNight(), g.WhyClosed()); Assert.IsTrue(g.OnBoat);
        }

        [Test] public void Losing_on_board_still_leaves_the_hall_in_the_save()
        {
            Open(); boat.Choose(); string before = Hall; g.OpenNight(); g.GameOver("test"); Assert.IsFalse(g.OnBoat); Assert.AreEqual(before, Hall);
        }

        /// Dükkân defteri salonundur: sabah salondaki eşyanın parası yeniden istenmez.
        [Test] public void Nothing_is_charged_or_refunded_the_next_morning()
        {
            Open(); g.Find<Shop>().Loaded(); boat.Choose(); g.OpenNight(); Finish(); g.NextDay(); int cash = g.Cash; g.Find<Shop>().Settle(); Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void The_door_counts_the_biggest_win_of_the_boat()
        {
            Open(3); g.Venue.hall.items.Clear(); Assert.AreEqual(0, g.Find<Costs>().BiggestWin); boat.Choose(); int win = g.Find<Costs>().BiggestWin; Assert.Greater(win, 0);
            g.OpenNight(); Assert.AreEqual(win, g.Find<Costs>().BiggestWin);
        }

        [Test] public void Tomorrow_is_an_ordinary_night()
        {
            Open(); boat.Choose(); g.OpenNight(); Finish(); g.NextDay(); Assert.IsFalse(boat.Chosen); Assert.Greater(g.Find<Costs>().RentDue, 0);
        }
    }
}
