using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using HouseEdge.Tests.WP4;

namespace HouseEdge.Tests.W2C
{
    [TestFixture]
    public class RelocationPreviewTests
    {
        private Wp4FakeCatalog _catalog;
        private RelocationCalculator _calculator;

        [SetUp]
        public void SetUp()
        {
            _catalog = Wp4TestData.MakeCatalog();
            _calculator = new RelocationCalculator(_catalog);
        }

        private static RelocationOptions MoveOptions(OldVenueDisposition disposition)
        {
            var options = new RelocationOptions();
            options.ItemHandling = RelocationItemHandling.TransportItems;
            options.OldVenueDisposition = disposition;
            options.SellUnfittingItems = true;
            return options;
        }

        [Test]
        public void Preview_EarlyRelocation_ShowsPriceSaleTransportRentAndBackground()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 10000);
            VenueInstanceState oldVenue = state.Venues[0];
            oldVenue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("slot_machine", 0, 1, 0, 1, 1));
            oldVenue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("hilo_table", 2, 1, 0, 2, 1));

            RelocationPreview preview = _calculator.BuildPreview(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier2_market"), MoveOptions(OldVenueDisposition.Auto), _catalog);

            Assert.IsTrue(preview.CanRelocate, preview.ReasonCode);
            Assert.AreEqual(6000, preview.PurchasePrice);
            Assert.AreEqual(900, preview.SaleValue);
            Assert.AreEqual(120, preview.NewBaseRentPerNight);
            Assert.AreEqual("bgd_tier2_room_worn", preview.BackgroundSpriteKey);
            Assert.IsFalse(preview.PassiveEligible);
            Assert.IsFalse(preview.WillKeepPassive);
            Assert.AreEqual(120, preview.TransportCost);
            Assert.AreEqual(2, preview.ItemsToMove);
            Assert.AreEqual(0, preview.ItemsToSell);
            Assert.AreEqual(4780, preview.CashAfter);
            // Önizleme durumu değiştirmez.
            Assert.AreEqual(10000, state.Resources.Cash);
            Assert.AreEqual(1, state.Venues.Count);

            string body = CityMapPanel.FormatPreviewBody(preview, state);
            StringAssert.Contains("rent $120/night", body);
            StringAssert.Contains("Old venue sold", body);
        }

        [Test]
        public void Preview_UnfittingItems_AreCountedAsSold()
        {
            var catalog = Wp4TestData.MakeCatalog();
            catalog.RoomsList.Insert(0, new RoomDefinitionData
            {
                Id = "tiny_main_hall", DisplayNameEn = "Tiny Hall", Kind = RoomKind.MainHall,
                InstallCost = 0, NightlyRentIncrease = 0, GridWidth = 1, GridHeight = 1,
                MinTier = 1, Wave = 1
            });
            VenueDefinitionData tier2 = Wp4TestData.GetVenueDef(catalog, "venue_tier2_market");
            tier2.InitialRoomKinds = new List<RoomKind> { RoomKind.MainHall };

            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 100000);
            VenueInstanceState oldVenue = state.Venues[0];
            oldVenue.Rooms[0].GridWidth = 6;
            oldVenue.Rooms[0].GridHeight = 4;
            oldVenue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("roulette_table", 0, 1, 0, 2, 2));

            var calculator = new RelocationCalculator(catalog);
            RelocationPreview preview = calculator.BuildPreview(state, tier2, MoveOptions(OldVenueDisposition.Auto), catalog);

            Assert.IsTrue(preview.CanRelocate, preview.ReasonCode);
            Assert.AreEqual(0, preview.ItemsToMove);
            Assert.AreEqual(1, preview.ItemsToSell);
            Assert.AreEqual(1500, preview.ItemSaleProceeds);
            Assert.AreEqual(0, preview.TransportCost);
        }

        [Test]
        public void Preview_LateWithManager_PassiveEligibleAndSellChoice()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier2_market", 20000);
            state.Venues[0].ManagerStaffId = "manager_1";
            VenueDefinitionData tier3 = Wp4TestData.GetVenueDef(_catalog, "venue_tier3_seaside");

            RelocationPreview auto = _calculator.BuildPreview(state, tier3, MoveOptions(OldVenueDisposition.Auto), _catalog);
            Assert.IsTrue(auto.PassiveEligible);
            Assert.IsTrue(auto.WillKeepPassive);
            Assert.AreEqual(0, auto.SaleValue);
            Assert.AreEqual("bgd_tier3_room_luxury", auto.BackgroundSpriteKey);

            RelocationPreview sell = _calculator.BuildPreview(state, tier3, MoveOptions(OldVenueDisposition.Sell), _catalog);
            Assert.IsTrue(sell.PassiveEligible);
            Assert.IsFalse(sell.WillKeepPassive);
            Assert.AreEqual(3600, sell.SaleValue);
        }

        [Test]
        public void Execute_OptionsSellUnfittingItems_SellsWhatDoesNotFit()
        {
            var catalog = Wp4TestData.MakeCatalog();
            catalog.RoomsList.Insert(0, new RoomDefinitionData
            {
                Id = "tiny_main_hall", DisplayNameEn = "Tiny Hall", Kind = RoomKind.MainHall,
                InstallCost = 0, NightlyRentIncrease = 0, GridWidth = 1, GridHeight = 1,
                MinTier = 1, Wave = 1
            });
            VenueDefinitionData tier2 = Wp4TestData.GetVenueDef(catalog, "venue_tier2_market");
            tier2.InitialRoomKinds = new List<RoomKind> { RoomKind.MainHall };

            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 100000);
            VenueInstanceState oldVenue = state.Venues[0];
            oldVenue.Rooms[0].GridWidth = 6;
            oldVenue.Rooms[0].GridHeight = 4;
            oldVenue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("roulette_table", 0, 1, 0, 2, 2));

            var calculator = new RelocationCalculator(catalog);
            RelocationExecutionResult result;
            bool ok = calculator.ExecuteRelocation(state, tier2, MoveOptions(OldVenueDisposition.Auto), catalog, out result);

            Assert.IsTrue(ok, result.ReasonCode);
            Assert.AreEqual(1500, result.ItemSaleProceeds);
            Assert.AreEqual(0, result.MovedItemCount);
            Assert.AreEqual(1, result.SoldItemCount);
            Assert.AreEqual(96400, state.Resources.Cash);
            Assert.AreEqual(VenueStatus.Sold, oldVenue.Status);
            VenueInstanceState newVenue = RelocationCalculator.FindActiveVenue(state);
            Assert.IsNotNull(newVenue);
            int movedCount = 0;
            foreach (RoomInstanceState room in newVenue.Rooms) movedCount += room.Placements.Count;
            Assert.AreEqual(0, movedCount);
        }

        [Test]
        public void Execute_ExplicitSellWithManager_SellsOldVenueAndManagerFollows()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier2_market", 20000);
            VenueInstanceState oldVenue = state.Venues[0];
            oldVenue.ManagerStaffId = "manager_1";
            var manager = new StaffMemberState
            {
                StaffId = "manager_1", RoleKind = StaffRoleKind.Manager, Morale = 80,
                AssignedVenueInstanceId = oldVenue.InstanceId
            };
            state.Staff.Add(manager);

            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier3_seaside"),
                MoveOptions(OldVenueDisposition.Sell), _catalog, out result);

            Assert.IsTrue(ok, result.ReasonCode);
            Assert.IsFalse(result.OldVenueKeptAsPassive);
            Assert.AreEqual(3600, result.SaleValue);
            Assert.AreEqual(VenueStatus.Sold, oldVenue.Status);
            VenueInstanceState newVenue = RelocationCalculator.FindActiveVenue(state);
            Assert.AreEqual(newVenue.InstanceId, manager.AssignedVenueInstanceId);
        }

        [Test]
        public void Execute_KeepPassiveWithoutManager_FailsWithoutMutation()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier2_market", 20000);
            VenueInstanceState oldVenue = state.Venues[0];

            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier3_seaside"),
                MoveOptions(OldVenueDisposition.KeepPassive), _catalog, out result);

            Assert.IsFalse(ok);
            Assert.AreEqual("passive_not_eligible", result.ReasonCode);
            Assert.AreEqual(20000, state.Resources.Cash);
            Assert.AreEqual(1, state.Venues.Count);
            Assert.AreEqual(VenueStatus.Active, oldVenue.Status);
        }
    }
}
