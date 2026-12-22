using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// C5 geri bildirim kalıpları saf eğri/zamanlama testleri: buton basış/bırakış/hover,
    /// panel açılış/kapanış, büyük kazanç sarsıntısı/flaş ve kayıp vinyet nabzı.
    /// </summary>
    public class JuiceFeedbackMathTests
    {
        private const float Tolerance = 0.0005f;

        // ---------------------------------------------------------------- buton

        [Test]
        public void ButtonTimingsMatchSpec()
        {
            Assert.AreEqual(0.06f, PopMath.ButtonPressDuration, Tolerance);
            Assert.AreEqual(0.18f, PopMath.ButtonReleaseDuration, Tolerance);
            Assert.AreEqual(0.92f, PopMath.ButtonPressScale, Tolerance);
            Assert.AreEqual(1.06f, PopMath.ButtonReleasePeakScale, Tolerance);
            Assert.AreEqual(1.03f, PopMath.ButtonHoverScale, Tolerance);
        }

        [Test]
        public void PressScaleEasesFromOneTo092()
        {
            Assert.AreEqual(1f, PopMath.PressScaleAt(0f), Tolerance);
            Assert.AreEqual(0.92f, PopMath.PressScaleAt(1f), Tolerance);
            float prev = 1f;
            for (int i = 1; i <= 10; i++)
            {
                float s = PopMath.PressScaleAt(i / 10f);
                Assert.LessOrEqual(s, prev + Tolerance, "Basış eğrisi tek yönlü ezilmeli.");
                Assert.GreaterOrEqual(s, 0.92f - Tolerance);
                prev = s;
            }
        }

        [Test]
        public void ReleaseScaleHits106PeakAndSettlesAtOne()
        {
            Assert.AreEqual(0.92f, PopMath.ReleaseScale(0f), Tolerance);
            Assert.AreEqual(1f, PopMath.ReleaseScale(1f), Tolerance);
            float peak = 0f;
            float peakAt = 0f;
            for (int i = 0; i <= 1000; i++)
            {
                float t = i / 1000f;
                float s = PopMath.ReleaseScale(t);
                if (s > peak)
                {
                    peak = s;
                    peakAt = t;
                }
            }
            Assert.AreEqual(1.06f, peak, 0.002f, "Bırakış tepesi 1.06'ya zıplamalı.");
            Assert.Greater(peakAt, 0.05f);
            Assert.Less(peakAt, 0.85f);
            Assert.Less(PopMath.ReleaseScale(peakAt + 0.05f), peak);
        }

        [Test]
        public void HoverScaleAndGlowLift()
        {
            Assert.AreEqual(1f, PopMath.HoverScaleAt(0f), Tolerance);
            Assert.AreEqual(1.03f, PopMath.HoverScaleAt(1f), Tolerance);
            Color baseColor = new Color(0.4f, 0.5f, 0.6f, 0.9f);
            Color lit = PopMath.HoverGlowColor(baseColor);
            Assert.Greater(lit.r, baseColor.r);
            Assert.Greater(lit.g, baseColor.g);
            Assert.Greater(lit.b, baseColor.b);
            Assert.AreEqual(baseColor.a, lit.a, Tolerance);
            Assert.Less(lit.r - baseColor.r, 0.15f, "Parlama hafif olmalı.");
        }

        [Test]
        public void ReduceMotionCutsButtonAmplitudesAtLeastEightyPercent()
        {
            Assert.LessOrEqual(PopMath.MotionScale(true), 0.2f + Tolerance);
            float normalPress = 1f - PopMath.PressScaleAt(1f, false);
            float reducedPress = 1f - PopMath.PressScaleAt(1f, true);
            Assert.LessOrEqual(reducedPress, normalPress * 0.2f + 0.0001f);
            float normalHover = PopMath.HoverScaleAt(1f, false) - 1f;
            float reducedHover = PopMath.HoverScaleAt(1f, true) - 1f;
            Assert.LessOrEqual(reducedHover, normalHover * 0.2f + 0.0001f);
            float normalPeak = 0f;
            float reducedPeak = 0f;
            for (int i = 0; i <= 200; i++)
            {
                float t = i / 200f;
                normalPeak = Mathf.Max(normalPeak, PopMath.ReleaseScale(t, false) - 1f);
                reducedPeak = Mathf.Max(reducedPeak, PopMath.ReleaseScale(t, true) - 1f);
            }
            Assert.Greater(normalPeak, 0.05f);
            Assert.LessOrEqual(reducedPeak, normalPeak * 0.2f + 0.0001f);
        }

        // ---------------------------------------------------------------- panel

        [Test]
        public void PanelTimingsAndScaleCurvesMatchSpec()
        {
            Assert.AreEqual(0.22f, PanelTweenMath.OpenDuration, Tolerance);
            Assert.AreEqual(0.14f, PanelTweenMath.CloseDuration, Tolerance);
            Assert.AreEqual(0.9f, PanelTweenMath.OpenScale(0f), Tolerance);
            Assert.AreEqual(1f, PanelTweenMath.OpenScale(1f), Tolerance);
            float peak = 0f;
            for (int i = 0; i <= 400; i++)
                peak = Mathf.Max(peak, PanelTweenMath.OpenScale(i / 400f));
            Assert.Greater(peak, 1.001f, "Out-back açılışı hafif taşmalı.");
            Assert.Less(peak, 1.05f, "Out-back taşması abartısız kalmalı.");
            Assert.AreEqual(1f, PanelTweenMath.CloseScale(0f), Tolerance);
            Assert.AreEqual(0.95f, PanelTweenMath.CloseScale(1f), Tolerance);
        }

        [Test]
        public void PanelAlphaAndDimFade()
        {
            Assert.AreEqual(0f, PanelTweenMath.OpenAlpha(0f), Tolerance);
            Assert.AreEqual(1f, PanelTweenMath.OpenAlpha(1f), Tolerance);
            Assert.AreEqual(1f, PanelTweenMath.CloseAlpha(0f), Tolerance);
            Assert.AreEqual(0f, PanelTweenMath.CloseAlpha(1f), Tolerance);
            Assert.AreEqual(0f, PanelTweenMath.DimAlpha(0.72f, 0f), Tolerance);
            Assert.AreEqual(0.72f, PanelTweenMath.DimAlpha(0.72f, 1f), Tolerance);
            Assert.AreEqual(0.36f, PanelTweenMath.DimAlpha(0.72f, 0.5f), Tolerance);
        }

        [Test]
        public void ReduceMotionCutsPanelAmplitudesAtLeastEightyPercent()
        {
            float normalOpen = 1f - PanelTweenMath.OpenScale(0f, false);
            float reducedOpen = 1f - PanelTweenMath.OpenScale(0f, true);
            Assert.LessOrEqual(reducedOpen, normalOpen * 0.2f + 0.0001f);
            float normalClose = 1f - PanelTweenMath.CloseScale(1f, false);
            float reducedClose = 1f - PanelTweenMath.CloseScale(1f, true);
            Assert.LessOrEqual(reducedClose, normalClose * 0.2f + 0.0001f);
        }

        [Test]
        public void PanelOpeningFadeDoesNotBlockFocus()
        {
            // C5: acilis tween'i alfa 0'dan baslasa da odak kapsami hemen kurulur.
            Assert.IsFalse(PanelTweenMath.IsFocusBlockedByCanvasGroup(0f, true, true, true));
            Assert.IsFalse(PanelTweenMath.IsFocusBlockedByCanvasGroup(0.5f, true, true, true));
            // Tween disinda alfa ~0 gizli sayilir; etkilesim/raycast kapaliysa her zaman engellenir.
            Assert.IsTrue(PanelTweenMath.IsFocusBlockedByCanvasGroup(0f, true, true, false));
            Assert.IsFalse(PanelTweenMath.IsFocusBlockedByCanvasGroup(1f, true, true, false));
            Assert.IsTrue(PanelTweenMath.IsFocusBlockedByCanvasGroup(0f, false, true, true));
            Assert.IsTrue(PanelTweenMath.IsFocusBlockedByCanvasGroup(0f, true, false, true));
        }

        // ---------------------------------------------------------------- nakit sayacı

        [Test]
        public void CashCountStartsAtOldValueAndEndsExactlyAtTarget()
        {
            float duration = HudTextFormatter.CashRollDuration;
            Assert.AreEqual(100, NumericPopMath.CountAt(100, 1337, 0f, duration, false));
            Assert.AreEqual(1337, NumericPopMath.CountAt(100, 1337, duration, duration, false));
            Assert.AreEqual(1337, NumericPopMath.CountAt(100, 1337, duration * 3f, duration, false));
            Assert.AreEqual(1337, NumericPopMath.CountAt(100, 1337, 0f, 0f, false));
        }

        [Test]
        public void CashCountIsMonotonicForGainAndLoss()
        {
            float duration = HudTextFormatter.CashBigRollDuration;
            int previousGain = 200;
            int previousLoss = 1200;
            for (int i = 0; i <= 120; i++)
            {
                float elapsed = duration * i / 120f;
                int gain = NumericPopMath.CountAt(200, 1200, elapsed, duration, false);
                int loss = NumericPopMath.CountAt(1200, 200, elapsed, duration, false);
                Assert.GreaterOrEqual(gain, previousGain, "Artışta sayaç geri gitmemeli.");
                Assert.LessOrEqual(gain, 1200);
                Assert.LessOrEqual(loss, previousLoss, "Azalışta sayaç geri gitmemeli.");
                Assert.GreaterOrEqual(loss, 200);
                previousGain = gain;
                previousLoss = loss;
            }
            Assert.AreEqual(1200, previousGain);
            Assert.AreEqual(200, previousLoss);
        }

        [Test]
        public void CashCountShowsTargetOnFirstFrameWithReduceMotion()
        {
            float duration = HudTextFormatter.CashRollDuration;
            Assert.AreEqual(900, NumericPopMath.CountAt(100, 900, 0f, duration, true));
            Assert.AreEqual(100, NumericPopMath.CountAt(900, 100, 0f, duration, true));
        }

        [Test]
        public void CashCountContinuesFromShownValueWhenNewTargetArrives()
        {
            float duration = HudTextFormatter.CashRollDuration;
            int shown = NumericPopMath.CountAt(0, 1000, duration * 0.3f, duration, false);
            Assert.Greater(shown, 0);
            Assert.Less(shown, 1000);
            // Para azaldı: yeni sayım ekrandaki değerden başlar, sıçramaz.
            Assert.AreEqual(shown, NumericPopMath.CountAt(shown, 100, 0f, duration, false));
            Assert.AreEqual(100, NumericPopMath.CountAt(shown, 100, duration, duration, false));
        }

        [Test]
        public void CashCountDoesNotRestartForSameTarget()
        {
            Assert.IsTrue(NumericPopMath.IsSameCount(true, 500, 500));
            Assert.IsFalse(NumericPopMath.IsSameCount(true, 500, 600));
            Assert.IsFalse(NumericPopMath.IsSameCount(false, 500, 500));
        }

        // ---------------------------------------------------------------- ekran

        [Test]
        public void BigWinShakeAndFlashMatchSpec()
        {
            Assert.AreEqual(0.18f, ScreenJuiceMath.ShakeDuration, Tolerance);
            Assert.AreEqual(6f, ScreenJuiceMath.ShakeAmplitude(false), Tolerance);
            Assert.AreEqual(0.2f, ScreenJuiceMath.FlashDuration, Tolerance);
            Assert.AreEqual(0.25f, ScreenJuiceMath.FlashAlpha(0f, false), Tolerance);
            Assert.AreEqual(0f, ScreenJuiceMath.FlashAlpha(1f, false), Tolerance);
            float prev = ScreenJuiceMath.FlashAlpha(0f, false);
            for (int i = 1; i <= 20; i++)
            {
                float a = ScreenJuiceMath.FlashAlpha(i / 20f, false);
                Assert.LessOrEqual(a, prev + Tolerance, "Flaş tek yönlü sönmeli.");
                prev = a;
            }
            float peakShake = 0f;
            for (int i = 0; i <= 200; i++)
                peakShake = Mathf.Max(peakShake, Mathf.Abs(ScreenJuiceMath.ShakeOffset(i / 200f, false)));
            Assert.Greater(peakShake, 1f, "Sarsıntı görünür olmalı.");
            Assert.LessOrEqual(peakShake, 6f + Tolerance, "Sarsıntı 6 px'i aşmamalı.");
            Assert.AreEqual(0f, ScreenJuiceMath.ShakeOffset(0f, false), Tolerance);
            Assert.AreEqual(0f, ScreenJuiceMath.ShakeOffset(1f, false), Tolerance);
        }

        [Test]
        public void LossVignettePulsesBriefly()
        {
            Assert.AreEqual(0f, ScreenJuiceMath.LossVignetteAlpha(0f, false), Tolerance);
            Assert.AreEqual(0f, ScreenJuiceMath.LossVignetteAlpha(1f, false), Tolerance);
            Assert.AreEqual(ScreenJuiceMath.LossVignettePeakAlpha, ScreenJuiceMath.LossVignetteAlpha(0.5f, false), Tolerance);
            Assert.LessOrEqual(ScreenJuiceMath.LossVignetteDuration, 0.35f, "Kayıp nabzı çok kısa olmalı.");
            Assert.Greater(ScreenJuiceMath.LossVignetteAlpha(0.25f, false), 0f);
            Assert.Greater(ScreenJuiceMath.LossVignetteAlpha(0.75f, false), 0f);
        }

        [Test]
        public void ReduceMotionCutsScreenAmplitudesAtLeastEightyPercent()
        {
            Assert.LessOrEqual(ScreenJuiceMath.ShakeAmplitude(true), 6f * 0.2f + 0.0001f);
            Assert.LessOrEqual(ScreenJuiceMath.FlashAlpha(0f, true), 0.25f * 0.2f + 0.0001f);
            Assert.LessOrEqual(ScreenJuiceMath.LossVignetteAlpha(0.5f, true),
                ScreenJuiceMath.LossVignetteAlpha(0.5f, false) * 0.2f + 0.0001f);
        }
    }
}
