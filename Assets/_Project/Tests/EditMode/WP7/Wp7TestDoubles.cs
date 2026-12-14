using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Tests.WP7
{
    /// <summary>WP7 testlerine özel katalog sahtecisi (WP2 FakeContentCatalog gelince o kullanılır).</summary>
    public class Wp7TestCatalog : IContentCatalog
    {
        public BalanceConfigData Balance { get; set; }
        public List<GameDefinitionData> GamesList = new List<GameDefinitionData>();
        public List<ItemDefinitionData> ItemsList = new List<ItemDefinitionData>();
        public List<RoomDefinitionData> RoomsList = new List<RoomDefinitionData>();
        public List<RenovationDefinitionData> RenovationsList = new List<RenovationDefinitionData>();
        public List<VenueDefinitionData> VenuesList = new List<VenueDefinitionData>();
        public List<CustomerArchetypeData> ArchetypesList = new List<CustomerArchetypeData>();
        public List<StaffRoleData> StaffRolesList = new List<StaffRoleData>();
        public List<ThemeDefinitionData> ThemesList = new List<ThemeDefinitionData>();
        public List<PerkDefinitionData> PerksList = new List<PerkDefinitionData>();
        public List<OutfitDefinitionData> OutfitsList = new List<OutfitDefinitionData>();
        public List<EventDefinitionData> EventCardsList = new List<EventDefinitionData>();
        public List<MilestoneDefinitionData> MilestonesList = new List<MilestoneDefinitionData>();

        public IReadOnlyList<GameDefinitionData> Games { get { return GamesList; } }
        public IReadOnlyList<ItemDefinitionData> Items { get { return ItemsList; } }
        public IReadOnlyList<RoomDefinitionData> Rooms { get { return RoomsList; } }
        public IReadOnlyList<RenovationDefinitionData> Renovations { get { return RenovationsList; } }
        public IReadOnlyList<VenueDefinitionData> Venues { get { return VenuesList; } }
        public IReadOnlyList<CustomerArchetypeData> Archetypes { get { return ArchetypesList; } }
        public IReadOnlyList<StaffRoleData> StaffRoles { get { return StaffRolesList; } }
        public IReadOnlyList<ThemeDefinitionData> Themes { get { return ThemesList; } }
        public IReadOnlyList<PerkDefinitionData> Perks { get { return PerksList; } }
        public IReadOnlyList<OutfitDefinitionData> Outfits { get { return OutfitsList; } }
        public IReadOnlyList<EventDefinitionData> EventCards { get { return EventCardsList; } }
        public IReadOnlyList<MilestoneDefinitionData> Milestones { get { return MilestonesList; } }

        public Wp7TestCatalog()
        {
            Balance = new BalanceConfigData();
            ItemsList.Add(Wp7Factory.MakeItem("item_table", 400, GameKind.HiLo));
            ItemsList.Add(Wp7Factory.MakeItem("item_slot", 500, GameKind.Slot));
            ItemsList.Add(Wp7Factory.MakeItem("item_expensive", 900, GameKind.None));
            ItemsList.Add(Wp7Factory.MakeItem("item_mid", 500, GameKind.None));
            ItemsList.Add(Wp7Factory.MakeItem("item_cheap", 100, GameKind.None));
            VenuesList.Add(Wp7Factory.MakeVenueDef("venue_tier1", VenueTier.Tier1, Neighborhood.Harbor, 1500));
            VenuesList.Add(Wp7Factory.MakeVenueDef("venue_tier2", VenueTier.Tier2, Neighborhood.Market, 6000));
            VenuesList.Add(Wp7Factory.MakeVenueDef("venue_tier3", VenueTier.Tier3, Neighborhood.Seaside, 15000));
            MilestonesList = MilestoneDefinitions.CreateWave1Milestones();
        }

        public bool TryGetGame(string id, out GameDefinitionData data) { data = GamesList.Find(g => g.Id == id); return data != null; }
        public bool TryGetGameByKind(GameKind kind, out GameDefinitionData data) { data = GamesList.Find(g => g.Kind == kind); return data != null; }
        public bool TryGetItem(string id, out ItemDefinitionData data) { data = ItemsList.Find(i => i.Id == id); return data != null; }
        public bool TryGetRoom(string id, out RoomDefinitionData data) { data = RoomsList.Find(r => r.Id == id); return data != null; }
        public bool TryGetRenovation(string id, out RenovationDefinitionData data) { data = RenovationsList.Find(r => r.Id == id); return data != null; }
        public bool TryGetVenue(string id, out VenueDefinitionData data) { data = VenuesList.Find(v => v.Id == id); return data != null; }
        public bool TryGetArchetype(CustomerArchetypeKind kind, out CustomerArchetypeData data) { data = ArchetypesList.Find(a => a.Kind == kind); return data != null; }
        public bool TryGetStaffRole(string id, out StaffRoleData data) { data = StaffRolesList.Find(s => s.Id == id); return data != null; }
        public bool TryGetStaffRoleByKind(StaffRoleKind kind, out StaffRoleData data) { data = StaffRolesList.Find(s => s.Kind == kind); return data != null; }
        public bool TryGetTheme(ThemeKind kind, out ThemeDefinitionData data) { data = ThemesList.Find(t => t.Kind == kind); return data != null; }
        public bool TryGetOutfit(string id, out OutfitDefinitionData data) { data = OutfitsList.Find(o => o.Id == id); return data != null; }
        public bool TryGetEvent(string id, out EventDefinitionData data) { data = EventCardsList.Find(e => e.Id == id); return data != null; }
        public bool TryGetMilestone(string id, out MilestoneDefinitionData data) { data = MilestonesList.Find(m => m.Id == id); return data != null; }
    }

    /// <summary>Belirlenimci LCG tabanlı sahte RNG (WP2 SystemRandomSource yer tutucusu).</summary>
    public class StubRandom : IGameRandom
    {
        private uint state;

        public StubRandom(int seed)
        {
            state = unchecked((uint)seed);
            if (state == 0) state = 1;
        }

        private uint NextUInt()
        {
            state = state * 1664525u + 1013904223u;
            return state;
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            return minInclusive + (int)(NextUInt() % (uint)(maxExclusive - minInclusive));
        }

        public float NextFloat() { return NextUInt() / 4294967296f; }

        public bool NextBool(float probability) { return NextFloat() < probability; }

        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = NextInt(0, i + 1);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }

    public static class Wp7Factory
    {
        public static GameState MakeState(int nightNumber, int cash)
        {
            GameState state = new GameState();
            state.NightNumber = nightNumber;
            state.TotalNights = 60;
            state.Resources.Cash = cash;
            state.Resources.Reputation = 20f;
            state.Resources.CustomerTrust = 50f;
            state.Secondary.CreditScore = 50;
            state.Player.DisplayName = "Tester";
            return state;
        }

        public static ItemDefinitionData MakeItem(string id, int price, GameKind kind)
        {
            ItemDefinitionData def = new ItemDefinitionData();
            def.Id = id;
            def.DisplayNameEn = id;
            def.PriceStandard = price;
            def.GameKind = kind;
            return def;
        }

        public static VenueDefinitionData MakeVenueDef(string id, VenueTier tier, Neighborhood hood, int price)
        {
            VenueDefinitionData def = new VenueDefinitionData();
            def.Id = id;
            def.DisplayNameEn = id;
            def.Tier = tier;
            def.Neighborhood = hood;
            def.PurchasePrice = price;
            return def;
        }

        public static VenueInstanceState MakeVenue(string instanceId, string defId, VenueTier tier, Neighborhood hood)
        {
            VenueInstanceState venue = new VenueInstanceState();
            venue.InstanceId = instanceId;
            venue.VenueDefinitionId = defId;
            venue.Tier = tier;
            venue.Neighborhood = hood;
            venue.Status = VenueStatus.Active;
            RoomInstanceState room = new RoomInstanceState();
            room.RoomInstanceId = instanceId + "_main";
            room.RoomDefinitionId = "main_hall";
            room.Kind = RoomKind.MainHall;
            venue.Rooms.Add(room);
            return venue;
        }

        public static ItemPlacementState MakePlacement(string placementId, string itemId, ItemQuality quality, GameKind kind)
        {
            ItemPlacementState placement = new ItemPlacementState();
            placement.PlacementId = placementId;
            placement.ItemDefinitionId = itemId;
            placement.Quality = quality;
            placement.GameKind = kind;
            return placement;
        }
    }
}
