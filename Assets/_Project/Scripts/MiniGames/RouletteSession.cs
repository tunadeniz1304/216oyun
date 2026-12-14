using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Pure roulette maths and bet-type parsing.
    /// Bet codes accepted in <c>MiniGameAction.StringValue</c> for place_bet (case-insensitive):
    /// red, black, even, odd, low (1-18), high (19-36), dozen1..dozen3, column1..column3,
    /// straight:&lt;label&gt; where label is 0..36 or 00 (American only), plus a bare number ("7", "00") as straight shorthand.
    /// Profit odds: even-money bets 1:1, dozens/columns 2:1, straight 35:1. Gross payout = stake * (odds + 1).
    /// Zero and double-zero lose every non-straight bet, which is where the house edge comes from:
    /// European 1/37 = 2.70%, American 2/38 = 5.26% (MASTER.md / ARCHITECTURE §3.1).
    /// Pocket indices: European 0..36 = number; American 0..36 = number, 37 = "00".
    /// </summary>
    public static class RouletteMath
    {
        public const int AmericanDoubleZeroPocket = 37;

        private static readonly bool[] RedNumbers = BuildRedNumbers();

        private static bool[] BuildRedNumbers()
        {
            var reds = new bool[37];
            int[] redList = { 1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36 };
            for (int i = 0; i < redList.Length; i++) reds[redList[i]] = true;
            return reds;
        }

        public static bool IsAmericanVariant(string ruleVariantId)
        {
            return ruleVariantId != null && ruleVariantId.IndexOf("american", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static int PocketCount(bool american)
        {
            return american ? 38 : 37;
        }

        public static float HouseEdge(bool american)
        {
            return american ? 2f / 38f : 1f / 37f;
        }

        public static float ExpectedRtp(bool american)
        {
            return 1f - HouseEdge(american);
        }

        public static string PocketLabel(int pocket, bool american)
        {
            if (american && pocket == AmericanDoubleZeroPocket) return "00";
            return pocket.ToString();
        }

        public static bool IsRedNumber(int number)
        {
            return number >= 1 && number <= 36 && RedNumbers[number];
        }

        /// <summary>Normalizes and validates a bet code. Throws ArgumentException for unknown codes.</summary>
        public static string NormalizeBetType(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                throw new ArgumentException("A roulette bet type is required (e.g. 'red', 'dozen1', 'straight:7').", nameof(raw));
            string value = raw.Trim().ToLowerInvariant();

            switch (value)
            {
                case "red":
                case "black":
                case "even":
                case "odd":
                case "low":
                case "high":
                case "dozen1":
                case "dozen2":
                case "dozen3":
                case "column1":
                case "column2":
                case "column3":
                    return value;
            }

            string straightLabel = null;
            if (value.StartsWith("straight:", StringComparison.Ordinal))
                straightLabel = value.Substring("straight:".Length);
            else if (IsAllDigits(value) || value == "00")
                straightLabel = value;

            if (straightLabel != null && straightLabel.Length > 0)
            {
                if (straightLabel == "00") return "straight:00";
                int number;
                if (int.TryParse(straightLabel, out number) && number >= 0 && number <= 36)
                    return "straight:" + number.ToString();
            }

            throw new ArgumentException(
                "Unknown roulette bet type '" + raw + "'. Expected red/black/even/odd/low/high/dozen1..3/column1..3/straight:<0-36|00>.",
                nameof(raw));
        }

        private static bool IsAllDigits(string value)
        {
            if (value.Length == 0) return false;
            for (int i = 0; i < value.Length; i++)
                if (value[i] < '0' || value[i] > '9') return false;
            return true;
        }

        /// <summary>Profit odds (net) for a normalized bet type: 1, 2 or 35.</summary>
        public static int ProfitOdds(string normalizedBetType)
        {
            if (normalizedBetType.StartsWith("straight:", StringComparison.Ordinal)) return 35;
            if (normalizedBetType.StartsWith("dozen", StringComparison.Ordinal)) return 2;
            if (normalizedBetType.StartsWith("column", StringComparison.Ordinal)) return 2;
            return 1;
        }

        /// <summary>True when the bet wins on the given pocket. Zero/00 lose all non-straight bets.</summary>
        public static bool IsWinningBet(string normalizedBetType, int pocket, bool american)
        {
            bool isDoubleZero = american && pocket == AmericanDoubleZeroPocket;
            int number = isDoubleZero ? -1 : pocket;

            if (normalizedBetType == "straight:00") return isDoubleZero;
            if (normalizedBetType.StartsWith("straight:", StringComparison.Ordinal))
            {
                if (isDoubleZero) return false;
                int target = int.Parse(normalizedBetType.Substring("straight:".Length));
                return number == target;
            }

            if (number <= 0) return false; // single zero loses every outside bet

            switch (normalizedBetType)
            {
                case "red": return IsRedNumber(number);
                case "black": return !IsRedNumber(number);
                case "even": return number % 2 == 0;
                case "odd": return number % 2 != 0;
                case "low": return number >= 1 && number <= 18;
                case "high": return number >= 19 && number <= 36;
                case "dozen1": return number >= 1 && number <= 12;
                case "dozen2": return number >= 13 && number <= 24;
                case "dozen3": return number >= 25 && number <= 36;
                case "column1": return number % 3 == 1;
                case "column2": return number % 3 == 2;
                case "column3": return number % 3 == 0;
                default: throw new ArgumentException("Unnormalized or unknown bet type '" + normalizedBetType + "'.", nameof(normalizedBetType));
            }
        }
    }

    /// <summary>
    /// Roulette session (ARCHITECTURE §5.3): place_bet (StringValue = bet code) then spin.
    /// spin may also carry the bet code in StringValue for a one-step round. TargetRtp is the
    /// variant RTP (36/37 European, 36/38 American); the passed targetRtp slider value is ignored.
    /// </summary>
    public class RouletteSession : MiniGameSessionBase
    {
        private readonly GameDefinitionData _definition;

        public RouletteSession(GameDefinitionData definition = null) : base(GameKind.Roulette)
        {
            _definition = definition;
        }

        public bool IsAmerican { get; private set; }

        /// <summary>Normalized bet code of the pending/resolved bet, or "" before place_bet.</summary>
        public string CurrentBetType { get; private set; } = "";

        /// <summary>
        /// Spin edilebilir mi (BUG-R2-06): yerleştirilmiş bahis ya da spin
        /// aksiyonunun StringValue'sinde taşınan tek adımlık bahis kodu gerekir.
        /// UI katmanı bu kontrolü kullanıp spin butonunu pasif bırakır ve
        /// istisnayı kullanıcıya toast olarak çevirir.
        /// </summary>
        public bool CanSpin(string spinBetCode)
        {
            return CurrentBetType.Length > 0 || !string.IsNullOrWhiteSpace(spinBetCode);
        }

        /// <summary>Pocket index of the last spin, -1 before spinning.</summary>
        public int LastPocketIndex { get; private set; } = -1;

        /// <summary>Label ("0".."36", "00") of the last spin, "" before spinning.</summary>
        public string LastPocketLabel { get; private set; } = "";

        public override IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                if (State != MiniGameSessionState.AwaitingAction) return new List<MiniGameActionDefinition>();
                if (CurrentBetType.Length == 0)
                {
                    // Spin is listed so a one-step round (spin with StringValue = bet code) is legal;
                    // spinning with neither a placed bet nor a StringValue throws in OnAct.
                    return new List<MiniGameActionDefinition>
                    {
                        ActionDef(MiniGameActionIds.PlaceBet, "Place Bet"),
                        ActionDef(MiniGameActionIds.Spin, "Spin")
                    };
                }
                return new List<MiniGameActionDefinition>
                {
                    ActionDef(MiniGameActionIds.Spin, "Spin"),
                    ActionDef(MiniGameActionIds.PlaceBet, "Change Bet")
                };
            }
        }

        protected override void OnStartRound(int bet, string ruleVariantId, float targetRtp)
        {
            // Unknown/custom variant ids: fall back to the definition's first variant, then European.
            string effectiveId = ruleVariantId;
            if (MiniGameHelpers.FindVariant(_definition, effectiveId) == null
                && MiniGameHelpers.FindVariant(MiniGameDefaults.Roulette(), effectiveId) == null)
            {
                var defVariant = FirstVariant(_definition) ?? FirstVariant(MiniGameDefaults.Roulette());
                effectiveId = defVariant != null ? defVariant.Id : MiniGameVariantIds.RouletteEuropean;
            }
            IsAmerican = RouletteMath.IsAmericanVariant(effectiveId);
            TargetRtp = RouletteMath.ExpectedRtp(IsAmerican);
            CurrentBetType = "";
            LastPocketIndex = -1;
            LastPocketLabel = "";
            State = MiniGameSessionState.AwaitingAction;
        }

        private static RuleVariantData FirstVariant(GameDefinitionData definition)
        {
            return definition != null && definition.RuleVariants != null && definition.RuleVariants.Count > 0
                ? definition.RuleVariants[0]
                : null;
        }

        protected override void OnAct(MiniGameAction action)
        {
            EnsureActionEnabled(action);

            if (action.ActionId == MiniGameActionIds.PlaceBet)
            {
                CurrentBetType = RouletteMath.NormalizeBetType(action.StringValue);
                return;
            }

            // spin (EnsureActionEnabled guarantees a bet was placed, unless StringValue carries one)
            if (!string.IsNullOrWhiteSpace(action.StringValue))
                CurrentBetType = RouletteMath.NormalizeBetType(action.StringValue);
            if (CurrentBetType.Length == 0)
                throw new InvalidOperationException("Place a roulette bet with place_bet before spinning.");

            int pocket = Rng.NextInt(0, RouletteMath.PocketCount(IsAmerican));
            LastPocketIndex = pocket;
            LastPocketLabel = RouletteMath.PocketLabel(pocket, IsAmerican);
            bool won = RouletteMath.IsWinningBet(CurrentBetType, pocket, IsAmerican);
            int gross = won ? Bet * (RouletteMath.ProfitOdds(CurrentBetType) + 1) : 0;
            Resolve(won ? MiniGameOutcome.Won : MiniGameOutcome.Lost, gross,
                won ? MiniGameEndReasonCodes.RouletteWin : MiniGameEndReasonCodes.RouletteLose);
        }

        public override int GetCashOutAmount()
        {
            return 0;
        }
    }
}
