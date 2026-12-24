using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Büyük kazançta masanın üstünde kısa süre parlayan para (#509): altınlar fışkırıp düşer, altlarında bir ışık halkası açılıp kapanır.
    /// Bittikçe yeniden kullanılır; ışık kaynağı ve gölge yoktur, dolu salonu yavaşlatmaz.
    public class WinSpark : MonoBehaviour
    {
        public const float Seconds = 1.5f;
        const int Coins = 11; const float Pull = 5.2f, Ring = .42f;

        static readonly List<WinSpark> pool = new();
        static Mesh coin, ring; static int[] coinSubs, ringSubs;

        readonly Transform[] coins = new Transform[Coins]; readonly Vector3[] push = new Vector3[Coins]; readonly Vector3[] spin = new Vector3[Coins];
        Transform halo; float t = Seconds;

        public bool On => t < Seconds;
        /// Şu an kaç masada parlıyor?
        public static int Shown { get { int n = 0; foreach (var s in pool) if (s && s.On) n++; return n; } }

        public static WinSpark Show(Vector3 at)
        {
            pool.RemoveAll(s => !s);
            var free = pool.Find(s => !s.On);
            if (!free) { free = new GameObject("WinSpark").AddComponent<WinSpark>(); free.Build(); pool.Add(free); if (World.I) free.transform.SetParent(World.I.transform, false); }
            free.Begin(at);
            return free;
        }
        public static void HideAll() { foreach (var s in pool) if (s) { s.t = Seconds; s.gameObject.SetActive(false); } }

        void Build()
        {
            if (!coin)
            {
                var k = new MeshKit { S = Sub.Glow }; k.Cylinder(Vector3.down * .006f, .042f, .012f, Pal.GlowWarm, 12, .003f); coin = k.ToMesh("WinCoin", out coinSubs);
                k = new MeshKit { S = Sub.Glow };
                var round = new Vector3[25]; for (int i = 0; i < round.Length; i++) { float a = i * Mathf.PI * 2 / (round.Length - 1); round[i] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); }
                k.Tube(round, .035f, Pal.GlowWarm, 6, false); ring = k.ToMesh("WinRing", out ringSubs);
            }
            for (int i = 0; i < Coins; i++) coins[i] = Mats.Spawn("Coin", coin, coinSubs, transform, default, false).transform;
            halo = Mats.Spawn("Halo", ring, ringSubs, transform, default, false).transform;
        }

        void Begin(Vector3 at)
        {
            transform.position = at; t = 0; gameObject.SetActive(true);
            for (int i = 0; i < Coins; i++)
            {
                float a = (i + Random.value * .6f) * Mathf.PI * 2 / Coins, far = Random.Range(.16f, .42f);
                push[i] = new Vector3(Mathf.Cos(a) * far, Random.Range(2.1f, 3.1f), Mathf.Sin(a) * far);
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
            // halka hızla açılır, sonra incelerek söner
            float k = Mathf.Clamp01(t / .7f), wide = Ring * (1 - (1 - k) * (1 - k));
            halo.localPosition = Vector3.up * .03f;
            halo.localScale = new Vector3(wide, 1 - k, wide);
            if (halo.gameObject.activeSelf != k < 1) halo.gameObject.SetActive(k < 1);
        }
    }
}
