using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// FIX-20 (r10): uc kagit kupa temas golgesi (BUG-R10-04), Hi-Lo cuha
    /// yerlesimi, Tier3 DECOR katalog ikon olcegi / tema karti onizlemesi
    /// (BUG-R10-06) ve Tier3 dekor onizleme secim kurallari (VP9-32).
    /// Saf sabit/kural testleri — sahne acmaz.
    /// </summary>
    [TestFixture]
    public class Fix20ShellDecorTests
    {
        // ------------------------------------------------------------
        // 1. Uc kagit: kupa temas golgesi
        // ------------------------------------------------------------

        // ------------------------------------------------------------
        // 2. Hi-Lo cuha yerlesimi (yalniz yerlesim)
        // ------------------------------------------------------------

        // ------------------------------------------------------------
        // 3. Katalog ikonlari + tema karti onizlemesi
        // ------------------------------------------------------------

        [Test]
        public void DecorCardIcons_UseCompactCardArtAndFillVisualArea()
        {
            const string cardArtName = "ui_rp3_card_chandelier";
            const string sceneArtName = "itm_chandelier_standard_a";

            Assert.IsTrue(BuildCatalogRules.IsCompactCardSpriteName(cardArtName));
            Assert.IsFalse(BuildCatalogRules.IsCompactCardSpriteName(sceneArtName));
            Assert.IsFalse(BuildCatalogRules.IsCompactCardSpriteName(null));
            Assert.IsFalse(BuildCatalogRules.IsCompactCardSpriteName(""));

            float compact = BuildCatalogRules.CardIconSizeForName(cardArtName);
            Assert.AreEqual(BuildCatalogRules.CompactCardIconSize, compact, 0.01f);
            Assert.AreEqual(UiLookup.CatalogCardIconSize, BuildCatalogRules.CardIconSizeForName(sceneArtName), 0.01f);

            // ui_rp3_card_* 256x256 kaynakta opak icerik ~%90.6 (232 px) doldurur:
            float visible = compact * (232f / 256f);
            Assert.GreaterOrEqual(visible, UiLookup.CatalogCardImageHeight * 0.9f,
                "dekor ikonu 112 px gorsel alani doldurur (minik ~40 px kalmaz)");
            Assert.LessOrEqual(visible, UiLookup.CatalogCardImageHeight * 1.15f, "ikon kart metnine tasmaz");
            Assert.Less(compact, UiLookup.CatalogCardIconSize, "kirpilmis kart gorseli daha kucuk kutuda");
            Assert.Greater(visible, 96f);
        }

        [Test]
        public void ThemeCard_NoMonogram_UsesRoomPalettePreview()
        {
            Assert.IsTrue(BuildCatalogRules.IsThemeCard("DecorThemeCard", "TH"));
            Assert.IsTrue(BuildCatalogRules.IsThemeCard("DecorThemeCard", ""));
            Assert.IsFalse(BuildCatalogRules.IsThemeCard("ItemCard_chandelier", "CH"));
            Assert.IsFalse(BuildCatalogRules.IsThemeCard("ItemCard_plant", "PL"));

            string[] titles =
            {
                "Theme: Automatic", "Theme: Coffeehouse", "Theme: Neon Club",
                "Theme: Retro Las Vegas", "Theme: Palace Luxury"
            };
            string[] expectedKeys = { "automatic", "coffeehouse", "neonclub", "vegas", "palace" };
            var accents = new HashSet<int>();
            var walls = new HashSet<int>();
            for (int i = 0; i < titles.Length; i++)
            {
                string key = BuildCatalogRules.ThemePreviewKey(titles[i]);
                Assert.AreEqual(expectedKeys[i], key, titles[i]);
                Color wall, floor, accent;
                BuildCatalogRules.ThemePreviewPalette(key, out wall, out floor, out accent);
                Assert.AreEqual(1f, wall.a, 0.001f);
                Assert.AreEqual(1f, floor.a, 0.001f);
                Assert.AreEqual(1f, accent.a, 0.001f);
                Assert.AreNotEqual(wall, floor, key + " duvar/zemin ayrisir");
                walls.Add((int)(wall.r * 255) << 16 | (int)(wall.g * 255) << 8 | (int)(wall.b * 255));
                accents.Add((int)(accent.r * 255) << 16 | (int)(accent.g * 255) << 8 | (int)(accent.b * 255));
            }
            Assert.AreEqual(titles.Length, accents.Count, "her temanin vurgu rengi farkli");
            Assert.AreEqual(titles.Length, walls.Count, "her temanin duvar rengi farkli");
            Assert.GreaterOrEqual(BuildCatalogRules.ThemePreviewIconHeight, 96f, "tema onizlemesi kartta okunur");
            Assert.LessOrEqual(BuildCatalogRules.ThemePreviewIconWidth, UiLookup.CatalogCardWidth - 20f);
        }

        [Test]
        public void CatalogFallbackMonogram_NeverEmptyOrSingleLetter()
        {
            string[] titles = { "Chandelier", "VIP Lounge Table", "A", "", "  ", "Theme: Neon Club" };
            for (int i = 0; i < titles.Length; i++)
            {
                string mono = BuildCatalogRules.FallbackMonogram(titles[i]);
                Assert.IsFalse(string.IsNullOrEmpty(mono), "monogram bos olamaz: '" + titles[i] + "'");
                Assert.GreaterOrEqual(mono.Length, 2, "tek harf olmaz: '" + titles[i] + "'");
            }
            Assert.AreEqual("CH", BuildCatalogRules.FallbackMonogram("Chandelier"));
            Assert.AreEqual("VL", BuildCatalogRules.FallbackMonogram("VIP Lounge Table"));
            Assert.AreEqual("TA", BuildCatalogRules.FallbackMonogram("Theme: Automatic"));
        }

        // ------------------------------------------------------------
        // 4. Tier3 dekor onizleme secimi (VP9-32)
        // ------------------------------------------------------------

        [Test]
        public void Tier3Preview_NamesCatalogIdsAndHintAreDefinedForEverySpec()
        {
            Tier3DecorSpec[] specs = VenueLayoutDefaults.Tier3DefaultDecor();
            Assert.GreaterOrEqual(specs.Length, 5);
            var catalogIds = new HashSet<string>();
            List<ItemCatalogEntry> entries = ItemCatalogDefaults.CreateAll();
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].Data != null) catalogIds.Add(entries[i].Data.Id);
            }
            var previewIds = new HashSet<string>();
            for (int i = 0; i < specs.Length; i++)
            {
                string key = specs[i].SpriteKey;
                string name = Tier3DecorPreviewRules.DisplayName(key);
                string itemId = Tier3DecorPreviewRules.CatalogItemId(key);
                Assert.AreNotEqual("Decor", name, key + " adi tanimli");
                Assert.IsTrue(catalogIds.Contains(itemId), key + " katalog esyasi: " + itemId);
                string hint = Tier3DecorPreviewRules.HintLine(key);
                StringAssert.Contains(name, hint);
                StringAssert.Contains("Preview — buy in catalog to place", hint);
                Assert.IsTrue(previewIds.Add(Tier3DecorPreviewRules.PreviewId(specs[i].Room, i, key)),
                    "onizleme kimligi tekil");
            }
            Assert.AreEqual("Bar Counter", Tier3DecorPreviewRules.DisplayName(VenueLayoutDefaults.Tier3BarCounterSprite));
            Assert.AreEqual("Stage Platform", Tier3DecorPreviewRules.DisplayName(VenueLayoutDefaults.Tier3StageSprite));
            Assert.AreEqual("Chandelier", Tier3DecorPreviewRules.DisplayName(VenueLayoutDefaults.Tier3ChandelierSprite));
            Assert.AreEqual("VIP Lounge Table", Tier3DecorPreviewRules.DisplayName(VenueLayoutDefaults.Tier3VipTableSprite));
            Assert.AreEqual("Bar Stool", Tier3DecorPreviewRules.DisplayName(VenueLayoutDefaults.Tier3BarStoolSprite));
        }

        [Test]
        public void Tier3Preview_MoveAndDeleteOnlyForOwnedPlacements()
        {
            Assert.IsFalse(Tier3DecorPreviewRules.CanMove(false), "onizlemede Move kapali");
            Assert.IsFalse(Tier3DecorPreviewRules.CanDelete(false), "onizlemede Delete/Sell kapali");
            Assert.IsTrue(Tier3DecorPreviewRules.CanMove(true), "gercek esyada Move acik");
            Assert.IsTrue(Tier3DecorPreviewRules.CanDelete(true), "gercek esyada Sell acik");
            StringAssert.Contains("Preview", Tier3DecorPreviewRules.PreviewHint);
            StringAssert.Contains("buy in catalog", Tier3DecorPreviewRules.PreviewHint);
        }

        // ------------------------------------------------------------
        // 5. GAMEART-1: üç kâğıt kupaları (sahnenin yıldızı) + inci + kaldırma
        // ------------------------------------------------------------

        private static float EstimateWidth(string text, float fontSize, float spacing = 0f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float width = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') width += 0.34f;
                else if (c == '·' || c == '—' || c == '×' || c == '–') width += 0.60f;
                else if (char.IsUpper(c)) width += 0.70f;
                else if (char.IsDigit(c)) width += 0.60f;
                else width += 0.56f;
            }
            return width * fontSize + Mathf.Max(0, text.Length - 1) * spacing;
        }
    }
}
