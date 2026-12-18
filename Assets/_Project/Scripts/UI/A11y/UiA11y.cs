using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HouseEdge.UI.Theme;

namespace HouseEdge.UI
{
    /// <summary>
    /// A11Y18-02/03/07/08: ortak erisilebilirlik yardimcilari.
    /// - 1280x720 okunabilirlik: CanvasScaler esleme carpani, 720p'de
    ///   kritik metinlerin 12 px altina dusmemesi icin taban yukseltme.
    /// - Metin olcegi (100/115/130%) icin TMP puntosu hesabi.
    /// - Renk korlugu guvenli palet eslemesi + kalici semboller.
    /// TUM fonksiyonlar saftir; EditMode testlerinde dogrudan cagrilir.
    /// </summary>
    public static class UiA11y
    {
        // ------------------------------------------------------------------
        // 720p / CanvasScaler
        // ------------------------------------------------------------------

        public const float CanvasReferenceWidth = 1920f;
        public const float CanvasReferenceHeight = 1080f;
        /// <summary>SceneBuilder CanvasScaler.matchWidthOrHeight degeri (tek kaynak).</summary>
        public const float CanvasMatchWidthOrHeight = 0.5f;

        /// <summary>1280x720'de 1920x1080 referansinin olcegi (2/3).</summary>
        public const float ScaleAt720 = 2f / 3f;

        /// <summary>720p'de kritik metinlerin okunur alt siniri (piksel).</summary>
        public const float MinReadablePxAt720 = 12f;

        /// <summary>720p taban yukseltmesi uygulanan en kucuk 1080p punto (16-17 px alti mikro metin haric).</summary>
        public const float MinFontForFloor = 14f;

        /// <summary>720p'de 12 px altina dusmeyen en kucuk 1080p punto: 18 * 2/3 = 12.</summary>
        public const float MinCriticalFontSize = 18f;

        public const int Max720pWidth = 1366;
        public const int Max720pHeight = 768;

        /// <summary>CanvasScaler'in ScaleWithScreenSize formuluyle ayni olcek carpani.</summary>
        public static float ResolveCanvasScaleFactor(float screenWidth, float screenHeight,
            float matchWidthOrHeight = CanvasMatchWidthOrHeight)
        {
            if (screenWidth <= 0f || screenHeight <= 0f) return 1f;
            double logWidth = Math.Log(screenWidth / CanvasReferenceWidth, 2.0);
            double logHeight = Math.Log(screenHeight / CanvasReferenceHeight, 2.0);
            double weight = Math.Max(0.0, Math.Min(1.0, matchWidthOrHeight));
            double logWeighted = logWidth + (logHeight - logWidth) * weight;
            return (float)Math.Pow(2.0, logWeighted);
        }

        public static float EffectiveFontPx(float fontSize, int screenWidth, int screenHeight)
        {
            return fontSize * ResolveCanvasScaleFactor(screenWidth, screenHeight, CanvasMatchWidthOrHeight);
        }

        /// <summary>1280x720 (ve benzeri kucuk 16:9) sinifi mi?</summary>
        public static bool Is720pClass(int screenWidth, int screenHeight)
        {
            return screenWidth > 0 && screenHeight > 0
                && screenWidth <= Max720pWidth && screenHeight <= Max720pHeight;
        }

        /// <summary>
        /// 1080p referans puntosunu kullanici metin olcegi ve ekran sinifiyla
        /// birlikte cozer. 720p sinifinda 14 px ve ustu metinler 12 px'in
        /// altina inmez (or. 16 -> 18 = 12 px @720p; 18 -> 12 px korunur).
        /// </summary>
        public static float ResolveScaledFontSize(float baseSize, float uiTextScale, int screenWidth, int screenHeight)
        {
            if (baseSize <= 0f) return baseSize;
            float scale = uiTextScale <= 0f ? 1f : uiTextScale;
            float size = baseSize * scale;
            if (baseSize >= MinFontForFloor && Is720pClass(screenWidth, screenHeight))
            {
                float canvasFactor = ResolveCanvasScaleFactor(screenWidth, screenHeight, CanvasMatchWidthOrHeight);
                if (canvasFactor > 0f && size * canvasFactor < MinReadablePxAt720)
                {
                    size = MinReadablePxAt720 / canvasFactor;
                }
            }
            return size;
        }

