using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;

namespace Casino.Tycoon
{
    /// Kartlarda ve pencerelerde görünen yüzler. Oyundaki modelin kendisinden çekilir (StoryUI.Portraits yöntemi).
    /// Işığı kendinindir: aynı kişi her mekânda, gece de gündüz de aynı renkte çıkar.
    public static class Portraits
    {
        static readonly Dictionary<string, Texture2D> faces = new();

        const int N = 192;
        static readonly Color Background = new(.38f, .5f, .5f);
        static readonly Vector3 At = new(60, -300, 0);
        static readonly byte[] blank = Blank();
        static readonly Queue<(Texture2D texture, Look face, Random.State seed)> queue = new();
        static Runner runner;
        static Camera cam;
        static RenderTexture rt;
        static int frame = -1;

        static byte[] Blank()
        {
            Color32 colour = Background;
            var pixels = new byte[N * N * 3];
            for (int i = 0; i < pixels.Length; i += 3)
            {
                pixels[i] = colour.r; pixels[i + 1] = colour.g; pixels[i + 2] = colour.b;
            }
            return pixels;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Clear(); frame = -1;
            if (runner) Kill(runner.gameObject);
            runner = null;
            Release();
            Application.quitting -= Clear;
            Application.quitting += Clear;
            SceneManager.sceneLoaded -= Loaded;
            SceneManager.sceneLoaded += Loaded;
        }

        static void Clear() { faces.Clear(); queue.Clear(); }
        static void Loaded(UnityEngine.SceneManagement.Scene scene, LoadSceneMode mode) => EnsureRunner();
        static void EnsureRunner()
        {
            if (!runner && queue.Count > 0)
                runner = new GameObject("Portraits") { hideFlags = HideFlags.HideInHierarchy }.AddComponent<Runner>();
        }

        sealed class Runner : MonoBehaviour
        {
            void LateUpdate()
            {
                if (runner != this || queue.Count == 0 || frame == Time.frameCount || PersonFigure.UploadedThisFrame) return;
                frame = Time.frameCount;
                Draw(2);
            }
            void OnDestroy()
            {
                if (runner != this) return;
                runner = null;
                Release();
            }
        }

        /// key: aynı yüzü bir daha çekmemek için. Görünüşü kart açılırken al.
        public static Texture2D Of(string key, Func<Look> look)
        {
            if (faces.TryGetValue(key, out var t) && t) { EnsureRunner(); return t; }
            var face = look();
            t = new Texture2D(N, N, TextureFormat.RGB24, false);
            if (Application.isPlaying)
            {
                t.LoadRawTextureData(blank);
                t.Apply(false);
            }
            var seed = Random.state;
            _ = Random.value; // Init'in zarı çağrıldığı karede kalsın
            queue.Enqueue((t, face, seed));
            if (Application.isPlaying) EnsureRunner(); else Draw(1);
            return faces[key] = t;
        }

        static void Kill(Object o) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }

        static void Release()
        {
            if (cam) { cam.targetTexture = null; Kill(cam.gameObject); }
            if (rt) { rt.Release(); Kill(rt); }
            cam = null; rt = null;
        }

        static void CameraReady()
        {
            if (cam && rt) return;
            Release();
            cam = new GameObject("StaffPortraitCam") { hideFlags = HideFlags.HideInHierarchy }.AddComponent<Camera>();
            cam.enabled = false; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Background;
            cam.nearClipPlane = .1f; cam.farClipPlane = 20; cam.allowHDR = false;
            rt = new RenderTexture(N, N, 24, RenderTextureFormat.ARGB32) { antiAliasing = 2 };
            cam.targetTexture = rt;
        }

        // İki modelin renkleri birlikte yüklensin. Kameranın önüne tek tek çıkarlar.
        static readonly (Texture2D texture, GameObject model, bool hat)[] batch = new (Texture2D, GameObject, bool)[2];
        static void Draw(int limit)
        {
            int count = 0;
            var before = RenderTexture.active;
            try
            {
                while (count < limit && queue.Count > 0)
                {
                    var (texture, face, seed) = queue.Dequeue();
                    if (!texture) continue;
                    var model = new GameObject("StaffPortrait");
                    batch[count++] = (texture, model, face.hat != Hat.None);
                    model.transform.SetPositionAndRotation(At, Quaternion.Euler(0, 180, 0));
                    var body = model.AddComponent<PersonBody>();
                    var dice = Random.state;
                    try { Random.state = seed; body.Init(face); }
                    finally { Random.state = dice; }
                    body.enabled = false;
                    model.SetActive(false);
                }
                if (count == 0) return;
                CameraReady();
                PersonFigure.Upload();
                var rot = Quaternion.Euler(6, -22, 0);
                for (int i = 0; i < count; i++)
                {
                    var (texture, model, hat) = batch[i];
                    model.SetActive(true);
                    cam.orthographicSize = hat ? .43f : .37f;
                    cam.transform.SetPositionAndRotation(At + Vector3.up * (hat ? 1.01f : .95f) - rot * Vector3.forward * 6, rot);
                    using (new Studio()) cam.Render();
                    model.SetActive(false);
                    RenderTexture.active = rt;
                    texture.ReadPixels(new Rect(0, 0, N, N), 0, 0);
                    texture.Apply(false);
                    RenderTexture.active = before;
                }
            }
            finally
            {
                RenderTexture.active = before;
                for (int i = 0; i < count; i++)
                {
                    batch[i].model.SetActive(false); Kill(batch[i].model); batch[i] = default;
                }
                if (queue.Count == 0) Release();
            }
        }

        /// Çekim süresince salonun ışığını kapatıp sabit bir ışık yakar, sonra her şeyi eski hâline koyar.
        public sealed class Studio : IDisposable
        {
            static readonly Color Warm = new(1, .941f, .847f), Sky = new(.62f, .64f, .72f), Middle = new(.5f, .46f, .48f), Low = new(.3f, .25f, .25f);
            readonly Light hall, lamp;
            readonly bool lit;
            readonly AmbientMode mode;
            readonly Color sky, middle, low;

            public Studio()
            {
                hall = RenderSettings.sun;
                lit = hall && hall.enabled;
                (mode, sky, middle, low) = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor);
                if (lit) hall.enabled = false;
                lamp = new GameObject("PortraitLight").AddComponent<Light>();
                lamp.type = LightType.Directional;
                lamp.shadows = LightShadows.None;
                lamp.color = Warm;
                lamp.intensity = 1.25f;
                lamp.transform.rotation = Quaternion.Euler(50, 12, 0);
                (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (AmbientMode.Trilight, Sky, Middle, Low);
            }

            public void Dispose()
            {
                Object.DestroyImmediate(lamp.gameObject); // hemen: bu karede salona vurmasın
                if (lit) hall.enabled = true;
                (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (mode, sky, middle, low);
            }
        }
    }
}
