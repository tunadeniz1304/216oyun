using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>Shared contract behaviour for WP3 sessions: round lifecycle, invalid-action handling, result building.</summary>
    public abstract class MiniGameSessionBase : IMiniGameSession
    {
        protected IGameRandom Rng;

        protected MiniGameSessionBase(GameKind kind)
        {
            Kind = kind;
        }

        public GameKind Kind { get; }

        public MiniGameSessionState State { get; protected set; }

        /// <summary>
        /// Stake of the round. Blackjack updates this to the doubled stake after double_down,
        /// so <c>Result.Bet</c> is always the total amount wagered and NetProfit = GrossPayout - Bet holds.
        /// A host that collects money up-front must collect the second stake when double_down is chosen.
        /// </summary>
        public int Bet { get; protected set; }

        public string RuleVariantId { get; protected set; } = "";

        /// <summary>Effective RTP used by the round (slot: clamped slider value; table games: variant RTP, see summaries).</summary>
        public float TargetRtp { get; protected set; }

        /// <summary>Cash-out multiplier. Only Hi-Lo has a meaningful value; the other WP3 games report 1.</summary>
        public virtual float CurrentMultiplier => 1f;

        /// <summary>Null until the round is resolved.</summary>
        public MiniGameRoundResult Result { get; protected set; }

        public abstract IReadOnlyList<MiniGameActionDefinition> AvailableActions { get; }

        public void StartRound(int bet, string ruleVariantId, float targetRtp, IGameRandom rng)
        {
            if (bet <= 0) throw new ArgumentOutOfRangeException(nameof(bet), "Bet must be positive.");
            if (rng == null) throw new ArgumentNullException(nameof(rng));

            Rng = rng;
            Bet = bet;
            RuleVariantId = ruleVariantId ?? "";
            Result = null;
            State = MiniGameSessionState.NotStarted;
            OnStartRound(bet, RuleVariantId, targetRtp);
        }

        protected abstract void OnStartRound(int bet, string ruleVariantId, float targetRtp);

        /// <summary>
        /// Applies one action. Returns the round result once resolved, otherwise null (round continues).
        /// Throws <see cref="InvalidOperationException"/> for actions outside the current state / not enabled,
        /// and <see cref="ArgumentException"/> for malformed action payloads (e.g. unknown roulette bet).
        /// </summary>
        public MiniGameRoundResult Act(MiniGameAction action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (State == MiniGameSessionState.NotStarted)
                throw new InvalidOperationException("Round has not been started. Call StartRound first.");
            if (State == MiniGameSessionState.Resolved)
                throw new InvalidOperationException("Round is already resolved.");

            OnAct(action);
            return Result;
        }

        protected abstract void OnAct(MiniGameAction action);

        /// <summary>WP3 games are not time-based; Tick is a no-op (Crash in a later wave overrides this).</summary>
        public virtual void Tick(float deltaSeconds)
        {
        }

        /// <summary>Brut payout if cashing out now. Only Hi-Lo supports cash-out; other games override to 0.</summary>
        public virtual int GetCashOutAmount()
        {
            return State == MiniGameSessionState.AwaitingAction
                ? MiniGameHelpers.RoundGross(Bet * (double)CurrentMultiplier)
                : 0;
        }

        protected MiniGameRoundResult Resolve(MiniGameOutcome outcome, int grossPayout, string endReasonCode)
        {
            grossPayout = Math.Max(0, grossPayout);
            Result = new MiniGameRoundResult
            {
                Kind = Kind,
                Bet = Bet,
                GrossPayout = grossPayout,
                NetProfit = grossPayout - Bet,
                Outcome = outcome,
                FinalMultiplier = Bet > 0 ? grossPayout / (float)Bet : 0f,
                EndReasonCode = endReasonCode ?? ""
            };
            State = MiniGameSessionState.Resolved;
            return Result;
        }

        protected static MiniGameActionDefinition ActionDef(string actionId, string labelEn, bool enabled = true, bool requiresKeyboard = false)
        {
            return new MiniGameActionDefinition
            {
                ActionId = actionId,
                LabelEn = labelEn,
                Enabled = enabled,
                RequiresKeyboard = requiresKeyboard
            };
        }

        /// <summary>Throws unless the action is currently listed and enabled. Call at the top of OnAct.</summary>
        protected void EnsureActionEnabled(MiniGameAction action)
        {
            var actions = AvailableActions;
            for (int i = 0; i < actions.Count; i++)
            {
                if (actions[i].ActionId == action.ActionId && actions[i].Enabled)
                    return;
            }
            throw new InvalidOperationException(
                "Action '" + action.ActionId + "' is not available in state " + State + " for " + Kind + ".");
        }
    }

    /// <summary>Small shared helpers for WP3 logic (no UnityEngine).</summary>
    public static class MiniGameHelpers
    {
        /// <summary>Rounds a gross payout to whole dollars, halves away from zero. Callers use bets that divide evenly in tests.</summary>
        public static int RoundGross(double value)
        {
            if (value <= 0) return 0;
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        public static float Clamp01(float value)
        {
            if (float.IsNaN(value)) return 0f;
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        /// <summary>Ev avantajı kırpması: negatif kenara izin verir (D-28 sokak Hi-Lo
        /// varyantı −%5 ile oyuncuya hafif pozitif EV verir); venue varyantları ≥ 0 olduğu
        /// için mekân ekonomisi değişmez. Alt sınır −%50, üst sınır %100.</summary>
        public static float ClampHouseEdge(float value)
        {
            if (float.IsNaN(value)) return 0f;
            if (value < -0.5f) return -0.5f;
            if (value > 1f) return 1f;
            return value;
        }

        /// <summary>Finds a rule variant in a definition (null when absent). Read-only use.</summary>
        public static RuleVariantData FindVariant(GameDefinitionData definition, string variantId)
        {
            if (definition == null || definition.RuleVariants == null || string.IsNullOrEmpty(variantId)) return null;
            for (int i = 0; i < definition.RuleVariants.Count; i++)
            {
                if (definition.RuleVariants[i] != null && definition.RuleVariants[i].Id == variantId)
                    return definition.RuleVariants[i];
            }
            return null;
        }

        /// <summary>Variant from the supplied definition, falling back to the built-in default definition for the kind.</summary>
        public static RuleVariantData ResolveVariant(GameDefinitionData definition, GameDefinitionData defaultDefinition, string variantId, string fallbackVariantId)
        {
            var found = FindVariant(definition, variantId);
            if (found != null) return found;
            found = FindVariant(defaultDefinition, variantId);
            if (found != null) return found;
            found = FindVariant(definition, fallbackVariantId);
            if (found != null) return found;
            return FindVariant(defaultDefinition, fallbackVariantId);
        }
    }
}
