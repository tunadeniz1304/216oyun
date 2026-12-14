using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Mekân metrikleri (cazibe / konfor / kapasite / güvenlik / gizlilik)
    /// yerleştirme listesinden yeniden hesaplanır; alanlar önbellek olduğundan
    /// stale kalması hata sayılır (ARCH §2.6). Tema kuralı: aynı temadan en az
    /// RequiredDecorCount (varsayılan 5) dekor aynı odadaysa ve odanın (veya
    /// mekânın) boya/tabela tadilatı tamamlanmışsa set bonusu açılır
    /// (MASTER + ARCH §3.7). Bir odada en fazla bir aktif tema olur: en çok
    /// dekora sahip tema seçilir, bonus oda başına bir kez eklenir.
    /// </summary>
    public static class BuildMetricsCalculator
    {
        public const int DefaultRequiredDecorCount = 5;

        public static VenueMetrics Recalculate(VenueInstanceState venue, IContentCatalog catalog)
        {
            var metrics = new VenueMetrics();
            if (venue == null)
            {
                return metrics;
            }

            if (catalog != null)
            {
                AddVenueLevelRenovationBonuses(venue, catalog, metrics);
            }

            if (venue.Rooms != null)
            {
                foreach (RoomInstanceState room in venue.Rooms)
                {
                    if (room == null)
                    {
                        continue;
                    }

                    RoomDefinitionData roomDefinition = null;
                    if (catalog != null)
                    {
                        catalog.TryGetRoom(room.RoomDefinitionId, out roomDefinition);
                    }

                    if (roomDefinition != null)
                    {
                        metrics.Attraction += roomDefinition.AttractionBonus;
                        metrics.Comfort += roomDefinition.ComfortBonus;
                        metrics.Security += roomDefinition.SecurityBonus;
                        metrics.Concealment += roomDefinition.ConcealmentBonus;
                        metrics.Capacity += roomDefinition.CapacityBonus;
                    }

                    AddRoomLevelRenovationBonuses(venue, room, catalog, metrics);
                    AddPlacementBonuses(room, catalog, metrics);
                    room.ActiveTheme = ResolveActiveTheme(venue, room, catalog, metrics);
                }
            }

            venue.Metrics = metrics;
            return metrics;
        }

        private static void AddVenueLevelRenovationBonuses(VenueInstanceState venue, IContentCatalog catalog,
            VenueMetrics metrics)
        {
            if (venue.CompletedRenovationIds == null)
            {
                return;
            }

            foreach (string renovationId in venue.CompletedRenovationIds)
            {
                RenovationDefinitionData definition;
                if (catalog.TryGetRenovation(renovationId, out definition) && definition != null)
                {
                    metrics.Comfort += definition.ComfortBonus;
                    metrics.Attraction += definition.AttractionBonus;
                    metrics.Concealment += definition.ConcealmentBonus;
                }
            }
        }

        private static void AddRoomLevelRenovationBonuses(VenueInstanceState venue, RoomInstanceState room,
            IContentCatalog catalog, VenueMetrics metrics)
        {
            if (catalog == null || room.CompletedRenovationIds == null)
            {
                return;
            }

            foreach (string renovationId in room.CompletedRenovationIds)
            {
                // Mekân genelinde de tamamlanmışsa mükerrer sayma.
                if (venue.CompletedRenovationIds != null && venue.CompletedRenovationIds.Contains(renovationId))
                {
                    continue;
                }

                RenovationDefinitionData definition;
                if (catalog.TryGetRenovation(renovationId, out definition) && definition != null)
                {
                    metrics.Comfort += definition.ComfortBonus;
                    metrics.Attraction += definition.AttractionBonus;
                    metrics.Concealment += definition.ConcealmentBonus;
                }
            }
        }

        private static void AddPlacementBonuses(RoomInstanceState room, IContentCatalog catalog, VenueMetrics metrics)
        {
            if (catalog == null || room.Placements == null)
            {
                return;
            }

            foreach (ItemPlacementState placement in room.Placements)
            {
                if (placement == null)
                {
                    continue;
                }

                ItemDefinitionData definition;
                if (!catalog.TryGetItem(placement.ItemDefinitionId, out definition) || definition == null)
                {
                    continue;
                }

                metrics.Attraction += definition.Attraction;
                metrics.Comfort += definition.Comfort;
                metrics.Security += definition.Security;
                metrics.Concealment += definition.Concealment;
                metrics.Capacity += definition.Capacity;
            }
        }

        private static ThemeKind ResolveActiveTheme(VenueInstanceState venue, RoomInstanceState room,
            IContentCatalog catalog, VenueMetrics metrics)
        {
            if (catalog == null || room.Placements == null)
            {
                return ThemeKind.None;
            }

            if (!GridValidator.IsRenovationCompleted(venue, room, RenovationKind.PaintAndSignage, catalog))
            {
                return ThemeKind.None;
            }

            var counts = new Dictionary<ThemeKind, int>();
            foreach (ItemPlacementState placement in room.Placements)
            {
                if (placement == null)
                {
                    continue;
                }

                ThemeKind theme = GetPlacementTheme(placement, catalog);
                if (theme == ThemeKind.None)
                {
                    continue;
                }

                int current;
                counts.TryGetValue(theme, out current);
                counts[theme] = current + 1;
            }

            ThemeKind best = ThemeKind.None;
            int bestCount = 0;
            foreach (KeyValuePair<ThemeKind, int> pair in counts)
            {
                ThemeDefinitionData themeDefinition;
                int required = DefaultRequiredDecorCount;
                if (catalog.TryGetTheme(pair.Key, out themeDefinition) && themeDefinition != null
                    && themeDefinition.RequiredDecorCount > 0)
                {
                    required = themeDefinition.RequiredDecorCount;
                }

                bool better = pair.Value > bestCount
                    || (pair.Value == bestCount && best != ThemeKind.None && (int)pair.Key < (int)best);
                if (pair.Value >= required && better)
                {
                    best = pair.Key;
                    bestCount = pair.Value;
                }
            }

            if (best == ThemeKind.None)
            {
                return ThemeKind.None;
            }

            ThemeDefinitionData bestDefinition;
            if (catalog.TryGetTheme(best, out bestDefinition) && bestDefinition != null)
            {
                metrics.Attraction += bestDefinition.AttractionBonus;
            }

            return best;
        }

        private static ThemeKind GetPlacementTheme(ItemPlacementState placement, IContentCatalog catalog)
        {
            ItemDefinitionData definition;
            bool hasDefinition = catalog.TryGetItem(placement.ItemDefinitionId, out definition)
                && definition != null;
            if (hasDefinition && definition.Category != ItemCategory.Decor)
            {
                return ThemeKind.None;
            }

            // Yerleşimin açık teması (Plan panelinde seçilen) tanımın
            // varsayılan temasının önüne geçer; VenueSnapshotCalculator
            // ile aynı öncelik. Aksi hâlde tema değiştirerek yerleştirilen
            // dekor set bonusuna sayılmazdı.
            ThemeKind parsed;
            if (!string.IsNullOrEmpty(placement.ThemeKindId)
                && Enum.TryParse(placement.ThemeKindId, out parsed)
                && parsed != ThemeKind.None)
            {
                return parsed;
            }

            return hasDefinition ? definition.Theme : ThemeKind.None;
        }
    }
}
