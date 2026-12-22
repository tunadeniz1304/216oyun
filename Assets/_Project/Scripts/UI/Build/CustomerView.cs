using System;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Kapıdan koltuşa planlanan hücreleri izler. Erken çıkışta dahi yalnız
    /// yürünmüş kesimi tersine izler ve kapıda controller tarafından temizlenir.
    /// Hareket yönüne göre flipX D-25 ile uyumludur (sol/sağ ayna).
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

        public const float VisibleHeightFraction = VenueWorldScale.CharacterVisibleHeightFraction;
        public const float FootBottomFraction = VenueWorldScale.CharacterFootBottomFraction;
        private const float ShadowWorldWidth = 0.62f;
        private const float PathArrivalEpsilon = 0.0001f;

        private SpriteRenderer _renderer;
        private SpriteRenderer _shadow;
        private IsoWorldPosition[] _route;
        private Vector3 _origin;
        private Vector3 _feet;
        private int _next;
        private Color _tint;
        private bool _exiting;
        private bool _arrivedAtDoor;
        private bool _walkToActive;
        private bool _moving;
        private bool _inboundHadPath;
        private bool _fadeFromStart;
        // HE-29: müşteri kapı açıklığındayken tam görünsün; uzun belirme onu kapının yanında gösteriyordu.
        private const float EntryFadeDistance = 0.1f;
        // P11C/P12 oturma pozu: koltukta yürüyüş sprite'ının yerine geçer; yoksa yürüyüş sprite'ı kalır.
        private Sprite _walkSprite;
        private Sprite _seatedSprite;
        private string _seatedSpriteKey = "";
        private bool _seatedSpriteApplied;

        // FP-1: mantıksal taban (ayak) noktası animasyondan ayrıdır; görünür
        // kayma transform.position'a fark (delta) olarak eklenir. Böylece
        // CrowdIdleBob'un LateUpdate'te eklediği bob farkı korunur.
        private Vector3 _appliedFeet;
        private Vector3 _appliedVisualOffset;
        private Vector3 _baseScale = Vector3.one;
        private float _liftBase;
        private float _bounceWorld;
        private float _speedScale = 1f;
        private float _stepPhase;
        private float _walkTime;
        private bool _sitActive;
        private float _sitElapsed;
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
        public bool IsMoving { get { return _moving; } }
        /// <summary>FP-1b: mantıksal ayak tabanı (animasyon/bob hariç).</summary>
        public Vector3 GroundPosition { get { return _feet; } }
        /// <summary>FP-1: oturma squash'ı bitince ya da duran ayakta figürde idle bob devralabilir.</summary>
        public bool CanIdleBob { get { return !_moving && !_sitActive && !_exiting && !_arrivedAtDoor; } }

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
            _feet = doorPosition;
            Configure(customerIndex, spriteKey, sprite, tint, doorPosition, sortingOrder, null, "");
            UpdateFlip(doorPosition, seatPosition);
        }

        public void ConfigureRoute(VenueCustomerAssignment assignment, Vector3 origin, Sprite sprite,
            Color tint, Sprite seatedSprite)
        {
            _origin = origin;
            _route = assignment.Route;
            _next = _route != null && _route.Length > 1 ? 1 : 0;
            _feet = Point(0);
            _tint = tint;
            bool hadPath = _route != null && _route.Length > 1
                && Vector3.Distance(Point(0), Point(_route.Length - 1)) > 0.02f;
            Configure(assignment.CustomerIndex, assignment.SpriteKey, sprite, tint, _feet,
                VenueSorting.WalkingOrder(_route[0].Y), seatedSprite, assignment.SeatedSpriteKey);
            _inboundHadPath = hadPath;
            _fadeFromStart = true;
            _moving = hadPath;
            if (_route != null && _route.Length > 1)
            {
                UpdateFlip(_feet, Point(_next));
                UpdateFootPosition();
                ApplyPose(1f, 1f, 0f, 0f, 1f);
            }
        }

        private Vector3 Point(int index)
        {
            return _origin + new Vector3(_route[index].X, _route[index].Y, 0f);
        }

        private void Configure(int customerIndex, string spriteKey, Sprite sprite, Color tint,
            Vector3 doorPosition, int sortingOrder,
            Sprite seatedSprite, string seatedSpriteKey)
        {
            CustomerIndex = customerIndex;
            SpriteKey = spriteKey ?? "";
            _tint = tint;
            _walkSprite = sprite;
            _seatedSprite = seatedSprite != null && !object.ReferenceEquals(seatedSprite, sprite) ? seatedSprite : null;
            _seatedSpriteKey = _seatedSprite != null ? (seatedSpriteKey ?? "") : "";
            _seatedSpriteApplied = false;
            _exiting = false;
            _arrivedAtDoor = false;
            _walkToActive = false;
            _moving = false;
            _sitActive = false;
            _sitElapsed = 0f;
            _inboundHadPath = false;
            _fadeFromStart = false;
            IsSeated = false;
            // FP-1: müşteri başına deterministik hız ±%15 ve adım fazı.
            _speedScale = CrowdWalkMath.SpeedScaleFor(customerIndex);
            _stepPhase = CrowdWalkMath.StepPhaseFor(customerIndex);
            _walkTime = 0f;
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
            _appliedFeet = doorPosition;
            _appliedVisualOffset = new Vector3(0f, _liftBase, 0f);
            transform.position = doorPosition + _appliedVisualOffset;
            EnsureShadow(sortingOrder);
            ApplyShadowPose(1f);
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
        /// FP-1b: genel gezinme API'si — mevcut ayak tabanından hedefe yürür.
        /// Hareket #171 rota noktaları üzerinden ilerler (iki noktalı dünya hedefi);
        /// görsel his (adım zıplaması/squash/yalpalama) korunur. Varışta oturma
        /// pozu/squash'ı uygulanmaz; ayakta idle bob'a döner.
        /// </summary>
        public void WalkTo(Vector3 target)
        {
            WalkPath(new[] { target });
        }

        /// <summary>M13-QA-09: ara noktalardan geçerek son noktaya yürür (engelleri dolaşır).</summary>
        public void WalkPath(Vector3[] points)
        {
            if (points == null || points.Length == 0) return;
            if (_exiting || _arrivedAtDoor) return;
            IsSeated = false;
            _sitActive = false;
            _sitElapsed = 0f;
            ApplySeatedSprite(false);
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_bounceWorld <= 0f) _bounceWorld = ResolveBounceWorld();
            Vector3 start = _feet;
            _walkToActive = false;
            _fadeFromStart = false;
            Vector3 target = points[points.Length - 1];
            if (points.Length == 1 && Vector3.Distance(start, target) <= 0.02f)
            {
                _feet = target;
                _route = null;
                _next = 0;
                _moving = false;
                _inboundHadPath = false;
                UpdateFootPosition();
                ApplyPose(1f, 1f, 0f, 0f, 1f);
                return;
            }
            _route = new IsoWorldPosition[points.Length + 1];
            _route[0] = new IsoWorldPosition(start.x - _origin.x, start.y - _origin.y);
            for (int i = 0; i < points.Length; i++)
                _route[i + 1] = new IsoWorldPosition(points[i].x - _origin.x, points[i].y - _origin.y);
            _next = 1;
            _walkToActive = true;
            _moving = true;
            _inboundHadPath = false;
            _walkTime = 0f;
            UpdateFlip(start, points[0]);
            ApplyPose(1f, 1f, 0f, 0f, 1f);
        }

        public void BeginExit()
        {
            if (_exiting) return;
            _exiting = true;
            _next = Mathf.Max(0, _next - 1);
            IsSeated = false;
            _sitActive = false;
            _sitElapsed = 0f;
            _walkToActive = false;
            ApplySeatedSprite(false);
            _moving = _route != null && _route.Length > 1;
            _walkTime = 0f;
            if (_route != null && _route.Length > 0) UpdateFlip(_feet, Point(_next));
            ApplyPose(1f, 1f, 0f, 0f, 1f);
        }

        private void Update()
        {
            if (_arrivedAtDoor) return;
            if (_moving)
            {
                Advance(Time.deltaTime);
                return;
            }
            if (_sitActive) TickSit();
        }

        public void Advance(float deltaTime)
        {
            if (_route == null || IsSeated || _arrivedAtDoor || !_moving) return;
            float dt = Mathf.Max(0f, deltaTime);
            float step = moveSpeed * _speedScale * dt;
            bool arrivedAtSeat = false;
            bool arrivedAtTarget = false;
            while (step > 0f)
            {
                Vector3 target = Point(_next);
                UpdateFlip(_feet, target);
                float distance = Vector3.Distance(_feet, target);
                _feet = Vector3.MoveTowards(_feet, target, step);
                if (step < distance) break;
                step -= distance;
                if (_exiting && _next == 0)
                {
                    _arrivedAtDoor = true;
                    break;
                }
                if (!_exiting && _next == _route.Length - 1)
                {
                    if (_walkToActive) arrivedAtTarget = true;
                    else arrivedAtSeat = true;
                    break;
                }
                _next += _exiting ? -1 : 1;
            }
            _walkTime += dt;
            UpdateFootPosition();
            if (_arrivedAtDoor)
            {
                _moving = false;
                _walkToActive = false;
                _sitActive = false;
                _sitElapsed = 0f;
                IsSeated = false;
                ApplySeatedSprite(false);
                ApplyPose(1f, 1f, 0f, 0f, 1f);
                if (ArrivedAtDoor != null) ArrivedAtDoor(this);
                return;
            }
            if (arrivedAtTarget)
            {
                _moving = false;
                _walkToActive = false;
                IsSeated = false;
                _sitActive = false;
                _sitElapsed = 0f;
                _route = null;
                _next = 0;
                ApplySeatedSprite(false);
                UpdateFootPosition();
                ApplyPose(1f, 1f, 0f, 0f, 1f);
                if (ArrivedAtTarget != null) ArrivedAtTarget(this);
                return;
            }
            if (arrivedAtSeat)
            {
                IsSeated = true;
                _moving = false;
                ApplySeatedSprite(true);
                UpdateFootPosition();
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
                return;
            }
            ApplyWalkPose();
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
            // HE-50: bob genliği 2–4 px, dünya ölçeğiyle ölçeklenir; durunca ve Reduce Motion'da 0.
            float bobPixels = CrowdWalkMath.WalkBobPixels(
                phase, _moving ? 1f : 0f, A11ySettings.ReduceMotion, VenueWorldScale.Factor);
            float bounceWorld = _bounceWorld * (bobPixels / CrowdWalkMath.BouncePixels);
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
            Vector3 delta = (_feet - _appliedFeet) + (visualOffset - _appliedVisualOffset);
            if (delta.sqrMagnitude > 0.0000000001f) transform.position += delta;
            _appliedFeet = _feet;
            _appliedVisualOffset = visualOffset;
            ApplyShadowPose(shadowFactor);
        }

        private void UpdateFootPosition()
        {
            int order = VenueSorting.WalkingOrder(_feet.y - _origin.y);
            if (_renderer != null) _renderer.sortingOrder = order;
            if (_shadow != null) _shadow.sortingOrder = order - 1;
            float alpha = 1f;
            if (_fadeFromStart && _route != null && _route.Length > 0)
            {
                alpha = Mathf.Clamp01(Vector3.Distance(_feet, Point(0)) / EntryFadeDistance);
            }
            if (_renderer != null)
            {
                _renderer.color = new Color(_tint.r, _tint.g, _tint.b, _tint.a * alpha);
            }
            if (_shadow != null)
            {
                _shadow.color = new Color(0f, 0f, 0f, 0.32f * alpha);
            }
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

        // Sprite pivotu merkezdedir; ayak tabanı tuvalin altından ~%10
        // içeridedir. Taban noktası hedefe otursun diye gövde o kadar yukarı
        // kaldırılır (ölçeklenmiş yerel birim).
        private void ApplySpriteScale(Sprite sprite)
        {
            if (sprite == null) return;
            float heightWorld = sprite.rect.height / Mathf.Max(1f, sprite.pixelsPerUnit);
            if (heightWorld <= 0f) return;
            // M13-F: görünür boy dünya ölçeği faktörüyle çarpılır; lift ölçekle orantılı
            // olduğundan ayak noktası (çapa) ölçekten bağımsız sabit kalır.
            float scale = VenueWorldScale.CharacterUniformScale(heightWorld, targetHeight);
            _baseScale = new Vector3(scale, scale, 1f);
            _liftBase = VenueWorldScale.CharacterFootLift(heightWorld, scale);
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
            float width = ShadowWorldWidth * VenueWorldScale.Factor * Mathf.Max(0.01f, shadowFactor);
            // Taban dünyada ayak hizasında (bob/animasyon dikey kayması hariç);
            // gölge ölçeği babanın animasyonlu ölçeğini telafi eder.
            _shadow.transform.localScale = new Vector3(width / rootScaleX, width / rootScaleY, 1f);
            Vector3 groundWorld = new Vector3(transform.position.x,
                transform.position.y - _appliedVisualOffset.y, transform.position.z);
            _shadow.transform.localPosition = transform.InverseTransformPoint(groundWorld);
        }
    }
}
