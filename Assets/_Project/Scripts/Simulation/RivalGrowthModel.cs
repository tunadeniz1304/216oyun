using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Rakip büyüme stratejisi (D-15 ON017 bekliyor). Sözleşmedeki IRivalSimulator
    /// bu arayüzün üzerine kurulu ince bir sarmalayıcıdır; onay gelirse varsayılan
    /// model değişir, arayüz değişmez.
    /// </summary>
    public interface IRivalGrowthModel
    {
        string ModelId { get; }
        void SimulateNight(GameState state, IContentCatalog catalog, IGameRandom rng);
    }

    /// <summary>Modelin ürettiği, EventManager koşullarına bağlanabilecek tepki kaydı.</summary>
    public class RivalReaction
    {
        public string RivalId = "";
        public string ReactionCode = "";
        public int NightNumber = 0;
    }

    public class RivalGrowthOptions
    {
        // Ortak pazar (D-15 önerisi)
        public int PoolCustomersHarbor = 30;
        public int PoolCustomersMarket = 40;
        public int PoolCustomersSeaside = 35;
        public float ExternalWeight = 20f;
        public float RevenuePerCustomer = 15f;
        public float UpkeepRatioOfVenueValue = 0.005f;
        public float BaseInvestFraction = 0.35f;
        public float MinInvestFraction = 0.05f;
        public float MaxInvestFraction = 0.80f;
        public float RubberBandAheadThreshold = 1.25f;
        public float RubberBandBehindThreshold = 0.60f;
        public float RubberBandAheadFactor = 0.60f;
        public float RubberBandBehindFactor = 1.50f;
        public float AttractionCostPerPoint = 50f;
        public float MaxAttractionGainPerNight = 1.5f;
        public float AttractionDecayPerNight = 0.1f;
        public float VenueDepreciationPerNight = 0.005f;
        public float MaxVenueGrowthRatioPerNight = 0.03f;
        public int RaidHeatThreshold = 95;

        // Ortak sınırlar (patlama/sönme frenleri)
        public float MinAttraction = 1f;
        public float MaxAttraction = 200f;
        public int MinVenueValue = 500;
        public int MaxVenueValue = 200000;
        public int MaxCash = 10000000;

        // Basit model (geçici yer tutucu, ARCH §6.7)
        public float SimpleRevenuePerCustomer = 15f;
        public float SimpleVenueGrowthMin = 0.010f;
        public float SimpleVenueGrowthMax = 0.020f;

        public int GetPoolCustomers(Neighborhood neighborhood)
        {
            if (neighborhood == Neighborhood.Market) return PoolCustomersMarket;
            if (neighborhood == Neighborhood.Seaside) return PoolCustomersSeaside;
            return PoolCustomersHarbor;
        }
    }

    public static class RivalDefaults
    {
        public const string GoldenPalaceId = "golden_palace";
        public const string VelvetClubId = "velvet_club";
        public const string HarborCoffeeId = "harbor_coffee";

        /// <summary>3 rakip: Altın Saray (Seaside/T3), Kadife Kulüp (Market/T2), Liman Kahvesi (Harbor/T1).</summary>
        public static void EnsureDefaultRivals(GameState state)
        {
            if (state == null || state.Rivals == null || state.Rivals.Count > 0) return;
            state.Rivals.Add(Make(GoldenPalaceId, "Golden Palace", Neighborhood.Seaside, VenueTier.Tier3, 28f, 55f, 15000, 3000, 10));
            state.Rivals.Add(Make(VelvetClubId, "Velvet Club", Neighborhood.Market, VenueTier.Tier2, 22f, 45f, 6000, 1500, 6));
            state.Rivals.Add(Make(HarborCoffeeId, "Harbor Coffee", Neighborhood.Harbor, VenueTier.Tier1, 14f, 35f, 1500, 500, 3));
        }

        private static RivalState Make(string id, string name, Neighborhood hood, VenueTier tier, float attraction, float reputation, int venueValue, int cash, int heat)
        {
            RivalState rival = new RivalState();
            rival.RivalId = id;
            rival.DisplayName = name;
            rival.Neighborhood = hood;
            rival.Tier = tier;
            rival.Attraction = attraction;
            rival.Reputation = reputation;
            rival.VenueValue = venueValue;
            rival.Cash = cash;
            rival.Heat = heat;
            rival.CustomersLastNight = 0;
            rival.Rank = 0;
            return rival;
        }
    }
}
