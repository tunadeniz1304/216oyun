using System;
using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Tests.WP9
{
    [TestFixture]
    public class StreetNightCalculatorTests
    {
        private StreetCheatInput MidInput()
        {
            var input = new StreetCheatInput();
            input.Kind = GameKind.HiLo;
            input.Bet = 50;
            input.CheatSkill = 3;
            input.OpponentAttention = 0.5f;
            input.ReflexQuality = 0.8f;
            input.GameDifficulty = StreetGameRules.DifficultyHiLo;
            return input;
        }

        [Test]
        public void CatchRisk_IsWithinBounds_ForExtremeInputs()
        {
            var calc = new StreetNightCalculator();
            var safest = new StreetCheatInput();
            // BAL18-04 tabanları yükseltti (Hi-Lo 0.04); en düşük tabanlı oyun
            // (HighCard 0.025) + en düşük zorlukla alt sınır klamplenmesi sınanır.
            safest.Kind = GameKind.HighCard;
            safest.Bet = 0;
            safest.CheatSkill = 5;
            safest.OpponentAttention = 0f;
            safest.ReflexQuality = 1f;
            safest.GameDifficulty = 0;
            float minRisk = StreetNightCalculator.CalculateCatchRisk(safest);
            Assert.AreEqual(StreetNightCalculator.MinCatchRisk, minRisk, 0.0001f);

            var riskiest = new StreetCheatInput();
            riskiest.Bet = 10000;
            riskiest.CheatSkill = 1;
            riskiest.OpponentAttention = 1f;
            riskiest.ReflexQuality = 0f;
            riskiest.GameDifficulty = 40;
            float maxRisk = StreetNightCalculator.CalculateCatchRisk(riskiest);
            Assert.AreEqual(StreetNightCalculator.MaxCatchRisk, maxRisk, 0.0001f);
            Assert.Greater(maxRisk, minRisk);
            // D-27 çarpansal formülde $10.000 bahis tavanı aşar (1 + bahis/250).
            riskiest.GameDifficulty = 20;
            Assert.AreEqual(StreetNightCalculator.MaxCatchRisk,
                StreetNightCalculator.CalculateCatchRisk(riskiest), 0.0001f);
        }

        [Test]
        public void CatchRisk_IsMonotonicInEachFactor()
        {
            StreetCheatInput byBet = MidInput();
            byBet.Bet = 250;
            Assert.Greater(StreetNightCalculator.CalculateCatchRisk(byBet),
                StreetNightCalculator.CalculateCatchRisk(MidInput()));

            StreetCheatInput byAttention = MidInput();
            byAttention.OpponentAttention = 1f;
            Assert.Greater(StreetNightCalculator.CalculateCatchRisk(byAttention),
                StreetNightCalculator.CalculateCatchRisk(MidInput()));

            StreetCheatInput bySkill = MidInput();
            bySkill.CheatSkill = 5;
            Assert.Less(StreetNightCalculator.CalculateCatchRisk(bySkill),
                StreetNightCalculator.CalculateCatchRisk(MidInput()),
                "hile becerisi riski azaltmalı");

            StreetCheatInput byDifficulty = MidInput();
            byDifficulty.GameDifficulty = StreetGameRules.DifficultyStreetCraps;
            Assert.Greater(StreetNightCalculator.CalculateCatchRisk(byDifficulty),
                StreetNightCalculator.CalculateCatchRisk(MidInput()));
        }

        [Test]
        public void CatchRisk_ReflexFailureSpikes()
        {
            StreetCheatInput failed = MidInput();
            failed.ReflexQuality = 0.2f;
            StreetCheatInput narrowPass = MidInput();
            narrowPass.ReflexQuality = 0.61f;
            float gap = StreetNightCalculator.CalculateCatchRisk(failed)
                      - StreetNightCalculator.CalculateCatchRisk(narrowPass);
            // Kalite farkının doğrusal etkisi + başarısızlık sıçraması birlikte görülmeli.
            Assert.Greater(gap, StreetNightCalculator.FailSpike - 0.001f);
            Assert.Less(StreetNightCalculator.CalculateCatchRisk(MidInput()),
                StreetNightCalculator.CalculateCatchRisk(failed));
        }

        // D-27 + BAL18-04: nötr girdide (dikkat 0,5; beceri 3; oyun zorluğu) risk
        // güncel BALANCE tabanlarından üretilir: taban × ödemeÖlçeği × (1 + 50/250) × kalite.
        [Test]
        public void CatchRisk_NeutralMatchesBalanceBases()
        {
            StreetCheatInput hiLoGood = MidInput();
            Assert.AreEqual(0.040f * 1.2f * 1.15f,
                StreetNightCalculator.CalculateCatchRisk(hiLoGood), 0.0005f);

            StreetCheatInput hiLoPerfect = MidInput();
            hiLoPerfect.ReflexQuality = 1f;
            Assert.AreEqual(0.040f * 1.2f * 0.85f,
                StreetNightCalculator.CalculateCatchRisk(hiLoPerfect), 0.0005f);

            StreetCheatInput shellGood = MidInput();
            shellGood.Kind = GameKind.ShellGame;
            shellGood.GameDifficulty = StreetGameRules.DifficultyShellGame;
            Assert.AreEqual(0.065f * 1.2875f * 1.2f * 1.15f,
                StreetNightCalculator.CalculateCatchRisk(shellGood), 0.0005f);

            Assert.AreEqual(0.030f, StreetNightCalculator.GetCatchBase(GameKind.StreetCraps), 0.0001f);
            Assert.AreEqual(0.025f, StreetNightCalculator.GetCatchBase(GameKind.HighCard), 0.0001f);
            Assert.AreEqual(0.040f, StreetNightCalculator.GetCatchBase(GameKind.HiLo), 0.0001f);
            Assert.AreEqual(0.065f, StreetNightCalculator.GetCatchBase(GameKind.ShellGame), 0.0001f);
        }

        [Test]
        public void CatchRisk_HighBetAndLowSkillAreNoticeablyRiskier()
        {
            StreetCheatInput lowBet = MidInput();
            lowBet.Bet = 10;
            lowBet.CheatSkill = 1;
            StreetCheatInput highBet = MidInput();
            highBet.Bet = 100;
            highBet.CheatSkill = 1;
            float low = StreetNightCalculator.CalculateCatchRisk(lowBet);
            float high = StreetNightCalculator.CalculateCatchRisk(highBet);
            Assert.Greater(high, low * 1.3f, "yüksek bahis riski belirgin artırmalı");
            Assert.Greater(high, 0.07f, "$100 Hi-Lo hilesi ~%7+ yakalanma");
        }

        [Test]
        public void ResolveCheat_UsesRngDeterministically()
        {
            var calc = new StreetNightCalculator();
            var state = new GameState();
            var caughtRng = new StubGameRandom();
            caughtRng.EnqueueFloats(0f);
            StreetCheatResolution caught = calc.ResolveCheat(state, MidInput(), caughtRng);
            Assert.IsTrue(caught.Caught);
            Assert.AreEqual("street_caught", caught.EndReasonCode);

            var safeRng = new StubGameRandom();
            safeRng.EnqueueFloats(0.999f);
            StreetCheatResolution safe = calc.ResolveCheat(state, MidInput(), safeRng);
            Assert.IsFalse(safe.Caught);
            Assert.AreEqual(caught.CatchRisk, safe.CatchRisk, 0.0001f);
            Assert.AreEqual("street_not_caught", safe.EndReasonCode);
        }

        [Test]
        public void ResolveCheat_NullRngThrowsInsteadOfAutoSafe()
        {
            var calc = new StreetNightCalculator();
            Assert.Throws<ArgumentNullException>(() => calc.ResolveCheat(new GameState(), MidInput(), null));
        }

        [Test]
        public void Penalty_IsWinningsPlusQuarterOfStake()
        {
            var calc = new StreetNightCalculator();
            var balance = new BalanceConfigData();
            Assert.AreEqual(0.25f, balance.StreetCaughtStakeLossRatio, 0.0001f);
            Assert.AreEqual(275, calc.CalculateCaughtPenalty(100, 250, balance));
            Assert.AreEqual(25, calc.CalculateCaughtPenalty(100, 0, balance));
            Assert.AreEqual(25, calc.CalculateCaughtPenalty(100, -40, balance),
                "negatif gece kârı cezaya indirim yazmaz");
            Assert.AreEqual(18, calc.CalculateCaughtPenalty(33, 10, balance),
                "33 x %25 = 8,25 -> 8 yuvarlanır, toplam 18");
            balance.StreetCaughtStakeLossRatio = 0.10f;
            Assert.AreEqual(10, calc.CalculateCaughtPenalty(100, 0, balance));
        }

        [Test]
        public void CloseGameForNight_AddsOnceAndBlocksThatNightOnly()
        {
            var calc = new StreetNightCalculator();
            var state = new GameState();
            state.NightNumber = 3;
            calc.CloseGameForNight(state, GameKind.HiLo);
            calc.CloseGameForNight(state, GameKind.HiLo);
            CollectionAssert.AreEqual(new[] { "hi_lo" }, state.Street.ClosedGameIds);
            Assert.AreEqual(3, state.Street.ClosedUntilNight);
            Assert.IsTrue(StreetNightCalculator.IsGameClosed(state, GameKind.HiLo, 3));
            Assert.IsFalse(StreetNightCalculator.IsGameClosed(state, GameKind.HiLo, 4));
            Assert.IsFalse(StreetNightCalculator.IsGameClosed(state, GameKind.ShellGame, 3));
        }
    }
}
