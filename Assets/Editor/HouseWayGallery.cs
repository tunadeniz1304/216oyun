using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Evin tarzı (#849): üç kapı kartı, Venue penceresi ve üç ışık. Resimler Builds/way_*.png.
    public static class HouseWayGallery
    {
        [MenuItem("Casino/Evin Tarzı Galerisi")]
        public static void Run() => PlayGallery.Run("TARZ", Walk);

        static Game G => Game.I;

        static IEnumerator Walk()
        {
            KeepCard = true; GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            var ev = G.Find<Events>(); var house = G.Find<HouseWay>();
            foreach (int tier in new[] { 2, 3 })
            {
                G.Find<Moving>().Jump(tier); yield return 5; IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll();
                if (tier == 2) ClubVenue.Furnish(G); else CasinoVenue.Furnish(G);
                G.Set(Stat.Cash, 60000, "Test"); yield return 90; house.ResetData(); ev.Data.waiting.Clear(); yield return 40;
                Check(ev.Card?.what.Id == HouseWay.Card, tier + ": ilk sabah kart gelmedi"); Shot($"way_{tier}_card"); yield return 2;
                if (ev.Card == null) continue;
                ev.Pick("high"); yield return 5; ev.Continue(); yield return 20;
                var button = Hud.I.GetComponent<UIDocument>().rootVisualElement.Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == "Venue"); Check(button != null, "Venue düğmesi yok"); if (button != null) Click(button);
                yield return 30; Shot($"way_{tier}_venue"); yield return 2; TycoonHud.I.CloseWindow();
                Check(G.OpenNight(), tier + ": gece açılmadı " + G.WhyClosed()); while (G.Phase == Phase.Night && G.Clock < 25) { G.Tick(.03f); ev.Queue.Clear(); while (ev.Card != null) { if (ev.Card.result == null && !ev.Card.stuck) ev.Pick(ev.TimeoutChoice.key); ev.Continue(); } yield return 1; }
                Hud.I.SetSpeed(0); IsoCamera.I.Frame();
                foreach (var w in new[] { Way.None, Way.High, Way.Full, Way.Back }) { house.Data.way = w; yield return 90; Shot($"way_{tier}_night_{w}"); yield return 2; }
                Hud.I.SetSpeed(1); while (G.Phase is Phase.Night or Phase.Closing) { G.Tick(.2f); while (ev.Card != null) { if (ev.Card.result == null && !ev.Card.stuck) ev.Pick(ev.TimeoutChoice.key); ev.Continue(); } yield return 1; }
                G.NextDay(); yield return 5;
            }
        }
    }
}
