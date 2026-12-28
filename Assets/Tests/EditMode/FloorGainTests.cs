using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Salondaki para yazıları: küçük tutar hiç çıkmaz, büyük tutar koyu kenarlıkla okunur (#897).
    public class FloorGainTests
    {
        [TestCase(0f, null)]
        [TestCase(60f, null)]
        [TestCase(-120f, null)]
        [TestCase(249f, null)]
        [TestCase(-249f, null)]
        [TestCase(250f, "up")]
        [TestCase(640f, "up")]
        [TestCase(-250f, "down")]
        [TestCase(-1280f, "down")]
        public void Yalniz_buyuk_tutar_yazilir(float gain, string look) => Assert.AreEqual(look, FloorSigns.GainLook(gain));

        static string Sheet => System.IO.File.ReadAllText("Assets/Resources/UI/Tycoon/FloorSigns.uss");
        static string Rule(string sheet, string selector) => Regex.Match(sheet, Regex.Escape(selector) + @"\s*\{([^}]*)\}").Groups[1].Value;
        static Color ColourOf(string rule) { Assert.IsTrue(ColorUtility.TryParseHtmlString(Regex.Match(rule, @"(?<![-\w])color:\s*(#\w+)").Groups[1].Value, out var c), rule); return c; }

        [Test]
        public void Buyuk_tutarin_koyu_kenarligi_ve_zemini_var()
        {
            string rule = Rule(Sheet, ".gain.he-gain");
            StringAssert.Contains("-unity-text-outline-width", rule);
            StringAssert.Contains("-unity-text-outline-color: #101A24", rule);
            StringAssert.Contains("background-color", rule);
        }

        [TestCase("up")]
        [TestCase("down")]
        public void Yazi_koyu_zeminde_okunur(string look)
        {
            static float Lin(float c) => c <= .03928f ? c / 12.92f : Mathf.Pow((c + .055f) / 1.055f, 2.4f);
            static float Lum(Color c) => .2126f * Lin(c.r) + .7152f * Lin(c.g) + .0722f * Lin(c.b);
            ColorUtility.TryParseHtmlString("#101A24", out var dark);
            Assert.That((Lum(ColourOf(Rule(Sheet, ".gain.he-gain." + look))) + .05f) / (Lum(dark) + .05f), Is.GreaterThan(4.5f));
        }

        [Test]
        public void Eski_modlarin_yazisi_degismedi()
        {
            string old = Rule(System.IO.File.ReadAllText("Assets/Resources/UI/Hud.uss"), ".gain");
            StringAssert.Contains("font-size: 21px", old); StringAssert.Contains("-unity-text-outline-width: 0.9px", old);
            StringAssert.DoesNotContain("background-color", old);
        }
    }
}
