using System.Collections;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Bütün pencereler üç mekânda, normal ve büyük yazıyla (#847): zemin aynı, ince kenar mekâna göre. Resimler Builds/window_*.png.
    public static class WindowLookGallery
    {
        [MenuItem("Casino/Pencere Galerisi")]
        public static void Run() => PlayGallery.Run("PENCERELER", Walk);

        static readonly string[] Names = { "Staff", "Rooms", "Venue", "Loans", "Ranking", "Stats" };

        static IEnumerator Walk()
        {
            var size = Settings.Text;
            GameRunner.I.StartNew(); yield return 5;
            for (int tier = 1; tier <= 3; tier++)
            {
                if (tier == 1) Game.I.MoveIn(VenueDefs.Of(1).Make(), 1500); else Game.I.Find<Moving>().Jump(tier);
                yield return 5;
                while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                Game.I.Find<FirstNight>().Again(false);
                yield return 30;
                foreach (var text in new[] { TextSize.Normal, TextSize.Large })
                {
                    Settings.Text = text; yield return 10;
                    foreach (var name in Names)
                    {
                        TycoonHud.I.CloseWindow(); yield return 2;
                        TycoonHud.I.Press(name); yield return 8;
                        Check(TycoonHud.I.WindowOpen, $"{tier}: {name} açılmadı");
                        var window = Root.Q("window")?.Q(className: "he-window");
                        if (window != null) Check(Root.worldBound.Contains(window.worldBound.min) && Root.worldBound.Contains(window.worldBound.max), $"{tier} {text}: {name} ekrandan taşıyor");
                        Shot($"window_{name}_{tier}_{text}"); yield return 3;
                    }
                    TycoonHud.I.CloseWindow();
                }
            }
            Settings.Text = size;
            PauseMenu.I.OpenSettings(); yield return 10;
            Shot("window_Settings"); yield return 3;
        }
    }
}