        // ------------------------------------------------------------------
        // Renk korlugu guvenli palet + kalici semboller
        // ------------------------------------------------------------------

        /// <summary>Renk korlugu paleti: pozitif/iyi bilgi mavi (#5CC8FF, koyu zeminde).</summary>
        public static readonly Color ColorblindBlue = UiTheme.Hex("5CC8FF");
        /// <summary>Renk korlugu paleti: negatif/kotu/uyari bilgisi turuncu (#FFB020, koyu zeminde).</summary>
        public static readonly Color ColorblindOrange = UiTheme.Hex("FFB020");
        /// <summary>Krem/acik zemin uzerinde mavi bilgi metni (#0B5C8A, ~6.4:1).</summary>
        public static readonly Color ColorblindBlueOnLight = UiTheme.Hex("0B5C8A");
        /// <summary>Krem/acik zemin uzerinde turuncu/uyari metni (#8A4B00, ~6.0:1).</summary>
        public static readonly Color ColorblindAmberOnLight = UiTheme.Hex("8A4B00");
        /// <summary>Yesil dolgu (#4AB16C) yerine mavi dolgu; koyu murekkeple ~4.8:1.</summary>
        public static readonly Color ColorblindBlueFill = UiTheme.Hex("3E9BE0");
        /// <summary>Kirmizi dolgu (#B8413A) yerine koyu amber dolgu; krem metinle ~5.5:1.</summary>
        public static readonly Color ColorblindAmberFill = UiTheme.Hex("9A4A00");

        // Kalici sembol/ikon karakterleri (metin her zaman renkten bagimsiz anlam tasir).
        public const string GlyphPositive = "+";
        public const string GlyphNegative = "\u2212"; // −
        public const string GlyphWarning = "!";
        public const string GlyphCheck = "\u2713"; // ✓
        public const string GlyphCross = "\u00D7"; // ×
        public const string GlyphQuestion = "?";
        public const string GlyphUp = "\u25B2"; // ▲
        public const string GlyphDown = "\u25BC"; // ▼

        private const float ColorTolerance = 0.015f;

        /// <summary>
        /// Bilinen tema yesil/kirmizi bilgi renklerini renk-korlugu guvenli
        /// mavi/turuncu ciftlere cevirir; eslesmeyen renkler aynen doner.
        /// Bilesik (idempotent): mavi/turuncu hedefler tekrar eslesmez.
        /// </summary>
        public static Color MapColor(Color color)
        {
            if (Matches(color, "7ED9A0") || Matches(color, "7BE495") || Matches(color, "7CE495")) return ColorblindBlue;
            if (Matches(color, "FF8C73") || Matches(color, "FF8A7A") || Matches(color, "FF8A73")) return ColorblindOrange;
            if (Matches(color, "4AB16C")) return ColorblindBlueFill;
            if (Matches(color, "1B6E45") || Matches(color, "175E3A") || Matches(color, "1C6E45")) return ColorblindBlueOnLight;
            if (Matches(color, "B8413A")) return ColorblindAmberFill;
            if (Matches(color, "8E2A26")) return ColorblindAmberOnLight;
            return color;
        }

        public static Color SemanticColor(Color original, bool colorblind)
        {
            return colorblind ? MapColor(original) : original;
        }

        public static Color SemanticColor(Color original)
        {
            return MapColorWithSetting(original, A11ySettings.Colorblind);
        }

