using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.Tests.WP4;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// FIX-23 (r10): yerleştirme hayaleti (oda içi ilk geçerli hücre, yeşil/kırmızı
    /// tint + parlak ayak izi çerçevesi, ipucu pili), anlık olay dünya pini
    /// (40 px altın/kırmızı ünlem, nabız, hedef eşya/oda merkezi, olay bitince
    /// kalkma) ve karar kartı X düğmesi (44×44 krem-altın kapsül, 16 px iç pay,
    /// ≥4.5:1 kontrast). 1920×1080 sınır kutusu testleri dahil.
    /// </summary>
    [TestFixture]
    public class Fix23R10VisualTests
    {
        private Wp4FakeCatalog _catalog;
        private GameState _state;
        private VenueInstanceState _venue;
        private RoomInstanceState _room;

        [SetUp]
        public void SetUp()
        {
            _catalog = Wp4TestData.MakeCatalog();
            _state = Wp4TestData.MakeStateWithVenue(_catalog, "venue_tier1_harbor", 100000);
            _venue = _state.Venues[0];
            _room = _venue.Rooms[0];
            _room.BlockedCells.Clear();
        }

        private ItemDefinitionData Item(string id)
        {
            ItemDefinitionData def;
            _catalog.TryGetItem(id, out def);
            return def;
        }

        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min,
                label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        private static bool Overlaps(Rect a, Rect b)
        {
            return a.x < b.x + b.width && a.x + a.width > b.x
                && a.y < b.y + b.height && a.y + a.height > b.y;
        }

        // ------------------------------------------------------------
        // 1. Yerleştirme hayaleti (VP10-13 / [YENİ-12])
        // ------------------------------------------------------------

        [Test]
        public void PlacementGhost_TintsAndFrameUseValidInvalidColors()
        {
            Assert.AreEqual(ItemPlacementView.GhostValidColor, ItemPlacementView.GhostTint(true));
            Assert.AreEqual(ItemPlacementView.GhostInvalidColor, ItemPlacementView.GhostTint(false));
            Assert.AreEqual(ItemPlacementView.GhostValidFrameColor, ItemPlacementView.GhostFrameColor(true));
            Assert.AreEqual(ItemPlacementView.GhostInvalidFrameColor, ItemPlacementView.GhostFrameColor(false));

            // Geçerli yeşil ailesi, geçersiz kırmızı ailesi.
            Color validFrame = ItemPlacementView.GhostFrameColor(true);
            Color invalidFrame = ItemPlacementView.GhostFrameColor(false);
            Assert.Greater(validFrame.g, validFrame.r, "geçerli çerçeve yeşil baskın");
            Assert.Greater(validFrame.g, validFrame.b);
            Assert.Greater(invalidFrame.r, invalidFrame.g, "geçersiz çerçeve kırmızı baskın");
            Assert.Greater(invalidFrame.r, invalidFrame.b);
            Assert.That(validFrame.a, Is.GreaterThanOrEqualTo(0.85f), "çerçeve net görünür");
            Assert.That(invalidFrame.a, Is.GreaterThanOrEqualTo(0.85f));
            Assert.AreNotEqual(validFrame, ItemPlacementView.GhostValidColor);
            Assert.AreNotEqual(invalidFrame, ItemPlacementView.GhostInvalidColor);
            Assert.That(ItemPlacementView.GhostValidColor.a, Is.InRange(0.35f, 0.75f), "hayalet yarı saydam");
            Assert.That(ItemPlacementView.GhostInvalidColor.a, Is.InRange(0.35f, 0.75f));

            Color validCell = ItemPlacementView.GhostCellColor(true);
            Color invalidCell = ItemPlacementView.GhostCellColor(false);
            Assert.AreEqual(ItemPlacementView.GhostValidColor.r, validCell.r, 0.001f);
            Assert.AreEqual(ItemPlacementView.GhostValidColor.g, validCell.g, 0.001f);
            Assert.AreEqual(ItemPlacementView.GhostInvalidColor.r, invalidCell.r, 0.001f);
            Assert.That(validCell.a, Is.LessThan(ItemPlacementView.GhostValidColor.a), "hücre dolgusu daha şeffaf");
            Assert.That(validCell.a, Is.GreaterThan(0.15f));
            Assert.That(ItemPlacementView.GhostFrameThickness, Is.InRange(0.04f, 0.12f));

            Assert.AreEqual("Click to place · R rotate · Esc cancel", ItemPlacementView.GhostHintText);
            Assert.AreEqual(ItemPlacementView.GhostHintText, PlacementGhostHintLayout.HintText);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PlacementGhost_SpritePreservesDetailAndStatusHue(bool valid)
        {
            Color tint = ItemPlacementView.GhostSpriteTint(valid);
            Assert.That(Mathf.Min(tint.r, tint.g, tint.b), Is.GreaterThanOrEqualTo(0.8f));
            Assert.That(tint.a, Is.InRange(0.85f, 0.99f), "eşya belirgin ve hâlâ yarı saydam");
            Assert.Greater(valid ? tint.g : tint.r, valid ? tint.r : tint.g);
        }

        [Test]
        public void PlacementGhost_HintContentStaysFixedInScreenSpaceCamera()
        {
            var cameraObject = new GameObject("PlacementCamera", typeof(Camera));
            var hint = new GameObject("GhostHint", typeof(RectTransform), typeof(Canvas));
            try
            {
                var canvas = hint.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                PlacementGhostHintLayout.ApplyHintRect(hint.GetComponent<RectTransform>(), 1f);
                var pill = new GameObject("Pill", typeof(RectTransform)).GetComponent<RectTransform>();
                var label = new GameObject("Label", typeof(RectTransform)).GetComponent<RectTransform>();
                pill.SetParent(hint.transform, false);
                label.SetParent(hint.transform, false);
                PlacementGhostHintLayout.ApplyHintContent(pill, label);

                canvas.worldCamera = cameraObject.GetComponent<Camera>();
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                Canvas.ForceUpdateCanvases();

                foreach (var child in new[] { pill, label })
                {
                    Assert.AreEqual(Vector2.one * 0.5f, child.anchorMin);
                    Assert.AreEqual(child.anchorMin, child.anchorMax);
                    Assert.AreEqual(Vector2.zero, child.anchoredPosition);
                }
                Assert.AreEqual(new Vector2(420f, 42f), pill.rect.size);
                Assert.AreEqual(new Vector2(388f, 34f), label.rect.size);
            }
            finally
            {
                Object.DestroyImmediate(hint);
                Object.DestroyImmediate(cameraObject);
            }
        }

        [TestCase(16f, 9f, 5f)]
        [TestCase(4f, 3f, 8f)]
        [TestCase(21f, 9f, 3f)]
        public void PlacementGhost_WorldHintWaitsForCameraAndStaysInsideReferenceArea(
            float width, float height, float orthoSize)
        {
            var cameraObject = new GameObject("PlacementCamera", typeof(Camera));
            var hintObject = new GameObject("GhostHint", typeof(RectTransform), typeof(Canvas));
            try
            {
                var camera = cameraObject.GetComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = orthoSize;
                camera.aspect = width / height;
                camera.transform.position = new Vector3(0f, 0f, -10f);
                hintObject.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                var hint = hintObject.GetComponent<RectTransform>();
                PlacementGhostHintLayout.PositionWorldHint(hint, null, Vector3.zero);
                Assert.IsFalse(hintObject.activeSelf, "ölçeksiz ipucu sahneyi kapatmamalı");

                PlacementGhostHintLayout.PositionWorldHint(hint, camera, Vector3.zero);
                Assert.IsTrue(hintObject.activeSelf);
                var corners = new Vector3[4];
                hint.GetWorldCorners(corners);
                Vector3 size = camera.WorldToViewportPoint(corners[2]) - camera.WorldToViewportPoint(corners[0]);
                Assert.That(size.x, Is.InRange(0.1f, 0.22f), "420 / 1920 genişlik sınırı");
                Assert.That(size.y, Is.InRange(0.02f, 0.04f), "42 / 1080 yükseklik sınırı");
            }
            finally
            {
                Object.DestroyImmediate(hintObject);
                Object.DestroyImmediate(cameraObject);
            }
        }

        [Test]
        public void PlacementGhost_FirstValidCellIsInsideRoomAndSkipsTrashAndOccupancy()
        {
            ItemDefinitionData hilo = Item("hilo_table");
            Assert.IsTrue(PlacementLogic.IsFootprintInsideRoom(_room, 4, 0, 2, 1));
            Assert.IsFalse(PlacementLogic.IsFootprintInsideRoom(_room, 5, 0, 2, 1), "2x1 sağ kenarda taşar");
            Assert.IsFalse(PlacementLogic.IsFootprintInsideRoom(_room, -1, 0, 1, 1));
            Assert.IsTrue(PlacementLogic.IsFootprintInsideRoom(_room, 0, 3, 1, 1));
            Assert.IsFalse(PlacementLogic.IsFootprintInsideRoom(_room, 0, 4, 1, 1));

            // (0,0) ve (1,0) çöp → 2x1 hayalet x=0 ve x=1'de geçersiz; ilk geçerli hücre (2,0).
            _room.BlockedCells.Add(new GridCellState { X = 0, Y = 0 });
            _room.BlockedCells.Add(new GridCellState { X = 1, Y = 0 });
            int gridX, gridY;
            bool found = PlacementLogic.TryFindFirstValidCell(_state, _venue, _room, hilo,
                ItemQuality.Standard, 0, "", _catalog, out gridX, out gridY);
            Assert.IsTrue(found, "geçerli hücre bulunmalı");
            Assert.AreEqual(2, gridX);
            Assert.AreEqual(0, gridY);
            Assert.IsTrue(PlacementLogic.IsFootprintInsideRoom(_room, gridX, gridY, 2, 1));
            PlacementGhostPreview preview = PlacementLogic.EvaluateGhost(_state, _venue, _room, hilo,
                ItemQuality.Standard, gridX, gridY, 0, "", _catalog);
            Assert.IsTrue(preview.IsValid, preview.ReasonCode);

            // Dolu hücre + çöp tüm odayı kapatırsa ilk geçerli hücre yoktur; hayalet
            // yine de oda içinde bir hücreye (0,0) düşer (kırmızı çerçeve).
            for (int y = 0; y < _room.GridHeight; y++)
            {
                for (int x = 0; x < _room.GridWidth; x++)
                {
                    _room.BlockedCells.Add(new GridCellState { X = x, Y = y });
                }
            }
            Assert.IsFalse(PlacementLogic.TryFindFirstValidCell(_state, _venue, _room, hilo,
                ItemQuality.Standard, 0, "", _catalog, out gridX, out gridY));
            Assert.IsTrue(PlacementLogic.TryFindFirstInRoomCell(_room, hilo, 0, out gridX, out gridY));
            Assert.AreEqual(0, gridX);
            Assert.AreEqual(0, gridY);
            Assert.IsTrue(PlacementLogic.IsFootprintInsideRoom(_room, gridX, gridY, 2, 1));
        }

        [Test]
        public void PlacementGhost_FootprintCornersSitOnFloorAndHintPillFits1920x1080()
        {
            Vector2 top, right, bottom, left;
            PlacementLogic.FootprintCorners(0, 0, 1, 1, out top, out right, out bottom, out left);
            Assert.AreEqual(0f, top.x, 0.001f);
            Assert.AreEqual(0.25f, top.y, 0.001f);
            Assert.AreEqual(0.5f, right.x, 0.001f);
            Assert.AreEqual(0f, right.y, 0.001f);
            Assert.AreEqual(0f, bottom.x, 0.001f);
            Assert.AreEqual(-0.25f, bottom.y, 0.001f);
            Assert.AreEqual(-0.5f, left.x, 0.001f);
            Assert.AreEqual(0f, left.y, 0.001f);
            // 2x1 iso paralelkenar: dış çerçeve hücre birleşimini sarar.
            PlacementLogic.FootprintCorners(0, 0, 2, 1, out top, out right, out bottom, out left);
            Assert.AreEqual(0f, top.x, 0.001f);
            Assert.AreEqual(0.25f, top.y, 0.001f);
            Assert.AreEqual(1f, right.x, 0.001f);
            Assert.AreEqual(-0.25f, right.y, 0.001f);
            Assert.AreEqual(0.5f, bottom.x, 0.001f);
            Assert.AreEqual(-0.5f, bottom.y, 0.001f);
            Assert.AreEqual(-0.5f, left.x, 0.001f);
            Assert.AreEqual(0f, left.y, 0.001f);

            Assert.That(PlacementGhostHintLayout.HintFontSize, Is.InRange(16f, 18f));
            Assert.AreEqual(PlacementGhostHintLayout.HintText, PlacementGhostHintLayout.HintText.Trim());
            Assert.LessOrEqual(PlacementGhostHintLayout.HintWidth, 520f);
            Assert.That(PlacementGhostHintLayout.HintHeight, Is.InRange(34f, 56f));
            AssertContrast(PlacementGhostHintLayout.TextColor, PlacementGhostHintLayout.SurfaceColor,
                4.5f, "hayalet ipucu metni");
            AssertContrast(PlacementGhostHintLayout.BorderColor, PlacementGhostHintLayout.SurfaceColor,
                3f, "hayalet ipucu altın çerçevesi");

            Rect[] blockers = PlacementGhostHintLayout.Blockers();
            Rect buildBar = HudLayout.BuildActionBarRect();
            Rect plan = HudLayout.PlanPanelRect();
            Rect capsule = HudLayout.CapsuleGroupRect();
            Rect objectives = HudLayout.ObjectivesCardRect();
            Rect tutorial = HudLayout.TutorialVenueBubbleRectFor(HudLayout.TutorialVenueBubbleMaxHeight);
            for (int y = 0; y <= 1080; y += 40)
            {
                for (int x = 0; x <= 1920; x += 40)
                {
                    Rect hint = PlacementGhostHintLayout.ResolveRect(x, y);
                    Assert.AreEqual(PlacementGhostHintLayout.HintWidth, hint.width, 0.001f);
                    Assert.AreEqual(PlacementGhostHintLayout.HintHeight, hint.height, 0.001f);
                    Assert.GreaterOrEqual(hint.x, 24f, "sol güvenli pay (" + x + "," + y + ")");
                    Assert.LessOrEqual(hint.x + hint.width, 1920f - 24f, "sağ güvenli pay");
                    Assert.GreaterOrEqual(hint.y, 112f, "üst güvenli pay");
                    Assert.LessOrEqual(hint.y + hint.height, 984f, "alt güvenli pay");
                    Assert.IsFalse(Overlaps(hint, buildBar), "ipucu alt aksiyon çubuğuyla çakışmaz");
                    Assert.IsFalse(Overlaps(hint, plan), "ipucu PLAN paneliyle çakışmaz");
                    Assert.IsFalse(Overlaps(hint, capsule), "ipucu HUD kapsülüyle çakışmaz");
                    Assert.IsFalse(Overlaps(hint, objectives), "ipucu OBJECTIVES kartıyla çakışmaz");
                    Assert.IsFalse(Overlaps(hint, tutorial), "ipucu öğretici balonuyla çakışmaz");
                    Assert.IsFalse(PlacementGhostHintLayout.OverlapsAny(hint, blockers));
                }
            }

            // Hayaletin üstünde ortalanır: açık alanda merkez X korunur, alt kenar çapaya değer.
            Rect centered = PlacementGhostHintLayout.ResolveRect(700f, 560f);
            Assert.AreEqual(700f, centered.x + centered.width * 0.5f, 0.01f);
            Assert.LessOrEqual(centered.y + centered.height, 560f);
        }

        [Test]
        public void PlacementGhost_SortingStaysAboveWallsAndCrowd_BelowUiAndHint()
        {
            int maxWorldOrder = int.MinValue;
            foreach (VenueTier tier in new[] { VenueTier.Tier1, VenueTier.Tier2, VenueTier.Tier3 })
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                for (int i = 0; i < layout.Rooms.Length; i++)
                {
                    RoomLayout room = layout.Rooms[i];
                    int maxDiag = room.GridX + room.Width - 1 + room.GridY + room.Height - 1;
                    int itemOrder = VenueSorting.ItemOrder(maxDiag * IsometricGridMath.SortingOrderPerDiagonal);
                    int balloon = VenueSorting.BalloonOrder(itemOrder);
                    if (balloon > maxWorldOrder) maxWorldOrder = balloon;
                }
            }
            Assert.That(PlacementModeController.GhostCellSortingOrder, Is.GreaterThan(maxWorldOrder),
                "hayalet hücre dolgusu duvar/kalabalık/eşya sıralamasının üstünde");
            Assert.That(PlacementModeController.GhostItemSortingOrder,
                Is.GreaterThan(PlacementModeController.GhostCellSortingOrder));
            Assert.That(PlacementModeController.GhostFrameSortingOrder,
                Is.GreaterThan(PlacementModeController.GhostItemSortingOrder),
                "ayak izi çerçevesi nesne hayaletinin üstünde");
            Assert.Less(PlacementModeController.GhostFrameSortingOrder, VenueSorting.UiCanvasOrder);
            Assert.Less(PlacementModeController.GhostFrameSortingOrder, VenueSorting.UiCanvasOrder - 40,
                "hayalet ipucu pili çerçevenin üstünde kalır");
            Assert.Greater(PlacementModeController.GhostCellSortingOrder, 0,
                "kırmızı/yeşil karo ön duvarın (negatif dünya sırası) altında kalmaz");
        }

        [Test]
        public void SelectedItem_HasGoldTintAndVisibleRingAboveWorldSprites()
        {
            Assert.AreEqual(new Color(1f, 0.88f, 0.45f, 1f), ItemPlacementView.SelectedTintColor);
            Assert.AreEqual(1f, ItemPlacementView.SelectionRingColor.a, 0.001f);
            Assert.Greater(ItemPlacementView.SelectionRingColor.r, ItemPlacementView.SelectionRingColor.b,
                "seçim halkası sıcak altın ton");
            Assert.That(ItemPlacementView.SelectionRingSortingOrder,
                Is.GreaterThan(VenueSorting.BalloonOrder(VenueSorting.ItemOrder(360))),
                "halka duvar/kalabalık/eşyaların üstünde");
            Assert.Less(ItemPlacementView.SelectionRingSortingOrder,
                PlacementModeController.GhostCellSortingOrder, "hayalet seçim halkasının üstünde");
            Assert.That(ItemPlacementView.SelectionRingScaleForFootprint(1, 1), Is.InRange(0.65f, 0.75f));
            Assert.That(ItemPlacementView.SelectionRingScaleForFootprint(2, 1), Is.InRange(1.0f, 1.1f));
            Assert.That(ItemPlacementView.SelectionRingScaleForFootprint(2, 2), Is.InRange(1.35f, 1.45f));
            // 2×2 masa halkası ayak izini (~2×1 wu) sarar, 1×1 hücrede çerçeve hücreyi (~1×0.5) kapsar.
            Assert.GreaterOrEqual(ItemPlacementView.SelectionRingBaseWidth
                * ItemPlacementView.SelectionRingScaleForFootprint(2, 2), 2f);
            Assert.GreaterOrEqual(ItemPlacementView.SelectionRingBaseWidth
                * ItemPlacementView.SelectionRingScaleForFootprint(1, 1), 1f);
            Assert.GreaterOrEqual(ItemPlacementView.SelectionRingBaseHeight
                * ItemPlacementView.SelectionRingScaleForFootprint(2, 2), 1f);
        }

        // ------------------------------------------------------------
        // 2. Anlık olay dünya pini (VP10-05 / BUG-R10-03)
        // ------------------------------------------------------------

        [Test]
        public void InstantEventPin_HasVisibleSizeContrastPulseAndSummary()
        {
            Assert.That(InstantEventBar.WorldPinSize, Is.InRange(46f, 48f), "FIX-25b pin 46-48 px");
            Assert.GreaterOrEqual(InstantEventBar.WorldPinSize, InstantEventBar.WorldPinSizeMin);
            Assert.LessOrEqual(InstantEventBar.WorldPinSize, InstantEventBar.WorldPinSizeMax);
            Assert.That(InstantEventBar.WorldPinSizeMin, Is.GreaterThanOrEqualTo(44f));
            Assert.AreEqual(InstantEventBar.WorldPinSize, InstantEventPinLayout.PinSize);
            Assert.That(InstantEventBar.WorldPinPulseAmplitude, Is.InRange(0.02f, 0.12f));
            Assert.LessOrEqual(InstantEventBar.WorldPinSize * (1f + InstantEventBar.WorldPinPulseAmplitude),
                InstantEventBar.WorldPinSizeMax, "nabız üst sınırı 48 px'i aşmaz");
            Assert.GreaterOrEqual(InstantEventBar.WorldPinSize * (1f - InstantEventBar.WorldPinPulseAmplitude),
                InstantEventBar.WorldPinSizeMin, "nabız alt sınırı 44 px'in altına düşmez");
            Assert.Greater(InstantEventBar.WorldPinPulseSpeed, 1f);

            AssertContrast(InstantEventBar.PinGlyphColor, InstantEventBar.PinFillColor, 4.5f, "pin ünlem glifi");
            Assert.Greater(UiTheme.ContrastRatio(InstantEventBar.PinRingColor, InstantEventBar.PinFillColor), 2f,
                "altın halka kırmızı gövdeden ayrışır");
            Assert.AreEqual("WorldPinsRoot", InstantEventBar.WorldPinsRootName);

            Assert.IsTrue(InstantEventBar.IsWorldPinPhase(NightPhase.Open));
            Assert.IsTrue(InstantEventBar.IsWorldPinPhase(NightPhase.DecisionEvent));
            Assert.IsFalse(InstantEventBar.IsWorldPinPhase(NightPhase.Plan), "plan fazında pin yok");
            Assert.IsFalse(InstantEventBar.IsWorldPinPhase(NightPhase.Report), "rapor fazında pin yok");

            string summary = InstantEventBar.PinSummaryText("Mess on the Floor", 28);
            StringAssert.Contains("Mess on the Floor", summary);
            StringAssert.Contains("28s", summary);
            StringAssert.Contains("EVENT LOG", summary);
            string untimed = InstantEventBar.PinSummaryText("Burst Pipe", 0);
            StringAssert.Contains("Burst Pipe", untimed);
            StringAssert.Contains("EVENT LOG", untimed);
            Assert.IsFalse(untimed.Contains("left"), "süre yoksa kalan saniye yazılmaz");
        }

        [Test]
        public void InstantEventPin_Fix25UsesNavyGroundGoldRingRedBadgeAndCreamGlyph()
        {
            // FIX-25 + FIX-25b (BUG-R14-03): 46 px pin koyu lacivert disk + ~3 px
            // altin halka + kirmizi ic disk + krem unlem; katman yaricaplari ic ice.
            Assert.AreEqual(UiTheme.Navy900, InstantEventBar.PinNavyColor);
            Assert.AreEqual(UiTheme.Gold400, InstantEventBar.PinRingColor);
            Assert.AreEqual(UiTheme.Red600, InstantEventBar.PinFillColor);
            Assert.AreNotEqual(InstantEventBar.PinNavyColor, InstantEventBar.PinFillColor);
            Assert.Greater(InstantEventBar.WorldPinRedDiscRatio, 0.15f);
            Assert.Greater(InstantEventBar.WorldPinGoldRingInnerRatio, InstantEventBar.WorldPinRedDiscRatio);
            Assert.Greater(InstantEventBar.WorldPinGoldRingOuterRatio, InstantEventBar.WorldPinGoldRingInnerRatio);
            Assert.Greater(InstantEventBar.WorldPinNavyOuterRatio, InstantEventBar.WorldPinGoldRingOuterRatio);
            Assert.That(InstantEventBar.WorldPinNavyOuterRatio, Is.LessThanOrEqualTo(0.48f));
            float ringPx = (InstantEventBar.WorldPinGoldRingOuterRatio
                - InstantEventBar.WorldPinGoldRingInnerRatio) * InstantEventBar.WorldPinSize;
            Assert.That(ringPx, Is.InRange(2.5f, 3.5f), "altin halka ~3 px");
            Assert.That(InstantEventBar.WorldPinTextureSize, Is.GreaterThanOrEqualTo(96),
                "yuksek cozunurluklu pin dokusu 46 px'te net cizilir");
            AssertContrast(InstantEventBar.PinGlyphColor, InstantEventBar.PinFillColor, 4.5f, "pin ünlem");
            AssertContrast(InstantEventBar.PinRingColor, InstantEventBar.PinNavyColor, 4.5f, "altın halka / lacivert zemin");
            Assert.Greater(UiTheme.ContrastRatio(InstantEventBar.PinRingColor, InstantEventBar.PinNavyColor), 2f,
                "altin halka lacivert zeminden ayrışır");
            Assert.Greater(UiTheme.ContrastRatio(InstantEventBar.PinFillColor, InstantEventBar.PinNavyColor), 2f,
                "kirmizi disk lacivert zeminden ayrışır");
            Assert.AreEqual("WorldPinsRoot", InstantEventBar.WorldPinsRootName);
        }

        [Test]
        public void InstantEventPin_Fix25cProjectsMainHallCenterToSameReferencePointAtAnyCameraResolution()
        {
            // FIX-25c (r15): "Mess on the Floor" gibi hedefsiz olay ana salon
            // ortasına düşer. Dünya→ekran dönüşümü kamera piksel dikdörtgenine
            // göre yapılmalı; Game view 1024x576 iken yakalama RenderTexture'ı
            // 1920x1080 olsa da aynı referans noktaya oturmalı.
            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            Assert.IsTrue(layout.TryGetRoom(RoomKind.MainHall, out RoomLayout hall));
            _room.GridWidth = hall.Width;
            _room.GridHeight = hall.Height;
            var noTarget = new EventInstanceState { InstanceId = "evt-mess", Kind = EventKind.Instant };
            Vector3 world = InstantEventBar.PinWorldPosition(noTarget, _venue, Vector3.zero);
            VenueCameraFraming framing = VenueLayoutDefaults.ComputeCameraFraming(
                layout, 16f / 9f, panelOpen: false);
            Vector3 cameraPos = new Vector3(framing.CenterX, framing.CenterY, -10f);
            Vector2 expectedRef = InstantEventPinLayout.OrthographicWorldToReference(
                world, cameraPos, framing.OrthoSize, 16f / 9f);
            // Ana salon ekranın üst-sağ PLAN bölgesinde değil, diorama merkezinde.
            // (V01/V02: T1'de Bar ana salona sağdan bitişince diorama sınırları
            // hafif sağa genişledi; ana salon hâlâ görünür alanın sol-orta bandında.)
            Assert.That(expectedRef.x, Is.InRange(620f, 880f), "hedef yatayda ana salon");
            Assert.That(expectedRef.y, Is.InRange(380f, 540f), "hedef dikeyde ana salon");

            int[][] resolutions = { new[] { 1024, 576 }, new[] { 1920, 1080 } };
            for (int i = 0; i < resolutions.Length; i++)
            {
                float w = resolutions[i][0];
                float h = resolutions[i][1];
                var camScreen = new Vector2(
                    (0.5f + (world.x - framing.CenterX) / framing.ViewWidth) * w,
                    (0.5f + (world.y - framing.CenterY) / framing.ViewHeight) * h);
                Vector2 mapped = InstantEventPinLayout.CameraScreenToReference(
                    camScreen, new Rect(0f, 0f, w, h));
                Assert.AreEqual(expectedRef.x, mapped.x, 0.01f,
                    "kamera pikseli " + w + "x" + h + " referans X");
                Assert.AreEqual(expectedRef.y, mapped.y, 0.01f,
                    "kamera pikseli " + w + "x" + h + " referans Y");
            }
            // Eski hata: 1920x1080 RT pikselini Screen=1024x576 ölçeğiyle çarpmak
            // hedefi (1367,-114)'e taşıyıp PLAN paneli soluna itiyordu.
            float oldBuggyX = (expectedRef.x / HudLayout.ReferenceWidth * 1920f) * (1920f / 1024f);
            Assert.Greater(System.Math.Abs(oldBuggyX - expectedRef.x), 400f, "eski ölçek hatası tekrarlamaz");

            Rect pinRect = InstantEventPinLayout.ResolveRect(expectedRef.x, expectedRef.y);
            Assert.AreEqual(expectedRef.x, pinRect.x + pinRect.width * 0.5f, 0.01f,
                "pin merkezi hedef X (clamp/bloker kaydırmadı)");
            Assert.AreEqual(expectedRef.y, pinRect.y + pinRect.height * 0.5f, 0.01f,
                "pin merkezi hedef Y (clamp/bloker kaydırmadı)");
            Assert.IsFalse(InstantEventPinLayout.OverlapsAny(pinRect, InstantEventPinLayout.Blockers()),
                "ana salon merkezi HUD/PLAN engellerinin altında değil");
            Assert.GreaterOrEqual(pinRect.width, 44f);

            var root = new Rect(0f, 0f, 1920f, 1080f);
            Vector2 local = InstantEventPinLayout.RootLocalPosition(root, pinRect, pinRect.width);
            Rect back = InstantEventPinLayout.ReferenceRectFromRootLocal(root, local, pinRect.width);
            float dx = (back.x + back.width * 0.5f) - expectedRef.x;
            float dy = (back.y + back.height * 0.5f) - expectedRef.y;
            Assert.LessOrEqual(System.Math.Abs(dx), 0.01f, "yerel→referans X ±8 px içinde (tam eşleşme)");
            Assert.LessOrEqual(System.Math.Abs(dy), 0.01f, "yerel→referans Y ±8 px içinde (tam eşleşme)");

            // TEST2-01: Komşu odalar kadrajı değiştirir. Salonun ekrandaki
            // merkezini güncel yerleşimin dört köşe hücresinden hesapla.
            int lastX = hall.GridX + hall.Width - 1;
            int lastY = hall.GridY + hall.Height - 1;
            IsoWorldPosition[] cornerWorld =
            {
                IsometricGridMath.GridCellCenterToWorld(hall.GridX, hall.GridY),
                IsometricGridMath.GridCellCenterToWorld(lastX, hall.GridY),
                IsometricGridMath.GridCellCenterToWorld(hall.GridX, lastY),
                IsometricGridMath.GridCellCenterToWorld(lastX, lastY)
            };
            Vector2[] corners = new Vector2[cornerWorld.Length];
            for (int i = 0; i < cornerWorld.Length; i++)
            {
                corners[i] = InstantEventPinLayout.OrthographicWorldToReference(
                    new Vector3(cornerWorld[i].X, cornerWorld[i].Y, 0f),
                    cameraPos, framing.OrthoSize, 16f / 9f);
            }
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            for (int i = 0; i < corners.Length; i++)
            {
                minX = Mathf.Min(minX, corners[i].x);
                maxX = Mathf.Max(maxX, corners[i].x);
                minY = Mathf.Min(minY, corners[i].y);
                maxY = Mathf.Max(maxY, corners[i].y);
            }
            float roomLiftPx = (InstantEventBar.WorldPinHeightOffset + 0.15f)
                * HudLayout.ReferenceHeight / framing.ViewHeight;
            Assert.AreEqual((minX + maxX) * 0.5f, pinRect.center.x, 0.01f, "pin salonun yatay merkezinde");
            Assert.AreEqual((minY + maxY) * 0.5f - roomLiftPx, pinRect.center.y, 0.01f,
                "pin salon merkezinin oda pini yüksekliği kadar üstünde");
            Assert.That(pinRect.xMin, Is.GreaterThanOrEqualTo(minX));
            Assert.That(pinRect.xMax, Is.LessThanOrEqualTo(maxX));
            Assert.That(pinRect.yMin, Is.GreaterThanOrEqualTo(minY));
            Assert.That(pinRect.yMax, Is.LessThanOrEqualTo(maxY));
        }

        [Test]
        public void InstantEventPin_AnchorsToTargetPlacementOrRoomCenterAndFits1920x1080()
        {
            ItemDefinitionData hilo = Item("hilo_table");
            BuildOperationResult placed = BuildVenueService.TryBuyAndPlace(_state, _venue, _room,
                "hilo_table", ItemQuality.Standard, 1, 1, 0, _catalog);
            Assert.IsTrue(placed.Success, placed.ReasonCode ?? "");
            var instance = new EventInstanceState
            {
                InstanceId = "evt-1",
                Kind = EventKind.Instant,
                TargetPlacementId = placed.PlacementId
            };
            Vector3 withTarget = InstantEventBar.PinWorldPosition(instance, _venue, Vector3.zero);
            IsoWorldPosition expectedCenter = IsometricGridMath.FootprintCenterToWorld(1, 1, 2, 1);
            Assert.AreEqual(expectedCenter.X, withTarget.x, 0.001f);
            Assert.AreEqual(expectedCenter.Y + InstantEventBar.WorldPinHeightOffset, withTarget.y, 0.001f);

            Vector3 shifted = InstantEventBar.PinWorldPosition(instance, _venue, new Vector3(10f, 0f, 0f));
            Assert.AreEqual(withTarget.x + 10f, shifted.x, 0.001f);
            Assert.AreEqual(withTarget.y, shifted.y, 0.001f);

            var noTarget = new EventInstanceState { InstanceId = "evt-2", Kind = EventKind.Instant };
            Vector3 roomCenter = InstantEventBar.PinWorldPosition(noTarget, _venue, Vector3.zero);
            IsoWorldPosition expectedRoom = IsometricGridMath.FootprintCenterToWorld(0, 0,
                _room.GridWidth, _room.GridHeight);
            Assert.AreEqual(expectedRoom.X, roomCenter.x, 0.001f);
            Assert.GreaterOrEqual(roomCenter.y, expectedRoom.Y + InstantEventBar.WorldPinHeightOffset);
            Assert.AreNotEqual(withTarget, roomCenter);
            Assert.AreEqual(InstantEventBar.PinWorldPosition(noTarget, null, Vector3.zero).y,
                InstantEventBar.WorldPinHeightOffset, 0.001f);

            Rect buildBar = HudLayout.BuildActionBarRect();
            Rect plan = HudLayout.PlanPanelRect();
            Rect capsule = HudLayout.CapsuleGroupRect();
            Rect eventLog = HudLayout.EventLogCardRect(HudLayout.EventLogVisibleRows);
            Rect tutorial = HudLayout.TutorialVenueBubbleRectFor(HudLayout.TutorialVenueBubbleMaxHeight);
            Rect speed = HudLayout.SpeedBarRect();
            Rect[] blockers = InstantEventPinLayout.Blockers();
            for (int y = 0; y <= 1080; y += 30)
            {
                for (int x = 0; x <= 1920; x += 30)
                {
                    Rect pin = InstantEventPinLayout.ResolveRect(x, y);
                    Assert.AreEqual(InstantEventBar.WorldPinSize, pin.width, 0.001f);
                    Assert.AreEqual(InstantEventBar.WorldPinSize, pin.height, 0.001f);
                    Assert.GreaterOrEqual(pin.x, 24f, "pin sol güvenli pay (" + x + "," + y + ")");
                    Assert.LessOrEqual(pin.x + pin.width, 1920f - 24f, "pin sağ güvenli pay");
                    Assert.GreaterOrEqual(pin.y, 112f, "pin üst güvenli pay");
                    Assert.LessOrEqual(pin.y + pin.height, 988f, "pin alt güvenli pay");
                    Assert.IsFalse(Overlaps(pin, buildBar), "pin alt aksiyon çubuğuyla çakışmaz");
                    Assert.IsFalse(Overlaps(pin, plan), "pin PLAN paneliyle çakışmaz");
                    Assert.IsFalse(Overlaps(pin, capsule), "pin HUD kapsülüyle çakışmaz");
                    Assert.IsFalse(Overlaps(pin, eventLog), "pin EVENT LOG kartıyla çakışmaz");
                    Assert.IsFalse(Overlaps(pin, tutorial), "pin öğretici balonuyla çakışmaz");
                    Assert.IsFalse(Overlaps(pin, speed), "pin hız kapsülüyle çakışmaz");
                    Assert.IsFalse(InstantEventPinLayout.OverlapsAny(pin, blockers));
                }
            }

            // Açık alanda hedef merkez korunur (40×40 pin merkezli).
            Rect centered = InstantEventPinLayout.ResolveRect(700f, 500f);
            Assert.AreEqual(700f, centered.x + centered.width * 0.5f, 0.01f);
            Assert.AreEqual(500f, centered.y + centered.height * 0.5f, 0.01f);
        }

        // ------------------------------------------------------------
        // 3. Karar kartı kapatma X düğmesi (VP10-12 / [YENİ-11])
        // ------------------------------------------------------------

        [Test]
        public void DecisionCardCloseButton_Is44pxCreamGoldCapsuleWith16pxInsetAndContrast()
        {
            Assert.GreaterOrEqual(DecisionEventCard.CloseSize, 44f);
            Assert.GreaterOrEqual(DecisionEventCard.CloseSizeMin, 44f);
            Assert.AreEqual(44f, DecisionEventCard.CloseSize, 0.001f);
            Assert.AreEqual(16f, DecisionEventCard.CloseRight, 0.001f);
            Assert.AreEqual(16f, DecisionEventCard.CloseTop, 0.001f);
            Assert.That(DecisionEventCard.CloseFontSize, Is.InRange(18f, 26f));
            Assert.AreEqual(DecisionEventCard.CloseSurfaceColor, UiTheme.Cream100);
            Assert.AreEqual(DecisionEventCard.CloseHoverColor, UiTheme.Gold400);
            Assert.AreEqual(DecisionEventCard.CloseBorderColor, UiTheme.GoldBorder);
            Assert.AreEqual(DecisionEventCard.CloseLabelColor, UiTheme.Navy900);

            Rect panel = DecisionEventCard.PanelRect();
            Rect close = DecisionEventCard.CloseButtonRect();
            Assert.AreEqual(44f, close.width, 0.001f);
            Assert.AreEqual(44f, close.height, 0.001f);
            Assert.AreEqual(16f, panel.x + panel.width - (close.x + close.width), 0.01f, "sağ iç pay 16 px");
            Assert.AreEqual(16f, close.y - panel.y, 0.01f, "üst iç pay 16 px");
            Assert.IsTrue(HudLayout.IsOnScreen(close, 0f));
            Assert.IsTrue(HudLayout.IsOnScreen(panel, 16f));
            Assert.GreaterOrEqual(close.width * close.height, 44f * 44f, "tıklama alanı ≥44×44 px");
            Assert.IsFalse(Overlaps(close, DecisionEventCard.TitleRect()), "X başlıkla çakışmaz");
            Assert.IsFalse(Overlaps(close, DecisionEventCard.PortraitFrameRect()));

            // Kontrast: krem zeminde koyu lacivert X ve hover altın zeminde de ≥4.5:1.
            AssertContrast(DecisionEventCard.CloseLabelColor, DecisionEventCard.CloseSurfaceColor,
                4.5f, "X düğmesi normal");
            AssertContrast(DecisionEventCard.CloseLabelColor, DecisionEventCard.CloseHoverColor,
                4.5f, "X düğmesi hover altın");
            Color hoveredSurface = new Color(
                DecisionEventCard.CloseSurfaceColor.r * DecisionEventCard.CloseHoverTint.r,
                DecisionEventCard.CloseSurfaceColor.g * DecisionEventCard.CloseHoverTint.g,
                DecisionEventCard.CloseSurfaceColor.b * DecisionEventCard.CloseHoverTint.b,
                1f);
            AssertContrast(DecisionEventCard.CloseLabelColor, hoveredSurface, 4.5f, "X düğmesi hover tint");
            Assert.Greater(DecisionEventCard.CloseHoverTint.r + DecisionEventCard.CloseHoverTint.g
                + DecisionEventCard.CloseHoverTint.b, 1.5f, "hover altın tonlu");
            Assert.Less(DecisionEventCard.CloseHoverTint.b, 0.6f, "hover belirgin altın");
        }
    }
}
