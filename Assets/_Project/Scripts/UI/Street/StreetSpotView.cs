using System;
using HouseEdge.Core.Contracts;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Sokak sahnesinde tek tıklanabilir oyun noktası (H-03): prop görseli
    /// (STR-*), yanında NPC sprite'ı, isim etiketi, hover'da ipucu kartı ve
    /// kapalıysa "Closed tonight" bandı. Görsel/sprite atamalarını
    /// SceneBuilder yapar; bu bileşen yalnızca durumu sunar.
    /// </summary>
    public class StreetSpotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        ISelectHandler, IDeselectHandler
    {
        public GameKind SpotKind;

        public event Action<GameKind> Clicked;

        private const float HoverScale = 1.06f;
        private Image _propImage;
        private RectTransform _propRect;
        private Vector2 _propBaseAnchor;
        private Vector2 _propBaseSize;
        private GameObject _dimObject;
        private GameObject _closedBand;
        private GameObject _tooltip;
        private TextMeshProUGUI _tooltipText;
        private GameObject _playBalloon;
        private Button _button;
        private bool _closed;
        private bool _hovered;
        private bool _selected;

        public bool IsClosed { get { return _closed; } }
        public bool IsFocused { get { return _selected; } }

        private void Awake()
        {
            _propImage = UiLookup.FindImage(transform, "PropImage");
            if (_propImage != null)
            {
                _propRect = _propImage.rectTransform;
                _propBaseAnchor = _propRect.anchoredPosition;
                _propBaseSize = _propRect.sizeDelta;
            }
            _dimObject = UiLookup.FindObject(transform, "DimImage");
            _closedBand = UiLookup.FindObject(transform, "ClosedBand");
            _tooltip = UiLookup.FindObject(transform, "TooltipPanel");
            _tooltipText = UiLookup.FindText(transform, "TooltipPanel/TooltipText");
            _playBalloon = UiLookup.FindObject(transform, "PlayBalloon");

            _button = GetComponent<Button>();
            if (_button != null)
            {
                if (_propImage != null) _button.targetGraphic = _propImage;
                _button.onClick.AddListener(OnClicked);
                // A11Y18-01: klavye odağında görünür 3 px altın odak halkası.
                UiFocusRing.Ensure(gameObject);
            }
            _hovered = false;
            _selected = false;
            SetClosed(_closed);
            ApplyHighlight(false);
        }

        private void OnDisable()
        {
            if (_playBalloon != null) _playBalloon.SetActive(false);
        }

        private void OnDestroy()
        {
            Button button = GetComponent<Button>();
            if (button != null) button.onClick.RemoveListener(OnClicked);
        }

        private void OnClicked()
        {
            if (Clicked != null) Clicked(SpotKind);
        }

        public void SetClosed(bool closed)
        {
            _closed = closed;
            if (_dimObject != null) _dimObject.SetActive(closed);
            if (_closedBand != null) _closedBand.SetActive(closed);
            if (closed && _playBalloon != null) _playBalloon.SetActive(false);
        }

        public void SetTooltipText(string text)
        {
            UiLookup.SetText(_tooltipText, text ?? "");
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            ApplyHighlight(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            ApplyHighlight(_selected);
        }

        // A11Y18-01: klavye odaklanması hover ile aynı tooltip/PLAY balonu ve
        // büyütmeyi gösterir; Tab sırasında seçili nokta görünür kalır.
        public void OnSelect(BaseEventData eventData)
        {
            _selected = true;
            ApplyHighlight(true);
        }

        public void OnDeselect(BaseEventData eventData)
        {
            _selected = false;
            ApplyHighlight(_hovered);
        }

        private void ApplyHighlight(bool highlight)
        {
            if (_propRect != null)
            {
                if (highlight)
                {
                    // Hover büyütmesi tabanı zeminden kaldırmasın: merkez pivotlu ölçek
                    // alt kenarı aşağı kaçırdığı için aynı miktar yukarı telafi edilir.
                    _propRect.localScale = new Vector3(HoverScale, HoverScale, 1f);
                    float lift = _propBaseSize.y * (HoverScale - 1f) * 0.5f;
                    _propRect.anchoredPosition = _propBaseAnchor + new Vector2(0f, lift);
                }
                else
                {
                    _propRect.localScale = Vector3.one;
                    _propRect.anchoredPosition = _propBaseAnchor;
                }
            }
            if (_tooltip != null && _tooltip.activeSelf != highlight) _tooltip.SetActive(highlight);
            bool showPlay = highlight && !_closed;
            if (_playBalloon != null && _playBalloon.activeSelf != showPlay) _playBalloon.SetActive(showPlay);
        }
    }
}
