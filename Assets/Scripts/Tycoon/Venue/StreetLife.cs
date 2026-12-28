using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Casino.Tycoon
{
    /// Çevrenin hareketi (#560, liman #692): yoldan geçen arabalar, kaldırımdaki yayalar, dalgalar, sallanan tekneler, martılar, yanıp sönen tabela.
    /// Surroundings kurar ve onunla gider. Yalnız görüntüdür: çarpışması yok, müşteri değildir, hesaba karışmaz. Bütün sayılar öneri.
    public class StreetLife : MonoBehaviour
    {
        const float Cruise = 4.2f, TurnSpeed = 1.9f, Brake = 3, Gap = 4, DropOff = 3.5f;
        /// Aynı anda en çok bu kadar araba.
        public const int MostCars = 2, Walkers = 6;
        /// Tabelanın ampulleri bu kadar saniyede yer değiştirir. Yavaş: göz yormasın.
        const float Blink = .9f, Off = .22f;

        class Ride { public Transform t; public readonly List<Transform> wheels = new(); public float s, v, wait; public int lane; public bool dropped; public EngineSound sound; }
        class Gull { public Transform t, left, right; public Vector3 at; public float r, turn, beat; }
        class Walker { public PersonBody body; public GameObject umbrella; public List<GameObject> warm; public Look look; public Random.State seed; public Vector2 a, b; public float s, speed, size; public bool carries; }

        Site site;
        Material paint, glow, people;
        readonly Material[] bulbs = new Material[2];
        readonly List<Ride> rides = new();
        readonly List<Walker> walkers = new();
        readonly List<Transform> waves = new();
        readonly List<(Transform t, Vector3 at, float yaw)> boats = new();
        readonly List<Gull> gulls = new();
        Transform foam, glints;
        Material shine;
        float next = 3, clock, dusk;
        int lane, spawned;

        public int Cars => rides.Count;
        public int Boats => boats.Count;
        public int Gulls => gulls.Count;
        /// Galeri ve testler: hareketli her parçanın yeri.
        public IEnumerable<Vector3> Places()
        {
            foreach (var r in rides) yield return r.t.position;
            foreach (var w in walkers) if (w.body) yield return w.body.transform.position;
            foreach (var w in waves) yield return w.position;
            foreach (var g in gulls) yield return g.t.position;
        }

        /// Parçalar çevrenin soluk malzemesini kullanır. Limanın yolu Street'indir: burada araba kurulmaz, gündüz oradan araba istenir.
        public static StreetLife Of(GameObject root, Site site, Material water, Material props, Material glow, Transform[] tall)
        {
            var l = root.AddComponent<StreetLife>();
            (l.site, l.paint, l.glow) = (site, props, glow);
            for (int i = 0; i < 2; i++) l.bulbs[i] = Instantiate(glow);
            l.shine = Instantiate(glow);
            for (int i = 0; i < 4; i++) for (int b = 0; b < 2; b++) if (tall[i] && !site.signs[i, b].Empty) l.Put("Sign", site.signs[i, b], tall[i], props, l.bulbs[b]);
            foreach (var w in site.waves) if (!w.Empty) l.waves.Add(l.Put("Waves", w, root.transform, water, glow));
            if (!site.shine.Empty) l.waves.Add(l.glints = l.Put("Shine", site.shine, root.transform, water, l.shine));
            if (!site.foam.Empty) l.foam = l.Put("Foam", site.foam, root.transform, water, glow);
            foreach (var (kit, at, yaw) in site.boats) l.boats.Add((l.Put("Boat", kit, root.transform, props, glow), at, yaw));
            for (int i = 0; i < l.boats.Count; i++) l.Rock(i);
            foreach (var (at, r) in site.gulls) l.AddGull(at, r);

            var dice = Random.state; // süs, oyunun zarlarını kaydırmaz
            for (int i = 0; i < Walkers; i++) l.AddWalker(i);
            if (site.road != null) l.AddCar(.42f);
            Random.state = dice;
            if (!Application.isPlaying) while (l.spawned < Walkers) l.SpawnWalker();
            return l;
        }
        void OnDestroy()
        {
            for (int i = spawned; i < walkers.Count; i++)
                if (walkers[i].look.figure != null) PersonCast.Leave(walkers[i].look.figure);
            foreach (var m in new[] { bulbs[0], bulbs[1], shine, people }) if (m) Kill(m);
        }
        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        Transform Put(string name, MeshKit kit, Transform parent, Material mat, Material light)
        {
            var g = Mats.Spawn(name, kit, parent, default, false);
            Fade(g.GetComponent<MeshRenderer>(), mat, light);
            return g.transform;
        }
        /// Dışarıdaki kişi de sokağın ışığıyla kararır; hazır çizilmiş kişinin renkleri kendi dokusundadır.
        internal void Dress(Renderer r)
        {
            if (r is SkinnedMeshRenderer) r.sharedMaterial = people ? people : people = PersonFigure.Outdoors(paint);
            else if (r is MeshRenderer m) Fade(m, paint, glow);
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
            var look = Look.For(Role.Guest);
            if (PersonCast.On) look.figure = PersonCast.Join(look);
            var seed = Random.state;
            _ = Random.value; // PersonBody.Init'in duruş zarı
            var w = new Walker { look = look, seed = seed, a = a + off, b = b + off, speed = Random.Range(.85f, 1.2f), size = Random.Range(.88f, 1.1f) * World.I.data.people.height, carries = i % 2 == 0 };
            w.s = (i + Random.value) / Walkers * (b - a).magnitude;
            walkers.Add(w);
        }

        void SpawnWalker()
        {
            var w = walkers[spawned++];
            var body = w.body = new GameObject("Walker").AddComponent<PersonBody>();
            body.transform.SetParent(transform, false);
            if (w.look.figure != null) PersonCast.Leave(w.look.figure); // Init yeniden sayar
            var dice = Random.state;
            try { Random.state = w.seed; body.Init(w.look); }
            finally { Random.state = dice; }
            foreach (var r in body.GetComponentsInChildren<Renderer>(true)) Dress(r);
            if (w.carries) { w.umbrella = Rain.MakeUmbrella(body.torso, paint, spawned); w.umbrella.SetActive(false); }
            Warm(w, Rain.Winter);
            Walk(w, 0);
        }

        /// Kışın yayalar bere ve atkı takar (#918).
        void Warm(Walker w, bool on)
        {
            if (on && w.warm == null) Rain.DressWarm(w.body, walkers.IndexOf(w), Dress, w.warm = new());
            if (w.warm != null) foreach (var g in w.warm) if (g && g.activeSelf != on) g.SetActive(on);
        }

        void Walk(Walker w, float dt)
        {
            bool wet = Rain.Active;
            float v = !w.carries && wet ? w.speed * 1.6f : w.speed;
            float all = (w.b - w.a).magnitude, step = v * dt;
            if ((w.s += step) >= all) { (w.a, w.b, w.s) = (w.b, w.a, 0); } // yolun sonunda kaybolur, sonra geri gelir
            if (!w.body) return;
            Warm(w, Rain.Winter);
            if (w.umbrella && w.umbrella.activeSelf != wet) w.umbrella.SetActive(wet);
            var p = Vector2.Lerp(w.a, w.b, w.s / all); var d = w.b - w.a;
            w.body.act = Act.Walk; w.body.walkSpeed = v;
            if (dt > 0) w.body.Step(step, 0);
            w.body.transform.localPosition = new Vector3(p.x, -.05f, p.y);
            w.body.transform.localRotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0);
            w.body.transform.localScale = Vector3.one * (w.size * Mathf.Clamp01(Mathf.Min(w.s, all - w.s) / .6f + .05f));
        }

        // ---------- tekneler ve martılar ----------
        /// Her tekne kendi hızında yalpalar; aynı anda inip kalkmazlar.
        void Rock(int i)
        {
            var (t, at, yaw) = boats[i];
            float c = clock + i * 1.7f, pace = 1 + i % 3 * .12f;
            t.localPosition = at + Vector3.up * (Mathf.Sin(c * 1.1f * pace) * .05f);
            t.localRotation = Quaternion.Euler(0, yaw + Mathf.Sin(c * .35f) * 2, 0) * Quaternion.Euler(Mathf.Sin(c * .9f * pace) * 2.5f, 0, Mathf.Sin(c * 1.2f * pace) * 3.5f);
        }

        void AddGull(Vector3 at, float r)
        {
            var g = new Gull { at = at, r = r, turn = gulls.Count * 2.1f, beat = gulls.Count * 1.3f };
            var body = new MeshKit();
            SurroundingShapes.Gull(body);
            g.t = Put("Gull", body, transform, paint, glow);
            for (int e = -1; e <= 1; e += 2)
            {
                var wing = new MeshKit();
                SurroundingShapes.GullWing(wing, e);
                var w = Put("Wing", wing, g.t, paint, glow);
                w.localPosition = new Vector3(e * .05f, .03f, 0);
                if (e < 0) g.left = w; else g.right = w;
            }
            gulls.Add(g);
            Fly(g, 0);
        }

        /// Geniş bir çember çizer: biraz çırpar, sonra süzülür. Hava kararınca ortadan kaybolur.
        void Fly(Gull g, float dt)
        {
            g.turn += dt * 1.9f / g.r;
            g.beat += dt;
            float a = g.turn, wide = Mathf.Clamp01(Mathf.Sin(g.beat * .7f) * 2 + .6f);
            g.t.localPosition = g.at + new Vector3(Mathf.Cos(a) * g.r, Mathf.Sin(a * 1.7f) * .45f, Mathf.Sin(a) * g.r);
            g.t.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0) * Quaternion.Euler(0, 0, 14);
            g.t.localScale = Vector3.one * Mathf.Clamp01(1 - dusk * 1.6f);
            float flap = 8 + Mathf.Sin(g.beat * 11) * 30 * wide;
            g.left.localRotation = Quaternion.Euler(0, 0, -flap);
            g.right.localRotation = Quaternion.Euler(0, 0, flap);
        }

        // ---------- hepsi ----------
        void Update()
        {
            if (spawned < walkers.Count) SpawnWalker();
            Step(Sim.Dt);
        }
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
                    if (site.road == null) CallCar(); else if (rides.Count < MostCars) AddCar();
                    next = site.road == null ? Random.Range(9f, 16f) : Random.Range(4f, 8f);
                    Random.state = dice;
                }
                foreach (var w in walkers) Walk(w, dt);
                for (int i = 0; i < waves.Count; i++) waves[i].localPosition = new Vector3(Mathf.Sin(clock * .5f + i * 2) * .4f, Mathf.Sin(clock * 1.3f + i * 2.1f) * .012f, Mathf.Sin(clock * .8f + i * 2.1f) * .55f);
                if (foam) foam.localPosition = new Vector3(0, 0, .3f + Mathf.Sin(clock * .9f) * .3f);
                for (int i = 0; i < boats.Count; i++) Rock(i);
                foreach (var g in gulls) Fly(g, dt);
            }
        }

        /// Limanın yolundan sıradan bir araba geçer. Gece yol devriyenindir: yalnız devriyenin daha gelmediği ilk gecelerde.
        static void CallCar()
        {
            if (Game.I is not { } g || !Street.I || Street.I.Busy || !GameMode.HasStreet) return;
            if (g.Phase == Phase.Day || g.Phase == Phase.Night && g.Night < PoliceNumbers.FirstPatrol) Street.I.Send(false, PoliceNumbers.CarSpeed);
        }

        static readonly int Base = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");
        /// Işıkların rengi: ampuller sırayla yanar, denizdeki yansıma yalnız gece ve titreyerek görünür.
        public void Light(Color now, float night)
        {
            dusk = night;
            float k = Mathf.SmoothStep(0, 1, Mathf.PingPong(clock / Blink, 1) * 3 - 1);
            bulbs[0].SetColor(Base, now * Mathf.Lerp(Off, 1.5f, k));
            bulbs[1].SetColor(Base, now * Mathf.Lerp(1.5f, Off, k));
            if (glints && glints.gameObject.activeSelf != night > .02f) glints.gameObject.SetActive(night > .02f); // gündüz siyah çizgi olmasın
            if (people) { people.SetColor(Base, paint.GetColor(Base)); people.SetColor(Emission, paint.GetColor(Emission)); }
            shine.SetColor(Base, now * (night * 1.7f * (.55f + .3f * Mathf.Sin(clock * 2.3f) + .15f * Mathf.Sin(clock * 5.1f))));
        }
    }
}
