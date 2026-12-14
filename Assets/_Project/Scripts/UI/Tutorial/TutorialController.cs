using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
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

        [SerializeField] private Sprite portraitNeutral;
        [SerializeField] private Sprite portraitTeasing;
        [SerializeField] private Sprite portraitSerious;

        private NecmiTutorialSession _tutorial;
        private GameSession _session;
        private GameState _boundState;
        private NightController _nightController;
        private NightFlow _flow;
        private StreetPlayPanel _streetPanel;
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

        private void RefreshBubble()
        {
            if (_bubbleRoot == null) return;
            GameState state = CurrentState();
            string sceneName = SceneManager.GetActiveScene().name;
            bool approvedScene = sceneName == SceneNames.Street
                || sceneName == SceneNames.CityMap
                || sceneName == SceneNames.Venue;
            NecmiTutorialStep step = _tutorial != null ? _tutorial.CurrentStep : null;
            bool show = approvedScene && state != null && step != null
                && !_tutorial.IsComplete && !IsDisabledInSettings
                && NecmiTutorialSession.IsEnabled(state);
            _bubbleRoot.SetActive(show);
            if (!show) return;

            Sprite portrait = ResolvePortrait(step.PortraitId);
            if (_portraitImage != null)
            {
                _portraitImage.sprite = portrait;
                _portraitImage.enabled = portrait != null;
            }
            if (_portraitFallbackText != null) _portraitFallbackText.gameObject.SetActive(portrait == null);
            UiLookup.SetText(_bodyText, step.TextEn);
            UiLookup.SetText(_hintText, step.HintEn);
            if (_nextButton != null) _nextButton.gameObject.SetActive(step.AllowManualNext);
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

            var bubble = NewRect("NecmiBubble", canvasObj.transform, new Vector2(0f, 0f), new Vector2(0f, 0f),
                new Vector2(24f, 24f), new Vector2(820f, 224f), new Color(0.07f, 0.06f, 0.10f, 0.96f));
            _bubbleRoot = bubble.gameObject;

            var portraitObj = NewRect("Portrait", bubble.transform, Vector2.zero, Vector2.zero,
                new Vector2(16f, 36f), new Vector2(150f, 172f), new Color(0.85f, 0.72f, 0.42f, 1f));
            // NewRect altin arka plan Image'ini kullan: ikinci bir Image ayni
            // objede arka planda kalip portreyi gizler (QA r5 bulgusu).
            _portraitImage = portraitObj.gameObject.GetComponent<Image>();
            _portraitImage.preserveAspect = true;
            TextMeshProUGUI fallback = MakeText(portraitObj.transform, "PortraitFallback", "KN", 44f,
                TextAlignmentOptions.Center, new Color(0.10f, 0.09f, 0.12f));
            Stretch(fallback.rectTransform);
            _portraitFallbackText = fallback;

            TextMeshProUGUI nameText = MakeText(bubble.transform, "NameText", "Kara Necmi", 28f,
                TextAlignmentOptions.TopLeft, new Color(0.98f, 0.84f, 0.45f));
            Place(nameText.rectTransform, new Vector2(186f, 168f), new Vector2(560f, 40f));

            _bodyText = MakeText(bubble.transform, "BodyText", "", 25f, TextAlignmentOptions.TopLeft,
                new Color(0.95f, 0.92f, 0.82f));
            Place(_bodyText.rectTransform, new Vector2(186f, 74f), new Vector2(604f, 92f));
            _bodyText.textWrappingMode = TextWrappingModes.Normal;
            _bodyText.overflowMode = TextOverflowModes.Overflow;

            _hintText = MakeText(bubble.transform, "HintText", "", 21f, TextAlignmentOptions.TopLeft,
                new Color(0.72f, 0.72f, 0.78f));
            Place(_hintText.rectTransform, new Vector2(186f, 34f), new Vector2(430f, 34f));

            _nextButton = MakeButton(bubble.transform, "NextButton", "Got it", new Vector2(636f, 24f), new Vector2(150f, 44f));
            _nextButton.onClick.AddListener(OnNextClicked);
            _skipButton = MakeButton(bubble.transform, "SkipButton", "Skip tutorial", new Vector2(470f, 24f), new Vector2(150f, 44f));
            _skipButton.onClick.AddListener(OnSkipClicked);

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
            if (UiFontRegistry.BodyFont != null) UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        private static Button MakeButton(Transform parent, string name, string label, Vector2 anchoredPos, Vector2 size)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            image.color = new Color(0.22f, 0.16f, 0.30f, 1f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            Place(obj.GetComponent<RectTransform>(), anchoredPos, size);
            TextMeshProUGUI text = MakeText(obj.transform, "Label", label, 22f,
                TextAlignmentOptions.Center, new Color(0.95f, 0.92f, 0.82f));
            Stretch(text.rectTransform);
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            return button;
        }
    }
}
