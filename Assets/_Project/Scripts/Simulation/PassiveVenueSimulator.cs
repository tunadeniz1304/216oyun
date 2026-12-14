using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Pasif (müdürlü) mekânların basitleştirilmiş gece hesabı (D-12, ARCH §6.3):
    /// Net = (beklenen kazanç - kira/bakım) * PassiveVenueIncomeRatio, ısı basamak başına.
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
            // Müdür ücreti pasif giderin içindedir (aktif mekân maaşlarına ayrıca yazılmaz).
            // Oyun kapasitesi olmasa da kira/maaş gideri yarı verimle yansır.
            int expenses = snap.Rent + snap.Electricity + snap.Maintenance + snap.WagesDue;
            float ratio = Clamp(balance.PassiveVenueIncomeRatio, 0f, 1f);
            result.NetCash = (int)Math.Round((gross - expenses) * ratio);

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
