using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI.Theme
{
    /// <summary>
    /// Hover'da altın çerçeve (referans buton dili): Outline bileşenini
    /// altın + 2 px'e çeker, çıkışta önceki değere döndürür. Ölçek büyütmesi
    /// UiButtonHover'ındır; bu bileşen yalnız çerçeveyi yönetir.
    /// </summary>
    public class UiGoldOutlineHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public static readonly Color HoverColor = UiTheme.Gold400;

        private Outline _outline;
        private Selectable _selectable;
        private Color _restColor;
        private Vector2 _restDistance;
        private bool _captured;
        private bool _hover;

        private void Awake()
        {
            _outline = GetComponent<Outline>();
            if (_outline == null)
            {
                // Kendi ekledigimiz cerceve varsayilan siyah outline'i acmasin:
                // baslangicta seffaf, hover'da altin.
                _outline = gameObject.AddComponent<Outline>();
                _outline.effectColor = new Color(0f, 0f, 0f, 0f);
                _outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
            CaptureRest();
            _outline.enabled = _restColor.a > 0.01f;
            _selectable = GetComponent<Selectable>();
        }

        private void CaptureRest()
        {
            if (_captured || _outline == null) return;
            _restColor = _outline.effectColor;
            _restDistance = _outline.effectDistance;
            _captured = true;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_outline == null) return;
            if (_selectable != null && !_selectable.interactable) return;
            CaptureRest();
            _hover = true;
            _outline.enabled = true;
            _outline.effectColor = HoverColor;
            _outline.effectDistance = new Vector2(2.5f, -2.5f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_outline == null) return;
            _hover = false;
            _outline.effectColor = _restColor;
            _outline.effectDistance = _restDistance;
            _outline.enabled = _restColor.a > 0.01f;
        }

        private void OnDisable()
        {
            if (_outline == null || !_hover) return;
            _hover = false;
            _outline.effectColor = _restColor;
            _outline.effectDistance = _restDistance;
            _outline.enabled = _restColor.a > 0.01f;
        }
    }
}
