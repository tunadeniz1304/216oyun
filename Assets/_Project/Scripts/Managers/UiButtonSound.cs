using System.Reflection;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.Managers
{
    /// <summary>
    /// Ortak buton geri bildirimi (HE-52 / M11a): tüm prefab butonlarında basma efekti
    /// (UiJuice.ButtonPress) ve tık sesi (AudioManager.Click); hover'da ayrıca seçim sesi.
    /// Basmada gerçekten ölçek oynatan mevcut bileşen varsa (UiButtonHover, pressScale &lt; 1
    /// olan UiCardLift, UiPressPop) UiJuice çağrılmaz. Pasif butonlar ses/efekt üretmez;
    /// klavye Enter da basar. Tık sesi sonraki LateUpdate'te tekilleştirilir: aynı karede
    /// AudioManager'dan başka bir SFX (panellerin mevcut AudioManager.Click çağrısı dahil)
    /// çaldıysa ikinci kez çağrılmaz.
    /// </summary>
    public class UiButtonSound : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, ISubmitHandler
    {
        [SerializeField] private float cooldownSeconds = 0.05f;

        private const float ClickCooldownSeconds = 0.05f;
        private const float PitchEpsilon = 0.0001f;
        private const float PressScaleMotionThreshold = 0.999f;

        // UiCardLift (kapsam dışı) basma ölçeğini public vermez; salt okunur yansıma.
        private static readonly FieldInfo CardLiftPressScaleField = typeof(UiCardLift).GetField(
            "_pressScale", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo CardLiftLiftEnabledField = typeof(UiCardLift).GetField(
            "_liftEnabled", BindingFlags.Instance | BindingFlags.NonPublic);

        private static float _lastPlayedTime = -10f;
        private static float _lastClickSoundTime = -10f;
        private static int _pendingClickFrame = -1;
        private static UiButtonSound _pendingClickOwner;
        private static int _snapshotFrame = -1;
        private static AudioManager _monitorOwner;
        private static AudioSource[] _monitorSources;
        private static float[] _baselinePitches;
        private static bool[] _baselinePlaying;
        private static bool _hasBaseline;

        private Button _button;
        private Selectable _selectable;
        private float _keyboardPressResumeAt = -1f;
        private bool _suppressHover;
        private bool _suppressLift;

        // Domain Reload kapalıyken statik alanlar Play oturumları arasında taşınır;
        // yeni oturumda unscaledTime sıfırlanır, eski değer hover/tık sesini bastırırdı.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _lastPlayedTime = -10f;
            _lastClickSoundTime = -10f;
            _pendingClickFrame = -1;
            _pendingClickOwner = null;
            _snapshotFrame = -1;
            _monitorOwner = null;
            _monitorSources = null;
            _baselinePitches = null;
            _baselinePlaying = null;
            _hasBaseline = false;
        }

        private void Awake()
        {
            _selectable = GetComponent<Selectable>();
        }

        private void OnEnable()
        {
            _button = GetComponent<Button>();
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnButtonClicked);
                _button.onClick.AddListener(OnButtonClicked);
            }
            // R1-01: taban yalnız hiç yoksa alınır. Aynı karede açılan panelin butonları
            // az önce çalmış panel tık sesini tabana yazıp gizleyemez.
            if (ShouldCaptureBaselineOnEnable(_hasBaseline)) CaptureAudioBaselineNow();
        }

        private void OnDisable()
        {
            if (_button != null) _button.onClick.RemoveListener(OnButtonClicked);
            RestoreSuppressedPressComponents();
            // R1-03b: tık son etkin butonu kapattıysa bekleyen ses kaybolmasın.
            if (_pendingClickOwner == this) ResolvePendingClick();
        }

        private void Start()
        {
            if (ShouldCaptureBaselineOnEnable(_hasBaseline)) CaptureAudioBaselineNow();
        }

        private void LateUpdate()
        {
            RestoreKeyboardPressIfDue();
            ResolvePendingClick();
            CaptureAudioBaselineIfNeeded();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (AudioManager.Instance == null) return;
            if (!IsInteractable()) return;
            if (Time.unscaledTime - _lastPlayedTime < cooldownSeconds) return;
            _lastPlayedTime = Time.unscaledTime;
            bool absorb = ShouldAbsorbHoverSelect(_hasBaseline, _hasBaseline && AnyAudioPlayedSinceBaseline());
            AudioManager.Instance.PlaySelect();
            // Kendi hover sesimiz tık tekilleştirmesinde "başka ses" sayılmasın; ama aynı
            // karede panel tık sesi çaldıysa taban yenilenip o ses yutulmasın (R1-01).
            if (absorb) CaptureAudioBaselineNow();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            if (!IsInteractable()) return;
            PlayPressEffect(false);
        }

        public void OnSubmit(BaseEventData eventData)
        {
            if (!isActiveAndEnabled || !IsInteractable()) return;
            PlayPressEffect(true);
        }

        private void OnButtonClicked()
        {
            // R1-03a: Button pasifken onClick üretmez; burada interactable sorma.
            if (AudioManager.Instance == null) return;
            if (Time.unscaledTime - _lastClickSoundTime < ClickCooldownSeconds) return;
            _pendingClickFrame = Time.frameCount;
            _pendingClickOwner = this;
        }

        private void PlayPressEffect(bool fromKeyboard)
        {
            if (!isActiveAndEnabled) return; // R1-04: geç gelen Submit kapalı panelde tween açmasın.
            UiButtonHover hover = GetComponent<UiButtonHover>();
            UiCardLift lift = GetComponent<UiCardLift>();
            UiPressPop pressPop = GetComponent<UiPressPop>();
            if (!fromKeyboard)
            {
                bool hoverPress = hover != null && hover.enabled;
                bool liftPress = CardLiftAnimatesPress(lift);
                bool pressPopPress = pressPop != null && pressPop.enabled;
                if (!ShouldRunJuicePress(hoverPress, liftPress, pressPopPress)) return;
                UiJuice.ButtonPress(transform);
                return;
            }
            // Klavye Enter/Space: basmada ölçek oynatan eski bileşenler kısa süre susturulup
            // aynı UiJuice basması oynatılır (gösterdikleri ölçeği ezmesinler).
            if (hover != null && hover.enabled)
            {
                hover.enabled = false;
                _suppressHover = true;
            }
            if (CardLiftAnimatesPress(lift))
            {
                lift.enabled = false;
                _suppressLift = true;
            }
            _keyboardPressResumeAt = Time.unscaledTime
                + UiJuice.ButtonPressDuration + UiJuice.ButtonReleaseDuration;
            UiJuice.ButtonPress(transform);
        }

        private void RestoreKeyboardPressIfDue()
        {
            if (_keyboardPressResumeAt < 0f) return;
            if (Time.unscaledTime < _keyboardPressResumeAt) return;
            RestoreSuppressedPressComponents();
        }

        private void RestoreSuppressedPressComponents()
        {
            if (_suppressHover)
            {
                UiButtonHover hover = GetComponent<UiButtonHover>();
                if (hover != null) hover.enabled = true;
                _suppressHover = false;
            }
            if (_suppressLift)
            {
                UiCardLift lift = GetComponent<UiCardLift>();
                if (lift != null) lift.enabled = true;
                _suppressLift = false;
            }
            _keyboardPressResumeAt = -1f;
        }

        private bool IsInteractable()
        {
            if (_selectable == null) _selectable = GetComponent<Selectable>();
            // R1-05: Selectable.IsInteractable() CanvasGroup.interactable'ı da kapsar.
            return _selectable == null || _selectable.IsInteractable();
        }

        /// <summary>R1-02: UiCardLift basmada gerçekten ölçek oynatıyor mu (pressScale &lt; 0.999, kilitli değil)?</summary>
        public static bool CardLiftAnimatesPress(UiCardLift lift)
        {
            if (lift == null || !lift.enabled) return false;
            if (CardLiftPressScaleField == null || CardLiftPressScaleField.FieldType != typeof(float)) return true; // bilinmiyorsa çakışmayı önle
            float pressScale = (float)CardLiftPressScaleField.GetValue(lift);
            if (pressScale >= PressScaleMotionThreshold) return false;
            if (CardLiftLiftEnabledField != null && CardLiftLiftEnabledField.FieldType == typeof(bool)
                && !(bool)CardLiftLiftEnabledField.GetValue(lift)) return false;
            return true;
        }

        /// <summary>R1-02: basmada ölçek oynatan bileşen yoksa UiJuice.ButtonPress çalışsın.</summary>
        public static bool ShouldRunJuicePress(bool hoverAnimatesPress, bool liftAnimatesPress, bool pressPopAnimatesPress)
        {
            return !hoverAnimatesPress && !liftAnimatesPress && !pressPopAnimatesPress;
        }

        /// <summary>R1-01: taban yalnız hiç yoksa alınır; aynı karede panel açılışı tabanı yenilemez.</summary>
        public static bool ShouldCaptureBaselineOnEnable(bool hasBaseline)
        {
            return !hasBaseline;
        }

        /// <summary>R1-01: aynı karede başka ses çalmadıysa kendi tık sesimiz çalınır.</summary>
        public static bool ShouldPlayOwnClick(bool hasBaseline, bool anyAudioPlayedSinceBaseline)
        {
            return hasBaseline && !anyAudioPlayedSinceBaseline;
        }

        /// <summary>R1-01: hover seçim sesi tabanı yalnız o ana dek başka ses çalmadıysa emer.</summary>
        public static bool ShouldAbsorbHoverSelect(bool hasBaseline, bool anyAudioPlayedSinceBaseline)
        {
            return !hasBaseline || !anyAudioPlayedSinceBaseline;
        }

        // Panelin kendi AudioManager.Click çağrısı Button.onClick dinleyicilerinde bizden
        // önce/sonra çalışabilir; bu yüzden kararı kare sonunda (LateUpdate) veririz.
        private static void ResolvePendingClick()
        {
            if (_pendingClickFrame != Time.frameCount) return;
            _pendingClickFrame = -1;
            _pendingClickOwner = null;
            if (AudioManager.Instance == null) return;
            if (Time.unscaledTime - _lastClickSoundTime < ClickCooldownSeconds) return;
            bool alreadyPlayed = _hasBaseline && AnyAudioPlayedSinceBaseline();
            _lastClickSoundTime = Time.unscaledTime;
            if (ShouldPlayOwnClick(_hasBaseline, alreadyPlayed)) AudioManager.Click();
        }

        // AudioManager.Click çağrıları panellerde doğrudan yapıldığı için (kapsam dışı,
        // silinmedi) aynı karede başka SFX çalıp çalmadığını AudioManager'ın tek-atımlık
        // havuz kaynaklarının pitch/isPlaying değişiminden gözleriz (PlayClip pitch yazar).
        private static bool EnsureMonitorSources()
        {
            AudioManager owner = AudioManager.Instance;
            if (owner == null)
            {
                _monitorOwner = null;
                _monitorSources = null;
                _baselinePitches = null;
                _baselinePlaying = null;
                _hasBaseline = false;
                return false;
            }
            if (!ReferenceEquals(owner, _monitorOwner) || _monitorSources == null || _monitorSources.Length == 0)
            {
                _monitorOwner = owner;
                AudioSource[] all = owner.GetComponents<AudioSource>();
                int count = 0;
                for (int i = 0; i < all.Length; i++)
                {
                    // Ambience kaynağı loop'tur; tık kaynakları tek atımlık loop'suz havuzdur.
                    if (all[i] != null && !all[i].loop) count++;
                }
                _monitorSources = new AudioSource[count];
                int index = 0;
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && !all[i].loop) _monitorSources[index++] = all[i];
                }
                _baselinePitches = new float[count];
                _baselinePlaying = new bool[count];
                _hasBaseline = false;
            }
            return _monitorSources.Length > 0;
        }

        private static bool AnyAudioPlayedSinceBaseline()
        {
            if (!EnsureMonitorSources()) return false;
            if (!_hasBaseline) return false;
            for (int i = 0; i < _monitorSources.Length; i++)
            {
                AudioSource source = _monitorSources[i];
                if (source == null) return false;
                if (Mathf.Abs(source.pitch - _baselinePitches[i]) > PitchEpsilon) return true;
                if (source.isPlaying && !_baselinePlaying[i]) return true;
            }
            return false;
        }

        private static void CaptureAudioBaselineNow()
        {
            if (!EnsureMonitorSources())
            {
                _hasBaseline = false;
                return;
            }
            for (int i = 0; i < _monitorSources.Length; i++)
            {
                AudioSource source = _monitorSources[i];
                if (source == null)
                {
                    _hasBaseline = false;
                    return;
                }
                _baselinePitches[i] = source.pitch;
                _baselinePlaying[i] = source.isPlaying;
            }
            _hasBaseline = true;
        }

        private static void CaptureAudioBaselineIfNeeded()
        {
            if (_snapshotFrame == Time.frameCount) return;
            _snapshotFrame = Time.frameCount;
            CaptureAudioBaselineNow();
        }
    }
}
