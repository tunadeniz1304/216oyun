using System.Collections.Generic;
using System.IO;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// FIX-12 (r9) karar kartı görsel düzeltmesi: soldaki tek harf "S"
    /// placeholder'ı kaldırıldı; her karar olayı kategori/portre/başlık
    /// eşlemesiyle gerçek bir illüstrasyon (arka plan + karakter/ikon) çözer,
    /// hiçbiri yoksa nötr dedektif siluetine düşer. 1024x680 kart, 360x480
    /// illüstrasyon, 1920x1080 sınır kutusu, ölü alan ≤ %30 ve tipografi
    /// aralıkları bu testlerle doğrulanır.
    /// </summary>
    public class DecisionCardArtTests
    {
        private static readonly string[] Categories =
        {
            "staff", "customer", "venue", "police", "underworld", "rival", "opportunity"
        };

        private static string GeneratedDir
        {
            get
            {
                return Path.Combine(EventsTestHelpers.FindRepoRoot(), "Assets", "_Project", "Art", "Generated");
            }
        }

        private static int[] ReadPngSize(string path)
        {
            byte[] header = new byte[24];
            using (FileStream fs = File.OpenRead(path))
            {
                Assert.GreaterOrEqual(fs.Read(header, 0, header.Length), 24, "png header: " + path);
            }
            int width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
            int height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
            return new[] { width, height };
        }

        private static void AssertSpriteFile(string key, string context)
        {
            Assert.IsFalse(string.IsNullOrEmpty(key), context + ": anahtar boş");
            Assert.Greater(key.Length, 1, context + ": tek harf/boş görsel anahtarı yasak (" + key + ")");
            string path = Path.Combine(GeneratedDir, key + ".png");
            Assert.IsTrue(File.Exists(path), context + ": sprite dosyası yok -> " + path);
            var info = new FileInfo(path);
            Assert.Greater(info.Length, 512, context + ": sprite dosyası çok küçük -> " + key);
            bool listed = false;
            for (int i = 0; i < DecisionEventCard.ArtSpriteKeys.Length; i++)
            {
                if (DecisionEventCard.ArtSpriteKeys[i] == key) { listed = true; break; }
            }
            Assert.IsTrue(listed, context + ": anahtar ArtSpriteKeys tablosunda yok -> " + key);
        }

        private static void AssertPngDimensions(string fileName, int width, int height)
        {
            string path = Path.Combine(GeneratedDir, fileName);
            Assert.IsTrue(File.Exists(path), "PNG yok: " + path);
            int[] size = ReadPngSize(path);
            Assert.AreEqual(width, size[0], fileName + " genişlik");
            Assert.AreEqual(height, size[1], fileName + " yükseklik");
        }

        [Test]
        public void EveryDecisionEventResolvesExistingIllustrationAndBackdrop()
        {
            List<ExtendedEventDefinitionData> definitions = EventsTestHelpers.LoadDefinitions();
            int decisions = 0;
            for (int i = 0; i < definitions.Count; i++)
            {
                ExtendedEventDefinitionData def = definitions[i];
                if (def == null || def.Kind != EventKind.Decision) continue;
                decisions++;
                DecisionEventCard.DecisionArtSpec spec = DecisionEventCard.ResolveArtSpec(def);
                Assert.IsFalse(string.IsNullOrEmpty(spec.BackdropKey), def.Id + " arka plan boş");
                Assert.IsFalse(string.IsNullOrEmpty(spec.CharacterKey), def.Id + " karakter boş");
                Assert.AreNotEqual(DecisionEventCard.PlaceholderKey, spec.CharacterKey,
                    def.Id + " gerçek olay placeholder'a düşmemeli");
                AssertSpriteFile(spec.BackdropKey, def.Id + " arka plan");
                AssertSpriteFile(spec.CharacterKey, def.Id + " karakter");
                if (!string.IsNullOrEmpty(spec.IconKey)) AssertSpriteFile(spec.IconKey, def.Id + " ikon");
                Assert.IsTrue(spec.CategoryLabel.EndsWith(" DECISION"), def.Id + " kategori etiketi");
                Assert.Greater(spec.CategoryLabel.Length, " DECISION".Length);
            }
            Assert.GreaterOrEqual(decisions, 30, "karar olayı sayısı beklenenden az");
        }

        [Test]
        public void CategoryFallbackAlwaysProducesMeaningfulIllustration()
        {
            for (int i = 0; i < Categories.Length; i++)
            {
                string category = Categories[i];
                var def = new ExtendedEventDefinitionData
                {
                    Id = "unknown_" + category,
                    Category = category,
                    TitleEn = "An Unexpected Knock",
                    BodyEn = "Someone waits at the door with an offer you did not expect.",
                    Kind = EventKind.Decision
                };
                DecisionEventCard.DecisionArtSpec spec = DecisionEventCard.ResolveArtSpec(def);
                AssertSpriteFile(spec.BackdropKey, category + " arka plan");
                AssertSpriteFile(spec.CharacterKey, category + " karakter");
                Assert.AreNotEqual(DecisionEventCard.PlaceholderKey, spec.CharacterKey, category + " placeholder");
                Assert.IsTrue(spec.CategoryLabel.EndsWith(" DECISION"), category + " etiketi");
                Assert.IsFalse(string.IsNullOrEmpty(spec.IconKey), category + " ikon yedeği");
                AssertSpriteFile(spec.IconKey, category + " ikon");
            }
        }

        [Test]
        public void MissingEventDataFallsBackToDetectiveSilhouetteNotMonogram()
        {
            var unknown = new ExtendedEventDefinitionData
            {
                Id = "",
                Category = "",
                TitleEn = "",
                BodyEn = "",
                Kind = EventKind.Decision
            };
            DecisionEventCard.DecisionArtSpec spec = DecisionEventCard.ResolveArtSpec(unknown);
            Assert.AreEqual(DecisionEventCard.PlaceholderKey, spec.CharacterKey);
            Assert.AreEqual(DecisionEventCard.FallbackBackdropKey, spec.BackdropKey);
            Assert.AreEqual("DECISION", spec.CategoryLabel);
            AssertSpriteFile(spec.CharacterKey, "bilinmeyen olay placeholder");
            AssertSpriteFile(spec.BackdropKey, "bilinmeyen olay arka plan");
            Assert.IsFalse(string.IsNullOrEmpty(spec.IconKey));

            DecisionEventCard.DecisionArtSpec nullSpec = DecisionEventCard.ResolveArtSpec(null);
            Assert.AreEqual(DecisionEventCard.PlaceholderKey, nullSpec.CharacterKey);
            Assert.AreEqual(DecisionEventCard.FallbackBackdropKey, nullSpec.BackdropKey);

            // Dedektif silueti gerçek bir 768x1024 illüstrasyon; tek harf değil.
            AssertPngDimensions(DecisionEventCard.PlaceholderKey + ".png", 768, 1024);
            Assert.Greater(new FileInfo(Path.Combine(GeneratedDir, DecisionEventCard.PlaceholderKey + ".png")).Length,
                20 * 1024, "siluet dosyası tek harf/boş olmamalı");
        }

        [Test]
        public void GeneratedCardArtAssetsAndResourcesFallbacksExist()
        {
            AssertPngDimensions("dec_placeholder_detective.png", 768, 1024);
            AssertPngDimensions("dec_fallback_backdrop.png", 720, 960);
            AssertPngDimensions("dec_gold_vignette.png", 360, 480);
            AssertPngDimensions("dec_gold_glow.png", 420, 540);

            string repo = EventsTestHelpers.FindRepoRoot();
            string resourceDir = Path.Combine(repo, "Assets", "_Project", "Resources", "DecisionArt");
            string[] fallbacks = { "dec_placeholder_detective.png", "dec_fallback_backdrop.png", "dec_gold_vignette.png" };
            for (int i = 0; i < fallbacks.Length; i++)
            {
                string path = Path.Combine(resourceDir, fallbacks[i]);
                Assert.IsTrue(File.Exists(path), "Resources yedeği yok: " + path);
                Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, fallbacks[i] + ".meta")),
                    "meta yok: " + fallbacks[i]);
            }
            Assert.IsTrue(File.Exists(Path.Combine(GeneratedDir, "dec_placeholder_detective.png.meta")));
        }

        [Test]
        public void ArtSpriteKeyTableIsUniqueAndBackedByGeneratedArt()
        {
            var seen = new HashSet<string>();
            for (int i = 0; i < DecisionEventCard.ArtSpriteKeys.Length; i++)
            {
                string key = DecisionEventCard.ArtSpriteKeys[i];
                Assert.IsTrue(seen.Add(key), "tekrar eden anahtar: " + key);
                AssertSpriteFile(key, "ArtSpriteKeys[" + i + "]");
            }
            // Eşleme tablosunun kullandığı tüm anahtarlar listede olmalı.
            string[] required =
            {
                "chr_commissioner_haydar_portrait_angry",
                "chr_customer_cheat_01",
                "chr_staff_security_01",
                "chr_rival_a_portrait_confident",
                "chr_customer_undercover_01",
                "dec_placeholder_detective",
                "dec_fallback_backdrop",
                "dec_gold_vignette",
                "dec_gold_glow"
            };
            for (int i = 0; i < required.Length; i++)
            {
                Assert.IsTrue(seen.Contains(required[i]), "eksik kayıt anahtarı: " + required[i]);
            }
        }

        [Test]
        public void CardCompositionMeetsTypeAndCoverageTargets()
        {
            Assert.AreEqual(1024f, DecisionEventCard.PanelWidth, 0.01f);
            Assert.AreEqual(680f, DecisionEventCard.PanelHeight, 0.01f);
            Assert.AreEqual(360f, DecisionEventCard.PortraitWidth, 0.01f);
            Assert.AreEqual(480f, DecisionEventCard.PortraitHeight, 0.01f);
            Assert.That(DecisionEventCard.TitleFontSize, Is.InRange(26f, 28f));
            Assert.That(DecisionEventCard.BodyFontSize, Is.InRange(18f, 20f));
            Assert.AreEqual(18f, DecisionEventCard.ChoiceTitleFontSize, 0.01f);
            Assert.That(DecisionEventCard.ChoiceEffectFontSize, Is.InRange(14f, 16f));
            Assert.GreaterOrEqual(DecisionEventCard.CloseSize, 36f);
            Assert.That(DecisionEventCard.FadeInSeconds, Is.InRange(0.10f, 0.25f));

            // Kart içi ölü alan ≤ %30 (içerik kapsama ≥ %70).
            Assert.GreaterOrEqual(DecisionEventCard.ContentCoverageRatio(), 0.70f,
                "kart içi ölü alan %30'u aşmamalı");

            Rect panel = DecisionEventCard.PanelRect();
            Rect close = DecisionEventCard.CloseButtonRect();
            Rect title = DecisionEventCard.TitleRect();
            Rect portrait = DecisionEventCard.PortraitFrameRect();
            Assert.IsTrue(HudLayout.IsOnScreen(panel, 16f));
            Assert.IsTrue(HudLayout.IsOnScreen(close, 16f));
            Assert.IsFalse(HudLayout.Overlaps(close, title), "X başlıkla çakışmamalı");
            Assert.IsFalse(HudLayout.Overlaps(title, portrait));
            Assert.GreaterOrEqual(DecisionEventCard.ContentLeft - (DecisionEventCard.PortraitLeft
                + DecisionEventCard.PortraitWidth), 20f, "illüstrasyon ↔ sağ sütun nefesi");
        }
    }
}
