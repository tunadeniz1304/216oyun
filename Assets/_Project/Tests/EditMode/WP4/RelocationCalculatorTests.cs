using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP4
{
    [TestFixture]
    public class RelocationCalculatorTests
    {
        private Wp4FakeCatalog _catalog;
        private RelocationCalculator _calculator;

        [SetUp]
        public void SetUp()
        {
            _catalog = Wp4TestData.MakeCatalog();
            _calculator = new RelocationCalculator(_catalog);
        }

        [Test]
        public void CanRelocate_WithoutVenue_HasNoCityMapGate()
        {
            // D-29: $500 / bayrak kilidi kalkti; mekan oncesi durumda harita acik.
            GameState low = Wp4TestData.MakePreVenueState(499);
            string reason;
            Assert.IsTrue(_calculator.CanRelocate(low,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor"), out reason), reason);
            Assert.AreNotEqual("city_map_locked", reason);

            GameState cashUnlocked = Wp4TestData.MakePreVenueState(500);
            Assert.IsTrue(_calculator.CanRelocate(cashUnlocked,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor"), out reason));

            GameState flagUnlocked = Wp4TestData.MakePreVenueState(0);
            Assert.IsTrue(_calculator.CanRelocate(flagUnlocked,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor"), out reason));
        }

        [Test]
        public void CanRelocate_TierSkipIsRejected()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 100000);
            string reason;

            Assert.IsFalse(_calculator.CanRelocate(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier3_seaside"), out reason));
            Assert.AreEqual("tier_skip", reason);

            Assert.IsFalse(_calculator.CanRelocate(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor"), out reason));
            Assert.AreEqual("already_owned", reason);

            Assert.IsTrue(_calculator.CanRelocate(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier2_market"), out reason));
        }

        [Test]
        public void SaleValue_EarlyTierIsSixtyPercent()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 0);
            VenueInstanceState oldVenue = state.Venues[0];
            int sale = _calculator.CalculateSaleValue(oldVenue,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor"), _catalog.Balance);
            Assert.AreEqual(900, sale);
        }

        [Test]
        public void SaleValue_LateTierUsesLateRatio()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier2_market", 0);
            VenueInstanceState oldVenue = state.Venues[0];
            int sale = _calculator.CalculateSaleValue(oldVenue,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier2_market"), _catalog.Balance);
            Assert.AreEqual(3600, sale);
        }

        [Test]
        public void TransportCost_IsTenPercentOfItemValue()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 0);
            VenueInstanceState venue = state.Venues[0];
            venue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("slot_machine", 0, 1, 0, 1, 1));
            venue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("hilo_table", 2, 1, 0, 2, 1));

            // (800 + 400) x %10 = 120.
            Assert.AreEqual(120, _calculator.CalculateTransportCost(state, _catalog.Balance));
        }

        [Test]
        public void ShouldKeepPassive_EarlyTierAlwaysSells()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 0);
            state.Venues[0].ManagerStaffId = "manager_1";
            Assert.IsFalse(_calculator.ShouldKeepAsPassive(state.Venues[0],
                Wp4TestData.GetVenueDef(_catalog, "venue_tier2_market")));
        }

        [Test]
        public void ShouldKeepPassive_LateTierWithManagerKeepsVenue()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier2_market", 0);
            VenueInstanceState venue = state.Venues[0];
            Assert.IsFalse(_calculator.ShouldKeepAsPassive(venue,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier3_seaside")));

            venue.ManagerStaffId = "manager_1";
            Assert.IsTrue(_calculator.ShouldKeepAsPassive(venue,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier3_seaside")));
        }

        [Test]
        public void Execute_FirstPurchaseCreatesActiveVenue()
        {
            GameState state = Wp4TestData.MakePreVenueState(2000);
            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor"),
                RelocationItemHandling.TransportItems, _catalog, out result);

            Assert.IsTrue(ok);
            Assert.AreEqual(500, state.Resources.Cash);
            Assert.AreEqual(NightMode.Venue, state.CurrentMode);
            Assert.AreEqual(Neighborhood.Harbor, state.CurrentNeighborhood);
            Assert.AreEqual(1, state.Venues.Count);
            Assert.AreEqual(VenueStatus.Active, state.Venues[0].Status);
            Assert.AreEqual(2, state.Venues[0].Rooms[0].BlockedCells.Count);
        }

        [Test]
        public void Execute_FirstPurchaseWithoutCashFailsWithoutMutation()
        {
            GameState state = Wp4TestData.MakePreVenueState(499);
            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor"),
                RelocationItemHandling.TransportItems, _catalog, out result);

            Assert.IsFalse(ok);
            Assert.AreNotEqual("city_map_locked", result.ReasonCode, "D-29: harita kilidi yok");
            Assert.IsNotEmpty(result.ReasonCode);
            Assert.AreEqual(0, state.Venues.Count);
            Assert.AreEqual(499, state.Resources.Cash);
        }

        [Test]
        public void Execute_FirstPurchaseByCashThresholdWithoutFlagSucceeds()
        {
            // Duman testi senaryosu (BUG-03): nakit $3,200, bayrak henuz yok
            // (mekan oncesi durum; D-29 ile harita kilidi yok).
            GameState state = Wp4TestData.MakePreVenueState(3200);
            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor"),
                RelocationItemHandling.TransportItems, _catalog, out result);

            Assert.IsTrue(ok, result.ReasonCode);
            Assert.AreEqual(1700, state.Resources.Cash);
            Assert.AreEqual(1, state.Venues.Count);
            Assert.AreEqual(VenueStatus.Active, state.Venues[0].Status);
            Assert.AreEqual(state.Venues[0].InstanceId, state.ActiveVenueInstanceId);
        }

        [Test]
        public void Execute_FirstPurchaseThenPlaceItem_ChargesCashAndRejectsOverlap()
        {
            // BUG-03 -> BUG-04 zinciri: alim sonrasi ilk odaya esya yerlesir,
            // nakit duser; ayni hucreye ikinci deneme ucretsiz reddedilir.
            GameState state = Wp4TestData.MakePreVenueState(3200);
            RelocationExecutionResult buy;
            Assert.IsTrue(_calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier1_harbor"),
                RelocationItemHandling.TransportItems, _catalog, out buy), buy.ReasonCode);

            VenueInstanceState venue = RelocationCalculator.FindActiveVenue(state);
            RoomInstanceState room = venue.Rooms[0];
            // Ilk iki hucre cop: Hi-Lo (2x1) (2,0)'dan yerlesir, $400 duser.
            BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(state, venue, room,
                "hilo_table", ItemQuality.Standard, 2, 0, 0, _catalog);
            Assert.IsTrue(placed.Success, placed.ReasonCode);
            Assert.AreEqual(400, placed.CashCharged);
            Assert.AreEqual(1300, state.Resources.Cash);
            Assert.AreEqual(1, room.Placements.Count);
            Assert.AreEqual(4, venue.Metrics.Capacity);

            BuildOperationResult overlap = BuildVenueService.TryBuyAndPlace(state, venue, room,
                "hilo_table", ItemQuality.Standard, 2, 0, 0, _catalog);
            Assert.IsFalse(overlap.Success);
            Assert.AreEqual("overlap", overlap.ReasonCode);
            Assert.AreEqual(1300, state.Resources.Cash);
            Assert.AreEqual(1, room.Placements.Count);
        }

        [Test]
        public void Execute_EarlyRelocationSellsOldVenueAtSixtyPercentAndTransportsItems()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 10000);
            state.Resources.Heat = 20f;
            VenueInstanceState oldVenue = state.Venues[0];
            oldVenue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("slot_machine", 0, 1, 0, 1, 1));
            oldVenue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("hilo_table", 2, 1, 0, 2, 1));
            var staff = new StaffMemberState
            {
                StaffId = "dealer_1", Morale = 70, AssignedVenueInstanceId = oldVenue.InstanceId
            };
            state.Staff.Add(staff);

            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier2_market"),
                RelocationItemHandling.TransportItems, _catalog, out result);

            Assert.IsTrue(ok);
            Assert.AreEqual(900, result.SaleValue);
            Assert.AreEqual(120, result.TransportCost);
            // 10000 + 900 - 6000 - 120
            Assert.AreEqual(4780, state.Resources.Cash);
            Assert.AreEqual(10f, state.Resources.Heat, 0.001f);
            Assert.AreEqual(VenueStatus.Sold, oldVenue.Status);
            Assert.AreEqual(900, oldVenue.SoldPrice);

            VenueInstanceState newVenue = RelocationCalculator.FindActiveVenue(state);
            Assert.IsNotNull(newVenue);
            Assert.AreEqual(VenueTier.Tier2, newVenue.Tier);
            int movedCount = 0;
            foreach (RoomInstanceState room in newVenue.Rooms)
            {
                movedCount += room.Placements.Count;
            }

            Assert.AreEqual(2, movedCount);
            Assert.AreEqual(newVenue.InstanceId, staff.AssignedVenueInstanceId);
            Assert.AreEqual(60, staff.Morale);
        }

        [Test]
        public void Execute_SellItemsCreditsHalfOfItemValue()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 10000);
            VenueInstanceState oldVenue = state.Venues[0];
            oldVenue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("slot_machine", 0, 1, 0, 1, 1));
            oldVenue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("hilo_table", 2, 1, 0, 2, 1));

            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier2_market"),
                RelocationItemHandling.SellItems, _catalog, out result);

            Assert.IsTrue(ok);
            // Satış geliri: 400 + 200.
            Assert.AreEqual(600, result.ItemSaleProceeds);
            Assert.AreEqual(0, result.TransportCost);
            // 10000 + 900 + 600 - 6000
            Assert.AreEqual(5500, state.Resources.Cash);

            VenueInstanceState newVenue = RelocationCalculator.FindActiveVenue(state);
            int movedCount = 0;
            foreach (RoomInstanceState room in newVenue.Rooms)
            {
                movedCount += room.Placements.Count;
            }

            Assert.AreEqual(0, movedCount);
        }

        [Test]
        public void Execute_LateRelocationWithManagerKeepsOldVenuePassive()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier2_market", 20000);
            VenueInstanceState oldVenue = state.Venues[0];
            oldVenue.ManagerStaffId = "manager_1";
            oldVenue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("slot_machine", 0, 1, 0, 1, 1));
            var manager = new StaffMemberState
            {
                StaffId = "manager_1", RoleKind = StaffRoleKind.Manager, Morale = 80,
                AssignedVenueInstanceId = oldVenue.InstanceId
            };
            state.Staff.Add(manager);

            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier3_seaside"),
                RelocationItemHandling.TransportItems, _catalog, out result);

            Assert.IsTrue(ok);
            Assert.IsTrue(result.OldVenueKeptAsPassive);
            Assert.AreEqual(0, result.SaleValue);
            Assert.AreEqual(5000, state.Resources.Cash);
            Assert.AreEqual(VenueStatus.Passive, oldVenue.Status);
            // Eşyalar pasif mekânda kalır, müdür ataması bozulmaz.
            Assert.AreEqual(1, oldVenue.Rooms[0].Placements.Count);
            Assert.AreEqual(oldVenue.InstanceId, manager.AssignedVenueInstanceId);
        }

        [Test]
        public void Execute_LatePassiveRelocationClearsDepartedDealerPlacementLink()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier2_market", 20000);
            VenueInstanceState oldVenue = state.Venues[0];
            oldVenue.ManagerStaffId = "manager_1";
            ItemPlacementState placement = Wp4TestData.MakePlacement("slot_machine", 0, 1, 0, 1, 1);
            placement.AssignedDealerStaffId = "dealer_1";
            oldVenue.Rooms[0].Placements.Add(placement);
            var dealer = new StaffMemberState
            {
                StaffId = "dealer_1", Morale = 80,
                AssignedVenueInstanceId = oldVenue.InstanceId,
                AssignedPlacementId = placement.PlacementId
            };
            state.Staff.Add(dealer);

            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier3_seaside"),
                RelocationItemHandling.TransportItems, _catalog, out result);

            Assert.IsTrue(ok);
            Assert.IsTrue(result.OldVenueKeptAsPassive);
            VenueInstanceState newVenue = RelocationCalculator.FindActiveVenue(state);
            Assert.AreEqual(newVenue.InstanceId, dealer.AssignedVenueInstanceId);
            Assert.AreEqual("", dealer.AssignedPlacementId);
            Assert.AreEqual("", placement.AssignedDealerStaffId);
            Assert.AreEqual(VenueStatus.Passive, oldVenue.Status);
            Assert.AreEqual(1, oldVenue.Rooms[0].Placements.Count);
        }

        [Test]
        public void Execute_LateRelocationWithoutManagerSellsOldVenue()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier2_market", 20000);
            VenueInstanceState oldVenue = state.Venues[0];

            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier3_seaside"),
                RelocationItemHandling.TransportItems, _catalog, out result);

            Assert.IsTrue(ok);
            Assert.IsFalse(result.OldVenueKeptAsPassive);
            Assert.AreEqual(3600, result.SaleValue);
            Assert.AreEqual(VenueStatus.Sold, oldVenue.Status);
        }

        [Test]
        public void Execute_InsufficientNetCashFailsWithoutMutation()
        {
            GameState state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 100);
            VenueInstanceState oldVenue = state.Venues[0];

            RelocationExecutionResult result;
            bool ok = _calculator.ExecuteRelocation(state,
                Wp4TestData.GetVenueDef(_catalog, "venue_tier2_market"),
                RelocationItemHandling.TransportItems, _catalog, out result);

            Assert.IsFalse(ok);
            Assert.AreEqual("insufficient_cash", result.ReasonCode);
            Assert.AreEqual(100, state.Resources.Cash);
            Assert.AreEqual(1, state.Venues.Count);
            Assert.AreEqual(VenueStatus.Active, oldVenue.Status);
        }

        [Test]
        public void Execute_ItemsDoNotFitFailsWithoutMutation()
        {
            var catalog = Wp4TestData.MakeCatalog();
            catalog.RoomsList.Insert(0, new RoomDefinitionData
            {
                Id = "tiny_main_hall", DisplayNameEn = "Tiny Hall", Kind = RoomKind.MainHall,
                InstallCost = 0, NightlyRentIncrease = 0, GridWidth = 1, GridHeight = 1,
                MinTier = 1, Wave = 1
            });
            // Tier2 yalnızca tek küçük odayla gelsin: 2x2 rulet sığmaz.
            VenueDefinitionData tier2 = Wp4TestData.GetVenueDef(catalog, "venue_tier2_market");
            tier2.InitialRoomKinds = new List<RoomKind> { RoomKind.MainHall };

            GameState state = Wp4TestData.MakeStateWithVenue(catalog, "venue_tier1_harbor", 100000);
            VenueInstanceState oldVenue = state.Venues[0];
            oldVenue.Rooms[0].GridWidth = 6;
            oldVenue.Rooms[0].GridHeight = 4;
            oldVenue.Rooms[0].Placements.Add(Wp4TestData.MakePlacement("roulette_table", 0, 1, 0, 2, 2));

            var calculator = new RelocationCalculator(catalog);
            RelocationExecutionResult result;
            bool ok = calculator.ExecuteRelocation(state, tier2,
                RelocationItemHandling.TransportItems, catalog, out result);

            Assert.IsFalse(ok);
            Assert.AreEqual("items_do_not_fit", result.ReasonCode);
            Assert.AreEqual(1, state.Venues.Count);
            Assert.AreEqual(VenueStatus.Active, oldVenue.Status);
        }
    }
}
