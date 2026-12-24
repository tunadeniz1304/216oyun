using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Kariyer özetinin ekranı: Kara Necmi'nin defterinin son sayfası. Oyun bitince tam sayfa, sonrasında pencere.
    static class CareerPage
    {
        public static void Draw(VisualElement page, CareerSheet s, Game g)
        {
            Styles(page);
            var book = TycoonHud.Box("rp career", page, true);
            var holes = TycoonHud.Box("rp-holes", book);
            for (int i = 0; i < 11; i++) TycoonHud.Box("rp-hole", holes);
            var body = TycoonHud.Box("rp-body", book);

            var head = TycoonHud.Box("rp-head", body);
            head.Add(Hud.Text(s.title, "rp-title"));
            head.Add(Hud.Text($"Night {s.night}", "rp-place"));
            var reason = Hud.Text(s.reason, "cr-reason");
            reason.EnableInClassList("lost", s.lost);
            body.Add(reason);
            Fill(body, s);

            var buttons = TycoonHud.Box("cr-buttons", body);
            if (!s.lost) buttons.Add(Hud.Btn(null, "Keep playing", g.KeepPlaying, null, "paper-btn cr-keep"));
            else if (Saves.SecondChance(g.Core) != null) buttons.Add(Hud.Btn(null, "Try again", GameRunner.I.TryAgain, "Back to your first morning here. Only once.", "paper-btn cr-keep"));
            buttons.Add(Hud.Btn(null, "Main menu", GameRunner.I.ToMenu, null, "paper-btn cr-menu"));
        }

        public static void Open(TycoonHud hud, CareerSheet s) => hud.Window("Career so far", p =>
        {
            Styles(p);
            p.AddToClassList("career-window");
            p.Add(Hud.Text(s.title, "cr-boss"));
            Fill(p, s);
        });

        static void Styles(VisualElement e)
        {
            foreach (var name in new[] { "Report", "Career" }) e.styleSheets.Add(Resources.Load<StyleSheet>("UI/Tycoon/" + name));
        }

        static void Fill(VisualElement body, CareerSheet s)
        {
            var cols = TycoonHud.Box("rp-cols", body);

            var left = TycoonHud.Box("rp-money", cols);
            Part(left, "Venues", s.venues);
            Part(left, "Money", s.money);
            Part(left, "City", s.city);
            var sum = TycoonHud.Box("rp-sum", left);
            sum.Add(Hud.Text("Total profit", "rp-sum-name"));
            var total = Hud.Text((s.profit > 0 ? "+" : "") + Lang.Money(s.profit), "rp-total");
            total.EnableInClassList("neg", s.profit < 0);
            sum.Add(total);

            var right = TycoonHud.Box("rp-side", cols);
            var say = TycoonHud.Box("rp-say", right);
            var look = EventFaces.Of(Speaker.Necmi);
            TycoonHud.Box("rp-face", say).style.backgroundImage = Portraits.Of("event " + look.Key, () => look);
            var words = TycoonHud.Box("rp-words", say);
            words.Add(Hud.Text(s.boss, "cr-boss"));
            words.Add(Hud.Text(s.words, "cr-words"));
            if (s.choices != null) right.Add(Hud.Text("Your choices: " + s.choices, "rp-why"));

            right.Add(Hud.Text("Biggest moment", "rp-part"));
            right.Add(Hud.Text(s.moment, "cr-moment"));
            if (s.momentNight > 0) right.Add(Hud.Text($"Night {s.momentNight}", "rp-why"));
            Part(right, "In numbers", s.numbers);
        }

        static void Part(VisualElement col, string name, List<(string name, string value)> rows)
        {
            if (rows.Count == 0) return;
            col.Add(Hud.Text(name, "rp-part"));
            foreach (var (title, value) in rows)
            {
                var row = TycoonHud.Box("rp-row", col);
                row.Add(Hud.Text(title, "rp-name"));
                row.Add(Hud.Text(value, "rp-num"));
            }
        }
    }
}
