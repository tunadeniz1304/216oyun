using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    // ---------------------------------------------------------------------------
    // WP6 genisletilmis olay veri modeli (saf C#).
    //
    // Contracts/EventDefinitionData JSON semasinin yalnizca alt kumesini tasir
    // (bkz. EventsDefinitionMapper). content/events/*.json'daki kosullarin ve
    // efektlerin tamami burada kayipsiz tutulur; motor bu modellerle calisir,
    // SO -> DTO donusumu adapter'dir (PR'da sozlesme genisletme onerisi var).
    // [Serializable] + public alan: Unity JsonUtility / Inspector uyumu.
    // Dictionary yerine liste (Attributes) kullanilir, §1.4.
    // ---------------------------------------------------------------------------

    [Serializable]
    public class EventAttributeRequirementData
    {
        public string AttributeKey = "";
        public int MinValue = 0;
    }

    [Serializable]
    public class EventAnyOfConditionData
    {
        public List<string> RequiredItems = new List<string>();
        public List<string> RequiredRooms = new List<string>();
        public List<string> RequiredStaffRoles = new List<string>();
        public List<string> RequiredFlags = new List<string>();
        public List<EventAttributeRequirementData> RequiredAttributes = new List<EventAttributeRequirementData>();
    }

    [Serializable]
    public class EventConditionData
    {
        public bool HasMinTier = false;
        public int MinTier = 0;
        public bool HasMaxTier = false;
        public int MaxTier = 0;
        public bool HasNightMin = false;
        public int NightMin = 0;
        public bool HasNightMax = false;
        public int NightMax = 0;

        public bool HasCashMin = false;
        public float CashMin = 0f;
        public bool HasCashMax = false;
        public float CashMax = 0f;
        public bool HasReputationMin = false;
        public float ReputationMin = 0f;
        public bool HasReputationMax = false;
        public float ReputationMax = 0f;
        public bool HasHeatMin = false;
        public float HeatMin = 0f;
        public bool HasHeatMax = false;
        public float HeatMax = 0f;
        public bool HasTrustMin = false;
        public float TrustMin = 0f;
        public bool HasTrustMax = false;
        public float TrustMax = 0f;
        public bool HasSatisfactionMin = false;
        public float SatisfactionMin = 0f;
        public bool HasSatisfactionMax = false;
        public float SatisfactionMax = 0f;
        public bool HasCommissionerRelationMin = false;
        public float CommissionerRelationMin = 0f;
        public bool HasCommissionerRelationMax = false;
        public float CommissionerRelationMax = 0f;
        public bool HasCreditScoreMin = false;
        public int CreditScoreMin = 0;
        public bool HasCreditScoreMax = false;
        public int CreditScoreMax = 0;

        public bool HasDebtCondition = false;
        public bool HasDebt = false;

        public List<string> RequiredItems = new List<string>();
        public List<string> RequiredRooms = new List<string>();
        // Semantik: listedeki rollerden EN AZ BIRI (bkz. EventsConditionEvaluator).
        public List<string> RequiredStaffRoles = new List<string>();
        public List<string> RequiredItemTypes = new List<string>();
        public List<string> RequiredFlags = new List<string>();
        public List<string> ForbiddenFlags = new List<string>();
        public List<EventAttributeRequirementData> RequiredAttributes = new List<EventAttributeRequirementData>();

        // Anlik olaylara ozel (content/events/README).
        public List<string> RequiredStaffRolesAbsent = new List<string>();
        public EventAnyOfConditionData RequiredAnyOf = new EventAnyOfConditionData();
        public bool HasItemDurabilityMax = false;
        public int ItemDurabilityMax = 0;
        public bool RequiresCapacityFull = false;
        public bool HasStormyNightChanceMultiplier = false;
        public float StormyNightChanceMultiplier = 1f;
        public bool RequiresRiggedItemInPlay = false;
        public bool RequiresHighAlcoholSales = false;
    }

    [Serializable]
    public class EventStaffEffectData
    {
        public string RoleKey = "";
        public string Employment = "";
        public bool HasMoraleDelta = false;
        public int MoraleDelta = 0;
        public bool HasLoyaltyDelta = false;
        public int LoyaltyDelta = 0;
        public bool HasSkillDelta = false;
        public int SkillDelta = 0;
        public bool HasSalaryDeltaPerNight = false;
        public int SalaryDeltaPerNight = 0;
        public bool HasFatigueDelta = false;
        public int FatigueDelta = 0;
        public string HiddenTraitKey = "";
    }

    [Serializable]
    public class EventCustomerEffectData
    {
        public string CustomerRef = "";
        public string ArchetypeKey = "";
        public bool HasBanned = false;
        public bool Banned = false;
        public bool HasBecomesRegular = false;
        public bool BecomesRegular = false;
        public bool HasVipStatus = false;
        public bool VipStatus = false;
        public bool HasDebtIouAmount = false;
        public int DebtIouAmount = 0;
    }

    [Serializable]
    public class EventItemEffectData
    {
        public string ItemKey = "";
        public string ItemTypeKey = "";
        public bool HasCount = false;
        public int Count = 0;
        public string QualityKey = "";
        public bool HasDurabilityDelta = false;
        public int DurabilityDelta = 0;
        public bool HasBroken = false;
        public bool Broken = false;
        public bool HasCalibrated = false;
        public bool Calibrated = false;
        public bool HasSkewed = false;
        public bool Skewed = false;
        public bool HasStolenOrigin = false;
        public bool StolenOrigin = false;
        public bool HasAcquired = false;
        public bool Acquired = false;
    }

    [Serializable]
    public class EventVenueEffectData
    {
        public string RoomKey = "";
        public string VenueKey = "";
        public bool HasAttractionDelta = false;
        public int AttractionDelta = 0;
        public bool HasComfortDelta = false;
        public int ComfortDelta = 0;
        public bool HasSecurityDelta = false;
        public int SecurityDelta = 0;
        public bool HasCleanlinessDelta = false;
        public int CleanlinessDelta = 0;
        public bool HasRentDeltaPerNight = false;
        public int RentDeltaPerNight = 0;
        public bool HasRoomClosedTonight = false;
        public bool RoomClosedTonight = false;
        public bool HasOwned = false;
        public bool Owned = false;
    }

    [Serializable]
    public class EventDebtEffectData
    {
        public string LenderKey = "";
        public int Amount = 0;
        public float InterestRatePercent = 0f;
        public int DurationNights = 0;
    }

    [Serializable]
    public class EventAttributeEffectData
    {
        public bool HasCharismaDelta = false;
        public int CharismaDelta = 0;
        public bool HasStreetSmartsDelta = false;
        public int StreetSmartsDelta = 0;
        public bool HasComposureDelta = false;
        public int ComposureDelta = 0;
        public bool HasCheatSkillDelta = false;
        public int CheatSkillDelta = 0;
    }

    [Serializable]
    public class EventRivalEffectData
    {
        public string RivalKey = "";
        public bool HasReputationDelta = false;
        public float ReputationDelta = 0f;
        public bool HasAttractionDelta = false;
        public float AttractionDelta = 0f;
        public bool HasRelationDelta = false;
        public int RelationDelta = 0;
    }

    [Serializable]
    public class EventEffectBundleData
    {
        public bool HasCash = false;
        public float Cash = 0f;
        public bool HasCashPercent = false;
        public float CashPercent = 0f;
        public bool HasReputation = false;
        public float Reputation = 0f;
        public bool HasHeat = false;
        public float Heat = 0f;
        public bool HasSatisfaction = false;
        public float Satisfaction = 0f;
        public bool HasTrust = false;
        public float Trust = 0f;
        public bool HasCommissionerRelation = false;
        public float CommissionerRelation = 0f;
        public bool HasCreditScore = false;
        public int CreditScore = 0;
        public bool HasPrestige = false;
        public int Prestige = 0;

        public List<string> FlagsSet = new List<string>();
        public List<string> FlagsCleared = new List<string>();
        public List<EventStaffEffectData> StaffEffects = new List<EventStaffEffectData>();
        public List<EventCustomerEffectData> CustomerEffects = new List<EventCustomerEffectData>();
        public List<EventItemEffectData> ItemEffects = new List<EventItemEffectData>();
        public List<EventVenueEffectData> VenueEffects = new List<EventVenueEffectData>();
        public EventDebtEffectData DebtEffects = null;
        public EventAttributeEffectData AttributeEffects = null;
        public List<EventRivalEffectData> RivalEffects = new List<EventRivalEffectData>();

        // Anlik olay cozunumu sarmalayicilari (resolutionEffects alt anahtarlari).
        public string NoteEn = "";
        public bool HasRepairCostPercentOfItemPrice = false;
        public float RepairCostPercentOfItemPrice = 0f;
        public string JackpotPayoutAmountKey = "";
    }

    [Serializable]
    public class ExtendedEventChoiceData
    {
        public string Id = "";
        public string LabelEn = "";
        public string OutcomeTextEn = "";
        public EventEffectBundleData Effects = new EventEffectBundleData();
        public EventConditionData Requirements = null;
        public bool HasSuccessChance = false;
        public float SuccessChance = 1f;
    }

    [Serializable]
    public class ExtendedEventDefinitionData
    {
        public string Id = "";
        public string Category = "";
        public string TitleEn = "";
        public string BodyEn = "";
        public string DescriptionEn = "";
        public string SpeakerNameEn = "";
        public string PortraitId = "";
        public string IconId = "";
        public string ActionLabelEn = "";
        public string DesignNote = "";

        public EventKind Kind = EventKind.Decision;
        public EventSpawnTiming Timing = EventSpawnTiming.BetweenNights;
        public IncidentKind Incident = IncidentKind.None;
        public int Wave = 2;
        public int MinTier = 1;
        public int MaxTier = 3;
        public float Weight = 1f;
        public int CooldownNights = 0;

        public EventConditionData Condition = new EventConditionData();
        public List<ExtendedEventChoiceData> Choices = new List<ExtendedEventChoiceData>();

        // Anlik olay cozunum yolları (karar olaylarinda null).
        public EventEffectBundleData ActionEffects = null;
        public EventEffectBundleData IgnoredEffects = null;
        public EventEffectBundleData AutoEffects = null;

        public bool HasTargetItemCategory = false;
        public ItemCategory TargetItemCategory = ItemCategory.None;
        public GameKind TargetGameKind = GameKind.None;
        public bool HasAutoResolveStaffRole = false;
        public StaffRoleKind AutoResolveStaffRoleKind = StaffRoleKind.Technician;
        public string AutoResolveStaffRoleKey = "";
        public string AutoResolveItemKey = "";
        public string EscalatesToEventId = "";
        public float EscalationSeconds = -1f;
        public bool HasEscalatesAfterNights = false;
        public int EscalatesAfterNights = 0;
        public string EscalationNoteEn = "";
    }

    // GameState'te alani olmayan gece sinyalleri (kapasite dolulugu, firtina,
    // yuksek alkol satisi). NightController/simulator doldurur; varsayilanlar
    // evaluator'da state'ten turetilmeye calisilir, bu alanlar ustune yazar.
    [Serializable]
    public class EventConditionContext
    {
        public bool HasIsCapacityFull = false;
        public bool IsCapacityFull = false;
        public bool HasIsStormyNight = false;
        public bool IsStormyNight = false;
        public bool HasHighAlcoholSalesFlag = false;
        public bool HighAlcoholSales = false;
    }
}
