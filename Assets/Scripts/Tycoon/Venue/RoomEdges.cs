using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// 1. mekânın odaları üç kenara dağılır (#986): kahvehane solda girişte, tuvalet arkada, bar sağda. Her kenarda bir oda durur.
    /// Yalnız LayoutData ile çalışır, ekransızdır. Ölçülerin hepsi oda ön kenardaymış gibidir (HallPlan.Plain).
    public static class RoomEdges
    {
        public const string Hung = "Take down what hangs where the room opens";
        const float Step = .2f, Tiny = .01f;

        /// Odanın önce denediği kenar başta. Kahvehanenin vitrini sokağa baktığı için yeri değişmez.
        static int[] Order(string room) => room switch
        {
            nameof(RoomKind.Front) => new[] { HallPlan.AtLeft },
            nameof(RoomKind.Bar) => new[] { HallPlan.AtRight, HallPlan.AtBack },
            _ => new[] { HallPlan.AtBack, HallPlan.AtRight },
        };
        static bool Taken(LayoutData l, int edge) => l.rooms.Exists(z => z.edge == edge);

        /// Odanın o kenarda durabileceği yerlerin sol uçları, tercih edilenden başlayarak: arka kenarda sokak tarafı, sağ kenarda ön taraf.
        /// Oralarda salonun yüksek duvarı ilk bakışta odanın önünü kesmez.
        static IEnumerable<float> Lefts(LayoutData l, int edge, float width)
        {
            var h = HallPlan.PlainHall(l, edge);
            if (edge == HallPlan.AtLeft)
            {
                if (HallPlan.ShopWidth <= h.width + Tiny) yield return -HallPlan.ShopWidth / 2;
                yield break;
            }
            if (width > h.width + Tiny) yield break;
            bool right = edge == HallPlan.AtBack;
            for (float x = 0; x <= h.width - width + Tiny; x += Step) yield return right ? h.xMax - width - x : h.xMin + x;
        }

        /// Boş kenarların ilkinde, tercih edilen yerde duran oda; kapısının önüne bakılmaz. Boş kenar yoksa null.
        public static RoomZone First(LayoutData l, string room, float width, bool ignoreOthers = false)
        {
            foreach (int edge in Order(room))
                if (ignoreOthers || !Taken(l, edge))
                    foreach (float left in Lefts(l, edge, width)) return HallPlan.Turned(HallPlan.PlainAt(l, room, edge, left, width), edge);
            return null;
        }

        /// Yeni odanın yeri: açılacağı duvarda bir şey asılı olmayan ve kapısına yürünen ilk yer. Yoksa null ve nedeni.
        public static RoomZone Find(LayoutData l, string room, float width, out string why)
        {
            why = RoomOrder.NoSpace;
            HallPlan.DoorSearch doors = null;
            foreach (int edge in Order(room))
            {
                if (Taken(l, edge)) continue;
                foreach (float left in Lefts(l, edge, width))
                {
                    var p = HallPlan.PlainAt(l, room, edge, left, width);
                    if (Hangs(l, p, edge).Count > 0) { if (why != RoomOrder.NoDoor) why = Hung; continue; }
                    doors ??= new HallPlan.DoorSearch(l);
                    if (doors.At(HallPlan.Of(p), null, edge) is not { } door) { why = RoomOrder.NoDoor; continue; }
                    p.door = door;
                    why = null;
                    return HallPlan.Turned(p, edge);
                }
            }
            return null;
        }

        /// Odanın açılacağı yerde salon duvarına asılı olanlar.
        static List<ItemData> Hangs(LayoutData l, RoomZone plain, int edge)
        {
            var r = HallPlan.Of(plain);
            int host = -HallPlan.WallOf(edge, 2) - 1;
            return l.items.FindAll(d =>
            {
                if (d.host != host || Catalog.Get(d.type) is not { wall: true }) return false;
                float half = World.WallHalf(d).x - .02f;
                return d.u + half > -r.xMax && d.u - half < -r.xMin;
            });
        }
        /// Yeni oda, açılacağı yerde asılı bir şey varken açılamaz. Geri alma listesindeki eski hâller de buna uymalı.
        public static bool Clear(LayoutData l, RoomZone z) => Hangs(l, HallPlan.Plain(z), z.edge).Count == 0;

        // ---------- taşıma ----------
        /// Odaları yeni yerlerine taşır: içindekiler, duvarındakiler, boyası ve kareleri birlikte gider.
        public static void Carry(LayoutData l, List<RoomZone> to)
        {
            var steps = new List<Action>(); // önce hepsi bulunur: iki oda birbirinin yerine geçerken karışmasın
            foreach (var goal in to)
            {
                if (l.rooms.Find(z => z.room == goal.room) is not { } z) continue;
                var now = HallPlan.Of(z);
                Vector2 step = HallPlan.Of(HallPlan.Plain(goal)).min - HallPlan.Of(HallPlan.Plain(z)).min;
                int from = z.edge;
                float turn = HallPlan.Yaw(goal.edge) - HallPlan.Yaw(from);
                foreach (var d in l.items)
                {
                    if (Catalog.Get(d.type) is not { } def) continue;
                    if (!def.wall)
                    {
                        var at = new Vector2(d.x, d.z);
                        if (!now.Contains(at)) continue;
                        steps.Add(() =>
                        {
                            var p = HallPlan.Out(goal.edge, HallPlan.In(from, at) + step);
                            (d.x, d.z, d.rot) = (p.x, p.y, turn == 0 ? d.rot : Mathf.Repeat(d.rot + turn, 360));
                        });
                    }
                    else if (d.host < 0)
                        foreach (var run in HallPlan.Runs(l, -d.host - 1))
                        {
                            if (run.room != z.room || d.u < run.a || d.u > run.b) continue;
                            int own = run.wall;
                            steps.Add(() =>
                            {
                                d.host = -HallPlan.WallOf(goal.edge, own) - 1;
                                d.u += own switch { 1 => -step.y, 2 => -step.x, _ => step.y };
                            });
                            break;
                        }
                }
                steps.Add(() => (z.edge, z.x, z.z, z.w, z.d, z.door) = (goal.edge, goal.x, goal.z, goal.w, goal.d, goal.door));
            }
            foreach (var s in steps) s();
        }

        /// Salonun duvarı bölününce ya da birleşince parçaların sırası değişir: her parça altındaki eski rengi alır.
        public static void KeepPaint(LayoutData l, Action change)
        {
            var old = new List<(int wall, float a, float b, int color)>();
            foreach (var s in Decor.Walls(l))
                if (s.room == "" && l.paints.Find(p => p.room == "" && p.wall == s.wall && p.i == s.i) is { } p) old.Add((s.wall, s.u - s.width / 2, s.u + s.width / 2, p.color));
            change();
            if (old.Count == 0) return;
            l.paints.RemoveAll(p => p.room == "");
            foreach (var s in Decor.Walls(l))
            {
                if (s.room != "") continue;
                int k = old.FindIndex(o => o.wall == s.wall && s.u >= o.a - Tiny && s.u <= o.b + Tiny);
                if (k >= 0) l.paints.Add(new WallPaint { wall = s.wall, i = s.i, color = old[k].color });
            }
        }

        // ---------- yer değiştirme ----------
        /// Sıralamada yanındaki oda; kahvehane yerinden oynamaz. Yoksa null.
        static RoomZone Partner(LayoutData l, RoomZone z, int side)
        {
            var all = RoomOrder.Sorted(l);
            int i = all.IndexOf(z), j = i + side;
            if (i < 0 || side == 0 || j < 0 || j >= all.Count) return null;
            return HallPlan.HasShop(z) || HallPlan.HasShop(all[j]) ? null : all[j];
        }

        /// İki oda kenarlarını değişirse nerede dururlar? why "": komşusu yok.
        public static List<RoomZone> Trade(LayoutData l, string room, int side, out string why)
        {
            why = "";
            if (l.rooms.Find(z => z.room == room) is not { } a || Partner(l, a, side) is not { } b) return null;
            var (hall, _) = Without(l, new List<RoomZone> { a, b });
            var doors = new HallPlan.DoorSearch(hall);
            var goals = new List<RoomZone>();
            foreach (var (z, edge) in new[] { (a, b.edge), (b, a.edge) })
            {
                why = RoomOrder.NoSpace;
                RoomZone goal = null;
                foreach (float left in Lefts(l, edge, HallPlan.WidthOf(z)))
                {
                    var p = Moved(l, z, edge, left);
                    if (Hangs(hall, p, edge).Count > 0) { why = Hung; continue; }
                    if (!doors.Free(p.door, edge)) { why = RoomOrder.NoDoor; continue; }
                    goal = HallPlan.Turned(p, edge);
                    break;
                }
                if (goal == null) return null;
                goals.Add(goal);
            }
            why = null;
            return goals;
        }

        /// Oda, kapısı kendi içinde aynı yerde kalarak o kenarda; ön kenardaymış gibi.
        static RoomZone Moved(LayoutData l, RoomZone z, int edge, float left)
        {
            var was = HallPlan.Plain(z);
            var p = HallPlan.PlainAt(l, z.room, edge, left, was.w);
            if (edge != HallPlan.AtLeft) p.door = left + was.door - HallPlan.Of(was).xMin;
            p.level = z.level;
            return p;
        }

        /// Salonun, bu odalar ve içindekiler olmadan kopyası. Eşyaların asılları numarasından bulunur.
        static (LayoutData hall, HashSet<int> inside) Without(LayoutData l, List<RoomZone> gone)
        {
            var copy = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(l));
            var inside = Contents(l, gone);
            copy.items.RemoveAll(d => inside.Contains(d.id));
            copy.rooms.RemoveAll(z => gone.Exists(g => g.room == z.room));
            return (copy, inside);
        }

        static HashSet<int> Contents(LayoutData l, List<RoomZone> gone)
        {
            var inside = new HashSet<int>();
            foreach (var d in l.items)
            {
                if (Catalog.Get(d.type) is not { } def) continue;
                foreach (var z in gone)
                    if (def.wall ? d.host < 0 && HallPlan.Runs(l, -d.host - 1).Exists(r => r.room == z.room && d.u >= r.a && d.u <= r.b) : HallPlan.Of(z).Contains(new Vector2(d.x, d.z))) inside.Add(d.id);
            }
            return inside;
        }

        // ---------- eski kayıt ----------
        /// Odaları ön kenarda yan yana duran eski 1. mekânı yeni plana geçirir. Odanın içi olduğu gibi taşınır;
        /// yeni kapının önünde ya da açılan duvarda kalan eşya kutuya girer. Dönen: kutuya girenlerin sayısı; taşınacak oda yoksa null.
        public static int? Settle(LayoutData l)
        {
            if (l == null || !HallPlan.Spread(l)) return null;
            int boxed = 0;
            foreach (var z in l.rooms)
                foreach (var p in l.paints)
                {
                    // ara duvarlar artık odanın kendi dış duvarıdır (Decor.Walls)
                    if (p.room != z.room) continue;
                    if (p.wall == 11) (p.wall, p.i) = (1, Mathf.RoundToInt(z.d / 2) - 1 - p.i);
                    else if (p.wall == 13) p.wall = 3;
                }
            var old = l.rooms.FindAll(z => z.edge == HallPlan.AtFront);
            if (old.Count == 0) return null;
            var shop = old.Find(HallPlan.HasShop);
            var contents = shop == null ? null : Contents(l, new List<RoomZone> { shop });
            l.paints.RemoveAll(p => p.room == "" && p.wall == 2); // odalar varken çizilmeyen ön duvar yeniden görünür
            KeepPaint(l, () =>
            {
                var (hall, _) = Without(l, old);
                var goals = new List<RoomZone>();
                foreach (var z in old)
                {
                    var goal = Place(hall, z, out var gone);
                    if (goal == null) continue; // üç odadan fazlası satılmaz, buraya düşülmez
                    goals.Add(goal);
                    hall.rooms.Add(goal);
                    foreach (var d in gone)
                    {
                        boxed++;
                        hall.items.RemoveAll(i => i.id == d.id);
                        if (l.items.Find(i => i.id == d.id) is not { } real) continue;
                        l.items.Remove(real);
                        l.box.Add(real);
                    }
                }
                Carry(l, goals);
                if (shop?.edge == HallPlan.AtLeft) boxed += FitShop(l, shop, contents);
            });
            return boxed;
        }

        // Eski kahvehane daha derindi. Önce taşınan yeri, sonra iki yanı dene.
        static int FitShop(LayoutData l, RoomZone shop, HashSet<int> contents)
        {
            var area = HallPlan.Of(shop);
            var plain = HallPlan.Plain(shop);
            var grid = Decor.Grid(HallPlan.Of(plain));
            var counter = HallPlan.Out(shop.edge, RoomFixtures.TeaCounter(plain));
            var fixedPart = Obb.Of(counter.center, 0, Vector2.zero, counter.size);
            var way = HallPlan.Way(l, shop);
            var used = new List<Obb>();
            var hung = new List<ItemData>();
            int before = l.box.Count;
            l.paints.RemoveAll(p => p.room == shop.room);
            l.tiles.RemoveAll(t => t.room == shop.room && (t.x >= grid.x || t.z >= grid.y));

            bool PlaceFloor(ItemData d)
            {
                var foot = PlacedItem.FootprintOf(d, Catalog.Build(d));
                var e = foot.Extents;
                var offset = foot.c - new Vector2(d.x, d.z);
                bool Try(Vector2 c)
                {
                    if (c.x - e.x < area.xMin - Tiny || c.x + e.x > area.xMax + Tiny ||
                        c.y - e.y < area.yMin - Tiny || c.y + e.y > area.yMax + Tiny) return false;
                    foot.c = c;
                    if (foot.Overlaps(way, .02f) || foot.Overlaps(fixedPart, .02f) || used.Exists(o => o.Overlaps(foot, .06f))) return false;
                    (d.x, d.z) = (c.x - offset.x, c.y - offset.y);
                    used.Add(foot);
                    return true;
                }
                if (Try(foot.c)) return true;
                for (float y = area.yMin + e.y; y <= area.yMax - e.y + Tiny; y += Step / 2)
                    for (float x = area.xMin + e.x; x <= area.xMax - e.x + Tiny; x += Step / 2)
                        if (Try(new Vector2(x, y))) return true;
                return false;
            }
            bool Hang(ItemData d, int wall)
            {
                var half = World.WallHalf(d);
                foreach (var run in HallPlan.Runs(l, wall))
                {
                    if (run.room != shop.room) continue;
                    for (float u = run.a + half.x; u <= run.b - half.x + Tiny; u += Step / 2)
                    {
                        if (hung.Exists(i => i.host == -wall - 1 && Mathf.Abs(i.u - u) < World.WallHalf(i).x + half.x - .02f &&
                            Mathf.Abs(i.h - d.h) < World.WallHalf(i).y + half.y - .02f)) continue;
                        (d.host, d.u) = (-wall - 1, u);
                        hung.Add(d);
                        return true;
                    }
                }
                return false;
            }
            foreach (var d in l.items.FindAll(i => contents.Contains(i.id)))
            {
                if (Catalog.Get(d.type).wall)
                {
                    if (Hang(d, -d.host - 1) || Hang(d, 0) || Hang(d, 2) || Hang(d, 3)) continue;
                }
                else
                {
                    if (PlaceFloor(d)) continue;
                    float old = d.rot;
                    d.rot = Mathf.Repeat(old + 90, 360);
                    if (PlaceFloor(d)) continue;
                    d.rot = old;
                }
                l.items.Remove(d);
                l.box.Add(d);
                foreach (var child in l.items.FindAll(i => i.host == d.id && Catalog.Get(i.type) is { wall: true }))
                {
                    l.items.Remove(child);
                    l.box.Add(child);
                }
            }
            return l.box.Count - before;
        }

        /// Eski oda için en az eşyanın kalktığı yer ve kalkacaklar.
        static RoomZone Place(LayoutData hall, RoomZone z, out List<ItemData> gone)
        {
            gone = new List<ItemData>();
            var tries = new List<(RoomZone goal, List<ItemData> gone, int cost)>();
            foreach (int edge in Order(z.room))
            {
                if (Taken(hall, edge)) continue;
                foreach (float left in Lefts(hall, edge, HallPlan.WidthOf(z)))
                {
                    var p = Moved(hall, z, edge, left);
                    var goal = HallPlan.Turned(p, edge);
                    var way = HallPlan.Way(hall, goal);
                    var off = Hangs(hall, p, edge);
                    foreach (var d in hall.items)
                        if (Catalog.Get(d.type) is { wall: false, flat: false } && PlacedItem.FootprintOf(d, Catalog.Build(d)).Overlaps(way, .02f)) off.Add(d);
                    foreach (var d in hall.items) if (d.host > 0 && !off.Contains(d) && off.Exists(o => o.id == d.host) && Catalog.Get(d.type) is { wall: true }) off.Add(d);
                    int cost = 0;
                    foreach (var d in off) cost += Trophies.Is(d.type) ? 100 : HouseEdge.Of(d.type) != null ? 10 : 1;
                    tries.Add((goal, off, cost));
                }
            }
            if (tries.Count == 0) return null;
            var sorted = new List<int>();
            for (int i = 0; i < tries.Count; i++) sorted.Add(i);
            sorted.Sort((a, b) => tries[a].cost != tries[b].cost ? tries[a].cost.CompareTo(tries[b].cost) : a.CompareTo(b));
            for (int n = 0; n < sorted.Count; n++)
            {
                var t = tries[sorted[n]];
                // kapıya girişten yürünmeli; kalkacaklar kalkmış sayılır
                var after = JsonUtility.FromJson<LayoutData>(JsonUtility.ToJson(hall));
                after.items.RemoveAll(d => t.gone.Exists(g => g.id == d.id));
                if (!new HallPlan.DoorSearch(after).Free(HallPlan.Plain(t.goal).door, t.goal.edge)) continue;
                gone = t.gone;
                return t.goal;
            }
            gone = tries[sorted[0]].gone;
            return tries[sorted[0]].goal;
        }
    }

    public partial class Rooms
    {
        static bool Spread => Hall != null && HallPlan.Spread(Hall);
        static float LotWidth(RoomKind kind, float width) => width > 0 ? width : Array.Find(Lots, l => l.room == kind).width;

        /// Eski kayıt yeni plana geçince sabah söylenen cümle; söylenecek bir şey yoksa null.
        public string MovedNote { get; private set; }
        public override void Loaded()
        {
            MovedNote = null;
            if (RoomEdges.Settle(Hall) is not { } boxed) return;
            MovedNote = "Your rooms now sit on different sides of the hall" + (boxed == 0 ? "." : boxed == 1 ? ", and 1 thing that did not fit is in the box." : $", and {boxed} things that did not fit are in the box.");
        }
    }
}
