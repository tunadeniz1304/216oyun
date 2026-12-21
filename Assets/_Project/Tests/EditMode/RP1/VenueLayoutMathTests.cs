using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.RP1
{
    /// <summary>
    /// RP-1 çok odalı mekân yerleşimi, ızgara hizalaması, kamera çerçevelemesi,
    /// oda karo seti adları, eski kayıt boyut göçü ve ambient kalabalık testleri.
    /// </summary>
    [TestFixture]
    public class VenueLayoutMathTests
    {
        private static readonly VenueTier[] AllTiers = { VenueTier.Tier1, VenueTier.Tier2, VenueTier.Tier3 };

        [Test]
        public void Layouts_HaveFourSixPlusNineRooms_AndMainHallAtOrigin()
        {
            VenueLayout t1 = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            Assert.AreEqual(4, t1.Rooms.Length, "Tier1 dört oda: main_hall, bar, front_paravan, toilet_cloakroom.");
            RoomLayout main;
            Assert.IsTrue(t1.TryGetRoom(RoomKind.MainHall, out main));
            Assert.AreEqual(0, main.GridX);
            Assert.AreEqual(0, main.GridY);
            Assert.AreEqual(10, main.Width);
            Assert.AreEqual(10, main.Height, "M13-G: Tier-1 ana salon kanonik boyutu 10x10");

            Assert.IsTrue(t1.TryGetRoom(RoomKind.Bar, out _));
            Assert.IsTrue(t1.TryGetRoom(RoomKind.FrontParavan, out _));
            Assert.IsTrue(t1.TryGetRoom(RoomKind.ToiletCloakroom, out _));

            VenueLayout t2 = VenueLayoutDefaults.GetLayout(VenueTier.Tier2);
            Assert.GreaterOrEqual(t2.Rooms.Length, 6);
            Assert.IsTrue(t2.TryGetRoom(RoomKind.SlotSalon, out _));
            Assert.IsTrue(t2.TryGetRoom(RoomKind.CashOffice, out _));
            Assert.IsTrue(t2.TryGetRoom(RoomKind.HiddenEntrance, out _));

            VenueLayout t3 = VenueLayoutDefaults.GetLayout(VenueTier.Tier3);
            Assert.AreEqual(9, t3.Rooms.Length);
            Assert.IsTrue(t3.TryGetRoom(RoomKind.Stage, out _));
            Assert.IsTrue(t3.TryGetRoom(RoomKind.VipRoom, out _));
        }

        [Test]
        public void Layouts_RoomsAreDisjoint_AndConnectedToMain()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                var occupied = new HashSet<int>();
                for (int r = 0; r < layout.Rooms.Length; r++)
                {
                    RoomLayout room = layout.Rooms[r];
                    for (int y = 0; y < room.Height; y++)
                    {
                        for (int x = 0; x < room.Width; x++)
                        {
                            int key = (room.GridX + x) * 1000 + (room.GridY + y);
                            Assert.IsTrue(occupied.Add(key), "Odalar çakışmamalı: " + tier + " " + room.Kind);
                        }
                    }
                }
                // BFS: odalar köşe/kenar komşuluğuyla (en fazla 1 hücre boşluk) bağlı olmalı.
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
                            int dx = System.Math.Max(0, System.Math.Max(other.GridX - (candidate.GridX + candidate.Width),
                                candidate.GridX - (other.GridX + other.Width)));
                            int dy = System.Math.Max(0, System.Math.Max(other.GridY - (candidate.GridY + candidate.Height),
                                candidate.GridY - (other.GridY + other.Height)));
                            if (dx <= 1 && dy <= 1)
                            {
                                reached.Add(candidate.Kind);
                                changed = true;
                                break;
                            }
                        }
                    }
                }
                Assert.AreEqual(layout.Rooms.Length, reached.Count, "Tüm odalar ana salona bağlı olmalı: " + tier);
            }
        }

        [Test]
        public void CameraFraming_FitsDioramaToTargetFill_AndOrthoScalesByTier()
        {
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                VenueCameraFraming frame = VenueLayoutDefaults.ComputeCameraFraming(tier, 16f / 9f, false);
                Assert.GreaterOrEqual(frame.OrthoSize, VenueLayoutDefaults.MinOrthoSize);
                float widthFraction = layout.WidthWorld / frame.ViewWidth;
                float heightFraction = layout.HeightWorld / frame.ViewHeight;
                Assert.That(widthFraction, Is.InRange(0.65f, 0.82f), "Diorama genişliği ekranın %65-82'si: " + tier);
                // C7: T2/T3 kompakt (deliksiz) ayak izi daha yatay olduğundan yükseklik
                // oranı %60-64'e iner; genişlik güvenli alanı doldurur, taşma yok.
                // M13-G: 10x10 ana salonla T2'nin ayak izi daha da yataylaştı (VIP aşağı indi);
                // yükseklik oranı ~%56'ya düşer. Alt sınır 0,55'e çekildi, taşma yine yok.
                Assert.That(heightFraction, Is.InRange(0.55f, 0.86f), "Diorama yüksekliği ekranın %60-86'sı: " + tier);
                // İçerik görünür alanın dışına taşmamalı.
                Assert.LessOrEqual(layout.MaxX, frame.CenterX + frame.ViewWidth * 0.5f + 0.001f);
                Assert.GreaterOrEqual(layout.MinX, frame.CenterX - frame.ViewWidth * 0.5f - 0.001f);
                Assert.LessOrEqual(layout.MaxY, frame.CenterY + frame.ViewHeight * 0.5f + 0.001f);
                Assert.GreaterOrEqual(layout.MinY, frame.CenterY - frame.ViewHeight * 0.5f - 0.001f);
            }
            float ortho1 = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier1, 16f / 9f, false).OrthoSize;
            float ortho3 = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier3, 16f / 9f, false).OrthoSize;
            Assert.GreaterOrEqual(ortho3, ortho1, "Büyük mekân daha uzaktan çerçevelenir.");
        }

        [Test]
        public void CameraFraming_PanelOpenShiftsContentToVisibleAreaCenter()
        {
            VenueCameraFraming open = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier1, 16f / 9f, false);
            VenueCameraFraming panel = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier1, 16f / 9f, true);
            Assert.AreEqual(0f, open.PanelShiftX, 0.0001f);
            Assert.Greater(panel.PanelShiftX, 0f, "Sağ panel açıkken kamera içeriği sola kaydırır.");
            Assert.Greater(panel.CenterX, open.CenterX + 1.5f);
            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            // Görünür alanın merkezi (ekranın ~%33'ü) içerik merkezine denk gelir.
            float contentCenterX = (layout.MinX + layout.MaxX) * 0.5f;
            float visibleCenterFraction = 0.5f - (panel.CenterX - contentCenterX) / panel.ViewWidth;
            Assert.AreEqual(VenueLayoutDefaults.PanelVisibleCenterFraction, visibleCenterFraction, 0.01f);
        }

        [Test]
        public void CameraFraming_PanelOpenFitsWholeDioramaLeftOfPlanPanel()
        {
            // FIX-7 (r8): gece de dahil PLAN paneli sağda açıkken tüm odalar panelin
            // solundaki görünür alana sığmalı; hiçbir oda panelin altında/ekran dışında kalmaz.
            // WP-7 (V04): PLAN paneli gerçek 560 px gövde (x 1344..1904) sağında kalır;
            // guvenli sahne alani sol 20 px ile panelden 16 px onceki x 1328 arasidir.
            const float panelLeftPx = 1344f;
            const float safeLeftPx = VenueLayoutDefaults.PanelSideMargin;
            const float safeRightPx = VenueLayoutDefaults.PanelVisibleRightPx;
            foreach (VenueTier tier in AllTiers)
            {
                VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
                VenueCameraFraming frame = VenueLayoutDefaults.ComputeCameraFraming(tier, 16f / 9f, panelOpen: true);
                float pxPerWu = 1080f / frame.ViewHeight;
                float leftPx = 960f + (layout.MinX - frame.CenterX) * pxPerWu;
                float rightPx = 960f + (layout.MaxX - frame.CenterX) * pxPerWu;
                float topPx = 540f - (layout.MaxY - frame.CenterY) * pxPerWu;
                float bottomPx = 540f - (layout.MinY - frame.CenterY) * pxPerWu;
                Assert.GreaterOrEqual(leftPx, safeLeftPx - 0.5f, tier + " sol kenar guvenli pay (ekran disina tasmaz)");
                Assert.LessOrEqual(rightPx, safeRightPx + 0.5f, tier + " sag kenar panelin altina tasmaz");
                Assert.LessOrEqual(rightPx, panelLeftPx - 16f + 0.5f, tier + " PLAN paneliyle en az 16 px bosluk");
                Assert.GreaterOrEqual(topPx, VenueLayoutDefaults.AvailableTop - 1f, tier + " ust HUD payi");
                Assert.LessOrEqual(bottomPx, VenueLayoutDefaults.AvailableBottom + 1f, tier + " alt aksiyon cubugu payi");
                // Diorama ekranin ~%68'i (panel solundaki guvenli alanin tamami) x %72-82'si.
                float widthFraction = (rightPx - leftPx) / 1920f;
                float heightFraction = (bottomPx - topPx) / 1080f;
                Assert.That(widthFraction, Is.InRange(0.66f, 0.76f), tier + " genislik orani");
                // M13-G: T2 yataylaştığından (10x10 ana salon) panel açıkken oran ~%52'ye iner.
                Assert.That(heightFraction, Is.InRange(0.50f, 0.84f), tier + " yukseklik orani");
            }
            // Panel açıkken güvenli alan (x 20..1328) / merkez (~674) sabitleri tutarlı.
            Assert.AreEqual(560f, VenueLayoutDefaults.PanelWidthPx, 0.01f);
            Assert.AreEqual(1344f, VenueLayoutDefaults.PanelLeftEdgePx, 0.01f);
            Assert.AreEqual(1328f, VenueLayoutDefaults.PanelVisibleRightPx, 0.01f);
            Assert.AreEqual(674f, VenueLayoutDefaults.PanelVisibleCenterFraction * 1920f, 0.5f);
            Assert.AreEqual(1308f, VenueLayoutDefaults.PanelVisibleWidthPx, 0.01f);
            // Gece (panelOpen=true) ve plan aynı kadrajı kullanır; eski panelOpen=false
            // kapalı panel varsayımı gece karelerinde sağ odaları panel altına sokuyordu.
            Assert.IsTrue(VenueLayoutDefaults.PanelVisibleCenterFraction > 0.34f);
            Assert.IsTrue(VenueLayoutDefaults.PanelVisibleWidthFill < VenueLayoutDefaults.WidthFill);
        }

        // HE-27: M13-G öncesi (e6fbd4e) T2 tüm-slot çerçevesi 16:9 referansı: 18,50 x 10,15 wu,
        // ortho 7,031 (panel kapalı) / 7,638 (panel açık); doluluk %74,0 / %68,1 genişlik,
        // %72,2 / %66,4 yükseklik. M13-G sonrası T2 çerçevesi bu oranları ±%5 korumalı.
        private const float PreM13Tier2WidthFillClosed = 0.74f;
        private const float PreM13Tier2WidthFillOpen = 1308f / 1920f;
        private const float PreM13Tier2HeightFillClosed = 10.15f / (2f * 7.03125f);
        private const float PreM13Tier2HeightFillOpen = 10.15f / (2f * 7.6376f);

        private static VenueBackdropDecorSpec[] BackdropDecorSpecs()
        {
            return VenueDecorPlanner.SpecsForTests();
        }

        private static VenueCameraFraming OwnedFrame(VenueTier tier, List<RoomInstanceState> rooms, bool panelOpen)
        {
            return VenueLayoutDefaults.ComputeOwnedCameraFraming(tier, rooms, 16f / 9f, panelOpen,
                VenueLayoutDefaults.Tier3DefaultDecor(), BackdropDecorSpecs());
        }

        private static bool ShellHasDecor(VenueTier tier, RoomKind kind)
        {
            RoomLayout slot;
            Assert.IsTrue(VenueLayoutDefaults.TryGetRoomLayout(tier, kind, out slot), tier + " " + kind + " slotu");
            return VenueLayoutDefaults.ShellSlotHasVisibleDecor(tier, kind, slot.Width, slot.Height,
                VenueLayoutDefaults.Tier3DefaultDecor(), BackdropDecorSpecs());
        }

        private static List<RoomKind> DrawnRoomKinds(VenueTier tier, List<RoomInstanceState> rooms)
        {
            VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
            var buffer = new VenueDrawnRoom[layout.Rooms.Length];
            int count = VenueLayoutDefaults.ResolveDrawnRooms(tier, rooms,
                VenueLayoutDefaults.Tier3DefaultDecor(), BackdropDecorSpecs(), buffer);
            var kinds = new List<RoomKind>(count);
            for (int i = 0; i < count; i++) kinds.Add(buffer[i].Slot.Kind);
            return kinds;
        }

        private static VenueCameraFraming ReferenceFrame(VenueTier tier, bool panelOpen, params RoomKind[] kinds)
        {
            VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
            var rooms = new RoomLayout[kinds.Length];
            for (int i = 0; i < kinds.Length; i++)
            {
                RoomLayout slot;
                Assert.IsTrue(layout.TryGetRoom(kinds[i], out slot), tier + " " + kinds[i] + " slotu");
                rooms[i] = slot;
            }
            VenueLayout reference = VenueLayoutDefaults.BuildLayout(tier, rooms, VenueLayoutDefaults.WallHeightWorld);
            return VenueLayoutDefaults.ComputeCameraFraming(reference, 16f / 9f, panelOpen,
                VenueLayoutDefaults.OwnedMinOrthoSize);
        }

        private static void AssertSameFraming(VenueCameraFraming expected, VenueCameraFraming actual, string context)
        {
            Assert.AreEqual(expected.OrthoSize, actual.OrthoSize, 0.0001f, context + " ortho");
            Assert.AreEqual(expected.CenterX, actual.CenterX, 0.0001f, context + " CenterX");
            Assert.AreEqual(expected.CenterY, actual.CenterY, 0.0001f, context + " CenterY");
            Assert.AreEqual(expected.ViewWidth, actual.ViewWidth, 0.0001f, context + " ViewWidth");
            Assert.AreEqual(expected.ViewHeight, actual.ViewHeight, 0.0001f, context + " ViewHeight");
            Assert.AreEqual(expected.PanelShiftX, actual.PanelShiftX, 0.0001f, context + " PanelShiftX");
        }

        private static void AssertBoundsInsideFrame(VenueCameraFraming frame, float minX, float maxX,
            float minY, float maxY, bool panelOpen, string context)
        {
            float pxPerWu = 1080f / frame.ViewHeight;
            float leftPx = 960f + (minX - frame.CenterX) * pxPerWu;
            float rightPx = 960f + (maxX - frame.CenterX) * pxPerWu;
            float topPx = 540f - (maxY - frame.CenterY) * pxPerWu;
            float bottomPx = 540f - (minY - frame.CenterY) * pxPerWu;
            if (panelOpen)
            {
                Assert.GreaterOrEqual(leftPx, VenueLayoutDefaults.PanelSideMargin - 0.5f, context + " sol guvenli pay");
                Assert.LessOrEqual(rightPx, VenueLayoutDefaults.PanelVisibleRightPx + 0.5f, context + " sag panel payi");
                Assert.GreaterOrEqual(topPx, VenueLayoutDefaults.AvailableTop - 1f, context + " ust HUD payi");
                Assert.LessOrEqual(bottomPx, VenueLayoutDefaults.AvailableBottom + 1f, context + " alt cubuk payi");
            }
            else
            {
                Assert.GreaterOrEqual(leftPx, 0f, context + " sol ekran");
                Assert.LessOrEqual(rightPx, 1920f, context + " sag ekran");
                Assert.GreaterOrEqual(topPx, 0f, context + " ust ekran");
                Assert.LessOrEqual(bottomPx, 1080f, context + " alt ekran");
            }
            Assert.LessOrEqual(maxX, frame.CenterX + frame.ViewWidth * 0.5f + 0.001f, context + " x sag");
            Assert.GreaterOrEqual(minX, frame.CenterX - frame.ViewWidth * 0.5f - 0.001f, context + " x sol");
            Assert.LessOrEqual(maxY, frame.CenterY + frame.ViewHeight * 0.5f + 0.001f, context + " y ust");
            Assert.GreaterOrEqual(minY, frame.CenterY - frame.ViewHeight * 0.5f - 0.001f, context + " y alt");
        }

        private static VenueInstanceState Tier2InitialVenue(int mainHallWidth = 10, int mainHallHeight = 10)
        {
            var venue = new VenueInstanceState { Tier = VenueTier.Tier2 };
            venue.Rooms = new List<RoomInstanceState>
            {
                new RoomInstanceState
                {
                    RoomInstanceId = "r-main", RoomDefinitionId = VenueLayoutDefaults.MainHallId, Kind = RoomKind.MainHall,
                    GridWidth = mainHallWidth, GridHeight = mainHallHeight
                },
                new RoomInstanceState
                {
                    RoomInstanceId = "r-bar", RoomDefinitionId = VenueLayoutDefaults.BarId, Kind = RoomKind.Bar,
                    GridWidth = 6, GridHeight = 5
                }
            };
            return venue;
        }

        private static VenueInstanceState OwnedVenue(VenueTier tier, params RoomKind[] kinds)
        {
            var venue = new VenueInstanceState { Tier = tier };
            venue.Rooms = new List<RoomInstanceState>();
            for (int i = 0; i < kinds.Length; i++)
            {
                RoomLayout slot;
                Assert.IsTrue(VenueLayoutDefaults.TryGetRoomLayout(tier, kinds[i], out slot));
                venue.Rooms.Add(new RoomInstanceState
                {
                    RoomInstanceId = "r-" + kinds[i], RoomDefinitionId = slot.RoomDefinitionId, Kind = kinds[i],
                    GridWidth = slot.Width, GridHeight = slot.Height
                });
            }
            return venue;
        }

        [Test]
        public void CameraFraming_Tier2_EskiYol_TumSlotCercevesi_M13G_Sonrasi_Kuculdu()
        {
            // Tanı kanıtı: sahiplik bilmeyen tüm-slot çerçeve M13-G sonrası 22,0 x 9,4 wu olur;
            // ortho 7,031 → 8,361 (+%19), yükseklik doluluğu %72 → %56, oda ölçeği ~%16 küçülür.
            VenueLayout full = VenueLayoutDefaults.GetLayout(VenueTier.Tier2);
            Assert.AreEqual(22.0f, full.WidthWorld, 0.001f);
            Assert.AreEqual(9.4f, full.HeightWorld, 0.001f);
            VenueCameraFraming closed = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier2, 16f / 9f, false);
            Assert.AreEqual(8.361f, closed.OrthoSize, 0.002f);
            Assert.Less(full.HeightWorld / closed.ViewHeight, 0.57f);
            VenueCameraFraming open = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier2, 16f / 9f, true);
            Assert.AreEqual(9.083f, open.OrthoSize, 0.002f);
        }

        [Test]
        public void CameraFraming_Tier2_OwnedRooms_Sabittir_Ve_M13OncesiDoluluguKorur()
        {
            VenueInstanceState venue = Tier2InitialVenue();
            float aspect = 16f / 9f;
            Assert.AreEqual(7.03125f, 18.5f / (2f * aspect * PreM13Tier2WidthFillClosed), 0.001f);

            // T2 başlangıç odaları: MainHall 10x10 (0,0) + Bar 6x5 (0,10) → 12,5 x 7,15 wu.
            // T2'de görünür backdrop dekorlu (bar rafı) sahipsiz kabuk yoktur; çizilen = çerçevelenen.
            for (int panel = 0; panel < 2; panel++)
            {
                bool panelOpen = panel == 1;
                VenueCameraFraming frame = OwnedFrame(VenueTier.Tier2, venue.Rooms, panelOpen);
                Assert.AreEqual(panelOpen ? 5.1606f : 4.7508f, frame.OrthoSize, 0.002f,
                    "T2 sahip olunan oda ortho sabit (panelOpen=" + panelOpen + ")");
                AssertBoundsInsideFrame(frame, -7.5f, 5.0f, -5.0f, 2.15f, panelOpen, "T2 baslangic");
                float widthFill = 12.5f / frame.ViewWidth;
                float heightFill = 7.15f / frame.ViewHeight;
                float preWidth = panelOpen ? PreM13Tier2WidthFillOpen : PreM13Tier2WidthFillClosed;
                float preHeight = panelOpen ? PreM13Tier2HeightFillOpen : PreM13Tier2HeightFillClosed;
                Assert.That(widthFill, Is.InRange(preWidth * 0.95f, preWidth * 1.05f),
                    "T2 genişlik doluluğu M13 öncesiyle ±%5 (panelOpen=" + panelOpen + ")");
                Assert.That(heightFill, Is.InRange(preHeight * 0.95f, preHeight * 1.05f),
                    "T2 yükseklik doluluğu M13 öncesiyle ±%5 (panelOpen=" + panelOpen + ")");
                // T1 GridKit tek oda doluluğuyla aynı hedef: %74,0 (kapalı) / %68,1 (açık).
                Assert.AreEqual(panelOpen ? VenueLayoutDefaults.PanelVisibleWidthFill : VenueLayoutDefaults.WidthFill,
                    widthFill, 0.002f, "T1 ile tutarlı genişlik doluluğu");
            }

            VenueCameraFraming newClosed = OwnedFrame(VenueTier.Tier2, venue.Rooms, false);
            float pxNew = 1920f * 10f / newClosed.ViewWidth;
            float pxFull = 1920f * 10f / VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier2, aspect, false).ViewWidth;
            Assert.Greater(pxNew, pxFull * 1.5f, "T2 ana salonu eski tüm-slot çerçevesinden belirgin büyük");
            Assert.AreEqual(1137f, pxNew, 3f);
            // Eski kayıt (MainHall 10x8) aynı çerçeveyi verir (Bar sol/alt sınırı belirler).
            VenueCameraFraming saved = OwnedFrame(VenueTier.Tier2, Tier2InitialVenue(10, 8).Rooms, false);
            Assert.AreEqual(newClosed.OrthoSize, saved.OrthoSize, 0.0001f);
            Assert.AreEqual(newClosed.CenterX, saved.CenterX, 0.0001f);
            Assert.AreEqual(newClosed.CenterY, saved.CenterY, 0.0001f);
        }

        [Test]
        public void CameraFraming_Tier2_PanelOpenOwnedRoomsStayInSafeBand()
        {
            VenueInstanceState venue = Tier2InitialVenue();
            VenueCameraFraming frame = OwnedFrame(VenueTier.Tier2, venue.Rooms, true);
            // Sahip olunan sınır kutusu: MinX -7,5, MaxX 5,0, MinY -5,0, MaxY 2,15.
            AssertBoundsInsideFrame(frame, -7.5f, 5.0f, -5.0f, 2.15f, true, "T2 panel acik");
            Assert.AreEqual(5.1606f, frame.OrthoSize, 0.002f);
            Assert.Greater(frame.PanelShiftX, 2f);
        }

        [Test]
        public void CameraFraming_Tier2_FallbackAndFullyOwned()
        {
            float aspect = 16f / 9f;
            VenueCameraFraming expected = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier2, aspect, false);
            // Sahip olunan oda yoksa (null, boş liste, yalnız null ya da bilinmeyen oda) tüm-slot çerçevesine düşer.
            var fallbacks = new List<RoomInstanceState>[]
            {
                null,
                new List<RoomInstanceState>(),
                new List<RoomInstanceState> { null, null },
                new List<RoomInstanceState>
                {
                    new RoomInstanceState { Kind = RoomKind.None, RoomDefinitionId = "bilinmeyen_oda", GridWidth = 4, GridHeight = 4 }
                }
            };
            for (int i = 0; i < fallbacks.Length; i++)
            {
                VenueCameraFraming empty = VenueLayoutDefaults.ComputeOwnedCameraFraming(VenueTier.Tier2, fallbacks[i],
                    aspect, false, VenueLayoutDefaults.Tier3DefaultDecor(), BackdropDecorSpecs());
                Assert.AreEqual(expected.OrthoSize, empty.OrthoSize, 0.0001f, "fallback ortho #" + i);
                Assert.AreEqual(expected.CenterX, empty.CenterX, 0.0001f, "fallback CenterX #" + i);
                Assert.AreEqual(expected.CenterY, empty.CenterY, 0.0001f, "fallback CenterY #" + i);
                Assert.AreEqual(expected.ViewWidth, empty.ViewWidth, 0.0001f, "fallback ViewWidth #" + i);
                Assert.AreEqual(expected.ViewHeight, empty.ViewHeight, 0.0001f, "fallback ViewHeight #" + i);
            }
            // Tüm slotlar sahip olununca fit (8,361) ≥ 5,2 olduğu için sonuç tüm-slot çerçevesiyle aynıdır.
            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueTier.Tier2);
            var allOwned = new List<RoomInstanceState>();
            for (int i = 0; i < layout.Rooms.Length; i++)
            {
                RoomLayout slot = layout.Rooms[i];
                allOwned.Add(new RoomInstanceState
                {
                    Kind = slot.Kind, RoomDefinitionId = slot.RoomDefinitionId,
                    GridWidth = slot.Width, GridHeight = slot.Height
                });
            }
            VenueCameraFraming all = OwnedFrame(VenueTier.Tier2, allOwned, true);
            VenueCameraFraming expectedOpen = VenueLayoutDefaults.ComputeCameraFraming(VenueTier.Tier2, aspect, true);
            Assert.AreEqual(expectedOpen.OrthoSize, all.OrthoSize, 0.0001f);
            Assert.AreEqual(expectedOpen.CenterX, all.CenterX, 0.0001f);
            Assert.AreEqual(expectedOpen.CenterY, all.CenterY, 0.0001f);
        }

        [Test]
        public void ShellDecorRule_EskiYol_CizilecekKabuklar_Fix26VeBackdropKorunur()
        {
            // R1-01: sahipsiz kabuk oda yalnız görünür dekoru varsa çizilir/çerçevelenir.
            // T1: hiçbir kabukta dekor yok (eski yol çizimi = sahip olunan odalar).
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier1, RoomKind.Bar));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier1, RoomKind.ToiletCloakroom));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier1, RoomKind.FrontParavan));
            // T2: yalnız bar rafı backdrop'u (Bar) görünür; diğer kabuklar dekor içermez.
            Assert.IsTrue(ShellHasDecor(VenueTier.Tier2, RoomKind.Bar), "T2 Bar rafı backdrop");
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier2, RoomKind.SlotSalon));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier2, RoomKind.FrontParavan));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier2, RoomKind.ToiletCloakroom));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier2, RoomKind.HiddenEntrance));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier2, RoomKind.CashOffice));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier2, RoomKind.VipRoom));
            // T3: FIX-26 dekor önizlemeleri (Bar, Stage, VipRoom) + backdrop (Bar rafı, Stage podyumu)
            // görünür kalır; bu üç kabuk dışındaki kabuklar çizilmez.
            Assert.IsTrue(ShellHasDecor(VenueTier.Tier3, RoomKind.Bar), "FIX-26 bar + raf");
            Assert.IsTrue(ShellHasDecor(VenueTier.Tier3, RoomKind.Stage), "FIX-26 sahne + podyum");
            Assert.IsTrue(ShellHasDecor(VenueTier.Tier3, RoomKind.VipRoom), "FIX-26 VIP masa + avize");
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier3, RoomKind.SlotSalon));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier3, RoomKind.ToiletCloakroom));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier3, RoomKind.CashOffice));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier3, RoomKind.HiddenEntrance));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier3, RoomKind.FrontParavan));
            // Spec listeleri parametre olarak beslenir; tek başına Tier3 önizleme listesi de Bar/Stage/VIP'i açar.
            RoomLayout barSlot;
            Assert.IsTrue(VenueLayoutDefaults.TryGetRoomLayout(VenueTier.Tier3, RoomKind.Bar, out barSlot));
            Assert.IsTrue(VenueLayoutDefaults.ShellSlotHasVisibleDecor(VenueTier.Tier3, RoomKind.Bar,
                barSlot.Width, barSlot.Height, VenueLayoutDefaults.Tier3DefaultDecor(), null));
            Assert.IsFalse(VenueLayoutDefaults.ShellSlotHasVisibleDecor(VenueTier.Tier3, RoomKind.SlotSalon,
                barSlot.Width, barSlot.Height, VenueLayoutDefaults.Tier3DefaultDecor(), null));
        }

        [Test]
        public void DrawnRooms_Tier3Start_TuvaletVeKasaCizilir_SlotSalonCizilmez()
        {
            // HE-76: T3 başlangıç tabanı MainHall + dekorlu Bar/Stage/VipRoom. Tuvalet (6,10 4x4)
            // ve Kasa (6,14 5x5) bu tabanın dünya çerçevesine (duvar yüksekliği dahil) sığar;
            // Slot salonu sığmaz, geri gelmemeli. Gizli giriş/Paravan da çerçeve dışında kalır.
            VenueInstanceState venue = OwnedVenue(VenueTier.Tier3, RoomKind.MainHall);
            List<RoomKind> drawn = DrawnRoomKinds(VenueTier.Tier3, venue.Rooms);
            Assert.IsTrue(drawn.Contains(RoomKind.MainHall));
            Assert.IsTrue(drawn.Contains(RoomKind.Bar));
            Assert.IsTrue(drawn.Contains(RoomKind.Stage));
            Assert.IsTrue(drawn.Contains(RoomKind.VipRoom));
            Assert.IsTrue(drawn.Contains(RoomKind.ToiletCloakroom), "HE-76: Tuvalet zemini çizilir");
            Assert.IsTrue(drawn.Contains(RoomKind.CashOffice), "HE-76: Kasa zemini çizilir");
            Assert.IsFalse(drawn.Contains(RoomKind.SlotSalon), "HE-76: Slot salonu çerçeveyi büyütür, çizilmez");
            Assert.IsFalse(drawn.Contains(RoomKind.HiddenEntrance));
            Assert.IsFalse(drawn.Contains(RoomKind.FrontParavan));
            Assert.AreEqual(6, drawn.Count);
            // Dekor kuralı (ShellSlotHasVisibleDecor) değişmez; Tuvalet/Kasa dekoru yok, çizimleri dolgu kuralından.
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier3, RoomKind.ToiletCloakroom));
            Assert.IsFalse(ShellHasDecor(VenueTier.Tier3, RoomKind.CashOffice));
            // Kamera ölçeği/merkezi dolgu kabukları eklenmeden önceki taban çerçevesiyle aynı.
            for (int panel = 0; panel < 2; panel++)
            {
                bool panelOpen = panel == 1;
                VenueCameraFraming actual = OwnedFrame(VenueTier.Tier3, venue.Rooms, panelOpen);
                VenueCameraFraming before = ReferenceFrame(VenueTier.Tier3, panelOpen,
                    RoomKind.MainHall, RoomKind.Bar, RoomKind.Stage, RoomKind.VipRoom);
                AssertSameFraming(before, actual, "T3 başlangıç panelOpen=" + panelOpen);
                Assert.AreEqual(panelOpen ? 6.3991f : 6.1875f, actual.OrthoSize, 0.002f);
            }
        }

        [Test]
        public void DrawnRooms_Tier2Start_CizilenKumeVeKameraDegismez()
        {
            // HE-76: T2 başlangıçta MainHall + Bar dışında kabuk taban çerçevesine sığmaz;
            // çizilen küme ve kamera ölçek/merkezi öncekiyle birebir aynı kalır.
            VenueInstanceState venue = Tier2InitialVenue();
            List<RoomKind> drawn = DrawnRoomKinds(VenueTier.Tier2, venue.Rooms);
            Assert.AreEqual(2, drawn.Count, "T2 başlangıçta ek oda gelmemeli");
            Assert.IsTrue(drawn.Contains(RoomKind.MainHall));
            Assert.IsTrue(drawn.Contains(RoomKind.Bar));
            for (int panel = 0; panel < 2; panel++)
            {
                bool panelOpen = panel == 1;
                VenueCameraFraming actual = OwnedFrame(VenueTier.Tier2, venue.Rooms, panelOpen);
                VenueCameraFraming before = ReferenceFrame(VenueTier.Tier2, panelOpen,
                    RoomKind.MainHall, RoomKind.Bar);
                AssertSameFraming(before, actual, "T2 başlangıç panelOpen=" + panelOpen);
                Assert.AreEqual(panelOpen ? 5.1606f : 4.7508f, actual.OrthoSize, 0.002f);
            }
        }

        [Test]
        public void DrawnRooms_Tier1EskiYol_KabuklarGeriGelmez()
        {
            // HE-76: T1 eski yolunda (GridKit kapalı) hiçbir sahipsiz kabuk taban çerçevesine sığmaz;
            // çizilen küme sahip olunan odalarla birebir aynı kalır (görünüm değişmez).
            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            VenueInstanceState mainOnly = OwnedVenue(VenueTier.Tier1, RoomKind.MainHall);
            List<RoomKind> drawn = DrawnRoomKinds(VenueTier.Tier1, mainOnly.Rooms);
            Assert.AreEqual(1, drawn.Count);
            Assert.IsTrue(drawn.Contains(RoomKind.MainHall));
            for (int mask = 1; mask < (1 << layout.Rooms.Length); mask++)
            {
                var kinds = new List<RoomKind>();
                for (int i = 0; i < layout.Rooms.Length; i++)
                {
                    if ((mask & (1 << i)) != 0) kinds.Add(layout.Rooms[i].Kind);
                }
                VenueInstanceState venue = OwnedVenue(VenueTier.Tier1, kinds.ToArray());
                List<RoomKind> subsetDrawn = DrawnRoomKinds(VenueTier.Tier1, venue.Rooms);
                Assert.AreEqual(kinds.Count, subsetDrawn.Count, "T1 eski yol ek oda çizmemeli: " + mask);
                for (int k = 0; k < kinds.Count; k++)
                    Assert.IsTrue(subsetDrawn.Contains(kinds[k]), "T1 sahip olunan çizilmeli: " + kinds[k]);
            }
        }

        [Test]
        public void DrawnRooms_EkOdaSatinAlinmis_T3VeT2Ornekleri()
        {
            // T3 MainHall + SlotSalon: taban Slot salonunu içerir; Tuvalet ve Kasa hâlâ tabana sığar.
            VenueInstanceState t3 = OwnedVenue(VenueTier.Tier3, RoomKind.MainHall, RoomKind.SlotSalon);
            List<RoomKind> t3Drawn = DrawnRoomKinds(VenueTier.Tier3, t3.Rooms);
            Assert.IsTrue(t3Drawn.Contains(RoomKind.SlotSalon));
            Assert.IsTrue(t3Drawn.Contains(RoomKind.ToiletCloakroom));
            Assert.IsTrue(t3Drawn.Contains(RoomKind.CashOffice));
            Assert.IsFalse(t3Drawn.Contains(RoomKind.HiddenEntrance));
            Assert.IsFalse(t3Drawn.Contains(RoomKind.FrontParavan));
            for (int panel = 0; panel < 2; panel++)
            {
                bool panelOpen = panel == 1;
                AssertSameFraming(ReferenceFrame(VenueTier.Tier3, panelOpen,
                    RoomKind.MainHall, RoomKind.SlotSalon, RoomKind.Bar, RoomKind.Stage, RoomKind.VipRoom),
                    OwnedFrame(VenueTier.Tier3, t3.Rooms, panelOpen), "T3 ek oda panelOpen=" + panelOpen);
            }

            // T2 MainHall + SlotSalon (dekorlu Bar kabuğu backdrop'la tabanda): Gizli giriş tabana sığar.
            VenueInstanceState t2 = OwnedVenue(VenueTier.Tier2, RoomKind.MainHall, RoomKind.SlotSalon);
            List<RoomKind> t2Drawn = DrawnRoomKinds(VenueTier.Tier2, t2.Rooms);
            Assert.IsTrue(t2Drawn.Contains(RoomKind.MainHall));
            Assert.IsTrue(t2Drawn.Contains(RoomKind.SlotSalon));
            Assert.IsTrue(t2Drawn.Contains(RoomKind.Bar), "T2 Bar backdrop'lı kabuk");
            Assert.IsTrue(t2Drawn.Contains(RoomKind.HiddenEntrance), "T2 Gizli giriş tabana sığar");
            Assert.IsFalse(t2Drawn.Contains(RoomKind.ToiletCloakroom));
            Assert.IsFalse(t2Drawn.Contains(RoomKind.CashOffice));
            Assert.IsFalse(t2Drawn.Contains(RoomKind.FrontParavan));
            Assert.IsFalse(t2Drawn.Contains(RoomKind.VipRoom));
            for (int panel = 0; panel < 2; panel++)
            {
                bool panelOpen = panel == 1;
                AssertSameFraming(ReferenceFrame(VenueTier.Tier2, panelOpen,
                    RoomKind.MainHall, RoomKind.SlotSalon, RoomKind.Bar),
                    OwnedFrame(VenueTier.Tier2, t2.Rooms, panelOpen), "T2 ek oda panelOpen=" + panelOpen);
            }
        }

        [Test]
        public void CameraFraming_Tier3_TekMainHall_EskiYol_Fix26OnizlemeleriDahil_KirpmaYok()
        {
            VenueInstanceState venue = OwnedVenue(VenueTier.Tier3, RoomKind.MainHall);
            // Çizilen/çerçevelenen: MainHall (0,0,10x10) + FIX-26 kabukları Bar (0,16,6x5),
            // Stage (10,8,8x6), VipRoom (0,10,6x6) → 15,5 x 9,9 wu, sınır x -10,5..5,0 / y -7,75..2,15.
            for (int panel = 0; panel < 2; panel++)
            {
                bool panelOpen = panel == 1;
                VenueCameraFraming frame = OwnedFrame(VenueTier.Tier3, venue.Rooms, panelOpen);
                Assert.AreEqual(panelOpen ? 6.3991f : 6.1875f, frame.OrthoSize, 0.002f,
                    "T3 başlangıç (MainHall + FIX-26 kabukları) ortho (panelOpen=" + panelOpen + ")");
                AssertBoundsInsideFrame(frame, -10.5f, 5.0f, -7.75f, 2.15f, panelOpen, "T3 baslangic");
            }
            // Yalnız MainHall çerçevesi (dekor kuralı olmasaydı) Bar/Stage/VipRoom önizlemelerini kırpardı.
            float aspect = 16f / 9f;
            VenueCameraFraming ownedOnly = VenueLayoutDefaults.ComputeOwnedCameraFraming(VenueTier.Tier3, venue.Rooms,
                aspect, false, null, null);
            Assert.AreEqual(4.3125f, ownedOnly.OrthoSize, 0.002f);
            Assert.Greater(ownedOnly.CenterX - ownedOnly.ViewWidth * 0.5f, -10.5f, "Bar sol sınırı dışarıda kalırdı");
            Assert.Greater(ownedOnly.CenterY - ownedOnly.OrthoSize, -7.75f, "VipRoom alt sınırı dışarıda kalırdı");
            // FIX-26 kuralı: Tier3'te dekor önizlemesi sahipsiz kabukta da görünür.
            Assert.IsTrue(Tier3DecorPreviewRules.ShouldShowDefaultDecor(false, 0));
            Assert.GreaterOrEqual(VenueLayoutDefaults.Tier3DefaultDecorFor(RoomKind.Bar).Count, 3);
            Assert.GreaterOrEqual(VenueLayoutDefaults.Tier3DefaultDecorFor(RoomKind.Stage).Count, 1);
            Assert.GreaterOrEqual(VenueLayoutDefaults.Tier3DefaultDecorFor(RoomKind.VipRoom).Count, 2);
        }

        [Test]
        public void CameraFraming_Tier1_EskiYol_KabuklarCizilmez_KirpmaYok()
        {
            // GridKit pasif / T1 eski yolu: dekoru olmayan kabuklar (Bar, Toilet, Paravan) çizilmez;
            // çerçeve yalnız sahip olunan odaları kapsar, sağdan kırpma yok.
            VenueInstanceState mainOnly = OwnedVenue(VenueTier.Tier1, RoomKind.MainHall);
            for (int panel = 0; panel < 2; panel++)
            {
                bool panelOpen = panel == 1;
                VenueCameraFraming frame = OwnedFrame(VenueTier.Tier1, mainOnly.Rooms, panelOpen);
                Assert.AreEqual(panelOpen ? 4.2245f : 4.3125f, frame.OrthoSize, 0.002f,
                    "T1 eski yol MainHall-only ortho (panelOpen=" + panelOpen + ")");
                AssertBoundsInsideFrame(frame, -5.0f, 5.0f, -4.75f, 2.15f, panelOpen, "T1 MainHall-only");
            }
            // MainHall + Bar sahipliği (GridKit T1'de yalnız MainHall'da açık; bu eski yola düşer).
            VenueInstanceState withBar = OwnedVenue(VenueTier.Tier1, RoomKind.MainHall, RoomKind.Bar);
            for (int panel = 0; panel < 2; panel++)
            {
                bool panelOpen = panel == 1;
                VenueCameraFraming frame = OwnedFrame(VenueTier.Tier1, withBar.Rooms, panelOpen);
                Assert.AreEqual(panelOpen ? 5.3670f : 4.9409f, frame.OrthoSize, 0.002f,
                    "T1 eski yol MainHall+Bar ortho (panelOpen=" + panelOpen + ")");
                AssertBoundsInsideFrame(frame, -5.0f, 8.0f, -5.0f, 2.15f, panelOpen, "T1 MainHall+Bar");
                // Bar'ın sağ kenarı (x=8,0) panel açıkken güvenli bandın içinde / sağda kırpılmaz.
                Assert.LessOrEqual(8.0f, frame.CenterX + frame.ViewWidth * 0.5f - 0.001f, "Bar sag kenar kadrajda");
            }
            // Kabuk Bar sahipsizken T1'de çizilmez (dekor yok) → çerçeve de onu kapsamaz.
            VenueCameraFraming shellOnly = OwnedFrame(VenueTier.Tier1, mainOnly.Rooms, false);
            Assert.Less(shellOnly.CenterX + shellOnly.ViewWidth * 0.5f, 8.0f, "Sahipsiz T1 Bar kadraj dışı/çizilmez");
        }

        [Test]
        public void CameraFraming_Tier2_BarKabukBackdropCerceveyeDahil()
        {
            // T2'de Bar sahipsizken backdrop rafı görünür → Bar kabuğu çizilir ve çerçeveye girer.
            VenueInstanceState venue = OwnedVenue(VenueTier.Tier2, RoomKind.MainHall, RoomKind.SlotSalon);
            // Çizilen: MainHall (0,0,10x10) + SlotSalon (10,0,8x8) + Bar kabuğu (0,10,6x5)
            // → sınır x -7,5..9,0 / y -6,25..2,15, 16,5 x 8,4 wu.
            for (int panel = 0; panel < 2; panel++)
            {
                bool panelOpen = panel == 1;
                VenueCameraFraming frame = OwnedFrame(VenueTier.Tier2, venue.Rooms, panelOpen);
                Assert.AreEqual(panelOpen ? 6.8119f : 6.2711f, frame.OrthoSize, 0.002f,
                    "T2 Bar kabuk backdrop ortho (panelOpen=" + panelOpen + ")");
                AssertBoundsInsideFrame(frame, -7.5f, 9.0f, -6.25f, 2.15f, panelOpen, "T2 Bar kabuk");
            }
            // Backdrop spec listesi verilmezse (yalnız sahip olunanlar) Bar panel açıkta kırpılırdı.
            VenueCameraFraming noDecor = VenueLayoutDefaults.ComputeOwnedCameraFraming(VenueTier.Tier2, venue.Rooms,
                16f / 9f, true, null, null);
            Assert.Greater(noDecor.CenterX - noDecor.ViewWidth * 0.5f, -7.5f, "Bar sol sınırı kırpılırdı");
        }

        [Test]
        public void OwnedMinOrthoSize_GridKitTekOdaTabiylaAyniTekKaynak()
        {
            Assert.AreEqual(VenueGridKitScene.MinOrthoSize, VenueLayoutDefaults.OwnedMinOrthoSize, 0.0001f);
        }

        [Test]
        public void GridRoomAlignment_MainHallAtOrigin_OtherRoomsOffsetConsistently()
        {
            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            IsoWorldPosition mainOrigin = layout.OriginOffset(RoomKind.MainHall);
            Assert.AreEqual(0f, mainOrigin.X, 0.0001f);
            Assert.AreEqual(0f, mainOrigin.Y, 0.0001f);

            RoomLayout bar;
            Assert.IsTrue(layout.TryGetRoom(RoomKind.Bar, out bar));
            IsoWorldPosition barOrigin = layout.OriginOffset(RoomKind.Bar);

            // Bar içindeki yerel (0,0) hücresi = odanın global hücresi.
            IsoWorldPosition global = IsometricGridMath.RoomCellCenterToWorld(bar.GridX, bar.GridY, 0, 0);
            IsoWorldPosition local = IsometricGridMath.GridCellCenterToWorld(0, 0);
            Assert.AreEqual(barOrigin.X + local.X, global.X, 0.0001f);
            Assert.AreEqual(barOrigin.Y + local.Y, global.Y, 0.0001f);

            // Footprint merkezi + dünya->hücre turu yerel hücreyi verir.
            IsoWorldPosition localCell = IsometricGridMath.RoomCellCenterToWorld(
                bar.GridX, bar.GridY, 1, 1);
            int cx, cy;
            IsometricGridMath.WorldToCell(localCell.X - barOrigin.X, localCell.Y - barOrigin.Y, out cx, out cy);
            Assert.AreEqual(1, cx);
            Assert.AreEqual(1, cy);
            // 2x2 footprint merkezi = oda ofseti + yerel footprint merkezi.
            IsoWorldPosition footprint = IsometricGridMath.RoomFootprintCenterToWorld(
                bar.GridX, bar.GridY, 1, 1, 2, 2);
            IsoWorldPosition localFootprint = IsometricGridMath.FootprintCenterToWorld(1, 1, 2, 2);
            Assert.AreEqual(barOrigin.X + localFootprint.X, footprint.X, 0.0001f);
            Assert.AreEqual(barOrigin.Y + localFootprint.Y, footprint.Y, 0.0001f);

            // Ana salon (0,0) yerleşimi: oda-ofsetli footprint merkezi tek-ızgara
            // formülüyle birebir aynıdır (yerleştirme ızgarası zemine oturur).
            IsoWorldPosition itemWorld = IsometricGridMath.FootprintCenterToWorld(2, 3, 2, 2);
            IsoWorldPosition roomItemWorld = IsometricGridMath.RoomFootprintCenterToWorld(0, 0, 2, 3, 2, 2);
            Assert.AreEqual(itemWorld.X, roomItemWorld.X, 0.0001f);
            Assert.AreEqual(itemWorld.Y, roomItemWorld.Y, 0.0001f);

            // Oda diyagonal sıralama ofseti ana salonda 0, diğer odalarda kayar.
            Assert.AreEqual(0, IsometricGridMath.RoomSortingOffset(0, 0));
            Assert.AreEqual((bar.GridX + bar.GridY) * IsometricGridMath.SortingOrderPerDiagonal,
                IsometricGridMath.RoomSortingOffset(bar.GridX, bar.GridY));
        }

        [Test]
        public void LegacyRoomSizes_UpgradeToCanonical_KeepPlacements_AndRejectOverflow()
        {
            var room = new RoomInstanceState
            {
                RoomDefinitionId = "main_hall",
                Kind = RoomKind.MainHall,
                GridWidth = 6,
                GridHeight = 4,
                Placements = new List<ItemPlacementState>
                {
                    new ItemPlacementState { PlacementId = "p1", GridX = 4, GridY = 2, WidthCells = 2, HeightCells = 2 }
                }
            };
            Assert.IsTrue(VenueLayoutDefaults.TryUpgradeLegacyRoom(room));
            Assert.AreEqual(10, room.GridWidth);
            Assert.AreEqual(10, room.GridHeight);
            Assert.AreEqual(1, room.Placements.Count);
            // İkinci çağrı idempotent.
            Assert.IsFalse(VenueLayoutDefaults.TryUpgradeLegacyRoom(room));

            var overflow = new RoomInstanceState
            {
                Kind = RoomKind.MainHall,
                GridWidth = 6,
                GridHeight = 4,
                Placements = new List<ItemPlacementState>
                {
                    new ItemPlacementState { PlacementId = "p2", GridX = 9, GridY = 7, WidthCells = 2, HeightCells = 2 }
                }
            };
            Assert.IsFalse(VenueLayoutDefaults.TryUpgradeLegacyRoom(overflow));
            Assert.AreEqual(6, overflow.GridWidth);
            Assert.AreEqual(4, overflow.GridHeight);
        }

        [Test]
        public void RoomTileSet_MatchesRomAssetNames()
        {
            Assert.AreEqual("rom_floor_wood_a", RoomTileSet.FloorFileName(RoomKind.MainHall));
            Assert.AreEqual("rom_floor_wood_a", RoomTileSet.FloorFileName(RoomKind.Bar));
            Assert.AreEqual("rom_floor_tile_a", RoomTileSet.FloorFileName(RoomKind.SlotSalon));
            Assert.AreEqual("rom_floor_tile_a", RoomTileSet.FloorFileName(RoomKind.ToiletCloakroom));
            Assert.AreEqual("rom_floor_carpet_a", RoomTileSet.FloorFileName(RoomKind.Stage));
            Assert.AreEqual("rom_floor_carpet_a", RoomTileSet.FloorFileName(RoomKind.VipRoom));
            Assert.AreEqual("rom_floor_concrete_a", RoomTileSet.FloorFileName(RoomKind.CashOffice));
            Assert.AreEqual("rom_floor_concrete_a", RoomTileSet.FloorFileName(RoomKind.HiddenEntrance));
            Assert.AreEqual("rom_floor_concrete_a", RoomTileSet.FloorFileName(RoomKind.FrontParavan));

            Assert.AreEqual("rom_wall_left_t1_damaged_a", RoomTileSet.WallFileName(true, 1, 0));
            Assert.AreEqual("rom_wall_left_t2_painted_a", RoomTileSet.WallFileName(true, 2, 1));
            Assert.AreEqual("rom_wall_right_t3_solid_a", RoomTileSet.WallFileName(false, 3, 2));
            Assert.AreEqual("rom_door_t2_a", RoomTileSet.DoorFileName(2));
            Assert.AreEqual("rom_window_boarded_a", RoomTileSet.WindowBoard);
            Assert.AreEqual("rom_vault_door_a", RoomTileSet.VaultDoor);
            Assert.AreEqual("rom_secret_door_bookshelf_a", RoomTileSet.SecretDoor);
            for (int tier = 1; tier <= 3; tier++)
            {
                for (int state = 0; state <= 2; state++)
                {
                    Assert.IsTrue(RoomTileSet.IsKnownWallFileName(RoomTileSet.WallFileName(true, tier, state)));
                    Assert.IsTrue(RoomTileSet.IsKnownWallFileName(RoomTileSet.WallFileName(false, tier, state)));
                }
            }
            Assert.IsTrue(RoomTileSet.IsKnownFloorFileName(RoomTileSet.FloorWood));
            Assert.IsFalse(RoomTileSet.IsKnownWallFileName("rom_wall_left_t9_solid_a"));
        }

        [Test]
        public void ItemScale_FootprintTargets()
        {
            // HE-23: ScaleForFootprint dünya ölçeğiyle (varsayılan 0,85) çarpılır; bu test taban
            // (Override = 1) boyutları doğrular, ölçekli çarpan VenueWorldScaleTests'te sınanır.
            VenueWorldScale.Override = 1f;
            try
            {
                Assert.AreEqual(ItemPlacementView.ScaleSquareLarge, ItemPlacementView.ScaleForFootprint(2, 2), 0.0001f);
                Assert.AreEqual(ItemPlacementView.ScaleWide, ItemPlacementView.ScaleForFootprint(2, 1), 0.0001f);
                Assert.AreEqual(ItemPlacementView.ScaleWide, ItemPlacementView.ScaleForFootprint(1, 2), 0.0001f);
                Assert.AreEqual(ItemPlacementView.ScaleSmall, ItemPlacementView.ScaleForFootprint(1, 1), 0.0001f);
                // 2x2 masa görünür genişlik hedefi ~1.9-2.1 wu (0.36 x 4 x 1.38 ≈ 1.99 wu).
                Assert.That(4f * 0.36f * ItemPlacementView.ScaleSquareLarge, Is.InRange(1.8f, 2.1f));
            }
            finally
            {
                VenueWorldScale.ResetOverride();
            }
        }

        private static VenueNightSnapshot MultiRoomSnapshot()
        {
            var venue = new VenueInstanceState();
            venue.Tier = VenueTier.Tier1;
            venue.Rooms = new List<RoomInstanceState>
            {
                new RoomInstanceState
                {
                    RoomInstanceId = "r-main", RoomDefinitionId = "main_hall", Kind = RoomKind.MainHall,
                    GridWidth = 10, GridHeight = 8,
                    Placements = new List<ItemPlacementState>
                    {
                        new ItemPlacementState { PlacementId = "p_main", ItemDefinitionId = "roulette_table", GridX = 2, GridY = 1, WidthCells = 2, HeightCells = 2 }
                    }
                },
                new RoomInstanceState
                {
                    RoomInstanceId = "r-bar", RoomDefinitionId = "bar", Kind = RoomKind.Bar,
                    GridWidth = 6, GridHeight = 5,
                    Placements = new List<ItemPlacementState>
                    {
                        new ItemPlacementState { PlacementId = "p_bar", ItemDefinitionId = "bar_counter", GridX = 0, GridY = 0, WidthCells = 2, HeightCells = 1 }
                    }
                }
            };
            var snap = new VenueNightSnapshot { Venue = venue, Tier = VenueTier.Tier1 };
            snap.WorkingStaff = new List<StaffMemberState>();
            snap.AllPlacements = new List<VenuePlacementSnapshot>
            {
                new VenuePlacementSnapshot
                {
                    Placement = venue.Rooms[0].Placements[0],
                    Item = new ItemDefinitionData { Id = "roulette_table", Category = ItemCategory.Game, GameKind = GameKind.Roulette, Capacity = 6 },
                    GameKind = GameKind.Roulette, IsActiveGame = true
                },
                new VenuePlacementSnapshot
                {
                    Placement = venue.Rooms[1].Placements[0],
                    Item = new ItemDefinitionData { Id = "bar_counter", Category = ItemCategory.Service },
                    GameKind = GameKind.None
                }
            };
            snap.ActiveGamePlacements = new List<VenuePlacementSnapshot> { snap.AllPlacements[0] };
            return snap;
        }

        [Test]
        public void CrowdPlanner_OffsetsSeatsByRoomLayout()
        {
            VenueNightSnapshot snap = MultiRoomSnapshot();
            List<VenueSeatSlot> slots = VenueCrowdPlanner.BuildSlots(snap);
            VenueSeatSlot barSlot = null;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].PlacementId == "p_bar") barSlot = slots[i];
            }
            Assert.IsNotNull(barSlot);
            RoomLayout barLayout;
            VenueLayoutDefaults.TryGetRoomLayout(VenueTier.Tier1, RoomKind.Bar, out barLayout);
            IsoWorldPosition expected = IsometricGridMath.RoomFootprintCenterToWorld(
                barLayout.GridX, barLayout.GridY, 0, 0, 2, 1);
            Assert.AreEqual(barLayout.GridX, barSlot.RoomGridX);
            Assert.AreEqual(barLayout.GridY, barSlot.RoomGridY);
            Assert.AreEqual(expected.X, barSlot.CenterX, 0.0001f);
            Assert.AreEqual(expected.Y, barSlot.CenterY, 0.0001f);
            Assert.Greater(barSlot.FootprintSortingOrder, 0);
        }

        // PT19-04: ambient MainHall güvenlik figürü kaldırıldı.
        [Test]
        public void Ambient_MainHallOnly_PlanPhase_HasNoSecurityOrAnyStaffFigure()
        {
            var snap = MultiRoomSnapshot();
            snap.Venue.Rooms.RemoveAt(1);
            snap.AllPlacements.RemoveAt(1);
            foreach (var tier in AllTiers)
            {
                for (int night = 1; night <= 6; night++)
                {
                    // Plan fazında controller AmbientMinimum/2 kadar figür gösterir; boş rol listesi takılmamalı.
                    int planCount = VenueCrowdPlanner.AmbientMinimum(tier) / 2;
                    Assert.Greater(planCount, 0);
                    List<VenueAmbientAssignment> list = null;
                    Assert.DoesNotThrow(() => list = VenueCrowdPlanner.BuildAmbientAssignments(
                        snap, tier, night, VenueCrowdPlanner.AmbientTargetTotal(tier)));
                    Assert.Greater(list.Count, 0, "rol yokken de misafirle dolmalı");
                    Assert.GreaterOrEqual(list.Count, planCount);
                    foreach (var a in list)
                    {
                        Assert.IsFalse(a.IsStaff, "yalnız MainHall: ambient personel figürü olmamalı: " + a.Key);
                        Assert.IsFalse(a.SpriteKey.StartsWith("chr_staff_security"), a.SpriteKey);
                    }
                }
            }
        }

        [Test]
        public void Ambient_WithBar_StillSpawnsBartender_ButNeverSecurity()
        {
            var snap = MultiRoomSnapshot();
            List<VenueAmbientAssignment> list = VenueCrowdPlanner.BuildAmbientAssignments(snap, snap.Tier, 7, 11);
            bool bartender = false;
            foreach (var a in list)
            {
                if (a.IsStaff && a.RoleKind == StaffRoleKind.Bartender) bartender = true;
                Assert.IsFalse(a.IsStaff && a.RoleKind == StaffRoleKind.Security, "ambient güvenlik olmamalı");
                Assert.IsFalse(a.SpriteKey.StartsWith("chr_staff_security"), a.SpriteKey);
            }
            Assert.IsTrue(bartender, "Bar sahipken bartender ambient'i gelmeli");
            Assert.That(list.Count, Is.InRange(9, 11));
        }

        [Test]
        public void Ambient_CountChangesKeepTheSameRolePoseAndCell()
        {
            var snap = MultiRoomSnapshot();
            var full = VenueCrowdPlanner.BuildAmbientAssignments(snap, snap.Tier, 7, 11);
            // PT19-04: güvenlik ambient'i kalkınca zemin kapasitesi 11 yerine 9 figüre yeter (#171).
            Assert.That(full.Count, Is.InRange(9, 11));
            for (int count = 1; count < full.Count; count++)
            {
                var subset = VenueCrowdPlanner.BuildAmbientAssignments(snap, snap.Tier, 7, count);
                Assert.AreEqual(count, subset.Count);
                for (int i = 0; i < count; i++)
                {
                    Assert.AreEqual(full[i].Key, subset[i].Key);
                    Assert.AreEqual(full[i].IsStaff, subset[i].IsStaff);
                    Assert.AreEqual(full[i].RoleKind, subset[i].RoleKind);
                    Assert.AreEqual(full[i].SpriteKey, subset[i].SpriteKey);
                    Assert.AreEqual(full[i].FaceLeft, subset[i].FaceLeft);
                    Assert.AreEqual(full[i].WorldX, subset[i].WorldX);
                    Assert.AreEqual(full[i].WorldY, subset[i].WorldY);
                }
            }
        }

        [Test]
        public void Ambient_FillsOnlySafeInteriorCells_EvenBeforeGuestsArrive()
        {
            var snap = MultiRoomSnapshot();
            snap.Venue.Rooms[0].BlockedCells.Add(new GridCellState { X = 8, Y = 5 });
            // TECH1-01: iç sınırlar sahip olunan odaların gerçek kökü ve boyutundan türetilir.
            var hall = OwnedRoom(snap.Venue.Rooms[0]);
            var bar = OwnedRoom(snap.Venue.Rooms[1]);
            // Güncel T1 yerleşimi: Bar (10,0) 6x5 -> iç hücreler x=11..14, y=1..3 (y=0 duvar satırı).
            Assert.AreEqual((11, 14, 1, 3), (bar.GridX + 1, bar.GridX + bar.Width - 2, bar.GridY + 1, bar.GridY + bar.Height - 2));
            var openings = VenueCrowdPlanner.BuildOpenings(snap.Venue, snap.Tier);
            var plan = VenueCrowdPlanner.BuildPlan(snap, 6, 7, true);
            var entrance = new IsoWorldPosition(plan.DoorX, plan.DoorY);
            var seats = plan.Customers;
            Assert.AreEqual(6, seats.Count);
            var figures = VenueCrowdPlanner.BuildAmbientAssignments(snap, snap.Tier, 7, 100);
            int interiorCount = (hall.Width - 2) * (hall.Height - 2) + (bar.Width - 2) * (bar.Height - 2);
            Assert.That(figures.Count, Is.InRange(9, interiorCount));
            var taken = new HashSet<(int, int)>();
            var guestBuffer = new HashSet<(int, int)>();
            foreach (var figure in figures)
            {
                IsometricGridMath.WorldToCell(figure.WorldX, figure.WorldY, out int x, out int y);
                Assert.IsTrue(taken.Add((x, y)));
                if (!figure.IsStaff)
                {
                    Assert.IsFalse(guestBuffer.Contains((x, y)), $"C6 misafirler çok yakın ({x}, {y})");
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            guestBuffer.Add((x + dx, y + dy));
                }
                Assert.IsTrue(IsInterior(hall, x, y) || IsInterior(bar, x, y), $"Dış hücre ({x}, {y})");
                Assert.IsFalse(x == 8 && y == 5, "engelli hücre");
                Assert.IsFalse(x >= 2 && x <= 3 && y >= 1 && y <= 2, "rulet masası");
                foreach (var opening in openings)
                    if (opening.Kind == VenueOpeningKind.Door)
                        Assert.IsTrue(System.Math.Abs(x - opening.CellX) > 1 || System.Math.Abs(y - opening.CellY) > 1);
                AssertClear(entrance.X, entrance.Y);
                foreach (var seat in seats) AssertClear(seat.SeatWorldX, seat.SeatWorldY);

                void AssertClear(float worldX, float worldY)
                {
                    IsometricGridMath.WorldToCell(worldX, worldY, out int cx, out int cy);
                    Assert.IsTrue(System.Math.Abs(x - cx) > 1 || System.Math.Abs(y - cy) > 1,
                        $"({x}, {y}) hücresi ({cx}, {cy}) kapı veya koltuk hücresine çok yakın");
                }
            }

            // C6: Bar'da son satır dahil ek bir misafirin sığacağı boş yer kalmaz.
            int safeBarCells = 0;
            for (int x = bar.GridX + 1; x < bar.GridX + bar.Width - 1; x++)
            {
                Assert.IsFalse(taken.Contains((x, bar.GridY)), $"Bar duvar satırında figür ({x}, {bar.GridY})");
                for (int y = bar.GridY + 1; y < bar.GridY + bar.Height - 1; y++)
                {
                    if (IsReserved(x, y)) continue;
                    safeBarCells++;
                    Assert.IsTrue(taken.Contains((x, y)) || guestBuffer.Contains((x, y)),
                        $"Bar içinde bir misafir daha sığar ({x}, {y})");
                }
            }
            Assert.Greater(safeBarCells, 0);
            for (int x = bar.GridX + 1; x < bar.GridX + bar.Width - 1; x++)
                Assert.IsFalse(IsReserved(x, bar.GridY + bar.Height - 2), "Bar son iç satırı güvenli olmalı");

            bool IsReserved(int x, int y)
            {
                foreach (var opening in openings)
                    if (opening.Kind != VenueOpeningKind.Window
                        && System.Math.Abs(x - opening.CellX) <= 1 && System.Math.Abs(y - opening.CellY) <= 1) return true;
                foreach (var seat in seats)
                {
                    IsometricGridMath.WorldToCell(seat.SeatWorldX, seat.SeatWorldY, out int sx, out int sy);
                    if (System.Math.Abs(x - sx) <= 1 && System.Math.Abs(y - sy) <= 1) return true;
                }
                return false;
            }

            bool IsInterior(RoomLayout room, int x, int y) =>
                x > room.GridX && x < room.GridX + room.Width - 1 &&
                y > room.GridY && y < room.GridY + room.Height - 1;

            RoomLayout OwnedRoom(RoomInstanceState state)
            {
                Assert.IsTrue(VenueLayoutDefaults.TryGetRoomLayout(snap.Tier, state.Kind, out var room));
                room.Width = System.Math.Min(state.GridWidth, room.Width);
                room.Height = System.Math.Min(state.GridHeight, room.Height);
                return room;
            }
        }

        [Test]
        public void Ambient_NoInteriorSpace_DoesNotFallBackToTheWall()
        {
            var snap = MultiRoomSnapshot();
            foreach (var room in snap.Venue.Rooms) room.GridHeight = 2;
            Assert.IsEmpty(VenueCrowdPlanner.BuildAmbientAssignments(snap, snap.Tier, 7, 11));
        }

        [Test]
        public void CrowdPlanner_AmbientCrowd_TierTargets_AndDeterminism()
        {
            Assert.GreaterOrEqual(VenueCrowdPlanner.AmbientCountFor(VenueTier.Tier1, 0, 0), 8);
            Assert.LessOrEqual(VenueCrowdPlanner.AmbientCountFor(VenueTier.Tier1, 0, 0), 12);
            Assert.That(VenueCrowdPlanner.AmbientCountFor(VenueTier.Tier2, 0, 0), Is.InRange(16, 22));
            Assert.That(VenueCrowdPlanner.AmbientCountFor(VenueTier.Tier3, 0, 0), Is.InRange(22, 28));
            Assert.GreaterOrEqual(VenueCrowdPlanner.AmbientCountFor(VenueTier.Tier1, 40, 10), 1);

            VenueNightSnapshot snap = MultiRoomSnapshot();
            List<VenueAmbientAssignment> first = VenueCrowdPlanner.BuildAmbientAssignments(snap, VenueTier.Tier1, 7, 8);
            List<VenueAmbientAssignment> second = VenueCrowdPlanner.BuildAmbientAssignments(snap, VenueTier.Tier1, 7, 8);
            Assert.AreEqual(8, first.Count);
            VenueLayout layout = VenueLayoutDefaults.GetLayout(VenueTier.Tier1);
            var seen = new HashSet<string>();
            for (int i = 0; i < first.Count; i++)
            {
                Assert.AreEqual(first[i].Key, second[i].Key);
                Assert.AreEqual(first[i].SpriteKey, second[i].SpriteKey);
                Assert.AreEqual(first[i].WorldX, second[i].WorldX, 0.0001f);
                Assert.AreEqual(first[i].WorldY, second[i].WorldY, 0.0001f);
                Assert.IsTrue(first[i].SpriteKey.StartsWith("chr_customer_") || first[i].SpriteKey.StartsWith("chr_guest_")
                    || first[i].SpriteKey.StartsWith("chr_staff_"),
                    "Ambient sprite anahtarı: " + first[i].SpriteKey);
                Assert.GreaterOrEqual(first[i].WorldX, layout.MinX - 0.2f);
                Assert.LessOrEqual(first[i].WorldX, layout.MaxX + 0.2f);
                Assert.That(first[i].SortingOrder, Is.LessThan(VenueSorting.UiCanvasOrder));
                Assert.IsTrue(seen.Add(first[i].WorldX.ToString("0.000") + "|" + first[i].WorldY.ToString("0.000")));
            }
        }
    }
}
