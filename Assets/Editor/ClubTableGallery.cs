using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kulübün kiralık masası (#938): kart, masa paneli, gece, rapor ve üç gece sonra. Resimler Builds/club_*.png.
    public static class ClubTableGallery
    {
        [MenuItem("Casino/Kulüp Masası Galerisi")]
        public static void Run() => PlayGallery.Run("KULUP", Walk);

        static Game G => Game.I;
        static VisualElement Root => TycoonHud.I.GetComponent<UIDocument>().rootVisualElement;
        static bool Says(string text) => Object.FindObjectsByType<UIDocument>(FindObjectsSortMode.None).Any(d => d.rootVisualElement.Query<Label>().ToList().Any(l => l.text.Contains(text)));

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
            G.Set(Stat.Cash, 60000, "Test");
            yield return 10;
            CasinoVenue.Furnish(G);
            yield return 10;
            var staff = G.Find<Staff>();
            foreach (var r in new[] { Role.Waiter, Role.Bartender, Role.Cashier }) if (!staff.Has(r)) staff.ForceHire(r);
            staff.FillTables();
            G.Set(Stat.Reputation, 60, "Test"); G.Set(Stat.Heat, 10, "Test");
            var events = G.Find<Tycoon.Events>(); var club = G.Find<ClubTable>();
            events.Data.waiting.Clear(); Hud.I.ClosePanels();
            yield return 60;

            // ---------- kart ----------
            KeepCard = true;
            Check(events.Try(ClubTable.Card) == null, "kart açılmadı"); yield return 90;
            Shot("club_card"); yield return 2;
            events.Pick("lease"); yield return 60;
            Shot("club_answer"); yield return 2;
            events.Continue(); KeepCard = false; yield return 30;
            Check(club.Active && club.NightsLeft == 3, "masa kiralanmadı");
            var table = World.I.items[club.Data.table];

            // ---------- masanın paneli ----------
            BuildController.I.Select(table); yield return 40;
            Check(Says(ClubTable.Leased), "panelde kirada yazmıyor");
            Check(!Root.Query(className: "edge-rule").ToList().Any(), "panelde kural düğmesi var");
            Shot("club_panel"); yield return 2;
            BuildController.I.Select(null); yield return 5;

            // ---------- gece ----------
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            float limit = Time.realtimeSinceStartup + 80;
            int want = Mathf.Min(ClubNumbers.Members, table.seats.Count(s => s.spec.kind == SeatKind.Table));
            while (club.Members.Count(a => a && a.Using) < want && Time.realtimeSinceStartup < limit) yield return 1;
            Check(club.Members.Count(a => a && a.Using && a.seat.item == table) == want, $"masada {club.Members.Count(a => a && a.Using)} üye oturuyor, beklenen {want}");
            IsoCamera.I.target = table.transform.position; IsoCamera.I.size = 3.6f; yield return 60;
            Shot("club_night"); yield return 2;
            Check(G.Find<EdgePanel>().Clicked(table), "masaya tıklanmıyor"); yield return 20;
            Check(!Root.Query(className: "edge-raise").ToList().Any(), "gece kural düğmesi var");
            Shot("club_night_panel"); yield return 2;
            G.Find<EdgePanel>().Clicked(table);
            foreach (var a in club.Members) if (a) { Check(G.Find<GuestPanel>().Clicked(a), "üyeye tıklanmıyor"); break; }
            limit = Time.realtimeSinceStartup + 120;
            while (G.Clock < ClubNumbers.PayAt + 1 && Time.realtimeSinceStartup < limit) yield return 1;
            Check(club.Income >= ClubNumbers.Lease(3), $"kira ödenmedi: {club.Income}");
            limit = Time.realtimeSinceStartup + 60;
            while (G.Phase != Phase.Report && Time.realtimeSinceStartup < limit) yield return 1;
            yield return 90;
            Check(Says(ClubTable.Lease) && Says(ClubTable.Bar), "raporda kira ya da bar satırı yok");
            Shot("club_report"); yield return 2;
            Check(Crowd.I.all.All(a => !club.IsMember(a)), "üye salonda kaldı");

            // ---------- üçüncü geceden sonra ----------
            for (int i = 0; i < 2; i++) { G.NextDay(); yield return 20; G.SkipNight(); yield return 20; }
            Check(!club.Active, "kira bitmedi"); G.NextDay(); yield return 60;
            Hud.I.ClosePanels(); yield return 10;
            BuildController.I.Select(World.I.items[table.data.id]); yield return 40;
            Check(Root.Query(className: "edge-rule").ToList().Any() && !Says(ClubTable.Leased + " for"), "masa geri dönmedi");
            Shot("club_after"); yield return 2;
        }
    }
}
