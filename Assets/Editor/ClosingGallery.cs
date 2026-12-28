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

        static readonly System.Collections.Generic.List<string> heard = new();
        static void Hear(string sound) { if (sound is "gull" or "ferry" or "firstcar") heard.Add(sound); }
        static float Morning => GameObject.Find("Morning") is { } g && g.GetComponent<Light>() is { enabled: true } l ? l.intensity : 0;

        static IEnumerator Walk()
        {
            Sfx.Heard -= Hear; Sfx.Heard += Hear;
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
                // şafak (#917): gök ağarır, neon söner, kapıdan sabah ışığı girer, sokak uyanır
                heard.Clear(); float before = Mood.I.Neon;
                while (G.Phase == Phase.Night && G.Clock < Tuning.NightLength - Tuning.DawnSeconds / 2) yield return 1;
                if (tier > 1) { Shot($"closing_{tier}_0b_dawn"); yield return 2; }
                while (G.Phase == Phase.Night) yield return 1;
                Debug.Log($"KAPANIS {tier}. mekân, şafak: {string.Join(" ", heard)}; neon {before:0.00} -> {Mood.I.Neon:0.00}, sabah ışığı {Morning:0}");
                if (tier == 1) Check(heard.Count == 0 && Morning == 0, "1: ilk mekânda şafak söktü");
                else
                {
                    Check(before > .9f && Mood.I.Neon < .1f, $"{tier}: neon sönmedi {before} {Mood.I.Neon}"); Check(Morning > 15 && GameObject.Find("MorningStrip").GetComponent<MeshRenderer>().enabled, $"{tier}: kapıdan ışık girmedi {Morning}");
                    foreach (var s in new[] { "gull", "ferry", "firstcar" }) Check(heard.Contains(s), $"{tier}: {s} duyulmadı");
                }
                Check(G.ClockText == (tier == 1 ? "03:00" : "05:30"), $"{tier}: saat {G.ClockText}");
                float start = G.Clock; Shot($"closing_{tier}_1_shut"); yield return 2;
                var (wide, far) = (IsoCamera.I.target, IsoCamera.I.size); (IsoCamera.I.target, IsoCamera.I.size) = (new Vector3(-World.I.data.room.w / 2 + 1.5f, 0, 0), 4.5f);
                while (G.Phase == Phase.Closing && G.Clock < start + 1.3f) yield return 1;
                Check(!Lit("Makineler"), tier + ": slotlar sönmedi"); Shot($"closing_{tier}_2_tables"); yield return 2;
                (IsoCamera.I.target, IsoCamera.I.size) = (wide, far);
                while (G.Phase == Phase.Closing && G.Clock < start + 2.4f) yield return 1;
                Check(!Lit("Masalar"), tier + ": masalar sönmedi"); Shot($"closing_{tier}_3_bar"); yield return 2;
                while (G.Phase == Phase.Closing) yield return 1;
                Check(!Lit("Bar ve Kasa"), tier + ": bar sönmedi"); Check(G.Clock - start < Tuning.ClosingLimit + .5f, $"{tier}: kapanış uzadı {G.Clock - start}");
                G.NextDay(); float lit = 0; for (int i = 0; i < 90; i++) { lit = Mathf.Max(lit, Mood.I.Neon); yield return 1; }
                if (tier > 1) Check(lit < .01f, $"{tier}: neon sabah bir an yandı {lit:0.00}");
                Check(Mood.I.hush == 0 && Mood.I.dawn == 0, tier + ": sabah karanlık kaldı"); Shot($"closing_{tier}_4_morning"); yield return 2;
                for (float t = Time.unscaledTime + 3; Time.unscaledTime < t && Mathf.Max(Morning, Mood.I.Neon) > 0;) yield return 1;
                if (tier > 1 && !G.OnBoat) Check(Mood.I.Neon == 0 && Morning == 0, $"{tier}: sabah ışığı gündüz de yandı: {G.Phase}, neon {Mood.I.Neon:0.00}, ışık {Morning:0}"); // sabah gemi kartı gelirse gece orada sürer
            }
            Sfx.Heard -= Hear;
        }
    }
}
