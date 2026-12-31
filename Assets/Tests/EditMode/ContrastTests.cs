using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;

namespace Casino.Tests
{
    /// Küçük yazılar zemininde okunur, sık basılan yerler 1280x720'de küçülmez (#537). Ekranın kendisini Casino > Kontrast Galerisi ölçer.
    public class ContrastTests
    {
        const float Least = 4.5f;
        const string Panel = "Tycoon/Core.uss|.panel", Paper = "Tycoon/Report.uss|.rp", Choice = "Tycoon/Core.uss|.btn", Card = "Hud.uss|.he-tray .card.fx", Item = "Hud.uss|.side.he-sheet", Slot = "Tycoon/SaveUI.uss|.sv-slot";

        [TestCase("Tycoon/FirstNight.uss|.btn.fn-later", "Tycoon/FirstNight.uss|.btn.fn-later")]
        [TestCase(Card + " .card-name", Card)]
        [TestCase("Hud.uss|.he-tray .card-fx", Card)]
        [TestCase("Hud.uss|.he-tray .card-unit", Card + ".on")]
        [TestCase(Card + " .card-price", Card + " .card-price")]
        [TestCase(Card + ".shut .card-price", Card + ".shut .card-price")]
        [TestCase(Card + ".poor .card-price", Card + ".poor .card-price")]
        [TestCase("Hud.uss|.he-peek .card-tip-text", "Hud.uss|.card-tip.he-peek")]
        [TestCase("Tycoon/Report.uss|.rp-day-no", Paper)]
        [TestCase("Tycoon/Report.uss|.rp-part", Paper)]
        [TestCase("Tycoon/Report.uss|.rp-who", Paper)]
        [TestCase("Tycoon/Report.uss|.rp-week-name", Paper)]
        [TestCase("Tycoon/Events.uss|.ev-who", Panel)]
        [TestCase("Tycoon/Events.uss|.ev-title", Panel)]
        [TestCase("Tycoon/Events.uss|.ev-key", Choice)]
        [TestCase("Tycoon/Events.uss|.btn.ev-choice.off", "Tycoon/Events.uss|.btn.ev-choice.off")]
        [TestCase("Tycoon/Core.uss|.btn.on", "Tycoon/Core.uss|.btn.on")]
        [TestCase("Tycoon/Core.uss|.he-window > .side-head > .side-title", "Tycoon/Core.uss|.he-window > .side-head")]
        [TestCase("Tycoon/Core.uss|.he-window > .side-head .btn.vs-tab .hint-text", "Tycoon/Core.uss|.he-window > .side-head .btn.vs-tab")]
        [TestCase("Tycoon/Core.uss|.he-window > .side-head .btn.vs-tab.on .hint-text", "Tycoon/Core.uss|.he-window > .side-head .btn.vs-tab.on")]
        // kalan ekranlar (#907)
        [TestCase("Tycoon/Core.uss|.he-box > .side-head > .side-title", "Tycoon/Core.uss|.he-box > .side-head")]
        [TestCase("Tycoon/Core.uss|.he-menus .menu", "Tycoon/Core.uss|.he-menus .menu")]
        [TestCase("Tycoon/Core.uss|.he-menus .menu.main", "Tycoon/Core.uss|.he-menus .menu.main")]
        [TestCase("Tycoon/Core.uss|.he-menus .menu.main", "Tycoon/Core.uss|.he-menus .menu.main:hover")]
        [TestCase("Tycoon/Core.uss|.he-problem", Slot)]
        [TestCase("Tycoon/SaveUI.uss|.he-menus .menu.sv-del", "Tycoon/Core.uss|.he-menus .menu")]
        [TestCase("Tycoon/SaveUI.uss|.sv-head", Slot)]
        [TestCase("Tycoon/SaveUI.uss|.sv-time", Slot)]
        [TestCase("Tycoon/SaveUI.uss|.sv-body", Panel)]
        [TestCase("Tycoon/SaveUI.uss|.btn.sv-confirm.danger", Choice)]
        [TestCase("Tycoon/SaveUI.uss|.sv-picker-time", "Tycoon/SaveUI.uss|.sv-picker-row")]
        [TestCase("Tycoon/SaveUI.uss|.sv-picker-warn", "Tycoon/SaveUI.uss|.sv-picker-row")]
        [TestCase("Tycoon/SaveUI.uss|.sv-level-say", "Tycoon/SaveUI.uss|.sv-level")]
        [TestCase("Tycoon/Pause.uss|.ps-title", "Tycoon/Pause.uss|.ps-box")]
        [TestCase("Tycoon/Pause.uss|.ps-note", "Tycoon/Pause.uss|.ps-box")]
        [TestCase("Tycoon/Pause.uss|.ps-choice.on .hint-text", "Tycoon/Core.uss|.btn.on")]
        [TestCase("Tycoon/Pause.uss|.ps-choice .hint-text", Choice)]
        [TestCase("Tycoon/Core.uss|.tab", "Tycoon/Pause.uss|.ps-tabs .tab")]
        [TestCase("Tycoon/Core.uss|.tab.on", "Tycoon/Pause.uss|.ps-tabs .tab.on")]
        [TestCase("Tycoon/Career.uss|.btn.cr-tab.on", "Tycoon/Career.uss|.btn.cr-tab.on")]
        [TestCase(Item + " .opt.on", Item + " .opt.on")]
        [TestCase(Item + " .opt", Item + " .opt")]
        [TestCase(Item + " .side-scroll .btn.on", Item + " .side-scroll .btn.on")]
        [TestCase(Item + " .side-scroll .btn", Item + " .side-scroll .btn")]
        [TestCase(Item + " .group", "Hud.uss|.side.he-item .side-scroll")]
        [TestCase("Hud.uss|.look-title", "Hud.uss|.look-head")]
        [TestCase("Hud.uss|.help.wide > .side-head > .side-title", "Hud.uss|.help.wide > .side-head")]
        [TestCase("Hud.uss|.help.wide .help-key", "Hud.uss|.help.wide")]
        [TestCase("Hud.uss|.help.wide .help-text", "Hud.uss|.help.wide")]
        [TestCase("Tycoon/Staff.uss|.staff-role", Panel)]
        [TestCase("Tycoon/Staff.uss|.staff-doing", "Tycoon/Staff.uss|.staff-doing")]
        [TestCase("Tycoon/Staff.uss|.staff-warning", Panel)]
        [TestCase("Tycoon/Staff.uss|.staff-role-btn.on .staff-role-why", "Tycoon/Staff.uss|.staff-role-btn.on")]
        [TestCase("Tycoon/Rooms.uss|.rooms-about", "Tycoon/Rooms.uss|.rooms-card")]
        [TestCase("Tycoon/Rooms.uss|.rooms-link:hover", "Tycoon/Rooms.uss|.rooms-wider")]
        [TestCase("Tycoon/Rooms.uss|.rooms-link:hover", "Tycoon/Rooms.uss|.rooms-card:hover")]
        [TestCase("Tycoon/Rooms.uss|.rooms-step-name", "Tycoon/Rooms.uss|.rooms-step")]
        [TestCase("Tycoon/Rooms.uss|.rooms-why", "Tycoon/Rooms.uss|.rooms-step")]
        [TestCase("Tycoon/Debt.uss|.loan-rule", Panel)]
        [TestCase("Tycoon/Rivals.uss|.rank-note", Panel)]
        [TestCase("Tycoon/CityMap.uss|.map-say", Panel)]
        [TestCase("Tycoon/CityMap.uss|.locked .map-state", "Tycoon/CityMap.uss|.map-tag.locked")]
        [TestCase("Tycoon/Moving.uss|.move-note", Panel)]
        [TestCase("Tycoon/VenueStats.uss|.vs-from", "Tycoon/VenueStats.uss|.vs-value")]
        [TestCase("Tycoon/VenueStats.uss|.btn.vs-buy", "Tycoon/VenueStats.uss|.btn.vs-buy")]
        [TestCase("Tycoon/VenueStats.uss|.btn.vs-buy", "Tycoon/VenueStats.uss|.btn.vs-buy.ask")]
        [TestCase("Tycoon/VenueStats.uss|.btn.vs-buy", "Tycoon/VenueStats.uss|.btn.vs-buy.off")]
        [TestCase("Tycoon/Goals.uss|.btn.goals-buy", "Tycoon/Goals.uss|.btn.goals-buy")]
        [TestCase("Tycoon/Goals.uss|.btn.goals-buy", "Tycoon/Goals.uss|.btn.goals-buy.off")]
        public void Text_stands_out_from_its_background(string text, string back)
        {
            float a = Light(Value(text, "color")), b = Light(Value(back, "background-color"));
            Assert.GreaterOrEqual((Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f), Least);
        }

