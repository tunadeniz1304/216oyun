using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Rakibin binası (#848): gazete, haritada satılık, alınmış, müdürlü; rapor ve sıralama. Resimler Builds/building_*.png.
    public static class RivalBuildingGallery
    {
        static Game G => Game.I;
        static Rivals Rivals => G.Find<Rivals>();
        static OldVenues Old => G.Find<OldVenues>();
        static VisualElement Card => Root.Q(className: "map-card");
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part));
        static VisualElement Button(string cls) => Card.Q(className: cls);
        static void Clear() { G.Find<Events>().Data.waiting.Clear(); RivalGallery.Clear(); RivalGallery.Close(); }

        [MenuItem("Casino/Rakip Binası Galerisi")]
        public static void Run() => PlayGallery.Run("BINA", Walk);

        static IEnumerator Walk()
        {
            KeepCard = CheckText = true;
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(2) == null, "mekâna geçilemedi"); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            ClubVenue.Furnish(G); G.Core.night = 24; G.Venue.opened = 5; Size(1280, 720); yield return 20;

            // dipte bir hafta: gazete yazar
            var harbor = Rivals.Of(District.Harbor); harbor.reputation = 12; harbor.low = RivalNumbers.LowNights - 1;
            KeepStory = true; G.SkipNight(); yield return 5;
            Check(Rivals.ForSale(District.Harbor), "satılığa çıkmadı");
            var press = G.Find<Press>(); press.Data.heard.RemoveAll(h => h.key != NewsTexts.ForSale); press.Data.printed.Clear();
            G.NextDay(); yield return 240;
            Check(Says("Liman Kahvesi"), "gazete yazmadı"); Shot("building_1_paper"); yield return 3;
            KeepStory = false; yield return 10; Clear(); yield return 5; Clear();

            var map = G.Find<CityMap>(); G.Set(Stat.Cash, 1000, "Test");
            Check(map.Open(), "harita açılmadı"); yield return 20;
            map.Select(VenueDefs.RivalPlace(District.Harbor)); yield return 20;
            Check(Says("For sale, $2,500") && Says("$1,500 short"), "satılık yazısı yok"); Shot("building_2_short"); yield return 3;
            G.Set(Stat.Cash, 30000, "Test"); yield return 10;
            foreach (var size in new[] { TextSize.Large, TextSize.Normal })
            {
                Settings.Text = size; yield return 30;
                RivalGallery.Fits(Card, "satılık " + size); Shot("building_3_sale_" + size); yield return 3;
            }
            Click(Button("old-hire")); yield return 3; Click(Button("old-hire")); yield return 20;
            Check(Old.Bought(District.Harbor) != null && G.Cash == 27500, "alınmadı: " + G.Cash);
            Check(Says("It is yours, but closed"), "alınan bina yazmıyor"); Shot("building_4_closed"); yield return 3;
            Click(Button("old-hire")); yield return 3; Click(Button("old-hire")); yield return 20;
            Check(OldVenues.ManagerOf(Old.Bought(District.Harbor)) != null, "müdür tutulmadı");
            G.CloseMap(); yield return 10; Clear(); yield return 5;

            G.SkipNight(); yield return 120;
            Check(G.Report.lines.Any(l => l.why == "Liman Kahvesi" && !l.day && l.amount > 0), "gece geliri yok"); Shot("building_5_report"); yield return 3;
            if (G.Phase == Phase.Report) G.NextDay(); yield return 20; Clear(); yield return 5; Clear();
            Check(map.Open(), "harita ikinci kez açılmadı"); yield return 20;
            map.Select(VenueDefs.RivalPlace(District.Harbor)); yield return 20;
            Check(Says("Runs without you") && Says("Last night"), "çalışan bina yazmıyor");
            foreach (var size in new[] { TextSize.Large, TextSize.Normal })
            {
                Settings.Text = size; yield return 30;
                RivalGallery.Fits(Card, "müdürlü " + size); Shot("building_6_runs_" + size); yield return 3;
            }
            G.CloseMap(); yield return 10; Clear(); yield return 5;
            Rivals.Rank(); Click(MenuButton("Ranking")); yield return 40;
            Check(Root.Query(className: "rank-row").ToList().Count == 4 && Root.Query(className: "rank-hall").ToList().Count == 2, "sıralamada çekilen rakip duruyor");
            Shot("building_7_ranking"); yield return 3;
        }
    }
}
