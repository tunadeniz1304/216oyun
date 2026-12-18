using System;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// FP-1 yürüyüş hissi saf eğri testleri: adım zıplaması, temas squash/stretch,
    /// ±4° yalpalama, oturma squash'ı, gölge küçülmesi, deterministik hız/faz,
    /// Reduce Motion azaltması ve izometrik iki bacaklı yol köşesi.
    /// </summary>
    public class CrowdWalkMathTests
    {
        [Test]
        public void WalkConstantsMatchFeelPassSpec()
        {
            Assert.AreEqual(2.5f, CrowdWalkMath.StepRate, 0.0001f);
            Assert.AreEqual(4f, CrowdWalkMath.BouncePixels, 0.0001f);
            Assert.AreEqual(4f, CrowdWalkMath.WaddleDegrees, 0.0001f);
            Assert.AreEqual(0.15f, CrowdWalkMath.SitDuration, 0.0001f);
            Assert.AreEqual(0.85f, CrowdWalkMath.SpeedVariationMin, 0.0001f);
            Assert.AreEqual(1.15f, CrowdWalkMath.SpeedVariationMax, 0.0001f);
            Assert.LessOrEqual(CrowdWalkMath.MotionScale(true), 0.2f, "Reduce Motion en az %80 azaltmalı");
            Assert.AreEqual(1f, CrowdWalkMath.MotionScale(false), 0.0001f);
        }

        [Test]
        public void StepBounceIsFourPixelsAtTwoPointFiveStepsPerSecond()
        {
            Assert.AreEqual(2.5f, CrowdWalkMath.StepPhaseAt(1f, 0f), 0.0001f);
            Assert.AreEqual(3.25f, CrowdWalkMath.StepPhaseAt(1f, 0.75f), 0.0001f);
            Assert.AreEqual(0f, CrowdWalkMath.BounceUnit(0f), 0.0001f);
            Assert.AreEqual(1f, CrowdWalkMath.BounceUnit(0.5f), 0.0001f);
            Assert.AreEqual(0f, CrowdWalkMath.BounceUnit(1f), 0.0001f);
            Assert.AreEqual(1f, CrowdWalkMath.BounceUnit(1.5f), 0.0001f);
            for (int i = 0; i < 60; i++)
            {
                float v = CrowdWalkMath.BounceUnit(i * 0.137f);
                Assert.GreaterOrEqual(v, 0f);
                Assert.LessOrEqual(v, 1f + 0.0001f);
            }
        }

        [Test]
        public void ContactSquashIsBriefAndMatchesOnePointZeroSixByZeroPointNineFour()
        {
            Assert.AreEqual(1f, CrowdWalkMath.ContactSquash01(0f), 0.0001f);
            Assert.AreEqual(1f, CrowdWalkMath.ContactSquash01(1f), 0.0001f);
            Assert.AreEqual(0.5f, CrowdWalkMath.ContactSquash01(CrowdWalkMath.SquashWindow * 0.5f), 0.0001f);
            Assert.AreEqual(0f, CrowdWalkMath.ContactSquash01(CrowdWalkMath.SquashWindow), 0.0001f);
            Assert.AreEqual(0f, CrowdWalkMath.ContactSquash01(0.5f), 0.0001f);
            Assert.AreEqual(1.06f, CrowdWalkMath.WalkScaleX(0f), 0.0001f);
            Assert.AreEqual(0.94f, CrowdWalkMath.WalkScaleY(0f), 0.0001f);
            Assert.AreEqual(1f, CrowdWalkMath.WalkScaleX(0.5f), 0.0001f);
            Assert.AreEqual(1f, CrowdWalkMath.WalkScaleY(0.5f), 0.0001f);
            for (int i = 0; i < 60; i++)
            {
                float phase = i * 0.071f;
                float pulse = CrowdWalkMath.ContactSquash01(phase);
                Assert.GreaterOrEqual(pulse, 0f);
                Assert.LessOrEqual(pulse, 1f + 0.0001f);
                Assert.AreEqual(1f + CrowdWalkMath.StepSquashAmount * pulse, CrowdWalkMath.WalkScaleX(phase), 0.0001f);
                Assert.AreEqual(1f - CrowdWalkMath.StepSquashAmount * pulse, CrowdWalkMath.WalkScaleY(phase), 0.0001f);
            }
        }

        [Test]
        public void WaddleIsFourDegreesSyncedToStepAndAlternatesPerStep()
        {
            Assert.AreEqual(0f, CrowdWalkMath.WaddleAngle(0f), 0.0001f);
            Assert.AreEqual(4f, CrowdWalkMath.WaddleAngle(0.25f), 0.0001f);
            Assert.AreEqual(0f, CrowdWalkMath.WaddleAngle(0.5f), 0.0001f);
            Assert.AreEqual(-4f, CrowdWalkMath.WaddleAngle(0.75f), 0.0001f);
            Assert.AreEqual(4f, CrowdWalkMath.WaddleAngle(1.25f), 0.0001f);
            for (int i = 0; i < 60; i++)
            {
                float v = CrowdWalkMath.WaddleAngle(i * 0.113f);
                Assert.LessOrEqual(Math.Abs(v), 4f + 0.0001f);
            }
        }

        [Test]
        public void SitSquashIsZeroAtEndsAndPeaksAtHalf()
        {
            Assert.AreEqual(0f, CrowdWalkMath.SitSquash01(0f), 0.0001f);
            Assert.AreEqual(1f, CrowdWalkMath.SitSquash01(0.5f), 0.0001f);
            Assert.AreEqual(0f, CrowdWalkMath.SitSquash01(1f), 0.0001f);
            Assert.AreEqual(0f, CrowdWalkMath.SitSquash01(-0.2f), 0.0001f);
            Assert.AreEqual(0f, CrowdWalkMath.SitSquash01(1.2f), 0.0001f);
            Assert.AreEqual(1f + CrowdWalkMath.SitSquashAmount, CrowdWalkMath.SitScaleX(0.5f), 0.0001f);
            Assert.AreEqual(1f - CrowdWalkMath.SitSquashAmount, CrowdWalkMath.SitScaleY(0.5f), 0.0001f);
            Assert.AreEqual(1f, CrowdWalkMath.SitScaleX(0f), 0.0001f);
            Assert.AreEqual(1f, CrowdWalkMath.SitScaleY(1f), 0.0001f);
            for (int i = 0; i <= 20; i++)
            {
                float v = CrowdWalkMath.SitSquash01(i / 20f);
                Assert.GreaterOrEqual(v, 0f);
                Assert.LessOrEqual(v, 1f + 0.0001f);
            }
        }

        [Test]
        public void ShadowShrinksAsBounceRises()
        {
            Assert.AreEqual(1f, CrowdWalkMath.ShadowScale(0f), 0.0001f);
            Assert.AreEqual(1f - CrowdWalkMath.ShadowShrink, CrowdWalkMath.ShadowScale(1f), 0.0001f);
            Assert.Less(CrowdWalkMath.ShadowScale(1f), CrowdWalkMath.ShadowScale(0f));
            Assert.Less(CrowdWalkMath.ShadowScale(0.5f), CrowdWalkMath.ShadowScale(0f));
            Assert.Greater(CrowdWalkMath.ShadowScale(0.5f), CrowdWalkMath.ShadowScale(1f));
            Assert.AreEqual(1f, CrowdWalkMath.ShadowScale(-3f), 0.0001f);
            Assert.AreEqual(1f - CrowdWalkMath.ShadowShrink, CrowdWalkMath.ShadowScale(9f), 0.0001f);
            for (int i = 0; i <= 20; i++)
            {
                float s = CrowdWalkMath.ShadowScale(i / 20f);
                Assert.GreaterOrEqual(s, 0.5f);
                Assert.LessOrEqual(s, 1f);
            }
        }

        [Test]
        public void ReduceMotionScalesAllWalkAmplitudesByAtLeastEightyPercent()
        {
            float m = CrowdWalkMath.MotionScale(true);
            for (int i = 0; i < 40; i++)
            {
                float phase = i * 0.091f;
                float progress = i / 40f;
                float fullX = Math.Abs(CrowdWalkMath.WalkScaleX(phase, 1f) - 1f);
                float redX = Math.Abs(CrowdWalkMath.WalkScaleX(phase, m) - 1f);
                float fullY = Math.Abs(CrowdWalkMath.WalkScaleY(phase, 1f) - 1f);
                float redY = Math.Abs(CrowdWalkMath.WalkScaleY(phase, m) - 1f);
                Assert.LessOrEqual(redX, fullX * 0.2f + 0.00001f);
                Assert.LessOrEqual(redY, fullY * 0.2f + 0.00001f);
                float fullWaddle = Math.Abs(CrowdWalkMath.WaddleAngle(phase, 1f));
                float redWaddle = Math.Abs(CrowdWalkMath.WaddleAngle(phase, m));
                Assert.LessOrEqual(redWaddle, fullWaddle * 0.2f + 0.00001f);
                float fullSit = Math.Abs(CrowdWalkMath.SitScaleX(progress, 1f) - 1f);
                float redSit = Math.Abs(CrowdWalkMath.SitScaleX(progress, m) - 1f);
                Assert.LessOrEqual(redSit, fullSit * 0.2f + 0.00001f);
            }
            float fullShrink = 1f - CrowdWalkMath.ShadowScale(1f);
            float reducedShrink = 1f - CrowdWalkMath.ShadowScale(1f * m);
            Assert.LessOrEqual(reducedShrink, fullShrink * 0.2f + 0.00001f);
            // Zıplama dünyada da aynı çarpanla küçülür.
            Assert.LessOrEqual(CrowdWalkMath.MotionScale(true), 0.2f);
        }

        [Test]
        public void SpeedAndStepPhaseAreDeterministicPerCustomerWithinRange()
        {
            bool sawBelow = false;
            bool sawAbove = false;
            for (int i = 0; i < 200; i++)
            {
                float speed = CrowdWalkMath.SpeedScaleFor(i);
                float phase = CrowdWalkMath.StepPhaseFor(i);
                Assert.GreaterOrEqual(speed, CrowdWalkMath.SpeedVariationMin - 0.00001f);
                Assert.LessOrEqual(speed, CrowdWalkMath.SpeedVariationMax + 0.00001f);
                Assert.GreaterOrEqual(phase, 0f);
                Assert.Less(phase, 1f);
                Assert.AreEqual(speed, CrowdWalkMath.SpeedScaleFor(i), 0f, "aynı müşteri aynı hızı almalı");
                Assert.AreEqual(phase, CrowdWalkMath.StepPhaseFor(i), 0f, "aynı müşteri aynı fazı almalı");
                if (speed < 0.97f) sawBelow = true;
                if (speed > 1.03f) sawAbove = true;
            }
            Assert.IsTrue(sawBelow, "yavaş müşteri varyasyonu üretilmeli");
            Assert.IsTrue(sawAbove, "hızlı müşteri varyasyonu üretilmeli");
            Assert.AreNotEqual(CrowdWalkMath.SpeedScaleFor(3), CrowdWalkMath.SpeedScaleFor(4));
            Assert.AreNotEqual(CrowdWalkMath.StepPhaseFor(3), CrowdWalkMath.StepPhaseFor(4));
            Assert.AreEqual(CrowdWalkMath.Hash01(-5, 1), CrowdWalkMath.Hash01(-5, 1));
        }

        [Test]
        public void IsoCornerFormsTwoAxisAlignedLegsOnIsometricGrid()
        {
            var start = new Vector3(-1f, -3f, 0f);
            var target = new Vector3(2.3f, 0.7f, 0f);
            Vector3 corner = CrowdWalkMath.IsoCorner(start, target);
            AssertAxisAligned(start, corner, true);
            AssertAxisAligned(corner, target, false);
            Assert.Greater(Vector3.Distance(start, corner), 0.001f);
            Assert.Greater(Vector3.Distance(corner, target), 0.001f);
            // İki bacağın vektör toplamı hedefi verir.
            Vector3 sum = (corner - start) + (target - corner);
            Assert.AreEqual(target.x, start.x + sum.x, 0.0001f);
            Assert.AreEqual(target.y, start.y + sum.y, 0.0001f);

            Vector3 yFirstCorner = CrowdWalkMath.IsoCorner(start, target, true);
            AssertAxisAligned(start, yFirstCorner, false);
            AssertAxisAligned(yFirstCorner, target, true);
            Assert.AreEqual(target.x, yFirstCorner.x + (target.x - yFirstCorner.x), 0.0001f);
        }

        [Test]
        public void IsoCornerLocatesLPathPredictably()
        {
            Vector3 origin = new Vector3(1.5f, 2f, 0f);
            Vector3 corner = CrowdWalkMath.IsoCorner(origin, origin + new Vector3(1f, 0f, 0f));
            Assert.AreEqual(origin.x + 0.5f, corner.x, 0.0001f);
            Assert.AreEqual(origin.y - 0.25f, corner.y, 0.0001f);
            Vector3 yFirst = CrowdWalkMath.IsoCorner(origin, origin + new Vector3(1f, 0f, 0f), true);
            Assert.AreEqual(origin.x + 0.5f, yFirst.x, 0.0001f);
            Assert.AreEqual(origin.y + 0.25f, yFirst.y, 0.0001f);
            Vector3 zero = CrowdWalkMath.IsoCorner(origin, origin);
            Assert.AreEqual(origin.x, zero.x, 0.0001f);
            Assert.AreEqual(origin.y, zero.y, 0.0001f);
        }

        private static void AssertAxisAligned(Vector3 from, Vector3 to, bool holdGridY)
        {
            float gx0, gy0, gx1, gy1;
            IsometricGridMath.WorldToGrid(from.x, from.y, out gx0, out gy0);
            IsometricGridMath.WorldToGrid(to.x, to.y, out gx1, out gy1);
            if (holdGridY)
            {
                Assert.AreEqual(gy0, gy1, 0.0001f, "ilk bacak izometrik X ekseninde olmalı (gridY sabit)");
            }
            else
            {
                Assert.AreEqual(gx0, gx1, 0.0001f, "ikinci bacak izometrik Y ekseninde olmalı (gridX sabit)");
            }
            if (Math.Abs(to.x - from.x) > 0.001f)
            {
                float slope = Math.Abs((to.y - from.y) / (to.x - from.x));
                Assert.AreEqual(0.5f, slope, 0.0001f, "izometrik eksen eğimi 0.5 olmalı (çapraz kayma değil)");
            }
        }
    }
}
