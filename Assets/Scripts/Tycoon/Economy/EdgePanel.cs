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

        public static string Percent(float edge) => (edge * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
        /// Bu masaya oturabilenler. VIP masasında zengin kumarbazlar, kumarhanede bir de balinalar oturur. Hileci ve sivil polis kendini ele vermez.
        static List<GuestRow> Players(int tier, bool vip) => NightNumbers.Types.Where(t => vip ? t.kind == GuestType.Gambler || t.kind == GuestType.Whale && tier == WhaleNumbers.Tier : NightNumbers.Share(t, tier) > 0 && t.kind is not (GuestType.Cheat or GuestType.Undercover)).ToList();
        static string Name(GuestRow t, bool vip) => vip && t.kind == GuestType.Gambler ? "VIPs" : t.name.ToLowerInvariant();
        /// Bu hissedilen payı (HouseEdge.Felt) fazla bulan müşteriler, tek cümle.
        public static string WhoMinds(float felt, int tier, bool vip = false)
        {
            var come = Players(tier, vip); var no = come.Where(t => t.Minds(felt)).Select(t => Name(t, vip)).ToList(); int all = come.Count;
            return no.Count == 0 ? "Everyone is fine with this" : no.Count == all ? "Too much for everyone" : "Too much for " + string.Join(" and ", no);
        }

        /// Bu oyunu sevenler. Kimse yoksa null (#641).
        public static string WhoLikes(string type, int tier, bool vip = false) => Players(tier, vip).Where(t => t.Likes(type)).Select(t => Name(t, vip)).ToList() is { Count: > 0 } who ? "Guests who like this: " + string.Join(" and ", who) : null;

        /// Panelin son satırı: kasaya ne kalır, müşteri ne hisseder, kim fazla bulur. Sert kural müşteriye payından pahalı gelir (HouseEdge.Felt).
        public static string Say(ItemData d, int tier, bool vip = false)
        {
            float edge = HouseEdge.Edge(d), felt = HouseEdge.Felt(d.type, edge); string keeps = Percent(edge), feel = Percent(felt);
            return $"House keeps {keeps}{(feel == keeps ? "" : $", guests feel {feel}")}. {WhoMinds(felt, tier, vip)}{(edge > 0 ? "" : ", but it earns nothing")}.";
        }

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
            box.Clear(); void Set(System.Action<ItemData> change) { BuildController.I.Edit(change, "rule"); if (box.panel != null) Draw(box, game, BuildController.I.Current ?? d); }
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
            History(box, d.id);
            for (var e = box.parent; e != null; e = e.parent) if (e.ClassListContains("he-item")) { ItemCard.Compact(box); break; } // kartta yerinde yeniden çizildi (#830)
        }

        static string Signed(int take) => (take > 0 ? "+" : "") + Lang.Money(take);
        void History(VisualElement box, int id)
        {
            void Line(string name, string value) { var row = TycoonHud.Box("edge-line edge-history", box); row.Add(Hud.Text(name, "edge-key")); row.Add(Hud.Text(value, "edge-key")); }
            var book = G.Find<TableBook>()?.Of(id);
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
        public override void BuildUI(TycoonHud h) => hud = h;
        public override void NightEnd(NightReport report) => Hide();
        void Hide() { if (card != null) hud.Drop(card); card = null; shown = 0; }

        public override bool Clicked(PlacedItem item)
        {
            var t = G.Find<NightShift>()?.Sim?.Plan.tables.Find(x => x.id == item.data.id); if (t == null || hud == null) return false; bool same = shown == t.id; Hide(); Sfx.Play("click"); if (same) return true;
            shown = t.id; card = hud.Panel("EdgePanel", Slot.Right, When.Night, "EdgePanel"); card.AddToClassList("edge-card"); card.Add(Hud.Text(HouseEdge.Of(t.type).name, "side-title")); var live = new List<(Label l, System.Func<string> f)>();
            void Row(string name, System.Func<string> f, bool explain = false) { var r = TycoonHud.Box("edge-line", card); var n = Hud.Text(name, "edge-key"); Explain(n, explain); r.Add(n); var l = Hud.Text(f(), "edge-key"); r.Add(l); live.Add((l, f)); }
            Row("Tonight", () => Signed(t.take)); Row("Players", () => t.open ? $"{t.players.Count} / {t.seats}" : G.OutOfUse(item ? item.data : null) ?? "Closed"); Row("House keeps", () => Percent(t.edge)); if (Percent(t.Felt) != Percent(t.edge)) Row("Guests feel", () => Percent(t.Felt), true);
            History(card, t.id);
            card.schedule.Execute(() => { foreach (var (l, f) in live) l.text = f(); }).Every(200); return true;
        }
    }

    /// Eşya kartı (#830): uzun cümle karta kısa yazılır, tamamı üstüne gelince okunur; döndür, kopyala ve sat altta üç simgedir.
    public static class ItemCard
    {
        static readonly string[] Wordy = { "edge-say", "vs-adds", "vs-cost", "vs-trouble", "tw-panel" };
        static readonly Regex House = new(@"^House keeps (\S+?%)(?:, guests feel (\S+?%))?\. (.+?)(, but it earns nothing)?\.$");
        /// Cümlenin karttaki kısa hâli. Kısaltması olmayan yazı aynen kalır.
        public static string Brief(string full)
        {
            if (House.Match(full) is { Success: true } m)
            {
                string who = m.Groups[3].Value, say = who == "Everyone is fine with this" ? "all fine" : who == "Too much for everyone" ? "too much for all" : "some object";
                return $"Keeps {m.Groups[1].Value}{(m.Groups[2].Success ? ", feels " + m.Groups[2].Value : "")} · {say}{(m.Groups[4].Success ? " · earns nothing" : "")}";
            }
            foreach (var (start, brief, rest) in new[]
            {
                ("Guests who like this: ", "Likes: ", true), ("Close to this table: ", "Near: ", true), ("Running cost: ", "Costs ", true),
                ("Guests cannot reach ", "Unreachable", false), ("No water: ", "No water", false), ("No power: ", "No power", false),
                ("Comfort is at its limit", "Comfort at limit", false), ("Robbers who get away", "Less lost to robbers", false),
                ("VIP table: ", "Rich guests only", false), ("A whale sits here", "Whale seat", false),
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

        /// Alttaki üç simge. Yapılamayan soluk durur, nedeni üstüne gelince yazar; basınca eski bildirimi çıkar.
        public static void Actions(VisualElement row, ItemData d)
        {
            var b = BuildController.I; row.Clear();
            bool placing = b.mode == BuildController.Mode.Place, turns = FixedSize.Turns(Catalog.Get(d.type)), trophy = Trophies.Is(d.type);
            var turn = Hud.Btn(Ico.Right, null, () => { if (turns) b.Rotate(1); }, turns ? "Turn (E). Q turns it back." : "This one does not turn", "he-act turn");
            turn.EnableInClassList("off", !turns);
            var copy = Hud.Btn(Ico.Copy, null, () => b.Duplicate(), trophy ? Trophies.Only : "Copy (Ctrl+D)", "he-act copy");
            copy.EnableInClassList("off", trophy || b.mode != BuildController.Mode.Idle);
            string why = trophy ? Trophies.Stays : TableWarnings.WhyNotDelete(d, World.I.data), price = Lang.Money(Total(d));
            VisualElement sell = null;
            sell = Hud.Btn(Ico.Trash, placing ? "Sell" : price, () => PressSell(sell), placing ? "Place it first" : why ?? "Sell: press twice. Ctrl+Z undoes.", "he-act sell");
            sell.userData = placing ? null : price;
            sell.EnableInClassList("off", placing || why != null);
            row.Add(turn); row.Add(copy); row.Add(sell);
        }
        /// İlk basış sorar, ikincisi satar: kural BuildController.Delete'indir.
        public static void PressSell(VisualElement sell)
        {
            if (sell.userData == null) return;
            BuildController.I.Delete();
            Ask(sell);
        }
        /// Soru açıkken düğme bunu yazar; başka tıklama ya da tuş soruyu kaldırınca eski hâline döner.
        public static void Ask(VisualElement sell)
        {
            if (sell?.userData is not string price) return;
            bool ask = BuildController.I.SellAsked;
            sell.EnableInClassList("ask", ask);
            sell.Q<Label>().text = ask ? "Sure? " + price : price;
        }
    }
}
