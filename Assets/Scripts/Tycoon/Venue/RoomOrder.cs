using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Odaların ön kenardaki yeri (#444): yeni oda nereye açılır, komşu iki oda nasıl yer değiştirir. Yalnız LayoutData ile çalışır, ekransızdır.
    /// Oda taşınınca eşyası, sabit parçaları, duvar boyası ve kapısı birlikte gider. Zemin kareleri odanın içinden sayıldığı için kendiliğinden gelir.
    public static class RoomOrder
    {
        const float Tiny = .01f;
        public const string NoDoor = "Move things to make space for its door", NoSpace = "Not enough space left for this size", OnTheWall = "Take down what hangs on the street wall";

        /// Yeni odanın yeri: sol kenarı ve ona yer açmak için kayacak odalar (yeni sol kenarlarıyla).
        public class Spot { public float left; public readonly Dictionary<string, float> moves = new(); }

        public static List<RoomZone> Sorted(LayoutData l) => l.rooms.OrderBy(z => z.x).ToList();
        static float Left(RoomZone z) => z.x - z.w / 2;
        static float Right(RoomZone z) => z.x + z.w / 2;
        /// Kahvehane sokağa bakan vitrini yüzünden hep en baştadır.
        static bool First(string room) => room == nameof(RoomKind.Front);

        /// Ön kenarda boş kalan toplam uzunluk; sığacak bir odanın duvarı düşülmüş.
        public static float Free(LayoutData l) => Mathf.Max(0, l.room.w - l.rooms.Sum(z => z.w + HallPlan.Wall));

        /// Bu genişlikte bir odanın yeri. wish: tablodaki yeri, boşsa orası. Önce kimse kımıldamadan sığdığı ilk boşluk, olmazsa odalar sokağa doğru sıkışır. Yer yoksa null.
        public static Spot Find(LayoutData l, string room, float width, float? wish = null)
        {
            var h = HallPlan.Hall(l);
            var all = Sorted(l);
            var gaps = new List<(float a, float b)>();
            float at = h.xMin;
            foreach (var z in all) { gaps.Add((at, Left(z) - HallPlan.Wall)); at = Right(z) + HallPlan.Wall; }
            gaps.Add((at, h.xMax));
            if (wish is { } w && gaps.Exists(g => w >= g.a - Tiny && w + width <= g.b + Tiny)) return new Spot { left = w };
            foreach (var g in First(room) ? gaps.Take(1) : gaps)
                if (g.b - g.a >= width - Tiny) return new Spot { left = g.a };

            if (l.rooms.Sum(z => z.w + HallPlan.Wall) + width > h.width + Tiny) return null;
            var spot = new Spot();
            at = h.xMin;
            if (First(room)) { spot.left = at; at += width + HallPlan.Wall; }
            foreach (var z in all)
            {
                if (Mathf.Abs(Left(z) - at) > Tiny) spot.moves[z.room] = at;
                at += z.w + HallPlan.Wall;
            }
            if (!First(room)) spot.left = at;
            return spot;
        }

        /// room ile sağındaki (side 1) ya da solundaki (-1) komşusunun yeni yerleri. Aralarındaki boşluk aralarında kalır. Komşu yoksa ya da kahvehaneyse null.
        public static Dictionary<string, float> Swap(LayoutData l, string room, int side)
        {
            var all = Sorted(l);
            int i = all.FindIndex(z => z.room == room), j = i + side;
            if (i < 0 || j < 0 || j >= all.Count || First(all[i].room) || First(all[j].room)) return null;
            var (a, b) = side > 0 ? (all[i], all[j]) : (all[j], all[i]);
            return new Dictionary<string, float> { [b.room] = Left(a), [a.room] = Right(b) - a.w };
        }

        /// Bu taşıma neden olamaz? Olursa null ve taşınan odaların yeni kapıları. extra: taşıma bitince açılacak yeni oda.
        public static string WhyNot(LayoutData l, Dictionary<string, float> moves, out Dictionary<string, float> doors, (string room, float left, float width)? extra = null)
        {
            doors = new Dictionary<string, float>();
            if (extra is { } front && First(front.room) && l.items.Exists(i => i.host == -4 && i.u < -l.room.d / 2)) return OnTheWall;
            var was = moves.Count == 0 ? l : JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(l));
            var now = moves.Count == 0 ? l : JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(l));
            if (moves.Count > 0)
            {
                Apply(now, moves, null);
                // kapılar tek tek bulunur: her oda yerine geçtikçe sıradaki onun duvarını da görür
                var moved = now.rooms.FindAll(z => moves.ContainsKey(z.room));
                now.rooms.RemoveAll(moved.Contains);
                foreach (var z in moved)
                {
                    if (HallPlan.FindDoor(now, HallPlan.Of(z), z.door) is not { } door) return NoDoor;
                    doors[z.room] = z.door = door;
                    now.rooms.Add(z);
                }
                foreach (var z in moved) if (Reach(now, z.room) < Reach(was, z.room) * .9f) return NoDoor; // eşyanın arkasında kalan oda
            }
            return extra is { } e && HallPlan.FindDoor(now, new Rect(e.left, -l.room.d / 2 - HallPlan.Wall - HallPlan.DepthOf(l), e.width, HallPlan.DepthOf(l))) == null ? NoDoor : null;
        }

        /// Odaları yeni yerlerine taşır. doors: WhyNot'un bulduğu kapılar; null ise kapı odayla birlikte kayar.
        public static void Apply(LayoutData l, Dictionary<string, float> moves, Dictionary<string, float> doors)
        {
            var h = HallPlan.Hall(l);
            var steps = new List<(ItemData d, float dx, bool wall)>(); // önce hepsi bulunur: iki oda birbirinin yerine geçerken karışmasın
            foreach (var z in l.rooms)
            {
                if (!moves.TryGetValue(z.room, out float left)) continue;
                var r = HallPlan.Of(z);
                float dx = left - r.xMin;
                foreach (var d in l.items)
                {
                    bool wall = Catalog.Get(d.type) is { wall: true };
                    if (wall ? d.host == -3 && -d.u > r.xMin && -d.u < r.xMax : r.Contains(new Vector2(d.x, d.z))) steps.Add((d, dx, wall));
                }
                // yan duvar binanın dış duvarı olunca ya da olmaktan çıkınca boyanın adresi de değişir (Decor.Walls)
                bool end = r.xMax > h.xMax - Tiny, ends = left + z.w > h.xMax - Tiny, start = r.xMin < h.xMin + Tiny, starts = left < h.xMin + Tiny;
                foreach (var p in l.paints)
                {
                    if (p.room != z.room) continue;
                    if (end != ends && p.wall == (end ? 1 : 11)) { p.wall = ends ? 1 : 11; p.i = Mathf.RoundToInt(z.d / 2) - 1 - p.i; }
                    else if (start != starts && p.wall == (start ? 3 : 13)) p.wall = starts ? 3 : 13;
                }
                z.x += dx;
                z.door = doors != null && doors.TryGetValue(z.room, out float door) ? door : z.door + dx;
            }
            foreach (var (d, dx, wall) in steps) if (wall) d.u -= dx; else d.x += dx;
        }

        /// Odanın girişten yürünebilen kareleri.
        public static int Reach(LayoutData l, string room)
        {
            var nav = Walk(l);
            if (!nav.Nearest(new Vector2(-l.room.w / 2 + .5f, 0), 1, out var entry)) return 0;
            int inside = nav.Region(entry), n = 0;
            if (l.rooms.Find(z => z.room == room) is not { } zone) return 0;
            var r = HallPlan.Of(zone);
            for (float x = r.xMin + NavGrid.Cell / 2; x < r.xMax; x += NavGrid.Cell)
                for (float z = r.yMin + NavGrid.Cell / 2; z < r.yMax; z += NavGrid.Cell)
                    if (nav.Region(new Vector2(x, z)) == inside) n++;
            return n;
        }

        static NavGrid Walk(LayoutData l)
        {
            var blocks = new List<Obb>(HallPlan.Blocks(l));
            foreach (var d in l.items) if (Catalog.Get(d.type) is { wall: false }) blocks.AddRange(PlacedItem.NavBlocksOf(d, Catalog.Build(d)));
            var nav = new NavGrid();
            nav.Rebuild(HallPlan.All(l), blocks);
            return nav;
        }
    }
}
