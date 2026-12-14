using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    [TestFixture]
    public class MinesTests
    {
        private static double IndependentFairMultiplier(int mines, int revealed)
        {
            // BALANCE §10.6: C(25,k) / C(25-M,k), computed as an explicit falling product.
            double value = 1.0;
            for (int i = 0; i < revealed; i++)
                value *= (25.0 - i) / (25.0 - mines - i);
            return value;
        }

        [Test]
        public void FairMultiplier_MatchesCombinatorialFormula()
        {
            foreach (int mines in new[] { 3, 5, 10 })
            {
                for (int k = 0; k <= 25 - mines; k++)
                {
                    double expected = IndependentFairMultiplier(mines, k);
                    Assert.That(MinesMath.FairMultiplier(mines, k),
                        Is.EqualTo((float)expected).Within(1e-4f), "M=" + mines + " k=" + k);
                }
            }
            Assert.That(MinesMath.FairMultiplier(5, 0), Is.EqualTo(1f));
        }

        [Test]
        public void AppliedMultipliers_MatchBalanceTableAtRtp95()
        {
            // BALANCE §10.6 applied table (RTP x0.95), rounded values from the document.
            var cases = new[]
            {
                new { Mines = 3, K = 1, Applied = 1.08 },
                new { Mines = 3, K = 3, Applied = 1.42 },
                new { Mines = 3, K = 5, Applied = 1.92 },
                new { Mines = 3, K = 8, Applied = 3.21 },
                new { Mines = 3, K = 10, Applied = 4.80 },
                new { Mines = 5, K = 1, Applied = 1.19 },
                new { Mines = 5, K = 3, Applied = 1.92 },
                new { Mines = 5, K = 5, Applied = 3.26 },
                new { Mines = 5, K = 8, Applied = 8.16 },
                new { Mines = 5, K = 10, Applied = 16.81 },
                new { Mines = 10, K = 1, Applied = 1.58 },
                new { Mines = 10, K = 3, Applied = 4.80 },
                new { Mines = 10, K = 5, Applied = 16.81 },
                new { Mines = 10, K = 8, Applied = 159.67 },
                new { Mines = 10, K = 10, Applied = 1034.07 }
            };
            foreach (var c in cases)
            {
                double applied = MinesMath.AppliedMultiplier(c.Mines, c.K, 0.95f);
                Assert.That(applied, Is.EqualTo(c.Applied).Within(0.02),
                    "M=" + c.Mines + " k=" + c.K + " applied=" + applied);
            }
        }

        [Test]
        public void SurvivalProbability_AndRtpIdentity()
        {
            // Applied(M,k) * P(survive k) == RTP for every cash-out point (BALANCE §10.6).
            Assert.That(MinesMath.SurvivalProbability(5, 1), Is.EqualTo(0.8f).Within(1e-6));
            foreach (float rtp in new[] { 0.92f, 0.95f, 0.97f })
            {
                foreach (int mines in new[] { 3, 5, 10 })
                {
                    for (int k = 1; k <= 25 - mines; k++)
                    {
                        double product = MinesMath.AppliedMultiplier(mines, k, rtp)
                            * MinesMath.SurvivalProbability(mines, k);
                        Assert.That(product, Is.EqualTo((double)rtp).Within(1e-5),
                            "rtp=" + rtp + " M=" + mines + " k=" + k);
                    }
                }
            }
        }

        [Test]
        public void MineCountForVariant_ParsesOptions()
        {
            Assert.That(MinesMath.MineCountForVariant(MiniGameVariantIds.Mines3), Is.EqualTo(3));
            Assert.That(MinesMath.MineCountForVariant(MiniGameVariantIds.Mines5), Is.EqualTo(5));
            Assert.That(MinesMath.MineCountForVariant(MiniGameVariantIds.Mines10), Is.EqualTo(10));
            Assert.That(MinesMath.MineCountForVariant(""), Is.EqualTo(5), "default standard");
            Assert.That(MinesMath.MineCountForVariant("mines_low"), Is.EqualTo(3));
            Assert.That(MinesMath.MineCountForVariant("mines_high"), Is.EqualTo(10));
            Assert.That(MinesMath.MineCountForVariant("7"), Is.EqualTo(7));
        }

        private static List<int> SafeCells(MinesSession session)
        {
            var safe = new List<int>();
            for (int cell = 0; cell < MinesMath.GridCells; cell++)
                if (!session.IsMineCell(cell)) safe.Add(cell);
            return safe;
        }

        [Test]
        public void RevealSafeCell_GrowsMultiplier_ThenCashOutPays()
        {
            var session = new MinesSession();
            session.StartRound(100, MiniGameVariantIds.Mines5, 0.95f, new TestRandom(1234));
            Assert.That(session.MineCount, Is.EqualTo(5));
            Assert.That(session.MineCells.Count, Is.EqualTo(5));
            Assert.That(session.RevealedCount, Is.EqualTo(0));
            Assert.That(session.CurrentMultiplier, Is.EqualTo(0.95f).Within(1e-6), "k=0 baseline is fair(0)*RTP");

            var safe = SafeCells(session);
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = safe[0] });
            Assert.That(session.RevealedCount, Is.EqualTo(1));
            Assert.That(session.IsRevealed(safe[0]), Is.True);
            float expectedAfter1 = MinesMath.AppliedMultiplier(5, 1, 0.95f);
            Assert.That(session.CurrentMultiplier, Is.EqualTo(expectedAfter1).Within(1e-6));
            Assert.That(session.GetCashOutAmount(),
                Is.EqualTo((int)Math.Round(100d * expectedAfter1, MidpointRounding.AwayFromZero)));

            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = safe[1] });
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
            float expectedAfter2 = MinesMath.AppliedMultiplier(5, 2, 0.95f);
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.CashedOut));
            Assert.That(result.GrossPayout,
                Is.EqualTo((int)Math.Round(100d * expectedAfter2, MidpointRounding.AwayFromZero)));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.MinesCashOut));
        }

        [Test]
        public void RevealMine_LosesStake()
        {
            var session = new MinesSession();
            session.StartRound(100, MiniGameVariantIds.Mines5, 0.95f, new TestRandom(4321));
            int mine = session.MineCells[0];
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = mine });
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(result.GrossPayout, Is.EqualTo(0));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.MinesHit));
        }

        [Test]
        public void RevealAllSafeCells_AutoCashesOut()
        {
            var session = new MinesSession();
            session.StartRound(100, MiniGameVariantIds.Mines10, 0.95f, new TestRandom(99));
            Assert.That(session.MineCount, Is.EqualTo(10));
            Assert.That(session.SafeCellCount, Is.EqualTo(15));

            MiniGameRoundResult result = null;
            foreach (int cell in SafeCells(session))
                result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = cell });

            Assert.That(session.State, Is.EqualTo(MiniGameSessionState.Resolved));
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.CashedOut));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.MinesCleared));
            float expected = MinesMath.AppliedMultiplier(10, 15, 0.95f);
            Assert.That(result.GrossPayout,
                Is.EqualTo((int)Math.Round(100d * expected, MidpointRounding.AwayFromZero)));
        }

        [Test]
        public void InvalidReveals_Throw()
        {
            var session = new MinesSession();
            session.StartRound(100, MiniGameVariantIds.Mines5, 0.95f, new TestRandom(555));
            Assert.That(() => session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = 25 }),
                Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(() => session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = -1 }),
                Throws.TypeOf<ArgumentOutOfRangeException>());

            int safe = SafeCells(session)[0];
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = safe });
            Assert.That(() => session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = safe }),
                Throws.TypeOf<InvalidOperationException>(), "already revealed");

            // Cash-out before any reveal is not an enabled action.
            var fresh = new MinesSession();
            fresh.StartRound(100, MiniGameVariantIds.Mines5, 0.95f, new TestRandom(556));
            Assert.That(fresh.GetCashOutAmount(), Is.EqualTo(0));
            Assert.That(() => fresh.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut }),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void Slider_IsClampedToBalanceRange()
        {
            var session = new MinesSession();
            var rng = new TestRandom(3);
            session.StartRound(100, MiniGameVariantIds.Mines5, 0.50f, rng);
            Assert.That(session.TargetRtp, Is.EqualTo(0.92f).Within(1e-6));
            session.StartRound(100, MiniGameVariantIds.Mines5, 1.50f, rng);
            Assert.That(session.TargetRtp, Is.EqualTo(0.97f).Within(1e-6));
            session.StartRound(100, MiniGameVariantIds.Mines5, 0f, rng);
            Assert.That(session.TargetRtp, Is.EqualTo(0.95f).Within(1e-6), "unset -> BALANCE default 0.95");
        }

        [Test]
        public void Defaults_MatchBalanceMinesOptions()
        {
            var definition = MiniGameDefaults.Mines();
            Assert.That(definition.Kind, Is.EqualTo(GameKind.Mines));
            Assert.That(definition.Id, Is.EqualTo("mines"));
            Assert.That(definition.MinTier, Is.EqualTo(2));
            Assert.That(definition.DefaultRtp, Is.EqualTo(0.95f).Within(1e-6));
            Assert.That(definition.RuleVariants.Count, Is.EqualTo(3));
            Assert.That(MiniGameDefaults.ForKind(GameKind.Mines).Id, Is.EqualTo("mines"));
        }

        [Test]
        public void OddsModel_ExpectedRtpAndBotCashOut()
        {
            var odds = new MinesOddsModel();
            Assert.That(odds.Kind, Is.EqualTo(GameKind.Mines));
            Assert.That(odds.DefaultRuleVariantId, Is.EqualTo(MiniGameVariantIds.Mines5));
            Assert.That(odds.GetExpectedRtp(MiniGameVariantIds.Mines10, 0.95f), Is.EqualTo(0.95f).Within(1e-6),
                "mine count does not change RTP");
            Assert.That(odds.GetExpectedRtp(MiniGameVariantIds.Mines3, 0.50f), Is.EqualTo(0.92f).Within(1e-6));
            Assert.That(odds.GetHouseEdge(MiniGameVariantIds.Mines5, 0.95f), Is.EqualTo(0.05f).Within(1e-6));

            var policy = new MiniGamePlayerPolicy { TargetCashOutMultiplier = 2f };
            Assert.That(odds.GetCashOutProbabilityAtMultiplier(1.5f, policy), Is.EqualTo(0f));
            Assert.That(odds.GetCashOutProbabilityAtMultiplier(2f, policy), Is.EqualTo(1f));

            var rng = new TestRandom(31337);
            for (int i = 0; i < 300; i++)
            {
                int gross = odds.SimulateCustomerRoundPayout(100, MiniGameVariantIds.Mines5, 0.95f, policy, rng);
                Assert.That(gross >= 0, Is.True);
            }
        }
    }
}
