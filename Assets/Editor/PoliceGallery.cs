using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Devriyeyi, ışık düğmesini, baskını, komiseri ve soygunu oyunun içinde gezer; resimleri Builds/police_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class PoliceGallery
    {
        /// Devriye, ışık, baskın ve oyun sonu.
        [MenuItem("Casino/Polis Galerisi")]
        public static void Run() => PlayGallery.Run("POLIS", Raids);

        /// Soygun ve Haydar. Ayrı durur, iki yarı iki kopyada aynı anda gezilebilsin.
        [MenuItem("Casino/Soygun Galerisi")]
        public static void RunRobbery() => PlayGallery.Run("SOYGUN", Robberies);

        const int Quiet = 40;
        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static Police Police => G.Find<Police>();
        static Patrol Patrol => G.Find<Patrol>();
        static Staff Staff => G.Find<Staff>();
        static void Shot(string name) => PlayGallery.Shot("police_" + name);
        static VisualElement LightButton => Root.Q(className: "police-lights")?.Q(className: "light");
        static string LightText => LightButton?.Q<Label>(className: "light-name")?.text;
        static float Heat => G.Get(Stat.Heat);
        static float Line(string why) => G.Core.today.lines.Where(l => l.stat == Stat.Heat && l.why == why).Sum(l => l.amount);
        static Agent Robber => Crowd.I.all.FirstOrDefault(a => a.role == Role.Brawler);

        static IEnumerator Open()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            G.Set(Stat.Cash, 9000, "Test"); // üçüne birden açılış parası yetmez, eksi kasayla da kapılar açılmaz
            Put("hilo", -1.6f, 1.2f);
            Put("slot", 1.4f, -1.8f);
            Put("safe", 3.4f, 1.6f);
            Staff.Assign(Staff.All[0], W.data.items.First(i => i.type == "hilo").id);
            Check(G.Cash >= 0, $"galerinin parası eşyalara yetmedi: {G.Cash}");
            Click(Root.Q(className: "bl")?.Q(className: "btn")); // dükkânı kapat
            KeepCard = true;
            Clear();
        }

        static IEnumerator Raids()
        {
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            Check(!Visible(LightButton), "ışık düğmesi gündüz görünüyor");

            // ---------- ilk gece: devriye yok, düğme var ----------
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return Quiet;
            Check(Patrol.Plan.Count == 0, "ilk gecede devriye var");
            Check(Visible(LightButton) && LightText == "Lights off", "ışık düğmesi yok: " + LightText);
            Shot("1_lights_on");

            // ---------- devriye ışığı görür ----------
            G.Set(Stat.Heat, 50, "Test");
            for (var e = Send(); e.MoveNext();) yield return e.Current;
            Check(LightText == "Police! Lights off", "düğme uyarmadı: " + LightText);
            Shot("2_patrol_coming");
            while (Street.I.Busy && !Street.I.AtDoor) { Tidy(); yield return 1; }
            yield return 5;
            Check(Patrol.Seen > 0, "çubuk dolmuyor");
            Shot("2_patrol_sees");
            for (var e = Away(); e.MoveNext();) yield return e.Current;
            Check(Line("Patrol saw the light") == PoliceNumbers.PatrolHeat && Line("Hidden from the patrol") == 0, $"devriye ısısı {Line("Patrol saw the light")}");

            // ---------- karanlıkta geçer ----------
            for (var e = Send(); e.MoveNext();) yield return e.Current;
            Click(LightButton);
            yield return 25;
            Check(G.LightsOff && LightText == "Turn the lights on", "ışık kapanmadı: " + LightText);
            while (Street.I.Busy && !Street.I.AtDoor) { Tidy(); yield return 1; }
            Shot("3_dark");
            for (var e = Away(); e.MoveNext();) yield return e.Current;
            Check(Line("Hidden from the patrol") == -PoliceNumbers.PatrolMissed, "karanlıkta geçen devriye saymadı");
            Click(LightButton);
            yield return 5;
            Check(!G.LightsOff, "ışık açılmadı");
            Check(G.Phase == Phase.Night, "gece erken bitti");
            for (var e = NextEvening(); e.MoveNext();) yield return e.Current;

            // ---------- 5.4: araba kapıya gelir, rüşvet ya da avukat ----------
            G.Set(Stat.Cash, 20000, "Test");
            G.Set(Stat.Heat, 90, "Test");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Clock < 3) yield return 1;
            Click(DevButton("Raid tonight", "Now"));
            DevToggle();
            for (int i = 0; i < 1500 && Events.Card?.what is not RaidEvent; i++) { Tidy(); yield return 1; }
            Check(Events.Card?.what is RaidEvent, "baskın kartı gelmedi");
            Check(Street.I.Police && Street.I.AtDoor, "baskın arabası kapıda değil");
            yield return Quiet;
            Inside("4_raid");
            Shot("4_raid");
            Click(Choice("Hire a lawyer"));
            yield return 20;
            Check(Events.Card?.result != null && Heat == PoliceNumbers.HeatAfterLawyer, $"avukat kurtarmadı, ısı {Heat}");
            Inside("4_raid_lawyer");
            Shot("4_raid_lawyer");
            Events.Continue();
            // yalnız baskın arabası beklenir: o gidince sıradaki devriye hemen yola çıkabilir
            Hud.I.SetSpeed(3);
            while (Police.Coming && G.Phase == Phase.Night) { Tidy(); yield return 1; }
            Hud.I.SetSpeed(1);
            Check(G.Phase == Phase.Night, "baskından sonra gece sürmüyor");
            Check(Line("Patrol saw the light") == 0 && Heat <= PoliceNumbers.HeatAfterRaid, $"baskın arabası devriye sayıldı: ısı {Heat}, satırlar: {string.Join(", ", G.Core.today.lines.Where(l => l.stat == Stat.Heat && !l.day).Select(l => l.why + " " + l.amount))}");

            for (var e = NextEvening(); e.MoveNext();) yield return e.Current;

            // ---------- rüşvet ve gizli çıkış: tutan kurtarır, tutmayan kapanır ----------
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Police.TestDoor = true;
            bool paid = false, refused = false, ran = false;
            for (int i = 0; i < 60 && !(paid && refused && ran); i++)
            {
                G.Set(Stat.Cash, 20000, "Test");
                G.Set(Stat.Heat, i % 2 == 0 ? 70 : 100, "Test");
                Clear();
                Check(Events.Try("5.4") == null, "baskın çağrılamadı");
                int price = PoliceNumbers.Bribe(G.Venue.tier, Heat);
                Events.Pick("bribe");
                if (Events.Card.result != null) { paid = true; Check(G.Cash == 20000 - price, $"rüşvet {price}, kasa {G.Cash}"); Events.Continue(); continue; }
                Check(G.Cash == 20000, $"geri itilen zarf ödendi: {G.Cash}");
                if (!refused)
                {
                    yield return Quiet;
                    Inside("4_bribe_refused");
                    Shot("4_bribe_refused");
                }
                refused = true;
                Events.Pick("backdoor");
                if (Events.Card.result != null) ran = true;
                else Events.Pick("lawyer");
                Events.Continue();
                yield return 2;
                Check(G.Phase == Phase.Night && !Police.Raiding, "atlatılan baskın bitmedi");
            }
            Check(paid && refused && ran, $"üç yol denenemedi: rüşvet {paid}, geri çevrilen {refused}, gizli çıkış {ran}");
            Police.TestDoor = false;
            for (var e = NextEvening(); e.MoveNext();) yield return e.Current;

            // ---------- hızlı geçişte baskın geceyi durdurur ----------
            G.Core.night = 10;
            int nights = 0;
            for (; nights < 60; nights++)
            {
                G.Set(Stat.Heat, 100, "Test");
                if (!G.SkipNight()) break;
                G.NextDay();
                Clear();
            }
            Check(nights < 60 && Events.Card?.what is RaidEvent, "hızlı geçişte baskın gelmedi");
            yield return Quiet;
            Shot("8_raid_after_skip");

            // ---------- hiçbir yol kalmayınca oyun biter ----------
            Events.Pick("lawyer");
            Events.Continue();
            yield return 5;
            G.Set(Stat.Cash, 0, "Test");
            Check(Events.Try("5.4") == null, "baskın çağrılamadı");
            yield return Quiet;
            Inside("9_raid_stuck");
            Shot("9_raid_stuck");
            Events.Continue();
            yield return 10;
            Check(G.Phase == Phase.Over && G.Ending == Police.Ending, $"oyun bitmedi: {G.Phase}");
            yield return Quiet;
            Shot("9_over");

            // ---------- biten oyun kayıttan yine son ekranı açar ----------
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(G.Phase == Phase.Over && G.Ending == Police.Ending, "kayıttan son ekran gelmedi");
            KeepCard = false;
        }

        static IEnumerator Robberies()
        {
            for (var e = Open(); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Cash, 4000, "Test");
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return Quiet;
            for (var e = Rob("5_robbery"); e.MoveNext();) yield return e.Current;
            Staff.ForceHire(Role.Guard);
            for (var e = Until(() => Crowd.I.all.Any(a => a.role == Role.Guard), 10); e.MoveNext();) yield return e.Current;
            yield return Quiet;
            for (var e = Rob("6_robbery_guard"); e.MoveNext();) yield return e.Current;
            for (var e = NextEvening(); e.MoveNext();) yield return e.Current;

            Check(Events.Try("5.1") == null, "Haydar gelmedi");
            yield return Quiet;
            Inside("7_haydar");
            Shot("7_haydar");
            float heat = Heat;
            Events.Pick("pay");
            Check(Heat < heat || heat == 0, $"Haydar'a ödemek ısıyı düşürmedi: {heat} → {Heat}");
            Events.Continue();

            // ---------- 2. mekânda sokak yok: ışık düğmesi de yok ----------
            Clear();
            G.OpenMap();
            G.MoveIn(VenueDefs.Of(2).Make(), 0);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            yield return 5;
            Clear();
            Check(G.OpenNight(), "2. mekânda gece açılmadı: " + G.WhyClosed());
            yield return Quiet;
            Shot("10_second_venue");
            Check(!Visible(LightButton), "2. mekânda ışık düğmesi görünüyor");
            KeepCard = false;
        }

        /// F1'in "Send a patrol" düğmesiyle aynı yol: sıraya girer, sokak boşalınca gelir.
        static IEnumerator Send()
        {
            Click(DevButton("Send a patrol"));
            DevToggle();
            for (int i = 0; i < 600 && !Street.I.Police; i++) { Tidy(); yield return 1; }
            Check(Street.I.Police, "devriye gelmedi");
            yield return Quiet;
        }

        /// Araba sokaktan çıkana kadar, hızlı.
        static IEnumerator Away()
        {
            Hud.I.SetSpeed(3);
            while (Street.I.Busy) { Tidy(); yield return 1; }
            Hud.I.SetSpeed(1);
        }

        /// Koşul tutana ya da süre (gerçek saniye) dolana kadar, oyun 3x hızda.
        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            Hud.I.SetSpeed(3);
            for (float end = Time.realtimeSinceStartup + seconds; !done() && Time.realtimeSinceStartup < end;)
            {
                Tidy();
                yield return 1;
            }
            Hud.I.SetSpeed(1);
        }

        static IEnumerator Rob(string name)
        {
            G.Set(Stat.Cash, 4000, "Test");
            Clear();
            bool Live() => Events.Lives.Any(l => l.what is RobberyEvent);
            Check(Events.Try("4.3") == null, name + ": soyguncu gelmedi");
            var live = Events.Lives.First(l => l.what is RobberyEvent);
            var safe = W.items.Values.First(i => i.data.type == "safe").Footprint;
            Check(Vector2.Dot(live.spot - safe.c, safe.ay) < 0, $"{name}: soyguncu kasanın arkasında");
            for (var e = Until(() => !Live() || Robber && (Robber.Pos - live.spot).sqrMagnitude < .1f, 15); e.MoveNext();) yield return e.Current;
            Check(Robber, name + ": soyguncunun bedeni yok");
            yield return Quiet;
            Shot(name);
            if (Live()) Events.Attend(live);
            for (var e = Until(() => !Live(), 15); e.MoveNext();) yield return e.Current;
            Check(!Live(), name + ": soygun bitmedi");
            yield return 15;
            Shot(name + "_end");
            for (var e = Until(() => !Robber, 15); e.MoveNext();) yield return e.Current;
            Check(!Robber, name + ": soyguncu salonda kaldı");
        }

        static IEnumerator NextEvening()
        {
            G.SkipNight();
            yield return 5;
            G.NextDay();
            yield return 5;
            Clear();
        }

        // ---------- F1 ----------
        static DevMenu Dev => Object.FindAnyObjectByType<DevMenu>();
        static void DevToggle() { if (Root.Q(className: "he-dev") != null) Dev.Toggle(); }

        /// Listedeki düğme; satırdaysa satırın adı ve düğmenin yazısı.
        static VisualElement DevButton(string text, string inRow = null)
        {
            if (Root.Q(className: "he-dev") == null) Dev.Toggle();
            var list = Root.Q(className: "he-dev");
            if (inRow == null) return list.Query(className: "he-dev-btn").ToList().Find(b => b.Q<Label>().text == text);
            var row = list.Query(className: "he-row").ToList().Find(r => r.Q<Label>(className: "he-name").text == text);
            return row?.Query(className: "btn").ToList().Find(b => b.Q<Label>().text == inRow);
        }

        // ---------- yardımcılar ----------
        static void Clear()
        {
            while (Events.Card != null)
            {
                var open = Events.Card.result == null ? Events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) Events.Pick(open.key);
                Events.Continue();
            }
        }

        /// Beklerken gelen rastgele kart zamanı durdurmasın; baskın kartını gezinti kendisi cevaplar.
        static void Tidy()
        {
            if (Events.Card != null && Events.Card.what is not RaidEvent) Clear();
        }

        static bool Visible(VisualElement e)
        {
            for (var x = e; x != null; x = x.parent) if (x.resolvedStyle.display == DisplayStyle.None) return false;
            return e != null;
        }

        static VisualElement Choice(string text) =>
            Root.Query(className: "ev-choice").ToList().Find(b => b.Q<Label>(className: "ev-choice-text").text == text);

        /// Kart ekranın içinde mi?
        static void Inside(string name)
        {
            var card = Root.Q(className: "ev-card");
            if (card == null) { Problems.Add($"{name}: kart yok"); return; }
            var screen = Root.worldBound;
            var b = card.worldBound;
            if (b.xMin < screen.xMin || b.yMin < screen.yMin || b.xMax > screen.xMax || b.yMax > screen.yMax) Problems.Add($"{name}: kart ekrandan taşıyor {b}");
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
