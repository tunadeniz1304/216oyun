using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

[assembly: InternalsVisibleTo("Casino.Editor")]
[assembly: InternalsVisibleTo("Casino.Tests")]

namespace Casino
{
    /// Blender'da hazır çizilmiş kişinin modeli (Resources/Models/People, sıkıştırılmış HEF2): noktalar, 256 renk, her noktanın
    /// bağlı olduğu eklemler ve yüz ifadeleri. Tek ağdır; PersonBody'nin eklemlerine yumuşak bağlanır, bütün hareketler ona da uyar.
    public class PersonFigure
    {
        /// Dosyadaki eklem sırası.
        public static readonly string[] Bones = { "Hips", "Torso", "Head", "ShL", "ShR", "ElL", "ElR", "LegL", "LegR", "KnL", "KnR" };
        /// Kolların modelde durduğu açı: oyunun boş duruşu (omuz 7, dirsek 10 derece) modelin çizildiği duruşa denk gelir.
        static readonly Quaternion ArmL = Quaternion.Euler(2, 0, -7), ArmR = Quaternion.Euler(2, 0, 7), Bent = Quaternion.Euler(-10, 0, 0);
        const int Colours = 256;

        public Vector3[] joints;
        /// Bir elin bilek halkası: merkez, eksen, halkanın yarı ölçüleri, ten rengi, yumruk boyu.
        internal struct HandData { public Vector3 wrist, axis; public float ringHalfX, ringHalfZ, fist; public int colour, triangles; public bool ok; }
        internal HandData handL, handR;
        /// Kesme düzleminin geçtiği yerler (bilek halkası noktaları, dirsek yerel uzayında).
        Vector3[] ringL, ringR;
        readonly Mesh[] faces = new Mesh[16]; // MoodFace x sol yumruk var/yok x sağ yumruk var/yok, ilk gerektiğinde kurulur
        Vector3[] pos, nor; Vector2[] uv; BoneWeight[] hold; int[] tri; byte[] mask; int row, bodyCount; Matrix4x4[] bind; string name;

        internal int[] marks;
        internal int sourceCount;

        static readonly Dictionary<string, PersonFigure> loaded = new();
        /// Bütün kişiler tek malzemeyi paylaşır: her kişinin renkleri ortak dokuda bir satırdır.
        static Material material; static Texture2D colours;
        static bool dirty;
        static int uploaded = -1;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            loaded.Clear(); material = null; colours = null; PersonHand.Reset();
            baked = null; dirty = false; uploaded = -1;
            Camera.onPreCull -= BeforeCamera;
            RenderPipelineManager.beginContextRendering -= BeforeContext;
            Camera.onPreCull += BeforeCamera;
            RenderPipelineManager.beginContextRendering += BeforeContext;
        }

        static void BeforeCamera(Camera _) => Upload();
        static void BeforeContext(ScriptableRenderContext _, List<Camera> cameras) => Upload();
        internal static bool UploadedThisFrame => Application.isPlaying && uploaded == Time.frameCount;
        internal static void Upload()
        {
            if (!dirty || !colours || UploadedThisFrame) return;
            colours.Apply(false); dirty = false; uploaded = Time.frameCount;
        }

        public static PersonFigure Get(string who)
        {
            if (!material || !colours) { loaded.Clear(); MakeMaterial(); }
            if (loaded.TryGetValue(who, out var p)) return p;
            var file = Resources.Load<TextAsset>("Models/People/" + PersonCast.FileOf(who));
            if (!file) { Debug.LogError("Kişi modeli yok: " + who); return null; }
            try { return loaded[who] = Read(file, loaded.Count % Colours, Baked, PersonCast.IsSailor(who)); }
            finally { Resources.UnloadAsset(file); }
        }

