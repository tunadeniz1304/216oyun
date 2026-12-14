using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    public enum RelocationItemHandling
    {
        TransportItems = 0,
        SellItems = 1
    }

    [Serializable]
    public class RelocationExecutionResult
    {
        public bool Success = false;
        public string ReasonCode = "";
        public int SaleValue = 0;
        public int TransportCost = 0;
        public int ItemSaleProceeds = 0;
        public int NewVenuePurchasePrice = 0;
        public bool OldVenueKeptAsPassive = false;
        public string NewVenueInstanceId = "";
    }

    /// <summary>
    /// Taşınma hesabı (D-12 / ARCH §6.3). Arayüz imzasında katalog bulunmadığı
    /// için nakliye hesabı kurucuya verilen katalogla çalışır; katalogsız
    /// örnekte nakliye bedeli 0 döner. Satış değeri yalnızca mekân kabuğu
    /// (tanım satın alma bedeli) üzerinden hesaplanır; eşyalar taşınırsa
    /// ayrıca %10 nakliye, satılırsa %50 satış geliri uygulanır (yönetici katmanı).
    /// </summary>
    public class RelocationCalculator : IRelocationCalculator
    {
        /// <summary>Taşınmada personel moral düşüşü. BalanceConfigData karşılığı yok; WP0'a alan önerilir.</summary>
        public const int RelocationMoraleDrop = 10;

        private readonly IContentCatalog _catalog;
        private readonly GridValidator _validator = new GridValidator();

        public RelocationCalculator(IContentCatalog catalog = null)
        {
            _catalog = catalog;
        }

        public bool CanRelocate(GameState state, VenueDefinitionData target, out string reasonCode)
        {
            return CanRelocate(state, target,
                _catalog != null ? _catalog.Balance : null, out reasonCode);
        }

        private bool CanRelocate(GameState state, VenueDefinitionData target,
            BalanceConfigData balance, out string reasonCode)
        {
            reasonCode = "";
            if (state == null || target == null)
            {
                reasonCode = "invalid_argument";
                return false;
            }

            VenueInstanceState activeVenue = FindActiveVenue(state);
            // Acilis kurali harita listesiyle ayni olmali (D-07): bayrak VEYA
            // nakit esigi (BuildCityMapService.IsUnlocked). Yalniz bayraga
            // bakmak, nakitle haritaya yonlendirilmis oyuncuyu kilitliyordu.
            bool cityMapUnlocked = BuildCityMapService.IsUnlocked(state, balance);
            if (activeVenue == null && !cityMapUnlocked)
            {
                reasonCode = "city_map_locked";
                return false;
            }

            if (state.Venues != null)
            {
                foreach (VenueInstanceState owned in state.Venues)
                {
                    if (owned != null && owned.Status != VenueStatus.Sold
                        && owned.VenueDefinitionId == target.Id)
                    {
                        reasonCode = "already_owned";
                        return false;
                    }
                }
            }

            if (activeVenue != null && (int)target.Tier != (int)activeVenue.Tier + 1)
            {
                reasonCode = "tier_skip";
                return false;
            }

            return true;
        }

        public int CalculateSaleValue(VenueInstanceState oldVenue, VenueDefinitionData oldDefinition,
            BalanceConfigData balance)
        {
            if (oldVenue == null || oldDefinition == null || balance == null)
            {
                return 0;
            }

            float ratio = (int)oldVenue.Tier <= (int)VenueTier.Tier1
                ? balance.RelocationSaleRatioEarly
                : balance.RelocationSaleRatioLate;
            return (int)Math.Round(oldDefinition.PurchasePrice * ratio);
        }

        public int CalculateTransportCost(GameState state, BalanceConfigData balance)
        {
            return CalculateTransportCost(state, balance, _catalog);
        }

        public int CalculateTransportCost(GameState state, BalanceConfigData balance, IContentCatalog catalog)
        {
            if (state == null || balance == null || catalog == null)
            {
                return 0;
            }

            VenueInstanceState activeVenue = FindActiveVenue(state);
            if (activeVenue == null)
            {
                return 0;
            }

            long totalValue = 0;
            foreach (ItemPlacementState placement in EnumeratePlacements(activeVenue))
            {
                totalValue += BuildPricing.GetPlacementValue(placement, catalog, balance);
            }

            return (int)Math.Round(totalValue * balance.ItemTransportCostRatio);
        }

        public int CalculateItemSaleProceeds(VenueInstanceState venue, IContentCatalog catalog, BalanceConfigData balance)
        {
            if (venue == null || catalog == null || balance == null)
            {
                return 0;
            }

            int proceeds = 0;
            foreach (ItemPlacementState placement in EnumeratePlacements(venue))
            {
                proceeds += BuildPricing.GetSellValue(placement, catalog, balance);
            }

            return proceeds;
        }

        /// <summary>
        /// D-12: 1-&gt;2 geçişinde eski mekân her koşulda satılır. 2-&gt;3 ve
        /// sonrasında müdür atanmışsa mekân Passive olarak elde tutulur.
        /// </summary>
        public bool ShouldKeepAsPassive(VenueInstanceState oldVenue, VenueDefinitionData target)
        {
            if (oldVenue == null || target == null)
            {
                return false;
            }

            if ((int)oldVenue.Tier < (int)VenueTier.Tier2)
            {
                return false;
            }

            return !string.IsNullOrEmpty(oldVenue.ManagerStaffId);
        }

        /// <summary>
        /// Taşınacak eşyaları, henüz duruma eklenmemiş yeni mekân prototipine
        /// yerleştirir. Önce aynı oda türündeki odada aynı konum denenir,
        /// tutmazsa tüm odalarda satır sırası taranır. Sığmayan eşya varsa
        /// prototip yarıda kalabilir; çağıran vazgeçmelidir (durum değişmez).
        /// </summary>
        public bool TryPlanItemTransport(GameState state, VenueInstanceState oldVenue,
            VenueInstanceState newVenuePrototype, IContentCatalog catalog, out string reasonCode)
        {
            reasonCode = "";
            if (state == null || oldVenue == null || newVenuePrototype == null || catalog == null)
            {
                reasonCode = "invalid_argument";
                return false;
            }

            var ordered = new List<KeyValuePair<RoomInstanceState, ItemPlacementState>>();
            if (oldVenue.Rooms != null)
            {
                foreach (RoomInstanceState room in oldVenue.Rooms)
                {
                    if (room == null || room.Placements == null)
                    {
                        continue;
                    }

                    foreach (ItemPlacementState placement in room.Placements)
                    {
                        if (placement != null)
                        {
                            ordered.Add(new KeyValuePair<RoomInstanceState, ItemPlacementState>(room, placement));
                        }
                    }
                }
            }

            foreach (KeyValuePair<RoomInstanceState, ItemPlacementState> entry in ordered)
            {
                ItemPlacementState source = entry.Value;
                ItemPlacementState clone = BuildVenueService.ClonePlacement(source);
                RoomInstanceState targetRoom = null;

                RoomInstanceState sameKindRoom = FindRoomByKind(newVenuePrototype, entry.Key.Kind);
                if (sameKindRoom != null
                    && IsPlacementValid(state, newVenuePrototype, sameKindRoom, clone, catalog))
                {
                    targetRoom = sameKindRoom;
                }
                else
                {
                    targetRoom = FindFirstFittingRoom(state, newVenuePrototype, clone, catalog);
                }

                if (targetRoom == null)
                {
                    reasonCode = "items_do_not_fit";
                    return false;
                }

                if (targetRoom.Placements == null)
                {
                    targetRoom.Placements = new List<ItemPlacementState>();
                }

                targetRoom.Placements.Add(clone);
            }

            BuildMetricsCalculator.Recalculate(newVenuePrototype, catalog);
            return true;
        }

        /// <summary>
        /// Taşınmayı uygular (saf): satın alma bedeli, eski mekân satışı veya
        /// pasif elde tutma, eşya nakliyesi/satışı, ısı yarılanması ve personel
        /// atama/moral güncellemeleri. Ön doğrulama geçmezse durum değişmez.
        /// </summary>
        public bool ExecuteRelocation(GameState state, VenueDefinitionData target,
            RelocationItemHandling handling, IContentCatalog catalog, out RelocationExecutionResult result)
        {
            result = new RelocationExecutionResult();
            if (state == null || target == null || catalog == null || catalog.Balance == null)
            {
                result.ReasonCode = "invalid_argument";
                return false;
            }

            string reason;
            if (!CanRelocate(state, target, catalog.Balance, out reason))
            {
                result.ReasonCode = reason;
                return false;
            }

            VenueInstanceState oldVenue = FindActiveVenue(state);
            VenueDefinitionData oldDefinition = null;
            if (oldVenue != null)
            {
                catalog.TryGetVenue(oldVenue.VenueDefinitionId, out oldDefinition);
            }

            bool passive = oldVenue != null && ShouldKeepAsPassive(oldVenue, target);
            int saleValue = (!passive && oldVenue != null)
                ? CalculateSaleValue(oldVenue, oldDefinition, catalog.Balance)
                : 0;
            int transportCost = 0;
            int itemSaleProceeds = 0;

            VenueInstanceState newVenue = BuildVenueService.CreateVenueInstance(target, catalog, target.DisplayNameEn);
            if (newVenue == null)
            {
                result.ReasonCode = "venue_create_failed";
                return false;
            }

            if (oldVenue != null && !passive)
            {
                if (handling == RelocationItemHandling.TransportItems)
                {
                    transportCost = CalculateTransportCost(state, catalog.Balance, catalog);
                    string planReason;
                    if (!TryPlanItemTransport(state, oldVenue, newVenue, catalog, out planReason))
                    {
                        result.ReasonCode = planReason;
                        return false;
                    }
                }
                else
                {
                    itemSaleProceeds = CalculateItemSaleProceeds(oldVenue, catalog, catalog.Balance);
                }
            }

            int netCash = state.Resources.Cash + saleValue + itemSaleProceeds
                - target.PurchasePrice - transportCost;
            if (netCash < 0)
            {
                result.ReasonCode = "insufficient_cash";
                return false;
            }

            var disposedPlacementIds = new HashSet<string>();
            if (oldVenue != null && !passive)
            {
                foreach (ItemPlacementState placement in EnumeratePlacements(oldVenue))
                {
                    disposedPlacementIds.Add(placement.PlacementId);
                }
            }

            if (oldVenue != null)
            {
                if (passive)
                {
                    oldVenue.Status = VenueStatus.Passive;
                }
                else
                {
                    oldVenue.Status = VenueStatus.Sold;
                    oldVenue.SoldPrice = saleValue;
                    oldVenue.SoldNight = state.NightNumber;
                    // Eşyalar taşındı veya tek tek satıldı; eski kayıtta kalmazlar.
                    if (oldVenue.Rooms != null)
                    {
                        foreach (RoomInstanceState room in oldVenue.Rooms)
                        {
                            if (room != null && room.Placements != null)
                            {
                                room.Placements.Clear();
                            }
                        }
                    }
                }
            }

            UpdateStaffAfterRelocation(state, oldVenue, newVenue, passive, handling, disposedPlacementIds);

            if (state.Venues == null)
            {
                state.Venues = new List<VenueInstanceState>();
            }

            state.Venues.Add(newVenue);
            state.ActiveVenueInstanceId = newVenue.InstanceId;
            state.CurrentMode = NightMode.Venue;
            state.CurrentNeighborhood = target.Neighborhood;
            state.Resources.Cash = netCash;
            if (oldVenue != null)
            {
                state.Resources.Heat *= catalog.Balance.RelocationHeatRatio;
            }

            result.Success = true;
            result.ReasonCode = "";
            result.SaleValue = saleValue;
            result.TransportCost = transportCost;
            result.ItemSaleProceeds = itemSaleProceeds;
            result.NewVenuePurchasePrice = target.PurchasePrice;
            result.OldVenueKeptAsPassive = passive;
            result.NewVenueInstanceId = newVenue.InstanceId;
            return true;
        }

        private static void UpdateStaffAfterRelocation(GameState state, VenueInstanceState oldVenue,
            VenueInstanceState newVenue, bool passive, RelocationItemHandling handling,
            HashSet<string> disposedPlacementIds)
        {
            if (state.Staff == null || oldVenue == null)
            {
                return;
            }

            var departedStaffIds = new HashSet<string>();
            foreach (StaffMemberState staff in state.Staff)
            {
                if (staff == null)
                {
                    continue;
                }

                bool isPassiveManager = passive && !string.IsNullOrEmpty(oldVenue.ManagerStaffId)
                    && staff.StaffId == oldVenue.ManagerStaffId;
                bool followsPlayer = staff.AssignedVenueInstanceId == oldVenue.InstanceId && !isPassiveManager;

                if (followsPlayer)
                {
                    staff.AssignedVenueInstanceId = handling == RelocationItemHandling.TransportItems || passive
                        ? newVenue.InstanceId
                        : "";
                    staff.Morale = Math.Max(0, staff.Morale - RelocationMoraleDrop);

                    if (passive)
                    {
                        // Eşyalar pasif mekânda kalır; oyuncuyla giden personelin
                        // eski mekândaki yerleştirmeye bağı taşınamaz (§2.9-5).
                        staff.AssignedPlacementId = "";
                        departedStaffIds.Add(staff.StaffId);
                    }
                }

                if (!passive && handling == RelocationItemHandling.SellItems
                    && !string.IsNullOrEmpty(staff.AssignedPlacementId)
                    && disposedPlacementIds.Contains(staff.AssignedPlacementId))
                {
                    staff.AssignedPlacementId = "";
                }
            }

            if (passive && departedStaffIds.Count > 0)
            {
                foreach (ItemPlacementState placement in EnumeratePlacements(oldVenue))
                {
                    if (!string.IsNullOrEmpty(placement.AssignedDealerStaffId)
                        && departedStaffIds.Contains(placement.AssignedDealerStaffId))
                    {
                        placement.AssignedDealerStaffId = "";
                    }
                }
            }
        }

        public static VenueInstanceState FindActiveVenue(GameState state)
        {
            if (state == null || state.Venues == null)
            {
                return null;
            }

            foreach (VenueInstanceState venue in state.Venues)
            {
                if (venue != null && venue.Status == VenueStatus.Active)
                {
                    return venue;
                }
            }

            if (!string.IsNullOrEmpty(state.ActiveVenueInstanceId))
            {
                foreach (VenueInstanceState venue in state.Venues)
                {
                    if (venue != null && venue.InstanceId == state.ActiveVenueInstanceId)
                    {
                        return venue;
                    }
                }
            }

            return null;
        }

        public static IEnumerable<ItemPlacementState> EnumeratePlacements(VenueInstanceState venue)
        {
            if (venue == null || venue.Rooms == null)
            {
                yield break;
            }

            foreach (RoomInstanceState room in venue.Rooms)
            {
                if (room == null || room.Placements == null)
                {
                    continue;
                }

                foreach (ItemPlacementState placement in room.Placements)
                {
                    if (placement != null)
                    {
                        yield return placement;
                    }
                }
            }
        }

        private bool IsPlacementValid(GameState state, VenueInstanceState venue, RoomInstanceState room,
            ItemPlacementState proposed, IContentCatalog catalog)
        {
            return _validator.Validate(state, venue, room, proposed, catalog).IsValid;
        }

        private RoomInstanceState FindFirstFittingRoom(GameState state, VenueInstanceState venue,
            ItemPlacementState proposed, IContentCatalog catalog)
        {
            if (venue.Rooms == null)
            {
                return null;
            }

            foreach (RoomInstanceState room in venue.Rooms)
            {
                if (room == null)
                {
                    continue;
                }

                for (int y = 0; y + proposed.HeightCells <= room.GridHeight; y++)
                {
                    for (int x = 0; x + proposed.WidthCells <= room.GridWidth; x++)
                    {
                        var candidate = BuildVenueService.ClonePlacement(proposed);
                        candidate.GridX = x;
                        candidate.GridY = y;
                        if (IsPlacementValid(state, venue, room, candidate, catalog))
                        {
                            proposed.GridX = x;
                            proposed.GridY = y;
                            return room;
                        }
                    }
                }
            }

            return null;
        }

        private static RoomInstanceState FindRoomByKind(VenueInstanceState venue, RoomKind kind)
        {
            if (venue.Rooms == null)
            {
                return null;
            }

            foreach (RoomInstanceState room in venue.Rooms)
            {
                if (room != null && room.Kind == kind)
                {
                    return room;
                }
            }

            return null;
        }
    }
}
