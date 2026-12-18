using System.Collections.Generic;
using NUnit.Framework;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.SmokeTest;

namespace HouseEdge.Tests.WP9
{
    // UX-B saf mantık testleri: H-06 tahmin taşıyan Roll aksiyonu, H-05 hile
    // etkisinin eli gerçekten kilitlemesi, H-07 tuş dizisi gösterim modeli,
    // H-08 fiş rayı kırpması ve H-04 zamanlama çubuğu bölgeleri.
    [TestFixture]
    public class StreetUxTests
    {
        private static MiniGameAction Roll(string guess)
        {
            return StreetCrapsSession.CreateRollAction(guess);
        }

        // ------------------------------------------------------------ H-06

        [Test]
        public void CrapsRollAction_CarriesGuessValue()
        {
            MiniGameAction under = Roll(StreetCrapsSession.GuessUnder);
            Assert.IsNotNull(under);
            Assert.AreEqual(StreetCrapsSession.ActionRoll, under.ActionId);
            Assert.AreEqual(StreetCrapsSession.GuessUnder, under.StringValue);

            Assert.AreEqual(StreetCrapsSession.GuessOver, Roll(StreetCrapsSession.GuessOver).StringValue);
            Assert.IsNull(Roll(""));
            Assert.IsNull(Roll(null));
            Assert.IsNull(Roll("sideways"));
        }

        [Test]
        public void CrapsRollAction_ResolvesWithGuess()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(1, 2);
            var session = new StreetCrapsSession(null);
            session.StartRound(100, "seven_house_wins", 0f, rng);
            MiniGameRoundResult result = session.Act(Roll(StreetCrapsSession.GuessUnder));
            Assert.AreEqual(MiniGameOutcome.Won, result.Outcome);
            Assert.AreEqual(200, result.GrossPayout);
        }

        [Test]
        public void CrapsCheatRig_LoadsDiceForGuess()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(6, 6);
            var session = new StreetCrapsSession(null);
            session.StartRound(100, "seven_house_wins", 0f, rng);
            Assert.AreEqual(12, session.LastSum);

            string hint;
            Assert.IsTrue(StreetCheatEffects.TryApplyCheatEffect(
                session, GameKind.StreetCraps, StreetCrapsSession.GuessUnder, out hint));
            Assert.AreEqual(StreetCheatEffects.HintCrapsUnder, hint);
            Assert.AreEqual(1, session.Die1);
            Assert.AreEqual(2, session.Die2);
            Assert.AreEqual(3, session.LastSum);

