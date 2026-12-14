using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    [Serializable]
    public class BuildOperationResult
    {
        public bool Success = false;
        public string ReasonCode = "";
        public string PlacementId = "";
        public string RoomInstanceId = "";
        public int CashCharged = 0;
        public int CashRefunded = 0;
    }

    /// <summary>
    /// Saf inşa işlemleri: eşya satın alıp yerleştirme, taşıma, döndürme, satma,
    /// oda açma, tadilat tamamlama ve çöp temizleme. Tüm işlemler önce doğrular,
    /// sonra nakdi ve durumu değiştirir; hata durumunda hiçbir alan değişmez.
    /// Metrikler her başarılı işlem sonunda yeniden hesaplanır (ARCH §2.6).
    /// </summary>
    public static class BuildVenueService
    {
        private static readonly GridValidator Validator = new GridValidator();

        public static BuildOperationResult TryBuyAndPlace(GameState state, VenueInstanceState venue,
            RoomInstanceState room, string itemDefinitionId, ItemQuality quality, int gridX, int gridY,
            int rotationQuarterTurns, IContentCatalog catalog)
        {
            return TryBuyAndPlace(state, venue, room, itemDefinitionId, quality, gridX, gridY,
                rotationQuarterTurns, ThemeKind.None, catalog);
        }

        /// <summary>
        /// Tema parametreli satın alma/yerleştirme: placementTheme,
        /// ThemeKind.None dışında verilirse yerleşimin teması olarak yazılır
        /// (Plan panelinde seçilen tema / odanın aktif teması). None verilirse
        /// tanımın varsayılan teması (ItemDefinitionData.Theme) kullanılır.
        /// Tema sprite seçimi ve set bonusu sayımı bu değeri okur.
        /// </summary>
        public static BuildOperationResult TryBuyAndPlace(GameState state, VenueInstanceState venue,
            RoomInstanceState room, string itemDefinitionId, ItemQuality quality, int gridX, int gridY,
            int rotationQuarterTurns, ThemeKind placementTheme, IContentCatalog catalog)
        {
            var result = new BuildOperationResult();
            if (state == null || venue == null || room == null || catalog == null)
            {
                result.ReasonCode = "invalid_argument";
                return result;
            }

            ItemDefinitionData definition;
            if (!catalog.TryGetItem(itemDefinitionId, out definition) || definition == null)
            {
                result.ReasonCode = "unknown_item";
                return result;
            }

            int width, height;
            BuildFootprint.GetRotatedFootprint(definition.WidthCells, definition.HeightCells,
                rotationQuarterTurns, out width, out height);

            var proposed = new ItemPlacementState
            {
                PlacementId = Guid.NewGuid().ToString("N"),
                ItemDefinitionId = definition.Id,
                GameKind = definition.GameKind,
                Quality = quality,
                GridX = gridX,
                GridY = gridY,
                RotationQuarterTurns = BuildFootprint.NormalizeQuarterTurns(rotationQuarterTurns),
                WidthCells = width,
                HeightCells = height,
                Durability = 100,
                IsBroken = false,
                IsRigged = false,
                ThemeKindId = placementTheme != ThemeKind.None
                    ? placementTheme.ToString()
                    : (definition.Theme == ThemeKind.None ? "" : definition.Theme.ToString())
            };

            PlacementValidationResult validation = Validator.Validate(state, venue, room, proposed, catalog);
            if (!validation.IsValid)
            {
                result.ReasonCode = validation.ReasonCode;
                return result;
            }

            int price = BuildPricing.GetBuyPrice(definition, quality, catalog.Balance);
            if (state.Resources.Cash < price)
            {
                result.ReasonCode = "insufficient_cash";
                return result;
            }

            state.Resources.Cash -= price;
            if (room.Placements == null)
            {
                room.Placements = new List<ItemPlacementState>();
            }

            room.Placements.Add(proposed);
            // BUG-R3-01 (b): krupiye gerektiren masa yerleştirildiğinde
            // mekânda boşta krupiye varsa otomatik ata (ters sıra da çalışır:
            // krupiye önce işe alındıysa burada bağlanır).
            if (definition.RequiresDealer)
            {
                AssignIdleDealer(state, venue, proposed);
            }
            else
            {
                GameDefinitionData gameDef;
                if (catalog.TryGetGameByKind(definition.GameKind, out gameDef)
                    && gameDef != null && gameDef.RequiresDealer)
                {
                    AssignIdleDealer(state, venue, proposed);
                }
            }
            BuildMetricsCalculator.Recalculate(venue, catalog);

            result.Success = true;
            result.PlacementId = proposed.PlacementId;
            result.RoomInstanceId = room.RoomInstanceId;
            result.CashCharged = price;
            return result;
        }

        /// <summary>Boşta (başka masası olmayan, izinli olmayan) ilk mekân krupiyesini masaya bağlar.</summary>
        private static void AssignIdleDealer(GameState state, VenueInstanceState venue, ItemPlacementState placement)
        {
            if (state == null || state.Staff == null || venue == null || placement == null) return;
            for (int i = 0; i < state.Staff.Count; i++)
            {
                StaffMemberState s = state.Staff[i];
                if (s == null || s.RoleKind != StaffRoleKind.Dealer) continue;
                if (!string.IsNullOrEmpty(s.AssignedPlacementId)) continue;
                if (!string.IsNullOrEmpty(s.AssignedVenueInstanceId)
                    && s.AssignedVenueInstanceId != venue.InstanceId) continue;
                if (s.IsOnLeaveTonight) continue;
                if (state.TonightPlan != null && state.TonightPlan.StaffOnLeaveIds != null
                    && state.TonightPlan.StaffOnLeaveIds.Contains(s.StaffId)) continue;
                placement.AssignedDealerStaffId = s.StaffId;
                s.AssignedPlacementId = placement.PlacementId;
                s.AssignedVenueInstanceId = venue.InstanceId;
                return;
            }
        }

        public static BuildOperationResult TryMoveItem(GameState state, VenueInstanceState venue,
            RoomInstanceState room, string placementId, int newGridX, int newGridY, int newRotationQuarterTurns,
            IContentCatalog catalog)
        {
            var result = new BuildOperationResult();
            ItemPlacementState placement = FindPlacement(room, placementId);
            if (state == null || venue == null || room == null || placement == null || catalog == null)
            {
                result.ReasonCode = placement == null ? "placement_not_found" : "invalid_argument";
                return result;
            }

            ItemDefinitionData definition;
            if (!catalog.TryGetItem(placement.ItemDefinitionId, out definition) || definition == null)
            {
                result.ReasonCode = "unknown_item";
                return result;
            }

            int width, height;
            BuildFootprint.GetRotatedFootprint(definition.WidthCells, definition.HeightCells,
                newRotationQuarterTurns, out width, out height);

            var proposed = ClonePlacement(placement);
            proposed.GridX = newGridX;
            proposed.GridY = newGridY;
            proposed.RotationQuarterTurns = BuildFootprint.NormalizeQuarterTurns(newRotationQuarterTurns);
            proposed.WidthCells = width;
            proposed.HeightCells = height;

            PlacementValidationResult validation = Validator.Validate(state, venue, room, proposed, catalog);
            if (!validation.IsValid)
            {
                result.ReasonCode = validation.ReasonCode;
                return result;
            }

            placement.GridX = proposed.GridX;
            placement.GridY = proposed.GridY;
            placement.RotationQuarterTurns = proposed.RotationQuarterTurns;
            placement.WidthCells = proposed.WidthCells;
            placement.HeightCells = proposed.HeightCells;
            BuildMetricsCalculator.Recalculate(venue, catalog);

            result.Success = true;
            result.PlacementId = placement.PlacementId;
            result.RoomInstanceId = room.RoomInstanceId;
            return result;
        }

        public static BuildOperationResult TryRotateItem(GameState state, VenueInstanceState venue,
            RoomInstanceState room, string placementId, IContentCatalog catalog)
        {
            ItemPlacementState placement = FindPlacement(room, placementId);
            if (placement == null)
            {
                return new BuildOperationResult { ReasonCode = "placement_not_found" };
            }

            return TryMoveItem(state, venue, room, placementId, placement.GridX, placement.GridY,
                placement.RotationQuarterTurns + 1, catalog);
        }

        public static BuildOperationResult TrySellItem(GameState state, VenueInstanceState venue,
            RoomInstanceState room, string placementId, IContentCatalog catalog)
        {
            var result = new BuildOperationResult();
            ItemPlacementState placement = FindPlacement(room, placementId);
            if (state == null || venue == null || room == null || placement == null || catalog == null)
            {
                result.ReasonCode = placement == null ? "placement_not_found" : "invalid_argument";
                return result;
            }

            int refund = BuildPricing.GetSellValue(placement, catalog, catalog.Balance);
            room.Placements.Remove(placement);
            state.Resources.Cash += refund;

            // Krupiye bağı ve personel ataması, satışta sahipsiz kalmamalı (invariant §2.9-5).
            if (state.Staff != null)
            {
                foreach (StaffMemberState staff in state.Staff)
                {
                    if (staff != null && staff.AssignedPlacementId == placementId)
                    {
                        staff.AssignedPlacementId = "";
                    }
                }
            }

            BuildMetricsCalculator.Recalculate(venue, catalog);
            result.Success = true;
            result.PlacementId = placementId;
            result.RoomInstanceId = room.RoomInstanceId;
            result.CashRefunded = refund;
            return result;
        }

        public static BuildOperationResult TryOpenRoom(GameState state, VenueInstanceState venue,
            string roomDefinitionId, IContentCatalog catalog)
        {
            var result = new BuildOperationResult();
            if (state == null || venue == null || catalog == null)
            {
                result.ReasonCode = "invalid_argument";
                return result;
            }

            RoomDefinitionData roomDefinition;
            if (!catalog.TryGetRoom(roomDefinitionId, out roomDefinition) || roomDefinition == null)
            {
                result.ReasonCode = "unknown_room";
                return result;
            }

            VenueDefinitionData venueDefinition;
            if (!catalog.TryGetVenue(venue.VenueDefinitionId, out venueDefinition) || venueDefinition == null)
            {
                result.ReasonCode = "unknown_venue_definition";
                return result;
            }

            if (roomDefinition.MinTier > (int)venue.Tier)
            {
                result.ReasonCode = "tier_locked";
                return result;
            }

            if (venue.Rooms != null && venue.Rooms.Count >= venueDefinition.MaxRooms)
            {
                result.ReasonCode = "room_limit_reached";
                return result;
            }

            if (venueDefinition.AllowedRoomDefinitionIds != null
                && venueDefinition.AllowedRoomDefinitionIds.Count > 0
                && !venueDefinition.AllowedRoomDefinitionIds.Contains(roomDefinition.Id))
            {
                result.ReasonCode = "room_not_allowed";
                return result;
            }

            if (venue.Rooms != null)
            {
                foreach (RoomInstanceState existing in venue.Rooms)
                {
                    if (existing != null && existing.RoomDefinitionId == roomDefinition.Id)
                    {
                        result.ReasonCode = "room_already_open";
                        return result;
                    }
                }
            }

            if (state.Resources.Cash < roomDefinition.InstallCost)
            {
                result.ReasonCode = "insufficient_cash";
                return result;
            }

            var room = CreateRoomInstance(roomDefinition);
            state.Resources.Cash -= roomDefinition.InstallCost;
            if (venue.Rooms == null)
            {
                venue.Rooms = new List<RoomInstanceState>();
            }

            venue.Rooms.Add(room);
            BuildMetricsCalculator.Recalculate(venue, catalog);

            result.Success = true;
            result.RoomInstanceId = room.RoomInstanceId;
            result.CashCharged = roomDefinition.InstallCost;
            return result;
        }

        /// <summary>
        /// Tadilat tamamlama. Çöp temizleme ayrı yoldan (TryCleanTrashPile)
        /// yürür; boya/tabela oda bazında da kaydedilebilir, diğer kalemler
        /// mekân geneline yazılır. Elektrik/su bitişinde mekân aynaları setlenir.
        /// </summary>
        public static BuildOperationResult TryCompleteRenovation(GameState state, VenueInstanceState venue,
            RoomInstanceState room, string renovationDefinitionId, IContentCatalog catalog)
        {
            var result = new BuildOperationResult();
            if (state == null || venue == null || catalog == null)
            {
                result.ReasonCode = "invalid_argument";
                return result;
            }

            RenovationDefinitionData definition;
            if (!catalog.TryGetRenovation(renovationDefinitionId, out definition) || definition == null)
            {
                result.ReasonCode = "unknown_renovation";
                return result;
            }

            if (definition.Kind == RenovationKind.TrashCleanup)
            {
                if (room == null)
                {
                    result.ReasonCode = "room_required";
                    return result;
                }

                return CleanFirstTrashPile(state, venue, room, definition, catalog);
            }

            if (definition.MinTier > (int)venue.Tier)
            {
                result.ReasonCode = "tier_locked";
                return result;
            }

            bool roomScoped = room != null
                && (definition.IsRepeatablePerRoom || definition.Kind == RenovationKind.PaintAndSignage);
            List<string> completedIds = roomScoped ? room.CompletedRenovationIds : venue.CompletedRenovationIds;

            if (completedIds != null && completedIds.Contains(definition.Id))
            {
                result.ReasonCode = "already_completed";
                return result;
            }

            if (state.Resources.Cash < definition.Cost)
            {
                result.ReasonCode = "insufficient_cash";
                return result;
            }

            if (completedIds == null)
            {
                completedIds = new List<string>();
                if (roomScoped)
                {
                    room.CompletedRenovationIds = completedIds;
                }
                else
                {
                    venue.CompletedRenovationIds = completedIds;
                }
            }

            state.Resources.Cash -= definition.Cost;
            completedIds.Add(definition.Id);
            ApplyRenovationMirrors(venue, definition);
            if (state.Career != null)
            {
                state.Career.TotalRenovationsDone++;
            }

            BuildMetricsCalculator.Recalculate(venue, catalog);
            result.Success = true;
            result.RoomInstanceId = room != null ? room.RoomInstanceId : "";
            result.CashCharged = definition.Cost;
            return result;
        }

        public static BuildOperationResult TryCleanTrashPile(GameState state, VenueInstanceState venue,
            RoomInstanceState room, int cellX, int cellY, IContentCatalog catalog)
        {
            var result = new BuildOperationResult();
            if (state == null || venue == null || room == null || catalog == null)
            {
                result.ReasonCode = "invalid_argument";
                return result;
            }

            RenovationDefinitionData definition = FindRenovationByKind(catalog, RenovationKind.TrashCleanup);
            if (definition == null)
            {
                result.ReasonCode = "unknown_renovation";
                return result;
            }

            GridCellState pile = FindBlockedCell(room, cellX, cellY);
            if (pile == null)
            {
                result.ReasonCode = "trash_not_found";
                return result;
            }

            if (state.Resources.Cash < definition.Cost)
            {
                result.ReasonCode = "insufficient_cash";
                return result;
            }

            state.Resources.Cash -= definition.Cost;
            room.BlockedCells.Remove(pile);
            if (state.Career != null)
            {
                state.Career.TotalRenovationsDone++;
            }

            BuildMetricsCalculator.Recalculate(venue, catalog);
            result.Success = true;
            result.RoomInstanceId = room.RoomInstanceId;
            result.CashCharged = definition.Cost;
            return result;
        }

        private static BuildOperationResult CleanFirstTrashPile(GameState state, VenueInstanceState venue,
            RoomInstanceState room, RenovationDefinitionData definition, IContentCatalog catalog)
        {
            var result = new BuildOperationResult { RoomInstanceId = room.RoomInstanceId };
            if (room.BlockedCells == null || room.BlockedCells.Count == 0)
            {
                result.ReasonCode = "trash_not_found";
                return result;
            }

            if (state.Resources.Cash < definition.Cost)
            {
                result.ReasonCode = "insufficient_cash";
                return result;
            }

            state.Resources.Cash -= definition.Cost;
            room.BlockedCells.RemoveAt(0);
            if (state.Career != null)
            {
                state.Career.TotalRenovationsDone++;
            }

            BuildMetricsCalculator.Recalculate(venue, catalog);
            result.Success = true;
            result.CashCharged = definition.Cost;
            return result;
        }

        private static void ApplyRenovationMirrors(VenueInstanceState venue, RenovationDefinitionData definition)
        {
            if (definition.Kind == RenovationKind.Electrical)
            {
                venue.ElectricalInstalled = true;
            }
            else if (definition.Kind == RenovationKind.Plumbing)
            {
                venue.PlumbingInstalled = true;
            }
        }

        /// <summary>
        /// Satın alınan mekân tanımından örnek mekân üretir: başlangıç odaları
        /// tanım listesine göre kurulur, çöp yığınları ilk odanın ızgarasına
        /// satır sırasıyla (deterministik) yerleştirilir. Harap başlangıç:
        /// hiçbir tadilat işaretli gelmez.
        /// </summary>
        public static VenueInstanceState CreateVenueInstance(VenueDefinitionData definition,
            IContentCatalog catalog, string displayName)
        {
            if (definition == null)
            {
                return null;
            }

            var venue = new VenueInstanceState
            {
                InstanceId = Guid.NewGuid().ToString("N"),
                VenueDefinitionId = definition.Id,
                Tier = definition.Tier,
                Neighborhood = definition.Neighborhood,
                DisplayName = !string.IsNullOrEmpty(displayName) ? displayName : definition.DisplayNameEn,
                Status = VenueStatus.Active,
                ParavanLevel = 0,
                FullGridUnlocked = false,
                Rooms = new List<RoomInstanceState>(),
                CompletedRenovationIds = new List<string>(),
                Metrics = new VenueMetrics(),
                ManagerStaffId = "",
                ElectricalInstalled = false,
                PlumbingInstalled = false
            };

            if (catalog != null && definition.InitialRoomKinds != null)
            {
                foreach (RoomKind kind in definition.InitialRoomKinds)
                {
                    RoomDefinitionData roomDefinition = FindRoomByKind(catalog, kind);
                    if (roomDefinition != null)
                    {
                        venue.Rooms.Add(CreateRoomInstance(roomDefinition));
                    }
                }
            }

            if (venue.Rooms.Count > 0 && definition.InitialTrashPileCount > 0)
            {
                RoomInstanceState firstRoom = venue.Rooms[0];
                int placed = 0;
                for (int y = 0; y < firstRoom.GridHeight && placed < definition.InitialTrashPileCount; y++)
                {
                    for (int x = 0; x < firstRoom.GridWidth && placed < definition.InitialTrashPileCount; x++)
                    {
                        firstRoom.BlockedCells.Add(new GridCellState { X = x, Y = y });
                        placed++;
                    }
                }
            }

            if (catalog != null)
            {
                BuildMetricsCalculator.Recalculate(venue, catalog);
            }

            return venue;
        }

        public static RoomInstanceState CreateRoomInstance(RoomDefinitionData definition)
        {
            return new RoomInstanceState
            {
                RoomInstanceId = Guid.NewGuid().ToString("N"),
                RoomDefinitionId = definition.Id,
                Kind = definition.Kind,
                GridWidth = definition.GridWidth,
                GridHeight = definition.GridHeight,
                Placements = new List<ItemPlacementState>(),
                BlockedCells = new List<GridCellState>(),
                CompletedRenovationIds = new List<string>(),
                ActiveTheme = ThemeKind.None
            };
        }

        /// <summary>Gecelik kira: mekân tabanı + açılmış odaların kira artışları toplamı.</summary>
        public static int CalculateNightlyRent(VenueInstanceState venue, VenueDefinitionData venueDefinition,
            IContentCatalog catalog)
        {
            int rent = venueDefinition != null ? venueDefinition.BaseRentPerNight : 0;
            rent += CalculateRoomRentIncrease(venue, catalog);
            return rent;
        }

        public static int CalculateRoomRentIncrease(VenueInstanceState venue, IContentCatalog catalog)
        {
            int increase = 0;
            if (venue == null || venue.Rooms == null || catalog == null)
            {
                return 0;
            }

            foreach (RoomInstanceState room in venue.Rooms)
            {
                if (room == null)
                {
                    continue;
                }

                RoomDefinitionData definition;
                if (catalog.TryGetRoom(room.RoomDefinitionId, out definition) && definition != null)
                {
                    increase += definition.NightlyRentIncrease;
                }
            }

            return increase;
        }

        public static ItemPlacementState FindPlacement(RoomInstanceState room, string placementId)
        {
            if (room == null || room.Placements == null || string.IsNullOrEmpty(placementId))
            {
                return null;
            }

            foreach (ItemPlacementState placement in room.Placements)
            {
                if (placement != null && placement.PlacementId == placementId)
                {
                    return placement;
                }
            }

            return null;
        }

        public static ItemPlacementState ClonePlacement(ItemPlacementState source)
        {
            if (source == null)
            {
                return null;
            }

            return new ItemPlacementState
            {
                PlacementId = source.PlacementId,
                ItemDefinitionId = source.ItemDefinitionId,
                GameKind = source.GameKind,
                Quality = source.Quality,
                GridX = source.GridX,
                GridY = source.GridY,
                RotationQuarterTurns = source.RotationQuarterTurns,
                WidthCells = source.WidthCells,
                HeightCells = source.HeightCells,
                Durability = source.Durability,
                IsBroken = source.IsBroken,
                IsRigged = source.IsRigged,
                RigRiskTier = source.RigRiskTier,
                RuleVariantId = source.RuleVariantId,
                TargetRtp = source.TargetRtp,
                AssignedDealerStaffId = source.AssignedDealerStaffId,
                ThemeKindId = source.ThemeKindId
            };
        }

        private static RenovationDefinitionData FindRenovationByKind(IContentCatalog catalog, RenovationKind kind)
        {
            if (catalog.Renovations == null)
            {
                return null;
            }

            foreach (RenovationDefinitionData definition in catalog.Renovations)
            {
                if (definition != null && definition.Kind == kind)
                {
                    return definition;
                }
            }

            return null;
        }

        private static RoomDefinitionData FindRoomByKind(IContentCatalog catalog, RoomKind kind)
        {
            if (catalog.Rooms == null)
            {
                return null;
            }

            foreach (RoomDefinitionData definition in catalog.Rooms)
            {
                if (definition != null && definition.Kind == kind)
                {
                    return definition;
                }
            }

            return null;
        }

        private static GridCellState FindBlockedCell(RoomInstanceState room, int cellX, int cellY)
        {
            if (room.BlockedCells == null)
            {
                return null;
            }

            foreach (GridCellState cell in room.BlockedCells)
            {
                if (cell != null && cell.X == cellX && cell.Y == cellY)
                {
                    return cell;
                }
            }

            return null;
        }
    }
}
