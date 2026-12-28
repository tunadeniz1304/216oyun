using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    /// Binanın ölçüleri: salon ve ön kenarına (-z) dizilen odalar. Hepsi LayoutData'dan hesaplanır, ayrıca kaydedilmez.
    /// Salonun kendi ölçüsü (room.w, room.d) oda alınca değişmez: kapı, sokak ve eşyalar ona göre durduğu için hiçbiri kaymaz.
    /// 2. ve 3. mekânda bina hep tek dikdörtgendir; odaların doldurmadığı yer kapalı kalır.
    /// 1. mekânda (Spread) odalar üç kenara dağılır, her biri salona eklenmiş ayrı bir çıkıntıdır (#986, HallPlan.Edges.cs).
    public static partial class HallPlan
    {
        /// İç duvarın kalınlığı (NavGrid'in bir karesi), odanın parselsiz derinliği, salona açılan kapısının genişliği.
        public const float Wall = .2f, Depth = 4, Doorway = 1.2f;
        /// Kapının iki yanında boş kalan yer: bir kişi yanından geçebilsin.
        public const float Clear = .5f;
        /// Ön yüzün sokağa bakan vitrini, sol duvarın (3) o odaya düşen parçasının ortasında.
        public const float Shop = 2.4f, ShopWidth = 4.4f, ShopDepth = 2.4f, ShopOut = Wall + ShopDepth;
        public static float DoorX(LayoutData l)
        {
            float x = -l.room.w / 2;
            if (Spread(l)) foreach (var z in l.rooms) if (z.edge == AtLeft) return x - ShopOut;
            return x;
        }
        const float Tiny = .01f;

        /// Odaları derinleştiren iki parselin LayoutData.works'teki adları (#684).
        public const string DeeperKey = "Deeper", YardKey = "Yard";
        /// Bu binada odaların derinliği: 4, parsellerle 6 ya da 8 m. Sokaktaki kahvehane hariç.
        public static float DepthOf(LayoutData l) => Depth + (l.works.Contains(DeeperKey) ? Tycoon.Rooms.DeeperBy : 0) + (l.works.Contains(YardKey) ? Tycoon.Rooms.DeeperBy : 0);

        public static Rect Hall(LayoutData l) => new(-l.room.w / 2, -l.room.d / 2, l.room.w, l.room.d);
        public static Rect Of(RoomZone z) => new(z.x - z.w / 2, z.z - z.d / 2, z.w, z.d);

        /// Bütün binanın içi.
        public static Rect All(LayoutData l)
        {
            var r = Hall(l);
            foreach (var z in l.rooms)
            {
                if (z.edge == AtBack) r.yMax = Mathf.Max(r.yMax, z.z + z.d / 2);
                else if (z.edge == AtLeft) r.xMin = Mathf.Min(r.xMin, z.x - z.w / 2);
                else if (z.edge == AtRight) r.xMax = Mathf.Max(r.xMax, z.x + z.w / 2);
                else r.yMin = Mathf.Min(r.yMin, z.z - z.d / 2);
            }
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
            if (d.host > 0) return l.items.Find(i => i.id == d.host) is { } host ? new Vector2(host.x, host.z) : default;
            const float off = .2f;
            int wall = -d.host - 1;
            float at = Far(l, wall) + Off(l, wall, d.u) - off;
            return wall switch { 0 => new Vector2(d.u, at), 1 => new Vector2(at, -d.u), 2 => new Vector2(-d.u, -at), _ => new Vector2(-at, d.u) };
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
            if (Spread(l)) { foreach (var z in l.rooms) foreach (var r in DoorWall(l, z)) list.Add(Out(z.edge, r)); return list; }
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
            if (l.rooms.Count == 0 || Spread(l)) return list;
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
            if (Spread(l)) foreach (var r in Outside(l)) yield return Box(r);
            foreach (var z in l.rooms) foreach (var (area, solid) in RoomFixtures.Of(z)) if (solid) yield return Box(area);
            if (Tycoon.Game.I?.Phase == Tycoon.Phase.Night) foreach (var z in l.rooms) if (Tycoon.Rooms.Unfinished(z)) yield return Way(l, z); // perdeli kapı (#992)
        }

        /// Gezinen kimsenin uğramadığı odalar (RoomDef.shut).
        public static IEnumerable<Rect> Shut(LayoutData l)
        {
            foreach (var z in l.rooms) if (Tycoon.RoomDefs.Of(z) is { shut: true } || Tycoon.Rooms.Unfinished(z)) yield return Of(z);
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
            if (Spread(l)) { foreach (var r in Runs(l, wall)) if (r.room != nameof(Tycoon.RoomKind.Front)) list.Add((r.a, r.b)); return list; } // dükkânın duvarı alçaktır, bir şey asılmaz (#988)
            if (wall != 2 || l.rooms.Count == 0) list.Add((-half, half));
            foreach (var z in l.rooms)
            {
                var r = Of(z);
                if (z.room == nameof(Tycoon.RoomKind.Terrace)) continue; // korkuluğa bir şey asılmaz (#1006)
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
        public static Obb Way(LayoutData l, RoomZone z) => WayAt(l, z.edge, z.edge is AtLeft or AtBack ? -z.door : z.door);
        static Obb WayAt(LayoutData l, int edge, float x)
        {
            float y = PlainHall(l, edge).yMin;
            if (edge == AtLeft) return Box(Rect.MinMaxRect(y - ShopOut, -.75f, y + Clear, .75f));
            return Box(Out(edge, Rect.MinMaxRect(x - Doorway / 2, y - Wall - Clear, x + Doorway / 2, y + Clear)));
        }
        /// Odanın kapısının önü (ileri > 0) ya da içi (ileri < 0), kapıdan bu kadar uzakta.
        public static Vector2 AtDoor(LayoutData l, RoomZone z, float ahead) => Out(z.edge, new Vector2(Plain(z).door, ahead > 0 ? PlainHall(l, z.edge).yMin + ahead : Of(Plain(z)).yMax + ahead));

        /// Yeni odanın kapısı için salonda önü boş ve girişten yürünebilen yer, ortaya en yakın olanı. Yoksa null: oda o an açılamaz.
        /// wish: taşınan odanın eski kapısının yeni yeri; önce o, sonra ona en yakını denenir. Taşınan oda dolu geldiği için kapının iç yanı da boş olmalı.
        /// room ve dönen yer, oda ön kenardaymış gibi ölçülür (Plain); edge kenarı söyler.
        public static float? FindDoor(LayoutData l, Rect room, float? wish = null, int edge = AtFront) => new DoorSearch(l).At(room, wish, edge);

        /// Aynı salonda birçok yer denenirken eşyaya ve yola bir kez bakılır.
        public class DoorSearch
        {
            readonly LayoutData l;
            readonly List<Obb> things = new();
            readonly NavGrid nav = new();
            readonly int inside;
            readonly bool open;

            public DoorSearch(LayoutData l)
            {
                this.l = l;
                var blocks = new List<Obb>(Blocks(l));
                foreach (var d in l.items)
                {
                    var def = Catalog.Get(d.type);
                    if (def == null || def.wall) continue;
                    var b = Catalog.Build(d);
                    if (!def.flat) things.Add(PlacedItem.FootprintOf(d, b));
                    blocks.AddRange(PlacedItem.NavBlocksOf(d, b));
                }
                nav.Rebuild(All(l), blocks);
                open = nav.Nearest(new Vector2(Hall(l).xMin + .5f, 0), 1, out var entry);
                if (open) inside = nav.Region(entry);
            }

            /// Kapı tam burada açılabilir mi? Taşınan oda dolu geldiği için kapının iki yanına da bakılır.
            public bool Free(float x, int edge)
            {
                var way = WayAt(l, edge, x);
                return open && !things.Exists(t => t.Overlaps(way, .02f)) && nav.Region(Out(edge, new Vector2(x, PlainHall(l, edge).yMin + NavGrid.Cell * 1.5f))) == inside;
            }

            public float? At(Rect room, float? wish = null, int edge = AtFront)
            {
                if (!open) return null;
                if (edge == AtLeft) return Free(0, edge) ? 0f : null;
                var h = PlainHall(l, edge);
                float reach = room.width / 2 - Doorway / 2 - .1f, from = Mathf.Clamp(wish ?? room.center.x, room.center.x - reach, room.center.x + reach);
                for (float off = 0; off <= reach + Mathf.Abs(from - room.center.x) + Tiny; off += .05f)
                    foreach (float x in new[] { from - off, from + off })
                    {
                        if (Mathf.Abs(x - room.center.x) > reach + Tiny) continue;
                        var way = wish == null ? Box(Out(edge, new Rect(x - Doorway / 2, h.yMin, Doorway, Clear))) : WayAt(l, edge, x);
                        if (!things.Exists(t => t.Overlaps(way, .02f)) && nav.Region(Out(edge, new Vector2(x, h.yMin + NavGrid.Cell * 1.5f))) == inside) return x;
                    }
                return null;
            }
        }
    }
}
