using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP2
{
    [TestFixture]
    public class EconomyCalculatorTests
    {
        private readonly EconomyCalculator _economy = new EconomyCalculator();

        [Test]
        public void CustomerCount_TierBasesAtReputation40NoAttraction()
        {
            BalanceConfigData balance = new BalanceConfigData();
            // Talep yuvarlanır: 8 * 0,9 = 7,2 -> 7 ; 14 * 0,9 = 12,6 -> 13 ; 22 * 0,9 = 19,8 -> 20
            Assert.AreEqual(7, _economy.CalculateCustomerCount(VenueTier.Tier1, 40f, 0, 100, balance));
            Assert.AreEqual(13, _economy.CalculateCustomerCount(VenueTier.Tier2, 40f, 0, 100, balance));
            Assert.AreEqual(20, _economy.CalculateCustomerCount(VenueTier.Tier3, 40f, 0, 100, balance));
        }

        [Test]
        public void CustomerCount_AttractionBonusAndCapacityCapIncludingMachines()
        {
            BalanceConfigData balance = new BalanceConfigData();
            // Cazibe çarpanı min(1 + puan*0,12, 3,2): 4 puan -> 8 * 0,9 * 1,48 = 10,66 -> 11
            Assert.AreEqual(11, _economy.CalculateCustomerCount(VenueTier.Tier1, 40f, 4, 100, balance));
            // 10 puan -> 8 * 0,9 * 2,2 = 15,84 -> 16
            Assert.AreEqual(16, _economy.CalculateCustomerCount(VenueTier.Tier1, 40f, 10, 100, balance));
            // Kapasite tavanı (makineler dahil toplam kapasite çağırandan gelir)
            Assert.AreEqual(5, _economy.CalculateCustomerCount(VenueTier.Tier1, 100f, 50, 5, balance));
            Assert.AreEqual(0, _economy.CalculateCustomerCount(VenueTier.Tier1, 100f, 50, 0, balance));
            Assert.AreEqual(0, _economy.CalculateCustomerCount(VenueTier.Street, 100f, 50, 100, balance));
            // İtibar 100, cazibesiz: 8 * 1,5 = 12
            Assert.AreEqual(12, _economy.CalculateCustomerCount(VenueTier.Tier1, 100f, 0, 100, balance));
        }

        [Test]
        public void GamingRevenue_IsHouseEdgeTimesBetMinusDealerLoss()
        {
            Assert.AreEqual(48, _economy.CalculateGamingRevenue(1000, 0.05f, 0.04f));
            Assert.AreEqual(0, _economy.CalculateGamingRevenue(1000, 0f, 0f));
            Assert.AreEqual(0, _economy.CalculateGamingRevenue(0, 0.05f, 0f));
            Assert.AreEqual(50, _economy.CalculateGamingRevenue(1000, 0.05f, 0f));
            // Krupiye kaybı üst sınırı: 1000 * 0,05 * (1 - 0,9) = 5
            Assert.AreEqual(5, _economy.CalculateGamingRevenue(1000, 0.05f, 2f));
        }

        [Test]
        public void Satisfaction_ToleranceExcessDropsBySensitivity()
        {
            BalanceConfigData balance = new BalanceConfigData();
            CustomerArchetypeData local = Archetype(0.08f, 3.5f);
            // Taban 80 + cömertlik (8-5=3 puan * 1,5) = 84,5
            Assert.AreEqual(84.5f, _economy.CalculateSatisfaction(local, 0.05f, 0, 0, balance), 0.001f);
            // %14 - %8 = 6 puan aşım * 3,5 = 21 düşüş -> 59
            Assert.AreEqual(59f, _economy.CalculateSatisfaction(local, 0.14f, 0, 0, balance), 0.001f);

            CustomerArchetypeData gambler = Archetype(0.12f, 2.5f);
            // 2 puan aşım * 2,5 = 5 düşüş -> 75
            Assert.AreEqual(75f, _economy.CalculateSatisfaction(gambler, 0.14f, 0, 0, balance), 0.001f);
        }

        [Test]
        public void Satisfaction_ComfortAndSecurityBonusesAreCapped()
        {
            BalanceConfigData balance = new BalanceConfigData();
            CustomerArchetypeData archetype = Archetype(0.5f, 3.5f);
            // Kenar = tolerans: aşım/cömertlik 0; 100 konfor bonusu tavan 10'da kesilir -> 80 + 10 = 90
            Assert.AreEqual(90f, _economy.CalculateSatisfaction(archetype, 0.5f, 100, 0, balance), 0.001f);
            // Sonuç [5, 95] aralığında tutulur
            Assert.AreEqual(5f, _economy.CalculateSatisfaction(Archetype(0f, 3f), 2f, 0, 0, balance), 0.001f);
        }

        [Test]
        public void HeatDelta_CalmTier1HarborNightIsNearZero()
        {
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(1);
            BalanceConfigData balance = new BalanceConfigData();
            // Liman: (2 + 0,035) * 1,5 = 3,0525 ; sakin gece -3 => 0,0525
            float delta = _economy.CalculateHeatDelta(state, balance, 35f, 0, 0);
            Assert.AreEqual(0.0525f, delta, 0.001f);
        }

        [Test]
        public void HeatDelta_RiggedProfitAndIncidentAddUp()
        {
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(1);
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            venue.Tier = VenueTier.Tier2;
            venue.Neighborhood = Neighborhood.Market;
            venue.Metrics.Concealment = 0;
            BalanceConfigData balance = new BalanceConfigData();
            // Çarşı x1: taban 4 + 2 hileli*6 + $2000 kâr*1 + şiddet 10 = 28
            float delta = _economy.CalculateHeatDelta(state, balance, 2000f, 2, 10);
            Assert.AreEqual(28f, delta, 0.001f);
        }

        [Test]
        public void HeatDelta_BribeStepAndGoodRelationReduce()
        {
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(1);
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            venue.Tier = VenueTier.Tier2;
            venue.Neighborhood = Neighborhood.Market;
            venue.Metrics.Concealment = 0;
            state.TonightPlan.BribePaidTonight = 200;
            BalanceConfigData balance = new BalanceConfigData();

            state.Secondary.CommissionerRelation = 20f;
            Assert.AreEqual(23f, _economy.CalculateHeatDelta(state, balance, 2000f, 2, 10), 0.001f);

            state.Secondary.CommissionerRelation = 60f;
            Assert.AreEqual(21f, _economy.CalculateHeatDelta(state, balance, 2000f, 2, 10), 0.001f);
        }

        [Test]
        public void HeatDelta_ConcealmentHalvesPositivePart()
        {
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(1);
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            venue.Tier = VenueTier.Tier2;
            venue.Neighborhood = Neighborhood.Market;
            venue.Metrics.Concealment = 100;
            BalanceConfigData balance = new BalanceConfigData();
            // 28 * (1 - 0,5) = 14
            Assert.AreEqual(14f, _economy.CalculateHeatDelta(state, balance, 2000f, 2, 10), 0.001f);
        }

        [Test]
        public void HeatDelta_NegativeProfitDoesNotAddHeat()
        {
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(1);
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            venue.Tier = VenueTier.Tier2;
            venue.Neighborhood = Neighborhood.Market;
            venue.Metrics.Concealment = 0;
            BalanceConfigData balance = new BalanceConfigData();
            // Zarar ısı üretmez; hile/olay da yok -> 4 - 3 (sakin) = 1
            Assert.AreEqual(1f, _economy.CalculateHeatDelta(state, balance, -5000f, 0, 0), 0.001f);
        }

        private static CustomerArchetypeData Archetype(float tolerance, float sensitivity)
        {
            CustomerArchetypeData a = new CustomerArchetypeData();
            a.HouseEdgeTolerance = tolerance;
            a.SatisfactionSensitivity = sensitivity;
            return a;
        }
    }
}
