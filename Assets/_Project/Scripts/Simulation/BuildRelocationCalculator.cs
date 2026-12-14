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

    /// <summary>Eski mekânın akıbeti seçimi (onay penceresi). Auto = eski kural (D-12: 2→3 müdürlü mekân pasife kalır).</summary>
    public enum OldVenueDisposition
    {
        Auto = 0,
        Sell = 1,
        KeepPassive = 2
    }

    /// <summary>Taşınma onay akışı seçenekleri (harita onay penceresi doldurur).</summary>
    [Serializable]
    public class RelocationOptions
    {
        public RelocationItemHandling ItemHandling = RelocationItemHandling.TransportItems;
        public OldVenueDisposition OldVenueDisposition = OldVenueDisposition.Auto;

        /// <summary>Taşıma seçiliyken yeni mekâna sığmayan eşyalar taşınmaz, satılır (onay öncesi önizlemede görünür).</summary>
        public bool SellUnfittingItems = true;
    }

    /// <summary>Onay penceresinin gösterdiği taşınma özeti; durum değişmeden hesaplanır.</summary>
    [Serializable]
    public class RelocationPreview
    {
        public bool CanRelocate = false;
        public string ReasonCode = "";
        public bool CanAfford = false;
        public string TargetVenueId = "";
        public string TargetNameEn = "";
        public int PurchasePrice = 0;
        public int NewBaseRentPerNight = 0;
        public string BackgroundSpriteKey = "";
        public int SaleValue = 0;
        public bool PassiveEligible = false;
        public bool WillKeepPassive = false;
        public int TransportCost = 0;
        public int ItemSaleProceeds = 0;
        public int ItemsToMove = 0;
        public int ItemsToSell = 0;
        public int NetCashDelta = 0;
        public int CashAfter = 0;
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
        public int MovedItemCount = 0;
        public int SoldItemCount = 0;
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
        /// Onay penceresi özeti (durumu değiştirmez): yeni bedel, eski mekân satışı
        /// veya pasif tutma, nakliye, sığmayanların satış geliri, net nakit ve kira.
        /// </summary>
        public RelocationPreview BuildPreview(GameState state, VenueDefinitionData target,
            RelocationOptions options, IContentCatalog catalog)
        {
            var preview = new RelocationPreview();
            if (catalog == null) catalog = _catalog;
            if (options == null) options = new RelocationOptions();
            if (state == null || target == null || catalog == null || catalog.Balance == null)
            {
                preview.ReasonCode = "invalid_argument";
                return preview;
            }

            preview.TargetVenueId = target.Id ?? "";
            preview.TargetNameEn = target.DisplayNameEn ?? "";
            preview.PurchasePrice = target.PurchasePrice;
            preview.NewBaseRentPerNight = target.BaseRentPerNight;
            preview.BackgroundSpriteKey = VenueBackgroundKeys.GetSpriteKey(target.Tier, false);

            string reason;
            if (!CanRelocate(state, target, catalog.Balance, out reason))
            {
                preview.ReasonCode = reason;
                return preview;
            }

            VenueInstanceState oldVenue = FindActiveVenue(state);
            VenueDefinitionData oldDefinition = null;
            if (oldVenue != null) catalog.TryGetVenue(oldVenue.VenueDefinitionId, out oldDefinition);

            preview.PassiveEligible = oldVenue != null && ShouldKeepAsPassive(oldVenue, target);
            if (options.OldVenueDisposition == OldVenueDisposition.KeepPassive && !preview.PassiveEligible)
            {
                preview.ReasonCode = "passive_not_eligible";
                return preview;
            }

            preview.WillKeepPassive = options.OldVenueDisposition == OldVenueDisposition.KeepPassive
                || (options.OldVenueDisposition == OldVenueDisposition.Auto && preview.PassiveEligible);
            preview.SaleValue = (!preview.WillKeepPassive && oldVenue != null)
                ? CalculateSaleValue(oldVenue, oldDefinition, catalog.Balance)
                : 0;

            int totalItems = 0;
            foreach (ItemPlacementState placement in EnumeratePlacements(oldVenue)) totalItems++;

            if (oldVenue != null && !preview.WillKeepPassive)
            {
                if (options.ItemHandling == RelocationItemHandling.SellItems)
                {
                    preview.ItemsToSell = totalItems;
                    preview.ItemSaleProceeds = CalculateItemSaleProceeds(oldVenue, catalog, catalog.Balance);
                }
                else
                {
                    VenueInstanceState prototype = BuildVenueService.CreateVenueInstance(target, catalog, target.DisplayNameEn);
                    if (prototype == null)
                    {
                        preview.ReasonCode = "venue_create_failed";
                        return preview;
                    }

                    var moved = new List<ItemPlacementState>();
                    var unfitting = new List<ItemPlacementState>();
                    string planReason;
                    TryPlanItemTransportCore(state, oldVenue, prototype, catalog, false, moved, unfitting, out planReason);
                    preview.ItemsToMove = moved.Count;
                    preview.ItemsToSell = unfitting.Count;
                    if (unfitting.Count > 0 && !options.SellUnfittingItems)
                    {
                        preview.ReasonCode = "items_do_not_fit";
                        return preview;
                    }

                    long movedValue = 0;
                    foreach (ItemPlacementState placement in moved)
                        movedValue += BuildPricing.GetPlacementValue(placement, catalog, catalog.Balance);
                    preview.TransportCost = (int)Math.Round(movedValue * catalog.Balance.ItemTransportCostRatio);
                    foreach (ItemPlacementState placement in unfitting)
                        preview.ItemSaleProceeds += BuildPricing.GetSellValue(placement, catalog, catalog.Balance);
                }
            }

            preview.NetCashDelta = -preview.PurchasePrice + preview.SaleValue
                + preview.ItemSaleProceeds - preview.TransportCost;
            preview.CashAfter = (state.Resources != null ? state.Resources.Cash : 0) + preview.NetCashDelta;
            preview.CanAfford = preview.CashAfter >= 0;
            if (!preview.CanAfford)
            {
                preview.ReasonCode = "insufficient_cash";
                return preview;
            }

            preview.CanRelocate = true;
            preview.ReasonCode = "";
            return preview;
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
            var moved = new List<ItemPlacementState>();
            var unfitting = new List<ItemPlacementState>();
            return TryPlanItemTransportCore(state, oldVenue, newVenuePrototype, catalog, true, moved, unfitting, out reasonCode);
        }

        private bool TryPlanItemTransportCore(GameState state, VenueInstanceState oldVenue,
            VenueInstanceState newVenuePrototype, IContentCatalog catalog, bool strictFit,
            List<ItemPlacementState> movedSources, List<ItemPlacementState> unfittingSources, out string reasonCode)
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
                    if (strictFit)
                    {
                        reasonCode = "items_do_not_fit";
                        return false;
                    }
                    // Onay akışı: sığmayan eşya satılır, taşıma geri kalanlarla sürer.
                    if (unfittingSources != null) unfittingSources.Add(source);
                    continue;
                }

                if (targetRoom.Placements == null)
                {
                    targetRoom.Placements = new List<ItemPlacementState>();
                }

                targetRoom.Placements.Add(clone);
                if (movedSources != null) movedSources.Add(source);
            }

            BuildMetricsCalculator.Recalculate(newVenuePrototype, catalog);
            return true;
        }

        /// <summary>
        /// Taşınmayı uygular (saf): satın alma bedeli, eski mekân satışı veya
        /// pasif elde tutma, eşya nakliyesi/satışı, ısı yarılanması ve personel
        /// atama/moral güncellemeleri. Ön doğrulama geçmezse durum değişmez.
        /// Eski imza katıdır: sığmayan eşya varsa tüm işlem reddedilir.
        /// </summary>
        public bool ExecuteRelocation(GameState state, VenueDefinitionData target,
            RelocationItemHandling handling, IContentCatalog catalog, out RelocationExecutionResult result)
        {
            var options = new RelocationOptions();
            options.ItemHandling = handling;
            options.OldVenueDisposition = OldVenueDisposition.Auto;
            options.SellUnfittingItems = false;
            return ExecuteRelocationCore(state, target, options, catalog, out result);
        }

        /// <summary>Onay akışıyla uygulama: eski mekân satışı/pasif seçimi ve sığmayan eşyaların satışı seçeneklerden okunur.</summary>
        public bool ExecuteRelocation(GameState state, VenueDefinitionData target,
            RelocationOptions options, IContentCatalog catalog, out RelocationExecutionResult result)
        {
            if (options == null) options = new RelocationOptions();
            return ExecuteRelocationCore(state, target, options, catalog, out result);
        }

        private bool ExecuteRelocationCore(GameState state, VenueDefinitionData target,
            RelocationOptions options, IContentCatalog catalog, out RelocationExecutionResult result)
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

            bool passiveEligible = oldVenue != null && ShouldKeepAsPassive(oldVenue, target);
            bool passive;
            if (options.OldVenueDisposition == OldVenueDisposition.KeepPassive)
            {
                if (!passiveEligible)
                {
                    result.ReasonCode = "passive_not_eligible";
                    return false;
                }
                passive = true;
            }
            else if (options.OldVenueDisposition == OldVenueDisposition.Sell)
            {
                passive = false;
            }
            else
            {
                passive = passiveEligible;
            }

            int saleValue = (!passive && oldVenue != null)
                ? CalculateSaleValue(oldVenue, oldDefinition, catalog.Balance)
                : 0;
            int transportCost = 0;
            int itemSaleProceeds = 0;
            int movedItemCount = 0;
            int soldItemCount = 0;
            var soldPlacementIds = new HashSet<string>();

            VenueInstanceState newVenue = BuildVenueService.CreateVenueInstance(target, catalog, target.DisplayNameEn);
            if (newVenue == null)
            {
                result.ReasonCode = "venue_create_failed";
                return false;
            }

            if (oldVenue != null && !passive)
            {
                if (options.ItemHandling == RelocationItemHandling.TransportItems)
                {
                    if (options.SellUnfittingItems)
                    {
                        var moved = new List<ItemPlacementState>();
                        var unfitting = new List<ItemPlacementState>();
                        string planReason;
                        TryPlanItemTransportCore(state, oldVenue, newVenue, catalog, false, moved, unfitting, out planReason);
                        long movedValue = 0;
                        foreach (ItemPlacementState placement in moved)
                            movedValue += BuildPricing.GetPlacementValue(placement, catalog, catalog.Balance);
                        transportCost = (int)Math.Round(movedValue * catalog.Balance.ItemTransportCostRatio);
                        foreach (ItemPlacementState placement in unfitting)
                        {
                            itemSaleProceeds += BuildPricing.GetSellValue(placement, catalog, catalog.Balance);
                            soldPlacementIds.Add(placement.PlacementId);
                        }
                        movedItemCount = moved.Count;
                        soldItemCount = unfitting.Count;
                    }
                    else
                    {
                        transportCost = CalculateTransportCost(state, catalog.Balance, catalog);
                        string planReason;
                        if (!TryPlanItemTransport(state, oldVenue, newVenue, catalog, out planReason))
                        {
                            result.ReasonCode = planReason;
                            return false;
                        }
                        foreach (ItemPlacementState placement in EnumeratePlacements(oldVenue)) movedItemCount++;
                    }
                }
                else
                {
                    itemSaleProceeds = CalculateItemSaleProceeds(oldVenue, catalog, catalog.Balance);
                    foreach (ItemPlacementState placement in EnumeratePlacements(oldVenue))
                    {
                        soldItemCount++;
                        soldPlacementIds.Add(placement.PlacementId);
                    }
                }
            }

            int netCash = state.Resources.Cash + saleValue + itemSaleProceeds
                - target.PurchasePrice - transportCost;
            if (netCash < 0)
            {
                result.ReasonCode = "insufficient_cash";
                return false;
            }

            var disposedPlacementIds = soldPlacementIds;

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

            UpdateStaffAfterRelocation(state, oldVenue, newVenue, passive, options.ItemHandling, disposedPlacementIds);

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
            result.MovedItemCount = movedItemCount;
            result.SoldItemCount = soldItemCount;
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

                // disposedPlacementIds artık "satılan" yerleştirmelerdir: hepsini satmada
                // tamamı, kısmi taşımada yalnızca sığmayanlar; taşınanların bağı korunur.
                if (!passive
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
