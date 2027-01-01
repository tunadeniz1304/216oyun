using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Casino
{
    /// Hikâye arayüzü: açılış, üst göstergeler, konuşma kartı, baş üstü simgeler, gazete ve son.
    [DefaultExecutionOrder(50)]
    public class StoryUI : MonoBehaviour
    {
        public static StoryUI I;
        class Line { public Who who; public string text; public (string t, Ico i, Action go)[] opts; public bool whisper; }
        class Pin { public Transform at; public float y, until; public VisualElement e; public Vector2 off; public string room; public float born; public int count; public Label tally; }
        class Float { public Vector3 at; public float t; public Label e; }

        VisualElement fx, ui, top, open, rigs, talk, face, opts, modal, cashFill, trustFill, heatFill, nextMark, meter, meterFill, card, envelope, light; PlacedItem cardTable; Icon meterIcon; Label night, nightName, cash, goalName, trustName, envelopeText, strikes, who, line, openSub, tag, cardNet; Action modalGo;
        readonly List<Line> queue = new(); Line cur; float whisperEnd, cashShown; readonly List<Pin> pins = new(), badges = new(); readonly List<Float> floats = new(); readonly Dictionary<PlacedItem, (float sum, float born)> gains = new(); readonly Dictionary<Who, Texture2D> faces = new(); Agent hover, cardFor;
        static Story S => Story.I; static readonly Color Good = new(.16f, .56f, .34f), Bad = new(.78f, .2f, .24f);
        public bool Talking => cur != null && !cur.whisper; public bool Modal => modal != null && modal.childCount > 0;

        void Awake() => I = this;
        void Start()
        {
            var doc = GetComponent<UIDocument>().rootVisualElement; VisualElement Layer() { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.AddToClassList("root"); e.styleSheets.Add(Resources.Load<StyleSheet>("UI/Hud")); e.style.unityFontDefinition = FontDefinition.FromFont(Resources.Load<Font>("UI/Inter-SemiBold")); return e; }
            fx = Layer(); doc.Insert(0, fx); ui = Layer(); doc.Add(ui); BuildTop(); BuildBottom(); BuildTalk(); BuildFx(); modal = El("modal-layer", ui); modal.pickingMode = PickingMode.Ignore; StartCoroutine(Portraits()); Hud.I.ModeChanged(); Sync();
        }

        // ---------- yapı taşları ----------
        static VisualElement El(string cls, VisualElement parent, bool pick = false) { var e = new VisualElement { pickingMode = pick ? PickingMode.Position : PickingMode.Ignore }; foreach (var c in cls.Split(' ')) e.AddToClassList(c); parent?.Add(e); return e; }
        static Label Tx(string t, string cls, VisualElement parent) { var l = Hud.Text(t, cls); parent.Add(l); return l; }
        static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
        static VisualElement Pic(string path, string cls, VisualElement parent) { var e = El(cls, parent); e.style.backgroundImage = Resources.Load<Texture2D>(path); return e; }

        void BuildTop()
        {
            var bar = El("topbar", ui); top = El("panel stats", bar, true); var a = El("stat", top); nightName = Tx("GECE", "stat-name", a); night = Tx("", "stat-value", a);
            var b = El("stat wide", top); var br = El("stat-row", b); Tx("KASA", "stat-name", br); goalName = Tx("", "stat-name", br); cash = Tx("", "stat-value", b); cashFill = Meter(b, "gold");
            var c = El("stat", top); trustName = Tx("GÜVEN", "stat-name", c); trustFill = Meter(c, "good"); c.AddToClassList("mid"); var d = El("stat last mid", top); strikes = Tx("DENETİM", "stat-name", d); heatFill = Meter(d, "bad"); envelope = Hud.Btn(Ico.Note, "", () => S.SendEnvelope(), null, "envelope"); envelopeText = envelope.Q<Label>(); bar.Add(envelope); Show(envelope, false);
        }
        static VisualElement Meter(VisualElement parent, string cls) { var l = El("meter", parent); return El("meter-fill " + cls, l); }

        void BuildBottom()
        {
            var row = El("bottom-mid", ui); open = El("open", row, true); open.Add(new Icon(Ico.Door, 30)); var t = El("open-text", open); Tx("Kapıyı aç", "open-title", t); openSub = Tx("", "open-sub", t); open.RegisterCallback<ClickEvent>(_ => S.OpenDoors()); rigs = El("panel rigs", row, true);
        }

        void BuildTalk()
        {
            var row = El("talk-row", ui); talk = El("talk", row, true); face = El("face", talk); var body = El("talk-body", talk); who = Tx("", "talk-who", body); line = Tx("", "talk-line", body); opts = El("talk-opts", body); nextMark = El("talk-next", talk); nextMark.Add(new Icon(Ico.Next, 22)); talk.RegisterCallback<ClickEvent>(_ => { if (cur != null && cur.opts == null) { Sfx.Play("click"); Next(); } }); Show(talk, false);
        }

        void BuildFx()
        {
            meter = El("suspect", fx); meter.Add(meterIcon = new Icon(Ico.Note, 22)); var l = El("suspect-line", meter); meterFill = El("suspect-fill", l); Show(meter, false); tag = Tx("", "tag", fx); Show(tag, false);
        }

        // ---------- üst ve alt şerit ----------
        public void Sync()
        {
            if (ui == null) return; bool on = Story.On && S.phase != Story.Phase.End; Show(top.parent, on); Show(open, S.phase == Story.Phase.Day && !Talking); Show(rigs, false); if (S.phase == Story.Phase.Title && GameMode.OldMenu) Title(); else if (S.phase == Story.Phase.Title) CloseModal(); else if (S.phase is Story.Phase.Off or Story.Phase.Day or Story.Phase.Night or Story.Phase.Debt) CloseModal(); if (!on) return;
            bool r = Story.Rise; goalName.text = r ? "taksit " + Economy.Money(Economy.RiseDebt) : "hedef " + Economy.Money(Economy.Goal); trustName.text = r ? "İTİBAR" : "GÜVEN"; meterIcon.Kind = r ? Ico.Eye : Ico.Note; Show(envelope, S.CanEnvelope); envelopeText.text = "Haydar’a zarf, " + Economy.Money(S.EnvelopePrice);
            strikes.text = r ? S.d.strikes > 0 ? "ISI · 1 BASKIN" : "ISI" : S.d.strikes > 0 ? "DENETİM · 1 İHTAR" : "DENETİM"; strikes.EnableInClassList("alarm", S.d.strikes > 0); if (S.phase == Story.Phase.Night) Rigs(); Badges();
        }

        void Rigs()
        {
            rigs.Clear(); bool any = false; light = null; if (Story.Rise)
            {
                bool off = Story.Dark; light = El("rig light", rigs, true); light.EnableInClassList("off", off); light.Add(new Icon(off ? Ico.BulbOff : Ico.Bulb, 30)); Tx(off ? "Işığı aç" : "Işığı kapat", "light-name", light); Tx("L", "key", light); light.RegisterCallback<ClickEvent>(_ => S.ToggleLights()); Show(rigs, true); return;
            } foreach (var t in new[] { "roulette", "blackjack", "slot" }) { if (!S.CanUseRig(t)) continue; any = true; bool on = S.RigOn(t); string k = t; var b = El("rig", rigs, true); b.EnableInClassList("on", on); b.Add(new Icon(t == "roulette" ? Ico.Magnet : t == "blackjack" ? Ico.Copy : Ico.Seven, 24)); var x = El("rig-text", b); Tx(Economy.RigName(t), "rig-name", x); Tx(on ? "Açık" : "Kapalı", "rig-state", x); b.RegisterCallback<ClickEvent>(_ => S.SetRig(k, !S.RigOn(k))); }
            if (S.AnyRig) { var c = El("rig stop", rigs, true); Tx("H", "key first", c); Tx("Hepsini kapat", "rig-name", c); c.RegisterCallback<ClickEvent>(_ => S.AllHonest()); } Show(rigs, any);
        }

        /// Hilesi açık masaların üstünde küçük kırmızı işaret durur.
        void Badges()
        {
            foreach (var b in badges) b.e.RemoveFromHierarchy(); badges.Clear(); if (S.phase != Story.Phase.Night) return; foreach (var p in World.I.items.Values) if (p.data.rig) { var e = El("badge", fx); e.Add(new Icon(p.data.type == "roulette" ? Ico.Magnet : p.data.type == "blackjack" ? Ico.Copy : Ico.Seven, 18)); badges.Add(new Pin { at = p.transform, y = p.built.height * p.data.scale + .25f, e = e }); }
        }

        // ---------- konuşma ----------
        public void Say(Who w, string t) => Push(new Line { who = w, text = t });
        public void Choose(Who w, string t, params (string, Ico, Action)[] o) { var l = new Line { who = w, text = t, opts = o }; if (cur is { whisper: true }) cur = null; if (GameMode.InNight) { queue.Insert(0, l); if (cur == null) Next(); } else Push(l); }
        public void Whisper(Who w, string t) { var l = new Line { who = w, text = t, whisper = true }; if (cur is { whisper: true }) { cur = null; queue.RemoveAll(x => x.whisper); } Push(l); }
        void Push(Line l) { queue.Add(l); if (cur == null) Next(); }
        void Next()
        {
            bool was = Talking; cur = queue.Count > 0 ? queue[0] : null; if (cur != null) queue.RemoveAt(0); Sim.Hold = cur?.opts != null; Show(talk, cur != null); if (cur != null)
            {
                who.text = Lang.T(StoryText.Name(cur.who)); line.text = cur.text; face.style.backgroundImage = faces.TryGetValue(cur.who, out var f) ? f : null; opts.Clear(); Show(opts, cur.opts != null); Show(nextMark, cur.opts == null && !cur.whisper); talk.EnableInClassList("whisper", cur.whisper); whisperEnd = Time.unscaledTime + 1.8f + cur.text.Length * .055f; if (!cur.whisper) Sfx.Play("talk");
                if (cur.opts != null) foreach (var o in cur.opts) { var go = o.go; opts.Add(Hud.Btn(o.i, o.t, () => { Next(); go(); }, null, "choice")); }
            }
            if (was != Talking) { Hud.I.Relayout(); Sync(); }
        }
        void ClearTalk() { queue.Clear(); cur = null; Sim.Hold = false; if (talk != null) Show(talk, false); }

        /// Boşluk ya da Enter konuşmayı ve gazeteyi ilerletir.
        public bool KeyAdvance(Keyboard kb)
        {
            bool go = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame; if (Modal) { if (go && modalGo != null) modalGo(); return true; } if (!Talking) return false; if (go && cur.opts == null) Next(); return go || cur is { opts: not null };
        }

        // ---------- salonun üstündeki işaretler ----------
        public void Bubble(Transform at, float y, Ico i, float sec)
        {
            bool routine = GameMode.HouseEdge && Tycoon.FloorSigns.IsRoutine(i); string room = null;
            if (routine)
            {
                // olağan servis: odada tek küçük balon, üstünde kaç kişiye gittiği (#738). Dikkat isteyen balonun yerini almaz.
                if (pins.Exists(p => p.at == at && p.room == null)) return;
                room = Tycoon.FloorSigns.RoomKey(at.position);
                if (pins.Find(p => p.room == room && p.at && Tycoon.FloorSigns.Joins(p.born, Time.unscaledTime)) is { } same)
                {
                    same.count++; same.tally.text = "×" + same.count; Show(same.tally, true);
                    same.until = Mathf.Min(Time.unscaledTime + sec, same.born + Tycoon.FloorSigns.LongestService); return;
                }
            }
            var old = pins.Find(p => p.at == at); if (old != null) { old.e.RemoveFromHierarchy(); pins.Remove(old); } var e = El("bubble", fx); El("bubble-tail", e); var c = El("bubble-in", e); var ic = new Icon(i, routine ? 18 : 24); ic.style.color = i switch { Ico.Coin or Ico.Seven or Ico.Ring => new Color(.78f, .55f, .1f), Ico.Tea => new Color(.72f, .25f, .14f), Ico.Bottle => new Color(.16f, .45f, .33f), Ico.Sad => new Color(.3f, .45f, .65f), Ico.Bang or Ico.Out or Ico.Fist => Bad, Ico.Glass => new Color(.55f, .3f, .55f), _ => new Color(.13f, .19f, .25f) }; c.Add(ic); var pin = new Pin { at = at, y = y, until = Time.unscaledTime + sec, e = e, room = room, born = Time.unscaledTime, count = 1 }; pins.Add(pin);
            if (routine) { e.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/FloorSigns")); e.AddToClassList("routine"); pin.tally = Tx("", "bubble-tally", e); Show(pin.tally, false); }
        }
        public void Gain(PlacedItem it, float v) { gains[it] = gains.TryGetValue(it, out var g) ? (g.sum + v, g.born) : (v, Time.unscaledTime); }
        /// House Edge'de yalnız büyük tutar yazılır, küçüğü hiç çıkmaz (#897).
        void Pop(PlacedItem it, float v) { string look = GameMode.HouseEdge ? Tycoon.FloorSigns.GainLook(v) : ""; if (!it || Mathf.Abs(v) < 20 || look == null) return; var l = Tx((v > 0 ? "+" : "") + Economy.Money(v), "gain", fx); if (look == "") l.style.color = v > 0 ? new Color(.62f, 1, .7f) : new Color(1, .62f, .6f); else { l.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/FloorSigns")); l.AddToClassList("he-gain"); l.AddToClassList(look); } if (Mathf.Abs(v) >= 400) l.AddToClassList("big"); floats.Add(new Float { at = it.transform.position + Vector3.up * (it.built.height * it.data.scale + .75f), e = l }); if (v > 0 && !GameMode.HouseEdge) Sfx.Play("chip"); } // House Edge'de fişin sesi masadan gelir (TableSounds, #695)

        public void Hover(Agent a) => hover = a;
        public void Inspect(Agent a)
        {
            CloseCard(); if (!a || a.role is not (Role.Guest or Role.Rich)) return; cardFor = a; bool hasan = a == S.hasan; card = El("panel person", ui, true); var h = El("side-head", card); Tx(a.role == Role.Rich ? StoryText.Name(Who.Rich) : hasan ? StoryText.Name(Who.Hasan) : "Misafir", "person-name", h); cardNet = Tx("", "person-net", card); if (a.role == Role.Guest) card.Add(Hud.Btn(Ico.Out, hasan ? "Eve yolla" : "Dışarı at", () => { var t = cardFor; CloseCard(); S.Throw(t); }, null, "danger"));
        }
        public void CloseCard() { card?.RemoveFromHierarchy(); card = null; cardFor = null; cardTable = null; }
        /// Gece masaya tıklayınca açılan küçük kart: kazanç ve masa kuralı.
        public void TableCard(PlacedItem t)
        {
            CloseCard(); if (!t) return; cardTable = t; card = El("panel person table", ui, true); var h = El("side-head", card); Tx(t.def.name, "person-name", h); cardNet = Tx("", "person-net", card); var (soft, hard) = Economy.Rule(t.data.type); if (soft == "") return; var row = El("rule-row", card); Label say = null;
            var a = new Label("Cömert"); var b = new Label("Sert"); foreach (var o in new[] { a, b }) { o.AddToClassList("opt"); o.AddToClassList("rule"); row.Add(o); } say = Tx("", "rule-say", card); void Mark() { a.EnableInClassList("on", t.data.rule == 0); b.EnableInClassList("on", t.data.rule == 1); say.text = t.data.rule == 0 ? soft : hard; } Mark();
            a.RegisterCallback<ClickEvent>(_ => { S.SetRule(t, 0); Mark(); }); b.RegisterCallback<ClickEvent>(_ => { S.SetRule(t, 1); Mark(); });
        }
        public void ClearFx() { if (ui == null) return; foreach (var p in pins) p.e.RemoveFromHierarchy(); pins.Clear(); foreach (var f in floats) f.e.RemoveFromHierarchy(); floats.Clear(); gains.Clear(); foreach (var b in badges) b.e.RemoveFromHierarchy(); badges.Clear(); hover = null; CloseCard(); Show(meter, false); Show(tag, false); ClearTalk(); }

        Vector2 At(Vector3 w) { var cam = IsoCamera.I.cam; var sp = cam.WorldToScreenPoint(w); return RuntimePanelUtils.ScreenToPanel(ui.panel, new Vector2(sp.x, cam.pixelHeight - sp.y)); }
        void Put(VisualElement e, Vector3 w) { var p = At(w); e.style.left = p.x; e.style.top = p.y; }

        // ---------- House Edge: üst çubuğun altında kalan işaretler (#590) ----------
        /// Balonun, işaret ettiği noktanın üstünde kapladığı en ve boy (Hud.uss, .bubble-in) ve çubukla arasındaki boşluk.
        const float PinWide = 42, PinHigh = 50, BarGap = 8, Dodge = 70, Reach = 260;
        VisualElement bar; readonly List<Rect> pinSpots = new(), textSpots = new(); readonly List<(Float f, Vector2 p)> rising = new(); Rect toastSpot;
        /// İşaretlerin çıkabildiği en üst yer: görünen üst çubuğun altı, çubuk yoksa ekranın kenarı.
        float Ceiling()
        {
            if (bar?.panel == null) bar = ui.panel.visualTree.Q(className: "he-stat")?.parent;
            return bar != null && bar.resolvedStyle.display != DisplayStyle.None && bar.parent.resolvedStyle.display != DisplayStyle.None && bar.worldBound.height > 0 ? bar.worldBound.yMax + BarGap : 0;
        }
        /// bottom: işaretin alt kenarı. Ekranın üstünden bütünüyle çıkmış olan orada kalır, yoksa görünmeyen masaların yazıları kenara dizilirdi.
        public static float Under(float ceiling, float bottom, float high) => bottom <= 0 ? bottom : Mathf.Max(bottom, ceiling + high);
        /// Gelir yazısının yeri: öbür yazıların altına kayar, yakında boşluk varsa balonlardan da kaçar.
        public static Rect Clear(Rect want, List<Rect> texts, List<Rect> pins)
        {
            static Rect Slide(Rect r, List<Rect> a, List<Rect> b)
            {
                for (int turn = 0; turn < 12; turn++)
                {
                    float y = r.y; foreach (var o in a) if (o.Overlaps(r)) r.y = o.yMax; if (b != null) foreach (var o in b) if (o.Overlaps(r)) r.y = o.yMax; if (r.y == y) break;
                }
                return r;
            }
            Rect all = Slide(want, texts, pins), hard = Slide(want, texts, null); return all.y - want.y <= Dodge || all.y - hard.y <= Dodge / 2 ? all : hard;
        }
        /// Balonun yeri: öbür balonlardan ve bildirimden kaçan en yakın boşluk. last: geçen karedeki kayması, iki eş yer arasında gidip gelmesin (#637).
        public static Rect Apart(Rect want, List<Rect> taken, float ceiling, float width, Vector2 last)
        {
            bool Free(Rect r) { foreach (var o in taken) if (o.Overlaps(r)) return false; return true; }
            if (Free(want)) return want; var xs = new List<float> { want.x }; var ys = new List<float> { want.y };
            foreach (var o in taken) if (Mathf.Abs(o.center.y - want.center.y) < Reach && o.xMin - want.xMax < Reach && want.xMin - o.xMax < Reach) { xs.Add(o.xMin - want.width); xs.Add(o.xMax); ys.Add(o.yMin - want.height); ys.Add(o.yMax); }
            var best = want; float least = float.MaxValue; foreach (var x in xs) foreach (var y in ys)
            {
                if (y < ceiling || x < Mathf.Min(0, want.x) || x + want.width > Mathf.Max(width, want.xMax)) continue; var r = new Rect(x, y, want.width, want.height); var off = r.position - want.position;
                float cost = off.magnitude + (off - last).magnitude * .3f; if (cost < least && Free(r)) { best = r; least = cost; }
            }
            return best;
        }
        void PutPin(Pin p, float ceiling)
        {
            var at = At(p.at.position + Vector3.up * p.y); float wide = p.room == null ? PinWide : p.count > 1 ? 58 : 30, high = p.room == null ? PinHigh : 38; at.y = Under(ceiling, at.y, high); var want = new Rect(at.x - wide / 2, at.y - high, wide, high); var spot = want;
            if (at.y > 0) { spot = Apart(want, pinSpots, ceiling, ui.resolvedStyle.width, p.off); pinSpots.Add(spot); }
            p.off = spot.position - want.position; p.e.style.left = spot.center.x; p.e.style.top = spot.yMax;
        }
        void PutTexts(float ceiling)
        {
            rising.Sort((a, b) => a.p.y.CompareTo(b.p.y)); textSpots.Clear(); if (toastSpot.height > 0) textSpots.Add(toastSpot); foreach (var (f, p) in rising)
            {
                float wide = f.e.layout.width, high = f.e.layout.height; if (!(wide > 0)) { f.e.style.opacity = 0; continue; } // ilk karede boyu daha belli değil, yerleşince görünür
                float bottom = Under(ceiling, p.y, high); var spot = new Rect(p.x - wide / 2, bottom - high, wide, high); if (bottom > 0) { spot = Clear(spot, textSpots, pinSpots); textSpots.Add(spot); }
                f.e.style.left = p.x; f.e.style.top = spot.yMax;
            }
            rising.Clear();
        }

        int lastStoryCash = int.MinValue, lastStoryNight = -1;
        bool lastStoryDark;
        string lastStoryClock, lastStoryOpenSub;

        void LateUpdate()
        {
            if (ui?.panel == null) return; float now = Time.unscaledTime; if (cur is { whisper: true } && now > whisperEnd) Next(); if (!GameMode.Playing) return;
            if (Story.On)
            {
                float c = S.Cash; cashShown = Mathf.Abs(c - cashShown) < 1 ? c : Mathf.Lerp(cashShown, c, 1 - Mathf.Exp(-9 * Time.unscaledDeltaTime));
                int cashInt = Mathf.RoundToInt(cashShown);
                if (cashInt != lastStoryCash)
                {
                    lastStoryCash = cashInt;
                    cash.text = Economy.Money(cashShown);
                    cash.style.color = cashShown < 0 ? Bad : new Color(.12f, .18f, .23f);
                    cashFill.style.width = Length.Percent(Mathf.Clamp01(cashShown / (Story.Rise ? Economy.RiseDebt : Economy.Goal)) * 100);
                }
                trustFill.style.width = Length.Percent(S.d.trust); heatFill.style.width = Length.Percent(Mathf.Min(100, S.d.heat));
                bool dark = S.phase is Story.Phase.Night or Story.Phase.Closing;
                string clk = dark ? S.ClockText : null;
                if (dark != lastStoryDark || S.d.night != lastStoryNight || clk != lastStoryClock)
                {
                    lastStoryDark = dark; lastStoryNight = S.d.night; lastStoryClock = clk;
                    nightName.text = dark ? S.d.night + ". GECE" : "GECE";
                    night.text = dark ? clk : S.d.night + " / " + Economy.Nights;
                }
                if (S.phase == Story.Phase.Day)
                {
                    string sub = $"~{S.Expected} misafir, gider {Economy.Money(S.NightCost())}";
                    if (sub != lastStoryOpenSub) { lastStoryOpenSub = sub; openSub.text = sub; }
                }
            }
            bool edge = GameMode.HouseEdge; float ceiling = edge && pins.Count + floats.Count + gains.Count > 0 ? Ceiling() : 0; pinSpots.Clear(); toastSpot = edge && Hud.I ? Hud.I.ToastBox : Rect.zero; if (toastSpot.height > 0) pinSpots.Add(toastSpot);
            for (int i = pins.Count - 1; i >= 0; i--) { var p = pins[i]; if (!p.at || now > p.until) { p.e.RemoveFromHierarchy(); pins.RemoveAt(i); } else if (edge) PutPin(p, ceiling); else Put(p.e, p.at.position + Vector3.up * p.y); }
            for (int i = badges.Count - 1; i >= 0; i--) { var p = badges[i]; if (!p.at) { p.e.RemoveFromHierarchy(); badges.RemoveAt(i); } else Put(p.e, p.at.position + Vector3.up * p.y); }
            due.Clear(); foreach (var g in gains) if (now > g.Value.born + (edge ? Tycoon.FloorSigns.GainWait(g.Value.sum) : 1.1f)) due.Add(g.Key); foreach (var k in due) { Pop(k, gains[k].sum); gains.Remove(k); }
            for (int i = floats.Count - 1; i >= 0; i--) { var f = floats[i]; f.t += Time.unscaledDeltaTime / 1.5f; if (f.t >= 1) { f.e.RemoveFromHierarchy(); floats.RemoveAt(i); continue; } var up = f.at + Vector3.up * (1 - (1 - f.t) * (1 - f.t)) * .7f; if (edge) rising.Add((f, At(up))); else Put(f.e, up); f.e.style.opacity = Mathf.Clamp01((1 - f.t) * 3); }
            if (edge) PutTexts(ceiling);
            if (!Story.On) return; // buradan sonrası eski modların kartları
            var (wt, wv, wy) = S.Watch; bool sus = wt && wv > .02f; Show(meter, sus); if (sus) { Put(meter, wt.position + Vector3.up * wy); meter.BringToFront(); meterFill.style.width = Length.Percent(wv * 100); }
            light?.EnableInClassList("alert", !Story.Dark && Street.I.Police && Street.I.Z > -Street.Zone && Street.I.Z < 9 && Mathf.Repeat(now * 2.6f, 1) < .5f);
            bool h = hover && hover != cardFor && hover.role is Role.Guest or Role.Rich && hover && hover != cardFor; Show(tag, h); if (h) { tag.text = Net(hover); Put(tag, hover.transform.position + Vector3.up * 1.6f); }
            if (card != null && cardTable) { cardNet.text = cardTable.earned == 0 ? "Bu gece boş" : "Bu gece: " + (cardTable.earned > 0 ? "+" : "") + Economy.Money(cardTable.earned); cardNet.style.color = cardTable.earned < 0 ? Bad : Good; var p = At(cardTable.transform.position + Vector3.up * 1.15f); card.style.left = Mathf.Clamp(p.x, 140, ui.resolvedStyle.width - 140); card.style.top = Mathf.Max(300, p.y); }
            else if (card != null) { if (!cardFor || cardFor.wantsOut) CloseCard(); else { cardNet.text = Net(cardFor); cardNet.style.color = cardFor.net > 0 ? Bad : Good; var p = At(cardFor.transform.position + Vector3.up * 1.7f); card.style.left = Mathf.Clamp(p.x, 130, ui.resolvedStyle.width - 130); card.style.top = Mathf.Max(260, p.y); } }
        }
        readonly List<PlacedItem> due = new();
        static string Net(Agent a) => a.net == 0 ? "Henüz oynamadı" : a.net > 0 ? "Kazandı: " + Economy.Money(a.net) : "Kaybetti: " + Economy.Money(-a.net);

        // ---------- tam ekran sayfalar ----------
        VisualElement OpenModal(string cls, Action go) { CloseModal(); ClearTalk(); CloseCard(); var back = El("scrim " + cls, modal, true); modalGo = go; return back; }
        void CloseModal() { modal?.Clear(); modalGo = null; }

        void Title()
        {
            var b = OpenModal("title-scrim", null); var box = El("title-box", b); bool seven = menuSeven; if (seven) { Pic("Paper/title", "title-art", box); Tx("Dayından bir casino kaldı. Bir de borcu.", "title-line", box); } else { Pic("Paper/baslik", "title-art tall", box); Tx("Kahvehanenin arkasında bir oda, cebinde borç para.", "title-line", box); }
            void Item(string t, Action go, string cls = "") { var e = El("menu " + cls, box, true); var l = Tx(t, "menu-text", e); e.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); go(); }); e.userData = l; }
            int mode = seven ? 0 : 1, at = S.SavedNight(mode); if (at > 0) Item(S.SavedDone(mode) ? "Birinci bölümün sonu" : $"Devam et, {at}. gece", () => S.Continue(mode), "main"); bool sure = at == 0; Label fresh = null; Item("Yeni hikâye", () => { if (sure) { S.NewGame(mode); return; } sure = true; fresh.text = "Eski kayıt silinsin mi? Evet"; }, at > 0 ? "" : "main"); fresh = (Label)box[box.childCount - 1].userData; if (seven) { Item("Geri", () => { menuSeven = false; Title(); }); return; } var two = El("menu-two", box); box = two; Item("7 Gece", () => { menuSeven = true; Title(); }, "half"); Item("Serbest Mod", S.StartFree, "half"); box = (VisualElement)two.parent; Item("House Edge’e dön", () => Tycoon.GameRunner.I.BackToHouseEdge(), "half"); Tx("Bu oyun kurgudur ve gerçek kumarı teşvik etmez.", "title-note", b);
        }
        bool menuSeven; public void MainMenu(bool seven = false) => menuSeven = seven;

        public void Paper(string key)
        {
            var go = new Action(() => S.NextDay()); var b = OpenModal("dim", go); var p = El("paper", b, true); Pic("Paper/masthead", "mast", p); var r = El("paper-rule", p); Tx($"{S.d.night}. sabah", "paper-date", r); var ph = El("paper-photo", p); if (S.photo) ph.style.backgroundImage = S.photo; Pic("Paper/h_" + key, "paper-head", p);
            var f = El("paper-nums", p); void Num(string n, float v, bool sign) { var e = El("paper-num", f); Tx(n, "paper-small", e); var l = Tx((sign && v > 0 ? "+" : "") + Economy.Money(v), "paper-big", e); if (v < 0) l.AddToClassList("neg"); } Num("Masalar", S.tonight, true); Num("Gider", -S.costs, true); Num("Kasa", S.d.cash, false);
            string next = StoryText.Next[Mathf.Min(S.d.night, StoryText.Next.Length - 1)]; if (next != "") Tx(next, "paper-next", p); p.Add(Hud.Btn(null, S.d.night >= Economy.Nights ? "Borcu öde" : "Devam", go, null, "paper-btn")); Sfx.Play("paper");
        }

        /// Kara Necmi'nin defteri: arka odanın sabah raporu.
        public void Notebook(string key)
        {
            var go = new Action(() => S.NextDay()); var b = OpenModal("dim", go); var p = El("note", b, true); p.style.backgroundImage = Resources.Load<Texture2D>("Paper/defter"); var left = El("note-left", p); var ph = El("polaroid", left); var im = El("polaroid-in", ph); if (S.photo) im.style.backgroundImage = S.photo; Tx($"{S.d.night}. gece", "polaroid-text", ph);
            var right = El("note-right", p); void Row(string n, float v, bool sign, string cls = "") { var r = El("note-row " + cls, right); Tx(n, "note-name", r); var l = Tx((sign && v > 0 ? "+" : "") + Economy.Money(v), "note-num", r); if (v < 0) l.AddToClassList("neg"); } Row("Masalar", S.tonight, true); Row("Masraf", -S.costs, true); Row("Kasa", S.d.cash, false, "sum"); Pic("Paper/n_" + key, "note-say", right);
            int leftN = Economy.Nights - S.d.night; var foot = El("note-foot", p); var t = El("note-debt", foot); var tr = El("stat-row", t); Tx(leftN > 0 ? $"Rıza’nın taksiti, {leftN} gece sonra" : "Rıza kapıda", "note-small", tr); Tx(Economy.Money(Economy.RiseDebt), "note-small", tr); Meter(t, "gold").style.width = Length.Percent(Mathf.Clamp01(S.d.cash / Economy.RiseDebt) * 100); foot.Add(Hud.Btn(null, leftN > 0 ? "Devam" : "Kapıyı aç", go, null, "paper-btn note-btn")); Sfx.Play("paper");
        }

        public void ChapterEnd()
        {
            var d = S.d; var b = OpenModal("dim", null); var p = El("panel ending", b, true); var f = El("face large", p); if (faces.TryGetValue(d.paid ? Who.Necmi : Who.Riza, out var tex)) f.style.backgroundImage = tex; Tx("Birinci bölüm bitti", "end-title", p); Tx(d.paid ? "Taksit ödendi. Limandaki eski depo boşmuş, anahtarı Necmi’de." : "Taksit yetmedi. Rıza kasayı ve en iyi masayı aldı, ama oda hâlâ senin.", "end-line", p); Tx(RiseText.HasanEnd(d.hasan), "end-line second", p);
            var n = El("paper-nums", p); void Num(string a, string v) { var e = El("paper-num", n); Tx(a, "paper-small", e); Tx(v, "paper-big", e); } Num("Kasa", Economy.Money(d.cash)); Num("İtibar", "%" + Mathf.RoundToInt(d.trust)); Num("Isı", "%" + Mathf.RoundToInt(d.heat)); var r = El("end-row", p); r.Add(Hud.Btn(Ico.Undo, "Yeniden oyna", () => S.NewGame(1), null, "on")); r.Add(Hud.Btn(Ico.Door, "Ana menü", S.ToTitle)); Tx("İkinci bölüm, Eski Liman Deposu, hazırlanıyor.", "end-soon", p); Sfx.Play(d.paid ? "win" : "no");
        }

        public void Ending(string key)
        {
            bool rise = S.d.mode == 1; var (t, l) = rise ? RiseText.End(key) : StoryText.End(key); bool won = key is "honest" or "wolf"; var b = OpenModal("dim", null); var p = El("panel ending", b, true); var f = El("face large", p); if (faces.TryGetValue(key switch { "license" => Who.Inspector, "muhur" => Who.Haydar, "bankrupt" when rise => Who.Riza, "sold" or "short" => Who.Baron, _ => Who.Necmi }, out var tex)) f.style.backgroundImage = tex; Tx(t, "end-title", p); Tx(l, "end-line", p);
            var n = El("paper-nums", p); void Num(string a, string v) { var e = El("paper-num", n); Tx(a, "paper-small", e); Tx(v, "paper-big", e); } Num("Kasa", Economy.Money(S.d.cash)); if (rise) Num("Dayandığın gece", S.d.night.ToString()); else Num("Hileden gelen", Economy.Money(S.d.cheat)); Num(rise ? "İtibar" : "Güven", "%" + Mathf.RoundToInt(S.d.trust)); var r = El("end-row", p); r.Add(Hud.Btn(Ico.Undo, "Yeniden oyna", () => S.NewGame(S.d.mode), null, "on")); r.Add(Hud.Btn(Ico.Door, "Ana menü", S.ToTitle)); Sfx.Play(won ? "win" : "no");
        }

        // ---------- portreler ----------
        /// Konuşma kartındaki yüzler oyundaki karakter modelinin kendisidir.
        IEnumerator Portraits()
        {
            yield return null; const int N = 256; var at = new Vector3(60, -300, 0); var g = new GameObject("PortraitCam"); g.transform.SetParent(transform); var cam = g.AddComponent<Camera>(); cam.enabled = false; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.nearClipPlane = .1f; cam.farClipPlane = 20; cam.allowHDR = false; var rt = new RenderTexture(N, N, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; cam.targetTexture = rt;
            foreach (Who w in Enum.GetValues(typeof(Who)))
            {
                var o = new GameObject("Portrait"); o.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 180, 0)); var body = o.AddComponent<PersonBody>(); body.Init(Look.Of(w)); body.enabled = false; cam.backgroundColor = w switch { Who.Necmi => new Color(.2f, .42f, .33f), Who.Baron => new Color(.5f, .16f, .2f), Who.Inspector => new Color(.35f, .47f, .58f), Who.Rich => new Color(.72f, .55f, .28f), Who.Haydar => new Color(.3f, .4f, .55f), Who.Riza => new Color(.44f, .33f, .25f), Who.Hasan => new Color(.62f, .5f, .33f), Who.Harac => new Color(.33f, .34f, .4f), _ => new Color(.38f, .5f, .5f) };
                bool hat = w == Who.Baron, cap = w is Who.Necmi or Who.Hasan or Who.Haydar; var rot = Quaternion.Euler(6, w is Who.Baron or Who.Rich ? 22 : -22, 0); cam.orthographicSize = hat ? .5f : cap ? .4f : .37f; g.transform.SetPositionAndRotation(at + Vector3.up * (hat ? 1.08f : cap ? .99f : .95f) - rot * Vector3.forward * 6, rot); cam.Render();
                var t = new Texture2D(N, N, TextureFormat.RGB24, false); var old = RenderTexture.active; RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, N, N), 0, 0); t.Apply(); RenderTexture.active = old; faces[w] = t; if (cur != null && cur.who == w) face.style.backgroundImage = t; Destroy(o); yield return null;
            }
            cam.targetTexture = null; rt.Release(); Destroy(g);
        }
    }
}
