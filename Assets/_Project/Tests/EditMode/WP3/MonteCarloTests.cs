using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    /// <summary>
    /// Seeded Monte Carlo RTP checks (D-09, ARCHITECTURE §8). Low-variance games assert measured RTP
    /// within ±0.5 percentage points of the theoretical value. High-variance games (slot, roulette
    /// dozens, where a single spin has SD of 1.4x-6x the stake) assert within max(0.5pp, 4x standard
    /// error) per §8, and their exactness is additionally pinned by the analytic RTP tests in
    /// SlotTests/RouletteTests (enumeration of every outcome), which hold to 1e-6.
    /// Run separately in CI: [Category("MonteCarlo")]. Marked Explicit + Slow so the bulk
    /// EditMode run stays fast; select the fixture by name/category to run it (ARCHITECTURE §8).
    /// </summary>
    [TestFixture]
    [Category("MonteCarlo")]
    [Category("Slow")]
    [Explicit]
    public class MonteCarloTests
    {
        private static double StandardError(double sum, double sumSq, int n)
        {
            double mean = sum / n;
            double variance = sumSq / n - mean * mean;
            if (variance < 0) variance = 0;
            return System.Math.Sqrt(variance / n);
        }

        [Test]
        public void HiLo_TieHouse_CashAfterFirstCorrect_RtpIs95Percent()
        {
            const int rounds = 2000000;
            const int bet = 1000;
            var session = new HiLoSession();
            var rng = new TestRandom(20261214);
            long totalGross = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.HiLoTieHouse, 0f, rng);
                var probs = session.CurrentProbabilities;
                session.Act(new MiniGameAction { ActionId = probs.PHigh >= probs.PLow ? MiniGameActionIds.GuessHigh : MiniGameActionIds.GuessLow });
                if (session.State == MiniGameSessionState.AwaitingAction)
                    session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
                totalGross += session.Result.GrossPayout;
            }
            double rtp = totalGross / ((double)bet * rounds);
            Assert.That(rtp, Is.EqualTo(0.95).Within(0.005), "measured RTP " + rtp);
        }

        [Test]
        public void HiLo_TiePush_CashAfterFirstCorrect_RtpIs100Percent()
        {
            const int rounds = 1000000;
            const int bet = 1000;
            var session = new HiLoSession();
            var rng = new TestRandom(20261215);
            long totalGross = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.HiLoTiePush, 0f, rng);
                var probs = session.CurrentProbabilities;
                session.Act(new MiniGameAction { ActionId = probs.PHigh >= probs.PLow ? MiniGameActionIds.GuessHigh : MiniGameActionIds.GuessLow });
                if (session.State == MiniGameSessionState.AwaitingAction)
                    session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
                totalGross += session.Result.GrossPayout;
            }
            double rtp = totalGross / ((double)bet * rounds);
            Assert.That(rtp, Is.EqualTo(1.0).Within(0.005), "measured RTP " + rtp);
        }

        [Test]
        public void Roulette_European_EvenMoney_RtpWithinHalfPercent()
        {
            const int rounds = 2000000;
            const int bet = 100;
            var session = new RouletteSession();
            var rng = new TestRandom(424242);
            long totalGross = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.RouletteEuropean, 0f, rng);
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.PlaceBet, StringValue = "red" });
                totalGross += session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin }).GrossPayout;
            }
            double rtp = totalGross / ((double)bet * rounds);
            Assert.That(rtp, Is.EqualTo(36d / 37d).Within(0.005), "measured RTP " + rtp);
        }

        [Test]
        public void Roulette_American_EvenMoney_RtpWithinHalfPercent()
        {
            const int rounds = 2000000;
            const int bet = 100;
            var session = new RouletteSession();
            var rng = new TestRandom(424243);
            long totalGross = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.RouletteAmerican, 0f, rng);
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.PlaceBet, StringValue = "black" });
                totalGross += session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin }).GrossPayout;
            }
            double rtp = totalGross / ((double)bet * rounds);
            Assert.That(rtp, Is.EqualTo(36d / 38d).Within(0.005), "measured RTP " + rtp);
        }

        [Test]
        public void Roulette_Dozen_MonteCarlo_WithinSamplingTolerance()
        {
            const int rounds = 1000000;
            const int bet = 100;
            var session = new RouletteSession();
            var rng = new TestRandom(5150);
            double sum = 0, sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, MiniGameVariantIds.RouletteEuropean, 0f, rng);
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.PlaceBet, StringValue = "dozen1" });
                double x = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin }).GrossPayout / (double)bet;
                sum += x;
                sumSq += x * x;
            }
            double rtp = sum / rounds;
            double tolerance = System.Math.Max(0.005, 4.0 * StandardError(sum, sumSq, rounds));
            Assert.That(rtp, Is.EqualTo(36d / 37d).Within(tolerance),
                "measured RTP " + rtp + " tolerance " + tolerance);
        }

        [Test]
        public void Slot_Rtp90_MonteCarlo_WithinSamplingTolerance()
        {
            const int rounds = 2000000;
            const int bet = 1000;
            var session = new SlotSession();
            var rng = new TestRandom(13579);
            double sum = 0, sumSq = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(bet, "", 0.90f, rng);
                double x = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin }).GrossPayout / (double)bet;
                sum += x;
                sumSq += x * x;
            }
            double rtp = sum / rounds;
            double se = StandardError(sum, sumSq, rounds);
            double tolerance = System.Math.Max(0.005, 4.0 * se);
            Assert.That(rtp, Is.EqualTo(0.90).Within(tolerance),
                "measured RTP " + rtp + " tolerance " + tolerance + " SE " + se);
        }

        [Test]
        public void Blackjack_3To2_BasicStrategy_RtpMatchesCalibration()
        {
            double rtp = RunBlackjack(MiniGameVariantIds.Blackjack32, 1000000, 987654);
            Assert.That(rtp, Is.EqualTo((double)BlackjackMath.ExpectedRtp32StandSoft17).Within(0.005),
                "measured RTP per wagered " + rtp);
        }

        [Test]
        public void Blackjack_6To5_BasicStrategy_RtpMatchesCalibration()
        {
            double rtp = RunBlackjack(MiniGameVariantIds.Blackjack65, 1000000, 987655);
            Assert.That(rtp, Is.EqualTo((double)BlackjackMath.ExpectedRtp65StandSoft17).Within(0.005),
                "measured RTP per wagered " + rtp);
        }

        private static double RunBlackjack(string variantId, int rounds, int seed)
        {
            var session = new BlackjackSession();
            var rng = new TestRandom(seed);
            long grossTotal = 0, wageredTotal = 0;
            for (int i = 0; i < rounds; i++)
            {
                session.StartRound(100, variantId, 0f, rng);
                int guard = 0;
                while (session.Result == null && guard++ < 64)
                {
                    string action = BlackjackStrategy.ChooseAction(
                        session.PlayerHand, session.DealerUpCard, session.PlayerHand.Count == 2);
                    session.Act(new MiniGameAction { ActionId = action });
                }
                grossTotal += session.Result.GrossPayout;
                wageredTotal += session.Result.Bet;
            }
            return grossTotal / (double)wageredTotal;
        }
    }
}
