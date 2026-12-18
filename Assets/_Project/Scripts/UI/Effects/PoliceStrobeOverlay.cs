using System;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Isı → polis strobu saf hesabı (MASTER "Görsel stil", AD-19):
    /// Heat &lt;= 60 → yok; 60..100 arası kenar parlaması en fazla 0.30 alfa;
    /// kırmızı sağ kenar ve mavi-mor sol kenar 0.55 Hz'de 180° zıt fazda;
    /// Heat &gt;= 85 ek kırmızı vinyet 0.12. UnityEngine çağrısı yapmaz.
    /// </summary>
    public static class HeatStrobe
    {
        public const float Threshold = 60f;
        public const float MaxHeat = 100f;
        public const float MaxEdgeAlpha = 0.30f;
        public const float FrequencyHz = 0.55f;
        public const float HighHeatThreshold = 85f;
        public const float HighHeatVignetteAlpha = 0.12f;

        /// <summary>Kenar parlaması tepe alfası: InverseLerp(60, 100, Heat) * 0.30.</summary>
        public static float EdgeIntensity(float heat)
        {
            if (float.IsNaN(heat) || heat <= Threshold) return 0f;
            double t = (heat - Threshold) / (MaxHeat - Threshold);
            if (t > 1.0) t = 1.0;
            if (t < 0.0) t = 0.0;
            return (float)(t * MaxEdgeAlpha);
        }

        /// <summary>0..1 arası strobe fazı: 0.5 + 0.5 * sin(2π * 0.55 * t).</summary>
        public static float Phase(float time, float frequency = FrequencyHz)
        {
            return (float)(0.5 + 0.5 * Math.Sin(2.0 * Math.PI * frequency * time));
        }

        public static float RedEdgeAlpha(float heat, float time)
        {
            return EdgeIntensity(heat) * Phase(time);
        }

        public static float BlueEdgeAlpha(float heat, float time)
        {
            return EdgeIntensity(heat) * (1f - Phase(time));
        }

        /// <summary>A11Y18-07: reduceMotion acikken strobe faz salinimi durur; sabit kenar.</summary>
        public static float StaticRedEdgeAlpha(float heat)
        {
            return EdgeIntensity(heat);
        }

        public static float StaticBlueEdgeAlpha(float heat)
        {
            return EdgeIntensity(heat) * 0.5f;
        }

        /// <summary>Heat &gt;= 85 iken ek kırmızı vinyet alfası.</summary>
        public static float RedVignetteAlpha(float heat)
        {
            if (float.IsNaN(heat)) return 0f;
            return heat >= HighHeatThreshold ? HighHeatVignetteAlpha : 0f;
        }

        /// <summary>Siren tetik kancası: ısı 85 eşiğini yukarı doğru geçti mi?</summary>
        public static bool ShouldChirpSiren(float previousHeat, float currentHeat)
        {
            return previousHeat < HighHeatThreshold && currentHeat >= HighHeatThreshold;
        }
    }

    /// <summary>
    /// Ekran kenarı polis strobu (uGUI, HUD panellerinin arkasında; Screen Space Overlay
    /// canvas Light2D'den etkilenmez). Isıyı GameSession.State'ten her kare okur; ısı
    /// eşiği geçince (≥85) siren klibi atanmışsa bir kez çalar.
    /// </summary>
    public class PoliceStrobeOverlay : MonoBehaviour
    {
        [SerializeField] private Image leftGlow;
        [SerializeField] private Image rightGlow;
        [SerializeField] private Image redVignette;
        [SerializeField] private Color redColor = new Color(1f, 0.231f, 0.306f, 1f);   // #FF3B4E
        [SerializeField] private Color blueColor = new Color(0.357f, 0.294f, 1f, 1f);  // #5B4BFF
        [SerializeField] private bool playSirenOnSpike = true;
        [SerializeField] private float sirenCooldownSeconds = 20f;

        private GameSession _session;
        private float _lastHeat;
        private bool _hasLastHeat;
        private float _sirenCooldown;

        public float CurrentHeat { get; private set; }
        public float CurrentRedAlpha { get; private set; }
        public float CurrentBlueAlpha { get; private set; }

        private void OnEnable()
        {
            _session = GameSession.Instance;
            _hasLastHeat = false;
            _sirenCooldown = 0f;
            Sample(Time.unscaledTime);
        }

        private void OnDisable()
        {
            Apply(0f, 0f, 0f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_sirenCooldown > 0f) _sirenCooldown -= dt;
            Sample(Time.unscaledTime);
        }

        private void Sample(float time)
        {
            GameSession session = GameSession.Instance;
            if (session != _session) _session = session;
            GameState state = _session != null ? _session.State : null;
            float heat = state != null && state.Resources != null ? state.Resources.Heat : 0f;
            CurrentHeat = heat;
            bool reduceMotion = A11ySettings.ReduceMotion;
            float red = reduceMotion ? HeatStrobe.StaticRedEdgeAlpha(heat) : HeatStrobe.RedEdgeAlpha(heat, time);
            float blue = reduceMotion ? HeatStrobe.StaticBlueEdgeAlpha(heat) : HeatStrobe.BlueEdgeAlpha(heat, time);
            float vignette = HeatStrobe.RedVignetteAlpha(heat);
            CurrentRedAlpha = red;
            CurrentBlueAlpha = blue;
            Apply(red, blue, vignette);

            if (!_hasLastHeat)
            {
                _lastHeat = heat;
                _hasLastHeat = true;
                return;
            }
            if (playSirenOnSpike && _sirenCooldown <= 0f && HeatStrobe.ShouldChirpSiren(_lastHeat, heat))
            {
                _sirenCooldown = sirenCooldownSeconds;
                if (AudioManager.Instance != null) AudioManager.Instance.PlaySiren();
            }
            _lastHeat = heat;
        }

        private void Apply(float redAlpha, float blueAlpha, float vignetteAlpha)
        {
            ApplyImage(rightGlow, redColor, redAlpha);
            ApplyImage(leftGlow, blueColor, blueAlpha);
            ApplyImage(redVignette, redColor, vignetteAlpha);
        }

        private static void ApplyImage(Image image, Color tint, float alpha)
        {
            if (image == null) return;
            bool visible = alpha > 0.001f;
            if (image.enabled != visible) image.enabled = visible;
            if (visible) image.color = new Color(tint.r, tint.g, tint.b, alpha);
        }

        /// <summary>Test/araçlar için saf örnekleme.</summary>
        public static float SampleRedAlpha(float heat, float time)
        {
            return HeatStrobe.RedEdgeAlpha(heat, time);
        }
    }
}
