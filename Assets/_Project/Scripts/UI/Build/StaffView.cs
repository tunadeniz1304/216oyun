using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Gece vardiyasındaki personelin görünümü (UX-C / P5, H-12):
    /// krupiye masasının arkasında, garson/barmen bar yanında durur.
    /// Cinsiyet/varyant sprite'ı kimliğe göre planlayıcıda seçilir;
    /// bu görünüm yalnızca verilen sprite'ı doğru sorting ile çizer.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class StaffView : MonoBehaviour
    {
        [SerializeField] private float targetHeight = 0.95f;

        private SpriteRenderer _renderer;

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
                        float scale = targetHeight / heightWorld;
                        transform.localScale = new Vector3(scale, scale, 1f);
                    }
                }
                else
                {
                    transform.localScale = new Vector3(0.5f, targetHeight, 1f);
                }
            }
            transform.position = position + new Vector3(0f, targetHeight * 0.42f, 0f);
        }
    }
}
