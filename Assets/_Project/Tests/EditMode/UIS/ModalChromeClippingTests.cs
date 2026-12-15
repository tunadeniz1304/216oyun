using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// FIX-14 (r9 VP9-01 / VP9-23): mekân yan düğmeleri (Wardrobe/Staff) modal
    /// veya tam ekran panel açıkken gizlenir, kapalıyken görünür kalır; iki düğme
    /// 1920×1080 içinde eşit boydadır ve kenardan kesilmez; kayıt slotu kartında
    /// ad önce, meta altta gelir ve Load/Delete hizası korunur.
    /// </summary>
    [TestFixture]
    public class Fix14ModalChromeClippingTests
    {
        private static int Occurrences(string text, string needle)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(needle)) return 0;
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(needle, index, System.StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += needle.Length;
            }
            return count;
        }

        // ------------------------------------------------------------
        // 1) Modal açıkken yan düğmeler gizli, kapalıyken aktif
        // ------------------------------------------------------------

        [Test]
        public void SideButtons_HiddenWhileAnyModalOpen_ActiveWhenClosed()
        {
            Assert.IsFalse(VenueChromeVisibility.ShouldShowSideButtons(true),
                "modal/tam ekran panel açıkken Wardrobe ve Staff gizlenmeli");
            Assert.IsTrue(VenueChromeVisibility.ShouldShowSideButtons(false),
                "modal kapalıyken yan düğmeler geri gelmeli");
        }

        [Test]
        public void BlockingModalNames_CoverEveryFullScreenPanelThatCanOverlapSideButtons()
        {
            string[] blocking =
            {
                "ShopPanel", "StaffPanel", "ReportPanel", "CardPanel", "RankingPanelRoot",
                "SettingsPanel", "SummaryPanel", "SlotsPanel",
                "MiniGameHostPanel", "MiniGamePanel", "TablePanel",
                "CutscenePanel", "NewspaperPanel", "NewspaperSheet",
                "PhoneCallPanel", "PhoneSheet", "CaughtPanel"
            };
            for (int i = 0; i < blocking.Length; i++)
            {
                Assert.IsTrue(VenueChromeVisibility.IsBlockingModalName(blocking[i]),
                    "modal adı tanınmalı: " + blocking[i]);
            }
            string[] nonBlocking = { "HudPanel", "PlanPanel", "VenueSideChrome", "WardrobeButton", "StaffButton", "ToastPanel" };
            for (int i = 0; i < nonBlocking.Length; i++)
            {
                Assert.IsFalse(VenueChromeVisibility.IsBlockingModalName(nonBlocking[i]),
                    "modal olmayan ad yan düğmeleri gizlememeli: " + nonBlocking[i]);
            }
        }

        [Test]
        public void SideChromeRoot_NameIsDistinctFromModalRoots()
        {
            Assert.AreEqual("VenueSideChrome", VenueSideChrome.RootName);
            Assert.AreEqual("VenueSideChrome", VenueChromeVisibility.SideChromeRootName);
            Assert.IsFalse(VenueChromeVisibility.IsBlockingModalName(VenueSideChrome.RootName));
            Assert.AreNotEqual(VenueSideChrome.WardrobeSlot, VenueSideChrome.StaffSlot);
        }

        // ------------------------------------------------------------
        // 2) Wardrobe/Staff: eşit boy, altın kapsül, kenar payı ≥24 px
        // ------------------------------------------------------------

        [Test]
        public void SideButtons_EqualSize_GoldCapsuleFont_AndSafeEdgeMargin()
        {
            Assert.AreEqual(2, HudLayout.SideChromeButtonCount);
            Rect wardrobe = HudLayout.SideChromeButtonRect(VenueSideChrome.WardrobeSlot);
            Rect staff = HudLayout.SideChromeButtonRect(VenueSideChrome.StaffSlot);

            Assert.AreEqual(wardrobe.width, staff.width, 0.01f, "Wardrobe/Staff eşit genişlik");
            Assert.AreEqual(wardrobe.height, staff.height, 0.01f, "Wardrobe/Staff eşit yükseklik");
            Assert.AreEqual(wardrobe.y, staff.y, 0.01f, "aynı taban çizgisi");
            Assert.AreEqual(HudLayout.SideChromeButtonWidth, wardrobe.width, 0.01f);
            Assert.AreEqual(HudLayout.SideChromeButtonHeight, wardrobe.height, 0.01f);
            Assert.GreaterOrEqual(wardrobe.height, 40f, "dokunma/okunurluk için yeterli kapsül yüksekliği");

            // 1920×1080 içinde tam görünür; her kenarda ≥24 px güvenli pay.
            Assert.GreaterOrEqual(wardrobe.xMin, HudLayout.SideChromeEdgeMargin, "sol kenar payı");
            Assert.GreaterOrEqual(HudLayout.ReferenceHeight - staff.yMax, HudLayout.SideChromeEdgeMargin, "alt kenar payı");
            Assert.GreaterOrEqual(staff.yMin, HudLayout.SideChromeEdgeMargin, "üst kenar payı");
            Assert.GreaterOrEqual(HudLayout.ReferenceWidth - staff.xMax, HudLayout.SideChromeEdgeMargin,
                "sağ kenar payı ≥24 px");
            Assert.IsTrue(HudLayout.IsOnScreen(wardrobe, HudLayout.SideChromeEdgeMargin), "Wardrobe tam görünür");
            Assert.IsTrue(HudLayout.IsOnScreen(staff, HudLayout.SideChromeEdgeMargin), "Staff tam görünür");

            // Yan yana, çakışmadan, eşit aralıkla.
            Assert.IsFalse(HudLayout.Overlaps(wardrobe, staff), "iki kapsül çakışmamalı");
            Assert.AreEqual(HudLayout.SideChromeButtonGap, staff.xMin - wardrobe.xMax, 0.01f);

            // Alt araç çubuğu / inşa aksiyon çubuğu / mekân ipucu kartı ile çakışmaz.
            Assert.IsFalse(HudLayout.Overlaps(wardrobe, HudLayout.ToolbarRect()), "araç çubuğu ile çakışma");
            Assert.IsFalse(HudLayout.Overlaps(staff, HudLayout.BuildActionBarRect()), "aksiyon çubuğu ile çakışma");
            Rect hint = HudLayout.TutorialVenueBubbleRectFor(HudLayout.TutorialVenueBubbleMaxHeight);
            Assert.IsFalse(HudLayout.Overlaps(wardrobe, hint), "öğretici kartı ile çakışma");

            // Altın kapsül, 18–20 px yazı.
            Assert.That(HudLayout.SideChromeFontSize, Is.InRange(18f, 20f), "yan düğme yazı boyu 18–20 px");
            Assert.That(HudLayout.SideChromeMinFontSize, Is.InRange(18f, HudLayout.SideChromeFontSize));
        }

        // ------------------------------------------------------------
        // 3) 23_save_slots: ad üstte, meta altta; Load/Delete hizası bozulmaz
        // ------------------------------------------------------------

        [Test]
        public void SaveSlotCard_TitleComesBeforeMeta_AndBalancedMargins()
        {
            Rect title = SaveSlotsPanel.CardTitleRect();
            Rect meta = SaveSlotsPanel.CardMetaRect();
            Assert.LessOrEqual(title.yMax, meta.yMin - 2f, "slot adı meta satırının ÜSTÜNDE olmalı");
            Assert.GreaterOrEqual(title.yMin, 16f, "üst boşluk dengeli");
            Assert.LessOrEqual(meta.yMax, SaveSlotsPanel.CardHeight - 16f, "alt boşluk dengeli");
            Assert.That(SaveSlotsPanel.CardTitleFontSize, Is.GreaterThanOrEqualTo(SaveSlotsPanel.CardMetaFontSize + 6f),
                "ad meta'dan belirgin büyük (hiyerarşi)");
            Assert.That(SaveSlotsPanel.CardMetaFontSize, Is.InRange(14f, 18f), "meta okunur ikincil punto");
            Assert.LessOrEqual(SaveSlotsPanel.CardMetaHeight, SaveSlotsPanel.CardHeight - meta.yMin);
            Assert.IsTrue(SaveSlotsPanel.CardContentFits(), "kart içi metin/buton blokları sığmalı");
            Assert.IsTrue(SaveSlotsPanel.CardsClearHeader(4f), "4 kart başlık şeridi ve Back düğmesiyle çakışmamalı");

            // FIX-8/9 düzeni korunur: Load/Delete aynı yükseklikte, sağa hizalı.
            Rect load = SaveSlotsPanel.CardButtonRect(false);
            Rect delete = SaveSlotsPanel.CardButtonRect(true);
            Assert.AreEqual(new Rect(800f, 64f, 170f, 44f), load, "Load düğmesi FIX-8 düzeni");
            Assert.AreEqual(new Rect(982f, 64f, 170f, 44f), delete, "Delete düğmesi FIX-8 düzeni");
            Assert.AreEqual(load.y, delete.y, 0.01f);
            Assert.AreEqual(load.height, delete.height, 0.01f);
            Assert.LessOrEqual(load.xMax, delete.xMin);
            Assert.LessOrEqual(delete.xMax, SaveSlotsPanel.CardContentWidth - 24f);
            Assert.LessOrEqual(load.yMin + load.height, SaveSlotsPanel.CardHeight - 4f);
            Assert.LessOrEqual(title.xMax, load.xMin - 8f);
        }

        [Test]
        public void SaveSlotTexts_NameFirst_MetaBelow_NoDuplication_ThousandsSeparator()
        {
            string title = SaveSlotsPanel.SlotTitleText("Autosave", "Tony", true);
            string meta = SaveSlotsPanel.SlotMetaText(true, true, 11, "Hotel Basement", 78187,
                "2026-12-15 01:33 UTC");

            Assert.AreEqual("Autosave — Tony", title);
            Assert.AreEqual("Night 11  •  Hotel Basement  •  $78,187  •  2026-12-15 01:33 UTC", meta);
            StringAssert.DoesNotContain("$78187", meta, "ham binliksiz kasa yazılmamalı");
            StringAssert.Contains(HudTextFormatter.FormatCash(78187), meta);
            Assert.AreEqual(1, Occurrences(title + "\n" + meta, "Tony"), "oyuncu adı tek kez");
            Assert.AreEqual(1, Occurrences(title + "\n" + meta, "Hotel Basement"), "mekân tek kez");
            Assert.AreEqual(1, Occurrences(title + "\n" + meta, "Night 11"), "gece tek kez");
            Assert.AreEqual(1, Occurrences(title + "\n" + meta, "$78,187"), "kasa tek kez");
            Assert.IsFalse(title.Contains("Night"), "başlıkta meta tekrarı yok");
            Assert.IsFalse(title.Contains("•"), "başlıkta meta ayırıcı yok");

            // Boş slot: ad üstte "Slot 2", meta altta "Empty slot".
            Assert.AreEqual("Slot 2", SaveSlotsPanel.SlotTitleText("Slot 2", "", false));
            Assert.AreEqual("Empty slot", SaveSlotsPanel.SlotMetaText(false, false, 0, "", 0, "Unknown date"));

            // Bozuk dosya: ad korunur, meta tek satır uyarı verir.
            Assert.AreEqual("Slot 3", SaveSlotsPanel.SlotTitleText("Slot 3", "Tony", false));
            StringAssert.StartsWith("Damaged save", SaveSlotsPanel.SlotMetaText(false, true, 0, "", 0, ""));
        }
    }
}
