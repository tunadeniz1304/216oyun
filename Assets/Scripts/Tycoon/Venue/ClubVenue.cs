using UnityEngine;

namespace Casino.Tycoon
{
    /// 2. mekân: eski liman deposundan bozma gece kulübü. Salonun ölçüsü, ilk hâli ve denemek için dolu hâli.
    /// Kabuğunu ve neonunu ClubShell, gece ışığını Mood çizer; taşınmanın kendisi her mekân için ortaktır (Moving).
    public static class ClubVenue
    {
        /// RoomData.look: 0 yaldızlı salon, 1 arka oda, 2 gece kulübü, 3 kumarhane.
        public const int Look = 2;
        /// Arka odanın üç katından geniş. En, ön kenara altı oda (#332) sığsın diye uzun.
        public const float Width = 20, Depth = 12;
        /// Zemin tadilatından çıkan zemin (Mats.FloorNames sırası).
        public const int DanceFloor = 8;
        const int OldPlanks = 7, Violet = 8, BlackWood = 4; // Palette.RoomWalls ve Palette.Woods sırası

        /// Taşınılan gün: bomboş, tadilatsız. İnsanlar biraz hızlı yürür, salon uzun.
        public static LayoutData Hall() => new()
        {
            room = new RoomData { w = Width, d = Depth, look = Look, wall = Violet, wood = BlackWood, floor = OldPlanks },
            people = new PeopleData { waiters = 0, guards = 0, speed = 1.3f },
        };

        /// Kulüp çizilmeden önce kaydedilmiş 2. mekân (16 x 12, yer tutucu salon) kulübe döner.
        public static void Upgrade(VenueData v) { if (v.tier == 2) VenueKit.Upgrade(v, Hall(), DanceFloor); }

        // ---------- deneme ----------
        /// Kalabalık gecenin eşyaları: ortada ışıklı pist, arka duvarda DJ kabini ve iki yanında localar (#555), çevrelerinde altı oyunun hepsi.
        /// F1 menüsü ve hız ölçümü (ClubGallery, #337) kullanır.
        internal static readonly (string type, float x, float z, float rot, float len)[] Crowded =
        {
            ("dancepad", -.3f, 1f, 0, 0), ("dj", -.3f, 5.45f, 0, 0),
            ("loca", -3.35f, 5.4f, 0, 0), ("loca", 2.75f, 5.4f, 0, 0), ("coffee", -3.35f, 4.35f, 0, 0), ("coffee", 2.75f, 4.35f, 0, 0),
            ("slot", -7.2f, 5.4f, 0, 7), ("slot", 6.7f, 5.4f, 0, 7),
            ("fortune", 9.1f, 2.4f, 90, 0), ("rocket", 9.4f, -.2f, 90, 0), ("rocket", 9.4f, -1.3f, 90, 0), ("mines", 9.4f, -2.4f, 90, 0), ("mines", 9.4f, -3.5f, 90, 0),
            ("roulette", -5.7f, 2.3f, 0, 4), ("roulette", 5f, 2.3f, 0, 4),
            ("blackjack", -5.7f, -.8f, 0, 3), ("blackjack", 5f, -.8f, 0, 3),
            ("roulette", -5.7f, -4.1f, 0, 4), ("roulette", -.3f, -4.1f, 0, 4), ("roulette", 5f, -4.1f, 0, 4),
            ("coats", -8.75f, -1.75f, 0, 1.6f), ("register", -9.5f, -3f, 270, 0), // girişin sağında vestiyer ve karşılama masası (#690)
        };

        /// Odaların eşyası. x ve z odanın sol ön köşesinden.
        static readonly (RoomKind room, string type, float x, float z, float rot, float len, int variant)[] InRooms =
        {
            (RoomKind.Toilet, "wc", 1.6f, .45f, 90, 0, 1), (RoomKind.Toilet, "wc", 1.6f, 1.50f, 90, 0, 1), (RoomKind.Toilet, "wc", 1.65f, 2.88f, 90, 0, 0),
            (RoomKind.Bar, "bar", 2.05f, 1.7f, 90, 2.8f, 0), (RoomKind.Bar, "barshelf", 3.43f, 1.7f, 90, 2.4f, 0),
            (RoomKind.Hall, "slot", 1.1f, 1.2f, 180, 3, 4), (RoomKind.Hall, "slot", 18.9f, 1.2f, 180, 3, 4), // odalar açıldıktan sonra konur, kapıların arasına (#960)
            (RoomKind.Vault, "safe", .62f, .85f, 0, 0, 0), // kapısı kameraya bakar; kiralık kasaların önü muhasebecinin
            (RoomKind.Vip, "blackjack", 1.35f, 1.6f, 180, 1.8f, 0), (RoomKind.Vip, "roulette", 3.95f, 1.6f, 180, 2.4f, 0),
        };

        /// Kulübü kalabalık geceye hazırlar (VenueKit.Furnish). Konamayan eşya sayısını döner.
        public static int Furnish(Game g, bool rooms = true)
        {
            int left = VenueKit.Furnish(g, Crowded, InRooms, rooms);
            left += AddToiletDivider(g, 1.48f, 2.18f, 1.04f);
            // DJ'in iki yanında ışık şeridi, sağ duvarda neon ve kameralar
            left += VenueColours.Hang(g, "led", -1, -3.35f) + VenueColours.Hang(g, "led", -1, 2.75f) + VenueColours.Hang(g, "neon", -2, 0, 3);
            left += VenueColours.Hang(g, "camera", -1, -9.4f, 2) + VenueColours.Hang(g, "camera", -2, 5.2f, 1);
            VenueColours.DressAll();
            TellApart();
            return left;
        }

        // Palette sıraları (VenueColours): kumaş 1 lacivert, çuha 3 mor
        const int BlueCloth = 1, PurpleFelt = 3;

        /// DJ'in iki yanı ikiz durmasın (#606): sağdaki loca başka kumaşta, önündeki sehpa başka renkte, daha kısa ve ters döner.
        static void TellApart()
        {
            if (!World.I) return;
            var items = World.I.data.items;
            if (items.FindLast(i => i.type == "loca") is not { } loca || items.FindLast(i => i.type == "coffee" && i.z > 0) is not { } table) return;
            var (l, t) = (loca.Clone(), table.Clone());
            l.colA = BlueCloth;
            (t.colA, t.rot, t.len) = (PurpleFelt, 180, .8f);
            if (Application.isPlaying) World.I.ReplaceAll(new() { l, t });
            else { loca.colA = l.colA; (table.colA, table.rot, table.len) = (t.colA, t.rot, t.len); } // testte model yeniden kurulamaz
        }

        /// Kabinlerle lavabo arasına kulüp tuvaletinin koyu renklerinde (#554) alçak ara bölme koyar.
        static int AddToiletDivider(Game g, float x, float z, float len)
        {
            if (!World.I || Rooms.Area(RoomKind.Toilet) is not { } area) return 0;
            var d = Catalog.Get("wall").NewData();
            (d.x, d.z, d.rot, d.len, d.colA, d.colB, d.variant) = (area.xMin + x, area.yMin + z, 0, len, 7, 4, 1); // Pal.WallCharcoal, Pal.WoodBlack
            World.I.ClampToRoom(d);
            if (!World.I.CanPlace(d, out _)) return 1;
            g.Add(Stat.Cash, ItemStats.Price(d), "Dev menu");
            World.I.Add(d);
            return 0;
        }
    }
}
