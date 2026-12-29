using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Casino.Tycoon
{
    /// Akvaryumun hareketli balıkları ve kabarcıkları (#1208). Yalnız görüntüdür.
    /// PlacedItem modeli kurunca takar; modelin çocuğu olduğu için onunla taşınır ve silinir.
    public class AquariumMotion : MonoBehaviour
    {
        /// Kabarcıkların kumun üstünden su yüzeyine kadar çıktığı aralık, metre.
        public const float BubbleBottom = .74f, BubbleTop = 1.385f;
        /// Akvaryum su/kabarcık sesi: yalnız kameraya yakınken, seyrek aralıkla ve çok kısık (#1241).
        public const float SoundNear = .35f, SoundLoud = .22f, SoundGap = 5.5f;
        const float Wobble = .009f;

        // Balıkların yatay yörüngesi: (rx, rz) elips yarıçapı, açısal hız, yön ve yukarı aşağı salınım.
        // Modelin ortasındaki su duvarı z≈0'da durur; balıklar ön (z<0) ya da arka (z>0) yüzde kalır.
        static readonly (float rx, float rz, float speed, float dir, float bob)[] FishPaths =
        {
            (.28f, .030f, .30f, 1f, .018f),
            (.30f, .025f, .28f, -1f, .022f),
            (.12f, .025f, .38f, 1f, .016f),
        };
        static readonly float[] BubbleSpeeds = { .085f, .10f, .075f, .12f, .09f };

        sealed class Fish { public Transform t; public Vector3 home; public float phase; }
        sealed class Bubble { public Transform t; public Vector3 home; public float speed, phase; }

        readonly List<Fish> fish = new();
        readonly List<Bubble> bubbles = new();
        PlacedItem item;
        float clock, soundWait;

        /// Kameraya yakınlık ve ses çıkışı (testler kendi kulağını takabilir).
        public Func<Vector3, float> near = Sfx.Near;
        public Func<string, Vector3, float, bool> speaker = (sound, at, loud) => Sfx.Soft(sound, at, loud);

        /// Hareketin çizim saati; durunca ilerlemez.
        public float Clock => clock;
        public int FishCount => fish.Count;
        public int BubbleCount => bubbles.Count;

        public static void Attach(PlacedItem item, string type, Transform visual)
        {
            if (!GameMode.HouseEdge || type != Lobby.Aquarium) return;
            var c = visual.gameObject.AddComponent<AquariumMotion>();
            c.item = item;
            c.soundWait = 1.5f + (item && item.data != null ? item.data.id % 5 : 0) * .9f;
            c.Make();
        }

        void Make()
        {
            int fi = 0, bi = 0;
            foreach (Transform t in transform)
            {
                if (t.name == Shapes.AquariumFish)
                {
                    NoShadow(t);
                    fish.Add(new Fish { t = t, home = t.localPosition, phase = fi * 2.1f + .4f });
                    fi++;
                }
                else if (t.name == Shapes.Bubbles)
                {
                    NoShadow(t);
                    bubbles.Add(new Bubble { t = t, home = t.localPosition, speed = BubbleSpeeds[bi % BubbleSpeeds.Length], phase = bi * 1.9f });
                    bi++;
                }
            }
            Pose();
        }

        static void NoShadow(Transform t)
        {
            var r = t.GetComponent<MeshRenderer>();
            if (r) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
        }

        void Update() => Step(Mathf.Min(Sim.Dt, Time.deltaTime));

        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt)
        {
            var g = Game.I;
            if (g == null || !item || item.data == null) return;
            bool works = !item.data.broken && g.OutOfUse(item.data) == null;
            // Fewer effects açıkken, oyun durunca, gece atlanırken ve eşya bozukken balıklar yerinde kalır.
            if (works && !Effects.Fewer && !g.Skipping && dt > 0)
            {
                clock += dt;
                if (!g.LightsOff && (soundWait -= dt) <= 0)
                {
                    soundWait = SoundGap + (item.data.id % 3) * 1.2f;
                    if (near(transform.position) >= SoundNear) speaker("aquarium", transform.position, SoundLoud);
                }
            }
            Pose();
        }

        void Pose()
        {
            for (int i = 0; i < fish.Count; i++)
            {
                var f = fish[i]; var p = FishPaths[i % FishPaths.Length];
                float a = f.phase + clock * p.speed * p.dir;
                float x = f.home.x + Mathf.Cos(a) * p.rx, z = f.home.z + Mathf.Sin(a) * p.rz;
                float y = f.home.y + Mathf.Sin(clock * p.speed * 1.7f + f.phase * 2.3f) * p.bob;
                float dx = -Mathf.Sin(a) * p.rx * p.dir, dz = Mathf.Cos(a) * p.rz * p.dir;
                f.t.localPosition = new Vector3(x, y, z);
                // Model +x yönüne bakar; yörünge yönüne çevir.
                f.t.localRotation = Quaternion.Euler(0, Mathf.Atan2(-dz, dx) * Mathf.Rad2Deg, 0);
            }
            for (int i = 0; i < bubbles.Count; i++)
            {
                var b = bubbles[i];
                float span = BubbleTop - BubbleBottom;
                float y = BubbleBottom + Mathf.Repeat(b.home.y - BubbleBottom + clock * b.speed, span);
                // Uçlarda büzülür: kumdan çıkar, yüzeyde patlar.
                float end = Mathf.SmoothStep(0, 1, Mathf.Min(y - BubbleBottom, BubbleTop - y) / .035f);
                float size = Mathf.Lerp(.35f, 1f, end);
                b.t.localPosition = new Vector3(
                    b.home.x + Mathf.Sin(clock * 1.1f + b.phase) * Wobble, y,
                    b.home.z + Mathf.Cos(clock * .9f + b.phase) * Wobble * .6f);
                b.t.localScale = new Vector3(size, size, size);
            }
        }
    }
}

