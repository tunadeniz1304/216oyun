using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Pure venue craps-table maths (BALANCE §10.2). Two dice: the player guesses under 7 or over 7;
    /// a correct guess pays 2.00 gross. On 7 the variant decides: the house wins (RTP 30/36 = 83.33%)
    /// or half the stake is refunded (RTP 33/36 = 91.67%). The venue default is the half-refund table.
    /// The street game (WP9 StreetCrapsSession) shares this core; the venue session follows the WP3
    /// session-base contract (invalid actions throw) and reports TargetRtp from the variant.
    /// </summary>
    public static class CrapsMath
    {
        public const string GuessUnder = "under_7";
        public const string GuessOver = "over_7";

        /// <summary>House edge of a craps variant id (unknown ids fall back to the venue default half-refund).</summary>
        public static float HouseEdgeForVariant(string ruleVariantId)
        {
            return ruleVariantId == MiniGameVariantIds.CrapsSevenHouseWins ? 1f / 6f : 1f / 12f;
        }

        public static float ExpectedRtpForVariant(string ruleVariantId)
        {
            return 1f - HouseEdgeForVariant(ruleVariantId);
        }

        /// <summary>Number of two-dice outcomes (out of 36) with the given sum (2..12).</summary>
        public static int OutcomesForSum(int sum)
        {
            if (sum < 2 || sum > 12) return 0;
            return 6 - Math.Abs(7 - sum);
        }
    }

    /// <summary>
    /// Venue craps session (ARCHITECTURE §5.3): one roll action with StringValue under_7 / over_7.
    /// Dice are drawn at StartRound so the host can show them after the roll.
    /// </summary>
    public class CrapsTableSession : MiniGameSessionBase
    {
        private readonly GameDefinitionData _definition;
        private float _houseEdge = 1f / 12f;
        private bool _sevenHalfRefund = true;

        public CrapsTableSession(GameDefinitionData definition = null) : base(GameKind.StreetCraps)
        {
            _definition = definition;
        }

        public int Die1 { get; private set; } = -1;

        public int Die2 { get; private set; } = -1;

        public int LastSum { get; private set; } = -1;

        public float HouseEdge => _houseEdge;

        public bool SevenHalfRefund => _sevenHalfRefund;

        public override IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                if (State != MiniGameSessionState.AwaitingAction) return new List<MiniGameActionDefinition>();
                return new List<MiniGameActionDefinition>
                {
                    ActionDef(MiniGameActionIds.Roll, "Roll")
                };
            }
        }

        protected override void OnStartRound(int bet, string ruleVariantId, float targetRtp)
        {
            _sevenHalfRefund = ResolveVariantId(ruleVariantId) == MiniGameVariantIds.CrapsSevenHalfRefund;
            var variant = MiniGameHelpers.ResolveVariant(
                _definition, MiniGameDefaults.CrapsTable(), RuleVariantIdOnStart(ruleVariantId),
                MiniGameVariantIds.CrapsSevenHalfRefund);
            _houseEdge = variant != null
                ? MiniGameHelpers.Clamp01(variant.HouseEdge)
                : CrapsMath.HouseEdgeForVariant(ResolveVariantId(ruleVariantId));
            TargetRtp = 1f - _houseEdge;

            Die1 = Rng.NextInt(1, 7);
            Die2 = Rng.NextInt(1, 7);
            LastSum = Die1 + Die2;
            State = MiniGameSessionState.AwaitingAction;
        }

        private string RuleVariantIdOnStart(string ruleVariantId)
        {
            return ResolveVariantId(ruleVariantId);
        }

        private string ResolveVariantId(string ruleVariantId)
        {
            if (ruleVariantId == MiniGameVariantIds.CrapsSevenHouseWins
                || ruleVariantId == MiniGameVariantIds.CrapsSevenHalfRefund)
                return ruleVariantId;
            var def = _definition ?? MiniGameDefaults.CrapsTable();
            if (def.RuleVariants != null && def.RuleVariants.Count > 0
                && !string.IsNullOrEmpty(def.RuleVariants[0].Id))
                return def.RuleVariants[0].Id;
            return MiniGameVariantIds.CrapsSevenHalfRefund;
        }

        protected override void OnAct(MiniGameAction action)
        {
            EnsureActionEnabled(action);

            string guess = action.StringValue;
            if (guess != CrapsMath.GuessUnder && guess != CrapsMath.GuessOver)
                throw new ArgumentException(
                    "Craps roll StringValue must be '" + CrapsMath.GuessUnder + "' or '" + CrapsMath.GuessOver
                    + "', got '" + (guess ?? "") + "'.", nameof(action));

            if (LastSum == 7)
            {
                if (_sevenHalfRefund)
                {
                    // Matches the street core (StreetCrapsSession): integer half of the stake is returned.
                    Resolve(MiniGameOutcome.Pushed, Bet / 2, MiniGameEndReasonCodes.CrapsSevenHalfRefund);
                }
                else
                {
                    Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.CrapsSevenHouse);
                }
                return;
            }

            bool won = (guess == CrapsMath.GuessUnder && LastSum < 7)
                || (guess == CrapsMath.GuessOver && LastSum > 7);
            if (won)
            {
                Resolve(MiniGameOutcome.Won, Bet * 2,
                    guess == CrapsMath.GuessUnder ? MiniGameEndReasonCodes.CrapsUnderWin : MiniGameEndReasonCodes.CrapsOverWin);
            }
            else
            {
                Resolve(MiniGameOutcome.Lost, 0, MiniGameEndReasonCodes.CrapsLose);
            }
        }

        public override int GetCashOutAmount()
        {
            return 0;
        }
    }
}
