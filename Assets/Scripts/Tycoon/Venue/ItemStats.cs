using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Bir eşyanın House Edge'deki sayıları. Sayılar eşyanın ilk boyu içindir, büyüdükçe hepsi birlikte büyür.
    public class ItemStat
    {
        public string key; public int price, nightly; public float appeal, comfort, security, privacy;
        /// Yıpranıp bozulur mu? Rulette bozulan, çarkın ayarıdır.
        public bool breaks;
        /// Hangi mekândan itibaren satılır. 0: dükkânda yok.
        public int venue;
        /// Boyu ne olursa olsun fiyat bu aralıkta kalır. 0: sınır yok.
        public int least, most;
    }

    /// Eşya tablosu: fiyat, gecelik gider, cazibe, konfor, güvenlik, gizlilik, bozulma, mekân. Denge işi (#343) yalnız burayı ayarlar.
    /// Eski modların fiyatları Economy.cs içinde durur, buradan etkilenmez.
    public static class ItemStats
    {
        public static readonly ItemStat[] All =
        {
            // ---------- MASTER "Eşya kataloğu" ----------
            // Masaların buradaki cazibesi hesaba girmez: açık her oyunu NightNumbers.GameAppeal sayar (bkz. VenueStats.Adds).
            Row("hilo", 400, 0, 1, appeal: 2),
            Row("barbut", 1200, 0, 1, appeal: 2),
            Row("slot", 800, 15, 2, appeal: 2, breaks: true), // bir makinenin sayıları, sıradaki makine kadar katlanır
            Row("fortune", 1000, 5, 2, appeal: 3, breaks: true),
            Row("roulette", 3000, 0, 2, appeal: 6, breaks: true),
            Row("blackjack", 1500, 0, 2, appeal: 4),
            Row("bar", 900, 10, 1, comfort: 5),
            Row("aircon", 700, 25, 1, comfort: 6, breaks: true),
            Row("sofa", 400, 0, 1, comfort: 3),
            Row("chandelier", 1200, 10, 1, appeal: 5),
            Row("neon", 600, 10, 1, appeal: 6, privacy: -4, breaks: true),
            Row("plant", 100, 0, 1, appeal: 1, least: 100, most: 500),
            Row("painting", 200, 0, 1, appeal: 1.2f, least: 100, most: 500),
            Row("rug", 300, 0, 1, appeal: 1.8f, least: 100, most: 500),
            Row("camera", 900, 10, 1, security: 5, breaks: true),
            Row("safe", 1500, 0, 1), // soygunda kaybı yarıya indirir, onu #322 okur
            Row("jukebox", 800, 10, 1, appeal: 3, comfort: 2, breaks: true),

            // ---------- MASTER'da olmayanlar: başlangıç önerisi ----------
            Row("wc", 350, 5, 1, comfort: 2, breaks: true),
            Row("coats", 200, 0, 1, appeal: 1, comfort: 1),
            Row("register", 450, 0, 1, security: 2),
            Row("payphone", 250, 5, 1, appeal: 1, privacy: 1, breaks: true),
            Row("radio", 200, 5, 1, appeal: 1, comfort: 1, breaks: true),
            Row("tv", 400, 10, 1, appeal: 2, comfort: 1, breaks: true),

            Row("stool", 100, 0, 1, comfort: 1),
            Row("chair", 100, 0, 1, comfort: 1),
            Row("armchair", 250, 0, 1, comfort: 2),
            Row("round", 300, 0, 1, comfort: 2),
            Row("coffee", 150, 0, 1, comfort: 1),

            Row("tea", 250, 0, 1, comfort: 2),
            Row("barshelf", 300, 0, 1, appeal: 2),
            Row("cashier", 600, 0, 2, appeal: 1, security: 2),
            Row("chips", 250, 0, 2, appeal: 2),

            Row("stage", 1500, 10, 3, appeal: 6),
            Row("curtain", 500, 0, 3, appeal: 3),
            Row("piano", 1000, 0, 3, appeal: 4, comfort: 1),
            Row("mic", 150, 0, 3, appeal: 1),

            Row("lamp", 150, 0, 1, comfort: 1),
            Row("pendant", 100, 0, 1, comfort: 1),
            Row("soba", 250, 0, 1, comfort: 2),
            Row("crate", 50, 0, 1),
            Row("rope", 150, 0, 2, appeal: 1),
            Row("column", 250, 0, 2, appeal: 2),
            Row("dice", 300, 0, 2, appeal: 2),

            Row("sconce", 100, 0, 1, comfort: 1),
            Row("poster", 100, 0, 1, appeal: 1),
            Row("mirror", 200, 0, 1, appeal: 1),
            Row("clock", 100, 0, 1, comfort: 1),
            Row("suits", 250, 0, 2, appeal: 2),
            Row("drape", 200, 0, 1, comfort: 1),
            Row("pilaster", 200, 0, 3, appeal: 1),
            Row("led", 150, 5, 2, appeal: 1),

            // ---------- satılmayanlar ----------
            // Bölmeleri oda işi (#317) koyar ve bedelini oda fiyatından alır. Poker MASTER'ın dokuz oyununda yok.
            Row("poker", 0, 0, 0), Row("wall", 0, 0, 0), Row("glass", 0, 0, 0), Row("arch", 0, 0, 0),

            // ---------- MASTER "Eşya kataloğu": kendi kuralıyla oynanan makineler (#330) ----------
            Row("rocket", 1200, 20, 2, appeal: 4, breaks: true),
            Row("mines", 1000, 15, 2, appeal: 3, breaks: true),
            Row("videopoker", 900, 15, 3, appeal: 2, breaks: true),
        };

        static ItemStat Row(string key, int price, int nightly, int venue, float appeal = 0, float comfort = 0, float security = 0, float privacy = 0, bool breaks = false, int least = 0, int most = 0) =>
            new() { key = key, price = price, nightly = nightly, venue = venue, appeal = appeal, comfort = comfort, security = security, privacy = privacy, breaks = breaks, least = least, most = most };

        static readonly Dictionary<string, ItemStat> map = All.ToDictionary(r => r.key);
        /// Tabloda yoksa null.
        public static ItemStat Of(string type) => map.TryGetValue(type, out var r) ? r : null;

        /// Eşya ilk boyunun kaç katı? Fiyat, gider ve etkiler bununla çarpılır: küçüğünü alıp aynı etkiyi ucuza getirmek olmaz.
        public static float Size(ItemData d)
        {
            var r = Of(d.type); var def = Catalog.Get(d.type); if (r == null || def == null) return 1; float k = Mathf.Lerp(1, d.scale, .6f);
            if (d.type == "slot") k *= d.len; // sıradaki makine sayısı
            else if (d.type is not ("pendant" or "chandelier" or "pilaster")) { if (def.len != null) k *= d.len / def.len.def; if (def.wid != null) k *= d.wid / def.wid.def; } // bu üçünde ölçü, asıldığı yerin yüksekliğidir
            return r.most > 0 ? Mathf.Clamp(k, (float)r.least / r.price, (float)r.most / r.price) : k;
        }

        /// Dükkân fiyatı, 5 dolara yuvarlanır.
        public static int Price(ItemData d) => Of(d.type) is { } r ? Mathf.RoundToInt(r.price * Size(d) / 5) * 5 : 0;
        /// Bir gecelik gideri.
        public static int Nightly(ItemData d) => Of(d.type) is { } r ? Mathf.RoundToInt(r.nightly * Size(d)) : 0;
        /// Cazibe, konfor, güvenlik ya da gizliliğe katkısı. Tam sayıya yuvarlanır; etkisi olan eşya en az 1 verir.
        public static int Value(ItemData d, Mod mod)
        {
            if (Of(d.type) is not { } r) return 0; float v = mod == Mod.Appeal ? r.appeal : mod == Mod.Comfort ? r.comfort : mod == Mod.Security ? r.security : mod == Mod.Privacy ? r.privacy : 0; if (v == 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(v) * Size(d))) * (v < 0 ? -1 : 1);
        }
        public static bool Breaks(string type) => Of(type)?.breaks ?? false;
    }
}
