using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Tek müşterinin gece içindeki kaydı. Dilimleme bu kayıtlardan yapılır.</summary>
    public class NightCustomerRecord
    {
        public int Index;
        public CustomerArchetypeKind ArchetypeKind;
        public string ArchetypeId = "";
        public int Budget;
        public int BetAmount;
        public string PlacementId = "";
        public float HouseEdge;
        public float DealerLossRatio;
        public float Satisfaction;
        public int GamingRevenue;
        public int DrinkRevenue;
    }

    /// <summary>
    /// Gece müşterilerini tek seferde, gece seviyesinde bir RNG akışından üretir.
    /// Bu yüzden toplamlar gece dilimi sayısından bağımsızdır (ARCH §8);
    /// dilimler yalnızca bu listenin parçalarını açar.
    /// Hileci/sivil polis gibi özel davranışlar olay katmanındadır (WP6), burada yalnızca sayılırlar.
    /// </summary>
    public class CustomerSpawner
    {
        private readonly IEconomyCalculator _economy;

        public CustomerSpawner() : this(new EconomyCalculator())
        {
        }

        public CustomerSpawner(IEconomyCalculator economy)
        {
            _economy = economy ?? new EconomyCalculator();
        }

        public List<NightCustomerRecord> GenerateCustomers(
            GameState state, VenueNightSnapshot snapshot, IContentCatalog catalog, IGameRandom rng)
        {
            List<NightCustomerRecord> records = new List<NightCustomerRecord>();
            if (state == null || snapshot == null || snapshot.Venue == null || rng == null)
            {
                return records;
            }

            BalanceConfigData balance = catalog != null && catalog.Balance != null
                ? catalog.Balance : new BalanceConfigData();
            int count = _economy.CalculateCustomerCount(
                snapshot.Tier, state.Resources != null ? state.Resources.Reputation : 0f,
                snapshot.Attraction, snapshot.TotalCapacity, balance);
            if (count <= 0 || snapshot.ActiveGamePlacements.Count == 0)
            {
                return records;
            }

            List<CustomerArchetypeData> archetypes = EligibleArchetypes(catalog, snapshot.Tier);
            List<float> weights = new List<float>();
            float totalWeight = 0f;
            for (int i = 0; i < archetypes.Count; i++)
            {
                float w = EconomyBalanceDefaults.ArchetypeWeightFor(
                    snapshot.Tier, archetypes[i].Kind, archetypes[i].Weight, snapshot.HasVipRoom);
                // W2b: prestij balina agirligini artirir (MASTER). VIP oda
                // kapisi aynen kalir; katsayi 0 prestijde 1'dir.
                if (archetypes[i].Kind == CustomerArchetypeKind.Whale && state.Secondary != null)
                {
                    w *= EconomyBalanceDefaults.PrestigeWhaleWeightMultiplier(state.Secondary.Prestige);
                }
                float gated = archetypes[i].Kind == CustomerArchetypeKind.Whale && !snapshot.HasVipRoom
                    ? 0f : w;
                weights.Add(Math.Max(0f, gated));
                totalWeight += Math.Max(0f, gated);
            }
            if (totalWeight > 0f)
            {
                // Basamağa göre karışım tablosu (BALANCE 2.4) kullanıldı.
            }
            else
            {
                // Karışım tablosunda karşılığı yoksa arşetipin kendi Weight alanı yedektir.
                totalWeight = 0f;
                for (int i = 0; i < archetypes.Count; i++)
                {
                    weights[i] = Math.Max(0, archetypes[i].Weight);
                    totalWeight += weights[i];
                }
            }
            if (archetypes.Count == 0 || totalWeight <= 0f)
            {
                return records;
            }

            int totalCapacity = 0;
            for (int i = 0; i < snapshot.ActiveGamePlacements.Count; i++)
            {
                totalCapacity += snapshot.ActiveGamePlacements[i].Item.Capacity;
            }
            if (totalCapacity <= 0)
            {
                return records;
            }

            int drinkPerCustomer = (int)Math.Round(snapshot.BarRevenuePerCustomer);
            float budgetMultiplier = EconomyBalanceDefaults.NeighborhoodBudgetMultiplier(snapshot.Neighborhood);
            EconomyCalculator concreteEconomy = _economy as EconomyCalculator;

            for (int i = 0; i < count; i++)
            {
                CustomerArchetypeData archetype = PickArchetype(archetypes, weights, totalWeight, rng);
                VenuePlacementSnapshot placement = PickPlacement(snapshot, totalCapacity, rng);

                int budgetMin = Math.Max(0, archetype.BudgetMin);
                int budgetMax = Math.Max(budgetMin, archetype.BudgetMax);
                int budget = budgetMax > budgetMin ? rng.NextInt(budgetMin, budgetMax + 1) : budgetMin;
                float risk = archetype.RiskAppetite > 0f && !float.IsNaN(archetype.RiskAppetite)
                    ? archetype.RiskAppetite : 1f;
                float handleFactor = EconomyBalanceDefaults.HandleFactorFor(placement.GameKind);
                int handleCap = EconomyBalanceDefaults.HandleCapPerCustomerFor(placement.GameKind);
                int bet = Math.Max(0, (int)Math.Round(budget * budgetMultiplier * risk * handleFactor));
                if (bet > handleCap) bet = handleCap;

                NightCustomerRecord record = new NightCustomerRecord();
                record.Index = i;
                record.ArchetypeKind = archetype.Kind;
                record.ArchetypeId = archetype.Id ?? "";
                record.Budget = budget;
                record.BetAmount = bet;
                record.PlacementId = placement.Placement != null ? placement.Placement.PlacementId : "";
                record.HouseEdge = placement.HouseEdge;
                record.DealerLossRatio = placement.DealerLossRatio;
                int dealerSkill = placement.Dealer != null ? placement.Dealer.Skill : -1;
                record.Satisfaction = concreteEconomy != null
                    ? concreteEconomy.CalculateSatisfaction(
                        archetype, placement.HouseEdge, snapshot.Comfort, snapshot.Security, balance,
                        dealerSkill, snapshot.BarRevenuePerCustomer > 0f)
                    : _economy.CalculateSatisfaction(
                        archetype, placement.HouseEdge, snapshot.Comfort, snapshot.Security, balance);
                record.GamingRevenue = _economy.CalculateGamingRevenue(
                    bet, placement.HouseEdge, placement.DealerLossRatio);
                record.DrinkRevenue = drinkPerCustomer;
                records.Add(record);
            }
            return records;
        }

        private static List<CustomerArchetypeData> EligibleArchetypes(IContentCatalog catalog, VenueTier tier)
        {
            List<CustomerArchetypeData> list = new List<CustomerArchetypeData>();
            if (catalog == null || catalog.Archetypes == null)
            {
                return list;
            }
            int tierValue = (int)tier;
            for (int i = 0; i < catalog.Archetypes.Count; i++)
            {
                CustomerArchetypeData a = catalog.Archetypes[i];
                if (a != null && a.MinTier <= tierValue)
                {
                    list.Add(a);
                }
            }
            return list;
        }

        private static CustomerArchetypeData PickArchetype(List<CustomerArchetypeData> archetypes, List<float> weights, float totalWeight, IGameRandom rng)
        {
            float roll = rng.NextFloat() * totalWeight;
            float cumulative = 0f;
            for (int i = 0; i < archetypes.Count; i++)
            {
                cumulative += weights[i];
                if (roll < cumulative)
                {
                    return archetypes[i];
                }
            }
            return archetypes[archetypes.Count - 1];
        }

        private static VenuePlacementSnapshot PickPlacement(VenueNightSnapshot snapshot, int totalCapacity, IGameRandom rng)
        {
            int roll = rng.NextInt(0, totalCapacity);
            int cumulative = 0;
            for (int i = 0; i < snapshot.ActiveGamePlacements.Count; i++)
            {
                cumulative += Math.Max(0, snapshot.ActiveGamePlacements[i].Item.Capacity);
                if (roll < cumulative)
                {
                    return snapshot.ActiveGamePlacements[i];
                }
            }
            return snapshot.ActiveGamePlacements[snapshot.ActiveGamePlacements.Count - 1];
        }
    }
}
