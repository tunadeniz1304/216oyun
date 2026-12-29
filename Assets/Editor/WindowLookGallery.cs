using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Bütün pencereler üç mekânda, normal ve büyük yazıyla (#847): zemin aynı, ince kenar mekâna göre. Resimler Builds/window_*.png.
    public static class WindowLookGallery
    {
        [MenuItem("Casino/Pencere Galerisi")]
        public static void Run() => PlayGallery.Run("PENCERELER", Walk);

        static readonly string[] Names = { "Staff", "Rooms", "Venue", "Loans", "Ranking", "Stats" };

        static IEnumerator Walk()
        {
            var size = Settings.Text;
            GameRunner.I.StartNew(); yield return 5;
            for (int tier = 1; tier <= 3; tier++)
            {
                if (tier == 1) Game.I.MoveIn(VenueDefs.Of(1).Make(), 1500); else Game.I.Find<Moving>().Jump(tier);
                yield return 5;
                while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                Game.I.Find<FirstNight>().Again(false);
                yield return 30;
                foreach (var text in new[] { TextSize.Normal, TextSize.Large })
                {
                    Settings.Text = text; yield return 10;
                    foreach (var name in Names)
                    {
                        TycoonHud.I.CloseWindow(); yield return 2;
                        TycoonHud.I.Press(name); yield return 8;
                        Check(TycoonHud.I.WindowOpen, $"{tier}: {name} açılmadı");
                        var window = Root.Q("window")?.Q(className: "he-window");
                        if (window != null) Check(Root.worldBound.Contains(window.worldBound.min) && Root.worldBound.Contains(window.worldBound.max), $"{tier} {text}: {name} ekrandan taşıyor");
                        Shot($"window_{name}_{tier}_{text}"); yield return 3;
                    }
                    TycoonHud.I.CloseWindow();
                }
            }
            Settings.Text = size;
        }

        /// Başlık, duraklat, ayarlar, kayıt ve onay pencereleri, yardım ve eşya kartı (#907). İki yazı boyu, iki ekran oranı. Resimler Builds/look_*.png.
        [MenuItem("Casino/Kalan Ekranlar Galerisi")]
        public static void RunRest() => PlayGallery.Run("EKRANLAR", Rest);

        static VisualElement With(string cls, string text) => Root.Query(className: cls).ToList().Find(e => e.Query<Label>().ToList().Any(l => l.text.StartsWith(text)));
        static VisualElement Tip(string text) => Root.Query<VisualElement>().ToList().FirstOrDefault(v => v.tooltip == text);
        static VisualElement Pause => PauseMenu.I.GetComponent<UIDocument>().rootVisualElement;

        static void Slot(string text) => Click(Pause.Query(className: "sv-pick-btn").ToList().Find(b => b.Q<Label>().text == text));

        /// Resmini çeker; kutu ekrana sığar, başlığı kutunun iki kenarına ve tepesine kadar gider.
        static void Look(string name, string box)
        {
            var at = Root.Q(className: box) ?? Pause.Q(className: box);
            Check(at != null, $"{name}: {box} yok");
            if (at != null)
            {
                var b = at.worldBound; var all = Root.worldBound;
                Check(b.xMin >= all.xMin && b.yMin >= all.yMin && b.xMax <= all.xMax + .5f && b.yMax <= all.yMax + .5f, $"{name}: ekrandan taşıyor {b}");
                if (at.Q(className: "side-head") is { } head && at.ClassListContains("panel") && box != "he-item") // eşya kartının başlığı içeride
                    Check(head.worldBound.xMin - b.xMin < 4 && b.xMax - head.worldBound.xMax < 4 && head.worldBound.yMin - b.yMin < 4, $"{name}: başlık kutuyu kaplamıyor {head.worldBound} / {b}");
            }
            Shot("look_" + name);
        }

        /// Ana menüde salonun dört köşesi de kartın sağında ve ekranın içinde (#1155).
        static void HallIsClear(string name)
        {
            var room = World.I.data.room; var cam = IsoCamera.I.cam; float edge = Root.Q(className: "sv-card").worldBound.xMax / Root.worldBound.width;
            foreach (var (x, z) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })
            {
                var p = cam.WorldToViewportPoint(new UnityEngine.Vector3(x * room.w / 2, 0, z * room.d / 2));
                Check(p.x > edge && p.x < 1 && p.y is > 0 and < 1, $"{name}: salonun köşesi kartın altında ya da dışarıda {p}, kart {edge:0.00}");
            }
        }

        static IEnumerator Rest()
        {
            CheckText = true;
            var size = Settings.Text;
            foreach (var (w, h, text) in new[] { (1280, 720, TextSize.Normal), (1280, 720, TextSize.Large), (1024, 768, TextSize.Normal) })
            {
                string end = $"_{w}_{text}";
                Size(w, h); Settings.Text = text;
                if (Game.I != null) GameRunner.I.ToMenu();
                yield return 20;
                yield return 60; // kamera kartın yanına kayar
                Look("title" + end, "sv-card"); yield return 3;
                HallIsClear("title" + end);
                Click(With("menu", "Saves")); yield return 30;
                Look("saves" + end, "sv-card"); yield return 3;
                if (Saves.ReadSlot(1, out _, out _) is { } first) // üç yuva da doluysa "New game" hangisinin üstüne başlanacağını sorar
                {
                    Saves.TryWrite(2, first, out _); Saves.TryWrite(3, first, out _);
                    Click(With("menu", "Back")); yield return 30;
                    Click(With("menu", "New game")); yield return 30;
                    Look("full" + end, "sv-card"); yield return 3;
                }
                Click(With("sv-act", "New")); yield return 10;
                if (With("btn", "Erase and start new") is { } erase) { Look("erase" + end, "sv-modal"); yield return 3; Click(erase); yield return 10; }
                Look("level" + end, "sv-levels"); yield return 3;
                Click(With("sv-level", "Harbor")); yield return 20;
                Game.I.MoveIn(VenueDefs.Of(1).Make(), 1500); Game.I.Find<Moving>().Jump(2); yield return 10;
                ClubVenue.Furnish(Game.I);
                while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                Game.I.Find<FirstNight>().Again(false); yield return 60;

                Click(Tip("Help")); yield return 10;
                Look("help" + end, "help"); yield return 3;
                Click(Tip("Help")); yield return 3;
                foreach (var type in new[] { "roulette", "slot" })
                {
                    BuildController.I.Select(World.I.items.Values.FirstOrDefault(i => i.data.type == type)); yield return 20;
                    foreach (var head in Root.Query(className: "look-head").ToList()) Click(head);
                    yield return 10;
                    if (BuildController.I.selected) Look($"item_{type}" + end, "he-item"); else Check(false, type + " yok");
                    yield return 3;
                }
                BuildController.I.Select(null); yield return 5;
                TycoonHud.I.Press("Stats"); yield return 10;
                Look("stats" + end, "career-window"); yield return 3;
                TycoonHud.I.CloseWindow(); yield return 3;

                PauseMenu.I.Open(); yield return 10;
                Look("pause" + end, "ps-box"); yield return 3;
                foreach (var page in new[] { "Save", "Load" })
                {
                    Click(Pause.Query(className: "menu").ToList().Find(m => m.Q<Label>().text == page)); yield return 10;
                    Look(page.ToLowerInvariant() + end, "sv-picker"); yield return 3;
                    // dolu yuva önce sorar, vazgeçen listeye döner (#1232)
                    if (page == "Save" && !Saves.SlotExists(2))
                    {
                        Slot("Save slot 2"); yield return 10;
                        Check(Saves.ActiveSlot == 2 && Saves.SlotExists(2), $"save{end}: boş yuvaya sormadan yazmadı");
                        Check(System.IO.File.Exists(Saves.MorningPathOf(2)), $"save{end}: sabah dosyası gelmedi");
                    }
                    string before = System.IO.File.ReadAllText(Saves.SlotPath(2));
                    Slot(page + " slot 2"); yield return 10;
                    Look(page.ToLowerInvariant() + "_ask" + end, "sv-modal"); yield return 3;
                    Click(Pause.Q(className: "sv-cancel")); yield return 10;
                    Check(Pause.Q(className: "sv-picker") != null && before == System.IO.File.ReadAllText(Saves.SlotPath(2)), $"{page}{end}: vazgeçince listeye dönmedi ya da kayıt değişti");
                    PauseMenu.I.Back(); yield return 5;
                }
                PauseMenu.I.Close(); PauseMenu.I.OpenSettings(); yield return 10;
                foreach (var tab in new[] { "Sound", "Screen", "Play", "Controls" })
                {
                    Click(Pause.Q(className: "ps-tabs").Query<Label>(className: "tab").ToList().Find(t => t.text == tab)); yield return 10;
                    Look("settings_" + tab.ToLowerInvariant() + end, "ps-settings"); yield return 3;
                }
                PauseMenu.I.Close(); yield return 3;
                SaveUI.ShowSaveError("The disk is full.", () => { }, () => { }); yield return 10;
                Look("error" + end, "sv-error"); yield return 3;
                SaveUI.ShowReturnSummary(ReturnSummary.Build(Game.I)); yield return 10;
                Look("summary" + end, "sv-summary"); yield return 3;
                SaveUI.CloseOverlay();
                Check(Game.I.OpenNight(), "gece açılmadı: " + Game.I.WhyClosed()); yield return 20;
                PauseMenu.I.Open(); yield return 10;
                Look("pause_night" + end, "ps-box"); yield return 3;
                Click(Pause.Query(className: "menu").ToList().Find(m => m.Q<Label>().text == "Load")); yield return 10;
                Slot("Load slot 2"); yield return 10;
                Look("load_ask_night" + end, "sv-modal"); yield return 3;
                PauseMenu.I.Back(); yield return 5;
                Click(Pause.Query(className: "menu").ToList().Find(m => m.Q<Label>().text.StartsWith("Leave"))); yield return 10;
                Look("leave" + end, "sv-modal"); yield return 3;
                // bırakılan gece ana menüye değil, aynı akşama döner (#1155)
                int night = Game.I.Night, items = World.I.data.items.Count; float cash = Game.I.Cash; Game.I.Add(Stat.Cash, 777, "Test");
                Click(Pause.Q(className: "sv-confirm")); yield return 20;
                Check(Game.I != null && Game.I.Phase == Phase.Day && Game.I.Night == night, $"leave{end}: aynı akşama dönmedi, {Game.I?.Phase} {Game.I?.Night}");
                Check(Game.I != null && Game.I.Cash == cash && World.I.data.items.Count == items && !PauseMenu.On, $"leave{end}: akşamki gibi değil, {Game.I?.Cash} / {cash}");
                Shot("look_restarted" + end); yield return 3;
            }
            Settings.Text = size;
        }
    }
}
