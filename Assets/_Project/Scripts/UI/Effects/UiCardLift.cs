using HouseEdge.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// PLAN kartı / hap sekmesi hover cilası: kart 4 px yukarı kalkar (yerleşimi
    /// bozmaz, anchoredPosition taban değeri korunur), yumuşak gölge büyür,
    /// altın çerçeve belirir ve basınca hafif pop yapar. Sekmelerde yalnız altın
    /// çerçeve hover'ı çalışır (kalkma 0, ölçek değişmez). Kilitli kartlarda
    /// tüm etkileşim kapalıdır.
    /// </summary>
    public class UiCardLift : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        private float _liftPixels = UiJuice.CardLiftPixels;
        private float _pressScale = 1f;
        private bool _liftEnabled = true;
        private bool _hovered;
        private bool _pressed;
        private bool _popActive;
        private float _popElapsed;
        private float _currentScale = 1f;
        private Vector2 _basePosition;
        private bool _captured;

        private Button _button;
        private Outline _outline;
        private Color _baseOutline;
        private Vector2 _baseOutlineDistance;
        private Color _outlineHover;
        private bool _hasOutlineHover;

        private Image _border;
        private Color _baseBorder;
        private Color _borderHover;
        private bool _hasBorder;

        private Shadow _shadowPrimary;
        private Shadow _shadowSecondary;
        private Color _baseShadowPrimary;
        private Color _baseShadowSecondary;
        private Vector2 _baseShadowPrimaryDistance;
        private Vector2 _baseShadowSecondaryDistance;

        private const float PopDuration = UiJuice.CardPopDuration;
        private const float ScaleBlendSpeed = UiJuice.CardScaleBlendSpeed;

        /// <summary>Kart üretildikten (konumu verildikten) sonra çağrılır.</summary>
        public void Configure(float liftPixels, bool disabled)
        {
            _liftPixels = Mathf.Max(0f, liftPixels);
            _liftEnabled = !disabled;
            _button = GetComponent<Button>();
            Capture();
        }

        /// <summary>
        /// Hover görsellerini bağlar: altın çerçeve (Image), gölge büyütme ve
        /// basınca pop ölçeği. Sekme gibi Outline kullanan öğeler için hover
        /// çerçeve rengi ayrıca verilir.
        /// </summary>
        public void ConfigureHover(Image border, Color borderHover, float pressScale = 1f,
            Shadow shadowPrimary = null, Shadow shadowSecondary = null,
            Outline outline = null, Color? outlineHover = null)
        {
            _button = GetComponent<Button>();
            _border = border;
            _borderHover = borderHover;
            _hasBorder = border != null;
            _pressScale = Mathf.Clamp(pressScale, 0.9f, 1f);
            _shadowPrimary = shadowPrimary;
            _shadowSecondary = shadowSecondary;
            _outline = outline;
            _outlineHover = outlineHover ?? PlanPanelSkin.TabHoverBorder;
            _hasOutlineHover = outline != null && outlineHover.HasValue;
            CaptureHoverBases();
        }

        /// <summary>Durum rengi (seçili/pasif) değiştiğinde taban hover değerlerini tazeler.</summary>
        public void RefreshBaseState()
        {
            if (!_captured) Capture();
            CaptureHoverBases();
        }

        private void Capture()
        {
            var rect = transform as RectTransform;
            if (rect != null) _basePosition = rect.anchoredPosition;
            _button = GetComponent<Button>();
            _captured = true;
            CaptureHoverBases();
        }

        private void CaptureHoverBases()
        {
            if (_hasBorder) _baseBorder = _border.color;
            if (_outline != null)
            {
                _baseOutline = _outline.effectColor;
                _baseOutlineDistance = _outline.effectDistance;
            }
            if (_shadowPrimary != null)
            {
                _baseShadowPrimary = _shadowPrimary.effectColor;
                _baseShadowPrimaryDistance = _shadowPrimary.effectDistance;
            }
            if (_shadowSecondary != null)
            {
                _baseShadowSecondary = _shadowSecondary.effectColor;
                _baseShadowSecondaryDistance = _shadowSecondary.effectDistance;
            }
        }

        private bool Interactable()
        {
            if (!_liftEnabled) return false;
            return _button == null || _button.interactable;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Interactable()) return;
            if (!_captured) Capture();
            _hovered = true;
            ApplyHoverVisuals(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            if (!_captured) return;
            ApplyHoverVisuals(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactable()) return;
            if (!_captured) Capture();
            _hovered = true;
            _pressed = true;
            _popActive = false;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!_pressed) return;
            _pressed = false;
            if (_pressScale < 0.999f && Interactable())
            {
                _popActive = true;
                _popElapsed = 0f;
            }
        }

        private void OnDisable()
        {
            _hovered = false;
            _pressed = false;
            _popActive = false;
            _currentScale = 1f;
            if (!_captured) return;
            ApplyLift(0f);
            transform.localScale = Vector3.one;
            ApplyHoverVisuals(false);
        }

        private void Update()
        {
            if (!_captured) return;
            float dt = Time.unscaledDeltaTime;
            // HE-48: Reduce Motion açıkken kaldırma anında son duruma geçer, basış/pop ölçeği oynamaz.
            bool reduceMotion = UiJuice.ReduceMotion;
            if (_liftEnabled)
            {
                float targetLift = _hovered ? _liftPixels : 0f;
                float blend = reduceMotion ? 1f : 1f - Mathf.Exp(-UiJuice.CardLiftBlendSpeed * dt);
                float currentLift = (transform as RectTransform) != null
                    ? ((RectTransform)transform).anchoredPosition.y - _basePosition.y
                    : 0f;
                float nextLift = Mathf.Lerp(currentLift, targetLift, blend);
                if (Mathf.Abs(nextLift - targetLift) < 0.02f) nextLift = targetLift;
                ApplyLift(nextLift);
            }

            if (reduceMotion)
            {
                _popActive = false;
                if (_pressScale < 0.999f)
                {
                    _currentScale = 1f;
                    transform.localScale = new Vector3(1f, 1f, 1f);
                }
            }
            else if (_pressScale < 0.999f)
            {
                if (_pressed)
                {
                    float blend = 1f - Mathf.Exp(-ScaleBlendSpeed * dt);
                    _currentScale = Mathf.Lerp(_currentScale, _pressScale, blend);
                }
                else if (_popActive)
                {
                    _popElapsed += dt;
                    float p = _popElapsed / PopDuration;
                    _currentScale = PlanPanelSkin.PressPopScale(p, _pressScale);
                    if (p >= 1f)
                    {
                        _popActive = false;
                        _currentScale = 1f;
                    }
                }
                else
                {
                    _currentScale = Mathf.Lerp(_currentScale, 1f, 1f - Mathf.Exp(-ScaleBlendSpeed * dt));
                }
                transform.localScale = new Vector3(_currentScale, _currentScale, 1f);
            }
        }

        private void ApplyLift(float lift)
        {
            var rect = transform as RectTransform;
            if (rect == null) return;
            rect.anchoredPosition = new Vector2(_basePosition.x, _basePosition.y + lift);
        }

        private void ApplyHoverVisuals(bool hovered)
        {
            if (_hasBorder)
            {
                Color c = hovered ? _borderHover : _baseBorder;
                if (hovered) c.a = Mathf.Max(c.a, 0.95f);
                _border.color = c;
            }
            if (_outline != null && _hasOutlineHover)
            {
                _outline.effectColor = hovered && Interactable() ? _outlineHover : _baseOutline;
                _outline.effectDistance = hovered && Interactable()
                    ? new Vector2(2.2f, -2.2f)
                    : _baseOutlineDistance;
            }
            if (hovered && !_liftEnabled)
            {
                if (_hasBorder) _border.color = _baseBorder;
                if (_outline != null && _hasOutlineHover)
                {
                    _outline.effectColor = _baseOutline;
                    _outline.effectDistance = _baseOutlineDistance;
                }
                return;
            }
            if (_shadowPrimary != null)
            {
                _shadowPrimary.effectColor = hovered ? PlanPanelSkin.CardShadowHover : _baseShadowPrimary;
                _shadowPrimary.effectDistance = hovered
                    ? _baseShadowPrimaryDistance + new Vector2(0f, -3f)
                    : _baseShadowPrimaryDistance;
            }
            if (_shadowSecondary != null)
            {
                _shadowSecondary.effectColor = hovered ? PlanPanelSkin.CardShadowHoverSoft : _baseShadowSecondary;
                _shadowSecondary.effectDistance = hovered
                    ? _baseShadowSecondaryDistance + new Vector2(0f, -5f)
                    : _baseShadowSecondaryDistance;
            }
        }
    }
}
