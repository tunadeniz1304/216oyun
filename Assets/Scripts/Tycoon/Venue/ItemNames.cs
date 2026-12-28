using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Paketlerin kartında kullandığı sekme ve ölçü adları. Tycoon dosyalarında Türkçe yazı bulunmaz (LangScreenTests), o yüzden burada dururlar.
    public static class PackWords
    {
        public static string Equipment => Catalog.Categories[8];
        public static string Divider => Catalog.Categories[7];
        public const string Seating = "Oturma", Decor = "Dekor", BarAndCash = "Bar ve Kasa", WallDecor = "Duvar Süsü";
        public const string Length = "Uzunluk", Width = "Genişlik", Cloth = "Kumaş", Wood = "Ahşap", Frame = "Çerçeve", Light = "Işık", Body = "Gövde";
    }

    /// Eşya adlarının, ölçülerin ve seçeneklerin İngilizcesi. Catalog.cs içindeki Türkçe durur: eski modlar onu gösterir.
    /// Yeni eşyanın İngilizce adını kendi ItemPack dosyası verir (ItemPacks.cs); var olanlar burada durur.
    public static class ItemNames
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Register() => Lang.Add(Words);

        /// Eşyanın cümle içindeki İngilizce adı: "The air conditioner has stopped."
        public static string InText(ItemData d) => d.type switch
        {
            "slot" => d.len > 1 ? "row of slots" : "slot machine",
            "wc" => d.variant == 0 ? "sink" : "toilet",
            _ => System.Array.Find(Words, w => w.tr == Catalog.Get(d.type).name).en.ToLowerInvariant()
        };

        /// Aynı türün hepsinin adı: "Apply to all roulette tables"
        public static string Plural(ItemData d) => d.type switch
        {
            "slot" => "slot machines",
            "wc" => "sinks and toilets",
            "fortune" => "wheels of fortune",
            "barshelf" => "bottle shelves",
            "jukebox" => "jukeboxes",
            "dice" or "suits" => InText(d),
            _ => InText(d) + "s"
        };

        static (string tr, string en)[] words; static int packsVersion = -1;
        /// Bütün sözcükler: var olanların ardından paketlerin İngilizce adları.
        public static (string tr, string en)[] Words
        {
            get
            {
                if (packsVersion == ItemPacks.Version) return words;
                packsVersion = ItemPacks.Version;
                var list = new List<(string tr, string en)>(builtIn);
                foreach (var pack in ItemPacks.All)
                {
                    string name = pack.EnglishName;
                    if (!string.IsNullOrEmpty(name) && !list.Exists(w => w.tr == name)) list.Add((name, name));
                }
                return words = list.ToArray();
            }
        }

        static readonly (string tr, string en)[] builtIn =
        {
            ("Donanım", "Equipment"),

            // eşyalar
            ("Rulet Masası", "Roulette table"), ("Blackjack Masası", "Blackjack table"), ("Poker Masası", "Poker table"), ("Hi-Lo Masası", "Hi-Lo table"), ("Barbut Masası", "Street craps table"), ("Çarkıfelek", "Wheel of fortune"), ("Slot Sırası", "Slot machines"),
            ("Tabure", "Stool"), ("Sandalye", "Chair"), ("Berjer", "Armchair"), ("Kanepe", "Sofa"), ("Yuvarlak Masa", "Round table"), ("Sehpa", "Coffee table"),
            ("Bar Tezgâhı", "Bar counter"), ("Çay Ocağı", "Tea stove"), ("İçki Rafı", "Bottle shelf"), ("Kasa Bankosu", "Cashier desk"), ("Çelik Kasa", "Steel safe"), ("Çip Vitrini", "Chip display"), ("Yazar Kasa", "Cash register"),
            ("Sahne Platformu", "Stage platform"), ("Sahne Perdesi", "Stage curtain"), ("Piyano", "Piano"), ("Mikrofon", "Microphone"),
            ("Saksı Bitkisi", "Potted plant"), ("Ayaklı Lamba", "Floor lamp"), ("Sarkıt Lamba", "Hanging lamp"), ("Soba", "Stove"), ("Tahta Kasa", "Wooden crate"), ("Şerit Bariyer", "Rope barrier"), ("Halı", "Rug"), ("Sütun", "Column"), ("Dev Zarlar", "Giant dice"), ("Avize", "Chandelier"), ("Müzik Kutusu", "Jukebox"), ("Kasetli Radyo", "Cassette radio"),
            ("Aplik", "Wall lamp"), ("Tablo", "Painting"), ("Afiş", "Poster"), ("Ayna", "Mirror"), ("Saat", "Clock"), ("Neon Tabela", "Neon sign"), ("Kart Sembolleri", "Card suits"), ("Televizyon", "Television"), ("Duvar Perdesi", "Wall curtain"), ("Duvar Sütunu", "Wall column"), ("Işık Şeridi", "Light strip"),
            ("Ara Duvar", "Partition wall"), ("Cam Bölme", "Glass wall"), ("Geçit", "Archway"),
            ("Klima", "Air conditioner"), ("Güvenlik Kamerası", "Security camera"), ("Jetonlu Telefon", "Payphone"), ("Lavabo ve WC", "Sink and WC"), ("Vestiyer", "Coat check"),
            ("Roket Makinesi", "Rocket machine"), ("Mayın Makinesi", "Mines machine"), ("Video Poker Makinesi", "Video poker machine"), ("Plinko Duvarı", "Plinko wall"),
            ("Altın Kupa", "Gold cup"), ("Altın Balina", "Gold whale"), ("Altın Anahtar", "Gold key"),
            ("Işıklı Pist", "Lit dance floor"), ("DJ Kabini", "DJ booth"), ("Loca", "Club booth"), ("Rozet Çerçevesi", "Badge frame"), ("İlk Gece", "First night"),

            // ölçüler ve seçenek başlıkları
            ("Uzunluk", "Length"), ("Genişlik", "Width"), ("Yükseklik", "Height"), ("Çap", "Diameter"), ("Makine sayısı", "Machines"),
            ("Kumaş", "Cloth"), ("Ahşap", "Wood"), ("Çerçeve", "Frame"), ("Gövde", "Body"), ("Saksı", "Pot"), ("Işık", "Light"), ("Şapka", "Shade"), ("Kenar", "Border"), ("Taş", "Stone"), ("Renk 1", "Colour 1"), ("Renk 2", "Colour 2"), ("Duvar", "Wall"), ("Fayans", "Tiles"),
            ("Oturma", "Seating"), ("Oyun", "Game"), ("Tür", "Type"), ("Biçim", "Shape"), ("Resim", "Picture"), ("Yazı", "Text"), ("Yön", "Direction"),

            // seçenekler
            ("Lucky 7", "Lucky 7"), ("Joker", "Joker"), ("Gold Rush", "Gold Rush"), ("Diamond", "Diamond"), ("Karışık", "Mixed"),
            ("Palmiye", "Palm"), ("Yuvarlak", "Round"), ("Sivri", "Pointed"), ("Tek", "Single"), ("Yığın", "Stack"), ("Fıçı", "Barrel"), ("Köşeli", "Square"), ("Oval", "Oval"), ("Kapalı", "Closed"), ("Açık", "Open"),
            ("Gün batımı", "Sunset"), ("Soyut", "Abstract"), ("Gece", "Night"), ("Kupa ası", "Ace of hearts"), ("Deniz", "Sea"), ("Çiçek", "Flowers"), ("Kedi", "Cat"), ("Art deco", "Art deco"), ("Derbi", "Derby"), ("Vapur", "Ferry"), ("Gazoz", "Soda"),
            ("Casino", "Casino"), ("Jackpot", "Jackpot"), ("VIP", "VIP"), ("Bar", "Bar"), ("Poker", "Poker"), ("Hoş geldin", "Welcome"),
            ("Düz", "Straight"), ("Sola", "Left"), ("Sağa", "Right"), ("Lavabo", "Sink"), ("Klozet", "Toilet"),

            // zeminler (salon panelinde seçilir)
            ("Erik halı", "Plum carpet"), ("Kırmızı halı", "Red carpet"), ("Lacivert halı", "Navy carpet"), ("Yeşil halı", "Green carpet"), ("Parke", "Parquet"), ("Mermer", "Marble"), ("Karo", "Tiles"), ("Eski tahta", "Old planks"), ("Dans pisti", "Dance floor"), ("Siyah mermer", "Black marble"), ("Koyu parke", "Dark parquet"), ("Kumarhane halısı", "Casino carpet"),
            ("Kızıl kıvrım halı", "Swirl carpet"), ("Altın yıldızlı halı", "Gold star carpet"), ("Lacivert yıldızlı halı", "Blue star carpet"), ("Madalyonlu halı", "Medallion carpet"), ("Kartlı halı", "Cards carpet"), ("Sekizgenli halı", "Octagon carpet"), ("Halkalı halı", "Rings carpet"), ("Dalgalı halı", "Waves carpet"), ("Yelpazeli halı", "Fans carpet"), ("Retro halı", "Retro carpet"),
        };
    }
}
