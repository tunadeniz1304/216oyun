using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI.Theme
{
    /// <summary>
    /// Ayarlar ekranının gerçek anahtar (switch) görünümü: 52×28 ray, yuvarlak
    /// topuz. Kapalıda lacivert ray + krem topuz, açıkta yeşil ray + altın
    /// topuz; topuz x konumu yumuşak lerp ile kayar. Durum Toggle'dan gelir,
    /// tıklama/klavye davranışı standart uGUI Toggle'ındadır.
    /// </summary>
    public class UiToggleSwitch : MonoBehaviour
    {
        public const float TrackWidth = 52f;
        public const float TrackHeight = 28f;
        public const float KnobSize = 22f;
        public const float KnobPadding = 3f;

        public static readonly Color OffTrackColor = UiTheme.Navy700;
        public static readonly Color OnTrackColor = UiTheme.Green500;
        public static readonly Color OffKnobColor = UiTheme.Cream100;
        public static readonly Color OnKnobColor = UiTheme.Amber300;
        public static readonly Color TrackEdgeColor = UiTheme.WithAlpha(UiTheme.Cream100, 0.45f);

        private Toggle _toggle;
        private Image _track;
        private RectTransform _knob;
        private Image _knobImage;
        private Outline _edge;
        private float _knobTargetX;
        private Color _trackTargetColor;
        private Color _knobTargetColor;
        private bool _lastIsOn;

        public bool IsOn
        {
            get { return _toggle != null && _toggle.isOn; }
        }

        private void Awake()
        {
            _toggle = GetComponent<Toggle>();
            _track = GetComponent<Image>();
            Transform knob = transform.Find("Knob");
            _knob = knob as RectTransform;
            _knobImage = knob != null ? knob.GetComponent<Image>() : null;
            _edge = GetComponent<Outline>();
            if (_toggle != null)
            {
                _toggle.onValueChanged.AddListener(OnToggleValueChanged);
            }
            Apply(_toggle == null || _toggle.isOn, true);
        }

        private void OnDestroy()
        {
            if (_toggle != null) _toggle.onValueChanged.RemoveListener(OnToggleValueChanged);
        }

        private void OnDisable()
        {
            Apply(_toggle != null && _toggle.isOn, true);
        }

        private void OnToggleValueChanged(bool isOn)
        {
            Apply(isOn, false);
        }

        /// <summary>Durumu görsele uygular; instant=true ise lerp atlanır.</summary>
        public void Apply(bool isOn, bool instant)
        {
            _lastIsOn = isOn;
            _knobTargetX = isOn ? TrackWidth - KnobPadding - KnobSize * 0.5f : KnobPadding + KnobSize * 0.5f;
            _trackTargetColor = isOn ? OnTrackColor : OffTrackColor;
            _knobTargetColor = isOn ? OnKnobColor : OffKnobColor;
            if (_track != null) _track.color = _trackTargetColor;
            if (_knobImage != null) _knobImage.color = _knobTargetColor;
            if (_edge != null)
            {
                _edge.effectColor = isOn ? UiTheme.WithAlpha(UiTheme.Gold400, 0.9f) : TrackEdgeColor;
                _edge.effectDistance = new Vector2(1.5f, -1.5f);
            }
            if (instant && _knob != null)
            {
                _knob.anchoredPosition = new Vector2(_knobTargetX, _knob.anchoredPosition.y);
            }
        }

        private void Update()
        {
            // SetIsOnWithoutNotify (ayarlar paneli senkronu) olay yaymaz; durum
            // disaridan degistiginde gorsel de takip etsin.
            if (_toggle != null && _toggle.isOn != _lastIsOn)
            {
                Apply(_toggle.isOn, false);
            }
            if (_knob != null)
            {
                float x = _knob.anchoredPosition.x;
                if (!Mathf.Approximately(x, _knobTargetX))
                {
                    float blend = 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime);
                    _knob.anchoredPosition = new Vector2(Mathf.Lerp(x, _knobTargetX, blend),
                        _knob.anchoredPosition.y);
                }
            }
            if (_track != null && _track.color != _trackTargetColor)
            {
                _track.color = Color.Lerp(_track.color, _trackTargetColor, 0.35f);
            }
            if (_knobImage != null && _knobImage.color != _knobTargetColor)
            {
                _knobImage.color = Color.Lerp(_knobImage.color, _knobTargetColor, 0.35f);
            }
        }
    }

    /// <summary>
    /// Hover'da altın çerçeve (referans buton dili): Outline bileşenini
    /// altın + 2 px'e çeker, çıkışta önceki değere döndürür. Ölçek büyütmesi
    /// UiButtonHover'ındır; bu bileşen yalnız çerçeveyi yönetir.
    /// </summary>
    public class UiGoldOutlineHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public static readonly Color HoverColor = UiTheme.Gold400;

        private Outline _outline;
        private Selectable _selectable;
        private Color _restColor;
        private Vector2 _restDistance;
        private bool _captured;
        private bool _hover;

        private void Awake()
        {
            _outline = GetComponent<Outline>();
            if (_outline == null)
            {
                // Kendi ekledigimiz cerceve varsayilan siyah outline'i acmasin:
                // baslangicta seffaf, hover'da altin.
                _outline = gameObject.AddComponent<Outline>();
                _outline.effectColor = new Color(0f, 0f, 0f, 0f);
                _outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
            CaptureRest();
            _outline.enabled = _restColor.a > 0.01f;
            _selectable = GetComponent<Selectable>();
        }

        private void CaptureRest()
        {
            if (_captured || _outline == null) return;
            _restColor = _outline.effectColor;
            _restDistance = _outline.effectDistance;
            _captured = true;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (_outline == null) return;
            if (_selectable != null && !_selectable.interactable) return;
            CaptureRest();
            _hover = true;
            _outline.enabled = true;
            _outline.effectColor = HoverColor;
            _outline.effectDistance = new Vector2(2.5f, -2.5f);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (_outline == null) return;
            _hover = false;
            _outline.effectColor = _restColor;
            _outline.effectDistance = _restDistance;
            _outline.enabled = _restColor.a > 0.01f;
        }

        private void OnDisable()
        {
            if (_outline == null || !_hover) return;
            _hover = false;
            _outline.effectColor = _restColor;
            _outline.effectDistance = _restDistance;
            _outline.enabled = _restColor.a > 0.01f;
        }
    }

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
