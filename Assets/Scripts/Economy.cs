using UnityEngine;

namespace Casino
{
    /// Hikâye modundaki bütün sayılar burada. Dengeyi değiştirmek için tek dosya yeter.
    public static class Economy
    {
        public const int Nights = 7; public const float Goal = 10000, StartCash = 1500;
        public const float NightLen = 110, FirstNightLen = 70, BetEvery = 1.9f, DrinkCost = 4, Rent = 150, RoomPerM2 = 14;
        // Arka Odadan Saraya, birinci bölüm
        public const float RiseStart = 1500, RiseDebt = 4000, RiseRent = 60; public static float RiseLen(int night) => night == 1 ? 78 : 96;
        /// Haydar'a yollanan zarfın bedeli her seferinde artar.
        public static float Envelope(int used) => 150 + used * 75;
        /// Arka odada masa kuralı: 0 cömert, 1 sert.
        public static (string soft, string hard) Rule(string type) => type switch { "hilo" => ("Eşitte para iade", "Eşitte kasa alır"), "barbut" => ("7’de yarısı iade", "7 gelirse hepsi kasanın"), _ => ("", "") };
        /// Eşyanın açıldığı bölüm; 0 ise hikâyede yok.
        public static int Chapter(ItemDef d) => d.key switch { "hilo" or "barbut" => 1, "fortune" or "roulette" or "blackjack" or "slot" or "bar" or "barshelf" or "cashier" or "chips" or "neon" or "rope" or "column" or "sofa" or "led" or "suits" or "dice" => 2, "poker" or "stage" or "curtain" or "piano" or "mic" or "pilaster" => 3, "wall" or "glass" or "arch" => 0, _ => 1 };
        public static bool InShop(ItemDef d) => !Story.On || (Story.Rise ? Chapter(d) > 0 : d.key is not ("hilo" or "barbut" or "fortune"));
        public static bool Locked(ItemDef d) => Story.Rise && Chapter(d) > Story.I.d.chapter;

        public static float Wage(Role r) => Story.Rise ? r switch { Role.Dealer => 25, Role.Bartender => 20, Role.Waiter => 30, Role.Guard => 45, _ => 30 } : r switch { Role.Dealer => 45, Role.Cashier => 35, Role.Bartender => 40, Role.Pianist or Role.Singer => 50, Role.Waiter => 40, Role.Guard => 60, _ => 0 };

        public static bool IsGame(ItemData d) => d.type is "roulette" or "blackjack" or "poker" or "slot" or "hilo" or "barbut" or "fortune";
        public static bool CanRig(ItemData d) => d.type is "roulette" or "blackjack" or "slot";
        /// Hilenin açıldığı gece.
        public static int RigNight(string type) => type switch { "roulette" => 2, "blackjack" => 3, "slot" => 4, _ => 99 };
        public static string RigName(string type) => type switch { "roulette" => "Mıknatıslı çark", "blackjack" => "İşaretli kart", "slot" => "“Az kaldı” ayarı", _ => "" };

        /// Kasa payı: 100 dolarlık bahiste ortalama kaç dolar kasada kalır.
        public static float Edge(ItemData d) => d.type switch { "roulette" => d.rig ? .25f : .11f, "blackjack" => d.rig ? .22f : .09f, "slot" => d.rig ? .29f : .155f, "hilo" => d.rule == 1 ? .135f : .085f, "barbut" => d.rule == 1 ? .165f : .11f, "fortune" => .16f, _ => .09f };

        /// Misafirin kazancı (+) ya da kaybı (-). Pokerde masa sadece komisyon alır.
        public static float Play(string type, float bet, float edge)
        {
            if (type == "poker") return -bet * edge; float m = type switch { "slot" => Random.value < .12f ? 6 : 2, "roulette" => Random.value < .1f ? 4 : 1, _ => Random.value < .15f ? 1.5f : 1 };
            return Random.value < (1 - edge) / (m + 1) ? bet * m : -bet;
        }

