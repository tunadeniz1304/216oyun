using System;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// C5 panel açılış/kapanış saf eğrileri: açılış 0.9 → 1.0 (out-back, 220 ms) + alfa 0 → 1,
    /// kapanış 1.0 → 0.95 + alfa → 0 (140 ms). Reduce Motion açıkken ölçek genliği %80 azalır.
    /// UnityEngine çağrısı yapmaz (test edilebilir).
    /// </summary>
    public static class PanelTweenMath
    {
        public const float OpenDuration = UiJuice.PanelOpenDuration;
        public const float CloseDuration = UiJuice.PanelCloseDuration;
        public const float OpenFromScale = UiJuice.PanelOpenFromScale;
        public const float CloseToScale = UiJuice.PanelCloseToScale;
        public const float OutBackOvershoot = UiJuice.OutBackOvershoot;
        public const float ReduceMotionScale = UiJuice.MotionReduceScale;

        public static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        public static float MotionScale(bool reduceMotion)
        {
            return reduceMotion ? ReduceMotionScale : 1f;
        }

        public static float EaseOutCubic(float progress01)
        {
            double u = 1.0 - Clamp01(progress01);
            return (float)(1.0 - u * u * u);
        }

        public static float EaseOutBack(float progress01, float overshoot = OutBackOvershoot)
        {
            double t = Clamp01(progress01);
            double u = 1.0 - t;
            double c1 = overshoot;
            double c3 = c1 + 1.0;
            return (float)(1.0 - c3 * u * u * u + c1 * u * u);
        }

        /// <summary>Açılış ölçeği: 0.9 → 1.0 (out-back; 1'in biraz üstüne taşar).</summary>
        public static float OpenScale(float progress01, bool reduceMotion = false)
        {
            float motion = MotionScale(reduceMotion);
            return 1f + (OpenFromScale - 1f) * motion * (1f - EaseOutBack(progress01));
        }

        /// <summary>Kapanış ölçeği: 1.0 → 0.95 (ease-out).</summary>
        public static float CloseScale(float progress01, bool reduceMotion = false)
        {
            float motion = MotionScale(reduceMotion);
            return 1f + (CloseToScale - 1f) * motion * EaseOutCubic(progress01);
        }

        /// <summary>Açılış alfası: 0 → 1.</summary>
        public static float OpenAlpha(float progress01)
        {
            return EaseOutCubic(progress01);
        }

        /// <summary>Kapanış alfası: 1 → 0.</summary>
        public static float CloseAlpha(float progress01)
        {
            return 1f - EaseOutCubic(progress01);
        }

        /// <summary>Karartma (DimImage) alfası: taban alfa * ilerleme.</summary>
        public static float DimAlpha(float baseAlpha, float progress01)
        {
            return baseAlpha * Clamp01(progress01);
        }

        /// <summary>
        /// CanvasGroup bir odagi engelliyor mu? Etkilesim/raycast kapaliysa her zaman
        /// engeller. Görsel alfa 0'dan baslasa bile acilis tween'i sirasinda odak
        /// engellenmez; tween yokken alfa ~0 ise oge gizli sayilir.
        /// </summary>
        public static bool IsFocusBlockedByCanvasGroup(float alpha, bool interactable, bool blocksRaycasts, bool isOpening)
        {
            if (!interactable || !blocksRaycasts) return true;
            if (isOpening) return false;
            return alpha <= 0.01f;
        }
    }

    /// <summary>
    /// Modal panel açılış/kapanış tween'i (PrimeTween): panel ölçeği + CanvasGroup alfası,
    /// varsa arka plan karartmasının (ModalDim/DimImage) alfası. Panel başına bir kez
    /// eklenir; Show/Hide statik kısayolları panelin tek satırlık bağlantısıdır.
    /// Kapanış 140 ms sürer; panel ve karartma tween bitince pasifleştirilir.
    /// </summary>
    [DisallowMultipleComponent]
    public class UiPanelTween : MonoBehaviour
    {
        private CanvasGroup _canvasGroup;
        private Image _dim;
        private float _dimBaseAlpha = 0.72f;
        private bool _dimCaptured;
        private bool _dimRaycast = true;
        private Vector3 _baseScale = Vector3.one;
        private bool _captured;
        private Tween _tween;
        private float _currentScale = 1f;
        private float _hideStartScale = 1f;
        private float _hideStartAlpha = 1f;
        private float _hideStartDimAlpha;
        private Action _onHidden;
        private bool _hiding;
        private bool _opening;

        public bool IsHiding { get { return _hiding; } }
        public bool IsOpening { get { return _opening; } }

        public static UiPanelTween Ensure(GameObject panel)
        {
            if (panel == null) return null;
            UiPanelTween tween = panel.GetComponent<UiPanelTween>();
            if (tween == null) tween = panel.AddComponent<UiPanelTween>();
            return tween;
        }

        /// <summary>Paneli açar: 0.9 → 1.0 (out-back) + alfa 0 → 1, karartma alfası 0 → taban (220 ms).</summary>
        public static void Show(GameObject panel, GameObject dim = null)
        {
            if (panel == null) return;
            UiPanelTween tween = Ensure(panel);
            if (tween != null) tween.PlayShow(dim);
        }

        /// <summary>
        /// Paneli kapatır: 1.0 → 0.95 + alfa → 0, karartma → 0 (140 ms). Bitince panel ve
        /// karartma pasifleştirilir, ardından onHidden çağrılır.
        /// </summary>
        public static void Hide(GameObject panel, GameObject dim = null, Action onHidden = null)
        {
            if (panel == null)
            {
                if (dim != null) dim.SetActive(false);
                if (onHidden != null) onHidden();
                return;
            }
            UiPanelTween tween = panel.GetComponent<UiPanelTween>();
            if (tween == null || !panel.activeInHierarchy)
            {
                panel.SetActive(false);
                if (dim != null) dim.SetActive(false);
                if (onHidden != null) onHidden();
                return;
            }
            tween.PlayHide(dim, onHidden);
        }

        private void Capture()
        {
            if (_captured) return;
            _baseScale = transform.localScale;
            _captured = true;
        }

        private void StopTween()
        {
            if (_tween.isAlive) _tween.Stop();
            _tween = default(Tween);
        }

        private CanvasGroup EnsureCanvasGroup()
        {
            if (_canvasGroup != null) return _canvasGroup;
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null) _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            return _canvasGroup;
        }

        private void PrepareDim(GameObject dim)
        {
            if (dim == null) return;
            // Ayarlar panelinde karartma panelin çocuğudur; panel ölçeklenirken
            // karartmanın da küçülmemesi için panelin kardeşi konumuna taşınır.
            if (dim != gameObject && dim.transform.IsChildOf(transform))
            {
                Transform parent = transform.parent;
                if (parent != null)
                {
                    dim.transform.SetParent(parent, true);
                    dim.transform.SetSiblingIndex(transform.GetSiblingIndex());
                }
            }
            Image image = dim.GetComponent<Image>();
            if (image == null) return;
            if (_dim != image)
            {
                _dim = image;
                _dimCaptured = false;
            }
            if (!_dimCaptured)
            {
                _dimBaseAlpha = _dim.color.a > 0.01f ? _dim.color.a : 0.72f;
                _dimRaycast = _dim.raycastTarget;
                _dimCaptured = true;
            }
        }

        private void PlayShow(GameObject dim)
        {
            Capture();
            StopTween();
            _hiding = false;
            _opening = true;
            _onHidden = null;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            PrepareDim(dim);
            CanvasGroup group = EnsureCanvasGroup();
            if (_dim != null)
            {
                if (!_dim.gameObject.activeSelf) _dim.gameObject.SetActive(true);
                _dim.raycastTarget = _dimRaycast;
            }
            group.interactable = true;
            group.blocksRaycasts = true;
            bool reduceMotion = A11ySettings.ReduceMotion;
            _currentScale = PanelTweenMath.OpenScale(0f, reduceMotion);
            ApplyScale(_currentScale);
            group.alpha = 0f;
            if (_dim != null) ApplyDimAlpha(0f);
            _tween = Tween.Custom(this, 0f, 1f, PanelTweenMath.OpenDuration,
                    delegate (UiPanelTween self, float t) { self.ApplyShow(t, reduceMotion); }, Ease.Linear, useUnscaledTime: true)
                .OnComplete(this, delegate (UiPanelTween self) { self.FinishShow(); });
        }

        private void ApplyShow(float progress01, bool reduceMotion)
        {
            _currentScale = PanelTweenMath.OpenScale(progress01, reduceMotion);
            ApplyScale(_currentScale);
            CanvasGroup group = EnsureCanvasGroup();
            float alpha = PanelTweenMath.OpenAlpha(progress01);
            group.alpha = alpha;
            if (_dim != null) ApplyDimAlpha(PanelTweenMath.DimAlpha(_dimBaseAlpha, alpha));
        }

        private void FinishShow()
        {
            _tween = default(Tween);
            _hiding = false;
            _opening = false;
            _currentScale = 1f;
            if (_captured) transform.localScale = _baseScale;
            CanvasGroup group = EnsureCanvasGroup();
            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
            if (_dim != null)
            {
                ApplyDimAlpha(_dimBaseAlpha);
                _dim.raycastTarget = _dimRaycast;
            }
        }

        private void PlayHide(GameObject dim, Action onHidden)
        {
            Capture();
            StopTween();
            _opening = false;
            if (dim != null && (_dim == null || _dim.gameObject != dim)) PrepareDim(dim);
            else if (_dim == null) PrepareDim(dim);
            CanvasGroup group = EnsureCanvasGroup();
            group.interactable = false;
            group.blocksRaycasts = false;
            if (_dim != null) _dim.raycastTarget = false;
            _hiding = true;
            _onHidden = onHidden;
            bool reduceMotion = A11ySettings.ReduceMotion;
            _hideStartScale = _currentScale;
            _hideStartAlpha = group.alpha;
            _hideStartDimAlpha = _dim != null ? _dim.color.a : 0f;
            _tween = Tween.Custom(this, 0f, 1f, PanelTweenMath.CloseDuration,
                    delegate (UiPanelTween self, float t) { self.ApplyHide(t, reduceMotion); }, Ease.Linear, useUnscaledTime: true)
                .OnComplete(this, delegate (UiPanelTween self) { self.FinishHide(); });
        }

        private void ApplyHide(float progress01, bool reduceMotion)
        {
            float targetScale = PanelTweenMath.CloseScale(1f, reduceMotion);
            _currentScale = Mathf.Lerp(_hideStartScale, targetScale, PanelTweenMath.EaseOutCubic(progress01));
            ApplyScale(_currentScale);
            CanvasGroup group = EnsureCanvasGroup();
            float alpha = Mathf.Lerp(_hideStartAlpha, 0f, PanelTweenMath.EaseOutCubic(progress01));
            group.alpha = alpha;
            if (_dim != null)
            {
                float dimAlpha = Mathf.Lerp(_hideStartDimAlpha, 0f, PanelTweenMath.EaseOutCubic(progress01));
                ApplyDimAlpha(dimAlpha);
            }
        }

        private void FinishHide()
        {
            _tween = default(Tween);
            _opening = false;
            RestoreAfterHide();
            Action callback = _onHidden;
            _onHidden = null;
            _hiding = false;
            if (_dim != null && _dim.gameObject.activeSelf) _dim.gameObject.SetActive(false);
            if (gameObject.activeSelf) gameObject.SetActive(false);
            if (callback != null) callback();
        }

        private void RestoreAfterHide()
        {
            _currentScale = 1f;
            if (_captured) transform.localScale = _baseScale;
            if (_canvasGroup != null) _canvasGroup.alpha = 1f;
            if (_dim != null) _dim.raycastTarget = _dimRaycast;
        }

        private void ApplyScale(float scale)
        {
            transform.localScale = new Vector3(_baseScale.x * scale, _baseScale.y * scale, _baseScale.z);
        }

        private void ApplyDimAlpha(float alpha)
        {
            if (_dim == null) return;
            Color color = _dim.color;
            color.a = alpha;
            _dim.color = color;
        }

        private void OnDisable()
        {
            StopTween();
            _onHidden = null;
            _hiding = false;
            _opening = false;
            RestoreAfterHide();
        }
    }
}
