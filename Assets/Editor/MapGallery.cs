using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Casino.EditorTools
{
    /// Oyunu gerçekten açar, haritayı düğmelerine basarak gezer, her adımı Builds/map_*.png olarak çeker ve taşma arar.
    /// Oyuncunun kaydına dokunmaz: geçici bir klasöre kaydeder. Komut satırından -quit olmadan çalıştırılır.
    public static class MapGallery
    {
        [MenuItem("Casino/Harita Galerisi")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene("Assets/Scenes/Casino.unity");
            problems.Clear();
            Saves.Dir = Path.Combine(Path.GetTempPath(), "HouseEdgeMap_" + Guid.NewGuid().ToString("N"));
            Application.logMessageReceived += Listen;
            walk = Walk();
            wait = 0;
            EditorApplication.update += Step; // proje oyuna girerken alanı yeniden yüklemez, bağlantı kopmaz
            EditorApplication.EnterPlaymode();
        }

        static IEnumerator walk;
        static int wait;

        /// Oyunun her konsol hatası sorundur. Editörün kendi arama dizini açılışta hata verebiliyor, o bizim değil.
        static void Listen(string text, string stack, LogType type)
        {
            if ((type is LogType.Error or LogType.Exception or LogType.Assert) && !stack.Contains("UnityEditor.Search")) problems.Add("Konsol: " + text);
        }

        /// Gezintinin bir adımı. Adım bir sayı verirse o kadar kare beklenir.
        static void Step()
        {
            if (!EditorApplication.isPlaying || wait-- > 0) return;
            bool more;
            try { more = walk.MoveNext(); } catch (Exception e) { problems.Add(e.ToString()); more = false; }
            if (more) { wait = walk.Current is int n ? n : 1; return; }

            EditorApplication.update -= Step;
            Application.logMessageReceived -= Listen;
            if (Directory.Exists(Saves.Dir)) Directory.Delete(Saves.Dir, true);
            foreach (var p in problems) Debug.Log("HARITA SORUN " + p);
            Debug.Log(problems.Count == 0 ? "HARITA OK" : $"HARITA {problems.Count} SORUN");
            if (Application.isBatchMode) { EditorApplication.Exit(problems.Count == 0 ? 0 : 1); return; }
            EditorApplication.ExitPlaymode();
            Saves.Dir = null;
        }

        // ---------- gezinti ----------
        static readonly List<string> problems = new();
        static PanelSettings panel;
        static VisualElement root;
        static Game G => Game.I;

        static void Check(bool ok, string what) { if (!ok) problems.Add(what); }

        static IEnumerator Walk()
        {
            while (!TycoonHud.I || !GameRunner.I || !IsoCamera.I) yield return 1;
            yield return 5;
            var doc = TycoonHud.I.GetComponent<UIDocument>();
            panel = Object.Instantiate(doc.panelSettings);
            doc.panelSettings = panel;
            root = doc.rootVisualElement;
            Size(1280, 720);
            yield return 5;

            GameRunner.I.StartNew();
            yield return 10;
            Check(G.Phase == Phase.Map, "yeni oyun haritada açılmadı");
            Shot("new");

            Click(Pin("Altın Saray")); yield return 4; Shot("rival");
            Click(Pin("Nightclub")); yield return 4; Shot("order");
            Click(Pin("Back room")); yield return 4;
            Click(root.Q(className: "map-buy")); yield return 10;
            Check(G.Phase == Phase.Day && G.Cash == 1500 && G.Venue?.tier == 1, $"1. mekân: {G.Phase}, {G.Cash}");
            Shot("day");

            string before = JsonUtility.ToJson(G.ToSave());
            Click(MenuButton("City map")); yield return 6;
            Check(G.Phase == Phase.Map, "gündüzden haritaya geçilmedi");
            Shot("locked");
            Click(Pin("Back room")); yield return 4; Shot("mine");
            Click(root.Q(className: "map-back")); yield return 6;
            Check(G.Phase == Phase.Day && JsonUtility.ToJson(G.ToSave()) == before, "gidip dönmek bir şeyi değiştirdi");

            // aynı kare içinde kaç milisaniye: harita ilk açılışta takılıyor mu?
            Click(MenuButton("City map"));
            float slow = 0;
            for (int i = 0; i < 6; i++) { yield return 1; slow = Mathf.Max(slow, Time.unscaledDeltaTime); }
            Debug.Log($"HARITA en yavaş kare {slow * 1000:0} ms");

            Click(Pin("Casino")); yield return 4; Shot("casino");
            foreach (var (w, h) in new[] { (1024, 768), (1680, 720), (1920, 1080) })
            {
                Size(w, h);
                yield return 6;
                Click(Pin("Nightclub")); yield return 4; Shot($"{w}x{h}");
            }
            Size(1280, 720);
            yield return 4;

            // bir şart dolunca kart hemen değişir, hepsi dolunca kilit açılır
            G.Set(Stat.Reputation, 45, "Test"); yield return 4; Shot("mixed");
            G.Find<CityMap>().FinishGoals(true);
            G.Set(Stat.Cash, 6000, "Test");
            yield return 4; Shot("ready");
            Click(root.Q(className: "map-buy")); yield return 10;
            Check(G.Phase == Phase.Day && G.Venue.tier == 2 && G.Cash == 0, "2. mekân alınamadı");

            // menüye dönüp kayıttan devam
            GameRunner.I.ToMenu(); yield return 4;
            GameRunner.I.Continue(); yield return 10;
            Check(G.Phase == Phase.Day && G.Venue.tier == 2, "kayıttan devam edilemedi");
            Click(MenuButton("City map")); yield return 6; Shot("second");
            GameRunner.I.ToMenu(); yield return 4;

            // eski modlar açılıyor mu?
            GameRunner.I.OpenFree(); yield return 10;
            Check(G == null && root.Q(className: "map") == null, "Serbest Mod'da harita kaldı");
            GameRunner.I.BackToHouseEdge(); yield return 4;
        }

        static VisualElement Pin(string name) => root.Query(className: "map-pin").ToList().Find(p => p.Q<Label>(className: "map-name").text == name);
        static VisualElement MenuButton(string text) => root.Query(className: "he-menu").ToList().Find(b => b.Q<Label>().text == text);

        static void Click(VisualElement e)
        {
            if (e == null) { problems.Add("tıklanacak öğe yok"); return; }
            using var click = ClickEvent.GetPooled();
            click.target = e;
            e.SendEvent(click);
        }

        // ---------- resim ----------
        static RenderTexture ui, hall;

        static void Size(int w, int h)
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

        static void Shot(string name)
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
            File.WriteAllBytes(Path.Combine(dir, $"map_{name}.png"), t.EncodeToPNG());
            Object.DestroyImmediate(t);
            Overflow(name);
        }
        static byte Over(byte top, byte back, float a) => (byte)Mathf.Clamp(top + back * (1 - a), 0, 255);

        // ---------- taşma ----------
        /// Haritadaki her yazı ekranın içinde mi, kesiliyor mu, tabelalar birbirine ya da karta biniyor mu?
        static void Overflow(string name)
        {
            var map = root.Q(className: "map");
            if (map == null) return;
            var screen = map.worldBound;
            var solid = new List<(string what, Rect at)>();
            foreach (var e in map.Query().Where(e => e.ClassListContains("map-card") || e.ClassListContains("map-head") || e.ClassListContains("map-stats") || e.ClassListContains("map-back") || e.ClassListContains("map-sign")).ToList())
                solid.Add((e.Q<Label>()?.text ?? "kart", e.worldBound));
            foreach (var (what, at) in solid)
                if (at.xMin < screen.xMin || at.yMin < screen.yMin || at.xMax > screen.xMax || at.yMax > screen.yMax) problems.Add($"{name}: '{what}' ekrandan taşıyor {at}");
            for (int i = 0; i < solid.Count; i++)
                for (int j = i + 1; j < solid.Count; j++)
                    if (solid[i].at.Overlaps(solid[j].at)) problems.Add($"{name}: '{solid[i].what}' ile '{solid[j].what}' üst üste");
            foreach (var l in map.Query<Label>().ToList())
            {
                var box = l.contentRect;
                var need = l.MeasureTextSize(l.text, box.width, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                var one = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                if ((wraps ? need.y > box.height + 1 : one.x > box.width + 1) && !l.ClassListContains("map-district")) problems.Add($"{name}: '{l.text}' kesiliyor");
                VisualElement card = l;
                while (card != null && !card.ClassListContains("map-card")) card = card.parent;
                if (card != null && (l.worldBound.xMax > card.worldBound.xMax || l.worldBound.yMax > card.worldBound.yMax)) problems.Add($"{name}: '{l.text}' karttan taşıyor");
            }
            var c = map.Q(className: "map-card").worldBound;
            Debug.Log($"HARITA {name}: ekran {screen.width:0}x{screen.height:0}, kart {c.width:0}x{c.height:0}");
        }
    }
}
