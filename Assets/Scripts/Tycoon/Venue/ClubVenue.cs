using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// 2. mekân: eski liman deposundan bozma gece kulübü. Salonun ölçüsü, ilk hâli ve denemek için dolu hâli.
    /// Kabuğunu ve neonunu ClubShell, gece ışığını Mood çizer; taşınmanın kendisi her mekân için ortaktır (Moving).
    public static class ClubVenue
    {
        /// RoomData.look: 0 yaldızlı salon, 1 arka oda, 2 gece kulübü.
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

        /// Kulüp çizilmeden önce kaydedilmiş 2. mekân (16 x 12, yer tutucu salon) kulübe döner. Eşyalar yerinden oynamaz, salon iki yana uzar.
        /// Oyuncunun seçtiği duvar, ahşap ve zemin kalır.
        public static void Upgrade(VenueData v)
        {
            if (v.tier != 2 || v.hall.room.look == Look) return;
            RoomData was = v.hall.room, now = Hall().room;
            now.w = Mathf.Max(now.w, was.w);
            now.d = Mathf.Max(now.d, was.d);
            if (was.wall != 0) now.wall = was.wall;
            if (was.wood != 0) now.wood = was.wood;
            if (was.floor != 0) now.floor = was.floor;
            else if (v.hall.works.Contains(nameof(RenovationKind.Floor))) now.floor = DanceFloor;
            v.hall.room = now;
            v.hall.people.speed = Hall().people.speed;
        }

        // ---------- deneme ----------
        /// Kalabalık gecenin eşyaları: salonda altı oyunun hepsi. F1 menüsü ve hız ölçümü (ClubGallery, #337) kullanır.
        static readonly (string type, float x, float z, float rot, float len)[] Crowded =
        {
            ("slot", -7f, 5.4f, 0, 7), ("slot", -1.2f, 5.4f, 0, 7), ("rocket", 2.6f, 5.4f, 0, 0), ("rocket", 3.7f, 5.4f, 0, 0), ("mines", 4.8f, 5.4f, 0, 0), ("mines", 5.9f, 5.4f, 0, 0),
            ("fortune", 9.1f, 3.6f, 90, 0),
            ("roulette", -5.6f, 2.3f, 0, 4), ("roulette", -.6f, 2.3f, 0, 4), ("roulette", 4.4f, 2.3f, 0, 4),
            ("blackjack", -5.6f, -.8f, 0, 3), ("blackjack", -.6f, -.8f, 0, 3), ("blackjack", 4.4f, -.8f, 0, 3),
            ("roulette", -5.6f, -4.3f, 0, 4), ("roulette", -.6f, -4.3f, 0, 4), ("roulette", 4.4f, -4.3f, 0, 4),
        };

        /// Odaların eşyası. x ve z odanın sol ön köşesinden.
        static readonly (RoomKind room, string type, float x, float z, float rot, float len, int variant)[] InRooms =
        {
            (RoomKind.Toilet, "wc", 1.6f, .5f, 90, 0, 1), (RoomKind.Toilet, "wc", 1.6f, 1.35f, 90, 0, 1), (RoomKind.Toilet, "wc", 1.6f, 2.4f, 90, 0, 0),
            (RoomKind.Bar, "bar", 2.05f, 1.7f, 90, 2.8f, 0), (RoomKind.Bar, "barshelf", 3.43f, 1.7f, 90, 2.4f, 0),
            (RoomKind.SlotHall, "slot", .7f, 1.6f, 270, 4, 4), (RoomKind.SlotHall, "slot", 3.7f, 1.6f, 90, 4, 4),
            (RoomKind.Vault, "safe", .45f, .5f, 270, 0, 0),
            (RoomKind.Vip, "blackjack", 1.2f, 1.6f, 180, 2.2f, 0), (RoomKind.Vip, "roulette", 3.95f, 1.6f, 180, 2.4f, 0),
        };

        /// Boş kulübü doldurur, tadilatı yapar, bütün odaları açar ve döşer, masalara krupiye bulur. Parasını önce kasaya yazar, dükkân geri alır.
        /// Konamayan eşya sayısını döner. rooms false: odasız, yalnız salon.
        public static int Furnish(Game g, bool rooms = true)
        {
            g.Find<Renovation>()?.DoAll();
            int left = 0;
            void Put(string type, float x, float z, float rot, float len, int? variant)
            {
                var d = Catalog.Get(type).NewData();
                (d.x, d.z, d.rot) = (x, z, rot);
                if (len > 0) d.len = len;
                if (variant is { } v) d.variant = v;
                World.I.ClampToRoom(d);
                if (!World.I.CanPlace(d, out _)) { left++; return; }
                g.Add(Stat.Cash, ItemStats.Price(d), "Dev menu");
                World.I.Add(d);
            }
            foreach (var (type, x, z, rot, len) in Crowded) Put(type, x, z, rot, len, null);
            if (rooms) g.Find<Rooms>()?.OpenAll();
            foreach (var (room, type, x, z, rot, len, variant) in InRooms)
                if (Rooms.Area(room) is { } r) Put(type, r.xMin + x, r.yMin + z, rot, len, variant);

            if (g.Find<Staff>() is not { } staff) return left;
            foreach (var role in new[] { Role.Bartender, Role.Accountant }) if (!staff.Has(role)) staff.ForceHire(role);
            foreach (var d in g.Venue.hall.items)
            {
                if (!Staff.NeedsDealer(d) || staff.DealerOf(d.id) != null) continue;
                Worker free = null;
                foreach (var w in staff.All) if (w.Role == Role.Dealer && w.table == 0) free ??= w;
                staff.Assign(free ?? staff.ForceHire(Role.Dealer), d.id);
            }
            return left;
        }
    }
}
