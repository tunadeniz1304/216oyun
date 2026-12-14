using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>Jacks-or-better hand categories, strongest first.</summary>
    public enum VideoPokerHandCategory
    {
        Nothing = 0,
        JacksOrBetter = 1,
        TwoPair = 2,
        ThreeOfAKind = 3,
        Straight = 4,
        Flush = 5,
        FullHouse = 6,
        FourOfAKind = 7,
        StraightFlush = 8,
        RoyalFlush = 9
    }

    /// <summary>
    /// Pure Jacks-or-better maths (BALANCE §10.9). Ranks arrive as 1..13 (Ace = 1, Jack = 11,
    /// Queen = 12, King = 13); internally Ace counts as 14 except in the wheel straight A-2-3-4-5.
    /// Payouts are gross per unit bet; only Full House (9/8/6) and Flush (6/5/5) differ between
    /// the 9/6, 8/5 and 6/5 tables. Royal flush pays 800 (not the 4000 max-bet convention).
    /// </summary>
    public static class VideoPokerMath
    {
        /// <summary>Calibrated RTPs under near-optimal play with the 800 royal (BALANCE §10.9 reference values).</summary>
        public const float ExpectedRtp96 = 0.9905f;
        public const float ExpectedRtp85 = 0.9680f;
        public const float ExpectedRtp65 = 0.9451f;

        /// <summary>Rank value 2..14 (Ace = 14) for a contract rank 1..13.</summary>
        public static int RankValue(int rank)
        {
            return rank == 1 ? 14 : rank;
        }

        /// <summary>Paytable variant for an id: "9/6" tables return 96, "8/5" return 85, everything else 65 (venue default).</summary>
        public static int TableKind(string ruleVariantId)
        {
            if (string.IsNullOrEmpty(ruleVariantId)) return 65;
            string value = ruleVariantId.ToLowerInvariant();
            if (value.Contains("9_6") || value.Contains("9/6")) return 96;
            if (value.Contains("8_5") || value.Contains("8/5")) return 85;
            return 65;
        }

        /// <summary>Gross payout per unit bet for a category on the given table.</summary>
        public static int PayoutMultiplier(VideoPokerHandCategory category, string ruleVariantId)
        {
            int table = TableKind(ruleVariantId);
            switch (category)
            {
                case VideoPokerHandCategory.RoyalFlush: return 800;
                case VideoPokerHandCategory.StraightFlush: return 50;
                case VideoPokerHandCategory.FourOfAKind: return 25;
                case VideoPokerHandCategory.FullHouse: return table == 96 ? 9 : table == 85 ? 8 : 6;
                case VideoPokerHandCategory.Flush: return table == 96 ? 6 : 5;
                case VideoPokerHandCategory.Straight: return 4;
                case VideoPokerHandCategory.ThreeOfAKind: return 3;
                case VideoPokerHandCategory.TwoPair: return 2;
                case VideoPokerHandCategory.JacksOrBetter: return 1;
                default: return 0;
            }
        }

        /// <summary>Reference RTP (royal 800, near-optimal play) for a table id.</summary>
        public static float ExpectedRtp(string ruleVariantId)
        {
            int table = TableKind(ruleVariantId);
            if (table == 96) return ExpectedRtp96;
            if (table == 85) return ExpectedRtp85;
            return ExpectedRtp65;
        }

        /// <summary>Evaluates a 5-card hand. Throws for hands that are not exactly 5 cards.</summary>
        public static VideoPokerHandCategory Evaluate(IReadOnlyList<CardState> hand)
        {
            if (hand == null || hand.Count != 5)
                throw new ArgumentException("A video poker hand is exactly 5 cards.", nameof(hand));

            var counts = new int[15];
            bool flush = true;
            for (int i = 0; i < hand.Count; i++)
            {
                counts[RankValue(hand[i].Rank)]++;
                if (hand[i].Suit != hand[0].Suit) flush = false;
            }

            bool straight = IsStraight(counts);
            bool royalStraight = straight && counts[10] == 1 && counts[11] == 1 && counts[12] == 1 && counts[13] == 1 && counts[14] == 1;

            int pairs = 0, trips = 0, quads = 0, pairRankValue = 0;
            for (int v = 2; v <= 14; v++)
            {
                if (counts[v] == 4) quads++;
                else if (counts[v] == 3) trips++;
                else if (counts[v] == 2)
                {
                    pairs++;
                    pairRankValue = v;
                }
            }

            if (flush && royalStraight) return VideoPokerHandCategory.RoyalFlush;
            if (flush && straight) return VideoPokerHandCategory.StraightFlush;
            if (quads == 1) return VideoPokerHandCategory.FourOfAKind;
            if (trips == 1 && pairs == 1) return VideoPokerHandCategory.FullHouse;
            if (flush) return VideoPokerHandCategory.Flush;
            if (straight) return VideoPokerHandCategory.Straight;
            if (trips == 1) return VideoPokerHandCategory.ThreeOfAKind;
            if (pairs == 2) return VideoPokerHandCategory.TwoPair;
            if (pairs == 1 && pairRankValue >= 11) return VideoPokerHandCategory.JacksOrBetter;
            return VideoPokerHandCategory.Nothing;
        }

        private static bool IsStraight(int[] countsByValue)
        {
            // Wheel: A-2-3-4-5.
            if (countsByValue[14] == 1 && countsByValue[5] == 1 && countsByValue[4] == 1
                && countsByValue[3] == 1 && countsByValue[2] == 1)
                return true;
            for (int low = 2; low <= 10; low++)
            {
                bool run = true;
                for (int v = low; v < low + 5; v++)
                {
                    if (countsByValue[v] != 1) { run = false; break; }
                }
                if (run) return true;
            }
            return false;
        }

        /// <summary>End-reason code for a resolved category.</summary>
        public static string EndReasonFor(VideoPokerHandCategory category)
        {
            switch (category)
            {
                case VideoPokerHandCategory.RoyalFlush: return MiniGameEndReasonCodes.VideoPokerRoyalFlush;
                case VideoPokerHandCategory.StraightFlush: return MiniGameEndReasonCodes.VideoPokerStraightFlush;
                case VideoPokerHandCategory.FourOfAKind: return MiniGameEndReasonCodes.VideoPokerFourOfAKind;
                case VideoPokerHandCategory.FullHouse: return MiniGameEndReasonCodes.VideoPokerFullHouse;
                case VideoPokerHandCategory.Flush: return MiniGameEndReasonCodes.VideoPokerFlush;
                case VideoPokerHandCategory.Straight: return MiniGameEndReasonCodes.VideoPokerStraight;
                case VideoPokerHandCategory.ThreeOfAKind: return MiniGameEndReasonCodes.VideoPokerThreeOfAKind;
                case VideoPokerHandCategory.TwoPair: return MiniGameEndReasonCodes.VideoPokerTwoPair;
                case VideoPokerHandCategory.JacksOrBetter: return MiniGameEndReasonCodes.VideoPokerJacksOrBetter;
                default: return MiniGameEndReasonCodes.VideoPokerNothing;
            }
        }
    }

    /// <summary>
    /// Near-optimal Jacks-or-better hold strategy mirroring the BALANCE §10.9 priority list:
    /// pat hand &gt; 4 to a royal &gt; 3 aces &gt; 4 to a straight flush &gt; 3 to a royal &gt; trips &gt;
    /// 4 to a flush &gt; two pair &gt; pair of Jacks+ &gt; 3 to a straight flush &gt; open-ended straight
    /// &gt; low pair &gt; high cards (J/Q/K/A). Used by the customer bot and diagnostics, never forced
    /// on the player, who toggles holds freely.
    /// </summary>
    public static class VideoPokerStrategy
    {
        /// <summary>Returns the hold mask (length 5) the strategy plays for a dealt hand.</summary>
        public static bool[] ChooseHolds(IReadOnlyList<CardState> hand)
        {
            if (hand == null || hand.Count != 5)
                throw new ArgumentException("A video poker hand is exactly 5 cards.", nameof(hand));

            var values = new int[5];
            var counts = new int[15];
            for (int i = 0; i < 5; i++)
            {
                values[i] = VideoPokerMath.RankValue(hand[i].Rank);
                counts[values[i]]++;
            }

            // 1. Pat hand: made straights/flushes and better stand pat. Trips, two pair and a
            // lone Jacks+ pair are draws (rules 6/8/9), not pat hands.
            var category = VideoPokerMath.Evaluate(hand);
            if (category == VideoPokerHandCategory.RoyalFlush
                || category == VideoPokerHandCategory.StraightFlush
                || category == VideoPokerHandCategory.FourOfAKind
                || category == VideoPokerHandCategory.FullHouse
                || category == VideoPokerHandCategory.Flush
                || category == VideoPokerHandCategory.Straight)
            {
                return All(true);
            }

            // 2. Four to a royal flush.
            var fourRoyal = FourToRoyal(hand, values);
            if (fourRoyal != null) return fourRoyal;

            // 3. Three aces.
            if (counts[14] == 3) return HoldWhere(values, v => v == 14);

            // 4. Four to a straight flush.
            var fourStraightFlush = FourToStraightFlush(hand, values, counts);
            if (fourStraightFlush != null) return fourStraightFlush;

            // 5. Three to a royal flush.
            var threeRoyal = ThreeToRoyal(hand, values);
            if (threeRoyal != null) return threeRoyal;

            // 6. Three of a kind.
            int tripValue = ValueWithCount(counts, 3);
            if (tripValue > 0) return HoldWhere(values, v => v == tripValue);

            // 7. Four to a flush.
            var fourFlush = FourToFlush(hand);
            if (fourFlush != null) return fourFlush;

            // 8. Two pair.
            var pairValues = ValuesWithCount(counts, 2);
            if (pairValues.Count == 2)
                return HoldWhere(values, v => v == pairValues[0] || v == pairValues[1]);

            // 9. Pair of Jacks or better.
            if (pairValues.Count == 1 && pairValues[0] >= 11)
                return HoldWhere(values, v => v == pairValues[0]);

            // 10. Three to a straight flush.
            var threeStraightFlush = ThreeToStraightFlush(hand, values);
            if (threeStraightFlush != null) return threeStraightFlush;

            // 11. Open-ended straight (four consecutive distinct ranks).
            var openStraight = FourToOpenStraight(values);
            if (openStraight != null) return openStraight;

            // 12. Low pair.
            if (pairValues.Count == 1)
                return HoldWhere(values, v => v == pairValues[0]);

            // 13. High cards (J/Q/K/A).
            var high = new bool[5];
            for (int i = 0; i < 5; i++) high[i] = values[i] >= 11;
            return high;
        }

        private static bool[] All(bool value)
        {
            return new[] { value, value, value, value, value };
        }

        private static bool[] HoldWhere(int[] values, Func<int, bool> predicate)
        {
            var holds = new bool[5];
            for (int i = 0; i < 5; i++) holds[i] = predicate(values[i]);
            return holds;
        }

        private static int ValueWithCount(int[] counts, int wanted)
        {
            for (int v = 2; v <= 14; v++)
                if (counts[v] == wanted) return v;
            return 0;
        }

        private static List<int> ValuesWithCount(int[] counts, int wanted)
        {
            var result = new List<int>();
            for (int v = 2; v <= 14; v++)
                if (counts[v] == wanted) result.Add(v);
            return result;
        }

        private static bool IsRoyalRankValue(int value)
        {
            return value >= 10; // 10, J, Q, K, A(14)
        }

        private static bool[] FourToRoyal(IReadOnlyList<CardState> hand, int[] values)
        {
            for (int suit = 0; suit < 4; suit++)
            {
                int count = 0;
                var holds = new bool[5];
                for (int i = 0; i < 5; i++)
                {
                    if ((int)hand[i].Suit == suit && IsRoyalRankValue(values[i]))
                    {
                        count++;
                        holds[i] = true;
                    }
                }
                if (count == 4) return holds;
            }
            return null;
        }

        private static bool[] ThreeToRoyal(IReadOnlyList<CardState> hand, int[] values)
        {
            for (int suit = 0; suit < 4; suit++)
            {
                int count = 0;
                var holds = new bool[5];
                for (int i = 0; i < 5; i++)
                {
                    if ((int)hand[i].Suit == suit && IsRoyalRankValue(values[i]))
                    {
                        count++;
                        holds[i] = true;
                    }
                }
                if (count == 3) return holds;
            }
            return null;
        }

        private static bool[] FourToFlush(IReadOnlyList<CardState> hand)
        {
            for (int suit = 0; suit < 4; suit++)
            {
                int count = 0;
                var holds = new bool[5];
                for (int i = 0; i < 5; i++)
                {
                    if ((int)hand[i].Suit == suit)
                    {
                        count++;
                        holds[i] = true;
                    }
                }
                if (count == 4) return holds;
            }
            return null;
        }

        /// <summary>Four cards of one suit whose distinct ranks fit inside some 5-card sequence (open or inside draw).</summary>
        private static bool[] FourToStraightFlush(IReadOnlyList<CardState> hand, int[] values, int[] counts)
        {
            // A pair among the four suited cards breaks the draw (needs four distinct ranks).
            for (int suit = 0; suit < 4; suit++)
            {
                var ranks = new List<int>();
                var holds = new bool[5];
                for (int i = 0; i < 5; i++)
                {
                    if ((int)hand[i].Suit != suit) continue;
                    if (ranks.Contains(values[i])) { ranks = null; break; }
                    ranks.Add(values[i]);
                    holds[i] = true;
                }
                if (ranks != null && ranks.Count == 4 && FitsStraightWindow(ranks))
                    return holds;
            }
            return null;
        }

        private static bool[] ThreeToStraightFlush(IReadOnlyList<CardState> hand, int[] values)
        {
            for (int suit = 0; suit < 4; suit++)
            {
                var ranks = new List<int>();
                var holds = new bool[5];
                for (int i = 0; i < 5; i++)
                {
                    if ((int)hand[i].Suit != suit) continue;
                    if (ranks.Contains(values[i])) { ranks = null; break; }
                    ranks.Add(values[i]);
                    holds[i] = true;
                }
                if (ranks != null && ranks.Count == 3 && FitsStraightWindow(ranks))
                    return holds;
            }
            return null;
        }

        /// <summary>Distinct ranks fit inside some 5-card sequence (span &lt;= 4), Ace low or high.</summary>
        private static bool FitsStraightWindow(List<int> ranks)
        {
            var normalized = new List<int>();
            for (int i = 0; i < ranks.Count; i++)
                normalized.Add(ranks[i] == 14 ? 1 : ranks[i]);
            normalized.Sort();
            if (normalized[normalized.Count - 1] - normalized[0] <= 4)
                return true;
            // High window using the Ace as 14 (e.g. J-Q-K-A).
            var high = new List<int>(ranks);
            high.Sort();
            return high[high.Count - 1] - high[0] <= 4;
        }

        /// <summary>Any four distinct consecutive ranks in the hand (open at both ends), Ace low or high.</summary>
        private static bool[] FourToOpenStraight(int[] values)
        {
            var distinct = new List<int>();
            for (int i = 0; i < values.Length; i++)
                if (!distinct.Contains(values[i])) distinct.Add(values[i]);
            if (distinct.Count < 4) return null;

            // Try every 4-run contained in the distinct ranks, high Ace first, then Ace-low.
            for (int low = 2; low <= 11; low++)
            {
                if (ContainsRun(distinct, low))
                    return HoldWhere(values, v => v >= low && v <= low + 3);
            }
            var lowDistinct = new List<int>();
            for (int i = 0; i < distinct.Count; i++) lowDistinct.Add(distinct[i] == 14 ? 1 : distinct[i]);
            if (ContainsRun(lowDistinct, 1))
                return HoldWhere(values, v => v == 14 || (v >= 2 && v <= 4));
            return null;
        }

        private static bool ContainsRun(List<int> distinct, int low)
        {
            for (int v = low; v < low + 4; v++)
                if (!distinct.Contains(v)) return false;
            return true;
        }
    }

    /// <summary>
    /// Video poker session (ARCHITECTURE §5.3): deal -&gt; hold_0..hold_4 toggles -&gt; draw.
    /// The draw replaces only unheld cards; the final hand is scored on the round's paytable.
    /// TargetRtp is the table's reference RTP under near-optimal play (slider ignored).
    /// </summary>
    public class VideoPokerSession : MiniGameSessionBase
    {
        private enum Phase { NeedsDeal, HoldPhase }

        private readonly GameDefinitionData _definition;
        private readonly IList<CardState> _riggedDrawOrder;
        private List<CardState> _remaining = new List<CardState>();
        private readonly List<CardState> _hand = new List<CardState>();
        private readonly bool[] _held = new bool[5];
        private Phase _phase = Phase.NeedsDeal;

        /// <param name="definition">Game definition; the paytable comes from the variant id.</param>
        /// <param name="riggedDrawOrder">
        /// Optional deterministic card order for tests/host demos (same pattern as HiLoSession):
        /// the first 5 entries are dealt, later entries replace discarded cards in order.
        /// </param>
        public VideoPokerSession(GameDefinitionData definition = null, IList<CardState> riggedDrawOrder = null)
            : base(GameKind.VideoPoker)
        {
            _definition = definition;
            _riggedDrawOrder = riggedDrawOrder;
        }

        /// <summary>Current hand (dealt cards before draw, final cards after). Empty before deal.</summary>
        public IReadOnlyList<CardState> CurrentHand => _hand;

        /// <summary>Hold toggles for the 5 positions (false before deal).</summary>
        public IReadOnlyList<bool> HeldCards => _held;

        /// <summary>True between deal and draw.</summary>
        public bool IsHoldPhase => _phase == Phase.HoldPhase && State == MiniGameSessionState.AwaitingAction;

        /// <summary>Final hand category after draw; null before the round resolves.</summary>
        public VideoPokerHandCategory? FinalCategory { get; private set; }

        public override IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                if (State != MiniGameSessionState.AwaitingAction) return new List<MiniGameActionDefinition>();
                if (_phase == Phase.NeedsDeal)
                {
                    return new List<MiniGameActionDefinition>
                    {
                        ActionDef(MiniGameActionIds.Deal, "Deal")
                    };
                }
                var actions = new List<MiniGameActionDefinition>(6);
                for (int i = 0; i < 5; i++)
                    actions.Add(ActionDef(MiniGameActionIds.HoldActionId(i), (_held[i] ? "Release" : "Hold") + " Card " + (i + 1)));
                actions.Add(ActionDef(MiniGameActionIds.Draw, "Draw"));
                return actions;
            }
        }

        protected override void OnStartRound(int bet, string ruleVariantId, float targetRtp)
        {
            RuleVariantId = string.IsNullOrEmpty(ruleVariantId) ? DefaultVariantId() : ruleVariantId;
            TargetRtp = VideoPokerMath.ExpectedRtp(RuleVariantId);
            _phase = Phase.NeedsDeal;
            FinalCategory = null;
            _hand.Clear();
            for (int i = 0; i < _held.Length; i++) _held[i] = false;
            _remaining = _riggedDrawOrder != null
                ? new List<CardState>(_riggedDrawOrder)
                : HiLoMath.BuildDeck();
            State = MiniGameSessionState.AwaitingAction;
        }

        private string DefaultVariantId()
        {
            var def = _definition ?? MiniGameDefaults.VideoPoker();
            return def.RuleVariants != null && def.RuleVariants.Count > 0
                ? def.RuleVariants[0].Id
                : MiniGameVariantIds.VideoPoker65;
        }

        protected override void OnAct(MiniGameAction action)
        {
            EnsureActionEnabled(action);

            if (action.ActionId == MiniGameActionIds.Deal)
            {
                _hand.Clear();
                for (int i = 0; i < 5; i++) _hand.Add(DrawNext());
                _phase = Phase.HoldPhase;
                return;
            }

            if (action.ActionId.StartsWith(MiniGameActionIds.HoldPrefix, StringComparison.Ordinal))
            {
                int index;
                if (!int.TryParse(action.ActionId.Substring(MiniGameActionIds.HoldPrefix.Length), out index)
                    || index < 0 || index > 4)
                    throw new ArgumentException("Hold action must be hold_0..hold_4, got '" + action.ActionId + "'.", nameof(action));
                _held[index] = !_held[index];
                return;
            }

            // draw
            for (int i = 0; i < 5; i++)
            {
                if (!_held[i]) _hand[i] = DrawNext();
            }

            var category = VideoPokerMath.Evaluate(_hand);
            FinalCategory = category;
            int multiplier = VideoPokerMath.PayoutMultiplier(category, RuleVariantId);
            int gross = Bet * multiplier;
            string endReason = VideoPokerMath.EndReasonFor(category);
            if (gross <= 0)
                Resolve(MiniGameOutcome.Lost, 0, endReason);
            else if (gross == Bet)
                Resolve(MiniGameOutcome.Pushed, gross, endReason);
            else
                Resolve(MiniGameOutcome.Won, gross, endReason);
        }

        public override int GetCashOutAmount()
        {
            return 0;
        }

        private CardState DrawNext()
        {
            if (_riggedDrawOrder != null)
            {
                if (_remaining.Count == 0)
                    throw new InvalidOperationException("Rigged video poker draw order exhausted.");
                var rigged = _remaining[0];
                _remaining.RemoveAt(0);
                return rigged;
            }

            int index = Rng.NextInt(0, _remaining.Count);
            var card = _remaining[index];
            _remaining.RemoveAt(index);
            return card;
        }
    }
}
