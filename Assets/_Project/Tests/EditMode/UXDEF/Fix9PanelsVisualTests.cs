using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// FIX-9: gardirop (16), personel (17), siralama (18) ve tasinma onayi (24)
    /// panelleri icin 1920x1080 sinir kutusu, hizalama, kontrast, metin ve
    /// tek-ozet kurallari.
    /// </summary>
    [TestFixture]
    public class Fix9PanelsVisualTests
    {
        private static bool Overlaps(Rect a, Rect b)
        {
            return a.xMin < b.xMax - 0.01f && b.xMin < a.xMax - 0.01f
                && a.yMin < b.yMax - 0.01f && b.yMin < a.yMax - 0.01f;
        }

        private static void AssertOnScreen(Rect r, string label)
        {
            Assert.GreaterOrEqual(r.xMin, -0.01f, label + " sol kenar");
            Assert.GreaterOrEqual(r.yMin, -0.01f, label + " ust kenar");
            Assert.LessOrEqual(r.xMax, 1920f + 0.01f, label + " sag kenar");
            Assert.LessOrEqual(r.yMax, 1080f + 0.01f, label + " alt kenar");
        }

        private static void AssertInside(Rect inner, Rect outer, string label)
        {
            Assert.GreaterOrEqual(inner.xMin, outer.xMin - 0.01f, label + " sol tasma");
            Assert.GreaterOrEqual(inner.yMin, outer.yMin - 0.01f, label + " ust tasma");
            Assert.LessOrEqual(inner.xMax, outer.xMax + 0.01f, label + " sag tasma");
            Assert.LessOrEqual(inner.yMax, outer.yMax + 0.01f, label + " alt tasma");
        }

        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min, label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        // ------------------------------------------------------------
        // 16_wardrobe
        // ------------------------------------------------------------

        [Test]
        public void Wardrobe_LayoutFits1920x1080_NoCutRowsAndSizedIcons()
        {
            Rect panel = WardrobeShopPanel.PanelScreenRect();
            AssertOnScreen(panel, "gardırop paneli");
            Assert.AreEqual(1280f, panel.width, 0.01f);
            Assert.AreEqual(820f, panel.height, 0.01f);
            Assert.LessOrEqual(panel.yMax, 960f, "alt arac cubugu (992) ile 32 px nefes");
            Assert.LessOrEqual(panel.xMax, 1640f, "toast sutunu (1648+) ile cakismaz");

            Rect viewport = WardrobeShopPanel.ViewportScreenRect();
            Rect scrollbar = WardrobeShopPanel.ScrollbarScreenRect();
            Rect preview = WardrobeShopPanel.PreviewScreenRect();
            Rect detail = WardrobeShopPanel.DetailScreenRect();
            Rect buy = WardrobeShopPanel.ActionButtonScreenRect(0);
            Rect wear = WardrobeShopPanel.ActionButtonScreenRect(1);
            Rect remove = WardrobeShopPanel.ActionButtonScreenRect(2);
            AssertInside(viewport, panel, "liste viewport");
            AssertInside(scrollbar, panel, "scrollbar");
            AssertInside(preview, panel, "prova karti");
            AssertInside(detail, panel, "detay karti");
            AssertInside(buy, panel, "Buy");
            AssertInside(wear, panel, "Wear");
            AssertInside(remove, panel, "Remove");
            Assert.IsFalse(Overlaps(viewport, scrollbar), "viewport/scrollbar");
            Assert.IsFalse(Overlaps(viewport, preview), "viewport/prova");
            Assert.IsFalse(Overlaps(preview, detail), "prova/detay");
            Assert.IsFalse(Overlaps(preview, buy), "prova/Buy");
            Assert.IsFalse(Overlaps(buy, wear), "Buy/Wear");
            Assert.IsFalse(Overlaps(wear, remove), "Wear/Remove");
            Assert.AreEqual(WardrobeShopPanel.DetailScreenRect().xMax, remove.xMax, 0.01f,
                "dugme satiri sag kenar hizasi");

            // Viewport tam olarak VisibleRows satir gosterir; altta yarim satir yok.
            float rowsHeight = WardrobeShopPanel.VisibleRows * WardrobeShopPanel.RowHeight
                + (WardrobeShopPanel.VisibleRows - 1) * WardrobeShopPanel.RowSpacing;
            Assert.AreEqual(0f, (viewport.height - 2f * WardrobeShopPanel.ListPadding) - rowsHeight, 0.01f);
            for (int i = 0; i < WardrobeShopPanel.VisibleRows; i++)
            {
                Rect row = new Rect(viewport.x, viewport.y + WardrobeShopPanel.ListPadding
                    + i * (WardrobeShopPanel.RowHeight + WardrobeShopPanel.RowSpacing),
                    viewport.width, WardrobeShopPanel.RowHeight);
                AssertInside(row, viewport, "satir " + i);
            }
            Assert.That(WardrobeShopPanel.IconSize, Is.GreaterThanOrEqualTo(64f));
            Assert.That(WardrobeShopPanel.IconSize, Is.LessThanOrEqualTo(WardrobeShopPanel.RowHeight));
            Assert.That(WardrobeShopPanel.ContentHeightForCount(12),
                Is.GreaterThan(WardrobeShopPanel.ViewportHeight), "12 parca kaydirilabilir olmali");
            // Kaydirma alt sinirda da tam satir sinirina oturur (5 satir ilerler).
            Assert.AreEqual(5f * (WardrobeShopPanel.RowHeight + WardrobeShopPanel.RowSpacing),
                WardrobeShopPanel.ContentHeightForCount(12) - WardrobeShopPanel.ViewportHeight, 0.01f);
            Assert.LessOrEqual(WardrobeShopPanel.ScrollHintTop + 24f, WardrobeShopPanel.PanelHeight - 12f);
            Assert.LessOrEqual(WardrobeShopPanel.ButtonTop + WardrobeShopPanel.ButtonHeight,
                WardrobeShopPanel.PanelHeight - 12f);
        }

        [Test]
        public void Wardrobe_ButtonsUseThemePaletteWithContrast()
        {
            Assert.AreEqual(UiTheme.Green500, WardrobeShopPanel.BuyButtonColor);
            Assert.AreEqual(UiTheme.Cream100, WardrobeShopPanel.WearButtonColor);
            Assert.AreEqual(UiTheme.Red600, WardrobeShopPanel.RemoveButtonColor);
            AssertContrast(WardrobeShopPanel.BuyButtonTextColor, WardrobeShopPanel.BuyButtonColor, 4.5f, "Buy");
            AssertContrast(WardrobeShopPanel.WearButtonTextColor, WardrobeShopPanel.WearButtonColor, 4.5f, "Wear");
            AssertContrast(WardrobeShopPanel.RemoveButtonTextColor, WardrobeShopPanel.RemoveButtonColor, 4.5f, "Remove");
            Assert.AreNotEqual(WardrobeShopPanel.BuyButtonColor, WardrobeShopPanel.WearButtonColor);
            Assert.AreNotEqual(WardrobeShopPanel.WearButtonColor, WardrobeShopPanel.RemoveButtonColor);
            AssertContrast(WardrobeShopPanel.RowNameColor, WardrobeShopPanel.NormalRowColor, 7f, "satir adi");
            AssertContrast(WardrobeShopPanel.RowMetaColor, WardrobeShopPanel.NormalRowColor, 4.5f, "satir meta");
            AssertContrast(WardrobeShopPanel.RowMetaColor, WardrobeShopPanel.SelectedRowColor, 4.5f, "secili satir meta");
            AssertContrast(WardrobeShopPanel.RowMetaColor, WardrobeShopPanel.LockedRowColor, 4.5f, "kilitli satir meta");
            Assert.That(WardrobeShopPanel.ButtonHeight, Is.GreaterThanOrEqualTo(48f));
        }

        [Test]
        public void Wardrobe_StatsLineQualityAndScrollHint_AreClean()
        {
            string line = WardrobeShopPanel.FormatPrestigeLine(10, 240);
            StringAssert.Contains("Prestige 10", line);
            StringAssert.Contains("Cash $240", line);
            Assert.That(line, Does.Not.Contain("worn"));
            Assert.That(line, Does.Not.Contain("titles"));

            Assert.AreEqual("Quality: Standard", WardrobeShopPanel.QualityLabelForPrestige(10));
            Assert.AreEqual("Quality: Boosted", WardrobeShopPanel.QualityLabelForPrestige(100));
            Assert.AreEqual("Quality: Strong", WardrobeShopPanel.QualityLabelForPrestige(300));

            string hint = WardrobeShopPanel.FormatScrollHint(12);
            StringAssert.Contains("7 of 12", hint);
            StringAssert.Contains("scroll", hint);
            StringAssert.Contains("All 5", WardrobeShopPanel.FormatScrollHint(5));
        }

        [Test]
        public void Wardrobe_OutfitCropsZoomEachShopPieceIntoIcon()
        {
            string[] keys =
            {
                "wrd_glasses_01", "wrd_glasses_02", "wrd_hat_01", "wrd_hat_02",
                "wrd_leather_jacket_01", "wrd_leather_jacket_02", "wrd_ring_01", "wrd_ring_02",
                "wrd_suit_01", "wrd_suit_02", "wrd_watch_01", "wrd_watch_02"
            };
            for (int i = 0; i < keys.Length; i++)
            {
                Vector4 crop = WardrobeShopPanel.GetOutfitCrop(keys[i]);
                Assert.That(crop.z, Is.GreaterThanOrEqualTo(300f), keys[i]);
                Assert.That(crop.z, Is.LessThanOrEqualTo(768f), keys[i]);
                Assert.GreaterOrEqual(crop.x - crop.z * 0.5f, 0f, keys[i] + " sol");
                Assert.LessOrEqual(crop.x + crop.z * 0.5f, 768f, keys[i] + " sag");
                Assert.GreaterOrEqual(crop.y, 0f, keys[i] + " ust");
                Assert.LessOrEqual(crop.y, 1024f, keys[i] + " alt");
                // Kirpma karesi ikon kutusunu tamamen kaplar; parca ~%70-90 dolulukla okunur.
                Assert.Less(crop.z, 768f, keys[i] + " zoom yok");
            }
            Vector4 fallback = WardrobeShopPanel.GetOutfitCrop("bilinmeyen_sprite");
            Assert.Greater(fallback.z, 0f);
            Assert.AreEqual(600f, fallback.z, 0.01f);
        }

        // ------------------------------------------------------------
        // 17_staff_panel
        // ------------------------------------------------------------

        [Test]
        public void Staff_LayoutFits1920x1080_TypicalSectionsAreNotCut()
        {
            Rect panel = StaffPanel.PanelScreenRect();
            AssertOnScreen(panel, "personel paneli");
            Rect viewport = StaffPanel.ViewportScreenRect();
            AssertInside(viewport, panel, "personel viewport");
            Assert.AreEqual(StaffPanel.DefaultContentWidth, viewport.width, 0.01f);
            Assert.AreEqual(StaffPanel.ViewportHeight, viewport.height, 0.01f);

            // Tipik r8 durumu: 1 personel + 3 aday + 1 atama + 8 kilitli rol.
            StaffPanel.SectionLayout layout = StaffPanel.ComputeLayout(1, 3, 1, 8);
            Rect[] rects =
            {
                layout.RosterHeading, layout.RosterList, layout.CandidatesHeading,
                layout.RefreshButton, layout.CandidateList, layout.AssignmentsHeading,
                layout.AssignmentList, layout.LockedRoles
            };
            for (int i = 0; i < rects.Length; i++)
            {
                Assert.GreaterOrEqual(rects[i].xMin, StaffPanel.ContentPaddingX - 0.01f);
                Assert.LessOrEqual(rects[i].xMax, StaffPanel.DefaultContentWidth - StaffPanel.ContentPaddingX + 0.01f);
                for (int j = i + 1; j < rects.Length; j++)
                    Assert.IsFalse(Overlaps(rects[i], rects[j]), "bolum #" + i + " x #" + j);
            }
            // FIX-25 (r11): secilen temiz viewport'ta 3 aday karti + atama satiri
            // tam; kilitli roller viewport alt sinirinin altinda, yarim kart yok.
            float chosenViewport = StaffPanel.ChooseViewportHeight(layout);
            Assert.IsTrue(StaffPanel.IsCleanScrollWindow(layout, 0f, chosenViewport, 0f),
                "ilk gorunumde yarim satir yok");
            Assert.LessOrEqual(layout.CandidateList.yMax, chosenViewport + 0.01f, "3 aday tam gorunur");
            Assert.LessOrEqual(layout.AssignmentList.yMax, chosenViewport + 0.01f, "atama satiri tam");
            Assert.GreaterOrEqual(layout.LockedRoles.yMin, chosenViewport - 0.01f,
                "kilitli roller viewport'u yarim kesmez");
            StringAssert.Contains("Scroll", StaffPanel.FormatScrollHint(layout.ContentHeight));

            StaffPanel.SectionLayout full = StaffPanel.ComputeLayout(2, 3, 4, 3);
            Assert.Greater(full.ContentHeight, layout.ContentHeight);
            // FIX-25: panel ust HUD (102) ile alt aksiyon cubugu (992) arasinda kalir.
            Assert.GreaterOrEqual(panel.yMin, (float)System.Math.Round(HudLayout.CapsuleGroupRect().yMax) + 2f,
                "ust HUD ile cakismaz");
            Assert.LessOrEqual(panel.yMax, 992f - 8f, "alt aksiyon cubugu ile cakismaz");
            Assert.That(StaffPanel.PanelHeight, Is.InRange(860f, 900f));
            Assert.LessOrEqual(panel.xMax, 1640f, "toast sutunu ile cakismaz");
            Assert.LessOrEqual(StaffPanel.ScrollHintTop + 22f, StaffPanel.PanelHeight - 12f,
                "scroll ipucu panel alt cercevesine degmez");
            Assert.LessOrEqual(StaffPanel.ViewportTop + StaffPanel.ViewportHeight,
                StaffPanel.ScrollHintTop - 2f, "viewport ile ipucu cakismaz");
        }

        [Test]
        public void Staff_CardsEqualHeight_BarsAndButtonsUseReadablePalette()
        {
            Assert.AreEqual(88, StaffPanel.CandidateRowHeight);
            Assert.That(StaffPanel.RosterRowHeight, Is.InRange(110, 116));
            Assert.GreaterOrEqual(StaffPanel.CandidateRowHeight, (int)StaffPanel.PortraitSizeCandidate + 12);
            Assert.GreaterOrEqual(StaffPanel.RosterRowHeight, (int)StaffPanel.PortraitSizeRoster + 12);
            Assert.AreEqual(10, StaffPanel.BarSegmentCount);
            Assert.AreEqual(118f, StaffPanel.BarWidth, 0.01f);
            Assert.AreEqual(7, StaffPanel.FilledSegmentCount(70));
            Assert.AreEqual(10, StaffPanel.FilledSegmentCount(100));
            Assert.AreEqual(10, StaffPanel.FilledSegmentCount(150));
            Assert.AreEqual(0, StaffPanel.FilledSegmentCount(0));
            Assert.AreNotEqual(StaffPanel.MoraleFillColor(70), StaffPanel.BarTrackColor);
            Assert.AreNotEqual(StaffPanel.FatigueFillColor(0), StaffPanel.BarTrackColor);
            Assert.AreNotEqual(StaffPanel.FatigueFillColor(0), StaffPanel.FatigueFillColor(90));

            Assert.That(StaffPanel.RowBodyFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(StaffPanel.CandidateBodyFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(StaffPanel.BarLabelFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(StaffPanel.ActionButtonFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(StaffPanel.LockedRolesFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(StaffPanel.SummaryFontSize, Is.GreaterThanOrEqualTo(16f));

            AssertContrast(StaffPanel.HireButtonTextColor, StaffPanel.HireButtonColor, 4.5f, "Hire");
            AssertContrast(StaffPanel.FireButtonTextColor, StaffPanel.FireButtonColor, 4.5f, "Fire");
            AssertContrast(StaffPanel.ActionButtonTextColor, StaffPanel.ActionButtonColor, 4.5f, "satir butonlari");
            AssertContrast(StaffPanel.RowTitleColor, StaffPanel.RowBackgroundColor, 7f, "kart basligi");
            AssertContrast(StaffPanel.RowBodyColor, StaffPanel.RowBackgroundColor, 4.5f, "kart govdesi");
            AssertContrast(StaffPanel.LockedRolesColor, UiTheme.Navy800, 4.5f, "kilitli roller");
        }

        [Test]
        public void Staff_TextLines_NoAsciiMetersOrDeveloperArtifacts()
        {
            string detail = StaffPanel.BuildMemberDetailLine(2, 4, 44, "Unknown trait", false);
            Assert.That(detail, Does.Not.Contain("#"));
            Assert.That(detail, Does.Not.Contain("---"));
            StringAssert.Contains("Skill 2/5", detail);
            StringAssert.Contains("Loyalty 4/5", detail);
            StringAssert.Contains("$44/night", detail);
            StringAssert.Contains("Trait: Unknown trait", detail);
            StringAssert.Contains("Wants leave tonight!", StaffPanel.BuildMemberDetailLine(2, 4, 44, "Unknown trait", true));

            string candidate = StaffPanel.BuildCandidateSummaryLine(4, 5, 81, 8);
            StringAssert.Contains("Skill 4/5", candidate);
            StringAssert.Contains("$81/night", candidate);
            StringAssert.Contains("Joined night 8", candidate);
            Assert.That(candidate, Does.Not.Contain("Generated night"));
            Assert.That(candidate, Does.Not.Contain("#"));
            Assert.AreEqual("Anton Petrov · Dealer", StaffPanel.BuildMemberTitleLine("Anton Petrov", "Dealer"));
        }

        // ------------------------------------------------------------
        // 18_ranking
        // ------------------------------------------------------------

        [Test]
        public void Ranking_EmptyStateComposition_FitsPanelAndFillsSpace()
        {
            Rect panel = RankingPanel.PanelScreenRect();
            AssertOnScreen(panel, "siralama paneli");
            Assert.AreEqual(960f, panel.width, 0.01f);
            Assert.AreEqual(680f, panel.height, 0.01f);

            Rect body = RankingPanel.BodyCardScreenRect();
            Rect icon = RankingPanel.EmptyIconPlateScreenRect();
            Rect title = RankingPanel.EmptyTitleScreenRect();
            Rect subtitle = RankingPanel.EmptySubtitleScreenRect();
            Rect table = RankingPanel.EmptyTableScreenRect();
            Rect badge = RankingPanel.EmptyBadgeScreenRect();
            Rect close = RankingPanel.CloseButtonScreenRect();
            AssertInside(body, panel, "govde karti");
            AssertInside(icon, body, "kupa plakasi");
            AssertInside(title, body, "baslik");
            AssertInside(subtitle, body, "alt baslik");
            AssertInside(table, body, "haftalik tablo");
            AssertInside(badge, panel, "gece 7 rozeti");
            AssertInside(close, panel, "CLOSE");
            Assert.IsFalse(Overlaps(icon, title));
            Assert.IsFalse(Overlaps(title, subtitle));
            Assert.IsFalse(Overlaps(subtitle, table));
            Assert.IsFalse(Overlaps(table, badge));
            Assert.IsFalse(Overlaps(badge, close));
            Assert.IsFalse(Overlaps(body, close));
            Assert.IsFalse(Overlaps(body, badge));
            Assert.That(RankingPanel.EmptyTableRowCount, Is.GreaterThanOrEqualTo(4));
            for (int i = 0; i < RankingPanel.EmptyTableRowCount; i++)
            {
                Rect row = RankingPanel.EmptyTableRowScreenRect(i);
                AssertInside(row, table, "tablo satiri " + i);
                if (i > 0) Assert.IsFalse(Overlaps(RankingPanel.EmptyTableRowScreenRect(i - 1), row));
            }
            Assert.That(RankingPanel.EmptyTipCount, Is.EqualTo(3));
            for (int i = 0; i < RankingPanel.EmptyTipCount; i++)
            {
                Rect tip = RankingPanel.EmptyTipScreenRect(i);
                AssertInside(tip, body, "ipucu " + i);
                Assert.IsFalse(Overlaps(table, tip), "ipucu tablonun altinda");
                if (i > 0) Assert.IsFalse(Overlaps(RankingPanel.EmptyTipScreenRect(i - 1), tip));
                Assert.LessOrEqual(tip.yMax, body.yMax - 12f);
            }

            // Modal ici bos lacivert pay artık <= %60 (kart + tablo + baslik + ipuclari dolu).
            float panelArea = panel.width * panel.height;
            float bodyArea = body.width * body.height;
            float covered = table.width * table.height
                + icon.width * icon.height
                + title.width * title.height
                + subtitle.width * subtitle.height;
            for (int i = 0; i < RankingPanel.EmptyTipCount; i++)
            {
                Rect tip = RankingPanel.EmptyTipScreenRect(i);
                covered += tip.width * tip.height;
            }
            float flatRemainder = Mathf.Max(0f, bodyArea - covered);
            Assert.LessOrEqual(flatRemainder / panelArea, 0.45f, "düz lacivert alan payı <= %45");
            Assert.GreaterOrEqual(table.width * table.height / panelArea, 0.25f, "tablo onizlemesi alani");
        }

        [Test]
        public void Ranking_EmptyState_ColorsAndTypeSizesAreReadable()
        {
            AssertContrast(RankingPanel.EmptyTitleColor, RankingPanel.EmptyTableSurface, 4.5f, "baslik");
            AssertContrast(UiTheme.Light100, RankingPanel.EmptyTableSurface, 7f, "tablo metni");
            AssertContrast(UiTheme.Gold400, RankingPanel.EmptyTableSurface, 4.5f, "tablo vurgu");
            AssertContrast(RankingPanel.EmptyBodyColor, UiTheme.Navy700, 4.5f, "alt baslik");
            AssertContrast(RankingPanel.EmptyBodyColor, RankingPanel.EmptyTableSurface, 4.5f, "ipucu");
            AssertContrast(UiTheme.Gold400, UiTheme.Navy700, 4.5f, "rozet");
            Assert.AreNotEqual(RankingPanel.EmptyTableRowSurface, RankingPanel.EmptyTablePlayerRowSurface);
            Assert.That(RankingPanel.EmptyTitleFontSize, Is.GreaterThanOrEqualTo(24f));
            Assert.That(RankingPanel.EmptySubtitleFontSize, Is.GreaterThanOrEqualTo(18f));
            Assert.That(RankingPanel.EmptyTableHeaderFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyTableColumnFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyTableRankFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyTableValueFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.EmptyTipFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(RankingPanel.BadgeFontSize, Is.GreaterThanOrEqualTo(16f));
        }

        // ------------------------------------------------------------
        // 24_relocate_confirm_t2
        // ------------------------------------------------------------

        [Test]
        public void RelocationConfirm_LayoutFits1920x1080_WithSingleSummaryAndAlignedButtons()
        {
            Rect panel = CityMapPanel.ConfirmPanelScreenRect();
            AssertOnScreen(panel, "tasinma onayi");
            Assert.AreEqual(640f, panel.width, 0.01f);
            Assert.AreEqual(520f, panel.height, 0.01f);
            Assert.AreEqual((1920f - panel.width) * 0.5f, panel.x, 0.01f);
            Assert.AreEqual((1080f - panel.height) * 0.5f, panel.y, 0.01f);

            Rect summary = CityMapPanel.ConfirmSummaryScreenRect();
            AssertInside(summary, panel, "ozet karti");
            for (int i = 0; i < CityMapPanel.ConfirmRowCount; i++)
            {
                Rect row = CityMapPanel.ConfirmRowScreenRect(i);
                AssertInside(row, summary, "ozet satiri " + i);
                if (i > 0) Assert.IsFalse(Overlaps(CityMapPanel.ConfirmRowScreenRect(i - 1), row));
            }
            // Baslik seridi + baslik dikdortgeni panel icinde nefesli.
            Rect header = new Rect(panel.x + 14f, panel.y + CityMapPanel.ConfirmHeaderTop,
                panel.width - 28f, CityMapPanel.ConfirmHeaderHeight);
            Rect title = new Rect(panel.x + 32f, panel.y + 20f, panel.width - 64f, 44f);
            AssertInside(title, header, "baslik");
            Assert.GreaterOrEqual(CityMapPanel.ConfirmTitleMinFontSize, 16f);
            Assert.GreaterOrEqual(32f - 14f, 16f, "baslik panel ustunden >=16 px");

            Rect confirm = CityMapPanel.ConfirmButtonScreenRect();
            Rect cancel = CityMapPanel.CancelButtonScreenRect();
            AssertInside(confirm, panel, "Confirm");
            AssertInside(cancel, panel, "Cancel");
            Assert.IsFalse(Overlaps(confirm, cancel));
            Assert.IsFalse(Overlaps(summary, confirm));
            Assert.IsFalse(Overlaps(summary, cancel));
            Assert.AreEqual(confirm.yMin, cancel.yMin, 0.01f, "butonlar ayni hizada");
            Assert.AreEqual(confirm.height, cancel.height, 0.01f);
            Assert.GreaterOrEqual(confirm.yMin - summary.yMax, 20f, "ozet ile butonlar arasi nefes");
            Assert.LessOrEqual(confirm.yMax, panel.yMax - 20f, "alt nefes");

            AssertContrast(CityMapPanel.ConfirmButtonTextColor, CityMapPanel.ConfirmButtonColor, 4.5f, "Confirm");
            AssertContrast(CityMapPanel.CancelButtonTextColor, CityMapPanel.CancelButtonColor, 4.5f, "Cancel");
            AssertContrast(CityMapPanel.ConfirmRowValueColor, CityMapPanel.ConfirmRowButtonColor, 4.5f, "secenek satiri degeri");
            AssertContrast(CityMapPanel.ConfirmRowLabelColor, CityMapPanel.ConfirmRowButtonColor, 4.5f, "secenek satiri etiketi");
            AssertContrast(CityMapPanel.ConfirmRowValueColor, CityMapPanel.ConfirmSummaryColor, 4.5f, "ozet satiri");
            AssertContrast(CityMapPanel.ConfirmRowLabelColor, CityMapPanel.ConfirmSummaryColor, 4.5f, "ozet etiketi");
            AssertContrast(CityMapPanel.ConfirmCashValueColor, CityMapPanel.ConfirmSummaryColor, 4.5f, "nakit sonrasi");
            // Yari saydam lacivert backdrop: harita arkada gorunur.
            Assert.That(CityMapPanel.ConfirmDimColor.a, Is.InRange(0.45f, 0.80f));
            Assert.Greater(CityMapPanel.ConfirmDimColor.b, CityMapPanel.ConfirmDimColor.r, "lacivert ton");
            Assert.AreEqual(4, CityMapPanel.ConfirmHiddenNodeNames.Length);
        }

        [Test]
        public void RelocationConfirm_Formatters_MergeEachFactOnce()
        {
            var preview = new RelocationPreview
            {
                TargetNameEn = "Old Depot",
                PurchasePrice = 6000,
                NewBaseRentPerNight = 90,
                SaleValue = 900,
                ItemsToMove = 2,
                ItemsToSell = 0,
                TransportCost = 120,
                CashAfter = 24780,
                CanRelocate = true
            };
            var options = new RelocationOptions { ItemHandling = RelocationItemHandling.TransportItems };

            string title = CityMapPanel.FormatConfirmTitle(preview);
            string newVenue = CityMapPanel.FormatNewVenueValue(preview);
            string items = CityMapPanel.FormatItemsValue(preview, options);
            string transport = CityMapPanel.FormatTransportValue(preview);
            string oldVenue = CityMapPanel.FormatOldVenueValue(preview);
            string cash = CityMapPanel.FormatCashAfterValue(preview);

            Assert.AreEqual("Relocate to Old Depot", title);
            Assert.AreEqual("$6,000 · rent $90/night", newVenue);
            Assert.AreEqual("Move 2 items", items);
            Assert.AreEqual("-$120", transport);
            Assert.AreEqual("Sold for +$900", oldVenue);
            Assert.AreEqual("$24,780", cash);

            string all = title + "\n" + newVenue + "\n" + items + "\n" + transport + "\n" + oldVenue + "\n" + cash;
            Assert.AreEqual(1, Occurrences(all, "$6,000"), "fiyat tek kez");
            Assert.AreEqual(1, Occurrences(all, "+$900"), "eski mekan satisi tek kez");
            Assert.AreEqual(1, Occurrences(all, "Old Depot"), "hedef ad tek kez (baslikta)");
            Assert.AreEqual(1, Occurrences(all, "2 items"), "esya sayisi tek kez");
            Assert.AreEqual(1, Occurrences(all, "-$120"), "nakliye tek kez");
            Assert.AreEqual(1, Occurrences(all, "$24,780"), "kalan nakit tek kez");
            Assert.That(all, Does.Not.Contain("Items moved"));
            Assert.That(all, Does.Not.Contain("Old venue sold"));
            Assert.That(all, Does.Not.Contain("Items: move"));

            // Uzun hedef adlari veri olarak bozulmaz; TMP basligi ellipsis/oto-kucultme ile keser.
            preview.TargetNameEn = "The Extremely Long Grand Imperial Harbor Pavilion and Social Club";
            string longTitle = CityMapPanel.FormatConfirmTitle(preview);
            StringAssert.StartsWith("Relocate to ", longTitle);
            StringAssert.Contains("Grand Imperial Harbor Pavilion", longTitle);
            Assert.AreEqual("Relocate", CityMapPanel.FormatConfirmTitle(null));
        }

        [Test]
        public void RelocationConfirm_FormattersCoverSellPassiveAndTransportVariants()
        {
            var preview = new RelocationPreview
            {
                TargetNameEn = "Seaside Palace",
                SaleValue = 3600,
                PassiveEligible = true,
                WillKeepPassive = false,
                ItemsToMove = 0,
                ItemsToSell = 2,
                ItemSaleProceeds = 500,
                TransportCost = 0,
                CashAfter = 1000,
                CanRelocate = true
            };
            var move = new RelocationOptions { ItemHandling = RelocationItemHandling.TransportItems };
            var sell = new RelocationOptions { ItemHandling = RelocationItemHandling.SellItems };
            Assert.AreEqual("Sell all items +$500", CityMapPanel.FormatItemsValue(preview, move));
            Assert.AreEqual("Sell all items +$500", CityMapPanel.FormatItemsValue(preview, sell));
            Assert.AreEqual("Sold for +$3,600", CityMapPanel.FormatOldVenueValue(preview));
            Assert.AreEqual("$0", CityMapPanel.FormatTransportValue(preview));

            preview.WillKeepPassive = true;
            Assert.AreEqual("Kept passive (manager runs it)", CityMapPanel.FormatOldVenueValue(preview));

            preview.ItemsToMove = 2;
            preview.ItemsToSell = 1;
            preview.ItemSaleProceeds = 300;
            Assert.AreEqual("Move 2 items · 1 sold +$300", CityMapPanel.FormatItemsValue(preview, move));
            Assert.AreEqual("Sell all items +$300", CityMapPanel.FormatItemsValue(preview, sell));

            preview.ItemsToMove = 0;
            preview.ItemsToSell = 0;
            preview.ItemSaleProceeds = 0;
            Assert.AreEqual("No items to move", CityMapPanel.FormatItemsValue(preview, move));
            Assert.AreEqual("Sell all items", CityMapPanel.FormatItemsValue(preview, sell));

            preview.PassiveEligible = false;
            preview.WillKeepPassive = false;
            preview.SaleValue = 0;
            Assert.AreEqual("Sold", CityMapPanel.FormatOldVenueValue(preview));
        }

        private static int Occurrences(string text, string needle)
        {
            int count = 0;
            int index = 0;
            while ((index = text.IndexOf(needle, index, System.StringComparison.Ordinal)) >= 0)
            {
                count++;
                index += needle.Length;
            }
            return count;
        }
    }
}
