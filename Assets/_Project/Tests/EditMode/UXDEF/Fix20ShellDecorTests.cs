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

        [Test]
        public void ShellShadow_SitsUnderEachCupInsideCupsBand()
        {
            UiLayoutRect visual = StreetMiniTableLayout.VisualRoot;
            float visualCenterY = visual.Height * 0.5f;
            float shadowCenterY = visualCenterY + StreetMiniTableLayout.ShellShadowOffsetY;
            float shadowTop = shadowCenterY - StreetMiniTableLayout.ShellShadowHeight * 0.5f;
            float shadowBottom = shadowCenterY + StreetMiniTableLayout.ShellShadowHeight * 0.5f;
            // FIX-25b (r14 / BUG-R14-04): kupa tabanından geniş, koyu yumuşak elips;
            // alfa 0.28-0.35 (0.35) ve geniş düz çekirdek çuhada ölçülebilir koyulaşma verir.
            Assert.GreaterOrEqual(StreetMiniTableLayout.ShellShadowWidth, 120f, "golge kupa tabanindan genis");
            Assert.LessOrEqual(StreetMiniTableLayout.ShellShadowWidth, 150f, "golge kupa govdesinden asiri genis degil");
            Assert.GreaterOrEqual(StreetMiniTableLayout.ShellShadowHeight, 32f, "golge yumusak elips");
            Assert.LessOrEqual(StreetMiniTableLayout.ShellShadowHeight, 40f);
            Assert.Less(StreetMiniTableLayout.ShellShadowOffsetY, -55f, "golge kupa tabaninin altinda");
            Assert.GreaterOrEqual(shadowTop, StreetMiniTableLayout.ShellCupsBand.Y,
                "golge kupa bandi icinde (ust)");
            Assert.LessOrEqual(shadowBottom, StreetMiniTableLayout.ShellCupsBand.Y
                + StreetMiniTableLayout.ShellCupsBand.Height, "golge kupa bandi icinde (alt)");
            Assert.GreaterOrEqual(StreetMiniTableLayout.ShellShadowBaseAlpha, 0.28f, "temas golgesi okunur");
            Assert.LessOrEqual(StreetMiniTableLayout.ShellShadowBaseAlpha, 0.35f, "golge %28-35 koyu");
            Assert.That(StreetMiniTableLayout.ShellShadowCoreRatio, Is.InRange(0.5f, 0.7f),
                "golge cekirdegi kupa tabani altinda yogun kalir");
        }

        [Test]
        public void ShellShadow_ShrinksAndFadesWhenCupLifts()
        {
            float restScale = StreetMiniTableLayout.ShellShadowScaleForLift(0f);
            float liftedScale = StreetMiniTableLayout.ShellShadowScaleForLift(StreetMiniTableLayout.ShellCupMaxLift);
            float restAlpha = StreetMiniTableLayout.ShellShadowAlphaForLift(0f);
            float liftedAlpha = StreetMiniTableLayout.ShellShadowAlphaForLift(StreetMiniTableLayout.ShellCupMaxLift);

            Assert.AreEqual(1f, restScale, 0.0001f, "zemine oturunca golge tam boy");
            Assert.Less(liftedScale, restScale, "kupa kalkinca golge kuculur");
            Assert.Greater(liftedScale, 0.5f, "golge kaybolmaz");
            Assert.AreEqual(StreetMiniTableLayout.ShellShadowBaseAlpha, restAlpha, 0.0001f);
            Assert.Less(liftedAlpha, restAlpha, "kupa kalkinca golge hafif solar");
            Assert.Greater(liftedAlpha, 0.12f, "golge gorunur kalir");

            // Clamp: asiri yukseklikte/negatif degerlerde guvenli kalir.
            Assert.AreEqual(liftedScale, StreetMiniTableLayout.ShellShadowScaleForLift(999f), 0.0001f);
            Assert.AreEqual(liftedAlpha, StreetMiniTableLayout.ShellShadowAlphaForLift(999f), 0.0001f);
            Assert.AreEqual(restScale, StreetMiniTableLayout.ShellShadowScaleForLift(-5f), 0.0001f);
            Assert.AreEqual(restAlpha, StreetMiniTableLayout.ShellShadowAlphaForLift(-5f), 0.0001f);
        }

        [Test]
        public void ShellCups_StayOpaqueWhileNotClickable()
        {
            // Kupalar bosta / karistirmada / acilista tiklanamaz; Button'un varsayilan
            // disabledColor'i (alfa 0.5) cuhayi kupalarin icinden gosteriyordu.
            Color tint = StreetMiniTableView.CupDisabledTint;
            Assert.AreEqual(1f, tint.a, 0.0001f, "devre disi kupa tam opak");
            Assert.GreaterOrEqual(Mathf.Min(tint.r, Mathf.Min(tint.g, tint.b)), 0.9f,
                "devre disi kupa kararmaz; secim aninla ayni krem tonda kalir");
        }

        // ------------------------------------------------------------
        // 2. Hi-Lo cuha yerlesimi (yalniz yerlesim)
        // ------------------------------------------------------------

        [Test]
        public void HiLoLayout_FillsFeltWithPromptDeckCardsAndChipRail()
        {
            // FIX-22 / VP10-04: HiLo* rect'leri VisualRoot-yerel (0..1120, 0..300) sol-ust koordinatlardir.
            UiLayoutRect visual = new UiLayoutRect(0f, 0f, StreetMiniTableLayout.VisualRoot.Width,
                StreetMiniTableLayout.VisualRoot.Height);
            UiLayoutRect feltInner = new UiLayoutRect(10f, 10f,
                StreetMiniTableLayout.VisualRoot.Width - 20f, StreetMiniTableLayout.VisualRoot.Height - 20f);
            UiLayoutRect open = StreetMiniTableLayout.HiLoOpenCardSlot;
            UiLayoutRect next = StreetMiniTableLayout.HiLoNextCardSlot;
            UiLayoutRect openFrame = StreetMiniTableLayout.HiLoOpenSlotFrameRect;
            UiLayoutRect openLabel = StreetMiniTableLayout.HiLoOpenLabelRect;
            UiLayoutRect nextLabel = StreetMiniTableLayout.HiLoNextLabelRect;
            UiLayoutRect deck = StreetMiniTableLayout.HiLoDeckRect;
            UiLayoutRect deckLabel = StreetMiniTableLayout.HiLoDeckLabelRect;
            UiLayoutRect rail = StreetMiniTableLayout.HiLoRailRect;
            UiLayoutRect prompt = StreetMiniTableLayout.HiLoPromptStrip;
            UiLayoutRect arrow = StreetMiniTableLayout.HiLoArrowRect;

            Assert.IsTrue(open.Inside(feltInner), "acik kart yuvasi cuha icinde");
            Assert.IsTrue(next.Inside(feltInner), "siradaki kart cuha icinde");
            Assert.IsTrue(openFrame.Inside(feltInner), "acik kart cercevesi cuha icinde");
            Assert.IsTrue(openLabel.Inside(feltInner), "acik kart etiketi cuha icinde");
            Assert.IsTrue(nextLabel.Inside(feltInner), "siradaki kart etiketi cuha icinde");
            Assert.IsTrue(deck.Inside(feltInner), "deste cuha icinde");
            Assert.IsTrue(deckLabel.Inside(feltInner), "deste etiketi cuha icinde");
            Assert.IsTrue(rail.Inside(feltInner), "fis rafi cuha icinde");
            Assert.IsTrue(prompt.Inside(feltInner), "ipucu seridi cuha icinde");
            Assert.IsTrue(arrow.Inside(feltInner), "ok rozeti cuha icinde");

            // Kart cifti yatayda sirayla; etiketler kendi kartlarinin altinda ortali.
            Assert.AreEqual(open.Y, next.Y, 0.01f);
            Assert.Less(open.Right, next.X, "acik kart siradaki kartin solunda");
            Assert.AreEqual(open.X + open.Width * 0.5f, openLabel.X + openLabel.Width * 0.5f, 0.05f);
            Assert.AreEqual(next.X + next.Width * 0.5f, nextLabel.X + nextLabel.Width * 0.5f, 0.05f);
            Assert.AreEqual(deck.X + deck.Width * 0.5f, deckLabel.X + deckLabel.Width * 0.5f, 0.05f);
            Assert.GreaterOrEqual(arrow.X, open.Right - 0.01f);
            Assert.LessOrEqual(arrow.Right, next.X + 0.01f);

            // Kartlar etiketlerle ve yan dekorlarla cakismaz.
            Assert.IsFalse(open.Intersects(openLabel), "acik kart etiketi karta binmez");
            Assert.IsFalse(next.Intersects(nextLabel), "siradaki kart etiketi karta binmez");
            Assert.IsFalse(deck.Intersects(deckLabel), "deste etiketi desteye binmez");
            Assert.IsFalse(deck.Intersects(openFrame), "deste acik kart yuvasina binmez");
            Assert.IsFalse(rail.Intersects(next), "fis rafi siradaki karta binmez");
            Assert.IsFalse(rail.Intersects(nextLabel), "fis rafi etikete binmez");
            Assert.IsFalse(deck.Intersects(rail), "deste ve fis rafi ayri");
            Assert.IsFalse(prompt.Intersects(openFrame), "ipucu seridi kartlara binmez");
            Assert.IsFalse(prompt.Intersects(rail), "ipucu seridi rafa binmez");
            Assert.IsFalse(arrow.Intersects(openFrame), "ok rozeti acik karta binmez");
            Assert.IsFalse(arrow.Intersects(next), "ok rozeti siradaki karta binmez");

            // Yalin yesil cuha <%60: dolu alanlar (ipucu, kart yuvalari, deste, raf,
            // etiketler, ok) toplaminin cuha alanina orani >= %40.
            UiLayoutRect[] solid =
            {
                prompt, openFrame, next, deck, deckLabel, openLabel, nextLabel, rail, arrow
            };
            float covered = 0f;
            for (int i = 0; i < solid.Length; i++) covered += solid[i].Area;
            float coverage = covered / visual.Area;
            Assert.GreaterOrEqual(coverage, 0.40f, "cuha doluluk orani >= %40 (yalin yesil <= %60)");
            Assert.LessOrEqual(1f - coverage, 0.60f, "yalin yesil cuha <= %60");
        }

        [Test]
        public void HiLoChipRail_HoldsFiveChipsInGridWithSelectedRing()
        {
            // V66: raf pasif bilgi göstergesidir; alt sırayla aynı 5 fiş ve aynı seçim.
            UiLayoutRect rail = StreetMiniTableLayout.HiLoRailRect;
            Assert.AreEqual(5, StreetMiniTableLayout.HiLoRailChipCount);
            Assert.AreEqual(MiniTableTheme.BetChipCount, StreetMiniTableLayout.HiLoRailChipCount);
            Assert.AreEqual(MiniTableTheme.BetChipValues, StreetMiniTableLayout.HiLoRailChipValues);
            Assert.AreEqual(MiniTableTheme.BetChipLabels, StreetMiniTableLayout.HiLoRailChipLabels);
            Assert.AreEqual("$500", StreetMiniTableLayout.HiLoRailChipLabels[4]);
            Assert.GreaterOrEqual(StreetMiniTableLayout.HiLoRailChipSize, 44f, "fisler okunur boyutta");
            Assert.Less(StreetMiniTableLayout.HiLoRailSelectedRingSize, StreetMiniTableLayout.HiLoRailCellHeight);
            Assert.Greater(StreetMiniTableLayout.HiLoRailSelectedRingSize, StreetMiniTableLayout.HiLoRailChipSize,
                "secili halka fisin cevresini sarar");
            Assert.GreaterOrEqual(StreetMiniTableLayout.HiLoRailChipLabelFontSize, 16f);

            UiLayoutRect[] cells = new UiLayoutRect[StreetMiniTableLayout.HiLoRailChipCount];
            for (int i = 0; i < cells.Length; i++)
            {
                UiLayoutRect cell = StreetMiniTableLayout.HiLoRailCellRect(i);
                UiLayoutRect chip = StreetMiniTableLayout.HiLoRailChipRect(i);
                UiLayoutRect label = StreetMiniTableLayout.HiLoRailChipLabelRect(i);
                cells[i] = cell;
                Assert.IsTrue(cell.Inside(rail), "hucre " + i + " raf icinde");
                Assert.IsTrue(chip.Inside(cell), "fis " + i + " hucre icinde");
                Assert.IsTrue(label.Inside(cell), "etiket " + i + " hucre icinde");
                Assert.IsFalse(chip.Intersects(label), "fis " + i + " etiketine binmez");
                Assert.Less(chip.Y, label.Y, "fis etiketin ustunde");
                Assert.Greater(StreetMiniTableLayout.HiLoRailChipRect(i).X + StreetMiniTableLayout.HiLoRailChipSize * 0.5f,
                    cell.X);
            }
            for (int i = 0; i < cells.Length; i++)
                for (int j = i + 1; j < cells.Length; j++)
                    Assert.IsFalse(cells[i].Intersects(cells[j]), "hucre " + i + "/" + j + " cakismaz");
            Assert.IsTrue(StreetMiniTableLayout.HiLoRailTitleRect.Inside(rail), "raf basligi raf icinde");
            Assert.AreEqual(StreetMiniTableLayout.HiLoRailChipRect(0).Y, StreetMiniTableLayout.HiLoRailChipRect(2).Y, 0.01f);
            Assert.Greater(StreetMiniTableLayout.HiLoRailChipRect(3).Y, StreetMiniTableLayout.HiLoRailChipRect(0).Y);
            Assert.AreEqual(0, StreetMiniTableLayout.SelectedRailChipIndex(10));
            Assert.AreEqual(4, StreetMiniTableLayout.SelectedRailChipIndex(500));
            for (int bet = 10; bet <= 500; bet += 15)
                Assert.AreEqual(MiniTableTheme.SelectedBetChipIndex(bet),
                    StreetMiniTableLayout.SelectedRailChipIndex(bet), "ayni secim indeksi: " + bet);
        }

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

        [Test]
        public void GameArt1_ShellCups_Are170x190OnFelt_WithShadowAndPearlSlots()
        {
            Assert.AreEqual(170f, MiniTableTheme.CupWidth, 0.01f, "kupa genişliği 170 px");
            Assert.AreEqual(190f, MiniTableTheme.CupHeight, 0.01f, "kupa yüksekliği 190 px");
            Assert.AreEqual(3, MiniTableTheme.CupCount);

            UiLayoutRect visual = new UiLayoutRect(0f, 0f, StreetMiniTableLayout.VisualRoot.Width,
                StreetMiniTableLayout.VisualRoot.Height);
            UiLayoutRect band = StreetMiniTableLayout.ShellCupsBand;
            UiLayoutRect prompt = StreetMiniTableLayout.ShellPrompt;
            UiLayoutRect[] cups = new UiLayoutRect[3];
            for (int i = 0; i < 3; i++)
            {
                UiLayoutRect cup = MiniTableTheme.CupVisualRect(i);
                cups[i] = cup;
                Assert.AreEqual(170f, cup.Width, 0.01f, "kupa " + i + " genişlik");
                Assert.AreEqual(190f, cup.Height, 0.01f, "kupa " + i + " yükseklik");
                Assert.IsTrue(cup.Inside(visual), "kupa " + i + " görsel kökte");
                Assert.IsTrue(cup.Inside(band), "kupa " + i + " kupa bandında");
                Assert.IsFalse(cup.Intersects(prompt), "kupa " + i + " ipucu metnine binmez");
                Assert.GreaterOrEqual(cup.Y - prompt.Bottom, 16f, "ipucu-kupa arası nefes");
                UiLayoutRect pearl = MiniTableTheme.PearlVisualRect(i);
                Assert.IsTrue(pearl.Inside(visual), "inci " + i + " görsel kökte");
                Assert.IsFalse(pearl.Intersects(prompt), "inci ipucuna binmez");
                Assert.Less(pearl.Y, cup.Bottom, "inci kupa tabanı hizasında görünür");
                Assert.GreaterOrEqual(pearl.Bottom, cup.Bottom - 20f, "inci kupa tabanının hemen altında");
                if (i > 0)
                {
                    Assert.IsFalse(cup.Intersects(cups[i - 1]), "kupa " + i + " öncekiyle çakışmaz");
                    Assert.GreaterOrEqual(cup.X - cups[i - 1].Right, 40f, "kupalar arası ferah nefes");
                }
            }
            Assert.AreEqual(560f, cups[1].X + cups[1].Width * 0.5f, 0.05f, "orta kupa yatay merkezde");
            Assert.AreEqual(cups[0].Y, cups[2].Y, 0.01f, "üç kupa aynı hizada");

            // Kupa yedek politikası: eski boya kovası (115.997 B) kullanılmaz; P8 gerçek
            // kupa (>64 KB ve farklı dosya) gelince otomatik birincil döner.
            Assert.IsFalse(MiniTableTheme.PreferPrimaryCupSprite(false, 0));
            Assert.IsFalse(MiniTableTheme.PreferPrimaryCupSprite(true, 50_000), "64 KB altı placeholder");
            Assert.IsFalse(MiniTableTheme.PreferPrimaryCupSprite(true, MiniTableTheme.LegacyPaintCanCupBytes),
                "mevcut boya kovası placeholder'ı kullanılmaz (ui_tbl_shell_cup_a)");
            Assert.IsTrue(MiniTableTheme.PreferPrimaryCupSprite(true, 180_000), "P8 gerçek kupa >64 KB");
        }

        [Test]
        public void GameArt1_ShellCupReveal_Lifts24PxWithTilt_AndClearsPrompt()
        {
            Assert.AreEqual(24f, MiniTableTheme.CupRevealLift, 0.01f, "kupa 24 px kalkar");
            Assert.AreEqual(2f, MiniTableTheme.CupHoverLift, 0.01f, "hover 2 px");
            Assert.That(MiniTableTheme.CupRevealTilt, Is.InRange(5f, 10f), "hafif eğiklik");
            Assert.AreNotEqual(0f, MiniTableTheme.CupRevealTiltFor(0));
            Assert.AreNotEqual(0f, MiniTableTheme.CupRevealTiltFor(2));
            Assert.Less(MiniTableTheme.CupRevealTiltFor(0) * MiniTableTheme.CupRevealTiltFor(2), 0f,
                "sol ve sağ kupa zıt yöne yatar");

            UiLayoutRect prompt = StreetMiniTableLayout.ShellPrompt;
            for (int i = 0; i < 3; i++)
            {
                UiLayoutRect cup = MiniTableTheme.CupVisualRect(i);
                float liftedTop = cup.Y - MiniTableTheme.CupRevealLift;
                Assert.GreaterOrEqual(liftedTop, prompt.Bottom, "kaldırılan kupa " + i + " ipucu şeridine binmez");
            }
            // Kaldırılan kupa hâlâ görsel kök içinde kalır.
            Assert.GreaterOrEqual(MiniTableTheme.CupVisualRect(0).Y - MiniTableTheme.CupRevealLift, 0f);
            // Gölge kalkışla küçülür/solar (mevcut sözleşme korunur).
            Assert.Less(StreetMiniTableLayout.ShellShadowScaleForLift(MiniTableTheme.CupRevealLift), 1f);
            Assert.Less(StreetMiniTableLayout.ShellShadowAlphaForLift(MiniTableTheme.CupRevealLift),
                StreetMiniTableLayout.ShellShadowBaseAlpha);
            // Doğru/yavaş geri bildirim renkleri: kazanç altın, kayıp kırmızı, net ayrıştırma.
            Assert.IsTrue(MiniTableTheme.IsWinningResult(true, 25));
            Assert.IsFalse(MiniTableTheme.IsWinningResult(false, 25));
            Assert.IsTrue(MiniTableTheme.IsLosingResult(-25));
            Assert.AreEqual("+$25", MiniTableTheme.SignedCashText(25));
            Assert.AreEqual("-$25", MiniTableTheme.SignedCashText(-25));
            int net;
            Assert.IsTrue(MiniTableTheme.TryParseNetAmount("Result: Win · payout $78 · net +$48", out net));
            Assert.AreEqual(48, net);
            Assert.IsTrue(MiniTableTheme.TryParseNetAmount("Result: Lose · payout $0 · net -$25", out net));
            Assert.AreEqual(-25, net);
            Assert.IsTrue(MiniTableTheme.TryParseNetAmount("net $0", out net));
            Assert.AreEqual(0, net);
            Assert.IsTrue(MiniTableTheme.TryParseNetAmount("Result: Win · net +$1,250", out net));
            Assert.AreEqual(1250, net);
            Assert.IsFalse(MiniTableTheme.TryParseNetAmount("Cheat landed (Good).", out net));
            Assert.IsFalse(MiniTableTheme.TryParseNetAmount("", out net));
        }

        [Test]
        public void GameArt1_HeadingsAndSubtitles_AreDefinedAndFitTheirBoxes()
        {
            Assert.AreEqual("SHELL GAME", MiniTableTheme.HeadingFor(GameKind.ShellGame));
            Assert.AreEqual("3 CUPS · ONE PEARL", MiniTableTheme.SubtitleFor(GameKind.ShellGame));
            GameKind[] kinds = { GameKind.HiLo, GameKind.StreetCraps, GameKind.HighCard, GameKind.ShellGame };
            for (int i = 0; i < kinds.Length; i++)
            {
                string heading = MiniTableTheme.HeadingFor(kinds[i]);
                string subtitle = MiniTableTheme.SubtitleFor(kinds[i]);
                Assert.IsFalse(string.IsNullOrEmpty(heading), "başlık " + kinds[i]);
                Assert.IsFalse(string.IsNullOrEmpty(subtitle), "alt başlık " + kinds[i]);
                Assert.LessOrEqual(EstimateWidth(heading, StreetMiniTableLayout.TitleFontSize, 3f),
                    StreetMiniTableLayout.Title.Width - 16f, heading + " başlık kutusuna sığar");
                Assert.LessOrEqual(EstimateWidth(subtitle, StreetMiniTableLayout.SubtitleFontSize, 2.2f),
                    StreetMiniTableLayout.Subtitle.Width - 12f, subtitle + " alt başlık kutusuna sığar");
            }
            UiLayoutRect band = StreetMiniTableLayout.HeaderBand;
            Assert.IsTrue(StreetMiniTableLayout.Title.Inside(band), "başlık bant içinde");
            Assert.IsTrue(StreetMiniTableLayout.Subtitle.Inside(band), "alt başlık bant içinde");
            Assert.IsFalse(StreetMiniTableLayout.Title.Intersects(StreetMiniTableLayout.Subtitle),
                "başlık ve alt başlık çakışmaz");
            Assert.IsFalse(StreetMiniTableLayout.Subtitle.Intersects(StreetMiniTableLayout.CloseButton),
                "alt başlık kapatma düğmesine binmez");
            Assert.GreaterOrEqual(StreetMiniTableLayout.SubtitleFontSize, 14f, "alt başlık okunur");
            Assert.IsTrue(MiniTableTheme.HeaderRibbon.Inside(
                new UiLayoutRect(0f, 0f, StreetMiniTableLayout.PanelWidth, StreetMiniTableLayout.PanelHeight)));
            Assert.IsFalse(MiniTableTheme.HeaderRibbon.Intersects(StreetMiniTableLayout.InfoText),
                "kurdele bilgi satırına binmez");
            // Altın başlık koyu kurdele üzerinde yüksek kontrast.
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(MiniTableTheme.GoldBright, MiniTableTheme.WineBand), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(MiniTableTheme.SubtitleCream, MiniTableTheme.PanelNavy), 4.5f);
        }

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
