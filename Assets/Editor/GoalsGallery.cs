using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using static Casino.EditorTools.PlayGallery;

namespace Casino.EditorTools
{
    /// Hedef panelini, kutlama kartını ve haritadaki kilidi oyunun içinde gezer; resimleri Builds/goals_*.png.
    /// Komut satırından -quit olmadan çalıştırılır.
    public static class GoalsGallery
    {
        [MenuItem("Casino/Hedef Galerisi")]
        public static void Run() => PlayGallery.Run("HEDEF", Walk);

        const int Quiet = 40;
        static Game G => Game.I;
        static World W => World.I;
        static Goals Goals => G.Find<Goals>();
        static Staff Staff => G.Find<Staff>();
        static VisualElement Panel => Root.Q("Goals");
        static VisualElement Card => Root.Q(className: "goal-card");
        static string Said => Card.Q<Label>(className: "goal-name").text;

        static IEnumerator Walk()
        {
            GameRunner.I.StartNew();
            yield return 5;
            Click(Root.Q(className: "map-buy"));
            yield return 5;
            Check(!Shown(Panel) || Panel.worldBound.width < 1 || VenueIntro.Playing, "panel haritada görünüyor");
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            yield return 200; // unvan uyarısı kaybolsun

            // ---------- ilk gün ve ilk gece ----------
            Look("1_first_day");
            Check(Texts(Panel).Contains("Nightclub") && Panel.Query(className: "goals-stamp").ToList().Any(s => s.tooltip == "Reputation 20 / 45") && Texts(Panel).Contains("Do your first renovation"), "panel: " + string.Join(", ", Texts(Panel)));
            Put("hilo", -1.6f, 1.2f);
            Staff.Assign(Staff.All[0], W.data.items.First(i => i.type == "hilo").id);
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Clock < 9 && G.Phase == Phase.Night) yield return 1;
            Look("2_night");
            foreach (var t in W.items.Values.Where(t => t.data.type == "hilo").Take(1).ToArray()) G.Click(t);
            foreach (var a in Crowd.I.all.Where(a => a.role == Role.Guest).Take(1).ToArray()) G.Click(a);
            yield return Quiet;
            Look("2_night_table");
            Check(Goals.Open.Count == 2 && !Goals.IsDone(VenueDefs.SecondTable), "ilk gecede hedef bitti");
            NextDay();
            yield return Quiet;

            // ---------- ilk tadilat: kart pencere kapanınca çıkar ----------
            G.Set(Stat.Cash, 2600, "Test");
            Click(MenuButton("Venue"));
            yield return 5;
            Click(Root.Query(className: "vs-buy").ToList()[0]); yield return 3; // ilk basış sorar
            Click(Root.Query(className: "vs-buy").ToList()[0]);
            yield return Quiet;
            Look("3_window");
            Check(Goals.IsDone(VenueDefs.FirstRenovation) && !GoalsView.I.Celebrating && !Shown(Card), "kart açık pencerenin üstünde");
            Check(Goals.HalfPrice && Root.Query(className: "vs-work").ToList().Any(row => row.tooltip.Contains("Was $400")), "sıradaki tadilat ucuzlamadı");
            Click(MenuButton("Venue"));
            for (var e = Party("Do your first renovation"); e.MoveNext();) yield return e.Current;
            Look("3_renovation");
            for (var e = Over(); e.MoveNext();) yield return e.Current;

            // ---------- eşya elindeyken ve seçiliyken: yalnız çubuk ----------
            float rep = G.Get(Stat.Reputation);
            BuildController.I.BeginPlace(Catalog.Get("hilo"));
            yield return Quiet;
            Look("4_buying");
            BuildController.I.Cancel();
            Put("hilo", 1.6f, -1.2f);
            Check(Mathf.Approximately(G.Get(Stat.Reputation), rep + 3), $"itibar {rep} → {G.Get(Stat.Reputation)}");
            BuildController.I.Select(W.items.Values.Last(t => t.data.type == "hilo"));
            for (var e = Party("Place a second game table"); e.MoveNext();) yield return e.Current;
            Look("4_second_table");
            Check(Panel.ClassListContains("slim"), "eşya seçiliyken panel küçülmedi");
            BuildController.I.Select(null);
            for (var e = Over(); e.MoveNext();) yield return e.Current;

