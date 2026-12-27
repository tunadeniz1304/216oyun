using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Dolu kulüpte yürüyenler (#769): gerçek gecede iç içe geçilen süreyi ve kare süresini sayar, altı saniyeyi kare kare çeker (Builds/pass/*.png).
    public static class CrowdPassGallery
    {
        [MenuItem("Casino/Kalabalıkta Yürüme")]
        public static void Run() => PlayGallery.Run("GECIS", Walk);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            var g = Game.I; Check(g.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); IntroStage.I.End();
            g.Core.seed = 7; Random.InitState(769); g.Set(Stat.Cash, 90000, "Test"); yield return 2;
            Check(ClubVenue.Furnish(g) == 0, "eşyaların hepsi sığmadı");
            g.Find<Events>().Data.waiting.Clear(); Size(1280, 720); TycoonHud.I.CloseWindow(); yield return 20;
            g.Set(Stat.Reputation, 100, "Test"); g.Find<CityNights>().Data.holiday = g.Night;
            Check(g.OpenNight(), "gece açılmadı: " + g.WhyClosed()); Hud.I.SetSpeed(1); Root.style.display = UnityEngine.UIElements.DisplayStyle.None;
            System.IO.Directory.CreateDirectory("Builds/pass"); IsoCamera.I.Frame();
            float walked = 0, inside = 0, longest = 0, took = 0; int frames = 0, most = 0, shot = 0; var held = new Dictionary<(Agent, Agent), float>();
            while (g.Phase == Phase.Night && g.Clock < 65)
            {
                float dt = Sim.Dt; var all = Crowd.I.all.Where(a => a && !a.Unborn && !a.Using && a.StateName is not ("SitDown" or "StandUp")).ToArray(); most = Mathf.Max(most, Crowd.I.all.Count);
                if (g.Clock > 10)
                {
                    foreach (var a in all) if (a.Strolling) walked += dt;
                    for (int i = 0; i < all.Length; i++) for (int j = i + 1; j < all.Length; j++)
                    {
                        var k = (all[i], all[j]);
                        if (!all[i].Strolling && !all[j].Strolling || (all[i].Pos - all[j].Pos).sqrMagnitude > .09f) { held.Remove(k); continue; }
                        held.TryGetValue(k, out float so); inside += dt; held[k] = so + dt; longest = Mathf.Max(longest, so + dt);
                    }
                    if (g.Clock < 30 || shot >= 60) { took += Time.unscaledDeltaTime; frames++; }
                }
                if (g.Clock > 30 + shot * .1f && shot < 60) { IsoCamera.I.target = new Vector3(0, 0, .5f); IsoCamera.I.size = 3.6f; Shot($"pass/f_{shot++:00}"); }
                yield return 0;
            }
            Debug.Log($"GECIS en çok {most} kişi; yürüyüşün %{100 * inside / Mathf.Max(1, walked):0.0} kadarı iç içe, en uzunu {longest:0.0} sn; kare {1000 * took / Mathf.Max(1, frames):0.0} ms");
            Root.style.display = UnityEngine.UIElements.DisplayStyle.Flex;
        }
    }
}
