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

    /// House Edge arayüzünün iskeleti: üst çubuk, dağıtılmış gündüz menüsü, panel yerleri ve tam ekran sayfalar.
    /// Her sistem kendi panelini BuildUI içinde ekler ve kendi stilini Resources/UI/Tycoon/Ad.uss dosyasına yazar.
    [DefaultExecutionOrder(60)]
    public class TycoonHud : MonoBehaviour
    {
        public static TycoonHud I;
        VisualElement layer, front, top, tip, menu, rankBox, mapBox, dock, actions, lastBox, right, bottom, scrim, open, title;
        VisualElement meterNight, meterRep, meterHeat, meterJoy, meterGuests;
        VisualElement[] trustSegs;
        FaceGlyph joyFace;
        ScaleGlyph trustScale;
        Label nightName, night, cash, rep, heat, heatState, joy, joyState, trust, guests, openSub;
        float cashShown;
        string windowOf, themeClass;
        int cachedCapacity, cachedInside;
        readonly List<(VisualElement e, When when)> timed = new();
        readonly Dictionary<string, Label> badges = new();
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
            ("P", "Photo mode"), ("H", "Heat map: earnings, bored guests, camera gaps"), ("Drag on the floor", "Select several items"),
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
            var doc = GetComponent<UIDocument>().rootVisualElement; layer = Box("root", null); layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold")); AddStyle(layer, "Core"); Hints();
            doc.Insert(Mathf.Min(2, doc.childCount), layer); // salon arayüzünün üstünde, konuşma kartlarının altında
            front = Box("root", null); front.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); front.style.unityFontDefinition = layer.style.unityFontDefinition; doc.Insert(doc.IndexOf(layer) + 1, front);
        }

        // ---------- sistemlerin kullandıkları ----------
        /// Ana arayüz katmanı: rehber ve fotoğraf modu buradan erişir.
        public VisualElement Layer => layer;
        /// Pencerelerin ve koyu örtünün hemen önündeki katman. Kısa bildirim burada durur (#637).
        public VisualElement Front => front;
        /// Fotoğraf modunda bütün oyun arayüzünü gizler ya da geri açar.
        public void SetPhotoHidden(bool hide) { if (layer != null) Show(layer, !hide); if (front != null) Show(front, !hide); }

        /// Yeni panel açar. uss: Resources/UI/Tycoon içindeki dosyanın adı.
        public VisualElement Panel(string name, Slot slot, When when = When.Always, string uss = null)
        {
            var p = Box("panel he-panel", slot == Slot.Right ? right : bottom, true); p.name = name; if (uss != null) AddStyle(p, uss); timed.Add((p, when)); ShowTimed(); return p;
        }
        /// Panelle işin bitti, kaldır.
        public void Drop(VisualElement p) { timed.RemoveAll(t => t.e == p); p.RemoveFromHierarchy(); }

        /// Gündüz menüsü düğmesi: kullanım sıklığına göre dört alana dağıtılır (#674).
        /// Çocuk 0 ikon, çocuk 1 metin etiketi kalır (CityMap, RoomPanel ve galeriler buna bakar).
        public VisualElement MenuButton(Ico icon, string text, Action act, When when = When.Day)
        {
            acts[text] = act;
            string zone = GaugeInfo.MenuZoneOf(text);
            string extra = zone switch
            {
                "map" => "he-menu he-map-btn",
                "rank" => "he-menu he-rank-btn",
                "last" => "he-menu he-last-btn",
                _ => "he-menu he-dock-btn"
            };
            var b = Hud.Btn(icon, text, act, null, extra);
            VisualElement host = zone switch
            {
                "map" => mapBox,
                "rank" => rankBox,
                "last" => lastBox,
                _ => dock
            };
            if (zone == "dock")
            {
                var badge = Hud.Text("", "he-badge");
                Show(badge, false);
                b.Add(badge);
                badges[text] = badge;
            }
            host.Add(b);
            timed.Add((b, when));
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
        static void AddStyle(VisualElement e, string uss) { var s = Resources.Load<StyleSheet>("UI/Tycoon/" + uss); if (s) e.styleSheets.Add(s); else Debug.LogWarning($"Resources/UI/Tycoon/{uss}.uss bulunamadı"); }

        // ---------- oyun açılınca ----------
        internal void BeginGame(Game g)
        {
            EndGame(); HideMenu(); Bar();
            // Sol alt: üstte sıralama, altında büyük şehir haritası kartı.
            menu = Box("he-side", layer);
            rankBox = Box("he-rank-slot", menu);
            mapBox = Box("he-map-slot", menu);
            // Alt orta: Rooms / Staff / Venue / Loans / Career rozetli gündüz çubuğu.
            dock = Box("he-dock", layer);
            right = Box("he-right", layer);
            // Alt alan: sağ altta Last night + Open the doors, gece alt ortada Slot.Bottom panelleri.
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
            layer.Clear(); timed.Clear(); badges.Clear();
            scrim = title = top = tip = open = menu = rankBox = mapBox = dock = actions = lastBox = right = bottom = null;
            meterNight = meterRep = meterHeat = meterJoy = meterGuests = null; trustSegs = null; joyFace = null; trustScale = null;
            windowOf = null;
            ClearVenueTheme();
        }

        void ClearVenueTheme()
        {
            if (layer == null || themeClass == null) return;
            layer.RemoveFromClassList(themeClass);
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
        }

        // ---------- üst çubuk ----------
        void Bar()
        {
            top = Box("topbar", layer);
            var p = Box("panel stats he-topbar", top, true);

            VisualElement StatBox(string name, VisualElement icon, out Label nameLabel, out Label valueLabel, out Label stateLabel, bool withState = false, bool last = false)
            {
                var s = Box("stat he-stat" + (last ? " last" : ""), p);
                var head = Box("he-stat-head", s);
                if (icon != null) { icon.AddToClassList("he-gauge-ico"); head.Add(icon); }
                nameLabel = Hud.Text(name, "stat-name");
                head.Add(nameLabel);
                var valRow = Box("he-stat-row", s);
                valueLabel = Hud.Text("", "stat-value");
                valRow.Add(valueLabel);
                stateLabel = null;
                if (withState) { stateLabel = Hud.Text("", "he-state"); valRow.Add(stateLabel); }
                return s;
            }

            VisualElement PlainMeter(VisualElement parent, string cls) => Box("meter-fill " + cls, Box("meter", parent));

            VisualElement ZonedMeter(VisualElement parent, float[] thresholds, string[] zoneClasses, string fillCls)
            {
                var track = Box("meter he-zoned", parent);
                var bg = Box("he-zones", track);
                float prev = 0;
                for (int i = 0; i < zoneClasses.Length; i++)
                {
                    float end = i < thresholds.Length ? thresholds[i] : 100f;
                    var z = Box("he-zone " + zoneClasses[i], bg);
                    z.style.left = Length.Percent(prev);
                    z.style.width = Length.Percent(Mathf.Max(0, end - prev));
                    prev = end;
                }
                var fill = Box("meter-fill " + fillCls, track);
                foreach (float t in thresholds)
                {
                    var tick = Box("he-tick", track);
                    tick.style.left = Length.Percent(t);
                }
                return fill;
            }

            // 1. NIGHT (ay + ilerleme çubuğu)
            var nightBox = StatBox("NIGHT", new Icon(Ico.Moon, 20), out nightName, out night, out _);
            meterNight = PlainMeter(nightBox, "gold");

            // 2. CASH (fiş yığını / sikke)
            StatBox("CASH", new Icon(Ico.Coin, 20), out _, out cash, out _);

            // 3. REPUTATION (yıldız)
            var repBox = StatBox("REPUTATION", new Icon(Ico.Star, 20), out _, out rep, out _);
            meterRep = PlainMeter(repBox, "gold");

            // 4. HEAT (çalar + 30/60/80 bölgeli çubuk + metin durumu)
            var heatBox = StatBox("HEAT", new Icon(Ico.Alarm, 20), out _, out heat, out heatState, withState: true);
            meterHeat = ZonedMeter(heatBox, GaugeInfo.HeatThresholds, new[] { "hz0", "hz1", "hz2", "hz3" }, "bad");

            // 5. SATISFACTION (3 yüz + 60/78 bölgeli çubuk + metin durumu)
            joyFace = new FaceGlyph(20);
            var joyBox = StatBox("SATISFACTION", joyFace, out _, out joy, out joyState, withState: true);
            meterJoy = ZonedMeter(joyBox, GaugeInfo.JoyThresholds, new[] { "jz0", "jz1", "jz2" }, "good");

            // 6. CUSTOMER TRUST (terazi + 3 parçalı çubuk)
            trustScale = new ScaleGlyph(20);
            var trustBox = StatBox("CUSTOMER TRUST", trustScale, out _, out trust, out _);
            var segRow = Box("he-trust-segs", trustBox);
            trustSegs = new VisualElement[3];
            for (int i = 0; i < 3; i++) trustSegs[i] = Box("he-trust-seg", segRow);

            // 7. GUESTS (misafir / salon kapasitesi sayacı)
            var guestsBox = StatBox("GUESTS", new Icon(Ico.Guest, 20), out _, out guests, out _, last: true);
            meterGuests = PlainMeter(guestsBox, "good");

            tip = Box("he-tip", layer); tip.Add(Hud.Text("", "he-tip-text")); HideTip();
            foreach (var (stat, name, about) in Gauges) Explain(GaugeBoxOf(stat), stat, $"{name}: {about}");
            Explain(GaugeBoxOf(Stat.Cash), Stat.Cash, "Cash: the money in your till. Winners are paid from it, and robbers want it.");
            ExplainCustom(guestsBox, "gauge Guests", () => GaugeInfo.GuestsTip(G));
        }

        Label ValueOf(Stat stat) => stat switch { Stat.Reputation => rep, Stat.Heat => heat, Stat.Satisfaction => joy, _ => trust };
        VisualElement GaugeBoxOf(Stat stat) => stat == Stat.Cash ? cash.parent.parent : ValueOf(stat).parent.parent;

        /// Fare göstergenin üzerindeyken altında tek cümle durur.
        void Explain(VisualElement gauge, Stat stat, string text)
        {
            gauge.pickingMode = PickingMode.Position; gauge.name = "gauge " + stat;
            gauge.RegisterCallback<PointerEnterEvent>(_ =>
            {
                ShowTip(gauge, G == null ? text : stat == Stat.Heat ? text + GaugeInfo.HeatNote(G) : stat == Stat.Cash && RobberyEvent.RiskLine(G) is { Length: > 0 } risk ? $"{text} {risk}" : text);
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
            const float wide = 380;
            Rect at = layer.WorldToLocal(gauge.worldBound), bar = layer.WorldToLocal(gauge.parent.worldBound);
            tip.Q<Label>().text = text;
            tip.style.width = wide; tip.style.right = StyleKeyword.Auto; tip.style.bottom = StyleKeyword.Auto; hinted = null;
            tip.style.left = Mathf.Clamp(at.center.x - wide / 2, bar.xMin, Mathf.Max(bar.xMin, bar.xMax - wide));
            tip.style.top = bar.yMax + 8;
            tip.BringToFront();
            Show(tip, true);
        }

        // ---------- tooltip ----------
        VisualElement hinted; // ipucu açık olan eleman
        /// Unity tooltip'i yalnız editörde gösterir, oyunda burası gösterir (#678).
        void Hints()
        {
            layer.RegisterCallback<PointerOverEvent>(e => { for (var v = e.target as VisualElement; v != null && v != layer; v = v.parent) if (!string.IsNullOrEmpty(v.tooltip)) { Hint(v); return; } });
            layer.RegisterCallback<PointerOutEvent>(_ => Unhint());
            layer.schedule.Execute(() => { if (hinted is { panel: null }) Unhint(); }).Every(200); // altındaki pencere kapandı ya da yeniden çizildi
        }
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
            tip.BringToFront(); Show(tip, true); hinted = v;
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
        /// Büyük yazıda üst çubuğun bütün sayılarıyla kapladığı en. Köşe düğmelerinden artan yer bundan azsa (4:3 ekran) simgeler gizlenir, aralar daralır (#729).
        const float TightBar = 1050;
        void HideTip() { if (tip != null) Show(tip, false); }

        public VisualElement DoorActions => actions;
        void OpenButton(VisualElement host)
        {
            open = Box("open he-ready", host, true); open.Add(new Icon(Ico.Door, 30)); var t = Box("open-text", open); t.Add(Hud.Text("Open the doors", "open-title")); t.Add(openSub = Hud.Text("", "open-sub"));
            open.RegisterCallback<ClickEvent>(_ => { if (G.WhyClosed() is { } why) { Sfx.Play("no"); Hud.I.Toast(why); } else if (!G.PressOpen()) { Sfx.Play("click"); Door(); } });
        }

        void Values()
        {
            if (top == null || G == null) return;
            float repVal = G.Get(Stat.Reputation), heatVal = G.Get(Stat.Heat), joyVal = G.Get(Stat.Satisfaction);

            rep.text = repVal.ToString("0");
            meterRep.style.width = Length.Percent(repVal);

            // Heat: sayı + durum yazısı + bölge rengi
            int hz = GaugeInfo.HeatZone(heatVal);
            heat.text = heatVal.ToString("0");
            bool safe = GaugeInfo.RaidFree(G);
            heatState.text = GaugeInfo.HeatState(heatVal, safe);
            heatState.EnableInClassList("he-low", hz >= 2 && !safe);
            meterHeat.style.width = Length.Percent(heatVal);
            for (int i = 0; i < 4; i++) meterHeat.EnableInClassList("hz" + i, hz == i);

            // Satisfaction: 3 yüz + sayı + durum yazısı + bölge rengi
            int jz = GaugeInfo.JoyZone(joyVal);
            joy.text = joyVal.ToString("0");
            joyState.text = GaugeInfo.JoyState(joyVal);
            joyState.EnableInClassList("he-low", jz == 0);
            meterJoy.style.width = Length.Percent(joyVal);
            for (int i = 0; i < 3; i++) meterJoy.EnableInClassList("jz" + i, jz == i);
            joyFace?.SetMood(jz);

            // Customer trust: terazi + 3 parça
            var tl = G.Trust;
            trust.text = tl.ToString();
            trust.EnableInClassList("he-low", tl == TrustLevel.Low);
            trustScale?.SetLevel(tl);
            int segs = GaugeInfo.TrustSegments(tl);
            if (trustSegs != null)
                for (int i = 0; i < trustSegs.Length; i++)
                {
                    bool on = i < segs;
                    trustSegs[i].EnableInClassList("on", on);
                    trustSegs[i].EnableInClassList("low", on && tl == TrustLevel.Low);
                    trustSegs[i].EnableInClassList("mid", on && tl == TrustLevel.Medium);
                    trustSegs[i].EnableInClassList("high", on && tl == TrustLevel.High);
                }

            UpdateGuests();
        }

        void UpdateGuests()
        {
            if (guests == null || G == null) return;
            (cachedInside, cachedCapacity) = GaugeInfo.GuestsNow(G);
            guests.text = $"{cachedInside}/{cachedCapacity}";
            float pct = cachedCapacity > 0 ? Mathf.Clamp01((float)cachedInside / cachedCapacity) * 100f : 0f;
            meterGuests.style.width = Length.Percent(pct);
            meterGuests.EnableInClassList("gold", cachedCapacity > 0 && cachedInside >= cachedCapacity);
            meterGuests.EnableInClassList("good", cachedCapacity == 0 || cachedInside < cachedCapacity);
        }

        /// Alt çubuktaki yönetim düğmelerinin canlı rozetlerini günceller.
        void UpdateBadges()
        {
            if (G == null || G.Venue == null || badges.Count == 0) return;

            void SetBadge(string key, string text, string kind = null)
            {
                if (!badges.TryGetValue(key, out var b) || b == null) return;
                bool show = !string.IsNullOrEmpty(text);
                Show(b, show);
                if (!show) return;
                b.text = text;
                b.EnableInClassList("warn", kind == "warn");
                b.EnableInClassList("good", kind == "good");
            }

            if (G.Find<Staff>() is { } staff)
            {
                int empty = staff.EmptyTables().Count;
                if (empty > 0) SetBadge("Staff", empty.ToString(), "warn");
                else if (staff.All.Count > 0) SetBadge("Staff", staff.All.Count.ToString());
                else SetBadge("Staff", null);
            }

            if (G.Find<Rooms>() is { } rooms)
            {
                int owned = G.Venue.hall.rooms.Count, limit = Rooms.Limit;
                bool canBuy = false;
                foreach (var r in Rooms.OnSale)
                {
                    if (Rooms.Has(r.kind)) continue;
                    var sizes = r.outside ? new float[] { 0 } : Rooms.Sizes(r.kind);
                    foreach (float w in sizes) if (rooms.WhyNot(r, w) == null) { canBuy = true; break; }
                    if (canBuy) break;
                }
                SetBadge("Rooms", limit > 0 ? $"{owned}/{limit}" : null, canBuy ? "good" : null);
            }

            int broken = 0;
            foreach (var d in G.Venue.hall.items) if (Wear.IsBroken(d)) broken++;
            if (broken > 0) SetBadge("Venue", broken.ToString(), "warn");
            else if (G.Find<Renovation>() is { } reno)
            {
                int ready = 0;
                foreach (var r in VenueNumbers.Renovations) if (!Renovation.Has(r.kind) && reno.WhyNot(r) == null) ready++;
                SetBadge("Venue", ready > 0 ? ready.ToString() : null, ready > 0 ? "good" : null);
            }
            else SetBadge("Venue", null);

            if (G.Find<Debt>() is { } debt)
            {
                var bank = debt.Of(Lender.Bank);
                var shark = debt.Of(Lender.Shark);
                int count = (bank.left > 0 ? 1 : 0) + (shark.left > 0 ? 1 : 0);
                bool missed = bank.misses > 0 || shark.misses > 0;
                SetBadge("Loans", count > 0 ? count.ToString() : null, missed ? "warn" : null);
            }
        }

        internal void PhaseChanged()
        {
            ClearPage(); HideTip(); windowOf = null; cashShown = G.Cash;
            ApplyVenueTheme(G.Venue?.tier ?? 1);
            Values(); UpdateBadges(); ShowTimed();
            Show(top, G.Phase is not (Phase.Report or Phase.Over));
            Show(open, G.Phase == Phase.Day);
            Show(menu, G.Phase == Phase.Day && !GameMode.FullScreen);
            Show(dock, G.Phase == Phase.Day && !GameMode.FullScreen);
            Show(actions, G.Phase == Phase.Day && !GameMode.FullScreen);
            if (!GameMode.FullScreen) return;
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
            int heat = Mathf.RoundToInt(g.Get(Stat.Heat));
            if (RaidRisk.Chance(g) > 0)
            {
                if (heat >= TrappedHeat && RaidRisk.Trapped(g)) return ($"Raid risk {RaidRisk.Percent(g)}. A bribe costs {Lang.Money(RaidRisk.Bribe(g))}, you have {Lang.Money(g.Cash)}", DoorLook.Warn);
                if (heat >= RaidHeat) return ($"Raid risk {RaidRisk.Percent(g)} tonight. Costs {Lang.Money(costs.Tonight)}", DoorLook.Warn);
            }
            int win = costs.BiggestWin;
            if (g.Cash < win) return ($"Low cash: biggest win {Lang.Money(win)}, you have {Lang.Money(g.Cash)}. Costs {Lang.Money(costs.Tonight)}", DoorLook.Warn);
            return (costs.Bill, DoorLook.Ready);
        }
        void Door()
        {
            var (text, look) = DoorLine(G); openSub.text = text; openSub.EnableInClassList("he-warn", look == DoorLook.Warn);
            open.EnableInClassList("he-ready", look is DoorLook.Ready or DoorLook.Warn); open.EnableInClassList("he-ask", look == DoorLook.Ask); open.EnableInClassList("he-shut", look == DoorLook.Shut); LayoutZones();
        }

        /// Dağıtılmış gündüz bölgelerini dükkân çekmecesine, yan panele ve köşe kutularına değmeyecek biçimde hizalar (#674).
        void LayoutZones()
        {
            if (layer == null || layer.parent == null || !(layer.layout.height > 1)) return;
            float dockTop = Hud.I ? Hud.I.DockTop : 0f;
            float lift = dockTop > 1 ? Mathf.Max(98f, layer.layout.height - dockTop + 12f) : 98f;

            bool large = Settings.Text == TextSize.Large; // büyük yazıda alt orta dar kalır, düzen değişir (#670)
            if (menu != null) menu.style.bottom = lift;
            if (actions != null)
            {
                actions.style.bottom = lift;
                actions.style.right = large || Hud.I && Hud.I.SideOpen ? 366f : 20f; // büyük yazıda hep hedef panelinin yanında durur
            }
            if (dock != null && large)
            {
                dock.RemoveFromClassList("he-tight");
                // yönetim düğmeleri solda, haritanın üstünde alt alta; üst çubuğa kadar sığmıyorsa haritanın yanında
                float over = lift + menu.layout.height + 6f;
                bool fits = layer.layout.height - over - dock.layout.height > top.layout.yMax;
                dock.style.bottom = fits ? over : lift;
                dock.style.left = fits ? 20f : 20f + menu.layout.width + 8f;
                dock.style.width = StyleKeyword.Auto;
            }
            else if (dock != null && layer.parent.Q(className: "bl") is { } bl && layer.parent.Q(className: "br") is { } br && bl.layout.width > 1 && br.layout.width > 1)
            {
                float leftEdge = bl.layout.xMax + 10f;
                float rightEdge = br.layout.xMin - 10f;
                float avail = Mathf.Max(0f, rightEdge - leftEdge);
                dock.style.bottom = StyleKeyword.Null;
                dock.style.left = leftEdge;
                dock.style.width = avail;
                dock.EnableInClassList("he-tight", avail < 760f); // 4:3 ekranda düğmelerin boşlukları daralır, yazıları sığar (#729)
            }
        }

        void Update()
        {
            if (G == null || top == null) return;
            ApplyVenueTheme(G.Venue?.tier ?? 1);
            float c = G.Cash; cashShown = Mathf.Abs(c - cashShown) < 1 ? c : Mathf.Lerp(cashShown, c, 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime)); cash.text = Lang.Money(cashShown); cash.EnableInClassList("he-low", cashShown < 0);
            bool dark = G.Phase is Phase.Night or Phase.Closing;
            nightName.text = dark ? $"NIGHT {G.Night}" : "NIGHT";
            night.text = dark ? G.ClockText : G.Core.endless ? $"{G.Night}" : $"{G.Night} / {Tuning.Nights}";
            if (meterNight != null)
            {
                float nightPct = dark ? Mathf.Clamp01(G.Clock / Tuning.NightLength) * 100f : G.Core.endless ? 100f : Mathf.Clamp01((float)G.Night / Tuning.Nights) * 100f;
                meterNight.style.width = Length.Percent(nightPct);
            }

            right.style.right = Hud.I.SideOpen ? 366 : 20;
            Show(right, !Hud.I.HelpOpen); // yardım penceresinin üstüne binmesin
            // büyük yazıda yardım bütün enini kaplar: iki yandaki düğmeler o sırada çekilir (#670)
            foreach (var side in new[] { menu, actions, dock }) side.style.visibility = Hud.I.HelpOpen && Settings.Text == TextSize.Large ? Visibility.Hidden : StyleKeyword.Null;
            float corner = Hud.I ? Hud.I.TopRightWidth : CornerWide;
            top.EnableInClassList("he-tight", Settings.Text == TextSize.Large && top.layout.width - corner < TightBar);
            float crowd = top[0].layout.width + 2 * corner - top.layout.width;
            top.style.paddingRight = crowd > 0 ? Mathf.Min(crowd, corner) : 0; // dar ekranda ya da büyük yazıda çubuk köşe düğmelerine değmeden sola kayar

            if (G.Phase == Phase.Day)
            {
                LayoutZones();
                if (Time.frameCount % 10 == 0) { Door(); UpdateBadges(); UpdateGuests(); }
            }
            else if (dark && Time.frameCount % 12 == 0)
            {
                UpdateGuests();
            }

            var kb = Keyboard.current; if (kb == null || PauseMenu.On || Narrator.Busy || PhotoMode.On) return;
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
