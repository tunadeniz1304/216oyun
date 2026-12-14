using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Pasif (müdürlü) mekânların basitleştirilmiş gece hesabı (D-12, BALANCE Bölüm 9):
    /// Net = brüt * verimlilik - kira * %100 - işletme * %30 - iskelet maaş * %40, ısı basamak başına.
    /// Verimlilik BalanceConfigData.PassiveVenueIncomeRatio'dır (BALANCE 0,60).
    /// Brüt için sözleşmede son-7-gece geçmişi alanı olmadığından snapshot beklenen brütü
    /// vekil değerdir (bilinen sınırlama). İskelet maaş payının tabanı, pasif mekâna atanmış
    /// müdür dışındaki çalışanların maaşlarıdır; müdür maaşı WP5 merkezi hesabıyla ana
    /// giderde ayrıca düşülür (BALANCE Bölüm 9 notu), burada ikinci kez sayılmaz.
    /// Beklenen değer kullanılır; RNG tüketilmez, sonuç deterministiktir.
    /// </summary>
    public class PassiveVenueSimulator : IPassiveVenueSimulator
    {
        private readonly IEconomyCalculator _economy;

        public PassiveVenueSimulator() : this(new EconomyCalculator())
        {
        }

        public PassiveVenueSimulator(IEconomyCalculator economy)
        {
            _economy = economy ?? new EconomyCalculator();
        }

        public PassiveVenueResult SimulatePassiveNight(GameState state, VenueInstanceState venue, IContentCatalog catalog, IGameRandom rng)
        {
            PassiveVenueResult result = new PassiveVenueResult();
            if (venue == null)
            {
                return result;
            }
            result.VenueInstanceId = venue.InstanceId ?? "";

            BalanceConfigData balance = catalog != null && catalog.Balance != null
                ? catalog.Balance : new BalanceConfigData();
            VenueNightSnapshot snap = VenueSnapshotCalculator.Calculate(state, venue, catalog);

            int gross = 0;
            if (snap.TotalCapacity > 0 && snap.ActiveGamePlacements.Count > 0)
            {
                int customers = _economy.CalculateCustomerCount(
                    snap.Tier, state != null && state.Resources != null ? state.Resources.Reputation : 0f,
                    snap.Attraction, snap.TotalCapacity, balance);
                float avgRawBet = ExpectedBetPerCustomer(catalog, snap.Tier, snap.HasVipRoom);
                float budgetMultiplier = EconomyBalanceDefaults.NeighborhoodBudgetMultiplier(snap.Neighborhood);
                float weightedReturn = 0f;
                int capSum = 0;
                for (int i = 0; i < snap.ActiveGamePlacements.Count; i++)
                {
                    VenuePlacementSnapshot ps = snap.ActiveGamePlacements[i];
                    int cap = ps.Item.Capacity;
                    float handle = EconomyBalanceDefaults.HandleFactorFor(ps.GameKind);
                    int handleCap = EconomyBalanceDefaults.HandleCapPerCustomerFor(ps.GameKind);
                    float expectedBet = Math.Min(avgRawBet * budgetMultiplier * handle, handleCap);
                    weightedReturn += cap * expectedBet * ps.HouseEdge * (1f - ps.DealerLossRatio);
                    capSum += cap;
                }
                float revenuePerCustomer = capSum > 0 ? weightedReturn / capSum : 0f;
                gross = (int)Math.Round(customers * revenuePerCustomer);
            }
            // BALANCE Bölüm 9 payları: kira %100, işletme %30, iskelet maaş %40.
            // Müdür maaşı taban dışıdır (WP5 merkezi maaş hesabında ayrıca düşülür).
            float efficiency = Clamp(balance.PassiveVenueIncomeRatio, 0f, 1f);
            int skeletonWageBase = Math.Max(0, snap.WagesDue - ManagerWage(snap, venue));
            float net = gross * efficiency
                - snap.Rent * EconomyBalanceDefaults.PassiveVenueRentFraction
                - snap.Electricity * EconomyBalanceDefaults.PassiveVenueUpkeepFraction
                - skeletonWageBase * EconomyBalanceDefaults.PassiveVenueWageFraction;
            result.NetCash = (int)Math.Round(net);

            result.HeatDelta = PassiveHeatForTier(snap.Tier, balance);
            result.ReputationDelta = 0f;
            return result;
        }

        public static float PassiveHeatForTier(VenueTier tier, BalanceConfigData balance)
        {
            BalanceConfigData b = balance ?? new BalanceConfigData();
            switch (tier)
            {
                case VenueTier.Tier3: return EconomyBalanceDefaults.PassiveHeatTier3;
                case VenueTier.Tier2: return b.PassiveHeatPerTier2;
                case VenueTier.Tier1: return b.PassiveHeatPerTier1;
                default: return 0f;
            }
        }

        private static int ManagerWage(VenueNightSnapshot snap, VenueInstanceState venue)
        {
            if (snap == null || snap.WorkingStaff == null || venue == null
                || string.IsNullOrEmpty(venue.ManagerStaffId))
            {
                return 0;
            }
            int total = 0;
            for (int i = 0; i < snap.WorkingStaff.Count; i++)
            {
                StaffMemberState s = snap.WorkingStaff[i];
                if (s != null && s.StaffId == venue.ManagerStaffId)
                {
                    total += Math.Max(0, s.WagePerNight);
                }
            }
            return total;
        }

        private static float ExpectedBetPerCustomer(IContentCatalog catalog, VenueTier tier, bool hasVipRoom)
        {
            if (catalog == null || catalog.Archetypes == null)
            {
                return 0f;
            }
            double weighted = 0;
            double weights = 0;
            int tierValue = (int)tier;
            for (int i = 0; i < catalog.Archetypes.Count; i++)
            {
                CustomerArchetypeData a = catalog.Archetypes[i];
                if (a == null || a.MinTier > tierValue)
                {
                    continue;
                }
                float w = EconomyBalanceDefaults.ArchetypeWeightFor(tier, a.Kind, a.Weight, hasVipRoom);
                if (a.Kind == CustomerArchetypeKind.Whale && !hasVipRoom)
                {
                    w = 0f;
                }
                if (w <= 0f)
                {
                    continue;
                }
                float mid = (Math.Max(0, a.BudgetMin) + Math.Max(a.BudgetMin, a.BudgetMax)) / 2f;
                float risk = a.RiskAppetite > 0f && !float.IsNaN(a.RiskAppetite) ? a.RiskAppetite : 1f;
                weighted += w * mid * risk;
                weights += w;
            }
            return weights > 0 ? (float)(weighted / weights) : 0f;
        }

        private static float Clamp(float v, float min, float max)
        {
            if (float.IsNaN(v)) return min;
            if (v < min) return min;
            if (v > max) return max;
            return v;
        }
    }
}
