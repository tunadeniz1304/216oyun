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
            layer = TycoonHud.Box("root", doc.rootVisualElement);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Core"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Pause"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
        }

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
            settings = subpage = alone = Sim.Paused = false;
        }
        /// Ayarlardan bir önceki yere, menüden oyuna.
        public void Back() { if ((settings || subpage) && !alone) DrawPause(); else Close(); }

        VisualElement NewPage(string cls)
        {
            page?.RemoveFromHierarchy();
            layer.BringToFront();
            Sim.Paused = true;
            return page = TycoonHud.Box("scrim he-dim " + cls, layer, true);
        }

        /// Esc'i bekleyen başka bir şey var mı? Varsa önce o kapanır.
        static bool EscTaken => VenueIntro.Playing || Narrator.Busy || TycoonHud.I.WindowOpen || Hud.I.HelpOpen || Hud.I.SideOpen || BuildController.I.mode != BuildController.Mode.Idle || BuildController.I.selected || BuildController.I.GroupActive || PhotoMode.On;

        void FitText()
        {
            var now = doc.panelSettings;
            float wide = doc.rootVisualElement?.layout.width * now.scale ?? 0;
            if (!(wide > 0)) return; // ekran henüz ölçülmedi
            float scale = Settings.TextScale(Lang.English, wide); // eski modlar Türkçedir
            if (Mathf.Abs(now.scale - scale) > .002f) now.scale = scale;
        }

        void Update()
        {
            FitText();
            if (settings && seen != (Settings.Size, Settings.FullScreen)) DrawSettings(); // ölçü bir kare sonra değişir, Alt+Enter ya da pencereyi çekmek de değiştirir
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;
            if (On) { Sfx.Play("click"); Back(); }
            else if (G != null && !EscTaken) { Sfx.Play("click"); Open(); }
        }

        // ---------- duraklat ----------
        void DrawPause()
        {
            settings = subpage = false;
            var box = TycoonHud.Box("title-box", NewPage("ps-pause"));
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
                if (saving)
                {
                    if (GameRunner.I.SaveToSlot(slot, out var error))
                    {
                        Hud.I.Toast($"Saved to Slot {slot}", true);
                        DrawSlotPage(true);
                    }
                    else
                    {
                        Close();
                        SaveUI.ShowSaveError(error, () =>
                        {
                            if (GameRunner.I.SaveToSlot(slot, out var retryError)) Hud.I.Toast($"Saved to Slot {slot}", true);
                            else Hud.I.Toast(retryError);
                        }, () => { });
                    }
                }
                else GameRunner.I.LoadSlot(slot);
            });
        }

        void DrawLeaveConfirm()
        {
            subpage = true;
            SaveUI.DrawLeaveNightConfirm(NewPage("ps-back"), G.Night, G.ClockText, Close, () =>
            {
                Close();
                GameRunner.I.ToMenu();
            });
        }
        static void Item(VisualElement box, string text, System.Action go, string cls = "")
        {
            var e = TycoonHud.Box("menu " + cls, box, true);
            e.Add(Hud.Text(text, "menu-text"));
            e.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); go(); });
        }

        // ---------- ayarlar ----------
        void DrawSettings()
        {
            settings = true;
            seen = (Settings.Size, Settings.FullScreen);
            var p = TycoonHud.Box("panel ps-settings", NewPage("ps-back"), true);
            var head = TycoonHud.Box("side-head", p);
            head.Add(Hud.Text("Settings", "side-title"));
            var x = TycoonHud.Box("x", head, true);
            x.Add(new Icon(Ico.Close, 18));
            x.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); Back(); });

            int sound = Settings.Sound;
            Stepper(p, "Sound", sound == 0 ? "Off" : sound * 100 / Settings.Loudest + "%", Turn(sound > 0, -1), Turn(sound < Settings.Loudest, 1));
            System.Action Turn(bool can, int by) => !can ? null : () => { Settings.Step(by); Hud.I.ShowSound(); DrawSettings(); };

            var row = Row(p, "Screen");
            row.Add(Hud.Btn(null, "Full screen", () => Settings.FullScreen = true, null, Settings.FullScreen ? "ps-choice on" : "ps-choice"));
            row.Add(Hud.Btn(null, "Window", () => Settings.FullScreen = false, null, Settings.FullScreen ? "ps-choice" : "ps-choice on"));

            var now = Settings.Size;
            Stepper(p, "Resolution", $"{now.x} × {now.y}", Resize(Settings.Next(-1)), Resize(Settings.Next(1)));
            static System.Action Resize(Vector2Int? to) => to is { } size ? () => Settings.SetSize(size) : null;

            var text = Row(p, "Text size");
            foreach (TextSize size in System.Enum.GetValues(typeof(TextSize)))
                text.Add(Hud.Btn(null, size.ToString(), () => { Settings.Text = size; DrawSettings(); }, null, Settings.Text == size ? "ps-choice on" : "ps-choice"));

            var effects = Row(p, "Fewer effects");
            foreach (bool on in new[] { false, true })
                effects.Add(Hud.Btn(null, on ? "On" : "Off", () => { Effects.Fewer = on; DrawSettings(); }, null, Effects.Fewer == on ? "ps-choice on" : "ps-choice"));

            TycoonHud.Box("end-row he-buttons", p).Add(Hud.Btn(Ico.Check, "Done", Back, null, "on"));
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
