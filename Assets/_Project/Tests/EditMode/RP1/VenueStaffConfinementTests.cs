using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.RP1
{
    /// <summary>
    /// M13-D / M13-QA-01: bar yanı (garson/barmen) ve masa arkası (krupiye) personel çapaları duvara
    /// bitişik eşyada oda dışına düşüyordu; GridKit'in alçak duvarlarında garson duvarın arkasında
    /// görünüyordu. GridKit tek salon çiziminde (confineStaffToRooms) personel oda içinde, boş hücrede
    /// durur; eski çizimde (bayrak kapalı) konumlar değişmez.
    /// </summary>
    public class VenueStaffConfinementTests
    {
        private const int RoomW = 10;
        private const int RoomH = 8;

        // Bar sol duvara bitişik (0,2) 1x2; rulet arka duvara bitişik (3,0) 2x2.
        private static VenueNightSnapshot Snapshot(int barX = 0, int barY = 2, bool withDealer = true)
        {
            var room = new RoomInstanceState
            {
                RoomInstanceId = "r-main", RoomDefinitionId = "main_hall", Kind = RoomKind.MainHall,
                GridWidth = RoomW, GridHeight = RoomH,
                Placements = new List<ItemPlacementState>
                {
                    new ItemPlacementState { PlacementId = "p_bar", ItemDefinitionId = "bar_counter", GridX = barX, GridY = barY, WidthCells = 1, HeightCells = 2 },
                    new ItemPlacementState { PlacementId = "p_rou", ItemDefinitionId = "roulette_table", GridX = 3, GridY = 0, WidthCells = 2, HeightCells = 2 }
                }
            };
            var venue = new VenueInstanceState { Tier = VenueTier.Tier1 };
            venue.Rooms = new List<RoomInstanceState> { room };

            var waiter = new StaffMemberState { StaffId = "w1", RoleKind = StaffRoleKind.Waiter, DisplayName = "w1" };
            var bartender = new StaffMemberState { StaffId = "b1", RoleKind = StaffRoleKind.Bartender, DisplayName = "b1" };
            var dealer = new StaffMemberState { StaffId = "d1", RoleKind = StaffRoleKind.Dealer, DisplayName = "d1", AssignedPlacementId = "p_rou" };

            var snap = new VenueNightSnapshot { Venue = venue, Tier = VenueTier.Tier1 };
            snap.WorkingStaff = new List<StaffMemberState> { waiter, bartender };
            if (withDealer) snap.WorkingStaff.Add(dealer);
            snap.AllPlacements = new List<VenuePlacementSnapshot>
            {
                new VenuePlacementSnapshot
                {
                    Placement = room.Placements[0],
                    Item = new ItemDefinitionData { Id = "bar_counter", Category = ItemCategory.Service },
                    GameKind = GameKind.None
                },
                new VenuePlacementSnapshot
                {
                    Placement = room.Placements[1],
                    Item = new ItemDefinitionData { Id = "roulette_table", Category = ItemCategory.Game, GameKind = GameKind.Roulette, Capacity = 6, RequiresDealer = true },
                    GameKind = GameKind.Roulette, IsActiveGame = true, Dealer = withDealer ? dealer : null
                }
            };
            snap.ActiveGamePlacements = new List<VenuePlacementSnapshot> { snap.AllPlacements[1] };
            return snap;
        }

        private static (int x, int y) CellOf(VenueStaffAssignment a)
        {
            IsometricGridMath.WorldToGrid(a.WorldX, a.WorldY, out float gx, out float gy);
            return ((int)System.Math.Floor(gx + 0.5f), (int)System.Math.Floor(gy + 0.5f));
        }

        private static bool Inside((int x, int y) c)
        {
            return c.x >= 0 && c.x < RoomW && c.y >= 0 && c.y < RoomH;
        }

        [Test]
        public void Legacy_WallHuggingBarPutsWaiterOutsideTheRoom()
        {
            // Kök neden kanıtı: çapa ofseti oda sınırını bilmez (eski yol bu davranışı korur).
            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(Snapshot(), 0, 1, true);
            VenueStaffAssignment waiter = plan.Staff.Find(a => a.RoleKind == StaffRoleKind.Waiter);
            Assert.IsNotNull(waiter);
            Assert.IsFalse(Inside(CellOf(waiter)), "bar sol duvarda: garson çapası odanın dışına düşer");
        }

        [Test]
        public void Confined_AllStaffStandInsideRoomOnFreeDistinctCells()
        {
            VenueCrowdPlan plan = VenueCrowdPlanner.BuildPlan(Snapshot(), 0, 1, true, confineStaffToRooms: true);
            Assert.AreEqual(3, plan.Staff.Count);
            var blocked = new HashSet<(int, int)> { (0, 2), (0, 3), (3, 0), (4, 0), (3, 1), (4, 1) };
            var seen = new HashSet<(int, int)>();
            foreach (VenueStaffAssignment a in plan.Staff)
            {
                var c = CellOf(a);
                Assert.IsTrue(Inside(c), a.RoleKind + " oda içinde olmalı: " + c);
                Assert.IsFalse(blocked.Contains(c), a.RoleKind + " eşya hücresinde durmamalı: " + c);
                Assert.IsTrue(seen.Add(c), "iki personel aynı hücrede: " + c);
            }
        }

        [Test]
        public void Confined_StaffAlreadyInsideKeepTheirExactPosition()
        {
            // Bar ortada: hiçbir çapa dışarı düşmez; kelepçe konuma dokunmaz.
            VenueNightSnapshot snap = Snapshot(barX: 6, barY: 4, withDealer: false);
            VenueCrowdPlan legacy = VenueCrowdPlanner.BuildPlan(snap, 0, 1, true);
            VenueCrowdPlan confined = VenueCrowdPlanner.BuildPlan(snap, 0, 1, true, confineStaffToRooms: true);
            Assert.AreEqual(legacy.Staff.Count, confined.Staff.Count);
            for (int i = 0; i < legacy.Staff.Count; i++)
            {
                Assert.IsTrue(Inside(CellOf(legacy.Staff[i])), "önkoşul: çapa oda içinde");
                Assert.AreEqual(legacy.Staff[i].WorldX, confined.Staff[i].WorldX, 0f);
                Assert.AreEqual(legacy.Staff[i].WorldY, confined.Staff[i].WorldY, 0f);
                Assert.AreEqual(legacy.Staff[i].SortingOrder, confined.Staff[i].SortingOrder);
            }
        }

        [Test]
        public void Confined_DefaultFlagIsOff_LegacyPlanUnchanged()
        {
            VenueNightSnapshot snap = Snapshot();
            VenueCrowdPlan a = VenueCrowdPlanner.BuildPlan(snap, 0, 1, true);
            VenueCrowdPlan b = VenueCrowdPlanner.BuildPlan(snap, 0, 1, true, confineStaffToRooms: false);
            for (int i = 0; i < a.Staff.Count; i++)
            {
                Assert.AreEqual(a.Staff[i].WorldX, b.Staff[i].WorldX, 0f);
                Assert.AreEqual(a.Staff[i].WorldY, b.Staff[i].WorldY, 0f);
            }
        }

        [Test]
        public void Confined_IsDeterministic()
        {
            VenueCrowdPlan a = VenueCrowdPlanner.BuildPlan(Snapshot(), 0, 1, true, confineStaffToRooms: true);
            VenueCrowdPlan b = VenueCrowdPlanner.BuildPlan(Snapshot(), 0, 1, true, confineStaffToRooms: true);
            for (int i = 0; i < a.Staff.Count; i++)
            {
                Assert.AreEqual(a.Staff[i].WorldX, b.Staff[i].WorldX, 0f);
                Assert.AreEqual(a.Staff[i].WorldY, b.Staff[i].WorldY, 0f);
            }
        }

        [Test]
        public void Confined_RelocatedStaffOffsetStaysConsistentWithWorldPosition()
        {
            VenueCrowdPlan legacy = VenueCrowdPlanner.BuildPlan(Snapshot(), 0, 1, true);
            VenueCrowdPlan confined = VenueCrowdPlanner.BuildPlan(Snapshot(), 0, 1, true, confineStaffToRooms: true);
            for (int i = 0; i < legacy.Staff.Count; i++)
            {
                float dx = confined.Staff[i].WorldX - legacy.Staff[i].WorldX;
                float dy = confined.Staff[i].WorldY - legacy.Staff[i].WorldY;
                Assert.AreEqual(legacy.Staff[i].OffsetX + dx, confined.Staff[i].OffsetX, 1e-4f);
                Assert.AreEqual(legacy.Staff[i].OffsetY + dy, confined.Staff[i].OffsetY, 1e-4f);
            }
        }
    }
}
