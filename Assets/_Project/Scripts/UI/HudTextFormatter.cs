using System;
using System.Globalization;

namespace HouseEdge.UI
{
    /// <summary>
    /// HUD/rapor metin biçimlendirmesi (D-18 İngilizce). Saf C# sınıfı:
    /// Unity bağımlılığı yoktur, EditMode testlerinde doğrudan doğrulanır.
    /// </summary>
    public static class HudTextFormatter
    {
        public static string FormatCash(int amount)
        {
            if (amount < 0)
            {
                return "-$" + FormatAbs(-(long)amount);
            }
            return "$" + FormatAbs(amount);
        }

        public static string FormatSignedCash(int amount)
        {
            if (amount > 0) return "+$" + FormatAbs(amount);
            if (amount < 0) return "-$" + FormatAbs(-(long)amount);
            return "$0";
        }

        public static string FormatSignedFloat(float value, int decimals)
        {
            string sign = value > 0f ? "+" : (value < 0f ? "-" : "");
            float abs = Math.Abs(value);
            return sign + abs.ToString("F" + decimals, CultureInfo.InvariantCulture);
        }

        public static string FormatPercent(float value)
        {
            int rounded = (int)Math.Round(value);
            return rounded.ToString(CultureInfo.InvariantCulture) + "/100";
        }

        public static string FormatNight(int nightNumber, int totalNights)
        {
            if (totalNights > 0 && nightNumber <= totalNights)
            {
                return "Night " + nightNumber + " / " + totalNights;
            }
            return "Night " + nightNumber;
        }

        public static string FormatTimeRemaining(float gameSeconds)
        {
            int seconds = (int)Math.Ceiling(Math.Max(0f, gameSeconds));
            return seconds + "s";
        }

        private static string FormatAbs(long amount)
        {
            string digits = amount.ToString(CultureInfo.InvariantCulture);
            var builder = new System.Text.StringBuilder(digits.Length + digits.Length / 3);
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0)
                {
                    builder.Append(',');
                }
                builder.Append(digits[i]);
            }
            return builder.ToString();
        }
    }
}
