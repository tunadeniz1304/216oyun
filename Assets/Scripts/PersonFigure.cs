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
        readonly Mesh[] faces = new Mesh[4]; // MoodFace sırasıyla, ilk gerektiğinde kurulur
        Vector3[] pos, nor; Vector2[] uv; BoneWeight[] hold; int[] tri; byte[] mask; Matrix4x4[] bind; string name;

        static readonly Dictionary<string, PersonFigure> loaded = new();
        /// Bütün kişiler tek malzemeyi paylaşır: her kişinin renkleri ortak dokuda bir satırdır.
        static Material material; static Texture2D colours;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { loaded.Clear(); material = null; colours = null; }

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
            var p = new PersonFigure { name = name, joints = new Vector3[b], tri = new int[t * 3] };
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
            return p;
        }

        /// Gövdenin o noktadaki ön yüzü (kalça eklemine göre).
        public float Front(float x, float y)
        {
            float most = 0; var at = joints[0] + new Vector3(x, y, 0);
            foreach (var p in pos) if (Mathf.Abs(p.x - at.x) < .025f && Mathf.Abs(p.y - at.y) < .025f) most = Mathf.Max(most, p.z - at.z);
            return most;
        }

        /// Kaşı ve ağzı ifadeye göre değişen ağ.
        public Mesh Face(MoodFace f)
        {
            if (faces[(int)f]) return faces[(int)f];
            var shown = new List<int>(tri.Length);
            for (int i = 0; i < mask.Length; i++) if ((mask[i] & 1 << (int)f) != 0) for (int k = 0; k < 3; k++) shown.Add(tri[i * 3 + k]);
            var m = new Mesh { name = name, indexFormat = pos.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = pos, normals = nor, uv = uv, triangles = shown.ToArray(), boneWeights = hold, bindposes = bind };
            m.RecalculateBounds();
            return faces[(int)f] = m;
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
