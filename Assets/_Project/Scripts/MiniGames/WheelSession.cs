using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Pure wheel-of-fortune maths (BALANCE §10.4). The wheel has 20 equally likely slices in the
    /// built-in presets; payouts are gross returns (0 = loss, 1 = stake back, 2+ = profit).
    /// Presets: RTP 85 (0x12, 1x5, 2x2, 8x1) and RTP 90 default (0x12, 1x6, 2x1, 10x1).
    /// The RTP "slider" is discrete: it selects a preset (BALANCE §10.4), it does not scale payouts.
    /// A non-empty WheelSlices table on the game definition overrides the presets (weights honoured);
    /// its theoretical RTP is the weighted mean of the slice payouts.
    /// </summary>
    public static class WheelMath
    {
        public const float PresetRtp85 = 0.85f;
        public const float PresetRtp90 = 0.90f;
        public const int SliceCount = 20;

        /// <summary>Builds a BALANCE preset slice table (fresh list each call).</summary>
        public static List<WheelSliceData> PresetSlices(float presetRtp)
        {
            var slices = new List<WheelSliceData>(SliceCount);
            if (presetRtp <= PresetRtp85 + 0.001f)
            {
                AddSlices(slices, "0", 0f, 12, "#3a3a44");
                AddSlices(slices, "1", 1f, 5, "#d8b24a");
                AddSlices(slices, "2", 2f, 2, "#4a90d9");
                AddSlices(slices, "8", 8f, 1, "#c0392b");
            }
            else
            {
                AddSlices(slices, "0", 0f, 12, "#3a3a44");
                AddSlices(slices, "1", 1f, 6, "#d8b24a");
                AddSlices(slices, "2", 2f, 1, "#4a90d9");
                AddSlices(slices, "10", 10f, 1, "#c0392b");
            }
            return slices;
        }

        private static void AddSlices(List<WheelSliceData> slices, string label, float payout, int count, string colorHex)
        {
            for (int i = 0; i < count; i++)
            {
                slices.Add(new WheelSliceData { LabelEn = label, Weight = 1, PayoutMultiplier = payout, ColorHex = colorHex });
            }
        }

        /// <summary>
        /// Selects a preset RTP: an explicit variant id wins ("wheel_rtp85" / "wheel_rtp90"),
        /// otherwise the preset nearest the slider value (unset slider = the 90 default).
        /// </summary>
        public static float SelectPresetRtp(string ruleVariantId, float targetRtp)
        {
            if (!string.IsNullOrEmpty(ruleVariantId))
            {
                if (ruleVariantId.IndexOf("85", StringComparison.OrdinalIgnoreCase) >= 0) return PresetRtp85;
                if (ruleVariantId.IndexOf("90", StringComparison.OrdinalIgnoreCase) >= 0) return PresetRtp90;
            }
            if (targetRtp <= 0f || float.IsNaN(targetRtp)) return PresetRtp90;
            return Math.Abs(targetRtp - PresetRtp85) < Math.Abs(targetRtp - PresetRtp90) ? PresetRtp85 : PresetRtp90;
        }

        public static float TotalWeight(IReadOnlyList<WheelSliceData> slices)
        {
            float total = 0f;
            if (slices == null) return 0f;
            for (int i = 0; i < slices.Count; i++)
                if (slices[i].Weight > 0) total += slices[i].Weight;
            return total;
        }

        /// <summary>Theoretical RTP of a slice table: weighted mean payout.</summary>
        public static float BaseRtp(IReadOnlyList<WheelSliceData> slices)
        {
            float totalWeight = TotalWeight(slices);
            if (totalWeight <= 0f || slices == null) return 0f;
            double weighted = 0;
            for (int i = 0; i < slices.Count; i++)
            {
                if (slices[i].Weight <= 0) continue;
                weighted += slices[i].Weight * Math.Max(0f, slices[i].PayoutMultiplier);
            }
            return (float)(weighted / totalWeight);
        }

        /// <summary>Effective slices for a round: definition table when set, else the selected preset.</summary>
        public static IReadOnlyList<WheelSliceData> EffectiveSlices(GameDefinitionData definition, string ruleVariantId, float targetRtp, out float effectiveRtp)
        {
            if (definition != null && definition.WheelSlices != null && definition.WheelSlices.Count > 0)
            {
                effectiveRtp = BaseRtp(definition.WheelSlices);
                return definition.WheelSlices;
            }
            effectiveRtp = SelectPresetRtp(ruleVariantId, targetRtp);
            return PresetSlices(effectiveRtp);
        }

        /// <summary>Picks a slice index from a roll in [0,1) using the weights. Roll &gt;= 1 picks the last weighted slice.</summary>
        public static int PickSliceIndex(IReadOnlyList<WheelSliceData> slices, float roll)
        {
            float total = TotalWeight(slices);
            if (total <= 0f || slices == null || slices.Count == 0)
                throw new InvalidOperationException("Wheel slice table is empty.");
            float cursor = roll * total;
            if (float.IsNaN(cursor) || cursor < 0f) cursor = 0f;
            for (int i = 0; i < slices.Count; i++)
            {
                if (slices[i].Weight <= 0) continue;
                cursor -= slices[i].Weight;
                if (cursor < 0f) return i;
            }
            for (int i = slices.Count - 1; i >= 0; i--)
                if (slices[i].Weight > 0) return i;
            return 0;
        }
    }

    /// <summary>
    /// Wheel of fortune session (ARCHITECTURE §5.3): a single spin action per round.
    /// TargetRtp is the preset RTP (or the custom definition table RTP); the slider only selects the preset.
    /// </summary>
    public class WheelSession : MiniGameSessionBase
    {
        private readonly GameDefinitionData _definition;
        private IReadOnlyList<WheelSliceData> _slices = new List<WheelSliceData>();

        public WheelSession(GameDefinitionData definition = null) : base(GameKind.Wheel)
        {
            _definition = definition;
        }

        /// <summary>Effective slice table for the current/last round.</summary>
        public IReadOnlyList<WheelSliceData> Slices => _slices;

        /// <summary>Index of the last spun slice, -1 before spinning.</summary>
        public int LastSliceIndex { get; private set; } = -1;

        /// <summary>Gross payout multiplier of the last spun slice, 0 before spinning.</summary>
        public float LastMultiplier { get; private set; }

        public override IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                if (State != MiniGameSessionState.AwaitingAction) return new List<MiniGameActionDefinition>();
                return new List<MiniGameActionDefinition>
                {
                    ActionDef(MiniGameActionIds.Spin, "Spin")
                };
            }
        }

        protected override void OnStartRound(int bet, string ruleVariantId, float targetRtp)
        {
            float effectiveRtp;
            _slices = WheelMath.EffectiveSlices(_definition, ruleVariantId, targetRtp, out effectiveRtp);
            TargetRtp = effectiveRtp;
            LastSliceIndex = -1;
            LastMultiplier = 0f;
            State = MiniGameSessionState.AwaitingAction;
        }

        protected override void OnAct(MiniGameAction action)
        {
            EnsureActionEnabled(action);

            int index = WheelMath.PickSliceIndex(_slices, Rng.NextFloat());
            LastSliceIndex = index;
            float multiplier = Math.Max(0f, _slices[index].PayoutMultiplier);
            LastMultiplier = multiplier;

            int gross = MiniGameHelpers.RoundGross(Bet * (double)multiplier);
            if (gross <= 0)
                Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.WheelLose);
            else if (gross == Bet)
                Resolve(MiniGameOutcome.Pushed, gross, MiniGameEndReasonCodes.WheelRefund);
            else
                Resolve(MiniGameOutcome.Won, gross, MiniGameEndReasonCodes.WheelWin);
        }

        public override int GetCashOutAmount()
        {
            return 0;
        }
    }
}
