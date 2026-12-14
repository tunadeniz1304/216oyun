using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Gece başında alınan mekân anlık görüntüsü (ARCH §1.1). Metrikler VenueMetrics
    /// önbelleğinden değil, yerleştirme listesinden + katalogdan yeniden hesaplanır;
    /// böylece bayat önbellek gece ekonomisini bozmaz.
    /// </summary>
    public class VenueNightSnapshot
    {
        public VenueInstanceState Venue;
        public VenueDefinitionData Definition;
        public VenueTier Tier;
        public Neighborhood Neighborhood;
        public int Attraction;
        public int Comfort;
        public int Security;
        public int Concealment;
        public int TotalCapacity;
        public int Rent;
        public int Electricity;
        public int Maintenance;
        public int WagesDue;
        public bool HasBar;
        public bool HasBarRoom;
        public bool HasBarCounter;
        public bool HasBartender;
        public bool HasWaiter;
        public bool HasAccountant;
        public bool HasTechnician;
        public bool HasVipRoom;
        public bool HasStageRoom;
        public bool HasArtist;
        public float BarRevenuePerCustomer;
        public int ActiveMachineCount;
        public List<VenuePlacementSnapshot> ActiveGamePlacements = new List<VenuePlacementSnapshot>();
        public List<VenuePlacementSnapshot> AllPlacements = new List<VenuePlacementSnapshot>();
        public List<StaffMemberState> WorkingStaff = new List<StaffMemberState>();
        public List<StaffMemberState> OnLeaveStaff = new List<StaffMemberState>();
    }

    /// <summary>Yerleştirmenin gece hesabına giren hâli. Placement, GameState'teki gerçek nesnedir.</summary>
    public class VenuePlacementSnapshot
    {
        public ItemPlacementState Placement;
        public ItemDefinitionData Item;
        public GameKind GameKind;
        public bool IsActiveGame;
        public bool IsRiggedEffective;
        public float HouseEdge;
        public float DealerLossRatio;
        public StaffMemberState Dealer;
        public int ElectricityCost;
        public int MaintenanceCost;
    }

    public static class VenueSnapshotCalculator
    {
        public static VenueNightSnapshot Calculate(GameState state, VenueInstanceState venue, IContentCatalog catalog)
        {
            VenueNightSnapshot snap = new VenueNightSnapshot();
            snap.Venue = venue;
            if (venue == null)
            {
                snap.Tier = VenueTier.Street;
                return snap;
            }

            BalanceConfigData balance = catalog != null && catalog.Balance != null
                ? catalog.Balance : new BalanceConfigData();
            snap.Tier = venue.Tier == VenueTier.Street ? VenueTier.Tier1 : venue.Tier;
            snap.Neighborhood = venue.Neighborhood;

            VenueDefinitionData def;
            if (catalog != null && catalog.TryGetVenue(venue.VenueDefinitionId, out def))
            {
                snap.Definition = def;
                snap.Rent = Math.Max(0, def.BaseRentPerNight);
            }

            // Basamak kabuğu: güvenlik ve gizlilik tabanları (BALANCE Bölüm 6).
            snap.Security += EconomyBalanceDefaults.VenueBaseSecurity(snap.Tier);
            snap.Concealment += EconomyBalanceDefaults.VenueBasePrivacy(snap.Tier);

            HashSet<string> onLeave = BuildOnLeaveSet(state);
            // Aynı krupiye birden çok masanın yedeği sayılamaz (BUG-R3-01 yedeği).
            HashSet<string> claimedDealers = new HashSet<string>();
            ClassifyStaff(state, venue, onLeave, snap);
            ApplyStaffScores(snap);
            snap.WagesDue = SumWages(snap.WorkingStaff);

            if (venue.Rooms == null)
            {
                return snap;
            }

            for (int r = 0; r < venue.Rooms.Count; r++)
            {
                RoomInstanceState room = venue.Rooms[r];
                if (room == null)
                {
                    continue;
                }
                ApplyRoomBonuses(room, catalog, snap);
                ApplyRenovations(room.CompletedRenovationIds, catalog, snap);

                int themeDecorCount = 0;
                if (room.Placements != null)
                {
                    for (int p = 0; p < room.Placements.Count; p++)
                    {
                        ItemPlacementState placement = room.Placements[p];
                        if (placement == null)
                        {
                            continue;
                        }
                        VenuePlacementSnapshot ps = BuildPlacementSnapshot(state, venue, room, placement, catalog, balance, snap, onLeave, claimedDealers);
                        snap.AllPlacements.Add(ps);
                        if (ps.Item != null && !placement.IsBroken && IsDecor(ps.Item))
                        {
                            if (PlacementTheme(placement, ps.Item) == room.ActiveTheme && room.ActiveTheme != ThemeKind.None)
                            {
                                themeDecorCount++;
                            }
                        }
                    }
                }
                ApplyThemeBonus(room, themeDecorCount, catalog, snap);
            }

            ApplyRenovations(venue.CompletedRenovationIds, catalog, snap);
            if (snap.HasStageRoom && snap.HasArtist)
            {
                snap.Attraction += EconomyBalanceDefaults.PerformerAttractionBonus;
            }
            ComputeDrinkFactor(snap);
            return snap;
        }

        public static VenueInstanceState FindActiveVenue(GameState state)
        {
            if (state == null || state.Venues == null)
            {
                return null;
            }
            if (!string.IsNullOrEmpty(state.ActiveVenueInstanceId))
            {
                for (int i = 0; i < state.Venues.Count; i++)
                {
                    VenueInstanceState v = state.Venues[i];
                    if (v != null && v.InstanceId == state.ActiveVenueInstanceId)
                    {
                        return v;
                    }
                }
            }
            for (int i = 0; i < state.Venues.Count; i++)
            {
                VenueInstanceState v = state.Venues[i];
                if (v != null && v.Status == VenueStatus.Active)
                {
                    return v;
                }
            }
            return null;
        }

        private static VenuePlacementSnapshot BuildPlacementSnapshot(
            GameState state, VenueInstanceState venue, RoomInstanceState room,
            ItemPlacementState placement, IContentCatalog catalog, BalanceConfigData balance,
            VenueNightSnapshot snap, HashSet<string> onLeave, HashSet<string> claimedDealers)
        {
            VenuePlacementSnapshot ps = new VenuePlacementSnapshot();
            ps.Placement = placement;

            ItemDefinitionData item;
            if (catalog == null || !catalog.TryGetItem(placement.ItemDefinitionId, out item) || item == null)
            {
                ps.Item = null;
                ps.IsActiveGame = false;
                return ps;
            }
            ps.Item = item;
            ps.GameKind = placement.GameKind != GameKind.None ? placement.GameKind : item.GameKind;

            if (placement.IsBroken)
            {
                // Bozuk eşya: cazibe/konfor/gider üretmez, kapasiteye girmez.
                return ps;
            }

            // Elektrik tadilatı yokken makine sınırı (BALANCE 2.1): sınırı aşan makine kapalıdır.
            bool isGameMachine = item.IsMachine && item.Category == ItemCategory.Game;
            if (isGameMachine && !venue.ElectricalInstalled
                && snap.ActiveMachineCount >= Math.Max(0, balance.MaxMachinesWithoutElectrical))
            {
                return ps;
            }
            if (isGameMachine)
            {
                snap.ActiveMachineCount++;
            }

            snap.Attraction += item.Attraction;
            snap.Comfort += item.Comfort;
            snap.Security += item.Security;
            snap.Concealment += item.Concealment;

            // Gecelik eşya gideri (BALANCE 2.3 "Elektrik ve işletme"): tüm eşyaların
            // NightlyUpkeep toplamı. Bakım kalemi yalnızca o gece bozulanların onarımıdır
            // ve CompleteNight'ta eklenir; snapshot'ta Maintenance 0'dır.
            ps.ElectricityCost = Math.Max(0, item.NightlyUpkeep);
            snap.Electricity += ps.ElectricityCost;

            if (item.Category == ItemCategory.Game && item.Capacity > 0)
            {
                GameDefinitionData gameDef = FindGameDef(placement, item, catalog);
                bool requiresDealer = PlacementRequiresDealer(placement, item, catalog);
                StaffMemberState dealer = requiresDealer
                    ? FindDealer(state, venue, placement, snap.WorkingStaff, claimedDealers) : null;

                if (!requiresDealer || dealer != null)
                {
                    ps.IsActiveGame = true;
                    ps.Dealer = dealer;
                    ps.HouseEdge = ResolveHouseEdge(placement, item, gameDef, balance, state != null && state.TonightPlan != null && state.TonightPlan.DisableRiggingTonight, ps);
                    ps.DealerLossRatio = dealer != null
                        ? Clamp((5 - dealer.Skill) * EconomyBalanceDefaults.DealerLossPerMissingSkillPoint, 0f, 0.5f)
                        : 0f;
                    snap.TotalCapacity += Math.Max(0, item.Capacity);
                    snap.ActiveGamePlacements.Add(ps);
                }
            }

            if (room.Kind == RoomKind.Bar)
            {
                snap.HasBarRoom = true;
            }
            if (IsBarItem(item))
            {
                snap.HasBarCounter = true;
            }

            return ps;
        }

        private static float ResolveHouseEdge(ItemPlacementState placement, ItemDefinitionData item,
            GameDefinitionData gameDef, BalanceConfigData balance, bool riggingDisabled, VenuePlacementSnapshot ps)
        {
            float edge;
            if (placement.TargetRtp > 0.01f && placement.TargetRtp < 1f)
            {
                edge = 1f - placement.TargetRtp;
            }
            else if (item.IsMachine && gameDef != null && gameDef.DefaultRtp > 0f && gameDef.DefaultRtp < 1f)
            {
                edge = 1f - gameDef.DefaultRtp;
            }
            else
            {
                RuleVariantData variant = FindVariant(gameDef, placement.RuleVariantId);
                if (variant != null)
                {
                    edge = variant.HouseEdge;
                }
                else if (gameDef != null && gameDef.RuleVariants != null && gameDef.RuleVariants.Count > 0)
                {
                    edge = gameDef.RuleVariants[0].HouseEdge;
                }
                else
                {
                    edge = EconomyBalanceDefaults.FallbackHouseEdge;
                }
            }

            bool canRig = gameDef == null || gameDef.CanBeRigged;
            ps.IsRiggedEffective = placement.IsRigged && canRig && !riggingDisabled;
            if (ps.IsRiggedEffective)
            {
                edge += balance.RigHouseEdgeBonus;
            }
            return Clamp(edge, 0f, 0.9f);
        }

        private static GameDefinitionData FindGameDef(ItemPlacementState placement, ItemDefinitionData item, IContentCatalog catalog)
        {
            GameDefinitionData def;
            GameKind kind = placement.GameKind != GameKind.None ? placement.GameKind : item.GameKind;
            if (catalog != null && kind != GameKind.None && catalog.TryGetGameByKind(kind, out def))
            {
                return def;
            }
            return null;
        }

        private static RuleVariantData FindVariant(GameDefinitionData gameDef, string ruleVariantId)
        {
            if (gameDef == null || gameDef.RuleVariants == null || string.IsNullOrEmpty(ruleVariantId))
            {
                return null;
            }
            for (int i = 0; i < gameDef.RuleVariants.Count; i++)
            {
                if (gameDef.RuleVariants[i] != null && gameDef.RuleVariants[i].Id == ruleVariantId)
                {
                    return gameDef.RuleVariants[i];
                }
            }
            return null;
        }

        /// <summary>Krupiye gerektiren masa oyunu türleri (katalogsuz yedek denetim).</summary>
        public static bool IsDealerGameKind(GameKind kind)
        {
            return kind == GameKind.HiLo || kind == GameKind.StreetCraps
                || kind == GameKind.Roulette || kind == GameKind.Blackjack;
        }

        /// <summary>
        /// Yerleştirme krupiye gerektiriyor mu? Katalog varsa eşya/oyun
        /// tanımından, yoksa masa oyunu türünden bakılır (BUG-R3-01).
        /// </summary>
        public static bool PlacementRequiresDealer(ItemPlacementState placement, ItemDefinitionData item, IContentCatalog catalog)
        {
            if (placement == null) return false;
            if (item != null && item.RequiresDealer) return true;
            GameKind kind = placement.GameKind != GameKind.None
                ? placement.GameKind : (item != null ? item.GameKind : GameKind.None);
            if (catalog != null)
            {
                GameDefinitionData gameDef;
                if (catalog.TryGetGameByKind(kind, out gameDef) && gameDef != null && gameDef.RequiresDealer)
                {
                    return true;
                }
                if (item != null) return false;
            }
            return IsDealerGameKind(kind);
        }

        public static bool PlacementRequiresDealer(ItemPlacementState placement, IContentCatalog catalog)
        {
            if (placement == null) return false;
            ItemDefinitionData item = null;
            if (catalog != null)
            {
                catalog.TryGetItem(placement.ItemDefinitionId, out item);
            }
            return PlacementRequiresDealer(placement, item, catalog);
        }

        private static StaffMemberState FindDealer(GameState state, VenueInstanceState venue, ItemPlacementState placement, List<StaffMemberState> workingStaff, HashSet<string> claimedDealers)
        {
            for (int i = 0; i < workingStaff.Count; i++)
            {
                StaffMemberState s = workingStaff[i];
                if (s.RoleKind != StaffRoleKind.Dealer)
                {
                    continue;
                }
                // Açık atama aynası da olsa aynı krupiye ikinci masaya
                // verilemez; bu masa sıradaki boşta krupiyeye (yedek) düşer.
                if (claimedDealers.Contains(s.StaffId))
                {
                    continue;
                }
                if (!string.IsNullOrEmpty(placement.AssignedDealerStaffId) && s.StaffId == placement.AssignedDealerStaffId)
                {
                    claimedDealers.Add(s.StaffId);
                    return s;
                }
                if (!string.IsNullOrEmpty(s.AssignedPlacementId) && s.AssignedPlacementId == placement.PlacementId)
                {
                    claimedDealers.Add(s.StaffId);
                    return s;
                }
            }
            // BUG-R3-01 yedeği: masaya atanmamış ama bu mekânda çalışan bir
            // krupiye varsa gece onu kullanır; aynı krupiye iki masaya
            // yedeklenemez. Asıl düzeltme atamanın kendisidir (StaffManager /
            // BuildVenueService); bu yol eski kayıtları kurtarır.
            for (int i = 0; i < workingStaff.Count; i++)
            {
                StaffMemberState s = workingStaff[i];
                if (s.RoleKind != StaffRoleKind.Dealer || !string.IsNullOrEmpty(s.AssignedPlacementId))
                {
                    continue;
                }
                if (s.AssignedVenueInstanceId != venue.InstanceId
                    && !string.IsNullOrEmpty(s.AssignedVenueInstanceId))
                {
                    continue;
                }
                if (!claimedDealers.Add(s.StaffId))
                {
                    continue;
                }
                return s;
            }
            return null;
        }

        private static void ApplyRoomBonuses(RoomInstanceState room, IContentCatalog catalog, VenueNightSnapshot snap)
        {
            MarkRoomKinds(room.Kind, snap);
            RoomDefinitionData def;
            if (catalog == null || string.IsNullOrEmpty(room.RoomDefinitionId)
                || !catalog.TryGetRoom(room.RoomDefinitionId, out def) || def == null)
            {
                return;
            }
            MarkRoomKinds(def.Kind, snap);
            snap.Attraction += def.AttractionBonus;
            snap.Comfort += def.ComfortBonus;
            snap.Security += def.SecurityBonus;
            snap.Concealment += def.ConcealmentBonus;
            snap.TotalCapacity += Math.Max(0, def.CapacityBonus);
            snap.Rent += Math.Max(0, def.NightlyRentIncrease);
        }

        private static void MarkRoomKinds(RoomKind kind, VenueNightSnapshot snap)
        {
            if (kind == RoomKind.Bar) snap.HasBarRoom = true;
            if (kind == RoomKind.VipRoom) snap.HasVipRoom = true;
            if (kind == RoomKind.Stage) snap.HasStageRoom = true;
        }

        private static void ApplyStaffScores(VenueNightSnapshot snap)
        {
            // Personel skor katkıları (BALANCE Bölüm 6): güvenlik görevlisi ve kapı
            // görevlisi yeteneği kadar güvenlik, temizlikçi yeteneği kadar konfor.
            for (int i = 0; i < snap.WorkingStaff.Count; i++)
            {
                StaffMemberState s = snap.WorkingStaff[i];
                switch (s.RoleKind)
                {
                    case StaffRoleKind.Security:
                    case StaffRoleKind.Doorman:
                        snap.Security += Math.Max(0, s.Skill) * 2;
                        break;
                    case StaffRoleKind.Cleaner:
                        snap.Comfort += Math.Max(0, s.Skill);
                        break;
                    case StaffRoleKind.Bartender:
                        snap.HasBartender = true;
                        break;
                    case StaffRoleKind.Waiter:
                        snap.HasWaiter = true;
                        break;
                    case StaffRoleKind.Accountant:
                        snap.HasAccountant = true;
                        break;
                    case StaffRoleKind.Technician:
                        snap.HasTechnician = true;
                        break;
                    case StaffRoleKind.Artist:
                        snap.HasArtist = true;
                        break;
                }
            }
        }

        private static void ApplyRenovations(List<string> renovationIds, IContentCatalog catalog, VenueNightSnapshot snap)
        {
            if (renovationIds == null || catalog == null)
            {
                return;
            }
            for (int i = 0; i < renovationIds.Count; i++)
            {
                RenovationDefinitionData def;
                if (catalog.TryGetRenovation(renovationIds[i], out def) && def != null)
                {
                    snap.Comfort += def.ComfortBonus;
                    snap.Attraction += def.AttractionBonus;
                    snap.Concealment += def.ConcealmentBonus;
                }
            }
        }

        private static void ApplyThemeBonus(RoomInstanceState room, int themeDecorCount, IContentCatalog catalog, VenueNightSnapshot snap)
        {
            if (room.ActiveTheme == ThemeKind.None || catalog == null)
            {
                return;
            }
            ThemeDefinitionData theme;
            if (catalog.TryGetTheme(room.ActiveTheme, out theme) && theme != null
                && themeDecorCount >= Math.Max(1, theme.RequiredDecorCount))
            {
                snap.Attraction += theme.AttractionBonus;
            }
        }

        private static void ClassifyStaff(GameState state, VenueInstanceState venue, HashSet<string> onLeave, VenueNightSnapshot snap)
        {
            if (state == null || state.Staff == null)
            {
                return;
            }
            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState s = state.Staff[i];
                if (s == null)
                {
                    continue;
                }
                // Ataması boş personel yalnızca aktif mekâna sayılır; pasif mekânlarda
                // aynı kişi ikinci kez ücretlendirilmez.
                bool belongs = s.AssignedVenueInstanceId == venue.InstanceId
                    || (string.IsNullOrEmpty(s.AssignedVenueInstanceId) && venue.Status == VenueStatus.Active);
                if (!belongs)
                {
                    continue;
                }
                if (s.IsOnLeaveTonight || (!string.IsNullOrEmpty(s.StaffId) && onLeave.Contains(s.StaffId)))
                {
                    snap.OnLeaveStaff.Add(s);
                }
                else
                {
                    snap.WorkingStaff.Add(s);
                }
            }
        }

        private static void ComputeDrinkFactor(VenueNightSnapshot snap)
        {
            // Bar geliri (BALANCE 2.2): bar odası + bar tezgâhı + barmen varsa açık sayılır.
            snap.BarRevenuePerCustomer = 0f;
            snap.HasBar = false;
            if (snap.HasBarRoom && snap.HasBarCounter && snap.HasBartender)
            {
                float perCustomer = EconomyBalanceDefaults.BarGrossSpendPerCustomer
                    * EconomyBalanceDefaults.BarNetMarginFraction;
                if (snap.HasWaiter)
                {
                    perCustomer *= EconomyBalanceDefaults.WaiterBarMultiplier;
                }
                snap.BarRevenuePerCustomer = perCustomer;
                snap.HasBar = true;
            }
        }

        private static HashSet<string> BuildOnLeaveSet(GameState state)
        {
            HashSet<string> set = new HashSet<string>();
            if (state != null && state.TonightPlan != null && state.TonightPlan.StaffOnLeaveIds != null)
            {
                for (int i = 0; i < state.TonightPlan.StaffOnLeaveIds.Count; i++)
                {
                    set.Add(state.TonightPlan.StaffOnLeaveIds[i]);
                }
            }
            return set;
        }

        private static int SumWages(List<StaffMemberState> staff)
        {
            int total = 0;
            for (int i = 0; i < staff.Count; i++)
            {
                total += Math.Max(0, staff[i].WagePerNight);
            }
            return total;
        }

        private static bool IsDecor(ItemDefinitionData item)
        {
            return item.Category == ItemCategory.Decor || item.Theme != ThemeKind.None;
        }

        private static ThemeKind PlacementTheme(ItemPlacementState placement, ItemDefinitionData item)
        {
            ThemeKind parsed;
            if (!string.IsNullOrEmpty(placement.ThemeKindId) && Enum.TryParse(placement.ThemeKindId, out parsed))
            {
                return parsed;
            }
            return item.Theme;
        }

        private static bool IsBarItem(ItemDefinitionData item)
        {
            return item.Category == ItemCategory.Service
                && !string.IsNullOrEmpty(item.Id)
                && item.Id.IndexOf("bar", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static float Clamp(float v, float min, float max)
        {
            if (float.IsNaN(v)) return min;
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
