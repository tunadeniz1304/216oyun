using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.MiniGames
{
    /// <summary>
    /// Mekân mini oyun görsellerinin saf kararları (UX-C / P5, H-10):
    /// kart sprite anahtarı (Art/Cards dosya adlarıyla bire bir), rulet cep
    /// rengi/çark sırası, slot sembol rengi ve bahis fişi hesabı.
    /// Unity'ye dokunmaz; görünüm katmanı bu kararları çizer.
    /// </summary>
    public static class MiniGameVisualPlanner
    {
        /// <summary>Bahis fişleri ($).</summary>
        public static readonly int[] BetChipDenominations = { 10, 25, 50, 100, 500 };

        /// <summary>Avrupa rulet çarkı cep sırası (0'dan başlayarak saat yönü).</summary>
        public static readonly string[] EuropeanWheelOrder =
        {
            "0", "32", "15", "19", "4", "21", "2", "25", "17", "34", "6", "27", "13",
            "36", "11", "30", "8", "23", "10", "5", "24", "16", "33", "1", "20", "14",
            "31", "9", "22", "18", "29", "7", "28", "12", "35", "3", "26"
        };

        private static readonly int[] RedNumbers =
        {
            1, 3, 5, 7, 9, 12, 14, 16, 18, 19, 21, 23, 25, 27, 30, 32, 34, 36
        };

        private static readonly string[] FallbackPalette =
        {
            "red", "blue", "green", "purple", "orange", "gray"
        };

        // ---------------------------------------------------------------- kart

        public static string SuitWord(Suit suit)
        {
            switch (suit)
            {
                case Suit.Hearts: return "hearts";
                case Suit.Diamonds: return "diamonds";
                case Suit.Clubs: return "clubs";
                default: return "spades";
            }
        }

        /// <summary>Art/Cards dosya kökü: card_hearts_02, card_spades_A, card_clubs_Q ...</summary>
        public static string CardSpriteKey(int rank, Suit suit)
        {
            return "card_" + SuitWord(suit) + "_" + RankToken(rank);
        }

        public static string CardSpriteKey(CardState card)
        {
            return CardSpriteKey(card.Rank, card.Suit);
        }

        public static string RankToken(int rank)
        {
            switch (rank)
            {
                case 1: return "A";
                case 11: return "J";
                case 12: return "Q";
                case 13: return "K";
                default:
                    if (rank < 10) return "0" + Math.Max(0, rank);
                    return rank.ToString();
            }
        }

        public static string RankWord(int rank)
        {
            switch (rank)
            {
                case 1: return "ace";
                case 11: return "jack";
                case 12: return "queen";
                case 13: return "king";
                default: return rank.ToString();
            }
        }

        /// <summary>
        /// Sprite sözlüğünde denenecek anahtarlar: önce gerçek asset adı,
        /// sonra eski host adayları (geri uyum).
        /// </summary>
        public static List<string> CardSpriteCandidates(int rank, Suit suit)
        {
            string suitWord = SuitWord(suit);
            string rankWord = RankWord(rank);
            var candidates = new List<string>();
            AddUnique(candidates, CardSpriteKey(rank, suit));
            AddUnique(candidates, "card_" + suitWord + "_" + rank);
            AddUnique(candidates, rankWord + "_of_" + suitWord);
            AddUnique(candidates, "card_" + rankWord + "_" + suitWord);
            AddUnique(candidates, rankWord + suitWord);
            AddUnique(candidates, suitWord + rankWord);
            return candidates;
        }

        private static void AddUnique(List<string> list, string value)
        {
            if (!string.IsNullOrEmpty(value) && !list.Contains(value)) list.Add(value);
        }

        // ---------------------------------------------------------------- rulet

        /// <summary>Cep etiketi için renk tokenı: "red" / "black" / "green" (boş girişte "").</summary>
        public static string RoulettePocketColorLabel(string pocketLabel)
        {
            if (string.IsNullOrEmpty(pocketLabel)) return "";
            string label = pocketLabel.Trim();
            if (label == "0" || label == "00") return "green";
            int pocket;
            if (!int.TryParse(label, out pocket)) return "green";
            return IsRedNumber(pocket) ? "red" : "black";
        }

        public static bool IsRedNumber(int pocket)
        {
            for (int i = 0; i < RedNumbers.Length; i++)
                if (RedNumbers[i] == pocket) return true;
            return false;
        }

        /// <summary>Çarktaki dizin; "00" ek cep olarak 37, bilinmeyen -1.</summary>
        public static int RouletteWheelIndex(string pocketLabel)
        {
            if (string.IsNullOrEmpty(pocketLabel)) return -1;
            string label = pocketLabel.Trim();
            if (label == "00") return EuropeanWheelOrder.Length;
            for (int i = 0; i < EuropeanWheelOrder.Length; i++)
                if (EuropeanWheelOrder[i] == label) return i;
            return -1;
        }

        public static int RouletteWheelSegmentCount
        {
            get { return EuropeanWheelOrder.Length + 1; }
        }

        // ---------------------------------------------------------------- slot

        /// <summary>Sembol görseli yoksa kullanılacak renk tokenı (bilinen sembol adları + deterministik yedek).</summary>
        public static string SlotSymbolColorToken(string symbolId)
        {
            if (string.IsNullOrEmpty(symbolId)) return "gray";
            string id = symbolId.ToLowerInvariant();
            if (id.IndexOf("seven", StringComparison.Ordinal) >= 0) return "gold";
            if (id.IndexOf("diamond", StringComparison.Ordinal) >= 0
                || id.IndexOf("gem", StringComparison.Ordinal) >= 0) return "cyan";
            if (id.IndexOf("cherry", StringComparison.Ordinal) >= 0) return "red";
            if (id.IndexOf("lemon", StringComparison.Ordinal) >= 0) return "yellow";
            if (id.IndexOf("bell", StringComparison.Ordinal) >= 0) return "gold";
            if (id.IndexOf("bar", StringComparison.Ordinal) >= 0) return "navy";
            if (id.IndexOf("star", StringComparison.Ordinal) >= 0) return "purple";
            if (id.IndexOf("coin", StringComparison.Ordinal) >= 0) return "amber";
            if (id.IndexOf("clover", StringComparison.Ordinal) >= 0) return "green";
            if (id.IndexOf("heart", StringComparison.Ordinal) >= 0) return "red";
            uint roll = VenueCrowdPlanner.StableHash("slot|" + id) % (uint)FallbackPalette.Length;
            return FallbackPalette[(int)roll];
        }

        /// <summary>Üç makara aynı (boş olmayan) semboldeyse kazanç çizgisi.</summary>
        public static bool SlotIsWinningLine(IReadOnlyList<string> reelSymbolIds)
        {
            if (reelSymbolIds == null || reelSymbolIds.Count < 3) return false;
            string first = reelSymbolIds[0];
            if (string.IsNullOrEmpty(first)) return false;
            return first == reelSymbolIds[1] && first == reelSymbolIds[2];
        }

        // ---------------------------------------------------------------- bahis fişi

        /// <summary>Mekân masasında tavan: kasanın tamamı.</summary>
        public static int MaxBetForCash(int cash)
        {
            return Math.Max(0, cash);
        }

        /// <summary>Fiş ekle/çıkar; sonuç [0, tavan] aralığına kelepçelenir (tavan 0 ise üst sınır yok sayılmaz, 0 kalır).</summary>
        public static int ApplyChip(int currentBet, int chipAmount, int maxBet)
        {
            int next = Math.Max(0, currentBet) + chipAmount;
            if (next < 0) next = 0;
            if (maxBet >= 0 && next > maxBet) next = maxBet;
            return next;
        }

        /// <summary>+/− adımı: verilen adım kadar kaydır, aynı kelepçe.</summary>
        public static int AdjustBet(int currentBet, int delta, int maxBet)
        {
            return ApplyChip(currentBet, delta, maxBet);
        }
    }
}
