using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Şehir haritası ekranı (UX-E / H-18, D-13; RP-4 diorama düzeni):
    /// sol-orta 16:9 map_city_overview dioraması üzerinde renkli yüzen
    /// pinler + krem etiket kapsülleri + YOU balonu; sağda CITY LEADERBOARD
    /// ve CITY MILESTONES kartları; sol üstte CITY OVERVIEW başlığı, sol
    /// altta MAP ZOOM / mahalle kapsülü; sağ altta RETURN TO CASINO + WORLD
    /// STATS. Seçili pin için krem detay kartı + Buy/Relocate ve W2c taşınma
    /// onay penceresi korunur. Yeni nesneler yoksa (eski prefab) VenuesRoot
    /// liste davranışına düşer.
    /// </summary>
    public class CityMapPanel : MonoBehaviour
    {
        // Harita kökü ölçüsü (SceneBuilder.CityMap ile aynı 16:9 oran).
        public const float MapWidth = 1380f;
        public const float MapHeight = 776f;
        // HCI18-R4 sağ sütun kart ölçüleri (SceneBuilder.CityMap + düzen testleri).
        // ui_panel_frame_ai_dark 9-slice iç altın çizgisi kart içinde ~26..29 px'te
        // olduğundan başlık/ikon güvenli üst payı 32 px'ten başlar; kartlar 152..970
        // aralığına (alt aksiyon çubuğu 984) tam sığar.
        public const float RightColumnTop = 152f;
        public const float RightColumnBottom = 970f;
        public const float CardSafeTop = 32f;
        public const float CardTitleTop = 33f;
        public const float CardTitleHeight = 30f;
        public const float CardIconTop = 34f;
        public const float CardIconSize = 28f;
        public const float LeaderboardHeight = 444f;
        public const float LeaderboardRowTop = 64f;
        public const float LeaderboardRowHeight = 58f;
        public const float LeaderboardRowPitch = 62f;
        public const float LeaderboardFooterTop = 374f;
        public const float LeaderboardFooterHeight = 38f;
        public const float LeaderboardCardGap = 14f;
        public const float MilestonesHeight = 360f;
        public const float MilestoneRowTop = 63f;
        public const float MilestoneRowHeight = 94f;
        public const float MilestoneRowPitch = 96f;
        private const int LeaderboardRowCount = 5;
        private const int MilestoneRowCount = 3;
        private const float MilestoneBarWidth = 224f;
        private const float LeaderboardBarWidth = 356f;
        // SceneBuilder.CityMap detay karti: global (44, 636) 520x268; harita koku (24, 152).
        private const float DetailCardOverlayX = 20f;
        private const float DetailCardOverlayY = 484f;
        private const float DetailCardOverlayWidth = 520f;
        private const float DetailCardOverlayHeight = 268f;

        // R7: krem kart uzerinde okunur koyu lacivert-gri metin (kontrast >7:1).
        public static readonly Color CreamBodyInk = UiTheme.Hex("2D3E50");
        public static readonly Color CreamMutedInk = UiTheme.Hex("34465A");
        // V61: devre disi "Locked" butonu yesil CTA gibi gorunmesin; notr gri yuzey + koyu metin.
        public static readonly Color LockedButtonColor = UiTheme.Hex("A7AEB6");
        public static readonly Color LockedButtonTextColor = UiTheme.Ink900;
        // Secili pin halkasi/parlamasi olculeri.
        private const float SelectedRingInset = 10f;
        private const float SelectedGlowSize = 172f;

        // FIX-9 (VP8-16): tasinma onayi tek ozet karti + net buton satiri.
        // SceneBuilder.CityMap ve EditMode sinir kutusu testleri ayni sabitleri kullanir.
        public const float ConfirmPanelX = 640f;
        public const float ConfirmPanelY = 280f;
        public const float ConfirmPanelWidth = 640f;
        public const float ConfirmPanelHeight = 520f;
        public const float ConfirmHeaderTop = 14f;
        public const float ConfirmHeaderHeight = 56f;
        public const float ConfirmTitleFontSize = 28f;
        public const float ConfirmTitleMinFontSize = 18f;
        public const float ConfirmSummaryX = 24f;
        public const float ConfirmSummaryTop = 88f;
        public const float ConfirmSummaryWidth = 592f;
        public const float ConfirmSummaryHeight = 286f;
        public const float ConfirmRowX = 16f;
        public const float ConfirmRowTop = 10f;
        public const float ConfirmRowWidth = 560f;
        public const float ConfirmRowHeight = 50f;
        public const float ConfirmRowPitch = 54f;
        public const int ConfirmRowCount = 5;
        public const float ConfirmFailureTop = 382f;
        public const float ConfirmButtonTop = 442f;
        public const float ConfirmButtonHeight = 56f;
        public const float ConfirmButtonX = 24f;
        public const float ConfirmButtonWidth = 340f;
        public const float CancelButtonX = 380f;
        public const float CancelButtonWidth = 236f;
        public const float ConfirmValueFontSize = 19f;
        public const float ConfirmValueMinFontSize = 15f;
        public const float ConfirmButtonFontSize = 22f;
        // HCI18-29: muğlak "SWITCH" yerine net eylem metinleri.
        public const string ConfirmButtonLabel = "Relocate here";
        public const string ItemsToggleSellLabel = "Sell items";
        public const string ItemsToggleMoveLabel = "Move items";
        public const string OldVenueToggleSellLabel = "Sell venue";
        public const string OldVenueToggleKeepLabel = "Keep venue";
        public const float ConfirmTitleRightPadding = 24f;
        public const float ConfirmDimAlpha = 0.66f;
        // HCI-R11-02: "Sell items"/"Keep venue" 16 px bold tek satırda nefes payıyla sığsın.
        public const float ConfirmSwitchPillWidth = 112f;
        public const float ConfirmSwitchPillHeight = 28f;
        public const float ConfirmSwitchPillX = 436f;
        public const float ConfirmSwitchTextInsetX = 6f;
        // HCI-R12-02 / B1: değer etiketi kapsülün 14 px solunda biter; "Move 4 items"
        // son harfi kapsülün altında kalmaz (126 + 296 = 422; kapsül 436'da).
        public const float ConfirmRowValueX = 126f;
        public const float ConfirmRowValueWidth = 296f;
        public const float ConfirmSwitchMinGap = 8f;

        public static readonly Color ConfirmDimColor = new Color(
            UiTheme.Navy900.r, UiTheme.Navy900.g, UiTheme.Navy900.b, ConfirmDimAlpha);
        public static readonly Color ConfirmSummaryColor = UiTheme.Hex("162132");
        public static readonly Color ConfirmRowButtonColor = UiTheme.Hex("243A50");
        public static readonly Color ConfirmRowLabelColor = UiTheme.Light400;
        public static readonly Color ConfirmRowValueColor = UiTheme.Light100;
        public static readonly Color ConfirmCashValueColor = UiTheme.Gold400;
        public static readonly Color ConfirmButtonColor = UiTheme.Green500;
        public static readonly Color ConfirmButtonTextColor = UiTheme.Ink900;
        public static readonly Color CancelButtonColor = UiTheme.Cream100;
        public static readonly Color CancelButtonTextColor = UiTheme.Ink900;

        /// <summary>Onay acilirken karartilan harita kromu (arka planda yalniz harita kalir).</summary>
        public static readonly string[] ConfirmHiddenNodeNames =
        {
            "DetailCard", "CityLeaderboardCard", "CityMilestonesCard", "ActionBar"
        };

        [SerializeField] private Sprite pinCasinoSprite;
        [SerializeField] private Sprite pinClubSprite;
        [SerializeField] private Sprite pinDiceSprite;
        [SerializeField] private Sprite pinBreezeSprite;
        [SerializeField] private Sprite pinYouSprite;
        // INT-STREET / P11B izometrik pin seti (map_pin_iso_*): eski düz damla
        // pinlerin yerine geçer; boşsa eski sprite'lara geri düşülür.
        [SerializeField] private Sprite pinIsoYouSprite;
        [SerializeField] private Sprite pinIsoRivalSprite;
        [SerializeField] private Sprite pinIsoVenueSprite;
        [SerializeField] private Sprite pinIsoEventSprite;
        [SerializeField] private Sprite pinIsoMilestoneSprite;
        [SerializeField] private Sprite pinLabelSprite;
        [SerializeField] private Sprite pinGlowSprite;

        private GameSession _session;
        private CityMapController _controller;
        private MilestoneManager _milestoneManager;

        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _summaryText;
        private Transform _venuesRoot;
        private Transform _pinsRoot;
        private bool _isMapLayout;
        private TextMeshProUGUI _detailTitleText;
        private TextMeshProUGUI _detailBodyText;
        private TextMeshProUGUI _detailLockText;
        private Button _buyButton;
        private Image _buyButtonImage;
        private Sprite _buyButtonDefaultSprite;
        private Image.Type _buyButtonDefaultType;
        private Color _buyButtonDefaultColor;
        private ColorBlock _buyButtonDefaultColors;
        private Color _buyLabelDefaultColor;
        private TextMeshProUGUI _buyLabel;
        private TextMeshProUGUI _leaveLabel;
        private Button _leaveButton;

        private readonly Button[] _neighborhoodButtons = new Button[3];
        private readonly Image[] _neighborhoodImages = new Image[3];
        private readonly LeaderboardRowView[] _leaderboardRows = new LeaderboardRowView[LeaderboardRowCount];
        private readonly MilestoneRowView[] _milestoneRows = new MilestoneRowView[MilestoneRowCount];
        private TextMeshProUGUI _leaderboardFooterText;

        // Taşınma onay penceresi (W2c): haritadan 2./3. basamak seçiminde açılır.
        private TutorialController _suppressedTutorial;
        private GameObject _suppressedTutorialCanvas;
        private GameObject _confirmRoot;
        private TextMeshProUGUI _confirmTitleText;
        private TextMeshProUGUI _confirmBodyText;
        private TextMeshProUGUI _confirmNewVenueText;
        private TextMeshProUGUI _confirmTransportText;
        private TextMeshProUGUI _confirmCashText;
        private TextMeshProUGUI _confirmFailureText;
        private GameObject _itemsSwitch;
        private GameObject _oldVenueSwitch;
        private Button _confirmButton;
        private Button _itemsModeButton;
        private TextMeshProUGUI _itemsModeLabel;
        private TextMeshProUGUI _itemsSwitchLabel;
        private Button _oldVenueButton;
        private TextMeshProUGUI _oldVenueLabel;
        private TextMeshProUGUI _oldVenueSwitchLabel;
        private readonly List<GameObject> _confirmHiddenRoots = new List<GameObject>();
        private CityMapPin _pendingPin;
        private RelocationOptions _pendingOptions = new RelocationOptions();
        private bool _confirmOpen;
        private int _lastObservedCash;
        private bool _hasObservedCash;

        // ---- Onay penceresi 1920x1080 sinir kutusu yardimcilari ----

        public static Rect ConfirmPanelScreenRect()
        {
            return new Rect(ConfirmPanelX, ConfirmPanelY, ConfirmPanelWidth, ConfirmPanelHeight);
        }

        public static Rect ConfirmSummaryScreenRect()
        {
            return new Rect(ConfirmPanelX + ConfirmSummaryX, ConfirmPanelY + ConfirmSummaryTop,
                ConfirmSummaryWidth, ConfirmSummaryHeight);
        }

        public static Rect ConfirmRowScreenRect(int rowIndex)
        {
            return new Rect(ConfirmPanelX + ConfirmSummaryX + ConfirmRowX,
                ConfirmPanelY + ConfirmSummaryTop + ConfirmRowTop + rowIndex * ConfirmRowPitch,
                ConfirmRowWidth, ConfirmRowHeight);
        }

        public static Rect ConfirmButtonScreenRect()
        {
            return new Rect(ConfirmPanelX + ConfirmButtonX, ConfirmPanelY + ConfirmButtonTop,
                ConfirmButtonWidth, ConfirmButtonHeight);
        }

        public static Rect CancelButtonScreenRect()
        {
            return new Rect(ConfirmPanelX + CancelButtonX, ConfirmPanelY + ConfirmButtonTop,
                CancelButtonWidth, ConfirmButtonHeight);
        }

        private class LeaderboardRowView
        {
            public GameObject Root;
            public Image Border;
            public Image Background;
            public TextMeshProUGUI RankText;
            public TextMeshProUGUI NameText;
            public TextMeshProUGUI WeeklyText;
            public TextMeshProUGUI MetaText;
            public Image ProgressFill;
        }

        private class MilestoneRowView
        {
            public GameObject Root;
            public TextMeshProUGUI TickText;
            public TextMeshProUGUI NameText;
            public TextMeshProUGUI DescriptionText;
            public TextMeshProUGUI RewardText;
            public TextMeshProUGUI BadgeText;
            public Image BadgeBackground;
            public Image ProgressFill;
        }

        public string LastFailureReason { get; private set; }

        public void Bind(GameSession session, CityMapController controller)
        {
            _session = session;
            _controller = controller;
            if (_controller != null)
            {
                _controller.VenueSelected -= OnVenueSelected;
                _controller.VenueSelected += OnVenueSelected;
            }
            Refresh();
        }

        private void Awake()
        {
            _titleText = UiLookup.FindText(transform, "TitleText");
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _venuesRoot = UiLookup.FindChild(transform, "VenuesRoot");
            _pinsRoot = UiLookup.FindChild(transform, "PinsRoot");
            _isMapLayout = _pinsRoot != null;
            if (_pinsRoot == null) _pinsRoot = _venuesRoot;
            _detailTitleText = UiLookup.FindText(transform, "DetailTitleText");
            _detailBodyText = UiLookup.FindText(transform, "DetailBodyText");
            _detailLockText = UiLookup.FindText(transform, "DetailLockText");
            _buyButton = UiLookup.FindButton(transform, "BuyButton", OnBuyClicked);
            _buyLabel = UiLookup.FindText(transform, "BuyButton/Label");
            CacheBuyButtonDefaults();
            // INT-STREET: P11B kilometre taşı pini CITY MILESTONES kartı ikonu olarak desteklenir.
            Image milestoneIcon = UiLookup.FindImage(transform, "MilestonesIcon");
            if (milestoneIcon != null && pinIsoMilestoneSprite != null)
            {
                milestoneIcon.sprite = pinIsoMilestoneSprite;
                milestoneIcon.color = Color.white;
            }

            _neighborhoodButtons[0] = UiLookup.FindButton(transform, "NeighborhoodHarborButton",
                delegate { AudioManager.Click(); SelectNeighborhood(Neighborhood.Harbor); });
            _neighborhoodButtons[1] = UiLookup.FindButton(transform, "NeighborhoodMarketButton",
                delegate { AudioManager.Click(); SelectNeighborhood(Neighborhood.Market); });
            _neighborhoodButtons[2] = UiLookup.FindButton(transform, "NeighborhoodSeasideButton",
                delegate { AudioManager.Click(); SelectNeighborhood(Neighborhood.Seaside); });
            for (int i = 0; i < _neighborhoodButtons.Length; i++)
            {
                _neighborhoodImages[i] = _neighborhoodButtons[i] != null ? _neighborhoodButtons[i].GetComponent<Image>() : null;
            }

            _leaveLabel = UiLookup.FindText(transform, "LeaveButton/Label");
            _leaveButton = UiLookup.FindButton(transform, "LeaveButton", delegate
            {
                AudioManager.Click();
                LeaveMap();
            });
            UiLookup.FindButton(transform, "RankingsButton", delegate
            {
                AudioManager.Click();
                ShowRankings();
            });

            ResolveDioramaRefs();
            UiFontRegistry.ApplyBody(_titleText);
            if (_titleText != null) _titleText.fontStyle = FontStyles.Bold;

            _confirmRoot = UiLookup.FindObject(transform, "RelocationConfirmPanel");
            _confirmTitleText = UiLookup.FindText(transform, "RelocationConfirmPanel/TitleText");
            _confirmBodyText = UiLookup.FindText(transform, "RelocationConfirmPanel/BodyText");
            _confirmNewVenueText = UiLookup.FindText(transform, "RelocationConfirmPanel/SummaryCard/NewVenueRow/ValueText");
            _confirmTransportText = UiLookup.FindText(transform, "RelocationConfirmPanel/SummaryCard/TransportRow/ValueText");
            _confirmCashText = UiLookup.FindText(transform, "RelocationConfirmPanel/SummaryCard/CashRow/ValueText");
            _confirmFailureText = UiLookup.FindText(transform, "RelocationConfirmPanel/FailureText");
            _confirmButton = UiLookup.FindButton(transform, "RelocationConfirmPanel/ConfirmButton", delegate
            {
                AudioManager.Click();
                ConfirmRelocation();
            });
            UiLookup.FindButton(transform, "RelocationConfirmPanel/CancelButton", delegate
            {
                AudioManager.Click();
                CloseConfirmation();
            });
            _itemsModeButton = UiLookup.FindButton(transform, "RelocationConfirmPanel/SummaryCard/ItemsModeButton", delegate
            {
                AudioManager.Click();
                ToggleItemsMode();
            });
            _itemsModeLabel = UiLookup.FindText(transform, "RelocationConfirmPanel/SummaryCard/ItemsModeButton/Label");
            Transform itemsSwitch = UiLookup.FindChild(transform, "RelocationConfirmPanel/SummaryCard/ItemsModeButton/SwitchPill");
            _itemsSwitch = itemsSwitch != null ? itemsSwitch.gameObject : null;
            _itemsSwitchLabel = itemsSwitch != null ? UiLookup.FindText(itemsSwitch, "SwitchLabel") : null;
            _oldVenueButton = UiLookup.FindButton(transform, "RelocationConfirmPanel/SummaryCard/OldVenueButton", delegate
            {
                AudioManager.Click();
                ToggleOldVenueDisposition();
            });
            _oldVenueLabel = UiLookup.FindText(transform, "RelocationConfirmPanel/SummaryCard/OldVenueButton/Label");
            Transform oldVenueSwitch = UiLookup.FindChild(transform, "RelocationConfirmPanel/SummaryCard/OldVenueButton/SwitchPill");
            _oldVenueSwitch = oldVenueSwitch != null ? oldVenueSwitch.gameObject : null;
            _oldVenueSwitchLabel = oldVenueSwitch != null ? UiLookup.FindText(oldVenueSwitch, "SwitchLabel") : null;
            if (_confirmButton != null)
            {
                TextMeshProUGUI confirmLabel = _confirmButton.GetComponentInChildren<TextMeshProUGUI>(true);
                if (confirmLabel != null) confirmLabel.text = ConfirmButtonLabel;
            }
            StyleConfirmRuntimeButtons();
            if (_session == null) _session = GameSession.Instance;
            HideConflictingHudCards();
        }

        private void CacheBuyButtonDefaults()
        {
            if (_buyButton != null)
            {
                _buyButtonImage = _buyButton.GetComponent<Image>();
                _buyButtonDefaultColors = _buyButton.colors;
                _buyButtonDefaultType = _buyButtonImage != null ? _buyButtonImage.type : Image.Type.Simple;
                _buyButtonDefaultSprite = _buyButtonImage != null ? _buyButtonImage.sprite : null;
                _buyButtonDefaultColor = _buyButtonImage != null ? _buyButtonImage.color : Color.white;
            }
            if (_buyLabel != null) _buyLabelDefaultColor = _buyLabel.color;
        }

        private void ResolveDioramaRefs()
        {
            for (int i = 0; i < LeaderboardRowCount; i++)
            {
                string rowPath = "CityLeaderboardCard/LeaderboardRows/LeaderboardRow" + (i + 1);
                LeaderboardRowView view = new LeaderboardRowView();
                Transform root = UiLookup.FindChild(transform, rowPath);
                if (root == null) continue;
                view.Root = root.gameObject;
                view.Border = UiLookup.FindImage(root, "RowBorder");
                view.Background = UiLookup.FindImage(root, "RowFill");
                view.RankText = UiLookup.FindText(root, "RankText");
                view.NameText = UiLookup.FindText(root, "NameText");
                view.WeeklyText = UiLookup.FindText(root, "WeeklyText");
                view.MetaText = UiLookup.FindText(root, "MetaText");
                view.ProgressFill = UiLookup.FindImage(root, "ProgressBg/ProgressFill");
                if (view.Background == null) view.Background = root.GetComponent<Image>();
                _leaderboardRows[i] = view;
            }
            _leaderboardFooterText = UiLookup.FindText(transform, "LeaderboardFooterText");

            for (int i = 0; i < MilestoneRowCount; i++)
            {
                string rowPath = "CityMilestonesCard/MilestonesRoot/MilestoneRow" + (i + 1);
                MilestoneRowView view = new MilestoneRowView();
                Transform root = UiLookup.FindChild(transform, rowPath);
                if (root == null) continue;
                view.Root = root.gameObject;
                view.TickText = UiLookup.FindText(root, "TickText");
                view.NameText = UiLookup.FindText(root, "NameText");
                view.DescriptionText = UiLookup.FindText(root, "DescText");
                view.RewardText = UiLookup.FindText(root, "RewardText");
                view.BadgeText = UiLookup.FindText(root, "BadgeBg/BadgeText");
                view.BadgeBackground = UiLookup.FindImage(root, "BadgeBg");
                view.ProgressFill = UiLookup.FindImage(root, "ProgressBg/ProgressFill");
                _milestoneRows[i] = view;
            }
        }

        // R-04 referansında şehir haritasında OBJECTIVES/MILESTONES krem kartı
        // ve eski GoalsPanel yoktur; başlık ve harita sol üstü kapsül/rozetlerin
        // altında temiz kalır.
        private void HideConflictingHudCards()
        {
            Transform parent = transform.parent;
            if (parent == null) return;
            Transform hud = parent.Find("HudPanel");
            if (hud == null) return;
            HideChildIfPresent(hud, "GoalsPanel");
            HideChildIfPresent(hud, "ObjectivesCard");
            // R-04 sehr haritasi ekraninda alt arac cubugu / hiz kapsulu yoktur;
            // RP-2 HUD'u bunlari baska adlarla eklerse sol alt MAP ZOOM kapsulu
            // ve sag alt aksiyon cubuguyla cakismasin.
            HideChildIfPresent(hud, "BottomToolbar");
            // RP-2 HUD hiz kapsulu "SpeedControls" adli; eski prefab adi "SpeedBar" yedek tutulur.
            HideChildIfPresent(hud, "SpeedControls");
            HideChildIfPresent(hud, "SpeedBar");
        }

        private static void HideChildIfPresent(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return;
            Transform child = UiLookup.FindChild(root, name);
            if (child != null && child.gameObject.activeSelf) child.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            HideConflictingHudCards();
            SuppressTutorialWhileMapOpen();
            Refresh();
        }

        private void OnDisable()
        {
            if (_controller != null) _controller.VenueSelected -= OnVenueSelected;
            _hasObservedCash = false;
            RestoreConfirmChrome();
            RestoreTutorialAfterMap();
        }

        // Harita acikken kasa degisirse (debug top-up, pasif gelir, dis state
        // guncellemesi) pin kilitleri ve BuyButton eski nakit durumuna gore
        // bayat kalmasin: gorunurken nakit degisimini yakalayip yeniden ciz.
        private void Update()
        {
            if (_confirmOpen) return;
            GameSession session = _session != null ? _session : GameSession.Instance;
            GameState state = session != null ? session.State : null;
            if (state == null || state.Resources == null) return;
            int cash = state.Resources.Cash;
            if (!_hasObservedCash)
            {
                _hasObservedCash = true;
                _lastObservedCash = cash;
                return;
            }
            if (cash == _lastObservedCash) return;
            _lastObservedCash = cash;
            Refresh();
        }

        // R7 / VP7-11: Sehir haritasi acikken Necmi ogretici karti haritanin ve
        // detay kartinin uzerine binmesin. Harita kapaninca (veya sahne
        // degisince yeni TutorialController geldiginde) ogretici normale doner.
        private void SuppressTutorialWhileMapOpen()
        {
            if (_suppressedTutorial != null) return;
            TutorialController tutorial = FindAnyObjectByType<TutorialController>(FindObjectsInactive.Include);
            if (tutorial == null) return;
            _suppressedTutorial = tutorial;
            Canvas overlayCanvas = tutorial.GetComponentInChildren<Canvas>(true);
            if (overlayCanvas != null)
            {
                _suppressedTutorialCanvas = overlayCanvas.gameObject;
                if (_suppressedTutorialCanvas.activeSelf) _suppressedTutorialCanvas.SetActive(false);
            }
            if (_suppressedTutorial.enabled) _suppressedTutorial.enabled = false;
        }

        private void RestoreTutorialAfterMap()
        {
            if (_suppressedTutorial != null && _suppressedTutorial.enabled == false)
                _suppressedTutorial.enabled = true;
            if (_suppressedTutorialCanvas != null && !_suppressedTutorialCanvas.activeSelf)
                _suppressedTutorialCanvas.SetActive(true);
            _suppressedTutorial = null;
            _suppressedTutorialCanvas = null;
        }

        private CityMapController EnsureController()
        {
            if (_controller == null)
                _controller = FindAnyObjectByType<CityMapController>(FindObjectsInactive.Include);
            if (_controller != null)
            {
                // OnDisable aboneligi kaldirmis olabilir; -/+ ile her zaman tek abonelik.
                _controller.VenueSelected -= OnVenueSelected;
                _controller.VenueSelected += OnVenueSelected;
            }
            return _controller;
        }

        private MilestoneManager EnsureMilestoneManager()
        {
            if (_milestoneManager == null)
                _milestoneManager = FindAnyObjectByType<MilestoneManager>(FindObjectsInactive.Include);
            return _milestoneManager;
        }

        // D-29: sokak yok; mekan alinmadan donulecek sahne de yoktur. Donus
        // dugmesi yalniz aktif mekan varken gorunur (ana menu Pause'tadir).
        public static string ReturnLabel(GameState state)
        {
            return "RETURN TO CASINO";
        }

        public static bool ShowReturnButton(GameState state)
        {
            return RelocationCalculator.FindActiveVenue(state) != null;
        }

        public void Refresh()
        {
            GameState returnState = _session != null ? _session.State : null;
            UiLookup.SetText(_leaveLabel, ReturnLabel(returnState));
            if (_leaveButton != null) _leaveButton.gameObject.SetActive(ShowReturnButton(returnState));
            if (EnsureController() == null)
            {
                UiLookup.SetText(_summaryText, AppendFirstVenuePackageLine("City map is unavailable."));
                RefreshDetail();
                RefreshLeaderboard();
                RefreshMilestones();
                return;
            }
            _controller.Refresh();
            GameState refreshState = _session != null ? _session.State : null;
            if (refreshState != null && refreshState.Resources != null)
            {
                _lastObservedCash = refreshState.Resources.Cash;
                _hasObservedCash = true;
            }
            UiLookup.SetText(_summaryText, AppendFirstVenuePackageLine(_controller.SummaryText ?? ""));
            RefreshPins();
            RefreshDetail();
            RefreshLeaderboard();
            RefreshMilestones();
        }

        // ------------------------------------------------------------------
        // Harita pinleri (diorama)
        // ------------------------------------------------------------------

        private void RefreshPins()
        {
            if (_pinsRoot == null) return;
            UiLookup.ClearChildren(_pinsRoot);
            var pins = _controller != null ? _controller.Pins : null;
            if (pins == null) return;
            // Nakit/kilit durumu cizim oncesi guncel state'ten tazelenir.
            CityMapPinCatalog.RefreshAvailability(pins,
                _session != null ? _session.State : null,
                _session != null ? _session.Catalog : null);

            if (pins.Count > 0 && _isMapLayout)
            {
                // Detay karti haritanin sol-alt kosesini kaplar; pin/etiketler altinda kalmasin.
                List<CityMapPinRect> avoidRects = new List<CityMapPinRect>();
                avoidRects.Add(new CityMapPinRect
                {
                    X = DetailCardOverlayX,
                    Y = DetailCardOverlayY,
                    Width = DetailCardOverlayWidth,
                    Height = DetailCardOverlayHeight
                });
                int youIndex = FindYouPinIndex(pins);
                IReadOnlyList<CityMapPinMarker> placements = CityMapPinLayout.Compute(
                    pins, MapWidth, MapHeight, CityMapPinLayout.DefaultPinWidth,
                    CityMapPinLayout.DefaultPinHeight, CityMapPinLayout.DefaultLabelHeight, avoidRects, youIndex);
                GameState state = _session != null ? _session.State : null;
                IContentCatalog catalog = _session != null ? _session.Catalog : null;
                int playerRank = RivalSimulator.CalculateLivePlayerRank(state, catalog);
                if (playerRank <= 0) playerRank = 1;

                // 1) Secili pinin altin halkasi + yumusak parlamasi en altta cizilir.
                for (int i = 0; i < pins.Count; i++)
                {
                    CityMapPin pin = pins[i];
                    if (pin == null) continue;
                    bool selected = _controller != null && ReferenceEquals(_controller.SelectedPin, pin);
                    if (selected) CreateSelectedHighlight(PinMarkerFor(i, placements, pin));
                }
                // 2) Pin-ok bagi (ince krem/altin cizgi + koyu kontur) pinlerin altinda.
                for (int i = 0; i < pins.Count; i++)
                {
                    CityMapPin pin = pins[i];
                    if (pin == null) continue;
                    bool selected = _controller != null && ReferenceEquals(_controller.SelectedPin, pin);
                    CreatePinConnector(PinMarkerFor(i, placements, pin), i, selected);
                }
                // 3) Pinler + etiket kapsulleri + YOU balonu.
                for (int i = 0; i < pins.Count; i++)
                {
                    CityMapPin pin = pins[i];
                    if (pin == null) continue;
                    CreatePinButton(pin, PinMarkerFor(i, placements, pin), i, i == youIndex, playerRank);
                }
            }
            else if (!_isMapLayout)
            {
                for (int i = 0; i < pins.Count; i++)
                {
                    CityMapPin pin = pins[i];
                    if (pin == null) continue;
                    CityMapPin captured = pin;
                    string label = PinListLabel(pin);
                    UiLookup.CreateListButton(_pinsRoot, label, delegate
                    {
                        AudioManager.Click();
                        OnPinClicked(captured);
                    }, null);
                }
            }

            if (pins.Count == 0)
            {
                UiLookup.SetText(_summaryText,
                    AppendFirstVenuePackageLine("No venue available right now."));
            }
        }

        private static CityMapPinMarker PinMarkerFor(int index, IReadOnlyList<CityMapPinMarker> placements, CityMapPin pin)
        {
            if (placements != null && index < placements.Count) return placements[index];
            return new CityMapPinMarker
            {
                PinCenterX = pin.NormalizedX * MapWidth,
                PinCenterY = (1f - pin.NormalizedY) * MapHeight - CityMapPinLayout.DefaultPinHeight * 0.5f,
                LabelCenterX = pin.NormalizedX * MapWidth,
                LabelCenterY = (1f - pin.NormalizedY) * MapHeight + 20f,
                LabelWidth = 160f,
                LabelHeight = CityMapPinLayout.DefaultLabelHeight
            };
        }

        private static void PlaceMapChild(GameObject obj, float x, float y, float width, float height)
        {
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static Image MapFlatImage(Transform parent, string name, Color color, float x, float y,
            float width, float height)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            Image image = obj.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            PlaceMapChild(obj, x, y, width, height);
            return image;
        }

        private void CreateRingEdges(string prefix, float left, float top, float right, float bottom,
            float thickness, Color color)
        {
            MapFlatImage(_pinsRoot, prefix + "_Top", color, left, top, right - left, thickness);
            MapFlatImage(_pinsRoot, prefix + "_Bottom", color, left, bottom - thickness, right - left, thickness);
            MapFlatImage(_pinsRoot, prefix + "_Left", color, left, top, thickness, bottom - top);
            MapFlatImage(_pinsRoot, prefix + "_Right", color, right - thickness, top, thickness, bottom - top);
        }

        private void CreateSelectedHighlight(CityMapPinMarker marker)
        {
            // Yumusak altin parlama (radyal sprite; yoksa kapsul fallback).
            GameObject glowObj = new GameObject("SelectedGlow", typeof(RectTransform), typeof(Image));
            glowObj.transform.SetParent(_pinsRoot, false);
            Image glow = glowObj.GetComponent<Image>();
            if (pinGlowSprite != null)
            {
                glow.sprite = pinGlowSprite;
                glow.type = Image.Type.Simple;
                glow.color = WithAlpha(UiTheme.AccentGold, 0.62f);
            }
            else
            {
                glow.sprite = pinLabelSprite;
                glow.type = pinLabelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                glow.color = WithAlpha(UiTheme.AccentGold, 0.38f);
            }
            glow.raycastTarget = false;
            PlaceMapChild(glowObj, marker.PinCenterX - SelectedGlowSize * 0.5f,
                marker.PinCenterY - SelectedGlowSize * 0.5f, SelectedGlowSize, SelectedGlowSize);

            // Net altin halka: koyu kontur + altin cerceve (pinin arkasinda).
            float halfW = CityMapPinLayout.DefaultPinWidth * 0.5f + SelectedRingInset;
            float halfH = CityMapPinLayout.DefaultPinHeight * 0.5f + SelectedRingInset;
            CreateRingEdges("SelectedRingOuter", marker.PinCenterX - halfW - 2f, marker.PinCenterY - halfH - 2f,
                marker.PinCenterX + halfW + 2f, marker.PinCenterY + halfH + 2f, 8f,
                WithAlpha(UiTheme.Navy900, 0.72f));
            CreateRingEdges("SelectedRing", marker.PinCenterX - halfW, marker.PinCenterY - halfH,
                marker.PinCenterX + halfW, marker.PinCenterY + halfH, 4f, UiTheme.Gold400);
        }

        private void CreatePinConnector(CityMapPinMarker marker, int index, bool selected)
        {
            float pinBottomY = marker.PinCenterY + CityMapPinLayout.DefaultPinHeight * 0.5f - 2f;
            float startX = marker.PinCenterX;
            float labelLeft = marker.LabelCenterX - marker.LabelWidth * 0.5f;
            float labelRight = marker.LabelCenterX + marker.LabelWidth * 0.5f;
            float labelTop = marker.LabelCenterY - marker.LabelHeight * 0.5f;
            float labelBottom = marker.LabelCenterY + marker.LabelHeight * 0.5f;

            float endX;
            float endY;
            if (pinBottomY <= labelTop + 1f)
            {
                endX = Mathf.Clamp(startX, labelLeft + 12f, labelRight - 12f);
                endY = labelTop;
            }
            else if (pinBottomY >= labelBottom - 1f)
            {
                endX = Mathf.Clamp(startX, labelLeft + 12f, labelRight - 12f);
                endY = labelBottom;
            }
            else
            {
                endX = startX < marker.LabelCenterX ? labelLeft : labelRight;
                endY = Mathf.Clamp(pinBottomY, labelTop + 8f, labelBottom - 8f);
            }

            float dx = endX - startX;
            float dyDown = endY - pinBottomY;
            float length = Mathf.Sqrt(dx * dx + dyDown * dyDown);
            if (length < 2f) return;
            float midX = (startX + endX) * 0.5f;
            float midY = (pinBottomY + endY) * 0.5f;
            float angle = Mathf.Atan2(-dyDown, dx) * Mathf.Rad2Deg;

            Color fill = selected ? UiTheme.AccentGold : UiTheme.Cream100;
            CreateConnectorLine("PinStemOutline_" + index, midX, midY, length + 3f, 6f, angle, WithAlpha(UiTheme.Navy900, 0.75f));
            CreateConnectorLine("PinStem_" + index, midX, midY, length + 1f, 2.5f, angle, WithAlpha(fill, 0.95f));
        }

        private void CreateConnectorLine(string name, float midX, float midY, float length, float thickness,
            float angle, Color color)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(_pinsRoot, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(midX, -midY);
            rect.sizeDelta = new Vector2(length, thickness);
            rect.localEulerAngles = new Vector3(0f, 0f, angle);
            Image image = obj.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private void CreatePinButton(CityMapPin pin, CityMapPinMarker marker, int index, bool isYou, int playerRank)
        {
            bool selected = _controller != null && ReferenceEquals(_controller.SelectedPin, pin);
            bool locked = pin.Kind == CityMapPinKind.LockedTier
                || (pin.Kind == CityMapPinKind.ForSale && !pin.CanBuy);

            GameObject root = new GameObject("Pin_" + index, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(_pinsRoot, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(marker.PinCenterX, -marker.PinCenterY);
            rect.sizeDelta = new Vector2(CityMapPinLayout.DefaultPinWidth, CityMapPinLayout.DefaultPinHeight);

            Image pinImage = root.GetComponent<Image>();
            pinImage.sprite = PinSpriteFor(pin);
            pinImage.preserveAspect = true;
            pinImage.raycastTarget = true;
            if (pinImage.sprite != null)
            {
                pinImage.color = locked ? WithAlpha(Color.Lerp(Color.white, Color.gray, 0.72f), 0.72f) : Color.white;
            }
            else
            {
                pinImage.color = locked
                    ? WithAlpha(Color.Lerp(UiTheme.AccentGold, Color.gray, 0.7f), 0.72f)
                    : PinFallbackColor(pin);
            }
            // R7: Secili pin olcegini buyutmek yerine altin halka + parlama +
            // altin etiket kapsulu ile vurgulanir; boylece pin-ok baglantisi
            // ve etiket hizasi tam kalir (UiButtonHover hover'da buyutur).
            Button button = root.GetComponent<Button>();
            button.targetGraphic = pinImage;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = UiTheme.ButtonHighlightedColor,
                pressedColor = UiTheme.ButtonPressedColor,
                selectedColor = UiTheme.ButtonSelectedColor,
                disabledColor = UiTheme.ButtonDisabledColor,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            root.AddComponent<UiButtonHover>();
            CityMapPin captured = pin;
            button.onClick.AddListener(delegate
            {
                AudioManager.Click();
                OnPinClicked(captured);
            });

            // Krem etiket kapsulu (cakisma onleme yerlesiminden gelen konum).
            GameObject labelObj = new GameObject("LabelBubble", typeof(RectTransform), typeof(Image));
            labelObj.transform.SetParent(root.transform, false);
            RectTransform labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0.5f, 0.5f);
            labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.anchoredPosition = new Vector2(
                marker.LabelCenterX - marker.PinCenterX,
                -(marker.LabelCenterY - marker.PinCenterY));
            labelRect.sizeDelta = new Vector2(marker.LabelWidth, marker.LabelHeight);
            Image labelImage = labelObj.GetComponent<Image>();
            labelImage.sprite = pinLabelSprite;
            labelImage.type = pinLabelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            labelImage.color = pinLabelSprite != null
                ? (selected ? UiTheme.AccentGold : Color.white)
                : (selected ? UiTheme.AccentGold : UiTheme.PanelColor);
            labelImage.raycastTarget = false;
            Shadow labelShadow = labelObj.AddComponent<Shadow>();
            labelShadow.effectColor = WithAlpha(UiTheme.Navy900, 0.32f);
            labelShadow.effectDistance = new Vector2(0f, -2f);
            labelShadow.useGraphicAlpha = true;

            GameObject labelTextObj = new GameObject("LabelText", typeof(RectTransform));
            labelTextObj.transform.SetParent(labelObj.transform, false);
            RectTransform textRect = labelTextObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(10f, 0f);
            textRect.offsetMax = new Vector2(-10f, 0f);
            TextMeshProUGUI labelText = labelTextObj.AddComponent<TextMeshProUGUI>();
            labelText.text = CityMapPinCatalog.GetPinLabelEn(pin);
            labelText.fontSize = 18f;
            labelText.fontSizeMax = 18f;
            labelText.fontSizeMin = 13f;
            labelText.enableAutoSizing = true;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.overflowMode = TextOverflowModes.Ellipsis;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.verticalAlignment = VerticalAlignmentOptions.Middle;
            labelText.fontStyle = FontStyles.Bold;
            labelText.color = selected ? UiTheme.ButtonTextColor : UiTheme.TextColor;
            labelText.raycastTarget = false;
            UiFontRegistry.ApplyBody(labelText);

            if (isYou)
            {
                CreateYouBubble(root.transform, playerRank);
            }
        }

        private void CreateYouBubble(Transform pinRoot, int playerRank)
        {
            GameObject bubble = new GameObject("YouBubble", typeof(RectTransform), typeof(Image));
            bubble.transform.SetParent(pinRoot, false);
            RectTransform rect = bubble.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f,
                CityMapPinLayout.DefaultPinHeight * 0.5f + CityMapPinLayout.YouBubbleGap
                + CityMapPinLayout.YouBubbleHeight * 0.5f);
            rect.sizeDelta = new Vector2(CityMapPinLayout.YouBubbleWidth, CityMapPinLayout.YouBubbleHeight);
            Image image = bubble.GetComponent<Image>();
            image.sprite = pinYouSprite;
            image.type = pinYouSprite != null ? Image.Type.Simple : Image.Type.Simple;
            image.color = pinYouSprite != null ? Color.white : UiTheme.AccentGold;
            image.raycastTarget = false;
            Shadow bubbleShadow = bubble.AddComponent<Shadow>();
            bubbleShadow.effectColor = WithAlpha(UiTheme.Navy900, 0.34f);
            bubbleShadow.effectDistance = new Vector2(0f, -2f);
            bubbleShadow.useGraphicAlpha = true;

            GameObject textObj = new GameObject("YouText", typeof(RectTransform));
            textObj.transform.SetParent(bubble.transform, false);
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(6f, 2f);
            textRect.offsetMax = new Vector2(-6f, -6f);
            TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = "YOU (#" + playerRank + ")";
            text.fontSize = 15f;
            text.fontSizeMax = 15f;
            text.fontSizeMin = 11f;
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            text.color = UiTheme.ButtonTextColor;
            text.raycastTarget = false;
            UiFontRegistry.ApplyBody(text);
        }

        private int FindYouPinIndex(IReadOnlyList<CityMapPin> pins)
        {
            if (pins == null || pins.Count == 0) return -1;
            for (int i = 0; i < pins.Count; i++)
                if (pins[i] != null && pins[i].Kind == CityMapPinKind.Owned) return i;
            Neighborhood current = _session != null && _session.State != null
                ? _session.State.CurrentNeighborhood : Neighborhood.Harbor;
            for (int i = 0; i < pins.Count; i++)
                if (pins[i] != null && pins[i].Kind == CityMapPinKind.ForSale && pins[i].Neighborhood == current) return i;
            for (int i = 0; i < pins.Count; i++)
                if (pins[i] != null && pins[i].Kind == CityMapPinKind.ForSale) return i;
            return 0;
        }

        /// <summary>
        /// P11B izometrik pin rolü: Owned → YOU, Rival → rakip, ForSale → mekân,
        /// LockedTier (kilitli üst basamak önizlemesi) → etkinlik/özel işaret.
        /// Null pin eski varsayılan (owned/casino) yolunu korur.
        /// </summary>
        public static string IsoPinRoleFor(CityMapPin pin)
        {
            if (pin == null) return null;
            switch (pin.Kind)
            {
                case CityMapPinKind.Owned: return "you";
                case CityMapPinKind.Rival: return "rival";
                case CityMapPinKind.LockedTier: return "event";
                default: return "venue";
            }
        }

        private Sprite PinSpriteFor(CityMapPin pin)
        {
            string role = IsoPinRoleFor(pin);
            if (role == "you" && pinIsoYouSprite != null) return pinIsoYouSprite;
            if (role == "rival" && pinIsoRivalSprite != null) return pinIsoRivalSprite;
            if (role == "venue" && pinIsoVenueSprite != null) return pinIsoVenueSprite;
            if (role == "event" && pinIsoEventSprite != null) return pinIsoEventSprite;
            if (pin == null)
                return pinIsoVenueSprite != null ? pinIsoVenueSprite : pinCasinoSprite;
            if (pin.Kind == CityMapPinKind.Owned)
                return pinIsoYouSprite != null ? pinIsoYouSprite : pinCasinoSprite;
            if (pin.Kind == CityMapPinKind.Rival)
            {
                string rivalId = pin.Rival != null ? pin.Rival.RivalId : "";
                if (rivalId == RivalDefaults.GoldenPalaceId)
                    return pinIsoRivalSprite != null ? pinIsoRivalSprite : pinCasinoSprite;
                if (rivalId == RivalDefaults.VelvetClubId)
                    return pinIsoRivalSprite != null ? pinIsoRivalSprite : pinClubSprite;
                if (rivalId == RivalDefaults.HarborCoffeeId)
                    return pinIsoRivalSprite != null ? pinIsoRivalSprite : pinBreezeSprite;
                if (pinIsoRivalSprite != null) return pinIsoRivalSprite;
            }
            if (pin.Kind == CityMapPinKind.LockedTier && pinIsoEventSprite != null)
                return pinIsoEventSprite;
            if (pinIsoVenueSprite != null) return pinIsoVenueSprite;
            switch (pin.Neighborhood)
            {
                case Neighborhood.Market: return pinClubSprite;
                case Neighborhood.Seaside: return pinBreezeSprite;
                default: return pinDiceSprite;
            }
        }

        private static Color PinFallbackColor(CityMapPin pin)
        {
            if (pin == null) return UiTheme.AccentGold;
            if (pin.Kind == CityMapPinKind.Owned) return UiTheme.AccentGold;
            if (pin.Kind == CityMapPinKind.Rival) return UiTheme.DangerColor;
            switch (pin.Neighborhood)
            {
                case Neighborhood.Market: return UiTheme.DangerColor;
                case Neighborhood.Seaside: return UiTheme.DimTextColor;
                default: return UiTheme.AccentNeon;
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        // H-02 (UX-A): $500 haritayı açar ama ilk mekân paketi (mekân + ilk masa)
        // ayrıca yazılıdır. Mekân zaten varsa satır gizlenir (taşınma bağlamı).
        // UX-E görsel harita paneliyle aynı özet alanında ikinci satırdır.
        private string AppendFirstVenuePackageLine(string summary)
        {
            string result = summary ?? "";
            string line = FormatFirstVenuePackageLine(
                _session != null ? _session.State : null,
                _session != null ? _session.Catalog : null);
            if (!string.IsNullOrEmpty(line))
                result = string.IsNullOrEmpty(result) ? line : result + "\n" + line;
            // D-14: son haftalık sıra harita özetinde de görünür (tablo Rankings düğmesinde).
            string rankLine = FormatRankSummaryLine(_session != null ? _session.State : null);
            if (!string.IsNullOrEmpty(rankLine))
                result = string.IsNullOrEmpty(result) ? rankLine : result + "\n" + rankLine;
            return result;
        }

        public static string FormatRankSummaryLine(GameState state)
        {
            if (state == null || state.LatestRankSnapshot == null || state.LatestRankSnapshot.Entries == null
                || state.LatestRankSnapshot.Entries.Count == 0) return "";
            int rank = RivalSimulator.GetSnapshotPlayerRank(state);
            if (rank <= 0) return "";
            return "City rank #" + rank + " · weekly table night " + state.LatestRankSnapshot.NightNumber;
        }

        public static string FormatFirstVenuePackageLine(GameState state, IContentCatalog catalog)
        {
            if (state == null || GoalProgress.HasOwnedVenue(state)) return "";
            int cash = state.Resources != null ? state.Resources.Cash : 0;
            return GoalProgress.FormatFirstVenuePackage(cash,
                GoalProgress.GetFirstVenuePriceCash(catalog),
                GoalProgress.GetFirstTablePriceCash(catalog));
        }

        private static string PinListLabel(CityMapPin pin)
        {
            string label = pin.TitleEn + " · " + CityMapPinCatalog.FormatCash(pin.Price);
            if (!string.IsNullOrEmpty(pin.LockReasonEn)) label += " — " + pin.LockReasonEn;
            return label;
        }

        private void OnPinClicked(CityMapPin pin)
        {
            if (EnsureController() == null || pin == null) return;
            CloseConfirmation();
            _controller.SelectPin(pin);
            if (!_isMapLayout && _buyButton == null && pin.CanBuy)
            {
                // Eski prefabda detay karti yok: liste davranisi korunur.
                BuySelectedPin();
                return;
            }
            RefreshPins();
            RefreshDetail();
        }

        private void SelectNeighborhood(Neighborhood neighborhood)
        {
            if (EnsureController() == null) return;
            CityMapPin chosen = null;
            CityMapPinKind[] preference =
            {
                CityMapPinKind.ForSale, CityMapPinKind.Owned,
                CityMapPinKind.LockedTier, CityMapPinKind.Rival
            };
            var pins = _controller.Pins;
            if (pins != null)
            {
                for (int p = 0; p < preference.Length && chosen == null; p++)
                {
                    for (int i = 0; i < pins.Count; i++)
                    {
                        if (pins[i] != null && pins[i].Neighborhood == neighborhood
                            && pins[i].Kind == preference[p])
                        {
                            chosen = pins[i];
                            break;
                        }
                    }
                }
            }
            if (chosen != null) _controller.SelectPin(chosen);
            RefreshPins();
            RefreshDetail();
        }

        private void RefreshDetail()
        {
            CityMapPin pin = _controller != null ? _controller.SelectedPin : null;
            GameState state = _session != null ? _session.State : null;
            if (pin != null)
            {
                // Detay karti ve BuyButton her zaman guncel nakit/kilit durumunu gostersin.
                CityMapPinCatalog.RefreshAvailability(_controller != null ? _controller.Pins : null,
                    state, _session != null ? _session.Catalog : null);
            }
            UiLookup.SetText(_detailTitleText, pin != null ? pin.TitleEn : "City Map");
            string body = FormatDetailBodyEn(pin, state);
            string status = FormatDetailStatusEn(pin, state);
            UiLookup.SetText(_detailBodyText, body);
            UiLookup.SetText(_detailLockText, status);
            if (_detailLockText != null)
            {
                if (pin == null) _detailLockText.color = CreamBodyInk;
                else if (pin.Kind == CityMapPinKind.Owned) _detailLockText.color = UiTheme.InkGold;
                else if (IsLockStatus(pin)) _detailLockText.color = UiTheme.DangerTextOnCream;
                else _detailLockText.color = UiTheme.SuccessTextOnCream;
            }
            RefreshNeighborhoodHighlight(pin != null ? pin.Neighborhood : state != null ? state.CurrentNeighborhood : Neighborhood.Harbor);

            if (_buyButton == null) return;
            bool hasActiveVenue = state != null && RelocationCalculator.FindActiveVenue(state) != null;
            if (pin == null)
            {
                SetBuyButtonLocked(true, "Buy venue");
            }
            else if (pin.Kind == CityMapPinKind.Rival)
            {
                SetBuyButtonLocked(true, "Rival venue");
            }
            else if (pin.Kind == CityMapPinKind.Owned)
            {
                SetBuyButtonLocked(true, "Your venue");
            }
            else if (!pin.CanBuy)
            {
                SetBuyButtonLocked(true, "Locked");
            }
            else
            {
                SetBuyButtonLocked(false, hasActiveVenue ? "Relocate here" : "Buy venue");
            }
        }

        /// <summary>
        /// V61: devre disi kalan aksiyon butonlari (ozellikle "Locked") parlak yesil
        /// CTA gibi gorunmesin; notr gri yuvarlak yuzey + koyu okunur metin kullanilir.
        /// Alinabilir durumda prefab'in yesil sprite/ColorBlock degerleri geri konur.
        /// </summary>
        private void SetBuyButtonLocked(bool locked, string label)
        {
            if (_buyButton == null) return;
            _buyButton.interactable = !locked;
            UiLookup.SetText(_buyLabel, label);
            if (_buyLabel != null)
                _buyLabel.color = locked ? LockedButtonTextColor : _buyLabelDefaultColor;
            if (_buyButtonImage != null)
            {
                if (locked)
                {
                    UiRoundedStyle.ApplySurface(_buyButtonImage, LockedButtonColor);
                }
                else
                {
                    _buyButtonImage.sprite = _buyButtonDefaultSprite;
                    _buyButtonImage.type = _buyButtonDefaultType;
                    _buyButtonImage.color = _buyButtonDefaultColor;
                }
            }
            if (locked)
            {
                ColorBlock colors = _buyButton.colors;
                colors.normalColor = Color.white;
                colors.highlightedColor = Color.white;
                colors.pressedColor = Color.white;
                colors.selectedColor = Color.white;
                colors.disabledColor = Color.white;
                colors.colorMultiplier = 1f;
                colors.fadeDuration = UiTheme.ButtonFadeDuration;
                _buyButton.colors = colors;
            }
            else
            {
                _buyButton.colors = _buyButtonDefaultColors;
            }
        }

        private static bool IsLockStatus(CityMapPin pin)
        {
            if (pin == null) return false;
            if (pin.Kind == CityMapPinKind.Rival || pin.Kind == CityMapPinKind.LockedTier) return true;
            return pin.Kind == CityMapPinKind.ForSale && !pin.CanBuy;
        }

        private static string ActionLineFor(CityMapPin pin, GameState state)
        {
            if (pin == null) return "";
            if (pin.Kind == CityMapPinKind.Owned) return "This is your current venue.";
            if (state != null && RelocationCalculator.FindActiveVenue(state) != null)
                return "Relocating sells your current venue first.";
            if (pin.Kind == CityMapPinKind.Rival || pin.Kind == CityMapPinKind.LockedTier || !pin.CanBuy)
                return "";
            return "Ready to buy.";
        }

        /// <summary>
        /// R7: Detay karti govdesi — baslikla ayni ilk satir ve alt durum satiri
        /// govdeden cikarilir (tekrar yok, tasma yok). Saf C#, test edilebilir.
        /// </summary>
        public static string FormatDetailBodyEn(CityMapPin pin, GameState state)
        {
            if (pin == null) return "Select a pin on the map.";
            string raw = CityMapPinCatalog.DescribePinEn(pin, state) ?? "";
            raw = raw.Replace("\r\n", "\n");
            string[] lines = raw.Split('\n');
            string title = pin.TitleEn ?? "";
            string lockReason = pin.LockReasonEn ?? "";
            string actionLine = ActionLineFor(pin, state);
            var kept = new List<string>();
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                if (i == 0 && line == title) continue;
                if (line == title && kept.Count == 0) continue;
                if (!string.IsNullOrEmpty(lockReason) && line == lockReason) continue;
                if (!string.IsNullOrEmpty(actionLine) && line == actionLine) continue;
                kept.Add(line);
            }
            return string.Join("\n", kept.ToArray());
        }

        /// <summary>
        /// R7: Detay karti durum satiri — kilit nedeni kirmizi, sahiplenilen
        /// mekan altin, hazir alim/tasinma yesil gosterilir.
        /// </summary>
        public static string FormatDetailStatusEn(CityMapPin pin, GameState state)
        {
            if (pin == null) return "";
            if (!string.IsNullOrEmpty(pin.LockReasonEn)) return pin.LockReasonEn;
            return ActionLineFor(pin, state);
        }

        private void RefreshNeighborhoodHighlight(Neighborhood selected)
        {
            Neighborhood[] hoods = { Neighborhood.Harbor, Neighborhood.Market, Neighborhood.Seaside };
            for (int i = 0; i < _neighborhoodImages.Length; i++)
            {
                if (_neighborhoodImages[i] == null) continue;
                _neighborhoodImages[i].color = hoods[i] == selected
                    ? Color.white
                    : WithAlpha(Color.white, 0.55f);
            }
        }

        // ------------------------------------------------------------------
        // CITY LEADERBOARD (salt okunur RivalLeaderboard)
        // ------------------------------------------------------------------

        private void RefreshLeaderboard()
        {
            GameState state = _session != null ? _session.State : null;
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            IReadOnlyList<RivalLeaderboardRow> rows = RivalLeaderboard.Build(state, catalog, LeaderboardRowCount);
            int maxValue = 1;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] != null && rows[i].VenueValue > maxValue) maxValue = rows[i].VenueValue;
            }
            for (int i = 0; i < LeaderboardRowCount; i++)
            {
                LeaderboardRowView view = _leaderboardRows[i];
                if (view == null || view.Root == null) continue;
                if (i >= rows.Count)
                {
                    if (view.Root.activeSelf) view.Root.SetActive(false);
                    continue;
                }
                if (!view.Root.activeSelf) view.Root.SetActive(true);
                RivalLeaderboardRow row = rows[i];
                Color accent = LeaderboardRowAccent(row.Rank, row.IsPlayer);
                Color baseDark = WithAlpha(UiTheme.ModalDimColor, 1f);
                if (view.Border != null)
                {
                    view.Border.color = row.IsPlayer
                        ? accent
                        : WithAlpha(Color.Lerp(baseDark, accent, 0.72f), 1f);
                }
                if (view.Background != null)
                {
                    view.Background.color = WithAlpha(Color.Lerp(baseDark, accent, row.IsPlayer ? 0.42f : 0.24f), 1f);
                }
                if (view.RankText != null)
                {
                    view.RankText.text = "#" + row.Rank;
                    view.RankText.color = Color.Lerp(accent, Color.white, row.IsPlayer ? 0.16f : 0.48f);
                }
                if (view.NameText != null)
                {
                    string shownName = row.IsPlayer ? SanitizePlayerDisplayName(row.Name) : row.Name;
                    view.NameText.text = shownName + (row.IsPlayer ? " (YOU)" : "");
                    view.NameText.color = Color.white;
                }
                if (view.WeeklyText != null)
                {
                    view.WeeklyText.text = HudTextFormatter.FormatCash(row.WeeklyValue) + "/wk";
                    view.WeeklyText.color = Color.Lerp(accent, Color.white, row.IsPlayer ? 0.25f : 0.74f);
                }
                if (view.MetaText != null)
                {
                    view.MetaText.text = FormatLeaderboardMeta(row.VenueValue);
                    view.MetaText.color = WithAlpha(Color.white, 0.94f);
                }
                if (view.ProgressFill != null)
                {
                    view.ProgressFill.color = accent;
                    float ratio = Mathf.Clamp01((float)row.VenueValue / Mathf.Max(1, maxValue));
                    Vector2 size = view.ProgressFill.rectTransform.sizeDelta;
                    size.x = LeaderboardBarWidth * ratio;
                    view.ProgressFill.rectTransform.sizeDelta = size;
                }
            }
            if (_leaderboardFooterText != null)
            {
                bool showFooter = rows.Count < LeaderboardRowCount;
                _leaderboardFooterText.gameObject.SetActive(showFooter);
                if (showFooter) _leaderboardFooterText.text = BuildLeaderboardFooter(state, catalog);
            }
        }

        /// <summary>
        /// R7/VP7-49: Test/QA profil adlari liderlik tablosunda gorunmesin
        /// (yalniz gorsel fallback; kayitli veri degismez).
        /// </summary>
        public static string SanitizePlayerDisplayName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "Lucky Tony";
            string trimmed = name.Trim();
            string lower = trimmed.ToLowerInvariant();
            if (lower == "unnamed" || lower == "smoke tester" || lower == "smoke") return "Lucky Tony";
            if (lower.StartsWith("smoke tester")) return "Lucky Tony" + trimmed.Substring("Smoke Tester".Length);
            return trimmed;
        }

        /// <summary>
        /// V64: liderlik satirinin tek metrigi; siralama modalindaki "VENUE VALUE"
        /// kolonuyla ayni ad, olcek ve deger ("Venue value $15,000").
        /// </summary>
        public static string FormatLeaderboardMeta(int venueValue)
        {
            return RivalLeaderboard.MetricName + " " + HudTextFormatter.FormatCash(venueValue);
        }

        private static Color LeaderboardRowAccent(int rank, bool isPlayer)
        {
            if (isPlayer) return UiTheme.AccentGold;
            switch (rank)
            {
                case 1: return UiTheme.AccentGold;
                case 2: return UiTheme.Hex("6FA8DC");
                case 3: return UiTheme.Hex("E06C60");
                case 4: return UiTheme.AccentNeon;
                default: return UiTheme.Hex("8A9AB0");
            }
        }

        private static string BuildLeaderboardFooter(GameState state, IContentCatalog catalog)
        {
            if (state == null) return "No city data yet.";
            int interval = RivalSimulator.GetRankInterval(catalog);
            WeeklyRankSnapshotState snapshot = state.LatestRankSnapshot;
            if (snapshot != null && snapshot.Entries != null && snapshot.Entries.Count > 0)
            {
                // ART retest12 (08*): kısa, ellipsis'e düşmeyen alt satır.
                return "Weekly table · Night " + snapshot.NightNumber
                    + "\n" + RivalLeaderboard.FormulaLine;
            }
            int liveRank = RivalSimulator.CalculateLivePlayerRank(state, catalog);
            return "City rank #" + liveRank + " · First table: Night " + interval
                + "\n" + RivalLeaderboard.FormulaLine;
        }

        // ------------------------------------------------------------------
        // CITY MILESTONES (salt okunur MilestoneManager / MilestoneDefinitions)
        // ------------------------------------------------------------------

        private void RefreshMilestones()
        {
            GameState state = _session != null ? _session.State : null;
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            MilestoneManager manager = EnsureMilestoneManager();
            IReadOnlyList<MilestoneCardEntry> entries = manager != null
                ? manager.GetCityMilestones(state, catalog, MilestoneRowCount)
                : MilestoneDefinitions.BuildCityMilestones(state, catalog, MilestoneRowCount);

            for (int i = 0; i < MilestoneRowCount; i++)
            {
                MilestoneRowView view = _milestoneRows[i];
                if (view == null || view.Root == null) continue;
                if (i >= entries.Count)
                {
                    if (view.Root.activeSelf) view.Root.SetActive(false);
                    continue;
                }
                if (!view.Root.activeSelf) view.Root.SetActive(true);
                MilestoneCardEntry entry = entries[i];
                if (view.TickText != null)
                {
                    view.TickText.text = entry.IsCompleted ? "OK" : (entry.IsActive ? "•" : "LOCK");
                    // Krem zemin uzerinde okunur koyu tonlar (>=4.5:1).
                    view.TickText.color = entry.IsCompleted
                        ? UiTheme.SuccessTextOnCream
                        : (entry.IsActive ? UiTheme.InkGold : CreamBodyInk);
                }
                if (view.NameText != null)
                {
                    view.NameText.text = entry.DisplayNameEn;
                    view.NameText.color = UiTheme.Ink900;
                }
                if (view.DescriptionText != null)
                {
                    view.DescriptionText.text = entry.DescriptionEn;
                    view.DescriptionText.color = CreamBodyInk;
                }
                if (view.RewardText != null)
                {
                    view.RewardText.text = entry.RewardLabelEn;
                    view.RewardText.color = CreamMutedInk;
                }
                if (view.BadgeText != null)
                {
                    view.BadgeText.text = entry.BadgeLabelEn;
                    view.BadgeText.color = UiTheme.Ink900;
                }
                if (view.BadgeBackground != null)
                {
                    Color badgeAccent = entry.IsCompleted
                        ? UiTheme.Green500
                        : (entry.IsActive ? UiTheme.AccentGold : UiTheme.Hex("8A9AB0"));
                    view.BadgeBackground.color = WithAlpha(badgeAccent, entry.IsCompleted ? 0.58f : (entry.IsActive ? 0.72f : 0.30f));
                }
                if (view.ProgressFill != null)
                {
                    float ratio = Mathf.Clamp01(entry.Progress01);
                    Vector2 size = view.ProgressFill.rectTransform.sizeDelta;
                    size.x = MilestoneBarWidth * ratio;
                    view.ProgressFill.rectTransform.sizeDelta = size;
                    view.ProgressFill.color = entry.IsUnlocked ? UiTheme.SuccessTextOnCream : UiTheme.Hex("8A9AB0");
                }
            }
        }

        // ------------------------------------------------------------------
        // Satın alma / taşınma (W2c) akışı korunur
        // ------------------------------------------------------------------

        private void OnBuyClicked()
        {
            AudioManager.Click();
            BuySelectedPin();
        }

        private void BuySelectedPin()
        {
            if (EnsureController() == null)
            {
                // Sessiz donme (BUG-03 belirti) yerine neden hem gorunur hem loglu olsun.
                LastFailureReason = "missing_manager";
                Debug.LogWarning("[CityMapPanel] CityMapController bulunamadi; mekan secimi yapilamadi.");
                Toast(PlayerErrorMessages.VenueFailure("missing_manager"));
                Refresh();
                return;
            }
            // Taşınma (aktif mekân varken) doğrudan uygulanmaz: onay penceresi açılır.
            // İlk alım ve onay paneli olmayan eski prefab davranışı eskisi gibi sürer.
            GameState stateForSelection = _session != null ? _session.State : null;
            CityMapPin selectedPin = _controller.SelectedPin;
            if (_confirmRoot != null && stateForSelection != null && selectedPin != null
                && selectedPin.CanBuy && RelocationCalculator.FindActiveVenue(stateForSelection) != null)
            {
                OpenConfirmation(selectedPin);
                return;
            }

            bool ok = _controller.TryBuySelectedPin();
            LastFailureReason = _controller.LastFailureReason;
            if (!ok)
            {
                string reason = !string.IsNullOrEmpty(_controller.LastLockReasonEn)
                    ? _controller.LastLockReasonEn
                    : LastFailureReason;
                Toast(PlayerErrorMessages.VenueFailure(reason));
                Refresh();
            }
        }

        private void OpenConfirmation(CityMapPin pin)
        {
            if (EnsureController() == null || pin == null) return;
            _pendingPin = pin;
            _pendingOptions = new RelocationOptions();
            _pendingOptions.ItemHandling = RelocationItemHandling.TransportItems;
            _pendingOptions.SellUnfittingItems = true;
            RelocationPreview autoPreview = _controller.PreviewSelectedPin(_pendingOptions);
            // D-12 varsayılanı: müdürlü 2→3 mekân pasifte kalır; oyuncu onayda satışa çevirebilir.
            _pendingOptions.OldVenueDisposition = autoPreview.PassiveEligible
                ? OldVenueDisposition.KeepPassive
                : OldVenueDisposition.Sell;
            _confirmOpen = true;
            if (_confirmRoot != null) _confirmRoot.SetActive(true);
            HideConfirmChrome();
            RefreshConfirmation();
            // A11Y18-01: harita onay modalı ilk odak + odak tuzağı + Esc ile kapatma.
            FocusNavigator.OpenPanel(this, _confirmRoot != null ? _confirmRoot : gameObject,
                new[] { "ConfirmButton", "CancelButton" }, delegate { CloseConfirmation(); });
        }

        private void CloseConfirmation()
        {
            FocusNavigator.CloseScope(this);
            _confirmOpen = false;
            _pendingPin = null;
            if (_confirmRoot != null && _confirmRoot.activeSelf) _confirmRoot.SetActive(false);
            RestoreConfirmChrome();
        }

        // Onay acilirken detay karti + liderlik/milestone + aksiyon cubugu
        // gizlenir; boylece yari saydam lacivert backdrop arkasinda yalniz
        // sehr haritasi kalir (VP8-16).
        private void HideConfirmChrome()
        {
            if (_confirmHiddenRoots.Count > 0) return;
            Transform scope = transform.Find("CityMapRoot");
            if (scope == null) scope = transform;
            for (int i = 0; i < ConfirmHiddenNodeNames.Length; i++)
            {
                Transform node = UiLookup.FindChild(scope, ConfirmHiddenNodeNames[i]);
                if (node == null || !node.gameObject.activeSelf) continue;
                node.gameObject.SetActive(false);
                _confirmHiddenRoots.Add(node.gameObject);
            }
        }

        private void RestoreConfirmChrome()
        {
            for (int i = 0; i < _confirmHiddenRoots.Count; i++)
            {
                if (_confirmHiddenRoots[i] != null) _confirmHiddenRoots[i].SetActive(true);
            }
            _confirmHiddenRoots.Clear();
        }

        private void ToggleItemsMode()
        {
            if (!_confirmOpen) return;
            _pendingOptions.ItemHandling = _pendingOptions.ItemHandling == RelocationItemHandling.TransportItems
                ? RelocationItemHandling.SellItems
                : RelocationItemHandling.TransportItems;
            RefreshConfirmation();
        }

        private void ToggleOldVenueDisposition()
        {
            if (!_confirmOpen) return;
            _pendingOptions.OldVenueDisposition = _pendingOptions.OldVenueDisposition == OldVenueDisposition.KeepPassive
                ? OldVenueDisposition.Sell
                : OldVenueDisposition.KeepPassive;
            RefreshConfirmation();
        }

        private void RefreshConfirmation()
        {
            if (!_confirmOpen || _pendingPin == null || EnsureController() == null) return;
            RelocationPreview preview = _controller.PreviewSelectedPin(_pendingOptions);
            GameState state = _session != null ? _session.State : null;
            UiLookup.SetText(_confirmTitleText, FormatConfirmTitle(preview));
            UiLookup.SetText(_confirmNewVenueText, FormatNewVenueValue(preview));
            UiLookup.SetText(_itemsModeLabel, FormatItemsValue(preview, _pendingOptions));
            UiLookup.SetText(_confirmTransportText, FormatTransportValue(preview));
            UiLookup.SetText(_oldVenueLabel, FormatOldVenueValue(preview));
            UiLookup.SetText(_confirmCashText, FormatCashAfterValue(preview));
            if (_confirmBodyText != null) UiLookup.SetText(_confirmBodyText, "");
            bool failed = preview != null && !preview.CanRelocate;
            if (_confirmFailureText != null)
            {
                UiLookup.SetText(_confirmFailureText, failed ? FormatPreviewFailure(preview.ReasonCode) : "");
                if (_confirmFailureText.gameObject.activeSelf != failed)
                    _confirmFailureText.gameObject.SetActive(failed);
            }
            bool hasOldVenue = state != null && RelocationCalculator.FindActiveVenue(state) != null;
            if (_oldVenueButton != null)
            {
                if (_oldVenueButton.gameObject.activeSelf != hasOldVenue)
                    _oldVenueButton.gameObject.SetActive(hasOldVenue);
                _oldVenueButton.interactable = hasOldVenue && preview != null && preview.PassiveEligible;
            }
            if (_oldVenueSwitch != null)
            {
                bool showOldSwitch = hasOldVenue && preview != null && preview.PassiveEligible;
                if (_oldVenueSwitch.activeSelf != showOldSwitch) _oldVenueSwitch.SetActive(showOldSwitch);
            }
            if (_itemsSwitch != null && !_itemsSwitch.activeSelf) _itemsSwitch.SetActive(true);
            UiLookup.SetText(_itemsSwitchLabel, ItemsToggleLabel(_pendingOptions));
            UiLookup.SetText(_oldVenueSwitchLabel, OldVenueToggleLabel(_pendingOptions));
            if (_confirmButton != null) _confirmButton.interactable = preview != null && preview.CanRelocate;
        }

        /// <summary>HCI18-29: satırdaki kapsül tıklanınca ne olacağını söyler (şu anki modun tersi).</summary>
        public static string ItemsToggleLabel(RelocationOptions options)
        {
            return options != null && options.ItemHandling == RelocationItemHandling.SellItems
                ? ItemsToggleMoveLabel
                : ItemsToggleSellLabel;
        }

        /// <summary>HCI18-29: eski mekân kapsülü mevcut seçimin tersi eylemi yazar.</summary>
        public static string OldVenueToggleLabel(RelocationOptions options)
        {
            return options != null && options.OldVenueDisposition == OldVenueDisposition.KeepPassive
                ? OldVenueToggleSellLabel
                : OldVenueToggleKeepLabel;
        }

        // ---- Onay penceresi tek ozet formatlayicilari (saf, test edilebilir) ----

        public static string FormatConfirmTitle(RelocationPreview preview)
        {
            if (preview == null || string.IsNullOrEmpty(preview.TargetNameEn)) return "Relocate";
            return "Relocate to " + preview.TargetNameEn;
        }

        public static string FormatNewVenueValue(RelocationPreview preview)
        {
            if (preview == null) return "";
            return HudTextFormatter.FormatCash(preview.PurchasePrice)
                + " · rent " + HudTextFormatter.FormatCash(preview.NewBaseRentPerNight) + "/night";
        }

        public static string FormatItemsValue(RelocationPreview preview, RelocationOptions options)
        {
            if (preview == null) return "";
            if (options != null && options.ItemHandling == RelocationItemHandling.SellItems)
            {
                return preview.ItemSaleProceeds > 0
                    ? "Sell all items " + HudTextFormatter.FormatSignedCash(preview.ItemSaleProceeds)
                    : "Sell all items";
            }
            if (preview.ItemsToMove == 0 && preview.ItemsToSell == 0) return "No items to move";
            if (preview.ItemsToMove == 0 && preview.ItemsToSell > 0)
            {
                return preview.ItemSaleProceeds > 0
                    ? "Sell all items " + HudTextFormatter.FormatSignedCash(preview.ItemSaleProceeds)
                    : "Sell all items";
            }
            string text = "Move " + preview.ItemsToMove + (preview.ItemsToMove == 1 ? " item" : " items");
            if (preview.ItemsToSell > 0)
            {
                text += " · " + preview.ItemsToSell + " sold "
                    + HudTextFormatter.FormatSignedCash(preview.ItemSaleProceeds);
            }
            return text;
        }

        public static string FormatTransportValue(RelocationPreview preview)
        {
            if (preview == null || preview.TransportCost <= 0) return "$0";
            string cash = HudTextFormatter.FormatCash(preview.TransportCost);
            return cash.StartsWith("$") ? "-" + cash : cash;
        }

        public static string FormatOldVenueValue(RelocationPreview preview)
        {
            if (preview == null) return "";
            if (preview.PassiveEligible && preview.WillKeepPassive) return "Kept passive (manager runs it)";
            if (preview.SaleValue > 0) return "Sold for " + HudTextFormatter.FormatSignedCash(preview.SaleValue);
            return "Sold";
        }

        public static string FormatCashAfterValue(RelocationPreview preview)
        {
            return preview != null ? HudTextFormatter.FormatCash(preview.CashAfter) : "";
        }

        private void StyleConfirmRuntimeButtons()
        {
            Button cancel = UiLookup.FindComponent<Button>(transform, "RelocationConfirmPanel/CancelButton");
            UiRoundedStyle.ApplyPrefabButton(_confirmButton, ConfirmButtonColor, ConfirmButtonTextColor, "green",
                ConfirmButtonFontSize, 16f);
            UiRoundedStyle.ApplyPrefabButton(cancel, CancelButtonColor, CancelButtonTextColor, "cream",
                ConfirmButtonFontSize, 16f);
            StyleConfirmRowButton(_itemsModeButton);
            StyleConfirmRowButton(_oldVenueButton);
        }

        private static void StyleConfirmRowButton(Button button)
        {
            if (button == null) return;
            Image image = button.GetComponent<Image>();
            if (image == null) return;
            UiRoundedStyle.ApplySurface(image, ConfirmRowButtonColor);
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.12f, 1.10f, 1.04f, 1f),
                pressedColor = new Color(0.88f, 0.86f, 0.82f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.62f, 0.62f, 0.58f, 0.72f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
        }

        /// <summary>Onay gövdesi (İngilizce, D-18): bedel, eski mekân, eşyalar, net nakit, kira.</summary>
        public static string FormatPreviewBody(RelocationPreview preview, GameState state)
        {
            if (preview == null) return "";
            var lines = new List<string>();
            lines.Add("New venue: " + HudTextFormatter.FormatCash(preview.PurchasePrice)
                + " · rent " + HudTextFormatter.FormatCash(preview.NewBaseRentPerNight) + "/night");
            if (state != null && RelocationCalculator.FindActiveVenue(state) != null)
            {
                lines.Add(preview.WillKeepPassive
                    ? "Old venue: kept passive — your manager keeps it running."
                    : "Old venue sold: " + HudTextFormatter.FormatSignedCash(preview.SaleValue));
                if (!preview.WillKeepPassive)
                {
                    if (preview.ItemsToSell > 0 && preview.ItemsToMove == 0 && preview.ItemSaleProceeds > 0)
                        lines.Add("All items sold: " + HudTextFormatter.FormatSignedCash(preview.ItemSaleProceeds));
                    else
                    {
                        lines.Add("Items moved: " + preview.ItemsToMove
                            + (preview.ItemsToSell > 0 ? " · items that do not fit are sold: " + preview.ItemsToSell : ""));
                        if (preview.ItemSaleProceeds > 0)
                            lines.Add("Unfitting items sold: " + HudTextFormatter.FormatSignedCash(preview.ItemSaleProceeds));
                        if (preview.TransportCost > 0)
                            lines.Add("Transport: -" + HudTextFormatter.FormatCash(preview.TransportCost).Substring(1));
                    }
                }
            }
            lines.Add("Cash after relocation: " + HudTextFormatter.FormatCash(preview.CashAfter));
            if (!preview.CanRelocate)
                lines.Add(FormatPreviewFailure(preview.ReasonCode));
            return string.Join("\n", lines);
        }

        public static string FormatPreviewFailure(string reasonCode)
        {
            return PlayerErrorMessages.PreviewFailure(reasonCode);
        }

        private void ConfirmRelocation()
        {
            if (!_confirmOpen || EnsureController() == null) return;
            bool ok = _controller.TryRelocateSelectedPin(_pendingOptions);
            LastFailureReason = _controller.LastFailureReason;
            if (ok)
            {
                CloseConfirmation();
                // OnVenueSelected Venue sahnesine taşır.
            }
            else
            {
                Toast(PlayerErrorMessages.RelocationFailure(LastFailureReason));
                RefreshConfirmation();
            }
        }

        private void ShowRankings()
        {
            RankingPanel ranking = FindAnyObjectByType<RankingPanel>(FindObjectsInactive.Include);
            if (ranking == null)
            {
                Toast("Weekly rankings are unavailable here.");
                return;
            }
            ranking.ShowLatest();
        }

        private void SelectVenue(string venueDefinitionId)
        {
            if (EnsureController() == null)
            {
                LastFailureReason = "missing_manager";
                Debug.LogWarning("[CityMapPanel] CityMapController bulunamadi; mekan secimi yapilamadi.");
                Toast(PlayerErrorMessages.VenueFailure("missing_manager"));
                Refresh();
                return;
            }
            if (_controller.Pins != null)
            {
                for (int i = 0; i < _controller.Pins.Count; i++)
                {
                    CityMapPin pin = _controller.Pins[i];
                    if (pin != null && pin.VenueId == venueDefinitionId) _controller.SelectPin(pin);
                }
            }
            BuySelectedPin();
        }

        private void OnVenueSelected(RelocationExecutionResult result)
        {
            if (result != null && result.Success)
            {
                AudioManager audio = AudioManager.Instance;
                if (audio != null) audio.PlayCashRegister();
                SceneFlow.LoadVenue();
            }
        }

        private void LeaveMap()
        {
            GameState state = _session != null ? _session.State : null;
            // D-29: mekan yokken donus dugmesi gizlidir; sokaga donulmez.
            if (state != null && RelocationCalculator.FindActiveVenue(state) != null)
            {
                SceneFlow.LoadVenue();
            }
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }
    }
}
