using System;
using System.Collections.Generic;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// FP-2 personel canlılığı saf eğri/zamanlama testleri: krupiye salınımı ve
    /// dağıt jesti, kart uçuşu, garson devriye aralığı/süresi, güvenlik baş çevirme,
    /// rol çözümleme, Reduce Motion azaltması ve StaffView.Configure kancası.
    /// </summary>
    public class StaffLifeMathTests
    {
        private readonly List<UnityEngine.Object> _cleanup = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _cleanup.Count; i++)
            {
                if (_cleanup[i] != null) UnityEngine.Object.DestroyImmediate(_cleanup[i]);
            }
            _cleanup.Clear();
        }

        [Test]
        public void ConstantsMatchFeelPassSpec()
        {
            Assert.AreEqual(1.5f, StaffLifeMath.DealerSwayDegrees, 0.0001f);
            Assert.AreEqual(2.4f, StaffLifeMath.DealerSwayPeriodSeconds, 0.0001f);
            Assert.AreEqual(4f, StaffLifeMath.DealIntervalMin, 0.0001f);
            Assert.AreEqual(7f, StaffLifeMath.DealIntervalMax, 0.0001f);
            Assert.AreEqual(0.35f, StaffLifeMath.DealDurationSeconds, 0.0001f);
            Assert.AreEqual(3f, StaffLifeMath.DealLeanMaxDegrees, 0.0001f);
            Assert.AreEqual(2f, StaffLifeMath.DealDipMaxPixels, 0.0001f);
            Assert.AreEqual(0.4f, StaffLifeMath.CardFlightSeconds, 0.0001f);
            Assert.AreEqual(6f, StaffLifeMath.PatrolIntervalMin, 0.0001f);
            Assert.AreEqual(12f, StaffLifeMath.PatrolIntervalMax, 0.0001f);
            Assert.AreEqual(10f, StaffLifeMath.HeadTurnIntervalMin, 0.0001f);
            Assert.AreEqual(15f, StaffLifeMath.HeadTurnIntervalMax, 0.0001f);
            Assert.LessOrEqual(StaffLifeMath.MotionScale(true), 0.2f, "Reduce Motion en az %80 azaltmalı");
            Assert.AreEqual(1f, StaffLifeMath.MotionScale(false), 0.0001f);
        }

        [Test]
        public void SwayIsSinusoidWithGivenPeriodAndAmplitude()
        {
            Assert.AreEqual(0f, StaffLifeMath.SwayDegrees(0f, 0f, 1.5f, 2.4f), 0.0001f);
            Assert.AreEqual(1.5f, StaffLifeMath.SwayDegrees(0.6f, 0f, 1.5f, 2.4f), 0.0001f);
            Assert.AreEqual(0f, StaffLifeMath.SwayDegrees(1.2f, 0f, 1.5f, 2.4f), 0.0001f);
            Assert.AreEqual(-1.5f, StaffLifeMath.SwayDegrees(1.8f, 0f, 1.5f, 2.4f), 0.0001f);
            for (int i = 0; i < 120; i++)
            {
                float v = StaffLifeMath.SwayDegrees(i * 0.037f, 0.23f, 1.5f, 2.4f);
                Assert.LessOrEqual(Math.Abs(v), 1.5f + 0.0001f);
            }
        }

        [Test]
        public void DealAndPatrolIntervalsSpanSpecRanges()
        {
            Assert.AreEqual(4f, StaffLifeMath.DealInterval(0f), 0.0001f);
            Assert.AreEqual(7f, StaffLifeMath.DealInterval(1f), 0.0001f);
            Assert.AreEqual(5.5f, StaffLifeMath.DealInterval(0.5f), 0.0001f);
            Assert.AreEqual(4f, StaffLifeMath.DealInterval(-2f), 0.0001f);
            Assert.AreEqual(7f, StaffLifeMath.DealInterval(3f), 0.0001f);

            Assert.AreEqual(6f, StaffLifeMath.PatrolInterval(0f), 0.0001f);
            Assert.AreEqual(12f, StaffLifeMath.PatrolInterval(1f), 0.0001f);
            Assert.AreEqual(9f, StaffLifeMath.PatrolInterval(0.5f), 0.0001f);

            Assert.AreEqual(10f, StaffLifeMath.HeadTurnInterval(0f), 0.0001f);
            Assert.AreEqual(15f, StaffLifeMath.HeadTurnInterval(1f), 0.0001f);
        }

        [Test]
        public void DealGestureLeansThreeDegreesDipsTwoPixelsAndReducesWithReduceMotion()
        {
            Assert.AreEqual(0f, StaffLifeMath.DealEnvelope(0f), 0.0001f);
            Assert.AreEqual(0f, StaffLifeMath.DealEnvelope(1f), 0.0001f);
            Assert.AreEqual(1f, StaffLifeMath.DealEnvelope(0.5f), 0.0001f);
            Assert.AreEqual(0f, StaffLifeMath.DealEnvelope(-0.4f), 0.0001f);
            Assert.AreEqual(0f, StaffLifeMath.DealEnvelope(1.4f), 0.0001f);

            Assert.AreEqual(3f, StaffLifeMath.DealLeanDegrees(0.5f, 1f), 0.0001f);
            Assert.AreEqual(-2f, StaffLifeMath.DealDipPixels(0.5f, 1f), 0.0001f);
            Assert.AreEqual(0f, StaffLifeMath.DealLeanDegrees(0f, 1f), 0.0001f);
            Assert.AreEqual(0f, StaffLifeMath.DealDipPixels(1f, 1f), 0.0001f);

            float reduced = StaffLifeMath.MotionScale(true);
            float fullLean = Math.Abs(StaffLifeMath.DealLeanDegrees(0.5f, 1f));
            float reducedLean = Math.Abs(StaffLifeMath.DealLeanDegrees(0.5f, reduced));
            float fullDip = Math.Abs(StaffLifeMath.DealDipPixels(0.5f, 1f));
            float reducedDip = Math.Abs(StaffLifeMath.DealDipPixels(0.5f, reduced));
            Assert.LessOrEqual(reducedLean, fullLean * 0.2f + 0.0001f, "Reduce Motion eğilmeyi ≥%80 azaltmalı");
            Assert.LessOrEqual(reducedDip, fullDip * 0.2f + 0.0001f, "Reduce Motion y kaymasını ≥%80 azaltmalı");
        }

        [Test]
        public void CardArcsAndFadesOverPointFourSeconds()
        {
            Assert.AreEqual(1f, StaffLifeMath.CardFade(0f), 0.0001f);
            Assert.AreEqual(1f, StaffLifeMath.CardFade(StaffLifeMath.CardFadeStart), 0.0001f);
            Assert.AreEqual(0f, StaffLifeMath.CardFade(1f), 0.0001f);
            Assert.Greater(StaffLifeMath.CardFade(0.8f), 0f);
            Assert.Less(StaffLifeMath.CardFade(0.8f), 1f);

            Assert.AreEqual(0f, StaffLifeMath.CardArc(0f), 0.0001f);
            Assert.AreEqual(0f, StaffLifeMath.CardArc(1f), 0.0001f);
            Assert.AreEqual(StaffLifeMath.CardArcHeight, StaffLifeMath.CardArc(0.5f), 0.0001f);
            for (int i = 0; i < 40; i++)
            {
                float p = i / 39f;
                Assert.GreaterOrEqual(StaffLifeMath.CardArc(p), -0.0001f);
                Assert.LessOrEqual(StaffLifeMath.CardArc(p), StaffLifeMath.CardArcHeight + 0.0001f);
            }

            Vector3 from = new Vector3(0f, 1f, 0f);
            Vector3 to = new Vector3(1f, 0f, 0f);
            Vector3 start = StaffLifeMath.CardPosition(from, to, 0f);
            Vector3 end = StaffLifeMath.CardPosition(from, to, 1f);
            Vector3 mid = StaffLifeMath.CardPosition(from, to, 0.5f);
            Assert.AreEqual(from.x, start.x, 0.0001f);
            Assert.AreEqual(from.y, start.y, 0.0001f);
            Assert.AreEqual(to.x, end.x, 0.0001f);
            Assert.AreEqual(to.y, end.y, 0.0001f);
            Assert.AreEqual(0.5f, mid.x, 0.0001f);
            Assert.Greater(mid.y, 0.5f, "Kart ortada yay çizmeli");
        }

        [Test]
        public void HeadTurnIsBriefAndPatrolLegDurationScalesWithDistance()
        {
            Assert.IsTrue(StaffLifeMath.HeadTurnActive(0f, 0.9f));
            Assert.IsTrue(StaffLifeMath.HeadTurnActive(0.45f, 0.9f));
            Assert.IsFalse(StaffLifeMath.HeadTurnActive(0.9f, 0.9f));
            Assert.IsFalse(StaffLifeMath.HeadTurnActive(1.5f, 0.9f));
            Assert.IsFalse(StaffLifeMath.HeadTurnActive(-0.1f, 0.9f));

            Assert.AreEqual(1f, StaffLifeMath.PatrolLegDuration(1.55f, 1.55f), 0.0001f);
            Assert.AreEqual(2f, StaffLifeMath.PatrolLegDuration(3.1f, 1.55f), 0.0001f);
            Assert.GreaterOrEqual(StaffLifeMath.PatrolLegDuration(0f, 1.55f), 0.05f);
        }

        [Test]
        public void RoleResolutionUsesNameThenSpriteThenStaffId()
        {
            Assert.AreEqual(StaffLifeRole.Dealer,
                StaffLifeMath.ResolveRole("d1", "chr_staff_p12_dealer_deal_01", "Staff_Dealer_d1"));
            Assert.AreEqual(StaffLifeRole.Waiter,
                StaffLifeMath.ResolveRole("amb_0", "chr_staff_waiter_01", "Ambient_amb_0_chr_staff_waiter_01"));
            Assert.AreEqual(StaffLifeRole.Bartender,
                StaffLifeMath.ResolveRole("amb_3", "chr_staff_bartender_02", "Ambient_amb_3_chr_staff_bartender_02"));
            Assert.AreEqual(StaffLifeRole.Security,
                StaffLifeMath.ResolveRole("amb_4", "chr_staff_security_01", "Ambient_amb_4_chr_staff_security_01"));
            Assert.AreEqual(StaffLifeRole.Security,
                StaffLifeMath.ResolveRole("s1", "chr_staff_doorkeeper_01", "Staff_Doorman_s1"));
            Assert.AreEqual(StaffLifeRole.Bartender,
                StaffLifeMath.ResolveRole("w-bartender", "chr_staff_waiter_01", "Staff_Bartender_x"),
                "Nesne adındaki rol sprite ipucundan önce gelir");
            Assert.AreEqual(StaffLifeRole.Other,
                StaffLifeMath.ResolveRole("tech1", "chr_staff_technician_01", "Ambient_amb_9_chr_staff_technician_01"));
        }

        [Test]
        public void StableHashIsDeterministicAndInUnitRange()
        {
            float a = StaffLifeMath.StableHash01("dealer-a", 1);
            float b = StaffLifeMath.StableHash01("dealer-a", 1);
            float c = StaffLifeMath.StableHash01("dealer-a", 2);
            Assert.AreEqual(a, b, 0f);
            Assert.AreNotEqual(a, c);
            for (int i = 0; i < 80; i++)
            {
                float v = StaffLifeMath.StableHash01("staff-" + i, i * 7);
                Assert.GreaterOrEqual(v, 0f);
                Assert.LessOrEqual(v, 1f);
            }
        }

        [Test]
        public void TableObjectNameDetectsGameTablesOnly()
        {
            Assert.IsTrue(StaffLifeMath.IsTableObjectName("Item_roulette_table_p1"));
            Assert.IsTrue(StaffLifeMath.IsTableObjectName("Item_hilo_table_abc"));
            Assert.IsTrue(StaffLifeMath.IsTableObjectName("Item_blackjack_table_x"));
            Assert.IsFalse(StaffLifeMath.IsTableObjectName("Item_bar_counter_p1"));
            Assert.IsFalse(StaffLifeMath.IsTableObjectName("StatusBalloon_p1"));
            Assert.IsFalse(StaffLifeMath.IsTableObjectName("Staff_Waiter_w1"));
            Assert.IsFalse(StaffLifeMath.IsTableObjectName(null));
        }

        [Test]
        public void StaffViewConfigureAddsStaffLifeAndDisablesLegacyBob()
        {
            GameObject go = MakeStaffObject("Staff_Waiter_w1");
            go.AddComponent<CrowdIdleBob>();
            StaffView view = go.AddComponent<StaffView>();
            view.Configure("w1", "chr_staff_waiter_01", null, Color.white, new Vector3(1f, 2f, 0f), 12, true);

            StaffLife life = go.GetComponent<StaffLife>();
            Assert.IsNotNull(life, "StaffView.Configure StaffLife eklemeli");
            Assert.IsTrue(life.IsConfigured);
            Assert.AreEqual(StaffLifeRole.Waiter, life.Role);
            Assert.IsFalse(go.GetComponent<CrowdIdleBob>().enabled, "Eski CrowdIdleBob personelle çakışmamalı");
            Assert.AreEqual(go.transform.position, life.HomePosition);
            Assert.Greater(life.HomePosition.y, 2f, "Ayak tabanı zemine oturma kaldırması korunmalı");
        }

        [Test]
        public void StaffViewConfigureAddsStaffLifeForAmbientDealer()
        {
            GameObject go = MakeStaffObject("Ambient_amb_0_chr_staff_p11_dealer_stand_01");
            go.AddComponent<SpriteRenderer>();
            StaffView view = go.AddComponent<StaffView>();
            view.Configure("amb_0", "chr_staff_p11_dealer_stand_01", null, Color.white, new Vector3(-2f, 1f, 0f), 8, false);

            StaffLife life = go.GetComponent<StaffLife>();
            Assert.IsNotNull(life);
            Assert.AreEqual(StaffLifeRole.Dealer, life.Role);
        }

        private GameObject MakeStaffObject(string name)
        {
            var go = new GameObject(name);
            _cleanup.Add(go);
            return go;
        }
    }
}
