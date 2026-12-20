using System;
using System.Collections.Generic;

namespace HouseEdge.Core.Contracts
{
    /// <summary>
    /// Denge sabitleri. Değerler docs/BALANCE.md Bölüm 16 eşlemesiyle uyumludur;
    /// oran alanları kesir birimiyle yazılır (örn. 0,60), yüzde birimi kullanılmaz.
    /// </summary>
    [Serializable]
    public class BalanceConfigData
    {
        /// <summary>D-29 ek karar 1: oyun sokaksiz, $3.000 sermayeyle sehir haritasindan baslar.</summary>
        public const int DefaultStartingCash = 3000;

        public int StartingCash = DefaultStartingCash;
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
        public float SatisfactionComfortBonusPerPoint = 0.25f;
        public float SatisfactionSecurityBonusPerPoint = 0.2f;
        public float StreetCaughtStakeLossRatio = 0.25f;

        /// <summary>
        /// Pasif mekân verimliliği (kesir; BALANCE passiveVenueEfficiency = 0,60).
        /// BALANCE Bölüm 9 formülü ayrıca PassiveVenueRent/Upkeep/WageFraction
        /// alanlarını ve VenueInstanceState.LastActiveGrossAverage girdisini kullanır.
        /// </summary>
        public float PassiveVenueIncomeRatio = 0.60f;
        public int PassiveHeatPerTier1 = 1;
        public int PassiveHeatPerTier2 = 2;
        public int MaxMachinesWithoutElectrical = 2;

        // --- v2 eklemeleri (BALANCE.md Bölüm 16 + WP paket önerileri) ---

        // Bölüm 16.1: mahalle bütçe çarpanları ve basamak kabuk tabanları.
        public float VenueBudgetMultiplierHarbor = 0.9f;
        public float VenueBudgetMultiplierMarket = 1.0f;
        public float VenueBudgetMultiplierSeaside = 1.15f;
        public int BaseSecurityTier1 = 5;
        public int BaseSecurityTier2 = 15;
        public int BaseSecurityTier3 = 25;
        public int BaseConcealmentTier1 = 5;
        public int BaseConcealmentTier2 = 12;
        public int BaseConcealmentTier3 = 20;
        public float AttractionDemandPerPoint = 0.12f;
        public float AttractionDemandFactorCap = 3.2f;

        // Bölüm 16.2: memnuniyet ve bar (WP2 adapter adları: ComfortBonusCap,
        // DealerSkillSatisfactionBonusPerPoint bu alanlara karşılık gelir).
        public float SatisfactionBase = 80f;
        public float SatisfactionFloor = 5f;
        public float SatisfactionCeiling = 95f;
        public float SatisfactionComfortBonusCap = 10f;
        public float SatisfactionGenerosityBonusPerPercentPoint = 1.5f;
        public float SatisfactionGenerosityBonusCap = 8f;
        public float SatisfactionDealerSkillBonusPerPoint = 1.5f;
        public float ReputationChangeDivisor = 10f;
        public float BarGrossSpendPerCustomer = 18f;
        public float BarNetMarginFraction = 0.60f;
        public float BarServiceSatisfactionBonus = 2f;
        public float WaiterBarMultiplier = 1.25f;

