using System;
using System.Collections.Generic;

namespace HouseEdge.Core.Contracts
{
    [Serializable]
    public class DebtState
    {
        public string DebtId = "";
        public DebtSource Source = DebtSource.Bank;
        public DebtStatus Status = DebtStatus.Active;
        public int Principal = 0;

        /// <summary>Kalan anapara bakiyesi ($); faiz taksitlere eşit dağıtılır, hacizde el konan değer bu bakiyeden düşülür.</summary>
        public int RemainingPrincipal = 0;
        public float TotalInterestRate = 0.10f;
        public int TermNights = 7;
        public int StartNight = 0;
        public int InstallmentAmount = 0;
        public int InstallmentsPaid = 0;
        public int ConsecutiveMissed = 0;
        public int NextDueNight = 0;
        public string CollateralVenueInstanceId = "";
    }

    [Serializable]
    public class MilestoneProgressState
    {
        public string MilestoneId = "";
        public float CurrentValue = 0f;
        public bool IsCompleted = false;
        public int CompletedNight = -1;
    }

    [Serializable]
    public class RivalState
    {
        public string RivalId = "";
        public string DisplayName = "";
        public Neighborhood Neighborhood = Neighborhood.Harbor;
        public VenueTier Tier = VenueTier.Tier1;
        public float Attraction = 10f;
        public float Reputation = 30f;
        public int VenueValue = 1500;
        public int Cash = 0;
        public int CustomersLastNight = 0;
        public int Heat = 0;
        public int Rank = 0;
    }

    [Serializable]
    public class RankEntryState
    {
        public string Name = "";
        public int Value = 0;
        public int Rank = 0;
        public bool IsPlayer = false;
    }

    [Serializable]
    public class WeeklyRankSnapshotState
    {
        public int NightNumber = 0;
        public List<RankEntryState> Entries = new List<RankEntryState>();
    }

    [Serializable]
    public class EventInstanceState
    {
        public string InstanceId = "";
        public string EventDefinitionId = "";
        public EventKind Kind = EventKind.Instant;
        public IncidentKind Incident = IncidentKind.None;
        public int SpawnedNight = 0;
        public int SpawnedSliceIndex = 0;
        public float SecondsToEscalate = -1f;
        public string EscalatesToEventId = "";
        public string TargetPlacementId = "";
        public string TargetStaffId = "";
        public string TargetRoomInstanceId = "";
        public bool IsResolved = false;
        public string AutoHandledBy = "";
    }
}
