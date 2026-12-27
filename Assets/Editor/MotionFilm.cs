using System;
using System.Collections;
using System.IO;
using Casino.Tycoon;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Hareketleri yakından çeker: Builds/<ad>_00.jpg, _01.jpg ... saniyede 20 kare. ffmpeg ile videoya çevrilir.
    static class MotionFilm
    {
        const int Wide = 640, High = 480;
        const float Gap = .05f;

        /// Oyun saatiyle seconds saniye boyunca at'e bakarak çeker. quarter: kameranın durduğu köşe.
        internal static IEnumerator Take(string name, Func<Vector3> at, float seconds, float size = 1.15f, int quarter = 0)
        {
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
            foreach (var old in Directory.GetFiles(dir, name + "_*.jpg")) File.Delete(old);
            var cam = new GameObject("FilmCamera").AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled = false;
            cam.rect = new Rect(0, 0, 1, 1);
            cam.orthographicSize = size;
            cam.transform.rotation = Quaternion.Euler(IsoCamera.Pitch, 45 + quarter * 90, 0);
            var rt = new RenderTexture(Wide, High, 24);
            var tex = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            float from = Game.I.Clock;
            for (int i = 0; i * Gap < seconds && Game.I.Phase == Phase.Night; i++)
            {
                while (Game.I.Clock < from + i * Gap && Game.I.Phase == Phase.Night) yield return 1;
                cam.transform.position = at() + Vector3.up * .55f - cam.transform.forward * IsoCamera.Dist;
                cam.Render();
                var old = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
                RenderTexture.active = old;
                File.WriteAllBytes(Path.Combine(dir, $"{name}_{i:00}.jpg"), tex.EncodeToJPG(90));
            }
            cam.targetTexture = null;
            Object.Destroy(cam.gameObject);
            Object.Destroy(rt);
            Object.Destroy(tex);
        }

        internal static IEnumerator Until(float seconds, Func<bool> done)
        {
            float end = Game.I.Clock + seconds;
            while (Game.I.Phase == Phase.Night && Game.I.Clock < end && !done()) yield return 1;
        }
    }
}
