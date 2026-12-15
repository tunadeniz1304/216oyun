using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;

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
            StringAssert.Contains("OPEN NIGHT", body);

            TutorialController.ResolveBubbleText(SceneNames.Venue, openMap, NightPhase.Open, out body, out hint, out compact);
            Assert.IsTrue(compact);
            Assert.AreEqual(TutorialController.VenueOpenHintBody, body);

            // Sokakta aynı adım orijinal metnini korur.
            TutorialController.ResolveBubbleText(SceneNames.Street, openMap, NightPhase.Open, out body, out hint, out compact);
            Assert.IsFalse(compact);
            Assert.AreEqual(openMap.TextEn, body);
            Assert.AreEqual(openMap.HintEn, hint);

            // Mekâna uygun adım (masa + krupiye) mevcut anlatımını korur, kompakt karta geçer.
            TutorialController.ResolveBubbleText(SceneNames.Venue, tableDealer, NightPhase.Plan, out body, out hint, out compact);
            Assert.IsTrue(compact);
            Assert.AreEqual(tableDealer.TextEn, body);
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
    }
}
