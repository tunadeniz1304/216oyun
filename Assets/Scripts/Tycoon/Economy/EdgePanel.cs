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
        /// Bu payı fazla bulan müşteriler, tek cümle.
        public static string WhoMinds(float edge, int tier)
        {
            // hileci ve sivil polis kendini ele vermez
            var come = NightNumbers.Types.Where(t => NightNumbers.Share(t, tier) > 0 && t.kind is not (GuestType.Cheat or GuestType.Undercover)).ToList(); var no = come.Where(t => edge * 100 > t.tolerance + .5f).Select(t => t.name.ToLowerInvariant()).ToList(); int all = come.Count;
            return no.Count == 0 ? "Everyone is fine with this" : no.Count == all ? "Too much for everyone" : "Too much for " + string.Join(" and ", no);
        }

        /// Panelin son satırı: kasaya ne kalır, kim fazla bulur.
        public static string Say(ItemData d, int tier) { float edge = HouseEdge.Edge(d); return $"House keeps {Percent(edge)}. {WhoMinds(HouseEdge.Felt(d.type, edge), tier)}{(edge > 0 ? "" : ", but it earns nothing")}."; }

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
            else
            {
                box.Add(Hud.Text("House rule", "group")); int on = HouseEdge.RuleOf(d);
                for (int i = 0; i < game.rules.Length; i++) { int k = i; var o = TycoonHud.Box("opt edge-rule" + (i == on ? " on" : ""), box, true); o.Add(Hud.Text(game.rules[i].name, "edge-name")); o.Add(Hud.Text(Percent(game.rules[i].edge), "edge-name")); o.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); Set(x => HouseEdge.SetRule(x, k)); }); }
            }
            box.Add(Hud.Text(Say(d, G.Venue?.tier ?? 1), "edge-say"));
        }

        // ---------- gece ----------
        public override void BuildUI(TycoonHud h) => hud = h;
        public override void NightEnd(NightReport report) => Hide();
        void Hide() { if (card != null) hud.Drop(card); card = null; shown = 0; }

        public override bool Clicked(PlacedItem item)
        {
            var t = G.Find<NightShift>()?.Sim?.Plan.tables.Find(x => x.id == item.data.id); if (t == null || hud == null) return false; bool same = shown == t.id; Hide(); Sfx.Play("click"); if (same) return true;
            shown = t.id; card = hud.Panel("EdgePanel", Slot.Right, When.Night, "EdgePanel"); card.AddToClassList("edge-card"); card.Add(Hud.Text(HouseEdge.Of(t.type).name, "side-title")); var live = new List<(Label l, System.Func<string> f)>();
            void Row(string name, System.Func<string> f) { var r = TycoonHud.Box("edge-line", card); r.Add(Hud.Text(name, "edge-key")); var l = Hud.Text(f(), "edge-key"); r.Add(l); live.Add((l, f)); }
            Row("Tonight", () => (t.take > 0 ? "+" : "") + Lang.Money(t.take)); Row("Players", () => t.open ? $"{t.players.Count} / {t.seats}" : G.OutOfUse(item ? item.data : null) ?? "Closed"); Row("House keeps", () => Percent(t.edge)); card.schedule.Execute(() => { foreach (var (l, f) in live) l.text = f(); }).Every(200); return true;
        }
    }
}
