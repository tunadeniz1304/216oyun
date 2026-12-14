using System;
using System.Globalization;
using HouseEdge.Core.Contracts;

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

        /// <summary>
        /// Konum etiketi (BUG-R2-02): aktif mekân varsa mekân adı + mahalle,
        /// yoksa aktif sahne adı (Street/CityMap/Venue). Aktif mekân yokken
        /// her yerde "Street" yazmak yanlış konum gösteriyordu.
        /// </summary>
        public static string FormatLocation(VenueInstanceState venue, string sceneName, NightMode mode)
        {
            if (venue != null && venue.Tier != VenueTier.Street)
            {
                var parts = new System.Collections.Generic.List<string>();
                parts.Add("Venue");
                parts.Add("Tier " + (int)venue.Tier);
                if (!string.IsNullOrEmpty(venue.DisplayName)) parts.Add(venue.DisplayName);
                parts.Add(venue.Neighborhood.ToString());
                return string.Join(" · ", parts);
            }

            switch (sceneName)
            {
                case "Street":
                case "StreetScene":
                    return "Street";
                case "CityMap":
                case "CityMapScene":
                    return "City Map";
                case "Venue":
                case "VenueScene":
                    return "Venue";
                case "CareerSummary":
                    return "Career Summary";
                case "MainMenu":
                    return "Main Menu";
            }
            if (!string.IsNullOrEmpty(sceneName)) return sceneName;
            return mode == NightMode.Venue ? "Venue" : "Street";
        }

        public static string FormatTimeRemaining(float gameSeconds)
        {
            int seconds = (int)Math.Ceiling(Math.Max(0f, gameSeconds));
            return seconds + "s";
        }

        /// <summary>
        /// H-17/H-23: hız kontrolleri ve "Tables" düğmesi yalnız mekân
        /// gecesi (Venue + Open) görünür/etkin; sokakta gece paneli vardır,
        /// hız tuşları orada hile refleksiyle (Space) çakışır.
        /// </summary>
        public static bool ShowVenueNightControls(NightMode mode, NightPhase phase)
        {
            return mode == NightMode.Venue && phase == NightPhase.Open;
        }

        /// <summary>H-17: "Last night" etiketi memnuniyet ortalaması olduğunu söyler.</summary>
        public static string FormatSatisfaction(float satisfaction)
        {
            return "Satisfaction (last night) " + (int)Math.Round(satisfaction) + "/100";
        }

        /// <summary>
        /// Ham ID'yi okunur İngilizceye çevirir ("cash_500_street" →
        /// "Cash 500 street"). Katalogda tanım yoksa rapor/HUD bunu kullanır.
        /// </summary>
        public static string HumanizeId(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            string[] parts = id.Split(new[] { '_' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return id;
            parts[0] = Capitalize(parts[0]);
            return string.Join(" ", parts);
        }

        private static string Capitalize(string word)
        {
            if (string.IsNullOrEmpty(word)) return "";
            return char.ToUpperInvariant(word[0]) + word.Substring(1);
        }

        /// <summary>
        /// H-21: raporun en üstündeki net sonuç; büyük ve renklidir
        /// (kâr yeşili, zarar kırmızısı, başabaş gri). TMP zengin metni.
        /// </summary>
        public static string FormatNetResult(int netAmount, string label)
        {
            string color = netAmount > 0 ? "#63D67E" : (netAmount < 0 ? "#FF6B6B" : "#B8B8B8");
            string text = (string.IsNullOrEmpty(label) ? "Net" : label) + ": " + FormatSignedCash(netAmount);
            return "<color=" + color + "><size=150%><b>" + text + "</b></size></color>";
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
