using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI.Theme
{
    /// <summary>
    /// Butona hafif hover/basılı ölçek geçişi (UIS tema). SceneBuilder'ın
    /// MakeButton yardımcısı her butona ekler; düzen boyutunu etkilemez,
    /// yalnızca görsel ölçeği UiTheme katsayılarına yumuşatır. Etkileşimi
    /// kapalı butonlarda ölçek sabittir.
    /// </summary>
    public class UiButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        private Button _button;
        private float _targetScale = 1f;

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!Interactable()) return;
            _targetScale = UiTheme.ButtonHoverScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _targetScale = 1f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactable()) return;
            _targetScale = UiTheme.ButtonPressedScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _targetScale = Interactable() ? UiTheme.ButtonHoverScale : 1f;
        }

        private void OnDisable()
        {
            _targetScale = 1f;
            if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (A11ySettings.ReduceMotion)
            {
                _targetScale = 1f;
                if (transform.localScale != Vector3.one) transform.localScale = Vector3.one;
                return;
            }
            float current = transform.localScale.x;
            if (Mathf.Approximately(current, _targetScale)) return;
            float blend = 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime);
            float next = Mathf.Lerp(current, _targetScale, blend);
            transform.localScale = new Vector3(next, next, 1f);
        }

        private bool Interactable()
        {
            return _button == null || _button.interactable;
        }
    }
}
