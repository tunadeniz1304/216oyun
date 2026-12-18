using System;
using System.Collections.Generic;
using System.Text;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>1920x1080 referans çözünürlüğünde sol-üst orijinli sınır kutusu (saf).</summary>
    public struct UiLayoutRect
    {
        public float X;
        public float Y;
        public float Width;
        public float Height;

        public UiLayoutRect(float x, float y, float width, float height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float Right { get { return X + Width; } }
        public float Bottom { get { return Y + Height; } }
        public float Area { get { return Math.Max(0f, Width) * Math.Max(0f, Height); } }

        public bool Intersects(UiLayoutRect other)
        {
            return X < other.Right - 0.01f && other.X < Right - 0.01f
                && Y < other.Bottom - 0.01f && other.Y < Bottom - 0.01f;
        }

        public bool Inside(UiLayoutRect outer)
        {
            const float eps = 0.01f;
            return X >= outer.X - eps && Y >= outer.Y - eps
                && Right <= outer.Right + eps && Bottom <= outer.Bottom + eps;
        }

        public UiLayoutRect Offset(float dx, float dy)
        {
            return new UiLayoutRect(X + dx, Y + dy, Width, Height);
        }
    }

    /// <summary>
    /// Mini oyun hostu (R-21 / R-13 / R-12) tek yerleşim kaynağı. Hem SceneBuilder
    /// (prefab kurulumu) hem MiniGamePlayerHost (eski prefab normalizasyonu) hem de
    /// EditMode yerleşim/çakışma testleri bu sabitleri kullanır.
    /// Panel 1360x800, ekran merkezli: (280,140)-(1640,940). Alt kenar 940,
    /// kompakt Necmi balonu (üst 948) ile 8 px nefes payı bırakır.
    /// İçerik lacivert çerçevenin altın iç çizgisinin (≈26 px) altından başlar.
    /// </summary>
    public static class MiniGameHostLayout
    {
        public const float ScreenWidth = 1920f;
        public const float ScreenHeight = 1080f;
        public const float PanelWidth = 1360f;
        public const float PanelHeight = 800f;
        public const float PanelLeft = (ScreenWidth - PanelWidth) * 0.5f;   // 280
        public const float PanelTop = (ScreenHeight - PanelHeight) * 0.5f;   // 140
        public const float TutorialCompactTop = 948f;

        public static UiLayoutRect PanelScreen
        {
            get { return new UiLayoutRect(PanelLeft, PanelTop, PanelWidth, PanelHeight); }
        }

        public static UiLayoutRect ToScreen(UiLayoutRect local)
        {
            return new UiLayoutRect(PanelLeft + local.X, PanelTop + local.Y, local.Width, local.Height);
        }

        public static UiLayoutRect RelativeTo(UiLayoutRect child, UiLayoutRect parent)
        {
            return new UiLayoutRect(child.X - parent.X, child.Y - parent.Y, child.Width, child.Height);
        }

        // Çerçevenin altın iç çizgisi ~26 px içeride; güvenli içerik alanı 28 px marjla.
        public static readonly UiLayoutRect SafeContent = new UiLayoutRect(28f, 28f, 1304f, 744f);

        // --- Üst şerit ---
        public static readonly UiLayoutRect HeaderBand = new UiLayoutRect(28f, 30f, 1304f, 54f);
        public static readonly UiLayoutRect Title = new UiLayoutRect(300f, 34f, 760f, 46f);
        public static readonly UiLayoutRect Cash = new UiLayoutRect(44f, 40f, 244f, 34f);
        public static readonly UiLayoutRect CloseButton = new UiLayoutRect(1284f, 35f, 44f, 42f);

        // --- Sekmeler (4x196 + 3x10 = 814; BLACKJACK 18 px sabit tam sığar) ---
        public const int TabCount = 4;
        public const float TabsTop = 92f;
        public const float TabWidth = 196f;
        public const float TabHeight = 44f;
        public const float TabGap = 10f;
        public const float TabsStartX = (PanelWidth - (TabCount * TabWidth + (TabCount - 1) * TabGap)) * 0.5f; // 273

        public static UiLayoutRect TabRect(int index)
        {
            return new UiLayoutRect(TabsStartX + index * (TabWidth + TabGap), TabsTop, TabWidth, TabHeight);
        }

        // --- Masa / sonuç / bahis / aksiyon ---
        public static readonly UiLayoutRect VisualTable = new UiLayoutRect(30f, 144f, 1300f, 442f);
        public static readonly UiLayoutRect ResultBanner = new UiLayoutRect(30f, 594f, 1300f, 42f);
        public static readonly UiLayoutRect ResultText = new UiLayoutRect(46f, 596f, 1268f, 38f);
        public static readonly UiLayoutRect BetRail = new UiLayoutRect(30f, 644f, 1300f, 56f);
        public static readonly UiLayoutRect BetLabel = new UiLayoutRect(46f, 660f, 40f, 24f);
        public static readonly UiLayoutRect BetAmount = new UiLayoutRect(94f, 652f, 120f, 38f);
        public static readonly UiLayoutRect BetChipsRoot = new UiLayoutRect(222f, 650f, 620f, 44f);
        public static readonly UiLayoutRect MaxBet = new UiLayoutRect(850f, 659f, 170f, 26f);
        public static readonly UiLayoutRect StartButton = new UiLayoutRect(1118f, 650f, 196f, 44f);
        public static readonly UiLayoutRect ActionsRoot = new UiLayoutRect(30f, 708f, 1300f, 52f);

        // --- Yazı boyutları (tümü >= 18 px) ---
        public const float TitleFontSize = 26f;
        public const float TitleFontSizeMin = 22f;
        public const float CashFontSize = 22f;
        public const float CloseFontSize = 22f;
        public const float TabFontSize = 18f;
        public const float TabFontSizeMin = 18f;
        public const float ResultFontSize = 22f;
        public const float ResultFontSizeMin = 18f;
        public const float BetLabelFontSize = 18f;
        public const float BetAmountFontSize = 24f;
        public const float MaxBetFontSize = 18f;
        public const float StartFontSize = 20f;
        public const float StartFontSizeMin = 18f;
        public const float ActionFontSize = 22f;
        public const float ActionFontSizeMin = 18f;
        public const float ActionHeight = 52f;
        public const float ChipFontSize = 18f;
        public const float StepFontSize = 22f;
        public const float TableCaptionFontSize = 18f;

        /// <summary>Bahis rayındaki tek tek fiş/adım düğmesi (BetChipsRoot'a göre).</summary>
        public static UiLayoutRect BetChipItemRect(int index)
        {
            if (index == 0) return new UiLayoutRect(0f, 1f, 38f, 42f);
            if (index >= 1 && index <= 5) return new UiLayoutRect(46f + (index - 1) * 52f, 0f, 44f, 44f);
            if (index == 6) return new UiLayoutRect(306f, 1f, 38f, 42f);
            return new UiLayoutRect(0f, 0f, 0f, 0f);
        }

        public static UiLayoutRect BetChipItemPanelRect(int index)
        {
            return BetChipItemRect(index).Offset(BetChipsRoot.X, BetChipsRoot.Y);
        }

        public static readonly UiLayoutRect[] HostContentBands =
        {
            HeaderBand, TabRect(0), TabRect(1), TabRect(2), TabRect(3),
            VisualTable, ResultBanner, BetRail, ActionsRoot
        };

        /// <summary>İçerik bantlarının panel alanına oranı (boş alan = 1 - oran).</summary>
        public static float ContentCoverageRatio()
        {
            float covered = 0f;
            for (int i = 0; i < HostContentBands.Length; i++) covered += HostContentBands[i].Area;
            return covered / (PanelWidth * PanelHeight);
        }

        public static float EmptySpaceRatio()
        {
            return 1f - ContentCoverageRatio();
        }
    }

    public enum MiniGameHostCloseReason
    {
        None = 0,
        NoActiveVenue = 1,
        WrongMode = 2,
        WrongPhase = 3,
        PlacementModeActive = 4,
        DecisionCardShowing = 5,
        NightReportVisible = 6,
        RankingVisible = 7,
        NarrativeShowing = 8,
        PauseOpen = 9,
        StaffOpen = 10,
        WardrobeOpen = 11,
        NoPlayableSeat = 12,
        PlanPanelVisible = 13,
        NewspaperVisible = 14,
        PhoneCallVisible = 15,
        CutsceneShowing = 16
    }

    public struct MiniGameHostContext
    {
        public NightMode Mode;
        public NightPhase Phase;
        public bool HasActiveVenue;
        public bool HasPlayableSeat;
        public bool PlacementModeActive;
        public bool DecisionCardShowing;
        public bool NightReportVisible;
        public bool RankingVisible;
        public bool NarrativeShowing;
        public bool PauseOpen;
        public bool StaffOpen;
        public bool WardrobeOpen;
        public bool PlanPanelVisible;
        public bool NewspaperVisible;
        public bool PhoneCallVisible;
        public bool CutsceneShowing;
    }

    /// <summary>
    /// Host görünürlük kapısı (BUG-R7-01) ve tür/görsel tutarlılığı (BUG-R7-02)
    /// için saf karar katmanı. Unity'ye dokunmaz; EditMode'da doğrulanır.
    /// Host yalnızca mekân + gece Open fazında, aktif mekân varken ve yerleştirme /
    /// karar kartı / rapor / sıralama / anlatı / duraklatma / personel / gardırop
    /// gibi engelleyici modaller kapalıyken açık kalabilir.
    /// </summary>
    public static class MiniGameHostState
    {
        public static GameKind SanitizeKind(GameKind kind)
        {
            return MiniGameVisualPlanner.IsHostGameKind(kind) ? kind : GameKind.HiLo;
        }

        public static string KindTitle(GameKind kind)
        {
            switch (SanitizeKind(kind))
            {
                case GameKind.Roulette: return "ROULETTE MINI-GAME";
                case GameKind.Slot: return "LUCKY SLOTS MINI-GAME";
                case GameKind.Blackjack: return "BLACKJACK MINI-GAME";
                default: return "HI-LO MINI-GAME";
            }
        }

        public static bool IsPhaseEligible(NightMode mode, NightPhase phase)
        {
            return mode == NightMode.Venue && phase == NightPhase.Open;
        }

        /// <summary>Aktif oturum (varsa) seçili türle aynı mı? Değilse yanlış state sıfırlanır.</summary>
        public static bool IsSessionCompatible(GameKind selectedKind, GameKind? sessionKind)
        {
            if (!sessionKind.HasValue) return true;
            return sessionKind.Value == SanitizeKind(selectedKind);
        }

        /// <summary>Seçili sekme ile görsel kök aynı türü mü gösteriyor?</summary>
        public static bool IsVisualKindConsistent(GameKind selectedKind, GameKind shownVisualKind)
        {
            return SanitizeKind(selectedKind) == shownVisualKind;
        }

        public static MiniGameHostCloseReason Evaluate(MiniGameHostContext ctx)
        {
            if (!ctx.HasActiveVenue) return MiniGameHostCloseReason.NoActiveVenue;
            if (ctx.Mode != NightMode.Venue) return MiniGameHostCloseReason.WrongMode;
            if (ctx.Phase != NightPhase.Open) return MiniGameHostCloseReason.WrongPhase;
            if (!ctx.HasPlayableSeat) return MiniGameHostCloseReason.NoPlayableSeat;
            if (ctx.PlanPanelVisible) return MiniGameHostCloseReason.PlanPanelVisible;
            if (ctx.PlacementModeActive) return MiniGameHostCloseReason.PlacementModeActive;
            if (ctx.DecisionCardShowing) return MiniGameHostCloseReason.DecisionCardShowing;
            if (ctx.NightReportVisible) return MiniGameHostCloseReason.NightReportVisible;
            if (ctx.RankingVisible) return MiniGameHostCloseReason.RankingVisible;
            if (ctx.NewspaperVisible) return MiniGameHostCloseReason.NewspaperVisible;
            if (ctx.PhoneCallVisible) return MiniGameHostCloseReason.PhoneCallVisible;
            if (ctx.CutsceneShowing) return MiniGameHostCloseReason.CutsceneShowing;
            if (ctx.NarrativeShowing) return MiniGameHostCloseReason.NarrativeShowing;
            if (ctx.PauseOpen) return MiniGameHostCloseReason.PauseOpen;
            if (ctx.StaffOpen) return MiniGameHostCloseReason.StaffOpen;
            if (ctx.WardrobeOpen) return MiniGameHostCloseReason.WardrobeOpen;
            return MiniGameHostCloseReason.None;
        }

        public static bool ShouldStayOpen(MiniGameHostContext ctx)
        {
            return Evaluate(ctx) == MiniGameHostCloseReason.None;
        }

        public static bool CanOpen(MiniGameHostContext ctx)
        {
            return Evaluate(ctx) == MiniGameHostCloseReason.None;
        }

        /// <summary>
        /// Host çizilir mi? IsOpen tek doğruluk kaynağıdır: dışarıdan aktif
        /// bırakılmış bayat panel (activeSelf true, IsOpen false) veya bağlamı
        /// bozulmuş panel asla görünür kalmaz (BUG-R7-01 / YENİ-5).
        /// </summary>
        public static bool ShouldRender(bool activeSelf, bool isOpen, MiniGameHostContext ctx)
        {
            return activeSelf && isOpen && ShouldStayOpen(ctx);
        }

        // ------------------------------------------------------------ FIX-15: el sonrası devam

        /// <summary>
        /// Sonuç çözüldükten sonra aksiyon bandı boş kalmaz: oturum aksiyonu
        /// yoksa "SPIN AGAIN"/"PLAY AGAIN" düğmesi aynı bantta gösterilir
        /// (rulet 13 karesindeki ~120 px boş alt şeridi doldurur, oyuncuya
        /// yeni el başlatma yolu verir).
        /// </summary>
        public static bool ShouldShowPlayAgain(bool hasSession, bool resolved, int enabledActionCount)
        {
            return hasSession && resolved && enabledActionCount <= 0;
        }

        public static string PlayAgainLabel(GameKind kind)
        {
            switch (SanitizeKind(kind))
            {
                case GameKind.Roulette: return "SPIN AGAIN";
                case GameKind.Slot: return "SPIN AGAIN";
                default: return "PLAY AGAIN";
            }
        }

        // ------------------------------------------------------------ FIX-21: band ipuçları

        public const string ResolvedResultHint = "Hand complete — press PLAY AGAIN";

        /// <summary>
        /// Sonuç şeridi boş kalmaz: aktif elde kısa yönlendirme, el yokken
        /// başlatma ipucu (gerçek sonuç/uyarı her zaman bunun üzerine yazılır).
        /// Çözülmüş elde eski komut metni (ör. "Choose HIT, STAND...") asla kalmaz.
        /// </summary>
        public static string ResultHint(GameKind kind, bool hasSession)
        {
            return ResultHintFor(kind, hasSession, false);
        }

        public static string ResultHintFor(GameKind kind, bool hasSession, bool resolved)
        {
            if (resolved) return ResolvedResultHint;
            if (!hasSession) return "Place your bet and press SIT DOWN";
            switch (SanitizeKind(kind))
            {
                case GameKind.Roulette: return "Pick a bet on the felt, then press SPIN";
                case GameKind.Slot: return "Choose a bet and press SPIN";
                case GameKind.Blackjack: return "Choose HIT, STAND or DOUBLE DOWN";
                default: return "Pick HIGHER or LOWER to continue";
            }
        }

        /// <summary>
        /// Bahis görünümü için tek doğruluk kaynağı: el varsa (aktif ya da
        /// çözülmüş) elin gerçek stake'i, yoksa seçili bahis. Slot kazancında
        /// panel BET $10 iken alt bar BET $25 göstermesi bu yolla engellenir.
        /// </summary>
        public static int EffectiveDisplayedBet(int selectedBet, int activeSessionBet, bool hasActiveSession)
        {
            return hasActiveSession ? activeSessionBet : selectedBet;
        }

        /// <summary>Çözülmüş el görünürken bahis değişirse eski sonuç ekranda kalmamalı.</summary>
        public static bool ShouldResetResolvedSessionOnBetChange(bool hasSession, MiniGameSessionState state)
        {
            return hasSession && state == MiniGameSessionState.Resolved;
        }

        /// <summary>Blackjack el sonu için kısa sonuç başlığı (diğer oyunlarda Outcome adı).</summary>
        public static string ResultHeadline(MiniGameRoundResult result)
        {
            if (result == null) return "";
            if (result.Kind == GameKind.Blackjack)
            {
                switch (result.EndReasonCode)
                {
                    case MiniGameEndReasonCodes.PlayerBlackjack: return "BLACKJACK!";
                    case MiniGameEndReasonCodes.DealerBlackjack: return "DEALER BLACKJACK — YOU LOSE";
                    case MiniGameEndReasonCodes.BothBlackjack: return "PUSH — BOTH BLACKJACK";
                    case MiniGameEndReasonCodes.PlayerBust: return "BUST — YOU LOSE";
                    case MiniGameEndReasonCodes.DealerBust: return "DEALER BUST — YOU WIN";
                    case MiniGameEndReasonCodes.PlayerHigher: return "YOU WIN";
                    case MiniGameEndReasonCodes.DealerHigher: return "DEALER WINS";
                    case MiniGameEndReasonCodes.Push: return "PUSH";
                }
            }
            return result.Outcome.ToString().ToUpperInvariant();
        }

        /// <summary>
        /// Tek sonuç satırı: BET aynı RoundResult.Bet'ten gelir; panel, sonuç
        /// şeridi ve nakit güncellemesi böylece çelişmez.
        /// </summary>
        public static string ResultLine(MiniGameRoundResult result)
        {
            if (result == null) return "";
            return "RESULT: " + ResultHeadline(result)
                + "  ·  BET " + HudTextFormatter.FormatCash(result.Bet)
                + "  ·  PAYOUT " + HudTextFormatter.FormatCash(result.GrossPayout)
                + "  ·  NET " + HudTextFormatter.FormatSignedCash(result.NetProfit);
        }

        /// <summary>Aksiyon şeridi boş kalmaz: buton yoksa açıklayıcı tek satır ipucu.</summary>
        public static string ActionHint(GameKind kind, bool hasSession, bool resolved)
        {
            if (!hasSession) return "Place your bet, then press SIT DOWN to deal in";
            if (resolved) return "Press PLAY AGAIN to start the next hand";
            switch (SanitizeKind(kind))
            {
                case GameKind.Roulette: return "Choose a bet on the felt, then press SPIN";
                case GameKind.Slot: return "Press SPIN to spin the reels";
                case GameKind.Blackjack: return "HIT, STAND or DOUBLE DOWN to play your hand";
                default: return "Pick HIGHER or LOWER to call the next card";
            }
        }
    }

    /// <summary>
    /// Oyuncunun masaya oturduğu mini oyun paneli (ARCH §5.2 inşa kuralı):
    /// oturum IMiniGameFactory'den alınır, WP3 View bileşenlerine bağlanır,
    /// aksiyon butonları oturumun AvailableActions listesinden üretilir.
    /// Bahis yalnızca çözülmüş elde NetProfit olarak kasaya işlenir
    /// (ara durumda bakiye negatife düşmez). Panel açıkken gece dışarıdan
    /// duraklatılır (NightController.SetExternalPause).
    ///
    /// Görünürlük faz/bağlam kapısına bağlıdır (BUG-R7-01): Plan, yerleştirme,
    /// karar kartı, gece raporu, sıralama, anlatı veya başka bir modal açılınca
    /// panel kapanır; dışarıdan aktifleştirilse bile kendini gizler.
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
        private TextMeshProUGUI _betAmountText;
        private TMP_InputField _betInput;
        private TMP_InputField _rouletteBetInput;
        private Transform _actionsRoot;
        private Image _cardImage;
        private UnityEngine.UI.Button _startButton;
        private Image _resultBannerImage;
        private Color _resultBannerBaseColor = Color.white;
        private bool _resultBannerCaptured;

        [SerializeField] private Sprite[] cardSprites;
        [SerializeField] private Sprite cardBackSprite;

        private VisualMiniGameViews _visuals;
        private TextMeshProUGUI _cardLabelText;

        private IMiniGameSession _activeSession;
        private GameKind _selectedKind = GameKind.HiLo;
        private bool _settled;

        // H-11: oyuncu yalnız yerleştirilmiş (ve gerekiyorsa krupiyeli)
        // eşyaya oturur; oyun listesi aktif yerleşimlerden üretilir.
        private readonly Dictionary<GameKind, UnityEngine.UI.Button> _kindButtons =
            new Dictionary<GameKind, UnityEngine.UI.Button>();
        private ItemPlacementState _seatedPlacement;

        // H-16: büyük kazançta sonuç satırında kısa ölçek nabzı.
        private const float ResultPulseDurationSeconds = 0.45f;
        private float _resultPulseElapsed = ResultPulseDurationSeconds;

        // BUG-R7-01: faz/bağlam kapısı ve modal kuyruğu gözlemcileri.
        private PlacementModeController _placementController;
        private DecisionEventCard _decisionCard;
        private NightReportPanel _nightReportPanel;
        private RankingPanel _rankingPanel;
        private NarrativeDirector _narrativeDirector;
        private PauseSettingsPanel _pausePanel;
        private StaffPanel _staffPanel;
        private WardrobeShopPanel _wardrobePanel;
        private NewspaperPanel _newspaperPanel;
        private PhoneCallPanel _phonePanel;
        private CutscenePlayer _cutscenePlayer;
        private bool _openTransition;
        private bool _frameworkEnsured;
        private PlanPanelController _planPanel;
        private bool _planPanelHiddenByHost;

        /// <summary>Dosya adı kökü (örn. "ace_of_spades") → sprite. SceneBuilder doldurur.</summary>
        public Dictionary<string, Sprite> CardSpritesByCode { get; private set; }

        public IMiniGameSession ActiveSession { get { return _activeSession; } }
        public bool IsOpen { get; private set; }

        /// <summary>Seçili oyun türü (sekme/başlık/görsel tek kaynağı; smoke doğrulaması için).</summary>
        public GameKind SelectedKind { get { return _selectedKind; } }

        /// <summary>Test/tanı için son kapanış nedeni.</summary>
        public MiniGameHostCloseReason LastCloseReason { get; private set; }

        public MiniGamePlayerHost()
        {
            CardSpritesByCode = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        }

        public void Bind(GameSession session, NightController nightController,
            HiLoView hiLoView, RouletteView rouletteView, SlotView slotView, BlackjackView blackjackView)
        {
            UnsubscribeSession();
            _session = session;
            _nightController = nightController;
            _hiLoView = hiLoView;
            _rouletteView = rouletteView;
            _slotView = slotView;
            _blackjackView = blackjackView;
            SubscribeSession();
        }

        private void SubscribeSession()
        {
            if (_session == null) return;
            _session.PhaseChanged -= OnGamePhaseChanged;
            _session.PhaseChanged += OnGamePhaseChanged;
        }

        private void UnsubscribeSession()
        {
            if (_session == null) return;
            _session.PhaseChanged -= OnGamePhaseChanged;
        }

        private void OnGamePhaseChanged(NightPhase previous, NightPhase next)
        {
            ReconcileVisibilityAndPhase();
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
            // FP-6: fis koyma/bahis sesi (varyasyonlu chip-lay + chips-handle havuzu).
            if (AudioManager.Instance != null) AudioManager.Instance.PlayChipLay();
            SetBetAmount(MiniGameVisualPlanner.ApplyChip(ParseBet(), amount, MaxBet()));
        }

        /// <summary>+/− bahis adımı.</summary>
        public void OnBetStepClicked(int delta)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayChipHandle();
            SetBetAmount(MiniGameVisualPlanner.AdjustBet(ParseBet(), delta, MaxBet()));
        }

        private int MaxBet()
        {
            GameState state = _session != null ? _session.State : null;
            return MiniGameVisualPlanner.MaxBetForCash(state != null && state.Resources != null ? state.Resources.Cash : 0);
        }

        /// <summary>Rulet çuhasından seçilen bahis kodu (red/black/.../straight:N).</summary>
        public string SelectedRouletteBetCode
        {
            get
            {
                if (_rouletteBetInput != null && !string.IsNullOrWhiteSpace(_rouletteBetInput.text))
                {
                    return _rouletteBetInput.text.Trim();
                }
                return "red";
            }
        }

        /// <summary>Rulet çuhasındaki hücreye tıklanınca bahis kodunu yazar (görünmez alan).</summary>
        public void OnRouletteBetSelected(string betCode)
        {
            if (string.IsNullOrWhiteSpace(betCode)) return;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayChipLay();
            if (_rouletteBetInput != null) _rouletteBetInput.text = betCode.Trim();
            RefreshVisualsForCurrent();
        }

        private void SetBetAmount(int amount)
        {
            if (_betInput != null) _betInput.text = amount.ToString();
            if (_activeSession != null && _activeSession.State == MiniGameSessionState.AwaitingAction) return;
            if (_activeSession != null
                && MiniGameHostState.ShouldResetResolvedSessionOnBetChange(true, _activeSession.State))
            {
                // Bahis değişti: önceki elin sonucu yeni bahisle aynı karede kalmasın.
                ResetActiveSession();
                RefreshTable();
                return;
            }
            UpdateBetDisplay();
        }

        private void UpdateBetDisplay()
        {
            bool hasSession = _activeSession != null;
            int selectedBet = ParseBet();
            int bet = MiniGameHostState.EffectiveDisplayedBet(selectedBet,
                hasSession ? _activeSession.Bet : 0, hasSession);
            if (_betAmountText != null) _betAmountText.text = HudTextFormatter.FormatCash(bet);
            if (_visuals != null) _visuals.SetSelectedBetChip(bet);
        }

        private void MergeSerializedCardSprites()
        {
            if (CardSpritesByCode == null)
                CardSpritesByCode = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
            if (cardSprites != null)
            {
                for (int i = 0; i < cardSprites.Length; i++)
                {
                    Sprite sprite = cardSprites[i];
                    if (sprite == null || string.IsNullOrEmpty(sprite.name)) continue;
                    // FIX-21: tüm anahtarlar küçük harfe normalize edilir; "_0" sonekli
                    // Unity sprite adı ("card_hearts_K_0") dosya adı anahtarına ("card_hearts_k")
                    // da yazılır. Böylece A/J/Q/K face kartları da bulunur.
                    List<string> keys = MiniGameVisualPlanner.CardSpriteLookupKeys(sprite.name);
                    for (int k = 0; k < keys.Count; k++)
                    {
                        if (k == 0) CardSpritesByCode[keys[k]] = sprite;
                        else if (!CardSpritesByCode.ContainsKey(keys[k])) CardSpritesByCode[keys[k]] = sprite;
                    }
                }
            }
            if (cardBackSprite != null)
            {
                CardSpritesByCode["card_back"] = cardBackSprite;
                CardSpritesByCode["playing_card_back"] = cardBackSprite;
            }
        }

        // ------------------------------------------------------------ görünürlük kapısı

        private static T FindCached<T>(ref T field) where T : UnityEngine.Object
        {
            if (field == null) field = UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            return field;
        }

        private bool HasPlayableSeatNow()
        {
            if (!HasSeatGateActive()) return false;
            List<ItemPlacementState> playable = PlayablePlacements();
            if (playable == null || playable.Count == 0) return false;
            if (_seatedPlacement != null && IsOpen && !SeatStillPlayable(playable, _seatedPlacement)) return false;
            return true;
        }

        private MiniGameHostContext BuildContext()
        {
            GameState state = _session != null ? _session.State : null;
            bool hasVenue = state != null && GameStateAccess.GetActiveVenue(state) != null;
            var ctx = new MiniGameHostContext
            {
                HasActiveVenue = hasVenue,
                Mode = state != null ? state.CurrentMode : NightMode.Street,
                Phase = state != null ? state.CurrentPhase : NightPhase.Plan
            };
            if (!hasVenue) return ctx;
            ctx.HasPlayableSeat = HasPlayableSeatNow();

            PlanPanelController plan = FindCached(ref _planPanel);
            // FIX-11 (r10): panel kökü artık gece de aktif; yalnız gerçekten açık
            // (genişletilmiş ve görünür) PLAN paneli mini oyun hostunu kapatır.
            ctx.PlanPanelVisible = plan != null && plan.IsPanelVisible;
            PlacementModeController placement = FindCached(ref _placementController);
            ctx.PlacementModeActive = placement != null && placement.Mode != PlacementInteractionMode.None;
            DecisionEventCard card = FindCached(ref _decisionCard);
            ctx.DecisionCardShowing = card != null && card.IsShowing;
            NightReportPanel report = FindCached(ref _nightReportPanel);
            ctx.NightReportVisible = report != null && report.IsVisible;
            RankingPanel ranking = FindCached(ref _rankingPanel);
            ctx.RankingVisible = ranking != null && ranking.IsVisible;
            NarrativeDirector narrative = FindCached(ref _narrativeDirector);
            ctx.NarrativeShowing = narrative != null && narrative.IsShowing;
            PauseSettingsPanel pause = FindCached(ref _pausePanel);
            ctx.PauseOpen = pause != null && pause.IsOpen;
            StaffPanel staff = FindCached(ref _staffPanel);
            ctx.StaffOpen = staff != null && staff.IsOpen;
            WardrobeShopPanel wardrobe = FindCached(ref _wardrobePanel);
            ctx.WardrobeOpen = wardrobe != null && wardrobe.IsOpen;
            NewspaperPanel newspaper = FindCached(ref _newspaperPanel);
            ctx.NewspaperVisible = newspaper != null && newspaper.IsOpen;
            PhoneCallPanel phone = FindCached(ref _phonePanel);
            ctx.PhoneCallVisible = phone != null && phone.IsOpen;
            CutscenePlayer cutscene = FindCached(ref _cutscenePlayer);
            ctx.CutsceneShowing = cutscene != null && (cutscene.IsPlaying || cutscene.gameObject.activeSelf);
            return ctx;
        }

        /// <summary>Host şu anda açık kalabilir mi? (saf kapı + Unity bağlamı)</summary>
        public bool CanStayOpenNow()
        {
            return MiniGameHostState.ShouldStayOpen(BuildContext());
        }

        private void ReconcileVisibilityAndPhase()
        {
            if (_openTransition) return;
            if (IsOpen)
            {
                MiniGameHostCloseReason reason = MiniGameHostState.Evaluate(BuildContext());
                if (reason != MiniGameHostCloseReason.None)
                {
                    LastCloseReason = reason;
                    Close();
                }
                return;
            }
            if (gameObject.activeSelf)
            {
                // Dışarıdan aktifleştirilmiş bayat panel görünür kalmasın (BUG-R7-01).
                gameObject.SetActive(false);
            }
        }

        private void ApplyContextPause(bool paused)
        {
            if (_nightController != null) _nightController.SetExternalPause(paused);
        }

        // ------------------------------------------------------------ kurulum

        private void Awake()
        {
            if (_session == null) _session = GameSession.Instance;
            SubscribeSession();
            ItemPlacementView.Clicked += OnPlacementViewClicked;
            EnsurePanelFramework();
            ResolveReferences();
            WireButtons();
            _hiLoView = _hiLoView != null ? _hiLoView : GetComponentInChildren<HiLoView>(true);
            _rouletteView = _rouletteView != null ? _rouletteView : GetComponentInChildren<RouletteView>(true);
            _slotView = _slotView != null ? _slotView : GetComponentInChildren<SlotView>(true);
            _blackjackView = _blackjackView != null ? _blackjackView : GetComponentInChildren<BlackjackView>(true);
            MergeSerializedCardSprites();
            EnsureVisuals();
            if (!IsOpen) gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_openTransition) return;
            if (!IsOpen || !MiniGameHostState.ShouldStayOpen(BuildContext()))
            {
                if (gameObject.activeSelf) gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            UnsubscribeSession();
            ItemPlacementView.Clicked -= OnPlacementViewClicked;
        }

        private void ResolveReferences()
        {
            Transform panelRoot = UiLookup.FindChild(transform, "MiniGamePanel");
            if (panelRoot == null) panelRoot = transform;

            _titleText = UiLookup.FindText(panelRoot, "TitleText");
            _tableText = UiLookup.FindText(panelRoot, "TableText");
            _resultText = UiLookup.FindText(panelRoot, "ResultText");
            _cashText = UiLookup.FindText(panelRoot, "CashText");
            _betAmountText = UiLookup.FindText(panelRoot, "BetAmountText");
            _betInput = UiLookup.FindInput(panelRoot, "BetInput");
            _rouletteBetInput = UiLookup.FindInput(panelRoot, "RouletteBetInput");
            _actionsRoot = UiLookup.FindChild(panelRoot, "ActionsRoot");
            // UI-G4: sonuç şeridi zemini kazanç/kayıp rengine boyanır (renkli şerit).
            _resultBannerImage = UiLookup.FindImage(transform, "MiniGamePanel/ResultBanner");
            if (_resultBannerImage == null)
            {
                Transform banner = UiLookup.FindChild(panelRoot, "ResultBanner");
                if (banner != null) _resultBannerImage = banner.GetComponent<Image>();
            }
            if (_resultBannerImage != null && !_resultBannerCaptured)
            {
                _resultBannerBaseColor = _resultBannerImage.color;
                _resultBannerCaptured = true;
            }
            // Yeni düzende tek kart görseli VisualMiniGameViews içindedir; eski
            // prefabın CardImage'ı gizlenir (çift/üst üste kart olmasın).
            Transform legacyCard = UiLookup.FindChild(panelRoot, "CardImage");
            if (legacyCard != null) legacyCard.gameObject.SetActive(false);
            _cardImage = null;
        }

        private void WireButtons()
        {
            StoreKindButton(GameKind.HiLo, UiLookup.FindButton(transform, "KindHiLoButton", delegate { SelectKind(GameKind.HiLo); }));
            StoreKindButton(GameKind.Roulette, UiLookup.FindButton(transform, "KindRouletteButton", delegate { SelectKind(GameKind.Roulette); }));
            StoreKindButton(GameKind.Slot, UiLookup.FindButton(transform, "KindSlotButton", delegate { SelectKind(GameKind.Slot); }));
            StoreKindButton(GameKind.Blackjack, UiLookup.FindButton(transform, "KindBlackjackButton", delegate { SelectKind(GameKind.Blackjack); }));
            _startButton = UiLookup.FindButton(transform, "StartButton", OnStartClicked);
            UiPressPop.Attach(_startButton);
            foreach (KeyValuePair<GameKind, UnityEngine.UI.Button> pair in _kindButtons) UiPressPop.Attach(pair.Value);
            UiLookup.FindButton(transform, "CloseButton", delegate { AudioManager.Click(); Close(); });
        }

        private void StoreKindButton(GameKind kind, UnityEngine.UI.Button button)
        {
            if (button != null) _kindButtons[kind] = button;
        }

        private static readonly GameKind[] HostKindOrder =
        {
            GameKind.HiLo, GameKind.Roulette, GameKind.Slot, GameKind.Blackjack
        };

        /// <summary>Koltuk kapısı yalnız aktif mekân varken etkindir (sokakta host zaten yoktur).</summary>
        private bool HasSeatGateActive()
        {
            GameState state = _session != null ? _session.State : null;
            return state != null && GameStateAccess.GetActiveVenue(state) != null;
        }

        private List<ItemPlacementState> PlayablePlacements()
        {
            GameState state = _session != null ? _session.State : null;
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            return MiniGameVisualPlanner.FindPlayablePlacements(state, catalog);
        }

        private ItemPlacementState FirstSeatForKind(List<ItemPlacementState> playable, GameKind kind)
        {
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            for (int i = 0; i < playable.Count; i++)
            {
                ItemPlacementState placement = playable[i];
                if (placement != null && MiniGameVisualPlanner.ResolvePlacementKind(placement, catalog) == kind)
                {
                    return placement;
                }
            }
            return null;
        }

        private bool SeatStillPlayable(List<ItemPlacementState> playable, ItemPlacementState seat)
        {
            if (seat == null) return false;
            for (int i = 0; i < playable.Count; i++)
            {
                if (playable[i] == seat) return true;
            }
            return false;
        }

        /// <summary>
        /// Oyun listesini aktif yerleşimlerden üretir (H-11): koltuğu olmayan
        /// türün düğmesi pasiftir; seçili tür koltuksuzsa ilk hazır türe düşülür.
        /// </summary>
        private void RefreshSeats()
        {
            if (!HasSeatGateActive())
            {
                _seatedPlacement = null;
                return;
            }
            List<ItemPlacementState> playable = PlayablePlacements();

            for (int i = 0; i < HostKindOrder.Length; i++)
            {
                UnityEngine.UI.Button button;
                if (_kindButtons.TryGetValue(HostKindOrder[i], out button) && button != null)
                {
                    button.interactable = FirstSeatForKind(playable, HostKindOrder[i]) != null;
                }
            }

            if (_seatedPlacement != null && SeatStillPlayable(playable, _seatedPlacement))
            {
                _selectedKind = MiniGameHostState.SanitizeKind(MiniGameVisualPlanner.ResolvePlacementKind(
                    _seatedPlacement, _session != null ? _session.Catalog : null));
                return;
            }
            _seatedPlacement = FirstSeatForKind(playable, _selectedKind);
            if (_seatedPlacement == null)
            {
                for (int i = 0; i < HostKindOrder.Length && _seatedPlacement == null; i++)
                {
                    _seatedPlacement = FirstSeatForKind(playable, HostKindOrder[i]);
                }
            }
            if (_seatedPlacement != null)
            {
                _selectedKind = MiniGameHostState.SanitizeKind(MiniGameVisualPlanner.ResolvePlacementKind(
                    _seatedPlacement, _session != null ? _session.Catalog : null));
            }
        }

        // Görsel katman (UX-C / RP-3): SceneBuilder şablonu yeni düzeni kurar
        // (1360x800 lacivert modal, VisualTableRoot, sonuç şeridi, fiş rayı,
        // aksiyon satırı). Eski prefablar da çalışma anında aynı düzene çekilir.
        private void EnsureVisuals()
        {
            Transform panelRoot = UiLookup.FindChild(transform, "MiniGamePanel");
            if (panelRoot == null) panelRoot = transform;

            _visuals = GetComponentInChildren<VisualMiniGameViews>(true);
            if (_visuals == null)
            {
                Transform visualRoot = UiLookup.FindChild(panelRoot, "VisualTableRoot");
                if (visualRoot == null)
                {
                    var visualObj = new GameObject("VisualTableRoot", typeof(RectTransform));
                    visualObj.transform.SetParent(panelRoot, false);
                    visualRoot = visualObj.transform;
                }
                _visuals = visualRoot.GetComponent<VisualMiniGameViews>();
                if (_visuals == null) _visuals = visualRoot.gameObject.AddComponent<VisualMiniGameViews>();
            }
            _visuals.Bind(this);
            _visuals.EnsureElements(panelRoot);
            _visuals.ShowForKind(_selectedKind);
            RefreshCash();
            UpdateBetDisplay();
            StyleKindTabs(_selectedKind);
        }

        private static string KindTitle(GameKind kind)
        {
            return MiniGameHostState.KindTitle(kind);
        }

        private void StyleKindTabs(GameKind selected)
        {
            foreach (KeyValuePair<GameKind, UnityEngine.UI.Button> pair in _kindButtons)
            {
                MiniGameUiStyle.StyleTab(pair.Value, pair.Key == selected);
            }
        }

        /// <summary>Tek kaynak: seçili tür; başlık, sekmeler, rulet bölümü ve görsel kök aynı türü gösterir.</summary>
        private void EnsureKindPresentation()
        {
            _selectedKind = MiniGameHostState.SanitizeKind(_selectedKind);
            UiLookup.SetText(_titleText, KindTitle(_selectedKind));
            StyleKindTabs(_selectedKind);
            UiLookup.SetActive(transform, "RouletteBetSection", _selectedKind == GameKind.Roulette);
            if (_visuals != null) _visuals.ShowForKind(_selectedKind);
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

        private void NormalizeSessionAgainstKind()
        {
            if (_activeSession != null && _activeSession.Kind != _selectedKind)
            {
                ResetActiveSession();
            }
        }

        private void ResetActiveSession()
        {
            _activeSession = null;
            _settled = false;
            UiLookup.ClearChildren(_actionsRoot);
            UiLookup.SetText(_resultText, "");
            if (_resultText != null) _resultText.color = MiniGameUiStyle.Text;
            ResetResultPulse();
            ResetResultBand();
            UiLookup.SetText(_cardLabelText, "");
        }

        private void RefreshVisualsForCurrent()
        {
            NormalizeSessionAgainstKind();
            if (_visuals == null) return;
            _visuals.ShowForKind(_selectedKind);
            _visuals.RefreshVisuals(_activeSession);
        }

        // ------------------------------------------------------------ faz/bağlam yaşam döngüsü

        private void OnPlacementViewClicked(ItemPlacementView view)
        {
            if (view == null || string.IsNullOrEmpty(view.PlacementId) || IsOpen) return;
            if (_session == null) _session = GameSession.Instance;
            GameState state = _session != null ? _session.State : null;
            if (state == null || GameStateAccess.GetActiveVenue(state) == null) return;
            if (state.CurrentPhase != NightPhase.Open) return;
            if (!MiniGameHostState.ShouldStayOpen(BuildContext())) return;
            if (_placementController == null)
                _placementController = FindAnyObjectByType<PlacementModeController>(FindObjectsInactive.Include);
            if (_placementController != null
                && _placementController.Mode != PlacementInteractionMode.None) return;

            IContentCatalog catalog = _session.Catalog;
            ItemPlacementState seat = MiniGameVisualPlanner.FindPlayablePlacement(state, catalog, view.PlacementId);
            if (seat != null)
            {
                _seatedPlacement = seat;
                _selectedKind = MiniGameHostState.SanitizeKind(MiniGameVisualPlanner.ResolvePlacementKind(seat, catalog));
                Open();
                return;
            }
            string reason = MiniGameVisualPlanner.PlacementBlockReason(state, catalog, view.PlacementId);
            if (reason == "dealer") Toast("That table needs a dealer first.");
            else if (reason == "broken") Toast("That machine is broken.");
        }

        public void Open()
        {
            if (_session == null) _session = GameSession.Instance;
            // Plan paneli ile host asla aynı anda görünmez: host açılıyorsa plan
            // geçici olarak gizlenir; bağlam kapısı planı görmez.
            PlanPanelController plan = FindCached(ref _planPanel);
            bool planWasActive = plan != null && plan.gameObject.activeSelf;
            if (planWasActive) plan.gameObject.SetActive(false);
            MiniGameHostCloseReason reason = MiniGameHostState.Evaluate(BuildContext());
            if (reason != MiniGameHostCloseReason.None)
            {
                if (planWasActive && !IsOpen) plan.gameObject.SetActive(true);
                if (reason == MiniGameHostCloseReason.NoPlayableSeat && _session != null)
                {
                    _session.ShowToast("No ready table for that game here.");
                }
                LastCloseReason = reason;
                return;
            }

            _openTransition = true;
            try
            {
                if (_activeSession != null && _activeSession.State == MiniGameSessionState.Resolved)
                    _activeSession = null;
                _selectedKind = MiniGameHostState.SanitizeKind(_selectedKind);
                if (_activeSession != null && _activeSession.Kind != _selectedKind) ResetActiveSession();
                IsOpen = true;
                LastCloseReason = MiniGameHostCloseReason.None;
                _settled = false;
                if (!gameObject.activeSelf) gameObject.SetActive(true);
                ApplyContextPause(true);
                if (planWasActive) _planPanelHiddenByHost = true;
                PlayPanelIntro();
                RefreshSeats();
                if (_seatedPlacement == null)
                {
                    LastCloseReason = MiniGameHostCloseReason.NoPlayableSeat;
                    Close();
                    return;
                }
                NormalizeSessionAgainstKind();
                EnsureKindPresentation();
                RefreshCash();
                UiLookup.SetText(_resultText, "");
                if (_resultText != null) _resultText.color = MiniGameUiStyle.Text;
                ResetResultPulse();
                ResetResultBand();
                UiLookup.SetText(_cardLabelText, "");
                UpdateBetDisplay();
                RefreshStartVisibility();
                Transform panelRoot = UiLookup.FindChild(transform, "MiniGamePanel");
                UiLookup.SetText(_tableText, "");
                // FIX-21: açılışta bayat aksiyon butonlarını temizle ve boş
                // sonuç/aksiyon bantlarını ipuçlarıyla doldur.
                RefreshTable();
                if (panelRoot != null) ApplyHostLayout(panelRoot);
            }
            finally
            {
                _openTransition = false;
            }
        }

        public void Close()
        {
            bool wasActive = gameObject.activeSelf;
            IsOpen = false;
            _activeSession = null;
            _seatedPlacement = null;
            _settled = false;
            ResetResultPulse();
            ApplyContextPause(false);
            if (_planPanelHiddenByHost && _planPanel != null) _planPanel.gameObject.SetActive(true);
            _planPanelHiddenByHost = false;
            if (wasActive) gameObject.SetActive(false);
        }

        private void ResetResultPulse()
        {
            _resultPulseElapsed = ResultPulseDurationSeconds;
            if (_resultText != null) _resultText.rectTransform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (!_openTransition)
            {
                if (!IsOpen)
                {
                    if (gameObject.activeSelf) gameObject.SetActive(false);
                    return;
                }
                if (!CanStayOpenNow())
                {
                    LastCloseReason = MiniGameHostState.Evaluate(BuildContext());
                    Close();
                    return;
                }
            }
            if (_resultPulseElapsed >= ResultPulseDurationSeconds || _resultText == null) return;
            _resultPulseElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_resultPulseElapsed / ResultPulseDurationSeconds);
            float scale = 1f + 0.18f * Mathf.Sin(t * Mathf.PI);
            _resultText.rectTransform.localScale = new Vector3(scale, scale, 1f);
            if (t >= 1f) _resultText.rectTransform.localScale = Vector3.one;
        }

        // Panel Close() dışında kapanırsa (sahne/başka yol) dış duraklatma
        // gece akışını kalıcı durdurmasın.
        private void OnDisable()
        {
            if (IsOpen)
            {
                IsOpen = false;
                _activeSession = null;
                _seatedPlacement = null;
                _settled = false;
                ApplyContextPause(false);
            }
            if (_planPanelHiddenByHost && _planPanel != null) _planPanel.gameObject.SetActive(true);
            _planPanelHiddenByHost = false;
        }

        // BUG-16: "Sit down" yalnız el başlamamışken görünür; el sürerken ve
        // sonuç gösterilirken gizlenir (sonuç metniyle aynı anda aktif kalmaz).
        private void RefreshStartVisibility()
        {
            bool resolved = _settled || (_activeSession != null
                && _activeSession.State == MiniGameSessionState.Resolved);
            bool handActive = _activeSession != null && !resolved;
            bool seatReady = !HasSeatGateActive() || _seatedPlacement != null;
            bool showStart = !handActive && !resolved && seatReady;
            if (_startButton != null) _startButton.gameObject.SetActive(showStart);
            if (_betInput != null) _betInput.interactable = showStart;
            if (_rouletteBetInput != null) _rouletteBetInput.interactable = showStart;
            Transform chipsRoot = UiLookup.FindChild(transform, "BetChipsRoot");
            if (chipsRoot != null)
            {
                UnityEngine.UI.Button[] chipButtons = chipsRoot.GetComponentsInChildren<UnityEngine.UI.Button>(true);
                for (int i = 0; i < chipButtons.Length; i++)
                {
                    if (chipButtons[i] != null) chipButtons[i].interactable = showStart;
                }
            }
        }

        private void SelectKind(GameKind kind)
        {
            if (!IsOpen) return;
            AudioManager.Click();
            if (!MiniGameVisualPlanner.IsHostGameKind(kind)) return;
            if (HasSeatGateActive() && FirstSeatForKind(PlayablePlacements(), kind) == null)
            {
                // Sekme pasifken (koltuk yokken) tür değişmez; başlık/içerik korunur.
                ShowStatus("No ready table for that game here.");
                return;
            }
            if (_activeSession != null && _activeSession.State != MiniGameSessionState.Resolved)
            {
                ShowStatus("Finish the hand first.");
                return;
            }
            if (kind != _selectedKind || _activeSession != null) ResetActiveSession();
            _selectedKind = kind;
            _seatedPlacement = FirstSeatForKind(PlayablePlacements(), kind);
            EnsureKindPresentation();
            RefreshTable();
        }

        private void OnStartClicked()
        {
            if (!IsOpen) return;
            AudioManager.Click();
            GameState state = _session != null ? _session.State : null;
            if (state == null) { ShowStatus("No active game."); return; }
            if (!CanStayOpenNow()) { Close(); return; }

            int bet = ParseBet();
            if (bet <= 0) { ShowStatus("Enter a bet amount."); return; }
            if (bet > state.Resources.Cash)
            {
                ShowStatus("Not enough cash for that bet.");
                return;
            }

            GameDefinitionData definition = null;
            if (_session.Catalog != null)
            {
                _session.Catalog.TryGetGameByKind(_selectedKind, out definition);
            }
            // H-11: el, seçili türün hazır koltuğundan başlar; kural/RTP o
            // eşyanın varyantından (yoksa tanım varsayılanından) gelir.
            string variantId = "";
            float targetRtp = 0.92f;
            MiniGameVisualPlanner.ResolveSeatRule(null, definition, out variantId, out targetRtp);
            if (HasSeatGateActive())
            {
                List<ItemPlacementState> playable = PlayablePlacements();
                ItemPlacementState seat = _seatedPlacement;
                if (seat == null || !SeatStillPlayable(playable, seat)
                    || MiniGameVisualPlanner.ResolvePlacementKind(seat, _session.Catalog) != _selectedKind)
                {
                    seat = FirstSeatForKind(playable, _selectedKind);
                }
                if (seat == null)
                {
                    ShowStatus("No ready table for that game here.");
                    return;
                }
                _seatedPlacement = seat;
                MiniGameVisualPlanner.ResolveSeatRule(seat, definition, out variantId, out targetRtp);
            }
            _activeSession = _factory.CreateSession(_selectedKind, definition);
            if (_activeSession == null)
            {
                ShowStatus("This game is not available here yet.");
                return;
            }
            _settled = false;
            _activeSession.StartRound(bet, variantId, targetRtp, CreatePlayerRng());
            BindConcreteView(_activeSession);
            PlayStartSound(_selectedKind);
            UiLookup.SetText(_resultText, "");
            if (_resultText != null) _resultText.color = MiniGameUiStyle.Text;
            ResetResultBand();
            // Doğal blackjack / krupiye blackjack gibi anında çözülen eller de
            // Settle'dan geçer: bahis kasaya işlenir, sonuç bandı + PAYOUT/NET yazılır.
            if (_activeSession.State == MiniGameSessionState.Resolved && _activeSession.Result != null)
            {
                Settle(_activeSession.Result);
            }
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
            if (_activeSession != null && _activeSession.Kind != _selectedKind) ResetActiveSession();
            UpdateBetDisplay();
            UiLookup.ClearChildren(_actionsRoot);
            if (_activeSession == null)
            {
                UiLookup.SetText(_tableText, "");
                RefreshStartVisibility();
                EnsureKindPresentation();
                RefreshVisualsForCurrent();
                RefreshBandHints();
                return;
            }

            UiLookup.SetText(_tableText, DescribeSession(_activeSession));
            var actions = _activeSession.AvailableActions;
            int enabledActionCount = 0;
            if (actions != null && _actionsRoot != null)
            {
                var enabled = new List<MiniGameActionDefinition>();
                for (int i = 0; i < actions.Count; i++)
                {
                    MiniGameActionDefinition action = actions[i];
                    if (action != null && action.Enabled) enabled.Add(action);
                }
                enabledActionCount = enabled.Count;
                const float availableWidth = 1300f;
                const float gap = 14f;
                const float height = MiniGameHostLayout.ActionHeight;
                float width = enabled.Count > 0
                    ? Mathf.Min(300f, (availableWidth - (enabled.Count - 1) * gap) / enabled.Count)
                    : 240f;
                float total = enabled.Count * width + Mathf.Max(0, enabled.Count - 1) * gap;
                float startX = (availableWidth - total) * 0.5f;
                for (int i = 0; i < enabled.Count; i++)
                {
                    MiniGameActionDefinition action = enabled[i];
                    string actionId = action.ActionId;
                    string label = string.IsNullOrEmpty(action.LabelEn) ? actionId : action.LabelEn;
                    if (action.RequiresKeyboard) label += " [keyboard]";
                    Color bg;
                    Color fg;
                    ActionStyleFor(actionId, out bg, out fg);
                    Button button = MiniGameUiStyle.CreateSolidButton(_actionsRoot, "Action_" + actionId, label.ToUpperInvariant(),
                        bg, fg, startX + i * (width + gap), 0f, width, height, MiniGameHostLayout.ActionFontSize, delegate
                        {
                            AudioManager.Click();
                            ActOnSession(actionId, action.RequiresKeyboard);
                        }, ActionPillSprite(), ActionIconFor(actionId));
                    // BUG-R2-06: bahissiz rulet spin'i pasif buton olsun.
                    if (button != null && IsRouletteSpinBlocked(actionId)) button.interactable = false;
                }
            }
            // FIX-15: el çözüldükten sonra aksiyon bandı boş kalmasın; aynı bantta
            // "SPIN AGAIN"/"PLAY AGAIN" ile yeni el başlatılabilir (rulet 13 dengesi).
            bool seatReadyForAgain = !HasSeatGateActive() || _seatedPlacement != null;
            if (_actionsRoot != null && seatReadyForAgain && MiniGameHostState.ShouldShowPlayAgain(
                _activeSession != null, _activeSession != null && _activeSession.State == MiniGameSessionState.Resolved,
                enabledActionCount))
            {
                const float againWidth = 300f;
                float againX = (1300f - againWidth) * 0.5f;
                MiniGameUiStyle.CreateSolidButton(_actionsRoot, "Action_play_again",
                    MiniGameHostState.PlayAgainLabel(_selectedKind), MiniGameUiStyle.Success, MiniGameUiStyle.Ink,
                    againX, 0f, againWidth, MiniGameHostLayout.ActionHeight, MiniGameHostLayout.ActionFontSize,
                    delegate
                    {
                        if (!IsOpen) return;
                        OnStartClicked();
                    }, ActionPillSprite());
            }
            RefreshBandHints();
            RefreshCash();
            RefreshStartVisibility();
            EnsureKindPresentation();
            RefreshVisualsForCurrent();
        }

        private Sprite ActionPillSprite()
        {
            return _visuals != null ? _visuals.ActionPillSprite : null;
        }

        /// <summary>
        /// FIX-21: sonuç ve aksiyon şeritleri hiçbir durumda boş kalmaz.
        /// Gerçek sonuç/uyarı metni varsa dokunulmaz; yoksa kısa bağlam ipucu yazılır.
        /// </summary>
        private void RefreshBandHints()
        {
            bool resolved = _activeSession != null && _activeSession.State == MiniGameSessionState.Resolved;
            if (_resultText != null && string.IsNullOrEmpty(_resultText.text))
            {
                _resultText.text = MiniGameHostState.ResultHintFor(_selectedKind, _activeSession != null, resolved);
                _resultText.color = MiniGameUiStyle.Muted;
            }
            if (_actionsRoot == null || _actionsRoot.childCount > 0) return;
            TextMeshProUGUI hint = MiniGameUiStyle.CreateText(_actionsRoot, "ActionBandHint",
                MiniGameHostState.ActionHint(_selectedKind, _activeSession != null, resolved),
                20f, MiniGameUiStyle.Muted);
            hint.fontStyle = FontStyles.Bold;
            hint.alignment = TextAlignmentOptions.Center;
            hint.enableAutoSizing = true;
            hint.fontSizeMax = 20f;
            hint.fontSizeMin = 18f;
            hint.textWrappingMode = TextWrappingModes.NoWrap;
            hint.overflowMode = TextOverflowModes.Ellipsis;
            MiniGameUiStyle.Stretch(hint.rectTransform, 8f, 2f);
        }

        private void ActionStyleFor(string actionId, out Color background, out Color foreground)
        {
            background = MiniGameUiStyle.Row;
            foreground = MiniGameUiStyle.Text;
            if (actionId == MiniGameActionIds.Hit
                || actionId == MiniGameActionIds.GuessHigh
                || actionId == MiniGameActionIds.Roll
                || actionId == MiniGameActionIds.Spin)
            {
                // Birincil/olumlu eylem: yeşil kapsül + koyu mürekkep.
                background = MiniGameUiStyle.Success;
                foreground = MiniGameUiStyle.Ink;
                return;
            }
            if (actionId == MiniGameActionIds.Stand)
            {
                // UI-G4: blackjack STAND altın kapsül (HIT yeşil, STAND altın, DOUBLE krem).
                background = MiniGameUiStyle.Gold;
                foreground = MiniGameUiStyle.Ink;
                return;
            }
            if (actionId == MiniGameActionIds.DoubleDown)
            {
                // Krem kapsül: ikincil ama altın çerçeveli.
                background = MiniGameUiStyle.Cream;
                foreground = MiniGameUiStyle.Ink;
                return;
            }
            if (actionId == MiniGameActionIds.GuessLow)
            {
                background = MiniGameUiStyle.Danger;
                foreground = MiniGameUiStyle.Cream;
                return;
            }
            if (actionId == MiniGameActionIds.CashOut)
            {
                background = MiniGameUiStyle.Gold;
                foreground = MiniGameUiStyle.Ink;
                return;
            }
        }

        /// <summary>UI-G4: eylem kapsüllerinin ikonları (HIT +, STAND ■, DOUBLE ═, HIGHER ▲, LOWER ▼, SPIN coin).</summary>
        private static MiniGameIconKind ActionIconFor(string actionId)
        {
            if (actionId == MiniGameActionIds.Hit) return MiniGameIconKind.Plus;
            if (actionId == MiniGameActionIds.Stand) return MiniGameIconKind.Stop;
            if (actionId == MiniGameActionIds.DoubleDown) return MiniGameIconKind.Double;
            if (actionId == MiniGameActionIds.GuessHigh) return MiniGameIconKind.Up;
            if (actionId == MiniGameActionIds.GuessLow) return MiniGameIconKind.Down;
            if (actionId == MiniGameActionIds.CashOut) return MiniGameIconKind.Coin;
            if (actionId == MiniGameActionIds.Spin) return MiniGameIconKind.Coin;
            if (actionId == MiniGameActionIds.Roll) return MiniGameIconKind.Coin;
            return MiniGameIconKind.None;
        }

        private bool IsRouletteSpinBlocked(string actionId)
        {
            var roulette = _activeSession as RouletteSession;
            return roulette != null && actionId == MiniGameActionIds.Spin && !roulette.CanSpin(SelectedRouletteBetCode);
        }

        private void ActOnSession(string actionId, bool requiresKeyboard)
        {
            if (_activeSession == null) return;
            if (requiresKeyboard)
            {
                ShowStatus("This action needs the keyboard challenge.");
                return;
            }
            var action = new MiniGameAction();
            action.ActionId = actionId;
            if (actionId == MiniGameActionIds.PlaceBet)
            {
                action.StringValue = SelectedRouletteBetCode;
            }
            else if (actionId == MiniGameActionIds.Spin)
            {
                // Referans R-21: çuhada seçili bahis tek adımda SPIN ile oynanır.
                var activeRoulette = _activeSession as RouletteSession;
                if (activeRoulette != null && string.IsNullOrEmpty(activeRoulette.CurrentBetType))
                {
                    action.StringValue = SelectedRouletteBetCode;
                }
            }
            // BUG-R2-06: bahissiz spin oturum istisnasini disari tasimaz;
            // kullaniciya durum doner ve panel tazelenir.
            if (IsRouletteSpinBlocked(actionId))
            {
                ShowStatus("Place a roulette bet first.");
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
                ShowStatus(string.IsNullOrEmpty(ex.Message) ? "That move is not possible right now." : ex.Message);
                RefreshTable();
                return;
            }
            catch (ArgumentException ex)
            {
                ShowStatus(string.IsNullOrEmpty(ex.Message) ? "That move is not possible right now." : ex.Message);
                RefreshTable();
                return;
            }
            PlayActionSound(actionId, _activeSession.Kind);
            BindConcreteView(_activeSession);
            if (_activeSession.State == MiniGameSessionState.Resolved)
            {
                Settle(result != null ? result : _activeSession.Result);
            }
            RefreshTable();
        }

        // FP-6: mini oyun hamlesinin masa sesi (kart koyma/kaydirma, fis, zar, slot).
        private void PlayActionSound(string actionId, GameKind kind)
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null || string.IsNullOrEmpty(actionId)) return;
            if (actionId == MiniGameActionIds.Hit
                || actionId == MiniGameActionIds.GuessHigh
                || actionId == MiniGameActionIds.GuessLow
                || actionId == MiniGameActionIds.DoubleDown
                || actionId == MiniGameActionIds.Draw)
            {
                audio.PlayCardPlace();
            }
            else if (actionId == MiniGameActionIds.Deal)
            {
                audio.PlayCard();
            }
            else if (actionId == MiniGameActionIds.Stand)
            {
                audio.PlayCardSlide();
            }
            else if (actionId == MiniGameActionIds.PlaceBet)
            {
                audio.PlayChipLay();
            }
            else if (actionId == MiniGameActionIds.Spin)
            {
                if (kind == GameKind.Slot) audio.PlaySlotSpin();
                else audio.PlayDiceShake();
            }
            else if (actionId == MiniGameActionIds.Roll)
            {
                audio.PlayDice();
            }
            else if (actionId == MiniGameActionIds.CashOut)
            {
                audio.PlayChipHandle();
            }
            else
            {
                audio.PlayChipLay(0.7f);
            }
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
                CoinFlyFx.PlayFrom(_resultText != null ? _resultText.transform : transform, result.NetProfit);
                _session.RaiseStateChanged();
            }
            bool jackpot = MiniGameVisualPlanner.IsJackpotWin(result.NetProfit, result.Bet);
            AudioManager audio = AudioManager.Instance;
            if (audio != null)
            {
                if (jackpot)
                {
                    audio.PlayJackpot();
                    audio.PlayWinPayout(0.9f);
                }
                else if (result.NetProfit > 0)
                {
                    // FP-6: kazanc/odeme sesi (chips-stack + chips-collide havuzu).
                    audio.PlayWinPayout();
                }
            }
            // H-16: kazanç altın/yeşil, kayıp kırmızı; büyük kazançta nabız.
            if (_resultText != null)
            {
                _resultText.color = ResultColorFor(result.NetProfit, result.Bet);
            }
            ApplyResultBand(result);
            if (jackpot) MiniGameJuiceFx.PlayBigWin(transform);
            else if (result.NetProfit < 0) MiniGameJuiceFx.PlayLoss(transform);
            if (jackpot)
            {
                _resultPulseElapsed = 0f;
                if (_visuals != null) _visuals.PulseResult();
            }
            UiLookup.SetText(_resultText, MiniGameHostState.ResultLine(result));
        }

        /// <summary>
        /// UI-G4: sonuç şeridi renkli şerit + kısa nabız (WIN yeşil, LOSE kırmızı,
        /// PUSH/berabere lacivert). Şerit metni zemin üzerinde ≥4.5:1 kalır.
        /// </summary>
        private void ApplyResultBand(MiniGameRoundResult result)
        {
            if (_resultBannerImage == null || result == null) return;
            if (!_resultBannerCaptured)
            {
                _resultBannerBaseColor = _resultBannerImage.color;
                _resultBannerCaptured = true;
            }
            string token = MiniGameVisualPlanner.ResultColorToken(result.NetProfit, result.Bet);
            _resultBannerImage.color = MiniGameJuice.ResultBandColor(token);
            if (_resultText != null) _resultText.color = MiniGameJuice.ResultBandTextColor(token);
            UiPopTween.Ensure(_resultBannerImage.gameObject)
                .PlayPulse(MiniGameJuiceMath.BannerPulseAmplitude, MiniGameJuiceMath.BannerPulseDuration);
        }

        private void PlayPanelIntro()
        {
            Transform panelRoot = UiLookup.FindChild(transform, "MiniGamePanel");
            if (panelRoot == null) return;
            // UI-G4: modal açılışı 0.98 → 1.0 ölçek + kısa alfa (0.18 sn, abartısız).
            UiPopTween.Ensure(panelRoot.gameObject).PlayPanelIntro(PopMath.PanelIntroDuration, true);
        }

        private void ResetResultBand()
        {
            if (_resultBannerImage == null) return;
            if (_resultBannerCaptured) _resultBannerImage.color = _resultBannerBaseColor;
        }

        private static Color ResultColorFor(int netProfit, int bet)
        {
            switch (MiniGameVisualPlanner.ResultColorToken(netProfit, bet))
            {
                case "gold": return MiniGameUiStyle.Gold;
                case "green": return MiniGameUiStyle.SuccessText;
                case "red": return MiniGameUiStyle.DangerText;
                default: return MiniGameUiStyle.Text;
            }
        }

        private string DescribeSession(IMiniGameSession session)
        {
            var builder = new StringBuilder();
            builder.Append(session.Kind).Append(" · bet ").Append(HudTextFormatter.FormatCash(session.Bet));
            var hiLo = session as HiLoSession;
            if (hiLo != null)
            {
                builder.Append("\nCard: ").Append(CardLabel(hiLo.CurrentCard))
                    .Append(" · multiplier ").Append(HudTextFormatter.FormatMultiplier(hiLo.CurrentMultiplier));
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
                string key = MiniGameVisualPlanner.NormalizeCardSpriteKey(candidates[i]);
                if (CardSpritesByCode.TryGetValue(key, out sprite) && sprite != null) return sprite;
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
                    // FP-6: karistirma + kart dagitma.
                    audio.PlayCardShuffle();
                    audio.PlayCardPlace();
                    break;
                case GameKind.Roulette:
                    audio.PlayChipLay();
                    break;
                case GameKind.Slot:
                    audio.PlaySlotSpin();
                    break;
                default:
                    audio.PlayChipLay();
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

        private void ShowStatus(string message)
        {
            UiLookup.SetText(_resultText, message ?? "");
            if (_resultText != null) _resultText.color = MiniGameUiStyle.DangerText;
            ResetResultPulse();
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }

        // ------------------------------------------------------------ panel iskeleti + düzen normalizasyonu

        private RectTransform EnsureRectNode(Transform parent, string name)
        {
            Transform found = UiLookup.FindChild(parent, name);
            if (found == null)
            {
                var obj = new GameObject(name, typeof(RectTransform));
                obj.transform.SetParent(parent, false);
                return obj.GetComponent<RectTransform>();
            }
            return found.GetComponent<RectTransform>();
        }

        private Image EnsureImageNode(Transform parent, string name, Color color, bool withOutline,
            Color outlineColor, float outlineAlpha)
        {
            Transform found = UiLookup.FindChild(parent, name);
            GameObject obj = found != null ? found.gameObject : null;
            if (obj == null)
            {
                obj = new GameObject(name, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(parent, false);
            }
            Image image = obj.GetComponent<Image>();
            if (image == null) image = obj.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            Outline outline = obj.GetComponent<Outline>();
            if (withOutline)
            {
                if (outline == null) outline = obj.AddComponent<Outline>();
                outline.effectDistance = new Vector2(1f, -1f);
                outline.effectColor = new Color(outlineColor.r, outlineColor.g, outlineColor.b, outlineAlpha);
            }
            return image;
        }

        private TextMeshProUGUI EnsureTextNode(Transform parent, string name, string defaultText,
            float fontSize, float minFontSize, Color color, TextAlignmentOptions alignment, FontStyles style)
        {
            Transform found = UiLookup.FindChild(parent, name);
            TextMeshProUGUI text = found != null ? found.GetComponent<TextMeshProUGUI>() : null;
            if (text == null)
            {
                var obj = new GameObject(name, typeof(RectTransform));
                obj.transform.SetParent(parent, false);
                text = obj.AddComponent<TextMeshProUGUI>();
                text.text = defaultText ?? "";
                UiFontRegistry.ApplyBody(text);
            }
            StyleHostText(text, fontSize, minFontSize, color, alignment, style);
            return text;
        }

        private static void StyleHostText(TextMeshProUGUI text, float fontSize, float minFontSize,
            Color color, TextAlignmentOptions alignment, FontStyles style)
        {
            if (text == null) return;
            text.fontSize = fontSize;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = Mathf.Min(minFontSize, fontSize);
            text.enableAutoSizing = true;
            text.alignment = alignment;
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.color = color;
            text.fontStyle = style;
            text.raycastTarget = false;
        }

        private Button EnsureButtonNode(Transform parent, string name, string label, Color background,
            Color foreground, Color outlineColor, float fontSize, float minFontSize)
        {
            Transform found = UiLookup.FindChild(parent, name);
            GameObject obj = found != null ? found.gameObject : null;
            if (obj == null)
            {
                obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
                obj.transform.SetParent(parent, false);
            }
            Image image = obj.GetComponent<Image>();
            if (image == null) image = obj.AddComponent<Image>();
            image.color = background;
            Outline outline = obj.GetComponent<Outline>();
            if (outline == null) outline = obj.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.75f);
            Button button = obj.GetComponent<Button>();
            if (button == null) button = obj.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f),
                pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.72f, 0.72f, 0.72f, 0.85f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            if (obj.GetComponent<UiButtonHover>() == null) obj.AddComponent<UiButtonHover>();
            TextMeshProUGUI labelText = UiLookup.FindText(obj.transform, "Label");
            if (labelText == null)
            {
                var labelObj = new GameObject("Label", typeof(RectTransform));
                labelObj.transform.SetParent(obj.transform, false);
                labelText = labelObj.AddComponent<TextMeshProUGUI>();
                labelText.text = label ?? "";
                UiFontRegistry.ApplyBody(labelText);
            }
            if (labelText.font == null) UiFontRegistry.ApplyBody(labelText);
            if (!string.IsNullOrEmpty(label)) labelText.text = label;
            StyleHostText(labelText, fontSize, minFontSize, foreground, TextAlignmentOptions.Center, FontStyles.Bold);
            StretchChild(labelText.rectTransform, 6f, 2f);
            return button;
        }

        private static void StretchChild(RectTransform rect, float horizontal, float vertical)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontal, vertical);
            rect.offsetMax = new Vector2(-horizontal, -vertical);
        }

        private void EnsureHiddenInput(Transform parent, string name, string initialText, float x, float y)
        {
            Transform found = UiLookup.FindChild(parent, name);
            TMP_InputField input = found != null ? found.GetComponent<TMP_InputField>() : null;
            if (input == null)
            {
                var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(parent, false);
                var image = obj.GetComponent<Image>();
                image.color = new Color(0f, 0f, 0f, 0f);
                image.raycastTarget = false;
                input = obj.AddComponent<TMP_InputField>();
                input.text = initialText ?? "";
                var textObj = new GameObject("Text", typeof(RectTransform));
                textObj.transform.SetParent(obj.transform, false);
                var tmp = textObj.AddComponent<TextMeshProUGUI>();
                tmp.fontSize = 10f;
                tmp.color = new Color(0f, 0f, 0f, 0f);
                tmp.raycastTarget = false;
                UiFontRegistry.ApplyBody(tmp);
                input.textComponent = tmp;
                PlaceTopLeft(obj.GetComponent<RectTransform>(), x, y, 10f, 10f);
                return;
            }
            // Eski prefabda görünür input kutusu olabilir: tamamen saydam + 10x10.
            Image existingImage = input.GetComponent<Image>();
            if (existingImage != null)
            {
                existingImage.color = new Color(0f, 0f, 0f, 0f);
                existingImage.raycastTarget = false;
            }
            if (input.textComponent != null)
            {
                input.textComponent.color = new Color(0f, 0f, 0f, 0f);
                input.textComponent.raycastTarget = false;
            }
            if (input.placeholder != null)
            {
                input.placeholder.color = new Color(0f, 0f, 0f, 0f);
            }
            PlaceTopLeft(input.GetComponent<RectTransform>(), x, y, 10f, 10f);
        }

        private static void StyleTabLabel(TextMeshProUGUI label)
        {
            if (label == null) return;
            // YP7-04: BLACKJACK 18 px sabit; otomatik küçültme/ellipsis harf düşürmesin.
            label.fontSize = MiniGameHostLayout.TabFontSize;
            label.fontSizeMin = MiniGameHostLayout.TabFontSize;
            label.fontSizeMax = MiniGameHostLayout.TabFontSize;
            label.enableAutoSizing = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.alignment = TextAlignmentOptions.Center;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.characterSpacing = 1.0f;
            label.fontStyle = FontStyles.Bold;
            StretchChild(label.rectTransform, 4f, 1f);
        }

        private static void ReparentIfFound(Transform scope, Transform newParent, string childName)
        {
            if (scope == null || newParent == null || string.IsNullOrEmpty(childName)) return;
            Transform existing = UiLookup.FindChild(scope, childName);
            if (existing == null || existing == newParent || existing.parent == newParent) return;
            existing.SetParent(newParent, false);
        }

        private void EnsurePanelFramework()
        {
            if (_frameworkEnsured) return;
            _frameworkEnsured = true;

            Transform panelRoot = UiLookup.FindChild(transform, "MiniGamePanel");
            GameObject panelObj;
            if (panelRoot == null)
            {
                panelObj = new GameObject("MiniGamePanel", typeof(RectTransform), typeof(Image), typeof(Outline));
                panelObj.transform.SetParent(transform, false);
                panelRoot = panelObj.transform;
                var image = panelObj.GetComponent<Image>();
                image.color = UiTheme.Navy800;
                var outline = panelObj.GetComponent<Outline>();
                outline.effectDistance = new Vector2(2f, -2f);
                outline.effectColor = new Color(UiTheme.GoldBorder.r, UiTheme.GoldBorder.g, UiTheme.GoldBorder.b, 0.85f);
            }

            // ModalDim eski prefabda varsa korunur; yoksa eklenir.
            if (UiLookup.FindChild(transform, "ModalDim") == null && transform != panelRoot)
            {
                var dim = new GameObject("ModalDim", typeof(RectTransform), typeof(Image));
                dim.transform.SetParent(transform, false);
                dim.transform.SetAsFirstSibling();
                var dimImage = dim.GetComponent<Image>();
                dimImage.color = UiTheme.ModalDimColor;
                dimImage.raycastTarget = false;
                var dimRect = dim.GetComponent<RectTransform>();
                dimRect.anchorMin = Vector2.zero;
                dimRect.anchorMax = Vector2.one;
                dimRect.offsetMin = Vector2.zero;
                dimRect.offsetMax = Vector2.zero;
            }

            EnsureImageNode(panelRoot, "HeaderBand", MiniGameUiStyle.Header, true,
                MiniGameUiStyle.GoldBorder, 0.30f).transform.SetAsFirstSibling();

            TextMeshProUGUI titleText = EnsureTextNode(panelRoot, "TitleText", "HI-LO MINI-GAME",
                MiniGameHostLayout.TitleFontSize, MiniGameHostLayout.TitleFontSizeMin,
                MiniGameUiStyle.Text, TextAlignmentOptions.Center, FontStyles.Bold);
            titleText.characterSpacing = 1.5f;
            titleText.overflowMode = TextOverflowModes.Overflow;
            EnsureTextNode(panelRoot, "CashText", "", MiniGameHostLayout.CashFontSize, 18f,
                MiniGameUiStyle.Muted, TextAlignmentOptions.Left, FontStyles.Bold);
            EnsureButtonNode(panelRoot, "CloseButton", "X", MiniGameUiStyle.Row, MiniGameUiStyle.Text,
                MiniGameUiStyle.GoldBorder, MiniGameHostLayout.CloseFontSize, 18f);

            string[] kindNames = { "KindHiLoButton", "KindRouletteButton", "KindSlotButton", "KindBlackjackButton" };
            string[] kindLabels = { "HI-LO", "ROULETTE", "SLOT", "BLACKJACK" };
            for (int i = 0; i < kindNames.Length; i++)
            {
                Button tab = EnsureButtonNode(panelRoot, kindNames[i], kindLabels[i], MiniGameUiStyle.Row,
                    MiniGameUiStyle.Text, MiniGameUiStyle.GoldBorder, MiniGameHostLayout.TabFontSize,
                    MiniGameHostLayout.TabFontSizeMin);
                TextMeshProUGUI label = UiLookup.FindText(tab.transform, "Label");
                if (label != null)
                {
                    label.text = kindLabels[i];
                    StyleTabLabel(label);
                }
            }

            EnsureRectNode(panelRoot, "VisualTableRoot");

            Image resultBanner = EnsureImageNode(panelRoot, "ResultBanner", MiniGameUiStyle.Header, true,
                MiniGameUiStyle.GoldBorder, 0.45f);
            ReparentIfFound(panelRoot, resultBanner.transform, "ResultText");
            EnsureTextNode(resultBanner.transform, "ResultText", "",
                MiniGameHostLayout.ResultFontSize, MiniGameHostLayout.ResultFontSizeMin,
                MiniGameUiStyle.Text, TextAlignmentOptions.Center, FontStyles.Bold);

            Image betRail = EnsureImageNode(panelRoot, "BetRailCard", MiniGameUiStyle.Header, true,
                MiniGameUiStyle.GoldBorder, 0.35f);
            ReparentIfFound(panelRoot, betRail.transform, "BetLabel");
            ReparentIfFound(panelRoot, betRail.transform, "BetAmountText");
            ReparentIfFound(panelRoot, betRail.transform, "BetChipsRoot");
            ReparentIfFound(panelRoot, betRail.transform, "MaxBetText");
            ReparentIfFound(panelRoot, betRail.transform, "StartButton");
            ReparentIfFound(panelRoot, betRail.transform, "BetInput");
            EnsureTextNode(betRail.transform, "BetLabel", "BET",
                MiniGameHostLayout.BetLabelFontSize, 18f, MiniGameUiStyle.Muted,
                TextAlignmentOptions.Left, FontStyles.Bold);
            EnsureTextNode(betRail.transform, "BetAmountText", "$50",
                MiniGameHostLayout.BetAmountFontSize, 18f, MiniGameUiStyle.Gold,
                TextAlignmentOptions.Left, FontStyles.Bold);
            EnsureRectNode(betRail.transform, "BetChipsRoot");
            EnsureTextNode(betRail.transform, "MaxBetText", "Max $0",
                MiniGameHostLayout.MaxBetFontSize, 18f, MiniGameUiStyle.Muted,
                TextAlignmentOptions.Left, FontStyles.Bold);
            EnsureButtonNode(betRail.transform, "StartButton", "SIT DOWN",
                MiniGameUiStyle.Success, MiniGameUiStyle.Ink, MiniGameUiStyle.Success,
                MiniGameHostLayout.StartFontSize, MiniGameHostLayout.StartFontSizeMin);
            EnsureHiddenInput(betRail.transform, "BetInput", "50", 0f, 0f);

            EnsureRectNode(panelRoot, "ActionsRoot");

            RectTransform rouletteSection = EnsureRectNode(panelRoot, "RouletteBetSection");
            for (int i = rouletteSection.childCount - 1; i >= 0; i--)
            {
                Transform child = rouletteSection.GetChild(i);
                if (child.name != "RouletteBetInput") child.gameObject.SetActive(false);
            }
            Transform legacyRouletteLabel = UiLookup.FindChild(panelRoot, "RouletteBetLabel");
            if (legacyRouletteLabel != null) legacyRouletteLabel.gameObject.SetActive(false);
            EnsureHiddenInput(rouletteSection, "RouletteBetInput", "red", 0f, 0f);

            TextMeshProUGUI tableText = EnsureTextNode(panelRoot, "TableText", "",
                MiniGameHostLayout.TableCaptionFontSize, 18f, new Color(0f, 0f, 0f, 0f),
                TextAlignmentOptions.TopLeft, FontStyles.Normal);
            tableText.raycastTarget = false;

            ApplyHostLayout(panelRoot);
        }

        private static void ApplyHostLayout(Transform panelRoot)
        {
            if (panelRoot == null) return;
            var panelRect = panelRoot.GetComponent<RectTransform>();
            if (panelRect != null)
            {
                panelRect.anchorMin = new Vector2(0.5f, 0.5f);
                panelRect.anchorMax = new Vector2(0.5f, 0.5f);
                panelRect.pivot = new Vector2(0.5f, 0.5f);
                panelRect.anchoredPosition = Vector2.zero;
                panelRect.sizeDelta = new Vector2(MiniGameHostLayout.PanelWidth, MiniGameHostLayout.PanelHeight);
            }

            PlaceNode(panelRoot, "HeaderBand", MiniGameHostLayout.HeaderBand);
            PlaceNode(panelRoot, "TitleText", MiniGameHostLayout.Title);
            PlaceNode(panelRoot, "CashText", MiniGameHostLayout.Cash);
            PlaceNode(panelRoot, "CloseButton", MiniGameHostLayout.CloseButton);
            string[] kindNames = { "KindHiLoButton", "KindRouletteButton", "KindSlotButton", "KindBlackjackButton" };
            string[] kindLabels = { "HI-LO", "ROULETTE", "SLOT", "BLACKJACK" };
            for (int i = 0; i < kindNames.Length; i++)
            {
                PlaceNode(panelRoot, kindNames[i], MiniGameHostLayout.TabRect(i));
                Transform tab = UiLookup.FindChild(panelRoot, kindNames[i]);
                if (tab == null) continue;
                TextMeshProUGUI label = UiLookup.FindText(tab, "Label");
                if (label != null)
                {
                    if (string.IsNullOrEmpty(label.text)) label.text = kindLabels[i];
                    StyleTabLabel(label);
                }
            }
            Transform titleNode = UiLookup.FindChild(panelRoot, "TitleText");
            if (titleNode != null)
            {
                TextMeshProUGUI title = titleNode.GetComponent<TextMeshProUGUI>();
                if (title != null)
                {
                    StyleHostText(title, MiniGameHostLayout.TitleFontSize, MiniGameHostLayout.TitleFontSizeMin,
                        MiniGameUiStyle.Text, TextAlignmentOptions.Center, FontStyles.Bold);
                    title.characterSpacing = 1.5f;
                    title.overflowMode = TextOverflowModes.Overflow;
                }
            }

            Transform visualRoot = UiLookup.FindChild(panelRoot, "VisualTableRoot");
            PlaceNode(panelRoot, "VisualTableRoot", MiniGameHostLayout.VisualTable);

            Transform resultBanner = UiLookup.FindChild(panelRoot, "ResultBanner");
            PlaceNode(panelRoot, "ResultBanner", MiniGameHostLayout.ResultBanner);
            if (resultBanner != null)
            {
                Transform st = resultBanner.Find("ResultText");
                TextMeshProUGUI resultText = st != null ? st.GetComponent<TextMeshProUGUI>() : null;
                if (resultText != null)
                {
                    UiLayoutRect rel = MiniGameHostLayout.RelativeTo(MiniGameHostLayout.ResultText, MiniGameHostLayout.ResultBanner);
                    PlaceFixedRect(resultText.rectTransform, rel);
                }
            }

            Transform betRail = UiLookup.FindChild(panelRoot, "BetRailCard");
            PlaceNode(panelRoot, "BetRailCard", MiniGameHostLayout.BetRail);
            if (betRail != null)
            {
                PlaceRelative(betRail, "BetLabel", MiniGameHostLayout.BetLabel, MiniGameHostLayout.BetRail);
                PlaceRelative(betRail, "BetAmountText", MiniGameHostLayout.BetAmount, MiniGameHostLayout.BetRail);
                PlaceRelative(betRail, "BetChipsRoot", MiniGameHostLayout.BetChipsRoot, MiniGameHostLayout.BetRail);
                PlaceRelative(betRail, "MaxBetText", MiniGameHostLayout.MaxBet, MiniGameHostLayout.BetRail);
                PlaceRelative(betRail, "StartButton", MiniGameHostLayout.StartButton, MiniGameHostLayout.BetRail);
                PlaceRelative(betRail, "BetInput", new UiLayoutRect(0f, 0f, 10f, 10f), MiniGameHostLayout.BetRail);
            }

            PlaceNode(panelRoot, "ActionsRoot", MiniGameHostLayout.ActionsRoot);

            Transform rouletteSection = UiLookup.FindChild(panelRoot, "RouletteBetSection");
            if (rouletteSection != null)
            {
                PlaceFixedRect(rouletteSection.GetComponent<RectTransform>(), new UiLayoutRect(0f, 0f, 10f, 10f));
                Transform input = rouletteSection.Find("RouletteBetInput");
                if (input != null) PlaceFixedRect(input.GetComponent<RectTransform>(), new UiLayoutRect(0f, 0f, 10f, 10f));
            }
            Transform tableText = UiLookup.FindChild(panelRoot, "TableText");
            if (tableText != null)
            {
                PlaceFixedRect(tableText.GetComponent<RectTransform>(), new UiLayoutRect(0f, 0f, 8f, 8f));
                TextMeshProUGUI tmp = tableText.GetComponent<TextMeshProUGUI>();
                if (tmp != null) tmp.color = new Color(0f, 0f, 0f, 0f);
                tableText.gameObject.SetActive(false);
            }
            if (visualRoot != null)
            {
                RectTransform vr = visualRoot.GetComponent<RectTransform>();
                if (vr != null)
                {
                    vr.anchorMin = new Vector2(0f, 1f);
                    vr.anchorMax = new Vector2(0f, 1f);
                    vr.pivot = new Vector2(0f, 1f);
                    vr.anchoredPosition = new Vector2(MiniGameHostLayout.VisualTable.X, -MiniGameHostLayout.VisualTable.Y);
                    vr.sizeDelta = new Vector2(MiniGameHostLayout.VisualTable.Width, MiniGameHostLayout.VisualTable.Height);
                }
            }
        }

        private static void PlaceNode(Transform panelRoot, string childName, UiLayoutRect localRect)
        {
            Transform child = UiLookup.FindChild(panelRoot, childName);
            if (child == null) return;
            PlaceFixedRect(child.GetComponent<RectTransform>(), localRect);
        }

        private static void PlaceRelative(Transform parent, string childName, UiLayoutRect absRect, UiLayoutRect parentAbs)
        {
            Transform child = UiLookup.FindChild(parent, childName);
            if (child == null) return;
            PlaceFixedRect(child.GetComponent<RectTransform>(), MiniGameHostLayout.RelativeTo(absRect, parentAbs));
        }

        private static void PlaceFixedRect(RectTransform rect, UiLayoutRect r)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(r.X, -r.Y);
            rect.sizeDelta = new Vector2(r.Width, r.Height);
        }
    }
}
