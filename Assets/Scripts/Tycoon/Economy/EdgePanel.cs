using System.Collections.Generic;
using System.Linq;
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
}
