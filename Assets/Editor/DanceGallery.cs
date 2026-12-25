using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kulübün gecesi (#606): DJ kabininde çalıyor, pistte dans ediliyor, iki loca ve sehpaları farklı. Bütün gece sayar.
    /// Resimler Builds/dance_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class DanceGallery
    {
        [MenuItem("Casino/Dans Pisti Galerisi")]
        public static void Run() => PlayGallery.Run("DANS", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static void Shot(string name) => PlayGallery.Shot("dance_" + name);
        static Vector3 At(string type) => W.items.Values.First(p => p.data.type == type).transform.position;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 90000, "Test");
            yield return 2;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            foreach (var p in W.items.Values) Check(W.CanPlace(p.data, out var why), $"{p.data.type} iç içe: {why}");
            G.Find<Events>().Data.waiting.Clear();
            Size(1600, 900);
            TycoonHud.I.CloseWindow();
            for (var e = Wait(4); e.MoveNext();) yield return e.Current;
            var (club, visits) = (G.Find<ClubNight>(), G.Find<RoomVisits>());
            Check(club.Playing == 0 && visits.Dancing == 0, "gündüz DJ ya da dansçı var");
            Root.style.display = DisplayStyle.None;
            for (var e = Near("day_dj", At("dj") + new Vector3(0, .8f, -.4f), 2.6f); e.MoveNext();) yield return e.Current;

            G.Set(Stat.Reputation, 85, "Test");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            float next = 20, busy = 0, all = 0; int most = 0, shot = 0;
            while (G.Phase == Phase.Night && G.Clock < 78)
            {
                int now = visits.Dancing;
                most = Mathf.Max(most, now);
                if (G.Clock > 14) { all += Sim.Dt; if (now >= 2) busy += Sim.Dt; Check(club.Playing == 1, "DJ yok"); }
                if (G.Clock > next && shot < 4)
                {
                    next += 12;
                    string n = "night" + shot++;
                    for (var e = Near(n + "_floor", At("dancepad") + new Vector3(0, .6f, .6f), 2.9f); e.MoveNext();) yield return e.Current;
                    if (shot == 1)
                    {
                        for (int i = 0; i < 4; i++) for (var e = Near($"dj{i}", At("dj") + new Vector3(0, 1, -.4f), 1.5f, .7f); e.MoveNext();) yield return e.Current;
                        for (var e = Near("booths", At("dj") + new Vector3(0, .6f, -.5f), 3f); e.MoveNext();) yield return e.Current;
                    }
                    if (shot == 2) { IsoCamera.I.Frame(); for (var e = Wait(1.5f); e.MoveNext();) yield return e.Current; Shot("hall"); }
                }
                yield return 1;
            }
            Debug.Log($"DANS en çok {most} kişi, gecenin {busy / Mathf.Max(1, all):P0} süresinde en az iki dansçı, {G.Find<NightShift>().Sim?.Guests.Count} müşteri");
            Check(most >= 3, "pistte en çok " + most); Check(busy > all * .8f, "pist çoğu zaman boş");
            Root.style.display = DisplayStyle.Flex;
            G.SkipNight();
            yield return 10;
            Check(club.Playing == 0 && visits.Dancing == 0, "gece bitti, DJ ya da dansçı kaldı");
        }

        static IEnumerator Near(string name, Vector3 at, float size, float wait = 1.2f)
        {
            (IsoCamera.I.target, IsoCamera.I.size) = (at, size);
            for (var e = Wait(wait); e.MoveNext();) yield return e.Current;
            Shot(name);
        }
        static IEnumerator Wait(float seconds) { for (float t = Time.unscaledTime + seconds; Time.unscaledTime < t;) yield return 1; }
    }
}
