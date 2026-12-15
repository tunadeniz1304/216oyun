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

        // RP-3: katalog kart ızgarası (referans R-05/R-19). Kart 236x180:
        // üstte 236x96 görsel alanı (pastel ton + eşya sprite'ı veya
        // monogram), altta isim 17 Bold, yeşil fiyat 19 Bold, sağda kırmızı
        // bakım, en altta etki satırı. Renkler tema-uyumludur: koyu temada
        // (RP-2 öncesi) koyu kart, açık krem temada (RP-2 sonrası) açık krem
        // kart; metin UiTheme.TextColor/DimTextColor'dan gelir.
        // FIX-11 (r10): kart 224×196; üstte 112 px (kartın %57'si) ürün görseli alanı,
        // altta 19 px ad, 17 px fiyat, 16 px bakım/etki. Kart ızgarası (2×224+16=464)
        // panel iç genişliğiyle aynı; 2 satır + 8 px maske payı 412 px viewport'a sığar.
        public const float CatalogCardWidth = 224f;
        public const float CatalogCardHeight = 196f;
        public const float CatalogCardImageHeight = 112f;
        public const float CatalogCardGap = 16f;
        public const float CatalogCardRowGap = 12f;
        public const float CatalogCardTextSize = 19f;
        public const float CatalogCardPriceSize = 17f;
        public const float CatalogCardUpkeepSize = 16f;
        public const float CatalogCardEffectSize = 16f;
        // FIX-7/FIX-11: 512 px kaynak sprite'ların opak içeriği tuvalin ~%38'ini
        // kaplıyor; 290 px kutuda opak içerik ~110 px yüksekliğe ulaşır ve 112 px
        // görsel alanını (~kartın %56'sı) doldurur; taşan kısım saydamdır.
        public const float CatalogCardIconSize = 290f;

        private static readonly Color CatalogInk = new Color32(0x1E, 0x2B, 0x3A, 0xFF);
        private static readonly Color CatalogCardCream = new Color32(0xFA, 0xF6, 0xEC, 0xFF);
        private static readonly Color CatalogCardOutline = new Color32(0xC9, 0xA4, 0x5C, 0x8C);
        private static readonly Color CatalogGreenOnCream = new Color32(0x1B, 0x6E, 0x45, 0xFF);
        private static readonly Color CatalogGreenOnDark = new Color32(0x7E, 0xD9, 0xA0, 0xFF);
        private static readonly Color CatalogRedOnCream = new Color32(0x8E, 0x2A, 0x26, 0xFF);
        private static readonly Color CatalogRedOnDark = new Color32(0xFF, 0x8C, 0x73, 0xFF);

        private static bool IsLightSurface(Color color)
        {
            return (color.r + color.g + color.b) / 3f > 0.5f;
        }

        /// <summary>Kart gövdesi: açık temada sıcak krem (#FAF6EC), koyu temada çip rengi.</summary>
        public static Color CatalogCardSurfaceColor()
        {
            return IsLightSurface(UiTheme.PanelColor)
                ? CatalogCardCream
                : UiTheme.ChipColor;
        }

        /// <summary>Fiyat metni rengi: krem kartta koyu yeşil, koyu kartta açık yeşil.</summary>
        public static Color CatalogPriceColor()
        {
            return IsLightSurface(CatalogCardSurfaceColor()) ? CatalogGreenOnCream : CatalogGreenOnDark;
        }

        /// <summary>Bakım metni rengi: krem kartta koyu kırmızı, koyu kartta açık kırmızı.</summary>
        public static Color CatalogUpkeepColor()
        {
            return IsLightSurface(CatalogCardSurfaceColor()) ? CatalogRedOnCream : CatalogRedOnDark;
        }

        public static Button CreateItemCard(Transform parent, string cardName, Sprite sprite, string monogram,
            string title, string priceText, string upkeepText, string effectText, string badgeText,
            bool locked, bool selected, Color imageAreaColor, UnityAction onClick)
        {
            if (parent == null) return null;
            var obj = new GameObject(string.IsNullOrEmpty(cardName) ? "CatalogCard" : cardName,
                typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(CatalogCardWidth, CatalogCardHeight);

            Color surface = CatalogCardSurfaceColor();
            var image = obj.GetComponent<Image>();
            image.color = surface;
            var outline = obj.AddComponent<Outline>();
            outline.effectDistance = selected ? new Vector2(2.5f, -2.5f) : new Vector2(1.5f, -1.5f);
            outline.effectColor = selected
                ? UiTheme.AccentGold
                : (IsLightSurface(surface) ? CatalogCardOutline
                    : new Color(UiTheme.DimTextColor.r, UiTheme.DimTextColor.g, UiTheme.DimTextColor.b, 0.45f));
            if (IsLightSurface(surface))
            {
                var shadow = obj.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.12f, 0.16f, 0.22f, 0.18f);
                shadow.effectDistance = new Vector2(0f, -2f);
            }

            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f),
                pressedColor = new Color(0.92f, 0.92f, 0.92f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.72f, 0.72f, 0.72f, 0.85f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            button.interactable = !locked;
            obj.AddComponent<UiButtonHover>();

            // Görsel alanı (üst 224x112 — kartın ~%57'si)
            var areaObj = new GameObject("ImageArea", typeof(RectTransform), typeof(Image));
            areaObj.transform.SetParent(obj.transform, false);
            var areaRect = areaObj.GetComponent<RectTransform>();
            areaRect.anchorMin = new Vector2(0f, 1f);
            areaRect.anchorMax = new Vector2(1f, 1f);
            areaRect.pivot = new Vector2(0.5f, 1f);
            areaRect.offsetMin = new Vector2(0f, -CatalogCardImageHeight);
            areaRect.offsetMax = new Vector2(0f, 0f);
            var areaImage = areaObj.GetComponent<Image>();
            areaImage.color = imageAreaColor;
            areaImage.raycastTarget = false;

            // İsim (19 px Bold; çok uzun ad 18 px'e sığar, sığmazsa kısaltılır).
            var nameText = AddCardText(obj.transform, "NameText", title, CatalogCardTextSize, TextAlignmentOptions.TopLeft);
            PlaceTopLeft(nameText.rectTransform, BuildCatalogRules.CardSidePadding, BuildCatalogRules.CardNameTop,
                CatalogCardWidth - 2f * BuildCatalogRules.CardSidePadding, BuildCatalogRules.CardNameHeight);
            nameText.color = CatalogInk;
            nameText.fontStyle = FontStyles.Bold;
            nameText.alignment = TextAlignmentOptions.TopLeft;
            nameText.verticalAlignment = VerticalAlignmentOptions.Middle;
            nameText.enableAutoSizing = true;
            nameText.fontSizeMax = CatalogCardTextSize;
            nameText.fontSizeMin = 18f;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.overflowMode = TextOverflowModes.Ellipsis;

            var price = AddCardText(obj.transform, "PriceText", priceText, CatalogCardPriceSize, TextAlignmentOptions.TopLeft);
            PlaceTopLeft(price.rectTransform, BuildCatalogRules.CardPriceLeft, BuildCatalogRules.CardPriceTop,
                BuildCatalogRules.CardPriceWidth, BuildCatalogRules.CardTextHeight);
            price.color = CatalogPriceColor();
            price.fontStyle = FontStyles.Bold;
            price.textWrappingMode = TextWrappingModes.NoWrap;
            price.overflowMode = TextOverflowModes.Ellipsis;

            if (!string.IsNullOrEmpty(upkeepText))
            {
                var upkeep = AddCardText(obj.transform, "UpkeepText", upkeepText, CatalogCardUpkeepSize, TextAlignmentOptions.TopRight);
                PlaceTopLeft(upkeep.rectTransform, BuildCatalogRules.CardUpkeepLeft, BuildCatalogRules.CardPriceTop,
                    CatalogCardWidth - BuildCatalogRules.CardUpkeepLeft - BuildCatalogRules.CardUpkeepRightMargin,
                    BuildCatalogRules.CardTextHeight);
                upkeep.color = CatalogUpkeepColor();
                upkeep.textWrappingMode = TextWrappingModes.NoWrap;
                upkeep.overflowMode = TextOverflowModes.Ellipsis;
            }

            if (!string.IsNullOrEmpty(effectText))
            {
                var effect = AddCardText(obj.transform, "EffectText", effectText, CatalogCardEffectSize, TextAlignmentOptions.TopLeft);
                PlaceTopLeft(effect.rectTransform, BuildCatalogRules.CardSidePadding, BuildCatalogRules.CardEffectTop,
                    CatalogCardWidth - 2f * BuildCatalogRules.CardSidePadding, BuildCatalogRules.CardTextHeight);
                effect.color = UiTheme.DimTextColor;
                effect.textWrappingMode = TextWrappingModes.NoWrap;
                effect.overflowMode = TextOverflowModes.Ellipsis;
            }

            if (sprite != null)
            {
                var iconObj = new GameObject("ItemSprite", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(obj.transform, false);
                var iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.5f, 1f);
                iconRect.anchorMax = new Vector2(0.5f, 1f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = new Vector2(0f, -CatalogCardImageHeight * 0.5f);
                iconRect.sizeDelta = new Vector2(CatalogCardIconSize, CatalogCardIconSize);
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = sprite;
                iconImage.preserveAspect = true;
                iconImage.color = Color.white;
                iconImage.raycastTarget = false;
            }
            else if (!string.IsNullOrEmpty(monogram))
            {
                var mono = AddCardText(obj.transform, "MonogramText", monogram, 34f, TextAlignmentOptions.Center);
                var monoRect = mono.rectTransform;
                monoRect.anchorMin = new Vector2(0f, 1f);
                monoRect.anchorMax = new Vector2(1f, 1f);
                monoRect.pivot = new Vector2(0.5f, 1f);
                monoRect.offsetMin = new Vector2(0f, -CatalogCardImageHeight);
                monoRect.offsetMax = new Vector2(0f, 0f);
                mono.color = CatalogInk;
                mono.fontStyle = FontStyles.Bold;
                mono.alignment = TextAlignmentOptions.Center;
                mono.textWrappingMode = TextWrappingModes.NoWrap;
            }

            if (!string.IsNullOrEmpty(badgeText))
            {
                var badge = AddCardText(obj.transform, "BadgeText", badgeText, 11f, TextAlignmentOptions.Center);
                badge.rectTransform.anchorMin = new Vector2(0f, 1f);
                badge.rectTransform.anchorMax = new Vector2(0f, 1f);
                badge.rectTransform.pivot = new Vector2(0f, 1f);
                badge.rectTransform.anchoredPosition = new Vector2(8f, -8f);
                badge.rectTransform.sizeDelta = new Vector2(Mathf.Max(48f, badgeText.Length * 7.6f + 14f), 20f);
                badge.color = locked ? new Color32(0x8E, 0x2A, 0x26, 0xFF) : new Color32(0x1E, 0x2B, 0x3A, 0xFF);
                badge.fontStyle = FontStyles.Bold;
                var badgeBgObj = new GameObject("BadgeBg", typeof(RectTransform), typeof(Image));
                badgeBgObj.transform.SetParent(obj.transform, false);
                badgeBgObj.transform.SetSiblingIndex(badge.transform.GetSiblingIndex());
                var badgeBgRect = badgeBgObj.GetComponent<RectTransform>();
                badgeBgRect.anchorMin = new Vector2(0f, 1f);
                badgeBgRect.anchorMax = new Vector2(0f, 1f);
                badgeBgRect.pivot = new Vector2(0f, 1f);
                badgeBgRect.anchoredPosition = new Vector2(8f, -8f);
                badgeBgRect.sizeDelta = badge.rectTransform.sizeDelta;
                var badgeBg = badgeBgObj.GetComponent<Image>();
                badgeBg.color = locked
                    ? new Color32(0xF1, 0xD3, 0xCF, 0xFF)
                    : new Color32(0xF6, 0xE3, 0xB0, 0xFF);
                badgeBg.raycastTarget = false;
            }

            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }

        private static TextMeshProUGUI AddCardText(Transform parent, string name, string text,
            float size, TextAlignmentOptions alignment)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.fontSizeMax = size;
            tmp.alignment = alignment;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.raycastTarget = false;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        private static void PlaceTopLeft(RectTransform rect, float x, float top, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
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
