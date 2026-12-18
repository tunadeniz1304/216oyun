using System;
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
    /// Sokak gecesi sahnesi sunucusu (H-03…H-09): tam ekran sokak üstünde dört
    /// tıklanabilir oyun noktası; tıklayınca ortalanmış görsel mini masa açılır.
    /// Bahis fiş rayıyla seçilir (serbest sayı kutusu yok, H-08); Hi-Lo'da
    /// olasılık/çarpan/cash-out tutarı gösterilir (H-09); barbut tahmini
    /// aksiyona gömülür (H-06); üç kâğıtta hile dizisi ekranda belirir (H-07).
    /// Hile refleksi yalnızca klavyedir (D-08) ve zamanlama çubuğu masada
    /// çizilir (H-04); başarılı hile eli gerçekten kilitler (H-05).
    /// El hesabı StreetNightController'a, gece kapanışı NightController'a delege.
    /// </summary>
    public class StreetPlayPanel : MonoBehaviour
    {
        private GameSession _session;
        private StreetNightController _streetController;
        private NightController _nightController;
        private ReflexKeyboardView _reflexView;
        private KeyboardReflexInputAdapter _keyboardAdapter;

        private StreetSceneController _sceneController;
        private StreetMiniTableView _tableView;
        private StreetTimingBarView _timingView;
        private TextMeshProUGUI _nightText;
        private TextMeshProUGUI _nightCashText;
        private Transform _actionsRoot;

        private GameKind _selectedKind = GameKind.HiLo;
        private IMiniGameSession _activeSession;
        private int _activeBet;
        private int _bet = StreetGameRules.MinBet;
        private string _pendingCrapsGuess = "";
        private bool _externalPauseHeld;
        private HudController _hudForModalDim;
        // Başarılı hile bu el adımının sonucunu kilitledi; adım çözülene dek
        // ikinci hile kapalıdır (aynı elde sayaç/beceri kasılamaz).
        private bool _cheatLockActive;

        // Öğretici köprüsü (UX-D): olay tabanlı sokak adımları bu yayından beslenir.
        public event Action<GameKind> SpotSelected;
        public event Action<int> BetPlaced;
        public event Action CheatAttempted;

        public IMiniGameSession ActiveSession { get { return _activeSession; } }
        public GameKind SelectedKind { get { return _selectedKind; } }

        /// <summary>Fiş rayında seçili bahis (sonraki el için; duman sürücüsü/test erişimi).</summary>
        public int SelectedBet { get { return _bet; } }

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
            if (_timingView != null && _reflexView != null) _timingView.Configure(_reflexView);
            Subscribe();
            RefreshCash();
            RefreshSpots();
        }

        private void Awake()
        {
            _sceneController = GetComponentInChildren<StreetSceneController>(true);
            _tableView = GetComponentInChildren<StreetMiniTableView>(true);
            _timingView = GetComponentInChildren<StreetTimingBarView>(true);
            _nightText = UiLookup.FindText(transform, "NightPanel/NightText");
            _nightCashText = UiLookup.FindText(transform, "NightPanel/NightCashText");
            _actionsRoot = UiLookup.FindChild(transform, "TablePanel/ActionsRoot");
            if (_actionsRoot == null) _actionsRoot = UiLookup.FindChild(transform, "ActionsRoot");

            UiLookup.FindButton(transform, "NightPanel/EndNightButton", OnEndNightClicked);
            UiLookup.FindButton(transform, "TablePanel/CloseButton", OnCloseTableClicked);
            UiLookup.FindButton(transform, "TablePanel/StartHandButton", OnStartHandClicked);
            UiLookup.FindButton(transform, "TablePanel/CheatButton", OnCheatClicked);
            UiLookup.FindButton(transform, "CaughtPanel/CaughtContinueButton", delegate
            {
                AudioManager.Click();
                UiLookup.SetActive(transform, "CaughtPanel", false);
                RefreshSpots();
                RefreshCash();
            });

            UiLookup.FindButton(transform, "TablePanel/BetMinusButton", delegate { ChangeBet(StreetBetChips.StepDown(_bet, MinBetNow(), MaxBetNow())); });
            UiLookup.FindButton(transform, "TablePanel/BetPlusButton", delegate { ChangeBet(StreetBetChips.StepUp(_bet, MinBetNow(), MaxBetNow())); });
            UiLookup.FindButton(transform, "TablePanel/Chip10Button", delegate { ChangeBet(StreetBetChips.AddChip(_bet, 10, MinBetNow(), MaxBetNow())); });
            UiLookup.FindButton(transform, "TablePanel/Chip25Button", delegate { ChangeBet(StreetBetChips.AddChip(_bet, 25, MinBetNow(), MaxBetNow())); });
            UiLookup.FindButton(transform, "TablePanel/Chip50Button", delegate { ChangeBet(StreetBetChips.AddChip(_bet, 50, MinBetNow(), MaxBetNow())); });
            UiLookup.FindButton(transform, "TablePanel/Chip100Button", delegate { ChangeBet(StreetBetChips.AddChip(_bet, 100, MinBetNow(), MaxBetNow())); });
            UiLookup.FindButton(transform, "TablePanel/Chip500Button", delegate { ChangeBet(StreetBetChips.AddChip(_bet, 500, MinBetNow(), MaxBetNow())); });

            if (_sceneController != null) _sceneController.SpotClicked += OnSpotClicked;
            if (_tableView != null)
            {
                _tableView.CrapsGuessSelected += OnCrapsGuessSelected;
                _tableView.CupClicked += OnCupClicked;
                _tableView.ChipSelected += ChangeBet;
            }

            if (_reflexView == null) _reflexView = GetComponentInChildren<ReflexKeyboardView>();
            if (_keyboardAdapter == null) _keyboardAdapter = GetComponentInChildren<KeyboardReflexInputAdapter>();
            if (_timingView != null && _reflexView != null) _timingView.Configure(_reflexView);
            if (_session == null) _session = GameSession.Instance;
            if (_tableView != null) _tableView.Hide();
            Subscribe();
            RefreshCash();
        }

        private void Start()
        {
            RefreshCash();
            RefreshSpots();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            CancelChallengeSilently();
            SetHudModalDim(false);
        }

        /// <summary>HCI18-10: mini masa modalı açıkken dış HUD/Objectives/araç çubuğu dim + kilisiz.</summary>
        private void SetHudModalDim(bool dimmed)
        {
            if (dimmed && _hudForModalDim == null)
                _hudForModalDim = FindAnyObjectByType<HudController>(FindObjectsInactive.Include);
            if (_hudForModalDim != null) _hudForModalDim.SetStreetModalDim(dimmed);
        }

        private void Subscribe()
        {
            if (_streetController != null)
            {
                _streetController.CaughtCutsceneRequested -= OnCaught;
                _streetController.CaughtCutsceneRequested += OnCaught;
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
            }
            if (_reflexView != null) _reflexView.ChallengeCompleted -= OnReflexCompleted;
            if (_session != null) _session.StateChanged -= RefreshCash;
        }

        // ------------------------------------------------------------ Noktalar

        private void OnSpotClicked(GameKind kind)
        {
            GameState state = CurrentState();
            if (state != null && StreetNightCalculator.IsGameClosed(state, kind))
            {
                Toast(StreetSceneController.GetDisplayName(kind) + " is closed tonight.");
                return;
            }
            AudioManager.Click();
            _selectedKind = kind;
            _pendingCrapsGuess = "";
            _bet = StreetBetChips.Clamp(_bet, MinBetNow(), MaxBetNow());
            if (_tableView != null)
            {
                _tableView.ShowFor(kind, StreetSceneController.GetDisplayName(kind));
                _tableView.SetCrapsGuess("");
                _tableView.SetCupMark(-1);
            }
            SetHudModalDim(true);
            RefreshTableIdle();
            RefreshSpots();
            if (SpotSelected != null) SpotSelected(kind);
        }

        private void OnCloseTableClicked()
        {
            if (_reflexView != null && _reflexView.IsRunning) CancelChallengeSilently();
            if (_activeSession != null && _activeSession.State == MiniGameSessionState.AwaitingAction)
            {
                Toast("Finish this hand first — or cheat your way out of it.");
                return;
            }
            AudioManager.Click();
            CloseTableModal();
        }

        /// <summary>
        /// Açık mini masa modalını ve el durumunu kapatır. END NIGHT öncesi de
        /// çağrılır: açık masa kökü modal koordinatöründe raporu kuyruğa sokup
        /// gece raporunu geciktirmesin (QA r18).
        /// </summary>
        private void CloseTableModal()
        {
            _activeSession = null;
            _cheatLockActive = false;
            _pendingCrapsGuess = "";
            if (_tableView != null) _tableView.Hide();
            SetHudModalDim(false);
        }

        // ------------------------------------------------------------ Bahis

        private BalanceConfigData BalanceNow()
        {
            if (_session != null && _session.Catalog != null && _session.Catalog.Balance != null)
                return _session.Catalog.Balance;
            return new BalanceConfigData();
        }

        private int MinBetNow()
        {
            BalanceConfigData balance = BalanceNow();
            return balance.StreetBetMin > 0 ? balance.StreetBetMin : StreetGameRules.MinBet;
        }

        private int MaxBetNow()
        {
            GameState state = CurrentState();
            if (_streetController != null && _streetController.Flow != null && state != null)
            {
                // Tavan GetMaxBet'tir (kasa oranı dahil); 0 ise de kural tavanına
                // geri düşülmez, fiş rayı ve başlangıç kapısı aynı tavanı görür.
                return _streetController.Flow.GetMaxBet(state);
            }
            int cool = state != null && state.Player != null && state.Player.Attributes != null
                ? state.Player.Attributes.Cool : 1;
            return StreetGameRules.GetMaxBet(cool);
        }

        private void ChangeBet(int newBet)
        {
            if (_activeSession != null && _activeSession.State == MiniGameSessionState.AwaitingAction) return;
            _bet = StreetBetChips.Clamp(newBet, MinBetNow(), MaxBetNow());
            RefreshBetRail();
        }

        private void RefreshBetRail()
        {
            GameState state = CurrentState();
            int cash = state != null ? state.Resources.Cash : 0;
            bool handActive = _activeSession != null
                && _activeSession.State == MiniGameSessionState.AwaitingAction;
            int min = MinBetNow();
            int max = MaxBetNow();
            if (!handActive) _bet = StreetBetChips.Clamp(_bet, min, max);
            int cheatSkill = state != null && state.Player != null ? state.Player.CheatSkill : 1;
            float risk;
            string band = StreetSceneController.CatchRiskBand(_selectedKind, _bet, cheatSkill, out risk);
            if (_tableView != null)
            {
                _tableView.SetInfoText(FormatInfoText(_selectedKind, min, max, band, risk));
                // HCI18-11: el açıkken START HAND pasif ve etiketi "HAND IN PROGRESS"
                // (parlak yeşil kalıp yanlışlıkla tıklanabilir sanılmasın).
                string block = handActive
                    ? StreetMiniTableView.HandInProgressLabel
                    : (_streetController != null ? _streetController.HandBlockReason(_selectedKind) : "");
                _tableView.SetStartHandBlocked(BlockedStartLabel(block));
                _tableView.SetBetInfo(_bet, min, max, cash, !handActive);
            }
        }

        /// <summary>HCI-R11-04: High Card'da As yüksektir; Hi-Lo'nun "Ace is low" kuralından farkı info satırında yazar.</summary>
        public const string HighCardAceHint = "Ace is high";

        /// <summary>Mini masa üst bilgi satırı (saf, test edilebilir). High Card'da As kuralını açıkça ekler.</summary>
        public static string FormatInfoText(GameKind kind, int minBet, int maxBet, string riskBand, float risk)
        {
            string text = StreetSceneController.GetDisplayName(kind)
                + " · bet $" + minBet + "–$" + maxBet
                + " · catch risk " + riskBand + " (~" + Mathf.RoundToInt(risk * 100f) + "%)";
            if (kind == GameKind.HighCard) text += " · " + HighCardAceHint;
            return text;
        }

        /// <summary>Kilitli START HAND düğmesinin üzerinde okunan kısa neden.</summary>
        public static string BlockedStartLabel(string reasonCode)
        {
            switch (reasonCode)
            {
                case "hand_limit_reached": return StreetGameRules.MaxHandsPerGamePerNight + "/"
                    + StreetGameRules.MaxHandsPerGamePerNight + " HANDS PLAYED";
                case "night_hand_limit_reached": return "NO HANDS LEFT";
                case "game_closed_tonight": return "CLOSED TONIGHT";
                case StreetMiniTableView.HandInProgressLabel: return StreetMiniTableView.HandInProgressLabel;
                default: return "";
            }
        }

        // ------------------------------------------------------------ El akışı

        private void OnStartHandClicked()
        {
            if (_activeSession != null && _activeSession.State == MiniGameSessionState.AwaitingAction)
            {
                // Buton pasifken normalde buraya gelinmez; programatik çağrıda da sessiz yutma.
                Toast("Finish this hand first — or cheat your way out of it.");
                return;
            }
            AudioManager.Click();
            if (_streetController == null) { Toast("This table isn't ready yet — try again in a moment."); return; }
            int bet = StreetBetChips.Clamp(_bet, MinBetNow(), MaxBetNow());
            string reason;
            IMiniGameSession session;
            if (!_streetController.TryStartSession(_selectedKind, bet, out session, out reason))
            {
                // Masa modalı açıkken toast gizlenir (FIX-17); neden masanın sonuç şeridinde okunur.
                if (_tableView != null) _tableView.SetResult("Cannot play: " + ReasonText(reason), false);
                else Toast("Cannot play: " + ReasonText(reason));
                RefreshBetRail();
                return;
            }
            _activeSession = session;
            _activeBet = bet;
            _bet = bet;
            _cheatLockActive = false;
            // Barbutta el açılmadan seçilen Under/Over korunur (seçim → START HAND → zar).
            if (_selectedKind != GameKind.StreetCraps) _pendingCrapsGuess = "";
            if (_tableView != null)
            {
                _tableView.SetResult("", true);
                _tableView.SetCrapsGuess(_pendingCrapsGuess);
                _tableView.SetCupMark(-1);
                if (_selectedKind == GameKind.ShellGame)
                {
                    _tableView.StartShuffle();
                    _tableView.SetCupsPlayable(true);
                }
                if (_selectedKind == GameKind.HighCard) _tableView.SetCupsPlayable(false);
            }
            PlayStartSound(_selectedKind);
            RefreshTable();
            RefreshCash();
            RefreshSpots();
            if (BetPlaced != null) BetPlaced(bet);
        }

        private void RefreshTableIdle()
        {
            if (_tableView != null)
            {
                _tableView.SetCheatHint(CheatHintText(_selectedKind, CheatSkillNow()));
                if (_selectedKind == GameKind.ShellGame) _tableView.SetCupsPlayable(false);
            }
            RefreshBetRail();
            ClearActions();
            SetCheatButtonEnabled(false);
            if (_selectedKind == GameKind.HiLo && _tableView != null)
                _tableView.SetHiLoCards(null, "", _tableView.CardBackSprite, "Next card", "");
            if (_selectedKind == GameKind.StreetCraps && _tableView != null)
            {
                _tableView.HideDiceFaces(CrapsPrompt(_pendingCrapsGuess, false));
                _tableView.SetCrapsGuess(_pendingCrapsGuess);
            }
            if (_selectedKind == GameKind.HighCard && _tableView != null)
                _tableView.SetHighCards(null, "", _tableView.CardBackSprite, "");
        }

        private void RefreshTable()
        {
            RefreshBetRail();
            if (_activeSession == null) { RefreshTableIdle(); return; }
            ClearActions();
            bool challengeRunning = _reflexView != null && _reflexView.IsRunning;
            if (_actionsRoot != null) _actionsRoot.gameObject.SetActive(!challengeRunning);
            SetCheatButtonEnabled(_activeSession.State == MiniGameSessionState.AwaitingAction
                && !challengeRunning && !_cheatLockActive);

            switch (_selectedKind)
            {
                case GameKind.HiLo: RefreshHiLoTable(); break;
                case GameKind.StreetCraps: RefreshCrapsTable(); break;
                case GameKind.ShellGame: RefreshShellTable(); break;
                case GameKind.HighCard: RefreshHighCardTable(); break;
            }
        }

        private void RefreshHiLoTable()
        {
            HiLoSession hiLo = StreetCheatEffects.UnwrapHiLo(_activeSession);
            if (hiLo == null || _tableView == null) return;
            HiLoProbabilities probs = hiLo.CurrentProbabilities;
            string openLabel = StreetMiniTableView.CardLabel(hiLo.CurrentCard);
            Sprite nextSprite = _tableView.CardBackSprite;
            string nextLabel = "Next card";
            if (hiLo.RiggedNextCard.HasValue)
            {
                nextSprite = _tableView.GetCardSprite(hiLo.RiggedNextCard.Value);
                nextLabel = "Peeked: " + StreetMiniTableView.CardLabel(hiLo.RiggedNextCard.Value);
            }
            int cashOut = _activeSession.GetCashOutAmount();
            _tableView.SetHiLoCards(
                _tableView.GetCardSprite(hiLo.CurrentCard), openLabel,
                nextSprite, nextLabel,
                HudTextFormatter.FormatPot(_activeSession.CurrentMultiplier)
                + (hiLo.CorrectGuesses > 0 ? " · Cash out " + HudTextFormatter.FormatCash(cashOut)
                    : hiLo.TieLoses ? " · Ties lose" : " · Ties refund"));

            var actions = _activeSession.AvailableActions;
            if (actions == null) return;
            for (int i = 0; i < actions.Count; i++)
            {
                MiniGameActionDefinition def = actions[i];
                if (def == null || !def.Enabled) continue;
                string actionId = def.ActionId;
                bool higher = actionId == MiniGameActionIds.GuessHigh;
                bool cashingOut = actionId == MiniGameActionIds.CashOut;
                float chance = higher ? probs.PHigh : probs.PLow;
                float factor = higher ? probs.FactorHigh : probs.FactorLow;
                if (hiLo.RiggedNextCard.HasValue)
                {
                    int nextRank = hiLo.RiggedNextCard.Value.Rank;
                    bool wins = higher ? nextRank > hiLo.CurrentCard.Rank : nextRank < hiLo.CurrentCard.Rank;
                    chance = wins ? 1f : 0f;
                }
                // İmkânsız taraf hiç çizilmez: "%0 x1.00" butonu oluşmaz.
                if (!cashingOut && chance <= 0f) continue;
                string label = cashingOut ? "Cash out " + HudTextFormatter.FormatCash(cashOut)
                    : (higher ? "Higher " : "Lower ") + Percent(chance) + " "
                        + HudTextFormatter.FormatMultiplier(factor);
                Button button = UiLookup.CreateListButton(_actionsRoot, label, delegate
                {
                    AudioManager.Click();
                    Act(new MiniGameAction { ActionId = actionId });
                }, null);
                if (button != null) button.interactable = true;
            }
        }

        private void RefreshCrapsTable()
        {
            var craps = _activeSession as StreetCrapsSession;
            if (craps == null || _tableView == null) return;
            bool resolved = craps.State == MiniGameSessionState.Resolved;
            if (resolved)
            {
                _tableView.SetDiceFaces(craps.Die1, craps.Die2,
                    "Rolled " + craps.LastSum + (craps.LastSum == 7 ? " — seven!" : ""));
            }
            else
            {
                _tableView.HideDiceFaces(CrapsPrompt(_pendingCrapsGuess, true));
            }
            _tableView.SetCrapsGuess(_pendingCrapsGuess);
            if (!resolved)
            {
                string guess = _pendingCrapsGuess;
                Button roll = UiLookup.CreateListButton(_actionsRoot, "Roll dice", delegate
                {
                    AudioManager.Click();
                    MiniGameAction action = StreetCrapsSession.CreateRollAction(guess);
                    if (action == null)
                    {
                        Toast("Pick Under 7 or Over 7 first.");
                        return;
                    }
                    Act(action);
                }, null);
                if (roll != null) roll.interactable = !string.IsNullOrEmpty(guess);
            }
        }

        private void OnCrapsGuessSelected(string guess)
        {
            if (_selectedKind != GameKind.StreetCraps) return;
            // Boştaki masa "Pick under or over 7" diyor: el açılmadan yapılan seçim
            // de saklanır ve START HAND'den sonra zar düğmesi hemen hazır olur.
            AudioManager.Click();
            _pendingCrapsGuess = guess;
            if (_tableView != null) _tableView.SetCrapsGuess(guess);
            if (_activeSession != null && _activeSession.State == MiniGameSessionState.AwaitingAction)
                RefreshTable();
            else if (_tableView != null)
                _tableView.HideDiceFaces(CrapsPrompt(guess, false));
        }

        /// <summary>
        /// Barbut çuhasındaki ipucu. Boşta ve el sırasında kuralı da söyler (D-28:
        /// Under/Over 2× öder, 7 gelirse bahis tam iade), seçim yapıldıysa sıradaki
        /// adımı gösterir. HCI18-14: el açıkken de kural satırı kaybolmaz.
        /// </summary>
        public static string CrapsPrompt(string guess, bool handOpen)
        {
            string chosen = guess == StreetCrapsSession.GuessUnder ? "Under 7"
                : guess == StreetCrapsSession.GuessOver ? "Over 7" : "";
            if (handOpen)
            {
                return chosen.Length == 0
                    ? CrapsPayRule + ". Pick a side and roll!"
                    : chosen + " chosen — " + CrapsPayShortRule + ". Roll!";
            }
            return chosen.Length == 0 ? CrapsRulePrompt : chosen + " — " + CrapsPayShortRule + ". START HAND.";
        }

        public static readonly string CrapsPayRule = "Pays " + HudTextFormatter.FormatTimes(2f) + ", a 7 refunds";
        private static readonly string CrapsPayShortRule = "Pays " + HudTextFormatter.FormatTimes(2f) + ", 7 refunds";
        public static readonly string CrapsRulePrompt = "Pick under or over 7. " + CrapsPayRule + ".";

        private void RefreshShellTable()
        {
            var shell = _activeSession as ShellGameSession;
            if (shell == null || _tableView == null) return;
            if (shell.State == MiniGameSessionState.Resolved)
            {
                _tableView.RevealCup(shell.RevealedPosition);
            }
            else
            {
                _tableView.SetCupMark(shell.CheatMarkedPosition);
                _tableView.SetCupsPlayable(true);
            }
        }

        private void OnCupClicked(int index)
        {
            if (_selectedKind != GameKind.ShellGame || _activeSession == null) return;
            if (_tableView != null && _tableView.IsShuffling) return;
            AudioManager.Click();
            Act(new MiniGameAction { ActionId = ShellGameSession.ActionPickPrefix + index });
        }

        private void RefreshHighCardTable()
        {
            var high = _activeSession as HighCardSession;
            if (high == null || _tableView == null) return;
            bool resolved = high.State == MiniGameSessionState.Resolved;
            Sprite drawnSprite = resolved
                ? _tableView.GetCardSprite(new CardState(high.DrawnRank == 14 ? 1 : high.DrawnRank, Suit.Spades))
                : _tableView.CardBackSprite;
            _tableView.SetHighCards(
                _tableView.GetCardSprite(new CardState(high.PlayerRank == 14 ? 1 : high.PlayerRank, Suit.Spades)),
                "Your card: " + RankLabel(high.PlayerRank),
                drawnSprite,
                resolved ? "Drawn: " + RankLabel(high.DrawnRank) : "Drawn card");

            if (resolved) return;
            var actions = _activeSession.AvailableActions;
            if (actions == null) return;
            for (int i = 0; i < actions.Count; i++)
            {
                MiniGameActionDefinition def = actions[i];
                if (def == null || !def.Enabled) continue;
                bool guessHigh = def.ActionId == HighCardSession.ActionGuessHigh;
                float pWin = HighCardSession.WinProbability(high.PlayerRank, guessHigh);
                float mult = pWin > 0f
                    ? Mathf.Max(0f, (1f - high.ResolveHouseEdge() - HighCardSession.TieProbability) / pWin)
                    : 0f;
                string label = (guessHigh ? "Higher " : "Lower ") + Percent(pWin)
                    + " " + HudTextFormatter.FormatMultiplier(mult);
                string actionId = def.ActionId;
                UiLookup.CreateListButton(_actionsRoot, label, delegate
                {
                    AudioManager.Click();
                    Act(new MiniGameAction { ActionId = actionId });
                }, null);
            }
        }

        private void Act(MiniGameAction action)
        {
            if (_streetController == null || _activeSession == null || action == null) return;
            var chain = StreetCheatEffects.UnwrapHiLo(_activeSession);
            CardState previous = chain != null ? chain.CurrentCard : default(CardState);
            MiniGameRoundResult result;
            try
            {
                result = _streetController.ResolveStreetHand(_selectedKind, _activeSession, action);
            }
            catch (System.InvalidOperationException ex)
            {
                // COPY18-34: istisna metni oyuncuya sizmasin; ayrinti yalniz gelistirici logunda.
                Debug.LogWarning("[StreetPlayPanel] move rejected: " + ex.Message);
                Toast(PlayerErrorMessages.StreetActionUnavailable);
                RefreshTable();
                return;
            }
            if (result != null)
            {
                ShowHandResult(result, action);
                if (chain != null && _tableView != null)
                    _tableView.ShowHiLoResult(previous, chain.CurrentCard, action.ActionId);
                if (_session != null) _session.RaiseStateChanged();
            }
            else
            {
                // Hi-Lo zinciri sürüyor: kilitli kart çekildiyse hile yeni kart
                // için yeniden açılabilir; sürüyorsa (tahmin kilidi tüketmedi)
                // kapalı kalır. Yeni açık kart ve olasılıklarla tazele (H-09).
                HiLoSession hiLo = StreetCheatEffects.UnwrapHiLo(_activeSession);
                if (hiLo != null && !hiLo.RiggedNextCard.HasValue) _cheatLockActive = false;
                RefreshTable();
            }
            RefreshCash();
        }

        private void ShowHandResult(MiniGameRoundResult result, MiniGameAction action)
        {
            if (result == null) return;
            bool favourable = result.NetProfit > 0 || result.Outcome == MiniGameOutcome.CashedOut;
            bool bad = result.NetProfit < 0;
            var resolvedSession = _activeSession;
            var highResolved = resolvedSession as HighCardSession;
            string text = FormatHandResultText(result, _selectedKind, action != null ? action.ActionId : "",
                highResolved != null ? highResolved.PlayerRank : -1,
                highResolved != null ? highResolved.DrawnRank : -1);
            if (_tableView != null) _tableView.SetResult(text, !bad);
            if (favourable && AudioManager.Instance != null) AudioManager.Instance.PlayChip();

            // Görsel son durumu bir kez daha boya (zar yüzleri / çekilen kart / kupa).
            var session = _activeSession;
            _activeSession = null;
            _cheatLockActive = false;
            ClearActions();
            RefreshBetRail();
            if (session != null && _tableView != null)
            {
                var craps = session as StreetCrapsSession;
                if (craps != null)
                    _tableView.SetDiceFaces(craps.Die1, craps.Die2, "Rolled " + craps.LastSum);
                var high = session as HighCardSession;
                if (high != null)
                {
                    _tableView.SetHighCards(
                        _tableView.GetCardSprite(new CardState(high.PlayerRank == 14 ? 1 : high.PlayerRank, Suit.Spades)),
                        "Your card: " + RankLabel(high.PlayerRank),
                        _tableView.GetCardSprite(new CardState(high.DrawnRank == 14 ? 1 : high.DrawnRank, Suit.Spades)),
                        "Drawn: " + RankLabel(high.DrawnRank));
                }
                var shell = session as ShellGameSession;
                if (shell != null) _tableView.RevealCup(shell.RevealedPosition);
            }
            SetCheatButtonEnabled(false);
            RefreshSpots();
        }

        // ------------------------------------------------------------ Hile

        private void OnCheatClicked()
        {
            if (_activeSession == null || _activeSession.State != MiniGameSessionState.AwaitingAction)
            {
                Toast("Start a hand first, then cheat.");
                return;
            }
            if (_cheatLockActive)
            {
                Toast("Cheat already locked in — play this step first.");
                return;
            }
            if (_reflexView == null || _keyboardAdapter == null)
            {
                Toast("The cheat challenge isn't ready — try again.");
                return;
            }
            if (_selectedKind == GameKind.StreetCraps && string.IsNullOrEmpty(_pendingCrapsGuess))
            {
                Toast("Pick Under 7 or Over 7 first, then cheat.");
                return;
            }
            GameState state = CurrentState();
            int cheatSkill = state != null && state.Player != null ? state.Player.CheatSkill : 1;
            ReflexChallengeConfig config = StreetGameRules.BuildReflexConfig(_selectedKind, cheatSkill);
            var challenge = new ReflexChallengeSession();
            _reflexView.Configure(challenge, _keyboardAdapter, config);
            if (_timingView != null)
            {
                _timingView.Configure(_reflexView);
                _timingView.gameObject.SetActive(true);
            }
            // H-23: gece hız tuşları, klavye refleksi sürerken Space'i yutmasın.
            SetExternalPause(true);
            if (_selectedKind == GameKind.ShellGame)
            {
                // V60: ekranda gösterilen hedef dizi ile klavye meydan okuması aynı olsun.
                _reflexView.StartChallenge(ShellCheatSequence(cheatSkill));
            }
            else
            {
                _reflexView.StartChallenge();
            }
            if (_actionsRoot != null) _actionsRoot.gameObject.SetActive(false);
            SetCheatButtonEnabled(false);
            Toast(_selectedKind == GameKind.ShellGame
                ? "Type the sequence on your keyboard!"
                : "Watch the marker — press Space in the zone.");
        }

        private void OnReflexCompleted(ReflexResult result)
        {
            SetExternalPause(false);
            if (_timingView != null) _timingView.gameObject.SetActive(false);
            if (_actionsRoot != null) _actionsRoot.gameObject.SetActive(true);
            if (_streetController == null || _activeSession == null || result == null) return;
            if (CheatAttempted != null) CheatAttempted();

            // Yakalanma riski her denemede atılır; sayaç/beceri artışı ve el
            // kilidi yalnız başarılı refleksde uygulanır (H-05).
            StreetCheatResolution resolution = _streetController.ApplyCheat(
                _selectedKind, _activeBet, result.Quality, 0.5f, result.IsSuccess);
            if (resolution == null) return;

            if (resolution.Caught)
            {
                // CaughtCutsceneRequested senkron ateşlendi; panel oradan açıldı.
                // Yine de temizle: eski Higher/Lower ve START HAND pasif kalsın.
                EnterCaughtState();
                return;
            }

            if (!result.IsSuccess)
            {
                if (_tableView != null)
                    _tableView.SetResult("Cheat fizzled (" + result.Grade + ") — play it honest.",
                        CheatResultFavourable(false));
                RefreshTable();
                return;
            }

            string hintCode;
            bool applied = StreetCheatEffects.TryApplyCheatEffect(
                _activeSession, _selectedKind, PendingGuessNow(), out hintCode);
            if (applied) _cheatLockActive = true;
            if (_tableView != null)
            {
                _tableView.SetResult(applied
                    ? "Cheat landed (" + result.Grade + "). " + HintText(hintCode)
                    : "Cheat landed (" + result.Grade + "), but the deck would not budge.",
                    CheatResultFavourable(true));
            }
            RefreshTable();
            RefreshCash();
        }

        /// <summary>
        /// Hile şeridinin rengi: tutmayan hile kötü haberdir (kırmızı). Eskiden yeşil
        /// "iyi sonuç" rengiyle yazılıyor, Hi-Lo'da açık karta kazanan kart parlaması
        /// veriyordu.
        /// </summary>
        public static bool CheatResultFavourable(bool reflexSucceeded)
        {
            return reflexSucceeded;
        }

        private string PendingGuessNow()
        {
            if (_selectedKind == GameKind.StreetCraps) return _pendingCrapsGuess;
            return "";
        }

        private void CancelChallengeSilently()
        {
            if (_reflexView != null && _reflexView.IsRunning) _reflexView.CancelChallenge();
            SetExternalPause(false);
            if (_timingView != null) _timingView.gameObject.SetActive(false);
            if (_actionsRoot != null) _actionsRoot.gameObject.SetActive(true);
        }

        private void SetExternalPause(bool paused)
        {
            if (paused == _externalPauseHeld) return;
            _externalPauseHeld = paused;
            if (_nightController != null) _nightController.SetExternalPause(paused);
        }

        // ------------------------------------------------------------ Yakalanma / gece

        private void OnCaught(string code)
        {
            EnterCaughtState();
        }

        /// <summary>
        /// Yakalanma durumu: aktif el kapanır, seçim butonları temizlenir, START HAND
        /// ve CHEAT pasifleşir; ceza paneli (CaughtPanel) ve ceza satırı gösterilir.
        /// </summary>
        private void EnterCaughtState()
        {
            _activeSession = null;
            _cheatLockActive = false;
            _pendingCrapsGuess = "";
            ClearActions();
            if (_actionsRoot != null) _actionsRoot.gameObject.SetActive(true);
            RefreshTableIdle();
            SetCheatButtonEnabled(false);
            if (_tableView != null)
            {
                _tableView.SetCupsPlayable(false);
                _tableView.SetShellPrompt(StreetMiniTableView.ShellCaughtPrompt);
                _tableView.SetResult(CaughtPenaltyMessage(), false);
            }
            UiLookup.SetActive(transform, "CaughtPanel", true);
            RefreshSpots();
            if (_session != null) _session.RaiseStateChanged();
            else RefreshCash();
        }

        private string CaughtPenaltyMessage()
        {
            int penalty = _streetController != null && _streetController.Flow != null
                ? _streetController.Flow.LastCaughtPenalty : 0;
            return CaughtMessage(StreetSceneController.GetDisplayName(_selectedKind), penalty);
        }

        public static string CaughtMessage(string displayName, int penalty)
        {
            string name = string.IsNullOrEmpty(displayName) ? "This corner" : displayName;
            return penalty > 0
                ? "Caught cheating! Penalty $" + penalty + " — " + name + " is closed tonight."
                : "Caught cheating! " + name + " is closed tonight.";
        }

        private void OnEndNightClicked()
        {
            AudioManager.Click();
            if (_streetController == null || _nightController == null) return;
            if (_activeSession != null && _activeSession.State == MiniGameSessionState.AwaitingAction)
            {
                Toast("Finish this hand before ending the night.");
                return;
            }
            CancelChallengeSilently();
            // Açık masa / yakalanma kartı gece raporunu modal kuyruğunda bekletmesin.
            if (_tableView != null && _tableView.IsTableOpen) CloseTableModal();
            UiLookup.SetActive(transform, "CaughtPanel", false);
            StreetNightReport report = _streetController.CompleteNight();
            if (report == null) { Toast("There's nothing to close out tonight."); return; }
            _nightController.CompleteStreetNight(report);
        }

        private void RefreshCash()
        {
            GameState state = CurrentState();
            if (state == null) return;
            BalanceConfigData balance = BalanceNow();
            int totalHands = balance.StreetHandsPerNight > 0 ? balance.StreetHandsPerNight : 12;
            int handsLeft = Mathf.Max(0, totalHands - state.Street.HandsPlayedTonight);
            UiLookup.SetText(_nightText,
                "Night " + state.NightNumber + " · Hands left " + handsLeft + "/" + totalHands);
            UiLookup.SetText(_nightCashText,
                FormatNightCashLine(state.Resources.Cash, state.Street.HandsPlayedTonight));
            RefreshBetRail();
        }

        /// <summary>Alt gece paneli kasa satırı; üst HUD ile aynı state ve biçimi kullanır (V55).</summary>
        public static string FormatNightCashLine(int cash, int handsTonight)
        {
            return "Cash " + HudTextFormatter.FormatCash(cash)
                + " · hands tonight " + handsTonight;
        }

        private void RefreshSpots()
        {
            if (_sceneController == null) return;
            GameState state = CurrentState();
            int cheatSkill = state != null && state.Player != null ? state.Player.CheatSkill : 1;
            _sceneController.RefreshSpots(state,
                _streetController != null ? _streetController.Flow : null, BalanceNow(), cheatSkill);
        }

        // ------------------------------------------------------------ Yardımcılar

        private GameState CurrentState()
        {
            return _session != null ? _session.State : null;
        }

        private void ClearActions()
        {
            if (_actionsRoot != null) UiLookup.ClearChildren(_actionsRoot);
        }

        private void SetCheatButtonEnabled(bool enabled)
        {
            Button button = UiLookup.FindComponent<Button>(transform, "TablePanel/CheatButton");
            if (button != null) button.interactable = enabled;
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

        /// <summary>
        /// R6-05 / HCI18-14: High Card sonuç başlığı seçilen yönü ve çekilen kartı
        /// açıkça söyler: "Higher than 7 · Drawn Jack".
        /// </summary>
        public static string HighCardResultLead(string actionId, int playerRank, int drawnRank)
        {
            if (playerRank < 2 || drawnRank < 2) return "";
            string direction = actionId == HighCardSession.ActionGuessHigh ? "Higher" : "Lower";
            return direction + " than " + RankLabel(playerRank) + " · Drawn " + RankLabel(drawnRank);
        }

        /// <summary>
        /// El sonucu satırının tek merkezi üreticisi (saf, test edilebilir): High Card
        /// yön + çekilen kart, Shell kupa/sonuç, diğerleri "Result: ...".
        /// </summary>
        public static string FormatHandResultText(MiniGameRoundResult result, GameKind kind, string actionId,
            int playerRank, int drawnRank)
        {
            if (result == null) return "";
            string outcome = OutcomeLabel(result.Outcome);
            string payout = HudTextFormatter.FormatCash(result.GrossPayout);
            string net = HudTextFormatter.FormatSignedCash(result.NetProfit);
            if (kind == GameKind.HighCard && playerRank >= 2 && drawnRank >= 2)
            {
                return HighCardResultLead(actionId, playerRank, drawnRank) + " · " + outcome
                    + " · payout " + payout + " · net " + net;
            }
            if (kind == GameKind.ShellGame)
            {
                if (result.Outcome == MiniGameOutcome.Won)
                    return "Right cup · won " + HudTextFormatter.FormatCash(result.NetProfit)
                        + " · payout " + payout + " · net " + net;
                if (result.Outcome == MiniGameOutcome.Lost)
                    return "Wrong cup · lost " + HudTextFormatter.FormatCash(-result.NetProfit)
                        + " · payout " + payout + " · net " + net;
            }
            return "Result: " + outcome + " · payout " + payout + " · net " + net;
        }

        /// <summary>El sonucu satırındaki sonuç adı; enum adı (ör. "CashedOut") oyuncuya gösterilmez.</summary>
        public static string OutcomeLabel(MiniGameOutcome outcome)
        {
            switch (outcome)
            {
                case MiniGameOutcome.Won: return "Won";
                case MiniGameOutcome.Lost: return "Lost";
                case MiniGameOutcome.Pushed: return "Push";
                case MiniGameOutcome.CashedOut: return "Cashed out";
                case MiniGameOutcome.Busted: return "Busted";
                default: return "In play";
            }
        }

        private static string Percent(float p)
        {
            return Mathf.RoundToInt(p * 100f) + "%";
        }

        private static string RankLabel(int rank2To14)
        {
            switch (rank2To14)
            {
                case 14: return "Ace";
                case 13: return "King";
                case 12: return "Queen";
                case 11: return "Jack";
                default: return rank2To14.ToString();
            }
        }

        private int CheatSkillNow()
        {
            GameState state = CurrentState();
            return state != null && state.Player != null ? state.Player.CheatSkill : 1;
        }

        /// <summary>Üç kâğıt hile hedef dizisi; ekranda gösterilen ve klavyenin beklediği aynı dizi.</summary>
        public static string ShellCheatSequence(int cheatSkill)
        {
            ReflexChallengeConfig config = StreetGameRules.BuildReflexConfig(GameKind.ShellGame, cheatSkill);
            return ReflexChallengeSession.GenerateSequence(config);
        }

        public static string CheatHintText(GameKind kind)
        {
            return CheatHintText(kind, 1);
        }

        /// <summary>HCI18-36: Shell cheat komutunun tek kaynağı (kart etiketiyle aynı eylem).</summary>
        public const string ShellCheatAction = "mark the cup";

        public static string CheatHintText(GameKind kind, int cheatSkill)
        {
            switch (kind)
            {
                case GameKind.HiLo: return "Cheat: time the bar to swap the next card in your favour.";
                case GameKind.StreetCraps: return "Cheat: stop the sweep on your call to load the dice.";
                case GameKind.ShellGame:
                    return "Cheat: type " + StreetSequenceDisplay.FormatTarget(ShellCheatSequence(cheatSkill))
                        + " to " + ShellCheatAction + ".";
                case GameKind.HighCard: return "Cheat: slap Space when the spotter blinks to load the draw.";
                default: return "Cheat: keyboard only.";
            }
        }

        private static string HintText(string hintCode)
        {
            switch (hintCode)
            {
                case StreetCheatEffects.HintHiLoHigher: return "The next card runs higher — call it.";
                case StreetCheatEffects.HintHiLoLower: return "The next card runs lower — call it.";
                case StreetCheatEffects.HintCrapsUnder: return "The dice are loaded low.";
                case StreetCheatEffects.HintCrapsOver: return "The dice are loaded high.";
                case StreetCheatEffects.HintShellMarked: return "A chalk mark rides the right cup.";
                case StreetCheatEffects.HintHighCardHigher: return "The draw runs high — guess higher.";
                case StreetCheatEffects.HintHighCardLower: return "The draw runs low — guess lower.";
                default: return "";
            }
        }

        private static string ReasonText(string reasonCode)
        {
            return PlayerErrorMessages.StreetReason(reasonCode);
        }
    }
}
