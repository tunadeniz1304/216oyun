using HouseEdge.Core.Contracts;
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
        // 3) 23_save_slots: kayıt kartı (madalyon + rozet + çipler) sığıyor
        // ------------------------------------------------------------

        [Test]
        public void SaveSlotCard_PiecesFitCardWithHierarchyAndTouchTargets()
        {
            Assert.AreEqual(118f, SaveSlotsPanel.CardHeight, 0.01f, "kart yüksekliği korunur");
            Assert.That(SaveSlotsPanel.CardSpacing, Is.InRange(12f, 14f), "kartlar arası 12–14 px");
            Assert.That(SaveSlotsPanel.CardMedallionSize, Is.InRange(64f, 72f), "72 px slot madalyonu");
            Assert.That(SaveSlotsPanel.CardTitleFontSize, Is.GreaterThanOrEqualTo(24f), "oyuncu adı 24 px");
            Assert.That(SaveSlotsPanel.CardChipHeight, Is.GreaterThanOrEqualTo(24f), "çipler okunur yükseklik");
            Assert.That(SaveSlotsPanel.CardDateFontSize, Is.GreaterThanOrEqualTo(14f), "tarih okunur punto");
            Assert.IsTrue(SaveSlotsPanel.CardPiecesFit(), "madalyon/rozet/ad/çipler/tarih/düğmeler karta sığmalı");

            Rect medallion = SaveSlotsPanel.CardMedallionRect();
            Rect night = SaveSlotsPanel.CardNightBadgeRect();
            Rect name = SaveSlotsPanel.CardNameRect();
            Rect date = SaveSlotsPanel.CardDateRect();
            Assert.LessOrEqual(medallion.xMax, name.xMin, "ad madalyonun sağında başlar");
            Assert.Less(night.yMin, name.yMin + name.height, "gece rozeti ad satırında");
            Assert.GreaterOrEqual(date.yMin, SaveSlotsPanel.CardChipTop + SaveSlotsPanel.CardChipHeight,
                "tarih çip satırının altında");

            // Load/Delete: 44 px dokunma hedefi, kart içinde, sağa hizalı.
            Rect load = SaveSlotsPanel.CardButtonRect(false);
            Rect delete = SaveSlotsPanel.CardButtonRect(true);
            Assert.AreEqual(new Rect(800f, 64f, 170f, 44f), load, "Load düğmesi FIX-8 düzeni");
            Assert.AreEqual(new Rect(982f, 64f, 170f, 44f), delete, "Delete düğmesi FIX-8 düzeni");
            Assert.GreaterOrEqual(load.height, 44f, "dokunma hedefi");
            Assert.GreaterOrEqual(delete.height, 44f, "dokunma hedefi");
            Assert.IsTrue(SaveSlotsPanel.CardsClearHeader(4f), "4 kart başlık şeridi ve Back düğmesiyle çakışmamalı");
            Assert.IsFalse(SaveSlotsPanel.CardsClearHeader(8f), "8 kart sığmaz");
        }

        [Test]
        public void SaveSlotCard_StatesAndChipTexts()
        {
            var saved = new SaveSlotSummary
            {
                SlotId = 1,
                Exists = true,
                FileExists = true,
                SlotLabel = "Slot 1",
                PlayerName = "Tony",
                VenueName = "Hotel Basement",
                NightNumber = 6,
                Cash = 78038,
                SavedDateText = "2026-12-15 04:42 UTC"
            };
            var autosave = new SaveSlotSummary
            {
                SlotId = SaveSlots.Autosave,
                Exists = true,
                FileExists = true,
                SlotLabel = "Autosave",
                PlayerName = "Tony",
                VenueName = "Hotel Basement",
                NightNumber = 6,
                Cash = 78038,
                SavedDateText = "2026-12-15 04:42 UTC"
            };
            var empty = SaveSlotSummary.Empty(2);
            var damaged = SaveSlotSummary.Empty(3);
            damaged.FileExists = true;

            Assert.AreEqual(SaveSlotsPanel.SlotCardState.Saved, SaveSlotsPanel.StateFor(saved));
            Assert.AreEqual(SaveSlotsPanel.SlotCardState.Autosave, SaveSlotsPanel.StateFor(autosave));
            Assert.AreEqual(SaveSlotsPanel.SlotCardState.Empty, SaveSlotsPanel.StateFor(empty));
            Assert.AreEqual(SaveSlotsPanel.SlotCardState.Damaged, SaveSlotsPanel.StateFor(damaged));

            Assert.AreEqual("NIGHT 6", SaveSlotsPanel.FormatNightBadge(saved));
            Assert.AreEqual("EMPTY", SaveSlotsPanel.FormatNightBadge(empty));
            Assert.AreEqual("$78,038", SaveSlotsPanel.FormatCashChip(78038));
            Assert.AreEqual("Hotel Basement", SaveSlotsPanel.FormatVenueChip(saved));
            Assert.AreEqual("No save yet", SaveSlotsPanel.FormatVenueChip(empty));
            Assert.AreEqual("Damaged save", SaveSlotsPanel.FormatVenueChip(damaged));
            Assert.AreEqual("Tony", SaveSlotsPanel.FormatCardTitle(saved));
            Assert.AreEqual("Empty slot", SaveSlotsPanel.FormatCardTitle(empty));
            Assert.AreEqual("2026-12-15 04:42 UTC", SaveSlotsPanel.FormatDateLine(saved));
            Assert.AreEqual("", SaveSlotsPanel.FormatDateLine(empty), "boş slotta tarih satırı yok");
            Assert.AreEqual("SLOT 1", SaveSlotsPanel.FormatSlotTag(saved));
            Assert.AreEqual("", SaveSlotsPanel.FormatSlotTag(autosave), "autosave kurdelesi slot etiketi taşımaz");

            string all = SaveSlotsPanel.FormatCardTitle(saved) + " " + SaveSlotsPanel.FormatNightBadge(saved)
                + " " + SaveSlotsPanel.FormatVenueChip(saved) + " " + SaveSlotsPanel.FormatCashChip(saved.Cash)
                + " " + SaveSlotsPanel.FormatDateLine(saved);
            StringAssert.DoesNotContain("$78038", all, "ham binliksiz kasa yazılmamalı");
            Assert.AreEqual(1, Occurrences(all, "Hotel Basement"), "mekân tek kez");
            Assert.AreEqual(1, Occurrences(all, "NIGHT 6"), "gece tek kez");
            Assert.AreEqual(1, Occurrences(all, "$78,038"), "kasa tek kez");
        }
    }
}
