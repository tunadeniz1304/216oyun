using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Ev avantajı ayarı. Gündüz seçili masanın panelinde kural ya da geri ödeme seçilir; gece masaya tıklayınca o masanın durumu görünür.
    public class EdgePanel : GameSystem
    {
        TycoonHud hud; VisualElement card; int shown;
        internal int Shown => shown;

        /// Küçük pay iki basamakla yazılır: bakaranın %1,15'i 1.2 görünmesin (#970).
        public static string Percent(float edge) => (edge * 100).ToString(edge < .02f ? "0.##" : "0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
        /// Bu masaya oturabilenler. VIP masasında zengin kumarbazlar, kumarhanede bir de balinalar oturur. Hileci ve sivil polis kendini ele vermez.
        static List<GuestRow> Players(int tier, bool vip) => NightNumbers.Types.Where(t => vip ? t.kind == GuestType.Gambler || t.kind == GuestType.Whale && (tier == WhaleNumbers.Tier || tier == WhaleNumbers.ClubTier && Game.I?.Find<Whales>()?.Comes == true) : (NightNumbers.Share(t, tier) > 0 || t.kind == GuestType.NightShift && tier >= NightNumbers.LateTier) && t.kind is not (GuestType.Cheat or GuestType.Undercover)).ToList();
        static string Name(GuestRow t, bool vip) => vip && t.kind == GuestType.Gambler ? "VIPs" : t.name.ToLowerInvariant();
        /// "a", "a and b", "a, b and c"
        static string And(List<string> who) => who.Count < 2 ? string.Concat(who) : string.Join(", ", who.Take(who.Count - 1)) + " and " + who[^1];
        /// Bu hissedilen payı (HouseEdge.Felt) fazla bulan müşteriler, tek cümle.
        public static string WhoMinds(float felt, int tier, bool vip = false)
        {
            var come = Players(tier, vip); var no = come.Where(t => t.Minds(felt)).Select(t => Name(t, vip)).ToList(); int all = come.Count;
            return no.Count == 0 ? "Everyone is fine with this" : no.Count == all ? "Too much for everyone" : "Too much for " + And(no);
        }

        /// Bu oyunu sevenler. Kimse yoksa null (#641).
        public static string WhoLikes(string type, int tier, bool vip = false) => Players(tier, vip).Where(t => t.Likes(type)).Select(t => Name(t, vip)).ToList() is { Count: > 0 } who ? "Guests who like this: " + And(who) : null;

        /// Panelin son satırı: kasaya ne kalır, müşteri ne hisseder, kim fazla bulur. Sert kural müşteriye payından pahalı gelir (HouseEdge.Felt).
        public static string Say(ItemData d, int tier, bool vip = false)
        {
            float edge = HouseEdge.Edge(d), felt = HouseEdge.Felt(d.type, edge); string keeps = Percent(edge), feel = Percent(felt);
            return $"House keeps {keeps}{(feel == keeps ? "" : $", guests feel {feel}")}. {WhoMinds(felt, tier, vip)}{(edge > 0 ? "" : ", but it earns nothing")}.";
        }

        /// Haksız oyun sınırı, kural seçilirken yazar (#1166). Sınır bütün masaların ortalamasınadır; 1. mekânda cezası yoktur.
        public static string Unfair(ItemData d, int tier) => tier < 2 || HouseEdge.Edge(d) <= PoliceNumbers.UnfairFrom + .0001f ? null :
            $"If your games keep over {Percent(PoliceNumbers.UnfairFrom)} on average, heat rises and reputation falls.";

        /// Müşterinin hissettiği pay neden daha yüksek? Yalnız iki sayı farklıysa ipucu olarak çıkar (#731).
        public const string WhyFelt = "Harsh rules upset guests more than the real edge.";
        static void Explain(Label l, bool on) { if (!on) return; l.tooltip = WhyFelt; l.pickingMode = PickingMode.Position; }

        // ---------- gündüz ----------
        public override void ItemPanel(ItemData d, VisualElement panel)
        {
            var game = HouseEdge.Of(d.type); if (game == null) return; var box = TycoonHud.Box("edge", panel); box.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/EdgePanel")); Draw(box, game, d);
        }
        void Draw(VisualElement box, HouseEdge.GameInfo game, ItemData d)
        {
            box.Clear();
            if (G.Find<ClubTable>() is { } club && club.Holds(d)) { box.Add(Hud.Text(LeaseText(club), "edge-say")); return; } // kural kulübün (#938)
            void Set(System.Action<ItemData> change) { BuildController.I.Edit(change, "rule"); if (box.panel != null) Draw(box, game, BuildController.I.Current ?? d); }
            if (game.machine)
            {
                int now = HouseEdge.PayoutOf(d); box.Add(Hud.Text("Payout", "group")); var row = TycoonHud.Box("edge-step", box);
                row.Add(Hud.Btn(null, "−", () => Set(x => HouseEdge.SetPayout(x, now - 1)), null, "step")); row.Add(Hud.Text(now + "%", "edge-value")); row.Add(Hud.Btn(null, "+", () => Set(x => HouseEdge.SetPayout(x, now + 1)), null, "step"));
            }
            else if (game.rules.Length > 1) // tek kurallı oyunun ayarı yoktur, payı alttaki cümlede yazar
            {
                box.Add(Hud.Text("House rule", "group")); int on = HouseEdge.RuleOf(d);
                for (int i = 0; i < game.rules.Length; i++) { int k = i; var o = TycoonHud.Box("opt edge-rule" + (i == on ? " on" : ""), box, true); o.Add(Hud.Text(game.rules[i].name, "edge-name")); o.Add(Hud.Text(Percent(game.rules[i].edge), "edge-name")); o.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); Set(x => HouseEdge.SetRule(x, k)); }); }
            }
            int tier = G.Venue?.tier ?? 1; bool vip = VipRoom.Holds(d); var say = Hud.Text(Say(d, tier, vip), "edge-say"); float edge = HouseEdge.Edge(d); Explain(say, Percent(HouseEdge.Felt(d.type, edge)) != Percent(edge)); box.Add(say); if (WhoLikes(d.type, tier, vip) is { } who) box.Add(Hud.Text(who, "edge-say"));
            if (Unfair(d, tier) is { } unfair) box.Add(Hud.Text(unfair, "edge-say"));
            if (d.id != 0 && G.Venue?.hall is { } hall && DoorView.Say(hall, d) is { } spot) box.Add(Hud.Text(spot, "edge-say")); // #934
            for (var e = box.parent; e != null; e = e.parent) if (e.ClassListContains("he-item")) { ItemCard.Compact(box); break; } // kartta yerinde yeniden çizildi (#830)
        }

        /// Kiradaki masanın panelinde kural düğmeleri yerine yazan.
        public static string LeaseText(ClubTable club) => $"{ClubTable.Leased} for {(club.NightsLeft == 1 ? "one more night" : club.NightsLeft + " more nights")}. Their rules, their dealer.";

        static string Signed(int take) => (take > 0 ? "+" : "") + Lang.Money(take);
        /// Geçmiş satırları: gece kartında ve eşya kartının başlık altındaki kazanç bloğunda (#830, #904).
        public static void History(VisualElement box, int id)
        {
            void Line(string name, string value) { var row = TycoonHud.Box("edge-line edge-history", box); row.Add(Hud.Text(name, "edge-key")); row.Add(Hud.Text(value, "edge-key")); }
            var book = Game.I?.Find<TableBook>()?.Of(id);
            if (book == null || book.nights.Count == 0) { box.Add(Hud.Text("No nights played yet.", "edge-say")); return; }
            var last = book.nights.Last();
            int count = book.nights.Count;
            Line("Last night", Signed(last.take));
            if (count > 1) Line($"Last {count} nights", Signed(book.Total));
            Line("Seats taken", last.occupancy + "%");
            string why = !string.IsNullOrEmpty(last.closed) ? last.closed + "." :
                last.occupancy >= 85 ? "Often full. Add a table." :
                last.occupancy < 25 ? "Few guests chose it." :
                last.take < 0 ? "Lucky guests won here." : null;
            if (why != null) box.Add(Hud.Text(why, "edge-say"));
        }

        // ---------- gece ----------
        public override void Dev(DevMenu m) => m.Button("Give back the rule raise", () => G.Find<NightShift>()?.Sim?.GiveBackRaise());

        public string RaiseText(GameTable t, out bool available) => Raise(t, false, out available);
        public string TryRaise(GameTable t) => Raise(t, true, out _);

        string Raise(GameTable t, bool apply, out bool available)
        {
            available = false;
            var sim = G.Find<NightShift>()?.Sim;
            if (G.Phase != Phase.Night || sim == null) return "Only at night";
            if (sim.RuleRaised) return "Used tonight";
            if (G.Skipping) return "Skipping the night";
            if (G.Clock >= Tuning.NightLength || G.Find<SecretExit>()?.Running == true) return "Doors are closing";
            if (G.Find<Police>()?.Raiding == true) return "The police are here";
            if (G.Find<Events>()?.Card != null) return "Answer the card first";
            if (G.LightsOff) return "Turn on the lights first";
            if (t == null || !t.open || !sim.Plan.tables.Contains(t) ||
                G.Venue.hall.items.Find(d => d.id == t.id) is not { } item || G.OutOfUse(item) != null) return "Table closed";
            if (sim.PreviewRaise(t) is not { } next) return "Already the harshest rule";
            available = true;
            int heat = RaiseNumbers.Heat(sim.Plan.tier);
            if (!apply)
            {
                string risk = next.count == 0 ? "Nobody here minds" : $"Up to {next.count} may leave the table";
                return $"Keeps {Percent(t.edge)} → {Percent(next.edge)}. {risk}. Heat +{heat}";
            }
            sim.RaiseRule(t, next.setting, next.edge);
            G.Add(Stat.Heat, heat, "Raised the rule");
            return null;
        }

        public override void BuildUI(TycoonHud h) => hud = h;
        public override void NightEnd(NightReport report) => Hide();
        void Hide() { if (card != null) hud.Drop(card); card = null; shown = 0; }

        public override bool Clicked(PlacedItem item)
        {
            var t = G.Find<NightShift>()?.Sim?.Plan.tables.Find(x => x.id == item.data.id); if (t == null || hud == null) return false; bool same = shown == t.id; Hide(); Sfx.Play("click"); if (same) return true;
            shown = t.id; card = hud.Panel("EdgePanel", Slot.Right, When.Night, "EdgePanel"); card.AddToClassList("edge-card"); card.Add(Hud.Text(HouseEdge.Of(t.type).name, "side-title")); var live = new List<(Label l, System.Func<string> f)>();
            if (G.Find<ClubTable>() is { } club && club.Holds(item ? item.data : null)) { card.Add(Hud.Text(LeaseText(club), "edge-say")); History(card, t.id); return true; } // kural kulübün (#938)
            void Row(string name, System.Func<string> f, bool explain = false) { var r = TycoonHud.Box("edge-line", card); var n = Hud.Text(name, "edge-key"); Explain(n, explain); r.Add(n); var l = Hud.Text(f(), "edge-key"); r.Add(l); live.Add((l, f)); }
            Row("Tonight", () => Signed(t.take)); Row("Players", () => t.open ? $"{t.players.Count} / {t.seats}" : G.OutOfUse(item ? item.data : null) ?? "Closed"); Row("House keeps", () => Percent(t.edge));
            Row("Guests feel", () => Percent(t.Felt), true);
            var feelRow = live[^1].l.parent;
            var button = TycoonHud.Box("btn edge-raise", card, true);
            button.Add(Hud.Text("Raise the rule tonight", "rig-name"));
            var detail = Hud.Text("", "rig-state");
            button.Add(detail);
            if (G.Venue.hall.items.Find(d => d.id == t.id) is { } placed && DoorView.Say(G.Venue.hall, placed) is { } spot) card.Add(Hud.Text(spot, "edge-say"));
            History(card, t.id);
            void Refresh()
            {
                foreach (var (l, f) in live) l.text = f();
                feelRow.style.display = Percent(t.Felt) == Percent(t.edge) ? DisplayStyle.None : DisplayStyle.Flex;
                detail.text = RaiseText(t, out bool available);
                button.EnableInClassList("off", !available);
            }
            button.RegisterCallback<ClickEvent>(_ =>
            {
                if (TryRaise(t) is { } why) { Sfx.Play("no"); Hud.I.Toast(why); }
                else Sfx.Play("click");
                Refresh();
            });
            Refresh();
            card.schedule.Execute(Refresh).Every(200); return true;
        }
    }

    /// Eşya kartı (#830, #904): uzun cümle karta kısa yazılır, tamamı üstüne gelince okunur; kazanç başlığın altında, renkler kapalı Look bölümünde; eylemler eşyanın üstündeki çubuktadır.
    public static class ItemCard
    {
        static readonly string[] Wordy = { "edge-say", "vs-adds", "vs-cost", "vs-trouble", "tw-panel" };
        static readonly Regex House = new(@"^House keeps (\S+?%)(?:, guests feel (\S+?%))?\. (.+?)(, but it earns nothing)?\.$");
        /// Cümlenin karttaki kısa hâli. Kısaltması olmayan yazı aynen kalır.
        public static string Brief(string full)
        {
            if (House.Match(full) is { Success: true } m)
            {
                string who = m.Groups[3].Value, say = who == "Everyone is fine with this" ? "All guests are fine" : who == "Too much for everyone" ? "Too much for all guests" : "Some guests mind";
                return $"Keeps {m.Groups[1].Value}{(m.Groups[2].Success ? ", guests feel " + m.Groups[2].Value : "")}. {say}.{(m.Groups[4].Success ? " Earns nothing." : "")}";
            }
            foreach (var (start, brief, rest) in new[]
            {
                ("Guests who like this: ", "Likes: ", true), ("Close to this table: ", "Near: ", true), ("Running cost: ", "Costs ", true),
                ("Guests cannot reach ", "Unreachable", false), ("No water: ", "No water", false), ("No power: ", "No power", false),
                ("Comfort is at its limit", "Comfort at limit", false), ("Robbers who get away", "Less lost to robbers", false),
                ("On the way", "On the way", false), ("Hidden corner", "Hidden corner", false),
                ("If your games keep over 10%", "Over 10% average: heat up, reputation down", false),
                ("VIP table: VIP guests and whales", "VIP guests and whales", false), ("VIP table: ", "VIP guests only", false),
                ("Guests never come in here", "Guests never come here", false), ("Protects only what it sees", "Covers what it sees", false),
                ("Guests at tables close to it", "Cheers nearby tables", false), ("No table is close enough", "No table in reach", false)
            })
                if (full.StartsWith(start)) return rest ? brief + full.Substring(start.Length).TrimEnd('.') : brief;
            var near = Regex.Match(full, @"^Guests at (\d+ tables?) close to it ");
            return near.Success ? $"Cheers {near.Groups[1].Value}" : full;
        }
        public static void Compact(VisualElement panel) => panel.Query<Label>().ForEach(l =>
        {
            if (!System.Array.Exists(Wordy, l.ClassListContains)) return;
            string full = l.text, brief = Brief(full);
            if (brief == full) return;
            l.userData = full; l.tooltip = string.IsNullOrEmpty(l.tooltip) ? full : full + "\n" + l.tooltip; l.text = brief; l.pickingMode = PickingMode.Position;
        });
        /// Kısaltılmış yazının tamamı.
        public static string Full(Label l) => l.userData as string ?? l.text;

        /// Satınca kasaya dönen: eşya ve üstünde asılı olanlar (BuildController.Sell ile aynı).
        static int Total(ItemData d) => Costs.SalePrice(d) + (d.id == 0 ? 0 : World.I.data.items.Where(i => i.host == d.id && Catalog.Get(i.type).wall && !Trophies.Is(i.type)).Sum(Costs.SalePrice));

        /// Kazanç bloğu: oyunun son geceleri başlığın hemen altında, üst yuvada (#904). Oyun değilse yok.
        public static void Gain(VisualElement card, ItemData d)
        {
            if (HouseEdge.Of(d.type) == null) return;
            var box = TycoonHud.Box("he-gain", card);
            var sheet = Resources.Load<StyleSheet>("UI/Tycoon/EdgePanel"); if (sheet != null) box.styleSheets.Add(sheet);
            EdgePanel.History(box, d.id);
        }

        /// Look bölümü (#904): renk ve biçim seçimleri kapalı başlar; başlığa basınca açılır, durumu çağırana bildirir.
        public static VisualElement LookSection(VisualElement card, bool open, System.Action<bool> changed)
        {
            var box = TycoonHud.Box("he-look", card);
            var head = TycoonHud.Box("look-head", box, true);
            head.tooltip = "Look: colours and style";
            head.Add(Hud.Text("Look", "look-title"));
            var arrow = new Icon(Ico.Next, 16);
            arrow.AddToClassList("look-arrow");
            arrow.style.rotate = new Rotate(open ? 90 : 0);
            head.Add(arrow);
            var body = TycoonHud.Box("look-body", box);
            body.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            head.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); changed?.Invoke(ToggleLook(box)); });
            return body;
        }
        /// Look bölümünü açar ya da kapatır; açıksa true döner.
        public static bool ToggleLook(VisualElement section)
        {
            var body = section?.Q(className: "look-body"); if (body == null) return false;
            bool open = body.style.display.value == DisplayStyle.None;
            body.style.display = open ? DisplayStyle.Flex : DisplayStyle.None;
            var arrow = section.Q<Icon>(className: "look-arrow"); if (arrow != null) arrow.style.rotate = new Rotate(open ? 90 : 0);
            return open;
        }

        /// Yüzen çubuk (#904): seçili eşyanın tek eylem yeri. Düğmeler adlarını ipucunda yazar; satış iki basıştır.
        public static void Float(VisualElement bar)
        {
            bar.Clear();
            bar.Add(Hud.Btn(Ico.Left, null, () => RotateBy(-1), "Turn left", "he-act turn-left"));
            bar.Add(Hud.Btn(Ico.Right, null, () => RotateBy(1), "Turn right", "he-act turn-right"));
            bar.Add(Hud.Btn(Ico.Move, null, () => BuildController.I.BeginMove(false), "Move", "he-act move"));
            bar.Add(Hud.Btn(Ico.Copy, null, () => BuildController.I.Duplicate(), "Copy", "he-act copy"));
            bar.Add(Hud.Btn(Ico.Box, null, () => BuildController.I.PutInBox(), Storage.Put, "he-act box"));
            VisualElement sell = null;
            sell = Hud.Btn(Ico.Trash, null, () => PressSell(sell), "Sell", "he-act sell");
            bar.Add(sell);
        }
        /// Birden çok eşya seçiliyken çubukta yalnız kutu vardır (#1160); taşıma, kopya ve satış alttaki tuşlardadır.
        public static void FloatGroup(VisualElement bar) => bar.Add(Hud.Btn(Ico.Box, null, () => BuildController.I.PutInBox(), Storage.PutAll, "he-act box"));
        static void RotateBy(int dir)
        {
            var b = BuildController.I; if (b == null || b.selected == null) return;
            if (FixedSize.Turns(Catalog.Get(b.selected.data.type))) b.Rotate(dir);
        }
        /// Seçili eşyaya göre düğmelerin ipucunu, soluk durumunu ve satış bedelini tazeler.
        public static void Sync(VisualElement bar, ItemData d)
        {
            if (d == null || bar == null) return;
            bool turns = FixedSize.Turns(Catalog.Get(d.type)), trophy = Trophies.Is(d.type);
            var left = bar.Q(className: "turn-left"); var right = bar.Q(className: "turn-right");
            if (left != null) { left.tooltip = turns ? "Turn left" : "This one does not turn"; left.EnableInClassList("off", !turns); }
            if (right != null) { right.tooltip = turns ? "Turn right" : "This one does not turn"; right.EnableInClassList("off", !turns); }
            var copy = bar.Q(className: "copy");
            bool one = trophy || d.type == CarStand.Type;
            string noCopy = one ? Trophies.Only : ItemShop.WhyNoCopy(d);
            if (copy != null) { copy.tooltip = noCopy ?? "Copy"; copy.EnableInClassList("off", noCopy != null); }
            var box = bar.Q(className: "box"); string stays = Storage.WhyNot(d, World.I.data);
            if (box != null) { box.tooltip = stays ?? Storage.Put; box.EnableInClassList("off", stays != null); }
            var sell = bar.Q(className: "sell");
            if (sell == null) return;
            string why = trophy ? Trophies.Stays : TableWarnings.WhyNotDelete(d, World.I.data), price = Lang.Money(Total(d));
            sell.userData = price;
            sell.tooltip = why ?? "Sell " + price;
            sell.EnableInClassList("off", why != null);
            Ask(sell);
        }
        /// İlk basış sorar, ikincisi satar: kural BuildController.Delete'indir.
        public static void PressSell(VisualElement sell)
        {
            if (sell?.userData == null) return;
            BuildController.I.Delete();
            Ask(sell);
        }
        /// Soru açıkken düğme "Sure? $X" yazar; başka tıklama ya da tuş soruyu kaldırınca yazı kalkar.
        public static void Ask(VisualElement sell)
        {
            if (sell?.userData is not string price || BuildController.I == null) return;
            bool ask = BuildController.I.SellAsked;
            sell.EnableInClassList("ask", ask);
            var label = sell.Q<Label>(className: "sell-ask");
            if (ask)
            {
                if (label == null) { label = Hud.Text("", "sell-ask"); sell.Add(label); }
                label.text = "Sure? " + price;
            }
            else label?.RemoveFromHierarchy();
        }
    }
}
