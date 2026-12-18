using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP8
{
    /// <summary>
    /// UX-C (P5 mekân görselleştirme) saf planlayıcı testleri:
    /// doluluk→koltuk eşleme, deterministik personel varyantı, masa durumu,
    /// BUG-R4-01 sıralama sınırı, kart anahtarı / rulet / slot / fiş kararları.
    /// </summary>
    [TestFixture]
    public class VenueVisualPlannerTests
    {
        private static VenuePlacementSnapshot MakePlacement(
            string placementId, int gridX, int gridY, int width, int height,
            string itemId, ItemCategory category, GameKind gameKind, int capacity,
            bool requiresDealer, bool broken, bool active, StaffMemberState dealer)
        {
            var item = new ItemDefinitionData();
            item.Id = itemId;
            item.Category = category;
            item.GameKind = gameKind;
            item.Capacity = capacity;
            item.RequiresDealer = requiresDealer;

            var placement = new ItemPlacementState();
            placement.PlacementId = placementId;
            placement.ItemDefinitionId = itemId;
            placement.GameKind = gameKind;
            placement.GridX = gridX;
            placement.GridY = gridY;
            placement.WidthCells = width;
            placement.HeightCells = height;
            placement.IsBroken = broken;

            var ps = new VenuePlacementSnapshot();
            ps.Placement = placement;
            ps.Item = item;
            ps.GameKind = gameKind;
            ps.IsActiveGame = active;
            ps.Dealer = dealer;
            return ps;
        }

        private static StaffMemberState MakeStaff(string id, StaffRoleKind role, string assignedPlacement)
        {
            var member = new StaffMemberState();
            member.StaffId = id;
            member.RoleKind = role;
            member.AssignedPlacementId = assignedPlacement ?? "";
            member.DisplayName = id;
            member.Skill = 3;
            member.Loyalty = 3;
            return member;
        }

        private static VenueNightSnapshot MakeSnapshot()
        {
            var dealerHilo = MakeStaff("staff_dealer_a", StaffRoleKind.Dealer, "place_hilo");
            var dealerRoulette = MakeStaff("staff_dealer_b", StaffRoleKind.Dealer, "place_roulette");
            var bartender = MakeStaff("staff_bar_a", StaffRoleKind.Bartender, "");
            var waiter = MakeStaff("staff_waiter_a", StaffRoleKind.Waiter, "");

            var snap = new VenueNightSnapshot();
            snap.Tier = VenueTier.Tier1;
            snap.WorkingStaff = new List<StaffMemberState> { dealerHilo, dealerRoulette, bartender, waiter };
            snap.AllPlacements = new List<VenuePlacementSnapshot>
            {
                MakePlacement("place_roulette", 3, 1, 2, 2, "roulette_table", ItemCategory.Game, GameKind.Roulette, 6, true, false, true, dealerRoulette),
                MakePlacement("place_hilo", 1, 1, 1, 1, "hilo_table", ItemCategory.Game, GameKind.HiLo, 4, true, false, true, dealerHilo),
                MakePlacement("place_broken_slot", 0, 3, 1, 1, "slot_machine", ItemCategory.Game, GameKind.Slot, 1, false, true, false, null),
                MakePlacement("place_dealerless", 2, 3, 1, 1, "blackjack_table", ItemCategory.Game, GameKind.Blackjack, 5, true, false, false, null),
                MakePlacement("place_bar", 7, 0, 2, 1, "bar_counter", ItemCategory.Service, GameKind.None, 0, false, false, false, null),
            };
            snap.ActiveGamePlacements = new List<VenuePlacementSnapshot> { snap.AllPlacements[0], snap.AllPlacements[1] };
            return snap;
        }

        // ---------------------------------------------------------------- sıralama (BUG-R4-01)

        [Test]
        public void Sorting_WorldOrdersStayBelowUiCanvas()
        {
            Assert.Less(VenueSorting.BackgroundOrder, VenueSorting.FloorOrder);
            Assert.Less(VenueSorting.FloorOrder, VenueSorting.WorldBaseOrder);
            Assert.Less(VenueSorting.ItemOrder(0), VenueSorting.UiCanvasOrder);
            Assert.Less(VenueSorting.ItemOrder(70), VenueSorting.UiCanvasOrder);
            Assert.Less(VenueSorting.PersonOrder(70, 3), VenueSorting.UiCanvasOrder);
            Assert.Less(VenueSorting.BalloonOrder(VenueSorting.ItemOrder(70)), VenueSorting.UiCanvasOrder);
            // Aşırı büyük ızgara bile UI düzenine çıkamaz (kelepçe).
            Assert.AreEqual(VenueSorting.UiCanvasOrder - 1, VenueSorting.ItemOrder(int.MaxValue / 4));
            Assert.AreEqual(VenueSorting.UiCanvasOrder - 1, VenueSorting.ClampBelowUi(VenueSorting.UiCanvasOrder + 500));
        }

        [Test]
        public void Sorting_ItemOrderPreservesFootprintRelativeOrder()
        {
            int single = VenueSorting.ItemOrder(IsometricGridMath.GetSortingOrder(0, 1, 1, 1));
            int roulette = VenueSorting.ItemOrder(IsometricGridMath.GetSortingOrder(0, 0, 2, 2));
            Assert.Greater(roulette, single);
            Assert.Greater(VenueSorting.BalloonOrder(single), single);
        }

        // ---------------------------------------------------------------- koltuk eşleme

        private static VenueNightSnapshot RouteSnapshot(VenueTier tier, int width = 10)
        {
            var table = MakePlacement("roulette", 2, 4, 2, 2, "roulette_table", ItemCategory.Game,
                GameKind.Roulette, 6, false, false, true, null);
            var room = new RoomInstanceState { Kind = RoomKind.MainHall, GridWidth = width, GridHeight = 8 };
            room.Placements.Add(table.Placement);
            room.Placements.Add(new ItemPlacementState { GridX = 2, GridY = 2, WidthCells = 4, HeightCells = 1 });
            room.BlockedCells.Add(new GridCellState { X = 1, Y = 2 });
            var venue = new VenueInstanceState { Tier = tier };
            venue.Rooms.Add(room);
            var snapshot = new VenueNightSnapshot { Tier = tier, Venue = venue };
            snapshot.AllPlacements.Add(table);
            return snapshot;
        }

        [TestCase(VenueTier.Tier1, 10)]
        [TestCase(VenueTier.Tier2, 10)]
        [TestCase(VenueTier.Tier3, 10)]
        [TestCase(VenueTier.Tier1, 7)]
        public void Routes_StartAtDrawnDoorAndStayOnFreeOwnedCells(VenueTier tier, int width)
        {
            var snapshot = RouteSnapshot(tier, width);
            var plan = VenueCrowdPlanner.BuildPlan(snapshot, 6, 1, true);
            var rooms = (RoomLayout[])VenueLayoutDefaults.GetLayout(tier).Rooms.Clone();
            int hall = System.Array.FindIndex(rooms, r => r.Kind == RoomKind.MainHall);
            rooms[hall].Width = width;
            var flags = new bool[rooms.Length];
            flags[hall] = true;
            var walls = VenueWallPlanner.BuildWallRuns(rooms, flags);
            var door = VenueWallPlanner.BuildOpenings(rooms, walls)
                .Find(o => o.Room == RoomKind.MainHall && o.Kind == VenueOpeningKind.Door);
            var start = IsometricGridMath.GridCellCenterToWorld(door.CellX, door.CellY);
            Assert.AreEqual(start.X, plan.DoorX);
            Assert.AreEqual(start.Y, plan.DoorY);
            Assert.AreEqual(6, plan.Customers.Count);
            var seats = new HashSet<(float, float)>();
            foreach (var assignment in plan.Customers)
            {
                var route = assignment.Route;
                Assert.AreEqual(start, route[0]);
                int lastX = door.CellX, lastY = door.CellY;
                for (int i = 1; i < route.Length; i++)
                {
                    IsometricGridMath.WorldToCell(route[i].X, route[i].Y, out int x, out int y);
                    Assert.AreEqual(1, System.Math.Abs(x - lastX) + System.Math.Abs(y - lastY));
                    Assert.That(x, Is.InRange(1, width - 1));
                    Assert.That(y, Is.InRange(1, 7));
                    Assert.IsFalse(y == 2 && x <= 5, "engelli hücre ve tezgâh");
                    Assert.IsFalse(x >= 2 && x <= 3 && y >= 4 && y <= 5, "rulet");
                    lastX = x;
                    lastY = y;
                }
                Assert.AreEqual(assignment.SeatWorldX, route[route.Length - 1].X);
                Assert.AreEqual(assignment.SeatWorldY, route[route.Length - 1].Y);
                Assert.IsTrue(seats.Add((assignment.SeatWorldX, assignment.SeatWorldY)));
            }
        }

        [TestCase(0)]
        [TestCase(1)]
        public void Routes_BlockedDoorOrLanding_QueueWithoutMovingThroughObstacles(int y)
        {
            var snapshot = RouteSnapshot(VenueTier.Tier1);
            snapshot.Venue.Rooms[0].Placements.Add(new ItemPlacementState { GridX = 5, GridY = y });
            var plan = VenueCrowdPlanner.BuildPlan(snapshot, 6, 1, true);
            Assert.AreEqual(6, plan.TotalSeatCapacity);
            Assert.IsEmpty(plan.Customers);
            Assert.AreEqual(6, plan.QueuedCustomerCount);
        }

        [Test]
        public void Routes_DoNotBridgeUnownedRooms()
        {
            var snapshot = RouteSnapshot(VenueTier.Tier2);
            var salon = new RoomInstanceState { Kind = RoomKind.SlotSalon, GridWidth = 8, GridHeight = 8 };
            snapshot.Venue.Rooms.Add(salon);
            snapshot.Venue.Rooms[0].Placements.RemoveAt(0);
            salon.Placements.Add(snapshot.AllPlacements[0].Placement);
            var connected = VenueCrowdPlanner.BuildPlan(snapshot, 1, 1, true);
            Assert.AreEqual(1, connected.Customers.Count);
            IsometricGridMath.WorldToCell(connected.Customers[0].SeatWorldX,
                connected.Customers[0].SeatWorldY, out int x, out _);
            Assert.GreaterOrEqual(x, 10);
            snapshot.Venue.Rooms[0].GridWidth = 9;
            Assert.IsEmpty(VenueCrowdPlanner.BuildPlan(snapshot, 1, 1, true).Customers);
        }

        [Test]
        public void Plan_DistributesCustomersRoundRobinAcrossActiveTables()
        {
            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(MakeSnapshot(), 4, 7, nightOpen: true);
            Assert.AreEqual(4, plan.Customers.Count);
            Assert.AreEqual(10, plan.TotalSeatCapacity);
            var perPlacement = new Dictionary<string, int>();
            for (int i = 0; i < plan.Customers.Count; i++)
            {
                string id = plan.Customers[i].PlacementId;
                perPlacement[id] = perPlacement.ContainsKey(id) ? perPlacement[id] + 1 : 1;
                Assert.AreEqual(i, plan.Customers[i].CustomerIndex);
                Assert.IsFalse(string.IsNullOrEmpty(plan.Customers[i].SpriteKey));
                Assert.IsTrue(plan.Customers[i].SpriteKey.StartsWith("chr_customer_"));
            }
            Assert.AreEqual(2, perPlacement["place_hilo"]);
            Assert.AreEqual(2, perPlacement["place_roulette"]);
            Assert.IsFalse(perPlacement.ContainsKey("place_broken_slot"));
            Assert.IsFalse(perPlacement.ContainsKey("place_dealerless"));
        }

        [Test]
        public void Plan_CapsVisibleAtCapacityAndQueuesRest()
        {
            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(MakeSnapshot(), 25, 7, nightOpen: true);
            Assert.AreEqual(10, plan.VisibleCustomerCount);
            Assert.AreEqual(10, plan.Customers.Count);
            Assert.AreEqual(15, plan.QueuedCustomerCount);
        }

        [Test]
        public void Plan_UnevenCapacitiesNeverExceedPerTableCapacity()
        {
            var snap = new VenueNightSnapshot();
            snap.Tier = VenueTier.Tier1;
            snap.WorkingStaff = new List<StaffMemberState>();
            snap.AllPlacements = new List<VenuePlacementSnapshot>
            {
                MakePlacement("place_small", 0, 0, 1, 1, "slot_machine", ItemCategory.Game, GameKind.Slot, 1, false, false, true, null),
                MakePlacement("place_big", 2, 0, 2, 2, "roulette_table", ItemCategory.Game, GameKind.Roulette, 6, true, false, true, null),
            };
            snap.ActiveGamePlacements = snap.AllPlacements;
            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(snap, 7, 3, nightOpen: true);
            Assert.AreEqual(7, plan.Customers.Count);
            var perPlacement = new Dictionary<string, int>();
            for (int i = 0; i < plan.Customers.Count; i++)
            {
                string id = plan.Customers[i].PlacementId;
                perPlacement[id] = perPlacement.ContainsKey(id) ? perPlacement[id] + 1 : 1;
                Assert.Less(plan.Customers[i].SeatIndexWithinSlot, id == "place_small" ? 1 : 6,
                    "Müşteri masa kapasitesini aşan koltuğa oturtulamaz: " + id);
            }
            Assert.AreEqual(1, perPlacement["place_small"]);
            Assert.AreEqual(6, perPlacement["place_big"]);
        }

        [Test]
        public void Plan_ZeroDesiredOrNoActiveTablesYieldsNoCustomers()
        {
            VenueCrowdPlan empty = VenueCrowdPlanner.BuildPlan(MakeSnapshot(), 0, 7, nightOpen: true);
            Assert.AreEqual(0, empty.Customers.Count);
            Assert.AreEqual(0, empty.QueuedCustomerCount);

            var snap = MakeSnapshot();
            snap.AllPlacements = new List<VenuePlacementSnapshot>
            {
                MakePlacement("p1", 0, 0, 1, 1, "hilo_table", ItemCategory.Game, GameKind.HiLo, 4, true, false, false, null)
            };
            snap.ActiveGamePlacements = new List<VenuePlacementSnapshot>();
            VenueCrowdPlan queued = VenueCrowdPlanner.BuildPlan(snap, 3, 7, nightOpen: true);
            Assert.AreEqual(0, queued.Customers.Count);
            Assert.AreEqual(3, queued.QueuedCustomerCount);
        }

        [Test]
        public void Plan_SeatOffsetsUniqueWithinSlotAndDeterministic()
        {
            VenueNightSnapshot snap = MakeSnapshot();
            VenueCrowdPlan first = VenueCrowdPlanner.BuildPlan(snap, 10, 9, nightOpen: true);
            VenueCrowdPlan second = VenueCrowdPlanner.BuildPlan(snap, 10, 9, nightOpen: true);
            Assert.AreEqual(first.Customers.Count, second.Customers.Count);
            var seen = new HashSet<string>();
            for (int i = 0; i < first.Customers.Count; i++)
            {
                VenueCustomerAssignment a = first.Customers[i];
                VenueCustomerAssignment b = second.Customers[i];
                Assert.AreEqual(a.PlacementId, b.PlacementId);
                Assert.AreEqual(a.SeatIndexWithinSlot, b.SeatIndexWithinSlot);
                Assert.AreEqual(a.Archetype, b.Archetype);
                Assert.AreEqual(a.SpriteKey, b.SpriteKey);
                Assert.AreEqual(a.SeatWorldX, b.SeatWorldX, 0.0001f);
                Assert.AreEqual(a.SeatWorldY, b.SeatWorldY, 0.0001f);
                Assert.Less(a.SortingOrder, VenueSorting.UiCanvasOrder);
                string key = a.PlacementId + "|" + a.SeatIndexWithinSlot;
                Assert.IsTrue(seen.Add(key), "Aynı koltuk iki müşteriye verilemez: " + key);
            }
        }

        [Test]
        public void Plan_ArchetypePickIsStableForSameNightAndIndex()
        {
            CustomerArchetypeKind a = VenueCrowdPlanner.PickArchetype(3, 12, MakeSnapshot());
            CustomerArchetypeKind b = VenueCrowdPlanner.PickArchetype(3, 12, MakeSnapshot());
            Assert.AreEqual(a, b);
            Assert.AreEqual(VenueCrowdPlanner.SpriteKeyForArchetype(a), VenueCrowdPlanner.SpriteKeyForArchetype(b));
            // Geçerli arşetip sprite anahtarları mevcut dosya adlarına karşılık gelir.
            Assert.AreEqual("chr_customer_shopkeeper_01", VenueCrowdPlanner.SpriteKeyForArchetype(CustomerArchetypeKind.LocalRegular));
            Assert.AreEqual("chr_customer_whale_01", VenueCrowdPlanner.SpriteKeyForArchetype(CustomerArchetypeKind.Whale));
        }

        // ---------------------------------------------------------------- personel

        [Test]
        public void StaffVariant_IsDeterministicByIdentity()
        {
            string[] ids = { "staff_dealer_a", "staff_dealer_b", "aysel", "mehmet", "zeynep" };
            for (int i = 0; i < ids.Length; i++)
            {
                int first = VenueCrowdPlanner.PickStaffVariantIndex(ids[i], StaffRoleKind.Dealer);
                int second = VenueCrowdPlanner.PickStaffVariantIndex(ids[i], StaffRoleKind.Dealer);
                Assert.AreEqual(first, second);
                Assert.That(first, Is.InRange(1, 2));
                string key = VenueCrowdPlanner.PickStaffSpriteKey(ids[i], StaffRoleKind.Dealer);
                Assert.AreEqual("chr_staff_dealer_0" + first, key);
            }
        }

        [Test]
        public void StaffVariant_BothVariantsAppearAcrossIdentities()
        {
            bool sawOne = false;
            bool sawTwo = false;
            for (int i = 0; i < 40; i++)
            {
                int variant = VenueCrowdPlanner.PickStaffVariantIndex("staff_" + i, StaffRoleKind.Dealer);
                if (variant == 1) sawOne = true;
                if (variant == 2) sawTwo = true;
            }
            Assert.IsTrue(sawOne && sawTwo, "Deterministik seçim iki varyantı da üretmeli.");
            // Varyantı olmayan rol hep _01.
            Assert.AreEqual(1, VenueCrowdPlanner.PickStaffVariantIndex("herhangi", StaffRoleKind.Cleaner));
            Assert.AreEqual("chr_staff_cleaner_01", VenueCrowdPlanner.PickStaffSpriteKey("herhangi", StaffRoleKind.Cleaner));
            Assert.AreEqual("chr_staff_doorkeeper_01", VenueCrowdPlanner.PickStaffSpriteKey("herhangi", StaffRoleKind.Doorman));
            Assert.AreEqual("chr_staff_performer_01", VenueCrowdPlanner.PickStaffSpriteKey("herhangi", StaffRoleKind.Artist));
        }

        [Test]
        public void Plan_StaffPlacementsDealerBehindTableBartenderAtBar()
        {
            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(MakeSnapshot(), 4, 7, nightOpen: true);
            VenueStaffAssignment dealer = FindStaff(plan, StaffRoleKind.Dealer, "place_hilo");
            Assert.IsNotNull(dealer);
            Assert.AreEqual(VenueStaffAnchorKind.DealerTable, dealer.AnchorKind);
            Assert.Greater(dealer.OffsetY, 0f, "Krupiye masanın arkasında durur.");

            VenueStaffAssignment bartender = FindStaff(plan, StaffRoleKind.Bartender, "place_bar");
            Assert.IsNotNull(bartender);
            Assert.AreEqual(VenueStaffAnchorKind.Bar, bartender.AnchorKind);

            VenueStaffAssignment waiter = FindStaff(plan, StaffRoleKind.Waiter, "place_bar");
            Assert.IsNotNull(waiter);
            Assert.AreEqual(VenueStaffAnchorKind.Bar, waiter.AnchorKind);

            for (int i = 0; i < plan.Staff.Count; i++)
            {
                Assert.Less(plan.Staff[i].SortingOrder, VenueSorting.UiCanvasOrder);
                Assert.IsTrue(plan.Staff[i].SpriteKey.StartsWith("chr_staff_"));
            }
        }

        private static VenueStaffAssignment FindStaff(VenueCrowdPlan plan, StaffRoleKind role, string placementId)
        {
            for (int i = 0; i < plan.Staff.Count; i++)
            {
                if (plan.Staff[i].RoleKind == role && plan.Staff[i].PlacementId == placementId)
                    return plan.Staff[i];
            }
            return null;
        }

        // ---------------------------------------------------------------- masa durumu

        [Test]
        public void TableStatus_BrokenBeatsNoDealerBeatsActive()
        {
            List<VenueSeatSlot> slots = VenueCrowdPlanner.BuildSlots(MakeSnapshot());
            Assert.AreEqual(VenueTableStatus.Broken, VenueCrowdPlanner.GetTableStatus(FindSlot(slots, "place_broken_slot"), true));
            Assert.AreEqual(VenueTableStatus.NoDealer, VenueCrowdPlanner.GetTableStatus(FindSlot(slots, "place_dealerless"), true));
            Assert.AreEqual(VenueTableStatus.Active, VenueCrowdPlanner.GetTableStatus(FindSlot(slots, "place_hilo"), true));
            Assert.AreEqual(VenueTableStatus.Idle, VenueCrowdPlanner.GetTableStatus(FindSlot(slots, "place_hilo"), false));
            Assert.AreEqual(VenueTableStatus.NoDealer, VenueCrowdPlanner.GetTableStatus(FindSlot(slots, "place_dealerless"), false),
                "Krupiyesiz uyarısı plan fazında da görünür.");
            Assert.AreEqual(VenueTableStatus.Idle, VenueCrowdPlanner.GetTableStatus(FindSlot(slots, "place_bar"), true));
            Assert.AreEqual("!", VenueCrowdPlanner.StatusGlyph(VenueTableStatus.Broken));
            Assert.AreEqual("", VenueCrowdPlanner.StatusGlyph(VenueTableStatus.Idle));
        }

        [Test]
        public void TableStatuses_ExcludeIdleAndCarryGlyphs()
        {
            VenueCrowdPlan open = VenueCrowdPlanner.BuildPlan(MakeSnapshot(), 0, 7, nightOpen: true);
            Assert.AreEqual(4, open.TableStatuses.Count, "2 aktif + 1 arıza + 1 krupiyesiz; bar hariç.");
            VenueCrowdPlan closed = VenueCrowdPlanner.BuildPlan(MakeSnapshot(), 0, 7, nightOpen: false);
            Assert.AreEqual(2, closed.TableStatuses.Count, "Plan fazında yalnız arıza + krupiyesiz balonu.");
            for (int i = 0; i < open.TableStatuses.Count; i++)
            {
                Assert.AreNotEqual(VenueTableStatus.Idle, open.TableStatuses[i].Status);
                Assert.Less(open.TableStatuses[i].SortingOrder, VenueSorting.UiCanvasOrder);
            }
        }

        private static VenueSeatSlot FindSlot(List<VenueSeatSlot> slots, string placementId)
        {
            for (int i = 0; i < slots.Count; i++)
                if (slots[i].PlacementId == placementId) return slots[i];
            return null;
        }

        // ---------------------------------------------------------------- mini oyun görselleri

        [Test]
        public void CardSpriteKey_MatchesArtCardsFileNames()
        {
            Assert.AreEqual("card_hearts_A", MiniGameVisualPlanner.CardSpriteKey(1, Suit.Hearts));
            Assert.AreEqual("card_diamonds_10", MiniGameVisualPlanner.CardSpriteKey(10, Suit.Diamonds));
            Assert.AreEqual("card_clubs_02", MiniGameVisualPlanner.CardSpriteKey(2, Suit.Clubs));
            Assert.AreEqual("card_spades_K", MiniGameVisualPlanner.CardSpriteKey(13, Suit.Spades));
            Assert.AreEqual("card_hearts_Q", MiniGameVisualPlanner.CardSpriteKey(new CardState(12, Suit.Hearts)));
            List<string> candidates = MiniGameVisualPlanner.CardSpriteCandidates(8, Suit.Hearts);
            Assert.AreEqual("card_hearts_08", candidates[0]);
            Assert.Contains("8_of_hearts", candidates);
        }

        [Test]
        public void RoulettePocketColorsAndWheelIndex()
        {
            Assert.AreEqual("green", MiniGameVisualPlanner.RoulettePocketColorLabel("0"));
            Assert.AreEqual("green", MiniGameVisualPlanner.RoulettePocketColorLabel("00"));
            Assert.AreEqual("red", MiniGameVisualPlanner.RoulettePocketColorLabel("1"));
            Assert.AreEqual("black", MiniGameVisualPlanner.RoulettePocketColorLabel("2"));
            Assert.AreEqual("red", MiniGameVisualPlanner.RoulettePocketColorLabel("36"));
            Assert.AreEqual("black", MiniGameVisualPlanner.RoulettePocketColorLabel("17"));
            Assert.AreEqual("", MiniGameVisualPlanner.RoulettePocketColorLabel(""));
            Assert.AreEqual(0, MiniGameVisualPlanner.RouletteWheelIndex("0"));
            Assert.AreEqual(1, MiniGameVisualPlanner.RouletteWheelIndex("32"));
            Assert.AreEqual(13, MiniGameVisualPlanner.RouletteWheelIndex("36"));
            Assert.AreEqual(37, MiniGameVisualPlanner.RouletteWheelIndex("00"));
            Assert.AreEqual(-1, MiniGameVisualPlanner.RouletteWheelIndex("xyz"));
            Assert.AreEqual(38, MiniGameVisualPlanner.RouletteWheelSegmentCount);
        }

        [Test]
        public void SlotColorTokenAndWinningLine()
        {
            Assert.AreEqual("gold", MiniGameVisualPlanner.SlotSymbolColorToken("seven"));
            Assert.AreEqual("cyan", MiniGameVisualPlanner.SlotSymbolColorToken("diamond"));
            Assert.AreEqual("red", MiniGameVisualPlanner.SlotSymbolColorToken("cherry"));
            string fallbackA = MiniGameVisualPlanner.SlotSymbolColorToken("symbol_x");
            string fallbackB = MiniGameVisualPlanner.SlotSymbolColorToken("symbol_x");
            Assert.AreEqual(fallbackA, fallbackB);
            Assert.IsTrue(MiniGameVisualPlanner.SlotIsWinningLine(new List<string> { "bar", "bar", "bar" }));
            Assert.IsFalse(MiniGameVisualPlanner.SlotIsWinningLine(new List<string> { "bar", "bar", "bell" }));
            Assert.IsFalse(MiniGameVisualPlanner.SlotIsWinningLine(new List<string> { "", "", "" }));
            Assert.IsFalse(MiniGameVisualPlanner.SlotIsWinningLine(null));
        }

        [Test]
        public void BetChipsClampToCashCeiling()
        {
            Assert.AreEqual(35, MiniGameVisualPlanner.ApplyChip(10, 25, 999));
            Assert.AreEqual(125, MiniGameVisualPlanner.ApplyChip(25, 100, 999));
            Assert.AreEqual(80, MiniGameVisualPlanner.ApplyChip(50, 100, 80));
            Assert.AreEqual(0, MiniGameVisualPlanner.ApplyChip(10, -25, 80));
            Assert.AreEqual(0, MiniGameVisualPlanner.ApplyChip(0, 25, 0));
            Assert.AreEqual(110, MiniGameVisualPlanner.AdjustBet(100, 10, 500));
            Assert.AreEqual(new[] { 10, 25, 50, 100, 500 }, MiniGameVisualPlanner.BetChipDenominations);
            Assert.AreEqual(0, MiniGameVisualPlanner.MaxBetForCash(-50));
        }
    }
}