            // ---------- çubuk yarı dolu, harita kilitli ----------
            G.Set(Stat.Reputation, 31, "Test");
            G.Set(Stat.Cash, 3450, "Test");
            for (var e = Both("5_half"); e.MoveNext();) yield return e.Current;
            Click(MenuButton("City map"));
            yield return 6;
            Click(Pin("Nightclub"));
            yield return Quiet;
            PlayGallery.Shot("goals_5_map_locked");
            Check(Root.Q(className: "map-buy") == null, "şart eksikken satılıyor");
            Click(Root.Q(className: "map-back"));
            yield return 6;

            // ---------- kasa eksiyken iki kutu alt alta ----------
            G.Set(Stat.Cash, -400, "Test");
            yield return Quiet;
            Click(Root.Q("window")?.Q(className: "x"));
            yield return 6;
            Look("5_short");
            G.Set(Stat.Cash, 3450, "Test");
            yield return 6;

            // ---------- şartlar tamam: gece ve gündüz ----------
            G.Set(Stat.Reputation, 47, "Test");
            G.Set(Stat.Cash, 6900, "Test");
            foreach (var t in W.items.Values.Where(t => t.data.type == "hilo")) if (Staff.DealerOf(t.data.id) == null) { Staff.Assign(Staff.ForceHire(Role.Dealer), t.data.id); break; }
            Check(G.OpenNight(), "gece açılmadı: " + G.WhyClosed());
            while (G.Clock < 6 && G.Phase == Phase.Night) yield return 1;
            G.Set(Stat.Reputation, 47, "Test");
            G.Set(Stat.Cash, 6900, "Test");
            for (var e = Both("6_ready_night"); e.MoveNext();) yield return e.Current;
            NextDay();
            G.Set(Stat.Reputation, 47, "Test");
            G.Set(Stat.Cash, 6900, "Test");
            for (var e = Both("6_ready"); e.MoveNext();) yield return e.Current;

            // ---------- panelden haritaya, haritadan kulübe ----------
            Click(Panel.Q(className: "goals-buy"));
            yield return 6;
            Check(G.Phase == Phase.Map, "düğme haritayı açmadı");
            yield return Quiet;
            PlayGallery.Shot("goals_7_map_open");
            Click(Root.Q(className: "map-buy"));
            yield return 5;
            Click(Root.Query(className: "old-pick").Last()); yield return 3; // sat (#1140)
            Click(Root.Q(className: "move-go")); // kim gelecek (MoveView)
            yield return 5;
            Check(G.Venue.tier == 2, "kulüp alınamadı");
            while (VenueIntro.Playing && IntroStage.I.Clock < 7) { Check(!GoalsView.I.Celebrating, "kart açılış sahnesinde çıktı"); yield return 1; }
            PlayGallery.Shot("goals_8_title");
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            yield return Quiet;
            Check(!GoalsView.I.Celebrating && Goals.Title == "Club Boss", "taşınınca unvan ya da kutlama yanlış");
            Look("8_club");
            for (var e = Over(); e.MoveNext();) yield return e.Current;
            Click(MenuButton("City map"));
            yield return 6;
            Click(Pin("Nightclub"));
            yield return Quiet;
            PlayGallery.Shot("goals_8_map_title");
            Check(!Texts(Root.Q(className: "map-card")).Contains("Club Boss"), "unvan haritada artık yazmaz (#895)");
            Click(Root.Q(className: "map-back"));
            yield return 6;

            // ---------- 5 baskınsız gece ----------
            for (int i = 0; i < 5; i++)
            {
                if (i == 3) { yield return Quiet; Look("9_three_nights"); }
                G.Set(Stat.Heat, 0, "Test");
                G.Set(Stat.Cash, 9000, "Test");
                G.SkipNight();
                Check(G.Phase == Phase.Report, "gece bitmedi");
                if (i < 4) G.NextDay();
                yield return 2;
            }
            yield return Quiet;
            PlayGallery.Shot("goals_9_report");
            Check(Goals.IsDone(VenueDefs.FiveQuietNights) && G.Report.solved.Contains("Goal: 5 nights in a row without a raid"), "5 gece sayılmadı");
            G.NextDay();
            for (var e = Party("5 nights in a row without a raid"); e.MoveNext();) yield return e.Current;
            Look("9_haydar");
            for (var e = Over(); e.MoveNext();) yield return e.Current;

