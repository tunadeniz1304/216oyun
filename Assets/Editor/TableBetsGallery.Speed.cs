using System.Collections;
using Casino.Tycoon;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dolu kumarhanede masaların bedeli (#441): aynı gece, 1080p, salonun hepsi ekranda.
    public static partial class TableBetsGallery
    {
        static Game G => Game.I;

        public static void Speed() => PlayGallery.Run("MASA HIZ", Measure);

        static IEnumerator Enter()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 90000, "Test"); yield return 5;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Reputation, 100, "Test"); G.Find<Events>().Data.waiting.Clear(); yield return 20;
        }

        static IEnumerator Measure()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            for (var e = Enter(); e.MoveNext();) yield return e.Current;
            G.Find<CityNights>().Data.holiday = G.Night;
            Size(1920, 1080);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Sim.Speed = 3;
            while (G.Clock < 34 && G.Phase == Phase.Night) yield return 1;
            IsoCamera.I.Frame();
            for (int i = 0; i < 4; i++)
            {
                Sim.Speed = i < 2 ? 0 : 1; // önce donuk, sonra yürüyen salon
                for (var e = ClubGallery.Sample($"{(i < 2 ? "donuk" : "yürüyen")} kumarhane, {Crowd.I.all.Count} insan"); e.MoveNext();) yield return e.Current;
            }
        }
    }
}
