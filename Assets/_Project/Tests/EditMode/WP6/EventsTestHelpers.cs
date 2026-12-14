using System;
using System.Collections.Generic;
using System.IO;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Tests
{
    // Tohumlu test RNG'si: SystemRandomSource (WP2) henuz main'de yok;
    // ayni IGameRandom sozlesmesini test icinde saglar.
    public class SeededTestRandom : IGameRandom
    {
        private readonly Random _random;

        public SeededTestRandom(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }
            return _random.Next(minInclusive, maxExclusive);
        }

        public float NextFloat()
        {
            return (float)_random.NextDouble();
        }

        public bool NextBool(float probability)
        {
            if (probability <= 0f)
            {
                return false;
            }
            if (probability >= 1f)
            {
                return true;
            }
            return NextFloat() < probability;
        }

        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = NextInt(0, i + 1);
                T temp = items[i];
                items[i] = items[j];
                items[j] = temp;
            }
        }
    }

    // WP2'nin FakeContentCatalog'u gelene kadar WP6 testlerinin kendi katalogu.
    public class Wp6FakeContentCatalog : IContentCatalog
    {
        public BalanceConfigData Balance { get; private set; }
        public List<ItemDefinitionData> ItemList = new List<ItemDefinitionData>();
        public List<RoomDefinitionData> RoomList = new List<RoomDefinitionData>();
        public List<StaffRoleData> StaffRoleList = new List<StaffRoleData>();
        public List<EventDefinitionData> EventList = new List<EventDefinitionData>();

        public Wp6FakeContentCatalog()
        {
            Balance = new BalanceConfigData();

            ItemList.Add(MakeItem("slot_machine", GameKind.Slot, ItemCategory.Game, 400, true, 1));
            ItemList.Add(MakeItem("roulette_table", GameKind.Roulette, ItemCategory.Game, 800, false, 6));
            ItemList.Add(MakeItem("security_camera", GameKind.None, ItemCategory.Security, 300, false, 0));
            ItemList.Add(MakeItem("generator", GameKind.None, ItemCategory.Infrastructure, 500, false, 0));

            RoomList.Add(MakeRoom("main_hall", RoomKind.MainHall));
            RoomList.Add(MakeRoom("bar", RoomKind.Bar));
            RoomList.Add(MakeRoom("front_business", RoomKind.FrontParavan));
            RoomList.Add(MakeRoom("secret_entrance", RoomKind.HiddenEntrance));
            RoomList.Add(MakeRoom("vip_room", RoomKind.VipRoom));

            StaffRoleList.Add(MakeRole("dealer", StaffRoleKind.Dealer));
            StaffRoleList.Add(MakeRole("bouncer", StaffRoleKind.Security));
            StaffRoleList.Add(MakeRole("waiter", StaffRoleKind.Waiter));
            StaffRoleList.Add(MakeRole("bartender", StaffRoleKind.Bartender));
            StaffRoleList.Add(MakeRole("technician", StaffRoleKind.Technician));
            StaffRoleList.Add(MakeRole("cleaner", StaffRoleKind.Cleaner));
            StaffRoleList.Add(MakeRole("door_attendant", StaffRoleKind.Doorman));
            StaffRoleList.Add(MakeRole("accountant", StaffRoleKind.Accountant));
        }

        private static ItemDefinitionData MakeItem(string id, GameKind kind, ItemCategory category, int price, bool isMachine, int capacity)
        {
            ItemDefinitionData item = new ItemDefinitionData();
            item.Id = id;
            item.GameKind = kind;
            item.Category = category;
            item.PriceStandard = price;
            item.IsMachine = isMachine;
            item.Capacity = capacity;
            item.CanBreak = isMachine;
            return item;
        }

        private static RoomDefinitionData MakeRoom(string id, RoomKind kind)
        {
            RoomDefinitionData room = new RoomDefinitionData();
            room.Id = id;
            room.Kind = kind;
            return room;
        }

        private static StaffRoleData MakeRole(string id, StaffRoleKind kind)
        {
            StaffRoleData role = new StaffRoleData();
            role.Id = id;
            role.Kind = kind;
            role.WageMin = 30;
            role.WageMax = 80;
            return role;
        }

        public IReadOnlyList<GameDefinitionData> Games { get { return new List<GameDefinitionData>(); } }
        public IReadOnlyList<ItemDefinitionData> Items { get { return ItemList; } }
        public IReadOnlyList<RoomDefinitionData> Rooms { get { return RoomList; } }
        public IReadOnlyList<RenovationDefinitionData> Renovations { get { return new List<RenovationDefinitionData>(); } }
        public IReadOnlyList<VenueDefinitionData> Venues { get { return new List<VenueDefinitionData>(); } }
        public IReadOnlyList<CustomerArchetypeData> Archetypes { get { return new List<CustomerArchetypeData>(); } }
        public IReadOnlyList<StaffRoleData> StaffRoles { get { return StaffRoleList; } }
        public IReadOnlyList<ThemeDefinitionData> Themes { get { return new List<ThemeDefinitionData>(); } }
        public IReadOnlyList<PerkDefinitionData> Perks { get { return new List<PerkDefinitionData>(); } }
        public IReadOnlyList<OutfitDefinitionData> Outfits { get { return new List<OutfitDefinitionData>(); } }
        public IReadOnlyList<EventDefinitionData> EventCards { get { return EventList; } }
        public IReadOnlyList<MilestoneDefinitionData> Milestones { get { return new List<MilestoneDefinitionData>(); } }

        public bool TryGetGame(string id, out GameDefinitionData data) { data = null; return false; }
        public bool TryGetGameByKind(GameKind kind, out GameDefinitionData data) { data = null; return false; }

        public bool TryGetItem(string id, out ItemDefinitionData data)
        {
            data = ItemList.Find(delegate (ItemDefinitionData i) { return i.Id == id; });
            return data != null;
        }

        public bool TryGetRoom(string id, out RoomDefinitionData data)
        {
            data = RoomList.Find(delegate (RoomDefinitionData r) { return r.Id == id; });
            return data != null;
        }

        public bool TryGetRenovation(string id, out RenovationDefinitionData data) { data = null; return false; }
        public bool TryGetVenue(string id, out VenueDefinitionData data) { data = null; return false; }
        public bool TryGetArchetype(CustomerArchetypeKind kind, out CustomerArchetypeData data) { data = null; return false; }

        public bool TryGetStaffRole(string id, out StaffRoleData data)
        {
            data = StaffRoleList.Find(delegate (StaffRoleData r) { return r.Id == id; });
            return data != null;
        }

        public bool TryGetStaffRoleByKind(StaffRoleKind kind, out StaffRoleData data)
        {
            data = StaffRoleList.Find(delegate (StaffRoleData r) { return r.Kind == kind; });
            return data != null;
        }

        public bool TryGetTheme(ThemeKind kind, out ThemeDefinitionData data) { data = null; return false; }
        public bool TryGetOutfit(string id, out OutfitDefinitionData data) { data = null; return false; }

        public bool TryGetEvent(string id, out EventDefinitionData data)
        {
            data = EventList.Find(delegate (EventDefinitionData e) { return e.Id == id; });
            return data != null;
        }

        public bool TryGetMilestone(string id, out MilestoneDefinitionData data) { data = null; return false; }
    }

    public static class EventsTestHelpers
    {
        private static List<ExtendedEventDefinitionData> _cachedDefinitions;
        private static string _cachedInstantJson;
        private static string _cachedDecisionJson;

        public static string InstantJson
        {
            get
            {
                LoadRaw();
                return _cachedInstantJson;
            }
        }

        public static string DecisionJson
        {
            get
            {
                LoadRaw();
                return _cachedDecisionJson;
            }
        }

        public static List<ExtendedEventDefinitionData> LoadDefinitions()
        {
            if (_cachedDefinitions != null)
            {
                return _cachedDefinitions;
            }
            LoadRaw();
            EventsImportResult result = EventsJsonImporter.ParseBoth(_cachedInstantJson, _cachedDecisionJson);
            _cachedDefinitions = result.Definitions;
            return _cachedDefinitions;
        }

        private static void LoadRaw()
        {
            if (_cachedInstantJson != null)
            {
                return;
            }
            string eventsFolder = Path.Combine(FindRepoRoot(), "content", "events");
            _cachedInstantJson = File.ReadAllText(Path.Combine(eventsFolder, EventsJsonImporter.InstantEventsFileName));
            _cachedDecisionJson = File.ReadAllText(Path.Combine(eventsFolder, EventsJsonImporter.DecisionEventsFileName));
        }

        public static string FindRepoRoot()
        {
            string envRoot = Environment.GetEnvironmentVariable("HOUSE_EDGE_REPO_ROOT");
            if (!string.IsNullOrEmpty(envRoot) && File.Exists(Path.Combine(envRoot, "content", "events", "instant_events.json")))
            {
                return envRoot;
            }

            string[] starts = new[]
            {
                Directory.GetCurrentDirectory(),
                AppContext.BaseDirectory
            };
            for (int s = 0; s < starts.Length; s++)
            {
                DirectoryInfo dir = new DirectoryInfo(starts[s]);
                for (int depth = 0; depth < 10 && dir != null; depth++)
                {
                    if (File.Exists(Path.Combine(dir.FullName, "content", "events", "instant_events.json")))
                    {
                        return dir.FullName;
                    }
                    dir = dir.Parent;
                }
            }
            throw new DirectoryNotFoundException("content/events/instant_events.json bulunamadı (HOUSE_EDGE_REPO_ROOT ayarlayın).");
        }

        public static ExtendedEventDefinitionData FindDefinition(string eventId)
        {
            List<ExtendedEventDefinitionData> definitions = LoadDefinitions();
            for (int i = 0; i < definitions.Count; i++)
            {
                if (definitions[i].Id == eventId)
                {
                    return definitions[i];
                }
            }
            throw new KeyNotFoundException("Tanım yok: " + eventId);
        }

        public static GameState CreateState(VenueTier tier, int nightNumber)
        {
            return CreateState(tier, nightNumber, true, false);
        }

        public static GameState CreateState(VenueTier tier, int nightNumber, bool includeVenue, bool includeBar)
        {
            GameState state = new GameState();
            state.NightNumber = nightNumber;
            state.MasterSeed = 12345;
            state.CurrentMode = includeVenue ? NightMode.Venue : NightMode.Street;
            state.Resources.Cash = 1000;
            state.Resources.Reputation = 20f;
            state.Resources.Heat = 0f;
            state.Resources.CustomerTrust = 50f;
            state.Resources.TonightSatisfaction = 50f;
            state.Resources.LastNightSatisfaction = 50f;
            state.Secondary.CommissionerRelation = 20f;
            state.Secondary.CreditScore = 50;
            state.Secondary.Prestige = 0;

            if (!includeVenue)
            {
                return state;
            }

            VenueInstanceState venue = new VenueInstanceState();
            venue.InstanceId = "venue_1";
            venue.VenueDefinitionId = "venue_tier1";
            venue.Tier = tier;
            venue.Status = VenueStatus.Active;
            venue.Rooms.Add(MakeRoom("room_main", "main_hall", RoomKind.MainHall));
            if (includeBar)
            {
                venue.Rooms.Add(MakeRoom("room_bar", "bar", RoomKind.Bar));
            }
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = venue.InstanceId;
            return state;
        }

        private static RoomInstanceState MakeRoom(string instanceId, string definitionId, RoomKind kind)
        {
            RoomInstanceState room = new RoomInstanceState();
            room.RoomInstanceId = instanceId;
            room.RoomDefinitionId = definitionId;
            room.Kind = kind;
            return room;
        }

        public static ItemPlacementState AddPlacement(
            GameState state,
            string placementId,
            string itemDefinitionId,
            GameKind gameKind,
            int durability,
            bool isBroken = false,
            bool isRigged = false)
        {
            VenueInstanceState venue = EventsKeyMaps.GetActiveVenue(state);
            ItemPlacementState placement = new ItemPlacementState();
            placement.PlacementId = placementId;
            placement.ItemDefinitionId = itemDefinitionId;
            placement.GameKind = gameKind;
            placement.Durability = durability;
            placement.IsBroken = isBroken;
            placement.IsRigged = isRigged;
            placement.WidthCells = 1;
            placement.HeightCells = 1;
            venue.Rooms[0].Placements.Add(placement);
            return placement;
        }

        public static StaffMemberState AddStaff(
            GameState state,
            string staffId,
            StaffRoleKind kind,
            string roleDefinitionId,
            int skill = 3,
            int loyalty = 3,
            int morale = 70,
            int wage = 40,
            bool onLeave = false)
        {
            StaffMemberState member = new StaffMemberState();
            member.StaffId = staffId;
            member.RoleKind = kind;
            member.RoleDefinitionId = roleDefinitionId;
            member.DisplayName = staffId;
            member.Skill = skill;
            member.Loyalty = loyalty;
            member.Morale = morale;
            member.WagePerNight = wage;
            member.IsOnLeaveTonight = onLeave;
            state.Staff.Add(member);
            return member;
        }

        public static ExtendedEventDefinitionData MakeSyntheticDefinition(
            string id,
            EventKind kind,
            float weight,
            int wave,
            int cooldownNights)
        {
            ExtendedEventDefinitionData definition = new ExtendedEventDefinitionData();
            definition.Id = id;
            definition.Kind = kind;
            definition.Wave = wave;
            definition.Weight = weight;
            definition.CooldownNights = cooldownNights;
            definition.Condition = new EventConditionData();
            return definition;
        }

        public static NightSimulationState MakeSim(int customersArrived, int drinkRevenue)
        {
            NightSimulationState sim = new NightSimulationState();
            sim.CustomersArrived = customersArrived;
            sim.DrinkRevenue = drinkRevenue;
            return sim;
        }
    }
}
