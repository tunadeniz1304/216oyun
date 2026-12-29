using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Gecelerin çizgisi, rozetler ve duvardaki çerçeve (#672). Uydurma 60 geceyle "Stats" penceresini, bitmiş oyunun üç sayfasını iki ekran boyunda
    /// ve büyük yazıyla gezer. Resimleri Builds/pages_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class CareerPagesGallery
    {
        [MenuItem("Casino/Kariyer Sayfaları Galerisi")]
        public static void Run() => PlayGallery.Run("SAYFALAR", Walk);

        const int Quiet = 12;
        static Game G => Game.I;
        static VisualElement Window => Root.Q(className: "career-window");
        static VisualElement Page => Root.Q(className: "career");
        static VisualElement Tab(VisualElement at, string start) => at?.Query(className: "cr-tab").ToList().Find(b => b.Q<Label>().text.StartsWith(start));

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 90000, "Test");
            CasinoVenue.Furnish(G);
            G.Find<Tycoon.Events>().Data.waiting.Clear();
            TycoonHud.I.CloseWindow();
            yield return Quiet;
            var book = G.Find<CareerBook>();
            var menu = Root.Query(className: "he-menu").ToList().Where(b => b.resolvedStyle.display == DisplayStyle.Flex).Select(b => b.name).ToList();
            Check(menu.IndexOf("Stats") == menu.IndexOf("Ranking") + 1, "Stats, Rank'ın altında değil: " + string.Join(", ", menu));

            // ---------- Stats penceresi ----------
            Click(MenuButton("Stats"));
            yield return Quiet;
            Check(Window != null && Window.Q(className: "cr-graph") == null, "gecesiz oyunda çizgi var");
            TycoonHud.I.CloseWindow();
            book.Invent(60);
            Click(MenuButton("Stats"));
            yield return Quiet;
            Fits(Window, "stats_profit");
            Check(Window.Q("cr-raid") == null && Window.Q(className: "cr-raid") != null && Window.Query(className: "cr-day").ToList().Count == 60, "baskın işareti ya da 60 gece yok");
            // fare bir gecenin üstüne gelir: kutu açılır, ayrılınca kapanır
            foreach (int night in new[] { 3, 34, 58 })
            {
                var day = Window.Query(className: "cr-day").ToList()[night - 1];
                using (var e = PointerEnterEvent.GetPooled()) { e.target = day; day.SendEvent(e); }
                yield return 5;
                var tip = Window.Q(className: "cr-tip");
                Check(tip.resolvedStyle.display == DisplayStyle.Flex && tip.Q<Label>().text.StartsWith($"Night {night},"), $"{night}. gecenin kutusu açılmadı: {tip.Q<Label>().text}");
                Fits(Window, "stats_tip_" + night);
                using (var e = PointerLeaveEvent.GetPooled()) { e.target = day; day.SendEvent(e); }
                yield return 3;
                Check(tip.resolvedStyle.display == DisplayStyle.None, $"{night}. gecenin kutusu kapanmadı");
            }
            foreach (var name in new[] { "Cash", "Guests" })
            {
                Click(Tab(Window, name));
                yield return Quiet;
                Fits(Window, "stats_" + name.ToLowerInvariant());
            }
            Click(Tab(Window, "7 nights"));
            yield return Quiet;
            Check(Window.Query(className: "cr-day").ToList().Count == 7, "7 gece süzülmedi");
            Fits(Window, "stats_week");
            Click(Tab(Window, "All"));
            yield return 3;
            Click(Tab(Window, "Nightclub"));
            yield return Quiet;
            Check(Window.Query(className: "cr-day").ToList().Count == 20, "kulübün geceleri süzülmedi");
            Click(Tab(Window, "All venues"));
            yield return 3;
            Click(Tab(Window, "Profit"));
            yield return 3;
            TycoonHud.I.CloseWindow();

            // ---------- biten oyun ----------
            G.Find<Goals>().Force(Goals.NumberOne);
            G.Find<Goals>().Data.whales = 3;
            var debt = G.Find<Debt>();
            debt.Borrow(Lender.Shark, debt.Offers(Lender.Shark)[0]);
            (book.Data.haydarPaid, book.Data.haydarRefused, book.Data.bribes) = (12, 3, 12);
            (G.Find<HasanMemory>().Data.worked, G.Find<HasanMemory>().Data.work) = (true, "fired");
            G.Find<CoffeeHouse>().Data.paper = CoffeeHouse.Give;
            G.Find<Rivals>().Data.bet = new Bet { rival = "coast", stake = 12000, over = true, won = false };
            foreach (Trait t in System.Enum.GetValues(typeof(Trait))) for (int i = 0; i < 20 - (int)t * 2; i++) { G.Count("picked " + t); G.Count("offered " + t); }
            G.Core.night = Tuning.Nights;
            G.GameOver(Game.NightsDone);
            yield return Quiet;
            foreach (var (w, h, tag) in new[] { (1280, 720, ""), (1920, 1080, "_1080") })
            {
                Size(w, h);
                yield return Quiet;
                foreach (var name in new[] { "Nights", "Badges", "Summary" })
                {
                    Click(Tab(Page, name));
                    yield return Quiet;
                    Fits(Page, "end_" + name.ToLowerInvariant() + tag);
                    var buttons = Page.Q(className: "cr-buttons").worldBound;
                    foreach (var part in Page.Q(className: "cr-page").Query().Where(e => e.childCount == 0 && e.resolvedStyle.display == DisplayStyle.Flex).ToList())
                        if (part.worldBound.height > 0 && part.worldBound.yMax > buttons.yMin + 1) { Problems.Add($"{name}{tag}: içerik düğmelere taşıyor {part.worldBound.yMax:0} > {buttons.yMin:0} ({(part as Label)?.text})"); break; }
                }
            }
            Size(1280, 720);
            Check(Page.Query(className: "rp-row").ToList().Count(r => r.Q<Label>(className: "rp-name").text is "Hasan Amca" or "Rıza" or "Haydar") == 3, "insanlar yazmıyor");
            int earned = book.Data.badges.Count;
            Check(earned >= 5, "rozet az: " + string.Join(", ", book.Data.badges));

            // ---------- duvardaki çerçeve ----------
            Click(Page.Query(className: "paper-btn").ToList().Find(b => b.Q<Label>().text == "Keep playing")); yield return 5;
            if (Root.Q(className: "sv-confirm") is { } sure) Click(sure); // veda gecesi oynanmadıysa önce sorar (#1155)
            for (float t = Time.unscaledTime + 8; Time.unscaledTime < t && !World.I.data.items.Exists(i => i.type == Trophies.Board);)
            {
                G.Find<Tycoon.Events>().Data.waiting.Clear();
                if (G.Find<Tycoon.Events>().Card is { } card) { if (card.result == null && card.choices.LastOrDefault(c => c.why == null) is { } o) G.Find<Tycoon.Events>().Pick(o.key); G.Find<Tycoon.Events>().Continue(); }
                yield return 1;
            }
            var board = World.I.items.Values.FirstOrDefault(p => p.data.type == Trophies.Board);
            Check(board, "rozet çerçevesi asılmadı");
            if (board)
            {
                int before = board.built.mesh.triangles.Length;
                book.Data.badges = Badges.All.Select(b => b.key).ToList();
                World.I.Repose();
                yield return 2;
                Check(board.built.mesh.triangles.Length > before, "yeni madalya çerçevede görünmüyor");
                Root.style.display = DisplayStyle.None;
                (IsoCamera.I.target, IsoCamera.I.size) = (new Vector3(board.transform.position.x, 0, board.transform.position.z) + Quaternion.Euler(0, IsoCamera.I.Yaw, 0) * Vector3.forward * 2.4f, 2.2f);
                for (float t = Time.unscaledTime + 1.5f; Time.unscaledTime < t;) yield return 1;
                PlayGallery.Shot("pages_wall");
                Root.style.display = DisplayStyle.Flex;
            }
            Debug.Log($"SAYFALAR rozet {earned}, menü: {string.Join(", ", menu)}");
        }

        static void Fits(VisualElement box, string name)
        {
            PlayGallery.Shot("pages_" + name);
            if (box == null) { Problems.Add(name + ": açılmadı"); return; }
            Rect all = box.worldBound, screen = Root.worldBound;
            Check(all.xMin >= screen.xMin && all.yMin >= screen.yMin && all.xMax <= screen.xMax && all.yMax <= screen.yMax, $"{name}: ekrandan taşıyor {all}");
            foreach (var l in box.Query<Label>().ToList())
            {
                var b = l.worldBound;
                if (b.width > 0 && (b.xMax > all.xMax + 1 || b.yMax > all.yMax + 1 || b.xMin < all.xMin - 1)) { Problems.Add($"{name}: \"{l.text}\" kutudan taşıyor"); break; }
            }
            var bad = LangCheck.In(box);
            Check(bad.Count == 0, $"{name}: Türkçe yazı {string.Join(", ", bad)}");
        }
    }
}
