using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Yalnız slot dolu kumarhanede makaraların bedeli (#442): 1080p, salonun hepsi ekranda.
    public static partial class SlotGallery
    {
        static Game G => Game.I;
        static World W => World.I;

        public static void Speed() => PlayGallery.Run("SLOT HIZ", Measure);

        /// Boş kumarhaneye sığdığı kadar slot sırası koyar.
        static IEnumerator Enter(int rows, int length)
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 90000, "Test"); yield return 5;
            for (int i = 0; i < rows; i++)
            {
                var d = Catalog.Get("slot").NewData(); d.len = length; d.variant = i % 5;
                if (!ItemShop.FindSpot(W, d)) break;
                W.Add(d);
            }
            G.Set(Stat.Reputation, 100, "Test"); G.Find<Events>().Data.waiting.Clear(); yield return 20;
        }

        static IEnumerator Measure()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            for (var e = Enter(12, 7); e.MoveNext();) yield return e.Current;
            G.Find<CityNights>().Data.holiday = G.Night;
            Size(1920, 1080);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Sim.Speed = 3;
            while (G.Clock < 34 && G.Phase == Phase.Night) yield return 1;
            Sim.Speed = 1;
            IsoCamera.I.Frame();
            for (int i = 0; i < 4; i++)
            {
                var seats = W.items.Values.Where(p => p.data.type == "slot").SelectMany(p => p.seats).ToList();
                for (var e = ClubGallery.Sample($"slot salonu, {seats.Count} makine, {seats.Count(s => s.user && s.user.Seated)} oynayan, {Crowd.I.all.Count} insan"); e.MoveNext();) yield return e.Current;
            }
        }
    }
}
