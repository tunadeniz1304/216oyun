using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    /// <summary>
    /// Seeded Monte Carlo RTP checks for the wave-2 venue games (D-09, ARCHITECTURE §8), following the
    /// WP3 MonteCarloTests pattern: measured RTP must sit within max(0.5 percentage points, 4x standard
    /// error) of the theoretical value. Marked Explicit + Slow so the bulk EditMode run stays fast;
    /// run separately in Release by fixture name. Analytic exactness is pinned by the unit tests
    /// (CrapsTableTests / WheelTests / CrashTests / MinesTests / VideoPokerTests).
    /// </summary>
    [TestFixture]
    [Category("MonteCarlo")]
    [Category("Slow")]
    [Explicit]
    public class Wave2MonteCarloTests
    {
        private static double StandardError(double sum, double sumSq, int n)
        {
            double mean = sum / n;
            double variance = sumSq / n - mean * mean;
            if (variance < 0) variance = 0;
            return Math.Sqrt(variance / n);
        }

        private static void AssertRtp(double measured, double sum, double sumSq, int rounds, double expected, string label)
        {
            double tolerance = Math.Max(0.005, 4.0 * StandardError(sum, sumSq, rounds));
            Assert.That(measured, Is.EqualTo(expected).Within(tolerance),
                label + " measured RTP " + measured + " tolerance " + tolerance);
        }

        [Test]
        public void CrapsTable_HalfRefund_RtpIs11Over12()
        {
            const int rounds = 1000000;
            const int bet = 100;
            var session = new CrapsTableSession();
            var rng = new TestRandom(20261214);
            double sum = 0, sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.CrapsSevenHalfRefund, 0f, rng);
                double x = session.Act(new MiniGameAction
                {
                    ActionId = MiniGameActionIds.Roll,
                    StringValue = rng.NextBool(0.5f) ? CrapsMath.GuessUnder : CrapsMath.GuessOver
                }).GrossPayout / (double)bet;
                sum += x;
                sumSq += x * x;
            }
            AssertRtp(sum / rounds, sum, sumSq, rounds, 11d / 12d, "craps half-refund");
        }

        [Test]
        public void CrapsTable_HouseWins_RtpIs5Over6()
        {
            const int rounds = 1000000;
            const int bet = 100;
            var session = new CrapsTableSession();
            var rng = new TestRandom(20261215);
            double sum = 0, sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.CrapsSevenHouseWins, 0f, rng);
                double x = session.Act(new MiniGameAction
                {
                    ActionId = MiniGameActionIds.Roll,
                    StringValue = CrapsMath.GuessUnder
                }).GrossPayout / (double)bet;
                sum += x;
                sumSq += x * x;
            }
            AssertRtp(sum / rounds, sum, sumSq, rounds, 5d / 6d, "craps house-wins");
        }

        [Test]
        public void Wheel_Preset90_RtpIs90Percent()
        {
            const int rounds = 1000000;
            const int bet = 100;
            var session = new WheelSession();
            var rng = new TestRandom(13579);
            double sum = 0, sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.WheelRtp90, 0f, rng);
                double x = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin }).GrossPayout / (double)bet;
                sum += x;
                sumSq += x * x;
            }
            AssertRtp(sum / rounds, sum, sumSq, rounds, 0.90, "wheel 90");
        }

        [Test]
        public void Wheel_Preset85_RtpIs85Percent()
        {
            const int rounds = 1000000;
            const int bet = 100;
            var session = new WheelSession();
            var rng = new TestRandom(24680);
            double sum = 0, sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.WheelRtp85, 0f, rng);
                double x = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin }).GrossPayout / (double)bet;
                sum += x;
                sumSq += x * x;
            }
            AssertRtp(sum / rounds, sum, sumSq, rounds, 0.85, "wheel 85");
        }

        [Test]
        public void Crash_CashOutAt2x_RtpIs95Percent()
        {
            const int rounds = 1000000;
            const int bet = 100;
            var session = new CrashSession();
            var rng = new TestRandom(987654);
            double sum = 0, sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, "", 0.95f, rng);
                int guard = 0;
                while (session.State == MiniGameSessionState.RunningTick && guard++ < 100000)
                {
                    if (session.CurrentMultiplier >= 2.0f)
                    {
                        session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
                        break;
                    }
                    session.Tick(0.05f);
                }
                double x = session.Result.GrossPayout / (double)bet;
                sum += x;
                sumSq += x * x;
            }
            AssertRtp(sum / rounds, sum, sumSq, rounds, 0.95, "crash cash@2.0");
        }

        [Test]
        public void Crash_BustDistribution_MatchesRoverX()
        {
            const int rounds = 400000;
            const float rtp = 0.95f;
            var rng = new TestRandom(555777);
            double sum = 0, sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                float bust = CrashMath.SampleBustPoint(rtp, rng.NextFloat());
                double x = bust >= 10f ? 1.0 : 0.0; // P(C >= 10) = R/10
                sum += x;
                sumSq += x * x;
            }
            AssertRtp(sum / rounds, sum, sumSq, rounds, 0.95 / 10.0, "P(crash>=10)");
        }

        [Test]
        public void Mines_FiveMinesCashNear2x_RtpIs95Percent()
        {
            const int rounds = 1000000;
            const int bet = 100;
            var session = new MinesSession();
            var rng = new TestRandom(112233);
            double sum = 0, sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.Mines5, 0.95f, rng);
                var remaining = new List<int>(MinesMath.GridCells);
                for (int c = 0; c < MinesMath.GridCells; c++) remaining.Add(c);

                int guard = 0;
                while (session.Result == null && guard++ < MinesMath.GridCells + 1)
                {
                    if (session.RevealedCount > 0 && session.CurrentMultiplier >= 2.0f)
                    {
                        session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
                        break;
                    }
                    int pick = rng.NextInt(0, remaining.Count);
                    int cell = remaining[pick];
                    remaining.RemoveAt(pick);
                    session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = cell });
                }
                double x = session.Result.GrossPayout / (double)bet;
                sum += x;
                sumSq += x * x;
            }
            AssertRtp(sum / rounds, sum, sumSq, rounds, 0.95, "mines 5 cash@2.0");
        }

        [Test]
        public void Mines_TenMinesCashNear2x_RtpIs95Percent()
        {
            const int rounds = 400000;
            const int bet = 100;
            var session = new MinesSession();
            var rng = new TestRandom(445566);
            double sum = 0, sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.Mines10, 0.95f, rng);
                var remaining = new List<int>(MinesMath.GridCells);
                for (int c = 0; c < MinesMath.GridCells; c++) remaining.Add(c);

                int guard = 0;
                while (session.Result == null && guard++ < MinesMath.GridCells + 1)
                {
                    if (session.RevealedCount > 0 && session.CurrentMultiplier >= 2.0f)
                    {
                        session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
                        break;
                    }
                    int pick = rng.NextInt(0, remaining.Count);
                    int cell = remaining[pick];
                    remaining.RemoveAt(pick);
                    session.Act(new MiniGameAction { ActionId = MiniGameActionIds.RevealCell, IntValue = cell });
                }
                double x = session.Result.GrossPayout / (double)bet;
                sum += x;
                sumSq += x * x;
            }
            AssertRtp(sum / rounds, sum, sumSq, rounds, 0.95, "mines 10 cash@2.0");
        }

        [Test]
        public void VideoPoker_9Over6_NearOptimal_RtpMatchesReference()
        {
            double rtp = RunVideoPoker(MiniGameVariantIds.VideoPoker96, 200000, 777001, out double sum, out double sumSq, out int rounds);
            AssertRtp(rtp, sum, sumSq, rounds, VideoPokerMath.ExpectedRtp96, "vp 9/6");
        }

        [Test]
        public void VideoPoker_8Over5_NearOptimal_RtpMatchesReference()
        {
            double rtp = RunVideoPoker(MiniGameVariantIds.VideoPoker85, 200000, 777002, out double sum, out double sumSq, out int rounds);
            AssertRtp(rtp, sum, sumSq, rounds, VideoPokerMath.ExpectedRtp85, "vp 8/5");
        }

        [Test]
        public void VideoPoker_6Over5_NearOptimal_RtpMatchesReference()
        {
            double rtp = RunVideoPoker(MiniGameVariantIds.VideoPoker65, 200000, 777003, out double sum, out double sumSq, out int rounds);
            AssertRtp(rtp, sum, sumSq, rounds, VideoPokerMath.ExpectedRtp65, "vp 6/5");
        }

        private static double RunVideoPoker(string variantId, int rounds, int seed, out double sum, out double sumSq, out int countedRounds)
        {
            countedRounds = rounds;
            const int bet = 100;
            var session = new VideoPokerSession();
            var rng = new TestRandom(seed);
            sum = 0;
            sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, variantId, 0f, rng);
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Deal });
                var holds = VideoPokerStrategy.ChooseHolds(session.CurrentHand);
                for (int c = 0; c < 5; c++)
                {
                    if (holds[c])
                        session.Act(new MiniGameAction { ActionId = MiniGameActionIds.HoldActionId(c) });
                }
                double x = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Draw }).GrossPayout / (double)bet;
                sum += x;
                sumSq += x * x;
            }
            return sum / rounds;
        }
    }
}
