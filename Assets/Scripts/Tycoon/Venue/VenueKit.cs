using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Mekânların ortak işi: yer tutucu salonla kaydedilmiş mekânı çizilmişine döndürmek ve denemek için doldurmak.
    /// Yeni mekân kendi ölçüsünü ve eşya listesini verir (ClubVenue, CasinoVenue).
    static class VenueKit
    {
        /// Salon hall'un görünüşüne döner. Eşyalar yerinden oynamaz, salon iki yana uzar. Oyuncunun seçtiği duvar, ahşap ve zemin kalır.
        public static void Upgrade(VenueData v, LayoutData hall, int newFloor)
        {
            if (v.hall.room.look == hall.room.look) return;
            RoomData was = v.hall.room, now = hall.room;
            now.w = Mathf.Max(now.w, was.w);
            now.d = Mathf.Max(now.d, was.d);
            if (was.wall != 0) now.wall = was.wall;
            if (was.wood != 0) now.wood = was.wood;
            if (was.floor != 0) now.floor = was.floor;
            else if (v.hall.works.Contains(nameof(RenovationKind.Floor))) now.floor = newFloor;
            v.hall.room = now;
            v.hall.people.speed = hall.people.speed;
        }

        /// Boş mekânı doldurur, tadilatı yapar, bütün odaları açar ve döşer, barmen, muhasebeci, sahneye sanatçı ve masalara krupiye bulur. Parasını önce kasaya yazar, dükkân geri alır.
        /// x ve z salonun ortasından, odadakiler odanın sol ön köşesinden. Konamayan eşya sayısını döner. rooms false: odasız, yalnız salon.
        public static int Furnish(Game g, IEnumerable<(string type, float x, float z, float rot, float len)> crowded,
            IEnumerable<(RoomKind room, string type, float x, float z, float rot, float len, int variant)> inRooms, bool rooms)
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
            foreach (var (type, x, z, rot, len) in crowded) Put(type, x, z, rot, len, null);
            if (rooms) g.Find<Rooms>()?.OpenAll();
            foreach (var (room, type, x, z, rot, len, variant) in inRooms)
                if (Rooms.Area(room) is { } r) Put(type, r.xMin + x, r.yMin + z, rot, len, variant);

            if (g.Find<Staff>() is not { } staff) return left;
            foreach (var role in new[] { Role.Bartender, Role.Accountant }) if (!staff.Has(role)) staff.ForceHire(role);
            if (Rooms.Has(RoomKind.Stage)) while (staff.Count(Role.Singer) < StaffTuning.Max(Role.Singer)) staff.ForceHire(Role.Singer);
            foreach (var d in g.Venue.hall.items)
            {
                while (d.id != 0 && !staff.HasDealers(d))
                {
                    Worker free = null;
                    foreach (var w in staff.All) if (w.Role == Role.Dealer && w.table == 0) free ??= w;
                    staff.Assign(free ?? staff.ForceHire(Role.Dealer), d.id);
                }
            }
            foreach (var d in staff.Desks()) while (staff.CashiersOf(d.id).Count < Staff.Windows(d)) staff.Assign(staff.ForceHire(Role.Cashier), d.id);
            // Çay ocağına çaycıyı ve tepsiyi kuran sistem tazelenir.
            g.Find<TeaService>()?.Sync();
            return left;
        }
    }
}
