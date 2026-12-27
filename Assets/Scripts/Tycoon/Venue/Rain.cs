using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Casino.Tycoon
{
    /// Gece yağmuru (#822): çizgiler (tek mesh, salonun dışında), ıslak yol yansımaları ve kısık döngülü ses.
    /// Yalnız görüntüdür: müşteri sayısına, paraya, kayda ve oyun zarlarına karışmaz.
    public class Rain : MonoBehaviour
    {
        public const int MaxStreaks = 260, LessStreaks = MaxStreaks / 4;
        /// En yüksek yağmur sesi. Çok kısık kalır.
        public const float MaxVolume = .10f;
        const float FadeTime = .5f, TopY = 10.5f, BotY = -.4f, SpanY = TopY - BotY, HalfWidth = .02f, Margin = .45f;
        const float SlantX = -.18f, SlantZ = .12f, MinLen = .75f, MaxLen = 1.25f;
        static readonly Vector3 FallDir = new Vector3(SlantX, -1f, SlantZ).normalized;
        static readonly int Base = Shader.PropertyToID("_BaseColor");

        /// F1 menüsü ve testler yağmuru zorlayabilir; null ise gece numarası karar verir.
        public static bool? Force;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Force = null; umbrellaMesh = null; umbrellaSubs = null; }

        /// Saf fonksiyon: gecelerin yaklaşık %30'u yağmurlu, ilk 3 gece kuru. UnityEngine.Random ve G.Dice kullanmaz.
        public static bool Falls(int night)
        {
            if (night <= 3) return false;
            return unchecked((uint)night * 2654435769u + 2654435769u) < 1288490189u;
        }
        /// Bu gece yağmur yağacak mı?
        public static bool Tonight => Force ?? (Game.I is { } g && Falls(g.Night));
        /// Şu an yağmur yağıyor mu? Yalnız gece görünür.
        public static bool Active => Game.I is { Phase: Phase.Night } && Tonight;

        struct Drop { public float x, z, phase, speed, len; }

        readonly Drop[] drops = new Drop[MaxStreaks];
        readonly Vector3[] verts = new Vector3[MaxStreaks * 4];
        readonly int[] fullTris = new int[MaxStreaks * 6];
        readonly int[] lessTris = new int[LessStreaks * 6];

        GameObject streakGo, wetGo;
        Mesh streakMesh, wetMesh;
        Material rainMat, wetMat;
        AudioSource src;
        AudioClip clip;
        float fade, clock;
        bool wasLess;

        /// Şu anki görünürlük (0-1) ve etkin çizgi sayısı.
        public float Amount => fade;
        public int StreakCount => Settings.LessRain ? LessStreaks : MaxStreaks;
        public Mesh StreakMesh => streakMesh;
        public float AudioVolume => src ? src.volume : 0;

        public static Rain Of(GameObject root, Site site)
        {
            var r = root.AddComponent<Rain>();
            r.Init(site);
            return r;
        }

        void Init(Site site)
        {
            BuildDrops(site);
            BuildStreaks(site);
            BuildWetRoad(site);
            BuildAudio();
        }

        void OnDestroy()
        {
            if (src) { src.Stop(); src.clip = null; }
            Kill(streakMesh); Kill(wetMesh); Kill(rainMat); Kill(wetMat); Kill(clip);
            streakMesh = wetMesh = null; rainMat = wetMat = null; clip = null;
        }
        static void Kill(UnityEngine.Object o) { if (!o) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        // ---------- çizgiler ----------
        void BuildDrops(Site site)
        {
            const float outer = 18f;
            float x0 = site.left - outer, x1 = site.right + outer, z0 = site.front - outer, z1 = site.back + outer;
            float inL = site.left - Margin, inR = site.right + Margin, inF = site.front - Margin, inB = site.back + Margin;
            float travel = SpanY + MaxLen;
            float dx = SlantX * travel, dz = SlantZ * travel;
            var rnd = new System.Random(822);

            bool HitsBuilding(float px, float pz)
            {
                float t0 = -.1f, t1 = 1f;
                bool Clip(float p, float d, float lo, float hi)
                {
                    if (Mathf.Abs(d) < 1e-6f) return p >= lo && p <= hi;
                    float a = (lo - p) / d, b = (hi - p) / d;
                    if (a > b) (a, b) = (b, a);
                    t0 = Mathf.Max(t0, a); t1 = Mathf.Min(t1, b);
                    return t0 <= t1;
                }
                return Clip(px, dx, inL, inR) && Clip(pz, dz, inF, inB);
            }

            for (int i = 0; i < MaxStreaks; i++)
            {
                float px = x0, pz = z0;
                for (int tries = 0; tries < 40; tries++)
                {
                    float tx = Mathf.Lerp(x0, x1, (float)rnd.NextDouble());
                    float tz = Mathf.Lerp(z0, z1, (float)rnd.NextDouble());
                    if (!HitsBuilding(tx, tz)) { px = tx; pz = tz; break; }
                }
                drops[i] = new Drop
                {
                    x = px, z = pz,
                    phase = (float)rnd.NextDouble(),
                    speed = (11f + (float)rnd.NextDouble() * 4f) / SpanY,
                    len = Mathf.Lerp(MinLen, MaxLen, (float)rnd.NextDouble()),
                };
            }
        }

        void BuildStreaks(Site site)
        {
            for (int i = 0; i < MaxStreaks; i++)
            {
                int v = i * 4, t = i * 6;
                fullTris[t] = v; fullTris[t + 1] = v + 1; fullTris[t + 2] = v + 2;
                fullTris[t + 3] = v; fullTris[t + 4] = v + 2; fullTris[t + 5] = v + 3;
                if (i < LessStreaks) Array.Copy(fullTris, t, lessTris, t, 6);
            }
            WriteVerts(MaxStreaks);
            streakMesh = new Mesh { name = "RainStreaks" };
            streakMesh.MarkDynamic();
            streakMesh.SetVertices(verts, 0, verts.Length);
            wasLess = Settings.LessRain;
            var tris = wasLess ? lessTris : fullTris;
            streakMesh.SetTriangles(tris, 0, tris.Length, 0, false);
            streakMesh.bounds = new Bounds(new Vector3((site.left + site.right) * .5f, 5f, (site.front + site.back) * .5f), new Vector3(site.right - site.left + 44f, 16f, site.back - site.front + 44f));

            rainMat = Instantiate(Mats.Overlay);
            rainMat.SetColor(Base, new Color(.76f, .86f, .98f, 0));

            streakGo = new GameObject("RainStreaks");
            streakGo.transform.SetParent(transform, false);
            streakGo.AddComponent<MeshFilter>().sharedMesh = streakMesh;
            var mr = streakGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = rainMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            streakGo.SetActive(false);
        }

        void WriteVerts(int count)
        {
            var fwd = IsoCamera.I ? IsoCamera.I.transform.forward : new Vector3(.6f, -.53f, .6f).normalized;
            var side = Vector3.Cross(FallDir, fwd);
            if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
            side = side.normalized * HalfWidth;

            for (int i = 0; i < count; i++)
            {
                ref readonly var d = ref drops[i];
                float drop = d.phase * SpanY;
                var top = new Vector3(d.x + SlantX * drop, TopY - drop, d.z + SlantZ * drop);
                var bot = top + FallDir * d.len;
                int v = i * 4;
                verts[v] = top - side;
                verts[v + 1] = top + side;
                verts[v + 2] = bot + side;
                verts[v + 3] = bot - side;
            }
        }

        // ---------- ıslak yol yansımaları ----------
        void BuildWetRoad(Site site)
        {
            var pts = new List<Vector3>();
            var tris = new List<int>();
            var rnd = new System.Random(823);

            void Strip(float cx, float y, float cz, float wx, float wz)
            {
                int o = pts.Count;
                float hx = wx * .5f, hz = wz * .5f;
                pts.Add(new Vector3(cx - hx, y, cz - hz));
                pts.Add(new Vector3(cx - hx, y, cz + hz));
                pts.Add(new Vector3(cx + hx, y, cz + hz));
                pts.Add(new Vector3(cx + hx, y, cz - hz));
                tris.Add(o); tris.Add(o + 1); tris.Add(o + 2);
                tris.Add(o); tris.Add(o + 2); tris.Add(o + 3);
            }
            void Pool(float cx, float y, float cz, float spreadX, float spreadZ, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    float u = (float)rnd.NextDouble() * 2 - 1, v = (float)rnd.NextDouble() * 2 - 1;
                    float wx = .24f + (float)rnd.NextDouble() * .42f;
                    float wz = .09f + (float)rnd.NextDouble() * .11f;
                    Strip(cx + u * spreadX, y, cz + v * spreadZ, wx, wz);
                }
            }

            // kapı ışığının ıslak kaldırıma ve yola yansıması
            if (site.road == null)
                Pool(site.left - 2.35f, -.152f, 0, .45f, .95f, 5); // limanda kapı önü hemen yol
            else
            {
                Pool(site.left - 2.25f, -.042f, 0, .42f, .85f, 4);
                Pool(site.road.x + site.road.wide * .22f, -.152f, 0, .45f, 1.05f, 4);
            }
            // sokak lambalarının altı
            foreach (var at in site.lampSpots)
                Pool(at.x, at.y + .008f, at.z, .45f, 1.15f, 4);

            wetMesh = new Mesh { name = "WetRoad" };
            wetMesh.SetVertices(pts);
            wetMesh.SetTriangles(tris, 0);
            wetMesh.RecalculateBounds();

            wetMat = Instantiate(Mats.Overlay);
            wetMat.SetColor(Base, new Color(1.35f, 1.08f, .62f, 0));

            wetGo = new GameObject("WetRoad");
            wetGo.transform.SetParent(transform, false);
            wetGo.AddComponent<MeshFilter>().sharedMesh = wetMesh;
            var mr = wetGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = wetMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            wetGo.SetActive(false);
        }

        // ---------- ses ----------
        void BuildAudio()
        {
            var d = Wave();
            clip = AudioClip.Create("rain loop", d.Length, 1, Synth.Hz, false);
            clip.SetData(d, 0);
            src = gameObject.AddComponent<AudioSource>();
            (src.clip, src.loop, src.spatialBlend, src.volume, src.playOnAwake) = (clip, true, 0, 0, false);
        }

        /// Üç saniyelik yumuşak yağmur döngüsü: döngüsel süzgeçle dikişsiz birleşir.
        public static float[] Wave()
        {
            int n = Synth.Hz * 3;
            var dice = new System.Random(822);
            var white = new float[n];
            for (int i = 0; i < n; i++) white[i] = (float)dice.NextDouble() * 2 - 1;

            float[] Low(float hz, float[] s)
            {
                float a = 1 - Mathf.Exp(-2 * Mathf.PI * hz / Synth.Hz), y = 0;
                for (int i = 0; i < n; i++) y += a * (s[i] - y);
                var o = new float[n];
                for (int i = 0; i < n; i++) { y += a * (s[i] - y); o[i] = y; }
                return o;
            }
            var low = Low(260, white);
            var mid = Low(1400, white);
            var high = Low(3800, white);

            var d = new float[n];
            double mean = 0;
            for (int i = 0; i < n; i++)
            {
                float v = low[i] * .28f + (mid[i] - low[i]) * .85f + (high[i] - mid[i]) * .32f;
                d[i] = v;
                mean += v;
            }
            mean /= n;
            float peak = 1e-6f;
            for (int i = 0; i < n; i++) { d[i] -= (float)mean; peak = Mathf.Max(peak, Mathf.Abs(d[i])); }
            float gain = .45f / peak;
            for (int i = 0; i < n; i++) d[i] *= gain;
            return d;
        }

        // ---------- kare ----------
        void Update() => Step(Sim.Dt, Time.unscaledDeltaTime);

        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt) => Step(dt, dt);

        void Step(float simDt, float fadeDt)
        {
            bool less = Settings.LessRain;
            if (less != wasLess)
            {
                wasLess = less;
                var tris = less ? lessTris : fullTris;
                streakMesh.SetTriangles(tris, 0, tris.Length, 0, false);
            }

            float target = Active ? 1f : 0f;
            fade = Mathf.MoveTowards(fade, target, fadeDt / FadeTime);
            bool visible = fade > .005f;

            if (streakGo.activeSelf != visible) streakGo.SetActive(visible);
            if (wetGo.activeSelf != visible) wetGo.SetActive(visible);

            if (visible)
            {
                if (simDt > 0)
                {
                    clock += simDt;
                    int count = less ? LessStreaks : MaxStreaks;
                    for (int i = 0; i < count; i++)
                    {
                        float p = drops[i].phase + drops[i].speed * simDt;
                        drops[i].phase = p - Mathf.Floor(p);
                    }
                    WriteVerts(count);
                    streakMesh.SetVertices(verts, 0, verts.Length);
                }
                rainMat.SetColor(Base, new Color(.76f, .86f, .98f, .34f * fade));
                float shimmer = .36f + .1f * Mathf.Sin(clock * 2.7f) + .06f * Mathf.Sin(clock * 6.1f);
                wetMat.SetColor(Base, new Color(1.35f, 1.08f, .62f, shimmer * fade));
            }

            if (src)
            {
                bool quiet = !visible || less || Sfx.Muted || PauseMenu.On || simDt == 0;
                float vol = quiet ? 0 : fade * MaxVolume * Sfx.Level(SoundPart.Crowd);
                src.volume = vol;
                if (vol > 0 && !src.isPlaying) src.Play();
                else if (vol <= 0 && src.isPlaying) src.Stop();
            }
        }

        // ---------- paylaşılan şemsiye ----------
        static Mesh umbrellaMesh;
        static int[] umbrellaSubs;

        /// Tek paylaşılan şemsiye ağı (kubbe + ince sap). Gölge ve çarpışma yoktur.
        public static GameObject MakeUmbrella(Transform parent, Material mat)
        {
            if (!umbrellaMesh)
            {
                var k = new MeshKit();
                k.Rod(new Vector3(0, -.06f, 0), new Vector3(0, .78f, 0), .012f, Pal.WoodDark, 5);
                k.Lathe(new[] { new Vector2(0, .66f), new(.42f, .62f), new(.44f, .64f), new(.26f, .74f), new(0, .8f) }, 12, Pal.Navy);
                umbrellaMesh = k.ToMesh("Umbrella", out umbrellaSubs);
            }
            var g = Mats.Spawn("Umbrella", umbrellaMesh, umbrellaSubs, parent, new Vector3(.12f, .24f, .06f), false);
            g.transform.localRotation = Quaternion.Euler(-8, 0, -5);
            if (mat) g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }
    }

    /// Kaldırımdan gelen müşterinin şemsiyesi: kapıdan girince ya da yağmur bitince kaybolur. Müşterinin hızına ve hesabına dokunmaz.
    public class GuestUmbrella : MonoBehaviour
    {
        Agent agent;
        GameObject umbrella;
        float doorX;

        public void Init(Agent a, float doorX)
        {
            agent = a;
            this.doorX = doorX;
            if (a && a.body && a.body.torso) umbrella = Rain.MakeUmbrella(a.body.torso, null);
        }

        void Update()
        {
            if (!agent || !Rain.Active || agent.Pos.x >= doorX)
            {
                if (umbrella) Destroy(umbrella);
                Destroy(this);
            }
        }
    }
}
