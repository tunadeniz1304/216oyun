using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP3
{
    [TestFixture]
    public class SlotTests
    {
        private static List<SlotSymbolData> DefaultSymbols()
        {
            return MiniGameDefaults.Slot().SlotSymbols;
        }

        private static float ManualBaseRtp(IReadOnlyList<SlotSymbolData> symbols)
        {
            float total = SlotMath.TotalWeight(symbols);
            double rtp = 0;
            foreach (var symbol in symbols)
            {
                double p = symbol.Weight / (double)total;
                rtp += p * p * p * symbol.PayoutMultiplier;
            }
            return (float)rtp;
        }

        [Test]
        public void BaseRtp_OfDefaultTable_IsBalance90PercentPreset()
        {
            // BALANCE §10.3 %90 preset: cherry30/8, lemon29/12, bell19/20, bar17/50, seven4/120, diamond1/800.
            float baseRtp = SlotMath.BaseRtp(DefaultSymbols());
            Assert.That(baseRtp, Is.EqualTo(ManualBaseRtp(DefaultSymbols())).Within(1e-6));
            Assert.That(baseRtp, Is.EqualTo(0.899978f).Within(0.0001f));
            Assert.That(DefaultSymbols().Count, Is.EqualTo(6));
            Assert.That(DefaultSymbols()[5].SymbolId, Is.EqualTo("diamond"));
            Assert.That(DefaultSymbols()[5].PayoutMultiplier, Is.EqualTo(800f));
        }

        [Test]
        public void TheoreticalRtp_EqualsSliderTargetThroughoutRange()
        {
            var definition = MiniGameDefaults.Slot();
            foreach (float target in new[] { 0.85f, 0.88f, 0.90f, 0.93f, 0.97f })
            {
                float rtp = SlotMath.TheoreticalRtp(definition, definition.SlotSymbols, target);
                Assert.That(rtp, Is.EqualTo(target).Within(1e-6), "target " + target);
            }
        }

        [Test]
        public void Slider_IsClampedToDefinitionRange()
        {
            var session = new SlotSession();
            var rng = new TestRandom(3);
            session.StartRound(100, "", 0.50f, rng);
            Assert.That(session.TargetRtp, Is.EqualTo(0.85f).Within(1e-6));

            session.StartRound(100, "", 1.50f, rng);
            Assert.That(session.TargetRtp, Is.EqualTo(0.97f).Within(1e-6));

            session.StartRound(100, "", 0f, rng); // unset -> definition default (BALANCE %90 preset)
            Assert.That(session.TargetRtp, Is.EqualTo(0.90f).Within(1e-6));
        }

        [Test]
        public void ThreeCherry_PaysTriplePayoutAtUnscaledTarget()
        {
            var symbols = DefaultSymbols();
            float baseRtp = SlotMath.BaseRtp(symbols);
            var session = new SlotSession();
            // Rolls 0.10 land in cherry (weight 30/100) on every reel.
            var rng = new ScriptedRandom(floats: new[] { 0.10f, 0.10f, 0.10f });
            session.StartRound(100, "", baseRtp, rng);
            Assert.That(session.PayoutScale, Is.EqualTo(1f).Within(1e-5));

            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Assert.That(session.ReelSymbolIds.Count, Is.EqualTo(3));
            Assert.That(session.ReelSymbolIds[0], Is.EqualTo("cherry"));
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Won));
            Assert.That(result.GrossPayout, Is.EqualTo(800)); // cherry pays 8x gross (BALANCE §10.3)
            Assert.That(result.EndReasonCode, Is.EqualTo(MiniGameEndReasonCodes.ThreeOfAKind));
        }

        [Test]
        public void ThreeSeven_PaysScaledJackpot()
        {
            var symbols = DefaultSymbols();
            float baseRtp = SlotMath.BaseRtp(symbols);
            float scale = 0.90f / baseRtp;
            var session = new SlotSession();
            var rng = new ScriptedRandom(floats: new[] { 0.97f, 0.97f, 0.97f }); // seven: cumulative 95-99
            session.StartRound(100, "", 0.90f, rng);
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Assert.That(session.ReelSymbolIds[0], Is.EqualTo("seven"));
            int expected = (int)Math.Round(100d * 120d * scale, MidpointRounding.AwayFromZero);
            Assert.That(result.GrossPayout, Is.EqualTo(expected));
        }

        [Test]
        public void MixedReels_AndPairs_PayNothing()
        {
            var session = new SlotSession();
            var rng = new ScriptedRandom(floats: new[] { 0.10f, 0.40f, 0.70f }); // cherry, lemon, bell
            session.StartRound(100, "", 0.90f, rng);
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Assert.That(result.Outcome, Is.EqualTo(MiniGameOutcome.Lost));
            Assert.That(result.GrossPayout, Is.EqualTo(0));

            var pairSession = new SlotSession();
            var pairRng = new ScriptedRandom(floats: new[] { 0.10f, 0.10f, 0.30f }); // cherry cherry lemon
            pairSession.StartRound(100, "", 0.90f, pairRng);
            var pairResult = pairSession.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            Assert.That(pairResult.GrossPayout, Is.EqualTo(0));
        }

        [Test]
        public void PickSymbolIndex_RespectsWeightBoundaries()
        {
            var symbols = DefaultSymbols();
            Assert.That(SlotMath.PickSymbolIndex(symbols, 0f), Is.EqualTo(0));
            Assert.That(SlotMath.PickSymbolIndex(symbols, 0.299f), Is.EqualTo(0)); // cherry, below 0.30
            Assert.That(SlotMath.PickSymbolIndex(symbols, 0.301f), Is.EqualTo(1)); // lemon
            Assert.That(SlotMath.PickSymbolIndex(symbols, 0.97f), Is.EqualTo(4)); // seven: 95-99
            Assert.That(SlotMath.PickSymbolIndex(symbols, 0.999f), Is.EqualTo(5)); // diamond
            Assert.That(SlotMath.PickSymbolIndex(symbols, 1f), Is.EqualTo(5));
        }

        [Test]
        public void CustomSymbolTable_SliderStillHitsExactRtp()
        {
            var definition = new GameDefinitionData
            {
                Id = "custom_slot",
                Kind = GameKind.Slot,
                MinRtp = 0.85f,
                MaxRtp = 0.97f,
                DefaultRtp = 0.90f,
                SlotSymbols = new List<SlotSymbolData>
                {
                    new SlotSymbolData { SymbolId = "a", Weight = 50, PayoutMultiplier = 4f },
                    new SlotSymbolData { SymbolId = "b", Weight = 50, PayoutMultiplier = 9f }
                }
            };
            // base RTP here is 1.625 (above range); the payout scale must still land exactly on target.
            Assert.That(SlotMath.TheoreticalRtp(definition, definition.SlotSymbols, 0.90f),
                Is.EqualTo(0.90f).Within(1e-6));

            var session = new SlotSession(definition);
            var rng = new ScriptedRandom(floats: new[] { 0.10f, 0.10f, 0.10f });
            session.StartRound(100, "", 0.90f, rng);
            var result = session.Act(new MiniGameAction { ActionId = MiniGameActionIds.Spin });
            double scale = 0.90 / 1.625;
            int expected = (int)Math.Round(100d * 4d * scale, MidpointRounding.AwayFromZero);
            Assert.That(result.GrossPayout, Is.EqualTo(expected));
            Assert.That(session.GetCashOutAmount(), Is.EqualTo(0));
        }
    }
}
