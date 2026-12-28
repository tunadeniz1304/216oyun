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
        const float FadeTime = .5f, TopY = 10.5f, BotY = -.4f, SpanY = TopY - BotY, HalfWidth = .024f, Margin = .45f;
        const float SlantX = -.18f, SlantZ = .12f, MinLen = .75f, MaxLen = 1.25f;
        static readonly Vector3 FallDir = new Vector3(SlantX, -1f, SlantZ).normalized;
        static readonly int Base = Shader.PropertyToID("_BaseColor");

        /// F1 menüsü ve testler yağmuru zorlayabilir; null ise gece numarası karar verir.
        public static bool? Force;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Force = null; System.Array.Clear(umbrellas, 0, umbrellas.Length); }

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
        readonly Vector2[] corners = new Vector2[8], sorted = new Vector2[8], hull = new Vector2[16];
        int hullCount;
        Vector3 hullForward, boxMin, boxMax, hiddenAt;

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
            // Binanın görüş alanındaki gölgesi: kameranın önünde kalıp salonun üstüne düşen damlaları gizler.
            boxMin = new Vector3(site.left - Margin, 0f, site.front - Margin);
            boxMax = new Vector3(site.right + Margin, World.WallH + .12f, site.back + Margin);
            hiddenAt = new Vector3(boxMin.x - 60f, boxMin.y - 10f, boxMin.z - 60f);
            BuildDrops(site);
            BuildStreaks(site);
            BuildWetRoad(site);
            BuildAudio();
        }

        void OnDestroy()
        {
            if (src) { src.Stop(); src.clip = null; }
            Kill(streakMesh); Kill(wetMesh); Kill(rainMat); Kill(wetMat); Kill(soft); Kill(clip);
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

        static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        /// Binanın kameraya düşen silueti: kutu köşelerinin dışbükey zarfı (ekran düzleminde).
        void BuildHull(Vector3 fwd, Vector3 right, Vector3 up)
        {
            int n = 0;
            for (int i = 0; i < 8; i++)
            {
                var p = new Vector3((i & 1) == 0 ? boxMin.x : boxMax.x, (i & 2) == 0 ? boxMin.y : boxMax.y, (i & 4) == 0 ? boxMin.z : boxMax.z);
                corners[n++] = new Vector2(Vector3.Dot(p, right), Vector3.Dot(p, up));
            }
            for (int i = 0; i < n; i++) sorted[i] = corners[i];
            for (int i = 1; i < n; i++)
            {
                var v = sorted[i]; int j = i - 1;
                while (j >= 0 && (sorted[j].x > v.x || (sorted[j].x == v.x && sorted[j].y > v.y))) { sorted[j + 1] = sorted[j]; j--; }
                sorted[j + 1] = v;
            }
            int k = 0;
            for (int i = 0; i < n; i++)
            {
                while (k >= 2 && Cross(hull[k - 1] - hull[k - 2], sorted[i] - hull[k - 1]) <= 0f) k--;
                hull[k++] = sorted[i];
            }
            int t = k + 1;
            for (int i = n - 2; i >= 0; i--)
            {
                while (k >= t && Cross(hull[k - 1] - hull[k - 2], sorted[i] - hull[k - 1]) <= 0f) k--;
                hull[k++] = sorted[i];
            }
            hullCount = Mathf.Max(0, k - 1);
            hullForward = fwd;
        }

        /// Doğru parçası dışbükey çokgene değiyor mu? Cyrus-Beck kırpması.
        static bool SegmentHitsHull(Vector2 a, Vector2 b, Vector2[] poly, int n)
        {
            var d = b - a;
            float t0 = 0f, t1 = 1f;
            for (int i = 0; i < n; i++)
            {
                Vector2 e0 = poly[i], e1 = poly[(i + 1) % n], edge = e1 - e0;
                float c0 = Cross(edge, a - e0), cd = Cross(edge, d);
                if (Mathf.Abs(cd) < 1e-6f) { if (c0 < 0f) return false; continue; }
                float t = -c0 / cd;
                if (cd > 0f) { if (t > t0) t0 = t; }
                else { if (t < t1) t1 = t; }
                if (t0 > t1) return false;
            }
            return true;
        }

        void WriteVerts(int count)
        {
            var fwd = IsoCamera.I ? IsoCamera.I.transform.forward : new Vector3(.6f, -.53f, .6f).normalized;
            var right = IsoCamera.I ? IsoCamera.I.transform.right : Vector3.Cross(Vector3.up, fwd).normalized;
            var up = IsoCamera.I ? IsoCamera.I.transform.up : Vector3.Cross(fwd, right);
            if (hullCount < 3 || Vector3.Dot(fwd, hullForward) < .9999f) BuildHull(fwd, right, up);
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
                var ta = new Vector2(Vector3.Dot(top, right), Vector3.Dot(top, up));
                var tb = new Vector2(Vector3.Dot(bot, right), Vector3.Dot(bot, up));
                if (SegmentHitsHull(ta, tb, hull, hullCount)) { verts[v] = verts[v + 1] = verts[v + 2] = verts[v + 3] = hiddenAt; continue; }
                verts[v] = top - side;
                verts[v + 1] = top + side;
                verts[v + 2] = bot + side;
                verts[v + 3] = bot - side;
            }
            for (int i = count; i < MaxStreaks; i++)
            {
                int v = i * 4;
                verts[v] = verts[v + 1] = verts[v + 2] = verts[v + 3] = hiddenAt;
            }
        }

        // ---------- ıslak yol yansımaları ----------
        /// Yansıyan ışık izi: yerdeki yeri, eni ve boyu. Boyu hep bakana doğru uzar, su üstündeki ışık gibi.
        struct Shine { public Vector3 at; public float wide, len; }
        readonly List<Shine> shines = new();
        Vector3[] wetVerts;
        Vector2 wetToward;
        Texture2D soft;

        void BuildWetRoad(Site site)
        {
            var rnd = new System.Random(823);
            void Pool(float cx, float y, float cz, float spreadX, float spreadZ, int count)
            {
                shines.Add(new Shine { at = new Vector3(cx, y, cz), wide = 1.5f, len = 2.6f }); // geniş ve sönük gövde
                for (int i = 0; i < count; i++)
                {
                    float u = (float)rnd.NextDouble() * 2 - 1, v = (float)rnd.NextDouble() * 2 - 1;
                    shines.Add(new Shine { at = new Vector3(cx + u * spreadX, y + .002f * (i + 1), cz + v * spreadZ), wide = .16f + (float)rnd.NextDouble() * .16f, len = 1.1f + (float)rnd.NextDouble() * 1.2f });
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

            wetVerts = new Vector3[shines.Count * 4];
            var uvs = new Vector2[wetVerts.Length];
            var tris = new int[shines.Count * 6];
            for (int i = 0; i < shines.Count; i++)
            {
                int v = i * 4, t = i * 6;
                (uvs[v], uvs[v + 1], uvs[v + 2], uvs[v + 3]) = (new(0, 0), new(0, 1), new(1, 1), new(1, 0));
                (tris[t], tris[t + 1], tris[t + 2], tris[t + 3], tris[t + 4], tris[t + 5]) = (v, v + 1, v + 2, v, v + 2, v + 3);
            }
            wetMesh = new Mesh { name = "WetRoad" };
            TurnShines(new Vector2(1, 1).normalized);
            wetMesh.uv = uvs;
            wetMesh.triangles = tris;

            soft = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "Soft", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float far = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f, a = Mathf.Clamp01(1 - far);
                    soft.SetPixel(x, y, new Color(1, 1, 1, a * a * (3 - 2 * a)));
                }
            soft.Apply(false, true);

            wetMat = Instantiate(Mats.Overlay);
            wetMat.SetTexture("_BaseMap", soft);
            wetMat.SetColor(Base, new Color(1.4f, .86f, .36f, 0));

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

        /// Kamera dönünce izler de bakana doğru döner.
        void TurnShines(Vector2 toward)
        {
            wetToward = toward;
            var side = new Vector2(toward.y, -toward.x);
            for (int i = 0; i < shines.Count; i++)
            {
                var s = shines[i];
                Vector2 l = toward * (s.len * .5f), w = side * (s.wide * .5f);
                int v = i * 4;
                wetVerts[v] = s.at + new Vector3(-w.x - l.x, 0, -w.y - l.y);
                wetVerts[v + 1] = s.at + new Vector3(-w.x + l.x, 0, -w.y + l.y);
                wetVerts[v + 2] = s.at + new Vector3(w.x + l.x, 0, w.y + l.y);
                wetVerts[v + 3] = s.at + new Vector3(w.x - l.x, 0, w.y - l.y);
            }
            wetMesh.vertices = wetVerts;
            wetMesh.RecalculateBounds();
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
                rainMat.SetColor(Base, new Color(.76f, .86f, .98f, .5f * fade));
                if (IsoCamera.I)
                {
                    var f = IsoCamera.I.transform.forward; var flat = new Vector2(f.x, f.z).normalized;
                    if (Vector2.Dot(flat, wetToward) < .999f) TurnShines(flat);
                }
                float shimmer = .36f + .1f * Mathf.Sin(clock * 2.7f) + .06f * Mathf.Sin(clock * 6.1f);
                wetMat.SetColor(Base, new Color(1.4f, .86f, .36f, shimmer * fade));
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
        static readonly Pal[] cloths = { Pal.Navy, Pal.Red, Pal.Navy, Pal.Gold };
        static readonly (Mesh mesh, int[] subs)[] umbrellas = new (Mesh, int[])[cloths.Length];

        /// Renk başına tek paylaşılan şemsiye ağı (kubbe + ince sap). Gölge ve çarpışma yoktur.
        public static GameObject MakeUmbrella(Transform parent, Material mat, int color = 0)
        {
            color = (color % cloths.Length + cloths.Length) % cloths.Length;
            if (!umbrellas[color].mesh)
            {
                var k = new MeshKit();
                k.Rod(new Vector3(0, -.06f, 0), new Vector3(0, .78f, 0), .012f, Pal.WoodDark, 5);
                k.Lathe(new[] { new Vector2(0, .66f), new(.42f, .62f), new(.44f, .64f), new(.26f, .74f), new(0, .8f) }, 12, cloths[color]);
                umbrellas[color].mesh = k.ToMesh("Umbrella", out umbrellas[color].subs);
            }
            var (umbrellaMesh, umbrellaSubs) = umbrellas[color];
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
            if (a && a.body && a.body.torso) umbrella = Rain.MakeUmbrella(a.body.torso, null, a.GetHashCode());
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
