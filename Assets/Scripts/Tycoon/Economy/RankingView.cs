using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Sıralamanın ekranı: sol menüdeki "Ranking" düğmesi ve sıralama gecesinin sabahı açılan "City ranking" penceresi.
    /// Kural yazmaz, yalnız Rivals'ı gösterir.
    public class RankingView : MonoBehaviour
    {
        const string Title = "City ranking";

        Rivals rivals;
        Game game;
        TycoonHud hud;

        public static void Attach(TycoonHud hud, Rivals rivals, Game game)
        {
            var v = new GameObject("RankingView").AddComponent<RankingView>();
            v.hud = hud;
            v.rivals = rivals;
            v.game = game;
            hud.MenuButton(Ico.Star, "Ranking", v.Open);
        }

        /// Sabahın kartı, haciz ya da başka bir pencere varken sıra beklenir.
        bool Free =>
            game.Phase == Phase.Day && !hud.Blocks && !VenueIntro.Playing && game.Find<Debt>()?.News != true &&
            game.Find<Events>() is not { Card: not null } && game.Find<Events>() is not { Data: { waiting: { Count: > 0 } } };

        void Update()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            if (rivals.Data.news && Free) Open();
        }

        public void Open()
        {
            hud.Window(Title, Fill, "Rivals");
            if (!rivals.Data.news) return;
            rivals.Data.news = false; // gösterildi: çıkıp dönünce yeniden açılmaz
            game.Save();
        }

        void Fill(VisualElement p)
        {
            p.AddToClassList("rank-window");
            if (rivals.Ranking.Count == 0)
            {
                p.Add(Hud.Text($"The first ranking comes after night {rivals.NextRanking}.", "rank-note"));
                return;
            }
            var head = TycoonHud.Box("rank-row rank-head", p);
            head.Add(Hud.Text("", "rank-place"));
            head.Add(Hud.Text("", "rank-name"));
            head.Add(Hud.Text("Earned this week", "rank-week"));
            head.Add(Hud.Text("Guests a night", "rank-guests"));
            TycoonHud.Box("rank-move", head);

            foreach (var r in rivals.Ranking)
            {
                var row = TycoonHud.Box("rank-row" + (r.key == Rivals.Us ? " me" : ""), p);
                row.Add(Hud.Text(r.rank.ToString(), "rank-place"));
                row.Add(Hud.Text(rivals.NameOf(r.key), "rank-name"));
                row.Add(Hud.Text(Lang.Money(r.week), "rank-week"));
                row.Add(Hud.Text(r.guests.ToString(), "rank-guests"));
                var move = TycoonHud.Box("rank-move", row);
                if (r.was != 0 && r.was != r.rank) Arrow(move, r.rank < r.was);
            }
        }

        /// Geçen haftaya göre yukarı ya da aşağı ok.
        static void Arrow(VisualElement parent, bool up)
        {
            var a = TycoonHud.Box("rank-arrow " + (up ? "up" : "down"), parent);
            a.generateVisualContent += c =>
            {
                var p = c.painter2D;
                float w = a.contentRect.width, h = a.contentRect.height;
                p.fillColor = a.resolvedStyle.color;
                p.BeginPath();
                p.MoveTo(new Vector2(w / 2, up ? 0 : h));
                p.LineTo(new Vector2(w, up ? h : 0));
                p.LineTo(new Vector2(0, up ? h : 0));
                p.ClosePath();
                p.Fill();
            };
        }
    }
}
