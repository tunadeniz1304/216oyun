using System;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// FIX-9: krem/yesil/kirmizi 9-slice yuvarlatilmis buton ve kart yuzeyi
    /// yardimcisi. Prefab butonlari dogru sprite'i tasiyorsa korur; runtime'da
    /// uretilen satir butonlari icin yuvarlatilmis sprite'i kendisi uretir.
    /// </summary>
    public static class UiRoundedStyle
    {
        public const int SpriteSize = 48;
        public const float CornerRadius = 16f;

        private static Sprite _roundedSprite;

        public static readonly Color DisabledButtonTint = new Color(0.78f, 0.78f, 0.74f, 0.88f);

        public static Sprite RoundedSprite()
        {
            if (_roundedSprite != null) return _roundedSprite;
            const int size = SpriteSize;
            const float radius = CornerRadius;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "fix9_rounded_surface";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            float border = radius + 2f;
            _roundedSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            _roundedSprite.name = "fix9_rounded_surface";
            _roundedSprite.hideFlags = HideFlags.HideAndDontSave;
            return _roundedSprite;
        }

        public static void ApplySurface(Image image, Color color)
        {
            if (image == null) return;
            image.sprite = RoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        /// <summary>
        /// Prefab butonu: beklenen renk sprite'i (green/cream/red) varsa onu korur;
        /// yoksa ayni renkte yuvarlatilmis yedek yuzeyle degistirir. Etiket rengi,
        /// punto ve ColorBlock her iki durumda da kontrastli olacak sekilde yazilir.
        /// </summary>
        public static void ApplyPrefabButton(Button button, Color background, Color foreground,
            string expectedSpriteToken, float fontSize = 22f, float minFontSize = 16f)
        {
            if (button == null) return;
            Image image = button.GetComponent<Image>();
            bool keepSprite = image != null && image.sprite != null && !string.IsNullOrEmpty(expectedSpriteToken)
                && image.sprite.name.IndexOf(expectedSpriteToken, StringComparison.OrdinalIgnoreCase) >= 0;
            ApplyButton(button, background, foreground, fontSize, minFontSize, keepSprite);
        }

        public static void ApplyButton(Button button, Color background, Color foreground,
            float fontSize = 20f, float minFontSize = 16f, bool keepExistingSprite = false)
        {
            if (button == null) return;
            Image image = button.GetComponent<Image>();
            if (image == null) image = button.gameObject.AddComponent<Image>();
            if (keepExistingSprite && image.sprite != null)
            {
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                ApplySurface(image, background);
            }
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.05f, 1.02f, 1f),
                pressedColor = new Color(0.88f, 0.86f, 0.82f, 1f),
                selectedColor = Color.white,
                disabledColor = DisabledButtonTint,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            if (button.GetComponent<Shadow>() == null)
            {
                var shadow = button.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.30f);
                shadow.effectDistance = new Vector2(0f, -2f);
                shadow.useGraphicAlpha = true;
            }
            if (button.GetComponent<UiButtonHover>() == null) button.gameObject.AddComponent<UiButtonHover>();
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            ApplyLabel(label, foreground, fontSize, minFontSize);
        }

        public static void ApplyLabel(TextMeshProUGUI label, Color foreground, float fontSize, float minFontSize)
        {
            if (label == null) return;
            label.color = foreground;
            label.fontSize = fontSize;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = Mathf.Min(minFontSize, fontSize);
            label.enableAutoSizing = true;
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.alignment = TextAlignmentOptions.Center;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.raycastTarget = false;
            UiFontRegistry.ApplyBody(label);
        }
    }
}
