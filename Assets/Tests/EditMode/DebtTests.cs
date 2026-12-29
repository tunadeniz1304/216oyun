using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Banka ve tefeci borcu, taksit ve haciz.
    public class DebtTests
    {
        Game g; Debt debt;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Day(params GameSystem[] more)
        {
            debt = new Debt();
            g = Make.Day(more.Concat(new GameSystem[] { debt, new Shop(), new ItemShop() }).ToArray());
        }
        ItemData Put(string type)
        {
            var d = Catalog.Get(type).NewData();
            d.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(d);
            g.Find<Shop>().Settle();
            return d;
        }
        /// Geceyi geçip sabaha çıkar.
        void Night() { g.SkipNight(); if (g.Phase == Phase.Report) g.NextDay(); }
        /// Kasa boşken taksit kaçar.
        void Miss(int nights = 1) { for (int i = 0; i < nights; i++) { g.Set(Stat.Cash, 0, "test"); Night(); } }
        void Borrow(Lender l, int amount) => Assert.IsTrue(debt.Borrow(l, amount), debt.WhyNot(l, amount));
        static float Line(NightReport r, string why, bool day = false) => r.lines.Where(l => l.stat == Stat.Cash && l.day == day && l.why == why).Sum(l => l.amount);
        bool Has(ItemData d) => g.Venue.hall.items.Exists(i => i.id == d.id);

        // ---------- faiz ve taksit ----------
        [Test] public void The_bank_gets_back_ten_percent_more_in_seven_nights()
        {
            Day(); Borrow(Lender.Bank, 700);
            Assert.AreEqual(2200, g.Cash); Assert.AreEqual(770, debt.Data.bank.owed); Assert.AreEqual(110, debt.Data.bank.Instalment); Assert.AreEqual(7, debt.Data.bank.left);
            for (int i = 0; i < 7; i++) Night();
            Assert.AreEqual(2200 - 770, g.Cash); Assert.AreEqual(0, debt.Data.bank.left); Assert.AreEqual(0, debt.Data.bank.owed);
        }

        [Test] public void The_shark_gets_thirty_percent_more_in_five()
        {
            Day(); Borrow(Lender.Shark, 1000);
            Assert.AreEqual(1300, debt.Data.shark.owed); Assert.AreEqual(260, debt.Data.shark.Instalment);
            for (int i = 0; i < 4; i++) Night();
            Assert.AreEqual(1, debt.Data.shark.left);
            Night();
            Assert.AreEqual(2500 - 1300, g.Cash); Assert.AreEqual(0, debt.Data.shark.left);
        }

        // ---------- faizsiz dakika (#420) ----------
        [TestCase(Lender.Bank)] [TestCase(Lender.Shark)] public void Paid_back_within_a_minute_costs_nothing(Lender lender)
        {
            Day(); int cash = g.Cash; Borrow(lender, 500); debt.Wait(59);
            Assert.AreEqual(500, debt.Of(lender).Due); Assert.IsTrue(debt.PayOff(lender));
            Assert.AreEqual(cash, g.Cash); Assert.AreEqual(0, debt.Of(lender).left); Assert.IsFalse(g.Core.today.lines.Any(l => l.why == Debt.Interest));
        }
        [TestCase(Lender.Bank, 550)] [TestCase(Lender.Shark, 650)] public void After_a_minute_the_interest_is_due(Lender lender, int due)
        {
            Day(); int cash = g.Cash; Borrow(lender, 500); debt.Wait(30); debt.Wait(30);
            Assert.AreEqual(due, debt.Of(lender).Due); Assert.IsTrue(debt.PayOff(lender)); Assert.AreEqual(cash - due + 500, g.Cash);
        }
        [Test] public void The_minute_goes_on_after_loading()
        {
            Day(); Borrow(Lender.Shark, 500); debt.Wait(45);
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            debt = new Debt(); g = Game.Open(debt); g.Load(f);
            Assert.AreEqual(15, debt.Data.shark.free, .01f); debt.Wait(15); Assert.AreEqual(650, debt.Data.shark.Due);
        }
        [Test] public void A_night_payment_ends_the_free_minute() { Day(); Borrow(Lender.Shark, 1000); Night(); Assert.AreEqual(0, debt.Data.shark.free); Assert.AreEqual(1040, debt.Data.shark.Due); }
        [Test] public void Each_loan_has_its_own_minute() { Day(); Borrow(Lender.Bank, 200); debt.Wait(40); Borrow(Lender.Shark, 500); debt.Wait(20); Assert.AreEqual(220, debt.Data.bank.Due); Assert.AreEqual(500, debt.Data.shark.Due); }
        [Test] public void An_old_save_has_no_free_minute() { var loan = JsonUtility.FromJson<Loan>("{\"owed\":650,\"principal\":500,\"left\":5}"); Assert.AreEqual(650, loan.Due); }

        [TestCase(Lender.Bank, 337, 371)] [TestCase(Lender.Bank, 551, 606)] [TestCase(Lender.Shark, 999, 1299)] [TestCase(Lender.Shark, 7, 9)]
        public void Odd_amounts_add_up_exactly(Lender lender, int amount, int total)
        {
            Day(); Borrow(lender, amount);
            float part = 0, interest = 0;
            for (int i = 0; i < Debt.Nights(lender); i++)
            {
                g.SkipNight(); part -= Line(g.Report, Debt.Line(lender)); interest -= Line(g.Report, Debt.Interest); g.NextDay();
            }
            Assert.AreEqual(amount, part); Assert.AreEqual(total - amount, interest);
            Assert.AreEqual(1500 + amount - total, g.Cash); Assert.AreEqual(0, debt.Of(lender).left); Assert.AreEqual(0, debt.Of(lender).principal);
        }

        [Test] public void Paying_it_all_by_day_costs_what_is_left()
        {
            Day(); Borrow(Lender.Shark, 1000); Night(); // taksit ödendi, faizsiz süre bitti
            Assert.IsTrue(debt.PayOff(Lender.Shark));
            Assert.AreEqual(1200, g.Cash); Assert.AreEqual(0, debt.Data.shark.left);
            Borrow(Lender.Shark, 1000); debt.Wait(DebtNumbers.FreeSeconds); g.Set(Stat.Cash, 1299, "test");
            Assert.IsFalse(debt.PayOff(Lender.Shark)); Assert.AreEqual(1300, debt.Data.shark.owed);
        }

        // ---------- limit ----------
        [Test] public void A_new_venue_owner_may_borrow_half_its_value()
        {
            Day();
            Assert.AreEqual(1500, debt.VenueValue); Assert.AreEqual(750, debt.BankLimit);
            CollectionAssert.AreEqual(new[] { 200, 400, 550, 750 }, debt.Offers(Lender.Bank));
            Assert.AreEqual("Over your limit", debt.WhyNot(Lender.Bank, 751)); Assert.IsFalse(debt.Borrow(Lender.Bank, 751)); Assert.AreEqual(1500, g.Cash);
            var box = Put("jukebox");
            Assert.AreEqual(1500 + Mathf.RoundToInt(Economy.Price(box)), debt.VenueValue);
        }

        [Test] public void Paying_raises_the_limit_and_missing_lowers_it()
        {
            Day(); Borrow(Lender.Bank, 700);
            for (int i = 0; i < 7; i++) Night();
            Assert.AreEqual(64, debt.Data.score); Assert.AreEqual(850, debt.BankLimit);
            Borrow(Lender.Bank, 700); Miss(2);
            Assert.AreEqual(52, debt.Data.score); Assert.AreEqual(750, debt.BankLimit);
            debt.Data.score = 0; Assert.AreEqual(350, debt.BankLimit);
        }

        [Test] public void The_coffee_house_raises_the_limit()
        {
            Day(new Rooms()); g.Venue.hall.rooms.Add(new RoomZone { room = "Front" });
            Assert.AreEqual(900, debt.BankLimit);
        }

        [Test] public void The_shark_asks_nothing()
        {
            Day(); debt.Data.score = 0;
            CollectionAssert.AreEqual(new[] { 500, 1000, 2500, 5000 }, debt.Offers(Lender.Shark));
            g.Venue.tier = 3;
            CollectionAssert.AreEqual(new[] { 4000, 8000, 20000, 40000 }, debt.Offers(Lender.Shark));
            Borrow(Lender.Shark, 40000);
            Assert.AreEqual(0, debt.Data.score);
            Miss(); Assert.AreEqual(0, debt.Data.score);
        }

        [Test] public void One_loan_at_a_time_from_each()
        {
            Day(); Borrow(Lender.Bank, 200);
            Assert.AreEqual("Pay this loan first", debt.WhyNot(Lender.Bank, 200)); Assert.IsFalse(debt.Borrow(Lender.Bank, 200));
            Borrow(Lender.Shark, 500);
            Assert.IsFalse(debt.Borrow(Lender.Shark, 500)); Assert.AreEqual(2200, g.Cash);
        }

        [Test] public void Money_is_lent_only_by_day_and_after_the_first_night()
        {
            Day(); g.OpenNight();
            Assert.AreEqual("Only by day", debt.WhyNot(Lender.Shark, 500));
            Game.Close(); Day(new FirstNight());
            Assert.AreEqual(FirstNight.Later, debt.WhyNot(Lender.Shark, 500));
        }

        // ---------- kaçan taksit ----------
        [Test] public void Both_debts_count_their_own_misses()
        {
            Day(); Borrow(Lender.Bank, 700); Borrow(Lender.Shark, 1000);
            g.Set(Stat.Cash, 120, "test"); g.SkipNight(); // bankaya yeter, Rıza'ya kalmaz
            Assert.AreEqual(0, debt.Data.bank.misses); Assert.AreEqual(1, debt.Data.shark.misses);
            Assert.AreEqual(6, debt.Data.bank.left); Assert.AreEqual(5, debt.Data.shark.left); Assert.AreEqual(10, g.Cash);
            StringAssert.Contains("Rıza, 1 of 3", g.Report.notes.Single());
        }

        [Test] public void A_payment_clears_the_misses()
        {
            Day(); Borrow(Lender.Shark, 1000); Miss(2);
            Assert.AreEqual(2, debt.Data.shark.misses); Assert.AreEqual(5, debt.Data.shark.left);
            g.Set(Stat.Cash, 260, "test"); Night();
            Assert.AreEqual(0, debt.Data.shark.misses); Assert.AreEqual(4, debt.Data.shark.left); Assert.AreEqual(0, g.Cash);
        }

        // ---------- haciz ----------
        [Test] public void Three_misses_take_the_most_valuable_item()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); var table = Put("hilo"); var box = Put("jukebox"); var plant = Put("plant");
            Borrow(Lender.Shark, 100); Miss(2);
            Assert.IsTrue(Has(box)); Assert.IsEmpty(debt.TakenToday);
            Miss();
            Assert.IsFalse(Has(box)); Assert.IsTrue(Has(table)); Assert.IsTrue(Has(plant));
            Assert.AreEqual(1, debt.TakenToday.Count); CollectionAssert.AreEqual(new[] { Lender.Shark }, debt.CameToday);
            Assert.IsTrue(debt.News); Assert.AreEqual(0, debt.Data.shark.left); Assert.IsNull(g.Ending);
        }

        [Test] public void Seizure_stops_when_the_debt_is_covered()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); var table = Put("hilo"); var a = Put("jukebox"); var b = Put("jukebox"); var c = Put("jukebox");
            Borrow(Lender.Shark, 500); Miss(3); // 650: iki müzik kutusu, ikisi de yarı fiyatında
            Assert.IsFalse(Has(a)); Assert.IsFalse(Has(b)); Assert.IsTrue(Has(c)); Assert.IsTrue(Has(table));
        }

        [Test] public void Seized_items_pay_nothing_into_the_till()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); Put("hilo"); Put("jukebox"); Borrow(Lender.Shark, 100); Miss(2);
            g.Set(Stat.Cash, 0, "test"); g.SkipNight(); g.NextDay();
            Assert.AreEqual(0, g.Cash);
            g.Find<Shop>().Settle();
            Assert.AreEqual(0, g.Cash); Assert.IsEmpty(g.Core.today.lines.Where(l => l.stat == Stat.Cash && l.day));
        }

        [Test] public void Whatever_hangs_on_a_seized_wall_goes_and_counts_too()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); Put("hilo");
            var wall = Put("wall"); var picture = Put("painting"); picture.host = wall.id; var plant = Put("plant");
            wall.book = 10000; // en pahalısı bölme olsun (bedelsiz eşyanın değeri her gece yarılanır)
            Borrow(Lender.Shark, 100); Miss(3);
            Assert.IsFalse(Has(wall)); Assert.IsFalse(Has(picture)); Assert.IsTrue(Has(plant));
            Assert.AreEqual(2, debt.TakenToday.Count);
        }

        [Test] public void Losing_the_last_game_ends_the_game()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); Put("hilo"); Put("plant");
            Borrow(Lender.Shark, 100); Miss(3); // tek masa borcu kapatır, ama oyun kalmaz
            Assert.AreEqual(Debt.Ending, g.Ending); Assert.AreEqual(Phase.Over, g.Phase);
        }

        [Test] public void Items_that_do_not_cover_the_debt_end_the_game()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); Put("plant");
            Borrow(Lender.Shark, 5000); Miss(3);
            Assert.AreEqual(Debt.Ending, g.Ending);
        }

        [Test] public void Losing_decor_does_not()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); var box = Put("jukebox"); var chair = Put("chair");
            Borrow(Lender.Shark, 100); Miss(3);
            Assert.IsNull(g.Ending); Assert.AreEqual(Phase.Day, g.Phase); Assert.IsFalse(Has(box)); Assert.IsTrue(Has(chair));
        }

        [Test] public void Two_seizures_on_one_morning_run_in_turn()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); var table = Put("hilo"); var a = Put("jukebox"); var b = Put("jukebox"); var c = Put("jukebox");
            Borrow(Lender.Bank, 200); Borrow(Lender.Shark, 100); Miss(3);
            Assert.IsFalse(Has(a)); Assert.IsFalse(Has(b)); Assert.IsTrue(Has(c)); Assert.IsTrue(Has(table));
            CollectionAssert.AreEqual(new[] { Lender.Bank, Lender.Shark }, debt.CameToday);
        }

        [Test] public void Seizure_happens_once_after_loading()
        {
            Day(); g.Set(Stat.Cash, 9000, "test"); Put("hilo"); var a = Put("jukebox"); var b = Put("jukebox");
            Borrow(Lender.Shark, 100); Miss(2); g.Set(Stat.Cash, 0, "test"); g.SkipNight();
            Reload(); // rapordayken
            Assert.AreEqual(Phase.Report, g.Phase); g.NextDay();
            Assert.AreEqual(2, g.Venue.hall.items.Count);
            Reload(); // sabah kaydından
            Assert.AreEqual(2, g.Venue.hall.items.Count); Assert.IsEmpty(debt.TakenToday); Assert.AreEqual(0, debt.Data.shark.left);
        }
        void Reload()
        {
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            debt = new Debt(); g = Game.Open(debt, new Shop(), new ItemShop()); g.Load(f);
        }

        // ---------- son gece (#1159) ----------
        [Test] public void Everything_left_is_paid_on_the_final_night()
        {
            Day(); g.Core.night = Tuning.Nights;
            Borrow(Lender.Bank, 700); Borrow(Lender.Shark, 1000);
            Assert.AreEqual(770 + 1300, debt.Tonight, "kapıdaki gider hepsini sayar");
            g.SkipNight();
            Assert.AreEqual(1500 - 70 - 300, g.Cash); Assert.AreEqual(-370, g.Report.Profit);
            Assert.AreEqual((0, 0), (debt.Data.bank.left, debt.Data.shark.left)); Assert.AreEqual(2, g.Report.notes.Count(n => n.StartsWith("Last night: you paid")));
            g.NextDay(); Assert.AreEqual((Game.NightsDone, 1130), (g.Ending, g.Cash));
        }

        [Test] public void A_loan_taken_on_the_final_night_is_paid_even_from_an_empty_safe()
        {
            Day(); g.Core.night = Tuning.Nights; g.Set(Stat.Cash, 100, "test"); g.OpenNight();
            Assert.IsTrue(debt.BorrowTonight(1000)); g.Add(Stat.Cash, -1000, "winner");
            g.SkipNight();
            Assert.AreEqual(-1200, g.Cash); Assert.AreEqual(0, debt.Data.shark.left);
        }

        /// Kasa taksite yetmese de son gece taksit kaçmaz (#1233).
        [TestCase(Lender.Bank)] [TestCase(Lender.Shark)] public void The_final_night_never_counts_as_a_missed_payment(Lender lender)
        {
            Day(); Borrow(lender, 700); debt.Of(lender).misses = DebtNumbers.Misses - 1;
            g.Core.night = Tuning.Nights; g.Set(Stat.Cash, 10, "test"); int owed = debt.Of(lender).owed;
            g.SkipNight();
            Assert.IsFalse(g.Report.notes.Any(n => n.StartsWith(Debt.MissedNote)));
            Assert.AreEqual((0, 10 - owed), (debt.Of(lender).left, g.Cash)); Assert.AreEqual(DebtNumbers.Score, debt.Data.score);
            g.NextDay();
            Assert.AreEqual(Game.NightsDone, g.Ending); Assert.IsEmpty(debt.TakenToday);
        }
        [Test] public void A_bank_loan_the_safe_can_cover_on_the_final_night_is_paid_on_time()
        {
            Day(); Borrow(Lender.Bank, 700); g.Core.night = Tuning.Nights; g.SkipNight();
            Assert.AreEqual(DebtNumbers.Score + DebtNumbers.OnTime, debt.Data.score);
            Assert.AreEqual(1, g.Report.good.Count(n => n.StartsWith("Bank paid on time")));
        }

        [Test] public void Sixty_nights_change_nothing_before_the_last_or_when_playing_on()
        {
            foreach (var (night, endless) in new[] { (Tuning.Nights - 1, false), (Tuning.Nights + 5, true) })
            {
                Day(); g.Core.night = night; g.Core.endless = endless; Borrow(Lender.Bank, 700); g.SkipNight();
                Assert.AreEqual((6, 2200 - 110), (debt.Data.bank.left, g.Cash)); Game.Close();
            }
        }

        // ---------- kâr ve kayıt ----------
        [Test] public void Repaying_a_loan_is_not_a_loss_but_interest_is()
        {
            Day(); Borrow(Lender.Shark, 1000); g.SkipNight();
            Assert.AreEqual(-60, g.Report.Profit); Assert.AreEqual(-60, g.Core.career.profit);
            Assert.AreEqual(-200, Line(g.Report, Debt.SharkLoan)); Assert.AreEqual(-60, Line(g.Report, Debt.Interest));
            Assert.AreEqual(1000, Line(g.Report, Debt.SharkLoan, true));
        }

        [Test] public void Old_saves_open_without_debt()
        {
            g = Make.Day(new Shop());
            var f = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            debt = new Debt(); g = Game.Open(debt, new Shop(), new ItemShop()); g.Load(f);
            Assert.AreEqual(0, debt.Data.bank.left); Assert.AreEqual(0, debt.Data.shark.left); Assert.AreEqual(DebtNumbers.Score, debt.Data.score);
            Night(); Assert.AreEqual(1500, g.Cash);
        }

        // ---------- eksi kasa ----------
        [Test] public void Borrowing_lets_the_doors_open()
        {
            var costs = new Costs(); Day(costs); g.Set(Stat.Cash, 9000, "test"); Put("hilo"); Put("jukebox"); Night(); g.Set(Stat.Cash, -300, "test");
            StringAssert.Contains("borrow", g.WhyClosed());
            Borrow(Lender.Shark, 500);
            Assert.IsFalse(costs.Short); Assert.IsNull(g.WhyClosed()); Assert.IsTrue(g.OpenNight());
        }

        [Test] public void A_deep_debt_with_nothing_to_sell_still_opens()
        {
            var costs = new Costs(); Day(costs); g.Set(Stat.Cash, 9000, "test"); Put("hilo"); Borrow(Lender.Bank, 200); Borrow(Lender.Shark, 500);
            Night(); g.Set(Stat.Cash, -9000, "test");
            Assert.IsEmpty(costs.ForSale); Assert.IsNull(g.WhyClosed()); Assert.IsTrue(g.OpenNight());
        }
    }
}
