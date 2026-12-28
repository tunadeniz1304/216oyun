using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Işıklı cadde (#928): üç mekânda kuru, ıslak ve reklamlı gece. Resimler Builds/lights_*.png.
    public static class WetLightsGallery
    {
        [MenuItem("Casino/Işıklı Cadde Galerisi")]
        public static void Run() => PlayGallery.Run("CADDE", Walk);

        static Game G => Game.I;
        static void Clear()
        {
            var ev = G.Find<Events>();
            while (ev.Card != null) { if (ev.Card.result == null && !ev.Card.stuck) ev.Pick(ev.TimeoutChoice.key); ev.Continue(); }
        }

        static IEnumerator Walk()
        {
            for (int tier = 1; tier <= 3; tier++)
            {
                GameRunner.I.StartNew(); yield return 5;
                if (tier == 1) { G.MoveIn(VenueDefs.Of(1).Make(), 1500); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; } } else Check(G.Find<Moving>().Jump(tier) == null, "mekâna geçilemedi");
                yield return 2; if (IntroStage.I) IntroStage.I.End();
                G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); G.Set(Stat.Cash, 90000, "Test"); G.Set(Stat.Reputation, 60, "Test");
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                Clear(); yield return 30; Rain.Force = Sky.Clear;
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed()); Hud.I.SetSpeed(1);
                var root = Hud.I.GetComponent<UIDocument>().rootVisualElement; root.style.display = DisplayStyle.None;
                var rain = Object.FindAnyObjectByType<Rain>(); var adverts = Object.FindAnyObjectByType<StreetAdverts>(); float door = HallPlan.DoorX(World.I.data);
                void Look(float size, float x = -2.5f) { IsoCamera.I.target = new Vector3(door + x, 0, -.5f); IsoCamera.I.size = size; }
                Clear(); Look(6.5f); for (int i = 0; i < 260; i++) { Clear(); yield return 1; }
                Shot($"lights_{tier}_0_dry"); yield return 2; Check(rain.SignTrails + rain.CarTrails == 0, tier + ": kuru gecede iz var"); Check(adverts.Count == 0, tier + ": reklamsız afiş var");
                Rain.Force = Sky.Rain; for (int i = 0; i < 160 || rain.CarTrails < 4 && i < 900; i++) { Clear(); yield return 1; }
                for (int i = 0; i < 50; i++) yield return 1;
                Shot($"lights_{tier}_1_wet"); yield return 2; Check(rain.SignTrails > 0, tier + ": tabela izi yok");
                float cash = G.Get(Stat.Cash), heat = G.Get(Stat.Heat); G.Find<Rivals>().Data.campaignNight = G.Night; yield return 5; Check(adverts.Count > 2, tier + ": afiş asılmadı");
                IsoCamera.I.Frame(); yield return 60; Shot($"lights_{tier}_2_adverts"); yield return 2;
                Look(4.5f, -2.2f); yield return 30; Shot($"lights_{tier}_3_near"); yield return 2;
                IsoCamera.I.target = GameObject.FindObjectsByType<MeshRenderer>().Where(r => r.name == "Advert").OrderByDescending(r => r.bounds.size.x).First().bounds.center; IsoCamera.I.size = 4; yield return 30; Shot($"lights_{tier}_4_wall"); yield return 2;
                IsoCamera.I.Turn(1); IsoCamera.I.Turn(1); IsoCamera.I.Frame(); yield return 60; Shot($"lights_{tier}_5_back"); yield return 2; IsoCamera.I.Turn(1); IsoCamera.I.Turn(1);
                var time = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 200; i++) rain.Step(.016f); double ms = time.Elapsed.TotalMilliseconds / 200;
                Debug.Log($"CADDE {tier}: afiş {adverts.Count}, tabela {rain.SignTrails}, araba {rain.CarTrails}, afiş izi {rain.AdvertTrails}, kare başına {ms:0.000} ms"); Check(ms < .6, tier + ": yavaş");
                root.style.display = DisplayStyle.Flex;
                while (G.Phase != Phase.Report) { Clear(); if (G.Phase == Phase.Night) G.Tick(.3f); yield return 1; }
                int night = G.Night; G.NextDay(); yield return 5; if (G.Phase == Phase.Map) { G.CloseMap(); yield return 5; }
                Check(G.Night == night + 1 && adverts.Count == 0, $"{tier}: afiş ertesi gün kalkmadı {adverts.Count}");
                Rain.Force = null; GameRunner.I.ToMenu(); yield return 5;
            }
        }
    }
}
