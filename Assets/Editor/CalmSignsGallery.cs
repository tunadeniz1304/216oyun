using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dolu kulüp ve kumarhanede para yazıları ve balonlar (#738). Resimler Builds/calm_*.png.
    public static class CalmSignsGallery
    {
        [MenuItem("Casino/Sakin İşaretler Galerisi")]
        public static void Run() => PlayGallery.Run("SAKIN", Walk);

        static Game G => Game.I;
        static int Count(string cls, bool routine) => Root.Query(className: cls).ToList().Count(e => e.ClassListContains("routine") == routine);

        static IEnumerator Walk()
        {
            Size(1920, 1080); yield return 10;
            foreach (int tier in new[] { 2, 3 })
            {
                GameRunner.I.StartNewSlot(1, Level.Harbor); yield return 10;
                Check(G.Find<Moving>().Jump(tier) == null, "taşınmadı"); yield return 20;
                IntroStage.I.End(); G.Find<FirstNight>().EndTour(); yield return 10;
                G.Set(Stat.Cash, 90000, "Test");
                Check((tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G)) == 0, "eşyalar sığmadı"); yield return 20;
                G.Set(Stat.Reputation, 90, "Test"); G.Find<Events>().Data.waiting.Clear();
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Hud.I.SetSpeed(1); IsoCamera.I.Frame();
                while (G.Clock < 35 && G.Phase == Phase.Night) yield return 1;

                int most = 0, texts = 0; var seen = new System.Collections.Generic.HashSet<string>();
                for (int i = 0; i < 300 && G.Phase == Phase.Night; i++)
                {
                    int now = Count("bubble", true); most = Mathf.Max(most, now); var gains = Root.Query<Label>(className: "gain").ToList(); texts = Mathf.Max(texts, gains.Count); foreach (var l in gains) { seen.Add(l.text); Check(l.ClassListContains("he-gain"), l.text + ": koyu kenarlığı yok"); }
                    Check(now <= 2 * (World.I.data.rooms.Count + 1), $"{now} içki balonu"); // eskiyen ile yenisi bir an yan yana durur
                    if (i % 100 == 50) Shot($"calm_{tier}_{i / 100}");
                    yield return 1;
                }
                Debug.Log($"SAKIN mekân {tier}: en çok {most} içki balonu, {texts} para yazısı: {string.Join(" ", seen)}");
                Check(seen.All(t => Mathf.Abs(float.Parse(new string(t.Where(char.IsDigit).ToArray()))) >= FloorSigns.RoutineGain), "küçük tutar yazıldı");
                if (tier == 3) Check(texts > 0, "hiç para yazısı çıkmadı");

                var dev = Object.FindAnyObjectByType<DevMenu>();
                dev.Toggle(); yield return 6;
                Click(Root.Query<Label>().ToList().Find(l => l.text == "Crowded floor signs")?.parent); dev.Toggle();
                yield return 100; Shot($"calm_{tier}_crowded"); yield return 5;
                G.SkipNight(); yield return 5;
            }
        }
    }
}
