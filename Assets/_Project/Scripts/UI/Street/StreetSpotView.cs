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
    public class StreetSpotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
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
        private bool _closed;

        public bool IsClosed { get { return _closed; } }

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

            Button button = GetComponent<Button>();
            if (button != null)
            {
                if (_propImage != null) button.targetGraphic = _propImage;
                button.onClick.AddListener(OnClicked);
            }
            SetClosed(_closed);
            if (_tooltip != null) _tooltip.SetActive(false);
            if (_playBalloon != null) _playBalloon.SetActive(false);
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
            // Hover büyütmesi tabanı zeminden kaldırmasın: merkez pivotlu ölçek
            // alt kenarı aşağı kaçırdığı için aynı miktar yukarı telafi edilir.
            if (_propRect != null)
            {
                _propRect.localScale = new Vector3(HoverScale, HoverScale, 1f);
                float lift = _propBaseSize.y * (HoverScale - 1f) * 0.5f;
                _propRect.anchoredPosition = _propBaseAnchor + new Vector2(0f, lift);
            }
            if (_tooltip != null) _tooltip.SetActive(true);
            // MR-13 / VP8-37: hover/seçimde etiket üstünde kompakt altın "PLAY" balonu.
            if (_playBalloon != null) _playBalloon.SetActive(!_closed);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_propRect != null)
            {
                _propRect.localScale = Vector3.one;
                _propRect.anchoredPosition = _propBaseAnchor;
            }
            if (_tooltip != null) _tooltip.SetActive(false);
            if (_playBalloon != null) _playBalloon.SetActive(false);
        }
    }
}
