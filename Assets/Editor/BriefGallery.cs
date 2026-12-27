using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Gece raporunun ve mekân penceresinin özeti ile ayrıntısı (#784); resimleri Builds/brief_*.png.
    public static class BriefGallery
    {
        [MenuItem("Casino/Özet Galerisi")]
        public static void Run() => PlayGallery.Run("OZET", Walk);

        const int Quiet = 30;
        static Game G => Game.I;
        static VisualElement Book => Root.Q(className: "rp");
        static bool Shown(VisualElement e) { for (; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None) return false; return true; }
        static int Texts(VisualElement e) => e.Query<Label>().ToList().Count(l => Shown(l) && l.text.Length > 0);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            KeepCard = true; G.MoveIn(VenueDefs.Of(1).Make(), 1500); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); G.Core.night = 12;
            for (int tier = 1; tier <= 3; tier += 2)
            {
                if (tier > 1) { Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi"); yield return 5; }
                while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                Clear(); G.Set(Stat.Cash, 60000, "Test"); yield return 5;
                if (tier == 3) { CasinoVenue.Furnish(G); yield return 5; }
                foreach (var d in G.Venue.hall.items.Where(i => ItemStats.Breaks(i.type)).Take(3)) d.wear = 80;

                Click(MenuButton("Venue")); yield return Quiet;
                Shot($"brief_{tier}_venue"); int few = Texts(Root.Q(className: "vs-body")); Inside(Root.Q(className: "he-window"), "özet pencere");
                var card = Root.Query(className: "vs-value").ToList()[0]; Check(card.tooltip.Length > 20, "kartın ipucu boş");
                using (var over = PointerOverEvent.GetPooled()) { over.target = card; card.SendEvent(over); }
                yield return 5; Shot($"brief_{tier}_venue_hint");
                Click(Root.Q(className: "vs-toggle")); yield return Quiet;
                Shot($"brief_{tier}_venue_details"); int many = Texts(Root.Q(className: "vs-body")); Inside(Root.Q(className: "he-window"), "ayrıntılı pencere");
                Check(few < many, $"özet kısalmadı: {few}, {many}");
                Click(Root.Q(className: "vs-toggle")); yield return 5;
                var buy = Root.Query(className: "vs-buy").ToList().Find(b => !b.ClassListContains("off"));
                if (buy != null) { Click(buy); yield return 10; Shot($"brief_{tier}_venue_ask"); Check(Root.Query<Label>(className: "vs-why").ToList().Any(l => l.text == "This cannot be undone" && Shown(l)), "uyarı yok"); }
                Click(MenuButton("Venue")); yield return 5;

                foreach (var (stat, why, amount) in new[] { (Stat.Heat, "Loud front door", 6f), (Stat.Heat, "Security", -3f), (Stat.Satisfaction, "Comfort", 5f), (Stat.Trust, "Fair games", 2f) }) G.Add(stat, amount, why);
                foreach (var t in EventTexts.All.Take(4)) G.Core.today.solved.Add(t.title);
                for (int i = 0; i < 50 && !G.SkipNight(); i++) Clear();
                yield return Quiet;
                if (G.Report.heard.Count == 0) Debug.Log("OZET: bu gece şikâyet yok");
                Shot($"brief_{tier}_report"); few = Texts(Book); Inside(Book, "özet rapor");
                Check(!Book.Query<Label>(className: "rp-why").ToList().Any(Shown) || new ReportSheet(G.Report).income.Count == 0, "özette açıklama satırı var");
                Click(Book.Q(className: "rp-opens")); yield return 5; Shot($"brief_{tier}_report_one");
                Check(Book.Query(className: "rp-fold").ToList().Count(f => f.ClassListContains("rp-open")) == 1, "satır yalnız kendini açmadı");
                Click(Book.Q(className: "rp-more-btn")); yield return Quiet;
                Shot($"brief_{tier}_report_details"); many = Texts(Book); Inside(Book, "ayrıntılı rapor");
                Check(few < many, $"rapor kısalmadı: {few}, {many}"); Debug.Log($"OZET OLCU {tier}: rapor {few}/{many} yazı");
                Click(Book.Q(className: "rp-more-btn")); yield return 5;
                Click(Book.Q(className: "rp-next")); yield return 5; Clear();
            }
        }

        static void Inside(VisualElement e, string name)
        {
            var (b, s) = (e.worldBound, Root.worldBound);
            Check(b.yMin >= s.yMin && b.yMax <= s.yMax && b.xMin >= s.xMin && b.xMax <= s.xMax, $"{name} taşıyor {b}");
        }

        static void Clear()
        {
            var events = G.Find<Events>();
            while (events.Card != null)
            {
                var open = events.Card.result == null ? events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) events.Pick(open.key);
                events.Continue();
            }
        }
    }
}
