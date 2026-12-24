using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Salonu genişletme (#449): dolu kumarhanede pencereden alır, yeni yere masa koyar, müşteri oturana kadar bekler, kaydedip açar.
    /// Resimler Builds/wider_*.png.
    public static class WiderGallery
    {
        static Game G => Game.I;
        static World W => World.I;

        [MenuItem("Casino/Geniş Salon Galerisi")]
        public static void Run() => PlayGallery.Run("GENIS", Walk);
        static VisualElement Buy => Root.Q(className: "rooms-wider")?.Q(className: "rooms-buy");
        static void Over(VisualElement e) { using var move = PointerEnterEvent.GetPooled(); move.target = e; e.SendEvent(move); }
        /// Eşyanın kapıya göre yeri: genişleme bunu değiştirmez.
        static Vector2 FromDoor(PlacedItem p) => new(p.transform.position.x + W.data.room.w / 2, p.transform.position.z);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew(); yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            int left = CasinoVenue.Furnish(G);
            if (left > 0) Debug.Log($"GENIS {left} eşya konamadı");
            G.Set(Stat.Cash, 150000, "Test");
            yield return 200;
            Shot("wider_1_before");
            var was = W.items.Values.ToDictionary(p => p.data.id, FromDoor);
            string rooms = string.Join(" ", RoomOrder.Sorted(W.data).Select(z => z.room));
            float width = W.data.room.w;

            Click(MenuButton("Rooms")); yield return 20;
            Over(Root.Q(className: "rooms-wider")); yield return 10;
            Shot("wider_2_window");
            var body = Root.Q(className: "he-window").worldBound;
            Check(body.yMax <= Root.worldBound.yMax && body.yMin >= Root.worldBound.yMin, $"pencere taşıyor: {body}");
            int cash = G.Cash; // mobilya alımı hedef ödülü getirmiş olabilir
            Click(Buy); yield return 8;
            Check(!Rooms.IsWide && G.Cash == cash, "tek tıkla alındı");
            Shot("wider_3_ask");
            Click(Buy); yield return 10;
            Check(Rooms.IsWide && G.Cash == cash - Rooms.WiderPrice, $"alınmadı: {G.Cash}");
            Shot("wider_4_mine");
            TycoonHud.I.CloseWindow();
            for (float end = Time.realtimeSinceStartup + 2; Time.realtimeSinceStartup < end;) yield return 1;
            Shot("wider_5_after");
            Check(Mathf.Approximately(W.data.room.w, width + Rooms.WiderBy), $"salon {W.data.room.w} m");
            Check(string.Join(" ", RoomOrder.Sorted(W.data).Select(z => z.room)) == rooms, "odaların sırası değişti");
            foreach (var p in W.items.Values)
            {
                var gap = FromDoor(p) - was[p.data.id];
                // sağ duvarda asılı duran duvarla birlikte uzaklaşır
                if (p.data.host != -2 && gap.magnitude > .02f) Problems.Add($"{p.data.type} kaydı: {gap}");
                if (!W.CanPlace(p.data, out var why, false)) Problems.Add($"{p.data.type} artık duramıyor: {why}");
            }

            // ---------- yeni yere masa ----------
            var d = Catalog.Get("roulette").NewData();
            (d.x, d.z, d.len) = (W.data.room.w / 2 - 3, 3.2f, 4);
            Check(W.CanPlace(d, out var bad), "yeni yere rulet konamadı: " + bad);
            var table = W.Add(d);
            var staff = G.Find<Staff>();
            staff.Assign(staff.ForceHire(Role.Dealer), table.data.id);
            int id = table.data.id;
            yield return 60;
            Check(table.seats.Any(s => Agent.Reachable(s)), "yeni masaya yürünmüyor");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(3);
            for (float end = Time.realtimeSinceStartup + 60; Time.realtimeSinceStartup < end && G.Phase == Phase.Night && !table.seats.Any(s => !s.IsStaff && s.user && s.user.Seated);) yield return 1;
            Check(table.seats.Any(s => !s.IsStaff && s.user && s.user.Seated), "yeni masaya kimse oturmadı");
            Shot("wider_6_night");
            G.SkipNight(); yield return 5;
            Check(G.Find<NightShift>().Sim.Plan.tables.Find(t => t.id == id)?.hands > 0, "yeni masada el oynanmadı");
            G.NextDay(); yield return 30;

            // ---------- kaydet, aç ----------
            GameRunner.I.ToMenu(); yield return 10;
            GameRunner.I.Continue(); yield return 60;
            Check(Rooms.IsWide && Mathf.Approximately(W.data.room.w, width + Rooms.WiderBy) && W.items.ContainsKey(id), "kayıttan sonra salon geniş değil");
            Shot("wider_7_loaded");
        }
    }
}
