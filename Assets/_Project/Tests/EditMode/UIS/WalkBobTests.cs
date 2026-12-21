using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    /// <summary>
    /// HE-50: yürüyen müşteri/personel bob'u saf fonksiyon testleri. Genlik 2–4 px,
    /// duran karakterde 0, Reduce Motion'da her zaman 0, dünya ölçeğiyle ölçeklenir.
    /// </summary>
    public class WalkBobTests
    {
        private static readonly float[] Phases = { 0f, 0.1f, 0.25f, 0.4f, 0.5f, 0.6f, 0.75f, 0.9f, 1f };
        private static readonly float[] Scales = { 1f, 0.85f, 0.7f, 0.5f, 0.1f, 2f };

        [Test]
        public void Amplitude_StaysBetweenTwoAndFourPixels_ForAnyWorldScale()
        {
            foreach (float scale in Scales)
            {
                float a = CrowdWalkMath.WalkBobAmplitudePixels(scale);
                Assert.GreaterOrEqual(a, 2f, "scale " + scale);
                Assert.LessOrEqual(a, 4f, "scale " + scale);
            }
        }

        [Test]
        public void Amplitude_FollowsWorldScale_InsideTheClampRange()
        {
            Assert.AreEqual(4f, CrowdWalkMath.WalkBobAmplitudePixels(1f), 0.0001f);
            Assert.AreEqual(3.4f, CrowdWalkMath.WalkBobAmplitudePixels(0.85f), 0.0001f);
            Assert.AreEqual(2.8f, CrowdWalkMath.WalkBobAmplitudePixels(0.7f), 0.0001f);
            Assert.AreEqual(2f, CrowdWalkMath.WalkBobAmplitudePixels(0.1f), 0.0001f);
            Assert.AreEqual(4f, CrowdWalkMath.WalkBobAmplitudePixels(2f), 0.0001f);
        }

        [Test]
        public void Amplitude_InvalidScale_FallsBackToMinimum()
        {
            Assert.AreEqual(2f, CrowdWalkMath.WalkBobAmplitudePixels(0f), 0.0001f);
            Assert.AreEqual(2f, CrowdWalkMath.WalkBobAmplitudePixels(-1f), 0.0001f);
        }

        [Test]
        public void Walking_OffsetIsWithinAmplitude_AndPeaksInsideTwoToFourPixels()
        {
            foreach (float scale in Scales)
            {
                float amp = CrowdWalkMath.WalkBobAmplitudePixels(scale);
                float peak = 0f;
                foreach (float phase in Phases)
                {
                    float bob = CrowdWalkMath.WalkBobPixels(phase, 1f, false, scale);
                    Assert.GreaterOrEqual(bob, 0f, "phase " + phase);
                    Assert.LessOrEqual(bob, amp + 0.0001f, "phase " + phase);
                    if (bob > peak) peak = bob;
                }
                Assert.GreaterOrEqual(peak, 2f - 0.0001f, "scale " + scale);
                Assert.LessOrEqual(peak, 4f + 0.0001f, "scale " + scale);
            }
        }

        [Test]
        public void Standing_OffsetIsZero()
        {
            foreach (float phase in Phases)
            {
                Assert.AreEqual(0f, CrowdWalkMath.WalkBobPixels(phase, 0f, false, 1f), 0.0001f);
                Assert.AreEqual(0f, CrowdWalkMath.WalkBobPixels(phase, -1f, false, 1f), 0.0001f);
            }
        }

        [Test]
        public void ReduceMotion_OffsetIsAlwaysZero()
        {
            foreach (float scale in Scales)
            {
                foreach (float phase in Phases)
                {
                    Assert.AreEqual(0f, CrowdWalkMath.WalkBobPixels(phase, 1f, true, scale), 0.0001f,
                        "phase " + phase + " scale " + scale);
                }
            }
        }
    }
}