        [TestCase("Tycoon/FirstNight.uss|.btn.fn-later")]
        [TestCase("Hud.uss|.card.fx.shut")]
        [TestCase("Hud.uss|.he-tray .card.poor")]
        [TestCase("Tycoon/Events.uss|.btn.ev-choice.off")]
        [TestCase("Tycoon/VenueStats.uss|.btn.vs-buy.off")]
        [TestCase("Tycoon/Goals.uss|.btn.goals-buy.off")]
        public void Closed_things_do_not_fade_their_text(string rule) => Assert.AreEqual("1", Value(rule, "opacity"));

        /// Arayüz 1080p'ye göre çizilir, 720p'de üçte ikisine iner: basılan yer orada en az 32 piksel (#1154).
        [TestCase("Tycoon/Core.uss|.btn")] [TestCase("Tycoon/Core.uss|.tab")] [TestCase("Tycoon/Core.uss|.opt")] [TestCase("Tycoon/Core.uss|.step")] [TestCase("Tycoon/Core.uss|.menu")] [TestCase("Tycoon/Core.uss|.sw")] [TestCase("Tycoon/Core.uss|.x")]
        [TestCase("Hud.uss|.he-tools .btn")] [TestCase("Hud.uss|.side.he-sheet .btn")] [TestCase("Hud.uss|.side.he-sheet .opt")] [TestCase("Hud.uss|.side.he-sheet .step")] [TestCase("Hud.uss|.side.he-sheet .sw")] [TestCase("Hud.uss|.side.he-sheet .x")] [TestCase("Hud.uss|.look-head")] [TestCase("Hud.uss|.help.wide .x")]
        public void Buttons_are_at_least_32_pixels_at_720p(string rule) => Assert.GreaterOrEqual(Pixels(Value(rule, "min-height")) * 2 / 3, 32);

