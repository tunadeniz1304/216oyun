using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>Probabilities and fair payout factors for one Hi-Lo guess, computed from the cards still in the deck.</summary>
    public struct HiLoProbabilities
    {
        public float PHigh;
        public float PLow;
        public float PTie;
        /// <summary>Multiplier factor applied to the running pot after a correct "higher" guess.</summary>
        public float FactorHigh;
        /// <summary>Multiplier factor applied to the running pot after a correct "lower" guess.</summary>
        public float FactorLow;
        public int RemainingCards;
    }

    /// <summary>
    /// Pure Hi-Lo maths. Ranks are 1..13 with Ace = 1 (low), Jack = 11, Queen = 12, King = 13.
    /// This matches MASTER.md: on a shown 7, higher and lower are both 24/51 = 47.1%;
    /// on a shown 3, higher is 40/51 = 78.4% and lower is 8/51 = 15.7%.
    /// Cards are drawn without replacement from a single 52-card deck.
    /// </summary>
    public static class HiLoMath
    {
        // BAL18-01: sokak Hi-Lo'su en fazla 2 adım oynanır (2. doğru tahminde zorunlu
        // Cash Out). 2 adımlık toplam RTP hedefi %105'tir; adım kenarı bu yüzden
        // (1 - e)^2 = 1,05 olacak şekilde kalibre edilir: e = 1 - sqrt(1,05) ≈ -0,0247
        // (tek adımda RTP ≈ %102,47, iki adımda tam %105). Böylece eski sınırsız
        // zincirdeki (1,05)^k büyümesi (k=3 → %116) ortadan kalkar.
        public const int StreetStandardMaxCorrectGuesses = 2;
        public const float StreetStandardTargetRtp = 1.05f;
        public static readonly float StreetStandardStepHouseEdge =
            1f - (float)System.Math.Sqrt(StreetStandardTargetRtp);

        /// <summary>Counts remaining cards per rank. <paramref name="rankCounts"/> is indexed 1..13 (index 0 unused).</summary>
        public static int CountCards(int[] rankCounts)
        {
            int total = 0;
            for (int rank = 1; rank <= 13; rank++) total += rankCounts[rank];
            return total;
        }

        public static void CountRemaining(IEnumerable<CardState> cards, int[] rankCounts)
        {
            for (int i = 0; i < rankCounts.Length; i++) rankCounts[i] = 0;
            foreach (var card in cards)
            {
                if (card.Rank >= 1 && card.Rank <= 13) rankCounts[card.Rank]++;
            }
        }

        /// <summary>
        /// Payout factor for a correct guess: payment = (1 - houseEdge) / winProbability (MASTER.md).
        /// Tie-loses variant: a tie pays 0, so factor = (1 - HE) / pSide.
        /// Tie-refund variant: a tie returns only the original stake (the accumulated multiplier is
        /// lost, per ARCHITECTURE §5.3 "the tie ends the hand"), so with current pot multiplier M
        /// (stake = pot / M) EV = pSide * factor + pTie / M = (1 - HE) gives
        /// factor = ((1 - HE) - pTie / M) / pSide — at M = 1 this is the BALANCE §10.1 formula.
        /// Keeping the /M term makes the expected return (1 - HE)^k after k chain steps (BALANCE §10.1).
        /// </summary>
        public static HiLoProbabilities Evaluate(int currentRank, int[] remainingRankCounts, float houseEdge, bool tieLoses, float currentMultiplier = 1f)
        {
            var result = new HiLoProbabilities { FactorHigh = 1f, FactorLow = 1f };
            int total = CountCards(remainingRankCounts);
            result.RemainingCards = total;
            if (total <= 0) return result;

            int higher = 0, lower = 0;
            for (int rank = 1; rank <= 13; rank++)
            {
                if (rank > currentRank) higher += remainingRankCounts[rank];
                else if (rank < currentRank) lower += remainingRankCounts[rank];
            }
            int tie = (currentRank >= 1 && currentRank <= 13) ? remainingRankCounts[currentRank] : 0;

            result.PHigh = higher / (float)total;
            result.PLow = lower / (float)total;
            result.PTie = tie / (float)total;

            float edge = MiniGameHelpers.ClampHouseEdge(houseEdge);
            float potMultiplier = currentMultiplier > 1f ? currentMultiplier : 1f;
            result.FactorHigh = FactorForSide(result.PHigh, result.PTie, edge, tieLoses, potMultiplier);
            result.FactorLow = FactorForSide(result.PLow, result.PTie, edge, tieLoses, potMultiplier);
            return result;
        }

        private static float FactorForSide(float pSide, float pTie, float houseEdge, bool tieLoses, float currentMultiplier)
        {
            if (pSide <= 0f) return 1f;
            float numerator = tieLoses ? (1f - houseEdge) : ((1f - houseEdge) - pTie / currentMultiplier);
            float factor = numerator / pSide;
            return factor > 0.01f ? factor : 0.01f;
        }

        /// <summary>Full 52-card deck in a fixed order (rank-major, then suit). Draws remove by random index.</summary>
        public static List<CardState> BuildDeck()
        {
            var deck = new List<CardState>(52);
            for (int rank = 1; rank <= 13; rank++)
                for (int suit = 0; suit < 4; suit++)
                    deck.Add(new CardState(rank, (Suit)suit));
            return deck;
        }
    }

    /// <summary>
    /// Hi-Lo session (ARCHITECTURE §5.3): shown card, guess_high / guess_low / cashout.
    /// Each correct guess multiplies the pot by the probability factor; a wrong guess loses everything;
    /// a tie ends the hand (house variant: stake lost; refund variant: original stake returned).
    /// </summary>
    public class HiLoSession : MiniGameSessionBase
    {
        private readonly GameDefinitionData _definition;
        private readonly IList<CardState> _riggedDrawOrder;
        private List<CardState> _remaining = new List<CardState>();
        private float _houseEdge = 0.05f;
        private bool _tieLoses = true;
        private float _multiplier = 1f;
        private int _maxCorrectGuesses;
        private CardState? _riggedNextCard;

        /// <param name="definition">Game definition; null or missing variants fall back to MiniGameDefaults.HiLo().</param>
        /// <param name="riggedDrawOrder">
        /// Optional deterministic card order for tests/host demos: index 0 is the first shown card,
        /// later entries are drawn in order. Probabilities are computed from the not-yet-drawn remainder.
        /// When the rigged order runs out mid-round an InvalidOperationException is thrown.
        /// </param>
        public HiLoSession(GameDefinitionData definition = null, IList<CardState> riggedDrawOrder = null)
            : base(GameKind.HiLo)
        {
            _definition = definition;
            _riggedDrawOrder = riggedDrawOrder;
        }

        /// <summary>The face-up card the player guesses against (strongly typed state, ARCHITECTURE §5.3).</summary>
        public CardState CurrentCard { get; private set; }

        public int CorrectGuesses { get; private set; }

        /// <summary>0 = sınırsız (mekân varyantları); street_standard için 2 (BAL18-01).</summary>
        public int MaxCorrectGuesses => _maxCorrectGuesses;

        public bool TieLoses => _tieLoses;

        public float HouseEdge => _houseEdge;

        public int RemainingCardCount => _remaining.Count;

        /// <summary>Sokak hilesiyle kilitlenen sıradaki kart (henüz çekilmedi); yoksa null.</summary>
        public CardState? RiggedNextCard { get { return _riggedNextCard; } }

        /// <summary>
        /// Sokak hilesi (H-05): sıradaki çekilişi mevcut kartın üstünde (veya altında)
        /// bir kartla kilitler. Destede o yönde kart yoksa değiştirmez ve false döner.
        /// Kilitleme, kartın desteden çıkarılmasıdır; aynı kart iki kez çekilemez.
        /// </summary>
        public bool TryRigNextCardTowards(bool higher)
        {
            if (State != MiniGameSessionState.AwaitingAction) return false;
            if (_riggedDrawOrder != null && _remaining.Count == 0) return false;
            EnsureRemainingForGuess();
            for (int i = 0; i < _remaining.Count; i++)
            {
                int rank = _remaining[i].Rank;
                bool fits = higher ? rank > CurrentCard.Rank : rank < CurrentCard.Rank;
                if (!fits) continue;
                _riggedNextCard = _remaining[i];
                _remaining.RemoveAt(i);
                return true;
            }
            return false;
        }

        public override float CurrentMultiplier => _multiplier;

        /// <summary>Probabilities/factors for the next guess from the shown card and the remaining deck.</summary>
        public HiLoProbabilities CurrentProbabilities
        {
            get
            {
                var counts = new int[14];
                HiLoMath.CountRemaining(_remaining, counts);
                return HiLoMath.Evaluate(CurrentCard.Rank, counts, _houseEdge, _tieLoses, _multiplier);
            }
        }

        public override IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                if (State != MiniGameSessionState.AwaitingAction) return new List<MiniGameActionDefinition>();
                // İmkânsız taraf (ör. A üstünde LOWER) hiç aksiyon olarak sunulmaz;
                // %0 / x1.00 butonu ne sokakta ne mekânda oluşur.
                bool highEnabled;
                bool lowEnabled;
                if (_riggedNextCard.HasValue)
                {
                    highEnabled = _riggedNextCard.Value.Rank > CurrentCard.Rank;
                    lowEnabled = _riggedNextCard.Value.Rank < CurrentCard.Rank;
                }
                else
                {
                    var probs = CurrentProbabilities;
                    highEnabled = probs.PHigh > 0f;
                    lowEnabled = probs.PLow > 0f;
                }
                return new List<MiniGameActionDefinition>
                {
                    ActionDef(MiniGameActionIds.GuessHigh, "Higher", enabled: highEnabled),
                    ActionDef(MiniGameActionIds.GuessLow, "Lower", enabled: lowEnabled),
                    ActionDef(MiniGameActionIds.CashOut, "Cash Out", enabled: CorrectGuesses > 0)
                };
            }
        }

        protected override void OnStartRound(int bet, string ruleVariantId, float targetRtp)
        {
            var fallback = MiniGameDefaults.HiLo();
            bool isPushVariant = ruleVariantId == MiniGameVariantIds.HiLoTiePush;
            var variant = MiniGameHelpers.ResolveVariant(_definition, fallback, ruleVariantId, MiniGameVariantIds.HiLoTieHouse);
            _houseEdge = variant != null ? MiniGameHelpers.ClampHouseEdge(variant.HouseEdge) : 0.05f;
            _tieLoses = !isPushVariant;
            // Per-guess RTP: cashing out after the first correct guess returns (1 - HE) in expectation.
            // Sokak varyantında adım kenarı 2 adımda %105 verecek şekilde kalibre edilir;
            // ikinci doğru tahminde el otomatik Cash Out ile kapanır (BAL18-01).
            TargetRtp = 1f - _houseEdge;
            _maxCorrectGuesses = ruleVariantId == MiniGameVariantIds.HiLoStreetStandard
                ? HiLoMath.StreetStandardMaxCorrectGuesses : 0;

            _multiplier = 1f;
            CorrectGuesses = 0;
            _riggedNextCard = null;
            _remaining = _riggedDrawOrder != null
                ? new List<CardState>(_riggedDrawOrder)
                : HiLoMath.BuildDeck();
            CurrentCard = DrawNext();
            State = MiniGameSessionState.AwaitingAction;
        }

        protected override void OnAct(MiniGameAction action)
        {
            EnsureActionEnabled(action);

            if (action.ActionId == MiniGameActionIds.CashOut)
            {
                int gross = MiniGameHelpers.RoundGross(Bet * (double)_multiplier);
                Resolve(MiniGameOutcome.CashedOut, gross, MiniGameEndReasonCodes.CashOut);
                return;
            }

            bool guessHigh = action.ActionId == MiniGameActionIds.GuessHigh;
            EnsureRemainingForGuess();
            var probs = CurrentProbabilities;
            var next = DrawNext();
            int comparison = next.Rank.CompareTo(CurrentCard.Rank);
            CurrentCard = next;

            if (comparison == 0)
            {
                if (_tieLoses) Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.TieHouse);
                else Resolve(MiniGameOutcome.Pushed, Bet, MiniGameEndReasonCodes.TieRefund);
                return;
            }

            bool correct = guessHigh ? comparison > 0 : comparison < 0;
            if (!correct)
            {
                Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.WrongGuess);
                return;
            }

            _multiplier *= guessHigh ? probs.FactorHigh : probs.FactorLow;
            CorrectGuesses++;
            if (_maxCorrectGuesses > 0 && CorrectGuesses >= _maxCorrectGuesses)
            {
                // BAL18-01: sokak Hi-Lo'su 2 adım tavanına ulaştı; zorunlu Cash Out.
                int gross = MiniGameHelpers.RoundGross(Bet * (double)_multiplier);
                Resolve(MiniGameOutcome.CashedOut, gross, MiniGameEndReasonCodes.CashOut);
                return;
            }
            // Round continues: next guess is against the newly shown card.
        }

        private void EnsureRemainingForGuess()
        {
            if (_remaining.Count > 0) return;
            if (_riggedDrawOrder != null)
                throw new InvalidOperationException("Rigged Hi-Lo draw order exhausted mid-round.");
            // Fresh shuffle excluding the shown card (only reachable on very long chains).
            _remaining = HiLoMath.BuildDeck();
            _remaining.Remove(CurrentCard);
        }

        private CardState DrawNext()
        {
            if (_riggedNextCard.HasValue)
            {
                CardState rigged = _riggedNextCard.Value;
                _riggedNextCard = null;
                return rigged;
            }
            if (_riggedDrawOrder != null)
            {
                if (_remaining.Count == 0)
                    throw new InvalidOperationException("Rigged Hi-Lo draw order exhausted.");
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
