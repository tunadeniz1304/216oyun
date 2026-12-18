using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Kara Necmi ogretici overlay'i (UX-D, H-15). Kendi Canvas'ini kurar
    /// (en ust siralama) ve hicbir panele bagimli degildir: ilerleme
    /// GameSession ve NightFlow/NightController olaylarindan ve GameState
    /// anlik goruntulerinden (EvaluateState) beslenir. Durum GameState
    /// bayraklarina yazilir; "Skip tutorial" ve ayarlardaki kapatma
    /// (PlayerPrefs + bayrak) ogreticiyi kaldirir.
    /// </summary>
    public class TutorialController : MonoBehaviour
    {
        public const string DisabledPlayerPrefKey = "houseedge_tutorial_disabled";
        // UI Canvas'i (VenueSorting.UiCanvasOrder = 1000) ustunde: balon tum panellerin onunde.
        public const int OverlaySortingOrder = VenueSorting.UiCanvasOrder + 100;

        // FIX-7/FIX-11 (r10): mekân bağlamı ipucu metinleri — mekân planında/gecesinde
        // sokak/harita adımları yerine kısa, bağlamsal tek satırlık yönlendirmeler.
        // Boş metin asla gösterilmez; metin yoksa kart tamamen gizlenir.
        public const string VenuePlaceTableBody = "Place your first table from the Plan catalog, then assign a dealer.";
        public const string VenueAssignDealerBody = "Assign a dealer to your open table so guests can sit and play.";
        public const string VenuePlanHintBody = "Your tables are ready. Press OPEN NIGHT in the Plan panel.";
        public const string VenueOpenHintBody = "Night is running. Watch the tables — tap a guest or event when it appears.";
        public const string VenueSetupHintBody = "Place your first table from the Plan catalog, then assign a dealer.";
        public const string VenueGenericHintBody = "Tap a table to play, or open the Plan panel to check the night.";

        // HCI18-09: sokak sahnesindeki krem ipucu kapsülünün tek metin kaynağı.
        // Tutorial açıkken (veya tamamlanmışken) bu statik kapsül gizlenir; yalnız
        // Ayarlar'da "Kara Necmi tips" kapatıldığında yedek ipucu olarak görünür.
        public const string StreetHintPillText = "Pick a corner to play.";
        // A11Y18-05: yardımcı tutorial satırı krem üzerinde ≥4.5:1 (ölçülen Ink600
        // ince glifte 3.4–4.0'a düşüyordu; bu koyu ton ~8:1).
        public static readonly Color TutorialHintColor = UiTheme.Hex("3B495A");

        // A11Y18-03/06: ipucu satırı Truncate yerine sarma + 18→16 px auto-size;
        // kompakt kart düğmeleri 44 px; varsayılan kart düğmeleri 48/44 px.
        public const float HintFontSize = 18f;
        public const float HintFontSizeMin = 16f;
        public const float HintRectTop = 12f;
        public const float HintRectWidth = 500f;
        public const float HintRectHeight = 60f;
        public const float NextButtonWidth = 164f;
        public const float NextButtonHeight = 48f;
        public const float SkipButtonWidth = 164f;
        public const float SkipButtonHeight = 44f;
        public const float CompactButtonWidth = 152f;
        public const float CompactButtonHeight = 44f;

        public static bool ShouldShowStreetHintPill(bool streetScene, bool disabledInSettings, bool bubbleVisible)
        {
            return streetScene && disabledInSettings && !bubbleVisible;
        }

        // FIX-17 (BUG-R10-07 kök nedeni): TMP'de maxVisibleLines = 0 "hiç satır
        // görünmez" demektir (karakter köşeleri sıfıra çekilir, gövde tamamen
        // kaybolur). Gövde metni için büyük bir üst sınır kullanılır.
        public const int BodyMaxVisibleLines = 99999;

        public static bool IsOutOfContextVenueStep(string stepId)
        {
            switch (stepId)
            {
                case "welcome":
                case "pick_spot":
                case "place_bet":
                case "cheat_space":
                case "end_night":
                case "chase_500":
                case "open_map":
                case "get_venue":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// FIX-11: mekân plan/gece bağlamına göre kısa gövde metnini çözer. Durum
        /// (masa var mı, krupiye atandı mı) yoksa faz varsayılanına düşer; sonuç
        /// her zaman boş olmayan kısa bir cümledir (kart 94 px, tek satır).
        /// </summary>
        public static string ResolveVenueHintBody(string stepId, NightPhase phase,
            bool hasPlacedTable, bool hasTableWithDealer, string stepText = null)
        {
            if (phase == NightPhase.Open || phase == NightPhase.DecisionEvent)
                return VenueOpenHintBody;
            if (phase == NightPhase.Report)
            {
                // Rapor modalı arkasında kart zaten gizlenir; metin yine boş kalmaz.
                return string.IsNullOrEmpty(stepText) ? VenuePlanHintBody : stepText;
            }
            // Plan / Build fazı
            if (stepId == "open_night")
                return hasPlacedTable ? VenuePlanHintBody : VenuePlaceTableBody;
            if (!hasPlacedTable) return VenuePlaceTableBody;
            if (!hasTableWithDealer) return VenueAssignDealerBody;
            return VenuePlanHintBody;
        }

        /// <summary>
        /// Sahne + adım + fazdan görünen ipucu metnini çözer. Mekân sahnesinde
        /// adım metni bağlamsal kısa metne çevrilir ve kart kompakt düzene geçer;
        /// diğer sahnelerde adım metinleri aynen kalır.
        /// </summary>
        public static void ResolveBubbleText(string sceneName, NecmiTutorialStep step, NightPhase phase,
            out string body, out string hint, out bool venueCompact)
        {
            body = step != null ? step.TextEn : "";
            hint = step != null ? step.HintEn : "";
            venueCompact = false;
            if (step == null) return;
            if (sceneName == SceneNames.Venue)
            {
                venueCompact = true;
                hint = "";
                if (phase == NightPhase.Open || phase == NightPhase.DecisionEvent)
                    body = VenueOpenHintBody;
                else if (phase == NightPhase.Report)
                    body = VenueGenericHintBody;
                else if (step.Id == "table_and_dealer" || step.Id == "get_venue" || step.Id == "open_night")
                    body = VenuePlaceTableBody;
                else
                    body = VenuePlanHintBody;
                return;
            }
            // V65: Night 2 hedef adımı ("$500 harita") tam genişlik diyalog yerine
            // kompakt, kapatılabilir ipucu kartı olarak kalır.
            if (IsCompactStreetStep(sceneName, step))
            {
                venueCompact = true;
                hint = "";
            }
        }

        public const string StreetGoalStepId = "chase_500";

        /// <summary>Night 2 "$500 hedef" adımı sokakta kompakt kart olarak gösterilir.</summary>
        public static bool IsCompactStreetStep(string sceneName, NecmiTutorialStep step)
        {
            return sceneName == SceneNames.Street && step != null && step.Id == StreetGoalStepId;
        }

        /// <summary>Kompakt sokak ipucu GOT IT ile kapatılabilir (ilerleme durumu değişmez).</summary>
        public static bool CompactHintDismissible(string sceneName, NecmiTutorialStep step)
        {
            return IsCompactStreetStep(sceneName, step);
        }

        public static bool ShowNextButtonFor(NecmiTutorialStep step, bool compact, bool compactDismissible)
        {
            if (step == null) return false;
            return step.AllowManualNext || (compact && compactDismissible);
        }

        public static bool ShowSkipButtonFor(NecmiTutorialStep step, bool compact, bool compactDismissible)
        {
            if (step == null) return false;
            if (compact && (step.AllowManualNext || compactDismissible)) return false;
            return true;
        }

        /// <summary>Mekân planında/gecesinde en az bir yerleşim (masa/eşya) var mı?</summary>
        public static bool HasAnyPlacement(GameState state)
        {
            VenueInstanceState venue = state != null ? RelocationCalculator.FindActiveVenue(state) : null;
            if (venue == null || venue.Rooms == null) return false;
            for (int r = 0; r < venue.Rooms.Count; r++)
            {
                RoomInstanceState room = venue.Rooms[r];
                if (room != null && room.Placements != null && room.Placements.Count > 0) return true;
            }
            return false;
        }

        [SerializeField] private Sprite portraitNeutral;
        [SerializeField] private Sprite portraitTeasing;
        [SerializeField] private Sprite portraitSerious;
        // RP-2: krem konuşma balonu (ui_card_cream_a 9-slice) + altın/krem buton sprite'ları.
        [SerializeField] private Sprite bubbleSprite;
        [SerializeField] private Sprite goldButtonSprite;
        [SerializeField] private Sprite creamButtonSprite;

        private RectTransform _bubbleRect;
        private RectTransform _portraitRect;
        private RectTransform _nameRect;
        private RectTransform _hintRect;
        private RectTransform _nextRect;
        private RectTransform _skipRect;

        private NecmiTutorialSession _tutorial;
        private GameSession _session;
        private GameState _boundState;
        private NightController _nightController;
        private NightFlow _flow;
        private StreetPlayPanel _streetPanel;
        private MiniGamePlayerHost _host;
        private NightReportPanel _nightReport;
        private CutscenePlayer _cutscene;
        private DecisionEventCard _decisionCard;
        private PauseSettingsPanel _pausePanel;
        private WardrobeShopPanel _wardrobePanel;
        private StaffPanel _staffPanel;
        private SaveSlotsPanel _saveSlotsPanel;
        private NewspaperPanel _newspaperPanel;
        private PhoneCallPanel _phonePanel;
        private RankingPanel _rankingPanel;
        private CityMapPanel _cityMapPanel;
        private Transform _modalScope;
        private bool _evaluating;
        private float _pollTimer;
        private string _dismissedStepId = "";

        private GameObject _overlayRoot;
        private GameObject _bubbleRoot;
        private Image _portraitImage;
        private TextMeshProUGUI _portraitFallbackText;
        private TextMeshProUGUI _bodyText;
        private TextMeshProUGUI _hintText;
        private Button _nextButton;
        private Button _skipButton;

        public NecmiTutorialSession Tutorial { get { return _tutorial; } }
        public bool IsShowing { get { return _bubbleRoot != null && _bubbleRoot.activeSelf; } }

        private void Awake()
        {
            BuildOverlay();
            EnsureTutorialFromState();
        }

        private void OnEnable()
        {
            SubscribeAll();
            EnsureTutorialFromState();
            RefreshBubble();
        }

        private void OnDisable()
        {
            UnsubscribeAll();
        }

        private void Update()
        {
            _pollTimer -= Time.unscaledDeltaTime;
            if (_pollTimer > 0f) return;
            _pollTimer = 0.25f;

            if (_session == null) _session = GameSession.Instance;
            if (_nightController == null) ResolveNightController();
            if (_streetPanel == null) ResolveStreetPanel();
            EnsureTutorialFromState();
            EvaluateNow();
            RefreshBubble();
        }

        // --- Ayarlar koprusu (PauseSettingsPanel bulur) ---

        public bool IsDisabledInSettings
        {
            get { return PlayerPrefs.GetInt(DisabledPlayerPrefKey, 0) == 1; }
        }

        public void SetDisabledFromSettings(bool disabled)
        {
            PlayerPrefs.SetInt(DisabledPlayerPrefKey, disabled ? 1 : 0);
            PlayerPrefs.Save();
            GameState state = _session != null ? _session.State : null;
            if (state != null) NecmiTutorialSession.SetDisabled(state, disabled);
            if (!disabled)
            {
                // Yeniden acma: ilerleme bayraklari korunur, Restore ayni
                // adimdan devam eder (skip edilmis oyun haric).
                EnsureTutorialFromState(force: true);
            }
            RefreshBubble();
        }

        // --- Olaylar ---

        private void SubscribeAll()
        {
            if (_session == null) _session = GameSession.Instance;
            if (_session != null)
            {
                _session.StateChanged -= OnSessionStateChanged;
                _session.StateChanged += OnSessionStateChanged;
                _session.PhaseChanged -= OnSessionPhaseChanged;
                _session.PhaseChanged += OnSessionPhaseChanged;
                _session.MilestoneCompleted -= OnMilestoneCompleted;
                _session.MilestoneCompleted += OnMilestoneCompleted;
            }
            ResolveNightController();
            ResolveStreetPanel();
        }

        // UX-B sokak olayları: nokta seçimi / bahisle el başlama / hile denemesi
        // (EvaluateState yoklaması yedek olarak sürer; olaylar adımı anında ilerletir).
        private void ResolveStreetPanel()
        {
            if (_streetPanel == null)
            {
                _streetPanel = FindAnyObjectByType<StreetPlayPanel>(FindObjectsInactive.Include);
            }
            if (_streetPanel == null) return;

            _streetPanel.SpotSelected -= OnStreetSpotSelected;
            _streetPanel.SpotSelected += OnStreetSpotSelected;
            _streetPanel.BetPlaced -= OnStreetBetPlaced;
            _streetPanel.BetPlaced += OnStreetBetPlaced;
            _streetPanel.CheatAttempted -= OnStreetCheatAttempted;
            _streetPanel.CheatAttempted += OnStreetCheatAttempted;
        }

        private void UnsubscribeStreetPanel()
        {
            if (_streetPanel == null) return;
            _streetPanel.SpotSelected -= OnStreetSpotSelected;
            _streetPanel.BetPlaced -= OnStreetBetPlaced;
            _streetPanel.CheatAttempted -= OnStreetCheatAttempted;
            _streetPanel = null;
        }

        private void OnStreetSpotSelected(GameKind kind)
        {
            Advance(TutorialTrigger.GameSelected);
        }

        private void OnStreetBetPlaced(int bet)
        {
            Advance(TutorialTrigger.BetPlaced);
        }

        private void OnStreetCheatAttempted()
        {
            Advance(TutorialTrigger.CheatAttempted);
        }

        private void UnsubscribeAll()
        {
            if (_session != null)
            {
                _session.StateChanged -= OnSessionStateChanged;
                _session.PhaseChanged -= OnSessionPhaseChanged;
                _session.MilestoneCompleted -= OnMilestoneCompleted;
            }
            UnsubscribeNight();
            UnsubscribeStreetPanel();
        }

        private void ResolveNightController()
        {
            if (_nightController == null)
            {
                _nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            }
            if (_nightController == null) return;

            _nightController.NightFinished -= OnVenueNightFinished;
            _nightController.NightFinished += OnVenueNightFinished;
            _nightController.StreetNightFinished -= OnStreetNightFinished;
            _nightController.StreetNightFinished += OnStreetNightFinished;

            NightFlow flow = _nightController.Flow;
            if (flow != null && !ReferenceEquals(flow, _flow))
            {
                UnsubscribeFlow();
                _flow = flow;
                _flow.PhaseChanged -= OnFlowPhaseChanged;
                _flow.PhaseChanged += OnFlowPhaseChanged;
                _flow.NightCompleted -= OnFlowNightCompleted;
                _flow.NightCompleted += OnFlowNightCompleted;
                _flow.StreetNightCompleted -= OnFlowStreetCompleted;
                _flow.StreetNightCompleted += OnFlowStreetCompleted;
            }
        }

        private void UnsubscribeNight()
        {
            if (_nightController != null)
            {
                _nightController.NightFinished -= OnVenueNightFinished;
                _nightController.StreetNightFinished -= OnStreetNightFinished;
            }
            UnsubscribeFlow();
        }

        private void UnsubscribeFlow()
        {
            if (_flow == null) return;
            _flow.PhaseChanged -= OnFlowPhaseChanged;
            _flow.NightCompleted -= OnFlowNightCompleted;
            _flow.StreetNightCompleted -= OnFlowStreetCompleted;
            _flow = null;
        }

        private void OnSessionStateChanged()
        {
            EnsureTutorialFromState();
            EvaluateNow();
            RefreshBubble();
        }

        private void OnSessionPhaseChanged(NightPhase previous, NightPhase next)
        {
            HandlePhaseChanged(next);
        }

        private void OnMilestoneCompleted(MilestoneCompletionInfo info)
        {
            EvaluateNow();
            RefreshBubble();
        }

        private void OnFlowPhaseChanged(NightPhase previous, NightPhase next)
        {
            HandlePhaseChanged(next);
        }

        private void OnFlowNightCompleted(NightReport report)
        {
            Advance(TutorialTrigger.ReportShown);
        }

        private void OnFlowStreetCompleted(StreetNightReport report)
        {
            Advance(TutorialTrigger.NightEnded);
        }

        private void OnVenueNightFinished(NightReport report)
        {
            Advance(TutorialTrigger.ReportShown);
        }

        private void OnStreetNightFinished(StreetNightReport report)
        {
            Advance(TutorialTrigger.NightEnded);
        }

        private void HandlePhaseChanged(NightPhase next)
        {
            GameState state = CurrentState();
            if (next == NightPhase.Open && state != null && state.CurrentMode == NightMode.Venue)
            {
                Advance(TutorialTrigger.VenueNightOpened);
            }
            else if (next == NightPhase.Report)
            {
                Advance(TutorialTrigger.ReportShown);
            }
            EvaluateNow();
            RefreshBubble();
        }

        // --- Durum makinesi koprusu ---

        private GameState CurrentState()
        {
            if (_session == null) _session = GameSession.Instance;
            return _session != null ? _session.State : null;
        }

        private void EnsureTutorialFromState(bool force = false)
        {
            GameState state = CurrentState();
            if (state == null)
            {
                if (_tutorial == null) _tutorial = new NecmiTutorialSession(LoadSteps());
                return;
            }
            if (!force && _tutorial != null && ReferenceEquals(_boundState, state)) return;

            _boundState = state;
            _dismissedStepId = "";
            if (_tutorial != null) _tutorial.Changed -= OnTutorialChanged;
            _tutorial = NecmiTutorialSession.Restore(state, LoadStepsCached());
            // Ayarlarda kapatma yalnizca balonu gizler (RefreshBubble);
            // ilerleme bayraklari korunur, ayar tekrar acilirsa devam edilir.
            _tutorial.Changed += OnTutorialChanged;
        }

        private List<NecmiTutorialStep> _cachedSteps;

        private List<NecmiTutorialStep> LoadStepsCached()
        {
            if (_cachedSteps == null) _cachedSteps = LoadSteps();
            return _cachedSteps;
        }

        private static List<NecmiTutorialStep> LoadSteps()
        {
            // Runtime: Resources'a konursa JSON'dan; yoksa varsayilan katalog
            // (content/tutorial/necmi_steps.json ile bire bir ayni icerik).
            TextAsset asset = Resources.Load<TextAsset>("tutorial/necmi_steps");
            List<NecmiTutorialStep> steps;
            string error;
            if (asset != null && NecmiDialogueCatalog.TryParseSteps(asset.text, out steps, out error)
                && steps.Count > 0)
            {
                return steps;
            }
            return NecmiDialogueCatalog.CreateDefaultSteps();
        }

        private void OnTutorialChanged()
        {
            SaveProgress();
            RefreshBubble();
        }

        private void Advance(TutorialTrigger trigger)
        {
            EnsureTutorialFromState();
            if (_tutorial == null) return;
            if (_tutorial.TryAdvance(trigger)) SaveProgress();
            RefreshBubble();
        }

        private void EvaluateNow()
        {
            if (_evaluating || _tutorial == null) return;
            GameState state = CurrentState();
            if (state == null) return;
            _evaluating = true;
            try
            {
                BalanceConfigData balance = _session != null && _session.Catalog != null
                    ? _session.Catalog.Balance : null;
                string sceneName = SceneManager.GetActiveScene().name;
                int guard = 0;
                while (_tutorial.EvaluateState(state, balance, sceneName) && guard++ < 16)
                {
                    // bir sonraki adim da ayni anlik goruntuyle ilerleyebilir
                }
            }
            finally
            {
                _evaluating = false;
            }
        }

        private void SaveProgress()
        {
            GameState state = CurrentState();
            if (state == null || _tutorial == null) return;
            _tutorial.SaveToState(state);
        }

        private void OnNextClicked()
        {
            AudioManager.Click();
            EnsureTutorialFromState();
            string sceneName = SceneManager.GetActiveScene().name;
            NecmiTutorialStep step = _tutorial != null ? _tutorial.CurrentStep : null;
            if (step != null && IsCompactStreetStep(sceneName, step) && !step.AllowManualNext)
            {
                // V65: kompakt Night 2 ipucu kapatılır; adım $500'e ulaşılınca ilerler.
                _dismissedStepId = step.Id;
                RefreshBubble();
                return;
            }
            if (_tutorial != null && _tutorial.AdvanceManually()) SaveProgress();
            RefreshBubble();
        }

        private void OnSkipClicked()
        {
            AudioManager.Click();
            EnsureTutorialFromState();
            if (_tutorial != null) _tutorial.Skip();
            SaveProgress();
            RefreshBubble();
        }

        // --- Balon gorseli ---

        /// <summary>
        /// Balon görünürlük kuralı (BUG-R7-06): onaylı sahnede, adım varken ve
        /// engelleyen bir modal/host/ara sahne/detay kartı açık değilken görünür.
        /// </summary>
        public static bool ShouldShowBubble(bool approvedScene, bool hasStep, bool tutorialComplete,
            bool disabledInSettings, bool enabledInState, bool blockingOverlayOpen)
        {
            return approvedScene && hasStep && !tutorialComplete
                && !disabledInSettings && enabledInState && !blockingOverlayOpen;
        }

        /// <summary>
        /// FIX-11 (r10): boş gövdesi olan kocaman öğretici kartı asla gösterilmez;
        /// metin yoksa kart tamamen gizlenir.
        /// </summary>
        public static bool ShouldShowBubble(bool approvedScene, bool hasStep, bool tutorialComplete,
            bool disabledInSettings, bool enabledInState, bool blockingOverlayOpen, bool hasText)
        {
            return hasText && ShouldShowBubble(approvedScene, hasStep, tutorialComplete,
                disabledInSettings, enabledInState, blockingOverlayOpen);
        }

        /// <summary>
        /// Mekân kartı gövdesini en çok 3 satıra (3×50 karakter) sığdırır; taşan
        /// kuyruk kelime sınırında kesilip "..." ile biter. Boş metin boş döner.
        /// </summary>
        public static string FitVenueBody(string body)
        {
            if (string.IsNullOrEmpty(body)) return "";
            string trimmed = body.Trim();
            if (trimmed.Length == 0) return "";
            int maxChars = HudLayout.TutorialVenueCharsPerLine * HudLayout.TutorialVenueMaxLines;
            if (trimmed.Length <= maxChars) return trimmed;
            string cut = trimmed.Substring(0, maxChars - 3).TrimEnd();
            int lastSpace = cut.LastIndexOf(' ');
            if (lastSpace > maxChars / 2) cut = cut.Substring(0, lastSpace);
            return cut.TrimEnd(' ', ',', '.', ';', ':') + "...";
        }

        private void RefreshBubble()
        {
            if (_bubbleRoot == null) return;
            GameState state = CurrentState();
            string sceneName = SceneManager.GetActiveScene().name;
            bool approvedScene = sceneName == SceneNames.Street
                || sceneName == SceneNames.CityMap
                || sceneName == SceneNames.Venue;
            NecmiTutorialStep step = _tutorial != null ? _tutorial.CurrentStep : null;
            bool hasStep = state != null && step != null;
            bool enabled = state != null && NecmiTutorialSession.IsEnabled(state);
            // BUG-R7-06: etkileşimli etiket/buton/sonuç metni/altyazı/detay kartı
            // üzerine balon gelmesin. Modal/host/ara sahne açıkken balon tamamen
            // gizlenir (ertelenir); kapandığında 0.25 sn içinde geri gelir.
            bool blocking = IsBlockingOverlayOpen();
            NightPhase phase = state != null ? state.CurrentPhase : NightPhase.Plan;
            string body = "";
            string hint = "";
            bool venueCompact;
            if (sceneName == SceneNames.Venue)
            {
                // FIX-11/FIX-17: mekânda her adım kısa, bağlamsal 2 satırlık metne
                // çözülür. Adım yoksa (tamamlandı/atlandı) metin hesaplanmaz; kart
                // zaten ShouldShowBubble tarafından gizlenir.
                if (step == null)
                {
                    venueCompact = true;
                }
                else
                {
                    bool hasPlaced = HasAnyPlacement(state);
                    bool hasDealer = state != null && NecmiTutorialSession.HasTableWithDealer(state);
                    body = FitVenueBody(ResolveVenueHintBody(step.Id, phase, hasPlaced, hasDealer, step.TextEn));
                    venueCompact = true;
                }
            }
            else
            {
                ResolveBubbleText(sceneName, step, phase, out body, out hint, out venueCompact);
            }
            bool hasText = !string.IsNullOrEmpty(body) || !string.IsNullOrEmpty(hint);
            bool compactDismissible = sceneName != SceneNames.Venue && CompactHintDismissible(sceneName, step);
            bool dismissed = step != null && !string.IsNullOrEmpty(_dismissedStepId)
                && _dismissedStepId == step.Id && compactDismissible;
            bool disabledInSettings = IsDisabledInSettings;
            bool show = ShouldShowBubble(approvedScene, hasStep,
                _tutorial != null && _tutorial.IsComplete, disabledInSettings, enabled, blocking, hasText)
                && !dismissed;
            _bubbleRoot.SetActive(show);
            ApplyStreetHintPill(sceneName == SceneNames.Street, disabledInSettings, show);
            if (!show) return;

            Sprite portrait = ResolvePortrait(step.PortraitId);
            if (_portraitImage != null)
            {
                _portraitImage.sprite = portrait;
                _portraitImage.enabled = portrait != null;
                _portraitImage.color = portrait != null ? Color.white : UiTheme.Gold400;
            }
            if (_portraitFallbackText != null) _portraitFallbackText.gameObject.SetActive(portrait == null);
            UiLookup.SetText(_bodyText, body);
            UiLookup.SetText(_hintText, hint);
            if (_hintText != null) _hintText.gameObject.SetActive(!venueCompact && !string.IsNullOrEmpty(hint));
            if (_nextButton != null)
                _nextButton.gameObject.SetActive(ShowNextButtonFor(step, venueCompact, compactDismissible));
            if (_skipButton != null)
                _skipButton.gameObject.SetActive(ShowSkipButtonFor(step, venueCompact, compactDismissible));
            ApplyBubbleLayout(venueCompact, body);
        }

        // Hangi panelin balonu engellediğini sahnedeki kullanıcı arayüzü
        // bileşenlerinin görünürlük durumundan okur; hiçbir panele bağımlı değildir.
        private bool IsBlockingOverlayOpen()
        {
            // FIX-17: tek doğruluk kaynağı — ana Canvas'ta görünür herhangi bir
            // modal varsa (rapor, karar, gazete, host, duraklatma...) balon gizli.
            if (_modalScope == null) ResolveModalScope();
            if (_modalScope != null && NarrativeModalChrome.IsAnyBlockingModalOpen(_modalScope)) return true;
            if (_streetPanel == null) ResolveStreetPanel();
            if (_streetPanel != null)
            {
                StreetMiniTableView table = _streetPanel.GetComponentInChildren<StreetMiniTableView>(true);
                if (table != null && table.IsTableOpen) return true;
                Transform caught = _streetPanel.transform.Find("CaughtPanel");
                if (caught != null && caught.gameObject.activeInHierarchy) return true;
            }
            if (_host == null) _host = FindAnyObjectByType<MiniGamePlayerHost>(FindObjectsInactive.Include);
            if (_host != null && _host.IsOpen) return true;
            if (_cutscene == null) _cutscene = FindAnyObjectByType<CutscenePlayer>(FindObjectsInactive.Include);
            if (_cutscene != null && _cutscene.IsPlaying) return true;
            if (_nightReport == null) _nightReport = FindAnyObjectByType<NightReportPanel>(FindObjectsInactive.Include);
            if (_nightReport != null && _nightReport.IsVisible) return true;
            if (_decisionCard == null) _decisionCard = FindAnyObjectByType<DecisionEventCard>(FindObjectsInactive.Include);
            if (_decisionCard != null && _decisionCard.IsShowing) return true;
            if (_rankingPanel == null) _rankingPanel = FindAnyObjectByType<RankingPanel>(FindObjectsInactive.Include);
            if (_rankingPanel != null && _rankingPanel.IsVisible) return true;
            if (_pausePanel == null) _pausePanel = FindAnyObjectByType<PauseSettingsPanel>(FindObjectsInactive.Include);
            if (_pausePanel != null && _pausePanel.IsOpen) return true;
            if (_wardrobePanel == null) _wardrobePanel = FindAnyObjectByType<WardrobeShopPanel>(FindObjectsInactive.Include);
            if (_wardrobePanel != null && _wardrobePanel.IsOpen) return true;
            if (_staffPanel == null) _staffPanel = FindAnyObjectByType<StaffPanel>(FindObjectsInactive.Include);
            if (_staffPanel != null && _staffPanel.IsOpen) return true;
            if (_saveSlotsPanel == null) _saveSlotsPanel = FindAnyObjectByType<SaveSlotsPanel>(FindObjectsInactive.Include);
            if (_saveSlotsPanel != null && _saveSlotsPanel.IsOpen) return true;
            if (_newspaperPanel == null) _newspaperPanel = FindAnyObjectByType<NewspaperPanel>(FindObjectsInactive.Include);
            if (_newspaperPanel != null && _newspaperPanel.IsOpen) return true;
            if (_phonePanel == null) _phonePanel = FindAnyObjectByType<PhoneCallPanel>(FindObjectsInactive.Include);
            if (_phonePanel != null && _phonePanel.IsOpen) return true;
            if (_cityMapPanel == null) _cityMapPanel = FindAnyObjectByType<CityMapPanel>(FindObjectsInactive.Include);
            if (_cityMapPanel != null && _cityMapPanel.gameObject.activeInHierarchy)
            {
                // Haritada seçili pinin detay kartı (sol alt) balonun alanına girer;
                // kart görünürken balon gizlenir (BUG-R7-06 / 08_citymap).
                GameObject detailCard = UiLookup.FindObject(_cityMapPanel.transform, "DetailCard");
                if (detailCard == null || detailCard.activeInHierarchy) return true;
            }
            return false;
        }

        /// <summary>
        /// HCI18-09: statik "Pick a corner to play." kapsülü tutorial balonuyla aynı
        /// talimatı tekrar etmesin; tutorial aktifken/tamamlanmışken gizlenir. Yalnız
        /// Ayarlar'da ipuçları kapatıldığında yedek olarak görünür.
        /// </summary>
        private void ApplyStreetHintPill(bool streetScene, bool disabledInSettings, bool bubbleVisible)
        {
            if (_streetPanel == null) return;
            bool show = ShouldShowStreetHintPill(streetScene, disabledInSettings, bubbleVisible);
            Transform root = _streetPanel.transform;
            Transform pill = root.Find("HintPill");
            Transform text = root.Find("HintText");
            if (pill != null && pill.gameObject.activeSelf != show) pill.gameObject.SetActive(show);
            if (text != null)
            {
                if (show)
                {
                    TextMeshProUGUI label = text.GetComponent<TextMeshProUGUI>();
                    if (label != null) label.text = StreetHintPillText;
                }
                if (text.gameObject.activeSelf != show) text.gameObject.SetActive(show);
            }
        }

        private void ResolveModalScope()
        {
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            for (int i = 0; i < canvases.Length; i++)
            {
                if (canvases[i] == null) continue;
                // Ana UI Canvas'ı (VenueSorting.UiCanvasOrder); öğretici overlay'i
                // ve dünya alanı canvas'ları bu sayılmaz.
                if (canvases[i].renderMode == RenderMode.ScreenSpaceOverlay
                    && canvases[i].sortingOrder == VenueSorting.UiCanvasOrder)
                {
                    _modalScope = canvases[i].transform;
                    return;
                }
            }
        }

        private void ApplyBubbleLayout(bool venueCompact = false, string body = null)
        {
            if (_bubbleRect == null) return;
            TextMeshProUGUI nameText = _nameRect != null ? _nameRect.GetComponent<TextMeshProUGUI>() : null;
            if (venueCompact)
            {
                // FIX-11 (r10): mekân bağlam kartı — 560 genişlik, yükseklik içerikle
                // 94–130 px (1–3 satır × 18 px gövde). Kartın boş alanı yok; metin yoksa
                // RefreshBubble kartı zaten tamamen gizler. Portre solda, ad üstte,
                // gövde 460 px sütunda, SKIP/GOT IT sağ üstte.
                float width = HudLayout.TutorialVenueBubbleWidth;
                float height = HudLayout.TutorialVenueBubbleHeightFor(body ?? "");
                _bubbleRect.anchoredPosition = new Vector2(HudLayout.TutorialVenueBubbleLeft, HudLayout.TutorialVenueBubbleBottom);
                _bubbleRect.sizeDelta = new Vector2(width, height);
                float portraitHeight = Mathf.Min(78f, height - 16f);
                if (_portraitRect != null)
                    Place(_portraitRect, new Vector2(10f, (height - portraitHeight) * 0.5f), new Vector2(62f, portraitHeight));
                if (_nameRect != null)
                {
                    Place(_nameRect, new Vector2(88f, height - 8f - 22f), new Vector2(300f, 22f));
                    if (nameText != null) nameText.fontSize = 18f;
                }
                if (_bodyText != null)
                {
                    float bodyTop = 34f;
                    float bodyHeight = Mathf.Max(22f, height - bodyTop - 8f);
                    Place(_bodyText.rectTransform, new Vector2(88f, 8f), new Vector2(width - 88f - 12f, bodyHeight));
                    _bodyText.enableAutoSizing = false;
                    _bodyText.fontSize = HudLayout.TutorialVenueBodyFontSize;
                    _bodyText.fontSizeMax = HudLayout.TutorialVenueBodyFontSize;
                    _bodyText.fontSizeMin = HudLayout.TutorialVenueBodyFontSize;
                    _bodyText.lineSpacing = -4f;
                    _bodyText.maxVisibleLines = BodyMaxVisibleLines;
                    _bodyText.textWrappingMode = TextWrappingModes.Normal;
                    _bodyText.overflowMode = TextOverflowModes.Ellipsis;
                    _bodyText.color = UiTheme.Ink900;
                }
                if (_hintRect != null) Place(_hintRect, new Vector2(88f, 4f), new Vector2(1f, 1f));
                Vector2 actionPos = new Vector2(width - 12f - CompactButtonWidth,
                    height - 8f - CompactButtonHeight);
                if (_nextRect != null)
                {
                    Place(_nextRect, actionPos, new Vector2(CompactButtonWidth, CompactButtonHeight));
                    SetButtonLabelSize(_nextButton, 16f);
                }
                if (_skipRect != null)
                {
                    Place(_skipRect, actionPos, new Vector2(CompactButtonWidth, CompactButtonHeight));
                    SetButtonLabelSize(_skipButton, 16f);
                }
                return;
            }
            // Varsayılan: sol alt, araç çubuğunun (y 1000) üstünde 860×226.
            _bubbleRect.anchoredPosition = new Vector2(24f, 92f);
            _bubbleRect.sizeDelta = new Vector2(860f, 226f);
            if (_portraitRect != null) Place(_portraitRect, new Vector2(20f, 50f), new Vector2(118f, 140f));
            if (_nameRect != null)
            {
                Place(_nameRect, new Vector2(154f, 186f), new Vector2(500f, 30f));
                if (nameText != null) nameText.fontSize = 22f;
            }
            if (_bodyText != null)
            {
                Place(_bodyText.rectTransform, new Vector2(154f, 76f), new Vector2(500f, 108f));
                // Gövde 22 px taban; uzun adımlar (ör. read_report/cheat_space) taşmasın diye
                // TMP otomatik sığdırma yalnız gerektiğinde 18 px'e kadar küçülür.
                _bodyText.enableAutoSizing = true;
                _bodyText.fontSize = 22f;
                _bodyText.fontSizeMax = 22f;
                _bodyText.fontSizeMin = 18f;
                _bodyText.lineSpacing = 0f;
                _bodyText.maxVisibleLines = BodyMaxVisibleLines;
                _bodyText.textWrappingMode = TextWrappingModes.Normal;
                _bodyText.overflowMode = TextOverflowModes.Overflow;
            }
            if (_hintRect != null)
            {
                Place(_hintRect, new Vector2(154f, HintRectTop), new Vector2(HintRectWidth, HintRectHeight));
                if (_hintText != null)
                {
                    // A11Y18-03: kesme yerine sarma + 18→16 px güvenli otomatik sığdırma.
                    _hintText.enableAutoSizing = true;
                    _hintText.fontSize = HintFontSize;
                    _hintText.fontSizeMax = HintFontSize;
                    _hintText.fontSizeMin = HintFontSizeMin;
                    _hintText.textWrappingMode = TextWrappingModes.Normal;
                    _hintText.overflowMode = TextOverflowModes.Overflow;
                }
            }
            if (_nextRect != null)
            {
                Place(_nextRect, new Vector2(676f, 132f), new Vector2(NextButtonWidth, NextButtonHeight));
                SetButtonLabelSize(_nextButton, 18f);
            }
            if (_skipRect != null)
            {
                Place(_skipRect, new Vector2(676f, 76f), new Vector2(SkipButtonWidth, SkipButtonHeight));
                SetButtonLabelSize(_skipButton, 18f);
            }
        }

        private static void SetButtonLabelSize(Button button, float size)
        {
            if (button == null) return;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label == null) return;
            label.fontSize = size;
            label.fontSizeMax = size;
            label.fontSizeMin = size;
            label.enableAutoSizing = false;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private Sprite ResolvePortrait(string portraitId)
        {
            switch (portraitId)
            {
                case NecmiDialogueCatalog.TeasingPortraitId:
                    if (portraitTeasing != null) return portraitTeasing;
                    break;
                case NecmiDialogueCatalog.SeriousPortraitId:
                    if (portraitSerious != null) return portraitSerious;
                    break;
                default:
                    if (portraitNeutral != null) return portraitNeutral;
                    break;
            }
            if (!string.IsNullOrEmpty(portraitId))
            {
                Sprite loaded = Resources.Load<Sprite>(portraitId);
                if (loaded != null) return loaded;
            }
            return portraitNeutral;
        }

        private void BuildOverlay()
        {
            if (_overlayRoot != null) return;
            var canvasObj = new GameObject("NecmiTutorialCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(transform, false);
            var rect = canvasObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = OverlaySortingOrder;
            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            _overlayRoot = canvasObj;

            // R-11/R-08 dili: krem yuvarlak konuşma kartı, koyu mürekkep metin,
            // altın "Got it" + krem "Skip tutorial"; ipucu ve düğmeler ayrı sütunlarda.
            var bubble = NewRect("NecmiBubble", canvasObj.transform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 92f), new Vector2(860f, 226f), UiTheme.Cream100);
            var bubbleImage = bubble.GetComponent<Image>();
            if (bubbleSprite != null)
            {
                bubbleImage.sprite = bubbleSprite;
                bubbleImage.type = Image.Type.Sliced;
                bubbleImage.color = Color.white;
            }
            _bubbleRoot = bubble.gameObject;
            _bubbleRect = bubble;
            var bubbleShadow = NewRect("NecmiBubbleShadow", bubble.transform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(0f, -6f), new Vector2(860f, 226f), new Color(0f, 0f, 0f, 0f));
            bubbleShadow.SetAsFirstSibling();
            bubbleShadow.gameObject.SetActive(false);

            var portraitObj = NewRect("Portrait", bubble.transform, Vector2.zero, Vector2.zero,
                new Vector2(20f, 50f), new Vector2(118f, 140f), UiTheme.Gold400);
            // NewRect altin arka plan Image'ini kullan: ikinci bir Image ayni
            // objede arka planda kalip portreyi gizler (QA r5 bulgusu).
            _portraitImage = portraitObj.gameObject.GetComponent<Image>();
            _portraitImage.preserveAspect = true;
            _portraitRect = portraitObj;
            TextMeshProUGUI fallback = MakeText(portraitObj.transform, "PortraitFallback", "KN", 44f,
                TextAlignmentOptions.Center, UiTheme.Ink900);
            Stretch(fallback.rectTransform);
            _portraitFallbackText = fallback;

            TextMeshProUGUI nameText = MakeText(bubble.transform, "NameText", "Kara Necmi", 22f,
                TextAlignmentOptions.TopLeft, UiTheme.InkGold);
            nameText.fontStyle = FontStyles.Bold;
            UiFontRegistry.ApplyBold(nameText);
            Place(nameText.rectTransform, new Vector2(154f, 186f), new Vector2(500f, 30f));
            _nameRect = nameText.rectTransform;

            _bodyText = MakeText(bubble.transform, "BodyText", "", 22f, TextAlignmentOptions.TopLeft, UiTheme.Ink900);
            Place(_bodyText.rectTransform, new Vector2(154f, 76f), new Vector2(500f, 108f));
            _bodyText.textWrappingMode = TextWrappingModes.Normal;
            _bodyText.overflowMode = TextOverflowModes.Overflow;

            _hintText = MakeText(bubble.transform, "HintText", "", HintFontSize, TextAlignmentOptions.TopLeft, TutorialHintColor);
            Place(_hintText.rectTransform, new Vector2(154f, HintRectTop), new Vector2(HintRectWidth, HintRectHeight));
            _hintText.textWrappingMode = TextWrappingModes.Normal;
            _hintText.overflowMode = TextOverflowModes.Overflow;
            _hintText.enableAutoSizing = true;
            _hintText.fontSizeMax = HintFontSize;
            _hintText.fontSizeMin = HintFontSizeMin;
            _hintRect = _hintText.rectTransform;

            _nextButton = MakeButton(bubble.transform, "NextButton", "GOT IT", new Vector2(676f, 132f),
                new Vector2(NextButtonWidth, NextButtonHeight), true);
            _nextButton.onClick.AddListener(OnNextClicked);
            _nextRect = _nextButton.GetComponent<RectTransform>();
            _skipButton = MakeButton(bubble.transform, "SkipButton", "SKIP TUTORIAL", new Vector2(676f, 76f),
                new Vector2(SkipButtonWidth, SkipButtonHeight), false);
            _skipButton.onClick.AddListener(OnSkipClicked);
            _skipRect = _skipButton.GetComponent<RectTransform>();

            _bubbleRoot.SetActive(false);
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPos, Vector2 size, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<Image>().color = color;
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
            return rect;
        }

        private static void Place(RectTransform rect, Vector2 anchoredPos, Vector2 size)
        {
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size,
            TextAlignmentOptions alignment, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.alignment = alignment;
            tmp.color = color;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        private Button MakeButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size, bool primary)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            Sprite sprite = primary ? goldButtonSprite : creamButtonSprite;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
                image.pixelsPerUnitMultiplier = 1.6f;
            }
            else
            {
                image.color = primary ? UiTheme.Gold400 : UiTheme.Cream100;
            }
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = UiTheme.ButtonNormalColor,
                highlightedColor = UiTheme.ButtonHighlightedColor,
                pressedColor = UiTheme.ButtonPressedColor,
                selectedColor = UiTheme.ButtonSelectedColor,
                disabledColor = UiTheme.ButtonDisabledColor,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            obj.AddComponent<UiButtonHover>();
            Place(obj.GetComponent<RectTransform>(), anchoredPos, size);
            TextMeshProUGUI text = MakeText(obj.transform, "Label", label, 18f,
                TextAlignmentOptions.Center, UiTheme.Ink900);
            Stretch(text.rectTransform);
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            UiFontRegistry.ApplyBold(text);
            return button;
        }
    }
}
