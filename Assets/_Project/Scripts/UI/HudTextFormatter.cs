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

        // --- RP-2 kısa HUD biçimleri (AD-24, referans kapsül değerleri) ---

        /// <summary>İtibar 0–100 → 5 üzerinden puan (ör. 96 → 4.8).</summary>
        public static float ReputationRating(float reputation0To100)
        {
            float clamped = Math.Max(0f, Math.Min(100f, reputation0To100));
            return clamped * 5f / 100f;
        }

        /// <summary>İtibar puanının ondalıklı gösterimi: 4.8 (InvariantCulture).</summary>
        public static string FormatReputationDecimal(float reputation0To100)
        {
            return ReputationRating(reputation0To100).ToString("0.0", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// İtibar değişimini HUD'un 0..5 yıldız ölçeğinde yazar: +1.6 puan → "+0.08",
        /// +4 puan → "+0.2", değişim yoksa "0.0". Gece raporu eskiden ham puanı
        /// ("+1.6") yazıyordu; aynı gece HUD 1.0 → 1.1 gösterince oyuncu iki ayrı
        /// ölçek görüyor, itibarın 2.6'ya çıkmasını bekliyordu.
        /// </summary>
        public static string FormatReputationRatingDelta(float delta0To100)
        {
            double rating = Math.Round(delta0To100 * 5.0 / 100.0, 2, MidpointRounding.AwayFromZero);
            if (rating == 0.0) return "0.0";
            string sign = rating > 0.0 ? "+" : "-";
            return sign + Math.Abs(rating).ToString("0.0#", CultureInfo.InvariantCulture);
        }

        /// <summary>Dolu yıldız sayısı 0..5 (4.8 → 4; 5.0 → 5).</summary>
        public static int FilledStarCount(float reputation0To100)
        {
            float rating = ReputationRating(reputation0To100);
            int filled = (int)Math.Floor(rating + 0.0001f);
            if (filled < 0) filled = 0;
            if (filled > 5) filled = 5;
            return filled;
        }

        /// <summary>Kapsül yüzde değeri: 94 → "94%" (eski "94/100" yerine).</summary>
        public static string FormatPercentShort(float value)
        {
            int rounded = (int)Math.Round(value);
            return rounded.ToString(CultureInfo.InvariantCulture) + "%";
        }

        /// <summary>Kalkan risk etiketi: LOW / MED / HIGH RISK (ısı 0–100).</summary>
        public static string FormatHeatRisk(float heat)
        {
            if (heat < 34f) return "LOW RISK";
            if (heat < 67f) return "MED RISK";
            return "HIGH RISK";
        }

        /// <summary>Kapsül gece değeri: yalnız sayı ("42"); etiket ayrı hücrededir.</summary>
        public static string FormatNightValue(int nightNumber)
        {
            return nightNumber.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Haftalık sıralama anlık görüntüsünde oyuncunun sırası (0 = kayıt yok).</summary>
        public static int FindPlayerRank(WeeklyRankSnapshotState snapshot)
        {
            if (snapshot == null || snapshot.Entries == null) return 0;
            for (int i = 0; i < snapshot.Entries.Count; i++)
            {
                RankEntryState entry = snapshot.Entries[i];
                if (entry != null && entry.IsPlayer && entry.Rank > 0) return entry.Rank;
            }
            return 0;
        }

        /// <summary>City Rank rozeti: "#1"; kayıt yoksa başlangıç sırası "#1".</summary>
        public static string FormatCityRank(int rank)
        {
            return "#" + (rank > 0 ? rank : 1).ToString(CultureInfo.InvariantCulture);
        }

        public static string FormatCityRank(WeeklyRankSnapshotState snapshot)
        {
            return FormatCityRank(FindPlayerRank(snapshot));
        }

        /// <summary>
        /// Hedef satırındaki "şimdiki/hedef" ilerlemesi. Para hedeflerinde (nakit, en iyi
        /// gece kârı) iki taraf da "$", sayaçlarda düz sayı; hedefe ulaşıldıysa şimdiki
        /// değer hedefte durur ("$500/$500"). Eskiden biçim değerin büyüklüğüne göre
        /// seçiliyordu ve HUD "First $500 $1,000/500" yazıyordu.
        /// </summary>
        public static string FormatGoalProgress(MilestoneMetric metric, float current, float threshold, bool lowerIsBetter)
        {
            bool money = metric == MilestoneMetric.CashOnHand || metric == MilestoneMetric.BestNightProfit;
            float shown = lowerIsBetter ? current : Math.Min(current, threshold);
            return FormatGoalNumber(shown, money) + "/" + FormatGoalNumber(threshold, money);
        }

        private static string FormatGoalNumber(float value, bool money)
        {
            double rounded = Math.Round(value);
            if (money) return FormatCash((int)Math.Max(int.MinValue, Math.Min(rounded, int.MaxValue)));
            return ((long)rounded).ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// HUD şehir sırası: haftalık tablo varsa oradaki sıra, yoksa şehir haritasındaki
        /// canlı sıra (mekân değerine göre). Eskiden tablo yokken "#1" yazıyor; ilk 7 gece
        /// mekânsız oyuncu harita "YOU (#4)" derken HUD'da birinci görünüyordu.
        /// </summary>
        public static string FormatCityRank(GameState state, IContentCatalog catalog)
        {
            return FormatCityRank(HouseEdge.Simulation.RivalSimulator.CalculateLivePlayerRank(state, catalog));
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
