using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Tests
{
    // WP2 FakeContentCatalog'i main'e gelene kadar WP5 testlerinin kendi sahtesi.
    // (Ayni isim kullanilmaz; merge sonrasi WP2 sahtesiyle degistirilebilir.)
    public class StaffTestCatalog : IContentCatalog
    {
        public BalanceConfigData Balance { get; private set; }
        public IReadOnlyList<GameDefinitionData> Games { get; private set; }
        public IReadOnlyList<ItemDefinitionData> Items { get; private set; }
        public IReadOnlyList<RoomDefinitionData> Rooms { get; private set; }
        public IReadOnlyList<RenovationDefinitionData> Renovations { get; private set; }
        public IReadOnlyList<VenueDefinitionData> Venues { get; private set; }
        public IReadOnlyList<CustomerArchetypeData> Archetypes { get; private set; }
        public IReadOnlyList<StaffRoleData> StaffRoles { get; private set; }
        public IReadOnlyList<ThemeDefinitionData> Themes { get; private set; }
        public IReadOnlyList<PerkDefinitionData> Perks { get; private set; }
        public IReadOnlyList<OutfitDefinitionData> Outfits { get; private set; }
        public IReadOnlyList<EventDefinitionData> EventCards { get; private set; }
        public IReadOnlyList<MilestoneDefinitionData> Milestones { get; private set; }

        public StaffTestCatalog()
            : this(StaffRoleDefaults.GetAll(), new BalanceConfigData())
        {
        }

        public StaffTestCatalog(IReadOnlyList<StaffRoleData> roles, BalanceConfigData balance)
        {
            StaffRoles = roles ?? new List<StaffRoleData>();
            Balance = balance ?? new BalanceConfigData();
            Games = new List<GameDefinitionData>();
            Items = new List<ItemDefinitionData>();
            Rooms = new List<RoomDefinitionData>();
            Renovations = new List<RenovationDefinitionData>();
            Venues = new List<VenueDefinitionData>();
            Archetypes = new List<CustomerArchetypeData>();
            Themes = new List<ThemeDefinitionData>();
            Perks = new List<PerkDefinitionData>();
            Outfits = new List<OutfitDefinitionData>();
            EventCards = new List<EventDefinitionData>();
            Milestones = new List<MilestoneDefinitionData>();
        }

        public bool TryGetGame(string id, out GameDefinitionData data) { data = null; return false; }
        public bool TryGetGameByKind(GameKind kind, out GameDefinitionData data) { data = null; return false; }
        public bool TryGetItem(string id, out ItemDefinitionData data) { data = null; return false; }
        public bool TryGetRoom(string id, out RoomDefinitionData data) { data = null; return false; }
        public bool TryGetRenovation(string id, out RenovationDefinitionData data) { data = null; return false; }
        public bool TryGetVenue(string id, out VenueDefinitionData data) { data = null; return false; }
        public bool TryGetArchetype(CustomerArchetypeKind kind, out CustomerArchetypeData data) { data = null; return false; }
        public bool TryGetStaffRole(string id, out StaffRoleData data)
        {
            data = FindRole(r => r.Id == id);
            return data != null;
        }
        public bool TryGetStaffRoleByKind(StaffRoleKind kind, out StaffRoleData data)
        {
            data = FindRole(r => r.Kind == kind);
            return data != null;
        }
        public bool TryGetTheme(ThemeKind kind, out ThemeDefinitionData data) { data = null; return false; }
        public bool TryGetOutfit(string id, out OutfitDefinitionData data) { data = null; return false; }
        public bool TryGetEvent(string id, out EventDefinitionData data) { data = null; return false; }
        public bool TryGetMilestone(string id, out MilestoneDefinitionData data) { data = null; return false; }

        private StaffRoleData FindRole(Func<StaffRoleData, bool> predicate)
        {
            for (int i = 0; i < StaffRoles.Count; i++)
            {
                if (StaffRoles[i] != null && predicate(StaffRoles[i]))
                {
                    return StaffRoles[i];
                }
            }
            return null;
        }
    }

    // Deterministik LCG zar (System.Random kullanilmaz; bkz. ARCH §0-7).
    public class StaffTestRandom : IGameRandom
    {
        private uint _state;

        public StaffTestRandom(int seed)
        {
            _state = unchecked((uint)seed * 2654435761u + 12345u);
            if (_state == 0) _state = 1u;
        }

        private uint NextUInt()
        {
            _state = _state * 1664525u + 1013904223u;
            return _state;
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) return minInclusive;
            uint span = (uint)(maxExclusive - minInclusive);
            return minInclusive + (int)(NextUInt() % span);
        }

        public float NextFloat()
        {
            return (NextUInt() >> 8) / 16777216f;
        }

        public bool NextBool(float probability)
        {
            if (probability <= 0f) return false;
            if (probability >= 1f) return true;
            return NextFloat() < probability;
        }

        public void Shuffle<T>(IList<T> items)
        {
            if (items == null) return;
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = NextInt(0, i + 1);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }

    public static class StaffTestStateFactory
    {
        public static VenueInstanceState MakeVenue(string instanceId, VenueTier tier, params RoomKind[] roomKinds)
        {
            VenueInstanceState venue = new VenueInstanceState
            {
                InstanceId = instanceId,
                VenueDefinitionId = "venue_test",
                Tier = tier,
                Status = VenueStatus.Active,
                Rooms = new List<RoomInstanceState>(),
            };
            for (int i = 0; i < roomKinds.Length; i++)
            {
                venue.Rooms.Add(new RoomInstanceState
                {
                    RoomInstanceId = instanceId + "_room" + i,
                    RoomDefinitionId = "room_test",
                    Kind = roomKinds[i],
                    Placements = new List<ItemPlacementState>(),
                });
            }
            return venue;
        }

        public static GameState MakeVenueState(VenueTier tier, params RoomKind[] roomKinds)
        {
            GameState state = new GameState
            {
                NightNumber = 3,
                CurrentMode = NightMode.Venue,
                MasterSeed = 42,
            };
            VenueInstanceState venue = MakeVenue("venue1", tier, roomKinds);
            state.Venues.Add(venue);
            state.ActiveVenueInstanceId = venue.InstanceId;
            return state;
        }

        public static StaffMemberState MakeStaff(string staffId, StaffRoleKind role, StaffTrait trait)
        {
            StaffMemberState member = new StaffMemberState
            {
                StaffId = staffId,
                RoleDefinitionId = role.ToString().ToLowerInvariant(),
                RoleKind = role,
                DisplayName = "Test " + staffId,
                Skill = 3,
                Loyalty = 3,
                WagePerNight = 50,
                Morale = 70,
                Fatigue = 0,
                HiddenTrait = trait,
                TraitRevealed = true,
            };
            return member;
        }
    }
}
