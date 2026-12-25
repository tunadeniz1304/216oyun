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
            public VisualElement root, button, hint;
        }

        Events events;
        Game game;
        VisualElement layer, icons, dim, stats;
        bool dirty = true;
        int speed; // kart açıkken 1/2/3 ve boşluk tuşu hızı değiştirmesin

        readonly Dictionary<Live, Pin> pins = new();
        readonly List<Live> gone = new();
        readonly List<Vector2> taken = new(); // bu karede ikonların durduğu yerler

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
            layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/Events"));
            layer.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold"));
            icons = TycoonHud.Box("ev-icons", layer);
            events.Changed += () => dirty = true;
        }

        /// Kartın arkasında bir söz başlarsa (Whisper) zaman bırakılır; GameRunner işletmeden önce yine durdurulur.
        void Update()
        {
            if (Game.I == game && events.Card != null) Sim.Hold = true;
        }

        void LateUpdate()
        {
            if (Game.I != game) { Remove(); return; }

            if (!Narrator.Due && !TycoonHud.I.WindowOpen) events.Step(); // önce ara sahne, haciz penceresi ve gazete
            layer.style.display = GameMode.FullScreen || Narrator.Busy ? DisplayStyle.None : DisplayStyle.Flex;
            if (dirty) DrawCard();
            if (events.Card != null)
            {
                Sim.Hold = true;
                if (Sim.Speed != speed) Hud.I.SetSpeed(speed);
                if (!PauseMenu.On && !Narrator.Busy) Keys();
            }
            DrawPins();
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
            if (open == null) return;
            if (!wasOpen)
            {
                speed = Sim.Speed;
                BuildController.I.Cancel(); // yarım kalan yerleştirme kartın arkasında sürmesin
                BuildController.I.Select(null);
                EventSounds.Play(open.what);
            }

            dim = TycoonHud.Box("ev-dim", layer, true);
            var card = TycoonHud.Box("panel ev-card", dim, true);

            var look = open.what.MakeFace();
            if (open.what.Phone) PhoneView.Add(card, look, !wasOpen);
            else TycoonHud.Box("ev-face", card).style.backgroundImage = Portraits.Of("event " + look.Key, () => look);

            var body = TycoonHud.Box("ev-body", card);
            if (open.what.Phone) body.Add(Hud.Text("ON THE PHONE", "ph-call"));
            body.Add(Hud.Text(open.what.SpeakerName, "ev-who"));
            body.Add(Hud.Text(open.what.Text.title, "ev-title"));
            body.Add(Hud.Text(open.result ?? open.line, "ev-line"));
            if (open.changes.Count > 0)
            {
                var tags = TycoonHud.Box("ev-changes", body);
                foreach (var c in open.changes)
                {
                    var tag = Hud.Text(StatNames.Say(c), "ev-change");
                    tag.AddToClassList(c.Good ? "good" : "bad");
                    tags.Add(tag);
                }
            }

            var options = TycoonHud.Box("ev-opts", body);
            if (open.result != null)
            {
                options.Add(Hud.Btn(null, "Continue", events.Continue, null, "ev-next"));
                return;
            }

            // kişi listesi uzayabilir: kişiler kayan listede, "Back" altında hep görünür
            VisualElement list = options;
            if (open.asking != null)
            {
                var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
                scroll.AddToClassList("ev-people");
                options.Add(scroll);
                list = scroll.contentContainer;
            }
            for (int i = 0; i < open.choices.Count; i++)
                ChoiceButton(open.choices[i].key == Events.Back && open.asking != null ? options : list, i + 1, open.choices[i]);
            if (open.stuck) options.Add(Hud.Btn(null, "Let it go", events.Continue, null, "ev-next"));
        }

        void ChoiceButton(VisualElement parent, int number, Choice c)
        {
            VisualElement button;
            if (c.why == null) button = Hud.Btn(null, null, () => events.Pick(c.key), null, "ev-choice");
            else
            {
                button = TycoonHud.Box("btn ev-choice off", null, true);
                button.RegisterCallback<ClickEvent>(_ => Sfx.Play("no"));
            }
            parent.Add(button);

            button.Add(Hud.Text(number <= 4 ? number.ToString() : "", "ev-key")); // klavyede yalnız 1-4
            button.Add(Hud.Text(c.label, "ev-choice-text"));
            if (c.cost > 0) button.Add(Hud.Text(Lang.Money(c.cost), "ev-cost"));
            if (c.why != null) parent.Add(Hud.Text(c.why, "ev-why"));
        }

        /// 1-4 seçer, Enter devam eder.
        void Keys()
        {
            var kb = Keyboard.current;
            var open = events.Card;
            if (kb == null) return;

            if (open.result != null || open.stuck)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) events.Continue();
                return;
            }

            var digits = new[] { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key };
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

        void DrawPins()
        {
            gone.Clear();
            foreach (var e in pins.Keys)
                if (!Contains(e)) gone.Add(e);
            foreach (var e in gone)
            {
                pins[e].root.RemoveFromHierarchy();
                pins.Remove(e);
            }

            var cam = IsoCamera.I.cam;
            var size = layer.layout.size;
            float bar = BarBottom();
            taken.Clear();
            foreach (var e in events.Lives)
            {
                if (e.Quiet) continue; // görevlisi hallediyor
                if (!pins.TryGetValue(e, out var pin)) pins[e] = pin = NewPin(e);

                var view = cam.WorldToViewportPoint(e.At + Vector3.up * Height(e));
                var spot = new Vector2(view.x * size.x, (1 - view.y) * size.y);
                var at = Inside(spot, size, bar);
                if (at != spot) at = Apart(at, taken, size, bar); // salondaki yerinde duran ikon yerinden oynamaz
                taken.Add(at);
                pin.root.style.left = at.x;
                pin.root.style.top = at.y;
                // kenardaki ikonun ipucu da ekranda kalsın
                pin.hint.style.left = Mathf.Clamp(-HintHalf, Edge - at.x, Mathf.Max(Edge - at.x, size.x - Edge - 2 * HintHalf - at.x));
                // kapanışta süre işlemez ve herkes çıkar: ikon boş yere asılı kalmasın
                pin.root.style.display = game.Phase == Phase.Night ? DisplayStyle.Flex : DisplayStyle.None;
                pin.button.EnableInClassList("busy", e.helper);
                pin.button.MarkDirtyRepaint();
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
            var pin = new Pin { root = TycoonHud.Box("ev-anchor", icons) };
            pin.button = TycoonHud.Box("ev-pin", pin.root, true);
            pin.button.Add(new Icon(e.what.Icon, 30));
            pin.button.generateVisualContent += c => Ring(c, pin.button, e);

            var hint = Hud.Text(e.what.Hint(e), "ev-hint");
            pin.root.Add(hint);
            pin.hint = hint;
            pin.button.RegisterCallback<PointerEnterEvent>(_ => hint.AddToClassList("show"));
            pin.button.RegisterCallback<PointerLeaveEvent>(_ => hint.RemoveFromClassList("show"));
            pin.button.RegisterCallback<ClickEvent>(_ =>
            {
                Sfx.Play("click");
                events.Attend(e);
                hint.text = e.what.Hint(e); // bedel arttıysa yenisi yazsın
            });

            EventSounds.Play(e.what);
            return pin;
        }

        /// Kalan süre: ikonun çevresinde azalan halka, son 5 saniyede kırmızı.
        static void Ring(MeshGenerationContext c, VisualElement button, Live e)
        {
            var p = c.painter2D;
            var rect = button.contentRect;
            var center = new Vector2(rect.width / 2, rect.height / 2) + new Vector2(rect.x, rect.y);
            float part = Mathf.Clamp01(e.left / e.what.Seconds);
            if (part <= 0) return;

            p.lineWidth = 5;
            p.strokeColor = e.left <= 5 ? new Color(.78f, .2f, .24f) : new Color(.85f, .62f, .15f);
            p.BeginPath();
            p.Arc(center, rect.width / 2 + 1, -90, -90 + 360 * part);
            p.Stroke();
        }
    }
}
