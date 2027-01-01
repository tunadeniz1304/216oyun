using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino
{
    /// Bütün arayüz: katalog, salon ve insan ayarları, seçili eşya paneli.
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        enum Side { None, Room, People }
        VisualElement root, drawer, cards, sideBox, side, turnL, turnR, floating, floatSell, groupBar, hint, hintIn, toast, help, tip; ScrollView sideScroll, cardScroll; string sideOf; Label toastIn, sGuest, sSeat, sItem, sRoom; Side open; bool drawerOpen = true, lookOpen; string cat = Catalog.Categories[0]; readonly Dictionary<string, VisualElement> tabOf = new(); float toastUntil;
        const string FloorsTab = "Floors", WallsTab = "Walls";
        VisualElement bItems, bRoom, bPeople, bUndo, bRedo, bWalls, bSnap, bSound, bDoor, bPhoto; Label shopNew; readonly List<(VisualElement e, int sp)> speeds = new(); readonly Dictionary<string, VisualElement> pics = new(); string hintKey;
        static World W => World.I; static BuildController B => BuildController.I;
        public bool PointerOverUI { get; private set; } public bool Typing => Tycoon.BrandPanel.Typing || Tycoon.DevMenu.Typing || Searching; public bool DrawerOpen => DrawerOn;
        bool DrawerOn => drawerOpen && GameMode.Building && !(StoryUI.I && StoryUI.I.Talking); static bool InStory => GameMode.Playing;
        /// Sağdaki eşya, salon ya da insan paneli açık mı?
        public bool SideOpen => sideBox != null && sideBox.style.display == DisplayStyle.Flex;
        /// Sağda House Edge eşya kartı mı açık? (#830)
        public bool CardOpen => SideOpen && sideBox.ClassListContains("he-item");
        /// Alttaki dükkânın, kapalıysa köşe düğmelerinin üst kenarı.
        public float DockTop => drawer.style.display == DisplayStyle.None ? dockR.layout.yMin : drawer.layout.yMin;
        public bool HelpOpen => help != null && help.style.display == DisplayStyle.Flex;
        /// Sağ üstteki araç kutusu: House Edge onu üst çubuğun renginde gösterir (#827).
        public VisualElement Tools => topR;
        public float TopRightWidth => topR != null && topR.resolvedStyle.display != DisplayStyle.None && topR.layout.width > 1 ? topR.layout.width + 32f : 350f;
        Label spotTag; VisualElement shutDrawer; VisualElement stats, bSample, bClear, bUndoSep, dockL, dockR, topR; readonly Dictionary<VisualElement, float> prices = new();

        static readonly Dictionary<string, StyleSheet> styleCache = new();
        /// Stil dosyasını bir kez yükleyip önbellekten döndürür.
        public static StyleSheet Style(string path) => styleCache.TryGetValue(path, out var s) ? s : styleCache[path] = Resources.Load<StyleSheet>(path);

        void Awake() => I = this;
        void Start()
        {
            var doc = GetComponent<UIDocument>(); root = new VisualElement { pickingMode = PickingMode.Ignore }; root.AddToClassList("root"); root.styleSheets.Add(Style("UI/Hud")); doc.rootVisualElement.pickingMode = PickingMode.Ignore; doc.rootVisualElement.Add(root); root.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold")); Build();
            B.SelectionChanged += Refresh; W.Changed += Refresh; ThumbStudio.Ready += k => { if (pics.TryGetValue(k, out var e)) e.style.backgroundImage = ThumbStudio.Pics[k]; }; Refresh();
        }

        bool english, houseEdge;
        /// Arayüzü baştan kurar. Dil değişince yeniden çağrılır.
        void Build()
        {
            houseEdge = GameMode.HouseEdge; english = Lang.English; search = null; query = ""; toast?.RemoveFromHierarchy(); root.Clear(); speeds.Clear(); tabOf.Clear(); pics.Clear(); prices.Clear(); hintKey = null; open = Side.None; lookOpen = false;
            Top(); Docks(); Drawer(); sideBox = Panel("side"); if (houseEdge) sideBox.AddToClassList("he-sheet"); sideBox.Add(sideScroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }); sideScroll.AddToClassList("side-scroll"); side = sideScroll.contentContainer;
            floating = Panel("float"); floating.style.display = DisplayStyle.None; lastFloatOn = false; /* eşya seçilene dek gizli (#1332) */ if (houseEdge) floating.AddToClassList("he-float");
            if (houseEdge) { Tycoon.ItemCard.Float(floating); turnL = floating.Q(className: "turn-left"); turnR = floating.Q(className: "turn-right"); floatSell = floating.Q(className: "sell"); groupBar = Panel("float"); groupBar.AddToClassList("he-float"); groupBar.style.display = DisplayStyle.None; Tycoon.ItemCard.FloatGroup(groupBar); }
            else { floating.Add(turnL = Btn(Ico.Left, null, () => B.Rotate(-1), "Sola çevir")); floating.Add(turnR = Btn(Ico.Right, null, () => B.Rotate(1), "Sağa çevir")); floating.Add(Btn(Ico.Move, null, () => B.BeginMove(false), "Taşı")); floating.Add(Btn(Ico.Copy, null, () => B.Duplicate(), "Kopyala")); var del = Btn(Ico.Trash, null, () => B.Delete(), "Sil"); del.AddToClassList("danger"); floating.Add(del); }
            if (houseEdge) { Tycoon.TycoonHud.I?.Watch(sideBox); Tycoon.TycoonHud.I?.Watch(floating); Tycoon.TycoonHud.I?.Watch(drawer); }
            hint = new VisualElement { pickingMode = PickingMode.Ignore }; hint.AddToClassList("hint"); hintIn = new VisualElement { pickingMode = PickingMode.Ignore }; hintIn.AddToClassList("hint-in"); hint.Add(hintIn); root.Add(hint); toast = new VisualElement { pickingMode = PickingMode.Ignore }; toast.AddToClassList("toast"); toastIn = new Label { pickingMode = PickingMode.Ignore }; toastIn.AddToClassList("toast-in"); toast.Add(toastIn); root.Add(toast); Help();
        }

        // ---------- yapı taşları ----------
        VisualElement Panel(string cls, VisualElement parent = null) { var e = new VisualElement(); e.AddToClassList("panel"); e.AddToClassList(cls); (parent ?? root).Add(e); return e; }
        public static Label Text(string t, string cls) { var l = new Label(Lang.T(t)) { pickingMode = PickingMode.Ignore }; foreach (var c in cls.Split(' ')) l.AddToClassList(c); return l; }
        public static VisualElement Btn(Ico? icon, string text, Action act, string tip = null, string cls = null) { var b = new VisualElement { tooltip = Lang.T(tip) }; b.AddToClassList("btn"); if (cls != null) foreach (var c in cls.Split(' ')) b.AddToClassList(c); if (icon is { } i) b.Add(new Icon(i)); if (text != null) b.Add(Text(text, icon == null ? "hint-text" : "btn-text")); Click(b, () => { if (act == null) { Sfx.Play("no"); return; } if (!b.ClassListContains("off")) Sfx.Play("click"); act(); }); return b; }
        static void Click(VisualElement e, Action act) => e.RegisterCallback<ClickEvent>(_ => act());

        void Top()
        {
            var bar = new VisualElement { pickingMode = PickingMode.Ignore }; bar.AddToClassList("topbar"); root.Add(bar); var p = stats = Panel("stats", bar); Label Stat(string n, bool last = false) { var s = new VisualElement(); s.AddToClassList("stat"); if (last) s.AddToClassList("last"); s.Add(Text(n, "stat-name")); var v = Text("0", "stat-value"); s.Add(v); p.Add(s); return v; }
            sGuest = Stat("MİSAFİR"); sSeat = Stat("OTURAN"); sItem = Stat("EŞYA"); sRoom = Stat("SALON", true);
            var c = topR = Panel("corner"); c.AddToClassList("tr"); c.Add(bUndo = Btn(Ico.Undo, null, () => { if (!W.CanUndo) return; B.Cancel(); W.Undo(); }, "Geri al (Ctrl+Z)", "square")); c.Add(bRedo = Btn(Ico.Redo, null, () => { if (!W.CanRedo) return; B.Cancel(); W.Redo(); }, "İleri al (Ctrl+Y)", "square")); var s1 = new VisualElement(); s1.AddToClassList("sep"); c.Add(s1); bUndoSep = s1;
            c.Add(bSample = Btn(Ico.Sample, "Örnek salon", () => { B.Cancel(); B.Select(null); W.Remember(); Crowd.I.Clear(); var l = SampleHall.Make(); W.Apply(l, true); IsoCamera.I.Frame(); Toast("Örnek salon kuruldu. Eskisi için Geri al.", true); })); c.Add(bClear = Btn(Ico.Clear, "Boşalt", () => { B.Cancel(); B.Select(null); W.Remember(); W.Apply(SampleHall.Empty(W.data), true); Toast("Salon boşaltıldı. Geri al ile dönebilirsin.", true); }));
            bPhoto = Btn(null, null, () => Tycoon.PhotoMode.Toggle(), null, "square");
            var photoIcon = new VisualElement { pickingMode = PickingMode.Ignore };
            photoIcon.style.width = 26;
            photoIcon.style.height = 26;
            photoIcon.generateVisualContent += DrawPhotoIcon;
            bPhoto.Add(photoIcon);
            c.Add(bPhoto);
            c.Add(bSound = Btn(Ico.Sound, null, () => { Tycoon.Settings.Muted = !Tycoon.Settings.Muted; ShowSound(); }, "Ses", "square")); ShowSound(); c.Add(Btn(Ico.Help, null, () => { bool show = help.style.display == DisplayStyle.None; if (show) HelpRows(); help.style.display = show ? DisplayStyle.Flex : DisplayStyle.None; }, "Yardım", "square")); c.Add(bDoor = Btn(Ico.Door, null, GoToMenu, "Ana menü", "square"));
        }

        /// üst çubuktaki fotoğraf makinesi simgesi: gövde, vizör ve mercek.
        static void DrawPhotoIcon(MeshGenerationContext c)
        {
            var p = c.painter2D;
            float s = c.visualElement.contentRect.width / 24f;
            Color col = GameMode.HouseEdge ? c.visualElement.resolvedStyle.color : new Color32(0x22, 0x30, 0x3F, 255);
            p.strokeColor = col;
            p.fillColor = col;
            p.lineWidth = 2.1f * s;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            Vector2 V(float x, float y) => new(x * s, y * s);
            // gövde
            p.BeginPath(); p.MoveTo(V(3.2f, 7.4f)); p.LineTo(V(20.8f, 7.4f)); p.LineTo(V(20.8f, 19.4f)); p.LineTo(V(3.2f, 19.4f)); p.ClosePath(); p.Stroke();
            // vizör çıkıntısı
            p.BeginPath(); p.MoveTo(V(8.4f, 4.6f)); p.LineTo(V(15.6f, 4.6f)); p.LineTo(V(17.1f, 7.4f)); p.LineTo(V(6.9f, 7.4f)); p.ClosePath(); p.Fill();
            // mercek
            p.BeginPath(); p.Arc(V(12f, 13.4f), 3.9f * s, 0, 360); p.Stroke();
            p.BeginPath(); p.Arc(V(12f, 13.4f), 1.4f * s, 0, 360); p.Fill();
        }

        void Docks()
        {
            var l = dockL = Panel("corner"); l.AddToClassList("bl"); l.Add(bItems = Btn(Ico.Hammer, "Eşyalar", ShowDrawer)); bItems.Add(shopNew = Text("New", "shop-new")); shopNew.style.display = DisplayStyle.None; l.Add(bRoom = Btn(Ico.Room, "Salon", () => Toggle(Side.Room))); l.Add(bPeople = Btn(Ico.People, "İnsanlar", () => Toggle(Side.People)));
            var r = dockR = Panel("corner"); r.AddToClassList("br");
            if (houseEdge) { l.AddToClassList("he-tools"); r.AddToClassList("he-tools"); }
            var tools = houseEdge ? r : l;
            tools.Add(bWalls = Btn(Ico.Walls, houseEdge ? null : "Duvarları indir", () => { B.Cancel(); W.ToggleWalls(); }, null));
            tools.Add(bSnap = Btn(Ico.Grid, houseEdge ? null : "Snap", () => B.ToggleSnap(), null));
            r.Add(bLeft = Btn(Ico.CamL, null, () => IsoCamera.I.Turn(-1), "Kamerayı sola çevir (Z)", "square")); r.Add(bRight = Btn(Ico.CamR, null, () => IsoCamera.I.Turn(1), "Kamerayı sağa çevir (X)", "square")); r.Add(bFit = Btn(Ico.Fit, null, () => IsoCamera.I.Frame(), "Salonu sığdır (F)", "square")); keysShown = -1; var s = new VisualElement(); s.AddToClassList(houseEdge ? "he-time" : "sep"); r.Add(s); var time = houseEdge ? s : r; // hız düğmeleri kendi kapsülünde (#839)
            for (int i = 0; i < 4; i++) { int sp = i; var b = Btn(i == 0 ? Ico.Pause : null, i == 0 ? null : i + "x", () => SetSpeed(sp), null, "speed"); speeds.Add((b, sp)); time.Add(b); } SetSpeed(Sim.Speed);
        }
        VisualElement bLeft, bRight, bFit;
        int keysShown = -1;
        /// Ayarlardan değişen tuşlar düğmelerin ipucunda, yardımda ve alt şeritte de değişir (#1243). Eski modların yazıları sabittir.
        void KeyTips()
        {
            if (!houseEdge || keysShown == Tycoon.Keymap.Version) return;
            keysShown = Tycoon.Keymap.Version; hintKey = null;
            static string Tip(string name, Tycoon.KeyAct a) => $"{name} ({Tycoon.Keymap.Hint(a)})";
            bPhoto.tooltip = Tip("Photo mode", Tycoon.KeyAct.Photo); bWalls.tooltip = Tip("Walls", Tycoon.KeyAct.Walls); bSnap.tooltip = Tip("Snap", Tycoon.KeyAct.Snap);
            bLeft.tooltip = Tip("Turn camera left", Tycoon.KeyAct.TurnLeft); bRight.tooltip = Tip("Turn camera right", Tycoon.KeyAct.TurnRight); bFit.tooltip = Tip("Fit the hall", Tycoon.KeyAct.FitHall);
            HelpRows();
        }
        static string LeftKey => Tycoon.Keymap.Hint(Tycoon.KeyAct.RotateLeft); static string RightKey => Tycoon.Keymap.Hint(Tycoon.KeyAct.RotateRight);
        static string RotateKeys => $"{Tycoon.Keymap.Hint(Tycoon.KeyAct.RotateLeft)}/{Tycoon.Keymap.Hint(Tycoon.KeyAct.RotateRight)}";
        static string SellKey => Tycoon.Keymap.Hint(Tycoon.KeyAct.Sell) is var k && k == "Delete" ? "Del" : k;
        /// House Edge'de önce duraklat menüsü açılır.
        static void GoToMenu() { if (GameMode.HouseEdge) Tycoon.PauseMenu.I.Open(); else Story.I.ToTitle(); }
        /// Ses düğmesinin resmi. Ayarlardan da çağrılır.
        public void ShowSound() => bSound.Q<Icon>().Kind = Sfx.Muted ? Ico.Mute : Ico.Sound;
        public void SetSpeed(int s) { Sim.Speed = s; foreach (var (e, sp) in speeds) e.EnableInClassList("on", sp == s); }
        int lastSpeed = 1;
        /// Boşluk: durdur ya da devam et. House Edge'de seçili hıza geri döner.
        public void TogglePause() { if (Sim.Speed > 0) { lastSpeed = Sim.Speed; SetSpeed(0); } else SetSpeed(GameMode.HouseEdge ? lastSpeed : 1); }
        void Toggle(Side s) { B.Cancel(); B.Select(null); open = open == s ? Side.None : s; Refresh(); }
        public void ClosePanels() { Tycoon.Decorating.Stop(); open = Side.None; help.style.display = DisplayStyle.None; Refresh(); }

        /// Dükkân kapalıysa açar: oda kartındaki Open Items (#1163).
        public void OpenItems() { if (!drawerOpen) ShowDrawer(); }
        /// Dükkânı verilen eşyanın sekmesinde açar ve kartını gösterir (#1238): tuvaletin Open Items'ı lavabonun yanına gelir.
        public void OpenItems(string type)
        {
            OpenItems();
            if (root == null || GroupOf(Catalog.Get(type).cat) is not { sections: { } sections }) return;
            if (Tycoon.Decorating.On) Tycoon.Decorating.Stop();
            cat = sections[0]; onlyNow = false; ClearSearch(); Cards(); Refresh();
            foreach (var c in cards.Children())
                if ((string)c.userData == type) { var card = c; cardScroll.schedule.Execute(() => { if (card.panel != null) cardScroll.ScrollTo(card); }).StartingIn(50); break; }
        }
        /// Dükkânı açar, açıksa kapatır: soldaki Items düğmesi ve şeridin sağ üstündeki Close.
        void ShowDrawer() { drawerOpen = !drawerOpen; if (query != "") { ClearSearch(); Cards(); } Refresh(); IsoCamera.I.Frame(); }
        public static readonly (string name, Ico icon, string[] sections)[] DrawerGroups =
        {
            ("Tables", Ico.Tables, new[] { "Masalar" }),
            ("Machines", Ico.Machines, new[] { "Makineler" }),
            ("Bar and seating", Ico.Seating, new[] { "Bar ve Kasa", "Oturma" }),
            ("Stage", Ico.Stage, new[] { "Sahne" }),
            ("Decor", Ico.Plant, new[] { "Dekor", "Duvar Süsü" }),
            ("Equipment", Ico.Camera, new[] { "Donanım", "Bölmeler" }),
            ("Floors and walls", Ico.Paint, new[] { FloorsTab, WallsTab })
        };
        /// Bölümün sekmesi.
        public static (string name, Ico icon, string[] sections) GroupOf(string section) => Array.Find(DrawerGroups, g => Array.IndexOf(g.sections, section) >= 0);
        public VisualElement TabOf(string category) => tabOf.TryGetValue(category, out var tab) ? tab : null;
        Label groupTitle; string drawerTheme;

        void Drawer()
        {
            spotTag = Text("Best free spot", "spot-tag"); spotTag.style.display = DisplayStyle.None; root.Add(spotTag);
            drawer = Panel("drawer");
            if (houseEdge)
            {
                drawer.AddToClassList("he-tray");
                var felt = new VisualElement { pickingMode = PickingMode.Ignore }; felt.AddToClassList("tray-felt"); drawer.Add(felt);
            }
            var head = new VisualElement(); head.AddToClassList("drawer-head"); drawer.Add(head); var tabs = new VisualElement(); tabs.AddToClassList("tabs"); head.Add(tabs);
            if (houseEdge) { head.Add(groupTitle = Text("", "tray-title")); SearchBox(head); }
            head.Add(shutDrawer = Btn(Ico.Close, null, ShowDrawer, "Close the shop. The Items button opens it again.", "drawer-close")); // yalnız House Edge'de görünür (Cards)
            var scroll = new ScrollView(ScrollViewMode.Horizontal) { verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Auto }; scroll.RegisterCallback<WheelEvent>(e => { scroll.scrollOffset += new Vector2(e.delta.y * 40, 0); e.StopPropagation(); }, TrickleDown.TrickleDown); cards = new VisualElement(); cards.AddToClassList("cards"); scroll.Add(cards); scroll.AddToClassList("card-scroll"); drawer.Add(cardScroll = scroll);
            BuildTabs(tabs);
            Cards();
        }
        void BuildTabs(VisualElement tabs)
        {
            void AddTab(VisualElement t, params string[] sections)
            {
                t.AddToClassList("tab"); tabs.Add(t);
                foreach (var section in sections) tabOf[section] = t;
                Click(t, () =>
                {
                    cat = sections[0]; ClearSearch(); ResetCardScroll(); Sfx.Play("click");
                    if (cat != FloorsTab && Tycoon.Decorating.On) Tycoon.Decorating.Stop();
                    Cards(); Refresh();
                });
            }
            if (!houseEdge) { foreach (var c in Catalog.Categories) AddTab(new Label(Lang.T(c)), c); return; }
            foreach (var (name, icon, sections) in DrawerGroups)
            {
                var tile = new VisualElement { tooltip = name }; tile.Add(new Icon(icon, 36)); AddTab(tile, sections);
            }
        }
        // ---------- arama ve süzme, yalnız House Edge (#1238) ----------
        TextField search; VisualElement nowBtn; string query = ""; bool onlyNow; static bool typing; static int typedAt = -1; UnityEngine.InputSystem.Keyboard heard; bool slash;
        /// Arama kutusuna yazılıyor mu? Kutudan çıkılan karede de doğrudur: kutuyu bırakan Esc duraklat menüsünü açmasın.
        public static bool Searching => typing || Application.isPlaying && Time.frameCount == typedAt;
        void SearchBox(VisualElement head)
        {
            head.Add(nowBtn = Btn(null, "Available now", () => { onlyNow = !onlyNow; ResetCardScroll(); Cards(); Refresh(); }, "Only items you can buy now", "tray-now"));
            search = new TextField { maxLength = 24, tooltip = "Search all items (/)" }; search.AddToClassList("tray-search");
            search.textEdition.placeholder = "Search ( / )"; search.textEdition.hidePlaceholderOnFocus = true; head.Add(search);
            search.RegisterCallback<FocusInEvent>(_ => typing = true);
            search.RegisterCallback<FocusOutEvent>(_ => Typed());
            search.RegisterCallback<DetachFromPanelEvent>(_ => Typed());
            search.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode != KeyCode.Escape) return; e.StopImmediatePropagation(); LeaveSearch(); }, TrickleDown.TrickleDown);
            search.RegisterValueChangedCallback(e => Search(e.newValue));
            static void Typed() { if (typing) typedAt = Time.frameCount; typing = false; }
        }
        void LeaveSearch() { ClearSearch(); search.Blur(); Cards(); Refresh(); }
        void ClearSearch() { query = ""; search?.SetValueWithoutNotify(""); }
        internal void Search(string text)
        {
            string clean = text.Replace("/", ""); if (clean != text) search?.SetValueWithoutNotify(clean); // kutuyu açan tuş yazıya karışmasın
            if (query == clean.Trim()) return;
            query = clean.Trim(); ResetCardScroll(); Cards(); Refresh();
        }
        /// Aranan yazı eşyanın adında ya da sekmesinin adında geçiyor mu? Boş arama hepsini gösterir.
        public static bool Matches(string query, string name, string section) => string.IsNullOrEmpty(query) ||
            name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 || GroupOf(section).name?.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        bool Shows(string name, string section, float price, bool locked) => !houseEdge || Matches(query, Lang.T(name), section) && !(onlyNow && (locked || price > GameMode.Cash + .5f));
        /// "/" aramayı açar. Harfin kendisine bakılır: Türkçe klavyede yeri başkadır.
        void Heard(char c) => slash |= c == '/';
        void Listen(UnityEngine.InputSystem.Keyboard kb)
        {
            if (kb == heard) return;
            if (heard != null) heard.onTextInput -= Heard;
            if ((heard = kb) != null) heard.onTextInput += Heard;
        }
        void OnDisable() { Listen(null); typing = false; }
        void SearchKeys()
        {
            Listen(UnityEngine.InputSystem.Keyboard.current);
            if (typing && heard?.escapeKey.wasPressedThisFrame == true) LeaveSearch(); // tuş kutuya olay olarak düşmese de çalışsın
            if (!slash) return; slash = false;
            if (!houseEdge || search == null || Typing || !GameMode.Building || Tycoon.TycoonHud.I && (Tycoon.TycoonHud.I.Blocks || Tycoon.TycoonHud.I.WindowOpen)) return;
            OpenItems(); if (drawer.style.display != DisplayStyle.None) search.Focus();
        }

        readonly Dictionary<Label, Func<string>> effects = new();
        void Cards()
        {
            Peek(null, null); cards.Clear(); pics.Clear(); prices.Clear(); effects.Clear();
            shutDrawer.style.display = houseEdge ? DisplayStyle.Flex : DisplayStyle.None;
            bool Available(string section) => Catalog.All.Exists(d => d.cat == section && GameMode.InShop(d) && (!GameMode.Locked(d) || Tycoon.ItemShop.Conditional(d)));
            if (!houseEdge)
            {
                if (TabOf(cat) == null || !Available(cat)) cat = Catalog.Categories[0];
                foreach (var (c, t) in tabOf)
                {
                    t.style.display = Available(c) ? DisplayStyle.Flex : DisplayStyle.None;
                    t.EnableInClassList("on", c == cat);
                }
                Section(cat);
                return;
            }
            foreach (var (_, _, sections) in DrawerGroups)
            {
                bool any = sections[0] == FloorsTab || Array.Exists(sections, Available);
                TabOf(sections[0]).style.display = any ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (TabOf(cat).style.display == DisplayStyle.None) cat = Catalog.Categories[0];
            nowBtn.EnableInClassList("on", onlyNow);
            if (query != "")
            {
                groupTitle.text = "Search";
                foreach (var (_, _, sections) in DrawerGroups) { TabOf(sections[0]).RemoveFromClassList("on"); foreach (var section in sections) Section(section); }
                NoCards($"No items match \"{query}\""); return;
            }
            var selected = TabOf(cat);
            if (groupTitle.text != selected.tooltip) ResetCardScroll(); // yeni kategori hep baştan başlar
            groupTitle.text = selected.tooltip;
            foreach (var (_, _, sections) in DrawerGroups)
            {
                var chip = TabOf(sections[0]);
                chip.EnableInClassList("on", chip == selected);
                if (chip == selected) foreach (var section in sections) Section(section);
            }
            NoCards("Nothing here you can buy now");
        }
        void NoCards(string why) { if (cards.childCount == 0) cards.Add(Text(why, "tray-none")); }
        void Section(string section)
        {
            if (section == FloorsTab) { FloorCards(); return; }
            if (section == WallsTab) { WallCards(); return; }
            var open = new List<ItemDef>();
            foreach (var d in Catalog.All) if (d.cat == section && GameMode.InShop(d) && !GameMode.Locked(d)) open.Add(d);
            foreach (var d in Tycoon.ItemShop.Ordered(open)) Card(d);
            // Kilitli oyunlar (ve yıldız/gece şartıyla kilitli paket eşyaları) açık kartların ardından gelir.
            if (!GameMode.ShowsLocked) return;
            foreach (var d in Catalog.All)
            {
                if (!GameMode.InShop(d) || !GameMode.Locked(d)) continue;
                bool game = Economy.IsGame(new ItemData { type = d.key }), pack = Tycoon.ItemShop.Conditional(d);
                if (!game && !pack) continue;
                if (game && section != "Masalar" && section != "Makineler") continue;
                // Sekmesi henüz açılmayan kilitli oyunlar masaların sonunda kalır.
                string target = houseEdge && TabOf(d.cat).style.display != DisplayStyle.None ? d.cat : Catalog.Categories[0];
                if (target == section) Card(d);
            }
        }
        void Card(ItemDef d)
        {
            bool shut = GameMode.Locked(d); if (!Shows(d.name, d.cat, Economy.Price(d.NewData()), shut)) return; var c = new VisualElement { userData = d.key }; c.AddToClassList("card"); var p = new VisualElement { pickingMode = PickingMode.Ignore }; p.AddToClassList("card-pic"); if (ThumbStudio.Pics.TryGetValue(d.key, out var tex)) p.style.backgroundImage = tex; else ThumbStudio.Prioritize(d.key); pics[d.key] = p; c.Add(p); if (!shut && GameMode.HouseEdge && Tycoon.ItemShop.IsNew(d)) c.Add(Text("New", "card-new")); c.Add(Text(d.name, "card-name")); if (GameMode.HouseEdge) { c.AddToClassList("fx"); Facts(c, d); } if (shut) { c.AddToClassList("shut"); var lk = new VisualElement { pickingMode = PickingMode.Ignore }; lk.AddToClassList("lock"); lk.Add(new Icon(Ico.Lock, 26)); c.Add(lk); string shutText = GameMode.LockLabel(d); c.Add(Text(shutText, shutText.Length > 16 ? "card-price card-why" : "card-price")); } else if (InStory) { float pr = Economy.Price(d.NewData()); prices[c] = pr; c.Add(Text(Economy.Money(pr), "card-price")); } Click(c, () => { Sfx.Play("click"); open = Side.None; B.BeginPlace(d); }); cards.Add(c);
        }

        /// House Edge zemin döşemeleri: kare kare satılır, seçilince salona serpilir.
        void FloorCards()
        {
            int tier = Tycoon.Decor.CurrentTier;
            foreach (int i in GameMode.FloorIds)
            {
                if (!Shows(Mats.FloorNames[i], FloorsTab, Tycoon.Decor.FloorPrice(i, tier), false)) continue;
                var c = new VisualElement { userData = "floor:" + i }; c.AddToClassList("card"); c.AddToClassList("fx");
                var p = new VisualElement { pickingMode = PickingMode.Ignore }; p.AddToClassList("card-pic"); p.AddToClassList("card-swatch");
                var mat = Mats.Floor(i); var tex = mat?.GetTexture("_BaseMap") as Texture2D;
                if (tex != null) p.style.backgroundImage = tex;
                p.style.backgroundColor = mat?.color ?? Color.gray;
                c.Add(p);
                c.Add(Text(Lang.T(Mats.FloorNames[i]), "card-name"));
                Values(c, () => Tycoon.Decor.FloorEffectText(i), "Per tile");
                c.Add(Text(Tycoon.Decor.FloorEffectText(i), "card-fx-note"));
                int price = Tycoon.Decor.FloorPrice(i, tier); prices[c] = price;
                c.Add(Text(Lang.Money(price), "card-price"));
                c.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    var lines = new List<string> { Tycoon.Decor.FloorDetail(i) };
                    if (!Tycoon.Renovation.Has(Tycoon.RenovationKind.Floor)) lines.Add("Loose boards need the New floor renovation.");
                    PeekText(c, lines);
                });
                c.RegisterCallback<PointerLeaveEvent>(_ => PeekText(null, null));
                Click(c, () => { Sfx.Play("click"); open = Side.None; if (Tycoon.Decorating.Floor == i) Tycoon.Decorating.Stop(); else Tycoon.Decorating.PickFloor(i); Refresh(); });
                cards.Add(c);
            }
        }
        /// House Edge duvar renkleri: parça parça satılır, seçilince duvarlara sürülür.
        void WallCards()
        {
            int tier = Tycoon.Decor.CurrentTier;
            var walls = GameMode.WallChoices;
            int unit = Tycoon.Decor.WallPriceAt(tier);
            for (int idx = 0; idx < walls.Length; idx++)
            {
                int i = idx; if (!Shows(Tycoon.Decor.WallName(i), WallsTab, unit, false)) continue;
                var c = new VisualElement { userData = "wall:" + i }; c.AddToClassList("card"); c.AddToClassList("fx");
                var p = new VisualElement { pickingMode = PickingMode.Ignore }; p.AddToClassList("card-pic"); p.AddToClassList("card-swatch");
                p.style.backgroundColor = Palette.Get(walls[i]);
                c.Add(p);
                c.Add(Text(Tycoon.Decor.WallName(i), "card-name"));
                Values(c, () => Tycoon.Decor.WallEffectText(i), "Per piece");
                c.Add(Text(Tycoon.Decor.WallEffectText(i), "card-fx-note"));
                prices[c] = unit;
                c.Add(Text(Lang.Money(unit), "card-price"));
                c.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    var lines = new List<string> { Tycoon.Decor.WallDetail(i) };
                    if (!Tycoon.Decor.PaintShows(W.data)) lines.Add("Outer walls need the Paint and sign renovation.");
                    PeekText(c, lines);
                });
                c.RegisterCallback<PointerLeaveEvent>(_ => PeekText(null, null));
                Click(c, () => { Sfx.Play("click"); open = Side.None; if (Tycoon.Decorating.Color == i) Tycoon.Decorating.Stop(); else Tycoon.Decorating.PickColor(i); Refresh(); });
                cards.Add(c);
            }
        }

        /// Karttaki ilk değerin sayısı: ilk çekicilik ya da konfor değeri. Yüzdeler, sınır notu ve diğer etkiler kutuda yazar.
        public static string CardEffect(string text)
        {
            foreach (var word in text.Split(' '))
                if (word.Length > 1 && (word[0] is '+' or '−' or '-') && char.IsDigit(word[1]) && !word.Contains('%')) return word.TrimEnd(',');
            return "";
        }
        /// İlk değerin adı: "Appeal +2, Comfort +1" -> "Appeal".
        public static string CardStat(string text)
        {
            foreach (var word in text.Split(' '))
                if (word.Length > 1 && (word[0] is '+' or '−' or '-') && char.IsDigit(word[1]) && !word.Contains('%'))
                {
                    string name = text.Substring(0, text.IndexOf(word)).Trim().TrimEnd(',').Trim();
                    int space = name.LastIndexOf(' ');
                    return space >= 0 ? name.Substring(space + 1) : name;
                }
            return "";
        }
        /// Çekiciliğin simgesi yıldız değil mıknatıstır: yıldız itibarındır, müşteriyi mıknatıs çeker (#904). Comfort kalp, koltuk Ico.Guest.
        public static Ico CardIcon(string text) => CardStat(text) switch
        {
            "Appeal" => Ico.Magnet, "Comfort" => Ico.Heart, "Security" => Ico.Shield, "Privacy" => Ico.Eye, _ => Ico.Star
        };
        /// Değerin ipucu: "Appeal +2" ya da "Comfort +1". Sayı yoksa null.
        public static string CardTip(string text)
        {
            string number = CardEffect(text); if (number == "") return null;
            string name = CardStat(text);
            return string.IsNullOrEmpty(name) ? number : name + " " + number;
        }
        public static string SeatTip(string count) => string.IsNullOrEmpty(count) ? null : count + (count == "1" ? " seat" : " seats");
        public static string CardSeats(ItemData data)
        {
            int seats = 0;
            foreach (var seat in Catalog.Build(data).seats)
                if (seat.kind is SeatKind.Table or SeatKind.Slot or SeatKind.Lounge or SeatKind.Bar) seats++;
            return seats > 0 ? seats.ToString() : "";
        }
        void Values(VisualElement card, Func<string> effect, string right, bool seats = false)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore }; row.AddToClassList("card-values"); card.Add(row);
            var statIcon = new Icon(Ico.Star, 21); row.Add(statIcon);
            var value = Text("", "card-fx"); row.Add(value);
            string UpdateValue()
            {
                string full = effect(), number = CardEffect(full), tip = CardTip(full);
                statIcon.Kind = CardIcon(full);
                statIcon.style.display = number == "" ? DisplayStyle.None : DisplayStyle.Flex;
                statIcon.tooltip = tip; statIcon.pickingMode = tip == null ? PickingMode.Ignore : PickingMode.Position;
                value.tooltip = tip; value.pickingMode = tip == null ? PickingMode.Ignore : PickingMode.Position;
                return number;
            }
            value.text = UpdateValue(); effects[value] = UpdateValue;
            if (right == "") return;
            string tip = seats ? SeatTip(right) : null;
            if (seats)
            {
                var guest = new Icon(Ico.Guest, 21) { tooltip = tip, pickingMode = PickingMode.Position }; row.Add(guest);
            }
            var unit = Text(right, "card-unit"); unit.tooltip = tip; unit.pickingMode = tip == null ? PickingMode.Ignore : PickingMode.Position; row.Add(unit);
        }
        void Facts(VisualElement card, ItemDef d)
        {
            var data = d.NewData();
            Values(card, () => Tycoon.VenueStats.Effects(data), CardSeats(data), true);
            if (Tycoon.ItemShop.BehaviorLine(data) is { Length: > 0 } beh) card.Add(Text(beh, "card-fx-note"));
            card.RegisterCallback<PointerEnterEvent>(_ => Peek(card, d));
            card.RegisterCallback<PointerLeaveEvent>(_ => Peek(null, null));
        }
        /// Fare dükkân kartının üstünde: ayrıntı kutusu ve salonda alan önizlemesi. null: ikisi de kalkar.
        void Peek(VisualElement card, ItemDef d)
        {
            if (d == null) { Tycoon.ItemShop.Look(null); PeekText(null, null); return; }
            bool wasNew = Tycoon.ItemShop.IsNew(d);
            Tycoon.ItemShop.Look(d);
            if (wasNew && !Tycoon.ItemShop.IsNew(d)) { card.Q(className: "card-new")?.RemoveFromHierarchy(); RefreshNew(); }
            var data = d.NewData();
            var lines = Tycoon.ItemShop.Details(data);
            lines.Insert(0, Tycoon.VenueStats.Effects(data));
            PeekText(card, lines);
        }
        /// Verilen yazılarla dükkân kartının üstünde ayrıntı kutusu açar. card ya da lines null: kutu kalkar.
        void PeekText(VisualElement card, IEnumerable<string> lines)
        {
            tip?.RemoveFromHierarchy(); tip = null;
            if (card == null || lines == null) return;
            var box = Panel("card-tip", GameMode.HouseEdge && Tycoon.TycoonHud.I ? Tycoon.TycoonHud.I.Tips : null); /* bütün ipuçları en üst katta: Open doors düğmesinin arkasında kalmaz (#977, #1156) */ box.AddToClassList("he-peek"); box.pickingMode = PickingMode.Ignore;
            bool any = false;
            foreach (var s in lines) { if (string.IsNullOrEmpty(s)) continue; any = true; box.Add(Text(s, "card-tip-text")); }
            if (!any) { box.RemoveFromHierarchy(); return; }
            tip = box;
            var r = root.WorldToLocal(card.worldBound); float w = root.resolvedStyle.width;
            tip.style.bottom = root.resolvedStyle.height - drawer.layout.yMin + 8; tip.style.left = r.xMin;
            tip.RegisterCallback<GeometryChangedEvent>(_ => box.style.left = Mathf.Clamp(r.center.x - box.layout.width / 2, 20, Mathf.Max(20, w - box.layout.width - 20)));
        }

        // ---------- dükkân şeridi ve bildirim (#675) ----------
        const float CardStep = 192, DrawerPad = 28, DrawerEdge = 20, DrawerLeft = 110; // solda ray durur (#828)
        /// Çekmecenin sol kenarı ve genişliği. Kart sayısına, başlığa ve sağ panele bakmaz: seçim değişince yerinden oynamaz (#1211). Yüksekliği Hud.uss'te sabittir.
        public static (float left, float width) DrawerSpan(float screen) => (DrawerLeft, screen - DrawerLeft - DrawerEdge);
        /// Bildirim seçili eşyanın düğmelerine binecekse onların altına iner. bar: düğmelerin yeri, yoksa boş.
        public static float ToastTop(float top, Rect say, Rect bar) => bar.height > 0 && say.xMin < bar.xMax + 8 && say.xMax > bar.xMin - 8 && top < bar.yMax + 8 && top + say.height > bar.yMin - 8 ? bar.yMax + 8 : top;
        float lastFitW = -1f, lastToastTop = float.NaN;
        bool lastFitDrawer, lastFitHouseEdge;
        void Fit()
        {
            string theme = houseEdge ? Tycoon.GaugeInfo.VenueTheme(Tycoon.Game.I?.Venue?.tier ?? 1) : null;
            if (theme != drawerTheme)
            {
                if (drawerTheme != null) root.RemoveFromClassList(drawerTheme);
                if (theme != null) root.AddToClassList(theme);
                drawerTheme = theme;
            }
            if (!houseEdge)
            {
                if (lastFitHouseEdge)
                {
                    lastFitHouseEdge = false; lastFitW = -1f; lastToastTop = float.NaN;
                    drawer.style.left = drawer.style.width = StyleKeyword.Null; toast.style.top = StyleKeyword.Null; Bar(true);
                }
                return;
            }
            lastFitHouseEdge = true;
            bool drawerVis = drawer.style.display != DisplayStyle.None;
            float rw = root.resolvedStyle.width;
            if (drawerVis)
            {
                if (!lastFitDrawer || !Mathf.Approximately(rw, lastFitW))
                {
                    lastFitDrawer = true; lastFitW = rw;
                    var (left, width) = DrawerSpan(rw); drawer.style.left = left; drawer.style.width = width; drawer.style.right = StyleKeyword.Auto;
                    Bar(cards.childCount * CardStep + DrawerPad > width);
                }
            }
            else
            {
                lastFitDrawer = false;
                if (tip != null) Peek(null, null);
            }
            if (toast.ClassListContains("show") || toast.resolvedStyle.opacity > .01f)
            {
                float tt = ToastTop(ToastRest, root.WorldToLocal(toastIn.worldBound), floating.style.display == DisplayStyle.None ? Rect.zero : floating.layout);
                if (!Mathf.Approximately(tt, lastToastTop)) { lastToastTop = tt; toast.style.top = tt; }
            }
        }
        /// Kartların hepsi sığıyorsa kaydırma çubuğu hiç çizilmez: şerit daralırken bir an çıkıp öyle kalıyordu.
        void Bar(bool needed) { var v = needed ? ScrollerVisibility.Auto : ScrollerVisibility.Hidden; if (cardScroll.horizontalScrollerVisibility != v) cardScroll.horizontalScrollerVisibility = v; }
        void ResetCardScroll()
        {
            if (cardScroll == null) return;
            cardScroll.scrollOffset = Vector2.zero;
            if (cardScroll.horizontalScroller != null) cardScroll.horizontalScroller.value = 0;
        }
        const float ToastRest = 152;

        // ---------- sağ panel ----------
        void Head(string t, Action close) { var h = new VisualElement(); h.AddToClassList("side-head"); h.Add(Text(t, "side-title")); var x = new VisualElement(); x.AddToClassList("x"); x.Add(new Icon(Ico.Close, 18)); Click(x, close); h.Add(x); side.Add(h); }
        void Group(string t) => Group(side, t);
        void Group(VisualElement parent, string t) => parent.Add(Text(t, "group"));

        void Stepper(string name, float val, float min, float max, float step, Func<float, string> fmt, Action<float> set)
        {
            Group(name); var r = new VisualElement(); r.AddToClassList("stepper"); float Snap(float v) => Mathf.Clamp(Mathf.Round((v - min) / step) * step + min, min, max); var v = Text(fmt(val), "step-val"); var fill = new VisualElement { pickingMode = PickingMode.Ignore }; fill.AddToClassList("bar-fill"); float now = val; void Show() { v.text = fmt(now); fill.style.width = Length.Percent(max > min ? 100 * (now - min) / (max - min) : 0); }
            void Go(float x) { x = Snap(x); if (Mathf.Abs(x - now) < 1e-4f) return; now = x; Show(); set(x); }
            var a = Btn(null, "−", () => Go(now - step), null, "step"); var b = Btn(null, "+", () => Go(now + step), null, "step"); var mid = new VisualElement(); mid.AddToClassList("step-mid"); var bar = new VisualElement(); bar.AddToClassList("bar"); var line = new VisualElement { pickingMode = PickingMode.Ignore }; line.AddToClassList("bar-line"); line.Add(fill); bar.Add(line); mid.Add(v); mid.Add(bar);
            void At(Vector2 lp) => Go(min + Mathf.Clamp01(lp.x / Mathf.Max(1, bar.resolvedStyle.width)) * (max - min));
            bar.RegisterCallback<PointerDownEvent>(e => { bar.CapturePointer(e.pointerId); dragBar = true; At(e.localPosition); }); bar.RegisterCallback<PointerMoveEvent>(e => { if (bar.HasPointerCapture(e.pointerId)) At(e.localPosition); }); bar.RegisterCallback<PointerUpEvent>(e => { bar.ReleasePointer(e.pointerId); dragBar = false; Refresh(); });
            r.Add(a); r.Add(mid); r.Add(b); side.Add(r); Show();
        }
        bool dragBar;

        void Swatches(string name, Pal[] cols, int cur, Action<int> set) => Swatches(side, name, cols, cur, set);
        void Swatches(VisualElement parent, string name, Pal[] cols, int cur, Action<int> set) { Group(parent, name); var r = new VisualElement(); r.AddToClassList("wrap"); for (int i = 0; i < cols.Length; i++) { int k = i; var s = new VisualElement(); s.AddToClassList("sw"); s.EnableInClassList("on", i == cur); var col = Palette.Get(cols[i]); s.style.backgroundColor = col; if (i == cur) { var tick = new Icon(Ico.Check, 16); tick.AddToClassList("sw-tick"); float lum = col.r * 0.299f + col.g * 0.587f + col.b * 0.114f; tick.style.color = lum > 0.62f ? (Color)new Color32(0x16, 0x1E, 0x28, 255) : Color.white; s.Add(tick); } if (GameMode.HouseEdge) s.tooltip = Palette.NameOf(cols[i]); Click(s, () => { Sfx.Play("click"); set(k); }); r.Add(s); } parent.Add(r); }
        void Options(string name, string[] opts, int cur, Action<int> set) => Options(side, name, opts, cur, set);
        void Options(VisualElement parent, string name, string[] opts, int cur, Action<int> set) { Group(parent, name); var r = new VisualElement(); r.AddToClassList("wrap"); for (int i = 0; i < opts.Length; i++) { int k = i; var o = new Label(Lang.T(opts[i])); o.AddToClassList("opt"); o.EnableInClassList("on", i == cur); Click(o, () => { Sfx.Play("click"); set(k); }); r.Add(o); } parent.Add(r); }
        static string M(float v) => v.ToString("0.0#", Lang.English ? System.Globalization.CultureInfo.InvariantCulture : System.Globalization.CultureInfo.GetCultureInfo("tr-TR")) + " m"; static string Pct(float v) => Lang.English ? Mathf.RoundToInt(v * 100) + "%" : "%" + Mathf.RoundToInt(v * 100);

        /// Dükkân düğmesindeki "New" rozeti: bakılmamış yeni açılmış paket eşyası varsa gündüz görünür.
        void RefreshNew()
        {
            if (shopNew == null) return;
            shopNew.style.display = GameMode.HouseEdge && GameMode.Building && Tycoon.ItemShop.AnyNew ? DisplayStyle.Flex : DisplayStyle.None;
        }

        void Refresh()
        {
            if (root == null || dragBar) return;
            bool drawerVisible = DrawerOn && B.mode != BuildController.Mode.Move;
            if (drawerVisible)
            {
                foreach (var (e, pr) in prices) e.EnableInClassList("poor", pr > GameMode.Cash + .5f);
                foreach (var (l, say) in effects) l.text = say();
            }
            bItems.EnableInClassList("on", drawerOpen); RefreshNew(); drawer.style.display = drawerVisible ? DisplayStyle.Flex : DisplayStyle.None; bUndo.EnableInClassList("off", !W.CanUndo); bRedo.EnableInClassList("off", !W.CanRedo); bWalls.EnableInClassList("on", W.WallsDown); bSnap.EnableInClassList("on", B.snap); var d = B.Current; if (d != null || B.GroupCount > 0) open = Side.None; bRoom.EnableInClassList("on", open == Side.Room); bPeople.EnableInClassList("on", open == Side.People);
            MarkCards();
            side.Clear(); bool decorSide = GameMode.HouseEdge && d == null && Tycoon.Decorating.On; bool sideOn = d != null || open != Side.None || decorSide; sideBox.style.display = sideOn ? DisplayStyle.Flex : DisplayStyle.None; string now = d != null ? d.type + d.id : decorSide ? $"decor:{Tycoon.Decorating.Floor}:{Tycoon.Decorating.Color}" : open.ToString(); if (now != sideOf) { sideOf = now; sideScroll.scrollOffset = Vector2.zero; lookOpen = false; } if (!GameMode.HouseEdge) drawer.style.right = sideOn ? 366 : 20; if (d != null) ItemPanel(d); else if (decorSide) DecorBrushPanel(); else if (open == Side.Room) RoomPanel(); else if (open == Side.People) PeoplePanel(); bool card = GameMode.HouseEdge && d != null; sideBox.EnableInClassList("he-item", card); if (card && B.mode == BuildController.Mode.Idle && B.selected != null) Tycoon.ItemCard.Sync(floating, d); sItem.text = W.data.items.Count.ToString(); sRoom.text = $"{W.data.room.w:0} × {W.data.room.d:0} m";
        }

        /// Elde tutulan eşyanın ya da fırçanın kartı çerçevelidir.
        void MarkCards()
        {
            var d = B.Current; string floorKey = "floor:" + Tycoon.Decorating.Floor, wallKey = "wall:" + Tycoon.Decorating.Color;
            foreach (var c in cards.Children())
            {
                string k = (string)c.userData;
                bool on = B.mode == BuildController.Mode.Place && d != null && k == d.type;
                if (Tycoon.Decorating.On && (k == floorKey || k == wallKey)) on = true;
                c.EnableInClassList("on", on);
            }
        }
        float cardCash = float.NaN;
        /// Kasa değişince kartların soluk hâli ve "Available now" süzgeci tazelenir (#1332). Sağ panele dokunulmaz: yarım kalan soru kapanmasın.
        void FollowCash()
        {
            if (!houseEdge || !DrawerOn || cardCash == GameMode.Cash) return;
            cardCash = GameMode.Cash;
            if (onlyNow) { Cards(); MarkCards(); }
            foreach (var (e, pr) in prices) e.EnableInClassList("poor", pr > cardCash + .5f);
        }

        static bool Turns(ItemDef def) => !GameMode.HouseEdge || Tycoon.FixedSize.Turns(def);
        void ItemPanel(ItemData d)
        {
            var def = Catalog.Get(d.type); Head(def.name, () => { if (B.mode != BuildController.Mode.Idle) B.Cancel(); else B.Select(null); }); bool sized = !GameMode.HouseEdge; /* House Edge'de boy ve koltuk ürünle sabittir (FixedSize) */ bool card = GameMode.HouseEdge; /* kartta döndür ve sat eşyanın üstündeki çubuktadır (#904) */ if (!card && Turns(def)) { Group(def.wall ? "Eğim" : "Yön"); var r = new VisualElement(); r.AddToClassList("row"); r.Add(Btn(Ico.Left, "Sola", () => B.Rotate(-1), null, "big-turn")); r.Add(Btn(Ico.Right, "Sağa", () => B.Rotate(1), null, "big-turn")); side.Add(r); } if (InStory && !(card && (B.mode != BuildController.Mode.Place || d.id != 0 /* kutudan çıkan yeniden ödenmez (#974) */))) { var pr = new VisualElement(); pr.AddToClassList("price-row"); bool own = B.mode != BuildController.Mode.Place; pr.Add(Text(own ? "Satarsan" : "Fiyat", "hint-text")); pr.Add(Text(Economy.Money(own ? Economy.Worth(d) : Economy.Price(d)), "hint-text")); side.Add(pr); }
            if (card) Tycoon.ItemCard.Gain(side, d); // kazanç başlığın hemen altında (#904)
            if (GameMode.HouseEdge) foreach (var s in Tycoon.Game.I.Systems) s.ItemPanel(d, side);
            if (sized && def.len != null) Stepper(def.len.label, d.len, def.len.min, def.len.max, def.len.step, def.len.step >= 1 ? v => v.ToString("0") : M, v => B.Edit(x => x.len = v, "len")); if (sized && def.wid != null) Stepper(def.wid.label, d.wid, def.wid.min, def.wid.max, def.wid.step, M, v => B.Edit(x => x.wid = v, "wid"));
            if (sized && def.seatsAdjustable) { var b = Catalog.Build(d); int n = 0; foreach (var s in b.seats) if (s.kind is SeatKind.Table or SeatKind.Bar or SeatKind.Lounge) n++; int min = def.key is "round" or "bar" ? 0 : 1; Stepper("Oturacak yer", n, min, b.maxSeats, 1, v => v.ToString("0"), v => B.Edit(x => x.seats = (int)v, "seats")); }
            var (soft, hard) = Economy.Rule(d.type); if (Story.Rise && soft != "") { Options("Masa kuralı", new[] { "Cömert", "Sert" }, d.rule, i => { B.Edit(x => x.rule = i, "rule"); Refresh(); }); side.Add(Text(d.rule == 0 ? soft : hard, "rule-say")); }
            if (sized && !def.partition) Stepper("Genel boy", d.scale, .7f, 1.5f, .05f, Pct, v => B.Edit(x => x.scale = v, "scale")); if (def.wall) Stepper("Yerden yükseklik", d.h, .2f, 2.7f, .05f, M, v => B.Edit(x => x.h = v, "h"));
            if (card)
            {
                bool twins = B.HasTwins;
                if (def.variants != null || def.a != null || def.b != null || twins)
                {
                    var look = Tycoon.ItemCard.LookSection(side, lookOpen, open => lookOpen = open);
                    if (def.variants != null) Options(look, def.variantLabel, def.variants, d.variant, i => { B.Edit(x => x.variant = i, "var"); });
                    bool mixed = def.key == "slot" && d.variant == 4;
                    if (def.a != null && !mixed) Swatches(look, def.a.label, def.a.options, d.colA, i => B.Edit(x => x.colA = i, "a"));
                    if (def.b != null) Swatches(look, def.b.label, def.b.options, d.colB, i => B.Edit(x => x.colB = i, "b"));
                    if (twins) ApplyAll(look, d);
                }
                Tycoon.ItemCard.Compact(side);
            }
            else
            {
                if (def.variants != null) Options(def.variantLabel, def.variants, d.variant, i => { B.Edit(x => x.variant = i, "var"); }); bool mixed = def.key == "slot" && d.variant == 4; if (def.a != null && !mixed) Swatches(def.a.label, def.a.options, d.colA, i => B.Edit(x => x.colA = i, "a")); if (def.b != null) Swatches(def.b.label, def.b.options, d.colB, i => B.Edit(x => x.colB = i, "b"));
                if (B.HasTwins) ApplyAll(side, d);
            }
        }
        void ApplyAll(VisualElement parent, ItemData d)
        {
            if (!B.HasTwins) return;
            string to = "all " + Tycoon.ItemNames.Plural(d); var all = Btn(null, "Apply to " + to, () => { if (B.ApplyToAll() > 0) Toast("Applied to " + to, true); }, null, "decor-btn apply-all"); all.EnableInClassList("off", B.Twins().Count == 0); parent.Add(all);
        }

        void RoomPanel()
        {
            var r = W.data.room; Head("Salon", ClosePanels); var min = W.MinRoom(); RoomData Copy() => new() { w = W.data.room.w, d = W.data.room.d, wall = W.data.room.wall, wood = W.data.room.wood, floor = W.data.room.floor, look = W.data.room.look, book = W.data.room.book, basis = W.data.room.basis }; void Set(Action<RoomData> f, string key) { B.RememberFor(key); var c = Copy(); f(c); W.SetRoom(c, false); }
            void Size(string n, float val, float lo, Action<RoomData, float> put, string key) => Stepper(n, val, 6, 30, 1, M, v => { if (v < lo) { Toast("Eşyalar dışarıda kalıyor. Önce onları içeri al."); v = lo; } float k = Mathf.Min(v, 30); if (InStory) { var t = Copy(); put(t, k); if (!Story.I.Afford(t)) { Toast("Kasada bu kadar para yok"); Refresh(); return; } } Set(c => put(c, k), key); IsoCamera.I.Frame(); });
            if (GameMode.CanResizeRoom) { Size("En", r.w, min.x, (c, v) => c.w = v, "rw"); Size("Boy", r.d, min.y, (c, v) => c.d = v, "rd"); } if (!GameMode.HouseEdge) { Options("Zemin", GameMode.FloorChoices, r.floor, i => Set(c => c.floor = i, "rf")); Swatches("Duvar rengi", GameMode.WallChoices, r.wall, i => Set(c => c.wall = i, "rc")); Swatches("Duvar ahşabı", Palette.Woods, r.wood, i => Set(c => c.wood = i, "rh")); }
        }

        /// House Edge: seçili zemin ya da duvar fırçası (Decorating). Kartlar dükkândan seçilir, burada toplu uygulanır.
        void DecorBrushPanel()
        {
            void Need(Tycoon.RenovationKind kind, string what)
            {
                var def = Tycoon.Renovation.Of(kind);
                side.Add(Text($"{what} the {def.name} renovation ({Lang.Money(Tycoon.Game.I.Find<Tycoon.Renovation>()?.Price(def) ?? def.price)})", "decor-note"));
                var b = Btn(Ico.Wrench, "Open Venue", () => { ClosePanels(); Tycoon.TycoonHud.I.Press("Venue"); });
                b.AddToClassList("decor-btn");
                side.Add(b);
            }
            bool wall = Tycoon.Decorating.Color >= 0;
            int floor = Mathf.Clamp(Tycoon.Decorating.Floor, 0, Mats.FloorNames.Length - 1);
            int color = Mathf.Clamp(Tycoon.Decorating.Color, 0, GameMode.WallChoices.Length - 1);
            string title = wall ? Tycoon.Decor.WallName(color) : Lang.T(Mats.FloorNames[floor]);
            Head(title, () => { Tycoon.Decorating.Stop(); Refresh(); });
            side.Add(Text(wall ? Tycoon.Decor.WallDetail(color) : Tycoon.Decor.FloorDetail(floor), "decor-detail"));
            side.Add(Text("Appeal draws guests, Comfort raises mood.", "decor-detail"));
            int stars = Tycoon.VenueStats.StyleStars();
            if (stars > 0) side.Add(Text($"Decor style: {stars}/{Tycoon.VenueStats.MaxStyleStars} stars (+{Mathf.RoundToInt((Tycoon.VenueStats.StyleFactor() - 1) * 100)}% VIPs)", "decor-note"));
            if (!wall && !Tycoon.Renovation.Has(Tycoon.RenovationKind.Floor)) Need(Tycoon.RenovationKind.Floor, "Loose boards need");
            if (wall && !Tycoon.Decor.PaintShows(W.data)) Need(Tycoon.RenovationKind.Paint, "Outer walls need");
            Group("Apply to all");
            int allCost = Tycoon.Decorating.WholeVenuePrice();
            if (allCost > 0)
            {
                var b = Btn(null, $"Whole venue, {Lang.Money(allCost)}", () => { Tycoon.Decorating.BuyWholeVenue(); Refresh(); }, null, "decor-btn whole-venue");
                b.EnableInClassList("off", allCost > GameMode.Cash);
                side.Add(b);
            }
            else side.Add(Text("Whole venue already matches", "decor-detail"));
            var rooms = new List<VisualElement>();
            int areaCount = 0;
            foreach (var (room, _) in Tycoon.Decor.Areas(W.data))
            {
                areaCount++;
                int cost = Tycoon.Decorating.WholePrice(room);
                if (cost <= 0) continue;
                var b = Btn(null, $"{Tycoon.Decor.Name(room)}, {Lang.Money(cost)}", () => { Tycoon.Decorating.Buy(room); Refresh(); }, null, "decor-btn");
                b.EnableInClassList("off", cost > GameMode.Cash);
                rooms.Add(b);
            }
            if (areaCount > 1 && rooms.Count > 0)
            {
                Group("Or one room");
                foreach (var b in rooms) side.Add(b);
            }
            side.Add(Text(Tycoon.Decorating.Spent, "decor-detail"));
        }

        void PeoplePanel()
        {
            var p = W.data.people; Head("İnsanlar", ClosePanels); void S(string n, float v, float a, float b, float st, Func<float, string> f, Action<float> set) => Stepper(n, v, a, b, st, f, x => { set(x); W.TouchPeople(); }); string N(float v) => v.ToString("0"); if (InStory) { S($"{(Story.Rise ? "Çaycı" : "Garson")}, gecelik {Economy.Money(Economy.Wage(Role.Waiter))}", p.waiters, 0, 8, 1, N, v => p.waiters = (int)v); S($"{(Story.Rise ? "Kapıdaki adam" : "Güvenlik")}, gecelik {Economy.Money(Economy.Wage(Role.Guard))}", p.guards, 0, 8, 1, N, v => p.guards = (int)v); return; }
            S("Misafir sayısı", p.guests, 0, 60, 1, N, v => p.guests = (int)v); S("Garson", p.waiters, 0, 8, 1, N, v => p.waiters = (int)v); S("Güvenlik", p.guards, 0, 8, 1, N, v => p.guards = (int)v); S("Yürüme hızı", p.speed, .4f, 2.4f, .1f, v => Pct(v / 1.1f), v => p.speed = v); S("Adım sıklığı", p.step, .6f, 1.6f, .1f, Pct, v => p.step = v); S("Kol sallama", p.arms, 0, 2, .1f, Pct, v => p.arms = v); S("Yaylanma", p.bounce, 0, 2.5f, .1f, Pct, v => p.bounce = v); S("Boy", p.height, .8f, 1.3f, .05f, Pct, v => p.height = v); S("Kafa büyüklüğü", p.head, .7f, 1.5f, .05f, Pct, v => p.head = v);
        }

        void Help() { help = Panel("help"); help.style.display = DisplayStyle.None; HelpRows(); }
        void HelpRows()
        {
            help.Clear(); var h = new VisualElement(); h.AddToClassList("side-head"); h.Add(Text("Nasıl oynanır?", "side-title")); var x = new VisualElement(); x.AddToClassList("x"); x.Add(new Icon(Ico.Close, 18)); Click(x, ClosePanels); h.Add(x); help.Add(h);
            help.EnableInClassList("wide", GameMode.HouseEdge); if (GameMode.HouseEdge) { Tycoon.TycoonHud.FillHelp(help); return; }
            foreach (var (k, t) in Story.Rise ? new[] { ("Amaç", "7. gecenin sabahında Rıza’ya 4.000 $ öde"), ("Gündüz", "Masa al, odayı kur, adam tut"), ("L", "Işığı kapat ya da aç; devriye kapıdayken içerisi karanlık olmalı"), ("İtibar", "Yükseldikçe daha çok müşteri gelir; cömert masa ve çay artırır"), ("Isı", "Dolarsa baskın olur; Haydar’a zarf düşürür"), ("Masaya tıkla", "Kazancı gör, kuralı değiştir"), ("Misafire tıkla", "Ne kazandığını gör, gerekirse dışarı at"), ("Q / E", "Eşyayı sola / sağa çevir"), ("Boşluk", "Durdur ya da devam et") } : InStory ? new[] { ("Amaç", "7. gecenin sonunda kasada 10.000 $ olsun"), ("Gündüz", "Eşya al, salonu kur, personel tut"), ("Kapıyı aç", "Gece başlar, misafirler oynar"), ("Hileler", "Daha çok kazandırır; müfettiş masadayken açıksa ceza yersin"), ("H", "Bütün hileleri kapat"), ("Misafire tıkla", "Ne kazandığını gör, gerekirse dışarı at"), ("Q / E", "Eşyayı sola / sağa çevir"), ("Sağ tuşla sürükle, tekerlek", "Kamerayı kaydır, yakınlaş"), ("Boşluk", "Durdur ya da devam et") } : new[] { ("Sol tık", "Eşyayı koy ya da seç"), ("Basılı tutup sürükle", "Eşyayı taşı"), ("Q / E", "Sola / sağa çevir (Shift ile daha ince)"), ("Shift + tık", "Aynı eşyadan art arda koy"), ("Sağ tık ya da Esc", "Vazgeç"), ("Delete", "Seçili eşyayı sil"), ("Ctrl + D", "Kopyala"), ("Ctrl + Z / Ctrl + Y", "Geri al / ileri al"), ("G", "Izgaraya oturtmayı aç ya da kapat"), ("Sağ tuşla sürükle, WASD", "Kamerayı kaydır"), ("Tekerlek", "Yakınlaş ya da uzaklaş"), ("Z / X, F", "Kamerayı çevir, salonu sığdır"), ("V", "Duvarları indir ya da kaldır"), ("Boşluk", "İnsanları durdur ya da devam ettir") }) { var r = new VisualElement(); r.AddToClassList("help-row"); r.Add(Text(k, "help-key")); r.Add(Text(t, "help-text")); help.Add(r); }
        }

        /// Oyun modu ya da gece/gündüz değişince hangi panellerin görüneceğini ayarlar.
        public void ModeChanged()
        {
            if (root == null) return; if (english != Lang.English || houseEdge != GameMode.HouseEdge) Build(); static void On(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; bool free = !GameMode.HouseEdge && (!Story.I || Story.I.phase == Story.Phase.Off), full = GameMode.FullScreen, build = GameMode.Building; open = Side.None; help.style.display = DisplayStyle.None; On(stats, free); On(topR, !full); topR.EnableInClassList("he-tools", GameMode.HouseEdge); On(dockL, !full && (!houseEdge || build)); On(dockR, !full); foreach (var e in new[] { bUndo, bRedo, bUndoSep }) On(e, build); foreach (var e in new[] { bSample, bClear }) On(e, free); foreach (var e in new[] { bItems, bRoom, bPeople }) On(e, build); if (GameMode.HouseEdge) { On(bPeople, false); On(bRoom, false); } On(bPhoto, GameMode.HouseEdge && !full); On(bSnap, GameMode.HouseEdge && build); bDoor.tooltip = GameMode.HouseEdge ? "Pause menu" : Lang.T("Ana menü"); Cards(); Refresh(); IsoCamera.I.Frame();
        }
        public void SetPhotoHidden(bool hide) { if (root != null) root.style.display = hide ? DisplayStyle.None : DisplayStyle.Flex; }
        public void Relayout() { if (root != null) Refresh(); }
        /// Dükkânın kilitleri değişti (kameranın şartı, #993): kartlar yeniden dizilir.
        public void Restock() { if (root == null || !houseEdge) return; Cards(); Refresh(); }

        public void Toast(string t, bool info = false) { PlaceToast(); toastIn.text = Lang.T(t); toastIn.EnableInClassList("info", info); toast.AddToClassList("show"); toastUntil = Time.unscaledTime + 2.6f; }

        /// House Edge'de bildirim açık pencerenin önüne geçer. Eski modlarda yerinde, yardım penceresinin altında kalır.
        void PlaceToast()
        {
            var front = GameMode.HouseEdge && Tycoon.TycoonHud.I ? Tycoon.TycoonHud.I.Front : null;
            if (toast.parent == (front ?? root)) return;
            if (front != null) front.Add(toast); else root.Insert(root.IndexOf(help), toast);
        }
        /// Görünen bildirim şeridinin ekrandaki yeri, yoksa boş (#637).
        public Rect ToastBox => toast?.panel != null && (toast.ClassListContains("show") || toast.resolvedStyle.opacity > .01f) && toastIn.worldBound.height > 0 ? toastIn.worldBound : Rect.zero;

        VisualElement selectionBox;
        public void SelectionBox(Rect? screen)
        {
            if (screen == null) { selectionBox?.RemoveFromHierarchy(); selectionBox = null; return; }
            if (selectionBox == null) {
                selectionBox = Tycoon.TycoonHud.Box("selection-box", root);
                var s = selectionBox.style;
                s.position = Position.Absolute;
                s.backgroundColor = new Color(1, .84f, .42f, .12f);
                s.borderTopWidth = s.borderBottomWidth = s.borderLeftWidth = s.borderRightWidth = 2;
                s.borderTopColor = s.borderBottomColor = s.borderLeftColor = s.borderRightColor = new Color(1, .84f, .42f);
            }
            var r = screen.Value;
            Vector2 Panel(float x, float y) => root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(x, Screen.height - y)));
            var a = Panel(r.xMin, r.yMax); var b = Panel(r.xMax, r.yMin);
            selectionBox.style.left = a.x; selectionBox.style.top = a.y;
            selectionBox.style.width = b.x - a.x; selectionBox.style.height = b.y - a.y;
        }

        void Hints(string key) { if (hintKey == key) return; hintKey = key; hintIn.Clear(); hint.style.display = DisplayStyle.None; }
        void Hints(string key, string k0, string v0) { if (hintKey == key) return; hintKey = key; hintIn.Clear(); hint.style.display = DisplayStyle.Flex; AddHint(k0, v0, true); }
        void Hints(string key, string k0, string v0, string k1, string v1) { if (hintKey == key) return; hintKey = key; hintIn.Clear(); hint.style.display = DisplayStyle.Flex; AddHint(k0, v0, true); AddHint(k1, v1, false); }
        void Hints(string key, string k0, string v0, string k1, string v1, string k2, string v2) { if (hintKey == key) return; hintKey = key; hintIn.Clear(); hint.style.display = DisplayStyle.Flex; AddHint(k0, v0, true); AddHint(k1, v1, false); AddHint(k2, v2, false); }
        void Hints(string key, string k0, string v0, string k1, string v1, string k2, string v2, string k3, string v3) { if (hintKey == key) return; hintKey = key; hintIn.Clear(); hint.style.display = DisplayStyle.Flex; AddHint(k0, v0, true); AddHint(k1, v1, false); AddHint(k2, v2, false); AddHint(k3, v3, false); }
        void Hints(string key, string k0, string v0, string k1, string v1, string k2, string v2, string k3, string v3, string k4, string v4) { if (hintKey == key) return; hintKey = key; hintIn.Clear(); hint.style.display = DisplayStyle.Flex; AddHint(k0, v0, true); AddHint(k1, v1, false); AddHint(k2, v2, false); AddHint(k3, v3, false); AddHint(k4, v4, false); }
        void AddHint(string k, string v, bool first) { if (k != "") { var kl = Text(k, "key"); if (first) kl.AddToClassList("first"); hintIn.Add(kl); } hintIn.Add(Text(v, "hint-text")); }

        Vector2 lastPickMouse = new(float.NaN, float.NaN);
        bool lastSqueezed, lastPinned, lastFloatOn, lastSpotOn, lastGroupOn, lastTurns;
        float lastSideRoom = -1f, lastSpotX = float.NaN, lastSpotY = float.NaN, lastPutX = float.NaN, lastPutY = float.NaN;
        VisualElement lastPutBar;

        void Update()
        {
            if (root?.panel == null) return; SearchKeys(); KeyTips(); FollowCash(); var m = Mouse.current;
            if (m != null)
            {
                var sp = m.position.ReadValue();
                var pp = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(sp.x, Screen.height - sp.y));
                PointerOverUI = root.panel.Pick(pp) != null || dragBar;
            }
            if (Time.unscaledTime > toastUntil) toast.RemoveFromClassList("show");
            if (!GameMode.HouseEdge && Time.frameCount % 15 == 0) { sGuest.text = Crowd.I.Count(Role.Guest).ToString(); sSeat.text = Crowd.I.SeatedGuests.ToString(); }
            if (Tycoon.Decorating.On) { string say = $"{Tycoon.Decorating.Text}. {Tycoon.Decorating.Spent}"; Hints("decor" + say, "", say, "Esc", "vazgeç"); }
            else if (B.GroupCount > 0) {
                if (B.problem != null) Hints("bad" + B.problem, "", B.problem, "Esc", "Cancel");
                else if (B.CopyAsked) Hints("copy" + B.CopyCost, "", $"Copy {B.CopyCount} {(B.CopyCount == 1 ? "item" : "items")} for {Lang.Money(B.CopyCost)}", "Click", "buy", "Right click", "cancel");
                else if (B.WallLeft) Hints("groupwall" + B.GroupCount, "", $"{B.GroupCount} items. {BuildController.WallAlone}", "Drag", "move", RotateKeys, "rotate", "Ctrl+D", "copy", SellKey, "sell");
                else Hints("group" + B.GroupCount, "", $"{B.GroupCount} items", "Drag", "move", RotateKeys, "rotate", "Ctrl+D", "copy", SellKey, "sell");
            } else if (B.mode == BuildController.Mode.Idle) { if (GameMode.HouseEdge && B.selected) Hints("he-sel"); else if (B.selected && !Turns(B.selected.def)) Hints("hang", "Sürükle", "taşı", "Del", "sil"); else if (B.selected) Hints("sel", "Q", "sola", "E", "sağa çevir", "Sürükle", "taşı", "Del", "sil"); else Hints("idle"); } else if (B.problem != null) Hints("bad" + B.problem, "", B.problem, LeftKey, "sola", RightKey, "sağa çevir", "Esc", "vazgeç"); else if (B.mode == BuildController.Mode.Place && B.BoxLeft > 0) Hints("box" + B.BoxLeft, "Click", "place", RotateKeys, "rotate", "Esc", $"stop, {B.BoxLeft} more in the box"); else if (B.mode == BuildController.Mode.Place) Hints("place", "Sol tık", "koy", LeftKey, "sola", RightKey, "sağa çevir", "Shift + tık", "art arda koy", "Esc", "vazgeç"); else Hints("move", "", "Bırakmak için yer seç", LeftKey, "sola", RightKey, "sağa çevir", "Esc", "vazgeç");
        }

        /// Dükkân kartının üstüne gelinen eşyanın salondaki en iyi boş yerini söyler (ZoneView). Yer ekranın ya da şeridin arkasındaysa yazı kenarda durur.
        void SpotTag()
        {
            var at = DrawerOn ? Tycoon.ZoneView.Best : null;
            bool on = at != null;
            if (on != lastSpotOn) { lastSpotOn = on; spotTag.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; }
            if (at is not { } p || !(spotTag.layout.width > 1)) return;
            var sp = IsoCamera.I.cam.WorldToScreenPoint(p);
            var pp = root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(sp.x, Screen.height - sp.y)));
            var spot = TagPlace(pp, spotTag.layout.size, new Rect(10, 100, root.resolvedStyle.width - 20, DockTop - 110), tip?.layout ?? Rect.zero);
            if (!Mathf.Approximately(spot.x, lastSpotX) || !Mathf.Approximately(spot.y, lastSpotY))
            {
                lastSpotX = spot.x; lastSpotY = spot.y;
                spotTag.style.left = spot.x; spotTag.style.top = spot.y;
            }
        }
        /// Yazının sol üst köşesi: gösterdiği noktanın üstünde, ekranın içinde; ayrıntı kutusuna binecekse onun üstünde.
        public static Vector2 TagPlace(Vector2 at, Vector2 size, Rect inside, Rect box)
        {
            var r = new Rect(Mathf.Clamp(at.x - size.x / 2, inside.xMin, inside.xMax - size.x), Mathf.Clamp(at.y - size.y, inside.yMin, inside.yMax - size.y), size.x, size.y);
            if (box.height > 0 && r.Overlaps(box)) r.y = Mathf.Max(inside.yMin, box.yMin - size.y - 6);
            return r.position;
        }

        /// Toplu seçimin çubuğu: seçilenlerin ortasında, en üsttekinin üstünde. Sürüklerken ve kopya beklerken çıkmaz (#1160).
        void GroupBar()
        {
            if (groupBar == null) return;
            bool on = B.GroupCount > 1 && !B.GroupDragged && !B.CopyAsked;
            if (on != lastGroupOn) { lastGroupOn = on; groupBar.style.display = on ? DisplayStyle.Flex : DisplayStyle.None; }
            if (!on) return;
            float left = float.MaxValue, right = float.MinValue, top = float.MaxValue;
            foreach (var p in B.Group)
            {
                if (!p) continue;
                var sp = IsoCamera.I.cam.WorldToScreenPoint(p.transform.position + Vector3.up * (p.built.height * p.data.scale + .35f));
                var at = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(sp.x, Screen.height - sp.y));
                left = Mathf.Min(left, at.x); right = Mathf.Max(right, at.x); top = Mathf.Min(top, at.y);
            }
            float w = groupBar.layout.width > 1 ? groupBar.layout.width : 62;
            Put(groupBar, (left + right - w) / 2, top - 60, w);
        }

        /// Eşyanın üstündeki araçları ekranda, köşe kutularından ve kapı düğmesinden uzakta tutar.
        void Put(VisualElement bar, float x, float y, float w)
        {
            x = Mathf.Clamp(x, 10, root.resolvedStyle.width - w - 360); y = Mathf.Clamp(y, 150, root.resolvedStyle.height - 380);
            if (houseEdge && Tycoon.TycoonHud.I?.DoorActions is { panel: not null } door && door.resolvedStyle.display != DisplayStyle.None)
                x = LeftOfDoor(new Rect(x, y, w, bar.layout.height > 1 ? bar.layout.height : 62), root.WorldToLocal(door.worldBound));
            if (bar != lastPutBar || !Mathf.Approximately(x, lastPutX) || !Mathf.Approximately(y, lastPutY))
            {
                lastPutBar = bar; lastPutX = x; lastPutY = y;
                bar.style.left = x; bar.style.top = y;
            }
        }
        /// Araçlar kapı düğmesinin altında kalacaksa onun soluna çekilir (#1156): çöp kutusu örtülmez.
        public static float LeftOfDoor(Rect bar, Rect door) => door.width > 1 && bar.xMax + 8 > door.xMin && bar.xMin < door.xMax && bar.yMax + 8 > door.yMin && bar.yMin < door.yMax ? Mathf.Max(10, door.xMin - 8 - bar.width) : bar.xMin;

        void LateUpdate()
        {
            if (root?.panel == null) return;
            // House Edge'de yan panel açıkken ipucu, sol menüyle hedef kutusunun arasında durur
            bool squeezed = GameMode.HouseEdge && SideOpen;
            if (squeezed != lastSqueezed) { lastSqueezed = squeezed; hint.style.left = squeezed ? 186 : 0; hint.style.right = squeezed ? 606 : 0; }
            // House Edge'de sağ panel çekmecenin, o kapalıysa kamera ve hız düğmelerinin üstünde biter; uzunsa içinde kayar
            float room = DockTop - sideBox.resolvedStyle.top - 10;
            float targetMaxH = GameMode.HouseEdge && room > 100 ? room : -1f;
            if (!Mathf.Approximately(targetMaxH, lastSideRoom)) { lastSideRoom = targetMaxH; sideBox.style.maxHeight = targetMaxH > 0 ? targetMaxH : StyleKeyword.Null; }
            // eşya seçiliyken hedef pinleri kartın üstünde durur (#830)
            bool pinned = Tycoon.GoalsView.I && Tycoon.GoalsView.Pinned(GameMode.HouseEdge, CardOpen);
            if (pinned != lastPinned) { lastPinned = pinned; sideBox.style.top = pinned ? Tycoon.GoalsView.CardTopUnderPins : StyleKeyword.Null; }
            var s = B.mode == BuildController.Mode.Idle ? B.selected : null;
            bool floatOn = s != null;
            if (floatOn != lastFloatOn) { lastFloatOn = floatOn; floating.style.display = floatOn ? DisplayStyle.Flex : DisplayStyle.None; }
            Fit(); SpotTag(); GroupBar(); if (!s) return;
            if (houseEdge) Tycoon.ItemCard.Ask(floatSell);
            else
            {
                bool turns = Turns(s.def);
                if (turns != lastTurns) { lastTurns = turns; turnL.style.display = turnR.style.display = turns ? DisplayStyle.Flex : DisplayStyle.None; }
            }
            var p = s.transform.position + Vector3.up * (s.def.wall ? World.WallHalf(s.data).y + .15f : s.built.height * s.data.scale * (s.def.partition && W.WallsDown ? .16f : 1) + .35f); var sp = IsoCamera.I.cam.WorldToScreenPoint(p); var pp = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(sp.x, Screen.height - sp.y)); float w = floating.layout.width > 1 ? floating.layout.width : 262, hh = 60; Put(floating, pp.x - w / 2, pp.y - hh, w);
        }
    }

    /// İki adımlı onaylarda hızlı çift tıkın onayı aşmasını önler (#1361).
    public static class ConfirmGate
    {
        public const double CooldownSeconds = 0.35;
        static readonly long CooldownTicks = (long)(CooldownSeconds * System.Diagnostics.Stopwatch.Frequency);
        static object armedKey;
        static long armedAt;
        internal static Func<long> Now = System.Diagnostics.Stopwatch.GetTimestamp;

        public static void Clear() { armedKey = null; armedAt = 0; }
        public static void Arm(object key) { armedKey = key; armedAt = Now(); }
        public static bool Ready(object key) => armedKey != null && Equals(armedKey, key) && Now() - armedAt >= CooldownTicks;
        public static bool Cooling(object key) => armedKey != null && Equals(armedKey, key) && Now() - armedAt < CooldownTicks;
    }
}
