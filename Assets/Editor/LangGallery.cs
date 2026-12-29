using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Oyunu gerçekten açar; ana menüyü, ayarları, duraklat menüsünü, bütün pencereleri ve bir geceyi 1280×720 ve 1920×1080'de gezer.
    /// Ekranda Türkçe yazı, taşan ya da kesilen yazı arar. Resimleri Builds/lang_*.png olarak çeker.
    public static class LangGallery
    {
        [MenuItem("Casino/Dil Galerisi")]
        public static void Run() => PlayGallery.Run("DIL", Walk);

        static Game G => Game.I;
        static BuildController B => BuildController.I;
        static Keyboard keys;
        static readonly HashSet<string> told = new();

        static IEnumerator Walk()
        {
            told.Clear(); TextFit.Forget();
            var (volume, muted, text) = (Settings.Volume, Settings.Muted, Settings.Text);
            Settings.Text = TextSize.Normal; // oyuncunun ayarı
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keys = InputSystem.AddDevice<Keyboard>();
            keys.MakeCurrent();
            if (Mouse.current == null) InputSystem.AddDevice<Mouse>();

            // ---------- ana menü ve ayarlar ----------
            for (var e = See("menu"); e.MoveNext();) yield return e.Current;
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(!PauseMenu.On, "ana menüde Esc duraklat menüsü açtı");
            Click(Item("Settings")); yield return 5;
            Check(PauseMenu.On, "ana menüden ayarlar açılmadı");
            foreach (var name in new[] { "Controls", "Play", "Screen", "Sound" })
            {
                Click(SettingsTab(name)); yield return 3;
                for (var e = See("settings_" + name.ToLowerInvariant()); e.MoveNext();) yield return e.Current;
            }
            Settings.Sound = 10; yield return 2;
            for (int i = 0; i < 10; i++) { Click(Step("Everything", 0)); yield return 2; }
            Check(Settings.Sound == 0 && Sfx.Muted && Value("Everything") == "Off", $"ses kapanmadı: {Settings.Sound} {Value("Everything")}");
            Check(Step("Everything", 0).ClassListContains("off"), "ses kapalıyken eksi düğmesi açık");
            Click(Step("Everything", 1)); yield return 2;
            Check(Settings.Sound == 1 && !Sfx.Muted && Value("Everything") == "10%", $"ses açılmadı: {Settings.Sound} {Value("Everything")}");
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(!PauseMenu.On && Item("New game") != null, "Esc ayarları kapatmadı");

            // ---------- harita, sahne, ilk gündüz ----------
            GameRunner.I.StartNew(); yield return 10;
            for (var e = See("map"); e.MoveNext();) yield return e.Current;
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(PauseMenu.On, "haritada Esc menüyü açmadı");
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Click(Root.Q(className: "map-buy")); yield return 2;
            Check(VenueIntro.Playing, "ara sahne başlamadı");
            while (VenueIntro.Playing && IntroStage.I.Clock < 7) yield return 1;
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(!PauseMenu.On && VenueIntro.Playing, "ara sahnede Esc menü açtı ya da sahneyi geçti");
            float stopped = IntroStage.I.Clock;
            for (var e = See("intro"); e.MoveNext();) yield return e.Current;
            Check(Mathf.Approximately(IntroStage.I.Clock, stopped), "Esc giriş sahnesini durdurmadı");
            for (var e = Tap(Key.Enter); e.MoveNext();) yield return e.Current;
            while (VenueIntro.Playing) yield return 1;
            yield return 30;
            for (var e = See("first_day"); e.MoveNext();) yield return e.Current;

            // ---------- Esc önce açık olanı kapatır ----------
            Click(Hud.I.TabOf("Floors")); yield return 4;
            Click(Root.Query(className: "card").ToList().Find(c => (string)c.userData == "floor:1")); yield return 5;
            Check(Hud.I.SideOpen, "zemin paneli açılmadı");
            for (var e = See("floor_panel"); e.MoveNext();) yield return e.Current;
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(!Hud.I.SideOpen && !PauseMenu.On, "Esc paneli kapatacaktı");
            B.BeginPlace(Catalog.Get("hilo")); yield return 5;
            Scan("placing");
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(B.mode == BuildController.Mode.Idle && !PauseMenu.On, "Esc yerleştirmeyi bırakacaktı");
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(PauseMenu.On, "gündüz Esc menüyü açmadı");
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(!PauseMenu.On, "Esc menüyü kapatmadı");
            Click(Root.Q(className: "tr").Query(className: "btn").ToList()[^1]); yield return 5;
            Check(PauseMenu.On, "köşedeki kapı menüyü açmadı");
            PauseMenu.I.Close();

            // ---------- dükkân, pencereler, eşya panelleri ----------
            G.SkipNight(); yield return 5;
            for (var e = See("report"); e.MoveNext();) yield return e.Current;
            G.NextDay(); yield return 10;
            for (int tier = 1; tier <= 2; tier++)
            {
                if (tier == 2) { var why = G.Find<Moving>().Jump(2); Check(why == null, "kulübe geçilemedi: " + why); yield return 5; while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; } yield return 60; }
                G.Set(Stat.Cash, 20000, "Test");
                foreach (var (_, _, sections) in Hud.DrawerGroups)
                {
                    var tab = Hud.I.TabOf(sections[0]);
                    if (tab.resolvedStyle.display == DisplayStyle.None) continue;
                    Click(tab); yield return 4;
                    Scan($"shop{tier}_{tab.tooltip}");
                }
                Shot($"lang_shop{tier}");
                foreach (var name in new[] { "Staff", "Loans", "Ranking", "Venue", "Rooms" })
                {
                    Click(MenuButton(name)); yield return 5;
                    if (Root.Q("window") == null) { Problems.Add($"{name} penceresi açılmadı"); continue; }
                    for (var e = See($"{name.ToLowerInvariant()}{tier}"); e.MoveNext();) yield return e.Current;
                    if (name == "Staff") for (var e = Hiring(tier); e.MoveNext();) yield return e.Current;
                    for (var e = Esc(); e.MoveNext();) yield return e.Current;
                    Check(Root.Q("window") == null && !PauseMenu.On, $"Esc {name} penceresini kapatacaktı");
                }
                foreach (var def in Catalog.All)
                {
                    if (!GameMode.InShop(def) || GameMode.Locked(def) || !G.Find<ItemShop>().Gift(def)) continue;
                    var item = World.I.items.Values.Last(p => p.data.type == def.key);
                    B.Select(item); yield return 2;
                    Scan("item_" + def.key);
                    if (def.key is "hilo" or "roulette") for (var e = See("item_" + def.key); e.MoveNext();) yield return e.Current;
                    B.Select(null);
                    World.I.Remove(item.data.id); yield return 1;
                }
            }

            // ---------- yardım ve F1 ----------
            Click(Root.Q(className: "tr").Query(className: "btn").ToList()[^2]); yield return 5;
            Check(Hud.I.HelpOpen, "yardım açılmadı");
            for (var e = See("help"); e.MoveNext();) yield return e.Current;
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(!Hud.I.HelpOpen && !PauseMenu.On, "Esc yardımı kapatacaktı");
            var dev = Object.FindFirstObjectByType<DevMenu>();
            dev.Toggle(); yield return 5;
            Scan("dev");
            dev.Toggle();

            // ---------- kart açıkken menü ----------
            KeepCard = true;
            G.Find<Events>().Open("2.6"); yield return 10;
            if (G.Find<Events>().Card != null)
            {
                for (var e = See("card"); e.MoveNext();) yield return e.Current;
                for (var e = Esc(); e.MoveNext();) yield return e.Current;
                Check(PauseMenu.On, "kart açıkken Esc menüyü açmadı");
                var card = G.Find<Events>().Card;
                for (var e = Tap(Key.Digit1); e.MoveNext();) yield return e.Current;
                Check(G.Find<Events>().Card == card && card.result == null, "menü açıkken karttan seçim yapıldı");
                for (var e = Esc(); e.MoveNext();) yield return e.Current;
                Check(Sim.Hold && !Sim.Paused, "menü kapanınca kart beklemiyor");
            }
            else Problems.Add("2.6 kartı açılmadı");
            KeepCard = false;
            yield return 20;

            // ---------- bütün gece ----------
            for (int i = 0; i < 2; i++) G.Find<ItemShop>().Gift(Catalog.Get("roulette"));
            foreach (var d in World.I.data.items) if (Staff.NeedsDealer(d)) G.Find<Staff>().Assign(G.Find<Staff>().ForceHire(Role.Dealer), d.id);
            G.Find<ItemShop>().Gift(Catalog.Get("bar"));
            yield return 5;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Phase == Phase.Night && G.Clock < 20) yield return 1;
            for (var e = See("night"); e.MoveNext();) yield return e.Current;
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(PauseMenu.On, "gece Esc menüyü açmadı");
            float at = G.Clock;
            for (var e = See("pause"); e.MoveNext();) yield return e.Current;
            Check(Mathf.Approximately(at, G.Clock), $"menü açıkken gece sürüyor: {at} {G.Clock}");
            Click(Item("Settings")); yield return 5;
            Check(Root.Q(className: "ps-settings") != null, "duraklat menüsünden ayarlar açılmadı");
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(PauseMenu.On && Item("Continue") != null, "ayarlardan duraklat menüsüne dönülmedi");
            Click(Item("Continue")); yield return 20;
            Check(!PauseMenu.On && G.Clock > at, "Continue geceyi sürdürmedi");
            Hud.I.SetSpeed(3);
            for (int i = 0; G.Phase is Phase.Night or Phase.Closing; i++) { if (i % 20 == 0) Scan("night_live"); yield return 1; }
            yield return 10;
            for (var e = See("report_club"); e.MoveNext();) yield return e.Current;

            // ---------- çıkış, eski modlar, son ----------
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Click(Item("Main menu")); yield return 10;
            Check(G == null && !PauseMenu.On && !Sim.Paused && Item("Continue, night 2") != null, "ana menüye dönülmedi");
            GameRunner.I.Continue(); yield return 20;
            Check(G != null, "kayıttan devam edilmedi");
            Check(Print == "PrintsEN", "salondaki yazılar İngilizce değil: " + Print);
            G.GameOver(Game.NightsDone); yield return 10;
            for (var e = See("over"); e.MoveNext();) yield return e.Current;

            GameRunner.I.OpenBackRoom(); yield return 10;
            Check(!Lang.English && Print == "Prints", "eski modda salondaki yazılar Türkçe değil: " + Print);
            for (var e = Esc(); e.MoveNext();) yield return e.Current;
            Check(!PauseMenu.On, "eski modda duraklat menüsü açıldı");
            GameRunner.I.BackToHouseEdge(); yield return 10;
            Check(Print == "PrintsEN", "House Edge'e dönünce yazılar İngilizce olmadı");
            Scan("menu_again");

            Settings.Sound = volume;
            Settings.Muted = muted;
            Settings.Text = text;
        }

        /// İşe alma sekmesi: açık her rolün açıklaması ve yetenek karşılığı yazıyor mu? Sonunda bir krupiye alıp masaya oturtur.
        static IEnumerator Hiring(int tier)
        {
            VisualElement Tab(string text) => Root.Q(className: "staff-tabs").Query(className: "staff-btn").ToList().Find(b => b.Q<Label>().text == text);
            Click(Tab("Hire")); yield return 5;
            int n = Root.Query(className: "staff-role-btn").ToList().Count;
            Check(n == StaffTuning.Roles.Length, $"rol düğmesi eksik: {n}");
            for (int i = 0; i < n; i++)
            {
                var b = Root.Query(className: "staff-role-btn").ToList()[i];
                if (b.ClassListContains("locked")) continue;
                Click(b); yield return 3;
                var r = StaffTuning.Roles[i];
                Check(Root.Q<Label>(className: "staff-about")?.text == StaffTuning.About(r) && Root.Q<Label>(className: "staff-gain")?.text == StaffTuning.GainShort(r) && Root.Q(className: "staff-job")?.tooltip == StaffTuning.Gain(r), $"{r} açıklaması yok");
                Check(Root.Query(className: "staff-card-note").ToList().Count == G.Find<Staff>().Pool(r).Count(w => StaffTuning.CardNote(r, w.skill) != null), $"{r} kart notu");
                if (r is Role.Dealer or Role.Guard or Role.Manager) for (var e = See($"hire{tier}_{r}"); e.MoveNext();) yield return e.Current;
                else Look($"hire{tier}_{r}");
            }

            var staff = G.Find<Staff>();
            void Table() { var d = Catalog.Get("hilo").NewData(); d.id = World.I.data.nextId++; World.I.data.items.Add(d); } // yalnız kural için: salona çizilmez
            int before = World.I.data.items.Count;
            staff.FillTables();
            Table(); Table();
            Click(Root.Query(className: "staff-role-btn").ToList()[0]); yield return 3;
            for (int i = 0; i < 4; i++) { Click(Root.Q(className: "hire")); yield return 3; } // iki krupiye, her biri iki tık (#594)
            Check(staff.EmptyTables().Count == 0, "yeni krupiyeler boş masalara oturmadı");
            foreach (var w in staff.All.Where(w => w.Role == Role.Dealer).ToList()) staff.Assign(w, 0);
            Click(Tab("Team")); yield return 5;
            for (var e = See($"team{tier}_empty"); e.MoveNext();) yield return e.Current;
            Click(Tab("Fill the tables")); yield return 40;
            Check(staff.WhyClosed() == null, "masalar dolunca gece hâlâ krupiye istiyor");
            Check(staff.EmptyTables().Count == Mathf.Max(0, staff.Tables().Count - staff.Count(Role.Dealer)), "Fill the tables masaları doldurmadı");
            Shot($"lang_team{tier}_full");
            World.I.data.items.RemoveRange(before, 2);
        }

        static string Print => Mats.Of(Sub.Print).GetTexture("_BaseMap").name;

        // ---------- bulma ve basma ----------
        static VisualElement Item(string text) => Root.Query(className: "menu").ToList().Find(m => m.Q<Label>().text == text);
        static VisualElement SettingsTab(string text) => Root.Q(className: "ps-tabs").Query(className: "tab").ToList().Find(t => ((Label)t).text == text);
        static VisualElement RowOf(string name) => Root.Q(className: "ps-settings").Query(className: "ps-row").ToList().Find(r => r.Q<Label>(className: "he-name").text == name);
        static VisualElement Step(string row, int i) => RowOf(row).Query(className: "step").ToList()[i];
        static string Value(string row) => RowOf(row).Q<Label>(className: "ps-value").text;

        static IEnumerator Esc() => Tap(Key.Escape);
        static IEnumerator Tap(Key k)
        {
            InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return 3;
            InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return 3;
        }

        // ---------- göz ----------
        static IEnumerator See(string name)
        {
            Size(1920, 1080); yield return 12;
            Scan(name + " 1080"); TextFit.Look(Root, name + " 1080"); Shot($"lang_{name}_1080");
            Size(1280, 720); yield return 12;
            Scan(name + " 720"); TextFit.Look(Root, name + " 720"); Shot($"lang_{name}_720");
            Settings.Text = TextSize.Large; yield return 12;
            TextFit.Look(Root, name + " büyük"); Shot($"lang_{name}_large");
            Size(1920, 1080); yield return 12;
            TextFit.Look(Root, name + " büyük 1080");
            Size(1280, 720);
            Settings.Text = TextSize.Normal; yield return 6;
        }

        /// Başka galeriler de kullanır: Türkçe, taşan ya da kesilen yazı.
        internal static void Look(string where) { Scan(where); TextFit.Look(Root, where); }
        static void Scan(string where) { foreach (var t in LangCheck.In(Root, true)) if (told.Add(t)) Problems.Add($"{where}: Türkçe yazı \"{t}\""); }
    }
}
