using System;
using System.Collections.Generic;

namespace HouseEdge.Core.Contracts
{
    [Serializable]
    public class BalanceConfigData
    {
        public int StartingCash = 100;
        public float StartingReputation = 20f;
        public float StartingHeat = 0f;
        public float StartingCustomerTrust = 50f;
        public float StartingCommissionerRelation = 20f;
        public int StartingCreditScore = 50;
        public int StartingCheatSkill = 1;
        public int AttributePointsAtStart = 2;
        public int TotalNights = 60;
        public int NightSliceCount = 4;
        public float NightSliceSeconds = 15f;
        public int BaseCustomersTier1 = 8;
        public int BaseCustomersTier2 = 14;
        public int BaseCustomersTier3 = 22;
        public int CityMapUnlockCash = 500;
        public float BaseHeatTier1 = 2f;
        public float BaseHeatTier2 = 4f;
        public float BaseHeatTier3 = 6f;
        public float HeatMultiplierHarbor = 1.5f;
        public float HeatMultiplierMarket = 1.0f;
        public float HeatMultiplierSeaside = 0.8f;
        public float HeatPerRiggedTable = 6f;
        public float HeatPerThousandProfit = 1f;
        public float HeatReductionCalmNight = 3f;
        public int BribeCashPerHeatReductionPoint = 40;
        public float BribeHeatReductionPerStep = 5f;
        public float BribeHeatReductionGoodRelation = 7f;
        public float ConcealmentMaxHeatReductionRatio = 0.5f;
        public float RelocationHeatRatio = 0.5f;
        public float RelocationSaleRatioEarly = 0.6f;
        public float RelocationSaleRatioLate = 0.6f;
        public float ItemTransportCostRatio = 0.10f;
        public float QualityPriceMultiplierCheap = 0.6f;
        public float QualityPriceMultiplierStandard = 1.0f;
        public float QualityPriceMultiplierLuxury = 2.0f;
        public float RepairCostRatio = 0.20f;
        public float RigHouseEdgeBonus = 0.10f;
        public float RigCatchChanceLow = 0.05f;
        public float RigCatchChanceMedium = 0.12f;
        public float RigCatchChanceHigh = 0.25f;
        public float BankTotalInterestRate = 0.10f;
        public int BankTermNights = 7;
        public float LoanSharkTotalInterestRate = 0.30f;
        public int LoanSharkTermNights = 5;
        public int CandidateCountDefault = 3;
        public int CandidateCountMax = 4;
        public int LowMoraleThreshold = 30;
        public int HighFatigueThreshold = 80;
        public int StaffLeaveIntervalMinNights = 4;
        public int StaffLeaveIntervalMaxNights = 5;
        public int WeeklyRankIntervalNights = 7;
        public float SatisfactionDropPerToleranceExcess = 6f;
        public float SatisfactionComfortBonusPerPoint = 0.4f;
        public float SatisfactionSecurityBonusPerPoint = 0.2f;
        public float StreetCaughtStakeLossRatio = 0.05f;
        public float PassiveVenueIncomeRatio = 0.5f;
        public int PassiveHeatPerTier1 = 1;
        public int PassiveHeatPerTier2 = 2;
        public int MaxMachinesWithoutElectrical = 2;
    }

