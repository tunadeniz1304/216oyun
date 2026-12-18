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
        public const float CashPopAmplitude = 0.15f;
        public const float CashPopDuration = 0.2f;
        public const float PanelIntroFromScale = 0.98f;
        public const float PanelIntroDuration = 0.18f;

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
