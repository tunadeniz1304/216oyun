using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Taşınma ekranı: haritada "Buy" denince açılır. Kimin geleceği seçilir, taşınmanın neyi değiştireceği görünür, sonra ödenir.
    /// Bedel ödenene kadar hiçbir şey değişmez.
    public class MoveView
    {
        readonly CityMap map;
        readonly Game g;
        readonly VenueDef to;
        readonly VisualElement layer;
        readonly List<Worker> coming = new();
        readonly VisualElement list;
        readonly Label sums, rent, cash, note;
        readonly VisualElement go;
        readonly int cost;

        Staff People => g.Find<Staff>();
        OldVenues Old => g.Find<OldVenues>();
        /// Eski mekâna ne olacağı belli değil: seçilmeden ödenmez (#1140).
        bool Undecided => Old is { Picked: false } old && old.Stayer(coming) == null;

        /// over: haritanın kendisi, ekran onun üstünü kaplar.
        public static void Open(VisualElement over, CityMap map, VenueDef to) => new MoveView(over, map, to);

        MoveView(VisualElement over, CityMap map, VenueDef to)
        {
            (this.map, this.to, g) = (map, to, map.G);
            if (People != null) coming.AddRange(People.All); // önce herkes gelir; kalacak olan bilerek seçilir

            layer = TycoonHud.Box("move-dim", over, true);
            foreach (var uss in new[] { "Staff", "Moving" }) layer.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/" + uss));
            var p = TycoonHud.Box("panel move-window", layer, true);

            var head = TycoonHud.Box("side-head", p);
            head.Add(Hud.Text($"Move to the {to.name.ToLowerInvariant()}", "side-title"));
            var x = TycoonHud.Box("x", head, true);
            x.Add(new Icon(Ico.Close, 18));
            x.RegisterCallback<ClickEvent>(_ => { Sfx.Play("click"); Close(); });
            p.Add(Hud.Text($"Who comes with you? The others stay at the {g.Venue.name.ToLowerInvariant()}.", "move-say"));

            var bar = TycoonHud.Box("move-bar", p);
            bar.Add(Hud.Btn(null, "Everyone", () => All(true), null, "move-all"));
            bar.Add(Hud.Btn(null, "Nobody", () => All(false), null, "move-all"));
            TycoonHud.Box("staff-space", bar);
            bar.Add(sums = new Label { pickingMode = PickingMode.Ignore });
            sums.AddToClassList("move-sum");

            var scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden };
            scroll.AddToClassList("move-list");
            p.Add(scroll);
            list = scroll.contentContainer;
            foreach (var s in g.Systems) s.MovePanel(to, p);

            var after = TycoonHud.Box("move-after", p);
            Label Cell(string name, string was, string now)
            {
                var c = TycoonHud.Box("move-cell", after);
                c.Add(Hud.Text(name, "move-key"));
                var value = Hud.Text($"{was}  →  {now}", "move-value");
                c.Add(value);
                return value;
            }
            float rep = g.Get(Stat.Reputation), heat = g.Get(Stat.Heat);
            cost = MoveNumbers.CostOf(g, to);
            cash = Cell("CASH", "", ""); // satış seçilirse artar: Money yazar
            Cell("REPUTATION", rep.ToString("0"), MoveNumbers.ReputationAfter(rep).ToString("0"));
            Cell("HEAT", heat.ToString("0"), MoveNumbers.HeatAfter(heat).ToString("0"));
            rent = Cell("RENT A NIGHT", "", ""); // kimin geldiğine göre değişir: Fill yazar

            p.Add(note = Hud.Text("", "move-note"));

            var foot = TycoonHud.Box("move-foot", p);
            foot.Add(Hud.Btn(Ico.Undo, "Back", Close, null, "move-back"));
            foot.Add(go = Hud.Btn(Ico.Door, "", Go, null, "move-go"));
            if (Old is { } old)
            {
                old.PickChanged += Money;
                layer.RegisterCallback<DetachFromPanelEvent>(_ => old.PickChanged -= Money);
            }
            Fill();
        }

        /// Kasa, not ve ödeme düğmesi: eski mekânın seçimine ve kimin kaldığına göre değişir.
        void Money()
        {
            int sale = Old?.SaleOnMove(coming) ?? 0, left = g.Cash - cost + sale;
            // satış parası taşınınca gelir: bedel önce kasadan ödenir
            bool broke = g.Cash < cost;
            cash.text = $"{Lang.Money(g.Cash)}  →  {Lang.Money(left)}";

            // yeni mekân boştur, bedeli de kasanın hepsi olabilir: ilk masaya para kalmadığını önceden söyle
            string say = $"The {to.name.ToLowerInvariant()} starts empty. What stands in the hall and your rooms stay behind.";
            if (ItemStats.CheapestTable(to.tier) is var price && left < price && !g.Venue.hall.box.Exists(d => HouseEdge.Of(d.type) != null)) // kutuda oyun varsa masa hazırdır
                say += $" The cheapest table costs {Lang.Money(price)}, so you will need a loan.";
            if (broke) say = $"You are {Lang.Money(cost - g.Cash)} short. Take items out of the box or sell some."; // mekâna yeter, nakliyeye yetmez
            else if (MoveNumbers.BribeShort(g, to, sale)) say += " " + MoveNumbers.BribeLine(g, to, sale);
            note.text = say;

            go.Q<Label>().text = !broke && Undecided ? "Pick a manager or sell first" : $"Pay {Lang.Money(cost)} and move in";
            go.EnableInClassList("off", broke || Undecided);
        }

        void Close() => layer.RemoveFromHierarchy();

        void Go()
        {
            if (Undecided || !map.Buy(to, coming)) Sfx.Play("no"); // satın alınınca harita ve bu ekran birlikte kapanır
        }

        void All(bool on)
        {
            coming.Clear();
            if (on && People != null) coming.AddRange(People.All);
            Fill();
        }

        void Toggle(Worker w)
        {
            bool on = !coming.Contains(w);
            foreach (var x in People.Together(w)) { coming.Remove(x); if (on) coming.Add(x); } // ekip birlikte gelir ya da birlikte kalır (#941)
            Sfx.Play("click");
            Fill();
        }

        void Fill()
        {
            list.Clear();
            int wages = 0, all = People?.All.Count ?? 0;
            foreach (var w in coming) wages += Staff.WageFor(w, w.skill, to.tier);
            sums.text = $"{coming.Count} of {all} come, wages {Lang.Money(wages)} a night";
            rent.text = $"{Lang.Money(g.Find<Costs>()?.RentDue ?? CityMap.BaseRent(VenueDefs.Of(g.Venue.tier)))}  →  {Lang.Money(FirstRent(to, coming))}";
            if (all == 0) list.Add(Hud.Text("Nobody works for you now.", "staff-empty"));
            else foreach (var w in StaffPanel.InOrder(People.All)) Row(w);
            if (Old is { } old) OldVenuesView.Stays(layer, old.Stayer(coming));
            Money();
        }

        /// Yeni mekânın ilk gecesinde ödenecek kira. Orada daha oda yoktur; indirim yalnız muhasebeci de gelirse sürer.
        public static int FirstRent(VenueDef to, IEnumerable<Worker> coming)
        {
            float rent = CityMap.BaseRent(to);
            foreach (var w in coming) if (w.Role == Role.Accountant) rent *= 1 - StaffTuning.AccountantCosts * w.skill * Staff.Pace(w);
            return Mathf.RoundToInt(rent);
        }

        void Row(Worker w)
        {
            bool on = coming.Contains(w);
            var row = TycoonHud.Box("staff-row move-row" + (on ? " on" : ""), list, true);
            row.RegisterCallback<ClickEvent>(_ => Toggle(w));
            StaffPanel.Portrait(row, w, "staff-face");
            var who = TycoonHud.Box("staff-who", row);
            who.Add(Hud.Text(w.name, "staff-name"));
            who.Add(Hud.Text(StaffPanel.TitleOf(w), "staff-role"));
            StaffPanel.Dots(row, "Skill", w.skill);
            StaffPanel.Dots(row, "Loyalty", w.loyalty);
            row.Add(Hud.Text(Lang.Money(Staff.WageFor(w, w.skill, to.tier)), "staff-pay"));
            var state = TycoonHud.Box("move-state", row);
            state.Add(new Icon(on ? Ico.Check : Ico.Door, 18));
            state.Add(Hud.Text(on ? "Comes" : "Stays", "move-word"));
        }
    }
}
