using System.Collections;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// "Open the doors" düğmesinin alt satırı (#501): gecenin gideri, boş kasa sorusu, baskın uyarısı; haritadaki fiyat ve yardım penceresi.
    /// Her hâli 1280x720 ve 1920x1080'de, iki yazı boyunda çeker: Builds/door_*.png.
    public static class DoorGallery
    {
        [MenuItem("Casino/Kapı Düğmesi Galerisi")]
        public static void Run() => PlayGallery.Run("KAPI", Walk);

        static Game G => Game.I;
        static VisualElement Door => Root.Q(className: "he-bottom").Q(className: "open");
        static string Said => Door.Q<Label>(className: "open-sub").text;
        /// Olağan gecede düğmede yalnız toplam yazar, dökümü ipucundadır (#839).
        static string Line => Said.StartsWith("Costs tonight: ") && !Said.Contains(" and the ") ? Door.tooltip : Said;
        static string NoCash => $"You have no cash to pay winners. Costs {Lang.Money(G.Find<Costs>().Tonight)}";

        static IEnumerator Walk()
        {
            var text = Settings.Text; // oyuncunun ayarı
            void Back() => Settings.Text = text;
            EditorApplication.quitting += Back;
            Settings.Text = TextSize.Normal;
            TextFit.Forget();
            HelpGallery.Devices();

            GameRunner.I.StartNew(); yield return 40;
            for (var e = All("map"); e.MoveNext();) yield return e.Current;
            Click(Root.Q(className: "map-buy")); yield return 2;
            IntroStage.I.End(); yield return 20;
            G.Core.seed = 7;

            // ---------- ilk gece ----------
            var d = Catalog.Get("hilo").NewData(); d.x = d.z = 0;
            World.I.Add(d); yield return 5;
            G.Find<Staff>().FillTables(); yield return 60;
            Check(Said == $"Costs tonight: {Lang.Money(G.Find<Costs>().Tonight)}", $"kısa gider: {Said}");
            Check(G.Find<FirstNight>().Guiding && Line.StartsWith("Rent $110 + wages "), $"ilk gece: {Line}");
            for (var e = All("first"); e.MoveNext();) yield return e.Current;
            G.Find<FirstNight>().Again(false);

            // ---------- yardım ----------
            for (var e = HelpGallery.Slide(); e.MoveNext();) yield return e.Current;
            for (var e = HelpGallery.Remove(); e.MoveNext();) yield return e.Current;
            Click(HelpGallery.Help); yield return 8;
            Check(Hud.I.HelpOpen, "yardım açılmadı");
            for (var e = All("help"); e.MoveNext();) yield return e.Current;
            Click(HelpGallery.Help); yield return 5;

            // ---------- baskın uyarısı ----------
            int night = G.Night;
            G.Core.night = PoliceNumbers.SafeNights + 1; // ilk gecelerde baskın yok
            G.Set(Stat.Cash, 5000, "Test"); G.Set(Stat.Heat, 72, "Test"); yield return 15;
            Check(Line.StartsWith("Raid risk 8% tonight. Costs $"), $"baskın uyarısı: {Line}");
            for (var e = All("raid"); e.MoveNext();) yield return e.Current;
            string keep = Lang.Money(G.Find<Costs>().SafeCash); // ısı da yüksek kasa da az: ikisi birlikte (#1139)
            G.Set(Stat.Cash, 450, "Test"); yield return 15;
            Check(Line == $"Raid risk 8%. Low cash: keep {keep} for winners", $"ısı ve az kasa: {Line}");
            for (var e = All("raid_low"); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Cash, 390, "Test"); yield return 15;
            Check(Line == $"Raid risk 8%. Low cash: bribe $400, winners {keep}", $"kaçış parası yok: {Line}");
            for (var e = All("trapped"); e.MoveNext();) yield return e.Current;
            var gauge = Root.Q("gauge Heat");
            using (var over = PointerEnterEvent.GetPooled()) { over.target = gauge; gauge.SendEvent(over); }
            yield return 5;
            Check(Root.Q<Label>(className: "he-tip-text").text.Contains("Raid risk tonight: 8%"), "ısı ipucunda şans yok");
            for (var e = All("heat_tip"); e.MoveNext();) yield return e.Current;
            using (var leave = PointerLeaveEvent.GetPooled()) { leave.target = gauge; gauge.SendEvent(leave); }
            G.Core.night = night; G.Set(Stat.Heat, 0, "Test"); G.Set(Stat.Cash, 300, "Test"); yield return 15;
            Check(Line.StartsWith($"Low cash: $300, keep {keep} for winners. Costs $"), $"az kasa: {Line}");
            for (var e = All("win"); e.MoveNext();) yield return e.Current;

            // ---------- boş kasa: önce sorar, sonra açar ----------
            G.Set(Stat.Cash, 0, "Test"); yield return 15;
            Check(Line == NoCash, $"boş kasa: {Line}");
            for (var e = All("empty"); e.MoveNext();) yield return e.Current;
            Click(Door); yield return 5;
            Check(G.Phase == Phase.Day && Line == NoCash + ". Click again", $"ilk tık: {G.Phase}, {Line}");
            for (var e = All("asked"); e.MoveNext();) yield return e.Current;
            Click(Door); yield return 5;
            Check(G.Phase == Phase.Night, "ikinci tık açmadı: " + G.WhyClosed());
            G.Set(Stat.Heat, 0, "Test"); G.Set(Stat.Cash, 5000, "Test");
            G.SkipNight(); yield return 10;

            // ---------- kapalı kapı: en uzun eski yazı ----------
            G.NextDay(); yield return 20;
            Put("jukebox"); yield return 5;
            G.Set(Stat.Cash, -10, "Test"); yield return 30;
            TycoonHud.I.CloseWindow(); yield return 15;
            for (var e = All("shut"); e.MoveNext();) yield return e.Current;
            G.Set(Stat.Cash, 5000, "Test"); yield return 5;

            // ---------- borç taksidi (#1139) ----------
            var debt = G.Find<Debt>();
            Check(debt.Borrow(Lender.Shark, 1000), "borç alınamadı: " + debt.WhyNot(Lender.Shark, 1000)); yield return 15;
            Check(Door.tooltip.Contains(" + loan $260 = ") && Said == $"Costs tonight: {Lang.Money(G.Find<Costs>().Tonight)}", $"taksit: {Said}, {Door.tooltip}");
            for (var e = All("loan"); e.MoveNext();) yield return e.Current;
            debt.PayOff(Lender.Shark); yield return 5;

            // ---------- 2. mekân, beş masa, $2,000 kasa (#1139) ----------
            G.Set(Stat.Cash, 200000, "Test");
            Check(G.Find<Moving>().Jump(2) == null, "kulübe geçilemedi"); yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            foreach (string type in new[] { "hilo", "barbut", "blackjack", "poker", "fortune" }) { Put(type); G.Find<Staff>().ForceHire(Role.Dealer); yield return 2; }
            G.Find<Staff>().FillTables(); yield return 20;
            G.Set(Stat.Trust, 50, "Test"); G.Set(Stat.Heat, 0, "Test"); G.Set(Stat.Cash, 2000, "Test"); yield return 40;
            Debug.Log($"KAPI kulüp: en büyük kazanç {Lang.Money(G.Find<Costs>().BiggestWin)}, sınır {Lang.Money(G.Find<Costs>().SafeCash)}: {Line}");
            Check(G.Find<Costs>().BiggestWin <= 2000 && Line.StartsWith("Low cash: $2,000, keep $"), $"kulüpte $2,000: {Line}");
            for (var e = All("club_low"); e.MoveNext();) yield return e.Current;

            // ---------- dolu kumarhane: en uzun satır ----------
            Check(G.Find<Moving>().Jump(3) == null, "kumarhaneye geçilemedi"); yield return 2;
            if (IntroStage.I) IntroStage.I.End();
            G.Find<FirstNight>().Again(false);
            CasinoVenue.Furnish(G);
            G.Find<Wear>().SetFund(2); // dökümde "other" de yazsın
            G.Set(Stat.Cash, 150000, "Test"); G.Set(Stat.Heat, 0, "Test"); yield return 200;
            string said = Line;
            Debug.Log("KAPI kumarhane: " + said);
            Check(said.StartsWith("Rent $") && said.Contains(" + other $"), $"kumarhane: {said}");
            G.Find<CityNights>().Data.hotel = CityNights.Shuttle; yield return 60;
            Check(Line.EndsWith(" and the shuttle's fares"), $"servis: {Line}");
            for (var e = All("casino"); e.MoveNext();) yield return e.Current;
            G.Find<CityNights>().Data.hotel = CityNights.Deal; yield return 60;
            Check(Line.EndsWith(" and the hotel's share"), $"otelin payı: {Line}");
            for (var e = All("hotel"); e.MoveNext();) yield return e.Current;
            keep = Lang.Money(G.Find<Costs>().SafeCash);
            Debug.Log($"KAPI kumarhane sınırı: {keep}, en büyük kazanç {Lang.Money(G.Find<Costs>().BiggestWin)}");
            G.Set(Stat.Cash, G.Find<Costs>().SafeCash - 1, "Test"); yield return 60;
            Check(Line.StartsWith("Low cash: $") && Line.Contains($", keep {keep} for winners. Costs $"), $"kumarhanede az kasa: {Line}");
            for (var e = All("casino_low"); e.MoveNext();) yield return e.Current;
            int poor = Mathf.Min(8932, G.Find<Costs>().SafeCash - 1);
            G.Set(Stat.Cash, poor, "Test"); G.Set(Stat.Heat, 87, "Test"); G.Core.night = 46; yield return 60;
            Check(Line == $"Raid risk 18%. Low cash: bribe $20,250, winners {keep}", $"kumarhanede kaçış parası yok: {Line}");
            for (var e = All("casino_trapped"); e.MoveNext();) yield return e.Current;
            for (var e = Unpaid(); e.MoveNext();) yield return e.Current;
            Back(); EditorApplication.quitting -= Back;
        }

        /// Kasası boş gibi davranan dolu kumarhanede gece: ilk ödenemeyen kazançta bildirim çıkar, ötekilerde çıkmaz (#1139).
        static IEnumerator Unpaid()
        {
            G.Set(Stat.Cash, 90000, "Test"); G.Set(Stat.Heat, 0, "Test"); yield return 5;
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            var sim = G.Find<NightShift>().Sim;
            sim.Till = () => 0;
            int told = 0, first = 0; bool was = false;
            float last = Time.realtimeSinceStartup + 60;
            Hud.I.SetSpeed(3);
            while (G.Phase == Phase.Night && Time.realtimeSinceStartup < last && (sim.Unpaid < 6 || was))
            {
                bool now = Hud.I.ToastBox != Rect.zero && Root.Query<Label>().ToList().Exists(l => l.text.StartsWith("No cash for a "));
                if (now && !was)
                {
                    told++;
                    if (told == 1) { first = sim.Unpaid; yield return 12; TextFit.Look(Root, "unpaid"); Shot("door_unpaid"); }
                }
                was = now;
                yield return 1;
            }
            Hud.I.SetSpeed(1);
            Debug.Log($"KAPI ödenemeyen kazanç: {sim.Unpaid}, bildirim: {told}, ilk bildirimde {first}");
            Check(sim.Unpaid >= 2 && told == 1, $"{sim.Unpaid} ödenemeyen kazançta {told} bildirim");
        }

        static void Put(string type) { if (GuideView.FreeSpot(World.I, Catalog.Get(type).NewData()) is { } d) World.I.Add(d); else Problems.Add(type + " konamadı"); }

        /// İki ekran ve iki yazı boyu.
        static IEnumerator All(string name)
        {
            foreach (var (w, h) in new[] { (1280, 720), (1920, 1080) })
                foreach (var size in new[] { TextSize.Normal, TextSize.Large })
                {
                    Size(w, h); Settings.Text = size; yield return 20;
                    See($"{name}_{h}_{size.ToString().ToLowerInvariant()}");
                }
            Size(1280, 720); Settings.Text = TextSize.Normal; yield return 12;
        }

        /// Resim, sığmayan yazılar ve düğmenin çevresine değip değmediği.
        static void See(string name)
        {
            TextFit.Look(Root, name);
            Shot("door_" + name);
            if (Door.resolvedStyle.display == DisplayStyle.None || Hud.I.HelpOpen || G.Phase != Phase.Day) return;
            var at = Door.worldBound;
            Debug.Log($"KAPI {name}: {at} {Line}");
            if (GuideView.I && Root.Q(className: "fn-say") is { } say && say.resolvedStyle.display == DisplayStyle.Flex) Debug.Log($"KAPI {name}: rehber {say.worldBound}, sağ kutu {Root.Q(className: "br").worldBound}");
            foreach (var other in new[] { "bl", "br", "drawer", "side" }.Select(c => Root.Q(className: c)))
                if (other != null && other.resolvedStyle.display == DisplayStyle.Flex && other.worldBound.Overlaps(at)) Problems.Add($"{name}: kapı düğmesi [{string.Join(" ", other.GetClasses())}] ile üst üste {at} {other.worldBound}");
        }
    }
}
