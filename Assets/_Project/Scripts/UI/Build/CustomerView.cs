using System;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Gece açıkken masasına kayan chibi müşterinin görünümü (UX-C / P5, H-12).
    /// Yol bulma yoktur: kapı konumundan koltuğa düz tween ile ilerler,
    /// varınca oturur; gece sonunda kapıya dönüp yok olur (controller temizler).
    /// Hareket yönüne göre flipX D-25 ile uyumludur (sol/sağ ayna).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class CustomerView : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 1.9f;
        [SerializeField] private float targetHeight = 0.95f;

        private SpriteRenderer _renderer;
        private Vector3 _seatPosition;
        private Vector3 _doorPosition;
        private bool _exiting;
        private bool _arrivedAtDoor;

        public int CustomerIndex { get; private set; }
        public string SpriteKey { get; private set; }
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
            CustomerIndex = customerIndex;
            SpriteKey = spriteKey ?? "";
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
                    transform.localScale = new Vector3(0.5f, targetHeight, 1f);
                }
            }
            transform.position = doorPosition + CharacterLift(sprite);
            UpdateFlip(doorPosition, seatPosition);
        }

        public void BeginExit()
        {
            if (_exiting) return;
            _exiting = true;
            IsSeated = false;
        }

        private void Update()
        {
            Vector3 target = _exiting ? _doorPosition : _seatPosition;
            Vector3 lift = CharacterLift(_renderer != null ? _renderer.sprite : null);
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
                    IsSeated = true;
                }
                return;
            }
            IsSeated = false;
            UpdateFlip(transform.position, goal);
            transform.position += toGoal.normalized * step;
        }

        private void UpdateFlip(Vector3 from, Vector3 to)
        {
            if (_renderer == null) return;
            float dx = to.x - from.x;
            if (dx < -0.05f) _renderer.flipX = true;
            else if (dx > 0.05f) _renderer.flipX = false;
        }

        // Sprite merkezi genelde görselin ortasıdır; ayakların koltuk noktasına
        // oturması için gövdeyi hedef yüksekliğin yarısı kadar yukarı kaldır.
        private Vector3 CharacterLift(Sprite sprite)
        {
            return new Vector3(0f, targetHeight * 0.42f, 0f);
        }

        private void ApplySpriteScale(Sprite sprite)
        {
            if (sprite == null) return;
            float heightWorld = sprite.rect.height / Mathf.Max(1f, sprite.pixelsPerUnit);
            if (heightWorld <= 0f) return;
            float scale = targetHeight / heightWorld;
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
