using System.Collections.Generic;
using System.Text;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// W2b personel paneli: kadro (portre, rol, yetenek/sadakat, moral ve
    /// yorgunluk cubuklari, maas, aciklanmis gizli ozellik), 3 adaydan ise
    /// alma (10 rol basamak/oda kapilari StaffGenerator'da), kov/izin/prim/zam
    /// ve atamalar (krupiye->masa, mudur->mekan). FIX-9: ASCII metreler
    /// segmentli altin/yesil barlara donustu; aday kartlari esit 96 px
    /// yukseklikte, liste RectMask2D viewport + scrollbar ile tam satir gosterir.
    /// </summary>
    public class StaffPanel : MonoBehaviour
    {
        [SerializeField] private Sprite[] staffSprites;
        // INT-MODALS: P12 personel sanatı (roller 10, trait'ler 6, statlar 4, atama kartı).
        [Header("Personel sanatı (Art/Generated; SceneBuilder bağlar)")]
        [SerializeField] private Sprite[] roleIconSprites;
        [SerializeField] private Sprite[] traitIconSprites;
        [SerializeField] private Sprite[] statIconSprites;
        [SerializeField] private Sprite assignmentCardSprite;

        public const string AssignmentCardKey = "ui_staff_assign_card_bg_a";
        public static readonly string[] RoleIconKeys =
        {
            "ui_staff_role_dealer_a", "ui_staff_role_security_a", "ui_staff_role_waiter_a",
            "ui_staff_role_bartender_a", "ui_staff_role_technician_a", "ui_staff_role_cleaner_a",
            "ui_staff_role_doorman_a", "ui_staff_role_accountant_a", "ui_staff_role_manager_a",
            "ui_staff_role_artist_a"
        };
        public static readonly string[] TraitIconKeys =
        {
            "ui_staff_trait_honest_a", "ui_staff_trait_lightfingers_a", "ui_staff_trait_informant_a",
            "ui_staff_trait_bruiser_a", "ui_staff_trait_eager_a", "ui_staff_trait_lazy_a"
        };
        public static readonly string[] StatIconKeys =
        {
            "ui_staff_stat_skill_a", "ui_staff_stat_loyalty_a", "ui_staff_stat_morale_a", "ui_staff_stat_fatigue_a"
        };
        public const int StatSkill = 0;
        public const int StatLoyalty = 1;
        public const int StatMorale = 2;
        public const int StatFatigue = 3;
        public const float StatIconSize = 16f;
        public const float StatIconGap = 4f;
        // Atama kartı (P12-19 düz doku; 9-slice değil): 768x480 (16:10).
        public const float AssignmentCardWidth = 768f;
        public const float AssignmentCardHeight = 480f;
        public const float AssignmentCardRowHeight = 38f;
        public const float AssignmentCardRowSpacing = 3f;
        public const int AssignmentCardMaxRows = 5;
        public const float AssignmentCardRowsTop = 208f;
        public const float AssignmentCardContentLeft = 64f;
        public const float AssignmentCardContentWidth = 640f;
        // R10-03: atama kartı istatistik kolon başlıkları (ikon+sayı sırasıyla aynı x).
        public const float AssignmentStatHeaderTop = 192f;
        public const float AssignmentStatHeaderHeight = 14f;
        public const float AssignmentStatHeaderFontSize = 12f;
        public static readonly string[] AssignmentStatHeaders = { "Skill", "Loyalty", "Morale", "Fatigue" };
        public static readonly float[] AssignmentStatColumnX = { 278f, 334f, 390f, 446f };

        /// <summary>Rol ikonu dosya anahtarı (StaffRoleKind sırasıyla aynı).</summary>
        public static string RoleIconSpriteKey(StaffRoleKind kind)
        {
            int index = Mathf.Clamp((int)kind, 0, RoleIconKeys.Length - 1);
            return RoleIconKeys[index];
        }

        /// <summary>Trait ikonu dosya anahtarı (Unknown için null).</summary>
        public static string TraitIconSpriteKey(StaffTrait trait)
        {
            int index = (int)trait - 1;
            return index >= 0 && index < TraitIconKeys.Length ? TraitIconKeys[index] : null;
        }

        /// <summary>Stat ikonu dosya anahtarı (0 skill, 1 loyalty, 2 morale, 3 fatigue).</summary>
        public static string StatIconSpriteKey(int index)
        {
            return StatIconKeys[Mathf.Clamp(index, 0, StatIconKeys.Length - 1)];
        }

        // FIX-9: bolum olculeri tek yerde; hem LayoutSections hem EditMode
        // sinir kutusu testi ayni degerleri kullanir.
        // FIX-25 (r11 / BUG-R11-05): varsayilan gorunumde 3 personel + 3 aday
        // tam gorunur. Panel 1280x876 (y 106..982; ust HUD 102 alti, alt aksiyon
        // cubugu 992 ustu ile cakismaz), personel satiri 110 px, aday satiri 88 px.
        public const int RosterRowHeight = 110;
        public const int CandidateRowHeight = 88;
        public const int AssignmentRowHeight = 44;
        public const int RowSpacing = 6;
        public const float ContentPaddingX = 24f;
        public const float ContentTopPadding = 2f;
        public const float ContentBottomPadding = 16f;
        public const float HeadingHeight = 30f;
        public const float HeadingGap = 2f;
        // A11Y18-06 RefreshButtonHeight 44 px olduktan sonra 3+3+atama ilk görünümde
        // 705 px viewport'a sığsın diye bölüm/buton boşlukları 6→4 (toplam 8 px).
        public const float SectionGap = 4f;
        public const float RefreshButtonHeight = UiTheme.MinTouchTarget; // A11Y18-06: 44 px hedef
        public const float RefreshGap = 4f;
        public const float RefreshButtonWidth = 280f;
        public const float InfoRowHeight = 52f;
        public const float LockedLineHeight = 28f;
        public const float LockedTopPadding = 12f;
        public const float DefaultContentWidth = 1244f;

        public const float PanelWidth = 1280f;
        public const float PanelHeight = 876f;
        public const float PanelScreenX = 320f;
        public const float PanelScreenY = 106f;
        public const float PanelCenterShiftY = 4f;
        public const float SummaryTop = 78f;
        public const float SummaryHeight = 26f;
        public const float ViewportInsetX = 18f;

        /// <summary>
        /// Panel üstü özet satırı ve alttaki kaydırma ipucunun sol/sağ boşluğu: içerik
        /// kutularıyla aynı hizada (18 + 24 = 42). ui_panel_frame_ai_dark'ın altın çizgisi
        /// kenardan 24..29 px içeride; eskiden bu metinler 24'ten başlayıp çizginin
        /// üstüne biniyordu.
        /// </summary>
        public const float PanelTextInsetX = ViewportInsetX + ContentPaddingX;
        public const float ViewportTop = 108f;
        public const float ViewportHeight = 705f;
        public const float MinViewportHeight = 420f;
        public const float ScrollHintTop = 819f;
        public const float ScrollHintGap = 6f;
        public const float ScrollHintHeight = 22f;
        public const float ScrollbarX = 1246f;
        public const float ScrollbarWidth = 10f;
        // FIX-18 (VP9-15 / BUG-R10-05): kaydirma tam satir/section sinirina oturur.
        public const float ScrollSnapDelaySeconds = 0.12f;
        public const float ScrollSnapSpeed = 5200f;

        public const int BarSegmentCount = 10;
        public const float BarSegmentWidth = 10f;
        public const float BarSegmentHeight = 12f;
        public const float BarSegmentGap = 2f;
        public const float BarWidth = BarSegmentCount * BarSegmentWidth + (BarSegmentCount - 1) * BarSegmentGap;

        public const float SummaryFontSize = 20f;
        public const float RowTitleFontSize = 22f;
        public const float CandidateTitleFontSize = 21f;
        // A11Y18-03: gövde/aday satırları 18 px taban.
        public const float RowBodyFontSize = 18f;
        public const float CandidateBodyFontSize = 18f;
        public const float BarLabelFontSize = 18f;
        public const float ActionButtonFontSize = 18f;
        public const float LockedRolesFontSize = 18f;

        // UI-G1: "kadro kartı" ölçüleri. Personel kartı 110 px (FIX-25 aralığı
        // korunur), aday kartı 88 px; portreler altın çerçeveli 64 px madalyon.
        public const float PortraitSizeRoster = 64f;
        public const float PortraitSizeCandidate = 64f;
        public const float PortraitTop = 12f;
        public const float CardPadX = 12f;
        public const float CardTextLeft = 88f;
        public const float CardNameWidth = 250f;
        public const float CardRoleChipX = 346f;
        public const float CardTraitChipX = 510f;
        public const float CardNameTop = 7f;
        public const float CardNameHeight = 26f;
        public const float CardChipTop = 40f;
        public const float CardChipHeight = 24f;
        public const float CardBarTop = 70f;
        public const float CardBarHeight = 22f;
        public const float MeterLabelWidth = 60f;
        public const float MeterValueWidth = 30f;
        public const float MeterWidth = MeterLabelWidth + BarWidth + MeterValueWidth;
        public const float CardFatigueX = 250f;
        public const float CardActionLeft = 600f;
        public const float CardActionTop = 62f;
        // A11Y18-06: Assign/Fire dahil tüm personel aksiyonları 44 px yükseklik
        // (Fire ayrıca onay diyaloğu ister: FireConfirmState).
        public const float CardActionHeight = UiTheme.MinTouchTarget;
        public const float CardActionGap = 6f;
        public const float CardActionIconSize = 16f;
        public const float CardActionFontSize = 18f;
        public const float CardActionFontSizeMin = 16f;
        public const float RoleBadgeSize = 26f;
        public const float PipSize = 11f;
        public const float RosterButtonHeight = 40f;
        public const float CandidateHireWidth = 160f;
        public const float CandidateHireHeight = 44f;
        public const float CardTitleFontSize = 20f;
        public const float CardTitleFontSizeMin = 16f;
        public const float HeadingRibbonHeight = 26f;
        public const float RosterRibbonWidth = 240f;
        public const float CandidatesRibbonWidth = 300f;
        public const float HeadingCountChipWidth = 44f;
        public const float HeadingCountChipHeight = 22f;
        // Atama satirlari (krem-altin cip dili, lacivert zeminde yumusak).
        public const float AssignmentIconSize = 28f;
        public const float AssignmentIconX = 10f;
        public const float AssignmentTextLeft = 48f;
        public const float AssignmentPillWidth = 78f;
        public const float AssignmentPillHeight = 28f;
        public const float AssignmentPillRight = 10f;
        public const float AssignmentFontSize = 18f;
        // Varsayilan (kaydirmasiz) ilk gorunum: 3+ kadro satirinda en fazla 2
        // aday karti tam gorunur; 3. aday tamamen altinda kalir (yarim satir yok).
        public const int DefaultVisibleCandidateRows = 2;
        public const float DefaultViewportBreath = 6f;

        public static readonly Color RowBackgroundColor = UiTheme.Hex("243A50");
        public static readonly Color PortraitBackgroundColor = UiTheme.Hex("162132");
        public static readonly Color RowTitleColor = UiTheme.Light100;
        public static readonly Color RowBodyColor = UiTheme.ModalBodyText;
        public static readonly Color BarTrackColor = UiTheme.Hex("3B4B60");
        public static readonly Color MoraleFillGold = UiTheme.Gold400;
        public static readonly Color FatigueFillGreen = UiTheme.Green500;
        public static readonly Color FatigueFillAmber = UiTheme.Gold400;
        public static readonly Color BarDangerColor = UiTheme.ModalDanger;
        public static readonly Color HireButtonColor = UiTheme.Green500;
        public static readonly Color HireButtonTextColor = UiTheme.Ink900;
        public static readonly Color FireButtonColor = UiTheme.Red600;
        public static readonly Color FireButtonTextColor = UiTheme.Cream100;
        public static readonly Color ActionButtonColor = UiTheme.Cream100;
        public static readonly Color ActionButtonTextColor = UiTheme.Ink900;
        public static readonly Color LockedRolesColor = UiTheme.ModalBodyText;
        public static readonly Color HeadingRibbonColor = UiTheme.Hex("F0E4C8");
        public static readonly Color HeadingRibbonTextColor = UiTheme.Ink900;
        public static readonly Color HeadingCountColor = UiTheme.Hex("8A5E14");

        // QA18 C3 / HCI18-27: personel paneli metinleri tek kaynaktan.
        public const string HiddenTraitLabel = "Trait: reveals after first shift";
        public const string NoTraitLabel = "No trait";
        public const string AssignDealerButtonLabel = "Assign";
        public const string DealerAssignedToast = "Dealer assigned to a free table.";
        public const string RefreshCandidatesButtonLabel = "New candidates";
        public const string FireConfirmTitleText = "FIRE STAFF?";
        public const string FireConfirmConfirmLabel = "Fire";
        public const string FireConfirmCancelLabel = "Cancel";
        public const string FiredToast = "Fired.";

        // Onay diyaloğu durumu (saf, test edilebilir): Fire tek başına işten çıkarmaz.
        public sealed class FireConfirmState
        {
            private string _pendingStaffId = "";
            public bool IsPending { get { return !string.IsNullOrEmpty(_pendingStaffId); } }
            public string PendingStaffId { get { return _pendingStaffId; } }
            public bool Request(string staffId)
            {
                if (string.IsNullOrEmpty(staffId)) return false;
                _pendingStaffId = staffId;
                return true;
            }
            public void Cancel() { _pendingStaffId = ""; }
            public string Confirm()
            {
                string id = _pendingStaffId;
                _pendingStaffId = "";
                return id;
            }
        }

        public static string FormatTraitChipText(StaffTrait trait, bool revealed)
        {
            if (!revealed) return HiddenTraitLabel;
            if (trait == StaffTrait.Unknown) return NoTraitLabel;
            string name = StaffManager.GetTraitDisplayName(trait, true);
            return string.IsNullOrEmpty(name) ? NoTraitLabel : name;
        }

        public static string BuildFireConfirmMessage(string displayName)
        {
            string name = string.IsNullOrWhiteSpace(displayName) ? "this staff member" : displayName.Trim();
            return "Fire " + name + "? This can't be undone.";
        }

        /// <summary>Kaydirma icerigindeki bolum dikdortgenleri (sol-ust orijin).</summary>
        public struct SectionLayout
        {
            public Rect RosterHeading;
            public Rect RosterList;
            public Rect CandidatesHeading;
            public Rect RefreshButton;
            public Rect CandidateList;
            public Rect AssignmentsHeading;
            public Rect AssignmentList;
            public Rect LockedRoles;
            public float ContentHeight;
            public int RosterRows;
            public int CandidateRows;
            public int AssignmentRows;
        }

        private GameSession _session;
        private StaffManager _staffManager;
        private NightController _nightController;
        private GameObject _panelObject;
        private GameObject _dimObject;
        private RectTransform _scrollContent;
        private RectTransform _viewportRect;
        private RectTransform _scrollBarRect;
        private Scrollbar _scrollBar;
        private float _activeViewportHeight = ViewportHeight;
        private float[] _scrollStops = new float[0];
        private float _maxScrollOffset;
        private float _lastScrollOffset;
        private float _scrollSettleTimer = ScrollSnapDelaySeconds;
        private float _snapTarget = -1f;
        private TextMeshProUGUI _summaryText;
        private TextMeshProUGUI _lockedRolesText;
        private TextMeshProUGUI _scrollHintText;
        private Color _scrollHintColor;
        private bool _scrollHintColorCaptured;
        private string _scrollHintBase = "";
        private float _hintContentHeight;
        private float _hintViewportHeight;
        private string _feedbackMessage = "";
        private float _feedbackUntil;

        /// <summary>
        /// Panel içi bildirimin alt ipucu satırında kalma süresi. Modal açıkken toast
        /// katmanı tamamen gizlenir (FIX-17); personel düğmelerinin sonucu bu yüzden
        /// panelin kendi satırında gösterilir.
        /// </summary>
        public const float FeedbackSeconds = 4f;
        private ScrollRect _scrollRect;
        private Transform _rosterHeading;
        private Transform _candidatesHeading;
        private Transform _assignmentsHeading;
        private Transform _rosterRoot;
        private Transform _candidateRoot;
        private Transform _assignmentRoot;
        private Transform _refreshButton;
        private Image _rosterRibbon;
        private Image _candidatesRibbon;
        private TextMeshProUGUI _rosterCountText;
        private TextMeshProUGUI _candidateCountText;
        private RectTransform _rosterCountChip;
        private RectTransform _candidateCountChip;
        private int _rosterRowCount;
        private int _candidateRowCount;
        private int _assignmentRowCount;
        private bool _isOpen;
        // FIX-14: acici dugme modal kokunden alinip VenueSideChrome katmanina tasinir.
        private Button _openerButton;
        private bool _openerAttached;
        private RectTransform _assignmentCardRoot;
        private RectTransform _fireConfirmRoot;
        private readonly FireConfirmState _fireConfirmState = new FireConfirmState();

        public bool IsOpen { get { return _isOpen; } }
        public bool IsAssignmentCardOpen { get { return _assignmentCardRoot != null; } }
        public bool IsFireConfirmOpen { get { return _fireConfirmRoot != null; } }

        // ---- 1920x1080 sinir kutusu ve renk yardimcilari (saf, test edilebilir) ----

        public static Rect PanelScreenRect()
        {
            return new Rect(PanelScreenX, PanelScreenY, PanelWidth, PanelHeight);
        }

        public static Rect ViewportScreenRect()
        {
            return new Rect(PanelScreenX + ViewportInsetX, PanelScreenY + ViewportTop,
                DefaultContentWidth, ViewportHeight);
        }

        public static Color MoraleFillColor(int value)
        {
            return value < 30 ? BarDangerColor : MoraleFillGold;
        }

        public static Color FatigueFillColor(int value)
        {
            if (value <= 30) return FatigueFillGreen;
            if (value <= 60) return FatigueFillAmber;
            return BarDangerColor;
        }

        public static int FilledSegmentCount(int value)
        {
            int clamped = Mathf.Clamp(value, 0, 100);
            int filled = Mathf.RoundToInt(clamped / 100f * BarSegmentCount);
            return Mathf.Clamp(filled, 0, BarSegmentCount);
        }

        public static string BuildMemberTitleLine(string displayName, string roleName)
        {
            return (displayName ?? "") + " · " + (roleName ?? "");
        }

        public static string BuildMemberDetailLine(int skill, int loyalty, int wagePerNight, string traitName, bool wantsLeave)
        {
            string line = "Skill " + skill + "/5 · Loyalty " + loyalty + "/5 · "
                + HudTextFormatter.FormatCash(wagePerNight) + "/night · Trait: " + (traitName ?? "");
            if (wantsLeave) line += " · Wants leave tonight!";
            return line;
        }

        public static string BuildCandidateSummaryLine(int skill, int loyalty, int wagePerNight, int joinedNight)
        {
            return "Skill " + skill + "/5 · Loyalty " + loyalty + "/5 · "
                + HudTextFormatter.FormatCash(wagePerNight) + "/night · Joined night " + joinedNight;
        }

        /// <summary>Rol rozeti ikonu: Dealer=fiş, Security=kalkan, Bartender=kokteyl, Manager=masa.</summary>
        public static GameIcon RoleIcon(StaffRoleKind kind)
        {
            switch (kind)
            {
                case StaffRoleKind.Dealer: return GameIcon.Chip;
                case StaffRoleKind.Security:
                case StaffRoleKind.Doorman: return GameIcon.Shield;
                case StaffRoleKind.Bartender: return GameIcon.Cocktail;
                case StaffRoleKind.Manager: return GameIcon.Table;
                case StaffRoleKind.Accountant: return GameIcon.Coin;
                case StaffRoleKind.Waiter: return GameIcon.Gift;
                case StaffRoleKind.Technician: return GameIcon.Bag;
                case StaffRoleKind.Artist: return GameIcon.Star;
                default: return GameIcon.Sparkle;
            }
        }

        /// <summary>Masa/mekân ataması çipi için kısa metin ("Hi-Lo Table").</summary>
        public static string BuildAssignmentChip(StaffMemberState member, GameState state, IContentCatalog catalog,
            bool onLeave)
        {
            if (member == null) return "";
            if (onLeave) return "On leave";
            if (member.RoleKind == StaffRoleKind.Dealer)
            {
                if (string.IsNullOrEmpty(member.AssignedPlacementId)) return "No table";
                VenueInstanceState venue;
                ItemPlacementState placement = StaffManager.FindPlacement(state, member.AssignedPlacementId, out venue);
                return placement != null ? TableDisplayName(placement, catalog) : "Dealing";
            }
            VenueInstanceState ownVenue = StaffManager.FindVenue(state, member.AssignedVenueInstanceId);
            return ownVenue != null ? VenueDisplayName(ownVenue) : "Floater";
        }

        /// <summary>Kart eylem düğmesi genişliği: ikon + etiket + iç pay.</summary>
        public static float ActionButtonWidth(string label)
        {
            return 16f + CardActionIconSize + 4f + UiGameCards.TextWidth(label, CardActionFontSize, 0.5f) + 12f;
        }

        /// <summary>Eylem satırının toplam genişliği (aralıklar dahil).</summary>
        public static float ActionRowWidth(params string[] labels)
        {
            if (labels == null || labels.Length == 0) return 0f;
            float total = 0f;
            for (int i = 0; i < labels.Length; i++)
            {
                total += ActionButtonWidth(labels[i]);
                if (i > 0) total += CardActionGap;
            }
            return total;
        }

        /// <summary>Görünür kart içeriğinin sağ sınırı (kart genişliği = bölüm kutusu).</summary>
        public static float CardRightEdge
        {
            get { return DefaultContentWidth - 2f * ContentPaddingX; }
        }

        public static string FormatScrollHint(float contentHeight)
        {
            return FormatScrollHint(contentHeight, ViewportHeight);
        }

        public static string FormatScrollHint(float contentHeight, float viewportHeight)
        {
            return FormatScrollHint(contentHeight, viewportHeight, false);
        }

        /// <summary>
        /// Alt ipucu kaydırma konumunu izler: liste sonuna inilince "Scroll for more"
        /// demeye devam etmez (eskiden en altta da aşağı ok gösteriyordu).
        /// </summary>
        public static string FormatScrollHint(float contentHeight, float viewportHeight, bool scrolledToEnd)
        {
            if (contentHeight <= viewportHeight + 0.5f) return "All staff sections shown";
            return scrolledToEnd ? "End of staff list" : "Scroll for more ↓";
        }

        public static float ScrollHintTopFor(float viewportHeight)
        {
            return Mathf.Min(ScrollHintTop, ViewportTop + viewportHeight + ScrollHintGap);
        }

        /// <summary>GameBootstrap/ilerideki baglayicilar icin (panel kendi kendini de cozer).</summary>
        public void Bind(GameSession session, StaffManager staffManager, NightController nightController)
        {
            Unsubscribe();
            _session = session;
            _staffManager = staffManager;
            _nightController = nightController;
            Resolve();
            EnsureOpener();
            EnsureStaff();
            Subscribe();
            Refresh();
        }

        private void Awake()
        {
            Resolve();
            WireButtons();
            EnsureOpener();
            EnsureStaff();
            Subscribe();
            SetPanelVisible(false);
            _isOpen = false;
            Refresh();
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            Resolve();
            EnsureOpener();
            EnsureStaff();
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }

        private void WireButtons()
        {
            UiLookup.FindButton(transform, "CloseButton", delegate { AudioManager.Click(); Close(); });
            UiLookup.FindButton(transform, "RefreshCandidatesButton", OnRefreshCandidatesClicked);
        }

        // FIX-14: "Staff" kapsulu artik StaffPanel/ModalDim ile ayni kokte degil,
        // tum modallarin altindaki VenueSideChrome katmanindadir (Wardrobe ile
        // esit boy ve ayni taban cizgisi). Tiklama burada bir kez baglanir.
        private void EnsureOpener()
        {
            if (_openerAttached) return;
            if (_openerButton == null)
                _openerButton = UiLookup.FindComponent<Button>(transform, VenueChromeVisibility.StaffButtonName);
            if (_openerButton == null) return;
            _openerButton.onClick.RemoveListener(OnOpenerClicked);
            _openerButton.onClick.AddListener(OnOpenerClicked);
            VenueSideChrome.Attach(transform, _openerButton, VenueSideChrome.StaffSlot);
            _openerAttached = true;
        }

        private void OnOpenerClicked()
        {
            AudioManager.Click();
            Toggle();
        }

        private void Subscribe()
        {
            if (_session != null)
            {
                _session.StateChanged -= Refresh;
                _session.StateChanged += Refresh;
            }
            if (_staffManager != null)
            {
                _staffManager.StaffChanged -= Refresh;
                _staffManager.StaffChanged += Refresh;
            }
        }

        private void Unsubscribe()
        {
            if (_session != null) _session.StateChanged -= Refresh;
            if (_staffManager != null) _staffManager.StaffChanged -= Refresh;
        }

        public void Open()
        {
            _feedbackMessage = "";
            EnsureStaff();
            Refresh();
            SetPanelVisible(true);
            UiPanelTween.Show(_panelObject, _dimObject);
            _isOpen = true;
            if (_scrollRect != null)
            {
                _scrollRect.StopMovement();
                _scrollRect.verticalNormalizedPosition = 1f;
            }
            ApplyScrollOffset(0f);
            _lastScrollOffset = 0f;
            _snapTarget = -1f;
            _scrollSettleTimer = ScrollSnapDelaySeconds;
            // A11Y18-01: personel modalı ilk odak + odak tuzağı + Esc (iç kartlar önce kapanır).
            FocusNavigator.OpenPanel(this, _panelObject != null ? _panelObject : gameObject,
                null, HandleStaffEscape);
        }

        public void Close()
        {
            FocusNavigator.CloseScope(this);
            CloseAssignmentCard();
            CloseFireConfirm();
            _isOpen = false;
            UiPanelTween.Hide(_panelObject, _dimObject, delegate { if (!_isOpen) SetPanelVisible(false); });
        }

        /// <summary>Esc: açık atama/fire onay kartı varsa onu, yoksa personel panelini kapatır.</summary>
        private void HandleStaffEscape()
        {
            if (_assignmentCardRoot != null)
            {
                CloseAssignmentCard();
                return;
            }
            if (_fireConfirmRoot != null)
            {
                CloseFireConfirm();
                return;
            }
            Close();
        }

        public void Toggle()
        {
            if (_isOpen) Close();
            else Open();
        }

        private void SetPanelVisible(bool visible)
        {
            if (_panelObject != null) _panelObject.SetActive(visible);
            if (_dimObject != null) _dimObject.SetActive(visible);
        }

        public void Refresh()
        {
            EnsureStaff();
            GameState state = _session != null ? _session.State : null;
            IContentCatalog catalog = _staffManager != null && _staffManager.Catalog != null
                ? _staffManager.Catalog
                : (_session != null ? _session.Catalog : null);
            if (state == null) return;

            VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
            if (venue == null) venue = StaffGenerator.FindActiveVenue(state);
            UiLookup.SetText(_summaryText, BuildSummary(state, venue));
            CloseAssignmentCard();
            CloseFireConfirm();

            RebuildRoster(state, catalog);
            RebuildCandidates(state, catalog);
            RebuildAssignments(state, catalog);
            if (_rosterCountText != null)
                _rosterCountText.text = (state.Staff != null ? state.Staff.Count : 0).ToString();
            if (_candidateCountText != null)
                _candidateCountText.text = "(" + _candidateRowCount + ")";

            List<string> locked = StaffManager.DescribeLockedRoles(state, catalog);
            if (locked.Count > 0)
            {
                var builder = new StringBuilder();
                builder.Append("<b><color=#F6C34E>Locked roles</color></b>\n");
                for (int i = 0; i < locked.Count; i++)
                {
                    builder.Append("• ").Append(locked[i].Replace(" - ", " — ")).Append("\n");
                }
                UiLookup.SetText(_lockedRolesText, builder.ToString().TrimEnd());
            }
            else
            {
                UiLookup.SetText(_lockedRolesText, "");
            }

            LayoutSections(locked.Count);
        }

        private static string BuildSummary(GameState state, VenueInstanceState venue)
        {
            int wages = StaffNightModifiers.CalculateWagesDue(state);
            string place = venue != null
                ? "Tier " + (int)venue.Tier + " venue" + (!string.IsNullOrEmpty(venue.DisplayName) ? " · " + venue.DisplayName : "")
                : "No venue yet";
            return place + " · " + state.Staff.Count + " on staff · wages "
                + HudTextFormatter.FormatCash(wages) + "/night · cash "
                + HudTextFormatter.FormatCash(state.Resources.Cash)
                + " · Night " + state.NightNumber + " (" + state.CurrentPhase + ")";
        }

        /// <summary>
        /// Bolumleri kaydirma iceriginde ust uste diz; butun bosluklar
        /// guvenli (basliklar arasi 8 px, dugme ile ilk aday arasi 12 px).
        /// Saf fonksiyon: EditMode sinir kutusu testi dogrudan cagirir.
        /// </summary>
        public static SectionLayout ComputeLayout(int rosterRows, int candidateRows,
            int assignmentRows, int lockedLines, float width = DefaultContentWidth)
        {
            if (width < 240f) width = 240f;
            var layout = new SectionLayout();
            layout.RosterRows = rosterRows > 0 ? rosterRows : 0;
            layout.CandidateRows = candidateRows > 0 ? candidateRows : 0;
            layout.AssignmentRows = assignmentRows > 0 ? assignmentRows : 0;
            float left = ContentPaddingX;
            float boxWidth = width - ContentPaddingX * 2f;
            float cursor = ContentTopPadding;

            layout.RosterHeading = new Rect(left, cursor, boxWidth, HeadingHeight);
            cursor += HeadingHeight + HeadingGap;
            float rosterHeight = SectionHeight(rosterRows, RosterRowHeight);
            layout.RosterList = new Rect(left, cursor, boxWidth, rosterHeight);
            cursor += rosterHeight + SectionGap;

            // Aday basligi ve "New candidates" dugmesi ayni satirda: baslik
            // solda, dugme sagda; ilk aday karti dugmeden 12 px asagida baslar.
            layout.CandidatesHeading = new Rect(left, cursor, 400f, HeadingHeight);
            float refreshWidth = Mathf.Min(RefreshButtonWidth, Mathf.Max(120f, boxWidth - 420f));
            layout.RefreshButton = new Rect(left + boxWidth - refreshWidth, cursor, refreshWidth, RefreshButtonHeight);
            cursor += RefreshButtonHeight + RefreshGap;
            float candidateHeight = SectionHeight(candidateRows, CandidateRowHeight);
            layout.CandidateList = new Rect(left, cursor, boxWidth, candidateHeight);
            cursor += candidateHeight + SectionGap;

            layout.AssignmentsHeading = new Rect(left, cursor, boxWidth, HeadingHeight);
            cursor += HeadingHeight + HeadingGap;
            float assignmentHeight = SectionHeight(assignmentRows, AssignmentRowHeight);
            layout.AssignmentList = new Rect(left, cursor, boxWidth, assignmentHeight);
            cursor += assignmentHeight + SectionGap;

            float lockedHeight = lockedLines > 0
                ? LockedTopPadding + (lockedLines + 1) * LockedLineHeight
                : 0f;
            layout.LockedRoles = new Rect(left, cursor, boxWidth, lockedHeight);
            cursor += lockedHeight;
            layout.ContentHeight = cursor + ContentBottomPadding;
            return layout;
        }

        private void LayoutSections(int lockedLineCount)
        {
            if (_scrollContent == null) return;
            float width = _scrollContent.rect.width > 0f ? _scrollContent.rect.width : DefaultContentWidth;
            SectionLayout layout = ComputeLayout(_rosterRowCount, _candidateRowCount,
                _assignmentRowCount, lockedLineCount, width);

            PlaceRect(_rosterHeading, layout.RosterHeading);
            PlaceRect(_rosterRoot, layout.RosterList);
            PlaceRect(_candidatesHeading, layout.CandidatesHeading);
            PlaceHeadingRibbon(_rosterRibbon, layout.RosterHeading, RosterRibbonWidth, _rosterCountChip);
            PlaceHeadingRibbon(_candidatesRibbon, layout.CandidatesHeading, CandidatesRibbonWidth,
                _candidateCountChip);
            PlaceFixedWidth(_refreshButton, layout.RefreshButton);
            PlaceRect(_candidateRoot, layout.CandidateList);
            PlaceRect(_assignmentsHeading, layout.AssignmentsHeading);
            PlaceRect(_assignmentRoot, layout.AssignmentList);
            PlaceRect(_lockedRolesText != null ? _lockedRolesText.transform : null, layout.LockedRoles);

            // FIX-18: viewport yuksekligi satir sinirina oturan en buyuk penceredir;
            // tasan icerik icin alt bosluk, son kaydirma durusu da temiz bir satir
            // sinirina oturacak sekilde hesaplanir. Boylece hicbir durusta yarim
            // kart/satir gorunmez.
            // UI-G1 r13: 3+ kadro satirinda ilk gorunum en fazla 2 aday karti
            // gosterir; 3. aday tamamen viewport altinda kalir (yarim satir yok).
            float viewportCap = Mathf.Min(ViewportHeight, DefaultViewportCap(layout));
            float viewportHeight = ChooseViewportHeight(layout, viewportCap);
            float tailPadding = ComputeTailPadding(layout, viewportHeight);
            _activeViewportHeight = viewportHeight;
            float panelHeight = PanelHeight;
            if (_viewportRect != null && _viewportRect.parent is RectTransform panelRect
                && panelRect.rect.height > 0f)
            {
                panelHeight = panelRect.rect.height;
            }
            if (_viewportRect != null)
            {
                float bottomInset = Mathf.Max(0f, panelHeight - ViewportTop - viewportHeight);
                _viewportRect.offsetMin = new Vector2(ViewportInsetX, bottomInset);
                _viewportRect.offsetMax = new Vector2(-ViewportInsetX, -ViewportTop);
            }
            if (_scrollBarRect != null)
            {
                _scrollBarRect.anchorMin = new Vector2(0f, 1f);
                _scrollBarRect.anchorMax = new Vector2(0f, 1f);
                _scrollBarRect.pivot = new Vector2(0f, 1f);
                _scrollBarRect.anchoredPosition = new Vector2(ScrollbarX, -ViewportTop);
                _scrollBarRect.sizeDelta = new Vector2(ScrollbarWidth, viewportHeight);
            }
            if (_summaryText != null)
            {
                RectTransform summaryRect = _summaryText.rectTransform;
                summaryRect.anchorMin = new Vector2(0f, 1f);
                summaryRect.anchorMax = new Vector2(1f, 1f);
                summaryRect.pivot = new Vector2(0.5f, 0.5f);
                summaryRect.offsetMin = new Vector2(PanelTextInsetX, -(SummaryTop + SummaryHeight));
                summaryRect.offsetMax = new Vector2(-PanelTextInsetX, -SummaryTop);
            }

            float contentHeight = layout.ContentHeight + tailPadding;
            _scrollContent.offsetMin = new Vector2(_scrollContent.offsetMin.x, -contentHeight);
            _scrollContent.offsetMax = new Vector2(_scrollContent.offsetMax.x, 0f);
            _maxScrollOffset = Mathf.Max(0f, contentHeight - viewportHeight);
            _scrollStops = BuildScrollStops(layout, viewportHeight, tailPadding);
            if (_scrollBar != null)
            {
                _scrollBar.size = contentHeight > 0.01f ? Mathf.Clamp01(viewportHeight / contentHeight) : 1f;
            }
            if (_scrollHintText != null)
            {
                _hintContentHeight = layout.ContentHeight;
                _hintViewportHeight = viewportHeight;
                RectTransform hintRect = _scrollHintText.rectTransform;
                hintRect.anchorMin = new Vector2(0f, 1f);
                hintRect.anchorMax = new Vector2(0f, 1f);
                hintRect.pivot = new Vector2(0f, 1f);
                hintRect.anchoredPosition = new Vector2(PanelTextInsetX, -ScrollHintTopFor(viewportHeight));
                hintRect.sizeDelta = new Vector2(900f, ScrollHintHeight);
            }
            float current = Mathf.Clamp(_scrollContent.anchoredPosition.y, 0f, _maxScrollOffset);
            _lastScrollOffset = current;
            _snapTarget = -1f;
            UpdateScrollHint(current);
        }

        private void UpdateScrollHint(float offset)
        {
            bool atEnd = _maxScrollOffset > 0.5f && offset >= _maxScrollOffset - 0.5f;
            string hint = FormatScrollHint(_hintContentHeight, _hintViewportHeight, atEnd);
            if (hint == _scrollHintBase) return;
            _scrollHintBase = hint;
            ApplyHintLine();
        }

        /// <summary>
        /// Icerikteki satir/baslik/dugme bloklari (icerik koordinati, ust-sol orijin).
        /// Kaydirma gorunurlugu bu bloklarin tamami ya tamamen iceride ya tamamen
        /// disarida olacak sekilde denetlenir.
        /// </summary>
        private static List<Rect> CollectLayoutBlocks(SectionLayout layout)
        {
            var blocks = new List<Rect>();
            blocks.Add(layout.RosterHeading);
            if (layout.RosterRows > 0)
            {
                for (int i = 0; i < layout.RosterRows; i++)
                {
                    blocks.Add(new Rect(layout.RosterList.x,
                        layout.RosterList.y + i * (RosterRowHeight + RowSpacing),
                        layout.RosterList.width, RosterRowHeight));
                }
            }
            else
            {
                blocks.Add(layout.RosterList);
            }
            blocks.Add(layout.CandidatesHeading);
            blocks.Add(layout.RefreshButton);
            if (layout.CandidateRows > 0)
            {
                for (int i = 0; i < layout.CandidateRows; i++)
                {
                    blocks.Add(new Rect(layout.CandidateList.x,
                        layout.CandidateList.y + i * (CandidateRowHeight + RowSpacing),
                        layout.CandidateList.width, CandidateRowHeight));
                }
            }
            else
            {
                blocks.Add(layout.CandidateList);
            }
            blocks.Add(layout.AssignmentsHeading);
            if (layout.AssignmentRows > 0)
            {
                for (int i = 0; i < layout.AssignmentRows; i++)
                {
                    blocks.Add(new Rect(layout.AssignmentList.x,
                        layout.AssignmentList.y + i * (AssignmentRowHeight + RowSpacing),
                        layout.AssignmentList.width, AssignmentRowHeight));
                }
            }
            else
            {
                blocks.Add(layout.AssignmentList);
            }
            if (layout.LockedRoles.height > 0.01f) blocks.Add(layout.LockedRoles);
            return blocks;
        }

        /// <summary>
        /// [top, top+viewportHeight] penceresi hicbir blogu yarim kesmiyor mu?
        /// (Blok tamamen iceride veya tamamen disarida olmali.)
        /// </summary>
        public static bool IsCleanScrollWindow(SectionLayout layout, float top, float viewportHeight,
            float extraTailPadding)
        {
            if (viewportHeight <= 0f) return false;
            List<Rect> blocks = CollectLayoutBlocks(layout);
            float bottom = top + viewportHeight;
            float contentBottom = layout.ContentHeight + Mathf.Max(0f, extraTailPadding);
            if (top < -0.5f || bottom > contentBottom + 0.5f) return false;
            for (int i = 0; i < blocks.Count; i++)
            {
                Rect block = blocks[i];
                if (block.height <= 0.01f) continue;
                float overlap = Mathf.Min(bottom, block.yMax) - Mathf.Max(top, block.yMin);
                if (overlap > 0.5f && overlap < block.height - 0.5f) return false;
            }
            return true;
        }

        private static bool TryFindBottomStop(SectionLayout layout, float viewportHeight,
            out float stopTop, out float tailPadding)
        {
            stopTop = 0f;
            tailPadding = 0f;
            float actual = layout.ContentHeight;
            float minTop = Mathf.Max(0f, actual - viewportHeight);
            var candidates = new List<float>();
            candidates.Add(minTop);
            candidates.Add(actual);
            List<Rect> blocks = CollectLayoutBlocks(layout);
            for (int i = 0; i < blocks.Count; i++)
            {
                float y0 = Mathf.Clamp(blocks[i].yMin, minTop, actual);
                float y1 = Mathf.Clamp(blocks[i].yMax, minTop, actual);
                candidates.Add(y0);
                candidates.Add(y1);
            }
            candidates.Sort();
            for (int i = 0; i < candidates.Count; i++)
            {
                float y = candidates[i];
                if (y < minTop - 0.5f || y > actual + 0.5f) continue;
                if (i > 0 && Mathf.Abs(y - candidates[i - 1]) < 0.5f) continue;
                float extra = Mathf.Max(0f, y + viewportHeight - actual);
                if (IsCleanScrollWindow(layout, y, viewportHeight, extra))
                {
                    stopTop = y;
                    tailPadding = extra;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Ust durusu (offset 0) temiz olan ve alt durusu da ek boslukla temiz bir
        /// sinira oturtulabilen en buyuk viewport yuksekligi (maxHeight'a kadar).
        /// Tipik r10 (3 personel + 3 aday + 1 atama + 8 kilitli satir) icin 608 px.
        /// </summary>
        /// <summary>
        /// Varsayilan ilk gorunumun ust siniri: 3+ kadro satirinda en fazla
        /// <see cref="DefaultVisibleCandidateRows"/> aday karti tam gorunur,
        /// sonraki aday tamamen altinda kalir; 3. aday icin "Scroll for more"
        /// gorunur. Sinir yoksa float.MaxValue doner.
        /// </summary>
        public static float DefaultViewportCap(SectionLayout layout)
        {
            if (layout.RosterRows < 3 || layout.CandidateRows <= DefaultVisibleCandidateRows)
                return float.MaxValue;
            return layout.CandidateList.y + DefaultVisibleCandidateRows * CandidateRowHeight
                + (DefaultVisibleCandidateRows - 1) * RowSpacing + DefaultViewportBreath;
        }

        public static float ChooseViewportHeight(SectionLayout layout, float maxHeight = ViewportHeight)
        {
            float topHeight = Mathf.Min(maxHeight, Mathf.Max(1f, layout.ContentHeight));
            float minHeight = Mathf.Min(MinViewportHeight, topHeight);
            for (float height = topHeight; height >= minHeight; height -= 1f)
            {
                if (!IsCleanScrollWindow(layout, 0f, height, 0f)) continue;
                float stopTop;
                float tail;
                if (TryFindBottomStop(layout, height, out stopTop, out tail)) return height;
            }
            return topHeight;
        }

        /// <summary>Alt kaydirma durusunu satir sinirina oturtan ek alt bosluk.</summary>
        public static float ComputeTailPadding(SectionLayout layout, float viewportHeight)
        {
            float stopTop;
            float tail;
            return TryFindBottomStop(layout, viewportHeight, out stopTop, out tail) ? tail : 0f;
        }

        /// <summary>
        /// Kaydirmanin durabilecegi temiz offsetler: ust/section/satir sinirlari,
        /// 0 ve alt sinir. Her durusta hicbir satir/baslik yarim kesilmez.
        /// </summary>
        public static float[] BuildScrollStops(SectionLayout layout, float viewportHeight, float extraTailPadding)
        {
            float total = layout.ContentHeight + Mathf.Max(0f, extraTailPadding);
            float maxOffset = Mathf.Max(0f, total - viewportHeight);
            var raw = new List<float> { 0f, maxOffset };
            List<Rect> blocks = CollectLayoutBlocks(layout);
            for (int i = 0; i < blocks.Count; i++)
            {
                raw.Add(blocks[i].yMin);
                raw.Add(blocks[i].yMax);
                raw.Add(blocks[i].yMin - viewportHeight);
                raw.Add(blocks[i].yMax - viewportHeight);
            }
            var clean = new List<float>();
            for (int i = 0; i < raw.Count; i++)
            {
                float y = Mathf.Clamp(raw[i], 0f, maxOffset);
                if (!IsCleanScrollWindow(layout, y, viewportHeight, extraTailPadding)) continue;
                if (!clean.Contains(y)) clean.Add(y);
            }
            if (!clean.Contains(0f)) clean.Add(0f);
            if (!clean.Contains(maxOffset)) clean.Add(maxOffset);
            clean.Sort();
            var result = new List<float>();
            for (int i = 0; i < clean.Count; i++)
            {
                if (result.Count == 0 || Mathf.Abs(clean[i] - result[result.Count - 1]) > 0.5f)
                    result.Add(clean[i]);
            }
            return result.ToArray();
        }

        public static float NearestScrollStop(float offset, float[] stops)
        {
            if (stops == null || stops.Length == 0) return offset;
            float best = stops[0];
            float bestDistance = Mathf.Abs(offset - best);
            for (int i = 1; i < stops.Length; i++)
            {
                float distance = Mathf.Abs(offset - stops[i]);
                if (distance < bestDistance - 0.001f)
                {
                    best = stops[i];
                    bestDistance = distance;
                }
            }
            return best;
        }

        private void ApplyScrollOffset(float offset)
        {
            if (_scrollContent == null) return;
            Vector2 position = _scrollContent.anchoredPosition;
            position.y = Mathf.Clamp(offset, 0f, _maxScrollOffset);
            _scrollContent.anchoredPosition = position;
        }

        private void Update()
        {
            if (_feedbackMessage.Length > 0 && Time.unscaledTime >= _feedbackUntil)
            {
                _feedbackMessage = "";
                ApplyHintLine();
            }
            if (!_isOpen || _scrollRect == null || _scrollContent == null
                || _scrollStops == null || _scrollStops.Length == 0) return;
            float offset = Mathf.Clamp(_scrollContent.anchoredPosition.y, 0f, _maxScrollOffset);
            UpdateScrollHint(offset);
            if (_snapTarget >= 0f)
            {
                float step = Mathf.Max(1f, ScrollSnapSpeed * Time.unscaledDeltaTime);
                float next = Mathf.MoveTowards(offset, _snapTarget, step);
                ApplyScrollOffset(next);
                if (Mathf.Abs(next - _snapTarget) <= 0.5f)
                {
                    ApplyScrollOffset(_snapTarget);
                    _lastScrollOffset = _snapTarget;
                    _snapTarget = -1f;
                    _scrollSettleTimer = 0f;
                }
                return;
            }
            if (Mathf.Abs(offset - _lastScrollOffset) > 0.5f)
            {
                _lastScrollOffset = offset;
                _scrollSettleTimer = 0f;
                return;
            }
            _scrollSettleTimer += Time.unscaledDeltaTime;
            if (_scrollSettleTimer < ScrollSnapDelaySeconds) return;
            float target = NearestScrollStop(offset, _scrollStops);
            if (Mathf.Abs(target - offset) > 0.5f)
            {
                _snapTarget = target;
                _scrollRect.StopMovement();
            }
            else
            {
                _lastScrollOffset = offset;
            }
        }

        private static float SectionHeight(int rowCount, int rowHeight)
        {
            if (rowCount <= 0) return InfoRowHeight;
            return rowCount * rowHeight + (rowCount - 1) * RowSpacing;
        }

        private static void PlaceRect(Transform target, Rect rect)
        {
            if (target == null) return;
            var rt = target as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(rect.x, -(rect.y + rect.height));
            rt.offsetMax = new Vector2(-(LayoutWidth(rt) - (rect.x + rect.width)), -rect.y);
        }

        // Stretch edilen bolumun sag kenar boslugu: genislik parent genisliginden
        // gelir; offsetMax.x = -(parentWidth - right). Parent genisligi bilinmedigi
        // icin rect genisligi parentWidth - 2*ContentPaddingX varsayilir.
        private static float LayoutWidth(RectTransform rt)
        {
            Transform parent = rt != null ? rt.parent : null;
            if (parent == null) return DefaultContentWidth;
            var parentRect = parent as RectTransform;
            float w = parentRect != null ? parentRect.rect.width : DefaultContentWidth;
            return w > 0f ? w : DefaultContentWidth;
        }

        private static void PlaceFixedWidth(Transform target, Rect rect)
        {
            if (target == null) return;
            var rt = target as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.offsetMin = new Vector2(rect.x, -(rect.y + rect.height));
            rt.offsetMax = new Vector2(rect.x + rect.width, -rect.y);
        }

        /// <summary>
        /// Bölüm başlıklarını krem-altın şeride oturtur: başlık metni koyu
        /// mürekkeple şeridin üstünde, sayaç çipi şeridin sağ ucunda.
        /// </summary>
        private void EnsureHeadingRibbons()
        {
            _rosterRibbon = EnsureHeadingRibbon(_rosterHeading, "RosterHeadingRibbon", "RosterCountText",
                "STAFF", ref _rosterCountText, ref _rosterCountChip);
            _candidatesRibbon = EnsureHeadingRibbon(_candidatesHeading, "CandidatesHeadingRibbon",
                "CandidatesCountText", "(0)", ref _candidateCountText, ref _candidateCountChip);
        }

        private Image EnsureHeadingRibbon(Transform heading, string ribbonName, string countName,
            string defaultCount, ref TextMeshProUGUI countText, ref RectTransform countChip)
        {
            if (heading == null || heading.parent == null) return null;
            Transform parent = heading.parent;
            Transform existing = parent.Find(ribbonName);
            Image ribbon;
            if (existing == null)
            {
                var obj = new GameObject(ribbonName, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(parent, false);
                ribbon = obj.GetComponent<Image>();
                UiGameCards.ApplyPill(ribbon, HeadingRibbonColor);
                ribbon.raycastTarget = false;
                var outline = obj.AddComponent<Outline>();
                outline.effectColor = UiTheme.GoldBorder;
                outline.effectDistance = new Vector2(1.5f, -1.5f);
                obj.transform.SetSiblingIndex(heading.GetSiblingIndex());
            }
            else
            {
                ribbon = existing.GetComponent<Image>();
            }

            var label = heading.GetComponent<TextMeshProUGUI>();
            if (label != null)
            {
                label.text = (label.text ?? "").ToUpperInvariant();
                label.color = HeadingRibbonTextColor;
                label.fontStyle = FontStyles.Bold;
                label.fontSize = 22f;
                label.fontSizeMax = 22f;
                label.fontSizeMin = 18f;
                label.enableAutoSizing = true;
                label.characterSpacing = 2f;
                UiFontRegistry.ApplyBold(label);
            }

            Transform existingCount = parent.Find(countName);
            if (existingCount == null)
            {
                countChip = UiGameCards.Chip(parent, countName, null, defaultCount, ChipTone.Gold,
                    16f, HeadingCountChipHeight, HeadingCountChipWidth);
                countText = UiLookup.FindText(countChip, "Label");
            }
            else
            {
                countChip = existingCount as RectTransform;
                countText = existingCount.GetComponentInChildren<TextMeshProUGUI>(true);
            }
            if (countChip != null && countText != null)
            {
                // Sayac degisken uzunlukta ("(3)", "(12)"); cip kendi genisliginde
                // buyur, etiket cipin ortasindadir (cizim tasmaz).
                countText.alignment = TextAlignmentOptions.Center;
                float chipWidth = Mathf.Max(HeadingCountChipWidth, countChip.sizeDelta.x);
                countChip.sizeDelta = new Vector2(chipWidth, HeadingCountChipHeight);
                UiGameCards.Place(countText.rectTransform, 0f, 1f, chipWidth, HeadingCountChipHeight);
            }
            return ribbon;
        }

        private static void PlaceHeadingRibbon(Image ribbon, Rect heading, float width, RectTransform countChip)
        {
            if (ribbon == null) return;
            UiGameCards.Place(ribbon.rectTransform, heading.x - 8f, heading.y + 2f, width, HeadingRibbonHeight);
            if (countChip != null)
            {
                float chipWidth = Mathf.Max(HeadingCountChipWidth, countChip.sizeDelta.x);
                UiGameCards.Place(countChip, heading.x - 8f + width - chipWidth - 6f,
                    heading.y + 4f, chipWidth, HeadingCountChipHeight);
            }
        }

        private void RebuildRoster(GameState state, IContentCatalog catalog)
        {            if (_rosterRoot == null) return;
            UiLookup.ClearChildren(_rosterRoot);
            _rosterRowCount = 0;
            if (state.Staff == null || state.Staff.Count == 0)
            {
                CreateInfoRow(_rosterRoot, "No staff yet — hire from the candidates below.");
                return;
            }
            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState member = state.Staff[i];
                if (member == null) continue;
                CreateStaffRow(member, state, catalog);
                _rosterRowCount++;
            }
        }

        private void CreateStaffRow(StaffMemberState member, GameState state, IContentCatalog catalog)
        {
            string staffId = member.StaffId;
            bool onLeave = StaffManager.IsOnLeaveTonight(state, member);
            int bonusAmount = StaffManager.GetBonusAmount(member);
            int raiseTo = StaffManager.SuggestRaiseWage(catalog, member);

            var row = CreateRow(_rosterRoot, RosterRowHeight);
            var rowImage = row.GetComponent<Image>();
            UiRoundedStyle.ApplySurface(rowImage, RowBackgroundColor);

            var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(row.transform, false);
            var accentRect = accent.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0.5f);
            accentRect.anchorMax = new Vector2(0f, 0.5f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = new Vector2(4f, 0f);
            accentRect.sizeDelta = new Vector2(4f, RosterRowHeight - 26f);
            var accentImage = accent.GetComponent<Image>();
            UiGameCards.ApplyPill(accentImage, onLeave ? UiTheme.GoldBorder : UiTheme.Gold400);
            accentImage.raycastTarget = false;

            // Altın çerçeveli 64 px portre madalyonu + sağ-alt köşede rol rozeti.
            RectTransform portrait;
            RectTransform portraitRoot = UiGameCards.Medallion(row.transform, "Portrait", PortraitSizeRoster,
                PortraitBackgroundColor, UiGameCards.RimCream, out portrait);
            UiGameCards.Place(portraitRoot, CardPadX, PortraitTop, PortraitSizeRoster, PortraitSizeRoster);
            AddPortraitSprite(portrait, PortraitKey(member.StaffId, member.RoleKind), PortraitSizeRoster - 6f);
            UiGameCards.RoleBadge(portraitRoot, "RoleBadge", RoleBadgeSize, RoleIcon(member.RoleKind),
                UiTheme.Gold400, UiTheme.Ink900, 2f, 2f);
            ApplyRoleBadgeArt(portraitRoot, member.RoleKind);

            string roleName = RoleDisplayName(catalog, member.RoleKind);
            TextMeshProUGUI nameLabel = UiGameCards.Label(row.transform, "Name", member.DisplayName,
                CardTitleFontSize, RowTitleColor, true);
            UiGameCards.Place(nameLabel.rectTransform, CardTextLeft, CardNameTop, CardNameWidth, CardNameHeight);

            RectTransform roleChip = UiGameCards.Chip(row.transform, "RoleChip", RoleIcon(member.RoleKind),
                roleName, ChipTone.Navy, 16f, CardChipHeight, UiGameCards.MinRoleChip);
            UiGameCards.Place(roleChip, CardRoleChipX, CardNameTop, roleChip.sizeDelta.x, CardChipHeight);
            ApplyChipIconArt(roleChip, FindRoleSprite(member.RoleKind));

            // Gizli ozellik: acik ise ad + kisa aciklama, kapali ise ne zaman acilacagi yazar.
            bool traitRevealed = member.TraitRevealed;
            bool traitKnown = traitRevealed && member.HiddenTrait != StaffTrait.Unknown;
            string traitText = FormatTraitChipText(member.HiddenTrait, traitRevealed);
            RectTransform traitChip = UiGameCards.Chip(row.transform, "TraitChip",
                GameIcon.Sparkle, traitText, traitKnown ? ChipTone.Gold : ChipTone.Muted, 16f, CardChipHeight,
                UiGameCards.MinTraitChip);
            UiGameCards.Place(traitChip, CardTraitChipX, CardNameTop, traitChip.sizeDelta.x, CardChipHeight);
            ApplyChipIconArt(traitChip, traitRevealed ? FindTraitSprite(member.HiddenTrait) : null);

            // Sağ üst: masa/mekân ataması çipi; izin isteyen personelde kırmızı
            // "Wants leave" çipine dönüşür (aynı bilgi, ayrı satır açmadan).
            bool wantsLeave = member.LeaveRequested && !onLeave;
            string assignment = wantsLeave ? "Wants leave" : BuildAssignmentChip(member, state, catalog, onLeave);
            if (!string.IsNullOrEmpty(assignment))
            {
                GameIcon assignmentIcon = wantsLeave ? GameIcon.Exit
                    : (member.RoleKind == StaffRoleKind.Dealer ? GameIcon.Table : GameIcon.Building);
                float assignmentMin = wantsLeave || onLeave
                    ? UiGameCards.MinNightChip : UiGameCards.MinTableChip;
                RectTransform assignmentChip = UiGameCards.Chip(row.transform, "AssignmentChip",
                    assignmentIcon, assignment,
                    wantsLeave ? ChipTone.Red : (onLeave ? ChipTone.Muted : ChipTone.Cream), 16f, CardChipHeight,
                    assignmentMin);
                UiGameCards.PlaceRight(assignmentChip, CardPadX, CardNameTop,
                    assignmentChip.sizeDelta.x, CardChipHeight);
            }

            // Nitelikler metin dokumu degil gorsel cipler: yildiz/kalp + maas.
            RectTransform skillChip = UiGameCards.PipChip(row.transform, "SkillChip", "Skill",
                member.Skill, 5, GameIcon.Star, UiTheme.Gold400);
            UiGameCards.Place(skillChip, CardTextLeft, CardChipTop, skillChip.sizeDelta.x, CardChipHeight);
            float cursor = CardTextLeft + skillChip.sizeDelta.x + UiGameCards.ChipGap;
            RectTransform loyaltyChip = UiGameCards.PipChip(row.transform, "LoyaltyChip", "Loyalty",
                member.Loyalty, 5, GameIcon.Heart, UiTheme.Green500);
            UiGameCards.Place(loyaltyChip, cursor, CardChipTop, loyaltyChip.sizeDelta.x, CardChipHeight);
            cursor += loyaltyChip.sizeDelta.x + UiGameCards.ChipGap;
            RectTransform wageChip = UiGameCards.Chip(row.transform, "WageChip", GameIcon.Coin,
                HudTextFormatter.FormatCash(member.WagePerNight) + "/night", ChipTone.Cream, 16f, CardChipHeight,
                UiGameCards.MinWageChip);
            UiGameCards.Place(wageChip, cursor, CardChipTop, wageChip.sizeDelta.x, CardChipHeight);

            CreateMeterRow(row.transform, "MoraleBar", "Morale", member.Morale, 0f,
                MoraleFillColor(member.Morale), FindStatSprite(StatMorale));
            CreateMeterRow(row.transform, "FatigueBar", "Fatigue", member.Fatigue, CardFatigueX,
                FatigueFillColor(member.Fatigue), FindStatSprite(StatFatigue));

            // Eylemler: tek kompakt satir, hiyerarsik renkler (yesil/krem/kirmizi).
            float x = CardActionLeft;
            string leaveLabel = onLeave ? "Back" : "Leave";
            Button leaveButton = CreateCardButton(row.transform, "LeaveButton", leaveLabel, GameIcon.Exit,
                ChipTone.Cream, x, ActionButtonWidth(leaveLabel), delegate
                {
                    AudioManager.Click();
                    bool nowOnLeave = StaffManager.IsOnLeaveTonight(state, member);
                    StaffOk(EnsureStaffManager() != null && EnsureStaffManager().SetOnLeave(staffId, !nowOnLeave),
                        nowOnLeave ? "Back on duty tonight." : "On leave tonight (fatigue resets).");
                });
            x += leaveButton.GetComponent<RectTransform>().sizeDelta.x + CardActionGap;

            string bonusLabel = "Bonus " + HudTextFormatter.FormatCash(bonusAmount);
            Button bonusButton = CreateCardButton(row.transform, "BonusButton", bonusLabel, GameIcon.Gift,
                ChipTone.Cream, x, ActionButtonWidth(bonusLabel), delegate
                {
                    AudioManager.Click();
                    StaffOk(EnsureStaffManager() != null && EnsureStaffManager().GrantBonus(staffId, bonusAmount),
                        "Bonus paid.");
                });
            x += bonusButton.GetComponent<RectTransform>().sizeDelta.x + CardActionGap;

            string raiseLabel = raiseTo > 0 ? "Raise " + HudTextFormatter.FormatCash(raiseTo) : "Raise";
            Button raiseButton = CreateCardButton(row.transform, "RaiseButton", raiseLabel, GameIcon.ArrowUp,
                ChipTone.Cream, x, ActionButtonWidth(raiseLabel), delegate
                {
                    AudioManager.Click();
                    if (raiseTo <= 0) { Toast("Already at the top of this role's pay band."); return; }
                    StaffOk(EnsureStaffManager() != null && EnsureStaffManager().GiveRaise(staffId, raiseTo),
                        "Raise given.");
                }, raiseTo > 0);
            x += raiseButton.GetComponent<RectTransform>().sizeDelta.x + CardActionGap;

            if (member.RoleKind == StaffRoleKind.Dealer)
            {
                Button assignButton = CreateCardButton(row.transform, "AssignButton", AssignDealerButtonLabel, GameIcon.Table,
                    ChipTone.Cream, x, ActionButtonWidth(AssignDealerButtonLabel), delegate
                    {
                        AudioManager.Click();
                        StaffOk(EnsureStaffManager() != null && EnsureStaffManager().TryAssignDealerToFreeTable(staffId),
                            DealerAssignedToast);
                    });
                x += assignButton.GetComponent<RectTransform>().sizeDelta.x + CardActionGap;
            }
            else if (member.RoleKind == StaffRoleKind.Manager)
            {
                Button runButton = CreateCardButton(row.transform, "AssignButton", "Run", GameIcon.Building,
                    ChipTone.Cream, x, ActionButtonWidth("Run"), delegate
                    {
                        AudioManager.Click();
                        VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
                        if (venue == null) { Toast("No active venue to run."); return; }
                        StaffOk(EnsureStaffManager() != null && EnsureStaffManager().AssignManager(staffId, venue.InstanceId),
                            "Manager assigned to this venue.");
                    });
                x += runButton.GetComponent<RectTransform>().sizeDelta.x + CardActionGap;
            }

            CreateCardButton(row.transform, "FireButton", "Fire", GameIcon.Trash, ChipTone.Red, x,
                ActionButtonWidth("Fire"), delegate
                {
                    AudioManager.Click();
                    // HCI18-28: yanlislikla isten cikarmayi onle; once onay diyalogu.
                    if (_fireConfirmState.Request(staffId)) OpenFireConfirm(member);
                });
        }

        /// <summary>Morale/Fatigue: 10 segmentli renkli bar + sayi (+ P12 stat ikonu).</summary>
        private static void CreateMeterRow(Transform parent, string name, string label, int value, float x,
            Color fillColor, Sprite statIcon = null)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(CardTextLeft + x, -CardBarTop);
            float iconShift = statIcon != null ? StatIconSize + StatIconGap : 0f;
            rect.sizeDelta = new Vector2(MeterWidth + iconShift, CardBarHeight);

            float labelX = 0f;
            if (statIcon != null)
            {
                var iconObj = new GameObject("StatIcon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(root.transform, false);
                var iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0f, 1f);
                iconRect.anchorMax = new Vector2(0f, 1f);
                iconRect.pivot = new Vector2(0f, 1f);
                iconRect.anchoredPosition = new Vector2(0f, -(CardBarHeight - StatIconSize) * 0.5f);
                iconRect.sizeDelta = new Vector2(StatIconSize, StatIconSize);
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = statIcon;
                iconImage.color = Color.white;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                labelX = StatIconSize + StatIconGap;
            }

            float trackX = MeterLabelWidth + iconShift;
            float labelWidth = Mathf.Max(24f, trackX - labelX - 2f);
            TextMeshProUGUI labelText = UiGameCards.Label(root.transform, "Label", label, 16f, RowBodyColor);
            UiGameCards.Place(labelText.rectTransform, labelX, 1f, labelWidth, CardBarHeight);

            var track = new GameObject("Track", typeof(RectTransform));
            track.transform.SetParent(root.transform, false);
            var trackRect = track.GetComponent<RectTransform>();
            trackRect.anchorMin = new Vector2(0f, 1f);
            trackRect.anchorMax = new Vector2(0f, 1f);
            trackRect.pivot = new Vector2(0f, 1f);
            trackRect.anchoredPosition = new Vector2(trackX, -(CardBarHeight - BarSegmentHeight) * 0.5f);
            trackRect.sizeDelta = new Vector2(BarWidth, BarSegmentHeight);
            int filled = FilledSegmentCount(value);
            for (int s = 0; s < BarSegmentCount; s++)
            {
                var seg = new GameObject("Seg" + s, typeof(RectTransform), typeof(Image));
                seg.transform.SetParent(track.transform, false);
                var segRect = seg.GetComponent<RectTransform>();
                segRect.anchorMin = new Vector2(0f, 1f);
                segRect.anchorMax = new Vector2(0f, 1f);
                segRect.pivot = new Vector2(0f, 1f);
                segRect.anchoredPosition = new Vector2(s * (BarSegmentWidth + BarSegmentGap), 0f);
                segRect.sizeDelta = new Vector2(BarSegmentWidth, BarSegmentHeight);
                var img = seg.GetComponent<Image>();
                UiGameCards.ApplyPill(img, s < filled ? fillColor : BarTrackColor);
                img.raycastTarget = false;
            }

            TextMeshProUGUI valueText = UiGameCards.Label(root.transform, "Value", value.ToString(),
                BarLabelFontSize, RowTitleColor, true);
            UiGameCards.Place(valueText.rectTransform, trackX + BarWidth + 4f, 1f, MeterValueWidth,
                CardBarHeight);
        }

        private void RebuildCandidates(GameState state, IContentCatalog catalog)
        {
            if (_candidateRoot == null) return;
            UiLookup.ClearChildren(_candidateRoot);
            _candidateRowCount = 0;
            if (state.PendingCandidates == null || state.PendingCandidates.Count == 0)
            {
                CreateInfoRow(_candidateRoot, "No candidates yet — press " + RefreshCandidatesButtonLabel
                    + " (needs an active venue).");
                return;
            }
            for (int i = 0; i < state.PendingCandidates.Count; i++)
            {
                StaffCandidateState candidate = state.PendingCandidates[i];
                if (candidate == null) continue;
                CreateCandidateRow(candidate, state, catalog);
                _candidateRowCount++;
            }
        }

        private void CreateCandidateRow(StaffCandidateState candidate, GameState state, IContentCatalog catalog)
        {
            string candidateId = candidate.CandidateId;
            var row = CreateRow(_candidateRoot, CandidateRowHeight);
            var rowImage = row.GetComponent<Image>();
            UiRoundedStyle.ApplySurface(rowImage, RowBackgroundColor);

            var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(row.transform, false);
            var accentRect = accent.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0.5f);
            accentRect.anchorMax = new Vector2(0f, 0.5f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = new Vector2(4f, 0f);
            accentRect.sizeDelta = new Vector2(4f, CandidateRowHeight - 24f);
            var accentImage = accent.GetComponent<Image>();
            UiGameCards.ApplyPill(accentImage, UiGameCards.RimCream);
            accentImage.raycastTarget = false;

            RectTransform portrait;
            RectTransform portraitRoot = UiGameCards.Medallion(row.transform, "Portrait", PortraitSizeCandidate,
                PortraitBackgroundColor, UiGameCards.RimCream, out portrait);
            UiGameCards.Place(portraitRoot, CardPadX, 12f, PortraitSizeCandidate, PortraitSizeCandidate);
            AddPortraitSprite(portrait, PortraitKey(candidate.CandidateId, candidate.RoleKind),
                PortraitSizeCandidate - 6f);
            UiGameCards.RoleBadge(portraitRoot, "RoleBadge", RoleBadgeSize, RoleIcon(candidate.RoleKind),
                UiTheme.Gold400, UiTheme.Ink900, 2f, 2f);
            ApplyRoleBadgeArt(portraitRoot, candidate.RoleKind);

            string roleName = RoleDisplayName(catalog, candidate.RoleKind);
            TextMeshProUGUI nameLabel = UiGameCards.Label(row.transform, "Name", candidate.DisplayName,
                CardTitleFontSize, RowTitleColor, true);
            UiGameCards.Place(nameLabel.rectTransform, CardTextLeft, 5f, CardNameWidth, CardNameHeight);

            RectTransform roleChip = UiGameCards.Chip(row.transform, "RoleChip", RoleIcon(candidate.RoleKind),
                roleName, ChipTone.Navy, 16f, CardChipHeight, UiGameCards.MinRoleChip);
            UiGameCards.Place(roleChip, CardRoleChipX - 10f, 6f, roleChip.sizeDelta.x, CardChipHeight);
            ApplyChipIconArt(roleChip, FindRoleSprite(candidate.RoleKind));

            float cursor = CardTextLeft;
            RectTransform skillChip = UiGameCards.PipChip(row.transform, "SkillChip", "Skill",
                candidate.Skill, 5, GameIcon.Star, UiTheme.Gold400);
            UiGameCards.Place(skillChip, cursor, 34f, skillChip.sizeDelta.x, CardChipHeight);
            cursor += skillChip.sizeDelta.x + UiGameCards.ChipGap;
            RectTransform loyaltyChip = UiGameCards.PipChip(row.transform, "LoyaltyChip", "Loyalty",
                candidate.Loyalty, 5, GameIcon.Heart, UiTheme.Green500);
            UiGameCards.Place(loyaltyChip, cursor, 34f, loyaltyChip.sizeDelta.x, CardChipHeight);
            cursor += loyaltyChip.sizeDelta.x + UiGameCards.ChipGap;
            RectTransform wageChip = UiGameCards.Chip(row.transform, "WageChip", GameIcon.Coin,
                HudTextFormatter.FormatCash(candidate.WagePerNight) + "/night", ChipTone.Cream, 16f, CardChipHeight,
                UiGameCards.MinWageChip);
            UiGameCards.Place(wageChip, cursor, 34f, wageChip.sizeDelta.x, CardChipHeight);
            cursor += wageChip.sizeDelta.x + UiGameCards.ChipGap;
            RectTransform nightChip = UiGameCards.Chip(row.transform, "NightChip", GameIcon.Moon,
                "Night " + candidate.GeneratedNight, ChipTone.Navy, 16f, CardChipHeight,
                UiGameCards.MinNightChip);
            UiGameCards.Place(nightChip, cursor, 34f, nightChip.sizeDelta.x, CardChipHeight);

            RectTransform traitChip = UiGameCards.Chip(row.transform, "TraitChip", GameIcon.Sparkle,
                HiddenTraitLabel, ChipTone.Muted, 16f, CardChipHeight, UiGameCards.MinTraitChip);
            UiGameCards.Place(traitChip, CardTextLeft, 62f, traitChip.sizeDelta.x, CardChipHeight);

            Button hireButton = CreateCardButton(row.transform, "HireButton", "Hire", GameIcon.Check,
                ChipTone.Green, 0f, CandidateHireWidth, delegate
                {
                    AudioManager.Click();
                    VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
                    string venueId = venue != null ? venue.InstanceId : "";
                    StaffOk(EnsureStaffManager() != null && EnsureStaffManager().HireCandidate(candidateId, venueId, ""),
                        "Hired.");
                });
            var hireRect = hireButton.GetComponent<RectTransform>();
            hireRect.anchorMin = new Vector2(1f, 0.5f);
            hireRect.anchorMax = new Vector2(1f, 0.5f);
            hireRect.pivot = new Vector2(1f, 0.5f);
            hireRect.anchoredPosition = new Vector2(-CardPadX, 0f);
            hireRect.sizeDelta = new Vector2(CandidateHireWidth, CandidateHireHeight);
        }

        private void RebuildAssignments(GameState state, IContentCatalog catalog)
        {
            if (_assignmentRoot == null) return;
            UiLookup.ClearChildren(_assignmentRoot);
            _assignmentRowCount = 0;

            // Krupiye -> masa: her krupiye gerektiren masa icin siradaki bos krupiye.
            if (state.Venues != null)
            {
                for (int v = 0; v < state.Venues.Count; v++)
                {
                    VenueInstanceState venue = state.Venues[v];
                    if (venue == null || venue.Rooms == null) continue;
                    for (int r = 0; r < venue.Rooms.Count; r++)
                    {
                        RoomInstanceState room = venue.Rooms[r];
                        if (room == null || room.Placements == null) continue;
                        for (int p = 0; p < room.Placements.Count; p++)
                        {
                            ItemPlacementState placement = room.Placements[p];
                            if (placement == null || placement.IsBroken) continue;
                            if (!VenueSnapshotCalculator.PlacementRequiresDealer(placement, catalog)) continue;
                            string placementId = placement.PlacementId;
                            StaffMemberState dealer = StaffManager.GetAssignedDealer(state, placementId);
                            string primary = TableDisplayName(placement, catalog);
                            string secondary = "Dealer: " + (dealer != null ? dealer.DisplayName : "none");
                            CreateAssignmentRow(_assignmentRoot, primary, secondary, GameIcon.Table, delegate
                            {
                                AudioManager.Click();
                                // INT-MODALS / V48: Assign atama kartını (personel seçici) açar.
                                OpenAssignmentCard(StaffRoleKind.Dealer, placementId, primary);
                            });
                            _assignmentRowCount++;
                        }
                    }
                }
            }

            // Mudur -> mekan: pasif (elde tutulan) ve aktif mekanlara mudur dondurme.
            if (state.Venues != null)
            {
                for (int v = 0; v < state.Venues.Count; v++)
                {
                    VenueInstanceState venue = state.Venues[v];
                    if (venue == null || venue.Status == VenueStatus.Sold) continue;
                    string venueId = venue.InstanceId;
                    StaffMemberState manager = FindManagerOf(state, venue);
                    string kind = venue.Status == VenueStatus.Passive ? "passive" : "active";
                    string primary = VenueDisplayName(venue) + " (" + kind + ")";
                    string secondary = "Manager: " + (manager != null ? manager.DisplayName : "none");
                    CreateAssignmentRow(_assignmentRoot, primary, secondary, GameIcon.Building, delegate
                    {
                        AudioManager.Click();
                        // INT-MODALS / V48: Assign atama kartını (personel seçici) açar.
                        OpenAssignmentCard(StaffRoleKind.Manager, venueId, primary);
                    });
                    _assignmentRowCount++;
                }
            }

            if (_assignmentRowCount == 0)
            {
                CreateInfoRow(_assignmentRoot, "No tables or venues to assign yet.");
            }
        }

        private static StaffMemberState FindManagerOf(GameState state, VenueInstanceState venue)
        {
            if (state == null || venue == null) return null;
            StaffMemberState byMirror = StaffManager.FindStaff(state, venue.ManagerStaffId);
            if (byMirror != null) return byMirror;
            if (state.Staff != null)
            {
                for (int i = 0; i < state.Staff.Count; i++)
                {
                    StaffMemberState s = state.Staff[i];
                    if (s != null && s.RoleKind == StaffRoleKind.Manager
                        && s.AssignedVenueInstanceId == venue.InstanceId)
                    {
                        return s;
                    }
                }
            }
            return null;
        }

        private void OnRefreshCandidatesClicked()
        {
            AudioManager.Click();
            EnsureStaff();
            if (_staffManager == null || _session == null) return;
            if (_nightController == null)
            {
                _nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            }
            if (_nightController == null)
            {
                Toast("Night controller unavailable — candidates cannot be drawn right now.");
                return;
            }
            int count = 3;
            IContentCatalog catalog = _session.Catalog;
            if (catalog != null && catalog.Balance != null && catalog.Balance.CandidateCountDefault > 0)
            {
                count = catalog.Balance.CandidateCountDefault;
            }
            var generated = _staffManager.RefreshCandidates(_nightController.CreateNightRng(), count);
            if (generated == null || generated.Count == 0)
            {
                Toast("No candidates available right now (need an active venue, not street nights).");
            }
            if (_session != null) _session.RaiseStateChanged();
        }

        // ---- Satir insasi ----

        private static GameObject CreateRow(Transform parent, int height)
        {
            var row = new GameObject("Row", typeof(RectTransform), typeof(Image));
            row.transform.SetParent(parent, false);
            var rect = row.GetComponent<RectTransform>();
            // Ust-gerdirme: VerticalLayoutGroup satiri parent'in ustunden asagi dizer.
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, height);
            UiRoundedStyle.ApplySurface(row.GetComponent<Image>(), RowBackgroundColor);
            var layout = row.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.minHeight = height;
            layout.flexibleHeight = 0f;
            layout.flexibleWidth = 1f;
            return row;
        }

        private void CreateInfoRow(Transform parent, string text)
        {
            var row = CreateRow(parent, (int)InfoRowHeight);
            TextMeshProUGUI label = CreateText(row.transform, text, 20f, 16f);
            label.alignment = TextAlignmentOptions.Left;
            label.fontStyle = FontStyles.Normal;
        }

        /// <summary>
        /// Atama satiri: lacivert zeminde yumusak kart — solda altin ikon
        /// madalyonu, ortada "Hi-Lo Table · Dealer: X" (birincil acik, ikincil
        /// soluk), sagda krem "Assign" kapsulu. Satirin tamami tiklanir.
        /// </summary>
        private static Button CreateAssignmentRow(Transform parent, string primary, string secondary,
            GameIcon icon, UnityAction onClick)
        {
            const float height = AssignmentRowHeight;
            var row = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(Button));
            row.transform.SetParent(parent, false);
            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, height);
            var layout = row.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.minHeight = height;
            layout.flexibleHeight = 0f;
            layout.flexibleWidth = 1f;

            Color surface = UiGameCards.CardSurface;
            var image = row.GetComponent<Image>();
            UiGameCards.ApplyPill(image, surface);
            var button = row.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.05f, 1.05f, 1.05f, 1f),
                pressedColor = new Color(0.90f, 0.88f, 0.84f, 1f),
                selectedColor = Color.white,
                disabledColor = UiRoundedStyle.DisabledButtonTint,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            if (onClick != null) button.onClick.AddListener(onClick);
            Image frame = UiGameCards.Frame(row.transform, "HoverFrame", Color.clear, 1.5f);
            UiGameCards.AddHover(row, image, surface, UiGameCards.CardSurfaceHover, rect, frame, UiTheme.Gold400);

            RectTransform glyph;
            RectTransform medallion = UiGameCards.Medallion(row.transform, "Icon", AssignmentIconSize,
                UiTheme.Gold400, UiGameCards.RimCream, out glyph, icon, UiTheme.Ink900);
            UiGameCards.Place(medallion, AssignmentIconX, (height - AssignmentIconSize) * 0.5f,
                AssignmentIconSize, AssignmentIconSize);

            Color muted = UiTheme.Light400;
            string hex = UiTheme.ToHex(muted);
            TextMeshProUGUI label = UiGameCards.Label(row.transform, "Label",
                primary + "  <color=" + hex + ">·  " + secondary + "</color>",
                AssignmentFontSize, UiTheme.Light100, false);
            label.richText = true;
            UiGameCards.Place(label.rectTransform, AssignmentTextLeft, 2f,
                Mathf.Max(120f, CardRightEdge - AssignmentTextLeft - AssignmentPillWidth
                    - AssignmentPillRight - 16f), height - 4f);

            RectTransform pill = UiGameCards.Chip(row.transform, "AssignPill", null, "Assign", ChipTone.Cream,
                16f, AssignmentPillHeight, AssignmentPillWidth);
            UiGameCards.PlaceRight(pill, AssignmentPillRight, (height - AssignmentPillHeight) * 0.5f,
                AssignmentPillWidth, AssignmentPillHeight);
            return button;
        }

        private static void FixListRowRect(Button button, float height)
        {
            if (button == null) return;
            var rect = button.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, height);
        }

        private static TextMeshProUGUI CreateText(Transform parent, string text, float size, float minSize)
        {
            var obj = new GameObject("Label", typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(16f, 4f);
            rect.offsetMax = new Vector2(-16f, -4f);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.fontSize = size;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = minSize;
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = RowTitleColor;
            tmp.raycastTarget = false;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        /// <summary>Portre sprite'ını madalyon içine kırpıp yerleştirir (staff_* havuzu).</summary>
        private void AddPortraitSprite(Transform medallionContent, string spriteKey, float boxSize)
        {
            Sprite sprite = FindStaffSprite(spriteKey);
            if (sprite == null) return;
            const float canvasW = 768f;
            const float canvasH = 1024f;
            const float cropCx = 384f;
            const float cropCy = 420f;
            const float cropSide = 560f;
            float width = boxSize * canvasW / cropSide;
            float height = boxSize * canvasH / cropSide;
            float xLocal = (cropCx / canvasW - 0.5f) * width;
            float yLocal = (0.5f - cropCy / canvasH) * height;

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(medallionContent, false);
            var iconRect = icon.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(width, height);
            iconRect.anchoredPosition = new Vector2(-xLocal, -yLocal);
            var iconImage = icon.GetComponent<Image>();
            iconImage.sprite = sprite;
            iconImage.preserveAspect = false;
            iconImage.color = Color.white;
            iconImage.raycastTarget = false;
        }

        /// <summary>
        /// Kart eylem düğmesi: ikon + etiket, 44 px yüksek kapsül. Krem ikincil,
        /// yeşil olumlu, kırmızı tehlike. Tümü hover'da hafif büyür.
        /// </summary>
        private static Button CreateCardButton(Transform parent, string name, string labelText, GameIcon icon,
            ChipTone tone, float x, float width, UnityAction onClick, bool interactable = true)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -CardActionTop);
            rect.sizeDelta = new Vector2(Mathf.Max(64f, width), CardActionHeight);

            Color background = tone == ChipTone.Green ? HireButtonColor
                : tone == ChipTone.Red ? FireButtonColor : ActionButtonColor;
            Color foreground = tone == ChipTone.Green ? HireButtonTextColor
                : tone == ChipTone.Red ? FireButtonTextColor : ActionButtonTextColor;

            var image = obj.GetComponent<Image>();
            UiGameCards.ApplyPill(image, background);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.05f, 1.02f, 1f),
                pressedColor = new Color(0.88f, 0.86f, 0.82f, 1f),
                selectedColor = Color.white,
                disabledColor = UiRoundedStyle.DisabledButtonTint,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            button.interactable = interactable;
            if (onClick != null) button.onClick.AddListener(onClick);
            UiGameCards.AddShadow(image);

            UiGameCards.IconImage(obj.transform, "Icon", icon, CardActionIconSize, foreground, 10f,
                (CardActionHeight - CardActionIconSize) * 0.5f);
            TextMeshProUGUI tmp = UiGameCards.Label(obj.transform, "Label", labelText, CardActionFontSize,
                interactable ? foreground : UiTheme.InkDisabled, true);
            UiGameCards.Place(tmp.rectTransform, 30f, 2f, Mathf.Max(20f, width - 36f), CardActionHeight - 4f);
            if (obj.GetComponent<UiButtonHover>() == null) obj.AddComponent<UiButtonHover>();
            return button;
        }

        // ---- Yardimcilar ----

        // Bolum yuksekligi hesabiyla ayni satir araligi (8 px) kullanilsin.
        private static void ConfigureListSpacing(Transform root)
        {
            if (root == null) return;
            VerticalLayoutGroup layout = root.GetComponent<VerticalLayoutGroup>();
            if (layout == null) return;
            layout.spacing = RowSpacing;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
        }

        /// <summary>
        /// Portre cekirdegi: aday kimligiyle ayni tohum kullanilir; ise alimda
        /// "staff_" one eki dusulur, boylece ayni kisi once/sonra ayni varyanti alir.
        /// </summary>
        public static string NormalizePortraitSeed(string staffOrCandidateId)
        {
            if (string.IsNullOrEmpty(staffOrCandidateId)) return "";
            const string prefix = "staff_";
            return staffOrCandidateId.StartsWith(prefix)
                ? staffOrCandidateId.Substring(prefix.Length)
                : staffOrCandidateId;
        }

        public static string PortraitKey(string staffOrCandidateId, StaffRoleKind roleKind)
        {
            return VenueCrowdPlanner.PickStaffSpriteKey(NormalizePortraitSeed(staffOrCandidateId), roleKind);
        }

        private Sprite FindStaffSprite(string spriteKey)
        {
            if (staffSprites == null || string.IsNullOrEmpty(spriteKey)) return null;
            for (int i = 0; i < staffSprites.Length; i++)
            {
                Sprite sprite = staffSprites[i];
                if (sprite != null && string.Equals(sprite.name, spriteKey, System.StringComparison.OrdinalIgnoreCase))
                    return sprite;
            }
            return null;
        }

        // ---- INT-MODALS: P12 personel sanatı (rol/trait/stat ikonları + atama kartı) ----

        private static Sprite ArraySprite(Sprite[] sprites, int index)
        {
            if (sprites == null || index < 0 || index >= sprites.Length) return null;
            return sprites[index];
        }

        private Sprite FindRoleSprite(StaffRoleKind kind)
        {
            return ArraySprite(roleIconSprites, (int)kind);
        }

        private Sprite FindTraitSprite(StaffTrait trait)
        {
            if (trait == StaffTrait.Unknown) return null;
            return ArraySprite(traitIconSprites, (int)trait - 1);
        }

        private Sprite FindStatSprite(int index)
        {
            return ArraySprite(statIconSprites, index);
        }

        /// <summary>Portre alt-sağ rol rozetini P12 rol ikonuyla değiştirir (yoksa glif kalır).</summary>
        private void ApplyRoleBadgeArt(RectTransform portraitRoot, StaffRoleKind kind)
        {
            if (portraitRoot == null) return;
            Sprite sprite = FindRoleSprite(kind);
            if (sprite == null) return;
            Transform badge = portraitRoot.Find("RoleBadge");
            if (badge == null) return;
            Image badgeImage = badge.GetComponent<Image>();
            if (badgeImage != null) badgeImage.color = UiTheme.Cream100;
            Transform glyph = badge.Find("Glyph");
            if (glyph == null) return;
            var glyphImage = glyph.GetComponent<Image>();
            if (glyphImage == null) return;
            glyphImage.sprite = sprite;
            glyphImage.color = Color.white;
            glyphImage.preserveAspect = true;
            var rect = glyph.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.offsetMin = new Vector2(1.5f, 1.5f);
                rect.offsetMax = new Vector2(-1.5f, -1.5f);
            }
        }

        /// <summary>Çip içindeki glif ikonunu sanat sprite'ıyla değiştirir (yoksa glif kalır).</summary>
        private static void ApplyChipIconArt(RectTransform chipRect, Sprite sprite)
        {
            if (chipRect == null || sprite == null) return;
            Transform icon = chipRect.Find("Icon");
            if (icon == null) return;
            var image = icon.GetComponent<Image>();
            if (image == null) return;
            image.sprite = sprite;
            image.color = Color.white;
            image.preserveAspect = true;
            var rect = icon.GetComponent<RectTransform>();
            if (rect != null)
            {
                // 14 px glif yuvasını ortada 16 px sanat ikonuna genişlet.
                rect.sizeDelta = new Vector2(16f, 16f);
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x - 1f, rect.anchoredPosition.y + 1f);
            }
        }

        private void CloseAssignmentCard()
        {
            if (_assignmentCardRoot != null)
            {
                Destroy(_assignmentCardRoot.gameObject);
                _assignmentCardRoot = null;
            }
        }

        private void CloseFireConfirm()
        {
            _fireConfirmState.Cancel();
            if (_fireConfirmRoot != null)
            {
                Destroy(_fireConfirmRoot.gameObject);
                _fireConfirmRoot = null;
            }
        }

        /// <summary>
        /// HCI18-28: Fire için onay diyaloğu. Onaylanmadan personel işten çıkarılmaz;
        /// Cancel / kapatma hiçbir şeyi değiştirmez, Fire mevcut davranışı çağırır.
        /// </summary>
        private void OpenFireConfirm(StaffMemberState member)
        {
            if (member == null)
            {
                _fireConfirmState.Cancel();
                return;
            }
            CloseAssignmentCard();
            if (_fireConfirmRoot != null)
            {
                Destroy(_fireConfirmRoot.gameObject);
                _fireConfirmRoot = null;
            }
            Transform parent = _panelObject != null ? _panelObject.transform : transform;
            var root = new GameObject("FireConfirmRoot", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            var scrim = root.GetComponent<Image>();
            scrim.color = new Color(UiTheme.Navy900.r, UiTheme.Navy900.g, UiTheme.Navy900.b, 0.72f);
            scrim.raycastTarget = true;
            _fireConfirmRoot = rootRect;

            var card = new GameObject("FireConfirmCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(root.transform, false);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.anchoredPosition = Vector2.zero;
            cardRect.sizeDelta = new Vector2(620f, 300f);
            var bg = card.GetComponent<Image>();
            bg.sprite = null;
            bg.color = UiTheme.Hex("162232");
            bg.raycastTarget = false;
            var outline = card.AddComponent<Outline>();
            outline.effectColor = UiTheme.GoldBorder;
            outline.effectDistance = new Vector2(2f, -2f);

            TextMeshProUGUI title = UiGameCards.Label(card.transform, "FireConfirmTitle", FireConfirmTitleText,
                26f, UiTheme.Gold400, true, TextAlignmentOptions.Center, 16f);
            UiGameCards.Place(title.rectTransform, 24f, 26f, 572f, 40f);
            TextMeshProUGUI body = UiGameCards.Label(card.transform, "FireConfirmBody",
                BuildFireConfirmMessage(member.DisplayName), 20f, UiTheme.Light100, false,
                TextAlignmentOptions.Center, 14f);
            UiGameCards.Place(body.rectTransform, 34f, 86f, 552f, 110f);

            string staffId = member.StaffId;
            CreateAssignmentCardButton(card.transform, "FireConfirmCancelButton", FireConfirmCancelLabel,
                96f, 224f, 200f, 48f, UiTheme.Cream100, UiTheme.Ink900, true, delegate
                {
                    AudioManager.Click();
                    CloseFireConfirm();
                });
            CreateAssignmentCardButton(card.transform, "FireConfirmButton", FireConfirmConfirmLabel,
                324f, 224f, 200f, 48f, UiTheme.Red600, UiTheme.Cream100, true, delegate
                {
                    AudioManager.Click();
                    string confirmed = _fireConfirmState.Confirm();
                    CloseFireConfirm();
                    if (string.IsNullOrEmpty(confirmed)) return;
                    StaffOk(EnsureStaffManager() != null && EnsureStaffManager().FireStaff(confirmed), FiredToast);
                });
        }

        /// <summary>
        /// V48 / WP-17: atama satırına tıklanınca P12-19 atama kartı (düz doku, 16:10)
        /// açılır; uygun personel stat/trait ikonlarıyla listelenir, Assign/Current/Cancel.
        /// </summary>
        private void OpenAssignmentCard(StaffRoleKind roleKind, string targetId, string primaryLabel)
        {
            GameState state = _session != null ? _session.State : null;
            if (state == null) return;
            IContentCatalog catalog = _staffManager != null && _staffManager.Catalog != null
                ? _staffManager.Catalog
                : (_session != null ? _session.Catalog : null);
            CloseAssignmentCard();
            Transform parent = _panelObject != null ? _panelObject.transform : transform;
            var root = new GameObject("AssignmentCard", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(0.5f, 0.5f);
            rootRect.anchorMax = new Vector2(0.5f, 0.5f);
            rootRect.pivot = new Vector2(0.5f, 0.5f);
            rootRect.anchoredPosition = Vector2.zero;
            rootRect.sizeDelta = new Vector2(AssignmentCardWidth, AssignmentCardHeight);
            var bg = root.GetComponent<Image>();
            if (assignmentCardSprite != null)
            {
                bg.sprite = assignmentCardSprite;
                bg.type = Image.Type.Simple;
                bg.preserveAspect = false;
                bg.color = Color.white;
            }
            else
            {
                bg.sprite = null;
                bg.color = UiTheme.Cream100;
                var outline = root.AddComponent<Outline>();
                outline.effectColor = UiTheme.GoldBorder;
                outline.effectDistance = new Vector2(2f, -2f);
            }
            _assignmentCardRoot = rootRect;

            string roleName = RoleDisplayName(catalog, roleKind);
            // P12-19 doku bölgeleri (16:10 768x480): pirinç plaket sol üstte,
            // bordo başlık bandı sağda, krem içerik alanı y~172..451.
            TextMeshProUGUI title = UiGameCards.Label(root.transform, "Title",
                "ASSIGN " + (roleName ?? "").ToUpperInvariant(), 16f, UiTheme.Ink900, true,
                TextAlignmentOptions.Center, 11f);
            UiGameCards.Place(title.rectTransform, 66f, 73f, 194f, 36f);
            TextMeshProUGUI target = UiGameCards.Label(root.transform, "Target", primaryLabel ?? "", 18f,
                UiTheme.Light100, true, TextAlignmentOptions.Left, 13f);
            UiGameCards.Place(target.rectTransform, 294f, 70f, 430f, 38f);

            StaffMemberState current = null;
            if (roleKind == StaffRoleKind.Dealer)
            {
                current = StaffManager.GetAssignedDealer(state, targetId);
            }
            else if (roleKind == StaffRoleKind.Manager)
            {
                VenueInstanceState venue = StaffManager.FindVenue(state, targetId);
                current = FindManagerOf(state, venue);
            }
            string currentId = current != null ? current.StaffId : "";
            TextMeshProUGUI currentLabel = UiGameCards.Label(root.transform, "Current",
                "Current: " + (current != null ? current.DisplayName : "none"), 14f, UiTheme.PaperInk, true,
                TextAlignmentOptions.Left, 12f);
            UiGameCards.Place(currentLabel.rectTransform, 68f, 172f, 608f, 20f);
            for (int h = 0; h < AssignmentStatHeaders.Length; h++)
            {
                TextMeshProUGUI header = UiGameCards.Label(root.transform, "StatHeader" + h,
                    AssignmentStatHeaders[h], AssignmentStatHeaderFontSize, UiTheme.Ink600, true,
                    TextAlignmentOptions.Left, 11f);
                UiGameCards.Place(header.rectTransform, AssignmentStatColumnX[h], AssignmentStatHeaderTop,
                    54f, AssignmentStatHeaderHeight);
            }

            var eligible = new List<StaffMemberState>();
            if (state.Staff != null)
            {
                for (int i = 0; i < state.Staff.Count; i++)
                {
                    StaffMemberState member = state.Staff[i];
                    if (member != null && member.RoleKind == roleKind) eligible.Add(member);
                }
            }
            if (eligible.Count == 0)
            {
                TextMeshProUGUI empty = UiGameCards.Label(root.transform, "Empty",
                    "No " + (roleName ?? "staff").ToLowerInvariant() + " on staff - hire from Candidates.",
                    16f, UiTheme.PaperInk, false, TextAlignmentOptions.Left, 13f);
                UiGameCards.Place(empty.rectTransform, 68f, 216f, 608f, 32f);
            }
            else
            {
                int shown = Mathf.Min(eligible.Count, AssignmentCardMaxRows);
                for (int i = 0; i < shown; i++)
                {
                    BuildAssignmentCardRow(root.transform, eligible[i], roleKind, targetId, currentId, state,
                        catalog, AssignmentCardRowsTop + i * (AssignmentCardRowHeight + AssignmentCardRowSpacing));
                }
            }
            CreateAssignmentCardButton(root.transform, "CancelButton", "Cancel", 600f, 412f, 104f, 32f,
                UiTheme.Navy800, UiTheme.Light100, true, delegate
                {
                    AudioManager.Click();
                    CloseAssignmentCard();
                });
        }

        private void BuildAssignmentCardRow(Transform card, StaffMemberState member, StaffRoleKind roleKind,
            string targetId, string currentId, GameState state, IContentCatalog catalog, float top)
        {
            var rowObj = new GameObject("Row_" + member.StaffId, typeof(RectTransform), typeof(Image));
            rowObj.transform.SetParent(card, false);
            var rowRect = rowObj.GetComponent<RectTransform>();
            UiGameCards.Place(rowRect, AssignmentCardContentLeft, top, AssignmentCardContentWidth,
                AssignmentCardRowHeight);
            var rowImage = rowObj.GetComponent<Image>();
            UiGameCards.ApplyPill(rowImage, new Color(0.12f, 0.16f, 0.22f, 0.08f));
            rowImage.raycastTarget = false;

            var roleObj = new GameObject("RoleIcon", typeof(RectTransform), typeof(Image));
            roleObj.transform.SetParent(rowRect, false);
            var roleRect = roleObj.GetComponent<RectTransform>();
            UiGameCards.Place(roleRect, 10f, 7f, 24f, 24f);
            var roleImage = roleObj.GetComponent<Image>();
            Sprite roleSprite = FindRoleSprite(member.RoleKind);
            roleImage.sprite = roleSprite;
            roleImage.enabled = roleSprite != null;
            roleImage.preserveAspect = true;
            roleImage.raycastTarget = false;

            TextMeshProUGUI nameLabel = UiGameCards.Label(rowRect, "Name", member.DisplayName, 16f,
                UiTheme.PaperInk, true, TextAlignmentOptions.Left, 12f);
            UiGameCards.Place(nameLabel.rectTransform, 40f, 5f, 128f, 28f);

            bool revealed = member.TraitRevealed && member.HiddenTrait != StaffTrait.Unknown;
            if (revealed)
            {
                Sprite traitSprite = FindTraitSprite(member.HiddenTrait);
                if (traitSprite != null)
                {
                    var traitIconObj = new GameObject("TraitIcon", typeof(RectTransform), typeof(Image));
                    traitIconObj.transform.SetParent(rowRect, false);
                    var traitIconRect = traitIconObj.GetComponent<RectTransform>();
                    UiGameCards.Place(traitIconRect, 174f, 11f, 16f, 16f);
                    var traitIconImage = traitIconObj.GetComponent<Image>();
                    traitIconImage.sprite = traitSprite;
                    traitIconImage.preserveAspect = true;
                    traitIconImage.raycastTarget = false;
                }
                TextMeshProUGUI traitLabel = UiGameCards.Label(rowRect, "Trait",
                    StaffManager.GetTraitDisplayName(member.HiddenTrait, true), 13f, UiTheme.Ink600, false,
                    TextAlignmentOptions.Left, 11f);
                UiGameCards.Place(traitLabel.rectTransform, 194f, 8f, 82f, 22f);
            }

            AddAssignmentStat(rowRect, "Skill", StatSkill, member.Skill, AssignmentStatColumnX[0]);
            AddAssignmentStat(rowRect, "Loyalty", StatLoyalty, member.Loyalty, AssignmentStatColumnX[1]);
            AddAssignmentStat(rowRect, "Morale", StatMorale, member.Morale, AssignmentStatColumnX[2]);
            AddAssignmentStat(rowRect, "Fatigue", StatFatigue, member.Fatigue, AssignmentStatColumnX[3]);

            bool isCurrent = !string.IsNullOrEmpty(currentId)
                && string.Equals(currentId, member.StaffId, System.StringComparison.Ordinal);
            string staffId = member.StaffId;
            CreateAssignmentCardButton(rowRect, "AssignButton", isCurrent ? "Current" : "Assign", 548f, 4f,
                84f, 30f, isCurrent ? UiTheme.Gold400 : UiTheme.Green500, UiTheme.Ink900, !isCurrent,
                delegate
                {
                    AudioManager.Click();
                    AssignStaffFromCard(roleKind, staffId, targetId);
                });
        }

        private void AddAssignmentStat(Transform row, string name, int statIndex, int value, float x)
        {
            Sprite sprite = FindStatSprite(statIndex);
            if (sprite != null)
            {
                var iconObj = new GameObject(name + "Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(row, false);
                var iconRect = iconObj.GetComponent<RectTransform>();
                UiGameCards.Place(iconRect, x, 11f, 16f, 16f);
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = sprite;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
            }
            TextMeshProUGUI valueLabel = UiGameCards.Label(row, name + "Value", value.ToString(), 15f,
                UiTheme.PaperInk, true, TextAlignmentOptions.Left, 11f);
            UiGameCards.Place(valueLabel.rectTransform, x + (sprite != null ? 19f : 0f), 7f, 32f, 24f);
        }

        private static void CreateAssignmentCardButton(Transform parent, string name, string label, float x,
            float top, float width, float height, Color surface, Color textColor, bool interactable,
            UnityAction onClick)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            UiGameCards.Place(rect, x, top, width, height);
            var image = obj.GetComponent<Image>();
            UiGameCards.ApplyPill(image, surface);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f),
                pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.80f, 0.80f, 0.82f, 1f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            button.interactable = interactable;
            if (onClick != null) button.onClick.AddListener(onClick);
            TextMeshProUGUI tmp = UiGameCards.Label(obj.transform, "Label", label, 15f, textColor, true,
                TextAlignmentOptions.Center, 11f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = 15f;
            tmp.fontSizeMin = 11f;
            UiGameCards.Stretch(tmp.rectTransform);
            UiGameCards.AddShadow(image);
        }

        private void AssignStaffFromCard(StaffRoleKind roleKind, string staffId, string targetId)
        {
            GameState state = _session != null ? _session.State : null;
            StaffManager manager = EnsureStaffManager();
            bool ok;
            if (roleKind == StaffRoleKind.Dealer)
            {
                ok = manager != null
                    ? manager.AssignDealer(staffId, targetId)
                    : StaffManager.AssignDealer(state, staffId, targetId);
            }
            else
            {
                ok = manager != null
                    ? manager.AssignManager(staffId, targetId)
                    : StaffManager.AssignManager(state, staffId, targetId);
            }
            IContentCatalog catalog = manager != null && manager.Catalog != null
                ? manager.Catalog
                : (_session != null ? _session.Catalog : null);
            CloseAssignmentCard();
            StaffOk(ok, roleKind == StaffRoleKind.Dealer ? "Dealer assigned." : "Manager assignment updated.",
                ok ? null : AssignmentFailure(state, catalog, roleKind));
        }

        private static string RoleDisplayName(IContentCatalog catalog, StaffRoleKind kind)
        {
            StaffRoleData role;
            if (catalog != null && catalog.TryGetStaffRoleByKind(kind, out role) && role != null
                && !string.IsNullOrEmpty(role.DisplayNameEn))
            {
                return role.DisplayNameEn;
            }
            return kind.ToString();
        }

        private static string TableDisplayName(ItemPlacementState placement, IContentCatalog catalog)
        {
            ItemDefinitionData item;
            if (catalog != null && catalog.TryGetItem(placement.ItemDefinitionId, out item)
                && item != null && !string.IsNullOrEmpty(item.DisplayNameEn))
            {
                return item.DisplayNameEn;
            }
            return placement.GameKind.ToString();
        }

        private static string VenueDisplayName(VenueInstanceState venue)
        {
            if (venue == null) return "?";
            if (!string.IsNullOrEmpty(venue.DisplayName)) return venue.DisplayName;
            return "Tier " + (int)venue.Tier + " venue";
        }

        private void StaffOk(bool ok, string successMessage, string failureMessage = null)
        {
            Toast(ok ? successMessage
                : (string.IsNullOrEmpty(failureMessage) ? "That did not work." : failureMessage));
            if (_session != null) _session.RaiseStateChanged();
            Refresh();
        }

        private void EnsureStaff()
        {
            EnsureStaffManager();
            if (_nightController == null)
            {
                _nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            }
        }

        private StaffManager EnsureStaffManager()
        {
            if (_session == null) _session = GameSession.Instance;
            if (_staffManager == null)
            {
                _staffManager = FindAnyObjectByType<StaffManager>(FindObjectsInactive.Include);
            }
            if (_staffManager == null)
            {
                var obj = new GameObject("StaffManagerRuntime");
                obj.transform.SetParent(transform, false);
                _staffManager = obj.AddComponent<StaffManager>();
            }
            if (_session != null && _staffManager.State == null)
            {
                _staffManager.State = _session.State;
            }
            if (_session != null && _staffManager.Catalog == null)
            {
                _staffManager.Catalog = GameBootstrap.SnapshotOf(_session) ?? _session.Catalog;
            }
            return _staffManager;
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
            else Debug.Log(message);
            ShowFeedback(message);
        }

        private void ShowFeedback(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            _feedbackMessage = message;
            _feedbackUntil = Time.unscaledTime + FeedbackSeconds;
            ApplyHintLine();
        }

        /// <summary>Alt satır: etkin bildirim varsa o (altın), yoksa kaydırma ipucu.</summary>
        private void ApplyHintLine()
        {
            if (_scrollHintText == null) return;
            if (!_scrollHintColorCaptured)
            {
                _scrollHintColor = _scrollHintText.color;
                _scrollHintColorCaptured = true;
            }
            bool feedback = _feedbackMessage.Length > 0;
            UiLookup.SetText(_scrollHintText, feedback ? _feedbackMessage : _scrollHintBase);
            _scrollHintText.color = feedback ? UiTheme.Gold400 : _scrollHintColor;
        }

        /// <summary>
        /// Atama düğmesi sonuç vermediğinde nedeni: o rolde personel yoksa ya rol
        /// kilitlidir (kilit nedeniyle) ya da önce aday listesinden işe alınmalıdır.
        /// Eskiden her durumda görünmeyen bir "That did not work." toast'u çıkıyordu.
        /// </summary>
        public static string AssignmentFailureMessage(string roleName, int staffWithRole, string roleGateReason)
        {
            string name = string.IsNullOrEmpty(roleName) ? "Staff" : roleName;
            string lower = name.ToLowerInvariant();
            if (staffWithRole > 0) return "Could not change the " + lower + " assignment.";
            if (!string.IsNullOrEmpty(roleGateReason))
                return "No " + lower + " on staff — the " + name + " role is locked (" + roleGateReason + ").";
            return "No " + lower + " on staff — press New candidates and hire one first.";
        }

        private static string AssignmentFailure(GameState state, IContentCatalog catalog, StaffRoleKind kind)
        {
            int count = 0;
            if (state != null && state.Staff != null)
            {
                for (int i = 0; i < state.Staff.Count; i++)
                {
                    if (state.Staff[i] != null && state.Staff[i].RoleKind == kind) count++;
                }
            }
            StaffRoleData role = null;
            if (catalog == null || !catalog.TryGetStaffRoleByKind(kind, out role) || role == null)
                role = StaffRoleDefaults.GetByKind(kind);
            string name = role != null && !string.IsNullOrEmpty(role.DisplayNameEn) ? role.DisplayNameEn : kind.ToString();
            string gate = role != null ? StaffManager.GetRoleGateReason(state, catalog, role) : "";
            return AssignmentFailureMessage(name, count, gate);
        }

        private void Resolve()
        {
            _panelObject = UiLookup.FindObject(transform, "StaffPanel");
            _dimObject = UiLookup.FindObject(transform, "ModalDim");
            _scrollContent = UiLookup.FindComponent<RectTransform>(transform, "Content");
            _viewportRect = _scrollContent != null ? _scrollContent.parent as RectTransform : null;
            _scrollBarRect = UiLookup.FindChild(transform, "ListScrollbar") as RectTransform;
            _scrollBar = _scrollBarRect != null ? _scrollBarRect.GetComponent<Scrollbar>() : null;
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _lockedRolesText = UiLookup.FindText(transform, "LockedRolesText");
            _scrollHintText = UiLookup.FindText(transform, "ScrollHintText");
            _scrollRect = GetComponentInChildren<ScrollRect>(true);
            _rosterHeading = UiLookup.FindChild(transform, "RosterHeadingText");
            _candidatesHeading = UiLookup.FindChild(transform, "CandidatesHeadingText");
            _assignmentsHeading = UiLookup.FindChild(transform, "AssignmentsHeadingText");
            _rosterRoot = UiLookup.FindChild(transform, "RosterListRoot");
            _candidateRoot = UiLookup.FindChild(transform, "CandidateListRoot");
            _assignmentRoot = UiLookup.FindChild(transform, "AssignmentListRoot");
            _refreshButton = UiLookup.FindChild(transform, "RefreshCandidatesButton");
            if (_refreshButton != null)
            {
                TextMeshProUGUI refreshLabel = UiLookup.FindText(_refreshButton, "Label");
                UiLookup.SetText(refreshLabel, RefreshCandidatesButtonLabel);
            }
            EnsureHeadingRibbons();
            ConfigureListSpacing(_rosterRoot);
            ConfigureListSpacing(_candidateRoot);
            ConfigureListSpacing(_assignmentRoot);
            if (_lockedRolesText != null)
            {
                _lockedRolesText.richText = true;
                _lockedRolesText.color = LockedRolesColor;
                _lockedRolesText.fontSize = LockedRolesFontSize;
                _lockedRolesText.lineSpacing = 6f;
                _lockedRolesText.overflowMode = TextOverflowModes.Overflow;
            }
            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            UiFontRegistry.ApplyTitle(title);
            TextMeshProUGUI[] texts = GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != title) UiFontRegistry.ApplyBody(texts[i]);
            }
        }
    }
}
