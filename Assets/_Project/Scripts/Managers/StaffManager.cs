using System;
using System.Collections.Generic;
using UnityEngine;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Managers
{
    // Sahip: WP5 iskeleti. WP1 GameSession entegrasyonunda State/Catalog buraya baglanir
    // (GameSession henuz main'de yok; bu sinif ona dogrudan bagimli degil — adapter).
    // Is mantigi public static cekirdek metotlarda; Unity ornegi yalnizca olay yayimlar.
    public class StaffManager : MonoBehaviour
    {
        public GameState State { get; set; }
        public IContentCatalog Catalog { get; set; }
        public IStaffGenerator Generator { get; private set; }
        public IStaffNightCalculator NightCalculator { get; private set; }

        public event Action StaffChanged;
        public event Action<string> ToastRequested;

        private void Awake()
        {
            if (Generator == null) Generator = new StaffGenerator();
            if (NightCalculator == null) NightCalculator = new StaffNightCalculator();
        }

        private void OnDestroy()
        {
            StaffChanged = null;
            ToastRequested = null;
        }

        public IReadOnlyList<StaffCandidateState> RefreshCandidates(IGameRandom rng, int count)
        {
            EnsureStateAndCatalog();
            if (State == null || Catalog == null || rng == null)
            {
                return new List<StaffCandidateState>();
            }
            if (Generator == null) Generator = new StaffGenerator();
            IReadOnlyList<StaffCandidateState> candidates = Generator.GenerateCandidates(State, Catalog, rng, count);
            State.PendingCandidates = new List<StaffCandidateState>(candidates);
            RaiseStaffChanged();
            return candidates;
        }

        public bool HireCandidate(string candidateId, string venueInstanceId, string placementId)
        {
            EnsureStateAndCatalog();
            bool ok = HireCandidate(State, candidateId, venueInstanceId, placementId);
            if (ok)
            {
                // BUG-R3-01: kataloglu yol. Statik çekirdek tür yedeğiyle
                // atamış olabilir; hâlâ boşta krupiye varsa katalog tanımına
                // göre boş masaya bağla.
                StaffMemberState member = FindStaff(State, "staff_" + candidateId);
                if (member != null && member.RoleKind == StaffRoleKind.Dealer
                    && string.IsNullOrEmpty(member.AssignedPlacementId))
                {
                    TryAutoAssignDealer(State, member, Catalog);
                }
                RaiseStaffChanged();
            }
            else RaiseToast("Staff could not be hired.");
            return ok;
        }

        /// <summary>Plan paneli "Assign dealer": masanın krupiyesini boştaki krupiyeler arasında döndürür.</summary>
        public bool CycleDealerAssignment(string placementId)
        {
            EnsureStateAndCatalog();
            bool ok = CycleDealerAssignment(State, placementId);
            if (ok) RaiseStaffChanged();
            return ok;
        }

        public bool FireStaff(string staffId)
        {
            EnsureStateAndCatalog();
            bool ok = FireStaff(State, staffId);
            if (ok) RaiseStaffChanged();
            return ok;
        }

        public bool SetOnLeave(string staffId, bool onLeave)
        {
            EnsureStateAndCatalog();
            bool ok = SetOnLeave(State, staffId, onLeave);
            if (ok) RaiseStaffChanged();
            return ok;
        }

        public bool GrantBonus(string staffId, int amount)
        {
            EnsureStateAndCatalog();
            bool ok = GrantBonus(State, staffId, amount);
            if (ok) RaiseStaffChanged();
            else RaiseToast("There is not enough cash for that bonus.");
            return ok;
        }

        public bool GiveRaise(string staffId, int newWagePerNight)
        {
            EnsureStateAndCatalog();
            bool ok = GiveRaise(State, Catalog, staffId, newWagePerNight);
            if (ok) RaiseStaffChanged();
            else RaiseToast("That raise is not possible.");
            return ok;
        }

        /// <summary>W2b paneli: kadrodaki krupiyeyi mekandaki ilk bos masaya atar.</summary>
        public bool TryAssignDealerToFreeTable(string staffId)
        {
            EnsureStateAndCatalog();
            StaffMemberState member = FindStaff(State, staffId);
            bool ok = member != null && TryAutoAssignDealer(State, member, Catalog);
            if (ok) RaiseStaffChanged();
            else RaiseToast("No free table for this dealer.");
            return ok;
        }

        /// <summary>W2b paneli: mekanin mudurunu kadrodaki mudurler arasinda dondurur.</summary>
        public bool CycleManagerAssignment(string venueInstanceId)
        {
            EnsureStateAndCatalog();
            bool ok = CycleManagerAssignment(State, venueInstanceId);
            if (ok) RaiseStaffChanged();
            else RaiseToast("No other manager to assign.");
            return ok;
        }

        public bool AssignManager(string staffId, string venueInstanceId)
        {
            EnsureStateAndCatalog();
            bool ok = AssignManager(State, staffId, venueInstanceId);
            if (ok) RaiseStaffChanged();
            return ok;
        }

        public bool AssignDealer(string staffId, string placementId)
        {
            EnsureStateAndCatalog();
            bool ok = AssignDealer(State, staffId, placementId);
            if (ok) RaiseStaffChanged();
            return ok;
        }

        // Not: Donen WagesPaid/TheftAmount nakitten DUSULMEZ. Tek dusum noktasi
        // NightSimulator.CompleteNight'dir (bkz. StaffNightCalculator basligi).
        public StaffNightResult ApplyNight(IGameRandom rng)
        {
            EnsureStateAndCatalog();
            if (State == null)
            {
                return new StaffNightResult();
            }
            if (NightCalculator == null) NightCalculator = new StaffNightCalculator();
            StaffNightResult result = NightCalculator.ApplyNight(State, Catalog, rng);
            RaiseStaffChanged();
            return result;
        }

        public StaffNightModifiers GetTonightModifiers()
        {
            return StaffNightModifiers.Compute(State);
        }

        // Bootstrap bu yöneticiyi bulamaz/erken aşamada bağlayamazsa State ve
        // Catalog boş kalıyordu; aday üretimi ve işe alma sessizce sonuçsuz
        // oluyordu. Oturum hazırsa buradan tembel tamamla (bootstrap ataması
        // her sahne yüklemesinde zaten öncelikli yoldur).
        private void EnsureStateAndCatalog()
        {
            if (State != null && Catalog != null) return;
            GameSession session = GameSession.Instance;
            if (session == null) return;
            if (State == null) State = session.State;
            if (Catalog == null) Catalog = session.Catalog;
        }

        private void RaiseStaffChanged()
        {
            if (StaffChanged != null) StaffChanged();
        }

        private void RaiseToast(string messageEn)
        {
            if (ToastRequested != null) ToastRequested(messageEn);
        }

        // ---- Saf cekirdek (testler MonoBehaviour ornegi kurmadan bunlari cagirir) ----

        public static StaffMemberState FindStaff(GameState state, string staffId)
        {
            if (state == null || state.Staff == null || string.IsNullOrEmpty(staffId))
            {
                return null;
            }
            for (int i = 0; i < state.Staff.Count; i++)
            {
                if (state.Staff[i] != null && state.Staff[i].StaffId == staffId)
                {
                    return state.Staff[i];
                }
            }
            return null;
        }

        public static bool HireCandidate(GameState state, string candidateId, string venueInstanceId, string placementId)
        {
            if (state == null || state.Staff == null || state.PendingCandidates == null || string.IsNullOrEmpty(candidateId))
            {
                return false;
            }
            StaffCandidateState candidate = null;
            for (int i = 0; i < state.PendingCandidates.Count; i++)
            {
                if (state.PendingCandidates[i] != null && state.PendingCandidates[i].CandidateId == candidateId)
                {
                    candidate = state.PendingCandidates[i];
                    break;
                }
            }
            if (candidate == null)
            {
                return false;
            }

            string venueId = !string.IsNullOrEmpty(venueInstanceId) ? venueInstanceId : state.ActiveVenueInstanceId;
            StaffMemberState member = new StaffMemberState
            {
                StaffId = "staff_" + candidate.CandidateId,
                RoleDefinitionId = candidate.RoleDefinitionId,
                RoleKind = candidate.RoleKind,
                DisplayName = candidate.DisplayName,
                Skill = Clamp(candidate.Skill, 1, 5),
                Loyalty = Clamp(candidate.Loyalty, 1, 5),
                WagePerNight = candidate.WagePerNight < 0 ? 0 : candidate.WagePerNight,
                Morale = 70,
                Fatigue = 0,
                HiddenTrait = candidate.HiddenTrait,
                TraitRevealed = false,
                IsOnLeaveTonight = false,
                LeaveRequested = false,
                NightsEmployed = 0,
                ConsecutiveNightsWorked = 0,
                AssignedVenueInstanceId = venueId ?? "",
                AssignedPlacementId = "",
            };
            state.Staff.Add(member);
            state.PendingCandidates.Remove(candidate);
            if (state.Career != null)
            {
                state.Career.StaffHiredTotal++;
            }

            if (!string.IsNullOrEmpty(placementId) && member.RoleKind == StaffRoleKind.Dealer)
            {
                AssignDealer(state, member.StaffId, placementId);
            }
            // BUG-R3-01 (a): işe alınan krupiye, mekândaki ilk krupiyesiz
            // masaya otomatik atanır; masa sonra yerleştirilirse atama
            // BuildVenueService.TryBuyAndPlace tarafında yapılır (b).
            if (member.RoleKind == StaffRoleKind.Dealer
                && string.IsNullOrEmpty(member.AssignedPlacementId))
            {
                TryAutoAssignDealer(state, member, null);
            }
            if (member.RoleKind == StaffRoleKind.Manager && !string.IsNullOrEmpty(venueId))
            {
                AssignManager(state, member.StaffId, venueId);
            }
            return true;
        }

        public static bool FireStaff(GameState state, string staffId)
        {
            StaffMemberState member = FindStaff(state, staffId);
            if (member == null)
            {
                return false;
            }
            ClearAssignments(state, staffId);
            state.Staff.Remove(member);
            return true;
        }

        public static bool SetOnLeave(GameState state, string staffId, bool onLeave)
        {
            StaffMemberState member = FindStaff(state, staffId);
            if (member == null)
            {
                return false;
            }
            member.IsOnLeaveTonight = onLeave;
            if (state.TonightPlan != null)
            {
                if (state.TonightPlan.StaffOnLeaveIds == null)
                {
                    state.TonightPlan.StaffOnLeaveIds = new List<string>();
                }
                if (onLeave)
                {
                    if (!state.TonightPlan.StaffOnLeaveIds.Contains(member.StaffId))
                    {
                        state.TonightPlan.StaffOnLeaveIds.Add(member.StaffId);
                    }
                }
                else
                {
                    state.TonightPlan.StaffOnLeaveIds.Remove(member.StaffId);
                }
            }
            return true;
        }

        // Prim: nakitten tek seferlik. Moral +5..20, yari maas ve uzeri sadakati +1 artirir.
        public static bool GrantBonus(GameState state, string staffId, int amount)
        {
            StaffMemberState member = FindStaff(state, staffId);
            if (member == null || state.Resources == null || amount <= 0 || state.Resources.Cash < amount)
            {
                return false;
            }
            state.Resources.Cash -= amount;
            int moraleBonus = amount / 5;
            if (moraleBonus < 5) moraleBonus = 5;
            if (moraleBonus > 20) moraleBonus = 20;
            member.Morale = Clamp(member.Morale + moraleBonus, 0, 100);
            if (member.WagePerNight > 0 && amount >= member.WagePerNight / 2 && member.Loyalty < 5)
            {
                member.Loyalty++;
            }
            return true;
        }

        // Zam: yalnizca yukari. Rol tavaninin 1.5 kati pazarlik siniridir (katalog varsa).
        public static bool GiveRaise(GameState state, IContentCatalog catalog, string staffId, int newWagePerNight)
        {
            StaffMemberState member = FindStaff(state, staffId);
            if (member == null || newWagePerNight <= member.WagePerNight)
            {
                return false;
            }
            if (catalog != null)
            {
                StaffRoleData role;
                if (catalog.TryGetStaffRoleByKind(member.RoleKind, out role) && role != null && role.WageMax > 0)
                {
                    if (newWagePerNight > role.WageMax * 3 / 2)
                    {
                        return false;
                    }
                }
            }
            member.WagePerNight = newWagePerNight;
            member.Morale = Clamp(member.Morale + 5, 0, 100);
            if (member.Loyalty < 5) member.Loyalty++;
            return true;
        }

        public static bool AssignManager(GameState state, string staffId, string venueInstanceId)
        {
            StaffMemberState member = FindStaff(state, staffId);
            VenueInstanceState venue = FindVenue(state, venueInstanceId);
            if (member == null || venue == null || member.RoleKind != StaffRoleKind.Manager)
            {
                return false;
            }
            // Onceki mudurun aynasini temizle.
            StaffMemberState previous = FindStaff(state, venue.ManagerStaffId);
            if (previous != null && previous.AssignedVenueInstanceId == venueInstanceId)
            {
                previous.AssignedVenueInstanceId = "";
            }
            // Uyenin eski mekan bagini temizle.
            VenueInstanceState oldVenue = FindVenue(state, member.AssignedVenueInstanceId);
            if (oldVenue != null && oldVenue.ManagerStaffId == staffId)
            {
                oldVenue.ManagerStaffId = "";
            }
            member.AssignedVenueInstanceId = venueInstanceId;
            venue.ManagerStaffId = staffId;
            return true;
        }

        public static bool AssignDealer(GameState state, string staffId, string placementId)
        {
            StaffMemberState member = FindStaff(state, staffId);
            if (member == null || member.RoleKind != StaffRoleKind.Dealer || string.IsNullOrEmpty(placementId))
            {
                return false;
            }
            VenueInstanceState venue;
            ItemPlacementState placement = FindPlacement(state, placementId, out venue);
            if (placement == null || venue == null)
            {
                return false;
            }
            StaffMemberState previous = FindStaff(state, placement.AssignedDealerStaffId);
            if (previous != null && previous.AssignedPlacementId == placementId)
            {
                previous.AssignedPlacementId = "";
            }
            // Aynı krupiye iki masada birden gösterilemez: üye aynasından
            // bağımsız olarak bu krupiyeyi iddia eden tüm masa aynaları
            // temizlenir (eski/bayat kayıtlar dahil).
            ClearDealerMirrors(state, staffId);
            placement.AssignedDealerStaffId = staffId;
            member.AssignedPlacementId = placementId;
            member.AssignedVenueInstanceId = venue.InstanceId;
            return true;
        }

        // ---- W2b personel paneli UI API'leri (saf; panel MonoBehaviour'suz test eder) ----

        /// <summary>Mekanın müdürünü kadrodaki müdürler arasında (sıradakine) döndürür. Başka müdür yoksa false.</summary>
        public static bool CycleManagerAssignment(GameState state, string venueInstanceId)
        {
            if (state == null || state.Staff == null) return false;
            VenueInstanceState venue = FindVenue(state, venueInstanceId);
            if (venue == null) return false;

            List<StaffMemberState> managers = new List<StaffMemberState>();
            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState s = state.Staff[i];
                if (s != null && s.RoleKind == StaffRoleKind.Manager) managers.Add(s);
            }
            if (managers.Count == 0) return false;

            string currentId = venue.ManagerStaffId ?? "";
            if (currentId.Length == 0)
            {
                for (int i = 0; i < managers.Count; i++)
                {
                    if (managers[i].AssignedVenueInstanceId == venueInstanceId)
                    {
                        currentId = managers[i].StaffId;
                        break;
                    }
                }
            }
            int currentIndex = -1;
            for (int i = 0; i < managers.Count; i++)
            {
                if (managers[i].StaffId == currentId) { currentIndex = i; break; }
            }
            for (int offset = 1; offset <= managers.Count; offset++)
            {
                StaffMemberState candidate = managers[(currentIndex + offset) % managers.Count];
                if (candidate.StaffId == currentId) continue;
                return AssignManager(state, candidate.StaffId, venueInstanceId);
            }
            return false;
        }

        /// <summary>Panelin oneerecegi prim: yarim maas, $25-$100 arasina kisitli.</summary>
        public static int GetBonusAmount(StaffMemberState member)
        {
            if (member == null || member.WagePerNight <= 0) return 25;
            int amount = member.WagePerNight / 2;
            if (amount < 25) amount = 25;
            if (amount > 100) amount = 100;
            return amount;
        }

        /// <summary>
        /// Panelin oneerecegi yeni maas: +%10 (en az $5), rol tavaninin 1,5
        /// katini asmaz (GiveRaise siniriyla ayni). Onerilemezse 0.
        /// </summary>
        public static int SuggestRaiseWage(IContentCatalog catalog, StaffMemberState member)
        {
            if (member == null) return 0;
            int step = Math.Max(5, member.WagePerNight / 10);
            int target = member.WagePerNight + step;
            if (catalog != null)
            {
                StaffRoleData role;
                if (catalog.TryGetStaffRoleByKind(member.RoleKind, out role) && role != null && role.WageMax > 0)
                {
                    int cap = role.WageMax * 3 / 2;
                    if (target > cap) target = cap;
                }
            }
            return target > member.WagePerNight ? target : 0;
        }

        /// <summary>Gizli ozellik goruntu adi; aciklanmadiysa her zaman "Unknown trait".</summary>
        public static string GetTraitDisplayName(StaffTrait trait, bool revealed)
        {
            if (!revealed || trait == StaffTrait.Unknown) return "Unknown trait";
            switch (trait)
            {
                case StaffTrait.Honest: return "Honest";
                case StaffTrait.LightFingers: return "Light fingers (steals from the till)";
                case StaffTrait.Informant: return "Informant (heat +3/night)";
                case StaffTrait.Bruiser: return "Bruiser (stops fights, scares guests)";
                case StaffTrait.Eager: return "Eager (learns fast)";
                case StaffTrait.Lazy: return "Lazy (tires quickly)";
                default: return "Unknown trait";
            }
        }

        /// <summary>
        /// Rolun aday havuzuna kapisi (StaffGenerator.GetEligibleRoles ile ayni
        /// kosullar): basamak, dalga, gerekli oda. Aciksa "" doner.
        /// </summary>
        public static string GetRoleGateReason(GameState state, IContentCatalog catalog, StaffRoleData role)
        {
            if (role == null) return "";
            VenueInstanceState venue = StaffGenerator.FindActiveVenue(state);
            int tier = venue != null ? (int)venue.Tier : 1;
            if (tier < 1) tier = 1;

            int minTier = role.MinTier <= 0 ? 1 : role.MinTier;
            if (minTier > tier) return "Tier " + minTier + " venue";

            int roleWave = role.Wave <= 0 ? 1 : role.Wave;
            int currentWave = StaffRoleDefaults.GameWaveForTier(tier);
            if (roleWave > currentWave) return "Wave " + roleWave + " content";

            if (role.HasRequiredRoom)
            {
                bool hasRoom = false;
                if (venue != null && venue.Rooms != null)
                {
                    for (int i = 0; i < venue.Rooms.Count; i++)
                    {
                        if (venue.Rooms[i] != null && venue.Rooms[i].Kind == role.RequiredRoomKind)
                        {
                            hasRoom = true;
                            break;
                        }
                    }
                }
                if (!hasRoom) return "Needs the " + RoomDisplayName(role.RequiredRoomKind) + " room";
            }
            return "";
        }

        /// <summary>Kapisi kapali rollerin "Rol adi — neden" satirlari (panel alt bilgisi).</summary>
        public static List<string> DescribeLockedRoles(GameState state, IContentCatalog catalog)
        {
            var result = new List<string>();
            List<StaffRoleData> roles = new List<StaffRoleData>();
            if (catalog != null && catalog.StaffRoles != null)
            {
                for (int i = 0; i < catalog.StaffRoles.Count; i++)
                {
                    if (catalog.StaffRoles[i] != null) roles.Add(catalog.StaffRoles[i]);
                }
            }
            if (roles.Count == 0) roles = StaffRoleDefaults.GetAll();
            for (int i = 0; i < roles.Count; i++)
            {
                string reason = GetRoleGateReason(state, catalog, roles[i]);
                if (reason.Length > 0)
                {
                    string name = !string.IsNullOrEmpty(roles[i].DisplayNameEn)
                        ? roles[i].DisplayNameEn : roles[i].Kind.ToString();
                    result.Add(name + " — " + reason);
                }
            }
            return result;
        }

        /// <summary>0-100 degerini metin cubuguna cevirir (or. 70 -> "#######---").</summary>
        public static string FormatMeter(int value, int segments)
        {
            if (segments <= 0) segments = 10;
            int clamped = Clamp(value, 0, 100);
            int filled = (int)Math.Round(clamped / 100f * segments);
            if (filled > segments) filled = segments;
            return new string('#', filled) + new string('-', segments - filled);
        }

        private static string RoomDisplayName(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.MainHall: return "Main Hall";
                case RoomKind.FrontParavan: return "Front Paravan";
                case RoomKind.ToiletCloakroom: return "Toilet & Cloakroom";
                case RoomKind.Bar: return "Bar";
                case RoomKind.SlotSalon: return "Slot Salon";
                case RoomKind.CashOffice: return "Cash Office";
                case RoomKind.HiddenEntrance: return "Hidden Entrance";
                case RoomKind.VipRoom: return "VIP Room";
                case RoomKind.Stage: return "Stage";
                default: return kind.ToString();
            }
        }

        /// <summary>Masaya (placement aynası ya da üye aynası üzerinden) bağlı krupiye; yoksa null.</summary>
        public static StaffMemberState GetAssignedDealer(GameState state, string placementId)
        {
            if (state == null || string.IsNullOrEmpty(placementId)) return null;
            VenueInstanceState venue;
            ItemPlacementState placement = FindPlacement(state, placementId, out venue);
            if (placement == null) return null;
            StaffMemberState member = FindStaff(state, placement.AssignedDealerStaffId);
            if (member != null) return member;
            if (state.Staff != null)
            {
                for (int i = 0; i < state.Staff.Count; i++)
                {
                    StaffMemberState s = state.Staff[i];
                    if (s != null && s.RoleKind == StaffRoleKind.Dealer && s.AssignedPlacementId == placementId)
                    {
                        return s;
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// BUG-R3-01 (a): boşta krupiyeyi mekânındaki ilk krupiyesiz,
        /// krupiye gerektiren masaya atar. Başarıda true.
        /// </summary>
        public static bool TryAutoAssignDealer(GameState state, StaffMemberState member, IContentCatalog catalog)
        {
            if (state == null || member == null || member.RoleKind != StaffRoleKind.Dealer
                || !string.IsNullOrEmpty(member.AssignedPlacementId)
                || IsOnLeaveTonight(state, member)
                || IsDealerBusyElsewhere(state, member, ""))
            {
                return false;
            }
            VenueInstanceState venue = FindVenue(state, member.AssignedVenueInstanceId);
            if (venue == null) venue = FindVenue(state, state.ActiveVenueInstanceId);
            if (venue == null && state.Venues != null)
            {
                for (int i = 0; i < state.Venues.Count; i++)
                {
                    if (state.Venues[i] != null && state.Venues[i].Status == VenueStatus.Active)
                    {
                        venue = state.Venues[i];
                        break;
                    }
                }
            }
            if (venue == null || venue.Rooms == null) return false;
            for (int r = 0; r < venue.Rooms.Count; r++)
            {
                RoomInstanceState room = venue.Rooms[r];
                if (room == null || room.Placements == null) continue;
                for (int p = 0; p < room.Placements.Count; p++)
                {
                    ItemPlacementState placement = room.Placements[p];
                    if (placement == null || placement.IsBroken) continue;
                    if (!VenueSnapshotCalculator.PlacementRequiresDealer(placement, catalog)) continue;
                    if (GetAssignedDealer(state, placement.PlacementId) != null) continue;
                    return AssignDealer(state, member.StaffId, placement.PlacementId);
                }
            }
            return false;
        }

        /// <summary>
        /// BUG-R3-01 (c): masanın krupiyesini, başka masaya atanmamış
        /// mekân krupiyeleri arasında (kadrodaki sırayla, sararak) döndürür.
        /// Başka boşta krupiye yoksa mevcut krupiye korunur, false döner.
        /// </summary>
        public static bool CycleDealerAssignment(GameState state, string placementId)
        {
            if (state == null || state.Staff == null || string.IsNullOrEmpty(placementId)) return false;
            VenueInstanceState venue;
            ItemPlacementState placement = FindPlacement(state, placementId, out venue);
            if (placement == null || venue == null) return false;

            List<StaffMemberState> dealers = new List<StaffMemberState>();
            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState s = state.Staff[i];
                if (s == null || s.RoleKind != StaffRoleKind.Dealer) continue;
                bool belongs = s.AssignedVenueInstanceId == venue.InstanceId
                    || string.IsNullOrEmpty(s.AssignedVenueInstanceId)
                    || s.AssignedPlacementId == placementId;
                if (belongs) dealers.Add(s);
            }
            if (dealers.Count == 0) return false;

            StaffMemberState current = GetAssignedDealer(state, placementId);
            int currentIndex = -1;
            if (current != null)
            {
                for (int i = 0; i < dealers.Count; i++)
                {
                    if (dealers[i].StaffId == current.StaffId) { currentIndex = i; break; }
                }
            }
            for (int offset = 1; offset <= dealers.Count; offset++)
            {
                int index = currentIndex + offset;
                if (index >= dealers.Count) index -= dealers.Count * (index / Math.Max(1, dealers.Count));
                StaffMemberState candidate = dealers[index];
                if (candidate.StaffId == (current != null ? current.StaffId : "")) continue;
                if (IsOnLeaveTonight(state, candidate))
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(candidate.AssignedPlacementId)
                    && candidate.AssignedPlacementId != placementId)
                {
                    continue;
                }
                if (IsDealerBusyElsewhere(state, candidate, placementId))
                {
                    continue;
                }
                return AssignDealer(state, candidate.StaffId, placementId);
            }
            return false;
        }

        /// <summary>
        /// BUG-R3-01 (d): bu gece snapshot'ında kapalı kalan krupiyesiz
        /// masa yerleştirme kimlikleri (gece açılışı uyarısı için).
        /// </summary>
        public static List<string> FindDealerlessPlacementIds(GameState state, IContentCatalog catalog)
        {
            List<string> result = new List<string>();
            if (state == null) return result;
            VenueInstanceState venue = VenueSnapshotCalculator.FindActiveVenue(state);
            if (venue == null) return result;
            VenueNightSnapshot snap = VenueSnapshotCalculator.Calculate(state, venue, catalog);
            for (int i = 0; i < snap.AllPlacements.Count; i++)
            {
                VenuePlacementSnapshot ps = snap.AllPlacements[i];
                if (ps == null || ps.Item == null || ps.Placement == null || ps.IsActiveGame) continue;
                if (ps.Placement.IsBroken) continue;
                if (!VenueSnapshotCalculator.PlacementRequiresDealer(ps.Placement, catalog)) continue;
                result.Add(ps.Placement.PlacementId);
            }
            return result;
        }

        /// <summary>Personel bu gece izinli mi? (üye bayrağı ya da TonightPlan izin listesi)</summary>
        public static bool IsOnLeaveTonight(GameState state, StaffMemberState member)
        {
            if (member == null) return false;
            if (member.IsOnLeaveTonight) return true;
            return state != null && state.TonightPlan != null && state.TonightPlan.StaffOnLeaveIds != null
                && !string.IsNullOrEmpty(member.StaffId)
                && state.TonightPlan.StaffOnLeaveIds.Contains(member.StaffId);
        }

        /// <summary>Krupiyeyi hedef masa dışında bir yerleştirme iddia ediyor mu? (üye ya da masa aynası)</summary>
        private static bool IsDealerBusyElsewhere(GameState state, StaffMemberState member, string exceptPlacementId)
        {
            if (state == null || member == null) return false;
            if (!string.IsNullOrEmpty(member.AssignedPlacementId)
                && member.AssignedPlacementId != exceptPlacementId)
            {
                return true;
            }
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
                            if (placement != null && placement.AssignedDealerStaffId == member.StaffId
                                && placement.PlacementId != exceptPlacementId)
                            {
                                return true;
                            }
                        }
                    }
                }
            }
            return false;
        }

        private static void ClearDealerMirrors(GameState state, string staffId)
        {
            if (state == null || state.Venues == null || string.IsNullOrEmpty(staffId)) return;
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
                        if (room.Placements[p] != null && room.Placements[p].AssignedDealerStaffId == staffId)
                        {
                            room.Placements[p].AssignedDealerStaffId = "";
                        }
                    }
                }
            }
        }

        public static void ClearAssignments(GameState state, string staffId)
        {
            if (state == null || string.IsNullOrEmpty(staffId) || state.Venues == null)
            {
                return;
            }
            for (int v = 0; v < state.Venues.Count; v++)
            {
                VenueInstanceState venue = state.Venues[v];
                if (venue == null) continue;
                if (venue.ManagerStaffId == staffId) venue.ManagerStaffId = "";
                if (venue.Rooms == null) continue;
                for (int r = 0; r < venue.Rooms.Count; r++)
                {
                    RoomInstanceState room = venue.Rooms[r];
                    if (room == null || room.Placements == null) continue;
                    for (int p = 0; p < room.Placements.Count; p++)
                    {
                        if (room.Placements[p] != null && room.Placements[p].AssignedDealerStaffId == staffId)
                        {
                            room.Placements[p].AssignedDealerStaffId = "";
                        }
                    }
                }
            }
        }

        public static VenueInstanceState FindVenue(GameState state, string venueInstanceId)
        {
            if (state == null || state.Venues == null || string.IsNullOrEmpty(venueInstanceId))
            {
                return null;
            }
            for (int i = 0; i < state.Venues.Count; i++)
            {
                if (state.Venues[i] != null && state.Venues[i].InstanceId == venueInstanceId)
                {
                    return state.Venues[i];
                }
            }
            return null;
        }

        public static ItemPlacementState FindPlacement(GameState state, string placementId, out VenueInstanceState venue)
        {
            venue = null;
            if (state == null || state.Venues == null || string.IsNullOrEmpty(placementId))
            {
                return null;
            }
            for (int v = 0; v < state.Venues.Count; v++)
            {
                VenueInstanceState candidateVenue = state.Venues[v];
                if (candidateVenue == null || candidateVenue.Rooms == null) continue;
                for (int r = 0; r < candidateVenue.Rooms.Count; r++)
                {
                    RoomInstanceState room = candidateVenue.Rooms[r];
                    if (room == null || room.Placements == null) continue;
                    for (int p = 0; p < room.Placements.Count; p++)
                    {
                        if (room.Placements[p] != null && room.Placements[p].PlacementId == placementId)
                        {
                            venue = candidateVenue;
                            return room.Placements[p];
                        }
                    }
                }
            }
            return null;
        }

        private static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
