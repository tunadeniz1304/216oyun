using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using NUnit.Framework;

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
            float gridTop = panelTop + 350f;
            float gridBottom = gridTop + BuildCatalogRules.GridHeight(4);
            Assert.LessOrEqual(gridBottom, panelBottom);
            Assert.LessOrEqual(BuildCatalogRules.GridWidth(), 488f);
            // Sekmeler ve alt bağlam satırı ızgarayla çakışmaz (dikey bantlar ayrık).
            Assert.Less(panelTop + 196f, gridTop);
            Assert.Greater(panelTop + 824f, gridBottom);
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

            // İki sütun tam panel iç genişliği (488) kadar yer kaplar; taşma yok.
            Assert.AreEqual(488f, BuildCatalogRules.GridWidth(), 0.001f);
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
        public void CardTextIsAtLeast22PxAndStaysInsideCardBounds()
        {
            Assert.GreaterOrEqual(UiLookup.CatalogCardTextSize, 22f);
            Assert.GreaterOrEqual(BuildCatalogRules.CardTextMinSize, 22f);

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
        }
    }
}
