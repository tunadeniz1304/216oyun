using System.Collections.Generic;
using System.Linq;

namespace Casino.Tycoon
{
    /// Üst çubuktaki beş gösterge. Yalnız Game.I.Add ile değişir.
    public enum Stat { Cash, Reputation, Heat, Satisfaction, Trust }

    /// Göstergenin ekrandaki adı her yerde aynıdır: Trust tek başına değil "Customer trust" yazılır.
    public static class StatNames
    {
        public static string Of(Stat s) => s switch { Stat.Satisfaction => "Mood", Stat.Trust => "Customer trust", _ => s.ToString() };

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
        /// Üst çubuktaki beş ısı parçasının bittiği yerler: 30, 60 ve 80 eşikleri parça sınırıdır (#827).
        public static readonly float[] HeatParts = { 15, PoliceNumbers.RaidWarn, PoliceNumbers.RaidHot, PoliceNumbers.RaidDanger, 100 };
        /// Parçanın ne kadarı dolu (0-1)?
        public static float HeatFill(int part, float heat) => UnityEngine.Mathf.InverseLerp(part == 0 ? 0 : HeatParts[part - 1], HeatParts[part], heat);

        /// Isı bölgesi: 0 sakin (<30), 1 dikkat (30-59), 2 sıcak (60-79), 3 baskın tehlikesi (80+).
        public static int HeatZone(float heat) =>
            heat < PoliceNumbers.RaidWarn ? 0 : heat < PoliceNumbers.RaidHot ? 1 : heat < PoliceNumbers.RaidDanger ? 2 : 3;

        /// Sirenin hâli (#1156): 0 sönük, 1 kehribar kor, 2 kırmızı yanar, 3 alarm. Baskın sürerken ısı ne olursa olsun alarmdır.
        public static int Siren(float heat, bool raid) => raid ? 3 : HeatZone(heat);
        /// Üst şeritteki kasa: yeri sabittir, on milyonu (dar şeritte bir milyonu) geçince kısalır.
        public static string CashText(float cash, bool tight = false) => UnityEngine.Mathf.Abs(cash) < (tight ? 999999.5f : 9999999.5f) ? Lang.Money(cash) : $"{(cash < 0 ? "-" : "")}${Lang.Dec(UnityEngine.Mathf.Abs(cash) / 1e6f, tight ? "0.00" : "0.0")}M";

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
        public static string HeatNote(Game g) => (RaidFree(g) ? $" No raids on nights 1-{PoliceNumbers.SafeNights}." : RaidRisk.Tip(g)) + StaffAlert.Note(g);

        /// Memnuniyet bölgesi: 0 düşük (<60), 1 olağan (60-78), 2 yüksek (>78).
        public static int JoyZone(float joy) => joy < NightNumbers.JoyLow ? 0 : joy > NightNumbers.JoyHigh ? 2 : 1;

        /// Memnuniyet durumu yazısı.
        public static string JoyState(float joy) => JoyZone(joy) switch
        {
            0 => "Low",
            2 => "Happy",
            _ => "Okay"
        };

        /// Salonun gerçek misafir kapasitesi: açık masa koltukları (ünlü şarkıcı gecesinde kalabalıkla) + VIP oda koltukları.
        public static int GuestCapacity(IEnumerable<GameTable> tables, bool show = false)
        {
            if (tables == null) return 0;
            int seats = 0, vip = 0;
            foreach (var t in tables)
            {
                if (!t.open || t.seats <= 0) continue;
                if (t.vip) vip += t.seats; else seats += t.seats;
            }
            int room = show ? UnityEngine.Mathf.CeilToInt(seats * StarNumbers.Crowd) : seats;
            return NightNumbers.Capacity(room) + NightNumbers.Capacity(vip);
        }

        /// Şu an açık oyun koltukları: gece sürerken bu gecenin planı, gündüz kurulacak plan, o da yoksa mekân panelinin sayısı.
        public static int OpenSeatsNow(Game g)
        {
            if (g == null || g.Venue == null) return 0;
            if (g.Phase is Phase.Night or Phase.Closing && g.Find<NightShift>()?.Sim is { } sim)
            {
                int seats = 0;
                foreach (var t in sim.Plan.tables) if (t.open && t.seats > 0) seats += t.seats;
                return seats;
            }
            if (g.Find<NightShift>() is { } shift)
            {
                int seats = 0;
                foreach (var t in shift.Plan().tables) if (t.open && t.seats > 0) seats += t.seats;
                return seats;
            }
            return g.Find<VenueStats>() is { } vs ? UnityEngine.Mathf.RoundToInt(vs.Total(VenueStats.Five[2])) : 0;
        }

        /// Salondaki misafir ve gerçek salon kapasitesi (örn. 12 / 14).
        public static (int inside, int capacity) GuestsNow(Game g)
        {
            if (g == null || g.Venue == null) return (0, 0);
            if (g.Phase is Phase.Night or Phase.Closing && g.Find<NightShift>()?.Sim is { } sim)
                return (sim.Inside.Count, GuestCapacity(sim.Plan.tables, sim.Plan.show));
            if (g.Find<NightShift>() is { } shift)
            {
                var plan = shift.Plan();
                return (0, GuestCapacity(plan.tables, plan.show));
            }
            int openSeats = g.Find<VenueStats>() is { } vs ? UnityEngine.Mathf.RoundToInt(vs.Total(VenueStats.Five[2])) : 0;
            return (0, NightNumbers.Capacity(openSeats));
        }

        /// Misafir göstergesinin ipucu: kaç açık oyun koltuğu var.
        public static string GuestsTip(Game g)
        {
            if (g == null || g.Venue == null)
                return "Guests: people inside tonight out of hall capacity. More seats let more guests come in.";
            int seats = OpenSeatsNow(g);
            string seatText = seats == 1 ? "1 open seat" : $"{seats} open seats";
            return $"Guests: people inside tonight out of hall capacity ({seatText}). More seats let more guests come in.";
        }

        /// Mekân kademesine göre arayüz tema sınıfı: 1 kahvehane, 2 kulüp, 3 kumarhane.
        public static string VenueTheme(int tier) => tier switch
        {
            2 => "venue-club",
            3 => "venue-casino",
            _ => "venue-coffee"
        };

        /// Soldaki rayın sırası, yukarıdan aşağı (#828). Burada olmayan düğme sona eklenir.
        public static readonly string[] Rail = { "City map", "Staff", "Rooms", "Venue", "Loans", "Ranking", "Stats", "Career" };
        public static int RailPlace(string text) => System.Array.IndexOf(Rail, text) is >= 0 and var i ? i : Rail.Length;
        /// Chip'in altında yazan ad.
        public static string RailName(string text) => text == "City map" ? "Map" : text;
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
