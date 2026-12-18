using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP4
{
    [TestFixture]
    public class BuildServiceTests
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
        public void BuyAndPlace_ChargesStandardPriceAndUpdatesMetrics()
        {
            int cashBefore = _state.Resources.Cash;
            BuildOperationResult result = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 1, 1, 0, _catalog);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(800, result.CashCharged);
            Assert.AreEqual(cashBefore - 800, _state.Resources.Cash);
            Assert.AreEqual(1, _room.Placements.Count);
            Assert.AreEqual(1, _venue.Metrics.Capacity);
            Assert.AreEqual(2, _venue.Metrics.Attraction);
        }

        // BUG-R3-01 (b): krupiye önce işe alındıysa masa yerleştirildiğinde
        // boşta krupiye otomatik atanır.
        [Test]
        public void BuyAndPlace_DealerTable_AutoAssignsIdleDealer()
        {
            StaffMemberState dealer = new StaffMemberState
            {
                StaffId = "dealer_idle_1",
                RoleKind = StaffRoleKind.Dealer,
                DisplayName = "Idle Dealer",
                WagePerNight = 40,
                AssignedVenueInstanceId = _venue.InstanceId,
            };
            _state.Staff.Add(dealer);

            BuildOperationResult result = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 0, 0, 0, _catalog);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(1, _room.Placements.Count);
            Assert.AreEqual("dealer_idle_1", _room.Placements[0].AssignedDealerStaffId);
            Assert.AreEqual(result.PlacementId, dealer.AssignedPlacementId);
        }

        [Test]
        public void BuyAndPlace_QualityMultipliersApply()
        {
            BuildOperationResult cheap = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Cheap, 0, 0, 0, _catalog);
            Assert.IsTrue(cheap.Success);
            Assert.AreEqual(480, cheap.CashCharged);

            BuildOperationResult luxury = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Luxury, 1, 0, 0, _catalog);
            Assert.IsTrue(luxury.Success);
            Assert.AreEqual(1600, luxury.CashCharged);
        }

        [Test]
        public void BuyAndPlace_InsufficientCashLeavesStateUnchanged()
        {
            _state.Resources.Cash = 100;
            BuildOperationResult result = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 0, 0, 0, _catalog);

            Assert.IsFalse(result.Success);
            Assert.AreEqual("insufficient_cash", result.ReasonCode);
            Assert.AreEqual(100, _state.Resources.Cash);
            Assert.AreEqual(0, _room.Placements.Count);
        }

        [Test]
        public void BuyAndPlace_OverlapFailsWithoutCharge()
        {
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 1, 1, 0, _catalog);
            int cashBefore = _state.Resources.Cash;

            BuildOperationResult result = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "roulette_table", ItemQuality.Standard, 1, 1, 0, _catalog);

            Assert.IsFalse(result.Success);
            Assert.AreEqual("overlap", result.ReasonCode);
            Assert.AreEqual(cashBefore, _state.Resources.Cash);
            Assert.AreEqual(1, _room.Placements.Count);
        }

        [Test]
        public void MoveItem_UpdatesPosition()
        {
            BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 0, 0, 0, _catalog);
            BuildOperationResult moved = BuildVenueService.TryMoveItem(_state, _venue, _room,
                placed.PlacementId, 3, 2, 0, _catalog);

            Assert.IsTrue(moved.Success);
            Assert.AreEqual(3, _room.Placements[0].GridX);
            Assert.AreEqual(2, _room.Placements[0].GridY);
        }

        [Test]
        public void MoveItem_OntoOccupiedCellFailsAndKeepsPosition()
        {
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 0, 0, 0, _catalog);
            BuildOperationResult second = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 3, 0, 0, _catalog);

            BuildOperationResult moved = BuildVenueService.TryMoveItem(_state, _venue, _room,
                second.PlacementId, 0, 0, 0, _catalog);

            Assert.IsFalse(moved.Success);
            Assert.AreEqual(3, _room.Placements[1].GridX);
        }

        [Test]
        public void RotateItem_SwapsFootprint()
        {
            BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 0, 0, 0, _catalog);
            Assert.AreEqual(2, _room.Placements[0].WidthCells);
            Assert.AreEqual(1, _room.Placements[0].HeightCells);

            BuildOperationResult rotated = BuildVenueService.TryRotateItem(_state, _venue, _room,
                placed.PlacementId, _catalog);

            Assert.IsTrue(rotated.Success);
            Assert.AreEqual(1, _room.Placements[0].WidthCells);
            Assert.AreEqual(2, _room.Placements[0].HeightCells);
            Assert.AreEqual(1, _room.Placements[0].RotationQuarterTurns);
        }

        [Test]
        public void RotateItem_OutOfBoundsFailsAndKeepsRotation()
        {
            BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 5, 0, 1, _catalog);
            Assert.IsTrue(placed.Success);

            BuildOperationResult rotated = BuildVenueService.TryRotateItem(_state, _venue, _room,
                placed.PlacementId, _catalog);

            Assert.IsFalse(rotated.Success);
            Assert.AreEqual(1, _room.Placements[0].RotationQuarterTurns);
        }

        [Test]
        public void SellItem_RefundsHalfOfValue()
        {
            BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Luxury, 0, 0, 0, _catalog);
            Assert.AreEqual(1600, placed.CashCharged);
            int cashBefore = _state.Resources.Cash;

            BuildOperationResult sold = BuildVenueService.TrySellItem(_state, _venue, _room,
                placed.PlacementId, _catalog);

            Assert.IsTrue(sold.Success);
            Assert.AreEqual(800, sold.CashRefunded);
            Assert.AreEqual(cashBefore + 800, _state.Resources.Cash);
            Assert.AreEqual(0, _room.Placements.Count);
            Assert.AreEqual(0, _venue.Metrics.Capacity);
        }

        [Test]
        public void OpenRoom_ChargesInstallCostAndAddsRentIncrease()
        {
            int cashBefore = _state.Resources.Cash;
            BuildOperationResult result = BuildVenueService.TryOpenRoom(_state, _venue, "bar_room", _catalog);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(1200, result.CashCharged);
            Assert.AreEqual(cashBefore - 1200, _state.Resources.Cash);
            Assert.AreEqual(2, _venue.Rooms.Count);
            // Taban kira 60 + bar 40.
            Assert.AreEqual(100, BuildVenueService.CalculateNightlyRent(
                _venue, Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor"), _catalog));
        }

        [Test]
        public void OpenRoom_DuplicateFails()
        {
            BuildVenueService.TryOpenRoom(_state, _venue, "bar_room", _catalog);
            int cashBefore = _state.Resources.Cash;

            BuildOperationResult again = BuildVenueService.TryOpenRoom(_state, _venue, "bar_room", _catalog);

            Assert.IsFalse(again.Success);
            Assert.AreEqual("room_already_open", again.ReasonCode);
            Assert.AreEqual(cashBefore, _state.Resources.Cash);
            Assert.AreEqual(2, _venue.Rooms.Count);
        }

        [Test]
        public void OpenRoom_TierLockedFails()
        {
            BuildOperationResult result = BuildVenueService.TryOpenRoom(_state, _venue, "slot_salon", _catalog);
            Assert.IsFalse(result.Success);
            Assert.AreEqual("tier_locked", result.ReasonCode);
            Assert.AreEqual(1, _venue.Rooms.Count);
        }

        [Test]
        public void OpenRoom_RoomLimitReached()
        {
            BuildVenueService.TryOpenRoom(_state, _venue, "bar_room", _catalog);
            BuildVenueService.TryOpenRoom(_state, _venue, "toilet_room", _catalog);
            Assert.AreEqual(3, _venue.Rooms.Count);

            BuildOperationResult third = BuildVenueService.TryOpenRoom(_state, _venue, "front_paravan", _catalog);
            Assert.IsFalse(third.Success);
            Assert.AreEqual("room_limit_reached", third.ReasonCode);
        }

        [Test]
        public void OpenRoom_NotAllowedDefinitionFails()
        {
            VenueDefinitionData venueDef = Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor");
            venueDef.AllowedRoomDefinitionIds.Add("bar_room");

            BuildOperationResult result = BuildVenueService.TryOpenRoom(_state, _venue, "toilet_room", _catalog);

            Assert.IsFalse(result.Success);
            Assert.AreEqual("room_not_allowed", result.ReasonCode);
        }

        [Test]
        public void Renovation_WallRepairCosts300AndAddsComfort()
        {
            int cashBefore = _state.Resources.Cash;
            BuildOperationResult result = BuildVenueService.TryCompleteRenovation(_state, _venue, null,
                "wall_repair", _catalog);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(300, result.CashCharged);
            Assert.AreEqual(cashBefore - 300, _state.Resources.Cash);
            Assert.AreEqual(5, _venue.Metrics.Comfort);
            Assert.AreEqual(1, _state.Career.TotalRenovationsDone);
        }

        [Test]
        public void Renovation_AlreadyCompletedFailsWithoutCharge()
        {
            BuildVenueService.TryCompleteRenovation(_state, _venue, null, "flooring", _catalog);
            int cashBefore = _state.Resources.Cash;

            BuildOperationResult again = BuildVenueService.TryCompleteRenovation(_state, _venue, null,
                "flooring", _catalog);

            Assert.IsFalse(again.Success);
            Assert.AreEqual("already_completed", again.ReasonCode);
            Assert.AreEqual(cashBefore, _state.Resources.Cash);
            Assert.AreEqual(4, _venue.Metrics.Attraction);
        }

        [Test]
        public void Renovation_InsufficientCashLeavesStateUntouched()
        {
            _venue.CompletedRenovationIds = null;
            _state.Resources.Cash = 100;

            BuildOperationResult result = BuildVenueService.TryCompleteRenovation(_state, _venue, null,
                "wall_repair", _catalog);

            Assert.IsFalse(result.Success);
            Assert.AreEqual("insufficient_cash", result.ReasonCode);
            Assert.AreEqual(100, _state.Resources.Cash);
            Assert.IsNull(_venue.CompletedRenovationIds);
        }

        [Test]
        public void Renovation_ElectricalSetsMirrorAndLiftsMachineLimit()
        {
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 0, 0, 0, _catalog);
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 1, 0, 0, _catalog);
            BuildOperationResult third = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 2, 0, 0, _catalog);
            Assert.IsFalse(third.Success);
            Assert.AreEqual("power_limit_exceeded", third.ReasonCode);

            BuildOperationResult renovation = BuildVenueService.TryCompleteRenovation(_state, _venue, null,
                "electrical", _catalog);
            Assert.IsTrue(renovation.Success);
            Assert.AreEqual(600, renovation.CashCharged);
            Assert.IsTrue(_venue.ElectricalInstalled);

            BuildOperationResult after = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 2, 0, 0, _catalog);
            Assert.IsTrue(after.Success);
        }

        [Test]
        public void Renovation_PlumbingSetsMirror()
        {
            BuildOperationResult result = BuildVenueService.TryCompleteRenovation(_state, _venue, null,
                "plumbing", _catalog);
            Assert.IsTrue(result.Success);
            Assert.AreEqual(500, result.CashCharged);
            Assert.IsTrue(_venue.PlumbingInstalled);
        }

        [Test]
        public void Renovation_PaintIsRoomScoped()
        {
            BuildOperationResult result = BuildVenueService.TryCompleteRenovation(_state, _venue, _room,
                "paint_and_signage", _catalog);

            Assert.IsTrue(result.Success);
            Assert.AreEqual(200, result.CashCharged);
            Assert.IsTrue(_room.CompletedRenovationIds.Contains("paint_and_signage"));
            Assert.IsFalse(_venue.CompletedRenovationIds.Contains("paint_and_signage"));
        }

        [Test]
        public void Trash_InitialPilesBlockCellsAndCleanupOpensThem()
        {
            var catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 100000);
            VenueInstanceState venue = state.Venues[0];
            RoomInstanceState room = venue.Rooms[0];
            Assert.AreEqual(2, room.BlockedCells.Count);

            BuildOperationResult blocked = BuildVenueService.TryBuyAndPlace(state, venue, room,
                "slot_machine", ItemQuality.Standard, 0, 0, 0, catalog);
            Assert.IsFalse(blocked.Success);
            Assert.AreEqual("blocked_by_trash", blocked.ReasonCode);

            int cashBefore = state.Resources.Cash;
            BuildOperationResult cleaned = BuildVenueService.TryCleanTrashPile(state, venue, room, 0, 0, catalog);
            Assert.IsTrue(cleaned.Success);
            Assert.AreEqual(0, cleaned.CashCharged);
            Assert.AreEqual(cashBefore, state.Resources.Cash);
            Assert.AreEqual(1, room.BlockedCells.Count);

            BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(state, venue, room,
                "slot_machine", ItemQuality.Standard, 0, 0, 0, catalog);
            Assert.IsTrue(placed.Success);
        }

        [Test]
        public void Trash_AllInitialPiles_AreInsideGridAndCleanable()
        {
            var catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 100000);
            VenueInstanceState venue = state.Venues[0];
            RoomInstanceState room = venue.Rooms[0];
            int initialPiles = room.BlockedCells.Count;
            Assert.AreEqual(2, initialPiles);
            var seen = new HashSet<long>();
            for (int i = 0; i < initialPiles; i++)
            {
                GridCellState cell = room.BlockedCells[i];
                Assert.GreaterOrEqual(cell.X, 0);
                Assert.GreaterOrEqual(cell.Y, 0);
                Assert.Less(cell.X, room.GridWidth);
                Assert.Less(cell.Y, room.GridHeight);
                long key = ((long)cell.X << 32) ^ (uint)cell.Y;
                Assert.IsTrue(seen.Add(key), "ayni hucrede iki yigin olmamali");
            }

            int cashBefore = state.Resources.Cash;
            int cleaned = 0;
            while (room.BlockedCells.Count > 0)
            {
                GridCellState next = room.BlockedCells[0];
                BuildOperationResult result = BuildVenueService.TryCleanTrashPile(
                    state, venue, room, next.X, next.Y, catalog);
                Assert.IsTrue(result.Success, "yigin temizlenebilmeli: (" + next.X + "," + next.Y + ")");
                Assert.AreEqual(0, result.CashCharged);
                cleaned++;
            }

            Assert.AreEqual(initialPiles, cleaned);
            Assert.AreEqual(0, room.BlockedCells.Count);
            Assert.AreEqual(cashBefore, state.Resources.Cash);
            BuildOperationResult extra = BuildVenueService.TryCleanTrashPile(state, venue, room, 0, 0, catalog);
            Assert.IsFalse(extra.Success);
            Assert.AreEqual("trash_not_found", extra.ReasonCode);
        }

        [Test]
        public void Trash_CleanupWithZeroCashSucceedsAndLeavesCashUnchanged()
        {
            var catalog = Wp4TestData.MakeCatalog();
            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 0);
            VenueInstanceState venue = state.Venues[0];
            RoomInstanceState room = venue.Rooms[0];
            Assert.AreEqual(0, state.Resources.Cash);
            Assert.Greater(room.BlockedCells.Count, 0);

            GridCellState cell = room.BlockedCells[0];
            BuildOperationResult direct = BuildVenueService.TryCleanTrashPile(
                state, venue, room, cell.X, cell.Y, catalog);
            Assert.IsTrue(direct.Success);
            Assert.AreEqual("", direct.ReasonCode);
            Assert.AreEqual(0, direct.CashCharged);
            Assert.AreEqual(0, state.Resources.Cash);

            int remaining = room.BlockedCells.Count;
            Assert.Greater(remaining, 0);
            BuildOperationResult viaRenovation = BuildVenueService.TryCompleteRenovation(
                state, venue, room, "trash_cleanup", catalog);
            Assert.IsTrue(viaRenovation.Success);
            Assert.AreEqual("", viaRenovation.ReasonCode);
            Assert.AreEqual(0, viaRenovation.CashCharged);
            Assert.AreEqual(0, state.Resources.Cash);
            Assert.AreEqual(remaining - 1, room.BlockedCells.Count);
        }

        [Test]
        public void Trash_CleanMissingCellFails()
        {
            _room.BlockedCells.Add(new GridCellState { X = 4, Y = 3 });
            int cashBefore = _state.Resources.Cash;
            BuildOperationResult result = BuildVenueService.TryCleanTrashPile(_state, _venue, _room, 0, 0, _catalog);
            Assert.IsFalse(result.Success);
            Assert.AreEqual("trash_not_found", result.ReasonCode);
            Assert.AreEqual(cashBefore, _state.Resources.Cash);
        }
    }
}
