using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Rakipleri oyunun içinde gezer: haritadaki rakip, sıralama penceresi, altı kart, kazanılan ve kaybedilen iddia.
    /// Resimler Builds/rival_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class RivalGallery
    {
        [MenuItem("Casino/Rakip Galerisi")]
        public static void Run() => PlayGallery.Run("RAKIP", Walk);

        const int Quiet = 30;
        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static Rivals Rivals => G.Find<Rivals>();
        static Staff Staff => G.Find<Staff>();
        static void Shot(string name) => PlayGallery.Shot("rival_" + name);
        static VisualElement Window => Root.Q(className: "rank-window");
        static VisualElement Card => Root.Q(className: "ev-card");

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 10;
            G.Core.seed = 7; // her koşuda aynı zar

            // ---------- haritada rakip ----------
            Click(Pin("Liman Kahvesi"));
            yield return Quiet;
            var texts = Root.Q(className: "map-card").Query<Label>().ToList().Select(l => l.text).ToList();
            var harbor = Rivals.Of(District.Harbor);
            Check(texts.Contains(Lang.Money(harbor.Week)) && texts.Contains(harbor.guests.ToString()), "haritada güncel sayı yok: " + string.Join(", ", texts));
            Shot("1_map");
            Fits(Root.Q(className: "map-card"), "1_map");

            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            KeepCard = true;
            Clear();
            Put("hilo", -1.6f, 1.2f);
            Staff.Assign(Staff.All[0], W.data.items.First(i => i.type == "hilo").id);
            yield return 200; // unvan uyarısı kaybolsun

            // ---------- menü ve ilk sıralamadan önce (ilk geceden sonra: ondan önce menü kapalı) ----------
            for (var e = Night(0); e.MoveNext();) yield return e.Current;
            Menu("2_menu");
            Shot("2_menu");
            Click(MenuButton("Ranking"));
            yield return Quiet;
            Check(Has("The first ranking comes after night 7."), "ilk sıralamanın gecesi yazmıyor");
            Shot("3_ranking_empty");
            Fits(Window, "3_ranking_empty");
            Close();
            yield return 5;

            // ---------- 7. gecede iddia takvimden gelir ----------
            for (int night = 2; night < 7; night++)
                for (var e = Night(0); e.MoveNext();) yield return e.Current;
            if (G.Cash < 1500) G.Set(Stat.Cash, 2000, "Test");
            Check(G.Night == 7 && G.OpenNight(), "7. gece açılmadı: " + G.WhyClosed());
            for (int i = 0; i < 2000 && G.Phase == Phase.Night && Events.Card?.what.Id != "8.4"; i++)
            {
                Clear();
                G.Tick(.05f);
            }
            yield return Quiet;
            Check(Events.Card?.what.Id == "8.4", "iddia kartı gelmedi");
            Shot("4_card_bet");
            Fits(Card, "4_card_bet");
            int cash = G.Cash;
            Click(Choice("Take the bet"));
            yield return 5;
            Check(Rivals.Betting && G.Cash == cash && Events.Card == null, "iddia kabul edilmedi");
            G.SkipNight();
            Debug.Log($"RAKIP menü 7. gece: kasa {G.Cash}, biz {Rivals.OurWeek}, Liman {Rivals.Of(District.Harbor).Week}");
            yield return Quiet;

            // ---------- sıralama sabahı: önce kart, sonra pencere ----------
            G.NextDay();
            Clear();
            Check(Events.Try("8.5") == null, "8.5 açılmadı");
            yield return Quiet;
            Check(Window == null, "kart açıkken sıralama penceresi açıldı");
            Shot("5_card_tea");
            Fits(Card, "5_card_tea");
            Click(Choice("Offer free treats too"));
            yield return 5;
            Click(Root.Q(className: "ev-next"));
            for (var e = Morning(); e.MoveNext();) yield return e.Current;
            Check(Window != null && Window.Query(className: "rank-row").ToList().Count == 5, "sıralama penceresi açılmadı");
            Check(Window?.Q(className: "me")?.Q<Label>(className: "rank-name").text == G.Venue.name, "bizim satır yok");
            Shot("6_ranking_first");
            Fits(Window, "6_ranking_first");
            Close();
            yield return Quiet;
            Check(Window == null, "pencere ikinci kez açıldı");
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Clear();
            yield return Quiet;
            Check(Window == null, "kayıttan devamda pencere yeniden açıldı");

            // ---------- kazanılan iddia ----------
            for (int night = 8; night < 13; night++)
                for (var e = Night(600); e.MoveNext();) yield return e.Current;
            cash = G.Cash;
            for (var e = Night(600); e.MoveNext();) yield return e.Current;
            Check(!Rivals.Betting && Rivals.Data.bet.won, $"iddia kazanılmadı: {Rivals.Data.bet.ours} / {Rivals.Data.bet.theirs}");
            Check(Window != null && Has("Your week"), "kazanılan iddianın penceresi açılmadı");
            Shot("7_bet_won");
            Fits(Window, "7_bet_won");
            Click(Window?.Q(className: "rank-next"));
            yield return Quiet;
            Check(Window == null, "sonuç penceresi ikinci kez açıldı");

            // ---------- geçen haftaya göre oklar ----------
            for (var e = Night(600); e.MoveNext();) yield return e.Current;
            Check(Window != null && Window.Q(className: "rank-arrow") != null, "oklu sıralama açılmadı");
            Shot("8_ranking_arrows");
            Fits(Window, "8_ranking_arrows");
            Close();
            yield return 5;

            // ---------- kaybedilen iddia; aynı sabah sıralamadan önce ----------
            G.Set(Stat.Cash, 3000, "Test");
            Check(Events.Try("8.4") == null, "8.4 açılmadı");
            yield return Quiet;
            Click(Choice("Take the bet"));
            yield return 5;
            Click(MenuButton("Ranking"));
            yield return Quiet;
            Check(Has($"Bet with {Rivals.Name(Rivals.DistrictOf(Rivals.Data.bet.rival))}: 7 nights left"), "kalan gece yazmıyor");
            Shot("9_ranking_bet");
            Fits(Window, "9_ranking_bet");
            Close();
            for (int night = 15; night < 22; night++)
            {
                for (var e = Night(0); e.MoveNext();) yield return e.Current;
                if (night < 21) Close();
            }
            Check(!Rivals.Betting && !Rivals.Data.bet.won, $"iddia kaybedilmedi: {Rivals.Data.bet.ours} / {Rivals.Data.bet.theirs}");
            Check(Window != null && Has("You pay"), "kaybedilen iddianın penceresi açılmadı");
            Shot("10_bet_lost");
            Fits(Window, "10_bet_lost");
            Click(Window?.Q(className: "rank-next"));
            yield return Quiet;
            Check(Window != null && Window.Q(className: "me") != null, "iddiadan sonra sıralama açılmadı");
            Close();
            yield return 5;

            // ---------- bir gecelik reklam (#548) ----------
            G.Set(Stat.Cash, 2000, "Test");
            Close(); Click(MenuButton("Ranking"));
            yield return Quiet;
            Shot("10b_adverts");
            Fits(Window, "10b_adverts");
            Check(Has("No free seats for more guests"), "dolu salonda neden yazmıyor");
            Close();
            Put("hilo", 1.4f, 1.2f); // yeni masa: boş koltuk var
            Staff.Assign(Staff.ForceHire(Role.Dealer), W.data.items.Last(i => i.type == "hilo").id);
            G.Set(Stat.Reputation, 0, "Test"); // salon kendiliğinden dolmasın
            yield return 5;
            Click(MenuButton("Ranking"));
            yield return Quiet;
            var (now, then) = Rivals.CampaignGuests();
            Check(then > now && Rivals.WhyNoCampaign() == null && Has($"About {then} guests tonight instead of {now}. Heat +{RivalNumbers.CampaignHeat}."), $"reklamın karşılığı yazmıyor: {now} → {then}, {Rivals.WhyNoCampaign()}");
            Shot("10c_adverts_for_sale");
            Fits(Window, "10c_adverts_for_sale");
            int before = G.Cash;
            Click(Window.Query(className: "rank-next").ToList().LastOrDefault());
            yield return Quiet;
            Check(G.Cash == before - Rivals.CampaignCost && Rivals.Advertised && Has("Your adverts are out tonight"), "reklam düğmesi yanlış çalıştı");
            Shot("10d_adverts_out");
            Fits(Window, "10d_adverts_out");
            var text = Settings.Text; Settings.Text = TextSize.Large; yield return Quiet; Shot("10e_adverts_large"); Fits(Window, "10e_adverts_large"); Settings.Text = text; yield return 5;
            Close();
            yield return 5;

            // ---------- öteki kartlar ----------
            G.Set(Stat.Cash, 3000, "Test");
            var dealer = Staff.ForceHire(Role.Dealer);
            Staff.AddSkill(dealer, 4 - dealer.skill);
            foreach (var (id, shot, key) in new[] { ("8.1", "11_card_price", "Put out adverts"), ("8.2", "12_card_rumour", "Start a rumour back"), ("8.3", "13_card_poach", "Make a better offer"), ("8.6", "14_card_raid", "Open the doors") })
            {
                Clear();
                Close();
                yield return 5;
                Check(Events.Try(id) == null, id + " açılmadı");
                yield return Quiet;
                Shot(shot);
                Fits(Card, shot);
                Click(Choice(key));
                yield return 10;
                Check(Events.Card?.result != null, id + " sonuç yazısı yok");
                Fits(Card, shot + " sonuç");
                Click(Root.Q(className: "ev-next"));
                yield return 5;
            }
            Menu("15_menu_after");
            Shot("15_day");

            // ---------- kumarhanede çay yerine gösteri gecesi ----------
            Check(Events.Try("8.7") != null, "gösteri gecesi 3. mekândan önce açıldı");
            Close();
            Clear();
            Check(G.Find<Moving>().Jump(3) is not { } why, "kumarhaneye geçilemedi");
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Clear();
            Close();
            G.Set(Stat.Cash, 5000, "Test");
            Check(Events.Try("8.5") != null, "çay kartı kumarhanede açıldı");
            Check(Events.Try("8.7") == null, "8.7 açılmadı");
            yield return Quiet;
            Shot("16_card_show");
            Fits(Card, "16_card_show");
            Click(Choice("Put on a show too"));
            yield return 10;
            Check(Events.Card?.result != null, "8.7 sonuç yazısı yok");
            Fits(Card, "16_card_show sonuç");
        }

        // ---------- etkisi düğmede yazan kartlar (#643) ----------
        /// 8.1, 8.2, 8.3 ve 8.6: 2. ve 3. mekânda, iki yazı boyunda. Resimler Builds/rival_effects_*.png.
        [MenuItem("Casino/Rakip Kartları Galerisi")]
        public static void RunCards() => PlayGallery.Run("RAKIP KART", WalkCards);

        static IEnumerator WalkCards()
        {
            CheckText = KeepCard = true;
            GameRunner.I.StartNew();
            yield return 10;
            G.Core.seed = 7;
            foreach (int tier in new[] { 2, 3 })
            {
                Close();
                Clear();
                Check(G.Find<Moving>().Jump(tier) is not { } why, $"{tier}. mekâna geçilemedi");
                while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                yield return 200; // unvan uyarısı kaybolsun
                G.Set(Stat.Cash, 50000, "Test");
                Staff.AddSkill(Staff.ForceHire(Role.Dealer), 4);
                foreach (var id in new[] { "8.1", "8.2", "8.3", "8.6" })
                {
                    Clear();
                    Close();
                    yield return 5;
                    Check(Events.Try(id) == null, id + " açılmadı");
                    foreach (var size in new[] { TextSize.Normal, TextSize.Large })
                    {
                        var old = Settings.Text;
                        Settings.Text = size;
                        yield return Quiet;
                        string shot = $"effects_{tier}_{id.Replace('.', '_')}_{size}".ToLowerInvariant();
                        Shot(shot);
                        Fits(Card, shot);
                        foreach (var l in Card.Query<Label>(className: "ev-choice-text").ToList())
                            Debug.Log($"RAKIP KART {shot}: {l.contentRect.height / l.resolvedStyle.fontSize:0.0} boy \"{l.text}\"");
                        Settings.Text = old;
                    }
                }
            }
            CheckText = false;
        }

        // ---------- yardımcılar ----------
        /// Geceyi ekransız geçer, sabahın kartlarını cevaplar. extra: o gece kasaya fazladan giren para.
        static IEnumerator Night(int extra)
        {
            Close();
            Clear();
            if (G.Cash < 1500) G.Set(Stat.Cash, 2000, "Test"); // gezinti parasızlıktan takılmasın
            Check(G.OpenNight(), $"gece {G.Night} açılmadı: {G.WhyClosed()}");
            if (extra > 0) G.Add(Stat.Cash, extra, "Drinks");
            G.SkipNight();
            yield return 5;
            G.Set(Stat.Heat, 0, "Test"); // baskın gezintiyi bozmasın
            G.NextDay();
            for (var e = Morning(); e.MoveNext();) yield return e.Current;
        }

        static IEnumerator Morning()
        {
            yield return Quiet;
            for (int i = 0; i < 6 && (Events.Card != null || Events.Data.waiting.Count > 0); i++)
            {
                Clear();
                yield return Quiet;
            }
        }

        internal static void Clear()
        {
            while (Events.Card != null)
            {
                var open = Events.Card.result == null ? Events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) Events.Pick(open.key);
                Events.Continue();
            }
        }

        internal static void Close()
        {
            var x = Root.Q(className: "he-window")?.Q(className: "x");
            if (x != null) Click(x);
        }

        static bool Has(string text) => Window != null && Window.Query<Label>().ToList().Any(l => l.text == text);
        internal static VisualElement Choice(string text) => Root.Query(className: "ev-choice").ToList().Find(b => b.Q<Label>(className: "ev-choice-text").text.StartsWith(text));

        /// Sol menünün düğmeleri ekranda mı, alt panellerin ve "Open the doors" düğmesinin üstüne biniyor mu?
        static void Menu(string name)
        {
            var screen = Root.worldBound;
            var below = Root.Query(className: "he-slot").Children<VisualElement>().ToList().Concat(Root.Query(className: "open").ToList())
                .Where(e => e.resolvedStyle.display != DisplayStyle.None).ToList();
            var buttons = Root.Query(className: "he-menu").ToList().Where(b => b.resolvedStyle.display != DisplayStyle.None).ToList();
            Debug.Log($"RAKIP {name}: {buttons.Count} menü düğmesi, en alttaki {buttons.Max(b => b.worldBound.yMax):0} / {screen.height:0}");
            foreach (var b in buttons)
            {
                string what = b.Q<Label>().text;
                if (b.worldBound.yMax > screen.yMax) Problems.Add($"{name}: '{what}' ekrandan taşıyor");
                foreach (var e in below)
                    if (b.worldBound.Overlaps(e.worldBound)) Problems.Add($"{name}: '{what}' alt panelle üst üste {e.name}");
            }
        }

        /// Kutu ekranda, içindeki yazılar da kutunun içinde mi?
        internal static void Fits(VisualElement box, string name)
        {
            if (box == null) { Problems.Add($"{name}: kutu yok"); return; }
            var screen = Root.worldBound;
            var b = box.worldBound;
            if (b.xMin < screen.xMin - 1 || b.yMin < screen.yMin - 1 || b.xMax > screen.xMax + 1 || b.yMax > screen.yMax + 1) Problems.Add($"{name}: ekrandan taşıyor {b}");
            foreach (var label in box.Query<Label>().ToList())
            {
                if (label.GetFirstAncestorOfType<ScrollView>() != null || string.IsNullOrEmpty(label.text) || label.resolvedStyle.display == DisplayStyle.None) continue;
                var l = label.worldBound;
                if (l.xMin < b.xMin - 1 || l.yMin < b.yMin - 1 || l.xMax > b.xMax + 1 || l.yMax > b.yMax + 1) Problems.Add($"{name}: yazı kutudan taşıyor \"{label.text}\" {l}");
                var p = label.parent.worldBound;
                if (l.xMax > p.xMax + 1 || l.yMax > p.yMax + 1) Problems.Add($"{name}: yazı satırından taşıyor \"{label.text}\" {l} {p}");
                var one = label.MeasureTextSize(label.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                if (label.resolvedStyle.whiteSpace != WhiteSpace.Normal && one.x > label.contentRect.width + 1) Problems.Add($"{name}: yazı kesiliyor \"{label.text}\"");
            }
        }

        static void Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            d.x = x; d.z = z;
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{type} ({x}, {z}) konamadı: {why}"); return; }
            W.Add(d);
        }
    }
}
