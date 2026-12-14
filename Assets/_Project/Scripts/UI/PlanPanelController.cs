using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Plan fazı paneli: eşya kataloğu/yerleştirme (WP4 BuildManager üzerinden),
    /// 3 adaydan personel işe alma (WP5 StaffManager), tadilat + çöp temizliği,
    /// borç/kredi (WP7 DebtManager) ve rüşvet kararı. Hiçbir hesabı kendisi
    /// yapmaz; tüm kurallar sahiplerindeki yöneticilerdedir.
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
        private TextMeshProUGUI _estimateText;
        private TextMeshProUGUI _placementHintText;
        private TextMeshProUGUI _staffSummaryText;
        private TextMeshProUGUI _creditText;
        private TextMeshProUGUI _bribeText;
        private TMP_InputField _loanAmountInput;
        private Transform _itemButtonsRoot;
        private Transform _furnitureButtonsRoot;
        private Transform _roomButtonsRoot;
        private Transform _renovationButtonsRoot;
        private Transform _candidateButtonsRoot;
        private Transform _selectedButtonsRoot;
        private Button _openNightButton;
        private Button _cancelPlacementButton;
        private Button _qualityButton;
        private PlacementModeController _placementController;
        private PlanReadinessResult _lastReadiness;
        // H-25 kalite secimi: katalog tiklamasi bu kaliteyle hayalet onizlemeyi acar.
        private ItemQuality _selectedQuality = ItemQuality.Standard;
        private ScrollRect _scrollRect;
        // Plan'da secilen dekor temasi: None = otomatik (odanin aktif temasi,
        // yoksa esya taniminin temasi). Furniture listesinin ustundeki dugme
        // donguler; yerlestirme bu temayla yapilir (tema sprite'i + set bonusu).
        private ThemeKind _selectedDecorTheme = ThemeKind.None;
        private bool _scrollResetDone;
        // Staff bandi tasmasinda kaydirilacak ogelerin SceneBuilder taban
        // konumlari (ilk Refresh'te yakalanir; her Refresh tabandan hesaplar).
        private readonly Dictionary<RectTransform, Vector2> _staffOverflowBase = new Dictionary<RectTransform, Vector2>();
        private float _contentBaseOffsetMinY;
        private bool _contentBaseCaptured;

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

        private void Awake()
        {
            Resolve();
            UiLookup.FindButton(transform, "OpenNightButton", delegate
            {
                AudioManager.Click();
                OnOpenNightClicked();
            });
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
            _openNightButton = UiLookup.FindComponent<Button>(transform, "OpenNightButton");
            if (_session == null) _session = GameSession.Instance;
            Subscribe();
            // Bootstrap Bind'i Awake'ten once cagirmis olabilir: o ilk
            // Refresh'te liste kokleri henuz cozulmemisti. Resolve sonrasi
            // tekrar tazele ki katalog butonlari ilk acilista dolsun.
            Refresh();
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            Resolve();
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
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
        }

        private void Unsubscribe()
        {
            if (_session != null) _session.StateChanged -= Refresh;
            if (_buildManager != null) _buildManager.BuildChanged -= Refresh;
            if (_staffManager != null) _staffManager.StaffChanged -= Refresh;
            if (_placementController != null) _placementController.ModeChanged -= Refresh;
        }

        public void Refresh()
        {
            EnsureBuildManager();
            EnsureStaffManager();
            EnsurePlacementController();
            GameState state = _session != null ? _session.State : null;
            if (state == null) return;
            // Kaydirma ilk acilista en ustte baslasin; sonraki Refresh'lerde
            // kullanicinin kaydirma konumuna dokunulmaz (BUG-R2-03).
            if (!_scrollResetDone)
            {
                _scrollResetDone = true;
                if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 1f;
            }
            IContentCatalog catalog = _session.Catalog;

            bool inPlan = state.CurrentPhase == NightPhase.Plan;
            if (_openNightButton != null) _openNightButton.interactable = inPlan;
            UiLookup.SetText(_summaryText, inPlan
                ? "Plan — prepare the venue, then open the night."
                : "The night is running. (" + state.CurrentPhase + ")");

            UiLookup.SetText(_buildSummaryText, BuildSummary(state));
            // H-20: hazir-olus kontrol listesi + bu gece tahmini (saf mantik,
            // PlacementModeController'daki PlanReadinessChecker/TonightEstimateCalculator).
            VenueInstanceState activeVenue = _session.GetActiveVenue();
            _lastReadiness = PlanReadinessChecker.Evaluate(state, activeVenue, catalog);
            UiLookup.SetText(_readinessText, PlanReadinessChecker.FormatChecklist(_lastReadiness));
            UiLookup.SetText(_estimateText, TonightEstimateCalculator.Format(
                TonightEstimateCalculator.Calculate(state, activeVenue, catalog)));
            UiLookup.SetText(_placementHintText, _placementController != null
                ? _placementController.HintText
                : "Pick an item from the catalog, then click a cell on the grid to place it.");
            UpdateQualityButtonLabel();
            if (_cancelPlacementButton != null)
            {
                _cancelPlacementButton.interactable = _placementController != null
                    && _placementController.Mode != PlacementInteractionMode.None;
            }
            UiLookup.SetText(_staffSummaryText, StaffSummary(state));
            UiLookup.SetText(_creditText, CreditSummary(state, catalog));
            UiLookup.SetText(_bribeText, BribeSummary(state, catalog));

            RebuildItemButtons(state, catalog, _itemButtonsRoot, true);
            RebuildItemButtons(state, catalog, _furnitureButtonsRoot, false);
            RebuildSelectedItemButtons(state);
            RebuildRoomButtons(state, catalog);
            RebuildRenovationButtons(state, catalog);
            RebuildCandidateButtons(state);
            AdjustStaffSectionOverflow();
        }

        // Aday bandi SceneBuilder'da yalniz CandidateCountDefault satiri
        // kadar yer ayirir; R3a krupiye atama satirlari ayni kokte buyur ve
        // bandi asarsa Refresh/Finance ogelerinin ustune biner. Tasma kadar
        // (satir basina 50px: 44 + 6 bosluk) alt ogeleri ve kaydirma
        // icerigini asagi iter; her Refresh taban konumdan yeniden hesaplar.
        private void AdjustStaffSectionOverflow()
        {
            if (_candidateButtonsRoot == null) return;
            int reserved = 3;
            if (_session != null && _session.Catalog != null && _session.Catalog.Balance != null
                && _session.Catalog.Balance.CandidateCountDefault > 0)
            {
                reserved = _session.Catalog.Balance.CandidateCountDefault;
            }
            float overflow = Mathf.Max(0, _candidateButtonsRoot.childCount - reserved) * 50f;
            string[] belowNames =
            {
                "RefreshCandidatesButton", "FinanceHeadingText", "CreditText",
                "LoanAmountInputLabel", "LoanAmountInput", "BankLoanButton",
                "LoanSharkButton", "BribeText", "BribeButton"
            };
            for (int i = 0; i < belowNames.Length; i++)
            {
                Transform found = UiLookup.FindChild(transform, belowNames[i]);
                RectTransform rect = found != null ? found as RectTransform : null;
                if (rect == null) continue;
                Vector2 basePos;
                if (!_staffOverflowBase.TryGetValue(rect, out basePos))
                {
                    basePos = rect.anchoredPosition;
                    _staffOverflowBase[rect] = basePos;
                }
                rect.anchoredPosition = new Vector2(basePos.x, basePos.y - overflow);
            }
            if (_scrollRect != null && _scrollRect.content != null)
            {
                if (!_contentBaseCaptured)
                {
                    _contentBaseOffsetMinY = _scrollRect.content.offsetMin.y;
                    _contentBaseCaptured = true;
                }
                Vector2 offsetMin = _scrollRect.content.offsetMin;
                offsetMin.y = _contentBaseOffsetMinY - overflow;
                _scrollRect.content.offsetMin = offsetMin;
            }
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

        // BUG-R3-05: Games ve Furniture ayri tek-sutun bolumlerdir; ayni
        // uretim yolu iki listeyi de besler, yalniz kategori filtresi degisir.
        private void RebuildItemButtons(GameState state, IContentCatalog catalog, Transform root, bool gameItems)
        {
            UiLookup.ClearChildren(root);
            // BUG-R2-03: yonetici henuz cozulebilmis olmasa bile katalog
            // butonlari listelenir; tiklama aninda tembel cozulur/toast'lanir.
            if (root == null || catalog == null || catalog.Items == null) return;
            if (!gameItems)
            {
                // Minimal tema secimi: furniture listesinin ustunde tek dugme;
                // tiklayinca tema dongusu ilerler (None = otomatik).
                string themeLabel = "Decor theme: " + DecorThemeDisplayName(_selectedDecorTheme)
                    + " — tap to change";
                UiLookup.CreateListButton(root, themeLabel, delegate
                {
                    AudioManager.Click();
                    _selectedDecorTheme = NextDecorTheme(_selectedDecorTheme);
                    if (_session != null) _session.RaiseStateChanged();
                }, null);
            }
            var items = catalog.Items;
            VenueInstanceState venue = _session.GetActiveVenue();
            int venueTier = venue != null ? (int)venue.Tier : (int)VenueTier.Tier1;
            for (int i = 0; i < items.Count; i++)
            {
                ItemDefinitionData item = items[i];
                if (item == null) continue;
                if (gameItems ? item.Category != ItemCategory.Game
                    : item.Category == ItemCategory.Game || item.Category == ItemCategory.None) continue;
                ItemDefinitionData capturedItem = item;
                // H-20/H-25: basamak rozeti + uc kalite fiyati + etki ozeti;
                // basamak kilitli esya tiklanamaz gorunur.
                string label = PlacementLogic.ItemListLabel(item, venueTier,
                    catalog.Balance);
                Button row = UiLookup.CreateListButton(root, label, delegate
                {
                    AudioManager.Click();
                    BeginPlacementFromCatalog(capturedItem);
                }, null);
                if (row != null && PlacementLogic.IsTierLocked(item, venueTier))
                {
                    row.interactable = false;
                }
            }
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
                label.text = "Quality: " + PlacementLogic.QualityDisplayName(_selectedQuality)
                    + " — tap to change";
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

        // H-25 secimi: Move / Rotate / Sell (%50) / Assign dealer dugmeleri.
        private void RebuildSelectedItemButtons(GameState state)
        {
            UiLookup.ClearChildren(_selectedButtonsRoot);
            if (_selectedButtonsRoot == null || state == null) return;
            PlacementModeController controller = EnsurePlacementController();
            if (controller == null) return;

            if (controller.Mode == PlacementInteractionMode.Buying)
            {
                UiLookup.CreateListButton(_selectedButtonsRoot,
                    "Cancel placement (click a cell to place · R rotate · Esc)",
                    delegate { AudioManager.Click(); controller.CancelPlacement(); }, null);
                return;
            }
            if (controller.Mode == PlacementInteractionMode.Moving)
            {
                UiLookup.CreateListButton(_selectedButtonsRoot,
                    "Cancel move (click a cell to drop · R rotate · Esc)",
                    delegate { AudioManager.Click(); controller.CancelOrDeselect(); }, null);
                return;
            }
            if (controller.Mode != PlacementInteractionMode.Selected || controller.SelectedPlacement == null)
            {
                return;
            }

            string placementId = controller.SelectedPlacement.PlacementId;
            string itemName = controller.SelectedPlacementName();
            if (string.IsNullOrEmpty(itemName)) itemName = controller.SelectedPlacement.ItemDefinitionId;
            int sellValue = controller.SelectedSellValue();
            StaffMemberState dealer = StaffManager.GetAssignedDealer(state, placementId);
            UiLookup.CreateListButton(_selectedButtonsRoot, "Move " + itemName,
                delegate { AudioManager.Click(); controller.BeginMoveSelected(); }, null);
            UiLookup.CreateListButton(_selectedButtonsRoot, "Rotate " + itemName + " (R)",
                delegate { AudioManager.Click(); controller.RotateSelected(); }, null);
            UiLookup.CreateListButton(_selectedButtonsRoot,
                "Sell " + itemName + " (+" + HudTextFormatter.FormatCash(sellValue) + " · 50%)",
                delegate { AudioManager.Click(); controller.SellSelected(); }, null);
            UiLookup.CreateListButton(_selectedButtonsRoot,
                "Assign dealer — " + (dealer != null ? dealer.DisplayName : "none"),
                delegate { AudioManager.Click(); controller.AssignDealerToSelected(); }, null);
        }

        private void BuyAndPlace(ItemDefinitionData item)
        {
            if (item == null) return;
            if (EnsureBuildManager() == null)
            {
                Toast("Build manager is unavailable.");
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
                            Toast("Placed " + item.DisplayNameEn + ".");
                        }
                        else
                        {
                            Toast("Could not place " + item.DisplayNameEn + " ("
                                + (result != null ? result.ReasonCode : "unknown") + ").");
                        }
                        if (_session != null) _session.RaiseStateChanged();
                        return;
                    }
                }
            }
            Toast("No free space for " + item.DisplayNameEn + " in the first room.");
        }

        private void RebuildRoomButtons(GameState state, IContentCatalog catalog)
        {
            UiLookup.ClearChildren(_roomButtonsRoot);
            if (catalog == null || catalog.Rooms == null) return;
            var rooms = catalog.Rooms;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomDefinitionData room = rooms[i];
                if (room == null) continue;
                string roomId = room.Id;
                string label = "Open room: " + RoomDisplayName(room) + " — " + HudTextFormatter.FormatCash(room.InstallCost);
                UiLookup.CreateListButton(_roomButtonsRoot, label, delegate
                {
                    AudioManager.Click();
                    if (EnsureBuildManager() == null) { Toast("Build manager is unavailable."); return; }
                    BuildOperationResult result = _buildManager.TryOpenRoom(roomId);
                    Toast(result != null && result.Success ? "Room opened." : "Could not open the room.");
                    if (_session != null) _session.RaiseStateChanged();
                }, null);
            }
        }

        private void RebuildRenovationButtons(GameState state, IContentCatalog catalog)
        {
            UiLookup.ClearChildren(_renovationButtonsRoot);
            if (catalog == null || catalog.Renovations == null) return;
            RoomInstanceState room = FirstRoom(state);
            var renovations = catalog.Renovations;
            for (int i = 0; i < renovations.Count; i++)
            {
                RenovationDefinitionData renovation = renovations[i];
                if (renovation == null) continue;
                string renovationId = renovation.Id;
                string label = RenovationDisplayName(renovation) + " — " + HudTextFormatter.FormatCash(renovation.Cost);
                UiLookup.CreateListButton(_renovationButtonsRoot, label, delegate
                {
                    AudioManager.Click();
                    if (EnsureBuildManager() == null) { Toast("Build manager is unavailable."); return; }
                    if (room == null) { Toast("No room yet."); return; }
                    BuildOperationResult result = _buildManager.TryCompleteRenovation(room, renovationId);
                    Toast(result != null && result.Success ? "Renovation complete." : "Renovation not possible now.");
                    if (_session != null) _session.RaiseStateChanged();
                }, null);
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
            RoomInstanceState room = FirstRoom(_session.State);
            if (room == null || room.BlockedCells == null || room.BlockedCells.Count == 0)
            {
                Toast("No trash piles to clean.");
                return;
            }
            GridCellState cell = room.BlockedCells[0];
            BuildOperationResult result = _buildManager.TryCleanTrashPile(room, cell.X, cell.Y);
            Toast(result != null && result.Success ? "Trash cleared." : "Could not clear the trash.");
            if (_session != null) _session.RaiseStateChanged();
        }

        private void RebuildCandidateButtons(GameState state)
        {
            UiLookup.ClearChildren(_candidateButtonsRoot);
            // Aday listesi doğrudan durumdan çizilir; yönetici bağı yoksa bile
            // liste görünmeli (işe alma tıklamada tembel çözülür).
            if (state.PendingCandidates == null) return;
            var candidates = state.PendingCandidates;
            for (int i = 0; i < candidates.Count; i++)
            {
                StaffCandidateState candidate = candidates[i];
                if (candidate == null) continue;
                string candidateId = candidate.CandidateId;
                string label = candidate.DisplayName + " · " + candidate.RoleKind
                    + " · Skill " + candidate.Skill + " · Loyalty " + candidate.Loyalty
                    + " · " + HudTextFormatter.FormatCash(candidate.WagePerNight) + "/night";
                UiLookup.CreateListButton(_candidateButtonsRoot, label, delegate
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
                }, null);
            }
            RebuildDealerAssignmentButtons(state);
        }

        // BUG-R3-01 (c): her krupiye gerektiren masanın yanında mevcut
        // krupiye ve "Assign dealer" düğmesi. Tıklama, boştaki krupiyeler
        // arasında sıradakini atar (StaffManager.CycleDealerAssignment).
        // Yeni sahne kökü açılmaz; aday listesinin kökü yeniden kullanılır.
        private void RebuildDealerAssignmentButtons(GameState state)
        {
            if (_candidateButtonsRoot == null || state == null) return;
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
                    string label = tableName + " · Dealer: "
                        + (dealer != null ? dealer.DisplayName : "none")
                        + " — Assign dealer";
                    UiLookup.CreateListButton(_candidateButtonsRoot, label, delegate
                    {
                        AudioManager.Click();
                        if (_staffManager == null)
                            _staffManager = FindAnyObjectByType<StaffManager>(FindObjectsInactive.Include);
                        bool ok = _staffManager != null
                            ? _staffManager.CycleDealerAssignment(placementId)
                            : StaffManager.CycleDealerAssignment(state, placementId);
                        Toast(ok ? "Dealer assigned." : "No idle dealer to assign.");
                        if (_session != null) _session.RaiseStateChanged();
                    }, null);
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
                // Sokak fazı / aktif mekân yokken üretim bilerek boştur (ARCH §3.5-1).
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
                : "Loan refused (" + reason + ").");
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

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }

        private void Resolve()
        {
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _buildSummaryText = UiLookup.FindText(transform, "BuildSummaryText");
            _readinessText = UiLookup.FindText(transform, "ReadinessText");
            _estimateText = UiLookup.FindText(transform, "TonightEstimateText");
            _placementHintText = UiLookup.FindText(transform, "PlacementHintText");
            _staffSummaryText = UiLookup.FindText(transform, "StaffSummaryText");
            _creditText = UiLookup.FindText(transform, "CreditText");
            _bribeText = UiLookup.FindText(transform, "BribeText");
            _loanAmountInput = UiLookup.FindInput(transform, "LoanAmountInput");
            _itemButtonsRoot = UiLookup.FindChild(transform, "BuildSection/ItemButtonsRoot");
            _furnitureButtonsRoot = UiLookup.FindChild(transform, "BuildSection/FurnitureButtonsRoot");
            _roomButtonsRoot = UiLookup.FindChild(transform, "BuildSection/RoomButtonsRoot");
            _renovationButtonsRoot = UiLookup.FindChild(transform, "BuildSection/RenovationButtonsRoot");
            _candidateButtonsRoot = UiLookup.FindChild(transform, "StaffSection/CandidateButtonsRoot");
            _selectedButtonsRoot = UiLookup.FindChild(transform, "PlacementSection/SelectedItemButtonsRoot");
            _cancelPlacementButton = UiLookup.FindComponent<Button>(transform, "CancelPlacementButton");
            _qualityButton = UiLookup.FindComponent<Button>(transform, "QualityButton");
            _scrollRect = GetComponentInChildren<ScrollRect>(true);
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
