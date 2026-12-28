using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Bir eşyanın House Edge'deki sayıları. Slotta sayılar tek makine içindir.
    public class ItemStat
    {
        public string key; public int price, nightly; public float appeal, comfort, security, privacy;
        /// Yıpranıp bozulur mu? Rulette bozulan, çarkın ayarıdır.
        public bool breaks;
        /// Hangi mekândan itibaren satılır. 0: dükkânda yok.
        public int venue;
        /// Kaç tanesi mekâna değer katar? 0: hepsi. Fazlası durur ama eklemez (#977).
        public int most;
        /// Kumarhanedeki fiyatının öteki mekânlardakine katı (#685).
        public float casino = 1;
    }

    /// Eşya tablosu: fiyat, gecelik gider, cazibe, konfor, güvenlik, gizlilik, bozulma, mekân. Denge işi (#343) yalnız burayı ayarlar.
    /// Yeni eşyaların sayıları kendi ItemPack dosyasından gelir (ItemPacks.cs). Eski modların fiyatları Economy.cs içinde durur, buradan etkilenmez.
    public static class ItemStats
    {
        static readonly ItemStat[] builtIn =
        {
            // ---------- MASTER "Eşya kataloğu" ----------
            // Masaların buradaki cazibesi hesaba girmez: açık her oyunu NightNumbers.GameAppeal sayar (bkz. VenueStats.Adds).
            // Kumarhanede üç ucuz oyun pahalanır, rulet ucuzlar (#685): fiyat sabitken orada barbut bir gecede, rulet üç gecede bedelini çıkarıyordu, pahalı masanın karşılığı kalmıyordu.
            // 2. mekânda ucuz kalırlar: taşınan oyuncunun kasası boştur, ilk masalarını bunlarla kurar. Barbut orada 1.500 dolarken borçsuz temkinlinin kumarhaneye geçişi %89'dan %39'a indi (docs/DENGE.md).
            Row("hilo", 400, 0, 1, appeal: 2, casino: 2),
            Row("barbut", 600, 0, 1, appeal: 2, casino: 2.5f), // borçsuz temkinli oyuncu 2. günde kredi çekmeden alabilsin (#562)
            Row("slot", 800, 15, 2, appeal: 2, breaks: true), // bir makinenin sayıları, sıradaki makine kadar katlanır
            Row("fortune", 1000, 5, 2, appeal: 3, breaks: true, casino: 1.5f),
            Row("roulette", 3000, 0, 2, appeal: 6, breaks: true, casino: .75f),
            Row("blackjack", 1500, 0, 2, appeal: 4),
            Row("poker", 4000, 0, 3, appeal: 7),
            Row("bar", 900, 10, 1, comfort: 5),
            Row("aircon", 700, 25, 1, comfort: 6, breaks: true),
            Row("sofa", 400, 0, 1, comfort: 3),
            Row("chandelier", 1200, 10, 1, appeal: 5),
            Row("neon", 600, 10, 1, appeal: 6, privacy: -4, breaks: true),
            // Küçük süsler puan başına $100 (#506). Fiyat değil puan arttı: fiyat inseydi eski kayıttaki resim, ayna ve halının satış değeri de inerdi.
            Row("plant", 100, 0, 1, appeal: 1),
            Row("painting", 200, 0, 1, appeal: 2),
            Row("rug", 300, 0, 1, appeal: 3),
            Row("camera", 900, 10, 2, security: 5, breaks: true), // 1. mekânda satılmaz (#993)
            Row("safe", 1500, 0, 1), // soygunda kaybı yarıya indirir, onu #322 okur
            Row("jukebox", 800, 10, 1, appeal: 3, comfort: 2, breaks: true),

            // ---------- MASTER'da olmayanlar: başlangıç önerisi ----------
            Row("wc", 350, 5, 1, comfort: 4, breaks: true),
            Row("coats", 200, 0, 1, appeal: 1, comfort: 1),
            Row("register", 450, 0, 1, security: 2),
            Row("payphone", 250, 5, 1, appeal: 1, privacy: 1, breaks: true),
            Row("radio", 200, 5, 1, appeal: 1, comfort: 1, breaks: true),
            Row("tv", 400, 10, 1, appeal: 2, comfort: 1, breaks: true),

            // Yalnız konfor veren eşya puan başına en çok tabure kadar tutar (#545). #506'daki gibi fiyat değil puan arttı: eski kayıttakiler değer kaybetmez.
            Row("stool", 100, 0, 1, comfort: 1),
            Row("chair", 100, 0, 1, comfort: 1),
            Row("armchair", 250, 0, 1, comfort: 3),
            Row("round", 300, 0, 1, comfort: 3),
            Row("coffee", 150, 0, 1, comfort: 2),

            Row("tea", 250, 0, 1, comfort: 3),
            Row("barshelf", 300, 0, 1, appeal: 2),
            Row("cashier", 600, 0, 2, appeal: 1, security: 2),
            Row("chips", 250, 0, 2, appeal: 2),

            Row("stage", 1500, 10, 3, appeal: 6),
            Row("curtain", 500, 0, 3, appeal: 3),
            Row("piano", 1000, 0, 3, appeal: 4, comfort: 1),
            Row("mic", 150, 0, 3, appeal: 1),

            Row("lamp", 100, 0, 1, comfort: 1),
            Row("pendant", 100, 0, 1, comfort: 1),
            Row("soba", 250, 0, 1, comfort: 3),
            Row("crate", 50, 0, 1),
            Row("rope", 150, 0, 2, appeal: 1),
            Row("column", 250, 0, 2, appeal: 2),
            Row("dice", 300, 0, 2, appeal: 2),

            Row("sconce", 100, 0, 1, comfort: 1),
            Row("poster", 100, 0, 1, appeal: 1),
            Row("mirror", 200, 0, 1, appeal: 2),
            Row("clock", 100, 0, 1, comfort: 1),
            Row("suits", 250, 0, 2, appeal: 2),
            Row("drape", 200, 0, 1, comfort: 2),
            Row("pilaster", 200, 0, 3, appeal: 1),
            Row("led", 150, 5, 2, appeal: 1),

            // ---------- satılmayanlar ----------
            // Bölmeleri oda işi (#317) koyar ve bedelini oda fiyatından alır.
            Row("wall", 0, 0, 0), Row("glass", 0, 0, 0), Row("arch", 0, 0, 0),

            // Hedef ödülleri (Trophies): salona kendileri asılır.
            Row(Trophies.Cup, 0, 0, 0, appeal: 3), Row(Trophies.Whale, 0, 0, 0, appeal: 3), Row(Trophies.Key, 0, 0, 0, appeal: 3),
            Row(Trophies.Board, 0, 0, 0), // rozetlerin oyuna etkisi yok (#672)
            Row(Trophies.Memories, 0, 0, 0), // duvardaki hatıraların oyuna etkisi yok (#824)

            // ---------- MASTER "Eşya kataloğu": kendi kuralıyla oynanan makineler (#330) ----------
            Row("rocket", 1200, 20, 2, appeal: 4, breaks: true),
            Row("mines", 1000, 15, 2, appeal: 3, breaks: true),
            Row("videopoker", 700, 15, 3, appeal: 2, breaks: true),
            Row("plinko", 1100, 15, 2, appeal: 5, breaks: true), // #837, öneri: roketten az kazandırır, ucuzdur

            // ---------- gece kulübünün eşyaları (#555): başlangıç önerisi ----------
            Row("dancepad", 800, 10, 2, appeal: 5),
            Row("dj", 900, 10, 2, appeal: 5),
            Row("loca", 500, 0, 2, comfort: 5),
        };

        static ItemStat Row(string key, int price, int nightly, int venue, float appeal = 0, float comfort = 0, float security = 0, float privacy = 0, bool breaks = false, float casino = 1) =>
            new() { key = key, price = price, nightly = nightly, venue = venue, appeal = appeal, comfort = comfort, security = security, privacy = privacy, breaks = breaks, casino = casino };

        static ItemStat[] all; static int packsVersion = -1; static Dictionary<string, ItemStat> map;
        /// Bütün eşyaların sayıları: var olanların ardından paketler sırayla.
        public static ItemStat[] All
        {
            get
            {
                if (packsVersion == ItemPacks.Version) return all;
                packsVersion = ItemPacks.Version;
                var list = new List<ItemStat>(builtIn);
                foreach (var pack in ItemPacks.All)
                {
                    var r = pack.MakeStats();
                    r.key = pack.Key; r.venue = pack.Venue;
                    list.Add(r);
                }
                map = list.ToDictionary(r => r.key);
                return all = list.ToArray();
            }
        }
        /// Tabloda yoksa null.
        public static ItemStat Of(string type) { _ = All; return map.TryGetValue(type, out var r) ? r : null; }

        /// Tablodaki sayı kaç kere sayılır? Slot sırasında makine sayısı, başka her eşyada 1: boy fiyatı ve etkiyi değiştirmez (#411).
        static float Units(ItemData d) => d.type == "slot" ? d.len : 1;

        /// Bulunduğumuz mekândaki dükkân fiyatı, 5 dolara yuvarlanır.
        public static int Price(ItemData d) => Price(d, Game.I?.Venue?.tier ?? 1);
        public static int Price(ItemData d, int tier) => Of(d.type) is { } r ? Mathf.RoundToInt(r.price * (tier >= 3 ? r.casino : 1) * Units(d) / 5) * 5 : 0;
        /// O mekânda satılan, krupiyeli en ucuz oyunun fiyatı.
        public static int CheapestTable(int tier) => HouseEdge.Games.Where(x => HouseEdge.NeedsDealer(x.key) && Of(x.key) is { venue: > 0 } r && r.venue <= tier && !VenueDefs.LeftBehind(x.key, tier)).Min(x => Price(Catalog.Get(x.key).NewData(), tier));
        /// Kumarhanede fiyatı sonradan değişen eşya, eski kayıtta ilk fiyatıyla defterdedir (Economy.Worth). Satış değeri değişmesin diye defter yeni fiyata geçer.
        public static void Reprice(ItemData d)
        {
            if (System.Array.Exists(ItemPacks.All, p => p.Key == d.type)) return; // paketle gelenin fiyatı baştan böyledir (#1010): kulüpten getirilen cam bar yüklenince değerlenmesin
            if (d.basis > 0 && d.basis == Price(d, 1)) d.basis = Price(d);
        }
        /// Bir gecelik gideri.
        public static int Nightly(ItemData d) => Of(d.type) is { } r ? Mathf.RoundToInt(r.nightly * Units(d)) : 0;
        /// Cazibe, konfor, güvenlik ya da gizliliğe katkısı. Tam sayıya yuvarlanır; etkisi olan eşya en az 1 verir.
        public static int Value(ItemData d, Mod mod)
        {
            if (Of(d.type) is not { } r) return 0; float v = mod == Mod.Appeal ? r.appeal : mod == Mod.Comfort ? r.comfort : mod == Mod.Security ? r.security : mod == Mod.Privacy ? r.privacy : 0; if (v == 0) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(v) * Units(d))) * (v < 0 ? -1 : 1);
        }
        // ---------- kullanılan süsler (#914) ----------
        /// Müşterinin yanına gidip dinlediği ya da baktığı süsler ve kartında yazan. Başka süse kimse uğramaz: null.
        public static string Enjoyed(string type) => type switch
        {
            "jukebox" => "Listened to the jukebox",
            "radio" or "transistorradio" => "Listened to the radio",
            "tv" or "crttv" => "Watched TV",
            "painting" or "sunsetpainting" => "Admired a painting",
            "vinylwall" => "Browsed the records",
            StaffHelp.Board => "Checked the last roulette numbers",
            _ => null
        };
        /// Müzik çalan süs: gürültüden kaçan uğramaz.
        public static bool Plays(string type) => type is "jukebox" or "radio" or "transistorradio";
        /// Uğrayanın keyfine kattığı.
        public static float EnjoyMood(string type) => Enjoyed(type) == null ? 0 : Plays(type) || type is "tv" or "crttv" ? NightNumbers.ShowMood : NightNumbers.PictureMood;

        public static bool Breaks(string type) => Of(type)?.breaks ?? false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() { all = null; packsVersion = -1; map = null; }
    }
}
