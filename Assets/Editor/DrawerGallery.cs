using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Her sekmeyi dört ekranda iki yazı boyuyla çeker (#829).
    public static class DrawerGallery
    {
        [MenuItem("Casino/Çekmece Galerisi")]
        public static void Run() => PlayGallery.Run("CEKMECE", Walk);

        static IEnumerator Walk()
        {
            var was = Settings.Text;
            GameRunner.I.StartNew(); yield return 5;
            var g = Game.I;
            KeepCard = true;
            Check(g.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            g.Find<FirstNight>().Again(false); g.Find<FirstNight>().EndTour();
            g.Find<Renovation>().DoAll(); g.Find<Events>().Data.waiting.Clear();
            g.Set(Stat.Cash, 90000, "Test");
            BuildController.I.Select(null);
            if (!Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn"));
            foreach (var (w, h) in new[] { (1280, 720), (1600, 900), (1920, 1080), (1440, 1080) })
                foreach (var text in new[] { TextSize.Normal, TextSize.Large })
                {
                    Settings.Text = text; Size(w, h); yield return 100;
                    foreach (var (name, _, sections) in Hud.DrawerGroups)
                    {
                        var chip = Hud.I.TabOf(sections[0]);
                        Check(chip != null && chip.worldBound.width > 0, name + " sekmesi yok");
                        if (chip == null) continue;
                        Click(chip); yield return 20;
                        string file = $"cekmece_{w}x{h}_{text}_{name.Replace(' ', '_')}";
                        Check(Root.Q<Label>(className: "tray-title").text == name && chip.ClassListContains("on"), file + " yanlış sekme");
                        Check(Root.Q(className: "cards").childCount > 0, file + " boş grup");
                        Fits(file); Shot(file); yield return 2;
                    }
                    for (var e = Search($"cekmece_{w}x{h}_{text}"); e.MoveNext();) yield return e.Current;
                }
            Settings.Text = was; Size(1920, 1080);
        }

        static System.Collections.Generic.List<string> Cards => Root.Q(className: "cards").Query(className: "card").ToList().Select(c => (string)c.userData).ToList();
        static IEnumerator Key(Key key)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key)); yield return 4;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return 4;
        }
        /// "/" açar, yazı süzer, Esc temizler ve duraklat menüsünü açmaz; "Available now" kilitliyi gizler (#1238).
        static IEnumerator Search(string file)
        {
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>();
            yield return 2;
            InputSystem.QueueTextEvent(Keyboard.current, '/'); yield return 8;
            Check(Hud.Searching, file + ": / aramayı açmadı");
            var field = Root.Q<TextField>(className: "tray-search");
            field.value = "/roul"; yield return 10;
            Check(field.value == "roul" && Cards.Contains("roulette") && Cards.All(c => c != "plant"), $"{file}: arama süzmedi: {field.value}, {string.Join(" ", Cards)}");
            Fits(file + "_ara"); Shot(file + "_ara"); yield return 2;
            field.value = "zzz"; yield return 8;
            Check(Cards.Count == 0 && Root.Q<Label>(className: "tray-none")?.text == "No items match \"zzz\"", file + ": sonuç yok yazısı çıkmadı");
            Shot(file + "_yok"); yield return 2;
            for (var e = Key(UnityEngine.InputSystem.Key.Escape); e.MoveNext();) yield return e.Current;
            Check(!Hud.Searching && field.value == "" && !PauseMenu.On && Cards.Count > 0, $"{file}: Esc aramayı bitirmedi ya da duraklat menüsünü açtı ({Hud.Searching}, '{field.value}', {PauseMenu.On})");
            if (PauseMenu.On) PauseMenu.I.Close();
            Click(Hud.I.TabOf("Masalar")); yield return 4;
            int all = Cards.Count; float cash = Game.I.Cash;
            Game.I.Set(Stat.Cash, 1000, "Test"); var now = Root.Q(className: "tray-now");
            Click(now); yield return 8;
            Check(Cards.Count > 0 && Cards.Count < all && Root.Query(className: "shut").ToList().Count == 0, $"{file}: Available now süzmedi {Cards.Count}/{all}");
            Fits(file + "_simdi"); Shot(file + "_simdi"); yield return 2;
            Click(now); Game.I.Set(Stat.Cash, cash, "Test"); yield return 4;
        }

        // TextFit ayrı katmanlardaki düğmeleri karşılaştırmaz.
        static void Fits(string file)
        {
            TextFit.Look(Root, file);
            var buttons = new[] { "bl", "br", "drawer" }.SelectMany(c => Root.Q(className: c).Query(className: "btn").ToList())
                .Concat(Root.Query(className: "he-dock-btn").ToList()).Concat(Hud.DrawerGroups.Select(g => Hud.I.TabOf(g.sections[0])))
                .Where(b => b != null && b.worldBound.width > 1 && b.resolvedStyle.display != DisplayStyle.None).ToList();
            for (int i = 0; i < buttons.Count; i++)
                for (int j = 0; j < i; j++)
                    if (buttons[i].worldBound.Overlaps(buttons[j].worldBound))
                        Problems.Add($"{file} düğmeler üst üste {buttons[i].worldBound} {buttons[j].worldBound}");
        }
    }
}
