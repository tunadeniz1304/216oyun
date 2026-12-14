using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Yerleştirme doğrulaması (ARCH §6.3): sınır, çakışma, çöp hücresi, basamak
    /// kilidi, ayak izi/rotasyon tutarlılığı ve elektrik güç limiti.
    /// Elektrik tadilatı yoksa makine sayısı BalanceConfigData'daki limit
    /// (varsayılan 2) ile sınırlıdır; aşılırsa PowerLimitExceeded döner.
    /// </summary>
    public class GridValidator : IGridValidator
    {
        public PlacementValidationResult Validate(GameState state, VenueInstanceState venue, RoomInstanceState room,
            ItemPlacementState proposed, IContentCatalog catalog)
        {
            var result = new PlacementValidationResult();

            if (venue == null || room == null || proposed == null)
            {
                result.ReasonCode = "invalid_argument";
                return result;
            }

            if (catalog == null)
            {
                result.ReasonCode = "missing_catalog";
                return result;
            }

            ItemDefinitionData definition;
            if (!catalog.TryGetItem(proposed.ItemDefinitionId, out definition) || definition == null)
            {
                result.ReasonCode = "unknown_item";
                return result;
            }

            int expectedWidth, expectedHeight;
            BuildFootprint.GetRotatedFootprint(definition.WidthCells, definition.HeightCells,
                proposed.RotationQuarterTurns, out expectedWidth, out expectedHeight);
            if (proposed.WidthCells != expectedWidth || proposed.HeightCells != expectedHeight)
            {
                result.ReasonCode = "footprint_mismatch";
                return result;
            }

            if (definition.MinTier > (int)venue.Tier)
            {
                result.TierLocked = true;
                result.ReasonCode = "tier_locked";
                return result;
            }

            if (proposed.GridX < 0 || proposed.GridY < 0
                || proposed.GridX + proposed.WidthCells > room.GridWidth
                || proposed.GridY + proposed.HeightCells > room.GridHeight)
            {
                result.OutOfBounds = true;
                result.ReasonCode = "out_of_bounds";
                return result;
            }

            var occupancy = new BuildOccupancyMap(room);
            for (int x = proposed.GridX; x < proposed.GridX + proposed.WidthCells; x++)
            {
                for (int y = proposed.GridY; y < proposed.GridY + proposed.HeightCells; y++)
                {
                    if (occupancy.IsBlocked(x, y))
                    {
                        result.BlockedByTrash = true;
                        result.ReasonCode = "blocked_by_trash";
                        return result;
                    }

                    string occupyingId = occupancy.GetPlacementIdAt(x, y);
                    bool isSelf = !string.IsNullOrEmpty(proposed.PlacementId) && occupyingId == proposed.PlacementId;
                    if (occupyingId != null && !isSelf)
                    {
                        result.OverlapsPlacement = true;
                        result.ReasonCode = "overlap";
                        return result;
                    }
                }
            }

            if (definition.IsMachine && !IsElectricalInstalled(venue, catalog))
            {
                int machineLimit = catalog.Balance != null
                    ? catalog.Balance.MaxMachinesWithoutElectrical
                    : 2;
                int machineCount = CountMachines(venue, catalog, proposed.PlacementId);
                if (machineCount + 1 > machineLimit)
                {
                    result.PowerLimitExceeded = true;
                    result.ReasonCode = "power_limit_exceeded";
                    return result;
                }
            }

            result.IsValid = true;
            result.ReasonCode = "";
            return result;
        }

        public static bool IsElectricalInstalled(VenueInstanceState venue, IContentCatalog catalog)
        {
            if (venue == null)
            {
                return false;
            }

            if (venue.ElectricalInstalled)
            {
                return true;
            }

            return IsRenovationCompleted(venue, null, RenovationKind.Electrical, catalog);
        }

        public static bool IsRenovationCompleted(VenueInstanceState venue, RoomInstanceState room,
            RenovationKind kind, IContentCatalog catalog)
        {
            if (venue == null || catalog == null || catalog.Renovations == null)
            {
                return false;
            }

            foreach (RenovationDefinitionData definition in catalog.Renovations)
            {
                if (definition == null || definition.Kind != kind || string.IsNullOrEmpty(definition.Id))
                {
                    continue;
                }

                if (venue.CompletedRenovationIds != null && venue.CompletedRenovationIds.Contains(definition.Id))
                {
                    return true;
                }

                if (room != null && room.CompletedRenovationIds != null
                    && room.CompletedRenovationIds.Contains(definition.Id))
                {
                    return true;
                }
            }

            return false;
        }

        private static int CountMachines(VenueInstanceState venue, IContentCatalog catalog, string excludePlacementId)
        {
            int count = 0;
            if (venue.Rooms == null)
            {
                return 0;
            }

            foreach (RoomInstanceState room in venue.Rooms)
            {
                if (room == null || room.Placements == null)
                {
                    continue;
                }

                foreach (ItemPlacementState placement in room.Placements)
                {
                    if (placement == null)
                    {
                        continue;
                    }

                    if (!string.IsNullOrEmpty(excludePlacementId) && placement.PlacementId == excludePlacementId)
                    {
                        continue;
                    }

                    ItemDefinitionData definition;
                    if (catalog.TryGetItem(placement.ItemDefinitionId, out definition)
                        && definition != null && definition.IsMachine)
                    {
                        count++;
                    }
                }
            }

            return count;
        }
    }
}
