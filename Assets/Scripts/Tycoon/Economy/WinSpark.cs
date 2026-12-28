using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Kısa efektin çeşidi: büyük kazanç, sevinen misafir, toplanan çöp, tamir, yeni eşya, eğitim, yeni oda.
    public enum Spark { Win, Star, Clean, Repair, Buy, Level, Room }

    /// Salonda kısa süre uçan parçalar ve altlarındaki ışık (#509, #694). Büyük kazançta altınlar fışkırıp düşer, masanın ışığını WinGlow yakar (#819); öbür işlerin parçası, hareketi ve rengi ayrıdır.
    /// Hepsi tek havuzdadır: ekranda aynı anda en çok Limit parça uçar, fazlası yalnız ışığını gösterir.
    /// Bittikçe yeniden kullanılır; ışık kaynağı ve gölge yoktur, dolu salonu yavaşlatmaz.
    public class WinSpark : MonoBehaviour
    {
        public const float Seconds = 1.6f;
        /// Ekranda aynı anda uçan en çok parça. Few: Ayarlar'da Fewer effects açıkken.
        public const int Most = 10, Few = 4;
        public static int Limit => Effects.Fewer ? Few : Most;

        /// up: ilk hız, pull: yere çeken, far: yana yayılma. glow: ışığın opaklığı.
        class Look { public int pieces; public float seconds = 1.1f, up, pull, far, glow = .1f; public Color light; }
        static readonly Dictionary<Spark, Look> looks = new()
        {
            [Spark.Win] = new() { pieces = 10, seconds = Seconds, up = 3.3f, pull = 3.3f, far = .45f, glow = 0, light = new Color(1, .72f, .24f) },
            [Spark.Star] = new() { pieces = 3, up = .9f, pull = .3f, far = .3f, glow = 0, light = new Color(1, .85f, .4f) },
            [Spark.Clean] = new() { pieces = 5, seconds = .9f, up = .7f, pull = .4f, far = .7f, light = new Color(.55f, .85f, 1) },
            [Spark.Repair] = new() { pieces = 6, seconds = .8f, up = 2.2f, pull = 3.2f, far = .8f, light = new Color(1, .6f, .25f) },
            [Spark.Buy] = new() { pieces = 4, seconds = .8f, up = 1.1f, pull = 1.4f, far = .6f, light = new Color(1, .95f, .8f) },
            [Spark.Level] = new() { pieces = 5, seconds = 1.3f, up = 1.2f, pull = .4f, far = .7f, light = new Color(.5f, 1, .6f) },
            [Spark.Room] = new() { pieces = 8, seconds = 1.5f, up = 2, pull = 1.3f, far = 1, glow = .13f, light = new Color(1, .9f, .6f) },
        };

        /// Büyük kazancın kademesine göre altın sayısı; rekorun altınları daha yükseğe uçar.
        static readonly int[] Coins = { 4, 7, Most }; const float RecordLift = 1.3f;
        /// Işık iç içe dairelerdir: ortası parlak, kenarı yumuşak kalır.
        const int Rings = 5; const float Wide = .62f;
        static readonly int Col = Shader.PropertyToID("_BaseColor");

        static readonly List<WinSpark> pool = new();
        static readonly Dictionary<Pal, (Mesh mesh, int[] subs)> meshes = new();
        static Mesh disc;

        Spark kind; Look look; int count;
        Transform[] parts; Vector3[] push, spin;
        readonly MeshRenderer[] light = new MeshRenderer[Rings];
        MaterialPropertyBlock paint; float t = float.MaxValue, wide = 1, lift = 1; int most;

        public bool On => look != null && t < look.seconds;
        /// Şu an kaç masada büyük kazanç parlıyor?
        public static int Shown => Running(Spark.Win);
        public static int Running(Spark kind) { int n = 0; foreach (var s in pool) if (s && s.On && s.kind == kind) n++; return n; }
        /// Şu an havada olan bütün parçalar.
        public static int Flying { get { int n = 0; foreach (var s in pool) if (s && s.On) n += s.count; return n; } }

        /// wide: ışığın genişliği, 1 masa.
        public static WinSpark Show(Vector3 at, float wide = 1) => Show(Spark.Win, at, wide);
        public static WinSpark Show(Vector3 at, WinTier tier) => Show(Spark.Win, at, 1, Coins[(int)tier], tier == WinTier.Record ? RecordLift : 1);
        public static WinSpark Show(Spark kind, Vector3 at, float wide = 1, int most = Most, float lift = 1)
        {
            pool.RemoveAll(s => !s);
            var free = pool.Find(s => !s.On && s.kind == kind);
            if (!free) { free = new GameObject("Spark" + kind).AddComponent<WinSpark>(); free.Build(kind); pool.Add(free); if (World.I) free.transform.SetParent(World.I.transform, false); }
            (free.wide, free.most, free.lift) = (wide, most, lift); free.Begin(at);
            return free;
        }
        public static void HideAll() { WinGlow.Hide(); foreach (var s in pool) if (s) { s.t = float.MaxValue; s.gameObject.SetActive(false); } }

        // ---------- modeller ----------
        static (Mesh, int[]) Piece(Spark kind)
        {
            var p = kind switch { Spark.Win => Pal.GoldDark, Spark.Star or Spark.Room => Pal.GlowWarm, Spark.Clean => Pal.GlowBlue, Spark.Repair => Pal.Orange, Spark.Level => Pal.GlowGreen, _ => Pal.GlowWhite };
            if (meshes.TryGetValue(p, out var made) && made.mesh) return made;
            var k = new MeshKit { S = Sub.Glow };
            if (kind == Spark.Win) k.Cylinder(Vector3.down * .009f, .055f, .018f, p, 14, .004f);
            else if (kind == Spark.Repair) k.Box(Vector3.zero, new Vector3(.02f, .07f, .02f), p, .004f);
            else if (kind is Spark.Clean or Spark.Buy) k.Ellipsoid(Vector3.zero, Vector3.one * .035f, p, 8, 6);
            else k.Slab(StarShape(.075f), -.012f, .012f, p, .004f);
            var mesh = k.ToMesh("Spark" + kind, out var subs);
            return meshes[p] = (mesh, subs);
        }
        /// Beş köşeli yıldız, yatay; saat yönünün tersine.
        static Vector2[] StarShape(float r)
        {
            var o = new Vector2[10];
            for (int i = 0; i < o.Length; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5; o[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? r : r * .45f); }
            return o;
        }

        void Build(Spark kind)
        {
            (this.kind, look) = (kind, looks[kind]);
            var (mesh, subs) = Piece(kind);
            paint = new MaterialPropertyBlock();
            (parts, push, spin) = (new Transform[look.pieces], new Vector3[look.pieces], new Vector3[look.pieces]);
            for (int i = 0; i < parts.Length; i++) parts[i] = Mats.Spawn("Piece", mesh, subs, transform, default, false).transform;
            for (int i = 0; i < light.Length; i++)
            {
                var g = new GameObject("Light"); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.up * (.02f + i * .004f);
                g.AddComponent<MeshFilter>().sharedMesh = Flat;
                light[i] = g.AddComponent<MeshRenderer>(); light[i].sharedMaterial = Mats.Overlay; light[i].receiveShadows = false;
                light[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                g.SetActive(look.glow > 0);
            }
        }
        /// Yatay daire, yarıçapı 1.
        static Mesh Disc()
        {
            const int n = 40; var v = new Vector3[n + 1]; var tri = new int[n * 3];
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n; v[i + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                (tri[i * 3], tri[i * 3 + 1], tri[i * 3 + 2]) = (0, (i + 1) % n + 1, i + 1);
            }
            var m = new Mesh { name = "WinLight", vertices = v, triangles = tri }; m.RecalculateBounds(); return m;
        }
        /// Aynı daire, sıcak masanın altına (Effects).
        public static Mesh Flat => disc ? disc : disc = Disc();

        // ---------- hareket ----------
        void Begin(Vector3 at)
        {
            t = float.MaxValue; // kendi eski parçaları sayılmasın
            count = Mathf.Clamp(Limit - Flying, 0, Mathf.Min(most, parts.Length));
            transform.position = at; t = 0; gameObject.SetActive(true);
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].gameObject.SetActive(i < count);
                float a = (i + Random.value * .7f) * Mathf.PI * 2 / Mathf.Max(1, count), far = look.far * Random.Range(.5f, 1.4f);
                push[i] = new Vector3(Mathf.Cos(a) * far, look.up * lift * Random.Range(.76f, 1.24f), Mathf.Sin(a) * far);
                spin[i] = new Vector3(Random.Range(300, 700), Random.Range(0, 360), Random.Range(-200, 200));
            }
            Place();
        }

        void Update() => Step(TableLook.Dt);
        /// Zamanı oyunla akar: 3x hızda hızlanır, duraklatınca havada kalır. Kamera masaya inmişken gece durur, altınlar durmaz (#832).
        public void Step(float dt)
        {
            if (!On || dt <= 0) return;
            t += dt;
            if (!On) { gameObject.SetActive(false); return; }
            Place();
        }

        void Place()
        {
            float end = Mathf.Clamp01((look.seconds - t) / .3f);
            bool star = kind is Spark.Star or Spark.Level or Spark.Room; // yıldızın yüzü hep ekrana bakar, yoksa çizgi gibi görünür
            var facing = star && IsoCamera.I ? IsoCamera.I.transform.rotation * Quaternion.Euler(-90, 0, 0) : Quaternion.identity;
            for (int i = 0; i < count; i++)
            {
                float y = push[i].y * t - look.pull * t * t; // çıktığı yere dönünce kaybolur
                parts[i].localPosition = new Vector3(push[i].x * t, Mathf.Max(0, y), push[i].z * t);
                parts[i].localRotation = star ? facing * Quaternion.Euler(0, spin[i].y + 90 * t, 0) : Quaternion.Euler(spin[i] * t);
                parts[i].localScale = Vector3.one * (Mathf.Clamp01(y / .12f) * end);
            }
            if (look.glow <= 0) return;
            // ışık hızla açılır, yavaşça söner
            float open = Mathf.SmoothStep(.35f, 1, t / .25f), glow = Mathf.Clamp01(t / .1f) * Mathf.Clamp01((look.seconds - t) / (look.seconds * .7f));
            var c = look.light; c.a = look.glow * glow * (Effects.Fewer ? .5f : 1); paint.SetColor(Col, c);
            for (int i = 0; i < Rings; i++)
            {
                float r = Wide * wide * open * (i + 1) / Rings;
                light[i].transform.localScale = new Vector3(r, 1, r); light[i].SetPropertyBlock(paint);
            }
        }
    }
}
