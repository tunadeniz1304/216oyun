using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dans pistinin ve DJ'in sesi (#649) gerçek gecede: 1x ve 3x hızda dakikada kaç kez duyuldu; gündüz, duraklatınca, ses kapalıyken ve gece atlanırken susuyor mu?
    /// Bütün sesleri Builds/sounds içine de yazar. Komut satırından -quit olmadan çalıştırılır.
    public static class DanceSoundGallery
    {
        [MenuItem("Casino/Dans Sesleri Galerisi")]
        public static void Run() => PlayGallery.Run("DANSSES", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static readonly List<(string sound, float at)> heard = new();
        static void Hear(string sound) => heard.Add((sound, Time.unscaledTime));
        static int Count(string sound) => heard.Count(h => h.sound == sound);
        static int Ours => Count("step") + Count("vinyl");
        static Vector3 At(string type) => W.items.Values.First(p => p.data.type == type).transform.position;

        static IEnumerator Walk()
        {
            SoundGallery.Export();
            Sfx.Heard += Hear;
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 90000, "Test");
            yield return 2;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            TycoonHud.I.CloseWindow();
            Look();
            heard.Clear();
            for (var e = Wait(5); e.MoveNext();) yield return e.Current;
            Check(Ours == 0, "gündüz dans ya da DJ sesi var");

            foreach (int speed in new[] { 1, 3 })
            {
                float took = 0, start = 0; int steps = 0, vinyls = 0, all = 0; var gaps = new List<float>();
                for (int night = 0; night < 5 && took < 60; night++)
                {
                    G.Set(Stat.Reputation, 85, "Test");
                    G.Set(Stat.Heat, 0, "Test");
                    Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
                    var visits = G.Find<RoomVisits>();
                    while (G.Phase == Phase.Night && (visits.Dancing < 2 || G.Find<ClubNight>().Playing == 0)) { Look(); Hud.I.SetSpeed(3); yield return 1; }
                    if (night == 0)
                    {
                        Sim.Paused = true;
                        yield return 2;
                        heard.Clear();
                        for (var e = Wait(8); e.MoveNext();) yield return e.Current;
                        Check(Ours == 0, "duraklatınca susmadı");
                        Sim.Paused = false;
                    }
                    Hud.I.SetSpeed(speed);
                    heard.Clear();
                    start = Time.unscaledTime;
                    while (G.Phase == Phase.Night && took + Time.unscaledTime - start < 60) { Look(); if (Sim.Speed != speed && Sim.Speed > 0) Hud.I.SetSpeed(speed); yield return 1; }
                    took += Time.unscaledTime - start;
                    (steps, vinyls, all) = (steps + Count("step"), vinyls + Count("vinyl"), all + heard.Count);
                    var at = heard.Where(h => h.sound == "step").Select(h => h.at).ToArray();
                    gaps.AddRange(at.Skip(1).Zip(at, (b, a) => b - a));
                    if (took >= 60 && speed == 1) for (var e = Silent(); e.MoveNext();) yield return e.Current;
                    heard.Clear();
                    G.SkipNight();
                    Check(Ours == 0, "gece atlanırken ses var");
                    yield return 10;
                    G.NextDay();
                    yield return 10;
                }
                Debug.Log($"DANSSES {speed}x, {took:0} saniye: adım dakikada {steps * 60 / took:0.0}, plak dakikada {vinyls * 60 / took:0.0}, bütün sesler {all * 60 / took:0}; adım aralığı {(gaps.Count > 0 ? $"{gaps.Min():0.0}-{gaps.Max():0.0}" : "-")} sn");
                Check(took > 30, speed + "x yeterince dinlenemedi");
                Check(steps > 0 && vinyls > 0, speed + "x: adım ya da plak hiç duyulmadı");
                Check(steps * 60 / took <= 20 && vinyls * 60 / took <= 10, speed + "x: çok sık");
                Check(gaps.All(x => x > 2.9f), speed + "x: adımlar üst üste");
            }
            Sfx.Heard -= Hear;
        }

        /// Ses kapalıyken hiçbir hoparlör bu sesleri çalmaya başlamaz.
        static IEnumerator Silent()
        {
            bool was = Sfx.Muted;
            Sfx.Muted = true;
            for (var e = Wait(2); e.MoveNext();) yield return e.Current; // sürenler bitsin
            int played = 0;
            for (float t = Time.unscaledTime + 8; Time.unscaledTime < t && G.Phase == Phase.Night;)
            {
                Look();
                played += Object.FindFirstObjectByType<Sfx>().GetComponents<AudioSource>().Count(s => s.isPlaying && s.clip && s.clip.name is ("step" or "vinyl"));
                yield return 1;
            }
            Check(played == 0, "ses kapalıyken çaldı");
            Sfx.Muted = was;
        }

        /// Kamera pistle kabinin arasında, yakın.
        static void Look() => (IsoCamera.I.target, IsoCamera.I.size) = ((At("dancepad") + At("dj")) / 2, 4);
        static IEnumerator Wait(float seconds) { for (float t = Time.unscaledTime + seconds; Time.unscaledTime < t;) yield return 1; }
    }
}
