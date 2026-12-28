using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tycoon
{
    /// Sıralamanın ekranı: sol menüdeki "Ranking" düğmesi, sıralama gecesinin sabahı açılan "Ranking" penceresi
    /// ve biten iddianın sonuç penceresi.
    /// Kural yazmaz, yalnız Rivals'ı gösterir.
    public class RankingView : MonoBehaviour
    {
        const string Title = "Ranking";
        /// İddiadan sonra arayan patronun sözü. Üç patron da söyleyebilir.
        const string WonLine = "You win this week. Your money is on its way, and I counted it slowly.", LostLine = "I win this week. Do send the money before it gets used to your place.";

        Rivals rivals;
        Game game;
        TycoonHud hud;

        public static void Attach(TycoonHud hud, Rivals rivals, Game game)
        {
            var v = new GameObject("RankingView").AddComponent<RankingView>();
            v.hud = hud;
            v.rivals = rivals;
            v.game = game;
            hud.MenuButton(Ico.Cup, "Ranking", v.Open);
        }

        /// Sabahın kartı, haciz ya da başka bir pencere varken sıra beklenir.
        bool Free =>
            game.Phase == Phase.Day && !hud.Blocks && !VenueIntro.Playing && game.Find<Debt>()?.News != true &&
            game.Find<Events>() is not { Card: not null } && game.Find<Events>() is not { Data: { waiting: { Count: > 0 } } };

        void Update()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            if (!rivals.Data.bet.news && !rivals.Data.news || !Free) return;
            if (rivals.Data.bet.news) Result(); // önce iddia, o kapanınca sıralama
            else Open();
        }

        void Result()
        {
            var bet = rivals.Data.bet;
            var text = EventTexts.Get("8.4");
            var option = text.Option("accept");
            string rival = Rivals.Name(Rivals.DistrictOf(bet.rival));
            var boss = WeekBetEvent.BossOf(Rivals.DistrictOf(bet.rival));
            Sfx.Play("ring");
            hud.Window(text.title, window =>
            {
                window.AddToClassList("rank-window");
                var call = TycoonHud.Box("ph-result", window);
                PhoneView.Add(call, EventFaces.Of(boss), true);
                var p = TycoonHud.Box("ph-said", call);
                p.Add(Hud.Text("ON THE PHONE", "ph-call"));
                p.Add(Hud.Text(EventTexts.Name(boss), "ph-who"));
                p.Add(Hud.Text(bet.won ? WonLine : LostLine, "ph-line"));
                p.Add(Hud.Text((bet.won ? option.result : option.fail).Replace("{rival}", rival), "rank-note"));
                Line(p, "Your week", Lang.Money(bet.ours));
                Line(p, rival + "’s week", Lang.Money(bet.theirs));
                Line(p, bet.won ? "You win" : "You pay", Lang.Money(bet.stake));
                p.Add(Hud.Btn(null, "Continue", hud.CloseWindow, null, "rank-next"));
            }, "Rivals");
            bet.news = false;
            game.Save();
        }

        static void Line(VisualElement parent, string name, string value)
        {
            var row = TycoonHud.Box("rank-row", parent);
            row.Add(Hud.Text(name, "rank-name"));
            row.Add(Hud.Text(value, "rank-week"));
        }

        public void Open()
        {
            rivals.ForgetCampaign();
            hud.Window(Title, Fill, "Rivals");
            if (!rivals.Data.news) return;
            rivals.Data.news = false; // gösterildi: çıkıp dönünce yeniden açılmaz
            game.Save();
        }

        void Fill(VisualElement p)
        {
            p.AddToClassList("rank-window");
            if (rivals.Betting)
            {
                int left = rivals.BetNightsLeft;
                p.Add(Hud.Text($"Bet with {Rivals.Name(Rivals.DistrictOf(rivals.Data.bet.rival))}: {left} {(left == 1 ? "night" : "nights")} left", "rank-note"));
            }
            foreach (District d in System.Enum.GetValues(typeof(District)))
                if (rivals.Defending(d)) p.Add(Hud.Text($"{Rivals.Name(d)} fights for first place and earns more until night {rivals.Data.defendUntil}.", "rank-note"));
            if (rivals.Ranking.Count == 0)
            {
                p.Add(Hud.Text($"The first ranking comes after night {rivals.NextRanking}.", "rank-note"));
                Halls(p);
                Adverts(p);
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
            Halls(p);
            Adverts(p);
        }

        /// Rakiplerin salonu, yalnız bakmak için (#777).
        void Halls(VisualElement p)
        {
            var box = TycoonHud.Box("rank-adverts", p);
            box.Add(Hud.Text("Look inside", "rank-name"));
            var row = TycoonHud.Box("rank-halls", box);
            foreach (District d in System.Enum.GetValues(typeof(District)))
                if (!rivals.Gone(d)) row.Add(Hud.Btn(null, Rivals.Name(d), () => LookInside(d), null, "rank-hall"));
        }

        void LookInside(District d)
        {
            Sfx.Play("click");
            var r = rivals.Of(d);
            hud.CloseWindow();
            hud.Window(Rivals.Name(d), p =>
            {
                p.AddToClassList("rank-inside");
                TycoonHud.Box("rank-photo", p).style.backgroundImage = RivalHall.Picture(d, r.guests, Dealers(d));
                p.Add(Hud.Text($"{r.guests} guests last night. Reputation {Mathf.RoundToInt(r.reputation)}." + Former(d), "rank-note"));
                if (rivals.StarOf(d) is { } star) p.Add(Hud.Text($"Their dealer: {star.dealer}, skill {star.skill}.", "rank-note"));
                p.Add(Hud.Btn(null, "Back to ranking", () => { hud.CloseWindow(); Open(); }, null, "rank-next"));
            }, "Rivals");
        }

        /// Resimdeki krupiyeler: bizden gidenler, en önde rakibin kendi krupiyesi (#939).
        System.Collections.Generic.List<FormerDealer> Dealers(District d)
        {
            var list = rivals.DealersAt(d);
            if (rivals.StarOf(d) is { } star) list.Add(new FormerDealer { name = star.dealer, look = star.face });
            return list;
        }

        /// Bizden giden krupiyeler, en çok iki ad (#840).
        string Former(District d)
        {
            var names = rivals.DealersAt(d).Select(x => x.name).Reverse().Take(2).ToList();
            return names.Count == 0 ? "" : $" {string.Join(" and ", names)} {(names.Count == 1 ? "deals" : "deal")} here now.";
        }

        /// Bu gecelik reklam (#548): bedeli, ısısı ve kaç müşteri getireceği basmadan önce yazar.
        void Adverts(VisualElement p)
        {
            var box = TycoonHud.Box("rank-adverts", p);
            box.Add(Hud.Text("Adverts for tonight", "rank-name"));
            string why = rivals.WhyNoCampaign();
            if (rivals.Advertised) { box.Add(Hud.Text(why, "rank-note")); return; }
            var (now, then) = rivals.CampaignGuests();
            box.Add(Hud.Text(then > now ? $"About {then} guests tonight instead of {now}. Heat +{RivalNumbers.CampaignHeat}." : "More guests come tonight if you have seats for them.", "rank-note"));
            bool ask = why == null && rivals.CampaignAsked;
            var button = Hud.Btn(null, ask ? $"Sure? {Lang.Money(rivals.CampaignCost)}, Heat +{RivalNumbers.CampaignHeat}" : $"Put out adverts ({Lang.Money(rivals.CampaignCost)})", () =>
            {
                if (rivals.WhyNoCampaign() != null) { rivals.ForgetCampaign(); Sfx.Play("no"); return; }
                bool bought = rivals.PressCampaign();
                Sfx.Play(bought ? "cash" : "click");
                hud.CloseWindow();
                hud.Window(Title, Fill, "Rivals");
            }, null, "rank-next");
            button.EnableInClassList("off", why != null);
            button.EnableInClassList("ask", ask);
            box.Add(button);
            if (why != null) box.Add(Hud.Text(why, "rank-why"));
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
