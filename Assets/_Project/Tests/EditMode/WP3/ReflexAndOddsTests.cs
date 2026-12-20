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
            // WP3b; None and the D-29 removed street kinds (enum values kept for save/asset compat) stay unsupported.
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
