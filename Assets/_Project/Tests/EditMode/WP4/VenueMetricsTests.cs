using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP4
{
    [TestFixture]
    public class VenueMetricsTests
    {
        private Wp4FakeCatalog _catalog;
        private GameState _state;
        private VenueInstanceState _venue;
        private RoomInstanceState _room;

        [SetUp]
        public void SetUp()
        {
            _catalog = Wp4TestData.MakeCatalog();
            _state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 100000);
            _venue = _state.Venues[0];
            _room = _venue.Rooms[0];
            _room.BlockedCells.Clear();
        }

        [Test]
        public void Metrics_CapacitySumsAllGameItems()
        {
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 0, 0, 0, _catalog);
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "roulette_table", ItemQuality.Standard, 2, 0, 0, _catalog);
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 0, 2, 0, _catalog);

            // 1 (slot) + 6 (rulet) + 4 (Hi-Lo), cazibe 2 + 6 + 2.
            Assert.AreEqual(11, _venue.Metrics.Capacity);
            Assert.AreEqual(10, _venue.Metrics.Attraction);
        }

        [Test]
        public void Metrics_RoomAndRenovationBonusesAccumulate()
        {
            BuildVenueService.TryOpenRoom(_state, _venue, "toilet_room", _catalog);
            BuildVenueService.TryCompleteRenovation(_state, _venue, null, "wall_repair", _catalog);

            // Tuvalet odası konfor +3, duvar tadilatı konfor +5.
            Assert.AreEqual(8, _venue.Metrics.Comfort);
        }

        [Test]
        public void Metrics_ThemeBonusRequiresFiveDecorAndPaint()
        {
            for (int i = 0; i < 5; i++)
            {
                BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                    "coffee_plant", ItemQuality.Standard, i, 0, 0, _catalog);
            }

            // Boya yokken tema aktif olmaz; cazibe yalnızca 5 bitki.
            Assert.AreEqual(ThemeKind.None, _room.ActiveTheme);
            Assert.AreEqual(5, _venue.Metrics.Attraction);

            BuildVenueService.TryCompleteRenovation(_state, _venue, _room, "paint_and_signage", _catalog);

            // 5 bitki + boya cazibe +3 + tema set bonusu +5.
            Assert.AreEqual(ThemeKind.Coffeehouse, _room.ActiveTheme);
            Assert.AreEqual(13, _venue.Metrics.Attraction);
        }

        [Test]
        public void Metrics_ThemeBelowThresholdStaysInactive()
        {
            for (int i = 0; i < 4; i++)
            {
                BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                    "coffee_plant", ItemQuality.Standard, i, 0, 0, _catalog);
            }

            BuildVenueService.TryCompleteRenovation(_state, _venue, _room, "paint_and_signage", _catalog);

            Assert.AreEqual(ThemeKind.None, _room.ActiveTheme);
        }

        [Test]
        public void Metrics_NegativeConcealmentIsKept()
        {
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "neon_sign", ItemQuality.Standard, 0, 0, 0, _catalog);
            Assert.AreEqual(-4, _venue.Metrics.Concealment);
            Assert.AreEqual(6, _venue.Metrics.Attraction);
        }

        [Test]
        public void Metrics_RecalculatedFromPlacementsAfterSell()
        {
            BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 0, 0, 0, _catalog);
            Assert.AreEqual(1, _venue.Metrics.Capacity);

            BuildVenueService.TrySellItem(_state, _venue, _room, placed.PlacementId, _catalog);
            Assert.AreEqual(0, _venue.Metrics.Capacity);
            Assert.AreEqual(0, _venue.Metrics.Attraction);
        }
    }
}