        /// House Edge'de fiyatı bir sistem veriyorsa o, vermiyorsa bu tablo geçerlidir.
        public static float Price(ItemData d) => GameMode.HouseEdge && Tycoon.Game.I.PriceOf(d) is { } p ? p : OldPrice(d);
        static float OldPrice(ItemData d)
        {
            float l = d.len, w = d.wid, p = d.type switch
            {
                "hilo" => 400 + (l - 1.8f) * 160 + (w - 1.1f) * 100, "barbut" => 1200 + (l - 2.2f) * 260 + (w - 1.2f) * 140, "fortune" => 900 + (l - 1.8f) * 200, "tea" => 90 * l, "pendant" => 45, "soba" => 110, "crate" => d.variant == 1 ? 45 : 25, "poster" => 20 + 15 * l,
                "roulette" => 800 + (l - 2.8f) * 260 + (w - 1.3f) * 150, "blackjack" => 550 + (l - 2.2f) * 220 + (w - 1.3f) * 120, "poker" => 600 + (l - 2.6f) * 200 + (w - 1.4f) * 120, "slot" => 190 * l,
                "stool" => 20, "chair" => 25, "armchair" => 80, "sofa" => 70 * l, "round" => 110 * Mathf.Max(.7f, l), "coffee" => 55 * l, "bar" => 170 * l, "barshelf" => 80 * l, "cashier" => 110 * l, "safe" => 180, "chips" => 90,
                "stage" => 22 * l * w, "curtain" => 80 * l, "piano" => 420, "mic" => 60, "plant" => 40, "lamp" => 60, "rope" => 20 * l, "rug" => 11 * l * w, "column" => 90, "dice" => 140,
                "sconce" => 35, "painting" => 45 + 55 * l * w, "mirror" => 70 * l * w + 20, "clock" => 30, "neon" => 120 * l, "suits" => 45 * l, "tv" => 110 * l, "drape" => 40 * l, "pilaster" => 50, "led" => 30 * l, "wall" => 25 * l, "glass" => 40 * l, "arch" => 50 * l, _ => 50
            };
            return Mathf.Max(5, Mathf.Round(p * Mathf.Lerp(1, d.scale, .6f) / 5) * 5);
        }

        /// Bugünkü satış değeri. Bugün alınan tam fiyatına, eskiler yarı fiyatına geri verilir.
        public static float Worth(ItemData d) { float now = Mathf.Max(0, d.book + Price(d) - d.basis); return d.paid > 0 ? Mathf.Min(now, d.paid) : now; }
        public static float Worth(RoomData r) => Mathf.Max(0, r.book + r.w * r.d * RoomPerM2 - r.basis);
        public static float Worth(LayoutData l) { float s = Worth(l.room); foreach (var i in l.items) s += Worth(i); return s; }
        static void Age(ItemData i) { i.book = Worth(i) * (i.basis == 0 ? .5f : 1); i.basis = Price(i); }
        public static void Age(LayoutData l) { foreach (var i in l.items) Age(i); foreach (var i in l.box) Age(i); l.room.book = Worth(l.room) * (l.room.basis == 0 ? .5f : 1); l.room.basis = l.room.w * l.room.d * RoomPerM2; }

        /// Dekorun çekiciliği: oyun masaları hariç eşyaların değerinden, giderek azalan etkiyle.
        public static float Appeal(LayoutData l) { float s = 0; foreach (var i in l.items) if (!IsGame(i) && i.type is not ("wall" or "clock" or "cashier")) s += Price(i); return Mathf.Sqrt(s) * .42f; }
        public static int GameSeats(World w) { int n = 0; foreach (var p in w.items.Values) if (IsGame(p.data)) foreach (var s in p.seats) if (!s.IsStaff) n++; return n; }
        public static int Guests(World w, float trust) { int seats = GameSeats(w); if (Story.Rise) return Mathf.Clamp(Mathf.RoundToInt((5 + Appeal(w.data) * .7f) * (.25f + trust / 65) * Story.I.CrowdFactor), seats > 0 ? 3 : 0, Mathf.RoundToInt(seats * 1.2f) + 2); return Mathf.Clamp(Mathf.RoundToInt((7 + Appeal(w.data)) * (.45f + trust / 100)), seats > 0 ? 3 : 0, Mathf.Min(60, Mathf.RoundToInt(seats * 1.25f) + 2)); }

        public static string Money(float v) => Lang.English ? Lang.Money(v) : (v < 0 ? "-" : "") + Mathf.Abs(Mathf.Round(v)).ToString("#,0", System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) + " $";
    }
}
