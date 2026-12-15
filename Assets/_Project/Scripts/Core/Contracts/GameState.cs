using System;
using System.Collections.Generic;

namespace HouseEdge.Core.Contracts
{
    [Serializable]
    public class AttributesState
    {
        public int Charisma = 1;
        public int StreetSmarts = 1;
        public int Cool = 1;
        public int UnspentPoints = 2;
    }

    [Serializable]
    public class PlayerState
    {
        public string DisplayName = "";
        public string Nickname = "";
        // FIX-19: secilen koken Id'si. Eski kayitlarda alan yoktur; yuklemede
        // GameStateValidator.Normalize varsayilan karta (Dock Rat) duser.
        public string OriginId = "";
        public CharacterGender Gender = CharacterGender.Male;
        public string HairId = "";
        public string FaceId = "";
        public string SkinToneId = "";
        public List<string> EquippedOutfitIds = new List<string>();
        public List<string> OwnedOutfitIds = new List<string>();
        public List<string> TitleIds = new List<string>();
        public List<string> PerkIds = new List<string>();
        public AttributesState Attributes = new AttributesState();
        public int CheatSkill = 1;
    }

    [Serializable]
    public class ResourceState
    {
        public int Cash = 200;
        public float Reputation = 20f;
        public float Heat = 0f;
        public float CustomerTrust = 50f;
        public float LastNightSatisfaction = 50f;
        public float TonightSatisfaction = 50f;
    }

    [Serializable]
    public class SecondaryState
    {
        public float CommissionerRelation = 20f;
        public int CreditScore = 50;
        public int CreditLimit = 0;
        public int Prestige = 0;
    }

    [Serializable]
    public class CareerStatsState
    {
        public int TotalProfitLifetime = 0;
        public int BestSingleNightProfit = 0;
        public int ConsecutiveRaidFreeNights = 0;
        public int TotalCustomersServed = 0;
        public int TotalWagesPaid = 0;
        public int BiggestMiniGameWin = 0;
        public int SuccessfulStreetCheats = 0;
        public int StreetTimesCaught = 0;
        public int StaffHiredTotal = 0;
        public int TotalRenovationsDone = 0;
        public int WhalesServedTotal = 0;
        public int RiggedTablesCaughtTotal = 0;
        public int NightsPlayed = 0;
    }

    [Serializable]
    public class StreetState
    {
        public bool IsCityMapUnlocked = false;
        public List<string> ClosedGameIds = new List<string>();
        public int ClosedUntilNight = 0;
        public int CashEarnedTonight = 0;
        public int HandsPlayedTonight = 0;
    }

    [Serializable]
    public class FlagState
    {
        public string Key = "";
        public bool BoolValue = false;
        public int IntValue = 0;
    }

    [Serializable]
    public class GameState
    {
        public int SchemaVersion = 2;
        public string SaveId = "";
        public int MasterSeed = 0;
        public int NightNumber = 1;
        public int TotalNights = 60;
        public bool IsEndless = false;
        public NightPhase CurrentPhase = NightPhase.Plan;
        public NightMode CurrentMode = NightMode.Street;

        /// <summary>Güncel oyun dalgası (1 = Dalga 1); içerik kilitleri buradan okunur.</summary>
        public int CurrentWave = 1;
        public Neighborhood CurrentNeighborhood = Neighborhood.Harbor;
        public string ActiveVenueInstanceId = "";
        public PlayerState Player = new PlayerState();
        public ResourceState Resources = new ResourceState();
        public SecondaryState Secondary = new SecondaryState();
        public CareerStatsState Career = new CareerStatsState();
        public StreetState Street = new StreetState();
        public List<VenueInstanceState> Venues = new List<VenueInstanceState>();
        public List<StaffMemberState> Staff = new List<StaffMemberState>();
        public List<StaffCandidateState> PendingCandidates = new List<StaffCandidateState>();
        public List<DebtState> Debts = new List<DebtState>();
        public List<MilestoneProgressState> Milestones = new List<MilestoneProgressState>();
        public List<FlagState> Flags = new List<FlagState>();
        public List<string> UnlockedFeatureIds = new List<string>();
        public List<RivalState> Rivals = new List<RivalState>();
        public List<WeeklyRankSnapshotState> RankHistory = new List<WeeklyRankSnapshotState>();
        public WeeklyRankSnapshotState LatestRankSnapshot = new WeeklyRankSnapshotState();

        /// <summary>Son haftalık snapshot'tan beri oyuncunun mekân brüt geliri (oyun + içki, $); NightSimulator biriktirir, RivalSimulator snapshot'ta okuyup sıfırlar (D-14).</summary>
        public int WeeklyPlayerIncome = 0;
        public List<EventInstanceState> ActiveInstantEvents = new List<EventInstanceState>();
        public string PendingDecisionEventId = "";
        public string PendingDecisionEventInstanceId = "";
        public NightPlanState TonightPlan = new NightPlanState();
        public bool IsGameOver = false;
        public GameEndReason EndReason = GameEndReason.None;
        public bool CareerSummaryShown = false;
    }
}
