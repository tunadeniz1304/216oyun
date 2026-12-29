using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Casino.Tycoon
{
    /// Biriken kar (#1204): eşyanın üstündeki kalın örtü ve yerdeki parça parça kar. Yalnız hesaptır; Surroundings ana iş parçacığının dışında çalıştırır, sonucu sahneye kendisi koyar.
    public static class SnowCover
    {
        /// Hesabın mesh'ten okuduğu: köşeler, renk kareleri ve üçgenler.
        public class Shape
        {
            public Vector3[] at; public Vector2[] uv; public int[] tri;
            public Shape(Mesh m) { at = m.vertices; uv = m.uv; tri = m.GetTriangles(0); } // 0: Palette, camlar ve lambalar karlanmaz
        }
        /// Kar örtüsünün mesh'i.
        public class Cap
        {
            public readonly List<Vector3> at = new(), side = new(); public readonly List<int> tri = new();
            public Mesh ToMesh()
            {
                var uv = new Vector2[at.Count]; System.Array.Fill(uv, Palette.UV(Pal.White));
                var m = new Mesh { name = "SnowCap", indexFormat = IndexFormat.UInt32 };
                m.SetVertices(at); m.SetNormals(side); m.SetUVs(0, uv); m.SetTriangles(tri, 0); return m;
            }
            internal int Add(Vector3 p, Vector3 n) { at.Add(p); side.Add(n.normalized); return at.Count - 1; }
            internal void Tri(int a, int b, int c) { tri.Add(a); tri.Add(b); tri.Add(c); }
        }

        /// Hesap çekirdeklerin yarısını kullanır: oyun o sırada akmayı sürdürür.
        internal static readonly ParallelOptions Calm = new() { MaxDegreeOfParallelism = Max(1, System.Environment.ProcessorCount / 2) };

        static Pal PalOf(Vector2 uv) => (Pal)((int)(uv.y * Palette.Size) * Palette.Size + (int)(uv.x * Palette.Size));
        static bool Leafy(Pal p) => p is Pal.Leaf or Pal.LeafDark;

        // ---------- üstünde bir şey var mı ----------
        /// Her yerin en yüksek örtüsü: tentenin, damın ve balkonun altında kalan yüzeye kar yağmaz.
        public class Shelter
        {
            const int N = 512; const float Half = 64, Cell = 2 * Half / N, Above = .3f;
            readonly float[] top = new float[N * N];
            public Shelter(params Shape[] shapes) : this()
            {
                foreach (var s in shapes)
                    for (int i = 0; i < s.tri.Length; i += 3)
                    {
                        if (Leafy(PalOf(s.uv[s.tri[i]]))) continue; // yaprağın altına kar sızar
                        Raster(s.at[s.tri[i]], s.at[s.tri[i + 1]], s.at[s.tri[i + 2]], N, Half, (at, y) => { if (y > top[at]) top[at] = y; });
                    }
            }
            /// WebGL: boş başlar, şekiller AddSteps ile sırayla eklenir.
            internal Shelter() => System.Array.Fill(top, float.MinValue);
            internal IEnumerator AddSteps(Shape s)
            {
                for (int i = 0; i < s.tri.Length; i += 3)
                {
                    if (Leafy(PalOf(s.uv[s.tri[i]]))) continue; // yaprağın altına kar sızar
                    var r = RasterSteps(s.at[s.tri[i]], s.at[s.tri[i + 1]], s.at[s.tri[i + 2]], N, Half, (at, y) => { if (y > top[at]) top[at] = y; });
                    while (r.MoveNext()) yield return null;
                }
            }
            public bool Over(Vector3 p)
            {
                int x = FloorToInt((p.x + Half) / Cell), z = FloorToInt((p.z + Half) / Cell);
                return x >= 0 && z >= 0 && x < N && z < N && top[z * N + x] > p.y + Above;
            }
        }
        /// Yukarı bakan üçgenin örttüğü karelerin ortasını gezer.
        static void Raster(Vector3 a, Vector3 b, Vector3 c, int n, float half, System.Action<int, float> each)
        {
            float area = (b.z - a.z) * (c.x - a.x) - (b.x - a.x) * (c.z - a.z); if (area < 1e-7f) return;
            float cell = 2 * half / n;
            int x0 = Max(0, CeilToInt((Min(a.x, Min(b.x, c.x)) + half) / cell - .5f)), x1 = Min(n - 1, FloorToInt((Max(a.x, Max(b.x, c.x)) + half) / cell - .5f));
            int z0 = Max(0, CeilToInt((Min(a.z, Min(b.z, c.z)) + half) / cell - .5f)), z1 = Min(n - 1, FloorToInt((Max(a.z, Max(b.z, c.z)) + half) / cell - .5f));
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = (x + .5f) * cell - half, pz = (z + .5f) * cell - half;
                    float u = ((c.z - a.z) * (px - a.x) - (c.x - a.x) * (pz - a.z)) / -area, v = ((b.x - a.x) * (pz - a.z) - (b.z - a.z) * (px - a.x)) / -area;
                    if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
                    each(z * n + x, a.y + u * (b.y - a.y) + v * (c.y - a.y));
                }
        }

        /// Raster'ın satır satır yürüyen hâli (WebGL): her satırdan sonra bir adım bekler. Hesap aynıdır.
        static IEnumerator RasterSteps(Vector3 a, Vector3 b, Vector3 c, int n, float half, System.Action<int, float> each)
        {
            float area = (b.z - a.z) * (c.x - a.x) - (b.x - a.x) * (c.z - a.z); if (area < 1e-7f) yield break;
            float cell = 2 * half / n;
            int x0 = Max(0, CeilToInt((Min(a.x, Min(b.x, c.x)) + half) / cell - .5f)), x1 = Min(n - 1, FloorToInt((Max(a.x, Max(b.x, c.x)) + half) / cell - .5f));
            int z0 = Max(0, CeilToInt((Min(a.z, Min(b.z, c.z)) + half) / cell - .5f)), z1 = Min(n - 1, FloorToInt((Max(a.z, Max(b.z, c.z)) + half) / cell - .5f));
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float px = (x + .5f) * cell - half, pz = (z + .5f) * cell - half;
                    float u = ((c.z - a.z) * (px - a.x) - (c.x - a.x) * (pz - a.z)) / -area, v = ((b.x - a.x) * (pz - a.z) - (b.z - a.z) * (px - a.x)) / -area;
                    if (u < -1e-4f || v < -1e-4f || u + v > 1.0001f) continue;
                    each(z * n + x, a.y + u * (b.y - a.y) + v * (c.y - a.y));
                }
                yield return null;
            }
        }

        // ---------- eşyanın üstü ----------
        /// Bundan dik yüzeyde kar durmaz; bundan dar yüzeyde de (korkuluk, tel, derz).
        const float Up = .6f, Narrow = .07f, Smallest = .015f;
        /// Karın en az ve en çok kalınlığı, metre. Yüzey genişledikçe kalınlaşır.
        public const float Thin = .02f, Thick = .1f;
        /// Yaprakta karın sırttan kenara ne kadar indiği: kalanı yeşil görünür.
        const float LeafShare = .34f;

        /// Şeklin üstündeki kar: bitişik yüzeyler tek örtüdür, kenarı yuvarlanıp yüzeye iner. Yaprakta yalnız sırtı örter.
        public static Cap Lay(Shape s, Shelter shelter = null)
        {
            var cap = new Cap(); var weld = new Dictionary<(int, int, int, bool), int>(); var at = new List<Vector3>(); var ups = new List<(int a, int b, int c, bool leaf)>();
            int Weld(Vector3 p, bool leaf)
            {
                var key = (RoundToInt(p.x * 500), RoundToInt(p.y * 500), RoundToInt(p.z * 500), leaf);
                if (!weld.TryGetValue(key, out int i)) { weld[key] = i = at.Count; at.Add(p); }
                return i;
            }
            for (int i = 0; i < s.tri.Length; i += 3)
            {
                Vector3 a = s.at[s.tri[i]], b = s.at[s.tri[i + 1]], c = s.at[s.tri[i + 2]]; var n = Vector3.Cross(b - a, c - a);
                if (n.y <= 1e-7f || n.normalized.y < Up) continue;
                bool leaf = Leafy(PalOf(s.uv[s.tri[i]]));
                if (shelter != null && shelter.Over((a + b + c) / 3)) continue;
                int wa = Weld(a, leaf), wb = Weld(b, leaf), wc = Weld(c, leaf); if (wa != wb && wb != wc && wa != wc) ups.Add((wa, wb, wc, leaf));
            }
            // bitişik yüzeyler
            var set = new int[at.Count]; for (int i = 0; i < set.Length; i++) set[i] = i;
            int Root(int i) { while (set[i] != i) i = set[i] = set[set[i]]; return i; }
            var edges = new HashSet<(int, int)>(); var normal = new Vector3[at.Count]; var area = new float[at.Count]; var round = new float[at.Count];
            foreach (var (a, b, c, _) in ups)
            {
                set[Root(a)] = Root(b); set[Root(b)] = Root(c); edges.Add((a, b)); edges.Add((b, c)); edges.Add((c, a));
                var n = Vector3.Cross(at[b] - at[a], at[c] - at[a]); normal[a] += n; normal[b] += n; normal[c] += n;
            }
            foreach (var (a, b, c, _) in ups) area[Root(a)] += Vector3.Cross(at[b] - at[a], at[c] - at[a]).magnitude / 2;
            // kenarlar: öbür yanında yüzey yok
            var rim = new List<(int a, int b, Vector3 into)>(); var inward = new Vector3[at.Count]; var onRim = new bool[at.Count];
            foreach (var (a, b) in edges)
            {
                if (edges.Contains((b, a))) continue;
                var way = Vector3.Cross(Vector3.up, at[b] - at[a]).normalized; rim.Add((a, b, way));
                inward[a] += way; inward[b] += way; onRim[a] = onRim[b] = true; round[Root(a)] += (at[b] - at[a]).magnitude;
            }

            float Wide(int i) { int r = Root(i); return round[r] <= 0 ? 1 : 2 * area[r] / round[r]; }
            bool Holds(int i) => area[Root(i)] >= Smallest && Wide(i) >= Narrow;
            var foot = new int[at.Count]; var brow = new int[at.Count]; var top = new int[at.Count]; System.Array.Fill(top, -1);
            void Raise(int i)
            {
                if (top[i] >= 0) return;
                float wide = Wide(i), high = Clamp(wide * .16f, Thin, Thick); var n = normal[i].normalized;
                if (!onRim[i]) { top[i] = cap.Add(at[i] + Vector3.up * high, n); return; }
                var into = inward[i].sqrMagnitude > .01f ? inward[i].normalized : Vector3.zero; float inset = Min(.11f, wide * .26f);
                // içeri kayan köşe yüzeyin eğimini izler
                Vector3 In(float d) { var q = into * d; return at[i] + q + Vector3.down * (Vector3.Dot(q, n) / Max(n.y, .3f)); }
                foot[i] = cap.Add(at[i] + Vector3.up * .004f, Vector3.up * .45f - into);
                brow[i] = cap.Add(In(inset * .3f) + Vector3.up * high * .72f, Vector3.up - into * .6f);
                top[i] = cap.Add(In(inset) + Vector3.up * high, n);
            }
            foreach (var (a, b, c, leaf) in ups)
            {
                if (leaf) { Ridge(cap, at, normal, onRim, a, b, c); continue; }
                if (!Holds(a)) continue;
                Raise(a); Raise(b); Raise(c); cap.Tri(top[a], top[b], top[c]);
            }
            foreach (var (a, b, _) in rim)
            {
                if (top[a] < 0 || top[b] < 0) continue; // yaprak ya da kar tutmayan yüzey
                cap.Tri(foot[a], brow[b], brow[a]); cap.Tri(foot[a], foot[b], brow[b]); cap.Tri(brow[a], top[b], top[a]); cap.Tri(brow[a], brow[b], top[b]);
            }
            return cap;
        }

        /// Yaprağın üçgeninden yalnız sırta yakın parça. Kenar köşesi 1, sırt köşesi 0 sayılır; üçü de kenardaysa ortası karlanır.
        static void Ridge(Cap cap, List<Vector3> at, Vector3[] normal, bool[] rim, int a, int b, int c)
        {
            var lift = Vector3.up * Thin;
            if (rim[a] && rim[b] && rim[c])
            {
                var mid = (at[a] + at[b] + at[c]) / 3; int[] small = new int[3]; int j = 0;
                foreach (int i in new[] { a, b, c }) small[j++] = cap.Add(Vector3.Lerp(mid, at[i], .55f) + lift, normal[i]);
                cap.Tri(small[0], small[1], small[2]); return;
            }
            System.Span<int> from = stackalloc int[3] { a, b, c }; System.Span<int> made = stackalloc int[4]; int n = 0;
            for (int i = 0; i < 3; i++)
            {
                int p = from[i], q = from[(i + 1) % 3];
                if (!rim[p]) made[n++] = cap.Add(at[p] + lift, normal[p]);
                if (rim[p] == rim[q]) continue;
                float k = rim[p] ? 1 - LeafShare : LeafShare; made[n++] = cap.Add(Vector3.Lerp(at[p], at[q], k) + lift * .4f, normal[p]);
            }
            for (int i = 2; i < n; i++) cap.Tri(made[0], made[i - 1], made[i]);
        }

        // ---------- yer ----------
        /// Yerdeki karın resmi: ortadan her yana Half metre. Renk karın kabarıklığını ve gölgesini, saydamlık nerede durduğunu taşır.
        public const int Texels = 2048; public const float Half = 64;
        const float Cell = 2 * Half / Texels;
        /// Yolun ve kaldırımın yükseklikleri arası; kum ikisinin arasındadır (SurroundingShapes).
        const float RoadBelow = -.135f, SandBelow = -.1f;
        enum Land : byte { None, Road, Walk, Soft }

        /// WebGL'de iş parçacığı yok (Parallel.For tarayıcıyı kilitler): satırlar sırayla işlenir.
        static void Rows(int from, int to, ParallelOptions options, System.Action<int> body)
        {
            if (WebGLCompat.On) { for (int i = from; i < to; i++) body(i); return; }
            Parallel.For(from, to, options, body);
        }

        static void BeforeAfterRow(int axis, int l, int n, Land[] land, short[] b, short[] a)
        {
            int step = axis == 0 ? 1 : n, line = axis == 0 ? n : 1;
            for (int i = 1, at = l * line + step; i < n; i++, at += step) b[at] = land[at] == land[at - step] ? (short)(b[at - step] + 1) : (short)0;
            for (int i = n - 2, at = l * line + (n - 2) * step; i >= 0; i--, at -= step) a[at] = land[at] == land[at + step] ? (short)(a[at + step] + 1) : (short)0;
        }

        static void HighRow(int z, int n, Land[] land, float[] high, short[][] before, short[][] after, List<(Vector2 a, Vector2 b)> walks)
        {
            for (int x = 0; x < n; x++)
            {
                int at = z * n + x; if (land[at] == Land.None) continue;
                float px = (x + .5f) * Cell - Half, pz = (z + .5f) * Cell - Half, wide = Noise(px * .5f, pz * .5f), fine = Noise(px * 1.9f + 31, pz * 1.9f), grain = Noise(px * 5 + 7, pz * 5), h = wide * .5f + fine * .35f + grain * .15f - .5f;
                float ex = (before[0][at] + after[0][at] + 1) * Cell, ez = (before[1][at] + after[1][at] + 1) * Cell; int across = ex <= ez ? 0 : 1;
                float width = Min(ex, ez), length = Max(ex, ez), edge = Min(before[across][at], after[across][at]) * Cell, off = Abs(before[across][at] * Cell - width / 2);
                switch (land[at])
                {
                    case Land.Road when width < 9 && length > width * 1.4f: // iki şerit, her birinde iki tekerlek izi; karın kalını kenara kürenmiş
                        float wheel = width > 2.6f ? Abs(Abs(off - width / 4) - .42f) : Abs(off - .42f);
                        h = .56f + h * .9f + .3f * (1 - Smooth(.1f, .55f, edge)) - .75f * (1 - Smooth(.1f, .3f, wheel + (fine - .5f) * .16f)); break;
                    case Land.Road: h = .46f + h * 1.1f; break; // kavşak ve park yeri: ezilmiş, delik deşik
                    case Land.Soft: h = .92f + h * .7f; break;
                    default: // dar kaldırımın ortası, meydanda yürünen çizgiler
                        float path = width < 6 && length > 6 ? Abs(off) : 9; foreach (var (a, b) in walks) path = Min(path, Far(new Vector2(px, pz), a, b));
                        h = .74f + h * .95f - .8f * (1 - Smooth(.32f, .85f, path + (fine - .5f) * .7f)); break;
                }
                high[at] = h;
            }
        }

        static void ColorRow(int z, int n, Land[] land, float[] high, Color32[] all)
        {
            Color white = new(1, 1, 1), hollow = new(.78f, .85f, .95f), shade = new(.36f, .42f, .54f);
            for (int x = 0; x < n; x++)
            {
                int at = z * n + x; float px = (x + .5f) * Cell - Half, pz = (z + .5f) * Cell - Half, rim = Clamp01((Half - Max(Abs(px), Abs(pz))) / 8);
                if (land[at] == Land.None) { all[at] = new Color32(255, 255, 255, 0); continue; }
                float High(int dx, int dz) { int i = Clamp(z + dz, 0, n - 1) * n + Clamp(x + dx, 0, n - 1); return land[i] == Land.None ? high[at] : high[i]; }
                float Lies(float h) => Smooth(.42f, .56f, h);
                float a = Lies(high[at]), slope = Smooth(.4f, .85f, High(-2, 2)) - Smooth(.4f, .85f, High(2, -2)); // + : ışığa arkasını döner
                var c = Color.Lerp(white, hollow, Clamp01(.18f + slope * .9f)) * (1 + .03f * (Noise(px * .8f, pz * .8f) - .5f));
                float dark = Max(0, Lies(High(-3, 3)) - a) * .42f, frost = land[at] switch { Land.Road => .06f, Land.Soft => .5f, _ => .14f };
                if (land[at] == Land.Road) dark = Max(dark, .4f * (1 - a)); // ezilen kar ıslaktır: yol kaldırımdan koyu durur
                float snow = Max(a * .97f, frost), sum = snow + (1 - snow) * dark; c = Color.Lerp(shade, c, sum > 0 ? snow / sum : 1); c.a = sum;
                // resmin ötesi düz kardır: kenarında bir dikiş görünmez
                var far = new Color(.95f, .97f, 1, .7f); all[at] = Color.Lerp(far, c, rim);
            }
        }

        static void MipRow(int s, int z, Color32[] up, Color32[] down)
        {
            for (int x = 0; x < s; x++) { int i = z * 2 * s * 2 + x * 2; down[z * s + x] = Mix(up[i], up[i + 1], up[i + s * 2], up[i + s * 2 + 1]); }
        }

        /// Yerdeki karı hesaplar, küçültülmüş boylarıyla birlikte. walks: insanların yürüdüğü çizgiler, orada kar ezilir.
        public static List<Color32[]> Ground(Shape[] shapes, List<(Vector2 a, Vector2 b)> walks)
        {
            const int n = Texels; var top = new float[n * n]; var land = new Land[n * n]; System.Array.Fill(top, float.MinValue);
            foreach (var s in shapes)
                for (int i = 0; i < s.tri.Length; i += 3)
                {
                    var p = PalOf(s.uv[s.tri[i]]); float y = s.at[s.tri[i]].y;
                    var kind = y < RoadBelow ? Land.Road : Leafy(p) || y < SandBelow ? Land.Soft : Land.Walk;
                    Raster(s.at[s.tri[i]], s.at[s.tri[i + 1]], s.at[s.tri[i + 2]], n, Half, (at, h) => { if (h > top[at]) { top[at] = h; land[at] = kind; } });
                }
            // aynı zeminin iki yana ne kadar sürdüğü: yolun yönü ve ortası buradan çıkar
            var before = new short[2][]; var after = new short[2][];
            for (int k = 0; k < 2; k++)
            {
                var (b, a) = (before[k] = new short[n * n], after[k] = new short[n * n]); int axis = k;
                Rows(0, n, Calm, l => BeforeAfterRow(axis, l, n, land, b, a));
            }
            var high = new float[n * n];
            Rows(0, n, Calm, z => HighRow(z, n, land, high, before, after, walks));
            // kabarıklık ve gölge: ışık ekranın sol üstünden
            var all = new Color32[n * n];
            Rows(0, n, Calm, z => ColorRow(z, n, land, high, all));
            var mips = new List<Color32[]> { all };
            for (int size = n / 2; size >= 1; size /= 2)
            {
                var up = mips[^1]; var down = new Color32[size * size]; int s = size;
                Rows(0, s, Calm, z => MipRow(s, z, up, down));
                mips.Add(down);
            }
            return mips;
        }

        /// WebGL: bütün kar hesabı iş parçacığı kullanmadan, adım adım yapılır (bir adım = bir satır ya da bir şekil).
        /// Surroundings her karede birkaç adım yürütür; sonuç Task.Run'dakiyle aynıdır.
        public sealed class Work
        {
            readonly Shape[] shapes; readonly int still; readonly Shape[] groundShapes; readonly List<(Vector2 a, Vector2 b)> walks;
            public readonly List<Cap> caps = new(); public Cap sheet; public List<Color32[]> ground;

            public Work(Shape[] shapes, int still, Shape[] groundShapes, List<(Vector2 a, Vector2 b)> walks) =>
                (this.shapes, this.still, this.groundShapes, this.walks) = (shapes, still, groundShapes, walks);

            public IEnumerator Run()
            {
                var shelter = new Shelter();
                for (int i = 0; i < still; i++)
                {
                    var add = shelter.AddSteps(shapes[i]);
                    while (add.MoveNext()) yield return null;
                }
                for (int i = 0; i < shapes.Length; i++)
                {
                    caps.Add(Lay(shapes[i], i < still ? shelter : null));
                    yield return null;
                }
                sheet = Sheet(groundShapes);
                yield return null;
                var groundSteps = GroundSteps();
                while (groundSteps.MoveNext()) yield return null;
            }

            IEnumerator GroundSteps()
            {
                const int n = Texels; var top = new float[n * n]; var land = new Land[n * n]; System.Array.Fill(top, float.MinValue);
                foreach (var s in groundShapes)
                    for (int i = 0; i < s.tri.Length; i += 3)
                    {
                        var p = PalOf(s.uv[s.tri[i]]); float y = s.at[s.tri[i]].y;
                        var kind = y < RoadBelow ? Land.Road : Leafy(p) || y < SandBelow ? Land.Soft : Land.Walk;
                        var raster = RasterSteps(s.at[s.tri[i]], s.at[s.tri[i + 1]], s.at[s.tri[i + 2]], n, Half, (at, h) => { if (h > top[at]) { top[at] = h; land[at] = kind; } });
                        while (raster.MoveNext()) yield return null;
                    }
                var before = new short[2][]; var after = new short[2][];
                for (int k = 0; k < 2; k++)
                {
                    var (b, a) = (before[k] = new short[n * n], after[k] = new short[n * n]); int axis = k;
                    for (int l = 0; l < n; l++) { BeforeAfterRow(axis, l, n, land, b, a); if ((l & 15) == 15) yield return null; }
                }
                var high = new float[n * n];
                for (int z = 0; z < n; z++) { HighRow(z, n, land, high, before, after, walks); if ((z & 7) == 7) yield return null; }
                var all = new Color32[n * n];
                for (int z = 0; z < n; z++) { ColorRow(z, n, land, high, all); if ((z & 7) == 7) yield return null; }
                ground = new List<Color32[]> { all };
                for (int size = n / 2; size >= 1; size /= 2)
                {
                    var up = ground[^1]; var down = new Color32[size * size]; int s = size;
                    for (int z = 0; z < s; z++) { MipRow(s, z, up, down); if ((z & 15) == 15) yield return null; }
                    ground.Add(down);
                }
            }
        }
        static Color32 Mix(Color32 a, Color32 b, Color32 c, Color32 d) => new((byte)((a.r + b.r + c.r + d.r) / 4), (byte)((a.g + b.g + c.g + d.g) / 4), (byte)((a.b + b.b + c.b + d.b) / 4), (byte)((a.a + b.a + c.a + d.a) / 4));
        public static Texture2D ToTexture(List<Color32[]> mips)
        {
            var t = new Texture2D(Texels, Texels, TextureFormat.RGBA32, true) { name = "GroundSnow", wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            for (int i = 0; i < mips.Count; i++) t.SetPixelData(mips[i], i);
            t.Apply(false, true); return t;
        }
        /// Karın yattığı yüzey: zeminin yukarı bakan yüzleri, hemen üstünde.
        public static Cap Sheet(Shape[] shapes)
        {
            var cap = new Cap();
            foreach (var s in shapes)
                for (int i = 0; i < s.tri.Length; i += 3)
                {
                    Vector3 a = s.at[s.tri[i]], b = s.at[s.tri[i + 1]], c = s.at[s.tri[i + 2]]; var n = Vector3.Cross(b - a, c - a); if (n.y <= 1e-7f || n.normalized.y < Up) continue;
                    var lift = Vector3.up * .012f; cap.Tri(cap.Add(a + lift, Vector3.up), cap.Add(b + lift, Vector3.up), cap.Add(c + lift, Vector3.up));
                }
            return cap;
        }
        public static Vector2 GroundUV(Vector3 p) => new((p.x + Half) / (2 * Half), (p.z + Half) / (2 * Half));

        static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3 - 2 * t); }
        static float Far(Vector2 p, Vector2 a, Vector2 b) { var d = b - a; return (p - a - d * Clamp01(Vector2.Dot(p - a, d) / Max(d.sqrMagnitude, 1e-4f))).magnitude; }
        /// 0-1 arası yumuşak gürültü. Unity'ninki yerine: her iş parçacığında aynı sonuç.
        static float Noise(float x, float z)
        {
            int ix = FloorToInt(x), iz = FloorToInt(z); float fx = x - ix, fz = z - iz; fx = fx * fx * (3 - 2 * fx); fz = fz * fz * (3 - 2 * fz);
            static float At(int x, int z) { uint h = (uint)(x * 374761393 + z * 668265263); h = (h ^ h >> 13) * 1274126177u; return ((h ^ h >> 16) & 0xffff) / 65535f; }
            return Lerp(Lerp(At(ix, iz), At(ix + 1, iz), fx), Lerp(At(ix, iz + 1), At(ix + 1, iz + 1), fx), fz);
        }
    }
}
