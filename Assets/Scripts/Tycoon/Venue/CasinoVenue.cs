using UnityEngine;

namespace Casino.Tycoon
{
    /// 3. mekân: deniz kıyısındaki otelin bodrumundaki kumarhane, altın ve kırmızı. Salonun ölçüsü, ilk hâli ve denemek için dolu hâli.
    /// Kabuğunu ve ışıklarını CasinoShell, gece ışığını Mood çizer; ortak taşınma Moving'de, ortak yardımcılar VenueKit'te.
    public static class CasinoVenue
    {
        /// RoomData.look (ClubVenue.Look yanında).
        public const int Look = 3;
        /// En, ön kenara yedi oda sığsın diye uzun (RoomDefs.Lots).
        public const float Width = 27, Depth = 14;
        /// Zemin tadilatından çıkan kumarhane halısı (Mats.FloorNames sırası).
        public const int Carpet = 11;
        const int OldPlanks = 7, Velvet = 11, RedWood = 3; // Palette.RoomWalls ve Palette.Woods sırası

        /// Taşınılan gün: bomboş, tadilatsız. Salon büyük, insanlar daha hızlı yürür.
        public static LayoutData Hall() => new()
        {
            room = new RoomData { w = Width, d = Depth, look = Look, wall = Velvet, wood = RedWood, floor = OldPlanks },
            people = new PeopleData { waiters = 0, guards = 0, speed = 1.4f },
        };

        /// Kumarhane çizilmeden önce kaydedilmiş 3. mekân (yer tutucu salon) kumarhaneye döner.
        public static void Upgrade(VenueData v) { if (v.tier == 3) VenueKit.Upgrade(v, Hall(), Carpet); }

        // ---------- deneme ----------
        /// Salonda on oyunun hepsi; kapının bir yanında çip vitrini ve otelin sundurması örtmesin diye ondan uzakta kasa bankosu (#647), öbür yanında halılı dinlenme köşesi, köşelerde mermer sütunlar (#555).
        /// F1 menüsü ve CasinoGallery kullanır.
        internal static readonly (string type, float x, float z, float rot, float len)[] Crowded =
        {
            ("slot", -9.05f, 6.4f, 0, 7), ("slot", -3.45f, 6.4f, 0, 7), ("rocket", 0f, 6.4f, 0, 0), ("rocket", 1.1f, 6.4f, 0, 0), ("mines", 2.2f, 6.4f, 0, 0), ("mines", 3.3f, 6.4f, 0, 0),
            ("videopoker", 4.8f, 6.4f, 0, 0), ("videopoker", 5.9f, 6.4f, 0, 0), ("videopoker", 7f, 6.4f, 0, 0), ("videopoker", 8.1f, 6.4f, 0, 0), ("videopoker", 9.2f, 6.4f, 0, 0),
            ("fortune", 12.3f, 4.2f, 90, 0),
            ("roulette", -8.2f, 3.2f, 0, 4), ("roulette", -3f, 3.2f, 0, 4), ("roulette", 2.2f, 3.2f, 0, 4), ("roulette", 7.4f, 3.2f, 0, 4),
            ("blackjack", -8.2f, -.1f, 0, 3), ("blackjack", -3f, -.1f, 0, 3), ("blackjack", 2.2f, -.1f, 0, 3), ("blackjack", 7.4f, -.1f, 0, 3),
            ("roulette", -8.2f, -3.6f, 0, 4), ("barbut", -3f, -3.6f, 0, 3), ("hilo", 2.2f, -3.6f, 0, 2.4f), ("poker", 7.4f, -3.6f, 0, 0),
            ("barbut", 11.8f, .6f, 90, 2.4f), ("hilo", 11.8f, -3f, 90, 2.2f),
            ("cashier", -12.5f, 4.5f, 270, 0), ("chips", -13f, 2.05f, 270, 0),
            ("rug", -11.9f, -4f, 90, 0), ("sofa", -13f, -4f, 270, 0), ("coffee", -11.95f, -4f, 90, 0), ("armchair", -10.95f, -3.4f, 90, 0), ("armchair", -10.95f, -4.6f, 90, 0),
            ("plant", -13.1f, -2.4f, 0, 0), ("plant", -13.1f, -5.6f, 0, 0), ("chandelier", -5.6f, 1.5f, 0, 0), ("chandelier", 4.8f, 1.5f, 0, 0),
            ("column", -5.6f, -1.9f, 0, 0), ("column", -.4f, -1.9f, 0, 0), ("column", 4.8f, -1.9f, 0, 0), ("rope", -10.9f, 1.4f, 0, 0),
            ("coats", -11.7f, -1.7f, 0, 1.6f), // girişin sağında vestiyer (#690)
            ("pitstand", -5.6f, 1.5f, 0, 0), ("pitstand", 4.8f, 1.5f, 0, 0), ("changecart", 10.7f, 6.35f, 0, 0), // pit şefleri masaların ortasında, değişim arabası makinelerin yanında (#1240)
        };

