using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kredi notu yalnız taşınan borçla artar, gece sonunda önce taksit sonra kiralar sonra maaş, faizsiz süre kutuda yazar (#687).
    public class PaymentOrderTests
    {
        /// Maaştan sonra gelen para: geç hedef (70) ya da bahis (75) ikramiyesi gibi.
        class Late : GameSystem
        {
            public int order = 70, amount;
            public override int Order => order;
            public override void NightEnd(NightReport r) { if (amount != 0) G.Add(Stat.Cash, amount, "Bonus"); }
        }

        Game g; Debt debt; Staff staff; Rooms rooms;
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Day(params GameSystem[] more)
        {
            (debt, staff, rooms) = (new Debt(), new Staff(), new Rooms());
            g = Make.Map(more.Concat(new GameSystem[] { debt, staff, rooms, new Costs(), new Shop(), new ItemShop() }).ToArray());
            g.MoveIn(Make.Room(1), 0);
            g.Set(Stat.Cash, 5000, "test");
        }
        void Cash(int amount) => g.Set(Stat.Cash, amount, "test");
        NightReport Night() { g.SkipNight(); Assert.AreEqual(Phase.Report, g.Phase); return g.Report; }
        static float Line(NightReport r, string why) => r.lines.Where(l => l.stat == Stat.Cash && !l.day && l.why == why).Sum(l => l.amount);
        static bool Angry(NightReport r) => r.notes.Any(n => n.StartsWith(Costs.NotPaid));
        int Rent => CostNumbers.Rent[0] + Rooms.Rent;
        int Wages => staff.Wages;

        // ---------- kredi notu ----------
        [Test] public void Borrowing_and_paying_back_every_day_is_worth_nothing()
        {
            Day();
            for (int day = 0; day < 5; day++)
            {
                Assert.IsTrue(debt.Borrow(Lender.Bank, 100)); Assert.IsTrue(debt.PayOff(Lender.Bank));
                Assert.AreEqual(DebtNumbers.Score, debt.Data.score, $"{day + 1}. gün");
                Cash(5000); Night(); g.NextDay();
            }
        }
        [Test] public void Paying_the_interest_on_the_same_day_is_not_enough_either()
        {
            Day(); Assert.IsTrue(debt.Borrow(Lender.Bank, 100)); debt.Wait(DebtNumbers.FreeSeconds);
            Assert.IsTrue(debt.PayOff(Lender.Bank)); Assert.AreEqual(DebtNumbers.Score, debt.Data.score);
        }
        [Test] public void One_paid_night_makes_paying_it_all_count()
        {
            Day(); Assert.IsTrue(debt.Borrow(Lender.Bank, 100)); Night(); g.NextDay();
            Assert.AreEqual(DebtNumbers.Score + DebtNumbers.OnTime, debt.Data.score, "taksit");
            Assert.IsTrue(debt.PayOff(Lender.Bank)); Assert.AreEqual(DebtNumbers.Score + 2 * DebtNumbers.OnTime, debt.Data.score, "kapatmak");
        }
        [Test] public void A_missed_night_is_not_a_paid_night()
        {
            Day(); Assert.IsTrue(debt.Borrow(Lender.Bank, 100)); Cash(0); Night(); g.NextDay(); Cash(5000);
            Assert.IsTrue(debt.PayOff(Lender.Bank)); Assert.AreEqual(DebtNumbers.Score + DebtNumbers.Missed, debt.Data.score);
        }

        // ---------- taksit, sonra kiralar ----------
        [Test] public void Room_rent_waits_for_the_loan_payment()
        {
            Day(); g.Venue.hall.rooms.Add(new RoomZone { room = "Bar" }); g.Venue.hall.rooms.Add(new RoomZone { room = "Toilet" });
            Assert.IsTrue(debt.Borrow(Lender.Bank, 700)); int due = debt.Data.bank.Instalment;
            Cash(due + 10); // oda kirası (55) önce kesilseydi taksit kaçardı
            var r = Night();
            Assert.AreEqual(0, debt.Data.bank.misses); Assert.AreEqual(DebtNumbers.BankNights - 1, debt.Data.bank.left);
            Assert.AreEqual(-Rent, Line(r, Costs.Rent)); Assert.AreEqual(1, r.lines.Count(l => l.why == Costs.Rent)); Assert.AreEqual(10 - Rent, g.Cash);
        }

        // ---------- maaş ve sonradan gelen para ----------
        [TestCase(70)] [TestCase(75)] public void A_bonus_of_the_same_night_completes_the_wages(int order)
        {
            Day(new Late { order = order, amount = 5000 }); int loyal = staff.All[0].loyalty;
            Cash(Rent + 1); var r = Night();
            Assert.AreEqual(-Wages, Line(r, Costs.Wages)); Assert.IsFalse(Angry(r)); Assert.AreEqual(loyal, staff.All[0].loyalty);
            Assert.AreEqual(5001 - Wages, g.Cash); Assert.AreEqual(1, r.lines.Count(l => l.why == Costs.Wages));
        }
        [Test] public void A_bonus_pays_the_debt_of_the_till_first()
        {
            Day(new Late { amount = 100 }); Cash(0); var r = Night(); // kira kasayı eksiye düşürdü
            int left = Mathf.Clamp(100 - Rent, 0, Wages);
            Assert.AreEqual(-left, Line(r, Costs.Wages)); Assert.AreEqual(left < Wages, Angry(r));
        }
        [Test] public void Without_a_bonus_people_are_angry_once()
        {
            Day(); int loyal = staff.All[0].loyalty; Cash(Rent + Wages - 1); var r = Night();
            Assert.AreEqual(1 - Wages, Line(r, Costs.Wages)); Assert.AreEqual(loyal - 1, staff.All[0].loyalty);
            Assert.AreEqual(1, r.notes.Count(n => n.StartsWith(Costs.NotPaid + " in full")));
        }
        [Test] public void A_night_with_money_looks_the_same_as_before()
        {
            Day(new Late { amount = 300 }); var r = Night();
            Assert.AreEqual(5000 - Rent - Wages + 300, g.Cash); Assert.AreEqual(-Wages, Line(r, Costs.Wages)); Assert.IsFalse(Angry(r));
            Assert.AreEqual(300 - Rent - Wages, g.Core.career.profit);
        }
        [Test] public void The_debt_of_one_night_does_not_follow_to_the_next()
        {
            Day(); Cash(0); Night(); g.NextDay(); Cash(5000); var r = Night(); Assert.AreEqual(-Wages, Line(r, Costs.Wages)); Assert.IsFalse(Angry(r));
        }

        // ---------- faizsiz süre kutuda ----------
        [Test] public void The_box_says_what_paying_now_costs_and_for_how_long()
        {
            Day(); Assert.IsTrue(debt.Borrow(Lender.Bank, 500)); debt.Wait(17.4f);
            Assert.AreEqual("Pay it all: $500, no interest for 43 s", LoanView.DueText(debt.Data.bank));
            debt.Wait(60); Assert.AreEqual("Pay it all: $550", LoanView.DueText(debt.Data.bank));
        }
    }
}
