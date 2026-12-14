using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    [TestFixture]
    public class VideoPokerTests
    {
        private static CardState C(int rank, Suit suit)
        {
            return new CardState(rank, suit);
        }

        private static List<CardState> Hand(params CardState[] cards)
        {
            return new List<CardState>(cards);
        }

        // Ranks: 1 = Ace, 11 = J, 12 = Q, 13 = K. Suits: Spades, Hearts, Diamonds, Clubs.
        private static readonly Suit Sp = Suit.Spades;
        private static readonly Suit He = Suit.Hearts;
        private static readonly Suit Di = Suit.Diamonds;
        private static readonly Suit Cl = Suit.Clubs;

        [Test]
        public void Evaluate_RoyalFlushAndStraightFlushes()
        {
            Assert.That(VideoPokerMath.Evaluate(Hand(C(1, Sp), C(13, Sp), C(12, Sp), C(11, Sp), C(10, Sp))),
                Is.EqualTo(VideoPokerHandCategory.RoyalFlush));
            Assert.That(VideoPokerMath.Evaluate(Hand(C(9, He), C(8, He), C(7, He), C(6, He), C(5, He))),
                Is.EqualTo(VideoPokerHandCategory.StraightFlush));
            // Wheel straight flush (A-2-3-4-5 suited) is a straight flush, not a royal.
            Assert.That(VideoPokerMath.Evaluate(Hand(C(1, Di), C(2, Di), C(3, Di), C(4, Di), C(5, Di))),
                Is.EqualTo(VideoPokerHandCategory.StraightFlush));
        }

        [Test]
        public void Evaluate_FourOfAKindFullHouseFlushStraight()
        {
            Assert.That(VideoPokerMath.Evaluate(Hand(C(7, Sp), C(7, He), C(7, Di), C(7, Cl), C(2, Sp))),
                Is.EqualTo(VideoPokerHandCategory.FourOfAKind));
            Assert.That(VideoPokerMath.Evaluate(Hand(C(13, Sp), C(13, He), C(13, Di), C(2, Cl), C(2, Sp))),
                Is.EqualTo(VideoPokerHandCategory.FullHouse));
            Assert.That(VideoPokerMath.Evaluate(Hand(C(2, He), C(5, He), C(9, He), C(11, He), C(13, He))),
                Is.EqualTo(VideoPokerHandCategory.Flush));
            Assert.That(VideoPokerMath.Evaluate(Hand(C(10, Sp), C(11, He), C(12, Di), C(13, Cl), C(1, Sp))),
                Is.EqualTo(VideoPokerHandCategory.Straight), "broadway unsuited");
            Assert.That(VideoPokerMath.Evaluate(Hand(C(1, Sp), C(2, He), C(3, Di), C(4, Cl), C(5, Sp))),
                Is.EqualTo(VideoPokerHandCategory.Straight), "wheel unsuited");
        }

        [Test]
        public void Evaluate_TripsTwoPairAndJacksOrBetterBoundary()
        {
            Assert.That(VideoPokerMath.Evaluate(Hand(C(8, Sp), C(8, He), C(8, Di), C(3, Cl), C(13, Sp))),
                Is.EqualTo(VideoPokerHandCategory.ThreeOfAKind));
            Assert.That(VideoPokerMath.Evaluate(Hand(C(4, Sp), C(4, He), C(9, Di), C(9, Cl), C(1, Sp))),
                Is.EqualTo(VideoPokerHandCategory.TwoPair));
            Assert.That(VideoPokerMath.Evaluate(Hand(C(11, Sp), C(11, He), C(4, Di), C(7, Cl), C(9, Sp))),
                Is.EqualTo(VideoPokerHandCategory.JacksOrBetter), "pair of Jacks pays");
            Assert.That(VideoPokerMath.Evaluate(Hand(C(12, Sp), C(12, He), C(4, Di), C(7, Cl), C(9, Sp))),
                Is.EqualTo(VideoPokerHandCategory.JacksOrBetter), "pair of Queens pays");
            Assert.That(VideoPokerMath.Evaluate(Hand(C(1, Sp), C(1, He), C(4, Di), C(7, Cl), C(9, Sp))),
                Is.EqualTo(VideoPokerHandCategory.JacksOrBetter), "pair of Aces pays");
            Assert.That(VideoPokerMath.Evaluate(Hand(C(10, Sp), C(10, He), C(4, Di), C(7, Cl), C(9, Sp))),
                Is.EqualTo(VideoPokerHandCategory.Nothing), "pair of Tens does not pay");
        }

        [Test]
        public void Evaluate_LosingHandsAreNothing()
        {
            Assert.That(VideoPokerMath.Evaluate(Hand(C(1, Sp), C(13, He), C(12, Di), C(11, Cl), C(9, Sp))),
                Is.EqualTo(VideoPokerHandCategory.Nothing), "A-K-Q-J-9 is not a straight");
            Assert.That(VideoPokerMath.Evaluate(Hand(C(2, Sp), C(5, He), C(9, Di), C(11, Cl), C(13, Sp))),
                Is.EqualTo(VideoPokerHandCategory.Nothing), "high cards only");
            Assert.That(VideoPokerMath.Evaluate(Hand(C(3, Sp), C(3, He), C(6, Di), C(10, Cl), C(12, Sp))),
                Is.EqualTo(VideoPokerHandCategory.Nothing), "low pair only");
        }

        [Test]
        public void Evaluate_RejectsNonFiveCardHands()
        {
            Assert.That(() => VideoPokerMath.Evaluate(Hand(C(1, Sp), C(2, He), C(3, Di), C(4, Cl))),
                Throws.TypeOf<ArgumentException>());
            Assert.That(() => VideoPokerMath.Evaluate(null), Throws.TypeOf<ArgumentException>());
        }

        [Test]
        public void PayoutTables_MatchBalance10_9()
        {
            // Rows: category; columns: 9/6, 8/5, 6/5 (BALANCE §10.9, royal shown as 800).
            var expected = new[]
            {
                new { Category = VideoPokerHandCategory.RoyalFlush, P96 = 800, P85 = 800, P65 = 800 },
                new { Category = VideoPokerHandCategory.StraightFlush, P96 = 50, P85 = 50, P65 = 50 },
                new { Category = VideoPokerHandCategory.FourOfAKind, P96 = 25, P85 = 25, P65 = 25 },
                new { Category = VideoPokerHandCategory.FullHouse, P96 = 9, P85 = 8, P65 = 6 },
                new { Category = VideoPokerHandCategory.Flush, P96 = 6, P85 = 5, P65 = 5 },
                new { Category = VideoPokerHandCategory.Straight, P96 = 4, P85 = 4, P65 = 4 },
                new { Category = VideoPokerHandCategory.ThreeOfAKind, P96 = 3, P85 = 3, P65 = 3 },
                new { Category = VideoPokerHandCategory.TwoPair, P96 = 2, P85 = 2, P65 = 2 },
                new { Category = VideoPokerHandCategory.JacksOrBetter, P96 = 1, P85 = 1, P65 = 1 },
                new { Category = VideoPokerHandCategory.Nothing, P96 = 0, P85 = 0, P65 = 0 }
            };
            foreach (var row in expected)
            {
                Assert.That(VideoPokerMath.PayoutMultiplier(row.Category, MiniGameVariantIds.VideoPoker96),
                    Is.EqualTo(row.P96), row.Category + " 9/6");
                Assert.That(VideoPokerMath.PayoutMultiplier(row.Category, MiniGameVariantIds.VideoPoker85),
                    Is.EqualTo(row.P85), row.Category + " 8/5");
                Assert.That(VideoPokerMath.PayoutMultiplier(row.Category, MiniGameVariantIds.VideoPoker65),
                    Is.EqualTo(row.P65), row.Category + " 6/5");
            }
        }

        [Test]
        public void ExpectedRtp_MatchesBalanceReferenceValues()
        {
            Assert.That(VideoPokerMath.ExpectedRtp(MiniGameVariantIds.VideoPoker96), Is.EqualTo(0.9905f).Within(1e-6));
            Assert.That(VideoPokerMath.ExpectedRtp(MiniGameVariantIds.VideoPoker85), Is.EqualTo(0.9680f).Within(1e-6));
            Assert.That(VideoPokerMath.ExpectedRtp(MiniGameVariantIds.VideoPoker65), Is.EqualTo(0.9451f).Within(1e-6));
            Assert.That(VideoPokerMath.ExpectedRtp(""), Is.EqualTo(0.9451f).Within(1e-6), "venue default 6/5");

            var odds = new VideoPokerOddsModel();
            Assert.That(odds.DefaultRuleVariantId, Is.EqualTo(MiniGameVariantIds.VideoPoker65));
            Assert.That(odds.GetExpectedRtp(MiniGameVariantIds.VideoPoker96, 0.5f), Is.EqualTo(0.9905f).Within(1e-6),
                "slider ignored for table games");
            Assert.That(odds.GetHouseEdge(MiniGameVariantIds.VideoPoker65, 0f), Is.EqualTo(1f - 0.9451f).Within(1e-6));
        }

        private static VideoPokerSession StartRigged(List<CardState> riggedDeck, string variantId = MiniGameVariantIds.VideoPoker65, int bet = 100)
        {
            var session = new VideoPokerSession(null, riggedDeck);
            session.StartRound(bet, variantId, 0f, new TestRandom(1));
            return session;
        }

        private static void Hold(VideoPokerSession session, params int[] indices)
        {
            foreach (int i in indices)
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.HoldActionId(i) });
        }

        [Test]
        public void Session_DealThenStandPatRoyal_Pays800()
        {
            var royal = Hand(C(1, Sp), C(13, Sp), C(12, Sp), C(11, Sp), C(10, Sp),
                             C(2, He), C(3, He), C(4, He), C(5, He), C(6, He));
            var session = StartRigged(royal);
            Assert.That(session.AvailableActions.Count, Is.EqualTo(1));
            Assert.That(session.AvailableActions[0].ActionId, Is.EqualTo(MiniGameActionIds.Deal));

            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Deal });
            Assert.That(session.CurrentHand.Count, Is.EqualTo(5));
            Assert.That(session.IsHoldPhase, Is.True);
            Assert.That(session.AvailableActions.Count, Is.EqualTo(6), "hold_0..4 + draw");

            Hold(session, 0, 1, 2, 3, 4);
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Draw });
            Assert.That(session.FinalCategory, Is.EqualTo(VideoPokerHandCategory.RoyalFlush));
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Won));
            Assert.That(result.GrossPayout, Is.EqualTo(100 * 800));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.VideoPokerRoyalFlush));
        }

        [Test]
        public void Session_HoldTogglesEachCardIndependently()
        {
            var deck = Hand(C(2, Sp), C(7, He), C(9, Di), C(11, Cl), C(13, Sp),
                            C(3, He), C(4, He), C(5, He), C(6, He), C(8, He));
            var session = StartRigged(deck);
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Deal });

            Hold(session, 1, 3);
            Assert.That(session.HeldCards[0], Is.False);
            Assert.That(session.HeldCards[1], Is.True);
            Assert.That(session.HeldCards[2], Is.False);
            Assert.That(session.HeldCards[3], Is.True);
            Assert.That(session.HeldCards[4], Is.False);

            Hold(session, 1); // toggle back off
            Assert.That(session.HeldCards[1], Is.False);
        }

        [Test]
        public void Session_DrawReplacesOnlyUnheldCards()
        {
            // Deal pair of Jacks + junk; hold the Jacks; the draw brings two low cards.
            var deck = Hand(C(11, Sp), C(11, He), C(3, Di), C(7, Cl), C(9, Sp),
                            C(4, He), C(6, Di), C(8, Cl));
            var session = StartRigged(deck);
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Deal });
            Hold(session, 0, 1);
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Draw });

            Assert.That(session.CurrentHand[0].Rank, Is.EqualTo(11), "held Jack kept");
            Assert.That(session.CurrentHand[1].Rank, Is.EqualTo(11), "held Jack kept");
            Assert.That(session.CurrentHand[2].Rank, Is.EqualTo(4), "discard replaced from rigged order");
            Assert.That(session.CurrentHand[3].Rank, Is.EqualTo(6));
            Assert.That(session.CurrentHand[4].Rank, Is.EqualTo(8));
            Assert.That(session.FinalCategory, Is.EqualTo(VideoPokerHandCategory.JacksOrBetter));
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Pushed), "1x gross returns the stake");
            Assert.That(result.GrossPayout, Is.EqualTo(100));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.VideoPokerJacksOrBetter));
        }

        [Test]
        public void Session_PaytableVariantChangesFullHouseAndFlushPayouts()
        {
            List<CardState> FullHouseDeck()
            {
                return Hand(C(13, Sp), C(13, He), C(13, Di), C(2, Cl), C(2, Sp));
            }

            var standard = StartRigged(FullHouseDeck(), MiniGameVariantIds.VideoPoker96);
            standard.Act(new MiniGameAction { ActionId = MiniGameActionIds.Deal });
            Hold(standard, 0, 1, 2, 3, 4);
            var r96 = standard.Act(new MiniGameAction { ActionId = MiniGameActionIds.Draw });
            Assert.That(r96.GrossPayout, Is.EqualTo(900), "9/6 full house pays 9x");

            var squeezed = StartRigged(FullHouseDeck(), MiniGameVariantIds.VideoPoker65);
            squeezed.Act(new MiniGameAction { ActionId = MiniGameActionIds.Deal });
            Hold(squeezed, 0, 1, 2, 3, 4);
            var r65 = squeezed.Act(new MiniGameAction { ActionId = MiniGameActionIds.Draw });
            Assert.That(r65.GrossPayout, Is.EqualTo(600), "6/5 full house pays 6x");
            Assert.That(r65.Outcome, Is.EqualTo(MiniGameOutcome.Won));
        }

        [Test]
        public void Session_LosingHandPaysZero()
        {
            var deck = Hand(C(2, Sp), C(5, He), C(9, Di), C(11, Cl), C(13, Sp),
                            C(3, He), C(4, Di), C(6, Cl), C(8, He), C(10, Di));
            var session = StartRigged(deck);
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Deal });
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Draw });
            Assert.That(session.FinalCategory, Is.EqualTo(VideoPokerHandCategory.Nothing));
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(result.GrossPayout, Is.EqualTo(0));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.VideoPokerNothing));
        }

        [Test]
        public void Session_DrawBeforeDeal_Throws()
        {
            var session = new VideoPokerSession();
            session.StartRound(100, MiniGameVariantIds.VideoPoker65, 0f, new TestRandom(2));
            Assert.That(() => session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Draw }),
                Throws.TypeOf<InvalidOperationException>());
            Assert.That(() => session.Act(new MiniGameAction { ActionId = MiniGameActionIds.HoldActionId(0) }),
                Throws.TypeOf<InvalidOperationException>());
        }

        [Test]
        public void Strategy_HoldsPatHand_AndFourToRoyal_AndThreeAces()
        {
            var pat = VideoPokerStrategy.ChooseHolds(Hand(C(13, Sp), C(13, He), C(13, Di), C(2, Cl), C(2, Sp)));
            Assert.That(pat, Is.EqualTo(new[] { true, true, true, true, true }), "pat full house stands pat");

            var fourRoyal = VideoPokerStrategy.ChooseHolds(Hand(C(10, Sp), C(11, Sp), C(12, Sp), C(13, Sp), C(2, Di)));
            Assert.That(fourRoyal, Is.EqualTo(new[] { true, true, true, true, false }), "four to a royal");

            var threeAces = VideoPokerStrategy.ChooseHolds(Hand(C(1, Sp), C(1, He), C(1, Di), C(7, Cl), C(9, Sp)));
            Assert.That(threeAces, Is.EqualTo(new[] { true, true, true, false, false }), "three aces");
        }

        [Test]
        public void Strategy_PriorityOrder_TripsBeforeFlushDraw_PairOfJacksHeld()
        {
            // Three 7s plus two spades: trips outrank the 4-to-flush draw of the spade cards.
            var trips = VideoPokerStrategy.ChooseHolds(Hand(C(7, Sp), C(7, He), C(7, Di), C(2, Sp), C(9, Sp)));
            Assert.That(trips, Is.EqualTo(new[] { true, true, true, false, false }));

            var jacks = VideoPokerStrategy.ChooseHolds(Hand(C(11, Sp), C(11, He), C(4, Di), C(7, Cl), C(9, Di)));
            Assert.That(jacks, Is.EqualTo(new[] { true, true, false, false, false }), "pair of Jacks");
        }

        [Test]
        public void Strategy_FourToFlush_LowPair_AndHighCards()
        {
            var flushDraw = VideoPokerStrategy.ChooseHolds(Hand(C(1, Sp), C(9, Sp), C(5, Sp), C(3, Sp), C(7, Di)));
            Assert.That(flushDraw, Is.EqualTo(new[] { true, true, true, true, false }), "four to a flush");

            var lowPair = VideoPokerStrategy.ChooseHolds(Hand(C(4, Sp), C(4, He), C(6, Di), C(9, Cl), C(13, Di)));
            Assert.That(lowPair, Is.EqualTo(new[] { true, true, false, false, false }), "low pair held last");

            var highCards = VideoPokerStrategy.ChooseHolds(Hand(C(1, Sp), C(13, Di), C(9, Cl), C(5, He), C(3, Di)));
            Assert.That(highCards, Is.EqualTo(new[] { true, true, false, false, false }), "Ace and King held");
        }

        [Test]
        public void Strategy_OpenEndedStraightDraw_IsHeld()
        {
            // 8-9-10-J unsuited with a stray deuce: open-ended draw, no pair to hold.
            var open = VideoPokerStrategy.ChooseHolds(Hand(C(8, Sp), C(9, He), C(10, Di), C(11, Cl), C(2, Sp)));
            Assert.That(open, Is.EqualTo(new[] { true, true, true, true, false }));
        }

        [Test]
        public void OddsModel_BotSimulationReturnsLegalPayouts()
        {
            var odds = new VideoPokerOddsModel();
            Assert.That(odds.Kind, Is.EqualTo(GameKind.VideoPoker));
            Assert.That(odds.GetCashOutProbabilityAtMultiplier(2f, new MiniGamePlayerPolicy()), Is.EqualTo(0f));

            var legalMultipliers = new HashSet<int> { 0, 1, 2, 3, 4, 6, 9, 25, 50, 800 };
            var rng = new TestRandom(2024);
            var skilled = new MiniGamePlayerPolicy { DecisionSkill = 1f };
            for (int i = 0; i < 300; i++)
            {
                int gross = odds.SimulateCustomerRoundPayout(100, MiniGameVariantIds.VideoPoker96, 0f, skilled, rng);
                Assert.That(gross % 100, Is.EqualTo(0), "gross " + gross);
                Assert.That(legalMultipliers.Contains(gross / 100), Is.True, "multiplier " + gross / 100);
            }
        }

        [Test]
        public void Defaults_MatchBalanceVideoPokerTable()
        {
            var definition = MiniGameDefaults.VideoPoker();
            Assert.That(definition.Kind, Is.EqualTo(GameKind.VideoPoker));
            Assert.That(definition.Id, Is.EqualTo("video_poker"));
            Assert.That(definition.MinTier, Is.EqualTo(3));
            Assert.That(definition.RuleVariants.Count, Is.EqualTo(3));
            Assert.That(definition.RuleVariants[0].Id, Is.EqualTo(MiniGameVariantIds.VideoPoker65), "venue default 6/5");
            Assert.That(definition.DefaultRtp, Is.EqualTo(0.9451f).Within(1e-6));
            Assert.That(MiniGameDefaults.ForKind(GameKind.VideoPoker).Id, Is.EqualTo("video_poker"));
        }
    }
}
