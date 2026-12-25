using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Bedel seçmeden önce yazar (#495): 6.4, 7.1 ve 7.2'nin düğmelerindeki tutar, seçince ödenenle aynıdır.
    public class DebtCardPriceTests
    {
        Game g; Events events; Debt debt; SpecialGuests special;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        void Open(int tier, int cash, int seed = 1234)
        {
            Game.Close(); Sim.Hold = false;
            events = new Events(new GangEvent(), new RizaEvent(), new EmptySafeEvent());
            (debt, special) = (new Debt(), new SpecialGuests());
            g = Make.Map(new Staff(), events, debt, special);
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
        }
        string Label(string key) => events.Card.choices.Single(c => c.key == key).note;
        /// Yazıdaki paralar, sırayla.
        static int[] Money(string text) => Regex.Matches(text, @"\$([\d,]+)").Select(m => int.Parse(m.Groups[1].Value.Replace(",", ""))).ToArray();
        void Night() { g.SkipNight(); if (g.Phase == Phase.Report) g.NextDay(); }

        // ---------- 7.1 ----------
        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void Bargain_says_what_a_deal_costs(int tier)
        {
            for (int seed = 0; seed < 50; seed++)
            {
                Open(tier, 9000, seed);
                events.Try("7.1");
                var haggle = events.Card.choices.Single(c => c.key == "haggle");
                Assert.AreEqual(GangEvent.HaggleChance(g.Get(Stat.Reputation)), haggle.chance);
                int said = -haggle.effects.Single(c => c.stat == Stat.Cash).amount;
                events.Pick("haggle");
                if (events.Card.result == null) continue;
                Assert.AreEqual(9000 - said, g.Cash);
                return;
            }
            Assert.Fail("pazarlık hiç tutmadı");
        }

        // ---------- 6.4 ----------
        [TestCase(2)] [TestCase(3)] public void Borrowing_says_the_nightly_part_the_nights_and_the_total(int tier)
        {
            Open(tier, 100);
            events.Try("6.4");
            string label = Label("borrow");
            var said = Money(label);
            StringAssert.Contains(DebtNumbers.SharkNights + " nights", label);
            events.Pick("borrow"); events.Continue();
            Assert.AreEqual(new[] { debt.Data.shark.Instalment, debt.Data.shark.owed }, said);
            Assert.AreEqual(DebtNumbers.SharkNights, debt.Data.shark.left);
        }

        [TestCase(2)] [TestCase(3)] public void Instalments_say_the_nights_and_the_total(int tier)
        {
            Open(tier, 90000);
            events.Try("6.4");
            string label = Label("instalments");
            int said = Money(label).Single(), nights = int.Parse(Regex.Match(label, @"(\d+) more nights").Groups[1].Value), first = events.Card.choices.Single(c => c.key == "instalments").cost;
            events.Pick("instalments"); events.Continue();
            Assert.AreEqual(90000 - first, g.Cash);
            Assert.AreEqual(said, first + special.Data.owed.Single().left);
            for (int i = 0; i <= nights; i++) { Assert.IsNotEmpty(special.Data.owed, "gece " + i); Night(); }
            Assert.IsEmpty(special.Data.owed);
        }

        /// Kazanç dörde bölünmese de son gece doğru: 6 dolar 2 + 2 + 2'dir.
        [TestCase(1500, 3)] [TestCase(5000, 3)] [TestCase(1001, 3)] [TestCase(6, 2)] [TestCase(1, 0)]
        public void The_nights_after_the_first_part(int owed, int nights) => Assert.AreEqual(nights, EmptySafeEvent.NightsLeft(owed));

        // ---------- 7.2 ----------
        [Test] public void More_time_says_how_much_the_debt_grows()
        {
            Open(1, 5000);
            Assert.IsTrue(debt.Borrow(Lender.Shark, 1000));
            g.Set(Stat.Cash, 0, "test");
            g.SkipNight(); g.NextDay(); events.Step();
            Assert.AreEqual("7.2", events.Card.what.Id);
            int before = debt.Data.shark.owed;
            var said = Money(Label("wait"));
            events.Pick("wait");
            Assert.AreEqual(new[] { debt.Data.shark.owed - before }, said);
            Assert.Greater(said[0], 0);
        }
    }
}
