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

            // Sabit aile alt sınırları (TMP runtime ölçümü yok; genişlikler sabit
            // tablo + glif ilerlemesinden gelir).
            Assert.That(UiGameCards.MinPriceChip, Is.GreaterThanOrEqualTo(112f), "fiyat çipi min 112");
            Assert.That(UiGameCards.PriceChipMinWidth("$1,000"), Is.GreaterThanOrEqualTo(124f),
                "$1,000 fiyat çipi min 124");
            Assert.That(UiGameCards.PriceChipMinWidth("$600"), Is.GreaterThanOrEqualTo(112f));
            Assert.That(UiGameCards.MinPrestigeChip, Is.GreaterThanOrEqualTo(140f), "prestij çipi min 140");
            Assert.That(UiGameCards.MinOwnedBadge, Is.GreaterThanOrEqualTo(96f), "OWNED/WORN rozeti");
            Assert.That(UiGameCards.MinLockedBadge, Is.GreaterThanOrEqualTo(100f), "LOCKED rozeti");
            Assert.That(UiGameCards.MinLockReasonChip, Is.GreaterThanOrEqualTo(150f), "kilit nedeni çipi");
            Assert.That(UiGameCards.MinRoleChip, Is.GreaterThanOrEqualTo(132f), "rol çipi");
            Assert.That(UiGameCards.MinWageChip, Is.GreaterThanOrEqualTo(128f), "maaş çipi");
            Assert.That(UiGameCards.MinTableChip, Is.GreaterThanOrEqualTo(150f), "masa ataması çipi");
            Assert.That(UiGameCards.MinTraitChip, Is.GreaterThanOrEqualTo(96f), "trait çipi");
            Assert.That(UiGameCards.MinStatChip, Is.GreaterThanOrEqualTo(92f), "stat çipi tabanı");
            Assert.That(UiGameCards.MinNightChip, Is.GreaterThanOrEqualTo(86f), "Night N çipi");
            Assert.That(UiGameCards.MinSaveNightChip, Is.GreaterThanOrEqualTo(104f), "kayıt NIGHT rozeti");
            Assert.That(UiGameCards.MinSaveSlotChip, Is.GreaterThanOrEqualTo(104f), "SLOT rozeti");
            Assert.That(UiGameCards.MinSaveVenueChip, Is.GreaterThanOrEqualTo(160f), "mekân çipi");
            Assert.That(UiGameCards.MinRibbon, Is.GreaterThanOrEqualTo(132f), "AUTOSAVE kurdelesi");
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
            Assert.AreEqual("$1,000", WardrobeShopPanel.FormatPriceChip(1000));
            // Kilit çipi kısa unvan adını taşır (çip şeridine sığar, ellipsis yok).
            Assert.AreEqual("Club Boss", WardrobeShopPanel.ShortLockReason("Requires title: Club Boss"));
            Assert.AreEqual("Back Room Owner",
                WardrobeShopPanel.ShortLockReason("Requires title: Back Room Owner"));
            Assert.AreEqual("King of the Harbor",
                WardrobeShopPanel.ShortLockReason("Requires title: King of the Harbor"));
            Assert.AreEqual("Other look", WardrobeShopPanel.ShortLockReason("Cut for the other look."));
            Assert.AreEqual("", WardrobeShopPanel.ShortLockReason(""));
            Assert.AreEqual("Needs Back Room Owner",
                WardrobeShopPanel.DetailLockText("Requires title: Back Room Owner"));

            // Satır içi çipler çip şeridine sığar. Kilitli satırda fiyat çipi yok:
            // prestij + kısa kilit nedeni. Alınabilir satırda prestij + fiyat.
            Rect strip = WardrobeShopPanel.RowChipStripScreenRect(0);
            float buyable = UiGameCards.RowWidth(
                UiGameCards.ChipWidth(WardrobeShopPanel.FormatPrestigeChip(100), true),
                UiGameCards.ChipWidth(WardrobeShopPanel.FormatPriceChip(120000), true));
            Assert.LessOrEqual(buyable, strip.width + 0.01f, "alınabilir satır: prestij + fiyat sığar");
            float lockedWorst = UiGameCards.RowWidth(
                UiGameCards.ChipWidth(WardrobeShopPanel.FormatPrestigeChip(100), true),
                UiGameCards.ChipWidth(WardrobeShopPanel.ShortLockReason("Requires title: King of the Harbor"), true));
            Assert.LessOrEqual(lockedWorst, strip.width + 0.01f, "kilitli satır: en uzun unvan adı sığar");
            Assert.Greater(strip.width, 400f, "çip şeridi ferah");

            // OWNED/WORN/LOCKED rozeti sağ üstte, çip şeridiyle çakışmaz.
            Rect badge = WardrobeShopPanel.RowStatusBadgeScreenRect(0);
            Assert.IsFalse(Overlaps(strip, badge), "rozet çip şeridine binmez");
            float ownedWidth = UiGameCards.ChipWidth("OWNED", true);
            float lockedWidth = UiGameCards.ChipWidth("LOCKED", true);
            Assert.LessOrEqual(ownedWidth, badge.width + 0.01f, "OWNED rozeti rozet kutusuna sığar");
            Assert.LessOrEqual(lockedWidth, badge.width + 0.01f, "LOCKED rozeti rozet kutusuna sığar");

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
        public void Wardrobe_DetailSlotChipUsesShortLabels_AndFitsCard()
        {
            Assert.AreEqual("SUIT", WardrobeShopPanel.SlotChipLabel(OutfitSlot.FullBody));
            Assert.AreEqual("HAT", WardrobeShopPanel.SlotChipLabel(OutfitSlot.Hat));
            Assert.AreEqual("GLASSES", WardrobeShopPanel.SlotChipLabel(OutfitSlot.Eyewear));
            Assert.AreEqual("ACCESSORY", WardrobeShopPanel.SlotChipLabel(OutfitSlot.Accessory));
            Assert.AreEqual("SHOES", WardrobeShopPanel.SlotChipLabel(OutfitSlot.Shoes));
            OutfitSlot[] slots =
            {
                OutfitSlot.FullBody, OutfitSlot.Hat, OutfitSlot.Eyewear, OutfitSlot.Accessory,
                OutfitSlot.Top, OutfitSlot.Bottom, OutfitSlot.Shoes, OutfitSlot.Hair
            };
            for (int i = 0; i < slots.Length; i++)
            {
                string label = WardrobeShopPanel.SlotChipLabel(slots[i]);
                float width = WardrobeShopPanel.DetailSlotChipWidthFor(label);
                Assert.LessOrEqual(width, WardrobeShopPanel.DetailInnerWidth + 0.01f,
                    label + " çipi detay kartına sığar");
                Assert.GreaterOrEqual(width, UiGameCards.ChipWidth(label, false, 16f, 24f) - 0.01f,
                    label + " çipi metne göre yeterince geniş");
            }
            Assert.LessOrEqual(UiGameCards.TextWidth("SUIT / JACKET", 16f, 0.64f),
                WardrobeShopPanel.DetailInnerWidth, "uzun 'SUIT / JACKET' etiketi artık kullanılmıyor");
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
                UiGameCards.ChipWidth("$60/night", true, 16f, 24f, UiGameCards.MinWageChip));
            Assert.LessOrEqual(StaffPanel.CardTextLeft + pips, StaffPanel.CardActionLeft + 0.01f,
                "nitelik çipleri eylem bandına binmez");

            // Rol çipleri tam rol adıyla (Dealer, Waiter, Security, Bartender...)
            // sığar; hiçbiri trait çipine ya da atama çipine binmez.
            string[] roles =
            {
                "Dealer", "Security", "Waiter", "Bartender", "Technician", "Cleaner", "Doorman",
                "Accountant", "Manager", "Artist"
            };
            float widestRole = 0f;
            for (int i = 0; i < roles.Length; i++)
            {
                float width = UiGameCards.ChipWidth(roles[i], true, 16f, 24f, UiGameCards.MinRoleChip);
                widestRole = Mathf.Max(widestRole, width);
                Assert.LessOrEqual(StaffPanel.CardRoleChipX + width, StaffPanel.CardTraitChipX + 0.01f,
                    roles[i] + " rol çipi trait çipinin solunda kalır");
            }
            float traitWidth = UiGameCards.ChipWidth("Light Fingers", true, 16f, 24f, UiGameCards.MinTraitChip);
            Assert.LessOrEqual(StaffPanel.CardTraitChipX + traitWidth, StaffPanel.CardRightEdge,
                "trait çipi kart içinde");
            float assignmentWorst = UiGameCards.ChipWidth("Blackjack Table", true, 16f, 24f,
                UiGameCards.MinTableChip);
            float assignmentLeft = StaffPanel.CardRightEdge - StaffPanel.CardPadX - assignmentWorst;
            Assert.LessOrEqual(StaffPanel.CardTraitChipX + traitWidth, assignmentLeft + 0.01f,
                "trait çipi en uzun atama çipine binmez");
            Assert.LessOrEqual(StaffPanel.CardTextLeft + StaffPanel.CardNameWidth,
                StaffPanel.CardRoleChipX, "ad sütunu rol çipinin solunda kalır");
            Assert.LessOrEqual(StaffPanel.CardActionLeft
                    + StaffPanel.ActionRowWidth("Leave", "Bonus $30", "Raise $66", "Assign", "Fire"),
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
                UiGameCards.ChipWidth("$60/night", true, 16f, 24f, UiGameCards.MinWageChip),
                UiGameCards.ChipWidth("Night 12", true, 16f, 24f, UiGameCards.MinNightChip));
            float hireLeft = StaffPanel.CardRightEdge - StaffPanel.CandidateHireWidth;
            Assert.LessOrEqual(chips, hireLeft + 0.01f, "aday çipleri Hire düğmesine binmez");
            Assert.GreaterOrEqual(StaffPanel.CandidateHireHeight, 44f, "Hire 44 px");
            Assert.LessOrEqual(StaffPanel.CardActionTop + StaffPanel.CardActionHeight,
                StaffPanel.CandidateRowHeight + 40f, "aday kartı yüksekliği eylem bandını taşımaz");
            Assert.LessOrEqual(16f + StaffPanel.CandidateHireHeight, StaffPanel.CandidateRowHeight,
                "Hire düğmesi aday kartına sığar");

            // Aday rol çipi: "Security" / "Bartender" tam sığar, Hire düğmesine binmez.
            float candidateRoleRight = StaffPanel.CardRoleChipX - 10f
                + UiGameCards.ChipWidth("Technician", true, 16f, 24f, UiGameCards.MinRoleChip);
            Assert.LessOrEqual(candidateRoleRight, hireLeft + 0.01f, "aday rol çipi Hire'a binmez");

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
            float nightChip = UiGameCards.ChipWidth("NIGHT 6", true, 16f, 24f, UiGameCards.MinSaveNightChip);
            float venueChip = UiGameCards.ChipWidth("Hotel Basement", true, 16f, 24f,
                UiGameCards.MinSaveVenueChip);
            float cashChip = UiGameCards.ChipWidth("$78,038", true, 16f, 24f, UiGameCards.MinSaveCashChip);
            Assert.LessOrEqual(SaveSlotsPanel.CardNightX + nightChip, SaveSlotsPanel.CardNameX,
                "gece rozeti adın solunda");
            // Autosave kurdelesi (AUTOSAVE + ay ikonu) gece rozetine binmez.
            float ribbonWidth = Mathf.Max(UiGameCards.MinRibbon,
                UiGameCards.ChipWidth("AUTOSAVE", true, 16f, 24f, UiGameCards.MinRibbon));
            Assert.That(ribbonWidth, Is.GreaterThanOrEqualTo(132f), "AUTOSAVE kurdelesi 132 px");
            Assert.LessOrEqual(14f + ribbonWidth + 8f, SaveSlotsPanel.CardNightX + 0.01f,
                "AUTOSAVE kurdelesi gece rozetinin solunda biter");
            Assert.GreaterOrEqual(UiGameCards.ChipLabelWidth("AUTOSAVE", true), 80f + 2f, "AUTOSAVE tam sığar");
            // "NIGHT 12" en geniş gece rozeti; ad sütununa taşmaz.
            Assert.LessOrEqual(SaveSlotsPanel.CardNightX
                    + UiGameCards.ChipWidth("NIGHT 12", true, 16f, 24f, UiGameCards.MinSaveNightChip),
                SaveSlotsPanel.CardNameX + 0.01f, "NIGHT 12 rozeti ad sütununa taşmaz");
            Assert.LessOrEqual(UiGameCards.ChipWidth("SLOT 3", true, 16f, 24f, UiGameCards.MinSaveSlotChip),
                SaveSlotsPanel.CardSlotTagReserve + 0.01f, "SLOT n etiketi için ayrılan pay yeter");
            Assert.LessOrEqual(UiGameCards.ChipWidth("EMPTY", true),
                SaveSlotsPanel.CardNameX - SaveSlotsPanel.CardNightX - 8f + 0.01f, "EMPTY rozeti sığar");
            Assert.LessOrEqual(SaveSlotsPanel.CardMedallionRect().yMax, SaveSlotsPanel.CardHeight - 8f,
                "72 px madalyon kart içinde");
            Assert.LessOrEqual(SaveSlotsPanel.CardMedallionRect().xMax, SaveSlotsPanel.CardNightX,
                "madalyon rozet/çip sütununun solunda");
            Assert.LessOrEqual(SaveSlotsPanel.CardNightX + Mathf.Min(
                    UiGameCards.ChipWidth("The Grand Imperial Harbor Pavilion", true, 16f, 24f, UiGameCards.MinSaveVenueChip),
                    SaveSlotsPanel.CardVenueChipMaxWidth) + gap + cashChip,
                SaveSlotsPanel.CardTextRightLimit + 0.01f, "en uzun mekân adı bile Load'un solunda kalır");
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

        // ------------------------------------------------------------
        // r13 rötuş: çip metinleri tam sığar (ellipsis yok) — TMP ölçüm tablosu
        // ------------------------------------------------------------

        [Test]
        public void ChipLabelWidthsCoverMeasuredBoldLabels_NoEllipsis()
        {
            // Barlow-Bold 16 px gerçek genişlikler (PIL, px). Çip genişliği bu
            // ölçülerin ÜZERİNDE olmalı; runtime'da TMP preferredWidth kullanılmaz.
            var measured = new (string Label, bool Icon, float Px)[]
            {
                ("$600", true, 36f), ("$900", true, 36f), ("$1,000", true, 46f), ("$9,999", true, 49f),
                ("$120,000", true, 64f), ("+80 Prestige", true, 90f), ("+100 Prestige", true, 96f),
                ("+120 Prestige", true, 96f), ("OWNED", true, 54f), ("WORN", true, 45f), ("LOCKED", true, 58f),
                ("AUTOSAVE", true, 80f), ("EMPTY", true, 49f), ("SLOT 1", true, 47f), ("NIGHT 12", true, 62f),
                ("SUIT", false, 33f), ("HAT", false, 30f), ("GLASSES", false, 69f),
                ("ACCESSORY", false, 90f), ("Other look", true, 74f), ("Back Room Owner", true, 130f),
                ("Club Boss", true, 70f), ("King of the Harbor", true, 128f),
                ("Dealer", true, 46f), ("Waiter", true, 47f), ("Security", true, 61f),
                ("Bartender", true, 72f), ("Manager", true, 60f), ("Technician", true, 79f),
                ("Accountant", true, 85f), ("Cleaner", true, 55f), ("Doorman", true, 64f),
                ("Artist", true, 41f), ("Hidden trait", true, 83f), ("Trait ?", true, 44f),
                ("Unknown trait", true, 101f), ("Light Fingers", true, 94f), ("$60/night", true, 72f),
                ("$22/night", true, 72f), ("$132/night", true, 78f), ("Night 12", true, 57f),
                ("Hi-Lo Table", true, 81f), ("Roulette Table", true, 104f), ("Blackjack Table", true, 112f),
                ("Wants leave", true, 86f), ("No table", true, 59f), ("Floater", true, 51f),
                ("On leave", true, 60f), ("Hotel Basement", true, 113f), ("Back Room", true, 80f),
                ("No save yet", true, 82f), ("Damaged save", true, 102f), ("(12)", false, 27f),
                ("Assign", false, 49f)
            };
            for (int i = 0; i < measured.Length; i++)
            {
                var row = measured[i];
                float icon = row.Icon ? UiGameCards.ChipIconSize + UiGameCards.ChipIconGap : 0f;
                float needed = row.Px + 2f * UiGameCards.ChipPadX + icon + 2f;
                float chipWidth = UiGameCards.ChipWidth(row.Label, row.Icon);
                Assert.GreaterOrEqual(chipWidth, needed,
                    row.Label + " çipi metne göre dar (çip " + chipWidth.ToString("0.0") + " px, gereken "
                    + needed.ToString("0.0") + " px)");
                Assert.GreaterOrEqual(UiGameCards.ChipLabelWidth(row.Label, row.Icon), row.Px + 2f,
                    row.Label + " etiket kutusu gerçek genişlikten küçük (ellipsis riski)");
                // Etiket kutusu çip içinde kalır.
                float cursor = UiGameCards.ChipPadX + icon;
                Assert.LessOrEqual(cursor + UiGameCards.ChipLabelWidth(row.Label, row.Icon),
                    chipWidth + 0.01f, row.Label + " etiketi çip dışına taşar");
            }
            // Metin büyüdükçe çip büyür (sabit kesme yok).
            Assert.Greater(UiGameCards.ChipWidth("$120,000", true), UiGameCards.ChipWidth("$600", true));
            Assert.Greater(UiGameCards.ChipWidth("King of the Harbor", true),
                UiGameCards.ChipWidth("Club Boss", true));
            // Aile alt sınırları: efektif genişlik = max(aile, metin).
            Assert.AreEqual(UiGameCards.MinPrestigeChip,
                UiGameCards.ChipWidth("+80 Prestige", true, 16f, 24f, UiGameCards.MinPrestigeChip), 0.01f,
                "+80 Prestige çipi 140 px tabanına oturur");
            Assert.GreaterOrEqual(UiGameCards.ChipWidth("$600", true, 16f, 24f, UiGameCards.PriceChipMinWidth("$600")),
                112f, "$600 çipi min 112 px");
            Assert.GreaterOrEqual(UiGameCards.ChipWidth("$1,000", true, 16f, 24f, UiGameCards.PriceChipMinWidth("$1,000")),
                124f, "$1,000 çipi min 124 px");
            Assert.GreaterOrEqual(UiGameCards.ChipWidth("Other look", true, 16f, 24f, UiGameCards.MinLockReasonChip),
                150f, "kilit nedeni çipi min 150 px");
        }

        [Test]
        public void Wardrobe_ActionButtonsKeepIconOutsideTextArea()
        {
            Rect label = WardrobeShopPanel.ActionButtonLabelRect();
            Assert.LessOrEqual(WardrobeShopPanel.ActionButtonIconRight + 8f, label.xMin,
                "ikon sağ kenarı metin alanının en az 8 px solunda");
            Assert.AreEqual(WardrobeShopPanel.ButtonTextLeft, label.xMin, 0.01f);
            Assert.LessOrEqual(label.xMax, WardrobeShopPanel.ButtonWidth - WardrobeShopPanel.ButtonTextRightPad + 0.01f,
                "metin alanı sağ payı korur");
            // 22 px'te tam sığan etiketler (TMP oto-küçültme olmadan).
            string[] fullSize = { "Buy $600", "Wear", "Remove", "Owned" };
            for (int i = 0; i < fullSize.Length; i++)
            {
                float text = UiGameCards.ChipTextWidth(fullSize[i], WardrobeShopPanel.ButtonFontSize);
                Assert.LessOrEqual(text, label.width + 0.01f,
                    fullSize[i] + " metni ikon dışındaki alana 22 px'te sığar (" + text.ToString("0.0") + " / "
                    + label.width.ToString("0.0") + ")");
            }
            // Uzun fiyatlar (22 px'te sığmazsa) en küçük punto 16'da tam sığar (ellipsis yok).
            // (Mağaza parçaları en fazla dört haneli; $9,999 üst sınır kabul edilir.)
            string[] shrinkable = { "Buy $1,000", "Buy $9,999" };
            for (int i = 0; i < shrinkable.Length; i++)
            {
                float text = UiGameCards.ChipTextWidth(shrinkable[i], 16f);
                Assert.LessOrEqual(text, label.width + 0.01f,
                    shrinkable[i] + " metni 16 px'te ikon dışındaki alana sığar (" + text.ToString("0.0") + " / "
                    + label.width.ToString("0.0") + ")");
            }
            foreach (int index in new[] { 0, 1, 2 })
            {
                Rect button = WardrobeShopPanel.ActionButtonScreenRect(index);
                Assert.That(button.height, Is.GreaterThanOrEqualTo(44f));
            }
        }

        [Test]
        public void Wardrobe_RightColumnKeepsExtraRightPadding()
        {
            Rect panel = WardrobeShopPanel.PanelScreenRect();
            float frameLineX = panel.xMax - WardrobeShopPanel.VisibleFrameInset;
            Rect quality = WardrobeShopPanel.QualityTextScreenRect();
            Rect detail = WardrobeShopPanel.DetailScreenRect();
            Rect remove = WardrobeShopPanel.ActionButtonScreenRect(2);
            Assert.AreEqual(quality.xMax, detail.xMax, 0.01f, "kalite çipi ve detay kartı aynı sağ hizalı");
            Assert.AreEqual(quality.xMax, remove.xMax, 0.01f, "Remove düğmesi aynı sağ hizalı");
            Assert.GreaterOrEqual(WardrobeShopPanel.ContentRightInset, 96f, "sağ iç pay 96 px (çerçeveden ≥ %70)");
            Assert.GreaterOrEqual(frameLineX - quality.xMax, 70f, "Quality metni çerçeve çizgisinden ≥70 px içeride");
            Assert.LessOrEqual(quality.xMax, panel.xMax - 90f, "panel dış kenarından ≥90 px");
            Assert.GreaterOrEqual(WardrobeShopPanel.DetailInnerWidth, 130f, "detay kartı içeriği okunur genişlikte");
            Rect preview = WardrobeShopPanel.PreviewScreenRect();
            Rect viewport = WardrobeShopPanel.ViewportScreenRect();
            Rect scrollbar = WardrobeShopPanel.ScrollbarScreenRect();
            Assert.IsFalse(Overlaps(viewport, scrollbar), "viewport/scrollbar çakışmaz");
            Assert.IsFalse(Overlaps(scrollbar, preview), "scrollbar/prova çakışmaz");
            Assert.IsFalse(Overlaps(preview, detail), "prova/detay çakışmaz");
            Assert.LessOrEqual(preview.x + preview.width, detail.x - 8f, "prova ile detay arası nefes");
            AssertInside(preview, panel, "prova kartı");
            AssertInside(detail, panel, "detay kartı");
        }

        [Test]
        public void Staff_CandidateFirstViewShowsTwoRows_NoHalfRow()
        {
            // 3 personel + 3 aday + 1 atama + 8 kilitli rol: ilk görünüm 3 kadro +
            // 2 aday kartını tam gösterir; 3. aday tamamen altında kalır.
            StaffPanel.SectionLayout layout = StaffPanel.ComputeLayout(3, 3, 1, 8);
            float cap = StaffPanel.DefaultViewportCap(layout);
            Assert.That(cap, Is.InRange(600f, 620f), "ilk görünüm üst sınırı 2 aday satırına oturur");
            float viewport = StaffPanel.ChooseViewportHeight(layout, Mathf.Min(StaffPanel.ViewportHeight, cap));
            Assert.LessOrEqual(viewport, cap + 0.01f);
            Assert.IsTrue(StaffPanel.IsCleanScrollWindow(layout, 0f, viewport, 0f), "ilk görünümde yarım satır yok");
            float row1Bottom = layout.CandidateList.y + StaffPanel.CandidateRowHeight;
            float row2Bottom = layout.CandidateList.y + 2f * StaffPanel.CandidateRowHeight + StaffPanel.RowSpacing;
            float row3Top = layout.CandidateList.y + 2f * (StaffPanel.CandidateRowHeight + StaffPanel.RowSpacing);
            Assert.LessOrEqual(row2Bottom, viewport - 2f, "2. aday kartı alt kenarda kırpılmaz (nefes payı)");
            Assert.GreaterOrEqual(row3Top, viewport - 0.01f, "3. aday tamamen viewport altında (kesilen piksel yok)");
            Assert.Less(row1Bottom, row2Bottom);
            StringAssert.Contains("Scroll for more", StaffPanel.FormatScrollHint(layout.ContentHeight, viewport),
                "3. aday için 'Scroll for more' ipucu görünür");
            // 2 veya daha az adayda üst sınır uygulanmaz (tümü görünür).
            StaffPanel.SectionLayout two = StaffPanel.ComputeLayout(3, 2, 1, 8);
            Assert.AreEqual(float.MaxValue, StaffPanel.DefaultViewportCap(two));
            // Tek kadro satırında (Fix9 senaryosu) sınır yok: 3 aday da görünür.
            StaffPanel.SectionLayout one = StaffPanel.ComputeLayout(1, 3, 1, 8);
            Assert.AreEqual(float.MaxValue, StaffPanel.DefaultViewportCap(one));
            float oneViewport = StaffPanel.ChooseViewportHeight(one);
            Assert.LessOrEqual(one.CandidateList.yMax, oneViewport + 0.01f, "tek kadroda 3 aday tam görünür");
        }

        [Test]
        public void Staff_AssignmentRowPiecesFitContentWidth()
        {
            // Atama satırı: ikon madalyonu + metin + krem "Assign" kapsülü tek satırda.
            float rightEdge = StaffPanel.CardRightEdge;
            float pillLeft = rightEdge - StaffPanel.AssignmentPillRight - StaffPanel.AssignmentPillWidth;
            float textWidth = rightEdge - StaffPanel.AssignmentTextLeft - StaffPanel.AssignmentPillWidth
                - StaffPanel.AssignmentPillRight - 16f;
            Assert.GreaterOrEqual(StaffPanel.AssignmentTextLeft,
                StaffPanel.AssignmentIconX + StaffPanel.AssignmentIconSize + 8f, "ikon metnin solunda, 10 px nefes");
            Assert.GreaterOrEqual(textWidth, 900f, "atama metni için geniş alan");
            for (int i = 0; i < 6; i++)
            {
                float w = UiGameCards.TextWidth("Blackjack Table  ·  Dealer: Mehmet Yılmaz", StaffPanel.AssignmentFontSize, 0.62f);
                Assert.LessOrEqual(w, textWidth + 0.01f, "uzun atama metni sığar");
            }
            Assert.LessOrEqual(pillLeft, rightEdge, "Assign kapsülü satır içinde");
            Assert.LessOrEqual(UiGameCards.ChipWidth("Assign", false, 16f, StaffPanel.AssignmentPillHeight),
                StaffPanel.AssignmentPillWidth + 0.01f, "Assign metni kapsüle sığar");
            Assert.GreaterOrEqual(StaffPanel.AssignmentIconSize, 24f, "atama ikonu okunur");
            Assert.LessOrEqual(StaffPanel.AssignmentRowHeight, 44f, "atama satırı kompakt (44 px)");
        }
    }
}
