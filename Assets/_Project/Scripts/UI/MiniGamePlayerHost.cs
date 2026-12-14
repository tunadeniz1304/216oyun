using System;
using System.Collections.Generic;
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
    /// Oyuncunun masaya oturduğu mini oyun paneli (ARCH §5.2 inşa kuralı):
    /// oturum IMiniGameFactory'den alınır, WP3 View bileşenlerine bağlanır,
    /// aksiyon butonları oturumun AvailableActions listesinden üretilir.
    /// Bahis yalnızca çözülmüş elde NetProfit olarak kasaya işlenir
    /// (ara durumda bakiye negatife düşmez). Panel açıkken gece dışarıdan
    /// duraklatılır (NightController.SetExternalPause).
    ///
    /// Kart görselleri: SceneBuilder, Kenney Playing Cards sprite'larını isim
    /// anahtarlarıyla bu bileşene aktarır; sprite yoksa kart metinle gösterilir.
    /// </summary>
    public class MiniGamePlayerHost : MonoBehaviour
    {
        private GameSession _session;
        private NightController _nightController;
        private IMiniGameFactory _factory = new MiniGameFactory();

        private HiLoView _hiLoView;
        private RouletteView _rouletteView;
        private SlotView _slotView;
        private BlackjackView _blackjackView;

        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _tableText;
        private TextMeshProUGUI _resultText;
        private TextMeshProUGUI _cashText;
        private TMP_InputField _betInput;
        private TMP_InputField _rouletteBetInput;
        private Transform _actionsRoot;
        private Image _cardImage;
        private UnityEngine.UI.Button _startButton;

        [SerializeField] private Sprite[] cardSprites;
        [SerializeField] private Sprite cardBackSprite;

        private VisualMiniGameViews _visuals;
        private TextMeshProUGUI _cardLabelText;

        private IMiniGameSession _activeSession;
        private GameKind _selectedKind = GameKind.HiLo;
        private bool _settled;

        /// <summary>Dosya adı kökü (örn. "ace_of_spades") → sprite. SceneBuilder doldurur.</summary>
        public Dictionary<string, Sprite> CardSpritesByCode { get; private set; }

        public IMiniGameSession ActiveSession { get { return _activeSession; } }
        public bool IsOpen { get; private set; }

        public MiniGamePlayerHost()
        {
            CardSpritesByCode = new Dictionary<string, Sprite>();
        }

        public void Bind(GameSession session, NightController nightController,
            HiLoView hiLoView, RouletteView rouletteView, SlotView slotView, BlackjackView blackjackView)
        {
            _session = session;
            _nightController = nightController;
            _hiLoView = hiLoView;
            _rouletteView = rouletteView;
            _slotView = slotView;
            _blackjackView = blackjackView;
        }

        /// <summary>Kart arkası sprite'ı (blackjack delikli kartı için).</summary>
        public Sprite CardBackSprite { get { return cardBackSprite; } }

        /// <summary>Art/Cards anahtarlarıyla kart sprite'ı çözer (H-10 düzeltmesi).</summary>
        public Sprite ResolveCardSprite(CardState card)
        {
            return FindCardSprite(card);
        }

        /// <summary>Bahis fişi: tavan kasadır (UX-C/H-08 mekân karşılığı).</summary>
        public void OnBetChipClicked(int amount)
        {
            AudioManager.Click();
            SetBetAmount(MiniGameVisualPlanner.ApplyChip(ParseBet(), amount, MaxBet()));
        }

        /// <summary>+/− bahis adımı.</summary>
        public void OnBetStepClicked(int delta)
        {
            AudioManager.Click();
            SetBetAmount(MiniGameVisualPlanner.AdjustBet(ParseBet(), delta, MaxBet()));
        }

        private int MaxBet()
        {
            GameState state = _session != null ? _session.State : null;
            return MiniGameVisualPlanner.MaxBetForCash(state != null && state.Resources != null ? state.Resources.Cash : 0);
        }

        private void SetBetAmount(int amount)
        {
            if (_betInput != null) _betInput.text = amount.ToString();
        }

        private void MergeSerializedCardSprites()
        {
            if (CardSpritesByCode == null) CardSpritesByCode = new Dictionary<string, Sprite>();
            if (cardSprites != null)
            {
                for (int i = 0; i < cardSprites.Length; i++)
                {
                    Sprite sprite = cardSprites[i];
                    if (sprite != null && !string.IsNullOrEmpty(sprite.name))
                    {
                        CardSpritesByCode[sprite.name.ToLowerInvariant()] = sprite;
                    }
                }
            }
            if (cardBackSprite != null)
            {
                CardSpritesByCode["card_back"] = cardBackSprite;
                CardSpritesByCode["playing_card_back"] = cardBackSprite;
            }
        }

        // Görsel katman (UX-C): SceneBuilder şablonu yeni öğeleri kurar; eski
        // prefab'da eksiklerse host açılışında kodla kurulur ve ana öğeler
        // görsel şerit için kanonik konumlara alınır.
        private void EnsureVisuals()
        {
            // SceneBuilder atölye sahnesinde bileşen panelden önce eklenir;
            // öğeler henüz yokken kurulum yapma (prefab'a sahipsiz kök yazma).
            if (_tableText == null && _cardImage == null && _titleText == null) return;
            Transform panelRoot = UiLookup.FindChild(transform, "MiniGamePanel");
            if (panelRoot == null) panelRoot = transform;

            if (_cardImage != null)
            {
                PlaceTopLeft(_cardImage.rectTransform, 40f, 495f, 120f, 160f);
                EnsureCardLabel();
            }
            if (_tableText != null) PlaceTopLeft(_tableText.rectTransform, 200f, 415f, 720f, 72f);
            if (_resultText != null) PlaceTopLeft(_resultText.rectTransform, 40f, 738f, 880f, 44f);
            if (_actionsRoot != null)
            {
                var actionsRect = _actionsRoot.GetComponent<RectTransform>();
                if (actionsRect != null)
                {
                    actionsRect.anchorMin = new Vector2(0f, 1f);
                    actionsRect.anchorMax = new Vector2(1f, 1f);
                    actionsRect.offsetMin = new Vector2(200f, -730f);
                    actionsRect.offsetMax = new Vector2(-240f, -665f);
                }
            }

            _visuals = GetComponentInChildren<VisualMiniGameViews>(true);
            if (_visuals == null) _visuals = gameObject.AddComponent<VisualMiniGameViews>();
            _visuals.Bind(this);
            _visuals.EnsureElements(panelRoot);
            _visuals.ShowForKind(_selectedKind);
            RefreshCash();
        }

        private void EnsureCardLabel()
        {
            if (_cardLabelText != null || _cardImage == null) return;
            _cardLabelText = UiLookup.FindText(_cardImage.transform, "CardLabelText");
            if (_cardLabelText != null) return;
            var labelObject = new GameObject("CardLabelText", typeof(RectTransform));
            labelObject.transform.SetParent(_cardImage.transform, false);
            var rect = labelObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(6f, 6f);
            rect.offsetMax = new Vector2(-6f, -6f);
            _cardLabelText = labelObject.AddComponent<TextMeshProUGUI>();
            _cardLabelText.alignment = TextAlignmentOptions.Center;
            _cardLabelText.fontSize = 30f;
            _cardLabelText.fontSizeMax = 30f;
            _cardLabelText.fontSizeMin = 18f;
            _cardLabelText.enableAutoSizing = true;
            UiFontRegistry.ApplyBody(_cardLabelText);
        }

        private static void PlaceTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private void RefreshVisualsForCurrent()
        {
            if (_visuals == null) return;
            if (_activeSession != null)
            {
                _visuals.RefreshVisuals(_activeSession);
            }
            else
            {
                _visuals.ShowForKind(_selectedKind);
                _visuals.RefreshVisuals(null);
            }
        }

        private void Awake()
        {
            _titleText = UiLookup.FindText(transform, "TitleText");
            _tableText = UiLookup.FindText(transform, "TableText");
            _resultText = UiLookup.FindText(transform, "ResultText");
            _cashText = UiLookup.FindText(transform, "CashText");
            _betInput = UiLookup.FindInput(transform, "BetInput");
            _rouletteBetInput = UiLookup.FindInput(transform, "RouletteBetInput");
            _actionsRoot = UiLookup.FindChild(transform, "ActionsRoot");
            _cardImage = UiLookup.FindImage(transform, "CardImage");
            UiLookup.FindButton(transform, "KindHiLoButton", delegate { SelectKind(GameKind.HiLo); });
            UiLookup.FindButton(transform, "KindRouletteButton", delegate { SelectKind(GameKind.Roulette); });
            UiLookup.FindButton(transform, "KindSlotButton", delegate { SelectKind(GameKind.Slot); });
            UiLookup.FindButton(transform, "KindBlackjackButton", delegate { SelectKind(GameKind.Blackjack); });
            _startButton = UiLookup.FindButton(transform, "StartButton", OnStartClicked);
            UiLookup.FindButton(transform, "CloseButton", delegate { AudioManager.Click(); Close(); });
            _hiLoView = _hiLoView != null ? _hiLoView : GetComponentInChildren<HiLoView>();
            _rouletteView = _rouletteView != null ? _rouletteView : GetComponentInChildren<RouletteView>();
            _slotView = _slotView != null ? _slotView : GetComponentInChildren<SlotView>();
            _blackjackView = _blackjackView != null ? _blackjackView : GetComponentInChildren<BlackjackView>();
            MergeSerializedCardSprites();
            EnsureVisuals();
            gameObject.SetActive(false);
        }

        public void Open()
        {
            if (_session == null) _session = GameSession.Instance;
            // Panel Close() disinda kapanmissa (OnDisable yolu) onceki el
            // cozulmus kaldiysa bayat oturum yeni acilisi kilitlemesin.
            if (_activeSession != null && _activeSession.State == MiniGameSessionState.Resolved)
                _activeSession = null;
            gameObject.SetActive(true);
            IsOpen = true;
            _settled = false;
            if (_nightController != null) _nightController.SetExternalPause(true);
            RefreshCash();
            UiLookup.SetText(_tableText, "Pick a game and place a bet.");
            UiLookup.SetText(_resultText, "");
            UiLookup.SetText(_cardLabelText, "");
            RefreshStartVisibility();
            RefreshVisualsForCurrent();
        }

        public void Close()
        {
            gameObject.SetActive(false);
            IsOpen = false;
            _activeSession = null;
            _settled = false;
            if (_nightController != null) _nightController.SetExternalPause(false);
        }

        // Panel Close() dışında kapanırsa (sahne/baska yol) dış duraklatma
        // gece akışını kalıcı durdurmasın.
        private void OnDisable()
        {
            if (IsOpen)
            {
                IsOpen = false;
                if (_nightController != null) _nightController.SetExternalPause(false);
            }
        }

        // BUG-16: "Sit down" yalnizca el baslamamisken gorunur; el surerken ve
        // sonuc gosterilirken gizlenir (sonuc metniyle ayni anda aktif kalmaz).
        private void RefreshStartVisibility()
        {
            bool resolved = _settled || (_activeSession != null
                && _activeSession.State == MiniGameSessionState.Resolved);
            bool handActive = _activeSession != null && !resolved;
            bool showStart = !handActive && !resolved;
            if (_startButton != null) _startButton.gameObject.SetActive(showStart);
            if (_betInput != null) _betInput.interactable = showStart;
            if (_rouletteBetInput != null) _rouletteBetInput.interactable = showStart;
        }

        private void SelectKind(GameKind kind)
        {
            AudioManager.Click();
            _selectedKind = kind;
            GameDefinitionData definition;
            string name = kind.ToString();
            if (_session != null && _session.Catalog != null
                && _session.Catalog.TryGetGameByKind(kind, out definition) && definition != null
                && !string.IsNullOrEmpty(definition.DisplayNameEn))
            {
                name = definition.DisplayNameEn;
            }
            UiLookup.SetText(_titleText, name);
            UiLookup.SetActive(transform, "RouletteBetSection", kind == GameKind.Roulette);
            RefreshVisualsForCurrent();
        }

        private void OnStartClicked()
        {
            AudioManager.Click();
            GameState state = _session != null ? _session.State : null;
            if (state == null) { Toast("No active game."); return; }

            int bet = ParseBet();
            if (bet <= 0) { Toast("Enter a bet amount."); return; }
            if (bet > state.Resources.Cash)
            {
                Toast("Not enough cash for that bet.");
                return;
            }

            GameDefinitionData definition = null;
            if (_session.Catalog != null)
            {
                _session.Catalog.TryGetGameByKind(_selectedKind, out definition);
            }
            _activeSession = _factory.CreateSession(_selectedKind, definition);
            if (_activeSession == null)
            {
                Toast("This game is not available here yet.");
                return;
            }
            string variantId = "";
            float targetRtp = 0.92f;
            if (definition != null)
            {
                targetRtp = definition.DefaultRtp;
                if (definition.RuleVariants != null && definition.RuleVariants.Count > 0)
                {
                    variantId = definition.RuleVariants[0].Id;
                }
            }
            _settled = false;
            _activeSession.StartRound(bet, variantId, targetRtp, CreatePlayerRng());
            BindConcreteView(_activeSession);
            PlayStartSound(_selectedKind);
            UiLookup.SetText(_resultText, "");
            RefreshTable();
        }

        private void BindConcreteView(IMiniGameSession session)
        {
            var hiLo = session as HiLoSession;
            if (hiLo != null && _hiLoView != null) { _hiLoView.Bind(hiLo); return; }
            var roulette = session as RouletteSession;
            if (roulette != null && _rouletteView != null) { _rouletteView.Bind(roulette); return; }
            var slot = session as SlotSession;
            if (slot != null && _slotView != null) { _slotView.Bind(slot); return; }
            var blackjack = session as BlackjackSession;
            if (blackjack != null && _blackjackView != null) { _blackjackView.Bind(blackjack); }
        }

        private void RefreshTable()
        {
            UiLookup.ClearChildren(_actionsRoot);
            if (_activeSession == null)
            {
                UiLookup.SetText(_tableText, "Pick a game and place a bet.");
                RefreshStartVisibility();
                RefreshVisualsForCurrent();
                return;
            }

            UiLookup.SetText(_tableText, DescribeSession(_activeSession));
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
                    var button = UiLookup.CreateListButton(_actionsRoot, label, delegate
                    {
                        AudioManager.Click();
                        ActOnSession(actionId, action.RequiresKeyboard);
                    }, null);
                    // BUG-R2-06: bahissiz rulet spin'i pasif buton olsun.
                    if (button != null && IsRouletteSpinBlocked(actionId)) button.interactable = false;
                }
            }
            RefreshCash();
            RefreshStartVisibility();
            RefreshVisualsForCurrent();
        }

        private bool IsRouletteSpinBlocked(string actionId)
        {
            var roulette = _activeSession as RouletteSession;
            return roulette != null && actionId == MiniGameActionIds.Spin && !roulette.CanSpin(null);
        }

        private void ActOnSession(string actionId, bool requiresKeyboard)
        {
            if (_activeSession == null) return;
            if (requiresKeyboard)
            {
                Toast("This action needs the keyboard challenge.");
                return;
            }
            var action = new MiniGameAction();
            action.ActionId = actionId;
            if (actionId == "place_bet")
            {
                action.StringValue = _rouletteBetInput != null && !string.IsNullOrEmpty(_rouletteBetInput.text)
                    ? _rouletteBetInput.text.Trim() : "red";
            }
            // BUG-R2-06: bahissiz spin oturum istisnasini disari tasimaz;
            // kullaniciya toast doner ve panel tazelenir.
            if (IsRouletteSpinBlocked(actionId))
            {
                Toast("Place a roulette bet first.");
                RefreshTable();
                return;
            }
            MiniGameRoundResult result;
            try
            {
                result = _activeSession.Act(action);
            }
            catch (InvalidOperationException ex)
            {
                Toast(string.IsNullOrEmpty(ex.Message) ? "That move is not possible right now." : ex.Message);
                RefreshTable();
                return;
            }
            catch (ArgumentException ex)
            {
                Toast(string.IsNullOrEmpty(ex.Message) ? "That move is not possible right now." : ex.Message);
                RefreshTable();
                return;
            }
            BindConcreteView(_activeSession);
            if (_activeSession.State == MiniGameSessionState.Resolved)
            {
                Settle(result != null ? result : _activeSession.Result);
            }
            RefreshTable();
        }

        private void Settle(MiniGameRoundResult result)
        {
            if (result == null || _settled) return;
            _settled = true;
            GameState state = _session != null ? _session.State : null;
            if (state != null && _session.ResourceEffects != null)
            {
                _session.ResourceEffects.ApplyDelta(state, ResourceKind.Cash, result.NetProfit);
                if (result.NetProfit > state.Career.BiggestMiniGameWin)
                {
                    state.Career.BiggestMiniGameWin = result.NetProfit;
                }
                _session.RaiseStateChanged();
            }
            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                if (result.NetProfit > 0 && result.Bet > 0 && result.NetProfit >= result.Bet * 4)
                {
                    audio.PlayJackpot();
                }
                else if (result.NetProfit > 0)
                {
                    audio.PlayChip();
                }
            }
            UiLookup.SetText(_resultText,
                "Result: " + result.Outcome
                + " · payout " + HudTextFormatter.FormatCash(result.GrossPayout)
                + " · net " + HudTextFormatter.FormatSignedCash(result.NetProfit));
        }

        private string DescribeSession(IMiniGameSession session)
        {
            var builder = new StringBuilder();
            builder.Append(session.Kind).Append(" · bet ").Append(HudTextFormatter.FormatCash(session.Bet));
            var hiLo = session as HiLoSession;
            if (hiLo != null)
            {
                builder.Append("\nCard: ").Append(CardLabel(hiLo.CurrentCard))
                    .Append(" · multiplier x").Append(hiLo.CurrentMultiplier.ToString("0.00"));
                UpdateCardImage(hiLo.CurrentCard);
                return builder.ToString();
            }
            var blackjack = session as BlackjackSession;
            if (blackjack != null)
            {
                ShowCardBack();
                builder.Append("\nYou: ").Append(HandLabel(blackjack.PlayerHand))
                    .Append(" (").Append(blackjack.PlayerEvaluation.Total).Append(")");
                builder.Append("\nDealer: ").Append(blackjack.IsDealerHoleHidden
                    ? HandLabel(new List<CardState> { blackjack.DealerUpCard }) + " + ?"
                    : HandLabel(blackjack.DealerHand));
                if (!blackjack.IsDealerHoleHidden)
                {
                    builder.Append(" (").Append(blackjack.DealerEvaluation.Total).Append(")");
                }
                return builder.ToString();
            }
            var roulette = session as RouletteSession;
            if (roulette != null)
            {
                ShowCardBack();
                builder.Append("\nBet: ").Append(string.IsNullOrEmpty(roulette.CurrentBetType) ? "—" : roulette.CurrentBetType)
                    .Append(" · last pocket: ").Append(string.IsNullOrEmpty(roulette.LastPocketLabel) ? "—" : roulette.LastPocketLabel);
                return builder.ToString();
            }
            var slot = session as SlotSession;
            if (slot != null)
            {
                ShowCardBack();
                builder.Append("\nReels: ").Append(slot.ReelSymbolIds != null
                    ? string.Join(" ", slot.ReelSymbolIds) : "—");
                return builder.ToString();
            }
            builder.Append("\nCash-out now: ").Append(HudTextFormatter.FormatCash(session.GetCashOutAmount()));
            return builder.ToString();
        }

        private static string HandLabel(IReadOnlyList<CardState> hand)
        {
            if (hand == null || hand.Count == 0) return "—";
            var builder = new StringBuilder();
            for (int i = 0; i < hand.Count; i++)
            {
                if (i > 0) builder.Append(" ");
                builder.Append(CardLabel(hand[i]));
            }
            return builder.ToString();
        }

        private static string CardLabel(CardState card)
        {
            string rank = card.Rank.ToString();
            switch (card.Rank)
            {
                case 1: rank = "A"; break;
                case 11: rank = "J"; break;
                case 12: rank = "Q"; break;
                case 13: rank = "K"; break;
            }
            string suit = "♠";
            switch (card.Suit)
            {
                case Suit.Hearts: suit = "♥"; break;
                case Suit.Diamonds: suit = "♦"; break;
                case Suit.Clubs: suit = "♣"; break;
            }
            return rank + suit;
        }

        // Hi-Lo dışı oyunlarda sol kart alanında önceki elin kartı kalmasın.
        private void ShowCardBack()
        {
            if (_cardImage == null) return;
            MergeSerializedCardSprites();
            _cardImage.sprite = cardBackSprite;
            _cardImage.enabled = cardBackSprite != null;
            _cardImage.color = Color.white;
            UiLookup.SetText(_cardLabelText, "");
        }

        private void UpdateCardImage(CardState card)
        {
            if (_cardImage == null) return;
            Sprite sprite = FindCardSprite(card);
            _cardImage.sprite = sprite;
            // Sprite yoksa krem blok + rank/suit etiketi kartı yine gösterir (H-10).
            _cardImage.enabled = true;
            _cardImage.color = sprite != null
                ? Color.white
                : new Color(0.93f, 0.91f, 0.85f, 1f);
            if (_cardLabelText != null)
            {
                _cardLabelText.text = sprite != null ? "" : CardLabel(card);
                _cardLabelText.color = (card.Suit == Suit.Hearts || card.Suit == Suit.Diamonds)
                    ? new Color(0.75f, 0.12f, 0.12f, 1f)
                    : new Color(0.12f, 0.12f, 0.18f, 1f);
            }
        }

        private Sprite FindCardSprite(CardState card)
        {
            if (CardSpritesByCode == null) return null;
            MergeSerializedCardSprites();
            var candidates = MiniGameVisualPlanner.CardSpriteCandidates(card.Rank, card.Suit);
            for (int i = 0; i < candidates.Count; i++)
            {
                Sprite sprite;
                if (CardSpritesByCode.TryGetValue(candidates[i], out sprite)) return sprite;
            }
            return null;
        }

        private void PlayStartSound(GameKind kind)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null) return;
            switch (kind)
            {
                case GameKind.HiLo:
                case GameKind.Blackjack:
                    audio.PlayCard();
                    break;
                case GameKind.Roulette:
                    audio.PlayDice();
                    break;
                case GameKind.Slot:
                    audio.PlaySlotSpin();
                    break;
                default:
                    audio.PlayChip();
                    break;
            }
        }

        private IGameRandom CreatePlayerRng()
        {
            if (_nightController != null) return _nightController.CreateNightRng();
            GameState state = _session != null ? _session.State : null;
            return new SystemRandomSource(state != null ? state.MasterSeed : 12345);
        }

        private int ParseBet()
        {
            if (_betInput == null) return 0;
            int bet;
            return int.TryParse(_betInput.text, out bet) ? bet : 0;
        }

        private void RefreshCash()
        {
            GameState state = _session != null ? _session.State : null;
            UiLookup.SetText(_cashText, state != null
                ? "Cash " + HudTextFormatter.FormatCash(state.Resources.Cash) : "");
            if (_visuals != null)
            {
                _visuals.SetMaxBet(state != null && state.Resources != null ? state.Resources.Cash : 0);
            }
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }
    }
}
