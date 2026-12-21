using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Metin içindeki ilk sayıyı (para $1,250 / yüzde 15% / yıldız 4.8) bulup
    /// aynı önek-sön ek ve ondalık düzeniyle yeniden biçimlendiren saf yardımcılar.
    /// HUD Cash metni gibi serbest biçimli TMP metinlerinde sayaç popu için kullanılır.
    /// </summary>
    public static class NumericPopMath
    {
        public const float DefaultDuration = 0.25f;

        public struct ParsedText
        {
            public bool HasNumber;
            public double Value;
            public string Prefix;
            public string Suffix;
            public int Decimals;
            public bool GroupThousands;
            public bool SignBeforePrefix;
        }

        public static bool TryParse(string text, out ParsedText parsed)
        {
            parsed = new ParsedText { Prefix = "", Suffix = text ?? "" };
            if (string.IsNullOrEmpty(text)) return false;
            int start = -1;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c >= '0' && c <= '9') { start = i; break; }
                if (c == '-' && i + 1 < text.Length && text[i + 1] >= '0' && text[i + 1] <= '9') { start = i; break; }
            }
            if (start < 0) return false;
            int end = start;
            bool group = false;
            int decimals = 0;
            bool seenDot = false;
            if (text[start] == '-') end++;
            while (end < text.Length)
            {
                char c = text[end];
                if (c >= '0' && c <= '9') { end++; continue; }
                if (c == ',' && !seenDot) { group = true; end++; continue; }
                if (c == '.' && !seenDot && end + 1 < text.Length && text[end + 1] >= '0' && text[end + 1] <= '9')
                {
                    seenDot = true;
                    end++;
                    continue;
                }
                break;
            }
            // Sondaki virgül/eksi sayıya dahil değil.
            while (end > start && (text[end - 1] == ',')) end--;
            string token = text.Substring(start, end - start);
            if (seenDot)
            {
                int dot = token.IndexOf('.');
                decimals = dot >= 0 ? token.Length - dot - 1 : 0;
            }
            double value;
            if (!double.TryParse(token.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return false;
            string prefix = text.Substring(0, start);
            string trimmedPrefix = prefix.TrimEnd();
            bool signBeforePrefix = trimmedPrefix.EndsWith("-$", StringComparison.Ordinal) && value >= 0.0;
            if (signBeforePrefix) value = -value;
            parsed.HasNumber = true;
            parsed.Value = value;
            parsed.Prefix = prefix;
            parsed.Suffix = text.Substring(end);
            parsed.Decimals = decimals;
            parsed.GroupThousands = group;
            parsed.SignBeforePrefix = signBeforePrefix;
            return true;
        }

        public static string Format(ParsedText parsed, double value)
        {
            if (!parsed.HasNumber) return (parsed.Prefix ?? "") + (parsed.Suffix ?? "");
            StringBuilder format = new StringBuilder(parsed.GroupThousands ? "#,##0" : "0");
            if (parsed.Decimals > 0)
            {
                format.Append('.');
                for (int i = 0; i < parsed.Decimals; i++) format.Append('0');
            }
            // -0.0 görünümünü engelle.
            if (Math.Abs(value) < 1e-9) value = 0.0;
            string prefix = parsed.Prefix ?? "";
            if (parsed.SignBeforePrefix)
            {
                // "-$50" düzeni: işaret önekin içinde kalır, sayı mutlak değer olarak yazılır.
                if (value < 0.0)
                {
                    value = -value;
                }
                else
                {
                    int minus = prefix.LastIndexOf('-');
                    if (minus >= 0) prefix = prefix.Remove(minus, 1);
                }
            }
            string number = value.ToString(format.ToString(), CultureInfo.InvariantCulture);
            return prefix + number + (parsed.Suffix ?? "");
        }

        /// <summary>0..1 ilerlemede from→to (ease-out cubic).</summary>
        public static double Interpolate(double from, double to, float progress01)
        {
            double p = progress01 <= 0f ? 0.0 : progress01 >= 1f ? 1.0 : progress01;
            double eased = 1.0 - (1.0 - p) * (1.0 - p) * (1.0 - p);
            return from + (to - from) * eased;
        }

        /// <summary>
        /// HE-49: nakit sayacının <paramref name="elapsed"/> anında gösterdiği tam sayı.
        /// 0'da from, duration'da tam to (eğri: HudTextFormatter.CashRollAt).
        /// Reduce Motion açıkken ilk karede to.
        /// </summary>
        public static int CountAt(int from, int to, float elapsed, float duration, bool reduceMotion)
        {
            if (reduceMotion || duration <= 0f) return to;
            return HudTextFormatter.CashRollAt(from, to, elapsed / duration);
        }

        /// <summary>
        /// HE-49: gelen hedef, süren sayımın hedefiyle aynı mı. Aynıysa sayım baştan
        /// başlatılmaz, kaldığı yerden sürer.
        /// </summary>
        public static bool IsSameCount(bool counting, int countingTo, int target)
        {
            return counting && countingTo == target;
        }
    }

    /// <summary>
    /// Metin değişimini izler (AD-20): eski sayıdan yeni sayıya 0.25 sn sayaç animasyonu
    /// yapar, değişim anında UiPopTween popu (1.0→1.15→1.0) ve CoinBurst altın parçacığı
    /// tetikler (artış yeşil/altın, azalış kırmızı). İlk okunan değer yalnız taban olur.
    /// Cash metnine SceneBuilder ekler; TMP_Text zorunludur.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class NumericPop : MonoBehaviour
    {
        [SerializeField] private TMP_Text targetText;
        [SerializeField] private float animateDuration = NumericPopMath.DefaultDuration;
        [SerializeField] private bool popOnChange = true;
        [SerializeField] private bool burstOnChange = true;

        private TMP_Text _text;
        private UiPopTween _pop;
        private CoinBurst _burst;
        private bool _hasLast;
        private string _lastRaw = "";
        private NumericPopMath.ParsedText _parsed;
        private bool _animating;
        private double _from;
        private double _to;
        private float _elapsed;
        private string _writtenText = "";
        private string _lastExternalSeen = "";

        public bool IsAnimating { get { return _animating; } }

        /// <summary>
        /// FIX-16: Devam eden sayaç animasyonunu kesmeden metni verilen kesin
        /// son değere sabitler (ör. gece raporu açıldığında HUD kasa değeri
        /// rapor Total Cash ile birebir aynı okunsun diye).
        /// </summary>
        public void SnapTo(string raw)
        {
            Resolve();
            if (string.IsNullOrEmpty(raw)) return;
            NumericPopMath.ParsedText parsed;
            if (NumericPopMath.TryParse(raw, out parsed))
            {
                _parsed = parsed;
                _from = parsed.Value;
                _to = parsed.Value;
            }
            _hasLast = true;
            _animating = false;
            _elapsed = 0f;
            _lastRaw = raw;
            _writtenText = raw;
            _lastExternalSeen = raw;
            if (_text != null) _text.SetText(raw);
        }

        private void Awake()
        {
            Resolve();
        }

        private void Resolve()
        {
            if (_text == null) _text = targetText != null ? targetText : GetComponent<TMP_Text>();
            if (_pop == null) _pop = GetComponent<UiPopTween>();
            if (_burst == null) _burst = GetComponent<CoinBurst>();
        }

        private void LateUpdate()
        {
            Resolve();
            if (_text == null) return;
            string raw = _text.text ?? "";

            if (!_hasLast)
            {
                Capture(raw);
                return;
            }

            if (_animating)
            {
                // Dışarıdan yeni bir değer gelirse animasyonu onunla baştan başlat.
                if (raw != _lastRaw && raw != _writtenText && raw != _lastExternalSeen)
                {
                    HandleExternalChange(raw);
                    return;
                }
                _elapsed += Time.unscaledDeltaTime;
                float progress = animateDuration <= 0f ? 1f : Mathf.Clamp01(_elapsed / animateDuration);
                double shown = NumericPopMath.Interpolate(_from, _to, progress);
                string formatted = NumericPopMath.Format(_parsed, shown);
                _text.SetText(formatted);
                _writtenText = formatted;
                _lastRaw = formatted;
                if (progress >= 1f)
                {
                    string finalText = NumericPopMath.Format(_parsed, _to);
                    _text.SetText(finalText);
                    _writtenText = finalText;
                    _lastRaw = finalText;
                    _animating = false;
                }
                return;
            }

            if (raw == _lastRaw) return;
            HandleExternalChange(raw);
        }

        private void Capture(string raw)
        {
            _lastRaw = raw;
            _writtenText = raw;
            _lastExternalSeen = raw;
            NumericPopMath.ParsedText parsed;
            if (NumericPopMath.TryParse(raw, out parsed))
            {
                _parsed = parsed;
                _hasLast = true;
            }
            else
            {
                _hasLast = true;
            }
        }

        private void HandleExternalChange(string raw)
        {
            NumericPopMath.ParsedText next;
            bool nextValid = NumericPopMath.TryParse(raw, out next);
            NumericPopMath.ParsedText previous = _parsed;
            bool previousValid = _hasLast && previous.HasNumber;
            _lastRaw = raw;
            _writtenText = raw;
            _lastExternalSeen = raw;

            double oldValue = previousValid ? previous.Value : 0.0;
            if (_animating)
            {
                float p = animateDuration <= 0f ? 1f : Mathf.Clamp01(_elapsed / animateDuration);
                oldValue = NumericPopMath.Interpolate(_from, _to, p);
            }

            if (nextValid)
            {
                _parsed = next;
                _hasLast = true;
                double delta = next.Value - oldValue;
                bool significant = Math.Abs(delta) > 0.0001;
                if (significant && animateDuration > 0f && !A11ySettings.ReduceMotion)
                {
                    _from = oldValue;
                    _to = next.Value;
                    _elapsed = 0f;
                    _animating = true;
                }
                // A11Y18-07: Reduce Motion acikken sayac anlik yazilir, pop/patlama yok.
                if (significant && !A11ySettings.ReduceMotion)
                {
                    if (popOnChange && _pop != null) _pop.PlayPulse();
                    if (burstOnChange && _burst != null) _burst.Burst(delta > 0.0, delta > 0.0 ? CoinBurstMath.DefaultCount : 10);
                }
            }
            else
            {
                _parsed = next;
                _hasLast = true;
                _animating = false;
                if (popOnChange && _pop != null && !A11ySettings.ReduceMotion) _pop.PlayPulse();
            }
        }
    }
}
