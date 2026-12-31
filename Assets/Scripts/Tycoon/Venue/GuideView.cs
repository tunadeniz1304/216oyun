using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// İki rehberin de ekranı (ilk gece ve yeni mekânın ilk günü): her adımda tek ok ve tek cümle. Kapalı menü düğmelerini soluklaştırır,
    /// pasif "Open the doors" düğmesine basılınca oyuncuyu eksik olan yere götürür.
    /// Başkasının paneline eleman eklemez; düğmelerini bulup üstünü gösterir. Bulamazsa cümle oksuz görünür, oyun yine oynanır.
    [DefaultExecutionOrder(66)]
    public class GuideView : MonoBehaviour
    {
        public static GuideView I;

        /// Okun gösterdiği: arayüzde bir düğme ya da salonda bir alan.
        class Cue
        {
            public string text;
            public VisualElement at;
            /// Aynı çerçeveye giren ikinci öğe (#675): iki başlangıç masası birlikte gösterilir.
            public VisualElement also;
            /// Salondaki alanın köşeleri (dünya) ve yüksekliği.
            public Obb? area;
            public float height;
        }

        FirstNight first;
        Game game;
        TycoonHud hud;
        VisualElement root, layer, say, arrow, ring, note, open, foot, skip;
        Label words, count;
        Cue cue;
        Side facing;
        Rect lastTarget;
        string lastText;
        float nextFit, leadAt = -9;
        bool wiredMenu, lastGuiding, shutInit;

        static BuildController B => BuildController.I;
        static World W => World.I;

        /// Ekranda yazan cümle; yönlendirme görünmüyorsa null.
        public string Sentence => cue?.text;
        /// Okun ucu, panel ölçüsünde.
        public Vector2 Tip { get; private set; }
        /// Gösterilen yerin ekrandaki dikdörtgeni.
        public Rect Target => lastTarget;
        public Rect Bubble => say.worldBound;

        public static void Attach(TycoonHud hud, FirstNight first, Game game)
        {
            var v = new GameObject("GuideView").AddComponent<GuideView>();
            v.first = first;
            v.game = game;
            v.hud = hud;
            v.Build(hud.GetComponent<UIDocument>().rootVisualElement);
            I = v;
        }

        void Build(VisualElement doc)
        {
            root = doc;
            layer = TycoonHud.Box("root", doc);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Sheet);
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            ring = TycoonHud.Box("fn-ring", layer);
            ring.generateVisualContent += DrawArea;
            note = TycoonHud.Box("fn-note", layer);
            note.Add(new Icon(Ico.Lock, 18));
            note.Add(Hud.Text(FirstNight.LaterItems, "fn-note-text"));
            arrow = TycoonHud.Box("fn-arrow", layer);
            arrow.generateVisualContent += DrawArrow;
            say = TycoonHud.Box("fn-say", layer);
            say.Add(words = Hud.Text("", "fn-words"));
            foot = TycoonHud.Box("fn-foot", say); // yalnız yeni mekânın rehberinde
            foot.Add(count = Hud.Text("", "fn-count"));
            foot.Add(skip = Hud.Btn(null, "Skip guide", first.EndTour, null, "fn-skip"));
            Hide();
        }
        static StyleSheet Sheet => Resources.Load<StyleSheet>("UI/Tycoon/FirstNight");

        void OnDestroy() { if (I == this) I = null; }

        // ---------- her kare ----------
        void LateUpdate()
        {
            if (Game.I != game) { layer.RemoveFromHierarchy(); Destroy(gameObject); return; }
            Wire();
            if (!shutInit || lastGuiding != first.Guiding) { shutInit = true; lastGuiding = first.Guiding; Shut(); }
            bool active = first.Guiding || first.Touring;
            bool hidden = !active || PhotoMode.On || Hud.I.HelpOpen;
            if (hidden)
            {
                if (layer.style.display != DisplayStyle.None) { Hide(); layer.style.display = DisplayStyle.None; }
                return;
            }
            if (layer.style.display != DisplayStyle.Flex) layer.style.display = DisplayStyle.Flex;

            bool free = game.Phase == Phase.Day && !VenueIntro.Playing && !Narrator.Busy && !SaveUI.ModalOpen && game.Find<Events>()?.Card == null && !(StoryUI.I && StoryUI.I.Talking);
            if (free && first.Advance() is > 0 and var gift) Hud.I.Toast($"The coffee house lends a hand: {Lang.Money(gift)}", true);
            Note(free && first.Guiding);
            cue = !free ? null : first.Guiding ? Now() : Tour();
            Foot();
            if (cue == null) { Hide(); return; }
            Point();
        }

        /// Menü katmanına ve "Open the doors" düğmesine bağlanır. İkisi de her oyunda bir kere kurulur.
        void Wire()
        {
            if (!wiredMenu)
            {
                var menu = TycoonHud.I?.Layer ?? root;
                if (menu != null)
                {
                    wiredMenu = true;
                    menu.styleSheets.Add(Sheet);
                    menu.RegisterCallback<ClickEvent>(MenuClicked, TrickleDown.TrickleDown);
                }
            }
            if (open == null && (open = root.Q(className: "he-bottom")?.Q(className: "open")) != null)
                open.RegisterCallback<ClickEvent>(_ => { if (game.Phase == Phase.Day && game.WhyClosed() != null) Lead(); });
        }

        // ---------- kapalı menü ----------
        /// İlk gece açılana kadar menüde yalnız harita açıktır. Yeni bir sistemin düğmesi de kendiliğinden kapalı gelir.
        void Shut()
        {
            foreach (var b in root.Query(className: "he-menu").ToList())
                b.EnableInClassList("fn-later", first.Guiding && b.name != CityMap.ButtonName);
        }

        void MenuClicked(ClickEvent e)
        {
            for (var b = e.target as VisualElement; b != null && b != root; b = b.parent)
            {
                if (!b.ClassListContains("fn-later")) continue;
                e.StopImmediatePropagation();
                Sfx.Play("no");
                Hud.I.Toast(FirstNight.Later, true);
                Lead();
                return;
            }
        }

        /// Dükkânın üst sırasında, seçili grubun adının sağında (#1156): neden bu kadar az eşya var?
        void Note(bool on)
        {
            var title = on && Hud.I.DrawerOpen && !hud.Blocks ? Seen(root.Q(className: "drawer"))?.Q(className: "tray-title") : null;
            note.style.display = title != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (title == null) return;
            const float high = 38;
            var r = layer.WorldToLocal(title.worldBound);
            note.style.left = r.xMax + 16;
            note.style.top = r.center.y - high / 2;
            note.style.height = high;
        }

        // ---------- eksik olan yere götürme ----------
        /// Gece açılamıyorsa oyuncuyu nedenine götürür. İlk geceden sonra da çalışır (krupiyesiz masa).
        public void Lead()
        {
            if (game.Phase != Phase.Day || game.Find<Events>()?.Card != null) return; // cevap bekleyen kart zaten ekranda
            leadAt = Time.unscaledTime;
            hud.CloseWindow();
            B.Cancel();
            if (first.Problem is { } d && W.items.TryGetValue(d.id, out var table)) { B.Select(table); IsoCamera.I.Frame(); return; }
            if (first.Step != GuideStep.Table) return;
            B.Select(null);
            if (!Hud.I.DrawerOpen) Press(ItemsButton);
        }

        VisualElement ItemsButton => Seen(root.Q(className: "bl")?.Q(className: "btn"));

        /// Düğmeye oyuncu basmış gibi olur.
        static void Press(VisualElement e)
        {
            if (e == null) return;
            using var click = ClickEvent.GetPooled();
            click.target = e;
            e.SendEvent(click);
        }

        // ---------- şimdi ne gösterilecek ----------
        static Cue Say(string text, VisualElement at) => new() { text = text, at = at };
        static Cue Say(string text, PlacedItem at) => new() { text = text, area = at.Footprint, height = at.built.height * at.data.scale };

        Cue Now()
        {
            if (B.mode == BuildController.Mode.Move) return null; // eşya elindeyken ok araya girmesin

            // açık pencere salonu kapatır: ya içindeki düğme ya da kapatma işareti
            if (root.Q("window") is { } window)
                return first.Step == GuideStep.Dealer && Dealers().Count == 0 && window.Q(className: "hire") is { } hire
                    ? Say("Hire a dealer for your table.", hire)
                    : Say("Close this to go on.", window.Q(className: "x"));

            switch (first.Step)
            {
                case GuideStep.Table:
                    if (B.mode == BuildController.Mode.Place) return new Cue { text = "Click the floor to put it down.", area = Spot(B.ghost.data) };
                    if (!Hud.I.DrawerOpen) return Say("Open the shop.", ItemsButton);
                    var pick = Say("Buy your first game table.", Card(first.Cheapest?.key));
                    pick.also = Card(first.Second?.key);
                    return pick;

                case GuideStep.Dealer:
                    return GiveDealer(B.selected && HouseEdge.Of(B.selected.data.type) != null && game.OutOfUse(B.selected.data) != null, first.Problem);

                case GuideStep.Reach:
                    return first.Problem is { } far && W.items.TryGetValue(far.id, out var stuck) ? Say("Drag this table to where guests can reach it.", stuck) : null;

                case GuideStep.Open:
                    return game.WhyClosed() == null ? Say("Start your first night.", open) : null;
            }
            return null;
        }

        /// Masaya krupiye verme. ready: krupiye isteyen masa zaten seçili; değilse table gösterilir.
        Cue GiveDealer(bool ready, ItemData table)
        {
            if (!ready) return table != null && W.items.TryGetValue(table.id, out var item) ? Say("Click your table.", item) : null;
            var picks = root.Q(className: "staff-picks");
            if (picks == null) return Say("Give this table a dealer.", root.Q(className: "staff-seat")?.Q(className: "btn"));
            var dealers = Dealers();
            if (dealers.Count == 0) return Say("Hire a dealer for this table.", picks.Q(className: "pick"));
            // önce boştaki: yeni mekânda öteki masanın krupiyesi yerinden kalkmasın
            var w = dealers.Find(x => x.apprentice && x.table == 0) ?? dealers.Find(x => x.table == 0) ?? dealers.Find(x => x.apprentice) ?? dealers[0];
            var pick = picks.Query(className: "pick").ToList().Find(b => b.Q<Label>()?.text.StartsWith(w.name) == true) ?? picks.Q(className: "pick");
            return Say(w.apprentice ? $"Pick {w.name}, your apprentice." : $"Pick {w.name}, your dealer.", pick);
        }

        // ---------- yeni mekânın ilk günü ----------
        TourStep step;
        RoomDef room;
        int stepAt = -99;
        VisualElement finished; // içinde bir adımı bitirdiği, daha açık duran pencere

        /// Adım her karede değil arada bir aranır: oda ve tadilat şartlarına bakmak pahalı.
        void FindStep()
        {
            if (Time.frameCount - stepAt < 8 && !first.Did(step)) return;
            stepAt = Time.frameCount;
            var was = step;
            step = first.Tour;
            if (step != was && first.Did(was) && root.Q("window") is { } window && NameOf(window) == WindowOf(was)) finished = window;
            room = step == TourStep.Room ? first.FirstRoom : step == TourStep.Stage ? Rooms.Def(RoomKind.Stage) : null;
        }

        /// Sahne adımının cümleleri: rolün adı işe alma listesindekiyle aynı yerden gelir.
        public static string NeedPerformer => $"Your stage needs a {StaffTuning.Title(Role.Singer).ToLowerInvariant()}. Open Staff.";
        public static string ChoosePerformer => $"Choose {StaffTuning.Title(Role.Singer)}.";
        public static string HirePerformer => $"Hire a {StaffTuning.Title(Role.Singer).ToLowerInvariant()}.";

        /// Hiçbir şey kapalı değildir: oyuncu başka bir işle uğraşırken susar.
        Cue Tour()
        {
            FindStep();
            if (B.mode == BuildController.Mode.Move || Decorating.On) return null;
            if (root.Q("window") is { } window) return InWindow(window, NameOf(window));
            if (B.mode == BuildController.Mode.Place)
                return step == TourStep.Table && Staff.NeedsDealer(B.ghost.data) || step == TourStep.Machine && B.ghost.data.type == FirstNight.Machine
                    ? new Cue { text = "Click the floor to put it down.", area = Spot(B.ghost.data) } : null;

            switch (step)
            {
                case TourStep.Table:
                    if (first.NoDealer is not { } table) return InShop(first.Cheapest, 0, "Start with a game table.");
                    return GiveDealer(B.selected && Staff.NeedsDealer(B.selected.data) && !game.Find<Staff>().HasDealers(B.selected.data), table);
                case TourStep.Machine: return InShop(Catalog.Get(FirstNight.Machine), 1, "New here: video poker. It needs no dealer.");
                case TourStep.Wiring: return Say("The old wiring runs only 2 machines. Open Venue.", Menu("Venue"));
                case TourStep.Room: return Say("Now add your first room. Open Rooms.", Menu("Rooms"));
                case TourStep.Stage: return Say("New here: a stage. Open Rooms.", Menu("Rooms"));
                case TourStep.Singer: return Say(NeedPerformer, Menu("Staff"));
                case TourStep.Rest:
                    if (first.NeedsLoan) return Say("Not enough cash to start? Open Loans.", Menu("Loans"));
                    return game.WhyClosed() == null ? Say("The rest can wait until you have more cash.", open) : null;
                case TourStep.Done:
                    return game.WhyClosed() != null ? null : Say(game.Venue.tier == 3 ? "All set. Later, a VIP room can bring whales." : "All set. Open the doors when you are ready.", open);
            }
            return null;
        }

        Cue InShop(ItemDef item, int tab, string text)
        {
            if (!Hud.I.DrawerOpen) return Say("Open the shop.", ItemsButton);
            if (Card(item?.key) is { } card) return Say(text, card);
            var chip = Hud.I.TabOf(Catalog.Categories[tab]);
            return Say($"Look under {chip.tooltip}.", chip);
        }

        /// Adımın penceresi açıksa içindeki düğme, biten adımınki açıksa kapatma işareti. Başka pencerede susar.
        Cue InWindow(VisualElement window, string name)
        {
            switch (step)
            {
                case TourStep.Table when name == "Staff" && Dealers().Count == 0 && window.Q(className: "staff-cards") is { } people:
                    return Say("Hire a dealer for your table.", people);
                case TourStep.Wiring when name == "Venue":
                    return Say("Buy the new wiring.", CardOf(window, "vs-work", "vs-name", Renovation.Of(RenovationKind.Electricity).name)); // kartın tamamı: cümle etkisini anlatan yazıyı örtmesin
                case TourStep.Room or TourStep.Stage when name == "Rooms":
                    var card = room != null ? CardOf(window, "rooms-card", "rooms-name", room.name) : null;
                    if ((step == TourStep.Room ? window : card)?.Q(className: "ask") is { } sure) return Say("Click again to buy it.", sure);
                    return Say(step == TourStep.Stage ? "Buy the stage." : "Pick a room. This one is the cheapest.", card?.Query(className: "rooms-buy").ToList().Find(b => !b.ClassListContains("off")));
                case TourStep.Singer when name == "Staff":
                    var role = CardOf(window, "staff-role-btn", "staff-role-name", StaffTuning.Title(Role.Singer));
                    if (role == null) return Say("Look for new people.", window.Q(className: "staff-tabs")?.Query(className: "tab").ToList()[1]);
                    return role.ClassListContains("on") ? Say(HirePerformer, window.Q(className: "staff-cards")) : Say(ChoosePerformer, role);
            }
            return window == finished ? Say("Close this to go on.", window.Q(className: "x")) : null;
        }
        static string NameOf(VisualElement window) => window.Q<Label>(className: "side-title")?.text;
        static string WindowOf(TourStep s) => s switch { TourStep.Wiring => "Venue", TourStep.Room or TourStep.Stage => "Rooms", TourStep.Table or TourStep.Singer => "Staff", _ => null };

        /// Başlığında bu ad yazan kart.
        static VisualElement CardOf(VisualElement window, string card, string label, string name) =>
            window.Query(className: card).ToList().Find(c => c.Q<Label>(className: label)?.text == name);
        VisualElement Menu(string name) => Seen(root.Query(className: "he-menu").ToList().FirstOrDefault(b => b.name == name));

        /// Cümlenin altı: kaçıncı adım ve atlama düğmesi. İlk gecede yoktur, o rehber atlanmaz.
        void Foot()
        {
            bool tour = cue != null && !first.Guiding;
            foot.style.display = tour ? DisplayStyle.Flex : DisplayStyle.None;
            if (!tour) return;
            var steps = FirstNight.StepsOf(game.Venue.tier);
            int at = Array.IndexOf(steps, step);
            count.text = at < 0 ? "" : $"{at + 1} of {steps.Length}";
            skip.Q<Label>().text = at < 0 ? "Close guide" : "Skip guide";
        }

        List<Worker> Dealers() => game.Find<Staff>()?.All.Where(w => w.Role == Role.Dealer).ToList() ?? new List<Worker>();
        VisualElement Card(string key) => Seen(root.Query(className: "card").ToList().Find(c => (string)c.userData == key));
        /// Ekranda görünmüyorsa null.
        static VisualElement Seen(VisualElement e) => e is { panel: not null } && e.resolvedStyle.display == DisplayStyle.Flex && e.worldBound.width > 1 ? e : null;

        // ---------- masaya yer ----------
        string spotFor;
        Obb? spot;

        /// Elindeki masanın sığdığı ve müşterinin ulaşabildiği, odanın ortasına en yakın yer.
        Obb? Spot(ItemData ghost)
        {
            string key = $"{ghost.ShapeKey}|{ghost.rot}|{ghost.scale}|{W.NavVersion}";
            if (key == spotFor) return spot;
            spotFor = key;
            spot = FreeSpot(W, ghost) is { } d ? PlacedItem.FootprintOf(d, Catalog.Build(d)) : null;
            return spot;
        }

        /// Eşyanın sığdığı, kapıdan yürünebilen ve odanın ortasına en yakın yer. Yoksa null.
        public static ItemData FreeSpot(World w, ItemData item)
        {
            ItemData best = null;
            float near = float.MaxValue;
            var room = w.data.room;
            int door = w.nav.Region(new Vector2(-room.w / 2 + .5f, 0));
            for (float x = -room.w / 2; x <= room.w / 2; x += .25f)
                for (float z = -room.d / 2; z <= room.d / 2; z += .25f)
                {
                    if (x * x + z * z >= near) continue;
                    var d = item.Clone();
                    d.x = x;
                    d.z = z;
                    w.ClampToRoom(d);
                    if (d.x != x || d.z != z || w.nav.Region(new Vector2(x, z)) != door || !w.CanPlace(d, out _)) continue;
                    best = d;
                    near = x * x + z * z;
                }
            return best;
        }

        // ---------- yerleşim ----------
        /// Cümlenin gösterilen yere göre yanı.
        public enum Side { Up, Right, Left, Down }
        const float ArrowLong = 62, ArrowShort = 34, ArrowWide = 56, Edge = 14, Gap = 5;

        string revealed;
        /// Pencerede listenin altında kalan yeri görünür kılar. Bir kere: sonra oyuncu istediği yere kaydırır.
        void Reveal()
        {
            if (Listed(cue.at) is not { } list) return;
            string key = $"{cue.text}|{list.contentViewport.layout.height:0}|{list.contentContainer.layout.height:0}";
            if (key == revealed) return;
            revealed = key;
            if (Clear(cue.at, list)) return;
            // kart sığıyorsa bütünü görünsün: oyuncu neyi aldığını okur
            var card = cue.at;
            while (card.parent != null && !card.ClassListContains("rooms-card") && card.parent != list.contentContainer) card = card.parent;
            list.ScrollTo(card.worldBound.height <= list.contentViewport.worldBound.height ? card : cue.at);
        }

        /// Pencerenin içinde kaydırılan listedeyse o liste.
        ScrollView Listed(VisualElement e) => Seen(e)?.GetFirstAncestorOfType<ScrollView>() is { } list && root.Q("window") is { } window && window.Contains(list) ? list : null;

        /// Gösterilen yer listenin görünen kısmında mı? Yarısından azı görünüyorsa ok oraya bakmaz.
        static bool Clear(VisualElement e, ScrollView list, float part = .99f)
        {
            Rect a = e.worldBound, b = list.contentViewport.worldBound;
            return Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin) >= Mathf.Min(a.height, b.height) * part;
        }

        void Point()
        {
            Reveal();
            bool seen = TargetRect(out var target);
            var size = say.layout.size;
            bool fresh = lastText != cue.text;
            if (fresh) { lastText = cue.text; words.text = cue.text; }
            say.style.display = DisplayStyle.Flex;
            ring.style.display = arrow.style.display = seen ? DisplayStyle.Flex : DisplayStyle.None;

            // yazı yeni değiştiyse ölçüsü gelecek karede belli olur, o zamana kadar görünmez
            bool ready = !fresh && size.x > 1;
            foreach (var e in new[] { say, arrow, ring }) e.style.opacity = ready ? 1 : 0;
            if (!ready) { nextFit = 0; lastTarget = target; return; }

            if (!seen)
            {
                say.style.left = (layer.layout.width - size.x) / 2;
                say.style.top = 170;
                return;
            }

            var move = Vector2.Max(Abs(target.min - lastTarget.min), Abs(target.max - lastTarget.max));
            if (Time.unscaledTime > nextFit || Mathf.Max(move.x, move.y) > 1)
            {
                nextFit = Time.unscaledTime + .25f;
                lastTarget = target;
                // iki kart birlikte çerçeveliyken ok ilkini gösterir, aradaki boşluğu değil
                var aim = Seen(cue.also) != null ? layer.WorldToLocal(cue.at.worldBound) : target;
                var (screen, solids) = (new Rect(Vector2.zero, layer.layout.size), Solids());
                var (at, bubble, stem) = Fit(aim, size, screen, solids, weights);
                // ilk karta giden yol bir sekmenin ya da başlığın üstünden geçiyorsa ok son kartı gösterir (#1158)
                if (Seen(cue.also) != null && Blocked(stem, solids))
                {
                    var last = Fit(layer.WorldToLocal(cue.also.worldBound), size, screen, solids, weights);
                    if (!Blocked(last.arrow, solids)) (at, bubble, stem) = last;
                }
                facing = at;
                say.style.left = bubble.x;
                say.style.top = bubble.y;
                arrow.style.left = stem.x;
                arrow.style.top = stem.y;
                arrow.style.width = stem.width;
                arrow.style.height = stem.height;
                arrow.MarkDirtyRepaint();
                Tip = at switch
                {
                    Side.Up => new Vector2(stem.center.x, stem.yMax),
                    Side.Down => new Vector2(stem.center.x, stem.yMin),
                    Side.Left => new Vector2(stem.xMax, stem.center.y),
                    _ => new Vector2(stem.xMin, stem.center.y)
                };
                var grow = cue.at != null ? 5f : 0;
                ring.style.left = target.x - grow;
                ring.style.top = target.y - grow;
                ring.style.width = target.width + grow * 2;
                ring.style.height = target.height + grow * 2;
                ring.EnableInClassList("area", cue.at == null);
                ring.MarkDirtyRepaint();
            }

            // ok gösterdiği yere doğru yavaşça gidip gelir; "götür" denince bir an daha hızlı ve uzun
            float hurry = Mathf.Clamp01(1.2f - (Time.unscaledTime - leadAt));
            float beat = (Mathf.Sin(Time.unscaledTime * (hurry > 0 ? 16 : 5)) - 1) * (4 + 6 * hurry);
            var way = facing switch { Side.Up => Vector2.up, Side.Down => Vector2.down, Side.Left => Vector2.right, _ => Vector2.left };
            arrow.style.translate = say.style.translate = new Translate(way.x * beat, Mathf.Max(way.y * beat, -Mathf.Max(0, say.layout.y))); // sallanırken ekranın tepesinden çıkmaz
            ring.style.opacity = .75f + .25f * Mathf.Sin(Time.unscaledTime * 5);
        }

        void Hide()
        {
            cue = null;
            lastText = null;
            foreach (var e in new[] { say, arrow, ring }) e.style.display = DisplayStyle.None;
        }

        static Vector2 Abs(Vector2 v) => new(Mathf.Abs(v.x), Mathf.Abs(v.y));

        bool TargetRect(out Rect r)
        {
            r = default;
            if (cue.at != null)
            {
                if (Seen(cue.at) == null || Listed(cue.at) is { } list && !Clear(cue.at, list, .5f)) return false;
                r = layer.WorldToLocal(cue.at.worldBound);
                if (Seen(cue.also) != null)
                {
                    var b = layer.WorldToLocal(cue.also.worldBound);
                    r = Rect.MinMaxRect(Mathf.Min(r.xMin, b.xMin), Mathf.Min(r.yMin, b.yMin), Mathf.Max(r.xMax, b.xMax), Mathf.Max(r.yMax, b.yMax));
                }
                return true;
            }
            if (cue.area is not { } area) return false;
            Vector2 lo = Vector2.one * 99999, hi = -lo;
            foreach (var p in Corners(area))
                foreach (float y in new[] { 0, cue.height })
                {
                    var q = OnScreen(new Vector3(p.x, y, p.y));
                    lo = Vector2.Min(lo, q);
                    hi = Vector2.Max(hi, q);
                }
            r = Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
            return true;
        }

        static IEnumerable<Vector2> Corners(Obb o)
        {
            yield return o.c + o.ax * o.h.x + o.ay * o.h.y;
            yield return o.c + o.ax * o.h.x - o.ay * o.h.y;
            yield return o.c - o.ax * o.h.x - o.ay * o.h.y;
            yield return o.c - o.ax * o.h.x + o.ay * o.h.y;
        }

        Vector2 OnScreen(Vector3 world)
        {
            var v = IsoCamera.I.cam.WorldToViewportPoint(world);
            return new Vector2(v.x * layer.layout.width, (1 - v.y) * layer.layout.height);
        }

        /// Biten hedefin kartı (GoalsView) cümlenin önünde çizilir: altında kalan okunmaz.
        const string GoalCard = "goal-card";
        static readonly string[] Solid = { "panel", "open", "card", "btn", "hint-in" };

        /// Ok bir yazının, düğmenin ya da sekmenin üstünden mi geçiyor?
        bool Blocked(Rect stem, List<Rect> solids) =>
            solids.Exists(stem.Overlaps) || root.Query(className: "tab").Where(t => Seen(t) != null && Shown(t)).ToList().Exists(t => stem.Overlaps(layer.WorldToLocal(t.worldBound)));

        /// Cümlenin ve okun üstüne gelmemesi gereken öğeler: paneller, düğmeler ve bütün yazılar. Gösterilen düğmenin içinde durduğu panel sayılmaz.
        List<Rect> Solids()
        {
            var list = new List<Rect>();
            weights.Clear();
            var window = root.Q("window"); // açıkken arkası karartılmıştır, basılamaz: orası boş yer sayılır
            foreach (var e in root.Query().Where(e => !say.Contains(e) && (e is Label || Array.Exists(Solid, e.ClassListContains))).ToList())
            {
                if (e == cue.at || Seen(e) == null || cue.at != null && (e.Contains(cue.at) || cue.at.Contains(e))) continue;
                if (window != null && !window.Contains(e) && !e.ClassListContains(GoalCard)) continue;
                if (!Shown(e)) continue;
                list.Add(layer.WorldToLocal(e.worldBound));
                weights.Add(Weight(e));
            }
            return list;
        }
        /// Solids'in her öğesinin ağırlığı, aynı sırada.
        readonly List<int> weights = new();
        /// Oyuncunun bastığı ya da seçim için okuduğu yerin üstü boş panelden çok daha pahalı: düğme, sekme, adayın yazıları, biten hedefin kartı.
        /// İlk gecede de böyledir (#730): kapalı düğmeye de basılır, nedenini söyler.
        public static int Weight(VisualElement e)
        {
            if (e.ClassListContains("btn") || e.ClassListContains("tab") || e.ClassListContains("open") || e.ClassListContains(GoalCard)) return 10;
            if (e.ClassListContains("card")) return 3;
            for (var p = e.parent; p != null; p = p.parent) if (p.ClassListContains(Candidate)) return 10;
            return 1;
        }
        /// İşe alma penceresindeki aday kartı (StaffPanel).
        const string Candidate = "staff-card";
        static bool Shown(VisualElement e) { for (; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < .05f) return false; return true; }

        /// Okun hedefin kenarındaki yeri ve cümlenin okun arkasında yana kayma payı: ortası en ucuzu, ötekiler yalnız bir şeyi örtmemek için.
        static readonly float[] Along = { .5f, .75f, .25f, .95f, .05f }, Slides = { 0, -.5f, .5f, -1, 1 };
        /// Ok yer darken kısalır: cümle ekrandan taşmasın diye.
        static readonly float[] Reaches = { ArrowLong, ArrowShort };

        /// Cümleyi hedefin dört yanından en boş olanına koyar. Hedefin üstüne hiç gelmez, ekrandan taşmaz.
        /// weights: keep'teki her öğenin üstüne gelmenin bedeli; verilmezse hepsi 1.
        public static (Side side, Rect say, Rect arrow) Fit(Rect target, Vector2 size, Rect screen, IReadOnlyList<Rect> keep, IReadOnlyList<int> weights = null)
        {
            (Side, Rect, Rect) best = default;
            float least = float.MaxValue;
            foreach (Side side in Enum.GetValues(typeof(Side)))
                foreach (float along in Along)
                foreach (float slide in Slides)
                foreach (float reach in Reaches)
                {
                    bool upright = side is Side.Up or Side.Down;
                    if (upright && reach < ArrowLong) continue; // üstte ve altta kısalmak cümleyi yalnız başka düğmenin üstüne indirir
                    var p = new Vector2(Mathf.Lerp(target.xMin, target.xMax, upright ? along : side == Side.Right ? 1 : 0), Mathf.Lerp(target.yMin, target.yMax, upright ? side == Side.Down ? 1 : 0 : along));
                    var stem = side switch
                    {
                        Side.Up => new Rect(p.x - ArrowWide / 2, p.y - Gap - reach, ArrowWide, reach),
                        Side.Down => new Rect(p.x - ArrowWide / 2, p.y + Gap, ArrowWide, reach),
                        Side.Left => new Rect(p.x - Gap - reach, p.y - ArrowWide / 2, reach, ArrowWide),
                        _ => new Rect(p.x + Gap, p.y - ArrowWide / 2, reach, ArrowWide)
                    };
                    var box = side switch
                    {
                        Side.Up => new Rect(p.x - size.x / 2, stem.yMin - size.y, size.x, size.y),
                        Side.Down => new Rect(p.x - size.x / 2, stem.yMax, size.x, size.y),
                        Side.Left => new Rect(stem.xMin - size.x, p.y - size.y / 2, size.x, size.y),
                        _ => new Rect(stem.xMax, p.y - size.y / 2, size.x, size.y)
                    };
                    // yana kayabilir ama okun arkasından ayrılamaz
                    float loose = Mathf.Max(0, (upright ? size.x : size.y) / 2 - ArrowWide / 2);
                    if (upright) box.x += slide * loose; else box.y += slide * loose;
                    float slip = upright ? Mathf.Clamp(box.x, screen.xMin + Edge, screen.xMax - Edge - size.x) - box.x : Mathf.Clamp(box.y, screen.yMin + Edge, screen.yMax - Edge - size.y) - box.y;
                    slip = Mathf.Clamp(slip, -loose - slide * loose, loose - slide * loose);
                    if (upright) box.x += slip; else box.y += slip;

                    float cost = (along == .5f ? 0 : 40) + (int)side * 10 + Mathf.Abs(slide) * 60 + (reach < ArrowLong ? 5000 : 0);
                    for (int i = 0; i < keep.Count; i++) cost += (Common(keep[i], box) + Common(keep[i], stem) * 3) * (weights?[i] ?? 1);
                    cost += Common(target, box) * 1000 + (box.width * box.height - Common(screen, box)) * 100 + (stem.width * stem.height - Common(screen, stem)) * 100;
                    if (cost >= least) continue;
                    least = cost;
                    best = (side, box, stem);
                }
            return best;
        }

        static float Common(Rect a, Rect b) => Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin)) * Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));

        // ---------- çizim ----------
        static readonly Color Gold = new(.957f, .835f, .541f), Rim = new(.725f, .561f, .208f);

        /// Kalın ok. Aşağı bakan hâli çizilir, yana göre döner.
        void DrawArrow(MeshGenerationContext c)
        {
            var r = arrow.contentRect;
            if (r.width < 1) return;
            var mid = r.center;
            var turn = Quaternion.Euler(0, 0, facing switch { Side.Up => 0, Side.Down => 180, Side.Left => -90, _ => 90 });
            Vector2 At(float x, float y) => mid + (Vector2)(turn * new Vector3(x, y));
            const float w = ArrowWide / 2;
            float h = (facing is Side.Up or Side.Down ? r.height : r.width) / 2;
            var p = c.painter2D;
            p.lineJoin = LineJoin.Round;
            p.BeginPath();
            p.MoveTo(At(-11, -h - 2));
            p.LineTo(At(11, -h - 2));
            p.LineTo(At(11, h - 32));
            p.LineTo(At(w - 4, h - 32));
            p.LineTo(At(0, h - 3));
            p.LineTo(At(4 - w, h - 32));
            p.LineTo(At(-11, h - 32));
            p.ClosePath();
            p.fillColor = Gold;
            p.strokeColor = Rim;
            p.lineWidth = 4;
            p.Stroke();
            p.Fill();
        }

        /// Salondaki alanın yerdeki çerçevesi. Düğmede çerçeveyi stil çizer.
        void DrawArea(MeshGenerationContext c)
        {
            if (cue?.area is not { } area || cue.at != null) return;
            var p = c.painter2D;
            var from = lastTarget.min;
            p.BeginPath();
            bool started = false;
            foreach (var q in Corners(area))
            {
                var at = OnScreen(new Vector3(q.x, .03f, q.y)) - from;
                if (started) p.LineTo(at); else p.MoveTo(at);
                started = true;
            }
            p.ClosePath();
            p.lineJoin = LineJoin.Round;
            p.fillColor = new Color(Gold.r, Gold.g, Gold.b, cue.height > 0 ? 0 : .3f);
            p.Fill();
            p.strokeColor = Gold;
            p.lineWidth = 5;
            p.Stroke();
        }
    }
}
