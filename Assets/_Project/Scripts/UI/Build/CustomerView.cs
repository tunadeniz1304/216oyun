using System;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Gece açıkken masasına yürüyen chibi müşterinin görünümü (UX-C / P5, H-12).
    /// Yol bulma yoktur: kapı konumundan koltuğa izometrik iki bacaklı görsel
    /// yolla (önce bir izometrik eksen, sonra diğeri) ilerler, varınca kısa bir
    /// "oturma" squash'ıyla oturur; gece sonunda kapıya dönüp yok olur (controller
    /// temizler). Hareket yönüne göre flipX D-25 ile uyumludur (sol/sağ ayna).
    /// RP-1: görünür chibi boyu 1.10 wu (≈90 px @1080p), ayak tabanı koltuk
    /// noktasına oturur ve altına temas gölgesi düşer.
    /// FP-1: yürürken adım zıplaması (~4 px, ~2.5 adım/sn), temas anında kısa
    /// squash/stretch (x 1.06 / y 0.94), adımla senkron ±4° yalpalama, zıplamayla
    /// küçülen gölge; müşteri başına deterministik hız ±%15 ve adım fazı;
    /// varışta 0.15 sn oturma squash'ı sonrası CrowdIdleBob devralır.
    /// Reduce Motion açıkken tüm görsel genlikler %90 azalır.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class CustomerView : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 1.9f;
        // Görünür (alfa bbox) chibi boyu; sprite tuvalinin ~%75'i dolu.
        [SerializeField] private float targetHeight = 1.05f;

        public const float VisibleHeightFraction = 0.75f;
        public const float FootBottomFraction = 0.10f;
        private const float ShadowWorldWidth = 0.62f;
        private const float PathArrivalEpsilon = 0.0001f;

        private SpriteRenderer _renderer;
        private SpriteRenderer _shadow;
        private Vector3 _seatPosition;
        private Vector3 _doorPosition;
        private bool _walkToActive;
        private bool _exiting;
        private bool _arrivedAtDoor;
        // P11C/P12 oturma pozu: koltukta yürüyüş sprite'ının yerine geçer; yoksa yürüyüş sprite'ı kalır.
        private Sprite _walkSprite;
        private Sprite _seatedSprite;
        private string _seatedSpriteKey = "";
        private bool _seatedSpriteApplied;

        // FP-1: mantıksal taban (ayak) noktası animasyondan ayrıdır; görünür
        // kayma transform.position'a fark (delta) olarak eklenir. Böylece
        // CrowdIdleBob'un LateUpdate'te eklediği bob farkı korunur.
        private Vector3 _groundPosition;
        private Vector3 _pathCorner;
        private Vector3 _pathEnd;
        private int _legIndex;
        private bool _pathActive;
        private bool _inboundHadPath;
        private bool _sitActive;
        private float _sitElapsed;
        private float _speedScale = 1f;
        private float _stepPhase;
        private float _walkTime;
        private float _bounceWorld;
        private Vector3 _baseScale = Vector3.one;
        private float _liftBase;
        private Vector3 _appliedGroundPosition;
        private Vector3 _appliedVisualOffset;
        private float _currentScaleX = 1f;
        private float _currentScaleY = 1f;
        private float _visualRotationZ;

        public int CustomerIndex { get; private set; }
        public string SpriteKey { get; private set; }
        public string SeatedSpriteKey { get { return _seatedSpriteKey; } }
        public bool HasSeatedSprite { get { return _seatedSprite != null; } }
        public bool IsSeated { get; private set; }
        public bool IsExiting { get { return _exiting; } }
        public bool HasArrivedAtDoor { get { return _arrivedAtDoor; } }
        /// <summary>FP-1: yürüyüş yalpalama/oturma dönüşü; CrowdIdleBob buna ekler.</summary>
        public float VisualRotationZ { get { return _visualRotationZ; } }
        /// <summary>FP-1b: gezinme/yürüyüş yolu sürüyor mu (kapı→koltuk, ambient hedef, çıkış)?</summary>
        public bool IsMoving { get { return _pathActive; } }
        /// <summary>FP-1b: mantıksal ayak tabanı (animasyon/bob hariç).</summary>
        public Vector3 GroundPosition { get { return _groundPosition; } }
        /// <summary>FP-1: oturma squash'ı bitince ya da duran ayakta figürde idle bob devralabilir.</summary>
        public bool CanIdleBob { get { return !_pathActive && !_sitActive && !_exiting && !_arrivedAtDoor; } }

        /// <summary>Kapıya vardıktan sonra controller'ın temizlik için tetiklediği olay.</summary>
        public event Action<CustomerView> ArrivedAtDoor;
        /// <summary>FP-1b: WalkTo hedefine varınca tetiklenir.</summary>
        public event Action<CustomerView> ArrivedAtTarget;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null)
            {
                _renderer.sortingLayerName = "Default";
            }
            _bounceWorld = ResolveBounceWorld();
        }

        public void Configure(int customerIndex, string spriteKey, Sprite sprite, Color tint,
            Vector3 doorPosition, Vector3 seatPosition, int sortingOrder)
        {
            Configure(customerIndex, spriteKey, sprite, tint, doorPosition, seatPosition, sortingOrder, null, "");
        }

        public void Configure(int customerIndex, string spriteKey, Sprite sprite, Color tint,
            Vector3 doorPosition, Vector3 seatPosition, int sortingOrder,
            Sprite seatedSprite, string seatedSpriteKey)
        {
            CustomerIndex = customerIndex;
            SpriteKey = spriteKey ?? "";
            _walkSprite = sprite;
            _seatedSprite = seatedSprite != null && !object.ReferenceEquals(seatedSprite, sprite) ? seatedSprite : null;
            _seatedSpriteKey = _seatedSprite != null ? (seatedSpriteKey ?? "") : "";
            _seatedSpriteApplied = false;
            _doorPosition = doorPosition;
            _seatPosition = seatPosition;
            _exiting = false;
            _arrivedAtDoor = false;
            _walkToActive = false;
            IsSeated = false;
            // FP-1: müşteri başına deterministik hız ±%15 ve adım fazı.
            _speedScale = CrowdWalkMath.SpeedScaleFor(customerIndex);
            _stepPhase = CrowdWalkMath.StepPhaseFor(customerIndex);
            _walkTime = 0f;
            _groundPosition = doorPosition;
            _pathEnd = seatPosition;
            _pathCorner = CrowdWalkMath.IsoCorner(doorPosition, seatPosition);
            _legIndex = 0;
            _pathActive = true;
            _sitActive = false;
            _sitElapsed = 0f;
            float pathDistance = Vector3.Distance(doorPosition, seatPosition);
            _inboundHadPath = pathDistance > 0.02f;
            _currentScaleX = 1f;
            _currentScaleY = 1f;
            _visualRotationZ = 0f;
            if (_bounceWorld <= 0f) _bounceWorld = ResolveBounceWorld();
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null)
            {
                _renderer.sortingLayerName = "Default";
                _renderer.sortingOrder = sortingOrder;
                _renderer.color = tint;
                if (sprite != null)
                {
                    _renderer.sprite = sprite;
                    ApplySpriteScale(sprite);
                }
                else
                {
                    _baseScale = new Vector3(0.18f, 0.62f, 1f);
                    _liftBase = (0.5f - FootBottomFraction) * 8f * 0.62f;
                }
            }
            transform.localScale = _baseScale;
            transform.localRotation = Quaternion.identity;
            _appliedGroundPosition = doorPosition;
            _appliedVisualOffset = new Vector3(0f, _liftBase, 0f);
            transform.position = doorPosition + _appliedVisualOffset;
            EnsureShadow(sortingOrder);
            UpdateFlip(doorPosition, seatPosition);
        }

        public void SetFacing(bool faceLeft)
        {
            if (_renderer != null) _renderer.flipX = faceLeft;
        }

        /// <summary>FP-1b: gezinirken ayak hücresine göre derinlik sıralamasını günceller.</summary>
        public void SetSortingOrder(int sortingOrder)
        {
            if (_renderer != null) _renderer.sortingOrder = sortingOrder;
            if (_shadow != null) _shadow.sortingOrder = VenueSorting.ClampBelowUi(sortingOrder - 1);
        }

        /// <summary>
        /// FP-1b: genel gezinme API'si — mevcut ayak tabanından hedefe FP-1
        /// izometrik iki bacaklı yoluyla yürür (adım zıplaması/squash/yalpalama).
        /// Varışta oturma pozu/squash'ı uygulanmaz; ayakta idle bob'a döner.
        /// </summary>
        public void WalkTo(Vector3 target)
        {
            if (_exiting || _arrivedAtDoor) return;
            IsSeated = false;
            _sitActive = false;
            _sitElapsed = 0f;
            ApplySeatedSprite(false);
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            Vector3 start = _groundPosition;
            _pathEnd = target;
            _legIndex = 0;
            _walkTime = 0f;
            if (Vector3.Distance(start, target) <= 0.02f)
            {
                _groundPosition = target;
                _pathCorner = target;
                _pathActive = false;
                _walkToActive = false;
                ApplyPose(1f, 1f, 0f, 0f, 1f);
                return;
            }
            _pathCorner = CrowdWalkMath.IsoCorner(start, target);
            _pathActive = true;
            _walkToActive = true;
            ApplyPose(1f, 1f, 0f, 0f, 1f);
            UpdateFlip(start, _pathCorner);
        }

        public void BeginExit()
        {
            if (_exiting) return;
            _exiting = true;
            IsSeated = false;
            _sitActive = false;
            _sitElapsed = 0f;
            _walkToActive = false;
            ApplySeatedSprite(false);
            // Çıkış yolu mevcut taban noktadan kapıya iki izometrik bacaklıdır;
            // yürüyüş animasyonu yeniden başlar.
            _pathCorner = CrowdWalkMath.IsoCorner(_groundPosition, _doorPosition);
            _pathEnd = _doorPosition;
            _legIndex = 0;
            _pathActive = true;
            _walkTime = 0f;
            ApplyPose(1f, 1f, 0f, 0f, 1f);
            UpdateFlip(_groundPosition, _pathCorner);
        }

        private void Update()
        {
            if (_arrivedAtDoor) return;
            if (_pathActive)
            {
                TickWalk();
                return;
            }
            if (_sitActive) TickSit();
        }

        private void TickWalk()
        {
            float budget = moveSpeed * _speedScale * Time.deltaTime;
            if (AdvancePath(budget))
            {
                OnReachedPathEnd();
                return;
            }
            _walkTime += Time.deltaTime;
            UpdateFlip(_groundPosition, CurrentLegTarget());
            ApplyWalkPose();
        }

        private Vector3 CurrentLegTarget()
        {
            return _legIndex == 0 ? _pathCorner : _pathEnd;
        }

        // Bütçeyi bacaklar arasında taşırarak izometrik köşe üzerinden ilerler.
        private bool AdvancePath(float budget)
        {
            float remaining = Mathf.Max(0f, budget);
            while (_legIndex < 2)
            {
                Vector3 target = _legIndex == 0 ? _pathCorner : _pathEnd;
                Vector3 toTarget = target - _groundPosition;
                float distance = toTarget.magnitude;
                if (distance <= PathArrivalEpsilon)
                {
                    _groundPosition = target;
                    _legIndex++;
                    continue;
                }
                if (remaining >= distance)
                {
                    _groundPosition = target;
                    remaining -= distance;
                    _legIndex++;
                    continue;
                }
                _groundPosition += toTarget * (remaining / distance);
                return false;
            }
            return true;
        }

        private void OnReachedPathEnd()
        {
            _pathActive = false;
            if (_exiting)
            {
                _groundPosition = _doorPosition;
                _arrivedAtDoor = true;
                ApplyPose(1f, 1f, 0f, 0f, 1f);
                if (ArrivedAtDoor != null) ArrivedAtDoor(this);
                return;
            }
            if (_walkToActive)
            {
                _walkToActive = false;
                _groundPosition = _pathEnd;
                IsSeated = false;
                _sitActive = false;
                _sitElapsed = 0f;
                ApplySeatedSprite(false);
                ApplyPose(1f, 1f, 0f, 0f, 1f);
                if (ArrivedAtTarget != null) ArrivedAtTarget(this);
                return;
            }
            _groundPosition = _seatPosition;
            IsSeated = true;
            ApplySeatedSprite(true);
            if (_inboundHadPath)
            {
                _sitActive = true;
                _sitElapsed = 0f;
                ApplySitPose(0f);
            }
            else
            {
                _sitActive = false;
                ApplyPose(1f, 1f, 0f, 0f, 1f);
            }
        }

        private void TickSit()
        {
            _sitElapsed += Time.deltaTime;
            if (_sitElapsed >= CrowdWalkMath.SitDuration)
            {
                _sitActive = false;
                _sitElapsed = 0f;
                ApplyPose(1f, 1f, 0f, 0f, 1f);
                return;
            }
            ApplySitPose(_sitElapsed / CrowdWalkMath.SitDuration);
        }

        private void ApplyWalkPose()
        {
            float motion = CrowdWalkMath.MotionScale(A11ySettings.ReduceMotion);
            float phase = CrowdWalkMath.StepPhaseAt(_walkTime, _stepPhase);
            float bounce01 = CrowdWalkMath.BounceUnit(phase);
            float scaleX = CrowdWalkMath.WalkScaleX(phase, motion);
            float scaleY = CrowdWalkMath.WalkScaleY(phase, motion);
            float bounceWorld = _bounceWorld * bounce01 * motion;
            float waddle = CrowdWalkMath.WaddleAngle(phase, motion);
            float shadowFactor = CrowdWalkMath.ShadowScale(bounce01 * motion);
            ApplyPose(scaleX, scaleY, bounceWorld, waddle, shadowFactor);
        }

        private void ApplySitPose(float progress01)
        {
            float motion = CrowdWalkMath.MotionScale(A11ySettings.ReduceMotion);
            float scaleX = CrowdWalkMath.SitScaleX(progress01, motion);
            float scaleY = CrowdWalkMath.SitScaleY(progress01, motion);
            ApplyPose(scaleX, scaleY, 0f, 0f, 1f);
        }

        // Ölçek dönüşümü ayak tabanını taban noktasında tutar (y ölçeği kadar
        // merkezi yukarı kaydırır); pozisyon fark olarak eklenir ki CrowdIdleBob
        // veya test kaynaklı dış konum kaymaları korunabilsin.
        private void ApplyPose(float scaleX, float scaleY, float bounceWorld, float rotationZ, float shadowFactor)
        {
            _currentScaleX = scaleX;
            _currentScaleY = scaleY;
            _visualRotationZ = rotationZ;
            transform.localScale = new Vector3(_baseScale.x * scaleX, _baseScale.y * scaleY, _baseScale.z);
            transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            Vector3 visualOffset = new Vector3(0f, _liftBase * scaleY + bounceWorld, 0f);
            Vector3 delta = (_groundPosition - _appliedGroundPosition) + (visualOffset - _appliedVisualOffset);
            if (delta.sqrMagnitude > 0.0000000001f) transform.position += delta;
            _appliedGroundPosition = _groundPosition;
            _appliedVisualOffset = visualOffset;
            ApplyShadowPose(shadowFactor);
        }

        // Oturma pozu yalnız koltuktayken (ve çıkışta değilken) yürüyüş sprite'ının
        // yerine geçer; aynı 768x1024 tuval olduğundan ölçek/kaldırma değişmez.
        private void ApplySeatedSprite(bool seated)
        {
            if (_renderer == null) return;
            bool useSeated = seated && _seatedSprite != null && !_exiting;
            if (useSeated == _seatedSpriteApplied) return;
            Sprite target = useSeated ? _seatedSprite : _walkSprite;
            if (target == null) return;
            _seatedSpriteApplied = useSeated;
            _renderer.sprite = target;
            ApplySpriteScale(target);
            transform.localScale = new Vector3(_baseScale.x * _currentScaleX, _baseScale.y * _currentScaleY, _baseScale.z);
        }

        private void UpdateFlip(Vector3 from, Vector3 to)
        {
            if (_renderer == null) return;
            float dx = to.x - from.x;
            if (dx < -0.05f) _renderer.flipX = true;
            else if (dx > 0.05f) _renderer.flipX = false;
        }

        private static float ResolveBounceWorld()
        {
            Camera cam = Camera.main;
            if (cam == null) return CrowdLifeMath.PixelsToWorld(CrowdWalkMath.BouncePixels, 1080f, 5f);
            return CrowdLifeMath.PixelsToWorld(CrowdWalkMath.BouncePixels, Screen.height, cam.orthographicSize);
        }

        private void ApplySpriteScale(Sprite sprite)
        {
            if (sprite == null) return;
            float heightWorld = sprite.rect.height / Mathf.Max(1f, sprite.pixelsPerUnit);
            if (heightWorld <= 0f) return;
            float visibleWorld = heightWorld * VisibleHeightFraction;
            float scale = targetHeight / visibleWorld;
            _baseScale = new Vector3(scale, scale, 1f);
            _liftBase = (0.5f - FootBottomFraction) * heightWorld * scale;
        }

        private void EnsureShadow(int sortingOrder)
        {
            if (_shadow == null)
            {
                var obj = new GameObject("Shadow");
                obj.transform.SetParent(transform, false);
                _shadow = obj.AddComponent<SpriteRenderer>();
                _shadow.sprite = ItemPlacementView.GetContactShadowSprite();
                _shadow.sortingLayerName = "Default";
            }
            if (_shadow.sprite == null) _shadow.sprite = ItemPlacementView.GetContactShadowSprite();
            _shadow.color = new Color(0f, 0f, 0f, 0.32f);
            _shadow.sortingOrder = VenueSorting.ClampBelowUi(sortingOrder - 1);
            ApplyShadowPose(1f);
        }

        private void ApplyShadowPose(float shadowFactor)
        {
            if (_shadow == null) return;
            float rootScaleX = Mathf.Max(0.0001f, Mathf.Abs(transform.localScale.x));
            float rootScaleY = Mathf.Max(0.0001f, Mathf.Abs(transform.localScale.y));
            float width = ShadowWorldWidth * Mathf.Max(0.01f, shadowFactor);
            // Taban dünyada ayak hizasında (bob/animasyon dikey kayması hariç);
            // gölge ölçeği babanın animasyonlu ölçeğini telafi eder.
            _shadow.transform.localScale = new Vector3(width / rootScaleX, width / rootScaleY, 1f);
            Vector3 groundWorld = new Vector3(transform.position.x,
                transform.position.y - _appliedVisualOffset.y, transform.position.z);
            _shadow.transform.localPosition = transform.InverseTransformPoint(groundWorld);
        }
    }
}
