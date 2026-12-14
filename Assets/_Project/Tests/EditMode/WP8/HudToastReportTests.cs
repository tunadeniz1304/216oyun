using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.Tests.Fakes;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.WP8
{
    // H-17 (HUD hız/Tables yalnız mekân gecesi), H-23 (hız tuşu kapısı),
    // H-24 (toast kuyruğu + tür rengi), H-21 (gece raporu okunabilirliği)
    // saf metin/kuyruk/kapı testleri.
    [TestFixture]
    public class HudToastReportTests
    {
        // --- H-24 toast kuyruğu ---

        [Test]
        public void ToastQueue_KeepsFifoOrderAndShowsMaxThree()
        {
            var queue = new ToastQueue();
            queue.Enqueue("one", ToastKind.Info, 0f);
            queue.Enqueue("two", ToastKind.Warning, 0f);
            queue.Enqueue("three", ToastKind.Error, 0f);
            queue.Enqueue("four", ToastKind.Success, 0f);

            List<ToastQueueItem> visible = queue.Visible(0f);
            Assert.AreEqual(3, visible.Count);
            Assert.AreEqual("one", visible[0].Text);
            Assert.AreEqual("two", visible[1].Text);
            Assert.AreEqual("three", visible[2].Text);
            Assert.AreEqual(1, queue.PendingCount);
        }

        [Test]
        public void ToastQueue_ExpiresAfterDisplaySecondsAndPromotesNext()
        {
            var queue = new ToastQueue();
            queue.Enqueue("one", ToastKind.Info, 0f);
            queue.Enqueue("two", ToastKind.Info, 0f);
            queue.Enqueue("three", ToastKind.Info, 0f);
            queue.Enqueue("four", ToastKind.Info, 0f);

            // Gösterim süresi dolmadan hiçbiri düşmez.
            Assert.AreEqual(3, queue.Visible(ToastQueue.DisplaySeconds - 0.1f).Count);

            // Süre dolunca ilk üç düşer, bekleyen dördüncü ekrana gelir.
            List<ToastQueueItem> visible = queue.Visible(ToastQueue.DisplaySeconds);
            Assert.AreEqual(1, visible.Count);
            Assert.AreEqual("four", visible[0].Text);

            // Dördüncü de kendi gösterim süresinde düşer.
            Assert.AreEqual(0, queue.Visible(ToastQueue.DisplaySeconds * 2f).Count);
        }

        [Test]
        public void ToastQueue_LateMessageDoesNotExtendEarlierOnes()
        {
            var queue = new ToastQueue();
            queue.Enqueue("early", ToastKind.Info, 0f);
            queue.Enqueue("late", ToastKind.Info, 3f);
            // "early" 3.5'te düşer; "late" 3'te kuyruğa girip görünür olduğu
            // için 6.5'e kadar kalır.
            List<ToastQueueItem> visible = queue.Visible(4f);
            Assert.AreEqual(1, visible.Count);
            Assert.AreEqual("late", visible[0].Text);
            Assert.AreEqual(1, queue.Visible(6.4f).Count);
            Assert.AreEqual(0, queue.Visible(6.6f).Count);
        }

        [Test]
        public void ToastQueue_IgnoresEmptyAndCapsBacklog()
        {
            var queue = new ToastQueue();
            queue.Enqueue("", ToastKind.Info, 0f);
            queue.Enqueue(null, ToastKind.Info, 0f);
            Assert.AreEqual(0, queue.Count);

            for (int i = 0; i < ToastQueue.MaxQueued + 5; i++)
            {
                queue.Enqueue("m" + i, ToastKind.Info, 0f);
            }
            Assert.AreEqual(ToastQueue.MaxQueued, queue.Count);
            Assert.AreEqual(ToastQueue.MaxVisible, queue.Visible(0f).Count);
        }

        [Test]
        public void ToastClassify_MapsCommonMessagesToKinds()
        {
            Assert.AreEqual(ToastKind.Warning,
                ToastView.Classify("Warning: 2 table(s) have no dealer and will stay closed tonight."));
            Assert.AreEqual(ToastKind.Error,
                ToastView.Classify("Cannot open the night: no tables placed."));
            Assert.AreEqual(ToastKind.Error,
                ToastView.Classify("No tables here."));
            Assert.AreEqual(ToastKind.Error,
                ToastView.Classify("Could not place Hi-Lo Table (no free space)."));
            Assert.AreEqual(ToastKind.Success,
                ToastView.Classify("Milestone complete: First $500"));
            Assert.AreEqual(ToastKind.Success,
                ToastView.Classify("Placed Hi-Lo Table."));
            Assert.AreEqual(ToastKind.Info,
                ToastView.Classify("Night 12 begins."));
            Assert.AreEqual(ToastKind.Info, ToastView.Classify(null));
        }

        [Test]
        public void ToastKindColors_AreDistinctPerKind()
        {
            var hexes = new HashSet<string>
            {
                ToastView.KindColorHex(ToastKind.Info),
                ToastView.KindColorHex(ToastKind.Warning),
                ToastView.KindColorHex(ToastKind.Error),
                ToastView.KindColorHex(ToastKind.Success)
            };
            Assert.AreEqual(4, hexes.Count);
        }

        // --- H-17 / H-23 kapıları ---

        [Test]
        public void ShowVenueNightControls_OnlyVenueOpen()
        {
            Assert.IsTrue(HudTextFormatter.ShowVenueNightControls(NightMode.Venue, NightPhase.Open));
            Assert.IsFalse(HudTextFormatter.ShowVenueNightControls(NightMode.Street, NightPhase.Open));
            Assert.IsFalse(HudTextFormatter.ShowVenueNightControls(NightMode.Venue, NightPhase.Plan));
            Assert.IsFalse(HudTextFormatter.ShowVenueNightControls(NightMode.Venue, NightPhase.DecisionEvent));
            Assert.IsFalse(HudTextFormatter.ShowVenueNightControls(NightMode.Venue, NightPhase.Report));
            Assert.IsFalse(HudTextFormatter.ShowVenueNightControls(NightMode.Street, NightPhase.Plan));
        }

        [Test]
        public void SpeedKeyGate_OnlyVenueOpenWithoutExternalPause()
        {
            Assert.IsTrue(NightController.ShouldHandleSpeedKeys(NightMode.Venue, NightPhase.Open, false));
            // Sokak gecesi Open olsa bile Space hile refleksine aittir.
            Assert.IsFalse(NightController.ShouldHandleSpeedKeys(NightMode.Street, NightPhase.Open, false));
            // Mini masa açıkken (dış duraklatma) tuşlar işlemez.
            Assert.IsFalse(NightController.ShouldHandleSpeedKeys(NightMode.Venue, NightPhase.Open, true));
            Assert.IsFalse(NightController.ShouldHandleSpeedKeys(NightMode.Venue, NightPhase.Plan, false));
            Assert.IsFalse(NightController.ShouldHandleSpeedKeys(NightMode.Venue, NightPhase.DecisionEvent, false));
        }

        // --- H-17/H-21 metin biçimleri ---

        [Test]
        public void FormatSatisfaction_NamesLastNightAverage()
        {
            Assert.AreEqual("Satisfaction (last night) 50/100", HudTextFormatter.FormatSatisfaction(50f));
            Assert.AreEqual("Satisfaction (last night) 73/100", HudTextFormatter.FormatSatisfaction(72.6f));
        }

        [Test]
        public void HumanizeId_ReadableEnglish()
        {
            Assert.AreEqual("Cash 500 street", HudTextFormatter.HumanizeId("cash_500_street"));
            Assert.AreEqual("Rigged table caught", HudTextFormatter.HumanizeId("rigged_table_caught"));
            Assert.AreEqual("Foreclosure", HudTextFormatter.HumanizeId("foreclosure"));
            Assert.AreEqual("", HudTextFormatter.HumanizeId(""));
            Assert.AreEqual("", HudTextFormatter.HumanizeId(null));
        }

        [Test]
        public void FormatNetResult_ColoredAndLarge()
        {
            StringAssert.Contains("Net profit: +$60", HudTextFormatter.FormatNetResult(60, "Net profit"));
            StringAssert.Contains("#63D67E", HudTextFormatter.FormatNetResult(60, "Net profit"));
            StringAssert.Contains("<size=150%>", HudTextFormatter.FormatNetResult(60, "Net profit"));
            StringAssert.Contains("#FF6B6B", HudTextFormatter.FormatNetResult(-50, "Net profit"));
            StringAssert.Contains("Net profit: -$50", HudTextFormatter.FormatNetResult(-50, "Net profit"));
        }

        // --- H-21 gece raporu ---

        private static FakeContentCatalog CatalogWithMilestoneAndEvent()
        {
            FakeContentCatalog catalog = FakeContentCatalog.CreateEmpty();
            catalog.AddMilestone(new MilestoneDefinitionData
            {
                Id = "cash_500_street",
                DisplayNameEn = "First $500",
                Threshold = 500f
            });
            catalog.AddMilestone(new MilestoneDefinitionData
            {
                Id = "first_venue",
                DisplayNameEn = "Back Room Owner",
                Threshold = 1f
            });
            catalog.AddEvent(new EventDefinitionData
            {
                Id = "drunk_brawl",
                TitleEn = "Drunk Brawl"
            });
            return catalog;
        }

        [Test]
        public void VenueReport_TopLineIsColoredNetResult()
        {
            var report = new NightReport { NetProfit = -60, CashAfter = 940 };
            string body = NightReportPanel.FormatVenueReport(report);
            string firstLine = body.Split('\n')[0];
            StringAssert.Contains("Net profit: -$60", firstLine);
            StringAssert.Contains("#FF6B6B", firstLine);
            StringAssert.Contains("<size=150%>", firstLine);
        }

        [Test]
        public void VenueReport_MilestoneIdsShownAsDisplayNames()
        {
            var report = new NightReport();
            report.MilestoneIdsCompleted.Add("cash_500_street");
            string body = NightReportPanel.FormatVenueReport(report, CatalogWithMilestoneAndEvent(), new GameState());
            StringAssert.Contains("Milestones: First $500", body);
            StringAssert.DoesNotContain("cash_500_street", body);
        }

        [Test]
        public void VenueReport_UnknownMilestoneHumanizedWithoutCatalog()
        {
            var report = new NightReport();
            report.MilestoneIdsCompleted.Add("cash_500_street");
            string body = NightReportPanel.FormatVenueReport(report);
            StringAssert.Contains("Milestones: Cash 500 street", body);
            Assert.IsFalse(body.Contains("cash_500_street"));
        }

        [Test]
        public void VenueReport_TheftLineNamesLightFingeredStaff()
        {
            var state = new GameState();
            state.Staff.Add(new StaffMemberState
            {
                StaffId = "staff_1", DisplayName = "Lisa Costa", HiddenTrait = StaffTrait.LightFingers
            });
            state.Staff.Add(new StaffMemberState
            {
                StaffId = "staff_2", DisplayName = "Honest Bob", HiddenTrait = StaffTrait.Honest
            });
            var report = new NightReport { TheftAmount = 35 };
            string body = NightReportPanel.FormatVenueReport(report, CatalogWithMilestoneAndEvent(), state);
            StringAssert.Contains("Theft: -$35 (Light-fingered staff: Lisa Costa)", body);
            StringAssert.DoesNotContain("Honest Bob", body);
        }

        [Test]
        public void VenueReport_TheftWithoutStateFallsBackToGenericReason()
        {
            var report = new NightReport { TheftAmount = 20 };
            string body = NightReportPanel.FormatVenueReport(report);
            StringAssert.Contains("Theft: -$20 (Light-fingered staff)", body);
        }

        [Test]
        public void VenueReport_EventLineShowsEventName()
        {
            var state = new GameState();
            state.ActiveInstantEvents.Add(new EventInstanceState { EventDefinitionId = "drunk_brawl" });
            var report = new NightReport { EventsCashDelta = -25 };
            string body = NightReportPanel.FormatVenueReport(report, CatalogWithMilestoneAndEvent(), state);
            StringAssert.Contains("Events — Drunk Brawl: -$25", body);
        }

        [Test]
        public void VenueReport_EventsLineLegacyWhenNoNamesKnown()
        {
            var report = new NightReport { EventsCashDelta = -150 };
            string body = NightReportPanel.FormatVenueReport(report);
            StringAssert.Contains("Events: -$150", body);
        }

        [Test]
        public void VenueReport_NextGoalNamesFirstIncompleteMilestone()
        {
            var state = new GameState();
            state.Milestones.Add(new MilestoneProgressState
            {
                MilestoneId = "cash_500_street", CurrentValue = 500f, IsCompleted = true
            });
            state.Milestones.Add(new MilestoneProgressState
            {
                MilestoneId = "first_venue", CurrentValue = 0f, IsCompleted = false
            });
            var report = new NightReport();
            string body = NightReportPanel.FormatVenueReport(report, CatalogWithMilestoneAndEvent(), state);
            StringAssert.Contains("Next goal: Back Room Owner (0 / 1)", body);
        }

        [Test]
        public void VenueReport_NoNextGoalWhenAllMilestonesDone()
        {
            var state = new GameState();
            state.Milestones.Add(new MilestoneProgressState
            {
                MilestoneId = "cash_500_street", IsCompleted = true
            });
            state.Milestones.Add(new MilestoneProgressState
            {
                MilestoneId = "first_venue", IsCompleted = true
            });
            var report = new NightReport();
            string body = NightReportPanel.FormatVenueReport(report, CatalogWithMilestoneAndEvent(), state);
            StringAssert.DoesNotContain("Next goal:", body);
        }

        // --- Dalga 2a karar satirlari (W2a verisi -> HC raporu) ---

        [Test]
        public void VenueReport_DecisionResolutionsShownAsLines()
        {
            var report = new NightReport();
            report.DecisionResolutions.Add(new DecisionResolutionState
            {
                EventId = "decision_hasan_amca_again",
                ChoiceId = "let_him_play",
                TitleEn = "Hasan Amca Again",
                ChoiceLabelEn = "Let him play",
                OutcomeTextEn = "Hasan wins big and tips the house."
            });
            string body = NightReportPanel.FormatVenueReport(report);
            StringAssert.Contains("Decisions tonight:", body);
            StringAssert.Contains("Hasan Amca Again — Let him play: Hasan wins big and tips the house.", body);
        }

        [Test]
        public void VenueReport_DecisionFallbackHumanizesIdsAndSkipsEmpty()
        {
            var report = new NightReport();
            report.DecisionResolutions.Add(new DecisionResolutionState
            {
                EventId = "decision_raid", ChoiceId = "bribe_out", TitleEn = "", ChoiceLabelEn = "", OutcomeTextEn = ""
            });
            report.DecisionResolutions.Add(new DecisionResolutionState
            {
                EventId = "", ChoiceId = "", TitleEn = "", ChoiceLabelEn = "", OutcomeTextEn = ""
            });
            List<string> lines = NightReportPanel.FormatDecisionResolutionLines(report);
            Assert.AreEqual(1, lines.Count);
            Assert.AreEqual("Decision raid — Bribe out", lines[0]);
            StringAssert.Contains("Decision raid — Bribe out", NightReportPanel.FormatVenueReport(report));
        }

        [Test]
        public void VenueReport_NoDecisionLinesWhenNoResolutions()
        {
            var report = new NightReport();
            StringAssert.DoesNotContain("Decisions tonight:", NightReportPanel.FormatVenueReport(report));
        }

        // --- Dalga 2c pasif mekan satirlari (W2c verisi -> HC raporu) ---

        [Test]
        public void VenueReport_PassiveVenueLinesFromProvider()
        {
            var state = new GameState();
            state.Venues.Add(new VenueInstanceState
            {
                InstanceId = "v_old", DisplayName = "Old Depot", Tier = VenueTier.Tier2,
                Status = VenueStatus.Passive, LastPassiveNetCash = 120, LastPassiveHeatDelta = 2
            });
            var report = new NightReport { PassiveNetTotal = 120 };
            report.PassiveVenues.Add(new PassiveVenueResult
            {
                VenueInstanceId = "v_old", NetCash = 120, HeatDelta = 2f
            });
            string body = NightReportPanel.FormatVenueReport(report, null, state);
            StringAssert.Contains("Held venues net: +$120", body);
            StringAssert.Contains("Held venue 'Old Depot' (tier 2): +$120 net, +2 heat", body);
        }

        [Test]
        public void VenueReport_PassiveFallbackWithoutState()
        {
            var report = new NightReport { PassiveNetTotal = -50 };
            report.PassiveVenues.Add(new PassiveVenueResult
            {
                VenueInstanceId = "old_depot_1", NetCash = -50, HeatDelta = -1f
            });
            string body = NightReportPanel.FormatVenueReport(report);
            StringAssert.Contains("Held venue 'Old depot 1': -$50 net, -1 heat", body);
        }

        [Test]
        public void VenueReport_NoPassiveLinesWhenNone()
        {
            var report = new NightReport();
            StringAssert.DoesNotContain("Held venue '", NightReportPanel.FormatVenueReport(report));
            Assert.AreEqual(0, NightReportPanel.FormatPassiveVenueLines(report, null).Count);
        }

        [Test]
        public void StreetReport_TopLineIsColoredNetChange()
        {
            var report = new StreetNightReport { NetChangeTonight = 120, CashAfter = 620 };
            string body = NightReportPanel.FormatStreetReport(report);
            string firstLine = body.Split('\n')[0];
            StringAssert.Contains("Net change: +$120", firstLine);
            StringAssert.Contains("#63D67E", firstLine);
        }
    }
}
