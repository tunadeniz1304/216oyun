using System;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Kalabalık canlılığı saf eğrileri (AD-03): oturan chibi idle bob ±2 px / 1.8 sn,
    /// hafif oturma salınımı (±1.4°), kazanma balonu aralığı 3.5–7 sn.
    /// </summary>
    public static class CrowdLifeMath
    {
        public const float BobAmplitudePixels = 2f;
        public const float BobPeriodSeconds = 1.8f;
        public const float SeatedSwayDegrees = 1.4f;
        public const float SwayPeriodMultiplier = 1.25f;
        public const float WinIntervalMin = 3.5f;
        public const float WinIntervalMax = 7f;
        public const float WinBalloonLife = 1.05f;
        public const float WinBalloonRise = 0.42f;

        public static float BobOffset(float time, float phase, float amplitude = BobAmplitudePixels)
        {
            double angle = 2.0 * Math.PI * (time / BobPeriodSeconds + phase);
            return amplitude * (float)Math.Sin(angle);
        }

        public static float SwayDegrees(float time, float phase, float amplitude = SeatedSwayDegrees)
        {
            double period = BobPeriodSeconds * SwayPeriodMultiplier;
            double angle = 2.0 * Math.PI * (time / period + phase);
            return amplitude * (float)Math.Sin(angle);
        }

        public static float WinInterval(float unit01)
        {
            double u = unit01 < 0f ? 0.0 : unit01 > 1f ? 1.0 : unit01;
            return (float)(WinIntervalMin + (WinIntervalMax - WinIntervalMin) * u);
        }

        public static float BalloonRise(float progress01)
        {
            double t = progress01 < 0f ? 0.0 : progress01 > 1f ? 1.0 : progress01;
            double eased = 1.0 - (1.0 - t) * (1.0 - t) * (1.0 - t);
            return (float)(WinBalloonRise * eased);
        }

        public static float BalloonAlpha(float progress01)
        {
            if (progress01 <= 0.65f) return 1f;
            if (progress01 >= 1f) return 0f;
            return (float)((1.0 - progress01) / 0.35);
        }

        public static float PixelsToWorld(float pixels, float screenHeight, float orthographicSize)
        {
            if (orthographicSize <= 0.0001f || screenHeight <= 0.0001f) return pixels / 108f;
            float pixelsPerUnit = screenHeight / (2f * orthographicSize);
            return pixels / pixelsPerUnit;
        }
    }

    /// <summary>
    /// Chibi müşteri/personel görünümüne eklenen idle bob + oturma salıncılığı.
    /// CustomerView'in pozisyon güncellemesiyle çakışmaz (LateUpdate'te fark
    /// uygulanır, hareket eden müşteride sönümlenir); Salınım açısı kamera
    /// orthographicSize'ından piksel→dünya dönüşümüyle hesaplanır (RP-1 kamera
    /// değişiminde ±2 px korunur).
    /// </summary>
    public class CrowdIdleBob : MonoBehaviour
    {
        [SerializeField] private float bobPixels = CrowdLifeMath.BobAmplitudePixels;
        [SerializeField] private float bobPeriod = CrowdLifeMath.BobPeriodSeconds;
        [SerializeField] private float swayDegrees = CrowdLifeMath.SeatedSwayDegrees;
        [SerializeField] private float blendSpeed = 5f;

        private CustomerView _customer;
        private float _phase;
        private float _baseRotationZ;
        private float _amplitudeWorld;
        private float _weight;
        private float _appliedY;
        private float _appliedSway;
        private bool _ready;

        public float CurrentWeight { get { return _weight; } }

        private void Awake()
        {
            _customer = GetComponent<CustomerView>();
            Vector3 p = transform.position;
            int id = GetHashCode();
            _phase = Mathf.Repeat(Mathf.Abs(p.x * 0.37f + p.y * 0.73f) + (id & 0xFF) * 0.0137f, 1f);
            _baseRotationZ = transform.localEulerAngles.z;
            _amplitudeWorld = ResolveAmplitudeWorld();
            _ready = true;
        }

        private void OnDisable()
        {
            if (!_ready) return;
            if (Mathf.Abs(_appliedY) > 0.00001f)
                transform.position -= new Vector3(0f, _appliedY, 0f);
            if (Mathf.Abs(_appliedSway) > 0.00001f)
                transform.localRotation = Quaternion.Euler(0f, 0f, _baseRotationZ);
            _appliedY = 0f;
            _appliedSway = 0f;
            _weight = 0f;
        }

        private void LateUpdate()
        {
            if (!_ready) return;
            if (A11ySettings.ReduceMotion)
            {
                if (Mathf.Abs(_appliedY) > 0.00001f)
                {
                    transform.position -= new Vector3(0f, _appliedY, 0f);
                    _appliedY = 0f;
                }
                if (Mathf.Abs(_appliedSway) > 0.00001f)
                {
                    transform.localRotation = Quaternion.Euler(0f, 0f, _baseRotationZ);
                    _appliedSway = 0f;
                }
                _weight = 0f;
                return;
            }
            // Dekoratif misafirin yürüyüş bileşeni kapalıdır, ayakta idle kalır.
            bool idle = _customer == null || !_customer.enabled || _customer.IsSeated;
            float target = idle ? 1f : 0f;
            _weight = Mathf.MoveTowards(_weight, target, Time.deltaTime * blendSpeed);
            float offsetY = CrowdLifeMath.BobOffset(Time.time * (CrowdLifeMath.BobPeriodSeconds / Mathf.Max(0.1f, bobPeriod)), _phase, _amplitudeWorld) * _weight;
            float deltaY = offsetY - _appliedY;
            if (Mathf.Abs(deltaY) > 0.000001f)
            {
                transform.position += new Vector3(0f, deltaY, 0f);
                _appliedY = offsetY;
            }
            float sway = CrowdLifeMath.SwayDegrees(Time.time * (CrowdLifeMath.BobPeriodSeconds / Mathf.Max(0.1f, bobPeriod)), _phase, swayDegrees) * _weight;
            if (Mathf.Abs(sway - _appliedSway) > 0.0001f)
            {
                _appliedSway = sway;
                transform.localRotation = Quaternion.Euler(0f, 0f, _baseRotationZ + sway);
            }
        }

        private float ResolveAmplitudeWorld()
        {
            Camera cam = Camera.main;
            if (cam == null) return CrowdLifeMath.PixelsToWorld(bobPixels, 1080f, 5f);
            return CrowdLifeMath.PixelsToWorld(bobPixels, Screen.height, cam.orthographicSize);
        }
    }

    /// <summary>
    /// Oturan müşterinin üstünde 3.5–7 sn'de bir beliren küçük yeşil "+$15" kazanç
    /// balonu (R-17 referansı). Tek bir TMP etiketi yeniden kullanılır; müşteri
    /// kalkınca/gece bitince gizlenir, müşteri yok edilince balon da temizlenir.
    /// </summary>
    public class CrowdWinBalloon : MonoBehaviour
    {
        [SerializeField] private float minInterval = CrowdLifeMath.WinIntervalMin;
        [SerializeField] private float maxInterval = CrowdLifeMath.WinIntervalMax;
        [SerializeField] private float lifeSeconds = CrowdLifeMath.WinBalloonLife;
        [SerializeField] private float heightOffset = 0.58f;

        private static readonly int[] Amounts = { 5, 10, 15, 20, 25, 50 };

        private CustomerView _customer;
        private SpriteRenderer _ownerRenderer;
        private System.Random _rng;
        private GameObject _balloonRoot;
        private TextMeshPro _label;
        private float _timer;
        private float _elapsed;
        private bool _showing;

        private void Awake()
        {
            _customer = GetComponent<CustomerView>();
            _ownerRenderer = GetComponent<SpriteRenderer>();
            _rng = new System.Random((GetHashCode() & 0x7FFFFFFF) ^ 0x5F3759DF);
            _timer = 1.2f + (float)_rng.NextDouble() * 2.4f;
        }

        private void OnDestroy()
        {
            if (_balloonRoot != null) Destroy(_balloonRoot);
        }

        private void OnDisable()
        {
            Hide();
        }

        private void Update()
        {
            // A11Y18-07: Reduce Motion acikken musteri kazanc balonlari gorunmez.
            if (A11ySettings.ReduceMotion)
            {
                if (_showing) Hide();
                return;
            }
            bool seated = _customer == null || _customer.IsSeated;
            if (!seated)
            {
                if (_showing) Hide();
                _timer = Mathf.Min(_timer, 1.2f);
                return;
            }
            if (_showing)
            {
                _elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, lifeSeconds));
                if (progress >= 1f)
                {
                    Hide();
                    _timer = NextInterval();
                    return;
                }
                if (_balloonRoot != null)
                {
                    Vector3 pos = transform.position + new Vector3(0f, heightOffset + CrowdLifeMath.BalloonRise(progress), 0f);
                    _balloonRoot.transform.position = new Vector3(pos.x, pos.y, 0f);
                    float alpha = CrowdLifeMath.BalloonAlpha(progress);
                    if (_label != null) _label.color = new Color(0.49f, 0.89f, 0.58f, alpha);
                }
                return;
            }
            _timer -= Time.deltaTime;
            if (_timer <= 0f) Show();
        }

        private void Show()
        {
            EnsureBalloon();
            if (_balloonRoot == null) return;
            _showing = true;
            _elapsed = 0f;
            int amount = Amounts[_rng.Next(Amounts.Length)];
            if (_label != null)
            {
                _label.text = "+$" + amount;
                _label.color = new Color(0.49f, 0.89f, 0.58f, 1f);
            }
            _balloonRoot.SetActive(true);
            Vector3 pos = transform.position + new Vector3(0f, heightOffset, 0f);
            _balloonRoot.transform.position = new Vector3(pos.x, pos.y, 0f);
        }

        private void Hide()
        {
            _showing = false;
            _elapsed = 0f;
            if (_balloonRoot != null && _balloonRoot.activeSelf) _balloonRoot.SetActive(false);
        }

        private float NextInterval()
        {
            return Mathf.Lerp(minInterval, maxInterval, (float)_rng.NextDouble());
        }

        private void EnsureBalloon()
        {
            if (_balloonRoot != null) return;
            Transform parent = transform.parent;
            _balloonRoot = new GameObject("WinBalloon");
            if (parent != null) _balloonRoot.transform.SetParent(parent, false);
            _balloonRoot.transform.localScale = new Vector3(0.11f, 0.11f, 1f);

            var labelObj = new GameObject("Label");
            labelObj.transform.SetParent(_balloonRoot.transform, false);
            _label = labelObj.AddComponent<TextMeshPro>();
            _label.fontSize = 2.2f;
            _label.alignment = TextAlignmentOptions.Center;
            _label.verticalAlignment = VerticalAlignmentOptions.Middle;
            _label.rectTransform.sizeDelta = new Vector2(10f, 3f);
            _label.textWrappingMode = TextWrappingModes.NoWrap;
            if (UiFontRegistry.BodyFont != null)
            {
                _label.font = UiFontRegistry.BodyFont;
                if (UiFontRegistry.BodyFont.material != null) _label.material = UiFontRegistry.BodyFont.material;
            }
            Renderer labelRenderer = _label.GetComponent<Renderer>();
            if (labelRenderer != null)
            {
                int ownerOrder = _ownerRenderer != null ? _ownerRenderer.sortingOrder : 0;
                labelRenderer.sortingLayerName = "Default";
                labelRenderer.sortingOrder = VenueSorting.ClampBelowUi(ownerOrder + 9);
            }
            _label.color = new Color(0.49f, 0.89f, 0.58f, 1f);
            // TMP ilk karede oluşan varsayılan metni temizle.
            _label.text = "";
            _balloonRoot.SetActive(false);
        }
    }
}
