using System;
using System.Globalization;
using HouseEdge.Core.Contracts;

namespace HouseEdge.UI
{
    /// <summary>
    /// COPY18-34: oyuncuya gorunen hata/toast metinleri icin merkezi sozluk.
    /// Ham snake_case reason kodlari ve exception mesajlari asla dogrudan
    /// toast'a basilmaz; bilinmeyen kodlar guvenli oyuncu diline duser.
    /// </summary>
    public static class PlayerErrorMessages
    {
        public const string StreetActionUnavailable = "That move isn't available right now.";
        public const string GenericUnavailable = "That move isn't available right now.";

        public static string LoanFailure(string reasonCode)
        {
            switch ((reasonCode ?? "").Trim().ToLowerInvariant())
            {
                case "credit_score_too_low": return "Loan refused — your credit score is too low.";
                case "credit_limit_exhausted": return "Loan refused — your credit limit is used up.";
                case "amount_exceeds_limit": return "Loan refused — that's more than your credit limit allows.";
                case "missed_installments": return "Loan refused — you have a missed installment.";
                case "defaulted_history": return "Loan refused — the bank won't lend after a default.";
                case "no_venue": return "Loan refused — you need an active venue to take a bank loan.";
                case "invalid_principal": return "Enter a loan amount greater than $0.";
                case "iou_already_open": return "You already owe Kara Necmi an IOU.";
                case "invalid_state": return "Loan refused — it isn't available right now.";
                default: return "Loan refused — it isn't available right now.";
            }
        }

        public static string VenueFailure(string reasonOrSentence)
        {
            string reason = (reasonOrSentence ?? "").Trim();
            // Pinlerden gelen hazir oyuncu cumlesi (bosluk icerir) aynen korunur.
            if (reason.IndexOf(' ') >= 0) return reason;
            switch (reason.ToLowerInvariant())
            {
                case "missing_manager": return "You can't take this venue yet — assign a manager to it first.";
                case "insufficient_cash": return "Not enough cash after the sale and costs.";
                case "items_do_not_fit": return "Some items do not fit in the new venue.";
                case "passive_not_eligible": return "The old venue can only be kept passive with a manager assigned.";
                case "tier_skip": return "You can't relocate there yet — move up one tier at a time.";
                case "already_owned": return "You already own this venue.";
                case "city_map_locked": return "The city map is not open yet.";
                case "rival_venue": return "That venue belongs to a rival.";
                case "locked": return "This venue isn't available yet.";
                case "unknown_venue": return "That venue can't be found right now.";
                case "invalid_argument": return "That venue can't be selected right now.";
                default: return "You can't take this venue right now.";
            }
        }

        public static string RelocationFailure(string reasonCode)
        {
            switch ((reasonCode ?? "").Trim().ToLowerInvariant())
            {
                case "insufficient_cash": return "Not enough cash after the sale and costs.";
                case "items_do_not_fit": return "Some items do not fit in the new venue.";
                case "passive_not_eligible": return "The old venue can only be kept passive with a manager assigned.";
                case "tier_skip": return "You can't relocate there yet — move up one tier at a time.";
                case "already_owned": return "You already own this venue.";
                case "city_map_locked": return "The city map is not open yet.";
                case "missing_manager": return "You can't take this venue yet — assign a manager to it first.";
                case "rival_venue": return "That venue belongs to a rival.";
                case "locked": return "This venue isn't available yet.";
                case "unknown_venue": return "That venue can't be found right now.";
                case "invalid_argument":
                default: return "You can't relocate there right now.";
            }
        }

        public static string PreviewFailure(string reasonCode)
        {
            return RelocationFailure(reasonCode);
        }

        public static string NightFailure(string reasonCode)
        {
            switch ((reasonCode ?? "").Trim().ToLowerInvariant())
            {
                case "game_over": return "This career is over.";
                case "street_mode": return "You can't open a venue night from the street.";
                case "not_in_plan_phase": return "The night is already running.";
                case "not_configured":
                case "simulator_missing":
                default: return "You can't open the night right now — try again in a moment.";
            }
        }

        public static string StreetReason(string reasonCode)
        {
            switch ((reasonCode ?? "").Trim().ToLowerInvariant())
            {
                case "game_closed_tonight": return "that spot is closed tonight.";
                case "hand_limit_reached": return "you've played all the hands allowed here tonight.";
                case "night_hand_limit_reached": return "no street hands left tonight.";
                case "bet_below_minimum": return "the minimum bet is $10.";
                case "bet_above_limit": return "that bet is above your street limit (see Max).";
                case "session_unavailable":
                case "night_not_begun":
                case "not_street_mode":
                case "invalid_street_game":
                case "state_missing":
                default: return "this game isn't available right now.";
            }
        }
    }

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

        // --- B8 para akışı: nakit sayacı yuvarlanması ve geri bildirim zamanlaması (saf) ---

