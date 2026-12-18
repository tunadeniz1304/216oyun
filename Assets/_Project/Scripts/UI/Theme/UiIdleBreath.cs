using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI.Theme
{
    /// <summary>
    /// Karakter önizlemesinde hafif "nefes" animasyonu: kök ölçeğini çok az
    /// (varsayılan ±%1,2) dikey olarak büyütüp küçültür. Pivot ayak hizasında
    /// olduğundan karakter podyumdan kopmaz; unscaled zaman kullanır.
    /// </summary>
    public class UiIdleBreath : MonoBehaviour
    {
        public const float DefaultAmplitude = 0.012f;
        public const float DefaultPeriodSeconds = 3.4f;

        [SerializeField] private float amplitude = DefaultAmplitude;
        [SerializeField] private float periodSeconds = DefaultPeriodSeconds;

        private Vector3 _baseScale = Vector3.one;
        private float _phase;

        private void Awake()
        {
            _baseScale = transform.localScale;
        }

        private void OnEnable()
        {
            _phase = 0f;
        }

        private void Update()
        {
            if (A11ySettings.ReduceMotion)
            {
                if (transform.localScale != _baseScale) transform.localScale = _baseScale;
                return;
            }
            float amplitudeValue = Mathf.Clamp(amplitude, 0f, 0.05f);
            float period = Mathf.Max(0.5f, periodSeconds);
            _phase += Time.unscaledDeltaTime;
            if (_phase > period) _phase -= period;
            float wave = Mathf.Sin(_phase / period * Mathf.PI * 2f);
            float x = _baseScale.x * (1f - amplitudeValue * 0.45f * wave);
            float y = _baseScale.y * (1f + amplitudeValue * wave);
            transform.localScale = new Vector3(x, y, _baseScale.z);
        }
    }
}
