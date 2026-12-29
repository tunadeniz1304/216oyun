using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Oyunu 60. geceye götürür, kariyer özetini açar, 61. geceyi oynar; baskınla biten oyunun özetini de gezer. Resimleri Builds/career_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class CareerGallery
    {
        [MenuItem("Casino/Kariyer Galerisi")]
        public static void Run() => PlayGallery.Run("KARIYER", Walk);

        const int Quiet = 30;
        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static CareerBook Career => G.Find<CareerBook>();
        static void Shot(string name) => PlayGallery.Shot("career_" + name);
        static VisualElement Page => Root.Q(className: "career");
        static VisualElement Window => Root.Q(className: "career-window");
        static VisualElement Paper(string text) => Page?.Query(className: "paper-btn").ToList().Find(b => b.Q<Label>().text == text);
        static VisualElement Menu(string start) => Root.Query(className: "menu").ToList().Find(m => m.Q<Label>().text.StartsWith(start));
        static VisualElement Dev(string text) => Root.Query(className: "he-dev-btn").ToList().Find(b => b.Q<Label>().text == text);
        static string Row(VisualElement at, string name) => at?.Query(className: "rp-row").ToList().Find(r => r.Q<Label>(className: "rp-name").text.StartsWith(name))?.Q<Label>(className: "rp-num").text;

        static IEnumerator Walk()
        {
            // ---------- 1. mekân, F1 ile son geceye ----------
            for (var e = Start(); e.MoveNext();) yield return e.Current;
            Check(MenuButton("Career") == null, "Career düğmesi 60. geceden önce var");
            KeepCard = true;
            Clear();
            Check(Events.Try("2.6") == null, "komşu gelmedi");
            Events.Pick("gift");
            Clear();
            KeepCard = false;
            var dev = Object.FindAnyObjectByType<DevMenu>();
            dev.Toggle();
            yield return 5;
            Click(Dev($"Go to night {Tuning.Nights}"));
            dev.Toggle();
            yield return Quiet;
            Check(G.Night == Tuning.Nights, $"son geceye gidilmedi: {G.Night}");
            G.SkipNight();
            yield return Quiet;
            Click(Root.Q(className: "rp-next"));
            yield return Quiet;
            Check(G.Phase == Phase.Over && G.Ending == Game.NightsDone, $"özet açılmadı: {G.Phase} {G.Ending}");
            Fits("1_first_venue");
            Check(Row(Page, "Back room") == "Your place" && Paper("Keep playing") != null, "özet eksik");
            Check(Paper("Try again") == null, "60. gecede ikinci şans düğmesi var");

            // ---------- menüye çık, kayıttan aynı özet ----------
            string profit = Page.Q<Label>(className: "rp-total").text;
            Click(Paper("Main menu"));
            yield return Quiet;
            Check(G == null && Menu("Continue") != null, "ana menüde devam yok");
            GameRunner.I.Continue();
            yield return Quiet;
            Check(G.Phase == Phase.Over && Page?.Q<Label>(className: "rp-total").text == profit, "kayıttan aynı özet gelmedi");

            // ---------- 61. gece ----------
            Click(Paper("Keep playing")); yield return 5;
            Click(Root.Q(className: "sv-confirm")); // veda gecesi oynanmadı: önce sorar (#1155)
            yield return Quiet * 2;
            Check(G.Phase == Phase.Day && G.Night == Tuning.Nights + 1, $"61. gün gelmedi: {G.Phase} {G.Night}");
            Shot("2_day_61");
            Click(MenuButton("Career"));
            yield return Quiet;
            Shot("2_window");
            Inside(Window, "2_window");
            Check(Window != null && Row(Window, "Cash") != null, "özet penceresi açılmadı");
            Click(Window?.Q(className: "x"));
            yield return 5;
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(G.Night == 61 && Root.Query(className: "he-menu").ToList().Count(b => b.name == "Career") == 1, "kayıttan dönünce Career düğmesi yok");
            KeepCard = true;
            Clear();
            KeepCard = false;
            Check(G.OpenNight(), "61. gece açılmadı: " + G.WhyClosed());
            yield return 60;
            Check(G.Phase == Phase.Night && G.Night == 61, "61. gece sürmüyor");
            Shot("2_night_61");
            G.SkipNight();
            yield return Quiet;
            Click(Root.Q(className: "rp-next"));
            yield return Quiet;
            Check(G.Phase == Phase.Day && G.Night == 62, $"62. gün gelmedi: {G.Phase} {G.Night}");

            // ---------- büyük kariyer: üç mekân, borç, uzun yazılar, iki ekran boyu ----------
            for (int tier = 2; tier <= 3; tier++)
            {
                G.Set(Stat.Cash, 60000, "Test");
                G.OpenMap();
                Check(G.MoveIn(VenueDefs.Of(tier).Make(), 0), tier + ". mekâna girilmedi");
                while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                yield return Quiet;
                G.SkipNight();
                yield return Quiet;
                G.NextDay();
                yield return Quiet;
            }
            G.Find<Goals>().Force(Goals.NumberOne);
            G.Find<Debt>().Borrow(Lender.Shark, 20000);
            G.Core.career.profit = 1234567;
            G.Core.career.bestNight = 98765;
            G.Count("guests", 23456);
            foreach (var t in new[] { Trait.Greedy, Trait.Bold, Trait.Careful, Trait.Fair, Trait.Generous }) for (int i = 0; i < 20 - (int)t * 2; i++) { G.Count("picked " + t); G.Count("offered " + t); }
            G.GameOver(Game.NightsDone);
            yield return Quiet;
            Fits("3_king");
            Check(Page.Q<Label>(className: "rp-title").text == "King of the Harbor" && Row(Page, "Still owed") != null, "unvan ya da borç yok");
            Size(1920, 1080);
            yield return Quiet;
            Fits("3_king_1080");
            Size(1280, 720);
            yield return 5;

            // ---------- baskınla biten oyun ----------
            GameRunner.I.ToMenu();
            yield return 5;
            for (var e = Start(); e.MoveNext();) yield return e.Current;
            G.SkipNight();
            yield return Quiet;
            G.NextDay();
            yield return Quiet;
            KeepCard = true;
            Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return 10;
            Clear();
            G.Set(Stat.Cash, 0, "Test");
            Check(Events.Try("5.4") == null, "baskın gelmedi");
            yield return Quiet;
            Check(Events.Card?.stuck == true, "baskından çıkış var");
            Events.Continue();
            yield return Quiet;
            KeepCard = false;
            Check(G.Phase == Phase.Over && G.Ending == Police.Ending, $"baskın bitirmedi: {G.Phase} {G.Ending}");
            Fits("4_raid");
            Check(Paper("Try again") != null, "ikinci şans düğmesi yok");
            Check(Paper("Keep playing") == null && Page.Q<Label>(className: "cr-reason").text.Contains("raided") && Page.Q(className: "cr-reason").ClassListContains("lost"), "kaybedilen oyun sürüyor görünüyor");
            Click(Paper("Main menu"));
            yield return Quiet;
            Shot("4_menu");
            Check(Menu("How it ended") != null, "ana menüde özet satırı yok");
            Click(Menu("How it ended"));
            yield return Quiet;
            Check(G?.Phase == Phase.Over && Page != null, "kaybedilen oyunun özeti yeniden açılmadı");

            // ---------- ikinci şans: kulübün ilk sabahına dönülür, bir kez ----------
            GameRunner.I.ToMenu();
            yield return 5;
            for (var e = Start(); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Cash, 60000, "Test");
            G.OpenMap();
            Check(G.MoveIn(VenueDefs.Of(2).Make(), 6000), "kulübe girilmedi");
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            int night = G.Night, cash = G.Cash, items = G.Venue.hall.items.Count;
            var extra = Catalog.Get("hilo").NewData();
            Check(ItemShop.FindSpot(W, extra), "kulüpte masa için yer yok");
            W.Add(extra);
            yield return 5;
            Check(G.Venue.hall.items.Count == items + 1, "masa kulübe konmadı");
            for (int i = 0; i < 2; i++) { G.SkipNight(); yield return Quiet; G.NextDay(); yield return Quiet; }
            Lose(dev);
            yield return Quiet;
            Fits("5_club_lost");
            Click(Paper("Try again"));
            yield return Quiet;
            Check(G.Phase == Phase.Day && G.Night == night && G.Cash == cash && G.Venue.tier == 2 && W.data == G.Venue.hall && W.data.items.Count == items, $"kulübün ilk sabahı gelmedi: {G.Phase}, gece {G.Night}/{night}, kasa {G.Cash}/{cash}, eşya {W.data.items.Count}/{items}");
            Check(Page == null, "son ekran kapanmadı");
            Shot("5_club_again");
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(G.Phase == Phase.Day && G.Night == night && G.Core.retried, "kullanılan hak kayda geçmedi");
            G.SkipNight();
            yield return Quiet;
            G.NextDay();
            yield return Quiet;
            Check(G.Phase == Phase.Day && G.Night == night + 1, $"dönülen oyun sürmüyor: {G.Phase} {G.Night}");
            Lose(dev);
            yield return Quiet;
            Fits("5_club_lost_twice");
            Check(G.Phase == Phase.Over && Paper("Try again") == null && Paper("Main menu") != null, "ikinci kayıpta düğme var");
        }

        // ---------- yardımcılar ----------
        /// F1 menüsünden baskınla kaybeder.
        static void Lose(DevMenu dev)
        {
            Clear();
            dev.Toggle();
            Click(Dev("Lose to a raid"));
        }

        /// Yeni oyun: 1. mekân, bir masa, bir krupiye, iki gece.
        static IEnumerator Start()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            var d = Catalog.Get("hilo").NewData();
            Check(ItemShop.FindSpot(W, d), "masa için yer yok");
            W.Add(d);
            G.Find<Staff>().Assign(G.Find<Staff>().All[0], W.data.items.First(i => i.type == "hilo").id);
            G.SkipNight();
            yield return 5;
            G.NextDay();
            yield return Quiet;
            Click(Root.Q(className: "bl")?.Q(className: "btn")); // dükkânı kapat
        }

        static void Fits(string name)
        {
            Shot(name);
            if (Page == null) { Problems.Add($"{name}: özet yok"); return; }
            Inside(Page, name);
            var buttons = Page.Q(className: "cr-buttons").worldBound;
            Check(buttons.yMax <= Page.worldBound.yMax + 1, $"{name}: düğmeler defterin dışında {buttons}");
            foreach (var col in new[] { "rp-money", "rp-side" })
            {
                var last = Page.Q(className: col).Children().Last().worldBound;
                Check(last.yMax <= buttons.yMin + 1, $"{name}: {col} düğmelere taşıyor {last.yMax:0} > {buttons.yMin:0}");
            }
            var bad = LangCheck.In(Page);
            Check(bad.Count == 0, $"{name}: Türkçe yazı {string.Join(", ", bad)}");
        }

        static void Inside(VisualElement e, string name)
        {
            if (e == null) return;
            var screen = Root.worldBound;
            var b = e.worldBound;
            Check(b.xMin >= screen.xMin && b.yMin >= screen.yMin && b.xMax <= screen.xMax && b.yMax <= screen.yMax, $"{name}: ekrandan taşıyor {b}");
        }

        static void Clear()
        {
            while (Events.Card != null)
            {
                var open = Events.Card.result == null ? Events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) Events.Pick(open.key);
                Events.Continue();
            }
        }
    }
}
