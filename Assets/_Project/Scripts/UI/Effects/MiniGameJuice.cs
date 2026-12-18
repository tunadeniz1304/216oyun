using System.Collections.Generic;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>Mini oyun ve gece raporu juice'u için prosedürel ikon türleri (harici sprite gerekmez).</summary>
    public enum MiniGameIconKind
    {
        None = 0,
        Circle = 1,
        Ring = 2,
        Star = 3,
        Coin = 4,
        Bag = 5,
        Receipt = 6,
        Chart = 7,
        Plus = 8,
        Stop = 9,
        Double = 10,
        Up = 11,
        Down = 12,
        Diamond = 13
    }

    /// <summary>
    /// UI-G4 saf juice matematiği (EditMode/net8 testlerinde doğrulanır): yüzen
    /// "+$X" etiketi, rapor NET sayacı (0→değer rulmanı), kısa parlama ve basma popu.
    /// UnityEngine çağırmaz.
    /// </summary>
    public static class MiniGameJuiceMath
    {
        public const float ReportCountDuration = 0.5f;
        public const float FloatLabelDuration = 0.75f;
        public const float FloatLabelRise = 58f;
        public const float FloatLabelStartScale = 0.82f;
        public const float FloatLabelPeakScale = 1.12f;
        public const float FlashDuration = 0.45f;
        public const float PressScale = 0.94f;
        public const float PressDuration = 0.12f;
        public const float BannerPulseAmplitude = 0.035f;
        public const float BannerPulseDuration = 0.24f;

        public static float Clamp01(float value)
        {
            if (value < 0f) return 0f;
            if (value > 1f) return 1f;
            return value;
        }

        public static float EaseOutCubic(float progress01)
        {
            double u = 1.0 - Clamp01(progress01);
            return (float)(1.0 - u * u * u);
        }

        /// <summary>Yüzen etiketin yükselme mesafesi (px): hızlı başlar, yavaşlar.</summary>
        public static float FloatRise(float progress01)
        {
            return FloatLabelRise * EaseOutCubic(progress01);
        }

        /// <summary>Yüzen etiket alfası: ilk %40 tam görünür, sonra yumuşak sönüm.</summary>
        public static float FloatAlpha(float progress01)
        {
            float t = Clamp01(progress01);
            if (t <= 0.4f) return 1f;
            double k = (t - 0.4) / 0.6;
            return (float)(1.0 - k * k);
        }

        /// <summary>Yüzen etiket ölçeği: 0.82 → 1.12 → 1.0 (kısa pop).</summary>
        public static float FloatScale(float progress01)
        {
            float t = Clamp01(progress01);
            if (t < 0.22f)
                return Mathf.Lerp(FloatLabelStartScale, FloatLabelPeakScale, EaseOutCubic(t / 0.22f));
            if (t < 0.5f)
                return Mathf.Lerp(FloatLabelPeakScale, 1f, (t - 0.22f) / 0.28f);
            return 1f;
        }

        /// <summary>Kısa parlama: 0 → 1 → 0 (sinüs tepe).</summary>
        public static float FlashAlpha(float progress01)
        {
            float t = Clamp01(progress01);
            if (t <= 0f || t >= 1f) return 0f;
            return Mathf.Sin(t * Mathf.PI);
        }

        /// <summary>Basma popu ölçeği: basılıyken 0.94, bırakınca 1.0.</summary>
        public static float PressScaleAt(bool pressed)
        {
            return pressed ? PressScale : 1f;
        }

        /// <summary>
        /// Sayı rulmanı: nihai metnin biçimini (önek/sonek/ondalık/binlik) koruyarak
        /// 0 → nihai değer arasını verilen ilerlemede biçimlendirir. İlerleme 1'de
        /// çıktı birebir <paramref name="finalText"/> olur.
        /// </summary>
        public static string CountUpText(string finalText, float progress01)
        {
            if (string.IsNullOrEmpty(finalText)) return finalText ?? "";
            float t = Clamp01(progress01);
            if (t >= 1f) return finalText;
            NumericPopMath.ParsedText parsed;
            if (!NumericPopMath.TryParse(finalText, out parsed) || !parsed.HasNumber)
                return finalText;
            double shown = NumericPopMath.Interpolate(0.0, parsed.Value, t);
            return NumericPopMath.Format(parsed, shown);
        }

        /// <summary>Kazançta "+$X", kayıpta "-$X" (yüzen etiket metni).</summary>
        public static string SignedCash(int amount)
        {
            return HudTextFormatter.FormatSignedCash(amount);
        }
    }

    /// <summary>Prosedürel ikon ve yumuşak parlama sprite'ları (tek seferlik üretim, önbellekli).</summary>
    public static class MiniGameJuiceSprites
    {
        private const int IconSize = 48;
        private static readonly Dictionary<MiniGameIconKind, Sprite> Icons =
            new Dictionary<MiniGameIconKind, Sprite>();
        private static Sprite _glow;

        public static Sprite Icon(MiniGameIconKind kind)
        {
            if (kind == MiniGameIconKind.None) return null;
            Sprite cached;
            if (Icons.TryGetValue(kind, out cached) && cached != null) return cached;
            Sprite built = BuildIcon(kind);
            Icons[kind] = built;
            return built;
        }

        /// <summary>Yumuşak radyal altın parlama (beyaz; renk Image.color ile verilir).</summary>
        public static Sprite Glow()
        {
            if (_glow != null) return _glow;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            texture.Apply();
            _glow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            _glow.name = "MiniGameJuiceGlow";
            return _glow;
        }

        private static Sprite BuildIcon(MiniGameIconKind kind)
        {
            var texture = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    float alpha = 0f;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            float u = ((x + 0.25f + sx * 0.5f) / IconSize) * 2f - 1f;
                            float v = ((y + 0.25f + sy * 0.5f) / IconSize) * 2f - 1f;
                            alpha += Coverage(kind, u, v);
                        }
                    }
                    alpha *= 0.25f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
                }
            }
            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, IconSize, IconSize), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "MiniGameIcon_" + kind;
            return sprite;
        }

        private static float Coverage(MiniGameIconKind kind, float u, float v)
        {
            switch (kind)
            {
                case MiniGameIconKind.Circle:
                    return Soft(0.92f - Mathf.Sqrt(u * u + v * v), 0.08f);
                case MiniGameIconKind.Ring:
                {
                    float r = Mathf.Sqrt(u * u + v * v);
                    return Mathf.Min(Soft(0.94f - r, 0.06f), Soft(r - 0.62f, 0.06f));
                }
                case MiniGameIconKind.Star:
                {
                    float r = Mathf.Sqrt(u * u + v * v);
                    float theta = Mathf.Atan2(u, v);
                    float spikes = Mathf.Pow(Mathf.Abs(Mathf.Cos(theta * 2.5f)), 0.65f);
                    float radius = 0.34f + 0.62f * spikes;
                    return Soft(radius - r, 0.07f);
                }
                case MiniGameIconKind.Coin:
                {
                    float r = Mathf.Sqrt(u * u + v * v);
                    float disc = Soft(0.92f - r, 0.06f);
                    float groove = Soft(r - 0.56f, 0.05f) * Soft(0.68f - r, 0.05f);
                    float center = Soft(r - 0.2f, 0.06f);
                    return Mathf.Clamp01(disc - groove + center * 0.35f);
                }
                case MiniGameIconKind.Bag:
                {
                    float body = RoundedBox(u, v + 0.16f, 0.66f, 0.6f, 0.22f);
                    float dx = u;
                    float dy = v - 0.42f;
                    float ring = Mathf.Sqrt(dx * dx + dy * dy);
                    float handle = Mathf.Min(Soft(0.4f - ring, 0.05f), Soft(ring - 0.26f, 0.05f)) * Soft(v - 0.36f, 0.05f);
                    float band = RoundedBox(u, v - 0.1f, 0.5f, 0.1f, 0.04f);
                    return Mathf.Clamp01(Mathf.Max(body, handle) * (1f - band * 0.85f));
                }
                case MiniGameIconKind.Receipt:
                {
                    float width = 0.56f;
                    float bottom = -0.86f + 0.16f * Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f / width));
                    float body = Mathf.Min(Soft(width - Mathf.Abs(u), 0.05f),
                        Mathf.Min(Soft(0.86f - v, 0.05f), Soft(v - bottom, 0.04f)));
                    float line1 = RoundedBox(u, v - 0.34f, 0.36f, 0.07f, 0.03f);
                    float line2 = RoundedBox(u, v - 0.08f, 0.36f, 0.07f, 0.03f);
                    float line3 = RoundedBox(u, v + 0.18f, 0.24f, 0.07f, 0.03f);
                    float cut = Mathf.Clamp01(line1 + line2 + line3);
                    return Mathf.Clamp01(body * (1f - cut * 0.9f));
                }
                case MiniGameIconKind.Chart:
                {
                    float bar1 = RoundedBox(u + 0.5f, v + 0.36f, 0.17f, 0.44f, 0.04f);
                    float bar2 = RoundedBox(u, v + 0.1f, 0.17f, 0.7f, 0.04f);
                    float bar3 = RoundedBox(u - 0.5f, v - 0.16f, 0.17f, 0.96f, 0.04f);
                    float baseLine = RoundedBox(u, v - 0.86f, 0.78f, 0.07f, 0.03f);
                    return Mathf.Clamp01(Mathf.Max(Mathf.Max(bar1, bar2), Mathf.Max(bar3, baseLine)));
                }
                case MiniGameIconKind.Plus:
                {
                    float a = RoundedBox(u, v, 0.22f, 0.7f, 0.05f);
                    float b = RoundedBox(u, v, 0.7f, 0.22f, 0.05f);
                    return Mathf.Max(a, b);
                }
                case MiniGameIconKind.Stop:
                    return RoundedBox(u, v, 0.62f, 0.62f, 0.14f);
                case MiniGameIconKind.Double:
                {
                    float top = RoundedBox(u, v - 0.3f, 0.68f, 0.14f, 0.06f);
                    float bottom = RoundedBox(u, v + 0.3f, 0.68f, 0.14f, 0.06f);
                    return Mathf.Max(top, bottom);
                }
                case MiniGameIconKind.Up:
                    return Soft((0.72f - v) * 0.82f - Mathf.Abs(u) * 1f, 0.08f) * Soft(v + 0.62f, 0.06f);
                case MiniGameIconKind.Down:
                    return Soft((0.72f + v) * 0.82f - Mathf.Abs(u) * 1f, 0.08f) * Soft(0.62f - v, 0.06f);
                case MiniGameIconKind.Diamond:
                    return Soft(0.82f - (Mathf.Abs(u) + Mathf.Abs(v)), 0.08f);
                default:
                    return 0f;
            }
        }

        private static float Soft(float signedDistance, float feather)
        {
            return Mathf.Clamp01(signedDistance / feather + 0.5f);
        }

        private static float RoundedBox(float u, float v, float halfWidth, float halfHeight, float corner)
        {
            float qx = Mathf.Abs(u) - (halfWidth - corner);
            float qy = Mathf.Abs(v) - (halfHeight - corner);
            float outside = Mathf.Sqrt(Mathf.Max(qx, 0f) * Mathf.Max(qx, 0f) + Mathf.Max(qy, 0f) * Mathf.Max(qy, 0f));
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            float dist = outside + inside - corner;
            return Soft(-dist, 0.045f);
        }
    }

    /// <summary>
    /// Yüzen "+$X" / "-$X" etiketi (MR-06): kazanç anında tablonun üstünde belirir,
    /// ~58 px yükselir, kısa pop ile büyür ve 0.75 sn'de söner. Tek örnek yeniden
    /// kullanılır (ek tahsis yok).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class FloatingCashText : MonoBehaviour
    {
        private TextMeshProUGUI _text;
        private Vector2 _baseAnchored;
        private float _elapsed;
        private float _duration = MiniGameJuiceMath.FloatLabelDuration;
        private bool _playing;
        private bool _layedOut;

        public bool IsPlaying { get { return _playing; } }
        public string CurrentText { get { return _text != null ? _text.text : ""; } }

        private void Awake()
        {
            EnsureText();
        }

        private void EnsureText()
        {
            if (_text != null) return;
            _text = GetComponent<TextMeshProUGUI>();
            if (_text == null) _text = gameObject.AddComponent<TextMeshProUGUI>();
            _text.fontStyle = FontStyles.Bold;
            _text.alignment = TextAlignmentOptions.Center;
            _text.verticalAlignment = VerticalAlignmentOptions.Middle;
            _text.textWrappingMode = TextWrappingModes.NoWrap;
            _text.overflowMode = TextOverflowModes.Overflow;
            _text.raycastTarget = false;
            _text.fontSize = 40f;
            _text.fontSizeMax = 40f;
            _text.fontSizeMin = 24f;
            _text.enableAutoSizing = true;
            UiFontRegistry.ApplyBody(_text);
        }

        private void ApplyLayout()
        {
            if (_layedOut) return;
            _layedOut = true;
            var rect = (RectTransform)transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(320f, 56f);
        }

        public void Show(float tableX, float tableY, string text, Color color, float duration = -1f)
        {
            EnsureText();
            ApplyLayout();
            _duration = duration > 0f ? duration : MiniGameJuiceMath.FloatLabelDuration;
            _baseAnchored = new Vector2(tableX, -tableY);
            _text.text = text ?? "";
            _text.color = color;
            _elapsed = 0f;
            _playing = true;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            Apply(0f);
        }

        private void Update()
        {
            if (!_playing) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _duration));
            Apply(t);
            if (t >= 1f)
            {
                _playing = false;
                gameObject.SetActive(false);
            }
        }

        private void Apply(float t)
        {
            var rect = (RectTransform)transform;
            if (A11ySettings.ReduceMotion)
            {
                // A11Y18-07: yuzer etiket sabit kalir (yukselme/pop yok).
                rect.anchoredPosition = _baseAnchored;
                rect.localScale = Vector3.one;
                if (_text != null)
                {
                    Color c = _text.color;
                    c.a = (1f - t) > 0.6f ? 1f : Mathf.Clamp01(((1f - t) / 0.6f));
                    _text.color = c;
                }
                return;
            }
            rect.anchoredPosition = _baseAnchored + new Vector2(0f, MiniGameJuiceMath.FloatRise(t));
            float s = MiniGameJuiceMath.FloatScale(t);
            rect.localScale = new Vector3(s, s, 1f);
            if (_text != null)
            {
                Color c = _text.color;
                c.a = MiniGameJuiceMath.FloatAlpha(t);
                _text.color = c;
            }
        }

        /// <summary>Tablo kökünde (sol-üst orijinli koordinat) yüzen etiketi bulur/oluşturur ve oynatır.</summary>
        public static FloatingCashText Play(Transform tableRoot, float tableX, float tableY, string text, Color color,
            float fontSize = 40f)
        {
            if (tableRoot == null) return null;
            Transform found = tableRoot.Find("FloatingCashLabel");
            FloatingCashText label;
            if (found != null)
            {
                label = found.GetComponent<FloatingCashText>();
                if (label == null) label = found.gameObject.AddComponent<FloatingCashText>();
            }
            else
            {
                var obj = new GameObject("FloatingCashLabel", typeof(RectTransform));
                obj.transform.SetParent(tableRoot, false);
                label = obj.AddComponent<FloatingCashText>();
            }
            label.EnsureText();
            if (label._text != null)
            {
                label._text.fontSize = fontSize;
                label._text.fontSizeMax = fontSize;
                label._text.fontSizeMin = Mathf.Min(24f, fontSize);
            }
            // Etiket daima en üstte çizilsin.
            label.transform.SetAsLastSibling();
            label.Show(tableX, tableY, text, color);
            return label;
        }
    }

    /// <summary>
    /// Kısa parlama: hedef Image'ın alfa değerini 0 → tasarım → 0 eğrisiyle oynatır.
    /// Altın çerçeve/parlama katmanları için (slot kazanç halkası, Hi-Lo kazanan kart,
    /// rapor NET kartı). Tasarım alfası Awake'te saklanır.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class JuiceFlash : MonoBehaviour
    {
        private Image _image;
        private Color _baseColor = Color.white;
        private float _designAlpha = -1f;
        private bool _captured;
        private bool _playing;
        private float _elapsed;
        private float _duration = MiniGameJuiceMath.FlashDuration;

        public bool IsPlaying { get { return _playing; } }

        private void Awake()
        {
            Capture();
        }

        private void Capture()
        {
            if (_captured) return;
            _image = GetComponent<Image>();
            if (_image != null)
            {
                _baseColor = _image.color;
                _designAlpha = _baseColor.a;
            }
            _captured = true;
        }

        private void OnDisable()
        {
            _playing = false;
            if (_captured && _image != null)
            {
                Color c = _baseColor;
                c.a = 0f;
                _image.color = c;
            }
        }

        public void Play(float duration = -1f)
        {
            if (A11ySettings.ReduceMotion)
            {
                _playing = false;
                return;
            }
            Capture();
            if (_image == null) return;
            // Oynatma anındaki renk tonu (kazanç altın / kayıp kırmızı) taban alınır;
            // tasarım alfası korunur (OnDisable sonrası alfa 0 olsa bile).
            Color current = _image.color;
            if (current.a > 0.01f) _designAlpha = current.a;
            current.a = _designAlpha > 0f ? _designAlpha : 1f;
            _baseColor = current;
            _duration = duration > 0f ? duration : MiniGameJuiceMath.FlashDuration;
            _elapsed = 0f;
            _playing = true;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            ApplyAlpha(0f);
        }

        private void Update()
        {
            if (!_playing) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _duration));
            ApplyAlpha(MiniGameJuiceMath.FlashAlpha(t));
            if (t >= 1f)
            {
                _playing = false;
                ApplyAlpha(0f);
            }
        }

        private void ApplyAlpha(float k)
        {
            if (_image == null) return;
            Color c = _baseColor;
            c.a = _baseColor.a * Mathf.Clamp01(k);
            _image.color = c;
        }
    }

    /// <summary>
    /// Altın çerçeve parlaması: hedef Outline'ın alfa değerini taban → tepe → taban
    /// eğrisiyle oynatır (NET kartı, blackjack kazanan el). Zemin/metin rengine dokunmaz.
    /// </summary>
    [RequireComponent(typeof(Outline))]
    public class JuiceOutlinePulse : MonoBehaviour
    {
        private Outline _outline;
        private Color _baseColor = Color.white;
        private Vector2 _baseDistance = new Vector2(1.5f, -1.5f);
        private bool _captured;
        private bool _playing;
        private float _elapsed;
        private float _duration = MiniGameJuiceMath.FlashDuration;

        public bool IsPlaying { get { return _playing; } }

        private void Awake()
        {
            Capture();
        }

        private void Capture()
        {
            if (_captured) return;
            _outline = GetComponent<Outline>();
            if (_outline != null)
            {
                _baseColor = _outline.effectColor;
                _baseDistance = _outline.effectDistance;
            }
            _captured = true;
        }

        public void Play(float duration = -1f)
        {
            if (A11ySettings.ReduceMotion)
            {
                _playing = false;
                return;
            }
            Capture();
            if (_outline == null) return;
            // Her oynatmada güncel çerçeve rengi taban alınır (kayıp/kazanç rengi korunur).
            _baseColor = _outline.effectColor;
            _baseDistance = _outline.effectDistance;
            _duration = duration > 0f ? duration : MiniGameJuiceMath.FlashDuration;
            _elapsed = 0f;
            _playing = true;
            Apply(0f);
        }

        private void OnDisable()
        {
            _playing = false;
            Restore();
        }

        private void Update()
        {
            if (!_playing) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _duration));
            Apply(MiniGameJuiceMath.FlashAlpha(t));
            if (t >= 1f)
            {
                _playing = false;
                Restore();
            }
        }

        private void Restore()
        {
            if (!_captured || _outline == null) return;
            _outline.effectColor = _baseColor;
            _outline.effectDistance = _baseDistance;
        }

        private void Apply(float k)
        {
            if (_outline == null) return;
            // Tabanın %35'i kalır, tepe anında tam parlaklık + kalın çizgi.
            Color c = _baseColor;
            c.a = _baseColor.a * (0.35f + 0.65f * Mathf.Clamp01(k));
            _outline.effectColor = c;
            _outline.effectDistance = Vector2.Lerp(_baseDistance, new Vector2(3f, -3f), Mathf.Clamp01(k));
        }
    }

    /// <summary>
    /// Sayı rulmanı (MR-07): metni 0'dan nihai değere ~0.5 sn'de kaydırır, son karede
    /// birebir nihai metni yazar. Gece raporu NET PROFIT/zarar sayacı için kullanılır.
    /// </summary>
    public class JuiceCountUp : MonoBehaviour
    {
        private TMP_Text _text;
        private string _finalText = "";
        private float _elapsed;
        private float _duration = MiniGameJuiceMath.ReportCountDuration;
        private bool _playing;
        private bool _resolved;

        public string FinalText { get { return _finalText; } }
        public string ShownText { get { return _text != null ? _text.text : ""; } }
        public bool IsPlaying { get { return _playing; } }
        public bool HasResolved { get { return _resolved; } }

        private void Resolve()
        {
            if (_text != null) return;
            _text = GetComponent<TMP_Text>();
        }

        public void Play(string finalText, float duration = -1f, bool fromZero = true)
        {
            Resolve();
            _finalText = finalText ?? "";
            if (A11ySettings.ReduceMotion)
            {
                _playing = false;
                _resolved = true;
                if (_text != null) _text.text = _finalText;
                return;
            }
            _duration = duration > 0f ? duration : MiniGameJuiceMath.ReportCountDuration;
            _elapsed = 0f;
            _playing = true;
            _resolved = false;
            if (_text != null)
            {
                _text.text = fromZero
                    ? MiniGameJuiceMath.CountUpText(_finalText, 0f)
                    : _finalText;
            }
        }

        /// <summary>Animasyonu kesmeden nihai değeri yazar (test/ani kapanış güvencesi).</summary>
        public void SnapTo(string finalText)
        {
            Resolve();
            _finalText = finalText ?? "";
            _playing = false;
            _resolved = true;
            if (_text != null) _text.text = _finalText;
        }

        private void Update()
        {
            if (!_playing) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _duration));
            if (t >= 1f)
            {
                _playing = false;
                _resolved = true;
                if (_text != null) _text.text = _finalText;
                return;
            }
            if (_text != null) _text.text = MiniGameJuiceMath.CountUpText(_finalText, t);
        }
    }

    /// <summary>
    /// Basınca küçük pop (0.94) + hover büyümesi (1.03) — kapsül düğmelere dokunsal
    /// geri bildirim. Aynı butonda iki ayrı ölçek yazıcısı olmasın diye UiButtonHover
    /// devre dışı bırakılır (titreşimsiz tek kaynak).
    /// </summary>
    public class UiPressPop : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IPointerExitHandler, IPointerEnterHandler
    {
        private Vector3 _base = Vector3.one;
        private Button _button;
        private bool _captured;
        private bool _pressed;
        private bool _hovered;
        private float _current = 1f;
        private float _target = 1f;

        public bool IsPressed { get { return _pressed; } }

        private void Awake()
        {
            _button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            if (!_captured)
            {
                _base = transform.localScale;
                _captured = true;
            }
            _pressed = false;
            _hovered = false;
            _current = 1f;
            _target = 1f;
            transform.localScale = _base;
        }

        private void OnDisable()
        {
            _pressed = false;
            _hovered = false;
            _current = 1f;
            _target = 1f;
            if (_captured) transform.localScale = _base;
        }

        private bool Interactable()
        {
            return _button == null || _button.interactable;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _hovered = true;
            Recompute();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _hovered = false;
            _pressed = false;
            Recompute();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Interactable()) return;
            _pressed = true;
            Recompute();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _pressed = false;
            Recompute();
        }

        private void Recompute()
        {
            if (!Interactable() || A11ySettings.ReduceMotion)
            {
                _target = 1f;
                return;
            }
            _target = _pressed
                ? MiniGameJuiceMath.PressScale
                : (_hovered ? UiTheme.ButtonHoverScale : 1f);
        }

        private void Update()
        {
            if (Mathf.Abs(_current - _target) < 0.001f) return;
            float blend = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            _current = Mathf.Lerp(_current, _target, blend);
            if (Mathf.Abs(_current - _target) < 0.002f) _current = _target;
            transform.localScale = new Vector3(_base.x * _current, _base.y * _current, _base.z);
        }

        public static void Attach(Button button)
        {
            if (button == null) return;
            Theme.UiButtonHover hover = button.GetComponent<Theme.UiButtonHover>();
            if (hover != null) hover.enabled = false;
            if (button.GetComponent<UiPressPop>() == null) button.gameObject.AddComponent<UiPressPop>();
        }
    }

    /// <summary>Mini oyun/rapor juice kısayolları (tema renkleri + ortak yerleşimler).</summary>
    public static class MiniGameJuice
    {
        public static readonly Color GainGold = UiTheme.Amber300;
        public static readonly Color GainGreen = UiTheme.ModalSuccess;
        public static readonly Color LossRed = UiTheme.ModalDanger;
        public static readonly Color IconInk = UiTheme.Ink900;
        public static readonly Color Gold = UiTheme.Gold400;
        public static readonly Color GoldDeep = UiTheme.Gold500;
        public static readonly Color GoldBorder = UiTheme.GoldBorder;
        public static readonly Color Cream = UiTheme.Cream100;
        public static readonly Color OnFelt = UiTheme.Light100;

        /// <summary>Sonuç şeridi zemini (kısa renk şeridi): kazanç yeşil, kayıp kırmızı, nötr lacivert.</summary>
        public static Color ResultBandColor(string token)
        {
            switch (token)
            {
                case "gold": return new Color32(0x3A, 0x33, 0x1E, 0xFF);
                case "green": return new Color32(0x1E, 0x4A, 0x34, 0xFF);
                case "red": return new Color32(0x4A, 0x23, 0x20, 0xFF);
                default: return UiTheme.Navy900;
            }
        }

        /// <summary>Sonuç şeridi metin rengi (zemin üzerinde ≥4.5:1).</summary>
        public static Color ResultBandTextColor(string token)
        {
            switch (token)
            {
                case "gold": return UiTheme.Gold400;
                case "green": return UiTheme.ModalSuccess;
                case "red": return UiTheme.ModalDanger;
                default: return UiTheme.Light100;
            }
        }

        /// <summary>Kazanç vurgusu: altın alkali (krem-altın).</summary>
        public static Color WinAccentColor(int netProfit)
        {
            return netProfit > 0 ? GainGold : LossRed;
        }

        public static string WinLabelText(int netProfit)
        {
            return HudTextFormatter.FormatSignedCash(netProfit);
        }
    }
}
