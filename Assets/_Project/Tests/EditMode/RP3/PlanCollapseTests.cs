using System;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.RP3
{
    /// <summary>
    /// C1 (sahne önde, panel geride): PLAN paneli katlanma kuralları — 0.25 sn
    /// yatay kayma eğrisi, Reduce Motion genlik azalması, gece otomatik daraltma,
    /// Plan/rapor dönüşünde eski hâlin geri gelmesi, oturum tercihi ve yan sekme
    /// OPEN NIGHT readiness kapısı.
    /// </summary>
    [TestFixture]
    public class PlanCollapseTests
    {
        [TestCase(0f)]
        [TestCase(0.03f)]
        [TestCase(0.125f)]
        [TestCase(0.2f)]
        [TestCase(0.25f)]
        [TestCase(0.4f)]
        public void CollapseProgress_StaysInUnitRange_AndEndsAtOne(float elapsed)
        {
            float p = PlanPanelSkin.CollapseProgress(elapsed);
            Assert.GreaterOrEqual(p, 0f);
            Assert.LessOrEqual(p, 1f);
            if (elapsed >= PlanPanelSkin.CollapseSeconds)
            {
                Assert.AreEqual(1f, p, 0.0001f, "0.25 sn sonunda animasyon tamamlanır");
            }
            if (elapsed <= 0f)
            {
                Assert.AreEqual(0f, p, 0.0001f, "başlangıçta açık hâl");
            }
        }

        [Test]
        public void CollapseAnimation_LastsQuarterSecond_AndEasesMonotonically()
        {
            Assert.AreEqual(0.25f, PlanPanelSkin.CollapseSeconds, 0.0001f);
            Assert.AreEqual(0f, PlanPanelSkin.CollapseProgress(0f), 0.0001f);
            Assert.AreEqual(1f, PlanPanelSkin.CollapseProgress(0.25f), 0.0001f);
            Assert.AreEqual(0.5f, PlanPanelSkin.CollapseProgress(0.125f), 0.0001f, "orta noktada yarı yol");
            Assert.AreEqual(0f, PlanPanelSkin.EaseInOutCubic(0f), 0.0001f);
            Assert.AreEqual(1f, PlanPanelSkin.EaseInOutCubic(1f), 0.0001f);

            float previous = 0f;
            for (int i = 1; i <= 20; i++)
            {
                float t = 0.25f * i / 20f;
                float p = PlanPanelSkin.CollapseProgress(t);
                Assert.GreaterOrEqual(p, previous, "ilerleme monoton artar");
                previous = p;
            }
            Assert.AreEqual(1f, previous, 0.0001f);
        }

        [Test]
        public void CollapseOffsets_MovePanelRightAndTabIn_AtFullAmplitude()
        {
            float travel = PlanPanelSkin.CollapseTravelPixels;
            Assert.GreaterOrEqual(travel, BuildCatalogRules.PanelWidth + 16f,
                "panel sağdan tamamen çıkacak kadar kayar");
            Assert.AreEqual(0f, PlanPanelSkin.CollapsePanelOffsetX(0f, travel, false), 0.001f);
            Assert.AreEqual(travel, PlanPanelSkin.CollapsePanelOffsetX(1f, travel, false), 0.001f);
            Assert.AreEqual(travel * 0.5f, PlanPanelSkin.CollapsePanelOffsetX(0.5f, travel, false), 0.001f);

            float tabTravel = PlanPanelSkin.SideTabSlidePixels;
            Assert.Greater(tabTravel, 0f);
            Assert.AreEqual(tabTravel, PlanPanelSkin.CollapseTabOffsetX(0f, tabTravel, false), 0.001f,
                "açıkken sekme sağ dışarıda bekler");
            Assert.AreEqual(0f, PlanPanelSkin.CollapseTabOffsetX(1f, tabTravel, false), 0.001f,
                "daraltılmışken sekme kenara oturur");

            Assert.AreEqual(1f, PlanPanelSkin.CollapsePanelAlpha(0f), 0.001f);
            Assert.AreEqual(0f, PlanPanelSkin.CollapsePanelAlpha(1f), 0.001f);
        }

        [Test]
        public void CollapseOffsets_WithReduceMotion_AmplitudeDropsAtLeastEightyPercent()
        {
            float travel = PlanPanelSkin.CollapseTravelPixels;
            float tabTravel = PlanPanelSkin.SideTabSlidePixels;
            float scale = PlanPanelSkin.CollapseMotionScale(true);
            Assert.LessOrEqual(scale, 0.2f + 0.0001f);
            Assert.AreEqual(1f, PlanPanelSkin.CollapseMotionScale(false), 0.0001f);

            for (int i = 0; i <= 10; i++)
            {
                float p = i / 10f;
                float normalPanel = PlanPanelSkin.CollapsePanelOffsetX(p, travel, false);
                float reducedPanel = PlanPanelSkin.CollapsePanelOffsetX(p, travel, true);
                Assert.LessOrEqual(reducedPanel, normalPanel * 0.2f + 0.0001f,
                    "panel kayma genliği en az %80 azalır");

                float normalTab = PlanPanelSkin.CollapseTabOffsetX(p, tabTravel, false);
                float reducedTab = PlanPanelSkin.CollapseTabOffsetX(p, tabTravel, true);
                Assert.LessOrEqual(reducedTab, normalTab * 0.2f + 0.0001f,
                    "sekme kayma genliği en az %80 azalır");
            }
        }

        [Test]
        public void SideTab_VisibilityAndGeometry_AreThinAndWithinScreen()
        {
            Assert.IsTrue(PlanPanelController.ShouldShowSideTab(false, false));
            Assert.IsFalse(PlanPanelController.ShouldShowSideTab(true, false));
            Assert.IsFalse(PlanPanelController.ShouldShowSideTab(false, true),
                "rapor arkasında sekme de gizlenir");
            Assert.IsFalse(PlanPanelController.ShouldShowSideTab(true, true));

            Assert.LessOrEqual(PlanPanelSkin.SideTabWidth, 72f, "ince dikey sekme");
            Assert.Less(PlanPanelSkin.SideTabWidth, BuildCatalogRules.PanelWidth * 0.2f);
            Assert.LessOrEqual(PlanPanelSkin.SideTabWidth, 1920f * 0.1f);
            Assert.Greater(PlanPanelSkin.SideTabHeight, PlanPanelSkin.SideTabOpenHeight + 80f,
                "dikey PLAN yazısına + OPEN NIGHT düğmesine yer var");
            Assert.GreaterOrEqual(PlanPanelSkin.SideTabRightInset, 0f);
        }

        [Test]
        public void NightOpenPhase_AutoCollapses_AndPlanRestoresPreviousState()
        {
            // Plan açıkken gece açılır: panel otomatik daralır.
            Assert.IsFalse(PlanPanelController.NextPanelExpanded(
                NightPhase.Plan, NightPhase.Open, true, true, true, false, true));
            // Open -> DecisionEvent -> Open: daraltılmış kalır.
            Assert.IsFalse(PlanPanelController.NextPanelExpanded(
                NightPhase.Open, NightPhase.DecisionEvent, false, true, true, false, true));
            Assert.IsFalse(PlanPanelController.NextPanelExpanded(
                NightPhase.DecisionEvent, NightPhase.Open, false, true, true, false, true));
            // Rapora geçiş de kapalı tutar; rapor sonrası Plan eski hâli geri getirir.
            Assert.IsFalse(PlanPanelController.NextPanelExpanded(
                NightPhase.Open, NightPhase.Report, false, true, true, false, true));
            Assert.IsTrue(PlanPanelController.NextPanelExpanded(
                NightPhase.Report, NightPhase.Plan, false, true, true, false, true),
                "geceden önce açıktı: Plan'a dönünce açılır");
            // Kullanıcı geceye daraltılmış girmişse Plan'a dönüşte daraltılmış kalır.
            Assert.IsFalse(PlanPanelController.NextPanelExpanded(
                NightPhase.Open, NightPhase.Plan, false, false, true, false, true),
                "geceden önce daraltılmıştı: eski hâli korunur");
            // Aynı fazda kullanıcı seçimi korunur (gece içinde Tab ile açılabilir).
            Assert.IsTrue(PlanPanelController.NextPanelExpanded(
                NightPhase.Open, NightPhase.Open, true, true, true, false, true));
            Assert.IsFalse(PlanPanelController.NextPanelExpanded(
                NightPhase.Plan, NightPhase.Plan, false, false, false, false, false));
        }

        [Test]
        public void SessionCollapsePreference_IsRememberedAcrossPanels()
        {
            Assert.IsTrue(PlanPanelController.InitialPanelExpanded(NightPhase.Plan, false, false),
                "varsayılan: Plan açık");
            Assert.IsFalse(PlanPanelController.InitialPanelExpanded(NightPhase.Plan, true, true),
                "oturumda daraltma seçildiyse yeni panelde de daraltılmış gelir");
            Assert.IsTrue(PlanPanelController.InitialPanelExpanded(NightPhase.Plan, false, true),
                "oturumda açma seçildiyse açık gelir");
            Assert.IsFalse(PlanPanelController.InitialPanelExpanded(NightPhase.Open, false, true),
                "gece fazı her zaman daraltılmış başlar");
            // Tercih yokken Plan'a dönüş varsayılan açıktır.
            Assert.IsTrue(PlanPanelController.NextPanelExpanded(
                NightPhase.Report, NightPhase.Plan, false, false, false, false, false));
            // Tercih daraltma ise ve gece öncesi kayıt yoksa Plan'a dönüş daraltılmış olur.
            Assert.IsFalse(PlanPanelController.NextPanelExpanded(
                NightPhase.Report, NightPhase.Plan, false, false, false, true, true));
        }

        [Test]
        public void SideTabOpenNight_FollowsReadinessAndPhaseRules()
        {
            Assert.IsTrue(PlanPanelController.SideOpenNightEnabled(NightPhase.Plan, true, false),
                "hazırlık tamamsa daraltılmış sekmeden gece açılabilir");
            Assert.IsFalse(PlanPanelController.SideOpenNightEnabled(NightPhase.Plan, false, false),
                "hazırlık eksikse OPEN NIGHT pasif kalır");
            Assert.IsFalse(PlanPanelController.SideOpenNightEnabled(NightPhase.Plan, true, true),
                "rapor arkasında pasif");
            Assert.IsFalse(PlanPanelController.SideOpenNightEnabled(NightPhase.Open, true, false),
                "gece sırasında tekrar açılamaz");
            Assert.IsFalse(PlanPanelController.SideOpenNightEnabled(NightPhase.DecisionEvent, true, false));
            Assert.IsFalse(PlanPanelController.SideOpenNightEnabled(NightPhase.Report, true, false));
        }

        // M01-QA-03: katlama tercihi yalnız kaydedildiği oyun durumunda (GameState) geçerli;
        // yeni oyun/yükleme/önceki Play oturumu sızıntısı PLAN panelini katlı açmamalı.
        [Test]
        public void SessionCollapsePreference_IsDiscardedForANewGameState()
        {
            PlanPanelController.ResetSessionCollapseForTests();
            try
            {
                var oldGame = new GameState();
                var newGame = new GameState();
                PlanPanelController.RememberSessionCollapsePreference(false, oldGame);
                Assert.IsTrue(PlanPanelController.SessionHasCollapsePreference);
                Assert.IsTrue(PlanPanelController.SessionCollapsedPreference);

                Assert.IsFalse(PlanPanelController.DiscardStaleSessionCollapsePreference(oldGame),
                    "ayni oyunda (sahne degisimi) tercih korunur");
                Assert.IsTrue(PlanPanelController.SessionHasCollapsePreference);
                Assert.IsFalse(PlanPanelController.InitialPanelExpanded(NightPhase.Plan,
                    PlanPanelController.SessionCollapsedPreference, PlanPanelController.SessionHasCollapsePreference));

                Assert.IsTrue(PlanPanelController.DiscardStaleSessionCollapsePreference(newGame),
                    "yeni oyun durumunda eski tercih silinir");
                Assert.IsFalse(PlanPanelController.SessionHasCollapsePreference);
                Assert.IsFalse(PlanPanelController.SessionCollapsedPreference);
                Assert.IsTrue(PlanPanelController.InitialPanelExpanded(NightPhase.Plan,
                    PlanPanelController.SessionCollapsedPreference, PlanPanelController.SessionHasCollapsePreference),
                    "yeni oyunda PLAN paneli acik baslar");
                GC.KeepAlive(oldGame);
                GC.KeepAlive(newGame);
            }
            finally
            {
                PlanPanelController.ResetSessionCollapseForTests();
            }
        }

        [Test]
        public void SessionCollapsePreference_WithoutOwnerOrWithNullState_NeverSticks()
        {
            PlanPanelController.ResetSessionCollapseForTests();
            try
            {
                Assert.IsFalse(PlanPanelController.DiscardStaleSessionCollapsePreference(new GameState()),
                    "tercih yokken silinecek bir sey yok");

                // Sahip bilinmeden kaydedilen tercih (oturum yok) herhangi bir gercek oyunda gecersizdir.
                PlanPanelController.RememberSessionCollapsePreference(false, null);
                Assert.IsTrue(PlanPanelController.DiscardStaleSessionCollapsePreference(new GameState()));
                Assert.IsFalse(PlanPanelController.SessionHasCollapsePreference);

                // Tercih acik (expanded=true) da kaydedilir ve ayni sekilde silinir.
                var game = new GameState();
                PlanPanelController.RememberSessionCollapsePreference(true, game);
                Assert.IsFalse(PlanPanelController.SessionCollapsedPreference);
                Assert.IsTrue(PlanPanelController.DiscardStaleSessionCollapsePreference(new GameState()));
                GC.KeepAlive(game);
            }
            finally
            {
                PlanPanelController.ResetSessionCollapseForTests();
            }
        }
    }
}
