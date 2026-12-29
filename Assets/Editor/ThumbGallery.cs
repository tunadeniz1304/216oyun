using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Katalog resimleri ve portreler yan yana, kartın resim zemini üstünde (#1154): kenarda hale var mı, yüz kareyi dolduruyor mu?
    /// Oyunu açmaz. Resimler Builds/katalog_*.png ve portre_*.png.
    public static class ThumbGallery
    {
        static readonly Color32 Stage = new(0x30, 0x3C, 0x50, 255);

        [MenuItem("Casino/Katalog Resmi ve Portre Galerisi")]
        public static void Run()
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Directory.CreateDirectory("Builds");
            Game.Open(new List<GameSystem>()); // yüzler ve eşya renkleri House Edge'inkiler olsun
            try { Items(); Faces(); } finally { Game.Close(); }
            Debug.Log("KATALOG OK");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        static void Items()
        {
            var home = new GameObject("Studio").transform; var (cam, rt) = ThumbStudio.Rig(home);
            var cells = new List<Color32[]>(); double worst = 0, total = 0;
            foreach (var def in Catalog.All)
            {
                double from = EditorApplication.timeSinceStartup;
                var t = ThumbStudio.Take(def, cam, home);
                double took = (EditorApplication.timeSinceStartup - from) * 1000; total += took; worst = System.Math.Max(worst, took);
                cells.Add(Over(t.GetPixels32(1), Stage)); Object.DestroyImmediate(t);
            }
            Debug.Log($"KATALOG {cells.Count} resim, ortalama {total / cells.Count:0.0} ms, en uzun {worst:0.0} ms");
            cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(home.gameObject);
            const int page = 48;
            for (int p = 0; p * page < cells.Count; p++) Sheet($"Builds/katalog_{p + 1}.png", cells.Skip(p * page).Take(page).ToList(), ThumbStudio.W / 2, ThumbStudio.H / 2, 8);
        }

        static void Faces()
        {
            var old = World.I; var world = World.I = new GameObject("PortraitWorld").AddComponent<World>(); // duruş dünyaya bakar
            var cells = new List<Color32[]>();
            foreach (Who who in System.Enum.GetValues(typeof(Who))) Add("who " + who, Look.Of(who));
            foreach (var f in Directory.GetFiles("Assets/Resources/Models/People", "*.bytes").Select(Path.GetFileNameWithoutExtension).OrderBy(n => n).Where((_, i) => i % 3 == 0)) Add("figure " + f, new Look { role = Role.Guest, figure = f });
            void Add(string key, Look look) { var t = Portraits.Of("galeri " + key, () => look); cells.Add(Over(t.GetPixels32(), Stage)); Object.DestroyImmediate(t); }
            int n = Mathf.RoundToInt(Mathf.Sqrt(cells[0].Length));
            Sheet("Builds/portre_1.png", cells.Take(40).ToList(), n, n, 8); Sheet("Builds/portre_2.png", cells.Skip(40).Take(40).ToList(), n, n, 8);
            Object.DestroyImmediate(world.gameObject); World.I = old;
        }

        /// Katalog resmi sıkıştırılmıştır, dosyaya düz kopyası yazılır.
        public static byte[] Png(Texture2D pic)
        {
            var t = new Texture2D(pic.width, pic.height, TextureFormat.RGBA32, false); t.SetPixels32(pic.GetPixels32());
            var png = t.EncodeToPNG(); Object.DestroyImmediate(t); return png;
        }

        static Color32[] Over(Color32[] p, Color32 under)
        {
            var o = new Color32[p.Length];
            for (int i = 0; i < p.Length; i++) { var c = Color.Lerp(((Color)under).linear, ((Color)p[i]).linear, p[i].a / 255f); c.a = 1; o[i] = c.gamma; }
            return o;
        }

        static void Sheet(string file, List<Color32[]> cells, int w, int h, int across)
        {
            if (cells.Count == 0) return;
            const int gap = 6; int rows = (cells.Count + across - 1) / across;
            var t = new Texture2D(across * (w + gap), rows * (h + gap), TextureFormat.RGB24, false);
            t.SetPixels32(Enumerable.Repeat(new Color32(0x15, 0x1A, 0x23, 255), t.width * t.height).ToArray());
            for (int i = 0; i < cells.Count; i++) t.SetPixels32(i % across * (w + gap), (rows - 1 - i / across) * (h + gap), w, h, cells[i]);
            File.WriteAllBytes(file, t.EncodeToPNG()); Object.DestroyImmediate(t);
        }
    }
}
