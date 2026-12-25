using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    /// Binanın ölçüleri: salon ve ön kenarına (-z) dizilen odalar. Hepsi LayoutData'dan hesaplanır, ayrıca kaydedilmez.
    /// Salonun kendi ölçüsü (room.w, room.d) oda alınca değişmez: kapı, sokak ve eşyalar ona göre durduğu için hiçbiri kaymaz.
    /// Bina hep tek dikdörtgendir; odaların doldurmadığı yer kapalı kalır.
    public static class HallPlan
    {
        /// İç duvarın kalınlığı (NavGrid'in bir karesi), odanın parselsiz derinliği, salona açılan kapısının genişliği.
        public const float Wall = .2f, Depth = 4, Doorway = 1.2f;
        /// Kapının iki yanında boş kalan yer: bir kişi yanından geçebilsin.
        public const float Clear = .5f;
        /// Ön yüzün sokağa bakan vitrini, sol duvarın (3) o odaya düşen parçasının ortasında.
        public const float Shop = 2.4f;
        const float Tiny = .01f;

        /// Odaları derinleştiren iki parselin LayoutData.works'teki adları (#684).
        public const string DeeperKey = "Deeper", YardKey = "Yard";
        /// Bu binada odaların derinliği: 4, parsellerle 6 ya da 8 m. Bütün odalar aynı derinliktedir, bina dikdörtgen kalır.
        public static float DepthOf(LayoutData l) => Depth + (l.works.Contains(DeeperKey) ? Tycoon.Rooms.DeeperBy : 0) + (l.works.Contains(YardKey) ? Tycoon.Rooms.DeeperBy : 0);

        public static Rect Hall(LayoutData l) => new(-l.room.w / 2, -l.room.d / 2, l.room.w, l.room.d);
        public static Rect Of(RoomZone z) => new(z.x - z.w / 2, z.z - z.d / 2, z.w, z.d);

        /// Bütün binanın içi.
        public static Rect All(LayoutData l)
        {
            var r = Hall(l);
            foreach (var z in l.rooms) r.yMin = Mathf.Min(r.yMin, z.z - z.d / 2);
            return r;
        }

        /// p'nin içinde olduğu yer: salon ya da bir oda. Duvarın üstündeyse en yakını.
        public static Rect At(LayoutData l, Vector2 p)
        {
            var best = Hall(l);
            float near = Gap(best, p);
            foreach (var z in l.rooms)
            {
                var r = Of(z);
                float gap = Gap(r, p);
                if (gap < near) { near = gap; best = r; }
            }
            return best;
        }
        /// Eşyanın plandaki yeri (x, z). Duvardakinde asıldığı duvarın önü, ara bölmedekinde bölmenin yeri.
        public static Vector2 Spot(LayoutData l, ItemData d)
        {
            if (!Catalog.Get(d.type).wall) return new Vector2(d.x, d.z);
            if (d.host > 0) return l.items.Find(i => i.id == d.host) is { } wall ? new Vector2(wall.x, wall.z) : default;
            const float off = .2f;
            var h = Hall(l);
            return d.host switch { -1 => new Vector2(d.u, h.yMax - off), -2 => new Vector2(h.xMax - off, -d.u), -3 => new Vector2(-d.u, All(l).yMin + off), _ => new Vector2(h.xMin + off, d.u) };
        }
        static float Gap(Rect r, Vector2 p) => new Vector2(Mathf.Max(r.xMin - p.x, p.x - r.xMax, 0), Mathf.Max(r.yMin - p.y, p.y - r.yMax, 0)).sqrMagnitude;

        static List<RoomZone> InOrder(LayoutData l)
        {
            var list = new List<RoomZone>(l.rooms);
            list.Sort((a, b) => a.x.CompareTo(b.x));
            return list;
        }

        // ---------- duvarlar ----------
        /// Salonla odaların arasındaki duvarın parçaları; aradaki boşluklar kapılardır.
        public static List<Rect> Front(LayoutData l)
        {
            var list = new List<Rect>();
            if (l.rooms.Count == 0) return list;
            var h = Hall(l);
            float at = h.xMin;
            foreach (var z in InOrder(l))
            {
                list.Add(Rect.MinMaxRect(at, h.yMin - Wall, z.door - Doorway / 2, h.yMin));
                at = z.door + Doorway / 2;
            }
            list.Add(Rect.MinMaxRect(at, h.yMin - Wall, h.xMax, h.yMin));
            return list;
        }

        /// Odaların arasında kalanlar: ya yalnız duvar ya da henüz alınmamış, kapalı yer.
        public static List<Rect> Between(LayoutData l)
        {
            var list = new List<Rect>();
            if (l.rooms.Count == 0) return list;
            var h = Hall(l);
            float at = h.xMin, y0 = All(l).yMin, y1 = h.yMin - Wall;
            foreach (var z in InOrder(l))
            {
                var r = Of(z);
                if (r.xMin > at + Tiny) list.Add(Rect.MinMaxRect(at, y0, r.xMin, y1));
                at = r.xMax;
            }
            if (h.xMax > at + Tiny) list.Add(Rect.MinMaxRect(at, y0, h.xMax, y1));
            return list;
        }
        public static bool IsClosed(Rect between) => between.width > Wall * 1.5f;

        /// Eşyalar dışında yürümeyi kapatan her şey.
        public static IEnumerable<Obb> Blocks(LayoutData l)
        {
            foreach (var r in Front(l)) yield return Box(r);
            foreach (var r in Between(l)) yield return Box(r);
            foreach (var z in l.rooms) foreach (var (area, solid) in RoomFixtures.Of(z)) if (solid) yield return Box(area);
        }

        /// Gezinen kimsenin uğramadığı odalar (RoomDef.shut).
        public static IEnumerable<Rect> Shut(LayoutData l)
        {
            foreach (var z in l.rooms) if (Tycoon.RoomDefs.Of(z) is { shut: true }) yield return Of(z);
        }

        /// place, odayla gelen sabit bir parçanın üstüne geliyor mu?
        public static bool OnFixture(LayoutData l, Obb place)
        {
            foreach (var z in l.rooms) foreach (var (area, _) in RoomFixtures.Of(z)) if (place.Overlaps(Box(area), .02f)) return true;
            return false;
        }
        static Obb Box(Rect r) => Obb.Of(r.center, 0, Vector2.zero, r.size);

        /// Dış duvarın bir şey asılabilen aralıkları, duvarın kendi ekseninde (ItemData.u). Eksenin sıfırı salonun ortasıdır, oda alınca değişmez.
        public static List<(float a, float b)> Spans(LayoutData l, int wall)
        {
            var h = Hall(l);
            float half = (wall is 0 or 2 ? h.width : h.height) / 2;
            var list = new List<(float a, float b)>();
            if (wall != 2 || l.rooms.Count == 0) list.Add((-half, half));
            foreach (var z in l.rooms)
            {
                var r = Of(z);
                if (wall == 1 && r.xMax > h.xMax - Tiny) list.Add((-r.yMax, -r.yMin));
                if (wall == 2) list.Add((-r.xMax, -r.xMin));
                if (wall != 3 || r.xMin > h.xMin + Tiny) continue;
                if (HasShop(z)) { list.Add((r.yMin, z.z - Shop / 2)); list.Add((z.z + Shop / 2, r.yMax)); }
                else list.Add((r.yMin, r.yMax));
            }
            return list;
        }

        public static bool HasShop(RoomZone z) => z != null && z.room == nameof(Tycoon.RoomKind.Front);

        // ---------- kapılar ----------
        /// Odanın kapısında ve iki yanında boş kalması gereken yer.
        public static Obb Way(LayoutData l, RoomZone z) => Obb.Of(new Vector2(z.door, -l.room.d / 2 - Wall / 2), 0, Vector2.zero, new Vector2(Doorway, Wall + Clear * 2));

        /// Yeni odanın kapısı için salonda önü boş ve girişten yürünebilen yer, ortaya en yakın olanı. Yoksa null: oda o an açılamaz.
        /// wish: taşınan odanın eski kapısının yeni yeri; önce o, sonra ona en yakını denenir. Taşınan oda dolu geldiği için kapının iç yanı da boş olmalı.
        public static float? FindDoor(LayoutData l, Rect room, float? wish = null)
        {
            var h = Hall(l);
            var things = new List<Obb>();
            var blocks = new List<Obb>(Blocks(l));
            foreach (var d in l.items)
            {
                var def = Catalog.Get(d.type);
                if (def == null || def.wall) continue;
                var b = Catalog.Build(d);
                if (!def.flat) things.Add(PlacedItem.FootprintOf(d, b));
                blocks.AddRange(PlacedItem.NavBlocksOf(d, b));
            }
            var nav = new NavGrid();
            nav.Rebuild(All(l), blocks);
            if (!nav.Nearest(new Vector2(h.xMin + .5f, 0), 1, out var entry)) return null;
            int inside = nav.Region(entry);

            float reach = room.width / 2 - Doorway / 2 - .1f, from = Mathf.Clamp(wish ?? room.center.x, room.center.x - reach, room.center.x + reach);
            for (float off = 0; off <= reach + Mathf.Abs(from - room.center.x) + Tiny; off += .05f)
                foreach (float x in new[] { from - off, from + off })
                {
                    if (Mathf.Abs(x - room.center.x) > reach + Tiny) continue;
                    var way = wish == null
                        ? Obb.Of(new Vector2(x, h.yMin + Clear / 2), 0, Vector2.zero, new Vector2(Doorway, Clear))
                        : Obb.Of(new Vector2(x, h.yMin - Wall / 2), 0, Vector2.zero, new Vector2(Doorway, Wall + Clear * 2));
                    if (!things.Exists(t => t.Overlaps(way, .02f)) && nav.Region(new Vector2(x, h.yMin + NavGrid.Cell * 1.5f)) == inside) return x;
                }
            return null;
        }
    }
}
