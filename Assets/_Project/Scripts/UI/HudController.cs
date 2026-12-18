using System.Collections.Generic;
using System.Globalization;
using System.Text;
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
    /// HUD (RP-2, AD-05/AD-24): üst ortada 5 hücreli krem kapsül (Cash,
    /// Reputation ★+ondalık, Heat bar+%, Customer Trust %, Night), sol üst
    /// LICENSED + basamak, sağ üst City Rank, krem OBJECTIVES kartı, sol alt
    /// ikon araç çubuğu, sağ alt krem hız kapsülü + PAUSED etiketi.
    /// GameSession.StateChanged sonrası GameState'i çekip okur (ARCH §7);
    /// hiçbir değeri kendisi hesaplamaz. Tüm ölçüler HudLayout'tan gelir.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        private TextMeshProUGUI _cashText;
        private NumericPop _cashPop;
        // B8 para akışı: sayaç yuvarlanması, kısa renk parlaması, 1.08 pop ve
        // büyük artışta "+$X" etiketi. NumericPop devre dışı bırakılır (0.25 sn
        // sabit animasyonu ve metin savaşı olmasın); SnapTo çağrıları yine çalışır,
        // LateUpdate dış metin değişimini yakalayıp sayacı ona eşitler.
        public static readonly Color CashGainTextColor = UiTheme.Green700;
        public static readonly Color CashLossTextColor = UiTheme.Red700;
        public static readonly Color CashGainGlowColor = UiTheme.Green500;
        public static readonly Color CashLossGlowColor = UiTheme.Red600;
        private const float CashDeltaLabelX = 90f;
        private const float CashDeltaLabelY = 16f;
        private const float CashDeltaLabelWidth = 112f;
        private const float CashDeltaLabelHeight = 26f;
        private Image _cashFlashGlow;
        private TextMeshProUGUI _cashDeltaLabel;
        private RectTransform _cashDeltaRect;
        private UiPopTween _cashPopTween;
        private bool _cashColorCaptured;
        private Color _cashBaseColor = UiTheme.Ink900;
        private bool _cashInitialized;
        private double _cashShown;
        private string _cashWrittenText = "";
        private bool _cashAnimating;
        private float _cashAnimElapsed;
        private float _cashAnimDuration;
        private double _cashAnimFrom;
        private int _cashAnimTo;
        private bool _cashFlashing;
        private float _cashFlashElapsed;
        private Color _cashFlashTextColor = UiTheme.Green700;
        private Color _cashFlashGlowColor = UiTheme.Green500;
        private bool _cashDeltaActive;
        private float _cashDeltaElapsed;
        private bool _cashDeferralActive;
        private bool _cashDeferralDirty;
        private TextMeshProUGUI _reputationText;
        private TextMeshProUGUI _heatText;
        private TextMeshProUGUI _trustText;
        private TextMeshProUGUI _nightText;
        private TextMeshProUGUI _tierText;
        private TextMeshProUGUI _rankText;
        private TextMeshProUGUI _speedStateText;
        private TextMeshProUGUI _timeLeftText;
        private TextMeshProUGUI _goal1Text;
        private TextMeshProUGUI _goal2Text;
        private TextMeshProUGUI _goal3Text;
        private Image _goalProgressFill;
        private Image _heatFill;
        private Image[] _reputationStars;
        private Image[] _speedImages;
        private TextMeshProUGUI[] _speedLabels;
        private Image[] _goalBullets;
        private Image _trustIcon;
        private Image _nightIcon;
        private GameObject _pausedBadgeObject;
        // H-17: hız kontrolleri + Tables (araç çubuğu 5. öğesi) yalnız mekân
        // gecesi açıkken görünür/etkin; sokak ve CityMap'te gizlenir.
        private GameObject _speedControlsObject;
        private GameObject _tablesButtonObject;
        private Button _pauseButton;
        private Button _speed1Button;
        private Button _speed2Button;
        private Button _speed3Button;
        // HCI18-10: sokak mini masa modalı açıkken üst HUD/Objectives/araç çubuğu
        // karartılır ve tıklamaları engellenir; masa kapanınca eski haline döner.
        public const float StreetModalDimAlpha = 0.32f;
        private CanvasGroup _modalDimGroup;
        private bool _modalDimmed;

        private GameSession _session;
        private NightController _nightController;
        private MilestoneManager _milestoneManager;

        /// <summary>HCI18-10: sokak mini masa modalı açıkken HUD'u karartır/kilitler.</summary>
        public void SetStreetModalDim(bool dimmed)
        {
            if (_modalDimmed == dimmed && _modalDimGroup != null) return;
            _modalDimmed = dimmed;
            if (_modalDimGroup == null)
            {
                _modalDimGroup = GetComponent<CanvasGroup>();
                if (_modalDimGroup == null) _modalDimGroup = gameObject.AddComponent<CanvasGroup>();
            }
            _modalDimGroup.alpha = dimmed ? StreetModalDimAlpha : 1f;
            _modalDimGroup.interactable = !dimmed;
            _modalDimGroup.blocksRaycasts = !dimmed;
        }

        public bool IsStreetModalDimmed { get { return _modalDimmed; } }

        public void Bind(GameSession session, NightController nightController, MilestoneManager milestoneManager)
        {
            Unsubscribe();
            _session = session;
            _nightController = nightController;
            _milestoneManager = milestoneManager;
            // BUG-R2-02: GameBootstrap (-50) Awake'ten once Bind edebilir;
            // metinler cozulmeden Refresh bosuna calisir ve prefab
            // placeholder'lari ($0 vb.) ekranda kalirdi. Resolve idempotenttir.
            ResolveTexts();
            Subscribe();
            Refresh();
        }

        private void Awake()
        {
            ResolveTexts();
            // H-17/H-23: düğmeler yalnız mekân gecesinde (Venue + Open)
            // etkin; görünmezken tıklama da iş görmez (savunma kapısı).
            UiLookup.FindButton(transform, "SpeedControls/PauseButton", delegate { AudioManager.Click(); if (IsVenueNightOpen() && _nightController != null) _nightController.TogglePause(); });
            UiLookup.FindButton(transform, "SpeedControls/Speed1Button", delegate { AudioManager.Click(); if (IsVenueNightOpen() && _nightController != null) _nightController.SetSpeedKey(1); });
            UiLookup.FindButton(transform, "SpeedControls/Speed2Button", delegate { AudioManager.Click(); if (IsVenueNightOpen() && _nightController != null) _nightController.SetSpeedKey(2); });
            UiLookup.FindButton(transform, "SpeedControls/Speed3Button", delegate { AudioManager.Click(); if (IsVenueNightOpen() && _nightController != null) _nightController.SetSpeedKey(3); });
            UiLookup.FindButton(transform, "MiniGameButton", delegate
            {
                if (!IsVenueNightOpen()) return;
                AudioManager.Click();
                var host = FindAnyObjectByType<MiniGamePlayerHost>(FindObjectsInactive.Include);
                if (host != null) host.Open();
                else if (_session != null) _session.ShowToast("No tables here.");
            });
            UiLookup.FindButton(transform, "BottomToolbar/ToolbarBuildButton", OnBuildClicked);
            UiLookup.FindButton(transform, "BottomToolbar/ToolbarHireButton", OnHireClicked);
            UiLookup.FindButton(transform, "BottomToolbar/ToolbarFinanceButton", OnFinanceClicked);
            UiLookup.FindButton(transform, "BottomToolbar/ToolbarStatsButton", OnStatsClicked);
        }

        private void OnBuildClicked()
        {
            AudioManager.Click();
            PlanPanelController plan = FindAnyObjectByType<PlanPanelController>(FindObjectsInactive.Include);
            if (plan != null)
            {
                // FIX-11 (r10): kök nesneyi kapatmak yerine panelin kendi aç/kapa
                // kuralını kullan (gece varsayılanı kapalı, PLAN düğmesiyle açılır).
                plan.TogglePanel();
                return;
            }
            Toast("Build: open your venue to plan and place items.");
        }

        private void OnHireClicked()
        {
            AudioManager.Click();
            StaffPanel staff = FindAnyObjectByType<StaffPanel>(FindObjectsInactive.Include);
            if (staff != null)
            {
                if (staff.IsOpen) staff.Close();
                else staff.Open();
                return;
            }
            Toast("Hire staff from the plan panel inside your venue.");
        }

        private void OnFinanceClicked()
        {
            AudioManager.Click();
            GameState state = _session != null ? _session.State : null;
            if (state == null || state.Secondary == null) return;
            string credit = "Credit " + state.Secondary.CreditScore.ToString(CultureInfo.InvariantCulture)
                + " (" + HudTextFormatter.FormatCash(state.Secondary.CreditLimit) + ")";
            string commissioner = "Commissioner " + HudTextFormatter.FormatPercentShort(state.Secondary.CommissionerRelation);
            string lastNight = HudTextFormatter.FormatSatisfaction(state.Resources.LastNightSatisfaction);
            Toast(credit + " · " + commissioner + " · " + lastNight);
        }

        private void OnStatsClicked()
        {
            AudioManager.Click();
            RankingPanel ranking = FindAnyObjectByType<RankingPanel>(FindObjectsInactive.Include);
            if (ranking != null)
            {
                ranking.ShowLatest();
                return;
            }
            GameState state = _session != null ? _session.State : null;
            if (state == null) return;
            Toast("City rank " + HudTextFormatter.FormatCityRank(state, _session.Catalog)
                + " · Reputation " + HudTextFormatter.FormatReputationDecimal(state.Resources.Reputation)
                + " · Trust " + HudTextFormatter.FormatPercentShort(state.Resources.CustomerTrust));
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }

        private bool IsVenueNightOpen()
        {
            GameState state = _nightController != null && _nightController.Flow != null
                && _nightController.Flow.State != null
                ? _nightController.Flow.State
                : (_session != null ? _session.State : null);
            if (state == null) return false;
            return HudTextFormatter.ShowVenueNightControls(state.CurrentMode, state.CurrentPhase);
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            ResolveTexts();
            Subscribe();
            Refresh();
        }

        private void Start()
        {
            // Tum Awake'ler sonrasi ilk gercek degerler yazilsin (BUG-R2-02).
            ResolveTexts();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Update()
        {
            if (_nightController != null && _nightController.Flow != null
                && _nightController.Flow.State != null
                && HudTextFormatter.ShowVenueNightControls(
                    _nightController.Flow.State.CurrentMode,
                    _nightController.Flow.State.CurrentPhase))
            {
                UiLookup.SetText(_timeLeftText, HudTextFormatter.FormatTimeRemaining(
                    _nightController.Flow.RemainingOpenSeconds));
            }
        }

        private void Subscribe()
        {
            if (_session == null) return;
            _session.StateChanged += Refresh;
            _session.PhaseChanged += OnPhaseChanged;
            _session.MilestoneCompleted += OnMilestoneCompleted;
            if (_nightController != null) _nightController.SpeedChanged += OnSpeedChanged;
        }

        private void Unsubscribe()
        {
            if (_session == null) return;
            _session.StateChanged -= Refresh;
            _session.PhaseChanged -= OnPhaseChanged;
            _session.MilestoneCompleted -= OnMilestoneCompleted;
            if (_nightController != null) _nightController.SpeedChanged -= OnSpeedChanged;
        }

        private void OnPhaseChanged(NightPhase previous, NightPhase next)
        {
            Refresh();
        }

        private void OnMilestoneCompleted(MilestoneCompletionInfo info)
        {
            Refresh();
        }

        private void OnSpeedChanged(NightSpeed speed, bool paused)
        {
            RefreshSpeedText();
        }

        public void Refresh()
        {
            GameState state = _session != null ? _session.State : null;
            if (state == null) return;

            // B8: nakit değişimi 0.6/1.0 sn eski→yeni yuvarlanır; jeton uçuşu
            // sırasında son jeton varana dek (OnCoinFlyArrived) ertelenir.
            // V55: sokakta jeton uçuşu yoksa eski anlık eşitleme korunur.
            if (_cashDeferralActive)
            {
                _cashDeferralDirty = true;
            }
            else if (!_cashInitialized)
            {
                InitCashCounter(state.Resources.Cash);
            }
            else
            {
                SyncCashExternalText();
                ApplyCashTarget(state.Resources.Cash, ShouldSnapCashToState(state.CurrentMode), false);
            }
            UiLookup.SetText(_reputationText, HudTextFormatter.FormatReputationDecimal(state.Resources.Reputation));
            UiLookup.SetText(_heatText, HudTextFormatter.FormatPercentShort(state.Resources.Heat));
            UiLookup.SetText(_trustText, HudTextFormatter.FormatPercentShort(state.Resources.CustomerTrust));
            UiLookup.SetText(_nightText, HudTextFormatter.FormatNightValue(state.NightNumber));
            UiLookup.SetText(_tierText, TierLabel(state));
            UiLookup.SetText(_rankText, HudTextFormatter.FormatCityRank(state,
                _session != null ? _session.Catalog : null));

            RefreshReputationStars(state.Resources.Reputation);
            RefreshHeat(state.Resources.Heat);
            RefreshTrustIcon(state.Resources.CustomerTrust);

            // H-17: hız kontrolleri + Tables yalnız mekân gecesinde.
            bool showControls = HudTextFormatter.ShowVenueNightControls(
                state.CurrentMode, state.CurrentPhase);
            SetObjectActive(_speedControlsObject, showControls);
            SetObjectActive(_tablesButtonObject, showControls);
            RefreshSpeedText();
            RefreshGoals(state);
        }

        private void RefreshReputationStars(float reputation)
        {
            if (_reputationStars == null) return;
            int filled = HudTextFormatter.FilledStarCount(reputation);
            for (int i = 0; i < _reputationStars.Length; i++)
            {
                if (_reputationStars[i] == null) continue;
                _reputationStars[i].color = i < filled
                    ? Color.white
                    : new Color(1f, 1f, 1f, 0.24f);
            }
        }

        private void RefreshHeat(float heat)
        {
            if (_heatFill != null)
            {
                _heatFill.fillAmount = Mathf.Clamp01(heat / 100f);
                _heatFill.color = heat >= 67f ? UiTheme.Red600 : (heat >= 34f ? UiTheme.Gold500 : UiTheme.Green500);
            }
            if (_heatText != null)
            {
                _heatText.color = heat >= 67f ? UiTheme.Red700 : (heat >= 34f ? UiTheme.InkGold : UiTheme.Ink900);
            }
        }

        private void RefreshTrustIcon(float trust)
        {
            // Varsayılan kalkan ikonu; güven düşükse boş kalkan görünümü için renk soluklaştırılır.
            if (_trustIcon != null)
            {
                _trustIcon.color = trust < 34f ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
            }
        }

        private string TierLabel(GameState state)
        {
            VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
            if (venue != null && venue.Tier != VenueTier.Street)
            {
                return "TIER " + (int)venue.Tier + " · " + venue.Neighborhood.ToString().ToUpperInvariant();
            }
            string sceneName = SceneManager.GetActiveScene().name;
            if (sceneName == "CityMap" || sceneName == "CityMapScene") return "CITY MAP · " + state.CurrentPhase.ToString().ToUpperInvariant();
            if (sceneName == "Venue" || sceneName == "VenueScene") return "VENUE · " + state.CurrentPhase.ToString().ToUpperInvariant();
            if (sceneName == "CareerSummary") return "CAREER SUMMARY";
            return "STREET · " + state.CurrentPhase.ToString().ToUpperInvariant();
        }

        private static void SetObjectActive(GameObject obj, bool active)
        {
            if (obj != null && obj.activeSelf != active) obj.SetActive(active);
        }

        private void RefreshSpeedText()
        {
            bool showControls = false;
            bool paused = false;
            int speed = 1;
            if (_nightController != null && _nightController.Flow != null && _nightController.Flow.State != null)
            {
                var flow = _nightController.Flow;
                showControls = HudTextFormatter.ShowVenueNightControls(
                    flow.State.CurrentMode, flow.State.CurrentPhase);
                paused = flow.IsPaused;
                speed = (int)flow.Speed;
            }
            if (!showControls)
            {
                UiLookup.SetText(_speedStateText, "");
                UiLookup.SetText(_timeLeftText, "");
                SetObjectActive(_pausedBadgeObject, false);
                return;
            }
            SetObjectActive(_pausedBadgeObject, paused);
            // Seçili hız düğmesi yeşil kapsül (Success rengi), diğerleri krem;
            // duraklatılmışken Pause düğmesi kırmızı ve PAUSED etiketi görünür.
            ApplySpeedButtonState(0, paused, paused);
            ApplySpeedButtonState(1, !paused && speed == 1, false);
            ApplySpeedButtonState(2, !paused && speed == 2, false);
            ApplySpeedButtonState(3, !paused && speed == 3, false);
            bool held = _nightController != null && _nightController.Flow != null && _nightController.Flow.IsEffectivelyPaused;
            UiLookup.SetText(_speedStateText, paused ? "Paused" : (held ? "Held" : ""));
        }

        private void ApplySpeedButtonState(int index, bool selected, bool danger)
        {
            if (_speedImages != null && index >= 0 && index < _speedImages.Length && _speedImages[index] != null)
            {
                _speedImages[index].color = danger ? UiTheme.Red600 : (selected ? UiTheme.Green500 : Color.white);
            }
            if (_speedLabels != null && index >= 0 && index < _speedLabels.Length && _speedLabels[index] != null)
            {
                _speedLabels[index].color = danger ? UiTheme.Cream100 : UiTheme.Ink900;
            }
        }

        private void RefreshGoals(GameState state)
        {
            var lines = new List<string>();
            var bulletColors = new List<Color>();
            float fill = _goalProgressFill != null ? _goalProgressFill.fillAmount : 0f;
            bool firstRowComplete = false;
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            BalanceConfigData balance = catalog != null ? catalog.Balance : null;
            int threshold = GoalProgress.GetCityMapUnlockCash(balance);
            int cash = state.Resources != null ? state.Resources.Cash : 0;
            bool hasVenue = GoalProgress.HasOwnedVenue(state);
            if (!hasVenue)
            {
                // Kompakt satırlar (339 px krem kart, BUG-R5-07 taşma düzeltmesi):
                // "Map: $200 / $500 · $300 to go" / "First venue: $1,700 to go".
                bool unlocked = BuildCityMapService.IsUnlocked(state, balance);
                string progress = GoalProgress.FormatHudMapGoal(cash, threshold, unlocked);
                if (unlocked)
                {
                    lines.Add(progress);
                    bulletColors.Add(UiTheme.Green700);
                    firstRowComplete = true;
                }
                else
                {
                    lines.Add(progress);
                    bulletColors.Add(UiTheme.Gold500);
                }
                int venueTarget = GoalProgress.GetFirstVenuePriceCash(catalog) + GoalProgress.GetFirstTablePriceCash(catalog);
                int venueToGo = Mathf.Max(0, venueTarget - cash);
                lines.Add(venueToGo <= 0
                    ? "First venue: READY"
                    : "First venue: " + HudTextFormatter.FormatCash(venueToGo) + " to go");
                bulletColors.Add(venueToGo <= 0 ? UiTheme.Green700 : UiTheme.Gold500);
                fill = GoalProgress.ProgressFraction(cash, threshold);
            }
            else
            {
                fill = 1f;
                firstRowComplete = true;
            }
            if (_milestoneManager != null && catalog != null)
            {
                IReadOnlyList<MilestoneDefinitionData> goals =
                    _milestoneManager.GetActiveGoals(state, catalog);
                if (goals != null)
                {
                    for (int i = 0; i < goals.Count && lines.Count < HudLayout.ObjectivesMaxRows; i++)
                    {
                        MilestoneDefinitionData goal = goals[i];
                        if (goal == null || IsCompleted(state, goal.Id)) continue;
                        // $500 taşı GoalProgress satırıyla aynı bilgidir; tekrarlama.
                        if (!hasVenue && goal.Id == MilestoneDefinitions.IdCash500) continue;
                        float current = CurrentGoalValue(state, goal.Id);
                        string name = string.IsNullOrEmpty(goal.DisplayNameEn)
                            ? HudTextFormatter.HumanizeId(goal.Id) : goal.DisplayNameEn;
                        lines.Add(name + " " + HudTextFormatter.FormatGoalProgress(goal.Metric, current,
                            goal.Threshold, goal.LowerIsBetter));
                        bulletColors.Add(UiTheme.Gold500);
                        if (lines.Count == 1 && !hasVenue)
                        {
                            // İlk satır milestone ise bar o hedefin ilerlemesini gösterir.
                        }
                        else if (lines.Count == 1 && hasVenue)
                        {
                            fill = goal.Threshold > 0f ? Mathf.Clamp01(current / goal.Threshold) : 0f;
                            firstRowComplete = false;
                        }
                    }
                }
            }
            UiLookup.SetText(_goal1Text, lines.Count > 0 ? lines[0] : "");
            UiLookup.SetText(_goal2Text, lines.Count > 1 ? lines[1] : "");
            UiLookup.SetText(_goal3Text, lines.Count > 2 ? lines[2] : "");
            if (_goalBullets != null)
            {
                for (int i = 0; i < _goalBullets.Length; i++)
                {
                    if (_goalBullets[i] == null) continue;
                    _goalBullets[i].color = i < bulletColors.Count ? bulletColors[i] : UiTheme.CreamLine;
                }
            }
            if (_goalProgressFill != null)
            {
                _goalProgressFill.fillAmount = Mathf.Clamp01(fill);
                _goalProgressFill.color = firstRowComplete ? UiTheme.Green500 : UiTheme.Green500;
            }
        }

        private static float CurrentGoalValue(GameState state, string goalId)
        {
            for (int i = 0; i < state.Milestones.Count; i++)
            {
                if (state.Milestones[i].MilestoneId == goalId) return state.Milestones[i].CurrentValue;
            }
            return 0f;
        }

        private static bool IsCompleted(GameState state, string milestoneId)
        {
            for (int i = 0; i < state.Milestones.Count; i++)
            {
                if (state.Milestones[i].MilestoneId == milestoneId) return state.Milestones[i].IsCompleted;
            }
            return false;
        }

        /// <summary>
        /// Sokakta kasa anlık güncellenmeli (rapor ve alt panel ile birebir);
        /// mekân gecesinde sayı popu animasyonu serbest kalır (V55).
        /// B8: jeton uçuşlu kazançlarda son jeton varınca sayaç yuvarlanır.
        /// </summary>
        public static bool ShouldSnapCashToState(NightMode mode)
        {
            return mode == NightMode.Street;
        }

        // ------------------------------------------------------------------
        // B8 para akışı: HUD nakit sayacı
        // ------------------------------------------------------------------

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (_cashInitialized && _cashText != null) SyncCashExternalText();
            UpdateCashAnimation(dt);
            UpdateCashFlash(dt);
            UpdateCashDeltaLabel(dt);
        }

        /// <summary>B8: jeton uçuşu başladı; sayaç son jeton varana dek atlamasın.</summary>
        public void BeginCoinFlyDeferral()
        {
            if (_cashDeferralActive) return;
            _cashDeferralActive = true;
            _cashDeferralDirty = false;
        }

        /// <summary>
        /// B8: son jeton HUD nakit ikonuna vardı. Uçuş sırasında nakit değiştiyse
        /// eski değerden yeni değere yuvarlanır; değişmediyse yalnız kısa yeşil
        /// parlama + pop olur (ör. gece sonu raporu Total Cash uçuşu).
        /// </summary>
        public void OnCoinFlyArrived(int amount)
        {
            bool dirty = _cashDeferralActive && _cashDeferralDirty;
            _cashDeferralActive = false;
            _cashDeferralDirty = false;
            GameState state = _session != null ? _session.State : null;
            if (state == null || state.Resources == null || _cashText == null) return;
            if (!_cashInitialized)
            {
                InitCashCounter(state.Resources.Cash);
                return;
            }
            SyncCashExternalText();
            if (dirty)
            {
                // Sokakta da jetonla gelen kazanç yuvarlanır (V55 snap'i uçuşsuz
                // değişimlerde geçerli).
                ApplyCashTarget(state.Resources.Cash, false, amount > 0);
            }
            else if (amount > 0)
            {
                PlayCashGainFeedback();
            }
        }

        /// <summary>B8: HUD nakit ikonunun ekran (piksel) merkezi — jeton hedefi.</summary>
        public Vector3 GetCashAnchorScreenPoint()
        {
            Transform anchor = null;
            if (_cashText != null && _cashText.transform.parent != null)
                anchor = _cashText.transform.parent.Find("CashIcon");
            if (anchor == null && _cashText != null) anchor = _cashText.transform;
            if (anchor == null) return new Vector3(Screen.width * 0.5f, Screen.height - 48f, 0f);
            Canvas canvas = GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
            return RectTransformUtility.WorldToScreenPoint(camera, anchor.position);
        }

        private void InitCashCounter(int target)
        {
            _cashInitialized = true;
            _cashShown = target;
            _cashAnimating = false;
            WriteCashText(HudTextFormatter.FormatCash(target));
        }

        private void WriteCashText(string text)
        {
            if (_cashText == null) return;
            UiLookup.SetText(_cashText, text);
            _cashWrittenText = text;
        }

        /// <summary>Dış yazım (ör. rapor SnapTo) metni değiştirdiyse sayacı ona eşitler.</summary>
        private void SyncCashExternalText()
        {
            if (_cashText == null) return;
            string raw = _cashText.text ?? "";
            if (raw == _cashWrittenText) return;
            NumericPopMath.ParsedText parsed;
            if (NumericPopMath.TryParse(raw, out parsed) && parsed.HasNumber)
            {
                _cashShown = parsed.Value;
                _cashAnimating = false;
            }
            _cashWrittenText = raw;
        }

        private void ApplyCashTarget(int target, bool snap, bool forceFeedback)
        {
            if (_cashText == null) return;
            double shown = _cashAnimating ? CurrentCashAnimatedValue() : _cashShown;
            int delta = target - (int)Mathf.Round((float)shown);
            if (delta == 0)
            {
                _cashAnimating = false;
                _cashShown = target;
                WriteCashText(HudTextFormatter.FormatCash(target));
                if (forceFeedback && target > 0) PlayCashGainFeedback();
                return;
            }
            if (snap)
            {
                _cashAnimating = false;
                _cashShown = target;
                WriteCashText(HudTextFormatter.FormatCash(target));
                return;
            }
            if (A11ySettings.ReduceMotion)
            {
                // Reduce Motion: hareket genliği %100 azalır; değer anında yazılır.
                _cashAnimating = false;
                _cashShown = target;
                WriteCashText(HudTextFormatter.FormatCash(target));
                if (delta > 0) StartCashFlash(true);
                return;
            }
            StartCashRoll(shown, target, delta);
        }

        private double CurrentCashAnimatedValue()
        {
            if (!_cashAnimating || _cashAnimDuration <= 0f) return _cashShown;
            float p = Mathf.Clamp01(_cashAnimElapsed / _cashAnimDuration);
            double eased = HudTextFormatter.EaseOutCashRoll(p);
            return _cashAnimFrom + (_cashAnimTo - _cashAnimFrom) * eased;
        }

        private void StartCashRoll(double from, int target, int delta)
        {
            _cashAnimFrom = from;
            _cashAnimTo = target;
            _cashAnimElapsed = 0f;
            _cashAnimDuration = HudTextFormatter.CashRollDurationFor(delta);
            _cashAnimating = true;
            if (delta > 0)
            {
                StartCashFlash(true);
                if (_cashPopTween == null && _cashText != null)
                    _cashPopTween = UiPopTween.Ensure(_cashText.gameObject);
                if (_cashPopTween != null)
                    _cashPopTween.PlayPulse(HudTextFormatter.CashPopAmplitude, HudTextFormatter.CashPopDuration);
                if (HudTextFormatter.IsBigCashGain(delta)) StartCashDeltaLabel(delta);
            }
            else
            {
                StartCashFlash(false);
            }
        }

        private void UpdateCashAnimation(float dt)
        {
            if (!_cashAnimating) return;
            _cashAnimElapsed += dt;
            float p = _cashAnimDuration <= 0f ? 1f : Mathf.Clamp01(_cashAnimElapsed / _cashAnimDuration);
            int shown = HudTextFormatter.CashRollAt((int)System.Math.Round(_cashAnimFrom), _cashAnimTo, p);
            _cashShown = shown;
            WriteCashText(HudTextFormatter.FormatCash(shown));
            if (p >= 1f)
            {
                _cashAnimating = false;
                _cashShown = _cashAnimTo;
                WriteCashText(HudTextFormatter.FormatCash(_cashAnimTo));
            }
        }

        private void PlayCashGainFeedback()
        {
            StartCashFlash(true);
            if (_cashPopTween == null && _cashText != null)
                _cashPopTween = UiPopTween.Ensure(_cashText.gameObject);
            if (_cashPopTween != null)
                _cashPopTween.PlayPulse(HudTextFormatter.CashPopAmplitude, HudTextFormatter.CashPopDuration);
        }

        private void StartCashFlash(bool gain)
        {
            EnsureCashFx();
            _cashFlashTextColor = gain ? CashGainTextColor : CashLossTextColor;
            _cashFlashGlowColor = gain ? CashGainGlowColor : CashLossGlowColor;
            _cashFlashElapsed = 0f;
            _cashFlashing = true;
            ApplyCashFlash(0f);
        }

        private void UpdateCashFlash(float dt)
        {
            if (!_cashFlashing) return;
            _cashFlashElapsed += dt;
            float t = Mathf.Clamp01(_cashFlashElapsed / Mathf.Max(0.01f, HudTextFormatter.CashFlashDuration));
            ApplyCashFlash(HudTextFormatter.CashFlashAlpha(t));
            if (t >= 1f)
            {
                _cashFlashing = false;
                ApplyCashFlash(0f);
            }
        }

        private void ApplyCashFlash(float k)
        {
            if (_cashText != null)
                _cashText.color = Color.Lerp(_cashBaseColor, _cashFlashTextColor, Mathf.Clamp01(k) * 0.9f);
            if (_cashFlashGlow != null)
            {
                Color glow = _cashFlashGlowColor;
                glow.a = Mathf.Clamp01(k) * 0.55f;
                _cashFlashGlow.color = glow;
            }
        }

        private void StartCashDeltaLabel(int delta)
        {
            EnsureCashFx();
            if (_cashDeltaLabel == null) return;
            _cashDeltaLabel.text = HudTextFormatter.FormatSignedCash(delta);
            _cashDeltaLabel.color = CashGainTextColor;
            _cashDeltaElapsed = 0f;
            _cashDeltaActive = true;
            _cashDeltaLabel.gameObject.SetActive(true);
            ApplyCashDeltaLabel(0f);
        }

        private void UpdateCashDeltaLabel(float dt)
        {
            if (!_cashDeltaActive) return;
            _cashDeltaElapsed += dt;
            float t = Mathf.Clamp01(_cashDeltaElapsed / Mathf.Max(0.01f, HudTextFormatter.CashDeltaLabelDuration));
            ApplyCashDeltaLabel(t);
            if (t >= 1f)
            {
                _cashDeltaActive = false;
                if (_cashDeltaLabel != null) _cashDeltaLabel.gameObject.SetActive(false);
            }
        }

        private void ApplyCashDeltaLabel(float t)
        {
            if (_cashDeltaLabel == null) return;
            float rise = HudTextFormatter.CashDeltaLabelRiseAt(t, A11ySettings.ReduceMotion);
            if (_cashDeltaRect != null)
                _cashDeltaRect.anchoredPosition = new Vector2(CashDeltaLabelX, -(CashDeltaLabelY - rise));
            Color c = CashGainTextColor;
            c.a = HudTextFormatter.CashDeltaLabelAlpha(t);
            _cashDeltaLabel.color = c;
        }

        private void EnsureCashFx()
        {
            if (_cashText == null) return;
            Transform cell = _cashText.transform.parent;
            if (cell == null) return;
            if (_cashFlashGlow == null)
            {
                Transform existing = cell.Find("CashFlashGlow");
                if (existing != null) _cashFlashGlow = existing.GetComponent<Image>();
                if (_cashFlashGlow == null)
                {
                    var obj = new GameObject("CashFlashGlow", typeof(RectTransform), typeof(Image));
                    obj.transform.SetParent(cell, false);
                    obj.transform.SetAsFirstSibling();
                    var rect = (RectTransform)obj.transform;
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = new Vector2(0f, 1f);
                    rect.pivot = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(24f, -14f);
                    rect.sizeDelta = new Vector2(182f, 64f);
                    _cashFlashGlow = obj.GetComponent<Image>();
                    _cashFlashGlow.sprite = MiniGameJuiceSprites.Glow();
                    _cashFlashGlow.raycastTarget = false;
                    _cashFlashGlow.color = new Color(CashGainGlowColor.r, CashGainGlowColor.g,
                        CashGainGlowColor.b, 0f);
                }
            }
            if (_cashDeltaLabel == null)
            {
                Transform existing = cell.Find("CashDeltaLabel");
                if (existing != null) _cashDeltaLabel = existing.GetComponent<TextMeshProUGUI>();
                if (_cashDeltaLabel == null)
                {
                    var obj = new GameObject("CashDeltaLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
                    obj.transform.SetParent(cell, false);
                    var rect = (RectTransform)obj.transform;
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = new Vector2(0f, 1f);
                    rect.pivot = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(CashDeltaLabelX, -CashDeltaLabelY);
                    rect.sizeDelta = new Vector2(CashDeltaLabelWidth, CashDeltaLabelHeight);
                    _cashDeltaLabel = obj.GetComponent<TextMeshProUGUI>();
                    _cashDeltaLabel.fontStyle = FontStyles.Bold;
                    _cashDeltaLabel.alignment = TextAlignmentOptions.Right;
                    _cashDeltaLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
                    _cashDeltaLabel.textWrappingMode = TextWrappingModes.NoWrap;
                    _cashDeltaLabel.overflowMode = TextOverflowModes.Overflow;
                    _cashDeltaLabel.fontSize = 20f;
                    _cashDeltaLabel.fontSizeMax = 20f;
                    _cashDeltaLabel.fontSizeMin = 14f;
                    _cashDeltaLabel.enableAutoSizing = true;
                    _cashDeltaLabel.raycastTarget = false;
                    UiFontRegistry.ApplyBody(_cashDeltaLabel);
                    _cashDeltaLabel.color = CashGainTextColor;
                    obj.SetActive(false);
                }
            }
            if (_cashDeltaLabel != null && _cashDeltaRect == null) _cashDeltaRect = _cashDeltaLabel.rectTransform;
        }

        private void ResolveTexts()
        {
            _cashText = UiLookup.FindText(transform, "HudCapsule/CashCell/CashText");
            _cashPop = _cashText != null ? _cashText.GetComponent<NumericPop>() : null;
            // B8: kendi nakit sayacımız çalışsın; NumericPop yalnız SnapTo için pasif kalsın.
            if (_cashPop != null) _cashPop.enabled = false;
            if (_cashText != null && !_cashColorCaptured)
            {
                _cashBaseColor = _cashText.color;
                _cashColorCaptured = true;
            }
            _reputationText = UiLookup.FindText(transform, "HudCapsule/ReputationCell/ReputationText");
            _heatText = UiLookup.FindText(transform, "HudCapsule/HeatCell/HeatText");
            _trustText = UiLookup.FindText(transform, "HudCapsule/TrustCell/TrustText");
            _nightText = UiLookup.FindText(transform, "HudCapsule/NightCell/NightText");
            _tierText = UiLookup.FindText(transform, "LicensedBadge/TierText");
            _rankText = UiLookup.FindText(transform, "CityRankBadge/CityRankText");
            _speedStateText = UiLookup.FindText(transform, "SpeedControls/SpeedStateText");
            _timeLeftText = UiLookup.FindText(transform, "SpeedControls/TimeLeftText");
            _goal1Text = UiLookup.FindText(transform, "GoalsPanel/Goal1Text");
            _goal2Text = UiLookup.FindText(transform, "GoalsPanel/Goal2Text");
            _goal3Text = UiLookup.FindText(transform, "GoalsPanel/Goal3Text");
            _goalProgressFill = UiLookup.FindImage(transform, "GoalsPanel/GoalProgressFill");
            _heatFill = UiLookup.FindImage(transform, "HudCapsule/HeatCell/HeatBarTrack/HeatBarFill");
            _trustIcon = UiLookup.FindImage(transform, "HudCapsule/TrustCell/TrustIcon");
            _nightIcon = UiLookup.FindImage(transform, "HudCapsule/NightCell/NightIcon");

            if (_reputationStars == null || _reputationStars.Length == 0)
            {
                _reputationStars = new Image[5];
                for (int i = 0; i < _reputationStars.Length; i++)
                {
                    _reputationStars[i] = UiLookup.FindImage(transform, "HudCapsule/ReputationCell/ReputationStar" + i);
                }
            }
            if (_goalBullets == null || _goalBullets.Length != HudLayout.ObjectivesMaxRows)
            {
                _goalBullets = new Image[HudLayout.ObjectivesMaxRows];
                for (int i = 0; i < _goalBullets.Length; i++)
                {
                    _goalBullets[i] = UiLookup.FindImage(transform, "GoalsPanel/GoalBullet" + (i + 1));
                }
            }
            if (_speedImages == null || _speedImages.Length != 4)
            {
                string[] buttonNames = { "PauseButton", "Speed1Button", "Speed2Button", "Speed3Button" };
                _speedImages = new Image[4];
                _speedLabels = new TextMeshProUGUI[4];
                for (int i = 0; i < buttonNames.Length; i++)
                {
                    Transform button = UiLookup.FindChild(transform, "SpeedControls/" + buttonNames[i]);
                    if (button == null) continue;
                    _speedImages[i] = button.GetComponent<Image>();
                    _speedLabels[i] = UiLookup.FindText(button, "Label");
                }
            }
            _pauseButton = UiLookup.FindComponent<Button>(transform, "SpeedControls/PauseButton");
            _speed1Button = UiLookup.FindComponent<Button>(transform, "SpeedControls/Speed1Button");
            _speed2Button = UiLookup.FindComponent<Button>(transform, "SpeedControls/Speed2Button");
            _speed3Button = UiLookup.FindComponent<Button>(transform, "SpeedControls/Speed3Button");
            _speedControlsObject = UiLookup.FindChild(transform, "SpeedControls") != null
                ? UiLookup.FindChild(transform, "SpeedControls").gameObject : null;
            _pausedBadgeObject = UiLookup.FindObject(transform, "PausedBadge");
            Transform tables = UiLookup.FindChild(transform, "BottomToolbar/MiniGameButton");
            _tablesButtonObject = tables != null ? tables.gameObject : null;

            TextMeshProUGUI[] all = GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < all.Length; i++)
            {
                // Prefab'da font ağırlıkları zaten serileşmiştir; yalnız boş
                // kalan TMP fontlarını gövde regular'a çek (punto bozulmaz).
                if (all[i].font == null) UiFontRegistry.ApplyBody(all[i]);
            }
        }
    }
}
