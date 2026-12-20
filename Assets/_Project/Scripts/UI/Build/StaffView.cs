using HouseEdge.Simulation;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Gece vardiyasındaki personelin görünümü (UX-C / P5, H-12):
    /// krupiye masasının arkasında, garson/barmen bar yanında durur.
    /// Cinsiyet/varyant sprite'ı kimliğe göre planlayıcıda seçilir;
    /// bu görünüm yalnızca verilen sprite'ı doğru sorting ile çizer.
    /// RP-1: görünür chibi boyu 1.10 wu, ayak tabanı zemine oturur,
    /// altına temas gölgesi düşer.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class StaffView : MonoBehaviour
    {
        [SerializeField] private float targetHeight = 1.05f;

        private SpriteRenderer _renderer;
        private SpriteRenderer _shadow;

        public string StaffId { get; private set; }
        public string SpriteKey { get; private set; }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null) _renderer.sortingLayerName = "Default";
        }

        public void Configure(string staffId, string spriteKey, Sprite sprite, Color tint, Vector3 position, int sortingOrder, bool faceLeft)
        {
            StaffId = staffId ?? "";
            SpriteKey = spriteKey ?? "";
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null)
            {
                _renderer.sortingLayerName = "Default";
                _renderer.sortingOrder = sortingOrder;
                _renderer.color = tint;
                _renderer.flipX = faceLeft;
                if (sprite != null)
                {
                    _renderer.sprite = sprite;
                    float heightWorld = sprite.rect.height / Mathf.Max(1f, sprite.pixelsPerUnit);
                    if (heightWorld > 0f)
                    {
                        // M13-F: dünya ölçeği faktörü (ayak noktası lift ile sabit kalır).
                        float scale = VenueWorldScale.CharacterUniformScale(heightWorld, targetHeight);
                        transform.localScale = new Vector3(scale, scale, 1f);
                    }
                }
                else
                {
                    transform.localScale = new Vector3(0.18f, 0.62f, 1f);
                }
            }
            EnsureShadow(sortingOrder, sprite);
            float canvasWorld = sprite != null && sprite.pixelsPerUnit > 0f
                ? sprite.rect.height / sprite.pixelsPerUnit : 8f;
            float scaleY = Mathf.Max(0.01f, Mathf.Abs(transform.localScale.y));
            float lift = (0.5f - CustomerView.FootBottomFraction) * canvasWorld * scaleY;
            transform.position = position + new Vector3(0f, lift, 0f);
            // FP-2: personel canlılığı (idle salınım, dağıt jesti, devriye).
            StaffLife life = GetComponent<StaffLife>();
            if (life == null) life = gameObject.AddComponent<StaffLife>();
            life.Configure(StaffId, SpriteKey, faceLeft, sortingOrder);
        }

        private void EnsureShadow(int sortingOrder, Sprite sprite)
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
            float worldWidth = 0.62f * VenueWorldScale.Factor;
            float worldHeight = worldWidth * 0.5f;
            _shadow.transform.localScale = new Vector3(worldWidth / scale, worldHeight / 0.5f / scale, 1f);
            float canvasWorld = sprite != null && sprite.pixelsPerUnit > 0f
                ? sprite.rect.height / sprite.pixelsPerUnit : 8f;
            float lift = (0.5f - CustomerView.FootBottomFraction) * canvasWorld * scale;
            _shadow.transform.localPosition = new Vector3(0f, -lift / scale, 0f);
            _shadow.color = new Color(0f, 0f, 0f, 0.32f);
            _shadow.sortingOrder = VenueSorting.ClampBelowUi(sortingOrder - 1);
        }
    }
}
