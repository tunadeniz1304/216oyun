using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    // Üç kâğıt / bardak altı (saf oturum, ARCHITECTURE §5.3):
    // pick_0/pick_1/pick_2 ile izlenen konum tahmin edilir.
    // Top konumu StartRound'da çekilir; view yalnızca Resolved sonrası okur.
    // Yanlış seçim Lost. Ödeme kural çarpanından gelir (tanım yoksa D-28 sokak 3,15x).
    public class ShellGameSession : IMiniGameSession
    {
        public const string ActionPickPrefix = "pick_";
        /// <summary>D-28 sokak ödemesi: doğru kupa 3,15x (RTP %105); tanım yoksa bu değer.</summary>
        public const float DefaultStreetMultiplier = 3.15f;

        private readonly GameDefinitionData _definition;

        public GameKind Kind { get { return GameKind.ShellGame; } }
        public MiniGameSessionState State { get; private set; }
        public int Bet { get; private set; }
        public string RuleVariantId { get; private set; }
        public float TargetRtp { get; private set; }
        public float CurrentMultiplier { get; private set; }
        public MiniGameRoundResult Result { get; private set; }
        public int RevealedPosition { get; private set; }

        /// <summary>Sokak hilesiyle işaretlenen kupa konumu (-1 = işaret yok). Görünüm bu işareti çizer.</summary>
        public int CheatMarkedPosition { get; private set; }

        public ShellGameSession(GameDefinitionData definition)
        {
            _definition = definition;
            State = MiniGameSessionState.NotStarted;
            RuleVariantId = "";
            RevealedPosition = -1;
            CheatMarkedPosition = -1;
        }

        public void StartRound(int bet, string ruleVariantId, float targetRtp, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            Bet = bet;
            RuleVariantId = string.IsNullOrEmpty(ruleVariantId) ? "fair" : ruleVariantId;
            TargetRtp = targetRtp;
            CurrentMultiplier = 0f;
            Result = null;
            RevealedPosition = rng.NextInt(0, 3);
            CheatMarkedPosition = -1;
            State = MiniGameSessionState.AwaitingAction;
        }

        public IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                string[] labels = { "Left cup", "Middle cup", "Right cup" };
                var list = new List<MiniGameActionDefinition>();
                for (int i = 0; i < 3; i++)
                {
                    var def = new MiniGameActionDefinition();
                    def.ActionId = ActionPickPrefix + i;
                    def.LabelEn = labels[i];
                    def.Enabled = State == MiniGameSessionState.AwaitingAction;
                    def.RequiresKeyboard = false;
                    list.Add(def);
                }
                return list;
            }
        }

        public MiniGameRoundResult Act(MiniGameAction action)
        {
            if (State != MiniGameSessionState.AwaitingAction || action == null) return null;
            int pick;
            if (!TryParsePick(action.ActionId, out pick)) return null;

            var result = new MiniGameRoundResult();
            result.Kind = Kind;
            result.Bet = Bet;
            if (pick == RevealedPosition)
            {
                float mult = ResolveMultiplier();
                result.GrossPayout = (int)Math.Round(Bet * mult, MidpointRounding.AwayFromZero);
                result.Outcome = MiniGameOutcome.Won;
                result.EndReasonCode = "shell_found";
            }
            else
            {
                result.GrossPayout = 0;
                result.Outcome = MiniGameOutcome.Lost;
                result.EndReasonCode = "shell_missed";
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

        /// <summary>
        /// Sokak hilesi (H-05/H-07): karıştırma anında doğru kupayı işaretler.
        /// İşaret = bilgi avantajı; oyuncu yine de kupayı seçmelidir, yanlış kupa
        /// her zaman kaybettirir (topun yeri değişmez).
        /// </summary>
        public bool ApplyCheatMark()
        {
            if (State != MiniGameSessionState.AwaitingAction) return false;
            if (RevealedPosition < 0 || RevealedPosition > 2) return false;
            CheatMarkedPosition = RevealedPosition;
            return true;
        }

        public float ResolveMultiplier()
        {
            RuleVariantData variant = FindVariant(RuleVariantId);
            if (variant != null && variant.PayoutMultiplierOverride > 0f) return variant.PayoutMultiplierOverride;
            return DefaultStreetMultiplier;
        }

        public static bool TryParsePick(string actionId, out int pick)
        {
            pick = -1;
            if (actionId == null || !actionId.StartsWith(ActionPickPrefix)) return false;
            return int.TryParse(actionId.Substring(ActionPickPrefix.Length), out pick) && pick >= 0 && pick <= 2;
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
