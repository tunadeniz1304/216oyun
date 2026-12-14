using System.Collections.Generic;
using System.Text;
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
    /// W2b personel paneli: kadro (portre, rol, yetenek/sadakat, moral ve
    /// yorgunluk cubuklari, maas, aciklanmis gizli ozellik), 3 adaydan ise
    /// alma (10 rol basamak/oda kapilari StaffGenerator'da), kov/izin/prim/zam
    /// ve atamalar (krupiye->masa, mudur->mekan). Kendi sol-alt "Staff"
    /// dugmesiyle acilir; Plan panelinin disindadir ve ona dokunulmaz.
    /// Tum kurallar StaffManager/StaffGenerator'dadir; panel yalnizca sunar.
    /// </summary>
    public class StaffPanel : MonoBehaviour
    {
        [SerializeField] private Sprite[] staffSprites;

        // BUG-R7-07: bolum olculeri tek yerde; hem LayoutSections hem EditMode
        // sinir kutusu testi ayni degerleri kullanir. Aday satiri portrenin
        // (104 px) tasmamasi icin 156 px; atama satirlari 44 px (CreateListButton).
        public const int RosterRowHeight = 188;
        public const int CandidateRowHeight = 156;
        public const int AssignmentRowHeight = 44;
        public const int RowSpacing = 8;
        public const float ContentPaddingX = 24f;
        public const float ContentTopPadding = 16f;
        public const float ContentBottomPadding = 24f;
        public const float HeadingHeight = 36f;
        public const float HeadingGap = 8f;
        public const float SectionGap = 16f;
        public const float RefreshButtonHeight = 48f;
        public const float RefreshGap = 12f;
        public const float RefreshButtonWidth = 280f;
        public const float InfoRowHeight = 52f;
        public const float LockedLineHeight = 30f;
        public const float LockedTopPadding = 24f;
        public const float DefaultContentWidth = 1244f;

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
        }

        private GameSession _session;
        private StaffManager _staffManager;
        private NightController _nightController;
        private GameObject _panelObject;
        private GameObject _dimObject;
        private RectTransform _scrollContent;
        private TextMeshProUGUI _summaryText;
        private TextMeshProUGUI _lockedRolesText;
        private Transform _rosterHeading;
        private Transform _candidatesHeading;
        private Transform _assignmentsHeading;
        private Transform _rosterRoot;
        private Transform _candidateRoot;
        private Transform _assignmentRoot;
        private Transform _refreshButton;
        private int _rosterRowCount;
        private int _candidateRowCount;
        private int _assignmentRowCount;
        private bool _isOpen;

        public bool IsOpen { get { return _isOpen; } }

        /// <summary>GameBootstrap/ilerideki baglayicilar icin (panel kendi kendini de cozer).</summary>
        public void Bind(GameSession session, StaffManager staffManager, NightController nightController)
        {
            Unsubscribe();
            _session = session;
            _staffManager = staffManager;
            _nightController = nightController;
            Resolve();
            EnsureStaff();
            Subscribe();
            Refresh();
        }

        private void Awake()
        {
            Resolve();
            WireButtons();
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
            UiLookup.FindButton(transform, "StaffButton", delegate { AudioManager.Click(); Toggle(); });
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
            EnsureStaff();
            Refresh();
            SetPanelVisible(true);
            _isOpen = true;
        }

        public void Close()
        {
            SetPanelVisible(false);
            _isOpen = false;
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

            RebuildRoster(state, catalog);
            RebuildCandidates(state, catalog);
            RebuildAssignments(state, catalog);

            List<string> locked = StaffManager.DescribeLockedRoles(state, catalog);
            if (locked.Count > 0)
            {
                var builder = new StringBuilder();
                builder.Append("Locked roles:\n");
                for (int i = 0; i < locked.Count; i++) builder.Append(locked[i]).Append("\n");
                UiLookup.SetText(_lockedRolesText, builder.ToString());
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
            float left = ContentPaddingX;
            float boxWidth = width - ContentPaddingX * 2f;
            float cursor = ContentTopPadding;

            layout.RosterHeading = new Rect(left, cursor, boxWidth, HeadingHeight);
            cursor += HeadingHeight + HeadingGap;
            float rosterHeight = SectionHeight(rosterRows, RosterRowHeight);
            layout.RosterList = new Rect(left, cursor, boxWidth, rosterHeight);
            cursor += rosterHeight + SectionGap;

            layout.CandidatesHeading = new Rect(left, cursor, boxWidth, HeadingHeight);
            cursor += HeadingHeight + HeadingGap;
            layout.RefreshButton = new Rect(left, cursor, RefreshButtonWidth, RefreshButtonHeight);
            cursor += RefreshButtonHeight + RefreshGap;
            float candidateHeight = SectionHeight(candidateRows, CandidateRowHeight);
            layout.CandidateList = new Rect(left, cursor, boxWidth, candidateHeight);
            cursor += candidateHeight + SectionGap;

            layout.AssignmentsHeading = new Rect(left, cursor, boxWidth, HeadingHeight);
            cursor += HeadingHeight + HeadingGap;
            float assignmentHeight = SectionHeight(assignmentRows, AssignmentRowHeight);
            layout.AssignmentList = new Rect(left, cursor, boxWidth, assignmentHeight);
            cursor += assignmentHeight + SectionGap;

            float lockedHeight = lockedLines > 0 ? LockedTopPadding + lockedLines * LockedLineHeight : 0f;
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
            PlaceFixedWidth(_refreshButton, layout.RefreshButton);
            PlaceRect(_candidateRoot, layout.CandidateList);
            PlaceRect(_assignmentsHeading, layout.AssignmentsHeading);
            PlaceRect(_assignmentRoot, layout.AssignmentList);
            PlaceRect(_lockedRolesText != null ? _lockedRolesText.transform : null, layout.LockedRoles);

            _scrollContent.offsetMin = new Vector2(_scrollContent.offsetMin.x, -layout.ContentHeight);
            _scrollContent.offsetMax = new Vector2(_scrollContent.offsetMax.x, 0f);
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

        private void RebuildRoster(GameState state, IContentCatalog catalog)
        {
            if (_rosterRoot == null) return;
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
            CreatePortrait(row.transform, PortraitKey(member.StaffId, member.RoleKind), RosterRowHeight);
            CreateInfoText(row.transform, BuildMemberInfo(member, state, catalog, onLeave));

            float x = 124f;
            CreateRowButton(row.transform, onLeave ? "Back" : "Leave", x, delegate
            {
                AudioManager.Click();
                bool nowOnLeave = StaffManager.IsOnLeaveTonight(state, member);
                StaffOk(EnsureStaffManager() != null && EnsureStaffManager().SetOnLeave(staffId, !nowOnLeave),
                    nowOnLeave ? "Back on duty tonight." : "On leave tonight (fatigue resets).");
            });
            x += 154f;
            CreateRowButton(row.transform, "Bonus " + HudTextFormatter.FormatCash(bonusAmount), x, delegate
            {
                AudioManager.Click();
                StaffOk(EnsureStaffManager() != null && EnsureStaffManager().GrantBonus(staffId, bonusAmount),
                    "Bonus paid.");
            });
            x += 154f;
            CreateRowButton(row.transform,
                raiseTo > 0 ? "Raise to " + HudTextFormatter.FormatCash(raiseTo) : "Raise (max)",
                x, delegate
                {
                    AudioManager.Click();
                    if (raiseTo <= 0) { Toast("Already at the top of this role's pay band."); return; }
                    StaffOk(EnsureStaffManager() != null && EnsureStaffManager().GiveRaise(staffId, raiseTo),
                        "Raise given.");
                }, raiseTo > 0);
            x += 154f;
            if (member.RoleKind == StaffRoleKind.Dealer)
            {
                CreateRowButton(row.transform, "Assign table", x, delegate
                {
                    AudioManager.Click();
                    StaffOk(EnsureStaffManager() != null && EnsureStaffManager().TryAssignDealerToFreeTable(staffId),
                        "Dealer seated at a free table.");
                });
                x += 154f;
            }
            else if (member.RoleKind == StaffRoleKind.Manager)
            {
                CreateRowButton(row.transform, "Run this venue", x, delegate
                {
                    AudioManager.Click();
                    VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
                    if (venue == null) { Toast("No active venue to run."); return; }
                    StaffOk(EnsureStaffManager() != null && EnsureStaffManager().AssignManager(staffId, venue.InstanceId),
                        "Manager assigned to this venue.");
                });
                x += 154f;
            }
            CreateRowButton(row.transform, "Fire", x, delegate
            {
                AudioManager.Click();
                StaffOk(EnsureStaffManager() != null && EnsureStaffManager().FireStaff(staffId), "Fired.");
            });
        }

        private string BuildMemberInfo(StaffMemberState member, GameState state, IContentCatalog catalog, bool onLeave)
        {
            var builder = new StringBuilder();
            builder.Append(member.DisplayName).Append(" · ").Append(RoleDisplayName(catalog, member.RoleKind));
            builder.Append("\nSkill ").Append(member.Skill).Append("/5 · Loyalty ").Append(member.Loyalty)
                .Append("/5 · ").Append(HudTextFormatter.FormatCash(member.WagePerNight)).Append("/night");
            builder.Append("\nMorale ").Append(StaffManager.FormatMeter(member.Morale, 10)).Append(' ')
                .Append(member.Morale).Append(" · Fatigue ").Append(StaffManager.FormatMeter(member.Fatigue, 10))
                .Append(' ').Append(member.Fatigue);
            builder.Append("\nTrait: ").Append(StaffManager.GetTraitDisplayName(member.HiddenTrait, member.TraitRevealed));
            builder.Append("\n").Append(BuildAssignmentText(member, state, catalog));
            if (member.LeaveRequested && !onLeave) builder.Append(" · Wants leave tonight!");
            if (onLeave) builder.Append(" · On leave tonight");
            return builder.ToString();
        }

        private static string BuildAssignmentText(StaffMemberState member, GameState state, IContentCatalog catalog)
        {
            if (member.RoleKind == StaffRoleKind.Dealer)
            {
                if (string.IsNullOrEmpty(member.AssignedPlacementId)) return "Idle dealer — no table";
                VenueInstanceState venue;
                ItemPlacementState placement = StaffManager.FindPlacement(state, member.AssignedPlacementId, out venue);
                if (placement == null) return "Dealing";
                return "Dealing: " + TableDisplayName(placement, catalog);
            }
            if (member.RoleKind == StaffRoleKind.Manager)
            {
                VenueInstanceState venue = StaffManager.FindVenue(state, member.AssignedVenueInstanceId);
                if (venue == null) return "Manager without a venue";
                string name = VenueDisplayName(venue);
                return venue.Status == VenueStatus.Passive ? "Runs passive venue: " + name : "Runs venue: " + name;
            }
            VenueInstanceState ownVenue = StaffManager.FindVenue(state, member.AssignedVenueInstanceId);
            return ownVenue != null ? "Venue: " + VenueDisplayName(ownVenue) : "Floater";
        }

        private void RebuildCandidates(GameState state, IContentCatalog catalog)
        {
            if (_candidateRoot == null) return;
            UiLookup.ClearChildren(_candidateRoot);
            _candidateRowCount = 0;
            if (state.PendingCandidates == null || state.PendingCandidates.Count == 0)
            {
                CreateInfoRow(_candidateRoot, "No candidates yet — press New candidates (needs an active venue).");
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
            CreatePortrait(row.transform, PortraitKey(candidate.CandidateId, candidate.RoleKind), CandidateRowHeight);
            var info = new StringBuilder();
            info.Append(candidate.DisplayName).Append(" · ").Append(RoleDisplayName(catalog, candidate.RoleKind));
            info.Append("\nSkill ").Append(candidate.Skill).Append("/5 · Loyalty ").Append(candidate.Loyalty)
                .Append("/5 · ").Append(HudTextFormatter.FormatCash(candidate.WagePerNight)).Append("/night");
            info.Append("\nHidden trait — revealed after a few nights on staff.");
            info.Append("\nGenerated night ").Append(candidate.GeneratedNight);
            CreateInfoText(row.transform, info.ToString());

            CreateRowButton(row.transform, "Hire", 124f, delegate
            {
                AudioManager.Click();
                VenueInstanceState venue = _session != null ? _session.GetActiveVenue() : null;
                string venueId = venue != null ? venue.InstanceId : "";
                StaffOk(EnsureStaffManager() != null && EnsureStaffManager().HireCandidate(candidateId, venueId, ""),
                    "Hired.");
            });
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
                            string label = TableDisplayName(placement, catalog) + " · Dealer: "
                                + (dealer != null ? dealer.DisplayName : "none")
                                + " — Assign next idle dealer";
                            Button assignmentButton = UiLookup.CreateListButton(_assignmentRoot, label, delegate
                            {
                                AudioManager.Click();
                                bool ok = EnsureStaffManager() != null
                                    ? EnsureStaffManager().CycleDealerAssignment(placementId)
                                    : StaffManager.CycleDealerAssignment(state, placementId);
                                StaffOk(ok, "Dealer assigned.");
                            }, null);
                            FixListRowRect(assignmentButton, AssignmentRowHeight);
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
                    string label = VenueDisplayName(venue) + " (" + kind + ") · Manager: "
                        + (manager != null ? manager.DisplayName : "none")
                        + " — Assign next manager";
                    Button assignmentButton = UiLookup.CreateListButton(_assignmentRoot, label, delegate
                    {
                        AudioManager.Click();
                        bool ok = EnsureStaffManager() != null
                            ? EnsureStaffManager().CycleManagerAssignment(venueId)
                            : StaffManager.CycleManagerAssignment(state, venueId);
                        StaffOk(ok, "Manager assignment updated.");
                    }, null);
                    FixListRowRect(assignmentButton, AssignmentRowHeight);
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
            row.GetComponent<Image>().color = new Color(0.13f, 0.13f, 0.20f, 0.95f);
            var layout = row.AddComponent<LayoutElement>();
            layout.preferredHeight = height;
            layout.minHeight = height;
            layout.flexibleHeight = 0f;
            layout.flexibleWidth = 1f;
            return row;
        }

        private void CreateInfoRow(Transform parent, string text)
        {
            var row = new GameObject("InfoRow", typeof(RectTransform), typeof(Image));
            row.transform.SetParent(parent, false);
            var rect = row.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(0f, InfoRowHeight);
            row.GetComponent<Image>().color = new Color(0.10f, 0.10f, 0.14f, 0.9f);
            var layout = row.AddComponent<LayoutElement>();
            layout.preferredHeight = InfoRowHeight;
            layout.minHeight = InfoRowHeight;
            layout.flexibleHeight = 0f;
            layout.flexibleWidth = 1f;
            TextMeshProUGUI label = CreateText(row.transform, text, 22f);
            label.alignment = TextAlignmentOptions.Left;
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

        private void CreatePortrait(Transform row, string spriteKey, int rowHeight)
        {
            var portrait = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            portrait.transform.SetParent(row, false);
            var rect = portrait.GetComponent<RectTransform>();
            float height = Mathf.Max(64f, rowHeight - 24f);
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(10f, 0f);
            rect.sizeDelta = new Vector2(100f, height);
            var image = portrait.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = new Color(0.16f, 0.16f, 0.22f, 1f);
            Sprite sprite = FindStaffSprite(spriteKey);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.color = Color.white;
            }
        }

        private static TextMeshProUGUI CreateInfoText(Transform row, string text)
        {
            TextMeshProUGUI label = CreateText(row, text, 23f);
            var rect = label.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(124f, 48f);
            rect.offsetMax = new Vector2(-16f, -8f);
            label.alignment = TextAlignmentOptions.TopLeft;
            label.verticalAlignment = VerticalAlignmentOptions.Top;
            return label;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string text, float size)
        {
            var obj = new GameObject("Label", typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 4f);
            rect.offsetMax = new Vector2(-12f, -4f);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = 17f;
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = new Color(0.95f, 0.92f, 0.82f, 1f);
            tmp.raycastTarget = false;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        private static Button CreateRowButton(Transform parent, string labelText, float x, UnityEngine.Events.UnityAction onClick)
        {
            return CreateRowButton(parent, labelText, x, onClick, true);
        }

        private static Button CreateRowButton(Transform parent, string labelText, float x, UnityEngine.Events.UnityAction onClick, bool interactable)
        {
            var obj = new GameObject("RowButton", typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0f);
            rect.anchorMax = new Vector2(0f, 0f);
            rect.pivot = new Vector2(0f, 0f);
            rect.anchoredPosition = new Vector2(x, 6f);
            rect.sizeDelta = new Vector2(144f, 38f);
            var image = obj.GetComponent<Image>();
            image.color = new Color(0.32f, 0.24f, 0.10f, 1f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.interactable = interactable;
            if (onClick != null) button.onClick.AddListener(onClick);
            TextMeshProUGUI label = CreateText(obj.transform, labelText, 19f);
            label.alignment = TextAlignmentOptions.Center;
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
                {
                    return sprite;
                }
            }
            return null;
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

        private void StaffOk(bool ok, string successMessage)
        {
            Toast(ok ? successMessage : "That did not work.");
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
        }

        private void Resolve()
        {
            _panelObject = UiLookup.FindObject(transform, "StaffPanel");
            _dimObject = UiLookup.FindObject(transform, "ModalDim");
            _scrollContent = UiLookup.FindComponent<RectTransform>(transform, "Content");
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _lockedRolesText = UiLookup.FindText(transform, "LockedRolesText");
            _rosterHeading = UiLookup.FindChild(transform, "RosterHeadingText");
            _candidatesHeading = UiLookup.FindChild(transform, "CandidatesHeadingText");
            _assignmentsHeading = UiLookup.FindChild(transform, "AssignmentsHeadingText");
            _rosterRoot = UiLookup.FindChild(transform, "RosterListRoot");
            _candidateRoot = UiLookup.FindChild(transform, "CandidateListRoot");
            _assignmentRoot = UiLookup.FindChild(transform, "AssignmentListRoot");
            _refreshButton = UiLookup.FindChild(transform, "RefreshCandidatesButton");
            ConfigureListSpacing(_rosterRoot);
            ConfigureListSpacing(_candidateRoot);
            ConfigureListSpacing(_assignmentRoot);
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
