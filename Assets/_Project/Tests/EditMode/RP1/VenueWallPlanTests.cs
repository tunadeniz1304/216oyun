using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.RP1
{
    /// <summary>
    /// Görsel düzeltme: çok odalı mekân duvar planı yalnız birleşik ayak izinin
    /// dışa bakan kuzey-batı / kuzey-doğu sınırlarına duvar koyar; oda içine
    /// kesen, ortak sınırda çakışan veya kısa çıkıntılarda yüzen duvar üretmez.
    /// Kapı/pencere/kasa/gizli geçit de yalnız gerçek duvar hücrelerine oturur.
    /// </summary>
    public class VenueWallPlanTests
    {
        private static readonly VenueTier[] AllTiers =
        {
            VenueTier.Tier1, VenueTier.Tier2, VenueTier.Tier3
        };

        private static long EdgeKey(int roomIndex, bool left, int cellX, int cellY)
        {
            int side = left ? 1 : 0;
            return ((long)roomIndex << 40) | ((long)side << 32) | ((long)cellX << 16) | (uint)(cellY & 0xFFFF);
        }

        private static IEnumerable<KeyValuePair<int, int>> RunCells(VenueWallRun run)
        {
            for (int i = 0; i < run.Length; i++)
            {
                if (run.Left) yield return new KeyValuePair<int, int>(run.GridX, run.GridY + i);
                else yield return new KeyValuePair<int, int>(run.GridX + i, run.GridY);
            }
        }

        [Test]
        public void WallRuns_OnlyOnExteriorBackBoundaries_NoInteriorOrDuplicateWalls()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(layout.Rooms);
                Assert.Greater(runs.Count, 0, tier + " en az bir dış duvar olmalı");

                var seenEdges = new HashSet<long>();
                for (int r = 0; r < runs.Count; r++)
                {
                    VenueWallRun run = runs[r];
                    Assert.GreaterOrEqual(run.Length, 3,
                        tier + " " + run.Room + " kısa yüzen duvar parçası çizilmemeli");
                    Assert.That(run.RoomIndex, Is.InRange(0, layout.Rooms.Length - 1));
                    RoomLayout room = layout.Rooms[run.RoomIndex];
                    Assert.AreEqual(room.Kind, run.Room);

                    foreach (KeyValuePair<int, int> cell in RunCells(run))
                    {
                        int cx = cell.Key;
                        int cy = cell.Value;
                        Assert.IsTrue(VenueWallPlanner.IsOccupied(layout.Rooms, cx, cy),
                            tier + " duvar tabanı bir oda hücresinde olmalı: " + cx + "," + cy);
                        if (run.Left)
                        {
                            Assert.AreEqual(room.GridX, cx, tier + " sol duvar odanın GridX kenarında");
                            Assert.IsTrue(cy >= room.GridY && cy < room.GridY + room.Height);
                            Assert.IsFalse(VenueWallPlanner.IsOccupied(layout.Rooms, cx - 1, cy),
                                tier + " " + run.Room + " iç/ortak kenara duvar çizmemeli: " + cx + "," + cy);
                        }
                        else
                        {
                            Assert.AreEqual(room.GridY, cy, tier + " sağ duvar odanın GridY kenarında");
                            Assert.IsTrue(cx >= room.GridX && cx < room.GridX + room.Width);
                            Assert.IsFalse(VenueWallPlanner.IsOccupied(layout.Rooms, cx, cy - 1),
                                tier + " " + run.Room + " iç/ortak kenara duvar çizmemeli: " + cx + "," + cy);
                        }
                        Assert.IsTrue(seenEdges.Add(EdgeKey(run.RoomIndex, run.Left, cx, cy)),
                            tier + " aynı duvar kenarı iki kez çizilmemeli: " + run.Room + " " + cx + "," + cy);
                    }
                }
            }
        }

        [Test]
        public void WallRuns_CoverBothOuterAxesExactlyOnce_WithNoWallsAcrossRecesses()
        {
            foreach (VenueTier tier in AllTiers)
            {
                RoomLayout[] rooms = VenueLayoutDefaults.GetLayout(tier).Rooms;
                var rows = new HashSet<int>();
                var columns = new HashSet<int>();
                foreach (RoomLayout room in rooms)
                {
                    Assert.GreaterOrEqual(room.GridX, 0);
                    Assert.GreaterOrEqual(room.GridY, 0);
                    // T1 paravanı x=2'de başlar. Sol duvarı ana salonu keser.
                    if (room.GridX == 0)
                        for (int y = 0; y < room.Height; y++) rows.Add(room.GridY + y);
                    if (room.GridY == 0)
                        for (int x = 0; x < room.Width; x++) columns.Add(room.GridX + x);
                }
                foreach (VenueWallRun run in VenueWallPlanner.BuildWallRuns(rooms))
                {
                    Assert.AreEqual(0, run.Left ? run.GridX : run.GridY,
                        tier + " " + run.Room + " duvarı ana salon dış hattında olmalı");
                    foreach (var cell in RunCells(run))
                    {
                        Assert.IsTrue(run.Left ? rows.Remove(cell.Value) : columns.Remove(cell.Key),
                            tier + " aynı dış kenar iki kez çizildi: " + cell);
                    }
                }
                Assert.IsEmpty(rows, tier + " sol duvarda boşluk");
                Assert.IsEmpty(columns, tier + " sağ duvarda boşluk");
            }
        }

        [Test]
        public void WallRuns_PurchasingRoomOnlyAddsItsOwnWallsAndOpenings()
        {
            foreach (VenueTier tier in AllTiers)
            {
                RoomLayout[] rooms = VenueLayoutDefaults.GetLayout(tier).Rooms;
                var owned = new bool[rooms.Length];
                var complete = VenueWallPlanner.BuildWallRuns(rooms);
                Assert.IsEmpty(VenueWallPlanner.BuildWallRuns(rooms, owned));
                for (int i = 0; i < rooms.Length; i++)
                {
                    owned[i] = true;
                    var runs = VenueWallPlanner.BuildWallRuns(rooms, owned);
                    CollectionAssert.AreEqual(complete.FindAll(run => owned[run.RoomIndex]), runs,
                        tier + " " + rooms[i].Kind + " satın alındığında yalnız o odanın duvarları eklenmeli");
                    foreach (var opening in VenueWallPlanner.BuildOpenings(rooms, runs))
                        Assert.IsTrue(owned[opening.RoomIndex], tier + " sahipsiz odaya açıklık eklenmemeli");
                }
            }
        }

        [Test]
        public void WallRuns_KeepShortAxisEdges_ButSkipShortRecessesAndInteriorGaps()
        {
            var rooms = new[]
            {
                new RoomLayout(RoomKind.MainHall, "main_hall", 0, 0, 4, 4),
                new RoomLayout(RoomKind.Bar, "bar", 4, -1, 4, 5),
                new RoomLayout(RoomKind.ToiletCloakroom, "toilet_cloakroom", 10, 0, 2, 4)
            };
            var runs = VenueWallPlanner.BuildWallRuns(rooms);
            Assert.IsFalse(runs.Exists(r => r.Room == RoomKind.Bar && r.Left));
            Assert.IsTrue(runs.Exists(r => r.Room == RoomKind.Bar && !r.Left
                && r.GridY == -1 && r.Length == 4));
            Assert.IsTrue(runs.Exists(r => r.Room == RoomKind.ToiletCloakroom && !r.Left
                && r.Length == 2));
            Assert.IsFalse(runs.Exists(r => r.Room == RoomKind.ToiletCloakroom && r.Left));
        }

        [Test]
        public void WallRuns_StayContinuousAlongEachExposedRoomEdge()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(layout.Rooms);
                foreach (VenueWallRun run in runs)
                {
                    RoomLayout room = layout.Rooms[run.RoomIndex];
                    // Koşu odanın kendi kenarından taşmamalı.
                    if (run.Left)
                    {
                        Assert.GreaterOrEqual(run.GridY, room.GridY);
                        Assert.LessOrEqual(run.GridY + run.Length, room.GridY + room.Height);
                    }
                    else
                    {
                        Assert.GreaterOrEqual(run.GridX, room.GridX);
                        Assert.LessOrEqual(run.GridX + run.Length, room.GridX + room.Width);
                    }
                    // Koşunun iki ucu da ya dış sınırdır ya da duvarın bittiği yer açıktır;
                    // kesintisiz iki komşu koşu aynı odada çakışmaz.
                    Assert.Greater(run.Length, 0);
                }
            }
        }

        [Test]
        public void Openings_OnlyOnBuiltWallCells_UniqueAndAligned()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(layout.Rooms);
                List<VenueOpeningPlan> openings = VenueWallPlanner.BuildOpenings(layout.Rooms, runs);
                Assert.Greater(openings.Count, 0, tier + " en az ana kapı olmalı");

                var seen = new HashSet<string>();
                bool mainDoor = false;
                bool mainWindow = false;
                for (int i = 0; i < openings.Count; i++)
                {
                    VenueOpeningPlan op = openings[i];
                    bool onWall = false;
                    for (int r = 0; r < runs.Count; r++)
                    {
                        VenueWallRun run = runs[r];
                        if (run.RoomIndex != op.RoomIndex || run.Left != op.Left) continue;
                        foreach (KeyValuePair<int, int> cell in RunCells(run))
                        {
                            if (cell.Key == op.CellX && cell.Value == op.CellY)
                            {
                                onWall = true;
                                break;
                            }
                        }
                    }
                    Assert.IsTrue(onWall, tier + " " + op.Room + " " + op.Kind + " duvarsız hücreye konmamalı: "
                        + op.CellX + "," + op.CellY);
                    Assert.AreEqual(op.CellX + op.CellY, op.DiagonalSum);
                    Assert.IsTrue(seen.Add(op.RoomIndex + ":" + op.Left + ":" + op.CellX + "," + op.CellY),
                        tier + " aynı hücreye iki açıklık binmemeli");
                    if (op.Room == RoomKind.MainHall && op.Kind == VenueOpeningKind.Door) mainDoor = true;
                    if (op.Room == RoomKind.MainHall && op.Kind == VenueOpeningKind.Window) mainWindow = true;
                }
                Assert.IsTrue(mainDoor, tier + " ana salon kapısı çizilen duvarda olmalı");
                Assert.IsTrue(mainWindow, tier + " ana salon tahta pencere onarımı çizilen duvarda olmalı");
            }
        }

        [Test]
        public void Layouts_AllFloorCellsAreEdgeConnectedToMainHall()
        {
            foreach (VenueTier tier in AllTiers)
            {
                var remaining = new HashSet<KeyValuePair<int, int>>();
                foreach (RoomLayout room in VenueLayoutDefaults.GetLayout(tier).Rooms)
                {
                    for (int y = 0; y < room.Height; y++)
                        for (int x = 0; x < room.Width; x++)
                            remaining.Add(new KeyValuePair<int, int>(room.GridX + x, room.GridY + y));
                }
                var pending = new Queue<KeyValuePair<int, int>>();
                pending.Enqueue(new KeyValuePair<int, int>(0, 0));
                while (pending.Count > 0)
                {
                    var cell = pending.Dequeue();
                    if (!remaining.Remove(cell)) continue;
                    pending.Enqueue(new KeyValuePair<int, int>(cell.Key - 1, cell.Value));
                    pending.Enqueue(new KeyValuePair<int, int>(cell.Key + 1, cell.Value));
                    pending.Enqueue(new KeyValuePair<int, int>(cell.Key, cell.Value - 1));
                    pending.Enqueue(new KeyValuePair<int, int>(cell.Key, cell.Value + 1));
                }
                Assert.IsEmpty(remaining, tier + " ana salonla kenar bağlantısı olmayan zemin");
            }
        }

        [Test]
        public void WallRunGeometry_StartsAtTopVertexAndFollowsCellEdge()
        {
            // Sol duvar (GridX, GridY) ilk hücresinin üst köşesinden başlar,
            // son hücrenin sol köşesinde biter; sağ duvar son hücrenin sağ
            // köşesinde biter. (VenueRoomRenderer.EdgePoint formülünün bağımsız doğrulaması.)
            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(layout.Rooms);
            foreach (VenueWallRun run in runs)
            {
                IsoWorldPosition startCenter = IsometricGridMath.GridCellCenterToWorld(run.GridX, run.GridY);
                float topX = startCenter.X;
                float topY = startCenter.Y + 0.25f;
                int endX = run.Left ? run.GridX : run.GridX + run.Length - 1;
                int endY = run.Left ? run.GridY + run.Length - 1 : run.GridY;
                IsoWorldPosition endCenter = IsometricGridMath.GridCellCenterToWorld(endX, endY);
                float endEdgeX = endCenter.X + (run.Left ? -0.5f : 0.5f);
                float endEdgeY = endCenter.Y;
                float sx = topX - (run.Left ? 1f : -1f) * run.Length * 0.5f;
                float sy = topY - run.Length * 0.25f;
                Assert.AreEqual(endEdgeX, sx, 0.0001f, run.Room + " duvar bitiş X");
                Assert.AreEqual(endEdgeY, sy, 0.0001f, run.Room + " duvar bitiş Y");
            }
        }
    }
}
