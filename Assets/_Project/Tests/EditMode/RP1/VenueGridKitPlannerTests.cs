using System.Collections.Generic;
using System.Linq;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.RP1
{
    /// <summary>
    /// M13 A paketi: grid kit parça planlayıcısı (saf C#). Parça sayıları, pivot dünya
    /// konumları, çizim sırası sözleşmesi, stil çözümü ve uç durumlar.
    /// </summary>
    public class VenueGridKitPlannerTests
    {
        private const float Eps = 1e-5f;

        private static List<VenueGridKitPiece> Of(List<VenueGridKitPiece> all, VenueGridKitPieceKind kind)
        {
            return all.Where(p => p.Kind == kind).ToList();
        }

        private static int Count(List<VenueGridKitPiece> all, VenueGridKitPieceKind kind)
        {
            return all.Count(p => p.Kind == kind);
        }

        // Elmas köşeleri (EdgePoint ile aynı kural): üst, sol, sağ.
        private static void Vertices(int x, int y, out float cx, out float cy)
        {
            cx = (x - y) * 0.5f;
            cy = -(x + y) * 0.25f;
        }

        [Test]
        public void MainHall10x8_PieceCounts()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 8, "warm_wood");
            Assert.AreEqual(80, Count(plan, VenueGridKitPieceKind.Floor));
            Assert.AreEqual(8, Count(plan, VenueGridKitPieceKind.WallLeft), "sol duvar y boyunca = oda yüksekliği");
            Assert.AreEqual(9, Count(plan, VenueGridKitPieceKind.WallRight), "sağ duvarın 1 hücresi kapı segmenti");
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallRightDoor), "ana kapı sağ duvarda 1 hücre");
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallLeftDoor), "ana kapı sağ duvarda");
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallLeftEnd));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallRightEnd));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.CornerInner));
            Assert.AreEqual(80 + 8 + 10 + 3, plan.Count, "kapı segmentin yerine geçer, toplam parça sayısı değişmez");
            var door = Of(plan, VenueGridKitPieceKind.WallRightDoor).Single();
            Assert.AreEqual((5, 0), (door.CellX, door.CellY), "kapı hücresi = sağ duvar Width/2");
            Assert.IsFalse(plan.Any(p => p.Kind == VenueGridKitPieceKind.WallRight && p.CellX == 5 && p.CellY == 0),
                "kapı hücresinde düz duvar segmenti olmamalı");
        }

        [Test]
        public void MainHall10x10_PieceCounts()
        {
            // M13-G: Tier-1 ana salon kanonik boyutu 10x10.
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 10, "warm_wood");
            Assert.AreEqual(100, Count(plan, VenueGridKitPieceKind.Floor));
            Assert.AreEqual(10, Count(plan, VenueGridKitPieceKind.WallLeft));
            Assert.AreEqual(9, Count(plan, VenueGridKitPieceKind.WallRight));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallRightDoor));
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallLeftDoor));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallLeftEnd));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallRightEnd));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.CornerInner));
            Assert.AreEqual(100 + 10 + 10 + 3, plan.Count, "kapı bir düz sağ segmentin yerine geçer");
            var door = Of(plan, VenueGridKitPieceKind.WallRightDoor).Single();
            Assert.AreEqual((5, 0), (door.CellX, door.CellY), "10x10 ana salon kapısı (5,0)");
            Assert.IsFalse(plan.Any(p => p.Kind == VenueGridKitPieceKind.WallRight && p.CellX == 5 && p.CellY == 0));
            var le = Of(plan, VenueGridKitPieceKind.WallLeftEnd).Single();
            var re = Of(plan, VenueGridKitPieceKind.WallRightEnd).Single();
            Assert.AreEqual((0, 9), (le.CellX, le.CellY));
            Assert.AreEqual((9, 0), (re.CellX, re.CellY));
        }

        [Test]
        public void MainHallDefaultDoor_IsRightWallWidthHalf_AndMatchesWallPlannerPreferredCell()
        {
            var room = new RoomLayout(RoomKind.MainHall, VenueLayoutDefaults.MainHallId, 0, 0, 10, 10);
            var rooms = new[] { room };
            List<VenueOpeningPlan> openings = VenueWallPlanner.BuildOpenings(rooms, VenueWallPlanner.BuildWallRuns(rooms));
            VenueOpeningPlan door = openings.Single(o => o.Room == RoomKind.MainHall && o.Kind == VenueOpeningKind.Door);
            Assert.AreEqual(false, door.Left, "ana kapı sağ duvarda");
            var plan = VenueGridKitPlanner.Plan(room, "warm_wood");
            var doorPiece = Of(plan, VenueGridKitPieceKind.WallRightDoor).Single();
            Assert.AreEqual((door.CellX, door.CellY), (doorPiece.CellX, doorPiece.CellY), "parametresiz varsayılan kapı hücresi");
            Assert.IsFalse(plan.Any(p => p.Kind == VenueGridKitPieceKind.WallRight
                && p.CellX == door.CellX && p.CellY == door.CellY), "aynı hücrede düz segment yok");
            Assert.IsFalse(plan.Any(p => p.Kind == VenueGridKitPieceKind.WallLeftDoor), "pencere/başka kapı yok");
            // Başka oda türü kapı parçası almaz (yalnız ana salon).
            var bar = new RoomLayout(RoomKind.Bar, "bar", 10, 0, 6, 5);
            var barPlan = VenueGridKitPlanner.Plan(bar, "warm_wood");
            Assert.IsFalse(barPlan.Any(p => p.Kind == VenueGridKitPieceKind.WallLeftDoor
                || p.Kind == VenueGridKitPieceKind.WallRightDoor), "bar odasında kapı parçası yok");
            Assert.AreEqual(6, Count(barPlan, VenueGridKitPieceKind.WallRight), "barın sağ duvarı düz segmentlerle tam");
        }

        private static VenueOpeningPlan Door(bool left, int cellX, int cellY)
        {
            return new VenueOpeningPlan
            {
                Room = RoomKind.MainHall,
                Kind = VenueOpeningKind.Door,
                Left = left,
                CellX = cellX,
                CellY = cellY,
                DiagonalSum = cellX + cellY
            };
        }

        [TestCase(6)]
        [TestCase(4)]
        public void ExplicitRightDoor_ReplacesRequestedCell_MovesAwayFromDefault(int cellX)
        {
            var room = new RoomLayout(RoomKind.MainHall, VenueLayoutDefaults.MainHallId, 0, 0, 10, 10);
            var plan = VenueGridKitPlanner.Plan(room, "warm_wood", Door(false, cellX, 0));
            Assert.AreEqual(123, plan.Count, "kapı segmentin yerine geçer, toplam parça sayısı değişmez");
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallRightDoor));
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallLeftDoor));
            Assert.AreEqual(9, Count(plan, VenueGridKitPieceKind.WallRight));
            var doorPiece = Of(plan, VenueGridKitPieceKind.WallRightDoor).Single();
            Assert.AreEqual((cellX, 0), (doorPiece.CellX, doorPiece.CellY), "kapı dışarıdan verilen hücrede");
            Assert.IsFalse(plan.Any(p => p.Kind == VenueGridKitPieceKind.WallRight && p.CellX == cellX && p.CellY == 0),
                "kapı hücresinde düz sağ segment yok");
            Assert.IsTrue(plan.Any(p => p.Kind == VenueGridKitPieceKind.WallRight && p.CellX == 5 && p.CellY == 0),
                "terk edilen varsayılan (5,0) hücresi düz segment oldu");
        }

        [Test]
        public void ExplicitLeftDoor_At0_3_ReplacesLeftSegment()
        {
            var room = new RoomLayout(RoomKind.MainHall, VenueLayoutDefaults.MainHallId, 0, 0, 10, 10);
            var plan = VenueGridKitPlanner.Plan(room, "warm_wood", Door(true, 0, 3));
            Assert.AreEqual(123, plan.Count, "kapı segmentin yerine geçer, toplam parça sayısı değişmez");
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallLeftDoor));
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallRightDoor));
            Assert.AreEqual(9, Count(plan, VenueGridKitPieceKind.WallLeft));
            Assert.AreEqual(10, Count(plan, VenueGridKitPieceKind.WallRight));
            var doorPiece = Of(plan, VenueGridKitPieceKind.WallLeftDoor).Single();
            Assert.AreEqual((0, 3), (doorPiece.CellX, doorPiece.CellY), "sol duvar kapısı verilen hücrede");
            Assert.IsFalse(plan.Any(p => p.Kind == VenueGridKitPieceKind.WallLeft && p.CellX == 0 && p.CellY == 3),
                "kapı hücresinde düz sol segment yok");
            Assert.IsFalse(plan.Any(p => p.Kind == VenueGridKitPieceKind.WallRightDoor),
                "sağ duvarın tamamı düz segment");
        }

        [Test]
        public void ExplicitNoDoor_LeavesBothWallsStraight()
        {
            var room = new RoomLayout(RoomKind.MainHall, VenueLayoutDefaults.MainHallId, 0, 0, 10, 10);
            var plan = VenueGridKitPlanner.Plan(room, "warm_wood", (VenueOpeningPlan?)null);
            Assert.AreEqual(123, plan.Count, "kapı yokken toplam parça sayısı değişmez");
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallLeftDoor));
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallRightDoor));
            Assert.AreEqual(10, Count(plan, VenueGridKitPieceKind.WallLeft));
            Assert.AreEqual(10, Count(plan, VenueGridKitPieceKind.WallRight));
        }

        [Test]
        public void ExplicitRightDoor_OutsideRoomWall_IsIgnored()
        {
            var room = new RoomLayout(RoomKind.MainHall, VenueLayoutDefaults.MainHallId, 0, 0, 10, 10);
            var plan = VenueGridKitPlanner.Plan(room, "warm_wood", Door(false, 99, 0));
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallRightDoor));
            Assert.AreEqual(10, Count(plan, VenueGridKitPieceKind.WallRight));
        }

        [Test]
        public void FloorPieces_AreOnePerCell_AtCellCenters()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 8, null);
            var floors = Of(plan, VenueGridKitPieceKind.Floor);
            Assert.AreEqual(80, floors.Select(f => (f.CellX, f.CellY)).Distinct().Count());
            foreach (var f in floors)
            {
                Assert.That(f.CellX, Is.InRange(0, 9));
                Assert.That(f.CellY, Is.InRange(0, 7));
                IsoWorldPosition c = IsometricGridMath.GridCellCenterToWorld(f.CellX, f.CellY);
                Assert.AreEqual(c.X, f.WorldX, Eps);
                Assert.AreEqual(c.Y, f.WorldY, Eps);
            }
        }

        [Test]
        public void LeftWall_RunsAlongX0Line_PivotAtUpperLeftEdgeMidpoint()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 8, null);
            var walls = Of(plan, VenueGridKitPieceKind.WallLeft);
            for (int k = 0; k < 8; k++)
            {
                var w = walls[k];
                Assert.AreEqual(0, w.CellX);
                Assert.AreEqual(k, w.CellY);
                Vertices(0, k, out float cx, out float cy);
                // üst köşe (cx, cy+0.25) ile sol köşe (cx-0.5, cy) orta noktası
                Assert.AreEqual((cx + cx - 0.5f) * 0.5f, w.WorldX, Eps);
                Assert.AreEqual((cy + 0.25f + cy) * 0.5f, w.WorldY, Eps);
                Assert.AreEqual(cx - 0.25f, w.WorldX, Eps);
                Assert.AreEqual(cy + 0.125f, w.WorldY, Eps);
            }
        }

        [Test]
        public void RightWall_RunsAlongY0Line_PivotAtUpperRightEdgeMidpoint()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 8, null);
            var walls = plan.Where(p => p.Kind == VenueGridKitPieceKind.WallRight
                || p.Kind == VenueGridKitPieceKind.WallRightDoor).OrderBy(p => p.CellX).ToList();
            Assert.AreEqual(10, walls.Count, "9 düz segment + 1 kapı segmenti");
            for (int k = 0; k < 10; k++)
            {
                var w = walls[k];
                Assert.AreEqual(k, w.CellX);
                Assert.AreEqual(0, w.CellY);
                Assert.AreEqual(k == 5 ? VenueGridKitPieceKind.WallRightDoor : VenueGridKitPieceKind.WallRight, w.Kind);
                Vertices(k, 0, out float cx, out float cy);
                Assert.AreEqual((cx + cx + 0.5f) * 0.5f, w.WorldX, Eps);
                Assert.AreEqual((cy + 0.25f + cy) * 0.5f, w.WorldY, Eps);
                Assert.AreEqual(cx + 0.25f, w.WorldX, Eps);
                Assert.AreEqual(cy + 0.125f, w.WorldY, Eps);
            }
        }

        [Test]
        public void WallSegments_StepSixtyFourByThirtyTwoPixels()
        {
            const float px = 1f / VenueGridKitMetrics.PixelsPerUnit;
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 8, null);
            var left = Of(plan, VenueGridKitPieceKind.WallLeft);
            for (int k = 1; k < left.Count; k++)
            {
                Assert.AreEqual(-64 * px, left[k].WorldX - left[k - 1].WorldX, Eps);
                Assert.AreEqual(-32 * px, left[k].WorldY - left[k - 1].WorldY, Eps);
            }
            var right = plan.Where(p => p.Kind == VenueGridKitPieceKind.WallRight
                || p.Kind == VenueGridKitPieceKind.WallRightDoor).OrderBy(p => p.CellX).ToList();
            Assert.AreEqual(10, right.Count);
            for (int k = 1; k < right.Count; k++)
            {
                Assert.AreEqual(64 * px, right[k].WorldX - right[k - 1].WorldX, Eps);
                Assert.AreEqual(-32 * px, right[k].WorldY - right[k - 1].WorldY, Eps);
            }
        }

        [Test]
        public void EndsAndCorner_AtFreeEndsAndBackCorner()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 8, null);

            var le = Of(plan, VenueGridKitPieceKind.WallLeftEnd).Single();
            Assert.AreEqual((0, 7), (le.CellX, le.CellY), "sol uç: duvarın son hücresi (en büyük y)");
            Vertices(0, 7, out float lx, out float ly);
            Assert.AreEqual(lx - 0.5f, le.WorldX, Eps, "hücre sol köşesi");
            Assert.AreEqual(ly, le.WorldY, Eps);

            var re = Of(plan, VenueGridKitPieceKind.WallRightEnd).Single();
            Assert.AreEqual((9, 0), (re.CellX, re.CellY), "sağ uç: duvarın son hücresi (en büyük x)");
            Vertices(9, 0, out float rx, out float ry);
            Assert.AreEqual(rx + 0.5f, re.WorldX, Eps, "hücre sağ köşesi");
            Assert.AreEqual(ry, re.WorldY, Eps);

            var c = Of(plan, VenueGridKitPieceKind.CornerInner).Single();
            Assert.AreEqual((0, 0), (c.CellX, c.CellY));
            Assert.AreEqual(0f, c.WorldX, Eps);
            Assert.AreEqual(0.25f, c.WorldY, Eps, "(0,0) hücresinin üst köşesi");
        }

        [Test]
        public void NonZeroRoomOrigin_ShiftsEverythingByGridCellCenters()
        {
            // Bar slotu (10,0) 6x5; global hücre kullanılır.
            var origin = VenueGridKitPlanner.Plan(0, 0, 6, 5, null);
            var shifted = VenueGridKitPlanner.Plan(10, 0, 6, 5, null);
            Assert.AreEqual(origin.Count, shifted.Count);
            IsoWorldPosition d = IsometricGridMath.GridCellCenterToWorld(10, 0);
            for (int i = 0; i < origin.Count; i++)
            {
                Assert.AreEqual(origin[i].Kind, shifted[i].Kind);
                Assert.AreEqual(origin[i].CellX + 10, shifted[i].CellX);
                Assert.AreEqual(origin[i].WorldX + d.X, shifted[i].WorldX, Eps);
                Assert.AreEqual(origin[i].WorldY + d.Y, shifted[i].WorldY, Eps);
            }
            var roomOverload = VenueGridKitPlanner.Plan(
                new RoomLayout(RoomKind.MainHall, VenueLayoutDefaults.MainHallId, 10, 0, 6, 5), null);
            Assert.AreEqual(shifted.Count, roomOverload.Count);
            for (int i = 0; i < shifted.Count; i++)
            {
                Assert.AreEqual(shifted[i].Kind, roomOverload[i].Kind);
                Assert.AreEqual(shifted[i].SpriteKey, roomOverload[i].SpriteKey);
                Assert.AreEqual(shifted[i].SortingOrder, roomOverload[i].SortingOrder);
            }
            var bar = VenueGridKitPlanner.Plan(new RoomLayout(RoomKind.Bar, "bar", 10, 0, 6, 5), null);
            Assert.AreEqual(shifted.Count, bar.Count, "kapı segmentin yerine geçer, sayı değişmez");
            Assert.IsFalse(bar.Any(p => p.Kind == VenueGridKitPieceKind.WallLeftDoor
                || p.Kind == VenueGridKitPieceKind.WallRightDoor), "başka oda kapı parçası almaz");
            Assert.IsTrue(bar.Any(p => p.Kind == VenueGridKitPieceKind.WallRight && p.CellX == 13 && p.CellY == 0));
        }

        [Test]
        public void WallPieces_StayOnRoomBackBoundary()
        {
            var plan = VenueGridKitPlanner.Plan(3, 2, 5, 4, null);
            foreach (var p in plan)
            {
                switch (p.Kind)
                {
                    case VenueGridKitPieceKind.WallLeft:
                    case VenueGridKitPieceKind.WallLeftDoor:
                    case VenueGridKitPieceKind.WallLeftEnd:
                        Assert.AreEqual(3, p.CellX); Assert.That(p.CellY, Is.InRange(2, 5)); break;
                    case VenueGridKitPieceKind.WallRight:
                    case VenueGridKitPieceKind.WallRightDoor:
                    case VenueGridKitPieceKind.WallRightEnd:
                        Assert.AreEqual(2, p.CellY); Assert.That(p.CellX, Is.InRange(3, 7)); break;
                    case VenueGridKitPieceKind.CornerInner:
                        Assert.AreEqual((3, 2), (p.CellX, p.CellY)); break;
                    default:
                        Assert.That(p.CellX, Is.InRange(3, 7)); Assert.That(p.CellY, Is.InRange(2, 5)); break;
                }
            }
        }

        // ---------------- Sıralama sözleşmesi ----------------

        [TestCase(0, 0, 10, 8)]
        [TestCase(0, 0, 10, 10)]
        [TestCase(10, 5, 4, 4)]
        [TestCase(2, 8, 5, 4)]
        [TestCase(2, 10, 5, 4)]
        // 1xN: sol uç (alt sıra 1) en uçtaki hücrenin eşyasıyla ancak h <= 10'a kadar ayrışır
        // (10'dan uzun odalar yok; en büyük oda 10x10). 12x1 sağ uçta bu sınır yok.
        [TestCase(0, 0, 1, 10)]
        [TestCase(0, 0, 12, 1)]
        public void Sorting_FloorBelowWallBelowItemsAndPeople(int rx, int ry, int w, int h)
        {
            var plan = VenueGridKitPlanner.Plan(rx, ry, w, h, null);
            int maxFloor = plan.Where(p => p.Kind == VenueGridKitPieceKind.Floor).Max(p => p.SortingOrder);
            int minFloor = plan.Where(p => p.Kind == VenueGridKitPieceKind.Floor).Min(p => p.SortingOrder);
            Assert.Greater(minFloor, VenueSorting.BackgroundOrder, "zemin arka planın üstünde");
            var walls = plan.Where(p => p.Kind != VenueGridKitPieceKind.Floor).ToList();
            Assert.Less(maxFloor, walls.Min(p => p.SortingOrder), "zemin < duvar");
            Assert.Less(walls.Max(p => p.SortingOrder), VenueSorting.UiCanvasOrder, "duvar UI canvas'ın altında");

            // Odadaki her hücrede duran 1x1 eşya ve yürüyen/duran kişi, aynı veya daha arka
            // diyagonaldeki her duvar parçasının üstündedir.
            for (int ly = 0; ly < h; ly++)
            {
                for (int lx = 0; lx < w; lx++)
                {
                    int itemOrder = VenueSorting.ItemOrder(
                        IsometricGridMath.GetSortingOrder(lx, ly, 1, 1)
                        + IsometricGridMath.RoomSortingOffset(rx, ry));
                    int personOrder = VenueSorting.PersonOrder(
                        IsometricGridMath.GetSortingOrder(lx, ly) + IsometricGridMath.RoomSortingOffset(rx, ry), -2);
                    int diag = rx + lx + ry + ly;
                    foreach (var wp in walls)
                    {
                        if (wp.CellX + wp.CellY > diag) continue;
                        // Tek istisna: w == h odada (10x10) sağ uç (rx+w-1, ry) ile en uzak sol hücre
                        // (rx, ry+h-1) aynı diyagonaldedir ve sıra değeri eşitlenir (örn. 10x10'da 86).
                        // İkisi ekranın zıt uçlarındadır (sağ uç sağ köşede, hücre sol köşede), piksel
                        // olarak hiç üst üste binmez; bu yüzden eşitlik çizim hatası doğurmaz.
                        bool oppositeEndsTie = wp.Kind == VenueGridKitPieceKind.WallRightEnd
                            && lx == 0 && ly == h - 1 && wp.CellX + wp.CellY == diag;
                        if (oppositeEndsTie)
                        {
                            Assert.GreaterOrEqual(itemOrder, wp.SortingOrder,
                                $"eşya ({lx},{ly}) sağ uç ({wp.CellX},{wp.CellY}) altında kalmamalı (zıt uç, eşitlik serbest)");
                            Assert.GreaterOrEqual(personOrder, wp.SortingOrder,
                                $"kişi ({lx},{ly}) sağ uç ({wp.CellX},{wp.CellY}) altında kalmamalı (zıt uç, eşitlik serbest)");
                            continue;
                        }
                        Assert.Greater(itemOrder, wp.SortingOrder,
                            $"eşya ({lx},{ly}) duvar {wp.Kind} ({wp.CellX},{wp.CellY}) üstünde olmalı");
                        Assert.Greater(personOrder, wp.SortingOrder,
                            $"kişi ({lx},{ly}) duvar {wp.Kind} ({wp.CellX},{wp.CellY}) üstünde olmalı");
                    }
                }
            }
        }

        [Test]
        public void Sorting_Monotonic_BackPiecesBelowFrontPieces()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 8, null);
            foreach (var kind in new[]
            {
                VenueGridKitPieceKind.Floor, VenueGridKitPieceKind.WallLeft, VenueGridKitPieceKind.WallRight,
                VenueGridKitPieceKind.WallLeftDoor, VenueGridKitPieceKind.WallRightDoor
            })
            {
                var parts = Of(plan, kind);
                foreach (var a in parts)
                    foreach (var b in parts)
                        if (a.CellX + a.CellY < b.CellX + b.CellY)
                            Assert.Less(a.SortingOrder, b.SortingOrder, $"{kind}: arkadaki öndekinin altında");
            }
        }

        [Test]
        public void Sorting_WallOrderUsesOwnCellDiagonal_LikeLegacyWallOrder()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 8, null);
            foreach (var p in Of(plan, VenueGridKitPieceKind.WallLeft))
                Assert.AreEqual(VenueSorting.WallOrder(p.CellX + p.CellY) + VenueGridKitSorting.SubOrderLeft, p.SortingOrder);
            foreach (var p in Of(plan, VenueGridKitPieceKind.WallRight))
                Assert.AreEqual(VenueSorting.WallOrder(p.CellX + p.CellY) + VenueGridKitSorting.SubOrderRight, p.SortingOrder);
            foreach (var p in Of(plan, VenueGridKitPieceKind.WallLeftDoor).Concat(Of(plan, VenueGridKitPieceKind.WallRightDoor)))
            {
                int sub = p.Kind == VenueGridKitPieceKind.WallLeftDoor
                    ? VenueGridKitSorting.SubOrderLeft : VenueGridKitSorting.SubOrderRight;
                Assert.AreEqual(VenueSorting.WallOrder(p.CellX + p.CellY) + sub, p.SortingOrder,
                    "kapı, yerine geçtiği segmentin alt sırasını alır");
            }
            Assert.AreEqual(VenueSorting.WallOrder(5) + VenueGridKitSorting.SubOrderLeft,
                VenueGridKitSorting.WallPieceOrder(VenueGridKitPieceKind.WallLeftDoor, 0, 5));
            Assert.AreEqual(VenueSorting.WallOrder(5) + VenueGridKitSorting.SubOrderRight,
                VenueGridKitSorting.WallPieceOrder(VenueGridKitPieceKind.WallRightDoor, 5, 0));
            foreach (var p in Of(plan, VenueGridKitPieceKind.Floor))
                Assert.AreEqual(VenueSorting.FloorOrder + p.CellX + p.CellY, p.SortingOrder);
        }

        [Test]
        public void Sorting_DoorCharacter_CrossesBehindOutsidetoFrontInside()
        {
            // Kapı tek sprite: söve ve lento aynı sortingOrder'da (-955). Karakter dışarıdan
            // (duvar düzleminin arkasından) gelirken kapının altında kalır (kapı onu söve/lento
            // ile örter, açıklıktan görünür); eşiği geçip oda hücresine girince kapının üstündedir.
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 10, null);
            var door = Of(plan, VenueGridKitPieceKind.WallRightDoor).Single();
            Assert.AreEqual((5, 0), (door.CellX, door.CellY));
            Assert.AreEqual(-955, door.SortingOrder, "WallOrder(5) + SubOrderRight = -956 + 1");
            IsoWorldPosition center = IsometricGridMath.GridCellCenterToWorld(5, 0);
            Assert.AreEqual(2.5f, center.X, Eps);
            Assert.AreEqual(-1.25f, center.Y, Eps);
            Assert.AreEqual(2.75f, door.WorldX, Eps, "söve/lento tabanı sağ-üst kenar ortası x");
            Assert.AreEqual(-1.125f, door.WorldY, Eps, "söve/lento tabanı sağ-üst kenar ortası y");
            int insideOrder = VenueSorting.WalkingOrder(-1.25f);
            int thresholdOrder = VenueSorting.WalkingOrder(-1.125f);
            int outsideOrder = VenueSorting.WalkingOrder(-1.0f);
            Assert.AreEqual(-947, insideOrder, "hücre merkezindeki müşteri");
            Assert.AreEqual(-952, thresholdOrder, "eşik (duvar tabanı)");
            Assert.AreEqual(-957, outsideOrder, "duvar arkası (dışarısı)");
            Assert.Greater(insideOrder, door.SortingOrder, "oda içinde karakter kapının (söve/lento) önünde");
            Assert.Greater(thresholdOrder, door.SortingOrder, "eşikte karakter kapının önünde");
            Assert.Less(outsideOrder, door.SortingOrder, "dışarıda karakter kapının arkasında (söve/lento örter)");
            Assert.Greater(VenueSorting.PersonOrder(IsometricGridMath.GetSortingOrder(5, 0), -2),
                door.SortingOrder, "en düşük kişi ofseti (-2) bile kapının üstünde");
            Assert.Less(door.SortingOrder, VenueSorting.UiCanvasOrder);
        }

        [Test]
        public void Sorting_SameCellLeftAndRightWallDiffer_CornerOnTop()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 10, 8, null);
            int left00 = Of(plan, VenueGridKitPieceKind.WallLeft).First(p => p.CellY == 0).SortingOrder;
            int right00 = Of(plan, VenueGridKitPieceKind.WallRight).First(p => p.CellX == 0).SortingOrder;
            int corner = Of(plan, VenueGridKitPieceKind.CornerInner).Single().SortingOrder;
            Assert.Less(left00, right00);
            Assert.Less(right00, corner);
        }

        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(1, 5)]
        [TestCase(5, 1)]
        [TestCase(10, 8)]
        [TestCase(10, 10)]
        public void Sorting_FreeEnds_DrawnAboveTheirLastSegment(int w, int h)
        {
            // Uç parçası son segmentle aynı hücrede ve uç yüzü segmentin üstüne biner; eşit sırada
            // uç segmentin altında kalırsa uç yüzünün ilk sütunları segment renginde görünürdü.
            var plan = VenueGridKitPlanner.Plan(0, 0, w, h, null);
            var le = Of(plan, VenueGridKitPieceKind.WallLeftEnd).Single();
            var re = Of(plan, VenueGridKitPieceKind.WallRightEnd).Single();
            var lastLeft = plan.Single(p => (p.Kind == VenueGridKitPieceKind.WallLeft
                || p.Kind == VenueGridKitPieceKind.WallLeftDoor) && p.CellX == le.CellX && p.CellY == le.CellY);
            var lastRight = plan.Single(p => (p.Kind == VenueGridKitPieceKind.WallRight
                || p.Kind == VenueGridKitPieceKind.WallRightDoor) && p.CellX == re.CellX && p.CellY == re.CellY);
            Assert.Greater(le.SortingOrder, lastLeft.SortingOrder, "sol uç son sol segmentin üstünde");
            Assert.Greater(re.SortingOrder, lastRight.SortingOrder, "sağ uç son sağ segmentin (kapı olabilir) üstünde");
            Assert.AreEqual(VenueGridKitSorting.SubOrderEndBonus, le.SortingOrder - lastLeft.SortingOrder);
            Assert.AreEqual(VenueGridKitSorting.SubOrderEndBonus, re.SortingOrder - lastRight.SortingOrder);
            // Uç parçası kendi hücresinin diyagonalinden sıralanır: öndeki segmentlerin altına inmez.
            foreach (var p in Of(plan, VenueGridKitPieceKind.WallLeft).Concat(Of(plan, VenueGridKitPieceKind.WallRight))
                .Concat(Of(plan, VenueGridKitPieceKind.WallLeftDoor)).Concat(Of(plan, VenueGridKitPieceKind.WallRightDoor)))
            {
                if (p.CellX + p.CellY < le.CellX + le.CellY) Assert.Less(p.SortingOrder, le.SortingOrder);
                if (p.CellX + p.CellY < re.CellX + re.CellY) Assert.Less(p.SortingOrder, re.SortingOrder);
            }
        }

        // ---------------- Stil çözümü ----------------

        [Test]
        public void StyleId_FlowsIntoSpriteKeys()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 3, 3, "mint_teal");
            Assert.IsTrue(plan.All(p => p.StyleId == "mint_teal"));
            Assert.IsTrue(plan.All(p => p.SpriteKey.StartsWith("mint_teal/")));
            Assert.AreEqual("mint_teal/floor_tile", Of(plan, VenueGridKitPieceKind.Floor)[0].SpriteKey);
            Assert.AreEqual("mint_teal/wall_left_seg", Of(plan, VenueGridKitPieceKind.WallLeft)[0].SpriteKey);
            Assert.AreEqual("mint_teal/wall_right_seg", Of(plan, VenueGridKitPieceKind.WallRight)[0].SpriteKey);
            Assert.AreEqual("mint_teal/wall_left_end", Of(plan, VenueGridKitPieceKind.WallLeftEnd)[0].SpriteKey);
            Assert.AreEqual("mint_teal/wall_right_end", Of(plan, VenueGridKitPieceKind.WallRightEnd)[0].SpriteKey);
            Assert.AreEqual("mint_teal/corner_inner", Of(plan, VenueGridKitPieceKind.CornerInner)[0].SpriteKey);
            Assert.AreEqual("mint_teal/wall_right_door", Of(plan, VenueGridKitPieceKind.WallRightDoor)[0].SpriteKey);
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallLeftDoor));
            Assert.AreEqual("mint_teal/wall_left_door", VenueSurfaceStyles.SpriteKey("mint_teal", VenueGridKitPieceKind.WallLeftDoor));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("neon_zebra")]
        public void UnknownStyle_FallsBackToDefault(string id)
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 2, 2, id);
            Assert.IsTrue(plan.All(p => p.StyleId == VenueSurfaceStyles.DefaultStyleId));
            Assert.IsTrue(plan.All(p => p.SpriteKey.StartsWith(VenueSurfaceStyles.DefaultStyleId + "/")));
        }

        [Test]
        public void DifferentStyles_SameGeometryDifferentKeys()
        {
            var a = VenueGridKitPlanner.Plan(0, 0, 10, 8, "warm_wood");
            var b = VenueGridKitPlanner.Plan(0, 0, 10, 8, "dark_slate");
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Kind, b[i].Kind);
                Assert.AreEqual(a[i].WorldX, b[i].WorldX);
                Assert.AreEqual(a[i].WorldY, b[i].WorldY);
                Assert.AreEqual(a[i].SortingOrder, b[i].SortingOrder);
                Assert.AreNotEqual(a[i].SpriteKey, b[i].SpriteKey);
            }
        }

        [Test]
        public void Plan_IsDeterministic()
        {
            var a = VenueGridKitPlanner.Plan(0, 0, 10, 8, "dark_slate");
            var b = VenueGridKitPlanner.Plan(0, 0, 10, 8, "dark_slate");
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
                Assert.AreEqual(a[i], b[i]);
        }

        // ---------------- Küçük / uç odalar ----------------

        [Test]
        public void SingleCellRoom_HasDoorOnRightWall_ReplacingThatSegment()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 1, 1, null);
            Assert.AreEqual(6, plan.Count, "kapı sağ segmentin yerine geçer, toplam 6");
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.Floor));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallLeft));
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallRight), "tek sağ segment kapının yerine geçti");
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallLeftDoor));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallRightDoor));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallLeftEnd));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallRightEnd));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.CornerInner));
            var door = Of(plan, VenueGridKitPieceKind.WallRightDoor).Single();
            var re = Of(plan, VenueGridKitPieceKind.WallRightEnd).Single();
            var corner = Of(plan, VenueGridKitPieceKind.CornerInner).Single();
            Assert.AreEqual((0, 0), (door.CellX, door.CellY));
            Assert.AreEqual((0, 0), (re.CellX, re.CellY));
            Assert.AreEqual((0, 0), (corner.CellX, corner.CellY));
            Assert.Greater(re.SortingOrder, door.SortingOrder, "aynı hücrede uç kapının üstünde");
            Assert.Greater(corner.SortingOrder, door.SortingOrder, "iç köşe kapının üstünde");
        }

        [Test]
        public void TwoByTwoRoom_Counts()
        {
            var plan = VenueGridKitPlanner.Plan(0, 0, 2, 2, null);
            Assert.AreEqual(4, Count(plan, VenueGridKitPieceKind.Floor));
            Assert.AreEqual(2, Count(plan, VenueGridKitPieceKind.WallLeft));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallRight), "ikinci sağ hücre kapı");
            Assert.AreEqual(0, Count(plan, VenueGridKitPieceKind.WallLeftDoor));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallRightDoor));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallLeftEnd));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.WallRightEnd));
            Assert.AreEqual(1, Count(plan, VenueGridKitPieceKind.CornerInner));
            Assert.AreEqual(11, plan.Count, "kapı segmentin yerine geçer, sayı değişmez");
            var le = Of(plan, VenueGridKitPieceKind.WallLeftEnd)[0];
            var re = Of(plan, VenueGridKitPieceKind.WallRightEnd)[0];
            var door = Of(plan, VenueGridKitPieceKind.WallRightDoor)[0];
            Assert.AreEqual((0, 1), (le.CellX, le.CellY));
            Assert.AreEqual((1, 0), (re.CellX, re.CellY));
            Assert.AreEqual((1, 0), (door.CellX, door.CellY), "2x2'de kapı son sağ hücrede");
            Assert.Greater(re.SortingOrder, door.SortingOrder, "sağ uç kapı hücresinde kapının üstünde");
        }

        [Test]
        public void OneByNRooms_NarrowStrips()
        {
            // genişlik 1, yükseklik 5: sol duvar 5, sağ duvar 1 (kapı)
            var tall = VenueGridKitPlanner.Plan(0, 0, 1, 5, null);
            Assert.AreEqual(5, Count(tall, VenueGridKitPieceKind.Floor));
            Assert.AreEqual(5, Count(tall, VenueGridKitPieceKind.WallLeft));
            Assert.AreEqual(0, Count(tall, VenueGridKitPieceKind.WallRight));
            Assert.AreEqual(1, Count(tall, VenueGridKitPieceKind.WallRightDoor));
            Assert.AreEqual(0, Count(tall, VenueGridKitPieceKind.WallLeftDoor));
            Assert.AreEqual(14, tall.Count);
            Assert.AreEqual((0, 4), (Of(tall, VenueGridKitPieceKind.WallLeftEnd)[0].CellX, Of(tall, VenueGridKitPieceKind.WallLeftEnd)[0].CellY));
            Assert.AreEqual((0, 0), (Of(tall, VenueGridKitPieceKind.WallRightEnd)[0].CellX, Of(tall, VenueGridKitPieceKind.WallRightEnd)[0].CellY));
            Assert.AreEqual((0, 0), (Of(tall, VenueGridKitPieceKind.WallRightDoor)[0].CellX, Of(tall, VenueGridKitPieceKind.WallRightDoor)[0].CellY));

            // genişlik 5, yükseklik 1: sol duvar 1, sağ duvar 5 (1 kapı + 4 düz)
            var wide = VenueGridKitPlanner.Plan(0, 0, 5, 1, null);
            Assert.AreEqual(5, Count(wide, VenueGridKitPieceKind.Floor));
            Assert.AreEqual(1, Count(wide, VenueGridKitPieceKind.WallLeft));
            Assert.AreEqual(4, Count(wide, VenueGridKitPieceKind.WallRight));
            Assert.AreEqual(1, Count(wide, VenueGridKitPieceKind.WallRightDoor));
            Assert.AreEqual(14, wide.Count);
            Assert.AreEqual((4, 0), (Of(wide, VenueGridKitPieceKind.WallRightEnd)[0].CellX, Of(wide, VenueGridKitPieceKind.WallRightEnd)[0].CellY));
            Assert.AreEqual((0, 0), (Of(wide, VenueGridKitPieceKind.WallLeftEnd)[0].CellX, Of(wide, VenueGridKitPieceKind.WallLeftEnd)[0].CellY));
            Assert.AreEqual((2, 0), (Of(wide, VenueGridKitPieceKind.WallRightDoor)[0].CellX, Of(wide, VenueGridKitPieceKind.WallRightDoor)[0].CellY));
        }

        [TestCase(0, 5)]
        [TestCase(5, 0)]
        [TestCase(-1, 3)]
        [TestCase(0, 0)]
        public void DegenerateRoom_YieldsEmptyPlan(int w, int h)
        {
            Assert.AreEqual(0, VenueGridKitPlanner.Plan(0, 0, w, h, null).Count);
        }

        // ---------------- Sabitler ----------------

        [Test]
        public void Metrics_MatchGridKitContract()
        {
            Assert.AreEqual(128, VenueGridKitMetrics.PixelsPerUnit);
            Assert.AreEqual(IsometricGridMath.TilePixelWidth, VenueGridKitMetrics.CellWidthPx);
            Assert.AreEqual(IsometricGridMath.TilePixelHeight, VenueGridKitMetrics.CellHeightPx);
            Assert.AreEqual(147, VenueGridKitMetrics.WallHeightPx);
            Assert.AreEqual(1.15f, VenueGridKitMetrics.WallHeightWu, 0.002f);
            Assert.AreEqual(VenueGridKitMetrics.WallHeightWu,
                (float)VenueGridKitMetrics.WallHeightPx / VenueGridKitMetrics.PixelsPerUnit, 0.002f);

            var f = VenueGridKitMetrics.Floor;
            Assert.AreEqual((128, 64), (f.WidthPx, f.HeightPx));
            Assert.AreEqual(0.5f, f.PivotNormX, Eps);
            Assert.AreEqual(0.5f, f.PivotNormY, Eps);

            foreach (var s in new[] { VenueGridKitMetrics.WallLeft, VenueGridKitMetrics.WallRight })
            {
                Assert.AreEqual((92, 172), (s.WidthPx, s.HeightPx));
                Assert.AreEqual(0.5f, s.PivotNormX, Eps);
                Assert.AreEqual(0.093023f, s.PivotNormY, 1e-5f);
            }
            Assert.AreEqual(-0.25f, VenueGridKitMetrics.WallLeft.OffsetX, Eps);
            Assert.AreEqual(0.25f, VenueGridKitMetrics.WallRight.OffsetX, Eps);
            Assert.AreEqual(0.125f, VenueGridKitMetrics.WallLeft.OffsetY, Eps);
            Assert.AreEqual(0.125f, VenueGridKitMetrics.WallRight.OffsetY, Eps);

            var le = VenueGridKitMetrics.WallLeftEnd;
            Assert.AreEqual((14, 140), (le.WidthPx, le.HeightPx));
            Assert.AreEqual(1f, le.PivotNormX, Eps);
            Assert.AreEqual(0f, le.PivotNormY, Eps);
            var re = VenueGridKitMetrics.WallRightEnd;
            Assert.AreEqual((14, 140), (re.WidthPx, re.HeightPx));
            Assert.AreEqual(0f, re.PivotNormX, Eps);
            Assert.AreEqual(0f, re.PivotNormY, Eps);

            var c = VenueGridKitMetrics.CornerInner;
            Assert.AreEqual((28, 147), (c.WidthPx, c.HeightPx));
            Assert.AreEqual(0.5f, c.PivotNormX, Eps);
            Assert.AreEqual(0f, c.PivotNormY, Eps);
            Assert.AreEqual(0.25f, c.OffsetY, Eps);

            var ld = VenueGridKitMetrics.WallLeftDoor;
            Assert.AreEqual("wall_left_door", ld.PartName);
            Assert.AreEqual((-0.25f, 0.125f), (ld.OffsetX, ld.OffsetY));
            var rd = VenueGridKitMetrics.WallRightDoor;
            Assert.AreEqual("wall_right_door", rd.PartName);
            Assert.AreEqual((0.25f, 0.125f), (rd.OffsetX, rd.OffsetY));
            foreach (var d in new[] { ld, rd })
            {
                Assert.AreEqual((92, 172), (d.WidthPx, d.HeightPx), "kapı tuvali duvar segmentiyle aynı");
                Assert.AreEqual((46, 156), (d.PivotXPx, d.PivotYPx), "kapı pivot px");
                Assert.AreEqual(0.5f, d.PivotNormX, Eps);
                Assert.AreEqual(0.093023f, d.PivotNormY, 1e-5f);
                Assert.AreEqual(16f / 172f, d.PivotNormY, 1e-6f);
            }

            foreach (VenueGridKitPieceKind kind in System.Enum.GetValues(typeof(VenueGridKitPieceKind)))
                Assert.AreEqual(kind, VenueGridKitMetrics.Get(kind).Kind);
        }
    }
}
