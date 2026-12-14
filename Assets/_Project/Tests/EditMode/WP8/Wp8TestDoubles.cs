using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Tests.WP8
{
    /// <summary>WP8 testleri için en küçük IContentCatalog sahtecisi (WP2 FakeContentCatalog gelince o kullanılır).</summary>
    public class Wp8FakeCatalog : IContentCatalog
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

        public Wp8FakeCatalog()
        {
            Balance = new BalanceConfigData();
        }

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
        public bool TryGetOutfit(string id, out OutfitDefinitionData data) { data = null; return false; }
        public bool TryGetEvent(string id, out EventDefinitionData data) { data = null; return false; }
        public bool TryGetMilestone(string id, out MilestoneDefinitionData data) { data = null; return false; }
    }

    /// <summary>Deterministik zar sahtecisi.</summary>
    public class StubRandom : IGameRandom
    {
        public int NextInt(int minInclusive, int maxExclusive)
        {
            return minInclusive;
        }

        public float NextFloat() { return 0.5f; }

        public bool NextBool(float probability) { return probability > 0.5f; }

        public void Shuffle<T>(IList<T> items) { }
    }

    /// <summary>
    /// WP2 NightSimulator sözleşmesinin akış açısından gerekli davranışlarını taklit eder:
    /// dilimler sayacı ilerletir, CompleteNight nakde neti yazar ve NightsPlayed'i artırır
    /// (gerçek simülatör de aynısını yapar; NightNumber ilerletme NightFlow'undur).
    /// </summary>
    public class FakeNightSimulator : INightSimulator
    {
        public bool ForceForeclosure;
        public int NetProfit = 42;

        public NightSimulationState BeginNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            var sim = new NightSimulationState();
            sim.NightNumber = state.NightNumber;
            sim.Mode = state.CurrentMode;
            sim.TotalSlicesPlanned = catalog != null && catalog.Balance != null
                ? Math.Max(1, catalog.Balance.NightSliceCount) : 4;
            return sim;
        }

        public NightSliceResult SimulateSlice(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng)
        {
            int index = sim.SliceIndex;
            sim.SliceIndex++;
            var result = new NightSliceResult();
            result.SliceIndex = index;
            result.IsLastSlice = sim.SliceIndex >= Math.Max(1, sim.TotalSlicesPlanned);
            return result;
        }

        public NightReport CompleteNight(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng)
        {
            var report = new NightReport();
            report.NightNumber = sim.NightNumber;
            report.Mode = sim.Mode;
            report.NetProfit = NetProfit;
            report.Expenses.Rent = 10;
            report.Expenses.Wages = 20;
            report.Expenses.Electricity = 5;
            report.Expenses.Maintenance = 3;
            report.Expenses.Agreements = 2;
            report.ForeclosureTriggered = ForceForeclosure;
            state.Resources.Cash += NetProfit;
            state.Career.NightsPlayed++;
            report.CashAfter = state.Resources.Cash;
            return report;
        }
    }
}
