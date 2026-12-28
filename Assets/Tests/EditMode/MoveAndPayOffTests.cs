using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Eski mekâna müdür iki tıkla geçer, taşınma ekranı boş mekânı hep söyler, borcu erken kapatmak kredi notunu artırır (#640).
    /// Düğmelerin gerçek tıklaması Casino > Eski Mekân Galerisi'nde denenir.
    public class MoveAndPayOffTests
    {
        Game g; Debt debt;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        // ---------- eski mekânın müdürü ----------
        /// Arka odası müdürsüz kalmış, kulüpte kendi müdürü Ada olan oyun. Dönen: haritadaki arka oda kartının müdür düğmeleri.
        List<VisualElement> HireButtons(out OldVenues old, out Staff staff)
        {
            old = new OldVenues(); staff = new Staff();
            g = Make.Map(old, staff, new Building());
            g.MoveIn(new VenueData { tier = 1, name = VenueDefs.Of(1).name, hall = new LayoutData() }, 0);
            g.SkipNight(); g.NextDay();
            old.Chosen = new Worker { id = 901, name = "Bora", role = Role.Manager.ToString(), skill = 2, loyalty = 3, wage = 100 };
            g.OpenMap();
            Assert.IsTrue(g.MoveIn(new VenueData { tier = 2, name = VenueDefs.Of(2).name, hall = new LayoutData() }, 0));
            old.Dismiss(g.Core.past[0]);
            staff.ForceHire(Role.Manager).name = "Ada";
            var card = new VisualElement();
            Assert.IsTrue(OldVenuesView.Card(old, g, card, 1));
            return card.Query(className: "old-hire").ToList();
        }
        static string Text(VisualElement button) => button.Q<Label>().text;

        [Test] public void Hiring_for_the_old_venue_asks_with_the_wage()
        {
            var button = HireButtons(out var old, out _)[0];
            var w = old.Candidates.First(); string before = Text(button);
            OldVenuesView.Press(button, () => Assert.Fail("ilk tık işledi"));
            Assert.AreEqual($"Sure? Hire {w.name} for {Lang.Money(OldVenues.WageAt(g.Core.past[0], w))} a night", Text(button));
            Assert.IsNull(OldVenues.ManagerOf(g.Core.past[0]));
            OldVenuesView.Press(new VisualElement { name = "başka" }.With(button), () => { });
            Assert.AreEqual(before, Text(button), "başka düğme sorulunca eski yazısına döner");
        }

        [Test] public void Sending_your_own_manager_says_where_they_leave()
        {
            var button = HireButtons(out _, out var staff).Last();
            StringAssert.StartsWith("Your Ada, skill", Text(button));
            bool done = false;
            OldVenuesView.Press(button, () => done = true);
            Assert.AreEqual("Sure? Ada leaves the nightclub", Text(button)); Assert.IsFalse(done);
            Assert.IsTrue(staff.All.Any(w => w.name == "Ada"));
            OldVenuesView.Press(button, () => done = true);
            Assert.IsTrue(done);
        }

        // ---------- taşınma ekranı ----------
        [TestCase(20000, false)] [TestCase(6000, true)]
        public void The_moving_screen_always_says_the_new_venue_is_empty(int cash, bool loan)
        {
            var map = new CityMap();
            g = Make.Map(map, new Staff(), new Building(), new FirstNight());
            g.MoveIn(new VenueData { tier = 1, name = VenueDefs.Of(1).name, hall = new LayoutData() }, 0);
            foreach (var w in g.Find<Staff>().All.ToArray()) g.Find<Staff>().Fire(w); // yüzler sahnesiz çekilemez
            g.Set(Stat.Cash, cash, "test");
            var page = new VisualElement();
            MoveView.Open(page, map, VenueDefs.Of(2));
            string note = "The nightclub starts empty. What stands in the hall and your rooms stay behind.";
            if (loan) note += $" The cheapest table costs {Lang.Money(ItemStats.CheapestTable(2))}, so you will need a loan.";
            if (MoveNumbers.BribeShort(g, VenueDefs.Of(2))) note += " " + MoveNumbers.BribeLine(g, VenueDefs.Of(2)); // rüşvete yetmeyecek para (#742)
            Assert.AreEqual(loan, note.Contains("raid bribe"));
            Assert.AreEqual(note, page.Q<Label>(className: "move-note")?.text);
        }

        // ---------- borcu erken kapatmak ----------
        void Day() { debt = new Debt(); g = Make.Day(debt, new Shop(), new ItemShop()); g.Set(Stat.Cash, 5000, "test"); }
        NightReport Night() { g.SkipNight(); return g.Report; }
        const string PaidOff = "Bank loan paid off. Credit score 52 of 100.";

        [TestCase(true)] [TestCase(false)] public void Paying_the_bank_off_raises_the_score(bool free)
        {
            Day(); Assert.IsTrue(debt.Borrow(Lender.Bank, 400)); Night(); g.NextDay(); debt.Data.score = DebtNumbers.Score; // bir taksit ödendi (#687)
            if (free) debt.Data.bank.free = 30;
            Assert.IsTrue(debt.PayOff(Lender.Bank));
            Assert.AreEqual(DebtNumbers.Score + DebtNumbers.OnTime, debt.Data.score);
            CollectionAssert.AreEqual(new[] { PaidOff }, Night().good.Where(n => n.Contains("Credit score")));
        }

        [Test] public void Borrowing_and_paying_back_the_same_day_never_raises_it()
        {
            Day();
            for (int i = 0; i < 5; i++) { Assert.IsTrue(debt.Borrow(Lender.Bank, 400)); Assert.IsTrue(debt.PayOff(Lender.Bank)); }
            Assert.AreEqual(DebtNumbers.Score, debt.Data.score);
            Night(); g.NextDay();
            Assert.IsTrue(debt.Borrow(Lender.Bank, 400)); Assert.IsTrue(debt.PayOff(Lender.Bank));
            Assert.AreEqual(DebtNumbers.Score, debt.Data.score, "ertesi gün de sayılmaz (#687)");
        }

        [Test] public void Paying_Riza_off_does_not_touch_the_score()
        {
            Day(); Assert.IsTrue(debt.Borrow(Lender.Shark, 500)); Assert.IsTrue(debt.PayOff(Lender.Shark));
            Assert.AreEqual(DebtNumbers.Score, debt.Data.score); Assert.IsFalse(Night().good.Any(n => n.Contains("Credit score")));
        }

        [Test] public void A_full_score_is_not_reported()
        {
            Day(); debt.Data.score = 100; Assert.IsTrue(debt.Borrow(Lender.Bank, 400)); Assert.IsTrue(debt.PayOff(Lender.Bank));
            Assert.AreEqual(100, debt.Data.score); Assert.IsFalse(Night().good.Any(n => n.Contains("Credit score")));
        }
    }

    static class SideBySide
    {
        /// Düğmeyi verilen düğmenin yanına koyar.
        public static VisualElement With(this VisualElement b, VisualElement next) { b.Add(new Label("x")); next.parent.Add(b); return b; }
    }
}
