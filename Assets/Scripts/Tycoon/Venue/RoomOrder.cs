using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Odaların ön kenardaki yeri (#444): yeni oda nereye açılır, iki oda nasıl yer değiştirir. Yalnız LayoutData ile çalışır, ekransızdır.
    /// Oda taşınınca eşyası, sabit parçaları, duvar boyası ve kapısı birlikte gider. Zemin kareleri odanın içinden sayıldığı için kendiliğinden gelir.
    public static class RoomOrder
    {
        const float Tiny = .01f;
        public const string NoDoor = "Move things to make space for its door", NoSpace = "Not enough space left for this size", OnTheWall = "Take down what hangs on the street wall";

        /// Yeni odanın yeri: sol kenarı ve ona yer açmak için kayacak odalar (yeni sol kenarlarıyla).
        public class Spot { public float left; public readonly Dictionary<string, float> moves = new(); }

        public static List<RoomZone> Sorted(LayoutData l) => HallPlan.Spread(l) ? l.rooms.OrderBy(z => z.edge == HallPlan.AtLeft ? -1 : z.edge).ThenBy(z => z.x).ToList() : l.rooms.OrderBy(z => z.x).ToList();
        static float Left(RoomZone z) => z.x - z.w / 2;
        static float Right(RoomZone z) => z.x + z.w / 2;
        /// Kahvehane sokağa bakan vitrini yüzünden hep en baştadır.
        static bool First(string room) => room == nameof(RoomKind.Front);

        /// Ön kenarda boş kalan toplam uzunluk; sığacak bir odanın duvarı düşülmüş.
        public static float Free(LayoutData l) => Mathf.Max(0, l.room.w - l.rooms.Sum(z => z.w + HallPlan.Wall));

        /// Ön kenardaki boşluklar, sokaktan başlayarak (#991).
        public static List<(float a, float b)> Gaps(LayoutData l)
        {
            var h = HallPlan.Hall(l);
            var gaps = new List<(float a, float b)>();
            float at = h.xMin;
            foreach (var z in Sorted(l)) { gaps.Add((at, Left(z) - HallPlan.Wall)); at = Right(z) + HallPlan.Wall; }
            gaps.Add((at, h.xMax));
            return gaps;
        }

        /// Bu genişlikte bir odanın yeri. wish: tablodaki yeri, boşsa orası. Önce kimse kımıldamadan sığdığı ilk boşluk, olmazsa odalar sokağa doğru sıkışır. Yer yoksa null.
        public static Spot Find(LayoutData l, string room, float width, float? wish = null)
        {
            var h = HallPlan.Hall(l);
            var all = Sorted(l);
            var gaps = Gaps(l);
            if (wish is { } w && gaps.Exists(g => w >= g.a - Tiny && w + width <= g.b + Tiny)) return new Spot { left = w };
            foreach (var g in First(room) ? gaps.Take(1) : gaps)
                if (g.b - g.a >= width - Tiny) return new Spot { left = g.a };

            if (l.rooms.Sum(z => z.w + HallPlan.Wall) + width > h.width + Tiny) return null;
            var spot = new Spot();
            float at = h.xMin;
            if (First(room)) { spot.left = at; at += width + HallPlan.Wall; }
            foreach (var z in all)
            {
                if (Mathf.Abs(Left(z) - at) > Tiny) spot.moves[z.room] = at;
                at += z.w + HallPlan.Wall;
            }
            if (!First(room)) spot.left = at;
            return spot;
        }

        /// side: sıralamada kaç oda sağa (+) ya da sola (-). Aradakiler en farkı kadar kayar, boşluklar korunur.
        public static Dictionary<string, float> Swap(LayoutData l, string room, int side)
        {
            var all = Sorted(l);
            int i = all.FindIndex(z => z.room == room), j = i + side;
            if (i < 0 || j < 0 || j >= all.Count || i == j) return null;
            if (i > j) (i, j) = (j, i);
            var a = all[i];
            var b = all[j];
            if (First(a.room) || First(b.room)) return null;
            var moves = new Dictionary<string, float> { [b.room] = Left(a), [a.room] = Right(b) - a.w };
            if (a.w != b.w)
                for (int k = i + 1; k < j; k++) moves[all[k].room] = Left(all[k]) + (b.w - a.w);
            return moves;
        }

        /// Bu taşıma neden olamaz? Olursa null ve taşınan odaların yeni kapıları. extra: taşıma bitince açılacak yeni oda.
        public static string WhyNot(LayoutData l, Dictionary<string, float> moves, out Dictionary<string, float> doors, (string room, float left, float width)? extra = null)
        {
            doors = new Dictionary<string, float>();
            if (extra is { } front && First(front.room) && l.items.Exists(i => i.host == -4 && i.u < -l.room.d / 2)) return OnTheWall;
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
                // Arada kayan odalar için yolu her defasında baştan kurma.
                var before = Walk(l);
                var after = Walk(now);
                foreach (var z in moved) if (Reach(now, z.room, after) < Reach(l, z.room, before) * .9f) return NoDoor;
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
        public static int Reach(LayoutData l, string room) => Reach(l, room, Walk(l));

        static int Reach(LayoutData l, string room, NavGrid nav)
        {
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

    public partial class Rooms
    {
        static int Offset(RoomKind from, RoomKind to)
        {
            if (Hall == null) return 0;
            var all = RoomOrder.Sorted(Hall);
            int i = all.FindIndex(z => z.room == from.ToString()), j = all.FindIndex(z => z.room == to.ToString());
            return i < 0 || j < 0 ? 0 : j - i;
        }

        public bool Swap(RoomKind from, RoomKind to) => Swap(from, Offset(from, to));

        /// Yalnız oda merkezlerini kopyala. Komşuluk farkı yüzde puan ve misafir sayısıdır.
        public (string why, int drinks, int vips) PreviewSwap(RoomKind from, RoomKind to)
        {
            int side = Offset(from, to);
            if (WhyNotSwap(from, side) is { } why)
            {
                if (from == RoomKind.Front || to == RoomKind.Front) why = "The front stays on the street";
                else if (why == "") why = from == to ? "Pick another room" : "Buy the room first";
                return (why, 0, 0);
            }
            if (Spread) return (null, 0, 0); // 1. mekânda komşuluk kuralı yok
            var moves = RoomOrder.Swap(Hall, from.ToString(), side);
            var after = new LayoutData();
            foreach (var z in Hall.rooms)
                after.rooms.Add(new RoomZone { room = z.room, w = z.w, x = moves.TryGetValue(z.room, out float left) ? left + z.w / 2 : z.x });
            int Change(RoomKind a, RoomKind b) => Works(a) && Works(b)
                ? (Beside(after, a, b) ? 1 : 0) - (Beside(Hall, a, b) ? 1 : 0) : 0;
            return (null, Change(RoomKind.Bar, RoomKind.Stage) * DrinkPercent, -Change(RoomKind.Toilet, RoomKind.Vip) * VipLostToToilet);
        }

        static int DrinkPercent => Mathf.RoundToInt((BarBesideStage - 1) * 100);
    }
}
