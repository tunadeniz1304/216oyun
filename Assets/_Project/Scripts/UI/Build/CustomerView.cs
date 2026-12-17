using System;
using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Gece açıkken masasına kayan chibi müşterinin görünümü (UX-C / P5, H-12).
    /// Yol bulma yoktur: kapı konumundan koltuğa düz tween ile ilerler,
    /// varınca oturur; gece sonunda kapıya dönüp yok olur (controller temizler).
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
        private Vector3 _seatPosition;
        private Vector3 _doorPosition;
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
            UpdateFlip(doorPosition, seatPosition);
        }

        public void SetFacing(bool faceLeft)
        {
            if (_renderer != null) _renderer.flipX = faceLeft;
        }

        public void BeginExit()
        {
            if (_exiting) return;
            _exiting = true;
            IsSeated = false;
            ApplySeatedSprite(false);
        }

        private void Update()
        {
            Vector3 target = _exiting ? _doorPosition : _seatPosition;
            Vector3 lift = CharacterLift();
            Vector3 goal = target + lift;
            Vector3 toGoal = goal - transform.position;
            float distance = toGoal.magnitude;
            float step = moveSpeed * Time.deltaTime;
            if (distance <= Mathf.Max(0.02f, step))
            {
                transform.position = goal;
                if (_exiting)
                {
                    if (!_arrivedAtDoor)
                    {
                        _arrivedAtDoor = true;
                        if (ArrivedAtDoor != null) ArrivedAtDoor(this);
                    }
                }
                else
                {
                    if (!IsSeated)
                    {
                        IsSeated = true;
                        ApplySeatedSprite(true);
                    }
                }
                return;
            }
            if (IsSeated)
            {
                IsSeated = false;
                ApplySeatedSprite(false);
            }
            UpdateFlip(transform.position, goal);
            transform.position += toGoal.normalized * step;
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
