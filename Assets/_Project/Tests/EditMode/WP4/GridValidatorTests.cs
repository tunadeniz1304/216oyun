using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP4
{
    [TestFixture]
    public class GridValidatorTests
    {
        private Wp4FakeCatalog _catalog;
        private GameState _state;
        private VenueInstanceState _venue;
        private RoomInstanceState _room;
        private GridValidator _validator;

        [SetUp]
        public void SetUp()
        {
            _catalog = Wp4TestData.MakeCatalog();
            _state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 100000);
            _venue = _state.Venues[0];
            _room = _venue.Rooms[0];
            _room.BlockedCells.Clear();
            _validator = new GridValidator();
        }

        [Test]
        public void ValidPlacement_IsValid()
        {
            ItemPlacementState proposed = Wp4TestData.MakePlacement("slot_machine", 1, 1, 0, 1, 1);
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void OverlappingPlacement_IsRejected()
        {
            _room.Placements.Add(Wp4TestData.MakePlacement("slot_machine", 1, 1, 0, 1, 1));
            ItemPlacementState proposed = Wp4TestData.MakePlacement("roulette_table", 1, 1, 0, 2, 2);
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.OverlapsPlacement);
        }

        [Test]
        public void AdjacentPlacement_IsValid()
        {
            _room.Placements.Add(Wp4TestData.MakePlacement("slot_machine", 1, 1, 0, 1, 1));
            ItemPlacementState proposed = Wp4TestData.MakePlacement("slot_machine", 2, 1, 0, 1, 1);
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void OutOfBounds_IsRejected()
        {
            ItemPlacementState proposed = Wp4TestData.MakePlacement("slot_machine", 6, 0, 0, 1, 1);
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.OutOfBounds);

            ItemPlacementState roulette = Wp4TestData.MakePlacement("roulette_table", 5, 3, 0, 2, 2);
            PlacementValidationResult rouletteResult =
                _validator.Validate(_state, _venue, _room, roulette, _catalog);
            Assert.IsFalse(rouletteResult.IsValid);
            Assert.IsTrue(rouletteResult.OutOfBounds);
        }

        [Test]
        public void TrashCell_IsRejected()
        {
            _room.BlockedCells.Add(new GridCellState { X = 2, Y = 2 });
            ItemPlacementState proposed = Wp4TestData.MakePlacement("slot_machine", 2, 2, 0, 1, 1);
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.BlockedByTrash);
        }

        [Test]
        public void TierLockedItem_IsRejected()
        {
            ItemPlacementState proposed = Wp4TestData.MakePlacement("video_poker_machine", 0, 0, 0, 1, 1);
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.TierLocked);
        }

        [Test]
        public void FootprintMismatch_IsRejected()
        {
            ItemPlacementState proposed = Wp4TestData.MakePlacement("slot_machine", 0, 0, 0, 2, 1);
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsFalse(result.IsValid);
            Assert.AreEqual("footprint_mismatch", result.ReasonCode);
        }

        [Test]
        public void RotatedFootprint_SwapsWidthAndHeight()
        {
            // Hi-Lo masası 2x1; rotasyon 1'de 1x2 olur ve sınırda geçerli olmalı.
            ItemPlacementState proposed = Wp4TestData.MakePlacement("hilo_table", 5, 0, 1, 1, 2);
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void PowerLimit_ThirdMachineWithoutElectricalIsRejected()
        {
            _room.Placements.Add(Wp4TestData.MakePlacement("slot_machine", 0, 0, 0, 1, 1));
            _room.Placements.Add(Wp4TestData.MakePlacement("slot_machine", 1, 0, 0, 1, 1));
            ItemPlacementState proposed = Wp4TestData.MakePlacement("slot_machine", 2, 0, 0, 1, 1);
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsFalse(result.IsValid);
            Assert.IsTrue(result.PowerLimitExceeded);
        }

        [Test]
        public void PowerLimit_ElectricalInstalledLiftsLimit()
        {
            _venue.ElectricalInstalled = true;
            _room.Placements.Add(Wp4TestData.MakePlacement("slot_machine", 0, 0, 0, 1, 1));
            _room.Placements.Add(Wp4TestData.MakePlacement("slot_machine", 1, 0, 0, 1, 1));
            ItemPlacementState proposed = Wp4TestData.MakePlacement("slot_machine", 2, 0, 0, 1, 1);
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsTrue(result.IsValid);
        }

        [Test]
        public void MovingOwnPlacement_DoesNotSelfCollide()
        {
            ItemPlacementState existing = Wp4TestData.MakePlacement("slot_machine", 1, 1, 0, 1, 1);
            _room.Placements.Add(existing);
            ItemPlacementState proposed = BuildVenueService.ClonePlacement(existing);
            proposed.GridX = 3;
            proposed.GridY = 1;
            PlacementValidationResult result = _validator.Validate(_state, _venue, _room, proposed, _catalog);
            Assert.IsTrue(result.IsValid);
        }
    }
}
