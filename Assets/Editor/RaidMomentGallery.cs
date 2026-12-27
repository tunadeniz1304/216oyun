using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Baskın anı (#836): üç mekânda ışık, donan salon ve Necmi'nin cümlesi; büyük yazı, sabit ışık, karar yokken. Resimler Builds/raid_*.png.
    public static class RaidMomentGallery
    {
        static Game G => Game.I;
        static bool Says(string part) => Root.panel.visualTree.Query<Label>().ToList().Any(l => l.text.Contains(part));

        [MenuItem("Casino/Baskın Anı Galerisi")]
        public static void Run() => PlayGallery.Run("BASKIN", Walk);

        static IEnumerator Walk()
        {
            KeepCard = true;
            for (int tier = 1; tier <= 3; tier++)
            {
                Settings.Text = TextSize.Normal; Settings.FewerFlashes = false;
                GameRunner.I.StartNew(); yield return 5;
                if (tier == 1) { G.MoveIn(VenueDefs.Of(1).Make(), 1500); World.I.Add(Catalog.Get("hilo").NewData()); }
                else Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi: " + tier);
                yield return 3; IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
                if (tier == 2) ClubVenue.Furnish(G); else if (tier == 3) CasinoVenue.Furnish(G);
                G.Core.night = 20; G.Venue.opened = 5; G.Set(Stat.Cash, 20000, "Test"); G.Set(Stat.Reputation, 60, "Test"); G.Set(Stat.Heat, 70, "Test"); G.Find<Staff>().FillTables(); Size(1280, 720); yield return 10;
                if (tier != 3) G.Find<CareerBook>().Note("5.5 bribe", 14);
                if (tier == 2) Settings.Text = TextSize.Large;
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
                for (int f = 0; f < 6000 && G.Phase == Phase.Night && G.Clock < 24; f++) { Close(); yield return 1; }
                Close(); if (tier == 3) Settings.FewerFlashes = true;
                Check(G.Phase == Phase.Night, "gece erken bitti"); if (tier == 1) { IsoCamera.I.size = 5.5f; IsoCamera.I.target = UnityEngine.Vector3.zero; yield return 30; } Raid();
                for (int f = 0; f < 4000 && !RaidMoment.On; f++) { if (!G.Find<Police>().Announcing) Close(); yield return 1; }
                Check(RaidMoment.On, tier + ". mekânda an oynamadı"); if (!RaidMoment.On) yield break;
                float clock = G.Clock; int shots = 0;
                for (int f = 0; f < 4000 && RaidMoment.On; f++) { if (shots < 3 && Seconds() >= new[] { .3f, .8f, 1.5f }[shots]) { Shot($"raid_{tier}_{shots++}"); if (shots == 3) Check(Says("Night 14. You paid the inspector") == (tier != 3), tier + ". mekânda cümle yanlış"); } yield return 1; }
                Check(shots == 3, tier + ". mekânda an çok kısa: " + shots); Check(UnityEngine.Mathf.Abs(G.Clock - clock) < .2f, "an sürerken saat yürüdü");
                yield return 20; Check(G.Find<Events>().Card?.what.Id == "5.4", "baskın kartı gelmedi"); Check(!Sim.Scene, "salon donuk kaldı"); Shot($"raid_{tier}_card"); yield return 3;
                Close(); yield return 5;
            }
            Settings.FewerFlashes = false; Settings.Text = TextSize.Normal;
        }

        static float Seconds() => (float)typeof(RaidMoment).GetField("clock", Private).GetValue(UnityEngine.Object.FindAnyObjectByType<RaidMoment>());
        const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        static void Raid()
        {
            var at = typeof(Police).GetField("raidAt", Private);
            at.SetValue(G.Find<Police>(), G.Clock);
        }
        static void Close()
        {
            var e = G.Find<Events>();
            while (e.Card != null) { if (e.Card.result == null && !e.Card.stuck) e.Card.result = "x"; e.Continue(); }
        }
    }
}
