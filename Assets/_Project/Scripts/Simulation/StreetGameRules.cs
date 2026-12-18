using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;

namespace HouseEdge.Simulation
{
    // Sokak gecesinin sabit kuralları (ARCHITECTURE §4.3, §5.5).
    // Denge katsayıları ileride BalanceConfigData'ya taşınacak (bkz. PR WP0 önerisi);
    // o zamana kadar WP9'un kendi varsayılanları burada tek noktada durur.
    public static class StreetGameRules
    {
        public const int MinBet = 10;

        /// <summary>Kara Necmi'nin sokak tabanı IOU borcu tutarı (D-26); gece başına en fazla bir kez.</summary>
        public const int KaraNecmiLoanAmount = 100;
        public const int BetPerCoolPoint = 50;
        public const int MaxHandsPerGamePerNight = 4;

        /// <summary>D-28 + BAL18-03: Kara Necmi'nin ufak işleri kademeli ödemesi — o gece
        /// oynanan her el için $5 (NecmiOddJobCashPerHand), bu el sayısında üst sınıra
        /// (BalanceConfigData.StreetNightStipendCash = $30) ulaşır. El oynamadan gece
        /// kapatmak ödeme vermez; 4 elli gece $20 alır (eski 6-el uçurumu kapatıldı).</summary>
        public const int NecmiOddJobMinHands = 6;
        public const int NecmiOddJobCashPerHand = 5;

        /// <summary>Gece sonunda Necmi ufak işleri ödemesi: el başına $5 (üst sınır
        /// StreetNightStipendCash; 6 elde $30). maxStipendCash &lt;= 0 ise ödeme yok.</summary>
        public static int CalculateNecmiOddJobCash(int handsPlayed, int maxStipendCash)
        {
            if (handsPlayed <= 0 || maxStipendCash <= 0) return 0;
            int cappedHands = handsPlayed < NecmiOddJobMinHands ? handsPlayed : NecmiOddJobMinHands;
            int amount = maxStipendCash * cappedHands / NecmiOddJobMinHands;
            return amount > maxStipendCash ? maxStipendCash : amount;
        }
        public const string CityMapFeatureId = "city_map";

        // Bahis büyüklüğü riskinin normalizasyon referansı: Soğukkanlılık 5'te üst sınır ($250).
        public const int BetRiskReference = 250;

        // Kağıt prototip eşikleri (ARCHITECTURE §5.5): Hi-Lo 10, Craps 11, Üç Kâğıt 8, Yüksek Kart 11.
        public const int DifficultyHiLo = 10;
        public const int DifficultyStreetCraps = 11;
        public const int DifficultyShellGame = 8;
        public const int DifficultyHighCard = 11;

        public static int GetDifficulty(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.StreetCraps: return DifficultyStreetCraps;
                case GameKind.ShellGame: return DifficultyShellGame;
                case GameKind.HighCard: return DifficultyHighCard;
                default: return DifficultyHiLo;
            }
        }

        public static bool IsStreetGame(GameKind kind)
        {
            return kind == GameKind.HiLo || kind == GameKind.StreetCraps
                || kind == GameKind.ShellGame || kind == GameKind.HighCard;
        }

        // Katalogdaki GameDefinitionData.Id ile bire bir aynı snake_case kimlikler.
        public static string GetGameId(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.HiLo: return "hi_lo";
                case GameKind.StreetCraps: return "street_craps";
                case GameKind.ShellGame: return "shell_game";
                case GameKind.HighCard: return "high_card";
                default: return "";
            }
        }

        // Oyuncuya görünen oyun adları tek kaynak: sahnedeki nokta etiketi,
        // kapanma toast'i ve gece raporu notu aynı adı kullanır (V54).
        public static string GetDisplayName(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.HiLo: return "Hi-Lo case";
                case GameKind.StreetCraps: return "Barbut wall";
                case GameKind.ShellGame: return "Shell box";
                case GameKind.HighCard: return "High-card lamp";
                default: return kind.ToString();
            }
        }

        public static string GetDisplayNameById(string gameId)
        {
            switch (gameId)
            {
                case "hi_lo": return GetDisplayName(GameKind.HiLo);
                case "street_craps": return GetDisplayName(GameKind.StreetCraps);
                case "shell_game": return GetDisplayName(GameKind.ShellGame);
                case "high_card": return GetDisplayName(GameKind.HighCard);
                default: return "";
            }
        }

        public static string GetDefaultVariantId(GameKind kind)
        {
            switch (kind)
            {
                // D-28: sokak barbutunda yedi bahsi tam iade eder (RTP %100);
                // yarı iade ve ev kazanır varyantları katalogda açık seçim olarak kalır.
                case GameKind.StreetCraps: return MiniGameVariantIds.CrapsSevenFullRefund;
                // D-28: sokak Hi-Lo'su kendi varyantıyla oynanır (kenar −%5, RTP %105/adım);
                // mekân Hi-Lo'su hilo_tie_house'ta (%5) kalır.
                case GameKind.HiLo: return MiniGameVariantIds.HiLoStreetStandard;
                case GameKind.ShellGame: return "fair";
                default: return "standard";
            }
        }

        public static int GetMaxBet(int cool)
        {
            int c = cool < 1 ? 1 : (cool > 5 ? 5 : cool);
            return BetPerCoolPoint * c;
        }

        // Hile refleksi türü, oyuna göre (MASTER sokak tablosu + D-08: hepsi klavye).
        public static ReflexKind GetReflexKind(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.StreetCraps: return ReflexKind.TimingStopwatch;
                case GameKind.ShellGame: return ReflexKind.SequenceKeys;
                case GameKind.HighCard: return ReflexKind.ReflexWindow;
                default: return ReflexKind.TimingBar; // Hi-Lo kart değiştirme zamanlama çubuğu
            }
        }

        public static ReflexChallengeConfig BuildReflexConfig(GameKind kind, int cheatSkill)
        {
            int difficulty = GetDifficulty(kind);
            var config = new ReflexChallengeConfig();
            config.Kind = GetReflexKind(kind);
            float normalized = (difficulty - DifficultyShellGame) / 3f; // 8→0, 11→1
            config.Difficulty = normalized < 0f ? 0f : (normalized > 1f ? 1f : normalized);
            config.PerfectWindowSeconds = StreetCheatTiming.GetPerfectWindow(cheatSkill);
            config.GoodWindowSeconds = StreetCheatTiming.GetGoodWindow(cheatSkill);
            switch (kind)
            {
                case GameKind.StreetCraps:
                    config.TargetSeconds = 1.5f;
                    config.SequenceLength = 0;
                    break;
                case GameKind.ShellGame:
                    config.TargetSeconds = 0f;
                    config.SequenceLength = 4;
                    break;
                case GameKind.HighCard:
                    config.TargetSeconds = 0.8f; // gözcü işaretinin açıldığı an
                    config.SequenceLength = 0;
                    break;
                default: // Hi-Lo: çubuk periyodu sonunda hedef bölge
                    config.TargetSeconds = StreetCheatTiming.EffectiveBarPeriodSeconds * StreetCheatTiming.HiLoBarTargetPosition;
                    config.SequenceLength = 0;
                    break;
            }
            return config;
        }
    }
}
