using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.RP3
{
    /// <summary>
    /// RP-3 katalog görünümünün saf kuralları: sekme/kategori filtresi,
    /// 2 sütunlu kart ızgarası (eşit boşluk, taşma yok) ve kart tipografi
    /// sınırları (yazılar >= 22 px, kart içinde, çakışma yok).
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
            // RP-3 panel: x 1384..1904, y 116..984 (HUD altı, alt çubuk üstü).
            const float panelLeft = 1920f - 16f - 520f;
            const float panelRight = 1920f - 16f;
            const float panelTop = 116f;
            const float panelBottom = 1080f - 96f;
            // HUD kapsülü (merkez 1032x88 @ y 14..102) ve rozetler ile kesişmez.
            Assert.GreaterOrEqual(panelTop, 102f);
            Assert.Less(panelLeft, panelRight);
            // BUILD MODE kurdelesi (merkez 300x50, HUD altında 108..158) panelin solunda kalır.
            float ribbonLeft = 960f - 150f;
            float ribbonRight = 960f + 150f;
            float ribbonTop = 108f;
            float ribbonBottom = 158f;
            Assert.GreaterOrEqual(ribbonTop, 102f);
            Assert.Less(ribbonRight, panelLeft);
            Assert.Less(ribbonBottom, panelBottom);
            // Alt aksiyon çubuğu (1100x72, alt 16): x 410..1510, y 992..1064; panelin altından sonra başlar.
            float barLeft = 960f - 550f;
            float barRight = 960f + 550f;
            float barTop = 1080f - 16f - 72f;
            float barBottom = 1080f - 16f;
            Assert.GreaterOrEqual(barTop, panelBottom);
            Assert.LessOrEqual(barBottom, 1080f);
            Assert.Less(barLeft, barRight);
            // Kart ızgarası (2 sütun x 2 satır görünür) panel içinde ve alt çubukla kesişmez.
            // FIX-7: görünür alan ViewportTop=366, yükseklik 438; iki kart sırası
            // (2×208 + 12 = 428) + 4 px üst/4 px alt pay ile tam sığar.
            float gridTop = panelTop + BuildCatalogRules.ViewportTop;
            float gridBottom = gridTop + 4f + BuildCatalogRules.GridHeight(4);
            Assert.LessOrEqual(gridBottom, gridTop + BuildCatalogRules.ViewportHeight);
            Assert.LessOrEqual(gridBottom, panelTop + BuildCatalogRules.FooterTop);
            float gridLeft = panelLeft + BuildCatalogRules.PanelPadX;
            float gridRight = gridLeft + BuildCatalogRules.GridWidth();
            Assert.AreEqual(BuildCatalogRules.PanelInnerWidth, BuildCatalogRules.GridWidth(), 0.001f);
            Assert.LessOrEqual(gridRight, panelRight - 24f, "kart ızgarası panel çerçevesine dayanmaz");
            Assert.GreaterOrEqual(gridLeft, panelLeft + 24f, "kart ızgarası sol çerçeveden içeride");

            // FIX-7 dikey bantlar: başlık bandı çerçevenin içinde, hiçbir bölge üst üste binmez.
            float headerTop = panelTop + BuildCatalogRules.HeaderTop;
            float headerBottom = headerTop + BuildCatalogRules.HeaderHeight;
            Assert.GreaterOrEqual(headerTop, panelTop + 32f, "PLAN başlığı üst altın çerçevenin altında");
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
                BuildCatalogRules.PanelHeight - 36f, "DONE/QUALITY satırı alt çerçevenin üstünde kalır");
            Assert.GreaterOrEqual(BuildCatalogRules.StatusFontSize, 16f);
            // 2 sütun hazırlık listesi: sütunlar durum kartı iç genişliğine sığar.
            float statusInner = BuildCatalogRules.PanelInnerWidth - BuildCatalogRules.StatusPadLeft
                - BuildCatalogRules.StatusPadRight;
            Assert.LessOrEqual(2f * BuildCatalogRules.ColLeftWidth() + BuildCatalogRules.StatusColumnGap,
                statusInner + 0.001f);
            // Sekmeler yatayda panel iç genişliğini aşmaz.
            Assert.LessOrEqual(BuildCatalogRules.PanelPadX + BuildCatalogRules.PanelInnerWidth,
                BuildCatalogRules.PanelWidth - BuildCatalogRules.PanelPadX + 0.001f);
            Assert.LessOrEqual(3f * BuildCatalogRules.PrimaryRow1Width() + 2f * BuildCatalogRules.PrimaryTabGap,
                BuildCatalogRules.PanelInnerWidth + 0.001f);
            Assert.LessOrEqual(5f * BuildCatalogRules.SecondaryTabWidth() + 4f * BuildCatalogRules.SecondaryTabGap,
                BuildCatalogRules.PanelInnerWidth + 0.001f);
        }

        [Test]
        public void GridOffsets_TwoColumnsEqualGapsAndNoOverlap()
        {
            float x0, y0, x1, y1, x2, y2, x3, y3;
            BuildCatalogRules.GridCardOffset(0, out x0, out y0);
            BuildCatalogRules.GridCardOffset(1, out x1, out y1);
            BuildCatalogRules.GridCardOffset(2, out x2, out y2);
            BuildCatalogRules.GridCardOffset(3, out x3, out y3);

            Assert.AreEqual(0f, x0, 0.001f);
            Assert.AreEqual(0f, y0, 0.001f);
            Assert.AreEqual(UiLookup.CatalogCardWidth + UiLookup.CatalogCardGap, x1, 0.001f);
            Assert.AreEqual(0f, y1, 0.001f);
            Assert.AreEqual(0f, x2, 0.001f);
            Assert.AreEqual(UiLookup.CatalogCardHeight + UiLookup.CatalogCardRowGap, y2, 0.001f);
            Assert.AreEqual(x1, x3, 0.001f);
            Assert.AreEqual(y2, y3, 0.001f);

            // İki sütun tam panel iç genişliği (464) kadar yer kaplar; taşma yok.
            Assert.AreEqual(464f, BuildCatalogRules.GridWidth(), 0.001f);
            Assert.AreEqual(BuildCatalogRules.PanelInnerWidth, BuildCatalogRules.GridWidth(), 0.001f);
            Assert.LessOrEqual(x1 + UiLookup.CatalogCardWidth, BuildCatalogRules.GridWidth() + 0.001f);
            // Sütun ve satır aralıkları pozitif ve eşit.
            Assert.Greater(x1 - (x0 + UiLookup.CatalogCardWidth), 0f);
            Assert.Greater(y2 - (y0 + UiLookup.CatalogCardHeight), 0f);
        }

        [Test]
        public void GridHeight_CoversAllRowsExactly()
        {
            Assert.AreEqual(0f, BuildCatalogRules.GridHeight(0), 0.001f);
            Assert.AreEqual(UiLookup.CatalogCardHeight, BuildCatalogRules.GridHeight(1), 0.001f);
            Assert.AreEqual(UiLookup.CatalogCardHeight, BuildCatalogRules.GridHeight(2), 0.001f);
            Assert.AreEqual(
                2f * UiLookup.CatalogCardHeight + UiLookup.CatalogCardRowGap,
                BuildCatalogRules.GridHeight(3), 0.001f);
            float x, y;
            BuildCatalogRules.GridCardOffset(4, out x, out y);
            Assert.AreEqual(2f * (UiLookup.CatalogCardHeight + UiLookup.CatalogCardRowGap), y, 0.001f);
            Assert.GreaterOrEqual(BuildCatalogRules.GridHeight(5), y + UiLookup.CatalogCardHeight);
        }

        [Test]
        public void CardTypography_MatchesSixteenToTwentyPixelScaleAndStaysInsideCardBounds()
        {
            // FIX-11 (r10): ad 18-20 px, fiyat/bakım/etki 16-18 px.
            Assert.GreaterOrEqual(UiLookup.CatalogCardTextSize, 18f);
            Assert.LessOrEqual(UiLookup.CatalogCardTextSize, 20f);
            Assert.GreaterOrEqual(UiLookup.CatalogCardPriceSize, 16f);
            Assert.LessOrEqual(UiLookup.CatalogCardPriceSize, 18f);
            Assert.GreaterOrEqual(UiLookup.CatalogCardUpkeepSize, 16f);
            Assert.LessOrEqual(UiLookup.CatalogCardUpkeepSize, 18f);
            Assert.GreaterOrEqual(UiLookup.CatalogCardEffectSize, 16f);
            Assert.LessOrEqual(UiLookup.CatalogCardEffectSize, 18f);
            Assert.GreaterOrEqual(BuildCatalogRules.CardTextMinSize, 16f);
            Assert.LessOrEqual(BuildCatalogRules.CardTextMinSize, 18f);

            float cardW = UiLookup.CatalogCardWidth;
            float cardH = UiLookup.CatalogCardHeight;
            float imageBottom = UiLookup.CatalogCardImageHeight;
            float nameBottom = BuildCatalogRules.CardNameTop + BuildCatalogRules.CardNameHeight;
            float priceBottom = BuildCatalogRules.CardPriceTop + BuildCatalogRules.CardTextHeight;
            float effectBottom = BuildCatalogRules.CardEffectTop + BuildCatalogRules.CardTextHeight;

            // Görsel alanı ile isim çakışmaz; tüm satırlar kart içinde kalır.
            Assert.LessOrEqual(imageBottom, BuildCatalogRules.CardNameTop);
            Assert.LessOrEqual(nameBottom, BuildCatalogRules.CardPriceTop);
            Assert.LessOrEqual(priceBottom, BuildCatalogRules.CardEffectTop);
            Assert.LessOrEqual(effectBottom, cardH);

            // Fiyat ve bakım aynı satırda yan yana, çakışmadan.
            Assert.LessOrEqual(BuildCatalogRules.CardPriceLeft + BuildCatalogRules.CardPriceWidth,
                BuildCatalogRules.CardUpkeepLeft + 0.001f);
            float upkeepRight = cardW - BuildCatalogRules.CardUpkeepRightMargin;
            Assert.Greater(BuildCatalogRules.CardUpkeepLeft, BuildCatalogRules.CardPriceLeft);
            Assert.LessOrEqual(BuildCatalogRules.CardUpkeepLeft, upkeepRight);

            // İsim/etki satırı yatayda kart sınırları içinde.
            Assert.GreaterOrEqual(BuildCatalogRules.CardSidePadding, 0f);
            Assert.LessOrEqual(BuildCatalogRules.CardSidePadding * 2f + 100f, cardW);

            // 2 satır kart + maske payı viewport'a sığar; ızgara panel içinde kalır.
            float gridTop = BuildCatalogRules.ViewportTop;
            float gridBottom = gridTop + 4f + BuildCatalogRules.GridHeight(4);
            Assert.LessOrEqual(gridBottom, gridTop + BuildCatalogRules.ViewportHeight + 0.001f);
            Assert.LessOrEqual(gridBottom, BuildCatalogRules.FooterTop + 0.001f);
            Assert.AreEqual(BuildCatalogRules.PanelInnerWidth, BuildCatalogRules.GridWidth(), 0.001f);
        }

        [Test]
        public void CardImageFillsFiftyFiveToSixtyPercentOfCard()
        {
            // FIX-11 (r10): ürün görseli alanı kart yüksekliğinin ~%55-60'ı;
            // 290 px ikon kutusunda opak içerik (~%38 yükseklik) alanı doldurur.
            float ratio = UiLookup.CatalogCardImageHeight / UiLookup.CatalogCardHeight;
            Assert.GreaterOrEqual(ratio, 0.55f);
            Assert.LessOrEqual(ratio, 0.60f);
            Assert.GreaterOrEqual(UiLookup.CatalogCardIconSize, 260f);
            Assert.GreaterOrEqual(UiLookup.CatalogCardIconSize * 0.38f, UiLookup.CatalogCardImageHeight * 0.9f,
                "ikon opak içeriği görsel alanını doldurur");
            Assert.LessOrEqual(UiLookup.CatalogCardIconSize * 0.54f, UiLookup.CatalogCardWidth);
            Assert.Less(UiLookup.CatalogCardImageHeight, BuildCatalogRules.CardNameTop + 0.001f);
        }

        [Test]
        public void CreamPalette_StaysInWarmCreamFamilyAndOutOfGreyE6Band()
        {
            // FIX-11 (r10 / BUG-R9-09): sekmeler, durum kartı ve katalog zemini
            // ±8 E6 grisine düşmez; sıcak krem ailesindedir (R > G > B, R>=244).
            Color[] creams =
            {
                BuildCatalogRules.TabCream,
                BuildCatalogRules.TabSelected,
                UiLookup.CatalogCardSurfaceColor()
            };
            for (int i = 0; i < creams.Length; i++)
            {
                Color c = creams[i];
                int r = (int)(c.r * 255f + 0.5f);
                int g = (int)(c.g * 255f + 0.5f);
                int b = (int)(c.b * 255f + 0.5f);
                bool inE6Band = r >= 222 && r <= 238 && g >= 222 && g <= 238 && b >= 222 && b <= 238;
                Assert.IsFalse(inE6Band, "E6 gri bandına düşmemeli #" + i + " rgb(" + r + "," + g + "," + b + ")");
                Assert.Greater(r, g, "sıcak krem: R>G #" + i);
                Assert.Greater(g, b, "sıcak krem: G>B #" + i);
            }
            // Sekme çerçevesi altın; seçili sekme parlak altın.
            Assert.Greater(BuildCatalogRules.TabGoldOutline.r, BuildCatalogRules.TabGoldOutline.b);
            Assert.Greater(BuildCatalogRules.TabSelected.r, BuildCatalogRules.TabSelected.b);
        }
    }
}
