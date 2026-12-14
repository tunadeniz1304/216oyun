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
