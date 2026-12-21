using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// HE-48 (M11a): UiJuice süre/ölçek sabitlerini belgelenen değerlere sabitler, mevcut bileşenlerin
    /// (PopMath, PanelTweenMath) aynı kaynaktan okuduğunu doğrular ve Reduce Motion açıkken çağrıların
    /// hedefi anında son duruma getirdiğini (tween başlatmadığını) kontrol eder.
    /// Saf C# sabitleri ve geçici GameObject kullanır; sahne/SO gerekmez.
    /// </summary>
    public class UiJuiceTests
    {
        private const float Tol = 0.0001f;
        private bool _previousReduceMotion;
        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            _previousReduceMotion = A11ySettings.ReduceMotion;
        }

        [TearDown]
        public void TearDown()
        {
            A11ySettings.ReduceMotion = _previousReduceMotion;
            if (_go != null) Object.DestroyImmediate(_go);
            _go = null;
        }

        [Test]
        public void ButtonConstants_MatchDocumentedValues()
        {
            Assert.AreEqual(0.92f, UiJuice.ButtonPressScale, Tol);
            Assert.AreEqual(0.06f, UiJuice.ButtonPressDuration, Tol);
            Assert.AreEqual(1.06f, UiJuice.ButtonReleasePeakScale, Tol);
            Assert.AreEqual(0.18f, UiJuice.ButtonReleaseDuration, Tol);
            Assert.AreEqual(1.03f, UiJuice.ButtonHoverScale, Tol);
            Assert.AreEqual(0.12f, UiJuice.ButtonHoverDuration, Tol);
            Assert.AreEqual(0.14f, UiJuice.ButtonHoverLighten, Tol);
            Assert.AreEqual(6.68f, UiJuice.ButtonReleaseBackOvershoot, Tol);
            Assert.AreEqual(0.2f, UiJuice.MotionReduceScale, Tol);
        }

        [Test]
        public void PanelAndPopConstants_MatchDocumentedValues()
        {
            Assert.AreEqual(0.22f, UiJuice.PanelOpenDuration, Tol);
            Assert.AreEqual(0.14f, UiJuice.PanelCloseDuration, Tol);
            Assert.AreEqual(0.9f, UiJuice.PanelOpenFromScale, Tol);
            Assert.AreEqual(0.95f, UiJuice.PanelCloseToScale, Tol);
            Assert.AreEqual(1.70158f, UiJuice.OutBackOvershoot, Tol);
            Assert.AreEqual(0.15f, UiJuice.CashPopAmplitude, Tol);
            Assert.AreEqual(0.2f, UiJuice.CashPopDuration, Tol);
            Assert.AreEqual(0.98f, UiJuice.PanelIntroFromScale, Tol);
            Assert.AreEqual(0.18f, UiJuice.PanelIntroDuration, Tol);
        }

        [Test]
        public void CardLiftConstants_MatchDocumentedValues()
        {
            Assert.AreEqual(3f, UiJuice.CardLiftPixels, Tol);
            Assert.AreEqual(UiJuice.ButtonHoverDuration, UiJuice.CardLiftDuration, Tol);
            Assert.AreEqual(16f, UiJuice.CardLiftBlendSpeed, Tol);
            Assert.AreEqual(18f, UiJuice.CardScaleBlendSpeed, Tol);
            Assert.AreEqual(0.18f, UiJuice.CardPopDuration, Tol);
        }

        [Test]
        public void ExistingComponents_ReadTheSameConstants()
        {
            Assert.AreEqual(UiJuice.ButtonPressScale, PopMath.ButtonPressScale, 0f);
            Assert.AreEqual(UiJuice.ButtonPressDuration, PopMath.ButtonPressDuration, 0f);
            Assert.AreEqual(UiJuice.ButtonReleasePeakScale, PopMath.ButtonReleasePeakScale, 0f);
            Assert.AreEqual(UiJuice.ButtonReleaseDuration, PopMath.ButtonReleaseDuration, 0f);
            Assert.AreEqual(UiJuice.ButtonHoverScale, PopMath.ButtonHoverScale, 0f);
            Assert.AreEqual(UiJuice.ButtonHoverDuration, PopMath.ButtonHoverDuration, 0f);
            Assert.AreEqual(UiJuice.ButtonHoverLighten, PopMath.ButtonHoverLighten, 0f);
            Assert.AreEqual(UiJuice.ButtonReleaseBackOvershoot, PopMath.ReleaseBackOvershoot, 0f);
            Assert.AreEqual(UiJuice.MotionReduceScale, PopMath.MotionReduceScale, 0f);
            Assert.AreEqual(UiJuice.CashPopAmplitude, PopMath.CashPopAmplitude, 0f);
            Assert.AreEqual(UiJuice.CashPopDuration, PopMath.CashPopDuration, 0f);
            Assert.AreEqual(UiJuice.PanelIntroFromScale, PopMath.PanelIntroFromScale, 0f);
            Assert.AreEqual(UiJuice.PanelIntroDuration, PopMath.PanelIntroDuration, 0f);
            Assert.AreEqual(UiJuice.PanelOpenDuration, PanelTweenMath.OpenDuration, 0f);
            Assert.AreEqual(UiJuice.PanelCloseDuration, PanelTweenMath.CloseDuration, 0f);
            Assert.AreEqual(UiJuice.PanelOpenFromScale, PanelTweenMath.OpenFromScale, 0f);
            Assert.AreEqual(UiJuice.PanelCloseToScale, PanelTweenMath.CloseToScale, 0f);
            Assert.AreEqual(UiJuice.OutBackOvershoot, PanelTweenMath.OutBackOvershoot, 0f);
            Assert.AreEqual(UiJuice.MotionReduceScale, PanelTweenMath.ReduceMotionScale, 0f);
        }

        [Test]
        public void ReduceMotion_ButtonPress_SnapsToRestScale_WithoutTween()
        {
            A11ySettings.ReduceMotion = true;
            _go = new GameObject("juice_btn");
            _go.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            var rest = new Vector3(1.2f, 1.2f, 1f);
            var tween = UiJuice.ButtonPress(_go.transform, rest);
            Assert.AreEqual(rest, _go.transform.localScale);
            Assert.IsFalse(tween.isAlive, "Reduce Motion açıkken tween başlamamalı");
        }

        [Test]
        public void ReduceMotion_PopIn_SnapsToRestScale_WithoutTween()
        {
            A11ySettings.ReduceMotion = true;
            _go = new GameObject("juice_pop");
            _go.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            var tween = UiJuice.PopIn(_go.transform, Vector3.one);
            Assert.AreEqual(Vector3.one, _go.transform.localScale);
            Assert.IsFalse(tween.isAlive);
        }

        [Test]
        public void ReduceMotion_CardLift_SnapsToLiftedAndBackToBase()
        {
            A11ySettings.ReduceMotion = true;
            _go = new GameObject("juice_card", typeof(RectTransform));
            var rect = (RectTransform)_go.transform;
            rect.anchoredPosition = new Vector2(10f, 100f);
            var up = UiJuice.CardLift(rect, 100f, true);
            Assert.AreEqual(100f + UiJuice.CardLiftPixels, rect.anchoredPosition.y, Tol);
            Assert.AreEqual(10f, rect.anchoredPosition.x, Tol);
            Assert.IsFalse(up.isAlive);
            UiJuice.CardLift(rect, 100f, false);
            Assert.AreEqual(100f, rect.anchoredPosition.y, Tol);
        }

        [Test]
        public void RestScale_IsRecordedOnFirstCall_NotMidTweenScale()
        {
            _go = new GameObject("juice_rest");
            _go.transform.localScale = new Vector3(2f, 2f, 1f);
            Assert.AreEqual(new Vector3(2f, 2f, 1f), UiJuice.ResolveRestScale(_go.transform));
            // Yarım kalmış tween ölçeği küçültmüş olsun (hızlı tekrar tıklama).
            _go.transform.localScale = new Vector3(1.84f, 1.84f, 1f);
            Assert.AreEqual(new Vector3(2f, 2f, 1f), UiJuice.ResolveRestScale(_go.transform),
                "Taban ölçek ilk çağrıda sabitlenmeli");
            UiJuice.ForgetRestScale(_go.transform);
            Assert.AreEqual(new Vector3(1.84f, 1.84f, 1f), UiJuice.ResolveRestScale(_go.transform));
        }

        [Test]
        public void RapidButtonPress_DoesNotShrinkButtonPermanently()
        {
            A11ySettings.ReduceMotion = true;
            _go = new GameObject("juice_rapid");
            _go.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            UiJuice.ButtonPress(_go.transform);
            for (int i = 0; i < 5; i++)
            {
                // Her tıklama arasında önceki basışın ortasında kalmış ölçek simüle edilir.
                _go.transform.localScale = new Vector3(1.5f, 1.5f, 1f) * UiJuice.ButtonPressScale;
                UiJuice.ButtonPress(_go.transform);
                Assert.AreEqual(1.5f, _go.transform.localScale.x, Tol, "tıklama " + i);
            }
        }

        [Test]
        public void RapidPopIn_DoesNotCompoundShrink()
        {
            A11ySettings.ReduceMotion = true;
            _go = new GameObject("juice_rapidpop");
            _go.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            UiJuice.PopIn(_go.transform);
            for (int i = 0; i < 5; i++)
            {
                _go.transform.localScale = new Vector3(1.5f, 1.5f, 1f) * UiJuice.PanelOpenFromScale;
                UiJuice.PopIn(_go.transform);
                Assert.AreEqual(1.5f, _go.transform.localScale.x, Tol, "çağrı " + i);
            }
        }

        [Test]
        public void NullTargets_AreSafe()
        {
            Assert.DoesNotThrow(() => UiJuice.ButtonPress(null));
            Assert.DoesNotThrow(() => UiJuice.PopIn(null));
            Assert.DoesNotThrow(() => UiJuice.CardLift(null, 0f, true));
        }
    }
}
