using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Oyunu gerçekten açar: F1'den sahneyi kurar, sanatçısız ve sanatçılı birer gece oynatır, müşteriyi sayar, seyircilere bakar.
    /// Resimleri Builds/stage_*.png olarak çeker.
    public static class StageGallery
    {
        [MenuItem("Casino/Sahne Galerisi")]
        public static void Run() => PlayGallery.Run("SAHNE", Walk);

        static Game G => Game.I;
        static World W => World.I;
        static Staff Staff => G.Find<Staff>();

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.Core.seed = 7;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }

            // ---------- F1 düğmesi ----------
            var dev = Object.FindFirstObjectByType<DevMenu>();
            dev.Toggle();
            yield return 3;
            Click(Root.Q(className: "he-dev").Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == "Stage and performers"));
            yield return 60;
            Check(G.Venue.tier == 3 && Rooms.Has(RoomKind.Stage) && Staff.Count(Role.Singer) == 2, $"F1 sahneyi kurmadı: mekân {G.Venue.tier}");
            Check(!VenueIntro.Playing && W.items.Values.All(p => p.gameObject.activeSelf), "ara sahne eşyaları saklı bıraktı");
            foreach (var p in W.items.Values) Check(W.CanPlace(p.data, out var why), $"{p.data.type}: {why}");

            // ---------- salon ----------
            // yer bol olsun: masalar dolunca kimse gelemez, sanatçının farkı görünmezdi
            G.Find<Renovation>().DoAll();
            int left = 0;
            foreach (float x in new[] { -4f, 3.6f }) if (!Put("slot", x, 5.4f, 7)) left++;
            foreach (var (type, x, z) in new[] { ("roulette", -3f, 3f), ("roulette", 3f, 3f), ("blackjack", -3f, 0f), ("blackjack", 3f, 0f), ("hilo", -3f, -3f), ("hilo", 3f, -3f) }) if (!Put(type, x, z)) left++;
            Check(left == 0, left + " masa konamadı");
            foreach (var d in W.data.items) if (Staff.NeedsDealer(d)) Staff.Assign(Staff.ForceHire(Role.Dealer), d.id);
            G.Set(Stat.Cash, 30000, "Test");
            G.Set(Stat.Reputation, 60, "Test");
            G.Find<Events>().Data.waiting.Clear();
            for (var e = Wait(6); e.MoveNext();) yield return e.Current;
            var stage = Rooms.Area(RoomKind.Stage).Value;
            Look(stage, 3.4f);
            yield return 60;
            Shot("stage_day");
            Agent singer = Body(false), pianist = Body(true);
            Check(singer && singer.Using && singer.seat.spec.kind == SeatKind.Singer, $"şarkıcı mikrofonda değil: {singer?.StateName}");
            Check(pianist && pianist.Using && pianist.seat.spec.kind == SeatKind.Pianist, $"piyanist piyanoda değil: {pianist?.StateName}");

            // pencereler
            IsoCamera.I.Frame();
            Click(MenuButton("Staff"));
            yield return 10;
            LangGallery.Look("personel");
            Shot("stage_team");
            TycoonHud.I.CloseWindow();
            yield return 3;

            // ---------- sanatçısız ve sanatçılı gece ----------
            // itibarı yüksek salon sanatçısız da dolar: fark, yer boşken ölçülür
            G.Set(Stat.Reputation, 10, "Test");
            int shown = Plan();
            var artists = Staff.All.Where(w => w.Role == Role.Singer).ToList();
            foreach (var w in artists) Staff.Data.workers.Remove(w);
            int quiet = Plan();
            Staff.Data.workers.AddRange(artists);
            Debug.Log($"SAHNE müşteri: sanatçısız {quiet}, sanatçılı {shown}, oturacak yer {G.Find<NightShift>().Plan().tables.Sum(t => t.seats)}");
            Check(shown > quiet * 1.15f, $"sanatçı salonu doldurmadı: {quiet} → {shown}");

            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            int most = 0;
            bool shot = false;
            while (G.Phase == Phase.Night)
            {
                G.Find<Events>().Data.waiting.Clear();
                int now = G.Find<RoomVisits>().Watching;
                most = Mathf.Max(most, now);
                if (!shot && now >= 3 && G.Clock > 15)
                {
                    shot = true;
                    Look(stage, 3.6f);
                    yield return 40;
                    Shot("stage_show");
                    IsoCamera.I.Frame();
                    yield return 40;
                    Shot("stage_night");
                }
                yield return 1;
            }
            Debug.Log($"SAHNE seyirci: aynı anda en çok {most}, gece boyunca {G.Find<RoomVisits>().Count(RoomKind.Stage)} uğrama, {G.Find<NightShift>().Sim.Guests.Count} müşteri");
            Check(most >= 3, $"sahneyi seyreden az: {most}");
            while (G.Phase == Phase.Closing) yield return 1;

            // ---------- kayıttan devam ----------
            G.NextDay();
            yield return 5;
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            for (var e = Wait(4); e.MoveNext();) yield return e.Current;
            Check(Rooms.Has(RoomKind.Stage) && StageRoom.On, "kayıttan açılınca sahne yok");
            Check(Body(false)?.Using == true && Body(true)?.Using == true, "kayıttan açılınca sanatçılar yerinde değil");

            // ---------- öbür yönlerden ----------
            for (int i = 0; i < 4; i++)
            {
                Look(stage, 3.6f);
                yield return 60;
                Shot("stage_turn" + i);
                IsoCamera.I.Turn(1);
            }
        }

        // ---------- ünlü şarkıcı gecesi (#427) ----------
        [MenuItem("Casino/Ünlü Şarkıcı Galerisi")]
        public static void Star() => PlayGallery.Run("ÜNLÜ", StarWalk);

        /// Döşenmiş kumarhanede tutma düğmesi, prova, dolu gece, rapor ve bekleme. Resimler Builds/star_*.png.
        static IEnumerator StarWalk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Core.seed = 427;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Set(Stat.Cash, 20000, "Test");
            G.Set(Stat.Reputation, 60, "Test");
            var star = G.Find<StarNight>();

            // ---------- tutma ----------
            Click(MenuButton("Staff"));
            yield return 5;
            Click(StaffButton("Hire"));
            yield return 5;
            Click(Root.Query(className: "staff-role-btn").ToList().Last());
            yield return 10;
            Check(BookButton.ClassListContains("off"), "parasız tutma düğmesi açık");
            Shot("star_poor");
            Click(BookButton);
            yield return 5;
            Check(!star.Booked && Root.Q<Label>(className: "toast-in").text == "Not enough cash", "parasız tutuldu ya da nedeni yazmadı");
            G.Set(Stat.Cash, 60000, "Test");
            Click(StaffButton("Hire"));
            yield return 10;
            Shot("star_hire");
            LangGallery.Look("ünlü");
            Fits("star_hire");
            Size(1920, 1080);
            yield return 20;
            Shot("star_hire_1080");
            Fits("star_hire_1080");
            Size(1280, 720);
            yield return 5;
            int plain = Plan();
            Click(BookButton);
            yield return 10;
            Check(!star.Booked && G.Cash == 60000 && BookButton.Q<Label>().text == "Sure? Book for $30,000", "ilk basış sormadı: " + BookButton.Q<Label>().text);
            Shot("star_ask"); Fits("star_ask");
            Click(BookButton);
            yield return 5;
            Check(star.Booked && G.Cash == 60000 - StarNumbers.Fee, $"tutulmadı: {G.Cash}");
            Shot("star_booked");
            TycoonHud.I.CloseWindow();

            // ---------- prova ----------
            var stage = Rooms.Area(RoomKind.Stage).Value;
            Look(stage, 3.4f);
            for (float t = Time.unscaledTime + 40; Time.unscaledTime < t && BodyOf(StarNight.Person)?.Using != true;) yield return 1;
            yield return 60;
            Shot("star_day");
            Check(BodyOf(StarNight.Person) is { Using: true } on && on.seat.spec.kind == SeatKind.Singer, "ünlü mikrofonda değil");
            Check(Body(true)?.Using == true, "piyanist yerinde değil");

            // ---------- gece ----------
            Debug.Log($"ÜNLÜ müşteri: {plain} -> {Plan()}");
            G.Find<Events>().Data.waiting.Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Hud.I.SetSpeed(1);
            yield return 20;
            Shot("star_opening");
            int most = 0;
            bool shot = false;
            while (G.Phase == Phase.Night)
            {
                G.Find<Events>().Data.waiting.Clear();
                int now = G.Find<RoomVisits>().Watching;
                most = Mathf.Max(most, now);
                if (!shot && now >= 5 && G.Clock > 25)
                {
                    shot = true;
                    Look(stage, 3.4f);
                    yield return 40;
                    Shot("star_show");
                    IsoCamera.I.Frame();
                    yield return 40;
                    Shot("star_night");
                    Debug.Log($"ÜNLÜ kare: {Time.smoothDeltaTime * 1000:0.0} ms, {Crowd.I.all.Count} insan");
                }
                yield return 1;
            }
            Debug.Log($"ÜNLÜ seyirci: aynı anda en çok {most}, {G.Find<NightShift>().Sim.Guests.Count} müşteri");
            Check(shot, $"sahneyi seyreden az: {most}");
            while (G.Phase == Phase.Closing) yield return 1;

            // ---------- rapor ----------
            yield return 30;
            Shot("star_report");
            var rows = Root.Query<Label>(className: "rp-name").ToList().Select(l => l.text).ToList();
            Check(rows.Contains(StarNight.Fee) && rows.Contains(StarNight.Tickets), "raporda ünlünün satırları yok");

            // ---------- bekleme, kayıttan devam edince de ----------
            G.NextDay();
            yield return 5;
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            for (var e = Wait(4); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Cash, 60000, "Test");
            Check(BodyOf(StarNight.Person) == null && G.Find<StarNight>().Wait == StarNumbers.Rest, "ünlü gitmedi ya da bekleme kayboldu");
            Check(Body(false)?.Using == true, "mekânın şarkıcısı mikrofona dönmedi");
            Click(MenuButton("Staff"));
            yield return 5;
            Click(StaffButton("Hire"));
            yield return 5;
            Click(Root.Query(className: "staff-role-btn").ToList().Last());
            yield return 10;
            Shot("star_wait");
            TycoonHud.I.CloseWindow();

            // ---------- F1 ----------
            var dev = Object.FindAnyObjectByType<DevMenu>();
            dev.Toggle();
            yield return 5;
            var button = Root.Q(className: "he-dev").Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == "Star singer tonight");
            Root.Q(className: "he-dev").Q<ScrollView>().ScrollTo(button);
            yield return 10;
            Shot("star_f1");
            Click(button);
            yield return 5;
            Check(G.Find<StarNight>().Booked, "F1 düğmesi tutmadı");
        }

        static Agent BodyOf(Worker w) => Crowd.I.all.Find(a => a.worker == w && !a.wantsOut);
        static VisualElement StaffButton(string text) => Root.Query(className: "staff-btn").ToList().Find(b => b.Q<Label>()?.text == text);
        static VisualElement BookButton => Root.Q(className: "book");
        static void Fits(string name)
        {
            Rect screen = Root.worldBound, window = Root.Q(className: "he-window").worldBound, last = Root.Q(className: "refresh").worldBound;
            Check(window.yMin >= screen.yMin && window.yMax <= screen.yMax && last.yMax <= window.yMax, $"{name}: pencere taşıyor, {window}, son düğme {last}");
        }

        static int Plan() => G.Find<NightShift>().Plan().guests;
        static Agent Body(bool pianist) => Crowd.I.all.Find(a => a.worker is { } w && w != StarNight.Person && w.Role == Role.Singer && w.pianist == pianist);
        static void Look(Rect r, float size) => (IsoCamera.I.target, IsoCamera.I.size) = (new Vector3(r.center.x, 0, r.center.y + .4f), size);
        static IEnumerator Wait(float seconds) { for (float t = Time.unscaledTime + seconds; Time.unscaledTime < t;) yield return 1; }

        static bool Put(string type, float x, float z, float len = 0)
        {
            var d = Catalog.Get(type).NewData();
            if (len > 0) d.len = len;
            (d.x, d.z) = (x, z);
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Debug.Log($"SAHNE {type} ({x}, {z}): {why}"); return false; }
            W.Add(d);
            return true;
        }
    }
}