            // ---------- kayıttan devam: bitenler yeniden kutlanmaz ----------
            GameRunner.I.ToMenu();
            yield return 5;
            Check(Root.Q(className: "goal-card") == null, "menüde kart katı kaldı");
            GameRunner.I.Continue();
            yield return Quiet;
            if (SaveUI.ModalOpen) { Click(Root.Q(className: "sv-summary").Q(className: "btn")); yield return 5; } // dönüş özeti ekranı kapatır
            Check(Goals.IsDone(VenueDefs.FiveQuietNights) && !GoalsView.I.Celebrating && !Goals.HalfPrice == (G.CountOf(Renovation.Counter) != 1), "kayıttan sonra hedefler değişti");

            // ---------- kumarhane, F1 ve hepsi bitti ----------
            Click(DevButton("Ready for the next venue"));
            Dev.Toggle();
            yield return 6;
            Check(G.Find<CityMap>().Open() && G.Find<CityMap>().Buy(VenueDefs.Of(3)), "kumarhane alınamadı");
            while (VenueIntro.Playing) { IntroStage.I.Skip(); yield return 1; }
            yield return Quiet;
            Check(!GoalsView.I.Celebrating && Goals.Title == "Casino Baron", "taşınınca unvan ya da kutlama yanlış");
            Look("10_casino");
            for (var e = Over(); e.MoveNext();) yield return e.Current;
            DevButton("Ready for the next venue");
            yield return 5;
            var row = Root.Q(className: "he-dev").Query(className: "he-row").ToList().First(r => r.Q<Label>(className: "he-name").text == VenueDefs.FirstRenovation);
            Root.Q(className: "he-dev").Q<ScrollView>().ScrollTo(row.parent.Children().Last());
            yield return 5;
            Root.Q(className: "he-dev").Q<ScrollView>().ScrollTo(row);
            yield return Quiet;
            PlayGallery.Shot("goals_10_f1");
            Dev.Toggle();
            Check(Goals.Reach(Goals.FirstWhale) && Goals.Reach(Goals.NumberOne) && !Goals.Reach(Goals.NumberOne), "son iki hedef bitmedi");
            for (var e = Party("Host your first whale"); e.MoveNext();) yield return e.Current;
            for (var e = Party("Be number one in the city"); e.MoveNext();) yield return e.Current;
            Look("11_king");
            for (var e = Over(); e.MoveNext();) yield return e.Current;

