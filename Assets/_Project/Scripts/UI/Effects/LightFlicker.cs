using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HouseEdge.UI
{
    /// <summary>Lamba titreme türü: sıcak ampul, neon patlaması, aplik.</summary>
    public enum FlickerMode
    {
        Steady = 0,
        BulbWarm = 1,
        NeonBurst = 2,
        SconceGlow = 3
    }

    /// <summary>
    /// Saf titreme eğrisi: ampul ±%6 yavaş salınım, neon 3–5 sn'de bir 0.08 sn'lik
    /// %15'lik düşüş (rastgele atlanan döngülerle) + ince hum. Sonuç her zaman pozitif
    /// bir çarpan (1 = taban yoğunluk) döndürür; UnityEngine çağrısı yapmaz.
    /// </summary>
    public static class FlickerMath
    {
        public const float NeonDipFraction = 0.15f;
        public const float NeonBurstDuration = 0.08f;
        public const float NeonPeriodMin = 3f;
        public const float NeonPeriodMax = 5f;
        public const float NeonBurstChance = 0.65f;

        public static float Evaluate(FlickerMode mode, float time, float seed, float amplitude)
        {
            return Evaluate(mode, time, seed, amplitude, false);
        }

        /// <summary>
        /// A11Y18-07: reduceMotion acikken titreme kapanir ve sabit 1 doner
        /// (LightFlicker bileseni de bu yollu kullanir).
        /// </summary>
        public static float Evaluate(FlickerMode mode, float time, float seed, float amplitude, bool reduceMotion)
        {
            if (reduceMotion) return 1f;
            float amp = Math.Abs(amplitude);
            switch (mode)
            {
                case FlickerMode.BulbWarm:
                {
                    double t = time;
                    double s = seed;
                    double wave = 0.65 * Math.Sin(t * 2.4 + s) + 0.35 * Math.Sin(t * 5.9 + s * 1.73);
                    return (float)(1.0 + amp * wave);
                }
                case FlickerMode.NeonBurst:
                {
                    double t = Math.Max(0f, time);
                    double s = Math.Abs(seed);
                    double period = NeonPeriodMin + 1.0 * (0.5 + 0.5 * Math.Sin(s));
                    if (period > NeonPeriodMax) period = NeonPeriodMax;
                    if (period < NeonPeriodMin) period = NeonPeriodMin;
                    double phase = s % period;
                    double shifted = t + phase;
                    double local = shifted % period;
                    long cycle = (long)Math.Floor(shifted / period);
                    double hum = 1.0 + 0.02 * Math.Sin(t * 18.0 + s);
                    double dip = 0.0;
                    if (local < NeonBurstDuration && Hash01(cycle, seed) < NeonBurstChance)
                    {
                        double envelope = Math.Sin(Math.PI * (local / NeonBurstDuration));
                        dip = NeonDipFraction * envelope;
                    }
                    return (float)(hum * (1.0 - dip));
                }
                case FlickerMode.SconceGlow:
                {
                    double t = time;
                    double s = seed;
                    return (float)(1.0 + amp * Math.Sin(t * 1.2 + s) * 0.85);
                }
                default:
                    return 1f;
            }
        }

        /// <summary>Deterministik [0,1) karma; aynı döngü+tohum her karede aynı sonucu verir.</summary>
        public static float Hash01(long cycle, float seed)
        {
            unchecked
            {
                ulong x = (ulong)cycle * 0x9E3779B97F4A7C15UL;
                int seedBits = BitConverter.ToInt32(BitConverter.GetBytes(seed), 0);
                x ^= (ulong)(uint)seedBits * 0xBF58476D1CE4E5B9UL;
                x ^= x >> 30;
                x *= 0xBF58476D1CE4E5B9UL;
                x ^= x >> 27;
                x *= 0x94D049BB133111EBUL;
                x ^= x >> 31;
                return (float)((x & 0xFFFFFF) / 16777216.0);
            }
        }
    }

    /// <summary>
    /// Light2D yoğunluğunu (ve varsa arkasındaki glow sprite alfasını) FlickerMath ile
    /// sürer. TierLightRig nokta ışıklarına Configure ile eklenir; kendi başına da
    /// (Inspector'da hedef atanarak) kullanılabilir.
    /// </summary>
    public class LightFlicker : MonoBehaviour
    {
        [SerializeField] private Light2D targetLight;
        [SerializeField] private SpriteRenderer glowRenderer;
        [SerializeField] private FlickerMode mode = FlickerMode.BulbWarm;
        [SerializeField] private float amplitude = 0.06f;
        [SerializeField] private float speed = 1f;
        [SerializeField] private float seed = 0f;
        [SerializeField] private Color glowTint = Color.white;

        private float _baseIntensity = 1f;
        private float _baseGlowAlpha = 0.35f;
        private Vector3 _baseGlowScale = Vector3.one;
        private float _timeOffset;
        private bool _configured;

        public FlickerMode Mode { get { return mode; } }

        private void Awake()
        {
            if (targetLight == null) targetLight = GetComponent<Light2D>();
            if (!_configured) CaptureDefaults();
        }

        public void Configure(Light2D light, SpriteRenderer glow, FlickerMode flickerMode, float flickerAmplitude,
            float flickerSpeed, float flickerSeed, Color tint, float baseIntensity, float baseGlowAlpha)
        {
            targetLight = light;
            glowRenderer = glow;
            mode = flickerMode;
            amplitude = flickerAmplitude;
            speed = flickerSpeed;
            seed = flickerSeed;
            glowTint = tint;
            _baseIntensity = baseIntensity;
            _baseGlowAlpha = baseGlowAlpha;
            _baseGlowScale = glow != null ? glow.transform.localScale : Vector3.one;
            _timeOffset = 0f;
            _configured = true;
            Apply(FlickerMath.Evaluate(mode, 0f, seed, amplitude));
        }

        private void CaptureDefaults()
        {
            if (targetLight != null) _baseIntensity = targetLight.intensity;
            if (glowRenderer != null)
            {
                _baseGlowAlpha = glowRenderer.color.a;
                glowTint = glowRenderer.color;
                _baseGlowScale = glowRenderer.transform.localScale;
            }
            _timeOffset = Mathf.Abs(seed) * 0.61f;
        }

        private void OnEnable()
        {
            if (!_configured) CaptureDefaults();
        }

        private void Update()
        {
            float time = (Time.time + _timeOffset) * Mathf.Max(0.01f, speed);
            float multiplier = FlickerMath.Evaluate(mode, time, seed, amplitude, A11ySettings.ReduceMotion);
            Apply(multiplier);
        }

        private void Apply(float multiplier)
        {
            if (targetLight != null) targetLight.intensity = Mathf.Max(0f, _baseIntensity * multiplier);
            if (glowRenderer != null)
            {
                // Glow alfası taban değerin üstüne çıkmaz (üst sınır = _baseGlowAlpha);
                // titreme yalnız aşağı doğru nefes alır, parlak tepe klip yapmaz.
                float alpha = Mathf.Clamp(_baseGlowAlpha * Mathf.Lerp(1f, multiplier, 0.75f),
                    0f, Mathf.Max(0f, _baseGlowAlpha));
                glowRenderer.color = new Color(glowTint.r, glowTint.g, glowTint.b, alpha);
                float pulse = Mathf.Lerp(0.97f, 1f, Mathf.Clamp01(multiplier));
                glowRenderer.transform.localScale = new Vector3(_baseGlowScale.x * pulse, _baseGlowScale.y * pulse, 1f);
            }
        }

        /// <summary>Saf örnekleme (test/araçlar için): verilen zamanda çarpan.</summary>
        public static float SampleAt(FlickerMode mode, float time, float seed, float amplitude)
        {
            return FlickerMath.Evaluate(mode, time, seed, amplitude);
        }
    }
}
