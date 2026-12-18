using System;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>Sokak yağmuru sabitleri (AD-10 / §10): 1000 havuz, 220/sn, çapraz ince çizgiler.</summary>
    public static class RainSettings
    {
        public const int MaxParticles = 1000;
        public const float EmissionRate = 220f;
        public const float PrewarmBurst = 90f;
        public const float MinLifetime = 1.1f;
        public const float MaxLifetime = 1.5f;
        public const float MinSpeed = 11f;
        public const float MaxSpeed = 14f;
        public const float MinSize = 0.03f;
        public const float MaxSize = 0.06f;
        public const float DirectionX = -0.12f;
        public const float DirectionY = -1f;

        public static Color DropColor()
        {
            return new Color(0.749f, 0.831f, 0.949f, 0.30f); // #BFD4F2, %30
        }

        public static Vector2 Direction()
        {
            float length = (float)Math.Sqrt(DirectionX * DirectionX + DirectionY * DirectionY);
            return new Vector2(DirectionX / length, DirectionY / length);
        }

        /// <summary>Kamera görünür alanını (ortho yüksekliği) kaplayan emisyon kutusu genişliği.</summary>
        public static float SpawnWidth(float orthographicSize, float aspect)
        {
            return orthographicSize * 2f * aspect + 4f;
        }

        public static float SpawnHeight(float orthographicSize)
        {
            return orthographicSize * 2f + 2f;
        }

        /// <summary>Çapraz rüzgâr sürüklenmesi (m/sn, x ekseni): yön oranından türetilir.</summary>
        public static float DriftX(float fallSpeed)
        {
            return fallSpeed * (DirectionX / -DirectionY);
        }
    }

    /// <summary>
    /// Sokak yağmur parçacıkları: ParticleSystem havuzu (en fazla 1000 parçacık, 220/sn,
    /// 1.1–1.5 sn ömür, 11–14 hız, 0.03–0.06 boy, #BFD4F2 %30). Dünya uzayında kameranın
    /// üstünde kalır, HUD'ın arkasında (dünya sorting 990) çizilir; Unity yerleşik
    /// "Sprites/Default" materyali dışında shader kullanmaz. Duraklatılmada da yağar.
    /// </summary>
    public class RainOverlay : MonoBehaviour
    {
        [SerializeField] private int maxParticles = RainSettings.MaxParticles;
        [SerializeField] private float emissionRate = RainSettings.EmissionRate;

        private ParticleSystem _system;
        private ParticleSystemRenderer _renderer;
        private Camera _camera;
        private Material _material;
        private Texture2D _dropTexture;
        private bool _configured;
        private bool _motionStopped;

        public int MaxParticles { get { return Mathf.Clamp(maxParticles, 1, RainSettings.MaxParticles); } }

        private void Awake()
        {
            _camera = Camera.main;
            EnsureSystem();
        }

        private void OnEnable()
        {
            EnsureSystem();
            if (_system != null)
            {
                _motionStopped = false;
                _system.Play(true);
            }
            ApplyMotionPreference();
        }

        /// <summary>A11Y18-07: Reduce Motion acikken yagmur partikulu tamamen kapanir.</summary>
        private void ApplyMotionPreference()
        {
            if (_system == null) return;
            bool reduce = A11ySettings.ReduceMotion;
            if (reduce)
            {
                if (_motionStopped) return;
                _motionStopped = true;
                _system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (_renderer != null) _renderer.enabled = false;
            }
            else if (_motionStopped)
            {
                _motionStopped = false;
                if (_renderer != null) _renderer.enabled = true;
                _system.Play(true);
            }
        }

        private void OnDestroy()
        {
            if (_material != null) Destroy(_material);
            if (_dropTexture != null) Destroy(_dropTexture);
        }

        private void LateUpdate()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return;
            Vector3 cam = _camera.transform.position;
            transform.position = new Vector3(cam.x, cam.y, 0f);
            if (!_configured || _system == null) return;
            ApplyMotionPreference();
            // Pencere yeniden boyutlanırsa emisyon kutusunu güncelle.
            if (_system != null)
            {
                ParticleSystem.ShapeModule shape = _system.shape;
                float width = RainSettings.SpawnWidth(_camera.orthographicSize, Mathf.Max(0.1f, _camera.aspect));
                shape.scale = new Vector3(width, 0.1f, 0.1f);
                shape.position = new Vector3(0f, _camera.orthographicSize + 0.8f, 0f);
            }
        }

        private void EnsureSystem()
        {
            if (_configured && _system != null) return;
            if (_system == null)
            {
                _system = GetComponent<ParticleSystem>();
                if (_system == null) _system = gameObject.AddComponent<ParticleSystem>();
                _renderer = GetComponent<ParticleSystemRenderer>();
            }
            if (_renderer == null) _renderer = GetComponent<ParticleSystemRenderer>();
            if (_camera == null) _camera = Camera.main;

            float aspect = _camera != null ? Mathf.Max(0.1f, _camera.aspect) : 16f / 9f;
            float ortho = _camera != null ? _camera.orthographicSize : 5f;
            int cap = MaxParticles;
            float rate = Mathf.Clamp(emissionRate, 0f, RainSettings.EmissionRate);

            _system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = _system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = cap;
            main.startLifetime = new ParticleSystem.MinMaxCurve(RainSettings.MinLifetime, RainSettings.MaxLifetime);
            // Hız bileşeni velocityOverLifetime'dan gelir (şekil yönünden bağımsız, dünya uzayı).
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
            main.startSize = new ParticleSystem.MinMaxCurve(RainSettings.MinSize, RainSettings.MaxSize);
            main.startColor = RainSettings.DropColor();
            main.gravityModifier = 0f;
            main.startRotation = 0f;

            ParticleSystem.EmissionModule emission = _system.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;
            emission.rateOverDistance = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, (short)Mathf.Min(cap, (int)RainSettings.PrewarmBurst))
            });

            ParticleSystem.ShapeModule shape = _system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.rotation = Vector3.zero;
            shape.position = new Vector3(0f, ortho + 0.6f, 0f);
            shape.scale = new Vector3(RainSettings.SpawnWidth(ortho, aspect), 0.05f, 0.1f);

            ParticleSystem.VelocityOverLifetimeModule velocity = _system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(RainSettings.DriftX(12.5f), RainSettings.DriftX(12.5f));
            velocity.y = new ParticleSystem.MinMaxCurve(-RainSettings.MaxSpeed, -RainSettings.MinSpeed);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

            ParticleSystem.ColorOverLifetimeModule fade = _system.colorOverLifetime;
            fade.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
            fade.color = new ParticleSystem.MinMaxGradient(gradient);

            if (_renderer != null)
            {
                _renderer.renderMode = ParticleSystemRenderMode.Stretch;
                _renderer.lengthScale = 1.6f;
                _renderer.velocityScale = 0.055f;
                _renderer.cameraVelocityScale = 0f;
                _renderer.sortingLayerName = "Default";
                _renderer.sortingOrder = VenueSorting.ClampBelowUi(900);
                Material material = EnsureMaterial();
                if (material != null) _renderer.sharedMaterial = material;
            }
            _configured = true;
        }

        private Material EnsureMaterial()
        {
            if (_material != null) return _material;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) return null;
            _dropTexture = BuildDropTexture();
            _material = new Material(shader);
            _material.mainTexture = _dropTexture;
            if (_material.HasProperty("_Color")) _material.SetColor("_Color", RainSettings.DropColor());
            return _material;
        }

        private static Texture2D BuildDropTexture()
        {
            const int width = 4;
            const int height = 32;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < height; y++)
            {
                float v = y / (float)(height - 1);
                float vertical = Mathf.Sin(Mathf.PI * v);
                for (int x = 0; x < width; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / width - 0.5f) * 2f;
                    float horizontal = Mathf.Clamp01(1f - u * u);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, vertical * horizontal));
                }
            }
            texture.Apply();
            return texture;
        }
    }
}
