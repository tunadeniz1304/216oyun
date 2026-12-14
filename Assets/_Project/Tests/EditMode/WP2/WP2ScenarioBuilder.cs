using HouseEdge.Core.Contracts;

namespace HouseEdge.Tests.WP2
{
    /// <summary>
    /// D-03 senaryosu (BALANCE Bölüm 11): 1. basamak, 2 Hi-Lo masası,
    /// 2 krupiye (yetenek 1, $30/gece), itibar 40, ev avantajı %5.
    /// </summary>
    public static class WP2ScenarioBuilder
    {
        public const string VenueInstanceId = "venue_instance_1";
        public const string MainRoomInstanceId = "room_main_1";

        public static GameState CreateTier1VenueState(int masterSeed)
        {
            GameState state = new GameState();
            state.MasterSeed = masterSeed;
            state.NightNumber = 1;
            state.CurrentMode = NightMode.Venue;
            state.CurrentNeighborhood = Neighborhood.Harbor;
            state.CurrentPhase = NightPhase.Open;
            state.ActiveVenueInstanceId = VenueInstanceId;

            state.Resources.Cash = 500;
            state.Resources.Reputation = 40f;
            state.Resources.Heat = 0f;
            state.Resources.CustomerTrust = 50f;
            state.Resources.LastNightSatisfaction = 50f;
            state.Resources.TonightSatisfaction = 50f;
            state.Secondary.CommissionerRelation = 20f;

            VenueInstanceState venue = new VenueInstanceState();
            venue.InstanceId = VenueInstanceId;
            venue.VenueDefinitionId = "venue_tier1_harbor";
            venue.Tier = VenueTier.Tier1;
            venue.Neighborhood = Neighborhood.Harbor;
            venue.DisplayName = "Back Room";
            venue.Status = VenueStatus.Active;
            venue.Metrics.Attraction = 4;
            venue.Metrics.Capacity = 8;

            RoomInstanceState room = new RoomInstanceState();
            room.RoomInstanceId = MainRoomInstanceId;
            room.RoomDefinitionId = "main_hall";
            room.Kind = RoomKind.MainHall;
            room.GridWidth = 6;
            room.GridHeight = 4;
            room.Placements.Add(HiLoPlacement("table_hilo_1", 0, 0));
            room.Placements.Add(HiLoPlacement("table_hilo_2", 2, 0));
            venue.Rooms.Add(room);
            state.Venues.Add(venue);

            state.Staff.Add(Dealer("dealer_1", "table_hilo_1", 1, 30));
            state.Staff.Add(Dealer("dealer_2", "table_hilo_2", 1, 30));

            state.TonightPlan.Mode = NightMode.Venue;
            state.TonightPlan.BribePaidTonight = 0;
            return state;
        }

        public static ItemPlacementState HiLoPlacement(string placementId, int x, int y)
        {
            ItemPlacementState p = new ItemPlacementState();
            p.PlacementId = placementId;
            p.ItemDefinitionId = "hi_lo_table";
            p.GameKind = GameKind.HiLo;
            p.Quality = ItemQuality.Standard;
            p.GridX = x;
            p.GridY = y;
            p.WidthCells = 2;
            p.HeightCells = 1;
            p.Durability = 100;
            p.RuleVariantId = "house_wins_ties";
            return p;
        }

        public static ItemPlacementState SlotPlacement(string placementId, int x, int y)
        {
            ItemPlacementState p = new ItemPlacementState();
            p.PlacementId = placementId;
            p.ItemDefinitionId = "slot_machine";
            p.GameKind = GameKind.Slot;
            p.Quality = ItemQuality.Standard;
            p.GridX = x;
            p.GridY = y;
            p.WidthCells = 1;
            p.HeightCells = 1;
            p.Durability = 100;
            p.TargetRtp = 0.90f;
            return p;
        }

        public static StaffMemberState Dealer(string staffId, string placementId, int skill, int wage)
        {
            StaffMemberState s = new StaffMemberState();
            s.StaffId = staffId;
            s.RoleDefinitionId = "dealer";
            s.RoleKind = StaffRoleKind.Dealer;
            s.DisplayName = staffId;
            s.Skill = skill;
            s.Loyalty = 3;
            s.WagePerNight = wage;
            s.Morale = 70;
            s.Fatigue = 0;
            s.HiddenTrait = StaffTrait.Honest;
            s.AssignedVenueInstanceId = VenueInstanceId;
            s.AssignedPlacementId = placementId;
            return s;
        }

        public static VenueInstanceState ActiveVenue(GameState state)
        {
            for (int i = 0; i < state.Venues.Count; i++)
            {
                if (state.Venues[i].InstanceId == VenueInstanceId)
                {
                    return state.Venues[i];
                }
            }
            return null;
        }
    }
}
