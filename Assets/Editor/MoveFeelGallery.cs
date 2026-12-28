using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Gece hamlelerinin salondaki ışığı, sesi ve kadeh kaldırma (#919). Resimler Builds/feel_*.png.
    public static class MoveFeelGallery
    {
        [MenuItem("Casino/Hamle Hissi Galerisi")]
        public static void Run() => PlayGallery.Run("HIS", Walk);

        static Game G => Game.I;
        static NightMoves M => G.Find<NightMoves>();
        static float KeyLight => RenderSettings.sun ? RenderSettings.sun.intensity : 0;
        static float Glow => Mats.Of(Sub.Glow).GetColor("_BaseColor").maxColorComponent;
        static HallMusic Music => Object.FindAnyObjectByType<HallMusic>();

        /// Hamle basılınca ışık yumuşak gelir, süre bitince eskisine döner; hiçbir karede sıçramaz.
        static IEnumerator Try(NightMove move, string file)
        {
            while (G.Find<Events>().Card != null) yield return 4; // kartı PlayGallery cevaplar
            float key = KeyLight, glow = Glow, music = Music ? Music.Loud : 0, last = key, jump = 0;
            Check(M.Use(move), $"{file}: {M.WhyNot(move)}");
            float slow = 0;
            for (float t = 0; t < 4.5f; t += Time.unscaledDeltaTime)
            {
                yield return 1;
                if (Time.unscaledDeltaTime < .05f) jump = Mathf.Max(jump, Mathf.Abs(KeyLight - last)); // takılan kare sayılmaz
                last = KeyLight; slow = Mathf.Max(slow, Time.unscaledDeltaTime);
            }
            Shot(file); yield return 2;
            Debug.Log($"HIS {file}: ışık {key:0.000} -> {KeyLight:0.000}, lamba {glow:0.00} -> {Glow:0.00}, müzik {music:0.00} -> {(Music ? Music.Loud : 0):0.00}, masa ışığı {TablePools.Count} ({TablePools.Alpha:0.00}), en büyük adım {jump:0.0000}, en uzun kare {slow:0.00}");
            Check(KeyLight < key - .01f && KeyLight > key * .75f, $"{file}: ışık {key} -> {KeyLight}"); Check(jump < .02f, $"{file}: ışık sıçradı {jump}");
            Check(move == NightMove.Raise ? TablePools.Count > 0 : TablePools.Count == 0, $"{file}: masa ışığı {TablePools.Count}");
            Check(move == NightMove.Quiet == Glow < glow - .01f, $"{file}: lamba {glow} -> {Glow}");
            while (M.Running != null) yield return 1;
            for (float t = 0; t < 4; t += Time.unscaledDeltaTime) yield return 1;
            Check(Mathf.Abs(KeyLight - key) < .01f && Mathf.Abs(Glow - glow) < .01f && TablePools.Count == 0, $"{file}: eski hâline dönmedi: ışık {key} {KeyLight}, lamba {glow} {Glow}");
        }

        static IEnumerator Toast(string file, bool waiter)
        {
            while (G.Find<Events>().Card != null) yield return 4;
            G.Set(Stat.Cash, 90000, "Test");
            Check(M.Use(NightMove.Round), $"{file}: {M.WhyNot(NightMove.Round)}");
            int most = 0; bool gave = false, shot = false; var lifted = new HashSet<Agent>();
            for (float t = G.Clock; G.Clock < t + 14 && G.Phase == Phase.Night;)
            {
                yield return 1;
                var up = Crowd.I.all.Where(a => a && a.body.Doing == Gesture.Toast).ToList(); most = Mathf.Max(most, up.Count); lifted.UnionWith(up);
                gave |= Crowd.I.all.Exists(a => a && a.role == Role.Waiter && a.body.Doing == Gesture.Give);
                if (!shot && G.Clock > t + 1.1f) { shot = true; Shot(file); yield return 2; }
            }
            Debug.Log($"HIS {file}: aynı anda {most}, toplam {lifted.Count} kadeh, garson verdi: {gave}");
            Check(lifted.Count > 1, file + ": kadeh kalkmadı"); Check(gave == waiter, $"{file}: garson {gave}");
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            bool old = Settings.FewerFlashes;
            foreach (int tier in new[] { 1, 2, 3 })
            {
                Settings.FewerFlashes = tier == 3; // üçüncüsü daha yumuşak geçişle
                if (tier == 1)
                {
                    G.MoveIn(VenueDefs.Of(1).Make(), 1500); G.Set(Stat.Cash, 9000, "Test"); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                    foreach (var (type, x, z) in new[] { ("hilo", -1.6f, 1.2f), ("barbut", 1.4f, 1.2f), ("bar", 0, -1.6f) })
                    {
                        var d = Catalog.Get(type).NewData(); (d.x, d.z) = (x, z); World.I.ClampToRoom(d);
                        if (World.I.CanPlace(d, out _)) { World.I.Add(d); yield return 3; }
                    }
                    var first = G.Find<Staff>(); first.Assign(first.All[0], World.I.data.items.First(i => i.type == "hilo").id);
                }
                else { G.Find<Moving>().Jump(tier); yield return 5; }
                IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll();
                if (tier == 2) ClubVenue.Furnish(G); else if (tier == 3) CasinoVenue.Furnish(G);
                var staff = G.Find<Staff>(); if (tier == 3 && staff.All.All(w => w.Role != Role.Waiter)) staff.ForceHire(Role.Waiter);
                if (tier < 3) foreach (var w in staff.All.Where(w => w.Role == Role.Waiter).ToList()) staff.Fire(w);
                if (G.Night < 2) G.Core.night = 2; // ilk gecede hamle yok
                G.Set(Stat.Reputation, 100, "Test"); G.Find<Events>().Data.waiting.Clear(); yield return 30;
                Hud.I.SetSpeed(1); Check(G.OpenNight(), tier + ": gece açılmadı " + G.Phase + G.WhyClosed());
                while (G.Phase == Phase.Night && G.Clock < 25) { G.Tick(.1f); yield return 1; }
                IsoCamera.I.Frame(); yield return 60;
                Shot($"feel_{tier}_0_plain"); yield return 2;
                for (var e = Try(NightMove.Raise, $"feel_{tier}_1_raise"); e.MoveNext();) yield return e.Current;
                for (var e = Try(NightMove.Quiet, $"feel_{tier}_2_quiet"); e.MoveNext();) yield return e.Current;
                if (tier > 1) IsoCamera.I.size *= .55f;
                for (var e = Toast($"feel_{tier}_3_toast", tier == 3); e.MoveNext();) yield return e.Current;
                G.SkipNight(); yield return 10; G.NextDay(); yield return 20;
                Check(MoveFeel.Raise == 0 && MoveFeel.Quiet == 0 && TablePools.Count == 0, tier + ": sabaha hamle ışığı kaldı");
            }
            Settings.FewerFlashes = old;
        }
    }
}
