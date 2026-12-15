using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// RP-5 atmosfer saf hesap testleri: basamak→ışık eşlemesi, eşya kategorisi→ışık
    /// sınıflandırması, ışık bütçesi, flicker eğrisi, ısı→polis strobu, vinyet,
    /// yağmur sabitleri, UI pop/coin burst eğrileri, sayı biçimleme, kalabalık canlılığı.
    /// </summary>
    public class AtmosphereTests
    {
        // ---------------------------------------------------------------- basamak → ışık

        [Test]
        public void StreetProfileUsesColdBlueGreyGlobalLight()
        {
            TierLightProfile p = TierLightPalette.For(AtmosphereSceneKind.Street);
            Assert.AreEqual(0xBF / 255f, p.GlobalColor.r, 0.004f);
            Assert.AreEqual(0xD2 / 255f, p.GlobalColor.g, 0.004f);
            Assert.AreEqual(0xF2 / 255f, p.GlobalColor.b, 0.004f);
            Assert.AreEqual(0.82f, p.GlobalIntensity, 0.001f);
            AssertColorHex(0xF6D58A, p.PointColor);
            Assert.AreEqual(0.65f, p.PointIntensity, 0.001f);
            Assert.AreEqual(4.2f, p.PointOuterRadius, 0.001f);
            Assert.AreEqual(2.4f, p.GlowDiameter, 0.001f);
            Assert.AreEqual(0.16f, p.GlowAlpha, 0.001f);
        }

        [Test]
        public void Tier1ProfileUsesWarmYellowBulbLight()
        {
            TierLightProfile p = TierLightPalette.For(AtmosphereSceneKind.Tier1);
            AssertColorHex(0xFFF2DE, p.GlobalColor);
            Assert.AreEqual(0.92f, p.GlobalIntensity, 0.001f);
            AssertColorHex(0xFFC45C, p.PointColor);
            Assert.AreEqual(0.34f, p.PointIntensity, 0.001f);
            Assert.AreEqual(2.4f, p.PointOuterRadius, 0.001f);
            Assert.AreEqual(0.65f, p.Falloff, 0.001f);
            Assert.AreEqual(1.35f, p.GlowDiameter, 0.001f);
            Assert.AreEqual(0.10f, p.GlowAlpha, 0.001f);
            Assert.AreEqual(0.05f, p.FlickerAmplitude, 0.001f);
            Assert.IsFalse(p.NeonBurstFlicker);
            Assert.AreEqual(12, p.DustCount);
        }

        [Test]
        public void Tier2ProfileUsesPurpleNeonWithBurstFlicker()
        {
            TierLightProfile p = TierLightPalette.For(AtmosphereSceneKind.Tier2);
            AssertColorHex(0xE2D4FF, p.GlobalColor);
            Assert.AreEqual(0.86f, p.GlobalIntensity, 0.001f);
            AssertColorHex(0xB563F5, p.PointColor);
            Assert.AreEqual(0.34f, p.PointIntensity, 0.001f);
            Assert.AreEqual(2.8f, p.PointOuterRadius, 0.001f);
            Assert.AreEqual(1.55f, p.GlowDiameter, 0.001f);
            Assert.AreEqual(0.11f, p.GlowAlpha, 0.001f);
            Assert.IsTrue(p.NeonBurstFlicker);
            Assert.AreEqual(40, p.DustCount);
        }

        [Test]
        public void Tier3ProfileUsesGoldAndRedAccent()
        {
            TierLightProfile p = TierLightPalette.For(AtmosphereSceneKind.Tier3);
            AssertColorHex(0xFFEBD2, p.GlobalColor);
            Assert.AreEqual(0.90f, p.GlobalIntensity, 0.001f);
            AssertColorHex(0xFFB84D, p.PointColor);
            Assert.AreEqual(0.34f, p.PointIntensity, 0.001f);
            Assert.AreEqual(2.3f, p.PointOuterRadius, 0.001f);
            Assert.AreEqual(1.4f, p.GlowDiameter, 0.001f);
            Assert.AreEqual(0.10f, p.GlowAlpha, 0.001f);
            AssertColorHex(0xFF6B5E, p.AccentColor);
            Assert.AreEqual(40, p.DustCount);
        }

        [Test]
        public void VenueLightProfilesStayLocalAndDoNotWashOutDiorama()
        {
            // FIX-7 (r8): tier1/2/3 ışığı additive yığılıp mekânı sarı/beyaz bulutla
            // yıkamaz. Global çarpan diorama renklerini korur; nokta ışıkları küçük
            // havuzlar (düşük yoğunluk/yarıçap/glow); ankraj dolgusu glow çizmez.
            foreach (AtmosphereSceneKind kind in new[]
            {
                AtmosphereSceneKind.Tier1, AtmosphereSceneKind.Tier2, AtmosphereSceneKind.Tier3
            })
            {
                TierLightProfile p = TierLightPalette.For(kind);
                Assert.That(p.GlobalIntensity, Is.InRange(0.84f, 0.95f), kind + " global");
                Assert.LessOrEqual(p.PointIntensity, 0.40f, kind + " point intensity");
                Assert.LessOrEqual(p.PointOuterRadius, 3.0f, kind + " point radius");
                Assert.LessOrEqual(p.GlowDiameter, 1.6f, kind + " glow diameter");
                Assert.LessOrEqual(p.GlowAlpha, 0.12f, kind + " glow alpha");
                Assert.LessOrEqual(p.AmbientLightCount, 4, kind + " ambient count");
            }
            Assert.LessOrEqual(TierLightPalette.AmbientIntensityFactor, 0.5f);
            Assert.LessOrEqual(TierLightPalette.AmbientRadiusScale, 1.5f);
            Assert.Greater(TierLightPalette.FloorGlowSortingOrder, VenueSorting.FloorOrder,
                "Glow zeminin üstünde çizilmeli.");
            Assert.Less(TierLightPalette.FloorGlowSortingOrder, VenueSorting.WorldBaseOrder,
                "Glow duvar/eşya/karakterlerin altında kalmalı (sarı bulut binmez).");
            Assert.LessOrEqual(1 + 8, TierLightPalette.HardLightBudget);
        }

        [Test]
        public void AllLightProfilesStayBelowOverexposureBudget()
        {
            // BUG-R7-10 / VP7-08: hiçbir basamak profili additive nokta ışığı + glow
            // ile beyaza kliplenmemeli (özellikle sokak lambası).
            foreach (AtmosphereSceneKind kind in new[]
            {
                AtmosphereSceneKind.Street, AtmosphereSceneKind.Tier1,
                AtmosphereSceneKind.Tier2, AtmosphereSceneKind.Tier3
            })
            {
                TierLightProfile p = TierLightPalette.For(kind);
                Assert.LessOrEqual(p.PointIntensity, 1.0f, kind + " point intensity");
                Assert.LessOrEqual(p.GlowAlpha, 0.25f, kind + " glow alpha");
                Assert.LessOrEqual(p.GlowDiameter, 3.2f, kind + " glow diameter");
                Assert.GreaterOrEqual(p.Falloff, 0.50f, kind + " falloff");
                Assert.Greater(p.PointOuterRadius, p.PointInnerRadius, kind + " radius");
            }
            Assert.LessOrEqual(TierLightRig.StreetLampPoolAlpha, 0.14f);
            Assert.LessOrEqual(TierLightRig.StreetLampPoolDiameter, 5.0f);
            Assert.LessOrEqual(TierLightRig.StreetLampPoolVerticalScale, 0.5f);
            Assert.LessOrEqual(TierLightRig.StreetLampPoolColor.r, 1.001f);
            Assert.LessOrEqual(TierLightRig.StreetLampPoolColor.g, 0.90f);
        }

        [Test]
        public void VenueTierMapsToAtmosphereKind()
        {
            Assert.AreEqual(AtmosphereSceneKind.Tier1, TierLightPalette.FromTier(VenueTier.Street));
            Assert.AreEqual(AtmosphereSceneKind.Tier1, TierLightPalette.FromTier(VenueTier.Tier1));
            Assert.AreEqual(AtmosphereSceneKind.Tier2, TierLightPalette.FromTier(VenueTier.Tier2));
            Assert.AreEqual(AtmosphereSceneKind.Tier3, TierLightPalette.FromTier(VenueTier.Tier3));
        }

        [Test]
        public void AmbientAnchorCountsMatchProfilesAndStayNormalised()
        {
            foreach (AtmosphereSceneKind kind in new[] { AtmosphereSceneKind.Tier1, AtmosphereSceneKind.Tier2, AtmosphereSceneKind.Tier3 })
            {
                TierLightProfile p = TierLightPalette.For(kind);
                Vector2[] anchors = TierLightPalette.AmbientAnchors(kind);
                Assert.AreEqual(p.AmbientLightCount, anchors.Length, kind.ToString());
                for (int i = 0; i < anchors.Length; i++)
                {
                    Assert.GreaterOrEqual(anchors[i].x, 0f);
                    Assert.LessOrEqual(anchors[i].x, 1f);
                    Assert.GreaterOrEqual(anchors[i].y, 0f);
                    Assert.LessOrEqual(anchors[i].y, 1f);
                }
            }
        }

        [Test]
        public void LightBudgetStaysUnderTwentyFour()
        {
            Assert.LessOrEqual(TierLightPalette.MaxPointLights, 12);
            Assert.IsTrue(TierLightPalette.WithinLightBudget(1, TierLightPalette.MaxPointLights));
            Assert.IsTrue(TierLightPalette.WithinLightBudget(1, 23));
            Assert.IsFalse(TierLightPalette.WithinLightBudget(1, 24));
            Assert.IsFalse(TierLightPalette.WithinLightBudget(-1, 2));
            Assert.AreEqual(1, TierLightPalette.AdditiveBlendStyleIndex);
        }

        // ---------------------------------------------------------------- eşya kategorisi → ışık

        [Test]
        public void ClassifyFixtureMapsCatalogItems()
        {
            Assert.AreEqual(VenueFixtureLightKind.Chandelier, TierLightPalette.ClassifyFixture("chandelier", ItemCategory.Decor, GameKind.None));
            Assert.AreEqual(VenueFixtureLightKind.Neon, TierLightPalette.ClassifyFixture("neon_sign", ItemCategory.Decor, GameKind.None));
            Assert.AreEqual(VenueFixtureLightKind.Neon, TierLightPalette.ClassifyFixture("jukebox", ItemCategory.Entertainment, GameKind.None));
            Assert.AreEqual(VenueFixtureLightKind.BarGlow, TierLightPalette.ClassifyFixture("bar_counter", ItemCategory.Service, GameKind.None));
            Assert.AreEqual(VenueFixtureLightKind.StageGlow, TierLightPalette.ClassifyFixture("stage_platform", ItemCategory.Entertainment, GameKind.None));
            Assert.AreEqual(VenueFixtureLightKind.MachineGlow, TierLightPalette.ClassifyFixture("slot_machine", ItemCategory.Game, GameKind.Slot));
            Assert.AreEqual(VenueFixtureLightKind.TableGlow, TierLightPalette.ClassifyFixture("roulette_table", ItemCategory.Game, GameKind.Roulette));
            Assert.AreEqual(VenueFixtureLightKind.WarmBulb, TierLightPalette.ClassifyFixture("street_lamp", ItemCategory.Decor, GameKind.None));
            Assert.AreEqual(VenueFixtureLightKind.None, TierLightPalette.ClassifyFixture("plant", ItemCategory.Decor, GameKind.None));
            Assert.AreEqual(VenueFixtureLightKind.None, TierLightPalette.ClassifyFixture("rug", ItemCategory.Decor, GameKind.None));
            Assert.AreEqual(VenueFixtureLightKind.None, TierLightPalette.ClassifyFixture(null, ItemCategory.Comfort, GameKind.None));
        }

        [Test]
        public void FixtureStylesExistForEveryNonNoneKind()
        {
            foreach (VenueFixtureLightKind kind in new[]
            {
                VenueFixtureLightKind.Chandelier, VenueFixtureLightKind.Neon, VenueFixtureLightKind.WarmBulb,
                VenueFixtureLightKind.BarGlow, VenueFixtureLightKind.StageGlow, VenueFixtureLightKind.MachineGlow,
                VenueFixtureLightKind.TableGlow
            })
            {
                Color color; float intensity, radius, glow, flicker; FlickerMode mode;
                Assert.IsTrue(TierLightPalette.TryGetFixtureStyle(kind, AtmosphereSceneKind.Tier1, out color, out intensity, out radius, out glow, out mode, out flicker), kind.ToString());
                Assert.Greater(intensity, 0f);
                Assert.Greater(radius, 0f);
                Assert.Greater(flicker, 0f);
            }
            Color c; float a, b, g, f; FlickerMode m;
            Assert.IsFalse(TierLightPalette.TryGetFixtureStyle(VenueFixtureLightKind.None, AtmosphereSceneKind.Tier2, out c, out a, out b, out g, out m, out f));
        }

        [Test]
        public void NeonFixtureUsesNeonBurstFlicker()
        {
            Color color; float intensity, radius, glow, flicker; FlickerMode mode;
            Assert.IsTrue(TierLightPalette.TryGetFixtureStyle(VenueFixtureLightKind.Neon, AtmosphereSceneKind.Tier2, out color, out intensity, out radius, out glow, out mode, out flicker));
            Assert.AreEqual(FlickerMode.NeonBurst, mode);
            AssertColorHex(0xB563F5, color);
        }

        [Test]
        public void SelectFixtureLightsRespectsBudgetAndPriority()
        {
            var candidates = new List<FixtureLightCandidate>
            {
                new FixtureLightCandidate { Index = 0, Kind = VenueFixtureLightKind.TableGlow, WorldX = 0f, WorldY = 0f },
                new FixtureLightCandidate { Index = 1, Kind = VenueFixtureLightKind.MachineGlow, WorldX = 1f, WorldY = 1f },
                new FixtureLightCandidate { Index = 2, Kind = VenueFixtureLightKind.Neon, WorldX = 2f, WorldY = 2f },
                new FixtureLightCandidate { Index = 3, Kind = VenueFixtureLightKind.Chandelier, WorldX = 3f, WorldY = 3f },
                new FixtureLightCandidate { Index = 4, Kind = VenueFixtureLightKind.None, WorldX = 4f, WorldY = 4f },
                new FixtureLightCandidate { Index = 5, Kind = VenueFixtureLightKind.WarmBulb, WorldX = 5f, WorldY = 5f },
                new FixtureLightCandidate { Index = 6, Kind = VenueFixtureLightKind.BarGlow, WorldX = 6f, WorldY = 6f }
            };
            List<FixtureLightCandidate> picked = TierLightPalette.SelectFixtureLights(candidates, 3);
            Assert.AreEqual(3, picked.Count);
            Assert.AreEqual(VenueFixtureLightKind.Chandelier, picked[0].Kind);
            Assert.AreEqual(VenueFixtureLightKind.Neon, picked[1].Kind);
            Assert.AreEqual(VenueFixtureLightKind.WarmBulb, picked[2].Kind);
            Assert.AreEqual(0, TierLightPalette.SelectFixtureLights(candidates, 0).Count);
            Assert.AreEqual(6, TierLightPalette.SelectFixtureLights(candidates, 99).Count); // None elenir, MaxPointLights=12 sınırına takılmaz
        }

        [Test]
        public void SelectFixtureLightsIsDeterministicAndClampsToMaxPointLights()
        {
            var many = new List<FixtureLightCandidate>();
            for (int i = 0; i < 40; i++)
            {
                many.Add(new FixtureLightCandidate { Index = i, Kind = VenueFixtureLightKind.TableGlow, WorldX = (i % 5), WorldY = i / 5 });
            }
            List<FixtureLightCandidate> a = TierLightPalette.SelectFixtureLights(many, 50);
            List<FixtureLightCandidate> b = TierLightPalette.SelectFixtureLights(many, 50);
            Assert.AreEqual(TierLightPalette.MaxPointLights, a.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Index, b[i].Index);
            Assert.AreEqual(35, a[0].Index); // en üst satır (Y=7), en sol (X=0)
            Assert.AreEqual(36, a[1].Index);
        }

        [Test]
        public void FixtureSelectionTieBreaksTopThenLeft()
        {
            var candidates = new List<FixtureLightCandidate>
            {
                new FixtureLightCandidate { Index = 0, Kind = VenueFixtureLightKind.TableGlow, WorldX = 5f, WorldY = 2f },
                new FixtureLightCandidate { Index = 1, Kind = VenueFixtureLightKind.TableGlow, WorldX = 1f, WorldY = 2f },
                new FixtureLightCandidate { Index = 2, Kind = VenueFixtureLightKind.TableGlow, WorldX = 1f, WorldY = 4f }
            };
            List<FixtureLightCandidate> picked = TierLightPalette.SelectFixtureLights(candidates, 2);
            Assert.AreEqual(2, picked[0].Index);
            Assert.AreEqual(1, picked[1].Index);
        }

        // ---------------------------------------------------------------- flicker

        [Test]
        public void SteadyFlickerIsAlwaysOne()
        {
            Assert.AreEqual(1f, FlickerMath.Evaluate(FlickerMode.Steady, 12.34f, 0.5f, 0.2f), 0.0001f);
        }

        [Test]
        public void BulbFlickerStaysWithinAmplitudeBounds()
        {
            for (int i = 0; i < 200; i++)
            {
                float v = FlickerMath.Evaluate(FlickerMode.BulbWarm, i * 0.13f, 0.71f, 0.06f);
                Assert.GreaterOrEqual(v, 0.94f - 0.0001f);
                Assert.LessOrEqual(v, 1.06f + 0.0001f);
            }
            Assert.AreEqual(1f, FlickerMath.Evaluate(FlickerMode.BulbWarm, 0f, 0f, 0f), 0.0001f);
        }

        [Test]
        public void NeonFlickerMostlyBrightAndOccasionallyDipsFifteenPercent()
        {
            float min = 10f;
            float max = 0f;
            int dippedSamples = 0;
            for (int i = 0; i < 2000; i++)
            {
                float t = i * 0.01f;
                float v = FlickerMath.Evaluate(FlickerMode.NeonBurst, t, 1.37f, 0.02f);
                if (v < min) min = v;
                if (v > max) max = v;
                if (v < 0.87f) dippedSamples++;
            }
            Assert.Less(min, 0.86f);
            Assert.Greater(dippedSamples, 0);
            Assert.Less(max, 1.05f);
            Assert.Greater(max, 0.95f);
            // Dip 0.08 sn penceresinde ve 3–5 sn'de bir olur: örneklerin küçük bir kısmı karanlıktır.
            Assert.Less(dippedSamples, 300);
        }

        [Test]
        public void NeonFlickerIsDeterministic()
        {
            float a = FlickerMath.Evaluate(FlickerMode.NeonBurst, 7.123f, 0.42f, 0.02f);
            float b = FlickerMath.Evaluate(FlickerMode.NeonBurst, 7.123f, 0.42f, 0.02f);
            Assert.AreEqual(a, b, 0.0000001f);
            Assert.GreaterOrEqual(FlickerMath.Hash01(5, 1.1f), 0f);
            Assert.Less(FlickerMath.Hash01(5, 1.1f), 1f);
            Assert.AreNotEqual(FlickerMath.Hash01(5, 1.1f), FlickerMath.Hash01(6, 1.1f));
        }

        // ---------------------------------------------------------------- polis strobu

        [Test]
        public void StrobeIsOffBelowOrAtSixtyHeat()
        {
            Assert.AreEqual(0f, HeatStrobe.EdgeIntensity(0f), 0.0001f);
            Assert.AreEqual(0f, HeatStrobe.EdgeIntensity(20f), 0.0001f);
            Assert.AreEqual(0f, HeatStrobe.EdgeIntensity(59.9f), 0.0001f);
            Assert.AreEqual(0f, HeatStrobe.EdgeIntensity(60f), 0.0001f);
            Assert.AreEqual(0f, HeatStrobe.RedEdgeAlpha(20f, 0.3f), 0.0001f);
            Assert.AreEqual(0f, HeatStrobe.BlueEdgeAlpha(20f, 0.3f), 0.0001f);
        }

        [Test]
        public void StrobeScalesLinearlyFromSixtyToThirtyPercentAtHundred()
        {
            Assert.AreEqual(0.15f, HeatStrobe.EdgeIntensity(80f), 0.0001f);
            Assert.AreEqual(0.225f, HeatStrobe.EdgeIntensity(90f), 0.0001f);
            Assert.AreEqual(0.30f, HeatStrobe.EdgeIntensity(100f), 0.0001f);
            Assert.AreEqual(0.30f, HeatStrobe.EdgeIntensity(130f), 0.0001f);
            Assert.Greater(HeatStrobe.EdgeIntensity(90f), HeatStrobe.EdgeIntensity(70f));
        }

        [Test]
        public void RedAndBlueEdgesAreOppositePhaseAtHalfFiftyFiveHertz()
        {
            float intensity = HeatStrobe.EdgeIntensity(90f);
            for (int i = 0; i < 80; i++)
            {
                float t = i * 0.037f;
                float red = HeatStrobe.RedEdgeAlpha(90f, t);
                float blue = HeatStrobe.BlueEdgeAlpha(90f, t);
                Assert.AreEqual(intensity, red + blue, 0.0001f);
                Assert.GreaterOrEqual(red, 0f);
                Assert.GreaterOrEqual(blue, 0f);
            }
            float period = 1f / HeatStrobe.FrequencyHz;
            Assert.AreEqual(0.55f, HeatStrobe.FrequencyHz, 0.0001f);
            Assert.AreEqual(HeatStrobe.Phase(0.12f), HeatStrobe.Phase(0.12f + period), 0.0001f);
            Assert.AreEqual(0.5f, HeatStrobe.Phase(0f), 0.0001f);
            Assert.AreEqual(1f, HeatStrobe.Phase(period * 0.25f), 0.0001f);
        }

        [Test]
        public void HighHeatRedVignetteStartsAtEightyFive()
        {
            Assert.AreEqual(0f, HeatStrobe.RedVignetteAlpha(84.99f), 0.0001f);
            Assert.AreEqual(0.12f, HeatStrobe.RedVignetteAlpha(85f), 0.0001f);
            Assert.AreEqual(0.12f, HeatStrobe.RedVignetteAlpha(100f), 0.0001f);
            Assert.IsFalse(HeatStrobe.ShouldChirpSiren(86f, 90f));
            Assert.IsFalse(HeatStrobe.ShouldChirpSiren(70f, 84f));
            Assert.IsTrue(HeatStrobe.ShouldChirpSiren(84f, 85f));
            Assert.IsTrue(HeatStrobe.ShouldChirpSiren(60f, 95f));
        }

        // ---------------------------------------------------------------- vinyet

        [Test]
        public void VignetteDefaultStrengthIsTwentyEightPercentWithSmallPulse()
        {
            Assert.AreEqual(0.28f, VignetteMath.DefaultStrength, 0.0001f);
            for (int i = 0; i < 60; i++)
            {
                float s = VignetteMath.StrengthAt(0.28f, i * 0.5f);
                Assert.GreaterOrEqual(s, 0.28f * 0.96f - 0.0001f);
                Assert.LessOrEqual(s, 0.28f * 1.04f + 0.0001f);
            }
            Assert.AreEqual(0.28f, VignetteMath.StrengthAt(0.28f, 0f), 0.0001f);
            Assert.AreEqual(1f, VignetteMath.StrengthAt(1.2f, 0f), 0.0001f);
            Assert.AreEqual(0f, VignetteMath.StrengthAt(-1f, 0f), 0.0001f);
        }

        [Test]
        public void VignetteRadialAlphaIsZeroAtCentreAndMonotonic()
        {
            Assert.AreEqual(0f, VignetteMath.RadialAlpha(0f), 0.0001f);
            Assert.AreEqual(0f, VignetteMath.RadialAlpha(0.45f), 0.0001f);
            float prev = 0f;
            for (int i = 1; i <= 20; i++)
            {
                float a = VignetteMath.RadialAlpha(i / 20f);
                Assert.GreaterOrEqual(a, prev);
                prev = a;
            }
            Assert.AreEqual(1f, VignetteMath.RadialAlpha(1f), 0.0001f);
        }

        // ---------------------------------------------------------------- yağmur

        [Test]
        public void RainSettingsMatchDesignBudget()
        {
            Assert.AreEqual(1000, RainSettings.MaxParticles);
            Assert.AreEqual(220f, RainSettings.EmissionRate, 0.001f);
            Assert.AreEqual(1.1f, RainSettings.MinLifetime, 0.001f);
            Assert.AreEqual(1.5f, RainSettings.MaxLifetime, 0.001f);
            Assert.AreEqual(11f, RainSettings.MinSpeed, 0.001f);
            Assert.AreEqual(14f, RainSettings.MaxSpeed, 0.001f);
            Assert.AreEqual(0.03f, RainSettings.MinSize, 0.001f);
            Assert.AreEqual(0.06f, RainSettings.MaxSize, 0.001f);
            Color drop = RainSettings.DropColor();
            Assert.AreEqual(0.30f, drop.a, 0.001f);
            Vector2 dir = RainSettings.Direction();
            Assert.AreEqual(1f, dir.magnitude, 0.001f);
            Assert.Less(dir.y, 0f);
            Assert.Less(dir.x, 0f);
            Assert.Less(RainSettings.DriftX(12.5f), 0f);
            Assert.Greater(RainSettings.SpawnWidth(5f, 16f / 9f), 17.7f);
            Assert.Greater(RainSettings.SpawnHeight(5f), 10f);
        }

        // ---------------------------------------------------------------- UI juice

        [Test]
        public void PopPulseGoesOneToFifteenPercentAndBackInPointTwoSeconds()
        {
            Assert.AreEqual(0.2f, PopMath.CashPopDuration, 0.0001f);
            Assert.AreEqual(0.15f, PopMath.CashPopAmplitude, 0.0001f);
            Assert.AreEqual(1f, PopMath.ScalePulse(0f), 0.0001f);
            Assert.AreEqual(1.15f, PopMath.ScalePulse(0.5f), 0.0001f);
            Assert.AreEqual(1f, PopMath.ScalePulse(1f), 0.0001f);
            Assert.AreEqual(1f, PopMath.ScalePulse(-0.2f), 0.0001f);
            Assert.Greater(PopMath.ScalePulse(0.25f), 1f);
            Assert.AreEqual(1f, PopMath.ScalePulse(0.5f, 0f), 0.0001f);
        }

        [Test]
        public void PanelIntroScalesFromNinetyEightToHundred()
        {
            Assert.AreEqual(0.98f, PopMath.PanelIntroFromScale, 0.0001f);
            Assert.AreEqual(0.18f, PopMath.PanelIntroDuration, 0.0001f);
            Assert.AreEqual(0.98f, PopMath.PanelIntroScale(0f), 0.0001f);
            Assert.AreEqual(1f, PopMath.PanelIntroScale(1f), 0.0001f);
            Assert.AreEqual(1f, PopMath.PanelIntroScale(1.4f), 0.0001f);
            Assert.Greater(PopMath.PanelIntroScale(0.5f), 0.98f);
            Assert.Less(PopMath.PanelIntroScale(0.5f), 1f);
        }

        [Test]
        public void ShakeIsZeroAtEndsAndDecays()
        {
            Assert.AreEqual(0f, PopMath.ShakeOffset(0f, 6f), 0.0001f);
            Assert.AreEqual(0f, PopMath.ShakeOffset(1f, 6f), 0.0001f);
            float first = System.Math.Abs(PopMath.ShakeOffset(0.05f, 6f));
            float later = System.Math.Abs(PopMath.ShakeOffset(0.55f, 6f));
            Assert.Greater(first, later);
        }

        [Test]
        public void CoinBurstPositionFollowsParabolicArcAndFadesOut()
        {
            Vector2 origin = new Vector2(10f, -5f);
            Vector2 v = new Vector2(80f, 320f);
            Assert.AreEqual(origin, CoinBurstMath.Position(origin, v, 0f));
            Vector2 atPeak = CoinBurstMath.Position(origin, v, 320f / CoinBurstMath.Gravity);
            Assert.Greater(atPeak.y, origin.y + 40f);
            Assert.AreEqual(1f, CoinBurstMath.Alpha(0f), 0.0001f);
            Assert.AreEqual(0f, CoinBurstMath.Alpha(1f), 0.0001f);
            Assert.Greater(CoinBurstMath.Alpha(0.3f), CoinBurstMath.Alpha(0.6f));
            Assert.AreEqual(1.15f, CoinBurstMath.ScaleAt(0f), 0.0001f);
            Assert.Less(CoinBurstMath.ScaleAt(0.5f), CoinBurstMath.ScaleAt(0f));
            Assert.Greater(CoinBurstMath.ScaleAt(1f), 0f);
            Assert.AreEqual(12f, CoinBurstMath.SizeFor(0f), 0.001f);
            Assert.AreEqual(18f, CoinBurstMath.SizeFor(1f), 0.001f);
            Assert.AreEqual(0.5f, CoinBurstMath.LifeFor(0f), 0.001f);
            Assert.AreEqual(0.7f, CoinBurstMath.LifeFor(1f), 0.001f);
            Assert.AreEqual(16, CoinBurstMath.DefaultCount);
            Assert.LessOrEqual(CoinBurstMath.MaxPooledParticles, 24);
        }

        // ---------------------------------------------------------------- sayı biçimleme

        [Test]
        public void NumericParseReadsCurrencyWithGrouping()
        {
            NumericPopMath.ParsedText p;
            Assert.IsTrue(NumericPopMath.TryParse("$1,450,250", out p));
            Assert.AreEqual(1450250.0, p.Value, 0.001);
            Assert.AreEqual("$", p.Prefix);
            Assert.AreEqual("", p.Suffix);
            Assert.AreEqual(0, p.Decimals);
            Assert.IsTrue(p.GroupThousands);
            Assert.AreEqual("$725,125", NumericPopMath.Format(p, 725125.0));
            Assert.AreEqual("$1,450,250", NumericPopMath.Format(p, 1450250.0));
        }

        [Test]
        public void NumericParsePreservesAffixesAndDecimals()
        {
            NumericPopMath.ParsedText heat;
            Assert.IsTrue(NumericPopMath.TryParse("Heat 15%", out heat));
            Assert.AreEqual("Heat ", heat.Prefix);
            Assert.AreEqual("%", heat.Suffix);
            Assert.AreEqual(15.0, heat.Value, 0.001);
            Assert.AreEqual("Heat 50%", NumericPopMath.Format(heat, 50.4));

            NumericPopMath.ParsedText stars;
            Assert.IsTrue(NumericPopMath.TryParse("\u26054.8", out stars));
            Assert.AreEqual(1, stars.Decimals);
            Assert.AreEqual("\u26054.9", NumericPopMath.Format(stars, 4.86));
            Assert.AreEqual("x1.00", NumericPopMath.Format(MakeDecimalParsed("x1.00"), 1.0));
        }

        [Test]
        public void NumericParseHandlesNegativeAndMissingNumbers()
        {
            NumericPopMath.ParsedText neg;
            Assert.IsTrue(NumericPopMath.TryParse("-$50", out neg));
            Assert.AreEqual(-50.0, neg.Value, 0.001);
            Assert.AreEqual("-$", neg.Prefix);
            Assert.IsTrue(neg.SignBeforePrefix);
            Assert.AreEqual("-$25", NumericPopMath.Format(neg, -25.4));
            Assert.AreEqual("$25", NumericPopMath.Format(neg, 25.4)); // pozitife dönerken eksi düşer
            NumericPopMath.ParsedText afterSign;
            Assert.IsTrue(NumericPopMath.TryParse("$-50", out afterSign));
            Assert.AreEqual(-50.0, afterSign.Value, 0.001);
            NumericPopMath.ParsedText none;
            Assert.IsFalse(NumericPopMath.TryParse("Open", out none));
            Assert.IsFalse(NumericPopMath.TryParse("", out none));
            Assert.IsFalse(NumericPopMath.TryParse(null, out none));
        }

        private static NumericPopMath.ParsedText MakeDecimalParsed(string text)
        {
            NumericPopMath.ParsedText p;
            NumericPopMath.TryParse(text, out p);
            return p;
        }

        [Test]
        public void NumericInterpolationIsEasedAndHitsEndpoints()
        {
            Assert.AreEqual(100.0, NumericPopMath.Interpolate(100.0, 200.0, 0f), 0.0001);
            Assert.AreEqual(200.0, NumericPopMath.Interpolate(100.0, 200.0, 1f), 0.0001);
            double mid = NumericPopMath.Interpolate(100.0, 200.0, 0.5f);
            Assert.Greater(mid, 150.0); // ease-out: yarıda hedefe yarıdan fazla yaklaşır
            Assert.Less(mid, 200.0);
            Assert.AreEqual(200.0, NumericPopMath.Interpolate(100.0, 200.0, 2f), 0.0001);
        }

        // ---------------------------------------------------------------- kalabalık canlılığı

        [Test]
        public void CrowdIdleBobIsTwoPixelsOverOnePointEightSeconds()
        {
            Assert.AreEqual(2f, CrowdLifeMath.BobAmplitudePixels, 0.0001f);
            Assert.AreEqual(1.8f, CrowdLifeMath.BobPeriodSeconds, 0.0001f);
            Assert.AreEqual(0f, CrowdLifeMath.BobOffset(0f, 0f), 0.0001f);
            Assert.AreEqual(0f, CrowdLifeMath.BobOffset(1.8f, 0f), 0.0001f);
            Assert.AreEqual(2f, CrowdLifeMath.BobOffset(0.45f, 0f), 0.0001f);
            Assert.AreEqual(-2f, CrowdLifeMath.BobOffset(1.35f, 0f), 0.0001f);
            for (int i = 0; i < 40; i++)
            {
                float v = CrowdLifeMath.BobOffset(i * 0.17f, 0.37f);
                Assert.LessOrEqual(System.Math.Abs(v), 2f + 0.0001f);
            }
        }

        [Test]
        public void CrowdSeatedSwayStaysWithinAmplitude()
        {
            Assert.AreEqual(1.4f, CrowdLifeMath.SeatedSwayDegrees, 0.0001f);
            Assert.AreEqual(0f, CrowdLifeMath.SwayDegrees(0f, 0f), 0.0001f);
            Assert.AreEqual(1.4f, CrowdLifeMath.SwayDegrees(0f, 0.25f), 0.0001f);
            Assert.AreEqual(-1.4f, CrowdLifeMath.SwayDegrees(0f, 0.75f), 0.0001f);
            for (int i = 0; i < 40; i++)
            {
                float v = CrowdLifeMath.SwayDegrees(i * 0.19f, 0.37f);
                Assert.LessOrEqual(System.Math.Abs(v), 1.4f + 0.0001f);
            }
        }

        [Test]
        public void WinBalloonIntervalRiseAndFadeMatchSpec()
        {
            Assert.AreEqual(3.5f, CrowdLifeMath.WinInterval(0f), 0.0001f);
            Assert.AreEqual(7f, CrowdLifeMath.WinInterval(1f), 0.0001f);
            Assert.AreEqual(5.25f, CrowdLifeMath.WinInterval(0.5f), 0.0001f);
            Assert.AreEqual(0f, CrowdLifeMath.BalloonRise(0f), 0.0001f);
            Assert.AreEqual(0.42f, CrowdLifeMath.BalloonRise(1f), 0.0001f);
            Assert.AreEqual(1f, CrowdLifeMath.BalloonAlpha(0f), 0.0001f);
            Assert.AreEqual(1f, CrowdLifeMath.BalloonAlpha(0.5f), 0.0001f);
            Assert.AreEqual(0f, CrowdLifeMath.BalloonAlpha(1f), 0.0001f);
            Assert.AreEqual(2f / 108f, CrowdLifeMath.PixelsToWorld(2f, 1080f, 5f), 0.0001f);
            Assert.AreEqual(2f / 81.818f, CrowdLifeMath.PixelsToWorld(2f, 1080f, 6.6f), 0.001f); // RP-1 kamera
        }

        private static void AssertColorHex(int hex, Color color)
        {
            Assert.AreEqual(((hex >> 16) & 0xFF) / 255f, color.r, 0.004f, "r");
            Assert.AreEqual(((hex >> 8) & 0xFF) / 255f, color.g, 0.004f, "g");
            Assert.AreEqual((hex & 0xFF) / 255f, color.b, 0.004f, "b");
        }
    }
}
