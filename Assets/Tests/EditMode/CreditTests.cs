using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kredi notunun rapordaki satırları, Loans penceresindeki açıklaması ve iki alacaklının birlikte geldiği haciz sahnesi (#591).
    /// İki tıklı onayı Casino > Borç Galerisi dener.
    public class CreditTests
    {
        Game g; Debt debt; World oldWorld, world; Crowd oldCrowd, crowd;

        [SetUp] public void Up() => (oldWorld, oldCrowd) = (World.I, Crowd.I);
        [TearDown] public void Down()
        {
            Game.Close(); Sim.Hold = false;
            if (crowd) Object.DestroyImmediate(crowd.gameObject);
            if (world) Object.DestroyImmediate(world.gameObject);
            (World.I, Crowd.I) = (oldWorld, oldCrowd);
        }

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
            Assert.AreEqual("Each payment on time: score +2. Each one you miss: -6. A higher score raises your limit.", LoanView.ScoreText);
            Day(); int limit = debt.BankLimit; debt.Data.score = 90; Assert.Greater(debt.BankLimit, limit);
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
