using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// B8 para akışı: HUD nakit sayacı yuvarlanma eğrisi/zamanlaması ve jeton
    /// uçuşu yay matematiği (saf fonksiyonlar) + Reduce Motion genlik azalması.
    /// </summary>
    [TestFixture]
    public class B8MoneyFlowTests
    {
        [Test]
        public void CashRollDuration_SixTenthsNormal_OneSecondBigGain()
        {
            Assert.AreEqual(0.6f, HudTextFormatter.CashRollDuration, 0.0001f);
            Assert.AreEqual(1.0f, HudTextFormatter.CashBigRollDuration, 0.0001f);
            Assert.AreEqual(500, HudTextFormatter.CashBigGainThreshold);
            Assert.IsFalse(HudTextFormatter.IsBigCashGain(499));
            Assert.IsTrue(HudTextFormatter.IsBigCashGain(500));
            Assert.IsTrue(HudTextFormatter.IsBigCashGain(5000));
            Assert.AreEqual(0.6f, HudTextFormatter.CashRollDurationFor(499), 0.0001f);
            Assert.AreEqual(0.6f, HudTextFormatter.CashRollDurationFor(-50), 0.0001f);
            Assert.AreEqual(1.0f, HudTextFormatter.CashRollDurationFor(500), 0.0001f);
            Assert.AreEqual(1.0f, HudTextFormatter.CashRollDurationFor(12500), 0.0001f);
        }

        [Test]
        public void CashRoll_InterpolatesOldToNewWithEaseOut()
        {
            Assert.AreEqual("$100", HudTextFormatter.FormatCashRoll(100, 200, 0f));
            Assert.AreEqual("$200", HudTextFormatter.FormatCashRoll(100, 200, 1f));
            Assert.AreEqual(100, HudTextFormatter.CashRollAt(100, 200, -1f));
            Assert.AreEqual(200, HudTextFormatter.CashRollAt(100, 200, 2f));

            // Ease-out: yarı yolda doğrusal ortalamanın üstünde (>150).
            int half = HudTextFormatter.CashRollAt(100, 200, 0.5f);
            Assert.Greater(half, 150);
            Assert.AreEqual("$188", HudTextFormatter.FormatCashRoll(100, 200, 0.5f));

            // Tek yönlü artış / azalış.
            int previous = -1;
            for (int i = 0; i <= 10; i++)
            {
                int v = HudTextFormatter.CashRollAt(0, 1000, i / 10f);
                Assert.GreaterOrEqual(v, previous, "artışta sayaç tek yönlü olmalı");
                previous = v;
            }
            previous = int.MaxValue;
            for (int i = 0; i <= 10; i++)
            {
                int v = HudTextFormatter.CashRollAt(1000, 0, i / 10f);
                Assert.LessOrEqual(v, previous, "azalışta sayaç tek yönlü olmalı");
                previous = v;
            }
            Assert.AreEqual("$150", HudTextFormatter.FormatCashRoll(500, 100, 0.5f));
        }

        [Test]
        public void CashFlashAndDeltaLabel_CurvesStayInRange()
        {
            Assert.AreEqual(0f, HudTextFormatter.CashFlashAlpha(0f), 0.0001f);
            Assert.AreEqual(0f, HudTextFormatter.CashFlashAlpha(1f), 0.0001f);
            Assert.AreEqual(1f, HudTextFormatter.CashFlashAlpha(0.5f), 0.0001f);
            Assert.Greater(HudTextFormatter.CashFlashAlpha(0.25f), 0f);

            Assert.AreEqual(1f, HudTextFormatter.CashDeltaLabelAlpha(0f), 0.0001f);
            Assert.AreEqual(1f, HudTextFormatter.CashDeltaLabelAlpha(0.45f), 0.0001f);
            Assert.AreEqual(0f, HudTextFormatter.CashDeltaLabelAlpha(1f), 0.0001f);
            Assert.Less(HudTextFormatter.CashDeltaLabelAlpha(0.8f),
                HudTextFormatter.CashDeltaLabelAlpha(0.6f));

            Assert.AreEqual(0f, HudTextFormatter.CashDeltaLabelRiseAt(0f, false), 0.0001f);
            Assert.AreEqual(HudTextFormatter.CashDeltaLabelRise,
                HudTextFormatter.CashDeltaLabelRiseAt(1f, false), 0.0001f);
            Assert.Greater(HudTextFormatter.CashDeltaLabelRiseAt(1f, false), 0f);

            Assert.AreEqual(1f, HudTextFormatter.CashPopScaleAt(0f, false), 0.0001f);
            Assert.AreEqual(1f, HudTextFormatter.CashPopScaleAt(1f, false), 0.0001f);
            Assert.AreEqual(1.08f, HudTextFormatter.CashPopScaleAt(0.5f, false), 0.0001f);
            Assert.AreEqual(1f, HudTextFormatter.CashPopScaleAt(0.5f, true), 0.0001f);
        }

        [Test]
        public void ReduceMotion_ReducesMotionAmplitudeByAtLeastEightyPercent()
        {
            Assert.LessOrEqual(HudTextFormatter.ReduceMotionAmplitudeScale, 0.2f);
            Assert.LessOrEqual(CoinFlyMath.ReduceMotionArcScale, 0.2f);

            // "+$X" etiketi yükselmesi: azaltılmış / normal ≤ 0.2.
            float normalRise = HudTextFormatter.CashDeltaLabelRiseAt(0.5f, false);
            float reducedRise = HudTextFormatter.CashDeltaLabelRiseAt(0.5f, true);
            Assert.Greater(normalRise, 0f);
            Assert.LessOrEqual(reducedRise, normalRise * 0.2f + 0.0001f);

            // Pop: Reduce Motion'da hiç hareket yok (genlik 0).
            Assert.AreEqual(1f, HudTextFormatter.CashPopScaleAt(0.25f, true), 0.0001f);
        }

        [Test]
        public void CoinFlight_CountsStayFourToTen_AndTimingWithinLimits()
        {
            Assert.AreEqual(0, CoinFlyMath.CoinCountFor(0));
            Assert.AreEqual(0, CoinFlyMath.CoinCountFor(-100));
            for (int amount = 1; amount < 500; amount += 17)
            {
                int count = CoinFlyMath.CoinCountFor(amount);
                Assert.GreaterOrEqual(count, 4, "en az 4 jeton: " + amount);
                Assert.LessOrEqual(count, 10, "en fazla 10 jeton: " + amount);
            }
            Assert.AreEqual(10, CoinFlyMath.CoinCountFor(500));
            Assert.AreEqual(10, CoinFlyMath.CoinCountFor(25000));
            Assert.GreaterOrEqual(CoinFlyMath.CoinCountFor(400), CoinFlyMath.CoinCountFor(50));

            for (int count = 1; count <= 10; count++)
            {
                for (int i = 0; i < count; i++)
                {
                    float duration = CoinFlyMath.FlightDurationFor(i, count);
                    Assert.GreaterOrEqual(duration, 0.5f - 0.0001f);
                    Assert.LessOrEqual(duration, 0.8f + 0.0001f);
                }
                if (count > 1)
                {
                    Assert.Greater(CoinFlyMath.StaggerDelay(1), CoinFlyMath.StaggerDelay(0), "sıralı başlangıç");
                    Assert.Greater(CoinFlyMath.StaggerDelay(count - 1), CoinFlyMath.StaggerDelay(0));
                }
            }
            Assert.LessOrEqual(CoinFlyMath.TotalFlightDuration(10), 1.3f, "toplam uçuş makul kalsın");
        }

        [Test]
        public void CoinFlight_ArcEndsOnTarget_AndPeaksUpward()
        {
            var from = new Vector2(1200f, 200f);
            var to = new Vector2(300f, 980f);
            Assert.AreEqual(from, CoinFlyMath.ArcPoint(from, to, 0f, 120f, false));
            Assert.AreEqual(to, CoinFlyMath.ArcPoint(from, to, 1f, 120f, false));
            Vector2 mid = CoinFlyMath.ArcPoint(from, to, 0.5f, 120f, false);
            Vector2 chordMid = (from + to) * 0.5f;
            Assert.Greater(Vector2.Distance(mid, chordMid), 1f, "yay düz çizgiden ayrılmalı");
            Assert.Greater(CoinFlyMath.ArcHeightFor(from, to, 0), 0f);
        }

        private static float LineDeviation(Vector2 from, Vector2 to, Vector2 point)
        {
            Vector2 chord = to - from;
            float length = chord.magnitude;
            if (length <= 0.0001f) return 0f;
            Vector2 d = point - from;
            return Mathf.Abs(chord.x * d.y - chord.y * d.x) / length;
        }

        [Test]
        public void CoinFlight_ReduceMotion_ArcAmplitudeAtMostTwentyPercent()
        {
            var from = new Vector2(1200f, 200f);
            var to = new Vector2(300f, 980f);
            float[] samples = { 0.2f, 0.35f, 0.5f, 0.65f, 0.8f };
            for (int i = 0; i < samples.Length; i++)
            {
                float t = samples[i];
                float normal = LineDeviation(from, to, CoinFlyMath.ArcPoint(from, to, t, 140f, false));
                float reduced = LineDeviation(from, to, CoinFlyMath.ArcPoint(from, to, t, 140f, true));
                Assert.Greater(normal, 0.001f);
                Assert.LessOrEqual(reduced, normal * 0.2f + 0.0001f,
                    "Reduce Motion yay genliği ≥%80 azalmalı (t=" + t + ")");
            }
            Assert.Greater(LineDeviation(from, to, CoinFlyMath.ArcPoint(from, to, 0.5f, 140f, false)), 1f,
                "normal yay belirgin olmalı");
            // Ölçek popu da ≥%80 azalır.
            float normalScaleDev = Mathf.Abs(CoinFlyMath.ScaleAt(0.25f, false) - 1f);
            float reducedScaleDev = Mathf.Abs(CoinFlyMath.ScaleAt(0.25f, true) - 1f);
            Assert.Greater(normalScaleDev, 0.001f);
            Assert.LessOrEqual(reducedScaleDev, normalScaleDev * 0.2f + 0.0001f);
        }

        [Test]
        public void CoinFlight_AlphaAndScaleEndpoints()
        {
            Assert.AreEqual(0f, CoinFlyMath.AlphaAt(0f), 0.0001f);
            Assert.AreEqual(0f, CoinFlyMath.AlphaAt(1f), 0.0001f);
            Assert.Greater(CoinFlyMath.AlphaAt(0.5f), 0.5f);
            Assert.Greater(CoinFlyMath.ScaleAt(0.25f, false), 1f);
            Assert.Less(CoinFlyMath.ScaleAt(0f, false), 1f);
        }

        [Test]
        public void CoinFly_PublicApi_PlayScreenFromAmount_IsNoOpForNonPositive()
        {
            Assert.DoesNotThrow(delegate { CoinFlyFx.Play(Vector3.zero, 0); });
            Assert.DoesNotThrow(delegate { CoinFlyFx.Play(Vector3.zero, -25); });
            Assert.DoesNotThrow(delegate { CoinFlyFx.PlayFrom(null, 0); });
        }
    }
}
