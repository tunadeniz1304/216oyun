using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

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

        // HE-29: GridKit bayrağı açıkken rota kapı eşiğinden (GridKit kapı parçasının pivotu)
        // başlar; kalan noktalar eski rota, kapalıyken rota hücre merkezinden başlar.
        [TestCase(false, 5, 0)]
        [TestCase(true, 0, 3)]
        public void Routes_GridKitThreshold_StartsAtDoorPiece_AndKeepsLegacyRoute(bool leftDoor, int doorX, int doorY)
        {
            var snapshot = RouteSnapshot(VenueTier.Tier1);
            RoomInstanceState hall = snapshot.Venue.Rooms[0];
            hall.GridHeight = 10;
            if (leftDoor)
                for (int x = 0; x < hall.GridWidth; x++)
                    hall.BlockedCells.Add(new GridCellState { X = x, Y = 0 });

            VenueOpeningPlan door = DrawnMainDoor(snapshot.Venue, VenueTier.Tier1);
            Assert.AreEqual((leftDoor, doorX, doorY), (door.Left, door.CellX, door.CellY), "önkoşul: kapı hücresi");
            IsoWorldPosition center = IsometricGridMath.GridCellCenterToWorld(door.CellX, door.CellY);
            VenueGridKitPieceSpec piece = VenueGridKitMetrics.Get(
                door.Left ? VenueGridKitPieceKind.WallLeftDoor : VenueGridKitPieceKind.WallRightDoor);
            var threshold = new IsoWorldPosition(center.X + piece.OffsetX, center.Y + piece.OffsetY);
            IsoWorldPosition openingThreshold = VenueCrowdPlanner.OpeningThreshold(door);
            Assert.AreEqual(threshold.X, openingThreshold.X, 1e-5f);
            Assert.AreEqual(threshold.Y, openingThreshold.Y, 1e-5f);

            VenueCrowdPlan legacy = VenueCrowdPlanner.BuildPlan(snapshot, 6, 1, true);
            VenueCrowdPlan gridKit = VenueCrowdPlanner.BuildPlan(snapshot, 6, 1, true, confineStaffToRooms: true);
            Assert.AreEqual(6, legacy.Customers.Count, "önkoşul: müşteri rotası var");
            Assert.AreEqual(legacy.Customers.Count, gridKit.Customers.Count);
            Assert.AreEqual(center.X, legacy.DoorX);
            Assert.AreEqual(center.Y, legacy.DoorY);
            Assert.AreEqual(legacy.DoorX, gridKit.DoorX);
            Assert.AreEqual(legacy.DoorY, gridKit.DoorY);
            for (int i = 0; i < legacy.Customers.Count; i++)
            {
                IsoWorldPosition[] before = legacy.Customers[i].Route;
                IsoWorldPosition[] after = gridKit.Customers[i].Route;
                Assert.AreEqual(center.X, before[0].X, 1e-5f, "bayrak kapalı: rota hücre merkezinden başlar");
                Assert.AreEqual(center.Y, before[0].Y, 1e-5f, "bayrak kapalı: rota hücre merkezinden başlar");
                Assert.AreEqual(before.Length + 1, after.Length, "yalnız eşik noktası eklenir");
                Assert.AreEqual(threshold.X, after[0].X, 1e-5f, "Route[0] GridKit kapı parçasının konumu");
                Assert.AreEqual(threshold.Y, after[0].Y, 1e-5f, "Route[0] GridKit kapı parçasının konumu");
                for (int p = 0; p < before.Length; p++)
                {
                    Assert.AreEqual(before[p].X, after[p + 1].X, 0f, "kalan rota eskisiyle aynı");
                    Assert.AreEqual(before[p].Y, after[p + 1].Y, 0f, "kalan rota eskisiyle aynı");
                }
            }
        }

        [TestCase(false, 5, 0)]
        [TestCase(true, 0, 3)]
        public void OpeningThreshold_MatchesGridKitDoorPieceOffset(bool leftDoor, int doorX, int doorY)
        {
            var door = new VenueOpeningPlan
            {
                Room = RoomKind.MainHall, Kind = VenueOpeningKind.Door,
                Left = leftDoor, CellX = doorX, CellY = doorY
            };
            IsoWorldPosition center = IsometricGridMath.GridCellCenterToWorld(doorX, doorY);
            VenueGridKitPieceSpec piece = VenueGridKitMetrics.Get(
                leftDoor ? VenueGridKitPieceKind.WallLeftDoor : VenueGridKitPieceKind.WallRightDoor);
            IsoWorldPosition threshold = VenueCrowdPlanner.OpeningThreshold(door);
            Assert.AreEqual(center.X + piece.OffsetX, threshold.X, 1e-5f);
            Assert.AreEqual(center.Y + piece.OffsetY, threshold.Y, 1e-5f);
        }

        // TECH1-ROUTE-01 alternatifli durum: kapı ya da iç eşiği eşyayla kapalı.
        [TestCase(VenueTier.Tier1, 0)]
        [TestCase(VenueTier.Tier1, 1)]
        [TestCase(VenueTier.Tier2, 0)]
        [TestCase(VenueTier.Tier3, 1)]
        public void Routes_BlockedDoorOrLanding_UseAccessibleDrawnDoor(VenueTier tier, int y)
        {
            var snapshot = RouteSnapshot(tier);
            var hall = snapshot.Venue.Rooms[0];
            hall.Placements.Add(new ItemPlacementState { GridX = 5, GridY = y });
            string before = JsonUtility.ToJson(snapshot.Venue);
            var plan = VenueCrowdPlanner.BuildPlan(snapshot, 6, 1, true);
            Assert.AreEqual(6, plan.TotalSeatCapacity);
            Assert.AreEqual(6, plan.Customers.Count);
            Assert.AreEqual(0, plan.QueuedCustomerCount);
            Assert.AreEqual(before, JsonUtility.ToJson(snapshot.Venue), "kayıt verisi değişmemeli");

            var door = DrawnMainDoor(snapshot.Venue, tier);
            Assert.AreNotEqual(5, door.CellX, "kapalı kapı/eşik yerine komşu duvar hücresi");
            AssertRoutesUseDrawnDoor(plan, door, OccupiedCells(hall));
        }

        // TECH1-ROUTE-01 kapalı durum: ana salonun hiçbir duvar hücresinin iç eşiği boş değil.
        [Test]
        public void Routes_NoAccessibleOpening_KeepsSafeQueue()
        {
            var snapshot = RouteSnapshot(VenueTier.Tier1);
            var hall = snapshot.Venue.Rooms[0];
            for (int x = 1; x < hall.GridWidth; x++) hall.BlockedCells.Add(new GridCellState { X = x, Y = 1 });
            for (int y = 3; y < hall.GridHeight; y++) hall.BlockedCells.Add(new GridCellState { X = 1, Y = y });
            var plan = VenueCrowdPlanner.BuildPlan(snapshot, 6, 1, true);
            Assert.AreEqual(6, plan.TotalSeatCapacity);
            Assert.IsEmpty(plan.Customers, "engelden geçen rota kurulmamalı");
            Assert.AreEqual(6, plan.QueuedCustomerCount);
            var door = DrawnMainDoor(snapshot.Venue, VenueTier.Tier1);
            Assert.AreEqual(5, door.CellX);
            Assert.AreEqual(0, door.CellY);
        }

        // TECH1-ROUTE-01: 7. gece kaydının kopyası. bar_counter (4,0) 2x1 çizili ana
        // kapı hücresini (5,0) kaplıyor; krupiye yok, aktif masa yalnız slot.
        private static VenueInstanceState Night7Venue()
        {
            var hall = new RoomInstanceState
            {
                RoomInstanceId = "n7_main", RoomDefinitionId = "main_hall", Kind = RoomKind.MainHall,
                GridWidth = 10, GridHeight = 8
            };
            void Add(string itemId, GameKind kind, int x, int y, int width, int height) =>
                hall.Placements.Add(new ItemPlacementState
                {
                    PlacementId = "n7_" + itemId + "_" + x + "_" + y, ItemDefinitionId = itemId, GameKind = kind,
                    GridX = x, GridY = y, WidthCells = width, HeightCells = height
                });
            Add("steel_safe", GameKind.None, 1, 1, 1, 1);
            Add("hilo_table", GameKind.HiLo, 2, 4, 2, 2);
            Add("street_craps_table", GameKind.StreetCraps, 5, 4, 2, 2);
            Add("slot_machine", GameKind.Slot, 0, 2, 1, 1);
            Add("blackjack_table", GameKind.Blackjack, 3, 1, 2, 2);
            Add("roulette_table", GameKind.Roulette, 6, 2, 2, 2);
            Add("hilo_table", GameKind.HiLo, 8, 1, 2, 2);
            Add("bar_counter", GameKind.None, 4, 0, 2, 1);
            hall.BlockedCells.Add(new GridCellState { X = 2, Y = 0 });
            hall.BlockedCells.Add(new GridCellState { X = 3, Y = 0 });
            var venue = new VenueInstanceState
            {
                InstanceId = "n7", VenueDefinitionId = "venue_tier1_harbor", Tier = VenueTier.Tier1,
                Status = VenueStatus.Active, ElectricalInstalled = true, PlumbingInstalled = true
            };
            venue.Rooms.Add(hall);
            venue.Rooms.Add(new RoomInstanceState { RoomDefinitionId = "front_paravan", Kind = RoomKind.FrontParavan, GridWidth = 5, GridHeight = 4 });
            venue.Rooms.Add(new RoomInstanceState { RoomDefinitionId = "bar", Kind = RoomKind.Bar, GridWidth = 6, GridHeight = 5 });
            return venue;
        }

        [Test]
        public void Routes_Night7BarCounterOverDoor_CatalogTableStillSeatsCustomers()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<ContentCatalog>("Assets/_Project/ScriptableObjects/ContentCatalog.asset");
            Assert.IsNotNull(catalog, "ContentCatalog.asset");
            var venue = Night7Venue();
            var state = new GameState { NightNumber = 7, ActiveVenueInstanceId = venue.InstanceId };
            state.Venues.Add(venue);
            string before = JsonUtility.ToJson(venue);
            var snapshot = VenueSnapshotCalculator.Calculate(state, venue, catalog);
            Assert.IsNotEmpty(snapshot.ActiveGamePlacements, "katalogdan aktif masa");

            var plan = VenueCrowdPlanner.BuildPlan(snapshot, 4, 7, true);
            Assert.Greater(plan.TotalSeatCapacity, 0);
            Assert.GreaterOrEqual(plan.Customers.Count, 1, "giriş yüzünden bütün gece müşteri gizleniyor");
            Assert.AreEqual(before, JsonUtility.ToJson(venue), "kayıt verisi değişmemeli");

            var door = DrawnMainDoor(venue, VenueTier.Tier1);
            Assert.IsFalse(door.CellX == 5 && door.CellY == 0, "tezgâhın kapattığı kapı çizilmemeli");
            var footprints = OccupiedCells(venue.Rooms[0]);
            Assert.IsFalse(footprints.Contains((door.CellX, door.CellY)), "kapı hücresi boş");
            Assert.IsFalse(footprints.Contains((door.CellX + (door.Left ? 1 : 0), door.CellY + (door.Left ? 0 : 1))), "iç eşik boş");
            AssertRoutesUseDrawnDoor(plan, door, footprints);
        }

        // Duvar kenarındaki kapı tabanı: VenueRoomRenderer.EdgePoint(s = 0.5) ile aynı nokta.
        private static IsoWorldPosition DoorBase(VenueOpeningPlan door)
        {
            float topX = (door.CellX - door.CellY) * 0.5f;
            float topY = -(door.CellX + door.CellY) * 0.25f + 0.25f;
            return new IsoWorldPosition(topX + (door.Left ? -0.25f : 0.25f), topY - 0.125f);
        }

        private static VenueOpeningPlan DrawnMainDoor(VenueInstanceState venue, VenueTier tier)
        {
            var doors = VenueCrowdPlanner.BuildOpenings(venue, tier)
                .FindAll(o => o.Room == RoomKind.MainHall && o.Kind == VenueOpeningKind.Door);
            Assert.AreEqual(1, doors.Count, "tek ana kapı çizilmeli");
            return doors[0];
        }

        private static HashSet<(int, int)> OccupiedCells(RoomInstanceState room)
        {
            var cells = new HashSet<(int, int)>();
            foreach (var p in room.Placements)
                for (int dx = 0; dx < System.Math.Max(1, p.WidthCells); dx++)
                    for (int dy = 0; dy < System.Math.Max(1, p.HeightCells); dy++)
                        cells.Add((p.GridX + dx, p.GridY + dy));
            foreach (var c in room.BlockedCells) cells.Add((c.X, c.Y));
            return cells;
        }

        // Giriş ve ters çıkış rotanın ilk noktasıdır: çizili kapıya ≤ 0,3 wu, adımlar engelsiz.
        private static void AssertRoutesUseDrawnDoor(VenueCrowdPlan plan, VenueOpeningPlan door, HashSet<(int, int)> footprints)
        {
            var doorBase = DoorBase(door);
            var doorCenter = IsometricGridMath.GridCellCenterToWorld(door.CellX, door.CellY);
            Assert.AreEqual(doorCenter.X, plan.DoorX);
            Assert.AreEqual(doorCenter.Y, plan.DoorY);
            foreach (var assignment in plan.Customers)
            {
                var route = assignment.Route;
                float dx = route[0].X - doorBase.X, dy = route[0].Y - doorBase.Y;
                Assert.LessOrEqual(System.Math.Sqrt(dx * dx + dy * dy), 0.3, "giriş/çıkış çizili kapıda");
                Assert.Greater(route.Length, 1);
                for (int i = 1; i < route.Length; i++)
                {
                    IsometricGridMath.WorldToCell(route[i].X, route[i].Y, out int x, out int y);
                    Assert.IsFalse(footprints.Contains((x, y)), $"rota engelden geçiyor ({x}, {y})");
                }
            }
        }

        // TECH1-ROUTE-02: çıkış tek karede başlar; eşit uzunluktaki iki rota kapıya
        // giden ortak son hücrelerde (eşik + kapı) birleşir.
        [Test]
        public void Exits_EqualLengthRoutesOnSharedCorridor_DoNotOverlap()
        {
            var plan = VenueCrowdPlanner.BuildPlan(RouteSnapshot(VenueTier.Tier1), 6, 1, true);
            var routes = plan.Customers.ConvertAll(c => c.Route);
            var lengths = routes.ConvertAll(VenueCrowdPlanner.RouteLength);
            int equalPairs = 0;
            for (int i = 0; i < routes.Count; i++)
                for (int j = i + 1; j < routes.Count; j++)
                    if (System.Math.Abs(lengths[i] - lengths[j]) < 0.0001f && routes[i][1].Equals(routes[j][1])
                        && routes[i][0].Equals(routes[j][0])) equalPairs++;
            Assert.Greater(equalPairs, 0, "senaryo: eşit uzunlukta, ortak son iki hücreli rota çifti");

            const float speed = 1.9f;
            Assert.Less(MinExitGap(routes, new float[routes.Count], speed), 0.05f, "aynı karede çıkış üst üste biner");
            float[] delays = VenueCrowdPlanner.ExitDelays(lengths, speed, VenueCrowdPlanner.ExitSpacing);
            Assert.GreaterOrEqual(MinExitGap(routes, delays, speed), 0.3f);
            float longest = 0f;
            foreach (float delay in delays) longest = System.Math.Max(longest, delay);
            Assert.Less(longest, 6f * VenueCrowdPlanner.ExitSpacing / speed, "bekleme makul kalmalı");
        }

        private static float MinExitGap(List<IsoWorldPosition[]> routes, float[] delays, float speed)
        {
            float min = float.MaxValue;
            for (float t = 0f; t < 30f; t += 0.01f)
            {
                for (int i = 0; i < routes.Count; i++)
                {
                    if (!TryExitPoint(routes[i], (t - delays[i]) * speed, out var a)) continue;
                    for (int j = i + 1; j < routes.Count; j++)
                    {
                        if (!TryExitPoint(routes[j], (t - delays[j]) * speed, out var b)) continue;
                        float dx = a.X - b.X, dy = a.Y - b.Y;
                        min = System.Math.Min(min, (float)System.Math.Sqrt(dx * dx + dy * dy));
                    }
                }
            }
            return min;
        }

        // Koltuktan kapıya ters rota üzerindeki nokta; beklerken ya da kapıya varınca yürümüyor.
        private static bool TryExitPoint(IsoWorldPosition[] route, float walked, out IsoWorldPosition point)
        {
            point = default;
            if (walked < 0f) return false;
            for (int i = route.Length - 1; i > 0; i--)
            {
                float dx = route[i - 1].X - route[i].X, dy = route[i - 1].Y - route[i].Y;
                float length = (float)System.Math.Sqrt(dx * dx + dy * dy);
                if (walked < length)
                {
                    point = new IsoWorldPosition(route[i].X + dx * walked / length, route[i].Y + dy * walked / length);
                    return true;
                }
                walked -= length;
            }
            return false;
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

    }
}
