using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI.Theme
{
    /// <summary>
    /// Ayarlar ekranının gerçek anahtar (switch) görünümü: 52×28 ray, yuvarlak
    /// topuz. Kapalıda lacivert ray + krem topuz, açıkta yeşil ray + altın
    /// topuz; topuz x konumu 0,12 sn'lik (unscaled) yumuşak geçişle kayar.
    ///
    /// Tek doğruluk kaynağı <see cref="Toggle.isOn"/>'dur: görsel her karede
    /// Toggle.isOn ile karşılaştırılır (tıklama, SetIsOnWithoutNotify ve
    /// programatik atama aynı yoldan gelir); ilk aktivasyonda (Awake/OnEnable)
    /// durum anında hedefe oturtulur, böylece panelin ilk karesi de doğrudur.
    /// </summary>
    public class UiToggleSwitch : MonoBehaviour
    {
        public const float TrackWidth = 52f;
        public const float TrackHeight = 28f;
        public const float KnobSize = 22f;
        public const float KnobPadding = 3f;
        /// <summary>Topuz/renk geçiş süresi (saniye, unscaled).</summary>
        public const float AnimationSeconds = 0.12f;

        public static readonly Color OffTrackColor = UiTheme.Navy700;
        public static readonly Color OnTrackColor = UiTheme.Green500;
        public static readonly Color OffKnobColor = UiTheme.Cream100;
        public static readonly Color OnKnobColor = UiTheme.Amber300;
        public static readonly Color TrackEdgeColor = UiTheme.WithAlpha(UiTheme.Cream100, 0.45f);
        public static readonly Color OnEdgeColor = UiTheme.WithAlpha(UiTheme.Gold400, 0.9f);

        // ------------------------------------------------------------------
        // Saf durum → görsel eşlemesi (test edilebilir; UnityEngine sahnesi
        // gerektirmez). Açık/kapalı için topuz x'i, ray/topuz/kenar rengi.
        // ------------------------------------------------------------------

        /// <summary>Topuzun ray içindeki merkez x'i: kapalı solda, açık sağda.</summary>
        public static float KnobX(bool isOn)
        {
            return isOn
                ? TrackWidth - KnobPadding - KnobSize * 0.5f
                : KnobPadding + KnobSize * 0.5f;
        }

        public static Color TrackColor(bool isOn)
        {
            return isOn ? OnTrackColor : OffTrackColor;
        }

        public static Color KnobColor(bool isOn)
        {
            return isOn ? OnKnobColor : OffKnobColor;
        }

        public static Color EdgeColor(bool isOn)
        {
            return isOn ? OnEdgeColor : TrackEdgeColor;
        }

        /// <summary>0..1 ilerlemeyi yumuşak (smoothstep) eğriye çevirir.</summary>
        public static float Ease(float progress)
        {
            float t = Mathf.Clamp01(progress);
            return t * t * (3f - 2f * t);
        }

        public bool IsOn
        {
            get { return _toggle != null && _toggle.isOn; }
        }

        /// <summary>Şu an çizilen topuz x'i (animasyon sırasında ara değer).</summary>
        public float CurrentKnobX
        {
            get { return _state.KnobX; }
        }

        public bool IsAnimating
        {
            get { return _state.Animating; }
        }

        private Toggle _toggle;
        private Image _track;
        private RectTransform _knob;
        private Image _knobImage;
        private Outline _edge;
        private bool _bound;
        private readonly UiToggleSwitchState _state = new UiToggleSwitchState();

        private void Awake()
        {
            Bind();
            ApplyState(_toggle == null || _toggle.isOn, true);
        }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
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
        }

        private void OnEnable()
        {
            if (!_bound) Bind();
            // Panel her açılışta SetIsOnWithoutNotify ile senkronlanmış olabilir;
            // ilk karede görsel doğrudan Toggle.isOn'dan oturtulur.
            ApplyState(_toggle != null && _toggle.isOn, true);
        }

        private void OnDisable()
        {
            // Kapanırken animasyonu hedefe tamamla; sonraki açılış temiz başlar.
            _state.ApplyState(_state.IsOn, true);
            PushVisual();
        }

        private void OnDestroy()
        {
            if (_toggle != null) _toggle.onValueChanged.RemoveListener(OnToggleValueChanged);
        }

        private void OnToggleValueChanged(bool isOn)
        {
            _state.ApplyState(isOn, false);
            PushVisual();
        }

        /// <summary>Durumu görsele uygular; instant=true ise animasyon atlanır.</summary>
        public void ApplyState(bool isOn, bool instant)
        {
            _state.ApplyState(isOn, instant);
            PushVisual();
        }

        private void Update()
        {
            if (_toggle == null) return;
            // Tek doğruluk kaynağı: Toggle.isOn. SetIsOnWithoutNotify olay
            // yaymadığı için her karede karşılaştırılır.
            bool isOn = _toggle.isOn;
            if (!_state.Initialized || isOn != _state.IsOn)
            {
                _state.ApplyState(isOn, false);
            }
            _state.Advance(Time.unscaledDeltaTime);
            PushVisual();
        }

        private void PushVisual()
        {
            if (_knob != null)
            {
                _knob.anchoredPosition = new Vector2(_state.KnobX, _knob.anchoredPosition.y);
            }
            if (_track != null) _track.color = _state.TrackColor;
            if (_knobImage != null) _knobImage.color = _state.KnobColor;
            if (_edge != null)
            {
                _edge.effectColor = _state.EdgeColor;
                _edge.effectDistance = new Vector2(1.5f, -1.5f);
            }
        }
    }

    /// <summary>
    /// Anahtar görselinin saf durum makinesi: hedef durum (Toggle.isOn),
    /// 0,12 sn'lik geçiş ve hedefe kesin oturma. MonoBehaviour sürümü bunu
    /// her karede sürer; testler sınıfı doğrudan (tıklama, SetIsOnWithoutNotify
    /// ve ilk açılış yollarıyla) çalıştırabilir.
    /// </summary>
    public class UiToggleSwitchState
    {
        public bool Initialized { get; private set; }
        public bool IsOn { get; private set; }
        public bool Animating { get; private set; }
        public float ElapsedSeconds { get; private set; }

        public float KnobFromX { get; private set; }
        public float KnobTargetX { get; private set; }
        public Color TrackFromColor { get; private set; }
        public Color TrackTargetColor { get; private set; }
        public Color KnobFromColor { get; private set; }
        public Color KnobTargetColor { get; private set; }
        public Color EdgeFromColor { get; private set; }
        public Color EdgeTargetColor { get; private set; }

        public float Progress
        {
            get
            {
                if (UiToggleSwitch.AnimationSeconds <= 0f) return 1f;
                return Mathf.Clamp01(ElapsedSeconds / UiToggleSwitch.AnimationSeconds);
            }
        }

        public float KnobX
        {
            get
            {
                return Animating
                    ? Mathf.Lerp(KnobFromX, KnobTargetX, UiToggleSwitch.Ease(Progress))
                    : KnobTargetX;
            }
        }

        public Color TrackColor
        {
            get
            {
                return Animating
                    ? Color.Lerp(TrackFromColor, TrackTargetColor, UiToggleSwitch.Ease(Progress))
                    : TrackTargetColor;
            }
        }

        public Color KnobColor
        {
            get
            {
                return Animating
                    ? Color.Lerp(KnobFromColor, KnobTargetColor, UiToggleSwitch.Ease(Progress))
                    : KnobTargetColor;
            }
        }

        public Color EdgeColor
        {
            get
            {
                return Animating
                    ? Color.Lerp(EdgeFromColor, EdgeTargetColor, UiToggleSwitch.Ease(Progress))
                    : EdgeTargetColor;
            }
        }

        /// <summary>
        /// Hedef durumu uygular. instant=true veya ilk çağrıda animasyonsuz
        /// hedefe oturur; aksi halde mevcut çizilen değerlerden 0,12 sn'lik
        /// geçiş başlatır. Aynı hedefe ikinci çağrı animasyonu bozmaz.
        /// </summary>
        public void ApplyState(bool isOn, bool instant)
        {
            if (instant || !Initialized)
            {
                Initialized = true;
                IsOn = isOn;
                Animating = false;
                ElapsedSeconds = UiToggleSwitch.AnimationSeconds;
                KnobFromX = KnobTargetX = UiToggleSwitch.KnobX(isOn);
                TrackFromColor = TrackTargetColor = UiToggleSwitch.TrackColor(isOn);
                KnobFromColor = KnobTargetColor = UiToggleSwitch.KnobColor(isOn);
                EdgeFromColor = EdgeTargetColor = UiToggleSwitch.EdgeColor(isOn);
                return;
            }
            if (isOn == IsOn) return;

            float currentX = KnobX;
            Color currentTrack = TrackColor;
            Color currentKnob = KnobColor;
            Color currentEdge = EdgeColor;

            IsOn = isOn;
            KnobFromX = currentX;
            KnobTargetX = UiToggleSwitch.KnobX(isOn);
            TrackFromColor = currentTrack;
            TrackTargetColor = UiToggleSwitch.TrackColor(isOn);
            KnobFromColor = currentKnob;
            KnobTargetColor = UiToggleSwitch.KnobColor(isOn);
            EdgeFromColor = currentEdge;
            EdgeTargetColor = UiToggleSwitch.EdgeColor(isOn);
            ElapsedSeconds = 0f;
            Animating = true;
        }

        /// <summary>Unscaled delta ile ilerletir; süre dolunca tam hedefe oturur.</summary>
        public void Advance(float unscaledDeltaSeconds)
        {
            if (!Animating) return;
            if (unscaledDeltaSeconds > 0f) ElapsedSeconds += unscaledDeltaSeconds;
            if (ElapsedSeconds >= UiToggleSwitch.AnimationSeconds)
            {
                ElapsedSeconds = UiToggleSwitch.AnimationSeconds;
                Animating = false;
                KnobFromX = KnobTargetX;
                TrackFromColor = TrackTargetColor;
                KnobFromColor = KnobTargetColor;
                EdgeFromColor = EdgeTargetColor;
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
