using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    public enum Sub { Palette = 0, Print = 1, Screen = 2, Glass = 3, Glow = 4 }

    /// Küçük bir modelleme aracı: yuvarlatılmış kutu, torna, dış hat ve boru gibi
    /// parçalardan tek mesh üretir. Bütün eşyalar ve karakterler bununla kurulur.
    public class MeshKit
    {
        const int Subs = 5;
        readonly List<Vector3> v = new(), n = new();
        readonly List<Vector2> uv = new();
        readonly List<int>[] tri = new List<int>[Subs];
        readonly Stack<Matrix4x4> stack = new();
        readonly Dictionary<Vector3Int, List<int>> weld = new();
        public Matrix4x4 M = Matrix4x4.identity;
        public Sub S = Sub.Palette;
        int mark;

        public MeshKit() { for (int i = 0; i < Subs; i++) tri[i] = new List<int>(); }
        public bool Empty => v.Count == 0;

        public MeshKit Push(Vector3 pos, float yaw = 0, float scale = 1) => Push(Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale));
        public MeshKit Push(Vector3 pos, Quaternion rot) => Push(Matrix4x4.TRS(pos, rot, Vector3.one));
        public MeshKit Push(Matrix4x4 m) { stack.Push(M); M *= m; return this; }
        public void Pop() => M = stack.Pop();

        void Begin() => mark = v.Count;

        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Vector3 hint)
        {
            var N = Vector3.Cross(b - a, c - a);
            if (N.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(N, hint) < 0) { (b, c) = (c, b); (ub, uc) = (uc, ub); N = -N; }
            N = M.MultiplyVector(N);
            int i = v.Count; var l = tri[(int)S];
            v.Add(M.MultiplyPoint3x4(a)); v.Add(M.MultiplyPoint3x4(b)); v.Add(M.MultiplyPoint3x4(c));
            n.Add(N); n.Add(N); n.Add(N);
            uv.Add(ua); uv.Add(ub); uv.Add(uc);
            l.Add(i); l.Add(i + 1); l.Add(i + 2);
        }

        void Tri(Vector3 a, Vector3 b, Vector3 c, Pal p, Vector3 hint) { var u = Palette.UV(p); Tri(a, b, c, u, u, u, hint); }
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Pal p, Vector3 hint) { Tri(a, b, c, p, hint); Tri(a, c, d, p, hint); }

        /// Parça içindeki komşu yüzeyleri, açıları eşikten küçükse yumuşatır (alan ağırlıklı).
        void End(float angle)
        {
            float cos = Mathf.Cos(angle * Mathf.Deg2Rad);
            weld.Clear();
            for (int i = mark; i < v.Count; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] * 5000f);
                if (!weld.TryGetValue(k, out var l)) weld[k] = l = new List<int>(6);
                l.Add(i);
            }
            var res = new Vector3[v.Count - mark];
            foreach (var l in weld.Values)
                foreach (int i in l)
                {
                    var ni = Unit(n[i]); var sum = Vector3.zero;
                    foreach (int j in l) if (Vector3.Dot(ni, Unit(n[j])) >= cos) sum += n[j];
                    res[i - mark] = Unit(sum);
                }
            for (int i = 0; i < res.Length; i++) n[mark + i] = res[i];
        }

        // Vector3.normalized çok küçük vektörlerde sıfır döndürür; minik üçgenler için kendi sürümümüz.
        static Vector3 Unit(Vector3 a) { float m = Mathf.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z); return m > 1e-12f ? a / m : Vector3.up; }

        // ---------- parçalar ----------

        public void Box(Vector3 c, Vector3 size, Pal p, float bevel = .015f)
        {
            Begin();
            var h = size * .5f;
            float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * .95f);
            Vector3 Px(int x, int y, int z) => c + new Vector3(x * h.x, y * (h.y - b), z * (h.z - b));
            Vector3 Py(int x, int y, int z) => c + new Vector3(x * (h.x - b), y * h.y, z * (h.z - b));
            Vector3 Pz(int x, int y, int z) => c + new Vector3(x * (h.x - b), y * (h.y - b), z * h.z);
            for (int s = -1; s <= 1; s += 2)
            {
                Quad(Px(s, -1, -1), Px(s, 1, -1), Px(s, 1, 1), Px(s, -1, 1), p, new Vector3(s, 0, 0));
                Quad(Py(-1, s, -1), Py(1, s, -1), Py(1, s, 1), Py(-1, s, 1), p, new Vector3(0, s, 0));
                Quad(Pz(-1, -1, s), Pz(1, -1, s), Pz(1, 1, s), Pz(-1, 1, s), p, new Vector3(0, 0, s));
                for (int t = -1; t <= 1; t += 2)
                {
                    Quad(Px(s, t, -1), Px(s, t, 1), Py(s, t, 1), Py(s, t, -1), p, new Vector3(s, t, 0));
                    Quad(Px(s, -1, t), Px(s, 1, t), Pz(s, 1, t), Pz(s, -1, t), p, new Vector3(s, 0, t));
                    Quad(Py(-1, s, t), Py(1, s, t), Pz(1, s, t), Pz(-1, s, t), p, new Vector3(0, s, t));
                    for (int u = -1; u <= 1; u += 2) Tri(Px(s, t, u), Py(s, t, u), Pz(s, t, u), p, new Vector3(s, t, u));
                }
            }
            End(50);
        }

        /// Profil (yarıçap, yükseklik) alt merkezden dışa, yukarı ve üst merkeze doğru verilir. Açı 0 = +z.
        public void Lathe(Vector2[] pr, int seg, Func<int, float, Pal> col, float sx = 1, float sz = 1, float smooth = 50)
        {
            Begin();
            Vector3 P(int i, float a) => new(pr[i].x * Mathf.Sin(a) * sx, pr[i].y, pr[i].x * Mathf.Cos(a) * sz);
            for (int i = 0; i < pr.Length - 1; i++)
                for (int j = 0; j < seg; j++)
                {
                    float a0 = j * 2 * Mathf.PI / seg, a1 = (j + 1) * 2 * Mathf.PI / seg, am = (a0 + a1) / 2;
                    float dr = pr[i + 1].x - pr[i].x, dy = pr[i + 1].y - pr[i].y;
                    var hint = new Vector3(Mathf.Sin(am) * dy, -dr, Mathf.Cos(am) * dy);
                    Quad(P(i, a0), P(i + 1, a0), P(i + 1, a1), P(i, a1), col(i, am), hint);
                }
            End(smooth);
        }
        public void Lathe(Vector2[] pr, int seg, Pal p, float sx = 1, float sz = 1, float smooth = 50) => Lathe(pr, seg, (_, _) => p, sx, sz, smooth);

        public void Cylinder(Vector3 bottom, float r, float h, Pal p, int seg = 16, float bevel = .01f)
        {
            Push(bottom);
            float b = Mathf.Min(bevel, Mathf.Min(r, h * .5f) * .9f);
            Lathe(new[] { new Vector2(0, 0), new(r - b, 0), new(r, b), new(r, h - b), new(r - b, h), new(0, h) }, seg, p);
            Pop();
        }

        public void Ellipsoid(Vector3 c, Vector3 r, Pal p, int seg = 18, int rings = 12) => Ellipsoid(c, r, (_, _) => p, null, seg, rings);

        /// yaw: 0 = +z (yüz yönü), pitch: -90 alt, +90 üst (derece). radius null ise 1.
        public void Ellipsoid(Vector3 c, Vector3 r, Func<float, float, Pal> col, Func<float, float, float> radius, int seg = 18, int rings = 12, float smooth = 180)
        {
            Begin();
            Vector3 P(int i, int j)
            {
                float pitch = -90 + 180f * i / rings, yaw = -180 + 360f * j / seg;
                float k = radius?.Invoke(yaw, pitch) ?? 1, a = pitch * Mathf.Deg2Rad, b = yaw * Mathf.Deg2Rad;
                return c + new Vector3(Mathf.Cos(a) * Mathf.Sin(b) * r.x, Mathf.Sin(a) * r.y, Mathf.Cos(a) * Mathf.Cos(b) * r.z) * k;
            }
            for (int i = 0; i < rings; i++)
                for (int j = 0; j < seg; j++)
                {
                    float pitch = -90 + 180f * (i + .5f) / rings, yaw = -180 + 360f * (j + .5f) / seg;
                    float a = pitch * Mathf.Deg2Rad, b = yaw * Mathf.Deg2Rad;
                    var hint = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Sin(a), Mathf.Cos(a) * Mathf.Cos(b));
                    int j1 = (j + 1) % seg;
                    Quad(P(i, j), P(i + 1, j), P(i + 1, j1), P(i, j1), col(yaw, pitch), hint);
                }
            End(smooth);
        }

        static Vector2[] Normals(Vector2[] o)
        {
            float area = 0; int c = o.Length;
            for (int i = 0; i < c; i++) { var a = o[i]; var b = o[(i + 1) % c]; area += a.x * b.y - b.x * a.y; }
            float s = area > 0 ? 1 : -1; var r = new Vector2[c];
            for (int i = 0; i < c; i++)
            {
                var d = (o[(i + 1) % c] - o[i]).normalized + (o[i] - o[(i + c - 1) % c]).normalized;
                r[i] = new Vector2(d.y, -d.x).normalized * s;
            }
            return r;
        }

        /// Kapalı bir dış hattı (x,z) verilen (dışa öteleme, y) profili boyunca yükseltir.
        public void Loft(Vector2[] o, Vector2[] pr, Func<int, Pal> col, bool capBottom = false, bool capTop = true, float smooth = 45)
        {
            Begin();
            var nn = Normals(o); int c = o.Length;
            Vector3 P(int i, int j) { var q = o[j] + nn[j] * pr[i].x; return new Vector3(q.x, pr[i].y, q.y); }
            for (int i = 0; i < pr.Length - 1; i++)
                for (int j = 0; j < c; j++)
                {
                    int k = (j + 1) % c; float dOff = pr[i + 1].x - pr[i].x, dy = pr[i + 1].y - pr[i].y;
                    var m = nn[j] + nn[k];
                    Quad(P(i, j), P(i + 1, j), P(i + 1, k), P(i, k), col(i), new Vector3(m.x * dy, -dOff * 2, m.y * dy));
                }
            void Cap(int i, Vector3 up, Pal p)
            {
                var ce = Vector3.zero; for (int j = 0; j < c; j++) ce += P(i, j); ce /= c;
                for (int j = 0; j < c; j++) Tri(ce, P(i, j), P(i, (j + 1) % c), p, up);
            }
            if (capBottom) Cap(0, Vector3.down, col(0));
            if (capTop) Cap(pr.Length - 1, Vector3.up, col(pr.Length - 1));
            End(smooth);
        }
        public void Loft(Vector2[] o, Vector2[] pr, Pal p, bool capBottom = false, bool capTop = true) => Loft(o, pr, _ => p, capBottom, capTop);

        /// Kenarı yumuşatılmış, tabanı düz levha.
        public void Slab(Vector2[] o, float y0, float y1, Pal p, float bevel = .015f, float inset = 0)
            => Loft(o, new[] { new Vector2(-inset - bevel, y0), new(-inset, y0 + bevel), new(-inset, y1 - bevel), new(-inset - bevel, y1) }, p, true);

        public void Tube(Vector3[] pts, float r, Pal p, int seg = 8, bool caps = true)
        {
            Begin();
            int c = pts.Length; var rings = new Vector3[c][]; var up = Vector3.up;
            for (int i = 0; i < c; i++)
            {
                var d = (pts[Mathf.Min(i + 1, c - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                if (Mathf.Abs(Vector3.Dot(d, up)) > .95f) up = Mathf.Abs(d.y) > .7f ? Vector3.forward : Vector3.up;
                var side = Vector3.Cross(d, up).normalized; var u2 = Vector3.Cross(side, d).normalized; up = u2;
                rings[i] = new Vector3[seg];
                for (int j = 0; j < seg; j++) { float a = j * 2 * Mathf.PI / seg; rings[i][j] = pts[i] + (side * Mathf.Cos(a) + u2 * Mathf.Sin(a)) * r; }
            }
            for (int i = 0; i < c - 1; i++)
                for (int j = 0; j < seg; j++)
                {
                    int k = (j + 1) % seg; var mid = (rings[i][j] + rings[i][k] + rings[i + 1][j] + rings[i + 1][k]) / 4;
                    Quad(rings[i][j], rings[i + 1][j], rings[i + 1][k], rings[i][k], p, mid - (pts[i] + pts[i + 1]) / 2);
                }
            if (caps)
                for (int j = 0; j < seg; j++)
                {
                    Tri(pts[0], rings[0][j], rings[0][(j + 1) % seg], p, pts[0] - pts[1]);
                    Tri(pts[c - 1], rings[c - 1][j], rings[c - 1][(j + 1) % seg], p, pts[c - 1] - pts[c - 2]);
                }
            End(60);
        }
        public void Rod(Vector3 a, Vector3 b, float r, Pal p, int seg = 8) => Tube(new[] { a, b }, r, p, seg);

        /// Dalgalı kumaş (perde): x boyunca kıvrımlı, iki yüzlü.
        public void Cloth(float x0, float x1, float yTop, Func<float, float> yBottom, float z, float amp, float foldWidth, Pal a, Pal b)
        {
            Begin();
            int seg = Mathf.Max(4, Mathf.RoundToInt((x1 - x0) / foldWidth) * 4), rows = 4;
            Vector3 P(int i, int r)
            {
                float t = i / (float)seg, x = Mathf.Lerp(x0, x1, t);
                return new Vector3(x, Mathf.Lerp(yTop, yBottom(t), r / (float)rows), z + Mathf.Sin(i * Mathf.PI / 2) * amp * (.6f + .4f * r / rows));
            }
            for (int i = 0; i < seg; i++)
                for (int r = 0; r < rows; r++)
                {
                    var c = (i / 2) % 2 == 0 ? a : b;
                    Quad(P(i, r), P(i + 1, r), P(i + 1, r + 1), P(i, r + 1), c, Vector3.back);
                }
            End(70);
            Begin();
            for (int i = 0; i < seg; i++) for (int r = 0; r < rows; r++) Quad(P(i, r), P(i + 1, r), P(i + 1, r + 1), P(i, r + 1), b, Vector3.forward);
            End(70);
        }

        /// Kavisli palmiye yaprağı, iki yüzlü.
        public void Leaf(Vector3 root, float yaw, float len, float width, float rise, float drop, Pal a, Pal b)
        {
            const int seg = 7; var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward; var side = Vector3.Cross(Vector3.up, dir);
            Vector3 Mid(float t) => root + dir * (len * t) + Vector3.up * (rise * Mathf.Sin(t * 2.2f) - drop * t * t);
            float W(float t) => width * Mathf.Sin(Mathf.Clamp01(t * .92f + .08f) * Mathf.PI) + .008f;
            foreach (var up in new[] { Vector3.up, Vector3.down })
            {
                Begin();
                for (int i = 0; i < seg; i++)
                {
                    float t0 = i / (float)seg, t1 = (i + 1f) / seg;
                    foreach (int s in new[] { -1, 1 })
                    {
                        Vector3 e0 = Mid(t0) + side * (s * W(t0)) + Vector3.down * W(t0) * .45f, e1 = Mid(t1) + side * (s * W(t1)) + Vector3.down * W(t1) * .45f;
                        Quad(Mid(t0), Mid(t1), e1, e0, s > 0 ? a : b, up);
                    }
                }
                End(35);
            }
        }

        /// Dokulu düz yüzey. right ve up tam boy vektörleridir.
        public void Print(string region, Vector3 c, Vector3 right, Vector3 up, Vector3 normal, Sub sub = Sub.Print, Rect? crop = null)
        {
            var old = S; S = sub; Begin();
            var r = PrintAtlas.Get(region);
            if (crop is { } k) r = new Rect(r.x + r.width * k.x, r.y + r.height * k.y, r.width * k.width, r.height * k.height);
            Vector3 a = c - right / 2 - up / 2, b = c + right / 2 - up / 2, d = c - right / 2 + up / 2, e = c + right / 2 + up / 2;
            Tri(a, d, e, new(r.xMin, r.yMin), new(r.xMin, r.yMax), new(r.xMax, r.yMax), normal);
            Tri(a, e, b, new(r.xMin, r.yMin), new(r.xMax, r.yMax), new(r.xMax, r.yMin), normal);
            End(1); S = old;
        }
        public void Decal(string region, float x, float y, float z, float w, float d, float yaw = 0)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Print(region, new Vector3(x, y, z), q * Vector3.right * w, q * Vector3.forward * d, Vector3.up);
        }

        public void GlassPane(Vector3 c, Vector3 right, Vector3 up)
        {
            var old = S; S = Sub.Glass; Begin(); var N = Vector3.Cross(right, up);
            Vector3 a = c - right / 2 - up / 2, b = c + right / 2 - up / 2, d = c - right / 2 + up / 2, e = c + right / 2 + up / 2;
            Quad(a, d, e, b, Pal.White, N); End(1); S = old;
        }

        /// Başka yerde hazırlanmış üçgenler (makine ekranı).
        public void Raw(List<Vector3> pts, List<Vector2> uvs, List<int> tris, Vector3 normal)
        {
            int o = v.Count; var N = M.MultiplyVector(normal).normalized;
            for (int i = 0; i < pts.Count; i++) { v.Add(M.MultiplyPoint3x4(pts[i])); n.Add(N); uv.Add(uvs[i]); }
            foreach (int i in tris) tri[(int)S].Add(o + i);
        }

        /// Blender'da kurulmuş model. colour: dosyadaki renk adının Palette rengi. Glow ile başlayanlar geceleri parlar.
        public void Model(ModelFile m, Func<string, Pal> colour, Func<int, bool> includeTriangle = null)
        {
            var own = new Dictionary<(int point, int slot), int>();
            var uvs = Array.ConvertAll(m.slots, s => Palette.UV(colour(s))); var subs = Array.ConvertAll(m.slots, s => s.StartsWith("Glow") ? Sub.Glow : s == "GlassClear" ? Sub.Glass : S);
            for (int i = 0; i < m.corners.Length; i++)
            {
                if (includeTriangle != null && i % 3 == 0 && !includeTriangle(i / 3)) { i += 2; continue; }
                int p = m.corners[i], c = m.colours[i / 3];
                if (!own.TryGetValue((p, c), out int at))
                {
                    own[(p, c)] = at = v.Count;
                    v.Add(M.MultiplyPoint3x4(m.points[p])); n.Add(M.MultiplyVector(m.normals[p]).normalized); uv.Add(uvs[c]);
                }
                tri[(int)subs[c]].Add(at);
            }
        }

        // ---------- dış hatlar ----------

        public static Vector2[] RoundRect(float w, float d, float r, int seg = 6)
        {
            r = Mathf.Min(r, Mathf.Min(w, d) / 2 - .001f); var l = new List<Vector2>();
            for (int q = 0; q < 4; q++)
            {
                float cx = (q == 0 || q == 3 ? 1 : -1) * (w / 2 - r), cy = (q < 2 ? 1 : -1) * (d / 2 - r);
                for (int i = 0; i <= seg; i++) { float a = (q * 90 + 90f * i / seg) * Mathf.Deg2Rad; l.Add(new Vector2(cx + Mathf.Cos(a) * r, cy + Mathf.Sin(a) * r)); }
            }
            return l.ToArray();
        }

        public static Vector2[] Circle(float r, int seg = 24)
        {
            var o = new Vector2[seg];
            for (int i = 0; i < seg; i++) { float a = i * 2 * Mathf.PI / seg; o[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }
            return o;
        }

        /// Blackjack masası: arkası (+z) düz, önü (-z) kavisli.
        public static Vector2[] DShape(float w, float back, float front, float r = .16f)
        {
            var l = new List<Vector2>(); float hx = w / 2;
            for (int i = 0; i <= 5; i++) { float a = 90f * i / 5 * Mathf.Deg2Rad; l.Add(new Vector2(hx - r + Mathf.Cos(a) * r, back - r + Mathf.Sin(a) * r)); }
            for (int i = 0; i <= 5; i++) { float a = (90 + 90f * i / 5) * Mathf.Deg2Rad; l.Add(new Vector2(-hx + r + Mathf.Cos(a) * r, back - r + Mathf.Sin(a) * r)); }
            for (int i = 0; i <= 24; i++)
            {
                float a = Mathf.PI + Mathf.PI * i / 24, c = Mathf.Cos(a), s = Mathf.Sin(a);
                l.Add(new Vector2(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .8f) * hx, -Mathf.Pow(Mathf.Abs(s), .8f) * front));
            }
            return l.ToArray();
        }

        // ---------- çıktı ----------

        public Mesh ToMesh(string name, out int[] usedSubs)
        {
            var used = new List<int>();
            for (int i = 0; i < Subs; i++) if (tri[i].Count > 0) used.Add(i);

            // Aynı (konum, normal, uv) değerine sahip vertex'leri tekilleştir (#1317)
            int count = v.Count;
            var remap = new int[count];
            var unique = new Dictionary<(Vector3, Vector3, Vector2), int>(count);
            var outV = new List<Vector3>(count);
            var outN = new List<Vector3>(count);
            var outUv = new List<Vector2>(count);
            for (int i = 0; i < count; i++)
            {
                var key = (v[i], n[i], uv[i]);
                if (!unique.TryGetValue(key, out int idx))
                {
                    idx = outV.Count;
                    unique[key] = idx;
                    outV.Add(v[i]); outN.Add(n[i]); outUv.Add(uv[i]);
                }
                remap[i] = idx;
            }

            var m = new Mesh { name = name, indexFormat = outV.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(outV); m.SetNormals(outN); m.SetUVs(0, outUv);
            m.subMeshCount = used.Count;
            for (int i = 0; i < used.Count; i++)
            {
                var src = tri[used[i]];
                var dst = new int[src.Count];
                for (int t = 0; t < src.Count; t++) dst[t] = remap[src[t]];
                m.SetTriangles(dst, i);
            }
            m.RecalculateBounds();
            usedSubs = used.ToArray();
            return m;
        }
    }
}
