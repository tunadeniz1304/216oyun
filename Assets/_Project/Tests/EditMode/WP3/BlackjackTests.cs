using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    [TestFixture]
    public class BlackjackTests
    {
        private static CardState Card(int rank)
        {
            return new CardState(rank, Suit.Spades);
        }

        private static List<CardState> Hand(params int[] ranks)
        {
            var cards = new List<CardState>();
            foreach (int rank in ranks) cards.Add(Card(rank));
            return cards;
        }

        private static BlackjackSession Rigged(params int[] shoeRanks)
        {
            var shoe = new List<CardState>();
            foreach (int rank in shoeRanks) shoe.Add(Card(rank));
            return new BlackjackSession(riggedShoe: shoe);
        }

        private static MiniGameRoundResult Act(BlackjackSession session, string actionId)
        {
            return session.Act(new MiniGameAction { ActionId = actionId });
        }

        [Test]
        public void Evaluate_BlackjackSoftBustAndHardTotals()
        {
            var blackjack = BlackjackMath.Evaluate(Hand(1, 13));
            Assert.That(blackjack.Total, Is.EqualTo(21));
            Assert.That(blackjack.IsBlackjack, Is.True);

            var soft17 = BlackjackMath.Evaluate(Hand(1, 6));
            Assert.That(soft17.Total, Is.EqualTo(17));
            Assert.That(soft17.IsSoft, Is.True);
            Assert.That(soft17.IsBlackjack, Is.False);

            var hard12 = BlackjackMath.Evaluate(Hand(1, 6, 5));
            Assert.That(hard12.Total, Is.EqualTo(12));
            Assert.That(hard12.IsSoft, Is.False);

            var twoAcesNine = BlackjackMath.Evaluate(Hand(1, 1, 9));
            Assert.That(twoAcesNine.Total, Is.EqualTo(21));
            Assert.That(twoAcesNine.IsSoft, Is.True);
            Assert.That(twoAcesNine.IsBlackjack, Is.False);

            var bust = BlackjackMath.Evaluate(Hand(10, 6, 9));
            Assert.That(bust.Total, Is.EqualTo(25));
            Assert.That(bust.IsBust, Is.True);

            var hard21 = BlackjackMath.Evaluate(Hand(5, 6, 10));
            Assert.That(hard21.Total, Is.EqualTo(21));
            Assert.That(hard21.IsSoft, Is.False);
            Assert.That(hard21.IsBlackjack, Is.False);
        }

        [Test]
        public void DealerHitsSoft17_IsAParameter()
        {
            var soft17 = BlackjackMath.Evaluate(Hand(1, 6));
            Assert.That(BlackjackMath.DealerShouldHit(soft17, dealerHitsSoft17: false), Is.False);
            Assert.That(BlackjackMath.DealerShouldHit(soft17, dealerHitsSoft17: true), Is.True);
            Assert.That(BlackjackMath.DealerShouldHit(BlackjackMath.Evaluate(Hand(10, 7)), true), Is.False);
            Assert.That(BlackjackMath.DealerShouldHit(BlackjackMath.Evaluate(Hand(10, 6)), false), Is.True);
        }

        [Test]
        public void PlayerBlackjack_Pays3To2()
        {
            // Deal order: player, dealer, player, dealer -> P: A,K (blackjack), D: 10,7
            var session = Rigged(1, 10, 13, 7);
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            Assert.That(session.Result.Outcome, Is.EqualTo(MiniGameOutcome.Won));
            Assert.That(session.Result.GrossPayout, Is.EqualTo(250));
            Assert.That(session.Result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.PlayerBlackjack));
            Assert.That(session.State, Is.EqualTo(MiniGameSessionState.Resolved));
        }

        [Test]
        public void PlayerBlackjack_Pays6To5_OnThatVariant()
        {
            var session = Rigged(1, 10, 13, 7);
            session.StartRound(100, MiniGameVariantIds.Blackjack65, 0f, new TestRandom(1));
            Assert.That(session.Result.GrossPayout, Is.EqualTo(220));
        }

        [Test]
        public void BothBlackjack_IsAPush()
        {
            var session = Rigged(1, 1, 13, 12);
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            Assert.That(session.Result.Outcome, Is.EqualTo(MiniGameOutcome.Pushed));
            Assert.That(session.Result.GrossPayout, Is.EqualTo(100));
        }

        [Test]
        public void DealerBlackjack_Only_LosesImmediately()
        {
            var session = Rigged(10, 1, 8, 13);
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            Assert.That(session.Result.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(session.Result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.DealerBlackjack));
        }

        [Test]
        public void Hit_AndBust_Loses()
        {
            var session = Rigged(10, 6, 6, 10, 13); // P: 10+6=16, D: 6+10=16, hit K -> 26
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            var result = Act(session, MiniGameActionIds.Hit);
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.PlayerBust));
            Assert.That(result.GrossPayout, Is.EqualTo(0));
        }

        [Test]
        public void Stand_DealerBusts_PlayerWinsEvenMoney()
        {
            var session = Rigged(10, 6, 9, 10, 8); // P: 19, D: 16 -> draws 8 -> 24
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            var result = Act(session, MiniGameActionIds.Stand);
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Won));
            Assert.That(result.GrossPayout, Is.EqualTo(200));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.DealerBust));
        }

        [Test]
        public void Stand_DealerStandsOnSoft17_ByDefault()
        {
            var session = Rigged(10, 1, 9, 6); // P: 19, D: A+6 soft 17
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            Assert.That(session.DealerHitsSoft17, Is.False);
            var result = Act(session, MiniGameActionIds.Stand);
            Assert.That(session.DealerHand.Count, Is.EqualTo(2));
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Won));
        }

        [Test]
        public void Stand_DealerHitsSoft17_WhenConfigured()
        {
            var shoe = new List<CardState> { Card(10), Card(1), Card(9), Card(6), Card(5), Card(5) };
            var session = new BlackjackSession(dealerHitsSoft17: true, riggedShoe: shoe);
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            Assert.That(session.DealerHitsSoft17, Is.True);
            var result = Act(session, MiniGameActionIds.Stand);
            // Dealer: A+6+5+5 = 17 hard after two hits.
            Assert.That(session.DealerHand.Count, Is.EqualTo(4));
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Won));
        }

        [Test]
        public void DealerSoft17Rule_ResetsToConstructorDefaultEachRound()
        {
            // A "_h17" variant round must not leak into the next plain-variant round
            // when the same session instance is reused (BlackjackOddsModel does this).
            var session = Rigged(10, 6, 9, 10, 10, 6, 9, 10);
            var rng = new TestRandom(1);
            session.StartRound(100, "blackjack_3_2_h17", 0f, rng);
            Assert.That(session.DealerHitsSoft17, Is.True);
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, rng);
            Assert.That(session.DealerHitsSoft17, Is.False);
        }

        [Test]
        public void DoubleDown_DoublesStakeAndDrawsOneCard()
        {
            var session = Rigged(5, 6, 6, 10, 10, 9); // P: 11, D: 16; double draws 10 -> 21; dealer draws 9 -> 25
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            var result = Act(session, MiniGameActionIds.DoubleDown);
            Assert.That(session.PlayerHand.Count, Is.EqualTo(3));
            Assert.That(result.Bet, Is.EqualTo(200)); // total stake wagered
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Won));
            Assert.That(result.GrossPayout, Is.EqualTo(400));
            Assert.That(result.NetProfit, Is.EqualTo(200));
        }

        [Test]
        public void DoubleDown_NotAvailableAfterFirstHit()
        {
            var session = Rigged(5, 6, 2, 10, 3, 8);
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            Act(session, MiniGameActionIds.Hit); // P: 5+2+3 = 10
            foreach (var action in session.AvailableActions)
                if (action.ActionId == MiniGameActionIds.DoubleDown)
                    Assert.That(action.Enabled, Is.False);
            Assert.Throws<InvalidOperationException>(() => Act(session, MiniGameActionIds.DoubleDown));
        }

        [Test]
        public void HoleCard_IsHiddenUntilResolution()
        {
            var session = Rigged(10, 6, 9, 10, 8); // P: 19, D up-card 6, hole 10
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            Assert.That(session.IsDealerHoleHidden, Is.True);
            Assert.That(session.DealerUpCard.Rank, Is.EqualTo(6));
            Assert.That(session.DealerVisibleEvaluation.Total, Is.EqualTo(6));
            Act(session, MiniGameActionIds.Stand);
            Assert.That(session.IsDealerHoleHidden, Is.False);
            Assert.That(session.DealerVisibleEvaluation.Total, Is.EqualTo(24));
        }

        [Test]
        public void BasicStrategy_SpotChecks()
        {
            Assert.That(BlackjackStrategy.ChooseAction(Hand(10, 6), Card(6), true), Is.EqualTo(MiniGameActionIds.Stand));
            Assert.That(BlackjackStrategy.ChooseAction(Hand(10, 6), Card(7), true), Is.EqualTo(MiniGameActionIds.Hit));
            Assert.That(BlackjackStrategy.ChooseAction(Hand(1, 7), Card(9), true), Is.EqualTo(MiniGameActionIds.Hit));
            Assert.That(BlackjackStrategy.ChooseAction(Hand(1, 7), Card(2), true), Is.EqualTo(MiniGameActionIds.Stand));
            Assert.That(BlackjackStrategy.ChooseAction(Hand(5, 6), Card(1), true), Is.EqualTo(MiniGameActionIds.DoubleDown));
            Assert.That(BlackjackStrategy.ChooseAction(Hand(5, 6), Card(10), true), Is.EqualTo(MiniGameActionIds.DoubleDown));
            Assert.That(BlackjackStrategy.ChooseAction(Hand(4, 6), Card(10), true), Is.EqualTo(MiniGameActionIds.Hit));
            Assert.That(BlackjackStrategy.ChooseAction(Hand(10, 2), Card(4), true), Is.EqualTo(MiniGameActionIds.Stand));
            Assert.That(BlackjackStrategy.ChooseAction(Hand(10, 2), Card(2), true), Is.EqualTo(MiniGameActionIds.Hit));
            Assert.That(BlackjackStrategy.ChooseAction(Hand(1, 6), Card(5), true), Is.EqualTo(MiniGameActionIds.DoubleDown));
            Assert.That(BlackjackStrategy.ChooseAction(Hand(10, 9), Card(6), true), Is.EqualTo(MiniGameActionIds.Stand));
        }

        [Test]
        public void Act_BeforeStart_Throws_AndCashOutAmountIsZero()
        {
            var session = Rigged(10, 6, 9, 10);
            Assert.Throws<InvalidOperationException>(() => Act(session, MiniGameActionIds.Hit));
            session.StartRound(100, MiniGameVariantIds.Blackjack32, 0f, new TestRandom(1));
            Assert.That(session.GetCashOutAmount(), Is.EqualTo(0));
        }
    }
}
