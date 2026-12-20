using System.Collections.Generic;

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
    /// </para>
    /// </summary>
    public static class VenueGridKitPlanner
    {
        public static List<VenueGridKitPiece> Plan(RoomLayout room, string styleId)
        {
            return Plan(room.GridX, room.GridY, room.Width, room.Height, styleId);
        }

        public static List<VenueGridKitPiece> Plan(int roomX, int roomY, int width, int height, string styleId)
        {
            var pieces = new List<VenueGridKitPiece>();
            if (width <= 0 || height <= 0) return pieces;
            string style = VenueSurfaceStyles.Resolve(styleId);

            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pieces.Add(Make(VenueGridKitPieceKind.Floor, roomX + x, roomY + y, style));

            for (int k = 0; k < height; k++)
                pieces.Add(Make(VenueGridKitPieceKind.WallLeft, roomX, roomY + k, style));
            pieces.Add(Make(VenueGridKitPieceKind.WallLeftEnd, roomX, roomY + height - 1, style));

            for (int k = 0; k < width; k++)
                pieces.Add(Make(VenueGridKitPieceKind.WallRight, roomX + k, roomY, style));
            pieces.Add(Make(VenueGridKitPieceKind.WallRightEnd, roomX + width - 1, roomY, style));

            pieces.Add(Make(VenueGridKitPieceKind.CornerInner, roomX, roomY, style));
            return pieces;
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
