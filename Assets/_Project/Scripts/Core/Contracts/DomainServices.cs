using System;
using System.Collections.Generic;

namespace HouseEdge.Core.Contracts
{
    public interface IContentCatalog
    {
        BalanceConfigData Balance { get; }
        IReadOnlyList<GameDefinitionData> Games { get; }
        IReadOnlyList<ItemDefinitionData> Items { get; }
        IReadOnlyList<RoomDefinitionData> Rooms { get; }
        IReadOnlyList<RenovationDefinitionData> Renovations { get; }
        IReadOnlyList<VenueDefinitionData> Venues { get; }
        IReadOnlyList<CustomerArchetypeData> Archetypes { get; }
        IReadOnlyList<StaffRoleData> StaffRoles { get; }
        IReadOnlyList<ThemeDefinitionData> Themes { get; }
        IReadOnlyList<PerkDefinitionData> Perks { get; }
        IReadOnlyList<OutfitDefinitionData> Outfits { get; }
        IReadOnlyList<EventDefinitionData> EventCards { get; }
        IReadOnlyList<MilestoneDefinitionData> Milestones { get; }
        bool TryGetGame(string id, out GameDefinitionData data);
        bool TryGetGameByKind(GameKind kind, out GameDefinitionData data);
        bool TryGetItem(string id, out ItemDefinitionData data);
        bool TryGetRoom(string id, out RoomDefinitionData data);
        bool TryGetRenovation(string id, out RenovationDefinitionData data);
        bool TryGetVenue(string id, out VenueDefinitionData data);
        bool TryGetArchetype(CustomerArchetypeKind kind, out CustomerArchetypeData data);
        bool TryGetStaffRole(string id, out StaffRoleData data);
        bool TryGetStaffRoleByKind(StaffRoleKind kind, out StaffRoleData data);
        bool TryGetTheme(ThemeKind kind, out ThemeDefinitionData data);
        bool TryGetOutfit(string id, out OutfitDefinitionData data);
        bool TryGetEvent(string id, out EventDefinitionData data);
        bool TryGetMilestone(string id, out MilestoneDefinitionData data);
    }

    [Serializable]
    public class PlacementValidationResult
    {
        public bool IsValid = false;
        public string ReasonCode = "";
        public bool OutOfBounds = false;
        public bool OverlapsPlacement = false;
        public bool BlockedByTrash = false;
        public bool PowerLimitExceeded = false;
        public bool TierLocked = false;
    }

    public interface IGridValidator
    {
        PlacementValidationResult Validate(GameState state, VenueInstanceState venue, RoomInstanceState room, ItemPlacementState proposed, IContentCatalog catalog);
    }

    public interface IResourceEffectApplier
    {
        void Apply(GameState state, IReadOnlyList<ResourceEffectData> effects);
        void ApplyDelta(GameState state, ResourceKind resource, float amount);
    }

    public interface IStaffGenerator
    {
        IReadOnlyList<StaffCandidateState> GenerateCandidates(GameState state, IContentCatalog catalog, IGameRandom rng, int count);
    }

    [Serializable]
    public class StaffNightResult
    {
        public int WagesDue = 0;
        public int WagesPaid = 0;
        public int TheftAmount = 0;
        public List<string> UnpaidStaffIds = new List<string>();
        public List<string> ResignedStaffIds = new List<string>();
        public List<string> LeaveRequestedStaffIds = new List<string>();
        public List<string> TraitRevealedStaffIds = new List<string>();
    }

    public interface IStaffNightCalculator
    {
        StaffNightResult ApplyNight(GameState state, IContentCatalog catalog, IGameRandom rng);
    }

    public interface IEventSelector
    {
        bool CanTrigger(EventDefinitionData definition, GameState state, IContentCatalog catalog);
        EventDefinitionData SelectDecisionEvent(GameState state, IContentCatalog catalog, IGameRandom rng, IReadOnlyList<string> alreadyShownTonight);
        IReadOnlyList<EventDefinitionData> RollInstantEvents(GameState state, NightSimulationState sim, IContentCatalog catalog, IGameRandom rng);
    }

    [Serializable]
    public class DebtNightResult
    {
        public int PaidAmount = 0;
        public bool ForeclosureTriggered = false;
        public List<string> MissedDebtIds = new List<string>();
        public List<string> NewlyDefaultedDebtIds = new List<string>();
        public List<string> SeizedPlacementIds = new List<string>();
    }

    public interface IDebtCalculator
    {
        int CalculateInstallment(int principal, DebtSource source, BalanceConfigData balance);
        int CalculateMaxBankLoan(GameState state, IContentCatalog catalog);
        int CalculateCreditLimit(GameState state, IContentCatalog catalog);
        DebtNightResult ApplyNight(GameState state, IContentCatalog catalog, IGameRandom rng);
    }

    [Serializable]
    public class MilestoneCompletionInfo
    {
        public string MilestoneId = "";
        public int RewardCash = 0;
        public string RewardTitleId = "";
        public string RewardFeatureId = "";
    }

    public interface IMilestoneEvaluator
    {
        IReadOnlyList<MilestoneCompletionInfo> Evaluate(GameState state, IContentCatalog catalog);
    }

    public interface IRelocationCalculator
    {
        bool CanRelocate(GameState state, VenueDefinitionData target, out string reasonCode);
        int CalculateSaleValue(VenueInstanceState oldVenue, VenueDefinitionData oldDefinition, BalanceConfigData balance);
        int CalculateTransportCost(GameState state, BalanceConfigData balance);
    }

    public interface IRivalSimulator
    {
        void SimulateNight(GameState state, IContentCatalog catalog, IGameRandom rng);
        WeeklyRankSnapshotState TakeWeeklySnapshot(GameState state, int nightNumber);
    }

    public interface IPrestigeCalculator
    {
        int CalculatePrestige(GameState state, IContentCatalog catalog);
    }
}
