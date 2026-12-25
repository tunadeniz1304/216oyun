using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Kahvehanenin hikâyesi (#426): 12, 15 ve 18. gecede kartlar kendiliğinden gelir, sonuncusunun etkisi sürer; erken taşınanda kalanı gelmez.
    /// Resimler Builds/coffee_*.png.
    public static class CoffeeHouseGallery
    {
        static Game G => Game.I;
        static Events Events => G.Find<Events>();
        static CoffeeHouse House => G.Find<CoffeeHouse>();
        static Agent Hasan => Crowd.I.all.FirstOrDefault(a => a.worker == null && a.body.look.Key == Look.Of(Who.Hasan).Key);

        [MenuItem("Casino/Kahvehane Hikâyesi Galerisi")]
        public static void Run() => PlayGallery.Run("KAHVEHANE", Walk);
        static void Shot(string name) => PlayGallery.Shot("coffee_" + name);

        static IEnumerator Start()
        {
            GameRunner.I.StartNew(); yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500); yield return 2;
            IntroStage.I.End(); G.Find<FirstNight>().Again(false);
            G.Set(Stat.Cash, 4000, "Test");
            var d = Catalog.Get("hilo").NewData(); d.x = -1; d.z = .5f; World.I.Add(d);
            G.Find<Staff>().Assign(G.Find<Staff>().All[0], World.I.data.items[^1].id);
            G.Core.night = EventCalendar.StoryFirst - 1; yield return 5;
        }

        static void Clear()
        {
            while (Events.Card != null) { if (Events.Card.result == null && Events.Card.choices.LastOrDefault(c => c.why == null) is { } open) Events.Pick(open.key); Events.Continue(); }
        }

        /// Sabah sorulacak kartları kapatır; açık kalırlarsa kapı da harita da açılmaz.
        static void Morning() { for (Events.Step(); Events.Card != null; Events.Step()) Clear(); }

        /// Bu geceyi atlayıp ertesi sabaha geçer, sabah kartlarını kapatır.
        static IEnumerator Skip()
        {
            if (G.Phase == Phase.Day) { Morning(); G.SkipNight(); }
            for (int i = 0; i < 200 && G.Phase != Phase.Report; i++) yield return 1;
            G.NextDay(); yield return 10;
            Morning();
        }

        static void Inside(string name)
        {
            var card = Root.Q(className: "ev-card"); if (card == null) { Problems.Add($"{name}: kart yok"); return; }
            var (screen, b) = (Root.worldBound, card.worldBound);
            if (b.xMin < screen.xMin || b.yMin < screen.yMin || b.xMax > screen.xMax || b.yMax > screen.yMax) Problems.Add($"{name}: kart ekrandan taşıyor {b}");
            foreach (var l in card.Query<Label>().ToList()) if (l.worldBound.xMax > b.xMax + 1 || l.worldBound.yMax > b.yMax + 1) Problems.Add($"{name}: yazı karttan taşıyor: {l.text}");
        }

        /// Kapıları normal açar, kartın kendiliğinden gelmesini bekler, seçer.
        static IEnumerator Night(int night, string id, string key, string says)
        {
            while (G.Night < night) for (var e = Skip(); e.MoveNext();) yield return e.Current;
            Morning(); Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Phase == Phase.Night && G.Clock < 13 && Events.Card == null) yield return 1;
            Check(Events.Card?.what.Id == id, $"{night}. gecede {id} yerine {Events.Card?.what.Id ?? "hiçbir şey"} geldi");
            if (Events.Card?.what.Id != id) yield break;
            Check(Events.Card.line.Contains(says), $"{id}: {Events.Card.line}");
            Check(id != "10.2" || Hasan, "Hasan Amca salona girmedi");
            foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
            {
                Size(w, h); yield return 40;
                Inside($"{id} {h}"); Shot($"{id}_{h}");
            }
            Events.Pick(key); yield return 40;
            Inside(id + " sonuç"); Shot(id + "_result");
            Events.Continue(); yield return 20;
            Check(id != "10.2" || !Hasan || Hasan.wantsOut, "Hasan Amca konuşmadan sonra kaldı");
            G.SkipNight();
            for (int i = 0; i < 200 && G.Phase != Phase.Report; i++) yield return 1;
            G.NextDay(); yield return 10;
        }

        static IEnumerator Walk()
        {
            KeepCard = true;
            for (var e = Start(); e.MoveNext();) yield return e.Current;
            for (var e = Night(12, "10.1", "hang", "Hasan Amca"); e.MoveNext();) yield return e.Current;
            for (var e = Night(15, "10.2", "chair", "on your wall"); e.MoveNext();) yield return e.Current;
            float before = G.Value(Tycoon.Guests.PullOf(GuestType.Local));
            for (var e = Night(18, "10.3", "give", "a chair"); e.MoveNext();) yield return e.Current;
            Check(House.Data.paper == CoffeeHouse.Give && G.Find<CoffeeHouse>().Data.photo == "hang", "seçimler yazılmadı");

            // kayıttan sürer, kulüpte de geçerli
            GameRunner.I.ToMenu(); yield return 5; GameRunner.I.Continue(); yield return 10;
            Check(House.Data.paper == CoffeeHouse.Give, "kayıttan sonra unutuldu");
            Morning(); Check(G.Find<Moving>().Jump(2) is null, "kulübe geçilemedi"); yield return 5; IntroStage.I.End();
            Check(Mathf.Approximately(G.Value(Tycoon.Guests.PullOf(GuestType.Local)), CoffeeHouseTuning.Locals), $"kulüpte esnaf çarpanı {G.Value(Tycoon.Guests.PullOf(GuestType.Local))}");
            Check(Events.Try("10.1") == null && Events.Card.line.Contains("old coffee house"), "kulüpte eski fotoğraf gelmedi"); Clear();

            // F1: sırayla açılır
            for (var e = Start(); e.MoveNext();) yield return e.Current;
            foreach (var id in EventCalendar.Story) { Check(Events.Try(id) == null, id + " F1'den açılmadı"); yield return 20; Clear(); yield return 5; }

            // ilk karttan sonra taşınan: hikâye kulüpte sürer
            for (var e = Start(); e.MoveNext();) yield return e.Current;
            for (var e = Night(12, "10.1", "sell", "Hasan Amca"); e.MoveNext();) yield return e.Current;
            Morning(); Check(G.Find<Moving>().Jump(2) is null, "erken taşınılamadı"); yield return 5; IntroStage.I.End();
            G.Set(Stat.Cash, 60000, "Test"); yield return 2; Check(ClubVenue.Furnish(G) == 0, "eşyalar sığmadı");
            Hud.I.SetSpeed(3);
            while (G.Night < 20)
            {
                Morning();
                if (!G.OpenNight()) { Problems.Add($"{G.Night}. gece açılmadı: {G.WhyClosed()}"); break; }
                while (G.Phase == Phase.Night && G.Clock < 12) { if (Events.Card != null) { if (EventCalendar.Story.Contains(Events.Card.what.Id)) Check(G.Night is 15 or 18, "hikâye yanlış gecede geldi"); Clear(); } yield return 1; }
                Clear(); G.SkipNight();
                for (int i = 0; i < 200 && G.Phase != Phase.Report; i++) { Clear(); yield return 1; }
                if (G.Phase != Phase.Report) { Problems.Add($"{G.Night}. gece bitmedi: {G.Phase}"); break; }
                G.NextDay(); yield return 5;
            }
            Check(Events.TimesSeen("10.2") == 1 && Events.TimesSeen("10.3") == 1 && House.Data.photo == "sell", "erken taşınanda hikâye kesildi");
            Hud.I.SetSpeed(1); KeepCard = false;
        }
    }
}
