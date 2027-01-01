using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Duraklat menüsü (Esc ya da üst köşedeki kapı) ve ayarlar. Açıkken oyun durur, her şeyin üstünde görünür.
    /// Ayarlar ana menüden de açılır. Eski modlarda yoktur.
    [DefaultExecutionOrder(-50)] // Esc'e herkesten önce bakar: başkasının kapatacağı bir şey varsa karışmaz
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu I;
        /// Menü ya da ayarlar açık mı?
        public static bool On => I && I.page != null;

        VisualElement layer, page;
        UIDocument doc;
        bool settings, subpage, alone; // alone: ayarlar duraklat menüsünden değil, doğrudan açıldı
        (Vector2Int, bool) seen;

        static Game G => Game.I;

        void Awake()
        {
            I = this;
            doc = GetComponent<UIDocument>();
            doc.panelSettings = Instantiate(doc.panelSettings); // yazı boyu kopyada değişir, proje dosyası aynı kalır
        }
        void Start()
        {
            doc.rootVisualElement.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Large"));
            layer = TycoonHud.Box("root", doc.rootVisualElement);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Core"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Pause"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
        }

        void OnApplicationFocus(bool on) => Settings.Focus(on);

        // ---------- açma ve kapama ----------
        public void Open()
        {
            if (G == null || On || VenueIntro.Playing || Narrator.Busy) return;
            BuildController.I.Cancel(); // yarım kalan yerleştirme menünün arkasında sürmesin
            DrawPause();
        }
        /// Ana menüden ve F1'den.
        public void OpenSettings()
        {
            if (On) return;
            alone = true;
            DrawSettings();
        }
        public void Close()
        {
            page?.RemoveFromHierarchy();
            page = null;
            asked = null;
            settings = subpage = alone = Sim.Paused = false;
        }
        /// Ayarlardan bir önceki yere, menüden oyuna.
        public void Back() { if ((settings || subpage) && !alone) DrawPause(); else Close(); }

        VisualElement NewPage(string cls)
        {
            page?.RemoveFromHierarchy();
            asked = null;
            layer.BringToFront();
            Sim.Paused = true;
            return page = TycoonHud.Box("scrim he-dim " + cls, layer, true);
        }

        /// Esc'i bekleyen başka bir şey var mı? Varsa önce o kapanır.
        static bool EscTaken => SaveUI.EscTaken || DevMenu.On || VenueIntro.Playing || Narrator.Busy || WhaleLuckyMoment.On || BossTributeScene.On || PatrolTutorial.On || FirstTimeHints.On || TycoonHud.I.WindowOpen || Hud.I.HelpOpen || Hud.I.SideOpen || BuildController.I.mode != BuildController.Mode.Idle || BuildController.I.selected || BuildController.I.GroupActive || PhotoMode.On;
        internal static bool IsEscTaken => EscTaken;

        float lastTextScale = -1f;
        void FitText()
        {
            var now = doc.panelSettings;
            float scale = Settings.TextScale(Lang.English); // eski modlar Türkçedir
            if (Mathf.Abs(scale - lastTextScale) <= .002f) return;
            lastTextScale = scale;
            if (Mathf.Abs(now.scale - scale) > .002f) now.scale = scale;
            doc.rootVisualElement?.EnableInClassList("he-large", scale > 1); // Large.uss sığmayanı daraltır
        }

        void Update()
        {
            FitText();
            if (asked != null) { Catch(Keyboard.current); return; } // Esc de tuşu bekleyene gider, pencere kapanmaz
            if (settings && seen != (Settings.Size, Settings.FullScreen)) DrawSettings(); // ölçü bir kare sonra değişir, Alt+Enter ya da pencereyi çekmek de değiştirir
            var kb = DevMenu.Keys;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (On) { Sfx.Play("click"); Back(); }
            else if (G != null && !EscTaken) { Sfx.Play("click"); Open(); }
        }

        // ---------- duraklat ----------
        void DrawPause()
        {
            settings = subpage = false;
            var box = TycoonHud.Box("title-box ps-box he-menus", NewPage("ps-pause"));
            box.Add(Hud.Text("PAUSED", "ps-title"));
            Item(box, "Continue", Close, "main");
            Item(box, "Save", () => DrawSlotPage(true));
            Item(box, "Load", () => DrawSlotPage(false));
            Item(box, "Settings", DrawSettings);
            bool dark = G.Phase is Phase.Night or Phase.Closing;
            if (dark)
            {
                Item(box, "Leave and restart night", DrawLeaveConfirm);
                box.Add(Hud.Text("If you leave now, this night starts over from the evening.", "ps-note"));
            }
            else
            {
                Item(box, "Main menu", () =>
                {
                    if (GameRunner.I.TryToMenu(out var error)) return;
                    Close();
                    SaveUI.ShowSaveError(error, () => GameRunner.I.ToMenu(), GameRunner.I.ToMenuWithoutSaving);
                });
            }
        }

        void DrawSlotPage(bool saving)
        {
            subpage = true;
            var host = NewPage("ps-back");
            bool canSave = G.Phase is not (Phase.Night or Phase.Closing);
            SaveUI.DrawSlotPicker(host, saving, canSave, DrawPause, slot =>
            {
                var info = Saves.Inspect(slot);
                if (!saving) SaveUI.DrawLoadConfirm(NewPage("ps-back"), info, G.Phase, () => DrawSlotPage(false), () => GameRunner.I.LoadSlot(slot));
                else if (info.HasAnyFile) SaveUI.DrawOverwriteConfirm(NewPage("ps-back"), info, () => DrawSlotPage(true), () => SaveTo(slot));
                else SaveTo(slot);
            });
        }

        void SaveTo(int slot)
        {
            if (GameRunner.I.SaveToSlot(slot, out var error))
            {
                Hud.I.Toast(error ?? $"Saved to Slot {slot}", error == null);
                DrawSlotPage(true);
                return;
            }
            Close();
            SaveUI.ShowSaveError(error, () =>
            {
                if (GameRunner.I.SaveToSlot(slot, out var retryError)) Hud.I.Toast($"Saved to Slot {slot}", true);
                else Hud.I.Toast(retryError);
            }, () => { });
        }

        void DrawLeaveConfirm()
        {
            subpage = true;
            SaveUI.DrawLeaveNightConfirm(NewPage("ps-back"), G.Night, G.ClockText, Close, GameRunner.I.RestartNight);
        }
        static void Item(VisualElement box, string text, System.Action go, string cls = "")
        {
            var e = TycoonHud.Box("menu " + cls, box, true);
            e.Add(Hud.Text(text, "menu-text"));
            e.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); go(); });
        }

        // ---------- ayarlar ----------
        enum Tab { Sound, Screen, Play, Controls }
        Tab tab;

        void DrawSettings()
        {
            settings = true;
            seen = (Settings.Size, Settings.FullScreen);
            var p = TycoonHud.Box("panel he-box ps-settings", NewPage("ps-back"), true);
            var head = TycoonHud.Box("side-head", p);
            head.Add(Hud.Text("Settings", "side-title"));
            var x = TycoonHud.Box("x", head, true);
            x.Add(new Icon(Ico.Close, 18));
            x.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); Back(); });

            var tabs = TycoonHud.Box("tabs ps-tabs", p);
            foreach (Tab t in System.Enum.GetValues(typeof(Tab)))
            {
                var to = t;
                var b = Hud.Text(t.ToString(), "tab");
                b.EnableInClassList("on", t == tab);
                b.pickingMode = PickingMode.Position;
                b.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); tab = to; DrawSettings(); });
                tabs.Add(b);
            }

            p.EnableInClassList("ps-keys", tab == Tab.Controls);
            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("he-list");
            scroll.AddToClassList("ps-list"); // sekme değişince pencerenin boyu oynamaz
            p.Add(scroll);
            var list = scroll.contentContainer;
            if (tab == Tab.Sound) SoundTab(list);
            else if (tab == Tab.Screen) ScreenTab(list);
            else if (tab == Tab.Play) PlayTab(list);
            else ControlsTab(list);

            if (tab == Tab.Controls) p.Add(keyNote = Hud.Text(KeyHelp, "ps-keynote"));
            var end = TycoonHud.Box("end-row he-buttons", p);
            if (tab == Tab.Controls)
            {
                string resetLabel = resetAsked ? "Sure? Reset all keys" : "Reset to defaults";
                string resetCls = resetAsked ? "ps-reset ask" : "ps-reset";
                end.Add(keyReset = Hud.Btn(null, resetLabel, () =>
                {
                    if (!resetAsked)
                    {
                        resetAsked = true;
                        ConfirmGate.Arm("ps-reset");
                        DrawSettings();
                        return;
                    }
                    if (!ConfirmGate.Ready("ps-reset")) return;
                    resetAsked = false;
                    ConfirmGate.Clear();
                    asked = null;
                    Keymap.Reset();
                    Keys("All keys are back to default");
                    DrawSettings();
                }, null, resetCls));
            }
            end.Add(Hud.Btn(Ico.Check, "Done", Back, null, "on"));
            if (tab == Tab.Controls) Keys(KeyHelp);
        }

        void SoundTab(VisualElement p)
        {
            Level("Everything", Settings.Sound, by => { Settings.Step(by); Hud.I.ShowSound(); });
            Level("Music", Settings.Part(SoundPart.Music), by => Settings.SetPart(SoundPart.Music, Settings.Part(SoundPart.Music) + by)); // çalan şarkıdan duyulur
            Level("Tables & chips", Settings.Part(SoundPart.Tables), by => Part(SoundPart.Tables, by));
            Level("Crowd & street", Settings.Part(SoundPart.Crowd), by => Part(SoundPart.Crowd, by));
            Level("Warnings", Settings.Part(SoundPart.Warnings), by => Part(SoundPart.Warnings, by));
            OnOff(p, "Mute in background", Settings.MuteInBackground, on => Settings.MuteInBackground = on);

            void Level(string name, int now, System.Action<int> step) =>
                Stepper(p, name, now == 0 ? "Off" : now * 100 / Settings.Loudest + "%", Turn(now > 0, -1, step), Turn(now < Settings.Loudest, 1, step));
            System.Action Turn(bool can, int by, System.Action<int> step) => !can ? null : () => { step(by); DrawSettings(); };
            // ayarlanan bölümün kendi sesi çalar: ne kısıldığı duyulur
            static void Part(SoundPart part, int by) { Settings.SetPart(part, Settings.Part(part) + by); Sfx.Play(part == SoundPart.Tables ? "chip" : part == SoundPart.Crowd ? "glass" : "whistle"); }
        }

        void ScreenTab(VisualElement p)
        {
            var row = Row(p, "Screen");
            row.Add(Hud.Btn(null, "Full screen", () => Settings.FullScreen = true, null, Choice(Settings.FullScreen)));
            row.Add(Hud.Btn(null, "Window", () => Settings.FullScreen = false, null, Choice(!Settings.FullScreen)));

            var now = Settings.Size;
            Stepper(p, "Resolution", $"{now.x} × {now.y}", Resize(Settings.Next(-1)), Resize(Settings.Next(1)));
            static System.Action Resize(Vector2Int? to) => to is { } size ? () => Settings.SetSize(size) : null;

            var frames = Row(p, "Frames per second");
            foreach (int n in Settings.FrameChoices)
                frames.Add(Hud.Btn(null, n.ToString(), () => { Settings.Frames = n; DrawSettings(); }, null, "short " + Choice(Settings.Frames == n)));
            OnOff(p, "Fewer flashes", Settings.FewerFlashes, on => Settings.FewerFlashes = on);
            OnOff(p, "Fewer effects", Effects.Fewer, on => Effects.Fewer = on);
            OnOff(p, "Less rain and snow", Settings.LessRain, on => Settings.LessRain = on);
            OnOff(p, "Boat sway", Settings.BoatSway, on => Settings.BoatSway = on);
        }

        void PlayTab(VisualElement p)
        {
            var text = Row(p, "Text size");
            foreach (TextSize size in System.Enum.GetValues(typeof(TextSize)))
                text.Add(Hud.Btn(null, size.ToString(), () => { Settings.Text = size; DrawSettings(); }, null, Choice(Settings.Text == size)));

            var scenes = Row(p, "Story scenes");
            scenes.Add(Hud.Btn(null, "Play on", () => { Settings.ScenesByHand = false; DrawSettings(); }, null, Choice(!Settings.ScenesByHand)));
            scenes.Add(Hud.Btn(null, "Wait for me", () => { Settings.ScenesByHand = true; DrawSettings(); }, null, Choice(Settings.ScenesByHand)));
            OnOff(p, "Table close-ups", Settings.CloseUps, on => Settings.CloseUps = on);
        }

        // ---------- tuşlar (#1243) ----------
        const string KeyHelp = "Click a key to change it";
        /// Yeni tuşunu bekleyen iş ve yeri (0 asıl, 1 yedek).
        (KeyAct act, int slot)? asked;
        bool resetAsked;
        readonly System.Collections.Generic.List<(KeyAct act, int slot, VisualElement button)> keyButtons = new();
        Label keyNote;
        VisualElement keyReset;

        void ControlsTab(VisualElement p)
        {
            keyButtons.Clear();
            foreach (var (title, from, to) in Keymap.Groups)
            {
                p.Add(Hud.Text(title, "ps-group"));
                for (var a = from; a <= to; a++)
                {
                    var r = Row(p, Keymap.Title(a));
                    for (int slot = 0; slot < Keymap.Slots; slot++)
                    {
                        var (act, place) = (a, slot);
                        var b = Hud.Btn(null, "", () => Ask(act, place), null, "ps-key");
                        r.Add(b);
                        keyButtons.Add((a, slot, b));
                    }
                }
            }
        }

        /// Yazılar yerinde değişir: pencere yeniden kurulsa liste başa kayardı.
        void Keys(string note)
        {
            foreach (var (act, slot, b) in keyButtons)
            {
                bool waits = asked == (act, slot);
                string name = Keymap.Name(Keymap.Get(act, slot));
                b.Q<Label>().text = waits ? "Press a key" : name == "" ? "Add" : name;
                b.EnableInClassList("on", waits);
                b.EnableInClassList("empty", !waits && name == "");
            }
            keyNote.text = note;
            keyReset.EnableInClassList("off", !Keymap.Changed);
            keyReset.SetEnabled(Keymap.Changed);
        }

        internal void Ask(KeyAct act, int slot)
        {
            asked = asked == (act, slot) ? null : (act, slot);
            Keys(asked == null ? KeyHelp : $"{Keymap.Title(act)}: press a key. Esc keeps the old one");
        }

        void Catch(Keyboard kb)
        {
            if (kb == null) return;
            foreach (var k in kb.allKeys) if (k != null && k.wasPressedThisFrame) { Take(k.keyCode); return; }
        }
        /// Beklenen tuş basıldı. Esc vazgeçer, atanamayan tuşta beklemek sürer.
        internal void Take(Key k)
        {
            if (asked is not { } a) return;
            if (k == Key.Escape) { asked = null; Sfx.Play("click"); Keys(KeyHelp); return; }
            if (!Keymap.Allowed(k, a.act)) { Sfx.Play("no"); Keys(Keymap.Set(a.act, a.slot, k) + ". Press another key"); return; }
            string said = Keymap.Set(a.act, a.slot, k);
            asked = null;
            Sfx.Play("click");
            Keys(said);
        }

        static string Choice(bool on) => on ? "ps-choice on" : "ps-choice";
        void OnOff(VisualElement p, string name, bool now, System.Action<bool> set)
        {
            var r = Row(p, name);
            foreach (bool on in new[] { false, true }) r.Add(Hud.Btn(null, on ? "On" : "Off", () => { set(on); DrawSettings(); }, null, "short " + Choice(now == on)));
        }

        static VisualElement Row(VisualElement p, string name)
        {
            var r = TycoonHud.Box("he-row ps-row", p);
            r.Add(Hud.Text(name, "he-name"));
            return r;
        }
        /// less ya da more null ise o yana gidilemez.
        static void Stepper(VisualElement p, string name, string value, System.Action less, System.Action more)
        {
            var r = Row(p, name);
            r.Add(Step("−", less));
            r.Add(Hud.Text(value, "ps-value"));
            r.Add(Step("+", more));
        }
        static VisualElement Step(string text, System.Action act)
        {
            if (act != null) return Hud.Btn(null, text, act, null, "step");
            var b = TycoonHud.Box("btn step off", null, true);
            b.Add(Hud.Text(text, "hint-text"));
            return b;
        }
    }
}
