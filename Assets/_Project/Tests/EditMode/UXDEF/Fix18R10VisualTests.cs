using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// FIX-18 (r10): anlik olay ikonu (40 px plaka + altin cerceve + hover halka,
    /// tum anlik olay kartlarinda sprite cozumu), personel paneli viewport/snap
    /// (kesik satir yok, 3 aday + atama satiri tam gorunur) ve siralama baslik/
    /// durum metinlerinin dinamik tutarliligi; NET LOSS palette + HUD kasa.
    /// </summary>
    [TestFixture]
    public class Fix18R10VisualTests
    {
        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min, label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        private static string ReadMetaGuid(string metaPath)
        {
            string text = File.ReadAllText(metaPath);
            Match match = Regex.Match(text, @"(?m)^guid:\s*([0-9a-f]{32})");
            Assert.IsTrue(match.Success, "meta guid yok: " + metaPath);
            return match.Groups[1].Value;
        }

        // ------------------------------------------------------------
        // 1. Instant olay ikonu (VP9-12 / BUG-R10-03)
        // ------------------------------------------------------------

        [Test]
        public void InstantEventRow_IconIsLargeFramedAndHoverRingVisible()
        {
            Assert.That(InstantEventBar.IconSize, Is.InRange(InstantEventBar.IconSizeMin, InstantEventBar.IconSizeMax),
                "ikon 36-44 px araliginda olmali");
            Assert.That(InstantEventBar.IconSize, Is.GreaterThanOrEqualTo(36f));
            Assert.That(InstantEventBar.IconSize, Is.LessThanOrEqualTo(44f));
            Assert.GreaterOrEqual(InstantEventBar.IconPlateSize, InstantEventBar.IconSize);
            Assert.LessOrEqual(InstantEventBar.IconPlateSize, InstantEventBar.RowHeight);
            Assert.Greater(InstantEventBar.CaptionLeft,
                InstantEventBar.IconPlateX + InstantEventBar.IconPlateSize, "metin ikon plakasiyla cakismaz");
            Assert.LessOrEqual(InstantEventBar.CaptionLeft, InstantEventBar.RowWidth * 0.3f);

            // Eski soluk mavi satir yuzeyi yerine krem + altin cerceve + parlak hover halkasi.
            Assert.AreEqual(UiTheme.Cream100, InstantEventBar.RowSurfaceColor);
            Assert.AreNotEqual(UiTheme.Cream200, InstantEventBar.RowSurfaceColor);
            Assert.AreNotEqual(InstantEventBar.RowFrameColor, InstantEventBar.RowSurfaceColor);
            Assert.AreNotEqual(InstantEventBar.RowHoverRingColor, InstantEventBar.RowFrameColor);
            Assert.AreNotEqual(InstantEventBar.IconFrameColor, InstantEventBar.IconPlateColor);
            Assert.That(InstantEventBar.RowFrameThickness, Is.InRange(2f, 3f));
            Assert.That(InstantEventBar.HoverRingThickness, Is.InRange(3f, 4f));
            Assert.Greater(InstantEventBar.IconPlateX, 0f);

            AssertContrast(InstantEventBar.CaptionColor, InstantEventBar.RowSurfaceColor, 7f, "olay metni");
            AssertContrast(InstantEventBar.IconFrameColor, InstantEventBar.IconPlateColor, 4.5f, "ikon altin cerceve");
            AssertContrast(InstantEventBar.FallbackGlyphColor, InstantEventBar.IconPlateColor, 4.5f, "yedek ! glifi");
            Assert.AreEqual("!", InstantEventBar.FallbackGlyphText);
        }

        [Test]
        public void InstantEventCard_HeightRowsFitInsideHudWithoutOverlap()
        {
            Rect bubble = HudLayout.TutorialBubbleDefaultRect();
            for (int rows = 1; rows <= InstantEventBar.MaxVisibleRows; rows++)
            {
                Rect card = HudLayout.EventLogCardRect(rows);
                Assert.AreEqual(InstantEventBar.CardHeightForRows(rows), card.height, 0.01f);
                float iconsTop = 48f;
                float rowsHeight = rows * InstantEventBar.RowHeight + (rows - 1) * InstantEventBar.RowSpacing;
                Assert.LessOrEqual(iconsTop + rowsHeight, card.height - 2f, rows + " satir kartin icine sigar");
                Assert.LessOrEqual(InstantEventBar.RowWidth, card.width - 20f);
                Assert.That(card.xMax, Is.LessThanOrEqualTo(HudLayout.ObjectivesWidth + HudLayout.ObjectivesLeft));
                Assert.IsTrue(HudLayout.IsOnScreen(card, 0f), rows + " satir kart ekranda");
                if (rows == InstantEventBar.MaxVisibleRows)
                {
                    Assert.IsFalse(HudLayout.Overlaps(card, bubble), "5 satirlik kart tutorial balonuyla cakismaz");
                    Assert.LessOrEqual(card.yMax, HudLayout.TutorialBubbleDefaultRect().y);
                }
            }
            // EVENT LOG basligi (x=14) ile ikon plakasi (kart ici 12+2=14) sol kenar hizali.
            Assert.AreEqual(14f, 12f + InstantEventBar.IconPlateX, 0.01f);
        }

        [Test]
        public void EveryInstantEventCardResolvesExistingIconSpriteAsset()
        {
            string repo = EventsTestHelpers.FindRepoRoot();
            List<ExtendedEventDefinitionData> definitions = EventsTestHelpers.LoadDefinitions();
            int instantCount = 0;
            for (int i = 0; i < definitions.Count; i++)
            {
                ExtendedEventDefinitionData def = definitions[i];
                if (def == null || def.Kind != EventKind.Instant) continue;
                instantCount++;
                string spriteName = InstantEventBar.IconSpriteNameFor(def.IconId);
                Assert.IsFalse(string.IsNullOrEmpty(spriteName),
                    def.Id + " ikon cozulmedi (iconId=" + def.IconId + ")");
                Assert.IsTrue(spriteName.StartsWith("icon_ai_event_"), def.Id + " ikon adi: " + spriteName);

                string pngPath = Path.Combine(repo, "Assets", "_Project", "Art", "Generated", spriteName + ".png");
                Assert.IsTrue(File.Exists(pngPath), def.Id + " ikon PNG yok: " + pngPath);
                Assert.Greater(new FileInfo(pngPath).Length, 512, def.Id + " ikon PNG cok kucuk");
                string metaPath = pngPath + ".meta";
                Assert.IsTrue(File.Exists(metaPath), def.Id + " ikon meta yok: " + metaPath);
                string metaGuid = ReadMetaGuid(metaPath);

                // EventCard SO: IconId ayni olmali ve IconSprite tam bu PNG'nin guid'ine isaret etmeli.
                string cardPath = Path.Combine(repo, "Assets", "_Project", "ScriptableObjects", "Events", def.Id + ".asset");
                Assert.IsTrue(File.Exists(cardPath), def.Id + " EventCard asset yok: " + cardPath);
                string yaml = File.ReadAllText(cardPath);
                Match iconIdMatch = Regex.Match(yaml, @"(?m)^\s*IconId:\s*(\S+)");
                Assert.IsTrue(iconIdMatch.Success, def.Id + " asset IconId alani yok");
                Assert.AreEqual(def.IconId, iconIdMatch.Groups[1].Value, def.Id + " asset IconId uyusmazligi");
                Match spriteMatch = Regex.Match(yaml, @"IconSprite:\s*\{[^}]*guid:\s*([0-9a-f]{32})");
                Assert.IsTrue(spriteMatch.Success, def.Id + " EventCard IconSprite bos/null");
                Assert.AreEqual(metaGuid, spriteMatch.Groups[1].Value,
                    def.Id + " IconSprite yanlis PNG'ye isaret ediyor (" + spriteName + ")");
            }
            Assert.GreaterOrEqual(instantCount, 13, "tum anlik olay turleri taranmali");
            Assert.AreEqual("", InstantEventBar.IconSpriteNameFor("bilinmeyen_ikon"));
            Assert.AreEqual("", InstantEventBar.IconSpriteNameFor(""));
        }

        // ------------------------------------------------------------
        // 2. Personel paneli viewport + satir snap (VP9-15 / BUG-R10-05)
        // ------------------------------------------------------------

        private static void AssertLayoutStopsClean(StaffPanel.SectionLayout layout)
        {
            float viewportHeight = StaffPanel.ChooseViewportHeight(layout);
            float lowerBound = Mathf.Min(StaffPanel.MinViewportHeight, layout.ContentHeight);
            Assert.That(viewportHeight, Is.InRange(lowerBound, StaffPanel.ViewportHeight),
                "viewport yuksekligi panel sinirlarinda");
            Assert.IsTrue(StaffPanel.IsCleanScrollWindow(layout, 0f, viewportHeight, 0f),
                "ilk gorunum (offset 0) yarim satir gostermemeli");
            float tail = StaffPanel.ComputeTailPadding(layout, viewportHeight);
            Assert.GreaterOrEqual(tail, 0f);
            float[] stops = StaffPanel.BuildScrollStops(layout, viewportHeight, tail);
            Assert.GreaterOrEqual(stops.Length, 1);
            float total = layout.ContentHeight + tail;
            float maxOffset = Mathf.Max(0f, total - viewportHeight);
            Assert.AreEqual(0f, stops[0], 0.01f, "ilk durus ust sinir");
            Assert.AreEqual(maxOffset, stops[stops.Length - 1], 0.01f, "son durus alt sinir");
            for (int i = 0; i < stops.Length; i++)
            {
                Assert.That(stops[i], Is.InRange(0f, maxOffset + 0.01f), "durum sinirlari");
                Assert.IsTrue(StaffPanel.IsCleanScrollWindow(layout, stops[i], viewportHeight, tail),
                    "durum " + stops[i] + " yarim satir/bolum kesiyor (layout " + layout.RosterRows + "," +
                    layout.CandidateRows + "," + layout.AssignmentRows + ")");
                if (i > 0) Assert.Greater(stops[i], stops[i - 1], "durumlar sirali ve tekil");
            }
            float snapped = StaffPanel.NearestScrollStop(maxOffset * 0.5f + 7f, stops);
            Assert.IsTrue(System.Array.IndexOf(stops, snapped) >= 0, "snap daima bir duruma oturur");
        }

        [Test]
        public void StaffPanel_TypicalR10_HasCleanStopShowingAllCandidatesAndAssignment()
        {
            // r10 karesi: 3 personel + 3 aday + 1 atama + 8 kilitli rol.
            StaffPanel.SectionLayout layout = StaffPanel.ComputeLayout(3, 3, 1, 8);
            AssertLayoutStopsClean(layout);

            float viewportHeight = StaffPanel.ChooseViewportHeight(layout);
            float tail = StaffPanel.ComputeTailPadding(layout, viewportHeight);
            float[] stops = StaffPanel.BuildScrollStops(layout, viewportHeight, tail);
            bool candidatesAndAssignmentFullyVisible = false;
            for (int i = 0; i < stops.Length; i++)
            {
                float top = stops[i];
                float bottom = top + viewportHeight;
                bool candidateSection = layout.CandidatesHeading.y >= top - 0.01f
                    && layout.CandidateList.y >= top - 0.01f
                    && layout.CandidateList.y + layout.CandidateList.height <= bottom + 0.01f;
                bool assignmentSection = layout.AssignmentsHeading.y >= top - 0.01f
                    && layout.AssignmentList.y >= top - 0.01f
                    && layout.AssignmentList.y + layout.AssignmentList.height <= bottom + 0.01f;
                if (candidateSection && assignmentSection) candidatesAndAssignmentFullyVisible = true;
            }
            Assert.IsTrue(candidatesAndAssignmentFullyVisible,
                "3 aday + atama satiri tam gorunen temiz bir kaydirma durusu olmali");
            Assert.GreaterOrEqual(layout.CandidateList.height,
                3f * StaffPanel.CandidateRowHeight + 2f * StaffPanel.RowSpacing - 0.01f);
            Assert.LessOrEqual(StaffPanel.ScrollHintTopFor(viewportHeight) + StaffPanel.ScrollHintHeight,
                StaffPanel.PanelHeight - 12f, "ipucu panel alt cercevesine degmez");
            Assert.GreaterOrEqual(StaffPanel.ScrollHintTopFor(viewportHeight),
                StaffPanel.ViewportTop + viewportHeight + 2f, "ipucu viewport'un altinda");
        }

        [Test]
        public void StaffPanel_AllCommonLayouts_SnapToCleanStopsWithoutCutRows()
        {
            // r8 tipik, r10 tipik, yogun (4 personel+4 atama), bos panel.
            int[][] cases =
            {
                new[] { 1, 3, 1, 8 },
                new[] { 3, 3, 1, 8 },
                new[] { 2, 3, 4, 3 },
                new[] { 4, 3, 4, 10 },
                new[] { 0, 0, 0, 0 }
            };
            for (int i = 0; i < cases.Length; i++)
            {
                StaffPanel.SectionLayout layout = StaffPanel.ComputeLayout(
                    cases[i][0], cases[i][1], cases[i][2], cases[i][3]);
                AssertLayoutStopsClean(layout);
            }

            // r8 tipik (1 personel + 3 aday + 1 atama) ilk gorunumde 3 aday + atama tam.
            StaffPanel.SectionLayout r8 = StaffPanel.ComputeLayout(1, 3, 1, 8);
            float r8Height = StaffPanel.ChooseViewportHeight(r8);
            Assert.LessOrEqual(r8.CandidateList.yMax, r8Height + 0.01f, "3 aday tam gorunur");
            Assert.LessOrEqual(r8.AssignmentList.yMax, r8Height + 0.01f, "atama satiri tam gorunur");
            Assert.GreaterOrEqual(r8.LockedRoles.yMin, r8Height - 0.01f, "kilitli roller yarim kesilmez");

            // Snap yardimcisi: en yakin temiz durusa gider, ortada kalmaz.
            float[] stops = { 0f, 314f, 602f };
            Assert.AreEqual(0f, StaffPanel.NearestScrollStop(20f, stops), 0.01f);
            Assert.AreEqual(314f, StaffPanel.NearestScrollStop(260f, stops), 0.01f);
            Assert.AreEqual(602f, StaffPanel.NearestScrollStop(500f, stops), 0.01f);
        }

        [Test]
        public void StaffPanel_RowsEqualHeightAndPortraitsUnclipped()
        {
            Assert.AreEqual(88, StaffPanel.CandidateRowHeight);
            Assert.That(StaffPanel.RosterRowHeight, Is.InRange(110, 116));
            Assert.AreEqual(44, StaffPanel.AssignmentRowHeight);
            Assert.GreaterOrEqual(StaffPanel.CandidateRowHeight,
                (int)StaffPanel.PortraitSizeCandidate + 14, "74 px aday portresi 88 px satira 7+7 nefesle sigar");
            Assert.GreaterOrEqual(StaffPanel.RosterRowHeight,
                (int)StaffPanel.PortraitSizeRoster + 18, "92 px personel portresi 110 px satira 9+9 nefesle sigar");
            Assert.AreEqual(StaffPanel.CandidateRowHeight, 88);
            Assert.That(StaffPanel.PortraitSizeCandidate, Is.LessThan(StaffPanel.CandidateRowHeight));
            Assert.That(StaffPanel.PortraitSizeRoster, Is.LessThan(StaffPanel.RosterRowHeight));

            // Tum aday satirlari ayni adim/yukseklikte; kiriim yok.
            StaffPanel.SectionLayout layout = StaffPanel.ComputeLayout(3, 3, 1, 8);
            float expectedPitch = StaffPanel.CandidateRowHeight + StaffPanel.RowSpacing;
            for (int i = 0; i < 3; i++)
            {
                float rowTop = layout.CandidateList.y + i * expectedPitch;
                float rowBottom = rowTop + StaffPanel.CandidateRowHeight;
                Assert.LessOrEqual(rowBottom, layout.CandidateList.yMax + 0.01f);
                Assert.AreEqual(StaffPanel.CandidateRowHeight, rowBottom - rowTop, 0.01f);
                // Portre ustten 7 px, 74 px yukseklik -> satir alt sinirindan 7 px icerde.
                Assert.GreaterOrEqual(rowTop + 7f + StaffPanel.PortraitSizeCandidate, rowTop);
                Assert.LessOrEqual(7f + StaffPanel.PortraitSizeCandidate, StaffPanel.CandidateRowHeight);
            }
        }

        // ------------------------------------------------------------
        // 3. Ranking dinamik baslik/durum (VP9-08 / BUG-R10-08)
        // ------------------------------------------------------------

        [Test]
        public void RankingTexts_AreDynamicAndNeverContradictLiveTable()
        {
            // Tablo oncesi: baslik 7. geceye isaret eder, alt baslik kalan geceyi dogru soyler.
            Assert.AreEqual("First ranking table opens on Night 7", RankingPanel.EmptyTitleFor(3, 7, false));
            Assert.AreEqual(RankingPanel.EmptyTitleText, RankingPanel.EmptyTitleFor(0, 7, false));
            string sub3 = RankingPanel.EmptySubtitleFor(3, 7, false);
            StringAssert.Contains("night 7", sub3);
            StringAssert.Contains("4 nights", sub3);
            StringAssert.Contains("1 night", RankingPanel.EmptySubtitleFor(6, 7, false));
            StringAssert.Contains("3 nights", RankingPanel.EmptySubtitleFor(4, 7, false));
            // FIX-26: tablo canli onizleme; yayinlanmamis hafta icin "Posts night 7" denmez.
            Assert.AreEqual("Live · night 3", RankingPanel.PostedLabelFor(3, 7, 0, false));
            Assert.AreEqual("FIRST TABLE · NIGHT 7", RankingPanel.BadgeTextFor(3, 7));

            // Gece 8, snapshot yok: eski "opens Night 7" metni gorunmemeli; canli hafta yazmali.
            string title8 = RankingPanel.EmptyTitleFor(8, 7, false);
            Assert.That(title8, Does.Not.Contain("opens on Night 7"));
            StringAssert.Contains("Week 2", title8);
            StringAssert.Contains("live", title8);
            string sub8 = RankingPanel.EmptySubtitleFor(8, 7, false);
            StringAssert.Contains("weekly", sub8);
            Assert.That(sub8, Does.Not.Contain("First table opens"));
            string posted8 = RankingPanel.PostedLabelFor(8, 7, 0, false);
            Assert.That(posted8, Does.Not.Contain("Posted night 7"));
            StringAssert.Contains("Live", posted8);
            StringAssert.Contains("8", posted8);
            string badge8 = RankingPanel.BadgeTextFor(8, 7);
            Assert.That(badge8, Does.Not.Contain("NIGHT 7"));
            StringAssert.Contains("WEEK 2", badge8);
            Assert.That(RankingPanel.RankingTitleFor(8, 7, 0, false), Does.Not.Contain("opens"));
            StringAssert.Contains("Week 2", RankingPanel.RankingTitleFor(8, 7, 0, false));

            // Snapshot varsa: gercek hafta + yayin gecesi tek durum kaynagindan.
            Assert.AreEqual("Week 1 standings · posted Night 7", RankingPanel.EmptyTitleFor(7, 7, true));
            Assert.AreEqual("Week 2 standings · posted Night 14", RankingPanel.EmptyTitleFor(14, 7, true));
            Assert.AreEqual("Week 1 standings · posted Night 7", RankingPanel.EmptyTitleFor(8, 7, 7, true));
            string snapTitle = RankingPanel.RankingTitleFor(8, 7, 7, true);
            Assert.AreEqual("Week 1 standings · posted Night 7", snapTitle);
            Assert.That(snapTitle, Does.Not.Contain("opens"));
            Assert.AreEqual("Posted night 7", RankingPanel.PostedLabelFor(8, 7, 7, true));
            StringAssert.Contains("Posted Night 7", RankingPanel.EmptySubtitleFor(8, 7, 7, true));

            // Ozel aralik (5 gece) sabit 7 varsayimina takilmaz.
            StringAssert.Contains("Night 5", RankingPanel.EmptyTitleFor(2, 5, false));
            StringAssert.Contains("3 nights", RankingPanel.EmptySubtitleFor(2, 5, false));
            Assert.AreEqual("Week 1 standings · posted Night 5", RankingPanel.EmptyTitleFor(5, 5, true));
            Assert.AreEqual("Week 2 standings · posted Night 6", RankingPanel.EmptyTitleFor(6, 5, true));

            // Onizleme tablosu gercek rakip verisini gosterir; bos satir/gri bar yerine "—" yok.
            var state = new GameState { NightNumber = 8 };
            state.Player.DisplayName = "Lucky Tony";
            state.Resources.Cash = 3000;
            RivalDefaults.EnsureDefaultRivals(state);
            List<RankingPanel.RankingPreviewRow> rows = RankingPanel.BuildPreviewRows(state, null, RankingPanel.EmptyTableRowCount);
            for (int i = 0; i < rows.Count; i++)
            {
                Assert.AreEqual("#" + (i + 1), rows[i].RankText);
                Assert.IsFalse(string.IsNullOrWhiteSpace(rows[i].Name));
                StringAssert.StartsWith("$", rows[i].Value);
                StringAssert.EndsWith("/wk", rows[i].Weekly);
            }
            Assert.AreEqual(RankingPanel.LiveTableTitleText, "CITY LEADERBOARD · LIVE STANDINGS");
            Assert.AreEqual(RankingPanel.WeeklyTableTitleText, "CITY LEADERBOARD · WEEKLY TABLE");
        }

        // ------------------------------------------------------------
        // 4. NET LOSS rengi + HUD kasa mutabakati (BUG-R10-09 dogrulama)
        // ------------------------------------------------------------

        [Test]
        public void NetLoss_RedPaletteAndHudCashMatchReportForNegativeNight()
        {
            Assert.AreEqual(UiTheme.ModalDanger, NightReportPanel.NetResultTextColor(-1));
            Assert.AreEqual(NightReportPanel.NetLossTextColor, NightReportPanel.NetResultTextColor(-144));
            Assert.AreEqual(NightReportPanel.NetLossTextColor, NightReportPanel.NetResultLabelColor(-144));
            Assert.AreEqual(NightReportPanel.NetLossSurfaceColor, NightReportPanel.NetResultSurfaceColor(-144));
            Assert.AreEqual(NightReportPanel.NetLossBorderColor, NightReportPanel.NetResultBorderColor(-144));
            Assert.AreNotEqual(NightReportPanel.NetProfitSurfaceColor, NightReportPanel.NetLossSurfaceColor);
            Assert.AreNotEqual(NightReportPanel.NetProfitTextColor, NightReportPanel.NetLossTextColor);
            Assert.AreEqual("NET LOSS", NightReportPanel.NetResultLabel(-144, "NET PROFIT", "NET LOSS"));
            Assert.AreEqual("-$144", HudTextFormatter.FormatSignedCash(-144));
            Assert.GreaterOrEqual(
                UiTheme.ContrastRatio(NightReportPanel.NetResultTextColor(-144), NightReportPanel.NetResultSurfaceColor(-144)),
                4.5f, "NET LOSS metin/zemin kontrasti");

            var state = new GameState();
            state.Resources.Cash = 56;
            var report = new NightReport { NetProfit = -144, CashAfter = 56 };
            Assert.AreEqual("Total Cash: $56", NightReportPanel.FormatTotalCash(report.CashAfter));
            Assert.IsTrue(NightReportPanel.MatchesReportCash(state, report.CashAfter));
            Assert.AreEqual(report.CashAfter, NightReportPanel.ResolveHudCash(state, report.CashAfter));
            // Rapor gecici ara deger gosterse bile kesin kapanis kasasi esas alinir.
            state.Resources.Cash = 70;
            Assert.IsFalse(NightReportPanel.MatchesReportCash(state, report.CashAfter));
            Assert.AreEqual(56, NightReportPanel.ResolveHudCash(state, report.CashAfter));
        }
    }
}
