using System;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Sokak bahis fiş rayı modeli (H-08): serbest sayı kutusu yerine fişler
    /// ($10/$25/$50/$100, P6 STR-008) ve +/− adımları; tavan her işlemde kırpılır.
    /// Tavan hesabı StreetNightFlow.GetMaxBet'tedir (sayılara dokunulmaz);
    /// burası yalnızca kırpma/aritmetiği tek noktada tutar. Saf mantık.
    /// </summary>
    public static class StreetBetChips
    {
        public static readonly int[] ChipValues = { 10, 25, 50, 100, 500 };

        /// <summary>+ / − düğmelerinin ince adım tutarı.</summary>
        public const int StepAmount = 5;

        public static int Clamp(int bet, int minBet, int maxBet)
        {
            int lo = Math.Max(0, minBet);
            int hi = Math.Max(lo, maxBet);
            if (bet < lo) return lo;
            if (bet > hi) return hi;
            return bet;
        }

        /// <summary>Fişe tıklama: bahse fiş değerini ekler, tavanda kırpar.</summary>
        public static int AddChip(int bet, int chipValue, int minBet, int maxBet)
        {
            return Clamp(bet + Math.Max(0, chipValue), minBet, maxBet);
        }

        public static int StepUp(int bet, int minBet, int maxBet)
        {
            return Clamp(bet + StepAmount, minBet, maxBet);
        }

        public static int StepDown(int bet, int minBet, int maxBet)
        {
            return Clamp(bet - StepAmount, minBet, maxBet);
        }

        /// <summary>Tavan gösterimi için kasaya oran (0..1, kasa yoksa 0).</summary>
        public static float FractionOfCash(int amount, int cash)
        {
            if (cash <= 0 || amount <= 0) return 0f;
            float f = amount / (float)cash;
            return f < 0f ? 0f : (f > 1f ? 1f : f);
        }
    }
}
