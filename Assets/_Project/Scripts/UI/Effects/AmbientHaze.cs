using System;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// FP-5 saf duman/sis sabitleri ve eğrileri (UnityEngine çağrısı yapmaz):
    /// düşük yoğunluk, yavaş sürüklenme, düşük alfa (≤0.08), en fazla 60 parçacık.
    /// Yalnız mekân gecesi görünümünde (Open / DecisionEvent) etkin olur.
    /// </summary>
    public static class AmbientHazeMath
    {
        public const int MaxParticles = 60;
        public const int ParticleCount = 28;
        public const float MaxAlpha = 0.08f;
        public const float HazeAlpha = 0.055f;
        public const float LifetimeMin = 8f;
        public const float LifetimeMax = 12f;
        public const float SpeedMin = 0.015f;
        public const float SpeedMax = 0.045f;
        public const float SizeMin = 0.9f;
        public const float SizeMax = 1.8f;
        public const float DriftStrength = 0.03f;
        public const float DriftFrequency = 0.12f;
        public const float DriftScrollSpeed = 0.06f;
        public const float ReduceMotionDriftScale = 0.15f;
        public const float FadeInFraction = 0.25f;
        public const float FadeOutStart = 0.7f;
        public const float BoxFillX = 0.85f;
        public const float BoxFillY = 0.6f;
        public const float MinBoxWidth = 4f;
        public const float MinBoxHeight = 2f;
        public const int TextureSize = 32;
        public const int SortingOrder = 3900;

        /// <summary>Mekân gecesi görünümü: Venue modunda Open veya DecisionEvent.</summary>
        public static bool IsVenueNightView(NightMode mode, NightPhase phase)
        {
            return mode == NightMode.Venue
                && (phase == NightPhase.Open || phase == NightPhase.DecisionEvent);
        }

        /// <summary>Reduce Motion açıkken sürüklenme hızı %85 azalır.</summary>
        public static float DriftScale(bool reduceMotion)
        {
            return reduceMotion ? ReduceMotionDriftScale : 1f;
        }

        /// <summary>Parçacık sayısı ve yaşam süresinden saniyelik düşük emisyon oranı.</summary>
        public static float EmissionRate(int count, float lifetimeMin, float lifetimeMax)
        {
            int clamped = Math.Max(0, Math.Min(count, MaxParticles));
            float average = Math.Max(0.1f, (lifetimeMin + lifetimeMax) * 0.5f);
            return clamped / average;
        }

        /// <summary>Parçacığın yaşamı boyunca etkin alfa eğrisi (0..HazeAlpha ≤ MaxAlpha).</summary>
        public static float AlphaAt(float normalizedLifetime)
        {
            float t = Math.Max(0f, Math.Min(1f, normalizedLifetime));
            float envelope;
            if (t <= FadeInFraction)
                envelope = FadeInFraction <= 0f ? 1f : t / FadeInFraction;
            else if (t >= FadeOutStart)
                envelope = (1f - t) / Math.Max(0.0001f, 1f - FadeOutStart);
            else
                envelope = 1f;
            return Math.Max(0f, Math.Min(HazeAlpha, HazeAlpha * envelope));
        }

        /// <summary>Kodla üretilen yumuşak daire dokusu için normalize alfa (merkez 1, kenar 0).</summary>
        public static float SoftCircleAlpha(float normalizedRadius)
        {
            float d = Math.Max(0f, Math.Min(1f, normalizedRadius));
            float falloff = 1f - d;
            return falloff * falloff;
        }
    }

    /// <summary>
    /// FP-5 ince duman/sis katmanı: kodla oluşturulan tek ParticleSystem, runtime üretilen
    /// yumuşak daire dokusu, düşük yoğunluk ve düşük alfa. TierLightRig tarafından mekân
    /// yerleşimi kurulunca Configure edilir; SetNightActive yalnız gece görünümünde oynatır.
    /// </summary>
    public class AmbientHaze : MonoBehaviour
    {
        [SerializeField] private bool enableHaze = true;

        private ParticleSystem _haze;
        private ParticleSystemRenderer _hazeRenderer;
        private Material _hazeMaterial;
        private Texture2D _hazeTexture;
        private bool _initialized;
        private bool _nightActive;

        public bool IsNightActive { get { return _nightActive; } }
        public bool IsPlaying { get { return _haze != null && _haze.isPlaying; } }
        public int MaxParticles { get { return _haze != null ? _haze.main.maxParticles : 0; } }

        private void OnEnable()
        {
            A11ySettings.Changed -= HandleA11yChanged;
            A11ySettings.Changed += HandleA11yChanged;
        }

        private void OnDisable()
        {
            A11ySettings.Changed -= HandleA11yChanged;
            if (_haze != null) _haze.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            // Yeniden etkinleşince UpdateAmbientHaze gece durumunu tekrar uygular.
            _nightActive = false;
        }

        private void OnDestroy()
        {
            A11ySettings.Changed -= HandleA11yChanged;
            if (_hazeMaterial != null) Destroy(_hazeMaterial);
            if (_hazeTexture != null) Destroy(_hazeTexture);
        }

        /// <summary>Diorama sınırına ve basamak tonuna göre duman katmanını kurar/yeniler.</summary>
        public void Configure(Bounds bounds, Color tint)
        {
            EnsureSystem();
            if (_haze == null) return;

            _haze.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _haze.transform.position = new Vector3(bounds.center.x, bounds.center.y, 0f);

            int count = Mathf.Clamp(AmbientHazeMath.ParticleCount, 0, AmbientHazeMath.MaxParticles);
            ParticleSystem.MainModule main = _haze.main;
            main.loop = true;
            main.playOnAwake = false;
            main.useUnscaledTime = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = Mathf.Max(1, count);
            main.startLifetime = new ParticleSystem.MinMaxCurve(AmbientHazeMath.LifetimeMin, AmbientHazeMath.LifetimeMax);
            main.startSize = new ParticleSystem.MinMaxCurve(AmbientHazeMath.SizeMin, AmbientHazeMath.SizeMax);
            main.startColor = new Color(tint.r, tint.g, tint.b, 1f);
            main.gravityModifier = 0f;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.prewarm = true;

            ParticleSystem.EmissionModule emission = _haze.emission;
            emission.enabled = count > 0;
            emission.rateOverTime = AmbientHazeMath.EmissionRate(
                count, AmbientHazeMath.LifetimeMin, AmbientHazeMath.LifetimeMax);

            ParticleSystem.ShapeModule shape = _haze.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(
                Mathf.Max(AmbientHazeMath.MinBoxWidth, bounds.size.x * AmbientHazeMath.BoxFillX),
                Mathf.Max(AmbientHazeMath.MinBoxHeight, bounds.size.y * AmbientHazeMath.BoxFillY),
                0.05f);
            shape.randomDirectionAmount = 1f;

            ParticleSystem.NoiseModule noise = _haze.noise;
            noise.enabled = true;
            noise.quality = ParticleSystemNoiseQuality.Low;
            noise.damping = true;
            noise.frequency = AmbientHazeMath.DriftFrequency;
            noise.scrollSpeed = AmbientHazeMath.DriftScrollSpeed;

            ParticleSystem.ColorOverLifetimeModule fade = _haze.colorOverLifetime;
            fade.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(AmbientHazeMath.AlphaAt(0f), 0f),
                    new GradientAlphaKey(AmbientHazeMath.AlphaAt(AmbientHazeMath.FadeInFraction), AmbientHazeMath.FadeInFraction),
                    new GradientAlphaKey(AmbientHazeMath.AlphaAt(AmbientHazeMath.FadeOutStart), AmbientHazeMath.FadeOutStart),
                    new GradientAlphaKey(AmbientHazeMath.AlphaAt(1f), 1f)
                });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);

            if (_hazeRenderer != null)
            {
                _hazeRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                _hazeRenderer.sortingLayerName = "Default";
                _hazeRenderer.sortingOrder = VenueSorting.ClampBelowUi(AmbientHazeMath.SortingOrder);
                Material material = EnsureMaterial();
                if (material != null) _hazeRenderer.sharedMaterial = material;
            }

            ApplyMotionScale();
            _initialized = true;
            if (_nightActive && enableHaze && count > 0) _haze.Play(true);
        }

        /// <summary>Gece görünümü açık/kapalı: yalnız açıkken oynatır, kapanınca temizler.</summary>
        public void SetNightActive(bool active)
        {
            bool desired = active && enableHaze;
            if (desired == _nightActive && _initialized) return;
            _nightActive = desired;
            if (_haze == null) return;
            if (_nightActive) _haze.Play(true);
            else _haze.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void EnsureSystem()
        {
            if (_haze != null) return;
            _haze = GetComponent<ParticleSystem>();
            if (_haze == null) _haze = gameObject.AddComponent<ParticleSystem>();
            _haze.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _hazeRenderer = GetComponent<ParticleSystemRenderer>();
            if (_hazeRenderer == null) _hazeRenderer = gameObject.AddComponent<ParticleSystemRenderer>();
        }

        private void HandleA11yChanged()
        {
            if (_initialized) ApplyMotionScale();
        }

        private void ApplyMotionScale()
        {
            if (_haze == null) return;
            float scale = AmbientHazeMath.DriftScale(A11ySettings.ReduceMotion);
            ParticleSystem.MainModule main = _haze.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(
                AmbientHazeMath.SpeedMin * scale, AmbientHazeMath.SpeedMax * scale);
            ParticleSystem.NoiseModule noise = _haze.noise;
            noise.strength = AmbientHazeMath.DriftStrength * scale;
        }

        private Material EnsureMaterial()
        {
            if (_hazeMaterial == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) return null;
                _hazeMaterial = new Material(shader);
            }
            if (_hazeTexture == null) _hazeTexture = BuildSoftCircleTexture(AmbientHazeMath.TextureSize);
            if (_hazeTexture != null && _hazeMaterial.mainTexture != _hazeTexture)
                _hazeMaterial.mainTexture = _hazeTexture;
            return _hazeMaterial;
        }

        internal static Texture2D BuildSoftCircleTexture(int size)
        {
            int clamped = Mathf.Clamp(size, 4, 64);
            var texture = new Texture2D(clamped, clamped, TextureFormat.RGBA32, false);
            texture.name = "AmbientHazeSoftCircle";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            float half = clamped * 0.5f;
            for (int y = 0; y < clamped; y++)
            {
                for (int x = 0; x < clamped; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = AmbientHazeMath.SoftCircleAlpha(d);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            texture.Apply();
            return texture;
        }
    }
}
