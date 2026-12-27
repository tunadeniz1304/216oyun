using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Yeni arayüzün simgeleri çuha üstünde, büyük ve düğme boyunda; yüz ve terazi üst çubukta (#818). Resimler Builds/newicons_*.png.
    public static class NewIconsGallery
    {
        [MenuItem("Casino/Yeni Simge Galerisi")]
        public static void Run() => PlayGallery.Run("SIMGE", Walk);

        static Game G => Game.I;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            KeepCard = true; G.MoveIn(VenueDefs.Of(1).Make(), 1500); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); G.Core.night = 12;
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            yield return 40;
            foreach (var (joy, trust) in new[] { (15, 15), (50, 50), (90, 90) })
            {
                G.Set(Stat.Satisfaction, joy, "Test"); G.Set(Stat.Trust, trust, "Test"); yield return 160; // değişim parlaması geçsin
                Shot($"newicons_bar_{joy}"); yield return 2;
            }
            var sheet = new VisualElement { style = { position = Position.Absolute, left = 460, top = 200, width = 1000, flexDirection = FlexDirection.Row, flexWrap = Wrap.Wrap, backgroundColor = (Color)new Color32(0x1D, 0x46, 0x37, 0xFF), paddingLeft = 20, paddingTop = 20 } };
            for (var i = Ico.Map; i <= Ico.Paint; i++)
            {
                Check(Icon.TextureOf(i) != null, i + " resmi yok");
                sheet.Add(new Icon(i, 120)); sheet.Add(new Icon(i, 34) { style = { marginRight = 40, marginTop = 40 } });
            }
            Root.Add(sheet); yield return 10; Shot("newicons_sheet"); yield return 2;
            sheet.RemoveFromHierarchy();
        }
    }
}
