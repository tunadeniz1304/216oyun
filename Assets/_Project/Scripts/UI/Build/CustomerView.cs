using System;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Kapıdan koltuğa planlanan hücreleri izler. Erken çıkışta dahi yalnız
    /// yürünmüş kesimi tersine izler ve kapıda controller tarafından temizlenir.
    /// Hareket yönüne göre flipX D-25 ile uyumludur (sol/sağ ayna).
    /// RP-1: görünür chibi boyu 1.10 wu (≈90 px @1080p), ayak tabanı koltuk
    /// noktasına oturur ve altına temas gölgesi düşer.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class CustomerView : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 1.9f;
        // Görünür (alfa bbox) chibi boyu; sprite tuvalinin ~%75'i dolu.
        [SerializeField] private float targetHeight = 1.05f;

        public const float VisibleHeightFraction = 0.75f;
        public const float FootBottomFraction = 0.10f;

        private SpriteRenderer _renderer;
        private SpriteRenderer _shadow;
        private IsoWorldPosition[] _route;
        private Vector3 _origin;
        private Vector3 _feet;
        private int _next;
        private Color _tint;
        private bool _exiting;
        private bool _arrivedAtDoor;
        // P11C/P12 oturma pozu: koltukta yürüyüş sprite'ının yerine geçer; yoksa yürüyüş sprite'ı kalır.
        private Sprite _walkSprite;
        private Sprite _seatedSprite;
        private string _seatedSpriteKey = "";
        private bool _seatedSpriteApplied;

        public int CustomerIndex { get; private set; }
        public string SpriteKey { get; private set; }
        public string SeatedSpriteKey { get { return _seatedSpriteKey; } }
        public bool HasSeatedSprite { get { return _seatedSprite != null; } }
        public bool IsSeated { get; private set; }
        public bool IsExiting { get { return _exiting; } }
        public bool HasArrivedAtDoor { get { return _arrivedAtDoor; } }

        /// <summary>Kapıya vardıktan sonra controller'ın temizlik için tetiklediği olay.</summary>
        public event Action<CustomerView> ArrivedAtDoor;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null)
            {
                _renderer.sortingLayerName = "Default";
            }
        }

        public void Configure(int customerIndex, string spriteKey, Sprite sprite, Color tint,
            Vector3 doorPosition, Vector3 seatPosition, int sortingOrder)
        {
            Configure(customerIndex, spriteKey, sprite, tint, doorPosition, sortingOrder, null, "");
            UpdateFlip(doorPosition, seatPosition);
        }

        public void ConfigureRoute(VenueCustomerAssignment assignment, Vector3 origin, Sprite sprite,
            Color tint, Sprite seatedSprite)
        {
            _origin = origin;
            _route = assignment.Route;
            _next = 1;
            _feet = Point(0);
            _tint = tint;
            Configure(assignment.CustomerIndex, assignment.SpriteKey, sprite, tint, _feet,
                VenueSorting.WalkingOrder(_route[0].Y), seatedSprite, assignment.SeatedSpriteKey);
            UpdateFlip(_feet, Point(_next));
            UpdateFootPosition();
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
            _walkSprite = sprite;
            _seatedSprite = seatedSprite != null && !object.ReferenceEquals(seatedSprite, sprite) ? seatedSprite : null;
            _seatedSpriteKey = _seatedSprite != null ? (seatedSpriteKey ?? "") : "";
            _seatedSpriteApplied = false;
            _exiting = false;
            _arrivedAtDoor = false;
            IsSeated = false;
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
                    transform.localScale = new Vector3(0.18f, 0.62f, 1f);
                }
            }
            EnsureShadow(sortingOrder);
            transform.position = doorPosition + CharacterLift();
        }

        public void SetFacing(bool faceLeft)
        {
            if (_renderer != null) _renderer.flipX = faceLeft;
        }

        public void BeginExit()
        {
            if (_exiting) return;
            _exiting = true;
            _next = Mathf.Max(0, _next - 1);
            IsSeated = false;
            ApplySeatedSprite(false);
        }

        private void Update()
        {
            Advance(Time.deltaTime);
        }

        public void Advance(float deltaTime)
        {
            if (_route == null || IsSeated || _arrivedAtDoor) return;
            float step = moveSpeed * deltaTime;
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
                    IsSeated = true;
                    ApplySeatedSprite(true);
                    break;
                }
                _next += _exiting ? -1 : 1;
            }
            UpdateFootPosition();
            if (_arrivedAtDoor) ArrivedAtDoor?.Invoke(this);
        }

        private void UpdateFootPosition()
        {
            transform.position = _feet + CharacterLift();
            int order = VenueSorting.WalkingOrder(_feet.y - _origin.y);
            _renderer.sortingOrder = order;
            _shadow.sortingOrder = order - 1;
            float alpha = Mathf.Clamp01(Vector3.Distance(_feet, Point(0)) / 0.3f);
            _renderer.color = new Color(_tint.r, _tint.g, _tint.b, _tint.a * alpha);
            _shadow.color = new Color(0f, 0f, 0f, 0.32f * alpha);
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
        }

        private void UpdateFlip(Vector3 from, Vector3 to)
        {
            if (_renderer == null) return;
            float dx = to.x - from.x;
            if (dx < -0.05f) _renderer.flipX = true;
            else if (dx > 0.05f) _renderer.flipX = false;
        }

        // Sprite pivotu merkezdedir; ayak tabanı tuvalin altından ~%10
        // içeridedir. Taban noktası hedefe otursun diye gövde o kadar yukarı
        // kaldırılır (ölçeklenmiş yerel birim).
        private Vector3 CharacterLift()
        {
            float canvasWorld = 8f;
            float scale = Mathf.Abs(transform.localScale.y);
            if (_renderer != null && _renderer.sprite != null && _renderer.sprite.pixelsPerUnit > 0f)
            {
                canvasWorld = _renderer.sprite.rect.height / _renderer.sprite.pixelsPerUnit;
            }
            float lift = (0.5f - FootBottomFraction) * canvasWorld * scale;
            return new Vector3(0f, lift, 0f);
        }

        private void ApplySpriteScale(Sprite sprite)
        {
            if (sprite == null) return;
            float heightWorld = sprite.rect.height / Mathf.Max(1f, sprite.pixelsPerUnit);
            if (heightWorld <= 0f) return;
            float visibleWorld = heightWorld * VisibleHeightFraction;
            float scale = targetHeight / visibleWorld;
            transform.localScale = new Vector3(scale, scale, 1f);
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
            float scale = Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y));
            const float worldWidth = 0.62f;
            float worldHeight = worldWidth * 0.5f;
            _shadow.transform.localScale = new Vector3(worldWidth / scale, worldHeight / 0.5f / scale, 1f);
            // Taban dünyada hedef noktada; yerel karşılığı -lift/scale.
            _shadow.transform.localPosition = new Vector3(0f, -CharacterLift().y / scale, 0f);
            _shadow.color = new Color(0f, 0f, 0f, 0.32f);
            _shadow.sortingOrder = VenueSorting.ClampBelowUi(sortingOrder - 1);
        }
    }
}
