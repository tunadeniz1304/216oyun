using TMPro;
using UnityEngine;
using HouseEdge.Simulation;

namespace HouseEdge.UI
{
    /// <summary>
    /// Masa üstü küçük durum balonu (UX-C / P5): aktif masa yeşil nokta,
    /// krupiyesiz masa kehribar "!", arızalı masa kırmızı "!".
    /// Dünya sprite'ı olarak footprint düzeninin hemen üstünde, UI altında çizilir.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class VenueStatusBalloonView : MonoBehaviour
    {
        private static Sprite _circleSprite;

        private SpriteRenderer _renderer;
        private TextMeshPro _label;

        public string PlacementId { get; private set; }
        public VenueTableStatus Status { get; private set; }

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (_renderer != null)
            {
                _renderer.sortingLayerName = "Default";
                _renderer.sprite = GetCircleSprite();
            }
        }

        public void Configure(string placementId, VenueTableStatus status, Vector3 position, int sortingOrder)
        {
            PlacementId = placementId ?? "";
            Status = status;
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            EnsureLabel();
            if (_renderer != null)
            {
                _renderer.sortingLayerName = "Default";
                _renderer.sortingOrder = sortingOrder;
                _renderer.sprite = GetCircleSprite();
                _renderer.color = ColorFor(status);
            }
            transform.position = position;
            transform.localScale = new Vector3(0.34f, 0.34f, 1f);
            if (_label != null)
            {
                bool showGlyph = status == VenueTableStatus.Broken || status == VenueTableStatus.NoDealer;
                _label.text = showGlyph ? "!" : "";
                _label.gameObject.SetActive(showGlyph);
                _label.color = status == VenueTableStatus.Broken ? Color.white : new Color(0.15f, 0.1f, 0.02f, 1f);
                Renderer labelRenderer = _label.GetComponent<Renderer>();
                if (labelRenderer != null)
                {
                    labelRenderer.sortingLayerName = "Default";
                    labelRenderer.sortingOrder = VenueSorting.ClampBelowUi(sortingOrder + 1);
                }
            }
        }

        public static Color ColorFor(VenueTableStatus status)
        {
            switch (status)
            {
                case VenueTableStatus.Broken: return new Color(0.85f, 0.18f, 0.14f, 1f);
                case VenueTableStatus.NoDealer: return new Color(0.95f, 0.62f, 0.12f, 1f);
                case VenueTableStatus.Active: return new Color(0.25f, 0.78f, 0.35f, 1f);
                default: return new Color(0.6f, 0.6f, 0.6f, 1f);
            }
        }

        private void EnsureLabel()
        {
            if (_label != null) return;
            var labelObject = new GameObject("BalloonLabel");
            labelObject.transform.SetParent(transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 0.01f, -0.01f);
            _label = labelObject.AddComponent<TextMeshPro>();
            _label.fontSize = 2.2f;
            _label.alignment = TextAlignmentOptions.Center;
            _label.verticalAlignment = VerticalAlignmentOptions.Middle;
            _label.rectTransform.sizeDelta = new Vector2(0.32f, 0.32f);
        }

        internal static Sprite GetCircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.46f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = distance <= radius ? 1f : 0f;
                    float edge = distance > radius - 2f && distance <= radius ? 0.85f : alpha;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, edge));
                }
            }
            texture.Apply();
            _circleSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circleSprite;
        }
    }
}
