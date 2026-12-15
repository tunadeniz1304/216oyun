using HouseEdge.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// UI-G3 katalog kartı hover cilası: kart 3 px yukarı kalkar (yerleşimi
    /// bozmaz, anchoredPosition taban değeri korunur) ve altın çerçeve parlar.
    /// Mevcut <see cref="UiButtonHover"/> ölçek nabzıyla birlikte çalışır;
    /// kilitli kartlarda kalkma yapılmaz.
    /// </summary>
    public class UiCardLift : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private float _liftPixels = 3f;
        private bool _liftEnabled = true;
        private bool _hovered;
        private Vector2 _basePosition;
        private Outline _outline;
        private Color _baseOutline;
        private float _current;
        private bool _captured;

        /// <summary>Kart üretildikten (konumu verildikten) sonra çağrılır.</summary>
        public void Configure(float liftPixels, bool disabled)
        {
            _liftPixels = Mathf.Max(0f, liftPixels);
            _liftEnabled = !disabled;
            Capture();
        }

        private void Capture()
        {
            var rect = transform as RectTransform;
            if (rect != null) _basePosition = rect.anchoredPosition;
            _outline = GetComponent<Outline>();
            if (_outline != null) _baseOutline = _outline.effectColor;
            _captured = true;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_liftEnabled) return;
            if (!_captured) Capture();
            _hovered = true;
            if (_outline != null)
            {
                _outline.effectColor = UiTheme.AccentGold;
                _outline.effectDistance = new Vector2(2.5f, -2.5f);
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            if (!_captured) return;
            if (_outline != null)
            {
                _outline.effectColor = _baseOutline;
                _outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
        }

        private void OnDisable()
        {
            _hovered = false;
            if (!_captured) return;
            _current = 0f;
            Apply(0f);
            if (_outline != null) _outline.effectColor = _baseOutline;
        }

        private void Update()
        {
            if (!_liftEnabled || !_captured) return;
            float target = _hovered ? _liftPixels : 0f;
            float blend = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            _current = Mathf.Lerp(_current, target, blend);
            Apply(_current);
        }

        private void Apply(float lift)
        {
            var rect = transform as RectTransform;
            if (rect == null) return;
            rect.anchoredPosition = new Vector2(_basePosition.x, _basePosition.y + lift);
        }
    }
}