    [Serializable]
    public class RuleVariantData
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public float HouseEdge = 0.05f;
        public float PayoutMultiplierOverride = 0f;
    }

    [Serializable]
    public class SlotSymbolData
    {
        public string SymbolId = "";
        public int Weight = 1;
        public float PayoutMultiplier = 0f;
    }

    [Serializable]
    public class WheelSliceData
    {
        public string LabelEn = "";
        public int Weight = 1;
        public float PayoutMultiplier = 1f;
        public string ColorHex = "";
    }

    [Serializable]
    public class GameDefinitionData
    {
        public string Id = "";
        public GameKind Kind = GameKind.None;
        public string DisplayNameEn = "";
        public int MinTier = 0;
        public int Wave = 1;
        public bool IsStreetGame = false;
        public bool RequiresDealer = false;
        public bool CanBeRigged = false;
        public bool CanPlayerPlay = true;
        public float MinRtp = 0.85f;
        public float MaxRtp = 0.97f;
        public float DefaultRtp = 0.92f;
        public List<RuleVariantData> RuleVariants = new List<RuleVariantData>();
        public List<SlotSymbolData> SlotSymbols = new List<SlotSymbolData>();
        public List<WheelSliceData> WheelSlices = new List<WheelSliceData>();
    }

    [Serializable]
    public class ItemDefinitionData
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public ItemCategory Category = ItemCategory.Game;
        public GameKind GameKind = GameKind.None;
        public int PriceStandard = 0;
        public int NightlyUpkeep = 0;
        public int WidthCells = 1;
        public int HeightCells = 1;
        public int Capacity = 0;
        public int Attraction = 0;
        public int Comfort = 0;
        public int Security = 0;
        public int Concealment = 0;
        public bool CanBreak = false;
        public bool IsMachine = false;
        public bool RequiresDealer = false;
        public float DurabilityLossPerNight = 5f;
        public int MinTier = 1;
        public int Wave = 1;
        public ThemeKind Theme = ThemeKind.None;
    }

    [Serializable]
    public class RoomDefinitionData
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public RoomKind Kind = RoomKind.MainHall;
        public int InstallCost = 0;
        public int NightlyRentIncrease = 0;
        public int GridWidth = 6;
        public int GridHeight = 4;
        public int MinTier = 1;
        public int Wave = 1;
        public int AttractionBonus = 0;
        public int ComfortBonus = 0;
        public int SecurityBonus = 0;
        public int ConcealmentBonus = 0;
        public int CapacityBonus = 0;
    }

    [Serializable]
    public class RenovationDefinitionData
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public RenovationKind Kind = RenovationKind.WallRepair;
        public int Cost = 0;
        public int MinTier = 1;
        public int Wave = 1;
        public bool IsPerTrashPile = false;
        public bool IsRepeatablePerRoom = false;
        public int ComfortBonus = 0;
        public int AttractionBonus = 0;
        public int ConcealmentBonus = 0;
        public string UnlocksFeatureId = "";
    }

    [Serializable]
    public class VenueDefinitionData
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public string ParavanNameEn = "";
        public VenueTier Tier = VenueTier.Tier1;
        public Neighborhood Neighborhood = Neighborhood.Harbor;
        public int PurchasePrice = 1500;
        public int BaseRentPerNight = 60;
        public int MaxRooms = 3;
        public List<RoomKind> InitialRoomKinds = new List<RoomKind>();
        public List<string> AllowedRoomDefinitionIds = new List<string>();
        public int InitialTrashPileCount = 0;
        public int Wave = 1;
    }

    [Serializable]
    public class CustomerArchetypeData
    {
        public string Id = "";
        public CustomerArchetypeKind Kind = CustomerArchetypeKind.LocalRegular;
        public string DisplayNameEn = "";
        public int BudgetMin = 50;
        public int BudgetMax = 150;
        public float RiskAppetite = 1.0f;
        public float HouseEdgeTolerance = 0.08f;
        public float SatisfactionSensitivity = 1.0f;
        public int Weight = 10;
        public int MinTier = 1;
        public string SpecialBehaviorCode = "";
    }

    [Serializable]
    public class StaffRoleData
    {
        public string Id = "";
        public StaffRoleKind Kind = StaffRoleKind.Dealer;
        public string DisplayNameEn = "";
        public int WageMin = 30;
        public int WageMax = 80;
        public bool HasRequiredRoom = false;
        public RoomKind RequiredRoomKind = RoomKind.None;
        public int MinTier = 1;
        public int Wave = 1;
        public bool IsAvailableAtStart = true;
    }

    [Serializable]
    public class ThemeDefinitionData
    {
        public string Id = "";
        public ThemeKind Kind = ThemeKind.None;
        public string DisplayNameEn = "";
        public int RequiredDecorCount = 5;
        public int AttractionBonus = 5;
        public CustomerArchetypeKind BonusArchetype = CustomerArchetypeKind.LocalRegular;
        public int MinTier = 1;
        public int Wave = 2;
    }

    [Serializable]
    public class PerkDefinitionData
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public string DescriptionEn = "";
        public string Code = "";
        public int Wave = 3;
    }

    [Serializable]
    public class OutfitDefinitionData
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public OutfitSlot Slot = OutfitSlot.Top;
        public CharacterGender Gender = CharacterGender.Any;
        public int Price = 0;
        public int PrestigeValue = 0;
        public string RequiredTitleId = "";
        public int Wave = 1;
        public bool IsStarter = false;
    }

    [Serializable]
    public class ResourceEffectData
    {
        public ResourceKind Resource = ResourceKind.Cash;
        public float Amount = 0f;
    }

    [Serializable]
    public class EventChoiceData
    {
        public string Id = "";
        public string LabelEn = "";
        public List<ResourceEffectData> Effects = new List<ResourceEffectData>();
        public string SetFlagKey = "";
        public bool SetFlagValue = false;
        public string RequirementFlagKey = "";
        public bool RequirementFlagValue = false;
        public bool HasRequirement = false;
        public string RequiredStaffRoleId = "";
        public string RequiredRoomId = "";
    }

    [Serializable]
    public class EventDefinitionData
    {
        public string Id = "";
        public string TitleEn = "";
        public string BodyEn = "";
        public string SpeakerNameEn = "";
        public string PortraitId = "";
        public string IconId = "";
        public EventKind Kind = EventKind.Decision;
        public EventSpawnTiming Timing = EventSpawnTiming.BetweenNights;
        public IncidentKind Incident = IncidentKind.None;
        public int Wave = 2;
        public int MinTier = 1;
        public int MaxTier = 3;
        public float Weight = 1f;
        public int CooldownNights = 0;
        public bool HasTargetItemCategory = false;
        public ItemCategory TargetItemCategory = ItemCategory.None;
        public GameKind TargetGameKind = GameKind.None;
        public bool HasAutoResolveStaffRole = false;
        public StaffRoleKind AutoResolveStaffRoleKind = StaffRoleKind.Technician;
        public string EscalatesToEventId = "";
        public float EscalationSeconds = -1f;
        public List<EventChoiceData> Choices = new List<EventChoiceData>();
        public string RequiredFlagKey = "";
        public bool RequiredFlagValue = false;
        public bool HasRequiredFlag = false;
    }

    [Serializable]
    public class MilestoneDefinitionData
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public string DescriptionEn = "";
        public MilestoneMetric Metric = MilestoneMetric.CashOnHand;
        public float Threshold = 500f;
        public bool LowerIsBetter = false;
        public int RequiredTier = 0;
        public int Wave = 1;
        public bool IsSequential = true;
        public MilestoneRewardKind RewardKind = MilestoneRewardKind.None;
        public int RewardCash = 0;
        public int RewardAttributePoints = 0;
        public int RewardCheatSkill = 0;
        public string RewardFeatureId = "";
        public string RewardTitleId = "";
    }
}
