using System.Collections.Generic;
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

        GameObject root;
        readonly GameObject[] tall = new GameObject[4];
        readonly GameObject[,] windows = new GameObject[4, 3];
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
        Material sea, crest;
        float dawn;
        Material glow;
        StreetLife life;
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
            var r = W.data.room;
            float deep = HallPlan.DepthOf(W.data);
            string now = $"{Game.I.Venue.tier} {r.w} {r.d} {deep}";
            if (now != key) { Clear(); key = now; Build(VenueDefs.Of(Game.I.Venue.tier).district, r, deep); }
            Show();
        }

        void Clear()
        {
            if (root) Destroy(root);
            foreach (var (m, _, _) in faded) Destroy(m);
            if (glow) Destroy(glow);
            if (strip) { Destroy(strip.mainTexture); Destroy(strip); Destroy(stripMesh); }
            faded.Clear();
            lamps.Clear();
            System.Array.Clear(windows, 0, windows.Length);
            root = null;
            life = null;
            glow = null;
            key = null;
        }

        void Build(District d, RoomData r, float deep)
        {
            var site = new Site(r, deep);
            SurroundingShapes.Build(d, site);
            root = new GameObject("Surroundings");
            root.transform.SetParent(transform, false);
            glow = Instantiate(Resources.Load<Material>("Mats/Glow"));
            glowColor = glow.GetColor(Base);
            Material ground = Faded(Ground), props = Faded(Props);
            Spawn("Ground", site.ground, ground);
            Spawn("Water", site.water, sea = Faded(Sea, SeaByNight));
            Spawn("Props", site.props, props);
            var far = Faded(Tall);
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
            life = StreetLife.Of(root, site, crest = Faded(Ground), props, glow, System.Array.ConvertAll(tall, t => t ? t.transform : null));
            FrontQueue.Of(root, r => life.Dress(r));
            Rain.Of(root, site);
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

        /// Renkler arka planla birlikte değişir; kameranın önünde kalan yanın yüksek yapıları gizlenir.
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
                m.SetColor(Base, new Color(g, g, g));
                m.SetColor(Emission, (m == sea ? bg : m == crest ? Color.Lerp(bg, Color.white, .45f * dawn) : land) * (1 - share)); // dalga uçları şafağı yansıtır
            }
            int step = Game.I != null ? Step(Game.I.Get(Stat.Reputation)) : 0;
            float lamp = night * (1 - dawn); // sokak lambaları şafakta söner
            var lit = glowColor * (Glow * Mathf.Lerp(GlowByDay, 1 + step * .06f, lamp));
            glow.SetColor(Base, lit);
            if (life) life.Light(lit, lamp);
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
                if (tall[i]) tall[i].SetActive(W.room.IsHigh(i));
                for (int t = 0; t < 3; t++) if (windows[i, t]) windows[i, t].SetActive(step == t + 1);
            }
        }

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
        public static void Arrive(Agent a)
        {
            if (!Pavement(out float x)) return;
            float side = Random.value < .5f ? -1 : 1;
            a.ComeFrom(new Vector2(x, side * Random.Range(Away - .5f, Away + .5f)), new Vector2(x, side * .35f));
            if (Rain.Active && a.body && a.body.torso)
                a.gameObject.AddComponent<GuestUmbrella>().Init(a, HallPlan.DoorX(W.data) - .25f);
        }
        /// Kapıdan çıkan müşteri kaldırımda uzaklaşır. Hesaptan ve kalabalıktan çıkmıştır: gece onu beklemez.
        public static bool WalkOff(Agent a)
        {
            if (!Pavement(out float x)) return false;
            a.gameObject.AddComponent<Passer>().Go(a, I.root.transform, x, Random.value < .5f ? -Away : Away);
            return true;
        }
    }

    /// Mekândan çıkmış, kaldırımda uzaklaşan müşteri. Yolun sonunda küçülüp kaybolur.
    public class Passer : MonoBehaviour
    {
        PersonBody body;
        Vector2 at, corner, end;
        float yaw, speed, size, gone;
        bool turned;

        public void Go(Agent a, Transform parent, float x, float z)
        {
            body = a.body;
            at = a.Pos;
            corner = new Vector2(x, Mathf.Sign(z) * .35f);
            end = new Vector2(x, z);
            yaw = transform.eulerAngles.y;
            size = transform.localScale.x;
            speed = 1.15f * W.data.people.speed;
            transform.SetParent(parent, true);
            if (GetComponent<Collider>() is { } c) Destroy(c);
            Destroy(a);
        }
        static World W => World.I;

        void Update()
        {
            float dt = Sim.Dt;
            if (dt <= 0) return;
            var to = turned ? end : corner;
            var d = to - at;
            if (d.magnitude < .05f)
            {
                if (turned) gone = 1;
                turned = true;
                if (gone >= 1) { Destroy(gameObject); return; }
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
            transform.localScale = Vector3.one * (size * (turned ? Mathf.Clamp01((end - at).magnitude / .5f + .05f) : 1));
        }
    }
}
