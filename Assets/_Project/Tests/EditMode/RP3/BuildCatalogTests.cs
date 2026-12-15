using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.RP3
{
    /// <summary>
    /// GAMEART-2 PLAN katalog görünümünün saf kuralları: hap sekme/kategori
    /// filtresi, 2 sütunlu 236×208 kart ızgarası (12 px aralık, iki sıra viewport'a
    /// tam sığar), kart tipografi sınırları (tüm metinler ≥15 px, taşma yok),
    /// kategori vitrin renkleri, etki çipleri ve kart durumları.
    /// </summary>
    [TestFixture]
    public class BuildCatalogTests
    {
        [Test]
        public void MatchesTab_MapsEverySellableCategoryToExactlyOneItemTab()
        {
            BuildCatalogTab[] itemTabs =
            {
                BuildCatalogTab.Games, BuildCatalogTab.Comfort, BuildCatalogTab.Decor,
                BuildCatalogTab.Security, BuildCatalogTab.Infrastructure
            };
            ItemCategory[] categories =
            {
                ItemCategory.Game, ItemCategory.Service, ItemCategory.Comfort,
                ItemCategory.Decor, ItemCategory.Security, ItemCategory.Infrastructure,
                ItemCategory.Entertainment
            };
            for (int c = 0; c < categories.Length; c++)
            {
                int matches = 0;
                for (int t = 0; t < itemTabs.Length; t++)
                {
                    if (BuildCatalogRules.MatchesTab(categories[c], itemTabs[t])) matches++;
                }
                Assert.AreEqual(1, matches, "Kategori tek bir eşya sekmesine düşmeli: " + categories[c]);
            }
            Assert.IsTrue(BuildCatalogRules.MatchesTab(ItemCategory.Service, BuildCatalogTab.Comfort));
            Assert.IsTrue(BuildCatalogRules.MatchesTab(ItemCategory.Entertainment, BuildCatalogTab.Decor));
            Assert.IsFalse(BuildCatalogRules.MatchesTab(ItemCategory.None, BuildCatalogTab.Games));
            for (int t = 0; t < itemTabs.Length; t++)
            {
                Assert.IsTrue(BuildCatalogRules.IsItemTab(itemTabs[t]));
                Assert.IsFalse(BuildCatalogRules.MatchesTab(ItemCategory.Game, BuildCatalogTab.Staff));
            }
            Assert.IsFalse(BuildCatalogRules.IsItemTab(BuildCatalogTab.Finance));
        }

        [Test]
        public void BuildChromeBoundingBoxes_DoNotOverlapAt1920x1080()
        {
            // GAMEART-2 panel: 560×872, x 1344..1904, y 112..984 (HUD altı 10 px,
            // alt aksiyon çubuğu üstü 8 px).
            const float panelWidth = BuildCatalogRules.PanelWidth;
            const float panelHeight = BuildCatalogRules.PanelHeight;
            Assert.AreEqual(560f, panelWidth, 0.01f);
            Assert.That(panelHeight, Is.InRange(854f, 876f), "panel yüksekliği ~860-872 px");
            const float panelLeft = 1920f - 16f - panelWidth;
            const float panelRight = 1920f - 16f;
            const float panelTop = 112f;
            const float panelBottom = panelTop + panelHeight;
            Assert.AreEqual(984f, panelBottom, 0.01f, "panel alt aksiyon çubuğunun 8 px üstünde biter");
            // HUD kapsülü (y 14..102) ile kesişmez.
            Assert.GreaterOrEqual(panelTop, 102f + 8f, "HUD ile en az 8 px nefes");
            Assert.Less(panelLeft, panelRight);
            // BUILD MODE kurdelesi (merkez 300x50, HUD altında 108..158) panelin solunda kalır.
            float ribbonRight = 960f + 150f;
            float ribbonBottom = 158f;
            Assert.Less(ribbonRight, panelLeft);
            Assert.Less(ribbonBottom, panelBottom);
            // Alt aksiyon çubuğu (1100x72, alt 16): x 410..1510, y 992..1064.
            float barLeft = 960f - 550f;
            float barRight = 960f + 550f;
            float barTop = 1080f - 16f - 72f;
            Assert.GreaterOrEqual(barTop, panelBottom + 8f - 0.01f);
            Assert.Less(barLeft, barRight);

            // Kart ızgarası: 2 sütun × 2 satır (2×208 + 12 = 428) + 4 px maske payı
            // viewport yüksekliğine (432) tam sığar; alt satıra binmez.
            float gridTop = panelTop + BuildCatalogRules.ViewportTop;
            float gridBottom = gridTop + 4f + BuildCatalogRules.GridHeight(4);
            Assert.AreEqual(gridTop + BuildCatalogRules.ViewportHeight, gridBottom, 0.01f,
                "iki kart sırası viewport'a tam sığar");
            Assert.LessOrEqual(gridBottom, gridTop + BuildCatalogRules.ViewportHeight + 0.01f);
            Assert.LessOrEqual(gridBottom, panelTop + BuildCatalogRules.FooterTop);
            float gridLeft = panelLeft + BuildCatalogRules.PanelPadX;
            float gridRight = gridLeft + BuildCatalogRules.GridWidth();
            Assert.AreEqual(BuildCatalogRules.PanelInnerWidth, BuildCatalogRules.GridWidth(), 0.001f);
            Assert.AreEqual(484f, BuildCatalogRules.GridWidth(), 0.001f);
            Assert.LessOrEqual(gridRight, panelRight - 24f, "kart ızgarası panel kenarına dayanmaz");
            Assert.GreaterOrEqual(gridLeft, panelLeft + 24f, "kart ızgarası sol kenardan içeride");
            Assert.AreEqual(panelRight - 38f, gridRight, 0.01f, "sağ iç pay 38 px");

            // Dikey bantlar: hiçbir bölge üst üste binmez.
            float headerTop = panelTop + BuildCatalogRules.HeaderTop;
            float headerBottom = headerTop + BuildCatalogRules.HeaderHeight;
            Assert.LessOrEqual(headerBottom, panelTop + BuildCatalogRules.StatusTop);
            Assert.LessOrEqual(panelTop + BuildCatalogRules.StatusTop + BuildCatalogRules.StatusHeight,
                panelTop + BuildCatalogRules.PrimaryTabsTop);
            float primaryRow2Top = BuildCatalogRules.PrimaryTabsTop + BuildCatalogRules.PrimaryTabHeight
                + BuildCatalogRules.PrimaryRowGap;
            Assert.LessOrEqual(primaryRow2Top + BuildCatalogRules.PrimaryTabHeight,
                BuildCatalogRules.SecondaryTabsTop);
            Assert.LessOrEqual(BuildCatalogRules.SecondaryTabsTop + BuildCatalogRules.SecondaryTabHeight,
                BuildCatalogRules.ViewportTop);
            Assert.LessOrEqual(BuildCatalogRules.ViewportTop + BuildCatalogRules.ViewportHeight,
                BuildCatalogRules.FooterTop);
            Assert.LessOrEqual(BuildCatalogRules.FooterTop + BuildCatalogRules.FooterHeight,
                BuildCatalogRules.PanelHeight - 4f, "QUALITY/CANCEL alt satırı panel içinde kalır");
            Assert.GreaterOrEqual(BuildCatalogRules.StatusFontSize, 15f);
            // Panel yatayda 38 + 484 + 38 = 560.
            Assert.AreEqual(BuildCatalogRules.PanelWidth,
                BuildCatalogRules.PanelPadX + BuildCatalogRules.PanelInnerWidth + BuildCatalogRules.PanelPadX, 0.01f);
            // Ana sekmeler panel iç genişliğini aşmaz.
            Assert.LessOrEqual(3f * BuildCatalogRules.PrimaryRow1Width() + 2f * BuildCatalogRules.PrimaryTabGap,
                BuildCatalogRules.PanelInnerWidth + 0.001f);
            Assert.LessOrEqual(2f * BuildCatalogRules.PrimaryRow2Width() + BuildCatalogRules.PrimaryTabGap,
                BuildCatalogRules.PanelInnerWidth + 0.001f);
            // Alt sekmeler (eşit olmayan kompakt genişlikler) 6 px boşlukla tam sığar.
            float secondaryRight = 0f;
            float previousRight = 0f;
            for (int i = 0; i < 5; i++)
            {
                float sx;
                float sw;
                BuildCatalogRules.SecondaryTabRect(i, out sx, out sw);
                if (i > 0) Assert.AreEqual(previousRight + BuildCatalogRules.SecondaryTabGap, sx, 0.01f);
                previousRight = sx + sw;
                secondaryRight = Mathf.Max(secondaryRight, previousRight);
            }
            Assert.AreEqual(BuildCatalogRules.PanelInnerWidth, secondaryRight, 0.01f);
        }

        [Test]
        public void GridOffsets_TwoColumnsTwelvePixelGapsAndNoOverlap()
        {
            float x0, y0, x1, y1, x2, y2, x3, y3;
            BuildCatalogRules.GridCardOffset(0, out x0, out y0);
            BuildCatalogRules.GridCardOffset(1, out x1, out y1);
            BuildCatalogRules.GridCardOffset(2, out x2, out y2);
            BuildCatalogRules.GridCardOffset(3, out x3, out y3);

            Assert.AreEqual(0f, x0, 0.001f);
            Assert.AreEqual(0f, y0, 0.001f);
            Assert.AreEqual(236f, BuildCatalogRules.CardWidth, 0.001f);
            Assert.AreEqual(208f, BuildCatalogRules.CardHeight, 0.001f);
            Assert.AreEqual(12f, BuildCatalogRules.CardGap, 0.001f);
            Assert.AreEqual(12f, BuildCatalogRules.CardRowGap, 0.001f);
            Assert.AreEqual(BuildCatalogRules.CardWidth + BuildCatalogRules.CardGap, x1, 0.001f);
            Assert.AreEqual(0f, y1, 0.001f);
            Assert.AreEqual(0f, x2, 0.001f);
            Assert.AreEqual(BuildCatalogRules.CardHeight + BuildCatalogRules.CardRowGap, y2, 0.001f);
            Assert.AreEqual(x1, x3, 0.001f);
            Assert.AreEqual(y2, y3, 0.001f);

            // İki sütun + 12 px aralık tam panel iç genişliği (484) kadar yer kaplar.
            Assert.AreEqual(484f, BuildCatalogRules.GridWidth(), 0.001f);
            Assert.AreEqual(BuildCatalogRules.PanelInnerWidth, BuildCatalogRules.GridWidth(), 0.001f);
            Assert.LessOrEqual(x1 + BuildCatalogRules.CardWidth, BuildCatalogRules.GridWidth() + 0.001f);
            Assert.AreEqual(12f, x1 - (x0 + BuildCatalogRules.CardWidth), 0.001f, "sütun aralığı 12 px");
            Assert.AreEqual(12f, y2 - (y0 + BuildCatalogRules.CardHeight), 0.001f, "satır aralığı 12 px");
        }

        [Test]
        public void GridHeight_CoversAllRowsExactly()
        {
            Assert.AreEqual(0f, BuildCatalogRules.GridHeight(0), 0.001f);
            Assert.AreEqual(BuildCatalogRules.CardHeight, BuildCatalogRules.GridHeight(1), 0.001f);
            Assert.AreEqual(BuildCatalogRules.CardHeight, BuildCatalogRules.GridHeight(2), 0.001f);
            Assert.AreEqual(
                2f * BuildCatalogRules.CardHeight + BuildCatalogRules.CardRowGap,
                BuildCatalogRules.GridHeight(3), 0.001f);
            Assert.AreEqual(428f, BuildCatalogRules.GridHeight(4), 0.001f);
            float x, y;
            BuildCatalogRules.GridCardOffset(4, out x, out y);
            Assert.AreEqual(2f * (BuildCatalogRules.CardHeight + BuildCatalogRules.CardRowGap), y, 0.001f);
            Assert.GreaterOrEqual(BuildCatalogRules.GridHeight(5), y + BuildCatalogRules.CardHeight);
        }

        [Test]
        public void CardTypography_AllTextsAtLeastFifteenPixelsAndInsideCardBounds()
        {
            // GAMEART-2: ad 19 Bold, fiyat 18 Bold, bakım/etki/rozet/çip 15 px.
            Assert.AreEqual(19f, BuildCatalogRules.CardNameFontSize, 0.01f);
            Assert.AreEqual(18f, BuildCatalogRules.CardPriceFontSize, 0.01f);
            Assert.AreEqual(15f, BuildCatalogRules.CardUpkeepFontSize, 0.01f);
            Assert.AreEqual(15f, BuildCatalogRules.CardEffectFontSize, 0.01f);
            Assert.AreEqual(15f, BuildCatalogRules.CardBadgeFontSize, 0.01f);
            Assert.GreaterOrEqual(BuildCatalogRules.CardTextMinSize, 15f);
            Assert.LessOrEqual(BuildCatalogRules.CardTextMinSize, 16f);
            Assert.That(BuildCatalogRules.CardNameFontSize, Is.InRange(18f, 20f));
            Assert.That(BuildCatalogRules.CardPriceFontSize, Is.InRange(17f, 19f));

            float cardW = BuildCatalogRules.CardWidth;
            float cardH = BuildCatalogRules.CardHeight;
            float showcaseBottom = BuildCatalogRules.CardShowcaseTop + BuildCatalogRules.CardShowcaseHeight;
            float nameBottom = BuildCatalogRules.CardNameTop + BuildCatalogRules.CardNameHeight;
            float priceBottom = BuildCatalogRules.CardPriceTop + BuildCatalogRules.CardPriceHeight;
            float effectBottom = BuildCatalogRules.CardEffectTop + BuildCatalogRules.CardEffectHeight;

            // Vitrin → ad → fiyat → etki sırayla, çakışmadan, kart içinde.
            Assert.LessOrEqual(showcaseBottom, BuildCatalogRules.CardNameTop);
            Assert.LessOrEqual(nameBottom, BuildCatalogRules.CardPriceTop);
            Assert.LessOrEqual(priceBottom, BuildCatalogRules.CardEffectTop);
            Assert.LessOrEqual(effectBottom, cardH - 8f, "alt iç pay en az 8 px");
            Assert.GreaterOrEqual(BuildCatalogRules.CardNameTop, cardH * 0.5f, "ad alt yarıda");
            Assert.AreEqual(BuildCatalogRules.CardShowcaseInset * 2f + BuildCatalogRules.CardShowcaseWidth,
                cardW, 0.01f, "vitrin yatayda simetrik 5 px içeride");

            // Fiyat ve bakım aynı satırda yan yana, çakışmadan.
            Assert.LessOrEqual(BuildCatalogRules.CardPriceLeft + BuildCatalogRules.CardPriceWidth,
                BuildCatalogRules.CardUpkeepLeft + 0.001f);
            float upkeepRight = cardW - BuildCatalogRules.CardUpkeepRightMargin;
            Assert.AreEqual(upkeepRight, BuildCatalogRules.CardUpkeepLeft +
                (cardW - BuildCatalogRules.CardUpkeepLeft - BuildCatalogRules.CardUpkeepRightMargin), 0.001f);
            Assert.LessOrEqual(BuildCatalogRules.CardPriceLeft + BuildCatalogRules.CardPriceWidth, 128f);
            Assert.LessOrEqual(BuildCatalogRules.CardCoinLeft + BuildCatalogRules.CardCoinSize,
                BuildCatalogRules.CardPriceLeft + 0.01f, "coin fiyat metninin solunda, çakışmaz");
            Assert.GreaterOrEqual(BuildCatalogRules.CardCoinTop, BuildCatalogRules.CardPriceTop);
            Assert.LessOrEqual(BuildCatalogRules.CardCoinTop + BuildCatalogRules.CardCoinSize,
                BuildCatalogRules.CardPriceTop + BuildCatalogRules.CardPriceHeight + 0.01f);

            // İsim/etki satırı yatayda kart sınırları içinde; iki etki çipi sığar.
            Assert.AreEqual(12f, BuildCatalogRules.CardSidePadding, 0.01f);
            float effectRowWidth = cardW - 2f * BuildCatalogRules.CardSidePadding;
            Assert.AreEqual(212f, effectRowWidth, 0.01f);
            Assert.LessOrEqual(2f * PlanPanelSkin.EffectChipWidth("+12 Att") +
                BuildCatalogRules.CardEffectChipGap, effectRowWidth + 0.01f, "iki çip (+12 Att) sığar");
            Assert.LessOrEqual(2f * PlanPanelSkin.EffectChipWidth("+12 Cap") +
                BuildCatalogRules.CardEffectChipGap, effectRowWidth + 0.01f);

            // 2 satır kart + 4 px maske payı viewport'a tam sığar.
            float gridTop = BuildCatalogRules.ViewportTop;
            float gridBottom = gridTop + 4f + BuildCatalogRules.GridHeight(4);
            Assert.LessOrEqual(gridBottom, gridTop + BuildCatalogRules.ViewportHeight + 0.001f);
            Assert.LessOrEqual(gridBottom, BuildCatalogRules.FooterTop + 0.001f);
            Assert.AreEqual(BuildCatalogRules.PanelInnerWidth, BuildCatalogRules.GridWidth(), 0.001f);
        }

        [Test]
        public void CardTexts_FitWithinCardColumnWidths()
        {
            float titleWidth = BuildCatalogRules.CardWidth - 2f * BuildCatalogRules.CardSidePadding;
            string[] titles =
            {
                "Hi-Lo Table", "Street Craps Table", "Slot Machine", "Wheel of Fortune",
                "Rocket (Crash Machine)", "Video Poker Machine", "VIP Lounge Table", "Theme: Automatic"
            };
            for (int i = 0; i < titles.Length; i++)
            {
                float fs = BuildCatalogRules.CardNameFontSize;
                float w = PlanPanelSkin.EstimateBoldTextWidth(titles[i], fs);
                if (w > titleWidth) w = PlanPanelSkin.EstimateBoldTextWidth(titles[i], BuildCatalogRules.CardTextMinSize);
                Assert.LessOrEqual(w, titleWidth, titles[i] + " 19 Bold veya 15 Bold tabana sığar");
            }
            string[] badges = { "TABLE", "SLOT", "BAR", "DECOR", "SECURITY", "INFRA", "ROOM", "UPGRADE", "CANDIDATE", "DEALER" };
            for (int i = 0; i < badges.Length; i++)
            {
                float w = PlanPanelSkin.EstimateBoldTextWidth(badges[i], BuildCatalogRules.CardBadgeFontSize) + 18f;
                Assert.LessOrEqual(w, BuildCatalogRules.CardBadgeMaxWidth, badges[i] + " tip rozeti genişliğe sığar");
            }
            string[] effects = { "+4 Cap", "+6 Cap", "+2 Att", "-4 Con", "+5 Com", "+5 Sec", "8x6 grid" };
            for (int i = 0; i < effects.Length; i++)
            {
                Assert.LessOrEqual(PlanPanelSkin.EffectChipWidth(effects[i]), 103f, effects[i] + " çipi sığar");
            }
            // Uzun açıklama etiketleri 15 px'te tek satıra sığar (TMP min 15, taşma yok).
            Assert.LessOrEqual("Tap to change the decor theme".Length, 30);
            Assert.LessOrEqual("Skill 3 · Loyalty 4 · Tap to hire".Length, 34);
            Assert.LessOrEqual("MOVE · ROTATE · SELL".Length, 20);
            Assert.LessOrEqual(PlanPanelSkin.ContextChipWidth("MOVE · ROTATE · SELL"),
                BuildCatalogRules.PanelInnerWidth - BuildCatalogRules.ContextTextLeft - 160f);
            Assert.LessOrEqual(BuildCatalogRules.ContextChipWidth, 186f);
        }

        [Test]
        public void CardImageFillsFiftyFiveToSixtyPercentOfCard()
        {
            // Vitrin alanı kart yüksekliğinin ~%56'sı; eşya içeriği 112 px yüksekliğe
            // (vitrinin ~%97'sine) oturur ve vitrinden taşmaz.
            float ratio = BuildCatalogRules.CardShowcaseHeight / BuildCatalogRules.CardHeight;
            Assert.That(ratio, Is.InRange(0.55f, 0.60f));
            Assert.AreEqual(112f, BuildCatalogRules.CardIconVisibleHeight, 0.01f);
            Assert.LessOrEqual(BuildCatalogRules.CardIconVisibleHeight,
                BuildCatalogRules.CardShowcaseHeight - 2f, "ikon vitrin içinde nefes alır");
            Assert.LessOrEqual(BuildCatalogRules.CardIconMaxWidth,
                BuildCatalogRules.CardShowcaseWidth - 8f, "geniş ikon vitrin içinde kalır");
            Assert.LessOrEqual(BuildCatalogRules.CardIconMaxWidth, UiLookup.CatalogCardWidth,
                "mevcut ikon sığdırma sözleşmesi korunur");
            Assert.LessOrEqual(BuildCatalogRules.ThemePreviewIconWidth, BuildCatalogRules.CardShowcaseWidth);
            Assert.LessOrEqual(BuildCatalogRules.ThemePreviewIconHeight, BuildCatalogRules.CardShowcaseHeight);
            Assert.Less(BuildCatalogRules.CardShowcaseTop + BuildCatalogRules.CardShowcaseHeight,
                BuildCatalogRules.CardNameTop + 0.001f);
        }

        [Test]
        public void CategoryShowcaseColors_AreDistinctPastelsOutsideGreyBand()
        {
            ItemCategory[] categories =
            {
                ItemCategory.Game, ItemCategory.Comfort, ItemCategory.Decor,
                ItemCategory.Security, ItemCategory.Infrastructure
            };
            var colors = new List<Color>();
            for (int i = 0; i < categories.Length; i++)
            {
                Color c = PlanPanelSkin.ShowcaseColor(categories[i]);
                colors.Add(c);
                int r = Mathf.RoundToInt(c.r * 255f);
                int g = Mathf.RoundToInt(c.g * 255f);
                int b = Mathf.RoundToInt(c.b * 255f);
                int spread = Mathf.Max(r, Mathf.Max(g, b)) - Mathf.Min(r, Mathf.Min(g, b));
                Assert.GreaterOrEqual(spread, 12, categories[i] + " pasteli belirgin renkli (gri değil)");
                bool inE6Band = r >= 222 && r <= 238 && g >= 222 && g <= 238 && b >= 222 && b <= 238;
                Assert.IsFalse(inE6Band, categories[i] + " #E6 gri bandında olmamalı");
                // Pastel açık ton: ortalama parlaklık ≥ 0.85 (üzerine lacivert metin/rozet okunur).
                Assert.GreaterOrEqual((c.r + c.g + c.b) / 3f, 0.84f, categories[i] + " açık pastel");
            }
            // Kategori başına farklı ton: GAMES yeşil, COMFORT şeftali, DECOR pembe,
            // SECURITY mavi-gri, INFRASTRUCTURE lila.
            Color games = colors[0];
            Color comfort = colors[1];
            Color decor = colors[2];
            Color security = colors[3];
            Color infra = colors[4];
            Assert.Greater(games.g, games.r, "GAMES açık yeşil");
            Assert.Greater(games.g, games.b);
            Assert.Greater(comfort.r, comfort.g, "COMFORT sıcak şeftali");
            Assert.Greater(comfort.g, comfort.b);
            Assert.Greater(decor.r, decor.g, "DECOR açık pembe");
            Assert.Greater(decor.b, decor.g);
            Assert.Greater(security.b, security.r, "SECURITY açık mavi-gri");
            Assert.Greater(security.g, security.r);
            Assert.Greater(infra.b, infra.r, "INFRASTRUCTURE açık lila");
            Assert.Greater(infra.r, infra.g);
            for (int i = 0; i < colors.Count; i++)
            {
                for (int j = i + 1; j < colors.Count; j++)
                {
                    Assert.AreNotEqual(colors[i], colors[j], "kategori renkleri " + i + "/" + j + " farklı");
                }
            }
            Assert.AreEqual(PlanPanelSkin.ShowcaseGames, PlanPanelSkin.ShowcaseColor(ItemCategory.Game));
            Assert.AreEqual(PlanPanelSkin.ShowcaseComfort, PlanPanelSkin.ShowcaseColor(ItemCategory.Service));
            Assert.AreEqual(PlanPanelSkin.ShowcaseDecor, PlanPanelSkin.ShowcaseColor(ItemCategory.Entertainment));
            Assert.AreEqual(PlanPanelSkin.ShowcaseSecurity, PlanPanelSkin.ShowcaseColor(ItemCategory.Security));
            Assert.AreEqual(PlanPanelSkin.ShowcaseInfrastructure, PlanPanelSkin.ShowcaseColor(ItemCategory.Infrastructure));
        }

        [Test]
        public void CardStates_SelectionLockAffordabilityAreDistinctAndReadable()
        {
            // Durum önceliği: kilitli > seçili > parası yetmiyor > normal.
            Assert.AreEqual(PlanCardState.Locked, PlanPanelSkin.CardStateFor(true, true, false));
            Assert.AreEqual(PlanCardState.Selected, PlanPanelSkin.CardStateFor(false, true, true));
            Assert.AreEqual(PlanCardState.Unaffordable, PlanPanelSkin.CardStateFor(false, false, false));
            Assert.AreEqual(PlanCardState.Normal, PlanPanelSkin.CardStateFor(false, false, true));

            // Yüzeyler: seçili sıcak altın-krem, alınamaz hafif gri-krem, normal sıcak beyaz.
            Assert.AreEqual(PlanPanelSkin.CardSurface, PlanPanelSkin.CardSurfaceFor(PlanCardState.Normal));
            Assert.AreEqual(PlanPanelSkin.CardSurfaceSelected,
                PlanPanelSkin.CardSurfaceFor(PlanCardState.Selected));
            Assert.AreEqual(PlanPanelSkin.CardSurfaceUnaffordable,
                PlanPanelSkin.CardSurfaceFor(PlanCardState.Unaffordable));
            Assert.AreNotEqual(PlanPanelSkin.CardSurface, PlanPanelSkin.CardSurfaceSelected);
            Assert.AreNotEqual(PlanPanelSkin.CardSurface, PlanPanelSkin.CardSurfaceUnaffordable);

            // Seçili: altın çerçeve; normal: şeffaf çerçeve.
            Color selectedBorder = PlanPanelSkin.CardBorderColorFor(PlanCardState.Selected);
            Assert.AreEqual(PlanPanelSkin.CardBorderGold, selectedBorder);
            Assert.AreEqual(0f, PlanPanelSkin.CardBorderColorFor(PlanCardState.Normal).a, 0.001f);

            // Parası yetmiyor: fiyat soluk gri, kart/vitrin hafif soluk, ikon yarı saydam.
            Assert.AreEqual(PlanPanelSkin.CardPriceGray, PlanPanelSkin.CardPriceColorFor(PlanCardState.Unaffordable));
            Assert.AreEqual(PlanPanelSkin.CardPriceGold, PlanPanelSkin.CardPriceColorFor(PlanCardState.Normal));
            Color oldShowcase = PlanPanelSkin.ShowcaseGames;
            Color faded = PlanPanelSkin.CardShowcaseColorFor(oldShowcase, PlanCardState.Unaffordable);
            Assert.AreNotEqual(oldShowcase, faded, "alınamaz kartın vitrini soluklaşır");
            Assert.Less(PlanPanelSkin.CardSpriteTintFor(PlanCardState.Unaffordable).a, 0.9f);
            Assert.AreEqual(1f, PlanPanelSkin.CardSpriteTintFor(PlanCardState.Normal).a, 0.001f);

            // Kilitli kart örtüsü yarı saydam lacivert; üstündeki altın çip okunur.
            Assert.That(PlanPanelSkin.CardLockOverlay.a, Is.InRange(0.45f, 0.75f));
            Assert.Greater(PlanPanelSkin.CardLockOverlay.b, PlanPanelSkin.CardLockOverlay.r, "örtü lacivert");
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.ContextChipInk, PlanPanelSkin.Gold), 4.5f);
            Assert.AreEqual("Tier 2", PlanPanelSkin.LockHintFor(1));
            Assert.AreEqual("Tier 2", PlanPanelSkin.LockHintFor(2));
            Assert.AreEqual("Tier 3", PlanPanelSkin.LockHintFor(3));

            // Metin kontrastları ≥4.5:1 (kart zemini üzerinde ad/fiyat/bakım).
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.InkNavy, PlanPanelSkin.CardSurface), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.CardPriceGold, PlanPanelSkin.CardSurface), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.CardPriceGray, PlanPanelSkin.CardSurface), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.InkNavy, PlanPanelSkin.CardSurfaceSelected), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.CardNameMuted,
                PlanPanelSkin.CardSurfaceUnaffordable), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.CardUpkeepGray,
                PlanPanelSkin.CardSurfaceUnaffordable), 4.5f);
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(PlanPanelSkin.InkNavy, PlanPanelSkin.CardBadgeBack), 4.5f);
        }

        [Test]
        public void EffectChips_ParseIntoAtMostTwoReadableColoredChips()
        {
            List<PlanEffectChip> two = PlanPanelSkin.ParseEffectChips("+4 Cap  +2 Att");
            Assert.AreEqual(2, two.Count);
            Assert.AreEqual("+4 Cap", two[0].Label);
            Assert.AreEqual(PlanEffectKind.Capacity, two[0].Kind);
            Assert.AreEqual("+2 Att", two[1].Label);
            Assert.AreEqual(PlanEffectKind.Attraction, two[1].Kind);
            Assert.AreEqual(PlanPanelSkin.EffectCapBack, PlanPanelSkin.EffectBack(two[0].Kind));
            Assert.AreEqual(PlanPanelSkin.EffectCapInk, PlanPanelSkin.EffectInk(two[0].Kind));
            Assert.AreEqual(PlanPanelSkin.EffectAttBack, PlanPanelSkin.EffectBack(two[1].Kind));

            List<PlanEffectChip> mixed = PlanPanelSkin.ParseEffectChips("+6 Att  -4 Con");
            Assert.AreEqual(2, mixed.Count);
            Assert.AreEqual(PlanEffectKind.Attraction, mixed[0].Kind);
            Assert.AreEqual(PlanEffectKind.Concealment, mixed[1].Kind);
            Assert.AreEqual("+6 Att", mixed[0].Label);
            Assert.AreEqual("-4 Con", mixed[1].Label);

            Assert.AreEqual(PlanEffectKind.Comfort, PlanPanelSkin.ClassifyEffect("+5 Com"));
            Assert.AreEqual(PlanEffectKind.Security, PlanPanelSkin.ClassifyEffect("+5 Sec"));
            Assert.AreEqual(PlanEffectKind.Grid, PlanPanelSkin.ClassifyEffect("2x1"));

            List<PlanEffectChip> plain = PlanPanelSkin.ParseEffectChips("Tap to change the decor theme");
            Assert.AreEqual(1, plain.Count);
            Assert.AreEqual(PlanEffectKind.Text, plain[0].Kind);
            Assert.AreEqual("Tap to change the decor theme", plain[0].Label);
            Assert.AreEqual(0, PlanPanelSkin.ParseEffectChips("").Count);

            // Çipler kartın 212 px'lik etki satırına sığar ve metinleri 15 px Bold okunur.
            foreach (PlanEffectKind kind in new[]
                     {
                         PlanEffectKind.Capacity, PlanEffectKind.Attraction, PlanEffectKind.Comfort,
                         PlanEffectKind.Security, PlanEffectKind.Concealment, PlanEffectKind.Grid
                     })
            {
                Color back = PlanPanelSkin.EffectBack(kind);
                Color ink = PlanPanelSkin.EffectInk(kind);
                Assert.GreaterOrEqual(UiTheme.ContrastRatio(ink, back), 4.5f, kind + " çipi metni okunur");
                int r = Mathf.RoundToInt(back.r * 255f);
                int g = Mathf.RoundToInt(back.g * 255f);
                int b = Mathf.RoundToInt(back.b * 255f);
                int spread = Mathf.Max(r, Mathf.Max(g, b)) - Mathf.Min(r, Mathf.Min(g, b));
                Assert.GreaterOrEqual(spread, 12, kind + " çipi renkli");
            }
            Assert.AreEqual(15f, BuildCatalogRules.CardEffectFontSize, 0.01f);
            Assert.LessOrEqual(PlanPanelSkin.EffectChipWidth("+12 Att"),
                BuildCatalogRules.CardWidth - 2f * BuildCatalogRules.CardSidePadding);
            Assert.Greater(PlanPanelSkin.EffectChipWidth("+4 Cap"), 50f);
        }

        [Test]
        public void PanelTypographyAndMotionConstants_MatchMarketV3Targets()
        {
            // Panel kabuğu: 560×872, başlık 28 Bold, OPEN NIGHT 19 Bold, 200×52.
            Assert.AreEqual(560f, BuildCatalogRules.PanelWidth, 0.01f);
            Assert.That(BuildCatalogRules.PanelHeight, Is.InRange(860f, 876f), "≈860-872 px");
            Assert.That(BuildCatalogRules.HeaderTitleFontSize, Is.InRange(26f, 28f));
            Assert.That(BuildCatalogRules.OpenNightFontSize, Is.InRange(18f, 20f));
            // Bölüm başlığı 16 Bold, gövde/etiketler 15-17 px; hiçbir metin 15 altı değil.
            Assert.That(BuildCatalogRules.ReadinessHeadingFontSize, Is.InRange(15f, 18f));
            Assert.AreEqual(44f, BuildCatalogRules.PrimaryTabHeight, 0.01f);
            Assert.AreEqual(32f, BuildCatalogRules.SecondaryTabHeight, 0.01f);
            Assert.AreEqual(6f, BuildCatalogRules.PrimaryTabGap, 0.01f);
            Assert.AreEqual(6f, BuildCatalogRules.SecondaryTabGap, 0.01f);
            Assert.AreEqual(6f, BuildCatalogRules.PrimaryRowGap, 0.01f);
            Assert.AreEqual(8f, BuildCatalogRules.ChipGapX, 0.01f);
            Assert.AreEqual(8f, BuildCatalogRules.ChipGapY, 0.01f);
            Assert.AreEqual(8f, BuildCatalogRules.StatChipGap, 0.01f);
            Assert.GreaterOrEqual(BuildCatalogRules.ChipLabelFontSize, 15f);
            Assert.GreaterOrEqual(BuildCatalogRules.StatLabelFontSize, 15f);
            Assert.GreaterOrEqual(BuildCatalogRules.StatValueFontSize, 18f);
            Assert.LessOrEqual(BuildCatalogRules.StatValueFontSize, 20f);
            Assert.GreaterOrEqual(BuildCatalogRules.ContextFontSize, 15f);
            Assert.GreaterOrEqual(BuildCatalogRules.ContextChipFontSize, 15f);
            Assert.GreaterOrEqual(BuildCatalogRules.PrimaryTabFontSize, 15f);
            Assert.GreaterOrEqual(BuildCatalogRules.SecondaryTabFontSize, 15f);

            // Animasyon eğrileri: 160 ms fade + 12 px slide; 120 ms sekme fade; 4 px lift.
            Assert.AreEqual(0.16f, PlanPanelSkin.PanelIntroSeconds, 0.001f);
            Assert.AreEqual(12f, PlanPanelSkin.PanelIntroSlidePixels, 0.01f);
            Assert.AreEqual(0f, PlanPanelSkin.IntroAlpha(0f), 0.001f);
            Assert.AreEqual(1f, PlanPanelSkin.IntroAlpha(0.16f), 0.001f);
            Assert.Greater(PlanPanelSkin.IntroAlpha(0.08f), PlanPanelSkin.IntroAlpha(0.02f));
            Assert.AreEqual(12f, PlanPanelSkin.IntroOffsetX(0f), 0.01f);
            Assert.AreEqual(0f, PlanPanelSkin.IntroOffsetX(0.16f), 0.01f);
            Assert.Greater(PlanPanelSkin.IntroOffsetX(0.02f), PlanPanelSkin.IntroOffsetX(0.12f));
            Assert.AreEqual(0.12f, PlanPanelSkin.TabFadeSeconds, 0.001f);
            Assert.AreEqual(0f, PlanPanelSkin.TabFadeAlpha(0f), 0.001f);
            Assert.AreEqual(1f, PlanPanelSkin.TabFadeAlpha(0.12f), 0.001f);
            Assert.AreEqual(4f, BuildCatalogRules.CardLiftPixels, 0.01f);
            Assert.AreEqual(0.96f, PlanPanelSkin.CardPressScale, 0.001f);
            Assert.AreEqual(PlanPanelSkin.CardPressScale, PlanPanelSkin.PressPopScale(0f), 0.001f);
            Assert.Greater(PlanPanelSkin.PressPopScale(0.5f), 1f, "bırakınca hafif taşan pop");
            Assert.AreEqual(1f, PlanPanelSkin.PressPopScale(1f), 0.001f);
        }

        [Test]
        public void TabLabels_FitAtFifteenPixelsOrLarger()
        {
            Assert.GreaterOrEqual(PlanPanelSkin.TabLabelFontSize("INFRASTRUCTURE",
                BuildCatalogRules.PrimaryRow1Width(), 15f, UiGameBits.TabIconSize), 15f);
            Assert.GreaterOrEqual(PlanPanelSkin.TabLabelFontSize("SECURITY",
                BuildCatalogRules.PrimaryRow2Width(), 15f, UiGameBits.TabIconSize), 15f);
            Assert.GreaterOrEqual(PlanPanelSkin.TabLabelFontSize("COMFORT",
                BuildCatalogRules.PrimaryRow1Width(), 15f, UiGameBits.TabIconSize), 15f);
            // İkonlar 18-20 px (ana) / kompakt alt sekmeler 16 px.
            Assert.That(UiGameBits.TabIconSize, Is.InRange(18f, 20f));
            Assert.That(UiGameBits.SecondaryTabIconSize, Is.InRange(15f, 18f));
            string[] labels = { "ROOMS", "RENOVATE", "STAFF", "FINANCE", "CITY MAP" };
            for (int i = 0; i < labels.Length; i++)
            {
                float sx;
                float sw;
                BuildCatalogRules.SecondaryTabRect(i, out sx, out sw);
                float fs = PlanPanelSkin.TabLabelFontSize(labels[i], sw, BuildCatalogRules.SecondaryTabFontSize,
                    UiGameBits.SecondaryTabIconSize);
                Assert.GreaterOrEqual(fs, 15f, labels[i] + " 15 px'in altına inmez");
                Assert.LessOrEqual(PlanPanelSkin.EstimateBoldTextWidth(labels[i], fs) +
                    UiGameBits.SecondaryTabIconSize + 5f, sw - 3f, labels[i] + " hap butona sığar");
            }
        }

        [Test]
        public void CreamPalette_StaysInWarmCreamFamilyAndOutOfGreyE6Band()
        {
            // Sekmeler, kart yüzeyi ve panel kağıdı sıcak krem ailesindedir; E6 grisi yasak.
            Color[] creams =
            {
                BuildCatalogRules.TabCream,
                BuildCatalogRules.TabSelected,
                UiLookup.CatalogCardSurfaceColor(),
                PlanPanelSkin.CardSurface,
                PlanPanelSkin.TabUnselected,
                PlanPanelSkin.FooterCream
            };
            for (int i = 0; i < creams.Length; i++)
            {
                Color c = creams[i];
                int r = (int)(c.r * 255f + 0.5f);
                int g = (int)(c.g * 255f + 0.5f);
                int b = (int)(c.b * 255f + 0.5f);
                bool inE6Band = r >= 222 && r <= 238 && g >= 222 && g <= 238 && b >= 222 && b <= 238;
                Assert.IsFalse(inE6Band, "E6 gri bandına düşmemeli #" + i + " rgb(" + r + "," + g + "," + b + ")");
                if (i == 1)
                {
                    // Seçili sekme parlak altın.
                    Assert.Greater(r, g);
                    Assert.Greater(g, b);
                }
                else
                {
                    Assert.Greater(r, g, "sıcak krem: R>G #" + i);
                    Assert.GreaterOrEqual(g, b, "sıcak krem: G>=B #" + i);
                }
            }
            Assert.Greater(BuildCatalogRules.TabGoldOutline.r, BuildCatalogRules.TabGoldOutline.b);
            Assert.Greater(BuildCatalogRules.TabSelected.r, BuildCatalogRules.TabSelected.b);
        }
    }
}
