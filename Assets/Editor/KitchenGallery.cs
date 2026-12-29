using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Mutfak (#1005): oda, aşçı, kapaklı tepsi, masadaki müşteri ve rapor. Resimler Builds/kitchen_*.png.
    public static class KitchenGallery
    {
        [MenuItem("Casino/Mutfak Galerisi")]
        public static void Run() => PlayGallery.Run("MUTFAK", Walk);

        static Game G => Game.I;
        static VisualElement Root => TycoonHud.I.GetComponent<UIDocument>().rootVisualElement;
        static bool Says(string text) => Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None).Any(d => d.rootVisualElement.Query<Label>().ToList().Any(l => l.text.Contains(text)));
        static void Look(Vector2 at, float size) { IsoCamera.I.target = new Vector3(at.x, 0, at.y); IsoCamera.I.size = size; }

        static IEnumerator Walk()
        {
            Size(1280, 720);
            GameRunner.I.StartNew();
            yield return 10;
            G.MoveIn(VenueDefs.Of(3).Make(), 0);
            yield return 2;
            IntroStage.I.End();
            G.Find<HouseWay>().Skip();
            G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            G.Set(Stat.Cash, 90000, "Test");
            yield return 10;
            // önce mutfak: hazır salon geniş odalarla dolunca yer kalmaz
            Check(G.Find<Rooms>().OpenFree(RoomKind.Kitchen), "mutfağa yer yok");
            yield return 5;
            CasinoVenue.Furnish(G);
            yield return 10;
            var staff = G.Find<Staff>();
            foreach (var r in new[] { Role.Waiter, Role.Bartender, Role.Cashier }) if (!staff.Has(r)) staff.ForceHire(r);
            staff.FillTables();
            G.Set(Stat.Reputation, 70, "Test"); G.Set(Stat.Heat, 5, "Test");
            G.Find<Tycoon.Events>().Data.waiting.Clear(); Hud.I.ClosePanels();
            yield return 60;

            // ---------- oda ----------
            var room = Rooms.Area(RoomKind.Kitchen).Value;
            Look(room.center, 2.6f); yield return 60;
            Shot("kitchen_room"); yield return 2;
            IsoCamera.I.Frame(); yield return 40;
            Shot("kitchen_hall"); yield return 2;
            // oda kartındaki resim (Resources/Rooms/Kitchen.jpg) bunun 480x360'ıdır
            Size(800, 600); Root.style.display = DisplayStyle.None; Look(room.center, 2.2f); yield return 60;
            Shot("kitchen_card"); yield return 2;
            Root.style.display = DisplayStyle.Flex; Size(1280, 720); yield return 10;

            // ---------- gece: sipariş, pencere, masa ----------
            // tabak yalnız masada kalır: siparişi makinedeki müşteri vermesin
            foreach (var p in World.I.items.Values.Where(p => p.Bets == null && HouseEdge.Of(p.data.type) != null).ToList()) World.I.Remove(p.data.id);
            G.Venue.hall = World.I.data; yield return 5;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            var sim = G.Find<NightShift>().Sim; int paid = 0;
            sim.Ate += (_, pay) => paid += pay;
            float limit = Time.realtimeSinceStartup + 60;
            while (sim.Inside.Count(x => x.table != null && x.hands > 0) < 3 && Time.realtimeSinceStartup < limit) yield return 1;
            Check(G.Find<Kitchen>().Cook, "aşçı yok");
            Look(room.center, 2.6f); yield return 40;
            Shot("kitchen_cook"); yield return 2;
            // müşteri tabağı gelmeden parasını bitirip kalkabilir: bir servis tamamlanana kadar izlenir
            bool tray = false, given = false, passed = false; limit = Time.realtimeSinceStartup + 130;
            string was = null;
            while (!given && G.Phase == Phase.Night && Time.realtimeSinceStartup < limit)
            {
                if (!Crowd.I.all.Exists(StaffFloor.IsServingDrink)) sim.OrderMeal();
                yield return 1;
                var on = Crowd.I.all.Find(StaffFloor.IsServingDrink); string now = !on ? "yok" : StaffFloor.FetchesFood(on) ? "pencereye" : on.body.Covered ? "masaya" : "icki";
                if (now != was) Debug.Log($"MUTFAK servis {G.Clock:F1}: {was = now} {(on ? on.Pos : default)}");
                if (!passed && G.Find<Kitchen>().AtWindow)
                {
                    // aşçı tabağı pencereden garsona uzatır (#1172)
                    Look(room.center, 1.8f); passed = true; yield return 5; Shot("kitchen_window");
                    for (int i = 0; i < 600 && !Object.FindAnyObjectByType<TablePlate>(); i++) yield return 1;
                    Check(Object.FindAnyObjectByType<TablePlate>(), "tabak elden ele geçmedi"); yield return 6; Shot("kitchen_pass"); yield return 1;
                }
                if (Crowd.I.all.Find(a => a && a.worker != null && a.body.Covered) is not { } carrier) continue;
                Look(carrier.Pos2, 2.2f);
                if (!tray) { yield return 12; Shot("kitchen_tray"); tray = true; }
                if (!Object.FindObjectsByType<TablePlate>(FindObjectsSortMode.None).Any(p => p.transform.Find("Lid"))) continue; // masadaki servis, penceredeki uzatma değil
                int before = paid; yield return 6;
                Shot("kitchen_table"); given = true;
                for (int i = 0; i < 200 && carrier && carrier.body.Covered; i++) yield return 1;
                Check(!carrier || !carrier.body.Covered, "kapak tepside kaldı"); Check(paid > before, "yemeğin parası yazılmadı");
                var laid = Object.FindObjectsByType<TablePlate>(FindObjectsSortMode.None).FirstOrDefault(p => p.Laid);
                Check(laid, "tabak masada kalmadı");
                if (laid) { Look(new Vector2(laid.transform.position.x, laid.transform.position.z), 1); yield return 40; Shot("kitchen_plate"); yield return 1; }
            }
            Check(passed, "aşçı pencereye gelmedi");
            Check(tray, "garson kapaklı tepsi taşımıyor"); Check(given, "tabak masaya verilmedi");
            IsoCamera.I.Frame();
            limit = Time.realtimeSinceStartup + 90;
            while (G.Phase != Phase.Report && Time.realtimeSinceStartup < limit) yield return 1;
            yield return 90;
            Check(Says("Food"), "raporda Food satırı yok");
            Check(!G.Find<Kitchen>().Cook, "aşçı sabaha kaldı");
            Shot("kitchen_report"); yield return 2;
        }
    }
}
