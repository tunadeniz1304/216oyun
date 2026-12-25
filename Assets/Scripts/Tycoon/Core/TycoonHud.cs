using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Panelin yeri: Right sağ üstte (küçük göstergeler), Bottom alt ortada (gece düğmeleri).
    public enum Slot { Right, Bottom }
    /// Panelin ya da düğmenin ne zaman göründüğü.
    public enum When { Always, Day, Night }

    /// House Edge arayüzünün iskeleti: üst çubuk, sol menü, panel yerleri ve tam ekran sayfalar.
    /// Her sistem kendi panelini BuildUI içinde ekler ve kendi stilini Resources/UI/Tycoon/Ad.uss dosyasına yazar.
    [DefaultExecutionOrder(60)]
    public class TycoonHud : MonoBehaviour
    {
        public static TycoonHud I;
        VisualElement layer, front, top, tip, menu, right, bottom, scrim, open, title, meterRep, meterHeat, meterJoy; Label nightName, night, cash, rep, heat, joy, trust, openSub; float cashShown; string windowOf;
        readonly List<(VisualElement e, When when)> timed = new();
        static Game G => Game.I;

        /// Göstergeler ne anlatıyor? Üzerine gelince ve "?" yardımında aynı cümle durur, kurallar değişince burası da değişir.
        public static readonly (Stat stat, string name, string about)[] Gauges =
        {
            (Stat.Reputation, "Reputation", "how well known you are. It brings guests and opens bigger venues."),
            (Stat.Heat, "Heat", "how much the police watch you. High heat brings raids."),
            (Stat.Satisfaction, "Satisfaction", $"how happy guests are. Above 50 you gain reputation. Above {NightNumbers.JoyHigh} more come tomorrow, below {NightNumbers.JoyLow} fewer."),
            (Stat.Trust, "Customer trust", "how fair people think you are. High trust brings bigger bets, low trust brings cheats.")
        };
        /// Yardımın iki sütunu: oyun ve tuşlar.
        public static readonly (string, string)[] HelpGame = { ("Goal", "Grow from a back room to the biggest casino in town"), ("Day", "Buy items, set up the hall, hire people"), ("Open the doors", "The night begins") };
        public static readonly (string, string)[] HelpKeys =
        {
            ("Space", "Pause or go on"), ("Esc", "Menu and settings"), ("1 / 2 / 3", "Speed"), ("L", "Turn off the lights at night, only in the first venue"),
            ("Delete", "Sell the item"), ("Q / E", "Rotate the item"), ("Shift + Q / E", "Rotate it a little"), ("Shift + click", "Place several"), ("Ctrl + D", "Copy the item"), ("Ctrl + Z", "Undo"), ("Ctrl + Y", "Redo"), ("G", "Snap to grid, on or off"),
            ("V", "Lower or raise the walls"), ("Z / X", "Turn the camera"), ("F", "Fit the hall on the screen"), ("W A S D", "Move the camera, or use the arrow keys"), ("Right drag, wheel", "Move and zoom the camera")
        };
        /// Hud'ın yardım penceresini House Edge için doldurur.
        public static void FillHelp(VisualElement help)
        {
            var cols = Box("help-cols", help);
            void Row(VisualElement col, string key, string text) { var r = Box("help-row", col); r.Add(Hud.Text(key, "help-key")); r.Add(Hud.Text(text, "help-text")); }
            var game = Box("help-col", cols); game.Add(Hud.Text("The game", "group"));
            foreach (var (k, t) in HelpGame) Row(game, k, t);
            foreach (var (_, name, about) in Gauges) Row(game, name, char.ToUpperInvariant(about[0]) + about[1..]);
            var keys = Box("help-col", cols); keys.Add(Hud.Text("Keys", "group"));
            foreach (var (k, t) in HelpKeys) Row(keys, k, t);
        }

        void Awake() { I = this; gameObject.AddComponent<PauseMenu>(); }
        void Start()
        {
            var doc = GetComponent<UIDocument>().rootVisualElement; layer = Box("root", null); layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold")); AddStyle(layer, "Core");
            doc.Insert(Mathf.Min(2, doc.childCount), layer); // salon arayüzünün üstünde, konuşma kartlarının altında
            front = Box("root", null); front.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); front.style.unityFontDefinition = layer.style.unityFontDefinition; doc.Insert(doc.IndexOf(layer) + 1, front);
        }

        // ---------- sistemlerin kullandıkları ----------
        /// Pencerelerin ve koyu örtünün hemen önündeki katman. Kısa bildirim burada durur (#637).
        public VisualElement Front => front;
        /// Yeni panel açar. uss: Resources/UI/Tycoon içindeki dosyanın adı.
        public VisualElement Panel(string name, Slot slot, When when = When.Always, string uss = null)
        {
            var p = Box("panel he-panel", slot == Slot.Right ? right : bottom, true); p.name = name; if (uss != null) AddStyle(p, uss); timed.Add((p, when)); ShowTimed(); return p;
        }
        /// Panelle işin bitti, kaldır.
        public void Drop(VisualElement p) { timed.RemoveAll(t => t.e == p); p.RemoveFromHierarchy(); }
        /// Sol menüye düğme ekler: hud.MenuButton(Ico.People, "Staff", OpenStaff)
        public VisualElement MenuButton(Ico icon, string text, Action act, When when = When.Day) { acts[text] = act; var b = Hud.Btn(icon, text, act, null, "he-menu"); menu.Add(b); timed.Add((b, when)); ShowTimed(); return b; }

        readonly Dictionary<string, Action> acts = new();
        /// Menüdeki düğmeye basılmış gibi: başka bir panel o pencereyi böyle açar.
        public void Press(string text) { if (acts.TryGetValue(text, out var act)) act(); }

        /// Ortada pencere açar. Aynı ad ikinci kez istenirse kapatır.
        public void Window(string name, Action<VisualElement> fill, string uss = null)
        {
            if (windowOf == name) { CloseWindow(); return; } CloseWindow(); windowOf = name; var back = Page("he-dim"); back.name = "window"; var p = Box("panel he-window", back, true); if (uss != null) AddStyle(p, uss);
            var h = Box("side-head", p); h.Add(Hud.Text(name, "side-title")); var x = Box("x", h, true); x.Add(new Icon(Ico.Close, 18)); x.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); CloseWindow(); }); fill(p);
        }
        /// Pencere gibi açılır kapanır (Esc de kapatır), ama çerçevesini isteyen çizer: gündüz açılan gece raporu kâğıttır.
        public void Sheet(string name, Action<VisualElement> fill) { if (windowOf == name) { CloseWindow(); return; } CloseWindow(); windowOf = name; var back = Page("he-dim"); back.name = "window"; fill(back); }
        public void CloseWindow() { if (windowOf == null) return; windowOf = null; ClearPage(); }

        public bool WindowOpen => windowOf != null;

        /// Menü, sayfa ya da pencere açıkken salon tuşları çalışmaz.
        public bool Blocks => title != null || scrim != null || PauseMenu.On || Narrator.Busy;

        public static VisualElement Box(string cls, VisualElement parent, bool pick = false) { var e = new VisualElement { pickingMode = pick ? PickingMode.Position : PickingMode.Ignore }; foreach (var c in cls.Split(' ')) e.AddToClassList(c); parent?.Add(e); return e; }
        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        static void AddStyle(VisualElement e, string uss) { var s = Resources.Load<StyleSheet>("UI/Tycoon/" + uss); if (s) e.styleSheets.Add(s); else Debug.LogWarning($"Resources/UI/Tycoon/{uss}.uss bulunamadı"); }

        // ---------- oyun açılınca ----------
        internal void BeginGame(Game g)
        {
            EndGame(); HideMenu(); Bar(); menu = Box("he-side", layer); right = Box("he-right", layer); var row = Box("bottom-mid he-bottom", layer); bottom = Box("he-slot", row); OpenButton(row); g.Changed += (stat, amount, _) => { Values(); Flash(stat, amount); }; foreach (var s in g.Systems) s.BuildUI(this);
        }
        internal void EndGame() { layer.Clear(); timed.Clear(); scrim = title = top = tip = open = null; windowOf = null; }

        void Bar()
        {
            top = Box("topbar", layer); var p = Box("panel stats", top, true); Label Stat(string name, out Label value, bool last = false) { var s = Box("stat he-stat" + (last ? " last" : ""), p); var n = Hud.Text(name, "stat-name"); s.Add(n); s.Add(value = Hud.Text("", "stat-value")); return n; }
            VisualElement Meter(Label under, string cls) => Box("meter-fill " + cls, Box("meter", under.parent));
            nightName = Stat("NIGHT", out night); Stat("CASH", out cash); Stat("REPUTATION", out rep); meterRep = Meter(rep, "gold"); Stat("HEAT", out heat); meterHeat = Meter(heat, "bad"); Stat("SATISFACTION", out joy); meterJoy = Meter(joy, "good"); Stat("CUSTOMER TRUST", out trust, true);
            tip = Box("he-tip", layer); tip.Add(Hud.Text("", "he-tip-text")); HideTip();
            foreach (var (stat, name, about) in Gauges) Explain(ValueOf(stat).parent, stat, $"{name}: {about}");
        }
        Label ValueOf(Stat stat) => stat switch { Stat.Reputation => rep, Stat.Heat => heat, Stat.Satisfaction => joy, _ => trust };
        /// Fare göstergenin üzerindeyken altında tek cümle durur.
        void Explain(VisualElement gauge, Stat stat, string text)
        {
            gauge.pickingMode = PickingMode.Position; gauge.name = "gauge " + stat;
            gauge.RegisterCallback<PointerEnterEvent>(_ =>
            {
                const float wide = 380; Rect at = layer.WorldToLocal(gauge.worldBound), bar = layer.WorldToLocal(gauge.parent.worldBound);
                tip.Q<Label>().text = stat == Stat.Heat && G != null ? text + RaidRisk.Tip(G) : text; tip.style.width = wide; tip.style.left = Mathf.Clamp(at.center.x - wide / 2, bar.xMin, bar.xMax - wide); tip.style.top = bar.yMax + 8; tip.BringToFront(); Show(tip, true);
            });
            gauge.RegisterCallback<PointerLeaveEvent>(_ => HideTip());
        }
        readonly Dictionary<Stat, IVisualElementScheduledItem> flashes = new();
        /// Gösterge bir an parlar. Gecenin küçük damlaları ve masaların kazancı saymaz: yoksa çubuk hiç durmazdı.
        void Flash(Stat stat, float amount)
        {
            if (top == null || G == null || G.Skipping || Mathf.Abs(amount) < 1 || stat == Stat.Cash && G.Phase != Phase.Day && G.Find<Events>()?.Card == null) return;
            var gauge = stat == Stat.Cash ? cash.parent : ValueOf(stat).parent; bool good = new StatChange { stat = stat, amount = amount > 0 ? 1 : -1 }.Good;
            gauge.EnableInClassList("flash-good", good); gauge.EnableInClassList("flash-bad", !good);
            if (flashes.TryGetValue(stat, out var old)) old.Pause();
            flashes[stat] = gauge.schedule.Execute(() => { gauge.RemoveFromClassList("flash-good"); gauge.RemoveFromClassList("flash-bad"); }); flashes[stat].ExecuteLater(FlashTime);
        }
        const long FlashTime = 1200;
        /// Sağ üst köşedeki düğmelerin kapladığı en: kutu, kenar boşluğu ve ara.
        const float CornerWide = 350;
        void HideTip() { if (tip != null) Show(tip, false); }
        void OpenButton(VisualElement row)
        {
            open = Box("open he-ready", row, true); open.Add(new Icon(Ico.Door, 30)); var t = Box("open-text", open); t.Add(Hud.Text("Open the doors", "open-title")); t.Add(openSub = Hud.Text("", "open-sub"));
            open.RegisterCallback<ClickEvent>(_ => { if (G.WhyClosed() is { } why) { Sfx.Play("no"); Hud.I.Toast(why); } else if (!G.PressOpen()) { Sfx.Play("click"); Door(); } });
        }

        void Values()
        {
            if (top == null || G == null) return; rep.text = G.Get(Stat.Reputation).ToString("0"); heat.text = G.Get(Stat.Heat).ToString("0"); joy.text = G.Get(Stat.Satisfaction).ToString("0"); trust.text = G.Trust.ToString();
            meterRep.style.width = Length.Percent(G.Get(Stat.Reputation)); meterHeat.style.width = Length.Percent(G.Get(Stat.Heat)); meterJoy.style.width = Length.Percent(G.Get(Stat.Satisfaction)); trust.EnableInClassList("he-low", G.Trust == TrustLevel.Low);
        }

        internal void PhaseChanged()
        {
            ClearPage(); HideTip(); windowOf = null; cashShown = G.Cash; Values(); ShowTimed(); Show(top, G.Phase is not (Phase.Report or Phase.Over)); Show(open, G.Phase == Phase.Day); open.parent.style.translate = new Translate(0, 0); if (!GameMode.FullScreen) return;
            var page = Page("he-dim"); foreach (var s in G.Systems) if (s.DrawPage(G.Phase, page)) return;
            if (G.Phase == Phase.Map) CorePages.Map(page); else if (G.Phase == Phase.Report) CorePages.Report(page, G.Report); else CorePages.Over(page);
        }
        void ShowTimed() { if (G == null) return; foreach (var (e, when) in timed) Show(e, !GameMode.FullScreen && (when == When.Always || (when == When.Day ? G.Phase == Phase.Day : G.Phase is Phase.Night or Phase.Closing))); }
        VisualElement Page(string cls) { ClearPage(); HideTip(); return scrim = Box("scrim " + cls, layer, true); }
        void ClearPage() { scrim?.RemoveFromHierarchy(); scrim = null; }

        /// Isı göstergesi bu sayıda ve üstündeyken kapı düğmesi baskını hatırlatır (#501).
        public const int RaidHeat = 70;
        /// Kasa kaçışa yetmiyorsa daha erken, kenar ışığıyla birlikte uyarır (#539).
        const float TrappedHeat = HeatLight.From;
        public enum DoorLook { Ready, Warn, Ask, Shut }
        /// Kapı düğmesinin tek satırı: kapalıysa nedeni, sorulacaksa soru, ısı yüksekse baskın, kasa büyük bir kazanca yetmiyorsa o, yoksa bu gecenin gideri. Uyarılar üst üste yazılmaz.
        public static (string text, DoorLook look) DoorLine(Game g)
        {
            if (g.WhyClosed() is { } why) return (why, DoorLook.Shut);
            if (g.AskFirst() is { } ask) return g.Asked ? (ask + ". Click again", DoorLook.Ask) : (ask, DoorLook.Warn);
            if (g.Find<Costs>() is not { } costs) return ("Ready for the night", DoorLook.Ready);
            int heat = Mathf.RoundToInt(g.Get(Stat.Heat));
            if (RaidRisk.Chance(g) > 0)
            {
                if (heat >= TrappedHeat && RaidRisk.Trapped(g)) return ($"Raid risk {RaidRisk.Percent(g)}. A bribe costs {Lang.Money(RaidRisk.Bribe(g))}, you have {Lang.Money(g.Cash)}", DoorLook.Warn);
                if (heat >= RaidHeat) return ($"Raid risk {RaidRisk.Percent(g)} tonight. Costs {Lang.Money(costs.Tonight)}", DoorLook.Warn);
            }
            if (g.Cash < costs.BiggestWin) return ($"Your cash cannot cover a {Lang.Money(costs.BiggestWin)} win. Costs {Lang.Money(costs.Tonight)}", DoorLook.Warn);
            return (costs.Bill, DoorLook.Ready);
        }
        void Door()
        {
            var (text, look) = DoorLine(G); openSub.text = text; openSub.EnableInClassList("he-warn", look == DoorLook.Warn);
            open.EnableInClassList("he-ready", look is DoorLook.Ready or DoorLook.Warn); open.EnableInClassList("he-ask", look == DoorLook.Ask); open.EnableInClassList("he-shut", look == DoorLook.Shut); Aside();
        }
        /// Satır uzunsa ya da yazı büyükse düğme iki köşe kutusunun arasına kayar. İlk gecenin rehberi sağında durduğu için o gün sola yaslanır.
        void Aside()
        {
            if (layer.parent.Q(className: "bl") is not { } l || layer.parent.Q(className: "br") is not { } r || !(open.layout.width > 0)) return;
            const float gap = 12; float least = l.layout.xMax + gap - open.layout.xMin, most = r.layout.xMin - gap - open.layout.xMax;
            float to = least > most ? (least + most) / 2 : G.Find<FirstNight>()?.Guiding == true ? Mathf.Min(least, 0) : Mathf.Clamp(0, least, most);
            open.parent.style.translate = new Translate(to, 0);
        }

        void Update()
        {
            if (G == null || top == null) return; float c = G.Cash; cashShown = Mathf.Abs(c - cashShown) < 1 ? c : Mathf.Lerp(cashShown, c, 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime)); cash.text = Lang.Money(cashShown); cash.EnableInClassList("he-low", cashShown < 0);
            bool dark = G.Phase is Phase.Night or Phase.Closing; nightName.text = dark ? $"NIGHT {G.Night}" : "NIGHT"; night.text = dark ? G.ClockText : G.Core.endless ? $"{G.Night}" : $"{G.Night} / {Tuning.Nights}"; right.style.right = Hud.I.SideOpen ? 366 : 20; Show(right, !Hud.I.HelpOpen); // yardım penceresinin üstüne binmesin
            float crowd = top[0].layout.width + 2 * CornerWide - top.layout.width; top.style.paddingRight = crowd > 0 ? Mathf.Min(crowd, CornerWide) : 0; // dar ekranda ya da büyük yazıda çubuk köşe düğmelerine değmeden sola kayar
            if (G.Phase == Phase.Day && Time.frameCount % 10 == 0) Door();
            var kb = Keyboard.current; if (kb == null || PauseMenu.On || Narrator.Busy) return; if (G.Phase == Phase.Report && kb.enterKey.wasPressedThisFrame) G.NextDay(); else if (windowOf != null && kb.escapeKey.wasPressedThisFrame) CloseWindow();
        }

        // ---------- ana menü ----------
        public void ShowMenu()
        {
            HideMenu(); title = Box("scrim he-title", layer, true); var box = Box("title-box", title); box.Add(Hud.Text("HOUSE EDGE", "he-logo")); box.Add(Hud.Text("A back room, three thousand dollars and a whole city.", "title-line"));
            Label Item(string text, Action go, string cls = "") { var e = Box("menu " + cls, box, true); var l = Hud.Text(text, "menu-text"); e.Add(l); e.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); go(); }); return l; }
            var save = Saves.Read(out var problem); if (save != null) Item(CareerSheet.MenuLine(save), GameRunner.I.Continue, "main"); bool sure = !Saves.Exists; Label fresh = null;
            fresh = Item("New game", () => { if (sure) { GameRunner.I.StartNew(); return; } sure = true; fresh.text = "Erase the old save? Yes"; }, save == null ? "main" : ""); Item("Settings", () => PauseMenu.I.OpenSettings()); Item("Quit", Quit); if (problem != null) box.Add(Hud.Text(problem, "he-problem")); title.Add(Hud.Text("This game is fiction and does not encourage real gambling.", "title-note"));
        }
        public void HideMenu() { title?.RemoveFromHierarchy(); title = null; }
        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
