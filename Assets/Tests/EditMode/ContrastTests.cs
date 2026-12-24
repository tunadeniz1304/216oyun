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
        const string Panel = "Hud.uss|.panel", Paper = "Tycoon/Report.uss|.rp", Choice = "Hud.uss|.btn", Shut = "Hud.uss|.card.fx.shut";

        [TestCase("Tycoon/FirstNight.uss|.btn.fn-later", "Tycoon/FirstNight.uss|.btn.fn-later")]
        [TestCase("Hud.uss|.card.fx.shut .card-name", Shut)]
        [TestCase("Hud.uss|.card-fx", Shut)]
        [TestCase("Hud.uss|.card-price", "Hud.uss|.card.fx.shut .card-price")]
        [TestCase("Tycoon/Report.uss|.rp-day-no", Paper)]
        [TestCase("Tycoon/Report.uss|.rp-part", Paper)]
        [TestCase("Tycoon/Report.uss|.rp-who", Paper)]
        [TestCase("Tycoon/Report.uss|.rp-week-name", Paper)]
        [TestCase("Tycoon/Events.uss|.ev-who", Panel)]
        [TestCase("Tycoon/Events.uss|.ev-title", Panel)]
        [TestCase("Tycoon/Events.uss|.ev-key", Choice)]
        [TestCase("Tycoon/Events.uss|.btn.ev-choice.off", "Tycoon/Events.uss|.btn.ev-choice.off")]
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

        static string Value(string rule, string what)
        {
            var at = rule.Split('|');
            string sheet = Regex.Replace(File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", at[0])), @"/\*.*?\*/", "", RegexOptions.Singleline);
            foreach (Match m in Regex.Matches(sheet, @"([^{}]+)\{([^}]*)\}"))
            {
                if (System.Array.IndexOf(System.Array.ConvertAll(m.Groups[1].Value.Split(','), n => n.Trim()), at[1]) < 0) continue;
                var v = Regex.Match(m.Groups[2].Value, $@"(?:^|;)\s*{what}:\s*([^;]+)");
                if (v.Success) return v.Groups[1].Value.Trim();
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
