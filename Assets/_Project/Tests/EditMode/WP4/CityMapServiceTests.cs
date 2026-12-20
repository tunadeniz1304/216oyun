using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP4
{
    [TestFixture]
    public class CityMapServiceTests
    {
        [Test]
        public void GetAvailableVenues_NoCityMapLock_ListsVenuesBeforeFirstPurchase()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakePreVenueState(499);

            IReadOnlyList<VenueDefinitionData> available = BuildCityMapService.GetAvailableVenues(state, catalog);

            // D-29: $500 harita kilidi kalkti; mekan oncesi durumda da pinler listelenir.
            Assert.Greater(available.Count, 0);
        }

        [Test]
        public void GetAvailableVenues_CashThresholdShowsTier1WithoutFlag()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakePreVenueState(500);

            IReadOnlyList<VenueDefinitionData> available = BuildCityMapService.GetAvailableVenues(state, catalog);

            Assert.AreEqual(1, available.Count);
            Assert.AreEqual("venue_tier1_harbor", available[0].Id);
        }

        [Test]
        public void GetAvailableVenues_NoVenueShowsOnlyTier1()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakePreVenueState(500);

            IReadOnlyList<VenueDefinitionData> available = BuildCityMapService.GetAvailableVenues(state, catalog);

            Assert.AreEqual(1, available.Count);
            Assert.AreEqual(VenueTier.Tier1, available[0].Tier);
        }

        [Test]
        public void GetAvailableVenues_OneVenuePerNeighborhood()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            catalog.VenuesList.Add(new VenueDefinitionData
            {
                Id = "venue_tier1_harbor_b", DisplayNameEn = "Other Back Room",
                Tier = VenueTier.Tier1, Neighborhood = Neighborhood.Harbor,
                PurchasePrice = 1200, BaseRentPerNight = 50, MaxRooms = 3,
                InitialRoomKinds = new List<RoomKind> { RoomKind.MainHall }, Wave = 1
            });
            GameState state = Wp4TestData.MakePreVenueState(500);

            IReadOnlyList<VenueDefinitionData> available = BuildCityMapService.GetAvailableVenues(state, catalog);

            Assert.AreEqual(1, available.Count);
            Assert.AreEqual("venue_tier1_harbor", available[0].Id);
        }

        [Test]
        public void GetAvailableVenues_TierSkipIsHidden()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 0);

            IReadOnlyList<VenueDefinitionData> available = BuildCityMapService.GetAvailableVenues(state, catalog);

            Assert.AreEqual(1, available.Count);
            Assert.AreEqual(VenueTier.Tier2, available[0].Tier);
        }

        [Test]
        public void GetAvailableVenues_AfterTier2ShowsTier3()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier2_market", 0);

            IReadOnlyList<VenueDefinitionData> available = BuildCityMapService.GetAvailableVenues(state, catalog);

            Assert.AreEqual(1, available.Count);
            Assert.AreEqual(VenueTier.Tier3, available[0].Tier);
        }

        [Test]
        public void GetVenueForNeighborhood_ReturnsLowestTier()
        {
            Wp4FakeCatalog catalog = Wp4TestData.MakeCatalog();
            VenueDefinitionData definition = BuildCityMapService.GetVenueForNeighborhood(catalog, Neighborhood.Market);
            Assert.IsNotNull(definition);
            Assert.AreEqual(VenueTier.Tier2, definition.Tier);
        }
    }
}
