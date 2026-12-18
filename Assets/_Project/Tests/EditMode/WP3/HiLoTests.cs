using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    [TestFixture]
    public class HiLoTests
    {
        private static CardState Card(int rank)
        {
            return new CardState(rank, Suit.Spades);
        }

        /// <summary>Full deck with the given ranks moved to the front (draw order), so probabilities stay full-deck based.</summary>
        private static List<CardState> FrontLoadedDeck(params int[] frontRanks)
        {
            var deck = HiLoMath.BuildDeck();
            var result = new List<CardState>();
            foreach (int rank in frontRanks)
            {
                int index = deck.FindIndex(c => c.Rank == rank);
                Assert.That(index, Is.GreaterThanOrEqualTo(0), "rank not in deck: " + rank);
                result.Add(deck[index]);
                deck.RemoveAt(index);
            }
            result.AddRange(deck);
            return result;
        }

        private static int[] FullDeckMinus(int shownRank)
        {
            var counts = new int[14];
            for (int rank = 1; rank <= 13; rank++) counts[rank] = 4;
            counts[shownRank]--;
            return counts;
        }

        [Test]
        public void Probabilities_OnShownSeven_MatchMasterExample()
        {
            // MASTER.md: shown 7, each side 47.1%, factor with 5% edge = 2.00 (2.01875 exact).
            var probs = HiLoMath.Evaluate(7, FullDeckMinus(7), 0.05f, tieLoses: true);
            Assert.That(probs.PHigh, Is.EqualTo(24f / 51f).Within(1e-6));
            Assert.That(probs.PLow, Is.EqualTo(24f / 51f).Within(1e-6));
            Assert.That(probs.PTie, Is.EqualTo(3f / 51f).Within(1e-6));
            Assert.That(probs.FactorHigh, Is.EqualTo(2.01875f).Within(1e-4));
        }

        [Test]
        public void Probabilities_OnShownThree_MatchMasterExample()
        {
            // MASTER.md: shown 3, higher 78.4% pays 1.20 (1.21125 exact), lower 15.7% pays 6.05 (6.05625 exact).
            var probs = HiLoMath.Evaluate(3, FullDeckMinus(3), 0.05f, tieLoses: true);
            Assert.That(probs.PHigh, Is.EqualTo(40f / 51f).Within(1e-6));
            Assert.That(probs.PLow, Is.EqualTo(8f / 51f).Within(1e-6));
            Assert.That(probs.FactorHigh, Is.EqualTo(1.21125f).Within(1e-4));
            Assert.That(probs.FactorLow, Is.EqualTo(6.05625f).Within(1e-4));
        }

        [Test]
        public void CorrectGuess_ThenCashOut_PaysMultipliedStake()
        {
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 8, 9));
            session.StartRound(100, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1));
            Assert.That(session.CurrentCard.Rank, Is.EqualTo(7));
            Assert.That(session.Result, Is.Null);
            Assert.That(session.GetCashOutAmount(), Is.EqualTo(100)); // stake at multiplier 1

            var afterGuess = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh });
            Assert.That(afterGuess, Is.Null); // round continues
            Assert.That(session.CorrectGuesses, Is.EqualTo(1));
            Assert.That(session.CurrentMultiplier, Is.EqualTo(2.01875f).Within(1e-4));
            Assert.That(session.GetCashOutAmount(), Is.EqualTo(202));

            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.CashedOut));
            Assert.That(result.GrossPayout, Is.EqualTo(202));
            Assert.That(result.NetProfit, Is.EqualTo(102));
            Assert.That(session.State, Is.EqualTo(MiniGameSessionState.Resolved));
            Assert.That(session.GetCashOutAmount(), Is.EqualTo(0));
        }

        // D-28 + BAL18-01: sokak Hi-Lo varyantı 2 adım tavanlıdır ve adım kenarı
        // 1 - sqrt(1,05) ≈ -0,0247'dir (2 adımda RTP %105, tek adımda ~%102,47).
        [Test]
        public void StreetVariant_CorrectGuessPaysCalibratedStepOdds()
        {
            float step = 1f - HiLoMath.StreetStandardStepHouseEdge;
            Assert.That(step * step, Is.EqualTo(1.05f).Within(1e-4), "2 adım RTP hedefi %105");

            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 8, 9));
            session.StartRound(100, MiniGameVariantIds.HiLoStreetStandard, 0f, new TestRandom(1));
            Assert.That(session.MaxCorrectGuesses, Is.EqualTo(2));
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh });
            float expectedFactor = step / (24f / 51f);
            Assert.That(session.CurrentMultiplier, Is.EqualTo(expectedFactor).Within(1e-4));
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
            Assert.That(result.GrossPayout,
                Is.EqualTo(MiniGameHelpers.RoundGross(100d * expectedFactor)));
        }

        [Test]
        public void StreetVariant_SecondCorrectGuessForcesCashOutAtCap()
        {
            float step = 1f - HiLoMath.StreetStandardStepHouseEdge;
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 8, 10));
            session.StartRound(100, MiniGameVariantIds.HiLoStreetStandard, 0f, new TestRandom(1));
            Assert.That(session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }), Is.Null);
            Assert.That(session.CorrectGuesses, Is.EqualTo(1));

            // İkinci doğru tahmin (8 -> 10, p = 20/50) tavanı doldurur: zorunlu Cash Out.
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh });
            Assert.That(result, Is.Not.Null);
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.CashedOut));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.CashOut));
            Assert.That(session.CorrectGuesses, Is.EqualTo(2));
            Assert.That(session.State, Is.EqualTo(MiniGameSessionState.Resolved));
            float expectedMultiplier = (step / (24f / 51f)) * (step / (20f / 50f));
            Assert.That(result.GrossPayout,
                Is.EqualTo(MiniGameHelpers.RoundGross(100d * expectedMultiplier)));
            Assert.Throws<InvalidOperationException>(() =>
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }));
        }

        [Test]
        public void VenueHiLoVariant_IsNotCappedAtTwoSteps()
        {
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 8, 10));
            session.StartRound(100, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1));
            Assert.That(session.MaxCorrectGuesses, Is.EqualTo(0));
            Assert.That(session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }), Is.Null);
            Assert.That(session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }), Is.Null);
            Assert.That(session.State, Is.EqualTo(MiniGameSessionState.AwaitingAction));
        }

        [Test]
        public void TwoCorrectGuesses_CompoundTheMultiplier()
        {
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 8, 10));
            session.StartRound(100, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1));
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }); // 7 -> 8
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }); // 8 -> 10: factor 0.95/(20/50)=2.375
            Assert.That(session.CurrentMultiplier, Is.EqualTo(2.01875f * 2.375f).Within(1e-3));
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
            Assert.That(result.GrossPayout, Is.EqualTo(479));
        }

        [Test]
        public void WrongGuess_LosesEverything()
        {
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 5));
            session.StartRound(100, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1));
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh });
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(result.GrossPayout, Is.EqualTo(0));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.WrongGuess));
        }

        [Test]
        public void Tie_OnTieHouseVariant_LosesStake()
        {
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 7));
            session.StartRound(100, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1));
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh });
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(result.GrossPayout, Is.EqualTo(0));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.TieHouse));
        }

        [Test]
        public void Tie_OnTiePushVariant_RefundsStake()
        {
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 7));
            session.StartRound(100, MiniGameVariantIds.HiLoTiePush, 0f, new TestRandom(1));
            Assert.That(session.TargetRtp, Is.EqualTo(1f).Within(1e-6));
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessLow });
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Pushed));
            Assert.That(result.GrossPayout, Is.EqualTo(100));
            Assert.That(result.NetProfit, Is.EqualTo(0));
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.TieRefund));
        }

        [Test]
        public void CashOut_BeforeAnyCorrectGuess_IsDisabledAndThrows()
        {
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 8));
            session.StartRound(100, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1));
            var actions = session.AvailableActions;
            Assert.That(actions.Count, Is.EqualTo(3));
            foreach (var action in actions)
            {
                if (action.ActionId == MiniGameActionIds.CashOut)
                    Assert.That(action.Enabled, Is.False);
            }
            Assert.Throws<InvalidOperationException>(() =>
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut }));
        }

        [Test]
        public void Act_BeforeStartAndAfterResolve_Throws()
        {
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 5));
            Assert.Throws<InvalidOperationException>(() =>
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }));
            session.StartRound(100, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1));
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }); // wrong -> resolved
            Assert.Throws<InvalidOperationException>(() =>
                session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }));
        }

        [Test]
        public void StartRound_RejectsNonPositiveBetAndNullRng()
        {
            var session = new HiLoSession();
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                session.StartRound(0, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1)));
            Assert.Throws<ArgumentNullException>(() =>
                session.StartRound(100, MiniGameVariantIds.HiLoTieHouse, 0f, null));
        }

        [Test]
        public void TiePush_SecondStepFactor_AccountsForStakeOnlyRefund()
        {
            // BALANCE §10.1 chain: expected return stays (1-HE)^k. On the tie-push variant a
            // later tie refunds only the stake, so the step-2 factor must divide pTie by the
            // running multiplier M: factor = ((1-HE) - pTie/M) / pSide.
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(7, 8, 10));
            session.StartRound(100, MiniGameVariantIds.HiLoTiePush, 0f, new TestRandom(1));
            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }); // 7 -> 8, factor 2.0
            Assert.That(session.CurrentMultiplier, Is.EqualTo(2.0f).Within(1e-4));

            var probs = session.CurrentProbabilities; // shown 8, 50 cards left: high 20/50, tie 3/50
            Assert.That(probs.PHigh, Is.EqualTo(20f / 50f).Within(1e-6));
            Assert.That(probs.PTie, Is.EqualTo(3f / 50f).Within(1e-6));
            Assert.That(probs.FactorHigh, Is.EqualTo((1f - (3f / 50f) / 2f) / (20f / 50f)).Within(1e-4)); // 2.425

            session.Act(new MiniGameAction { ActionId = MiniGameActionIds.GuessHigh }); // 8 -> 10
            Assert.That(session.CurrentMultiplier, Is.EqualTo(4.85f).Within(1e-3));
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.CashOut });
            Assert.That(result.GrossPayout, Is.EqualTo(485));
        }

        [Test]
        public void SessionProbabilities_MatchMathHelperAfterDeal()
        {
            var session = new HiLoSession(riggedDrawOrder: FrontLoadedDeck(3, 9));
            session.StartRound(100, MiniGameVariantIds.HiLoTieHouse, 0f, new TestRandom(1));
            var probs = session.CurrentProbabilities;
            Assert.That(probs.PHigh, Is.EqualTo(40f / 51f).Within(1e-6));
            Assert.That(probs.FactorLow, Is.EqualTo(6.05625f).Within(1e-4));
            Assert.That(session.TargetRtp, Is.EqualTo(0.95f).Within(1e-6));
        }
    }
}
