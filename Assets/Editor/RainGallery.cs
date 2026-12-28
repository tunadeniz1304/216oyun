using System.Collections;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Yağmurlu gece ve itibarla canlanan sokak (#822): aynı sokak kuru ve ıslak, itibar 20 ve 95; resimleri Builds/rain_*.png.
    public static class RainGallery
    {
        [MenuItem("Casino/Yağmur Galerisi")]
        public static void Run() => PlayGallery.Run("YAGMUR", Walk);

        static Game G => Game.I;
        static void Look(float x, float z, float size) { IsoCamera.I.target = new Vector3(x, 0, z); IsoCamera.I.size = size; }

        static IEnumerator Walk()
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                GameRunner.I.StartNew(); yield return 5;
                if (tier == 1) G.MoveIn(VenueDefs.Of(1).Make(), 1500); else Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi");
                yield return 2; if (IntroStage.I) IntroStage.I.End();
                G.Find<FirstNight>().Again(false); G.Core.seed = 560; G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 80000, "Test"); G.Set(Stat.Reputation, 20, "Test");
                if (tier == 2) ClubVenue.Furnish(G); else if (tier == 3) CasinoVenue.Furnish(G);
                else { var d = Catalog.Get("hilo").NewData(); d.x = -1; d.z = .5f; World.I.Add(d); var staff = G.Find<Staff>(); staff.Assign(staff.All[0], World.I.data.items[^1].id); }
                G.Find<Events>().Data.waiting.Clear(); yield return 30;

                Rain.Force = Sky.Clear; Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Hud.I.SetSpeed(1);
                float left = -World.I.data.room.w / 2, size = 9 + tier * 1.5f; Look(-1, 0, size); yield return 120;
                Shot($"rain_{tier}_dry"); yield return 2;
                Rain.Force = Sky.Rain; G.Set(Stat.Reputation, 95, "Test"); yield return 150; Shot($"rain_{tier}_wet"); yield return 2;
                var rain = Object.FindAnyObjectByType<Rain>(); Check(rain && rain.Amount > .99f, "yağmur başlamadı");
                Check(Object.FindAnyObjectByType<FrontQueue>().Count == FrontQueue.Most, "kuyruk uzamadı");
                // bir karenin bedeli: yağarken ve kuruyken
                var time = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 200; i++) rain.Step(.016f);
                double wet = time.Elapsed.TotalMilliseconds / 200; Debug.Log($"YAGMUR {tier}: kare başına {wet:0.000} ms"); Check(wet < .5, "yağmur kareyi yavaşlatıyor");
                Look(left - .5f, 2, 4); yield return 60; Shot($"rain_{tier}_door"); yield return 2;
                Rain.Force = null; GameRunner.I.ToMenu(); yield return 5;
            }
        }
    }
}
