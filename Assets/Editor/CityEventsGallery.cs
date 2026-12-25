using System;
using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Derbiyi, bayramı, Necmi'nin dersini ve Hasan Amca'yı oyunun içinde gezer; resimleri Builds/city_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class CityEventsGallery
    {
        [MenuItem("Casino/Şehir Olayları Galerisi")]
        public static void Run() => PlayGallery.Run("SEHIR", Walk);

        const int Quiet = 70;
        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static Staff Staff => G.Find<Staff>();
        static void Shot(string name) => PlayGallery.Shot("city_" + name);
        static Agent Hasan => Crowd.I.all.FirstOrDefault(a => a.worker == null && a.body.look.Key == Look.Of(Who.Hasan).Key);
        static Agent HasanAtWork => Crowd.I.all.FirstOrDefault(a => a.worker?.who == Worker.Hasan);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Put("hilo", -1.6f, 1.2f);
            Put("slot", 1.4f, -1.8f);
            Staff.Assign(Staff.All[0], W.data.items.First(i => i.type == "hilo").id);
            G.Set(Stat.Cash, 9000, "Test");
            Click(Root.Q(className: "bl")?.Q(className: "btn")); // dükkânı kapat
            yield return Quiet;
            KeepCard = true;
            Clear();

            // ---------- 9.1 derbi ----------
            G.Set(Stat.Reputation, 0, "Test"); // dolu salona ekran satılmaz (#688)
            for (var e = Ask("9.1", "1_derby"); e.MoveNext();) yield return e.Current;
            int cash = G.Cash;
            Events.Pick("screen");
            yield return 20;
            Check(cash - G.Cash == CityTuning.Screen[0] && G.Value(Mod.Demand) == 1, $"ekran kiralanmadı: {cash - G.Cash}, {G.Value(Mod.Demand)}");
            Shot("1_derby_screen");
            Events.Continue();

            // ---------- 9.4 bayram ----------
            for (var e = Ask("9.4", "2_holiday"); e.MoveNext();) yield return e.Current;
            Check(G.Value(Mod.Demand) == 2, "bayramda müşteri iki kat değil");
            Events.Pick("refuse");
            Events.Continue();

            // ---------- 9.3 ders ----------
            foreach (var r in new[] { Role.Guard, Role.Waiter, Role.Janitor, Role.Technician, Role.Dealer, Role.Guard, Role.Waiter }) Staff.ForceHire(r);
            var pupil = Staff.All[1];
            foreach (var w in Staff.All) w.skill = 3; // en üst becerili olan listeye girmez, liste hep dolu olsun
            pupil.skill = 2;
            for (var e = Ask("9.3", "3_lesson"); e.MoveNext();) yield return e.Current;
            cash = G.Cash;
            Click(Choice("Pay for the lesson"));
            yield return 20;
            Check(G.Cash == cash && Events.Card.choices.Count > 6, "kişi listesi açılmadı");
            var list = Root.Q<ScrollView>(className: "ev-people");
            Check(list != null && list.layout.height <= 271 && list.contentContainer.layout.height > list.layout.height, "uzun liste kaymıyor");
            Inside("3_lesson_people");
            Shot("3_lesson_people");
            Click(Choice("Back"));
            yield return 20;
            Check(Events.Card.choices.Count == 2 && Root.Q(className: "ev-people") == null, "Back ilk soruya dönmedi");
            Shot("3_lesson_back");
            Click(Choice("Pay for the lesson"));
            yield return 10;
            int fee = LessonEvent.Price(pupil); // kişinin kendi bedeli (#600)
            Events.Pick(pupil.id.ToString());
            yield return 20;
            Check(cash - G.Cash == fee && pupil.skill == 3, $"ders verilmedi: {cash - G.Cash}, {pupil.skill}");
            Inside("3_lesson_result");
            Shot("3_lesson_result");
            Events.Continue();
            foreach (var w in Staff.All.Skip(1).ToArray()) Staff.Fire(w);

            // ---------- 6.1 Hasan Amca: oynar ----------
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Clock < 2) yield return 1;
            for (var e = Ask("6.1", "4_hasan"); e.MoveNext();) yield return e.Current;
            Check(Hasan, "Hasan Amca kapıda yok");
            Events.Pick("play");
            Events.Continue();
            var guest = Hasan;
            float limit = G.Clock + 30;
            while (guest && !guest.Using && G.Clock < limit) yield return 1;
            Check(guest && guest.Using, "Hasan Amca oyun yerine oturmadı");
            float sat = G.Clock;
            yield return Quiet;
            Shot("4_hasan_playing_wide");
            if (guest) LookAt(guest);
            yield return Quiet;
            Shot("4_hasan_playing");
            if (guest) Check(!G.Click(guest), "Hasan Amca'ya tıklayınca kutu açıldı");
            while (guest && guest.Using && G.Clock < sat + 30) yield return 1;
            Check(G.Clock - sat is > 17 and < 24, $"yerinde {G.Clock - sat:0} saniye oturdu");
            while (guest && G.Clock < 60) yield return 1;
            Check(!guest, "Hasan Amca çıkmadı");

            // ---------- 6.1 iş teklifi ----------
            IsoCamera.I.Frame();
            Check(Events.Try("6.1") == null, "Hasan Amca yeniden gelmedi");
            yield return 10;
            Events.Pick("job");
            yield return 20;
            Shot("5_hasan_job");
            Events.Continue();
            for (var e = WaitForWorker(); e.MoveNext();) yield return e.Current;
            Check(!Hasan && HasanAtWork, "misafir bedeni kaldı ya da çalışan bedeni gelmedi");
            yield return Quiet * 3;
            if (HasanAtWork) LookAt(HasanAtWork);
            yield return Quiet;
            Shot("5_hasan_at_work");
            Check(Events.Try("6.1") != null, "işe girmişken müşteri olarak geldi");
            IsoCamera.I.Frame();
            Click(MenuButton("Staff"));
            yield return Quiet;
            Check(Root.Query<Label>(className: "staff-name").ToList().Any(l => l.text == "Hasan Amca"), "personel penceresinde yok");
            Shot("6_staff");
            Click(MenuButton("Staff"));

            // ---------- kayıttan sürer ----------
            KeepCard = false; // gece rastgele bir kart gelirse gezinti onu bekleyip kalmasın
            while (G.Phase != Phase.Report) yield return 1;
            G.NextDay();
            yield return 10;
            Clear();
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            for (var e = WaitForWorker(); e.MoveNext();) yield return e.Current;
            Check(Staff.All.Any(w => w.who == Worker.Hasan), "kayıttan Hasan Amca gelmedi");
            Check(HasanAtWork && HasanAtWork.body.look.Key == Staff.All.First(w => w.who == Worker.Hasan).MakeLook().Key, "kayıttan sonra yüzü değişti");
        }

        /// Kalabalık bedenleri oyun zamanıyla aralıklı getirir, kare saymak yetmez: beden gelene kadar, en çok 10 saniye.
        static IEnumerator WaitForWorker()
        {
            double until = EditorApplication.timeSinceStartup + 10;
            while (!HasanAtWork && EditorApplication.timeSinceStartup < until) yield return 1;
        }

        /// Açık kalmış kartları kapatır.
        static void Clear()
        {
            while (Events.Card != null)
            {
                var open = Events.Card.result == null ? Events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) Events.Pick(open.key);
                Events.Continue();
            }
        }

        /// Kartı F1'in yolundan açar ve resmini çeker.
        static IEnumerator Ask(string id, string name)
        {
            Clear();
            var why = Events.Try(id);
            Check(why == null, $"{id} açılmadı: {why}");
            yield return 40;
            Inside(name);
            Shot(name);
        }

        static VisualElement Choice(string text) =>
            Root.Query(className: "ev-choice").ToList().Find(b => b.Q<Label>(className: "ev-choice-text").text.StartsWith(text)); // sonuna etkisi yazılabilir

        /// Kart ekranın içinde mi, görünen düğmelerin yazısı kartın içinde mi?
        static void Inside(string name)
        {
            var card = Root.Q(className: "ev-card");
            if (card == null) { Problems.Add($"{name}: kart yok"); return; }
            var screen = Root.worldBound;
            var b = card.worldBound;
            if (b.xMin < screen.xMin || b.yMin < screen.yMin || b.xMax > screen.xMax || b.yMax > screen.yMax) Problems.Add($"{name}: kart ekrandan taşıyor {b}");
        }

        static void LookAt(Agent a)
        {
            var at = a.transform.position;
            IsoCamera.I.target = new Vector3(at.x, 0, at.z);
            IsoCamera.I.size = 3f;
        }

        static void Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            d.x = x; d.z = z;
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{type} ({x}, {z}) konamadı: {why}"); return; }
            W.Add(d);
        }
    }
}
