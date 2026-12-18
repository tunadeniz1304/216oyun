using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>Result of evaluating a blackjack hand. Ranks are 1..13: Ace = 1, Jack/Queen/King = 11/12/13.</summary>
    public struct BlackjackHandEvaluation
    {
        public int Total;
        public bool IsSoft;
        public bool IsBust;
        /// <summary>Exactly two cards totalling 21.</summary>
        public bool IsBlackjack;
    }

    /// <summary>
    /// Pure blackjack hand maths and rule constants (6-deck shoe, dealer stands on all 17 unless the
    /// variant/session says hit-soft-17, no split/insurance/surrender in WP3 scope).
    /// ExpectedRtp constants are RTP per total amount wagered (doubled stakes included), calibrated by
    /// seeded 5M-hand Monte Carlo runs of the WP3 basic-strategy bot (no splits exist in the contract):
    /// 3:2 S17 = 0.991027 (edge per initial bet 0.00986), 6:5 S17 = 0.978332 (0.02381 per initial bet).
    /// H17 measured 0.0019-0.0023 lower; the penalty constant below averages that.
    /// MASTER.md's 0.5% / 2% figures assume pair splitting, which the §5.3 action set does not include.
    /// </summary>
    public static class BlackjackMath
    {
        public const float GrossPayout32 = 2.5f; // stake back + 3:2 profit
        public const float GrossPayout65 = 2.2f; // stake back + 6:5 profit
        public const float ExpectedRtp32StandSoft17 = 0.9910f;
        public const float ExpectedRtp65StandSoft17 = 0.9783f;
        public const float HitSoft17Penalty = 0.0021f;
        public const int DefaultDecks = 6;

        /// <summary>Blackjack gross payout multiplier for a variant id (2.5 for 3:2, 2.2 for 6:5; venue default is 6:5).</summary>
        public static float GrossPayoutForVariant(string ruleVariantId, RuleVariantData variant)
        {
            // BAL18-05: boş varyantta çözümlenen varyantın Id'si (mekân varsayılanı 6:5)
            // de dikkate alınır; aksi hâlde ödeme 3:2'ye düşüp RTP uyuşmazlığı doğar.
            string effectiveId = ruleVariantId;
            if (string.IsNullOrEmpty(effectiveId) && variant != null) effectiveId = variant.Id;
            if (effectiveId != null && effectiveId.IndexOf("6_5", StringComparison.OrdinalIgnoreCase) >= 0)
                return GrossPayout65;
            if (effectiveId != null && effectiveId.IndexOf("3_2", StringComparison.OrdinalIgnoreCase) >= 0)
                return GrossPayout32;
            if (variant != null && variant.PayoutMultiplierOverride > 0f)
                return variant.PayoutMultiplierOverride;
            return GrossPayout65;
        }

        /// <summary>Dealer rule encoded in a variant id suffix: "_h17" hits soft 17, "_s17" stands. Null when not encoded.</summary>
        public static bool? DealerHitsSoft17ForVariant(string ruleVariantId)
        {
            if (ruleVariantId == null) return null;
            string lower = ruleVariantId.ToLowerInvariant();
            if (lower.Contains("_h17")) return true;
            if (lower.Contains("_s17")) return false;
            return null;
        }

        public static float ExpectedRtp(float grossBlackjackPayout, bool dealerHitsSoft17)
        {
            float rtp = IsGross65(grossBlackjackPayout) ? ExpectedRtp65StandSoft17 : ExpectedRtp32StandSoft17;
            if (dealerHitsSoft17) rtp -= HitSoft17Penalty;
            return rtp;
        }

        private static bool IsGross65(float gross)
        {
            return Math.Abs(gross - GrossPayout65) < 0.001f;
        }

        /// <summary>Value of a single rank for strategy/betting (Ace considered 11 here).</summary>
        public static int SingleCardValue(int rank)
        {
            if (rank <= 0) return 0;
            if (rank == 1) return 11;
            if (rank >= 10) return 10;
            return rank;
        }

        public static BlackjackHandEvaluation Evaluate(IReadOnlyList<CardState> cards)
        {
            var result = new BlackjackHandEvaluation();
            if (cards == null || cards.Count == 0) return result;

            int total = 0;
            int aces = 0;
            for (int i = 0; i < cards.Count; i++)
            {
                int rank = cards[i].Rank;
                if (rank == 1)
                {
                    aces++;
                    total += 11;
                }
                else if (rank >= 10)
                {
                    total += 10;
                }
                else if (rank > 0)
                {
                    total += rank;
                }
            }
            while (total > 21 && aces > 0)
            {
                total -= 10;
                aces--;
            }

            result.Total = total;
            result.IsSoft = aces > 0 && total <= 21;
            result.IsBust = total > 21;
            result.IsBlackjack = cards.Count == 2 && total == 21;
            return result;
        }

        public static bool DealerShouldHit(BlackjackHandEvaluation dealerHand, bool dealerHitsSoft17)
        {
            if (dealerHand.IsBust) return false;
            if (dealerHand.Total < 17) return true;
            if (dealerHand.Total == 17 && dealerHand.IsSoft && dealerHitsSoft17) return true;
            return false;
        }

        /// <summary>Builds an unshuffled shoe of the given number of standard decks.</summary>
        public static List<CardState> BuildShoe(int decks)
        {
            var shoe = new List<CardState>(52 * decks);
            for (int deck = 0; deck < decks; deck++)
                for (int rank = 1; rank <= 13; rank++)
                    for (int suit = 0; suit < 4; suit++)
                        shoe.Add(new CardState(rank, (Suit)suit));
            return shoe;
        }
    }

    /// <summary>
    /// Simplified basic strategy (no split decisions exist in WP3; pairs play as their totals:
    /// A,A as soft 12, 8,8 as hard 16). Used by the customer bot at DecisionSkill = 1.
    /// Returns one of MiniGameActionIds.Hit / Stand / DoubleDown.
    /// </summary>
    public static class BlackjackStrategy
    {
        public static string ChooseAction(IReadOnlyList<CardState> playerHand, CardState dealerUpCard, bool canDouble)
        {
            var hand = BlackjackMath.Evaluate(playerHand);
            int dealer = BlackjackMath.SingleCardValue(dealerUpCard.Rank);

            if (hand.IsSoft)
            {
                if (hand.Total <= 14) return MaybeDouble(canDouble, dealer >= 5 && dealer <= 6);
                if (hand.Total <= 16) return MaybeDouble(canDouble, dealer >= 4 && dealer <= 6);
                if (hand.Total == 17) return MaybeDouble(canDouble, dealer >= 3 && dealer <= 6);
                if (hand.Total == 18)
                {
                    if (dealer >= 3 && dealer <= 6) return MaybeDouble(canDouble, true);
                    if (dealer == 2 || dealer == 7 || dealer == 8) return MiniGameActionIds.Stand;
                    return MiniGameActionIds.Hit;
                }
                return MiniGameActionIds.Stand;
            }

            if (hand.Total <= 8) return MiniGameActionIds.Hit;
            if (hand.Total == 9) return MaybeDouble(canDouble, dealer >= 3 && dealer <= 6);
            if (hand.Total == 10) return MaybeDouble(canDouble, dealer >= 2 && dealer <= 9);
            if (hand.Total == 11) return MaybeDouble(canDouble, true);
            if (hand.Total == 12) return (dealer >= 4 && dealer <= 6) ? MiniGameActionIds.Stand : MiniGameActionIds.Hit;
            if (hand.Total <= 16) return (dealer >= 2 && dealer <= 6) ? MiniGameActionIds.Stand : MiniGameActionIds.Hit;
            return MiniGameActionIds.Stand;
        }

        private static string MaybeDouble(bool canDouble, bool wantsDouble)
        {
            if (canDouble && wantsDouble) return MiniGameActionIds.DoubleDown;
            // Without the double option the basic-strategy fallback for soft 13-18 / 9-11 spots is a hit.
            return MiniGameActionIds.Hit;
        }
    }

    /// <summary>
    /// Blackjack session (ARCHITECTURE §5.3): hit / stand / double_down, dealer hole card hidden until
    /// the player stands or doubles. Naturals resolve immediately at deal.
    /// targetRtp parameter is ignored; TargetRtp reports the calibrated variant RTP.
    /// Bet updates to the doubled stake on double_down (see MiniGameSessionBase.Bet).
    /// The shoe persists across StartRound calls on the same instance and reshuffles (6 decks)
    /// when fewer than 52 cards remain, which keeps multi-round Monte Carlo fast and seeded.
    /// </summary>
    public class BlackjackSession : MiniGameSessionBase
    {
        private readonly GameDefinitionData _definition;
        private readonly IList<CardState> _riggedShoe;
        private List<CardState> _shoe;
        private int _riggedIndex;
        private readonly List<CardState> _playerHand = new List<CardState>();
        private readonly List<CardState> _dealerHand = new List<CardState>();
        private float _blackjackGrossPayout = BlackjackMath.GrossPayout32;
        private bool _dealerHitsSoft17;
        private readonly bool _dealerHitsSoft17Default;

        /// <param name="definition">Game definition; null falls back to MiniGameDefaults.Blackjack() variants.</param>
        /// <param name="dealerHitsSoft17">Dealer rule parameter. A variant id containing "_h17"/"_s17" overrides it.</param>
        /// <param name="riggedShoe">Optional deterministic shoe for tests: index 0 is dealt first (player, dealer, player, dealer, ...).</param>
        public BlackjackSession(GameDefinitionData definition = null, bool dealerHitsSoft17 = false, IList<CardState> riggedShoe = null)
            : base(GameKind.Blackjack)
        {
            _definition = definition;
            _dealerHitsSoft17 = dealerHitsSoft17;
            _dealerHitsSoft17Default = dealerHitsSoft17;
            _riggedShoe = riggedShoe;
            if (riggedShoe != null) _shoe = new List<CardState>(riggedShoe);
        }

        /// <summary>Effective dealer soft-17 rule for the current round.</summary>
        public bool DealerHitsSoft17 => _dealerHitsSoft17;

        public IReadOnlyList<CardState> PlayerHand => new List<CardState>(_playerHand);

        /// <summary>All dealer cards including the hole card. Views must show only DealerUpCard while the hole is hidden.</summary>
        public IReadOnlyList<CardState> DealerHand => new List<CardState>(_dealerHand);

        public CardState DealerUpCard => _dealerHand.Count > 0 ? _dealerHand[0] : default(CardState);

        public bool IsDealerHoleHidden => _dealerHand.Count > 1 && State == MiniGameSessionState.AwaitingAction;

        public BlackjackHandEvaluation PlayerEvaluation => BlackjackMath.Evaluate(_playerHand);

        public BlackjackHandEvaluation DealerEvaluation => BlackjackMath.Evaluate(_dealerHand);

        /// <summary>Dealer hand visible to the player (up-card only while the hole is hidden).</summary>
        public BlackjackHandEvaluation DealerVisibleEvaluation
        {
            get
            {
                if (_dealerHand.Count == 0) return new BlackjackHandEvaluation();
                if (IsDealerHoleHidden) return BlackjackMath.Evaluate(new List<CardState> { _dealerHand[0] });
                return BlackjackMath.Evaluate(_dealerHand);
            }
        }

        public override IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                if (State != MiniGameSessionState.AwaitingAction) return new List<MiniGameActionDefinition>();
                bool canDouble = _playerHand.Count == 2;
                return new List<MiniGameActionDefinition>
                {
                    ActionDef(MiniGameActionIds.Hit, "Hit"),
                    ActionDef(MiniGameActionIds.Stand, "Stand"),
                    ActionDef(MiniGameActionIds.DoubleDown, "Double Down", enabled: canDouble)
                };
            }
        }

        protected override void OnStartRound(int bet, string ruleVariantId, float targetRtp)
        {
            var variant = MiniGameHelpers.ResolveVariant(
                _definition, MiniGameDefaults.Blackjack(), ruleVariantId, MiniGameVariantIds.Blackjack65);
            _blackjackGrossPayout = BlackjackMath.GrossPayoutForVariant(ruleVariantId, variant);
            var hitsSoft17 = BlackjackMath.DealerHitsSoft17ForVariant(ruleVariantId);
            // Reset per round: a "_h17" round must not leak into the next plain-variant round
            // on a reused session (BlackjackOddsModel reuses one session across calls).
            _dealerHitsSoft17 = hitsSoft17.HasValue ? hitsSoft17.Value : _dealerHitsSoft17Default;
            TargetRtp = BlackjackMath.ExpectedRtp(_blackjackGrossPayout, _dealerHitsSoft17);

            EnsureShoe();
            _playerHand.Clear();
            _dealerHand.Clear();
            _playerHand.Add(DrawCard());
            _dealerHand.Add(DrawCard());
            _playerHand.Add(DrawCard());
            _dealerHand.Add(DrawCard());

            var playerEval = BlackjackMath.Evaluate(_playerHand);
            var dealerEval = BlackjackMath.Evaluate(_dealerHand);
            if (playerEval.IsBlackjack && dealerEval.IsBlackjack)
            {
                Resolve(MiniGameOutcome.Pushed, Bet, MiniGameEndReasonCodes.BothBlackjack);
                return;
            }
            if (playerEval.IsBlackjack)
            {
                int gross = MiniGameHelpers.RoundGross(Bet * (double)_blackjackGrossPayout);
                Resolve(MiniGameOutcome.Won, gross, MiniGameEndReasonCodes.PlayerBlackjack);
                return;
            }
            if (dealerEval.IsBlackjack)
            {
                Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.DealerBlackjack);
                return;
            }
            State = MiniGameSessionState.AwaitingAction;
        }

        protected override void OnAct(MiniGameAction action)
        {
            EnsureActionEnabled(action);

            if (action.ActionId == MiniGameActionIds.Hit)
            {
                _playerHand.Add(DrawCard());
                var eval = BlackjackMath.Evaluate(_playerHand);
                if (eval.IsBust)
                {
                    Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.PlayerBust);
                    return;
                }
                if (eval.Total == 21) DealerPlayAndResolve();
                return;
            }

            if (action.ActionId == MiniGameActionIds.DoubleDown)
            {
                Bet *= 2; // total stake now wagered; Result.Bet carries the doubled stake
                _playerHand.Add(DrawCard());
                var eval = BlackjackMath.Evaluate(_playerHand);
                if (eval.IsBust)
                {
                    Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.PlayerBust);
                    return;
                }
                DealerPlayAndResolve();
                return;
            }

            // stand
            DealerPlayAndResolve();
        }

        private void DealerPlayAndResolve()
        {
            while (BlackjackMath.DealerShouldHit(BlackjackMath.Evaluate(_dealerHand), _dealerHitsSoft17))
            {
                _dealerHand.Add(DrawCard());
            }

            var playerEval = BlackjackMath.Evaluate(_playerHand);
            var dealerEval = BlackjackMath.Evaluate(_dealerHand);

            if (dealerEval.IsBust)
            {
                Resolve(MiniGameOutcome.Won, Bet * 2, MiniGameEndReasonCodes.DealerBust);
            }
            else if (playerEval.Total > dealerEval.Total)
            {
                Resolve(MiniGameOutcome.Won, Bet * 2, MiniGameEndReasonCodes.PlayerHigher);
            }
            else if (playerEval.Total < dealerEval.Total)
            {
                Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.DealerHigher);
            }
            else
            {
                Resolve(MiniGameOutcome.Pushed, Bet, MiniGameEndReasonCodes.Push);
            }
        }

        private void EnsureShoe()
        {
            if (_riggedShoe != null) return; // deterministic shoe is consumed as-is across rounds
            if (_shoe == null || _shoe.Count < 52)
            {
                _shoe = BlackjackMath.BuildShoe(BlackjackMath.DefaultDecks);
                Rng.Shuffle(_shoe);
            }
        }

        private CardState DrawCard()
        {
            if (_riggedShoe != null)
            {
                if (_riggedIndex >= _shoe.Count)
                    throw new InvalidOperationException("Rigged blackjack shoe exhausted mid-round.");
                return _shoe[_riggedIndex++];
            }
            var card = _shoe[_shoe.Count - 1];
            _shoe.RemoveAt(_shoe.Count - 1);
            return card;
        }

        public override int GetCashOutAmount()
        {
            return 0;
        }
    }
}
