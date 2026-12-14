using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    // Yüksek kart / yazı-tura sokak oyunu (saf oturum, ARCHITECTURE §5.3):
    // tek adım guess_high/guess_low, eşit kartta Pushed (bahis iade).
    // İskelet sadeleştirmesi: kart desteden değil 13 sıradan (2..14, As=14) çekişle gelir;
    // ödeme, beraberlik iadesini de içeren RTP denklemiyle: beklenen ödeme
    // = pKazanan * çarpan + pBeraberlik * 1 = 1 - kenar olduğundan
    // çarpan = (1 - kenar - pBeraberlik) / kazanma olasılığı.
    public class HighCardSession : IMiniGameSession
    {
        public const string ActionGuessHigh = "guess_high";
        public const string ActionGuessLow = "guess_low";
        /// <summary>D-28: sokak kenarı −%5 (beraberlik iadesiyle RTP %105); yalnız sokak oyunu.</summary>
        public const float DefaultHouseEdge = -0.05f;
        // Aynı rütbe çekme olasılığı: 13 rütbede 1 (2..14).
        public const float TieProbability = 1f / 13f;

        private readonly GameDefinitionData _definition;
        private IGameRandom _rng;

        public GameKind Kind { get { return GameKind.HighCard; } }
        public MiniGameSessionState State { get; private set; }
        public int Bet { get; private set; }
        public string RuleVariantId { get; private set; }
        public float TargetRtp { get; private set; }
        public float CurrentMultiplier { get; private set; }
        public MiniGameRoundResult Result { get; private set; }
        public int PlayerRank { get; private set; }
        public int DrawnRank { get; private set; }

        // Sokak hilesiyle kilitlenen sıradaki çekiliş rütbesi (-1 = yok).
        private int _riggedNextRank = -1;

        public HighCardSession(GameDefinitionData definition)
        {
            _definition = definition;
            State = MiniGameSessionState.NotStarted;
            RuleVariantId = "";
            PlayerRank = -1;
            DrawnRank = -1;
        }

        public void StartRound(int bet, string ruleVariantId, float targetRtp, IGameRandom rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            _rng = rng;
            Bet = bet;
            RuleVariantId = string.IsNullOrEmpty(ruleVariantId) ? "standard" : ruleVariantId;
            TargetRtp = targetRtp;
            CurrentMultiplier = 0f;
            Result = null;
            PlayerRank = rng.NextInt(2, 15);
            DrawnRank = -1;
            _riggedNextRank = -1;
            State = MiniGameSessionState.AwaitingAction;
        }

        public IReadOnlyList<MiniGameActionDefinition> AvailableActions
        {
            get
            {
                bool awaiting = State == MiniGameSessionState.AwaitingAction;
                var high = new MiniGameActionDefinition();
                high.ActionId = ActionGuessHigh;
                high.LabelEn = "Higher";
                high.Enabled = awaiting && PlayerRank >= 2 && PlayerRank < 14;
                high.RequiresKeyboard = false;
                var low = new MiniGameActionDefinition();
                low.ActionId = ActionGuessLow;
                low.LabelEn = "Lower";
                low.Enabled = awaiting && PlayerRank > 2 && PlayerRank <= 14;
                low.RequiresKeyboard = false;
                return new List<MiniGameActionDefinition> { high, low };
            }
        }

        public MiniGameRoundResult Act(MiniGameAction action)
        {
            if (State != MiniGameSessionState.AwaitingAction || action == null || _rng == null) return null;
            if (action.ActionId != ActionGuessHigh && action.ActionId != ActionGuessLow) return null;
            bool guessHigh = action.ActionId == ActionGuessHigh;
            if (guessHigh && PlayerRank >= 14) return null;
            if (!guessHigh && PlayerRank <= 2) return null;

            DrawnRank = _riggedNextRank >= 2 ? _riggedNextRank : _rng.NextInt(2, 15);
            _riggedNextRank = -1;
            var result = new MiniGameRoundResult();
            result.Kind = Kind;
            result.Bet = Bet;
            if (DrawnRank == PlayerRank)
            {
                result.GrossPayout = Bet;
                result.Outcome = MiniGameOutcome.Pushed;
                result.EndReasonCode = "highcard_tie";
            }
            else
            {
                bool won = guessHigh ? DrawnRank > PlayerRank : DrawnRank < PlayerRank;
                if (won)
                {
                    float pWin = guessHigh ? (14 - PlayerRank) / 13f : (PlayerRank - 2) / 13f;
                    float edge = ResolveHouseEdge();
                    // Beraberlikte bahse iade edildiğinden beklenen ödeme denkleminden düşülür;
                    // aksi halde gerçek RTP = (1 - kenar) + pBeraberlik > hedef olur.
                    float mult = pWin > 0f ? Math.Max(0f, (1f - edge - TieProbability) / pWin) : 1f;
                    result.GrossPayout = (int)Math.Round(Bet * mult, MidpointRounding.AwayFromZero);
                    result.Outcome = MiniGameOutcome.Won;
                    result.EndReasonCode = "highcard_win";
                }
                else
                {
                    result.GrossPayout = 0;
                    result.Outcome = MiniGameOutcome.Lost;
                    result.EndReasonCode = "highcard_lose";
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

        /// <summary>
        /// Sokak hilesi (H-05): sıradaki çekilişi oyuncu kartının üstüne (veya
        /// altına) kilitler — gözcü refleksi tutarsa doğru tahmin garanti olur.
        /// Aynı rütbe her zaman seçilemez (2'de alçak, 14'te yüksek yoksa false).
        /// </summary>
        public bool RigNextDrawTowards(bool higher)
        {
            if (State != MiniGameSessionState.AwaitingAction) return false;
            if (higher)
            {
                if (PlayerRank < 2 || PlayerRank >= 14) return false;
                _riggedNextRank = PlayerRank + 1;
            }
            else
            {
                if (PlayerRank <= 2 || PlayerRank > 14) return false;
                _riggedNextRank = PlayerRank - 1;
            }
            return true;
        }

        public float ResolveHouseEdge()
        {
            if (_definition == null || _definition.RuleVariants == null) return DefaultHouseEdge;
            foreach (RuleVariantData v in _definition.RuleVariants)
                if (v.Id == RuleVariantId) return v.HouseEdge;
            return DefaultHouseEdge;
        }

        public static float WinProbability(int playerRank, bool guessHigh)
        {
            return guessHigh ? (14 - playerRank) / 13f : (playerRank - 2) / 13f;
        }
    }
}
