using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Casino.Tests
{
    /// Yeni arayüzün 9 parçası (#817): hepsi yerinde, ayarları kilitli, uzayınca bozulmaz, yazısı okunur.
    public class UiKitTests
    {
        static readonly string[] Pieces = { "Capsule", "CapsuleHover", "Tray", "Card", "CardHover", "CardPressed", "Button", "ButtonHover", "ButtonPressed" };

        [Test] public void The_folder_holds_exactly_the_nine_pieces() =>
            CollectionAssert.AreEquivalent(Pieces, Directory.GetFiles(KitImport.Folder, "*.png").Select(Path.GetFileNameWithoutExtension));

        [TestCaseSource(nameof(Pieces))]
        public void Import_settings_are_locked(string piece)
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(KitImport.Folder + piece + ".png");
            int e = KitImport.EdgeOf(piece);
            Assert.GreaterOrEqual(e, 0, "kenar payı tanımsız");
            Assert.AreEqual(TextureImporterType.Sprite, imp.textureType);
            Assert.AreEqual(SpriteImportMode.Single, imp.spriteImportMode);
            Assert.AreEqual(new Vector4(e, e, e, e), imp.spriteBorder);
            Assert.AreEqual(100 * KitImport.Density, imp.spritePixelsPerUnit);
            Assert.IsFalse(imp.mipmapEnabled);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, imp.textureCompression);
            var s = Resources.Load<Sprite>("UI/Sprites/" + piece);
            Assert.IsNotNull(s, "Sprite olarak açılmıyor");
            Assert.AreEqual(1, s.texture.mipmapCount);
            Assert.AreEqual(s.texture.width, s.rect.width, "görsel küçültülmüş");
        }

        /// Uzayan şeritte renk değişirse geniş panelde leke ya da çizgi görünür.
        [TestCaseSource(nameof(Pieces))]
        public void The_stretched_strip_is_even(string piece)
        {
            var t = Read(piece); int e = KitImport.EdgeOf(piece), n = t.width;
            Assert.AreEqual(n, t.height); Assert.Greater(n - 2 * e, 0, "uzayacak yer yok");
            var p = t.GetPixels32();
            for (int a = 0; a < n; a++)
                for (int b = e; b < n - e; b++)
                {
                    Assert.IsTrue(Near(p[a * n + b], p[a * n + n / 2]), $"yatay şerit {b},{a}");
                    Assert.IsTrue(Near(p[b * n + a], p[n / 2 * n + a]), $"dikey şerit {a},{b}");
                }
            Object.DestroyImmediate(t);
        }

        /// Çerçeve gri ve ortası saydam olmazsa zemin ve mekân kenarı kendi rengini alamaz.
        [TestCaseSource(nameof(Pieces))]
        public void Frames_take_their_color_from_the_style(string piece)
        {
            var t = Read(piece);
            foreach (var c in t.GetPixels32()) if (c.a > 0) Assert.IsTrue(Mathf.Abs(c.r - c.g) <= 2 && Mathf.Abs(c.g - c.b) <= 2, $"renkli nokta {c}");
            Assert.Less(t.GetPixel(t.width / 2, t.height / 2).a, .5f, "zemin görünmüyor"); // basılıyken yarıya kadar kararır
            Object.DestroyImmediate(t);
        }

        [Test] public void Hover_and_pressed_look_different_from_the_resting_piece()
        {
            foreach (var p in Pieces.Where(p => p.EndsWith("Hover") || p.EndsWith("Pressed")))
                CollectionAssert.AreNotEqual(File.ReadAllBytes(KitImport.Folder + p.Replace("Hover", "").Replace("Pressed", "") + ".png"), File.ReadAllBytes(KitImport.Folder + p + ".png"), p);
        }

        [Test] public void The_theme_brings_the_kit_to_every_screen() => StringAssert.Contains("Kit.uss", File.ReadAllText("Assets/Resources/UI/Theme.tss"));

        [Test] public void The_style_uses_every_piece_and_nothing_else()
        {
            var used = Regex.Matches(Sheet, @"resource\(""UI/Sprites/(\w+)""\)").Cast<Match>().Select(m => m.Groups[1].Value).Distinct();
            CollectionAssert.AreEquivalent(Pieces, used);
        }

        /// Köşe payı görselin köşesinden küçükse köşe uzar, zeminin köşesi de çerçeveden taşar.
        [TestCase("Capsule")] [TestCase("Tray")] [TestCase("Card")] [TestCase("Button")]
        public void The_corner_fits_the_fixed_edge(string piece)
        {
            float edge = KitImport.EdgeOf(piece) / (float)KitImport.Density;
            string rule = ".kit-" + piece.ToLowerInvariant();
            Assert.GreaterOrEqual(edge, Number(rule, "border-radius") + 2);
            Assert.GreaterOrEqual(Number(rule, "min-height"), 2 * edge); Assert.GreaterOrEqual(Number(rule, "min-width"), 2 * edge);
        }

        [TestCase(".kit-capsule, .kit-tray, .kit-card, .kit-button, .kit-tile")]
        [TestCase(".kit-main")]
        [TestCase(".kit-on")]
        [TestCase(".kit-off, .kit-off:hover, .kit-off:active")]
        public void Text_stands_out_from_its_background(string rule)
        {
            float a = Light(Value(rule, "color")), b = Light(Value(rule, "background-color"));
            Assert.GreaterOrEqual((Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f), 4.5f);
        }

        [Test] public void Tycoon_sheets_share_tokens_and_kit_classes()
        {
            string tokens = File.ReadAllText("Assets/Resources/UI/Tycoon/Tokens.uss");
            foreach (var token in new[] { "--white", "--clear", "--scrim", "--tip-bg", "--badge-appeal", "--badge-comfort", "--gap-sm" })
                StringAssert.Contains(token, tokens);

            string core = File.ReadAllText("Assets/Resources/UI/Tycoon/Core.uss");
            foreach (var cls in new[] { ".btn.he-buy", ".he-chips", ".he-chip", ".card-fx-note" })
                StringAssert.Contains(cls, core);

            foreach (var name in new[] { "Core.uss", "Rooms.uss", "VenueStats.uss", "Goals.uss", "CityMap.uss", "Moving.uss", "Debt.uss", "Rivals.uss", "EarlyClose.uss", "Wear.uss", "Events.uss", "UiKit.uss" })
                Assert.IsFalse(File.ReadAllText(Path.Combine("Assets/Resources/UI/Tycoon", name)).Contains("#FFFFFF"), $"{name} still has raw #FFFFFF");
        }

        // ---------- yardımcılar ----------
        static Texture2D Read(string piece) { var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(KitImport.Folder + piece + ".png")); return t; }
        static bool Near(Color32 a, Color32 b) => Mathf.Abs(a.a - b.a) <= 1 && (a.a < 4 || Mathf.Abs(a.r - b.r) <= 2);
        static string Sheet => Regex.Replace(File.ReadAllText("Assets/Resources/UI/Kit.uss"), @"/\*.*?\*/", "", RegexOptions.Singleline);
        static string Value(string rule, string what)
        {
            foreach (Match m in Regex.Matches(Sheet, @"([^{}]+)\{([^}]*)\}"))
                if (m.Groups[1].Value.Trim() == rule && Regex.Match(m.Groups[2].Value, $@"(?:^|;)\s*{what}:\s*([^;]+)") is { Success: true } v) return v.Groups[1].Value.Trim();
            Assert.Fail($"{rule} içinde {what} yok"); return null;
        }
        static float Number(string rule, string what) => float.Parse(Value(rule, what).Replace("px", ""), CultureInfo.InvariantCulture);
        static float Light(string hex)
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out var c), hex); var l = c.linear;
            return .2126f * l.r + .7152f * l.g + .0722f * l.b;
        }
    }
}
