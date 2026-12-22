using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Planlanmış tek kit parçası. CellX/CellY global ızgara hücresidir (oda kökü dahil);
    /// WorldX/WorldY parçanın pivotunun dünya konumudur (sprite pivotu buraya konur).
    /// </summary>
    public struct VenueGridKitPiece
    {
        public VenueGridKitPieceKind Kind;
        public int CellX;
        public int CellY;
        public float WorldX;
        public float WorldY;
        public int SortingOrder;
        /// <summary>Çözülmüş (kanonik) stil kimliği.</summary>
        public string StyleId;
        /// <summary>Sprite anahtarı <c>&lt;stil&gt;/&lt;parça&gt;</c>.</summary>
        public string SpriteKey;
    }

    /// <summary>
    /// Saf (Unity'siz) planlayıcı: tek dikdörtgen oda için grid kit parça listesini üretir.
    /// Eski çizim yolundan bağımsızdır. Oda genişliği x (sağ duvar uzunluğu), yüksekliği y
    /// (sol duvar uzunluğu) yönündedir; duvarlar odanın arka kenarlarındadır:
    /// sol duvar x = roomX hattı boyunca (hücreler (roomX, roomY+k)), sağ duvar y = roomY hattı
    /// boyunca (hücreler (roomX+k, roomY)) — <see cref="VenueWallPlanner"/> koşularıyla aynı.
    /// <para>
    /// Çıktı sırası deterministiktir: zeminler y sonra x artan; sol duvar k=0..H-1; sol uç;
    /// sağ duvar k=0..W-1; sağ uç; iç köşe. Parça sayısı = W·H + H + 1 + W + 1 + 1.
    /// Ana salonda kapı hücresi dışarıdan (duvar yönü + hücre) verilir; o hücrede düz duvar
    /// segmenti yerine kapı segmenti planlanır (sol/sağ duvar; pencere ve başka oda yok).
    /// Parametresiz aşırı yükleme bugünkü varsayılan ana salon kapısını (sağ duvar, Width/2)
    /// kullanır; kapı hücresini planlayıcı kendisi aramaz.
    /// </para>
    /// </summary>
    public static class VenueGridKitPlanner
    {
        /// <summary>Varsayılan ana salon kapısı: sağ duvar, Width/2. Ana salon değilse kapı yok.</summary>
        public static List<VenueGridKitPiece> Plan(RoomLayout room, string styleId)
        {
            if (room.Kind != RoomKind.MainHall)
                return Plan(room, styleId, null);
            var door = new VenueOpeningPlan
            {
                RoomIndex = 0,
                Room = room.Kind,
                Kind = VenueOpeningKind.Door,
                Left = false,
                CellX = room.GridX + room.Width / 2,
                CellY = room.GridY
            };
            door.DiagonalSum = door.CellX + door.CellY;
            return Plan(room, styleId, door);
        }

        /// <summary>
        /// Kapı hücresi dışarıdan verilir (ör. <c>VenueCrowdPlanner.BuildOpenings</c> sonucu).
        /// <paramref name="door"/> null ise kapı segmenti planlanmaz; verilen hücre duvar üzerinde
        /// değilse yine düz segmentler kalır.
        /// </summary>
        public static List<VenueGridKitPiece> Plan(RoomLayout room, string styleId, VenueOpeningPlan? door)
        {
            var pieces = new List<VenueGridKitPiece>();
            if (room.Width <= 0 || room.Height <= 0) return pieces;
            string style = VenueSurfaceStyles.Resolve(styleId);
            bool hasDoor = door.HasValue && door.Value.Kind == VenueOpeningKind.Door;
            VenueOpeningPlan opening = door.GetValueOrDefault();

            for (int y = 0; y < room.Height; y++)
                for (int x = 0; x < room.Width; x++)
                    pieces.Add(Make(VenueGridKitPieceKind.Floor, room.GridX + x, room.GridY + y, style));

            for (int k = 0; k < room.Height; k++)
            {
                int cellY = room.GridY + k;
                bool isDoor = hasDoor && opening.Left && opening.CellX == room.GridX && opening.CellY == cellY;
                pieces.Add(Make(isDoor ? VenueGridKitPieceKind.WallLeftDoor : VenueGridKitPieceKind.WallLeft,
                    room.GridX, cellY, style));
            }
            pieces.Add(Make(VenueGridKitPieceKind.WallLeftEnd, room.GridX, room.GridY + room.Height - 1, style));

            for (int k = 0; k < room.Width; k++)
            {
                int cellX = room.GridX + k;
                bool isDoor = hasDoor && !opening.Left && opening.CellX == cellX && opening.CellY == room.GridY;
                pieces.Add(Make(isDoor ? VenueGridKitPieceKind.WallRightDoor : VenueGridKitPieceKind.WallRight,
                    cellX, room.GridY, style));
            }
            pieces.Add(Make(VenueGridKitPieceKind.WallRightEnd, room.GridX + room.Width - 1, room.GridY, style));

            pieces.Add(Make(VenueGridKitPieceKind.CornerInner, room.GridX, room.GridY, style));
            return pieces;
        }

        public static List<VenueGridKitPiece> Plan(int roomX, int roomY, int width, int height, string styleId)
        {
            return Plan(new RoomLayout(RoomKind.MainHall, VenueLayoutDefaults.MainHallId,
                roomX, roomY, width, height), styleId);
        }

        private static VenueGridKitPiece Make(VenueGridKitPieceKind kind, int cellX, int cellY, string style)
        {
            VenueGridKitPieceSpec spec = VenueGridKitMetrics.Get(kind);
            IsoWorldPosition center = IsometricGridMath.GridCellCenterToWorld(cellX, cellY);
            return new VenueGridKitPiece
            {
                Kind = kind,
                CellX = cellX,
                CellY = cellY,
                WorldX = center.X + spec.OffsetX,
                WorldY = center.Y + spec.OffsetY,
                SortingOrder = VenueGridKitSorting.PieceOrder(kind, cellX, cellY),
                StyleId = style,
                SpriteKey = style + "/" + spec.PartName
            };
        }
    }
}
