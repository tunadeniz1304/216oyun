using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Tek odanin izometrik hucre izgarasindaki yerlesimi.</summary>
    public struct RoomLayout
    {
        public RoomKind Kind;
        public string RoomDefinitionId;
        public int GridX;
        public int GridY;
        public int Width;
        public int Height;

        public RoomLayout(RoomKind kind, string roomDefinitionId, int gridX, int gridY, int width, int height)
        {
            Kind = kind;
            RoomDefinitionId = roomDefinitionId;
            GridX = gridX;
            GridY = gridY;
            Width = width;
            Height = height;
        }
    }

    /// <summary>Bir basamagin cok odali mekan yerlesimi ve dunya sinirlari.</summary>
    public class VenueLayout
    {
        public VenueTier Tier;
        public RoomLayout[] Rooms = new RoomLayout[0];
        public int MinU;
        public int MaxU;
        public int MinV;
        public int MaxV;
        public float MinX;
        public float MaxX;
        public float MinY;
        public float MaxY;
        public float WidthWorld;
        public float HeightWorld;

        public bool TryGetRoom(RoomKind kind, out RoomLayout room)
        {
            for (int i = 0; i < Rooms.Length; i++)
            {
                if (Rooms[i].Kind == kind)
                {
                    room = Rooms[i];
                    return true;
                }
            }
            room = default(RoomLayout);
            return false;
        }

        public IsoWorldPosition OriginOffset(RoomKind kind)
        {
            RoomLayout room;
            if (!TryGetRoom(kind, out room)) return new IsoWorldPosition(0f, 0f);
            return IsometricGridMath.GridCellCenterToWorld(room.GridX, room.GridY);
        }
    }

    /// <summary>
    /// FIX-16: Tier3 odasinda henüz oyuncu yerlesimi yokken cizilen varsayilan
    /// dekor onizlemesi (sahne platformu, bar tezgahi + tabure, avize, VIP masa).
    /// Oyun mekanigine yazmaz; yalnizca gorsel onizleme. GridX/GridY oda
    /// icindeki yerel hucre koordinatidir.
    /// </summary>
    public struct Tier3DecorSpec
    {
        public RoomKind Room;
        public string SpriteKey;
        public int GridX;
        public int GridY;
        public int WidthCells;
        public int HeightCells;
        public float Scale;
        public int SortingBias;
        /// <summary>Tavana asılan dekor (avize) için dünya Y yükseltmesi; 0 = zemine oturur.</summary>
        public float YOffset;

        public Tier3DecorSpec(RoomKind room, string spriteKey, int gridX, int gridY,
            int widthCells, int heightCells, float scale, int sortingBias, float yOffset = 0f)
        {
            Room = room;
            SpriteKey = spriteKey;
            GridX = gridX;
            GridY = gridY;
            WidthCells = widthCells;
            HeightCells = heightCells;
            Scale = scale;
            SortingBias = sortingBias;
            YOffset = yOffset;
        }
    }

    /// <summary>
    /// FIX-20 / VP9-32: Tier3 varsayilan dekor onizlemeleri etkilesimli secilebilir
    /// (secim halkasi + ad/ipucu). Onizleme state'e yazilmaz; Move/Delete yalniz
    /// gercekten sahip olunan yerlesim icin aciktir. Saf C# — EditMode testleri.
    /// </summary>
    public static class Tier3DecorPreviewRules
    {
        public const string PreviewHint = "Preview — buy in catalog to place";
        public const string PreviewOnlyMoveDeleteHint = "Preview only — Move/Delete need an owned placement";

        public static string DisplayName(string spriteKey)
        {
            switch (spriteKey)
            {
                case VenueLayoutDefaults.Tier3StageSprite: return "Stage Platform";
                case VenueLayoutDefaults.Tier3BarCounterSprite: return "Bar Counter";
                case VenueLayoutDefaults.Tier3BarStoolSprite: return "Bar Stool";
                case VenueLayoutDefaults.Tier3ChandelierSprite: return "Chandelier";
                case VenueLayoutDefaults.Tier3VipTableSprite: return "VIP Lounge Table";
                default: return "Decor";
            }
        }

        public static string CatalogItemId(string spriteKey)
        {
            switch (spriteKey)
            {
                case VenueLayoutDefaults.Tier3StageSprite: return "stage_platform";
                case VenueLayoutDefaults.Tier3BarCounterSprite: return "bar_counter";
                case VenueLayoutDefaults.Tier3BarStoolSprite: return "bar_stool";
                case VenueLayoutDefaults.Tier3ChandelierSprite: return "chandelier";
                case VenueLayoutDefaults.Tier3VipTableSprite: return "vip_lounge_table";
                default: return "";
            }
        }

        /// <summary>Onizleme seciliyken panel ipucu satiri: "Bar Counter — Preview — buy in catalog to place".</summary>
        public static string HintLine(string spriteKey)
        {
            return DisplayName(spriteKey) + " — " + PreviewHint;
        }

        public static string PreviewId(RoomKind room, int index, string spriteKey)
        {
            return room + ":" + index + ":" + (spriteKey ?? "");
        }

        /// <summary>Move yalniz gercek sahiplikte (Preview salt gorunumdur).</summary>
        public static bool CanMove(bool owned)
        {
            return owned;
        }

        /// <summary>Delete/Sell yalniz gercek sahiplikte (Preview salt gorunumdur).</summary>
        public static bool CanDelete(bool owned)
        {
            return owned;
        }

        /// <summary>
        /// FIX-26: Tier3 varsayilan dekor onizlemesi bos odada gosterilir; oda
        /// henuz satin alinmamis kabuk olsa da (taze Tier3'te yalniz MainHall
        /// aciktir) gosterilir. Gercek yerlesim varsa gizlenir.
        /// </summary>
        public static bool ShouldShowDefaultDecor(bool owned, int placementCount)
        {
            return placementCount <= 0;
        }
    }

    /// <summary>Kamera cerceveleme sonucu (Venue sahnesi, ortho 2D).</summary>
    public struct VenueCameraFraming
    {
        public float CenterX;
        public float CenterY;
        public float OrthoSize;
        public float ViewWidth;
        public float ViewHeight;
        public float PanelShiftX;
    }

    /// <summary>
    /// HE-76: cizilecek tek oda yuvasi. <see cref="Slot"/> yerlesimdeki kanonik yuva;
    /// <see cref="Width"/>/<see cref="Height"/> sahipli odada kayittan gelen etkin (kirpilmis) boyut.
    /// </summary>
    public struct VenueDrawnRoom
    {
        public int SlotIndex;
        public RoomLayout Slot;
        public bool IsOwned;
        public RoomInstanceState OwnedRoom;
        public int Width;
        public int Height;
    }

    /// <summary>
    /// Cok odali mekanin mantiksal yerlesimi, kamera cercevelemesi ve eski
    /// kayit boyut gocu. Saf C# (UnityEngine yok): EditMode testlerinde
    /// dogrudan cagrilir.
    ///
    /// Koordinat kurali: hucre (x, y) merkezi IsometricGridMath ile aynidir;
    /// ana salon (main_hall) her zaman (0,0)'dadir. Boylece ItemsRoot /
    /// PlacementModeController'in tek-izgara dunya koordinati ana salonun
    /// gercek zeminiyle bire bir hizalanir; diger odalar kendi hucre
    /// ofsetleriyle cizilir.
    /// </summary>
    public static class VenueLayoutDefaults
    {
        // Sokak sahnesi / eski referans taban ortho degeri.
        public const float BaseOrthoSize = 6.6f;
        public const float WallHeightWorld = 1.9f;
        // RP-1/FIX-7 hedefi: diorama ekranin ~%72-80 genisligi, %75-80 yuksekligi
        // (kenarlarda slate arka plan payi, ust/alt HUD icin nefes alani).
        public const float WidthFill = 0.74f;
        public const float HeightFill = 0.80f;
        public const float MinOrthoSize = 5.2f;
        // FIX-7 (r8) / WP-7 (V04): sagdaki PLAN paneli (560 px + sag 16 ve panel
        // oncesi 16 px guvenli bosluk) mekan sahnesinde her zaman gorunur; kamera
        // icerigi sol 20 px ile panelin 16 px solundaki guvenli alana (x 20..1328)
        // sigdirir. Odalar/duvarlar panelin altina veya ekran disina tasmaz.
        public const float PanelWidthPx = 560f;
        public const float PanelRightMarginPx = 16f;
        public const float PanelSafeGapPx = 16f;
        public const float PanelLeftEdgePx = 1920f - PanelRightMarginPx - PanelWidthPx; // 1344
        public const float PanelReservedWidth = PanelWidthPx + PanelRightMarginPx; // 576
        public const float PanelSideMargin = 20f;
        public const float PanelVisibleRightPx = PanelLeftEdgePx - PanelSafeGapPx; // 1328
        public const float PanelVisibleWidthPx = PanelVisibleRightPx - PanelSideMargin; // 1308
        public const float PanelVisibleWidthFill = PanelVisibleWidthPx / 1920f;
        // Gorunur alanin (x 20..1328) merkez orani: 674 / 1920.
        public const float PanelVisibleCenterFraction =
            (PanelSideMargin + PanelVisibleWidthPx * 0.5f) / 1920f;
        // Ust HUD kapsulu (alt 102), BUILD MODE kurdelesi ve alt aksiyon cubugu
        // (ust 992) / PLAN paneli (alt 984) arasindaki dikey guvenli bant.
        public const float AvailableTop = 102f;
        public const float AvailableBottom = 984f;
        public const float AvailableHeightFill = (AvailableBottom - AvailableTop) / 1080f;
        // Eski sabit dikey kaydirma (geriye uyum icin korunur; artik kullanilmaz).
        public const float VerticalBias = 0.22f;

        public const string MainHallId = "main_hall";
        public const string FrontParavanId = "front_paravan";
        public const string ToiletCloakroomId = "toilet_cloakroom";
        public const string BarId = "bar";
        public const string SlotSalonId = "slot_salon";
        public const string CashOfficeId = "cash_office";
        public const string HiddenEntranceId = "hidden_entrance";
        public const string VipRoomId = "vip_room";
        public const string StageId = "stage";

        private static readonly VenueLayout Tier1Layout = BuildTier1();
        private static readonly VenueLayout Tier2Layout = BuildTier2();
        private static readonly VenueLayout Tier3Layout = BuildTier3();

        // FIX-16: Tier3 varsayilan dekor onizlemesi (mevcut ItemCatalog
        // sprite'lari: itm_*_a). Oda bosken gosterilir; ilk esya yerlesince
        // VenueRoomRenderer onizlemeyi kaldirir.
        public const string Tier3StageSprite = "itm_stage_platform_luxury_a";
        public const string Tier3BarCounterSprite = "itm_bar_counter_palace_a";
        public const string Tier3BarStoolSprite = "itm_bar_stool_luxury_a";
        public const string Tier3ChandelierSprite = "itm_chandelier_palace_a";
        public const string Tier3VipTableSprite = "itm_vip_lounge_table_luxury_a";

        // FIX-26: itm_* sahneleri 512 tuvallidir; avize/VIP masa/tabure/bar
        // icerigi tuvalin kucuk bir kismini doldurur. Onizlemeler sahnede
        // okunur boyda gorunsun diye olcekler icerik oranina gore buyutuldu
        // (bar ~1.7x2.1 wu, avize ~1.1x1.4 wu, VIP masa ~1.2x1.6 wu).
        private static readonly Tier3DecorSpec[] Tier3Decor =
        {
            new Tier3DecorSpec(RoomKind.Stage, Tier3StageSprite, 3, 2, 2, 2, 1.38f, 0),
            // Bar: P11C sise rafi (arka plan dekoru) (2,0)'da; eski tezgah 2 karo
            // onde (2,2)'de durur, tabureler onun onunde. Boylece raf dolabin
            // arkasinda yarim kalmaz, bar nisi okunur.
            new Tier3DecorSpec(RoomKind.Bar, Tier3BarCounterSprite, 2, 2, 2, 1, 2.00f, 0),
            new Tier3DecorSpec(RoomKind.Bar, Tier3BarStoolSprite, 2, 3, 1, 1, 1.75f, 0),
            new Tier3DecorSpec(RoomKind.Bar, Tier3BarStoolSprite, 3, 3, 1, 1, 1.75f, 0),
            new Tier3DecorSpec(RoomKind.VipRoom, Tier3VipTableSprite, 2, 2, 1, 1, 2.50f, 0),
            // Avize zemine oturmaz: tavan yuksekligine (duvar ustu ~1.95 wu) asilir.
            new Tier3DecorSpec(RoomKind.VipRoom, Tier3ChandelierSprite, 3, 3, 1, 1, 2.30f, 100, 1.12f)
        };

        /// <summary>Tier3 varsayilan dekor onizleme listesi (salt okunur kullanim icin).</summary>
        public static Tier3DecorSpec[] Tier3DefaultDecor()
        {
            return Tier3Decor;
        }

        /// <summary>Belirli bir Tier3 odasi icin dekor onizlemeleri.</summary>
        public static List<Tier3DecorSpec> Tier3DefaultDecorFor(RoomKind kind)
        {
            var result = new List<Tier3DecorSpec>();
            for (int i = 0; i < Tier3Decor.Length; i++)
            {
                if (Tier3Decor[i].Room == kind) result.Add(Tier3Decor[i]);
            }
            return result;
        }

        public static VenueTier NormalizeTier(VenueTier tier)
        {
            if (tier == VenueTier.Tier2) return VenueTier.Tier2;
            if (tier == VenueTier.Tier3) return VenueTier.Tier3;
            return VenueTier.Tier1;
        }

        public static string DefinitionIdFor(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.MainHall: return MainHallId;
                case RoomKind.FrontParavan: return FrontParavanId;
                case RoomKind.ToiletCloakroom: return ToiletCloakroomId;
                case RoomKind.Bar: return BarId;
                case RoomKind.SlotSalon: return SlotSalonId;
                case RoomKind.CashOffice: return CashOfficeId;
                case RoomKind.HiddenEntrance: return HiddenEntranceId;
                case RoomKind.VipRoom: return VipRoomId;
                case RoomKind.Stage: return StageId;
                default: return "";
            }
        }

        public static RoomKind KindFromDefinitionId(string id)
        {
            if (string.IsNullOrEmpty(id)) return RoomKind.None;
            if (id == MainHallId) return RoomKind.MainHall;
            if (id == FrontParavanId) return RoomKind.FrontParavan;
            if (id == ToiletCloakroomId) return RoomKind.ToiletCloakroom;
            if (id == BarId) return RoomKind.Bar;
            if (id == SlotSalonId) return RoomKind.SlotSalon;
            if (id == CashOfficeId) return RoomKind.CashOffice;
            if (id == HiddenEntranceId) return RoomKind.HiddenEntrance;
            if (id == VipRoomId) return RoomKind.VipRoom;
            if (id == StageId) return RoomKind.Stage;
            return RoomKind.None;
        }

        public static RoomKind ResolveRoomKind(RoomInstanceState room)
        {
            if (room == null) return RoomKind.None;
            if (room.Kind != RoomKind.None) return room.Kind;
            return KindFromDefinitionId(room.RoomDefinitionId);
        }

        public static VenueLayout GetLayout(VenueTier tier)
        {
            switch (tier)
            {
                case VenueTier.Tier2: return Tier2Layout;
                case VenueTier.Tier3: return Tier3Layout;
                default: return Tier1Layout;
            }
        }

        public static bool TryGetRoomLayout(VenueTier tier, RoomKind kind, out RoomLayout room)
        {
            return GetLayout(tier).TryGetRoom(kind, out room);
        }

        /// <summary>Yeni oyun / yeni oda icin kanonik hucre boyutu.</summary>
        public static void CanonicalSize(RoomKind kind, out int width, out int height)
        {
            switch (kind)
            {
                case RoomKind.MainHall: width = 10; height = 10; return;
                case RoomKind.FrontParavan: width = 5; height = 4; return;
                case RoomKind.ToiletCloakroom: width = 4; height = 4; return;
                case RoomKind.Bar: width = 6; height = 5; return;
                case RoomKind.SlotSalon: width = 8; height = 8; return;
                case RoomKind.CashOffice: width = 5; height = 5; return;
                case RoomKind.HiddenEntrance: width = 4; height = 4; return;
                case RoomKind.VipRoom: width = 6; height = 6; return;
                case RoomKind.Stage: width = 8; height = 6; return;
                default: width = 1; height = 1; return;
            }
        }

        /// <summary>RP-1 oncesi Room SO / kayit varsayilan boyutlari (goc icin).</summary>
        public static void LegacySize(RoomKind kind, out int width, out int height)
        {
            switch (kind)
            {
                case RoomKind.MainHall: width = 6; height = 4; return;
                case RoomKind.FrontParavan: width = 4; height = 3; return;
                case RoomKind.ToiletCloakroom: width = 3; height = 3; return;
                case RoomKind.Bar: width = 4; height = 4; return;
                case RoomKind.SlotSalon: width = 6; height = 6; return;
                case RoomKind.CashOffice: width = 4; height = 4; return;
                case RoomKind.HiddenEntrance: width = 3; height = 3; return;
                case RoomKind.VipRoom: width = 5; height = 5; return;
                case RoomKind.Stage: width = 6; height = 4; return;
                default: width = 1; height = 1; return;
            }
        }

        /// <summary>
        /// Eski kayittaki kucuk oda boyutunu kanonik boyuta yukseltir; tum
        /// yerlesimler yeni sinirlara sigiyorsa uygular (veri kaybi yok,
        /// sema degismez). Yeni oyunlar zaten kanonik boyutta gelir.
        /// </summary>
        public static bool TryUpgradeLegacyRoom(RoomInstanceState room)
        {
            if (room == null) return false;
            RoomKind kind = ResolveRoomKind(room);
            int canonW, canonH, legacyW, legacyH;
            CanonicalSize(kind, out canonW, out canonH);
            LegacySize(kind, out legacyW, out legacyH);
            bool matchesLegacy = room.GridWidth == legacyW && room.GridHeight == legacyH;
            if (!matchesLegacy || (room.GridWidth == canonW && room.GridHeight == canonH)) return false;
            if (room.GridWidth > canonW || room.GridHeight > canonH) return false;
            if (!PlacementsFit(room.Placements, canonW, canonH)) return false;
            if (!CellsFit(room.BlockedCells, canonW, canonH)) return false;
            room.GridWidth = canonW;
            room.GridHeight = canonH;
            return true;
        }

        public static bool TryUpgradeLegacyRooms(VenueInstanceState venue)
        {
            if (venue == null || venue.Rooms == null) return false;
            bool changed = false;
            for (int i = 0; i < venue.Rooms.Count; i++)
            {
                if (TryUpgradeLegacyRoom(venue.Rooms[i])) changed = true;
            }
            return changed;
        }

        private static bool PlacementsFit(List<ItemPlacementState> placements, int width, int height)
        {
            if (placements == null) return true;
            for (int i = 0; i < placements.Count; i++)
            {
                ItemPlacementState p = placements[i];
                if (p == null) continue;
                int w = Math.Max(1, p.WidthCells);
                int h = Math.Max(1, p.HeightCells);
                if (p.GridX < 0 || p.GridY < 0 || p.GridX + w > width || p.GridY + h > height) return false;
            }
            return true;
        }

        private static bool CellsFit(List<GridCellState> cells, int width, int height)
        {
            if (cells == null) return true;
            for (int i = 0; i < cells.Count; i++)
            {
                GridCellState c = cells[i];
                if (c == null) continue;
                if (c.X < 0 || c.Y < 0 || c.X >= width || c.Y >= height) return false;
            }
            return true;
        }

        /// <summary>Verilen basamakta cizilecek tum oda yuvalari (sahiplik disi kabuklar dahil).</summary>
        public static RoomLayout[] RoomSlots(VenueTier tier)
        {
            return GetLayout(tier).Rooms;
        }

        /// <summary>Çizilen ana kapının hemen içindeki hücre merkezi.</summary>
        public static IsoWorldPosition EntranceWorldPosition(VenueLayout layout)
        {
            var rooms = (layout ?? GetLayout(VenueTier.Tier1)).Rooms;
            var openings = VenueWallPlanner.BuildOpenings(rooms, VenueWallPlanner.BuildWallRuns(rooms));
            return TryGetEntrance(openings, out var door)
                ? IsometricGridMath.GridCellCenterToWorld(door.CellX, door.CellY)
                : default;
        }

        public static bool TryGetEntrance(List<VenueOpeningPlan> openings, out VenueOpeningPlan door)
        {
            foreach (var opening in openings)
            {
                if (opening.Room != RoomKind.MainHall || opening.Kind != VenueOpeningKind.Door) continue;
                door = opening;
                return true;
            }
            door = default;
            return false;
        }

        /// <summary>Basamaga gore kamera ortho boyutu (min 6.6; buyuk mekan sigdirir).</summary>
        public static float CameraOrthoSize(VenueTier tier, float aspect)
        {
            return ComputeCameraFraming(tier, aspect, false).OrthoSize;
        }

        public static VenueCameraFraming ComputeCameraFraming(VenueTier tier, float aspect, bool panelOpen)
        {
            return ComputeCameraFraming(GetLayout(tier), aspect, panelOpen);
        }

        public static VenueCameraFraming ComputeCameraFraming(VenueLayout layout, float aspect, bool panelOpen)
        {
            return ComputeCameraFraming(layout, aspect, panelOpen, MinOrthoSize);
        }

        /// <summary>
        /// M13-C: taban ortho boyutu parametreli çerçeve. Tek oda (GridKit) gösterilirken
        /// 5,2'lik eski taban oda küçük kalmasın diye daha düşük verilir; 3 parametreli
        /// aşırı yükleme (eski yol) davranışı değişmez.
        /// </summary>
        public static VenueCameraFraming ComputeCameraFraming(VenueLayout layout, float aspect, bool panelOpen,
            float minOrthoSize)
        {
            float contentWidth = layout != null ? layout.WidthWorld : 0f;
            float contentHeight = layout != null ? layout.HeightWorld : 0f;
            float centerX = layout != null ? (layout.MinX + layout.MaxX) * 0.5f : 0f;
            float centerY = layout != null ? (layout.MinY + layout.MaxY) * 0.5f : 0f;
            return ComputeCameraFraming(contentWidth, contentHeight, centerX, centerY, aspect, panelOpen, minOrthoSize);
        }

        private static VenueCameraFraming ComputeCameraFraming(float contentWidth, float contentHeight,
            float centerX, float centerY, float aspect, bool panelOpen, float minOrthoSize)
        {
            if (aspect < 0.1f) aspect = 16f / 9f;
            float fillWidth = panelOpen ? PanelVisibleWidthFill : WidthFill;
            float fillHeight = panelOpen ? AvailableHeightFill : HeightFill;
            float ortho = minOrthoSize;
            if (contentHeight > 0f)
            {
                float fitHeight = contentHeight / (2f * fillHeight);
                if (fitHeight > ortho) ortho = fitHeight;
            }
            if (contentWidth > 0f)
            {
                float fitWidth = contentWidth / (2f * aspect * fillWidth);
                if (fitWidth > ortho) ortho = fitWidth;
            }

            var framing = new VenueCameraFraming();
            framing.OrthoSize = ortho;
            framing.ViewHeight = ortho * 2f;
            framing.ViewWidth = framing.ViewHeight * aspect;
            framing.PanelShiftX = panelOpen
                ? (0.5f - PanelVisibleCenterFraction) * framing.ViewWidth
                : 0f;
            // WP-7 (V04): icerik merkezi guvenli yatay bantin (x 20..1328,
            // y 102..984) ortasina oturur; panel acikken hicbir kenar kesilmez.
            framing.CenterX = centerX + framing.PanelShiftX;
            float availableCenter = (AvailableTop + AvailableBottom) * 0.5f;
            float verticalOffsetPx = availableCenter - 540f;
            framing.CenterY = centerY + (verticalOffsetPx / 1080f) * framing.ViewHeight;
            return framing;
        }

        /// <summary>
        /// HE-27: eski yol (GridKit dışı) sahip olunan oda çerçevesi için ortho tabanı.
        /// GridKit tek oda tabanıyla aynı (tek kaynak <see cref="VenueGridKitScene.MinOrthoSize"/>):
        /// sahip olunan mekân T1'deki gibi dolar; eski 5,2 tabanı 10x10 tek odayı ekranın
        /// ~%55 doluluğuna hapsediyordu.
        /// </summary>
        public const float OwnedMinOrthoSize = VenueGridKitScene.MinOrthoSize;

        /// <summary>
        /// HE-27: eski yol çizim kuralı — sahip olunmayan kabuk oda görünür dekor taşıyor mu?
        /// Sahip olunan odalar her zaman çizilir; kabuk oda yalnız görünür içeriği varsa çizilir:
        /// Tier3 FIX-26 varsayılan dekor önizlemeleri (bar/sahne/avize/VIP) ve Tier2+ backdrop
        /// dekoru (bar rafı, sahne podyumu). Görünür dekoru olmayan kabuklar yalnız HE-76
        /// dolgu kuralıyla (çizilecek taban odaların çerçevesine sığıyorsa) çizilebilir;
        /// bkz. <see cref="ResolveDrawnRooms"/>. Çerçeve ve çizim aynı karar kümesini
        /// <see cref="ResolveDrawnRooms"/> üzerinden alır. Saf fonksiyon: UI/planlayıcı
        /// çağırmaz; dekor spec listeleri parametre olarak verilir (null = yok).
        /// </summary>
        public static bool ShellSlotHasVisibleDecor(VenueTier tier, RoomKind room, int slotWidth, int slotHeight,
            Tier3DecorSpec[] tier3Decor, VenueBackdropDecorSpec[] backdropDecor)
        {
            if (NormalizeTier(tier) == VenueTier.Tier3
                && Tier3DecorPreviewRules.ShouldShowDefaultDecor(false, 0)
                && tier3Decor != null)
            {
                for (int i = 0; i < tier3Decor.Length; i++)
                {
                    Tier3DecorSpec spec = tier3Decor[i];
                    if (spec.Room != room) continue;
                    int width = Math.Max(1, spec.WidthCells);
                    int height = Math.Max(1, spec.HeightCells);
                    if (spec.GridX < 0 || spec.GridY < 0
                        || spec.GridX + width > slotWidth || spec.GridY + height > slotHeight) continue;
                    return true;
                }
            }
            if (backdropDecor == null) return false;
            int tierNumber = (int)NormalizeTier(tier);
            for (int i = 0; i < backdropDecor.Length; i++)
            {
                VenueBackdropDecorSpec spec = backdropDecor[i];
                if (spec.Room != room) continue;
                if (tierNumber < (int)spec.MinTier || tierNumber > (int)spec.MaxTier) continue;
                if (spec.WidthCells < 1 || spec.HeightCells < 1) continue;
                if (spec.GridX < 0 || spec.GridY < 0) continue;
                if (spec.GridX + spec.WidthCells > slotWidth || spec.GridY + spec.HeightCells > slotHeight) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// HE-76: eski yolda çizilecek oda kümesinin tek kaynağı; <see cref="ComputeOwnedCameraFraming"/>
        /// (UpdateCamera) ve <c>VenueRoomRenderer.Rebuild</c> aynı kümeyi buradan alır.
        /// Çizilen = sahip olunan odalar + görünür dekorlu kabuklar (<see cref="ShellSlotHasVisibleDecor"/>)
        /// + bu taban odaların dünya çerçevesine (duvar yüksekliği dahil) tümüyle sığan dekorsuz kabuklar.
        /// Taban çerçeve dolgu kabukları EKLENMEDEN hesaplanır; bu yüzden dolan kabuklar kamera
        /// ölçeğini/merkezini değiştirmez. Dönüş buffer'a yazılan oda sayısıdır (taban odalar yerleşim
        /// sırasıyla, ardından dolgu kabukları yerleşim sırasıyla). Tahsis yapmaz.
        /// </summary>
        public static int ResolveDrawnRooms(VenueTier tier, IList<RoomInstanceState> ownedRooms,
            Tier3DecorSpec[] tier3Decor, VenueBackdropDecorSpec[] backdropDecor, VenueDrawnRoom[] buffer)
        {
            VenueTier normalized = NormalizeTier(tier);
            VenueLayout full = GetLayout(normalized);
            if (buffer == null || buffer.Length < full.Rooms.Length)
                throw new ArgumentException("Cizim tamponu tum oda yuvalarini tutmali.", nameof(buffer));

            // 1) Taban (sahip olunan + dekorlu kabuklar): hem cizilecek hem cerceveyi belirler.
            int minU = int.MaxValue, maxU = int.MinValue, minV = int.MaxValue, maxV = int.MinValue;
            int count = 0;
            for (int i = 0; i < full.Rooms.Length; i++)
            {
                RoomLayout slot = full.Rooms[i];
                RoomInstanceState owned = FindOwnedRoom(ownedRooms, slot.Kind);
                bool isOwned = owned != null;
                if (!isOwned && !ShellSlotHasVisibleDecor(normalized, slot.Kind, slot.Width, slot.Height,
                        tier3Decor, backdropDecor)) continue;
                VenueDrawnRoom drawn = MakeDrawnRoom(i, slot, owned);
                AccumulateBounds(slot.GridX, slot.GridY, drawn.Width, drawn.Height,
                    ref minU, ref maxU, ref minV, ref maxV);
                buffer[count++] = drawn;
            }
            if (count == 0) return 0;

            float baseMinX, baseMaxX, baseMinY, baseMaxY;
            WorldBoundsFromUV(minU, maxU, minV, maxV, WallHeightWorld,
                out baseMinX, out baseMaxX, out baseMinY, out baseMaxY);

            // 2) Dekorsuz kabuklar: yalniz taban cercevesine (duvar yuksekligi dahil dunya uzayinda)
            // tümüyle sigiyorsa eklenir. Cerceveye eklenmedikleri icin kamera olcegi degismez.
            const float fitEpsilon = 0.0001f;
            for (int i = 0; i < full.Rooms.Length; i++)
            {
                if (ContainsSlot(buffer, count, i)) continue;
                RoomLayout slot = full.Rooms[i];
                int cMinU = int.MaxValue, cMaxU = int.MinValue, cMinV = int.MaxValue, cMaxV = int.MinValue;
                AccumulateBounds(slot.GridX, slot.GridY, slot.Width, slot.Height,
                    ref cMinU, ref cMaxU, ref cMinV, ref cMaxV);
                float cMinX, cMaxX, cMinY, cMaxY;
                WorldBoundsFromUV(cMinU, cMaxU, cMinV, cMaxV, WallHeightWorld,
                    out cMinX, out cMaxX, out cMinY, out cMaxY);
                if (cMinX < baseMinX - fitEpsilon || cMaxX > baseMaxX + fitEpsilon
                    || cMinY < baseMinY - fitEpsilon || cMaxY > baseMaxY + fitEpsilon) continue;
                buffer[count++] = MakeDrawnRoom(i, slot, null);
            }
            return count;
        }

        private static VenueDrawnRoom MakeDrawnRoom(int slotIndex, RoomLayout slot, RoomInstanceState owned)
        {
            VenueDrawnRoom drawn = new VenueDrawnRoom();
            drawn.SlotIndex = slotIndex;
            drawn.Slot = slot;
            drawn.IsOwned = owned != null;
            drawn.OwnedRoom = owned;
            drawn.Width = owned != null ? Math.Max(1, Math.Min(owned.GridWidth, slot.Width)) : slot.Width;
            drawn.Height = owned != null ? Math.Max(1, Math.Min(owned.GridHeight, slot.Height)) : slot.Height;
            return drawn;
        }

        private static RoomInstanceState FindOwnedRoom(IList<RoomInstanceState> ownedRooms, RoomKind kind)
        {
            if (ownedRooms == null) return null;
            for (int i = 0; i < ownedRooms.Count; i++)
            {
                RoomInstanceState candidate = ownedRooms[i];
                if (candidate != null && ResolveRoomKind(candidate) == kind) return candidate;
            }
            return null;
        }

        private static bool ContainsSlot(VenueDrawnRoom[] buffer, int count, int slotIndex)
        {
            for (int i = 0; i < count; i++)
            {
                if (buffer[i].SlotIndex == slotIndex) return true;
            }
            return false;
        }

        /// <summary>
        /// HE-27 / HE-76 / M13-G sonrası: eski yol (GridKit dışı) kamera çerçevesi, GridKit T1 gibi
        /// yalnız çizilecek odaları çerçeveler: sahip olunan odalar + görünür dekorlu kabuk
        /// odalar (<see cref="ShellSlotHasVisibleDecor"/>). HE-76: çizilecek kümeyi
        /// <see cref="ResolveDrawnRooms"/> verir; taban çerçeveye sığan dekorsuz kabuklar da
        /// çizilir ama çerçeve onlar eklenmeden hesaplandığı için kamera ölçeği/merkezi değişmez.
        /// M13-G 10x10 ana salon + yeni T2 yerleşimi tüm slot sınırını 18,5x10,15 wu'dan
        /// 22,0x9,4 wu'ya genişletti; tüm slotları çerçeveleyen eski yol ortho'yu 7,03'ten
        /// 8,36'ya (panel açık 7,64'ten 9,08'e) çıkarıp T2 odalarını ~%16 küçültüyordu.
        /// T2 başlangıç odaları (MainHall 10x10 + Bar 6x5) 12,5x7,15 wu → 16:9'da ortho 4,75
        /// (panel açık 5,16). T3 başlangıç (MainHall + FIX-26 önizlemeli Bar/Stage/VipRoom
        /// kabukları) 15,5x9,9 wu → ortho 6,19 (panel açık 6,40). Dekorsuz kabuk slotlar
        /// çerçeveyi büyütmez; sahip olunan oda yoksa tüm-slot çerçevesine düşülür; tüm odalar
        /// sahip olununca fit ≥ 5,2 olduğu için sonuç tüm-slot çerçevesiyle aynıdır.
        /// UpdateCamera her karede çağırdığı için ayırma (alloc) yapmaz; tampon çağırandan gelir.
        /// </summary>
        public static VenueCameraFraming ComputeOwnedCameraFraming(VenueTier tier,
            IList<RoomInstanceState> ownedRooms, float aspect, bool panelOpen,
            Tier3DecorSpec[] tier3Decor, VenueBackdropDecorSpec[] backdropDecor)
        {
            return ComputeOwnedCameraFraming(tier, ownedRooms, aspect, panelOpen,
                tier3Decor, backdropDecor, null);
        }

        public static VenueCameraFraming ComputeOwnedCameraFraming(VenueTier tier,
            IList<RoomInstanceState> ownedRooms, float aspect, bool panelOpen,
            Tier3DecorSpec[] tier3Decor, VenueBackdropDecorSpec[] backdropDecor,
            VenueDrawnRoom[] drawBuffer)
        {
            VenueTier normalized = NormalizeTier(tier);
            VenueLayout full = GetLayout(normalized);
            if (ownedRooms == null || ownedRooms.Count == 0) return ComputeCameraFraming(full, aspect, panelOpen);
            VenueDrawnRoom[] buffer = drawBuffer;
            if (buffer == null || buffer.Length < full.Rooms.Length) buffer = new VenueDrawnRoom[full.Rooms.Length];
            int count = ResolveDrawnRooms(normalized, ownedRooms, tier3Decor, backdropDecor, buffer);
            int minU = int.MaxValue, maxU = int.MinValue, minV = int.MaxValue, maxV = int.MinValue;
            bool anyOwned = false;
            for (int i = 0; i < count; i++)
            {
                VenueDrawnRoom drawn = buffer[i];
                if (drawn.IsOwned) anyOwned = true;
                AccumulateBounds(drawn.Slot.GridX, drawn.Slot.GridY, drawn.Width, drawn.Height,
                    ref minU, ref maxU, ref minV, ref maxV);
            }
            // Owner listesi yalniz null/bilinmeyen odalardan olusuyorsa da tüm-slot çerçevesine düşülür.
            if (!anyOwned) return ComputeCameraFraming(full, aspect, panelOpen);
            // ComputeBounds ile ayni donusum; burada yalniz cizilecek odalar biriktirildi.
            float minX, maxX, minY, maxY;
            WorldBoundsFromUV(minU, maxU, minV, maxV, WallHeightWorld,
                out minX, out maxX, out minY, out maxY);
            return ComputeCameraFraming(maxX - minX, maxY - minY, (minX + maxX) * 0.5f, (minY + maxY) * 0.5f,
                aspect, panelOpen, OwnedMinOrthoSize);
        }

        // ---------------------------------------------------------------- kurulum

        // Görsel düzeltme (duvar yerleşimi): odalar ana salona tam kenar
        // paylaşacak biçimde bitişik yerleştirilir (köşe teması / diagonal boşluk
        // yok). T1: Bar ana salonun sağ duvarına, Tuvalet Bar'ın altına ve ana
        // salonun sağ-alt sınırına, Paravan ana salonun ön-sol kenarına bitişir.
        // Böylece zemin tek parça akar, sağ duvar (ana salon + bar) tek düz çizgi
        // olur; ortada kopuk zemin adası / ön panel kalmaz.
        private static VenueLayout BuildTier1()
        {
            return Build(VenueTier.Tier1, new[]
            {
                Room(RoomKind.MainHall, 0, 0),
                Room(RoomKind.Bar, 10, 0),
                Room(RoomKind.ToiletCloakroom, 10, 5),
                Room(RoomKind.FrontParavan, 2, 10)
            });
        }

        // T2: ana salon (10x10) + slot salon (8x8) üst sırada; sağda ön paravan + tuvalet.
        // Ana salon 10 hücre yükseldiğinden (slot 8) alt sıra iki bölgeye ayrılır ve ayak izi
        // deliksiz kalır (her sütunun yüksekliği soldan sağa azalmaz): ana salonun altında
        // (y=10) Bar (6) + Gizli giriş (4) tam 10 hücreyi doldurur, Vip Bar'ın altına iner;
        // slot salonun altında (y=8) Kasa ana salonun sağ kenarına ve slotun altına oturur.
        // Bar ana salon + VIP'e, Gizli giriş Kasa'ya bitişiktir; Bar-Kasa bitişikliği 10x10
        // ana salonla birlikte sağlanamaz (deliksiz ayak izi + oda boyutları), düşürüldü.
        private static VenueLayout BuildTier2()
        {
            return Build(VenueTier.Tier2, new[]
            {
                Room(RoomKind.MainHall, 0, 0),
                Room(RoomKind.SlotSalon, 10, 0),
                Room(RoomKind.FrontParavan, 18, 0),
                Room(RoomKind.ToiletCloakroom, 18, 4),
                Room(RoomKind.Bar, 0, 10),
                Room(RoomKind.HiddenEntrance, 6, 10),
                Room(RoomKind.CashOffice, 10, 8),
                Room(RoomKind.VipRoom, 0, 15)
            });
        }

        // T3: üstte ana salon (10x10) + slot (8x8); sahne slotun altında ana salonun sağ
        // kenarına bitişik (y=8, 8x6 podyum); ana salonun altında VIP + tuvalet
        // (6+4 = 10 hücre), onların altında kasa + gizli giriş, en altta bar + paravan.
        // Ayak izi deliksizdir (sütun yükseklikleri soldan sağa azalmaz). Bar VIP, Kasa ve
        // paravana, sahne ana salona bitişiktir; Sahne-VIP bitişikliği 10x10 ana salonla birlikte
        // sağlanamaz, düşürüldü.
        private static VenueLayout BuildTier3()
        {
            return Build(VenueTier.Tier3, new[]
            {
                Room(RoomKind.MainHall, 0, 0),
                Room(RoomKind.SlotSalon, 10, 0),
                Room(RoomKind.Stage, 10, 8),
                Room(RoomKind.VipRoom, 0, 10),
                Room(RoomKind.ToiletCloakroom, 6, 10),
                Room(RoomKind.CashOffice, 6, 14),
                Room(RoomKind.HiddenEntrance, 11, 14),
                Room(RoomKind.Bar, 0, 16),
                Room(RoomKind.FrontParavan, 0, 21)
            });
        }

        private static RoomLayout Room(RoomKind kind, int gridX, int gridY)
        {
            int width, height;
            CanonicalSize(kind, out width, out height);
            return new RoomLayout(kind, DefinitionIdFor(kind), gridX, gridY, width, height);
        }

        private static VenueLayout Build(VenueTier tier, RoomLayout[] rooms)
        {
            var layout = new VenueLayout();
            layout.Tier = tier;
            layout.Rooms = rooms;
            ComputeBounds(layout);
            return layout;
        }

        /// <summary>
        /// M13-C: verilen oda listesinden (ör. yalnız sahip olunan odalar) sınırları hesaplanmış
        /// layout kurar. Kamera çerçevesi sahip olunan odalara göre alınır; duvar yüksekliği çağıranın
        /// çizdiği duvara göre verilir (GridKit: <c>VenueGridKitMetrics.WallHeightWu</c>).
        /// </summary>
        public static VenueLayout BuildLayout(VenueTier tier, RoomLayout[] rooms, float wallHeightWorld)
        {
            var layout = new VenueLayout();
            layout.Tier = tier;
            layout.Rooms = rooms ?? new RoomLayout[0];
            if (layout.Rooms.Length > 0) ComputeBounds(layout, wallHeightWorld);
            return layout;
        }

        private static void ComputeBounds(VenueLayout layout)
        {
            ComputeBounds(layout, WallHeightWorld);
        }

        private static void AccumulateBounds(int gridX, int gridY, int width, int height,
            ref int minU, ref int maxU, ref int minV, ref int maxV)
        {
            int u1 = gridX - (gridY + height - 1);
            int u2 = gridX + width - 1 - gridY;
            int v1 = gridX + gridY;
            int v2 = gridX + width - 1 + gridY + height - 1;
            if (u1 < minU) minU = u1;
            if (u2 > maxU) maxU = u2;
            if (v1 < minV) minV = v1;
            if (v2 > maxV) maxV = v2;
        }

        /// <summary>Izgara u/v sinirlarini duvar yuksekligi dahil dunya dikdortgenine cevirir.</summary>
        private static void WorldBoundsFromUV(int minU, int maxU, int minV, int maxV, float wallHeightWorld,
            out float minX, out float maxX, out float minY, out float maxY)
        {
            minX = minU * 0.5f - 0.5f;
            maxX = maxU * 0.5f + 0.5f;
            minY = -maxV * 0.25f - 0.25f;
            maxY = -minV * 0.25f + 0.25f + wallHeightWorld;
        }

        private static void ComputeBounds(VenueLayout layout, float wallHeightWorld)
        {
            int minU = int.MaxValue, maxU = int.MinValue, minV = int.MaxValue, maxV = int.MinValue;
            for (int i = 0; i < layout.Rooms.Length; i++)
            {
                RoomLayout room = layout.Rooms[i];
                AccumulateBounds(room.GridX, room.GridY, room.Width, room.Height,
                    ref minU, ref maxU, ref minV, ref maxV);
            }
            layout.MinU = minU;
            layout.MaxU = maxU;
            layout.MinV = minV;
            layout.MaxV = maxV;
            WorldBoundsFromUV(minU, maxU, minV, maxV, wallHeightWorld,
                out layout.MinX, out layout.MaxX, out layout.MinY, out layout.MaxY);
            layout.WidthWorld = layout.MaxX - layout.MinX;
            layout.HeightWorld = layout.MaxY - layout.MinY;
        }
    }
}
