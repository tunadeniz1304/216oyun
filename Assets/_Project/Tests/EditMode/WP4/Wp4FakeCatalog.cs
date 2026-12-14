using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Tests.WP4
{
    /// <summary>
    /// WP4 test kataloğu. WP2 FakeContentCatalog birleşince onunla değiştirilebilir;
    /// isim çakışmasını önlemek için WP4'e özgü adlandırıldı.
    /// </summary>
    public class Wp4FakeCatalog : IContentCatalog
    {
        public BalanceConfigData Balance { get; set; } = new BalanceConfigData();
        public List<GameDefinitionData> GamesList { get; } = new List<GameDefinitionData>();
        public List<ItemDefinitionData> ItemsList { get; } = new List<ItemDefinitionData>();
        public List<RoomDefinitionData> RoomsList { get; } = new List<RoomDefinitionData>();
        public List<RenovationDefinitionData> RenovationsList { get; } = new List<RenovationDefinitionData>();
        public List<VenueDefinitionData> VenuesList { get; } = new List<VenueDefinitionData>();
        public List<CustomerArchetypeData> ArchetypesList { get; } = new List<CustomerArchetypeData>();
        public List<StaffRoleData> StaffRolesList { get; } = new List<StaffRoleData>();
        public List<ThemeDefinitionData> ThemesList { get; } = new List<ThemeDefinitionData>();
        public List<PerkDefinitionData> PerksList { get; } = new List<PerkDefinitionData>();
        public List<OutfitDefinitionData> OutfitsList { get; } = new List<OutfitDefinitionData>();
        public List<EventDefinitionData> EventCardsList { get; } = new List<EventDefinitionData>();
        public List<MilestoneDefinitionData> MilestonesList { get; } = new List<MilestoneDefinitionData>();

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

        public bool TryGetGame(string id, out GameDefinitionData data)
        {
            return TryFind(GamesList, d => d.Id == id, out data);
        }

        public bool TryGetGameByKind(GameKind kind, out GameDefinitionData data)
        {
            return TryFind(GamesList, d => d.Kind == kind, out data);
        }

        public bool TryGetItem(string id, out ItemDefinitionData data)
        {
            return TryFind(ItemsList, d => d.Id == id, out data);
        }

        public bool TryGetRoom(string id, out RoomDefinitionData data)
        {
            return TryFind(RoomsList, d => d.Id == id, out data);
        }

        public bool TryGetRenovation(string id, out RenovationDefinitionData data)
        {
            return TryFind(RenovationsList, d => d.Id == id, out data);
        }

        public bool TryGetVenue(string id, out VenueDefinitionData data)
        {
            return TryFind(VenuesList, d => d.Id == id, out data);
        }

        public bool TryGetArchetype(CustomerArchetypeKind kind, out CustomerArchetypeData data)
        {
            return TryFind(ArchetypesList, d => d.Kind == kind, out data);
        }

        public bool TryGetStaffRole(string id, out StaffRoleData data)
        {
            return TryFind(StaffRolesList, d => d.Id == id, out data);
        }

        public bool TryGetStaffRoleByKind(StaffRoleKind kind, out StaffRoleData data)
        {
            return TryFind(StaffRolesList, d => d.Kind == kind, out data);
        }

        public bool TryGetTheme(ThemeKind kind, out ThemeDefinitionData data)
        {
            return TryFind(ThemesList, d => d.Kind == kind, out data);
        }

        public bool TryGetOutfit(string id, out OutfitDefinitionData data)
        {
            return TryFind(OutfitsList, d => d.Id == id, out data);
        }

        public bool TryGetEvent(string id, out EventDefinitionData data)
        {
            return TryFind(EventCardsList, d => d.Id == id, out data);
        }

        public bool TryGetMilestone(string id, out MilestoneDefinitionData data)
        {
            return TryFind(MilestonesList, d => d.Id == id, out data);
        }

        private static bool TryFind<T>(List<T> items, System.Predicate<T> predicate, out T data)
        {
            foreach (T item in items)
            {
                if (predicate(item))
                {
                    data = item;
                    return true;
                }
            }

            data = default(T);
            return false;
        }
    }
}
