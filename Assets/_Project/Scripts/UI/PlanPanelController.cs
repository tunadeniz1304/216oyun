using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Plan fazı paneli: eşya kataloğu/yerleştirme (WP4 BuildManager üzerinden),
    /// 3 adaydan personel işe alma (WP5 StaffManager), tadilat + çöp temizliği,
    /// borç/kredi (WP7 DebtManager) ve rüşvet kararı. Hiçbir hesabı kendisi
    /// yapmaz; tüm kurallar sahiplerindeki yöneticilerdedir.
    /// RP-3: görünüm sekmeli krem panel + 2 sütunlu kart ızgarası + alt aksiyon
    /// çubuğu (BuildCatalogView) olarak yenilendi; mantık yolu aynen korunur.
    /// </summary>
    public class PlanPanelController : MonoBehaviour
    {
        private GameSession _session;
        private NightController _nightController;
        private BuildManager _buildManager;
        private StaffManager _staffManager;
        private DebtManager _debtManager;

        private TextMeshProUGUI _summaryText;
        private TextMeshProUGUI _buildSummaryText;
        private TextMeshProUGUI _readinessText;
        private TextMeshProUGUI _readinessText2;
        private TextMeshProUGUI _estimateText;
        private TextMeshProUGUI _placementHintText;
        private TextMeshProUGUI _readinessHeading;
        private TextMeshProUGUI _fixedCostsText;

        /// <summary>Hiçbir eşya seçili değilken bağlam satırında görünen ipucu.</summary>
        public const string IdleContextHint = "Pick a card below, then click a cell to place it.";
        // UI-G3: hazırlık rozetleri (2 sütun × 3 satır), "Tonight" istatistik
        // çipleri ve seçili eşya satırı. Metin yerine ikon+rozet görünümü.
        private sealed class ReadinessChipRef
        {
            public Image Background;
            public Outline Outline;
            public Image Medal;
            public Image Icon;
            public TextMeshProUGUI Label;
        }

        private sealed class StatChipRef
        {
            public Image Background;
            public Image Medal;
            public Image Icon;
            public TextMeshProUGUI Value;
            public TextMeshProUGUI Label;
        }

        private readonly List<ReadinessChipRef> _readinessChips = new List<ReadinessChipRef>();
        private readonly List<StatChipRef> _statChips = new List<StatChipRef>();
        private Image _contextRowImage;
        private Image _contextIcon;
        private TextMeshProUGUI _contextText;
        private RectTransform _contextTextRect;
        private GameObject _contextChip;
        private Image _contextChipImage;
        private RectTransform _contextChipRect;
        private TextMeshProUGUI _contextChipLabel;
        private GameObject _panelObject;
        private NightReportPanel _reportPanel;
        private bool _reportHidden;
        // PT19-03: DONE ile build modundan çıkıldı; kurdele + aksiyon çubuğu gizli.
        private bool _buildModeExited;
        // FIX-11 (r10): PLAN paneli aç/kapa durumu. Open/gece fazında başta KAPALI
        // (sahne ağırlıklı görünüm), Plan/Build fazında açık varsayılan; sağ üstteki
        // altın PLAN düğmesi açar, panel başlığındaki × kapatır.
        private Button _planToggleButton;
        private Button _planCloseButton;
        private Button _planCollapseButton;
        private Button _sideTabButton;
        private Button _sideOpenNightButton;
        private GameObject _sideTabObject;
        private RectTransform _sideTabRect;
        private CanvasGroup _sideTabCanvasGroup;
        private Vector2 _sideTabBasePosition;
        private bool _sideTabPositionCaptured;
        private bool _planExpanded;
        private bool _panelStateInitialized;
        private NightPhase _lastPhase;
        private bool _panelVisible;
        // FIX-11 kullanıcı tercihi + C1 oturum hafızası: kullanıcı paneli
        // daralttıysa/ açtıysa aynı oturumdaki yeni sahne/panel kurulumunda korunur.
        private static bool _sessionHasCollapsePreference;
        private static bool _sessionCollapsedPreference;
        // M01-QA-03: tercih yalnız kaydedildiği oyunun (GameState) ömrü boyunca geçerlidir.
        // Statik alanlar Play Mode (domain reload kapalı), testler ve yeni oyun/yükleme
        // arasında sızıyordu; eski oturumdaki daraltma yeni oyunda PLAN panelini katlı açıyordu.
        private static WeakReference _sessionPreferenceOwner;
        // Plan fazından geceye geçerken panelin son hâli; rapor/Plan'a dönünce geri gelir.
        private bool _expandedBeforeNight;
        private bool _hasExpandedBeforeNight;
        // C1: panel açılışı/gözden kayboluşu 0.25 sn yatay kayma + fade.
        private CanvasGroup _panelCanvasGroup;
        private RectTransform _panelRect;
        private Vector2 _panelBasePosition;
        private bool _panelPositionCaptured;
        private bool _panelVisibilityInitialized;
        private bool _collapseAnimating;
        private float _collapseProgress;
        private float _collapseFrom;
        private float _collapseTo;
        private float _collapseElapsed;
        private float _collapseDuration = PlanPanelSkin.CollapseSeconds;

        /// <summary>Sahnedeki etkin PlanPanelController (kamera çerçevesi bunu sorar).</summary>
        public static PlanPanelController Active { get; private set; }
        public bool IsPanelExpanded { get { return _planExpanded; } }
        public bool IsPanelVisible { get { return _panelVisible; } }
        private TextMeshProUGUI _staffSummaryText;
        private TextMeshProUGUI _creditText;
        private TextMeshProUGUI _bribeText;
        private TMP_InputField _loanAmountInput;
        private Button _openNightButton;
        private Button _cancelPlacementButton;
        private Button _qualityButton;
        private PlacementModeController _placementController;
        private VenueRoomRenderer _roomRenderer;
        private PlanReadinessResult _lastReadiness;
        // H-25 kalite secimi: katalog tiklamasi bu kaliteyle hayalet onizlemeyi acar.
        private ItemQuality _selectedQuality = ItemQuality.Standard;
        private BuildCatalogView _catalogView;
        private BuildCatalogTab _activeTab = BuildCatalogTab.Games;
        private bool _catalogViewPrepared;
        private bool _subscribedPanel;
        // Plan'da secilen dekor temasi: None = otomatik (odanin aktif temasi,
        // yoksa esya taniminin temasi). Dekor sekmesindeki tema karti donguler.
        private ThemeKind _selectedDecorTheme = ThemeKind.None;

        // FIX-11 (r10): pastel kart görsel alanları — soluk beyaz/gri değil, kartın
        // ürün görselini çerçeveleyen sıcak-soğuk pastel tonlar (E6 bandı dışında).
        private static readonly Color PastelNeutral = PlanPanelSkin.ShowcaseNeutral;
        private static readonly Color PastelComfort = PlanPanelSkin.ShowcaseComfort;
        private static readonly Color PastelDecor = PlanPanelSkin.ShowcaseDecor;
        private static readonly Color PastelSecurity = PlanPanelSkin.ShowcaseSecurity;
        private static readonly Color PastelInfrastructure = PlanPanelSkin.ShowcaseInfrastructure;
        private static readonly Color PastelStaff = PlanPanelSkin.ShowcaseStaff;

        public void Bind(GameSession session, NightController nightController, BuildManager buildManager,
            StaffManager staffManager, DebtManager debtManager)
        {
            Unsubscribe();
            _session = session;
            _nightController = nightController;
            _buildManager = buildManager;
            _staffManager = staffManager;
            _debtManager = debtManager;
            // BUG-R2-03: Bootstrap Bind'i Awake'ten once cagirabilir; liste
            // kokleri ve ScrollRect henuz cozulmeden Refresh bosuna calisir.
            // Resolve idempotenttir (Awake/OnEnable'da yinelenmesi guvenli).
            Resolve();
            EnsureBuildManager();
            EnsureStaffManager();
            EnsureCatalogView();
            Subscribe();
            Refresh();
        }

        private BuildManager EnsureBuildManager()
        {
            if (_buildManager == null)
            {
                _buildManager = FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include);
                if (_buildManager != null) Subscribe();
            }
            return _buildManager;
        }

        private StaffManager EnsureStaffManager()
        {
            if (_staffManager == null)
            {
                _staffManager = FindAnyObjectByType<StaffManager>(FindObjectsInactive.Include);
                if (_staffManager != null) Subscribe();
            }
            return _staffManager;
        }

        // H-25: PlacementModeController Systems kokundedir (Venue sahnesi);
        // eski sahnede (rebuild oncesi) bulunamazsa katalog eski otomatik
        // yerlestirmeye duser.
        private PlacementModeController EnsurePlacementController()
        {
            if (_placementController == null)
            {
                _placementController = FindAnyObjectByType<PlacementModeController>(FindObjectsInactive.Include);
                if (_placementController != null)
                {
                    _placementController.ModeChanged -= Refresh;
                    _placementController.ModeChanged += Refresh;
                }
            }
            return _placementController;
        }

        private BuildCatalogView EnsureCatalogView()
        {
            if (_catalogView == null)
            {
                _catalogView = GetComponent<BuildCatalogView>();
                if (_catalogView == null) _catalogView = FindAnyObjectByType<BuildCatalogView>(FindObjectsInactive.Include);
            }
            if (_catalogView != null)
            {
                _catalogView.EnsureBound();
                if (!_subscribedPanel)
                {
                    _subscribedPanel = true;
                    _catalogView.TabSelected -= OnCatalogTabSelected;
                    _catalogView.TabSelected += OnCatalogTabSelected;
                    _catalogView.RotateRequested -= OnRotateRequested;
                    _catalogView.RotateRequested += OnRotateRequested;
                    _catalogView.MoveRequested -= OnMoveRequested;
                    _catalogView.MoveRequested += OnMoveRequested;
                    _catalogView.SellRequested -= OnSellRequested;
                    _catalogView.SellRequested += OnSellRequested;
                    _catalogView.DoneRequested -= OnDoneRequested;
                    _catalogView.DoneRequested += OnDoneRequested;
                }
                if (!_catalogViewPrepared)
                {
                    _catalogViewPrepared = true;
                    _catalogView.SetActiveTab(_activeTab);
                }
            }
            return _catalogView;
        }

        private void Awake()
        {
            Resolve();
            UiLookup.FindButton(transform, "PlanPanel/OpenNightButton", delegate
            {
                AudioManager.Click();
                OnOpenNightClicked();
            });
            _planToggleButton = UiLookup.FindComponent<Button>(transform, "PlanToggleButton");
            if (_planToggleButton != null)
            {
                _planToggleButton.onClick.RemoveListener(OnPlanToggleClicked);
                _planToggleButton.onClick.AddListener(OnPlanToggleClicked);
            }
            _planCloseButton = UiLookup.FindComponent<Button>(transform, "PlanPanel/PlanCloseButton");
            if (_planCloseButton != null)
            {
                _planCloseButton.onClick.RemoveListener(OnPlanCloseClicked);
                _planCloseButton.onClick.AddListener(OnPlanCloseClicked);
            }
            EnsureCollapseChrome();
            // H-25: kalite dongusu (Cheap -> Standard -> Luxury) ve yerlestirme iptali.
            UiLookup.FindButton(transform, "QualityButton", delegate
            {
                AudioManager.Click();
                _selectedQuality = PlacementLogic.NextQuality(_selectedQuality);
                if (_session != null) _session.RaiseStateChanged();
            });
            UiLookup.FindButton(transform, "CancelPlacementButton", delegate
            {
                AudioManager.Click();
                if (EnsurePlacementController() != null) EnsurePlacementController().CancelPlacement();
                // FIX-20: secili Tier3 dekor onizlemesi de iptalle kalkar.
                if (EnsureRoomRenderer() != null) EnsureRoomRenderer().ClearPreviewSelection();
            });
            UiLookup.FindButton(transform, "CleanTrashButton", OnCleanTrashClicked);
            // H-14 (D-12/D-13): mekândan şehir haritasına dönüş yolu.
            UiLookup.FindButton(transform, "CityMapButton", delegate
            {
                AudioManager.Click();
                OnCityMapClicked();
            });
            UiLookup.FindButton(transform, "RefreshCandidatesButton", OnRefreshCandidatesClicked);
            UiLookup.FindButton(transform, "BankLoanButton", delegate { AudioManager.Click(); TakeLoan(DebtSource.Bank); });
            UiLookup.FindButton(transform, "LoanSharkButton", delegate { AudioManager.Click(); TakeLoan(DebtSource.LoanShark); });
            UiLookup.FindButton(transform, "BribeButton", delegate { AudioManager.Click(); PayBribe(); });
            _openNightButton = UiLookup.FindComponent<Button>(transform, "PlanPanel/OpenNightButton");
            ConfigurePlanButtons();
            if (_session == null) _session = GameSession.Instance;
            EnsureCatalogView();
            Subscribe();
            // Bootstrap Bind'i Awake'ten once cagirmis olabilir: o ilk
            // Refresh'te liste kokleri henuz cozulmemisti. Resolve sonrasi
            // tekrar tazele ki katalog butonlari ilk acilista dolsun.
            Refresh();
        }

        private void OnEnable()
        {
            Active = this;
            if (_session == null) _session = GameSession.Instance;
            Resolve();
            EnsureCatalogView();
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            if (Active == this) Active = null;
            Unsubscribe();
        }

        // ---------------------------------------------------------------- FIX-11 panel aç/kapa kuralları

        /// <summary>Fazın varsayılan panel durumu: Plan/Build açık, gece (Open/Decision/Report) kapalı.</summary>
        public static bool DefaultPanelExpanded(NightPhase phase)
        {
            return phase == NightPhase.Plan;
        }

        /// <summary>Faz değişince panel varsayılana döner; aynı fazda kullanıcı seçimi korunur.</summary>
        public static bool NextPanelExpanded(NightPhase previousPhase, NightPhase currentPhase, bool previousExpanded)
        {
            return NextPanelExpanded(previousPhase, currentPhase, previousExpanded,
                false, false, false, false);
        }

        /// <summary>
        /// C1: faz geçişi kuralı. Gece (Open/Decision/Report) paneli otomatik
        /// daraltır; Plan fazına dönünce geceden önceki hâl (yoksa oturum tercihi,
        /// yoksa varsayılan açık) geri gelir. Aynı fazda kullanıcı seçimi korunur.
        /// </summary>
        public static bool NextPanelExpanded(NightPhase previousPhase, NightPhase currentPhase,
            bool previousExpanded, bool expandedBeforeNight, bool hasExpandedBeforeNight,
            bool sessionCollapsed, bool hasSessionPreference)
        {
            if (previousPhase == currentPhase) return previousExpanded;
            if (currentPhase == NightPhase.Plan)
            {
                if (hasExpandedBeforeNight) return expandedBeforeNight;
                if (hasSessionPreference) return !sessionCollapsed;
            }
            return DefaultPanelExpanded(currentPhase);
        }

        /// <summary>Panelin ilk açılış durumu: Plan'da oturum tercihi varsa o, yoksa varsayılan.</summary>
        public static bool InitialPanelExpanded(NightPhase phase, bool sessionCollapsed,
            bool hasSessionPreference)
        {
            if (phase == NightPhase.Plan && hasSessionPreference) return !sessionCollapsed;
            return DefaultPanelExpanded(phase);
        }

        /// <summary>Panel yalnız açıkken ve rapor arkasında değilken görünür.</summary>
        public static bool ShouldShowPlanPanel(bool expanded, bool reportVisible)
        {
            return expanded && !reportVisible;
        }

        /// <summary>
        /// C1: daraltılmış hâlde ince dikey yan sekme görünür (rapor arkasında
        /// değilken). Sekmede PLAN yazısı + OPEN NIGHT düğmesi bulunur.
        /// </summary>
        public static bool ShouldShowSideTab(bool expanded, bool reportVisible)
        {
            return !expanded && !reportVisible;
        }

        /// <summary>
        /// C1: yan sekmedeki OPEN NIGHT düğmesi yalnız Plan fazında, rapor
        /// yokken ve hazırlık uygunsa etkindir (ana düğmeyle aynı kural).
        /// </summary>
        public static bool SideOpenNightEnabled(NightPhase phase, bool canOpenNight, bool reportVisible)
        {
            return phase == NightPhase.Plan && canOpenNight && !reportVisible;
        }

        /// <summary>Sağ üstteki PLAN açma düğmesi yalnız panel kapalıyken (rapor yokken) görünür.</summary>
        public static bool ShouldShowPlanToggle(bool expanded, bool reportVisible)
        {
            return !expanded && !reportVisible;
        }

        /// <summary>BUILD MODE kurdelesi + alt aksiyon çubuğu: yalnız Plan fazında ve panel açıkken.</summary>
        public static bool ShouldShowBuildChrome(NightPhase phase, bool expanded, bool reportVisible)
        {
            return phase == NightPhase.Plan && ShouldShowPlanPanel(expanded, reportVisible);
        }

        /// <summary>
        /// PT19-03: DONE (EXIT BUILD) ile build modundan çıkıldıysa BUILD MODE kurdelesi ve
        /// alt aksiyon çubuğu, yeni bir yerleştirme/seçim başlayana dek gizli kalır.
        /// </summary>
        public static bool ShouldShowBuildChrome(NightPhase phase, bool expanded, bool reportVisible,
            bool buildModeExited)
        {
            return !buildModeExited && ShouldShowBuildChrome(phase, expanded, reportVisible);
        }

        /// <summary>
        /// PT19-03: "build modundan çıkıldı" bayrağının bir sonraki değeri. Çıkış, yeni bir
        /// yerleştirme/taşıma/seçim (placementActive) ya da Tier3 önizleme seçimi başlayınca
        /// biter; aksi halde DONE ile verilen karar korunur.
        /// </summary>
        public static bool NextBuildModeExited(bool exited, bool placementActive, bool previewSelected)
        {
            return exited && !placementActive && !previewSelected;
        }

        /// <summary>Oturum boyunca hatırlanan daraltma tercihi (test/telemetri).</summary>
        public static bool SessionCollapsedPreference { get { return _sessionCollapsedPreference; } }
        public static bool SessionHasCollapsePreference { get { return _sessionHasCollapsePreference; } }

        /// <summary>EditMode testleri için oturum tercihi hafızasını sıfırlar.</summary>
        public static void ResetSessionCollapseForTests()
        {
            _sessionHasCollapsePreference = false;
            _sessionCollapsedPreference = false;
            _sessionPreferenceOwner = null;
        }

        /// <summary>
        /// M01-QA-03: kullanıcı tercihini, kaydedildiği oyun durumuna (GameState) bağlar.
        /// Yeni oyun/kayıt yükleme yeni bir GameState üretir; eski tercih orada geçersizdir.
        /// </summary>
        public static void RememberSessionCollapsePreference(bool expanded, object owningState)
        {
            _sessionHasCollapsePreference = true;
            _sessionCollapsedPreference = !expanded;
            _sessionPreferenceOwner = owningState != null ? new WeakReference(owningState) : null;
        }

        /// <summary>
        /// Kayıtlı tercih başka bir oyun durumuna aitse (yeni oyun, yükleme, önceki Play
        /// oturumu/test sızıntısı) siler; panel varsayılana (Plan'da açık) döner.
        /// Silme olduysa true döner.
        /// </summary>
        public static bool DiscardStaleSessionCollapsePreference(object currentState)
        {
            if (!_sessionHasCollapsePreference) return false;
            object owner = _sessionPreferenceOwner != null ? _sessionPreferenceOwner.Target : null;
            if (owner != null && ReferenceEquals(owner, currentState)) return false;
            _sessionHasCollapsePreference = false;
            _sessionCollapsedPreference = false;
            _sessionPreferenceOwner = null;
            return true;
        }

        public void TogglePanel()
        {
            SetPanelExpanded(!_planExpanded);
        }

        public void OpenPanel()
        {
            SetPanelExpanded(true);
        }

        public void ClosePanel()
        {
            SetPanelExpanded(false);
        }

        public void SetPanelExpanded(bool expanded)
        {
            if (_panelStateInitialized && _planExpanded == expanded) return;
            if (!expanded)
            {
                PlacementModeController controller = EnsurePlacementController();
                if (controller != null && controller.Mode != PlacementInteractionMode.None)
                {
                    controller.CancelPlacement();
                }
            }
            _planExpanded = expanded;
            // Kullanıcının seçimi oturum boyunca hatırlanır (sahne/panel yeniden kurulsa da).
            RememberSessionCollapsePreference(expanded, _session != null ? _session.State : null);
            ResetScrollToTop();
            Refresh();
        }

        private void ResetScrollToTop()
        {
            if (_catalogView == null) _catalogView = GetComponent<BuildCatalogView>();
            if (_catalogView != null) _catalogView.ResetScroll();
        }

        private void OnPlanToggleClicked()
        {
            AudioManager.Click();
            OpenPanel();
        }

        private void OnPlanCloseClicked()
        {
            AudioManager.Click();
            ClosePanel();
        }

        private void OnPlanCollapseClicked()
        {
            AudioManager.Click();
            ClosePanel();
        }

        private void OnSideTabClicked()
        {
            AudioManager.Click();
            OpenPanel();
        }

        private void OnSideOpenNightClicked()
        {
            AudioManager.Click();
            OnOpenNightClicked();
        }

        private void Subscribe()
        {
            if (_session != null)
            {
                _session.StateChanged -= Refresh;
                _session.StateChanged += Refresh;
            }
            if (_buildManager != null)
            {
                _buildManager.BuildChanged -= Refresh;
                _buildManager.BuildChanged += Refresh;
            }
            if (_staffManager != null)
            {
                _staffManager.StaffChanged -= Refresh;
                _staffManager.StaffChanged += Refresh;
            }
            EnsurePlacementController();
            EnsureRoomRenderer();
        }

        private void Unsubscribe()
        {
            if (_session != null) _session.StateChanged -= Refresh;
            if (_buildManager != null) _buildManager.BuildChanged -= Refresh;
            if (_staffManager != null) _staffManager.StaffChanged -= Refresh;
            if (_placementController != null) _placementController.ModeChanged -= Refresh;
            if (_roomRenderer != null) _roomRenderer.PreviewSelectionChanged -= Refresh;
        }

        // FIX-20 / VP9-32: Tier3 dekor onizleme secimi panel ipucu satirinda
        // "Ad — Preview — buy in catalog to place" gosterir; state'e yazilmaz.
        private VenueRoomRenderer EnsureRoomRenderer()
        {
            if (_roomRenderer == null)
            {
                _roomRenderer = FindAnyObjectByType<VenueRoomRenderer>(FindObjectsInactive.Include);
                if (_roomRenderer != null)
                {
                    _roomRenderer.PreviewSelectionChanged -= Refresh;
                    _roomRenderer.PreviewSelectionChanged += Refresh;
                }
            }
            return _roomRenderer;
        }

        public void Refresh()
        {
            EnsureBuildManager();
            EnsureStaffManager();
            EnsurePlacementController();
            EnsureRoomRenderer();
            GameState state = _session != null ? _session.State : null;
            if (state == null) return;
            IContentCatalog catalog = _session.Catalog;

            NightPhase phase = state.CurrentPhase;
            bool inPlan = phase == NightPhase.Plan;
            DiscardStaleSessionCollapsePreference(state);
            if (!_panelStateInitialized)
            {
                _planExpanded = InitialPanelExpanded(phase, _sessionCollapsedPreference,
                    _sessionHasCollapsePreference);
                _lastPhase = phase;
                _panelStateInitialized = true;
            }
            else if (_lastPhase != phase)
            {
                if (_lastPhase == NightPhase.Plan && phase != NightPhase.Plan)
                {
                    _expandedBeforeNight = _planExpanded;
                    _hasExpandedBeforeNight = true;
                }
                _planExpanded = NextPanelExpanded(_lastPhase, phase, _planExpanded,
                    _expandedBeforeNight, _hasExpandedBeforeNight,
                    _sessionCollapsedPreference, _sessionHasCollapsePreference);
                if (phase == NightPhase.Plan) _hasExpandedBeforeNight = false;
                _lastPhase = phase;
                // Yeni faz: build kromu varsayılan (görünür) haline döner.
                _buildModeExited = false;
            }
            _buildModeExited = NextBuildModeExited(_buildModeExited,
                _placementController != null && _placementController.Mode != PlacementInteractionMode.None,
                _roomRenderer != null && _roomRenderer.HasPreviewSelection);
            bool reportVisible = IsReportVisible();
            _reportHidden = reportVisible;
            bool showPanel = ShouldShowPlanPanel(_planExpanded, reportVisible);
            UiLookup.SetText(_summaryText, SummaryLine(phase));

            UiLookup.SetText(_buildSummaryText, BuildSummary(state));
            // H-20: hazir-olus kontrol listesi + bu gece tahmini (saf mantik,
            // PlacementModeController'daki PlanReadinessChecker/TonightEstimateCalculator).
            VenueInstanceState activeVenue = _session.GetActiveVenue();
            _lastReadiness = PlanReadinessChecker.Evaluate(state, activeVenue, catalog);
            // FIX-7: 16 px durum kartina sigacak kompakt 2 sutun hazirlik + tahmin + ipucu.
            string readinessLeft, readinessRight;
            FormatCompactChecklist(_lastReadiness, out readinessLeft, out readinessRight);
            UiLookup.SetText(_readinessText, readinessLeft);
            UiLookup.SetText(_readinessText2, readinessRight);
            // UI-G3: durum kartı artık rozetlerle konuşur — hazırlık koşulları
            // tek tek çip, gece tahmini 3 istatistik çipi, seçili eşya tek satır.
            // Eski düz metin satırları (görünmez) debug günlükleri için korunur.
            TonightEstimate estimate = TonightEstimateCalculator.Calculate(state, activeVenue, catalog);
            UiLookup.SetText(_estimateText, FormatCompactEstimate(estimate));
            UiLookup.SetText(_placementHintText, CompactHintText());
            ApplyReadinessChips(_lastReadiness, activeVenue);
            ApplyEstimateChips(estimate);
            // HCI18-19: OPEN NIGHT yalnız gerçekten açılabilirken aktiftir; başlık
            // hazır değilse somut engeli söyler ("NOT READY · Assign a dealer first").
            UiLookup.SetText(_readinessHeading, FormatReadinessHeading(_lastReadiness));
            UiLookup.SetText(_fixedCostsText, FormatFixedCostsBreakdown(estimate));
            if (_openNightButton != null)
                _openNightButton.interactable = inPlan && showPanel && _lastReadiness.CanOpenNight;
            // C1: daraltılmış yan sekmedeki OPEN NIGHT da aynı readiness kapısına bağlı.
            // HE-07 (#179) / D-30 D: dar yan sekme engel nedenini yazamaz; gece
            // açılamıyorken OPEN NIGHT pasif görünmek yerine gizlenir. Neden, PLAN
            // sekmesinin tek tıkla açtığı paneldeki "NOT READY · …" başlığındadır.
            if (_sideOpenNightButton != null)
            {
                bool sideOpenNight = SideOpenNightEnabled(
                    phase, _lastReadiness.CanOpenNight, reportVisible);
                if (_sideOpenNightButton.gameObject.activeSelf != sideOpenNight)
                    _sideOpenNightButton.gameObject.SetActive(sideOpenNight);
                _sideOpenNightButton.interactable = sideOpenNight;
            }
            ApplyContextRow(_placementController);
            UpdateQualityButtonLabel();
            if (_cancelPlacementButton != null)
            {
                // HE-07 (#179) / V08: iptal edilecek yerleştirme ya da önizleme yokken
                // CANCEL pasif durmaz, gizlenir; yerleştirme başlayınca (ModeChanged →
                // Refresh) geri gelir. Düğme sabit konumlu, alt satır kaymaz.
                bool canCancel = (_placementController != null
                    && _placementController.Mode != PlacementInteractionMode.None)
                    || (_roomRenderer != null && _roomRenderer.HasPreviewSelection);
                if (_cancelPlacementButton.gameObject.activeSelf != canCancel)
                    _cancelPlacementButton.gameObject.SetActive(canCancel);
                _cancelPlacementButton.interactable = canCancel;
            }
            UiLookup.SetText(_staffSummaryText, StaffSummary(state));
            UiLookup.SetText(_creditText, CreditSummary(state, catalog));
            UiLookup.SetText(_bribeText, BribeSummary(state, catalog));

            int venueTier = activeVenue != null ? (int)activeVenue.Tier : (int)VenueTier.Tier1;
            BuildCatalogView view = EnsureCatalogView();
            if (view != null)
            {
                // FIX-11: panel kapalıyken (gece varsayılanı) katalog kartlarını
                // yeniden kurma — görünmeyen 50+ kartı her durum değişiminde üretmek boşuna.
                if (showPanel)
                {
                    view.BeginRebuild();
                    if (IsItemTab(_activeTab))
                    {
                        BuildItemCards(state, catalog, activeVenue, venueTier, _activeTab);
                    }
                    BuildRoomCards(catalog);
                    BuildRenovationCards(state, catalog);
                    BuildCandidateCards(state, catalog);
                    view.EndRebuild();
                }
                ApplyPanelVisibility(view, phase, reportVisible, showPanel);
                if (showPanel)
                {
                    view.SetNightlyUpkeep(NightlyUpkeep(activeVenue, catalog));
                    UpdateActionBarState(view);
                }
            }
            else
            {
                ApplyPanelVisibility(null, phase, reportVisible, showPanel);
            }
        }

        private static string SummaryLine(NightPhase phase)
        {
            switch (phase)
            {
                case NightPhase.Open: return "The night is running — tap a table to sit.";
                case NightPhase.DecisionEvent: return "A decision needs your call.";
                case NightPhase.Report: return "Night report ready.";
                default: return "Prepare the venue, then open the night.";
            }
        }

        /// <summary>
        /// C1: panel kökü, başlık daraltma düğmesi, ince yan sekme (PLAN +
        /// OPEN NIGHT), BUILD MODE/aksiyon çubuğu tek yerden yönetilir.
        /// Açık↔daraltılmış geçişi 0.25 sn yatay kayma animasyonuyla olur;
        /// rapor açıkken panel ve sekme tamamen gizlenir.
        /// </summary>
        private void ApplyPanelVisibility(BuildCatalogView view, NightPhase phase,
            bool reportVisible, bool showPanel)
        {
            EnsureCollapseChrome();
            bool wasShown = _panelVisible;
            if (!showPanel && wasShown) FocusNavigator.CloseScope(this);
            bool reduceMotion = A11ySettings.ReduceMotion;
            if (!_panelVisibilityInitialized)
            {
                _panelVisibilityInitialized = true;
                _collapseAnimating = false;
                _collapseProgress = _planExpanded ? 0f : 1f;
                bool showSide = ShouldShowSideTab(_planExpanded, reportVisible);
                SetBodyActive(showPanel);
                SetSideTabActive(showSide);
                ApplyCollapseVisuals(reduceMotion);
            }
            else if (reportVisible)
            {
                _collapseAnimating = false;
                _collapseProgress = _planExpanded ? 0f : 1f;
                SetBodyActive(false);
                SetSideTabActive(false);
                ApplyCollapseVisuals(reduceMotion);
            }
            else
            {
                float target = _planExpanded ? 0f : 1f;
                if (_collapseAnimating && Mathf.Approximately(_collapseTo, target))
                {
                    // Aynı hedefe animasyon sürüyor; yeniden başlatma.
                }
                else if (!Mathf.Approximately(_collapseProgress, target))
                {
                    StartCollapseAnimation(_collapseProgress, target);
                }
                else
                {
                    _collapseAnimating = false;
                    SetBodyActive(_planExpanded);
                    SetSideTabActive(!_planExpanded);
                    ApplyCollapseVisuals(reduceMotion);
                }
            }
            bool showToggle = ShouldShowPlanToggle(_planExpanded, reportVisible);
            if (_planToggleButton != null)
            {
                // C1: sağ kenardaki ince yan sekme açma görevini üstlenir; eski
                // sağ üst PLAN düğmesi yalnız sekme kurulamazsa yedek kalır.
                bool toggleActive = showToggle && _sideTabObject == null;
                if (_planToggleButton.gameObject.activeSelf != toggleActive)
                    _planToggleButton.gameObject.SetActive(toggleActive);
                _planToggleButton.interactable = toggleActive;
            }
            if (_planCollapseButton != null)
            {
                if (_planCollapseButton.gameObject.activeSelf != showPanel)
                    _planCollapseButton.gameObject.SetActive(showPanel);
                _planCollapseButton.interactable = showPanel;
            }
            if (_planCloseButton != null)
            {
                if (_planCloseButton.gameObject.activeSelf != showPanel)
                    _planCloseButton.gameObject.SetActive(showPanel);
                _planCloseButton.interactable = showPanel;
            }
            // A11Y18-01: PLAN paneli açıkken odak kapsamı; Esc paneli kapatır.
            // Daraltma/kapatma düğmeleri kapsamdan önce etkinleştirilir ki
            // FocusNavigator odak halkası ve gezinme zincirine dahil etsin.
            if (showPanel && !wasShown && _panelObject != null)
            {
                FocusNavigator.OpenPanel(this, _panelObject,
                    new[] { "TabGamesButton", "PlanCollapseButton", "PlanCloseButton" },
                    delegate { ClosePanel(); });
            }
            if (view == null) view = _catalogView;
            if (view != null)
                view.SetBuildChromeVisible(ShouldShowBuildChrome(phase, _planExpanded, reportVisible, _buildModeExited));
            _panelVisible = showPanel;
        }

        private void SetBodyActive(bool active)
        {
            if (_panelObject != null && _panelObject.activeSelf != active)
                _panelObject.SetActive(active);
        }

        private void SetSideTabActive(bool active)
        {
            if (_sideTabObject != null && _sideTabObject.activeSelf != active)
                _sideTabObject.SetActive(active);
        }

        private void StartCollapseAnimation(float from, float to)
        {
            _collapseFrom = from;
            _collapseTo = to;
            _collapseElapsed = 0f;
            float distance = Mathf.Max(0.05f, Mathf.Abs(to - from));
            _collapseDuration = PlanPanelSkin.CollapseSeconds * distance;
            _collapseAnimating = true;
            // Geçiş boyunca iki yüzey de görünür: panel sağa kayarken sekme içeri girer.
            SetBodyActive(true);
            SetSideTabActive(true);
            ApplyCollapseVisuals(A11ySettings.ReduceMotion);
        }

        private void ApplyCollapseVisuals(bool reduceMotion)
        {
            float progress = Mathf.Clamp01(_collapseProgress);
            if (_panelCanvasGroup != null)
            {
                _panelCanvasGroup.alpha = PlanPanelSkin.CollapsePanelAlpha(progress);
                bool expanded = progress < 0.5f;
                _panelCanvasGroup.blocksRaycasts = expanded;
                _panelCanvasGroup.interactable = expanded;
            }
            if (_panelRect != null && _panelPositionCaptured)
            {
                float offsetX = PlanPanelSkin.CollapsePanelOffsetX(progress,
                    PlanPanelSkin.CollapseTravelPixels, reduceMotion);
                _panelRect.anchoredPosition = _panelBasePosition + new Vector2(offsetX, 0f);
            }
            if (_sideTabCanvasGroup != null)
            {
                _sideTabCanvasGroup.alpha = progress <= 0.001f ? 0f : Mathf.Clamp01(progress * 1.2f);
                bool usable = progress >= 0.99f;
                _sideTabCanvasGroup.blocksRaycasts = usable;
                _sideTabCanvasGroup.interactable = usable;
            }
            if (_sideTabRect != null && _sideTabPositionCaptured)
            {
                float tabOffset = PlanPanelSkin.CollapseTabOffsetX(progress,
                    PlanPanelSkin.SideTabSlidePixels, reduceMotion);
                _sideTabRect.anchoredPosition = _sideTabBasePosition + new Vector2(tabOffset, 0f);
            }
        }

        private void UpdateCollapseAnimation()
        {
            if (!_collapseAnimating) return;
            _collapseElapsed += Time.unscaledDeltaTime;
            float t = PlanPanelSkin.CollapseProgress(_collapseElapsed, _collapseDuration);
            _collapseProgress = Mathf.LerpUnclamped(_collapseFrom, _collapseTo, t);
            ApplyCollapseVisuals(A11ySettings.ReduceMotion);
            if (_collapseElapsed >= _collapseDuration)
            {
                _collapseAnimating = false;
                _collapseProgress = _collapseTo;
                bool reportVisible = IsReportVisible();
                bool expanded = _collapseProgress <= 0.001f;
                SetBodyActive(expanded && !reportVisible);
                SetSideTabActive(!expanded && !reportVisible);
                ApplyCollapseVisuals(A11ySettings.ReduceMotion);
            }
        }

        private void Update()
        {
            UpdateCollapseAnimation();
            // FIX-7/FIX-11: rapor modali acikken PLAN paneli + PLAN düğmesi + BUILD MODE
            // + DONE cubugu gizlenir (modal backdrop'i arkada yalnizca karartilmis
            // diorama birakir); rapor kapaninca panel onceki durumuna doner.
            bool hide = IsReportVisible();
            if (hide != _reportHidden) Refresh();
            HandlePlanShortcut();
        }

        /// <summary>C1: Tab kısayolu paneli daraltır/açar (Esc davranışı aynen kalır).</summary>
        private void HandlePlanShortcut()
        {
            if (_reportHidden) return;
            if (FocusNavigator.HasOpenScopeOtherThan(this)) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (!keyboard.tabKey.wasPressedThisFrame) return;
            if (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed) return;
            EventSystem es = EventSystem.current;
            GameObject selected = es != null ? es.currentSelectedGameObject : null;
            if (selected != null && selected.GetComponentInParent<TMP_InputField>() != null) return;
            TogglePanel();
        }

        private bool IsReportVisible()
        {
            if (_reportPanel == null)
                _reportPanel = FindAnyObjectByType<NightReportPanel>(FindObjectsInactive.Include);
            return _reportPanel != null && _reportPanel.IsVisible;
        }

        private static bool IsItemTab(BuildCatalogTab tab)
        {
            return BuildCatalogRules.IsItemTab(tab);
        }

        private void UpdateActionBarState(BuildCatalogView view)
        {
            PlacementModeController controller = EnsurePlacementController();
            bool active = controller != null && controller.Mode != PlacementInteractionMode.None;
            bool selected = controller != null && controller.Mode == PlacementInteractionMode.Selected
                && controller.SelectedPlacement != null;
            view.SetActionStates(active, selected, selected, true);
        }

        private void OnCatalogTabSelected(BuildCatalogTab tab)
        {
            _activeTab = tab;
            Refresh();
        }

        private void OnRotateRequested()
        {
            AudioManager.Click();
            PlacementModeController controller = EnsurePlacementController();
            if (controller != null && controller.Mode != PlacementInteractionMode.None) controller.RotateByInput();
            Refresh();
        }

        private void OnMoveRequested()
        {
            AudioManager.Click();
            PlacementModeController controller = EnsurePlacementController();
            if (controller != null && controller.Mode == PlacementInteractionMode.Selected)
            {
                controller.BeginMoveSelected();
            }
            Refresh();
        }

        private void OnSellRequested()
        {
            AudioManager.Click();
            PlacementModeController controller = EnsurePlacementController();
            if (controller != null && controller.Mode == PlacementInteractionMode.Selected)
            {
                controller.SellSelected();
            }
            Refresh();
        }

        private void OnDoneRequested()
        {
            AudioManager.Click();
            PlacementModeController controller = EnsurePlacementController();
            if (controller != null && controller.Mode != PlacementInteractionMode.None)
            {
                controller.CancelPlacement();
            }
            if (EnsureRoomRenderer() != null) EnsureRoomRenderer().ClearPreviewSelection();
            // PT19-03: DONE (EXIT BUILD) build modundan gerçekten çıkar: BUILD MODE kurdelesi ve
            // alt aksiyon çubuğu kapanır; kart tıklayıp yeni yerleştirme başlayınca geri gelir.
            _buildModeExited = true;
            Refresh();
        }

        private string BuildSummary(GameState state)
        {
            VenueInstanceState venue = _session.GetActiveVenue();
            if (venue == null || venue.Metrics == null) return "No venue yet.";
            return "Attraction " + venue.Metrics.Attraction
                + " · Comfort " + venue.Metrics.Comfort
                + " · Capacity " + venue.Metrics.Capacity
                + " · Security " + venue.Metrics.Security
                + " · Concealment " + venue.Metrics.Concealment;
        }

        private int NightlyUpkeep(VenueInstanceState venue, IContentCatalog catalog)
        {
            if (venue == null || venue.Rooms == null || catalog == null) return 0;
            int total = 0;
            for (int r = 0; r < venue.Rooms.Count; r++)
            {
                RoomInstanceState room = venue.Rooms[r];
                if (room == null || room.Placements == null) continue;
                for (int p = 0; p < room.Placements.Count; p++)
                {
                    ItemPlacementState placement = room.Placements[p];
                    if (placement == null) continue;
                    ItemDefinitionData item;
                    if (catalog.TryGetItem(placement.ItemDefinitionId, out item) && item != null)
                    {
                        total += Math.Max(0, item.NightlyUpkeep);
                    }
                }
            }
            return total;
        }

        // ---------------------------------------------------------------- UI-G3 rozetler/çipler

        private static readonly string[] ReadinessChipIds = { "venue", "tables", "dealers", "trash", "renovation" };

        /// <summary>Hazırlık koşulunun rozet metni (kısa, 16 px, kart içine sığar).</summary>
        public static string ReadinessChipLabel(string id, PlanReadinessResult result, int venueTier)
        {
            if (result == null) return "No venue";
            switch (id)
            {
                case "venue":
                    if (!result.HasVenue) return "No venue";
                    return BuildCatalogRules.CompactChipLabel(VenueShortName(result), 16)
                        + " · T" + Mathf.Max(1, venueTier);
                case "tables":
                    if (result.HasActiveTable)
                        return result.ActiveTableCount + (result.ActiveTableCount == 1 ? " table active" : " tables active");
                    // Çip yeşil tiki "masa yerleşti" demek (PlanReadinessItem "Table placed");
                    // masanın bu gece kapalı olduğunu amber dealer çipi söyler. Eskiden yeşil
                    // tikle "Table closed" yazıp kendisiyle çelişiyordu.
                    return result.HasPlacedTable ? "Table placed" : "No table placed";
                case "dealers":
                    if (result.MissingDealerCount <= 0)
                        return result.DealerRequiredCount > 0 ? "Dealers staffed" : "No dealer needed";
                    return result.MissingDealerCount + " need dealer";
                case "trash":
                    if (result.TrashPileCount <= 0) return "Trash cleared";
                    return result.TrashPileCount + (result.TrashPileCount == 1 ? " pile to clean" : " piles to clean");
                case "renovation":
                    PlanReadinessItem renovation = FindReadinessItem(result, "renovation");
                    if (renovation != null && !renovation.IsOk) return "Power limit";
                    return result.CompletedRenovationCount > 0 ? "Renovations done" : "Renovation optional";
                default:
                    return "";
            }
        }

        /// <summary>Hazırlık koşulu yeşil tik alır mı (aksi hâlde amber ünlem).</summary>
        public static bool ReadinessChipOk(string id, PlanReadinessResult result)
        {
            if (result == null) return false;
            switch (id)
            {
                case "venue": return result.HasVenue;
                case "tables": return result.HasPlacedTable;
                case "dealers": return result.MissingDealerCount <= 0;
                case "trash": return result.TrashPileCount <= 0;
                case "renovation":
                    PlanReadinessItem renovation = FindReadinessItem(result, "renovation");
                    return renovation == null || renovation.IsOk;
                default:
                    return false;
            }
        }

        private static PlanReadinessItem FindReadinessItem(PlanReadinessResult result, string id)
        {
            if (result == null || result.Items == null) return null;
            for (int i = 0; i < result.Items.Count; i++)
            {
                PlanReadinessItem item = result.Items[i];
                if (item != null && item.Id == id) return item;
            }
            return null;
        }

        private static string VenueShortName(PlanReadinessResult result)
        {
            PlanReadinessItem item = FindReadinessItem(result, "venue");
            if (item == null || string.IsNullOrEmpty(item.Detail)) return "Venue";
            string detail = item.Detail;
            int dot = detail.IndexOf('·');
            if (dot > 0) detail = detail.Substring(0, dot);
            return detail.Trim();
        }

        /// <summary>"Tonight" istatistik çiplerinin metinleri: kişi, ciro aralığı, net aralık.</summary>
        public static void FormatEstimateChips(TonightEstimate estimate, out string guests,
            out string revenue, out string net)
        {
            if (estimate == null)
            {
                guests = "0 guests";
                revenue = "$0";
                net = "$0";
                return;
            }
            if (!estimate.HasActiveTables || estimate.Customers <= 0)
            {
                guests = "0 guests";
                revenue = "$0";
                net = "-" + HudTextFormatter.FormatCash(Mathf.Max(0, estimate.FixedExpenses));
                return;
            }
            guests = "~" + estimate.Customers + (estimate.Customers == 1 ? " guest" : " guests");
            revenue = CashRange(estimate.LowRevenue, estimate.HighRevenue, "-");
            // Alt uç eksiyse "-" ayırıcı eksi işaretiyle karışıyordu ("-$19-$92");
            // o durumda aralık "to" ile yazılır.
            net = CashRange(estimate.LowNet, estimate.HighNet, estimate.LowNet < 0 ? " to " : "-");
        }

        private void ApplyReadinessChips(PlanReadinessResult result, VenueInstanceState venue)
        {
            if (_readinessChips.Count == 0) return;
            int tier = venue != null ? Mathf.Max(1, (int)venue.Tier) : 1;
            for (int i = 0; i < _readinessChips.Count && i < ReadinessChipIds.Length; i++)
            {
                ReadinessChipRef chip = _readinessChips[i];
                if (chip == null) continue;
                string id = ReadinessChipIds[i];
                bool ok = ReadinessChipOk(id, result);
                string label = ReadinessChipLabel(id, result, tier);
                if (chip.Label != null)
                {
                    UiLookup.SetText(chip.Label, label);
                    chip.Label.color = PlanPanelSkin.ReadinessInk;
                }
                if (chip.Icon != null)
                {
                    chip.Icon.sprite = UiGameBits.Icon(ok
                        ? UiGameBits.UiGameIcon.Check
                        : UiGameBits.UiGameIcon.Warning);
                    chip.Icon.color = Color.white;
                }
                if (chip.Medal != null)
                {
                    chip.Medal.sprite = UiGameBits.Circle();
                    chip.Medal.color = UiA11y.SemanticColor(PlanPanelSkin.ReadinessMedalColor(ok));
                }
                if (chip.Background != null)
                {
                    if (chip.Background.sprite == null) PlanPanelSkin.ApplyRounded(chip.Background, 10);
                    chip.Background.color = PlanPanelSkin.ReadinessTileColor(ok);
                }
                if (chip.Outline != null) chip.Outline.enabled = false;
            }
        }

        private void ApplyEstimateChips(TonightEstimate estimate)
        {
            if (_statChips.Count < 3) return;
            string guests;
            string revenue;
            string net;
            FormatEstimateChips(estimate, out guests, out revenue, out net);
            SetStatChip(0, UiGameBits.UiGameIcon.Guests, guests);
            SetStatChip(1, UiGameBits.UiGameIcon.Revenue, revenue);
            SetStatChip(2, UiGameBits.UiGameIcon.Net, net);
        }

        private void SetStatChip(int index, UiGameBits.UiGameIcon icon, string value)
        {
            if (index < 0 || index >= _statChips.Count) return;
            StatChipRef chip = _statChips[index];
            if (chip == null) return;
            if (chip.Background != null)
            {
                if (chip.Background.sprite == null) PlanPanelSkin.ApplyRounded(chip.Background, 10);
                chip.Background.color = PlanPanelSkin.StatBackColor(index);
            }
            if (chip.Medal != null)
            {
                chip.Medal.sprite = UiGameBits.Circle();
                chip.Medal.color = PlanPanelSkin.StatMedalColor(index);
            }
            if (chip.Icon != null)
            {
                chip.Icon.sprite = UiGameBits.Icon(icon);
                chip.Icon.color = Color.white;
            }
            if (chip.Value != null)
            {
                UiLookup.SetText(chip.Value, value);
                chip.Value.color = PlanPanelSkin.InkNavy;
            }
            if (chip.Label != null)
            {
                UiLookup.SetText(chip.Label, PlanPanelSkin.StatLabel(index));
                chip.Label.color = PlanPanelSkin.StatLabelColor(index);
            }
        }

        /// <summary>
        /// Seçili eşya / yerleştirme bağlamı: küçük ikon + kısa metin + sağda altın
        /// çerçeveli durum çipi (SELECTED / PLACING / MOVING / PREVIEW).
        /// </summary>
        private void ApplyContextRow(PlacementModeController controller)
        {
            string text = IdleContextHint;
            string chip = "";
            UiGameBits.UiGameIcon icon = UiGameBits.UiGameIcon.Sparkle;
            if (controller != null && controller.Mode == PlacementInteractionMode.Buying
                && controller.PendingItem != null)
            {
                text = "Placing " + ItemDisplayName(controller.PendingItem);
                chip = "PLACING";
                icon = IconForCategory(controller.PendingItem.Category);
            }
            else if (controller != null && controller.Mode == PlacementInteractionMode.Moving
                && controller.SelectedPlacement != null)
            {
                text = "Moving " + controller.SelectedPlacementName();
                chip = "MOVING";
                icon = UiGameBits.UiGameIcon.Door;
            }
            else if (controller != null && controller.Mode == PlacementInteractionMode.Selected
                && controller.SelectedPlacement != null)
            {
                text = "Selected: " + controller.SelectedPlacementName();
                chip = "MOVE · ROTATE · SELL";
                icon = UiGameBits.UiGameIcon.Table;
            }
            else if (_roomRenderer != null && _roomRenderer.HasPreviewSelection)
            {
                text = _roomRenderer.SelectedPreviewHint;
                chip = "PREVIEW";
                icon = UiGameBits.UiGameIcon.Info;
            }
            if (_contextText != null)
            {
                UiLookup.SetText(_contextText, text);
                _contextText.color = PlanPanelSkin.ContextText;
            }
            if (_contextIcon != null)
            {
                _contextIcon.sprite = UiGameBits.Icon(icon);
                _contextIcon.color = chip.Length > 0
                    ? PlanPanelSkin.ContextText
                    : new Color(PlanPanelSkin.ContextText.r, PlanPanelSkin.ContextText.g,
                        PlanPanelSkin.ContextText.b, 0.82f);
            }
            bool showChip = chip.Length > 0;
            float chipWidth = showChip ? PlanPanelSkin.ContextChipWidth(chip) : 0f;
            if (_contextChip != null && _contextChip.activeSelf != showChip)
                _contextChip.SetActive(showChip);
            if (_contextChipRect != null && showChip)
            {
                _contextChipRect.sizeDelta = new Vector2(chipWidth, BuildCatalogRules.ContextChipHeight);
                _contextChipRect.anchoredPosition = new Vector2(
                    BuildCatalogRules.PanelInnerWidth - chipWidth - BuildCatalogRules.ContextChipRight,
                    -(BuildCatalogRules.ContextRowHeight - BuildCatalogRules.ContextChipHeight) * 0.5f);
            }
            if (_contextChipImage != null)
            {
                if (_contextChipImage.sprite == null) PlanPanelSkin.ApplyRounded(_contextChipImage, 10);
                _contextChipImage.color = PlanPanelSkin.ContextChip;
            }
            if (_contextChipLabel != null)
            {
                UiLookup.SetText(_contextChipLabel, chip);
                _contextChipLabel.color = PlanPanelSkin.ContextChipInk;
            }
            if (_contextTextRect != null)
            {
                _contextTextRect.sizeDelta = new Vector2(
                    PlanPanelSkin.ContextTextWidth(BuildCatalogRules.PanelInnerWidth, chipWidth,
                        BuildCatalogRules.ContextTextLeft), BuildCatalogRules.ContextRowHeight);
            }
        }

        private static string ItemDisplayName(ItemDefinitionData item)
        {
            if (item == null) return "";
            return string.IsNullOrEmpty(item.DisplayNameEn) ? item.Id : item.DisplayNameEn;
        }

        private static UiGameBits.UiGameIcon IconForCategory(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Game: return UiGameBits.UiGameIcon.Cards;
                case ItemCategory.Comfort: return UiGameBits.UiGameIcon.Chair;
                case ItemCategory.Decor:
                case ItemCategory.Entertainment: return UiGameBits.UiGameIcon.Plant;
                case ItemCategory.Security: return UiGameBits.UiGameIcon.Shield;
                case ItemCategory.Infrastructure: return UiGameBits.UiGameIcon.Building;
                case ItemCategory.Service: return UiGameBits.UiGameIcon.Staff;
                default: return UiGameBits.UiGameIcon.Sparkle;
            }
        }

        /// <summary>Kartın sağ üstündeki küçük tip rozeti (masa/bar/dekor/...).</summary>
        public static string ItemTypeBadge(ItemDefinitionData item)
        {
            if (item == null) return "";
            switch (item.Category)
            {
                case ItemCategory.Game:
                    return item.IsMachine ? "SLOT" : "TABLE";
                case ItemCategory.Comfort: return "COMFORT";
                case ItemCategory.Decor:
                case ItemCategory.Entertainment: return "DECOR";
                case ItemCategory.Security: return "SECURITY";
                case ItemCategory.Infrastructure: return "INFRA";
                case ItemCategory.Service: return "BAR";
                default: return "";
            }
        }


        private void BuildItemCards(GameState state, IContentCatalog catalog, VenueInstanceState venue,
            int venueTier, BuildCatalogTab tab)
        {
            BuildCatalogView view = _catalogView;
            if (view == null || catalog == null || catalog.Items == null) return;
            PlacementModeController controller = EnsurePlacementController();

            if (tab == BuildCatalogTab.Decor)
            {
                string themeLabel = "Theme: " + DecorThemeDisplayName(_selectedDecorTheme);
                Sprite themeArt = view.ResolveThemeArtSprite(_selectedDecorTheme);
                view.AddItemCard("DecorThemeCard", themeArt, "TH", themeLabel, "", "",
                    "Click to change decor theme", "DECOR", false, false, PastelDecor, delegate
                    {
                        AudioManager.Click();
                        _selectedDecorTheme = NextDecorTheme(_selectedDecorTheme);
                        if (_session != null) _session.RaiseStateChanged();
                    });
            }

            var items = catalog.Items;
            for (int i = 0; i < items.Count; i++)
            {
                ItemDefinitionData item = items[i];
                if (item == null || item.Category == ItemCategory.None) continue;
                if (!MatchesTab(item.Category, tab)) continue;
                ItemDefinitionData capturedItem = item;
                bool locked = PlacementLogic.IsTierLocked(item, venueTier);
                string displayName = string.IsNullOrEmpty(item.DisplayNameEn)
                    ? HumanizeEnumName(item.Id) : item.DisplayNameEn;
                int price = PlacementLogic.PriceFor(item, _selectedQuality, catalog.Balance);
                string priceText = HudTextFormatter.FormatCash(price);
                string upkeepText = item.NightlyUpkeep > 0
                    ? "-" + HudTextFormatter.FormatCash(item.NightlyUpkeep) + "/n" : "$0/n";
                string effect = EffectSummary(item);
                // UI-G3: rozet artık sağ üstte küçük tip etiketi (TABLE/SLOT/BAR/
                // DECOR/...); kilitliyse kilit ikonu + gereken basamak ("T2").
                string badge = ItemTypeBadge(item);
                string lockHint = locked ? PlanPanelSkin.LockHintFor(item.MinTier) : null;
                int cash = state != null && state.Resources != null ? state.Resources.Cash : 0;
                bool affordable = !locked && price <= cash;
                bool selected = controller != null && controller.Mode == PlacementInteractionMode.Buying
                    && controller.PendingItem != null && controller.PendingItem.Id == item.Id;
                Button card = view.AddItemCard("ItemCard_" + item.Id, view.ResolveItemSprite(item.Id),
                    Monogram(displayName), displayName, priceText, upkeepText, effect, badge, locked, selected,
                    CategoryPastel(item.Category), delegate
                    {
                        AudioManager.Click();
                        BeginPlacementFromCatalog(capturedItem);
                    }, affordable, lockHint);
                if (card != null && locked) card.interactable = false;
            }
        }

        private static bool MatchesTab(ItemCategory category, BuildCatalogTab tab)
        {
            return BuildCatalogRules.MatchesTab(category, tab);
        }

        private static Color CategoryPastel(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Comfort:
                case ItemCategory.Service:
                    return PastelComfort;
                case ItemCategory.Decor:
                case ItemCategory.Entertainment:
                    return PastelDecor;
                case ItemCategory.Security:
                    return PastelSecurity;
                case ItemCategory.Infrastructure:
                    return PastelInfrastructure;
                default:
                    return PastelNeutral;
            }
        }

        private static string EffectSummary(ItemDefinitionData item)
        {
            if (item == null) return "";
            var parts = new List<string>();
            if (item.Capacity != 0) parts.Add("+" + item.Capacity + " Cap");
            if (item.Attraction != 0) parts.Add(Signed(item.Attraction) + " Att");
            if (item.Comfort != 0) parts.Add(Signed(item.Comfort) + " Com");
            if (item.Security != 0) parts.Add(Signed(item.Security) + " Sec");
            if (item.Concealment != 0) parts.Add(Signed(item.Concealment) + " Con");
            if (parts.Count == 0) parts.Add(item.WidthCells + "x" + item.HeightCells);
            return string.Join("  ", parts.ToArray());
        }

        private static string RoomEffectSummary(RoomDefinitionData room)
        {
            if (room == null) return "";
            var parts = new List<string>();
            if (room.CapacityBonus != 0) parts.Add("+" + room.CapacityBonus + " Cap");
            if (room.AttractionBonus != 0) parts.Add(Signed(room.AttractionBonus) + " Att");
            if (room.ComfortBonus != 0) parts.Add(Signed(room.ComfortBonus) + " Com");
            if (room.SecurityBonus != 0) parts.Add(Signed(room.SecurityBonus) + " Sec");
            if (room.ConcealmentBonus != 0) parts.Add(Signed(room.ConcealmentBonus) + " Con");
            if (parts.Count == 0) parts.Add(room.GridWidth + "x" + room.GridHeight + " grid");
            return string.Join("  ", parts.ToArray());
        }

        private static string RenovationEffectSummary(RenovationDefinitionData renovation)
        {
            if (renovation == null) return "";
            var parts = new List<string>();
            if (renovation.AttractionBonus != 0) parts.Add(Signed(renovation.AttractionBonus) + " Att");
            if (renovation.ComfortBonus != 0) parts.Add(Signed(renovation.ComfortBonus) + " Com");
            if (renovation.ConcealmentBonus != 0) parts.Add(Signed(renovation.ConcealmentBonus) + " Con");
            if (parts.Count == 0) parts.Add("One-time upgrade");
            return string.Join("  ", parts.ToArray());
        }

        private static string Signed(int value)
        {
            return value > 0 ? "+" + value : value.ToString();
        }

        private static string Monogram(string text)
        {
            if (string.IsNullOrEmpty(text)) return "?";
            string[] words = text.Split(new[] { ' ', '-', '&', '/', '·' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 2)
            {
                return (char.ToUpperInvariant(words[0][0]).ToString()
                    + char.ToUpperInvariant(words[1][0])).ToUpperInvariant();
            }
            string single = words.Length == 1 ? words[0] : text;
            return single.Length >= 2 ? single.Substring(0, 2).ToUpperInvariant() : single.ToUpperInvariant();
        }

        // H-25: katalog tiklamasi artik otomatik yerlestirmez; secili
        // kaliteyle hayalet onizleme modunu acar (tikla=yerlestir, R=dondur,
        // Esc=iptal). Denetleyici yoksa (rebuild oncesi sahne) eski otomatik
        // yol yedek olarak kalir.
        private void BeginPlacementFromCatalog(ItemDefinitionData item)
        {
            if (item == null) return;
            PlacementModeController controller = EnsurePlacementController();
            if (controller == null)
            {
                BuyAndPlace(item);
                return;
            }
            GameState state = _session != null ? _session.State : null;
            RoomInstanceState room = state != null ? FirstRoom(state) : null;
            if (room == null)
            {
                Toast("No venue room yet — buy a venue on the city map first.");
                return;
            }
            ThemeKind themeArg = ThemeKind.None;
            if (item.Category != ItemCategory.Game)
            {
                themeArg = _selectedDecorTheme;
            }
            controller.BeginBuyPlacement(item, _selectedQuality, themeArg);
        }

        private void UpdateQualityButtonLabel()
        {
            if (_qualityButton == null) return;
            TextMeshProUGUI label = _qualityButton.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.text = "QUALITY: " + PlacementLogic.QualityDisplayName(_selectedQuality).ToUpperInvariant();
            }
        }

        // H-20 kapisi: mekânsizken ya da hic masa yokken gece acilmaz (liste
        // gerekceyi soyler); krupiye/cop uyarilari NightController'in mevcut
        // uyarisi gibi acilisi engellemez. Hayalet aktifken once iptal edilir.
        private void OnOpenNightClicked()
        {
            if (EnsurePlacementController() != null
                && (_placementController.Mode == PlacementInteractionMode.Buying
                    || _placementController.Mode == PlacementInteractionMode.Moving))
            {
                _placementController.CancelPlacement();
            }
            GameState state = _session != null ? _session.State : null;
            if (state != null && state.CurrentMode == NightMode.Venue)
            {
                VenueInstanceState venue = _session.GetActiveVenue();
                PlanReadinessResult readiness = PlanReadinessChecker.Evaluate(
                    state, venue, _session.Catalog);
                _lastReadiness = readiness;
                if (!readiness.CanOpenNight)
                {
                    PlanReadinessItem failure = readiness.FirstBlockingFailure();
                    Toast(failure != null
                        ? "Not ready: " + failure.Label + " — " + failure.Detail
                        : "Not ready to open the night yet.");
                    Refresh();
                    return;
                }
            }
            if (_nightController == null)
                _nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            if (_nightController != null) _nightController.OpenNight();
        }

        private void BuyAndPlace(ItemDefinitionData item)
        {
            if (item == null) return;
            if (EnsureBuildManager() == null)
            {
                Toast("Can't place items right now — try again.");
                return;
            }
            // Oda liste uretilirken degil tiklama aninda cozunur (bayat
            // referans / henuz mekân yokken sessiz donme yerine toast).
            GameState state = _session != null ? _session.State : null;
            RoomInstanceState room = state != null ? FirstRoom(state) : null;
            if (room == null)
            {
                Toast("No venue room yet — buy a venue on the city map first.");
                return;
            }
            for (int y = 0; y < room.GridHeight; y++)
            {
                for (int x = 0; x < room.GridWidth; x++)
                {
                    var probe = new ItemPlacementState();
                    probe.ItemDefinitionId = item.Id;
                    probe.GameKind = item.GameKind;
                    probe.GridX = x;
                    probe.GridY = y;
                    probe.WidthCells = item.WidthCells;
                    probe.HeightCells = item.HeightCells;
                    PlacementValidationResult check = _buildManager.ValidatePlacement(room, probe);
                    if (check != null && check.IsValid)
                    {
                        BuildOperationResult result;
                        if (item.Category == ItemCategory.Game)
                        {
                            result = _buildManager.TryBuyAndPlace(
                                room, item.Id, ItemQuality.Standard, x, y, 0);
                        }
                        else
                        {
                            // Tema onceligi: panelde secilen tema > odanin
                            // aktif temasi > esya taniminin temasi.
                            ThemeKind effectiveTheme = _selectedDecorTheme != ThemeKind.None
                                ? _selectedDecorTheme
                                : (room.ActiveTheme != ThemeKind.None ? room.ActiveTheme : item.Theme);
                            result = _buildManager.TryBuyAndPlace(
                                room, item.Id, ItemQuality.Standard, x, y, 0, effectiveTheme);
                        }
                        if (result != null && result.Success)
                        {
                            Toast(PlacementFeedback.Placed(item.DisplayNameEn,
                                PlacementLogic.QualityDisplayName(ItemQuality.Standard)));
                        }
                        else
                        {
                            Toast(PlacementFeedback.ForFailure(
                                result != null ? result.ReasonCode : "", item.DisplayNameEn, false));
                        }
                        if (_session != null) _session.RaiseStateChanged();
                        return;
                    }
                }
            }
            Toast("No free space for " + item.DisplayNameEn + " in the first room.");
        }

        private void BuildRoomCards(IContentCatalog catalog)
        {
            BuildCatalogView view = _catalogView;
            if (view == null || catalog == null || catalog.Rooms == null) return;
            var rooms = catalog.Rooms;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomDefinitionData room = rooms[i];
                if (room == null) continue;
                string roomId = room.Id;
                string title = RoomDisplayName(room);
                string rentText = room.NightlyRentIncrease > 0
                    ? "+" + HudTextFormatter.FormatCash(room.NightlyRentIncrease) + "/n" : "";
                view.AddRoomCard("RoomCard_" + roomId, null, Monogram(title), title,
                    HudTextFormatter.FormatCash(room.InstallCost), rentText, RoomEffectSummary(room),
                    "ROOM", false, PastelNeutral, delegate
                    {
                        AudioManager.Click();
                        if (EnsureBuildManager() == null) { Toast("Build manager is unavailable."); return; }
                        BuildOperationResult result = _buildManager.TryOpenRoom(roomId);
                        Toast(result != null && result.Success ? "Room opened." : "Could not open the room.");
                        if (_session != null) _session.RaiseStateChanged();
                    });
            }
        }

        private void BuildRenovationCards(GameState state, IContentCatalog catalog)
        {
            BuildCatalogView view = _catalogView;
            if (view == null || catalog == null || catalog.Renovations == null) return;
            RoomInstanceState room = FirstRoom(state);
            var renovations = catalog.Renovations;
            for (int i = 0; i < renovations.Count; i++)
            {
                RenovationDefinitionData renovation = renovations[i];
                if (renovation == null) continue;
                string renovationId = renovation.Id;
                string title = RenovationDisplayName(renovation);
                string price = renovation.Kind == RenovationKind.TrashCleanup
                    ? "Free" : HudTextFormatter.FormatCash(renovation.Cost);
                view.AddRenovationCard("RenovationCard_" + renovationId, null, Monogram(title), title,
                    price, "", RenovationEffectSummary(renovation),
                    "UPGRADE", false, PastelDecor, delegate
                    {
                        AudioManager.Click();
                        if (EnsureBuildManager() == null) { Toast("Build manager is unavailable."); return; }
                        if (room == null) { Toast("No room yet."); return; }
                        BuildOperationResult result = _buildManager.TryCompleteRenovation(room, renovationId);
                        Toast(result != null && result.Success ? "Renovation complete." : "Renovation not possible now.");
                        if (_session != null) _session.RaiseStateChanged();
                    });
            }
        }

        // H-14: harita kapısı GoalProgress'tedir (Plan fazı + aktif mekân +
        // bir üst basamak, D-13); taşınma kuralları CityMap/Relocation'dadır.
        private void OnCityMapClicked()
        {
            if (_session == null) _session = GameSession.Instance;
            GameState state = _session != null ? _session.State : null;
            string reason;
            if (!GoalProgress.CanOpenCityMapFromVenue(state, out reason))
            {
                Toast(reason);
                return;
            }
            SceneFlow.LoadCityMap();
        }

        private void OnCleanTrashClicked()
        {
            if (EnsureBuildManager() == null) { Toast("Build manager is unavailable."); return; }
            RoomInstanceState room = FirstRoomWithTrash(_session.State);
            if (room == null)
            {
                Toast("No trash piles to clean.");
                return;
            }
            GridCellState cell = room.BlockedCells[0];
            BuildOperationResult result = _buildManager.TryCleanTrashPile(room, cell.X, cell.Y);
            string message;
            if (result != null && result.Success) message = "Trash cleared.";
            else if (result != null && result.ReasonCode == "trash_not_found")
                message = "No trash piles to clean.";
            else message = "Could not clear the trash.";
            Toast(message);
            if (_session != null) _session.RaiseStateChanged();
        }

        private void BuildCandidateCards(GameState state, IContentCatalog catalog)
        {
            BuildCatalogView view = _catalogView;
            if (view == null) return;
            if (state.PendingCandidates != null)
            {
                var candidates = state.PendingCandidates;
                for (int i = 0; i < candidates.Count; i++)
                {
                    StaffCandidateState candidate = candidates[i];
                    if (candidate == null) continue;
                    string candidateId = candidate.CandidateId;
                    string title = candidate.DisplayName + " · " + candidate.RoleKind;
                    string meta = "Skill " + candidate.Skill + " · Loyalty " + candidate.Loyalty + " · Tap to hire";
                    view.AddCandidateCard("CandidateCard_" + candidateId, null,
                        Monogram(candidate.DisplayName), title,
                        HudTextFormatter.FormatCash(candidate.WagePerNight) + "/night", "", meta,
                        "CANDIDATE", false, PastelStaff, delegate
                        {
                            AudioManager.Click();
                            if (_staffManager == null)
                                _staffManager = FindAnyObjectByType<StaffManager>(FindObjectsInactive.Include);
                            if (_session == null) _session = GameSession.Instance;
                            VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
                            string venueId = venue != null ? venue.InstanceId : "";
                            bool hired = _staffManager != null && _staffManager.HireCandidate(candidateId, venueId, "");
                            Toast(hired ? "Hired." : "Could not hire this candidate.");
                            if (_session != null) _session.RaiseStateChanged();
                        });
                }
            }
            RebuildDealerAssignmentCards(state);
        }

        // BUG-R3-01 (c): her krupiye gerektiren masanin yaninda mevcut
        // krupiye ve "Assign dealer" karti. Tiklama, boştaki krupiyeler
        // arasinda siradakini atar (StaffManager.CycleDealerAssignment).
        private void RebuildDealerAssignmentCards(GameState state)
        {
            BuildCatalogView view = _catalogView;
            if (view == null || state == null) return;
            VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
            if (venue == null || venue.Rooms == null) return;
            IContentCatalog catalog = _session.Catalog;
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
                    string tableName = placement.GameKind.ToString();
                    ItemDefinitionData item;
                    if (catalog != null && catalog.TryGetItem(placement.ItemDefinitionId, out item)
                        && item != null && !string.IsNullOrEmpty(item.DisplayNameEn))
                    {
                        tableName = item.DisplayNameEn;
                    }
                    string dealerName = dealer != null ? dealer.DisplayName : "No dealer";
                    string title = tableName + " · " + dealerName;
                    view.AddCandidateCard("DealerAssignCard_" + placementId, null, "DL", title, "", "",
                        "Click to cycle dealer", "DEALER", false, PastelSecurity, delegate
                        {
                            AudioManager.Click();
                            if (_staffManager == null)
                                _staffManager = FindAnyObjectByType<StaffManager>(FindObjectsInactive.Include);
                            bool ok = _staffManager != null
                                ? _staffManager.CycleDealerAssignment(placementId)
                                : StaffManager.CycleDealerAssignment(state, placementId);
                            Toast(ok ? "Dealer assigned." : "No idle dealer to assign.");
                            if (_session != null) _session.RaiseStateChanged();
                        });
                }
            }
        }

        private void OnRefreshCandidatesClicked()
        {
            // Bootstrap bağı kaçırmışsa (bkz. BUG-08) tıklamada tembel çöz:
            // sessiz hiçlik yerine ya adaylar gelir ya da neden toast'lanır.
            if (_session == null) _session = GameSession.Instance;
            if (_staffManager == null)
                _staffManager = FindAnyObjectByType<StaffManager>(FindObjectsInactive.Include);
            if (_nightController == null)
                _nightController = FindAnyObjectByType<NightController>(FindObjectsInactive.Include);
            if (_staffManager == null || _nightController == null || _session == null) return;
            int count = 3;
            if (_session.Catalog != null && _session.Catalog.Balance != null)
            {
                count = _session.Catalog.Balance.CandidateCountDefault;
            }
            var generated = _staffManager.RefreshCandidates(_nightController.CreateNightRng(), count);
            if (generated == null || generated.Count == 0)
            {
                // Sokak fazi / aktif mekân yokken uretim bilerek boştur (ARCH §3.5-1).
                Toast("No candidates available right now.");
            }
            if (_session != null) _session.RaiseStateChanged();
        }

        private string StaffSummary(GameState state)
        {
            int onLeave = 0;
            var builder = new System.Text.StringBuilder();
            builder.Append("Staff on the floor: ").Append(state.Staff.Count);
            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState member = state.Staff[i];
                if (member.IsOnLeaveTonight) onLeave++;
            }
            builder.Append(" (").Append(onLeave).Append(" on leave tonight)");
            if (state.Staff.Count > 0)
            {
                builder.Append(" — ");
                for (int i = 0; i < state.Staff.Count; i++)
                {
                    StaffMemberState member = state.Staff[i];
                    if (i > 0) builder.Append(", ");
                    builder.Append(member.DisplayName).Append(" (").Append(member.RoleKind).Append(")");
                }
            }
            return builder.ToString();
        }

        private string CreditSummary(GameState state, IContentCatalog catalog)
        {
            int active = 0;
            int owed = 0;
            for (int i = 0; i < state.Debts.Count; i++)
            {
                if (state.Debts[i].Status == DebtStatus.Active)
                {
                    active++;
                    owed += state.Debts[i].RemainingPrincipal;
                }
            }
            int limit = _debtManager != null && catalog != null
                ? _debtManager.GetCreditLimit(state, catalog)
                : state.Secondary.CreditLimit;
            return "Credit score " + state.Secondary.CreditScore
                + " · limit " + HudTextFormatter.FormatCash(limit)
                + " · active loans " + active
                + (active > 0 ? " · owed " + HudTextFormatter.FormatCash(owed) : "");
        }

        private string BribeSummary(GameState state, IContentCatalog catalog)
        {
            int cost = BribeStepCost(catalog);
            return "Commissioner relation " + Mathf.RoundToInt(state.Secondary.CommissionerRelation) + "/100"
                + " · bribe step " + HudTextFormatter.FormatCash(cost)
                + " · paid tonight " + HudTextFormatter.FormatCash(state.TonightPlan.BribePaidTonight);
        }

        private int BribeStepCost(IContentCatalog catalog)
        {
            if (catalog == null || catalog.Balance == null) return 200;
            return catalog.Balance.BribeCashPerHeatReductionPoint
                * Math.Max(1, (int)catalog.Balance.BribeHeatReductionPerStep);
        }

        private void TakeLoan(DebtSource source)
        {
            if (_debtManager == null || _session == null || _session.State == null) return;
            int amount = ParseAmount();
            string reason;
            bool ok = source == DebtSource.Bank
                ? _debtManager.TryTakeBankLoan(_session.State, _session.Catalog, amount, out reason)
                : _debtManager.TryTakeLoanShark(_session.State, _session.Catalog, amount, out reason);
            Toast(ok ? "Loan approved: " + HudTextFormatter.FormatCash(amount)
                : PlayerErrorMessages.LoanFailure(reason));
            if (_session != null) _session.RaiseStateChanged();
        }

        private void PayBribe()
        {
            GameState state = _session != null ? _session.State : null;
            if (state == null || _session.ResourceEffects == null) return;
            int cost = BribeStepCost(_session.Catalog);
            if (state.Resources.Cash < cost)
            {
                Toast("Not enough cash for a bribe step.");
                return;
            }
            _session.ResourceEffects.ApplyDelta(state, ResourceKind.Cash, -cost);
            _session.ResourceEffects.ApplyDelta(state, ResourceKind.CommissionerRelation, 2f);
            state.TonightPlan.BribePaidTonight += cost;
            Toast("Bribe paid. The commissioner remembers tonight.");
            _session.RaiseStateChanged();
        }

        private int ParseAmount()
        {
            if (_loanAmountInput == null) return 500;
            int amount;
            if (!int.TryParse(_loanAmountInput.text, out amount) || amount <= 0) return 500;
            return amount;
        }

        private RoomInstanceState FirstRoom(GameState state)
        {
            VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
            if (venue == null || venue.Rooms.Count == 0) return null;
            return venue.Rooms[0];
        }

        /// <summary>
        /// RB18-01 / FP-0: hazırlık çöp sayımı tüm odaları kapsar; temizleme
        /// eylemi de ilk odada yığın yoksa çöpü olan ilk odayı temizler.
        /// </summary>
        private RoomInstanceState FirstRoomWithTrash(GameState state)
        {
            VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
            if (venue == null || venue.Rooms == null) return null;
            for (int i = 0; i < venue.Rooms.Count; i++)
            {
                RoomInstanceState room = venue.Rooms[i];
                if (room != null && room.BlockedCells != null && room.BlockedCells.Count > 0) return room;
            }
            return null;
        }

        // BUG-R3-05: enum adi (MainHall/FrontParavan/...) butona oldugu gibi
        // yaziliyordu. Oda tanimi goruntu adini oncelikli kullanir; bilinen
        // turler okunakli karsiliklariyla eslenir, gerisi PascalCase bolunur.
        private static string RoomDisplayName(RoomDefinitionData room)
        {
            if (room == null) return "";
            switch (room.Kind)
            {
                case RoomKind.MainHall: return "Main Hall";
                case RoomKind.FrontParavan: return "Front (Cover Business)";
                case RoomKind.ToiletCloakroom: return "Toilet & Cloakroom";
            }
            if (!string.IsNullOrEmpty(room.DisplayNameEn)) return room.DisplayNameEn;
            return HumanizeEnumName(room.Kind.ToString());
        }

        private static string RenovationDisplayName(RenovationDefinitionData renovation)
        {
            if (renovation == null) return "";
            if (!string.IsNullOrEmpty(renovation.DisplayNameEn)) return renovation.DisplayNameEn;
            return HumanizeEnumName(renovation.Kind.ToString());
        }

        // Tema dugmesi dongusu: otomatik -> kahvehane -> neon kulup ->
        // retro Las Vegas -> saray lüksü -> otomatik.
        private static ThemeKind NextDecorTheme(ThemeKind theme)
        {
            switch (theme)
            {
                case ThemeKind.None: return ThemeKind.Coffeehouse;
                case ThemeKind.Coffeehouse: return ThemeKind.NeonClub;
                case ThemeKind.NeonClub: return ThemeKind.RetroLasVegas;
                case ThemeKind.RetroLasVegas: return ThemeKind.PalaceLuxury;
                default: return ThemeKind.None;
            }
        }

        private static string DecorThemeDisplayName(ThemeKind theme)
        {
            switch (theme)
            {
                case ThemeKind.Coffeehouse: return "Coffeehouse";
                case ThemeKind.NeonClub: return "Neon Club";
                case ThemeKind.RetroLasVegas: return "Retro Las Vegas";
                case ThemeKind.PalaceLuxury: return "Palace Luxury";
                default: return "Automatic";
            }
        }

        // "TrashCleanup" -> "Trash Cleanup", "VIPRoom" -> "VIP Room".
        private static string HumanizeEnumName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            var builder = new System.Text.StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (i > 0 && char.IsUpper(c))
                {
                    char prev = name[i - 1];
                    bool nextIsLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
                    if (char.IsLower(prev) || char.IsDigit(prev) || (char.IsUpper(prev) && nextIsLower))
                    {
                        builder.Append(' ');
                    }
                }
                builder.Append(c);
            }
            return builder.ToString();
        }

        // ---------------------------------------------------------------- FIX-7 kompakt metinler

        private const string FailColorOpen = "<color=#8E2A26>";
        private const string FailColorClose = "</color>";

        /// <summary>
        /// 16 px durum kartı için 2 sütunlu kompakt hazırlık listesi (sol: mekân,
        /// masa, krupiye; sağ: çöp, tadilat/güç). Mantık PlanReadinessChecker'ın
        /// sonucundan gelir; yalnızca sunum kısaltılır. Başarısız satırlar kırmızıdır.
        /// </summary>
        public static void FormatCompactChecklist(PlanReadinessResult result, out string left, out string right)
        {
            left = "";
            right = "";
            if (result == null || result.Items == null || result.Items.Count == 0)
            {
                left = FailColorOpen + "[!] No venue yet" + FailColorClose;
                return;
            }
            var leftLines = new List<string>();
            var rightLines = new List<string>();
            for (int i = 0; i < result.Items.Count; i++)
            {
                PlanReadinessItem item = result.Items[i];
                if (item == null) continue;
                string line = CompactReadinessLine(result, item);
                if (!item.IsOk) line = FailColorOpen + line + FailColorClose;
                if (leftLines.Count < 3) leftLines.Add(line);
                else rightLines.Add(line);
            }
            left = string.Join("\n", leftLines.ToArray());
            right = string.Join("\n", rightLines.ToArray());
        }

        private static string CompactReadinessLine(PlanReadinessResult result, PlanReadinessItem item)
        {
            string prefix = item.IsOk ? "[OK] " : "[!] ";
            switch (item.Id)
            {
                case "venue":
                    if (!item.IsOk) return prefix + "No venue yet";
                    {
                        string detail = item.Detail == null ? "" : item.Detail.Trim();
                        return detail.Length > 0 && detail.Length <= 24 ? prefix + detail : prefix + "Venue ready";
                    }
                case "tables":
                    if (result.HasActiveTable)
                        return prefix + "Tables: " + result.ActiveTableCount + " active";
                    return result.HasPlacedTable ? prefix + "Table closed (dealer)" : prefix + "No table placed";
                case "dealers":
                    if (!item.IsOk)
                        return prefix + result.MissingDealerCount
                            + (result.MissingDealerCount == 1 ? " table needs dealer" : " tables need dealer");
                    return result.DealerRequiredCount > 0 ? prefix + "Dealers staffed" : prefix + "No dealer needed";
                case "trash":
                    if (item.IsOk) return prefix + "Trash cleared";
                    return prefix + result.TrashPileCount
                        + (result.TrashPileCount == 1 ? " pile to clean" : " piles to clean");
                case "renovation":
                    if (!item.IsOk) return prefix + "Power limit reached";
                    if (result.CompletedRenovationCount <= 0) return prefix + "Renovation optional";
                    return prefix + result.CompletedRenovationCount
                        + (result.CompletedRenovationCount == 1 ? " renovation done" : " renovations done");
                default:
                    return prefix + item.Label;
            }
        }

        /// <summary>Bu gece tahmini — 16 px tek satır: müşteri, ciro aralığı, net aralık (okunur, kısa).</summary>
        public static string FormatCompactEstimate(TonightEstimate estimate)
        {
            if (estimate == null) return "Tonight: no estimate yet.";
            if (!estimate.HasActiveTables || estimate.Customers <= 0)
            {
                return "Tonight: no active table · fixed " + HudTextFormatter.FormatCash(estimate.FixedExpenses);
            }
            return "Tonight: ~" + estimate.Customers + " guests · "
                + CashRange(estimate.LowRevenue, estimate.HighRevenue, "-")
                + " · net " + CashRange(estimate.LowNet, estimate.HighNet, " to ");
        }

        private static string CashRange(int low, int high, string separator)
        {
            if (low == high) return HudTextFormatter.FormatCash(low);
            return HudTextFormatter.FormatCash(low) + separator + HudTextFormatter.FormatCash(high);
        }

        /// <summary>
        /// HCI18-19: durum kartı başlığı. Hazır değilken ilk engelleyici maddenin
        /// kısa, eylem odaklı nedenini yazar; başlık "READY TO OPEN?" sorusuyla
        /// çelişmez. OPEN NIGHT butonu bu durumda pasiftir.
        /// </summary>
        public static string FormatReadinessHeading(PlanReadinessResult result)
        {
            if (result == null) return "NOT READY · Check the venue";
            if (result.CanOpenNight) return "READY TO OPEN?";
            string reason = ReadinessBlockedReason(result);
            return string.IsNullOrEmpty(reason) ? "NOT READY TO OPEN" : "NOT READY · " + reason;
        }

        /// <summary>Hazırlık eksikken gösterilen kısa engel nedeni (durum kartı başlığı/tooltip).</summary>
        public static string ReadinessBlockedReason(PlanReadinessResult result)
        {
            if (result == null) return "";
            for (int i = 0; i < result.Items.Count; i++)
            {
                PlanReadinessItem item = result.Items[i];
                if (item == null || item.IsOk) continue;
                switch (item.Id)
                {
                    case "venue": return "Buy a venue first";
                    case "tables": return "Place a table first";
                    case "dealers": return "Assign a dealer first";
                    case "trash": return "Clean the trash first";
                    case "renovation": return "Add electricity first";
                    default: return string.IsNullOrEmpty(item.Label) ? "Finish preparation" : item.Label;
                }
            }
            if (!result.HasVenue) return "Buy a venue first";
            if (!result.HasPlacedTable) return "Place a table first";
            if (!result.HasActiveTable) return "Assign a dealer first";
            return "";
        }

        /// <summary>
        /// HCI18-20 + BAL18-08: gelir ile net arasındaki farkın görünür dökümü. Yalnız
        /// TonightEstimate'in mevcut alanlarını biçimler (hesap/denge değiştirmez):
        /// Rent + Wages + Electricity + Agreements == FixedExpenses. Dört kalem de
        /// (sıfır olsa bile) görünür; böylece "ITEM UPKEEP" etiketiyle karışmaz.
        /// </summary>
        public static string FormatFixedCostsBreakdown(TonightEstimate estimate)
        {
            if (estimate == null) return "";
            return "Rent " + HudTextFormatter.FormatCash(Mathf.Max(0, estimate.Rent))
                + " + Wages " + HudTextFormatter.FormatCash(Mathf.Max(0, estimate.Wages))
                + " + Electricity " + HudTextFormatter.FormatCash(Mathf.Max(0, estimate.Electricity))
                + " + Agreements " + HudTextFormatter.FormatCash(Mathf.Max(0, estimate.Agreements))
                + " = " + HudTextFormatter.FormatCash(Mathf.Max(0, estimate.FixedExpenses)) + "/night";
        }

        /// <summary>Alt bar etiketi yalnız eşya işletme giderini kapsar (kira/maaş hariç).</summary>
        public const string ItemUpkeepLabel = "ITEM UPKEEP ONLY";

        private string CompactHintText()
        {
            PlacementModeController controller = _placementController;
            if (controller == null) return IdleContextHint;
            if (controller.Mode == PlacementInteractionMode.Buying && controller.PendingItem != null)
            {
                string name = !string.IsNullOrEmpty(controller.PendingItem.DisplayNameEn)
                    ? controller.PendingItem.DisplayNameEn : controller.PendingItem.Id;
                return "Placing " + name + " · click a cell to place";
            }
            if (controller.Mode == PlacementInteractionMode.Moving && controller.SelectedPlacement != null)
            {
                return "Moving " + controller.SelectedPlacementName() + " · click a cell to drop";
            }
            if (controller.Mode == PlacementInteractionMode.Selected && controller.SelectedPlacement != null)
            {
                return "Selected: " + controller.SelectedPlacementName() + " · Move / Rotate / Sell";
            }
            if (_roomRenderer != null && _roomRenderer.HasPreviewSelection)
            {
                // Salt onizleme: Move/Delete kapali; satin alip yerlestirince onizleme kalkar.
                return _roomRenderer.SelectedPreviewHint;
            }
            return IdleContextHint;
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }

        // ---------------------------------------------------------------- C1 katlanma / yan sekme kurulumu

        /// <summary>
        /// C1: başlık çubuğu daraltma düğmesi (»), ince dikey yan sekme (PLAN
        /// yazısı + OPEN NIGHT) ve olay bağlantılarını idempotent kurar. Prefab
        /// eski sürümden geliyorsa (yeni düğmeler yoksa) runtime'da üretir.
        /// </summary>
        private void EnsureCollapseChrome()
        {
            EnsurePanelVisuals();
            EnsureHeaderCollapseButton();
            EnsureSideTab();
        }

        private void EnsurePanelVisuals()
        {
            if (_panelObject == null)
            {
                Transform panel = transform.Find("PlanPanel");
                _panelObject = panel != null ? panel.gameObject : null;
            }
            if (_panelObject == null) return;
            if (_panelRect == null) _panelRect = _panelObject.GetComponent<RectTransform>();
            if (_panelCanvasGroup == null)
            {
                _panelCanvasGroup = _panelObject.GetComponent<CanvasGroup>();
                if (_panelCanvasGroup == null) _panelCanvasGroup = _panelObject.AddComponent<CanvasGroup>();
            }
            if (_panelRect != null && !_panelPositionCaptured)
            {
                _panelBasePosition = _panelRect.anchoredPosition;
                _panelPositionCaptured = true;
            }
        }

        private void EnsureHeaderCollapseButton()
        {
            Transform existing = UiLookup.FindChild(transform, "PlanPanel/PlanCollapseButton");
            if (existing == null)
            {
                Transform closeT = UiLookup.FindChild(transform, "PlanPanel/PlanCloseButton");
                if (closeT != null)
                {
                    // Eski prefabda daraltma düğmesi yok: kapatma kapsülünü klonla,
                    // başlıkta soluna yerleştir ve «» etiketiyle daraltmaya bağla.
                    GameObject clone = Instantiate(closeT.gameObject, closeT.parent);
                    clone.name = "PlanCollapseButton";
                    var cloneRect = clone.GetComponent<RectTransform>();
                    var closeRect = closeT.GetComponent<RectTransform>();
                    if (cloneRect != null && closeRect != null)
                    {
                        cloneRect.anchorMin = closeRect.anchorMin;
                        cloneRect.anchorMax = closeRect.anchorMax;
                        cloneRect.pivot = closeRect.pivot;
                        cloneRect.sizeDelta = closeRect.sizeDelta;
                        cloneRect.anchoredPosition = closeRect.anchoredPosition
                            + new Vector2(-(closeRect.sizeDelta.x + 8f), 0f);
                    }
                    TextMeshProUGUI label = clone.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (label != null)
                    {
                        label.text = "»";
                        UiFontRegistry.ApplyBold(label);
                    }
                    existing = clone.transform;
                }
            }
            if (existing == null) return;
            _planCollapseButton = existing.GetComponent<Button>();
            if (_planCollapseButton == null) return;
            _planCollapseButton.onClick.RemoveAllListeners();
            _planCollapseButton.onClick.AddListener(OnPlanCollapseClicked);
            if (_planCollapseButton.navigation.mode == Navigation.Mode.None)
            {
                Navigation nav = _planCollapseButton.navigation;
                nav.mode = Navigation.Mode.Automatic;
                _planCollapseButton.navigation = nav;
            }
        }

        private void EnsureSideTab()
        {
            if (_sideTabObject == null)
            {
                Transform tab = transform.Find("PlanSideTab");
                if (tab == null) tab = BuildSideTabRuntime();
                if (tab == null) return;
                _sideTabObject = tab.gameObject;
                _sideTabRect = tab as RectTransform;
                _sideTabCanvasGroup = _sideTabObject.GetComponent<CanvasGroup>();
                if (_sideTabCanvasGroup == null)
                    _sideTabCanvasGroup = _sideTabObject.AddComponent<CanvasGroup>();
                if (_sideTabRect != null && !_sideTabPositionCaptured)
                {
                    _sideTabBasePosition = _sideTabRect.anchoredPosition;
                    _sideTabPositionCaptured = true;
                }
            }
            if (_sideTabButton == null && _sideTabObject != null)
                _sideTabButton = _sideTabObject.GetComponent<Button>();
            if (_sideTabButton != null)
            {
                _sideTabButton.onClick.RemoveAllListeners();
                _sideTabButton.onClick.AddListener(OnSideTabClicked);
                if (_sideTabButton.navigation.mode == Navigation.Mode.None)
                {
                    Navigation nav = _sideTabButton.navigation;
                    nav.mode = Navigation.Mode.Automatic;
                    _sideTabButton.navigation = nav;
                }
            }
            if (_sideOpenNightButton == null && _sideTabObject != null)
            {
                Transform openT = _sideTabObject.transform.Find("OpenNightButton");
                if (openT != null) _sideOpenNightButton = openT.GetComponent<Button>();
            }
            if (_sideOpenNightButton != null)
            {
                _sideOpenNightButton.onClick.RemoveAllListeners();
                _sideOpenNightButton.onClick.AddListener(OnSideOpenNightClicked);
            }
        }

        private Transform BuildSideTabRuntime()
        {
            var tabObj = new GameObject("PlanSideTab", typeof(RectTransform), typeof(Image),
                typeof(Button), typeof(CanvasGroup));
            tabObj.transform.SetParent(transform, false);
            var rect = tabObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-PlanPanelSkin.SideTabRightInset, 0f);
            rect.sizeDelta = new Vector2(PlanPanelSkin.SideTabWidth, PlanPanelSkin.SideTabHeight);

            var image = tabObj.GetComponent<Image>();
            image.sprite = UiGameBits.Rounded(18);
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
            image.color = PlanPanelSkin.PaperColor;
            image.raycastTarget = true;
            var outline = tabObj.AddComponent<Outline>();
            outline.effectColor = PlanPanelSkin.GoldBorder;
            outline.effectDistance = new Vector2(2f, -2f);
            var shadow = tabObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.07f, 0.11f, 0.17f, 0.22f);
            shadow.effectDistance = new Vector2(-2f, -2f);
            shadow.useGraphicAlpha = true;

            var button = tabObj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.04f, 1.04f, 1.04f, 1f),
                pressedColor = new Color(0.94f, 0.94f, 0.94f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.72f, 0.72f, 0.70f, 0.80f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };

            var labelObj = new GameObject("Label", typeof(RectTransform));
            labelObj.transform.SetParent(tabObj.transform, false);
            var labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.offsetMin = new Vector2(2f,
                PlanPanelSkin.SideTabOpenHeight + PlanPanelSkin.SideTabOpenBottom + 4f);
            labelRect.offsetMax = new Vector2(-2f, -PlanPanelSkin.SideTabLabelTop);
            var label = labelObj.AddComponent<TextMeshProUGUI>();
            UiFontRegistry.ApplyBold(label);
            label.text = "P\nL\nA\nN";
            label.fontSize = 24f;
            label.fontSizeMax = 24f;
            label.fontSizeMin = 24f;
            label.enableAutoSizing = false;
            label.alignment = TextAlignmentOptions.Center;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.color = PlanPanelSkin.InkNavy;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;

            var openObj = new GameObject("OpenNightButton", typeof(RectTransform), typeof(Image),
                typeof(Button));
            openObj.transform.SetParent(tabObj.transform, false);
            var openRect = openObj.GetComponent<RectTransform>();
            openRect.anchorMin = new Vector2(0.5f, 0f);
            openRect.anchorMax = new Vector2(0.5f, 0f);
            openRect.pivot = new Vector2(0.5f, 0f);
            openRect.anchoredPosition = new Vector2(0f, PlanPanelSkin.SideTabOpenBottom);
            openRect.sizeDelta = new Vector2(PlanPanelSkin.SideTabOpenWidth, PlanPanelSkin.SideTabOpenHeight);
            var openImage = openObj.GetComponent<Image>();
            openImage.sprite = UiGameBits.Rounded(12);
            openImage.type = Image.Type.Sliced;
            openImage.preserveAspect = false;
            openImage.color = PlanPanelSkin.Gold;
            openImage.raycastTarget = true;
            var openButton = openObj.GetComponent<Button>();
            openButton.targetGraphic = openImage;
            openButton.transition = Selectable.Transition.ColorTint;
            openButton.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.04f, 1.04f, 1.04f, 1f),
                pressedColor = new Color(0.94f, 0.94f, 0.94f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.58f, 0.60f, 0.58f, 0.55f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };

            var openLabelObj = new GameObject("Label", typeof(RectTransform));
            openLabelObj.transform.SetParent(openObj.transform, false);
            var openLabelRect = openLabelObj.GetComponent<RectTransform>();
            openLabelRect.anchorMin = Vector2.zero;
            openLabelRect.anchorMax = Vector2.one;
            openLabelRect.offsetMin = new Vector2(2f, 2f);
            openLabelRect.offsetMax = new Vector2(-2f, -2f);
            var openLabel = openLabelObj.AddComponent<TextMeshProUGUI>();
            UiFontRegistry.ApplyBold(openLabel);
            openLabel.text = "OPEN\nNIGHT";
            openLabel.fontSize = 15f;
            openLabel.fontSizeMax = 15f;
            openLabel.fontSizeMin = 13f;
            openLabel.enableAutoSizing = true;
            openLabel.alignment = TextAlignmentOptions.Center;
            openLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            openLabel.color = PlanPanelSkin.OpenNightInk;
            openLabel.textWrappingMode = TextWrappingModes.NoWrap;
            openLabel.raycastTarget = false;
            return tabObj.transform;
        }

        private void Resolve()
        {
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _buildSummaryText = UiLookup.FindText(transform, "BuildSummaryText");
            _readinessText = UiLookup.FindText(transform, "ReadinessText");
            _readinessText2 = UiLookup.FindText(transform, "ReadinessText2");
            _estimateText = UiLookup.FindText(transform, "TonightEstimateText");
            _placementHintText = UiLookup.FindText(transform, "PlacementHintText");
            _readinessHeading = UiLookup.FindText(transform, "ReadinessHeading");
            _fixedCostsText = UiLookup.FindText(transform, "FixedCostsText");
            _staffSummaryText = UiLookup.FindText(transform, "StaffSummaryText");
            _creditText = UiLookup.FindText(transform, "CreditText");
            _bribeText = UiLookup.FindText(transform, "BribeText");
            _loanAmountInput = UiLookup.FindInput(transform, "LoanAmountInput");
            _cancelPlacementButton = UiLookup.FindComponent<Button>(transform, "CancelPlacementButton");
            _qualityButton = UiLookup.FindComponent<Button>(transform, "QualityButton");
            ResolveGameChips();
            TextMeshProUGUI[] texts = GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null && texts[i].font == null) UiFontRegistry.ApplyBody(texts[i]);
            }
            ConfigurePlanButtons();
            EnsureCollapseChrome();
        }

        /// <summary>UI-G3: hazırlık rozetleri, istatistik çipleri ve bağlam satırı.</summary>
        private void ResolveGameChips()
        {
            Transform medalIcon = UiLookup.FindChild(transform, "PlanPanel/PlanMedal/PlanMedalIcon");
            if (medalIcon != null)
            {
                Image medalImage = medalIcon.GetComponent<Image>();
                if (medalImage != null)
                {
                    medalImage.sprite = UiGameBits.Icon(UiGameBits.UiGameIcon.Sparkle);
                    medalImage.color = PlanPanelSkin.Gold;
                }
            }
            _readinessChips.Clear();
            for (int i = 0; i < BuildCatalogRules.ReadinessChipCount; i++)
            {
                Transform chip = UiLookup.FindChild(transform,
                    "PlanPanel/StatusCard/ReadinessChip" + (i + 1));
                var entry = new ReadinessChipRef();
                if (chip != null)
                {
                    entry.Background = chip.GetComponent<Image>();
                    entry.Outline = chip.GetComponent<Outline>();
                    entry.Medal = UiLookup.FindImage(chip, "ChipMedal");
                    entry.Icon = UiLookup.FindImage(chip, "ChipIcon");
                    entry.Label = UiLookup.FindText(chip, "ChipLabel");
                }
                _readinessChips.Add(entry);
            }
            _statChips.Clear();
            for (int i = 0; i < BuildCatalogRules.StatChipCount; i++)
            {
                Transform chip = UiLookup.FindChild(transform, "PlanPanel/StatusCard/StatChip" + (i + 1));
                var entry = new StatChipRef();
                if (chip != null)
                {
                    entry.Background = chip.GetComponent<Image>();
                    entry.Medal = UiLookup.FindImage(chip, "ChipMedal");
                    entry.Icon = UiLookup.FindImage(chip, "ChipIcon");
                    entry.Value = UiLookup.FindText(chip, "ChipValue");
                    entry.Label = UiLookup.FindText(chip, "ChipLabel");
                }
                _statChips.Add(entry);
            }
            Transform context = UiLookup.FindChild(transform, "PlanPanel/StatusCard/ContextRow");
            _contextRowImage = context != null ? context.GetComponent<Image>() : null;
            if (_contextRowImage != null)
            {
                _contextRowImage.sprite = UiGameBits.Rounded(13);
                _contextRowImage.type = Image.Type.Sliced;
                _contextRowImage.color = PlanPanelSkin.ContextStrip;
            }
            _contextIcon = context != null ? UiLookup.FindImage(context, "ContextIcon") : null;
            _contextText = context != null ? UiLookup.FindText(context, "ContextText") : null;
            _contextTextRect = _contextText != null ? _contextText.rectTransform : null;
            Transform chipRoot = context != null ? UiLookup.FindChild(context, "ContextChip") : null;
            _contextChip = chipRoot != null ? chipRoot.gameObject : null;
            _contextChipRect = chipRoot as RectTransform;
            _contextChipImage = chipRoot != null ? chipRoot.GetComponent<Image>() : null;
            if (_contextChipImage != null)
            {
                _contextChipImage.sprite = UiGameBits.Rounded(10);
                _contextChipImage.type = Image.Type.Sliced;
                _contextChipImage.color = PlanPanelSkin.ContextChip;
            }
            _contextChipLabel = chipRoot != null ? UiLookup.FindText(chipRoot, "Label") : null;
            if (_contextChipLabel != null) _contextChipLabel.color = PlanPanelSkin.ContextChipInk;
        }

        /// <summary>OPEN NIGHT hover'da 2 px kalkar ve basınca hafif pop yapar.</summary>
        private void ConfigurePlanButtons()
        {
            if (_openNightButton != null)
            {
                var lift = _openNightButton.GetComponent<UiCardLift>();
                if (lift == null) lift = _openNightButton.gameObject.AddComponent<UiCardLift>();
                lift.Configure(2f, false);
                lift.ConfigureHover(null, Color.white, 0.97f);
            }
        }
    }
}
