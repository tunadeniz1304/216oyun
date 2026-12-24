using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Büyük kazançta masanın üstünde kısa süre parlayan para (#509): altınlar fışkırıp düşer, altlarında sıcak bir ışık açılıp söner.
    /// Bittikçe yeniden kullanılır; ışık kaynağı ve gölge yoktur, dolu salonu yavaşlatmaz.
    public class WinSpark : MonoBehaviour
    {
        public const float Seconds = 1.6f;
        const int Coins = 14; const float Pull = 3.3f;
        /// Işık iç içe dairelerdir: ortası parlak, kenarı yumuşak kalır.
        const int Rings = 5; const float Alpha = .15f, Wide = .62f;
        static readonly Color warm = new(1, .72f, .24f);
        static readonly int Col = Shader.PropertyToID("_BaseColor");

        static readonly List<WinSpark> pool = new();
        static Mesh coin, disc; static int[] coinSubs;

        readonly Transform[] coins = new Transform[Coins]; readonly Vector3[] push = new Vector3[Coins], spin = new Vector3[Coins];
        readonly MeshRenderer[] light = new MeshRenderer[Rings];
        MaterialPropertyBlock paint; float t = Seconds, wide = 1;

        public bool On => t < Seconds;
        /// Şu an kaç masada parlıyor?
        public static int Shown { get { int n = 0; foreach (var s in pool) if (s && s.On) n++; return n; } }

        /// wide: ışığın genişliği, 1 masa.
        public static WinSpark Show(Vector3 at, float wide = 1)
        {
            pool.RemoveAll(s => !s);
            var free = pool.Find(s => !s.On);
            if (!free) { free = new GameObject("WinSpark").AddComponent<WinSpark>(); free.Build(); pool.Add(free); if (World.I) free.transform.SetParent(World.I.transform, false); }
            free.wide = wide; free.Begin(at);
            return free;
        }
        public static void HideAll() { foreach (var s in pool) if (s) { s.t = Seconds; s.gameObject.SetActive(false); } }

        void Build()
        {
            if (!coin) { var k = new MeshKit { S = Sub.Glow }; k.Cylinder(Vector3.down * .009f, .055f, .018f, Pal.GoldDark, 14, .004f); coin = k.ToMesh("WinCoin", out coinSubs); }
            if (!disc) disc = Disc();
            paint = new MaterialPropertyBlock();
            for (int i = 0; i < Coins; i++) coins[i] = Mats.Spawn("Coin", coin, coinSubs, transform, default, false).transform;
            for (int i = 0; i < light.Length; i++)
            {
                var g = new GameObject("Light"); g.transform.SetParent(transform, false); g.transform.localPosition = Vector3.up * (.02f + i * .004f);
                g.AddComponent<MeshFilter>().sharedMesh = disc;
                light[i] = g.AddComponent<MeshRenderer>(); light[i].sharedMaterial = Mats.Overlay; light[i].receiveShadows = false;
                light[i].shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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

        void Begin(Vector3 at)
        {
            transform.position = at; t = 0; gameObject.SetActive(true);
            for (int i = 0; i < Coins; i++)
            {
                float a = (i + Random.value * .7f) * Mathf.PI * 2 / Coins, far = Random.Range(.2f, .62f);
                push[i] = new Vector3(Mathf.Cos(a) * far, Random.Range(2.5f, 4.1f), Mathf.Sin(a) * far);
                spin[i] = new Vector3(Random.Range(300, 700), Random.Range(0, 360), Random.Range(-200, 200));
            }
            Place();
        }

        void Update() => Step(Sim.Dt);
        /// Zamanı oyunla akar: 3x hızda hızlanır, duraklatınca havada kalır.
        public void Step(float dt)
        {
            if (!On || dt <= 0) return;
            t += dt;
            if (!On) { gameObject.SetActive(false); return; }
            Place();
        }

        void Place()
        {
            for (int i = 0; i < Coins; i++)
            {
                float y = push[i].y * t - Pull * t * t; // masaya dönünce kaybolur
                coins[i].localPosition = new Vector3(push[i].x * t, Mathf.Max(0, y), push[i].z * t);
                coins[i].localRotation = Quaternion.Euler(spin[i] * t);
                coins[i].localScale = Vector3.one * Mathf.Clamp01(y / .12f);
            }
            // ışık hızla açılır, yavaşça söner
            float open = Mathf.SmoothStep(.35f, 1, t / .25f), glow = Mathf.Clamp01(t / .1f) * Mathf.Clamp01((Seconds - t) / 1.1f);
            var c = warm; c.a = Alpha * glow; paint.SetColor(Col, c);
            for (int i = 0; i < Rings; i++)
            {
                float r = Wide * wide * open * (i + 1) / Rings;
                light[i].transform.localScale = new Vector3(r, 1, r); light[i].SetPropertyBlock(paint);
            }
        }
    }
}
