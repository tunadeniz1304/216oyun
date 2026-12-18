using System;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Vinyet saf hesabı: taban yoğunluk 0.28, hafif nefes nabzı (±%4, 6.5 sn),
    /// radyal alfa dağılımı (merkez şeffaf → köşe koyu). Post-process volume
    /// çalışmasa da görüntüyü garanti eden uGUI kaplama bu eğriyi kullanır.
    /// </summary>
    public static class VignetteMath
    {
        public const float DefaultStrength = 0.28f;
        public const float PulseAmplitude = 0.04f;
        public const float PulsePeriod = 6.5f;
        public const float InnerRadius = 0.45f;
        public const float OuterRadius = 1.0f;

        public static float StrengthAt(float baseStrength, float time)
        {
            return StrengthAt(baseStrength, time, false);
        }

        /// <summary>A11Y18-07: reduceMotion acikken nabiz kapanir, sabit taban doner.</summary>
        public static float StrengthAt(float baseStrength, float time, bool reduceMotion)
        {
            if (reduceMotion)
            {
                float steady = baseStrength;
                if (steady < 0f) steady = 0f;
                if (steady > 1f) steady = 1f;
                return steady;
            }
            double pulse = 1.0 + PulseAmplitude * Math.Sin(2.0 * Math.PI * time / PulsePeriod);
            double value = baseStrength * pulse;
            if (value < 0.0) value = 0.0;
            if (value > 1.0) value = 1.0;
            return (float)value;
        }

        /// <summary>0 (merkez) → 1 (köşe) normalize yarıçapta vinyet alfası.</summary>
        public static float RadialAlpha(float normalizedRadius)
        {
            if (float.IsNaN(normalizedRadius) || normalizedRadius <= InnerRadius) return 0f;
            double t = (normalizedRadius - InnerRadius) / (OuterRadius - InnerRadius);
            if (t > 1.0) t = 1.0;
            return (float)(t * t * (3.0 - 2.0 * t));
        }
    }

    /// <summary>
    /// Tam ekran koyu vinyet kaplaması (uGUI Image; ui_vignette_a sprite'ı yoksa
    /// çalışma anında yumuşak radyal doku üretir). HUD panellerinin arkasında
    /// (canvas ilk çocukları) durur; Screen Space Overlay canvas Light2D'den etkilenmez.
    /// </summary>
    public class ScreenVignette : MonoBehaviour
    {
        [SerializeField] private Image vignetteImage;
        [SerializeField] private float strength = VignetteMath.DefaultStrength;
        [SerializeField] private bool animatePulse = true;
        [SerializeField] private float fadeInSeconds = 0.6f;
        [SerializeField] private Color vignetteColor = new Color(0.039f, 0.055f, 0.102f, 1f); // #0A0E1A

        private float _elapsed;
        private Sprite _runtimeSprite;

        public float CurrentAlpha { get; private set; }

        private void Awake()
        {
            if (vignetteImage == null) vignetteImage = GetComponent<Image>();
            if (vignetteImage != null && vignetteImage.sprite == null) vignetteImage.sprite = BuildRuntimeVignetteSprite();
        }

        private void OnEnable()
        {
            _elapsed = 0f;
            Apply(0f);
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            float fade = fadeInSeconds <= 0f ? 1f : Mathf.Clamp01(_elapsed / fadeInSeconds);
            bool pulse = animatePulse && !A11ySettings.ReduceMotion;
            float s = pulse ? VignetteMath.StrengthAt(strength, Time.unscaledTime) : strength;
            Apply(s * fade);
        }

        private void Apply(float alpha)
        {
            CurrentAlpha = Mathf.Clamp01(alpha);
            if (vignetteImage == null) return;
            vignetteImage.color = new Color(vignetteColor.r, vignetteColor.g, vignetteColor.b, CurrentAlpha);
        }

        private Sprite BuildRuntimeVignetteSprite()
        {
            if (_runtimeSprite != null) return _runtimeSprite;
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Sqrt(2f);
                    float a = VignetteMath.RadialAlpha(d);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            texture.Apply();
            _runtimeSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _runtimeSprite;
        }
    }
}
