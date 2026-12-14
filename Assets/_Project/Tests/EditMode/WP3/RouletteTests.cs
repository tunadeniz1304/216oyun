using System;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    [TestFixture]
    public class RouletteTests
    {
        private static RouletteSession StartWithPocket(int pocket, string variant = MiniGameVariantIds.RouletteEuropean)
        {
            var session = new RouletteSession();
            var rng = new ScriptedRandom(ints: new[] { pocket });
            session.StartRound(100, variant, 0f, rng);
            return session;
        }

        private static MiniGameRoundResult PlayBet(RouletteSession session, string betType)
        {
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.PlaceBet, StringValue = betType });
            return session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
        }

        [Test]
        public void Red_WinsOnRedPocket_LosesOnBlackPocket()
        {
            // 7 is red, 8 is black on a European wheel.
            var win = PlayBet(StartWithPocket(7), "red");
            Assert.That(win.Outcome, Is.EqualTo(MiniGameOutcome.Won));
            Assert.That(win.GrossPayout, Is.EqualTo(200));
            Assert.That(win.NetProfit, Is.EqualTo(100));

            var lose = PlayBet(StartWithPocket(8), "red");
            Assert.That(lose.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(lose.GrossPayout, Is.EqualTo(0));
        }

        [Test]
        public void Zero_LosesEveryOutsideBet()
        {
            foreach (string bet in new[] { "red", "black", "even", "odd", "low", "high", "dozen1", "column2" })
            {
                var result = PlayBet(StartWithPocket(0), bet);
                Assert.That(result.GrossPayout, Is.EqualTo(0), "bet: " + bet);
                Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Lost), "bet: " + bet);
            }
        }

        [Test]
        public void Straight_Pays35To1()
        {
            var result = PlayBet(StartWithPocket(5), "straight:5");
            Assert.That(result.GrossPayout, Is.EqualTo(3600));
            var miss = PlayBet(StartWithPocket(5), "straight:6");
            Assert.That(miss.GrossPayout, Is.EqualTo(0));
        }

        [Test]
        public void Dozen_Pays2To1()
        {
            Assert.That(PlayBet(StartWithPocket(13), "dozen2").GrossPayout, Is.EqualTo(300));
            Assert.That(PlayBet(StartWithPocket(12), "dozen2").GrossPayout, Is.EqualTo(0));
            Assert.That(PlayBet(StartWithPocket(36), "high").GrossPayout, Is.EqualTo(200));
            Assert.That(PlayBet(StartWithPocket(1), "odd").GrossPayout, Is.EqualTo(200));
            Assert.That(PlayBet(StartWithPocket(2), "even").GrossPayout, Is.EqualTo(200));
        }

        [Test]
        public void American_DoubleZeroLabelAndStraightBet()
        {
            var session = StartWithPocket(RouletteMath.AmericanDoubleZeroPocket, MiniGameVariantIds.RouletteAmerican);
            Assert.That(session.IsAmerican, Is.True);
            var result = PlayBet(session, "straight:00");
            Assert.That(session.LastPocketLabel, Is.EqualTo("00"));
            Assert.That(result.GrossPayout, Is.EqualTo(3600));

            var redOnDoubleZero = PlayBet(
                StartWithPocket(RouletteMath.AmericanDoubleZeroPocket, MiniGameVariantIds.RouletteAmerican), "red");
            Assert.That(redOnDoubleZero.GrossPayout, Is.EqualTo(0));
        }

        [Test]
        public void European_HasNoDoubleZero()
        {
            var session = StartWithPocket(36);
            Assert.That(session.IsAmerican, Is.False);
            PlayBet(session, "black");
            Assert.That(session.LastPocketLabel, Is.EqualTo("36"));
        }

        [Test]
        public void UnknownBetType_Throws()
        {
            var session = StartWithPocket(7);
            Assert.Throws<ArgumentException>(() =>
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.PlaceBet, StringValue = "purple" }));
            Assert.Throws<ArgumentException>(() =>
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.PlaceBet, StringValue = "" }));
        }

        [Test]
        public void Spin_WithoutBet_Throws()
        {
            var session = StartWithPocket(7);
            Assert.Throws<InvalidOperationException>(() =>
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin }));
        }

        // BUG-R2-06: host, bahis yokken spin butonunu pasif birakir ve
        // istisnayi toast'a cevirir; karar CanSpin ile verilir.
        [Test]
        public void CanSpin_RequiresPlacedOrCarriedBet()
        {
            var session = StartWithPocket(7);
            Assert.IsFalse(session.CanSpin(null));
            Assert.IsFalse(session.CanSpin(""));
            Assert.IsFalse(session.CanSpin("   "));
            Assert.IsTrue(session.CanSpin("red"));

            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.PlaceBet, StringValue = "red" });
            Assert.IsTrue(session.CanSpin(null));
        }

        [Test]
        public void OneStepSpin_WithBetInStringValue_Works()
        {
            var session = StartWithPocket(3); // 3 is red
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin, StringValue = "RED" });
            Assert.That(result.GrossPayout, Is.EqualTo(200));
            Assert.That(session.CurrentBetType, Is.EqualTo("red"));
        }

        [Test]
        public void BetCodes_AreCaseInsensitiveAndTrimmed()
        {
            Assert.That(RouletteMath.NormalizeBetType("  Dozen2 "), Is.EqualTo("dozen2"));
            Assert.That(RouletteMath.NormalizeBetType("17"), Is.EqualTo("straight:17"));
            Assert.That(RouletteMath.NormalizeBetType("straight:00"), Is.EqualTo("straight:00"));
        }

        [Test]
        public void TargetRtp_IsVariantRtp_RegardlessOfSliderValue()
        {
            var european = StartWithPocket(1, MiniGameVariantIds.RouletteEuropean);
            Assert.That(european.TargetRtp, Is.EqualTo(36f / 37f).Within(1e-6));
            var american = StartWithPocket(1, MiniGameVariantIds.RouletteAmerican);
            Assert.That(american.TargetRtp, Is.EqualTo(36f / 38f).Within(1e-6));
        }

        [Test]
        public void ExactRtp_ByEnumeration_MatchesHouseEdge()
        {
            // Sum the gross payout over every pocket: winCount * (odds+1) / pocketCount must equal 1 - HE.
            foreach (bool american in new[] { false, true })
            {
                int pockets = RouletteMath.PocketCount(american);
                foreach (string bet in new[] { "red", "even", "dozen2", "column1", "straight:7" })
                {
                    string normalized = RouletteMath.NormalizeBetType(bet);
                    int wins = 0;
                    for (int pocket = 0; pocket < pockets; pocket++)
                        if (RouletteMath.IsWinningBet(normalized, pocket, american)) wins++;
                    float rtp = wins * (RouletteMath.ProfitOdds(normalized) + 1) / (float)pockets;
                    Assert.That(rtp, Is.EqualTo(RouletteMath.ExpectedRtp(american)).Within(1e-6),
                        american + "/" + bet + " wins=" + wins);
                }
            }
            Assert.That(RouletteMath.HouseEdge(false), Is.EqualTo(1f / 37f).Within(1e-6));
            Assert.That(RouletteMath.HouseEdge(true), Is.EqualTo(2f / 38f).Within(1e-6));
        }

        [Test]
        public void CashOutAmount_IsZeroForRoulette()
        {
            var session = StartWithPocket(7);
            Assert.That(session.GetCashOutAmount(), Is.EqualTo(0));
            Assert.That(session.CurrentMultiplier, Is.EqualTo(1f));
        }
    }
}
