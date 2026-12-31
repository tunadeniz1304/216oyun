using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Casino.Tycoon
{
    /// Çevrenin hareketi (#560, liman #692): yoldan geçen arabalar, kaldırımdaki yayalar, dalgalar, sallanan tekneler, martılar, yanıp sönen tabela.
    /// Surroundings kurar ve onunla gider. Yalnız görüntüdür: çarpışması yok, müşteri değildir, hesaba karışmaz. Bütün sayılar öneri.
    public partial class StreetLife : MonoBehaviour
    {
        const float Cruise = 4.2f, TurnSpeed = 1.9f, Brake = 3, Gap = 1.5f, DropOff = 3.5f;
        /// Yoldan geçen araba aynı anda en çok bu kadar; limo, otoparka gelen ve oradan çıkan bunun üstüne eklenir.
        public const int MostCars = 2, Walkers = 6;
        /// Tabelanın ampulleri bu kadar saniyede yer değiştirir. Yavaş: göz yormasın.
        const float Blink = .9f, Off = .22f;

        class Ride { public Transform t; public readonly List<Transform> wheels = new(); public float s, v, wait, length, width, axles, radius; public int lane, lamp = -1; public bool dropped, stop, special, police, hornWarned; public EngineSound sound; public Bay bay; public float turn = -1; public bool leaving; }
        class Gull { public Transform t, left, right; public Vector3 at; public float r, turn, beat; }
        class Walker { public PersonBody body; public GameObject umbrella; public List<GameObject> warm; public Look look; public Random.State seed; public Vector2 a, b; public float s, speed, size, aside; public bool carries, faint; public Material cloth, skin; }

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
            l.BuildLot();
            Random.state = dice;
            if (site.plaza != null)
            {
                try { Random.InitState(997); l.BuildPlaza(site.plaza); }
                finally { Random.state = dice; }
            }
            if (site.iskembeci is { } iskembe) l.BuildIskembeci(iskembe);
            if (site.laundromat is { } laundry) l.BuildLaundromat(laundry);
            if (site.taxiCab is { } cab) l.BuildTaxiStandFX(cab);
            if (site.snowFight is { } fight)
            {
                try { Random.InitState(1265); l.BuildSnowFight(fight.a, fight.b); }
                finally { Random.state = dice; }
            }
            if (!Application.isPlaying) while (l.spawned < Walkers) l.SpawnWalker();
            return l;
        }
        void OnDestroy()
        {
            if (kioskMesh) Kill(kioskMesh);
            if (steamMesh) Kill(steamMesh);
            if (steamMat) Kill(steamMat);
            if (snowballMesh) Kill(snowballMesh);
            for (int i = spawned; i < walkers.Count; i++)
                if (walkers[i].look.figure != null) PersonCast.Leave(walkers[i].look.figure);
            foreach (var m in new[] { bulbs[0], bulbs[1], shine, people }) if (m) Kill(m);
            foreach (var w in walkers) { if (w.cloth) Kill(w.cloth); if (w.skin) Kill(w.skin); }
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

        // ---------- 1. mekân Sabahçı İşkembeci (#1265) ----------
        Light iskembeciLight;
        Mesh steamMesh;
        Material steamMat;
        MaterialPropertyBlock steamBlock;
        readonly List<(Transform t, Vector3 origin, float phase, float drift, float height, float scale)> steam = new();
        internal int SteamCount => steam.Count;
        internal bool HasIskembeciLight => iskembeciLight != null;

        void BuildIskembeci(Vector3 at)
        {
            var l = new GameObject("IskembeciLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = at + new Vector3(1.1f, 1.85f, 0);
            l.type = LightType.Point;
            l.color = Palette.Get(Pal.GlowWarm);
            l.range = 5.4f;
            l.intensity = 0;
            l.shadows = LightShadows.None;
            iskembeciLight = l;

            var kit = new MeshKit();
            kit.Ellipsoid(Vector3.zero, Vector3.one * .11f, Pal.Cream, 7, 5);
            steamMesh = kit.ToMesh("SteamPuff", out _);
            steamMat = Instantiate(Resources.Load<Material>("Mats/BackdropSoft"));
            steamBlock = new MaterialPropertyBlock();

            // Bakır kazan (+x: 1.105, +y: 1.35, +z: .48) ve baca (-x: .35, +y: 3.48, -z: .85)
            var pot = at + new Vector3(1.105f, 1.35f, .48f);
            for (int i = 0; i < 5; i++) SpawnPuff(pot, i / 5f, (i % 2 == 0 ? 1 : -1) * .08f, .95f, .85f);
            var chimney = at + new Vector3(-.35f, 3.48f, -.85f);
            for (int i = 0; i < 3; i++) SpawnPuff(chimney, i / 3f + .15f, .12f, 1.45f, 1.25f);
            StepSteam();

            void SpawnPuff(Vector3 origin, float phase, float drift, float height, float scale)
            {
                var g = new GameObject("SteamPuff");
                g.transform.SetParent(transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = steamMesh;
                var r = g.AddComponent<MeshRenderer>();
                (r.sharedMaterial, r.shadowCastingMode, r.receiveShadows) = (steamMat, UnityEngine.Rendering.ShadowCastingMode.Off, false);
                steam.Add((g.transform, origin, phase, drift, height, scale));
            }
        }

        void StepSteam()
        {
            if (steam.Count == 0) return;
            var baseCol = paint.GetColor(Base);
            var emit = paint.GetColor(Emission);
            for (int i = 0; i < steam.Count; i++)
            {
                var (t, origin, phase, drift, height, scale) = steam[i];
                float u = Mathf.Repeat(clock * .38f + phase, 1f);
                t.localPosition = origin + new Vector3(Mathf.Sin(u * Mathf.PI * 2 + phase * 6) * .08f + drift * u, u * height, Mathf.Cos(u * Mathf.PI * 1.5f + phase * 4) * .06f);
                t.localScale = Vector3.one * (scale * (.55f + u * 1.45f));
                float a = Mathf.Sin(u * Mathf.PI) * .42f;
                steamBlock.SetColor(Base, new Color(baseCol.r, baseCol.g, baseCol.b, a));
                steamBlock.SetColor(Emission, emit);
                t.GetComponent<MeshRenderer>().SetPropertyBlock(steamBlock);
            }
        }

        // ---------- kışın kartopu oynayan gençler (#1265) ----------
        public static bool? ForceSnowFight;
        GameObject snowFightRoot;
        PersonBody[] youths;
        Vector3[] youthAt;
        Transform snowball;
        Mesh snowballMesh;
        internal bool SnowFightActive => snowFightRoot && snowFightRoot.activeSelf;
        internal Vector3 SnowballPos => snowball ? snowball.position : Vector3.zero;

        void BuildSnowFight(Vector3 a, Vector3 b)
        {
            snowFightRoot = new GameObject("SnowFight");
            snowFightRoot.transform.SetParent(transform, false);
            youths = new PersonBody[2];
            youthAt = new[] { a, b };
            float h = World.I.data.people.height * .82f;
            for (int i = 0; i < 2; i++)
            {
                var body = youths[i] = new GameObject("Youth" + (i + 1)).AddComponent<PersonBody>();
                body.transform.SetParent(snowFightRoot.transform, false);
                body.transform.localPosition = youthAt[i];
                body.transform.localRotation = Quaternion.LookRotation(youthAt[1 - i] - youthAt[i]);
                body.transform.localScale = Vector3.one * h;
                var look = Look.For(Role.Guest);
                look.hat = Hat.None;
                look.figure = PersonCast.Pool("guest")[(i + 5) % PersonCast.Pool("guest").Count];
                body.act = Act.Idle;
                body.Init(look);
                body.PoseAt(i + 3);
                foreach (var r in body.GetComponentsInChildren<Renderer>(true)) Dress(r);
                Rain.DressWarm(body, i + 1, Dress, new());
                body.enabled = false;
            }
            var kit = new MeshKit();
            kit.Ellipsoid(Vector3.zero, Vector3.one * .085f, Pal.White, 8, 6);
            snowballMesh = kit.ToMesh("Snowball", out var subs);
            snowball = Mats.Spawn("Snowball", snowballMesh, subs, snowFightRoot.transform, a + Vector3.up, false).transform;
            Dress(snowball.GetComponent<MeshRenderer>());
            snowFightRoot.SetActive(false);
        }

        void StepSnowFight()
        {
            if (!snowFightRoot) return;
            bool active = ForceSnowFight ?? Rain.Winter;
            if (snowFightRoot.activeSelf != active) snowFightRoot.SetActive(active);
            if (!active) return;
            float cycle = Mathf.Repeat(clock / 2.2f, 1f);
            bool aThrows = cycle < .5f;
            float u = aThrows ? cycle * 2f : (cycle - .5f) * 2f;
            int thrower = aThrows ? 0 : 1, target = 1 - thrower;
            Vector3 from = youthAt[thrower] + Vector3.up * 1.05f, to = youthAt[target] + Vector3.up * 1.05f;
            snowball.localPosition = Vector3.Lerp(from, to, u) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 1.1f);
            float poof = u > .9f ? 1f + (u - .9f) * 6f : 1f;
            snowball.localScale = Vector3.one * poof;
            youths[thrower].ThrowSnowball(clock + thrower * 1.1f, Mathf.Clamp01(u * 2.5f));
            youths[target].DuckSnowball(clock + target * 1.1f, Mathf.Sin(u * Mathf.PI));
        }

        // ---------- 2. mekân Çamaşırcı ve Taksi Durağı Korna İkazı (#1266) ----------
        Light laundromatLight, taxiHornLight;
        float hornTimer;
        bool pendingPolice;
        public int HornCount { get; private set; }
        public bool HasLaundromatLight => laundromatLight != null;
        public bool HasPoliceCar => rides.Exists(r => r.police);

        void BuildLaundromat(Vector3 at)
        {
            var l = new GameObject("LaundromatLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = at + new Vector3(0, 1.9f, -1.35f);
            l.type = LightType.Point;
            l.color = Palette.Get(Pal.GlowWarm);
            l.range = 5.6f;
            l.intensity = 0;
            l.shadows = LightShadows.None;
            laundromatLight = l;
        }

        void BuildTaxiStandFX(Vector3 cabAt)
        {
            var l = new GameObject("TaxiHornLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = cabAt + new Vector3(0, 1.1f, -1.45f);
            l.type = LightType.Point;
            l.color = Palette.Get(Pal.GlowWarm);
            l.range = 4.2f;
            l.intensity = 0;
            l.shadows = LightShadows.None;
            taxiHornLight = l;
        }

        /// F1 ve testler: 2. mekânda sokak başından polis arabası gönderir ve taksi korna ikazını tetikler.
        public void TriggerPolicePatrol()
        {
            if (site.road == null || site.road.turns) return;
            pendingPolice = true;
            AddCar(0);
            if (!HasPoliceCar)
            {
                // Yol doluysa bile doğrudan sokak başında polis aracı göster
                var r = NewRide(CarKind.Police, Pal.CarBlue, 0, 0);
                r.t.name = "PoliceCar";
                r.v = Cruise;
                r.police = true;
                r.sound = EngineSound.On(r.t, .5f);
                rides.Add(r);
                Place(r);
                pendingPolice = false;
            }
            StepPoliceHorn(0);
        }

        void StepPoliceHorn(float dt)
        {
            if (site.road != null && !site.road.turns && site.taxiCab != null)
            {
                foreach (var r in rides)
                {
                    if (!r.police || r.hornWarned || r.s > 6f) continue;
                    r.hornWarned = true;
                    hornTimer = 1.6f;
                    HornCount++;
                    Sfx.Play("horn");
                    break;
                }
            }
            if (hornTimer > 0) hornTimer = Mathf.Max(0, hornTimer - dt);
            if (taxiHornLight)
            {
                bool flash = hornTimer > 0 && Mathf.Repeat(hornTimer * 6f, 1f) < .5f;
                taxiHornLight.intensity = flash ? 5.5f : 0f;
            }
        }

        // ---------- kulüp meydanı ----------
        internal Transform Kiosk { get; private set; }
        Mesh kioskMesh;
        PersonBody musician;
        Transform guitar;
        GameObject friends;
        List<GameObject> winterWear;

        void BuildPlaza(Site.Plaza plaza)
        {
            var kit = new MeshKit();
            SurroundingShapes.Kiosk(kit);
            Kiosk = Put("Kiosk", kit, transform, paint, glow);
            kioskMesh = Kiosk.GetComponent<MeshFilter>().sharedMesh;
            Kiosk.localPosition = plaza.kiosk;
            Kiosk.gameObject.SetActive(false);

            winterWear = new();
            friends = new GameObject("Friends");
            friends.transform.SetParent(transform, false);
            for (int i = 0; i < plaza.friends.Length; i++)
            {
                var (at, yaw) = plaza.friends[i];
                Person(friends.transform, at, yaw, i, i == 1 ? Act.Look : Act.Idle);
            }
            musician = Person(transform, plaza.musician, 215, plaza.friends.Length, Act.Sing);
            musician.enabled = false; // Kolları gitarın üstüne yerleştirerek poz verir.
            var (mesh, subs) = PersonMesh.Get("Guitar", SurroundingShapes.Guitar);
            guitar = Mats.Spawn("Guitar", mesh, subs, musician.torso, default, false).transform;
            Dress(guitar.GetComponent<MeshRenderer>());
            guitar.localPosition = new Vector3(.105f, .135f, .155f + musician.ChestShift);
            guitar.localRotation = Quaternion.Euler(0, 0, -18);
            musician.Strum(guitar, 0);
            musician.gameObject.SetActive(false);
            friends.SetActive(!Rain.Active);

            PersonBody Person(Transform parent, Vector3 at, float yaw, int i, Act act)
            {
                var body = new GameObject("Local").AddComponent<PersonBody>();
                body.transform.SetParent(parent, false);
                body.transform.localPosition = at;
                body.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                body.transform.localScale = Vector3.one * World.I.data.people.height;
                var look = Look.For(Role.Guest);
                if (look.Elder) look.hair = Pal.Hair2;
                look.figure = PersonCast.Pool("guest")[i];
                body.act = act;
                body.Init(look);
                body.PoseAt(i);
                foreach (var r in body.GetComponentsInChildren<Renderer>(true)) Dress(r);
                Rain.DressWarm(body, i, Dress, winterWear);
                return body;
            }
        }

        internal void ShowPlaza(float night, bool rain, bool winter)
        {
            float size = Mathf.SmoothStep(0, 1, night);
            bool open = size > .01f, play = open && !rain;
            if (friends.activeSelf == rain) friends.SetActive(!rain);
            foreach (var g in winterWear) if (g.activeSelf != winter) g.SetActive(winter);
            if (Kiosk.gameObject.activeSelf != open) Kiosk.gameObject.SetActive(open);
            if (musician.gameObject.activeSelf != play) musician.gameObject.SetActive(play);
            if (!open) return;
            if (Kiosk.localScale.x != size) Kiosk.localScale = Vector3.one * size;
            if (!play) return;
            musician.transform.localScale = Vector3.one * (World.I.data.people.height * size);
            musician.Strum(guitar, clock);
        }

        // ---------- arabalar ----------
        NightSim night;
        int seen, vips, passing;
        bool whaleSent, pendingLimo, pendingVip, clear;
        /// Balinadan bu kadar saniye önce yola başka araba çıkmaz: limo sırada beklemesin.
        const float ClearFor = 9;
        float vipAfter;

        internal void WhaleCar()
        {
            if (site.road?.turns == true && Game.I?.Skipping != true) pendingLimo = true;
        }

        /// Mafya kurşunlama arabası: ağır ağır geçer ve farları vitrinden içeri süzülür (#1262).
        internal void SendMafiaCar()
        {
            if (site.road == null || Game.I?.Skipping == true) return;
            var mf = ModelFile.Get("mafiacar");
            if (mf == null) return;
            int side = site.road.turns ? 0 : 1;
            var r = new Ride { lane = side, s = 0, length = 2.84f, width = 1.18f, axles = 1.82f, radius = .225f, special = true, v = 2.4f };
            r.t = new GameObject("MafiaCar").transform;
            r.t.SetParent(transform, false);
            var k = new MeshKit();
            k.Model(mf, n => Enum.TryParse<Pal>(n, out var p) ? p : Pal.Black);
            var body = Mats.Spawn("Body", k, r.t, default, false);
            Fade(body.GetComponent<MeshRenderer>(), paint, glow);
            // Farlar: vitrinden içeri süzülen sıcak ışık
            var beam = new GameObject("MafiaHeadlights");
            beam.transform.SetParent(r.t, false);
            beam.transform.localPosition = new Vector3(.35f, .48f, -1.42f);
            beam.transform.localRotation = Quaternion.Euler(4f, -38f, 0f);
            var spot = beam.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, .92f, .72f);
            spot.range = 14f;
            spot.spotAngle = 46f;
            spot.intensity = 18f;
            r.sound = EngineSound.On(r.t, .55f);
            rides.Add(r);
            Place(r);
        }

        // Yalnız yeni gelenleri oku. Dolu yolda müşteri değil, araba bekler.
        void Arrivals()
        {
            var game = Game.I;
            var sim = game?.Phase == Phase.Night ? game.Find<NightShift>()?.Sim : null;
            if (night != sim)
            {
                night = sim;
                seen = vips = 0;
                vipAfter = 0;
                whaleSent = pendingVip = false;
                if (sim == null) pendingLimo = false;
            }
            if (sim == null) { clear = false; return; }
            while (seen < sim.Guests.Count)
            {
                var guest = sim.Guests[seen++];
                if (guest.kind == GuestType.Whale)
                {
                    if (!whaleSent && game.Find<Whales>()?.Discreet(guest) != true) WhaleCar(); // tünelden gelenin arabası önde durmaz (#933)
                    whaleSent = true;
                }
                else if (guest.vip && vips < 3 && clock >= vipAfter) pendingVip = true;
            }
            clear = false;
            if (!site.road.turns || whaleSent || game.Find<Whales>() is not { BackDoor: false } whales) return;
            // İki düz bölüm, viraj ve frenleme payı: ölçüldü, balina limo kapıdayken girer.
            float travel = (Stop - Arc) / Cruise + Arc / TurnSpeed + 6;
            if (whales.ComingIn > travel + ClearFor || !sim.Plan.tables.Exists(t => t.HasSeat && Whales.Likes(t))) return;
            clear = true;
            if (whales.ComingIn <= travel)
            {
                WhaleCar();
                whaleSent = true;
            }
        }

        void AddCar(float along = 0)
        {
            bool limo = pendingLimo, vip = !limo && pendingVip && clock >= vipAfter;
            var district = site.road.turns ? District.Coast : District.Market;
            bool cop = !limo && !vip && !site.road.turns && (pendingPolice || passing > 0 && passing % 4 == 0);
            var (kind, paintColor) = CarShapes.Pick(district, passing, vip: vip);
            if (limo) (kind, paintColor) = (CarKind.Limo, Pal.Black);
            else if (cop) (kind, paintColor) = (CarKind.Police, Pal.CarBlue);
            var size = CarShapes.Size(kind);
            int side = site.road.turns ? 0 : vip ? 1 : 1 - lane;
            float start = along * Length;
            foreach (var o in rides)
                if (o.lane == side && Mathf.Abs(o.s - start) < (size.length + o.length) / 2 + Gap) return;
            lane = side;
            if (limo) pendingLimo = false;
            else if (vip) { pendingVip = false; vips++; }
            else if (cop) { pendingPolice = false; passing++; }
            else passing++;
            if (vip || limo) vipAfter = clock + 12;
            SpawnCar(kind, paintColor, start, site.road.turns || vip, limo || vip, cop);
        }

        void SpawnCar(CarKind kind, Pal paintColor, float start, bool stop, bool special, bool police = false)
        {
            var r = NewRide(kind, paintColor, lane, start);
            (r.v, r.stop, r.special, r.police) = (Cruise, stop, special, police);
            if (police) r.t.name = "PoliceCar";
            r.sound = EngineSound.On(r.t, .45f);
            rides.Add(r);
            Place(r);
        }
        Ride NewRide(CarKind kind, Pal paintColor, int lane, float start)
        {
            var size = CarShapes.Size(kind);
            var r = new Ride { lane = lane, s = start, length = size.length, width = size.width, axles = size.rear - size.front, radius = size.radius };
            r.t = new GameObject("Car").transform;
            r.t.SetParent(transform, false);
            CarShapes.Shape(r.t, kind, paintColor, (g, wheel) => { Fade(g.GetComponent<MeshRenderer>(), paint, glow); if (wheel) r.wheels.Add(g.transform); });
            return r;
        }

        float Half => site.road.z1 - TurnAt;
        float TurnAt => site.road.z0 + 2.6f;
        float Radius => site.road.wide / 4;
        float Arc => Mathf.PI * Radius;
        float Stop => site.road.turns ? Half + Arc + (-3 - TurnAt) : -site.road.z0;
        float Length => site.road.turns ? Half * 2 + Arc : site.road.z1 - site.road.z0;

        /// Yolun s metresindeki yer. Dönüşlü yol (sahil) gezinti yolunun önünde geri döner.
        Vector3 On(int lane, float s)
        {
            var r = site.road;
            if (!r.turns) return lane == 0 ? new Vector3(r.x - Radius, 0, r.z1 - s) : new Vector3(r.x + Radius, 0, r.z0 + s);
            if (s < Half) return new Vector3(r.x - Radius, 0, r.z1 - s);
            s -= Half;
            if (s > Arc) return new Vector3(r.x + Radius, 0, TurnAt + s - Arc);
            float a = s / Radius;
            return new Vector3(r.x - Mathf.Cos(a) * Radius, 0, TurnAt - Mathf.Sin(a) * Radius);
        }

        void Place(Ride r)
        {
            // İki dingil de yolu izler: uzun araç dönüşte savrulmaz.
            Vector3 front = On(r.lane, r.s + r.axles / 2), rear = On(r.lane, r.s - r.axles / 2);
            float scale = Mathf.Clamp01(Mathf.Min(r.s, Length - r.s) / Mathf.Max(1.5f, r.length / 2));
            r.t.localPosition = (front + rear) / 2 + Vector3.up * (CarShapes.Ground * (1 - scale));
            r.t.localRotation = Quaternion.LookRotation(rear - front);
            r.t.localScale = Vector3.one * scale;
        }

        void Drive(Ride r, float dt)
        {
            if (r.turn >= 0) { Maneuver(r, dt); return; }
            float want = Cruise, left = Length - r.s;
            if (site.road.turns)
            {
                if (r.s < Half) want = Mathf.Min(want, Slow(Half - r.s, TurnSpeed));
                else if (r.s < Half + Arc) want = TurnSpeed;
            }
            if (r.stop && !r.dropped)
            {
                left = Mathf.Min(left, Stop - r.s);
                if (left <= .001f && (r.wait += dt) >= DropOff) r.dropped = true;
            }
            if (r.bay != null) // park yerinin hizasında yavaşlar, döner
            {
                float to = TurnAtBay(r.bay) - r.s;
                if (to <= .02f) { r.turn = 0; r.v = Mathf.Min(r.v, Creep); Maneuver(r, dt); return; }
                want = Mathf.Min(want, Slow(to, Creep));
            }
            left = Yield(r, left);
            foreach (var o in rides)
            {
                if (o == r || o.lane != r.lane || o.s <= r.s) continue;
                float gap = (r.length + o.length) / 2 + Gap;
                if (site.road.turns && r.s < Half + Arc && o.s > Half) gap += Arc;
                left = Mathf.Min(left, o.s - r.s - gap);
            }
            left = Mathf.Max(0, left);
            want = Mathf.Min(want, Slow(left, 0));
            r.v = Mathf.MoveTowards(r.v, want, (want < r.v ? Brake * 3 : 2) * dt);
            float distance = Mathf.Min(left, r.v * dt);
            if (distance >= left) r.v = 0;
            r.s += distance;
            r.sound.Speed = r.v;
            foreach (var w in r.wheels) w.Rotate(-distance / r.radius * Mathf.Rad2Deg, 0, 0, Space.Self);
            Place(r);
        }
        /// left metre sonra en çok end hızında olmak için şimdi en çok bu hız.
        static float Slow(float left, float end) => left <= 0 ? end : Mathf.Max(.25f, Mathf.Sqrt(end * end + 2 * Brake * left));

        /// Farı yanan araçlar (#928): yoldakiler ve duraktakiler. Park yerine giren ya da oradan çıkan sayılmaz.
        internal void Lit(List<(Transform car, float length, float width)> into)
        {
            foreach (var r in rides) if (r.turn < 0) into.Add((r.t, r.length, r.width));
            foreach (var c in callers) into.Add((c.r.t, c.r.length, c.r.width));
        }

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
            if (Mathf.Abs(d.y) < .1f) p.y -= w.aside = Mathf.MoveTowards(w.aside, Aside(p), dt * .9f);
            w.body.transform.localPosition = new Vector3(p.x, -.05f, p.y);
            w.body.transform.localRotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 0);
            w.body.transform.localScale = Vector3.one * w.size;
            Blend(w, Mathf.Clamp01(Mathf.Min(w.s, all - w.s) / FadeOver));
        }

        /// Yaya yolun ucundaki bu kadar metrede saydamlaşır; boyu değişmez (#1170).
        const float FadeOver = 1.1f;
        void Blend(Walker w, float alpha)
        {
            bool faint = alpha < 1;
            if (faint && !w.cloth) { w.cloth = Instantiate(Resources.Load<Material>("Mats/BackdropSoft")); w.skin = PersonFigure.Outdoors(w.cloth); }
            if (faint != w.faint)
            {
                w.faint = faint;
                foreach (var r in w.body.GetComponentsInChildren<Renderer>(true))
                    if (!faint) Dress(r);
                    else if (r is SkinnedMeshRenderer) r.sharedMaterial = w.skin;
                    else if (r is MeshRenderer m) { var all = m.sharedMaterials; System.Array.Fill(all, w.cloth); m.sharedMaterials = all; }
            }
            if (!faint) return;
            var c = paint.GetColor(Base); c.a = alpha;
            foreach (var m in new[] { w.cloth, w.skin }) { m.SetColor(Base, c); m.SetColor(Emission, paint.GetColor(Emission)); }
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
                Lot(dt);
                Stopping(dt);
                Delivery(dt);
                for (int i = rides.Count - 1; i >= 0; i--)
                {
                    var r = rides[i];
                    Drive(r, dt);
                    if (r.bay != null || r.s < Length) continue; // park eden araba listeden kendisi çıkar
                    Kill(r.t.gameObject);
                    rides.RemoveAt(i);
                }
                if (site.road != null && Game.I?.Skipping != true)
                {
                    Arrivals();
                    if (pendingLimo && !Honoured) AddCar(); // yol doluysa bir fazlası olur, sıra beklemez
                }
                if ((next -= dt) <= 0 && Game.I?.Skipping != true)
                {
                    var dice = Random.state;
                    Random.InitState((int)(clock * 1000) + 17);
                    if (site.road == null) CallCar(); else if (rides.Count < MostCars && !clear) AddCar();
                    next = site.road == null ? Random.Range(9f, 16f) : Random.Range(4f, 8f);
                    Random.state = dice;
                }
                foreach (var w in walkers) Walk(w, dt);
                for (int i = 0; i < waves.Count; i++) waves[i].localPosition = new Vector3(Mathf.Sin(clock * .5f + i * 2) * .4f, Mathf.Sin(clock * 1.3f + i * 2.1f) * .012f, Mathf.Sin(clock * .8f + i * 2.1f) * .55f);
                if (foam) foam.localPosition = new Vector3(0, 0, .3f + Mathf.Sin(clock * .9f) * .3f);
                for (int i = 0; i < boats.Count; i++) Rock(i);
                foreach (var g in gulls) Fly(g, dt);
                StepSteam();
                StepSnowFight();
                StepPoliceHorn(dt);
            }
            else if (snowFightRoot) StepSnowFight();
        }

        /// Limanın yolundan sıradan bir araba geçer. Gece yol devriyenindir: yalnız devriyenin daha gelmediği ilk gecelerde.
        static void CallCar()
        {
            if (Game.I is not { } g || !Street.I || Street.I.Busy || !GameMode.HasStreet) return;
            if (g.Phase == Phase.Day || g.Phase == Phase.Night && g.Night < PoliceNumbers.FirstPatrol) Street.I.Send(false, PoliceNumbers.CarSpeed);
        }

        static readonly int Base = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");
        /// Işıkların rengi: ampuller sırayla yanar, denizdeki yansıma yalnız gece ve titreyerek görünür.
        public void Light(Color now, float night, float dawn = 0)
        {
            dusk = night;
            float k = Mathf.SmoothStep(0, 1, Mathf.PingPong(clock / Blink, 1) * 3 - 1);
            bulbs[0].SetColor(Base, now * Mathf.Lerp(Off, 1.5f, k));
            bulbs[1].SetColor(Base, now * Mathf.Lerp(1.5f, Off, k));
            if (glints && glints.gameObject.activeSelf != night > .02f) glints.gameObject.SetActive(night > .02f); // gündüz siyah çizgi olmasın
            if (people) { people.SetColor(Base, paint.GetColor(Base)); people.SetColor(Emission, paint.GetColor(Emission)); }
            shine.SetColor(Base, now * (night * 1.7f * (.55f + .3f * Mathf.Sin(clock * 2.3f) + .15f * Mathf.Sin(clock * 5.1f))));
            if (iskembeciLight) iskembeciLight.intensity = Mathf.Max(night, dawn * .9f) * (2.6f + .22f * Mathf.Sin(clock * 4.3f));
            if (laundromatLight) laundromatLight.intensity = Mathf.Max(night, dawn * .7f) * 2.4f;
        }
    }
}

