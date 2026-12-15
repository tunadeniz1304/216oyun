using System;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.RP3
{
    /// <summary>
    /// FIX-24 (BUG-R11-01): gece sonu karar kartı ↔ rapor yarışı.
    /// Gerçek panellerin sahiplik/görünürlük sözleşmesini (Show → koordinatör,
    /// Hide → Release aynı çağrıda) birebir taklit eden saf sahiplerle her iki
    /// çağrı sırası ve aynı kare çağrıları doğrulanır.
    /// </summary>
    [TestFixture]
    public class Fix24DecisionReportRaceTests
    {
        private sealed class FakeModal
        {
            public readonly string Name;
            private readonly NarrativeModalCoordinator _coordinator;
            public bool Visible;
            public bool Showing;
            public int ShowCalls;

            public FakeModal(NarrativeModalCoordinator coordinator, string name)
            {
                _coordinator = coordinator;
                Name = name;
            }

            public bool Request(string key, Func<bool> isBlocked = null)
            {
                if (Showing) return false;
                Showing = true;
                bool requested = _coordinator.RequestShow(this, key, isBlocked, delegate
                {
                    ShowCalls++;
                    Visible = true;
                    return true;
                });
                if (!requested && !_coordinator.IsActive(this))
                {
                    // kuyruğa alındı: panel inactive kalır
                    Showing = false;
                }
                return requested;
            }

            public void Enqueue(string key, Func<bool> isBlocked = null)
            {
                _coordinator.Enqueue(this, key, isBlocked, delegate
                {
                    ShowCalls++;
                    Showing = true;
                    Visible = true;
                    return true;
                });
            }

            public void Close()
            {
                Visible = false;
                Showing = false;
                if (_coordinator.IsActive(this)) _coordinator.Release(this);
                else _coordinator.Pump();
            }
        }

        [Test]
        public void NightEnd_DecisionThenReport_OnlyDecisionVisible_ReportQueued()
        {
            var coordinator = new NarrativeModalCoordinator();
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);

            // Aynı kare: OnNightEnded kararı üretir, hemen ardından NightFinished raporu.
            Assert.IsTrue(decision.Request("decision_table_fight"));
            Assert.IsFalse(report.Request(null));

            // Aynı anda yalnız bir modal görünür: rapor inactive/kuyrukta.
            Assert.IsTrue(decision.Visible, "karar kartı açık olmalı");
            Assert.IsFalse(report.Visible, "rapor karar açıkken görünür olamaz");
            Assert.IsFalse(coordinator.IsActive(report));
            Assert.AreEqual(1, coordinator.PendingCountFor(report));
            Assert.AreEqual(1, decision.ShowCalls);
            Assert.AreEqual(0, report.ShowCalls);

            // Karar seçildi ama outcome hâlâ kartta: rapor yine görünmez.
            coordinator.Pump();
            Assert.IsFalse(report.Visible, "seçim sonrası outcome kapanmadan rapor açılmamalı");
            Assert.AreEqual(1, coordinator.PendingCountFor(report));

            // Karar kartı kapanır: rapor store'da AYNI çağrıda açılır.
            decision.Close();
            Assert.IsTrue(report.Visible, "karar kapanınca rapor aynı karede açılmalı");
            Assert.IsFalse(decision.Visible);
            Assert.IsTrue(coordinator.IsActive(report));
            Assert.AreEqual(0, coordinator.PendingCountFor(report));
            Assert.AreEqual(1, report.ShowCalls);
            Assert.AreEqual(1, decision.ShowCalls, "karar ikinci kez açılmamalı");
        }

        [Test]
        public void NightEnd_ReportThenDecision_ReportStaysOnlyVisible_DecisionQueuedInactive()
        {
            var coordinator = new NarrativeModalCoordinator();
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);

            // Ters sıra: aynı karede önce rapor, sonra karar isteği.
            Assert.IsTrue(report.Request(null));
            Assert.IsFalse(decision.Request("decision_table_fight"));

            Assert.IsTrue(report.Visible);
            Assert.IsFalse(decision.Visible, "rapor açıkken karar inactive/kuyrukta olmalı");
            Assert.IsFalse(decision.Showing);
            Assert.AreEqual(1, coordinator.PendingCountFor(decision));
            Assert.AreEqual(0, decision.ShowCalls);

            // Rapor açıkken pompa tetiklenmesi kararı raporun üstüne çıkarmaz.
            coordinator.Pump();
            Assert.IsFalse(decision.Visible);
            Assert.IsTrue(coordinator.IsActive(report));

            // Rapor kapanınca karar aynı çağrıda açılır.
            report.Close();
            Assert.IsTrue(decision.Visible, "rapor kapanınca karar aynı karede açılmalı");
            Assert.IsFalse(report.Visible);
            Assert.IsTrue(coordinator.IsActive(decision));
            Assert.AreEqual(0, coordinator.PendingCountFor(decision));
            Assert.AreEqual(1, decision.ShowCalls);
        }

        [Test]
        public void SameFrame_ConcurrentCalls_ExactlyOneModalVisible()
        {
            var coordinator = new NarrativeModalCoordinator();
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);

            // Aynı karede iki istek de dursa tek sahip vardır.
            decision.Request("decision_a");
            report.Request(null);
            decision.Enqueue("decision_b");
            coordinator.Pump();

            Assert.IsTrue(decision.Visible);
            Assert.IsFalse(report.Visible);
            Assert.AreEqual(0, decision.ShowCalls - 1, "ilk karar dışında ikinci kart açılmamalı");
            Assert.AreEqual(1, coordinator.PendingCountFor(report));
            Assert.AreEqual(1, coordinator.PendingCountFor(decision));

            // İlk kart kapanınca FIFO: ikinci karar değil, önce kuyruğa giren rapor açılır.
            decision.Close();
            Assert.IsTrue(report.Visible, "kuyruk FIFO: rapor ikinci karardan önce açılmalı");
            Assert.IsFalse(decision.Visible);
            Assert.AreEqual(1, coordinator.PendingCountFor(decision));

            // Rapor kapanınca ikinci karar açılır.
            report.Close();
            Assert.IsTrue(decision.Visible);
            Assert.IsFalse(report.Visible);
            Assert.AreEqual(2, decision.ShowCalls);
        }

        [Test]
        public void QueuedDecision_DeduplicatesSameId_AndDoesNotShowWithoutSelection()
        {
            var coordinator = new NarrativeModalCoordinator();
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);

            // Karar açıkken aynı ID iki kez gelirse tek kayıt.
            decision.Request("decision_a");
            decision.Enqueue("decision_same");
            decision.Enqueue("decision_same");
            Assert.AreEqual(1, coordinator.PendingCountFor(decision));

            // Rapor aynı karede gelir; seçim yapılmadan hiçbir şekilde görünmez.
            report.Request(null);
            coordinator.Pump();
            Assert.IsFalse(report.Visible, "seçim yapmadan rapor görünmemeli");
            Assert.IsTrue(decision.Visible);

            // Karar kapatılınca ilk kuyruktaki karar (same) açılır, rapor hâlâ bekler.
            decision.Close();
            Assert.IsTrue(decision.Visible);
            Assert.IsFalse(report.Visible);
            Assert.AreEqual(1, coordinator.PendingCountFor(report));

            // İkinci karar da kapanınca rapor açılır.
            decision.Close();
            Assert.IsTrue(report.Visible);
            Assert.IsFalse(decision.Visible);
        }

        [Test]
        public void ExternalBlockingModal_KeepsReportPending_UntilBlockerCloses()
        {
            var coordinator = new NarrativeModalCoordinator();
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);
            bool newspaperOpen = true;

            report.Request(null, delegate { return newspaperOpen; });
            Assert.IsFalse(report.Visible);
            Assert.AreEqual(1, coordinator.PendingCountFor(report));

            // Başka modal açıkken pompa raporu açmaz.
            coordinator.Pump();
            Assert.IsFalse(report.Visible);

            // Blocker kapanınca aynı karede açılır.
            newspaperOpen = false;
            Assert.IsTrue(coordinator.Pump());
            Assert.IsTrue(report.Visible);
            Assert.AreEqual(0, coordinator.PendingCountFor(report));
        }

        [Test]
        public void Release_ReentrantCallsAreSafe_AndOwnerCannotStealActiveSlot()
        {
            var coordinator = new NarrativeModalCoordinator();
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);

            report.Request(null);
            // Rapor sahibiyken karar isteği sahipliği çalamaz.
            Assert.IsFalse(coordinator.IsActive(decision));
            decision.Enqueue("decision_x");
            Assert.IsFalse(coordinator.IsActive(decision));

            // Yanlış sahibin Release çağrısı aktif raporu kapatmaz.
            Assert.IsFalse(coordinator.Release(decision));
            Assert.IsTrue(report.Visible);

            // Rapor kapanınca karar açılır; tekrar Release ikinci kez açmaz.
            Assert.IsTrue(coordinator.Release(report));
            Assert.IsTrue(decision.Visible);
            Assert.IsFalse(coordinator.Release(report));
            Assert.AreEqual(1, decision.ShowCalls);
        }

        [Test]
        public void ReportOpen_DecisionNeverDrawsAbove_DueToCanonicalCanvasOrderAndOwnership()
        {
            // Kanonik Canvas sırasında karar kartı raporun ÜSTÜNDEDİR; bu yüzden
            // rapor açıkken kararın aktif olmaması koordinatörün garantisidir.
            int reportIndex = NarrativeModalChrome.CanvasRootOrderIndex(NarrativeModalChrome.ReportRootName);
            int decisionIndex = NarrativeModalChrome.CanvasRootOrderIndex(NarrativeModalChrome.DecisionRootName);
            Assert.GreaterOrEqual(reportIndex, 0);
            Assert.Greater(decisionIndex, reportIndex);

            var coordinator = new NarrativeModalCoordinator();
            var report = new FakeModal(coordinator, NarrativeModalChrome.ReportRootName);
            var decision = new FakeModal(coordinator, NarrativeModalChrome.DecisionRootName);

            report.Request(null);
            Assert.IsTrue(coordinator.IsActive(report));
            Assert.IsFalse(decision.Visible);
            decision.Request("decision_over_report");
            Assert.IsFalse(decision.Visible, "rapor açıkken karar inactive kalmalı (üstte çizilemez)");
            Assert.IsFalse(coordinator.IsActive(decision));
            Assert.IsTrue(coordinator.IsActive(report));
        }
    }
}
