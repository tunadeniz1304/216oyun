using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kara Necmi'nin sözleri (#445): ısı 30, 70 ve 100 iken baskın söylentisi, sonra ısının yüksek olduğu altı gecenin raporu.
    /// Resimler Builds/necmi_*.png.
    public static class NecmiGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static VisualElement Book => Root.Q(className: "rp");

        [MenuItem("Casino/Necmi Galerisi")]
        public static void Run() => PlayGallery.Run("NECMI", Walk);

        static void Clear()
        {
            while (Events.Card != null) { if (Events.Card.result == null && Events.Card.choices.LastOrDefault(c => c.why == null) is { } open) Events.Pick(open.key); Events.Continue(); }
        }

        /// Baskının gelmeyeceği bir oyun: ısı bu kadar yüksekken baskın kartı raporun önüne geçerdi.
        static void NoRaids(int from, int to)
        {
            int night = G.Core.night;
            for (G.Core.seed = 0; G.Core.seed < 100000; G.Core.seed++)
            {
                bool quiet = true;
                for (int n = from; n <= to && quiet; n++) { G.Core.night = n; quiet = G.Dice("raid").NextDouble() >= (n < from + 3 ? .7f : .35f); }
                if (quiet) break;
            }
            G.Core.night = night;
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Set(Stat.Cash, 60000, "Test"); yield return 2;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı"); G.Set(Stat.Reputation, 70, "Test"); NoRaids(10, 20); G.Core.night = 10; yield return Quiet;
            KeepCard = true;

            var lines = new List<string>();
            foreach (int heat in new[] { 30, 70, 100 })
            {
                for (Events.Step(); Events.Card != null; Events.Step()) Clear();
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); while (G.Clock < 1) yield return 1;
                Clear(); G.Set(Stat.Heat, heat, "Test");
                Check(Events.Try("5.3") == null, $"ısı {heat}: söylenti gelmedi"); yield return Quiet;
                lines.Add(Events.Card?.line); PlayGallery.Shot($"necmi_rumour_{heat}");
                Clear(); G.SkipNight(); for (int i = 0; i < 300 && G.Phase != Phase.Report; i++) { Clear(); yield return 1; }
                G.NextDay(); yield return 5;
            }
            Check(lines.Distinct().Count() == 3, "söylentinin üç hâli aynı: " + string.Join(" / ", lines));

            var topics = new List<string>(); var said = new List<string>();
            for (int n = 0; n < 6; n++)
            {
                for (Events.Step(); Events.Card != null; Events.Step()) Clear();
                G.Set(Stat.Heat, 95, "Test"); G.SkipNight();
                for (int i = 0; i < 300 && G.Phase != Phase.Report; i++) { Clear(); yield return 1; }
                yield return Quiet;
                Check(G.Phase == Phase.Report && G.Get(Stat.Heat) >= 60, $"rapor yok ya da ısı düştü: {G.Phase}, {G.Get(Stat.Heat)}");
                if (Book == null) { Problems.Add("rapor yok"); break; }
                said.Add(Book.Q<Label>(className: "rp-line").text); topics.Add(G.Find<ReportScreen>().Data.topic);
                PlayGallery.Shot($"necmi_report_{n + 1}");
                if (n == 2) // kayıttan sonra aynı söz
                {
                    GameRunner.I.ToMenu(); yield return 5; GameRunner.I.Continue(); yield return Quiet;
                    Check(Book?.Q<Label>(className: "rp-line").text == said[^1], "kayıttan sonra sözü değişti");
                }
                G.NextDay(); yield return 5;
            }
            for (int i = 0; i < said.Count; i++) Debug.Log($"NECMI {topics[i]}: {said[i]}");
            Check(topics.Distinct().Count() >= 2, "altı sıcak gecede tek konu: " + string.Join(", ", topics));
            for (int i = 2; i < topics.Count; i++) Check(topics[i] != topics[i - 1] || topics[i] != topics[i - 2], "aynı konu üç gece sürdü: " + topics[i]);
            KeepCard = false;
        }
    }
}
