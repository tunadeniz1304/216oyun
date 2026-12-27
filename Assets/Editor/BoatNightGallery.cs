using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Gemi gecesi (#844): davet, gemide gece, şafak ve sabah geri gelen salon. Resimler Builds/boatnight_*.png.
    public static class BoatNightGallery
    {
        [MenuItem("Casino/Gemi Gecesi Galerisi")]
        public static void Run() => PlayGallery.Run("GEMIGECESI", Walk);

        static Game G => Game.I;

        static IEnumerator Walk()
        {
            KeepCard = true; GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            foreach (int tier in new[] { 2, 3 })
            {
                G.Find<Moving>().Jump(tier); yield return 5; IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll();
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                yield return 30; var ev = G.Find<Events>(); ev.Data.waiting.Clear();
                string home = JsonUtility.ToJson(G.Venue.hall.items.Select(d => d.id + d.type).ToArray()); int items = World.I.items.Count;
                Shot($"boatnight_{tier}_0_hall"); yield return 2;
                Check(ev.Open("9.7"), tier + ": davet açılmadı"); yield return 40; Shot($"boatnight_{tier}_1_card"); yield return 2;
                ev.Pick("board"); yield return 5; ev.Continue(); yield return 40; Shot($"boatnight_{tier}_2_day"); yield return 2;
                Hud.I.SetSpeed(1); Check(G.OpenNight(), tier + ": gece açılmadı " + G.WhyClosed()); yield return 60;
                Check(G.OnBoat && RiverBoat.I && World.I.data == G.Venue.hall, tier + ": gemi kurulmadı"); Shot($"boatnight_{tier}_3_start"); yield return 2;
                while (G.Phase == Phase.Night && G.Clock < 30) { G.Tick(.03f); yield return 1; }
                for (int i = 0; i < 4; i++) { Shot($"boatnight_{tier}_4_mid{i}"); yield return 2; IsoCamera.I.Turn(1); yield return 40; }
                Check(Crowd.I.SeatedGuests > 0, tier + ": gemide oturan yok");
                Check(Crowd.I.all.Count(a => a.worker != null && a.worker.Role == Role.Dealer && a.Using) > 0, tier + ": masada krupiye yok");
                while (G.Phase == Phase.Night && G.Clock < 71) { G.Tick(.03f); yield return 1; }
                Shot($"boatnight_{tier}_5_dawn"); yield return 2;
                while (G.Phase is Phase.Night or Phase.Closing) yield return 1;
                yield return 60; Shot($"boatnight_{tier}_6_report"); yield return 2;
                Check(!G.OnBoat && !RiverBoat.I && World.I.data == G.Venue.hall && World.I.items.Count == items, tier + ": salon geri gelmedi");
                Check(home == JsonUtility.ToJson(G.Venue.hall.items.Select(d => d.id + d.type).ToArray()), tier + ": eşyalar değişti");
                int cash = G.Cash; G.NextDay(); ev.Data.waiting.Clear(); yield return 90; Check(Mathf.Abs(G.Cash - cash) < 1000, $"{tier}: sabah kasa {cash} iken {G.Cash}"); Shot($"boatnight_{tier}_7_morning"); yield return 2;
            }
        }
    }
}