        static void MakeMaterial()
        {
            colours = new Texture2D(Colours, Colours, TextureFormat.RGBA32, false) { name = "People", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            material = new Material(Mats.Of(Sub.Palette)) { name = "People", mainTexture = colours };
            material.SetTexture("_BaseMap", colours); material.SetTexture("_MetallicGlossMap", null); material.DisableKeyword("_METALLICSPECGLOSSMAP");
            material.SetFloat("_Metallic", 0); material.SetFloat("_Smoothness", .3f);
        }

        /// Sokağın soluk malzemesinin kişilere giydirilmiş hâli.
        public static Material Outdoors(Material street)
        {
            var m = new Material(street) { name = "People outdoors", mainTexture = colours };
            m.SetTexture("_BaseMap", colours); m.SetTexture("_MetallicGlossMap", null); m.DisableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Metallic", 0);
            return m;
        }

        public static Quaternion Rest(int bone) => bone switch { 3 => ArmL, 4 => ArmR, 5 => ArmL * Bent, 6 => ArmR * Bent, _ => Quaternion.identity };

        // HEF2 geçici alanı ortak. Ağda yalnız renge göre ayrılmış noktalar kalır.
        static byte[] compressed, raw, paint, dom, hand;
        static Vector3[] vloc;
        static int[] first, next, keys;
        static readonly Color32[] px = new Color32[Colours];
        static void Fit<T>(ref T[] a, int count)
        {
            if (a == null || a.Length < count) a = new T[Mathf.NextPowerOfTwo(Math.Max(1, count))];
        }

        internal static PersonFigure Read(TextAsset file, int row, Dictionary<string, Hands> data, bool sailor = false)
        {
            string name = file.name;
            var bytes = file.GetData<byte>();
            Fit(ref compressed, bytes.Length);
            NativeArray<byte>.Copy(bytes, compressed, bytes.Length);
            using var gzip = new GZipStream(new MemoryStream(compressed, 0, bytes.Length, false), CompressionMode.Decompress);
            void Fill(int length)
            {
                Fit(ref raw, length);
                for (int i = 0; i < length;)
                {
                    int got = gzip.Read(raw, i, length - i);
                    if (got == 0) throw new EndOfStreamException(name);
                    i += got;
                }
            }
            Fill(16);
            if (BitConverter.ToInt32(raw, 0) != 0x32464548) throw new InvalidDataException("Kişi modeli değil: " + name);
            int b = BitConverter.ToInt32(raw, 4), n = BitConverter.ToInt32(raw, 8), t = BitConverter.ToInt32(raw, 12);
            Fill(checked(12 * b + 24 + 17 * n + 8 * t + Colours * 3));
            int offset = 0;
            float F() { offset += 4; return BitConverter.ToSingle(raw, offset - 4); }
            Vector3 V() => new(F(), F(), F());
            int U(int i) => raw[i] | raw[i + 1] << 8;
            var p = new PersonFigure { name = name, sourceCount = n, joints = new Vector3[b], tri = new int[t * 3], mask = new byte[t], row = row };
            for (int i = 0; i < b; i++) p.joints[i] = V();
            Vector3 low = V(), size = (V() - low) / 65535f;
            int normals = offset + 6 * n, bones = normals + 3 * n, weights = bones + 4 * n;
            int corners = weights + 4 * n, paints = corners + 6 * t, palette = paints + 2 * t;
            Array.Copy(raw, paints + t, p.mask, 0, t);
            for (int i = 0; i < Colours; i++, palette += 3) px[i] = new Color32(raw[palette], raw[palette + 1], raw[palette + 2], 255);
            if (sailor) Uniform(t, corners, paints, bones, offset, low.y, size.y);
            if (row >= 0)
            {
                colours.SetPixels32(0, row, Colours, 1, px);
                dirty = true;
                if (!Application.isPlaying) Upload();
            }

            // Önce gövde, sonra yalnız elin kullandığı noktalar. Keserken gövdenin indisleri değişmez.
            Fit(ref first, n); Fit(ref next, t * 3); Fit(ref keys, t * 3);
            void Build(int[] marked)
            {
                Array.Clear(first, 0, n);
                int count = 0, start = 0;
                void Index(int i)
                {
                    // Aynı noktanın renklerini kısa bir zincirde ara.
                    int v = U(corners + i * 2), key = v * Colours + raw[paints + i / 3];
                    int id = first[v];
                    while (id != 0 && keys[id - 1] != key) id = next[id - 1];
                    if (id == 0)
                    {
                        keys[count] = key; next[count] = first[v];
                        first[v] = id = ++count;
                    }
                    p.tri[i] = id - 1;
                }
                foreach (int mark in marked)
                {
                    int end = (mark >> 2) * 3;
                    for (int i = start; i < end; i++) Index(i);
                    start = end + 3;
                }
                for (int i = start; i < p.tri.Length; i++) Index(i);
                p.bodyCount = count;
                foreach (int mark in marked)
                {
                    int i = (mark >> 2) * 3;
                    Index(i); Index(i + 1); Index(i + 2);
                }
                p.pos ??= new Vector3[count]; p.nor ??= new Vector3[count]; p.hold ??= new BoneWeight[count]; p.uv ??= new Vector2[count];
                for (int i = 0; i < count; i++)
                {
                    int v = keys[i] / Colours, a = offset + v * 6, r = normals + v * 3, q = bones + v * 4, w = weights + v * 4;
                    p.pos[i] = low + Vector3.Scale(size, new Vector3(U(a), U(a + 2), U(a + 4)));
                    p.nor[i] = new Vector3((sbyte)raw[r], (sbyte)raw[r + 1], (sbyte)raw[r + 2]).normalized;
                    p.uv[i] = new Vector2((keys[i] % Colours + .5f) / Colours, (row + .5f) / Colours);
                    p.hold[i] = new BoneWeight { boneIndex0 = raw[q], boneIndex1 = raw[q + 1], boneIndex2 = raw[q + 2], boneIndex3 = raw[q + 3],
                        weight0 = raw[w] / 255f, weight1 = raw[w + 1] / 255f, weight2 = raw[w + 2] / 255f, weight3 = raw[w + 3] / 255f };
                }
            }
            p.bind = new Matrix4x4[b];
            for (int i = 0; i < b; i++) p.bind[i] = Matrix4x4.TRS(p.joints[i], Rest(i), Vector3.one).inverse;
            if (data != null && data.TryGetValue(name, out var h) && h.vertices == n && h.triangles == t)
            {
                p.handL = h.left; p.handR = h.right; p.ringL = h.l; p.ringR = h.r; p.marks = h.marks;
            }
            else
            {
                Fit(ref paint, t); Array.Copy(raw, paints, paint, 0, t);
                Build(Array.Empty<int>());
                p.MeasureHands(paint, px);
                if (row < 0) return p; // araç ve test yalnız ölçüleri okur
            }
            Build(p.marks);
            return p;
        }

        // ---------- tayfanın üniforması (#915) ----------
        static readonly Color32 Trousers = new(232, 226, 212, 255);
        /// Bu yüksekliğin altı ayakkabıdır.
        const float Shoes = .075f;
        /// Ceketin rengi laciverde, siyah pantolon beyaza döner. Kumarbazların ceketi mor, bordo ya da yeşildir; ten, saç ve siyahlar bu tonlara girmez.
        static void Uniform(int t, int corners, int paints, int bones, int points, float low, float step)
        {
            var dark = new bool[Colours]; var used = new bool[Colours];
            for (int i = 0; i < Colours; i++)
            {
                Color.RGBToHSV(px[i], out float h, out float s, out float v);
                dark[i] = v < .25f;
                if (s < .35f || v > .62f || h is > .02f and < .25f) continue;
                px[i] = Color.HSVToRGB(.605f, .66f, Mathf.Clamp(v * .8f, .2f, .46f));
            }
            for (int i = 0; i < t; i++) used[raw[paints + i]] = true;
            int white = Array.IndexOf(used, false);
            if (white < 0) return;
            px[white] = Trousers;
            for (int i = 0; i < t; i++)
            {
                int v = raw[corners + i * 6] | raw[corners + i * 6 + 1] << 8;
                int bone = raw[bones + v * 4], y = points + v * 6 + 2;
                if (dark[raw[paints + i]] && (bone is 0 or >= 7) && low + step * (raw[y] | raw[y + 1] << 8) > Shoes) raw[paints + i] = (byte)white;
            }
        }

        // PH01: işaretin alt iki biti el, kalanı üçgen sırası.
        internal sealed class Hands
        {
            public int vertices, triangles;
            public HandData left, right;
            public Vector3[] l, r;
            public int[] marks;
        }
        static Dictionary<string, Hands> baked;
        static Dictionary<string, Hands> Baked => baked ??= LoadHands();
        internal static void ForgetBake() => baked = null;
        internal static Dictionary<string, Hands> LoadHands()
        {
            var result = new Dictionary<string, Hands>();
            var file = Resources.Load<TextAsset>("Models/PeopleHands");
            if (!file) return result;
            try
            {
                using var reader = new BinaryReader(new MemoryStream(file.bytes));
                Vector3 V() => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                HandData Side(out Vector3[] ring)
                {
                    var h = new HandData { wrist = V(), axis = V(), ringHalfX = reader.ReadSingle(), ringHalfZ = reader.ReadSingle(),
                        fist = reader.ReadSingle(), colour = reader.ReadByte(), triangles = reader.ReadInt32(), ok = reader.ReadBoolean() };
                    ring = new Vector3[reader.ReadUInt16()];
                    for (int i = 0; i < ring.Length; i++) ring[i] = V();
                    return h;
                }
                if (reader.ReadInt32() != 0x31304850) return result;
                while (reader.BaseStream.Position < reader.BaseStream.Length)
                {
                    string key = reader.ReadString();
                    var h = new Hands { vertices = reader.ReadInt32(), triangles = reader.ReadInt32() };
                    h.left = Side(out h.l); h.right = Side(out h.r);
                    h.marks = new int[reader.ReadUInt16()];
                    for (int i = 0; i < h.marks.Length; i++) h.marks[i] = reader.ReadUInt16() << 2 | reader.ReadByte();
                    result[key] = h;
                }
            }
            catch (IOException) { result.Clear(); }
            finally { Resources.UnloadAsset(file); }
            return result;
        }

        internal int TriangleCount => mask.Length;
        internal byte Visibility(int i) => mask[i];
        internal static Texture2D Palette => colours;

        /// İki elin bilek halkasını bulur: ağırlığı baskın eklem ElL/ElR olan ten üçgenlerini,
        /// ön kol eksenine (-y) dik, incelmenin en dar olduğu yerden keser.
        internal void MeasureHands(byte[] paint, Color32[] px)
        {
            int n = pos.Length; Fit(ref dom, n); Fit(ref vloc, n);
            for (int i = 0; i < n; i++)
            {
                var w = hold[i]; int b0 = w.boneIndex0, b1 = w.boneIndex1, b2 = w.boneIndex2, b3 = w.boneIndex3;
                float w0 = w.weight0, w1 = w.weight1, w2 = w.weight2, w3 = w.weight3;
                int best = w0 >= w1 && w0 >= w2 && w0 >= w3 ? b0 : w1 >= w2 && w1 >= w3 ? b1 : w2 >= w3 ? b2 : b3;
                if (best == 5) { dom[i] = 5; vloc[i] = bind[5].MultiplyPoint3x4(pos[i]); }
                else if (best == 6) { dom[i] = 6; vloc[i] = bind[6].MultiplyPoint3x4(pos[i]); }
                else dom[i] = 255;
            }
            Fit(ref hand, mask.Length); Array.Clear(hand, 0, mask.Length);
            MeasureSide(5, 1, paint, px, dom, vloc, out handL, out ringL);
            MeasureSide(6, 2, paint, px, dom, vloc, out handR, out ringR);
            int count = 0;
            for (int i = 0; i < mask.Length; i++) if (hand[i] != 0) keys[count++] = i << 2 | hand[i];
            marks = new int[count]; Array.Copy(keys, marks, count);
        }

        void MeasureSide(int bone, byte mark, byte[] paint, Color32[] px, byte[] vbone, Vector3[] vloc, out HandData info, out Vector3[] ring)
        {
            info = new HandData { axis = Vector3.down }; ring = new Vector3[0];
            float tipY = float.MaxValue;
            for (int i = 0; i < pos.Length; i++) if (vbone[i] == bone && vloc[i].y < tipY) tipY = vloc[i].y;
            if (tipY == float.MaxValue) return;
            var armTris = new List<int>(2048);
            for (int ti = 0; ti < mask.Length; ti++)
                if (vbone[tri[ti * 3]] == bone && vbone[tri[ti * 3 + 1]] == bone && vbone[tri[ti * 3 + 2]] == bone) armTris.Add(ti);
            if (armTris.Count == 0) return;

            var hist = new int[256];
            for (int k = 0; k < armTris.Count; k++)
            {
                int ti = armTris[k]; int a = tri[ti * 3], b = tri[ti * 3 + 1], c = tri[ti * 3 + 2];
                if (Mathf.Max(vloc[a].y, Mathf.Max(vloc[b].y, vloc[c].y)) < tipY + .065f) hist[paint[ti]]++;
            }
            int main = 0; for (int c = 1; c < 256; c++) if (hist[c] > hist[main]) main = c;

            // bilek incelmenin en dar olduğu yükseklik
            var buf = new List<Vector2>(256);
            float lo = tipY + .050f, hi = tipY + .115f, bestY = tipY + .085f, bestR = float.MaxValue;
            for (int i = 0; i <= 65; i++)
            {
                float y = lo + (hi - lo) * i / 65f;
                if (CrossRadius(vloc, tri, armTris, y, buf, out float r) && r < bestR) { bestR = r; bestY = y; }
            }
            if (bestR == float.MaxValue) return;
            var ringBuf = new List<Vector3>(160); var rhist = new int[256];
            float wristY = bestY;
            if (SkinCross(vloc, paint, px, main, tri, armTris, wristY, ringBuf, null) == 0)
            {
                for (int k = 1; k <= 10; k++)
                {
                    float y = bestY + (k % 2 == 1 ? 1 : -1) * ((k + 1) / 2) * .002f;
                    if (SkinCross(vloc, paint, px, main, tri, armTris, y, ringBuf, null) > 0) { wristY = y; break; }
                }
            }
            if (SkinCross(vloc, paint, px, main, tri, armTris, wristY, ringBuf, rhist) == 0) return;
            ring = ringBuf.ToArray();
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            for (int i = 0; i < ring.Length; i++)
            {
                var p = ring[i]; if (p.x < minX) minX = p.x; if (p.x > maxX) maxX = p.x; if (p.z < minZ) minZ = p.z; if (p.z > maxZ) maxZ = p.z;
            }
            int ringColour = main; for (int c = 0; c < 256; c++) if (rhist[c] > rhist[ringColour]) ringColour = c;

            // kesilecek ten üçgenleri: elin tamamı + bilek düzlemini kesenler
            int handTris = 0;
            for (int k = 0; k < armTris.Count; k++)
            {
                int ti = armTris[k]; if (!SkinClose(px[paint[ti]], px[main])) continue;
                hand[ti] |= mark;
                int a = tri[ti * 3], b = tri[ti * 3 + 1], c = tri[ti * 3 + 2];
                if (Mathf.Max(vloc[a].y, Mathf.Max(vloc[b].y, vloc[c].y)) < wristY) handTris++;
            }
            info.wrist = new Vector3((minX + maxX) * .5f, wristY, (minZ + maxZ) * .5f);
            info.axis = Vector3.down;
            info.ringHalfX = Mathf.Max(.001f, (maxX - minX) * .5f);
            info.ringHalfZ = Mathf.Max(.001f, (maxZ - minZ) * .5f);
            info.fist = Mathf.Max(.02f, wristY - tipY);
            info.colour = ringColour; info.triangles = handTris; info.ok = true;
        }

        static bool CrossRadius(Vector3[] vloc, int[] tri, List<int> armTris, float y, List<Vector2> buf, out float radius)
        {
            buf.Clear(); radius = 0f;
            for (int k = 0; k < armTris.Count; k++)
            {
                int ti = armTris[k]; int a = tri[ti * 3], b = tri[ti * 3 + 1], c = tri[ti * 3 + 2];
                AddCross2(vloc, a, b, y, buf); AddCross2(vloc, b, c, y, buf); AddCross2(vloc, c, a, y, buf);
            }
            if (buf.Count == 0) return false;
            float cx = 0, cz = 0; for (int i = 0; i < buf.Count; i++) { cx += buf[i].x; cz += buf[i].y; }
            cx /= buf.Count; cz /= buf.Count;
            float sum = 0; for (int i = 0; i < buf.Count; i++) sum += Mathf.Sqrt((buf[i].x - cx) * (buf[i].x - cx) + (buf[i].y - cz) * (buf[i].y - cz));
            radius = sum / buf.Count; return true;
        }

        static void AddCross2(Vector3[] vloc, int a, int b, float y, List<Vector2> buf)
        {
            float ya = vloc[a].y - y, yb = vloc[b].y - y;
            if (ya * yb >= 0f) return;
            float t = ya / (ya - yb);
            buf.Add(new Vector2(Mathf.Lerp(vloc[a].x, vloc[b].x, t), Mathf.Lerp(vloc[a].z, vloc[b].z, t)));
        }

        static int SkinCross(Vector3[] vloc, byte[] paint, Color32[] px, int main, int[] tri, List<int> armTris, float y, List<Vector3> buf, int[] hist)
        {
            buf.Clear(); if (hist != null) for (int c = 0; c < 256; c++) hist[c] = 0;
            int n = 0;
            for (int k = 0; k < armTris.Count; k++)
            {
                int ti = armTris[k]; if (!SkinClose(px[paint[ti]], px[main])) continue;
                int a = tri[ti * 3], b = tri[ti * 3 + 1], c = tri[ti * 3 + 2];
                bool hit = AddCross3(vloc, a, b, y, buf); hit |= AddCross3(vloc, b, c, y, buf); hit |= AddCross3(vloc, c, a, y, buf);
                if (hit) { n++; if (hist != null) hist[paint[ti]]++; }
            }
            return n;
        }

        static bool AddCross3(Vector3[] vloc, int a, int b, float y, List<Vector3> buf)
        {
            float ya = vloc[a].y - y, yb = vloc[b].y - y;
            if (ya * yb >= 0f) return false;
            float t = ya / (ya - yb);
            buf.Add(new Vector3(Mathf.Lerp(vloc[a].x, vloc[b].x, t), y, Mathf.Lerp(vloc[a].z, vloc[b].z, t)));
            return true;
        }

        static bool SkinClose(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) <= 28 && Mathf.Abs(a.g - b.g) <= 28 && Mathf.Abs(a.b - b.b) <= 28;

        internal HandData Hand(bool right) => right ? handR : handL;
        /// O eldeki yumruk üçgeni sayısı (testler).
        public int HandTriangles(bool right) => Hand(right).triangles;
        /// Bilek kesim halkasının noktaları, dirsek yerel uzayında (testler).
        public Vector3[] HandRing(bool right) => right ? ringR : ringL;
        /// Ön kol ekseni, dirsek yerel uzayında.
        public Vector3 HandAxis(bool right) => Hand(right).axis;
        /// Bilekten el ucuna yumruğun boyu (dirsek yerel uzayında, metre).
        public float FistLength(bool right) => Hand(right).ok ? Hand(right).fist : .07f;
        /// Üretilen elin bu kişideki ten rengi: People dokusunun satırı ve halkanın rengi.
        internal Vector2 HandUV(bool right)
        {
            var h = Hand(right); int c = h.colour;
            if (!h.ok && Hand(!right).ok) c = Hand(!right).colour;
            return new Vector2((c + .5f) / Colours, (row + .5f) / Colours);
        }

        /// Gövdenin o noktadaki ön yüzü (kalça eklemine göre).
        public float Front(float x, float y)
        {
            float most = 0; var at = joints[0] + new Vector3(x, y, 0);
            foreach (var p in pos) if (Mathf.Abs(p.x - at.x) < .025f && Mathf.Abs(p.y - at.y) < .025f) most = Mathf.Max(most, p.z - at.z);
            return most;
        }

        (Vector3 at, Vector3 size)? hat;
        /// Berenin yeri ve ölçüsü (#918): alnın üstü, kişinin kendi saçına göre. Başın eklemine göredir.
        public (Vector3 at, Vector3 size) HatFit()
        {
            if (hat is { } known) return known;
            var j = joints[2];
            float top = j.y;
            foreach (var p in pos) if (Mathf.Abs(p.x - j.x) < .3f) top = Mathf.Max(top, p.y);
            float line = j.y + (top - j.y) * .6f, wide = 0, front = 0, back = 0;
            foreach (var p in pos)
            {
                if (p.y < line || Mathf.Abs(p.x - j.x) > .3f) continue;
                wide = Mathf.Max(wide, Mathf.Abs(p.x - j.x)); front = Mathf.Max(front, p.z - j.z); back = Mathf.Min(back, p.z - j.z);
            }
            float deep = Mathf.Min((front - back) / 2, wide * 1.2f); // at kuyruğu bereyi uzatmaz
            float high = Mathf.Min(top - line, wide * 1.1f);         // topuz da
            hat = (new Vector3(0, line - j.y, front - deep), new Vector3(wide * 1.12f, high * 1.16f, deep * 1.12f));
            return hat.Value;
        }

        /// Kaşı ve ağzı ifadeye göre değişen ağ.
        public Mesh Face(MoodFace f) => Face(f, true, true);
        /// Sol ya da sağ yumruk yerine üretilen el çizilecekse o kol bilek düzleminden gerçekten kesilir:
        /// düzlemi kesen üçgenler bölünür, yalnız kol tarafı kalır; kenar düz bir halka olur.
        public Mesh Face(MoodFace f, bool leftFist, bool rightFist)
        {
            int flags = (leftFist ? 0 : 1) + (rightFist ? 0 : 2);
            int at = (int)f * 4 + flags;
            if (faces[at]) return faces[at];
            int triangles = mask.Length;
            var weights = flags == 0 ? hold : Cut(flags, out triangles);
            var visibility = flags == 0 ? mask : omask;
            var indices = flags == 0 ? tri : otri;
            Fit(ref shown, indices.Length);
            int count = 0, bit = 1 << (int)f;
            for (int i = 0; i < triangles; i++)
            {
                if ((visibility[i] & bit) == 0) continue;
                int j = 3 * i;
                shown[count++] = indices[j]; shown[count++] = indices[j + 1]; shown[count++] = indices[j + 2];
            }
            int n = weights.Length;
            var m = new Mesh { name = name, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(flags == 0 ? pos : cutPos, 0, n);
            m.SetNormals(flags == 0 ? nor : cutNor, 0, n);
            m.SetUVs(0, flags == 0 ? uv : cutUV, 0, n);
            m.boneWeights = weights; m.bindposes = bind;
            m.SetTriangles(shown, 0, count, 0);
            return faces[at] = m;
        }

        // Mesh dizileri kopyalar. Kişide yalnız bitmiş yüzler kalır.
        static Vector3[] cutPos, cutNor;
        static Vector2[] cutUV;
        static int[] shown, otri, remap;
        static byte[] omask;
        static readonly int[] poly = new int[4], bi = new int[8];
        static readonly float[] bw = new float[8];
        static readonly Dictionary<long, int> edgeCut = new(512);
        static readonly List<Vector3> opos = new(), onor = new();
        static readonly List<Vector2> ouv = new();
        static readonly List<BoneWeight> ohold = new();

        BoneWeight[] Cut(int flags, out int triangles)
        {
            int written = 0, start = 0;
            Fit(ref remap, pos.Length);
            Array.Clear(remap, bodyCount, pos.Length - bodyCount);
            Fit(ref otri, tri.Length + 3 * marks.Length); Fit(ref omask, mask.Length + marks.Length);
            edgeCut.Clear(); opos.Clear(); onor.Clear(); ouv.Clear(); ohold.Clear();
            void CopyTo(int end)
            {
                int length = end - start;
                if (length == 0) return;
                Array.Copy(tri, start * 3, otri, written * 3, length * 3);
                Array.Copy(mask, start, omask, written, length);
                written += length;
            }
            int AddOrig(int v)
            {
                if (v < bodyCount) return v;
                if (remap[v] != 0) return remap[v] - 1;
                int id = bodyCount + opos.Count;
                remap[v] = id + 1;
                opos.Add(pos[v]); onor.Add(nor[v]); ouv.Add(uv[v]); ohold.Add(hold[v]);
                return id;
            }
            int AddCut(int va, int vb, float da, float db)
            {
                float t = da / (da - db);
                int id = bodyCount + opos.Count;
                opos.Add(Vector3.Lerp(pos[va], pos[vb], t));
                var nn = Vector3.Lerp(nor[va], nor[vb], t);
                onor.Add(nn.sqrMagnitude > 1e-10f ? nn.normalized : nor[va]);
                ouv.Add(Vector2.Lerp(uv[va], uv[vb], t));
                ohold.Add(HoldMix(hold[va], hold[vb], t));
                return id;
            }
            foreach (int mark in marks)
            {
                int ti = mark >> 2;
                CopyTo(ti); start = ti + 1;
                if ((mark & flags) == 0)
                {
                    for (int j = 0; j < 3; j++) otri[written * 3 + j] = AddOrig(tri[ti * 3 + j]);
                    omask[written++] = mask[ti];
                    continue;
                }
                bool left = (mark & 1) != 0;
                var matrix = bind[left ? 5 : 6];
                float plane = (left ? handL : handR).wrist.y;
                int v0 = tri[ti * 3], v1 = tri[ti * 3 + 1], v2 = tri[ti * 3 + 2];
                float d0 = matrix.MultiplyPoint3x4(pos[v0]).y - plane;
                float d1 = matrix.MultiplyPoint3x4(pos[v1]).y - plane;
                float d2 = matrix.MultiplyPoint3x4(pos[v2]).y - plane;
                if (d0 < 0 && d1 < 0 && d2 < 0) continue;
                int np = 0;
                for (int k = 0; k < 3; k++)
                {
                    int cur, nxt; float dc, dn;
                    if (k == 0) { cur = v0; nxt = v1; dc = d0; dn = d1; }
                    else if (k == 1) { cur = v1; nxt = v2; dc = d1; dn = d2; }
                    else { cur = v2; nxt = v0; dc = d2; dn = d0; }
                    bool inC = dc >= 0f, inN = dn >= 0f;
                    if (inC) poly[np++] = AddOrig(cur);
                    if (inC != inN && dc != 0f && dn != 0f)
                    {
                        long key = cur < nxt ? ((long)cur << 32) | (uint)nxt : ((long)nxt << 32) | (uint)cur;
                        if (!edgeCut.TryGetValue(key, out int ni)) { ni = AddCut(cur, nxt, dc, dn); edgeCut[key] = ni; }
                        if (np < 4) poly[np++] = ni;
                    }
                }
                for (int j = 1; j + 1 < np; j++)
                {
                    otri[written * 3] = poly[0]; otri[written * 3 + 1] = poly[j]; otri[written * 3 + 2] = poly[j + 1];
                    omask[written++] = mask[ti];
                }
            }
            CopyTo(mask.Length);

            int total = bodyCount + opos.Count;
            Fit(ref cutPos, total); Fit(ref cutNor, total); Fit(ref cutUV, total);
            var weights = new BoneWeight[total]; // boneWeights tam uzunluk ister
            Array.Copy(pos, cutPos, bodyCount); Array.Copy(nor, cutNor, bodyCount);
            Array.Copy(uv, cutUV, bodyCount); Array.Copy(hold, weights, bodyCount);
            opos.CopyTo(cutPos, bodyCount); onor.CopyTo(cutNor, bodyCount);
            ouv.CopyTo(cutUV, bodyCount); ohold.CopyTo(weights, bodyCount);
            triangles = written;
            return weights;
        }

        /// İki köşenin kemik ağırlıklarını doğrusal karıştırır; en fazla dört kemiği tutar.
        static BoneWeight HoldMix(BoneWeight a, BoneWeight b, float t)
        {
            int n = 0;
            void Put(int bone, float w)
            {
                if (w <= 1e-6f) return;
                for (int i = 0; i < n; i++) if (bi[i] == bone) { bw[i] += w; return; }
                bi[n] = bone; bw[n] = w; n++;
            }
            float u = 1f - t;
            Put(a.boneIndex0, a.weight0 * u); Put(a.boneIndex1, a.weight1 * u); Put(a.boneIndex2, a.weight2 * u); Put(a.boneIndex3, a.weight3 * u);
            Put(b.boneIndex0, b.weight0 * t); Put(b.boneIndex1, b.weight1 * t); Put(b.boneIndex2, b.weight2 * t); Put(b.boneIndex3, b.weight3 * t);
            for (int i = 0; i < n; i++) for (int j = i + 1; j < n; j++) if (bw[j] > bw[i]) { (bw[i], bw[j]) = (bw[j], bw[i]); (bi[i], bi[j]) = (bi[j], bi[i]); }
            int m = Mathf.Min(4, n); float sum = 0; for (int i = 0; i < m; i++) sum += bw[i];
            if (sum <= 1e-8f) return a;
            var r = new BoneWeight();
            if (m > 0) { r.boneIndex0 = bi[0]; r.weight0 = bw[0] / sum; }
            if (m > 1) { r.boneIndex1 = bi[1]; r.weight1 = bw[1] / sum; }
            if (m > 2) { r.boneIndex2 = bi[2]; r.weight2 = bw[2] / sum; }
            if (m > 3) { r.boneIndex3 = bi[3]; r.weight3 = bw[3] / sum; }
            return r;
        }

        /// Eklemleri modelin ölçüsüne getirir ve ağı onlara bağlar.
        public SkinnedMeshRenderer Wear(Transform rig, Transform[] bones, int[] parent)
        {
            for (int i = 0; i < bones.Length; i++)
                if (parent[i] >= 0) bones[i].localPosition = Quaternion.Inverse(Rest(parent[i])) * (joints[i] - joints[parent[i]]);
            var g = new GameObject("Figure"); g.transform.SetParent(rig, false);
            var s = g.AddComponent<SkinnedMeshRenderer>();
            s.sharedMesh = Face(MoodFace.Neutral); s.sharedMaterial = material; s.bones = bones; s.rootBone = bones[0];
            s.localBounds = new Bounds(new Vector3(0, .2f, 0), new Vector3(1.6f, 1.8f, 1.6f));
            s.lightProbeUsage = LightProbeUsage.Off; s.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return s;
        }
    }
}
