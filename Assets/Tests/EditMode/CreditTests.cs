using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Kredi notunun rapordaki satırları, Loans penceresindeki açıklaması ve iki alacaklının birlikte geldiği haciz sahnesi (#591).
    /// İki tıklı onayı Casino > Borç Galerisi dener.
    public class CreditTests
    {
        Game g; Debt debt; World oldWorld, world; Crowd oldCrowd, crowd; GameObject loanGo;

        [SetUp] public void Up() => (oldWorld, oldCrowd) = (World.I, Crowd.I);
        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            if (loanGo) Object.DestroyImmediate(loanGo);
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }
        LoanView View() => (loanGo = new GameObject("LoanView")).AddComponent<LoanView>();

        void Day() { debt = new Debt(); g = Make.Day(debt, new Shop(), new ItemShop()); }
        /// Geceyi verilen parayla kapatır, rapor açık kalır.
        NightReport Night(int cash) { g.Set(Stat.Cash, cash, "test"); g.SkipNight(); return g.Report; }

        // ---------- rapor ----------
        [Test] public void A_payment_on_time_shows_the_new_score()
        {
            Day(); Assert.IsTrue(debt.Borrow(Lender.Bank, 400)); var r = Night(5000);
            Assert.AreEqual(DebtNumbers.Score + DebtNumbers.OnTime, debt.Data.score);
            Assert.AreEqual("Bank paid on time. Credit score 52 of 100.", r.good.Single()); Assert.IsEmpty(r.notes);
        }

        [Test] public void A_missed_payment_shows_the_new_score()
        {
            Day(); Assert.IsTrue(debt.Borrow(Lender.Bank, 400)); var r = Night(0);
            Assert.AreEqual("Missed payment: the bank, 1 of 3. Credit score 44 of 100.", r.notes.Single()); Assert.IsEmpty(r.good);
        }

        [Test] public void Riza_does_not_keep_a_score()
        {
            Day(); Assert.IsTrue(debt.Borrow(Lender.Shark, 500)); Assert.IsEmpty(Night(5000).good); g.NextDay();
            Assert.AreEqual("Missed payment: Rıza, 1 of 3.", Night(0).notes.Single()); Assert.AreEqual(DebtNumbers.Score, debt.Data.score);
        }

        [TestCase(100, 5000)] [TestCase(0, 0)] public void A_score_that_cannot_move_is_not_reported(int score, int cash)
        {
            Day(); Assert.IsTrue(debt.Borrow(Lender.Bank, 200)); debt.Data.score = score; var r = Night(cash);
            Assert.AreEqual(score, debt.Data.score); Assert.IsFalse(r.good.Concat(r.notes).Any(n => n.Contains("Credit score")));
        }

        // ---------- pencere ----------
        [Test] public void The_window_explains_the_score_with_the_real_numbers()
        {
            Assert.AreEqual("Each payment on time: score +2. Each one you miss: −6. A higher score raises your limit.", LoanView.ScoreText);
            Day(); int limit = debt.BankLimit; debt.Data.score = 90; Assert.Greater(debt.BankLimit, limit);
        }

        [Test] public void The_window_uses_short_lines_and_moves_the_credit_rule_to_hover()
        {
            Day();
            var ui = View().DrawForTest(debt, g);
            var cols = ui.Query(className: "loan-col").ToList();
            Assert.AreEqual(2, cols.Count);

            var bank = cols[0].Query<UnityEngine.UIElements.Label>(className: "loan-line").ToList();
            CollectionAssert.AreEqual(new[] { "10% interest, 7 nights", "Credit score 50 / 100" }, bank.Select(l => l.text));
            var score = bank[1];
            Assert.AreEqual(UnityEngine.UIElements.PickingMode.Position, score.pickingMode, "puan satırı hover almalı");
            Assert.AreEqual(LoanView.CreditTip(debt), score.tooltip);
            StringAssert.Contains($"Your limit is {Lang.Money(debt.BankLimit)}.", score.tooltip);
            StringAssert.Contains(LoanView.ScoreText, score.tooltip);
            Assert.IsFalse(bank.Any(l => l.text.Contains("Each payment") || l.text.Contains("Your limit")), "uzun kural ve limit satırda kalmamalı");
            Assert.AreEqual($"Borrow {Lang.Money(debt.BankLimit)}", cols[0].Query<UnityEngine.UIElements.Label>(className: "loan-amount").ToList().Last().text, "limit tekliflerde görünür");

            var shark = cols[1].Query<UnityEngine.UIElements.Label>(className: "loan-line").ToList();
            CollectionAssert.AreEqual(new[] { "30% interest, 5 nights", "No questions asked." }, shark.Select(l => l.text));
            Assert.AreEqual(LoanView.MissRule, ui.Q<UnityEngine.UIElements.Label>(className: "loan-rule")?.text);
        }

        [Test] public void A_running_loan_keeps_the_same_credit_hover()
        {
            Day();
            Assert.IsTrue(debt.Borrow(Lender.Bank, 400));
            var ui = View().DrawForTest(debt, g);
            var cols = ui.Query(className: "loan-col").ToList();
            var rows = cols[0].Query(className: "he-row").ToList();
            var row = rows.Find(r => r.Q<UnityEngine.UIElements.Label>(className: "he-name")?.text == "Credit score");
            Assert.IsNotNull(row);
            Assert.AreEqual("50 / 100", row.Q<UnityEngine.UIElements.Label>(className: "he-value").text);
            Assert.AreEqual(UnityEngine.UIElements.PickingMode.Position, row.pickingMode, "puan satırı hover almalı");
            Assert.AreEqual(LoanView.CreditTip(debt), row.tooltip);
            StringAssert.Contains($"Your limit is {Lang.Money(debt.BankLimit)}.", row.tooltip);
            StringAssert.Contains(LoanView.ScoreText, row.tooltip);
            Assert.IsFalse(cols[0].Query<UnityEngine.UIElements.Label>(className: "loan-line").ToList().Any(l => l.text.Contains("Each payment")), "uzun kural ayrı satırda olmamalı");
            Assert.IsNull(cols[1].Query(className: "he-row").ToList().Find(r => r.Q<UnityEngine.UIElements.Label>(className: "he-name")?.text == "Credit score"), "Rıza'da puan satırı yok");
        }

        // ---------- haciz sahnesi ----------
        [Test] public void Both_lenders_are_in_the_scene_when_they_come_together()
        {
            world = World.I = new GameObject("TestWorld").AddComponent<World>(); crowd = Crowd.I = new GameObject("TestCrowd").AddComponent<Crowd>();
            world.room = new GameObject("Room").AddComponent<RoomView>(); world.room.transform.SetParent(world.transform);
            g = Game.Open(Game.FindSystems()); g.NewGame(); g.MoveIn(VenueDefs.Of(1).Make(), 1500); world.Apply(g.Venue.hall, false);

            string[] Who(params Lender[] came) => Moments.Seizure(came).beats.Select(b => b.who).ToArray();
            string men = EventTexts.Name(Speaker.RizasMen), necmi = EventTexts.Name(Speaker.Necmi), riza = EventTexts.Name(Speaker.Riza);
            CollectionAssert.AreEqual(new[] { men, necmi, "The bank", riza }, Who(Lender.Bank, Lender.Shark));
            CollectionAssert.AreEqual(new[] { men, necmi, riza }, Who(Lender.Shark));
            CollectionAssert.AreEqual(new[] { "The bank", necmi, "The bank" }, Who(Lender.Bank));

            var both = Moments.Seizure(new[] { Lender.Bank, Lender.Shark });
            Assert.LessOrEqual(both.beats.Sum(b => b.seconds), 12); Assert.AreEqual(1, both.beats.Count(b => b.photo != null));
            Assert.AreNotEqual(both.beats[2].at, both.beats[3].at, "yan yana değil, kendi yerlerinde dururlar");
            foreach (var b in both.beats) Assert.LessOrEqual(b.line.Length, 80, b.line);
        }
    }
}
