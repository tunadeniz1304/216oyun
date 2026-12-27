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

        /// Dört figür farklı boy ve kiloda beş kişide, DJ'in elleri yakından (#767). Resimler Builds/moves_*.png, yan yana kareler Builds/moves/*.png.
        [MenuItem("Casino/Dans Figürleri")]
        public static void Moves() => PlayGallery.Run("FIGUR", Figures);
        static readonly string[] Cast = { "regular", "guest_ece", "whale_sait", "tourist_lale", "local_dursun" };

        static IEnumerator Figures()
        {
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 90000, "Test");
            yield return 2;
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Find<Events>().Data.waiting.Clear();
            Size(1600, 900);
            TycoonHud.I.CloseWindow();
            G.Set(Stat.Reputation, 0, "Test");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            for (var e = Wait(3); e.MoveNext();) yield return e.Current;
            Root.style.display = DisplayStyle.None;
            System.IO.Directory.CreateDirectory("Builds/moves");

            var pad = At("dancepad"); var people = new System.Collections.Generic.List<PersonBody>();
            for (int i = 0; i < Cast.Length; i++)
            {
                var l = Look.For(Role.Guest); l.figure = Cast[i]; l.role = Role.Guest;
                var b = new GameObject("Dancer " + Cast[i]).AddComponent<PersonBody>();
                b.transform.SetPositionAndRotation(pad + new Vector3((i - 2) * .75f, 0, (i % 2) * .5f - .2f), Quaternion.Euler(0, 180, 0));
                b.Init(l); b.act = Act.Look; people.Add(b);
                DanceMove.Of(b, () => true, 0);
            }
            Hud.I.SetSpeed(1);
            float from = G.Clock;
            for (int n = 0; n < 200; n++)
            {
                while (G.Clock < from + n * .1f) yield return 1;
                Close($"moves/film_{n:000}", pad + Vector3.up * .55f, new Vector3(.5f, .75f, -3.6f), 1000, 460);
                if (n % 15 == 0) Close($"moves/feet_{n / 5:00}", pad + Vector3.up * .2f, new Vector3(.3f, .35f, -2.6f), 1400, 420);
            }
            foreach (var b in people) Object.Destroy(b.gameObject);
            var dj = At("dj"); from = G.Clock;
            for (int n = 0; n < 24; n++)
            {
                while (G.Clock < from + n * .5f) yield return 1;
                Close($"moves/dj_{n:00}", dj + new Vector3(0, 1.05f, -.3f), new Vector3(1.1f, 1.5f, -2.1f), 640, 520);
            }
            Close("moves_dj_top", dj + new Vector3(0, 1, -.3f), new Vector3(.01f, 2.4f, -.4f), 800, 600);
            Root.style.display = DisplayStyle.Flex;
        }

        /// Oyunun kamerasına dokunmadan yakından çeker.
        static void Close(string name, Vector3 look, Vector3 from, int w, int h)
        {
            var cam = new GameObject("DanceCamera").AddComponent<Camera>(); cam.CopyFrom(Camera.main);
            cam.orthographic = false; cam.fieldOfView = 34; cam.nearClipPlane = .3f; cam.farClipPlane = 60; cam.rect = new Rect(0, 0, 1, 1);
            cam.transform.position = look + from; cam.transform.LookAt(look);
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = old;
            System.IO.File.WriteAllBytes($"Builds/{name}.png", tex.EncodeToPNG());
            cam.targetTexture = null; Object.Destroy(cam.gameObject); Object.Destroy(rt); Object.Destroy(tex);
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
