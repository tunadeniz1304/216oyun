using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kumarhanenin açılışı (#389): kulüpten satın alma, ara sahne ve unvan, açılış gecesi, sabahın gazetesi ve 9.6 yeni otel.
    /// Resimler Builds/opening3_*.png. Komut satırından -quit olmadan çalıştırılır.
    public static class CasinoOpeningGallery
    {
        [MenuItem("Casino/Kumarhane Açılışı Galerisi")]
        public static void Run() => PlayGallery.Run("KUMARHANE ACILISI", Walk);
        /// Yalnız sahneler ya da yalnız otel: kısa turlar.
        public static void Scenes() => PlayGallery.Run("KUMARHANE ACILISI SAHNE", ScenesOnly);
        public static void Hotel() => PlayGallery.Run("KUMARHANE ACILISI OTEL", HotelOnly);

        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static CityNights City => G.Find<CityNights>();
        static SceneStage Stage => SceneStage.I;
        static void Shot(string name) => PlayGallery.Shot("opening3_" + name);

        static IEnumerator Walk()
        {
            for (var e = ScenesOnly(); e.MoveNext();) yield return e.Current;
            for (var e = TheHotel(); e.MoveNext();) yield return e.Current;
        }

        static IEnumerator HotelOnly()
        {
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            KeepStory = KeepCard = true;
            yield return 5;
            G.Set(Stat.Cash, 80000, "Test");
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            G.Venue.opened = G.Night; // açılış gecesi geçti
            for (var e = TheHotel(); e.MoveNext();) yield return e.Current;
        }

        static IEnumerator ScenesOnly()
        {
            GameRunner.I.StartNew();
            yield return 5;
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi");
            IntroStage.I.End();
            KeepStory = KeepCard = true;
            yield return 5;

            // ---------- 3. mekân alınır: ara sahne, sonunda unvan ----------
            G.OpenMap();
            G.Find<Goals>().Force(VenueDefs.FiveQuietNights);
            G.Set(Stat.Reputation, 80, "Test");
            G.Set(Stat.Cash, 60000, "Test");
            Check(G.Find<CityMap>().Buy(VenueDefs.Of(3), G.Find<Staff>().All), "kumarhane alınamadı");
            yield return 2;
            Check(VenueIntro.Playing && IntroStage.I.Venue.tier == 3, "3. mekânın ara sahnesi başlamadı");
            foreach (var (at, name) in new[] { (1.2f, "1_old"), (3.4f, "2_work"), (4.95f, "3_dust"), (5.7f, "4_clean"), (6.7f, "5_title") })
            {
                while (VenueIntro.Playing && IntroStage.I.Clock < at) yield return 1;
                LangGallery.Look(name);
                Shot(name);
            }
            Check(Root.Q<Label>(className: "in-big")?.text == "Casino Baron" && Root.Q<Label>(className: "in-small")?.text == "Your new title", "unvan ara sahnenin sonunda yazmıyor");
            while (VenueIntro.Playing) yield return 1;
            Check(G.Find<Goals>().Title == "Casino Baron", "unvan verilmedi: " + G.Find<Goals>().Title);
            Check(Crowd.I.enabled && World.I.items.Values.All(p => p.gameObject.activeSelf), "ara sahne salonu geri vermedi");
            yield return 90;
            Shot("6_day");

            // ---------- açılış gecesi ----------
            G.Find<Renovation>().DoAll();
            G.Set(Stat.Cash, 80000, "Test");
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            Clear();
            yield return 60;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Check(Stage.Key == Moments.OpeningScene(3), "açılış sahnesi oynamadı");
            int seen = -1;
            while (Stage.Playing)
            {
                if (Stage.BeatNow != seen)
                {
                    seen = Stage.BeatNow;
                    for (float t = Time.unscaledTime + 1.6f; Time.unscaledTime < t;) yield return 1;
                    LangGallery.Look("açılış " + seen);
                    Shot("7_opening_" + seen);
                }
                yield return 1;
            }
            Check(seen == 3, $"açılışta {seen + 1} parça oynadı");
            Check(!GameObject.Find("SceneActor"), "sahnenin insanları salonda kaldı");
            Hud.I.SetSpeed(3);
            while (G.Phase is Phase.Night or Phase.Closing) { Clear(); yield return 1; }
            Check(G.Phase == Phase.Report, "gece raporla bitmedi: " + G.Phase);
            G.NextDay();
            Check(G.Find<Press>().Fresh?.key == NewsTexts.Opening(3), "açılış gazetede yok");
            for (float t = Time.unscaledTime + .8f; Time.unscaledTime < t;) yield return 1;
            Shot("8_paper");
            PaperView.I.Close();
        }

        /// 9.6 yeni otel, F1'den: iki seçenek, geceleri, raporları ve kayıt.
        static IEnumerator TheHotel()
        {
            int before = Tourists();
            foreach (var way in new[] { CityNights.Shuttle, CityNights.Deal })
            {
                Clear();
                yield return 5;
                var dev = Object.FindAnyObjectByType<DevMenu>();
                dev.Toggle();
                yield return 3;
                Click(Root.Q(className: "he-dev").Query(className: "btn").ToList().Find(b => b.Q<Label>()?.text == "9.6 The new hotel"));
                Check(Events.Card?.what.Id == "9.6", "9.6 F1'den açılmadı");
                yield return 40;
                foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
                {
                    Size(w, h);
                    yield return 15;
                    LangGallery.Look($"9.6 {h}");
                    Shot($"9_hotel_{h}");
                }
                Events.Pick(way);
                yield return 20;
                Shot("9_hotel_" + way);
                Events.Continue();
                int now = Tourists();
                Check(City.Data.hotel == way && now > before, $"{way}: turist {before} iken {now}");
                Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
                Hud.I.SetSpeed(3);
                while (G.Phase == Phase.Night && G.Clock < 45) { Clear(); yield return 1; }
                Hud.I.SetSpeed(1);
                IsoCamera.I.Frame();
                yield return 20;
                Shot("9_night_" + way);
                Hud.I.SetSpeed(3);
                while (G.Phase is Phase.Night or Phase.Closing) { Clear(); yield return 1; }
                var guests = G.Find<NightShift>().Sim.Guests;
                string line = way == CityNights.Deal ? CityNights.HotelCut : CityNights.HotelVan;
                Debug.Log($"KUMARHANE ACILISI {way}: plan {before} iken {now} turist, gece {guests.Count(g => g.kind == GuestType.Tourist)}/{guests.Count}, {line} {G.Report.lines.Find(l => l.why == line)?.amount}, kâr {G.Report.Profit}");
                Check(G.Report.lines.Exists(l => l.why == line && l.amount < 0), "raporda yok: " + line);
                yield return 30;
                Shot("9_report_" + way);
                G.NextDay();
                PaperView.I.Close();
                yield return 5;
            }

            // ---------- kayıttan sürer ----------
            Clear();
            GameRunner.I.ToMenu();
            yield return 10;
            GameRunner.I.Continue();
            yield return 60;
            Check(City.Data.hotel == CityNights.Deal && !VenueIntro.Playing && !Stage.Playing, "kayıttan sonra anlaşma kayboldu ya da sahne yeniden oynadı");
            KeepCard = KeepStory = false;
        }

        /// Bu gece gelecek müşterilerin kaçı turist olurdu? Hesap ekransız ve aynı zarla yapılır.
        static int Tourists()
        {
            var sim = new NightSim(G.Find<NightShift>().Plan()) { Till = () => 1000000 };
            for (int i = 0; i < 4000; i++) sim.Run(.05f);
            return sim.Guests.Count(g => g.kind == GuestType.Tourist);
        }

        /// Açık kartı cevaplar, bekleyenleri siler: gezinti yalnız kendi çağırdığı karta bakar.
        static void Clear()
        {
            Events.Data.waiting.Clear();
            for (int i = 0; i < 10 && Events.Card is { } card; i++)
            {
                var open = card.result == null ? card.choices.Find(c => c.why == null) : null;
                if (open != null) Events.Pick(open.key);
                Events.Continue();
            }
        }
    }
}
