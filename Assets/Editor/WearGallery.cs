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
    /// Dayanıklılık çubuğunu, bakım fonunu, duran klimayı, teknisyenin tamirini ve beş bina olayını oyunun içinde gezer; resimleri Builds/wear_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class WearGallery
    {
        [MenuItem("Casino/Arıza Galerisi")]
        public static void Run() => PlayGallery.Run("ARIZA", Walk);

        const int Quiet = 70;
        static Game G => Game.I;
        static World W => World.I;
        static Wear Wear => G.Find<Wear>();
        static Events Events => G.Find<Events>();
        static Building Building => G.Find<Building>();
        static void Shot(string name) => PlayGallery.Shot("wear_" + name);
        static string Toast => Root.Q<Label>(className: "toast-in").text;
        static ItemData Item(string type) => W.data.items.First(i => i.type == type);
        static Live Now(string id) => Events.Lives.FirstOrDefault(e => e.what.Id == id);

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Put("hilo", -1.6f, 1.2f);
            G.Find<Staff>().Assign(G.Find<Staff>().All[0], Item("hilo").id);
            G.SkipNight();
            G.NextDay();
            G.Set(Stat.Cash, 9000, "Test");
            foreach (var t in new[] { "aircon", "neon" }) { var d = Catalog.Get(t).NewData(); Check(ItemShop.FindSpot(W, d), t + " için yer yok"); W.Add(d); }
            Put("jukebox", 3.6f, .2f, d => d.rot = 90);
            Click(Root.Q(className: "bl").Q(className: "btn")); // dükkânı kapat
            yield return Quiet;

            // ---------- eşya paneli ----------
            foreach (var (left, name) in new[] { (100, "panel_1_good"), (56, "panel_2_used"), (18, "panel_3_worn") })
            {
                Item("aircon").wear = 100 - left;
                Pick("aircon");
                yield return Quiet;
                Shot(name);
                Fits(name, "side");
            }
            Item("aircon").broken = true;
            Pick("aircon");
            yield return Quiet;
            Shot("panel_4_broken");
            Fits("panel_4_broken", "side");
            G.Set(Stat.Cash, 100, "Test");
            Pick("aircon");
            yield return 5;
            Click(Root.Q(className: "wear-repair"));
            Check(Toast == "$40 short" && Item("aircon").broken, "parasız tamir oldu: " + Toast);
            G.Set(Stat.Cash, 9000, "Test");
            Pick("aircon");
            yield return 5;
            Click(Root.Q(className: "wear-repair")); // ilk basış sorar
            yield return 15;
            Check(G.Cash == 9000 && Item("aircon").broken, "tamir sormadan yapıldı");
            Shot("panel_4_ask");
            Fits("panel_4_ask", "side");
            Click(Root.Q(className: "wear-repair"));
            yield return 30;
            Check(G.Cash == 8860 && Tycoon.Wear.Durability(Item("aircon")) == 100 && W.CanUndo, $"panelden tamir olmadı: {G.Cash}");
            Shot("panel_5_repaired");
            BuildController.I.BeginPlace(Catalog.Get("jukebox"));
            yield return Quiet;
            Shot("panel_6_buying");
            BuildController.I.Cancel();
            BuildController.I.Select(null);

            // ---------- bakım fonu ----------
            Click(MenuButton("Venue"));
            yield return Quiet;
            Check(Root.Q<Label>(className: "wear-fund-total")?.text == "Items wear out every night" && Root.Q(className: "wear-fund").tooltip.Contains("breakdowns x"), "bakım fonunun cümlesi ya da ipucu yok");
            Shot("fund_1_none");
            Fits("fund_1_none", "he-window");
            Click(Root.Query(className: "wear-fund-opt").ToList()[2]);
            yield return 20;
            Check(Wear.Level == 2 && Wear.FundTonight == 7, $"fon ayarlanmadı: {Wear.Level}, {Wear.FundTonight}");
            Shot("fund_2_full");
            Fits("fund_2_full", "he-window");
            // teknisyenler ve yedek parça gelince kutu büyüyüp üstündeki satırları ezmesin (#417)
            for (int i = 0; i < 3; i++) G.Find<Staff>().ForceHire(Role.Technician);
            G.Find<StaffTrouble>().GiveParts();
            foreach (var (w, h) in new[] { (1920, 1080), (1280, 720) })
            {
                Size(w, h);
                Click(MenuButton("Venue")); yield return 5;
                Click(MenuButton("Venue")); yield return 20;
                Shot("fund_3_helped_" + w);
                Fits("fund_3_helped_" + w, "he-window");
                var fund = Root.Q(className: "wear-fund").worldBound;
                foreach (var c in Root.Query(className: "vs-value").ToList().Concat(Root.Query(className: "vs-work").ToList()))
                    Check(c.worldBound.height > 60 && c.worldBound.yMax <= fund.yMin + 1, $"{w}: bakım fonu {c.Q<Label>().text} satırını örtüyor: {c.worldBound} {fund}");
                Check(fund.height < 100, $"{w}: bakım fonu kutusu uzadı: {fund.height}");
            }
            foreach (var w in G.Find<Staff>().All.Where(w => w.Role == Role.Technician).ToArray()) G.Find<Staff>().Fire(w);
            G.Find<StaffTrouble>().MovedIn(); // parçalar biter
            Click(MenuButton("Venue"));
            Wear.SetFund(0);
            yield return 5;

            // ---------- 2.1: klima durur, oyuncu tamir eder ----------
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Item("aircon").wear = 85; // kapılar açıldıktan sonra: arızayı gece değil gezinti başlatsın
            while (G.Clock < 14) yield return 1;
            Close("aircon");
            yield return Quiet;
            Shot("2.1_0_working");
            Check(Events.Try("2.1") == null && Now("2.1")?.item == Item("aircon").id, "klima durmadı");
            yield return Quiet;
            Shot("2.1_1_stopped");
            IsoCamera.I.Frame();
            yield return Quiet;
            Shot("2.1_2_stopped_wide");
            int cash = G.Cash;
            Click(Root.Q(className: "ev-pin"));
            Check(cash - G.Cash is >= 100 and <= 140 && !Item("aircon").broken && Now("2.1") == null, $"tıklayınca tamir olmadı: {cash - G.Cash}");
            yield return 20;
            Shot("2.1_3_repaired");
            Item("jukebox").wear = 90; // sıradaki müzik kutusu, bu sefer bakılmaz
            Check(Events.Try("2.1") == null, "müzik kutusu durmadı");
            Hud.I.SetSpeed(3);
            while (Now("2.1") != null && G.Phase == Phase.Night) yield return 1;
            Check(Item("jukebox").broken && G.OutOfUse(Item("jukebox")) == "Broken", "bakılmayan müzik kutusu kapalı kalmadı");
            yield return 20;
            Shot("2.1_4_ignored");
            while (G.Phase != Phase.Report) yield return 1;
            Hud.I.SetSpeed(1);
            G.NextDay();
            yield return Quiet;
            Shot("2.1_5_morning");
            Click(Root.Q(className: "wear-mark"));
            yield return 20;
            Check(BuildController.I.selected && BuildController.I.selected.data.type == "jukebox", "anahtara basınca eşya seçilmedi");
            Shot("2.1_6_selected");
            BuildController.I.Select(null);

            // ---------- kayıttan sürer ----------
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(Item("jukebox").broken && Tycoon.Wear.Durability(Item("aircon")) == 96, "kayıttan yıpranma gelmedi");

            // ---------- teknisyen ----------
            var tech = G.Find<Staff>().ForceHire(Role.Technician);
            tech.skill = 2; tech.hired = G.Night - 1; // yeni alınan ilk gününde tamire çıkmaz (#546)
            yield return 100;
            Check(G.OpenNight(), "gece açılmadı");
            Check(!Item("jukebox").broken, "teknisyen kapılar açılmadan tamir etmedi");
            while (G.Clock < 12) yield return 1;
            Item("aircon").wear = 85;
            Check(Events.Try("2.1") == null, "klima durmadı");
            Close("aircon");
            while (Now("2.1") is { helper: null }) yield return 1;
            var body = Now("2.1")?.helper;
            Check(body, "teknisyen gitmedi");
            float limit = G.Clock + 25;
            while (body && body.body.act != Act.Fix && Now("2.1") != null && G.Clock < limit) yield return 1;
            yield return 25;
            Shot("2.1_7_technician");
            while (Now("2.1") != null && G.Clock < limit) yield return 1;
            Check(!Item("aircon").broken && Tycoon.Wear.Durability(Item("aircon")) == 100, "teknisyen tamir etmedi");
            Check(!G.Core.today.lines.Exists(l => l.why == Events.Find("2.1").Text.title), "teknisyenin tamiri para tuttu");
            yield return 20;
            Shot("2.1_8_technician_done");
            G.SkipNight();
            G.NextDay();
            foreach (var w in G.Find<Staff>().All.Where(w => w.Role == Role.Technician).ToArray()) G.Find<Staff>().Fire(w);

            // ---------- 2.5: tesisat ----------
            G.Set(Stat.Cash, 9000, "Test");
            G.Find<Renovation>().Buy(Renovation.Of(RenovationKind.Water));
            foreach (var k in new[] { RoomKind.Toilet, RoomKind.Bar }) Check(G.Find<Rooms>().Buy(RoomDefs.Of(k)), $"{k} alınamadı");
            var toilet = Rooms.Area(RoomKind.Toilet).Value;
            Put("wc", toilet.center.x, toilet.yMin + .4f);
            yield return Quiet;
            G.OpenNight();
            while (G.Clock < 12) yield return 1;
            Check(Events.Try("2.5") == null && Building.Flooded != null, "tesisat patlamadı");
            yield return Quiet;
            Shot("2.5_1_burst");
            var room = Rooms.Area(Building.Flooded.Value).Value;
            IsoCamera.I.target = new Vector3(room.center.x, 0, room.center.y);
            IsoCamera.I.size = 3.6f;
            yield return Quiet;
            Shot("2.5_2_close");
            Check(W.data.items.Where(i => room.Contains(new Vector2(i.x, i.z)) && !Catalog.Get(i.type).wall).All(i => G.OutOfUse(i) != null), "su basan odada çalışan eşya var");
            cash = G.Cash;
            Click(Root.Q(className: "ev-pin"));
            yield return 20;
            Check(Building.Flooded == null && G.Cash < cash, "tamirci odayı açmadı");
            Shot("2.5_3_plumber");
            IsoCamera.I.Frame();

            // ---------- 2.6: komşu ----------
            for (var e = CardShots("2.6", "gift"); e.MoveNext();) yield return e.Current;
            Check(Building.Calm, "hediye sakinleştirmedi");
            G.SkipNight();
            G.NextDay();

            // ---------- 2. mekân: 2.2 ve 2.8 ----------
            G.OpenMap();
            yield return 5;
            G.Set(Stat.Cash, 30000, "Test");
            G.MoveIn(VenueDefs.Of(2).Make(), 6000);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            Put("roulette", -2, 1);
            Put("rocket", 3, 5);
            Put("slot", -4, 5, d => d.len = 1);
            var dealer = G.Find<Staff>().ForceHire(Role.Dealer);
            G.Find<Staff>().Assign(dealer, Item("roulette").id);
            G.Set(Stat.Reputation, 60, "Test");
            Item("roulette").wear = 82;
            Pick("roulette");
            yield return Quiet;
            Shot("2.2_0_panel");
            Click(Root.Q(className: "wear-repair")); yield return 15; // ruletin dar panelinde soru
            Shot("2.2_0_panel_ask");
            Fits("2.2_0_panel_ask", "side");
            Fits("2.2_0_panel", "side");
            Pick("rocket");
            yield return Quiet;
            Fits("rocket", "side");
            BuildController.I.Select(null);
            Item("roulette").wear = 0;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            Item("roulette").wear = 82;
            while (G.Clock < 20) yield return 1;
            Check(Events.Try("2.2") == null, "çark kaymadı");
            Close("roulette");
            yield return Quiet;
            Shot("2.2_1_drift");
            float trust = G.Get(Stat.Trust);
            Check(G.OutOfUse(Item("roulette")) == null, "çark kayınca masa kapandı");
            Hud.I.SetSpeed(3);
            while (Now("2.2") != null && G.Phase == Phase.Night) yield return 1;
            Check(G.Get(Stat.Trust) == trust - BuildingNumbers.WheelTrust, $"güven düşmedi: {trust} → {G.Get(Stat.Trust)}");
            yield return 20;
            Shot("2.2_2_ignored");
            Hud.I.SetSpeed(1);

            // duran roket: ekranı da kararır
            Item("rocket").wear = 90;
            Check(Events.Try("2.1") == null && Item("rocket").broken, "roket durmadı");
            Close("rocket");
            yield return Quiet;
            Shot("2.1_9_rocket");
            Check(!W.items[Item("rocket").id].Screen.On, "duran roketin ekranı yanıyor");
            IsoCamera.I.Frame();
            for (var e = CardShots("2.8", "haggle"); e.MoveNext();) yield return e.Current;
            G.SkipNight();
            G.NextDay();
            Debug.Log($"ARIZA kira çarpanı {G.Value(Tycoon.Building.RentTimes)}");
            GameRunner.I.ToMenu();
            yield return 5;

            // eski modlar eskisi gibi
            GameRunner.I.OpenFree();
            yield return Quiet;
            Check(W.data.items.All(i => i.wear == 0 && !i.broken) && Root.Q(className: "wear-mark") == null, "eski modda yıpranma var");
            Shot("old_free");
        }

        /// Kartı açar, sorusunu ve sonucunu çeker.
        static IEnumerator CardShots(string id, string key)
        {
            KeepCard = true;
            while (Events.Card != null) { Events.Pick(Events.Card.choices.FirstOrDefault(c => c.why == null)?.key); Events.Continue(); }
            Check(Events.Try(id) == null, id + " açılmadı");
            yield return 40;
            Shot(id + "_1_card");
            Fits(id + "_1_card", "ev-card");
            Events.Pick(key);
            yield return 20;
            Shot(id + "_2_" + key);
            Fits(id + "_2_" + key, "ev-card");
            Events.Continue();
            KeepCard = false;
        }

        static void Pick(string type)
        {
            BuildController.I.Select(null);
            BuildController.I.Select(W.items[Item(type).id]);
        }

        /// Eşyaya yakından bakar.
        static void Close(string type)
        {
            var at = W.items[Item(type).id].transform.position;
            IsoCamera.I.target = new Vector3(at.x, 0, at.z) + new Vector3(1, 0, 1).normalized * (at.y / Mathf.Tan(IsoCamera.Pitch * Mathf.Deg2Rad) * .5f);
            IsoCamera.I.size = 3.4f;
        }

        static void Put(string type, float x, float z, Action<ItemData> set = null)
        {
            var d = Catalog.Get(type).NewData();
            d.x = x; d.z = z;
            set?.Invoke(d);
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{type} ({x}, {z}) konamadı: {why}"); return; }
            W.Add(d);
        }

        /// Paneldeki her yazı sığıyor mu, panel ekranda mı?
        static void Fits(string name, string cls)
        {
            var box = Root.Q(className: cls);
            if (box == null) { Problems.Add($"{name}: {cls} yok"); return; }
            var screen = Root.worldBound;
            var b = box.worldBound;
            if (b.xMin < screen.xMin || b.yMin < screen.yMin || b.xMax > screen.xMax || b.yMax > screen.yMax) Problems.Add($"{name}: panel ekrandan taşıyor {b}");
            foreach (var l in box.Query<Label>().ToList())
            {
                var r = l.contentRect;
                var need = l.MeasureTextSize(l.text, r.width + 1, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
                var one = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                if (wraps ? need.y > r.height + 1 : one.x > r.width + 1) Problems.Add($"{name}: '{l.text}' kesiliyor");
                if (l.worldBound.xMax > b.xMax + 1 || l.worldBound.yMax > b.yMax + 1) Problems.Add($"{name}: '{l.text}' panelden taşıyor");
            }
            Debug.Log($"ARIZA {name}: ekran {screen.width:0}x{screen.height:0}, panel {b.width:0}x{b.height:0}");
        }
    }
}
