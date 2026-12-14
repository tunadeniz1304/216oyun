using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Tests.WP4
{
    public static class Wp4TestData
    {
        public static Wp4FakeCatalog MakeCatalog()
        {
            var catalog = new Wp4FakeCatalog();

            catalog.ItemsList.Add(new ItemDefinitionData
            {
                Id = "slot_machine", DisplayNameEn = "Slot Machine", Category = ItemCategory.Game,
                GameKind = GameKind.Slot, PriceStandard = 800, NightlyUpkeep = 15,
                WidthCells = 1, HeightCells = 1, Capacity = 1, Attraction = 2,
                CanBreak = true, IsMachine = true, MinTier = 1, Wave = 1
            });
            catalog.ItemsList.Add(new ItemDefinitionData
            {
                Id = "roulette_table", DisplayNameEn = "Roulette Table", Category = ItemCategory.Game,
                GameKind = GameKind.Roulette, PriceStandard = 3000, WidthCells = 2, HeightCells = 2,
                Capacity = 6, Attraction = 6, CanBreak = true, RequiresDealer = true, MinTier = 1, Wave = 1
            });
            catalog.ItemsList.Add(new ItemDefinitionData
            {
                Id = "hilo_table", DisplayNameEn = "Hi-Lo Table", Category = ItemCategory.Game,
                GameKind = GameKind.HiLo, PriceStandard = 400, WidthCells = 2, HeightCells = 1,
                Capacity = 4, Attraction = 2, RequiresDealer = true, MinTier = 1, Wave = 1
            });
            catalog.ItemsList.Add(new ItemDefinitionData
            {
                Id = "video_poker_machine", DisplayNameEn = "Video Poker", Category = ItemCategory.Game,
                GameKind = GameKind.VideoPoker, PriceStandard = 900, WidthCells = 1, HeightCells = 1,
                Capacity = 1, Attraction = 2, IsMachine = true, MinTier = 3, Wave = 1
            });
            catalog.ItemsList.Add(new ItemDefinitionData
            {
                Id = "neon_sign", DisplayNameEn = "Neon Sign", Category = ItemCategory.Decor,
                PriceStandard = 600, NightlyUpkeep = 10, WidthCells = 1, HeightCells = 1,
                Attraction = 6, Concealment = -4, Theme = ThemeKind.NeonClub, MinTier = 1, Wave = 1
            });
            catalog.ItemsList.Add(new ItemDefinitionData
            {
                Id = "coffee_plant", DisplayNameEn = "Coffee Plant", Category = ItemCategory.Decor,
                PriceStandard = 100, WidthCells = 1, HeightCells = 1,
                Attraction = 1, Theme = ThemeKind.Coffeehouse, MinTier = 1, Wave = 1
            });

            catalog.RoomsList.Add(new RoomDefinitionData
            {
                Id = "main_hall", DisplayNameEn = "Main Hall", Kind = RoomKind.MainHall,
                InstallCost = 0, NightlyRentIncrease = 0, GridWidth = 6, GridHeight = 4, MinTier = 1, Wave = 1
            });
            catalog.RoomsList.Add(new RoomDefinitionData
            {
                Id = "front_paravan", DisplayNameEn = "Front Paravan", Kind = RoomKind.FrontParavan,
                InstallCost = 0, NightlyRentIncrease = 10, GridWidth = 4, GridHeight = 3, MinTier = 1, Wave = 1
            });
            catalog.RoomsList.Add(new RoomDefinitionData
            {
                Id = "toilet_room", DisplayNameEn = "Toilet and Cloakroom", Kind = RoomKind.ToiletCloakroom,
                InstallCost = 600, NightlyRentIncrease = 15, GridWidth = 3, GridHeight = 3,
                ComfortBonus = 3, MinTier = 1, Wave = 1
            });
            catalog.RoomsList.Add(new RoomDefinitionData
            {
                Id = "bar_room", DisplayNameEn = "Bar", Kind = RoomKind.Bar,
                InstallCost = 1200, NightlyRentIncrease = 40, GridWidth = 4, GridHeight = 4, MinTier = 1, Wave = 1
            });
            catalog.RoomsList.Add(new RoomDefinitionData
            {
                Id = "slot_salon", DisplayNameEn = "Slot Salon", Kind = RoomKind.SlotSalon,
                InstallCost = 2500, NightlyRentIncrease = 80, GridWidth = 6, GridHeight = 6, MinTier = 2, Wave = 1
            });
            catalog.RoomsList.Add(new RoomDefinitionData
            {
                Id = "cash_office", DisplayNameEn = "Cash Office", Kind = RoomKind.CashOffice,
                InstallCost = 2000, NightlyRentIncrease = 30, GridWidth = 4, GridHeight = 4,
                SecurityBonus = 2, MinTier = 2, Wave = 1
            });

            catalog.RenovationsList.Add(new RenovationDefinitionData
            {
                Id = "trash_cleanup", DisplayNameEn = "Trash Cleanup", Kind = RenovationKind.TrashCleanup,
                Cost = 30, IsPerTrashPile = true, MinTier = 1, Wave = 1
            });
            catalog.RenovationsList.Add(new RenovationDefinitionData
            {
                Id = "wall_repair", DisplayNameEn = "Wall Repair", Kind = RenovationKind.WallRepair,
                Cost = 300, ComfortBonus = 5, MinTier = 1, Wave = 1
            });
            catalog.RenovationsList.Add(new RenovationDefinitionData
            {
                Id = "flooring", DisplayNameEn = "Flooring", Kind = RenovationKind.Flooring,
                Cost = 400, AttractionBonus = 4, MinTier = 1, Wave = 1
            });
            catalog.RenovationsList.Add(new RenovationDefinitionData
            {
                Id = "electrical", DisplayNameEn = "Electrical", Kind = RenovationKind.Electrical,
                Cost = 600, MinTier = 1, Wave = 1
            });
            catalog.RenovationsList.Add(new RenovationDefinitionData
            {
                Id = "plumbing", DisplayNameEn = "Plumbing", Kind = RenovationKind.Plumbing,
                Cost = 500, MinTier = 1, Wave = 1
            });
            catalog.RenovationsList.Add(new RenovationDefinitionData
            {
                Id = "paint_and_signage", DisplayNameEn = "Paint and Signage", Kind = RenovationKind.PaintAndSignage,
                Cost = 200, AttractionBonus = 3, MinTier = 1, Wave = 1
            });

            catalog.VenuesList.Add(new VenueDefinitionData
            {
                Id = "venue_tier1_harbor", DisplayNameEn = "Back Room", ParavanNameEn = "Coffeehouse",
                Tier = VenueTier.Tier1, Neighborhood = Neighborhood.Harbor,
                PurchasePrice = 1500, BaseRentPerNight = 60, MaxRooms = 3,
                InitialRoomKinds = new List<RoomKind> { RoomKind.MainHall },
                InitialTrashPileCount = 2, Wave = 1
            });
            catalog.VenuesList.Add(new VenueDefinitionData
            {
                Id = "venue_tier2_market", DisplayNameEn = "Old Depot", ParavanNameEn = "Night Club",
                Tier = VenueTier.Tier2, Neighborhood = Neighborhood.Market,
                PurchasePrice = 6000, BaseRentPerNight = 120, MaxRooms = 6,
                InitialRoomKinds = new List<RoomKind> { RoomKind.MainHall, RoomKind.Bar },
                InitialTrashPileCount = 1, Wave = 1
            });
            catalog.VenuesList.Add(new VenueDefinitionData
            {
                Id = "venue_tier3_seaside", DisplayNameEn = "Hotel Basement", ParavanNameEn = "Hotel",
                Tier = VenueTier.Tier3, Neighborhood = Neighborhood.Seaside,
                PurchasePrice = 15000, BaseRentPerNight = 300, MaxRooms = 9,
                InitialRoomKinds = new List<RoomKind> { RoomKind.MainHall },
                InitialTrashPileCount = 0, Wave = 1
            });

            catalog.ThemesList.Add(new ThemeDefinitionData
            {
                Id = "theme_coffeehouse", Kind = ThemeKind.Coffeehouse, DisplayNameEn = "Coffeehouse",
                RequiredDecorCount = 5, AttractionBonus = 5, MinTier = 1, Wave = 1
            });
            catalog.ThemesList.Add(new ThemeDefinitionData
            {
                Id = "theme_neon_club", Kind = ThemeKind.NeonClub, DisplayNameEn = "Neon Club",
                RequiredDecorCount = 5, AttractionBonus = 6, MinTier = 2, Wave = 1
            });

            return catalog;
        }

        public static VenueDefinitionData GetVenueDef(Wp4FakeCatalog catalog, string id)
        {
            VenueDefinitionData definition;
            catalog.TryGetVenue(id, out definition);
            return definition;
        }

        public static GameState MakeStateWithVenue(Wp4FakeCatalog catalog, string venueDefinitionId, int cash)
        {
            var state = new GameState();
            state.Resources.Cash = cash;
            state.CurrentMode = NightMode.Venue;
            VenueInstanceState venue = BuildVenueService.CreateVenueInstance(
                GetVenueDef(catalog, venueDefinitionId), catalog, "");
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = venue.InstanceId;
            state.CurrentNeighborhood = venue.Neighborhood;
            return state;
        }

        public static GameState MakeStreetState(int cash, bool cityMapUnlocked)
        {
            var state = new GameState();
            state.Resources.Cash = cash;
            state.Street.IsCityMapUnlocked = cityMapUnlocked;
            return state;
        }

        public static ItemPlacementState MakePlacement(string itemDefinitionId, int gridX, int gridY,
            int rotationQuarterTurns, int widthCells, int heightCells)
        {
            return new ItemPlacementState
            {
                PlacementId = System.Guid.NewGuid().ToString("N"),
                ItemDefinitionId = itemDefinitionId,
                GridX = gridX,
                GridY = gridY,
                RotationQuarterTurns = rotationQuarterTurns,
                WidthCells = widthCells,
                HeightCells = heightCells,
                Durability = 100,
                Quality = ItemQuality.Standard
            };
        }
    }
}
