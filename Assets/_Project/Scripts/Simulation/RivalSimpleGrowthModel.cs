using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Basit yer tutucu büyüme modeli (ARCH §6.7): sabit oran + gürültü.
    /// D-15 onaylanırsa varsayılan <see cref="RivalSharedMarketModel"/> olur;
    /// bu model takılabilir alternatif olarak kalır. Sınırlar ortaktır.
    /// </summary>
    public class RivalSimpleGrowthModel : IRivalGrowthModel
    {
        private readonly RivalGrowthOptions options;
        private readonly List<RivalReaction> lastReactions = new List<RivalReaction>();

        public RivalSimpleGrowthModel() : this(new RivalGrowthOptions()) { }

        public RivalSimpleGrowthModel(RivalGrowthOptions options)
        {
            this.options = options ?? new RivalGrowthOptions();
        }

        public string ModelId { get { return "simple"; } }
        public RivalGrowthOptions Options { get { return options; } }
        public IReadOnlyList<RivalReaction> LastReactions { get { return lastReactions; } }

        public void SimulateNight(GameState state, IContentCatalog catalog, IGameRandom rng)
        {
            lastReactions.Clear();
            if (state == null || state.Rivals == null) return;
            foreach (RivalState rival in state.Rivals)
            {
                if (rival == null) continue;
                float n1 = rng != null ? rng.NextFloat() : 0.5f;
                float n2 = rng != null ? rng.NextFloat() : 0.5f;

                int baseCustomers = BaseCustomersForTier(rival.Tier, catalog != null ? catalog.Balance : null);
                float factor = 0.5f + Clamp01(rival.Reputation / 100f);
                int customers = (int)Math.Round(baseCustomers * factor * (0.9f + n1 * 0.2f));
                if (customers < 0) customers = 0;
                rival.CustomersLastNight = customers;

                // Haftalık sıralama ekranı (D-14): brüt gelir gecelik birikir, snapshot'ta sıfırlanır.
                rival.LastNightRevenue = (int)Math.Round(customers * options.SimpleRevenuePerCustomer);
                rival.WeeklyRevenue += rival.LastNightRevenue;

                rival.Cash = (int)RivalSharedMarketModel.Clamp(
                    rival.Cash + customers * options.SimpleRevenuePerCustomer, 0, options.MaxCash);

                float growth = options.SimpleVenueGrowthMin + n2 * (options.SimpleVenueGrowthMax - options.SimpleVenueGrowthMin);
                rival.VenueValue = (int)RivalSharedMarketModel.Clamp(
                    (float)Math.Round(rival.VenueValue * (1f + growth)), options.MinVenueValue, options.MaxVenueValue);

                rival.Attraction = RivalSharedMarketModel.Clamp(rival.Attraction + (n1 - 0.5f) * 0.4f, options.MinAttraction, options.MaxAttraction);
                rival.Reputation = RivalSharedMarketModel.Clamp(rival.Reputation + (60f - rival.Reputation) * 0.02f, 0f, 100f);
                rival.Heat = (int)RivalSharedMarketModel.Clamp((float)Math.Round(rival.Heat + (n2 - 0.5f) * 2f), 0f, 100f);
                if (rival.Heat >= options.RaidHeatThreshold)
                {
                    rival.Heat = 40;
                    rival.VenueValue = (int)RivalSharedMarketModel.Clamp((float)Math.Round(rival.VenueValue * 0.90f), options.MinVenueValue, options.MaxVenueValue);
                }
            }
        }

        public static int BaseCustomersForTier(VenueTier tier, BalanceConfigData balance)
        {
            if (tier == VenueTier.Tier3) return balance != null && balance.BaseCustomersTier3 > 0 ? balance.BaseCustomersTier3 : 22;
            if (tier == VenueTier.Tier2) return balance != null && balance.BaseCustomersTier2 > 0 ? balance.BaseCustomersTier2 : 14;
            return balance != null && balance.BaseCustomersTier1 > 0 ? balance.BaseCustomersTier1 : 8;
        }

        private static float Clamp01(float v)
        {
            if (v < 0f) return 0f;
            if (v > 1f) return 1f;
            return v;
        }
    }
}
