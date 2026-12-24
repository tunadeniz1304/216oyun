using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Boyanabilen bir duvar parçası. wall: 0-3 dış duvar (World.WallFrame), 10 ve sonrası odanın alçak iç duvarı.
    public struct WallSpot
    {
        public string room; public int wall, i;
        /// Parçanın ortası, zeminde; -z'si odaya bakar. u: dış duvarda parçanın duvar eksenindeki yeri.
        public Vector3 at; public Quaternion rot; public float u, width, height;
        public bool Inner => wall >= 10;
    }

    /// Salonun ve odaların kare kare zemini, parça parça duvar rengi (#430): bölme, fiyat, değiştirme ve çizim.
    /// Değişmemiş yer kayıtta durmaz: salonda room.floor ve room.wall, odada RoomDef görünür.
    public static class Decor
    {
        public const int WallPrice = 10;
        /// Kare başına dolar, Mats.FloorNames sırası.
        static readonly int[] FloorPrices = { 8, 8, 8, 8, 8, 15, 10, 5, 12, 15, 10, 12 };
        public static int FloorPrice(int floor) => FloorPrices[floor];
        const float Piece = 2, Tile = 1.5f, Tiny = .01f;

        // ---------- yerler ----------
        /// Salon ("") ve satın alınmış odalar.
        public static IEnumerable<(string room, Rect area)> Areas(LayoutData l)
        {
            yield return ("", HallPlan.Hall(l));
            foreach (var z in l.rooms) yield return (z.room, HallPlan.Of(z));
        }
        public static string Name(string room) => room == "" ? "Main hall" : Enum.TryParse<RoomKind>(room, out var k) ? Rooms.Def(k).name : room;
        /// Alan kaç kareye bölünür? Kare yaklaşık 1 metredir, kenarda yarım kalmaz.
        public static Vector2Int Grid(Rect area) => new(Mathf.Max(1, Mathf.RoundToInt(area.width)), Mathf.Max(1, Mathf.RoundToInt(area.height)));
        public static Rect Cell(Rect area, int x, int z)
        {
            var n = Grid(area); float w = area.width / n.x, d = area.height / n.y;
            return new Rect(area.xMin + x * w, area.yMin + z * d, w, d);
        }
        /// p hangi karede? Alanların dışındaysa null.
        public static (string room, Vector2Int cell)? CellAt(LayoutData l, Vector2 p)
        {
            foreach (var (room, a) in Areas(l))
            {
                if (!a.Contains(p)) continue;
                var n = Grid(a);
                return (room, new Vector2Int(Mathf.Min(n.x - 1, (int)((p.x - a.xMin) / a.width * n.x)), Mathf.Min(n.y - 1, (int)((p.y - a.yMin) / a.height * n.y))));
            }
            return null;
        }

        static RoomDef Def(LayoutData l, string room) => l.rooms.Find(z => z.room == room) is { } z ? RoomFixtures.Dressed(RoomDefs.Of(z), l.room.look) : null;
        public static int FloorAt(LayoutData l, string room, int x, int z) => l.tiles.Find(t => t.room == room && t.x == x && t.z == z)?.floor ?? (room == "" ? l.room.floor : Def(l, room)?.floor ?? 4);
        public static Pal WallAt(LayoutData l, WallSpot s) => l.paints.Find(p => p.room == s.room && p.wall == s.wall && p.i == s.i) is { } p ? Palette.RoomWalls[p.color] : s.room == "" ? Palette.RoomWalls[l.room.wall] : Def(l, s.room)?.paint ?? Pal.WallCream;

        /// Dış duvarın boyası görünüyor mu? Boya tadilatından önce duvar çıplak sıvadır; yalnız arka odanın alt yarısı boyalıdır.
        public static bool PaintShows(LayoutData l) => Has(l, RenovationKind.Paint) || LowerHalf(l);
        static bool LowerHalf(LayoutData l) => l.room.look == 1 && !Has(l, RenovationKind.Paint) && !Has(l, RenovationKind.Walls);
        static bool Has(LayoutData l, RenovationKind k) => l.works.Contains(k.ToString());

        /// Boyanabilen bütün duvar parçaları.
        public static List<WallSpot> Walls(LayoutData l)
        {
            var list = new List<WallSpot>();
            var h = HallPlan.Hall(l);
            float w = h.width / 2, d = h.height / 2, g = World.DoorWidth / 2, low = HallPlan.All(l).yMin;

            void Outer(string room, int wall, params (float a, float b)[] runs)
            {
                var rot = Quaternion.Euler(0, wall * 90, 0);
                var pos = wall switch { 0 => new Vector3(0, 0, d), 1 => new Vector3(w, 0, 0), 2 => new Vector3(0, 0, low), _ => new Vector3(-w, 0, 0) };
                int i = 0;
                foreach (var (a, b) in runs) Cut(a, b, (u, width) => list.Add(new WallSpot { room = room, wall = wall, i = i++, u = u, width = width, rot = rot, at = pos + rot * new Vector3(u, 0, 0), height = World.WallH }));
            }
            void Inner(string room, int wall, float yaw, float at, params (float a, float b)[] runs)
            {
                int i = 0;
                foreach (var (a, b) in runs) Cut(a, b, (c, width) => list.Add(new WallSpot { room = room, wall = wall, i = i++, width = width, rot = Quaternion.Euler(0, yaw, 0), at = wall == 10 ? new Vector3(c, 0, at) : new Vector3(at, 0, c), height = RoomView.LowH }));
            }

            Outer("", 0, (-w, w));
            Outer("", 1, (-d, d));
            if (l.rooms.Count == 0) Outer("", 2, (-w, w));
            Outer("", 3, (-d, -g), (g, d));
            foreach (var z in l.rooms)
            {
                var r = HallPlan.Of(z);
                float half = HallPlan.Doorway / 2, shop = HallPlan.Shop / 2;
                Outer(z.room, 2, (-r.xMax, -r.xMin));
                if (r.xMax > h.xMax - Tiny) Outer(z.room, 1, (-r.yMax, -r.yMin)); else Inner(z.room, 11, 90, r.xMax, (r.yMin, r.yMax));
                if (r.xMin > h.xMin + Tiny) Inner(z.room, 13, 270, r.xMin, (r.yMin, r.yMax));
                else if (HallPlan.HasShop(z)) Outer(z.room, 3, (r.yMin, z.z - shop), (z.z + shop, r.yMax));
                else Outer(z.room, 3, (r.yMin, r.yMax));
                Inner(z.room, 10, 0, r.yMax, (r.xMin, z.door - half), (z.door + half, r.xMax));
            }
            return list;
        }
        static void Cut(float a, float b, Action<float, float> piece)
        {
            if (b - a < .1f) return;
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / Piece));
            for (int i = 0; i < n; i++) piece(a + (i + .5f) * (b - a) / n, (b - a) / n);
        }

        // ---------- değiştirme ----------
        /// Kareleri değiştirir ve bedelini döner; zaten öyle olan kare bedavadır. apply false: yalnız hesaplar.
        public static (int cost, int count) SetFloor(LayoutData l, string room, IEnumerable<Vector2Int> cells, int floor, bool apply)
        {
            int count = 0;
            foreach (var c in cells)
            {
                if (FloorAt(l, room, c.x, c.y) == floor) continue;
                count++;
                if (!apply) continue;
                l.tiles.RemoveAll(t => t.room == room && t.x == c.x && t.z == c.y);
                l.tiles.Add(new FloorTile { room = room, x = c.x, z = c.y, floor = floor });
            }
            int cost = count * FloorPrice(floor);
            if (apply) l.decor += cost;
            return (cost, count);
        }
        public static (int cost, int count) SetWalls(LayoutData l, IEnumerable<WallSpot> spots, int color, bool apply)
        {
            int count = 0;
            foreach (var s in spots)
            {
                if (WallAt(l, s) == Palette.RoomWalls[color]) continue;
                count++;
                if (!apply) continue;
                l.paints.RemoveAll(p => p.room == s.room && p.wall == s.wall && p.i == s.i);
                l.paints.Add(new WallPaint { room = s.room, wall = s.wall, i = s.i, color = color });
            }
            int cost = count * WallPrice;
            if (apply) l.decor += cost;
            return (cost, count);
        }
        public static IEnumerable<Vector2Int> AllCells(Rect area)
        {
            var n = Grid(area);
            for (int z = 0; z < n.y; z++) for (int x = 0; x < n.x; x++) yield return new Vector2Int(x, z);
        }

        // ---------- çizim ----------
        /// RoomView neyi baştan çizeceğini bununla anlar.
        public static string Key(LayoutData l) => string.Join(",", l.tiles.Select(t => $"{t.room}{t.x}.{t.z}.{t.floor}")) + "/" + string.Join(",", l.paints.Select(p => $"{p.room}{p.wall}.{p.i}.{p.color}"));

        /// Alanın zemini tek ağda: her zemin türü bir alt ağ. top: odanın kapı eşiğiyle uzayan arka kenarı. Karesi değişmemiş alanda false, eski düz zemin çizilir.
        public static bool Floor(Transform root, LayoutData l, string room, Rect area, float top)
        {
            if (!l.tiles.Exists(t => t.room == room)) return false;
            var n = Grid(area);
            int plain = FloorAt(l, room, -1, -1);
            var kinds = new int[n.x, n.y];
            foreach (var c in AllCells(area)) kinds[c.x, c.y] = plain;
            foreach (var t in l.tiles) if (t.room == room && t.x < n.x && t.z < n.y) kinds[t.x, t.z] = t.floor;

            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new SortedDictionary<int, List<int>>();
            foreach (var c in AllCells(area))
            {
                var r = Cell(area, c.x, c.y);
                if (c.y == n.y - 1) r.yMax = top;
                int o = v.Count, kind = kinds[c.x, c.y];
                foreach (var p in new[] { new Vector2(r.xMin, r.yMin), new(r.xMin, r.yMax), new(r.xMax, r.yMax), new(r.xMax, r.yMin) }) { v.Add(new Vector3(p.x, 0, p.y)); uv.Add((p - area.min) / Tile); }
                if (!tris.TryGetValue(kind, out var list)) tris[kind] = list = new List<int>();
                list.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            var m = new Mesh { name = "Tiles", subMeshCount = tris.Count };
            m.SetVertices(v); m.SetUVs(0, uv);
            m.SetNormals(Enumerable.Repeat(Vector3.up, v.Count).ToList());
            m.SetTangents(Enumerable.Repeat(new Vector4(1, 0, 0, 1), v.Count).ToList());
            int sub = 0;
            foreach (var list in tris.Values) m.SetTriangles(list, sub++);
            m.RecalculateBounds();
            var g = new GameObject("Tiles");
            g.transform.SetParent(root, false);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterials = tris.Keys.Select(Mats.Floor).ToArray();
            return true;
        }

        /// Dış duvarın boyanmış parçaları: duvarın boyalı yüzünün hemen önünde ince birer levha, süslemenin arkasında kalır.
        public static void Outer(MeshKit k, LayoutData l, int wall, bool high)
        {
            if (l.paints.Count == 0 || !PaintShows(l) || !high && l.room.look != 1) return;
            bool lower = LowerHalf(l), old = l.room.look == 1;
            float y0 = !high ? .02f : lower ? .12f : old ? 1.14f : .84f, y1 = !high ? RoomView.LowH - .03f : lower ? 1.1f : World.WallH - .02f, front = high && lower ? -.0128f : -.0058f;
            foreach (var s in Walls(l))
                if (s.wall == wall && l.paints.Exists(p => p.room == s.room && p.wall == wall && p.i == s.i))
                    k.Box(new Vector3(s.u, (y0 + y1) / 2, front + .004f), new Vector3(s.width, y1 - y0, .008f), WallAt(l, s), .0005f);
        }

        /// Odaların alçak iç duvarındaki boyanmış parçalar.
        public static void Inner(MeshKit k, LayoutData l)
        {
            if (l.paints.Count == 0) return;
            foreach (var s in Walls(l))
            {
                if (!s.Inner || !l.paints.Exists(p => p.room == s.room && p.wall == s.wall && p.i == s.i)) continue;
                k.Push(s.at, s.rot);
                k.Box(new Vector3(0, s.height / 2 - .02f, -.002f), new Vector3(s.width, s.height - .05f, .012f), WallAt(l, s), .0005f);
                k.Pop();
            }
        }
    }
}
