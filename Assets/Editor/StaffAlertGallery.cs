using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Gergin gece (#924): aynı kişiler sakinken ve ısı 60 iken. Resimler Builds/alert_*.png.
    public static class StaffAlertGallery
    {
        [MenuItem("Casino/Gergin Gece Galerisi")]
        public static void Run() => PlayGallery.Run("GERGIN", Walk);

        static Game G => Game.I;
        static readonly Role[] Roles = { Role.Doorman, Role.Cashier, Role.Dealer, Role.Waiter };

        static void Clear()
        {
            var ev = G.Find<Events>();
            while (ev.Card != null) { if (ev.Card.result == null && !ev.Card.stuck) ev.Pick(ev.TimeoutChoice.key); ev.Continue(); }
        }

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Find<Moving>().Jump(3); yield return 5; IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<Renovation>().DoAll(); CasinoVenue.Furnish(G);
            G.Set(Stat.Cash, 90000, "Test"); yield return 30;
            var staff = G.Find<Staff>();
            foreach (var r in Roles) if (!staff.Has(r)) staff.ForceHire(r);
            G.Find<Rooms>().OpenOffice(); yield return 10;
            var office = G.Venue.hall.rooms.Find(z => z.Is(RoomKind.Office)); Check(office != null, "müdür odası açılmadı");
            G.Set(Stat.Heat, 20, "Test"); G.Set(Stat.Reputation, 15, "Test");
            Clear(); Check(G.OpenNight(), "gece açılmadı " + G.WhyClosed());
            var root = Hud.I.GetComponent<UIDocument>().rootVisualElement;
            Hud.I.SetSpeed(1);
            for (int i = 0; i < 500; i++) { Clear(); yield return 1; }
            foreach (var mood in new[] { "calm", "tense", "after" })
            {
                G.Set(Stat.Heat, mood == "tense" ? 60 : 20, "Test"); // F1'deki "Police light 60" ile aynı
                float from = G.Clock; while (G.Clock < from + StaffAlert.Slowest + 2 && G.Phase == Phase.Night) { Clear(); yield return 1; }
                int on = staff.All.Count(StaffAlert.On);
                Check(on == (mood == "tense" ? staff.All.Count : 0), $"{mood}: sıkı düzende {on} kişi");
                Check(GaugeInfo.HeatNote(G).Contains("Staff on alert") == (mood == "tense"), $"{mood}: ipucu yanlış");
                root.style.display = DisplayStyle.None;
                foreach (var r in Roles)
                {
                    var a = Crowd.I.all.Find(x => x && x.worker != null && x.worker.Role == r && (r is Role.Waiter or Role.Doorman ? x.StateName == "Think" : x.Using));
                    for (int i = 0; !a && i < 400; i++) { Clear(); yield return 1; a = Crowd.I.all.Find(x => x && x.worker != null && x.worker.Role == r && (r is Role.Waiter or Role.Doorman ? x.StateName == "Think" : x.Using)); }
                    if (!a) { Debug.Log($"GERGIN {mood} {r} bulunamadı"); continue; }
                    IsoCamera.I.target = a.transform.position + Vector3.up * .3f; IsoCamera.I.size = 1.5f; yield return 40;
                    Shot($"alert_{mood}_{r}"); yield return 2;
                }
                var at = HallPlan.Of(office).center; IsoCamera.I.target = new Vector3(at.x, .4f, at.y); IsoCamera.I.size = 2.6f; IsoCamera.I.Turn(1); IsoCamera.I.Turn(1); IsoCamera.I.target = new Vector3(at.x, .4f, at.y); IsoCamera.I.size = 2.6f; yield return 90; // sahnenin perdesi kapatmasın
                Shot($"alert_{mood}_office"); yield return 2; IsoCamera.I.Turn(1); IsoCamera.I.Turn(1);
                root.style.display = DisplayStyle.Flex; IsoCamera.I.Frame(); yield return 40;
                var gauge = root.Q("gauge Heat");
                using (var e = PointerEnterEvent.GetPooled()) { e.target = gauge; gauge.SendEvent(e); }
                yield return 15; Shot($"alert_{mood}_hall"); yield return 2;
                using (var e = PointerLeaveEvent.GetPooled()) { e.target = gauge; gauge.SendEvent(e); }
                Debug.Log($"GERGIN {mood}: {on} kişi, saat {G.Clock:0}, {G.Phase}");
            }
        }
    }
}
