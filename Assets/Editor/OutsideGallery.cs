using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dışarının hareketi (#560): çarşı ve sahil kare kare, giriş kapısının kanatları, yoldan geçen arabanın motoru. Resimler Builds/outside_*.png.
    public static class OutsideGallery
    {
        static Game G => Game.I;

        [MenuItem("Casino/Dışarı Galerisi")]
        public static void Run() => PlayGallery.Run("DIŞARI", Walk);
        static void Shot(string name) => PlayGallery.Shot("outside_" + name);

        static IEnumerator Enter(int tier)
        {
            GameRunner.I.StartNew(); yield return 5;
            if (tier == 1) G.MoveIn(VenueDefs.Of(1).Make(), 1500); else Check(G.Find<Moving>().Jump(tier) == null, $"{tier}. mekâna geçilemedi");
            yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Core.seed = 560; G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 80000, "Test");
            if (tier == 2) ClubVenue.Furnish(G); else if (tier == 3) CasinoVenue.Furnish(G);
            else { var d = Catalog.Get("hilo").NewData(); d.x = -1; d.z = .5f; World.I.Add(d); var staff = G.Find<Staff>(); staff.Assign(staff.All[0], World.I.data.items[^1].id); }
            G.Find<Events>().Data.waiting.Clear(); yield return 30;
        }
        static DoorLeaves Door => Object.FindAnyObjectByType<DoorLeaves>();
        static void Look(float x, float z, float size) { IsoCamera.I.target = new Vector3(x, 0, z); IsoCamera.I.size = size; }

        static IEnumerator Walk()
        {
            foreach (int tier in new[] { 3, 2, 1 })
            {
                for (var e = Enter(tier); e.MoveNext();) yield return e.Current;
                float left = -World.I.data.room.w / 2; Hud.I.SetSpeed(1);
                Check(Door, $"{tier}: kapının kanatları yok");
                Look(left, 0, 3); yield return 150;
                Check(Door.Angle < 1, $"{tier}: gündüz kapı kapalı değil ({Door.Angle:0})"); Shot($"{tier}_door_closed");

                var life = Object.FindAnyObjectByType<StreetLife>(); Check(life == (tier > 1), $"{tier}: hareketli çevre");
                if (life) for (var e = Film(tier + "_day", life, left); e.MoveNext();) yield return e.Current;

                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Look(left, 0, 3); yield return 45;
                float most = 0, least = 999, until = G.Clock + 22; bool open = false;
                while (G.Clock < until && G.Phase == Phase.Night)
                {
                    most = Mathf.Max(most, Door.Angle); if (most > 80) least = Mathf.Min(least, Door.Angle);
                    if (!open && Door.Angle > 80 && Crowd.I.all.Any(a => a.role == Role.Guest && Mathf.Abs(a.Pos.x - left) < .7f)) { open = true; Shot($"{tier}_door_open"); }
                    yield return 1;
                }
                Debug.Log($"DIŞARI {tier}: gece kapı en çok {most:0}, açıldıktan sonra en az {least:0} derece");
                Check(most > 80, $"{tier}: kapı açılmadı"); if (tier == 1) Check(least < 5, "az müşteride kapı aralarda kapanmıyor");
                if (life) for (var e = Film(tier + "_night", life, left); e.MoveNext();) yield return e.Current;

                if (tier == 1)
                {
                    Look(0, 0, 7); while (Street.I.Busy) yield return 1;
                    Street.I.Send(false, PoliceNumbers.CarSpeed); var sound = Street.I.Car.GetComponent<EngineSound>(); float loud = 0, quiet = 0, all = 0;
                    var line = new System.Text.StringBuilder(); float next = 0;
                    while (Street.I.Busy && sound) { float z = Street.I.Z; loud = Mathf.Max(loud, sound.Loud); all += Sim.Dt; if (sound.Loud < .05f && Mathf.Abs(z) < 10) quiet += Sim.Dt; if (all >= next) { line.Append($"{z:0}:{sound.Loud:0.00} "); next += 1; } yield return 1; }
                    Debug.Log($"DIŞARI motor {all:0.0} sn, yer:yükseklik {line}"); Check(loud > .4f, "motor duyulmuyor"); Check(quiet < .5f, $"araba ekrandayken {quiet:0.0} sn sessiz");
                    yield return 3; Check(!Object.FindAnyObjectByType<EngineSound>(), "araba gitti, motor sürüyor");
                }
                G.SkipNight(); yield return 60; Look(left, 0, 3);
                for (int i = 0; i < 900 && Door.Angle > 1; i++) yield return 1;
                Check(Door.Angle < 1, $"{tier}: gece bitti, kapı açık kaldı"); GameRunner.I.ToMenu(); yield return 5;
            }
        }

        /// Dört kare, aralarında 1,5 saniye; kapının önünde hareket eden parçalar gerçekten yer değiştiriyor mu?
        static IEnumerator Film(string name, StreetLife life, float left)
        {
            Look(left - 5, -2, 9); yield return 70;
            var was = life.Places().ToArray(); int cars = life.Cars;
            for (int i = 0; i < 4; i++) { Shot($"{name}_{i}"); float at = Sim.Dt; for (float t = 0; t < 1.5f; t += Sim.Dt) yield return 1; }
            var now = life.Places().ToArray(); int moved = was.Length == now.Length ? was.Zip(now, (a, b) => (a - b).magnitude > .15f).Count(x => x) : now.Length;
            Debug.Log($"DIŞARI {name}: {cars} araba, {moved}/{now.Length} parça yer değiştirdi"); Check(moved >= StreetLife.Walkers, name + ": çevre kıpırdamıyor");
            if (name.StartsWith("3")) { Look(0, -World.I.data.room.d / 2 - 12, 9); yield return 70; for (int i = 0; i < 2; i++) { Shot($"{name}_sea_{i}"); for (float t = 0; t < 1.6f; t += Sim.Dt) yield return 1; } }
            Look(4, World.I.data.room.d / 2 + 4, 9); yield return 70; for (int i = 0; i < 2; i++) { Shot($"{name}_sign_{i}"); for (float t = 0; t < .9f; t += Sim.Dt) yield return 1; }
        }
    }
}
