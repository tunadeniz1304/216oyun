using System.Collections.Generic;
using System.Text;
using Casino.Tycoon;
using UnityEngine;

namespace Casino.EditorTools
{
    /// Denge botunun eşya koyması: salonu ekrana kurmadan boş yer bulur. Kurallar World.CanPlace ile aynıdır,
    /// ek olarak bütün oyun yerlerine kapıdan yürünebilmesi aranır. Yeni oda gelince değişmesi gerekmez, yerleri HallPlan ve Rooms'tan okur.
    public static class BotHall
    {
        /// Bulunan yerler: aynı salona aynı eşya hep aynı yere konur, 800 oyunda bir kere aranır.
        static readonly Dictionary<string, (bool ok, Vector3 at, int host, float u)> known = new();
        static readonly NavGrid nav = new();
        const float FrontClear = 1.3f;

        public static void Forget() => known.Clear();

        /// Eşyaya yer bulur ve konumunu yazar. room: yalnız bu odada ara. Yer yoksa false.
        public static bool Find(LayoutData l, ItemData d, RoomKind? room = null)
        {
            string key = Key(l, d, room);
            if (!known.TryGetValue(key, out var spot))
            {
                bool ok = Catalog.Get(d.type).wall ? OnWall(l, d) : OnFloor(l, d, room);
                known[key] = spot = (ok, new Vector3(d.x, d.z, d.rot), d.host, d.u);
            }
            (d.x, d.z, d.rot, d.host, d.u) = (spot.at.x, spot.at.y, spot.at.z, spot.host, spot.u);
            return spot.ok;
        }

        /// d daha önce buraya sığmıştı; aradan yalnız eşya eklendiyse ilk boş yer hâlâ burasıdır. Doluysa false.
        public static bool Still(LayoutData l, ItemData d, Vector3 spot, RoomKind? room = null)
        {
            if (Catalog.Get(d.type).wall) return false;
            var old = new Vector3(d.x, d.z, d.rot);
            (d.x, d.z, d.rot) = (spot.x, spot.y, spot.z);
            var zone = room is { } kind ? l.rooms.Find(z => z.room == kind.ToString()) : null;
            if ((room == null || zone != null) && Fits(l, d, PlacedItem.FootprintOf(d, Catalog.Build(d)), zone != null ? HallPlan.Of(zone) : HallPlan.Hall(l), Standing(l)) && Reachable(l, d)) return true;
            (d.x, d.z, d.rot) = (old.x, old.y, old.z);
            return false;
        }

        static string Key(LayoutData l, ItemData d, RoomKind? room)
        {
            var s = new StringBuilder();
            s.Append(l.room.w).Append('x').Append(l.room.d).Append(d.type).Append(d.len).Append(room);
            foreach (var z in l.rooms) s.Append('|').Append(z.room).Append(z.edge).Append(z.door).Append('x').Append(z.w).Append('x').Append(z.d);
            foreach (var i in l.items) s.Append('|').Append(i.type).Append(i.len).Append(',').Append(i.x).Append(',').Append(i.z).Append(',').Append(i.rot).Append(',').Append(i.host).Append(',').Append(i.u);
            return s.ToString();
        }

        // ---------- zemin ----------
        static bool OnFloor(LayoutData l, ItemData d, RoomKind? room)
        {
            var hall = HallPlan.Hall(l);
            var zone = room is { } kind ? l.rooms.Find(z => z.room == kind.ToString()) : null;
            if (room != null && zone == null) return false;
            var area = zone != null ? HallPlan.Of(zone) : hall;
            bool rooms = zone == null && RoomDefs.Lots(Game.I.Venue.tier).Length > 0;
            float Step = area.width * area.height > 120 ? .5f : .25f; // büyük salonda kaba adım yeter
            var things = Standing(l); // arama boyunca değişmez: bir kere hesaplanır
            var shape = Catalog.Build(d);
            foreach (float rot in new[] { 0f, 90, 180, 270 })
                for (float z = area.yMax; z >= area.yMin; z -= Step)
                    for (float x = area.xMin; x <= area.xMax; x += Step)
                    {
                        (d.x, d.z, d.rot) = (x, z, rot);
                        var o = PlacedItem.FootprintOf(d, shape);
                        // odaların açılacağı kenar boş kalsın, sonradan alınan odanın kapısı sığsın
                        if (rooms && o.c.y - o.Extents.y < hall.yMin + FrontClear) continue;
                        if (Fits(l, d, o, area, things) && Reachable(l, d)) return true;
                    }
            return false;
        }