        // Bölüm 16.3: sokak fazı simülasyon sabitleri (WP9 hesap katsayılarıyla birlikte).
        public int StreetVenueReadyCash = 3000;
        public int StreetHandsPerNight = 12;
        public float StreetBetFractionOfBankroll = 0.15f;
        public int StreetBetMin = 10;
        public int StreetBetMax = 400;
        /// <summary>D-28 + BAL18-03: Kara Necmi'nin ufak işleri üst sınırı ($): el başına
        /// $5 (StreetNightStipendCash / NecmiOddJobMinHands), 6 elde bu tutara ulaşır.</summary>
        public int StreetNightStipendCash = 30;
        public float StreetCheatSuccessChance = 0.72f;
        public float StreetCheatCatchChancePerAttempt = 0.04f;
        public float StreetCatchDifficultyRiskPerPoint = 0.015f;
        public float StreetCatchBetRiskMax = 0.20f;
        public float StreetCatchAttentionRiskMax = 0.15f;
        public float StreetCatchSkillReductionMax = 0.12f;
        public float StreetCatchReflexReductionMax = 0.10f;
        public float StreetCatchFailSpike = 0.06f;
        public float StreetCatchMinRisk = 0.01f;
        public float StreetCatchMaxRisk = 0.85f;
        public int StreetBetPerCoolPoint = 50;
        public int StreetMaxHandsPerGamePerNight = 4;
        public float StreetCheatPerfectBaseSeconds = 0.05f;
        public float StreetCheatGoodBaseSeconds = 0.35f;
        public float StreetCheatWindowScalePerSkill = 0.25f;

        // Bölüm 16.4: kalite etkisi, dayanıklılık ve personel katsayıları
        // (WP2: DealerLossPerMissingSkillPoint, PerformerAttractionBonus,
        // DurabilityRiskThreshold bu alanlara karşılık gelir).
        public float QualityEffectMultiplierCheap = 0.7f;
        public float QualityEffectMultiplierStandard = 1.0f;
        public float QualityEffectMultiplierLuxury = 1.3f;
        public int BreakageThresholdDurability = 30;
        public float DealerLossPerSkillPoint = 0.01f;
        public int PerformerAttractionPerNight = 15;
        public float AccountantExpenseDiscountFraction = 0.05f;
        public int FightDamageCash = 50;
        public float CheapDurabilityLossMultiplier = 2.0f;
        public float LuxuryDurabilityLossMultiplier = 0.5f;
        public float BreakChanceAtZeroDurability = 0.5f;
        public float TechnicianBreakChanceMultiplier = 0.4f;
        public float TechnicianRepairCostMultiplier = 0.8f;
        public float FallbackHouseEdge = 0.05f;

        // Bölüm 16.5: ısı, borç, taşınma ve pasif mekân
        // (WP2: PrivacyHeatReductionPerPoint, IncidentHeatSeverityPerIncident alt uç,
        // PassiveHeatTier3 bu alanlara karşılık gelir).
        public int HeatPerIncidentMin = 5;
        public int HeatPerIncidentMax = 15;
        public float ConcealmentHeatReductionPerPoint = 0.02f;
        public int RaidHeatThreshold = 100;
        public float RaidBribeCashFraction = 0.5f;
        public float BankLoanMaxFractionOfVenueValue = 0.50f;
        public int CreditScoreMin = 0;
        public int CreditScoreMax = 100;
        public int CreditScoreOnTimePayment = 2;
        public int CreditScoreOnMissedPayment = -6;
        public int CreditScorePerFacadeUpgrade = 3;
        public float BankLimitCreditScoreBase = 0.5f;
        public int MissedInstallmentsBeforeSeizure = 3;
        public float ItemSaleFraction = 0.50f;
        public float PassiveVenueRentFraction = 1.0f;
        public float PassiveVenueUpkeepFraction = 0.30f;
        public float PassiveVenueWageFraction = 0.40f;
        public int PassiveHeatPerTier3 = 3;
        public int RelocationMoraleDrop = 10;
        public int FatiguePerNight = 12;
        public float BribeGoodRelationThreshold = 50f;
        public int MinCreditScoreForBank = 30;
        public float ParavanLimitBonusPerLevel = 0.10f;
        public int ForeclosureScoreDelta = -15;
    }

    [Serializable]
    public class RuleVariantData
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public float HouseEdge = 0.05f;

        /// <summary>
        /// Brüt ödeme çarpanı override'ı (0 = yok). Blackjack'te toplam bahse göre
        /// brüt çarpandır: 3:2 ödemede 2,5, 6:5 ödemede 2,2.
        /// </summary>
        public float PayoutMultiplierOverride = 0f;

