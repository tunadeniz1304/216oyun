using System;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// "Juice" eğrileri (AD-20): para kapsülü pop (1.0 → 1.15 → 1.0, 0.2 sn),
    /// panel açılışı (ölçek 0.98 → 1.0, alfa 0 → 1, 0.18 sn), sönümlü sarsıntı.
    /// UnityEngine çağrısı yapmaz (saf).
    /// </summary>
    public static class PopMath
    {
        public const float CashPopAmplitude = UiJuice.CashPopAmplitude;
        public const float CashPopDuration = UiJuice.CashPopDuration;
        public const float PanelIntroFromScale = UiJuice.PanelIntroFromScale;
        public const float PanelIntroDuration = UiJuice.PanelIntroDuration;

        // C5 geri bildirim kalıpları (UiPressPop / PrimeTween bu sabitleri kullanır).
        // Reduce Motion açıkken hareket genliği en az %80 azalır (kalan %20).
        public const float MotionReduceScale = UiJuice.MotionReduceScale;
        public const float ButtonPressScale = UiJuice.ButtonPressScale;
        public const float ButtonPressDuration = UiJuice.ButtonPressDuration;
        public const float ButtonReleasePeakScale = UiJuice.ButtonReleasePeakScale;
        public const float ButtonReleaseDuration = UiJuice.ButtonReleaseDuration;
        public const float ButtonHoverScale = UiJuice.ButtonHoverScale;
        public const float ButtonHoverDuration = UiJuice.ButtonHoverDuration;
        public const float ButtonHoverLighten = UiJuice.ButtonHoverLighten;
        // OutBack sabiti: 0.92 → 1.0 salınımında tepe tam 1.06 olacak şekilde seçildi.
        public const float ReleaseBackOvershoot = UiJuice.ButtonReleaseBackOvershoot;

        public static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        public static float EaseOutCubic(float t)
        {
            double u = 1.0 - Clamp01(t);
            return (float)(1.0 - u * u * u);
        }

        /// <summary>0→1 ilerlemede 1 → (1+amplitudesi) → 1 tepe eğrisi.</summary>
        public static float ScalePulse(float progress01, float amplitude = CashPopAmplitude)
        {
            if (progress01 <= 0f || progress01 >= 1f) return 1f;
            return (float)(1.0 + amplitude * Math.Sin(Math.PI * progress01));
        }

        /// <summary>Panel açılış ölçeği: 0.98 → 1.0 (ease-out).</summary>
        public static float PanelIntroScale(float progress01)
        {
            return (float)(PanelIntroFromScale + (1.0 - PanelIntroFromScale) * EaseOutCubic(progress01));
        }

        /// <summary>Sönümlü sarsıntı (piksel): genlik (1-t)^2 * sin(2π*3.5*t).</summary>
        public static float ShakeOffset(float progress01, float amplitudePixels)
        {
            if (progress01 <= 0f || progress01 >= 1f) return 0f;
            double decay = (1.0 - progress01) * (1.0 - progress01);
            return (float)(amplitudePixels * decay * Math.Sin(2.0 * Math.PI * 3.5 * progress01));
        }

        /// <summary>Reduce Motion çarpanı: açıkken genlik %20'ye düşer (%80 azalma).</summary>
        public static float MotionScale(bool reduceMotion)
        {
            return reduceMotion ? MotionReduceScale : 1f;
        }

        /// <summary>Standart OutBack eğrisi: 0→1 (ara tepe 1'in üstünde), t=0'da 0, t=1'de 1.</summary>
        public static float EaseOutBack(float progress01, float overshoot = 1.70158f)
        {
            double t = Clamp01(progress01);
            double u = 1.0 - t;
            double c1 = overshoot;
            double c3 = c1 + 1.0;
            return (float)(1.0 - c3 * u * u * u + c1 * u * u);
        }

        /// <summary>Basış eğrisi: 1.0 → 0.92 (60 ms, ease-out).</summary>
        public static float PressScaleAt(float progress01, bool reduceMotion = false)
        {
            float depth = (1f - ButtonPressScale) * MotionScale(reduceMotion);
            return 1f - depth * EaseOutCubic(progress01);
        }

        /// <summary>
        /// Bırakış eğrisi: 0.92 başlar, 1.06 tepesine zıplar, 1.0'a oturur (180 ms, back-out).
        /// OutBack'in 1'in altına inen salınımı kullanılır; Reduce Motion'da genlik %20.
        /// </summary>
        public static float ReleaseScale(float progress01, bool reduceMotion = false)
        {
            float depth = (1f - ButtonPressScale) * MotionScale(reduceMotion);
            float back = 1f - EaseOutBack(progress01, ReleaseBackOvershoot);
            return 1f - depth * back;
        }

        /// <summary>Hover ölçeği: 1.0 → 1.03 (ease-out).</summary>
        public static float HoverScaleAt(float progress01, bool reduceMotion = false)
        {
            float lift = (ButtonHoverScale - 1f) * MotionScale(reduceMotion);
            return 1f + lift * EaseOutCubic(progress01);
        }

        /// <summary>Hover hafif parlama: taban rengi beyaza doğru kısmen açar (alfa korunur).</summary>
        public static Color HoverGlowColor(Color baseColor, float amount = ButtonHoverLighten)
        {
            float k = Clamp01(amount);
            return new Color(
                baseColor.r + (1f - baseColor.r) * k,
                baseColor.g + (1f - baseColor.g) * k,
                baseColor.b + (1f - baseColor.b) * k,
                baseColor.a);
        }
    }

    /// <summary>
    /// UI öğesine tek seferlik pop / panel açılış (ölçek + CanvasGroup alfa) / sarsıntı
    /// tween'i uygular. Temel ölçek Awake'te saklanır; unscaled zaman kullanır.
    /// NumericPop para değişiminde PlayPulse çağırır; paneller playOnEnable ile açılır.
    /// </summary>
    public class UiPopTween : MonoBehaviour
    {
        [SerializeField] private bool playOnEnable;
        [SerializeField] private bool fadeInOnEnable;
        [SerializeField] private float pulseAmplitude = PopMath.CashPopAmplitude;
        [SerializeField] private float pulseDuration = PopMath.CashPopDuration;
        [SerializeField] private float fadeDuration = PopMath.PanelIntroDuration;
        [SerializeField] private bool useUnscaledTime = true;

        private Vector3 _baseScale = Vector3.one;
        private Vector3 _basePosition;
        private CanvasGroup _canvasGroup;
        private bool _pulseActive;
        private float _pulseElapsed;
        private bool _introActive;
        private float _introElapsed;
        private bool _shakeActive;
        private float _shakeElapsed;
        private float _shakeAmplitude;
        private float _shakeDuration = 0.18f;
        private bool _captured;

        private void Awake()
        {
            Capture();
        }

        private void OnEnable()
        {
            if (!_captured) Capture();
            if (playOnEnable)
            {
                if (fadeInOnEnable) PlayPanelIntro(); else PlayPulse();
            }
        }

        private void OnDisable()
        {
            bool wasShaking = _shakeActive;
            _pulseActive = false;
            _introActive = false;
            _shakeActive = false;
            if (_captured)
            {
                transform.localScale = _baseScale;
                if (wasShaking) transform.localPosition = _basePosition;
                if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            }
        }

        private void Capture()
        {
            _baseScale = transform.localScale;
            _basePosition = transform.localPosition;
            _canvasGroup = GetComponent<CanvasGroup>();
            _captured = true;
        }

        /// <summary>1.0 → 1.15 → 1.0 pop (varsayılan 0.2 sn).</summary>
        public void PlayPulse(float amplitude = -1f, float duration = -1f)
        {
            if (A11ySettings.ReduceMotion) return;
            if (!_captured) Capture();
            if (amplitude >= 0f) pulseAmplitude = amplitude;
            if (duration > 0f) pulseDuration = duration;
            _pulseActive = true;
            _pulseElapsed = 0f;
        }

        /// <summary>Panel/modal açılışı: ölçek 0.98 → 1.0 + alfa 0 → 1 (0.18 sn).</summary>
        public void PlayPanelIntro(float duration = -1f, bool fade = true)
        {
            if (A11ySettings.ReduceMotion)
            {
                if (!_captured) Capture();
                transform.localScale = _baseScale;
                if (_canvasGroup != null) _canvasGroup.alpha = 1f;
                _introActive = false;
                return;
            }
            if (!_captured) Capture();
            _introActive = true;
            _introElapsed = 0f;
            if (duration > 0f) fadeDuration = duration;
            if (fade)
            {
                if (_canvasGroup == null) _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
                _canvasGroup.alpha = 0f;
            }
            transform.localScale = _baseScale * PopMath.PanelIntroFromScale;
        }

        /// <summary>CAUGHT! / baskın sarsıntısı: genlik piksel, süre sn.</summary>
        public void PlayShake(float amplitudePixels, float durationSeconds = 0.18f)
        {
            if (A11ySettings.ReduceMotion) return;
            if (!_captured) Capture();
            _basePosition = transform.localPosition;
            _shakeAmplitude = amplitudePixels;
            _shakeDuration = Mathf.Max(0.01f, durationSeconds);
            _shakeElapsed = 0f;
            _shakeActive = true;
        }

        private void Update()
        {
            if (A11ySettings.ReduceMotion)
            {
                if (_introActive || _pulseActive || _shakeActive)
                {
                    _introActive = false;
                    _pulseActive = false;
                    _shakeActive = false;
                    if (_captured)
                    {
                        transform.localScale = _baseScale;
                        transform.localPosition = _basePosition;
                    }
                    if (_canvasGroup != null) _canvasGroup.alpha = 1f;
                }
                return;
            }
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

            if (_introActive)
            {
                _introElapsed += dt;
                float p = PopMath.Clamp01(_introElapsed / Mathf.Max(0.01f, fadeDuration));
                float eased = PopMath.EaseOutCubic(p);
                float scale = PopMath.PanelIntroScale(p);
                transform.localScale = _baseScale * scale;
                if (_canvasGroup != null) _canvasGroup.alpha = eased;
                if (p >= 1f)
                {
                    _introActive = false;
                    if (_canvasGroup != null) _canvasGroup.alpha = 1f;
                    transform.localScale = _baseScale;
                }
            }

            if (_pulseActive)
            {
                _pulseElapsed += dt;
                float p = PopMath.Clamp01(_pulseElapsed / Mathf.Max(0.01f, pulseDuration));
                float scale = PopMath.ScalePulse(p, pulseAmplitude);
                transform.localScale = new Vector3(_baseScale.x * scale, _baseScale.y * scale, _baseScale.z);
                if (p >= 1f)
                {
                    _pulseActive = false;
                    transform.localScale = _baseScale;
                }
            }

            if (_shakeActive)
            {
                _shakeElapsed += dt;
                float p = PopMath.Clamp01(_shakeElapsed / _shakeDuration);
                float offset = PopMath.ShakeOffset(p, _shakeAmplitude);
                float p2 = PopMath.Clamp01(p + 0.12f);
                float offset2 = PopMath.ShakeOffset(p2, _shakeAmplitude * 0.6f);
                transform.localPosition = _basePosition + new Vector3(offset, offset2, 0f);
                if (p >= 1f)
                {
                    _shakeActive = false;
                    transform.localPosition = _basePosition;
                }
            }
        }

        public static UiPopTween Ensure(GameObject target)
        {
            if (target == null) return null;
            UiPopTween tween = target.GetComponent<UiPopTween>();
            if (tween == null) tween = target.AddComponent<UiPopTween>();
            return tween;
        }

        public static void Pulse(GameObject target)
        {
            UiPopTween tween = Ensure(target);
            if (tween != null) tween.PlayPulse();
        }
    }
}
