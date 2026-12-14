using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    // Street Craps / barbut (saf oturum, ARCHITECTURE §5.3): tek adım "roll",
    // StringValue "under_7"/"over_7". 7'de ev kazanır (%16,7) ya da yarısı iade (%8,3).
    // Zarlar StartRound'da çekilir; mekân zar masası aynı çekirdeği kullanır.
    public class StreetCrapsSession : IMiniGameSession
    {
        public const string ActionRoll = "roll";
        public const string GuessUnder = "under_7";
        public const string GuessOver = "over_7";
        public const string VariantSevenHouseWins = "seven_house_wins";
        public const string VariantSevenHalfRefund = "seven_half_refund";

        private readonly GameDefinitionData _definition;
        private IGameRandom _rng;

        public GameKind Kind { get { return GameKind.StreetCraps; } }
        public MiniGameSessionState State { get; private set; }
        public int Bet { get; private set; }
        public string RuleVariantId { get; private set; }
        public float TargetRtp { get; private set; }
        public float CurrentMultiplier { get; private set; }
        public MiniGameRoundResult Result { get; private set; }
        public int Die1 { get; private set; }
        public int Die2 { get; private set; }
        public int LastSum { get; private set; }

        public StreetCrapsSession(GameDefinitionData definition)
        {
            _definition = definition;
            State = MiniGameSessionState.NotStarted;
            RuleVariantId = "";
            Die1 = -1; Die2 = -1; LastSum = -1;
        }

        public void StartRound(int bet, string ruleVariantId, float targetRtp, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            _rng = rng;
            Bet = bet;
            RuleVariantId = string.IsNullOrEmpty(ruleVariantId) ? VariantSevenHouseWins : ruleVariantId;
            TargetRtp = targetRtp;
            CurrentMultiplier = 0f;
            Result = null;
            Die1 = rng.NextInt(1, 7);
            Die2 = rng.NextInt(1, 7);
            LastSum = Die1 + Die2;
            State = MiniGameSessionState.AwaitingAction;
        }

        public IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                var def = new MiniGameActionDefinition();
                def.ActionId = ActionRoll;
                def.LabelEn = "Roll";
                def.Enabled = State == MiniGameSessionState.AwaitingAction;
                def.RequiresKeyboard = false;
                return new List<MiniGameActionDefinition> { def };
            }
        }

        public MiniGameRoundResult Act(MiniGameAction action)
        {
            if (State != MiniGameSessionState.AwaitingAction || action == null) return null;
            if (action.ActionId != ActionRoll) return null;
            if (action.StringValue != GuessUnder && action.StringValue != GuessOver) return null;

            var result = new MiniGameRoundResult();
            result.Kind = Kind;
            result.Bet = Bet;
            bool sevenHalf = RuleVariantId == VariantSevenHalfRefund;
            if (LastSum == 7)
            {
                if (sevenHalf)
                {
                    result.GrossPayout = Bet / 2;
                    result.Outcome = MiniGameOutcome.Pushed;
                    result.EndReasonCode = "craps_seven_half_refund";
                }
                else
                {
                    result.GrossPayout = 0;
                    result.Outcome = MiniGameOutcome.Lost;
                    result.EndReasonCode = "craps_seven_house";
                }
            }
            else
            {
                bool won = (action.StringValue == GuessUnder && LastSum < 7)
                        || (action.StringValue == GuessOver && LastSum > 7);
                if (won)
                {
                    result.GrossPayout = Bet * 2;
                    result.Outcome = MiniGameOutcome.Won;
                    result.EndReasonCode = action.StringValue == GuessUnder ? "craps_under_win" : "craps_over_win";
                }
                else
                {
                    result.GrossPayout = 0;
                    result.Outcome = MiniGameOutcome.Lost;
                    result.EndReasonCode = "craps_lost";
                }
            }
            result.NetProfit = result.GrossPayout - Bet;
            result.FinalMultiplier = Bet > 0 ? result.GrossPayout / (float)Bet : 0f;
            CurrentMultiplier = result.FinalMultiplier;
            Result = result;
            State = MiniGameSessionState.Resolved;
            return result;
        }

        public void Tick(float deltaSeconds) { }
        public int GetCashOutAmount() { return 0; }

        public float GetHouseEdgeForVariant(string variantId)
        {
            RuleVariantData variant = FindVariant(variantId);
            if (variant != null) return variant.HouseEdge;
            return variantId == VariantSevenHalfRefund ? 1f / 12f : 1f / 6f;
        }

        private RuleVariantData FindVariant(string variantId)
        {
            if (_definition == null || _definition.RuleVariants == null) return null;
            foreach (RuleVariantData v in _definition.RuleVariants)
                if (v.Id == variantId) return v;
            return null;
        }
    }
}
