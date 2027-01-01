using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Olayların ekranı: kart, salondaki ikonlar, tıklama. Kural yazmaz, yalnız Events'i gösterir.
    [DefaultExecutionOrder(65)] // StoryUI'den (50) sonra, GameRunner'dan (70) önce: kart açıkken hiçbir karede zaman işlemesin
    public class EventView : MonoBehaviour
    {
        class Pin
        {
            public VisualElement root, button;
            public Label hint, count;
            public FloorSigns.PinKind kind;
            public float timerRatio;
            public bool urgent, hasTimer, busy;
            public List<Live> group = new();
        }

        class StripRow
        {
            public VisualElement root, fill;
            public Icon icon;
            public Label name, time;
            public Live live;
            public string lastTitle, lastTime;
            public int lastPct = -1;
            public FloorSigns.PinKind lastKind = (FloorSigns.PinKind)(-1);
            public bool lastUrgent, lastBusy;
        }

        Events events;
        Game game;
        VisualElement layer, icons, dim, stats, strip;
        Label moreLabel, seconds;
        VisualElement timerFill;
        readonly List<StripRow> stripRows = new();
        bool dirty = true, resultPlayed;
        OpenCard lastCard;
        string lastLine;
        Choice firstChoice;
        float shownAt;
        public static bool MayAnswer(float shownAt, float now) => now >= shownAt + .5f;
        int speed; // kart açıkken 1/2/3 ve boşluk tuşu hızı değiştirmesin

        readonly Dictionary<Live, Pin> pins = new();
        readonly List<Live> gone = new();
        readonly List<Vector2> taken = new(); // bu karede ikonların durduğu yerler
        readonly List<FloorSigns.PinEntry> entries = new();
        readonly List<Live> lives = new();
        readonly List<Live> stripShown = new();
        string lastMoreText;

        public static void Attach(TycoonHud hud, Events events, Game game)
        {
            var view = new GameObject("EventView").AddComponent<EventView>();
            view.events = events;
            view.game = game;
            view.Build(hud.GetComponent<UIDocument>().rootVisualElement);
        }

        void Build(VisualElement root)
        {
            layer = TycoonHud.Box("root", root);
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Core"));
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Events"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            TycoonHud.I.Watch(layer);
            icons = TycoonHud.Box("ev-icons", layer);

            strip = TycoonHud.Box("ev-strip", layer, true);
            strip.pickingMode = PickingMode.Ignore;
            strip.style.display = DisplayStyle.None;
            for (int i = 0; i < EventStrip.MaxRows; i++) stripRows.Add(NewStripRow());
            moreLabel = Hud.Text("", "ev-strip-more");
            moreLabel.pickingMode = PickingMode.Ignore;
            moreLabel.style.display = DisplayStyle.None;
            strip.Add(moreLabel);

            events.Changed += () => dirty = true;
        }

        /// Kartın arkasında bir söz başlarsa (Whisper) zaman bırakılır; GameRunner işletmeden önce yine durdurulur.
        void Update()
        {
            if (Game.I == game && events.Card != null) Sim.Hold = true;
        }

        bool lastLayerOn = true;
        void LateUpdate()
        {
            if (Game.I != game) { Remove(); return; }

            if (!Narrator.Due && !TycoonHud.I.WindowOpen) events.Step(); // önce ara sahne, haciz penceresi ve gazete
            bool layerOn = !(GameMode.FullScreen || Narrator.Busy || PhotoMode.On);
            if (layerOn != lastLayerOn) { lastLayerOn = layerOn; layer.style.display = layerOn ? DisplayStyle.Flex : DisplayStyle.None; }
            if (dirty) DrawCard();
            if (events.Card != null)
            {
                Sim.Hold = true;
                if (Sim.Speed != speed) Hud.I.SetSpeed(speed);
                if (Application.isFocused && !PauseMenu.On && !Hud.I.HelpOpen && !Narrator.Busy &&
                    !GameMode.FullScreen && !TycoonHud.I.Blocks && !TycoonHud.I.WindowOpen &&
                    layer.parent.Q(className: "he-dev") == null)
                {
                    Keys();
                    if (!dirty) events.Wait(Time.unscaledDeltaTime);
                }
                if (!dirty) DrawTime();
            }
            if (!layerOn) return;
            DrawPins();
            DrawStrip();
        }

        /// Oyun kapandı: katman da gider.
        void Remove()
        {
            layer.RemoveFromHierarchy();
            if (dim != null) Sim.Hold = StoryUI.I && StoryUI.I.Talking;
            Destroy(gameObject);
        }

        // ---------- kart ----------
        void DrawCard()
        {
            dirty = false;
            bool wasOpen = dim != null;
            dim?.RemoveFromHierarchy();
            dim = null;

            var open = events.Card;
            if (open == null) { lastCard = null; lastLine = null; resultPlayed = false; return; }
            if (open != lastCard) { lastCard = open; lastLine = open.line; resultPlayed = false; }
            if (open.result != null && !resultPlayed) { resultPlayed = true; EventSounds.Result(open.outcome); }
            else if (open.result == null && open.outcome == Outcome.Again && open.line != lastLine) { lastLine = open.line; EventSounds.Result(Outcome.Again); }
            // Kişi listesine geçince de seçenekler yeniden kurulur.
            var first = open.choices.Count > 0 ? open.choices[0] : null;
            if (!wasOpen || first != firstChoice) shownAt = Time.unscaledTime;
            firstChoice = first;
            if (!wasOpen)
            {
                speed = Sim.Speed;
                BuildController.I.Cancel(); // yarım kalan yerleştirme kartın arkasında sürmesin
                BuildController.I.Select(null);
                EventSounds.Play(open.what);
            }

            dim = TycoonHud.Box("ev-dim", layer, true);
            var card = TycoonHud.Box("panel ev-card", dim, true);

            bool urgent = open.result == null && open.what.Urgency == Urgency.Urgent;
            card.EnableInClassList("urgent", urgent);
            timerFill = TycoonHud.Box("ev-time-fill", TycoonHud.Box("ev-time", card));
            card.Add(seconds = Hud.Text("", "ev-seconds"));
            DrawTime();

            var look = open.what.MakeFace();
            if (open.what.Phone) PhoneView.Add(card, look, !wasOpen);
            else TycoonHud.Box("ev-face", card).style.backgroundImage = Portraits.Of("event " + look.Key, () => look);

            var body = TycoonHud.Box("ev-body", card);
            if (!open.what.Phone) body.AddToClassList("portrait");
            if (urgent) body.Add(Hud.Text("URGENT", "ev-urgent"));
            if (open.what.Phone) body.Add(Hud.Text("ON THE PHONE", "ph-call"));
            body.Add(Hud.Text(open.what.SpeakerName, "ev-who"));
            body.Add(Hud.Text(EventTexts.At(game.Venue.tier, open.what.Text.title), "ev-title"));
            body.Add(Hud.Text(open.result ?? open.line, "ev-line"));
            var options = TycoonHud.Box("ev-opts", body);
            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("ev-list");
            if (open.asking != null) scroll.AddToClassList("ev-people");
            if (open.result == null || open.changes.Count > 0) options.Add(scroll);
            var list = scroll.contentContainer;
            if (open.result != null)
            {
                foreach (var c in open.changes) ResultRow(list, c);
                options.Add(Hud.Btn(null, "Continue", events.Continue, null, "ev-next"));
                return;
            }

            for (int i = 0; i < open.choices.Count; i++)
                ChoiceButton(open.choices[i].key == Events.Back && open.asking != null ? options : list, i + 1, open.choices[i]);
            if (open.stuck) options.Add(Hud.Btn(null, open.what is RaidEvent ? "Game over" : "Let it go", events.Continue, null, "ev-next"));
        }

        void DrawTime()
        {
            float left = events.Remaining;
            float total = events.Card.result == null ? events.QuestionSeconds : Events.ResultTime;
            timerFill.style.width = Length.Percent(100 * Mathf.Clamp01(left / total));
            seconds.text = Mathf.CeilToInt(left).ToString();
            seconds.EnableInClassList("low", left <= 10);
            timerFill.EnableInClassList("low", left <= 10);
        }

        void ResultRow(VisualElement list, StatChange c)
        {
            if (c.label == null)
            {
                int now = (int)Math.Round(game.Get(c.stat), MidpointRounding.AwayFromZero);
                Row(StatNames.Of(c.stat), now);
            }
            else
            {
                foreach (var w in game.Find<Staff>().All)
                    if (c.label == "All staff loyalty" || c.label == $"{w.name} loyalty") Row($"{w.name} loyalty", w.loyalty);
            }

            void Row(string name, int now)
            {
                var row = TycoonHud.Box("ev-result", list);
                var icon = c.stat switch
                {
                    Stat.Cash => Ico.Coin, Stat.Heat => Ico.Heat, Stat.Reputation => Ico.Star,
                    Stat.Satisfaction => Ico.Heart, Stat.Trust => Ico.Shield, _ => Ico.People
                };
                row.Add(new Icon(icon));
                row.Add(Hud.Text(name, "ev-stat"));
                string Value(int v) => c.stat == Stat.Cash ? Lang.Money(v) : v.ToString();
                row.Add(Hud.Text($"{Value(now - c.amount)} → {Value(now)}", "ev-values"));
                Tag(row, c.ToString()[(c.Name.Length + 1)..], c.Good, "ev-change");
            }
        }

        static void Tag(VisualElement row, string text, bool? good = null, string styleName = "ev-tag")
        {
            var tag = Hud.Text(text, styleName);
            if (good.HasValue) tag.AddToClassList(good.Value ? "good" : "bad");
            row.Add(tag);
        }

        static void Ring(VisualElement button, float chance)
        {
            var ring = TycoonHud.Box("ev-ring", button);
            ring.Add(Hud.Text($"{Mathf.RoundToInt(chance * 100)}%", "ev-percent"));
            ring.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                var center = ring.contentRect.center;
                p.lineWidth = 5;
                p.strokeColor = new Color32(58, 71, 92, 255);
                p.BeginPath(); p.Arc(center, center.x - 3, 0, 360); p.Stroke();
                p.strokeColor = new Color32(134, 219, 169, 255);
                p.BeginPath(); p.Arc(center, center.x - 3, -90, -90 + 360 * chance); p.Stroke();
            };
        }

        /// Seçeneğin düğmede görünmeyen ayrıntıları, ipucu kutusunda alt alta yazar (#902).
        public static string ChoiceTip(Choice c, bool timeout)
        {
            if (c == null) return null;
            var lines = new List<string>();
            if (timeout) lines.Add("If time runs out");
            foreach (var effect in c.effects)
                if (effect.stat != Stat.Cash) lines.Add(StatNames.Say(effect));
            if (!string.IsNullOrEmpty(c.note)) lines.Add(c.note);
            if (c.failNote != null || c.failEffects.Length > 0)
            {
                lines.Add("If it fails:");
                // Ödenen para düğmede yazıyor: tutmayınca da yalnız o gidiyorsa ikinci kez yazılmaz (#1167).
                foreach (var effect in c.failEffects)
                    if (effect.stat != Stat.Cash || effect.amount != -c.cost) lines.Add(StatNames.Say(effect));
                if (c.failNote != null) lines.Add(c.failNote);
            }
            return lines.Count == 0 ? null : string.Join("\n", lines);
        }

        void ChoiceButton(VisualElement parent, int number, Choice c)
        {
            VisualElement button;
            if (c.why == null) button = Hud.Btn(null, null, () => { if (!MayAnswer(shownAt, Time.unscaledTime)) return; events.Pick(c.key); }, null, "ev-choice");
            else
            {
                button = TycoonHud.Box("btn ev-choice off", null, true);
                button.RegisterCallback<ClickEvent>(_ => { if (!MayAnswer(shownAt, Time.unscaledTime)) return; Sfx.Play("no"); });
            }
            parent.Add(button);
            string tip = ChoiceTip(c, events.TimeoutChoice == c);
            if (tip != null) button.tooltip = tip;

            button.Add(Hud.Text(number <= 5 ? number.ToString() : "", "ev-key")); // klavyede yalnız 1-5
            var center = TycoonHud.Box("ev-center", button);
            var heading = TycoonHud.Box("ev-heading", center);
            heading.Add(Hud.Text(c.label, "ev-choice-text"));
            // kilitli seçeneğin nedeni kartta durur, öteki ayrıntılar ipucunda (#902, #1142)
            if (!string.IsNullOrEmpty(c.why)) center.Add(Hud.Text(c.why, "ev-why"));

            int cash = -c.cost;
            foreach (var effect in c.effects)
                if (effect.stat == Stat.Cash) cash += effect.amount;
            if (cash != 0) Tag(button, (cash > 0 ? "+" : "") + Lang.Money(cash), cash > 0, "ev-cost");
            if (c.chance is float chance) Ring(button, chance);
        }

        /// 1-5 seçer, Enter devam eder.
        void Keys()
        {
            var kb = DevMenu.Keys;
            var open = events.Card;
            if (kb == null) return;

            if (open.result != null || open.stuck)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) events.Continue();
                return;
            }

            if (!MayAnswer(shownAt, Time.unscaledTime)) return;
            var digits = new[] { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key, kb.digit5Key };
            for (int i = 0; i < digits.Length && i < open.choices.Count; i++)
            {
                if (!digits[i].wasPressedThisFrame) continue;
                if (open.choices[i].why != null) Sfx.Play("no");
                else events.Pick(open.choices[i].key);
                return;
            }
        }

        // ---------- salondaki ikonlar ----------
        /// İkonun yarı eni, boyu, kenarla arası ve altında ipucunun ve alt düğmelerin sığacağı yer (Events.uss: ev-pin, ev-hint).
        const float PinHalf = 28, PinTall = 56, Edge = 12, HintRoom = 100, HintHalf = 130;

        /// İkonun durabileceği en yakın yer: üst çubuğun altında, ekranın içinde. at: ikonun alt ucu. bar: üst çubuğun alt kenarı.
        public static Vector2 Inside(Vector2 at, Vector2 size, float bar) => new(
            Mathf.Clamp(at.x, PinHalf + Edge, Mathf.Max(PinHalf + Edge, size.x - PinHalf - Edge)),
            Mathf.Clamp(at.y, bar + Edge + PinTall, Mathf.Max(bar + Edge + PinTall, size.y - HintRoom)));

        static readonly Vector2[] Ways = { Vector2.up, Vector2.right, Vector2.down, Vector2.left };

        /// Kenara çekilen ikonlar üst üste binmesin, hepsine basılabilsin: yeri doluysa yanındaki ilk boş yere geçer.
        public static Vector2 Apart(Vector2 at, List<Vector2> taken, Vector2 size, float bar)
        {
            const float step = PinTall + 8;
            bool Free(Vector2 p) => !taken.Exists(t => Mathf.Abs(t.x - p.x) < PinTall && Mathf.Abs(t.y - p.y) < PinTall);
            if (Free(at)) return at;
            for (int far = 1; far <= 8; far++)
                foreach (var way in Ways)
                    if (Inside(at + way * (step * far), size, bar) is var p && Free(p)) return p;
            return at;
        }

        /// Üst çubuğun alt kenarı, bu katmanın ölçüsünde.
        float BarBottom()
        {
            stats ??= layer.parent?.Q(className: "he-stat")?.parent;
            return stats is { panel: not null } ? layer.WorldToLocal(stats.worldBound).yMax : 0;
        }

        /// Alttaki olay listesinin hizasındaki ikon listenin üstünde kalır, yoksa altına girip tıklanamıyordu (#670).
        Vector2 Room(float x, Vector2 size)
        {
            if (strip.resolvedStyle.display == DisplayStyle.None || !(strip.layout.width > 1)) return size;
            var at = layer.WorldToLocal(strip.worldBound);
            if (x > at.xMin - PinHalf && x < at.xMax + PinHalf) size.y = Mathf.Min(size.y, at.yMin - Edge + HintRoom);
            return size;
        }

        void DrawPins()
        {
            if (events.Lives.Count == 0 && pins.Count == 0) return;

            gone.Clear();
            foreach (var e in pins.Keys)
                if (!Contains(e)) gone.Add(e);
            foreach (var e in gone)
            {
                pins[e].root.RemoveFromHierarchy();
                pins.Remove(e);
            }
            if (events.Lives.Count == 0) return;

            var cam = IsoCamera.I.cam;
            var size = layer.layout.size;
            float bar = BarBottom();
            taken.Clear();

            // Bu karede görünmeyecek pinler (sessiz olanlar ya da başka kümenin üyesi olanlar) eski yerinde kalmasın.
            foreach (var pin in pins.Values)
                pin.root.style.display = DisplayStyle.None;

            entries.Clear();
            lives.Clear();
            foreach (var e in events.Lives)
            {
                if (e.Quiet) continue; // görevlisi hallediyor
                if (!pins.TryGetValue(e, out var pin)) pins[e] = pin = NewPin(e);

                var view = cam.WorldToViewportPoint(e.At + Vector3.up * Height(e));
                var spot = new Vector2(view.x * size.x, (1 - view.y) * size.y);
                if (e.what is OfficerEvent)
                {
                    var at = Inside(spot, Room(spot.x, size), bar);
                    pin.root.style.left = at.x;
                    pin.root.style.top = at.y;
                    pin.hint.text = e.what.Hint(e);
                    pin.hint.style.left = Mathf.Clamp(-HintHalf, Edge - at.x, size.x - Edge - 2 * HintHalf - at.x);
                    pin.root.style.display = game.Phase == Phase.Night ? DisplayStyle.Flex : DisplayStyle.None;
                    continue;
                }
                int index = lives.Count;
                lives.Add(e);
                entries.Add(new FloorSigns.PinEntry
                {
                    index = index,
                    pos = Inside(spot, Room(spot.x, size), bar),
                    kind = FloorSigns.KindOf(e.what),
                    left = e.left,
                    title = e.what.Text.title,
                    hint = e.what.Hint(e),
                });
            }

            if (entries.Count == 0) return;
            var clusters = FloorSigns.Cluster(entries);
            float ortho = IsoCamera.I && IsoCamera.I.cam ? IsoCamera.I.cam.orthographicSize : 8.2f;
            foreach (var cluster in clusters)
            {
                var leadLive = lives[cluster.lead.index];
                var pin = pins[leadLive];

                // Kenara itilen ya da başka kümeye çok yaklaşan lider boş bir yana kayar; yerinde duran oynamaz.
                var at = Apart(cluster.pos, taken, Room(cluster.pos.x, size), bar);
                taken.Add(at);
                pin.root.style.left = at.x;
                pin.root.style.top = at.y;

                float sc = FloorSigns.ScaleFor(cluster.lead.kind, ortho);
                pin.root.style.scale = new Scale(new Vector2(sc, sc));

                pin.kind = cluster.lead.kind;
                pin.button.EnableInClassList("pin-work", pin.kind == FloorSigns.PinKind.Work);
                pin.button.EnableInClassList("pin-danger", pin.kind == FloorSigns.PinKind.Danger);
                pin.button.EnableInClassList("pin-vip", pin.kind == FloorSigns.PinKind.Vip);
                pin.button.EnableInClassList("pin-cluster", cluster.Count > 1);
                pin.button.EnableInClassList("busy", leadLive.helper);

                if (cluster.Count > 1)
                {
                    pin.count.text = cluster.Count.ToString();
                    pin.count.style.display = DisplayStyle.Flex;
                }
                else pin.count.style.display = DisplayStyle.None;

                pin.group.Clear();
                foreach (var item in cluster.items) pin.group.Add(lives[item.index]);
                pin.hint.text = cluster.HintText();

                float nextRatio = FloorSigns.RemainingRatio(leadLive.left, leadLive.what.Seconds);
                bool nextUrgent = leadLive.left <= 5f;
                bool nextHasTimer = FloorSigns.HasTimer(leadLive.what);
                bool nextBusy = leadLive.helper;
                if (Mathf.Abs(nextRatio - pin.timerRatio) > 0.005f || nextUrgent != pin.urgent || nextHasTimer != pin.hasTimer || nextBusy != pin.busy)
                {
                    pin.timerRatio = nextRatio;
                    pin.urgent = nextUrgent;
                    pin.hasTimer = nextHasTimer;
                    pin.busy = nextBusy;
                    pin.button.MarkDirtyRepaint();
                }

                // kenardaki ikonun ipucu da ekranda kalsın
                pin.hint.style.left = Mathf.Clamp(-HintHalf, Edge - at.x, Mathf.Max(Edge - at.x, size.x - Edge - 2 * HintHalf - at.x));
                // kapanışta süre işlemez ve herkes çıkar: ikon boş yere asılı kalmasın
                pin.root.style.display = game.Phase == Phase.Night ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        // ---------- gece olay şeridi ----------
        StripRow NewStripRow()
        {
            var row = new StripRow { root = TycoonHud.Box("ev-strip-row", strip) };
            row.root.pickingMode = PickingMode.Position;
            row.root.style.display = DisplayStyle.None;

            row.icon = new Icon(Ico.Bang, 24);
            row.icon.AddToClassList("ev-strip-icon");
            row.icon.pickingMode = PickingMode.Ignore;
            row.root.Add(row.icon);

            row.name = Hud.Text("", "ev-strip-name");
            row.name.pickingMode = PickingMode.Ignore;
            row.root.Add(row.name);

            var bar = TycoonHud.Box("ev-strip-bar", row.root);
            bar.pickingMode = PickingMode.Ignore;
            row.fill = TycoonHud.Box("ev-strip-fill", bar);
            row.fill.pickingMode = PickingMode.Ignore;

            row.time = Hud.Text("", "ev-strip-time");
            row.time.pickingMode = PickingMode.Ignore;
            row.root.Add(row.time);

            row.root.RegisterCallback<ClickEvent>(_ =>
            {
                Sfx.Play("click");
                if (IsoCamera.I && row.live != null)
                {
                    var at = row.live.At;
                    IsoCamera.I.target = new Vector3(at.x, 0, at.z);
                }
            });
            return row;
        }

        void DrawStrip()
        {
            if (game.Phase != Phase.Night || events.Lives.Count == 0)
            {
                if (strip.style.display != DisplayStyle.None) strip.style.display = DisplayStyle.None;
                return;
            }
            int overflow = EventStrip.PickInto(events.Lives, stripShown);
            if (stripShown.Count == 0)
            {
                if (strip.style.display != DisplayStyle.None) strip.style.display = DisplayStyle.None;
                return;
            }

            if (strip.style.display != DisplayStyle.Flex) strip.style.display = DisplayStyle.Flex;
            var slot = layer.parent?.Q(className: "he-slot");
            // gece düğmelerinin üstünde (#839)
            float bottom = slot != null && slot.layout.height > 1f ? slot.parent.layout.height - slot.layout.yMin + 10f : 18f;
            strip.style.bottom = bottom;

            for (int i = 0; i < stripRows.Count; i++)
            {
                var row = stripRows[i];
                if (i >= stripShown.Count)
                {
                    if (row.root.style.display != DisplayStyle.None) row.root.style.display = DisplayStyle.None;
                    row.live = null;
                    continue;
                }

                var e = stripShown[i];
                if (row.root.style.display != DisplayStyle.Flex) row.root.style.display = DisplayStyle.Flex;
                row.live = e;

                if (row.icon.Kind != e.what.Icon) row.icon.Kind = e.what.Icon;
                string title = e.what.Text.title;
                if (row.lastTitle != title) { row.lastTitle = title; row.name.text = title; }

                int pct = Mathf.RoundToInt(Mathf.Clamp01(FloorSigns.RemainingRatio(e.left, e.what.Seconds)) * 100f);
                if (row.lastPct != pct) { row.lastPct = pct; row.fill.style.width = Length.Percent(pct); }
                string t = EventStrip.TimeText(e);
                if (row.lastTime != t) { row.lastTime = t; row.time.text = t; }

                var kind = FloorSigns.KindOf(e.what);
                if (row.lastKind != kind)
                {
                    row.lastKind = kind;
                    row.root.EnableInClassList("pin-work", kind == FloorSigns.PinKind.Work);
                    row.root.EnableInClassList("pin-danger", kind == FloorSigns.PinKind.Danger);
                    row.root.EnableInClassList("pin-vip", kind == FloorSigns.PinKind.Vip);
                }

                bool busy = e.helper != null;
                bool urgent = !busy && FloorSigns.HasTimer(e.what) && e.left <= 5f;
                if (row.lastUrgent != urgent) { row.lastUrgent = urgent; row.root.EnableInClassList("urgent", urgent); }
                if (row.lastBusy != busy) { row.lastBusy = busy; row.root.EnableInClassList("busy", busy); }
            }

            if (overflow > 0)
            {
                string mt = overflow == 1 ? "+1 more open" : $"+{overflow} more open";
                if (lastMoreText != mt) { lastMoreText = mt; moreLabel.text = mt; }
                if (moreLabel.style.display != DisplayStyle.Flex) moreLabel.style.display = DisplayStyle.Flex;
            }
            else if (moreLabel.style.display != DisplayStyle.None)
            {
                moreLabel.style.display = DisplayStyle.None;
            }
        }

        bool Contains(Live e)
        {
            foreach (var x in events.Lives)
                if (x == e) return true;
            return false;
        }

        static float Height(Live e)
        {
            if (e.agent) return 1.9f;
            if (e.item != 0 && World.I.items.TryGetValue(e.item, out var p)) return p.built.height * p.data.scale + .5f;
            return e.what.IconHeight;
        }

        Pin NewPin(Live e)
        {
            var pin = new Pin { root = TycoonHud.Box("ev-anchor", icons), kind = FloorSigns.KindOf(e.what) };
            pin.root.style.display = DisplayStyle.None; // küme lideri olunca DrawPins gösterir
            pin.button = TycoonHud.Box("ev-pin", pin.root, true);
            if (e.what is OfficerEvent)
            {
                pin.button.AddToClassList("ev-officer");
                pin.button.Add(new Icon(e.what.Icon, 26));
            }
            else pin.button.Add(new Icon(e.what.Icon, 30));
            if (e.what is not OfficerEvent) pin.button.generateVisualContent += c => FloorSigns.DrawFrame(c, pin.button.contentRect, pin.kind, pin.timerRatio, pin.urgent, pin.hasTimer, pin.busy);

            pin.count = Hud.Text("", "ev-count");
            pin.count.pickingMode = PickingMode.Ignore;
            pin.count.style.display = DisplayStyle.None;
            pin.button.Add(pin.count);

            var hint = Hud.Text(e.what.Hint(e), "ev-hint");
            pin.root.Add(hint);
            pin.hint = hint;
            pin.button.RegisterCallback<PointerEnterEvent>(_ => hint.AddToClassList("show"));
            pin.button.RegisterCallback<PointerLeaveEvent>(_ => hint.RemoveFromClassList("show"));
            pin.button.RegisterCallback<ClickEvent>(_ =>
            {
                Sfx.Play("click");
                Live target = null;
                foreach (var x in pin.group)
                    if (!x.helper && x.what.CanAttend) { target = x; break; }
                events.Attend(target ?? e);
                pin.hint.text = GroupHint(pin, e); // bedel arttıysa yenisi yazsın
            });

            EventSounds.Play(e.what);
            return pin;
        }

        /// Tıklanan kümenin ipucu: en kritik olayın ipucu, kalabalıksa sade bir "daha yakında" eki.
        static string GroupHint(Pin pin, Live fallback)
        {
            if (pin.group.Count == 0) return fallback.what.Hint(fallback);
            var lead = pin.group[0];
            string hint = lead.what.Hint(lead);
            if (pin.group.Count <= 1) return hint;
            if (string.IsNullOrEmpty(hint)) hint = lead.what.Text.title;
            return (hint ?? "") + $" (+{pin.group.Count - 1} more nearby)";
        }
    }

    /// Gece şeridinin sıralaması ve süre metni: saf, test edilebilir kurallar.
    public static class EventStrip
    {
        public const int MaxRows = 3;

        static readonly List<Live> pickScratch = new();
        public static (List<Live> shown, int overflow) Pick(IReadOnlyList<Live> lives, int max = MaxRows)
        {
            var shown = new List<Live>();
            int overflow = PickInto(lives, shown, max);
            return (shown, overflow);
        }

        public static int PickInto(IReadOnlyList<Live> lives, List<Live> shown, int max = MaxRows)
        {
            shown.Clear();
            pickScratch.Clear();
            if (lives != null)
            {
                for (int i = 0; i < lives.Count; i++)
                {
                    var e = lives[i];
                    if (e == null || e.Quiet || e.what is OfficerEvent) continue;
                    pickScratch.Add(e);
                }
            }

            pickScratch.Sort((a, b) =>
            {
                int byKind = FloorSigns.Priority(FloorSigns.KindOf(b.what)).CompareTo(FloorSigns.Priority(FloorSigns.KindOf(a.what)));
                if (byKind != 0) return byKind;
                int byHelper = (a.helper != null).CompareTo(b.helper != null);
                if (byHelper != 0) return byHelper;
                return a.left.CompareTo(b.left);
            });

            int take = Math.Min(Math.Max(0, max), pickScratch.Count);
            for (int i = 0; i < take; i++) shown.Add(pickScratch[i]);
            return Math.Max(0, pickScratch.Count - take);
        }

        public static string TimeText(Live e)
        {
            if (e.helper != null) return "On the way";
            if (!FloorSigns.HasTimer(e.what)) return "Active";
            return $"{Mathf.CeilToInt(Mathf.Max(0f, e.left))}s";
        }
    }
}
