using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Sağ üst köşe: sıradaki mekâna ne kadar kaldı ve açık hedefler. Hedef bitince üst ortada birkaç saniye kutlama kartı durur.
    /// Kural yazmaz: şartları haritaya (CityMap.CanBuy), hedefleri Goals'a sorar.
    public class GoalsView : MonoBehaviour
    {
        public static GoalsView I;

        /// Kutlama kartının ekranda kaldığı süre ve sıradakinden önceki boşluk.
        const float Shows = 4.5f, Gap = .4f;

        Goals goals;
        Game game;
        TycoonHud hud;
        VisualElement panel, layer, card;
        Label what, gift;
        readonly Queue<Goal> waiting = new();
        readonly StringBuilder sig = new(256);
        float remaining, nextLook, nextGuess;
        string drawn, guess;
        bool dirty = true, folded;
        TextSize lastTextSize;
        World heardWorld;

        /// Kutlama kartı ekranda mı?
        public bool Celebrating => card.ClassListContains("show");

        public static void Attach(TycoonHud hud, Goals goals, Game game)
        {
            var v = new GameObject("GoalsView").AddComponent<GoalsView>();
            v.goals = goals;
            v.game = game;
            v.hud = hud;
            v.Build();
            I = v;
        }

        void Build()
        {
            panel = hud.Panel("Goals", Slot.Right, When.Always, "Goals");
            panel.AddToClassList("goals");

            // kutlama kendi katında: açık pencerenin perdesi üstünü örtmesin
            layer = TycoonHud.Box("root", hud.GetComponent<UIDocument>().rootVisualElement);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Goals"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            hud.Watch(layer);
            card = TycoonHud.Box("panel goal-card", layer);
            TycoonHud.Box("goal-star", card).Add(new Icon(Ico.Star, 30));
            var words = TycoonHud.Box("goal-words", card);
            words.Add(Hud.Text("GOAL DONE", "goal-head"));
            words.Add(what = Hud.Text("", "goal-name"));
            words.Add(gift = Hud.Text("", "goal-gift"));

            pane = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            pane.AddToClassList("goals-list");

            // eşya kartı açıkken hedef kutusunun yerine geçen pinler ve açılan bölüm: pencerelerin altında kalır (#830)
            var uss = Resources.Load<StyleSheet>("UI/Tycoon/Goals");
            pins = TycoonHud.Box("goal-pins", null);
            part = TycoonHud.Box("panel he-panel goals goal-part", null, true);
            int at = hud.Layer.IndexOf(panel.parent) + 1;
            foreach (var e in new[] { part, pins }) { e.styleSheets.Add(uss); e.style.display = DisplayStyle.None; hud.Layer.Insert(at, e); }

            goals.Reached += OnGoalReached;
            game.Changed += OnGameChanged;
            game.PhaseChanged += MarkDirty;
            lastTextSize = Settings.Text;
        }

        void OnGoalReached(Goal g) { waiting.Enqueue(g); dirty = true; }
        void OnGameChanged(Stat s, float amount, string why)
        {
            if (s == Stat.Cash && game.Phase is Phase.Night or Phase.Closing) return;
            dirty = true;
        }
        void MarkDirty() => dirty = true;

        void OnDestroy()
        {
            if (I == this) I = null;
            if (goals != null) goals.Reached -= OnGoalReached;
            if (game != null) { game.Changed -= OnGameChanged; game.PhaseChanged -= MarkDirty; }
            if (heardWorld) heardWorld.Changed -= MarkDirty;
        }

        bool lastSideOpen, lastFree = true;
        void Update()
        {
            if (Game.I != game) { layer.RemoveFromHierarchy(); pins.RemoveFromHierarchy(); part.RemoveFromHierarchy(); Destroy(gameObject); return; }
            if (heardWorld != World.I) { if (heardWorld) heardWorld.Changed -= MarkDirty; heardWorld = World.I; if (heardWorld) { heardWorld.Changed += MarkDirty; dirty = true; } }
            if (lastTextSize != Settings.Text) { lastTextSize = Settings.Text; dirty = true; }
            bool sideOpen = Hud.I.SideOpen;
            if (sideOpen != lastSideOpen)
            {
                lastSideOpen = sideOpen;
                panel.EnableInClassList("slim", sideOpen); // yanda eşya paneli varken yalnız ad ve damgalar kalır
                if (!sideOpen) Shorten();
            }
            // Gece ilerlerken DailyOrder/LateGoals stat dışı da değişebilir; seyrek aralıkla kontrol et.
            if (!dirty && game.Phase is Phase.Night or Phase.Closing && Time.unscaledTime >= nextLook)
            {
                nextLook = Time.unscaledTime + .5f;
                dirty = true;
            }
            if (dirty)
            {
                dirty = false;
                Draw();
                if (!sideOpen) Shorten();
            }
            Pins();
            Celebrate();
        }

        // ---------- pinler (#830) ----------
        /// Pinlerin altında kalan kartın üst kenarı.
        public const float CardTopUnderPins = 160;
        /// Hedef kutusu pine iner mi? Yalnız House Edge'de eşya kartı açıkken.
        public static bool Pinned(bool houseEdge, bool card) => houseEdge && card;

        /// Hangi pinin bölümü açık: üstüne gelince açılır, ayrılınca kapanır; tıklanan kalır, yeniden tıklanınca kapanır.
        public class Peek
        {
            int hover = -1, held = -1;
            public int Open => held >= 0 ? held : hover;
            public void Enter(int i) => hover = i;
            public void Leave(int i) { if (hover == i) hover = -1; }
            public void Click(int i) { if (held == i) held = hover = -1; else held = i; }
            public void Close() => held = hover = -1;
        }

        VisualElement pins, part;
        readonly Peek peek = new();
        int shown = -1;
        bool lastPinned, lastShowPins, lastPartShown, lastFullScreen;

        void Pins()
        {
            bool full = GameMode.FullScreen;
            bool pinned = !full && Pinned(GameMode.HouseEdge, Hud.I.CardOpen), show = pinned && !Hud.I.HelpOpen;
            if (pinned != lastPinned || full != lastFullScreen)
            {
                lastPinned = pinned; lastFullScreen = full;
                if (!full) panel.style.display = pinned ? DisplayStyle.None : DisplayStyle.Flex;
            }
            if (show != lastShowPins) { lastShowPins = show; pins.style.display = show ? DisplayStyle.Flex : DisplayStyle.None; }
            if (!show) peek.Close();
            if (peek.Open != shown) { shown = peek.Open; FillPart(); }
            bool showPart = shown >= 0;
            if (showPart != lastPartShown) { lastPartShown = showPart; part.style.display = showPart ? DisplayStyle.Flex : DisplayStyle.None; }
            if (showPart) part.style.maxHeight = Mathf.Max(160, Hud.I.DockTop - 116); // dükkâna binmesin, uzunsa içi kayar
        }

        /// Tik, yıldız, para: hedef kutusundaki üç damga, büyüğü. Son mekânda şart yoktur, yalnız hedeflerin tiki kalır.
        public static void Pins(VisualElement row, BuyCheck check, Peek peek)
        {
            row.Clear();
            void Wire(VisualElement pin, Need need)
            {
                int i = (int)need;
                pin.AddToClassList("goal-pin");
                pin.userData = need;
                pin.tooltip = ""; // yazı açılan bölümde
                pin.RegisterCallback<PointerEnterEvent>(_ => peek.Enter(i));
                pin.RegisterCallback<PointerLeaveEvent>(_ => peek.Leave(i));
                pin.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); peek.Click(i); });
            }
            if (check == null)
            {
                var pin = TycoonHud.Box("goals-stamp", row, true);
                pin.Add(new Icon(Ico.Check, 18));
                Wire(pin, Need.Goals);
                return;
            }
            foreach (var t in check.terms)
            {
                if (t.need == Need.Order) continue;
                Stamp(row, t);
                Wire(row[row.childCount - 1], t.need);
            }
        }

        BuyCheck Check(out VenueDef next)
        {
            next = game.Venue == null ? null : VenueDefs.Of(game.Venue.tier + 1);
            return next == null ? null : game.Find<CityMap>().CanBuy(next);
        }

        /// Açık pinin bölümü: tikte günlük istek ve hedefler, yıldızda itibar, parada kasa ve alma düğmesi.
        void FillPart()
        {
            part.Clear();
            if (shown < 0 || game.Venue == null) return;
            var check = Check(out var next);
            part.Add(Hud.Text(next?.name ?? goals.Title, "goals-name"));
            if ((Need)shown == Need.Goals)
            {
                var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
                scroll.AddToClassList("goals-list");
                scroll.style.flexShrink = 1;
                var order = game.Find<DailyOrder>();
                if (order?.Visible == true) Today(scroll.contentContainer, order);
                if (!Listing(scroll.contentContainer, next, true)) scroll.Add(Hud.Text("Every goal is done.", "goals-reward"));
                part.Add(scroll);
            }
            else if (check?[(Need)shown] is { } t)
            {
                part.Add(Hud.Text($"{(t.need == Need.Cash ? "Cash" : "Reputation")} {t.now}", "goals-text"));
                if (t.missing != null) part.Add(Hud.Text(t.missing, "goals-reward"));
                if (t.need == Need.Cash && (check.Ok || check.DemoEnds)) Ready(part, game.Find<CityMap>(), check.DemoEnds);
            }
        }

        // ---------- köşe paneli ----------
        ScrollView pane;

        void Shorten()
        {
            if (pane.parent != panel || !(panel.layout.width > 0)) return;
            var column = panel.parent;
            float bottom = Floor(hud.Layer.WorldToLocal(panel.worldBound));

            // Listenin kendi payını çıkar. Kısalınca ya da gizlenince ölçü değişmesin.
            float fixedHeight = column.layout.height;
            if (pane.resolvedStyle.display != DisplayStyle.None)
                fixedHeight -= pane.layout.height + pane.resolvedStyle.marginTop;
            float room = Mathf.Floor(bottom - column.layout.yMin - fixedHeight - 8 - pane.resolvedStyle.marginTop);
            if (float.IsNaN(room)) return;
            if ((Celebrating || remaining > 0) && room - CardRoom >= 64) room -= CardRoom; // GOAL DONE kartı kutunun altına sığsın, sönerken de (#901)
            room = Mathf.Max(0, room);
            if (pane.style.maxHeight.value.value != room) pane.style.maxHeight = room;
            panel.EnableInClassList("brief", room < (panel.ClassListContains("brief") ? 64 : 48));
        }

        float CardRoom => card.layout.height > 1 ? card.layout.height + CardGap : 0;

        /// Bu enin altında ekranın nerede dolduğu: dükkân, alt düğmeler, kapı düğmesi ve gecenin alt sırası.
        float Floor(Rect of)
        {
            float bottom = Hud.I.DockTop;
            void Above(VisualElement e)
            {
                if (e == null || !e.visible || e.resolvedStyle.display == DisplayStyle.None || !(e.layout.height > 0)) return;
                var at = hud.Layer.WorldToLocal(e.worldBound);
                if (at.xMin < of.xMax && at.xMax > of.xMin) bottom = Mathf.Min(bottom, at.yMin);
            }
            Above(hud.DoorActions);
            if (hud.Layer.Q(className: "he-slot") is { } slot) foreach (var e in slot.Children()) Above(e);
            return bottom;
        }

        /// Yalnız yazan bir şey değişince yeniden çizer, düğme tıklanırken yerinde kalsın.
        void Draw()
        {
            var next = game.Venue == null ? null : VenueDefs.Of(game.Venue.tier + 1);
            var map = game.Find<CityMap>();
            var check = next == null ? null : map.CanBuy(next);
            var open = goals.Open;
            var late = game.Find<LateGoals>();
            bool nothingLeft = LateGoals.NothingLeftToBuy(game);
            var lateGoal = late?.Current;
            var finalGoal = late?.FinalGoal;
            int galaFee = late?.GalaFee ?? LateGoalNumbers.GalaFee;
            bool canAffordGala = game.Cash >= galaFee;

            sig.Clear();
            sig.Append(Settings.Text).Append('|').Append(goals.Title).Append('|').Append(game.Phase).Append('|').Append(game.Night)
                .Append('|').Append(nothingLeft).Append('|').Append(lateGoal?.key).Append('|').Append(finalGoal?.key)
                .Append('|').Append(late?.Earned).Append('|').Append(late?.FinalProgress).Append('|').Append(late?.CanShowGala)
                .Append('|').Append(late?.GalaBooked).Append('|').Append(late?.GalaWait).Append('|').Append(galaFee)
                .Append('|').Append(late?.IsClub).Append('|').Append(canAffordGala).Append('|').Append(late?.SellsGrand)
                .Append('|').Append(late?.GalaAsked()).Append('|').Append(late?.GalaAsked(true)).Append('|').Append(Guess(late));
            if (check != null) foreach (var t in check.terms) sig.Append('|').Append(t.need).Append(' ').Append(t.now).Append(' ').Append(t.done);
            foreach (var g in open) sig.Append('|').Append(g.key).Append(' ').Append(goals.Progress(g.key));
            if (check?.demo == true) sig.Append("|demo");
            var order = game.Find<DailyOrder>();
            bool today = order?.Visible == true;
            if (today) sig.Append('|').Append(order.Sentence).Append('|').Append(order.Data.choice).Append('|').Append(order.Progress);
            if (SameText(drawn, sig) || game.Venue == null) return;
            drawn = sig.ToString();

            panel.Clear();
            panel.EnableInClassList("ready", check?.Ok == true);
            panel.EnableInClassList("folded", folded);
            var ear = TycoonHud.Box("goals-ear", panel, true);
            ear.tooltip = folded ? "Expand goals" : "Collapse goals";
            ear.Add(Hud.Text(folded ? "<" : ">", "goals-ear-text"));
            ear.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); folded = !folded; panel.EnableInClassList("folded", folded); ear.Q<Label>().text = folded ? "<" : ">"; ear.tooltip = folded ? "Expand goals" : "Collapse goals"; });

            var banner = TycoonHud.Box("goals-banner", panel);
            banner.Add(Hud.Text(next == null ? "YOUR TITLE" : "NEXT VENUE", "goals-head")); // başlıksız mekân adı, bulunduğun yer sanılıyordu
            var row = TycoonHud.Box("goals-row", banner);
            row.Add(Hud.Text((next?.name ?? goals.Title).ToUpperInvariant(), "goals-name"));
            if (check != null) foreach (var t in check.terms) Stamp(row, t);
            if (today) Today(panel, order);
            if (check != null && (check.Ok || check.DemoEnds)) Ready(panel, map, check.DemoEnds);
            if (next == null && nothingLeft) panel.Add(Hud.Text("Nothing left to buy.", "goals-reward"));

            pane.Clear();
            if (Listing(pane.contentContainer, next)) panel.Add(pane);
            else if (next == null) panel.Add(Hud.Text("Every goal is done.", "goals-reward"));
            if (late != null && late.CanShowGala) Gala(panel, late);
            Pins(pins, check, peek);
            FillPart();
        }

        static bool SameText(string a, StringBuilder b)
        {
            if (a == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// Açık hedefler ve sıradaki hedef. withGala true ise gala bölümü de listeye eklenir (pin açılırken). Yazacak bir şey yoksa false.
        bool Listing(VisualElement list, VenueDef next, bool withGala = false)
        {
            var open = goals.Open;
            var late = game.Find<LateGoals>();
            var lateGoal = late?.Current;
            var finalGoal = late?.FinalGoal;
            bool showGala = withGala && late != null && late.CanShowGala;
            if (open.Count == 0 && lateGoal == null && finalGoal == null && !showGala) return false;
            if (open.Count > 0)
            {
                list.Add(Hud.Text("GOALS", "goals-head"));
                foreach (var g in open) Row(list, g, lateGoal == null && finalGoal == null);
            }
            if (lateGoal != null || finalGoal != null)
            {
                var head = Hud.Text("NEXT GOAL", "goals-head");
                if (open.Count > 0) head.style.marginTop = 8;
                list.Add(head);
                if (lateGoal != null) LateRow(list, lateGoal, late);
                if (finalGoal != null) FinalRow(list, finalGoal, late);
            }
            else if (open.Count == 0 && next == null)
            {
                list.Add(Hud.Text("Every goal is done.", "goals-reward"));
            }
            if (showGala) Gala(list, late);
            return true;
        }

        /// Galanın tahmini ve neden tutulamadığı. Bütün salona bakar, o yüzden saniyede bir.
        string Guess(LateGoals late)
        {
            if (late == null || !late.CanShowGala || late.GalaBooked || late.GalaWait > 0 || game.Phase != Phase.Day) return guess = null;
            if (guess != null && Time.unscaledTime < nextGuess) return guess;
            nextGuess = Time.unscaledTime + 1;
            return guess = $"{late.GalaTip()} {(late.SellsGrand ? late.GalaTip(true) : "")}";
        }

        static string Reward(Goal g) => "Reward: " + g.reward;

        public static void Stamp(VisualElement row, BuyTerm t)
        {
            var stamp = TycoonHud.Box("goals-stamp", row, true);
            stamp.EnableInClassList("done", t.done);
            stamp.tooltip = $"{t.need} {t.now}";
            TycoonHud.Box("goals-fill", stamp).style.height = Length.Percent(t.progress * 100);
            stamp.Add(new Icon(t.need switch { Need.Goals => Ico.Check, Need.Reputation => Ico.Star, _ => Ico.Coin }, 18));
        }

        void Today(VisualElement host, DailyOrder order)
        {
            var box = TycoonHud.Box("goals-today", host);
            var head = TycoonHud.Box("goals-row", box);
            head.Add(Hud.Text("TODAY", "goals-head"));
            head.Add(Hud.Text(game.Phase == Phase.Day ? "Reward: " + order.Reward : order.Progress, "goals-now"));
            box.Add(Hud.Text(order.Sentence, "goals-text"));
        }

        void Ready(VisualElement host, CityMap map, bool demoEnds)
        {
            if (demoEnds) host.Add(Hud.Text(Demo.EndTitle, "goals-ready"));
            if (demoEnds && game.Phase != Phase.Day) return;
            if (game.Phase != Phase.Day) { host.Add(Hud.Text("Ready. Buy it in the morning.", "goals-ready")); return; }
            host.Add(Hud.Btn(Ico.Door, demoEnds ? "See the map" : "Buy it on the map", () => { if (!map.Open()) Sfx.Play("no"); }, null, "goals-buy"));
        }

        /// gift: ödülü de yazılsın mı? Geç hedefle birlikte sütun uzamasın diye yazılmaz.
        void Row(VisualElement list, Goal g, bool gift = true)
        {
            var box = TycoonHud.Box("goals-goal", list);
            TycoonHud.Box("goals-check", box);
            var words = TycoonHud.Box("goals-words", box);
            var row = TycoonHud.Box("goals-row", words);
            row.Add(Hud.Text(g.text, "goals-text"));
            if (goals.Progress(g.key) is { } now) { var n = Hud.Text(now, "goals-now"); n.style.unityFontDefinition = EvenDigits.Font; row.Add(n); }
            if (gift) words.Add(Hud.Text(Reward(g), "goals-reward"));
        }

        void LateRow(VisualElement list, Goal g, LateGoals late)
        {
            var box = TycoonHud.Box("goals-goal", list);
            TycoonHud.Box("goals-check", box);
            var words = TycoonHud.Box("goals-words", box);
            var row = TycoonHud.Box("goals-row", words);
            row.Add(Hud.Text(g.text, "goals-text"));
            var pct = Hud.Text($"{late.Percent}%", "goals-now"); pct.style.unityFontDefinition = EvenDigits.Font; row.Add(pct);
            words.Add(Hud.Text($"{Lang.Money(late.Earned)} of {Lang.Money(late.Target)}", "goals-reward"));
            words.Add(Hud.Text(Reward(g), "goals-reward"));
        }

        void FinalRow(VisualElement list, Goal g, LateGoals late)
        {
            var box = TycoonHud.Box("goals-goal", list);
            TycoonHud.Box("goals-check", box);
            var words = TycoonHud.Box("goals-words", box);
            var row = TycoonHud.Box("goals-row", words);
            row.Add(Hud.Text(g.text, "goals-text"));
            var fp = Hud.Text(late.FinalProgress, "goals-now"); fp.style.unityFontDefinition = EvenDigits.Font; row.Add(fp);
            words.Add(Hud.Text(Reward(g), "goals-reward"));
        }

        void Gala(VisualElement list, LateGoals late)
        {
            var section = TycoonHud.Box("goals-gala-section", list);
            if (late.GalaBooked)
            {
                section.Add(Hud.Text(late.IsClub ? "Club gala tonight." : "Gala night tonight.", "goals-ready"));
                if (game.Phase == Phase.Day)
                    section.Add(Hud.Btn(Ico.Close, late.IsClub ? "Cancel club gala" : "Cancel gala", () =>
                    {
                        if (late.CancelGala()) { Sfx.Play("click"); Hud.I.Toast(late.IsClub ? "Club gala cancelled, cash is back" : "Gala cancelled, cash is back", true); drawn = null; Draw(); }
                        else Sfx.Play("no");
                    }, null, "goals-buy"));
            }
            else if (game.Phase == Phase.Day)
            {
                if (late.GalaWait > 0)
                {
                    string label = late.IsClub ? "Club gala" : "Gala";
                    section.Add(Hud.Text(late.GalaWait == 1 ? $"{label} ready tomorrow." : $"{label} ready in {late.GalaWait} nights.", "goals-reward"));
                }
                else
                {
                    section.Add(Hud.Text(late.IsClub ? "CLUB GALA" : "GALA", "goals-head"));
                    Host(section, late, false);
                    if (late.SellsGrand) Host(section, late, true);
                }
            }
        }

        /// Gala (#650): iki kısa satır ve düğmesi. Bütün sayılar ve verilemiyorsa nedeni üstüne gelince yazar (#901). İlk basış sorar, ikincisi öder.
        void Host(VisualElement list, LateGoals late, bool grand)
        {
            string name = grand ? "grand gala" : late.IsClub ? "club gala" : "gala", fee = Lang.Money(late.FeeOf(grand));
            string why = late.WhyNotGala(grand);
            bool ask = late.GalaAsked(grand);
            var box = TycoonHud.Box("goals-gala", list, true);
            box.tooltip = late.GalaTip(grand);
            var deal = Hud.Text(late.GalaDeal(grand), "goals-guess");
            deal.style.unityFontDefinition = EvenDigits.Font;
            box.Add(deal);
            if (!grand) box.Add(Hud.Text(late.GalaPerks(), "goals-reward")); // büyük galada da aynısı, bir kez yazar
            var btn = Hud.Btn(ask ? null : Ico.Star, ask ? $"Sure? Host {name} {fee}" : $"Host {name} ({fee})", () =>
            {
                if (late.WhyNotGala(grand) is { } w) { Sfx.Play("no"); Hud.I.Toast(w); }
                else if (late.PressGala(grand)) { Sfx.Play("cash"); Hud.I.Toast($"{late.GalaTitle} booked", true); }
                else Sfx.Play("click");
                drawn = null;
                Draw();
            }, null, "goals-buy");
            btn.EnableInClassList("off", why != null);
            btn.EnableInClassList("ask", ask);
            box.Add(btn);
        }

        // ---------- kutlama ----------
        public static bool AdvanceCard(bool help, bool paused, bool busy, float dt, ref float left)
        {
            if (help || paused || busy) return false;
            left = Mathf.Max(0, left - dt);
            return true;
        }

        /// Oyuncu salona bakabiliyorken gösterir: açılış sahnesi, olay kartı, açık pencere, harita ve rapor bitene kadar sırada bekler.
        void Celebrate()
        {
            bool busy = GameMode.FullScreen || TycoonHud.I.WindowOpen || VenueIntro.Playing || Narrator.Busy || game.Find<Events>()?.Card != null;
            bool free = AdvanceCard(Hud.I.HelpOpen, PauseMenu.On, busy, Time.unscaledDeltaTime, ref remaining);
            if (free != lastFree) { lastFree = free; layer.style.display = free ? DisplayStyle.Flex : DisplayStyle.None; }
            if (!free) return;
            Trophies.Hang(game);
            if (Celebrating) { Place(); if (remaining <= 0) { card.RemoveFromClassList("show"); remaining = Gap; } return; }
            if (waiting.Count == 0 || remaining > 0) return;

            var g = waiting.Dequeue();
            what.text = g.text;
            gift.text = Reward(g);
            layer.BringToFront(); // olay simgeleri de aynı belgenin katı
            card.AddToClassList("show");
            remaining = Shows;
            Place();
            Sfx.Play("win");
        }

        /// Görünenlerin birlikte kapladığı yer. Hiçbiri görünmüyorsa null.
        Rect? Around(IEnumerable<VisualElement> boxes)
        {
            Rect? all = null;
            foreach (var e in boxes)
            {
                if (e == null || !e.visible || e.resolvedStyle.display == DisplayStyle.None || !(e.layout.height > 1)) continue;
                var at = layer.WorldToLocal(e.worldBound);
                all = all is { } a ? Rect.MinMaxRect(Mathf.Min(a.xMin, at.xMin), Mathf.Min(a.yMin, at.yMin), Mathf.Max(a.xMax, at.xMax), Mathf.Max(a.yMax, at.yMax)) : at;
            }
            return all;
        }

        /// Kartın yeri: sağ sütunun altı, sağ kenara hizalı. Dükkâna ya da kapı düğmesine binecekse null (#901).
        public static Vector2? Under(Rect column, Vector2 size, float floor) =>
            column.yMax + CardGap + size.y + CardGap <= floor ? new Vector2(column.xMax - size.x, column.yMax + CardGap) : null;

        /// Hedef kutusunun altında. Orada yer yoksa sütunun solunda, uyarı yazısının (.toast) altında: kutuları örtmez (#543).
        void Place()
        {
            float wide = card.layout.width;
            if (!(wide > 1)) return;
            if (!Celebrating && remaining > 0) return; // sönerken yerinde kalır
            // sağ sütun: hedef, borç ve kasa kutuları. Eşya kartı açıkken hedef kutusu gizli, ötekiler kartın solundadır.
            var boxes = Around(panel.parent.Children());
            var tools = Around(layer.parent.Query(className: "float").ToList());
            var column = Around(panel.parent.Children().Append(pins).Append(part).Append(Hud.I.SideOpen ? layer.parent.Q(className: "side") : null)) ?? new Rect(layer.layout.width - ColumnRight - wide, ColumnTop, wide, 0);
            foreach (var over in new[] { shown < 0 ? boxes : null, column })
            {
                if (over is not { } box || Under(box, card.layout.size, Floor(new Rect(box.xMax - wide, 0, wide, 1))) is not { } spot) continue;
                if (tools is { } bar && bar.Overlaps(new Rect(spot, card.layout.size))) continue;
                (card.style.left, card.style.top) = (Mathf.Round(spot.x), Mathf.Round(spot.y));
                return;
            }
            card.style.left = Mathf.Round(Mathf.Max(LeastLeft, column.xMin - CardGap - wide));
            // seçili eşyanın düğmeleri oradaysa onların altına iner
            float top = CardTop, tall = card.layout.height;
            var shop = layer.parent.Q(className: "drawer");
            float floor = shop != null && shop.resolvedStyle.display != DisplayStyle.None ? layer.WorldToLocal(shop.worldBound).yMin : float.MaxValue; // dükkânın üst kenarı
            if (tools is { } at)
            {
                if (at.Overlaps(new Rect(card.style.left.value.value, CardTop - CardGap, wide, card.layout.height + 2 * CardGap)))
                {
                    top = at.yMax + CardGap;
                    // büyük yazıda altta dükkân vardır: kart ona binecekse düğmelerin üstüne, orada tuş ipuçları varsa soluna geçer (#670)
                    if (top + tall > floor)
                    {
                        float above = at.yMin - CardGap - tall, beside = at.xMin - CardGap - wide;
                        var hint = layer.parent.Q(className: "hint-in");
                        float least = hint != null && hint.resolvedStyle.display != DisplayStyle.None && hint.layout.height > 1 ? layer.WorldToLocal(hint.worldBound).yMax + CardGap : LeastTop;
                        if (above < least && beside >= LeastLeft)
                        {
                            top = least;
                            card.style.left = Mathf.Round(beside);
                        }
                        else if (above >= LeastTop) top = above;
                    }
                }
            }
            if (top + tall > floor) top = Mathf.Max(LeastTop, floor - CardGap - tall); // çok geniş ekranda dükkân yükselir
            card.style.top = top;
            // büyük yazıda kapı düğmesi ortaya yaklaşır: kart ona binecekse sola kayar (#670)
            var door = Settings.Text == TextSize.Large ? hud.DoorActions : null;
            if (door == null || !(door.layout.width > 1) || door.resolvedStyle.display == DisplayStyle.None) return;
            var doorAt = layer.WorldToLocal(door.worldBound);
            if (doorAt.Overlaps(new Rect(card.style.left.value.value, top, wide + CardGap, card.layout.height))) card.style.left = Mathf.Max(CardGap, Mathf.Round(doorAt.xMin - CardGap - wide));
        }
        const float ColumnTop = 104, ColumnRight = 20; // .he-right (Core.uss)
        const float CardTop = 206, CardGap = 10, LeastTop = 104, LeastLeft = 200;
    }
}
