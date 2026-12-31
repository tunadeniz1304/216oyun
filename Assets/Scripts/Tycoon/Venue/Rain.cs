using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Casino.Tycoon
{
    /// Dışarıda ne yağıyor.
    public enum Sky { Clear, Rain, Snow }
    /// Yılın dört mevsimi, oyunun başladığı sırayla.
    public enum Season { Autumn, Winter, Spring, Summer }

    /// Yağmur (#822) ve kar (#918): damlalar ve taneler (tek mesh, salonun dışında), ıslak yol, su birikintileri, karlı zemin ve kısık döngülü ses.
    /// O gecenin havası gündüzden bellidir. Yalnız görüntü ve sestir: müşteri sayısına, paraya, kayda ve oyun zarlarına karışmaz.
    public partial class Rain : MonoBehaviour
    {
        public const int MaxStreaks = 260, LessStreaks = MaxStreaks / 4, MaxFlakes = 620, LessFlakes = MaxFlakes / 4;
        /// En yüksek yağmur ve karlı rüzgâr sesi. Çok kısık kalır.
        public const float MaxVolume = .10f, SnowVolume = .045f;
        /// Gündüz yağış incedir, sesi de kısıktır: dükkâna bakan oyuncunun önünü kapatmaz.
        public const float ByDay = .45f;
        /// Kar tanesinin yarı eni ve yana salınışı, metre.
        const float FlakeHalf = .075f, Sway = .2f;
        const float FadeTime = .5f, TopY = 10.5f, BotY = -.4f, SpanY = TopY - BotY, HalfWidth = .024f, Margin = .45f;
        const float SlantX = -.18f, SlantZ = .12f, MinLen = .75f, MaxLen = 1.25f;
        static readonly Vector3 FallDir = new Vector3(SlantX, -1f, SlantZ).normalized;
        static readonly int Base = Shader.PropertyToID("_BaseColor");

        /// F1 menüsü ve testler havayı ve mevsimi zorlayabilir; null ise gece numarası karar verir.
        public static Sky? Force;
        public static Season? ForceSeason;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Force = null; ForceSeason = null; System.Array.Clear(umbrellas, 0, umbrellas.Length); System.Array.Clear(beanies, 0, beanies.Length); System.Array.Clear(scarves, 0, scarves.Length); }

        /// Saf fonksiyon: gecelerin yaklaşık %30'unda yağış var, ilk 3 gece kuru. UnityEngine.Random ve G.Dice kullanmaz.
        public static bool Falls(int night)
        {
            if (night <= 3) return false;
            return unchecked((uint)night * 2654435769u + 2654435769u) < 1288490189u;
        }
        /// Oyun sonbaharda başlar, her mevsim Tuning.SeasonNights gece sürer.
        public static Season SeasonOf(int night) => (Season)((Mathf.Max(night, 1) - 1) / Tuning.SeasonNights % 4);
        /// Geçerli mevsim: HotSummer zorluğunda hep yazdır.
        public static Season CurrentSeason(Game g) => ForceSeason ?? (g != null && g.Core.difficulty == Level.HotSummer ? Season.Summer : SeasonOf(g?.Night ?? 1));
        public static Season SeasonNow => Game.I is { } g ? CurrentSeason(g) : Season.Autumn;
        /// Gecenin havası: kışın yağan yağış kardır.
        public static Sky SkyOf(int night, bool winter) => !Falls(night) ? Sky.Clear : winter ? Sky.Snow : Sky.Rain;
        static bool WinterOf(Game g) => SeasonOf(g.Night) == Season.Winter && g.Core.difficulty != Level.HotSummer; // "Hot summer" zorluğunda hep yaz
        /// Bu gecenin havası; gündüzden bellidir.
        public static Sky Tonight => Force ?? (Game.I is { } g ? SkyOf(g.Night, WinterOf(g)) : Sky.Clear);
        /// Sokağın şu anki havası: gündüz başlar, geceyi ve raporu geçer, ertesi sabah yenisi gelir.
        public static Sky Now => Game.I is { Phase: not Phase.Over } ? Tonight : Sky.Clear;
        /// Şu an yağmur ya da kar yağıyor mu?
        public static bool Active => Now == Sky.Rain;
        public static bool Snowing => Now == Sky.Snow;
        /// Kış: dışarıdakiler bere ve atkı takar, kar yağmasa da.
        public static bool Winter => Force == Sky.Snow || Game.I is { } g && WinterOf(g);

        struct Drop { public float x, z, phase, speed, len; }

        readonly Drop[] drops = new Drop[MaxFlakes];
        readonly Vector3[] verts = new Vector3[MaxFlakes * 4];
        readonly int[] tris = new int[MaxFlakes * 6];
        readonly Vector2[] corners = new Vector2[8], sorted = new Vector2[8], hull = new Vector2[16];
        int hullCount;
        Vector3 hullForward, boxMin, boxMax, hiddenAt;

        GameObject streakGo, wetGo, puddleGo, roadGo;
        Mesh streakMesh, wetMesh, puddleMesh;
        Material rainMat, wetMat, puddleMat, roadMat;
        AudioSource src;
        AudioClip clip, wind, madeWind; // madeWind: kayıt yoksa kodla üretilen rüzgâr, yalnız o silinir
        float fade, clock, wet, white, night;
        int drawn;
        /// Havada görünen yağış; yenisi eskisi dinince başlar.
        Sky shown;

        /// Şu anki görünürlük (0-1) ve etkin damla ya da tane sayısı.
        public float Amount => fade;
        public int StreakCount => shown == Sky.Snow ? Settings.LessRain ? LessFlakes : MaxFlakes : Settings.LessRain ? LessStreaks : MaxStreaks;
        /// Sokak ne kadar ıslak, ne kadar beyaz (0-1). Zemini Surroundings boyar.
        public float Wet => wet;
        public float White => white;
        public Sky Shown => shown;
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
            BuildPuddles(site);
            if (site.road == null) BuildRoadCover(site);
            BuildAudio();
        }

        void OnDestroy()
        {
            if (src) { src.Stop(); src.clip = null; }
            foreach (var o in new UnityEngine.Object[] { streakMesh, wetMesh, puddleMesh, rainMat, wetMat, puddleMat, roadMat, soft, flake, blob, clip, madeWind }) Kill(o);
            DropTrails();
            streakMesh = wetMesh = puddleMesh = null; rainMat = wetMat = puddleMat = roadMat = null; clip = wind = madeWind = null;
            if (Mood.I) Mood.I.cloud = 0;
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

            for (int i = 0; i < MaxFlakes; i++)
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
            var uvs = new Vector2[verts.Length];
            for (int i = 0; i < MaxFlakes; i++)
            {
                int v = i * 4, t = i * 6;
                (uvs[v], uvs[v + 1], uvs[v + 2], uvs[v + 3]) = (new(0, 1), new(1, 1), new(1, 0), new(0, 0));
                (tris[t], tris[t + 1], tris[t + 2], tris[t + 3], tris[t + 4], tris[t + 5]) = (v, v + 1, v + 2, v, v + 2, v + 3);
            }
            drawn = StreakCount;
            WriteVerts(drawn);
            streakMesh = new Mesh { name = "RainStreaks" };
            streakMesh.MarkDynamic();
            streakMesh.SetVertices(verts, 0, verts.Length);
            streakMesh.SetUVs(0, uvs);
            streakMesh.SetTriangles(tris, 0, drawn * 6, 0, false);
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
            bool snow = shown == Sky.Snow;

            for (int i = 0; i < count; i++)
            {
                ref readonly var d = ref drops[i];
                float drop = d.phase * SpanY;
                var top = new Vector3(d.x + SlantX * drop, TopY - drop, d.z + SlantZ * drop);
                var bot = top + FallDir * d.len;
                if (snow)
                {
                    // tane kameraya bakan küçük bir karedir, düşerken yana salınır
                    float turn = clock * 1.4f + d.len * 40;
                    var at = top + new Vector3(Mathf.Sin(turn) * Sway, 0, Mathf.Cos(turn * .8f) * Sway);
                    float half = FlakeHalf * d.len;
                    (top, bot, side) = (at + up * half, at - up * half, right * half);
                }
                int v = i * 4;
                var ta = new Vector2(Vector3.Dot(top, right), Vector3.Dot(top, up));
                var tb = new Vector2(Vector3.Dot(bot, right), Vector3.Dot(bot, up));
                if (SegmentHitsHull(ta, tb, hull, hullCount)) { verts[v] = verts[v + 1] = verts[v + 2] = verts[v + 3] = hiddenAt; continue; }
                verts[v] = top - side;
                verts[v + 1] = top + side;
                verts[v + 2] = bot + side;
                verts[v + 3] = bot - side;
            }
            for (int i = count; i < MaxFlakes; i++)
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
        Texture2D soft, flake;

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

            // tane beyazdır, kenarı mavimsi koyudur: karlı zeminin üstünde de seçilir
            flake = new Texture2D(32, 32, TextureFormat.RGBA32, false) { name = "Flake", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float far = new Vector2(x - 15.5f, y - 15.5f).magnitude / 15.5f, core = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .62f, far)), rim = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1, far));
                    var c = Color.Lerp(new Color(.42f, .52f, .68f), Color.white, core); c.a = Mathf.Max(core, rim * .55f); flake.SetPixel(x, y, c);
                }
            flake.Apply(false, true);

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

        // ---------- su birikintileri ----------
        Texture2D blob;
        /// Yolun ve kaldırımın kenarında, göğü yansıtan düz birikintiler. Kapının tam önünde yoktur.
        void BuildPuddles(Site site)
        {
            var rnd = new System.Random(918);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)rnd.NextDouble());
            var at = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            void Puddle(float x, float y, float z, float wide, float len)
            {
                const int n = 14;
                int mid = at.Count;
                at.Add(new Vector3(x, y, z)); uv.Add(Vector2.one * .5f);
                float p = R(0, 6), q = R(0, 6);
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2 * Mathf.PI / n, r = 1 + .16f * Mathf.Sin(a * 2 + p) + .1f * Mathf.Sin(a * 3 + q);
                    at.Add(new Vector3(x + Mathf.Cos(a) * wide * r, y, z + Mathf.Sin(a) * len * r));
                    uv.Add(new Vector2(.5f + Mathf.Cos(a) * .5f, .5f + Mathf.Sin(a) * .5f));
                    tri.Add(mid); tri.Add(mid + 1 + (i + 1) % n); tri.Add(mid + 1 + i);
                }
            }
            float road = site.road != null ? site.road.x : HarborRoad(site), half = site.road != null ? site.road.wide / 2 : 1.5f;
            float z0 = Mathf.Max(site.front, site.road != null ? site.road.z0 + 5 : site.front - 1), z1 = site.back + 6;
            for (float z = z0 + R(.5f, 2); z < z1; z += R(2.6f, 4.4f))
            {
                float side = rnd.NextDouble() < .5 ? -1 : 1;
                Puddle(road + side * (half - R(.45f, .8f)), -.15f, z, R(.2f, .36f), R(.5f, 1.05f));
                if (rnd.NextDouble() < .45) Puddle(road + side * R(-.3f, .3f), -.149f, z + R(1, 1.8f), R(.16f, .26f), R(.3f, .6f));
            }
            for (float z = z0 + R(1, 3); z < z1; z += R(3.2f, 5.5f))
                if (z < -1.8f || z > Shopfront.End(Game.I?.Venue?.tier ?? 1)) Puddle(site.left - R(.75f, 1.1f), -.043f, z, R(.16f, .26f), R(.35f, .7f));

            puddleMesh = new Mesh { name = "Puddles" };
            puddleMesh.SetVertices(at); puddleMesh.SetUVs(0, uv); puddleMesh.SetTriangles(tri, 0);

            blob = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = "Puddle", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float far = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                    float a = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.84f, .99f, far)), sky = Mathf.SmoothStep(.72f, 1, Mathf.Clamp01((x + y) / 126f)); // bir yanı göğü daha çok yansıtır
                    blob.SetPixel(x, y, new Color(sky, sky, sky, a));
                }
            blob.Apply(false, true);
            puddleMat = Instantiate(Mats.Overlay);
            puddleMat.SetTexture("_BaseMap", blob);
            puddleGo = Flat("Puddles", puddleMesh, puddleMat);
        }
        /// Limanın yolunu Street çizer (Street.RoadX ile aynı yer).
        static float HarborRoad(Site site) => site.harborRoad;

        /// Street'in yolu çevrenin zemin malzemesini kullanmaz: ıslaklığını ve karını üstündeki ince örtü verir.
        void BuildRoadCover(Site site)
        {
            float x = HarborRoad(site), z0 = World.I && World.I.data != null ? Street.RoadMinZ : site.front, z1 = World.I && World.I.data != null ? Street.RoadMaxZ : site.back;
            var k = new MeshKit();
            k.Box(new Vector3(x, -.1555f, (z0 + z1) / 2), new Vector3(3, .001f, z1 - z0), Pal.White);
            roadMat = Instantiate(Mats.Overlay);
            roadGo = Flat("RoadCover", k.ToMesh("RoadCover", out _), roadMat);
        }

        /// Limanın Street'e ait yolu: Surroundings karı onun üstüne de serer. Öteki mekânlarda null.
        public Mesh RoadShape => roadGo ? roadGo.GetComponent<MeshFilter>().sharedMesh : null;
        GameObject Flat(string name, Mesh mesh, Material mat)
        {
            var g = new GameObject(name);
            g.transform.SetParent(transform, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = g.AddComponent<MeshRenderer>();
            (mr.sharedMaterial, mr.shadowCastingMode, mr.receiveShadows) = (mat, ShadowCastingMode.Off, false);
            (mr.lightProbeUsage, mr.reflectionProbeUsage) = (LightProbeUsage.Off, ReflectionProbeUsage.Off);
            g.SetActive(false);
            return g;
        }

        // ---------- ses ----------
        public const string WindLoop = Sfx.Loops + "/snowwind";

        void BuildAudio()
        {
            var d = Wave();
            clip = AudioClip.Create("rain loop", d.Length, 1, Synth.Hz, false);
            clip.SetData(d, 0);
            wind = Resources.Load<AudioClip>(WindLoop); // gerçek kar fırtınasından kesildi (#1201)
            if (!wind)
            {
                var w = WindWave();
                wind = madeWind = AudioClip.Create("snow wind loop", w.Length, 1, Synth.Hz, false);
                wind.SetData(w, 0);
            }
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

            var low = Low(260, white);
            var mid = Low(1400, white);
            var high = Low(3800, white);

            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = low[i] * .28f + (mid[i] - low[i]) * .85f + (high[i] - mid[i]) * .32f;
            return Even(d);
        }

        /// Rüzgârın kaydı yoksa çalan yedeği, sekiz saniye: alçak, boğuk, ağır ağır kabarıp iner. Dikişsiz döner.
        public static float[] WindWave()
        {
            int n = Synth.Hz * 8;
            var dice = new System.Random(919);
            var white = new float[n];
            for (int i = 0; i < n; i++) white[i] = (float)dice.NextDouble() * 2 - 1;
            var low = Low(150, white);
            var mid = Low(420, Low(420, white));
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * 2 * Mathf.PI;
                d[i] = (mid[i] - low[i] * .6f) * (.62f + .25f * Mathf.Sin(t) + .13f * Mathf.Sin(t * 3 + 1));
            }
            return Even(d);
        }

        /// Döngüsel alçak geçiren süzgeç: ilk tur ısıtır, baş ile son tıklamadan birleşir.
        static float[] Low(float hz, float[] s)
        {
            float a = 1 - Mathf.Exp(-2 * Mathf.PI * hz / Synth.Hz), y = 0;
            for (int i = 0; i < s.Length; i++) y += a * (s[i] - y);
            var o = new float[s.Length];
            for (int i = 0; i < s.Length; i++) { y += a * (s[i] - y); o[i] = y; }
            return o;
        }
        static float[] Even(float[] d)
        {
            int n = d.Length;
            double mean = 0;
            for (int i = 0; i < n; i++) mean += d[i];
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
            var phase = Game.I?.Phase ?? Phase.Map;
            var sky = Now;
            // yağış değişecekse önce eskisi diner
            if (sky != shown && fade <= 0)
            {
                shown = sky;
                rainMat.SetTexture("_BaseMap", shown == Sky.Snow ? flake : null);
            }
            if (drawn != StreakCount)
            {
                drawn = StreakCount;
                streakMesh.SetTriangles(tris, 0, drawn * 6, 0, false);
            }

            float target = sky != shown || shown == Sky.Clear || phase is Phase.Map or Phase.Report ? 0 : phase == Phase.Day ? ByDay : 1;
            fade = Mathf.MoveTowards(fade, target, fadeDt / FadeTime);
            wet = Mathf.MoveTowards(wet, sky == Sky.Rain ? 1 : 0, fadeDt / GroundTime);
            white = Mathf.MoveTowards(white, sky == Sky.Snow ? 1 : 0, fadeDt / GroundTime);
            night = Mathf.MoveTowards(night, phase == Phase.Day ? 0 : 1, fadeDt * .9f);
            if (Mood.I) (Mood.I.cloud, Mood.I.cloudSnow) = (Mathf.Max(wet, white), white > wet);
            bool visible = fade > .005f;

            if (streakGo.activeSelf != visible) streakGo.SetActive(visible);
            ShowGround();

            if (visible)
            {
                if (simDt > 0)
                {
                    clock += simDt;
                    float pace = shown == Sky.Snow ? SnowPace : 1;
                    for (int i = 0; i < drawn; i++)
                    {
                        float p = drops[i].phase + drops[i].speed * pace * simDt;
                        drops[i].phase = p - Mathf.Floor(p);
                    }
                    WriteVerts(drawn);
                    streakMesh.SetVertices(verts, 0, verts.Length);
                }
                rainMat.SetColor(Base, shown == Sky.Snow ? new Color(1, 1, 1, Mathf.Min(1, 1.5f * fade)) : new Color(.76f, .86f, .98f, .5f * fade));
            }

            if (src)
            {
                bool snow = shown == Sky.Snow;
                bool quiet = !visible || less || Sfx.Muted || PauseMenu.On || simDt == 0;
                float vol = quiet ? 0 : fade * (snow ? SnowVolume : MaxVolume) * Sfx.Level(SoundPart.Crowd);
                if (phase == Phase.Closing) vol *= ClosingLights.Sound(ClosingSound.Music); // kapanışın suskunluğunda yağmur da susar (#917)
                src.volume = vol;
                if (src.clip != (snow ? wind : clip)) { src.Stop(); src.clip = snow ? wind : clip; }
                if (vol > 0 && !src.isPlaying) src.Play();
                else if (vol <= 0 && src.isPlaying) src.Stop();
            }
        }

        /// Zeminin ıslanma ve kuruma süresi, saniye; kar yağmurdan bu kadar yavaş düşer.
        const float GroundTime = 1.2f, SnowPace = .11f;

        /// Yerdeki izler: gece lambaların yansıması, gündüz ve gece göğü yansıtan birikintiler, limanın yolundaki örtü.
        void ShowGround()
        {
            float shine = wet * night;
            if (wetGo.activeSelf != shine > .005f) wetGo.SetActive(shine > .005f);
            if (shine > .005f)
            {
                if (IsoCamera.I)
                {
                    var f = IsoCamera.I.transform.forward; var flat = new Vector2(f.x, f.z).normalized;
                    if (Vector2.Dot(flat, wetToward) < .999f) TurnShines(flat);
                }
                float shimmer = .36f + .1f * Mathf.Sin(clock * 2.7f) + .06f * Mathf.Sin(clock * 6.1f);
                wetMat.SetColor(Base, new Color(1.4f, .86f, .36f, shimmer * shine));
            }
            ShowTrails(shine);
            if (puddleGo.activeSelf != wet > .005f) puddleGo.SetActive(wet > .005f);
            if (wet > .005f)
            {
                var c = Color.Lerp(new Color(.74f, .85f, .92f), new Color(.3f, .36f, .5f), night);
                c.a = Mathf.Lerp(.62f, .42f, night) * wet;
                puddleMat.SetColor(Base, c);
            }
            if (!roadGo) return;
            bool cover = wet > .005f; // karı Surroundings serer
            if (roadGo.activeSelf != cover) roadGo.SetActive(cover);
            if (cover) roadMat.SetColor(Base, new Color(.05f, .08f, .12f, .3f * wet));
        }
        static Color WithAlpha(Color c, float a) { c.a = a; return c; }
        /// Karın rengi: gündüz sıcak beyaz, gece sokağın mavisinde.
        public static Color SnowTint(float night) => Color.Lerp(new Color(.98f, .965f, .94f), new Color(.44f, .5f, .64f), night);

        // ---------- kışlık giyim ----------
        static readonly (Mesh mesh, int[] subs)[] beanies = new (Mesh, int[])[4], scarves = new (Mesh, int[])[4];
        static readonly Pal[] knits = { Pal.Red, Pal.Teal, Pal.Cream, Pal.Navy };
        /// Dışarıdaki kişinin beresi ve atkısı; şapkası olan yalnız atkı takar. dress: soluk sokak malzemesi (yoksa kendi rengi).
        public static void DressWarm(PersonBody body, int color, Action<Renderer> dress, List<GameObject> worn)
        {
            if (!body || !body.torso) return;
            color = (color % knits.Length + knits.Length) % knits.Length;
            var (at, size) = body.HatFit;
            if (body.look.hat == Hat.None)
            {
                if (!beanies[color].mesh)
                {
                    var k = new MeshKit();
                    PersonMesh.WinterHat(k, knits[color], knits[(color + 2) % knits.Length]);
                    beanies[color].mesh = k.ToMesh("Beanie", out beanies[color].subs);
                }
                var hat = Mats.Spawn("Beanie", beanies[color].mesh, beanies[color].subs, body.head, at, false);
                hat.transform.localScale = size;
                worn.Add(hat);
            }
            if (!scarves[color].mesh)
            {
                var k = new MeshKit();
                PersonMesh.Scarf(k, knits[color]);
                scarves[color].mesh = k.ToMesh("Scarf", out scarves[color].subs);
            }
            var scarf = Mats.Spawn("Scarf", scarves[color].mesh, scarves[color].subs, body.torso, body.head.localPosition + Vector3.up * (size.x * .04f), false);
            scarf.transform.localScale = Vector3.one * (size.x * .82f);
            worn.Add(scarf);
            if (dress != null) foreach (var g in worn) dress(g.GetComponent<Renderer>());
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

    /// Kaldırımdan gelen müşterinin beresi ve atkısı: kapıdan girince çıkarır (#918).
    public class GuestWarm : MonoBehaviour
    {
        readonly List<GameObject> worn = new();
        Agent agent;
        float doorX;

        public void Init(Agent a, float doorX)
        {
            (agent, this.doorX) = (a, doorX);
            Rain.DressWarm(a.body, a.GetHashCode(), null, worn);
        }
        void Update()
        {
            if (agent && Rain.Winter && agent.Pos.x < doorX) return;
            foreach (var g in worn) if (g) Destroy(g);
            Destroy(this);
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