            // ---------- birinci olunca geç hedefler, gala ve borç kutusuyla kutlama kartı (#543) ----------
            Check(G.Find<LateGoals>().Active && Texts(Panel).Contains("NEXT GOAL"), "birinci olunca geç hedef açılmadı");
            G.Set(Stat.Cash, 90000, "Test");
            for (var e = Both("11_late"); e.MoveNext();) yield return e.Current;
            Check(!Panel.ClassListContains("brief") && Shown(Panel.Q(className: "goals-list")), "geç hedefle liste sığmadı, gizlendi");
            Check(Texts(Panel).Contains(G.Find<LateGoals>().GalaDeal()) && Texts(Panel).Contains(G.Find<LateGoals>().GalaPerks()), "galanın iki satırı yazmıyor: " + string.Join(", ", Texts(Panel)));
            Check(!Texts(Panel).Any(t => t.Contains("entry,")) && GalaTip.Contains(LateGoals.GalaAbout), "galanın sayıları ipucunda değil: " + GalaTip);
            Panel.Q<ScrollView>().ScrollTo(Panel.Q(className: "goals-gala").Children().Last()); yield return 5;
            Check(HoverStep.On(Panel.Q(className: "goals-gala")), "gala kutusuna fare değmedi"); yield return 10;
            Check(TycoonHud.I.ShownTip == GalaTip, "gala ipucu çıkmadı: " + TycoonHud.I.ShownTip);
            var tip = Root.Q(className: "he-tip").worldBound; var full = Root.worldBound;
            Check(tip.xMin >= full.xMin && tip.yMin >= full.yMin && tip.xMax <= full.xMax && tip.yMax <= full.yMax, "gala ipucu ekrandan taşıyor " + tip);
            PlayGallery.Shot("goals_11_gala_tip");
            Check(HoverStep.On(Root.Q(className: "open")), "kapıya fare değmedi"); yield return 10;
            PlayGallery.Shot("goals_11_door_tip"); HoverStep.Off();
            // ---------- gala önce sorar, boş salonda açılmaz; büyük gala (#650) ----------
            var late = G.Find<LateGoals>();
            Check(GalaTip.StartsWith($"Needs {LateGoalNumbers.GalaGames} working games"), "boş salonda gala açık: " + late.WhyNotGala());
            Click(GalaButton);
            yield return 6;
            Check(!late.GalaBooked && !late.GalaAsked() && G.Cash == 90000, "boş salonda gala soruldu ya da tutuldu");
            foreach (var x in new[] { -5f, 5 }) foreach (var z in new[] { -2.5f, 2.5f }) Put("hilo", x, z);
            var tables = W.items.Values.Where(t => t.data.type == "hilo").ToArray();
            var dealers = tables.Select(_ => Staff.ForceHire(Role.Dealer)).ToArray();
            for (int i = 0; i < tables.Length; i++) Staff.Assign(dealers[i], tables[i].data.id);
            G.Set(Stat.Cash, 90000, "Test");
            for (float t = Time.unscaledTime + 1.5f; Time.unscaledTime < t;) yield return 1; // tahmin saniyede bir yenilenir
            Check(late.WhyNotGala() == null && Texts(Panel).Contains(late.GalaDeal()) && GalaTip.StartsWith(late.GalaGuess()), $"beklenen kapı parası yazmıyor: {late.WhyNotGala()} {late.GalaDeal()} | {GalaTip}");
            Click(GalaButton);
            for (var e = Both("11_gala_ask"); e.MoveNext();) yield return e.Current;
            Check(!late.GalaBooked && G.Cash == 90000 && Texts(Panel).Contains("Sure? Host gala $30,000"), "ilk basış sormadı");
            Click(GalaButton);
            yield return 6;
            Check(late.GalaBooked && G.Cash == 60000, "ikinci basış tutmadı");
            Click(GalaButton); // aynı yerde şimdi Cancel var
            yield return 6;
            Check(!late.GalaBooked && G.Cash == 90000, "Cancel tek basışta geri vermedi");
            (late.Data.galas, late.Data.galaHalf) = (1, true);
            G.Set(Stat.Cash, 180000, "Test");
            int night = G.Night;
            G.Core.night = LateGoalNumbers.OpenNight; // en uzun sütun: 60. gece hedefi de var
            yield return 90;
            for (var e = Both("11_gala_grand"); e.MoveNext();) yield return e.Current;
            Check(!Panel.ClassListContains("brief") && Texts(Panel).Contains("Host grand gala ($75,000)") && Texts(Panel).Contains("Host gala ($15,000)"), "büyük gala ya da yarı fiyat görünmüyor: " + string.Join(", ", Texts(Panel)));
            Click(Panel.Query(className: "goals-buy").ToList().Last());
            yield return 20;
            Check(!late.GalaBooked && Texts(Panel).Contains("Sure? Host grand gala $75,000"), "büyük gala sormadı");
            PlayGallery.Shot("goals_11_grand_ask");
            Click(Panel.Query(className: "goals-buy").ToList().Last());
            yield return 6;
            Check(late.GalaBooked && late.Data.galaGrand && late.CancelGala() && !late.GalaBooked, "büyük gala tutulmadı ya da iptal olmadı");
            G.Core.night = night;
            (late.Data.galas, late.Data.galaHalf) = (0, false);
            foreach (var d in dealers) Staff.Fire(d);
            foreach (var t in tables) { BuildController.I.Select(t); BuildController.I.Delete(); BuildController.I.Delete(); } // ikinci basış satar
            G.Set(Stat.Cash, 90000, "Test");
            Check(G.Find<Debt>().Borrow(Lender.Bank, G.Find<Debt>().Offers(Lender.Bank)[0]), "borç alınamadı");
            G.Find<LateGoals>().ForceStep();
            for (var e = Party(LateGoals.GoalOf(0).text); e.MoveNext();) yield return e.Current;
            Look("11_late_card_debt");
            Check(Root.Query(className: "he-panel").ToList().Count(p => Shown(p)) >= (Hud.I.CardOpen || Settings.Text == TextSize.Large && Hud.I.SideOpen ? 1 : 2), "borç kutusu görünmüyor");
            for (var e = Over(); e.MoveNext();) yield return e.Current;