        /// <summary>Normal nakit sayacı yuvarlanma süresi (sn).</summary>
        public const float CashRollDuration = 0.6f;
        /// <summary>Büyük artışta (≥$500) sayaç yuvarlanma süresi (sn).</summary>
        public const float CashBigRollDuration = 1.0f;
        /// <summary>Büyük artış eşiği ($).</summary>
        public const int CashBigGainThreshold = 500;
        /// <summary>Artışta kısa pop genliği (1.0 → 1.08 → 1.0).</summary>
        public const float CashPopAmplitude = 0.08f;
        public const float CashPopDuration = 0.25f;
        /// <summary>Kısa yeşil/kırmızı parlama süresi (sn).</summary>
        public const float CashFlashDuration = 0.28f;
        /// <summary>Büyük artışta "+$X" etiketi süresi (sn) ve yükselme mesafesi (px).</summary>
        public const float CashDeltaLabelDuration = 0.7f;
        public const float CashDeltaLabelRise = 12f;
        /// <summary>Reduce Motion açıkken hareket genliği çarpanı (≥%80 azalma).</summary>
        public const float ReduceMotionAmplitudeScale = 0.2f;

        /// <summary>0..1 ilerlemede nakit sayacı ease-out cubic eğrisi.</summary>
        public static float EaseOutCashRoll(float progress01)
        {
            double t = progress01 <= 0f ? 0.0 : progress01 >= 1f ? 1.0 : progress01;
            double u = 1.0 - t;
            return (float)(1.0 - u * u * u);
        }

        public static bool IsBigCashGain(int delta)
        {
            return delta >= CashBigGainThreshold;
        }

        /// <summary>Artış büyükse (≥$500) 1.0 sn, değilse 0.6 sn.</summary>
        public static float CashRollDurationFor(int delta)
        {
            return IsBigCashGain(delta) ? CashBigRollDuration : CashRollDuration;
        }

        /// <summary>Eski→yeni nakit sayacı ara değeri (tam sayıya yuvarlanır).</summary>
        public static int CashRollAt(int from, int to, float progress01)
        {
            if (progress01 <= 0f) return from;
            if (progress01 >= 1f) return to;
            double eased = EaseOutCashRoll(progress01);
            double value = from + (to - (double)from) * eased;
            return (int)Math.Round(value, MidpointRounding.AwayFromZero);
        }

        public static string FormatCashRoll(int from, int to, float progress01)
        {
            return FormatCash(CashRollAt(from, to, progress01));
        }

        /// <summary>Kısa parlama eğrisi: 0 → 1 → 0 (sinüs tepe).</summary>
        public static float CashFlashAlpha(float progress01)
        {
            if (progress01 <= 0f || progress01 >= 1f) return 0f;
            return (float)Math.Sin(Math.PI * progress01);
        }

        /// <summary>"+$X" etiketi alfası: ilk %45 tam görünür, sonra yumuşak sönüm.</summary>
        public static float CashDeltaLabelAlpha(float progress01)
        {
            if (progress01 <= 0f) return 1f;
            if (progress01 >= 1f) return 0f;
            const double hold = 0.45;
            if (progress01 <= hold) return 1f;
            double u = (progress01 - hold) / (1.0 - hold);
            return (float)(1.0 - u * u);
        }

        /// <summary>"+$X" etiket yükselmesi (px): ease-out; Reduce Motion'da genlik %20.</summary>
        public static float CashDeltaLabelRiseAt(float progress01, bool reduceMotion)
        {
            float eased = EaseOutCashRoll(progress01);
            return CashDeltaLabelRise * eased * (reduceMotion ? ReduceMotionAmplitudeScale : 1f);
        }

        /// <summary>Pop ölçeği: 1.0 → 1.08 → 1.0; Reduce Motion'da hareket yok (1.0).</summary>
        public static float CashPopScaleAt(float progress01, bool reduceMotion)
        {
            if (reduceMotion) return 1f;
            if (progress01 <= 0f || progress01 >= 1f) return 1f;
            return 1f + CashPopAmplitude * (float)Math.Sin(Math.PI * progress01);
        }

        /// <summary>
        /// QA18 C3: tüm çarpan/oran metinleri tek merkezi biçimden geçer (kültürden
        /// bağımsız ondalık nokta + tek glif "×"): "×1.91", "Pot ×1.00", "2×".
        /// </summary>
        public static string FormatMultiplier(float multiplier)
        {
            return "×" + multiplier.ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>Çarpanın sağ-sonek biçimi: 2 → "2×", 3.15 → "3.15×".</summary>
        public static string FormatTimes(float multiplier)
        {
            return multiplier.ToString("0.##", CultureInfo.InvariantCulture) + "×";
        }

        /// <summary>Bahis çarpanı ifadesi: 2 → "pays 2×".</summary>
        public static string FormatPays(float multiplier)
        {
            return "pays " + FormatTimes(multiplier);
        }

        public static string FormatPot(float multiplier)
        {
            return "Pot " + FormatMultiplier(multiplier);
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
