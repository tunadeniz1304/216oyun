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
}
