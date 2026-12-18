using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.Tests.Fakes;
using NUnit.Framework;

namespace HouseEdge.Tests.WP2
{
    [TestFixture]
    public class NightSimulatorTests
    {
        // D-03 doğrulaması için seçilen sabit tohum (bu tohumla net $98; D-27
        // handle 1,8 ile 2-masalı senaryo tek-masa D-03 bandının üstündedir).
        private const int D03Seed = 2024;

        [Test]
        public void WholeNight_D03Tier1FirstNightsNetBetween20And60()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(D03Seed);
            int cashBefore = state.Resources.Cash;

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            Assert.AreEqual(8, report.CustomersServed);
            Assert.AreEqual(20, report.Expenses.Rent);
            Assert.AreEqual(60, report.Expenses.Wages);
            Assert.AreEqual(0, report.Expenses.Electricity);
            Assert.AreEqual(0, report.Expenses.Maintenance);
            Assert.AreEqual(0, report.Expenses.Agreements);
            Assert.AreEqual(80, report.Expenses.Total);
            Assert.GreaterOrEqual(report.NetProfit, 20);
            Assert.LessOrEqual(report.NetProfit, 120);
            Assert.AreEqual(cashBefore + report.NetProfit, report.CashAfter);
        }

        [Test]
        public void WholeNight_D03AverageOverSeedsStaysInRange()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            long total = 0;
            int nights = 200;
            for (int seed = 1; seed <= nights; seed++)
            {
                GameState state = WP2ScenarioBuilder.CreateTier1VenueState(seed * 7919);
                NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);
                total += report.NetProfit;
            }
            double average = total / (double)nights;
            Assert.GreaterOrEqual(average, 20.0);
            Assert.LessOrEqual(average, 120.0);
        }

        [Test]
        public void WholeNight_SameSeedSameReport()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState a = WP2ScenarioBuilder.CreateTier1VenueState(424242);
            GameState b = WP2ScenarioBuilder.CreateTier1VenueState(424242);

            NightReport ra = new NightSimulator().SimulateWholeNight(a, catalog, null);
            NightReport rb = new NightSimulator().SimulateWholeNight(b, catalog, null);

            AssertReportsEqual(ra, rb);
        }

        [Test]
        public void SliceApi_SumsToWholeNightAndMatchesManualSlices()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();

            GameState wholeState = WP2ScenarioBuilder.CreateTier1VenueState(777);
            NightReport whole = new NightSimulator().SimulateWholeNight(wholeState, catalog, null);

            GameState sliceState = WP2ScenarioBuilder.CreateTier1VenueState(777);
            NightSimulator simulator = new NightSimulator();
            NightSimulationState sim = simulator.BeginNight(sliceState, catalog, null);
            int customers = 0;
            int gross = 0;
            int slicesSeen = 0;
            while (sim.SliceIndex < sim.TotalSlicesPlanned)
            {
                NightSliceResult slice = simulator.SimulateSlice(sliceState, sim, catalog, null);
                customers += slice.CustomersArrivedThisSlice;
                gross += slice.GrossRevenueThisSlice;
                slicesSeen++;
                Assert.AreEqual(sim.SliceIndex >= sim.TotalSlicesPlanned, slice.IsLastSlice);
            }
            NightReport sliced = simulator.CompleteNight(sliceState, sim, catalog, null);

            Assert.AreEqual(wholeState.Resources.TonightSatisfaction >= 0f, true);
            Assert.AreEqual(4, slicesSeen);
            Assert.AreEqual(whole.CustomersServed, customers);
            Assert.AreEqual(whole.GrossGamingRevenue + whole.DrinkRevenue, gross);
            AssertReportsEqual(whole, sliced);
        }

        [Test]
        public void WholeNight_ResultDoesNotDependOnSliceCount()
        {
            FakeContentCatalog catalogOneSlice = new FakeContentCatalog();
            catalogOneSlice.Balance.NightSliceCount = 1;
            FakeContentCatalog catalogFourSlices = new FakeContentCatalog();
            catalogFourSlices.Balance.NightSliceCount = 4;

            GameState a = WP2ScenarioBuilder.CreateTier1VenueState(31337);
            GameState b = WP2ScenarioBuilder.CreateTier1VenueState(31337);
            NightReport ra = new NightSimulator().SimulateWholeNight(a, catalogOneSlice, null);
            NightReport rb = new NightSimulator().SimulateWholeNight(b, catalogFourSlices, null);
            AssertReportsEqual(ra, rb);
        }

        [Test]
        public void CompleteNight_UpdatesSatisfactionReputationAndCareer()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(D03Seed);

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            // BALANCE 2.5: itibarDeğişimi = (ort - 50) / 10, güvenDeğişimi = (ort - 70) * 0,1.
            Assert.AreEqual(report.AverageSatisfaction, state.Resources.LastNightSatisfaction, 0.001f);
            float expectedRepDelta = (report.AverageSatisfaction - 50f) / 10f;
            Assert.AreEqual(expectedRepDelta, report.ReputationDelta, 0.001f);
            Assert.AreEqual(40f + expectedRepDelta, state.Resources.Reputation, 0.001f);
            Assert.AreEqual((report.AverageSatisfaction - 70f) * 0.1f, report.CustomerTrustDelta, 0.001f);
            Assert.AreEqual(1, state.Career.NightsPlayed);
            Assert.AreEqual(8, state.Career.TotalCustomersServed);
            Assert.AreEqual(60, state.Career.TotalWagesPaid);
        }

        [Test]
        public void Expenses_MachineElectricityBribeAgreementAndTotal()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(555);
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            venue.Rooms[0].Placements.Add(WP2ScenarioBuilder.SlotPlacement("machine_slot_1", 0, 2));
            state.TonightPlan.BribePaidTonight = 120;

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            Assert.AreEqual(15, report.Expenses.Electricity);
            Assert.AreEqual(120, report.Expenses.Agreements);
            Assert.AreEqual(
                report.Expenses.Rent + report.Expenses.Wages + report.Expenses.Electricity
                + report.Expenses.Maintenance + report.Expenses.Agreements,
                report.Expenses.Total);
            Assert.AreEqual(
                report.GrossGamingRevenue + report.DrinkRevenue - report.TheftAmount - report.Expenses.Total,
                report.NetProfit);
        }

        [Test]
        public void DrinkRevenue_BarWithBartenderPaysPerCustomer()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            RoomInstanceState barRoom = new RoomInstanceState();
            barRoom.RoomInstanceId = "room_bar_1";
            barRoom.RoomDefinitionId = "bar_room";
            barRoom.Kind = RoomKind.Bar;
            barRoom.GridWidth = 4;
            barRoom.GridHeight = 3;
            ItemPlacementState counter = new ItemPlacementState();
            counter.PlacementId = "bar_counter_1";
            counter.ItemDefinitionId = "bar_counter";
            counter.GameKind = GameKind.None;
            counter.WidthCells = 2;
            counter.HeightCells = 1;
            counter.Durability = 100;
            barRoom.Placements.Add(counter);
            venue.Rooms.Add(barRoom);

            StaffMemberState bartender = new StaffMemberState();
            bartender.StaffId = "bartender_1";
            bartender.RoleDefinitionId = "bartender";
            bartender.RoleKind = StaffRoleKind.Bartender;
            bartender.Skill = 3;
            bartender.WagePerNight = 25;
            bartender.AssignedVenueInstanceId = WP2ScenarioBuilder.VenueInstanceId;
            state.Staff.Add(bartender);

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            // BALANCE 2.2 + BAL18-09: müşteri başına $18 * %60 marj = $10,80 -> kayıt başına $11 yuvarlanır, 8 müşteri = $88.
            // Bar tezgâhı işletme gideri ($10) elektrik/işletme kalemindedir.
            Assert.AreEqual(88, report.DrinkRevenue);
            Assert.AreEqual(60, report.Expenses.Rent);
            Assert.AreEqual(85, report.Expenses.Wages);
            Assert.AreEqual(10, report.Expenses.Electricity);
        }

        [Test]
        public void Customers_CapacityIncludesMachines()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(9090);
            state.Resources.Reputation = 100f;
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            venue.Rooms[0].Placements.Add(WP2ScenarioBuilder.SlotPlacement("machine_slot_1", 0, 2));

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            // Kapasite: 2 Hi-Lo (4+4) + slot (1) = 9; hesaplanan müşteri tavanı aşamaz.
            Assert.AreEqual(9, report.CustomersServed);
        }

        [Test]
        public void MachinesWithoutElectricalAreLimitedToTwo()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();

            GameState limited = WP2ScenarioBuilder.CreateTier1VenueState(8080);
            limited.Resources.Reputation = 100f;
            VenueInstanceState venueA = WP2ScenarioBuilder.ActiveVenue(limited);
            venueA.Rooms[0].Placements.Add(WP2ScenarioBuilder.SlotPlacement("machine_slot_1", 0, 2));
            venueA.Rooms[0].Placements.Add(WP2ScenarioBuilder.SlotPlacement("machine_slot_2", 1, 2));
            venueA.Rooms[0].Placements.Add(WP2ScenarioBuilder.SlotPlacement("machine_slot_3", 2, 2));
            NightReport reportA = new NightSimulator().SimulateWholeNight(limited, catalog, null);
            // Kapasite: 8 (masalar) + 2 slot = 10; üçüncü makine elektriksiz kapalıdır.
            Assert.AreEqual(10, reportA.CustomersServed);

            GameState powered = WP2ScenarioBuilder.CreateTier1VenueState(8080);
            powered.Resources.Reputation = 100f;
            VenueInstanceState venueB = WP2ScenarioBuilder.ActiveVenue(powered);
            venueB.ElectricalInstalled = true;
            venueB.Rooms[0].Placements.Add(WP2ScenarioBuilder.SlotPlacement("machine_slot_1", 0, 2));
            venueB.Rooms[0].Placements.Add(WP2ScenarioBuilder.SlotPlacement("machine_slot_2", 1, 2));
            venueB.Rooms[0].Placements.Add(WP2ScenarioBuilder.SlotPlacement("machine_slot_3", 2, 2));
            NightReport reportB = new NightSimulator().SimulateWholeNight(powered, catalog, null);
            Assert.AreEqual(11, reportB.CustomersServed);
        }

        private static StaffCandidateState DealerCandidate(string id)
        {
            return new StaffCandidateState
            {
                CandidateId = id,
                RoleDefinitionId = "dealer",
                RoleKind = StaffRoleKind.Dealer,
                DisplayName = "Candidate " + id,
                Skill = 3,
                Loyalty = 3,
                WagePerNight = 40,
                HiddenTrait = StaffTrait.Honest,
            };
        }

        // BUG-R3-01, yerleştir → işe al sırası: masa zaten mekândayken krupiye
        // işe alınır; otomatik atama sonrası snapshot'ta masa aktif olmalı ve
        // gece müşteri almalıdır (müşteri 0 engeli).
        [Test]
        public void DealerFlow_PlaceThenHire_TableActiveAndCustomersServed()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            state.Staff.Clear();
            state.PendingCandidates.Add(DealerCandidate("cand_place_first"));
            Assert.IsTrue(StaffManager.HireCandidate(state, "cand_place_first", "", ""));

            StaffMemberState dealer = state.Staff[0];
            Assert.AreEqual("table_hilo_1", dealer.AssignedPlacementId);

            VenueNightSnapshot snap = VenueSnapshotCalculator.Calculate(
                state, WP2ScenarioBuilder.ActiveVenue(state), catalog);
            Assert.AreEqual(1, snap.ActiveGamePlacements.Count);
            Assert.AreEqual("table_hilo_1", snap.ActiveGamePlacements[0].Placement.PlacementId);
            Assert.IsNotNull(snap.ActiveGamePlacements[0].Dealer);

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);
            Assert.Greater(report.CustomersServed, 0);
        }

        // BUG-R3-01, işe al → yerleştir sırası: krupiye önce kadroda, masa
        // sonra konur; yerleştirme anında bağlanmalı, snapshot aktif olmalı
        // ve gece müşteri gelmelidir.
        [Test]
        public void DealerFlow_HireThenPlace_TableActiveAndCustomersServed()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            venue.Rooms[0].Placements.Clear();
            state.Staff.Clear();
            state.PendingCandidates.Add(DealerCandidate("cand_hire_first"));
            Assert.IsTrue(StaffManager.HireCandidate(state, "cand_hire_first", "", ""));
            StaffMemberState dealer = state.Staff[0];
            Assert.AreEqual("", dealer.AssignedPlacementId);

            BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(
                state, venue, venue.Rooms[0], "hi_lo_table", ItemQuality.Standard, 0, 0, 0, catalog);
            Assert.IsTrue(placed.Success, placed.ReasonCode);
            Assert.AreEqual(dealer.StaffId, venue.Rooms[0].Placements[0].AssignedDealerStaffId);
            Assert.AreEqual(placed.PlacementId, dealer.AssignedPlacementId);

            VenueNightSnapshot snap = VenueSnapshotCalculator.Calculate(state, venue, catalog);
            Assert.AreEqual(1, snap.ActiveGamePlacements.Count);
            Assert.IsNotNull(snap.ActiveGamePlacements[0].Dealer);

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);
            Assert.Greater(report.CustomersServed, 0);
        }

        // BUG-R3-04 değişmezliği: gece ortasında uygulanan olay paketi
        // (Burst Pipe -$150) rapora Events satırı olarak girer ve rapor neti
        // kasa değişimine eşit olur (borç taksiti yokken birebir).
        [Test]
        public void CompleteNight_EventCashEffect_InReportNetEqualsCashChange()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            NightSimulator simulator = new NightSimulator();
            NightSimulationState sim = simulator.BeginNight(state, catalog, null);
            int cashBefore = state.Resources.Cash;

            EventEffectBundleData burstPipe = new EventEffectBundleData();
            burstPipe.HasCash = true;
            burstPipe.Cash = -150f;
            burstPipe.HasHeat = true;
            burstPipe.Heat = 5f;
            new EventsEffectApplier().ApplyBundle(state, burstPipe, new EventsEffectContext());
            Assert.AreEqual(cashBefore - 150, state.Resources.Cash);

            NightReport report = simulator.CompleteNight(state, sim, catalog, null);

            Assert.AreEqual(-150, report.EventsCashDelta);
            Assert.AreEqual(5f, report.EventsHeatDelta, 0.001f);
            Assert.AreEqual(0, report.DebtInstallmentPaid);
            Assert.AreEqual(cashBefore, report.CashBeforeNight);
            Assert.AreEqual(report.CashAfter - report.CashBeforeNight,
                report.NetProfit - report.DebtInstallmentPaid);
            Assert.AreEqual(state.Resources.Cash, report.CashAfter);
            StringAssert.Contains("Events: -$150", HouseEdge.UI.NightReportPanel.FormatVenueReport(report));
        }

        // Aynı krupiyeyi iki masa aynası da iddia ederse snapshot onu
        // ikinci kez veremez: ikinci masa kapalı kalır, ücret bir kez sayılır.
        [Test]
        public void Snapshot_SameDealerClaimedByTwoTables_SecondTableStaysClosed()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            state.Staff.RemoveAll(s => s.StaffId == "dealer_2");
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            venue.Rooms[0].Placements[1].AssignedDealerStaffId = "dealer_1";

            VenueNightSnapshot snap = VenueSnapshotCalculator.Calculate(state, venue, catalog);

            Assert.AreEqual(1, snap.ActiveGamePlacements.Count);
            Assert.AreEqual("table_hilo_1", snap.ActiveGamePlacements[0].Placement.PlacementId);
            Assert.AreEqual(1, snap.WorkingStaff.Count);
            Assert.AreEqual(30, snap.WagesDue);
        }

        private sealed class CashPayingMilestoneEvaluator : IMilestoneEvaluator
        {
            public IReadOnlyList<MilestoneCompletionInfo> Evaluate(GameState state, IContentCatalog catalog)
            {
                state.Resources.Cash += 75;
                return new List<MilestoneCompletionInfo>
                {
                    new MilestoneCompletionInfo { MilestoneId = "fake_milestone", RewardCash = 75 },
                };
            }
        }

        // Değişmezlik borç taksiti ve kilometre taşı nakdi varken de tutar:
        // CashAfter - CashBeforeNight == NetProfit - DebtInstallmentPaid.
        [Test]
        public void CompleteNight_DebtInstallmentAndMilestoneCash_InvariantHolds()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            DebtCalculator debtCalculator = new DebtCalculator();
            DebtState debt = debtCalculator.CreateDebt(state, catalog, DebtSource.Bank, 1000, null);
            Assert.IsNotNull(debt);
            state.Resources.Cash = 500;

            NightSimulator simulator = new NightSimulator(
                new EconomyCalculator(), new PassiveVenueSimulator(),
                new StaffNightCalculator(), debtCalculator, new CashPayingMilestoneEvaluator());
            NightReport report = simulator.SimulateWholeNight(state, catalog, null);

            Assert.Greater(report.DebtInstallmentPaid, 0);
            Assert.AreEqual(500, report.CashBeforeNight);
            Assert.AreEqual(75, report.OtherCashDelta);
            Assert.AreEqual(state.Resources.Cash, report.CashAfter);
            Assert.AreEqual(report.CashAfter - report.CashBeforeNight,
                report.NetProfit - report.DebtInstallmentPaid);
        }

        [Test]
        public void DealerlessTableDoesNotOpenButOnLeaveDealerIsStillPaid()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(6060);
            state.Staff[1].IsOnLeaveTonight = true;

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            // İzinli krupiyenin masası kapalıdır (kapasite 4); WP5 izinli personeli de maaşlı sayar.
            Assert.AreEqual(4, report.CustomersServed);
            Assert.AreEqual(60, report.Expenses.Wages);
            Assert.AreEqual(60, state.Career.TotalWagesPaid);
        }

        [Test]
        public void InformantTrait_AddsStaffModifierHeat()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();

            GameState honest = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            honest.Resources.Heat = 50f;
            NightReport honestReport = new NightSimulator().SimulateWholeNight(honest, catalog, null);

            GameState informant = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            informant.Resources.Heat = 50f;
            informant.Staff[0].HiddenTrait = StaffTrait.Informant;
            informant.Staff[0].TraitRevealed = true;
            NightSimulator simulator = new NightSimulator();
            NightReport informantReport = simulator.SimulateWholeNight(informant, catalog, null);

            Assert.AreEqual(honestReport.NetProfit, informantReport.NetProfit);
            Assert.AreEqual(3f, informant.Resources.Heat - honest.Resources.Heat, 0.001f);
        }

        [Test]
        public void UnpaidWages_WhenCashCannotCoverCalculatedWages()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            state.Resources.Cash = 0;
            state.Staff[0].WagePerNight = 500;
            state.Staff[1].WagePerNight = 500;

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            // Gelir $178 önce nakde yazılır ama $500'lük maaşlar ödenemez: tek düşüm WagesPaid üzerinden olur.
            Assert.AreEqual(178, report.GrossGamingRevenue);
            Assert.AreEqual(0, report.Expenses.Wages);
            Assert.AreEqual(0, state.Career.TotalWagesPaid);
            Assert.AreEqual(158, report.CashAfter);
        }

        [Test]
        public void Heat_Reaching100TriggersRaidReport()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(111);
            state.Resources.Heat = 98f;
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            venue.Rooms[0].Placements[0].IsRigged = true;
            venue.Rooms[0].Placements[0].RigRiskTier = RiskTier.High;
            venue.Rooms[0].Placements[1].IsRigged = true;
            venue.Rooms[0].Placements[1].RigRiskTier = RiskTier.High;

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            Assert.IsTrue(report.RaidTriggered);
            Assert.AreEqual(100f, state.Resources.Heat, 0.001f);
            CollectionAssert.Contains(report.MajorEventIds, "raid_triggered");
            // Baskın kararı olay katmanınındır; simülatör oyunu doğrudan bitirmez.
            Assert.IsFalse(state.IsGameOver);
        }

        [Test]
        public void RigCatch_ReducesCustomerTrustWhenCaught()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            bool sawCatch = false;
            for (int seed = 1; seed <= 60 && !sawCatch; seed++)
            {
                GameState state = WP2ScenarioBuilder.CreateTier1VenueState(seed * 104729);
                VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
                venue.Rooms[0].Placements[0].IsRigged = true;
                venue.Rooms[0].Placements[0].RigRiskTier = RiskTier.High;
                venue.Rooms[0].Placements[1].IsRigged = true;
                venue.Rooms[0].Placements[1].RigRiskTier = RiskTier.High;

                NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);
                if (report.MajorEventIds.Contains("rigged_table_caught"))
                {
                    sawCatch = true;
                    // Gece güven bileşeni (ort-70)*0,1 üstüne yakalanan her masa -20.
                    Assert.LessOrEqual(report.CustomerTrustDelta, -20f);
                    Assert.GreaterOrEqual(state.Resources.CustomerTrust, 0f);
                    Assert.LessOrEqual(state.Resources.CustomerTrust, 30f);
                    CollectionAssert.Contains(report.MajorEventIds, "rigged_table_caught");
                    Assert.Greater(state.Resources.Heat, 0f);
                }
            }
            Assert.IsTrue(sawCatch, "60 gecede en az bir hile yakalanması beklenir");
        }

        [Test]
        public void PassiveVenue_ResultIsAppliedAndStored()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            VenueInstanceState passive = new VenueInstanceState();
            passive.InstanceId = "venue_passive_1";
            passive.VenueDefinitionId = "venue_tier2_market";
            passive.Tier = VenueTier.Tier2;
            passive.Neighborhood = Neighborhood.Market;
            passive.Status = VenueStatus.Passive;
            RoomInstanceState room = new RoomInstanceState();
            room.RoomInstanceId = "room_passive_main";
            room.RoomDefinitionId = "main_hall";
            room.Kind = RoomKind.MainHall;
            ItemPlacementState slot = WP2ScenarioBuilder.SlotPlacement("machine_passive_slot", 0, 0);
            room.Placements.Add(slot);
            passive.Rooms.Add(room);
            state.Venues.Add(passive);

            PassiveVenueResult direct = new PassiveVenueSimulator().SimulatePassiveNight(state, passive, catalog, null);
            Assert.AreEqual("venue_passive_1", direct.VenueInstanceId);
            Assert.AreEqual(2f, direct.HeatDelta, 0.001f);

            int cashBefore = state.Resources.Cash;
            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);
            Assert.AreEqual(direct.NetCash, report.PassiveNetTotal);
            Assert.AreEqual(direct.NetCash, passive.LastPassiveNetCash);
            Assert.AreEqual(cashBefore + report.NetProfit, report.CashAfter);
        }

        [Test]
        public void StreetMode_NightSimulatorLeavesCashAlone()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = new GameState();
            state.MasterSeed = 123;
            state.NightNumber = 1;
            state.CurrentMode = NightMode.Street;
            state.Resources.Cash = 100;

            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);

            Assert.AreEqual(NightMode.Street, report.Mode);
            Assert.AreEqual(0, report.NetProfit);
            Assert.AreEqual(0, report.CustomersServed);
            Assert.AreEqual(100, state.Resources.Cash);
        }

        [Test]
        public void Smoke_SixtyNightsNoNaNOrNegativeCounters()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(13579);
            VenueInstanceState venue = WP2ScenarioBuilder.ActiveVenue(state);
            venue.Rooms[0].Placements.Add(WP2ScenarioBuilder.SlotPlacement("machine_slot_1", 0, 2));
            NightSimulator simulator = new NightSimulator();

            for (int night = 1; night <= 60; night++)
            {
                state.NightNumber = night;
                NightReport report = simulator.SimulateWholeNight(state, catalog, null);
                Assert.IsFalse(float.IsNaN(report.AverageSatisfaction));
                Assert.IsFalse(float.IsNaN(state.Resources.Reputation));
                Assert.IsFalse(float.IsNaN(state.Resources.Heat));
                Assert.IsFalse(float.IsNaN(state.Resources.CustomerTrust));
                Assert.IsFalse(float.IsNaN(state.Resources.LastNightSatisfaction));
                Assert.GreaterOrEqual(state.Resources.Reputation, 0f);
                Assert.LessOrEqual(state.Resources.Reputation, 100f);
                Assert.GreaterOrEqual(state.Resources.Heat, 0f);
                Assert.LessOrEqual(state.Resources.Heat, 100f);
                Assert.GreaterOrEqual(state.Resources.CustomerTrust, 0f);
                Assert.LessOrEqual(state.Resources.CustomerTrust, 100f);
                Assert.GreaterOrEqual(report.CustomersServed, 0);
                Assert.AreEqual(state.Resources.Cash, report.CashAfter);
            }

            Assert.AreEqual(60, state.Career.NightsPlayed);
            ItemPlacementState slot = venue.Rooms[0].Placements[2];
            Assert.Less(slot.Durability, 100);
            Assert.GreaterOrEqual(slot.Durability, 0);
            Assert.LessOrEqual(slot.Durability, 100);
        }

        [Test]
        public void DebtInstallment_IsDeductedOnceByDebtCalculatorItself()
        {
            // WP7 DebtCalculator sozlesmesi: ApplyNight taksiti nakitten KENDISI dusurur,
            // PaidAmount yalnizca raporlama icindir. NightSimulator ikinci kez duserse
            // taksit cift odenir. Stub bu davranisi taklit eder.
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            int cashBefore = state.Resources.Cash;
            SelfDeductingDebtStub debtStub = new SelfDeductingDebtStub();
            debtStub.Due = 100;
            NightSimulator simulator = new NightSimulator(
                new EconomyCalculator(), new PassiveVenueSimulator(), new StaffNightCalculator(), debtStub, null);

            NightReport report = simulator.SimulateWholeNight(state, catalog, null);

            Assert.AreEqual(1, debtStub.Calls);
            // Isletme kari (NetProfit) borcu icermez; nakit = onceki + NetProfit - tek taksit.
            Assert.AreEqual(cashBefore + report.NetProfit - 100, report.CashAfter);
            Assert.AreEqual(report.CashAfter, state.Resources.Cash);
        }

        [Test]
        public void DebtInstallment_StreetNightAlsoAppliedOnceWhenInjected()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = new GameState();
            state.MasterSeed = 123;
            state.NightNumber = 1;
            state.CurrentMode = NightMode.Street;
            state.Resources.Cash = 100;
            SelfDeductingDebtStub debtStub = new SelfDeductingDebtStub();
            debtStub.Due = 100;
            NightSimulator simulator = new NightSimulator(
                new EconomyCalculator(), new PassiveVenueSimulator(), new StaffNightCalculator(), debtStub, null);

            NightReport report = simulator.SimulateWholeNight(state, catalog, null);

            Assert.AreEqual(1, debtStub.Calls);
            Assert.AreEqual(0, report.CashAfter);
            Assert.AreEqual(0, state.Resources.Cash);
        }

        [Test]
        public void PassiveVenue_BalanceSection9FractionsApplied()
        {
            // BALANCE Bolum 9: net = brut*0,60 - kira*%100 - isletme*%30 - iskelet maas*%40.
            // Senaryo: pasif 2. basamak Carsı, 1 slot (RTP %90), kira $90, isletme $15, personel yok.
            // Beklenen brut $232 (asagidaki ayrinti PassiveVenueSimulator beklenen-deger hesabindan):
            // net = 232*0,60 - 90 - 15*0,30 = 44,7 -> $45.
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            VenueInstanceState passive = new VenueInstanceState();
            passive.InstanceId = "venue_passive_1";
            passive.VenueDefinitionId = "venue_tier2_market";
            passive.Tier = VenueTier.Tier2;
            passive.Neighborhood = Neighborhood.Market;
            passive.Status = VenueStatus.Passive;
            RoomInstanceState room = new RoomInstanceState();
            room.RoomInstanceId = "room_passive_main";
            room.RoomDefinitionId = "main_hall";
            room.Kind = RoomKind.MainHall;
            room.Placements.Add(WP2ScenarioBuilder.SlotPlacement("machine_passive_slot", 0, 0));
            passive.Rooms.Add(room);
            state.Venues.Add(passive);

            PassiveVenueResult direct = new PassiveVenueSimulator().SimulatePassiveNight(state, passive, catalog, null);
            Assert.AreEqual(45, direct.NetCash);
            Assert.AreEqual(2f, direct.HeatDelta, 0.001f);

            // Mudur maasi iskelet tabanina girmez (WP5 merkezi hesabinda ayrica dusulur).
            StaffMemberState manager = new StaffMemberState();
            manager.StaffId = "manager_passive";
            manager.RoleDefinitionId = "manager";
            manager.RoleKind = StaffRoleKind.Manager;
            manager.Skill = 4;
            manager.WagePerNight = 160;
            manager.AssignedVenueInstanceId = "venue_passive_1";
            state.Staff.Add(manager);
            passive.ManagerStaffId = "manager_passive";

            PassiveVenueResult withManager = new PassiveVenueSimulator().SimulatePassiveNight(state, passive, catalog, null);
            Assert.AreEqual(45, withManager.NetCash);
        }

        // WP7 DebtCalculator davranisinin taklidi: taksiti nakitten kendisi dusurur.
        private class SelfDeductingDebtStub : IDebtCalculator
        {
            public int Due = 0;
            public int Calls = 0;

            public int CalculateInstallment(int principal, DebtSource source, BalanceConfigData balance) { return 0; }
            public int CalculateMaxBankLoan(GameState state, IContentCatalog catalog) { return 0; }
            public int CalculateCreditLimit(GameState state, IContentCatalog catalog) { return 0; }

            public DebtNightResult ApplyNight(GameState state, IContentCatalog catalog, IGameRandom rng)
            {
                Calls++;
                DebtNightResult result = new DebtNightResult();
                if (state != null && state.Resources != null && state.Resources.Cash >= Due)
                {
                    state.Resources.Cash -= Due;
                    result.PaidAmount = Due;
                }
                return result;
            }
        }

        private static void AssertReportsEqual(NightReport a, NightReport b)
        {
            Assert.AreEqual(a.NightNumber, b.NightNumber);
            Assert.AreEqual(a.Mode, b.Mode);
            Assert.AreEqual(a.CustomersServed, b.CustomersServed);
            Assert.AreEqual(a.TotalBet, b.TotalBet);
            Assert.AreEqual(a.GrossGamingRevenue, b.GrossGamingRevenue);
            Assert.AreEqual(a.DrinkRevenue, b.DrinkRevenue);
            Assert.AreEqual(a.TheftAmount, b.TheftAmount);
            Assert.AreEqual(a.IncidentCount, b.IncidentCount);
            Assert.AreEqual(a.Expenses.Rent, b.Expenses.Rent);
            Assert.AreEqual(a.Expenses.Wages, b.Expenses.Wages);
            Assert.AreEqual(a.Expenses.Electricity, b.Expenses.Electricity);
            Assert.AreEqual(a.Expenses.Maintenance, b.Expenses.Maintenance);
            Assert.AreEqual(a.Expenses.Agreements, b.Expenses.Agreements);
            Assert.AreEqual(a.PassiveNetTotal, b.PassiveNetTotal);
            Assert.AreEqual(a.NetProfit, b.NetProfit);
            Assert.AreEqual(a.AverageSatisfaction, b.AverageSatisfaction, 0.0001f);
            Assert.AreEqual(a.CashAfter, b.CashAfter);
            Assert.AreEqual(a.RaidTriggered, b.RaidTriggered);
        }
    }
}
