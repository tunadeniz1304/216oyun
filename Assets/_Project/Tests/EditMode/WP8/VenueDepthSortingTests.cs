using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.WP8
{
    /// <summary>
    /// FP-C (VEN-V-05 / VEN-V-12 / VEN-V-19): mekân derinlik sıralaması.
    /// Duvar parçası, kapsadığı hücre sayısından bağımsız olarak kendi odasındaki
    /// hiçbir kişi/eşyanın önüne geçmez; açıklık oturduğu duvarın üstünde ama oda
    /// içeriğinin altında çizilir ve sol duvarda aynalanır; aynı odada farklı
    /// hücrelerdeki eşyalar aynı sırayı paylaşmaz ve öndeki komşu her zaman önde
    /// çizilir. Öndeki bir odanın duvarı, arkasında kalan içeriği örtmeye devam eder.
    /// </summary>
    public class VenueDepthSortingTests
    {
        private static readonly VenueTier[] AllTiers =
        {
            VenueTier.Tier1, VenueTier.Tier2, VenueTier.Tier3
        };

        private static int Footprint(RoomLayout room, int localX, int localY)
        {
            return IsometricGridMath.GetSortingOrder(localX, localY, 1, 1)
                + IsometricGridMath.RoomSortingOffset(room.GridX, room.GridY);
        }

        /// <summary>
        /// Hücrede durabilecek kişi/eşyanın en küçük sırası: eşya, krupiye (planlayıcıdaki
        /// en küçük kişi ofseti −2), dekoratif kalabalık ve yürüyen/oturan müşteri.
        /// </summary>
        private static int LowestContentOrder(RoomLayout room, int localX, int localY)
        {
            int gx = room.GridX + localX;
            int gy = room.GridY + localY;
            int footprint = Footprint(room, localX, localY);
            int item = VenueSorting.ItemOrder(footprint);
            int dealer = VenueSorting.PersonOrder(footprint, -2);
            int ambient = VenueSorting.PersonOrder(IsometricGridMath.GetSortingOrder(gx, gy), 1);
            int walking = VenueSorting.WalkingOrder(IsometricGridMath.GridCellCenterToWorld(gx, gy).Y);
            return Math.Min(Math.Min(item, dealer), Math.Min(ambient, walking));
        }

        /// <summary>Hücredeki kişi/eşyanın en büyük sırası (durum balonu hariç).</summary>
        private static int HighestContentOrder(RoomLayout room, int localX, int localY)
        {
            int gx = room.GridX + localX;
            int gy = room.GridY + localY;
            int footprint = Footprint(room, localX, localY);
            int seated = VenueSorting.PersonOrder(footprint, 2);
            int ambient = VenueSorting.PersonOrder(IsometricGridMath.GetSortingOrder(gx, gy), 1);
            int walking = VenueSorting.WalkingOrder(IsometricGridMath.GridCellCenterToWorld(gx, gy).Y);
            return Math.Max(Math.Max(VenueSorting.ItemOrder(footprint), seated), Math.Max(ambient, walking));
        }

        private static int LowestContentOrder(RoomLayout room)
        {
            int lowest = int.MaxValue;
            for (int y = 0; y < room.Height; y++)
                for (int x = 0; x < room.Width; x++)
                    lowest = Math.Min(lowest, LowestContentOrder(room, x, y));
            return lowest;
        }

        private static VenueInstanceState FullVenue(VenueTier tier)
        {
            var venue = new VenueInstanceState { Tier = tier, Rooms = new List<RoomInstanceState>() };
            foreach (RoomLayout room in VenueLayoutDefaults.GetLayout(tier).Rooms)
            {
                venue.Rooms.Add(new RoomInstanceState
                {
                    RoomInstanceId = "r-" + room.Kind,
                    RoomDefinitionId = room.RoomDefinitionId,
                    Kind = room.Kind,
                    GridWidth = room.Width,
                    GridHeight = room.Height,
                    Placements = new List<ItemPlacementState>()
                });
            }
            return venue;
        }

        private static bool TryFindCoveringRun(IList<VenueWallRun> runs, VenueOpeningPlan opening,
            out VenueWallRun covering, out int cellIndex)
        {
            foreach (VenueWallRun run in runs)
            {
                if (run.Left != opening.Left) continue;
                int along = run.Left ? opening.CellY - run.GridY : opening.CellX - run.GridX;
                bool onLine = run.Left ? opening.CellX == run.GridX : opening.CellY == run.GridY;
                if (!onLine || along < 0 || along >= run.Length) continue;
                covering = run;
                cellIndex = along;
                return true;
            }
            covering = default(VenueWallRun);
            cellIndex = -1;
            return false;
        }

        private static int Max(int[] values)
        {
            int max = int.MinValue;
            foreach (int v in values) max = Math.Max(max, v);
            return max;
        }

        [Test]
        public void WallPieces_StayBehindEveryPersonAndItemInTheirRoom_T1toT3()
        {
            foreach (VenueTier tier in AllTiers)
            {
                RoomLayout[] rooms = VenueLayoutDefaults.GetLayout(tier).Rooms;
                List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(rooms);
                Assert.Greater(runs.Count, 0);
                foreach (VenueWallRun run in runs)
                {
                    int[] pieces = VenueRoomRenderer.WallPieceSortingOrders(run);
                    Assert.AreEqual(VenueRoomRenderer.WallPieceCount(run), pieces.Length);
                    RoomLayout room = rooms[run.RoomIndex];
                    for (int y = 0; y < room.Height; y++)
                    {
                        for (int x = 0; x < room.Width; x++)
                        {
                            int content = LowestContentOrder(room, x, y);
                            for (int i = 0; i < pieces.Length; i++)
                            {
                                Assert.Less(pieces[i], content,
                                    tier + " " + run.Room + (run.Left ? " sol" : " sağ") + " duvar parçası " + i
                                    + "/" + pieces.Length + " (" + pieces[i] + ") oda hücresindeki (" + x + "," + y
                                    + ") kişi/eşyanın (" + content + ") önüne geçmemeli");
                            }
                        }
                    }
                }

                // Planlayıcının gerçek dekoratif kalabalığı da kendi odasının duvarlarının önünde.
                VenueInstanceState venue = FullVenue(tier);
                var snapshot = new VenueNightSnapshot
                {
                    Venue = venue,
                    Tier = tier,
                    WorkingStaff = new List<StaffMemberState>(),
                    AllPlacements = new List<VenuePlacementSnapshot>(),
                    ActiveGamePlacements = new List<VenuePlacementSnapshot>()
                };
                List<VenueAmbientAssignment> figures = VenueCrowdPlanner.BuildAmbientAssignments(snapshot, tier, 7, 100);
                Assert.Greater(figures.Count, 0, tier + " dekoratif kalabalık");
                foreach (VenueAmbientAssignment figure in figures)
                {
                    IsometricGridMath.WorldToGrid(figure.WorldX, figure.WorldY, out float fx, out float fy);
                    int cx = (int)Math.Round(fx);
                    int cy = (int)Math.Round(fy);
                    foreach (VenueWallRun run in runs)
                    {
                        RoomLayout room = rooms[run.RoomIndex];
                        if (cx < room.GridX || cy < room.GridY || cx >= room.GridX + room.Width
                            || cy >= room.GridY + room.Height) continue;
                        foreach (int piece in VenueRoomRenderer.WallPieceSortingOrders(run))
                            Assert.Less(piece, figure.SortingOrder,
                                tier + " " + run.Room + " duvarı (" + cx + "," + cy + ") figürünü kesmemeli");
                    }
                }
            }
        }

        [Test]
        public void Openings_DrawAboveTheirWallPiece_BelowRoomContent_AndMirrorOnLeftWall_T1toT3()
        {
            bool sawLeftOpening = false;
            foreach (VenueTier tier in AllTiers)
            {
                RoomLayout[] rooms = VenueLayoutDefaults.GetLayout(tier).Rooms;
                List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(rooms);
                List<VenueOpeningPlan> openings = VenueCrowdPlanner.BuildOpenings(FullVenue(tier), tier);
                Assert.Greater(openings.Count, 0);
                foreach (VenueOpeningPlan opening in openings)
                {
                    string label = tier + " " + opening.Room + " " + opening.Kind + (opening.Left ? "L" : "R")
                        + "(" + opening.CellX + "," + opening.CellY + ")";
                    Assert.IsTrue(TryFindCoveringRun(runs, opening, out VenueWallRun run, out int cellIndex),
                        label + " çizilen bir duvara oturmalı");
                    int[] pieces = VenueRoomRenderer.WallPieceSortingOrders(run);
                    int coveringPiece = Math.Min(pieces.Length - 1, (int)((cellIndex + 0.5f) * pieces.Length / run.Length));
                    int order = VenueRoomRenderer.OpeningSortingOrder(opening, runs);
                    Assert.Greater(order, pieces[coveringPiece], label + " kapsayan duvar parçasının üstünde");
                    Assert.Greater(order, Max(pieces), label + " duvar hattının hiçbir parçası açıklığı örtmemeli");
                    Assert.Less(order, LowestContentOrder(rooms[opening.RoomIndex]),
                        label + " oda içeriği (kişi/eşya) açıklığın önünde kalmalı");
                    Assert.AreEqual(opening.Left, VenueRoomRenderer.OpeningFlipX(opening),
                        label + " sol duvardaki açıklık aynalanmalı, sağdaki aynalanmamalı");
                    if (opening.Left) sawLeftOpening = true;
                }
            }
            Assert.IsTrue(sawLeftOpening, "en az bir sol duvar açıklığı (pencere/kapı) denenmeli");

            // Ön Paravan kapısı (T1, sol duvar) kendi duvarının üstünde çizilir.
            RoomLayout[] t1 = VenueLayoutDefaults.GetLayout(VenueTier.Tier1).Rooms;
            List<VenueWallRun> t1Runs = VenueWallPlanner.BuildWallRuns(t1);
            VenueOpeningPlan paravanDoor = VenueCrowdPlanner.BuildOpenings(FullVenue(VenueTier.Tier1), VenueTier.Tier1)
                .Find(o => o.Room == RoomKind.FrontParavan && o.Kind == VenueOpeningKind.Door);
            Assert.AreEqual(RoomKind.FrontParavan, paravanDoor.Room, "T1 Ön Paravan kapısı çizilmeli");
            Assert.IsTrue(paravanDoor.Left);
            Assert.IsTrue(TryFindCoveringRun(t1Runs, paravanDoor, out VenueWallRun paravanWall, out _));
            Assert.Greater(VenueRoomRenderer.OpeningSortingOrder(paravanDoor, t1Runs),
                Max(VenueRoomRenderer.WallPieceSortingOrders(paravanWall)), "Ön Paravan kapısı duvarın üstünde");
            Assert.IsTrue(VenueRoomRenderer.OpeningFlipX(paravanDoor));
        }

        [Test]
        public void ItemOrders_NeverTieAcrossCells_AndKeepIsometricDepth_T1toT3()
        {
            // VEN-V-19 kanıtı: slot (0,2) ile kasa (1,1) aynı diyagonalde; ekranda sağdaki (1,1) önde.
            Assert.Greater(IsometricGridMath.GetSortingOrder(1, 1, 1, 1), IsometricGridMath.GetSortingOrder(0, 2, 1, 1));

            foreach (VenueTier tier in AllTiers)
            {
                RoomLayout[] rooms = VenueLayoutDefaults.GetLayout(tier).Rooms;
                var global = new Dictionary<(int, int), int>();
                var owner = new Dictionary<(int, int), RoomKind>();
                foreach (RoomLayout room in rooms)
                {
                    var seen = new Dictionary<int, (int, int)>();
                    for (int y = 0; y < room.Height; y++)
                    {
                        for (int x = 0; x < room.Width; x++)
                        {
                            int order = Footprint(room, x, y);
                            Assert.IsFalse(seen.TryGetValue(order, out var other),
                                tier + " " + room.Kind + " (" + x + "," + y + ") ile " + other
                                + " aynı sortingOrder'ı (" + order + ") paylaşmamalı");
                            seen[order] = (x, y);
                            // Çok hücreli footprint, en öndeki köşe hücresinin sırasını alır.
                            if (x > 0 && y > 0)
                                Assert.AreEqual(order, IsometricGridMath.GetSortingOrder(x - 1, y - 1, 2, 2)
                                    + IsometricGridMath.RoomSortingOffset(room.GridX, room.GridY));
                            global[(room.GridX + x, room.GridY + y)] = order;
                            owner[(room.GridX + x, room.GridY + y)] = room.Kind;
                        }
                    }
                }

                // İzometrik derinlik: öndeki komşu (x+1 / y+1) oda sınırlarında da her zaman
                // daha büyük sırada. Aynı diyagonalde sağdaki komşu (x+1, y-1) oda içinde önde;
                // eşitlik kırıcı oda-yerel koordinattan hesaplandığı için oda sınırındaki aynı
                // diyagonal komşular (eşit derinlik) bu pakette denetlenmez.
                foreach (KeyValuePair<(int, int), int> cell in global)
                {
                    (int cx, int cy) = cell.Key;
                    foreach ((int dx, int dy) in new[] { (1, 0), (0, 1), (1, -1) })
                    {
                        if (!global.TryGetValue((cx + dx, cy + dy), out int front)) continue;
                        if (dy < 0 && owner[(cx + dx, cy + dy)] != owner[cell.Key]) continue;
                        Assert.Greater(front, cell.Value,
                            tier + " (" + (cx + dx) + "," + (cy + dy) + ") hücresi (" + cx + "," + cy + ") önünde çizilmeli");
                    }
                }
            }
        }

        [Test]
        public void FrontRoomWall_StillHidesContentBehindIt()
        {
            // Ön paravan ana salonun önüne ve sağına kaymış eski yerleşim: paravanın sol
            // duvarı (x=2) ana salonun (0,7) köşesinin önünde durur. Duvar sırasını oda
            // içeriğinin altına çekmek bu arka içeriği duvarın önüne geçirmemeli.
            var rooms = new[]
            {
                new RoomLayout(RoomKind.MainHall, "main_hall", 0, 0, 10, 8),
                new RoomLayout(RoomKind.FrontParavan, "front_paravan", 2, 8, 5, 4)
            };
            var layouts = new List<RoomLayout[]> { rooms };
            foreach (VenueTier tier in AllTiers) layouts.Add(VenueLayoutDefaults.GetLayout(tier).Rooms);

            int hidden = 0;
            foreach (RoomLayout[] layout in layouts)
            {
                foreach (VenueWallRun run in VenueWallPlanner.BuildWallRuns(layout))
                {
                    int lowestPiece = int.MaxValue;
                    foreach (int piece in VenueRoomRenderer.WallPieceSortingOrders(run))
                        lowestPiece = Math.Min(lowestPiece, piece);
                    foreach (RoomLayout room in layout)
                    {
                        for (int y = 0; y < room.Height; y++)
                        {
                            for (int x = 0; x < room.Width; x++)
                            {
                                if (!IsOccludedBy(run, room.GridX + x, room.GridY + y)) continue;
                                hidden++;
                                Assert.Less(HighestContentOrder(room, x, y), lowestPiece,
                                    run.Room + " duvarının arkasındaki " + room.Kind + " (" + x + "," + y
                                    + ") içeriği duvarın önüne geçmemeli");
                            }
                        }
                    }
                }
            }
            Assert.Greater(hidden, 0, "duvar arkasında kalan en az bir hücre denenmeli");
        }

        /// <summary>
        /// Hücreden kameraya giden izometrik ışın (+x,+y) duvar düzlemini duvarın
        /// kapsadığı aralıkta kesiyorsa hücre duvarın arkasındadır.
        /// </summary>
        private static bool IsOccludedBy(VenueWallRun run, int x, int y)
        {
            if (run.Left)
            {
                if (x >= run.GridX) return false;
                float hit = y + (run.GridX - 0.5f - x);
                return hit > run.GridY - 0.5f && hit < run.GridY + run.Length - 0.5f;
            }
            if (y >= run.GridY) return false;
            float hitX = x + (run.GridY - 0.5f - y);
            return hitX > run.GridX - 0.5f && hitX < run.GridX + run.Length - 0.5f;
        }
    }
}
