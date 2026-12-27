using System.Collections;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Müzik (#846): boş klasörde sessizlik, geçiş, menüde, kartta ve karanlıkta kısılma, ayar satırı. Resimler Builds/music_*.png.
    public static class MusicGallery
    {
        static Game G => Game.I;

        [MenuItem("Casino/Müzik Galerisi")]
        public static void Run() => PlayGallery.Run("MUZIK", Walk);

        static IEnumerator Until(System.Func<bool> ok, float seconds, string fault)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!ok() && Time.realtimeSinceStartup < end) yield return 1;
            Check(ok(), fault);
        }

        static IEnumerator Walk()
        {
            KeepCard = CheckText = true;
            GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            yield return 20; RivalGallery.Clear(); RivalGallery.Close(); G.Find<Events>().Data.waiting.Clear(); yield return 10;
            var m = Object.FindFirstObjectByType<HallMusic>();
            Check(m, "müzik kurulmadı");
            Check(m.Count > 0 || m.Playing == null, "boş klasörde ses var");

            m.Test(true); yield return 5;
            Check(m.Count == 2 && m.Playing != null, "deneme ezgisi çalmadı");
            for (var e = Until(() => m.Loud > .99f, 6, "ses açılmadı: " + m.Loud); e.MoveNext();) yield return e.Current;
            string first = m.Playing;
            Check(m.GetComponents<AudioSource>().Length == 2, "iki kaynak yok");
            for (var e = Until(() => m.Playing != first, 20, "sıradaki şarkıya geçmedi"); e.MoveNext();) yield return e.Current;
            int on = 0; foreach (var s in m.GetComponents<AudioSource>()) if (s.isPlaying) on++;
            Check(on == 2, "geçişte iki şarkı birlikte duyulmadı");

            PauseMenu.I.OpenSettings();
            for (var e = Until(() => m.Loud <= HallMusic.Low + .01f, 4, "menüde kısılmadı: " + m.Loud); e.MoveNext();) yield return e.Current;
            foreach (var size in new[] { TextSize.Large, TextSize.Normal })
            {
                Settings.Text = size; yield return 30;
                Shot("music_settings_" + size); yield return 3;
            }
            PauseMenu.I.Close();
            for (var e = Until(() => m.Loud > .99f, 4, "menüden sonra açılmadı"); e.MoveNext();) yield return e.Current;

            Check(G.Find<Events>().Try("8.4") == null, "kart açılmadı");
            for (var e = Until(() => m.Loud <= HallMusic.Low + .01f, 4, "kartta kısılmadı: " + m.Loud); e.MoveNext();) yield return e.Current;
            RivalGallery.Clear(); RivalGallery.Close(); yield return 5;
            G.LightsOff = true;
            for (var e = Until(() => m.Loud <= 0, 3, "karanlıkta susmadı"); e.MoveNext();) yield return e.Current;
            G.LightsOff = false; yield return 5;
            m.Test(false); yield return 5;
        }
    }
}
