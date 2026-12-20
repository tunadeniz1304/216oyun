using System;

namespace HouseEdge.Simulation
{
    public struct IsoWorldPosition
    {
        public float X;
        public float Y;

        public IsoWorldPosition(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// Izgara &lt;-&gt; dünya koordinat dönüşümü. Unity Isometric Grid ile bire bir:
    /// cell (1, 0.5), tile 128x64 px, PPU 128 (sprite pipeline: 2:1 dimetrik,
    /// tile_px / cellSize.x = PPU). Hücre merkezi formülü Unity Grid ile aynıdır:
    /// worldX = (x - y) * cellX * 0.5, worldY = -(x + y) * cellY * 0.5.
    /// Eşya sprite'ı footprint merkezine, sortingOrder ise footprint hücresinden
    /// hesaplanır (sprite merkezinden değil).
    /// </summary>
    public static class IsometricGridMath
    {
        public const float CellSizeX = 1.0f;
        public const float CellSizeY = 0.5f;
        public const int TilePixelWidth = 128;
        public const int TilePixelHeight = 64;
        public const int PixelsPerUnit = 128;
        public const int SortingOrderPerDiagonal = 10;

        /// <summary>Hücre köşe/sonuç indeksi (tamsayı hücre) merkezinin dünya konumu.</summary>
        public static IsoWorldPosition GridCellCenterToWorld(int gridX, int gridY)
        {
            return new IsoWorldPosition(
                (gridX - gridY) * CellSizeX * 0.5f,
                -(gridX + gridY) * CellSizeY * 0.5f);
        }

        /// <summary>
        /// Footprint'in dünya merkezi: sol-üst köşe (gridX, gridY) ve boyutlardan
        /// merkez hücre koordinatı türetilir. 2x2 rulet bu merkezde durur.
        /// </summary>
        public static IsoWorldPosition FootprintCenterToWorld(int gridX, int gridY, int widthCells, int heightCells)
        {
            float centerGridX = gridX + (widthCells - 1) * 0.5f;
            float centerGridY = gridY + (heightCells - 1) * 0.5f;
            return new IsoWorldPosition(
                (centerGridX - centerGridY) * CellSizeX * 0.5f,
                -(centerGridX + centerGridY) * CellSizeY * 0.5f);
        }

        /// <summary>
        /// Çok odalı mekân: oda kökünün (oda ızgarasındaki GridX/GridY hücresi)
        /// dünya ofseti. Ana salon (0,0) için (0,0) döner.
        /// </summary>
        public static IsoWorldPosition RoomOriginOffset(int roomGridX, int roomGridY)
        {
            return GridCellCenterToWorld(roomGridX, roomGridY);
        }

        /// <summary>Oda içi yerel hücre merkezinin dünya konumu.</summary>
        public static IsoWorldPosition RoomCellCenterToWorld(int roomGridX, int roomGridY, int localX, int localY)
        {
            return new IsoWorldPosition(
                (roomGridX + localX - (roomGridY + localY)) * CellSizeX * 0.5f,
                -(roomGridX + localX + roomGridY + localY) * CellSizeY * 0.5f);
        }

        /// <summary>Oda içi footprint merkezinin dünya konumu.</summary>
        public static IsoWorldPosition RoomFootprintCenterToWorld(int roomGridX, int roomGridY,
            int gridX, int gridY, int widthCells, int heightCells)
        {
            float centerGridX = gridX + (widthCells - 1) * 0.5f;
            float centerGridY = gridY + (heightCells - 1) * 0.5f;
            return new IsoWorldPosition(
                (roomGridX + centerGridX - roomGridY - centerGridY) * CellSizeX * 0.5f,
                -(roomGridX + centerGridX + roomGridY + centerGridY) * CellSizeY * 0.5f);
        }

        /// <summary>
        /// Çok odalı sıralama ofseti: oda kökünün (GridX+GridY) diyagonal
        /// katkısı. Yerel sıralama değerine eklenir; ana salon için 0'dır.
        /// </summary>
        public static int RoomSortingOffset(int roomGridX, int roomGridY)
        {
            return (roomGridX + roomGridY) * SortingOrderPerDiagonal;
        }

        /// <summary>Dünya konumundan (kesirli) ızgara koordinatları.</summary>
        public static void WorldToGrid(float worldX, float worldY, out float gridX, out float gridY)
        {
            float a = worldX / (CellSizeX * 0.5f);    // x - y
            float b = -worldY / (CellSizeY * 0.5f);   // x + y
            gridX = (a + b) * 0.5f;
            gridY = (b - a) * 0.5f;
        }

        /// <summary>Dünya konumunun düştüğü tamsayı hücre (negatiflerde aşağı yuvarlar).</summary>
        public static void WorldToCell(float worldX, float worldY, out int cellX, out int cellY)
        {
            float gridX, gridY;
            WorldToGrid(worldX, worldY, out gridX, out gridY);
            cellX = (int)Math.Floor(gridX);
            cellY = (int)Math.Floor(gridY);
        }

        /// <summary>
        /// Tek hücre için diyagonal bandı: (x + y) * 10. Öndeki (daha büyük x+y)
        /// arkadakinin üstüne çizilir. Eşyalar footprint aşırı yüklemesini kullanır
        /// (aynı diyagonalde eşitlik kırıcı ekler).
        /// </summary>
        public static int GetSortingOrder(int gridX, int gridY)
        {
            return (gridX + gridY) * SortingOrderPerDiagonal;
        }

        /// <summary>
        /// Footprint (eşya) için sıralama, footprint'in en öndeki köşe hücresinden
        /// (gridX + w - 1, gridY + h - 1) alınır. Sprite merkezi kullanılmaz.
        /// VEN-V-19: köşe hücresinin diyagonal bandına <see cref="DiagonalTieBreak"/>
        /// eklenir; aynı diyagoneldeki farklı hücrelerdeki eşyalar eşit sıra almaz,
        /// ekranda sağdaki önde çizilir.
        /// </summary>
        public static int GetSortingOrder(int gridX, int gridY, int widthCells, int heightCells)
        {
            int farX = gridX + Math.Max(0, widthCells - 1);
            int farY = gridY + Math.Max(0, heightCells - 1);
            return GetSortingOrder(farX, farY) + DiagonalTieBreak(farX, farY);
        }

        /// <summary>
        /// VEN-V-19 eşitlik kırıcı: hücrenin kendi diyagoneli üzerindeki konumu,
        /// ceil((x - y) / 2) = x - floor((x + y) / 2). Aynı diyagonalde x ile birer
        /// artar (sağdaki önde); bir hücre öne (x+1 ya da y+1) geçince sıra 9-11
        /// artar, yani diyagonal derinliği bozulmaz. Oda içi koordinatlarda
        /// (en büyük oda 10x10) değer -4..+5 aralığında kaldığından oda içindeki iki
        /// farklı hücre aynı sırayı alamaz.
        /// </summary>
        public static int DiagonalTieBreak(int gridX, int gridY)
        {
            int along = gridX - gridY;
            return along >= 0 ? (along + 1) / 2 : -(-along / 2);
        }
    }
}