            MiniGameRoundResult result = session.Act(Roll(StreetCrapsSession.GuessUnder));
            Assert.AreEqual(MiniGameOutcome.Won, result.Outcome);
        }

        // ------------------------------------------------------------ H-05 Hi-Lo

        private static HiLoSession RiggedHiLo(params CardState[] cards)
        {
            var session = new HiLoSession(null, new List<CardState>(cards));
            session.StartRound(50, "standard", 0f, new StubGameRandom());
            return session;
        }

        [Test]
        public void HiLoCheatRig_GuaranteesChosenDirection()
        {
            HiLoSession session = RiggedHiLo(
                new CardState(7, Suit.Spades),
                new CardState(2, Suit.Hearts),
                new CardState(13, Suit.Clubs));
            Assert.AreEqual(7, session.CurrentCard.Rank);

            Assert.IsTrue(session.TryRigNextCardTowards(true));
            Assert.IsTrue(session.RiggedNextCard.HasValue);
            Assert.AreEqual(13, session.RiggedNextCard.Value.Rank);

            var action = new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh };
            MiniGameRoundResult result = session.Act(action);
            Assert.IsNull(result, "doğru tahmin eli sürdürür, kaybettirmez");
            Assert.AreEqual(1, session.CorrectGuesses);
            Assert.AreEqual(13, session.CurrentCard.Rank);
            Assert.IsFalse(session.RiggedNextCard.HasValue, "kilitli kart çekildi");
        }

        [Test]
        public void HiLoCheatRig_LowerDirectionAndImpossibleCase()
        {
            HiLoSession session = RiggedHiLo(
                new CardState(7, Suit.Spades),
                new CardState(13, Suit.Clubs),
                new CardState(2, Suit.Hearts));
            Assert.IsTrue(session.TryRigNextCardTowards(false));
            Assert.AreEqual(2, session.RiggedNextCard.Value.Rank);

            HiLoSession stuck = RiggedHiLo(
                new CardState(13, Suit.Spades),
                new CardState(2, Suit.Hearts));
            Assert.IsFalse(stuck.TryRigNextCardTowards(true), "As üstünde kart yok");
            Assert.IsFalse(stuck.RiggedNextCard.HasValue);
        }

        [Test]
        public void StreetCheatEffects_HiLoThroughWrapper()
        {
            var inner = new HiLoSession(null, new List<CardState>
            {
                new CardState(7, Suit.Spades),
                new CardState(2, Suit.Hearts),
                new CardState(13, Suit.Clubs)
            });
            var wrapped = new StreetHiLoSession(inner);
            wrapped.StartRound(50, "standard", 0f, new StubGameRandom());

            string hint;
            Assert.IsTrue(StreetCheatEffects.TryApplyCheatEffect(
                wrapped, GameKind.HiLo, MiniGameActionIds.GuessHigh, out hint));
            Assert.AreEqual(StreetCheatEffects.HintHiLoHigher, hint);
            Assert.AreEqual(13, inner.RiggedNextCard.Value.Rank);

            wrapped.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh });
            Assert.AreEqual(13, inner.CurrentCard.Rank);
            Assert.AreEqual(1, inner.CorrectGuesses);
        }

        // ------------------------------------------------------------ H-05 üç kâğıt / yüksek kart

        [Test]
        public void ShellCheatMark_MarksTrueCup_PickStillDecides()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(1);
            var session = new ShellGameSession(null);
            session.StartRound(100, "fair", 0f, rng);
            Assert.AreEqual(-1, session.CheatMarkedPosition);

            string hint;
            Assert.IsTrue(StreetCheatEffects.TryApplyCheatEffect(
                session, GameKind.ShellGame, null, out hint));
            Assert.AreEqual(StreetCheatEffects.HintShellMarked, hint);
            Assert.AreEqual(1, session.CheatMarkedPosition);
            Assert.AreEqual(session.RevealedPosition, session.CheatMarkedPosition);

            // Yanlış kupa işaretli olsa da kaybettirir; işaret bilgi avantajıdır.
            var rng2 = new StubGameRandom();
            rng2.EnqueueInts(1);
            var session2 = new ShellGameSession(null);
            session2.StartRound(100, "fair", 0f, rng2);
            session2.ApplyCheatMark();
            MiniGameRoundResult lost = session2.Act(new MiniGameAction { ActionId = "pick_0" });
            Assert.AreEqual(MiniGameOutcome.Lost, lost.Outcome);

            MiniGameRoundResult won = session.Act(new MiniGameAction { ActionId = "pick_1" });
            Assert.AreEqual(MiniGameOutcome.Won, won.Outcome);
        }

        [Test]
        public void HighCardCheatRig_GuaranteesDirection()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(8, 14);
            var session = new HighCardSession(null);
            session.StartRound(100, "standard", 0f, rng);
            Assert.AreEqual(8, session.PlayerRank);

            string hint;
            Assert.IsTrue(StreetCheatEffects.TryApplyCheatEffect(
                session, GameKind.HighCard, HighCardSession.ActionGuessLow, out hint));
            Assert.AreEqual(StreetCheatEffects.HintHighCardLower, hint);

            MiniGameRoundResult result = session.Act(
                new MiniGameAction { ActionId = HighCardSession.ActionGuessLow });
            Assert.AreEqual(7, session.DrawnRank, "kilitli çekiliş rng kuyruğunu ezer");
            Assert.AreEqual(MiniGameOutcome.Won, result.Outcome);
        }

        [Test]
        public void HighCardCheatRig_ImpossibleDirectionRejected()
        {
            var rng = new StubGameRandom();
            rng.EnqueueInts(14);
            var session = new HighCardSession(null);
            session.StartRound(100, "standard", 0f, rng);
            Assert.IsFalse(session.RigNextDrawTowards(true));
            Assert.IsTrue(session.RigNextDrawTowards(false));
        }

        // ------------------------------------------------------------ H-05 sayaç kapısı

        private static GameState CheatCounterState()
        {
            var state = new GameState();
            state.NightNumber = 1;
            state.CurrentMode = NightMode.Street;
            state.Resources.Cash = 500;
            state.Player.Attributes.Cool = 3;
            state.Player.CheatSkill = 1;
            return state;
        }

        private static StreetCheatInput CounterInput(float quality)
        {
            var input = new StreetCheatInput();
            input.Kind = GameKind.HiLo;
            input.Bet = 50;
            input.CheatSkill = 1;
            input.OpponentAttention = 0.5f;
            input.ReflexQuality = quality;
            input.GameDifficulty = StreetGameRules.GetDifficulty(GameKind.HiLo);
            return input;
        }

        [Test]
        public void FailedCheat_DoesNotCountTowardSkillOrMilestone()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = CheatCounterState();
            flow.BeginStreetNight(state, new BalanceConfigData());
            var rng = new StubGameRandom();
            rng.EnqueueFloats(0.999f, 0.999f, 0.999f);

            for (int i = 0; i < 3; i++)
            {
                StreetCheatResolution res = flow.ResolveCheatAndApply(
                    state, GameKind.HiLo, CounterInput(0.2f), rng, false);
                Assert.IsFalse(res.Caught, "zar yakalanmadı; risk yine de atıldı");
            }

            Assert.AreEqual(0, state.Career.SuccessfulStreetCheats,
                "başarısız deneme sayaç/beceri kasamaz");
            Assert.AreEqual(1, state.Player.CheatSkill);
            Assert.IsFalse(flow.LastCheatIncreasedSkill);
        }

        [Test]
        public void SuccessfulCheat_StillCountsTowardSkill()
        {
            var flow = new StreetNightFlow(new StreetNightCalculator());
            GameState state = CheatCounterState();
            flow.BeginStreetNight(state, new BalanceConfigData());
            var rng = new StubGameRandom();
            rng.EnqueueFloats(0.999f, 0.999f, 0.999f);

            for (int i = 0; i < 3; i++)
            {
                StreetCheatResolution res = flow.ResolveCheatAndApply(
                    state, GameKind.HiLo, CounterInput(0.9f), rng, true);
                Assert.IsFalse(res.Caught);
            }

            Assert.AreEqual(3, state.Career.SuccessfulStreetCheats);
            Assert.AreEqual(2, state.Player.CheatSkill);
            Assert.IsTrue(flow.LastCheatIncreasedSkill);
        }

        // ------------------------------------------------------------ H-07 dizi gösterimi

        [Test]
        public void SequenceDisplay_BuildMarksCorrectWrongPending()
        {
            List<StreetSequenceKey> keys = StreetSequenceDisplay.Build("AB3K", "Ax");
            Assert.AreEqual(4, keys.Count);
            Assert.AreEqual('A', keys[0].Key);
            Assert.AreEqual(StreetSequenceKeyState.Correct, keys[0].State);
            Assert.AreEqual(StreetSequenceKeyState.Wrong, keys[1].State);
            Assert.AreEqual(StreetSequenceKeyState.Pending, keys[2].State);
            Assert.AreEqual(StreetSequenceKeyState.Pending, keys[3].State);

            Assert.AreEqual("A B 3 K", StreetSequenceDisplay.FormatTarget("AB3K"));
            Assert.AreEqual("AB3K", StreetSequenceDisplay.Normalize("a-b 3_k"));
            Assert.AreEqual("", StreetSequenceDisplay.FormatTarget(""));
        }

        // ------------------------------------------------------------ H-08 fiş rayı

        [Test]
        public void BetChips_AddAndStepClampToMaxAndMin()
        {
            Assert.AreEqual(20, StreetBetChips.AddChip(10, 10, 10, 50));
            Assert.AreEqual(50, StreetBetChips.AddChip(40, 25, 10, 50), "tavanda kırpılır");
            Assert.AreEqual(50, StreetBetChips.AddChip(50, 50, 10, 50));
            Assert.AreEqual(10, StreetBetChips.StepDown(10, 10, 50), "tabanda kırpılır");
            Assert.AreEqual(25, StreetBetChips.StepUp(20, 10, 50));
            Assert.AreEqual(10, StreetBetChips.Clamp(0, 10, 50));
            Assert.AreEqual(50, StreetBetChips.Clamp(999, 10, 50));
            Assert.AreEqual(0.5f, StreetBetChips.FractionOfCash(25, 50), 0.0001f);
            Assert.AreEqual(0f, StreetBetChips.FractionOfCash(25, 0), 0.0001f);
            Assert.Contains(25, StreetBetChips.ChipValues);
        }

        // ------------------------------------------------------------ H-04 çubuk bölgeleri

        [Test]
        public void TimingBarZones_TimingBarUsesPeriodAndTarget()
        {
            ReflexChallengeConfig config = StreetGameRules.BuildReflexConfig(GameKind.HiLo, 1);
            StreetTimingBarZones zones = StreetTimingBarModel.ZonesFor(
                ReflexKind.TimingBar, config,
                StreetCheatTiming.HiLoBarPeriodSeconds, StreetCheatTiming.HiLoBarTargetPosition);
            Assert.AreEqual(StreetCheatTiming.HiLoBarTargetPosition, zones.Target01, 0.0001f);
            Assert.AreEqual(0.9f - config.GoodWindowSeconds / 2f, zones.GoodMin, 0.0001f);
            Assert.AreEqual(System.Math.Min(1f, 0.9f + config.GoodWindowSeconds / 2f), zones.GoodMax, 0.0001f);
            Assert.Less(zones.PerfectMin, zones.PerfectMax);
            Assert.GreaterOrEqual(zones.PerfectMin, zones.GoodMin);
            Assert.LessOrEqual(zones.PerfectMax, zones.GoodMax);
        }

        [Test]
        public void TimingBarZones_StopwatchSweepAndClamping()
        {
            ReflexChallengeConfig config = StreetGameRules.BuildReflexConfig(GameKind.StreetCraps, 1);
            float sweep = StreetTimingBarModel.SweepDuration(config);
            Assert.AreEqual(1.5f + config.GoodWindowSeconds * 3f, sweep, 0.0001f);

            float position = StreetTimingBarModel.SweepPosition(
                ReflexKind.TimingStopwatch, sweep * 0.5f, 0f, config, 2f);
            Assert.AreEqual(0.5f, position, 0.0001f);

            StreetTimingBarZones zones = StreetTimingBarModel.ZonesFor(
                ReflexKind.TimingStopwatch, config, 2f, 0.9f);
            Assert.AreEqual(1.5f / sweep, zones.Target01, 0.0001f);
            Assert.AreEqual(1f, StreetTimingBarModel.SweepPosition(
                ReflexKind.TimingStopwatch, sweep * 10f, 0f, config, 2f), 0.0001f,
                "süpürme çubuk dışına taşmaz");

            StreetTimingBarZones clamped = StreetTimingBarModel.ComputeZones(0.98f, 0.05f, 0.20f);
            Assert.AreEqual(1f, clamped.GoodMax, 0.0001f);
            Assert.AreEqual(1f, clamped.PerfectMax, 0.0001f);
        }

        // ------------------------------------------------------------ QA18 / D1

        private sealed class CountingRandom : IGameRandom
        {
            public int BoolCalls;
            public int IntCalls;
            public int FloatCalls;

            public int NextInt(int minInclusive, int maxExclusive)
            {
                IntCalls++;
                return maxExclusive > minInclusive ? maxExclusive - 1 : minInclusive;
            }

            public float NextFloat()
            {
                FloatCalls++;
                return 0.75f;
            }

            public bool NextBool(float probability)
            {
                BoolCalls++;
                return true;
            }

            public void Shuffle<T>(IList<T> items) { }
        }

        [Test]
        public void SmokeNoCatchRandom_ForcesCheatRollFalse_ThenDelegates()
        {
            var inner = new CountingRandom();
            var wrapped = new AutoPlaySmokeDriver.SmokeNoCatchRandom(inner, true);

            Assert.IsFalse(wrapped.NextBool(0.99f), "ilk (cheat) zar caught=False donmeli");
            Assert.IsTrue(wrapped.ForcedNotCaughtLastRoll);
            Assert.AreEqual(0, inner.BoolCalls, "cheat zari gercek RNG'yi tuketmemeli");

            Assert.IsTrue(wrapped.NextBool(0.99f), "sonraki zarlar gercek RNG'ye devredilmeli");
            Assert.IsFalse(wrapped.ForcedNotCaughtLastRoll);
            Assert.AreEqual(1, inner.BoolCalls);
            Assert.AreEqual(9, wrapped.NextInt(0, 10));
            Assert.AreEqual(1, inner.IntCalls);
            Assert.AreEqual(0.75f, wrapped.NextFloat(), 0.0001f);
            Assert.AreEqual(1, inner.FloatCalls);
        }

        [Test]
        public void SmokeStreetHandLoop_StopsOnCaughtGameClosedToday()
        {
            // Retest5 zinciri: caught -> HiLo geceye kapanir -> ayni masada el
            // denemek yetim oturum/rapor blokaji yaratir; terminal engeller donguyu bitirir.
            Assert.IsTrue(AutoPlaySmokeDriver.IsTerminalStreetHandBlock("game_closed_tonight"));
            Assert.IsTrue(AutoPlaySmokeDriver.IsTerminalStreetHandBlock("hand_limit_reached"));
            Assert.IsTrue(AutoPlaySmokeDriver.IsTerminalStreetHandBlock("night_hand_limit_reached"));
            Assert.IsTrue(AutoPlaySmokeDriver.IsTerminalStreetHandBlock("not_street_mode"));
            Assert.IsTrue(AutoPlaySmokeDriver.IsTerminalStreetHandBlock("night_not_begun"));
            Assert.IsFalse(AutoPlaySmokeDriver.IsTerminalStreetHandBlock("bet_below_minimum"));
            Assert.IsFalse(AutoPlaySmokeDriver.IsTerminalStreetHandBlock("bet_above_limit"));
            Assert.IsFalse(AutoPlaySmokeDriver.IsTerminalStreetHandBlock(""));
        }
    }
}
