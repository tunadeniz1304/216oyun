using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Casino.Tycoon
{
    /// Çarşının ve sahilin hareketi (#560): yoldan geçen arabalar, kaldırımdaki yayalar, dalgalar, yanıp sönen tabela.
    /// Surroundings kurar ve onunla gider. Yalnız görüntüdür: çarpışması yok, müşteri değildir, hesaba karışmaz. Bütün sayılar öneri.
    public class StreetLife : MonoBehaviour
    {
        const float Cruise = 4.2f, TurnSpeed = 1.9f, Brake = 3, Gap = 4, DropOff = 3.5f;
        /// Aynı anda en çok bu kadar araba.
        public const int MostCars = 2, Walkers = 6;
        /// Tabelanın ampulleri bu kadar saniyede yer değiştirir. Yavaş: göz yormasın.
        const float Blink = .9f, Off = .22f;

        class Ride { public Transform t; public readonly List<Transform> wheels = new(); public float s, v, wait; public int lane; public bool dropped; public EngineSound sound; }
        class Walker { public PersonBody body; public Vector2 a, b; public float s, speed, size; }

        Site site;
        Material paint, glow;
        readonly Material[] bulbs = new Material[2];
        readonly List<Ride> rides = new();
        readonly List<Walker> walkers = new();
        readonly List<Transform> waves = new();
        Transform foam, boat, glints;
        Material shine;
        Vector3 boatAt;
        float next = 3, clock;
        int lane;

        public int Cars => rides.Count;
        /// Galeri ve testler: hareketli her parçanın yeri.
        public IEnumerable<Vector3> Places()
        {
            foreach (var r in rides) yield return r.t.position;
            foreach (var w in walkers) yield return w.body.transform.position;
            foreach (var w in waves) yield return w.position;
        }

        /// Sokağı olmayan çevrede (liman) null. Parçalar çevrenin soluk malzemesini kullanır.
        public static StreetLife Of(GameObject root, Site site, Material ground, Material props, Material glow, Transform[] tall)
        {
            if (site.road == null) return null;
            var l = root.AddComponent<StreetLife>();
            (l.site, l.paint, l.glow) = (site, props, glow);
            for (int i = 0; i < 2; i++) l.bulbs[i] = Instantiate(glow);
            l.shine = Instantiate(glow);
            for (int i = 0; i < 4; i++) for (int b = 0; b < 2; b++) if (tall[i] && !site.signs[i, b].Empty) l.Put("Sign", site.signs[i, b], tall[i], props, l.bulbs[b]);
            foreach (var w in site.waves) if (!w.Empty) l.waves.Add(l.Put("Waves", w, root.transform, ground, glow));
            if (!site.shine.Empty) l.waves.Add(l.glints = l.Put("Shine", site.shine, root.transform, ground, l.shine));
            if (!site.foam.Empty) l.foam = l.Put("Foam", site.foam, root.transform, ground, glow);
            if (!site.boat.Empty) { l.boat = l.Put("Boat", site.boat, root.transform, props, glow); l.boat.localPosition = l.boatAt = site.boatAt; }

            var dice = Random.state; // süs, oyunun zarlarını kaydırmaz
            for (int i = 0; i < Walkers; i++) l.AddWalker(i);
            l.AddCar(.42f);
            Random.state = dice;
            return l;
        }
        void OnDestroy() { foreach (var m in new[] { bulbs[0], bulbs[1], shine }) if (m) Kill(m); }
        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        Transform Put(string name, MeshKit kit, Transform parent, Material mat, Material light)
        {
            var g = Mats.Spawn(name, kit, parent, default, false);
            Fade(g.GetComponent<MeshRenderer>(), mat, light);
            return g.transform;
        }
        internal static void Fade(MeshRenderer r, Material mat, Material light)
        {
            var all = r.sharedMaterials;
            for (int i = 0; i < all.Length; i++) all[i] = all[i] == Mats.Of(Sub.Glow) ? light : mat;
            r.sharedMaterials = all;
        }

        // ---------- arabalar ----------
        static readonly Pal[] Paints = { Pal.Orange, Pal.Cream, Pal.Teal, Pal.RedDark, Pal.Yellow, Pal.Navy };

        void AddCar(float along = 0)
        {
            var r = new Ride { lane = site.road.turns ? 0 : lane = 1 - lane, v = Cruise };
            r.s = along * Length;
            foreach (var o in rides) if (o.lane == r.lane && Mathf.Abs(o.s - r.s) < Gap * 2) return; // önü dolu
            r.t = new GameObject("Car").transform;
            r.t.SetParent(transform, false);
            Street.Shape(r.t, Paints[Random.Range(0, Paints.Length)], (g, wheel) => { Fade(g.GetComponent<MeshRenderer>(), paint, glow); if (wheel) r.wheels.Add(g.transform); });
            r.sound = EngineSound.On(r.t, .45f);
            rides.Add(r);
            Place(r);
        }

        float Half => site.road.z1 - TurnAt;
        float TurnAt => site.road.z0 + 2.6f;
        float Radius => site.road.wide / 4;
        float Length => site.road.turns ? Half * 2 + Mathf.PI * Radius : site.road.z1 - site.road.z0;

        /// Yolun s metresindeki yer ve yön. Dönüşlü yol (sahil) gezinti yolunun önünde geri döner.
        (Vector3 at, float yaw) On(int lane, float s)
        {
            var r = site.road;
            if (!r.turns) return lane == 0 ? (new Vector3(r.x - Radius, 0, r.z1 - s), 0) : (new Vector3(r.x + Radius, 0, r.z0 + s), 180);
            if (s < Half) return (new Vector3(r.x - Radius, 0, r.z1 - s), 0);
            s -= Half;
            float arc = Mathf.PI * Radius;
            if (s > arc) return (new Vector3(r.x + Radius, 0, TurnAt + s - arc), 180);
            float a = s / Radius;
            return (new Vector3(r.x - Mathf.Cos(a) * Radius, 0, TurnAt - Mathf.Sin(a) * Radius), -a * Mathf.Rad2Deg);
        }

        void Place(Ride r)
        {
            var (at, yaw) = On(r.lane, r.s);
            r.t.localPosition = at;
            r.t.localRotation = Quaternion.Euler(0, yaw, 0);
            r.t.localScale = Vector3.one * Mathf.Clamp01(Mathf.Min(r.s, Length - r.s) / 1.5f + .05f);
        }

        void Drive(Ride r, float dt)
        {
            float want = Cruise;
            if (site.road.turns)
            {
                float arc = Mathf.PI * Radius, stop = Half + arc + (-3 - TurnAt); // kapının önünde yolcu bırakır
                if (r.s < Half) want = Mathf.Min(want, Slow(Half - r.s, TurnSpeed)); else if (r.s < Half + arc) want = TurnSpeed;
                if (!r.dropped && r.s > Half)
                {
                    want = Mathf.Min(want, Slow(stop - r.s, 0));
                    if (stop - r.s < .06f) { want = 0; if ((r.wait += dt) > DropOff) r.dropped = true; }
                }
            }
            foreach (var o in rides) if (o != r && o.lane == r.lane && o.s > r.s && o.s - r.s < Gap * 2) want = Mathf.Min(want, Slow(o.s - r.s - Gap, 0));
            r.v = Mathf.MoveTowards(r.v, want, (want < r.v ? Brake * 3 : 2) * dt);
            r.s += r.v * dt;
            r.sound.Speed = r.v;
            foreach (var w in r.wheels) w.Rotate(r.v * dt / .19f * Mathf.Rad2Deg, 0, 0, Space.Self);
            Place(r);
        }
        /// left metre sonra en çok end hızında olmak için şimdi en çok bu hız.
        static float Slow(float left, float end) => left <= 0 ? end : Mathf.Max(.25f, Mathf.Sqrt(end * end + 2 * Brake * left));

        // ---------- yayalar ----------
        void AddWalker(int i)
        {
            var (a, b) = site.walks[i % site.walks.Count];
            if (Random.value < .5f) (a, b) = (b, a);
            var off = new Vector2(-(b - a).normalized.y, (b - a).normalized.x) * Random.Range(-.3f, .3f);
            var body = new GameObject("Walker").AddComponent<PersonBody>();
            body.transform.SetParent(transform, false);
            body.Init(Look.For(Role.Guest));
            foreach (var r in body.GetComponentsInChildren<MeshRenderer>(true)) Fade(r, paint, glow);
            var w = new Walker { body = body, a = a + off, b = b + off, speed = Random.Range(.85f, 1.2f), size = Random.Range(.88f, 1.1f) * World.I.data.people.height };
            w.s = (i + Random.value) / Walkers * (b - a).magnitude;
            walkers.Add(w);
            Walk(w, 0);
        }

        void Walk(Walker w, float dt)
        {
            float all = (w.b - w.a).magnitude, step = w.speed * dt;
            if ((w.s += step) >= all) { (w.a, w.b, w.s) = (w.b, w.a, 0); } // yolun sonunda kaybolur, sonra geri gelir
            var p = Vector2.Lerp(w.a, w.b, w.s / all); var d = w.b - w.a;
            w.body.act = Act.Walk; w.body.walkSpeed = w.speed;
            if (dt > 0) w.body.Step(step, 0);
            w.body.transform.localPosition = new Vector3(p.x, -.05f, p.y);
            w.body.transform.localRotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0);
            w.body.transform.localScale = Vector3.one * (w.size * Mathf.Clamp01(Mathf.Min(w.s, all - w.s) / .6f + .05f));
        }

        // ---------- hepsi ----------
        void Update() => Step(Sim.Dt);
        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt)
        {
            if (dt > 0)
            {
                clock += dt;
                for (int i = rides.Count - 1; i >= 0; i--)
                {
                    Drive(rides[i], dt);
                    if (rides[i].s < Length) continue;
                    Kill(rides[i].t.gameObject);
                    rides.RemoveAt(i);
                }
                if ((next -= dt) <= 0)
                {
                    var dice = Random.state;
                    Random.InitState((int)(clock * 1000) + 17);
                    if (rides.Count < MostCars) AddCar();
                    next = Random.Range(4f, 8f);
                    Random.state = dice;
                }
                foreach (var w in walkers) Walk(w, dt);
                for (int i = 0; i < waves.Count; i++) waves[i].localPosition = new Vector3(Mathf.Sin(clock * .5f + i * 2) * .4f, Mathf.Sin(clock * 1.3f + i * 2.1f) * .012f, Mathf.Sin(clock * .8f + i * 2.1f) * .55f);
                if (foam) foam.localPosition = new Vector3(0, 0, .3f + Mathf.Sin(clock * .9f) * .3f);
                if (boat) { boat.localPosition = boatAt + Vector3.up * (Mathf.Sin(clock * 1.1f) * .05f); boat.localRotation = Quaternion.Euler(Mathf.Sin(clock * .9f) * 2.5f, 0, Mathf.Sin(clock * 1.2f) * 3.5f); }
            }
        }

        static readonly int Base = Shader.PropertyToID("_BaseColor");
        /// Işıkların rengi: ampuller sırayla yanar, denizdeki yansıma yalnız gece ve titreyerek görünür.
        public void Light(Color now, float night)
        {
            float k = Mathf.SmoothStep(0, 1, Mathf.PingPong(clock / Blink, 1) * 3 - 1);
            bulbs[0].SetColor(Base, now * Mathf.Lerp(Off, 1.5f, k));
            bulbs[1].SetColor(Base, now * Mathf.Lerp(1.5f, Off, k));
            if (glints && glints.gameObject.activeSelf != night > .02f) glints.gameObject.SetActive(night > .02f); // gündüz siyah çizgi olmasın
            shine.SetColor(Base, now * (night * 1.7f * (.55f + .3f * Mathf.Sin(clock * 2.3f) + .15f * Mathf.Sin(clock * 5.1f))));
        }
    }
}
