using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Gazetenin "Tonight" köşesi (#841): en kısa haber, en uzun haber ve kasa ipucu; iki yazı boyunda. Resimler Builds/tonight_*.png.
    public static class TonightNewsGallery
    {
        static Game G => Game.I;

        [MenuItem("Casino/Gazete Tonight Galerisi")]
        public static void Run() => PlayGallery.Run("TONIGHT", Walk);

        static IEnumerator Walk()
        {
            KeepStory = true; Size(1280, 720);
            foreach (var size in new[] { TextSize.Normal, TextSize.Large })
                foreach (string key in new[] { "payday", "fog", NewsTexts.Vault })
                {
                    Settings.Text = size; GameRunner.I.StartNew(); yield return 5;
                    Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 3; IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour(); ClubVenue.Furnish(G);
                    G.Core.night = 12; G.Venue.opened = 5; G.Set(Stat.Cash, 20000, "Test"); G.Set(Stat.Reputation, 60, "Test");
                    var press = G.Find<Press>(); press.Tell(NewsTexts.Visit(District.Market, true, false), "Kadife Kulüp"); // başlığı iki satır
                    yield return 5; G.SkipNight(); if (G.Phase == Phase.Report) G.NextDay();
                    Check(press.Fresh != null && press.Tonight != null, "gazete ya da köşesi yok"); if (press.Fresh == null) yield break;
                    press.Data.tonight = new Press.Tip { key = key, night = G.Night, real = true };
                    PaperView.I.Close(); press.Data.fresh = true; // bu haberle yeniden açılır
                    yield return 260;
                    var text = Root.Query<Label>(className: "np-tonight-text").First(); Check(text != null && text.text == press.Tonight.text, key + " köşede yazmıyor");
                    var button = Root.Q(className: "np-next")?.worldBound; Check(button is { } b && b.yMax <= Root.worldBound.yMax + 1, $"{size} {key}: Continue ekranın dışında: {button}");
                    var sheet = Root.Q(className: "np-tonight")?.parent?.worldBound; Check(sheet is { } s && s.yMin >= -1 && s.yMax <= Root.worldBound.yMax + 1, $"{size} {key}: gazete sığmıyor: {sheet}");
                    Shot($"tonight_{size}_{key}"); yield return 3; PaperView.I.Close(); yield return 5;
                }
            Settings.Text = TextSize.Normal;
        }
    }
}
