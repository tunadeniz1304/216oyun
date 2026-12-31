using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Casino
{
    /// Katalog kartlarının resimlerini gerçek modellerden çeker.
    /// 512x384, üç ışıklı stüdyo, yerde yumuşak temas gölgesi, kenarı saydam: hangi renk kartın üstüne konsa hale bırakmaz (#1154).
    public class ThumbStudio : MonoBehaviour
    {
        public const int W = 512, H = 384;
        const float FrameBudgetSec = .004f;
        public static readonly Dictionary<string, Texture2D> Pics = new();
        public static event Action<string> Ready;
        /// Eşya galerilerinin açık zemini. Katalog resminin zemini yoktur, onu kart verir.
        public static readonly Color Back = new(.905f, .925f, .945f);

        static readonly List<string> priorityQueue = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ClearStatics() { Pics.Clear(); Ready = null; priorityQueue.Clear(); }

        /// Dükkân veya kutu açıldığında görünür eşyaların önce çekilmesini sağlar.
        public static void Prioritize(string key)
        {
            if (string.IsNullOrEmpty(key) || Pics.ContainsKey(key) || priorityQueue.Contains(key)) return;
            priorityQueue.Add(key);
        }

        bool english;
        int look;
        Coroutine job;
        Camera studioCam;
        RenderTexture studioRt;
        Lights studioLights;

        void Start() => Restart();

        /// Örtü ve tabelalardaki yazı dille, eşyaların rengi mekânla değişir (#555): biri değişince resimler yeniden çekilir.
        void Update()
        {
            if (english != Lang.English || look != Tycoon.VenueColours.Look) Restart();
        }

        void OnDestroy() => CleanupStudio();

        void Restart()
        {
            if (job != null) StopCoroutine(job);
            CleanupStudio();
            english = Lang.English;
            look = Tycoon.VenueColours.Look;
            job = StartCoroutine(RenderAll());
        }

        void CleanupStudio()
        {
            if (studioLights != null) { studioLights.Dispose(); studioLights = null; }
            if (studioCam) { studioCam.targetTexture = null; Destroy(studioCam.gameObject); studioCam = null; }
            if (studioRt) { studioRt.Release(); Destroy(studioRt); studioRt = null; }
        }

        IEnumerator RenderAll()
        {
            (studioCam, studioRt) = Rig(transform);
            studioLights = new Lights(0, keepReusable: true);
            var shade = new FloorShade();
            var pending = new List<ItemDef>(Catalog.All);
            yield return null; yield return null;

            bool useAsync = SystemInfo.supportsAsyncGPUReadback;
            while (pending.Count > 0)
            {
                var def = PopNext(pending);
                float frameStart = Time.realtimeSinceStartup;

                var activeShade = BuildItem(def, transform, shade, out var root, out var box);
                var rot = def.wall ? Quaternion.Euler(8, 24, 0) : Quaternion.Euler(30, 32, 0);
                FrameCamera(studioCam, box, rot, out var eye);

                studioLights.Begin(rot.eulerAngles.y);
                studioCam.Render();
                studioLights.End();
                DestroyImmediate(root);

                var t = NewThumbTexture(def.key);
                bool waited = false;
                bool readbackOk = false;

                if (useAsync)
                {
                    var req = AsyncGPUReadback.Request(studioRt, 0, TextureFormat.RGBA32);
                    while (!req.done) { waited = true; yield return null; }
                    if (!req.hasError)
                    {
                        var src = req.GetData<Color32>();
                        var dst = t.GetPixelData<Color32>(0);
                        CopyReadback(src, dst);
                        Finish(dst, activeShade, eye, rot, studioCam.orthographicSize);
                        readbackOk = true;
                    }
                }

                if (!readbackOk)
                {
                    ReadPixelsInto(t, studioRt);
                    Finish(t.GetPixelData<Color32>(0), activeShade, eye, rot, studioCam.orthographicSize);
                }

                t.Apply(true); // kart resmi küçük gösterir, ara boylar olmazsa kenar titrer
                t.Compress(true); // yüzü aşkın resim: sıkışınca dörtte bir yer tutar
                t.Apply(false, !Application.isEditor);

                Pics.TryGetValue(def.key, out var before);
                Pics[def.key] = t;
                Ready?.Invoke(def.key);
                if (before) Destroy(before);

                if (!waited || (!Application.isBatchMode && Time.realtimeSinceStartup - frameStart > FrameBudgetSec))
                    yield return null;
            }

            CleanupStudio();
            job = null;
        }

        static ItemDef PopNext(List<ItemDef> pending)
        {
            while (priorityQueue.Count > 0)
            {
                string key = priorityQueue[0];
                priorityQueue.RemoveAt(0);
                int idx = pending.FindIndex(d => d.key == key);
                if (idx >= 0)
                {
                    var found = pending[idx];
                    pending.RemoveAt(idx);
                    return found;
                }
            }
            var next = pending[0];
            pending.RemoveAt(0);
            return next;
        }

        static Texture2D NewThumbTexture(string key) =>
            new(W, H, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };

        internal static void CopyReadback(NativeArray<Color32> src, NativeArray<Color32> dst)
        {
            if (SystemInfo.graphicsUVStartsAtTop)
            {
                // D3D11/Metal/Vulkan'da AsyncGPUReadback üstten alta döner; Texture2D alttan üste bekler.
                for (int y = 0; y < H; y++)
                    NativeArray<Color32>.Copy(src, y * W, dst, (H - 1 - y) * W, W);
            }
            else
            {
                src.CopyTo(dst);
            }
        }

        static void ReadPixelsInto(Texture2D into, RenderTexture rt)
        {
            var old = RenderTexture.active; RenderTexture.active = rt;
            into.ReadPixels(new Rect(0, 0, W, H), 0, 0, false);
            RenderTexture.active = old;
        }

        public static (Camera cam, RenderTexture rt) Rig(Transform parent)
        {
            var g = new GameObject("ThumbCam"); g.transform.SetParent(parent);
            var cam = g.AddComponent<Camera>();
            cam.enabled = false; cam.orthographic = true; cam.nearClipPlane = .1f; cam.farClipPlane = 60; cam.allowHDR = false; cam.allowMSAA = true;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; // siyah ve boş: kenar pikselinde zemin rengi kalmaz
            var extra = cam.GetUniversalAdditionalCameraData(); extra.renderPostProcessing = false; extra.renderShadows = true;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            return (cam, rt);
        }

        internal static readonly Vector3 At = new(0, -300, 0);

        static FloorShade BuildItem(ItemDef def, Transform parent, FloorShade reusableShade, out GameObject root, out Bounds box)
        {
            var d = Tycoon.VenueColours.Dress(def.NewData());
            if (def.key == "slot") d.len = 2;
            var b = Catalog.Build(d);
            root = new GameObject("Thumb"); root.transform.SetParent(parent); root.transform.position = At;
            Mats.Spawn("m", b.mesh, b.subs, root.transform);
            FloorShade shade = null;
            if (!def.wall)
            {
                shade = reusableShade ?? new FloorShade();
                shade.Reset(b.mesh.bounds);
                shade.Add(b.mesh, Vector3.zero);
            }
            box = b.mesh.bounds;
            foreach (var (kind, mesh, subs, p) in b.partMeshes)
            {
                if (kind == "fan") box.Encapsulate(new Bounds(p + mesh.bounds.center, mesh.bounds.size));
                if (Tycoon.TableBets.IsLive(kind)) continue;
                Mats.Spawn("p", mesh, subs, root.transform, p);
                shade?.Add(mesh, p);
            }
            return shade;
        }

        static void FrameCamera(Camera cam, Bounds box, Quaternion rot, out Vector3 eye)
        {
            Vector2 lo = Vector2.one * 99, hi = -lo; var inv = Quaternion.Inverse(rot);
            for (int i = 0; i < 8; i++)
            {
                var c = inv * (box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                lo = Vector2.Min(lo, c); hi = Vector2.Max(hi, c);
            }
            eye = rot * new Vector3((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, 0) - rot * Vector3.forward * 25;
            cam.transform.SetPositionAndRotation(At + eye, rot);
            cam.orthographicSize = Mathf.Max((hi.y - lo.y) / 2, (hi.x - lo.x) / 2 * H / W) * 1.1f;
        }

        /// Eşyayı kurar, çeker ve kaldırır.
        public static Texture2D Take(ItemDef def, Camera cam, Transform parent)
        {
            var shade = BuildItem(def, parent, null, out var root, out var box);
            var t = NewThumbTexture(def.key);
            Shoot(t, cam, box, def.wall ? Quaternion.Euler(8, 24, 0) : Quaternion.Euler(30, 32, 0), shade);
            t.Compress(true); // yüzü aşkın resim: sıkışınca dörtte bir yer tutar
            t.Apply(false, !Application.isEditor);
            DestroyImmediate(root);
            return t;
        }

        /// At noktasındaki modeli stüdyo ışığında çekip resme yazar. box: modelin kendi yerine göre kutusu.
        internal static void Shoot(Texture2D into, Camera cam, Bounds box, Quaternion rot, FloorShade shade)
        {
            FrameCamera(cam, box, rot, out var eye);
            using (new Lights(rot.eulerAngles.y)) cam.Render();

            ReadPixelsInto(into, cam.targetTexture);
            Finish(into.GetPixelData<Color32>(0), shade, eye, rot, cam.orthographicSize);
            into.Apply(true); // kart resmi küçük gösterir, ara boylar olmazsa kenar titrer
        }

        // ---------- saydam kenar ve gölge ----------
        static readonly float[] linear = Table(256, v => Mathf.GammaToLinearSpace(v));
        static readonly float[] gamma = Table(4096, v => Mathf.LinearToGammaSpace(v) * 255);
        static float[] Table(int n, Func<float, float> f) { var t = new float[n]; for (int i = 0; i < n; i++) t[i] = f(i / (n - 1f)); return t; }

        /// Kamera boş zemine çeker, o yüzden kenar pikselinin rengi saydamlığıyla çarpılmıştır: karartı ya da hale olmasın diye geri bölünür.
        /// Eşyanın altına gölge eklenir. Boş yerin rengi eşyanın ortalamasıdır, resim küçülürken kenara başka renk karışmaz.
        static void Finish(NativeArray<Color32> pixels, FloorShade shade, Vector3 eye, Quaternion rot, float size)
        {
            float step = 2 * size / H; // bir piksel kaç metre
            Vector3 up = rot * Vector3.up * step, ahead = rot * Vector3.forward, across = rot * Vector3.right * step; // kamera yana yatmaz: across yere paraleldir
            shade?.Soften();
            int r = 0, g = 0, b = 0, solid = 0;
            int count = pixels.Length;
            for (int i = 0; i < count; i++)
            {
                var c = pixels[i];
                if (c.a == 255) { r += c.r; g += c.g; b += c.b; solid++; }
            }
            var plain = solid > 0 ? new Color32((byte)(r / solid), (byte)(g / solid), (byte)(b / solid), 0) : new Color32(0, 0, 0, 0);
            for (int y = 0, i = 0; y < H; y++)
            {
                var at = eye + up * (y + .5f - H / 2f) + across * (.5f - W / 2f);
                at -= ahead * (at.y / ahead.y); // bakış yere değdiği noktaya iner
                float px = at.x, pz = at.z;
                for (int x = 0; x < W; x++, i++, px += across.x, pz += across.z)
                {
                    var c = pixels[i];
                    if (c.a == 255) continue;
                    float dark = shade == null ? 0 : shade.At(px, pz);
                    if (c.a == 0)
                    {
                        pixels[i] = dark < .004f ? plain : new Color32(0, 0, 0, (byte)(dark * 255 + .5f));
                        continue;
                    }
                    float own = c.a / 255f, all = own + (1 - own) * dark;
                    pixels[i] = new Color32(Clean(c.r, all), Clean(c.g, all), Clean(c.b, all), (byte)(all * 255 + .5f));
                }
            }
        }
        static byte Clean(byte v, float all) => (byte)(gamma[(int)(Mathf.Min(1, linear[v] / all) * (gamma.Length - 1))] + .5f);

        /// Eşyanın yere düşen yumuşak gölgesi. Yere yakın parça koyu ve dar, yüksekteki parça açık ve geniş iz bırakır.
        internal sealed class FloorShade
        {
            const int N = 72;
            const float Near = .1f, Far = .9f, NearDark = .7f, FarDark = .55f;
            readonly float[] near = new float[N * N], far = new float[N * N], blur = new float[N * N];
            float x0, z0, cell;

            public FloorShade() { }

            public FloorShade(Bounds box) => Reset(box);

            public void Reset(Bounds box)
            {
                Array.Clear(near, 0, near.Length);
                Array.Clear(far, 0, far.Length);
                Array.Clear(blur, 0, blur.Length);
                float side = Mathf.Max(box.size.x, box.size.z) * 1.5f + .3f;
                cell = side / N; x0 = box.center.x - side / 2; z0 = box.center.z - side / 2;
            }

            public void Add(Mesh mesh, Vector3 move)
            {
                using var dataArray = Mesh.AcquireReadOnlyMeshData(mesh);
                var data = dataArray[0];
                int vCount = data.vertexCount;
                if (vCount == 0) return;
                using var verts = new NativeArray<Vector3>(vCount, Allocator.Temp);
                data.GetVertices(verts);
                int subCount = data.subMeshCount;
                for (int s = 0; s < subCount; s++)
                {
                    var sm = data.GetSubMesh(s);
                    if (sm.topology != MeshTopology.Triangles || sm.indexCount < 3) continue;
                    using var idx = new NativeArray<int>(sm.indexCount, Allocator.Temp);
                    data.GetIndices(idx, s);
                    for (int i = 0; i < idx.Length; i += 3)
                        Fill(verts[idx[i]] + move, verts[idx[i + 1]] + move, verts[idx[i + 2]] + move);
                }
            }

            void Fill(Vector3 a, Vector3 b, Vector3 c)
            {
                float low = Mathf.Max(0, Mathf.Min(a.y, Mathf.Min(b.y, c.y)));
                float close = 1 - low / Near, high = 1 - low / Far;
                if (high <= 0) return;
                int xa = Cell(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - x0), xb = Cell(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - x0);
                int za = Cell(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - z0), zb = Cell(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - z0);
                bool small = xb - xa < 2 && zb - za < 2; // ince parça hücrelerin arasına düşmesin
                for (int z = za; z <= zb; z++)
                    for (int x = xa; x <= xb; x++)
                    {
                        if (!small && !Inside(x0 + (x + .5f) * cell, z0 + (z + .5f) * cell, a, b, c)) continue;
                        int i = z * N + x;
                        if (close > near[i]) near[i] = close;
                        if (high > far[i]) far[i] = high;
                    }
            }
            int Cell(float v) => Mathf.Clamp((int)(v / cell), 0, N - 1);

            static bool Inside(float x, float z, Vector3 a, Vector3 b, Vector3 c)
            {
                float d1 = (x - b.x) * (a.z - b.z) - (a.x - b.x) * (z - b.z), d2 = (x - c.x) * (b.z - c.z) - (b.x - c.x) * (z - c.z), d3 = (x - a.x) * (c.z - a.z) - (c.x - a.x) * (z - a.z);
                return !((d1 < 0 || d2 < 0 || d3 < 0) && (d1 > 0 || d2 > 0 || d3 > 0));
            }

            public void Soften() { Blur(near, 1); Blur(near, 1); Blur(far, 3); Blur(far, 3); Blur(far, 2); }

            void Blur(float[] map, int reach)
            {
                Line(map, blur, 1, N, reach); Line(blur, map, N, 1, reach);
            }
            static void Line(float[] from, float[] to, int along, int across, int reach)
            {
                for (int k = 0; k < N; k++)
                    for (int i = 0; i < N; i++)
                    {
                        float sum = 0;
                        for (int j = -reach; j <= reach; j++) if (i + j >= 0 && i + j < N) sum += from[k * across + (i + j) * along];
                        to[k * across + i * along] = sum / (reach * 2 + 1);
                    }
            }

            /// Yerdeki noktanın karanlığı, 0-1.
            public float At(float x, float z)
            {
                float fx = (x - x0) / cell - .5f, fz = (z - z0) / cell - .5f;
                if (fx < 0 || fz < 0 || fx >= N - 1 || fz >= N - 1) return 0;
                int ix = (int)fx, iz = (int)fz, i = iz * N + ix; fx -= ix; fz -= iz;
                float a = (1 - fx) * (1 - fz), b = fx * (1 - fz), c = (1 - fx) * fz, d = fx * fz;
                float close = near[i] * a + near[i + 1] * b + near[i + N] * c + near[i + N + 1] * d;
                float wide = far[i] * a + far[i + 1] * b + far[i + N] * c + far[i + N + 1] * d;
                return 1 - (1 - close * NearDark) * (1 - wide * FarDark);
            }
        }

        /// Üç noktalı stüdyo ışığı: ana ışık sol üstten sıcak, dolgu sağdan serin, kontur arkadan. Salonun güneşi çekim süresince kapalıdır.
        internal sealed class Lights : IDisposable
        {
            static readonly Color Warm = new(1, .955f, .88f), Cool = new(.78f, .86f, 1), White = new(1, .98f, .94f);
            static readonly Color Sky = new(.50f, .53f, .60f), Middle = new(.40f, .40f, .43f), Low = new(.26f, .24f, .24f);
            readonly GameObject set;
            readonly Light[] lamps = new Light[3];
            Light hall;
            bool lit, active;
            (AmbientMode mode, Color sky, Color middle, Color low) before;

            public Lights(float yaw, bool keepReusable = false)
            {
                set = new GameObject("ThumbLights");
                lamps[0] = Lamp(Warm, 1.35f, 48, yaw + 42, true);
                lamps[1] = Lamp(Cool, .4f, 18, yaw - 58, false);
                lamps[2] = Lamp(White, .9f, 34, yaw + 158, false);
                if (keepReusable) set.SetActive(false);
                else Begin(yaw);
            }

            public void Begin(float yaw)
            {
                if (!active)
                {
                    hall = RenderSettings.sun; lit = hall && hall.enabled; if (lit) hall.enabled = false;
                    before = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
                    (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (AmbientMode.Trilight, Sky, Middle, Low);
                    set.SetActive(true);
                    active = true;
                }
                lamps[0].transform.rotation = Quaternion.Euler(48, yaw + 42, 0);
                lamps[1].transform.rotation = Quaternion.Euler(18, yaw - 58, 0);
                lamps[2].transform.rotation = Quaternion.Euler(34, yaw + 158, 0);
            }

            public void End()
            {
                if (!active) return;
                set.SetActive(false);
                if (lit) hall.enabled = true;
                (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = before;
                active = false;
            }

            Light Lamp(Color colour, float power, float down, float turn, bool shadow)
            {
                var l = new GameObject("Lamp").AddComponent<Light>(); l.transform.SetParent(set.transform);
                l.transform.rotation = Quaternion.Euler(down, turn, 0);
                l.type = LightType.Directional; l.color = colour; l.intensity = power;
                l.shadows = shadow ? LightShadows.Soft : LightShadows.None; l.shadowStrength = .55f;
                return l;
            }

            public void Dispose()
            {
                End();
                if (set) DestroyImmediate(set); // hemen: bu karede salona vurmasın
            }
        }
    }
}
