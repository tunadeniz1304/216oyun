using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Panelin yeri: Right sağ üstte (küçük göstergeler), Bottom alt ortada (gece düğmeleri).
    public enum Slot { Right, Bottom }
    /// Panelin ya da düğmenin ne zaman göründüğü.
    public enum When { Always, Day, Night }

    /// House Edge arayüzünün iskeleti: üst çubuk, dağıtılmış gündüz menüsü, panel yerleri ve tam ekran sayfalar.
    /// Her sistem kendi panelini BuildUI içinde ekler ve kendi stilini Resources/UI/Tycoon/Ad.uss dosyasına yazar.
    [DefaultExecutionOrder(60)]
    public class TycoonHud : MonoBehaviour
    {
        public static TycoonHud I;
        VisualElement layer, front, tips, top, tip, menu, actions, lastBox, right, bottom, scrim, open, title;
        VisualElement nightBox;
        VisualElement[] heatParts;
        Siren siren;
        FaceGlyph joyFace;
        ScaleGlyph trustScale;
        Label night, nightState, cash, rep, heat, heatState, joy, trust, guests, openTitle, openSub;
        float cashShown;
        string windowOf, themeClass, lastOpenTitle, lastOpenSub;
        int cachedCapacity, cachedInside, lastCashKey = int.MinValue, lastNight = -1, lastMinutes = -1, lastMenuChips = -1;
        bool lastCashTight, lastCashMillion, lastCashLow, lastDark, lastPastEnd, lastHelpOpen = true, lastTopTight, lastMenuTight;
        float lastRightPos = -1, lastPaddingRight = -1, lastActionsRight = -1, lastActionsBottom = -1;
        readonly List<(VisualElement e, When when, Func<bool> show)> timed = new();
        readonly Dictionary<string, Label> badges = new();
        readonly Dictionary<string, (string text, string kind)> badgeCache = new();
        static Game G => Game.I;

        /// Göstergeler ne anlatıyor? Üzerine gelince ve "?" yardımında aynı cümle durur, kurallar değişince burası da değişir.
        public static readonly (Stat stat, string name, string about)[] Gauges =
        {
            (Stat.Reputation, "Reputation", "how well known you are. It brings guests and opens bigger venues."),
            (Stat.Heat, "Heat", "how much the police watch you. High heat brings raids."),
            (Stat.Satisfaction, "Mood", $"how happy guests are. Above 50 you gain reputation. Above {NightNumbers.JoyHigh} more come tomorrow, below {NightNumbers.JoyLow} fewer."),
            (Stat.Trust, "Customer trust", "how fair people think you are. High trust brings bigger bets, low trust cheats and fewer guests.")
        };
        /// Yardımın iki sütunu: oyun (ve Kurallar & Riskler kartı) ile tuşlar.
        public static readonly (string, string)[] HelpGame = { ("Goal", "Grow from a back room to the biggest casino in town"), ("Day", "Buy items, set up the hall, hire people"), ("Open the doors", "The night begins") };
        /// Tek bakışta kurallar ve riskler kartı.
        public static readonly (string key, string text)[] HelpRisks =
        {
            ("Heat", "Rises with profits, brawls, and patrols. 30+ heat risks a raid."),
            ("Raids", "Start after night 3 at 30+ heat. Escape via bribe, secret entrance, or lawyer."),
            ("Bribes", "Fixed fee by venue (higher at 80+ heat). Failed bribes cost reputation and add heat."),
            ("Unfair games", "From venue 2+, average house edge over 10% adds heat and costs reputation."),
            ("Unpaid debt", "3 missed payments seize your items, or end the game if that's not enough.")
        };
        public static (string, string)[] HelpKeys
        {
            get
            {
                static string K(KeyAct a) => Keymap.Hint(a);
                string rotate = $"{K(KeyAct.RotateLeft)} / {K(KeyAct.RotateRight)}";
                return new[]
                {
                    (K(KeyAct.Pause), "Pause or go on"), ("Esc", "Menu and settings"), ($"{K(KeyAct.Speed1)} / {K(KeyAct.Speed2)} / {K(KeyAct.Speed3)}", "Speed"), (K(KeyAct.Lights), "Turn off the lights at night, only in the first venue"),
                    (K(KeyAct.Photo), "Photo mode"), (K(KeyAct.HeatMap), "Heat map: earnings, bored guests, camera gaps"), ("Click a guest", "See their mood and winnings. From venue 2 you can throw them out"), ("Click a table", "See what it earns. By day set its rule, at night raise it"), ("Drag on the floor", "Select several items"),
                    (K(KeyAct.Sell), "Sell the item"), (rotate, "Rotate the item"), ("Shift + " + rotate, "Rotate it a little"), ("Shift + click", "Place several"), ("Ctrl + D", "Copy the item"), ("Ctrl + Z", "Undo"), ("Ctrl + Y", "Redo"), (K(KeyAct.Snap), "Snap to grid, on or off"),
                    (K(KeyAct.Walls), "Lower or raise the walls"), ($"{K(KeyAct.TurnLeft)} / {K(KeyAct.TurnRight)}", "Turn the camera"), (K(KeyAct.FitHall), "Fit the hall on the screen"),
                    ($"{K(KeyAct.CameraUp)} {K(KeyAct.CameraLeft)} {K(KeyAct.CameraDown)} {K(KeyAct.CameraRight)}", Keymap.Get(KeyAct.CameraUp, 1) == UnityEngine.InputSystem.Key.UpArrow ? "Move the camera, or use the arrow keys" : "Move the camera"), ("Right drag, wheel", "Move and zoom the camera")
                };
            }
        }
        /// Hud'ın yardım penceresini House Edge için doldurur.
        public static void FillHelp(VisualElement help)
        {
            var cols = Box("help-cols", help);
            void Row(VisualElement col, string key, string text) { var r = Box("help-row", col); r.Add(Hud.Text(key, "help-key")); r.Add(Hud.Text(text, "help-text")); }
            var game = Box("help-col", cols); game.Add(Hud.Text("The game", "group"));
            foreach (var (k, t) in HelpGame) Row(game, k, t);
            foreach (var (_, name, about) in Gauges) Row(game, name, char.ToUpperInvariant(about[0]) + about[1..]);
            var risks = Box("help-risks", game); risks.Add(Hud.Text("Rules & Risks", "group"));
            foreach (var (k, t) in HelpRisks) Row(risks, k, t);
            var keys = Box("help-col", cols); keys.Add(Hud.Text("Keys", "group"));
            foreach (var (k, t) in HelpKeys) Row(keys, k, t);
        }

        void Awake() { I = this; gameObject.AddComponent<PauseMenu>(); }
        void Start()
        {
            var doc = GetComponent<UIDocument>().rootVisualElement; layer = Box("root", null); layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold")); AddStyle(layer, "Core"); Hints();
            doc.Insert(Mathf.Min(2, doc.childCount), layer); // salon arayüzünün üstünde, konuşma kartlarının altında
            front = Box("root", null); front.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); front.style.unityFontDefinition = layer.style.unityFontDefinition; doc.Insert(doc.IndexOf(layer) + 1, front);
            tips = Box("root", null); tips.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); tips.style.unityFontDefinition = layer.style.unityFontDefinition; AddStyle(tips, "Core"); doc.Insert(doc.IndexOf(front) + 1, tips);
            tip = Box("he-tip", tips); tip.Add(Hud.Text("", "he-tip-text")); tip.RegisterCallback<GeometryChangedEvent>(_ => Nudge()); HideTip();
        }

        // ---------- sistemlerin kullandıkları ----------
        /// Ana arayüz katmanı: rehber ve fotoğraf modu buradan erişir.
        public VisualElement Layer => layer;
        /// Pencerelerin ve koyu örtünün hemen önündeki katman. Kısa bildirim burada durur (#637).
        public VisualElement Front => front;
        /// Fotoğraf modunda bütün oyun arayüzünü gizler ya da geri açar.
        public void SetPhotoHidden(bool hide) { Unhint(); HideTip(); if (layer != null) Show(layer, !hide); if (front != null) Show(front, !hide); }

        /// Yeni panel açar. uss: Resources/UI/Tycoon içindeki dosyanın adı. show: ek görünürlük şartı.
        public VisualElement Panel(string name, Slot slot, When when = When.Always, string uss = null, Func<bool> show = null)
        {
            var p = Box("panel he-panel", slot == Slot.Right ? right : bottom, true); p.name = name; if (uss != null) AddStyle(p, uss); timed.Add((p, when, show)); ShowTimed(); return p;
        }
        /// Üst göstergelerin yanına yalnız simgeli düğme (#974'ün kutusu). tip: üstüne gelince yazan cümle, her seferinde sorulur.
        public VisualElement TopButton(Ico icon, string name, Func<string> tip, Action act)
        {
            Box("he-sep", top[0]);
            var b = Box("he-top-btn", top[0], true); b.name = name; b.Add(new Icon(icon, 40));
            b.RegisterCallback<PointerEnterEvent>(_ => ShowTip(b, tip())); b.RegisterCallback<PointerLeaveEvent>(_ => HideTip());
            b.RegisterCallback<ClickEvent>(_ => { HideTip(); act(); });
            return b;
        }
        /// Panelle işin bitti, kaldır.
        public void Drop(VisualElement p) { timed.RemoveAll(t => t.e == p); p.RemoveFromHierarchy(); }

        /// Gündüz menüsü düğmesi. Soldaki rayda simgesi ve adı içinde duran karedir (#828, #1156), "Last night" sağ altta, kapının üstünde küçük simgedir (#839).
        /// Düğmeyi arayan `name`e bakar: karede yazan ad kısadır.
        public VisualElement MenuButton(Ico icon, string text, Action act, When when = When.Day)
        {
            acts[text] = act;
            bool rail = text != "Last night";
            var b = Hud.Btn(icon, rail ? GaugeInfo.RailName(text) : null, act, rail ? null : text, rail ? "he-menu he-tile" : "he-menu he-last-btn he-mini");
            b.name = text;
            if (rail)
            {
                var ico = b.Q<Icon>(); ico.style.width = ico.style.height = StyleKeyword.Null; ico.AddToClassList("he-tile-ico");
                b.Add(badges[text] = Hud.Text("", "he-badge")); Show(badges[text], false);
                int place = GaugeInfo.RailPlace(text), at = 0;
                while (at < menu.childCount && GaugeInfo.RailPlace(menu[at].name) <= place) at++;
                menu.Insert(at, b);
            }
            else lastBox.Add(b);
            timed.Add((b, when, null));
            ShowTimed();
            return b;
        }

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

        /// Menü, sayfa, fotoğraf modu ya da pencere açıkken salon tuşları çalışmaz.
        public bool Blocks => title != null || scrim != null || PauseMenu.On || Narrator.Busy || SaveUI.ModalOpen || PhotoMode.On;

        public static VisualElement Box(string cls, VisualElement parent, bool pick = false) { var e = new VisualElement { pickingMode = pick ? PickingMode.Position : PickingMode.Ignore }; foreach (var c in cls.Split(' ')) e.AddToClassList(c); parent?.Add(e); return e; }
        /// Yalnız sığmadığında kayan bölüm. Büyük yazıda uzun pencereler böyle kaydırılır (#670).
        public static VisualElement Scroll(string cls, VisualElement parent)
        {
            var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            s.AddToClassList("he-list"); s.AddToClassList(cls); parent.Add(s); MoreBelow(s); return s.contentContainer;
        }
        /// Kayan bölümün altındaki "More below" şeridi: içerik sığmadıkça yerinde durur, sona gelince yazısı söner (#729).
        static void MoreBelow(ScrollView s)
        {
            var more = Box("he-more", null); s.hierarchy.Add(more); /* kayan bölümün kendi altı: yanında başka sütun olan pencerede de yerinde durur */ more.Add(Hud.Text("More below", "he-more-text")); var arrow = new Icon(Ico.Next, 16); arrow.style.rotate = new Rotate(90); more.Add(arrow); Show(more, false);
            void Look()
            {
                float all = s.contentContainer.layout.height, seen = s.contentViewport.layout.height;
                if (!(seen > 1)) return;
                bool on = more.style.display == DisplayStyle.Flex; // şerit gidince açılacak yer de hesaba katılır, yoksa açılıp kapanırdı
                Show(more, all > seen + (on ? more.layout.height : 0) + 1);
                more.style.visibility = s.scrollOffset.y < all - seen - 4 ? Visibility.Visible : Visibility.Hidden;
            }
            s.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => Look()); s.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => Look()); s.verticalScroller.valueChanged += _ => Look();
        }
        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        static void AddStyle(VisualElement e, string uss) { var s = Hud.Style("UI/Tycoon/" + uss); if (s) e.styleSheets.Add(s); else Debug.LogWarning($"Resources/UI/Tycoon/{uss}.uss bulunamadı"); }

        // ---------- oyun açılınca ----------
        internal void BeginGame(Game g)
        {
            EndGame(); HideMenu(); Bar();
            menu = Box("he-side", layer); // solda casino-chip rayı
            right = Box("he-right", layer);
            // Alt alan: sağ altta Last night + Open the doors, gece alt ortada Slot.Bottom panelleri; sığmazsa ikinci sıraya geçer.
            var row = Box("he-bottom", layer);
            bottom = Box("he-slot", row);
            actions = Box("he-actions", row);
            lastBox = Box("he-last-slot", actions);
            OpenButton(actions);

            ApplyVenueTheme(g.Venue?.tier ?? 1);
            g.Changed += (stat, amount, _) => { Values(); UpdateBadges(); Flash(stat, amount); };
            foreach (var s in g.Systems) s.BuildUI(this);
            UpdateBadges();
        }
        internal void EndGame()
        {
            layer.Clear(); timed.Clear(); badges.Clear(); Unhint(); HideTip();
            scrim = title = top = open = menu = actions = lastBox = right = bottom = null;
            heatParts = null; joyFace = null; trustScale = null;
            windowOf = null;
            ResetBarCache();
            ClearVenueTheme();
        }

        void ResetBarCache()
        {
            lastCashKey = int.MinValue; lastCashTight = lastCashMillion = lastCashLow = false;
            lastDark = lastPastEnd = false; lastNight = lastMinutes = -1;
            lastOpenTitle = lastOpenSub = null;
        }

        void ClearVenueTheme()
        {
            if (layer == null || themeClass == null) return;
            layer.RemoveFromClassList(themeClass);
            if (Hud.I) Hud.I.Tools?.RemoveFromClassList(themeClass);
            themeClass = null;
        }

        void ApplyVenueTheme(int tier)
        {
            if (layer == null) return;
            string next = GaugeInfo.VenueTheme(tier);
            if (next == themeClass) return;
            ClearVenueTheme();
            themeClass = next;
            layer.AddToClassList(themeClass);
            if (Hud.I) Hud.I.Tools?.AddToClassList(themeClass); // ince kenar köşede de mekânın rengi
        }

        // ---------- üst çubuk ----------
        void Bar()
        {
            top = Box("topbar", layer);
            var p = Box("he-topbar", top);

            // Tek parça şeritte yedi göz (#1156): simge içeride durur, adı ipucunda yazar. Her gözün eni stilde sabittir,
            // rakamların eni de eşittir: sayı değişince ne komşusu ne de kendi yazısı oynar.
            VisualElement Capsule(string cls, VisualElement icon, out Label value)
            {
                if (p.childCount > 0) Box("he-sep", p);
                var s = Box("he-stat " + cls, p, true);
                icon.AddToClassList("he-gauge-ico"); icon.style.width = icon.style.height = StyleKeyword.Null; s.Add(icon); // boyu stilden: dar şeritte küçülür
                var body = Box("he-stat-body", s); var row = Box("he-stat-row", body);
                row.Add(value = Hud.Text("", "stat-value"));
                value.style.unityFontDefinition = EvenDigits.Font;
                return s;
            }
            static Label State(Label value) { var l = Hud.Text("", "he-state"); value.parent.Add(l); return l; }

            nightBox = Capsule("g-night", new Icon(Ico.Moon, 38), out night); nightState = State(night);
            Capsule("g-cash", new Icon(Ico.Coin, 38), out cash);
            Capsule("g-rep", new Icon(Ico.Star, 38), out rep);
            var heatBox = Capsule("g-heat", siren = new Siren(), out heat); heatState = State(heat);
            var bar = Box("he-heat", heatBox[1]);
            heatParts = new VisualElement[GaugeInfo.HeatParts.Length];
            for (int i = 0; i < heatParts.Length; i++) heatParts[i] = Box("he-heat-fill hp" + i, Box("he-heat-part", bar));
            Capsule("g-joy", joyFace = new FaceGlyph(24), out joy);
            Capsule("g-trust", trustScale = new ScaleGlyph(24), out trust);
            var guestsBox = Capsule("g-guests", new Icon(Ico.People, 38), out guests);

            foreach (var (stat, name, about) in Gauges) Explain(GaugeBoxOf(stat), stat, $"{name}: {about}");
            Explain(GaugeBoxOf(Stat.Cash), Stat.Cash, "Cash: the money in your till. Winners are paid from it, and robbers want it.");
            ExplainCustom(nightBox, "gauge Night", () => G == null || G.PastTheEnd ? "Night: how long you have been in business." : $"Night: you are on night {G.Night} of {Tuning.Nights}.");
            ExplainCustom(guestsBox, "gauge Guests", () => GaugeInfo.GuestsTip(G));
        }

        Label ValueOf(Stat stat) => stat switch { Stat.Reputation => rep, Stat.Heat => heat, Stat.Satisfaction => joy, _ => trust };
        VisualElement GaugeBoxOf(Stat stat) => stat == Stat.Cash ? CapsuleOf(cash) : CapsuleOf(ValueOf(stat));
        static VisualElement CapsuleOf(Label value) => value.parent.parent.parent;

        /// Fare göstergenin üzerindeyken altında tek cümle durur.
        void Explain(VisualElement gauge, Stat stat, string text)
        {
            gauge.pickingMode = PickingMode.Position; gauge.name = "gauge " + stat;
            gauge.RegisterCallback<PointerEnterEvent>(_ =>
            {
                ShowTip(gauge, G == null ? text : stat == Stat.Heat ? text + GaugeInfo.HeatNote(G) : stat == Stat.Satisfaction ? $"{text} Now: {GaugeInfo.JoyState(G.Get(stat))}." : stat == Stat.Cash && RobberyEvent.RiskLine(G) is { Length: > 0 } risk ? $"{text} {risk}" : text);
            });
            gauge.RegisterCallback<PointerLeaveEvent>(_ => HideTip());
        }

        void ExplainCustom(VisualElement gauge, string name, Func<string> text)
        {
            gauge.pickingMode = PickingMode.Position; gauge.name = name;
            gauge.RegisterCallback<PointerEnterEvent>(_ => ShowTip(gauge, text()));
            gauge.RegisterCallback<PointerLeaveEvent>(_ => HideTip());
        }

        void ShowTip(VisualElement gauge, string text)
        {
            if (tip == null) return;
            const float wide = 380;
            Rect at = layer.WorldToLocal(gauge.worldBound), bar = layer.WorldToLocal(gauge.parent.worldBound);
            tip.Q<Label>().text = text;
            tip.style.width = wide; tip.style.right = StyleKeyword.Auto; tip.style.bottom = StyleKeyword.Auto; hinted = null;
            tip.style.left = Mathf.Clamp(at.center.x - wide / 2, bar.xMin, Mathf.Max(bar.xMin, bar.xMax - wide));
            tip.style.top = bar.yMax + 8;
            tips.BringToFront(); Show(tip, true);
        }

        // ---------- tooltip ----------
        VisualElement hinted; // ipucu açık olan eleman
        /// Unity tooltip'i yalnız editörde gösterir, oyunda burası gösterir (#678).
        void Hints()
        {
            Watch(layer);
            layer.schedule.Execute(() => { if (hinted != null && (hinted.panel == null || Hidden(hinted))) Unhint(); }).Every(200); // altındaki pencere kapandı ya da yeniden çizildi
        }
        /// Bu elemanın içindeki ipuçları da aynı kutuda çıkar: eşya kartı Hud'un (#830), olay ve kutlama kartı kendi katındadır (#894).
        public void Watch(VisualElement host)
        {
            host.RegisterCallback<PointerOverEvent>(e => { if (TipOwner(e.target as VisualElement, host) is { } v) Hint(v); });
            host.RegisterCallback<PointerOutEvent>(_ => Unhint());
        }
        /// Farenin altındaki elemandan yukarı, ipucu yazan ilk eleman. Hiçbirinde yazmıyorsa null.
        public static VisualElement TipOwner(VisualElement at, VisualElement host)
        {
            for (; at != null; at = at == host ? null : at.parent) if (!string.IsNullOrEmpty(at.tooltip)) return at;
            return null;
        }
        /// Kutu ekranın dışına taşıyorsa ne kadar kaymalı. Sığmıyorsa sol üst köşesi görünür.
        public static Vector2 Inside(Rect box, Vector2 screen)
        {
            const float edge = 8;
            static float Move(float from, float to, float size) => from < edge ? edge - from : to > size - edge ? Mathf.Max(edge - from, size - edge - to) : 0;
            return new Vector2(Move(box.xMin, box.xMax, screen.x), Move(box.yMin, box.yMax, screen.y));
        }
        void Nudge() { var by = Inside(tip.layout, tips.layout.size); tip.style.translate = new Translate(by.x, by.y); }
        /// Ekrandaki ipucunun yazısı, kutu kapalıysa null.
        public string ShownTip => tip != null && tip.style.display != DisplayStyle.None ? tip.Q<Label>().text : null;
        static bool Hidden(VisualElement v) { for (; v != null; v = v.parent) if (v.resolvedStyle.display == DisplayStyle.None) return true; return false; }
        /// Bütün ipuçlarının katı: her şeyin üstündedir, hiçbir ipucu kapı düğmesinin arkasında kalmaz (#1156).
        public VisualElement Tips { get { tips?.BringToFront(); return tips; } }
        void Unhint() { if (hinted == null) return; hinted = null; HideTip(); }
        /// Elemanın altında, ekranın alt yarısındaysa üstünde; ekranın dışına taşmaz.
        void Hint(VisualElement v)
        {
            if (tip == null) return;
            Rect at = layer.WorldToLocal(v.worldBound), all = layer.layout;
            bool right = at.center.x > all.width / 2, low = at.center.y > all.height / 2;
            tip.Q<Label>().text = v.tooltip;
            tip.style.width = StyleKeyword.Auto; tip.style.maxWidth = 380;
            tip.style.left = right ? StyleKeyword.Auto : at.xMin; tip.style.right = right ? all.width - at.xMax : StyleKeyword.Auto;
            tip.style.top = low ? StyleKeyword.Auto : at.yMax + 8; tip.style.bottom = low ? all.height - at.yMin + 8 : StyleKeyword.Auto;
            tips.BringToFront(); Show(tip, true); hinted = v;
        }

        readonly Dictionary<Stat, IVisualElementScheduledItem> flashes = new();
        /// Gösterge bir an parlar. Gecenin küçük damlaları ve masaların kazancı saymaz: yoksa çubuk hiç durmazdı.
        void Flash(Stat stat, float amount)
        {
            if (top == null || G == null || G.Skipping || Mathf.Abs(amount) < 1 || stat == Stat.Cash && G.Phase != Phase.Day && G.Find<Events>()?.Card == null) return;
            var gauge = GaugeBoxOf(stat); bool good = new StatChange { stat = stat, amount = amount > 0 ? 1 : -1 }.Good;
            gauge.EnableInClassList("flash-good", good); gauge.EnableInClassList("flash-bad", !good);
            if (flashes.TryGetValue(stat, out var old)) old.Pause();
            flashes[stat] = gauge.schedule.Execute(() => { gauge.RemoveFromClassList("flash-good"); gauge.RemoveFromClassList("flash-bad"); }); flashes[stat].ExecuteLater(FlashTime);
        }
        const long FlashTime = 1200;
        /// Sağ üst köşedeki düğmelerin kapladığı en: kutu, kenar boşluğu ve ara.
        const float CornerWide = 350;
        /// Üst şeridin gündüz ve gece kapladığı en (gözlerin enleri Core.uss'te sabit). Köşe düğmelerinden artan yer bundan azsa (büyük yazı, 4:3 ekran) şerit daralır (#729, #1156).
        internal const float DayBar = 1064, NightBar = 1146;
        void HideTip() { if (tip != null) Show(tip, false); }

        public VisualElement DoorActions => actions;
        void OpenButton(VisualElement host)
        {
            open = Box("open he-ready", host, true); open.Add(new Icon(Ico.Door, 30)); var t = Box("open-text", open); t.Add(openTitle = Hud.Text("OPEN DOORS", "open-title")); t.Add(openSub = Hud.Text("", "open-sub"));
            open.RegisterCallback<ClickEvent>(_ => { if (G.WhyClosed() is { } why) { Sfx.Play("no"); Hud.I.Toast(why); } else if (!G.PressOpen()) { Sfx.Play("click"); Door(); } });
        }

        void Values()
        {
            if (top == null || G == null) return;
            float repVal = G.Get(Stat.Reputation), heatVal = G.Get(Stat.Heat), joyVal = G.Get(Stat.Satisfaction);

            rep.text = repVal.ToString("0");

            // Heat: sayı + durum yazısı + bölge rengi
            int hz = GaugeInfo.HeatZone(heatVal);
            heat.text = heatVal.ToString("0");
            bool safe = GaugeInfo.RaidFree(G);
            heatState.text = GaugeInfo.HeatState(heatVal, safe);
            heatState.EnableInClassList("he-low", hz >= 2 && !safe);
            for (int i = 0; i < heatParts.Length; i++) heatParts[i].style.width = Length.Percent(GaugeInfo.HeatFill(i, heatVal) * 100);
            ShowSiren();

            // Satisfaction: 3 yüz + sayı
            int jz = GaugeInfo.JoyZone(joyVal);
            joy.text = joyVal.ToString("0");
            joy.EnableInClassList("he-low", jz == 0);
            joyFace?.SetMood(jz);

            // Customer trust: terazi + sözcük
            var tl = G.Trust;
            trust.text = tl.ToString();
            trust.EnableInClassList("he-low", tl == TrustLevel.Low);
            trustScale?.SetLevel(tl);

            UpdateGuests();
        }

        void ShowSiren() => siren?.Set(GaugeInfo.Siren(G.Get(Stat.Heat), G.Find<Police>() is { } p && (p.Raiding || p.Announcing)));

        void UpdateGuests()
        {
            if (guests == null || G == null) return;
            (cachedInside, cachedCapacity) = GaugeInfo.GuestsNow(G);
            guests.text = $"{cachedInside}/{cachedCapacity}";
        }

        /// Sol raydaki rozetler (#905): sayı yalnız yapılacak iş varsa çıkar.
        /// Staff: krupiyesiz masa sayısı; toplam çalışan sayısı rozet olmaz.
        public static (string text, string kind) StaffBadge(Staff staff)
        {
            int empty = staff.EmptyTables().Count;
            return empty > 0 ? (empty.ToString(), "warn") : (null, null);
        }

        /// Rooms: yalnız alınabilir oda varsa açık/limit sayısı; yoksa gizli.
        /// WhyNot yalnız gündüz ve çağıranın seyrek güncellemesinde sorulur.
        public static (string text, string kind) RoomsBadge(Rooms rooms)
        {
            int limit = Rooms.Limit;
            if (limit <= 0 || G == null || G.Venue == null || G.Phase != Phase.Day) return (null, null);
            var hall = G.Venue.hall;
            bool canBuy = false;
            foreach (var r in Rooms.OnSale)
            {
                if (Rooms.Has(r.kind)) continue;
                var sizes = r.outside ? new float[] { 0 } : Rooms.Sizes(r.kind);
                foreach (float w in sizes) if (rooms.WhyNot(r, w) == null) { canBuy = true; break; }
                if (canBuy) break;
            }
            return canBuy ? ($"{hall.rooms.Count}/{limit}", "good") : (null, null);
        }

        /// Venue: yalnız bozuk eşya ya da yapılabilir tadilat varsa sayı; yoksa gizli.
        public static (string text, string kind) VenueBadge(Game g)
        {
            int broken = 0;
            foreach (var d in g.Venue.hall.items) if (Wear.IsBroken(d)) broken++;
            if (broken > 0) return (broken.ToString(), "warn");
            if (g.Find<Renovation>() is { } reno)
            {
                int ready = 0;
                foreach (var r in VenueNumbers.Renovations) if (!Renovation.Has(r.kind) && reno.WhyNot(r) == null) ready++;
                if (ready > 0) return (ready.ToString(), "good");
            }
            return (null, null);
        }

        /// Loans: yalnız kaçmış taksiti olan borç varsa uyarı; düzenli borçta rozet yok.
        public static (string text, string kind) LoansBadge(Debt debt)
        {
            var bank = debt.Of(Lender.Bank);
            var shark = debt.Of(Lender.Shark);
            int missed = (bank.left > 0 && bank.misses > 0 ? 1 : 0) + (shark.left > 0 && shark.misses > 0 ? 1 : 0);
            return missed > 0 ? (missed.ToString(), "warn") : (null, null);
        }

        /// Soldaki gündüz rayı düğmelerinin canlı rozetlerini günceller.
        void UpdateBadges()
        {
            if (G == null || G.Venue == null || badges.Count == 0) return;

            void SetBadge(string key, string text, string kind = null)
            {
                if (!badges.TryGetValue(key, out var b) || b == null) return;
                if (badgeCache.TryGetValue(key, out var prev) && prev.text == text && prev.kind == kind) return;
                badgeCache[key] = (text, kind);
                bool show = !string.IsNullOrEmpty(text);
                Show(b, show);
                if (!show) return;
                b.text = text;
                b.EnableInClassList("warn", kind == "warn");
                b.EnableInClassList("good", kind == "good");
            }

            void Apply(string key, (string text, string kind) badge) => SetBadge(key, badge.text, badge.kind);

            if (G.Find<Staff>() is { } staff) Apply("Staff", StaffBadge(staff));
            if (G.Find<Rooms>() is { } rooms) Apply("Rooms", RoomsBadge(rooms));
            Apply("Venue", VenueBadge(G));
            if (G.Find<Debt>() is { } debt) Apply("Loans", LoansBadge(debt));
        }

        internal void PhaseChanged()
        {
            ClearPage(); HideTip(); windowOf = null; cashShown = G.Cash; ResetBarCache();
            ApplyVenueTheme(G.Venue?.tier ?? 1);
            Values(); UpdateBadges(); ShowTimed();
            Show(top, G.Phase is not (Phase.Report or Phase.Over));
            Show(open, G.Phase == Phase.Day);
            Show(menu, G.Phase == Phase.Day && !GameMode.FullScreen);
            Show(actions, G.Phase == Phase.Day && !GameMode.FullScreen);
            if (!GameMode.FullScreen) return;
            var page = Page("he-dim"); foreach (var s in G.Systems) if (s.DrawPage(G.Phase, page)) return;
            if (G.Phase == Phase.Map) CorePages.Map(page); else if (G.Phase == Phase.Report) CorePages.Report(page, G.Report); else CorePages.Over(page);
        }
        void ShowTimed() { if (G == null) return; foreach (var (e, when, show) in timed) Show(e, !GameMode.FullScreen && (when == When.Always || (when == When.Day ? G.Phase == Phase.Day : G.Phase is Phase.Night or Phase.Closing)) && (show == null || show())); }
        VisualElement Page(string cls) { ClearPage(); HideTip(); return scrim = Box("scrim " + cls, layer, true); }
        void ClearPage() { scrim?.RemoveFromHierarchy(); scrim = null; }

        /// Isı göstergesi bu sayıda ve üstündeyken kapı düğmesi baskını hatırlatır (#501).
        public const int RaidHeat = 70;
        /// Kasa kaçışa yetmiyorsa daha erken, kenar ışığıyla birlikte uyarır (#539).
        const float TrappedHeat = HeatLight.From;
        public enum DoorLook { Ready, Warn, Ask, Shut }
        /// Kapı düğmesinin tek satırı: kapalıysa nedeni, sorulacaksa soru, ısı yüksekse baskın, kasa kazançlara yetmeyebilirse o, yoksa bu gecenin gideri. Isı da yüksek kasa da azsa satır ikisini kısaca söyler (#1139).
        public static (string text, DoorLook look) DoorLine(Game g)
        {
            if (g.WhyClosed() is { } why) return (why, DoorLook.Shut);
            if (g.AskFirst() is { } ask)
            {
                bool asked = g.Asked;
                string end = asked ? ". Click again" : "";
                if (g.Find<Costs>() is { } bill && ask == bill.AskFirst())
                {
                    string more = $". Costs {Lang.Money(bill.Tonight)}";
                    if (ask.Length + more.Length + end.Length <= 62) ask += more;
                }
                return (ask + end, asked ? DoorLook.Ask : DoorLook.Warn);
            }
            if (g.Find<Costs>() is not { } costs) return ("Ready for the night", DoorLook.Ready);
            int heat = Mathf.RoundToInt(g.Get(Stat.Heat)), keep = costs.SafeCash;
            bool low = g.Cash < keep;
            if (RaidRisk.Chance(g) > 0)
            {
                string raid = $"Raid risk {RaidRisk.Percent(g)}";
                if (heat >= TrappedHeat && RaidRisk.Trapped(g))
                    return (raid + (low ? $". Low cash: bribe {Lang.Money(RaidRisk.Bribe(g))}, winners {Lang.Money(keep)}"
                        : $". A bribe costs {Lang.Money(RaidRisk.Bribe(g))}, you have {Lang.Money(g.Cash)}"), DoorLook.Warn);
                if (heat >= RaidHeat) return (raid + (low ? $". Low cash: keep {Lang.Money(keep)} for winners" : $" tonight. Costs {Lang.Money(costs.Tonight)}"), DoorLook.Warn);
            }
            if (low) return ($"Low cash: {Lang.Money(g.Cash)}, keep {Lang.Money(keep)} for winners. Costs {Lang.Money(costs.Tonight)}", DoorLook.Warn);
            return (costs.Bill, DoorLook.Ready);
        }
        /// Düğmede yazan: olağan gecede yalnız toplam gider, dökümü üstüne gelince. Uyarı, soru ve otelin payı kısalmaz.
        public static string DoorShort(Game g)
        {
            var (text, look) = DoorLine(g);
            return look == DoorLook.Ready && g.Find<Costs>() is { } costs && text.StartsWith("Rent ") ? $"Costs tonight: {Lang.Money(costs.Tonight)}" : text;
        }
        DoorLook? lastDoorLook;
        void Door()
        {
            var (text, look) = DoorLine(G);
            string titleText = BoatNight.Tonight ? "BOARD THE BOAT" : "OPEN DOORS";
            if (titleText != lastOpenTitle) { lastOpenTitle = titleText; openTitle.text = titleText; }
            string subText = look == DoorLook.Ready && G.Find<Costs>() is { } costs && text.StartsWith("Rent ") ? $"Costs tonight: {Lang.Money(costs.Tonight)}" : text;
            if (subText != lastOpenSub || look != lastDoorLook)
            {
                lastOpenSub = subText; lastDoorLook = look;
                openSub.text = subText;
                open.tooltip = look == DoorLook.Shut ? "" : G.Find<Costs>()?.Bill;
            }
            openSub.EnableInClassList("he-warn", look == DoorLook.Warn);
            open.EnableInClassList("he-ready", look is DoorLook.Ready or DoorLook.Warn); open.EnableInClassList("he-ask", look == DoorLook.Ask); open.EnableInClassList("he-shut", look == DoorLook.Shut); LayoutZones();
        }

        /// Rayın üstünde ve altında kalan yer (Core.uss, .he-side) ve bir karenin boyu. Sığmazsa kareler küçülür.
        const float RailTop = 88, RailBottom = 100, RailStep = 88;
        /// Dağıtılmış gündüz bölgelerini dükkân çekmecesine, yan panele ve köşe kutularına değmeyecek biçimde hizalar (#674).
        void LayoutZones()
        {
            if (layer == null || layer.parent == null || !(layer.layout.height > 1)) return;
            float dockTop = Hud.I ? Hud.I.DockTop : 0f;
            float lift = dockTop > 1 ? Mathf.Max(98f, layer.layout.height - dockTop + 12f) : 98f;

            bool large = Settings.Text == TextSize.Large; // büyük yazıda alt orta dar kalır, düzen değişir (#670)
            if (menu != null)
            {
                int chips = 0;
                for (int i = 0; i < menu.childCount; i++) if (menu[i].style.display != DisplayStyle.None) chips++;
                bool tightMenu = (layer.layout.height - RailTop - RailBottom) / Mathf.Max(1, chips) < RailStep;
                if (chips != lastMenuChips || tightMenu != lastMenuTight)
                {
                    lastMenuChips = chips; lastMenuTight = tightMenu;
                    menu.EnableInClassList("he-tight", tightMenu);
                }
            }
            if (actions != null)
            {
                float r = large ? 382f : Hud.I && Hud.I.SideOpen ? 366f : 20f;
                if (!Mathf.Approximately(lift, lastActionsBottom)) { lastActionsBottom = lift; actions.style.bottom = lift; }
                if (!Mathf.Approximately(r, lastActionsRight)) { lastActionsRight = r; actions.style.right = r; } // büyük yazıda hep hedef ve borç kutularının yanında durur
            }
        }

        void Update()
        {
            if (G == null || top == null || PhotoMode.On) return;
            ApplyVenueTheme(G.Venue?.tier ?? 1);
            float c = G.Cash; cashShown = Mathf.Abs(c - cashShown) < 1 ? c : Mathf.Lerp(cashShown, c, 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime));
            bool tight = top.ClassListContains("he-tight");
            bool million = Mathf.Abs(cashShown) >= (tight ? 999999.5f : 9999999.5f);
            int cashKey = million ? Mathf.RoundToInt(cashShown / (tight ? 10000f : 100000f)) : Mathf.RoundToInt(cashShown);
            if (cashKey != lastCashKey || tight != lastCashTight || million != lastCashMillion)
            {
                lastCashKey = cashKey; lastCashTight = tight; lastCashMillion = million;
                cash.text = GaugeInfo.CashText(cashShown, tight);
            }
            bool cashLow = cashShown < 0;
            if (cashLow != lastCashLow) { lastCashLow = cashLow; cash.EnableInClassList("he-low", cashLow); }

            bool dark = G.Phase is Phase.Night or Phase.Closing;
            int mins = dark ? G.Minutes : -1;
            int nightNum = G.Night;
            bool past = G.PastTheEnd;
            if (dark != lastDark || mins != lastMinutes || nightNum != lastNight || past != lastPastEnd)
            {
                night.text = dark ? Game.Hour(mins) : past ? nightNum.ToString() : $"{nightNum}/{Tuning.Nights}";
                if (dark && (nightNum != lastNight || !lastDark)) nightState.text = $"Night {nightNum}";
                if (dark != lastDark) { Show(nightState, dark); nightBox.EnableInClassList("dark", dark); }
                lastDark = dark; lastMinutes = mins; lastNight = nightNum; lastPastEnd = past;
            }

            float rightPos = Hud.I.SideOpen ? 366 : 20;
            if (!Mathf.Approximately(rightPos, lastRightPos)) { lastRightPos = rightPos; right.style.right = rightPos; }
            bool helpOpen = Hud.I.HelpOpen;
            if (helpOpen != lastHelpOpen)
            {
                lastHelpOpen = helpOpen;
                Show(right, !helpOpen); // yardım penceresinin üstüne binmesin
                // büyük yazıda yardım bütün enini kaplar: iki yandaki düğmeler o sırada çekilir (#670)
                StyleEnum<Visibility> sideVis = helpOpen && Settings.Text == TextSize.Large ? Visibility.Hidden : StyleKeyword.Null;
                menu.style.visibility = sideVis;
                actions.style.visibility = sideVis;
            }
            float corner = Hud.I ? Hud.I.TopRightWidth : CornerWide;
            bool topTight = top.layout.width - corner < (dark ? NightBar : DayBar);
            if (topTight != lastTopTight) { lastTopTight = topTight; top.EnableInClassList("he-tight", topTight); }
            float crowd = top[0].layout.width + 2 * corner - top.layout.width;
            float padR = crowd > 0 ? Mathf.Min(crowd, corner) : 0;
            if (!Mathf.Approximately(padR, lastPaddingRight)) { lastPaddingRight = padR; top.style.paddingRight = padR; } // dar ekranda ya da büyük yazıda çubuk köşe düğmelerine değmeden sola kayar

            if (G.Phase == Phase.Day)
            {
                LayoutZones();
                if (Time.frameCount % 10 == 0) { Door(); UpdateBadges(); UpdateGuests(); }
            }
            else if (dark && Time.frameCount % 12 == 0)
            {
                UpdateGuests();
                ShowSiren(); // baskın ısı değişmeden de başlar ve biter
            }

            var kb = DevMenu.Keys; if (kb == null || PauseMenu.On || Narrator.Busy) return;
            if (G.Phase == Phase.Report && kb.enterKey.wasPressedThisFrame) G.NextDay();
            else if (windowOf != null && kb.escapeKey.wasPressedThisFrame) CloseWindow();
        }

        // ---------- ana menü ----------
        public void ShowMenu()
        {
            HideMenu(); title = Box("scrim he-title", layer, true);
            SaveUI.DrawMainMenu(title, Quit);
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

        /// Yüz ve terazi koyu yeşil çubukta durur: renkleri zeminden en az 3 kat açık (#818).
        public static Color FaceColour(int mood) => mood == 0 ? new Color32(0xF0, 0x7F, 0x86, 0xFF) : mood == 2 ? new Color32(0x86, 0xD0, 0x97, 0xFF) : new Color32(0xF0, 0xBE, 0x55, 0xFF);
        public static Color ScaleColour(TrustLevel level) => level == TrustLevel.Low ? new Color32(0xF0, 0x7F, 0x86, 0xFF) : level == TrustLevel.High ? new Color32(0xF0, 0xBE, 0x55, 0xFF) : new Color32(0xF6, 0xED, 0xD9, 0xFF);

        // ---------- özel gösterge çizimleri (Icon enum'una dokunmadan) ----------
        /// Memnuniyet için üç yüz: üzgün (<60), düz (60-78), gülen (>78).
        class FaceGlyph : VisualElement
        {
            int mood = 1;
            public FaceGlyph(float size)
            {
                pickingMode = PickingMode.Ignore;
                style.width = style.height = size;
                style.flexShrink = 0;
                generateVisualContent += Draw;
            }
            public void SetMood(int m) { if (mood == m) return; mood = m; MarkDirtyRepaint(); }
            void Draw(MeshGenerationContext c)
            {
                var p = c.painter2D;
                float s = contentRect.width / 24f;
                Vector2 V(float x, float y) => new(x * s, y * s);
                Color face = FaceColour(mood);
                Color ink = new Color32(0x1B, 0x24, 0x2E, 0xFF);
                p.fillColor = face; p.BeginPath(); p.Arc(V(12, 12), 10f * s, 0, 360); p.Fill();
                p.strokeColor = ink; p.fillColor = ink; p.lineWidth = 1.9f * s; p.lineCap = LineCap.Round;
                p.BeginPath(); p.Arc(V(8.5f, 9.5f), 1.45f * s, 0, 360); p.Fill();
                p.BeginPath(); p.Arc(V(15.5f, 9.5f), 1.45f * s, 0, 360); p.Fill();
                p.BeginPath();
                if (mood == 0) p.Arc(V(12, 18.6f), 4.2f * s, 212, 328);
                else if (mood == 2) p.Arc(V(12, 13.4f), 4.4f * s, 25, 155);
                else { p.MoveTo(V(8.2f, 15.6f)); p.LineTo(V(15.8f, 15.6f)); }
                p.Stroke();
            }
        }

        /// Müşteri güveni için terazi: düşükte sola eğik kırmızı, ortada düz, yüksekte altın.
        class ScaleGlyph : VisualElement
        {
            TrustLevel level = TrustLevel.Medium;
            public ScaleGlyph(float size)
            {
                pickingMode = PickingMode.Ignore;
                style.width = style.height = size;
                style.flexShrink = 0;
                generateVisualContent += Draw;
            }
            public void SetLevel(TrustLevel l) { if (level == l) return; level = l; MarkDirtyRepaint(); }
            void Draw(MeshGenerationContext c)
            {
                var p = c.painter2D;
                float s = contentRect.width / 24f;
                Vector2 V(float x, float y) => new(x * s, y * s);
                Color col = ScaleColour(level);
                p.strokeColor = col; p.fillColor = col; p.lineWidth = 2.1f * s; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
                float tilt = level == TrustLevel.Low ? 2.2f : 0f;
                // direk ve taban
                p.BeginPath(); p.MoveTo(V(12, 4)); p.LineTo(V(12, 20)); p.Stroke();
                p.BeginPath(); p.MoveTo(V(7, 20)); p.LineTo(V(17, 20)); p.Stroke();
                // kol
                p.BeginPath(); p.MoveTo(V(4.5f, 7.5f + tilt)); p.LineTo(V(19.5f, 7.5f - tilt)); p.Stroke();
                // sol ve sağ kefeler
                void Pan(float x, float y)
                {
                    p.BeginPath(); p.MoveTo(V(x, y)); p.LineTo(V(x - 2.6f, y + 5.2f)); p.LineTo(V(x + 2.6f, y + 5.2f)); p.ClosePath(); p.Stroke();
                }
                Pan(5.2f, 7.5f + tilt);
                Pan(18.8f, 7.5f - tilt);
            }
        }
    }
}