        /// Isı sıfırken de beş parçalı çubuk siyah çerçevesiyle görünür (#1158, #1304).
        [Test] public void The_empty_heat_bar_can_be_seen()
        {
            float bg = Light(Value("Tycoon/Core.uss|.he-heat-part", "background-color"));
            float border = Light(Value("Tycoon/Core.uss|.he-heat-part", "border-color"));
            Assert.GreaterOrEqual((Mathf.Max(bg, border) + .05f) / (Mathf.Min(bg, border) + .05f), 3f);
        }

        [TestCase("Tycoon/Core.uss|.he-top-btn")] [TestCase("Tycoon/Rooms.uss|.btn.rooms-swap")]
        public void Icon_buttons_are_at_least_32_pixels_at_720p(string rule)
        {
            Assert.GreaterOrEqual(Pixels(Value(rule, "width")) * 2 / 3, 32, rule + " width");
            Assert.GreaterOrEqual(Pixels(Value(rule, "height")) * 2 / 3, 32, rule + " height");
        }

        /// Staff Team kaydırma ve pencere tavanı (#1237).
        [Test] public void Staff_team_scrolls_without_fixed_cap()
        {
            Assert.AreEqual("95%", Value("Tycoon/Core.uss|.he-window", "max-height"));
            Assert.AreEqual("1", Value("Tycoon/Staff.uss|.staff-list", "flex-grow"));
            StringAssert.DoesNotContain("max-height", Rule("Tycoon/Staff.uss|.staff-list"));
            var panel = new StaffPanel();
            var g = Make.Day(new Staff(), panel);
            try
            {
                var root = panel.DrawForTest();
                var list = root.Q<ScrollView>("" );
                Assert.IsNotNull(list);
                Assert.IsTrue(list.ClassListContains("he-list"));
                Assert.IsNotNull(list.hierarchy.ElementAt(list.hierarchy.childCount - 1));
                Assert.IsTrue(list.hierarchy.ElementAt(list.hierarchy.childCount - 1).ClassListContains("he-more"));
            }
            finally { Game.Close(); }
        }

        /// Muhasebeci açıklama ve eğitim metni vergi defteri şansını söyler (#1237).
        [Test] public void Accountant_text_mentions_tax_books_chance()
        {
            string about = StaffTuning.About(Role.Accountant);
            StringAssert.Contains("55%", about);
            StringAssert.Contains("90%", about);
            StringAssert.Contains("the fine doubles", about); StringAssert.Contains($"Heat +{PoliceNumbers.BooksHeat}", about); // #1235
            StringAssert.Contains("+9 points", StaffTuning.Gain(Role.Accountant));
        }

        /// Kâğıt ekranlarında portre saydam zeminle gelir (#1237).
        [Test] public void Paper_portraits_use_clear_background() => Assert.Less(Portraits.Paper.a, 0.01f);

        /// Harita kartı alçak ekranda taşmaz, içi kayar (#1158).
        [Test] public void The_map_card_stays_on_the_screen() => Assert.AreEqual("96%", Value("Tycoon/CityMap.uss|.map-card", "max-height"));

