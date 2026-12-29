using System.Collections;
using System.IO;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Güvenlik odası (#993): boş 2. mekânda dört adım, her adımda kamera kartı; sonra gece ekranlar ve fedai gidince yarım güç. Resimler Builds/993/.
    public static class SecurityRoomGallery
    {
        static Game G => Game.I;
        static VisualElement Tab(string cat) => Hud.I.TabOf(cat);
        static VisualElement Card(string key) => Root.Query(className: "card").ToList().Find(c => (string)c.userData == key);
        static string CardText => string.Join(" | ", Card("camera")?.Query<Label>().ToList().Select(l => l.text) ?? new string[0]);
        static bool Says(string part) => Root.Query<Label>().ToList().Any(l => l.text.Contains(part) && l.worldBound.width > 0);

        [MenuItem("Casino/Güvenlik Odası Galerisi")]
        public static void Run() => PlayGallery.Run("GUVENLIK", Walk);

        static void Close() { var e = G.Find<Events>(); while (e.Card != null) { if (e.Card.result == null && !e.Card.stuck) e.Card.result = "x"; e.Continue(); } }
        static void Look(Vector2 at, float size = 3.4f) { IsoCamera.I.target = new Vector3(at.x + .6f, 0, at.y - .6f); IsoCamera.I.size = size; }

        static IEnumerator Step(int n, string wanted)
        {
            yield return 90; // kart kendiliğinden yenilensin
            bool locked = GameMode.Locked(Catalog.Get("camera"));
            Check(locked == (wanted != null), $"{n}. adımda kilit yanlış: {locked}");
            Check(Card("camera") != null, $"{n}. adımda kamera kartı yok");
            Check(wanted == null ? !CardText.Contains("Needs") : CardText.Contains(wanted), $"{n}. adımda kart: {CardText}");
            var scroll = Card("camera")?.GetFirstAncestorOfType<ScrollView>(); if (scroll != null) scroll.ScrollTo(Card("camera")); yield return 10;
            foreach (var l in Card("camera")?.Query<Label>().ToList() ?? new()) Check(l.worldBound.xMin >= Card("camera").worldBound.xMin - 1 && l.worldBound.xMax <= Card("camera").worldBound.xMax + 1, "kartta taşan yazı: " + l.text);
            Shot($"993/step_{n}"); yield return 3;
        }

        static IEnumerator Walk()
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "993"));
            KeepStory = false; KeepCard = false; GameRunner.I.StartNew(); yield return 5;
            Check(!GameMode.Locked(Catalog.Get("plant")) && GameMode.LockReason(Catalog.Get("camera")) == "Opens at venue 2", "1. mekânda kamera satılıyor");
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 3;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false); G.Find<FirstNight>().EndTour();
            G.Core.night = 12; G.Set(Stat.Cash, 200000, "Test"); Close(); Size(1280, 720); Settings.Text = TextSize.Large; yield return 30;
            var rooms = G.Find<Rooms>(); var staff = G.Find<Staff>();
            foreach (var c in World.I.data.items.Where(i => i.type == "camera").ToArray()) World.I.Remove(c.id);
            if (!Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn")); yield return 10;
            Click(Tab(Catalog.Get("camera").cat)); yield return 10;

            // 1: oda yok
            for (var step = Step(1, SecurityRoom.NoRoom); step.MoveNext();) yield return step.Current;
            // 2: oda alındı, masa yok
            Check(rooms.Buy(Rooms.Def(RoomKind.Security)), "oda alınamadı: " + rooms.WhyNot(Rooms.Def(RoomKind.Security)));
            for (var step = Step(2, SecurityRoom.NoDesk); step.MoveNext();) yield return step.Current;
            // 3: masa kondu, görevli yok
            int cash = G.Cash; var desk = Catalog.Get(SecurityRoom.Desk).NewData();
            var area = Rooms.Area(RoomKind.Security).Value; bool put = false;
            foreach (float z in new[] { area.yMin + .5f, area.center.y, area.center.y + .4f }) { (desk.x, desk.z) = (area.center.x, z); if (put = World.I.CanPlace(desk, out string why)) break; Debug.Log($"GUVENLIK masa {z:0.0}: {why}"); }
            Check(put, "masa odaya sığmadı"); World.I.Add(desk);
            for (var step = Step(3, SecurityRoom.NoGuard); step.MoveNext();) yield return step.Current;
            Check(G.Cash == cash - ItemStats.Price(desk), $"masanın bedeli: {cash - G.Cash}");
            var item = World.I.items[SecurityRoom.DeskOf(G).id];
            Look(area.center); BuildController.I.Select(item); yield return 60;
            Check(Says("No bouncer: half power"), "masanın paneli boş masayı yazmıyor"); Shot("993/desk_empty"); yield return 3;
            foreach (var l in Root.Q(className: "staff-seat").Query<Label>().ToList()) Check(l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x <= l.contentRect.width + 1, "panelde kesilen yazı: " + l.text);
            // 4: fedai panelden atanır
            var guard = staff.ForceHire(Role.Guard); StaffFloor.Sync(true); yield return 5;
            Click(Root.Query<Button>().ToList().Find(b => b.text == "Assign") ?? Root.Query<Label>().ToList().Find(l => l.text == "Assign")?.parent); yield return 10;
            Shot("993/desk_pick"); yield return 3;
            Click(Root.Query(className: "pick").ToList().FirstOrDefault()); yield return 10;
            if (SecurityRoom.Watcher(G) != guard) { Problems.Add("panelden atanmadı"); staff.Assign(guard, item.data.id); }
            Shot("993/desk_guard"); yield return 3; BuildController.I.Select(null);
            for (var step = Step(4, null); step.MoveNext();) yield return step.Current;

            // kamera alınır
            var cam = Catalog.Get("camera").NewData(); (cam.host, cam.u, cam.h) = (-1, 0, Catalog.Get("camera").hDef); World.I.Add(cam); yield return 10;
            Check(World.I.data.items.Exists(i => i.type == "camera"), "kamera konamadı");
            BuildController.I.Select(World.I.items[World.I.data.items.Find(i => i.type == "camera").id]); yield return 30;
            Check(!Says("Half power"), "görevli varken yarım güç yazıyor"); Shot("993/camera_full"); yield return 3;
            staff.Assign(guard, 0); BuildController.I.Select(null); yield return 3; BuildController.I.Select(World.I.items[World.I.data.items.Find(i => i.type == "camera").id]); yield return 30;
            Check(Says("Half power") && Zones.Power(G) == SecurityRoom.HalfPower, "fedai gidince yarım güç yazmıyor"); Shot("993/camera_half"); yield return 3;
            staff.Assign(guard, item.data.id); BuildController.I.Select(null); yield return 5;

            // haksız oyun uyarısı sert kuralda yazar, yumuşakta yazmaz (#1166)
            var dice = Catalog.Get("barbut").NewData(); (dice.x, dice.z) = (0, 0); HouseEdge.SetRule(dice, 1); var placed = World.I.Add(dice); yield return 5;
            BuildController.I.Select(placed); yield return 30;
            Check(Says("Over 10% average"), "sert masada haksız oyun uyarısı yok"); Shot("993/unfair"); yield return 3;
            BuildController.I.Select(null); World.I.Remove(placed.data.id); yield return 5;

            // oda penceresi ve personel
            Click(MenuButton("Rooms")); yield return 10;
            var name = Root.Query<Label>(className: "rooms-name").ToList().Find(l => l.text == "Security room"); Check(name != null, "oda kartı yok");
            if (name?.GetFirstAncestorOfType<ScrollView>() is { } list) list.scrollOffset = new Vector2(0, 99999); yield return 10;
            Shot("993/rooms"); yield return 3; TycoonHud.I.CloseWindow(); yield return 3;

            Settings.Text = TextSize.Normal; yield return 5;
            // gece: ekranlar fedai oturunca yanar
            ClubVenue.Furnish(G, false); staff.Assign(guard, item.data.id); Close(); yield return 5;
            Look(area.center, 2.6f); yield return 60;
            Check(!SecurityScreens.I.Lit, "gündüz ekran yanıyor"); Shot("993/day"); yield return 3;
            Check(G.OpenNight(), "kapılar açılmadı: " + G.WhyClosed()); Close(); yield return 5;
            for (int f = 0; f < 3000 && !SecurityScreens.I.Lit; f++) { Close(); yield return 1; }
            Check(SecurityScreens.I.Lit, "gece ekran yanmadı"); yield return 120;
            Look(area.center, 2.6f); yield return 60; Shot("993/night_close"); yield return 3;
            Look(area.center, 6f); yield return 60; Shot("993/night_wide"); yield return 3;
            Check(SecurityScreens.I.Shots <= 3, "ekran resmi sık çekiliyor: " + SecurityScreens.I.Shots);
            Debug.Log($"GUVENLIK {SecurityScreens.I.Shots} resim çekildi");
            Debug.Log(Problems.Count == 0 ? "GUVENLIK OK" : "GUVENLIK SORUN " + string.Join("; ", Problems));
        }
    }
}
