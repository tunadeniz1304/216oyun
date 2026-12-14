using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;

namespace HouseEdge.Tests.WP10
{
    /// <summary>
    /// WP10 testleri icin yerel katalog taslagi (WP2'nin FakeContentCatalog'u
    /// merge edilince ona gecilir; bu stub yalnizca Outfit/Balance sunar).
    /// </summary>
    internal sealed class WP10StubCatalog : IContentCatalog
    {
        public WP10StubCatalog(List<OutfitDefinitionData> outfits)
        {
            Outfits = outfits ?? new List<OutfitDefinitionData>();
            Balance = new BalanceConfigData();
        }

        public BalanceConfigData Balance { get; }
        public IReadOnlyList<GameDefinitionData> Games => new List<GameDefinitionData>();
        public IReadOnlyList<ItemDefinitionData> Items => new List<ItemDefinitionData>();
        public IReadOnlyList<RoomDefinitionData> Rooms => new List<RoomDefinitionData>();
        public IReadOnlyList<RenovationDefinitionData> Renovations => new List<RenovationDefinitionData>();
        public IReadOnlyList<VenueDefinitionData> Venues => new List<VenueDefinitionData>();
        public IReadOnlyList<CustomerArchetypeData> Archetypes => new List<CustomerArchetypeData>();
        public IReadOnlyList<StaffRoleData> StaffRoles => new List<StaffRoleData>();
        public IReadOnlyList<ThemeDefinitionData> Themes => new List<ThemeDefinitionData>();
        public IReadOnlyList<PerkDefinitionData> Perks => CharacterPerkCatalog.CreateExamplePerks();
        public IReadOnlyList<OutfitDefinitionData> Outfits { get; }
        public IReadOnlyList<EventDefinitionData> EventCards => new List<EventDefinitionData>();
        public IReadOnlyList<MilestoneDefinitionData> Milestones => new List<MilestoneDefinitionData>();

        public bool TryGetGame(string id, out GameDefinitionData data) { data = null; return false; }
        public bool TryGetGameByKind(GameKind kind, out GameDefinitionData data) { data = null; return false; }
        public bool TryGetItem(string id, out ItemDefinitionData data) { data = null; return false; }
        public bool TryGetRoom(string id, out RoomDefinitionData data) { data = null; return false; }
        public bool TryGetRenovation(string id, out RenovationDefinitionData data) { data = null; return false; }
        public bool TryGetVenue(string id, out VenueDefinitionData data) { data = null; return false; }
        public bool TryGetArchetype(CustomerArchetypeKind kind, out CustomerArchetypeData data) { data = null; return false; }
        public bool TryGetStaffRole(string id, out StaffRoleData data) { data = null; return false; }
        public bool TryGetStaffRoleByKind(StaffRoleKind kind, out StaffRoleData data) { data = null; return false; }
        public bool TryGetTheme(ThemeKind kind, out ThemeDefinitionData data) { data = null; return false; }

        public bool TryGetOutfit(string id, out OutfitDefinitionData data)
        {
            foreach (OutfitDefinitionData outfit in Outfits)
            {
                if (outfit.Id == id)
                {
                    data = outfit;
                    return true;
                }
            }
            data = null;
            return false;
        }

        public bool TryGetEvent(string id, out EventDefinitionData data) { data = null; return false; }
        public bool TryGetMilestone(string id, out MilestoneDefinitionData data) { data = null; return false; }
    }

    internal static class WP10TestData
    {
        public static WP10StubCatalog CreateCatalog()
        {
            var outfits = CharacterOptionCatalog.CreateWave1OutfitDefinitions();
            outfits.AddRange(CharacterOptionCatalog.CreateWave2ShopOutfitDefinitions());
            return new WP10StubCatalog(outfits);
        }

        public static GameState CreateState(int cash)
        {
            return new GameState
            {
                Player = new PlayerState { Gender = CharacterGender.Male },
                Resources = new ResourceState { Cash = cash }
            };
        }
    }
}
