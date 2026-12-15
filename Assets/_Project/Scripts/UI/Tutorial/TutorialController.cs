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

        // FIX-7 (r8): mekân bağlamı ipucu metinleri — sokak/harita adımlarının
        // ("Tap a neighborhood pin on the city map.") mekân gecesinde/planında
        // bağlamsız kalmasını engeller.
        public const string VenuePlanHintBody = "Pick a table to play — press OPEN NIGHT when ready.";
        public const string VenueOpenHintBody = "The Night is running — watch your guests and tables.";
        public const string VenueSetupHintBody = "Set up a table and a dealer, then open the Night.";
        public const string VenueGenericHintBody = "Pick a table to play, then open the Night.";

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
        /// Sahne + adım + fazdan görünen ipucu metnini çözer. Mekân sahnesinde
        /// sokak/harita adımı kalmışsa metin mekân bağlamına çevrilir ve kart
        /// kompakt (tek mesaj) düzene geçer; diğer durumlarda adım metinleri aynen kalır.
        /// </summary>
        public static void ResolveBubbleText(string sceneName, NecmiTutorialStep step, NightPhase phase,
            out string body, out string hint, out bool venueCompact)
        {
            body = step != null ? step.TextEn : "";
            hint = step != null ? step.HintEn : "";
            venueCompact = false;
            if (step == null || sceneName != SceneNames.Venue) return;
            bool outOfContext = IsOutOfContextVenueStep(step.Id);
            // Mekâna uygun kendi adımları (masa+krupiye, gece açma) da kompakt karta
            // geçer; böylece 860x226 krem kartın ölü alanı kalmaz, anlatım korunur.
            bool compactVenueStep = step.Id == "table_and_dealer" || step.Id == "open_night";
            if (!outOfContext && !compactVenueStep) return;
            venueCompact = true;
            hint = "";
            if (!outOfContext) return;
            if (step.Id == "get_venue") body = VenueSetupHintBody;
            else if (phase == NightPhase.Open) body = VenueOpenHintBody;
            else if (phase == NightPhase.Plan) body = VenuePlanHintBody;
            else body = VenueGenericHintBody;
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
        private bool _evaluating;
        private float _pollTimer;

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
            bool show = ShouldShowBubble(approvedScene, hasStep,
                _tutorial != null && _tutorial.IsComplete, IsDisabledInSettings, enabled, blocking);
            _bubbleRoot.SetActive(show);
            if (!show) return;

            Sprite portrait = ResolvePortrait(step.PortraitId);
            if (_portraitImage != null)
            {
                _portraitImage.sprite = portrait;
                _portraitImage.enabled = portrait != null;
                _portraitImage.color = portrait != null ? Color.white : UiTheme.Gold400;
            }
            if (_portraitFallbackText != null) _portraitFallbackText.gameObject.SetActive(portrait == null);
            NightPhase phase = state != null ? state.CurrentPhase : NightPhase.Plan;
            string body, hint;
            bool venueCompact;
            ResolveBubbleText(sceneName, step, phase, out body, out hint, out venueCompact);
            UiLookup.SetText(_bodyText, body);
            UiLookup.SetText(_hintText, hint);
            if (_hintText != null) _hintText.gameObject.SetActive(!string.IsNullOrEmpty(hint));
            if (_nextButton != null) _nextButton.gameObject.SetActive(step.AllowManualNext);
            ApplyBubbleLayout(venueCompact);
        }

        // Hangi panelin balonu engellediğini sahnedeki kullanıcı arayüzü
        // bileşenlerinin görünürlük durumundan okur; hiçbir panele bağımlı değildir.
        private bool IsBlockingOverlayOpen()
        {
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

        private void ApplyBubbleLayout(bool venueCompact = false)
        {
            if (_bubbleRect == null) return;
            TextMeshProUGUI nameText = _nameRect != null ? _nameRect.GetComponent<TextMeshProUGUI>() : null;
            if (venueCompact)
            {
                // FIX-7: mekân bağlamı kartı — kompakt 560×112, tek mesaj, ölü alan yok;
                // dioramanın sol alt köşesini eski 860×226 karta göre çok daha az kapatır.
                _bubbleRect.anchoredPosition = new Vector2(HudLayout.TutorialVenueBubbleLeft, HudLayout.TutorialVenueBubbleBottom);
                _bubbleRect.sizeDelta = new Vector2(HudLayout.TutorialVenueBubbleWidth, HudLayout.TutorialVenueBubbleHeight);
                if (_portraitRect != null) Place(_portraitRect, new Vector2(12f, 10f), new Vector2(76f, 92f));
                if (_nameRect != null)
                {
                    Place(_nameRect, new Vector2(100f, 74f), new Vector2(280f, 24f));
                    if (nameText != null) nameText.fontSize = 18f;
                }
                if (_bodyText != null)
                {
                    Place(_bodyText.rectTransform, new Vector2(100f, 10f), new Vector2(286f, 60f));
                    _bodyText.enableAutoSizing = true;
                    _bodyText.fontSize = 17f;
                    _bodyText.fontSizeMax = 17f;
                    _bodyText.fontSizeMin = 16f;
                    _bodyText.maxVisibleLines = 0;
                    _bodyText.overflowMode = TextOverflowModes.Overflow;
                }
                if (_hintRect != null) Place(_hintRect, new Vector2(100f, 0f), new Vector2(286f, 1f));
                if (_nextRect != null) Place(_nextRect, new Vector2(396f, 64f), new Vector2(152f, 38f));
                if (_skipRect != null) Place(_skipRect, new Vector2(396f, 38f), new Vector2(152f, 36f));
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
                _bodyText.maxVisibleLines = 0;
                _bodyText.overflowMode = TextOverflowModes.Overflow;
            }
            if (_hintRect != null)
            {
                Place(_hintRect, new Vector2(154f, 14f), new Vector2(500f, 56f));
                if (_hintText != null)
                {
                    _hintText.fontSize = 18f;
                    _hintText.overflowMode = TextOverflowModes.Truncate;
                }
            }
            if (_nextRect != null) Place(_nextRect, new Vector2(676f, 132f), new Vector2(164f, 48f));
            if (_skipRect != null) Place(_skipRect, new Vector2(676f, 76f), new Vector2(164f, 44f));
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

            _hintText = MakeText(bubble.transform, "HintText", "", 18f, TextAlignmentOptions.TopLeft, UiTheme.Ink600);
            Place(_hintText.rectTransform, new Vector2(154f, 14f), new Vector2(500f, 56f));
            _hintText.textWrappingMode = TextWrappingModes.Normal;
            _hintText.overflowMode = TextOverflowModes.Truncate;
            _hintRect = _hintText.rectTransform;

            _nextButton = MakeButton(bubble.transform, "NextButton", "GOT IT", new Vector2(676f, 132f), new Vector2(164f, 48f), true);
            _nextButton.onClick.AddListener(OnNextClicked);
            _nextRect = _nextButton.GetComponent<RectTransform>();
            _skipButton = MakeButton(bubble.transform, "SkipButton", "SKIP TUTORIAL", new Vector2(676f, 76f), new Vector2(164f, 44f), false);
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