        /// Yerde duranların kapladığı yerler.
        static List<Obb> Standing(LayoutData l)
        {
            var things = new List<Obb>();
            foreach (var i in l.items)
            {
                var def = Catalog.Get(i.type);
                if (!def.wall && !def.flat) things.Add(PlacedItem.FootprintOf(i, Catalog.Build(i)));
            }
            return things;
        }

        static bool Fits(LayoutData l, ItemData d, Obb o, Rect r, List<Obb> things)
        {
            var e = o.Extents;
            if (o.c.x - e.x < r.xMin - .02f || o.c.x + e.x > r.xMax + .02f || o.c.y - e.y < r.yMin - .02f || o.c.y + e.y > r.yMax + .02f) return false;
            if (Catalog.Get(d.type).flat) return Rooms.WhyNotHere(d.type, o) == null;
            foreach (var t in things) if (o.Overlaps(t, .06f)) return false;
            if (o.Overlaps(Obb.Of(new Vector2(-l.room.w / 2 + .45f, 0), 0, Vector2.zero, new Vector2(.9f, World.DoorWidth)), .02f)) return false;
            foreach (var z in l.rooms) if (o.Overlaps(HallPlan.Way(l, z), .02f)) return false;
            return Rooms.WhyNotHere(d.type, o) == null;
        }

        /// d konunca salondaki bütün oyun yerlerine ve odalara kapıdan yürünebiliyor mu?
        public static bool Reachable(LayoutData l, ItemData d = null)
        {
            var all = new List<ItemData>(l.items);
            if (d != null) all.Add(d);
            var blocks = new List<Obb>(HallPlan.Blocks(l));
            foreach (var i in all) blocks.AddRange(PlacedItem.NavBlocksOf(i, Catalog.Build(i)));
            nav.Rebuild(HallPlan.All(l), blocks);
            int inside = nav.Region(new Vector2(-l.room.w / 2 + .5f, 0));
            if (inside == 0) return false;
            foreach (var z in l.rooms) if (nav.Region(HallPlan.AtDoor(l, z, .3f)) != inside) return false;
            foreach (var i in all)
            {
                if (HouseEdge.Of(i.type) == null) continue;
                foreach (var s in Catalog.Build(i).seats)
                {
                    if (s.kind is not (SeatKind.Table or SeatKind.Slot)) continue;
                    var p = Quaternion.Euler(0, i.rot, 0) * s.pos * i.scale;
                    var at = new Vector2(i.x + p.x, i.z + p.z);
                    if (l.rooms.Count > 0) nav.Pin(at, HallPlan.At(l, new Vector2(i.x, i.z)));
                    if (!nav.Nearest(at, 1.6f, out _, inside)) return false;
                }
            }
            return true;
        }

        // ---------- duvar ----------
        static bool OnWall(LayoutData l, ItemData d)
        {
            var h = World.WallHalf(d);
            bool zone = Zones.Radius(d.type) > 0; // klima ve kamera en çok masayı kapsayan yere, ötekiler ilk boş yere (#447)
            (int host, float u, int tables) best = (0, 0, -1);
            foreach (int host in new[] { -1, -2 })
                foreach (var (a, b) in HallPlan.Spans(l, -host - 1))
                    for (float u = a + h.x; u <= b - h.x; u += .25f)
                    {
                        (d.host, d.u) = (host, u);
                        if (l.items.Exists(i => Catalog.Get(i.type).wall && i.host == host && Near(i, d, h))) continue;
                        if (!zone) return true;
                        int tables = Zones.Reached(l, d).Count;
                        if (tables > best.tables) best = (host, u, tables);
                    }
            (d.host, d.u) = (best.host, best.u);
            return best.tables >= 0;
        }
        static bool Near(ItemData i, ItemData d, Vector2 h)
        {
            var q = World.WallHalf(i);
            return Mathf.Abs(i.u - d.u) < h.x + q.x - .02f && Mathf.Abs(i.h - d.h) < h.y + q.y - .02f;
        }
    }
}
