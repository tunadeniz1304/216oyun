using System;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.RP3
{
    /// <summary>
    /// FIX-27b (r13 tanılama): Gece sonu rapor ↔ gecikmeli karar (1–120 frame)
    /// ve ShowOutcome yolu tek modal değişmezini korur; raporun ilk Show'unda
    /// gecikmeli Awake'in paneli kapatması engellenir; koordinatör dışı modal
    /// açılışında bayat sahiplik temizlenir.
    /// </summary>
    [TestFixture]
    public class Fix27R13ModalRaceVerifyTests
    {
        private sealed class FakeModal
        {
            public readonly string Name;
            private readonly NarrativeModalCoordinator _coordinator;
            public bool Visible;
            public bool RootActive;
            public bool Showing;
            public bool OutcomeShowing;
            public int ShowCalls;
            public int OutcomeCalls;
            public bool AllowOutcome;

            public FakeModal(NarrativeModalCoordinator coordinator, string name)
            {
                _coordinator = coordinator;
                Name = name;
                _coordinator.RegisterModal(this, delegate
                {
                    Visible = false;
                    RootActive = false;
                    Showing = false;
                    OutcomeShowing = false;
                }, null, null);
            }

            public bool Request(string key, Func<bool> isBlocked = null)
            {
                if (Showing)
                {
                    _coordinator.Enqueue(this, key, isBlocked, ShowDelegate);
                    return false;
                }
                Showing = true;
                bool requested = _coordinator.RequestShow(this, key, isBlocked, ShowDelegate);
                if (!requested && !_coordinator.IsActive(this))
                {
                    Visible = false;
                    RootActive = false;
                    Showing = false;
                }
                return requested;
            }

            private bool ShowDelegate()
            {
                // Panel kuralı: ShowOutcome yalnız koordinatörde aktif sahipken açılır.
                if (OutcomeShowing)
                {
                    if (!_coordinator.IsActive(this)) return false;
                    OutcomeCalls++;
                }
                else
                {
                    ShowCalls++;
                }
                Visible = true;
                RootActive = true;
                Showing = true;
                return true;
            }

            /// <summary>ShowOutcome yolu: sahiplik değiştirmez, raporu kuyruktan açmaz.</summary>
            public bool TryShowOutcome()
            {
                if (!Showing) return false;
                if (!_coordinator.IsActive(this)) return false;
                OutcomeShowing = true;
                if (OutcomeShowing && !_coordinator.IsActive(this)) return false;
                OutcomeCalls++;
                RootActive = true;
                Visible = true;
                return true;
            }

            public void Close()
            {
                Visible = false;
                RootActive = false;
                Showing = false;
                OutcomeShowing = false;
                if (_coordinator.IsActive(this)) _coordinator.Release(this);
                else _coordinator.Pump();
            }
        }

        [Test]
        public void DelayedDecision_1To120Frames_ReportRemainsOnlyActive_ThenDecisionOpens()
        {
            for (int delay = 1; delay <= 120; delay++)
            {
                var coordinator = new NarrativeModalCoordinator();
                var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);
                var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);

                Assert.IsTrue(report.Request("venue_night_report"), "delay=" + delay);
                bool requested = false;
                for (int frame = 0; frame < delay; frame++)
                {
                    coordinator.Pump();
                    Assert.IsTrue(report.RootActive, "rapor aktif kalmalı delay=" + delay + " frame=" + frame);
                    Assert.IsFalse(decision.RootActive, "karar erken açılmamalı delay=" + delay + " frame=" + frame);
                    if (frame == delay - 1)
                    {
                        requested = decision.Request("decision_table_fight");
                        Assert.IsFalse(requested, "rapor açıkken karar hemen açılmamalı delay=" + delay);
                        Assert.AreEqual(1, coordinator.PendingCountFor(decision), "delay=" + delay);
                    }
                }
                for (int frame = 0; frame < 4; frame++)
                {
                    coordinator.Pump();
                    Assert.IsTrue(report.RootActive, "kuyrukta bekleyen karar raporu kapatmamalı delay=" + delay);
                    Assert.IsFalse(decision.RootActive, "delay=" + delay);
                }
                Assert.AreEqual(0, decision.ShowCalls, "delay=" + delay);
                report.Close();
                Assert.IsTrue(decision.RootActive, "rapor kapanınca karar aynı çağrıda açılmalı delay=" + delay);
                Assert.IsFalse(report.RootActive, "delay=" + delay);
                Assert.AreEqual(1, decision.ShowCalls, "delay=" + delay);
            }
        }

        [Test]
        public void DelayedReport_1To120FramesAfterDecision_DecisionStaysOnlyActive_ThenReportOpens()
        {
            for (int delay = 1; delay <= 120; delay++)
            {
                var coordinator = new NarrativeModalCoordinator();
                var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);
                var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);

                Assert.IsTrue(decision.Request("decision_table_fight"), "delay=" + delay);
                for (int frame = 0; frame < delay; frame++)
                {
                    coordinator.Pump();
                    Assert.IsTrue(decision.RootActive, "delay=" + delay + " frame=" + frame);
                    Assert.IsFalse(report.RootActive, "delay=" + delay + " frame=" + frame);
                    if (frame == delay - 1)
                    {
                        Assert.IsFalse(report.Request("venue_night_report"), "karar açıkken rapor kuyrukta delay=" + delay);
                        Assert.IsFalse(report.RootActive, "rapor pasif kalmalı delay=" + delay);
                    }
                }
                Assert.AreEqual(0, report.ShowCalls, "delay=" + delay);
                decision.Close();
                Assert.IsTrue(report.RootActive, "karar kapanınca rapor aynı çağrıda açılmalı delay=" + delay);
                Assert.IsFalse(decision.RootActive, "delay=" + delay);
                Assert.AreEqual(1, report.ShowCalls, "delay=" + delay);
            }
        }

        [Test]
        public void ShowOutcomePath_NeverOverlaysReport_AndReportOpensAfterOutcomeCloses()
        {
            var coordinator = new NarrativeModalCoordinator();
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);

            Assert.IsTrue(decision.Request("decision_table_fight"));
            Assert.IsFalse(report.Request("venue_night_report"));
            Assert.IsTrue(decision.TryShowOutcome());
            Assert.IsTrue(decision.OutcomeShowing);
            Assert.IsTrue(decision.RootActive);
            Assert.IsFalse(report.RootActive, "outcome açıkken rapor inactive/kuyrukta");
            for (int frame = 0; frame < 10; frame++)
            {
                coordinator.Pump();
                Assert.IsFalse(report.RootActive, "outcome boyunca rapor açılmamalı frame=" + frame);
                Assert.IsTrue(decision.RootActive, "outcome görünür kalmalı frame=" + frame);
            }
            // Outcome CONTINUE: kart kapanınca rapor aynı çağrıda açılır.
            decision.Close();
            Assert.IsTrue(report.RootActive);
            Assert.IsFalse(decision.RootActive);
            Assert.AreEqual(1, report.ShowCalls);

            // Ters yön: rapor açıkken gelen kararın ShowOutcome'u açılmaz.
            var lateDecision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);
            Assert.IsFalse(lateDecision.Request("decision_table_fight"));
            Assert.IsFalse(lateDecision.Showing);
            Assert.IsFalse(lateDecision.TryShowOutcome(), "rapor açıkken outcome açılmamalı");
            Assert.AreEqual(0, lateDecision.OutcomeCalls);
            Assert.IsTrue(report.RootActive);
            Assert.IsFalse(lateDecision.RootActive);
        }

        [Test]
        public void ExternalUncoordinatedModalTakeover_ClearsStaleOwner_BlockedPendingOpensLater()
        {
            var coordinator = new NarrativeModalCoordinator();
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);
            bool externalModalOpen = false;

            Assert.IsTrue(decision.Request("decision_table_fight"));
            Assert.IsFalse(report.Request("venue_night_report", delegate { return externalModalOpen; }));
            Assert.IsTrue(decision.RootActive);

            // Koordinatör dışı modal (ör. gazete) açılırken aktif modal kökünü kapatır.
            externalModalOpen = true;
            Assert.IsTrue(coordinator.DeactivateForExternalModal(decision));
            Assert.IsFalse(decision.RootActive);
            Assert.IsFalse(coordinator.IsActive(decision), "bayat sahiplik temizlenmeli");
            Assert.IsFalse(report.RootActive, "dış modal varken rapor açılmamalı");
            Assert.AreEqual(1, coordinator.PendingCountFor(report));

            coordinator.Pump();
            Assert.IsFalse(report.RootActive, "dış modal varken pompa raporu açmamalı");

            externalModalOpen = false;
            Assert.IsTrue(coordinator.Pump(), "dış modal kapanınca bekleyen rapor açılmalı");
            Assert.IsTrue(report.RootActive);
            Assert.IsFalse(decision.RootActive);
        }

        [Test]
        public void ReportFirstShow_DeferredAwake_DoesNotSelfDeactivate()
        {
            // Sahne yüklenirken istek yoksa pasif başlar.
            Assert.IsTrue(NightReportPanel.ShouldDeactivateOnAwake(false, false));
            // İlk Show çağrısı aktive ederken Awake gecikmeli çalışırsa kapatmamalı.
            Assert.IsFalse(NightReportPanel.ShouldDeactivateOnAwake(true, true));
            Assert.IsFalse(NightReportPanel.ShouldDeactivateOnAwake(false, true));
            Assert.IsFalse(NightReportPanel.ShouldDeactivateOnAwake(true, false));
        }
    }
}
