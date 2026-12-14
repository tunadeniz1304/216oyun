using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>
    /// Tek BalanceConfig SO asset'i (ARCH §3.7). ToData() kopya döndürür;
    /// gece boyunca SO değişse bile simülasyon tutarlı kalır.
    /// </summary>
    [CreateAssetMenu(fileName = "BalanceConfig", menuName = "House Edge/Balance Config")]
    public class BalanceConfig : ScriptableObject
    {
        public BalanceConfigData Data = new BalanceConfigData();

        public BalanceConfigData ToData()
        {
            return Clone(Data);
        }

        public static BalanceConfigData Clone(BalanceConfigData s)
        {
            if (s == null)
            {
                return new BalanceConfigData();
            }
            BalanceConfigData d = new BalanceConfigData();
            d.StartingCash = s.StartingCash;
            d.StartingReputation = s.StartingReputation;
            d.StartingHeat = s.StartingHeat;
            d.StartingCustomerTrust = s.StartingCustomerTrust;
            d.StartingCommissionerRelation = s.StartingCommissionerRelation;
            d.StartingCreditScore = s.StartingCreditScore;
            d.StartingCheatSkill = s.StartingCheatSkill;
            d.AttributePointsAtStart = s.AttributePointsAtStart;
            d.TotalNights = s.TotalNights;
            d.NightSliceCount = s.NightSliceCount;
            d.NightSliceSeconds = s.NightSliceSeconds;
            d.BaseCustomersTier1 = s.BaseCustomersTier1;
            d.BaseCustomersTier2 = s.BaseCustomersTier2;
            d.BaseCustomersTier3 = s.BaseCustomersTier3;
            d.CityMapUnlockCash = s.CityMapUnlockCash;
            d.BaseHeatTier1 = s.BaseHeatTier1;
            d.BaseHeatTier2 = s.BaseHeatTier2;
            d.BaseHeatTier3 = s.BaseHeatTier3;
            d.HeatMultiplierHarbor = s.HeatMultiplierHarbor;
            d.HeatMultiplierMarket = s.HeatMultiplierMarket;
            d.HeatMultiplierSeaside = s.HeatMultiplierSeaside;
            d.HeatPerRiggedTable = s.HeatPerRiggedTable;
            d.HeatPerThousandProfit = s.HeatPerThousandProfit;
            d.HeatReductionCalmNight = s.HeatReductionCalmNight;
            d.BribeCashPerHeatReductionPoint = s.BribeCashPerHeatReductionPoint;
            d.BribeHeatReductionPerStep = s.BribeHeatReductionPerStep;
            d.BribeHeatReductionGoodRelation = s.BribeHeatReductionGoodRelation;
            d.ConcealmentMaxHeatReductionRatio = s.ConcealmentMaxHeatReductionRatio;
            d.RelocationHeatRatio = s.RelocationHeatRatio;
            d.RelocationSaleRatioEarly = s.RelocationSaleRatioEarly;
            d.RelocationSaleRatioLate = s.RelocationSaleRatioLate;
            d.ItemTransportCostRatio = s.ItemTransportCostRatio;
            d.QualityPriceMultiplierCheap = s.QualityPriceMultiplierCheap;
            d.QualityPriceMultiplierStandard = s.QualityPriceMultiplierStandard;
            d.QualityPriceMultiplierLuxury = s.QualityPriceMultiplierLuxury;
            d.RepairCostRatio = s.RepairCostRatio;
            d.RigHouseEdgeBonus = s.RigHouseEdgeBonus;
            d.RigCatchChanceLow = s.RigCatchChanceLow;
            d.RigCatchChanceMedium = s.RigCatchChanceMedium;
            d.RigCatchChanceHigh = s.RigCatchChanceHigh;
            d.BankTotalInterestRate = s.BankTotalInterestRate;
            d.BankTermNights = s.BankTermNights;
            d.LoanSharkTotalInterestRate = s.LoanSharkTotalInterestRate;
            d.LoanSharkTermNights = s.LoanSharkTermNights;
            d.CandidateCountDefault = s.CandidateCountDefault;
            d.CandidateCountMax = s.CandidateCountMax;
            d.LowMoraleThreshold = s.LowMoraleThreshold;
            d.HighFatigueThreshold = s.HighFatigueThreshold;
            d.StaffLeaveIntervalMinNights = s.StaffLeaveIntervalMinNights;
            d.StaffLeaveIntervalMaxNights = s.StaffLeaveIntervalMaxNights;
            d.WeeklyRankIntervalNights = s.WeeklyRankIntervalNights;
            d.SatisfactionDropPerToleranceExcess = s.SatisfactionDropPerToleranceExcess;
            d.SatisfactionComfortBonusPerPoint = s.SatisfactionComfortBonusPerPoint;
            d.SatisfactionSecurityBonusPerPoint = s.SatisfactionSecurityBonusPerPoint;
            d.StreetCaughtStakeLossRatio = s.StreetCaughtStakeLossRatio;
            d.PassiveVenueIncomeRatio = s.PassiveVenueIncomeRatio;
            d.PassiveHeatPerTier1 = s.PassiveHeatPerTier1;
            d.PassiveHeatPerTier2 = s.PassiveHeatPerTier2;
            d.MaxMachinesWithoutElectrical = s.MaxMachinesWithoutElectrical;
            d.VenueBudgetMultiplierHarbor = s.VenueBudgetMultiplierHarbor;
            d.VenueBudgetMultiplierMarket = s.VenueBudgetMultiplierMarket;
            d.VenueBudgetMultiplierSeaside = s.VenueBudgetMultiplierSeaside;
            d.BaseSecurityTier1 = s.BaseSecurityTier1;
            d.BaseSecurityTier2 = s.BaseSecurityTier2;
            d.BaseSecurityTier3 = s.BaseSecurityTier3;
            d.BaseConcealmentTier1 = s.BaseConcealmentTier1;
            d.BaseConcealmentTier2 = s.BaseConcealmentTier2;
            d.BaseConcealmentTier3 = s.BaseConcealmentTier3;
            d.AttractionDemandPerPoint = s.AttractionDemandPerPoint;
            d.AttractionDemandFactorCap = s.AttractionDemandFactorCap;
            d.SatisfactionBase = s.SatisfactionBase;
            d.SatisfactionFloor = s.SatisfactionFloor;
            d.SatisfactionCeiling = s.SatisfactionCeiling;
            d.SatisfactionComfortBonusCap = s.SatisfactionComfortBonusCap;
            d.SatisfactionGenerosityBonusPerPercentPoint = s.SatisfactionGenerosityBonusPerPercentPoint;
            d.SatisfactionGenerosityBonusCap = s.SatisfactionGenerosityBonusCap;
            d.SatisfactionDealerSkillBonusPerPoint = s.SatisfactionDealerSkillBonusPerPoint;
            d.ReputationChangeDivisor = s.ReputationChangeDivisor;
            d.BarGrossSpendPerCustomer = s.BarGrossSpendPerCustomer;
            d.BarNetMarginFraction = s.BarNetMarginFraction;
            d.BarServiceSatisfactionBonus = s.BarServiceSatisfactionBonus;
            d.WaiterBarMultiplier = s.WaiterBarMultiplier;
            d.StreetVenueReadyCash = s.StreetVenueReadyCash;
            d.StreetHandsPerNight = s.StreetHandsPerNight;
            d.StreetBetFractionOfBankroll = s.StreetBetFractionOfBankroll;
            d.StreetBetMin = s.StreetBetMin;
            d.StreetBetMax = s.StreetBetMax;
            d.StreetNightStipendCash = s.StreetNightStipendCash;
            d.StreetCheatSuccessChance = s.StreetCheatSuccessChance;
            d.StreetCheatCatchChancePerAttempt = s.StreetCheatCatchChancePerAttempt;
            d.StreetCatchDifficultyRiskPerPoint = s.StreetCatchDifficultyRiskPerPoint;
            d.StreetCatchBetRiskMax = s.StreetCatchBetRiskMax;
            d.StreetCatchAttentionRiskMax = s.StreetCatchAttentionRiskMax;
            d.StreetCatchSkillReductionMax = s.StreetCatchSkillReductionMax;
            d.StreetCatchReflexReductionMax = s.StreetCatchReflexReductionMax;
            d.StreetCatchFailSpike = s.StreetCatchFailSpike;
            d.StreetCatchMinRisk = s.StreetCatchMinRisk;
            d.StreetCatchMaxRisk = s.StreetCatchMaxRisk;
            d.StreetBetPerCoolPoint = s.StreetBetPerCoolPoint;
            d.StreetMaxHandsPerGamePerNight = s.StreetMaxHandsPerGamePerNight;
            d.StreetCheatPerfectBaseSeconds = s.StreetCheatPerfectBaseSeconds;
            d.StreetCheatGoodBaseSeconds = s.StreetCheatGoodBaseSeconds;
            d.StreetCheatWindowScalePerSkill = s.StreetCheatWindowScalePerSkill;
            d.QualityEffectMultiplierCheap = s.QualityEffectMultiplierCheap;
            d.QualityEffectMultiplierStandard = s.QualityEffectMultiplierStandard;
            d.QualityEffectMultiplierLuxury = s.QualityEffectMultiplierLuxury;
            d.BreakageThresholdDurability = s.BreakageThresholdDurability;
            d.DealerLossPerSkillPoint = s.DealerLossPerSkillPoint;
            d.PerformerAttractionPerNight = s.PerformerAttractionPerNight;
            d.AccountantExpenseDiscountFraction = s.AccountantExpenseDiscountFraction;
            d.FightDamageCash = s.FightDamageCash;
            d.CheapDurabilityLossMultiplier = s.CheapDurabilityLossMultiplier;
            d.LuxuryDurabilityLossMultiplier = s.LuxuryDurabilityLossMultiplier;
            d.BreakChanceAtZeroDurability = s.BreakChanceAtZeroDurability;
            d.TechnicianBreakChanceMultiplier = s.TechnicianBreakChanceMultiplier;
            d.TechnicianRepairCostMultiplier = s.TechnicianRepairCostMultiplier;
            d.FallbackHouseEdge = s.FallbackHouseEdge;
            d.HeatPerIncidentMin = s.HeatPerIncidentMin;
            d.HeatPerIncidentMax = s.HeatPerIncidentMax;
            d.ConcealmentHeatReductionPerPoint = s.ConcealmentHeatReductionPerPoint;
            d.RaidHeatThreshold = s.RaidHeatThreshold;
            d.RaidBribeCashFraction = s.RaidBribeCashFraction;
            d.BankLoanMaxFractionOfVenueValue = s.BankLoanMaxFractionOfVenueValue;
            d.CreditScoreMin = s.CreditScoreMin;
            d.CreditScoreMax = s.CreditScoreMax;
            d.CreditScoreOnTimePayment = s.CreditScoreOnTimePayment;
            d.CreditScoreOnMissedPayment = s.CreditScoreOnMissedPayment;
            d.CreditScorePerFacadeUpgrade = s.CreditScorePerFacadeUpgrade;
            d.BankLimitCreditScoreBase = s.BankLimitCreditScoreBase;
            d.MissedInstallmentsBeforeSeizure = s.MissedInstallmentsBeforeSeizure;
            d.ItemSaleFraction = s.ItemSaleFraction;
            d.PassiveVenueRentFraction = s.PassiveVenueRentFraction;
            d.PassiveVenueUpkeepFraction = s.PassiveVenueUpkeepFraction;
            d.PassiveVenueWageFraction = s.PassiveVenueWageFraction;
            d.PassiveHeatPerTier3 = s.PassiveHeatPerTier3;
            d.RelocationMoraleDrop = s.RelocationMoraleDrop;
            d.FatiguePerNight = s.FatiguePerNight;
            d.BribeGoodRelationThreshold = s.BribeGoodRelationThreshold;
            d.MinCreditScoreForBank = s.MinCreditScoreForBank;
            d.ParavanLimitBonusPerLevel = s.ParavanLimitBonusPerLevel;
            d.ForeclosureScoreDelta = s.ForeclosureScoreDelta;
            return d;
        }

        private void OnValidate()
        {
            if (Data == null)
            {
                Data = new BalanceConfigData();
                return;
            }
            if (Data.NightSliceCount < 1) Data.NightSliceCount = 1;
            if (Data.NightSliceSeconds <= 0f) Data.NightSliceSeconds = 15f;
            if (Data.BaseCustomersTier1 < 0) Data.BaseCustomersTier1 = 0;
            if (Data.BaseCustomersTier2 < 0) Data.BaseCustomersTier2 = 0;
            if (Data.BaseCustomersTier3 < 0) Data.BaseCustomersTier3 = 0;
            if (Data.TotalNights < 1) Data.TotalNights = 60;
        }
    }
}
