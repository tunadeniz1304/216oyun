using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    [TestFixture]
    public class CrapsTableTests
    {
        private static CrapsTableSession StartWithDice(int die1, int die2, string variantId = null, int bet = 100)
        {
            var session = new CrapsTableSession();
            session.StartRound(bet, variantId, 0f, new ScriptedRandom(ints: new[] { die1, die2 }));
            return session;
        }

        private static MiniGameRoundResult Roll(CrapsTableSession session, string guess)
        {
            return session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Roll, StringValue = guess });
        }

        [Test]
        public void OutcomesForSum_MatchesTwoDiceTable()
        {
            Assert.That(CrapsMath.OutcomesForSum(2), Is.EqualTo(1));
            Assert.That(CrapsMath.OutcomesForSum(3), Is.EqualTo(2));
            Assert.That(CrapsMath.OutcomesForSum(7), Is.EqualTo(6));
            Assert.That(CrapsMath.OutcomesForSum(12), Is.EqualTo(1));
            Assert.That(CrapsMath.OutcomesForSum(1), Is.EqualTo(0));
            Assert.That(CrapsMath.OutcomesForSum(13), Is.EqualTo(0));
            int total = 0;
            for (int sum = 2; sum <= 12; sum++) total += CrapsMath.OutcomesForSum(sum);
            Assert.That(total, Is.EqualTo(36));
        }

        [Test]
        public void AnalyticRtp_ByEnumeratingAll36Outcomes()
        {
            // BALANCE §10.2: correct guesses pay 2.00 gross; seven handled by the variant.
            foreach (var variant in new[]
            {
                new { Id = MiniGameVariantIds.CrapsSevenHalfRefund, ExpectedRtp = 11d / 12d },
                new { Id = MiniGameVariantIds.CrapsSevenHouseWins, ExpectedRtp = 5d / 6d }
            })
            {
                double totalGross = 0;
                for (int d1 = 1; d1 <= 6; d1++)
                {
                    for (int d2 = 1; d2 <= 6; d2++)
                    {
                        var session = StartWithDice(d1, d2, variant.Id);
                        totalGross += Roll(session, CrapsMath.GuessUnder).GrossPayout;
                    }
                }
                double rtp = totalGross / (36d * 100d);
                Assert.That(rtp, Is.EqualTo(variant.ExpectedRtp).Within(1e-9), variant.Id);
            }
        }

        [Test]
        public void UnderSevenWin_AndWrongGuessLose()
        {
            var win = Roll(StartWithDice(1, 3), CrapsMath.GuessUnder); // sum 4
            Assert.That(win.Outcome, Is.EqualTo(MiniGameOutcome.Won));
            Assert.That(win.GrossPayout, Is.EqualTo(200));
            Assert.That(win.NetProfit, Is.EqualTo(100));
            Assert.That(win.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.CrapsUnderWin));

            var lose = Roll(StartWithDice(1, 3), CrapsMath.GuessOver);
            Assert.That(lose.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(lose.GrossPayout, Is.EqualTo(0));
            Assert.That(lose.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.CrapsLose));

            var overWin = Roll(StartWithDice(5, 6), CrapsMath.GuessOver); // sum 11
            Assert.That(overWin.Outcome, Is.EqualTo(MiniGameOutcome.Won));
            Assert.That(overWin.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.CrapsOverWin));
        }

        [Test]
        public void RolledSeven_HalfRefundReturnsHalfStake_Pushed()
        {
            var result = Roll(StartWithDice(3, 4, MiniGameVariantIds.CrapsSevenHalfRefund), CrapsMath.GuessUnder);
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Pushed));
            Assert.That(result.GrossPayout, Is.EqualTo(50));
            Assert.That(result.NetProfit, Is.EqualTo(-50));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.CrapsSevenHalfRefund));
        }

        [Test]
        public void RolledSeven_HouseWinsLosesStake()
        {
            var result = Roll(StartWithDice(3, 4, MiniGameVariantIds.CrapsSevenHouseWins), CrapsMath.GuessOver);
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(result.GrossPayout, Is.EqualTo(0));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.CrapsSevenHouse));
        }

        [Test]
        public void InvalidGuess_ThrowsArgumentException()
        {
            var session = StartWithDice(2, 3, MiniGameVariantIds.CrapsSevenHalfRefund);
            Assert.That(() => Roll(session, "seven"),
                Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void ActWithoutStart_ThrowsInvalidOperation()
        {
            var session = new CrapsTableSession();
            Assert.That(() => session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Roll, StringValue = CrapsMath.GuessUnder }),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void TargetRtp_FollowsVariant()
        {
            var half = StartWithDice(1, 2, MiniGameVariantIds.CrapsSevenHalfRefund);
            Assert.That(half.TargetRtp, Is.EqualTo(11f / 12f).Within(1e-6));
            Assert.That(half.HouseEdge, Is.EqualTo(1f / 12f).Within(1e-6));

            var house = StartWithDice(1, 2, MiniGameVariantIds.CrapsSevenHouseWins);
            Assert.That(house.TargetRtp, Is.EqualTo(5f / 6f).Within(1e-6));

            var defaulted = StartWithDice(1, 2, "");
            Assert.That(defaulted.TargetRtp, Is.EqualTo(11f / 12f).Within(1e-6), "venue default is half-refund (BALANCE §10.2)");
        }

        [Test]
        public void Defaults_MatchBalanceVenueTable()
        {
            var definition = MiniGameDefaults.CrapsTable();
            Assert.That(definition.Kind, Is.EqualTo(GameKind.StreetCraps));
            Assert.That(definition.Id, Is.EqualTo("craps_table"));
            Assert.That(definition.RequiresDealer, Is.True);
            Assert.That(definition.DefaultRtp, Is.EqualTo(11f / 12f).Within(1e-6));
            Assert.That(definition.RuleVariants.Count, Is.EqualTo(2));
            Assert.That(definition.RuleVariants[0].Id, Is.EqualTo(MiniGameVariantIds.CrapsSevenHalfRefund));
            Assert.That(MiniGameDefaults.ForKind(GameKind.StreetCraps).Id, Is.EqualTo("craps_table"));
        }

        [Test]
        public void OddsModel_HouseEdgesAndDefaultVariant()
        {
            var odds = new CrapsTableOddsModel();
            Assert.That(odds.Kind, Is.EqualTo(GameKind.StreetCraps));
            Assert.That(odds.DefaultRuleVariantId, Is.EqualTo(MiniGameVariantIds.CrapsSevenHalfRefund));
            Assert.That(odds.GetHouseEdge(MiniGameVariantIds.CrapsSevenHalfRefund, 0f), Is.EqualTo(1f / 12f).Within(1e-6));
            Assert.That(odds.GetExpectedRtp(MiniGameVariantIds.CrapsSevenHalfRefund, 0f), Is.EqualTo(11f / 12f).Within(1e-6));
            Assert.That(odds.GetHouseEdge(MiniGameVariantIds.CrapsSevenHouseWins, 0f), Is.EqualTo(1f / 6f).Within(1e-6));
            Assert.That(odds.GetExpectedRtp(MiniGameVariantIds.CrapsSevenHouseWins, 0f), Is.EqualTo(5f / 6f).Within(1e-6));
            Assert.That(odds.GetCashOutProbabilityAtMultiplier(2f, new MiniGamePlayerPolicy()), Is.EqualTo(0f));

            var rng = new TestRandom(99);
            for (int i = 0; i < 200; i++)
            {
                int gross = odds.SimulateCustomerRoundPayout(100, MiniGameVariantIds.CrapsSevenHalfRefund, 0f, new MiniGamePlayerPolicy(), rng);
                Assert.That(gross == 0 || gross == 50 || gross == 200, Is.True, "gross " + gross);
            }
        }
    }
}
