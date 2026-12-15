using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HouseEdge.UI.Theme;

namespace HouseEdge.UI
{
    /// <summary>
    /// FIX-14: mekân/sokak yan düğmeleri (Wardrobe/Staff) için tek görünürlük
    /// kapısı. Modal veya tam ekran panel açıkken bu düğmeler gizlenir; panel
    /// kapanınca geri gelir. "Modal açık mı?" kararı ToastView'in mevcut modal
    /// adı + görünürlük API'sinden gelir (tek doğruluk kaynağı).
    /// </summary>
    public static class VenueChromeVisibility
    {
        public const string SideChromeRootName = "VenueSideChrome";
        public const string WardrobeButtonName = "WardrobeButton";
        public const string StaffButtonName = "StaffButton";

        /// <summary>Modal adı sözleşmesi ToastView'de tanımlıdır (ShopPanel, ReportPanel, CardPanel...).</summary>
        public static bool IsBlockingModalName(string name)
        {
            return ToastView.IsModalRootName(name);
        }

        /// <summary>Saf kural: herhangi bir engelleyici modal açıkken yan düğmeler gizlenir.</summary>
        public static bool ShouldShowSideButtons(bool blockingModalOpen)
        {
            return !blockingModalOpen;
        }

        /// <summary>
        /// Canvas kökü altında görünür bir modal/tam ekran panel var mı?
        /// Her karede çağrıldığı için dizi ayırmadan yalnız aktif hiyerarşide gezer.
        /// </summary>
        public static bool IsAnyBlockingModalOpen(Transform canvasRoot)
        {
            return canvasRoot != null && HasBlockingModal(canvasRoot);
        }

        private static bool HasBlockingModal(Transform current)
        {
            // Yalnız aktif dönüşümler: SetActive(false) bir modal kökü/alt paneli
            // taramaya hiç girmez; ebeveyni kapalı olanlar zaten görünmez.
            for (int i = 0; i < current.childCount; i++)
            {
                Transform child = current.GetChild(i);
                if (child == null || !child.gameObject.activeSelf) continue;
                if (IsBlockingModalName(child.name) && ToastView.IsModalVisible(child)) return true;
                if (HasBlockingModal(child)) return true;
            }
            return false;
        }

        public static bool ShouldShowSideButtons(Transform canvasRoot)
        {
            return ShouldShowSideButtons(IsAnyBlockingModalOpen(canvasRoot));
        }
    }

    /// <summary>
    /// FIX-14: Wardrobe/Staff açıcılarını modalların dışında, HUD'ın içindeki tek
    /// bir "VenueSideChrome" katmanında toplar. Katman canvas sıralamasında bütün
    /// modal köklerinin ALTINDA kalır; böylece hiçbir koşulda dim'in veya modal
    /// panelinin üstünde yüzmez. LateUpdate her karede modal durumunu tek
    /// kaynaktan sorar ve iki düğmeyi birlikte açar/kapatır.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class VenueSideChrome : MonoBehaviour
    {
        public const string RootName = VenueChromeVisibility.SideChromeRootName;
        public const int WardrobeSlot = 0;
        public const int StaffSlot = 1;
        public const int SlotCount = 2;

        private Transform _canvasScope;

        /// <summary>Açıcı düğmeyi panel kökünden alıp ortak yan katmanına taşır ve yerleştirir.</summary>
        public static RectTransform Attach(Transform ownerRoot, Button button, int slot)
        {
            if (ownerRoot == null || button == null) return null;
            Transform canvas = ownerRoot.parent != null ? ownerRoot.parent : ownerRoot;
            RectTransform container = EnsureContainer(canvas);
            if (container == null) return null;
            RectTransform rect = button.GetComponent<RectTransform>();
            button.transform.SetParent(container, false);
            ApplySlotLayout(rect, slot);
            StyleLabel(button);
            if (!button.gameObject.activeSelf) button.gameObject.SetActive(true);
            int target = Mathf.Clamp(slot, 0, Mathf.Max(0, container.childCount - 1));
            button.transform.SetSiblingIndex(target);
            return container;
        }

        public static RectTransform EnsureContainer(Transform canvas)
        {
            if (canvas == null) return null;
            // HUD kökü bütün modal köklerinden önce gelir; yan katman onun son
            // çocuğu olarak HUD'ın üstünde, PLAN ve modalların altında kalır.
            Transform hud = canvas.Find("HudPanel");
            Transform parent = hud != null ? hud : canvas;
            Transform existing = parent.Find(RootName);
            if (existing != null)
            {
                if (existing.GetComponent<VenueSideChrome>() == null)
                    existing.gameObject.AddComponent<VenueSideChrome>();
                return existing as RectTransform;
            }
            var obj = new GameObject(RootName, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            obj.AddComponent<VenueSideChrome>();
            return rect;
        }

        /// <summary>1920×1080 için HudLayout'taki tek kaynaklı kapsül dikdörtgeni.</summary>
        public static void ApplySlotLayout(RectTransform rect, int slot)
        {
            if (rect == null) return;
            Rect r = HudLayout.SideChromeButtonRect(slot);
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(r.x, HudLayout.ReferenceHeight - r.y - r.height);
            rect.sizeDelta = new Vector2(r.width, r.height);
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }

        private static void StyleLabel(Button button)
        {
            if (button == null) return;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null) return;
            label.fontSize = HudLayout.SideChromeFontSize;
            label.fontSizeMax = HudLayout.SideChromeFontSize;
            label.fontSizeMin = HudLayout.SideChromeMinFontSize;
            label.enableAutoSizing = true;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = UiTheme.ButtonTextColorFor(ButtonVariant.Primary);
        }

        private void LateUpdate()
        {
            if (_canvasScope == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                _canvasScope = canvas != null ? canvas.transform
                    : (transform.parent != null ? transform.parent : transform);
            }
            bool show = VenueChromeVisibility.ShouldShowSideButtons(_canvasScope);
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child == null) continue;
                if (child.gameObject.activeSelf != show) child.gameObject.SetActive(show);
            }
        }
    }
}