        private static Color MapColorWithSetting(Color original, bool colorblind)
        {
            return colorblind ? MapColor(original) : original;
        }

        /// <summary>Renk korlugu modunda aciklamali sembol on eki (ornek: "▼ -$9,251").</summary>
        public static string TagWithGlyph(string text, string glyph)
        {
            if (string.IsNullOrEmpty(text)) return text ?? "";
            if (string.IsNullOrEmpty(glyph)) return text;
            if (text.StartsWith(glyph, StringComparison.Ordinal)) return text;
            return glyph + " " + text;
        }

        private static bool Matches(Color color, string hex)
        {
            Color target = UiTheme.Hex(hex);
            return Mathf.Abs(color.r - target.r) <= ColorTolerance
                && Mathf.Abs(color.g - target.g) <= ColorTolerance
                && Mathf.Abs(color.b - target.b) <= ColorTolerance;
        }

        // ------------------------------------------------------------------
        // Sahne taramasi (metin olcegi)
        // ------------------------------------------------------------------

        /// <summary>
        /// Tum TMP metinlerine metin olcegi / 720p tabanini uygular. Bilesen
        /// temel puntolari ilk eklemede saklar; tekrar cagirmak idempotenttir.
        /// </summary>
        public static int ApplyTextScaleToScene(float uiTextScale, int screenWidth, int screenHeight)
        {
            TMP_Text[] texts = UnityEngine.Object.FindObjectsByType<TMP_Text>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int applied = 0;
            for (int i = 0; i < texts.Length; i++)
            {
                TMP_Text text = texts[i];
                if (text == null) continue;
                UiA11yTextScale scaler = text.GetComponent<UiA11yTextScale>();
                if (scaler == null) scaler = text.gameObject.AddComponent<UiA11yTextScale>();
                scaler.Apply(text, uiTextScale, screenWidth, screenHeight);
                applied++;
            }
            return applied;
        }
    }

    /// <summary>
    /// A11Y18-02/03: tek bir TMP metninin temel punto degerlerini saklayip
    /// metin olcegi + 720p taban kuralini uygulayan runtime bileseni.
    /// </summary>
    public class UiA11yTextScale : MonoBehaviour
    {
        private bool _captured;
        private float _baseFontSize;
        private float _baseFontSizeMax;
        private float _baseFontSizeMin;
        private bool _baseAutoSize;

        public bool HasCaptured { get { return _captured; } }
        public float BaseFontSize { get { return _baseFontSize; } }
        public float BaseFontSizeMax { get { return _baseFontSizeMax; } }
        public float BaseFontSizeMin { get { return _baseFontSizeMin; } }
        public bool BaseAutoSize { get { return _baseAutoSize; } }

        public void Capture(TMP_Text text)
        {
            if (_captured || text == null) return;
            _baseFontSize = text.fontSize;
            _baseAutoSize = text.enableAutoSizing;
            _baseFontSizeMax = text.fontSizeMax > 0f ? text.fontSizeMax : _baseFontSize;
            _baseFontSizeMin = text.fontSizeMin > 0f ? text.fontSizeMin : _baseFontSize;
            _captured = true;
        }

        public void Apply(TMP_Text text, float uiScale, int screenWidth, int screenHeight)
        {
            if (text == null) return;
            if (!_captured) Capture(text);
            if (!_captured) return;
            float scaled = UiA11y.ResolveScaledFontSize(_baseFontSize, uiScale, screenWidth, screenHeight);
            text.fontSize = scaled;
            if (_baseAutoSize)
            {
                float max = UiA11y.ResolveScaledFontSize(_baseFontSizeMax, uiScale, screenWidth, screenHeight);
                float min = UiA11y.ResolveScaledFontSize(_baseFontSizeMin, uiScale, screenWidth, screenHeight);
                if (max < scaled) max = scaled;
                if (min > max) min = max;
                text.fontSizeMax = max;
                text.fontSizeMin = min;
            }
        }
    }
}
