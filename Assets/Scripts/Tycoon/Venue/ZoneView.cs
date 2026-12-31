using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Klima, kanepe ya da kamera koyarken, taşırken, seçiliyken ve dükkânda kartının üstüne gelince alanını zeminde gösterir; kapsadığı masaları çerçeveler (Zones).
    /// Dükkân kartında eşya daha alınmadı: en iyi boş yerde soluk hayali durur, Hud onun üstüne "Best free spot" yazar (#776).
    public class ZoneView : MonoBehaviour
    {
        static readonly int Col = Shader.PropertyToID("_BaseColor");
        static readonly Color cool = new(.35f, .72f, 1), warm = new(1, .72f, .35f), watch = new(.55f, .95f, .55f);
        const float Height = .03f, Line = .06f;

        readonly List<Marker> marks = new();
        Mesh fill, edge;
        MeshRenderer area, border, faint;
        MaterialPropertyBlock paint;
        string drawn;
        int lastNavVer = -1;
        string lastType; float lastX, lastZ, lastRot, lastScale, lastU, lastH; int lastHost; bool lastPreview;

        /// Şu an gösterilen eşya, yoksa null.
        public ItemData Shown { get; private set; }
        /// Çerçevelenen eşyalar.
        public int Marked => marks.Count(m => m.gameObject.activeSelf);

        /// Dükkânda üstüne gelinen eşyanın en iyi boş yeri: hayalinin tepesi. Yoksa null.
        public static Vector3? Best { get; private set; }

        public static ZoneView Attach(Component to)
        {
            if (to is TycoonHud hud && !hud.GetComponent<HeatMap>()) hud.gameObject.AddComponent<HeatMap>();
            return new GameObject("Zone").AddComponent<ZoneView>().Under(to.transform);
        }
        ZoneView Under(Transform t) { transform.SetParent(t, false); return this; }

        void Awake()
        {
            paint = new MaterialPropertyBlock();
            MeshRenderer Make(string name, out Mesh mesh)
            {
                var g = new GameObject(name);
                g.transform.SetParent(transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = mesh = new Mesh { name = name };
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = Mats.Overlay;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                return r;
            }
            area = Make("Area", out fill);
            border = Make("Border", out edge);
            Show(null);
        }

        void OnDestroy() { Destroy(fill); Destroy(edge); Best = null; }

        /// Yapı modundaki eşya; alanı olan ve yeri belli bir eşya değilse null.
        static ItemData Current()
        {
            var b = BuildController.I;
            if (!b || !GameMode.HouseEdge || Game.I?.Phase != Phase.Day || !World.I || World.I.data == null || Decorating.On) return null;
            if (b.mode == BuildController.Mode.Idle && ItemShop.Preview is { } look && Hud.I && Hud.I.DrawerOpen) return look; // dükkânda üstüne gelinen kart
            var d = b.mode != BuildController.Mode.Idle ? b.ghost ? b.ghost.data : null : b.selected ? b.selected.data : null;
            if (d == null || Zones.Radius(d.type) <= 0) return null;
            return Catalog.Get(d.type).wall && d.host == 0 ? null : d; // daha duvara değmedi
        }

        // BuildController eşyayı Update'te taşır, alan aynı karede peşinden gelir
        void LateUpdate()
        {
            var d = Current();
            if (d == null && Shown == null && (!faint || !faint.enabled)) return;
            Show(d);
        }

        public void Show(ItemData d)
        {
            if (d == null)
            {
                Shown = null;
                area.enabled = border.enabled = false;
                for (int k = 0; k < marks.Count; k++) marks[k].Hide();
                lastType = null;
                Faint(null);
                return;
            }
            bool preview = d == ItemShop.Preview;
            int navVer = World.I ? World.I.NavVersion : 0;
            if (Shown == d && lastNavVer == navVer && lastType == d.type && lastX == d.x && lastZ == d.z && lastRot == d.rot && lastScale == d.scale && lastU == d.u && lastH == d.h && lastHost == d.host && lastPreview == preview)
                return;
            Shown = d;
            lastNavVer = navVer; lastType = d.type; lastX = d.x; lastZ = d.z; lastRot = d.rot; lastScale = d.scale; lastU = d.u; lastH = d.h; lastHost = d.host; lastPreview = preview;
            area.enabled = border.enabled = true;
            int used = 0;
            var l = World.I.data;
            var at = Zones.From(l, d);
            bool cone = Zones.Arc(d.type) < 360;
            string key = $"{d.type} {at.x:0.00} {at.y:0.00} {l.rooms.Count} {(cone ? Zones.Look(l, d) : default):0.000}";
            if (key != drawn) { drawn = key; Draw(Zones.Outline(l, d), cone); }
            var c = d.type switch { "aircon" or "ceilingfan" or StaffHelp.Air => cool, "sofa" => warm, _ => watch };
            Paint(area, c, .16f);
            Paint(border, c, .85f);
            foreach (var i in Zones.Reached(l, d))
            {
                if (!World.I.items.TryGetValue(i.id, out var item) || !item) continue;
                if (used == marks.Count) { var m = new GameObject("Reached").AddComponent<Marker>(); m.transform.SetParent(transform, false); marks.Add(m); }
                marks[used++].Show(item, c, .22f);
            }
            for (int k = used; k < marks.Count; k++) marks[k].Hide();
            Faint(preview ? d : null);
        }

        void Faint(ItemData d)
        {
            Best = null;
            if (faint) faint.enabled = d != null;
            if (d == null) return;
            if (!faint)
            {
                var g = new GameObject("Faint"); g.transform.SetParent(transform, false); g.AddComponent<MeshFilter>();
                faint = g.AddComponent<MeshRenderer>(); faint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; faint.receiveShadows = false;
            }
            var built = Catalog.Build(d);
            var mesh = faint.GetComponent<MeshFilter>();
            if (mesh.sharedMesh != built.mesh) { mesh.sharedMesh = built.mesh; faint.sharedMaterials = Enumerable.Repeat(Mats.Overlay, built.subs.Length).ToArray(); }
            var (pos, rot) = World.I.Pose(d);
            faint.transform.SetPositionAndRotation(pos, rot);
            faint.transform.localScale = Vector3.one * d.scale;
            var own = Mats.For(built.subs);
            for (int i = 0; i < own.Length; i++) // kendi renkleriyle, soluk
            {
                paint.Clear();
                if (own[i].GetTexture("_BaseMap") is { } tex) paint.SetTexture("_BaseMap", tex);
                paint.SetColor(Col, new Color(1, 1, 1, .7f));
                faint.SetPropertyBlock(paint, i);
            }
            paint.Clear();
            Best = pos + Vector3.up * (Catalog.Get(d.type).wall ? World.WallHalf(d).y + .1f : built.height * d.scale + .1f);
        }

        void Paint(MeshRenderer r, Color c, float alpha)
        {
            c.a = alpha;
            paint.SetColor(Col, c);
            r.SetPropertyBlock(paint);
        }

        /// cone: ilk ve son nokta birbirine değil, merkeze bağlanır.
        void Draw(List<Vector2> points, bool cone)
        {
            int n = points.Count - 1, arc = cone ? n - 1 : n;
            fill.Clear();
            edge.Clear();
            fill.vertices = points.Select(p => new Vector3(p.x, Height, p.y)).ToArray();
            var inside = new int[arc * 3];
            var rim = new List<Vector3>(n * 2 + 8);
            var band = new List<int>(arc * 6 + 12);
            for (int i = 0; i < n; i++)
            {
                var p = points[i + 1];
                Rim(p);
                Rim(Vector2.MoveTowards(p, points[0], Line));
                if (i == arc) break; // koninin son noktası
                int j = (i + 1) % n;
                (inside[i * 3], inside[i * 3 + 1], inside[i * 3 + 2]) = (0, j + 1, i + 1);
                Band(i * 2, i * 2 + 1, j * 2, j * 2 + 1);
            }
            if (cone) { Side(points[1], 1); Side(points[n], -1); }
            void Rim(Vector2 p) => rim.Add(new Vector3(p.x, Height + .002f, p.y));
            void Band(int a, int b, int c, int d) => band.AddRange(new[] { a, b, c, c, b, d });
            // koninin düz kenarı: merkezden yayın çizgisine, kalınlığı koninin içine
            void Side(Vector2 to, int turn)
            {
                var way = (to - points[0]).normalized;
                var thick = new Vector2(-way.y, way.x) * (turn * Line);
                var end = Vector2.MoveTowards(to, points[0], Line);
                int k = rim.Count;
                Rim(points[0]); Rim(points[0] + thick); Rim(end); Rim(end + thick);
                if (turn > 0) Band(k, k + 1, k + 2, k + 3); else Band(k + 1, k, k + 3, k + 2);
            }
            fill.triangles = inside;
            edge.SetVertices(rim);
            edge.SetTriangles(band, 0);
            fill.RecalculateBounds();
            edge.RecalculateBounds();
        }
    }
}
