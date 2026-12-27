using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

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
        sealed class CutData { public Vector3[] pos, nor; public Vector2[] uv; public BoneWeight[] hold; public int[] tri; public byte[] mask; }
        readonly Mesh[] faces = new Mesh[16]; // MoodFace x sol yumruk var/yok x sağ yumruk var/yok, ilk gerektiğinde kurulur
        readonly CutData[] cuts = new CutData[4];
        Vector3[] pos, nor; Vector2[] uv; BoneWeight[] hold; int[] tri; byte[] mask; byte[] hand, dom; int row; Matrix4x4[] bind; string name;

        static readonly Dictionary<string, PersonFigure> loaded = new();
        /// Bütün kişiler tek malzemeyi paylaşır: her kişinin renkleri ortak dokuda bir satırdır.
        static Material material; static Texture2D colours;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { loaded.Clear(); material = null; colours = null; PersonHand.Reset(); }

        public static PersonFigure Get(string who)
        {
            if (!material || !colours) { loaded.Clear(); MakeMaterial(); }
            if (loaded.TryGetValue(who, out var p)) return p;
            var file = Resources.Load<TextAsset>("Models/People/" + who);
            if (!file) { Debug.LogError("Kişi modeli yok: " + who); return null; }
            p = Read(file.bytes, who, loaded.Count % Colours);
            Resources.UnloadAsset(file);
            return loaded[who] = p;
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

        static PersonFigure Read(byte[] data, string name, int row)
        {
            using var r = new BinaryReader(new GZipStream(new MemoryStream(data), CompressionMode.Decompress));
            if (Encoding.ASCII.GetString(r.ReadBytes(4)) != "HEF2") throw new InvalidDataException("Kişi modeli değil: " + name);
            int b = r.ReadInt32(), n = r.ReadInt32(), t = r.ReadInt32();
            Vector3 V() => new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            var p = new PersonFigure { name = name, joints = new Vector3[b], tri = new int[t * 3], row = row };
            for (int i = 0; i < b; i++) p.joints[i] = V();
            Vector3 low = V(), size = (V() - low) / 65535f;
            var at = new Vector3[n]; var up = new Vector3[n]; var holds = new BoneWeight[n];
            for (int i = 0; i < n; i++) at[i] = low + Vector3.Scale(size, new Vector3(r.ReadUInt16(), r.ReadUInt16(), r.ReadUInt16()));
            for (int i = 0; i < n; i++) up[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()).normalized;
            var who = r.ReadBytes(n * 4); var much = r.ReadBytes(n * 4);
            for (int i = 0; i < n; i++)
            {
                int q = i * 4;
                holds[i] = new BoneWeight { boneIndex0 = who[q], boneIndex1 = who[q + 1], boneIndex2 = who[q + 2], boneIndex3 = who[q + 3], weight0 = much[q] / 255f, weight1 = much[q + 1] / 255f, weight2 = much[q + 2] / 255f, weight3 = much[q + 3] / 255f };
            }
            var corner = new int[t * 3];
            for (int i = 0; i < corner.Length; i++) corner[i] = r.ReadUInt16();
            var paint = r.ReadBytes(t); p.mask = r.ReadBytes(t);
            var px = new Color32[Colours];
            for (int i = 0; i < Colours; i++) px[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), 255);
            colours.SetPixels32(0, row, Colours, 1, px); colours.Apply(false);

            // Rengi üçgen taşır: aynı nokta aynı renkte bir kere, başka renkte bir kere daha yazılır.
            var seen = new Dictionary<int, int>(n * 2); var from = new List<int>(n * 2); var spots = new List<Vector2>(n * 2);
            for (int i = 0; i < corner.Length; i++)
            {
                int c = paint[i / 3], key = corner[i] * Colours + c;
                if (!seen.TryGetValue(key, out int v)) { seen[key] = v = from.Count; from.Add(corner[i]); spots.Add(new Vector2((c + .5f) / Colours, (row + .5f) / Colours)); }
                p.tri[i] = v;
            }
            p.pos = new Vector3[from.Count]; p.nor = new Vector3[from.Count]; p.hold = new BoneWeight[from.Count]; p.uv = spots.ToArray();
            for (int i = 0; i < from.Count; i++) (p.pos[i], p.nor[i], p.hold[i]) = (at[from[i]], up[from[i]], holds[from[i]]);
            p.bind = new Matrix4x4[b];
            for (int i = 0; i < b; i++) p.bind[i] = Matrix4x4.TRS(p.joints[i], Rest(i), Vector3.one).inverse;
            p.MeasureHands(paint, px);
            return p;
        }

        /// İki elin bilek halkasını bulur: ağırlığı baskın eklem ElL/ElR olan ten üçgenlerini,
        /// ön kol eksenine (-y) dik, incelmenin en dar olduğu yerden keser.
        void MeasureHands(byte[] paint, Color32[] px)
        {
            int n = pos.Length; dom = new byte[n]; var vloc = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var w = hold[i]; int b0 = w.boneIndex0, b1 = w.boneIndex1, b2 = w.boneIndex2, b3 = w.boneIndex3;
                float w0 = w.weight0, w1 = w.weight1, w2 = w.weight2, w3 = w.weight3;
                int best = w0 >= w1 && w0 >= w2 && w0 >= w3 ? b0 : w1 >= w2 && w1 >= w3 ? b1 : w2 >= w3 ? b2 : b3;
                if (best == 5) { dom[i] = 5; vloc[i] = bind[5].MultiplyPoint3x4(pos[i]); }
                else if (best == 6) { dom[i] = 6; vloc[i] = bind[6].MultiplyPoint3x4(pos[i]); }
                else dom[i] = 255;
            }
            hand = new byte[mask.Length];
            MeasureSide(5, 1, paint, px, dom, vloc, out handL, out ringL);
            MeasureSide(6, 2, paint, px, dom, vloc, out handR, out ringR);
        }

        void MeasureSide(int bone, byte mark, byte[] paint, Color32[] px, byte[] vbone, Vector3[] vloc, out HandData info, out Vector3[] ring)
        {
            info = new HandData { axis = Vector3.down }; ring = new Vector3[0];
            float tipY = float.MaxValue;
            for (int i = 0; i < vbone.Length; i++) if (vbone[i] == bone && vloc[i].y < tipY) tipY = vloc[i].y;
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

        /// Kaşı ve ağzı ifadeye göre değişen ağ.
        public Mesh Face(MoodFace f) => Face(f, true, true);
        /// Sol ya da sağ yumruk yerine üretilen el çizilecekse o kol bilek düzleminden gerçekten kesilir:
        /// düzlemi kesen üçgenler bölünür, yalnız kol tarafı kalır; kenar düz bir halka olur.
        public Mesh Face(MoodFace f, bool leftFist, bool rightFist)
        {
            int flags = (leftFist ? 0 : 1) + (rightFist ? 0 : 2);
            int at = (int)f * 4 + flags;
            if (faces[at]) return faces[at];
            var shown = new List<int>(tri.Length + 64);
            Mesh m;
            if (flags == 0)
            {
                for (int i = 0; i < mask.Length; i++)
                    if ((mask[i] & 1 << (int)f) != 0) for (int k = 0; k < 3; k++) shown.Add(tri[i * 3 + k]);
                m = new Mesh { name = name, indexFormat = pos.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = pos, normals = nor, uv = uv, triangles = shown.ToArray(), boneWeights = hold, bindposes = bind };
            }
            else
            {
                var cd = Cut(flags);
                for (int i = 0; i < cd.mask.Length; i++)
                    if ((cd.mask[i] & 1 << (int)f) != 0) for (int k = 0; k < 3; k++) shown.Add(cd.tri[i * 3 + k]);
                m = new Mesh { name = name, indexFormat = cd.pos.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = cd.pos, normals = cd.nor, uv = cd.uv, triangles = shown.ToArray(), boneWeights = cd.hold, bindposes = bind };
            }
            m.RecalculateBounds();
            return faces[at] = m;
        }

        CutData Cut(int flags)
        {
            if (cuts[flags] != null) return cuts[flags];
            bool cutL = (flags & 1) != 0 && handL.ok, cutR = (flags & 2) != 0 && handR.ok;
            if (!cutL && !cutR) return cuts[flags] = new CutData { pos = pos, nor = nor, uv = uv, hold = hold, tri = tri, mask = mask };
            int n = pos.Length; var local = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                if (dom[i] == 5) local[i] = bind[5].MultiplyPoint3x4(pos[i]);
                else if (dom[i] == 6) local[i] = bind[6].MultiplyPoint3x4(pos[i]);
            }
            float planeL = handL.wrist.y, planeR = handR.wrist.y;
            var opos = new List<Vector3>(n); var onor = new List<Vector3>(n); var ouv = new List<Vector2>(n); var ohold = new List<BoneWeight>(n);
            var otri = new List<int>(tri.Length + 192); var omask = new List<byte>(mask.Length + 64);
            var remap = new int[n]; for (int i = 0; i < n; i++) remap[i] = -1;
            var edgeCut = new Dictionary<long, int>(512);
            int AddOrig(int v)
            {
                if (remap[v] >= 0) return remap[v];
                int id = opos.Count; opos.Add(pos[v]); onor.Add(nor[v]); ouv.Add(uv[v]); ohold.Add(hold[v]); remap[v] = id; return id;
            }
            int AddCut(int va, int vb, float da, float db)
            {
                float t = da / (da - db);
                int id = opos.Count;
                opos.Add(Vector3.Lerp(pos[va], pos[vb], t));
                var nn = Vector3.Lerp(nor[va], nor[vb], t);
                onor.Add(nn.sqrMagnitude > 1e-10f ? nn.normalized : nor[va]);
                ouv.Add(Vector2.Lerp(uv[va], uv[vb], t));
                ohold.Add(HoldMix(hold[va], hold[vb], t));
                return id;
            }
            for (int ti = 0; ti < mask.Length; ti++)
            {
                int a = tri[ti * 3], b = tri[ti * 3 + 1], c = tri[ti * 3 + 2];
                byte mark = hand[ti];
                bool useL = cutL && (mark & 1) != 0, useR = cutR && (mark & 2) != 0;
                if (!useL && !useR) { otri.Add(AddOrig(a)); otri.Add(AddOrig(b)); otri.Add(AddOrig(c)); omask.Add(mask[ti]); continue; }
                float plane = useL ? planeL : planeR;
                int v0 = a, v1 = b, v2 = c;
                float d0 = local[a].y - plane, d1 = local[b].y - plane, d2 = local[c].y - plane;
                int[] poly = new int[4]; int np = 0;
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
                for (int j = 1; j + 1 < np; j++) { otri.Add(poly[0]); otri.Add(poly[j]); otri.Add(poly[j + 1]); omask.Add(mask[ti]); }
            }
            return cuts[flags] = new CutData { pos = opos.ToArray(), nor = onor.ToArray(), uv = ouv.ToArray(), hold = ohold.ToArray(), tri = otri.ToArray(), mask = omask.ToArray() };
        }

        /// İki köşenin kemik ağırlıklarını doğrusal karıştırır; en fazla dört kemiği tutar.
        static BoneWeight HoldMix(BoneWeight a, BoneWeight b, float t)
        {
            int[] bi = new int[8]; float[] bw = new float[8]; int n = 0;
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
