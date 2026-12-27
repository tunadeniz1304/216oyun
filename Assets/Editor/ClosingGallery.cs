using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kapanış (#831): şafak, sırayla sönen lambalar ve sabah. Resimler Builds/closing_*.png.
    public static class ClosingGallery
    {
        [MenuItem("Casino/Kapanış Galerisi")]
        public static void Run() => PlayGallery.Run("KAPANIS", Walk);

        static Game G => Game.I;
        static bool Lit(string cat) => World.I.items.Values.Where(p => p.def.cat == cat).SelectMany(p => p.GetComponentsInChildren<Light>()).Any(l => l.enabled);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            foreach (int tier in new[] { 1, 2, 3 })
            {
                if (tier == 1)
                {
                    G.MoveIn(VenueDefs.Of(1).Make(), 1500); G.Set(Stat.Cash, 9000, "Test"); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
                    foreach (var (type, x, z) in new[] { ("hilo", -1.6f, 1.2f), ("barbut", 1.4f, 1.2f), ("bar", 0, -1.6f) })
                    {
                        var d = Catalog.Get(type).NewData(); (d.x, d.z) = (x, z); World.I.ClampToRoom(d);
                        if (World.I.CanPlace(d, out _)) { World.I.Add(d); yield return 3; }
                    }
                    var staff = G.Find<Staff>(); staff.Assign(staff.All[0], World.I.data.items.First(i => i.type == "hilo").id);
                }
                else { G.Find<Moving>().Jump(tier); yield return 5; }
                IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll();
                if (tier == 2) ClubVenue.Furnish(G); else if (tier == 3) CasinoVenue.Furnish(G);
                yield return 30; Hud.I.SetSpeed(1); Check(G.OpenNight(), tier + ": gece açılmadı " + G.Phase + G.WhyClosed());
                while (G.Phase == Phase.Night && G.Clock < 60) { G.Tick(.25f); yield return 1; }
                if (G.Phase != Phase.Night) { Check(false, tier + ": gece erken bitti"); continue; }
                IsoCamera.I.Frame(); Shot($"closing_{tier}_0_late"); yield return 2;
                while (G.Phase == Phase.Night) yield return 1;
                Check(G.ClockText == (tier == 1 ? "03:00" : "05:30"), $"{tier}: saat {G.ClockText}");
                float start = G.Clock; Shot($"closing_{tier}_1_shut"); yield return 2;
                while (G.Phase == Phase.Closing && G.Clock < start + 1.3f) yield return 1;
                Check(!Lit("Makineler"), tier + ": slotlar sönmedi"); Shot($"closing_{tier}_2_tables"); yield return 2;
                while (G.Phase == Phase.Closing && G.Clock < start + 2.4f) yield return 1;
                Check(!Lit("Masalar"), tier + ": masalar sönmedi"); Shot($"closing_{tier}_3_bar"); yield return 2;
                while (G.Phase == Phase.Closing) yield return 1;
                Check(!Lit("Bar ve Kasa"), tier + ": bar sönmedi"); Check(G.Clock - start < Tuning.ClosingLimit + .5f, $"{tier}: kapanış uzadı {G.Clock - start}");
                G.NextDay(); yield return 90;
                Check(Mood.I.hush == 0 && Mood.I.dawn == 0, tier + ": sabah karanlık kaldı"); Shot($"closing_{tier}_4_morning"); yield return 2;
            }
        }
    }
}
