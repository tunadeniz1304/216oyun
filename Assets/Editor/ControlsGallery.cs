using System;
using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Tuş ayarı (#1243): Controls sekmesi, tuş bekleme, Esc, yer değiştirme, varsayılana dönüş; değişen tuş oyunda, ipuçlarında ve yardımda denenir. Resimler Builds/controls_*.png.
    public static class ControlsGallery
    {
        static IsoCamera Cam => IsoCamera.I;
        static VisualElement Page => PauseMenu.I.GetComponent<UIDocument>().rootVisualElement;
        static void Shot(string name) => PlayGallery.Shot("controls_" + name);
        static void Tab(string name) => Click(Page.Q(className: "ps-tabs").Query<Label>(className: "tab").ToList().Find(t => t.text == name));
        static VisualElement Row(string name) => Page.Query(className: "ps-row").ToList().Find(r => r.Q<Label>(className: "he-name").text == name);
        static VisualElement KeyOf(string name, int slot) => Row(name).Query(className: "ps-key").ToList()[slot];
        static string Says(string name, int slot) => KeyOf(name, slot).Q<Label>().text;
        static string Note => Page.Q<Label>(className: "ps-keynote").text;

        /// Oyuncunun kendi tuşları deneme bitince aynen geri gelir.
        public static Action KeepKeys()
        {
            var old = Keymap.All.SelectMany(a => new[] { 0, 1 }.Select(slot => (a, slot, key: PlayerPrefs.GetInt(Keymap.Pref(a, slot), -1)))).ToArray();
            return () =>
            {
                Keymap.Reset();
                foreach (var (a, slot, key) in old) if (key >= 0) PlayerPrefs.SetInt(Keymap.Pref(a, slot), key);
                PlayerPrefs.Save(); Keymap.Load();
            };
        }

        [MenuItem("Casino/Tuş Ayarı Galerisi")]
        public static void Run() => PlayGallery.Run("TUS", Walk);

        static IEnumerator Walk()
        {
            var back = KeepKeys(); var text = Settings.Text;
            try
            {
                HelpGallery.Devices(); Keymap.Reset(); Settings.Text = TextSize.Normal;
                GameRunner.I.StartNew(); yield return 5; Game.I.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
                if (IntroStage.I) IntroStage.I.End(); Game.I.Find<FirstNight>().Again(false); Game.I.Find<FirstNight>().EndTour(); Game.I.Find<Events>().Data.waiting.Clear(); yield return 20;

                PauseMenu.I.OpenSettings(); yield return 5; Tab("Controls"); yield return 10;
                Check(Page.Query(className: "ps-key").ToList().Count == Keymap.All.Length * Keymap.Slots, "her işin iki tuşu yok");
                Check(Keymap.All.All(a => Says(Keymap.Title(a), 0) == Keymap.Name(Keymap.Get(a, 0))), "tuşun adı yazmıyor"); Shot("1_list"); yield return 2;

                // Esc yalnız beklemeyi bırakır
                Click(KeyOf("Turn left", 0)); yield return 5; Check(Says("Turn left", 0) == "Press a key", "tuş beklemiyor"); Shot("2_wait"); yield return 2;
                for (var e = HelpGallery.Tap(Key.Escape); e.MoveNext();) yield return e.Current;
                Check(PauseMenu.On && Says("Turn left", 0) == "Z", "Esc vazgeçirmedi ya da pencereyi kapattı");

                // oyunun kullandığı tuş atanmaz, boş tuş atanır
                Click(KeyOf("Turn left", 0)); yield return 3;
                for (var e = HelpGallery.Tap(Key.Enter); e.MoveNext();) yield return e.Current;
                Check(Says("Turn left", 0) == "Press a key" && Note.Contains("used by the game"), "Enter için uyarmadı: " + Note); Shot("3_taken"); yield return 2;
                for (var e = HelpGallery.Tap(Key.T); e.MoveNext();) yield return e.Current;
                Check(Says("Turn left", 0) == "T" && Note == "Turn left is now T", "T atanmadı: " + Note);

                // başka işin tuşu: ikisi yer değiştirir
                Click(KeyOf("Rotate left", 0)); yield return 3;
                for (var e = HelpGallery.Tap(Key.G); e.MoveNext();) yield return e.Current;
                Check(Says("Rotate left", 0) == "G" && Says("Snap to grid", 0) == "Q", "yer değiştirmedi: " + Note); Shot("4_swap"); yield return 2;
                Click(KeyOf("Move up", 0)); yield return 3;
                for (var e = HelpGallery.Tap(Key.I); e.MoveNext();) yield return e.Current;
                Keymap.Load(); Check(Keymap.Get(KeyAct.TurnLeft, 0) == Key.T && Keymap.Get(KeyAct.CameraUp, 0) == Key.I, "tuşlar kayıttan dönmedi");

                // oyunda
                PauseMenu.I.Close(); yield return 5; int turn = Cam.quarter;
                for (var e = HelpGallery.Tap(Key.Z); e.MoveNext();) yield return e.Current; Check(Cam.quarter == turn, "eski tuş hâlâ çeviriyor");
                for (var e = HelpGallery.Tap(Key.T); e.MoveNext();) yield return e.Current; Check(Cam.quarter == turn - 1, "yeni tuş çevirmedi");
                float north = Cam.target.magnitude; var was = Cam.target; UnityEngine.InputSystem.InputSystem.QueueStateEvent(Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState(Key.I)); yield return 15;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(Keyboard.current, new UnityEngine.InputSystem.LowLevel.KeyboardState()); yield return 3; Check((Cam.target - was).magnitude > .1f, "yeni tuş kamerayı kaydırmadı"); Cam.Frame();
                var table = Catalog.Get("hilo").NewData(); var item = World.I.Add(table); yield return 5; BuildController.I.Select(item); yield return 3; float rot = item.data.rot;
                for (var e = HelpGallery.Tap(Key.Q); e.MoveNext();) yield return e.Current; Check(item.data.rot == rot, "eski tuş eşyayı çeviriyor");
                BuildController.I.Select(item); for (var e = HelpGallery.Tap(Key.G); e.MoveNext();) yield return e.Current; Check(item.data.rot != rot, "yeni tuş eşyayı çevirmedi"); BuildController.I.Select(null);
                Check(Root.Query<VisualElement>().ToList().Exists(b => b.tooltip == "Turn camera left (T)"), "düğmenin ipucu eski tuşu yazıyor");
                Click(Root.Query(className: "square").ToList().Find(b => b.tooltip == "Help")); yield return 10; Check(Root.Query<Label>(className: "help-key").ToList().Exists(l => l.text == "T / X"), "yardım eski tuşu yazıyor"); Shot("5_help"); yield return 2; Hud.I.ClosePanels();

                // varsayılana dönüş ve büyük yazı
                PauseMenu.I.OpenSettings(); yield return 5; Tab("Controls"); yield return 5;
                Click(Page.Q(className: "ps-reset")); yield return 5; Check(!Keymap.Changed && Says("Turn left", 0) == "Z" && Says("Move up", 0) == "W", "varsayılana dönmedi"); Shot("6_reset"); yield return 2;
                foreach (var size in new[] { TextSize.Normal, TextSize.Large })
                {
                    Settings.Text = size; PauseMenu.I.Close(); PauseMenu.I.OpenSettings(); yield return 5; Tab("Controls"); yield return 10;
                    var list = Page.Q<ScrollView>(className: "ps-list"); list.ScrollTo(KeyOf("Photo mode", 1)); yield return 10; float down = list.scrollOffset.y; Check(down > 50, "liste kaymıyor");
                    Click(KeyOf("Photo mode", 1)); yield return 40; /* renk geçişi bitsin */ Check(Mathf.Abs(Page.Q<ScrollView>(className: "ps-list").scrollOffset.y - down) < 1, "tuşa basınca liste başa döndü"); Shot("7_end_" + size); yield return 2;
                    for (var e = HelpGallery.Tap(Key.Escape); e.MoveNext();) yield return e.Current;
                }
                for (var e = HelpGallery.Tap(Key.Escape); e.MoveNext();) yield return e.Current; Check(!PauseMenu.On, "ikinci Esc pencereyi kapatmadı");
            }
            finally { back(); Settings.Text = text; }
        }
    }
}
