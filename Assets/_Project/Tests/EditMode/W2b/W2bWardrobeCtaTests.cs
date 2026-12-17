using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.W2b
{
    /// <summary>
    /// WP-9 (V44 / V45 / V46): gardırop kilitli/sahipsiz CTA durumu, CTA
    /// etiket/ikon yerleşimi ve kaydırma ipucu + seçili satır mini etiketi.
    /// </summary>
    [TestFixture]
    public class W2bWardrobeCtaTests
    {
        private static WardrobeShopEntry Entry(string id, bool owned, bool equipped, string lockReason, int price)
        {
            return new WardrobeShopEntry
            {
                Definition = new OutfitDefinitionData
                {
                    Id = id,
                    DisplayNameEn = id,
                    Slot = OutfitSlot.Hat,
                    Price = price,
                    PrestigeValue = 20
                },
                IsOwned = owned,
                IsEquipped = equipped,
                IsTitleUnlocked = string.IsNullOrEmpty(lockReason),
                IsGenderAllowed = true,
                LockReason = lockReason ?? "",
                EffectivePrice = price
            };
        }

        // ------------------------------------------------------------ V44: CTA durumu

        [Test]
        public void Cta_LockedItem_ShowsLockedNotBuyPrice_AndAllActionsDisabled()
        {
            WardrobeShopEntry fedora = Entry("shop_hat_01", false, false,
                "Requires title: Back Room Owner", 300);

            Assert.AreEqual("Locked", WardrobeShopPanel.BuyButtonLabel(fedora));
            Assert.AreNotEqual("Buy $300", WardrobeShopPanel.BuyButtonLabel(fedora));
            Assert.IsFalse(WardrobeShopPanel.CanBuy(fedora, 100000), "kilitli parça parası olsa da alınamaz");
            Assert.IsFalse(WardrobeShopPanel.CanWear(fedora), "sahipsiz/kilitli parça giyilemez");
            Assert.IsFalse(WardrobeShopPanel.CanRemove(fedora), "giyili olmayan parça çıkarılamaz");
        }

        [Test]
        public void Cta_NotOwnedUnlocked_BuyActiveOnlyWhenAffordable()
        {
            WardrobeShopEntry suit = Entry("shop_suit_01", false, false, "", 600);

            Assert.AreEqual("Buy $600", WardrobeShopPanel.BuyButtonLabel(suit));
            Assert.IsTrue(WardrobeShopPanel.CanBuy(suit, 600));
            Assert.IsFalse(WardrobeShopPanel.CanBuy(suit, 599));
            Assert.IsFalse(WardrobeShopPanel.CanWear(suit));
            Assert.IsFalse(WardrobeShopPanel.CanRemove(suit));
        }

        [Test]
        public void Cta_OwnedAndEquippedStates_EnableOnlyMatchingAction()
        {
            WardrobeShopEntry owned = Entry("shop_hat_02", true, false, "", 180);
            Assert.AreEqual("Owned", WardrobeShopPanel.BuyButtonLabel(owned));
            Assert.IsFalse(WardrobeShopPanel.CanBuy(owned, 50000));
            Assert.IsTrue(WardrobeShopPanel.CanWear(owned));
            Assert.IsFalse(WardrobeShopPanel.CanRemove(owned));

            WardrobeShopEntry worn = Entry("shop_hat_02", true, true, "", 180);
            Assert.AreEqual("Owned", WardrobeShopPanel.BuyButtonLabel(worn));
            Assert.IsFalse(WardrobeShopPanel.CanWear(worn));
            Assert.IsTrue(WardrobeShopPanel.CanRemove(worn));
        }

        [Test]
        public void Cta_DisabledPaletteIsVisiblyDistinctFromEnabledButtons()
        {
            Assert.AreNotEqual(WardrobeShopPanel.BuyButtonColor, WardrobeShopPanel.DisabledButtonColor);
            Assert.AreNotEqual(WardrobeShopPanel.WearButtonColor, WardrobeShopPanel.DisabledButtonColor);
            Assert.AreNotEqual(WardrobeShopPanel.RemoveButtonColor, WardrobeShopPanel.DisabledButtonColor);
            Assert.AreNotEqual(WardrobeShopPanel.BuyButtonTextColor, WardrobeShopPanel.DisabledButtonTextColor);
            Assert.AreNotEqual(WardrobeShopPanel.RemoveButtonTextColor, WardrobeShopPanel.DisabledButtonTextColor);
            float ratio = UiTheme.ContrastRatio(WardrobeShopPanel.DisabledButtonTextColor,
                WardrobeShopPanel.DisabledButtonColor);
            Assert.GreaterOrEqual(ratio, 4.5f, "pasif etiket zeminde okunur kalır: " + ratio.ToString("0.00"));
            // Pasif zemin, lacivert panelden ayırt edilir (aynı renge erimesin).
            Assert.AreNotEqual(UiTheme.Navy800, WardrobeShopPanel.DisabledButtonColor);
        }

        // ------------------------------------------------------------ V45: etiket/ikon yerleşimi

        [Test]
        public void Cta_LabelsAndIconsNeverOverlapOrClip()
        {
            Rect label = WardrobeShopPanel.ActionButtonLabelRect();
            Assert.LessOrEqual(WardrobeShopPanel.ActionButtonIconRight + 8f, label.xMin,
                "ikon sağ kenarı metin alanının en az 8 px solunda");
            Assert.AreEqual(WardrobeShopPanel.ButtonTextLeft, label.xMin, 0.01f);
            Assert.LessOrEqual(label.xMax,
                WardrobeShopPanel.ButtonWidth - WardrobeShopPanel.ButtonTextRightPad + 0.01f,
                "metin alanı sağ payı korur");
            Assert.GreaterOrEqual(WardrobeShopPanel.ButtonTextRightPad, 8f, "sağ pay en az 8 px");
            Assert.GreaterOrEqual(WardrobeShopPanel.ButtonIconX, 10f, "sol ikon yuvası içeride");

            string[] fullSize = { "Buy $600", "Buy $300", "Wear", "Remove", "Owned", "Locked" };
            for (int i = 0; i < fullSize.Length; i++)
            {
                float text = UiGameCards.ChipTextWidth(fullSize[i], WardrobeShopPanel.ButtonFontSize);
                Assert.LessOrEqual(text, label.width + 0.01f,
                    fullSize[i] + " tam punto ile sığar (" + text.ToString("0.0") + " / "
                    + label.width.ToString("0.0") + ")");
            }
            string[] shrinkable = { "Buy $1,000", "Buy $9,999" };
            for (int i = 0; i < shrinkable.Length; i++)
            {
                float text = UiGameCards.ChipTextWidth(shrinkable[i], WardrobeShopPanel.ButtonFontSizeMin);
                Assert.LessOrEqual(text, label.width + 0.01f,
                    shrinkable[i] + " en küçük puntoda sığar (" + text.ToString("0.0") + " / "
                    + label.width.ToString("0.0") + ")");
            }
            Assert.GreaterOrEqual(WardrobeShopPanel.ButtonFontSizeMin, 16f);
        }

        // ------------------------------------------------------------ V46: kaydırma ipucu + mini etiket

        [Test]
        public void ScrollHint_IsPositionSensitive()
        {
            string top = WardrobeShopPanel.FormatScrollHint(12);
            StringAssert.Contains("7 of 12", top);
            StringAssert.Contains("scroll", top);

            string bottom = WardrobeShopPanel.FormatScrollHint(12, true);
            StringAssert.Contains("End of clothing list", bottom);
            StringAssert.Contains("12", bottom);
            Assert.That(bottom, Does.Not.Contain("scroll for more"), "dipte 'scroll for more' yazmaz");

            Assert.AreEqual("All 2 pieces shown", WardrobeShopPanel.FormatScrollHint(2));
            Assert.AreEqual("All 2 pieces shown", WardrobeShopPanel.FormatScrollHint(2, true));
            Assert.AreEqual("All 7 pieces shown", WardrobeShopPanel.FormatScrollHint(7, true));
        }

        [Test]
        public void ScrollOffset_AndEndDetection_MatchContentHeight()
        {
            float max = WardrobeShopPanel.ContentHeightForCount(12) - WardrobeShopPanel.ViewportHeight;
            Assert.Greater(max, 0f);
            Assert.AreEqual(0f, WardrobeShopPanel.ScrollOffsetForNormalizedPosition(1f, 12), 0.01f);
            Assert.AreEqual(max, WardrobeShopPanel.ScrollOffsetForNormalizedPosition(0f, 12), 0.01f);
            Assert.IsFalse(WardrobeShopPanel.IsScrolledToEnd(1f, 12));
            Assert.IsTrue(WardrobeShopPanel.IsScrolledToEnd(0f, 12));
            Assert.IsFalse(WardrobeShopPanel.IsScrolledToEnd(0f, 2), "kaydırma yokken 'End' ipucu yok");
            Assert.AreEqual(0f, WardrobeShopPanel.ScrollOffsetForNormalizedPosition(0f, 2), 0.01f);
        }

        [Test]
        public void SelectedRow_MiniLabel_AppearsOnlyWhenScrolledOutOfView()
        {
            float bottom = WardrobeShopPanel.ScrollOffsetForNormalizedPosition(0f, 12);
            Assert.IsFalse(WardrobeShopPanel.IsRowVisible(0, 12, bottom, WardrobeShopPanel.ViewportHeight));
            Assert.IsTrue(WardrobeShopPanel.IsRowVisible(11, 12, bottom, WardrobeShopPanel.ViewportHeight));

            string above = WardrobeShopPanel.SelectionMiniLabel("Fedora", 0, 12, bottom);
            StringAssert.Contains("Fedora", above);
            StringAssert.Contains("Above", above);

            Assert.AreEqual("", WardrobeShopPanel.SelectionMiniLabel("Sport Watch", 11, 12, bottom),
                "görünür seçili satırda mini etiket yok");

            Assert.AreEqual("", WardrobeShopPanel.SelectionMiniLabel("Fedora", 0, 12, 0f),
                "üstteyken seçili satır görünür");
            string below = WardrobeShopPanel.SelectionMiniLabel("Sport Watch", 11, 12, 0f);
            StringAssert.Contains("Below", below);
        }

        [Test]
        public void DetailMiniLabel_FitsInsideDetailCard_WithoutOverlappingDesc()
        {
            Rect detail = WardrobeShopPanel.DetailScreenRect();
            Rect desc = WardrobeShopPanel.DetailDescScreenRect();
            Rect hint = WardrobeShopPanel.DetailListHintScreenRect();
            Assert.Greater(desc.height, 40f, "açıklama alanı kullanılabilir");
            Assert.LessOrEqual(desc.yMax, hint.yMin + 0.01f, "açıklama ile mini etiket çakışmaz");
            Assert.LessOrEqual(hint.yMax, detail.yMax - 4f, "mini etiket detay kartı içinde");
            Assert.GreaterOrEqual(WardrobeShopPanel.DetailListHintFontSizeMin, 14f);
        }
    }
}
