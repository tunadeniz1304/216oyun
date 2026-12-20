using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.WP4
{
    /// <summary>
    /// H-25 (hayalet geçerliliği, döndürme footprint'i, kalite/satış, hücre
    /// bulma) ve H-20 (hazır-oluş listesi, bu gece tahmini, basamak rozeti)
    /// saf mantık testleri. Denetleyicinin fare yolu Unity içinde sınanır;
    /// buradaki hesapların tamamı MonoBehaviour örneği gerektirmez.
    /// </summary>
    [TestFixture]
    public class PlacementPlanTests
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

        private ItemDefinitionData Item(string id)
        {
            ItemDefinitionData def;
            _catalog.TryGetItem(id, out def);
            return def;
        }

        private StaffMemberState AddDealer(string id, int wage, int skill)
        {
            var dealer = new StaffMemberState
            {
                StaffId = id,
                RoleKind = StaffRoleKind.Dealer,
                DisplayName = "Dealer " + id,
                WagePerNight = wage,
                Skill = skill,
                AssignedVenueInstanceId = _venue.InstanceId,
            };
            _state.Staff.Add(dealer);
            return dealer;
        }

        // --- H-25 hayalet geçerliliği ---

        [Test]
        public void Ghost_ValidCell_IsValidWithPrice()
        {
            PlacementGhostPreview ghost = PlacementLogic.EvaluateGhost(
                _state, _venue, _room, Item("hilo_table"), ItemQuality.Standard, 0, 0, 0, "", _catalog);
            Assert.IsTrue(ghost.IsValid, ghost.ReasonCode);
            Assert.AreEqual(2, ghost.WidthCells);
            Assert.AreEqual(1, ghost.HeightCells);
            Assert.AreEqual(400, ghost.Price);
        }

        [Test]
        public void Ghost_OverlapAndTrash_AreInvalid()
        {
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 0, 0, 0, _catalog);

            PlacementGhostPreview overlap = PlacementLogic.EvaluateGhost(
                _state, _venue, _room, Item("slot_machine"), ItemQuality.Standard, 0, 0, 0, "", _catalog);
            Assert.IsFalse(overlap.IsValid);
            Assert.AreEqual("overlap", overlap.ReasonCode);

            _room.BlockedCells.Add(new GridCellState { X = 3, Y = 2 });
            PlacementGhostPreview trash = PlacementLogic.EvaluateGhost(
                _state, _venue, _room, Item("slot_machine"), ItemQuality.Standard, 3, 2, 0, "", _catalog);
            Assert.IsFalse(trash.IsValid);
            Assert.AreEqual("blocked_by_trash", trash.ReasonCode);
        }

        [Test]
        public void Ghost_OutOfBoundsAndTierLocked_AreInvalid()
        {
            PlacementGhostPreview outside = PlacementLogic.EvaluateGhost(
                _state, _venue, _room, Item("roulette_table"), ItemQuality.Standard, 5, 3, 0, "", _catalog);
            Assert.IsFalse(outside.IsValid);
            Assert.AreEqual("out_of_bounds", outside.ReasonCode);

            PlacementGhostPreview locked = PlacementLogic.EvaluateGhost(
                _state, _venue, _room, Item("video_poker_machine"), ItemQuality.Standard, 0, 0, 0, "", _catalog);
            Assert.IsFalse(locked.IsValid);
            Assert.AreEqual("tier_locked", locked.ReasonCode);
            Assert.IsTrue(PlacementLogic.IsTierLocked(Item("video_poker_machine"), (int)_venue.Tier));
        }

        [Test]
        public void Ghost_MovingOwnPlacement_DoesNotSelfCollide()
        {
            BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 0, 0, 0, _catalog);
            PlacementGhostPreview ghost = PlacementLogic.EvaluateGhost(
                _state, _venue, _room, Item("slot_machine"), ItemQuality.Standard, 0, 0, 0,
                placed.PlacementId, _catalog);
            Assert.IsTrue(ghost.IsValid, ghost.ReasonCode);
        }

        // --- H-25 döndürme footprint'i (D-25) ---

        [Test]
        public void Rotation_SwapsFootprintAndGhostValidityAtEdge()
        {
            // Hi-Lo 2x1: rotasyon 0'da (5,0) sınır dışı; rotasyon 1'de 1x2 geçerli.
            PlacementGhostPreview flat = PlacementLogic.EvaluateGhost(
                _state, _venue, _room, Item("hilo_table"), ItemQuality.Standard, 5, 0, 0, "", _catalog);
            Assert.IsFalse(flat.IsValid);
            Assert.AreEqual(2, flat.WidthCells);
            Assert.AreEqual(1, flat.HeightCells);

            PlacementGhostPreview turned = PlacementLogic.EvaluateGhost(
                _state, _venue, _room, Item("hilo_table"), ItemQuality.Standard, 5, 0, 1, "", _catalog);
            Assert.IsTrue(turned.IsValid, turned.ReasonCode);
            Assert.AreEqual(1, turned.WidthCells);
            Assert.AreEqual(2, turned.HeightCells);

            Assert.AreEqual(1, PlacementLogic.NextRotationQuarterTurns(0));
            Assert.AreEqual(0, PlacementLogic.NextRotationQuarterTurns(3));
            Assert.AreEqual(1, PlacementLogic.NextRotationQuarterTurns(4));
        }

        [Test]
        public void Rotation_D25MirrorMapping()
        {
            // D-25: 0/180 = "A", 90/270 = "A" flipX (ItemPlacementView).
            Assert.IsFalse(ItemPlacementView.IsMirroredQuarterTurn(0));
            Assert.IsTrue(ItemPlacementView.IsMirroredQuarterTurn(1));
            Assert.IsFalse(ItemPlacementView.IsMirroredQuarterTurn(2));
            Assert.IsTrue(ItemPlacementView.IsMirroredQuarterTurn(3));
        }

        // --- H-25 kalite, fiyat, satış ---

        [Test]
        public void Quality_CycleAndPrices()
        {
            Assert.AreEqual(ItemQuality.Standard, PlacementLogic.NextQuality(ItemQuality.Cheap));
            Assert.AreEqual(ItemQuality.Luxury, PlacementLogic.NextQuality(ItemQuality.Standard));
            Assert.AreEqual(ItemQuality.Cheap, PlacementLogic.NextQuality(ItemQuality.Luxury));

            ItemDefinitionData hilo = Item("hilo_table");
            Assert.AreEqual(240, PlacementLogic.PriceFor(hilo, ItemQuality.Cheap, _catalog.Balance));
            Assert.AreEqual(400, PlacementLogic.PriceFor(hilo, ItemQuality.Standard, _catalog.Balance));
            Assert.AreEqual(800, PlacementLogic.PriceFor(hilo, ItemQuality.Luxury, _catalog.Balance));
            Assert.AreEqual("$240/$400/$800", PlacementLogic.FormatQualityPrices(hilo, _catalog.Balance));
        }

        [Test]
        public void SellValue_IsHalfOfQualityAdjustedValue()
        {
            ItemPlacementState placement = Wp4TestData.MakePlacement("slot_machine", 0, 0, 0, 1, 1);
            placement.Quality = ItemQuality.Luxury;
            // Lüks slot $1.600 değerinde; %50 satış = $800.
            Assert.AreEqual(800, PlacementLogic.SellValueFor(placement, _catalog));
            Assert.AreEqual(120, PlacementLogic.SellValueFor(
                new ItemPlacementState { ItemDefinitionId = "hilo_table", Quality = ItemQuality.Cheap }, _catalog));
        }

        // --- H-25 hücre bulma / dünya dönüşümü ---

        [Test]
        public void FindPlacementAtCell_HitsFootprintInterior()
        {
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "roulette_table", ItemQuality.Standard, 1, 1, 0, _catalog);
            Assert.IsNotNull(PlacementLogic.FindPlacementAtCell(_room, 1, 1));
            Assert.IsNotNull(PlacementLogic.FindPlacementAtCell(_room, 2, 2));
            Assert.IsNull(PlacementLogic.FindPlacementAtCell(_room, 3, 2));
            Assert.IsNull(PlacementLogic.FindPlacementAtCell(_room, 0, 0));
        }

        [Test]
        public void WorldToRoomCell_UsesOriginOffset()
        {
            // Hücre (2,1) merkezi + origin (10,0) -> aynı hücreye döner.
            IsoWorldPosition center = IsometricGridMath.GridCellCenterToWorld(2, 1);
            int cellX, cellY;
            PlacementLogic.WorldToRoomCell(center.X + 10f, center.Y, 10f, 0f, out cellX, out cellY);
            Assert.AreEqual(2, cellX);
            Assert.AreEqual(1, cellY);
        }

        [Test]
        public void ItemPlacementView_ContainsCellMatchesFootprint()
        {
            Assert.IsTrue(ItemPlacementView.ContainsCell(1, 1, 2, 2, 2, 2));
            Assert.IsFalse(ItemPlacementView.ContainsCell(1, 1, 2, 2, 3, 1));
        }

        // --- H-20 basamak rozeti / katalog etiketi ---

        [Test]
        public void ItemListLabel_HasTierBadgePricesAndEffect()
        {
            string hilo = PlacementLogic.ItemListLabel(Item("hilo_table"), (int)VenueTier.Tier1, _catalog.Balance);
            StringAssert.Contains("[T1]", hilo);
            StringAssert.Contains("$240/$400/$800", hilo);
            StringAssert.Contains("Cap 4", hilo);

            string locked = PlacementLogic.ItemListLabel(Item("video_poker_machine"), (int)VenueTier.Tier1, _catalog.Balance);
            StringAssert.Contains("[T3 LOCKED]", locked);
            Assert.IsTrue(PlacementLogic.IsTierLocked(Item("video_poker_machine"), (int)VenueTier.Tier1));
            Assert.IsFalse(PlacementLogic.IsTierLocked(Item("video_poker_machine"), (int)VenueTier.Tier3));
        }

        // --- H-20 hazır-oluş listesi ---

        [Test]
        public void Readiness_NoTable_BlocksOpening()
        {
            PlanReadinessResult result = PlanReadinessChecker.Evaluate(_state, _venue, _catalog);
            Assert.IsTrue(result.HasVenue);
            Assert.IsFalse(result.HasActiveTable);
            Assert.IsFalse(result.CanOpenNight);
            PlanReadinessItem failure = result.FirstBlockingFailure();
            Assert.IsNotNull(failure);
            Assert.AreEqual("tables", failure.Id);

            string text = PlanReadinessChecker.FormatChecklist(result);
            StringAssert.Contains("[OK] Venue", text);
            StringAssert.Contains("[!] Table placed", text);
            StringAssert.Contains("[OK] Trash cleared", text);
        }

        [Test]
        public void Readiness_DealerlessTable_BlocksOpeningWithReason()
        {
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 0, 0, 0, _catalog);

            PlanReadinessResult result = PlanReadinessChecker.Evaluate(_state, _venue, _catalog);
            Assert.AreEqual(1, result.DealerRequiredCount);
            Assert.AreEqual(1, result.MissingDealerCount);
            Assert.AreEqual(0, result.ActiveTableCount);
            Assert.AreEqual(1, result.PlacedGameTableCount);
            // HCI18-19: krupiyesiz masa geceyi açtırmaz; OPEN NIGHT pasif kalır,
            // panel başlığı somut nedeni yazar (3,5 sn toast'a düşmez).
            Assert.IsFalse(result.CanOpenNight);
            Assert.AreEqual("dealers", result.FirstBlockingFailure().Id);
            Assert.AreEqual("NOT READY · Assign a dealer first", PlanPanelController.FormatReadinessHeading(result));

            PlanReadinessItem dealers = result.Items.Find(i => i.Id == "dealers");
            Assert.IsNotNull(dealers);
            Assert.IsFalse(dealers.IsOk);
            Assert.IsTrue(dealers.IsBlocking);
        }

        [Test]
        public void Readiness_WithDealerTableAndTrash_BlocksUntilTrashCleared()
        {
            AddDealer("dealer_1", 40, 3);
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 0, 0, 0, _catalog);
            _room.BlockedCells.Add(new GridCellState { X = 4, Y = 3 });

            PlanReadinessResult result = PlanReadinessChecker.Evaluate(_state, _venue, _catalog);
            Assert.AreEqual(1, result.ActiveTableCount);
            Assert.AreEqual(0, result.MissingDealerCount);
            Assert.AreEqual(1, result.TrashPileCount);
            Assert.IsFalse(result.CanOpenNight);
            Assert.AreEqual("trash", result.FirstBlockingFailure().Id);
            Assert.AreEqual("NOT READY · Clean the trash first", PlanPanelController.FormatReadinessHeading(result));

            PlanReadinessItem trash = result.Items.Find(i => i.Id == "trash");
            Assert.IsNotNull(trash);
            Assert.IsFalse(trash.IsOk);
            Assert.IsTrue(trash.IsBlocking);

            _room.BlockedCells.Clear();
            PlanReadinessResult ready = PlanReadinessChecker.Evaluate(_state, _venue, _catalog);
            Assert.IsTrue(ready.CanOpenNight, "dealer + aktif masa + temiz oda hazır");
            Assert.AreEqual("READY TO OPEN?", PlanPanelController.FormatReadinessHeading(ready));
            Assert.IsNull(ready.FirstBlockingFailure());
        }

        [Test]
        public void Readiness_NoPlacedTable_HeadingSaysPlaceTableFirst()
        {
            PlanReadinessResult result = PlanReadinessChecker.Evaluate(_state, _venue, _catalog);
            Assert.IsFalse(result.CanOpenNight);
            Assert.AreEqual("NOT READY · Place a table first", PlanPanelController.FormatReadinessHeading(result));
        }

        [Test]
        public void Readiness_MachineLimitReached_PowerWarning()
        {
            AddDealer("dealer_1", 40, 3);
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 0, 0, 0, _catalog);
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 3, 0, 0, _catalog);
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "slot_machine", ItemQuality.Standard, 4, 0, 0, _catalog);

            PlanReadinessResult result = PlanReadinessChecker.Evaluate(_state, _venue, _catalog);
            Assert.AreEqual(2, result.MachineCount);
            PlanReadinessItem renovation = result.Items.Find(i => i.Id == "renovation");
            Assert.IsNotNull(renovation);
            Assert.IsFalse(renovation.IsOk);
            Assert.IsTrue(renovation.IsBlocking);
            Assert.IsFalse(result.CanOpenNight);
            Assert.AreEqual("NOT READY · Add electricity first", PlanPanelController.FormatReadinessHeading(result));
            StringAssert.Contains("Electrical needed", renovation.Detail);
        }

        [Test]
        public void Readiness_NoVenue_Blocks()
        {
            var preVenueState = Wp4TestData.MakePreVenueState(1000);
            PlanReadinessResult result = PlanReadinessChecker.Evaluate(preVenueState, null, _catalog);
            Assert.IsFalse(result.HasVenue);
            Assert.IsFalse(result.CanOpenNight);
            Assert.AreEqual("venue", result.FirstBlockingFailure().Id);
        }

        // --- H-20 bu gece tahmini ---

        private void AddTier1Archetypes()
        {
            _catalog.ArchetypesList.Add(new CustomerArchetypeData
            {
                Id = "local", Kind = CustomerArchetypeKind.LocalRegular, BudgetMin = 50, BudgetMax = 150,
                RiskAppetite = 1.0f, Weight = 35, MinTier = 1
            });
            _catalog.ArchetypesList.Add(new CustomerArchetypeData
            {
                Id = "tourist", Kind = CustomerArchetypeKind.Tourist, BudgetMin = 100, BudgetMax = 300,
                RiskAppetite = 1.5f, Weight = 25, MinTier = 1
            });
            _catalog.ArchetypesList.Add(new CustomerArchetypeData
            {
                Id = "gambler", Kind = CustomerArchetypeKind.Gambler, BudgetMin = 100, BudgetMax = 400,
                RiskAppetite = 2.0f, Weight = 40, MinTier = 1
            });
        }

        [Test]
        public void Estimate_WithDealerTable_RangeBracketsExpected()
        {
            AddTier1Archetypes();
            AddDealer("dealer_1", 40, 3);
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 0, 0, 0, _catalog);

            TonightEstimate estimate = TonightEstimateCalculator.Calculate(_state, _venue, _catalog);
            Assert.IsTrue(estimate.HasActiveTables);
            // Kapasite 4; talep formülü de 4'e tavanlanır.
            Assert.AreEqual(4, estimate.Customers);
            // Kira 60 + maaş 40 + işletme 0 (Hi-Lo upkeep yok).
            Assert.AreEqual(100, estimate.FixedExpenses);
            Assert.IsTrue(estimate.LowRevenue < estimate.ExpectedRevenue, "low < expected");
            Assert.IsTrue(estimate.ExpectedRevenue < estimate.HighRevenue, "expected < high");
            Assert.AreEqual(estimate.ExpectedRevenue - estimate.FixedExpenses, estimate.ExpectedNet);
            Assert.IsTrue(estimate.LowNet <= estimate.ExpectedNet && estimate.ExpectedNet <= estimate.HighNet);

            string text = TonightEstimateCalculator.Format(estimate);
            StringAssert.Contains("Tonight's estimate", text);
            StringAssert.Contains("4 customers", text);

            // HCI18-20: gelir-net farkı sabit gider dökümüyle görünür; tek kaynak estimate.
            string breakdown = PlanPanelController.FormatFixedCostsBreakdown(estimate);
            Assert.AreEqual(estimate.Rent + estimate.Wages + estimate.Electricity + estimate.Agreements,
                estimate.FixedExpenses);
            StringAssert.Contains("Rent " + HudTextFormatter.FormatCash(estimate.Rent), breakdown);
            StringAssert.Contains("Wages " + HudTextFormatter.FormatCash(estimate.Wages), breakdown);
            StringAssert.Contains("Electricity " + HudTextFormatter.FormatCash(estimate.Electricity), breakdown);
            StringAssert.Contains("Agreements " + HudTextFormatter.FormatCash(estimate.Agreements), breakdown);
            StringAssert.Contains("= " + HudTextFormatter.FormatCash(estimate.FixedExpenses) + "/night", breakdown);
        }

        [Test]
        public void Estimate_NoTable_ZeroRevenueFixedCostsRemain()
        {
            TonightEstimate estimate = TonightEstimateCalculator.Calculate(_state, _venue, _catalog);
            Assert.IsFalse(estimate.HasActiveTables);
            Assert.AreEqual(0, estimate.Customers);
            Assert.AreEqual(0, estimate.ExpectedRevenue);
            Assert.AreEqual(60, estimate.FixedExpenses);
            Assert.AreEqual(-60, estimate.ExpectedNet);
            Assert.AreEqual(estimate.LowNet, estimate.HighNet);
        }

        [Test]
        public void Estimate_LargerCapacity_NeverExceedsCapacityCustomers()
        {
            AddTier1Archetypes();
            AddDealer("dealer_1", 40, 3);
            AddDealer("dealer_2", 40, 3);
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 0, 0, 0, _catalog);
            BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 0, 1, 0, _catalog);

            TonightEstimate estimate = TonightEstimateCalculator.Calculate(_state, _venue, _catalog);
            Assert.AreEqual(2, PlanReadinessChecker.Evaluate(_state, _venue, _catalog).ActiveTableCount);
            Assert.IsTrue(estimate.Customers <= 8);
            Assert.IsTrue(estimate.ExpectedRevenue > 0);
        }
    }
}
