using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Üst çubuktaki beş gösterge. Yalnız Game.I.Add ile değişir.
    public enum Stat { Cash, Reputation, Heat, Satisfaction, Trust }

    /// Göstergenin ekrandaki adı her yerde aynıdır: Trust tek başına değil "Customer trust" yazılır.
    public static class StatNames
    {
        public static string Of(Stat s) => s == Stat.Trust ? "Customer trust" : s.ToString();

        /// "Customer trust +4", "Deniz loyalty −1"
        public static string Say(StatChange c) => c.label != null ? c.ToString() : Of(c.stat) + c.ToString()[c.Name.Length..];

        /// Tek cümle: "Customer trust −2, reputation −1." Değişen yoksa boş.
        public static string Say(List<StatChange> list)
        {
            if (list.Count == 0) return "";
            string text = string.Join(", ", list.Select(Say)).ToLowerInvariant();
            return char.ToUpperInvariant(text[0]) + text[1..] + ".";
        }
    }

    public enum TrustLevel { Low, Medium, High }

    /// Üst çubuk eşikleri, metin durumları, misafir sayacı ve mekân arayüz teması (#674).
    /// Bütün eşikler mevcut tek sabit kaynaklarından (RaidRisk, NightNumbers, Tuning) okunur.
    public static class GaugeInfo
    {
        public static float[] HeatThresholds => RaidRisk.Thresholds;
        public static readonly float[] JoyThresholds = { NightNumbers.JoyLow, NightNumbers.JoyHigh };
        public static readonly float[] TrustThresholds = { Tuning.TrustLow, Tuning.TrustHigh };

        /// Isı bölgesi: 0 sakin (<30), 1 dikkat (30-59), 2 sıcak (60-79), 3 baskın tehlikesi (80+).
        public static int HeatZone(float heat) =>
            heat < PoliceNumbers.RaidWarn ? 0 : heat < PoliceNumbers.RaidHot ? 1 : heat < PoliceNumbers.RaidDanger ? 2 : 3;

        /// Isı durumu yalnız renkle değil yazıyla da söylenir. 80'de bile baskın kesin değildir (%18): yazı tehlikeyi söyler, baskın geldi demez (#729).
        /// safe: bu gece baskın gelemez. O zaman yüksek ısı bile "Safe" yazar.
        public static string HeatState(float heat, bool safe = false) => HeatZone(heat) switch
        {
            0 => "Calm",
            _ when safe => "Safe",
            1 => "Watch",
            2 => "Hot",
            _ => "Danger"
        };

        /// İlk gecelerde baskın olmaz.
        public static bool RaidFree(Game g) => g.Night <= PoliceNumbers.SafeNights;

        /// Isı göstergesinin ipucuna eklenen cümle: ilk gecelerde neden güvende olduğu, sonra bu gecenin gerçek şansı.
        public static string HeatNote(Game g) => RaidFree(g) ? $" No raids on nights 1-{PoliceNumbers.SafeNights}." : RaidRisk.Tip(g);

        /// Memnuniyet bölgesi: 0 düşük (<60), 1 olağan (60-78), 2 yüksek (>78).
        public static int JoyZone(float joy) => joy < NightNumbers.JoyLow ? 0 : joy > NightNumbers.JoyHigh ? 2 : 1;

        /// Memnuniyet durumu yazısı.
        public static string JoyState(float joy) => JoyZone(joy) switch
        {
            0 => "Low",
            2 => "Happy",
            _ => "Okay"
        };

        /// Güvenin üç parçalı çubuktaki dolu parça sayısı (1-3).
        public static int TrustSegments(TrustLevel level) => level switch
        {
            TrustLevel.Low => 1,
            TrustLevel.Medium => 2,
            _ => 3
        };

        /// Salondaki misafir ve açık oyun koltuğu sayısı (örn. 25 / 36).
        public static (int inside, int seats) GuestsNow(Game g)
        {
            if (g == null || g.Venue == null) return (0, 0);
            if (g.Phase is Phase.Night or Phase.Closing && g.Find<NightShift>()?.Sim is { } sim)
            {
                int inside = 0;
                foreach (var _ in sim.Inside) inside++;
                int seats = 0;
                foreach (var t in sim.Plan.tables) if (t.open) seats += t.seats;
                return (inside, seats);
            }
            int openSeats = g.Find<VenueStats>() is { } vs ? UnityEngine.Mathf.RoundToInt(vs.Total(VenueStats.Five[2])) : 0;
            return (0, openSeats);
        }

        /// Mekân kademesine göre arayüz tema sınıfı: 1 kahvehane, 2 kulüp, 3 kumarhane.
        public static string VenueTheme(int tier) => tier switch
        {
            2 => "venue-club",
            3 => "venue-casino",
            _ => "venue-coffee"
        };

        /// Gündüz düğmesinin yerleştirileceği alan: harita, sıralama, dün gece ya da alt çubuk.
        public static string MenuZoneOf(string text) => text switch
        {
            "City map" => "map",
            "Ranking" => "rank",
            "Last night" => "last",
            _ => "dock"
        };
    }

    /// Oyunun içinde bulunduğu bölüm. Sıra: Map → Day → Night → Closing → Report → Day ...
    public enum Phase
    {
        /// Şehir haritası. Yeni oyun burada başlar, gündüzden de açılır.
        Map,
        /// Gündüz: eşya alınır, personel tutulur. Zaman işlemez.
        Day,
        /// Kapılar açık, saat işliyor.
        Night,
        /// Saat doldu, müşteriler çıkıyor.
        Closing,
        /// Gecenin raporu.
        Report,
        /// Oyun bitti ya da 60. gece doldu.
        Over
    }
}
