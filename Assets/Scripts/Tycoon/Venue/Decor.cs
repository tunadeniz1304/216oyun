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
        /// Dış duvarda parçanın baktığı yön (World.WallFrame) ve salonun duvarından uzaklığı. 1. mekânda oda döner, wall odanın kendi duvarı olarak kalır (#986).
        public int side; public float off;
        public bool Inner => wall >= 10;
    }

    /// Bir zemin ya da duvar boyasının mekâna kattığı değerler. litter: çöp olayının sıklığına çarpanın eksiği.
    public readonly struct SurfaceEffect
    {
        public readonly float appeal, comfort, privacy, litter;
        public SurfaceEffect(float appeal = 0, float comfort = 0, float privacy = 0, float litter = 0)
            => (this.appeal, this.comfort, this.privacy, this.litter) = (appeal, comfort, privacy, litter);
    }

    /// Salonun ve odaların kare kare zemini, parça parça duvar rengi (#430): bölme, fiyat, değiştirme ve çizim.
    /// Değişmemiş yer kayıtta durmaz: salonda room.floor ve room.wall, odada RoomDef görünür.
    public static class Decor
    {
        public const int WallPrice = 10;
        /// Kare başına dolar, Mats.FloorNames sırası. 1. mekânın taban fiyatları.
        static readonly int[] FloorPrices = { 8, 8, 8, 8, 8, 15, 10, 5, 12, 15, 10, 12, 18, 24, 24, 22, 20, 16, 18, 18, 20, 16 };
        public static int FloorPrice(int floor) => FloorPrices[floor];
        public static int CurrentTier => Game.I?.Venue?.tier ?? 1;
        public static int WallPriceAt(int tier) => Mathf.RoundToInt(WallPrice * VenueNumbers.DecorScaleOf(tier));
        public static int FloorPrice(int floor, int tier) => Mathf.RoundToInt(FloorPrices[Mathf.Clamp(floor, 0, FloorPrices.Length - 1)] * VenueNumbers.DecorScaleOf(tier));
        /// Çöp olayının sıklığı: yıkanabilir zemin bunu azaltır (#682).
        public static readonly Mod LitterTimes = new("Litter", 1);
        const float Piece = 2, Tiny = .01f;
        /// Zemin dokusunun bir tekrarı, metre.
        public const float Tile = 1.5f;

        /// İngilizce adlar, Mats.FloorNames sırası.
        static readonly string[] FloorNames = { "Plum carpet", "Red carpet", "Navy carpet", "Green carpet", "Parquet", "Marble", "Tiles", "Old planks", "Dance floor", "Black marble", "Dark parquet", "Casino carpet",
            "Swirl carpet", "Gold star carpet", "Blue star carpet", "Medallion carpet", "Cards carpet", "Octagon carpet", "Rings carpet", "Waves carpet", "Fans carpet", "Retro carpet" };
        /// Mats.FloorNames sırası: zemin türlerinin mekâna kattıkları.
        static readonly SurfaceEffect[] FloorEffects =
        {
            new(comfort: 2),
            new(comfort: 2),
            new(comfort: 2),
            new(comfort: 2),
            new(appeal: 1, comfort: 1),
            new(appeal: 3, comfort: 1, litter: -.15f),
            new(comfort: 1, litter: -.25f),
            new(),
            new(appeal: 2, comfort: 1),
            new(appeal: 3, comfort: 1, litter: -.15f),
            new(appeal: 2, comfort: 1),
            new(appeal: 2, comfort: 2),
            new(appeal: 3, comfort: 2),
            new(appeal: 4, comfort: 2),
            new(appeal: 4, comfort: 2),
            new(appeal: 4, comfort: 2),
            new(appeal: 3, comfort: 2),
            new(appeal: 3, comfort: 2),
            new(appeal: 3, comfort: 2),
            new(appeal: 3, comfort: 2),
            new(appeal: 3, comfort: 2),
            new(appeal: 3, comfort: 2),
        };
        /// İngilizce adlar, Palette.RoomWalls sırası.
        static readonly string[] WallNames = { "Crimson", "Navy", "Forest", "Plum", "Teal", "Blush", "Cream", "Charcoal", "Violet", "Midnight", "Magenta", "Velvet", "Ivory" };
        /// Palette.RoomWalls sırası: duvar boyalarının mekâna kattıkları.
        static readonly SurfaceEffect[] WallEffects =
        {
            new(appeal: 2),
            new(privacy: 2),
            new(comfort: 1, privacy: 1),
            new(appeal: 1, privacy: 1),
            new(comfort: 2),
            new(comfort: 2),
            new(appeal: 1, comfort: 1),
            new(privacy: 2),
            new(appeal: 2),
            new(privacy: 2),
            new(appeal: 2),
            new(appeal: 2, comfort: 1),
            new(appeal: 2, comfort: 1),
        };

        /// Puan mekânla büyür (#740): bedel 4 ve 8 katına çıkarken sabit kalıyordu. Temizlik kolaylığı bir oran, o büyümez.
        static SurfaceEffect Scaled(SurfaceEffect e, int tier)
        {
            int k = VenueNumbers.RenovationPoints(1, tier);
            return new(e.appeal * k, e.comfort * k, e.privacy * k, e.litter);
        }
        public static SurfaceEffect FloorEffect(int floor) => Scaled(FloorEffects[Mathf.Clamp(floor, 0, FloorEffects.Length - 1)], CurrentTier);
        public static SurfaceEffect WallEffect(int color) => Scaled(WallEffects[Mathf.Clamp(color, 0, WallEffects.Length - 1)], CurrentTier);
        public static string WallName(int color) => WallNames[Mathf.Clamp(color, 0, WallNames.Length - 1)];
        public static string FloorName(int floor) => FloorNames[Mathf.Clamp(floor, 0, FloorNames.Length - 1)];
        static string Num(float v) => v.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        static string EffectText(SurfaceEffect e, bool floor)
        {
            var parts = new List<string>();
            if (e.appeal != 0) parts.Add("Appeal +" + Num(e.appeal));
            if (e.comfort != 0) parts.Add("Comfort +" + Num(e.comfort));
            if (e.privacy != 0) parts.Add("Privacy +" + Num(e.privacy));
            string text = string.Join(", ", parts);
            if (floor && e.litter < 0)
            {
                if (text.Length == 0) text = "Easy clean";
                else if (text.Length + 12 <= 24) text += ", Easy clean";
            }
            return text.Length == 0 ? "No bonus" : text;
        }
        public static string FloorEffectText(int floor) => EffectText(FloorEffect(floor), true);
        public static string WallEffectText(int color) => EffectText(WallEffect(color), false);
        public static string FloorDetail(int floor)
        {
            var e = FloorEffect(floor);
            var parts = new List<string>();
            if (e.appeal != 0) parts.Add("Appeal +" + Num(e.appeal));
            if (e.comfort != 0) parts.Add("Comfort +" + Num(e.comfort));
            if (e.privacy != 0) parts.Add("Privacy +" + Num(e.privacy));
            if (e.litter < 0) parts.Add($"-{Mathf.RoundToInt(-e.litter * 100)}% litter");
            return parts.Count == 0 ? "No stat bonus. Basic worn boards." : $"Full floor coverage: {string.Join(", ", parts)}. Scales with covered tiles.";
        }
        public static string WallDetail(int color)
        {
            var e = WallEffect(color);
            var parts = new List<string>();
            if (e.appeal != 0) parts.Add("Appeal +" + Num(e.appeal));
            if (e.comfort != 0) parts.Add("Comfort +" + Num(e.comfort));
            if (e.privacy != 0) parts.Add("Privacy +" + Num(e.privacy));
            return parts.Count == 0 ? "No stat bonus." : $"Full wall coverage: {string.Join(", ", parts)}. Scales with painted walls.";
        }

        // ---------- yerler ----------
        /// Salon ("") ve satın alınmış odalar. Oda ön kenardaymış gibi ölçülür: kareleri odayla birlikte döner (HallPlan.Out, EdgeOf).
        public static IEnumerable<(string room, Rect area)> Areas(LayoutData l)
        {
            yield return ("", HallPlan.Hall(l));
            foreach (var z in l.rooms) yield return (z.room, HallPlan.Of(HallPlan.Plain(z)));
        }
        public static int EdgeOf(LayoutData l, string room) => l.rooms.Find(z => z.room == room)?.edge ?? HallPlan.AtFront;
        public static string Name(string room) => room == "" ? "Main hall" : Enum.TryParse<RoomKind>(room, out var k) ? Rooms.Def(k).name : room;
        /// Alan kaç kareye bölünür? Kare yaklaşık 1 metredir, kenarda yarım kalmaz.
        public static Vector2Int Grid(Rect area) => new(Mathf.Max(1, Mathf.RoundToInt(area.width)), Mathf.Max(1, Mathf.RoundToInt(area.height)));
        public static Rect Cell(Rect area, int x, int z)
        {
            var n = Grid(area); float w = area.width / n.x, d = area.height / n.y;
            return new Rect(area.xMin + x * w, area.yMin + z * d, w, d);
        }
        /// p hangi karede? Alanların dışındaysa null.
        public static (string room, Vector2Int cell)? CellAt(LayoutData l, Vector2 at)
        {
            foreach (var (room, a) in Areas(l))
            {
                var p = HallPlan.In(EdgeOf(l, room), at);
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
                foreach (var (a, b) in runs) Cut(a, b, (u, width) => list.Add(new WallSpot { room = room, wall = wall, side = wall, i = i++, u = u, width = width, rot = rot, at = pos + rot * new Vector3(u, 0, 0), height = World.WallH }));
            }
            void Inner(string room, int wall, float yaw, float at, params (float a, float b)[] runs)
            {
                int i = 0;
                foreach (var (a, b) in runs) Cut(a, b, (c, width) => list.Add(new WallSpot { room = room, wall = wall, i = i++, width = width, rot = Quaternion.Euler(0, yaw, 0), at = wall == 10 ? new Vector3(c, 0, at) : new Vector3(at, 0, c), height = RoomView.LowH }));
            }

            if (HallPlan.Spread(l) && l.rooms.Count > 0) { SpreadWalls(l, list); return list; }
            Outer("", 0, (-w, w));
            Outer("", 1, (-d, d));
            if (l.rooms.Count == 0) Outer("", 2, (-w, w));
            Outer("", 3, (-d, -g), (g, d));
            foreach (var z in l.rooms)
            {
                var r = HallPlan.Of(z);
                float half = HallPlan.Doorway / 2, shop = HallPlan.Shop / 2;
                bool rail = z.Is(RoomKind.Terrace); // terasın dışı korkuluktur, boyanmaz (#1006)
                if (!rail) Outer(z.room, 2, (-r.xMax, -r.xMin));
                if (r.xMax > h.xMax - Tiny) { if (!rail) Outer(z.room, 1, (-r.yMax, -r.yMin)); } else Inner(z.room, 11, 90, r.xMax, (r.yMin, r.yMax));
                if (r.xMin > h.xMin + Tiny) Inner(z.room, 13, 270, r.xMin, (r.yMin, r.yMax));
                else if (rail) { }
                else if (HallPlan.HasShop(z)) Outer(z.room, 3, (r.yMin, z.z - shop), (z.z + shop, r.yMax));
                else Outer(z.room, 3, (r.yMin, r.yMax));
                Inner(z.room, 10, 0, r.yMax, (r.xMin, z.door - half), (z.door + half, r.xMax));
            }
            return list;
        }
        /// 1. mekânın üç kenara dağılan odalarıyla boyanabilen parçalar (#986). Odanınkilerin adresi ön kenardakiyle aynıdır, oda dönünce boyası da döner.
        static void SpreadWalls(LayoutData l, List<WallSpot> list)
        {
            const float door = World.DoorWidth / 2;
            for (int side = 0; side < 4; side++)
            {
                var rot = Quaternion.Euler(0, side * 90, 0);
                float plane = HallPlan.Far(l, side);
                var count = new Dictionary<(string, int), int>();
                void Add(HallPlan.Run r, float a, float b) => Cut(a, b, (u, width) =>
                {
                    count.TryGetValue((r.room, r.wall), out int i);
                    count[(r.room, r.wall)] = i + 1;
                    list.Add(new WallSpot { room = r.room, wall = r.wall, side = side, off = r.off, i = i, u = u, width = width, rot = rot, at = rot * new Vector3(u, 0, plane + r.off), height = r.room == nameof(RoomKind.Front) ? RoomView.LowH : World.WallH });
                });
                foreach (var r in HallPlan.Runs(l, side))
                    if (side == World.DoorWall && r.a < 0 && r.b > 0) { Add(r, r.a, -door); Add(r, door, r.b); }
                    else Add(r, r.a, r.b);
            }
            foreach (var z in l.rooms)
            {
                var (p, turn) = (HallPlan.Plain(z), Quaternion.Euler(0, HallPlan.Yaw(z.edge), 0));
                var r = HallPlan.Of(p);
                int i = 0;
                foreach (var (a, b) in new[] { (r.xMin, p.door - HallPlan.Doorway / 2), (p.door + HallPlan.Doorway / 2, r.xMax) })
                    Cut(a, b, (c, width) => list.Add(new WallSpot { room = z.room, wall = 10, i = i++, width = width, rot = turn, at = turn * new Vector3(c, 0, r.yMax), height = RoomView.LowH }));
            }
        }
        static void Cut(float a, float b, Action<float, float> piece)
        {
            if (b - a < .1f) return;
            int n = Mathf.Max(1, Mathf.RoundToInt((b - a) / Piece));
            for (int i = 0; i < n; i++) piece(a + (i + .5f) * (b - a) / n, (b - a) / n);
        }

        // ---------- değiştirme ----------
        /// Kareleri değiştirir ve bedelini döner; zaten öyle olan kare bedavadır. apply false: yalnız hesaplar.
        public static (int cost, int count) SetFloor(LayoutData l, string room, IEnumerable<Vector2Int> cells, int floor, bool apply, int tier = 0)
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
            int t = tier > 0 ? tier : CurrentTier;
            int cost = count * FloorPrice(floor, t);
            if (apply) l.decor += cost;
            return (cost, count);
        }
        public static (int cost, int count) SetWalls(LayoutData l, IEnumerable<WallSpot> spots, int color, bool apply, int tier = 0)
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
            int t = tier > 0 ? tier : CurrentTier;
            int cost = count * WallPriceAt(t);
            if (apply) l.decor += cost;
            return (cost, count);
        }
        /// Bütün mekânların zeminini tek renk yapar (#682).
        public static (int cost, int count) SetAllFloors(LayoutData l, int floor, bool apply, int tier = 0)
        {
            int cost = 0, count = 0;
            foreach (var (room, area) in Areas(l))
            {
                var (c, n) = SetFloor(l, room, AllCells(area), floor, apply, tier);
                cost += c; count += n;
            }
            return (cost, count);
        }
        /// Kaplama oranına göre zemin ve duvar puanları: tam kaplama tam etki, eksik kaplama orantılı (#682).
        public static void ApplyMods(LayoutData l, ModSheet m)
        {
            if (l == null) return;

            if (l.tiles != null && l.tiles.Count > 0)
            {
                var grids = new Dictionary<string, Vector2Int>();
                int totalCells = 0;
                foreach (var (room, area) in Areas(l))
                {
                    var g = Grid(area);
                    grids[room] = g;
                    totalCells += g.x * g.y;
                }
                if (totalCells > 0)
                {
                    float appeal = 0, comfort = 0, privacy = 0, litter = 0;
                    foreach (var t in l.tiles)
                    {
                        if (t == null || t.room == null || !grids.TryGetValue(t.room, out var g)) continue;
                        if (t.x < 0 || t.x >= g.x || t.z < 0 || t.z >= g.y) continue;
                        var e = FloorEffect(t.floor);
                        appeal += e.appeal; comfort += e.comfort; privacy += e.privacy; litter += e.litter;
                    }
                    appeal /= totalCells; comfort /= totalCells; privacy /= totalCells; litter /= totalCells;
                    float a = Mathf.Round(appeal * 10) / 10, c = Mathf.Round(comfort * 10) / 10, p = Mathf.Round(privacy * 10) / 10;
                    if (a != 0) m.Add(Mod.Appeal, a, "Flooring");
                    if (c != 0) m.Add(Mod.Comfort, c, "Flooring");
                    if (p != 0) m.Add(Mod.Privacy, p, "Flooring");
                    if (litter < 0) m.Times(LitterTimes, Mathf.Max(.5f, 1 + litter), "Washable floor");
                }
            }

            if (l.paints != null && l.paints.Count > 0)
            {
                var spots = Walls(l);
                if (spots.Count > 0)
                {
                    var keys = new HashSet<(string room, int wall, int i)>();
                    foreach (var s in spots) keys.Add((s.room, s.wall, s.i));
                    float appeal = 0, comfort = 0, privacy = 0;
                    foreach (var p in l.paints)
                    {
                        if (p == null || p.room == null || !keys.Contains((p.room, p.wall, p.i))) continue;
                        var e = WallEffect(p.color);
                        appeal += e.appeal; comfort += e.comfort; privacy += e.privacy;
                    }
                    appeal /= spots.Count; comfort /= spots.Count; privacy /= spots.Count;
                    float a = Mathf.Round(appeal * 10) / 10, c = Mathf.Round(comfort * 10) / 10, pr = Mathf.Round(privacy * 10) / 10;
                    if (a != 0) m.Add(Mod.Appeal, a, "Wall paint");
                    if (c != 0) m.Add(Mod.Comfort, c, "Wall paint");
                    if (pr != 0) m.Add(Mod.Privacy, pr, "Wall paint");
                }
            }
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
        /// rooms ve a..b yalnız 1. mekânda: odaların parçaları ayrı, salonunkiler a..b arasına kesilerek çizilir (RoomView.SpreadWall).
        public static void Outer(MeshKit k, LayoutData l, int wall, bool high, bool? rooms = null, float a = -999, float b = 999)
        {
            if (l.paints.Count == 0 || !PaintShows(l) || !high && l.room.look != 1) return;
            bool lower = LowerHalf(l), old = l.room.look == 1;
            float y0 = !high ? .02f : lower ? .12f : old ? 1.14f : .84f, y1 = !high ? RoomView.LowH - .03f : lower ? 1.1f : World.WallH - .02f, front = high && lower ? -.0128f : -.0058f;
            foreach (var s in Walls(l))
                if (!s.Inner && s.side == wall && (rooms == null || rooms == (s.room != "")) && l.paints.Exists(p => p.room == s.room && p.wall == s.wall && p.i == s.i))
                {
                    if (high && s.height == RoomView.LowH)
                    {
                        k.Box(new Vector3(s.u, RoomView.LowH / 2, s.off - .002f), new Vector3(s.width, RoomView.LowH - .06f, .008f), WallAt(l, s), .0005f);
                        continue;
                    }
                    float x0 = Mathf.Max(a, s.u - s.width / 2), x1 = Mathf.Min(b, s.u + s.width / 2);
                    if (x1 - x0 > .01f) k.Box(new Vector3((x0 + x1) / 2, (y0 + y1) / 2, s.off + front + .004f), new Vector3(x1 - x0, y1 - y0, .008f), WallAt(l, s), .0005f);
                }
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
