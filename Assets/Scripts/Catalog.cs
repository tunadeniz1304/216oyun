using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Oyundaki bütün eşyaların listesi. Var olan eşyalar burada durur; yeni eşya kendi ItemPack dosyasından gelir (ItemPacks.cs).
    public static class Catalog
    {
        public static readonly string[] Categories = { "Masalar", "Makineler", "Oturma", "Bar ve Kasa", "Sahne", "Dekor", "Duvar Süsü", "Bölmeler", "Donanım" };

        static Dim Len(float a, float b, float s, float d, string l = "Uzunluk") => new(l, a, b, s, d);
        static Dim Wid(float a, float b, float s, float d, string l = "Genişlik") => new(l, a, b, s, d);
        static Swatch Felt(int d = 0) => new("Kumaş", Palette.Felts, d);
        static Swatch Fab(int d = 0, string l = "Kumaş") => new(l, Palette.Fabrics, d);
        static Swatch Wood(int d = 0) => new("Ahşap", Palette.Woods, d);
        static Swatch Fr(int d = 0, string l = "Çerçeve") => new(l, Palette.Frames, d);
        static readonly string[] SeatStyles = { "Tabure", "Sandalye" };

        static readonly List<ItemDef> builtIn = new()
        {
            new() { key="roulette", name="Rulet Masası", cat="Masalar", len=Len(2.2f,4.4f,.2f,2.8f), wid=Wid(1.1f,1.8f,.1f,1.3f), a=Felt(), b=Wood(), seatsAdjustable=true, variantLabel="Oturma", variants=SeatStyles, build=Shapes.Roulette },
            new() { key="blackjack", name="Blackjack Masası", cat="Masalar", len=Len(1.6f,3.4f,.2f,2.2f), wid=Wid(1.1f,1.7f,.1f,1.3f), a=Felt(), b=Wood(), seatsAdjustable=true, variantLabel="Oturma", variants=SeatStyles, build=Shapes.Blackjack },
            new() { key="poker", name="Poker Masası", cat="Masalar", len=Len(1.8f,4.4f,.2f,2.6f), wid=Wid(1.2f,1.8f,.1f,1.4f), a=Felt(), b=Wood(), seatsAdjustable=true, variantLabel="Oturma", variants=new[]{"Sandalye","Tabure"}, build=Shapes.Poker },
            new() { key="hilo", name="Hi-Lo Masası", cat="Masalar", len=Len(1.4f,2.6f,.2f,1.8f), wid=Wid(.9f,1.4f,.1f,1.1f), a=Felt(), b=Wood(1), seatsAdjustable=true, variantLabel="Oturma", variants=new[]{"Sandalye","Tabure"}, build=Shapes.HiLo },
            new() { key="barbut", name="Barbut Masası", cat="Masalar", len=Len(1.6f,3.2f,.2f,2.2f), wid=Wid(1f,1.5f,.1f,1.2f), a=Felt(), b=Wood(), seatsAdjustable=true, build=Shapes.Barbut },
            new() { key="fortune", name="Çarkıfelek", cat="Masalar", len=Len(1.4f,2.8f,.2f,1.8f), a=Felt(2), b=Wood(), seatsAdjustable=true, variantLabel="Oturma", variants=SeatStyles, build=Shapes.Fortune },

            new() { key="slot", name="Slot Sırası", cat="Makineler", len=Len(1,8,1,3,"Makine sayısı"), a=new("Gövde",Palette.Machines), variantLabel="Oyun", variants=new[]{"Lucky 7","Joker","Gold Rush","Diamond","Karışık"}, variantDef=4, build=Shapes.Slots },

            new() { key="stool", name="Tabure", cat="Oturma", a=Fab(), build=Shapes.StoolItem },
            new() { key="chair", name="Sandalye", cat="Oturma", a=Fab(), b=Wood(), build=Shapes.ChairItem },
            new() { key="armchair", name="Berjer", cat="Oturma", a=Fab(8), b=Wood(), build=Shapes.Sofa },
            new() { key="sofa", name="Kanepe", cat="Oturma", len=Len(1.4f,4f,.2f,2f), a=Fab(8), b=Wood(), build=Shapes.Sofa },
            new() { key="round", name="Yuvarlak Masa", cat="Oturma", len=Len(.6f,1.6f,.1f,.8f,"Çap"), a=Fab(), b=Wood(1), seatsAdjustable=true, variantLabel="Oturma", variants=SeatStyles, build=Shapes.RoundTable },
            new() { key="coffee", name="Sehpa", cat="Oturma", len=Len(.6f,2f,.1f,1.1f), wid=Wid(.4f,1.2f,.1f,.6f), a=Felt(), b=Wood(), build=Shapes.CoffeeTable },

            new() { key="bar", name="Bar Tezgâhı", cat="Bar ve Kasa", len=Len(1.6f,8f,.4f,3.2f), a=Fab(), b=Wood(), seatsAdjustable=true, build=Shapes.Bar },
            new() { key="tea", name="Çay Ocağı", cat="Bar ve Kasa", len=Len(1.2f,2.4f,.2f,1.6f), b=Wood(), build=Shapes.TeaStove },
            new() { key="barshelf", name="İçki Rafı", cat="Bar ve Kasa", len=Len(1f,5f,.2f,2f), b=Wood(), build=Shapes.BarShelf },
            new() { key="cashier", name="Kasa Bankosu", cat="Bar ve Kasa", len=Len(1.6f,7f,.4f,3.2f), b=Wood(), build=Shapes.Cashier },
            new() { key="safe", name="Çelik Kasa", cat="Bar ve Kasa", a=new("Gövde",new[]{Pal.Steel,Pal.SteelDark,Pal.GreenDark,Pal.Navy,Pal.Gold}), build=Shapes.Safe },
            new() { key="chips", name="Çip Vitrini", cat="Bar ve Kasa", b=Wood(), build=Shapes.ChipStand },

            new() { key="stage", name="Sahne Platformu", cat="Sahne", flat=true, len=Len(2.5f,9f,.5f,5f), wid=Wid(1.5f,6f,.5f,3f), b=Wood(2), build=Shapes.Stage },
            new() { key="curtain", name="Sahne Perdesi", cat="Sahne", len=Len(2.5f,9f,.5f,4.5f), a=Fab(), b=Fr(), build=Shapes.StageCurtain },
            new() { key="piano", name="Piyano", cat="Sahne", a=Fab(), b=Wood(4), build=Shapes.Piano },
            new() { key="mic", name="Mikrofon", cat="Sahne", build=Shapes.Mic },

            new() { key="plant", name="Saksı Bitkisi", cat="Dekor", a=new("Saksı",Palette.Pots), variantLabel="Tür", variants=new[]{"Palmiye","Yuvarlak","Sivri"}, build=Shapes.Plant },
            new() { key="lamp", name="Ayaklı Lamba", cat="Dekor", a=new("Işık",Palette.Glows), b=Fr(), build=Shapes.FloorLamp },
            new() { key="pendant", name="Sarkıt Lamba", cat="Dekor", flat=true, len=new Dim("Yükseklik",1.5f,2.3f,.1f,1.8f), a=new("Şapka",new[]{Pal.GreenDark,Pal.Red,Pal.Navy,Pal.Charcoal,Pal.Cream}), build=Shapes.Pendant },
            new() { key="soba", name="Soba", cat="Dekor", a=new("Gövde",new[]{Pal.Charcoal,Pal.GreenDark,Pal.RedDark,Pal.SteelDark}), build=Shapes.Soba },
            new() { key="crate", name="Tahta Kasa", cat="Dekor", b=Wood(1), variantLabel="Tür", variants=new[]{"Tek","Yığın","Fıçı"}, build=Shapes.Crates },
            new() { key="rope", name="Şerit Bariyer", cat="Dekor", len=Len(1f,9f,.5f,2.5f), a=Fab(), build=Shapes.Rope },
            new() { key="rug", name="Halı", cat="Dekor", flat=true, len=Len(1f,12f,.5f,3f), wid=Wid(1f,10f,.5f,2f), a=Fab(), b=new("Kenar",new[]{Pal.Gold,Pal.Cream,Pal.RedDark,Pal.Navy,Pal.GreenDark,Pal.Charcoal}), variantLabel="Biçim", variants=new[]{"Köşeli","Yuvarlak"}, build=Shapes.Rug },
            new() { key="column", name="Sütun", cat="Dekor", b=new("Taş",new[]{Pal.Cream,Pal.WoodWhite,Pal.WallRed,Pal.WoodDark,Pal.Charcoal}), build=Shapes.Column },
            new() { key="dice", name="Dev Zarlar", cat="Dekor", a=Fab(), build=Shapes.Dice },

            new() { key="sconce", name="Aplik", cat="Duvar Süsü", wall=true, hDef=1.85f, a=new("Işık",Palette.Glows), b=Fr(), build=Shapes.Sconce },
            new() { key="painting", name="Tablo", cat="Duvar Süsü", wall=true, hDef=1.8f, len=Len(.5f,3f,.1f,1f), wid=Wid(.5f,1.8f,.1f,.8f,"Yükseklik"), b=Fr(), variantLabel="Resim", variants=new[]{"Gün batımı","Soyut","Gece","Kupa ası","Deniz","Çiçek","Kedi","Art deco"}, build=Shapes.Painting },
            new() { key="poster", name="Afiş", cat="Duvar Süsü", wall=true, hDef=1.75f, len=Len(.4f,1.2f,.1f,.7f), variantLabel="Resim", variants=new[]{"Derbi","Vapur","Gazoz"}, build=Shapes.Poster },
            new() { key="mirror", name="Ayna", cat="Duvar Süsü", wall=true, hDef=1.75f, len=Len(.4f,2.4f,.1f,.8f), wid=Wid(.5f,1.8f,.1f,1.2f,"Yükseklik"), b=Fr(), variantLabel="Biçim", variants=new[]{"Köşeli","Oval"}, variantDef=1, build=Shapes.Mirror },
            new() { key="clock", name="Saat", cat="Duvar Süsü", wall=true, hDef=2.1f, len=Len(.4f,1.4f,.1f,.6f,"Çap"), b=Fr(), build=Shapes.Clock },
            new() { key="neon", name="Neon Tabela", cat="Duvar Süsü", wall=true, hDef=2f, len=Len(.8f,3f,.2f,1.6f), b=Fr(), variantLabel="Yazı", variants=new[]{"Casino","Jackpot","VIP","Bar","Poker","Hoş geldin"}, build=Shapes.Neon },
            new() { key="suits", name="Kart Sembolleri", cat="Duvar Süsü", wall=true, hDef=1.9f, len=Len(.8f,4f,.2f,2f), a=new("Renk 1",new[]{Pal.Red,Pal.Gold,Pal.White,Pal.Steel}), b=new("Renk 2",new[]{Pal.Gold,Pal.Black,Pal.White,Pal.Steel}), build=Shapes.Suits },
            new() { key="tv", name="Televizyon", cat="Duvar Süsü", wall=true, hDef=1.9f, len=Len(.8f,2.6f,.2f,1.4f), build=Shapes.TV },
            new() { key="drape", name="Duvar Perdesi", cat="Duvar Süsü", wall=true, hDef=1.5f, len=Len(.8f,5f,.2f,1.8f), wid=Wid(1f,2.6f,.2f,2.4f,"Yükseklik"), a=Fab(), b=Fr(), variantLabel="Biçim", variants=new[]{"Kapalı","Açık"}, variantDef=1, build=Shapes.Drape },
            new() { key="pilaster", name="Duvar Sütunu", cat="Duvar Süsü", wall=true, hDef=1.4f, wid=Wid(2f,2.8f,.1f,2.8f,"Yükseklik"), a=Wood(), b=Fr(), build=Shapes.Pilaster },
            new() { key="led", name="Işık Şeridi", cat="Duvar Süsü", wall=true, hDef=2.5f, len=Len(.6f,8f,.2f,2f), a=new("Işık",Palette.Glows,3), b=Fr(3), build=Shapes.LedStrip },

            new() { key="wall", name="Ara Duvar", cat="Bölmeler", partition=true, len=Len(.5f,14f,.5f,3f), a=new("Duvar",Palette.Walls), b=Wood(), build=Shapes.Partition },
            new() { key="glass", name="Cam Bölme", cat="Bölmeler", partition=true, len=Len(.5f,14f,.5f,3f), b=Fr(), build=Shapes.GlassWall },
            new() { key="arch", name="Geçit", cat="Bölmeler", partition=true, len=Len(1.5f,5f,.5f,2f), a=new("Duvar",Palette.Walls), b=Wood(), build=Shapes.Arch },

            // House Edge ile gelenler. Yenisi hep sona eklenir, seçenek sırası değişmez: kayıtlar sıra numarası tutar.
            new() { key="aircon", name="Klima", cat="Donanım", houseEdge=true, wall=true, hDef=2.35f, len=Len(.8f,1.6f,.1f,1.1f), a=new("Gövde",new[]{Pal.White,Pal.Cream,Pal.LightGray,Pal.Charcoal}), build=Shapes.AirConditioner },
            new() { key="camera", name="Güvenlik Kamerası", cat="Donanım", houseEdge=true, wall=true, hDef=2.55f, a=new("Gövde",new[]{Pal.White,Pal.LightGray,Pal.Charcoal,Pal.Black}), variantLabel="Yön", variants=new[]{"Düz","Sola","Sağa"}, build=Shapes.SecurityCamera },
            new() { key="payphone", name="Jetonlu Telefon", cat="Donanım", houseEdge=true, wall=true, hDef=1.2f, a=new("Gövde",new[]{Pal.Orange,Pal.Yellow,Pal.Blue,Pal.Red,Pal.Charcoal}), build=Shapes.Payphone },
            new() { key="wc", name="Lavabo ve WC", cat="Donanım", houseEdge=true, a=new("Fayans",new[]{Pal.Teal,Pal.WallBlush,Pal.Navy,Pal.GreenDark,Pal.White}), variantLabel="Tür", variants=new[]{"Lavabo","Klozet"}, build=Shapes.Washroom },
            new() { key="coats", name="Vestiyer", cat="Donanım", houseEdge=true, len=Len(1f,3f,.2f,1.6f), b=Wood(), build=Shapes.CoatCheck },
            new() { key="register", name="Yazar Kasa", cat="Bar ve Kasa", houseEdge=true, a=new("Gövde",new[]{Pal.Cream,Pal.RedDark,Pal.Navy,Pal.GreenDark,Pal.Charcoal}), b=Wood(), build=Shapes.CashRegister },
            new() { key="chandelier", name="Avize", cat="Dekor", houseEdge=true, flat=true, len=new Dim("Yükseklik",1.5f,2.1f,.1f,1.8f), a=new("Işık",Palette.Glows), b=Fr(), build=Shapes.Chandelier },
            new() { key="jukebox", name="Müzik Kutusu", cat="Dekor", houseEdge=true, a=new("Işık",Palette.Glows,2), b=Wood(3), build=Shapes.Jukebox },
            new() { key="radio", name="Kasetli Radyo", cat="Dekor", houseEdge=true, a=new("Gövde",new[]{Pal.Charcoal,Pal.LightGray,Pal.Red,Pal.Blue,Pal.Yellow}), b=Wood(1), build=Shapes.CassetteRadio },
            new() { key="rocket", name="Roket Makinesi", cat="Makineler", houseEdge=true, a=new("Işık",Palette.Glows,3), b=Wood(1), build=Shapes.Rocket },
            new() { key="mines", name="Mayın Makinesi", cat="Makineler", houseEdge=true, a=new("Gövde",new[]{Pal.GreenDark,Pal.Navy,Pal.Charcoal,Pal.RedDark,Pal.Teal}), build=Shapes.Mines },
            new() { key="videopoker", name="Video Poker Makinesi", cat="Makineler", houseEdge=true, a=new("Gövde",new[]{Pal.RedDark,Pal.Navy,Pal.GreenDark,Pal.Purple,Pal.Charcoal}), build=Shapes.VideoPoker },
            // hedef ödülleri: dükkânda yok, salona kendileri asılır (Tycoon/Economy/Trophies.cs)
            new() { key=Tycoon.Trophies.Cup, name="Altın Kupa", cat="Duvar Süsü", houseEdge=true, wall=true, hDef=1.75f, build=Shapes.TrophyCup },
            new() { key=Tycoon.Trophies.Whale, name="Altın Balina", cat="Duvar Süsü", houseEdge=true, wall=true, hDef=1.75f, build=Shapes.TrophyWhale },
            new() { key=Tycoon.Trophies.Key, name="Altın Anahtar", cat="Duvar Süsü", houseEdge=true, wall=true, hDef=1.75f, build=Shapes.TrophyKey },
            // gece kulübünün eşyaları (Tycoon/Venue/ClubShapes.cs)
            new() { key="dancepad", name="Işıklı Pist", cat="Dekor", houseEdge=true, flat=true, len=Len(2.4f,6f,.6f,4.2f), wid=Wid(2.4f,6f,.6f,3.6f), a=new("Işık",Palette.Glows,3), build=Shapes.DancePad },
            new() { key="dj", name="DJ Kabini", cat="Dekor", houseEdge=true, a=new("Işık",Palette.Glows,3), build=Shapes.DJ },
            new() { key="loca", name="Loca", cat="Oturma", houseEdge=true, a=Fab(3), b=Wood(4), build=Shapes.Loca },
            // 60 geceyi bitirenin rozet çerçevesi: dükkânda yok, kendisi asılır (Tycoon/Core/Badges.cs)
            new() { key=Tycoon.Trophies.Board, name="Rozet Çerçevesi", cat="Duvar Süsü", houseEdge=true, wall=true, hDef=1.65f, build=Shapes.BadgeBoard },
            // ilk gece fotoğrafı ve büyük olay plaketleri: dükkânda yok, kendisi asılır (Tycoon/Narration/Memories.cs)
            new() { key=Tycoon.Trophies.Memories, name="İlk Gece", cat="Duvar Süsü", houseEdge=true, wall=true, hDef=1.65f, build=Shapes.MemoryWall },
            new() { key=PlinkoBoard.Key, name="Plinko Duvarı", cat="Makineler", houseEdge=true, a=new("Işık",Palette.Glows), b=Wood(1), build=Shapes.Plinko },
        };

        /// 7 Gece, Arka Oda ve Serbest Mod yalnız kendi eşyalarını görür: onların listesi ve fiyatları değişmedi.
        internal static ItemDef GameCard(string model)
        {
            var d = builtIn.Find(x => x.key == model);
            return new ItemDef { cat = d.cat, len = d.len, wid = d.wid, a = d.a, b = d.b, seatsAdjustable = d.seatsAdjustable,
                variantLabel = d.variantLabel, variants = d.variants, variantDef = d.variantDef, build = d.build };
        }

        static readonly List<ItemDef> old = builtIn.FindAll(d => !d.houseEdge);
        internal static bool OldMode => !GameMode.HouseEdge && (GameMode.OldMenu || Story.On);
        /// O an açık olan oyunun eşyaları: var olanların ardından paketler sırayla.
        public static List<ItemDef> All => OldMode ? old : WithPacks();

        static List<ItemDef> withPacks; static int packsVersion = -1; static Dictionary<string, ItemDef> map;
        static List<ItemDef> WithPacks()
        {
            if (packsVersion == ItemPacks.Version) return withPacks;
            packsVersion = ItemPacks.Version;
            var list = new List<ItemDef>(builtIn);
            foreach (var pack in ItemPacks.All)
            {
                var d = pack.MakeCard();
                d.key = pack.Key; d.name = pack.EnglishName; d.houseEdge = true;
                list.Add(d);
            }
            map = list.ToDictionary(d => d.key);
            return withPacks = list;
        }
        public static ItemDef Get(string key) { WithPacks(); return map.TryGetValue(key, out var d) ? d : null; }

        static readonly Dictionary<string, Built> cache = new();
        static readonly HashSet<Mesh> ownedMeshes = new();
        public static bool Owns(Mesh m) => m && ownedMeshes.Contains(m);
        public static Built Build(ItemData d)
        {
            string key = d.ShapeKey + Shapes.Local(d);
            if (cache.TryGetValue(key, out var b) && b.mesh) return b;
            var def = Get(d.type); b = new Built();
            var s = new Shape { k = b.kit, o = b, d = d, def = def, A = Pick(def.a, d.colA), B = Pick(def.b, d.colB) };
            def.build(s);
            b.mesh = b.kit.ToMesh(d.type, out b.subs);
            if (b.mesh) ownedMeshes.Add(b.mesh);
            foreach (var p in b.parts) { var m = p.kit.ToMesh(d.type + "_" + p.kind, out var subs); if (m) ownedMeshes.Add(m); b.partMeshes.Add((p.kind, m, subs, p.pos)); }
            b.kit = null; b.parts = null;
            return cache[key] = b;
        }
        static Pal Pick(Swatch s, int i) => s == null ? Pal.White : s.options[Mathf.Clamp(i, 0, s.options.Length - 1)];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() { cache.Clear(); ownedMeshes.Clear(); withPacks = null; packsVersion = -1; map = null; }
    }
}
