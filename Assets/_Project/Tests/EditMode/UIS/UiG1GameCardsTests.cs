using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UIS
{
    /// <summary>
    /// UI-G1: gardırop / personel / kayıt slotları panellerinin "oyun kartı"
    /// dili — ikon madalyonu, çip/rozet, altın çerçeve, kategori sekmeleri,
    /// prova sahnesi ve 1920×1080 sınır kutuları. Saf sabit/rect testleri;
    /// sahne açmaz, gerçek fare/klavye kullanmaz.
    /// </summary>
    [TestFixture]
    public class UiG1GameCardsTests
    {
        private static bool Overlaps(Rect a, Rect b)
        {
            return a.xMin < b.xMax - 0.01f && b.xMin < a.xMax - 0.01f
                && a.yMin < b.yMax - 0.01f && b.yMin < a.yMax - 0.01f;
        }

        private static void AssertInside(Rect inner, Rect outer, string label)
        {
            Assert.GreaterOrEqual(inner.xMin, outer.xMin - 0.01f, label + " sol taşma");
            Assert.GreaterOrEqual(inner.yMin, outer.yMin - 0.01f, label + " üst taşma");
            Assert.LessOrEqual(inner.xMax, outer.xMax + 0.01f, label + " sağ taşma");
            Assert.LessOrEqual(inner.yMax, outer.yMax + 0.01f, label + " alt taşma");
        }

        private static WardrobeShopEntry Entry(string id, OutfitSlot slot, bool owned, bool equipped,
            string lockReason, int price)
        {
            return new WardrobeShopEntry
            {
                Definition = new OutfitDefinitionData
                {
                    Id = id,
                    DisplayNameEn = id,
                    Slot = slot,
                    PrestigeValue = 80,
                    Price = price
                },
                IsOwned = owned,
                IsEquipped = equipped,
                EffectivePrice = price,
                LockReason = lockReason ?? ""
            };
        }

        // ------------------------------------------------------------
        // Ortak çip/madalyon geometrisi
        // ------------------------------------------------------------

        [Test]
        public void ChipsAndMedallions_UseReadablePaletteAndGeometry()
        {
            Assert.That(UiGameCards.ChipHeight, Is.GreaterThanOrEqualTo(24f), "çip yüksekliği okunur");
            Assert.That(UiGameCards.ChipFontSize, Is.GreaterThanOrEqualTo(16f), "çip yazısı >=16 px");
            Assert.That(UiGameCards.MinTouchHeight, Is.GreaterThanOrEqualTo(44f), "dokunma hedefi 44 px");

            ChipTone[] tones =
            {
                ChipTone.Cream, ChipTone.Gold, ChipTone.Green, ChipTone.Red, ChipTone.Navy, ChipTone.Muted
            };
            for (int i = 0; i < tones.Length; i++)
            {
                float ratio = UiTheme.ContrastRatio(UiGameCards.ChipForeground(tones[i]),
                    UiGameCards.ChipBackground(tones[i]));
                Assert.GreaterOrEqual(ratio, 4.5f, tones[i] + " çip kontrastı " + ratio.ToString("0.00"));
            }

            // Genişlik hesabı: ikon ve metin eklendikçe büyür, taban yükseklikten küçük olamaz.
            float plain = UiGameCards.ChipWidth("OWNED", false);
            float withIcon = UiGameCards.ChipWidth("OWNED", true);
            Assert.Greater(withIcon, plain, "ikon çipi genişletir");
            Assert.GreaterOrEqual(plain, UiGameCards.ChipHeight, "çip en az yüksekliği kadar geniş");
            Assert.AreEqual(plain + withIcon + UiGameCards.ChipGap, UiGameCards.RowWidth(plain, withIcon), 0.01f,
                "satır genişliği aralığı bir kez ekler");

            float skill = UiGameCards.PipChipWidth("Skill", 5);
            float loyalty = UiGameCards.PipChipWidth("Loyalty", 5);
            Assert.Greater(skill, UiGameCards.ChipWidth("Skill", false), "5 pip çipi metinden geniş");
            Assert.Greater(loyalty, skill, "daha uzun etiket daha geniş çip");
        }

        // ------------------------------------------------------------
        // 16_wardrobe — satır vitrini
        // ------------------------------------------------------------

        [Test]
        public void Wardrobe_RowMedallionChipsAndStatusBadgesFitRow()
        {
            Assert.That(WardrobeShopPanel.RowMedallionSize, Is.InRange(64f, 72f), "satır madalyonu 64-72 px");
            Assert.AreEqual(68f, WardrobeShopPanel.IconSize, 0.01f, "ikon 68 px");
            Assert.AreEqual(80, WardrobeShopPanel.RowHeight, "satır 80 px");
            Assert.AreEqual(7, WardrobeShopPanel.VisibleRows, "7 satır görünür");

            Assert.AreEqual("+80 Prestige", WardrobeShopPanel.FormatPrestigeChip(80));
            Assert.AreEqual("$600", WardrobeShopPanel.FormatPriceChip(600));
            Assert.AreEqual("Needs Club Boss", WardrobeShopPanel.ShortLockReason("Requires title: Club Boss"));
            Assert.AreEqual("Other look", WardrobeShopPanel.ShortLockReason("Cut for the other look."));
            Assert.AreEqual("", WardrobeShopPanel.ShortLockReason(""));

            // En uzun kilit çipi (cinsiyet) bile prestij + fiyatla birlikte sığar.
            Rect stripWorst = WardrobeShopPanel.RowChipStripScreenRect(0);
            float worst = UiGameCards.RowWidth(
                UiGameCards.ChipWidth(WardrobeShopPanel.FormatPrestigeChip(100), true),
                UiGameCards.ChipWidth(WardrobeShopPanel.FormatPriceChip(9999), true),
                UiGameCards.ChipWidth(WardrobeShopPanel.ShortLockReason("Cut for the other look."), true));
            Assert.LessOrEqual(worst, stripWorst.width + 0.01f, "en uzun çip kombinasyonu sığar");

            // Satır içi çipler (prestij + fiyat + kilit nedeni) çip şeridine sığar.
            Rect strip = WardrobeShopPanel.RowChipStripScreenRect(0);
            float chips = WardrobeShopPanel.FormatPrestigeChip(80) != null
                ? UiGameCards.RowWidth(
                    UiGameCards.ChipWidth(WardrobeShopPanel.FormatPrestigeChip(80), true),
                    UiGameCards.ChipWidth(WardrobeShopPanel.FormatPriceChip(600), true),
                    UiGameCards.ChipWidth(WardrobeShopPanel.ShortLockReason("Requires title: Club Boss"), true))
                : 0f;
            Assert.LessOrEqual(chips, strip.width + 0.01f, "üç çip çip şeridine sığar");
            Assert.Greater(strip.width, 300f, "çip şeridi ferah");

            // OWNED/WORN rozeti sağ üstte, çip şeridiyle çakışmaz.
            Rect badge = WardrobeShopPanel.RowStatusBadgeScreenRect(0);
            Assert.IsFalse(Overlaps(strip, badge), "rozet çip şeridine binmez");
            float ownedWidth = UiGameCards.ChipWidth("OWNED", true);
            Assert.LessOrEqual(ownedWidth, badge.width + 0.01f, "OWNED rozeti rozet kutusuna sığar");

            // Satır metni/çipleri viewport içinde; alt sıralar da tam sınırda.
            Rect viewport = WardrobeShopPanel.ViewportScreenRect();
            for (int row = 0; row < WardrobeShopPanel.VisibleRows; row++)
            {
                Rect name = WardrobeShopPanel.RowTextScreenRect(row, WardrobeShopPanel.RowNameTop,
                    WardrobeShopPanel.RowNameHeight);
                AssertInside(name, viewport, "satır adı " + row);
                AssertInside(WardrobeShopPanel.RowChipStripScreenRect(row), viewport, "çip şeridi " + row);
                AssertInside(WardrobeShopPanel.RowStatusBadgeScreenRect(row), viewport, "rozet " + row);
                Assert.GreaterOrEqual(name.width, 380f, "ad sütunu geniş (satır " + row + ")");
            }
        }

        [Test]
        public void Wardrobe_CategoryTabsSitInHeaderAndFilterPieces()
        {
            Rect panel = WardrobeShopPanel.PanelScreenRect();
            Rect close = WardrobeShopPanel.CloseButtonScreenRect();
            Rect prestige = WardrobeShopPanel.PrestigeTextScreenRect();
            Rect quality = WardrobeShopPanel.QualityTextScreenRect();
            for (int i = 0; i < WardrobeShopPanel.CategoryTabCount; i++)
            {
                Rect tab = WardrobeShopPanel.CategoryTabScreenRect(i);
                AssertInside(tab, panel, "kategori sekmesi " + i);
                Assert.IsFalse(Overlaps(tab, close), "sekme Close ile çakışmaz (" + i + ")");
                Assert.IsFalse(Overlaps(tab, quality), "sekme kalite çipiyle çakışmaz (" + i + ")");
                Assert.IsFalse(Overlaps(tab, prestige), "sekme prestij satırıyla çakışmaz (" + i + ")");
                Assert.LessOrEqual(tab.yMax, panel.y + WardrobeShopPanel.SummaryTop - 4f,
                    "sekmeler özet satırının üstünde kalır (" + i + ")");
                if (i > 0)
                {
                    Rect previous = WardrobeShopPanel.CategoryTabScreenRect(i - 1);
                    Assert.IsFalse(Overlaps(previous, tab), "sekmeler çakışmaz");
                    Assert.AreEqual(WardrobeShopPanel.CategoryTabGap, tab.xMin - previous.xMax, 0.01f);
                }
                string label = WardrobeShopPanel.CategoryTabText((ShopCategory)i);
                Assert.LessOrEqual(UiGameCards.TextWidth(label, WardrobeShopPanel.CategoryTabFontSize, 0.56f),
                    WardrobeShopPanel.CategoryTabWidth - 44f, label + " sekmeye sığar");
            }

            var entries = new List<WardrobeShopEntry>
            {
                Entry("s1", OutfitSlot.FullBody, true, true, "", 600),
                Entry("s2", OutfitSlot.FullBody, false, false, "Requires title: Club Boss", 900),
                Entry("h1", OutfitSlot.Hat, true, false, "", 180),
                Entry("g1", OutfitSlot.Eyewear, false, false, "", 250),
                Entry("a1", OutfitSlot.Accessory, false, false, "Requires title: Club Boss", 800)
            };
            Assert.AreEqual(ShopCategory.Suits, WardrobeShopPanel.CategoryForSlot(OutfitSlot.FullBody));
            Assert.AreEqual(ShopCategory.Suits, WardrobeShopPanel.CategoryForSlot(OutfitSlot.Top));
            Assert.AreEqual(ShopCategory.Hats, WardrobeShopPanel.CategoryForSlot(OutfitSlot.Hat));
            Assert.AreEqual(ShopCategory.Accessories, WardrobeShopPanel.CategoryForSlot(OutfitSlot.Accessory));
            Assert.AreEqual(5, WardrobeShopPanel.FilterEntries(entries, ShopCategory.All).Count);
            Assert.AreEqual(2, WardrobeShopPanel.FilterEntries(entries, ShopCategory.Suits).Count);
            Assert.AreEqual(1, WardrobeShopPanel.FilterEntries(entries, ShopCategory.Hats).Count);
            Assert.AreEqual(2, WardrobeShopPanel.FilterEntries(entries, ShopCategory.Accessories).Count);
            Assert.AreEqual("Suits", WardrobeShopPanel.CategoryTabText(ShopCategory.Suits));
            Assert.AreEqual("Accessories", WardrobeShopPanel.CategoryTabText(ShopCategory.Accessories));
            Assert.AreEqual("All", WardrobeShopPanel.CategoryLabel(ShopCategory.All));            Assert.AreNotEqual(WardrobeShopPanel.CategoryTabName(ShopCategory.All),
                WardrobeShopPanel.CategoryTabName(ShopCategory.Hats), "sekme adları tekil");
        }

        [Test]
        public void Wardrobe_DetailCardPiecesAndPreviewStageStayInsideCards()
        {
            Rect detail = WardrobeShopPanel.DetailScreenRect();
            Rect name = WardrobeShopPanel.DetailNameScreenRect();
            Rect slot = WardrobeShopPanel.DetailSlotScreenRect();
            Rect prestige = WardrobeShopPanel.DetailPrestigeScreenRect();
            Rect status = WardrobeShopPanel.DetailStatusScreenRect();
            Rect desc = WardrobeShopPanel.DetailDescScreenRect();
            AssertInside(slot, detail, "parça çipi");
            AssertInside(name, detail, "detay adı");
            AssertInside(prestige, detail, "prestij bloğu");
            AssertInside(status, detail, "sahiplık durumu");
            AssertInside(desc, detail, "açıklama");
            Assert.IsFalse(Overlaps(slot, name), "parça çipi adın üstünde");
            Assert.IsFalse(Overlaps(name, prestige), "ad prestijin üstünde");
            Assert.IsFalse(Overlaps(prestige, status), "prestij durumun üstünde");
            Assert.IsFalse(Overlaps(status, desc), "durum açıklamanın üstünde");
            Assert.GreaterOrEqual(WardrobeShopPanel.DetailPrestigeValueFontSize, 32f, "prestij büyük altın sayı");
            Assert.GreaterOrEqual(WardrobeShopPanel.DetailNameFontSize, 20f, "detay adı 20+");
            Assert.GreaterOrEqual(WardrobeShopPanel.DetailDescFontSize, 16f, "açıklama 16 px");

            Rect preview = WardrobeShopPanel.PreviewScreenRect();
            Rect mirror = WardrobeShopPanel.MirrorScreenRect();
            Rect floor = WardrobeShopPanel.FloorScreenRect();
            Rect plate = WardrobeShopPanel.PreviewPlateScreenRect();
            Rect character = WardrobeShopPanel.PreviewCharacterScreenRect();
            AssertInside(mirror, preview, "ayna");
            AssertInside(floor, preview, "zemin");
            AssertInside(plate, preview, "prova plakası");
            Assert.IsFalse(Overlaps(mirror, plate), "ayna ile plaka çakışmaz");
            Assert.GreaterOrEqual(character.height, 460f, "karakter öncekinden büyük (~%25)");
            Assert.LessOrEqual(character.yMin, preview.yMin + 8f, "karakter kartın üstünden başlar");
            Assert.LessOrEqual(character.yMax, preview.yMax, "karakter kartın altına taşmaz");
            float overflow = (character.width - preview.width) * 0.5f;
            Assert.That(overflow, Is.InRange(20f, 48f), "şeffaf sprite payı yanlara taşar");
            Assert.AreEqual(preview.x + preview.width * 0.5f, character.x + character.width * 0.5f, 0.01f,
                "karakter yatayda ortada");
        }

        // ------------------------------------------------------------
        // 17_staff_panel — kadro kartları
        // ------------------------------------------------------------

        [Test]
        public void Staff_CardsUsePipsMetersAndSingleCompactActionRow()
        {
            Assert.AreEqual(64f, StaffPanel.PortraitSizeRoster, 0.01f, "personel portresi 64 px madalyon");
            Assert.AreEqual(64f, StaffPanel.PortraitSizeCandidate, 0.01f, "aday portresi 64 px");
            Assert.AreEqual(GameIcon.Chip, StaffPanel.RoleIcon(StaffRoleKind.Dealer));
            Assert.AreEqual(GameIcon.Shield, StaffPanel.RoleIcon(StaffRoleKind.Security));
            Assert.AreEqual(GameIcon.Cocktail, StaffPanel.RoleIcon(StaffRoleKind.Bartender));
            Assert.AreEqual(GameIcon.Table, StaffPanel.RoleIcon(StaffRoleKind.Manager));

            // Nitelik çipleri (yıldız/kalp) + maaş çipi metre kolonuna sığar.
            float pips = UiGameCards.RowWidth(
                UiGameCards.PipChipWidth("Skill", 5, UiGameCards.ChipFontSize, StaffPanel.PipSize),
                UiGameCards.PipChipWidth("Loyalty", 5, UiGameCards.ChipFontSize, StaffPanel.PipSize),
                UiGameCards.ChipWidth("$60/night", true));
            Assert.LessOrEqual(StaffPanel.CardTextLeft + pips, StaffPanel.CardActionLeft + 0.01f,
                "nitelik çipleri eylem bandına binmez");

            // Rol ve trait çipleri ad satırında, atama çipiyle çakışmadan.
            float roleWidth = UiGameCards.ChipWidth("BARTENDER", true);
            float traitWidth = UiGameCards.ChipWidth("Light Fingers", true);
            Assert.LessOrEqual(StaffPanel.CardRoleChipX + roleWidth, StaffPanel.CardTraitChipX,
                "rol çipi trait çipinin solunda");
            Assert.LessOrEqual(StaffPanel.CardTraitChipX + traitWidth, StaffPanel.CardRightEdge,
                "trait çipi kart içinde");
            Assert.LessOrEqual(StaffPanel.CardActionLeft
                    + StaffPanel.ActionRowWidth("Leave", "Bonus $30", "Raise $66", "Table", "Fire"),
                StaffPanel.CardRightEdge + 0.01f, "beş eylem tek satırda");
            Assert.LessOrEqual(StaffPanel.CardActionTop + StaffPanel.CardActionHeight,
                StaffPanel.RosterRowHeight - 4f, "eylem bandı kart içinde");
            Assert.GreaterOrEqual(StaffPanel.CardActionHeight, 40f, "eylem düğmesi rahat");
            Assert.GreaterOrEqual(StaffPanel.CardActionFontSize, 16f, "eylem yazısı okunur");

            // Metre kolonu: moral + yorgunluk, sayılarıyla birlikte eylem bandının solunda.
            Assert.LessOrEqual(StaffPanel.CardTextLeft + StaffPanel.CardFatigueX + StaffPanel.MeterWidth,
                StaffPanel.CardActionLeft + 0.01f, "metreler eylem bandına binmez");
            Assert.AreEqual(10, StaffPanel.BarSegmentCount, "10 segmentli bar");
        }

        [Test]
        public void Staff_AssignmentChipTextsAndCandidateCardFit()
        {
            Assert.AreEqual("No table",
                StaffPanel.BuildAssignmentChip(new StaffMemberState { RoleKind = StaffRoleKind.Dealer }, null,
                    null, false));
            Assert.AreEqual("On leave",
                StaffPanel.BuildAssignmentChip(new StaffMemberState { RoleKind = StaffRoleKind.Dealer }, null,
                    null, true));
            Assert.AreEqual("Floater",
                StaffPanel.BuildAssignmentChip(new StaffMemberState { RoleKind = StaffRoleKind.Security }, null,
                    null, false));

            // Aday kartı: ad + rol çipi + 4 nitelik çipi + trait çipi + Hire düğmesi.
            float chips = StaffPanel.CardTextLeft + UiGameCards.RowWidth(
                UiGameCards.PipChipWidth("Skill", 5, UiGameCards.ChipFontSize, StaffPanel.PipSize),
                UiGameCards.PipChipWidth("Loyalty", 5, UiGameCards.ChipFontSize, StaffPanel.PipSize),
                UiGameCards.ChipWidth("$60/night", true),
                UiGameCards.ChipWidth("Night 12", true));
            float hireLeft = StaffPanel.CardRightEdge - StaffPanel.CandidateHireWidth;
            Assert.LessOrEqual(chips, hireLeft + 0.01f, "aday çipleri Hire düğmesine binmez");
            Assert.GreaterOrEqual(StaffPanel.CandidateHireHeight, 44f, "Hire 44 px");
            Assert.LessOrEqual(StaffPanel.CardActionTop + StaffPanel.CardActionHeight,
                StaffPanel.CandidateRowHeight + 40f, "aday kartı yüksekliği eylem bandını taşımaz");
            Assert.LessOrEqual(16f + StaffPanel.CandidateHireHeight, StaffPanel.CandidateRowHeight,
                "Hire düğmesi aday kartına sığar");

            // Başlık şeritleri: krem-altın şerit + sayaç çipi içerik genişliğinde.
            StaffPanel.SectionLayout layout = StaffPanel.ComputeLayout(3, 3, 1, 0);
            Assert.LessOrEqual(layout.RosterHeading.x - 8f + StaffPanel.RosterRibbonWidth,
                StaffPanel.CardRightEdge, "kadro şeridi içerikte");
            Assert.LessOrEqual(layout.CandidatesHeading.x - 8f + StaffPanel.CandidatesRibbonWidth,
                StaffPanel.CardRightEdge, "aday şeridi içerikte");
            Assert.LessOrEqual(layout.CandidatesHeading.x - 8f + StaffPanel.CandidatesRibbonWidth,
                layout.RefreshButton.x, "şerit 'New candidates' düğmesine binmez");
            Assert.Less(StaffPanel.HeadingCountChipWidth, StaffPanel.CandidatesRibbonWidth,
                "sayaç çipi şeride sığar");
            Assert.GreaterOrEqual(StaffPanel.HeadingRibbonHeight, 24f, "şerit okunur yükseklik");
        }

        // ------------------------------------------------------------
        // 23_save_slots — kayıt kartı çipleri
        // ------------------------------------------------------------

        [Test]
        public void SaveSlotCards_ChipsFitAndStatesDiffer()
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
            Assert.AreEqual("$78,038", SaveSlotsPanel.FormatCashChip(78038));
            Assert.AreEqual("NIGHT 6", SaveSlotsPanel.FormatNightBadge(saved));

            float gap = UiGameCards.ChipGap;
            float nightChip = UiGameCards.ChipWidth("NIGHT 6", true);
            float venueChip = UiGameCards.ChipWidth("Hotel Basement", true);
            float cashChip = UiGameCards.ChipWidth("$78,038", true);
            Assert.LessOrEqual(SaveSlotsPanel.CardNightX + nightChip, SaveSlotsPanel.CardNameX,
                "gece rozeti adın solunda");
            Assert.LessOrEqual(SaveSlotsPanel.CardNightX + venueChip + gap + cashChip,
                SaveSlotsPanel.CardTextRightLimit + 0.01f, "mekân + kasa çipleri Load'un solunda");
            Assert.GreaterOrEqual(SaveSlotsPanel.CardNameRect().width, 300f, "oyuncu adı için ferah alan");
            Assert.AreEqual(UiTheme.Green500, UiGameCards.ChipBackground(ChipTone.Green),
                "kasa yeşil çip");
            Assert.AreNotEqual(SaveSlotsPanel.AutosaveSurface, SaveSlotsPanel.CardBackgroundColor,
                "autosave kartı farklı yüzeyde");
            Assert.AreNotEqual(SaveSlotsPanel.EmptySurface, SaveSlotsPanel.CardBackgroundColor,
                "boş slot kartı farklı yüzeyde");
            Assert.AreEqual(SaveSlotsPanel.SlotCardState.Autosave, SaveSlotsPanel.StateFor(
                new SaveSlotSummary { SlotId = SaveSlots.Autosave, Exists = true, FileExists = true }));
            Assert.AreEqual(SaveSlotsPanel.SlotCardState.Empty, SaveSlotsPanel.StateFor(
                SaveSlotSummary.Empty(2)));
            Assert.AreEqual(SaveSlotSummary.Empty(2).SlotId, 2);
        }
    }
}
