using System;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    [TestFixture]
    public class CrashTests
    {
        [Test]
        public void SampleBustPoint_KnownUniforms()
        {
            // C = R / (1 - U), clamped to [1, 100] (BALANCE §10.5).
            Assert.That(CrashMath.SampleBustPoint(0.95f, 0f), Is.EqualTo(1.0f).Within(1e-6), "instant bust mass 1-R");
            Assert.That(CrashMath.SampleBustPoint(0.95f, 0.525f), Is.EqualTo(2.0f).Within(1e-5));
            Assert.That(CrashMath.SampleBustPoint(0.95f, 0.99f), Is.EqualTo(95.0f).Within(1e-4));
            Assert.That(CrashMath.SampleBustPoint(0.95f, 0.9999f), Is.EqualTo(CrashMath.BustCap).Within(1e-6), "cap 100");
            Assert.That(CrashMath.SampleBustPoint(0.95f, 1f), Is.EqualTo(CrashMath.BustCap).Within(1e-6));
            Assert.That(CrashMath.SampleBustPoint(0.92f, 0.54f), Is.EqualTo(2.0f).Within(1e-5));
        }

        [Test]
        public void BustDistribution_IsExactlyP_CGreaterOrEqualX_EqualsROverX()
        {
            // Analytic inversion check: C(u) >= x  iff  u >= 1 - R/x, so P(C >= x) = R/x.
            // A fine deterministic grid over u stands in for the integral (no sampling error).
            const float rtp = 0.95f;
            foreach (float x in new[] { 1.5f, 2f, 3f, 5f, 10f, 50f })
            {
                float threshold = 1f - rtp / x;
                Assert.That(CrashMath.SampleBustPoint(rtp, threshold), Is.GreaterThanOrEqualTo(x - 1e-4f), "x=" + x);
                Assert.That(CrashMath.SampleBustPoint(rtp, threshold - 0.001f), Is.LessThan(x), "x=" + x);

                const int grid = 200000;
                int hits = 0;
                for (int i = 0; i < grid; i++)
                {
                    float u = (i + 0.5f) / grid;
                    if (CrashMath.SampleBustPoint(rtp, u) >= x) hits++;
                }
                double measured = hits / (double)grid;
                Assert.That(measured, Is.EqualTo(rtp / (double)x).Within(0.001), "x=" + x);
            }
        }

        [Test]
        public void CashOutSuccessProbability_IsRtpOverMultiplier()
        {
            // BALANCE §10.5 table at R=0.95.
            Assert.That(CrashMath.CashOutSuccessProbability(0.95f, 1.5f), Is.EqualTo(0.95f / 1.5f).Within(1e-6));
            Assert.That(CrashMath.CashOutSuccessProbability(0.95f, 2f), Is.EqualTo(0.475f).Within(1e-6));
            Assert.That(CrashMath.CashOutSuccessProbability(0.95f, 3f), Is.EqualTo(0.317f).Within(0.001f));
            Assert.That(CrashMath.CashOutSuccessProbability(0.95f, 5f), Is.EqualTo(0.190f).Within(1e-6));
            Assert.That(CrashMath.CashOutSuccessProbability(0.95f, 10f), Is.EqualTo(0.095f).Within(1e-6));
            Assert.That(CrashMath.CashOutSuccessProbability(0.95f, 0.5f), Is.EqualTo(0f));
        }

        [Test]
        public void ExpectedReturn_IsRtpForEveryCashOutPoint()
        {
            // Analytic: E[payout] = P(success at m) * m = R for every m >= 1.
            foreach (float rtp in new[] { 0.92f, 0.95f, 0.97f })
            {
                foreach (float m in new[] { 1.1f, 1.5f, 2f, 3f, 7.5f, 25f })
                {
                    double expected = CrashMath.CashOutSuccessProbability(rtp, m) * m;
                    Assert.That(expected, Is.EqualTo((double)rtp).Within(1e-6), "rtp=" + rtp + " m=" + m);
                }
            }
        }

        [Test]
        public void Tick_GrowsMultiplier_AndBustsAtBustPoint()
        {
            var session = new CrashSession();
            // u = 0.525 at R=0.95 draws bust point exactly 2.00.
            session.StartRound(100, "", 0.95f, new ScriptedRandom(floats: new[] { 0.525f }));
            Assert.That(session.BustPoint, Is.EqualTo(2.0f).Within(1e-5));
            Assert.That(session.State, Is.EqualTo(MiniGameSessionState.RunningTick));
            Assert.That(session.CurrentMultiplier, Is.EqualTo(1f).Within(1e-6));

            session.Tick(1f);
            float expected = CrashMath.MultiplierAtTime(session.ElapsedSeconds);
            Assert.That(session.CurrentMultiplier, Is.EqualTo(expected).Within(1e-5));
            Assert.That(session.State, Is.EqualTo(MiniGameSessionState.RunningTick), "still below 2x");

            session.Tick(10f);
            Assert.That(session.State, Is.EqualTo(MiniGameSessionState.Resolved));
            Assert.That(session.Result.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(session.Result.GrossPayout, Is.EqualTo(0));
            Assert.That(session.Result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.CrashBust));
        }

        [Test]
        public void CashOut_PaysCurrentMultiplier()
        {
            var session = new CrashSession();
            session.StartRound(100, "", 0.95f, new ScriptedRandom(floats: new[] { 0.9f })); // bust at 9.5
            session.Tick(2f);

            float multiplier = session.CurrentMultiplier;
            Assert.That(multiplier, Is.GreaterThan(1f));
            Assert.That(multiplier, Is.LessThan(session.BustPoint));

            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
            int expectedGross = (int)Math.Round(100d * multiplier, MidpointRounding.AwayFromZero);
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.CashedOut));
            Assert.That(result.GrossPayout, Is.EqualTo(expectedGross));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.CrashCashOut));
        }

        [Test]
        public void CashOutAction_RequiresKeyboard()
        {
            var session = new CrashSession();
            session.StartRound(100, "", 0.95f, new TestRandom(5));
            Assert.That(session.AvailableActions.Count, Is.EqualTo(1));
            Assert.That(session.AvailableActions[0].ActionId, Is.EqualTo(MiniGameActionIds.CashOut));
            Assert.That(session.AvailableActions[0].RequiresKeyboard, Is.True, "D-08: reflex cash-out is keyboard-only");
            Assert.That(session.GetCashOutAmount(), Is.GreaterThan(0));
        }

        [Test]
        public void InstantBust_BustsOnFirstTick()
        {
            var session = new CrashSession();
            session.StartRound(100, "", 0.95f, new ScriptedRandom(floats: new[] { 0f }));
            Assert.That(session.BustPoint, Is.EqualTo(1.0f).Within(1e-6));
            session.Tick(0.01f);
            Assert.That(session.State, Is.EqualTo(MiniGameSessionState.Resolved));
            Assert.That(session.Result.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(session.GetCashOutAmount(), Is.EqualTo(0));
        }

        [Test]
        public void Tick_IsNoOpOutsideRunningState()
        {
            var session = new CrashSession();
            session.Tick(1f); // not started: must not throw
            Assert.That(session.State, Is.EqualTo(MiniGameSessionState.NotStarted));

            session.StartRound(100, "", 0.95f, new ScriptedRandom(floats: new[] { 0.525f }));
            session.Tick(10f); // busts
            float multiplierAtBust = session.CurrentMultiplier;
            session.Tick(1f); // resolved: no-op
            Assert.That(session.CurrentMultiplier, Is.EqualTo(multiplierAtBust));
        }

        [Test]
        public void Slider_IsClampedToBalanceRange()
        {
            var session = new CrashSession();
            var rng = new TestRandom(3);
            session.StartRound(100, "", 0.50f, rng);
            Assert.That(session.TargetRtp, Is.EqualTo(0.92f).Within(1e-6));
            session.StartRound(100, "", 1.50f, rng);
            Assert.That(session.TargetRtp, Is.EqualTo(0.97f).Within(1e-6));
            session.StartRound(100, "", 0f, rng);
            Assert.That(session.TargetRtp, Is.EqualTo(0.95f).Within(1e-6), "unset -> BALANCE default 0.95");
        }

        [Test]
        public void Defaults_MatchBalanceCrashSlider()
        {
            var definition = MiniGameDefaults.Crash();
            Assert.That(definition.Kind, Is.EqualTo(GameKind.Crash));
            Assert.That(definition.Id, Is.EqualTo("crash"));
            Assert.That(definition.MinTier, Is.EqualTo(2));
            Assert.That(definition.MinRtp, Is.EqualTo(0.92f).Within(1e-6));
            Assert.That(definition.MaxRtp, Is.EqualTo(0.97f).Within(1e-6));
            Assert.That(definition.DefaultRtp, Is.EqualTo(0.95f).Within(1e-6));
            Assert.That(MiniGameDefaults.ForKind(GameKind.Crash).Id, Is.EqualTo("crash"));
        }

        [Test]
        public void OddsModel_ExpectedRtpAndCashOutPolicy()
        {
            var odds = new CrashOddsModel();
            Assert.That(odds.Kind, Is.EqualTo(GameKind.Crash));
            Assert.That(odds.GetExpectedRtp("", 0.95f), Is.EqualTo(0.95f).Within(1e-6));
            Assert.That(odds.GetExpectedRtp("", 0.50f), Is.EqualTo(0.92f).Within(1e-6), "clamped to slider floor");
            Assert.That(odds.GetHouseEdge("", 0.95f), Is.EqualTo(0.05f).Within(1e-6));

            var policy = new MiniGamePlayerPolicy { TargetCashOutMultiplier = 2f };
            Assert.That(odds.GetCashOutProbabilityAtMultiplier(1.5f, policy), Is.EqualTo(0f));
            Assert.That(odds.GetCashOutProbabilityAtMultiplier(2f, policy), Is.EqualTo(1f));
            Assert.That(odds.GetCashOutProbabilityAtMultiplier(3f, policy), Is.EqualTo(1f));

            // Bot simulation: bust pays 0; cash-out pays at the first ticked multiplier >= 2x
            // (one 0.05s step overshoots by <1.1%), so gross is 200..210 and never in between.
            var rng = new TestRandom(777);
            for (int i = 0; i < 300; i++)
            {
                int gross = odds.SimulateCustomerRoundPayout(100, "", 0.95f, policy, rng);
                Assert.That(gross == 0 || (gross >= 200 && gross <= 210), Is.True, "gross " + gross);
            }
        }
    }
}
