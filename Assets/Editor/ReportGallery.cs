using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Gece raporunu, ödenmeyen maaşı ve eksi kasada eşya satışını oyunun içinde gezer; resimleri Builds/report_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class ReportGallery
    {
        [MenuItem("Casino/Rapor Galerisi")]
        public static void Run() => PlayGallery.Run("RAPOR", Walk);

        /// Haksız oyunun rapordaki satırı (#652): F1 düğmesi, kumarhanede bir gece, rapor.
        public static void Unfair() => PlayGallery.Run("HAKSIZ", UnfairWalk);

        static IEnumerator UnfairWalk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            KeepCard = true;
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi");
            IntroStage.I.End();
            G.Set(Stat.Cash, 300000, "Test"); G.Set(Stat.Reputation, 60, "Test"); G.Set(Stat.Heat, 20, "Test");
            yield return 2;
            Check(CasinoVenue.Furnish(G) == 0, "eşyaların hepsi sığmadı");
            foreach (var i in W.items.Values.Where(i => i.data.type is "roulette" or "blackjack" or "poker" or "videopoker" or "hilo" or "rocket" or "mines").ToList()) W.Remove(i.data.id); // en sert kuralları bile sınırın altında
            var dev = Object.FindAnyObjectByType<DevMenu>();
            dev.Toggle();
            yield return 5;
            Click(Root.Query(className: "he-dev-btn").ToList().First(b => b.Q<Label>().text == "Harshest house rules"));
            dev.Toggle();
            Clear();
            for (int i = 0; i < 50 && !G.SkipNight(); i++) Clear();
            yield return Quiet;
            Fits("unfair");
            Check(G.Find<Heat>().PlayedEdge > PoliceNumbers.UnfairFrom, $"oyunlar haksız olmadı: {G.Find<Heat>().PlayedEdge}");
            Check(Book.Query<Label>().ToList().Any(l => l.text.Contains("your games are unfair")), "raporda nedeni yok");
        }

        /// Kapanış sayımı (#909): temiz gecede satır yok; F1'den hırsızlık, soygun ve hileciyle (#1141) birer satır ve birer ipucu. Kapanışın süresi de ölçülür.
        public static void Count() => PlayGallery.Run("SAYIM", CountWalk);

        static IEnumerator CountWalk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            KeepCard = true;
            Clear();
            Put("hilo", -1.6f, 1.2f);
            Staff.Assign(Staff.All[0], Item("hilo").id);
            var dev = Object.FindAnyObjectByType<DevMenu>();
            foreach (var (name, theft, robbery) in new[] { ("clean", false, false), ("theft", true, false), ("robbery", false, true), ("both", true, true), ("cheat", false, false) })
            {
                Clear();
                G.Set(Stat.Cash, 4000, "Test");
                Check(G.OpenNight(), name + ": gece açılmadı: " + G.WhyClosed());
                yield return 60;
                Clear();
                if (theft) Press("A dealer steals, no card");
                yield return 5;
                if (robbery) Press("4.3 Robbery attempt");
                if (name == "cheat")
                {
                    for (int i = 0; i < 2000 && G.Find<NightShift>().Sim.Inside.All(x => x.table == null || x.vip); i++) { Clear(); yield return 1; }
                    Press("Make a guest a cheat");
                }
                Hud.I.SetSpeed(3);
                for (int i = 0; i < 9000 && G.Phase == Phase.Night; i++) { Clear(); yield return 1; }
                Hud.I.SetSpeed(1);
                float from = Time.time;
                for (int i = 0; i < 2000 && G.Phase == Phase.Closing; i++) yield return 1;
                Debug.Log($"SAYIM {name}: kapanış {Time.time - from:0.00} sn, çizelge {ClosingLights.Seconds} sn");
                yield return Quiet;
                Check(G.Phase == Phase.Report && Book != null, name + ": rapor açılmadı: " + G.Phase);
                Fits("count_" + name);
                var boxes = Root.Query(className: "rp-count").ToList();
                var said = boxes.SelectMany(b => b.Query<Label>().ToList()).Select(l => l.text).ToList();
                Debug.Log($"SAYIM {name}: {string.Join(" | ", said)}; kâr {G.Report.Profit}, kasa {G.Report.Start(Stat.Cash)} > {G.Report.End(Stat.Cash)}");
                Check(boxes.Count == (G.Report.CountLine == null ? 0 : 1) && said.Count == boxes.Count * 2, $"{name}: {boxes.Count} sayım kutusu, {said.Count} yazı");
                if (theft) Check(G.Report.TablesShort > 0, name + ": masa eksiği yazmadı");
                if (robbery) Check(G.Report.CashShort > 0 || !G.Report.lines.Exists(l => l.why == RobberyEvent.Taken), name + ": kasa eksiği yazmadı");
                if (name == "cheat") Check(said.Contains(ReportScreen.CheatNoCamera), "hilecinin ipucu yazmadı");
                if (name == "both")
                {
                    GameRunner.I.ToMenu();
                    yield return 5;
                    GameRunner.I.Continue();
                    yield return Quiet;
                    Check(Root.Query(className: "rp-count").ToList().SelectMany(b => b.Query<Label>().ToList()).Select(l => l.text).SequenceEqual(said), "kayıttan sonra sayım değişti");
                }
                G.NextDay();
                yield return 5;
            }

            void Press(string button)
            {
                dev.Toggle();
                Click(Root.Query(className: "he-dev-btn").ToList().First(b => b.Q<Label>().text == button));
                if (Root.Query(className: "he-dev-btn").ToList().Count > 0) dev.Toggle();
            }
        }

        const int Quiet = 30;
        static Game G => Game.I;
        static World W => World.I;
        static Events Events => G.Find<Events>();
        static Costs Costs => G.Find<Costs>();
        static Staff Staff => G.Find<Staff>();
        static void Shot(string name) => PlayGallery.Shot("report_" + name);
        static VisualElement Book => Root.Q(className: "rp");
        static VisualElement Window => Root.Q(className: "short-window");
        static string Toast => Root.Q<Label>(className: "toast-in").text;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            G.MoveIn(VenueDefs.Of(1).Make(), 1500);
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            KeepCard = true;
            Clear();
            Put("hilo", -1.6f, 1.2f);
            Staff.Assign(Staff.All[0], Item("hilo").id);

            // ---------- ilk geceden önce düğme kapalı (#437) ----------
            Check(LastNight.ClassListContains("off"), "ilk geceden önce Last night açık görünüyor");
            Click(LastNight);
            yield return 5;
            Check(Book == null && Toast is "Opens after your first night" or "No night to look back on yet", "ilk geceden önce rapor açıldı ya da nedeni yazmadı: " + Toast); // ilk gece rehberi menüyü kendisi de kilitler
            Shot("0_no_night_yet");

            // ---------- ilk gece ----------
            G.SkipNight();
            yield return Quiet;
            Fits("1_first_night");
            Check(Rows("Rent") == "-" + Lang.Money(CostNumbers.Rent[0]) && Rows("Wages") == "-$15" && Rows("Deals") == null, $"giderler: {Rows("Rent")}, {Rows("Wages")}, {Rows("Deals")}");

            // ---------- rapordayken kapatıp açınca aynı sayfa ----------
            string line = Book.Q<Label>(className: "rp-line").text, total = Total;
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.Continue();
            yield return Quiet;
            Check(G.Phase == Phase.Report && Book != null && Book.Q<Label>(className: "rp-line").text == line && Total == total, "kayıttan aynı rapor gelmedi");

            // ---------- oynanan gece: alışveriş, olaylar, personel ----------
            Click(Book.Q(className: "rp-next"));
            yield return 5;
            Clear();
            Check(G.Phase == Phase.Day, "Next day sabaha geçmedi");

            // ---------- dünkü rapor gündüz açılır, gün ilerlemez (#437) ----------
            for (int again = 0; again < 2; again++) // ikincisi kayıttan sonra
            {
                Check(Book == null && !LastNight.ClassListContains("off"), "gündüz Last night kapalı");
                Shot(again == 0 ? "1_day_menu" : "1_day_menu_loaded");
                Click(LastNight);
                yield return Quiet;
                Fits(again == 0 ? "1_by_day" : "1_by_day_loaded");
                Check(Total == total && Book.Q<Label>(className: "rp-title").text == "Night 1", $"gündüz başka rapor açıldı: {Total}");
                Check(Book.Q(className: "rp-next").Q<Label>().text == "Close", "düğmede Close yazmıyor");
                Click(Book.Q(className: "rp-next"));
                yield return 5;
                Check(Book == null && G.Phase == Phase.Day && G.Night == 2, $"kapanınca gün ilerledi: {G.Phase}, {G.Night}");
                if (again > 0) break;
                GameRunner.I.ToMenu();
                yield return 5;
                GameRunner.I.Continue();
                yield return Quiet;
                Clear();
            }
            G.Set(Stat.Cash, 6000, "Test");
            Put("jukebox", 3.4f, 1.6f);
            var cool = Catalog.Get("aircon").NewData();
            Check(ItemShop.FindSpot(W, cool), "klima için yer yok");
            W.Add(cool);
            Staff.ForceHire(Role.Guard);

            // ---------- dükkân kartında etki, panelde gecelik gider (#434) ----------
            foreach (var section in new[] { "Masalar", "Oturma", "Dekor", "Donanım" })
            {
                var chip = Hud.I.TabOf(section); string tab = chip.tooltip; Click(chip);
                yield return Quiet;
                Shot("2_shop_" + tab.ToLowerInvariant().Replace(' ', '_'));
                foreach (var l in Root.Query(className: "card-fx").ToList().Cast<Label>())
                    if (l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x > l.contentRect.width + 1) Problems.Add($"{tab}: kartta '{l.text}' sığmıyor");
            }
            Check(Root.Query(className: "card").ToList().Find(c => (string)c.userData == "aircon")?.Q<Label>(className: "card-fx").text == "+6", "klima kartında etkisi yazmıyor");
            string Box() => Root.Query(className: "card").ToList().Find(c => (string)c.userData == "jukebox")?.Q<Label>(className: "card-fx").text;
            Click(Hud.I.TabOf("Dekor"));
            yield return 5;
            Check(Box() == "+1.5", "ikinci müzik kutusunun kartı azalmış Appeal'ı yazmıyor: " + Box());
            BuildController.I.Select(W.items.Values.First(i => i.data.type == "aircon"));
            yield return Quiet;
            Shot("2_item_cost");
            Check(Root.Q<Label>(className: "vs-cost") is { } cost && ItemCard.Full(cost) == "Running cost: $25 a night", "klimanın gecelik gideri yazmıyor");
            BuildController.I.Select(null);
            yield return 5;
            Click(Root.Q(className: "bl")?.Q(className: "btn")); // dükkânı kapat
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return 60;
            Clear();
            // ---------- müşterinin keyfi ve nedenleri (#676) ----------
            Guest seated = null;
            Hud.I.SetSpeed(3);
            while (G.Clock < 40 && G.Phase == Phase.Night && seated == null) { Clear(); seated = G.Find<NightShift>().Sim.Inside.FirstOrDefault(x => x.hands > 1 && G.Find<NightFloor>().BodyOf(x)); yield return 1; }
            Hud.I.SetSpeed(1);
            Check(seated != null, "masada oynayan müşteri yok");
            if (seated != null)
            {
                G.Find<GuestPanel>().Clicked(G.Find<NightFloor>().BodyOf(seated));
                yield return 5;
                Shot("2_guest");
                Check(Reasons().Length > 0, "müşterinin keyfinin nedeni yazmıyor");
                Hud.I.SetSpeed(0); // sonraki el keyfi yeniden hesaplamasın
                (seated.edgeMood, seated.mood) = (-30, 35);
                for (int i = 0; i < 600 && !Root.Query<Label>(className: "guest-key").ToList().Any(l => l.text == "Unhappy"); i++) yield return 1; // kart 0,2 saniyede bir yenilenir
                Shot("2_guest_sad");
                Check(Reasons().FirstOrDefault() == "House edge feels high", "mutsuz müşteride kasa payı yazmıyor: " + string.Join(", ", Reasons()));
                Hud.I.SetSpeed(1);
            }
            var litter = Events.Start("1.5");
            Check(litter != null, "çöp olayı başlamadı");
            if (litter != null) Events.Attend(litter);
            Check(Events.Try("2.6") == null, "komşu gelmedi");
            Events.Pick("gift");
            Events.Continue();
            G.SkipNight();
            yield return Quiet;
            Fits("2_busy_night");
            Check(G.Report.solved.Contains("Litter on the floor") && G.Report.solved.Contains("Noise complaint"), "çözülen olaylar yok: " + string.Join(", ", G.Report.solved));
            Check(Rows("Electricity") == "-$35" && Rows("Noise complaint") != null, $"elektrik {Rows("Electricity")}");
            Check(Book.Query<Label>(className: "rp-why").ToList().Any(l => l.text == "Air conditioner $25, Jukebox $10"), "elektriği kimin yaktığı yazmıyor");

            // ---------- en kalabalık rapor, iki ekran boyunda ----------
            G.NextDay();
            yield return 5; // sabah kartı bir sonraki karede açılır
            Clear();
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            yield return 5;
            Clear();
            foreach (var g in HouseEdge.Games) G.Add(Stat.Cash, 1234, g.name);
            foreach (var t in new[] { "A raise, please", "Haydar drops by", "Burst pipe", "Fight at the table", "Hasan Amca" }) G.Add(Stat.Cash, -210, t);
            G.Add(Stat.Cash, 60, "Drinks");
            foreach (var s in new[] { Stat.Reputation, Stat.Heat, Stat.Satisfaction, Stat.Trust }) { G.Add(s, 8.5f, "Something with a rather long name"); G.Add(s, -4.2f, "Another long reason"); G.Add(s, 3, "One more"); }
            foreach (var t in EventTexts.All.Take(9)) G.Core.today.solved.Add(t.title);
            G.Core.today.notes.Add("Wages were not paid. Your people are less loyal.");
            G.Core.today.notes.Add("Deniz quit.");
            G.Core.week.Clear();
            G.Core.today.lines.Add(new ReportLine { stat = Stat.Heat, why = "A fifth reason", amount = 1, times = 1 });
            G.Core.week.AddRange(new[] { 480, 12650, -9875, 18240, 0, 104310, 27400 }); // kumarhane boyunda sayılar da sığsın
            G.SkipNight();
            yield return Quiet;
            Fits("3_crowded");
            Size(1920, 1080);
            yield return Quiet;
            Fits("3_crowded_1080");
            Check(Book.Query(className: "rp-day").ToList().Count == Game.WeekNights, "grafikte 7 gece yok");
            Size(1280, 720);
            yield return 5;

            // ---------- maaş ödenmiyor, sabah kasa eksi ----------
            G.NextDay();
            Clear();
            G.Set(Stat.Cash, -400, "Test");
            G.SkipNight();
            yield return Quiet;
            Fits("4_unpaid");
            Check(G.Report.notes.Count > 0 && Book.Q(className: "rp-note") != null && G.Cash < 0, $"maaş ödendi mi? kasa {G.Cash}");
            G.NextDay();
            KeepCard = false; // sabah gelen kart cevaplanmadan pencere açılmaz, bundan sonrası kartları kendisi geçer
            yield return Quiet * 2;
            Check(Window != null, "satış penceresi kendisi açılmadı");
            Shot("5_sell");
            Inside(Window, "5_sell");
            Click(Window?.Q(className: "x"));
            yield return 5;
            Check(Window == null && Root.Q(className: "short-owed")?.resolvedStyle.width > 0, "sağdaki eksi kasa kutusu yok");
            Shot("5_short_panel");
            Click(Root.Q(className: "open"));
            yield return 5;
            Check(G.Phase == Phase.Day && Toast.Contains("Sell something"), $"kapı eksi kasayla açıldı: {G.Phase}, {Toast}");
            Click(Root.Q(className: "short").Q(className: "btn"));
            yield return 5;
            int before = G.Cash, worth = Costs.SalePrice(Costs.ForSale[0]), count = W.data.items.Count;
            var sell = Window.Q(className: "short-list").Q(className: "btn");
            string sold = ItemNames.InText(Costs.ForSale[0]);
            Click(sell);
            yield return 5;
            Check(G.Cash == before && sell.ClassListContains("ask") && sell.Q<Label>().text == $"Sure? Sell for {Lang.Money(worth)}", "satış sormadı");
            Click(sell);
            yield return 10;
            Check(Toast.Contains(sold), $"satılan eşya yazmadı: {Toast}");
            Check(G.Cash == before + worth && W.data.items.Count == count - 1, $"satış: {before} + {worth} → {G.Cash}");
            Check(G.Cash < 0 || Window == null && Root.Q(className: "short") == null, "kasa düzelince pencere kapanmadı");

            // ---------- satacak bir şey kalmayınca kapılar yine açılır ----------
            G.Set(Stat.Cash, -9000, "Test");
            yield return 5;
            for (int i = 0; i < 100 && Costs.ForSale.Count > 0; i++) Costs.Sell(Costs.ForSale[0]);
            if (Window == null) Click(Root.Q(className: "short").Q(className: "btn"));
            yield return Quiet;
            Shot("6_nothing_left");
            Check(W.data.items.Any(i => i.type == "hilo"), "son masa da satıldı");
            Click(Window?.Q(className: "x"));
            yield return 5;
            Click(Root.Q(className: "open")); // kasa boş: ilk tık sorar (#501)
            yield return 5;
            Check(G.Phase == Phase.Day && G.Asked, "boş kasayla sormadan açıldı");
            Click(Root.Q(className: "open"));
            yield return 5;
            Check(G.Phase == Phase.Night, "eksi kasayla oyun kilitlendi: " + G.WhyClosed());
        }

        // ---------- yardımcılar ----------
        static VisualElement LastNight => MenuButton(ReportScreen.Title);
        static string Total => Book.Q<Label>(className: "rp-total").text;
        static string Rows(string name) => Book.Query(className: "rp-row").ToList().Find(r => r.Q<Label>(className: "rp-name").text == name)?.Q<Label>(className: "rp-num").text;

        /// Defterin tamamı, toplamı ve düğmesi ekranda mı?
        static void Fits(string name)
        {
            Shot(name);
            if (Book == null) { Problems.Add($"{name}: rapor yok"); return; }
            Inside(Book, name);
            foreach (var part in new[] { "rp-next", "rp-total", "rp-say" })
            {
                var e = Book.Q(className: part);
                var b = e.worldBound;
                if (b.yMax > Book.worldBound.yMax + 1 || b.xMax > Book.worldBound.xMax + 1 || b.height < 10) Problems.Add($"{name}: {part} defterin dışında {b}");
            }
            var side = Book.Q(className: "rp-side");
            var last = side.Children().Last().worldBound;
            float foot = Book.Q(className: "rp-foot").worldBound.yMin + 1;
            if (side.worldBound.yMax > foot) Problems.Add($"{name}: sağ sütun taşıyor {side.worldBound.yMax:0}");
            if (last.yMax > foot && ((ScrollView)side).verticalScroller.highValue <= 0) Problems.Add($"{name}: sağ sütunun sonu görünmüyor {last.yMax:0}");
            foreach (var day in Book.Query(className: "rp-day").ToList())
                foreach (var l in day.Query<Label>().ToList())
                    if (l.worldBound.width > day.worldBound.width + 1) Problems.Add($"{name}: grafikte '{l.text}' sığmıyor");
        }

        static void Inside(VisualElement e, string name)
        {
            if (e == null) return;
            var screen = Root.worldBound;
            var b = e.worldBound;
            if (b.xMin < screen.xMin || b.yMin < screen.yMin || b.xMax > screen.xMax || b.yMax > screen.yMax) Problems.Add($"{name}: ekrandan taşıyor {b}");
        }

        static void Clear()
        {
            while (Events.Card != null)
            {
                var open = Events.Card.result == null ? Events.Card.choices.LastOrDefault(c => c.why == null) : null;
                if (open != null) Events.Pick(open.key);
                Events.Continue();
            }
        }

        static string[] Reasons() => Root.Query(className: "guest-why").ToList().Where(r => r.resolvedStyle.display == DisplayStyle.Flex).Select(r => r.Q<Label>().text).ToArray();

        static ItemData Item(string type) => W.data.items.First(i => i.type == type);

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
