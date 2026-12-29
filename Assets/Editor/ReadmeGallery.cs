using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// README'deki görüntülerin adayları: dolu geceler arayüzsüz ve yakından, ekranlar arayüzle. Builds/readme_*.png.
    /// RunMenus ana menüyü, dükkânı, personeli ve yeni modelleri çeker.
    /// Seçilenler küçültülüp docs/gorseller/ içine konur; gazete CasinoOpeningGallery'den.
    public static class ReadmeGallery
    {
        [MenuItem("Casino/README Görselleri")]
        public static void Run() => PlayGallery.Run("README", Halls);
        [MenuItem("Casino/README Ekran Görselleri")]
        public static void RunScreens() => PlayGallery.Run("README EKRAN", Screens);
        [MenuItem("Casino/README Menü Görselleri")]
        public static void RunMenus() => PlayGallery.Run("README MENU", Menus);

        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        const int Quiet = 45;
        static void Shot(string name) => PlayGallery.Shot("readme_" + name);

        /// Arayüzsüz, istenen yerden ve yakınlıktan.
        static IEnumerator Bare(string name, float x, float z, float size)
        {
            Root.style.display = DisplayStyle.None;
            IsoCamera.I.target = new Vector3(x, 0, z);
            IsoCamera.I.size = size;
            yield return Quiet;
            Shot(name);
            Root.style.display = DisplayStyle.Flex;
        }

        static IEnumerator Go(int tier)
        {
            Check(G.Find<Moving>().Jump(tier) == null && G.Venue.tier == tier, $"{tier}. mekâna geçilemedi");
            IntroStage.I.End();
            G.Core.seed = 338;
            G.Set(Stat.Cash, 80000, "Test");
            yield return 5;
            if (tier == 1) Furnish();
            else Check((tier == 2 ? ClubVenue.Furnish(G) : CasinoVenue.Furnish(G)) == 0, "eşyalar sığmadı");
            G.Set(Stat.Cash, tier == 1 ? 2400 : tier == 2 ? 14200 : 48600, "Test");
        }

        static void Furnish()
        {
            G.Find<Renovation>().DoAll();
            G.Find<Rooms>().OpenAll();
            var staff = G.Find<Staff>();
            foreach (var (type, x, z) in new[] { ("hilo", -2f, 2f), ("barbut", 1.6f, .2f), ("hilo", -2f, -1.4f), ("tombala", 1.8f, -1.9f), ("highcard", 0f, 3.1f), ("jukebox", -3.6f, 3.6f), ("plant", 4f, 3.6f), ("sofa", 3f, 3.6f), ("rug", 0f, 1f) })
            {
                var d = Catalog.Get(type).NewData();
                (d.x, d.z) = (x, z);
                World.I.ClampToRoom(d);
                if (!World.I.CanPlace(d, out _)) continue;
                World.I.Add(d);
                if (Staff.NeedsDealer(d)) staff.Assign(staff.ForceHire(Role.Dealer), World.I.data.items[^1].id);
            }
            foreach (var (room, type) in new[] { (RoomKind.Bar, "bar"), (RoomKind.Toilet, "wc") }) InRoom(room, type);
            foreach (var role in new[] { Role.Bartender, Role.Waiter, Role.Guard }) staff.ForceHire(role);
        }

        /// Eşyayı odada sığdığı ilk yere koyar.
        static void InRoom(RoomKind room, string type)
        {
            if (Rooms.Area(room) is not { } area) return;
            foreach (int rot in new[] { 0, 90, 180, 270 })
                for (float z = area.yMax; z > area.yMin; z -= .2f)
                    for (float x = area.xMin; x < area.xMax; x += .2f)
                    {
                        var d = Catalog.Get(type).NewData();
                        (d.x, d.z, d.rot) = (x, z, rot);
                        if (World.I.CanPlace(d, out _)) { World.I.Add(d); return; }
                    }
            Debug.Log($"README {type} odaya sığmadı");
        }

        static IEnumerator Night(float until)
        {
            G.Find<CityNights>().Data.holiday = G.Night;
            G.Set(Stat.Reputation, 80, "Test");
            Events.Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(1);
            while (G.Clock < until && G.Phase == Phase.Night) yield return 1;
        }

        static IEnumerator Halls()
        {
            GameRunner.I.StartNew();
            yield return 5;
            for (int tier = 1; tier <= 3; tier++)
            {
                for (var e = Go(tier); e.MoveNext();) yield return e.Current;
                Size(1920, 1080);
                for (var e = Night(tier == 1 ? 60 : 34); e.MoveNext();) yield return e.Current;
                IsoCamera.I.Frame();
                yield return Quiet;
                Shot($"{tier}_full");
                Size(1280, 960);
                Root.style.display = DisplayStyle.None;
                IsoCamera.I.Frame();
                yield return Quiet;
                Shot($"{tier}_square");
                Root.style.display = DisplayStyle.Flex;
                Size(1920, 1080);
                foreach (var (name, x, z, s) in tier == 1 ? new[] { ("a", 0f, 0f, 4.6f), ("b", 0f, 1f, 3.4f) }
                    : tier == 2 ? new[] { ("a", 0f, 0f, 6.5f), ("b", -3f, 1f, 4.8f), ("c", 3f, -2f, 4.8f), ("vip", 4f, -7f, 3.6f) }
                    : new[] { ("a", 0f, -1f, 7.5f), ("b", 2f, -3f, 5.6f), ("c", 5f, -5f, 4.6f), ("d", -4f, 1f, 5.6f), ("e", 5f, 2f, 5.6f) })
                    for (var e = Bare($"{tier}_{name}", x, z, s); e.MoveNext();) yield return e.Current;
                if (tier == 3)
                {
                    // kapak: arayüz açık, salon yakında
                    IsoCamera.I.target = new Vector3(0, 0, -1);
                    IsoCamera.I.size = 7;
                    yield return Quiet;
                    Shot("3_cover");
                    var r = Rooms.Area(RoomKind.Stage).Value;
                    for (var e = Bare("3_stage", r.center.x, r.center.y + .3f, 2.9f); e.MoveNext();) yield return e.Current;
                    for (var e = Bare("3_stage_wide", r.center.x - 1.5f, r.center.y + 1.5f, 4); e.MoveNext();) yield return e.Current;
                }
                IsoCamera.I.Frame();
                G.SkipNight();
                G.NextDay();
                yield return 10;
            }
        }

        static IEnumerator Screens()
        {
            Size(1920, 1080);
            GameRunner.I.StartNew();
            yield return 5;
            for (var e = Go(2); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Reputation, 58, "Test");
            Events.Data.waiting.Clear();
            Check(G.Find<CityMap>().Open(), "harita açılmadı");
            Click(Pin("Casino"));
            yield return Quiet;
            Shot("map_casino");
            G.CloseMap();
            yield return 10;

            // olay kartları
            KeepCard = true;
            for (var e = Night(24); e.MoveNext();) yield return e.Current;
            IsoCamera.I.Frame();
            foreach (var id in new[] { "6.5", "7.3", "5.1", "7.1", "3.2" })
            {
                while (Events.Card is { } open) { if (open.result == null) Events.Pick(open.choices.First(c => c.why == null).key); Events.Continue(); yield return 1; }
                if (Events.Try(id) is { } why) { Debug.Log($"README EKRAN {id}: {why}"); continue; }
                yield return Quiet;
                Shot("card_" + id.Replace('.', '_'));
            }
            while (Events.Card is { } last) { if (last.result == null) Events.Pick(last.choices.First(c => c.why == null).key); Events.Continue(); yield return 1; }

            // ilk baskının sahnesi, sonra kartı
            KeepStory = true;
            G.Set(Stat.Heat, 85, "Test");
            Check(Events.Try("5.4") == null, "baskın çağrılamadı");
            int seen = -1;
            yield return 2;
            for (float end = Time.unscaledTime + 25; SceneStage.I.Playing && Time.unscaledTime < end;)
            {
                if (SceneStage.I.BeatNow != seen)
                {
                    seen = SceneStage.I.BeatNow;
                    for (float t = Time.unscaledTime + 2; Time.unscaledTime < t && SceneStage.I.Playing;) yield return 1;
                    Shot("raid_" + seen);
                }
                yield return 1;
            }
            yield return Quiet;
            Shot("raid_card");
            KeepStory = KeepCard = false;
        }

        /// Ana menü, dükkân, personel ve F1 paneli: arayüzün kendisi görünsün diye gündüz ve arayüzle.
        static IEnumerator Menus()
        {
            Size(1920, 1080);
            GameRunner.I.StartNewSlot(1);
            yield return 5;
            for (var e = Go(2); e.MoveNext();) yield return e.Current;
            G.Core.night = 14;
            G.Set(Stat.Cash, 48600, "Test");
            G.Set(Stat.Reputation, 62, "Test");
            Events.Data.waiting.Clear();
            yield return 260; // hedef bildirimleri geçsin
            BuildController.I.Select(null);
            IsoCamera.I.target = new Vector3(1, 0, -1);
            IsoCamera.I.size = 6;
            if (!Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn"));
            Click(Hud.I.TabOf("Masalar"));
            yield return Quiet;
            Shot("shop_tables");
            BuildController.I.SelectGroup(World.I.items.Values.Where(i => i.data.type is "roulette" or "blackjack" or "fortune").Take(3).ToList());
            yield return Quiet;
            Shot("shop_group");
            BuildController.I.Select(null);
            Click(Root.Q(className: "drawer-close"));

            var staff = G.Find<Staff>();
            foreach (var role in new[] { Role.Guard, Role.Janitor, Role.Waiter }) staff.ForceHire(role);
            for (int i = 0; i < staff.All.Count; i++) (staff.All[i].skill, staff.All[i].loyalty) = (2 + i % 4, 3 + i % 3);
            Click(MenuButton("Staff"));
            yield return Quiet;
            Shot("staff_team");
            Click(Root.Query(className: "staff-btn").ToList().Find(b => b.Query<Label>().ToList().Any(l => l.text == "Hire")));
            yield return 5;
            // ilk tık fiyatı sorar, ikincisi adayları yeniler
            foreach (var says in new[] { "New candidates", "Sure?" }) { Click(Root.Query<Label>().ToList().Find(l => l.text.StartsWith(says))?.parent); yield return 5; }
            yield return 90;
            Shot("staff_hire");
            TycoonHud.I.CloseWindow();
            yield return 10;

            GameRunner.I.ToMenu();
            yield return 120;
            Shot("menu");

            // Blender'da çizilen eşyalar yan yana (#1171)
            GameRunner.I.StartNewSlot(2);
            yield return 5;
            G.MoveIn(VenueDefs.Of(3).Make(), 0);
            yield return 2;
            IntroStage.I.End();
            G.Set(Stat.Cash, 90000, "Test");
            G.Find<Renovation>().DoAll();
            foreach (var i in World.I.items.Values.Where(i => !i.def.wall && Mathf.Abs(i.data.x) < 7).ToList()) World.I.Remove(i.data.id);
            foreach (var (type, x, z) in new[] { ("cigmachine", -5.2f, 2.6f), ("cashmachine", -3.95f, 2.6f), ("changemachine", -2.7f, 2.6f), ("ticketkiosk", -1.45f, 2.6f), ("photobooth", .2f, 2.6f), ("arcade", 1.85f, 2.6f),
                ("airhockey", -4.2f, .3f), ("foosball", -1.2f, .3f), ("pinball", .9f, .4f), ("champagne", 2.5f, .5f), ("goldphone", 3.7f, .5f), ("roulette", -3.4f, -2.2f), ("poker", 2.2f, -2.4f) })
            {
                var d = Catalog.Get(type).NewData();
                (d.x, d.z) = (x, z);
                if (World.I.CanPlace(d, out var why)) World.I.Add(d); else Debug.Log($"README {type}: {why}");
            }
            BuildController.I.Select(null);
            yield return 40;
            for (var e = Bare("models", -.7f, .8f, 3.1f); e.MoveNext();) yield return e.Current;
        }
    }
}
