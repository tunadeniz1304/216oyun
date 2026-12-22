using System.Linq;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.RP1
{
    /// <summary>
    /// M13 C paketi: GridKit dalının saf karar/geometri mantığı (VenueGridKitScene) ve
    /// VenueRoomRenderer.BuildSignature'ın stil kimliği eki. Unity'ye bağlı çizim (SpriteRenderer)
    /// burada değil, Unity'de görsel kontrolle doğrulanır.
    /// </summary>
    public class VenueGridKitSceneTests
    {
        private const float Aspect = 16f / 9f;

        private static VenueInstanceState Venue(VenueTier tier, params RoomKind[] owned)
        {
            var venue = new VenueInstanceState();
            venue.InstanceId = "venue_1";
            venue.Tier = tier;
            foreach (RoomKind kind in owned)
            {
                int w, h;
                VenueLayoutDefaults.CanonicalSize(kind, out w, out h);
                var room = new RoomInstanceState();
                room.RoomInstanceId = "room_" + kind;
                room.RoomDefinitionId = VenueLayoutDefaults.DefinitionIdFor(kind);
                room.Kind = kind;
                room.GridWidth = w;
                room.GridHeight = h;
                venue.Rooms.Add(room);
            }
            return venue;
        }

        // ------------------------------------------------------------ dal seçimi (bayrak açık/kapalı)

        [Test]
        public void IsEligible_FlagOnTier1MainHallOnly_True()
        {
            Assert.IsTrue(VenueGridKitScene.IsEligible(true, Venue(VenueTier.Tier1, RoomKind.MainHall)));
        }

        [Test]
        public void IsEligible_FlagOff_FalseEvenForTier1MainHall()
        {
            Assert.IsFalse(VenueGridKitScene.IsEligible(false, Venue(VenueTier.Tier1, RoomKind.MainHall)));
        }

        [Test]
        public void IsEligible_OtherTiersAndExtraRoomsFallBackToLegacy()
        {
            Assert.IsFalse(VenueGridKitScene.IsEligible(true, Venue(VenueTier.Tier2, RoomKind.MainHall)));
            Assert.IsFalse(VenueGridKitScene.IsEligible(true, Venue(VenueTier.Tier3, RoomKind.MainHall)));
            Assert.IsFalse(VenueGridKitScene.IsEligible(true, Venue(VenueTier.Tier1, RoomKind.MainHall, RoomKind.Bar)),
                "ikinci oda satın alınınca birleşik duvar bu dilimde yok; eski yol");
        }

        [Test]
        public void IsEligible_NullEmptyOrNoMainHall_False()
        {
            Assert.IsFalse(VenueGridKitScene.IsEligible(true, null));
            Assert.IsFalse(VenueGridKitScene.IsEligible(true, Venue(VenueTier.Tier1)));
            Assert.IsFalse(VenueGridKitScene.IsEligible(true, Venue(VenueTier.Tier1, RoomKind.Bar)));
            var withNull = Venue(VenueTier.Tier1, RoomKind.MainHall);
            withNull.Rooms.Add(null);
            Assert.IsTrue(VenueGridKitScene.IsEligible(true, withNull), "null oda girdisi sayılmaz");
        }

        [Test]
        public void SpritesReady_RequiresAllEightParts()
        {
            Assert.IsTrue(VenueGridKitScene.SpritesReady(k => true));
            Assert.IsFalse(VenueGridKitScene.SpritesReady(k => k != VenueGridKitPieceKind.CornerInner));
            Assert.IsFalse(VenueGridKitScene.SpritesReady(k => k != VenueGridKitPieceKind.WallLeftDoor));
            Assert.IsFalse(VenueGridKitScene.SpritesReady(k => k != VenueGridKitPieceKind.WallRightDoor));
            Assert.IsFalse(VenueGridKitScene.SpritesReady(k => false));
            Assert.IsFalse(VenueGridKitScene.SpritesReady(null));
        }

        [Test]
        public void DefaultFlag_IsOnForStage1()
        {
            Assert.IsTrue(VenueGridKitScene.DefaultEnabled);
        }

        // ------------------------------------------------------------ çizilecek oda

        [Test]
        public void TryGetMainHall_FullHallIs10x10AtOrigin_AndOwnedSizeIsClampedToSlot()
        {
            Assert.IsTrue(VenueGridKitScene.TryGetMainHall(Venue(VenueTier.Tier1, RoomKind.MainHall), out RoomLayout hall));
            Assert.AreEqual(0, hall.GridX);
            Assert.AreEqual(0, hall.GridY);
            Assert.AreEqual(10, hall.Width);
            Assert.AreEqual(10, hall.Height);

            VenueInstanceState venue = Venue(VenueTier.Tier1, RoomKind.MainHall);
            venue.Rooms[0].GridWidth = 6;
            venue.Rooms[0].GridHeight = 50;
            Assert.IsTrue(VenueGridKitScene.TryGetMainHall(venue, out hall));
            Assert.AreEqual(6, hall.Width);
            Assert.AreEqual(10, hall.Height, "slot kanonik boyutuna kelepçe (eski yolla aynı kural)");
        }

        [Test]
        public void PlanRoom_Hall10x10_ProducesFullKitWithDoorAndNoShellPieces()
        {
            Assert.IsTrue(VenueGridKitScene.TryGetMainHall(Venue(VenueTier.Tier1, RoomKind.MainHall), out RoomLayout hall));
            var plan = VenueGridKitScene.PlanRoom(hall, "warm_wood");
            Assert.AreEqual(100 + 10 + 1 + 10 + 1 + 1, plan.Count);
            Assert.IsTrue(plan.All(p => p.CellX >= 0 && p.CellX < 10 && p.CellY >= 0 && p.CellY < 10),
                "yalnız ana salon hücreleri; Bar/Tuvalet kabukları yok");
            var door = plan.Single(p => p.Kind == VenueGridKitPieceKind.WallRightDoor);
            Assert.AreEqual((5, 0), (door.CellX, door.CellY), "varsayılan ana salon kapısı");
            Assert.IsFalse(plan.Any(p => p.Kind == VenueGridKitPieceKind.WallRight && p.CellX == 5 && p.CellY == 0),
                "kapı hücresinde düz segment yok");
            Assert.IsFalse(plan.Any(p => p.Kind == VenueGridKitPieceKind.WallLeftDoor));
        }

        [Test]
        public void PlanRoom_FurnishedVenue_UsesCrowdPlannerDoorCell()
        {
            // Eşya kapıyı/eşiği kapatınca VenueCrowdPlanner kapıyı taşır; GridKit aynı hücreyi çizer.
            VenueInstanceState moved = Venue(VenueTier.Tier1, RoomKind.MainHall);
            moved.Rooms[0].Placements.Add(new ItemPlacementState { GridX = 4, GridY = 0, WidthCells = 2, HeightCells = 1 });
            Assert.IsTrue(VenueGridKitScene.TryGetMainHall(moved, out RoomLayout movedHall));
            Assert.IsTrue(VenueLayoutDefaults.TryGetEntrance(
                VenueCrowdPlanner.BuildOpenings(moved, VenueTier.Tier1), out VenueOpeningPlan movedDoor));
            Assert.AreEqual((6, 0), (movedDoor.CellX, movedDoor.CellY), "önkoşul: tezgâh kapıyı (6,0)'a taşıdı");
            var movedPlan = VenueGridKitScene.PlanRoom(movedHall, "warm_wood", movedDoor);
            var movedPiece = movedPlan.Single(p => p.Kind == VenueGridKitPieceKind.WallRightDoor);
            Assert.AreEqual((6, 0), (movedPiece.CellX, movedPiece.CellY), "GridKit çizilen kapı = müşteri kapısı");
            Assert.IsFalse(movedPlan.Any(p => p.Kind == VenueGridKitPieceKind.WallRight && p.CellX == 6 && p.CellY == 0),
                "kapı hücresinde düz sağ segment yok");
            Assert.IsTrue(movedPlan.Any(p => p.Kind == VenueGridKitPieceKind.WallRight && p.CellX == 5 && p.CellY == 0),
                "terk edilen (5,0) düz segment");

            // Sağ duvarın bütün hücreleri dolu: kapı sol duvara (0,3)'e geçer.
            VenueInstanceState left = Venue(VenueTier.Tier1, RoomKind.MainHall);
            for (int x = 0; x < 10; x++)
                left.Rooms[0].BlockedCells.Add(new GridCellState { X = x, Y = 0 });
            Assert.IsTrue(VenueGridKitScene.TryGetMainHall(left, out RoomLayout leftHall));
            Assert.IsTrue(VenueLayoutDefaults.TryGetEntrance(
                VenueCrowdPlanner.BuildOpenings(left, VenueTier.Tier1), out VenueOpeningPlan leftDoor));
            Assert.AreEqual((true, 0, 3), (leftDoor.Left, leftDoor.CellX, leftDoor.CellY), "önkoşul: kapı sol duvara taşındı");
            var leftPlan = VenueGridKitScene.PlanRoom(leftHall, "warm_wood", leftDoor);
            var leftPiece = leftPlan.Single(p => p.Kind == VenueGridKitPieceKind.WallLeftDoor);
            Assert.AreEqual((0, 3), (leftPiece.CellX, leftPiece.CellY));
            Assert.IsFalse(leftPlan.Any(p => p.Kind == VenueGridKitPieceKind.WallRightDoor));
            Assert.AreEqual(10, leftPlan.Count(p => p.Kind == VenueGridKitPieceKind.WallRight), "sağ duvar düz segmentlerle tam");
        }

        // ------------------------------------------------------------ imza

        [Test]
        public void SignatureSuffix_InactiveIsEmpty_ActiveCarriesResolvedStyle()
        {
            Assert.AreEqual("", VenueGridKitScene.SignatureSuffix(null));
            Assert.AreEqual("", VenueGridKitScene.SignatureSuffix(""));
            Assert.AreEqual("|gk:dark_slate", VenueGridKitScene.SignatureSuffix("dark_slate"));
            Assert.AreEqual("|gk:warm_wood", VenueGridKitScene.SignatureSuffix("bilinmeyen"),
                "bilinmeyen kimlik varsayılana çözülür");
        }

        [Test]
        public void BuildSignature_ChangesWithStyle_AndLegacyPathIsUnchanged()
        {
            VenueInstanceState venue = Venue(VenueTier.Tier1, RoomKind.MainHall);
            string legacy = VenueRoomRenderer.BuildSignature(venue, null);
            string empty = VenueRoomRenderer.BuildSignature(venue, "");
            string wood = VenueRoomRenderer.BuildSignature(venue, "warm_wood");
            string slate = VenueRoomRenderer.BuildSignature(venue, "dark_slate");

            Assert.AreEqual(legacy, empty, "GridKit pasifken imza eskisiyle aynı");
            Assert.IsFalse(legacy.Contains(VenueGridKitScene.SignaturePrefix));
            Assert.AreNotEqual(legacy, wood, "GridKit aktif/pasif geçişi yeniden çizdirir");
            Assert.AreNotEqual(wood, slate, "stil değişince imza değişir");
            Assert.AreEqual(legacy + "|gk:warm_wood", wood, "eski imzanın sonuna ek; önceki kısım değişmez");
            Assert.AreEqual(wood, VenueRoomRenderer.BuildSignature(venue, "WARM_WOOD"));
        }

        [Test]
        public void BuildSignature_ChangesWhenSameCountFurnitureMovesDoor()
        {
            VenueInstanceState venue = Venue(VenueTier.Tier1, RoomKind.MainHall);
            venue.Rooms[0].Placements.Add(new ItemPlacementState { GridX = 5, GridY = 1, WidthCells = 2, HeightCells = 2 });
            Assert.IsTrue(VenueLayoutDefaults.TryGetEntrance(
                VenueCrowdPlanner.BuildOpenings(venue, VenueTier.Tier1), out VenueOpeningPlan doorA));
            Assert.AreEqual((4, 0), (doorA.CellX, doorA.CellY), "önkoşul: masa (5,1) kapıyı (4,0)'a taşıdı");
            string before = VenueRoomRenderer.BuildSignature(venue, "warm_wood");
            venue.Rooms[0].Placements[0].GridX = 4;
            Assert.IsTrue(VenueLayoutDefaults.TryGetEntrance(
                VenueCrowdPlanner.BuildOpenings(venue, VenueTier.Tier1), out VenueOpeningPlan doorB));
            Assert.AreEqual((6, 0), (doorB.CellX, doorB.CellY), "önkoşul: masa (4,1) kapıyı (6,0)'a taşıdı");
            string after = VenueRoomRenderer.BuildSignature(venue, "warm_wood");
            Assert.AreNotEqual(before, after, "eşya sayısı aynı kalsa da kapı hücresi imzayı değiştirir; Rebuild tetiklenir");
        }

        // ------------------------------------------------------------ kamera

        private static RoomLayout Hall(int w, int h)
        {
            return new RoomLayout(RoomKind.MainHall, VenueLayoutDefaults.MainHallId, 0, 0, w, h);
        }

        [Test]
        public void Framing_ThreeArgOverloadIsTheOldBehaviour()
        {
            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            VenueCameraFraming three = VenueLayoutDefaults.ComputeCameraFraming(layout, Aspect, true);
            VenueCameraFraming four = VenueLayoutDefaults.ComputeCameraFraming(layout, Aspect, true,
                VenueLayoutDefaults.MinOrthoSize);
            Assert.AreEqual(three.OrthoSize, four.OrthoSize, 0f);
            Assert.AreEqual(three.CenterX, four.CenterX, 0f);
            Assert.AreEqual(three.CenterY, four.CenterY, 0f);
        }

        [Test]
        public void Framing_SingleHall_FillsVisibleAreaAndStaysInsideSafeBand()
        {
            RoomLayout hall = Hall(10, 10);
            foreach (bool panelOpen in new[] { true, false })
            {
                VenueCameraFraming frame = VenueGridKitScene.ComputeFraming(VenueTier.Tier1, hall, Aspect, panelOpen);
                VenueLayout layout = VenueLayoutDefaults.BuildLayout(VenueTier.Tier1, new[] { hall },
                    VenueGridKitMetrics.WallHeightWu);
                float pxPerWu = 1080f / frame.ViewHeight;
                float leftPx = 960f + (layout.MinX - frame.CenterX) * pxPerWu;
                float rightPx = 960f + (layout.MaxX - frame.CenterX) * pxPerWu;
                float topPx = 540f - (layout.MaxY - frame.CenterY) * pxPerWu;
                float bottomPx = 540f - (layout.MinY - frame.CenterY) * pxPerWu;
                float safeRight = panelOpen ? VenueLayoutDefaults.PanelVisibleRightPx : 1920f;
                Assert.GreaterOrEqual(leftPx, VenueLayoutDefaults.PanelSideMargin - 0.5f, "panelOpen=" + panelOpen);
                Assert.LessOrEqual(rightPx, safeRight + 0.5f, "panelOpen=" + panelOpen);
                Assert.GreaterOrEqual(topPx, panelOpen ? VenueLayoutDefaults.AvailableTop - 1f : 0f, "panelOpen=" + panelOpen);
                Assert.LessOrEqual(bottomPx, panelOpen ? VenueLayoutDefaults.AvailableBottom + 1f : 1080f, "panelOpen=" + panelOpen);
                // Oda küçük/kenarda kalmaz: görünür genişliğin en az %60'ı dolu.
                float visibleWidthPx = safeRight - (panelOpen ? VenueLayoutDefaults.PanelSideMargin : 0f);
                Assert.GreaterOrEqual((rightPx - leftPx) / visibleWidthPx, 0.6f, "panelOpen=" + panelOpen);
                // Yatayda görünür alanın ortasında.
                float centerPx = (leftPx + rightPx) * 0.5f;
                float visibleCenter = (safeRight + (panelOpen ? VenueLayoutDefaults.PanelSideMargin : 0f)) * 0.5f;
                Assert.AreEqual(visibleCenter, centerPx, 2f, "panelOpen=" + panelOpen);
            }
        }

        // M13-QA-02: serbest uç parçaları (14 px = WallThicknessWu) elmas sınırının dışına taşar;
        // taşma dahil çizilen genişlik güvenli bantta kalır, kenarlarda gözle görülür boşluk bırakır.
        [Test]
        public void Framing_DrawnWallEndsAndSidePadStayInsideSafeBand()
        {
            RoomLayout hall = Hall(10, 10);
            foreach (float aspect in new[] { Aspect, 1459f / 821f, 16f / 10f })
            foreach (bool panelOpen in new[] { true, false })
            {
                VenueCameraFraming frame = VenueGridKitScene.ComputeFraming(VenueTier.Tier1, hall, aspect, panelOpen);
                VenueLayout layout = VenueLayoutDefaults.BuildLayout(VenueTier.Tier1, new[] { hall },
                    VenueGridKitMetrics.WallHeightWu);
                float pxPerWu = 1080f / frame.ViewHeight;
                float viewWidthPx = frame.ViewWidth * pxPerWu;
                float drawnLeft = layout.MinX - VenueGridKitMetrics.WallThicknessWu;
                float drawnRight = layout.MaxX + VenueGridKitMetrics.WallThicknessWu;
                float leftPx = viewWidthPx * 0.5f + (drawnLeft - frame.CenterX) * pxPerWu;
                float rightPx = viewWidthPx * 0.5f + (drawnRight - frame.CenterX) * pxPerWu;
                // Piksel 1920 genişlik ölçeğine çevrilir.
                float scale = 1920f / viewWidthPx;
                leftPx *= scale;
                rightPx *= scale;
                float safeLeft = panelOpen ? VenueLayoutDefaults.PanelSideMargin : 0f;
                float safeRight = panelOpen ? VenueLayoutDefaults.PanelVisibleRightPx : 1920f;
                string tag = "aspect=" + aspect + " panelOpen=" + panelOpen;
                Assert.GreaterOrEqual(leftPx, safeLeft + 15f, tag);
                Assert.LessOrEqual(rightPx, safeRight - 15f, tag);
            }
        }

        [Test]
        public void Framing_SidePadDoesNotMoveTheCenter()
        {
            RoomLayout hall = Hall(10, 10);
            VenueLayout layout = VenueLayoutDefaults.BuildLayout(VenueTier.Tier1, new[] { hall },
                VenueGridKitMetrics.WallHeightWu);
            VenueCameraFraming kit = VenueGridKitScene.ComputeFraming(VenueTier.Tier1, hall, Aspect, false);
            Assert.AreEqual((layout.MinX + layout.MaxX) * 0.5f, kit.CenterX, 1e-4f);
        }

        [Test]
        public void Framing_SingleHall_IsTighterThanAllSlotsFrame()
        {
            VenueCameraFraming all = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier1, Aspect, true);
            VenueCameraFraming single = VenueGridKitScene.ComputeFraming(VenueTier.Tier1, Hall(10, 10), Aspect, true);
            Assert.Less(single.OrthoSize, all.OrthoSize, "tek oda tüm slotlardan daha yakın çerçevelenir");
            Assert.Less(single.CenterX, all.CenterX, "kamera ana salona (sola) kayar; kabuk odalar çerçeveyi sağa çekmez");
        }

        [Test]
        public void Framing_SmallHall_ClampsToGridKitMinOrtho()
        {
            VenueCameraFraming frame = VenueGridKitScene.ComputeFraming(VenueTier.Tier1, Hall(3, 3), Aspect, true);
            Assert.AreEqual(VenueGridKitScene.MinOrthoSize, frame.OrthoSize, 1e-4f);
            Assert.Less(VenueGridKitScene.MinOrthoSize, VenueLayoutDefaults.MinOrthoSize);
        }

        [Test]
        public void Framing_UsesGridKitWallHeightNotLegacy()
        {
            VenueLayout kit = VenueLayoutDefaults.BuildLayout(VenueTier.Tier1, new[] { Hall(10, 10) },
                VenueGridKitMetrics.WallHeightWu);
            VenueLayout legacy = VenueLayoutDefaults.BuildLayout(VenueTier.Tier1, new[] { Hall(10, 10) },
                VenueLayoutDefaults.WallHeightWorld);
            Assert.AreEqual(VenueLayoutDefaults.WallHeightWorld - VenueGridKitMetrics.WallHeightWu,
                legacy.MaxY - kit.MaxY, 1e-4f);
            Assert.AreEqual(kit.MinX, legacy.MinX, 0f);
        }

        [Test]
        public void BuildLayout_EmptyRooms_IsSafe()
        {
            VenueLayout layout = VenueLayoutDefaults.BuildLayout(VenueTier.Tier1, null, 1f);
            Assert.AreEqual(0, layout.Rooms.Length);
            VenueCameraFraming frame = VenueLayoutDefaults.ComputeCameraFraming(layout, Aspect, true,
                VenueGridKitScene.MinOrthoSize);
            Assert.AreEqual(VenueGridKitScene.MinOrthoSize, frame.OrthoSize, 1e-4f);
        }

        [Test]
        public void LegacyTier1Layout_BoundsUnchangedByRefactor()
        {
            // BuildLayout/ComputeBounds yeniden düzenlemesi eski GetLayout sınırlarını değiştirmedi.
            VenueLayout t1 = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            VenueLayout rebuilt = VenueLayoutDefaults.BuildLayout(VenueTier.Tier1, t1.Rooms,
                VenueLayoutDefaults.WallHeightWorld);
            Assert.AreEqual(t1.MinX, rebuilt.MinX, 0f);
            Assert.AreEqual(t1.MaxX, rebuilt.MaxX, 0f);
            Assert.AreEqual(t1.MinY, rebuilt.MinY, 0f);
            Assert.AreEqual(t1.MaxY, rebuilt.MaxY, 0f);
        }
    }
}
