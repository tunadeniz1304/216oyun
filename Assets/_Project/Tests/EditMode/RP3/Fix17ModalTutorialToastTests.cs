using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.RP3
{
    /// <summary>
    /// FIX-17 (r10) düzeltme testleri:
    /// - BUG-R10-01: tek modal kuralı / kuyruk (rapor açıkken karar kartı beklemede).
    /// - BUG-R10-02: toast kuyruğu dedup + süre sıfırlama + en fazla 3 satır.
    /// - BUG-R10-07: öğretici gövdesi asla görünmez kalmamalı (TMP maxVisibleLines=0)
    ///   ve mekân adımlarında boş gövde olmamalı.
    /// - Modal açıkken toast ve öğretici balonu gizli; yerleşimler çakışmıyor.
    /// </summary>
    [TestFixture]
    public class Fix17ModalTutorialToastTests
    {
        // ------------------------------------------------------------
        // 1) BUG-R10-01: tek modal kuyruğu
        // ------------------------------------------------------------

        [Test]
        public void ModalGate_DefersWhileOtherModalOpenAndOpensWhenClosed()
        {
            var gate = new ModalGate<string>();
            // Rapor açıkken gelen karar isteği kuyruğa girer, görünmez.
            Assert.IsTrue(gate.EnqueueIfBlocked("decision_table_fight", true),
                "rapor açıkken karar ertelenmeli");
            Assert.AreEqual(1, gate.PendingCount);
            string item;
            Assert.IsFalse(gate.TryDequeue(true, out item), "rapor açıkken karar hâlâ açılmamalı");
            Assert.IsNull(item);
            // Rapor kapanınca karar açılır.
            Assert.IsTrue(gate.TryDequeue(false, out item), "rapor kapanınca karar açılmalı");
            Assert.AreEqual("decision_table_fight", item);
            Assert.AreEqual(0, gate.PendingCount);
            // Engel yoksa istek kuyruğa alınmaz (hemen gösterilir).
            Assert.IsFalse(gate.EnqueueIfBlocked("decision_next", false));
            Assert.AreEqual(0, gate.PendingCount);
        }

        [Test]
        public void ModalGate_PreservesFifoAndDedupQuery()
        {
            var gate = new ModalGate<string>();
            gate.EnqueueIfBlocked("a", true);
            gate.EnqueueIfBlocked("b", true);
            Assert.IsTrue(gate.AnyPending(delegate (string s) { return s == "b"; }));
            Assert.IsFalse(gate.AnyPending(delegate (string s) { return s == "c"; }));
            string item;
            Assert.IsTrue(gate.TryDequeue(false, out item));
            Assert.AreEqual("a", item);
            Assert.IsTrue(gate.TryDequeue(false, out item));
            Assert.AreEqual("b", item);
            Assert.IsFalse(gate.TryDequeue(false, out item));
        }

        [Test]
        public void ReportThenDecision_OnlyOneModalVisible_ReportClosesDecisionOpens()
        {
            // Akış: rapor açık → karar isteği gelir → karar görünmez (kuyrukta);
            // rapor kapanınca karar açılır. Ters yönde de rapor karar kapanınca açılır.
            var decisionGate = new ModalGate<string>();
            var reportGate = new ModalGate<string>();
            bool reportVisible = true;
            bool decisionVisible = false;
            string deferred;
            if (decisionGate.EnqueueIfBlocked("Table Fight", reportVisible)) deferred = null;
            else { decisionVisible = true; deferred = null; }
            Assert.IsFalse(decisionVisible, "rapor açıkken karar kartı görünür olmamalı");
            Assert.AreEqual(1, decisionGate.PendingCount);
            // Rapor kapanır.
            reportVisible = false;
            if (decisionGate.TryDequeue(reportVisible, out deferred))
            {
                decisionVisible = true;
                Assert.AreEqual("Table Fight", deferred);
            }
            Assert.IsTrue(decisionVisible, "rapor kapanınca karar açılmalı");
            Assert.AreEqual(0, decisionGate.PendingCount);

            // Ters yön: karar açıkken gelen rapor kuyruğa girer.
            Assert.IsTrue(reportGate.EnqueueIfBlocked("END OF NIGHT 8 REPORT", decisionVisible));
            reportVisible = false;
            string pendingReport;
            Assert.IsFalse(reportGate.TryDequeue(decisionVisible, out pendingReport));
            decisionVisible = false;
            Assert.IsTrue(reportGate.TryDequeue(decisionVisible, out pendingReport));
            reportVisible = true;
            Assert.AreEqual("END OF NIGHT 8 REPORT", pendingReport);
            Assert.IsTrue(reportVisible);
        }

        [Test]
        public void CanvasRootOrder_SingleSourcePutsToastBelowModalsAndDecisionTop()
        {
            string[] order = NarrativeModalChrome.CanvasRootOrder;
            var seen = new HashSet<string>();
            for (int i = 0; i < order.Length; i++)
            {
                Assert.IsTrue(seen.Add(order[i]), "yinelenen kök: " + order[i]);
            }
            int hud = NarrativeModalChrome.CanvasRootOrderIndex("HudPanel");
            int plan = NarrativeModalChrome.CanvasRootOrderIndex("PlanPanel");
            int toast = NarrativeModalChrome.CanvasRootOrderIndex("ToastView");
            int report = NarrativeModalChrome.CanvasRootOrderIndex("NightReportPanel");
            int newspaper = NarrativeModalChrome.CanvasRootOrderIndex("NewspaperPanel");
            int cutscene = NarrativeModalChrome.CanvasRootOrderIndex("CutscenePanel");
            int host = NarrativeModalChrome.CanvasRootOrderIndex("MiniGameHostPanel");
            int decision = NarrativeModalChrome.CanvasRootOrderIndex("DecisionEventCard");
            Assert.GreaterOrEqual(hud, 0);
            Assert.Greater(plan, hud, "PLAN HUD'ın üstünde");
            Assert.Greater(toast, plan, "toast PLAN'ın üstünde");
            Assert.Greater(report, toast, "rapor toast'ın üstünde (toast modal altında)");
            Assert.Greater(decision, report, "karar kartı raporun üstünde");
            Assert.Greater(decision, newspaper);
            Assert.Greater(decision, cutscene);
            Assert.Greater(decision, host);
            Assert.AreEqual(-1, NarrativeModalChrome.CanvasRootOrderIndex("BilinmeyenRoot"));
            // Tek modal kuralı: karar ve rapor kök adları engelleyici sayılır.
            Assert.IsTrue(ToastView.IsModalRootName("DecisionEventCard"));
            Assert.IsTrue(ToastView.IsModalRootName("NightReportPanel"));
            Assert.IsFalse(ToastView.IsModalRootName("ToastView"));
        }

        // ------------------------------------------------------------
        // 2) BUG-R10-02: toast dedup / süre / maks 3 satır
        // ------------------------------------------------------------

        [Test]
        public void ToastQueue_DuplicateVisibleMessageIsNotAddedAndTimerResets()
        {
            var queue = new ToastQueue();
            queue.Enqueue("Hired.", ToastKind.Info, 0f);
            queue.Enqueue("Hired.", ToastKind.Success, 2f);
            Assert.AreEqual(1, queue.Count, "aynı metin ikinci kez eklenmez");
            Assert.AreEqual(1, queue.Visible(2.1f).Count);
            Assert.AreEqual(1, queue.Visible(5.4f).Count, "tekrar gelince süre baştan başlar");
            Assert.AreEqual(0, queue.Visible(5.6f).Count, "süre bitince temizlenir");
        }

        [Test]
        public void ToastQueue_DuplicateQueuedMessageIsNotAdded()
        {
            var queue = new ToastQueue();
            queue.Enqueue("one", ToastKind.Info, 0f);
            queue.Enqueue("two", ToastKind.Info, 0f);
            queue.Enqueue("three", ToastKind.Info, 0f);
            queue.Enqueue("four", ToastKind.Info, 0f);
            queue.Enqueue("four", ToastKind.Info, 0.5f);
            Assert.AreEqual(4, queue.Count, "kuyrukta aynı metin çoğalmaz");
            Assert.AreEqual(1, queue.PendingCount);
            List<ToastQueueItem> visible = queue.Visible(ToastQueue.DisplaySeconds + 0.1f);
            Assert.AreEqual(1, visible.Count);
            Assert.AreEqual("four", visible[0].Text);
        }

        [Test]
        public void ToastQueue_DistinctMessagesStayThreeVisibleAndExpire()
        {
            var queue = new ToastQueue();
            queue.Enqueue("Hired.", ToastKind.Info, 0f);
            queue.Enqueue("Trash cleared.", ToastKind.Info, 0f);
            queue.Enqueue("Renovation complete.", ToastKind.Success, 0f);
            queue.Enqueue("Placed Hi-Lo Table (Standard).", ToastKind.Success, 0f);
            Assert.AreEqual(ToastQueue.MaxVisible, queue.Visible(0.1f).Count, "en fazla 3 satır görünür");
            Assert.AreEqual(1, queue.PendingCount);
            Assert.AreEqual(1, queue.Visible(ToastQueue.DisplaySeconds + 0.1f).Count,
                "ilk üçü düşünce bekleyen dördüncü ekrana gelir");
            Assert.AreEqual(0, queue.Visible(ToastQueue.DisplaySeconds * 2f + 0.2f).Count,
                "tüm mesajlar süre bitince temizlenir");
        }

        [Test]
        public void ToastView_HidesCompletelyWhileModalOpen()
        {
            Assert.IsTrue(ToastView.ShouldShowToastPanel(true, false));
            Assert.IsFalse(ToastView.ShouldShowToastPanel(true, true), "modal açıkken toast gizli");
            Assert.IsFalse(ToastView.ShouldShowToastPanel(false, false));
            Assert.IsFalse(ToastView.ShouldShowToastPanel(false, true));
        }

        // ------------------------------------------------------------
        // 3) BUG-R10-07: öğretici gövdesi + mekân bağlamı
        // ------------------------------------------------------------

        [Test]
        public void TutorialBody_TmpMaxVisibleLinesIsNeverZero()
        {
            // TMP'de 0 "hiç satır gösterme" demektir; gövde bu yüzden tamamen
            // kayboluyordu. Sabit pozitif olmalı ve metinler 1-3 satıra sığmalı.
            Assert.Greater(TutorialController.BodyMaxVisibleLines, 0);
            Assert.AreEqual(18f, HudLayout.TutorialVenueBodyFontSize);
            Assert.That(HudLayout.TutorialVenueMaxLines, Is.InRange(2, 3));
        }

        [Test]
        public void TutorialVenue_EveryStepAndPhaseHasMeaningfulBodyOrIsHidden()
        {
            List<NecmiTutorialStep> steps = NecmiDialogueCatalog.CreateDefaultSteps();
            NightPhase[] phases =
            {
                NightPhase.Plan, NightPhase.Open, NightPhase.DecisionEvent, NightPhase.Report
            };
            bool[,] placedDealer = { { false, false }, { true, false }, { true, true } };
            for (int s = 0; s < steps.Count; s++)
            {
                NecmiTutorialStep step = steps[s];
                for (int p = 0; p < phases.Length; p++)
                {
                    for (int c = 0; c < 3; c++)
                    {
                        string raw = TutorialController.ResolveVenueHintBody(step.Id, phases[p],
                            placedDealer[c, 0], placedDealer[c, 1], step.TextEn);
                        Assert.IsFalse(string.IsNullOrWhiteSpace(raw),
                            "mekân gövdesi boş olamaz: " + step.Id + "/" + phases[p]);
                        string body = TutorialController.FitVenueBody(raw);
                        Assert.IsFalse(string.IsNullOrWhiteSpace(body));
                        Assert.LessOrEqual(body.Length,
                            HudLayout.TutorialVenueCharsPerLine * HudLayout.TutorialVenueMaxLines);
                        Assert.That(HudLayout.TutorialVenueLineCount(body), Is.InRange(1, 3));

                        string b2, h2;
                        bool compact;
                        TutorialController.ResolveBubbleText(SceneNames.Venue, step, phases[p],
                            out b2, out h2, out compact);
                        Assert.IsTrue(compact);
                        Assert.IsFalse(string.IsNullOrWhiteSpace(b2),
                            "ResolveBubbleText mekân gövdesi boş: " + step.Id + "/" + phases[p]);
                        Assert.IsTrue(string.IsNullOrWhiteSpace(h2), "mekân kompakt kartta ipucu ayrı satır tutmaz");
                    }
                }
            }
        }

        [Test]
        public void TutorialVenue_PlanAndNightTextsAreContextualAndFitCard()
        {
            string place = TutorialController.FitVenueBody(
                TutorialController.ResolveVenueHintBody("get_venue", NightPhase.Plan, false, false, "x"));
            string assign = TutorialController.FitVenueBody(
                TutorialController.ResolveVenueHintBody("table_and_dealer", NightPhase.Plan, true, false, "x"));
            string ready = TutorialController.FitVenueBody(
                TutorialController.ResolveVenueHintBody("table_and_dealer", NightPhase.Plan, true, true, "x"));
            string night = TutorialController.FitVenueBody(
                TutorialController.ResolveVenueHintBody("open_night", NightPhase.Open, true, true, "x"));
            StringAssert.Contains("table", place.ToLowerInvariant());
            StringAssert.Contains("dealer", assign.ToLowerInvariant());
            StringAssert.Contains("OPEN NIGHT", ready);
            Assert.IsTrue(night.ToLowerInvariant().Contains("night")
                || night.ToLowerInvariant().Contains("table"));
            string[] bodies = { place, assign, ready, night };
            for (int i = 0; i < bodies.Length; i++)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(bodies[i]));
                int lines = HudLayout.TutorialVenueLineCount(bodies[i]);
                Assert.That(lines, Is.InRange(1, 3), "gövde 1-3 satır: " + bodies[i]);
                float h = HudLayout.TutorialVenueBubbleHeightFor(bodies[i]);
                Assert.That(h, Is.InRange(HudLayout.TutorialVenueBubbleMinHeight,
                    HudLayout.TutorialVenueBubbleMaxHeight));
                Assert.GreaterOrEqual(h, 48f + lines * HudLayout.TutorialVenueLineHeight - 0.01f,
                    "kart yüksekliği metni kırpmamalı");
                Rect rect = HudLayout.TutorialVenueBubbleRectFor(h);
                Assert.LessOrEqual(rect.width, 560f + 0.01f);
                Assert.LessOrEqual(rect.height, 130f + 0.01f);
                Assert.IsTrue(HudLayout.IsOnScreen(rect, 16f));
            }
            // Metin yoksa kart hiç gösterilmez.
            Assert.IsFalse(TutorialController.ShouldShowBubble(true, true, false, false, true, false, false));
        }

        // ------------------------------------------------------------
        // 4) Toast / öğretici / paneller çakışmaz; toast etkileşimi engellemez
        // ------------------------------------------------------------

        [Test]
        public void ToastRects_NeverOverlapTutorialBubblePanelsOrHeaders()
        {
            Rect[] toasts =
            {
                HudLayout.ToastRect(HudLayout.ToastPlacement.TopRight),
                HudLayout.ToastRect(HudLayout.ToastPlacement.LeftColumn),
                HudLayout.ToastRect(HudLayout.ToastPlacement.CityMap)
            };
            Rect[] bubbles =
            {
                HudLayout.TutorialBubbleDefaultRect(),
                HudLayout.TutorialVenueBubbleRectFor(HudLayout.TutorialVenueBubbleMinHeight),
                HudLayout.TutorialVenueBubbleRectFor(HudLayout.TutorialVenueBubbleMaxHeight)
            };
            for (int t = 0; t < toasts.Length; t++)
            {
                Assert.IsTrue(HudLayout.IsOnScreen(toasts[t], 16f), "toast ekranda #" + t);
                for (int b = 0; b < bubbles.Length; b++)
                {
                    Assert.IsFalse(HudLayout.Overlaps(toasts[t], bubbles[b]),
                        "toast x öğretici balonu #" + t + "/" + b);
                }
                Assert.IsFalse(HudLayout.Overlaps(toasts[t], HudLayout.CapsuleGroupRect()));
                Assert.IsFalse(HudLayout.Overlaps(toasts[t], HudLayout.ObjectivesCardRect()));
                Assert.IsFalse(HudLayout.Overlaps(toasts[t], HudLayout.ToolbarRect()));
                Assert.IsFalse(HudLayout.Overlaps(toasts[t], HudLayout.SpeedBarRect()));
            }
            // Venue sol sütun toast: PLAN, EVENT LOG, yan düğmeler ve aksiyon çubuğuyla çakışmaz.
            Rect left = HudLayout.ToastRect(HudLayout.ToastPlacement.LeftColumn);
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.PlanPanelRect()));
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.EventLogCardRect(5)));
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.BuildActionBarRect()));
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.SideChromeButtonRect(0)));
            Assert.IsFalse(HudLayout.Overlaps(left, HudLayout.SideChromeButtonRect(1)));
            Assert.Less(left.yMin + left.height, bubbles[1].yMin, "toast balonun üstünde kalır");
            // Üst sağ toast: City Rank rozeti ve HUD kapsülüyle çakışmaz.
            Rect topRight = HudLayout.ToastRect(HudLayout.ToastPlacement.TopRight);
            Assert.IsFalse(HudLayout.Overlaps(topRight, HudLayout.CityRankBadgeRect()));
            Assert.IsFalse(HudLayout.Overlaps(topRight, HudLayout.LicensedBadgeRect()));
            // Single (yerleştirme) toast en yüksek haliyle de balona/çubuğa değmez.
            float singleHeight = HudLayout.SingleToastHeight(new string('x', 300));
            Rect single = HudLayout.TopLeftRect(left.x, left.y, left.width, singleHeight);
            Assert.IsFalse(HudLayout.Overlaps(single, bubbles[2]));
            Assert.IsFalse(HudLayout.Overlaps(single, HudLayout.PlanPanelRect()));
            Assert.IsTrue(HudLayout.IsOnScreen(single, 16f));
        }
    }
}
