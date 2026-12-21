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
    /// FP-1 yürüyüş hissi saf eğrileri: adım zıplaması (~4 px, 2.5 adım/sn),
    /// temas anında kısa squash/stretch (x 1.06 / y 0.94), adımla senkron ±4°
    /// yalpalama, zıplamayla küçülen temas gölgesi, varış "oturma" squash'ı
    /// (0.15 sn), müşteri başına deterministik hız ±%15 ve adım fazı ve
    /// Reduce Motion genlik çarpanı.
    /// </summary>
    public static class CrowdWalkMath
    {
        public const float StepRate = 2.5f;
        public const float BouncePixels = 4f;
        public const float StepSquashAmount = 0.06f;
        public const float SquashWindow = 0.35f;
        public const float WaddleDegrees = 4f;
        public const float ShadowShrink = 0.14f;
        public const float SitDuration = 0.15f;
        public const float SitSquashAmount = 0.08f;
        public const float SpeedVariationMin = 0.85f;
        public const float SpeedVariationMax = 1.15f;
        public const float ReducedMotionScale = 0.1f;
        /// <summary>HE-50: yürüme bob genliği alt/üst sınırı (piksel).</summary>
        public const float WalkBobMinPixels = 2f;
        public const float WalkBobMaxPixels = 4f;

        /// <summary>
        /// HE-50: yürüme bob genliği (piksel): BouncePixels × dünya ölçeği (VenueWorldScale.Factor, M13-F),
        /// 2–4 px aralığına kelepçeli. Saf hesap.
        /// </summary>
        public static float WalkBobAmplitudePixels(float worldScale)
        {
            float scaled = BouncePixels * (worldScale > 0f ? worldScale : 0f);
            if (scaled < WalkBobMinPixels) return WalkBobMinPixels;
            if (scaled > WalkBobMaxPixels) return WalkBobMaxPixels;
            return scaled;
        }

        /// <summary>
        /// HE-50: yukarı-aşağı yürüme bob ofseti (piksel, ≥ 0). Durunca (hız ≤ 0) ve Reduce Motion açıkken
        /// her zaman 0; yürürken 0..genlik arasında adım fazına göre değişir.
        /// </summary>
        public static float WalkBobPixels(float phase, float speed, bool reduceMotion, float worldScale = 1f)
        {
            if (reduceMotion || speed <= 0f) return 0f;
            return WalkBobAmplitudePixels(worldScale) * BounceUnit(phase);
        }

        /// <summary>Reduce Motion açıkken görsel genlik çarpanı (≥%80 azalma).</summary>
        public static float MotionScale(bool reduceMotion)
        {
            return reduceMotion ? ReducedMotionScale : 1f;
        }

        /// <summary>Müşteri başına deterministik hız çarpanı: 0.85–1.15 (±%15).</summary>
        public static float SpeedScaleFor(int customerIndex)
        {
            return SpeedVariationMin + (SpeedVariationMax - SpeedVariationMin) * Hash01(customerIndex, 1);
        }

        /// <summary>Müşteri başına deterministik başlangıç adım fazı [0,1).</summary>
        public static float StepPhaseFor(int customerIndex)
        {
            return Hash01(customerIndex, 2);
        }

        /// <summary>customerIndex + tuzdan süreçler arası deterministik [0,1] değer.</summary>
        public static float Hash01(int customerIndex, int salt)
        {
            unchecked
            {
                uint h = (uint)customerIndex * 747796405u + 2891336453u + (uint)salt * 2246822519u;
                h ^= h >> 16;
                h *= 2246822519u;
                h ^= h >> 13;
                h *= 3266489917u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777215f;
            }
        }

        /// <summary>Adım döngüsü fazı (1.0 = bir adım); time saniye, phase başlangıç fazı.</summary>
        public static float StepPhaseAt(float time, float phase)
        {
            return time * StepRate + phase;
        }

        /// <summary>Adım zıplaması 0..1: temas anında 0, adım ortasında 1.</summary>
        public static float BounceUnit(float phase)
        {
            return (float)Math.Abs(Math.Sin(Math.PI * phase));
        }

        /// <summary>Adımla senkron ±4° yalpalama; her adımda işaret değiştirir.</summary>
        public static float WaddleAngle(float phase, float motionScale = 1f)
        {
            return WaddleDegrees * motionScale * (float)Math.Sin(2.0 * Math.PI * phase);
        }

        /// <summary>Temas anındaki kısa squash darbesi (0..1); pencere dışında 0.</summary>
        public static float ContactSquash01(float phase)
        {
            double frac = phase - Math.Floor(phase);
            if (frac >= SquashWindow) return 0f;
            return (float)(0.5 * (1.0 + Math.Cos(Math.PI * frac / SquashWindow)));
        }

        public static float WalkScaleX(float phase, float motionScale = 1f)
        {
            return 1f + StepSquashAmount * ContactSquash01(phase) * motionScale;
        }

        public static float WalkScaleY(float phase, float motionScale = 1f)
        {
            return 1f - StepSquashAmount * ContactSquash01(phase) * motionScale;
        }

        /// <summary>Varış oturma squash zarfı: 0→1→0, tek tepe (progress 0..1).</summary>
        public static float SitSquash01(float progress01)
        {
            if (progress01 <= 0f || progress01 >= 1f) return 0f;
            return (float)Math.Sin(Math.PI * progress01);
        }

        public static float SitScaleX(float progress01, float motionScale = 1f)
        {
            return 1f + SitSquashAmount * SitSquash01(progress01) * motionScale;
        }

        public static float SitScaleY(float progress01, float motionScale = 1f)
        {
            return 1f - SitSquashAmount * SitSquash01(progress01) * motionScale;
        }

        /// <summary>Gölge ölçeği: yükseldikçe (bounceUnit 0..1) hafif küçülür.</summary>
        public static float ShadowScale(float bounceUnit)
        {
            float u = bounceUnit < 0f ? 0f : bounceUnit > 1f ? 1f : bounceUnit;
            return 1f - ShadowShrink * u;
        }

    }

    /// <summary>
    /// FP-1b ambient gezinme saf fonksiyonları: deterministik bekleme süresi
    /// (3–9 sn; Reduce Motion'da iki katı → gezinme sıklığı yarıya iner),
    /// aynı anda yürüyebilecek en fazla ambient oranı (~%40), deterministik
    /// hedef seçimi ve hash. Zamanlama/hedef seçimi yalnız burada hesaplanır;
    /// controller yalnız sonucu uygular.
    /// </summary>
    public static class CrowdWanderMath
    {
        public const float IdleMinSeconds = 3f;
        public const float IdleMaxSeconds = 9f;
        public const float MaxWalkingFraction = 0.4f;
        public const float ReducedMotionFrequencyScale = 2f;
        public const float RetrySeconds = 0.75f;

        /// <summary>Ambient misafir sayısına göre aynı anda yürüyebilecek en fazla kişi (~%40).</summary>
        public static int MaxWalkers(int guestCount)
        {
            if (guestCount <= 0) return 0;
            int cap = (int)Math.Floor(guestCount * MaxWalkingFraction);
            return cap < 1 ? 1 : cap;
        }

        /// <summary>Deterministik bekleme süresi: normal 3–9 sn, Reduce Motion'da 2× (sıklık yarıya).</summary>
        public static float IdleSeconds(int seed, int cycle, bool reduceMotion)
        {
            float u = Hash01(seed, cycle + 17);
            float seconds = IdleMinSeconds + (IdleMaxSeconds - IdleMinSeconds) * u;
            return reduceMotion ? seconds * ReducedMotionFrequencyScale : seconds;
        }

        /// <summary>Deterministik hedef sırası; aynı hedefte kalıp sayılmaması için mevcut indeksi atlar.</summary>
        public static int PickTargetIndex(int seed, int cycle, int currentTargetIndex, int candidateCount)
        {
            if (candidateCount <= 0) return -1;
            if (candidateCount == 1) return 0;
            int index = (int)(Hash01(seed, cycle + 1009) * candidateCount);
            if (index >= candidateCount) index = candidateCount - 1;
            if (index < 0) index = 0;
            if (currentTargetIndex >= 0 && index == currentTargetIndex % candidateCount)
            {
                int step = 1 + (int)(Hash01(seed, cycle + 2017) * (candidateCount - 1));
                if (step >= candidateCount) step = candidateCount - 1;
                index = (index + step) % candidateCount;
            }
            return index;
        }

        public static bool CanStartWalk(int activeWalkers, int guestCount)
        {
            return activeWalkers < MaxWalkers(guestCount);
        }

        /// <summary>seed + tuzdan süreçler arası deterministik [0,1] değer.</summary>
        public static float Hash01(int seed, int salt)
        {
            unchecked
            {
                uint h = (uint)seed * 747796405u + 2891336453u + (uint)salt * 2246822519u;
                h ^= h >> 16;
                h *= 2246822519u;
                h ^= h >> 13;
                h *= 3266489917u;
                h ^= h >> 16;
                return (h & 0xFFFFFFu) / 16777215f;
            }
        }
    }

    /// <summary>
    /// Chibi müşteri/personel görünümüne eklenen idle bob + oturma salıncılığı.
    /// CustomerView'in pozisyon güncellemesiyle çakışmaz (LateUpdate'te fark
    /// uygulanır, hareket eden müşteride sönümlenir); Salınım açısı kamera
    /// orthographicSize'ından piksel→dünya dönüşümüyle hesaplanır (RP-1 kamera
    /// değişiminde ±2 px korunur). FP-1: yürüyüş yalpalama açısı CustomerView'den
    /// eklenir; oturma squash'ı bitmeden idle bob başlamaz.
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

        private float ViewRotationZ()
        {
            return _customer != null ? _customer.VisualRotationZ : 0f;
        }

        private void OnDisable()
        {
            if (!_ready) return;
            if (Mathf.Abs(_appliedY) > 0.00001f)
                transform.position -= new Vector3(0f, _appliedY, 0f);
            if (Mathf.Abs(_appliedSway) > 0.00001f || Mathf.Abs(ViewRotationZ()) > 0.0001f)
                transform.localRotation = Quaternion.Euler(0f, 0f, _baseRotationZ + ViewRotationZ());
            _appliedY = 0f;
            _appliedSway = 0f;
            _weight = 0f;
        }

        private void LateUpdate()
        {
            if (!_ready) return;
            if (A11ySettings.ReduceMotion)
            {
                bool resetRotation = false;
                if (Mathf.Abs(_appliedY) > 0.00001f)
                {
                    transform.position -= new Vector3(0f, _appliedY, 0f);
                    _appliedY = 0f;
                }
                if (Mathf.Abs(_appliedSway) > 0.00001f)
                {
                    _appliedSway = 0f;
                    resetRotation = true;
                }
                if (resetRotation)
                    transform.localRotation = Quaternion.Euler(0f, 0f, _baseRotationZ + ViewRotationZ());
                _weight = 0f;
                return;
            }
            // FP-1: yürüyüş/oturma squash'ı sürerken bob söner; oturan ve sabit
            // (devre dışı yürüyüş bileşenli) dekoratif misafir idle bob alır.
            bool idle = _customer == null || _customer.CanIdleBob;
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
                transform.localRotation = Quaternion.Euler(0f, 0f, _baseRotationZ + sway + ViewRotationZ());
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
                    Vector3 pos = transform.position + new Vector3(0f, heightOffset * VenueWorldScale.Factor + CrowdLifeMath.BalloonRise(progress), 0f);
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
            Vector3 pos = transform.position + new Vector3(0f, heightOffset * VenueWorldScale.Factor, 0f);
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
