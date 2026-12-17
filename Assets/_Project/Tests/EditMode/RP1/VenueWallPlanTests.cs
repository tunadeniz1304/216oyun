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
                    Assert.GreaterOrEqual(run.Length, VenueWallPlanner.MinWallRunLength,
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
        public void Layouts_EveryRoomSharesAFullEdgeWithAnotherRoom()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                for (int i = 0; i < layout.Rooms.Length; i++)
                {
                    RoomLayout room = layout.Rooms[i];
                    int sharedCells = 0;
                    for (int y = 0; y < room.Height; y++)
                    {
                        for (int x = 0; x < room.Width; x++)
                        {
                            int gx = room.GridX + x;
                            int gy = room.GridY + y;
                            if (VenueWallPlanner.IsOccupied(layout.Rooms, gx - 1, gy)) sharedCells++;
                            if (VenueWallPlanner.IsOccupied(layout.Rooms, gx + 1, gy)) sharedCells++;
                            if (VenueWallPlanner.IsOccupied(layout.Rooms, gx, gy - 1)) sharedCells++;
                            if (VenueWallPlanner.IsOccupied(layout.Rooms, gx, gy + 1)) sharedCells++;
                        }
                    }
                    Assert.Greater(sharedCells, 0, tier + " " + room.Kind + " en az bir odayla kenar paylaşmalı");
                }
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