            // ---------- birinciden sonraki üç hedef ve kupaları ----------
            Look("12_more_goals");
            Check(Goals.Open.Select(x => x.key).SequenceEqual(new[] { Goals.StayFirst, Goals.ThreeWhales, Goals.EveryRoom }), "yeni hedefler görünmüyor: " + string.Join(", ", Goals.Open.Select(x => x.key)));
            Check(Texts(Panel).Contains("0 / 7") && Texts(Panel).Contains("1 / 3"), "sayaçlar: " + string.Join(", ", Texts(Panel)));
            Click(MenuButton("Rooms"));
            yield return 6;
            Click(DevButton("Add every room"));
            Dev.Toggle();
            yield return Quiet;
            PlayGallery.Shot("goals_12_rooms_window");
            Check(TycoonHud.I.WindowOpen && Goals.IsDone(Goals.EveryRoom) && !Shown(Card), "Rooms açıkken kart görünüyor ya da oda hedefi bitmedi");
            Click(MenuButton("Rooms"));
            for (var e = Party("Open all rooms and the hotel front"); e.MoveNext();) yield return e.Current;
            Look("12_rooms");
            for (int i = 0; i < 7; i++) Goals.FirstTonight(true);
            for (var e = Party("Stay first for 7 nights"); e.MoveNext();) yield return e.Current;
            Goals.HostWhale();
            Goals.HostWhale();
            for (var e = Party("Host 3 whales"); e.MoveNext();) yield return e.Current;
            for (var e = Over(); e.MoveNext();) yield return e.Current;
            foreach (var t in new[] { Trophies.Cup, Trophies.Whale, Trophies.Key }) Check(W.items.Values.Count(i => i.data.type == t) == 1, t + " asılmadı");
            var cup = W.items.Values.First(i => i.data.type == Trophies.Cup);
            BuildController.I.Select(cup);
            BuildController.I.Delete();
            BuildController.I.Select(cup);
            BuildController.I.Duplicate();
            yield return Quiet;
            Check(BuildController.I.mode == BuildController.Mode.Idle && W.items.Values.Count(i => i.data.type == Trophies.Cup) == 1, "kupa silindi ya da kopyalandı");
            PlayGallery.Shot("goals_12_trophy_panel");
            BuildController.I.Select(null);
            (IsoCamera.I.target, IsoCamera.I.size) = (cup.transform.position, 3);
            yield return 90;
            PlayGallery.Shot("goals_12_trophies");
            for (var e = Both("11_all_done"); e.MoveNext();) yield return e.Current;
            GameRunner.I.ToMenu();
            yield return 5;
            GameRunner.I.OpenFree();
            yield return 10;
            Check(Panel == null && Card == null, "Serbest Mod'da hedef paneli var");
            GameRunner.I.BackToHouseEdge();
            yield return 5;
        }

        // ---------- yardımcılar ----------
        static void NextDay()
        {
            if (G.Phase != Phase.Report) G.SkipNight();
            Check(G.Phase == Phase.Report, "gece bitmedi: " + G.Phase);
            G.NextDay();
        }

        /// Beklenen kutlama kartı ekrana gelip durana kadar.
        static IEnumerator Party(string text)
        {
            for (int i = 0; i < 3000 && !(GoalsView.I.Celebrating && Said == text); i++) yield return 1;
            Check(GoalsView.I.Celebrating && Said == text, $"kutlama kartı gelmedi: {text}, yazan {Said}");
            for (float t = Time.unscaledTime + .6f; Time.unscaledTime < t;) yield return 1;
        }
        static IEnumerator Over()
        {
            for (int i = 0; i < 3000 && GoalsView.I.Celebrating; i++) yield return 1;
            for (float t = Time.unscaledTime + .5f; Time.unscaledTime < t;) yield return 1;
        }

