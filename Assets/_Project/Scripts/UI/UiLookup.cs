using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// İsim tabanlı UI bulma yardımcıları. SceneBuilder panelleri sabit isim
    /// sözleşmesiyle kurar; panel bileşenleri çocukları bu isimlerle bulur
    /// (Inspector sürükle-bırak bağlantısına gerek kalmaz, kurulum kodla
    /// yinelenebilir olur).
    /// </summary>
    public static class UiLookup
    {
        public static Transform FindChild(Transform root, string path)
        {
            if (root == null || string.IsNullOrEmpty(path)) return null;
            string[] parts = path.Split('/');
            Transform current = root;
            for (int i = 0; i < parts.Length; i++)
            {
                string wanted = parts[i];
                Transform next = null;
                for (int j = 0; j < current.childCount; j++)
                {
                    if (current.GetChild(j).name == wanted)
                    {
                        next = current.GetChild(j);
                        break;
                    }
                }
                if (next == null) return FindDeep(root, parts);
                current = next;
            }
            return current;
        }

        // SceneBuilder bazi panelleri ara bir kokun (orn. "PlanPanel",
        // "CreationPanel") altina kurar; panel bileşenleri kokten tek
        // segmentle arar. Tam yol bulunamazsa son segment derinde aranir;
        // onceki segmentlerin ardil zinciriyle eslesen aday oncelikli secilir.
        private static Transform FindDeep(Transform root, string[] parts)
        {
            Transform first = null;
            Transform best = null;
            SearchDeep(root, parts, root, ref first, ref best);
            return best != null ? best : first;
        }

        private static void SearchDeep(Transform current, string[] parts, Transform root,
            ref Transform first, ref Transform best)
        {
            string leaf = parts[parts.Length - 1];
            for (int i = 0; i < current.childCount; i++)
            {
                Transform child = current.GetChild(i);
                if (child.name == leaf)
                {
                    if (first == null) first = child;
                    if (best == null && ChainMatches(child, parts, root)) best = child;
                }
                SearchDeep(child, parts, root, ref first, ref best);
            }
        }

        private static bool ChainMatches(Transform candidate, string[] parts, Transform root)
        {
            Transform current = candidate;
            for (int i = parts.Length - 1; i >= 0; i--)
            {
                if (current == null || current == root || current.name != parts[i]) return false;
                current = current.parent;
            }
            return true;
        }

        public static GameObject FindObject(Transform root, string path)
        {
            Transform found = FindChild(root, path);
            return found != null ? found.gameObject : null;
        }

        public static T FindComponent<T>(Transform root, string path) where T : Component
        {
            Transform found = FindChild(root, path);
            return found != null ? found.GetComponent<T>() : null;
        }

        public static Button FindButton(Transform root, string path, UnityAction onClick)
        {
            Button button = FindComponent<Button>(root, path);
            if (button != null && onClick != null)
            {
                button.onClick.AddListener(onClick);
            }
            return button;
        }

        public static TextMeshProUGUI FindText(Transform root, string path)
        {
            return FindComponent<TextMeshProUGUI>(root, path);
        }

        public static TMP_InputField FindInput(Transform root, string path)
        {
            return FindComponent<TMP_InputField>(root, path);
        }

        public static Image FindImage(Transform root, string path)
        {
            return FindComponent<Image>(root, path);
        }

        public static void SetText(TextMeshProUGUI text, string value)
        {
            if (text != null) text.text = value ?? "";
        }

        public static void SetActive(Transform root, string path, bool active)
        {
            GameObject obj = FindObject(root, path);
            if (obj != null) obj.SetActive(active);
        }

        /// <summary>Çalışma anında buton listesinden satır butonu üretir (katalog/aday listeleri).</summary>
        public static Button CreateListButton(Transform parent, string text, UnityAction onClick, UiFonts fonts)
        {
            if (parent == null) return null;
            var row = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(Button));
            row.transform.SetParent(parent, false);
            var image = row.GetComponent<Image>();
            image.color = new Color(0.13f, 0.13f, 0.20f, 0.95f);
            var button = row.GetComponent<Button>();
            button.targetGraphic = image;

            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(row.transform, false);
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            Stretch(labelObject.GetComponent<RectTransform>());
            label.text = text ?? "";
            label.alignment = TextAlignmentOptions.Left;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.fontSize = 24f;
            // BUG-R3-05: sabit yukseklikli satirda uzun metin tasip alt
            // satirin ustune binmesin; TMP otomatik kucultur (en az 18pt),
            // yine tasma varsa tek satirda uc nokta ile kirpilir.
            label.fontSizeMax = 24f;
            label.fontSizeMin = 18f;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = new Color(0.95f, 0.92f, 0.82f, 1f);
            if (fonts != null) fonts.ApplyBody(label);
            if (onClick != null) button.onClick.AddListener(onClick);
            var layout = row.GetComponent<RectTransform>();
            layout.sizeDelta = new Vector2(0f, 44f);
            var element = row.AddComponent<LayoutElement>();
            element.preferredHeight = 44f;
            element.minHeight = 44f;
            element.flexibleHeight = 0f;
            return button;
        }

        public static void ClearChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(parent.GetChild(i).gameObject);
            }
        }

        public static void Stretch(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 2f);
            rect.offsetMax = new Vector2(-12f, -2f);
        }
    }

    /// <summary>Panel yazı tiplerini tek noktadan uygular (D-17: başlık Limelight, gövde Barlow).</summary>
    public class UiFonts
    {
        public TMP_FontAsset Title;
        public TMP_FontAsset Body;

        public void ApplyTitle(TextMeshProUGUI text)
        {
            if (text != null && Title != null) ApplyFont(text, Title);
        }

        public void ApplyBody(TextMeshProUGUI text)
        {
            if (text != null && Body != null) ApplyFont(text, Body);
        }

        // Prefab'a kayitli paylasilan materyal baska fontun atlasina isaret
        // edebilir (build sirasinda font.material henuz olusmadiysa TMP
        // varsayilan font materyalini yazar); font degisiminde materyali de
        // acikca ayni fonta cekmek gerekir yoksa glifler gorunmez.
        private static void ApplyFont(TextMeshProUGUI text, TMP_FontAsset font)
        {
            text.font = font;
            if (font.material != null) text.material = font.material;
        }
    }

    /// <summary>
    /// Sahne bootstrap'ının kaydettiği yazı tipleri (SceneBuilder asset'leri
    /// Bootstrap bileşenine atar). Asset bulunamazsa TMP varsayılanı kullanılır.
    /// </summary>
    public static class UiFontRegistry
    {
        public static TMP_FontAsset TitleFont;
        public static TMP_FontAsset BodyFont;

        public static void ApplyTitle(TextMeshProUGUI text)
        {
            if (text != null && TitleFont != null) ApplyFont(text, TitleFont);
        }

        public static void ApplyBody(TextMeshProUGUI text)
        {
            if (text != null && BodyFont != null) ApplyFont(text, BodyFont);
        }

        private static void ApplyFont(TextMeshProUGUI text, TMP_FontAsset font)
        {
            text.font = font;
            if (font.material != null) text.material = font.material;
        }
    }
}
