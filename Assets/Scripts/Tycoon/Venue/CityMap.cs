using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Bir mekânı almanın şartları. Order: sıra atlanamaz.
    public enum Need { Order, Goals, Reputation, Cash }

    /// Tek şart: dolu mu, şu an ne durumda, eksikse ne eksik.
    public class BuyTerm
    {
        public Need need;
        public bool done;
        /// "20 / 45"
        public string now;
        /// "25 more needed". Şart doluysa null.
        public string missing;
        /// 0-1, çubuk için.
        public float progress;
    }

    /// CanBuy'ın cevabı.
    public class BuyCheck
    {
        /// Mekân zaten alınmış (şimdiki ya da eski mekân).
        public bool owned;
        /// Demoda bu mekân satılmaz, şartları yine görünür.
        public bool demo;
        public readonly List<BuyTerm> terms = new();
        bool Ready => !owned && terms.TrueForAll(t => t.done);
        public bool Ok => Ready && !demo;
        /// Demo burada biter: şartlar doldu ama mekân tam oyunda.
        public bool DemoEnds => Ready && demo;
        /// Bu mekân o şartı istemiyorsa null.
        public BuyTerm this[Need n] => terms.Find(t => t.need == n);
    }

    /// Şehir haritası: mekânlar buradan alınır, rakipler burada görünür. Gündüz sol menüden açılır.
    public class CityMap : GameSystem
    {
        // ---------- kurallar ----------
        int Tier => G.Venue?.tier ?? 0;

        public override void NewGame() => moodPreview = 0;
        public override void Loaded() => moodPreview = 0;

        /// Bu mekân şimdi alınabilir mi? Alınamıyorsa hangi şart eksik?
        public BuyCheck CanBuy(VenueDef v)
        {
            var c = new BuyCheck { owned = v.tier <= Tier, demo = Demo.Locks(v.tier) };
            if (c.owned) return c;

            if (v.tier > Tier + 1)
                c.terms.Add(new BuyTerm { need = Need.Order, missing = $"Buy the {VenueDefs.Of(v.tier - 1).name.ToLowerInvariant()} first" });

            if (v.goals.Length > 0)
            {
                int done = 0;
                foreach (var g in v.goals) if (GoalDone(g.key)) done++;
                int left = v.goals.Length - done;
                c.terms.Add(new BuyTerm { need = Need.Goals, done = left == 0, now = $"{done} / {v.goals.Length}", missing = left == 0 ? null : left == 1 ? "1 goal left" : $"{left} goals left", progress = (float)done / v.goals.Length });
            }

            if (v.reputation > 0)
            {
                int rep = Mathf.FloorToInt(G.Get(Stat.Reputation) + .5f); // üst çubukta yazan sayı
                c.terms.Add(new BuyTerm { need = Need.Reputation, done = rep >= v.reputation, now = $"{rep} / {v.reputation}", missing = rep >= v.reputation ? null : $"{v.reputation - rep} more needed", progress = Mathf.Clamp01((float)rep / v.reputation) });
            }

            c.terms.Add(new BuyTerm { need = Need.Cash, done = G.Cash >= v.price, now = $"{Lang.Money(G.Cash)} / {Lang.Money(v.price)}", missing = G.Cash >= v.price ? null : $"{Lang.Money(v.price - G.Cash)} short", progress = Mathf.Clamp01((float)G.Cash / v.price) });
            return c;
        }

        /// Hedefleri Goals bilir. O yoksa (testte) hiçbir hedef bitmiş sayılmaz.
        public bool GoalDone(string goal)
        {
            foreach (var s in G.Systems) if (s is IVenueGoals g && g.IsDone(goal)) return true;
            return false;
        }

        /// Bütün şartlar doluysa öder ve içine girer. Değilse hiçbir şey değişmez. with: eski mekândan gelecek personel, seçilmeyen orada kalır.
        public bool Buy(VenueDef v, IEnumerable<Worker> with = null)
        {
            if (G.Phase != Phase.Map || !CanBuy(v).Ok || G.Cash < MoveNumbers.CostOf(G, v)) return false;
            G.Find<Staff>()?.Bring(with);
            return G.MoveIn(v.Make(), v.price);
        }

        /// Haritadaki rakipler. Rakip sistemi (#327) varsa ondan, yoksa yer tutucudan.
        public IReadOnlyList<RivalInfo> Rivals
        {
            get
            {
                foreach (var s in G.Systems) if (s is IRivalSource r) return r.Rivals;
                return RivalInfo.Waiting;
            }
        }

        // ---------- ruh hâli ----------
        /// Dev menüsünden ışığı denemek için: 0 gerçek, 1 iyi gece, 2 kötü gece, 3 zayıf rakip. Kayda girmez.
        public void SetMoodPreview(int mode) { moodPreview = Mathf.Clamp(mode, 0, 3); Refresh(); }

        /// Altı binanın ışığı (1 parlak, -1 sönük). Bizim mekân ve üç rakip gerçek sayılardan; önizleme varsa ondan.
        public Dictionary<CityDrawing.Place, float> Moods()
        {
            var moods = new Dictionary<CityDrawing.Place, float>();
            foreach (CityDrawing.Place at in Enum.GetValues(typeof(CityDrawing.Place))) moods[at] = 0f;

            District home = Tier > 0 ? VenueDefs.Of(Tier).district : District.Harbor;
            CityDrawing.Place ours = Tier > 0 ? VenueDefs.Of(Tier).place : CityDrawing.Place.BackRoom;
            if (Tier > 0)
            {
                float nightScore = G.Report != null ? Mathf.Clamp(G.Report.Profit / (float)Necmi.GoodNight(Tier), -1f, 1f) : 0f;
                moods[VenueDefs.Of(Tier).place] = CityDrawing.LightOf(VenueDefs.Of(Tier).place, G.Get(Stat.Reputation), nightScore);
            }

            if (G.Find<Rivals>() is { } rv)
            {
                foreach (District d in Enum.GetValues(typeof(District)))
                {
                    var state = rv.Of(d);
                    if (state == null) continue;
                    float nightScore = 0f;
                    if (state.days != null && state.days.Count >= 2)
                    {
                        float avg = (float)state.days.Average();
                        if (avg > 1f) nightScore = Mathf.Clamp((state.days[^1] - avg) / (avg * .35f), -1f, 1f);
                    }
                    moods[VenueDefs.RivalPlace(d)] = CityDrawing.LightOf(VenueDefs.RivalPlace(d), state.reputation, nightScore);
                }
            }
            else
            {
                foreach (var r in Rivals) moods[VenueDefs.RivalPlace(r.district)] = CityDrawing.LightOf(VenueDefs.RivalPlace(r.district), r.reputation, 0f);
            }

            if (moodPreview == 1) moods[ours] = 1f;
            else if (moodPreview == 2) moods[ours] = -1f;
            else if (moodPreview == 3) moods[VenueDefs.RivalPlace(home)] = -1f;
            return moods;
        }

        /// Haritanın altındaki tek satır: mahalle bu gece ne konuşuyor?
        public string MoodLine()
        {
            District home = Tier > 0 ? VenueDefs.Of(Tier).district : District.Harbor;
            string district = home.ToString();
            string homeRival = Rivals.FirstOrDefault(r => r.district == home).name;
            if (string.IsNullOrEmpty(homeRival)) homeRival = Array.Find(RivalInfo.Waiting, r => r.district == home).name;
            if (moodPreview == 1) return $"{district} talks about your roulette.";
            if (moodPreview == 2) return $"{district} remembers a rough night.";
            if (moodPreview == 3) return $"{homeRival} looks dim tonight.";
            if (Tier == 0) return "";
            if (G.Report is not { } report) return $"{district} waits for your first night.";
            var moods = Moods();
            string topGame = TopGame(report);
            int profit = report.Profit;
            if (profit >= Necmi.GoodNight(Tier))
                return topGame != null ? $"{district} talks about your {topGame}." : $"Lights burn late over {district}.";
            District? weak = WeakRival(moods, home);
            if (weak is { } w)
            {
                string rName = Rivals.FirstOrDefault(r => r.district == w).name;
                if (string.IsNullOrEmpty(rName)) rName = Array.Find(RivalInfo.Waiting, r => r.district == w).name;
                return $"{rName} looks dim tonight.";
            }
            if (profit < 0) return $"{district} remembers a rough night.";
            return topGame != null ? $"Word spreads about your {topGame}." : $"A quiet night across {district}.";
        }

        /// Raporun en çok kazandıran oyunu; oyun değilse null.
        static string TopGame(NightReport r)
        {
            ReportLine top = null;
            foreach (var l in r.lines)
            {
                if (l.day || l.stat != Stat.Cash || l.amount <= 0 || !HouseEdge.Games.Any(g => g.name == l.why)) continue;
                if (top == null || l.amount > top.amount) top = l;
            }
            return top == null ? null : top.why == "Hi-Lo" ? "Hi-Lo" : top.why.ToLowerInvariant();
        }

        /// Işığı en sönük rakip (-0.35 ve altı); eşitlikte kendi mahallemiz önce gelir.
        static District? WeakRival(Dictionary<CityDrawing.Place, float> moods, District home)
        {
            District? weak = null;
            float low = -.35f;
            foreach (District d in Enum.GetValues(typeof(District)))
            {
                float m = moods[VenueDefs.RivalPlace(d)];
                if (m > low) continue;
                if (weak == null || m < low || (m == low && d == home)) { weak = d; low = m; }
            }
            return weak;
        }

        // ---------- ekran ----------
        /// Sol menüdeki düğmenin adı: ilk gece açılana kadar yalnız o açık kalır (GuideView).
        public const string ButtonName = "City map";
        VisualElement view, stage, card, stats, pins;
        public VisualElement Card => card;
        Layer ground, ring, city;
        CityDrawing.Place selected;
        Label moodLabel;
        int moodPreview; // 0 gerçek, 1 iyi gece, 2 kötü gece, 3 zayıf rakip (kayda girmez)

        public override void BuildUI(TycoonHud hud)
        {
            hud.MenuButton(Ico.Map, ButtonName, () => { if (Open()) return; Sfx.Play("no"); Hud.I.Toast("Answer the card first"); });
            G.Changed += (_, _, _) => Refresh();
            if (G.Find<Goals>() is { } goals) goals.Reached += _ => Refresh();
            if (G.Find<OldVenues>() is { } old) old.Changed += Refresh;
        }

        /// Gündüzden haritaya geçer. Açık bir olay kartı varken geçilmez: kart cevapsız kalmasın, arkada tuşlarla seçilmesin.
        public bool Open()
        {
            if (G.Phase != Phase.Day || G.Find<Events>()?.Card != null) return false;
            G.OpenMap();
            return true;
        }

        public override bool DrawPage(Phase phase, VisualElement page)
        {
            if (phase != Phase.Map) return false;
            var next = VenueDefs.Of(Tier + 1) ?? VenueDefs.Of(Tier);
            selected = next.place;

            view = TycoonHud.Box("map", page, true);
            view.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/CityMap"));
            stage = TycoonHud.Box("map-stage", view);
            stage.Add(ground = new Layer((p, seen) => CityDrawing.Ground(p, seen)));
            stage.Add(ring = new Layer((p, _) => CityDrawing.Ring(p, selected, RingColor())));
            stage.Add(city = new Layer((p, seen) => CityDrawing.Buildings(p, seen, Moods())));
            foreach (District d in Enum.GetValues(typeof(District))) stage.Add(Word(d.ToString().ToUpperInvariant(), "map-district", d.ToString().ToLowerInvariant()));
            pins = TycoonHud.Box("map-pins", stage);
            view.RegisterCallback<GeometryChangedEvent>(e => Fit(e.newRect.size));

            var top = TycoonHud.Box("map-top", view);
            var head = TycoonHud.Box("panel map-head", top);
            head.Add(new Glyph(Glyph.Kind.Map, 34));
            var words = TycoonHud.Box("map-words", head);
            words.Add(Hud.Text("City map", "map-title"));
            words.Add(Hud.Text(Tier == 0 ? "Buy the back room to begin." : "Click a building to read about it.", "map-hint"));
            stats = TycoonHud.Box("panel map-stats", top);
            if (Tier > 0) view.Add(Hud.Btn(Ico.Undo, "Back to my place", G.CloseMap, null, "map-back"));

            var room = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            TycoonHud.Box("panel map-card", view, true).Add(room); // alçak ekranda kart taşmaz, içi kayar
            card = room.contentContainer;
            moodLabel = Hud.Text("", "map-name");
            moodLabel.pickingMode = PickingMode.Ignore;
            moodLabel.style.position = Position.Absolute;
            moodLabel.style.left = 24;
            moodLabel.style.right = 460;
            moodLabel.style.bottom = 22;
            moodLabel.style.unityTextAlign = TextAnchor.MiddleCenter;
            moodLabel.style.color = new Color(.96f, .97f, .98f, 1f);
            moodLabel.style.textShadow = new TextShadow { offset = new Vector2(0, 2), blurRadius = 6, color = new Color(.04f, .07f, .11f, .92f) };
            view.Add(moodLabel);
            Refresh();
            return true;
        }

        /// Haritanın ortası kartın solunda kalan boşluğun ortasına gelir. Resim ekrandan büyüktür, kenarda boşluk kalmaz.
        void Fit(Vector2 size)
        {
            const float cardRoom = 460;
            float x = (size.x - cardRoom) / 2 - (CityDrawing.Width - cardRoom) / 2, y = Mathf.Max((size.y - CityDrawing.Height) / 2, -40); // alçak ekranda tabelalar üst çubuğa değmesin
            stage.style.left = x;
            stage.style.top = y;
            var seen = new Rect(-x, -y, size.x, size.y);
            foreach (var l in new[] { ground, ring, city }) l.See(seen);
        }

        Color RingColor()
        {
            var v = Array.Find(VenueDefs.All, d => d.place == selected);
            return v == null ? new Color(.64f, .23f, .29f) : v.tier == Tier ? new Color(.18f, .26f, .34f) : CanBuy(v).Ok ? new Color(.18f, .62f, .36f) : new Color(.55f, .62f, .69f);
        }

        /// Kartı, tabelaları ve üstteki sayıları yeniler. Harita kapalıysa bir şey yapmaz.
        void Refresh()
        {
            if (view == null || G.Phase != Phase.Map) return;
            Stats();
            Pins();
            ring?.MarkDirtyRepaint();
            city?.MarkDirtyRepaint();
            UpdateMoodLabel();
            card.Clear();
            var v = Array.Find(VenueDefs.All, d => d.place == selected);
            if (v != null) VenueCard(v);
            else foreach (var r in Rivals) if (VenueDefs.RivalPlace(r.district) == selected) RivalCard(r);
        }

        void UpdateMoodLabel()
        {
            if (moodLabel == null) return;
            string line = MoodLine();
            moodLabel.text = line;
            moodLabel.style.display = string.IsNullOrEmpty(line) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        /// F1 menüsü: harita ışığını gerçek/iyi/kötü/zayıf rakip olarak dener.
        public override void Dev(DevMenu m)
        {
            m.Row("Map mood", () => moodPreview switch { 1 => "Good night", 2 => "Bad night", 3 => "Weak rival", _ => "Real" },
                ("Real", () => SetMoodPreview(0)),
                ("Good", () => SetMoodPreview(1)),
                ("Bad", () => SetMoodPreview(2)),
                ("Rival", () => SetMoodPreview(3)));
        }

        /// Haritada bir binayı seçer, sağdaki kart ona döner.
        public void Select(CityDrawing.Place at)
        {
            Sfx.Play("click");
            selected = at;
            Refresh();
        }

        void Stats()
        {
            stats.Clear();
            void Cell(string name, string value, float meter = -1)
            {
                var s = TycoonHud.Box("map-stat", stats);
                s.Add(Hud.Text(name, "map-small"));
                s.Add(Hud.Text(value, "map-number"));
                if (meter >= 0) Meter(s, meter, "gold");
            }
            Cell("NIGHT", G.PastTheEnd ? $"{G.Night}" : $"{G.Night} / {Tuning.Nights}");
            Cell("CASH", Lang.Money(G.Cash));
            Cell("REPUTATION", G.Get(Stat.Reputation).ToString("0"), G.Get(Stat.Reputation) / 100);
        }

        static void Meter(VisualElement parent, float part, string cls) => TycoonHud.Box("meter-fill " + cls, TycoonHud.Box("meter", parent)).style.width = Length.Percent(part * 100);

        /// Hud.Text tek sınıf alır; burada duruma göre ikinci bir sınıf gerekiyor.
        static Label Word(string text, string cls, string state)
        {
            var l = Hud.Text(text, cls);
            l.AddToClassList(state);
            return l;
        }

        // ---------- tabelalar ----------
        void Pins()
        {
            pins.Clear();
            foreach (var v in VenueDefs.All)
            {
                var (cls, icon, state) = State(v);
                Pin(v.place, cls, new Icon(icon, 24), v.tier == Tier ? G.Venue.Shown : v.name, state);
            }
            foreach (var r in Rivals)
            {
                var (cls, icon, state) = State(r);
                Pin(VenueDefs.RivalPlace(r.district), cls, icon is { } i ? new Icon(i, 24) : new Glyph(Glyph.Kind.Flag, 22), r.name, state);
            }
        }

        /// Rakibin tabelası: satılıksa yeşil, binası bizimse eski mekânlar gibi (#848).
        (string cls, Ico? icon, string text) State(RivalInfo r) =>
            r.gone ? ("past", Ico.Out, G.Find<OldVenues>()?.Bought(r.district) is { } v ? OldVenues.StateOf(v) : "Closed") :
            r.sale ? ("sale", Ico.Coin, "For sale, " + Lang.Money(OldVenues.PriceOf(r.district))) : ("rival", null, "Rival");

        /// Mekânın durumu: renk sınıfı, simge ve kısa yazı.
        (string cls, Ico icon, string text) State(VenueDef v) =>
            v.tier == Tier ? ("mine", Ico.Door, "Your place") :
            v.tier < Tier ? ("past", Ico.Out, G.Find<OldVenues>()?.Status(v.tier) ?? "You moved out") :
            CanBuy(v).Ok ? ("sale", Ico.Coin, "For sale, " + Lang.Money(v.price)) : Demo.Locks(v.tier) ? ("locked", Ico.Lock, "Full game") : ("locked", Ico.Lock, "Locked, " + Lang.Money(v.price));

        void Pin(CityDrawing.Place at, string cls, VisualElement icon, string name, string state)
        {
            var pin = TycoonHud.Box("map-pin " + cls + (at == selected ? " on" : ""), pins, true);
            var pos = CityDrawing.Top(at);
            pin.style.left = pos.x;
            pin.style.top = pos.y;
            TycoonHud.Box("map-tail", pin);
            var sign = TycoonHud.Box("map-sign", pin);
            sign.Add(icon);
            var words = TycoonHud.Box("map-words", sign);
            words.Add(Hud.Text(name, "map-name"));
            words.Add(Hud.Text(state, "map-state"));
            pin.RegisterCallback<ClickEvent>(_ => Select(at));
        }

        // ---------- sağdaki kart ----------
        void Head(string district, string name, string cls, string state)
        {
            var row = TycoonHud.Box("map-row", card);
            row.Add(Hud.Text(district, "map-small"));
            row.Add(Word(state, "map-tag", cls));
            card.Add(Hud.Text(name, "map-big"));
        }

        VisualElement Row(string name, string value)
        {
            var row = TycoonHud.Box("map-row line", card);
            row.Add(Hud.Text(name, "map-key"));
            row.Add(Hud.Text(value, "map-value"));
            return row;
        }

        void VenueCard(VenueDef v)
        {
            var (cls, _, state) = State(v);
            Head(v.district.ToString().ToUpperInvariant(), v.tier == Tier ? G.Venue.Shown : v.name, cls, cls switch { "mine" => "Your place", "past" => state, "sale" => "For sale", _ => Demo.Locks(v.tier) ? "Full game" : "Locked" });
            if (cls == "past" && G.Find<OldVenues>() is { } old && OldVenuesView.Card(old, G, card, v.tier)) return;
            if (v.tier == Tier) // kendi yerin: tanıtım ve satış bilgisi yok (#895)
            {
                Row("Rent", RentText(v));
                Row("Rooms", v.RoomsText);
                OnlyHere(v);
                card.Add(Hud.Btn(Ico.Door, "Go inside", G.CloseMap, null, "on map-go"));
                return;
            }
            card.Add(Hud.Text(v.about + " " + VenueDefs.About(v.district), "map-say"));
            Row("Price", Lang.Money(v.price));
            if (v.tier > Tier) Row("Rent", RentText(v));
            Row("Rooms", v.RoomsText);
            if (Moving.PastOf(v.tier) is { } past) Row("Left there", $"{Count(past.hall.items.Count, "item", "items")}, {Count(past.people.Count, "person", "people")}");

            card.Add(Hud.Text(v.tier < Tier ? "Opened here" : "Opens", "map-group"));
            var chips = TycoonHud.Box("map-chips", card);
            foreach (var g in v.games) if (System.Array.IndexOf(v.only, g) < 0) chips.Add(Hud.Text(HouseEdge.Of(g).name, "map-chip"));
            foreach (var x in v.extras) chips.Add(Hud.Text(x, "map-chip"));
            OnlyHere(v);

            var check = CanBuy(v);
            if (check.owned) return;
            if (check.Ok)
            {
                if (Tier == 0)
                {
                    string buyText = $"Buy for {Lang.Money(v.price)}";
                    VisualElement btn = null;
                    Action act = () =>
                    {
                        if (!btn.ClassListContains("ask"))
                        {
                            btn.AddToClassList("ask");
                            btn.Q<Label>().text = $"Sure? {buyText}";
                            return;
                        }
                        Buy(v);
                    };
                    btn = Hud.Btn(Ico.Door, buyText, act, null, "map-go map-buy");
                    btn.userData = act;
                    card.Add(btn);
                }
                else
                {
                    card.Add(Hud.Btn(Ico.Door, $"Buy for {Lang.Money(v.price)}", () => MoveView.Open(view, this, v), null, "map-go map-buy"));
                    card.Add(Hud.Text(MoveNumbers.BribeLine(G, v), "map-say" + (MoveNumbers.BribeShort(G, v) ? " map-warn" : "")));
                }
                return;
            }

            if (check.DemoEnds)
            {
                var end = TycoonHud.Box("map-term map-demo", card);
                end.Add(Hud.Text(Demo.EndTitle, "map-demo-title"));
                end.Add(Hud.Text(Demo.EndText, "map-say"));
                if (Demo.StoreUrl.Length > 0) end.Add(Hud.Btn(Ico.Next, "Get the full game", () => Application.OpenURL(Demo.StoreUrl), null, "map-go map-buy"));
                return;
            }

            card.Add(Hud.Text("What you need", "map-group"));
            foreach (var t in check.terms) Term(v, t);
        }

        /// Başka mekânda satılmayan oyunlar (#1009).
        void OnlyHere(VenueDef v)
        {
            if (v.only.Length == 0) return;
            card.Add(Hud.Text("Only here", "map-group"));
            var chips = TycoonHud.Box("map-chips", card);
            foreach (var g in v.only) if (HouseEdge.Of(g) is { } game) chips.Add(Hud.Text(game.name, "map-chip"));
        }

        /// Mekânın kendi gecelik kirası; odalarınki üstüne biner.
        public static int BaseRent(VenueDef v) => Mathf.RoundToInt(CostNumbers.Rent[Mathf.Clamp(v.tier, 1, 3) - 1] * Difficulty.Now.rent);

        /// Oturulan mekânda bu gece gerçekten ödenecek kira: odalar, ev sahibinin zammı ve muhasebecinin indirimi içinde.
        string RentText(VenueDef v) =>
            v.tier != Tier || G.Find<Costs>() is not { } costs ? $"{Lang.Money(BaseRent(v))} a night" :
            G.Value(Building.RentTimes) == 0 ? "$0, building owned" : $"{Lang.Money(costs.RentDue)} a night";

        static string Count(int n, string one, string many) => $"{n} {(n == 1 ? one : many)}";

        void Term(VenueDef v, BuyTerm t)
        {
            var box = TycoonHud.Box("map-term" + (t.done ? " done" : ""), card);
            var row = TycoonHud.Box("map-row", box);
            var left = TycoonHud.Box("map-left", row);
            left.Add(new Icon(t.done ? Ico.Check : Ico.Lock, 20));
            if (t.need == Need.Order) { left.Add(Word(t.missing, "map-term-name", "missing")); return; }
            left.Add(Hud.Text(t.need.ToString(), "map-term-name"));
            row.Add(Hud.Text(t.now, "map-term-now"));
            Meter(box, t.progress, t.done ? "good" : "gold");
            if (t.need == Need.Goals)
                foreach (var g in v.goals)
                {
                    bool done = GoalDone(g.key);
                    var line = TycoonHud.Box("map-goal" + (done ? " done" : ""), box);
                    line.Add(new Icon(done ? Ico.Check : Ico.Next, 14));
                    line.Add(Hud.Text(g.text, "map-goal-text"));
                }
            box.Add(Word(t.done ? "Done" : t.missing, "map-term-say", t.done ? "ok" : "missing"));
        }

        void RivalCard(RivalInfo r)
        {
            var (cls, _, state) = State(r);
            Head(r.district.ToString().ToUpperInvariant(), r.name, cls, r.sale ? "For sale" : state);
            if ((r.sale || r.gone) && G.Find<OldVenues>() is { } old && OldVenuesView.RivalBuilding(old, G, card, r.district)) return;
            card.Add(Hud.Text("They want the same guests as you.", "map-say"));
            var row = Row("Reputation", r.reputation.ToString("0"));
            row.AddToClassList("tight");
            Meter(card, Mathf.Clamp01(r.reputation / 100), "gold");
            Row("Guests a night", r.guests.ToString());
            Row("Earned this week", Lang.Money(r.week));
        }

        // ---------- çizim öğeleri ----------
        /// Haritanın bir katı. Yalnız kendisi değişince yeniden çizilir.
        class Layer : VisualElement
        {
            Rect seen = new(0, 0, CityDrawing.Width, CityDrawing.Height);
            public Layer(Action<Painter2D, Rect> draw)
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("map-layer");
                generateVisualContent += c => draw(c.painter2D, seen);
            }
            public void See(Rect r) { if (r == seen) return; seen = r; MarkDirtyRepaint(); }
        }

        /// Icon.cs'te olmayan iki simge: katlı harita ve bayrak.
        class Glyph : VisualElement
        {
            public enum Kind { Map, Flag }

            public Glyph(Kind kind, float size)
            {
                pickingMode = PickingMode.Ignore;
                style.width = style.height = size;
                style.flexShrink = 0;
                generateVisualContent += c =>
                {
                    var p = c.painter2D;
                    float s = contentRect.width / 24;
                    p.strokeColor = p.fillColor = resolvedStyle.color;
                    p.lineWidth = 2.3f * s;
                    p.lineCap = LineCap.Round;
                    p.lineJoin = LineJoin.Round;
                    void Path(params float[] a)
                    {
                        p.BeginPath();
                        p.MoveTo(new Vector2(a[0], a[1]) * s);
                        for (int i = 2; i < a.Length; i += 2) p.LineTo(new Vector2(a[i], a[i + 1]) * s);
                    }
                    if (kind == Kind.Map)
                    {
                        Path(3, 6, 9, 3.5f, 15, 6, 21, 3.5f, 21, 18, 15, 20.5f, 9, 18, 3, 20.5f, 3, 6); p.Stroke();
                        Path(9, 3.5f, 9, 18); p.Stroke();
                        Path(15, 6, 15, 20.5f); p.Stroke();
                    }
                    else
                    {
                        Path(5.5f, 3, 5.5f, 21.5f); p.Stroke();
                        Path(6, 3.5f, 20, 8.3f, 6, 13.5f); p.ClosePath(); p.Fill();
                    }
                };
            }
        }
    }
}