namespace Casino
{
    public static partial class Shapes
    {
        public const string AquariumFish = "fish";

        /// Akvaryumun içinde yüzen balıklar ve yükselen kabarcıklar (#1208). Konumları yörüngenin merkezidir.
        public static void AddAquariumLife(Shape s)
        {
            // Ön yüzde iki balık (sol üst ve sağ orta), arka yüzde bir balık (üst orta).
            var homes = new[] { V(-.25f, 1.23f, -.11f), V(.08f, 1.24f, .125f), V(.36f, 1.00f, -.11f) };
            for (int i = 0; i < homes.Length; i++) FishKit(s.Part(AquariumFish, homes[i]), i);
            // Kabarcıklar su duvarının iki yanında: önde üç, arkada iki.
            var spots = new[] { V(-.66f, .78f, -.16f), V(-.34f, .88f, -.08f), V(-.08f, .98f, -.18f), V(.22f, 1.08f, .14f), V(.56f, 1.18f, .10f) };
            var radii = new[] { .012f, .009f, .013f, .010f, .011f };
            for (int i = 0; i < spots.Length; i++)
                s.Part(Bubbles, spots[i]).Ellipsoid(Vector3.zero, V(radii[i], radii[i] * 1.1f, radii[i]), Pal.GlassClear, 6, 3);
        }

        /// Küçük balık: +x burnu, -x kuyruğu. Türler sırayla: turuncu balık, beyaz koi, mor balık.
        static void FishKit(MeshKit k, int kind)
        {
            if (kind == 0)
            {
                k.Ellipsoid(Vector3.zero, V(.052f, .030f, .020f), Pal.Orange, 8, 5);
                Fin(k, V(-.054f, .002f, 0), 18, .014f, .027f, .0055f, Pal.Yellow);
                Fin(k, V(-.054f, .002f, 0), -18, .014f, .027f, .0055f, Pal.Yellow);
                k.Ellipsoid(V(-.004f, .030f, 0), V(.018f, .012f, .004f), Pal.Yellow, 5, 2);
                Eye(k, .027f, .008f, .017f);
            }
            else if (kind == 1)
            {
                k.Ellipsoid(Vector3.zero, V(.050f, .027f, .018f), Pal.White, 8, 5);
                Fin(k, V(-.051f, 0, 0), 14, .013f, .025f, .0055f, Pal.Orange);
                Fin(k, V(-.051f, 0, 0), -14, .013f, .025f, .0055f, Pal.Orange);
                k.Ellipsoid(V(-.007f, .028f, 0), V(.016f, .011f, .004f), Pal.Orange, 5, 2);
                Eye(k, .026f, .007f, .015f);
            }
            else
            {
                k.Ellipsoid(Vector3.zero, V(.044f, .025f, .016f), Pal.Purple, 8, 5);
                Fin(k, V(-.045f, .001f, 0), 22, .012f, .022f, .0045f, Pal.Yellow);
                Fin(k, V(-.045f, .001f, 0), -22, .012f, .022f, .0045f, Pal.Yellow);
                k.Ellipsoid(V(-.004f, .025f, 0), V(.014f, .009f, .0035f), Pal.Yellow, 5, 2);
                Eye(k, .022f, .0065f, .014f);
            }
        }

        static void Fin(MeshKit k, Vector3 at, float roll, float rx, float ry, float rz, Pal c)
        {
            k.Push(at, Quaternion.Euler(0, 0, roll));
            k.Ellipsoid(Vector3.zero, V(rx, ry, rz), c, 5, 3);
            k.Pop();
        }

        static void Eye(MeshKit k, float x, float y, float z)
        {
            k.Ellipsoid(V(x, y, z), V(.0055f, .0055f, .005f), Pal.Black, 4, 2);
            k.Ellipsoid(V(x, y, -z), V(.0055f, .0055f, .005f), Pal.Black, 4, 2);
        }
    }
}
