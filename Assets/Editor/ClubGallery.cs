using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Gece kulübü (#331). Run: arka odadan kulübe taşınmayı oyunun içinde gezer, resimleri Builds/club_*.png. Speed: 60 müşterili gecede kare süresini ölçer.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class ClubGallery
    {
        const int Quiet = 40;
        static Game G => Game.I;
        static World W => World.I;
        static Staff Staff => G.Find<Staff>();
        static VisualElement MoveWindow => Root.Q(className: "move-window");

        // ---------- gezinti ----------
        [MenuItem("Casino/Kulüp Galerisi")]
        public static void Run() => PlayGallery.Run("KULUP", Walk);

        static IEnumerator Walk()
        {
            for (var e = ToTheMap(); e.MoveNext();) yield return e.Current;

            // ---------- personel seçme ----------
            Click(Root.Q(className: "map-buy"));
            yield return Quiet;
            Check(MoveWindow != null && G.Venue.tier == 1, "taşınma ekranı açılmadı");
            for (var e = Sizes("1_pick"); e.MoveNext();) yield return e.Current;
            Click(Root.Q(className: "move-back"));
            yield return 4;
            Check(MoveWindow == null && G.Phase == Phase.Map && G.Venue.tier == 1, "geri dönmek bir şeyi değiştirdi");

            // parası ucu ucuna yeten: ilk masaya para kalmayacağı ekranda söylenir
            G.Set(Stat.Cash, 6150, "Test");
            yield return 4;
            Click(Root.Q(className: "map-buy"));
            yield return Quiet;
            Look("1_pick_no_money");
            Check(Root.Q<Label>(className: "move-note")?.text.Contains("need a loan") == true, "masa parası kalmadığı söylenmedi");
            Click(Root.Q(className: "move-back"));
            G.Set(Stat.Cash, 6400, "Test");
            yield return 4;

            Click(Root.Q(className: "map-buy"));
            yield return 4;
            foreach (int i in new[] { 1, 4 }) { Click(MoveWindow.Query(className: "move-row").ToList()[i]); yield return 2; }
            yield return Quiet;
            Look("1_pick_two_stay");
            int all = Staff.All.Count, items = G.Venue.hall.items.Count;
            Click(Root.Q(className: "old-pick")); // arka odaya müdür: seçilmezse satılır (#333)
            Click(Root.Q(className: "move-go"));
            yield return 3;
            Check(G.Venue.tier == 2 && G.Cash == 400 && Mathf.Approximately(G.Get(Stat.Reputation), 37) && Mathf.Approximately(G.Get(Stat.Heat), 17), $"taşınma: {G.Venue.tier}, {G.Cash}, {G.Get(Stat.Reputation)}, {G.Get(Stat.Heat)}");
            Check(Staff.All.Count == all - 2 && Moving.PastOf(1).people.Count == 3 && Moving.PastOf(1).hall.items.Count == items, "gelen ve kalan");

            // ---------- ara sahne ----------
            foreach (var (t, name) in new[] { (1.1f, "2_scene_before"), (3.4f, "2_scene_work"), (6.6f, "2_scene_title") })
            {
                while (VenueIntro.Playing && IntroStage.I.Clock < t) yield return 1;
                PlayGallery.Shot("club_" + name);
            }
            while (VenueIntro.Playing) yield return 1;
            yield return 60;
            for (var e = Sizes("3_empty_day"); e.MoveNext();) yield return e.Current;
            Check(Crowd.I.all.Count(a => a.worker != null) == all - 2, $"kulüpte {Crowd.I.all.Count(a => a.worker != null)} çalışan bedeni");
            for (int i = 0; i < 4; i++) { IsoCamera.I.Turn(1); yield return 45; if (i < 3) PlayGallery.Shot($"club_3_empty_turn{i + 1}"); }
            Click(MenuButton("City map"));
            yield return 6;
            Click(Pin("Back room"));
            yield return Quiet;
            PlayGallery.Shot("club_3_map_back_room");
            Click(Root.Q(className: "map-back"));
            yield return 6;

            // ---------- açılış gecesi: tadilatsız, birkaç oyunla ----------
            G.Set(Stat.Cash, 5000, "Test");
            foreach (var (type, x, z, len) in new[] { ("slot", -4f, 5.4f, 2f), ("blackjack", 0f, .5f, 2.2f), ("hilo", -5f, -1.5f, 1.8f) })
            {
                var d = Catalog.Get(type).NewData();
                (d.x, d.z, d.len) = (x, z, len);
                W.ClampToRoom(d);
                Check(W.CanPlace(d, out var why), $"{type}: {why}");
                W.Add(d);
                if (!Staff.NeedsDealer(d)) continue;
                Staff.Assign(Staff.All.FirstOrDefault(w => w.Role == Role.Dealer && w.table == 0) ?? Staff.ForceHire(Role.Dealer), W.data.items[^1].id);
            }
            G.Find<Events>().Data.waiting.Clear();
            KeepStory = true;
            Check(!Moving.OpeningNight && G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Check(Moving.OpeningNight, "açılış gecesi bilinmiyor");
            Check(SceneStage.I.Key == Moments.OpeningScene(2), "açılış sahnesi oynamıyor");
            for (float t = Time.unscaledTime + 1.6f; Time.unscaledTime < t;) yield return 1;
            PlayGallery.Shot("club_3_opening");
            KeepStory = false;
            while (G.Clock < 30 && G.Phase == Phase.Night) yield return 1;
            Check(!SceneStage.I.Playing, "açılış sahnesi bitmedi");
            PlayGallery.Shot("club_3_first_night");
            G.SkipNight();
            G.NextDay();
            foreach (var d in W.data.items.ToArray()) W.Remove(d.id);
            yield return 60;

            // ---------- duvar ve zemin ----------
            G.Find<Renovation>().DoAll();
            for (float t = Time.unscaledTime + 1.5f; Time.unscaledTime < t;) yield return 1; // gün ışığı otursun
            PlayGallery.Shot("club_4_renovated");
            if (!Hud.I.DrawerOpen) Click(Root.Q(className: "bl").Q(className: "btn"));
            yield return 4;
            VisualElement ShopTab(string name) => Root.Q(className: "drawer").Query<Label>(className: "tab").ToList().Find(t => t.text == name);
            Click(ShopTab("Floors")); // zemin ve duvar artık dükkânda satılır (#682)
            yield return Quiet;
            Look("4_floors_tab");
            Check(Root.Query<Label>(className: "card-name").ToList().Any(l => l.text == "Dance floor"), "yeni zeminler dükkânda yok");
            Click(ShopTab(Lang.T(Catalog.Categories[0])));
            foreach (var (floor, wall, wood) in new[] { (8, 8, 4), (9, 9, 0), (10, 10, 4) })
            {
                var r = W.data.room;
                W.SetRoom(new RoomData { w = r.w, d = r.d, look = r.look, book = r.book, basis = r.basis, floor = floor, wall = wall, wood = wood }, true);
                yield return 8;
                PlayGallery.Shot($"club_4_{Mats.FloorKeys[floor]}");
            }
            W.Undo(); W.Undo(); // ilk seçime döner

            // ---------- salondaki bütün oyunlar, dolu gece ----------
            G.Add(Stat.Cash, 4000, "Test");
            Check(ClubVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Find<CityNights>().Data.holiday = G.Night;
            G.Set(Stat.Reputation, 90, "Test");
            IsoCamera.I.Frame();
            yield return Quiet;
            Look("5_furnished_day");
            G.Find<Events>().Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Check(!Moving.OpeningNight, "ikinci gece de açılış sayılıyor");
            while (G.Clock < 40 && G.Phase == Phase.Night) yield return 1;
            for (var e = Sizes("6_full_night"); e.MoveNext();) yield return e.Current;
            var playing = G.Find<NightShift>().Sim.Plan.tables.Where(t => t.hands > 0).Select(t => t.type).Distinct().ToArray();
            int games = W.data.items.Where(d => HouseEdge.Of(d.type) != null).Select(d => d.type).Distinct().Count();
            Check(playing.Length == games, $"{games} oyundan oynananlar: " + string.Join(", ", playing));
            Check(Root.Q("Lights") is not { } lights || lights.ClassListContains("police-none"), "ışık düğmesi kulüpte görünüyor");
            IsoCamera.I.size = 4.4f;
            IsoCamera.I.target = new Vector3(-1, 0, 2.5f);
            yield return 60;
            PlayGallery.Shot("club_6_close");
            IsoCamera.I.Frame();
            G.SkipNight();
            yield return Quiet;
            PlayGallery.Shot("club_6_report");
            G.NextDay();
            yield return 6;

            // ---------- kayıt ----------
            string venue = JsonUtility.ToJson(G.Venue), past = JsonUtility.ToJson(Moving.PastOf(1));
            GameRunner.I.ToMenu();
            yield return 10;
            Check(Mood.I && !Mood.I.club, "menüde kulüp ışığı kaldı");
            GameRunner.I.Continue();
            yield return Quiet;
            Check(JsonUtility.ToJson(G.Venue) == venue && JsonUtility.ToJson(Moving.PastOf(1)) == past, "kayıttan sonra mekânlar değişti");
            Check(W.data.room.look == ClubVenue.Look && !VenueIntro.Playing, "kayıttan sonra salon");

            // ---------- F1 ve eski modlar ----------
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(2) == null && G.Venue.tier == 2, "F1 düğmesi kulübe götürmedi");
            IntroStage.I.End();
            var dev = Object.FindAnyObjectByType<DevMenu>();
            dev.Toggle();
            yield return 5;
            var list = Root.Q(className: "he-dev").Q<ScrollView>();
            list.ScrollTo(Root.Q(className: "he-dev").Query<Label>().ToList().Find(l => l.text == "Frame")); // F1 ile taşınınca arka oda satılır (#333)
            yield return Quiet;
            PlayGallery.Shot("club_7_f1");
            dev.Toggle();
            GameRunner.I.OpenFree();
            yield return 60;
            PlayGallery.Shot("club_7_free_mode");
            GameRunner.I.BackToHouseEdge();
            yield return 5;
        }

        /// 1. mekânda iki gece, altı çalışan, üç şart dolu; harita açık, kulüp seçili.
        static IEnumerator ToTheMap()
        {
            GameRunner.I.StartNew();
            yield return 5;
            Click(Root.Q(className: "map-buy"));
            yield return 3;
            Check(G.Venue?.tier == 1 && MoveWindow == null, "ilk mekânda taşınma ekranı çıkmaz");
            IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 20000, "Test");
            foreach (var (type, x, z) in new[] { ("hilo", -1.6f, 1.2f), ("hilo", 1.6f, -1.2f), ("plant", 3.9f, 1.5f) })
            {
                var d = Catalog.Get(type).NewData();
                (d.x, d.z) = (x, z);
                W.ClampToRoom(d);
                W.Add(d);
            }
            Staff.Assign(Staff.All[0], W.data.items[^3].id);
            foreach (var role in new[] { Role.Dealer, Role.Guard, Role.Waiter, Role.Janitor, Role.Technician, Role.Dealer }) Staff.ForceHire(role);
            Staff.Assign(Staff.All[1], W.data.items[^2].id);
            G.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Paint));
            G.SkipNight();
            G.NextDay();
            foreach (var goal in VenueDefs.Of(2).goals) G.Find<Goals>().Force(goal.key);
            G.Set(Stat.Reputation, 47, "Test");
            G.Set(Stat.Cash, 6400, "Test");
            G.Set(Stat.Heat, 34, "Test");
            yield return 5;
            G.OpenMap();
            yield return 6;
            Click(Pin("Nightclub"));
            yield return 4;
        }

        /// Aynı ekran 1280×720 ve 1920×1080'de.
        static IEnumerator Sizes(string name)
        {
            yield return Quiet;
            Look(name);
            Size(1920, 1080);
            yield return Quiet;
            Look(name + "_1080");
            Size(1024, 768);
            yield return Quiet;
            Look(name + "_4x3");
            Size(1280, 720);
            yield return Quiet;
        }

        /// Resmi çeker; taşınma ekranı ekranın içinde mi, yazıları kesiliyor mu?
        static void Look(string name)
        {
            PlayGallery.Shot("club_" + name);
            if (MoveWindow is not { } p) return;
            Rect b = p.worldBound, screen = Root.worldBound;
            if (b.xMin < screen.xMin || b.yMin < screen.yMin || b.xMax > screen.xMax || b.yMax > screen.yMax) Problems.Add($"{name}: taşınma ekranı taşıyor {b}");
            foreach (var l in p.Query<Label>().ToList())
            {
                if (l.worldBound.width < 1) continue;
                bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                var need = l.MeasureTextSize(l.text, wraps ? l.contentRect.width : 0, wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                if (wraps ? need.y > l.contentRect.height + 1 : need.x > l.contentRect.width + 1) Problems.Add($"{name}: '{l.text}' kesiliyor");
                if (l.worldBound.xMax > b.xMax) Problems.Add($"{name}: '{l.text}' pencereden taşıyor");
            }
        }

        // ---------- hız ----------
        [MenuItem("Casino/Kulüp Hız Ölçümü")]
        public static void Speed() => PlayGallery.Run("HIZ", () => Measure(true));
        /// Odaların bedeli: aynı salon odasız.
        public static void SpeedWithoutRooms() => PlayGallery.Run("HIZ", () => Measure(false));

        /// Dolu kulüp, 1080p. Önce müşterisiz, sonra 10, 30 ve 60 müşteriyle aynı sahne: fark müşterilerin bedelidir.
        static IEnumerator Measure(bool rooms)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            GameRunner.I.StartNew();
            yield return 3;
            G.Find<Moving>().Jump(2);
            IntroStage.I.End();
            G.Find<Renovation>().DoAll();
            G.Set(Stat.Cash, 60000, "Test");
            yield return 2;
            for (var e = Sample("boş kulüp, gündüz"); e.MoveNext();) yield return e.Current;
            Check(ClubVenue.Furnish(G, rooms) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Reputation, 100, "Test");
            G.Find<CityNights>().Data.holiday = G.Night; // bayram: müşteri iki kat
            Size(1920, 1080);
            yield return 30;
            G.Find<Events>().Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            foreach (int n in new[] { 1, 10, 30, 60 })
            {
                Sim.Speed = 3;
                for (int i = 0; i < 4000 && Crowd.I.Count(Role.Guest) < n && G.Phase == Phase.Night; i++) yield return 1;
                Sim.Speed = 1;
                int now = Crowd.I.Count(Role.Guest);
                Check(now >= n, $"{n} müşteri olmadı: {now}");
                for (var e = Sample($"{now} müşteri, {Crowd.I.all.Count} insan"); e.MoveNext();) yield return e.Current;
            }
            PlayGallery.Shot("club_speed_60");
        }

        /// 120 karenin ortancası ve en yavaş yirmide biri. Kare: oyun döngüsünün tamamı; çizim: resmin bitmesini bekleyen ayrı ölçüm.
        internal static IEnumerator Sample(string what)
        {
            yield return 20;
            using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            var frames = new List<float>();
            float memory = 0;
            for (int i = 0; i < 120; i++)
            {
                yield return 1;
                frames.Add(Time.unscaledDeltaTime * 1000);
                memory += gc.LastValue / 1024f;
            }
            frames.Sort();
            // ekran kartı dahil tek resim
            var rt = IsoCamera.I.cam.targetTexture;
            var watch = new System.Diagnostics.Stopwatch();
            var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            const int shots = 12;
            for (int i = 0; i <= shots; i++)
            {
                if (i == 1) watch.Start(); // ilki ısınma
                IsoCamera.I.cam.Render();
                var old = RenderTexture.active;
                RenderTexture.active = rt;
                pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                RenderTexture.active = old;
            }
            watch.Stop();
            Object.DestroyImmediate(pixel);
            Debug.Log($"HIZ {what}: kare {frames[60]:0.0} ms (yavaşlar {frames[114]:0.0}), tek resim {watch.Elapsed.TotalMilliseconds / shots:0.0} ms, çizim {draws.LastValue}, geçiş {batches.LastValue}, üçgen {tris.LastValue / 1000}k, çöp {memory / 120:0} KB/kare");
        }
    }
}
