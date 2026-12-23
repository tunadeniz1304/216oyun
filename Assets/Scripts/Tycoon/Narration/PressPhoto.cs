using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Gazetenin fotoğrafı. Gece çekilir, sabah basılan habere uyan seçilir. Kaydedilmez: oyun arada kapandıysa salonun o anki hâli çekilir.
    public static class PressPhoto
    {
        const int Wide = 720, High = 380;

        /// Haber adına göre kareler. "" herhangi bir habere uyar.
        static readonly Dictionary<string, Texture2D> shots = new();
        static Texture2D shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { shots.Clear(); shown = null; }

        /// Bu haber için kare var mı?
        public static bool Has(string story) => shots.TryGetValue(story, out var t) && t;

        /// O anı bu haber için saklar. Haberin eskisi varsa yerine geçer.
        public static void Take(string story, Vector3 at, float size)
        {
            if (Has(story)) Object.Destroy(shots[story]);
            shots[story] = Shoot(at, size);
        }

        /// Sabah: basılan haberin karesi kalır, sırasını bekleyen haberinki saklanır, gerisi atılır. story null: gazete yok.
        public static void Develop(string story, System.Predicate<string> waits)
        {
            if (shown) Object.Destroy(shown);
            shown = null;
            if (story != null) shown = Has(story) ? shots[story] : Has("") ? shots[""] : null;
            foreach (var key in new List<string>(shots.Keys))
            {
                if (key != story && waits(key)) continue;
                if (shots[key] && shots[key] != shown) Object.Destroy(shots[key]);
                shots.Remove(key);
            }
        }

        /// Basılan gazetenin fotoğrafı.
        public static Texture2D Shown => shown ? shown : shown = Shoot(Vector3.zero, 5);

        /// En kalabalık oyunun yeri; oyun yoksa salonun ortası.
        public static Vector3 BusiestTable()
        {
            PlacedItem best = null;
            int most = -1;
            foreach (var p in World.I.items.Values)
            {
                if (!Economy.IsGame(p.data)) continue;
                int n = 0;
                foreach (var s in p.seats) if (s.user && s.user.Seated) n++;
                if (n > most) (most, best) = (n, p);
            }
            return best ? best.transform.position : Vector3.zero;
        }

        /// O an salondan çekilir, eski baskı rengine çevrilir. Eski modların gazetesi de (Story.Snap) bunu kullanır.
        public static Texture2D Shoot(Vector3 at, float size)
        {
            var g = new GameObject("PressCam");
            var cam = g.AddComponent<Camera>();
            cam.CopyFrom(IsoCamera.I.cam);
            cam.enabled = false;
            var rt = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.orthographicSize = size;
            var rot = Quaternion.Euler(IsoCamera.Pitch, IsoCamera.I.Yaw, 0);
            g.transform.SetPositionAndRotation(at + Vector3.up * .7f - rot * Vector3.forward * IsoCamera.Dist, rot);
            cam.Render();

            var t = new Texture2D(Wide, High, TextureFormat.RGB24, false);
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            t.ReadPixels(new Rect(0, 0, Wide, High), 0, 0);
            RenderTexture.active = old;
            var px = t.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                float l = (px[i].r * .4f + px[i].g * .45f + px[i].b * .15f) / 255f;
                l = Mathf.Pow(Mathf.Clamp01((l - .08f) * 1.25f), .85f);
                px[i] = Color.Lerp(new Color(.17f, .14f, .12f), new Color(.96f, .92f, .83f), l);
            }
            t.SetPixels32(px);
            t.Apply();
            cam.targetTexture = null;
            rt.Release();
            Object.Destroy(rt);
            Object.Destroy(g);
            return t;
        }
    }
}
