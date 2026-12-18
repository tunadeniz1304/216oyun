using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.RP1
{
    /// <summary>
    /// V01/V02 (S1/P0) mekân duvar/oda geometrisi düzeltmesi:
    ///  - Ön plandaki odaların duvarları arkadaki odaları/podyumu kesmez (cutaway).
    ///  - Aynı çizgideki oda duvarları tek sürekli segmentte birleşir; panel
    ///    yüksekliği hedefe yakın kalır ve her panel kendi kapsadığı tüm iç
    ///    hücrelerin arkasında sıralanır (yarım konuk yok).
    ///  - Odalar kenar paylaşarak bitişik yerleşir (kopuk zemin adası yok).
    ///  - Tier3 avizesi tavan hizasına asılır; bar rafı eski tezgahın ardında
    ///    kaybolmaz; konuklar podyum/raf/dekor hücrelerine ve duvar dibine binmez.
    /// </summary>
    [TestFixture]
    public class Fix18VenueGeometryTests
    {
        private static readonly VenueTier[] AllTiers =
        {
            VenueTier.Tier1, VenueTier.Tier2, VenueTier.Tier3
        };

        private const float LeftContentWidthWorld = 688f / 128f;
        private const float LeftFaceHeightWorld = 500f / 128f;
        private const float LeftSlope = 0.443f;
        private const float RightContentWidthWorld = 449f / 128f;
        private const float RightFaceHeightWorld = 422f / 128f;
        private const float RightSlope = 0.441f;
        private const float TargetWallHeight = 1.95f;

        private static float WallHeightFor(bool left, float pieceLen)
        {
            float contentWidth = left ? LeftContentWidthWorld : RightContentWidthWorld;
            float faceHeight = left ? LeftFaceHeightWorld : RightFaceHeightWorld;
            float slope = left ? LeftSlope : RightSlope;
            float scaleX = pieceLen / contentWidth;
            float scaleY = scaleX * (0.5f / slope);
            return faceHeight * scaleY;
        }

        private static float NaturalWallLength(bool left)
        {
            float contentWidth = left ? LeftContentWidthWorld : RightContentWidthWorld;
            float faceHeight = left ? LeftFaceHeightWorld : RightFaceHeightWorld;
            float slope = left ? LeftSlope : RightSlope;
            return contentWidth * (TargetWallHeight / faceHeight) * (slope / 0.5f);
        }

        private static bool HasSharedEdge(RoomLayout a, RoomLayout b)
        {
            for (int y = 0; y < a.Height; y++)
            {
                for (int x = 0; x < a.Width; x++)
                {
                    int gx = a.GridX + x;
                    int gy = a.GridY + y;
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (Math.Abs(dx) + Math.Abs(dy) != 1) continue;
                            int nx = gx + dx, ny = gy + dy;
                            if (nx >= b.GridX && nx < b.GridX + b.Width
                                && ny >= b.GridY && ny < b.GridY + b.Height) return true;
                        }
                    }
                }
            }
            return false;
        }

        [Test]
        public void WallRuns_NeverOccludeAnotherRoom_NoFrontCuttingPanels()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(layout.Rooms);
                Assert.Greater(runs.Count, 0, tier + " duvar olmali");
                for (int r = 0; r < runs.Count; r++)
                {
                    VenueWallRun run = runs[r];
                    for (int i = 0; i < run.Length; i++)
                    {
                        int cx = run.Left ? run.GridX : run.GridX + i;
                        int cy = run.Left ? run.GridY + i : run.GridY;
                        // Duvarın ekranda yukarısında (kuzey-batı çaprazı) başka oda
                        // hücresi varsa duvar o odayı keserdi; cutaway bunu yasaklar.
                        for (int t = 1; t < 64; t++)
                        {
                            Assert.IsFalse(VenueWallPlanner.IsOccupied(layout.Rooms, cx - t, cy - t),
                                tier + " " + run.Room + " duvarı arkadaki odayı kesmemeli: " + cx + "," + cy + " t=" + t);
                        }
                    }
                }
                // T3'te podyumu kesen CashOffice sağ duvarı ve diğer ön duvarlar yok.
                if (tier == VenueTier.Tier3)
                {
                    for (int r = 0; r < runs.Count; r++)
                    {
                        Assert.AreNotEqual(RoomKind.CashOffice, runs[r].Room,
                            "CashOffice ön duvarı podyumu kesmemeli");
                        Assert.AreNotEqual(RoomKind.HiddenEntrance, runs[r].Room);
                        Assert.AreNotEqual(RoomKind.ToiletCloakroom, runs[r].Room);
                        Assert.AreNotEqual(RoomKind.FrontParavan, runs[r].Room);
                    }
                }
                // T1'de FrontParavan'ın eski ön-sol duvarı ana salonu kesiyordu.
                if (tier == VenueTier.Tier1)
                {
                    for (int r = 0; r < runs.Count; r++)
                    {
                        Assert.AreNotEqual(RoomKind.FrontParavan, runs[r].Room,
                            "FrontParavan ön duvarı ana salonu kesmemeli");
                        Assert.AreNotEqual(RoomKind.ToiletCloakroom, runs[r].Room,
                            "Tuvalet duvarı ayrık ada duvarı olmamalı");
                    }
                }
            }
        }

        [Test]
        public void WallSegments_MergeIntoTwoContinuousBackWallsPerTier()
        {
            // T1: sol 8 (ana salon), sağ 10+6=16 (ana salon + bar)
            // T2: sol 8+6+4=18 (ana salon + VIP + tuvalet), sağ 10+8=18 (ana salon + slot)
            // T3: sol 8+6+5=19 (ana salon + VIP + bar), sağ 10+8=18 (ana salon + slot)
            int[] expectedLeft = { 8, 18, 19 };
            int[] expectedRight = { 16, 18, 18 };
            for (int t = 0; t < AllTiers.Length; t++)
            {
                VenueTier tier = AllTiers[t];
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(layout.Rooms);
                List<VenueWallSegment> segments = VenueWallPlanner.BuildWallSegments(runs);
                Assert.AreEqual(2, segments.Count, tier + " tek sürekli sol + tek sürekli sağ duvar");

                int leftLen = 0, rightLen = 0, leftRuns = 0, rightRuns = 0;
                for (int r = 0; r < runs.Count; r++)
                {
                    if (runs[r].Left) { leftLen += runs[r].Length; leftRuns++; }
                    else { rightLen += runs[r].Length; rightRuns++; }
                }
                if (tier != VenueTier.Tier1)
                    Assert.Greater(leftRuns, 1, tier + " sol sınır birden fazla odadan birleşmeli");
                Assert.Greater(rightRuns, 1, tier + " sağ sınır birden fazla odadan birleşmeli");

                int segLeft = 0, segRight = 0;
                for (int s = 0; s < segments.Count; s++)
                {
                    VenueWallSegment seg = segments[s];
                    if (seg.Left)
                    {
                        segLeft = seg.Length;
                        Assert.AreEqual(0, seg.GridX, tier + " sol duvar x=0 hattında");
                        Assert.AreEqual(0, seg.GridY, tier + " sol duvar kesintisiz 0'dan başlar");
                    }
                    else
                    {
                        segRight = seg.Length;
                        Assert.AreEqual(0, seg.GridX, tier + " sağ duvar kesintisiz 0'dan başlar");
                        Assert.AreEqual(0, seg.GridY, tier + " sağ duvar y=0 hattında");
                    }
                    // Segmentin her hücresi bir odanın ayak izinde olmalı (boşluk yok).
                    for (int i = 0; i < seg.Length; i++)
                    {
                        int cx = seg.Left ? seg.GridX : seg.GridX + i;
                        int cy = seg.Left ? seg.GridY + i : seg.GridY;
                        Assert.IsTrue(VenueWallPlanner.IsOccupied(layout.Rooms, cx, cy),
                            tier + " duvar segmenti boşlukta: " + cx + "," + cy);
                    }
                }
                Assert.AreEqual(expectedLeft[t], segLeft, tier + " birleşik sol duvar uzunluğu");
                Assert.AreEqual(expectedRight[t], segRight, tier + " birleşik sağ duvar uzunluğu");
                Assert.AreEqual(leftLen, segLeft, tier + " sol koşu toplamı = segment");
                Assert.AreEqual(rightLen, segRight, tier + " sağ koşu toplamı = segment");
            }
        }

        [Test]
        public void WallPieces_HeightStaysNearTarget_AndSortBehindAllCoveredCells()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                List<VenueWallSegment> segments = VenueWallPlanner.BuildWallSegments(
                    VenueWallPlanner.BuildWallRuns(layout.Rooms));
                float minH = float.MaxValue, maxH = float.MinValue;
                for (int s = 0; s < segments.Count; s++)
                {
                    VenueWallSegment seg = segments[s];
                    float span = seg.Length * 0.5f;
                    float natural = NaturalWallLength(seg.Left);
                    int count = VenueWallPlanner.WallPieceCount(span, natural);
                    Assert.GreaterOrEqual(count, 1);
                    float pieceLen = span / count;
                    Assert.LessOrEqual(pieceLen, natural + 0.001f,
                        tier + " panel dogal uzunluktan uzun olmamali (duvar sisirilmez)");
                    float height = WallHeightFor(seg.Left, pieceLen);
                    Assert.That(height, Is.InRange(1.55f, TargetWallHeight + 0.02f),
                        tier + (seg.Left ? " sol " : " sağ ") + " duvar yüksekliği hedefe yakın");
                    if (height < minH) minH = height;
                    if (height > maxH) maxH = height;
                    for (int i = 0; i < count; i++)
                    {
                        int start = VenueWallPlanner.WallPieceStartCell(i, count, seg.Length);
                        int end = i + 1 < count
                            ? VenueWallPlanner.WallPieceStartCell(i + 1, count, seg.Length)
                            : seg.Length;
                        int pieceDiag = seg.GridX + seg.GridY + start;
                        int wallOrder = VenueSorting.WallOrder(pieceDiag);
                        Assert.Less(wallOrder, VenueSorting.UiCanvasOrder);
                        for (int cell = start; cell < end; cell++)
                        {
                            int cellDiag = seg.GridX + seg.GridY + cell;
                            int personOrder = VenueSorting.PersonOrder(
                                cellDiag * IsometricGridMath.SortingOrderPerDiagonal, 0);
                            int itemOrder = VenueSorting.ItemOrder(
                                cellDiag * IsometricGridMath.SortingOrderPerDiagonal);
                            Assert.Greater(personOrder, wallOrder,
                                tier + " panel kapsadığı hücredeki konuğun arkasında kalmalı cell=" + cell);
                            Assert.Greater(itemOrder, wallOrder,
                                tier + " panel kapsadığı hücredeki eşyanın arkasında kalmalı cell=" + cell);
                        }
                    }
                }
                Assert.LessOrEqual(maxH - minH, 0.35f,
                    tier + " sol/sağ ve uzun/kısa duvar yükseklikleri arasında büyük kopukluk olmamalı");
            }
        }

        [Test]
        public void Layouts_RoomsConnectedBySharedEdges_NoDetachedFloorIslands()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                var reached = new HashSet<RoomKind>();
                reached.Add(RoomKind.MainHall);
                bool changed = true;
                while (changed)
                {
                    changed = false;
                    for (int i = 0; i < layout.Rooms.Length; i++)
                    {
                        RoomLayout candidate = layout.Rooms[i];
                        if (reached.Contains(candidate.Kind)) continue;
                        foreach (RoomKind known in reached)
                        {
                            RoomLayout other;
                            if (!layout.TryGetRoom(known, out other)) continue;
                            if (HasSharedEdge(other, candidate))
                            {
                                reached.Add(candidate.Kind);
                                changed = true;
                                break;
                            }
                        }
                    }
                }
                Assert.AreEqual(layout.Rooms.Length, reached.Count,
                    tier + " tüm odalar tam kenar paylaşımıyla ana salona bağlı olmalı");
            }

            // T1: eski (10,-1)/(13,4) diagonal boşlukları yerine Bar ana salona,
            // Tuvalet Bar'a bitişik olmalı (kopuk zemin adası yok).
            VenueLayout t1 = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            RoomLayout hall, bar, toilet, paravan;
            Assert.IsTrue(t1.TryGetRoom(RoomKind.MainHall, out hall));
            Assert.IsTrue(t1.TryGetRoom(RoomKind.Bar, out bar));
            Assert.IsTrue(t1.TryGetRoom(RoomKind.ToiletCloakroom, out toilet));
            Assert.IsTrue(t1.TryGetRoom(RoomKind.FrontParavan, out paravan));
            Assert.IsTrue(HasSharedEdge(hall, bar), "T1 Bar ana salona bitişik");
            Assert.IsTrue(HasSharedEdge(hall, toilet) || HasSharedEdge(bar, toilet),
                "T1 Tuvalet ana salon/Bar'a bitişik");
            Assert.IsTrue(HasSharedEdge(hall, paravan), "T1 Paravan ana salona bitişik");
            Assert.AreEqual(10, bar.GridX, "T1 Bar x=10'da ana salonun sağında");
            Assert.AreEqual(0, bar.GridY, "T1 Bar y=0'da ana salon hizasında");
            Assert.AreEqual(10, toilet.GridX, "T1 Tuvalet Bar'ın altında");
            Assert.AreEqual(5, toilet.GridY);
        }

        [Test]
        public void Tier3_ChandelierHangsAtCeiling_AndBarDecorDoesNotHideShelf()
        {
            Tier3DecorSpec[] specs = VenueLayoutDefaults.Tier3DefaultDecor();
            Tier3DecorSpec chandelier = default(Tier3DecorSpec);
            Tier3DecorSpec counter = default(Tier3DecorSpec);
            bool foundChandelier = false, foundCounter = false;
            for (int i = 0; i < specs.Length; i++)
            {
                if (specs[i].SpriteKey == VenueLayoutDefaults.Tier3ChandelierSprite)
                {
                    chandelier = specs[i];
                    foundChandelier = true;
                }
                if (specs[i].SpriteKey == VenueLayoutDefaults.Tier3BarCounterSprite)
                {
                    counter = specs[i];
                    foundCounter = true;
                }
            }
            Assert.IsTrue(foundChandelier && foundCounter);
            Assert.AreEqual(RoomKind.VipRoom, chandelier.Room);
            Assert.GreaterOrEqual(chandelier.YOffset, 0.8f, "avize tavan hizasına asılmalı (zeminde durmamalı)");
            Assert.LessOrEqual(chandelier.YOffset, 1.4f, "avize duvar üstünü aşmamalı");
            Assert.That(chandelier.YOffset, Is.InRange(0.8f, 1.4f));

            RoomLayout bar;
            Assert.IsTrue(VenueLayoutDefaults.TryGetRoomLayout(VenueTier.Tier3, RoomKind.Bar, out bar));
            VenueBackdropDecorSpec shelf = VenueDecorPlanner.DecorFor(VenueTier.Tier3, RoomKind.Bar)[0];
            Assert.AreEqual(RoomKind.Bar, counter.Room);
            Assert.GreaterOrEqual(counter.GridY - shelf.GridY, 2,
                "eski bar tezgahı P11C rafından en az 2 karo önde olmalı (raf yarım kalmamalı)");
            int shelfOrder = VenueDecorPlanner.SortingOrder(shelf, bar.GridX, bar.GridY);
            int counterOrder = VenueSorting.ItemOrder(
                IsometricGridMath.GetSortingOrder(counter.GridX, counter.GridY, counter.WidthCells, counter.HeightCells)
                + IsometricGridMath.RoomSortingOffset(bar.GridX, bar.GridY)
                + counter.SortingBias);
            Assert.Less(shelfOrder, counterOrder, "bar rafı tezgahın arkasında ama görünür yükseklikte");
            Assert.GreaterOrEqual(counter.GridY + 1, 3, "tezgah odanın ön yarısında");
            Assert.LessOrEqual(counter.GridY + Math.Max(1, counter.HeightCells), bar.Height);
        }

        private static VenueNightSnapshot Tier3AllRoomsSnapshot()
        {
            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueTier.Tier3);
            var venue = new VenueInstanceState { Tier = VenueTier.Tier3, Rooms = new List<RoomInstanceState>() };
            for (int i = 0; i < layout.Rooms.Length; i++)
            {
                RoomLayout slot = layout.Rooms[i];
                venue.Rooms.Add(new RoomInstanceState
                {
                    RoomInstanceId = "r-" + slot.Kind,
                    RoomDefinitionId = slot.RoomDefinitionId,
                    Kind = slot.Kind,
                    GridWidth = slot.Width,
                    GridHeight = slot.Height,
                    Placements = new List<ItemPlacementState>()
                });
            }
            var snap = new VenueNightSnapshot { Venue = venue, Tier = VenueTier.Tier3 };
            snap.WorkingStaff = new List<StaffMemberState>();
            snap.AllPlacements = new List<VenuePlacementSnapshot>();
            snap.ActiveGamePlacements = new List<VenuePlacementSnapshot>();
            return snap;
        }

        private static bool IsWallAdjacentBackBorder(RoomKind kind, int localX, int localY)
        {
            switch (kind)
            {
                case RoomKind.MainHall: return localX == 0 || localY == 0;
                case RoomKind.SlotSalon: return localY == 0;
                case RoomKind.VipRoom: return localX == 0;
                case RoomKind.Bar: return localX == 0;
                default: return false;
            }
        }

        private static bool IsDecorFootprint(RoomKind kind, int localX, int localY)
        {
            switch (kind)
            {
                case RoomKind.Stage:
                    return (localY == 2 && (localX == 3 || localX == 4))
                        || (localY == 3 && (localX == 3 || localX == 4))
                        || (localY == 1 && (localX == 3 || localX == 4));
                case RoomKind.Bar:
                    return (localY == 0 && (localX == 2 || localX == 3))
                        || (localY == 2 && (localX == 2 || localX == 3))
                        || (localY == 3 && (localX == 2 || localX == 3));
                case RoomKind.VipRoom:
                    return (localX == 2 && localY == 2) || (localX == 3 && localY == 3);
                default:
                    return false;
            }
        }

        [Test]
        public void Tier3_AmbientGuests_AvoidDecorFootprints_AndBackWallCells()
        {
            VenueNightSnapshot snap = Tier3AllRoomsSnapshot();
            VenueTier tier = VenueTier.Tier3;
            int count = VenueCrowdPlanner.AmbientCountFor(tier, 0, 0);
            List<VenueAmbientAssignment> list = VenueCrowdPlanner.BuildAmbientAssignments(snap, tier, 11, count);
            Assert.AreEqual(count, list.Count, "hedef kalabalık sayısı");
            VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
            var seenCells = new HashSet<string>();
            for (int i = 0; i < list.Count; i++)
            {
                VenueAmbientAssignment a = list[i];
                float gx, gy;
                IsometricGridMath.WorldToGrid(a.WorldX, a.WorldY, out gx, out gy);
                int cellX = (int)Math.Round(gx);
                int cellY = (int)Math.Round(gy);
                int roomIndex = VenueWallPlanner.RoomIndexAt(layout.Rooms, cellX, cellY);
                Assert.GreaterOrEqual(roomIndex, 0, "konuk bir oda hücresinde olmalı: " + a.Key);
                RoomLayout room = layout.Rooms[roomIndex];
                int localX = cellX - room.GridX;
                int localY = cellY - room.GridY;
                Assert.IsTrue(seenCells.Add(room.Kind + "|" + localX + "|" + localY),
                    "iki konuk aynı hücreye binmemeli: " + a.Key);
                Assert.IsFalse(IsDecorFootprint(room.Kind, localX, localY),
                    "konuk podyum/bar rafı/tezgah/avize hücresine binmemeli: " + room.Kind
                    + " " + localX + "," + localY + " (" + a.Key + ")");
                Assert.IsFalse(IsWallAdjacentBackBorder(room.Kind, localX, localY),
                    "konuk arka duvar dibine yapışmamalı: " + room.Kind + " " + localX + "," + localY);
            }
        }
    }
}
