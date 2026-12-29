using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Casino.EditorTools
{
    /// Üst şeridin ve soldaki rayın simgeleri (#1156): sirenin sönük ve kehribar hâli Alarm.png'den boyanır, "Stats" için çubuk grafik oyunun kendi şekilleriyle çekilir.
    /// Öteki simgeleri Tools/make_icons.py Blender'da çizer.
    public static class IconMaker
    {
        const string Folder = "Assets/Resources/Icons/";

        [MenuItem("Casino/Arayüz Simgelerini Yaz")]
        public static void Run()
        {
            Siren("SirenOff", new Color(.17f, .20f, .26f), new Color(.60f, .67f, .77f), .62f);
            Siren("SirenAmber", new Color(.42f, .20f, .03f), new Color(1, .80f, .36f), 1.05f);
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Chart();
            AssetDatabase.Refresh();
            Debug.Log("SIMGE OK");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }

        /// Lambanın kırmızısı iki renk arasında yeniden boyanır, çevresindeki ışık çizgileri silinir. Krom taban olduğu gibi kalır.
        static void Siren(string name, Color dark, Color light, float gain)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(Folder + "Alarm.png"));
            var p = t.GetPixels();
            for (int i = 0; i < p.Length; i++)
            {
                if (p[i].a <= 0) continue;
                Color.RGBToHSV(p[i], out float h, out float s, out float v);
                float y = i / t.width / (float)t.height;
                bool ray = h is > .10f and < .22f && v > .6f, lamp = (h < .09f || h > .93f) && s > .12f;
                if (ray) { p[i] = Color.clear; continue; }
                if (!lamp) continue;
                float glow = Mathf.Clamp01((v * (1 - s * .55f) - .22f) * 1.6f * gain); // parlak nokta yerinde kalır
                var c = Color.Lerp(dark, light, glow); c.a = p[i].a;
                p[i] = y < .22f ? Color.Lerp(p[i].grayscale * Color.white, c, .35f) : c; c = p[i]; c.a = Mathf.Max(c.a, 0); p[i] = c;
            }
            t.SetPixels(p); t.Apply();
            File.WriteAllBytes(Folder + name + ".png", t.EncodeToPNG()); Object.DestroyImmediate(t);
        }

        /// Ahşap ayak üstünde yükselen üç çubuk.
        static void Chart()
        {
            var k = new MeshKit();
            k.Box(new Vector3(0, .05f, 0), new Vector3(1.06f, .1f, .46f), Pal.WoodDark, .025f);
            k.Box(new Vector3(0, .115f, 0), new Vector3(.98f, .03f, .38f), Pal.Gold, .01f);
            foreach (var (x, h, colour) in new[] { (-.31f, .3f, Pal.Red), (0f, .54f, Pal.Teal), (.31f, .84f, Pal.Gold) })
                k.Box(new Vector3(x, .13f + h / 2, 0), new Vector3(.24f, h, .26f), colour, .03f);
            var home = new GameObject("Studio").transform; var (cam, rt) = ThumbStudio.Rig(home);
            var root = new GameObject("Chart"); root.transform.position = ThumbStudio.At;
            var g = Mats.Spawn("chart", k, root.transform); var box = g.GetComponent<MeshFilter>().sharedMesh.bounds;
            var shot = new Texture2D(ThumbStudio.W, ThumbStudio.H, TextureFormat.RGBA32, true);
            ThumbStudio.Shoot(shot, cam, box, Quaternion.Euler(24, 28, 0), null);
            // ortadaki kareyi üçte bire indir: 384 -> 128, renk saydamlığıyla tartılır
            const int n = 128; int step = ThumbStudio.H / n, left = (ThumbStudio.W - ThumbStudio.H) / 2; var from = shot.GetPixels(); var to = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    Color sum = Color.clear; float a = 0;
                    for (int j = 0; j < step; j++) for (int i = 0; i < step; i++) { var c = from[(y * step + j) * ThumbStudio.W + left + x * step + i]; sum += c * c.a; a += c.a; }
                    if (a > 0) { sum /= a; sum.a = a / (step * step); to[y * n + x] = sum; }
                }
            var icon = new Texture2D(n, n, TextureFormat.RGBA32, false); icon.SetPixels(to); icon.Apply();
            File.WriteAllBytes(Folder + "Chart.png", icon.EncodeToPNG());
            cam.targetTexture = null; rt.Release();
            foreach (var o in new Object[] { icon, shot, root, home.gameObject }) Object.DestroyImmediate(o);
        }
    }
}
