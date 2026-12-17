using System;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.Tests.RP3
{
    /// <summary>
    /// FIX-27 (BUG-R12-01): gece sonu karar kartı ↔ rapor yarışı.
    /// Süreç genelindeki tek koordinatör (Canvas/parent bağımsız), senkron
    /// kuyruk kaydı, kuyruğa giren modalın kökünün pasifleştirilmesi ve rapor
    /// açıldıktan sonra (gecikmeli) gelen karar isteğinin kuyrukta kalması
    /// deterministik olarak doğrulanır.
    /// </summary>
    [TestFixture]
    public class Fix27GlobalModalQueueTests
    {
        private sealed class FakeModal
        {
            public readonly string Name;
            private readonly NarrativeModalCoordinator _coordinator;
            private readonly int[] _frontCounter;
            public bool Visible;
            public bool Showing;
            public bool RootActive;
            public int ShowCalls;
            public int DeactivatedByCoordinator;
            public int BringToFrontCalls;
            public int ZOrder;

            public FakeModal(NarrativeModalCoordinator coordinator, string name, int[] frontCounter = null)
            {
                _coordinator = coordinator;
                _frontCounter = frontCounter;
                Name = name;
                _coordinator.RegisterModal(this, ForceDeactivate, delegate
                {
                    BringToFrontCalls++;
                    if (_frontCounter != null)
                    {
                        _frontCounter[0] = _frontCounter[0] + 1;
                        ZOrder = _frontCounter[0];
                    }
                }, null);
            }

            public bool Request(string key, Func<bool> isBlocked = null)
            {
                if (Showing)
                {
                    // Gerçek paneldeki IsShowing yolu: istek kuyruğa girer.
                    Enqueue(key, isBlocked);
                    return false;
                }
                Showing = true;
                bool requested = _coordinator.RequestShow(this, key, isBlocked, delegate
                {
                    ShowCalls++;
                    Visible = true;
                    RootActive = true;
                    Showing = true;
                    return true;
                });
                if (!requested && !_coordinator.IsActive(this))
                {
                    Visible = false;
                    RootActive = false;
                    Showing = false;
                }
                return requested;
            }

            public void Enqueue(string key, Func<bool> isBlocked = null)
            {
                _coordinator.Enqueue(this, key, isBlocked, delegate
                {
                    ShowCalls++;
                    Visible = true;
                    RootActive = true;
                    Showing = true;
                    return true;
                });
            }

            public void Close()
            {
                Visible = false;
                RootActive = false;
                Showing = false;
                if (_coordinator.IsActive(this)) _coordinator.Release(this);
                else _coordinator.Pump();
            }

            /// <summary>Test kurgusu: koordinatörden habersiz açık kalmış kök.</summary>
            public void ForceRogueActive()
            {
                Visible = true;
                RootActive = true;
                Showing = true;
            }

            private void ForceDeactivate()
            {
                DeactivatedByCoordinator++;
                Visible = false;
                RootActive = false;
                Showing = false;
            }
        }

        [SetUp]
        public void SetUp()
        {
            NarrativeModalCoordinator.ResetShared();
        }

        [TearDown]
        public void TearDown()
        {
            NarrativeModalCoordinator.ResetShared();
        }

        [Test]
        public void SharedCoordinator_IsProcessWideAcrossCanvasScopes_AndQueuesDifferentScopes()
        {
            // Farklı Canvas/parent kapsamları aynı süreç-geneli koordinatörü
            // kullanır; biri diğerini görmeden ikinci modal açılamaz.
            NarrativeModalCoordinator fromScopeA = NarrativeModalChrome.GetCoordinator(null);
            NarrativeModalCoordinator fromScopeB = NarrativeModalChrome.GetCoordinator(null);
            Assert.AreSame(NarrativeModalCoordinator.Shared, fromScopeA);
            Assert.AreSame(fromScopeA, fromScopeB);

            var counter = new int[1];
            var decisionOnCanvasA = new FakeModal(fromScopeA, NarrativeModalChrome.DecisionRootName, counter);
            var reportOnCanvasB = new FakeModal(fromScopeB, NarrativeModalChrome.ReportRootName, counter);

            Assert.IsTrue(decisionOnCanvasA.Request("decision_table_fight"));
            Assert.IsFalse(reportOnCanvasB.Request("venue_night_report"),
                "farklı Canvas/parent'taki rapor karar kartı açıkken hemen açılamaz");
            Assert.IsTrue(decisionOnCanvasA.RootActive);
            Assert.IsFalse(reportOnCanvasB.RootActive, "kuyruktaki rapor pasif kalmalı");
            Assert.AreEqual(1, fromScopeA.PendingCountFor(reportOnCanvasB));
            Assert.AreEqual(0, reportOnCanvasB.ShowCalls);

            decisionOnCanvasA.Close();
            Assert.IsTrue(reportOnCanvasB.Visible, "karar kapanınca rapor aynı çağrıda açılmalı");
            Assert.IsTrue(reportOnCanvasB.RootActive);
            Assert.IsFalse(decisionOnCanvasA.RootActive);
            Assert.IsTrue(reportOnCanvasB.ZOrder > decisionOnCanvasA.ZOrder,
                "açık modal en öne alınmalı");
        }

        [Test]
        public void SameFrame_ReportThenDecision_ReportOnlyVisible_DecisionQueuedInactive()
        {
            NarrativeModalCoordinator coordinator = NarrativeModalCoordinator.Shared;
            var counter = new int[1];
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName, counter);
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName, counter);

            Assert.IsTrue(report.Request("venue_night_report"));
            Assert.IsFalse(decision.Request("decision_table_fight"));

            Assert.IsTrue(report.Visible);
            Assert.IsTrue(report.RootActive);
            Assert.IsFalse(decision.Visible, "rapor açıkken karar kartı görünür olamaz");
            Assert.IsFalse(decision.RootActive, "rapor açıkken karar kökü inactive olmalı");
            Assert.IsFalse(decision.Showing);
            Assert.IsFalse(coordinator.IsActive(decision));
            Assert.IsTrue(coordinator.IsActive(report));
            Assert.AreEqual(1, coordinator.PendingCountFor(decision));
            Assert.AreEqual(0, decision.ShowCalls);

            coordinator.Pump();
            Assert.IsFalse(decision.RootActive, "pompa rapor açıkken kararı etkinleştirmez");
            Assert.IsTrue(report.RootActive);

            report.Close();
            Assert.IsTrue(decision.Visible, "rapor kapanınca karar aynı çağrıda açılmalı");
            Assert.IsTrue(decision.RootActive);
            Assert.IsFalse(report.RootActive);
            Assert.AreEqual(1, decision.ShowCalls);
            Assert.IsTrue(decision.ZOrder > report.ZOrder, "karar açılınca en öne alınmalı");
        }

        [Test]
        public void SameFrame_DecisionThenReport_DecisionOnlyVisible_ReportQueuedInactive()
        {
            NarrativeModalCoordinator coordinator = NarrativeModalCoordinator.Shared;
            var counter = new int[1];
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName, counter);
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName, counter);

            // Aynı kare: OnNightEnded kararı üretir, hemen ardından NightFinished raporu.
            Assert.IsTrue(decision.Request("decision_table_fight"));
            Assert.IsFalse(report.Request("venue_night_report"));

            Assert.IsTrue(decision.Visible);
            Assert.IsTrue(decision.RootActive);
            Assert.IsFalse(report.Visible, "karar açıkken rapor görünür olamaz");
            Assert.IsFalse(report.RootActive, "karar açıkken rapor kökü inactive olmalı");
            Assert.IsFalse(report.Showing);
            Assert.AreEqual(1, coordinator.PendingCountFor(report));
            Assert.AreEqual(0, report.ShowCalls);

            // Seçim/outcome hâlâ kartta: rapor açılmaz.
            coordinator.Pump();
            Assert.IsFalse(report.RootActive);
            Assert.AreEqual(1, coordinator.PendingCountFor(report));

            // Karar kapanır: rapor aynı çağrıda (aynı karede) açılır.
            decision.Close();
            Assert.IsTrue(report.Visible);
            Assert.IsTrue(report.RootActive);
            Assert.IsFalse(decision.RootActive);
            Assert.AreEqual(1, report.ShowCalls);
            Assert.AreEqual(1, decision.ShowCalls);
            Assert.IsTrue(report.ZOrder > decision.ZOrder);
        }

        [Test]
        public void DelayedDecisionShow_WhileReportOpen_StaysQueuedInactive_ThenOpensOnClose()
        {
            NarrativeModalCoordinator coordinator = NarrativeModalCoordinator.Shared;
            var counter = new int[1];
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName, counter);
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName, counter);

            Assert.IsTrue(report.Request("venue_night_report"));
            // 1-2 kare gecikmeli karar isteği: rapor açıkken gelir.
            coordinator.Pump();
            coordinator.Pump();
            Assert.IsFalse(decision.Request("decision_table_fight"));

            Assert.IsTrue(report.RootActive);
            Assert.IsFalse(decision.Visible);
            Assert.IsFalse(decision.RootActive, "gecikmeli karar rapor açıkken inactive kalmalı");
            Assert.IsFalse(coordinator.IsActive(decision));
            Assert.AreEqual(1, coordinator.PendingCountFor(decision));
            Assert.AreEqual(0, decision.ShowCalls);
            Assert.IsTrue(decision.ZOrder < report.ZOrder, "karar raporun üstüne çıkamaz");

            coordinator.Pump();
            coordinator.Pump();
            Assert.IsFalse(decision.RootActive);

            report.Close();
            Assert.IsTrue(decision.Visible, "rapor kapanınca kuyruktaki karar aynı çağrıda açılmalı");
            Assert.IsTrue(decision.RootActive);
            Assert.AreEqual(1, decision.ShowCalls);
            Assert.IsFalse(report.RootActive);
            Assert.IsTrue(decision.ZOrder > report.ZOrder);
        }

        [Test]
        public void EventManagerNightEnd_Run1Scenario_TableFightDecisionWinsBeforeReport()
        {
            NarrativeModalCoordinator coordinator = NarrativeModalCoordinator.Shared;
            var counter = new int[1];
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName, counter);
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName, counter);

            // EventManager.OnNightEnded -> DecisionRequested("decision_table_fight")
            Assert.IsTrue(decision.Request("decision_table_fight"));
            // NightController.OnFlowNightCompleted -> NightFinished -> report.Show
            Assert.IsFalse(report.Request("venue_night_report"));
            // Aynı karede ikinci rapor isteği çift kayıt/açma yaratmaz.
            Assert.IsFalse(report.Request("venue_night_report"));

            Assert.IsTrue(decision.Visible);
            Assert.IsFalse(report.RootActive, "run-1: rapor karar açıkken etkin olmamalı");
            Assert.AreEqual(1, coordinator.PendingCountFor(report));

            coordinator.Pump();
            Assert.IsFalse(report.RootActive);
            Assert.AreEqual(1, decision.ShowCalls);
            Assert.AreEqual(0, report.ShowCalls);

            decision.Close();
            Assert.IsTrue(report.Visible, "seçim sonrası rapor aynı karede açılmalı");
            Assert.AreEqual(1, report.ShowCalls, "rapor yalnız bir kez açılmalı");
            Assert.IsTrue(report.ZOrder > decision.ZOrder);
            Assert.IsFalse(decision.RootActive);
        }

        [Test]
        public void QueuedRequest_DeactivatesOwnRootSynchronously_AndRogueModalIsClosed()
        {
            NarrativeModalCoordinator coordinator = NarrativeModalCoordinator.Shared;
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);

            Assert.IsTrue(report.Request("venue_night_report"));
            // Karar kökü kazara etkin kalmış olsa bile kuyruğa girince senkron kapanır.
            decision.ForceRogueActive();
            Assert.IsFalse(decision.Request("decision_table_fight"));
            Assert.IsFalse(decision.RootActive);
            Assert.IsFalse(decision.Visible);
            Assert.IsTrue(decision.DeactivatedByCoordinator > 0);

            // Koordinatörden habersiz yeniden etkinleşen başka modal kökü de
            // açık rapor öne alınırken kapatılır ve raporun üstünde kalmaz.
            decision.ForceRogueActive();
            coordinator.DeactivateOtherRoots(report);
            Assert.IsFalse(decision.RootActive, "rapor açıkken karar kökü etkin kalamaz");
            Assert.IsTrue(report.RootActive);
        }

        [Test]
        public void NightEnd_DuplicateReportRequests_CoalesceToOneOpen_PerNight()
        {
            NarrativeModalCoordinator coordinator = NarrativeModalCoordinator.Shared;
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);

            Assert.IsTrue(decision.Request("decision_table_fight"));
            Assert.IsFalse(report.Request("venue_night_report"));
            Assert.IsFalse(report.Request("venue_night_report"));
            Assert.AreEqual(1, coordinator.PendingCountFor(report), "aynı rapor anahtarı tekilleşmeli");

            decision.Close();
            Assert.IsTrue(report.Visible);
            Assert.AreEqual(1, report.ShowCalls);

            // Rapor kapanıp pompa birkaç kare daha çalışsa da ikinci açma yoktur.
            report.Close();
            coordinator.Pump();
            coordinator.Pump();
            Assert.AreEqual(1, report.ShowCalls);
            Assert.IsFalse(report.RootActive);
            Assert.IsFalse(coordinator.HasActiveModal);
        }

        [Test]
        public void ResetShared_ClearsActiveAndPendingState_BetweenScenesOrTests()
        {
            NarrativeModalCoordinator coordinator = NarrativeModalCoordinator.Shared;
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);
            Assert.IsTrue(decision.Request("decision_table_fight"));
            Assert.IsFalse(report.Request("venue_night_report"));
            Assert.IsTrue(coordinator.HasActiveModal);
            Assert.AreEqual(1, coordinator.PendingCount);

            NarrativeModalCoordinator.ResetShared();
            Assert.IsFalse(NarrativeModalCoordinator.Shared.HasActiveModal);
            Assert.AreEqual(0, NarrativeModalCoordinator.Shared.PendingCount);
            Assert.IsFalse(NarrativeModalCoordinator.Shared.IsActive(decision));
        }

        // QA r18: Street girisinde dusuk kasa (< $100) Necmi telefonu acikken
        // ShowStreet raporu kuyruga girer; telefon kapaninca pompa raporu acar.
        [Test]
        public void ExternalPhoneModal_QueuesStreetReport_AndPumpOpensItWhenPhoneCloses()
        {
            NarrativeModalCoordinator coordinator = NarrativeModalCoordinator.Shared;
            var scope = new GameObject("QA18PhoneScope");
            var phone = new GameObject("PhoneCallPanel", typeof(RectTransform), typeof(Image));
            phone.transform.SetParent(scope.transform, false);
            phone.GetComponent<Image>().color = Color.white;
            var report = new GameObject(NarrativeModalChrome.ReportRootName);
            report.transform.SetParent(scope.transform, false);
            report.SetActive(false);
            var reportOwner = new object();
            try
            {
                bool phoneOpen = true;
                Func<bool> blockedByPhone = delegate
                {
                    return phoneOpen
                        && NarrativeModalChrome.IsAnyBlockingModalOpen(scope.transform, report);
                };
                int showCalls = 0;
                bool requested = coordinator.RequestShow(reportOwner, "street_night_report",
                    blockedByPhone, delegate
                    {
                        showCalls++;
                        report.SetActive(true);
                        return true;
                    });
                Assert.IsFalse(requested, "telefon acikken rapor hemen acilmamali");
                Assert.AreEqual(1, coordinator.PendingCountFor(reportOwner));
                Assert.AreEqual(0, showCalls);
                Assert.IsFalse(report.activeSelf, "kuyruktaki rapor koku pasif kalmali");

                // Telefon kapanir (CloseButton -> Close) ve ayni karede pompa calisir.
                phoneOpen = false;
                phone.SetActive(false);
                Assert.IsTrue(coordinator.Pump(), "telefon kapaninca rapor acilmali");
                Assert.AreEqual(1, showCalls);
                Assert.IsTrue(report.activeSelf);
                Assert.IsTrue(coordinator.IsActive(reportOwner));
                Assert.AreEqual(0, coordinator.PendingCountFor(reportOwner));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(scope);
                NarrativeModalCoordinator.ResetShared();
            }
        }

        // QA r18: acik TablePanel (mini masa) raporu engeller; MiniTableRoot
        // pasifken (masa kapali) engellemez ve bekleyen rapor acilir.
        [Test]
        public void ActiveTableModal_BlocksReport_InactiveTableRootDoesNot()
        {
            NarrativeModalCoordinator coordinator = NarrativeModalCoordinator.Shared;
            var scope = new GameObject("QA18TableScope");
            var tableRoot = new GameObject("MiniTableRoot", typeof(RectTransform));
            tableRoot.transform.SetParent(scope.transform, false);
            var tablePanel = new GameObject("TablePanel", typeof(RectTransform), typeof(Image));
            tablePanel.transform.SetParent(tableRoot.transform, false);
            tablePanel.GetComponent<Image>().color = Color.white;
            var report = new GameObject(NarrativeModalChrome.ReportRootName);
            report.transform.SetParent(scope.transform, false);
            report.SetActive(false);
            var reportOwner = new object();
            try
            {
                Func<bool> blockedByTable = delegate
                {
                    return NarrativeModalChrome.IsAnyBlockingModalOpen(scope.transform, report);
                };
                int showCalls = 0;
                bool requested = coordinator.RequestShow(reportOwner, "street_night_report",
                    blockedByTable, delegate
                    {
                        showCalls++;
                        report.SetActive(true);
                        return true;
                    });
                Assert.IsFalse(requested, "acik masa modali raporu kuyruga almali");
                Assert.AreEqual(1, coordinator.PendingCountFor(reportOwner));
                Assert.IsFalse(report.activeSelf);

                // Masa kapanir (StreetPlayPanel.OnCloseTableClicked / OnEndNightClicked Hide).
                tableRoot.SetActive(false);
                Assert.IsTrue(coordinator.Pump(), "masa kapaninca rapor acilmali");
                Assert.AreEqual(1, showCalls);
                Assert.IsTrue(report.activeSelf);
                Assert.IsTrue(coordinator.IsActive(reportOwner));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(scope);
                NarrativeModalCoordinator.ResetShared();
            }
        }
    }
}
