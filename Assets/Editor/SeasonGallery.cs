using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Hava ve mevsimler (#918): üç mekânın sokağı açık, yağmurlu ve karlı; gündüz ve gece. Resimler Builds/918/*.png.
    public static class SeasonGallery
    {
        [MenuItem("Casino/Mevsim Galerisi")]
        public static void Run() { System.IO.Directory.CreateDirectory("Builds/918"); PlayGallery.Run("MEVSIM", Walk); }

        /// Yalnız kar (#1204): üç mekân gündüz ve gece, uzaktan ve yakından, bir de karın tuttuğu ve eridiği anlar. Resimler Builds/1204/*.png.
        [MenuItem("Casino/Kar Galerisi")]
        public static void Snow() { System.IO.Directory.CreateDirectory("Builds/1204"); PlayGallery.Run("KAR", SnowWalk); }

        static Game G => Game.I;
        static void Look(float x, float z, float size) { IsoCamera.I.target = new Vector3(x, 0, z); IsoCamera.I.size = size; }

        static IEnumerator Open(int tier)
        {
            GameRunner.I.StartNew(); yield return 5;
            if (tier == 1) G.MoveIn(VenueDefs.Of(1).Make(), 1500); else Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi");
            yield return 2; if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Core.seed = 560; G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 80000, "Test"); G.Set(Stat.Reputation, 60, "Test");
            if (tier == 2) ClubVenue.Furnish(G); else if (tier == 3) CasinoVenue.Furnish(G);
            else { var d = Catalog.Get("hilo").NewData(); d.x = -1; d.z = .5f; World.I.Add(d); var staff = G.Find<Staff>(); staff.Assign(staff.All[0], World.I.data.items[^1].id); }
            G.Find<Events>().Data.waiting.Clear(); yield return 30;
        }

        static IEnumerator SnowWalk()
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                for (var e = Open(tier); e.MoveNext();) yield return e.Current;
                float left = -World.I.data.room.w / 2, size = 9 + tier * 1.5f; Rain.Force = Sky.Clear; Look(-2, 0, size); if (Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn")); yield return 90;
                float calm = 0, most = 0; int late = 0; for (int i = 0; i < 150; i++) { yield return 1; calm = Mathf.Max(calm, Time.unscaledDeltaTime); }
                Rain.Force = Sky.Snow;
                for (int i = 0; i < 150; i++) { yield return 1; if (Time.unscaledDeltaTime > most) (most, late) = (Time.unscaledDeltaTime, i); if (tier == 3 && i is 35 or 50 or 65) Shot($"1204/{tier}_start_{i}"); }
                Debug.Log($"KAR {tier}: kar tutarken en uzun kare {most * 1000:0} ms ({late}. kare), karsızken {calm * 1000:0} ms");
                Shot($"1204/{tier}_day"); yield return 2;
                Look(left - 3, 1, 5f); yield return 40; Shot($"1204/{tier}_day_near"); yield return 2;
                Look(2, -World.I.data.room.d / 2 - 5, 5f); yield return 40; Shot($"1204/{tier}_day_side"); yield return 2;
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Hud.I.SetSpeed(1);
                Look(-2, 0, size); yield return 200; Shot($"1204/{tier}_night"); yield return 2;
                Look(left - 3, 1, 5f); yield return 40; Shot($"1204/{tier}_night_near"); yield return 2;
                if (tier == 3) { Rain.Force = Sky.Clear; Look(-2, 0, size); yield return 45; Shot("1204/3_melt"); yield return 2; }
                Rain.Force = null; GameRunner.I.ToMenu(); yield return 5;
            }
        }

        static IEnumerator Walk()
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                for (var e = Open(tier); e.MoveNext();) yield return e.Current;

                float left = -World.I.data.room.w / 2, size = 9 + tier * 1.5f;
                foreach (var sky in new[] { Sky.Clear, Sky.Rain, Sky.Snow })
                {
                    Rain.Force = sky; Look(-2, 0, size); yield return 150;
                    var now = Object.FindAnyObjectByType<Rain>(); Check(now && now.Shown == sky, $"{tier}: gündüz {sky} görünmüyor");
                    Shot($"918/{tier}_day_{sky}"); yield return 2;
                    if (sky == Sky.Clear) continue;
                    Look(left - 2, 1, 4.5f); yield return 40; Shot($"918/{tier}_day_{sky}_door"); yield return 2;
                }
                // gerçek kış gecesi: zorlama yok, hava gece numarasından gelir
                Rain.Force = null; G.Core.night = 17; yield return 90;
                Check(Rain.Snowing && Rain.Winter, "17. gece kar yağmadı");
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Hud.I.SetSpeed(1); G.Set(Stat.Reputation, 95, "Test");
                Look(-2, 0, size); yield return 200; Shot($"918/{tier}_night_Snow"); yield return 2;
                var rain = Object.FindAnyObjectByType<Rain>(); Check(rain.Shown == Sky.Snow && rain.Amount > .99f, $"{tier}: gece kar yağmıyor");
                var time = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 200; i++) rain.Step(.016f);
                double cost = time.Elapsed.TotalMilliseconds / 200; Debug.Log($"MEVSIM {tier}: karın kare bedeli {cost:0.000} ms"); Check(cost < 1, $"{tier}: kar kareyi yavaşlatıyor {cost:0.00}");
                Look(left - 1.5f, 2.5f, 3.4f); yield return 60; Shot($"918/{tier}_night_Snow_door"); yield return 2;
                Hud.I.SetSpeed(3); yield return 60; Check(rain.Shown == Sky.Snow, "3x'te kar kesildi"); Hud.I.SetSpeed(1);
                Rain.Force = Sky.Rain; Look(-2, 0, size); yield return 200; Shot($"918/{tier}_night_Rain"); yield return 2;
                Rain.Force = null; GameRunner.I.ToMenu(); yield return 5;
            }
            // yağmurlu gündüzde dükkân kartları
            GameRunner.I.StartNew(); yield return 5; G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2; if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 80000, "Test"); G.Find<Events>().Data.waiting.Clear(); yield return 30;
            foreach (var sky in new[] { Sky.Rain, Sky.Snow })
            {
                Rain.Force = sky; if (!Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn")); yield return 120; Shot($"918/shop_{sky}"); yield return 2;
            }
            Rain.Force = null; GameRunner.I.ToMenu(); yield return 5;
        }
    }
}
