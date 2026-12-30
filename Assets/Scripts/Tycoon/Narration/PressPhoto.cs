using System.Collections.Generic;
using System.IO;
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

        /// Bu haber için saklanan kare, yoksa null.
        public static Texture2D Shot(string story) => Has(story) ? shots[story] : null;

        /// Kareyi küçük JPG olarak base64 metne çevirir (duvardaki ilk gece fotoğrafı, ~20 KB altı).
        public static string ToJpgBase64(Texture2D source, int width = 256, int quality = 75)
        {
            if (!source) return "";
            int high = Mathf.RoundToInt(width * (source.height / (float)source.width));
            var small = new Texture2D(width, high, TextureFormat.RGB24, false);
            var rt = RenderTexture.GetTemporary(width, high, 0, RenderTextureFormat.ARGB32);
            var old = RenderTexture.active;
            Graphics.Blit(source, rt);
            RenderTexture.active = rt;
            small.ReadPixels(new Rect(0, 0, width, high), 0, 0);
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(rt);
            string text = System.Convert.ToBase64String(small.EncodeToJPG(quality));
            if (Application.isPlaying) Object.Destroy(small); else Object.DestroyImmediate(small);
            return text;
        }

        /// O anı bu haber için saklar. Haberin eskisi varsa yerine geçer.
        public static void Take(string story, Vector3 at, float size)
        {
            if (Has(story)) Object.Destroy(shots[story]);
            shots[story] = Shoot(at, size);
        }

        // Sahne planı bilir, haber ise gelenleri sayar.
        public static void Opening(int tier, string story)
        {
            string key = NewsTexts.Opening(tier);
            if (key != story && shots.Remove(key, out var photo)) shots[story] = photo;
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

        public const int PhotoWide = 1920, PhotoHigh = 1080;
        public static string PhotoDir => System.IO.Path.Combine(Application.persistentDataPath, "Photos");

        /// Dosya adı: mekân adı küçük ASCII harf, rakam ve tireden oluşur.
        public static string BuildFileName(string venueName, int night, System.DateTime? now = null)
        {
            var slug = new System.Text.StringBuilder();
            foreach (char c in (venueName ?? "").ToLowerInvariant())
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) slug.Append(c);
                else if (slug.Length > 0 && slug[^1] != '-') slug.Append('-');
            }
            while (slug.Length > 0 && slug[^1] == '-') slug.Length--;
            string name = slug.Length == 0 ? "venue" : slug.ToString();
            return $"HouseEdge_{name}_Night{Mathf.Max(1, night)}_{(now ?? System.DateTime.Now):yyyyMMdd_HHmmss}.png";
        }

        /// Mekân basamağına göre fotoğraf çerçevesinin rengi.
        public static Color FrameColorOf(int tier)
        {
            string hex = tier == 2 ? "#9B6BFF" : tier >= 3 ? "#D4A23A" : "#8C6239";
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.white;
        }

        /// Oyuncunun baktığı kareyi sepya olmadan, ince çerçeveli ve tam renkli çeker.
        public static Texture2D ShootColor(int width = PhotoWide, int height = PhotoHigh) => ShootColor(width, height, 1);

        static Texture2D ShootColor(int width, int height, int tier)
        {
            if (IsoCamera.I == null || IsoCamera.I.cam == null) return null;
            width = Mathf.Max(1, width); height = Mathf.Max(1, height);
            var live = IsoCamera.I.cam;
            var g = new GameObject("PressCamColor");
            var cam = g.AddComponent<Camera>();
            cam.CopyFrom(live);
            cam.enabled = false;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt;
            cam.aspect = width / (float)height;
            cam.orthographicSize = live.orthographicSize;
            g.transform.SetPositionAndRotation(live.transform.position, live.transform.rotation);
            cam.Render();

            var t = new Texture2D(width, height, TextureFormat.RGB24, false);
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            t.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = old;
            var px = t.GetPixels32();
            Color fc = FrameColorOf(tier);
            var frame = new Color32((byte)Mathf.RoundToInt(fc.r * 255f), (byte)Mathf.RoundToInt(fc.g * 255f), (byte)Mathf.RoundToInt(fc.b * 255f), 255);
            const int edge = 4;
            for (int y = 0; y < height; y++)
            {
                bool edgeY = y < edge || y >= height - edge;
                for (int x = 0; x < width; x++)
                    if (edgeY || x < edge || x >= width - edge) px[y * width + x] = frame;
            }
            t.SetPixels32(px);
            t.Apply();
            cam.targetTexture = null;
            rt.Release();
            Object.Destroy(rt);
            Object.Destroy(g);
            return t;
        }

        /// Salonun fotoğrafını PNG olarak kaydeder; klasörü açar ve tam yolu döndürür.
        public static string SaveVenuePhoto(string venueName, int night, int tier = 1, string dir = null)
        {
            if (IsoCamera.I == null || IsoCamera.I.cam == null) return null;
            var t = ShootColor(PhotoWide, PhotoHigh, tier);
            if (t == null) return null;
            try
            {
                string folder = dir ?? PhotoDir;
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, BuildFileName(venueName, night));
                File.WriteAllBytes(path, t.EncodeToPNG());
                WebGLFiles.Sync();
                return path;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Fotoğraf kaydedilemedi: " + e.Message);
                return null;
            }
            finally
            {
                Object.Destroy(t);
            }
        }
    }
}
