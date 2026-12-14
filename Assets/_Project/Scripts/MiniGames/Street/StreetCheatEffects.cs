using HouseEdge.Core.Contracts;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Sokak hilesinin el sonucuna gerçek etkisi (H-05). Refleks başarılı ve
    /// yakalanılmadıysa panel bu yönlendiriciyi çağırır; el kendiliğinden
    /// çözülmez, oyuncu tahminini yine kendisi yapar ama kart/zar/kupa
    /// artık lehine kilitlenmiştir. Saf mantık: Unity bağımlılığı yok.
    /// </summary>
    public static class StreetCheatEffects
    {
        public const string HintHiLoHigher = "hilo_next_higher";
        public const string HintHiLoLower = "hilo_next_lower";
        public const string HintCrapsUnder = "craps_rigged_under";
        public const string HintCrapsOver = "craps_rigged_over";
        public const string HintShellMarked = "shell_cup_marked";
        public const string HintHighCardHigher = "highcard_next_higher";
        public const string HintHighCardLower = "highcard_next_lower";
        public const string HintNoEffect = "no_effect";

        /// <param name="pendingGuess">
        /// Oyuncunun seçmiş olduğu tahmin (Hi-Lo/yüksek kartta "guess_high"/"guess_low",
        /// barbutta "under_7"/"over_7", üç kâğıtta null). Boşsa oyun çoğunluk yönüne kilitlenir.
        /// </param>
        public static bool TryApplyCheatEffect(IMiniGameSession session, GameKind kind, string pendingGuess, out string hintCode)
        {
            hintCode = HintNoEffect;
            if (session == null) return false;
            switch (kind)
            {
                case GameKind.HiLo: return ApplyHiLo(session, pendingGuess, out hintCode);
                case GameKind.StreetCraps: return ApplyCraps(session, pendingGuess, out hintCode);
                case GameKind.ShellGame: return ApplyShell(session, out hintCode);
                case GameKind.HighCard: return ApplyHighCard(session, pendingGuess, out hintCode);
                default: return false;
            }
        }

        private static bool ApplyHiLo(IMiniGameSession session, string pendingGuess, out string hintCode)
        {
            hintCode = HintNoEffect;
            HiLoSession hiLo = UnwrapHiLo(session);
            if (hiLo == null) return false;
            bool higher;
            if (pendingGuess == MiniGameActionIds.GuessLow) higher = false;
            else if (pendingGuess == MiniGameActionIds.GuessHigh) higher = true;
            else
            {
                HiLoProbabilities probs = hiLo.CurrentProbabilities;
                higher = probs.PHigh >= probs.PLow;
            }
            if (!hiLo.TryRigNextCardTowards(higher)) return false;
            hintCode = higher ? HintHiLoHigher : HintHiLoLower;
            return true;
        }

        private static bool ApplyCraps(IMiniGameSession session, string pendingGuess, out string hintCode)
        {
            hintCode = HintNoEffect;
            var craps = session as StreetCrapsSession;
            if (craps == null) return false;
            string guess = pendingGuess == StreetCrapsSession.GuessUnder
                ? StreetCrapsSession.GuessUnder
                : StreetCrapsSession.GuessOver;
            if (!craps.RigDiceForGuess(guess)) return false;
            hintCode = guess == StreetCrapsSession.GuessUnder ? HintCrapsUnder : HintCrapsOver;
            return true;
        }

        private static bool ApplyShell(IMiniGameSession session, out string hintCode)
        {
            hintCode = HintNoEffect;
            var shell = session as ShellGameSession;
            if (shell == null) return false;
            if (!shell.ApplyCheatMark()) return false;
            hintCode = HintShellMarked;
            return true;
        }

        private static bool ApplyHighCard(IMiniGameSession session, string pendingGuess, out string hintCode)
        {
            hintCode = HintNoEffect;
            var highCard = session as HighCardSession;
            if (highCard == null) return false;
            bool higher;
            if (pendingGuess == HighCardSession.ActionGuessLow) higher = false;
            else if (pendingGuess == HighCardSession.ActionGuessHigh) higher = true;
            else higher = highCard.PlayerRank < 14;
            if (!highCard.RigNextDrawTowards(higher))
            {
                // Seçili yön kilitlenemiyorsa (örn. As'ta yüksek) öbür yöne dene.
                higher = !higher;
                if (!highCard.RigNextDrawTowards(higher)) return false;
            }
            hintCode = higher ? HintHighCardHigher : HintHighCardLower;
            return true;
        }

        /// <summary>StreetHiLoSession sarmalayıcısını/çekirdeği HiLoSession'a indirger.</summary>
        public static HiLoSession UnwrapHiLo(IMiniGameSession session)
        {
            var wrapped = session as StreetHiLoSession;
            if (wrapped != null) return wrapped.InnerHiLo;
            return session as HiLoSession;
        }
    }
}
