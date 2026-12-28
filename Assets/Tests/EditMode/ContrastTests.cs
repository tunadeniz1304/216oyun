using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Küçük yazılar zemininde okunur, sık basılan yerler 1280x720'de küçülmez (#537). Ekranın kendisini Casino > Kontrast Galerisi ölçer.
    public class ContrastTests
    {
        const float Least = 4.5f;
        const string Panel = "Tycoon/Core.uss|.panel", Paper = "Tycoon/Report.uss|.rp", Choice = "Tycoon/Core.uss|.btn", Card = "Hud.uss|.he-tray .card.fx", Item = "Hud.uss|.side.he-item", Slot = "Tycoon/SaveUI.uss|.sv-slot";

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
        [TestCase("Tycoon/Career.uss|.btn.cr-tab.on", "Tycoon/Career.uss|.btn.cr-tab.on")]
        [TestCase(Item + " .opt.on", Item + " .opt.on")]
        [TestCase(Item + " .opt", Item + " .opt")]
        [TestCase(Item + " .side-scroll .btn.on", Item + " .side-scroll .btn.on")]
        [TestCase(Item + " .side-scroll .btn", Item + " .side-scroll .btn")]
        [TestCase(Item + " .group", Item + " .side-scroll")]
        [TestCase("Hud.uss|.look-title", "Hud.uss|.look-head")]
        [TestCase("Hud.uss|.help.wide > .side-head > .side-title", "Hud.uss|.help.wide > .side-head")]
        [TestCase("Hud.uss|.help.wide .help-key", "Hud.uss|.help.wide")]
        [TestCase("Hud.uss|.help.wide .help-text", "Hud.uss|.help.wide")]
        [TestCase("Tycoon/Staff.uss|.staff-role", Panel)]
        [TestCase("Tycoon/Staff.uss|.staff-doing", "Tycoon/Staff.uss|.staff-doing")]
        [TestCase("Tycoon/Staff.uss|.staff-warning", Panel)]
        [TestCase("Tycoon/Staff.uss|.staff-role-btn.on .staff-role-why", "Tycoon/Staff.uss|.staff-role-btn.on")]
        [TestCase("Tycoon/Rooms.uss|.rooms-about", "Tycoon/Rooms.uss|.rooms-card")]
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

        /// Arayüz 1080p'ye göre çizilir, 720p'de üçte ikisine iner.
        [TestCase("Hud.uss|.x", "width")]
        [TestCase("Hud.uss|.x", "height")]
        [TestCase("Tycoon/Staff.uss|.btn.staff-btn.small", "height")]
        public void Small_buttons_are_at_least_24_pixels_at_720p(string rule, string what) =>
            Assert.GreaterOrEqual(float.Parse(Value(rule, what).Replace("px", ""), CultureInfo.InvariantCulture) * 2 / 3, 24);

        /// Yeni arayüzün renkleri (#816): düz değer yerine Tokens.uss'teki ad yazsa da ölçülür.
        [TestCase("ivory", "baize")] [TestCase("ivory-soft", "baize")] [TestCase("alarm", "baize")] [TestCase("ivory", "baize-light")]
        [TestCase("ivory", "oxblood")] [TestCase("ivory", "oxblood-light")] [TestCase("ivory-soft", "oxblood")]
        [TestCase("ink", "ivory")] [TestCase("ink-alarm", "ivory")]
        public void Token_pairs_are_readable(string text, string back)
        {
            float a = Light(Token(text)), b = Light(Token(back));
            Assert.GreaterOrEqual((Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f), Least);
        }

        /// Kenar çizgisi yazı değildir, 3:1 yeter. Mekâna göre yalnız o değişir.
        [Test] public void Only_the_thin_edge_changes_with_the_venue()
        {
            var edges = new[] { Token("edge"), Value("Tycoon/Tokens.uss|.venue-club", "--edge"), Value("Tycoon/Tokens.uss|.venue-casino", "--edge") };
            CollectionAssert.AllItemsAreUnique(edges);
            foreach (var edge in edges) Assert.GreaterOrEqual((Light(edge) + .05f) / (Light(Token("baize")) + .05f), 3, edge);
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

        /// Tokens.uss'teki renk adlarının yerine değerini koyar.
        public static string WithTokens(string sheet) => Regex.Replace(sheet, @"var\(--([\w-]+)\)", m => Token(m.Groups[1].Value));

        static string Token(string name) => Value("Tycoon/Tokens.uss|:root", "--" + name);
        static string Sheet(string file) => Regex.Replace(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", file)), @"/\*.*?\*/", "", RegexOptions.Singleline);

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
