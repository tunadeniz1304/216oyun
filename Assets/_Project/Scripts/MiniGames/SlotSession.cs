using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Pure slot maths. Three independent reels share the symbol weights from the game definition;
    /// three of a kind pays the symbol's gross PayoutMultiplier (stake included), anything else pays 0.
    /// RTP slider: payouts are scaled by targetRtp / baseRtp, where
    /// baseRtp = sum((weight/totalWeight)^3 * payout). The theoretical RTP therefore equals the
    /// (clamped) slider value exactly for any symbol table. ARCHITECTURE §5.3 describes the slider as
    /// scaling weights; payout scaling is used here because it hits any target in range for any table
    /// (weight-only scaling cannot reach low targets unless a zero-payout symbol exists). See PR notes.
    /// </summary>
    public static class SlotMath
    {
        public const float HardMinRtp = 0.85f;
        public const float HardMaxRtp = 0.97f;

        /// <summary>Clamps a slider value into the definition range (or the 0.85-0.97 WP3 range when unset/invalid).</summary>
        public static float ClampTargetRtp(GameDefinitionData definition, float targetRtp)
        {
            float min = definition != null ? definition.MinRtp : HardMinRtp;
            float max = definition != null ? definition.MaxRtp : HardMaxRtp;
            float fallback = definition != null ? definition.DefaultRtp : 0.92f;
            if (min <= 0f || max <= min || min >= 1f || max > 1f)
            {
                min = HardMinRtp;
                max = HardMaxRtp;
            }
            if (targetRtp <= 0f || float.IsNaN(targetRtp)) targetRtp = fallback;
            if (targetRtp < min) return min;
            if (targetRtp > max) return max;
            return targetRtp;
        }

        public static float TotalWeight(IReadOnlyList<SlotSymbolData> symbols)
        {
            float total = 0f;
            if (symbols == null) return 0f;
            for (int i = 0; i < symbols.Count; i++)
                if (symbols[i].Weight > 0) total += symbols[i].Weight;
            return total;
        }

        /// <summary>Theoretical RTP of the unscaled paytable: sum(p_i^3 * payout_i).</summary>
        public static float BaseRtp(IReadOnlyList<SlotSymbolData> symbols)
        {
            float totalWeight = TotalWeight(symbols);
            if (totalWeight <= 0f || symbols == null) return 0f;
            double rtp = 0;
            for (int i = 0; i < symbols.Count; i++)
            {
                if (symbols[i].Weight <= 0) continue;
                double p = symbols[i].Weight / (double)totalWeight;
                rtp += p * p * p * Math.Max(0f, symbols[i].PayoutMultiplier);
            }
            return (float)rtp;
        }

        /// <summary>Multiplier applied to every three-of-a-kind payout so theoretical RTP equals the target.</summary>
        public static float PayoutScale(IReadOnlyList<SlotSymbolData> symbols, float targetRtp)
        {
            float baseRtp = BaseRtp(symbols);
            return baseRtp > 0f ? targetRtp / baseRtp : 0f;
        }

        /// <summary>Exact theoretical RTP for a slider value (clamped against the definition).</summary>
        public static float TheoreticalRtp(GameDefinitionData definition, IReadOnlyList<SlotSymbolData> symbols, float targetRtp)
        {
            float clamped = ClampTargetRtp(definition, targetRtp);
            return PayoutScale(symbols, clamped) * BaseRtp(symbols);
        }

        /// <summary>Picks a symbol index from a roll in [0,1) using the weights. Roll &gt;= 1 picks the last symbol.</summary>
        public static int PickSymbolIndex(IReadOnlyList<SlotSymbolData> symbols, float roll)
        {
            float total = TotalWeight(symbols);
            if (total <= 0f || symbols == null || symbols.Count == 0)
                throw new InvalidOperationException("Slot symbol table is empty.");
            float cursor = roll * total;
            if (float.IsNaN(cursor) || cursor < 0f) cursor = 0f;
            for (int i = 0; i < symbols.Count; i++)
            {
                if (symbols[i].Weight <= 0) continue;
                cursor -= symbols[i].Weight;
                if (cursor < 0f) return i;
            }
            // roll == 1 (or float error at the top edge): last weighted symbol
            for (int i = symbols.Count - 1; i >= 0; i--)
                if (symbols[i].Weight > 0) return i;
            return 0;
        }
    }

    /// <summary>Slot session (ARCHITECTURE §5.3): a single spin action per round.</summary>
    public class SlotSession : MiniGameSessionBase
    {
        private readonly GameDefinitionData _definition;
        private float _payoutScale;
        private readonly List<string> _reels = new List<string>();

        public SlotSession(GameDefinitionData definition = null) : base(GameKind.Slot)
        {
            _definition = definition;
        }

        /// <summary>Effective symbol table (definition symbols, or the WP3 defaults when the table is empty).</summary>
        public IReadOnlyList<SlotSymbolData> Symbols
        {
            get
            {
                if (_definition != null && _definition.SlotSymbols != null && _definition.SlotSymbols.Count > 0)
                    return _definition.SlotSymbols;
                return MiniGameDefaults.Slot().SlotSymbols;
            }
        }

        /// <summary>Symbol ids of the last spin (3 entries), empty before spinning.</summary>
        public IReadOnlyList<string> ReelSymbolIds => _reels;

        /// <summary>Paytable scale applied this round so theoretical RTP equals TargetRtp.</summary>
        public float PayoutScale => _payoutScale;

        public override IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                if (State != MiniGameSessionState.AwaitingAction) return new List<MiniGameActionDefinition>();
                return new List<MiniGameActionDefinition> { ActionDef(MiniGameActionIds.Spin, "Spin") };
            }
        }

        protected override void OnStartRound(int bet, string ruleVariantId, float targetRtp)
        {
            var symbols = Symbols;
            TargetRtp = SlotMath.ClampTargetRtp(_definition ?? MiniGameDefaults.Slot(), targetRtp);
            _payoutScale = SlotMath.PayoutScale(symbols, TargetRtp);
            _reels.Clear();
            State = MiniGameSessionState.AwaitingAction;
        }

        protected override void OnAct(MiniGameAction action)
        {
            EnsureActionEnabled(action);
            var symbols = Symbols;

            int first = SlotMath.PickSymbolIndex(symbols, Rng.NextFloat());
            int second = SlotMath.PickSymbolIndex(symbols, Rng.NextFloat());
            int third = SlotMath.PickSymbolIndex(symbols, Rng.NextFloat());
            _reels.Clear();
            _reels.Add(symbols[first].SymbolId);
            _reels.Add(symbols[second].SymbolId);
            _reels.Add(symbols[third].SymbolId);

            if (first == second && second == third && symbols[first].PayoutMultiplier > 0f)
            {
                double grossValue = Bet * (double)symbols[first].PayoutMultiplier * _payoutScale;
                int gross = MiniGameHelpers.RoundGross(grossValue);
                Resolve(gross > 0 ? MiniGameOutcome.Won : MiniGameOutcome.Lost, gross,
                    gross > 0 ? MiniGameEndReasonCodes.ThreeOfAKind : MiniGameEndReasonCodes.NoMatch);
            }
            else
            {
                Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.NoMatch);
            }
        }

        public override int GetCashOutAmount()
        {
            return 0;
        }
    }
}
