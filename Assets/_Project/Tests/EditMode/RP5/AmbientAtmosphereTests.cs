using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// FP-5 atmosfer saf eğri testleri: neon/renkli kaynak nabzı (±%15, 1.5–3 sn) +
    /// seyrek kısa titreme (8–20 sn'de bir, 0.1–0.3 sn), masa üstü sıcak havuz nefesi
    /// (±%6), duman/sis sabitleri (≤60 parçacık, alfa ≤0.08) ve Reduce Motion sınırları.
    /// </summary>
    public class AmbientAtmosphereTests
    {
        private static readonly float[] Seeds = { 0.13f, 0.42f, 1.37f, 2.9f, 4.61f };

        // ---------------------------------------------------------------- neon nabız

        [Test]
        public void NeonPulseStaysWithinFifteenPercentAndUsesSlowPeriod()
        {
            for (int s = 0; s < Seeds.Length; s++)
            {
                float seed = Seeds[s];
                float period = AmbientGlowMath.NeonPulsePeriod(seed);
                Assert.That(period, Is.InRange(AmbientGlowMath.NeonPulseMinPeriod - 0.0001f,
                    AmbientGlowMath.NeonPulseMaxPeriod + 0.0001f), "period");
                for (int i = 0; i <= 240; i++)
                {
                    float t = i * 0.05f;
                    float v = AmbientGlowMath.NeonPulse(t, seed, false);
                    Assert.GreaterOrEqual(v, 0.85f - 0.0001f);
                    Assert.LessOrEqual(v, 1.15f + 0.0001f);
                }
                // Aynı periyot sonrası aynı değer (yavaş sinüzoidal nabız).
                Assert.AreEqual(
                    AmbientGlowMath.NeonPulse(1.7f, seed, false),
                    AmbientGlowMath.NeonPulse(1.7f + period, seed, false), 0.002f);
            }
            // Gerçekten ±%15'e yakın salınım yapıyor (sabit kalmıyor).
            float min = 10f;
            float max = 0f;
            for (int i = 0; i <= 400; i++)
            {
                float v = AmbientGlowMath.NeonPulse(i * 0.03f, 0.42f, false);
                if (v < min) min = v;
                if (v > max) max = v;
            }
            Assert.Less(min, 0.87f);
            Assert.Greater(max, 1.13f);
        }

        [Test]
        public void NeonFlickerOccursEveryEightToTwentySecondsForPointOneToPointThreeSeconds()
        {
            float seed = 0.42f;
            float interval = AmbientGlowMath.NeonFlickerInterval(seed);
            Assert.That(interval, Is.InRange(AmbientGlowMath.NeonFlickerMinInterval,
                AmbientGlowMath.NeonFlickerMaxInterval));

            const int stepsPerSecond = 240;
            const float step = 1f / stepsPerSecond;
            const int totalSteps = 90 * stepsPerSecond;
            bool inWindow = AmbientGlowMath.NeonFlickerDip(0f, seed) > 0.0001f;
            bool partialStart = inWindow;
            float windowStart = 0f;
            float lastFullStart = -1f;
            int windowCount = 0;
            int flickerSamples = 0;
            float maxDip = 0f;

            for (int i = 0; i <= totalSteps; i++)
            {
                float t = i * step;
                float dip = AmbientGlowMath.NeonFlickerDip(t, seed);
                if (dip > maxDip) maxDip = dip;
                bool active = dip > 0.0001f;
                if (active && !inWindow)
                {
                    inWindow = true;
                    partialStart = false;
                    windowStart = t;
                    windowCount++;
                    if (lastFullStart >= 0f)
                    {
                        float gap = windowStart - lastFullStart;
                        Assert.That(gap, Is.InRange(interval - 0.05f, interval + 0.05f), "flicker aralığı");
                        Assert.That(gap, Is.InRange(AmbientGlowMath.NeonFlickerMinInterval - 0.05f,
                            AmbientGlowMath.NeonFlickerMaxInterval + 0.05f));
                    }
                    lastFullStart = windowStart;
                }
                else if (!active && inWindow)
                {
                    inWindow = false;
                    if (!partialStart)
                    {
                        float duration = t - windowStart;
                        Assert.That(duration, Is.InRange(AmbientGlowMath.NeonFlickerMinDuration - 0.02f,
                            AmbientGlowMath.NeonFlickerMaxDuration + 0.02f), "flicker süresi: " + duration);
                    }
                }
                if (active) flickerSamples++;
            }

            Assert.Greater(windowCount, 0, "90 saniyede en az bir titreme olmalı");
            Assert.Less((float)flickerSamples / (totalSteps + 1), 0.05f, "titreme seyrek olmalı");
            Assert.Greater(maxDip, 0.1f);
            Assert.LessOrEqual(maxDip, AmbientGlowMath.NeonFlickerDepth + 0.0001f);
            float durationSample = AmbientGlowMath.NeonFlickerDuration(seed, 0L);
            Assert.That(durationSample, Is.InRange(AmbientGlowMath.NeonFlickerMinDuration,
                AmbientGlowMath.NeonFlickerMaxDuration));
        }

        [Test]
        public void NeonFlickerIsDeterministicAndRareAcrossSeeds()
        {
            for (int s = 0; s < Seeds.Length; s++)
            {
                float seed = Seeds[s];
                Assert.AreEqual(
                    AmbientGlowMath.EvaluateNeonPulse(12.345f, seed, false),
                    AmbientGlowMath.EvaluateNeonPulse(12.345f, seed, false), 0.0000001f);
                Assert.That(AmbientGlowMath.NeonFlickerInterval(seed),
                    Is.InRange(AmbientGlowMath.NeonFlickerMinInterval, AmbientGlowMath.NeonFlickerMaxInterval));
            }
            Assert.AreNotEqual(AmbientGlowMath.NeonPulsePeriod(0.13f), AmbientGlowMath.NeonPulsePeriod(4.61f));
            Assert.AreEqual(
                AmbientGlowMath.EvaluateNeonPulse(3.21f, 0.42f, false),
                FlickerMath.Evaluate(FlickerMode.NeonPulse, 3.21f, 0.42f, 0.2f, false), 0.0000001f);
        }

        [Test]
        public void ReduceMotionDisablesNeonFlickerAndCapsPulseAtThreePercent()
        {
            float seed = 0.42f;
            float flickerTime = -1f;
            for (int i = 0; i < 3600; i++)
            {
                float t = i / 60f;
                if (AmbientGlowMath.NeonFlickerDip(t, seed) > 0.05f)
                {
                    flickerTime = t;
                    break;
                }
            }
            Assert.Greater(flickerTime, 0f, "normal modda titreme örneği bulunmalı");

            for (int i = 0; i <= 1200; i++)
            {
                float t = i * 0.05f;
                float v = AmbientGlowMath.EvaluateNeonPulse(t, seed, true);
                Assert.That(v, Is.InRange(1f - AmbientGlowMath.ReduceMotionMaxPulseAmplitude - 0.0001f,
                    1f + AmbientGlowMath.ReduceMotionMaxPulseAmplitude + 0.0001f));
            }
            // Titreme penceresinde bile Reduce Motion sonucu yalnız %3'lük nabızdır.
            float reduceValue = AmbientGlowMath.EvaluateNeonPulse(flickerTime, seed, true);
            Assert.AreEqual(AmbientGlowMath.NeonPulse(flickerTime, seed, true), reduceValue, 0.000001f);
            Assert.AreEqual(FlickerMath.Evaluate(FlickerMode.NeonPulse, flickerTime, seed, 0.15f, true),
                reduceValue, 0.000001f);
            Assert.That(reduceValue, Is.InRange(0.97f - 0.0001f, 1.03f + 0.0001f));
            Assert.LessOrEqual(AmbientGlowMath.ReduceMotionMaxPulseAmplitude, 0.03f);
        }

        // ---------------------------------------------------------------- masa üstü nefes

        [Test]
        public void TableBreathStaysWithinSixPercentAndReducesUnderReduceMotion()
        {
            float observedMin = 10f;
            float observedMax = 0f;
            for (int s = 0; s < Seeds.Length; s++)
            {
                float seed = Seeds[s];
                float period = AmbientGlowMath.TableBreathPeriod(seed);
                Assert.That(period, Is.InRange(AmbientGlowMath.TableBreathMinPeriod,
                    AmbientGlowMath.TableBreathMaxPeriod));
                for (int i = 0; i <= 300; i++)
                {
                    float t = i * 0.05f;
                    float v = AmbientGlowMath.EvaluateTableBreath(t, seed, false);
                    if (v < observedMin) observedMin = v;
                    if (v > observedMax) observedMax = v;
                    Assert.GreaterOrEqual(v, 0.94f - 0.0001f);
                    Assert.LessOrEqual(v, 1.06f + 0.0001f);

                    float reduced = AmbientGlowMath.EvaluateTableBreath(t, seed, true);
                    float maxReducedDeviation = AmbientGlowMath.TableBreathAmplitude
                        * AmbientGlowMath.ReduceMotionAmplitudeScale + 0.0001f;
                    Assert.LessOrEqual(Mathf.Abs(reduced - 1f), maxReducedDeviation);
                }
                Assert.AreEqual(
                    AmbientGlowMath.EvaluateTableBreath(2.4f, seed, false),
                    FlickerMath.Evaluate(FlickerMode.TableBreath, 2.4f, seed, 0.06f, false), 0.0000001f);
                Assert.AreEqual(
                    AmbientGlowMath.EvaluateTableBreath(2.4f, seed, true),
                    FlickerMath.Evaluate(FlickerMode.TableBreath, 2.4f, seed, 0.06f, true), 0.0000001f);
            }
            Assert.Less(observedMin, 0.96f, "nefes ±%6'ya yaklaşmalı");
            Assert.Greater(observedMax, 1.04f, "nefes ±%6'ya yaklaşmalı");
            Assert.That(AmbientGlowMath.ReduceMotionAmplitudeScale, Is.LessThanOrEqualTo(0.2001f),
                "Reduce Motion'da genlik en az %80 azalır");
        }

        // ---------------------------------------------------------------- eşya eşlemesi

        [Test]
        public void AmbientFlickerSelectionMapsNeonColoredAndTableLights()
        {
            foreach (AtmosphereSceneKind kind in new[]
            {
                AtmosphereSceneKind.Tier1, AtmosphereSceneKind.Tier2, AtmosphereSceneKind.Tier3
            })
            {
                Assert.AreEqual(FlickerMode.NeonPulse,
                    TierLightPalette.SelectAmbientFlickerMode(VenueFixtureLightKind.Neon, kind, FlickerMode.NeonBurst));
                Assert.AreEqual(FlickerMode.NeonPulse,
                    TierLightPalette.SelectAmbientFlickerMode(VenueFixtureLightKind.StageGlow, kind, FlickerMode.SconceGlow));
                Assert.AreEqual(FlickerMode.TableBreath,
                    TierLightPalette.SelectAmbientFlickerMode(VenueFixtureLightKind.TableGlow, kind, FlickerMode.SconceGlow));
                Assert.AreEqual(FlickerMode.BulbWarm,
                    TierLightPalette.SelectAmbientFlickerMode(VenueFixtureLightKind.WarmBulb, kind, FlickerMode.BulbWarm));
                Assert.AreEqual(FlickerMode.SconceGlow,
                    TierLightPalette.SelectAmbientFlickerMode(VenueFixtureLightKind.Chandelier, kind, FlickerMode.SconceGlow));
                Assert.AreEqual(FlickerMode.SconceGlow,
                    TierLightPalette.SelectAmbientFlickerMode(VenueFixtureLightKind.BarGlow, kind, FlickerMode.SconceGlow));
            }
            Assert.AreEqual(FlickerMode.NeonPulse,
                TierLightPalette.SelectAmbientFlickerMode(VenueFixtureLightKind.MachineGlow,
                    AtmosphereSceneKind.Tier2, FlickerMode.NeonBurst));
            Assert.AreEqual(FlickerMode.BulbWarm,
                TierLightPalette.SelectAmbientFlickerMode(VenueFixtureLightKind.MachineGlow,
                    AtmosphereSceneKind.Tier1, FlickerMode.BulbWarm));
            Assert.AreEqual(4, (int)FlickerMode.NeonPulse);
            Assert.AreEqual(5, (int)FlickerMode.TableBreath);
        }

        // ---------------------------------------------------------------- duman/sis

        [Test]
        public void AmbientHazeStaysLowDensityLowAlphaAndBounded()
        {
            Assert.LessOrEqual(AmbientHazeMath.MaxParticles, 60);
            Assert.Greater(AmbientHazeMath.ParticleCount, 0);
            Assert.LessOrEqual(AmbientHazeMath.ParticleCount, AmbientHazeMath.MaxParticles);
            Assert.LessOrEqual(AmbientHazeMath.MaxAlpha, 0.08f);
            Assert.LessOrEqual(AmbientHazeMath.HazeAlpha, AmbientHazeMath.MaxAlpha);
            Assert.Greater(AmbientHazeMath.HazeAlpha, 0f);
            Assert.Less(AmbientHazeMath.SpeedMax, 0.1f, "sürüklenme yavaş olmalı");
            Assert.GreaterOrEqual(AmbientHazeMath.LifetimeMin, 6f);
            Assert.LessOrEqual(AmbientHazeMath.LifetimeMax, 15f);

            float rate = AmbientHazeMath.EmissionRate(AmbientHazeMath.ParticleCount,
                AmbientHazeMath.LifetimeMin, AmbientHazeMath.LifetimeMax);
            Assert.Greater(rate, 0f);
            Assert.LessOrEqual(rate, 5f, "düşük yoğunluk");
            Assert.LessOrEqual(AmbientHazeMath.EmissionRate(999, AmbientHazeMath.LifetimeMin,
                AmbientHazeMath.LifetimeMax), AmbientHazeMath.MaxParticles / AmbientHazeMath.LifetimeMin);

            Assert.AreEqual(0f, AmbientHazeMath.AlphaAt(0f), 0.00001f);
            Assert.AreEqual(0f, AmbientHazeMath.AlphaAt(1f), 0.00001f);
            for (int i = 0; i <= 100; i++)
            {
                float a = AmbientHazeMath.AlphaAt(i / 100f);
                Assert.GreaterOrEqual(a, 0f);
                Assert.LessOrEqual(a, AmbientHazeMath.MaxAlpha + 0.00001f);
                Assert.LessOrEqual(a, AmbientHazeMath.HazeAlpha + 0.00001f);
            }
            Assert.AreEqual(AmbientHazeMath.HazeAlpha, AmbientHazeMath.AlphaAt(0.5f), 0.00001f);

            Assert.AreEqual(1f, AmbientHazeMath.SoftCircleAlpha(0f), 0.00001f);
            Assert.AreEqual(0f, AmbientHazeMath.SoftCircleAlpha(1f), 0.00001f);
            Assert.AreEqual(0f, AmbientHazeMath.SoftCircleAlpha(1.5f), 0.00001f);
            float previous = 1f;
            for (int i = 1; i <= 20; i++)
            {
                float a = AmbientHazeMath.SoftCircleAlpha(i / 20f);
                Assert.LessOrEqual(a, previous + 0.00001f, "yumuşak daire kenara doğru tekdüze söner");
                previous = a;
            }
        }

        [Test]
        public void AmbientHazeRunsOnlyInVenueNightViewAndRespectsReduceMotion()
        {
            Assert.IsTrue(AmbientHazeMath.IsVenueNightView(NightMode.Venue, NightPhase.Open));
            Assert.IsTrue(AmbientHazeMath.IsVenueNightView(NightMode.Venue, NightPhase.DecisionEvent));
            Assert.IsFalse(AmbientHazeMath.IsVenueNightView(NightMode.Venue, NightPhase.Plan));
            Assert.IsFalse(AmbientHazeMath.IsVenueNightView(NightMode.Venue, NightPhase.Report));
            Assert.IsFalse(AmbientHazeMath.IsVenueNightView(NightMode.Street, NightPhase.Plan));
            Assert.IsFalse(AmbientHazeMath.IsVenueNightView(NightMode.Street, NightPhase.Open));
            Assert.IsFalse(AmbientHazeMath.IsVenueNightView(NightMode.Street, NightPhase.DecisionEvent));
            Assert.IsFalse(AmbientHazeMath.IsVenueNightView(NightMode.Street, NightPhase.Report));

            Assert.AreEqual(1f, AmbientHazeMath.DriftScale(false), 0.00001f);
            float reduced = AmbientHazeMath.DriftScale(true);
            Assert.GreaterOrEqual(reduced, 0f);
            Assert.LessOrEqual(reduced, 0.2001f, "Reduce Motion'da sürüklenme en az %80 azalır");
        }
    }
}
