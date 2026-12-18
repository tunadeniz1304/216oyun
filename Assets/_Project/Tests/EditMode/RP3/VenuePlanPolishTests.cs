using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.RP3
{
    /// <summary>
    /// FIX-7 (r8) mekân/plan görünümü düzeltmeleri: PLAN paneli 16 px kompakt
    /// hazırlık/tahmin/ipucu metinleri ve mekân bağlamlı öğretici ipucu.
    /// </summary>
    [TestFixture]
    public class VenuePlanPolishTests
    {
        private static string StripTags(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", "");
        }

        private static PlanReadinessResult ReadyResult()
        {
            var result = new PlanReadinessResult
            {
                HasVenue = true,
                ActiveTableCount = 2,
                PlacedGameTableCount = 2,
                DealerRequiredCount = 2,
                MissingDealerCount = 0,
                TrashPileCount = 2,
                CompletedRenovationCount = 0
            };
            result.Items.Add(new PlanReadinessItem { Id = "venue", Label = "Venue", IsOk = true, IsBlocking = true, Detail = "Back Room — Tier 1" });
            result.Items.Add(new PlanReadinessItem { Id = "tables", Label = "Table placed", IsOk = true, IsBlocking = true, Detail = "2 active table(s) ready" });
            result.Items.Add(new PlanReadinessItem { Id = "dealers", Label = "Dealer assigned", IsOk = true, Detail = "All dealer tables staffed" });
            result.Items.Add(new PlanReadinessItem { Id = "trash", Label = "Trash cleared", IsOk = false, Detail = "2 pile(s) block cells" });
            result.Items.Add(new PlanReadinessItem { Id = "renovation", Label = "Renovation / power", IsOk = true, Detail = "No renovations yet (optional)" });
            return result;
        }

        [Test]
        public void CompactChecklist_SplitsIntoTwoColumnsWithShortSixteenPixelLines()
        {
            string left, right;
            PlanPanelController.FormatCompactChecklist(ReadyResult(), out left, out right);
            string[] leftLines = left.Split('\n');
            string[] rightLines = right.Split('\n');
            Assert.AreEqual(3, leftLines.Length, "sol sütun: mekân, masa, krupiye");
            Assert.AreEqual(2, rightLines.Length, "sağ sütun: çöp, tadilat");
            for (int i = 0; i < leftLines.Length; i++)
            {
                Assert.LessOrEqual(StripTags(leftLines[i]).Length, 28, "sol satır kısa olmalı: " + leftLines[i]);
            }
            for (int i = 0; i < rightLines.Length; i++)
            {
                Assert.LessOrEqual(StripTags(rightLines[i]).Length, 28, "sağ satır kısa olmalı: " + rightLines[i]);
            }
            StringAssert.Contains("Tables: 2 active", StripTags(left));
            StringAssert.Contains("Dealers staffed", StripTags(left));
            StringAssert.Contains("[!] 2 piles", StripTags(right));
            StringAssert.Contains("8E2A26", right, "başarısız satır kırmızı vurgulu");
            StringAssert.Contains("Renovation optional", StripTags(right));
        }

        [Test]
        public void CompactChecklist_ShowsBlockingFailuresWhenEmptyVenueAndNoTables()
        {
            var result = new PlanReadinessResult();
            result.Items.Add(new PlanReadinessItem { Id = "venue", Label = "Venue", IsOk = false, IsBlocking = true, Detail = "No venue yet" });
            result.Items.Add(new PlanReadinessItem { Id = "tables", Label = "Table placed", IsOk = false, IsBlocking = true, Detail = "Place a game table first" });
            result.Items.Add(new PlanReadinessItem { Id = "dealers", Label = "Dealer assigned", IsOk = true, Detail = "No dealer table needs staff" });
            result.Items.Add(new PlanReadinessItem { Id = "trash", Label = "Trash cleared", IsOk = true, Detail = "No trash piles" });
            result.Items.Add(new PlanReadinessItem { Id = "renovation", Label = "Renovation / power", IsOk = true, Detail = "No renovations yet (optional)" });
            string left, right;
            PlanPanelController.FormatCompactChecklist(result, out left, out right);
            string plain = StripTags(left) + "\n" + StripTags(right);
            StringAssert.Contains("[!] No venue yet", plain);
            StringAssert.Contains("[!] No table placed", plain);
            StringAssert.Contains("[OK] No dealer needed", plain);
            StringAssert.Contains("[OK] Trash cleared", plain);
            StringAssert.Contains("[OK] Renovation optional", plain);
        }

        [Test]
        public void CompactEstimate_FitsSingleLineAndKeepsRevenueAndNet()
        {
            var estimate = new TonightEstimate
            {
                HasActiveTables = true, Customers = 5,
                LowRevenue = 134, ExpectedRevenue = 307, HighRevenue = 452,
                FixedExpenses = 213,
                LowNet = -79, ExpectedNet = 94, HighNet = 239
            };
            string text = PlanPanelController.FormatCompactEstimate(estimate);
            StringAssert.Contains("5 guests", text);
            StringAssert.Contains("$134-$452", text);
            StringAssert.Contains("-$79 to $239", text);
            Assert.LessOrEqual(text.Length, 64, "16 px tek satıra sığmalı: " + text);

            var idle = new TonightEstimate { HasActiveTables = false, FixedExpenses = 20 };
            string idleText = PlanPanelController.FormatCompactEstimate(idle);
            StringAssert.Contains("no active table", idleText);
            StringAssert.Contains("$20", idleText);
            Assert.LessOrEqual(idleText.Length, 64);
        }

        [Test]
        public void FixedCostsBreakdown_ListsComponentsAndMatchesFixedTotal()
        {
            var estimate = new TonightEstimate
            {
                HasActiveTables = true, Customers = 7,
                Rent = 130, Wages = 96, Electricity = 15, Agreements = 0, FixedExpenses = 241,
                LowRevenue = 381, ExpectedRevenue = 700, HighRevenue = 1127,
                LowNet = 140, ExpectedNet = 459, HighNet = 886
            };
            string text = PlanPanelController.FormatFixedCostsBreakdown(estimate);
            StringAssert.Contains("Rent $130", text);
            StringAssert.Contains("Wages $96", text);
            StringAssert.Contains("Electricity $15", text);
            StringAssert.Contains("Agreements $0", text, "BAL18-08: sıfır kalem de görünür");
            StringAssert.Contains("= $241/night", text);
            Assert.LessOrEqual(text.Length, 74, "15 px tek satıra sığar: " + text);

            var withAgreements = new TonightEstimate
            {
                Rent = 10, Wages = 20, Electricity = 5, Agreements = 7, FixedExpenses = 42
            };
            string all = PlanPanelController.FormatFixedCostsBreakdown(withAgreements);
            StringAssert.Contains("Agreements $7", all);
            StringAssert.Contains("= $42/night", all);

            string zero = PlanPanelController.FormatFixedCostsBreakdown(new TonightEstimate());
            StringAssert.Contains("Rent $0 + Wages $0 + Electricity $0 + Agreements $0 = $0/night", zero);
            Assert.AreEqual("", PlanPanelController.FormatFixedCostsBreakdown(null));
            Assert.AreEqual("ITEM UPKEEP ONLY", PlanPanelController.ItemUpkeepLabel);
        }

        [Test]
        public void TutorialBubble_InVenueReplacesStreetPinHintWithVenueContext()
        {
            var steps = NecmiDialogueCatalog.CreateDefaultSteps();
            NecmiTutorialStep openMap = null;
            NecmiTutorialStep tableDealer = null;
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].Id == "open_map") openMap = steps[i];
                if (steps[i].Id == "table_and_dealer") tableDealer = steps[i];
            }
            Assert.IsNotNull(openMap);
            Assert.IsNotNull(tableDealer);

            string body, hint;
            bool compact;
            TutorialController.ResolveBubbleText(SceneNames.Venue, openMap, NightPhase.Plan, out body, out hint, out compact);
            Assert.IsTrue(compact, "mekânda sokak/harita adımı kompakt karta geçer");
            Assert.AreEqual(TutorialController.VenuePlanHintBody, body);
            Assert.AreEqual("", hint);
            Assert.IsFalse(body.Contains("neighborhood pin"), "bağlamsız şehir haritası ipucu kalmaz");
            Assert.IsFalse(string.IsNullOrEmpty(body), "boş gövde asla olmaz");

            TutorialController.ResolveBubbleText(SceneNames.Venue, openMap, NightPhase.Open, out body, out hint, out compact);
            Assert.IsTrue(compact);
            Assert.AreEqual(TutorialController.VenueOpenHintBody, body);

            // Sokakta aynı adım orijinal metnini korur.
            TutorialController.ResolveBubbleText(SceneNames.Street, openMap, NightPhase.Open, out body, out hint, out compact);
            Assert.IsFalse(compact);
            Assert.AreEqual(openMap.TextEn, body);
            Assert.AreEqual(openMap.HintEn, hint);

            // Mekâna uygun adım (masa + krupiye) bağlamsal kısa metne çözülür, kompakt karta geçer.
            TutorialController.ResolveBubbleText(SceneNames.Venue, tableDealer, NightPhase.Plan, out body, out hint, out compact);
            Assert.IsTrue(compact);
            Assert.AreEqual(TutorialController.VenuePlaceTableBody, body);
            Assert.AreEqual("", hint);
        }

        [Test]
        public void TutorialBubble_OutOfContextStepsAreDetected()
        {
            Assert.IsTrue(TutorialController.IsOutOfContextVenueStep("open_map"));
            Assert.IsTrue(TutorialController.IsOutOfContextVenueStep("chase_500"));
            Assert.IsTrue(TutorialController.IsOutOfContextVenueStep("get_venue"));
            Assert.IsFalse(TutorialController.IsOutOfContextVenueStep("table_and_dealer"));
            Assert.IsFalse(TutorialController.IsOutOfContextVenueStep("open_night"));
            Assert.IsFalse(TutorialController.IsOutOfContextVenueStep("read_report"));
        }

        // --- FIX-11 (r10): PLAN paneli gece kapalı / plan açık, kamera payı ve öğretici kartı ---

        [Test]
        public void PlanPanel_DefaultsOpenInPlanAndClosedInNight()
        {
            Assert.IsTrue(PlanPanelController.DefaultPanelExpanded(NightPhase.Plan));
            Assert.IsFalse(PlanPanelController.DefaultPanelExpanded(NightPhase.Open));
            Assert.IsFalse(PlanPanelController.DefaultPanelExpanded(NightPhase.DecisionEvent));
            Assert.IsFalse(PlanPanelController.DefaultPanelExpanded(NightPhase.Report));

            // Plan -> Open: gece başlarken panel kendiliğinden kapanır.
            bool closed = PlanPanelController.NextPanelExpanded(NightPhase.Plan, NightPhase.Open, true);
            Assert.IsFalse(closed, "gece/Open fazına geçişte panel kapanır");
            // Open -> DecisionEvent -> Open: kapalı kalır.
            Assert.IsFalse(PlanPanelController.NextPanelExpanded(NightPhase.Open, NightPhase.DecisionEvent, false));
            Assert.IsFalse(PlanPanelController.NextPanelExpanded(NightPhase.DecisionEvent, NightPhase.Open, false));
            // Open -> Plan (yeni gece planı): panel açık varsayılana döner.
            Assert.IsTrue(PlanPanelController.NextPanelExpanded(NightPhase.Open, NightPhase.Plan, false));
            // Aynı fazda kullanıcının açma/kapama seçimi korunur.
            Assert.IsTrue(PlanPanelController.NextPanelExpanded(NightPhase.Open, NightPhase.Open, true));
            Assert.IsTrue(PlanPanelController.NextPanelExpanded(NightPhase.Plan, NightPhase.Plan, true));
            Assert.IsFalse(PlanPanelController.NextPanelExpanded(NightPhase.Open, NightPhase.Open, false));
        }

        [Test]
        public void PlanPanel_VisibilityToggleAndBuildChromeRules()
        {
            // Gece kapalı: panel yok, sağ üstte altın PLAN açma düğmesi var.
            Assert.IsFalse(PlanPanelController.ShouldShowPlanPanel(false, false));
            Assert.IsTrue(PlanPanelController.ShouldShowPlanToggle(false, false));
            // Kullanıcı gece paneli açtı: panel var, açma düğmesi gizli.
            Assert.IsTrue(PlanPanelController.ShouldShowPlanPanel(true, false));
            Assert.IsFalse(PlanPanelController.ShouldShowPlanToggle(true, false));
            // Rapor arkası: panel de düğme de yok (FIX-7 korunur).
            Assert.IsFalse(PlanPanelController.ShouldShowPlanPanel(true, true));
            Assert.IsFalse(PlanPanelController.ShouldShowPlanToggle(false, true));
            // BUILD MODE kurdelesi + aksiyon çubuğu yalnız Plan fazında ve panel açıkken.
            Assert.IsTrue(PlanPanelController.ShouldShowBuildChrome(NightPhase.Plan, true, false));
            Assert.IsFalse(PlanPanelController.ShouldShowBuildChrome(NightPhase.Plan, false, false));
            Assert.IsFalse(PlanPanelController.ShouldShowBuildChrome(NightPhase.Open, true, false));
            Assert.IsFalse(PlanPanelController.ShouldShowBuildChrome(NightPhase.Plan, true, true));
        }

        [Test]
        public void PlanToggleButton_SitsTopRightBelowCityRankAndOnScreen()
        {
            Rect toggle = HudLayout.PlanToggleRect();
            Assert.IsTrue(HudLayout.IsOnScreen(toggle, 16f));
            Assert.IsFalse(HudLayout.Overlaps(toggle, HudLayout.CityRankBadgeRect()), "City Rank rozetinin altında");
            Assert.IsFalse(HudLayout.Overlaps(toggle, HudLayout.CapsuleGroupRect()));
            Assert.LessOrEqual(toggle.y - (HudLayout.CityRankBadgeRect().y + HudLayout.CityRankBadgeRect().height), 12f);
            Assert.AreEqual(102f, toggle.y, 0.01f);
            // Ekranın %27'sini kaplayan panel gece kapalıyken diorama tam genişlikte kalır:
            // kamera panel payı yokken daha geniş görüş açısı (daha küçük ortho) kullanır.
            VenueCameraFraming withPanel = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier1, 16f / 9f, true);
            VenueCameraFraming fullView = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier1, 16f / 9f, false);
            Assert.Less(fullView.OrthoSize, withPanel.OrthoSize, "panel kapalıyken diorama daha büyük çerçevelenir");
            Assert.Greater(Mathf.Abs(withPanel.PanelShiftX), 0.1f, "panel açıkken kadraj sola kayar");
            Assert.AreEqual(0f, fullView.PanelShiftX, 0.001f, "panel kapalıyken tam geniş görünüm");
        }

        [Test]
        public void TutorialVenueContextTexts_AreShortContextualAndNeverEmpty()
        {
            Assert.AreEqual(TutorialController.VenuePlaceTableBody,
                TutorialController.ResolveVenueHintBody("table_and_dealer", NightPhase.Plan, false, false, "long step text"));
            Assert.AreEqual(TutorialController.VenueAssignDealerBody,
                TutorialController.ResolveVenueHintBody("table_and_dealer", NightPhase.Plan, true, false, "long step text"));
            Assert.AreEqual(TutorialController.VenuePlanHintBody,
                TutorialController.ResolveVenueHintBody("table_and_dealer", NightPhase.Plan, true, true, "long step text"));
            Assert.AreEqual(TutorialController.VenueOpenHintBody,
                TutorialController.ResolveVenueHintBody("open_night", NightPhase.Open, true, true, "long step text"));
            Assert.AreEqual(TutorialController.VenueOpenHintBody,
                TutorialController.ResolveVenueHintBody("read_report", NightPhase.DecisionEvent, true, true, "long step text"));
            // Bağlamsız sokak adımı bile mekânda kısa mekân metnine döner.
            string outOfContext = TutorialController.ResolveVenueHintBody("open_map", NightPhase.Plan, false, false,
                "Tap a neighborhood pin on the city map.");
            Assert.IsFalse(outOfContext.Contains("pin"));
            Assert.LessOrEqual(outOfContext.Length,
                HudLayout.TutorialVenueCharsPerLine * HudLayout.TutorialVenueMaxLines);
            Assert.That(HudLayout.TutorialVenueLineCount(outOfContext), Is.InRange(1, 3));

            // Boş metin yoksa kart hiç gösterilmez; metin varsa gösterilir.
            Assert.IsTrue(TutorialController.ShouldShowBubble(true, true, false, false, true, false, true));
            Assert.IsFalse(TutorialController.ShouldShowBubble(true, true, false, false, true, false, false));
            Assert.AreEqual("", TutorialController.FitVenueBody("   "));
            Assert.AreEqual("", TutorialController.FitVenueBody(null));
        }

        [Test]
        public void TutorialVenueCard_HeightFollowsContentAndStaysWithinMax()
        {
            string oneLine = "Place your first table.";
            Assert.AreEqual(1, HudLayout.TutorialVenueLineCount(oneLine));
            float minHeight = HudLayout.TutorialVenueBubbleHeightFor(oneLine);
            Assert.GreaterOrEqual(minHeight, HudLayout.TutorialVenueBubbleMinHeight);
            Assert.LessOrEqual(minHeight, HudLayout.TutorialVenueBubbleMaxHeight);

            // 2-3 satırlık metin kartı büyütür ama 130 px tavanını aşmaz.
            string twoLines = new string('a', 70);
            string threeLines = new string('a', 130);
            Assert.AreEqual(2, HudLayout.TutorialVenueLineCount(twoLines));
            Assert.AreEqual(3, HudLayout.TutorialVenueLineCount(threeLines));
            float h2 = HudLayout.TutorialVenueBubbleHeightFor(twoLines);
            float h3 = HudLayout.TutorialVenueBubbleHeightFor(threeLines);
            Assert.AreEqual(minHeight, h2, "1-2 satır portre yüksekliğindeki asgari kartta kalır (boş alan yok)");
            Assert.Greater(h3, h2, "3 satır kartı büyütür");
            Assert.LessOrEqual(h3, HudLayout.TutorialVenueBubbleMaxHeight);
            Assert.LessOrEqual(h3, 130f);
            Assert.IsTrue(HudLayout.IsOnScreen(HudLayout.TutorialVenueBubbleRectFor(h3), 16f));
            Assert.IsFalse(HudLayout.Overlaps(HudLayout.TutorialVenueBubbleRectFor(h3), HudLayout.BuildActionBarRect()));
            Assert.IsFalse(HudLayout.Overlaps(HudLayout.TutorialVenueBubbleRectFor(h3), HudLayout.PlanPanelRect()));

            // 4+ satıra taşan metin 3 satırda "..." ile kesilir.
            string longBody = new string('b', 400);
            string fitted = TutorialController.FitVenueBody("word " + longBody);
            Assert.LessOrEqual(fitted.Length, HudLayout.TutorialVenueCharsPerLine * HudLayout.TutorialVenueMaxLines);
            Assert.IsTrue(fitted.EndsWith("..."));
            Assert.AreEqual(3, HudLayout.TutorialVenueLineCount(fitted));
        }

        [Test]
        public void PlanPanel_NewChromeBoundsStayBetweenHudAndBuildBarAndKeepCameraRules()
        {
            // GAMEART-2 paneli 560×872: sağ 16, üst 112, alt 984 (alt aksiyon çubuğu 992'de başlar).
            Assert.AreEqual(560f, BuildCatalogRules.PanelWidth, 0.01f);
            Assert.AreEqual(872f, BuildCatalogRules.PanelHeight, 0.01f);
            var panel = new Rect(1920f - 16f - BuildCatalogRules.PanelWidth, 112f,
                BuildCatalogRules.PanelWidth, BuildCatalogRules.PanelHeight);
            Assert.AreEqual(1344f, panel.x, 0.01f);
            Assert.AreEqual(1904f, panel.xMax, 0.01f);
            Assert.AreEqual(984f, panel.yMax, 0.01f);
            Assert.GreaterOrEqual(panel.yMin, 102f + 8f, "HUD altıyla en az 8 px nefes");
            Assert.LessOrEqual(panel.yMax, HudLayout.BuildActionBarRect().yMin - 8f + 0.01f,
                "alt aksiyon çubuğuyla en az 8 px nefes");
            // İki sıra 236×208 kart (428 px) 4 px maske payıyla 432 px viewport'a tam sığar.
            Assert.AreEqual(428f, BuildCatalogRules.GridHeight(4), 0.01f);
            Assert.AreEqual(432f, BuildCatalogRules.ViewportHeight, 0.01f);
            Assert.LessOrEqual(4f + BuildCatalogRules.GridHeight(4), BuildCatalogRules.ViewportHeight + 0.01f);
            // Gizleme/kamera payı davranışı aynı kalır: gece kapalı, planda açık, raporda gizli.
            Assert.IsTrue(PlanPanelController.ShouldShowPlanPanel(true, false));
            Assert.IsFalse(PlanPanelController.ShouldShowPlanPanel(true, true));
            Assert.IsTrue(PlanPanelController.ShouldShowBuildChrome(NightPhase.Plan, true, false));
            Assert.IsFalse(PlanPanelController.ShouldShowBuildChrome(NightPhase.Plan, true, true));
            Assert.IsFalse(PlanPanelController.ShouldShowBuildChrome(NightPhase.Open, true, false));
            // Panel açık/kapalı kamera çerçevelemesi eski sözleşmeyi korur.
            VenueCameraFraming withPanel = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier1, 16f / 9f, true);
            VenueCameraFraming fullView = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier1, 16f / 9f, false);
            Assert.Less(fullView.OrthoSize, withPanel.OrthoSize);
            Assert.Greater(Mathf.Abs(withPanel.PanelShiftX), 0.1f);
        }

        [Test]
        public void BuildActionBar_AndDoneButton_SitLeftOfPanelWithReadableGreenFace()
        {
            Rect bar = HudLayout.BuildActionBarRect();
            Rect panel = HudLayout.PlanPanelRect();
            Rect toolbar = HudLayout.ToolbarRect();
            // WP-7 (V07): alt aksiyon çubuğu sol ikon çubuğu ile PLAN paneli arasında.
            Assert.GreaterOrEqual(bar.x, toolbar.x + toolbar.width + 10f, "sol ikon çubuğuyla en az 10 px boşluk");
            Assert.LessOrEqual(bar.x + bar.width, panel.x - 16f + 0.01f, "PLAN panelinden en az 16 px sol");
            Assert.GreaterOrEqual(bar.y, panel.y + panel.height + 8f - 0.01f, "panel altıyla en az 8 px boşluk");
            Assert.IsTrue(HudLayout.IsOnScreen(bar, 0f));
            Assert.IsFalse(HudLayout.Overlaps(bar, panel));
            Assert.IsFalse(HudLayout.Overlaps(bar, toolbar));

            // DONE düğmesi çubuğun sağında ama panel dışında; EXIT BUILD alt yazısı yeşil yüzde.
            float doneX = bar.x + HudLayout.BuildDoneButtonX;
            float doneY = bar.y + HudLayout.BuildDoneButtonY;
            Rect done = new Rect(doneX, doneY, HudLayout.BuildDoneButtonWidth, HudLayout.BuildDoneButtonHeight);
            Assert.LessOrEqual(doneX + done.width, bar.x + bar.width - 12f, "DONE çubuk içinde sağ pay");
            Assert.LessOrEqual(doneX + done.width, panel.x - 16f + 0.01f, "DONE PLAN panelinin solunda");
            Assert.IsFalse(HudLayout.Overlaps(done, panel));
            Assert.GreaterOrEqual(HudLayout.BuildDoneButtonHeight, 58f, "DONE düğmesi iki satır için yeterince yüksek");
            const float spriteBorder = 52f;
            const float spriteRim = 28f;
            float border = Mathf.Min(spriteBorder, HudLayout.BuildDoneButtonHeight * 0.5f);
            float faceBottom = HudLayout.BuildDoneButtonHeight - spriteRim * border / spriteBorder;
            float labelBottom = HudLayout.BuildDoneLabelY + HudLayout.BuildDoneLabelHeight;
            float subLabelBottom = HudLayout.BuildDoneSubLabelY + HudLayout.BuildDoneSubLabelHeight;
            Assert.LessOrEqual(labelBottom, faceBottom - 1f, "DONE yeşil yüzde");
            Assert.LessOrEqual(subLabelBottom, faceBottom - 1.5f, "EXIT BUILD koyu alt dudağa taşmaz");
            Assert.GreaterOrEqual(HudLayout.BuildDoneSubLabelFontSize, 12f, "alt yazı okunur boyutta");
            Assert.GreaterOrEqual(HouseEdge.UI.Theme.UiTheme.ContrastRatio(
                HouseEdge.UI.Theme.UiTheme.ButtonTextColor, HouseEdge.UI.Theme.UiTheme.Green500), 4.5f,
                "DONE/EXIT BUILD koyu mürekkep yeşil yüzde yüksek kontrast");
        }
    }
}
