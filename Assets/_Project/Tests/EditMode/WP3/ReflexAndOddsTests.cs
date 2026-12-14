using System;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    [TestFixture]
    public class ReflexTests
    {
        private static ReflexChallengeConfig TimingConfig(ReflexKind kind)
        {
            return new ReflexChallengeConfig
            {
                Kind = kind,
                TargetSeconds = 2.0f,
                PerfectWindowSeconds = 0.05f,
                GoodWindowSeconds = 0.20f,
                SequenceLength = 4,
                Difficulty = 0.5f
            };
        }

        private static ReflexResult SubmitTiming(ReflexKind kind, float errorSeconds)
        {
            var session = new ReflexChallengeSession();
            session.Start(TimingConfig(kind));
            return session.Submit(new ReflexSubmission { TimingErrorSeconds = errorSeconds });
        }

        [Test]
        public void Timing_ErrorWithinPerfectWindow_IsPerfect()
        {
            var result = SubmitTiming(ReflexKind.TimingBar, 0.03f);
            Assert.That(result.Grade, Is.EqualTo(ReflexGrade.Perfect));
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Quality, Is.GreaterThanOrEqualTo(0.9f).And.LessThanOrEqualTo(1f));
        }

        [Test]
        public void Timing_ErrorWithinGoodWindow_IsGood_AndNegativeErrorUsesAbsoluteValue()
        {
            var result = SubmitTiming(ReflexKind.TimingStopwatch, -0.15f);
            Assert.That(result.Grade, Is.EqualTo(ReflexGrade.Good));
            Assert.That(result.Quality, Is.GreaterThan(0.6f).And.LessThan(0.9f));
        }

        [Test]
        public void Timing_LargerError_IsPoorThenMiss()
        {
            var poor = SubmitTiming(ReflexKind.TimingBar, 0.40f); // > good (0.20), <= 2.5x good (0.50)
            Assert.That(poor.Grade, Is.EqualTo(ReflexGrade.Poor));
            Assert.That(poor.IsSuccess, Is.False);
            Assert.That(poor.Quality, Is.InRange(0.25f, 0.6f));

            var miss = SubmitTiming(ReflexKind.TimingBar, 2.0f);
            Assert.That(miss.Grade, Is.EqualTo(ReflexGrade.Miss));
            Assert.That(miss.Quality, Is.EqualTo(0f));
        }

        [Test]
        public void Timing_QualityDecreasesMonotonicallyWithError()
        {
            float previous = float.MaxValue;
            foreach (float error in new[] { 0f, 0.05f, 0.1f, 0.2f, 0.5f, 1.0f, 2.0f })
            {
                float quality = SubmitTiming(ReflexKind.TimingBar, error).Quality;
                Assert.That(quality, Is.LessThanOrEqualTo(previous), "error " + error);
                previous = quality;
            }
        }

        [Test]
        public void SubmitKeyPress_MapsElapsedTimeToTimingError()
        {
            var session = new ReflexChallengeSession();
            session.Start(TimingConfig(ReflexKind.TimingStopwatch)); // target 2.0s
            var result = session.SubmitKeyPress(2.03f);
            Assert.That(result.Grade, Is.EqualTo(ReflexGrade.Perfect));
        }

        [Test]
        public void Sequence_ExactEntry_IsPerfect_WrongEntryFails()
        {
            var session = new ReflexChallengeSession();
            session.Start(TimingConfig(ReflexKind.SequenceKeys));
            Assert.That(session.TargetSequence.Length, Is.EqualTo(4));

            var exact = session.Submit(new ReflexSubmission { EnteredSequence = session.TargetSequence.ToLowerInvariant() });
            Assert.That(exact.Grade, Is.EqualTo(ReflexGrade.Perfect));
            Assert.That(exact.Quality, Is.EqualTo(1f));

            var wrongSession = new ReflexChallengeSession();
            wrongSession.Start(TimingConfig(ReflexKind.SequenceKeys));
            var wrong = wrongSession.Submit(new ReflexSubmission { EnteredSequence = "!!!!!!!!" });
            Assert.That(wrong.Grade, Is.EqualTo(ReflexGrade.Miss));
            Assert.That(wrong.IsSuccess, Is.False);
        }

        [Test]
        public void Sequence_PartialCredit_ForMostlyCorrectEntry()
        {
            var session = new ReflexChallengeSession();
            session.Start(TimingConfig(ReflexKind.SequenceKeys), "ABCD");
            var result = session.Submit(new ReflexSubmission { EnteredSequence = "ABCE" }); // 3/4 correct
            Assert.That(result.Grade, Is.EqualTo(ReflexGrade.Good));
            Assert.That(result.Quality, Is.EqualTo(0.75f).Within(1e-6));
        }

        [Test]
        public void ReflexWindow_UsesReactionSeconds()
        {
            var config = TimingConfig(ReflexKind.ReflexWindow);
            config.PerfectWindowSeconds = 0.25f;
            config.GoodWindowSeconds = 0.45f;
            var session = new ReflexChallengeSession();
            session.Start(config);
            var result = session.Submit(new ReflexSubmission { ReactionSeconds = 0.30f });
            Assert.That(result.Grade, Is.EqualTo(ReflexGrade.Good));
            Assert.That(result.IsSuccess, Is.True);
        }

        [Test]
        public void Submit_BeforeStart_AndDoubleSubmit_Throw()
        {
            var session = new ReflexChallengeSession();
            Assert.Throws<InvalidOperationException>(() =>
                session.Submit(new ReflexSubmission { TimingErrorSeconds = 0f }));
            session.Start(TimingConfig(ReflexKind.TimingBar));
            Assert.That(session.Result, Is.Null);
            session.Submit(new ReflexSubmission { TimingErrorSeconds = 0f });
            Assert.That(session.Result, Is.Not.Null);
            Assert.Throws<InvalidOperationException>(() =>
                session.Submit(new ReflexSubmission { TimingErrorSeconds = 0f }));
        }

        [Test]
        public void NanSubmission_IsAMissNotAnException()
        {
            var result = SubmitTiming(ReflexKind.TimingBar, float.NaN);
            Assert.That(result.Grade, Is.EqualTo(ReflexGrade.Miss));
            Assert.That(result.Quality, Is.EqualTo(0f));
        }
    }

    [TestFixture]
    public class FactoryAndOddsTests
    {
        private readonly MiniGameFactory _factory = new MiniGameFactory();

        [Test]
        public void Factory_CreatesSupportedSessionsAndOddsModels()
        {
            foreach (GameKind kind in new[] { GameKind.HiLo, GameKind.Roulette, GameKind.Slot, GameKind.Blackjack, GameKind.StreetCraps, GameKind.Wheel, GameKind.Crash, GameKind.Mines, GameKind.VideoPoker })
            {
                var definition = MiniGameDefaults.ForKind(kind);
                var session = _factory.CreateSession(kind, definition);
                Assert.That(session, Is.Not.Null, kind.ToString());
                Assert.That(session.Kind, Is.EqualTo(kind));
                var odds = _factory.GetOddsModel(kind, definition);
                Assert.That(odds, Is.Not.Null, kind.ToString());
                Assert.That(odds.Kind, Is.EqualTo(kind));
            }
        }

        [Test]
        public void Factory_ReturnsNull_ForUnsupportedKinds()
        {
            // Wave-2 venue games (craps table, wheel, crash, mines, video poker) joined the factory in
            // WP3b; only street-only games and None stay unsupported here (WP9 street factory owns them).
            foreach (GameKind kind in new[] { GameKind.None, GameKind.ShellGame, GameKind.HighCard })
            {
                Assert.That(_factory.CreateSession(kind, null), Is.Null, kind.ToString());
                Assert.That(_factory.GetOddsModel(kind, null), Is.Null, kind.ToString());
            }
        }

        [Test]
        public void Odds_HouseEdges_MatchKnownVariantValues()
        {
            var hilo = new HiLoOddsModel();
            Assert.That(hilo.GetHouseEdge(MiniGameVariantIds.HiLoTieHouse, 0f), Is.EqualTo(0.05f).Within(1e-6));
            Assert.That(hilo.GetExpectedRtp(MiniGameVariantIds.HiLoTieHouse, 0f), Is.EqualTo(0.95f).Within(1e-6));
            Assert.That(hilo.GetHouseEdge(MiniGameVariantIds.HiLoTiePush, 0f), Is.EqualTo(0f).Within(1e-6));
            Assert.That(hilo.GetExpectedRtp(MiniGameVariantIds.HiLoTiePush, 0f), Is.EqualTo(1f).Within(1e-6));

            var roulette = new RouletteOddsModel();
            Assert.That(roulette.GetExpectedRtp(MiniGameVariantIds.RouletteEuropean, 0f), Is.EqualTo(36f / 37f).Within(1e-6));
            Assert.That(roulette.GetExpectedRtp(MiniGameVariantIds.RouletteAmerican, 0f), Is.EqualTo(36f / 38f).Within(1e-6));

            var blackjack = new BlackjackOddsModel();
            Assert.That(blackjack.GetExpectedRtp(MiniGameVariantIds.Blackjack32, 0f),
                Is.EqualTo(BlackjackMath.ExpectedRtp32StandSoft17).Within(1e-6));
            Assert.That(blackjack.GetExpectedRtp(MiniGameVariantIds.Blackjack65, 0f),
                Is.EqualTo(BlackjackMath.ExpectedRtp65StandSoft17).Within(1e-6));
            Assert.That(blackjack.GetExpectedRtp("blackjack_3_2_h17", 0f),
                Is.LessThan(blackjack.GetExpectedRtp(MiniGameVariantIds.Blackjack32, 0f)));
        }

        [Test]
        public void Odds_SlotRtp_FollowsClampedSlider()
        {
            var slot = new SlotOddsModel();
            Assert.That(slot.GetExpectedRtp("", 0.50f), Is.EqualTo(0.85f).Within(1e-6));
            Assert.That(slot.GetExpectedRtp("", 0.90f), Is.EqualTo(0.90f).Within(1e-6));
            Assert.That(slot.GetExpectedRtp("", 1.50f), Is.EqualTo(0.97f).Within(1e-6));
            Assert.That(slot.GetHouseEdge("", 0.90f), Is.EqualTo(0.10f).Within(1e-6));
        }

        [Test]
        public void CashOutProbability_OnlyHiLoResponds()
        {
            var policy = new MiniGamePlayerPolicy { TargetCashOutMultiplier = 2f, Aggressiveness = 0.5f, DecisionSkill = 1f };
            var hilo = new HiLoOddsModel();
            Assert.That(hilo.GetCashOutProbabilityAtMultiplier(1f, policy), Is.EqualTo(0f));
            Assert.That(hilo.GetCashOutProbabilityAtMultiplier(1.5f, policy), Is.EqualTo(0.5f).Within(1e-6));
            Assert.That(hilo.GetCashOutProbabilityAtMultiplier(2f, policy), Is.EqualTo(1f));

            Assert.That(new RouletteOddsModel().GetCashOutProbabilityAtMultiplier(5f, policy), Is.EqualTo(0f));
            Assert.That(new SlotOddsModel().GetCashOutProbabilityAtMultiplier(5f, policy), Is.EqualTo(0f));
            Assert.That(new BlackjackOddsModel().GetCashOutProbabilityAtMultiplier(5f, policy), Is.EqualTo(0f));
        }

        [Test]
        public void SimulateCustomerRound_Smoke_AllGames()
        {
            var rng = new TestRandom(777);
            var policy = new MiniGamePlayerPolicy { TargetCashOutMultiplier = 2f, Aggressiveness = 0.5f, DecisionSkill = 0.8f };

            var hiloOdds = new HiLoOddsModel();
            for (int i = 0; i < 200; i++)
            {
                int gross = hiloOdds.SimulateCustomerRoundPayout(100, MiniGameVariantIds.HiLoTieHouse, 0f, policy, rng);
                Assert.That(gross, Is.InRange(0, 100000));
            }

            var rouletteOdds = new RouletteOddsModel();
            for (int i = 0; i < 200; i++)
            {
                // Aggressiveness 0.5 -> dozen bets: gross is either 0 or 300 on a 100 stake.
                int gross = rouletteOdds.SimulateCustomerRoundPayout(100, MiniGameVariantIds.RouletteEuropean, 0f, policy, rng);
                Assert.That(gross == 0 || gross == 300, Is.True, "gross " + gross);
            }

            var slotOdds = new SlotOddsModel();
            for (int i = 0; i < 200; i++)
            {
                int gross = slotOdds.SimulateCustomerRoundPayout(100, "", 0.90f, policy, rng);
                Assert.That(gross, Is.GreaterThanOrEqualTo(0));
            }

            var blackjackOdds = new BlackjackOddsModel();
            long totalGross = 0;
            const int rounds = 5000;
            for (int i = 0; i < rounds; i++)
                totalGross += blackjackOdds.SimulateCustomerRoundPayout(100, MiniGameVariantIds.Blackjack32, 0f,
                    new MiniGamePlayerPolicy { DecisionSkill = 1f }, rng);
            double perInitial = totalGross / (100.0 * rounds);
            Assert.That(perInitial, Is.InRange(0.95, 1.20)); // skill-1 bot gross per initial bet (doubles included)
        }

        [Test]
        public void HiLoOdds_CashAfterFirstCorrect_NeverExceedsFirstFactorBound()
        {
            var rng = new TestRandom(31);
            var odds = new HiLoOddsModel();
            var policy = new MiniGamePlayerPolicy { TargetCashOutMultiplier = 1.01f, Aggressiveness = 1f, DecisionSkill = 1f };
            for (int i = 0; i < 500; i++)
            {
                int gross = odds.SimulateCustomerRoundPayout(100, MiniGameVariantIds.HiLoTieHouse, 0f, policy, rng);
                // First-guess factor max is on the low side of a shown 3: 6.05625 -> 606 gross (0 when wrong/tie).
                Assert.That(gross, Is.InRange(0, 607));
            }
        }
    }
}
