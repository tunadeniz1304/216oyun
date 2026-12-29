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
            Pages(body, s, g);

            var buttons = TycoonHud.Box("cr-buttons", body);
            bool farewell = g.Find<CareerBook>()?.CanLastCall == true;
            if (farewell) buttons.Add(Hud.Btn(null, "Last call", g.LastCall, "One more evening, with old friends. Only once.", "paper-btn cr-keep"));
            if (!s.lost) buttons.Add(Hud.Btn(null, "Keep playing", () => { if (farewell) SaveUI.ShowKeepPlayingConfirm(page, g.KeepPlaying); else g.KeepPlaying(); }, null, "paper-btn cr-keep"));
            else if (Saves.SecondChance(g.Core) != null) buttons.Add(Hud.Btn(null, "Try again", GameRunner.I.TryAgain, "Back to your first morning here. Only once.", "paper-btn cr-keep"));
            buttons.Add(Hud.Btn(null, "Main menu", GameRunner.I.ToMenu, null, "paper-btn cr-menu"));
        }

        public static void Open(TycoonHud hud, CareerSheet s, Game g) => hud.Window("Career so far", p =>
        {
            Styles(p);
            p.AddToClassList("career-window");
            p.Add(Hud.Text(s.title, "cr-boss"));
            Pages(p, s, g);
        });

        /// Gecelerin çizgisi tek başına: gündüz sol menüden açılır.
        public static void OpenNights(TycoonHud hud, Game g) => hud.Window("Stats", p =>
        {
            Styles(p);
            p.AddToClassList("career-window");
            NightsView.Fill(TycoonHud.Box("cr-page", p), g.Find<CareerBook>().Data.nights);
        });

        /// Özetin üç sayfası. Rozetler 60 geceyi bitirene verilir, kaybedilen oyunda sayfası yoktur.
        static void Pages(VisualElement body, CareerSheet s, Game g)
        {
            var tabs = TycoonHud.Box("cr-tabs", body);
            var page = TycoonHud.Scroll("cr-page", body); // sığmazsa kayar, alttaki düğmelerin altına girmez (#670)
            var book = g.Find<CareerBook>();
            void Show(int which)
            {
                tabs.Clear();
                page.Clear();
                tabs.Add(Tab("Summary", which == 0, () => Show(0)));
                tabs.Add(Tab("Nights", which == 1, () => Show(1)));
                if (!s.lost) tabs.Add(Tab($"Badges {book.Data.badges.Count}/{Badges.All.Length}", which == 2, () => Show(2)));
                if (which == 0) Fill(page, s);
                else if (which == 1) NightsView.Fill(page, book.Data.nights);
                else BadgePage(page, book);
            }
            if (book != null) Show(0);
            else Fill(page, s);
        }

        internal static VisualElement Tab(string name, bool on, System.Action pick)
        {
            var b = Hud.Btn(null, name, pick, null, "cr-tab");
            b.EnableInClassList("on", on);
            return b;
        }

        static void BadgePage(VisualElement page, CareerBook book)
        {
            page.Add(Hud.Text(book.Data.badges.Count == 0 ? "No badge yet. Another game, another chance." : "Your badges hang in a frame on your wall.", "cr-words"));
            var grid = TycoonHud.Box("cr-badges", page);
            foreach (var b in Badges.All)
            {
                bool earned = book.Data.badges.Contains(b.key);
                var card = TycoonHud.Box("cr-badge", grid);
                card.EnableInClassList("earned", earned);
                var medal = TycoonHud.Box("cr-medal", card);
                if (earned) medal.style.backgroundColor = Palette.Get(b.colour);
                medal.Add(new Icon(earned ? b.icon : Ico.Lock, 30));
                var words = TycoonHud.Box("cr-badge-words", card);
                words.Add(Hud.Text(b.name, "cr-badge-name"));
                words.Add(Hud.Text(b.how, "cr-badge-how"));
            }
        }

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
            TycoonHud.Box("rp-face", say).style.backgroundImage = Portraits.Of("paper " + look.Key, () => look, Portraits.Paper);
            var words = TycoonHud.Box("rp-words", say);
            words.Add(Hud.Text(s.boss, "cr-boss"));
            words.Add(Hud.Text(s.words, "cr-words"));
            if (s.choices != null) right.Add(Hud.Text("Your choices: " + s.choices, "rp-why"));

            right.Add(Hud.Text("Biggest moment", "rp-part"));
            right.Add(Hud.Text(s.moment, "cr-moment"));
            if (s.momentNight > 0) right.Add(Hud.Text($"Night {s.momentNight}", "rp-why"));
            Part(right, "People", s.people);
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
