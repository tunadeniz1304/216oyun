using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Kazanç, keyif ve kameranın görmediği yerler. Üç şekil bütün masalarda ortaktır.
    public class HeatMap : MonoBehaviour
    {
        static readonly Color Green = new(.12f, .8f, .34f), Red = new(1, .16f, .1f), Yellow = new(1, .85f, .1f);
        static readonly int Tint = Shader.PropertyToID("_BaseColor");
        readonly Dictionary<int, (bool game, int? take, int mood, bool blind)> values = new();
        readonly List<MeshRenderer> pool = new();
        readonly List<ItemData> activeCameras = new();
        readonly Dictionary<int, GameTable> nightTables = new();
        readonly List<string> tipParts = new();
        int used;
        MaterialPropertyBlock paint;
        Mesh tile, disc, stripes;
        VisualElement legend, menu, button;
        Label tip;
        VenueData venue;
        float next, peak;
        int version, hovered;
        Phase phase;

        public static (int? take, int mood, bool blind) Read(Game game, ItemData item)
        {
            bool blind = !Zones.Sees(game, item.id);
            if (game.Phase == Phase.Night)
            {
                var table = game.Find<NightShift>()?.Sim?.Plan.tables.Find(t => t.id == item.id);
                if (table == null) return (null, 0, blind);
                float sum = 0;
                foreach (var guest in table.players) sum += guest.mood;
                return (table.take, table.players.Count == 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(sum / table.players.Count)), blind);
            }
            var nights = game.Find<TableBook>()?.Of(item.id)?.nights;
            if (nights == null || nights.Count == 0) return (null, 0, blind);
            var last = nights[^1];
            return (last.take, last.mood, blind);
        }

        public void Toggle()
        {
            if (legend != null) { Close(); return; }
            if (Game.I?.Phase is not (Phase.Day or Phase.Night)) return;
            venue = Game.I.Venue;
            var layer = TycoonHud.I.Layer;
            menu = layer.Q(className: "he-side");
            legend = TycoonHud.Box("panel heat-legend", layer);
            var sheet = Resources.Load<StyleSheet>("UI/Tycoon/HeatMap");
            legend.styleSheets.Add(sheet);
            legend.Add(Hud.Text("Heat map  H", "heat-title"));
            void Row(Color color, string name)
            {
                var row = TycoonHud.Box("heat-row", legend);
                TycoonHud.Box("heat-swatch", row).style.backgroundColor = color;
                row.Add(Hud.Text(name, "heat-text"));
            }
            Row(Green, "Earned"); Row(Red, "Lost"); Row(Yellow, "Bored guests"); Row(Color.gray, "No camera");
            tip = Hud.Text("", "panel heat-tip");
            tip.styleSheets.Add(sheet);
            tip.style.display = DisplayStyle.None;
            layer.Add(tip);
            paint ??= new MaterialPropertyBlock();
            tile = Bands(false); stripes = Bands(true); disc = Circle();
            version = -1;
        }

        void OnDestroy() { Close(); button?.RemoveFromHierarchy(); }

        /// Sağ alt çubukta, "Walls" ve "Snap" düğmelerinin yanında durur (#729). Hud çubuğu yeniden kurarsa düğme de yeniden konur.
        int keys;
        void ShowButton(Game g)
        {
            bool on = g?.Phase is Phase.Day or Phase.Night;
            if (on && button?.panel == null)
            {
                if (GetComponent<UIDocument>().rootVisualElement.Q(className: "br") is not { } dock) return;
                button = Hud.Btn(Ico.Heat, null, Toggle);
                dock.Insert(2, button);
                keys = -1;
            }
            if (button == null) return;
            button.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            button.EnableInClassList("on", legend != null);
            if (keys != Keymap.Version) (keys, button.tooltip) = (Keymap.Version, $"Heat map: earnings, bored guests and camera gaps ({Keymap.Hint(KeyAct.HeatMap)})");
        }

        void Close()
        {
            if (legend == null) return;
            legend.RemoveFromHierarchy(); tip.RemoveFromHierarchy();
            legend = menu = null; tip = null; venue = null;
            values.Clear();
            foreach (var r in pool) if (r) Destroy(r.gameObject);
            pool.Clear();
            Destroy(tile); Destroy(stripes); Destroy(disc);
        }

        void LateUpdate()
        {
            var g = Game.I;
            if (legend != null && (venue != g?.Venue || legend.parent == null)) Close();
            ShowButton(g);
            if (g == null) return;
            bool show = g.Phase is Phase.Day or Phase.Night && !GameMode.FullScreen && !TycoonHud.I.Blocks && g.Find<Events>()?.Card == null;
            if (show && !Hud.I.Typing && Keymap.Pressed(Keyboard.current, KeyAct.HeatMap)) Toggle();
            if (legend == null) return;
            legend.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            foreach (var r in pool) r.enabled = show;
            if (!show) { version = -1; tip.style.display = DisplayStyle.None; hovered = 0; return; }
            if (menu != null && menu.layout.width > 0) legend.style.left = menu.layout.xMax + 12;
            var w = World.I;
            if (version != w.NavVersion || phase != g.Phase || Time.unscaledTime >= next)
            {
                version = w.NavVersion; phase = g.Phase; next = Time.unscaledTime + .33f;
                peak = 1;
                values.Clear();
                activeCameras.Clear();
                nightTables.Clear();
                var hall = w.data;
                foreach (var c in hall.items) if (c.type == "camera" && g.OutOfUse(c) == null) activeCameras.Add(c);
                bool isNight = g.Phase == Phase.Night;
                if (isNight && g.Find<NightShift>()?.Sim?.Plan.tables is { } tables)
                    foreach (var t in tables) nightTables[t.id] = t;
                var book = isNight ? null : g.Find<TableBook>();
                foreach (var d in hall.items)
                {
                    bool game = HouseEdge.Of(d.type) != null;
                    if (!game && System.Array.IndexOf(Zones.Tills, d.type) < 0) continue;
                    bool blind = true;
                    for (int i = 0; i < activeCameras.Count; i++) if (Zones.Covers(hall, activeCameras[i], d)) { blind = false; break; }
                    int? take = null; int mood = 0;
                    if (isNight)
                    {
                        if (nightTables.TryGetValue(d.id, out var table))
                        {
                            take = table.take;
                            if (table.players.Count > 0)
                            {
                                float sum = 0;
                                foreach (var guest in table.players) sum += guest.mood;
                                mood = Mathf.Max(1, Mathf.RoundToInt(sum / table.players.Count));
                            }
                        }
                    }
                    else if (book?.Of(d.id)?.nights is { Count: > 0 } nights)
                    {
                        var last = nights[^1];
                        take = last.take; mood = last.mood;
                    }
                    values[d.id] = (game, take, mood, blind);
                    peak = Mathf.Max(peak, Mathf.Abs(take ?? 0));
                }
                hovered = used = 0;
                foreach (var (id, v) in values) if (w.items.TryGetValue(id, out var p)) Draw(p, v.game, v.take, v.mood, v.blind);
                for (int i = pool.Count - 1; i >= used; i--) { Destroy(pool[i].gameObject); pool.RemoveAt(i); }
            }
            Hover();
        }

        void Hover()
        {
            var mouse = Mouse.current;
            if (mouse != null && !Hud.I.PointerOverUI)
            {
                var pos = mouse.position.ReadValue();
                var ray = IsoCamera.I.cam.ScreenPointToRay(pos);
                if (Physics.Raycast(ray, out var hit, 200, ~0, QueryTriggerInteraction.Ignore) &&
                    hit.collider.TryGetComponent<PlacedItem>(out var p) && values.TryGetValue(p.data.id, out var value))
                {
                    if (hovered != p.data.id)
                    {
                        hovered = p.data.id;
                        tipParts.Clear();
                        if (value.take is int take) tipParts.Add((take > 0 ? "+" : "") + Lang.Money(take));
                        if (value.mood > 0) tipParts.Add($"guest mood {value.mood}%");
                        if (value.blind) tipParts.Add("no camera");
                        tip.text = Lang.T(p.def.name) + (tipParts.Count > 0 ? ": " + string.Join(", ", tipParts) : "");
                        tip.style.display = DisplayStyle.Flex;
                    }
                    var root = tip.parent;
                    var at = root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(pos.x, Screen.height - pos.y)));
                    tip.style.left = Mathf.Max(0, Mathf.Min(at.x + 16, root.layout.width - tip.layout.width - 8));
                    tip.style.top = Mathf.Max(0, at.y - 48);
                    return;
                }
            }
            hovered = 0; tip.style.display = DisplayStyle.None;
        }

        void Draw(PlacedItem p, bool game, int? take, int mood, bool blind)
        {
            var size = p.built.footS * p.data.scale;
            var center = p.Footprint.c;
            var pos = new Vector3(center.x, p.transform.position.y, center.y);
            var scale = new Vector3(size.x, 1, size.y);
            void Paint(Mesh mesh, float height, Vector3 extent, Color color, float alpha)
            {
                color.a = alpha;
                paint.SetColor(Tint, color);
                if (used == pool.Count)
                {
                    var made = new GameObject("Heat", typeof(MeshFilter)).AddComponent<MeshRenderer>();
                    made.transform.SetParent(World.I.transform, false);
                    made.sharedMaterial = Mats.Overlay;
                    made.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    made.receiveShadows = false;
                    pool.Add(made);
                }
                var r = pool[used++];
                r.GetComponent<MeshFilter>().sharedMesh = mesh;
                r.transform.SetPositionAndRotation(pos + Vector3.up * height, p.transform.rotation);
                r.transform.localScale = extent;
                r.SetPropertyBlock(paint);
            }
            if (mood is > 0 and <= 60)
            {
                var color = Color.Lerp(Yellow, Red, (60 - mood) / 35f);
                Paint(disc, .035f, Vector3.one, color, .3f);
                Paint(disc, .037f, Vector3.one * .88f, color, .2f);
                Paint(disc, .039f, Vector3.one * .74f, color, .2f);
            }
            if (game)
            {
                int amount = take ?? 0;
                Paint(tile, .042f, scale, amount == 0 ? new Color(.82f, .84f, .86f) : amount > 0 ? Green : Red, .24f + .53f * Mathf.Abs(amount) / peak);
            }
            if (blind) Paint(stripes, .047f, scale, Color.gray, .9f);
        }

        // Birim kare içinde, uçları kenarda biten çapraz şeritler.
        static Mesh Bands(bool hatch)
        {
            var vertices = new List<Vector3>(); var indices = new List<int>();
            void Quad(float a, float b, float c, float d, float lo, float hi)
            {
                int i = vertices.Count;
                vertices.Add(new(a, 0, lo)); vertices.Add(new(b, 0, hi));
                vertices.Add(new(c, 0, hi)); vertices.Add(new(d, 0, lo));
                indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            if (!hatch) Quad(-.5f, -.5f, .5f, .5f, -.5f, .5f);
            else for (int i = -3; i <= 3; i++)
            {
                float x = i * .25f, lo = Mathf.Max(-.5f, -.47f - x), hi = Mathf.Min(.5f, .47f - x);
                Quad(lo + x - .03f, hi + x - .03f, hi + x + .03f, lo + x + .03f, lo, hi);
            }
            var mesh = new Mesh(); mesh.SetVertices(vertices); mesh.SetTriangles(indices, 0); return mesh;
        }

        static Mesh Circle()
        {
            const int n = 48;
            var points = new Vector3[n + 1]; var triangles = new int[3 * n];
            for (int i = 0; i < n; i++)
            {
                float a = i * 2 * Mathf.PI / n;
                points[i + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.9f;
                triangles[3 * i + 1] = (i + 1) % n + 1;
                triangles[3 * i + 2] = i + 1;
            }
            return new Mesh { vertices = points, triangles = triangles };
        }
    }
}