        /// <summary>Blackjack: dağıtıcı yumuşak 17'de vurur mu (false = S17, BALANCE varsayılanı).</summary>
        public bool DealerHitsSoft17 = false;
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

        /// <summary>
        /// Sokak oyunlarında oyun başına hile başarısı (kesir). Varsayılan Hi-Lo
        /// değeridir (0,72); BALANCE Bölüm 3: Craps 0,75, Shell 0,60, HighCard 0,80.
        /// </summary>
        public float StreetCheatSuccessChance = 0.72f;

        /// <summary>
        /// Sokak oyunlarında başarılı hile denemesi başına yakalanma şansı (temel, kesir).
        /// BAL18-04: Hi-Lo 0,04 · Craps 0,03 · Shell 0,065 (yüksek ödeme ölçeği ayrıca
        /// uygulanır) · HighCard 0,025.
        /// </summary>
        public float StreetCatchChancePerAttempt = 0.04f;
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

        /// <summary>Standart kalite dayanıklılık kaybı (puan/gece); BALANCE kalite bazlı 8/4/2 ister, standart 4'tür (Cheap/Luxury çarpanları BalanceConfigData'dadır).</summary>
        public float DurabilityLossPerNight = 4f;

        /// <summary>Müşteri başına bahis hacmi çarpanı (BALANCE Bölüm 4 tablosu eşya başına yazılır).</summary>
        public float HandleFactor = 1.0f;

        /// <summary>Müşteri başına handle tavanı ($); 0 = tavan yok.</summary>
        public int HandleCapPerCustomer = 0;

        /// <summary>Jackpot ödeme tutarı ($); 0 = bu eşyada jackpot yok.</summary>
        public int JackpotAmount = 0;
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

        /// <summary>
        /// Gecelik taban kira ($). Yer tutucu varsayılanı basamak 1 değeridir (20);
        /// BALANCE Bölüm 1 basamak değerleri 20/90/220 mekân asset'lerine yazılır.
        /// </summary>
        public int BaseRentPerNight = 20;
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

        /// <summary>Ev avantajı toleransı (kesir; BALANCE tolerancePercent %8 = 0,08).</summary>
        public float HouseEdgeTolerance = 0.08f;

        /// <summary>
        /// Tolerans aşımında her yüzde puan için memnuniyet düşüşü (puan/puan;
        /// BALANCE Bölüm 2.4 arşetip başına 2,5–6,0, esnaf 3,5). Varsayılan esnaf değeridir.
        /// </summary>
        public float SatisfactionSensitivity = 3.5f;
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
    public class TitleDefinitionData
    {
        public string Id = "";
        public string DisplayNameEn = "";

        /// <summary>Unvan prestij bonusu (WP10 tablosu: 25/75/150/250, unvan asset'lerine yazılır).</summary>
        public int PrestigeValue = 0;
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

        /// <summary>
        /// Nakit etkisinin güncel kasaya oranı (yüzde puan; örn. -50 = kasanın
        /// %50'si kadar azalma, WP6 cashPercent). 0 = uygulanmaz; Amount ile toplanmaz,
        /// paket başlangıcındaki nakde göre hesaplanır.
        /// </summary>
        public float CashPercent = 0f;
    }

    /// <summary>
    /// Karar seçimi. v2 eklemeleri: OutcomeTextEn ve SuccessChance (WP6 olay modeli
    /// alan adlarıyla aynı); zengin koşul/efekt paketleri DTO'da taşınmaz, WP6
    /// extended modeli Simulation katmanında kayıpsız çalışır.
    /// </summary>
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
        public string OutcomeTextEn = "";
        public bool HasSuccessChance = false;
        public float SuccessChance = 1f;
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

        /// <summary>CommissionerRelation ödül tutarı (örn. baskınsız 5 gece taşı +10).</summary>
        public int RewardCommissionerRelation = 0;
        public int RewardAttributePoints = 0;
        public int RewardCheatSkill = 0;
        public string RewardFeatureId = "";
        public string RewardTitleId = "";
    }
}
