using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Rulet topu ve duvar saati (#422): dolu rulette bir atışın dokuz karesi, boş rulet, hız ve duraklatma, saatin üst çubukla aynı oluşu.
    /// Resimler Builds/spin_*.png.
    public static class SpinGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static World W => World.I;

        [MenuItem("Casino/Rulet ve Saat Galerisi")]
        public static void Run() => PlayGallery.Run("RULET", Walk);
        static void Shot(string name) => PlayGallery.Shot("spin_" + name);
        static float Turn(PlacedItem p) => p.transform.Find("Model/wheel").localEulerAngles.y;

        static IEnumerator Walk()
        {
            // ---------- 1. mekân: saat ----------
            GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 9000, "Test");
            var d = Catalog.Get("hilo").NewData(); d.x = -1; d.z = .5f; W.Add(d);
            G.Find<Staff>().Assign(G.Find<Staff>().All[0], W.data.items[^1].id); yield return 20;
            var clock = W.items.Values.First(p => p.data.type == "clock");
            Check(Mathf.Approximately(clock.ClockShows, 21 * 60), $"gündüz saat dokuzda değil: {clock.ClockShows}");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return 10; // kapılar açılınca kamera salona döner, yaklaşma ondan sonra
            IsoCamera.I.target = new Vector3(clock.transform.position.x, 0, clock.transform.position.z) + new Vector3(1.6f, 0, 1.6f); IsoCamera.I.size = 2.2f; // duvarda yüksekte durur
            while (G.Phase == Phase.Night && G.ClockText != "23:40") yield return 1;
            for (float t = Time.unscaledTime + .6f; Time.unscaledTime < t;) yield return 1; // yelkovan yeni dakikaya kayar
            Check(G.ClockText == "23:40" && Mathf.Approximately(clock.ClockShows, 23 * 60 + 40), $"üst çubuk {G.ClockText}, duvar {clock.ClockShows}");
            Shot("clock_2340");
            Hud.I.SetSpeed(3);
            while (G.Phase == Phase.Night && G.ClockText != "01:20") yield return 1;
            Hud.I.SetSpeed(0);
            for (float t = Time.unscaledTime + .6f; Time.unscaledTime < t;) yield return 1;
            Check(Mathf.Approximately(clock.ClockShows, 25 * 60 + 20), $"3x hızda ve duraklatınca duvar {clock.ClockShows}");
            Hud.I.SetSpeed(1);
            G.SkipNight(); yield return 5;
            G.NextDay();
            for (float t = Time.unscaledTime + .6f; Time.unscaledTime < t;) yield return 1;
            Check(Mathf.Approximately(clock.ClockShows, 21 * 60), $"sabah saat {clock.ClockShows}");

            // ---------- 3. mekân: rulet ----------
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            IntroStage.I.End(); G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 90000, "Test"); yield return 5;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            var staff = G.Find<Staff>();
            var wheels = W.items.Values.Where(p => p.data.type == "roulette").ToList();
            var empty = wheels[^1];
            staff.Assign(staff.DealerOf(empty.data.id), 0); // krupiyesiz masaya kimse oturmaz
            G.Set(Stat.Reputation, 90, "Test"); G.Find<Events>().Data.waiting.Clear(); yield return 20;
            float still = Turn(empty);
            Check(wheels.All(p => p.Ball != null && p.Ball.Speed == 0), "gündüz çark dönüyor");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(3);
            PlacedItem busy = null;
            while (G.Phase == Phase.Night && busy == null) { busy = wheels.Find(p => p != empty && p.Ball.Spinning && p.Ball.Speed > 70); yield return 1; }
            Check(busy, "hiçbir rulette top atılmadı"); if (!busy) yield break;
            Hud.I.SetSpeed(1);
            var at = busy.transform.TransformPoint(new Vector3(busy.data.len * -.5f + .5f, 0, 0));
            IsoCamera.I.target = new Vector3(at.x, 0, at.z) + new Vector3(.7f, 0, .7f); IsoCamera.I.size = 2.2f;
            yield return Quiet;
            while (G.Phase == Phase.Night && busy.Ball.Spinning) yield return 1;
            while (G.Phase == Phase.Night && !busy.Ball.Spinning) yield return 1;

            // bir atış: dokuz kare, sonra gözde
            float start = Sim.Clock, last = busy.Ball.Angle, way = 0;
            float clockAt = G.Clock;
            for (int i = 0; i < 9; i++)
            {
                while (G.Clock < clockAt + i * .4f) { yield return 1; way += Mathf.DeltaAngle(busy.Ball.Angle, last); last = busy.Ball.Angle; }
                Shot($"throw_{i}");
            }
            // son sıçrayış yakından: komşu gözde, havada, kendi gözünde (#820)
            var eye = (IsoCamera.I.target, IsoCamera.I.size);
            IsoCamera.I.target = new Vector3(at.x, 0, at.z) + new Vector3(.35f, 0, .35f); IsoCamera.I.size = 1.1f;
            int hops = busy.Ball.Hops;
            while (G.Phase == Phase.Night && !(busy.Ball.Spinning && busy.Ball.Time < 1)) yield return 1;
            int seen = 0; float beside = 0;
            foreach (float when in new[] { RouletteBall.SitAt + .02f, RouletteBall.JumpAt - .02f, (RouletteBall.JumpAt + RouletteBall.Seconds) / 2, RouletteBall.Seconds + .02f })
            {
                while (G.Phase == Phase.Night && busy.Ball.Time < when) yield return 1;
                if (seen == 0) beside = Mathf.DeltaAngle(busy.Ball.Number * 10 + 5, busy.Ball.Angle);
                Shot($"hop_{seen++}");
            }
            Check(Mathf.Abs(beside - 10) < 1, $"son turda komşu göze oturmadı: {beside:0.0}°");
            Check(busy.Ball.Hops == hops + 1, $"bir atışta {busy.Ball.Hops - hops} sıçrayış");
            (IsoCamera.I.target, IsoCamera.I.size) = eye;
            while (G.Phase == Phase.Night && busy.Ball.Spinning) yield return 1;
            Check(way > 900, $"top çarkın tersine dönmedi: {way:0}°");
            Check(!busy.Ball.Spinning, "üç saniyede düşmedi");
            float pocket = busy.Ball.Number * 10 + 5;
            Check(Mathf.Abs(Mathf.DeltaAngle(pocket, busy.Ball.Angle)) < 1 || busy.Ball.Spinning, $"göz {pocket}, top {busy.Ball.Angle}");

            // duraklatınca durur
            Hud.I.SetSpeed(0); yield return 3;
            float held = Turn(busy); yield return 30;
            Check(Mathf.Approximately(held, Turn(busy)), "duraklatınca çark dönüyor");
            Hud.I.SetSpeed(3); yield return 120;
            Check(!Mathf.Approximately(held, Turn(busy)), "3x hızda çark durdu");
            Check(Mathf.Approximately(still, Turn(empty)) && empty.Ball.Speed == 0, "boş rulet dönüyor");
            at = empty.transform.position; IsoCamera.I.target = new Vector3(at.x, 0, at.z); IsoCamera.I.size = 3; Hud.I.SetSpeed(1); yield return Quiet;
            Shot("empty");

            // eski modda top çarkın parçası gibi döner
            GameRunner.I.ToMenu(); yield return 5;
            GameRunner.I.OpenFree(); yield return Quiet;
            var old = W.items.Values.FirstOrDefault(p => p.data.type == "roulette");
            Check(old && old.Ball == null && old.transform.Find("Model/wheel/ball"), "eski modun ruleti değişti");
            GameRunner.I.BackToHouseEdge(); yield return 5;
        }
    }
}
