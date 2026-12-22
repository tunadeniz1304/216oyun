using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// M13-QA-09: ambient konukların hedefleri ve yürüdüğü yol, yerleştirilmiş
    /// eşyaların (masa, koltuk takımı, bar) ve engel hücrelerinin içinden geçmez.
    /// </summary>
    [TestFixture]
    public class AmbientWalkPathTests
    {
        // Ana salona göre (x, y, en, boy): masa, koltuk takımı, bar.
        private static readonly int[][] Items =
        {
            new[] { 3, 3, 2, 2 },
            new[] { 6, 2, 2, 1 },
            new[] { 1, 6, 5, 1 }
        };

        private const int BlockedX = 7;
        private const int BlockedY = 5;

        [Test]
        public void AmbientPaths_NeverCrossPlacedItemCells()
        {
            VenueNightSnapshot snap = MakeSnapshot();
            RoomLayout main = MainHall();
            VenueWalkGrid grid = VenueCrowdPlanner.BuildAmbientWalkGrid(snap, VenueTier.Tier1);
            List<VenueWanderTarget> targets = VenueCrowdPlanner.BuildAmbientWanderTargets(snap, VenueTier.Tier1);
            var starts = new List<Vector2>();
            foreach (var a in VenueCrowdPlanner.BuildAmbientAssignments(snap, VenueTier.Tier1, 3, 11))
                if (!a.IsStaff) starts.Add(new Vector2(a.WorldX, a.WorldY));
            Assert.Greater(starts.Count, 0);
            foreach (var t in targets)
            {
                Assert.IsFalse(IsBlocked(main, new Vector2(t.WorldX, t.WorldY)), "hedef eşya hücresinde");
                starts.Add(new Vector2(t.WorldX, t.WorldY));
            }

            int paths = 0;
            int straightLineCrossings = 0;
            foreach (Vector2 from in starts)
            {
                Assert.IsFalse(IsBlocked(main, from), "başlangıç eşya hücresinde");
                foreach (var t in targets)
                {
                    var to = new Vector2(t.WorldX, t.WorldY);
                    if (SegmentCrosses(main, from, to)) straightLineCrossings++;
                    IsoWorldPosition[] path = grid.FindPath(from.x, from.y, to.x, to.y);
                    if (path == null) continue;
                    paths++;
                    Vector2 previous = from;
                    foreach (IsoWorldPosition p in path)
                    {
                        var next = new Vector2(p.X, p.Y);
                        Assert.IsFalse(SegmentCrosses(main, previous, next),
                            "yol eşyanın içinden geçiyor: " + from + " -> " + to);
                        previous = next;
                    }
                    Assert.AreEqual(to.x, previous.x, 0.0001f);
                    Assert.AreEqual(to.y, previous.y, 0.0001f);
                }
            }
            Assert.Greater(paths, 0, "yol üretilmeli");
            Assert.Greater(straightLineCrossings, 0, "yerleşim düz çizgiyi kesmeli, yoksa test anlamsız");
        }

        [Test]
        public void FindPath_ReturnsNull_WhenTargetIsInsideAnItem()
        {
            VenueNightSnapshot snap = MakeSnapshot();
            RoomLayout main = MainHall();
            VenueWalkGrid grid = VenueCrowdPlanner.BuildAmbientWalkGrid(snap, VenueTier.Tier1);
            VenueWanderTarget start = VenueCrowdPlanner.BuildAmbientWanderTargets(snap, VenueTier.Tier1)[0];
            IsoWorldPosition inside = IsometricGridMath.GridCellCenterToWorld(main.GridX + 3, main.GridY + 3);
            Assert.IsNull(grid.FindPath(start.WorldX, start.WorldY, inside.X, inside.Y));
        }

        [Test]
        public void CustomerView_WalkPath_StaysOutOfItemCells()
        {
            VenueNightSnapshot snap = MakeSnapshot();
            RoomLayout main = MainHall();
            VenueWalkGrid grid = VenueCrowdPlanner.BuildAmbientWalkGrid(snap, VenueTier.Tier1);
            // Masanın iki karşı yanı: düz çizgi masanın içinden geçer.
            IsoWorldPosition from = IsometricGridMath.GridCellCenterToWorld(main.GridX + 2, main.GridY + 3);
            IsoWorldPosition to = IsometricGridMath.GridCellCenterToWorld(main.GridX + 5, main.GridY + 4);
            IsoWorldPosition[] path = grid.FindPath(from.X, from.Y, to.X, to.Y);
            Assert.IsNotNull(path);

            var obj = new GameObject("ambient_walk_test");
            try
            {
                obj.AddComponent<SpriteRenderer>();
                CustomerView view = obj.AddComponent<CustomerView>();
                var start = new Vector3(from.X, from.Y, 0f);
                view.Configure(1, "test", null, Color.white, start, start, 0);
                var points = new Vector3[path.Length];
                for (int i = 0; i < path.Length; i++) points[i] = new Vector3(path[i].X, path[i].Y, 0f);
                view.WalkPath(points);
                for (int step = 0; step < 2000 && view.IsMoving; step++)
                {
                    view.Advance(0.02f);
                    Assert.IsFalse(IsBlocked(main, view.GroundPosition), "konuk eşyanın içinde");
                }
                Assert.IsFalse(view.IsMoving);
                Assert.Less(Vector3.Distance(view.GroundPosition, points[points.Length - 1]), 0.001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }

        private static bool SegmentCrosses(RoomLayout main, Vector2 from, Vector2 to)
        {
            for (int i = 0; i <= 100; i++)
                if (IsBlocked(main, Vector2.Lerp(from, to, i / 100f))) return true;
            return false;
        }

        private static bool IsBlocked(RoomLayout main, Vector2 world)
        {
            IsometricGridMath.WorldToGrid(world.x, world.y, out float gx, out float gy);
            int x = (int)Math.Round(gx) - main.GridX;
            int y = (int)Math.Round(gy) - main.GridY;
            if (x == BlockedX && y == BlockedY) return true;
            foreach (int[] item in Items)
                if (x >= item[0] && x < item[0] + item[2] && y >= item[1] && y < item[1] + item[3]) return true;
            return false;
        }

        private static RoomLayout MainHall()
        {
            Assert.IsTrue(VenueLayoutDefaults.GetLayout(VenueTier.Tier1)
                .TryGetRoom(RoomKind.MainHall, out RoomLayout main));
            return main;
        }

        private static VenueNightSnapshot MakeSnapshot()
        {
            var room = new RoomInstanceState
            {
                RoomDefinitionId = VenueLayoutDefaults.MainHallId,
                Kind = RoomKind.MainHall,
                GridWidth = 10,
                GridHeight = 8
            };
            for (int i = 0; i < Items.Length; i++)
            {
                room.Placements.Add(new ItemPlacementState
                {
                    PlacementId = "p_" + i,
                    ItemDefinitionId = "hilo_table",
                    GameKind = GameKind.HiLo,
                    GridX = Items[i][0],
                    GridY = Items[i][1],
                    WidthCells = Items[i][2],
                    HeightCells = Items[i][3]
                });
            }
            room.BlockedCells.Add(new GridCellState { X = BlockedX, Y = BlockedY });
            var venue = new VenueInstanceState { Tier = VenueTier.Tier1 };
            venue.Rooms.Add(room);
            return new VenueNightSnapshot { Tier = VenueTier.Tier1, Venue = venue };
        }
    }
}
