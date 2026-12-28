using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Casino.Tycoon
{
    /// Zemin ve duvar fırçası: Hall panelinden seçilen zemin ya da renk, salona tıklayarak ya da sürükleyerek konur. Tutar konmadan önce yazar.
    /// Harcanan para salonun kaydında durur (LayoutData.decor), kasayı Shop.Settle günceller: geri alınca para da geri gelir.
    public class Decorating : GameSystem
    {
        static int floor = -1, color = -1;
        public static bool On => floor >= 0 || color >= 0;
        public static int Floor => floor;
        public static int Color => color;
        /// Ekranın üstündeki ipucu: ne kadar tutacağı.
        public static string Text { get; private set; } = "";
        /// Bu salonun zeminine ve duvarına bugüne kadar verilen para. Geri alınca azalır.
        public static string Spent => $"Spent so far: {Lang.Money(W.data.decor)}";

        static World W => World.I;
        static string room; static int wall; static Vector2Int from, to; static bool pressed, aimed;
        static Vector2 rightAt; static GameObject mark, sample; static string shown;

        public static void PickFloor(int i) { Begin(); floor = i; }
        public static void PickColor(int i) { Begin(); color = i; if (W.WallsDown) W.ToggleWalls(); }
        static void Begin() { BuildController.I.Cancel(); BuildController.I.Select(null); Text = Idle; }
        const string Idle = "Click or drag to see the price";

        public static void Stop() { floor = color = -1; pressed = aimed = false; Text = ""; Hide(); }
        static void Hide() { shown = null; if (mark) mark.SetActive(false); if (sample) sample.SetActive(false); }

        // ---------- her kare ----------
        public static void Step(Mouse m, bool ui, Vector2 at, Ray ray)
        {
            if (!GameMode.Building || Game.I == null) { Stop(); return; }
            if (m.rightButton.wasPressedThisFrame) rightAt = at;
            if (m.rightButton.wasReleasedThisFrame && (at - rightAt).sqrMagnitude < 64) { Stop(); Hud.I.Relayout(); return; }
            Aim(ray, ui, m.leftButton.wasPressedThisFrame, m.leftButton.isPressed);
        }

        /// Farenin altındaki yer. down: şimdi basıldı, held: basılı.
        public static void Aim(Ray ray, bool ui, bool down, bool held)
        {
            var hit = ui && !pressed ? null : Under(ray);
            if (pressed && !held) { pressed = false; Buy(); }
            else if (pressed) { if (hit is { } h && h.room == room && h.wall == wall) to = h.cell; }
            else if (hit is { } h) { (room, wall, from, to) = (h.room, h.wall, h.cell, h.cell); aimed = true; pressed = down; }
            else aimed = false;
            Show();
        }

        /// Zemin fırçasında kare (wall -1), renk fırçasında duvar parçası.
        static (string room, int wall, Vector2Int cell)? Under(Ray ray)
        {
            if (floor >= 0)
            {
                if (ray.direction.y > -1e-4f) return null;
                var p = ray.origin - ray.direction * (ray.origin.y / ray.direction.y);
                return Decor.CellAt(W.data, new Vector2(p.x, p.z)) is { } c ? (c.room, -1, c.cell) : null;
            }
            (string, int, Vector2Int)? best = null; float near = float.MaxValue;
            foreach (var s in Paintable())
            {
                if (!s.Inner && !W.WallHigh(s.side, s.u)) continue;
                var n = s.rot * Vector3.back; float turn = Vector3.Dot(ray.direction, n);
                if (turn > -.05f) continue;
                float k = Vector3.Dot(s.at - ray.origin, n) / turn;
                if (k < 0 || k > near) continue;
                var q = Quaternion.Inverse(s.rot) * (ray.origin + ray.direction * k - s.at);
                if (Mathf.Abs(q.x) > s.width / 2 || q.y < 0 || q.y > s.height + (s.Inner ? .1f : 0)) continue;
                near = k; best = (s.room, s.wall, new Vector2Int(s.i, 0));
            }
            return best;
        }
        static IEnumerable<WallSpot> Paintable() { bool outer = Decor.PaintShows(W.data); return Decor.Walls(W.data).Where(s => s.Inner || outer); }

        static IEnumerable<Vector2Int> Cells() { for (int z = Mathf.Min(from.y, to.y); z <= Mathf.Max(from.y, to.y); z++) for (int x = Mathf.Min(from.x, to.x); x <= Mathf.Max(from.x, to.x); x++) yield return new Vector2Int(x, z); }
        static IEnumerable<WallSpot> Spots() => Paintable().Where(s => s.room == room && s.wall == wall && s.i >= Mathf.Min(from.x, to.x) && s.i <= Mathf.Max(from.x, to.x));

        // ---------- satın alma ----------
        public const string WholeVenue = "*";
        static (int cost, int count) Set(LayoutData l, string whole, bool apply)
        {
            if (whole == WholeVenue) return floor >= 0 ? Decor.SetAllFloors(l, floor, apply) : Decor.SetWalls(l, Paintable().ToList(), color, apply);
            if (whole == null) return floor >= 0 ? Decor.SetFloor(l, room, Cells().ToList(), floor, apply) : Decor.SetWalls(l, Spots().ToList(), color, apply);
            return floor >= 0 ? Decor.SetFloor(l, whole, Decor.AllCells(Decor.Areas(l).First(a => a.room == whole).area), floor, apply) : Decor.SetWalls(l, Paintable().Where(s => s.room == whole).ToList(), color, apply);
        }
        /// Seçili zemin ya da renk bütün odaya kaça gelir?
        public static int WholePrice(string whole) => On ? Set(W.data, whole, false).cost : 0;
        public static int WholeVenuePrice() => WholePrice(WholeVenue);
        public static bool BuyWholeVenue() => Buy(WholeVenue);

        /// whole null: gösterilen yer. Alınamadıysa hiçbir şey değişmez.
        public static bool Buy(string whole = null)
        {
            if (!On || !GameMode.Building || whole == null && !aimed) return false;
            var (cost, count) = Set(W.data, whole, false);
            string why = count == 0 ? "It already looks like that" : Game.I.Find<FirstNight>()?.Guiding == true ? FirstNight.Later : cost > Game.I.Cash ? $"{Lang.Money(cost - Game.I.Cash)} short" : null;
            if (why != null) { Sfx.Play("no"); Hud.I.Toast(why, count == 0); return false; }
            W.Decorate(l => Set(l, whole, true));
            Sfx.Play("place");
            return true;
        }

        // ---------- gösterge ----------
        static void Show()
        {
            if (!aimed || !On) { Text = On ? Idle : ""; Hide(); return; }
            var (cost, count) = Set(W.data, null, false);
            string what = floor >= 0 ? count == 1 ? "tile" : "tiles" : count == 1 ? "wall piece" : "wall pieces";
            Text = count == 0 ? "It already looks like that" : $"{Lang.Money(cost)} for {count} {what}";
            bool poor = cost > Game.I.Cash;
            string key = $"{floor}|{color}|{room}|{wall}|{from}|{to}|{poor}";
            if (key == shown && mark) return;
            shown = key;

            var v = new List<Vector3>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int o = v.Count; v.AddRange(new[] { a, b, c, d }); t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 }); }
            const float gap = .03f;
            if (floor >= 0)
            {
                var area = Decor.Areas(W.data).First(a => a.room == room).area;
                int edge = Decor.EdgeOf(W.data, room);
                var cells = Cells().Select(c => HallPlan.Out(edge, Decor.Cell(area, c.x, c.y))).ToList();
                Lay(area, edge, cells, poor);
                // karelerin içi seçilen zemini gösterir, sarı yalnız dış kenarındadır
                void Bar(float x0, float z0, float x1, float z1) => Quad(new(x0, .02f, z0), new(x0, .02f, z1), new(x1, .02f, z1), new(x1, .02f, z0));
                var (x0, x1, z0, z1) = (cells.Min(r => r.xMin), cells.Max(r => r.xMax), cells.Min(r => r.yMin), cells.Max(r => r.yMax));
                Bar(x0, z0, x1, z0 + Rim); Bar(x0, z1 - Rim, x1, z1); Bar(x0, z0 + Rim, x0 + Rim, z1 - Rim); Bar(x1 - Rim, z0 + Rim, x1, z1 - Rim);
            }
            else foreach (var s in Spots())
            {
                Vector3 P(float x, float y) => s.at + s.rot * new Vector3(x, y, -.1f);
                float e = s.width / 2 - gap; Quad(P(-e, gap), P(-e, s.height - gap), P(e, s.height - gap), P(e, gap));
            }
            if (!mark) { mark = new GameObject("DecorMark"); mark.AddComponent<MeshFilter>().sharedMesh = new Mesh(); var r = mark.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Overlay; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var m = mark.GetComponent<MeshFilter>().sharedMesh;
            m.Clear(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateBounds();
            var block = new MaterialPropertyBlock();
            float alpha = floor >= 0 ? .9f : .45f;
            block.SetColor("_BaseColor", poor ? new Color(.95f, .3f, .3f, alpha) : new Color(1, .84f, .42f, alpha));
            mark.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            mark.SetActive(true);
        }

        const float Rim = .06f;
        /// Fırçanın altındaki karelerde seçili zeminin kendisi, yarı saydam: almadan önce salonda nasıl duracağı görülür (#776).
        /// Dokusu Decor.Floor ile aynı yerden başlar, alınınca desen kaymaz. Para yetmiyorsa kızarır.
        static void Lay(Rect area, int edge, List<Rect> cells, bool poor)
        {
            if (!sample) { sample = new GameObject("FloorSample"); sample.AddComponent<MeshFilter>().sharedMesh = new Mesh(); var r = sample.AddComponent<MeshRenderer>(); r.sharedMaterial = Mats.Overlay; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (var r in cells)
            {
                int o = v.Count;
                foreach (var p in new[] { new Vector2(r.xMin, r.yMin), new(r.xMin, r.yMax), new(r.xMax, r.yMax), new(r.xMax, r.yMin) }) { v.Add(new Vector3(p.x, .015f, p.y)); uv.Add((HallPlan.In(edge, p) - area.min) / Decor.Tile); }
                t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            var m = sample.GetComponent<MeshFilter>().sharedMesh;
            m.Clear(); m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            var block = new MaterialPropertyBlock(); var mat = Mats.Floor(floor);
            if (mat.GetTexture("_BaseMap") is { } tex) block.SetTexture("_BaseMap", tex);
            var c = mat.color * (poor ? new Color(1, .55f, .55f) : new Color(1, 1, 1)); c.a = .97f; // daha saydamı alttaki deseni de gösterip yanıltıyordu
            block.SetColor("_BaseColor", c);
            sample.GetComponent<MeshRenderer>().SetPropertyBlock(block);
            sample.SetActive(true);
        }

        // ---------- deneme ----------
        /// Salonun üç köşesine üç zemin, arka duvarın yarısına başka renk. Parasını önce kasaya yazar, dükkân geri alır.
        public void Sample()
        {
            var n = Decor.Grid(HallPlan.Hall(W.data));
            IEnumerable<Vector2Int> Part(int x0, int x1) { for (int z = n.y / 2; z < n.y; z++) for (int x = x0; x < x1; x++) yield return new Vector2Int(x, z); }
            var back = Decor.Walls(W.data).Where(s => s.room == "" && s.wall == 0).ToList();
            int Do(LayoutData l, bool apply) => Decor.SetFloor(l, "", Part(0, n.x / 3).ToList(), 1, apply).cost + Decor.SetFloor(l, "", Part(n.x / 3, n.x * 2 / 3).ToList(), 5, apply).cost + Decor.SetWalls(l, back.Take(back.Count / 2).ToList(), 4, apply).cost;
            G.Add(Stat.Cash, Do(W.data, false), "Dev menu");
            W.Decorate(l => Do(l, true));
        }
        public override void Dev(DevMenu m)
        {
            m.Button("Three floors and two wall colors", () => { if (GameMode.Building) Sample(); else Hud.I.Toast("Only by day"); });
            m.Button("Try the marble brush", () => { if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; } m.Toggle(); PickFloor(5); Hud.I.Relayout(); });
            m.Row("Decor price scale", () => "x" + VenueNumbers.DecorScaleOf(G.Venue?.tier ?? 1).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture));
            m.Button("Apply marble floor to whole venue", () =>
            {
                if (!GameMode.Building) { Hud.I.Toast("Only by day"); return; }
                int cost = Decor.SetAllFloors(W.data, 5, false).cost;
                G.Add(Stat.Cash, cost, "Dev menu");
                W.Decorate(l => Decor.SetAllFloors(l, 5, true));
            });
        }
    }
}
