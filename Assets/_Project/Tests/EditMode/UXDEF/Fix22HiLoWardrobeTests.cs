using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// FIX-22 (r10): sokak Hi-Lo çuha kompozisyonu (VP10-04: %90 boş yeşil yerine
    /// R-13 düzeni — ipucu şeridi, kart alanı, deste, seçili fiş rafı, ferah aksiyon
    /// düğmeleri) ve gardırop sağ kenar taşması (VP10-08: "Quality: Standard" ve
    /// tüm sağ sütun elemanları panel içinde, sağ iç pay >=24 px; tüm satır
    /// metinleri kesilmeden, yazılar >=16 px, kontrast >=4.5:1).
    /// Saf sabit/rect testleri — sahne açmaz.
    /// </summary>
    [TestFixture]
    public class Fix22HiLoWardrobeTests
    {
        private static void AssertContrast(Color a, Color b, float min, string what)
        {
            float ratio = UiTheme.ContrastRatio(a, b);
            Assert.GreaterOrEqual(ratio, min,
                what + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        private static bool InsideRect(Rect inner, Rect outer)
        {
            const float eps = 0.01f;
            return inner.xMin >= outer.xMin - eps && inner.yMin >= outer.yMin - eps
                && inner.xMax <= outer.xMax + eps && inner.yMax <= outer.yMax + eps;
        }

        private static bool Overlaps(Rect a, Rect b)
        {
            return a.xMin < b.xMax - 0.01f && b.xMin < a.xMax - 0.01f
                && a.yMin < b.yMax - 0.01f && b.yMin < a.yMax - 0.01f;
        }

        private static float EstimateTextWidth(string text, float fontSize, float factor)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return text.Length * fontSize * factor;
        }

        // ------------------------------------------------------------ gardırop (VP10-08)

        [Test]
        public void Wardrobe_RightEdgeTextsAndChipsStayInsidePanel_With24PxInnerPadding()
        {
            Rect panel = WardrobeShopPanel.PanelScreenRect();
            Assert.IsTrue(InsideRect(panel, new Rect(0f, 0f, 1920f, 1080f)), "gardırop paneli 1920x1080 içinde");

            // Tüm çocuk metin/çipler ve sağ sütun elemanları panel içinde kalır.
            Rect prestige = WardrobeShopPanel.PrestigeTextScreenRect();
            Rect quality = WardrobeShopPanel.QualityTextScreenRect();
            Rect hint = WardrobeShopPanel.ScrollHintScreenRect();
            Rect close = WardrobeShopPanel.CloseButtonScreenRect();
            Rect detail = WardrobeShopPanel.DetailScreenRect();
            Rect viewport = WardrobeShopPanel.ViewportScreenRect();
            Rect preview = WardrobeShopPanel.PreviewScreenRect();
            Rect scrollbar = WardrobeShopPanel.ScrollbarScreenRect();
            Rect[] rects = { prestige, quality, hint, close, detail, viewport, preview, scrollbar,
                WardrobeShopPanel.ActionButtonScreenRect(0), WardrobeShopPanel.ActionButtonScreenRect(1),
                WardrobeShopPanel.ActionButtonScreenRect(2) };
            string[] names = { "Prestige", "Quality", "ScrollHint", "Close", "Detail", "Viewport",
                "Preview", "Scrollbar", "Buy", "Wear", "Remove" };
            for (int i = 0; i < rects.Length; i++)
            {
                Assert.IsTrue(InsideRect(rects[i], panel), names[i] + " panel içinde");
            }

            // Sağ kenar payı: görünür altın çerçeve çizgisi (25 px içeride) + en az 24 px.
            float maxRight = panel.xMax - WardrobeShopPanel.VisibleFrameInset
                - WardrobeShopPanel.MinRightInnerPadding;
            Assert.LessOrEqual(quality.xMax, maxRight + 0.01f, "Quality çipi sağ iç payı");
            Assert.LessOrEqual(close.xMax, maxRight + 0.01f, "Close düğmesi sağ iç payı");
            Assert.LessOrEqual(detail.xMax, maxRight + 0.01f, "Detay kartı sağ iç payı");
            Rect buy = WardrobeShopPanel.ActionButtonScreenRect(0);
            Rect wear = WardrobeShopPanel.ActionButtonScreenRect(1);
            Rect remove = WardrobeShopPanel.ActionButtonScreenRect(2);
            Assert.LessOrEqual(remove.xMax, maxRight + 0.01f, "Remove düğmesi sağ iç payı");
            Assert.AreEqual(panel.xMax - WardrobeShopPanel.ContentRightInset, quality.xMax, 0.01f);
            Assert.AreEqual(quality.xMax, close.xMax, 0.01f, "Quality ve Close aynı sağ hizada");
            Assert.AreEqual(quality.xMax, detail.xMax, 0.01f, "Quality ve detay kartı aynı sağ hizada");
            Assert.AreEqual(quality.xMax, remove.xMax, 0.01f, "Quality ve Remove aynı sağ hizada");
            Assert.LessOrEqual(hint.xMax, maxRight + 0.01f, "ScrollHint sağ iç payı");

            // Sol üst özet ve sağ kalite çipi çakışmaz; düğmeler çakışmaz.
            Assert.IsFalse(Overlaps(prestige, quality), "Prestige x Quality");
            Assert.IsFalse(Overlaps(buy, wear), "Buy x Wear");
            Assert.IsFalse(Overlaps(wear, remove), "Wear x Remove");
            Assert.IsFalse(Overlaps(quality, close), "Quality x Close");
            Assert.IsFalse(Overlaps(viewport, scrollbar), "Viewport x Scrollbar");
            Assert.GreaterOrEqual(quality.xMin - prestige.xMax, 8f, "özet satırı ile kalite çipi arası nefes");
        }

        [Test]
        public void Wardrobe_AllRowsAndStatTextsFitWithoutClipping_AndFontsAtLeast16()
        {
            // Yazı boyutları >=16 px (satır adı/meta, detay, ipucu, kalite, prestij, düğme).
            float[] minSizes =
            {
                WardrobeShopPanel.RowNameFontSizeMin, WardrobeShopPanel.RowMetaFontSizeMin,
                WardrobeShopPanel.DetailFontSizeMin, WardrobeShopPanel.ScrollHintFontSizeMin,
                WardrobeShopPanel.QualityFontSizeMin, WardrobeShopPanel.PrestigeFontSizeMin,
                WardrobeShopPanel.ButtonFontSizeMin
            };
            for (int i = 0; i < minSizes.Length; i++)
                Assert.GreaterOrEqual(minSizes[i], 16f, "gardırop min yazı boyutu " + i);
            Assert.AreEqual(68f, WardrobeShopPanel.IconSize, 0.01f, "ikonlar 68 px");
            Assert.AreEqual(7, WardrobeShopPanel.VisibleRows, "7 satır görünür");
            Assert.GreaterOrEqual(WardrobeShopPanel.RowHeight, 80f, "satır yüksekliği rahat");
            Assert.GreaterOrEqual(WardrobeShopPanel.RowMetaFontSize, 16f, "satır meta 16 px");

            // Kalite etiketleri 3 prestij kademesinde de kendi kutusuna sığar.
            int[] prestiges = { 10, 100, 300 };
            for (int i = 0; i < prestiges.Length; i++)
            {
                string label = WardrobeShopPanel.QualityLabelForPrestige(prestiges[i]);
                float width = EstimateTextWidth(label, WardrobeShopPanel.QualityFontSize, 0.62f);
                Assert.LessOrEqual(width, WardrobeShopPanel.QualityWidth - 8f,
                    label + " kalite çipine sığar (kesilmez)");
            }

            // Prestij/kasa satırı da kutusuna sığar.
            string prestigeLine = WardrobeShopPanel.FormatPrestigeLine(9999, 9999999);
            Assert.LessOrEqual(EstimateTextWidth(prestigeLine, WardrobeShopPanel.PrestigeFontSize, 0.62f),
                WardrobeShopPanel.PrestigeWidth - 8f, "prestij satırı sığar");

            // 12 satırın tamamı (7 görünen + 5 kaydırılan) aynı metin kutusunu paylaşır;
            // en uzun ad/meta örnekleri kesilmeden sığar.
            string longestName = "Gemstone Silver Ring";
            string longestMeta = "Accessory · +100 prestige · $800 · Requires title: Club Boss";
            for (int row = 0; row < 12; row++)
            {
                Rect nameRect = WardrobeShopPanel.RowTextScreenRect(row, 8f, 30f);
                Rect metaRect = WardrobeShopPanel.RowTextScreenRect(row, 39f, 33f);
                Assert.GreaterOrEqual(nameRect.width, 400f, "satır adı sütunu geniş");
                Assert.LessOrEqual(nameRect.xMax, WardrobeShopPanel.ViewportScreenRect().xMax - 12f + 0.01f,
                    "satır adı sağ iç pay 12 px");
                Assert.LessOrEqual(metaRect.xMax, WardrobeShopPanel.ViewportScreenRect().xMax - 12f + 0.01f,
                    "satır meta sağ iç pay 12 px");
                Assert.LessOrEqual(EstimateTextWidth(longestName, WardrobeShopPanel.RowNameFontSize, 0.56f),
                    nameRect.width, "uzun parça adı sığar (satır " + row + ")");
                Assert.LessOrEqual(EstimateTextWidth(longestMeta, WardrobeShopPanel.RowMetaFontSize, 0.55f),
                    metaRect.width, "uzun parça meta satırı sığar (satır " + row + ")");
            }
            Assert.Greater(WardrobeShopPanel.ContentHeightForCount(12), WardrobeShopPanel.ViewportHeight,
                "12 parça kaydırılabilir");

            // Alt ipucu ve ipucu metni kesilmez.
            string scrollHint = WardrobeShopPanel.FormatScrollHint(12);
            Assert.LessOrEqual(EstimateTextWidth(scrollHint, WardrobeShopPanel.ScrollHintFontSize, 0.62f),
                WardrobeShopPanel.ScrollHintWidth - 8f, "kaydırma ipucu sığar");
        }

        [Test]
        public void Wardrobe_ColouredActionButtonsKeepContrast()
        {
            Assert.AreEqual(UiTheme.Green500, WardrobeShopPanel.BuyButtonColor);
            Assert.AreEqual(UiTheme.Cream100, WardrobeShopPanel.WearButtonColor);
            Assert.AreEqual(UiTheme.Red600, WardrobeShopPanel.RemoveButtonColor);
            AssertContrast(WardrobeShopPanel.BuyButtonTextColor, WardrobeShopPanel.BuyButtonColor, 4.5f, "Buy");
            AssertContrast(WardrobeShopPanel.WearButtonTextColor, WardrobeShopPanel.WearButtonColor, 4.5f, "Wear");
            AssertContrast(WardrobeShopPanel.RemoveButtonTextColor, WardrobeShopPanel.RemoveButtonColor, 4.5f, "Remove");
            AssertContrast(UiTheme.Light100, UiTheme.Navy800, 4.5f, "Prestige metni");
            AssertContrast(UiTheme.Gold400, UiTheme.Navy800, 4.5f, "Quality çipi");
            AssertContrast(UiTheme.Light400, UiTheme.Navy800, 4.5f, "ScrollHint");
            Assert.GreaterOrEqual(WardrobeShopPanel.ButtonHeight, 48f, "dokunma hedefi");
        }
    }
}
