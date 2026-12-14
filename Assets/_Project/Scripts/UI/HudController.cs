using System.Collections.Generic;
using System.Text;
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
    /// HUD (D-02): 5 ana kaynak + komiser ilişkisi + kredi notu/limiti +
    /// gece/basamak + hız düğmeleri + aktif 2–3 kilometre taşı hedefi.
    /// GameSession.StateChanged sonrası GameState'i çekip okur (ARCH §7);
    /// hiçbir değeri kendisi hesaplamaz.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        private TextMeshProUGUI _cashText;
        private TextMeshProUGUI _reputationText;
        private TextMeshProUGUI _heatText;
        private TextMeshProUGUI _trustText;
        private TextMeshProUGUI _satisfactionText;
        private TextMeshProUGUI _commissionerText;
        private TextMeshProUGUI _creditText;
        private TextMeshProUGUI _nightText;
        private TextMeshProUGUI _tierText;
        private TextMeshProUGUI _speedStateText;
        private TextMeshProUGUI _timeLeftText;
        private TextMeshProUGUI _goal1Text;
        private TextMeshProUGUI _goal2Text;
        private TextMeshProUGUI _goal3Text;
        private Image _goalProgressFill;
        // H-17: hız kontrolleri ve Tables yalnız mekân gecesinde görünür.
        private GameObject _speedControlsObject;
        private GameObject _tablesButtonObject;

        private GameSession _session;
        private NightController _nightController;
        private MilestoneManager _milestoneManager;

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
            UiLookup.FindButton(transform, "TopBar/MiniGameButton", delegate
            {
                if (!IsVenueNightOpen()) return;
                AudioManager.Click();
                var host = FindAnyObjectByType<MiniGamePlayerHost>(FindObjectsInactive.Include);
                if (host != null) host.Open();
                else if (_session != null) _session.ShowToast("No tables here.");
            });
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

            UiLookup.SetText(_cashText, HudTextFormatter.FormatCash(state.Resources.Cash));
            UiLookup.SetText(_reputationText, "Reputation " + HudTextFormatter.FormatPercent(state.Resources.Reputation));
            UiLookup.SetText(_heatText, "Heat " + HudTextFormatter.FormatPercent(state.Resources.Heat));
            UiLookup.SetText(_trustText, "Trust " + HudTextFormatter.FormatPercent(state.Resources.CustomerTrust));
            UiLookup.SetText(_satisfactionText, HudTextFormatter.FormatSatisfaction(state.Resources.LastNightSatisfaction));
            UiLookup.SetText(_commissionerText, "Commissioner " + HudTextFormatter.FormatPercent(state.Secondary.CommissionerRelation));
            UiLookup.SetText(_creditText, "Credit " + state.Secondary.CreditScore + " ("
                + HudTextFormatter.FormatCash(state.Secondary.CreditLimit) + ")");
            UiLookup.SetText(_nightText, HudTextFormatter.FormatNight(state.NightNumber, state.TotalNights)
                + " · " + state.CurrentPhase);
            UiLookup.SetText(_tierText, LocationLabel(state));
            // H-17: hız kontrolleri + Tables yalnız mekân gecesinde.
            bool showControls = HudTextFormatter.ShowVenueNightControls(
                state.CurrentMode, state.CurrentPhase);
            SetObjectActive(_speedControlsObject, showControls);
            SetObjectActive(_tablesButtonObject, showControls);
            RefreshSpeedText();
            RefreshGoals(state);
        }

        private string LocationLabel(GameState state)
        {
            VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
            string sceneName = SceneManager.GetActiveScene().name;
            NightMode mode = state != null ? state.CurrentMode : NightMode.Street;
            return HudTextFormatter.FormatLocation(venue, sceneName, mode);
        }

        private static void SetObjectActive(GameObject obj, bool active)
        {
            if (obj != null && obj.activeSelf != active) obj.SetActive(active);
        }

        private void RefreshSpeedText()
        {
            if (_nightController == null || _nightController.Flow == null)
            {
                UiLookup.SetText(_speedStateText, "");
                return;
            }
            var flow = _nightController.Flow;
            if (flow.State == null || !HudTextFormatter.ShowVenueNightControls(
                    flow.State.CurrentMode, flow.State.CurrentPhase))
            {
                UiLookup.SetText(_speedStateText, "");
                UiLookup.SetText(_timeLeftText, "");
                return;
            }
            if (flow.IsPaused) UiLookup.SetText(_speedStateText, "Paused");
            else if (flow.IsEffectivelyPaused) UiLookup.SetText(_speedStateText, "Held");
            else UiLookup.SetText(_speedStateText, ((int)flow.Speed) + "x");
        }

        private void RefreshGoals(GameState state)
        {
            var lines = new List<string>();
            // H-01/H-02 (D-27): ilk mekân alınmadan önce $500 harita eşiği ve
            // ilk mekân paketi her sahnede görünür; MilestoneManager sahnede
            // olmasa da (eski sahne/prefab) hedefler kasadan üretilir.
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            BalanceConfigData balance = catalog != null ? catalog.Balance : null;
            int threshold = GoalProgress.GetCityMapUnlockCash(balance);
            int cash = state.Resources != null ? state.Resources.Cash : 0;
            bool hasVenue = GoalProgress.HasOwnedVenue(state);
            if (!hasVenue)
            {
                bool unlocked = BuildCityMapService.IsUnlocked(state, balance);
                lines.Add(GoalProgress.FormatCityMapProgress(cash, threshold, unlocked));
                lines.Add(GoalProgress.FormatFirstVenuePackage(cash,
                    GoalProgress.GetFirstVenuePriceCash(catalog),
                    GoalProgress.GetFirstTablePriceCash(catalog)));
                if (_goalProgressFill != null)
                    _goalProgressFill.fillAmount = GoalProgress.ProgressFraction(cash, threshold);
            }
            else if (_goalProgressFill != null)
            {
                _goalProgressFill.fillAmount = 1f;
            }
            if (_milestoneManager != null && catalog != null)
            {
                IReadOnlyList<MilestoneDefinitionData> goals =
                    _milestoneManager.GetActiveGoals(state, catalog);
                if (goals != null)
                {
                    for (int i = 0; i < goals.Count && lines.Count < 3; i++)
                    {
                        MilestoneDefinitionData goal = goals[i];
                        if (goal == null || IsCompleted(state, goal.Id)) continue;
                        // $500 taşı GoalProgress satırıyla aynı bilgidir; tekrarlama.
                        if (!hasVenue && goal.Id == MilestoneDefinitions.IdCash500) continue;
                        lines.Add(FormatGoal(state, goal));
                    }
                }
            }
            UiLookup.SetText(_goal1Text, lines.Count > 0 ? lines[0] : "");
            UiLookup.SetText(_goal2Text, lines.Count > 1 ? lines[1] : "");
            UiLookup.SetText(_goal3Text, lines.Count > 2 ? lines[2] : "");
        }

        private static bool IsCompleted(GameState state, string milestoneId)
        {
            for (int i = 0; i < state.Milestones.Count; i++)
            {
                if (state.Milestones[i].MilestoneId == milestoneId) return state.Milestones[i].IsCompleted;
            }
            return false;
        }

        private static string FormatGoal(GameState state, MilestoneDefinitionData goal)
        {
            float current = 0f;
            for (int i = 0; i < state.Milestones.Count; i++)
            {
                if (state.Milestones[i].MilestoneId == goal.Id) current = state.Milestones[i].CurrentValue;
            }
            var builder = new StringBuilder();
            builder.Append("Goal: ").Append(goal.DisplayNameEn);
            builder.Append(" (").Append(FormatGoalValue(current)).Append(" / ")
                .Append(FormatGoalValue(goal.Threshold)).Append(")");
            return builder.ToString();
        }

        private static string FormatGoalValue(float value)
        {
            if (value >= 1000f) return "$" + ((long)value).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            return ((long)Mathf.Round(value)).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        private void ResolveTexts()
        {
            _cashText = UiLookup.FindText(transform, "TopBar/CashText");
            _reputationText = UiLookup.FindText(transform, "TopBar/ReputationText");
            _heatText = UiLookup.FindText(transform, "TopBar/HeatText");
            _trustText = UiLookup.FindText(transform, "TopBar/TrustText");
            _satisfactionText = UiLookup.FindText(transform, "TopBar/SatisfactionText");
            _commissionerText = UiLookup.FindText(transform, "TopBar/CommissionerText");
            _creditText = UiLookup.FindText(transform, "TopBar/CreditText");
            _nightText = UiLookup.FindText(transform, "TopBar/NightText");
            _tierText = UiLookup.FindText(transform, "TopBar/TierText");
            _speedStateText = UiLookup.FindText(transform, "SpeedControls/SpeedStateText");
            _timeLeftText = UiLookup.FindText(transform, "SpeedControls/TimeLeftText");
            _goal1Text = UiLookup.FindText(transform, "GoalsPanel/Goal1Text");
            _goal2Text = UiLookup.FindText(transform, "GoalsPanel/Goal2Text");
            _goal3Text = UiLookup.FindText(transform, "GoalsPanel/Goal3Text");
            _goalProgressFill = UiLookup.FindImage(transform, "GoalsPanel/GoalProgressFill");
            _speedControlsObject = UiLookup.FindChild(transform, "SpeedControls") != null
                ? UiLookup.FindChild(transform, "SpeedControls").gameObject : null;
            Transform tables = UiLookup.FindChild(transform, "TopBar/MiniGameButton");
            _tablesButtonObject = tables != null ? tables.gameObject : null;

            TextMeshProUGUI[] all = GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < all.Length; i++) UiFontRegistry.ApplyBody(all[i]);
        }
    }
}
