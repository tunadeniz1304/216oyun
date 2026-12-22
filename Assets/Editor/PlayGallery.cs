using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Casino.Tycoon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Oyunu gerçekten açıp gezen galerilerin ortak yanı: sahneyi oynatır, düğmelere basar, ekranı Builds/ içine çeker, sorunları toplar.
    /// Oyuncunun kaydına dokunmaz: geçici bir klasöre kaydeder. Komut satırından -quit olmadan çalıştırılır.
    public static class PlayGallery
    {
        public static readonly List<string> Problems = new();
        static string title;
        static IEnumerator walk;
        static int wait;

        /// Gezinti oyun açılınca başlar. Adım bir sayı verirse o kadar kare beklenir.
        public static void Run(string name, Func<IEnumerator> steps)
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/Scenes/Casino.unity");
            Problems.Clear();
            title = name;
            Saves.Dir = Path.Combine(Path.GetTempPath(), "HouseEdgeWalk_" + Guid.NewGuid().ToString("N"));
            Application.logMessageReceived += Listen;
            walk = Whole(steps);
            wait = 0;
            EditorApplication.update += Step; // proje oyuna girerken alanı yeniden yüklemez, bağlantı kopmaz
            EditorApplication.EnterPlaymode();
        }

        /// Oyunun her konsol hatası sorundur. Editörün kendi arama dizini açılışta hata verebiliyor, o bizim değil.
        static void Listen(string text, string stack, LogType type)
        {
            if ((type is LogType.Error or LogType.Exception or LogType.Assert) && !stack.Contains("UnityEditor.Search")) Problems.Add("Konsol: " + text);
        }

        static void Step()
        {
            if (!EditorApplication.isPlaying || wait-- > 0) return;
            bool more;
            try { more = walk.MoveNext(); } catch (Exception e) { Problems.Add(e.ToString()); more = false; }
            if (more) { wait = walk.Current is int n ? n : 1; return; }

            EditorApplication.update -= Step;
            Application.logMessageReceived -= Listen;
            if (Directory.Exists(Saves.Dir)) Directory.Delete(Saves.Dir, true);
            foreach (var p in Problems) Debug.Log($"{title} SORUN {p}");
            Debug.Log(Problems.Count == 0 ? $"{title} OK" : $"{title} {Problems.Count} SORUN");
            if (Application.isBatchMode) { EditorApplication.Exit(Problems.Count == 0 ? 0 : 1); return; }
            EditorApplication.ExitPlaymode();
            Saves.Dir = null;
        }

        static IEnumerator Whole(Func<IEnumerator> steps)
        {
            while (!TycoonHud.I || !GameRunner.I || !IsoCamera.I) yield return 1;
            yield return 5;
            var doc = TycoonHud.I.GetComponent<UIDocument>();
            panel = Object.Instantiate(doc.panelSettings);
            doc.panelSettings = panel;
            Root = doc.rootVisualElement;
            Size(1280, 720);
            yield return 5;
            for (var e = steps(); e.MoveNext();) yield return e.Current;
        }

        // ---------- gezintinin kullandıkları ----------
        public static VisualElement Root { get; private set; }
        static PanelSettings panel;

        public static void Check(bool ok, string what) { if (!ok) Problems.Add(what); }

        public static void Click(VisualElement e)
        {
            if (e == null) { Problems.Add("tıklanacak öğe yok"); return; }
            using var click = ClickEvent.GetPooled();
            click.target = e;
            e.SendEvent(click);
        }

        public static VisualElement Pin(string name) => Root.Query(className: "map-pin").ToList().Find(p => p.Q<Label>(className: "map-name").text == name);
        public static VisualElement MenuButton(string text) => Root.Query(className: "he-menu").ToList().Find(b => b.Q<Label>().text == text);

        // ---------- resim ----------
        static RenderTexture ui, hall;

        public static void Size(int w, int h)
        {
            ui = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            hall = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            panel.targetTexture = ui;
            panel.clearColor = true;
            panel.colorClearValue = Color.clear;
            IsoCamera.I.cam.targetTexture = hall;
        }

        static Color32[] Read(RenderTexture rt)
        {
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            RenderTexture.active = old;
            var a = t.GetPixels32();
            Object.DestroyImmediate(t);
            return a;
        }

        /// Ekranı Builds/file.png olarak yazar.
        public static void Shot(string file)
        {
            IsoCamera.I.cam.Render();
            Color32[] top = Read(ui), back = Read(hall);
            for (int i = 0; i < top.Length; i++)
            {
                float a = top[i].a / 255f;
                top[i] = new Color32(Over(top[i].r, back[i].r, a), Over(top[i].g, back[i].g, a), Over(top[i].b, back[i].b, a), 255);
            }
            var t = new Texture2D(ui.width, ui.height, TextureFormat.RGB24, false);
            t.SetPixels32(top);
            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, file + ".png"), t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }
        static byte Over(byte top, byte back, float a) => (byte)Mathf.Clamp(top + back * (1 - a), 0, 255);
    }
}
