using System.Text;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Sokak gecesi paneli: dört sokak oyunu (Hi-Lo, zar, üç kâğıt, yüksek
    /// kart), bahis, klavye ile hile zamanlama çubuğu (D-08: refleks yalnızca
    /// klavye, fare bu ekranda devre dışı). El hesabı StreetNightController'a,
    /// gece kapanışı NightController'a (autosave + harita kapısı) delege edilir.
    /// Yakalanma ara sahnesi siyah bantlı kısa uyarıdır (D-20, şiddetsiz).
    /// </summary>
    public class StreetPlayPanel : MonoBehaviour
    {
        private GameSession _session;
        private StreetNightController _streetController;
        private NightController _nightController;
        private ReflexKeyboardView _reflexView;
        private KeyboardReflexInputAdapter _keyboardAdapter;

        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _cashText;
        private TextMeshProUGUI _tableText;
        private TextMeshProUGUI _resultText;
        private TMP_InputField _betInput;
        private Transform _actionsRoot;

        private GameKind _selectedKind = GameKind.HiLo;
        private IMiniGameSession _activeSession;
        private int _activeBet;

        public IMiniGameSession ActiveSession { get { return _activeSession; } }
        public GameKind SelectedKind { get { return _selectedKind; } }

        public void Bind(GameSession session, StreetNightController streetController,
            NightController nightController, ReflexKeyboardView reflexView,
            KeyboardReflexInputAdapter keyboardAdapter)
        {
            Unsubscribe();
            _session = session;
            _streetController = streetController;
            _nightController = nightController;
            _reflexView = reflexView;
            _keyboardAdapter = keyboardAdapter;
            Subscribe();
            RefreshCash();
        }

        private void Awake()
        {
            _titleText = UiLookup.FindText(transform, "TitleText");
            _cashText = UiLookup.FindText(transform, "CashText");
            _tableText = UiLookup.FindText(transform, "TableText");
            _resultText = UiLookup.FindText(transform, "ResultText");
            _betInput = UiLookup.FindInput(transform, "BetInput");
            _actionsRoot = UiLookup.FindChild(transform, "ActionsRoot");
            UiFontRegistry.ApplyTitle(_titleText);

            UiLookup.FindButton(transform, "GameHiLoButton", delegate { SelectKind(GameKind.HiLo); });
            UiLookup.FindButton(transform, "GameCrapsButton", delegate { SelectKind(GameKind.StreetCraps); });
            UiLookup.FindButton(transform, "GameShellButton", delegate { SelectKind(GameKind.ShellGame); });
            UiLookup.FindButton(transform, "GameHighCardButton", delegate { SelectKind(GameKind.HighCard); });
            UiLookup.FindButton(transform, "StartHandButton", OnStartHandClicked);
            UiLookup.FindButton(transform, "CheatButton", OnCheatClicked);
            UiLookup.FindButton(transform, "EndNightButton", OnEndNightClicked);
            UiLookup.FindButton(transform, "CaughtPanel/CaughtContinueButton", delegate
            {
                AudioManager.Click();
                UiLookup.SetActive(transform, "CaughtPanel", false);
                _activeSession = null;
                RefreshTableIdle();
            });

            if (_reflexView == null) _reflexView = GetComponentInChildren<ReflexKeyboardView>();
            if (_keyboardAdapter == null) _keyboardAdapter = GetComponentInChildren<KeyboardReflexInputAdapter>();
            if (_session == null) _session = GameSession.Instance;
            Subscribe();
            RefreshCash();
            RefreshTableIdle();
        }

        private void Start()
        {
            // Sokak gecesi sahne girisinde baslar; acilis hicbir yonden
            // (bootstrap/controller Awake) gelmemisse burada telafi edilir.
            // OpenNight idempotenttir, acik geceyi resetlemez.
            if (_nightController != null) _nightController.OpenNight();
            RefreshCash();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void Subscribe()
        {
            if (_streetController != null)
            {
                _streetController.CaughtCutsceneRequested -= OnCaught;
                _streetController.CaughtCutsceneRequested += OnCaught;
                _streetController.ToastRequested -= OnManagerToast;
                _streetController.ToastRequested += OnManagerToast;
            }
            if (_reflexView != null)
            {
                _reflexView.ChallengeCompleted -= OnReflexCompleted;
                _reflexView.ChallengeCompleted += OnReflexCompleted;
            }
            if (_session != null)
            {
                _session.StateChanged -= RefreshCash;
                _session.StateChanged += RefreshCash;
            }
        }

        private void Unsubscribe()
        {
            if (_streetController != null)
            {
                _streetController.CaughtCutsceneRequested -= OnCaught;
                _streetController.ToastRequested -= OnManagerToast;
            }
            if (_reflexView != null) _reflexView.ChallengeCompleted -= OnReflexCompleted;
            if (_session != null) _session.StateChanged -= RefreshCash;
        }

        private void SelectKind(GameKind kind)
        {
            AudioManager.Click();
            _selectedKind = kind;
            UiLookup.SetText(_titleText, "Street games — " + kind);
            if (_betInput != null && string.IsNullOrEmpty(_betInput.text)) _betInput.text = "20";
        }

        private void OnStartHandClicked()
        {
            AudioManager.Click();
            if (_streetController == null) { Toast("Street controller is not ready."); return; }
            int bet = ParseBet();
            string reason;
            IMiniGameSession session;
            if (!_streetController.TryStartSession(_selectedKind, bet, out session, out reason))
            {
                Toast("Cannot play: " + ReasonText(reason));
                return;
            }
            _activeSession = session;
            _activeBet = bet;
            UiLookup.SetText(_resultText, "");
            PlayStartSound(_selectedKind);
            RefreshTable();
        }

        private void OnCheatClicked()
        {
            if (_activeSession == null)
            {
                Toast("Start a hand first, then cheat.");
                return;
            }
            if (_reflexView == null || _keyboardAdapter == null)
            {
                Toast("Keyboard challenge is not ready.");
                return;
            }
            GameState state = _session != null ? _session.State : null;
            int cheatSkill = state != null ? state.Player.CheatSkill : 1;
            ReflexChallengeConfig config = StreetGameRules.BuildReflexConfig(_selectedKind, cheatSkill);
            var challenge = new ReflexChallengeSession();
            _reflexView.Configure(challenge, _keyboardAdapter, config);
            _reflexView.StartChallenge();
            Toast("Watch the marker — press Space in the zone.");
        }

        private void OnReflexCompleted(ReflexResult result)
        {
            if (_streetController == null || _activeSession == null || result == null) return;
            StreetCheatResolution resolution = _streetController.ApplyCheat(
                _selectedKind, _activeBet, result.Quality, 0.5f);
            if (resolution == null) return;

            if (resolution.Caught)
            {
                UiLookup.SetText(_resultText, "Caught cheating!");
                return;
            }

            string suffix = result.Grade.ToString();
            UiLookup.SetText(_resultText, "Cheat landed (" + suffix + ").");
            FinishHandWithBestAction();
            RefreshCash();
        }

        private void FinishHandWithBestAction()
        {
            if (_streetController == null || _activeSession == null) return;
            MiniGameAction chosen = null;
            var actions = _activeSession.AvailableActions;
            if (actions != null)
            {
                for (int i = 0; i < actions.Count; i++)
                {
                    if (actions[i] != null && actions[i].Enabled && actions[i].ActionId == "cashout")
                    {
                        chosen = new MiniGameAction { ActionId = "cashout" };
                        break;
                    }
                }
                if (chosen == null)
                {
                    for (int i = 0; i < actions.Count; i++)
                    {
                        if (actions[i] != null && actions[i].Enabled && !actions[i].RequiresKeyboard)
                        {
                            chosen = new MiniGameAction { ActionId = actions[i].ActionId };
                            break;
                        }
                    }
                }
            }
            if (chosen == null) return;
            MiniGameRoundResult result = _streetController.ResolveStreetHand(_selectedKind, _activeSession, chosen);
            ShowHandResult(result);
        }

        private void RefreshTable()
        {
            UiLookup.ClearChildren(_actionsRoot);
            if (_activeSession == null) { RefreshTableIdle(); return; }
            var builder = new StringBuilder();
            builder.Append(_activeSession.Kind).Append(" · bet ")
                .Append(HudTextFormatter.FormatCash(_activeSession.Bet));
            if (_activeSession.CurrentMultiplier > 0f)
            {
                builder.Append(" · x").Append(_activeSession.CurrentMultiplier.ToString("0.00"));
            }
            UiLookup.SetText(_tableText, builder.ToString());

            var actions = _activeSession.AvailableActions;
            if (actions != null)
            {
                for (int i = 0; i < actions.Count; i++)
                {
                    MiniGameActionDefinition action = actions[i];
                    if (action == null || !action.Enabled) continue;
                    string actionId = action.ActionId;
                    string label = string.IsNullOrEmpty(action.LabelEn) ? actionId : action.LabelEn;
                    if (action.RequiresKeyboard) label += " [keyboard]";
                    UiLookup.CreateListButton(_actionsRoot, label, delegate
                    {
                        AudioManager.Click();
                        Act(actionId, action.RequiresKeyboard);
                    }, null);
                }
            }
        }

        private void Act(string actionId, bool requiresKeyboard)
        {
            if (_streetController == null || _activeSession == null) return;
            if (requiresKeyboard)
            {
                Toast("Use the keyboard challenge (Cheat) for timing actions.");
                return;
            }
            MiniGameRoundResult result = _streetController.ResolveStreetHand(
                _selectedKind, _activeSession, new MiniGameAction { ActionId = actionId });
            if (result != null) ShowHandResult(result);
            else RefreshTable();
            RefreshCash();
        }

        private void ShowHandResult(MiniGameRoundResult result)
        {
            if (result == null) return;
            UiLookup.SetText(_resultText,
                "Result: " + result.Outcome
                + " · payout " + HudTextFormatter.FormatCash(result.GrossPayout)
                + " · net " + HudTextFormatter.FormatSignedCash(result.NetProfit));
            if (result.NetProfit > 0 && AudioManager.Instance != null) AudioManager.Instance.PlayChip();
            _activeSession = null;
            UiLookup.ClearChildren(_actionsRoot);
        }

        private void OnCaught(string code)
        {
            UiLookup.SetActive(transform, "CaughtPanel", true);
            UiLookup.SetText(_resultText, "Caught!");
            _activeSession = null;
            RefreshCash();
        }

        private void OnEndNightClicked()
        {
            AudioManager.Click();
            if (_streetController == null || _nightController == null) return;
            StreetNightReport report = _streetController.CompleteNight();
            if (report == null) { Toast("Nothing to close out."); return; }
            _nightController.CompleteStreetNight(report);
        }

        private void RefreshCash()
        {
            GameState state = _session != null ? _session.State : null;
            if (state == null) return;
            UiLookup.SetText(_cashText, "Cash " + HudTextFormatter.FormatCash(state.Resources.Cash)
                + " · night " + state.NightNumber
                + " · hands " + state.Street.HandsPlayedTonight);
        }

        private void RefreshTableIdle()
        {
            UiLookup.SetText(_tableText, "Pick a street game, set a bet, start a hand.\n"
                + "Cheating is keyboard-only (Space timing).");
        }

        private int ParseBet()
        {
            if (_betInput == null) return 20;
            int bet;
            return int.TryParse(_betInput.text, out bet) && bet > 0 ? bet : 20;
        }

        private void PlayStartSound(GameKind kind)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null) return;
            switch (kind)
            {
                case GameKind.StreetCraps: audio.PlayDice(); break;
                case GameKind.ShellGame: audio.PlayChip(); break;
                default: audio.PlayCard(); break;
            }
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }

        private void OnManagerToast(string message)
        {
            Toast(message);
        }

        private static string ReasonText(string reasonCode)
        {
            switch (reasonCode)
            {
                case "game_closed_tonight": return "that spot is closed tonight.";
                case "hand_limit_reached": return "hand limit reached here tonight.";
                case "bet_below_minimum": return "minimum bet is $10.";
                case "bet_above_limit": return "bet above your street limit.";
                case "session_unavailable": return "game unavailable.";
                default: return reasonCode ?? "unavailable.";
            }
        }
    }
}
