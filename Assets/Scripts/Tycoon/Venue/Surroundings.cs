using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Binanın çevresi (#419): liman, çarşı ya da sahil. Yalnız görüntüdür: çarpışması yok, tıklanmaz, yürüme ağına girmez, gölge düşürmez.
    /// Solukluğu gerçek saydamlık değildir: renk arka planın rengiyle karışır. Sonuç aynı görünür ama parçalar birbirinin içinden geçmez, sıralama ve çizim bedeli de olmaz.
    /// Street (sahnede durur) kendisi ekler. Şekiller SurroundingShapes'te.
    public class Surroundings : MonoBehaviour
    {
        public static Surroundings I;
        /// Hız ölçümü çevreyi kapatıp yeniden ölçer.
        public static bool Off;

        /// Parçaların ne kadarı kendi rengi: zemin, alçak eşya, arkadaki yapılar, ışıklar. Kalanı arka plan.
        const float Sea = .5f, Ground = .46f, Props = .66f, Tall = .36f, Glow = .5f;
        /// Gece arka plan koyudur, aynı pay fazla parlak kalır: payların bu kadarı kullanılır.
        const float ByNight = .55f;
        /// Su gece de kendi mavisidir: kulübün ve kumarhanenin kararan arka planı dünyanın kenarı gibi görünmesin (#692).
        const float SeaByNight = .7f;
        /// Yanan camlar ve lambalar gündüz bu kadar parlar.
        const float GlowByDay = .45f;

        static readonly int Base = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");

        /// İtibara göre çevre canlılık basamağı (0-3): 30, 55, 80 eşikleri.
        public static int Step(float reputation) => reputation >= 80 ? 3 : reputation >= 55 ? 2 : reputation >= 30 ? 1 : 0;
        /// F1 geliştirici menüsü ve testler için itibar basamağı önizlemesi (null: normal itibar).
        public static int? ForceStep;

        GameObject root;
        /// Çevrenin yapıları her açıda yerinde mi kalır (Site.open)?
        bool open;
        HostDesk desk;
        GameObject guardBooth;
        internal BoatLanding.Pier pier;
        BoatLanding landing;
        float replay = -1;

        internal void ReplayDocking()
        {
            if (pier != null && Game.I.Phase == Phase.Night) replay = 0;
        }

        void ShowBoat()
        {
            var g = Game.I;
            if (g.Phase != Phase.Night || replay >= 15) replay = -1;
            bool preview = replay >= 0;
            var boat = g.Find<BoatNight>();
            bool visible = !g.Skipping && (preview || boat?.Docked == true && g.Phase is Phase.Night or Phase.Closing or Phase.Report);
            if (visible && landing == null) landing = new BoatLanding(root.transform, life, pier);
            if (landing == null) return;
            landing.Show(visible, preview ? replay : g.Clock, g.Find<NightShift>()?.Sim?.Plan.cruise ?? 0);
            if (preview) replay += Time.unscaledDeltaTime;
        }
        readonly GameObject[] tall = new GameObject[4];
        GameObject town;
        readonly GameObject[,] windows = new GameObject[4, 3];
        readonly GameObject[] stepLayers = new GameObject[3];
        readonly List<Light> lamps = new();
        readonly List<(Material mat, float share, float night)> faded = new();
        /// Şafakta su göğün rengini alır; karaya bu toprak rengi düşer, yoksa bütün sokak pembeleşir (#831).
        static readonly Color DawnLand = new(.3f, .2f, .18f);
        /// Kapıdan salona dolan sabah ışığı (#917): yere düşen pembe şerit ve kapıdan geçenlere vuran hafif ışık.
        Light morning;
        Material strip;
        /// Şeridin boyu ve kapıdaki, salondaki yarı eni.
        const float StripLong = 8, StripNear = .62f, StripFar = 1.4f, StripMost = .72f;
        static readonly Color MorningPink = new(1, .5f, .42f);
        const float MorningPower = 22;
        Material sea, crest, soil;
        Rain weather;
        /// Biriken kar (#918, #1204): damların, tentelerin, arabaların ve ağaçların üstündeki örtü ile yerdeki kar. İlk kar yağınca kurulur, hesabı arka planda sürer.
        /// capSoft: kar tutarken ve erirken saydam, yattıktan sonra cap.
        Material cap, capSoft, sheet;
        readonly List<GameObject> caps = new();
        Task<(List<SnowCover.Cap> caps, SnowCover.Cap sheet, List<Color32[]> ground)> laying;
        // WebGL: iş parçacığı yok, kar hesabı her karede biraz yürütülür (SnowCover.Work)
        SnowCover.Work snowWork;
        System.Collections.IEnumerator snowRun;
        readonly System.Diagnostics.Stopwatch snowWatch = new();
        List<Transform> covered;
        /// Karın ne kadarı yerde (0-1).
        float laid;
        /// Hazır parçalar sahneye her karede bir tane konur.
        readonly Queue<System.Action> putting = new();
        internal bool SnowReady => caps.Count > 0 && putting.Count == 0;
        float dawn;
        Material glow;
        StreetLife life;
        internal void WhaleCar() { if (life) life.WhaleCar(); }
        internal void SendMafiaCar()
        {
            if (life && life.Cars >= 0 && siteHasRoad) { life.SendMafiaCar(); return; }
            if (Street.I) Street.I.Send(false, 2.4f);
        }
        bool siteHasRoad;
        internal void Bus(bool bus) { if (life) life.Call(bus, 0); }
        /// Galeri ve testler: sokağın hareketi.
        internal StreetLife Life => life;
        internal void FillLot() { if (life) life.FillLot(); }
        Color glowColor;
        string key;
        float night;

        static World W => World.I;
        static bool Wanted => !Off && GameMode.HouseEdge && !Game.I.OnBoat && Game.I.Venue is { } v && W && W.data == v.hall;

        void Awake() => I = this;
        void OnDestroy() { if (I == this) I = null; Clear(); }

        void LateUpdate()
        {
            bool want = Wanted;
            if (!want) { if (root) Clear(); return; }
            if (guardBooth)
            {
                bool wantBooth = Game.I?.Find<MafiaRetaliation>()?.Data.guardBooth == true;
                if (guardBooth.activeSelf != wantBooth) guardBooth.SetActive(wantBooth);
            }
            var r = W.data.room;
            float deep = HallPlan.DepthOf(W.data);
            float? dock = W.data.rooms.Find(z => z.Is(RoomKind.LoadingDoor)) is { } door ? door.x : null;
            string now = $"{Game.I.Venue.tier} {r.w} {r.d} {deep} {dock}";
            if (now != key) { Clear(); key = now; Build(VenueDefs.Of(Game.I.Venue.tier).district, r, deep, dock); }
            if (guardBooth)
            {
                bool wantBooth = Game.I?.Find<MafiaRetaliation>()?.Data.guardBooth == true;
                if (guardBooth.activeSelf != wantBooth) guardBooth.SetActive(wantBooth);
            }
            if (pier != null) ShowBoat();
            Show();
        }

        void Clear()
        {
            if (root) Destroy(root);
            guardBooth = null;
            siteHasRoad = false;
            foreach (var (m, _, _) in faded) Destroy(m);
            if (glow) Destroy(glow);
            if (strip) { Destroy(strip.mainTexture); Destroy(strip); Destroy(stripMesh); }
            foreach (var c in caps) if (c) Destroy(c.GetComponent<MeshFilter>().sharedMesh);
            if (sheet) Destroy(sheet.mainTexture);
            foreach (var m in new[] { cap, capSoft, sheet }) if (m) Destroy(m);
            caps.Clear();
            putting.Clear();
            (laying, covered, laid) = (null, null, 0); // yarım kalan hesap sahneye dokunmaz, sonucu atılır
            (snowWork, snowRun) = (null, null);
            faded.Clear();
            lamps.Clear();
            System.Array.Clear(windows, 0, windows.Length);
            System.Array.Clear(stepLayers, 0, stepLayers.Length);
            root = null;
            life = null;
            desk = null;
            pier = null;
            landing = null;
            replay = -1;
            glow = null;
            key = null;
        }

        void Build(District d, RoomData r, float deep, float? dock)
        {
            var site = new Site(r, deep) { dock = dock };
            SurroundingShapes.Build(d, site);
            open = site.open;
            pier = site.landing;
            root = new GameObject("Surroundings");
            root.transform.SetParent(transform, false);
            glow = Instantiate(Resources.Load<Material>("Mats/Glow"));
            glowColor = glow.GetColor(Base);
            Material ground = soil = Faded(Ground), props = Faded(Props);
            Spawn("Ground", site.ground, ground);
            Spawn("Water", site.water, sea = Faded(Sea, SeaByNight));
            Spawn("Props", site.props, props);
            var far = Faded(Tall);
            town = site.town.Empty ? null : Spawn("Town", site.town, far);
            for (int i = 0; i < 4; i++)
            {
                tall[i] = site.tall[i].Empty ? null : Spawn("Tall" + i, site.tall[i], far);
                if (!tall[i]) continue;
                for (int t = 0; t < 3; t++)
                {
                    if (site.windows[i, t].Empty) continue;
                    var w = Mats.Spawn("Windows" + t, site.windows[i, t], tall[i].transform, default, false);
                    w.GetComponent<MeshRenderer>().sharedMaterial = glow;
                    w.SetActive(false);
                    windows[i, t] = w;
                }
            }
            for (int t = 0; t < 3; t++)
            {
                if (site.steps[t].Empty) continue;
                stepLayers[t] = Spawn("Step" + (t + 1), site.steps[t], props);
                stepLayers[t].SetActive(false);
            }
            life = StreetLife.Of(root, site, crest = Faded(Ground), props, glow, System.Array.ConvertAll(tall, t => t ? t.transform : null));
            siteHasRoad = site.road != null;
            FrontQueue.Of(root, r => life.Dress(r));
            desk = HostDesk.Of(root, r => life.Dress(r)); // otelden inenler (#937)
            if (ModelFile.Get("guardbooth") is { } boothModel)
            {
                var k = new MeshKit();
                k.Model(boothModel, n => n is "B" ? Pal.WoodDark : n is "B2" ? Pal.WoodMid : System.Enum.TryParse<Pal>(n, out var p) ? p : Pal.Charcoal);
                float bx = HallPlan.DoorX(W.data) - RoomView.T - .9f;
                float bz = -(Game.I.Venue.tier == 1 ? 3.25f : 5.15f);
                guardBooth = Mats.Spawn("GuardBooth", k, root.transform, new Vector3(bx, 0, bz), false);
                guardBooth.transform.localRotation = Quaternion.Euler(0, 90, 0);
                StreetLife.Fade(guardBooth.GetComponent<MeshRenderer>(), props, glow);
                guardBooth.SetActive(Game.I?.Find<MafiaRetaliation>()?.Data.guardBooth == true);
            }
            weather = Rain.Of(root, site);
            weather.Follow(site, life, StreetAdverts.Of(root, site, System.Array.ConvertAll(tall, t => t ? t.transform : null), r => life.Dress(r))); // ıslak yolda tabela, far ve afiş izleri (#928)
            foreach (var at in site.lamps)
            {
                var l = new GameObject("Lamp").AddComponent<Light>();
                l.transform.SetParent(root.transform, false);
                l.transform.localPosition = at;
                l.type = LightType.Point;
                l.color = Palette.Get(Pal.GlowWarm);
                l.range = 4.6f;
                l.shadows = LightShadows.None;
                lamps.Add(l);
            }
            float doorAt = HallPlan.DoorX(W.data), front = doorAt - (Game.I.Venue.tier == 1 ? 1.2f : 2.25f); // Pavement ile aynı çizgi
            trodden.Clear(); trodden.AddRange(site.walks); trodden.Add((new(front, -Away), new(front, Away))); trodden.Add((new(doorAt, 0), new(site.road != null ? site.road.x : site.harborRoad, 0)));
            morning = new GameObject("Morning").AddComponent<Light>();
            morning.transform.SetParent(root.transform, false);
            var door = new Vector3(HallPlan.DoorX(W.data), 0, 0);
            morning.transform.localPosition = door + new Vector3(-3.4f, 1.9f, 0);
            morning.transform.rotation = Quaternion.LookRotation(door + new Vector3(4.6f, 0, 0) - morning.transform.localPosition);
            (morning.type, morning.color, morning.range, morning.shadows) = (LightType.Spot, MorningPink, 15, LightShadows.None);
            (morning.spotAngle, morning.innerSpotAngle, morning.enabled) = (22, 12, false);
            strip = Strip(door);
        }

        /// Yerdeki şerit: kapıda parlak, içeri doğru genişler ve erir. Yerin hemen üstündedir, eşyalar onu örter.
        Material Strip(Vector3 door)
        {
            const int w = 64, h = 32;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float along = x / (w - 1f), side = Mathf.Abs(y / (h - 1f) * 2 - 1);
                    float edge = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.75f - .55f * along, 1, side)); // uzaklaştıkça kenarı yumuşar
                    t.SetPixel(x, y, new Color(1, 1, 1, edge * Mathf.Pow(1 - along, 1.2f)));
                }
            t.Apply(false, true);
            var m = Instantiate(Resources.Load<Material>("Mats/Overlay"));
            m.mainTexture = t;
            var mesh = stripMesh = new Mesh { name = "MorningStrip" };
            const int steps = 8; // yamuk tek dörtgen olsa doku kırılırdı
            var at = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps, half = Mathf.Lerp(StripNear, StripFar, u);
                foreach (int e in new[] { -1, 1 }) { at.Add(new Vector3(u * StripLong, 0, e * half)); uv.Add(new Vector2(u, e * .5f + .5f)); }
                if (i < steps) { int k = i * 2; tri.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 }); }
            }
            mesh.SetVertices(at); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateNormals();
            var g = new GameObject("MorningStrip");
            g.transform.SetParent(morning.transform.parent, false);
            g.transform.localPosition = door + Vector3.up * .03f;
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>();
            (r.sharedMaterial, r.shadowCastingMode, r.receiveShadows, r.enabled) = (m, UnityEngine.Rendering.ShadowCastingMode.Off, false, false);
            stripShown = r;
            return m;
        }
        MeshRenderer stripShown; Mesh stripMesh;

        /// Backdrop.mat, Palette'in ışıması açık hâli (CasinoSetup üretir): kendi rengi share kadar kısılır, eksiği arka planın rengi ışıma olarak tamamlar.
        Material Faded(float share, float night = ByNight)
        {
            var m = Instantiate(Resources.Load<Material>("Mats/Backdrop"));
            faded.Add((m, share, night));
            return m;
        }
        GameObject Spawn(string name, MeshKit kit, Material m)
        {
            var g = Mats.Spawn(name, kit, root.transform, default, false);
            var r = g.GetComponent<MeshRenderer>();
            var all = r.sharedMaterials;
            for (int i = 0; i < all.Length; i++) all[i] = all[i] == Mats.Of(Sub.Glow) ? glow : m;
            r.sharedMaterials = all;
            return g;
        }

        /// Renkler arka planla birlikte değişir; kameranın önünde kalan yanın yüksek yapıları gizlenir (limanda gizlenmez).
        void Show()
        {
            if (!IsoCamera.I) return;
            var bg = IsoCamera.I.cam.backgroundColor.linear;
            night = Mathf.MoveTowards(night, Mood.I && !Mood.I.day ? 1 : 0, Time.unscaledDeltaTime * .9f);
            dawn = Mathf.MoveTowards(dawn, Mood.I ? Mood.I.dawn : 0, Time.unscaledDeltaTime * .9f);
            var land = Color.Lerp(bg, DawnLand.linear, dawn);
            foreach (var (m, day, dark) in faded)
            {
                float share = day * Mathf.Lerp(1, dark, night * (1 - .4f * dawn)) * (m == sea ? 1 - .78f * dawn : 1), g = Mathf.LinearToGammaSpace(share);
                var rest = (m == sea ? bg : m == crest ? Color.Lerp(bg, Color.white, .45f * dawn) : land) * (1 - share); // dalga uçları şafağı yansıtır
                if (m == soil && (weather.Wet > 0 || weather.White > 0))
                {
                    // ıslak zemin koyulaşır, karlı zemin beyaza çalar; çizgileri ve taşları yine seçilir
                    g *= (1 - .24f * weather.Wet) * (1 - SnowOnGround * laid);
                    rest = Color.Lerp(rest * (1 - .16f * weather.Wet), SnowLight * .7f, SnowOnGround * laid);
                }
                m.SetColor(Base, new Color(g, g, g));
                m.SetColor(Emission, rest);
            }
            ShowCaps();
            int step = ForceStep ?? (Game.I != null ? Step(Game.I.Get(Stat.Reputation)) : 0);
            bool streetOut = CityBlackout.StreetDark;
            float lamp = streetOut ? 0 : night * (1 - dawn); // sokak lambaları şafakta ve şehir kesintisinde söner
            var lit = streetOut ? Color.black : glowColor * (Glow * Mathf.Lerp(GlowByDay, 1 + step * .06f, lamp));
            glow.SetColor(Base, lit);
            if (life) life.Light(lit, lamp, dawn);
            if (life && life.Kiosk) life.ShowPlaza(lamp, Rain.Active, Rain.Winter);
            float lampBoost = 1 + step * .14f;
            foreach (var l in lamps) l.intensity = 4 * lamp * lampBoost;
            float doorX = HallPlan.DoorX(W.data);
            if (stripShown.transform.localPosition.x != doorX)
            {
                stripShown.transform.localPosition = new Vector3(doorX, .03f, 0);
                morning.transform.localPosition = new Vector3(doorX - 3.4f, 1.9f, 0);
            }
            morning.intensity = MorningPower * Mathf.SmoothStep(0, 1, dawn);
            morning.enabled = stripShown.enabled = dawn > .01f;
            strip.SetColor(Base, new Color(MorningPink.r, MorningPink.g + .12f, MorningPink.b + .08f, StripMost * Mathf.SmoothStep(0, 1, dawn)));
            for (int i = 0; i < 4; i++)
            {
                if (tall[i]) tall[i].SetActive(open || W.room.IsHigh(i));
                for (int t = 0; t < 3; t++) if (windows[i, t]) windows[i, t].SetActive(step == t + 1);
            }
            for (int t = 0; t < 3; t++) if (stepLayers[t]) stepLayers[t].SetActive(step >= t + 1);
        }

        // ---------- biriken kar (#918, #1204) ----------
        /// Kar örtüsünün altındaki zemin bu kadar ağarır; gerisi yerdeki karın resmidir.
        const float SnowOnGround = .16f;
        /// Karın tutma ve erime süresi, saniye.
        const float LayTime = 1.6f;
        Color SnowLight => Color.Lerp(Rain.SnowTint(night).linear, DawnLand.linear * 1.6f, .5f * dawn);

        void ShowCaps()
        {
            if (putting.Count > 0) putting.Dequeue()();
            else if (weather.White > 0 && caps.Count == 0)
            {
                if (snowRun != null)
                {
                    if (StepSnow())
                    {
                        laying = Task.FromResult((snowWork.caps, snowWork.sheet, snowWork.ground));
                        (snowWork, snowRun) = (null, null);
                    }
                }
                else if (laying == null) StartLaying();
                else if (laying.IsCompleted) PutSnow();
            }
            laid = Mathf.MoveTowards(laid, SnowReady ? weather.White : 0, Time.unscaledDeltaTime / LayTime);
            bool on = laid > .005f, full = laid > .995f;
            foreach (var c in caps)
            {
                if (!c) continue;
                if (c.activeSelf != on) c.SetActive(on);
                var r = c.GetComponent<MeshRenderer>(); if (r.sharedMaterial != sheet) r.sharedMaterial = full ? cap : capSoft;
            }
            if (!on) return;
            var glow = SnowLight * .5f; float share = Mathf.Lerp(.92f, .52f, night), soft = Mathf.SmoothStep(0, 1, laid);
            cap.SetColor(Base, Color.white * share); cap.SetColor(Emission, glow);
            capSoft.SetColor(Base, new Color(share, share, share, soft)); capSoft.SetColor(Emission, glow);
            var lie = Rain.SnowTint(night); lie = Color.Lerp(lie, DawnLand * 1.6f, .5f * dawn); lie.a = soft; sheet.SetColor(Base, lie);
        }
        /// Şekiller burada okunur, gerisi arka planda hesaplanır: ilk kar yağınca oyun takılmaz.
        void StartLaying()
        {
            covered = new();
            void Cover(Transform t) { if (t) covered.Add(t); }
            Cover(root.transform.Find("Props")); foreach (var t in tall) if (t) Cover(t.transform); if (town) Cover(town.transform);
            int still = covered.Count; if (life) Cover(life.Kiosk); // büfe kendi yerinde çizilir, ötekilerle ölçüsü tutmaz
            var shapes = covered.ConvertAll(t => new SnowCover.Shape(t.GetComponent<MeshFilter>().sharedMesh));
            var ground = new List<SnowCover.Shape> { new(root.transform.Find("Ground").GetComponent<MeshFilter>().sharedMesh) };
            if (weather.RoadShape is { } road) ground.Add(new(road));
            var walks = new List<(Vector2, Vector2)>(trodden); var all = ground.ToArray();
            if (WebGLCompat.On)
            {
                // WebGL'de Task.Run ve Parallel.For tarayıcıyı kilitler: hesap her karede biraz yürür, oyun donmaz
                snowWork = new SnowCover.Work(shapes.ToArray(), still, all, walks);
                snowRun = snowWork.Run();
                return;
            }
            laying = Task.Run(() =>
            {
                var shelter = new SnowCover.Shelter(shapes.GetRange(0, still).ToArray()); var made = new SnowCover.Cap[shapes.Count];
                Parallel.For(0, made.Length, SnowCover.Calm, i => made[i] = SnowCover.Lay(shapes[i], i < still ? shelter : null));
                return (new List<SnowCover.Cap>(made), SnowCover.Sheet(all), SnowCover.Ground(all, walks));
            });
        }

        /// WebGL: kar hesabından bu karede en çok ~4 ms yürütür; bitince true.
        bool StepSnow()
        {
            snowWatch.Restart();
            while (snowRun.MoveNext())
                if (snowWatch.Elapsed.TotalMilliseconds >= 4) return false;
            return true;
        }
        void PutSnow()
        {
            if (laying.IsFaulted) { Debug.LogException(laying.Exception); laying = Task.FromResult((new List<SnowCover.Cap>(), new SnowCover.Cap(), (List<Color32[]>)null)); return; }
            var (made, flat, ground) = laying.Result; if (ground == null) return;
            cap = Instantiate(Resources.Load<Material>("Mats/Backdrop")); capSoft = Instantiate(Resources.Load<Material>("Mats/BackdropSoft"));
            sheet = Instantiate(Mats.Overlay); sheet.renderQueue = 2600; // gölgelerin, camların ve yağışın altında
            putting.Enqueue(() => sheet.mainTexture = SnowCover.ToTexture(ground));
            void Put(string name, Transform on, Mesh mesh, Material m)
            {
                var g = new GameObject(name); g.transform.SetParent(on, false); g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = g.AddComponent<MeshRenderer>(); (r.sharedMaterial, r.shadowCastingMode, r.receiveShadows) = (m, UnityEngine.Rendering.ShadowCastingMode.Off, false);
                (r.lightProbeUsage, r.reflectionProbeUsage) = (UnityEngine.Rendering.LightProbeUsage.Off, UnityEngine.Rendering.ReflectionProbeUsage.Off);
                g.SetActive(false); caps.Add(g);
            }
            for (int i = 0; i < made.Count; i++)
            {
                var (on, shape) = (covered[i], made[i]);
                if (shape.tri.Count > 0) putting.Enqueue(() => { if (on) Put("SnowCap", on, shape.ToMesh(), capSoft); });
            }
            putting.Enqueue(() => { var lie = flat.ToMesh(); lie.name = "GroundSnow"; lie.SetUVs(0, flat.at.ConvertAll(SnowCover.GroundUV)); Put("GroundSnow", root.transform, lie, sheet); });
            (laying, covered, snowWork, snowRun) = (null, null, null, null);
        }
        /// Karın ezildiği yollar: yayaların çizgileri, kapının önü ve kapıdan yola inen geçit.
        readonly List<(Vector2 a, Vector2 b)> trodden = new();

        // ---------- kaldırımdan gelen ve giden müşteri ----------
        /// Kapının önündeki kaldırım: yürünen çizgi (x) ve müşterinin göründüğü uzaklık. Çevre yoksa false.
        static bool Pavement(out float x)
        {
            x = 0;
            if (!I || !I.root) return false;
            // kulüpte ve kumarhanede kordonun dışından, arka odada kapıyla sokağın arasından
            x = HallPlan.DoorX(W.data) - (Game.I.Venue.tier == 1 ? 1.2f : 2.25f);
            return true;
        }
        const float Away = 4.4f;

        /// Yeni gelen müşteriyi kaldırıma koyar: oradan kapının hizasına yürür, sonra girer.
        public static void Arrive(Agent a, bool cruise = false)
        {
            bool ashore = cruise && I && I.pier != null && Game.I.Phase == Phase.Night && !Game.I.OnBoat && Game.I.Find<BoatNight>()?.Docked == true;
            if (!Pavement(out float x) && !ashore) return;
            float side = Random.value < .5f ? -1 : 1, away = Random.Range(Away - .5f, Away + .5f);
            if (ashore) I.pier.Ashore(a);
            else if (I.desk && I.desk.Take(a, x)) { } // otelden iner, host masasına uğrar (#937)
            else if (I.life && I.life.GetOut(out var from, out var way)) // arabasından (#922), otobüsten ya da taksiden (#925) iner
            {
                a.ComeFrom(from, new Vector2(x, way[^1].y), way);
                I.life.Watch(a.transform);
            }
            else a.ComeFrom(new Vector2(x, side * away), new Vector2(x, side * .35f));
            if (Rain.Active && a.body && a.body.torso)
                a.gameObject.AddComponent<GuestUmbrella>().Init(a, HallPlan.DoorX(W.data) - .25f);
            else if (Rain.Winter && a.body && a.body.torso) a.gameObject.AddComponent<GuestWarm>().Init(a, HallPlan.DoorX(W.data) - .25f);
        }
        /// Kapıdan çıkan müşteri otoparktaki arabasına (#922) ya da duraktaki araca (#925) yürür ve biner, yer yoksa kaldırımda uzaklaşır. Yolu yalnız burası seçer. Hesaptan ve kalabalıktan çıkmıştır: gece onu beklemez.
        public static bool WalkOff(Agent a)
        {
            if (!Pavement(out float x)) return false;
            if (a.thrown != Throw.None) { a.gameObject.AddComponent<ThrownGuest>().Go(a, I.root.transform); return true; }
            if (Rain.Winter) Rain.DressWarm(a.body, a.GetHashCode(), null, new());
            if (Rain.Active && Game.I.Venue.tier == 1 && a.body.torso) Rain.MakeUmbrella(a.body.torso, null, a.GetHashCode()); // durakta ıslanmasın (#925)
            float z = Random.value < .5f ? -Away : Away;
            var p = a.gameObject.AddComponent<Passer>();
            if (I.life && I.life.GetIn(x, out var way, out var wait, out var sit))
            {
                p.Go(a, I.root.transform, way, wait, sit);
                I.life.Watch(p.transform);
            }
            else p.Go(a, I.root.transform, new() { new(x, Mathf.Sign(z) * .35f), new(x, z) });
            return true;
        }

        // ---------- kapıdan atılan hileci (#1210) ----------
        /// Kapının önünde atılacak bir kaldırım var mı?
        internal static bool Throwable => Pavement(out _);
        /// Testlerde çevre çizilmez, yalnız yeri vardır.
        internal void UseRoot(GameObject g) => root = g;
        /// Kaldırıma bu kadar yandan düşer; uçarken ve yuvarlanırken kimseye bu kadardan yakın geçmez.
        const float LandSide = .5f, FlyRoom = .42f, RollRoom = .5f;

        /// Atılanın düşeceği yer. İki yandan boş olanı seçer; ikisi de doluysa false.
        internal static bool Landing(Agent who, Agent guard, out Vector2 at)
        {
            at = default;
            if (!Pavement(out float x)) return false;
            float first = Random.value < .5f ? -1 : 1;
            foreach (float side in new[] { first, -first })
            {
                Vector2 spot = at = new Vector2(x, side * LandSide), last = spot + new Vector2(0, side * (ThrownGuest.RollLong + .2f));
                bool clear = true;
                bool Near(Vector2 p) => FromLine(p, who.Pos, spot) < FlyRoom || FromLine(p, spot, last) < RollRoom;
                foreach (var o in Crowd.I.all)
                {
                    if (!o || o == who || o == guard || o.Unborn) continue;
                    // yürüyenin yarım ve bir saniye sonra olacağı yer de boş olmalı
                    bool walks = o.body.act is Act.Walk or Act.Serve;
                    if (Near(o.Pos2) || walks && (Near(o.Pos2 + o.Heading * .5f) || Near(o.Pos2 + o.Heading))) { clear = false; break; }
                }
                if (clear) foreach (var p in I.root.GetComponentsInChildren<PersonBody>()) if (Near(new Vector2(p.transform.position.x, p.transform.position.z))) { clear = false; break; }
                if (clear) return true;
            }
            return false;
        }
        /// p'nin a-b çizgisine uzaklığı.
        static float FromLine(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-4f, d.sqrMagnitude))).magnitude;
        }

        /// Üstünü silkeleyen, düştüğü yandan topallayarak uzaklaşır.
        internal static void LimpAway(PersonBody body, Vector2 at, float side)
        {
            if (!Pavement(out float x)) { Destroy(body.gameObject); return; }
            float aside = x - (Game.I.Venue.tier == 1 ? .45f : .8f); // bekleyenlerin içinden değil, yanından
            body.Toss(PersonBody.TossPose.Limp);
            body.gameObject.AddComponent<Passer>().Go(body, at, I.root.transform, new() { new(aside, at.y + side * .6f), new(aside, side * Away) }, pace: 1.2f);
        }
    }

    /// Mekândan çıkmış müşteri: verilen yolu yürür, sonunda küçülüp kaybolur ya da arabasına biner.
    public class Passer : MonoBehaviour
    {
        PersonBody body;
        List<Vector2> way;
        int next;
        System.Func<int, bool> hold;
        System.Action done;
        Vector2 at;
        float yaw, speed, size;

        /// wait: kaçıncı noktada olduğunu alır, doğru dediği sürece orada bekler. done: yolun sonunda bir kez çağrılır.
        public void Go(Agent a, Transform parent, List<Vector2> path, System.Func<int, bool> wait = null, System.Action end = null)
        {
            Go(a.body, a.Pos, parent, path, wait, end);
            if (GetComponent<Collider>() is { } c) Destroy(c);
            Destroy(a);
        }
        /// Kalabalıktan çoktan çıkmış olan için. pace: olağan yürüyüşün kaç katı.
        internal void Go(PersonBody who, Vector2 from, Transform parent, List<Vector2> path, System.Func<int, bool> wait = null, System.Action end = null, float pace = 1)
        {
            (body, at, way, hold, done) = (who, from, path, wait, end);
            yaw = transform.eulerAngles.y;
            size = transform.localScale.x;
            speed = 1.15f * pace * W.data.people.speed;
            transform.SetParent(parent, true);
        }
        static World W => World.I;

        void Update() => Step(Sim.Dt);
        /// Bir kare. Testler zamanı buradan ilerletir.
        internal void Step(float dt)
        {
            if (dt <= 0) return;
            var d = way[next] - at;
            if (d.magnitude < .05f)
            {
                if (hold?.Invoke(next) == true)
                {
                    (body.act, body.walkSpeed) = (Act.Idle, 0);
                    yaw = Mathf.LerpAngle(yaw, -90, 1 - Mathf.Exp(-6 * dt)); // yola bakar
                    transform.rotation = Quaternion.Euler(0, yaw, 0);
                    return;
                }
                if (++next >= way.Count) { done?.Invoke(); if (Application.isPlaying) Destroy(gameObject); else DestroyImmediate(gameObject); return; }
                d = way[next] - at;
            }
            var dir = d.normalized;
            float step = Mathf.Min(d.magnitude, speed * dt);
            at += dir * step;
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 1 - Mathf.Exp(-9 * dt));
            body.act = Act.Walk;
            body.seated = false;
            body.walkSpeed = speed;
            body.Step(step, 0);
            transform.SetPositionAndRotation(new Vector3(at.x, 0, at.y), Quaternion.Euler(0, yaw, 0));
            transform.localScale = Vector3.one * (size * (next == way.Count - 1 ? Mathf.Clamp01((way[next] - at).magnitude / .5f + .05f) : 1));
        }
    }
}
