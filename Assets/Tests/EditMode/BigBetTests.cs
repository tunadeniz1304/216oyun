using System.Linq;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Üç büyük bahis (#835): 6.4 "bir el daha", 7.2'de Rıza ile el, 6.8 teknesini koyan müşteri.
    public class BigBetTests
    {
        Game g; Events events; Debt debt; SpecialGuests special;

        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        GameSystem[] Systems()
        {
            events = new Events(new EmptySafeEvent(), new RizaEvent(), new StakeEvent());
            (debt, special) = (new Debt(), new SpecialGuests());
            return new GameSystem[] { new Staff(), events, debt, special };
        }

        void Open(int tier, int cash, int seed = 1)
        {
            Game.Close(); Sim.Hold = false;
            g = Make.Map(Systems());
            g.Core.seed = seed;
            g.MoveIn(Make.Room(tier), 0);
            g.Set(Stat.Cash, cash, "test");
        }

        void Load(SaveFile f)
        {
            Game.Close(); Sim.Hold = false;
            g = Game.Open(Systems());
            g.Load(f);
        }

        SaveFile Copy() => JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
        Choice Option(string key) => events.Card.choices.Single(c => c.key == key);
        void Card(string id) => Assert.IsNull(events.Try(id), id);
        /// true: el tuttu. Kartı kapatır.
        bool Play(string key)
        {
            events.Pick(key);
            bool won = events.Card.outcome == Outcome.Done;
            events.Continue();
            return won;
        }

        /// Rıza'dan borç ve kaçmış bir taksit.
        void Late()
        {
            if (debt.Data.shark.left > 0) debt.Forgive(Lender.Shark);
            Assert.IsTrue(debt.Borrow(Lender.Shark, 1000));
            debt.Data.shark.misses = 1;
            debt.Data.shark.free = 0;
        }

        // ---------- yazan ihtimal atılan ihtimaldir ----------
        [TestCase("6.4", "onemore", "one more hand 0", SpecialTuning.HandChance)]
        [TestCase("7.2", "hand", "riza hand 0", DebtNumbers.HandChance)]
        [TestCase("6.8", "accept", "stake", SpecialTuning.StakeChance)]
        public void The_printed_chance_is_the_rolled_chance(string id, string key, string dice, float chance)
        {
            const int seeds = 400;
            int wins = 0;
            for (int seed = 0; seed < seeds; seed++)
            {
                Open(2, 20000, seed);
                if (id == "7.2") Late();
                Card(id);
                Assert.AreEqual(chance, Option(key).chance);
                bool want = g.Dice(dice).NextDouble() < chance;
                bool won = Play(key);
                Assert.AreEqual(want, won, "tohum " + seed);
                if (won) wins++;
            }
            Assert.AreEqual(chance, wins / (float)seeds, .08f);
        }

        // ---------- 6.4 ----------
        [TestCase(2)] [TestCase(3)]
        public void One_more_hand_wipes_the_win_or_doubles_it(int tier)
        {
            bool sawWin = false, sawLoss = false;
            for (int seed = 0; seed < 100 && !(sawWin && sawLoss); seed++)
            {
                Open(tier, 90000, seed);
                Card("6.4");
                int owed = special.JackpotAmount, part = Mathf.CeilToInt(owed * 2 / (float)SpecialTuning.Parts);
                Assert.AreEqual(0, Option("onemore").cost);
                Assert.AreEqual(-part, Option("onemore").failEffects.Single().amount);
                StringAssert.Contains(Lang.Money(owed * 2), Option("onemore").failNote);
                float trust = g.Get(Stat.Trust), reputation = g.Get(Stat.Reputation);
                if (Play("onemore"))
                {
                    sawWin = true;
                    Assert.AreEqual(90000, g.Cash);
                    Assert.IsEmpty(special.Data.owed);
                }
                else
                {
                    sawLoss = true;
                    Assert.AreEqual(90000 - part, g.Cash);
                    Assert.AreEqual(owed * 2 - part, special.Data.owed.Single().left);
                    for (int night = 0; night < SpecialTuning.Parts; night++) /* bu gece ve kalan üç taksit */ { g.SkipNight(); g.NextDay(); }
                    Assert.IsEmpty(special.Data.owed);
                }
                Assert.AreEqual((trust, reputation), (g.Get(Stat.Trust), g.Get(Stat.Reputation)));
                Assert.AreEqual(1, special.Data.hands);
            }
            Assert.IsTrue(sawWin && sawLoss);
        }

        [Test] public void One_more_hand_needs_the_first_part_of_the_doubled_win()
        {
            Open(2, 0);
            int part = Mathf.CeilToInt(special.JackpotAmount * 2 / (float)SpecialTuning.Parts);
            g.Set(Stat.Cash, part - 1, "test");
            Card("6.4");
            Assert.AreEqual("Not enough cash", Option("onemore").why);
            Assert.IsNull(Option("broken").why, "her zaman açık bir yol kalır");
            Open(2, part);
            Card("6.4");
            Assert.IsNull(Option("onemore").why);
        }

        // ---------- 7.2 ----------
        [Test] public void The_hand_is_offered_only_when_the_debt_is_late()
        {
            Open(1, 5000);
            Assert.IsTrue(debt.Borrow(Lender.Shark, 1000));
            Card("7.2");
            Assert.IsFalse(events.Card.choices.Exists(c => c.key == "hand"));
        }

        [Test] public void A_hand_with_Riza_wipes_the_debt_or_grows_it_by_half()
        {
            bool sawWin = false, sawLoss = false;
            for (int seed = 0; seed < 100 && !(sawWin && sawLoss); seed++)
            {
                Open(1, 5000, seed);
                Late();
                int owed = debt.Data.shark.owed, left = debt.Data.shark.left;
                Card("7.2");
                StringAssert.Contains(Lang.Money(owed + owed / 2), Option("hand").failNote);
                if (Play("hand")) { sawWin = true; Assert.AreEqual((0, 0), (debt.Data.shark.left, debt.Data.shark.owed)); }
                else
                {
                    sawLoss = true;
                    Assert.AreEqual((owed + owed / 2, left, false), (debt.Data.shark.owed, debt.Data.shark.left, debt.Data.shark.grace));
                }
                Assert.AreEqual(5000 + 1000, g.Cash, "elin kendisi kasaya dokunmaz");
            }
            Assert.IsTrue(sawWin && sawLoss);
        }

        [Test] public void Riza_plays_at_most_twice_even_after_loading()
        {
            Open(1, 5000);
            for (int i = 0; i < DebtNumbers.Hands; i++) { Late(); Card("7.2"); Assert.IsNull(Option("hand").why); Play("hand"); }
            Load(Copy());
            Assert.AreEqual(DebtNumbers.Hands, debt.Data.hands);
            Late();
            Card("7.2");
            Assert.AreEqual("No more hands", Option("hand").why);
        }

        // ---------- 6.8 ----------
        [TestCase(2)] [TestCase(3)]
        public void The_stake_pays_or_costs_the_value_of_the_venue(int tier)
        {
            int stake = SpecialTuning.Stake[tier - 1];
            bool sawWin = false, sawLoss = false;
            for (int seed = 0; seed < 100 && !(sawWin && sawLoss); seed++)
            {
                Open(tier, 50000, seed);
                g.Set(Stat.Heat, 40, "test");
                Card("6.8");
                bool won = Play("accept");
                if (won) sawWin = true; else sawLoss = true;
                Assert.AreEqual(50000 + (won ? stake : -stake), g.Cash);
                Assert.AreEqual(40 + SpecialTuning.StakeHeat, g.Get(Stat.Heat), .01f);
            }
            Assert.IsTrue(sawWin && sawLoss);
        }

        [Test] public void The_stake_cannot_be_taken_without_its_value_in_cash()
        {
            Open(2, SpecialTuning.Stake[1] - 1);
            Assert.IsFalse(events.Find("6.8").CanHappen());
            Card("6.8");
            Assert.AreEqual("Not enough cash", Option("accept").why);
            int cash = g.Cash;
            Play("refuse");
            Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void A_stake_is_never_free_of_heat()
        {
            Open(2, 50000);
            g.Set(Stat.Heat, 100 - SpecialTuning.StakeHeat, "test");
            Card("6.8");
            Assert.IsNull(Option("accept").why); Play("refuse");
            Open(2, 50000);
            g.Set(Stat.Heat, 101 - SpecialTuning.StakeHeat, "test");
            Card("6.8");
            Assert.AreEqual("The police are watching", Option("accept").why, "ısının bedeli sığmıyorsa el oynanmaz (#742)");
        }

        // ---------- süre ve seçenekler ----------
        [TestCase("6.4", "broken")] [TestCase("7.2", "wait")] [TestCase("6.8", "refuse")]
        public void Running_out_of_time_never_gambles(string id, string safe)
        {
            Open(2, 50000);
            if (id == "7.2") Late();
            Card(id);
            Assert.AreEqual(safe, events.TimeoutChoice.key);
            Assert.IsNull(events.TimeoutChoice.chance);
        }

        /// Hiçbir yeni seçenek ötekilerin hepsinden iyi ya da hepsinden kötü değil (#688).
        [Test] public void Trying_is_a_real_choice()
        {
            // 6.4: ortalamada hemen ödemekten pahalı, Rıza'dan borçtan ucuz; güven ve itibar kazandırmaz
            float hand = (1 - SpecialTuning.HandChance) * 2;
            Assert.Greater(hand, 1);
            Assert.Less(hand, 1 + DebtNumbers.SharkRate);
            // Rıza: ortalamada borcu ödemekten pahalı, kaybetmek süre istemekten ağır
            Assert.Greater((1 - DebtNumbers.HandChance) * (1 + DebtNumbers.HandGrowth), 1);
            Assert.Greater(DebtNumbers.HandGrowth, DebtNumbers.MoreTime);
            // 6.8: ortalamada biraz kazandırır ama ısı her durumda gelir, para da gidebilir
            Assert.Greater(SpecialTuning.StakeChance, .5f);
            Assert.Less(SpecialTuning.StakeChance, 1);
            Assert.Greater(SpecialTuning.StakeHeat, 0);
        }

        // ---------- kayıt ----------
        [TestCase("6.4", "onemore")] [TestCase("7.2", "hand")] [TestCase("6.8", "accept")]
        public void Loading_does_not_roll_again(string id, string key)
        {
            for (int seed = 0; seed < 20; seed++)
            {
                Open(2, 50000, seed);
                if (id == "7.2") Late();
                var before = Copy();
                Card(id);
                bool first = Play(key);
                Load(before);
                Card(id);
                Assert.AreEqual(first, Play(key), "tohum " + seed);
            }
        }

        [Test] public void An_old_save_without_the_counters_loads()
        {
            Open(1, 5000);
            Late();
            var f = Copy();
            foreach (var s in f.systems) s.json = Regex.Replace(s.json, ",\"hands\":\\d+", "");
            Assert.IsFalse(f.systems.Any(s => s.json.Contains("\"hands\"")));
            Load(f);
            Assert.AreEqual((0, 0, 1), (debt.Data.hands, special.Data.hands, debt.Data.shark.misses));
        }
    }
}
