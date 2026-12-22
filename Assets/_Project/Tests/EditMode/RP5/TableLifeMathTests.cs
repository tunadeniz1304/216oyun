using System;
using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// FP-4 masa hayatı saf eğri/zamanlama testleri: kart/fiş kayışı, rulet
    /// çarkının 3 sn'de yavaşlayarak duruşu, makine ışığının 0.8 sn nabzı ve
    /// 1 sn hızlı kazanç çakması, barbut zarlarının sönümlü zıplaması, gelir
    /// paylaşımı + masa başına 1/3 sn sınırı ve Reduce Motion'da ≥%80 azalma.
    /// </summary>
    [TestFixture]
    public class TableLifeMathTests
    {
        [Test]
        public void KindForMapsGameKindsToTableLifeKinds()
        {
            Assert.AreEqual(TableLifeKind.Card, TableLifeMath.KindFor(GameKind.Blackjack));
            Assert.AreEqual(TableLifeKind.Card, TableLifeMath.KindFor(GameKind.HiLo));
#pragma warning disable 618 // D-29: korunan enum degeri (eski kayit/asset uyumlulugu) eslesme testinde kalir.
            Assert.AreEqual(TableLifeKind.Card, TableLifeMath.KindFor(GameKind.HighCard));
#pragma warning restore 618
            Assert.AreEqual(TableLifeKind.Roulette, TableLifeMath.KindFor(GameKind.Roulette));
            Assert.AreEqual(TableLifeKind.Machine, TableLifeMath.KindFor(GameKind.Slot));
            Assert.AreEqual(TableLifeKind.Machine, TableLifeMath.KindFor(GameKind.Wheel));
            Assert.AreEqual(TableLifeKind.Machine, TableLifeMath.KindFor(GameKind.VideoPoker));
            Assert.AreEqual(TableLifeKind.Machine, TableLifeMath.KindFor(GameKind.Crash));
            Assert.AreEqual(TableLifeKind.Machine, TableLifeMath.KindFor(GameKind.Mines));
            Assert.AreEqual(TableLifeKind.Dice, TableLifeMath.KindFor(GameKind.StreetCraps));
#pragma warning disable 618 // D-29: korunan enum degeri (eski kayit/asset uyumlulugu) eslesme testinde kalir.
            Assert.AreEqual(TableLifeKind.Card, TableLifeMath.KindFor(GameKind.ShellGame));
#pragma warning restore 618
        }

        [Test]
        public void ConstantsMatchFeelPassSpec()
        {
            Assert.AreEqual(2f, TableLifeMath.CardIntervalMin, 0.0001f);
            Assert.AreEqual(5f, TableLifeMath.CardIntervalMax, 0.0001f);
            Assert.AreEqual(0.35f, TableLifeMath.CardTravelSeconds, 0.0001f);
            Assert.AreEqual(6f, TableLifeMath.RouletteIntervalMin, 0.0001f);
            Assert.AreEqual(10f, TableLifeMath.RouletteIntervalMax, 0.0001f);
            Assert.AreEqual(3f, TableLifeMath.RouletteSpinSeconds, 0.0001f);
            Assert.AreEqual(0.8f, TableLifeMath.MachinePulsePeriod, 0.0001f);
            Assert.AreEqual(8f, TableLifeMath.MachineWinIntervalMin, 0.0001f);
            Assert.AreEqual(15f, TableLifeMath.MachineWinIntervalMax, 0.0001f);
            Assert.AreEqual(1f, TableLifeMath.MachineWinFlashSeconds, 0.0001f);
            Assert.AreEqual(5f, TableLifeMath.DiceIntervalMin, 0.0001f);
            Assert.AreEqual(9f, TableLifeMath.DiceIntervalMax, 0.0001f);
            Assert.AreEqual(1f, TableLifeMath.RevenueSeconds, 0.0001f);
            Assert.AreEqual(3f, TableLifeMath.RevenueCooldownSeconds, 0.0001f);
            Assert.AreEqual(1f, TableLifeMath.MotionScale(false), 0.0001f);
            Assert.LessOrEqual(TableLifeMath.MotionScale(true), 0.2f,
                "Reduce Motion genlikleri en az %80 azaltmalı");
        }

        [Test]
        public void NextDelayIsDeterministicAndWithinSpecRanges()
        {
            TableLifeKind[] kinds = { TableLifeKind.Card, TableLifeKind.Roulette, TableLifeKind.Machine, TableLifeKind.Dice };
            for (int k = 0; k < kinds.Length; k++)
            {
                TableLifeKind kind = kinds[k];
                float min = TableLifeMath.CardIntervalMin;
                float max = TableLifeMath.CardIntervalMax;
                if (kind == TableLifeKind.Roulette) { min = TableLifeMath.RouletteIntervalMin; max = TableLifeMath.RouletteIntervalMax; }
                else if (kind == TableLifeKind.Machine) { min = TableLifeMath.MachineWinIntervalMin; max = TableLifeMath.MachineWinIntervalMax; }
                else if (kind == TableLifeKind.Dice) { min = TableLifeMath.DiceIntervalMin; max = TableLifeMath.DiceIntervalMax; }
                float sum = 0f;
                int samples = 0;
                for (int seed = 0; seed < 40; seed++)
                {
                    for (int cycle = 0; cycle < 10; cycle++)
                    {
                        float delay = TableLifeMath.NextDelay(kind, seed, cycle);
                        Assert.AreEqual(delay, TableLifeMath.NextDelay(kind, seed, cycle), 0f, "gecikme deterministik olmalı");
                        Assert.GreaterOrEqual(delay, min - 0.0001f, kind + " alt sınır");
                        Assert.LessOrEqual(delay, max + 0.0001f, kind + " üst sınır");
                        sum += delay;
                        samples++;
                    }
                }
                float mean = sum / samples;
                float mid = (min + max) * 0.5f;
                Assert.AreEqual(mid, mean, (max - min) * 0.15f, kind + " gecikmeleri aralığa yayılmalı");
            }
            for (int seed = 0; seed < 30; seed++)
            {
                float first = TableLifeMath.FirstDelay(seed);
                Assert.AreEqual(first, TableLifeMath.FirstDelay(seed), 0f);
                Assert.GreaterOrEqual(first, TableLifeMath.FirstDelayMin - 0.0001f);
                Assert.LessOrEqual(first, TableLifeMath.FirstDelayMax + 0.0001f);
            }
            Assert.AreNotEqual(TableLifeMath.FirstDelay(1), TableLifeMath.FirstDelay(2));
        }

        [Test]
        public void SlidePositionTravelsStartToEnd_AndReduceMotionCutsAmplitudeByEightyPercent()
        {
            var start = new Vector3(0.2f, 0.36f, 0f);
            var end = new Vector3(-0.1f, -0.44f, 0f);
            Vector3 atStart = TableLifeMath.SlidePosition(start, end, 0f, 1f);
            Vector3 atEnd = TableLifeMath.SlidePosition(start, end, 1f, 1f);
            Assert.AreEqual(start.x, atStart.x, 0.0001f);
            Assert.AreEqual(start.y, atStart.y, 0.0001f);
            Assert.AreEqual(end.x, atEnd.x, 0.0001f);
            Assert.AreEqual(end.y, atEnd.y, 0.0001f);
            Assert.AreEqual(start.x, TableLifeMath.SlidePosition(start, end, -0.5f, 1f).x, 0.0001f);
            Assert.AreEqual(end.x, TableLifeMath.SlidePosition(start, end, 1.5f, 1f).x, 0.0001f);

            float previousDistance = float.MaxValue;
            for (int i = 1; i <= 20; i++)
            {
                float progress = i / 20f;
                Vector3 pos = TableLifeMath.SlidePosition(start, end, progress, 1f);
                float distance = Vector3.Distance(pos, end);
                Assert.LessOrEqual(distance, previousDistance + 0.0001f, "kayış hedefe doğru ilerlemeli");
                previousDistance = distance;
            }

            float m = TableLifeMath.MotionScale(true);
            for (int i = 0; i <= 20; i++)
            {
                float progress = i / 20f;
                Vector3 fullOffset = TableLifeMath.SlidePosition(start, end, progress, 1f) - end;
                Vector3 reducedOffset = TableLifeMath.SlidePosition(start, end, progress, m) - end;
                Assert.LessOrEqual(reducedOffset.magnitude, fullOffset.magnitude * 0.2f + 0.0001f,
                    "Reduce Motion kayış genliğini ≥%80 azaltmalı");
            }
        }

        [Test]
        public void ChipSelectionIsDeterministic_AndFanIsCentered()
        {
            int sawTwo = 0;
            int sawThree = 0;
            int sawPush = 0;
            int sawSkip = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                for (int cycle = 0; cycle < 20; cycle++)
                {
                    int count = TableLifeMath.ChipCount(seed, cycle);
                    Assert.AreEqual(count, TableLifeMath.ChipCount(seed, cycle), 0, "fiş sayısı deterministik");
                    Assert.That(count, Is.InRange(2, 3), "fiş sayısı 2–3 olmalı");
                    if (count == 2) sawTwo++;
                    if (count == 3) sawThree++;
                    bool push = TableLifeMath.ShouldPushChips(seed, cycle);
                    Assert.AreEqual(push, TableLifeMath.ShouldPushChips(seed, cycle), "fiş itme deterministik");
                    if (push) sawPush++;
                    else sawSkip++;
                }
            }
            Assert.Greater(sawTwo, 0, "2 fiş üretilmeli");
            Assert.Greater(sawThree, 0, "3 fiş üretilmeli");
            Assert.Greater(sawPush, 0, "ara sıra fiş itilmeli");
            Assert.Greater(sawSkip, 0, "her çevrimde fiş itilmemeli");

            Assert.AreEqual(0f, TableLifeMath.ChipFan(0, 1, 0.09f), 0.0001f);
            Assert.AreEqual(-0.09f, TableLifeMath.ChipFan(0, 3, 0.09f), 0.0001f);
            Assert.AreEqual(0f, TableLifeMath.ChipFan(1, 3, 0.09f), 0.0001f);
            Assert.AreEqual(0.09f, TableLifeMath.ChipFan(2, 3, 0.09f), 0.0001f);
            Assert.AreEqual(0f, TableLifeMath.ChipFan(0, 2, 0.09f) + TableLifeMath.ChipFan(1, 2, 0.09f), 0.0001f);
        }

        [Test]
        public void RouletteSpinEasesOutToStopInThreeSeconds()
        {
            Assert.AreEqual(0f, TableLifeMath.RouletteAngle(0f, 1f), 0.0001f);
            Assert.AreEqual(TableLifeMath.RouletteSpinDegrees, TableLifeMath.RouletteAngle(1f, 1f), 0.001f);
            Assert.AreEqual(TableLifeMath.RouletteSpinDegrees * 0.75f, TableLifeMath.RouletteAngle(0.5f, 1f), 0.001f);
            Assert.AreEqual(TableLifeMath.RouletteSpinDegrees, TableLifeMath.RouletteAngle(2f, 1f), 0.001f);
            Assert.AreEqual(0f, TableLifeMath.RouletteAngle(-1f, 1f), 0.0001f);

            float previousAngle = 0f;
            float previousDelta = float.MaxValue;
            for (int i = 1; i <= 30; i++)
            {
                float angle = TableLifeMath.RouletteAngle(i / 30f, 1f);
                float delta = angle - previousAngle;
                Assert.GreaterOrEqual(delta, 0f, "açı artmalı");
                Assert.LessOrEqual(delta, previousDelta + 0.0001f, "açısal hız yavaşlamalı");
                previousAngle = angle;
                previousDelta = delta;
            }
            Assert.Less(previousDelta, 2f, "son adımda çark neredeyse durmalı");

            float m = TableLifeMath.MotionScale(true);
            for (int i = 0; i <= 20; i++)
            {
                float progress = i / 20f;
                float full = Math.Abs(TableLifeMath.RouletteAngle(progress, 1f));
                float reduced = Math.Abs(TableLifeMath.RouletteAngle(progress, m));
                Assert.LessOrEqual(reduced, full * 0.2f + 0.0001f);
            }
        }

        [Test]
        public void MachinePulseHasPointEightSecondPeriod_AndReducedAmplitude()
        {
            Assert.AreEqual(0.5f, TableLifeMath.MachinePulseIntensity(0f, 0f), 0.0001f);
            Assert.AreEqual(1f, TableLifeMath.MachinePulseIntensity(0.2f, 0f), 0.0001f);
            Assert.AreEqual(0f, TableLifeMath.MachinePulseIntensity(0.6f, 0f), 0.0001f);
            Assert.AreEqual(0.5f, TableLifeMath.MachinePulseIntensity(0.8f, 0f), 0.0001f);
            for (int i = 0; i < 20; i++)
            {
                float t = i * 0.137f;
                Assert.AreEqual(TableLifeMath.MachinePulseIntensity(t, 0.2f),
                    TableLifeMath.MachinePulseIntensity(t + TableLifeMath.MachinePulsePeriod, 0.2f), 0.0001f,
                    "nabız periyodu 0.8 sn olmalı");
                float v = TableLifeMath.MachinePulseIntensity(t, 0.2f);
                Assert.That(v, Is.InRange(0f, 1f + 0.0001f));
            }

            float fullHigh = TableLifeMath.MachineLightAlpha(1f, 1f);
            float fullLow = TableLifeMath.MachineLightAlpha(0f, 1f);
            Assert.AreEqual(0.9f, fullHigh, 0.0001f);
            Assert.AreEqual(0.2f, fullLow, 0.0001f);
            float m = TableLifeMath.MotionScale(true);
            float reducedHigh = TableLifeMath.MachineLightAlpha(1f, m);
            float reducedLow = TableLifeMath.MachineLightAlpha(0f, m);
            float fullSpan = fullHigh - fullLow;
            float reducedSpan = reducedHigh - reducedLow;
            Assert.LessOrEqual(reducedSpan, fullSpan * 0.2f + 0.0001f,
                "Reduce Motion ışık nabız genliğini ≥%80 azaltmalı");
        }

        [Test]
        public void WinFlashBlinksFastForOneSecondThenFades()
        {
            Assert.AreEqual(1f, TableLifeMath.WinFlashIntensity(0f), 0.0001f);
            Assert.AreEqual(0f, TableLifeMath.WinFlashIntensity(1f), 0.0001f);
            Assert.AreEqual(0f, TableLifeMath.WinFlashIntensity(-0.5f), 0.0001f);
            Assert.AreEqual(0f, TableLifeMath.WinFlashIntensity(1.5f), 0.0001f);
            Assert.AreEqual(0f, TableLifeMath.WinFlashIntensity(1f / 16f), 0.001f);
            Assert.AreEqual(1f, TableLifeMath.WinFlashIntensity(1f / 8f), 0.001f);

            int peaks = 0;
            float previous = TableLifeMath.WinFlashIntensity(0f);
            float previousPrevious = previous;
            for (int i = 1; i <= 800; i++)
            {
                float progress = i / 800f;
                float value = TableLifeMath.WinFlashIntensity(progress);
                Assert.That(value, Is.InRange(0f, 1f + 0.0001f));
                if (i >= 2 && previous > previousPrevious && previous > value && previous > 0.99f) peaks++;
                previousPrevious = previous;
                previous = value;
            }
            Assert.GreaterOrEqual(peaks, 7, "1 sn içinde 8 çevrimlik hızlı çakma olmalı");
            Assert.LessOrEqual(TableLifeMath.WinFlashIntensity(0.95f), 0.5f, "son %10'da sönmeli");
        }

        [Test]
        public void DiceBounceStartsAndEndsAtZero_Decays_AndScalesWithReduceMotion()
        {
            Assert.AreEqual(0f, TableLifeMath.DiceBounceHeight(0f, 1f), 0.0001f);
            Assert.AreEqual(0f, TableLifeMath.DiceBounceHeight(1f, 1f), 0.0001f);
            for (int hop = 1; hop < TableLifeMath.DiceBounceHops; hop++)
            {
                Assert.AreEqual(0f, TableLifeMath.DiceBounceHeight(hop / (float)TableLifeMath.DiceBounceHops, 1f), 0.0001f,
                    "sekmeler arasında masaya değmeli");
            }
            float firstPeak = TableLifeMath.DiceBounceHeight(1f / 6f, 1f);
            float secondPeak = TableLifeMath.DiceBounceHeight(0.5f, 1f);
            float thirdPeak = TableLifeMath.DiceBounceHeight(5f / 6f, 1f);
            Assert.AreEqual(TableLifeMath.DiceBounceWorldHeight * 5f / 6f, firstPeak, 0.001f);
            Assert.Greater(firstPeak, secondPeak, "sekmeler sönümlenmeli");
            Assert.Greater(secondPeak, thirdPeak, "sekmeler sönümlenmeli");
            Assert.Greater(thirdPeak, 0f);

            float m = TableLifeMath.MotionScale(true);
            for (int i = 0; i <= 30; i++)
            {
                float progress = i / 30f;
                Assert.GreaterOrEqual(TableLifeMath.DiceBounceHeight(progress, 1f), 0f);
                float full = TableLifeMath.DiceBounceHeight(progress, 1f);
                float reduced = TableLifeMath.DiceBounceHeight(progress, m);
                Assert.LessOrEqual(reduced, full * 0.2f + 0.0001f,
                    "Reduce Motion zar zıplamasını ≥%80 azaltmalı");
            }

            Assert.AreEqual(180f, TableLifeMath.DiceTumbleDegrees(0f, 1f), 0.001f);
            Assert.AreEqual(0f, TableLifeMath.DiceTumbleDegrees(1f, 1f), 0.001f);
            float previousTumble = float.MaxValue;
            for (int i = 0; i <= 20; i++)
            {
                float progress = i / 20f;
                float tumble = TableLifeMath.DiceTumbleDegrees(progress, 1f);
                Assert.LessOrEqual(tumble, previousTumble + 0.0001f, "yuvarlanma yavaşlamalı");
                previousTumble = tumble;
                Assert.LessOrEqual(TableLifeMath.DiceTumbleDegrees(progress, m),
                    tumble * 0.2f + 0.0001f);
            }
        }

        [Test]
        public void RevenueShareSumsToGross_AndCooldownLimitsToOnePerThreeSeconds()
        {
            int[] grossValues = { 1, 7, 42, 100, 1001 };
            for (int g = 0; g < grossValues.Length; g++)
            {
                int gross = grossValues[g];
                for (int count = 1; count <= 7; count++)
                {
                    int sum = 0;
                    for (int index = 0; index < count; index++)
                    {
                        int share = TableLifeMath.RevenueShare(index, count, gross);
                        Assert.GreaterOrEqual(share, 0);
                        sum += share;
                    }
                    Assert.AreEqual(gross, sum, "payların toplamı gelire eşit olmalı: " + gross + "/" + count);
                }
            }
            Assert.AreEqual(0, TableLifeMath.RevenueShare(0, 3, 0));
            Assert.AreEqual(0, TableLifeMath.RevenueShare(0, 3, -50));
            Assert.AreEqual(0, TableLifeMath.RevenueShare(0, 0, 100));
            Assert.AreEqual(0, TableLifeMath.RevenueShare(-1, 3, 100));
            Assert.AreEqual(0, TableLifeMath.RevenueShare(3, 3, 100));

            Assert.IsTrue(TableLifeMath.CanShowRevenue(-1000f, 0f), "ilk gelir hemen gösterilmeli");
            Assert.IsFalse(TableLifeMath.CanShowRevenue(10f, 12.99f), "3 sn dolmadan ikinci etiket yok");
            Assert.IsTrue(TableLifeMath.CanShowRevenue(10f, 13f), "3 sn sonra yeniden gösterilebilmeli");

            Assert.AreEqual(0f, TableLifeMath.RevenueRise(0f, 1f), 0.0001f);
            Assert.AreEqual(TableLifeMath.RevenueRiseWorld, TableLifeMath.RevenueRise(1f, 1f), 0.001f);
            float m = TableLifeMath.MotionScale(true);
            Assert.LessOrEqual(TableLifeMath.RevenueRise(1f, m), TableLifeMath.RevenueRise(1f, 1f) * 0.2f + 0.0001f,
                "Reduce Motion gelir etiketi yükselişini ≥%80 azaltmalı");
            float previousRise = -1f;
            for (int i = 0; i <= 20; i++)
            {
                float rise = TableLifeMath.RevenueRise(i / 20f, 1f);
                Assert.GreaterOrEqual(rise, previousRise);
                previousRise = rise;
            }

            Assert.AreEqual(1f, TableLifeMath.RevenueAlpha(0f), 0.0001f);
            Assert.AreEqual(1f, TableLifeMath.RevenueAlpha(0.6f), 0.0001f);
            Assert.AreEqual(0.5f, TableLifeMath.RevenueAlpha(0.8f), 0.0001f);
            Assert.AreEqual(0f, TableLifeMath.RevenueAlpha(1f), 0.0001f);
            Assert.AreEqual(0f, TableLifeMath.RevenueAlpha(1.5f), 0.0001f);
            for (int i = 0; i <= 20; i++)
            {
                float alpha = TableLifeMath.RevenueAlpha(i / 20f);
                Assert.That(alpha, Is.InRange(0f, 1f + 0.0001f));
            }
        }
    }
}
