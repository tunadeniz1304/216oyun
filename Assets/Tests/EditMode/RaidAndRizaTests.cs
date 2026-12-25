using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// 5.4'te gizli çıkışın şansı seçmeden önce yazar, 7.2 borcunu gününde ödeyene de gelir (#550).
    public class RaidAndRizaTests
    {
        Game g; Events events; Debt debt;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        Choice Choice(string key) => events.Card.choices.Find(c => c.key == key);
        void Answer(string key) { events.Pick(key); events.Continue(); }
        void Night() { g.SkipNight(); g.NextDay(); events.Step(); }

        // ---------- 5.4 ----------
        [Test] public void Every_risky_way_out_of_a_raid_says_its_chance()
        {
            var police = new Police { TestDoor = true };
            events = new Events(new RaidEvent());
            g = Make.Map(events, police);
            g.MoveIn(Make.Room(2), 0);
            g.Set(Stat.Cash, 50000, "test"); g.Set(Stat.Heat, 90, "test");
            Assert.IsTrue(g.OpenNight());
            Assert.IsNull(events.Try("5.4"));
            Assert.AreEqual(.8f, Choice("backdoor").chance);
            Assert.AreEqual("Heat +10 after the raid. Pay or lose", Choice("backdoor").failNote);
            int bribe = UnityEngine.Mathf.RoundToInt(PoliceNumbers.BribeChance(90) * 100);
            Assert.AreNotEqual(80, bribe, "iki şans karışmasın");
            Assert.AreEqual(bribe, System.Math.Round(Choice("bribe").chance.Value * 100));
            foreach (var c in events.Card.choices) StringAssert.DoesNotContain("{", c.label);
        }

        // ---------- 7.2 ----------
        void Borrowed(params CardEvent[] cards)
        {
            events = new Events(cards.Length > 0 ? cards : new CardEvent[] { new RizaEvent() });
            debt = new Debt();
            g = Make.Map(new Staff(), events, debt);
            g.MoveIn(Make.Room(1), 0);
            g.Set(Stat.Cash, 5000, "test");
            Assert.IsTrue(debt.Borrow(Lender.Shark, 1000));
        }

        /// Kart gelene kadar geceleri geçer. Taksitler gününde ödenir.
        bool Visited()
        {
            while (events.Card == null && debt.Data.shark.left > 0) Night();
            return events.Card != null;
        }
        void UntilVisited() { for (int i = 0; i < 40; i++) { Borrowed(); g.Core.seed = i; if (Visited()) return; } Assert.Fail("hiç gelmedi"); }

        [Test] public void They_also_visit_someone_who_pays_on_time()
        {
            UntilVisited();
            Assert.AreEqual("7.2", events.Card.what.Id); Assert.AreEqual(0, debt.Data.shark.misses);
            StringAssert.EndsWith("It is due tonight.", events.Card.line);
        }

        [Test] public void Paying_in_the_morning_covers_that_night()
        {
            UntilVisited();
            int left = debt.Data.shark.left, cash = g.Cash, cost = Choice("pay").cost;
            Answer("pay"); Assert.AreEqual(cash - cost, g.Cash); Assert.AreEqual(left - 1, debt.Data.shark.left);
            Night(); Assert.AreEqual(cash - cost, g.Cash, "aynı gece ikinci taksit alınmaz");
            Assert.IsNull(events.Card, "bir borçta bir hatırlatma");
        }

        [Test] public void Asking_for_time_on_time_skips_the_night_and_costs_more()
        {
            UntilVisited();
            var loan = debt.Data.shark; int owed = loan.owed, left = loan.left, cash = g.Cash;
            Answer("wait"); Assert.Greater(loan.owed, owed);
            Night(); Assert.AreEqual((cash, left, 0), (g.Cash, loan.left, loan.misses));
        }

        [Test] public void A_missed_payment_still_brings_them_once_and_for_sure()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                Borrowed(); g.Core.seed = seed; g.Set(Stat.Cash, 0, "test");
                Night();
                Assert.AreEqual("7.2", events.Card?.what.Id); Assert.AreEqual(1, debt.Data.shark.misses);
                Assert.AreEqual(1, events.Data.waiting.Count(id => id == "7.2"));
                StringAssert.EndsWith("It is late.", events.Card.line);
            }
        }

        [Test] public void Nobody_comes_without_a_loan()
        {
            Borrowed(); Assert.IsTrue(debt.PayOff(Lender.Shark));
            Assert.AreEqual("This cannot happen now", events.Try("7.2"));
            for (int i = 0; i < 20; i++) { Night(); Assert.IsNull(events.Card); }
        }

        /// Öteki kartların arasında da görülür: oyunun bütün kartlarıyla, borcu gününde ödenen oyunların en az dörtte birinde.
        [Test] public void Among_all_the_cards_they_are_seen_often_enough()
        {
            int seen = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                events = new Events(); debt = new Debt();
                g = Make.Map(new Staff(), events, debt);
                g.MoveIn(Make.Room(1), 0); g.Core.seed = seed;
                while (g.Night < 8) { g.SkipNight(); g.NextDay(); }
                g.Set(Stat.Cash, 50000, "test");
                Assert.IsTrue(debt.Borrow(Lender.Shark, 1000));
                while (debt.Data.shark.left > 0)
                {
                    g.SkipNight(); g.NextDay();
                    if (events.Data.waiting.Contains("7.2")) { seen++; break; }
                }
            }
            UnityEngine.Debug.Log($"7.2 gelen borç: {seen}/60");
            Assert.That(seen, Is.InRange(15, 55));
        }
    }
}
