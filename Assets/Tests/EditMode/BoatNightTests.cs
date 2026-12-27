using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Gemi gecesi (#844): bir gecelik salon. Asıl salon, defterleri ve kaydı aynen kalır.
    public class BoatNightTests
    {
        Game g; BoatNight boat; Staff staff; Events events;
        bool hold;
        [SetUp] public void Hold() { hold = Sim.Hold; Sim.Hold = false; }
        [TearDown] public void Close() { Game.Close(); Sim.Hold = hold; }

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

        [Test] public void The_boat_comes_once_a_week_from_the_second_venue_and_never_on_a_fixed_night()
        {
            Assert.IsFalse(Enumerable.Range(1, 60).Any(n => BoatNumbers.Due(n, 1)));
            foreach (int tier in new[] { 2, 3 })
            {
                var nights = Enumerable.Range(1, 60).Where(n => BoatNumbers.Due(n, tier)).ToList();
                CollectionAssert.IsNotEmpty(nights);
                foreach (int n in nights) { Assert.AreEqual(4, n % 7); Assert.IsNull(EventCalendar.Fixed(n, tier)); }
            }
        }

        [Test] public void The_morning_card_offers_boat_or_hall()
        {
            Open(); Assert.IsTrue(events.Open("9.7"));
            CollectionAssert.AreEqual(new[] { "board", "stay" }, events.Card.choices.Select(c => c.key));
            events.Pick("stay"); events.Continue(); Assert.IsFalse(boat.Chosen);
            events.Open("9.7"); events.Pick("board"); events.Continue(); Assert.IsTrue(boat.Chosen);
        }

        [Test] public void A_booked_star_or_gala_keeps_the_night_in_the_hall()
        {
            Open(3); g.Find<StarNight>().Data.night = g.Night; Assert.IsFalse(events.Open("9.7"));
        }

        [Test] public void Without_a_dealer_nobody_invites_you()
        {
            Open(); foreach (var w in staff.All.Where(w => w.Role == Role.Dealer).ToList()) staff.Fire(w); Assert.IsFalse(events.Open("9.7"));
        }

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
