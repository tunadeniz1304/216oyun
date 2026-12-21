using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    [TestFixture]
    public class WheelTests
    {
        private static int CountMultiplier(IReadOnlyList<WheelSliceData> slices, float multiplier)
        {
            int count = 0;
            for (int i = 0; i < slices.Count; i++)
                if (slices[i].PayoutMultiplier == multiplier) count++;
            return count;
        }

        [Test]
        public void PresetTables_MatchBalance10_4()
        {
            var rtp90 = WheelMath.PresetSlices(WheelMath.PresetRtp90);
            Assert.That(rtp90.Count, Is.EqualTo(20));
            Assert.That(CountMultiplier(rtp90, 0f), Is.EqualTo(12));
            Assert.That(CountMultiplier(rtp90, 1f), Is.EqualTo(6));
            Assert.That(CountMultiplier(rtp90, 2f), Is.EqualTo(1));
            Assert.That(CountMultiplier(rtp90, 10f), Is.EqualTo(1));
            Assert.That(WheelMath.BaseRtp(rtp90), Is.EqualTo(0.90f).Within(1e-6));

            var rtp85 = WheelMath.PresetSlices(WheelMath.PresetRtp85);
            Assert.That(rtp85.Count, Is.EqualTo(20));
            Assert.That(CountMultiplier(rtp85, 0f), Is.EqualTo(12));
            Assert.That(CountMultiplier(rtp85, 1f), Is.EqualTo(5));
            Assert.That(CountMultiplier(rtp85, 2f), Is.EqualTo(2));
            Assert.That(CountMultiplier(rtp85, 8f), Is.EqualTo(1));
            Assert.That(WheelMath.BaseRtp(rtp85), Is.EqualTo(0.85f).Within(1e-6));
        }

        [Test]
        public void SelectPresetRtp_VariantWinsElseNearestSlider()
        {
            Assert.That(WheelMath.SelectPresetRtp(MiniGameVariantIds.WheelRtp85, 0.90f), Is.EqualTo(0.85f));
            Assert.That(WheelMath.SelectPresetRtp(MiniGameVariantIds.WheelRtp90, 0.85f), Is.EqualTo(0.90f));
            Assert.That(WheelMath.SelectPresetRtp("", 0f), Is.EqualTo(0.90f), "unset slider = default preset");
            Assert.That(WheelMath.SelectPresetRtp("", 0.86f), Is.EqualTo(0.85f));
            Assert.That(WheelMath.SelectPresetRtp("", 0.89f), Is.EqualTo(0.90f));
        }

        [Test]
        public void BaseRtp_UsesWeights()
        {
            var slices = new List<WheelSliceData>
            {
                new WheelSliceData { LabelEn = "1", Weight = 3, PayoutMultiplier = 1f },
                new WheelSliceData { LabelEn = "3", Weight = 1, PayoutMultiplier = 3f }
            };
            Assert.That(WheelMath.BaseRtp(slices), Is.EqualTo(1.5f).Within(1e-6));
            Assert.That(WheelMath.TotalWeight(slices), Is.EqualTo(4f));
        }

        [Test]
        public void Spin_ZeroSliceLoses_OneSlicePushes_TenSliceWins()
        {
            const int bet = 100;

            var losing = new WheelSession();
            losing.StartRound(bet, MiniGameVariantIds.WheelRtp90, 0f, new ScriptedRandom(floats: new[] { 0.05f }));
            var loseResult = losing.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Assert.That(loseResult.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(loseResult.GrossPayout, Is.EqualTo(0));
            Assert.That(loseResult.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.WheelLose));
            Assert.That(losing.TargetRtp, Is.EqualTo(0.90f).Within(1e-6));

            var pushing = new WheelSession();
            pushing.StartRound(bet, MiniGameVariantIds.WheelRtp90, 0f, new ScriptedRandom(floats: new[] { 0.65f }));
            var pushResult = pushing.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Assert.That(pushResult.Outcome, Is.EqualTo(MiniGameOutcome.Pushed));
            Assert.That(pushResult.GrossPayout, Is.EqualTo(bet));
            Assert.That(pushResult.NetProfit, Is.EqualTo(0));
            Assert.That(pushResult.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.WheelRefund));

            var winning = new WheelSession();
            winning.StartRound(bet, MiniGameVariantIds.WheelRtp90, 0f, new ScriptedRandom(floats: new[] { 0.975f }));
            var winResult = winning.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Assert.That(winResult.Outcome, Is.EqualTo(MiniGameOutcome.Won));
            Assert.That(winResult.GrossPayout, Is.EqualTo(bet * 10));
            Assert.That(winning.LastMultiplier, Is.EqualTo(10f));
        }

        [Test]
        public void AnalyticRtp_ByEnumeratingEverySliceEqually()
        {
            foreach (var preset in new[] { WheelMath.PresetRtp85, WheelMath.PresetRtp90 })
            {
                var slices = WheelMath.PresetSlices(preset);
                double mean = 0;
                foreach (var slice in slices) mean += slice.PayoutMultiplier;
                mean /= slices.Count;
                Assert.That(mean, Is.EqualTo((double)preset).Within(1e-6), "preset " + preset);
            }
        }

        [Test]
        public void SliderSelectsNearestPreset_WhenNoDefinitionTable()
        {
            var session = new WheelSession();
            session.StartRound(100, "", 0.86f, new TestRandom(1));
            Assert.That(session.TargetRtp, Is.EqualTo(0.85f).Within(1e-6));
            Assert.That(session.Slices.Count, Is.EqualTo(20));

            session.StartRound(100, "", 0.89f, new TestRandom(1));
            Assert.That(session.TargetRtp, Is.EqualTo(0.90f).Within(1e-6));

            session.StartRound(100, "", 0f, new TestRandom(1));
            Assert.That(session.TargetRtp, Is.EqualTo(0.90f).Within(1e-6), "unset -> default preset");
        }

        [Test]
        public void DefinitionTable_OverridesPresetSelection()
        {
            var definition = MiniGameDefaults.Wheel();
            var session = new WheelSession(definition);
            session.StartRound(100, MiniGameVariantIds.WheelRtp85, 0f, new TestRandom(7));
            // The default definition carries the 90 preset table; it wins over the slider/variant.
            Assert.That(session.TargetRtp, Is.EqualTo(0.90f).Within(1e-6));
            Assert.That(session.Slices.Count, Is.EqualTo(20));
            Assert.That(CountMultiplier(session.Slices, 10f), Is.EqualTo(1));

            var custom = new GameDefinitionData
            {
                Kind = GameKind.Wheel,
                WheelSlices = new List<WheelSliceData>
                {
                    new WheelSliceData { LabelEn = "0", Weight = 1, PayoutMultiplier = 0f },
                    new WheelSliceData { LabelEn = "2", Weight = 1, PayoutMultiplier = 2f }
                }
            };
            var customSession = new WheelSession(custom);
            customSession.StartRound(100, "", 0.90f, new ScriptedRandom(floats: new[] { 0.75f }));
            Assert.That(customSession.TargetRtp, Is.EqualTo(1.0f).Within(1e-6));
            var result = customSession.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Assert.That(result.GrossPayout, Is.EqualTo(200));
        }

        [Test]
        public void Defaults_MatchBalanceWheelPreset()
        {
            var definition = MiniGameDefaults.Wheel();
            Assert.That(definition.Kind, Is.EqualTo(GameKind.Wheel));
            Assert.That(definition.Id, Is.EqualTo("wheel_of_fortune"));
            Assert.That(definition.MinTier, Is.EqualTo(2));
            Assert.That(definition.DefaultRtp, Is.EqualTo(0.90f).Within(1e-6));
            Assert.That(definition.WheelSlices.Count, Is.EqualTo(20));
            Assert.That(WheelMath.BaseRtp(definition.WheelSlices), Is.EqualTo(0.90f).Within(1e-6));
            Assert.That(MiniGameDefaults.ForKind(GameKind.Wheel).Id, Is.EqualTo("wheel_of_fortune"));
        }

        [Test]
        public void OddsModel_ExpectedRtpFollowsPreset()
        {
            var odds = new WheelOddsModel();
            Assert.That(odds.Kind, Is.EqualTo(GameKind.Wheel));
            Assert.That(odds.DefaultRuleVariantId, Is.EqualTo(MiniGameVariantIds.WheelRtp90));
            Assert.That(odds.GetExpectedRtp(MiniGameVariantIds.WheelRtp90, 0f), Is.EqualTo(0.90f).Within(1e-6));
            Assert.That(odds.GetExpectedRtp(MiniGameVariantIds.WheelRtp85, 0f), Is.EqualTo(0.85f).Within(1e-6));
            Assert.That(odds.GetHouseEdge(MiniGameVariantIds.WheelRtp85, 0f), Is.EqualTo(0.15f).Within(1e-6));
            Assert.That(odds.GetCashOutProbabilityAtMultiplier(2f, new MiniGamePlayerPolicy()), Is.EqualTo(0f));

            var withDefaultDefinition = new WheelOddsModel(MiniGameDefaults.Wheel());
            Assert.That(withDefaultDefinition.GetExpectedRtp(MiniGameVariantIds.WheelRtp85, 0f),
                Is.EqualTo(0.90f).Within(1e-6), "definition table wins over preset selection");

            var rng = new TestRandom(4242);
            var allowed = new HashSet<int> { 0, 100, 200, 800, 1000 };
            for (int i = 0; i < 200; i++)
            {
                int gross = odds.SimulateCustomerRoundPayout(100, MiniGameVariantIds.WheelRtp85, 0f, new MiniGamePlayerPolicy(), rng);
                Assert.That(allowed.Contains(gross), Is.True, "gross " + gross);
            }
        }
    }
}
