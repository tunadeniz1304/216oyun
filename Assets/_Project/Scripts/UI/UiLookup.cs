using System;
using HouseEdge.UI.Theme;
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
    /// yinelenebilir olur). RP-2 sahibi: tema uyumlu runtime satır üreticileri
    /// ve font ağırlığı yardımcıları da burada durur.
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

        /// <summary>
        /// Çalışma anında buton listesinden satır butonu üretir (katalog/aday
        /// listeleri). RP-2: krem tema satırı — koyu mürekkep metin, krem
        /// gövde; satır hover/pressed geçişi UiTheme renkleriyle.
        /// </summary>
        public static Button CreateListButton(Transform parent, string text, UnityAction onClick, UiFonts fonts)
        {
            if (parent == null) return null;
            var row = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(Button));
            row.transform.SetParent(parent, false);
            var image = row.GetComponent<Image>();
            image.color = UiTheme.Cream200;
            var button = row.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1f, 0.98f, 0.93f, 1f),
                pressedColor = new Color(0.90f, 0.87f, 0.80f, 1f),
                selectedColor = new Color(1f, 0.98f, 0.93f, 1f),
                disabledColor = new Color(0.75f, 0.75f, 0.74f, 0.8f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };

            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(row.transform, false);
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            Stretch(labelObject.GetComponent<RectTransform>());
            label.text = text ?? "";
            label.alignment = TextAlignmentOptions.Left;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.fontSize = UiTheme.BodyFontSize;
            // BUG-R3-05: sabit yukseklikli satirda uzun metin tasip alt
            // satirin ustune binmesin; TMP otomatik kucultur (en az 18pt),
            // yine tasma varsa tek satirda uc nokta ile kirpilir.
            label.fontSizeMax = UiTheme.BodyFontSize;
            label.fontSizeMin = 18f;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = UiTheme.TextColor;
            if (fonts != null) fonts.ApplyBody(label);
            else UiFontRegistry.ApplySemiBold(label);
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

    /// <summary>
    /// Panel yazı tiplerini tek noktadan uygular. RP-2 tipografi ölçeği:
    /// başlık/değer Barlow Bold, gövde kuvvetli Barlow SemiBold, açıklama
    /// Barlow Regular; Limelight yalnız logo yedeği/gazete/kesit içindir.
    /// </summary>
    public class UiFonts
    {
        public TMP_FontAsset Title;
        public TMP_FontAsset Body;
        public TMP_FontAsset SemiBold;
        public TMP_FontAsset Bold;

        public void ApplyTitle(TextMeshProUGUI text)
        {
            if (text == null) return;
            TMP_FontAsset bold = Bold != null ? Bold : (SemiBold != null ? SemiBold : Body);
            if (bold != null) ApplyFont(text, bold);
            else UiFontRegistry.ApplyBold(text);
        }

        public void ApplyBody(TextMeshProUGUI text)
        {
            if (text == null) return;
            if (Body != null) ApplyFont(text, Body);
            else UiFontRegistry.ApplyBody(text);
        }

        public void ApplySemiBold(TextMeshProUGUI text)
        {
            if (text == null) return;
            TMP_FontAsset font = SemiBold != null ? SemiBold : (Bold != null ? Bold : Body);
            if (font != null) ApplyFont(text, font);
            else UiFontRegistry.ApplySemiBold(text);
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
    /// Bootstrap bileşenine atar). RP-2: BodyFont deterministik Barlow Regular;
    /// SemiBold/Bold ağırlıkları yüklü TMP font varlıkları arasından adıyla
    /// (barlow-semibold / barlow-bold) bulunur, bulunamazsa BodyFont'a düşer.
    /// Asset bulunamazsa TMP varsayılanı kullanılır.
    /// </summary>
    public static class UiFontRegistry
    {
        public static TMP_FontAsset TitleFont;
        public static TMP_FontAsset BodyFont;
        public static TMP_FontAsset SemiBoldFont;
        public static TMP_FontAsset BoldFont;

        public static void ApplyTitle(TextMeshProUGUI text)
        {
            ApplyRole(text, TextRole.H2);
        }

        public static void ApplyBody(TextMeshProUGUI text)
        {
            if (text == null) return;
            TMP_FontAsset font = ResolveRegular();
            if (font != null) ApplyFont(text, font);
        }

        public static void ApplySemiBold(TextMeshProUGUI text)
        {
            if (text == null) return;
            TMP_FontAsset font = ResolveSemiBold();
            if (font != null) ApplyFont(text, font);
        }

        public static void ApplyBold(TextMeshProUGUI text)
        {
            if (text == null) return;
            TMP_FontAsset font = ResolveBold();
            if (font != null) ApplyFont(text, font);
        }

        /// <summary>Metne tipografi rolünün ağırlığını uygular (boyut/renk değişmez).</summary>
        public static void ApplyRole(TextMeshProUGUI text, TextRole role)
        {
            if (text == null) return;
            int weight = UiTheme.FontWeightFor(role);
            if (weight >= 2) ApplyBold(text);
            else if (weight == 1) ApplySemiBold(text);
            else ApplyBody(text);
        }

        /// <summary>Rolü boyut + harf aralığı + ağırlıkla birlikte uygular.</summary>
        public static void ApplyRoleStyle(TextMeshProUGUI text, TextRole role, bool uppercase = false)
        {
            if (text == null) return;
            text.fontSize = UiTheme.FontSizeFor(role);
            text.characterSpacing = UiTheme.CharacterSpacingFor(role);
            bool upper = uppercase || UiTheme.IsUppercaseRole(role);
            if (upper && !string.IsNullOrEmpty(text.text)) text.text = text.text.ToUpperInvariant();
            ApplyRole(text, role);
        }

        public static TMP_FontAsset ResolveRegular()
        {
            if (BodyFont != null && !IsWeight(BodyFont, "bold") && !IsWeight(BodyFont, "semibold")) return BodyFont;
            if (BodyFont != null) return BodyFont;
            return FindLoaded("barlow-regular", "barlow regular") ?? FindLoaded("barlow");
        }

        public static TMP_FontAsset ResolveSemiBold()
        {
            if (SemiBoldFont != null) return SemiBoldFont;
            TMP_FontAsset found = FindLoaded("barlow-semibold", "barlow semibold");
            if (found != null) return found;
            if (BodyFont != null && IsWeight(BodyFont, "semibold")) return BodyFont;
            return ResolveBold();
        }

        public static TMP_FontAsset ResolveBold()
        {
            if (BoldFont != null) return BoldFont;
            TMP_FontAsset found = FindLoaded("barlow-bold", "barlow bold");
            if (found != null) return found;
            if (BodyFont != null && IsWeight(BodyFont, "bold")) return BodyFont;
            return BodyFont;
        }

        public static TMP_FontAsset ResolveTitle()
        {
            if (TitleFont != null) return TitleFont;
            return FindLoaded("limelight");
        }

        private static bool IsWeight(TMP_FontAsset font, string weightToken)
        {
            return font != null && !string.IsNullOrEmpty(font.name)
                && font.name.ToLowerInvariant().Contains(weightToken);
        }

        private static TMP_FontAsset FindLoaded(params string[] tokens)
        {
            TMP_FontAsset[] all = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            for (int t = 0; t < tokens.Length; t++)
            {
                for (int i = 0; i < all.Length; i++)
                {
                    TMP_FontAsset font = all[i];
                    if (font == null || string.IsNullOrEmpty(font.name)) continue;
                    if (font.name.ToLowerInvariant().Contains(tokens[t])) return font;
                }
            }
            return null;
        }

        public static void ApplyFont(TextMeshProUGUI text, TMP_FontAsset font)
        {
            if (text == null || font == null) return;
            text.font = font;
            if (font.material != null) text.material = font.material;
        }
    }
}