        /// Aynı ekran 1280×720 ve 1920×1080'de.
        static IEnumerator Both(string name)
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

        static string GalaTip => Panel.Q(className: "goals-gala")?.tooltip ?? "";
        static VisualElement GalaButton => Panel.Query(className: "goals-buy").ToList().First(b => b.Q<Label>().text.Contains("gala"));

        static DevMenu Dev => Object.FindAnyObjectByType<DevMenu>();
        static VisualElement DevButton(string text)
        {
            if (Root.Q(className: "he-dev") == null) Dev.Toggle();
            return Root.Q(className: "he-dev").Query(className: "he-dev-btn").ToList().Find(b => b.Q<Label>().text == text);
        }

        static void Put(string type, float x, float z)
        {
            var d = Catalog.Get(type).NewData();
            d.x = x;
            d.z = z;
            W.ClampToRoom(d);
            if (!W.CanPlace(d, out var why)) { Problems.Add($"{type} ({x}, {z}) konamadı: {why}"); return; }
            W.Add(d);
        }

        static List<string> Texts(VisualElement e) => e.Query<Label>().ToList().Select(l => l.text).ToList();
        static bool Shown(VisualElement e)
        {
            if (e == null || !(e.worldBound.width > 1) || e.resolvedStyle.visibility == Visibility.Hidden) return false;
            for (; e != null; e = e.parent) if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < .05f) return false;
            return true;
        }

        static readonly string[] others = { "stats", "corner", "side", "hint-in", "toast-in", "float", "open", "drawer", "he-menu", "he-panel", "he-window", "goal-card" };

        /// Resmi çeker; panel ve kart ekranın içinde mi, bir şeyin üstüne biniyor mu, yazıları kesiliyor mu?
        static void Look(string name)
        {
            PlayGallery.Shot("goals_" + name);
            bool aside = Hud.I.CardOpen || Settings.Text == TextSize.Large && Hud.I.SideOpen; // eşya kartı açıkken hedef kutusu pine iner (#830), büyük yazıda yan panel de onu çeker (#670)
            Check(Shown(Panel) || aside, $"{name}: panel görünmüyor");
            foreach (var e in new[] { Panel, Card })
            {
                if (!Shown(e)) continue;
                var b = e.worldBound;
                var screen = Root.worldBound;
                string who = e == Panel ? "panel" : "kart";
                if (b.xMin < screen.xMin || b.yMin < screen.yMin || b.xMax > screen.xMax || b.yMax > screen.yMax) Problems.Add($"{name}: {who} ekrandan taşıyor {b}");
                foreach (var cls in others)
                    foreach (var o in Root.Query(className: cls).ToList())
                    {
                        if (o == e || !Shown(o) || cls == "toast-in" && !o.parent.ClassListContains("show") || !o.worldBound.Overlaps(b)) continue;
                        if (cls == "he-window" && e == Panel) continue; // pencere perdenin önünde, panel arkasında
                        Problems.Add($"{name}: {who} ile {cls} üst üste {b} {o.worldBound}");
                    }
                foreach (var l in e.Query<Label>().ToList().Where(l => Shown(l) && l.GetFirstAncestorOfType<ScrollView>() == null)) // büyük yazıda liste kayar
                {
                    var box = l.contentRect;
                    bool wraps = l.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                    var need = l.MeasureTextSize(l.text, wraps ? box.width : 0, wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                    if (wraps ? need.y > box.height + 1 : need.x > box.width + 1) Problems.Add($"{name}: '{l.text}' kesiliyor");
                    if (l.worldBound.xMax > b.xMax || l.worldBound.yMax > b.yMax) Problems.Add($"{name}: '{l.text}' {who}dan taşıyor");
                }
            }
            Debug.Log($"HEDEF {name}: panel {Panel.worldBound}, kart {(Shown(Card) ? Card.worldBound.ToString() : "yok")}");
        }
    }
}
