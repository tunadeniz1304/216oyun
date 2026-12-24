using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Casino.Tycoon
{
    /// Kartlarda ve pencerelerde görünen yüzler. Oyundaki modelin kendisinden çekilir (StoryUI.Portraits yöntemi).
    /// Işığı kendinindir: aynı kişi her mekânda, gece de gündüz de aynı renkte çıkar.
    public static class Portraits
    {
        static readonly Dictionary<string, Texture2D> faces = new();

        /// key: aynı yüzü bir daha çekmemek için. look yalnız ilk çekimde sorulur.
        public static Texture2D Of(string key, Func<Look> look)
        {
            if (faces.TryGetValue(key, out var t) && t) return t;

            const int N = 192;
            var at = new Vector3(60, -300, 0);
            var camera = new GameObject("StaffPortraitCam");
            var cam = camera.AddComponent<Camera>();
            cam.enabled = false; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.38f, .5f, .5f);
            cam.nearClipPlane = .1f; cam.farClipPlane = 20; cam.allowHDR = false;
            var rt = new RenderTexture(N, N, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt;

            var model = new GameObject("StaffPortrait");
            model.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 180, 0));
            var face = look();
            var body = model.AddComponent<PersonBody>();
            body.Init(face);
            body.enabled = false;

            bool hat = face.hat != Hat.None;
            var rot = Quaternion.Euler(6, -22, 0);
            cam.orthographicSize = hat ? .43f : .37f;
            camera.transform.SetPositionAndRotation(at + Vector3.up * (hat ? 1.01f : .95f) - rot * Vector3.forward * 6, rot);
            using (new Studio()) cam.Render();

            t = new Texture2D(N, N, TextureFormat.RGB24, false);
            var before = RenderTexture.active;
            RenderTexture.active = rt;
            t.ReadPixels(new Rect(0, 0, N, N), 0, 0);
            t.Apply();
            RenderTexture.active = before;

            model.SetActive(false); // Destroy kare sonunda; sıradaki portreye karışmasın
            Object.Destroy(model);
            cam.targetTexture = null;
            Object.Destroy(camera);
            rt.Release();
            Object.Destroy(rt);
            return faces[key] = t;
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
