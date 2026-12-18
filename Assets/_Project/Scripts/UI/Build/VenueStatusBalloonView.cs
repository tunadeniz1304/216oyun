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

        /// <summary>HCI18-24: krupiyesiz (kapalı) masa için kısa, taşmayan dünya etiketi.</summary>
        public const string NoDealerLabelText = "Closed · no dealer";
        public const float NoDealerLabelWidth = 1.85f;
        public const float NoDealerLabelHeight = 0.24f;
        public const float NoDealerLabelFontSize = 0.15f;
        public const float NoDealerLabelFontSizeMax = 0.18f;
        public const float NoDealerLabelFontSizeMin = 0.10f;
        public const float NoDealerLabelOffsetY = 0.34f;
        private const float BalloonWorldScale = 0.34f;

        private SpriteRenderer _renderer;
        private TextMeshPro _label;
        private TextMeshPro _noDealerLabel;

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

        /// <summary>Etiket merkezini diorama yatay sınırları içinde tutar (kenarda kırpılmaz).</summary>
        public static float ClampLabelCenterX(float balloonWorldX, float minX, float maxX, float width)
        {
            float half = width * 0.5f;
            float center = balloonWorldX;
            if (maxX - minX >= width)
            {
                if (center - half < minX) center = minX + half;
                if (center + half > maxX) center = maxX - half;
            }
            return center;
        }

        public void Configure(string placementId, VenueTableStatus status, Vector3 position, int sortingOrder)
        {
            Configure(placementId, status, position, sortingOrder, float.NegativeInfinity, float.PositiveInfinity);
        }

        public void Configure(string placementId, VenueTableStatus status, Vector3 position, int sortingOrder,
            float clampMinX, float clampMaxX)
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
            transform.localScale = new Vector3(BalloonWorldScale, BalloonWorldScale, 1f);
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
            if (_noDealerLabel != null)
            {
                bool showLabel = status == VenueTableStatus.NoDealer;
                _noDealerLabel.gameObject.SetActive(showLabel);
                if (showLabel)
                {
                    float centerX = ClampLabelCenterX(position.x, clampMinX, clampMaxX, NoDealerLabelWidth);
                    _noDealerLabel.rectTransform.localPosition = new Vector3(
                        (centerX - position.x) / BalloonWorldScale,
                        NoDealerLabelOffsetY / BalloonWorldScale, -0.01f);
                    Renderer r = _noDealerLabel.GetComponent<Renderer>();
                    if (r != null)
                    {
                        r.sortingLayerName = "Default";
                        r.sortingOrder = VenueSorting.ClampBelowUi(sortingOrder + 2);
                    }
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
            if (_label == null)
            {
                var labelObject = new GameObject("BalloonLabel");
                labelObject.transform.SetParent(transform, false);
                labelObject.transform.localPosition = new Vector3(0f, 0.01f, -0.01f);
                _label = labelObject.AddComponent<TextMeshPro>();
                _label.fontSize = 2.2f;
                _label.alignment = TextAlignmentOptions.Center;
                _label.verticalAlignment = VerticalAlignmentOptions.Middle;
                _label.rectTransform.sizeDelta = new Vector2(0.32f, 0.32f);
            }
            if (_noDealerLabel == null)
            {
                var obj = new GameObject("NoDealerLabel");
                obj.transform.SetParent(transform, false);
                // Ebeveyn balon 0.34 ölçekli; etiket dünya biriminde 1.85 wu genişlikte okunur.
                obj.transform.localScale = new Vector3(1f / BalloonWorldScale, 1f / BalloonWorldScale, 1f);
                _noDealerLabel = obj.AddComponent<TextMeshPro>();
                _noDealerLabel.text = NoDealerLabelText;
                _noDealerLabel.fontSize = NoDealerLabelFontSize;
                _noDealerLabel.fontSizeMax = NoDealerLabelFontSizeMax;
                _noDealerLabel.fontSizeMin = NoDealerLabelFontSizeMin;
                _noDealerLabel.enableAutoSizing = true;
                _noDealerLabel.alignment = TextAlignmentOptions.Center;
                _noDealerLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
                _noDealerLabel.textWrappingMode = TextWrappingModes.NoWrap;
                _noDealerLabel.overflowMode = TextOverflowModes.Ellipsis;
                _noDealerLabel.color = new Color(1f, 0.95f, 0.82f, 1f);
                _noDealerLabel.rectTransform.sizeDelta = new Vector2(NoDealerLabelWidth, NoDealerLabelHeight);
                obj.SetActive(false);
            }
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