        /// Odaların eşyası. x ve z odanın sol ön köşesinden. Sahne kendi eşyasıyla gelir (StageRoom).
        static readonly (RoomKind room, string type, float x, float z, float rot, float len, int variant)[] InRooms =
        {
            (RoomKind.Toilet, "wc", 1.8f, .45f, 90, 0, 1), (RoomKind.Toilet, "wc", 1.8f, 1.50f, 90, 0, 1), (RoomKind.Toilet, "wc", 1.85f, 2.88f, 90, 0, 0),
            (RoomKind.Vip, "blackjack", 1.4f, 1.6f, 180, 1.8f, 0), (RoomKind.Vip, "roulette", 4.05f, 1.6f, 180, 2.4f, 0),
            (RoomKind.Bar, "bar", 2.05f, 1.7f, 90, 2.8f, 0), (RoomKind.Bar, "barshelf", 3.43f, 1.7f, 90, 2.4f, 0),
            (RoomKind.Hall, "slot", 5f, .6f, 180, 3, 4), (RoomKind.Hall, "slot", 16.6f, .6f, 180, 3, 4), // odalar açıldıktan sonra konur, kapıların arasına (#960)
            (RoomKind.Vault, "safe", .62f, .85f, 0, 0, 0), // kapısı kameraya bakar; kiralık kasaların önü muhasebecinin
        };

        /// Boş kumarhaneyi doldurur (VenueKit.Furnish). Konamayan eşya sayısını döner. rooms false: odasız, yalnız salon.
        public static int Furnish(Game g, bool rooms = true)
        {
            int left = VenueKit.Furnish(g, Crowded, InRooms, rooms);
            left += AddToiletDivider(g, 1.62f, 2.18f, 1.15f);
            // dört kamera: kasa bankosu, makineler, masalar ve sağ duvar
            left += VenueColours.Hang(g, "camera", -1, -12.6f, 2) + VenueColours.Hang(g, "camera", -1, -.8f) + VenueColours.Hang(g, "camera", -1, 12.4f, 1) + VenueColours.Hang(g, "camera", -2, -2f);
            VenueColours.DressAll();
            return left;
        }

        /// Kabinlerle lavabo arasına kumarhane tuvaletinin fildişi ve koyu ahşabında (#554) alçak ara bölme koyar.
        static int AddToiletDivider(Game g, float x, float z, float len)
        {
            if (!World.I || Rooms.Area(RoomKind.Toilet) is not { } area) return 0;
            var d = Catalog.Get("wall").NewData();
            (d.x, d.z, d.rot, d.len, d.colA, d.colB, d.variant) = (area.xMin + x, area.yMin + z, 0, len, 6, 0, 1); // Pal.WallCream, Pal.WoodDark
            World.I.ClampToRoom(d);
            if (!World.I.CanPlace(d, out _)) return 1;
            g.Add(Stat.Cash, ItemStats.Price(d), "Dev menu");
            World.I.Add(d);
            return 0;
        }
    }
}