        /// Yanda eşya paneli açıkken hedef damgaları en az 32x32 piksel kalır ve gala bölümü liste dışında sabitlenir (#1281).
        [Test] public void Slim_goal_stamps_stay_at_least_32px_and_gala_has_fixed_section()
        {
            Assert.GreaterOrEqual(Pixels(Value("Tycoon/Goals.uss|.slim .goals-stamp", "width")), 32);
            Assert.GreaterOrEqual(Pixels(Value("Tycoon/Goals.uss|.slim .goals-stamp", "height")), 32);
            StringAssert.Contains("border-top-width", Rule("Tycoon/Goals.uss|.goals-gala-section"));
        }

        /// Hiçbir ekran kendi düğmesini ortak en az boyun altına indiremez. Deneme menüsünü oyuncu görmez.
        [Test] public void No_screen_makes_its_buttons_smaller()
        {
            foreach (var file in Directory.GetFiles(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon"), "*.uss"))
                foreach (Match m in Regex.Matches(Sheet("Tycoon/" + Path.GetFileName(file)), @"([^{}]+)\{([^}]*)\}"))
                {
                    if (!Regex.IsMatch(m.Groups[1].Value, @"\.(btn|opt|tab|step|menu|x|sw)\b[^\s]*\s*(,|$)") || m.Groups[1].Value.Contains(".he-dev")) continue;
                    var least = Regex.Match(m.Groups[2].Value, @"(?:min|max)-height:\s*([\d.]+)px");
                    if (least.Success) Assert.GreaterOrEqual(Pixels(least.Groups[1].Value) * 2 / 3, 32, Path.GetFileName(file) + m.Groups[1].Value);
                }
        }

        /// Paletin yazı ve zemin çiftleri (#816, #1154, #1304): düz değer yerine Tokens.uss'teki ad yazsa da ölçülür.
        [Test, Combinatorial] public void Text_is_readable_on_every_surface([Values("text", "text-soft", "amber-deep", "good", "alarm")] string text, [Values("slate", "slate-deep", "slate-light", "card", "card-off")] string back) => Token_pairs_are_readable(text, back);
        [TestCase("white", "card-shut")] [TestCase("white", "ruby")] [TestCase("white", "ruby-light")] [TestCase("white", "ruby-deep")]
        [TestCase("white", "buy")] [TestCase("white", "buy-light")] [TestCase("white", "ask")] [TestCase("white", "ask-light")] [TestCase("white", "amber-deep")]
        [TestCase("text", "amber-soft")] [TestCase("amber-deep", "amber-soft")] [TestCase("good", "good-soft")] [TestCase("alarm", "alarm-soft")] [TestCase("good", "amber-soft")]
        [TestCase("ink", "amber")] [TestCase("ink", "amber-light")]
        public void Token_pairs_are_readable(string text, string back)
        {
            float a = Light(Token(text)), b = Light(Token(back));
            Assert.GreaterOrEqual((Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f), Least);
        }

        /// 1980'ler Gazete Baskısı & Mürekkep paleti (#1304): gazete kâğıdı, mürekkep siyahı, kırmızı mühür, koyu çuha yeşili.
        [Test] public void The_palette_is_newspaper_print_and_ink()
        {
            foreach (var (name, hex) in new[] { ("slate-deep", "#E5DFD3"), ("slate", "#F2EDE2"), ("card", "#F4F1EA"), ("text", "#121212"), ("text-soft", "#4A463F"), ("buy", "#1D4E3E"), ("ruby", "#B92B27") })
                Assert.AreEqual(hex, Token(name), name);
            Assert.AreEqual("0px", Token("radius"), "0px keskin köşeler");
            foreach (var file in Directory.GetFiles(Path.Combine(Application.dataPath, "Resources", "UI"), "*.uss", SearchOption.AllDirectories))
                Assert.IsFalse(Regex.IsMatch(File.ReadAllText(file), "#1D4637|--baize|--ivory|--oxblood|Sprites/Chip", RegexOptions.IgnoreCase), Path.GetFileName(file));
        }

        /// Kenar çizgisi yazı değildir, 3:1 yeter. Mekâna göre yalnız o değişir.
        [Test] public void Only_the_thin_edge_changes_with_the_venue()
        {
            var edges = new[] { Token("edge"), Value("Tycoon/Tokens.uss|.venue-club", "--edge"), Value("Tycoon/Tokens.uss|.venue-casino", "--edge") };
            CollectionAssert.AllItemsAreUnique(edges);
            foreach (var edge in edges)
            {
                float a = Light(edge), b = Light(Token("slate"));
                Assert.GreaterOrEqual((Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f), 3, edge);
            }
            StringAssert.DoesNotContain(".venue-", Sheet("Tycoon/Core.uss"));
        }

        /// Ad Tokens.uss'te ya da kullanıldığı dosyanın kendisinde tanımlıdır (KitFrames gibi).
        [Test] public void Every_token_that_is_used_exists()
        {
            string root = Path.Combine(Application.dataPath, "Resources", "UI"), tokens = Sheet("Tycoon/Tokens.uss");
            foreach (var file in Directory.GetFiles(root, "*.uss", SearchOption.AllDirectories))
            {
                string sheet = Sheet(Path.GetRelativePath(root, file));
                foreach (Match m in Regex.Matches(sheet, @"var\((--[\w-]+)"))
                    Assert.IsTrue(Regex.IsMatch(tokens + sheet, Regex.Escape(m.Groups[1].Value) + @"\s*:"), $"{Path.GetFileName(file)}: {m.Groups[1].Value} tanımsız");
            }
        }

        /// Basılan yerin (düğme, seçenek, sekme, satır) kenarı arduvaz, kart ve üstüne gelme zemininden 3:1 ayrılır (#1221).
        [TestCase("slate")] [TestCase("slate-deep")] [TestCase("card")] [TestCase("slate-light")]
        public void Controls_have_a_visible_edge(string back) => Boundary("line-strong", back);
        [TestCase("slate-light")] [TestCase("card")] [TestCase("slate")]
        public void The_hover_edge_is_visible(string back) => Boundary("card-over", back);

        /// Isı çubuğunun dolu parçaları boş raydan ve arduvazdan 3:1 ayrılır; durum yanındaki Calm/Safe/Warm/Hot yazısıyla da söylenir.
        [TestCase("heat-cool")] [TestCase("heat-warm")] [TestCase("heat-hot")] [TestCase("heat-alarm")]
        public void Heat_parts_stand_out_from_the_track(string fill) { Boundary(fill, "slate-line"); Boundary(fill, "slate"); }

        /// İlerleme çubuklarının dolgusu oyuk raydan (--slate-deep) 3:1 ayrılır.
        [TestCase("amber-deep")] [TestCase("buy")] [TestCase("ruby")]
        public void Meter_fills_stand_out_from_the_track(string fill) => Boundary(fill, "slate-deep");

        /// Tokens.uss'teki renk adlarının yerine değerini koyar.
        public static string WithTokens(string sheet) => Regex.Replace(sheet, @"var\(--([\w-]+)\)", m => Token(m.Groups[1].Value));

        static void Boundary(string fg, string bg)
        {
            float a = Light(fg.StartsWith("#") ? fg : Token(fg)), b = Light(Token(bg));
            Assert.GreaterOrEqual((Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f), 3f, fg + " / " + bg);
        }

        /// Basılan yerin en az boyu, 1080p birimi.
        public static float Press => Pixels(Token("press"));
        static float Pixels(string v) => float.Parse(v.Replace("px", ""), CultureInfo.InvariantCulture);

        static string Token(string name) => Value("Tycoon/Tokens.uss|:root", "--" + name);
        static string Sheet(string file) => Regex.Replace(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", file)), @"/\*.*?\*/", "", RegexOptions.Singleline);

        static string Rule(string rule)
        {
            var at = rule.Split('|');
            string sheet = Sheet(at[0]);
            foreach (Match m in Regex.Matches(sheet, @"([^{}]+)\{([^}]*)\}"))
                if (System.Array.IndexOf(System.Array.ConvertAll(m.Groups[1].Value.Split(','), n => n.Trim()), at[1]) >= 0)
                    return m.Groups[2].Value;
            Assert.Fail($"{rule} bulunamadı");
            return "";
        }

        static string Value(string rule, string what)
        {
            var at = rule.Split('|');
            string sheet = Sheet(at[0]);
            foreach (Match m in Regex.Matches(sheet, @"([^{}]+)\{([^}]*)\}"))
            {
                if (System.Array.IndexOf(System.Array.ConvertAll(m.Groups[1].Value.Split(','), n => n.Trim()), at[1]) < 0) continue;
                var v = Regex.Match(m.Groups[2].Value, $@"(?:^|;)\s*{what}:\s*([^;]+)");
                if (!v.Success) continue;
                var token = Regex.Match(v.Groups[1].Value.Trim(), @"^var\(--([\w-]+)\)$");
                return token.Success ? Token(token.Groups[1].Value) : v.Groups[1].Value.Trim();
            }
            Assert.Fail($"{rule} içinde {what} yok");
            return null;
        }

        static float Light(string hex)
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out var c), hex);
            static float Line(float v) => v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
            return .2126f * Line(c.r) + .7152f * Line(c.g) + .0722f * Line(c.b);
        }
    }
}