namespace Casino
{
    public partial class PersonBody
    {
        // Şarkıcının salınımı sürer, sol el sapta, sağ el tellerde.
        internal void Strum(Transform guitar, float time)
        {
            t = time;
            cur = Target();
            var hip = new Vector3(0, HipHeight + cur.y + FigureLift(cur), cur.z);
            var turn = Quaternion.Euler(cur.hips) * Quaternion.Euler(cur.torso);
            Vector3 Grip(Vector3 p) => hip + turn * (guitar.localPosition + guitar.localRotation * p);
            Arm(ref cur, false, Grip(new Vector3(-.31f, 0, .025f)), .5f, -1);
            Arm(ref cur, true, Grip(new Vector3(0, .046f * Mathf.Sin(t * 11), .068f)), 1, -.4f);
            askL = HandShape.Fist;
            askR = HandShape.Pinch;
            Apply();
        }

        // Kartopu atan gencin kol ve gövde hareketi.
        internal void ThrowSnowball(float time, float swing)
        {
            t = time;
            cur = Target();
            var hip = new Vector3(0, HipHeight + cur.y + FigureLift(cur), cur.z);
            var turn = Quaternion.Euler(cur.hips) * Quaternion.Euler(cur.torso);
            Arm(ref cur, true, hip + turn * new Vector3(.22f, .24f + .28f * Mathf.Sin(swing * Mathf.PI), .35f * swing), 1, -.3f);
            askL = HandShape.Fist;
            askR = HandShape.Pinch;
            Apply();
        }

        internal void DuckSnowball(float time, float duck)
        {
            t = time;
            cur = Target();
            cur.y -= duck * .08f;
            cur.torso.x += duck * 14f;
            Apply();
        }
    }
}
