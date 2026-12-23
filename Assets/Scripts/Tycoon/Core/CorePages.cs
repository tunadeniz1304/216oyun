using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Harita, rapor ve son ekranının sade ilk hâlleri. 06 (#312), 10 (#316) ve 35 (#341) numaralı işler
    /// kendi sistemlerinde DrawPage yazınca bunlar kendiliğinden devreden çıkar.
    static class CorePages
    {
        static Game G => Game.I;
        static VisualElement Card(VisualElement page, string title) { var p = TycoonHud.Box("panel he-page", page, true); p.Add(Hud.Text(title, "end-title")); return p; }
        static VisualElement Row(VisualElement p, string name, string value, string cls = "") { var r = TycoonHud.Box("he-row " + cls, p); r.Add(Hud.Text(name, "he-name")); r.Add(Hud.Text(value, "he-value")); return r; }
        static VisualElement Buttons(VisualElement p) => TycoonHud.Box("end-row he-buttons", p);
        static string Signed(float v) => (v > 0 ? "+" : "") + Lang.Money(v);

        public static void Map(VisualElement page)
        {
            const int price = 1500; var p = Card(page, "City map"); if (G.Venue != null) { Row(p, "Your place", G.Venue.name); Buttons(p).Add(Hud.Btn(Ico.Undo, "Back", G.CloseMap, null, "on")); return; }
            Row(p, "Your cash", Lang.Money(G.Cash)); Row(p, "Back room of a coffee house, Harbor", Lang.Money(price)); Buttons(p).Add(Hud.Btn(Ico.Door, "Buy and move in", () => G.MoveIn(new VenueData { tier = 1, name = "Back room", hall = StoryHall.BackRoom() }, price), null, "on"));
        }

        public static void Report(VisualElement page, NightReport r)
        {
            var p = Card(page, $"Night {r.night}"); var list = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; list.AddToClassList("he-list"); p.Add(list); var body = list.contentContainer;
            float bought = r.Total(Stat.Cash, true); if (bought != 0) Row(body, "Shopping by day", Signed(bought)); foreach (var l in r.lines.Where(l => l.stat == Stat.Cash && !l.day && l.amount != 0)) Row(body, l.why, Signed(l.amount)); if (r.Total(Stat.Cash) == 0 && !r.lines.Any(l => l.stat == Stat.Cash)) body.Add(Hud.Text("A quiet night. No money changed hands.", "end-line"));
            Row(p, "Cash", $"{Lang.Money(r.Start(Stat.Cash))}  →  {Lang.Money(r.End(Stat.Cash))}", "he-sum");
            foreach (var (s, name) in new[] { (Stat.Reputation, "Reputation"), (Stat.Heat, "Heat"), (Stat.Satisfaction, "Satisfaction"), (Stat.Trust, "Customer trust") })
            {
                if (r.Total(s) == 0) continue; Row(p, name, $"{r.Start(s):0}  →  {r.End(s):0}"); var why = r.lines.Where(l => l.stat == s).OrderByDescending(l => Mathf.Abs(l.amount)).Take(3).Select(l => l.why + " " + l.amount.ToString("+0.#;-0.#", System.Globalization.CultureInfo.InvariantCulture)); p.Add(Hud.Text(string.Join(", ", why), "he-why"));
            }
            Buttons(p).Add(Hud.Btn(Ico.Next, "Next day", G.NextDay, null, "on"));
        }

        public static void Over(VisualElement page)
        {
            bool done = G.Ending == Game.NightsDone; var p = Card(page, done ? $"{Tuning.Nights} nights" : "It is over"); if (G.Ending == Police.Ending) p.Add(Hud.Text("The police raided your place and sealed the door.", "end-line")); if (G.Ending == Debt.Ending) p.Add(Hud.Text("Your debts took everything that could have paid them back.", "end-line")); Row(p, "Cash", Lang.Money(G.Cash)); Row(p, "Total profit", Lang.Money(G.Core.career.profit)); Row(p, "Best night", $"{Lang.Money(G.Core.career.bestNight)}, night {G.Core.career.bestNightNo}");
            var b = Buttons(p); if (done) b.Add(Hud.Btn(Ico.Next, "Keep playing", G.KeepPlaying, null, "on")); b.Add(Hud.Btn(Ico.Door, "Main menu", GameRunner.I.ToMenu));
        }
    }
}
