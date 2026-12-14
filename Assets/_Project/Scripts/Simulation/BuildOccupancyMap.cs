using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Bir odanın doluluk haritası: çöp (blocked) hücreler ve yerleştirilmiş
    /// eşyaların kapladığı hücreler. Görsel Tilemap değildir; doluluk yalnızca
    /// bu veriden türer (2x2 eşya tek tile olamaz, bkz. blender pipeline notu).
    /// </summary>
    public class BuildOccupancyMap
    {
        private readonly bool[,] _blocked;
        private readonly string[,] _placementIds;

        public int Width { get; }
        public int Height { get; }

        public BuildOccupancyMap(RoomInstanceState room)
        {
            Width = room != null ? room.GridWidth : 0;
            Height = room != null ? room.GridHeight : 0;
            _blocked = new bool[Width, Height];
            _placementIds = new string[Width, Height];

            if (room == null)
            {
                return;
            }

            if (room.BlockedCells != null)
            {
                foreach (GridCellState cell in room.BlockedCells)
                {
                    if (cell != null && IsInside(cell.X, cell.Y))
                    {
                        _blocked[cell.X, cell.Y] = true;
                    }
                }
            }

            if (room.Placements != null)
            {
                foreach (ItemPlacementState placement in room.Placements)
                {
                    if (placement == null)
                    {
                        continue;
                    }

                    for (int x = placement.GridX; x < placement.GridX + placement.WidthCells; x++)
                    {
                        for (int y = placement.GridY; y < placement.GridY + placement.HeightCells; y++)
                        {
                            if (IsInside(x, y))
                            {
                                _placementIds[x, y] = placement.PlacementId;
                            }
                        }
                    }
                }
            }
        }

        public bool IsInside(int x, int y)
        {
            return x >= 0 && y >= 0 && x < Width && y < Height;
        }

        public bool IsBlocked(int x, int y)
        {
            return IsInside(x, y) && _blocked[x, y];
        }

        public bool IsOccupied(int x, int y)
        {
            return IsInside(x, y) && _placementIds[x, y] != null;
        }

        public string GetPlacementIdAt(int x, int y)
        {
            return IsInside(x, y) ? _placementIds[x, y] : null;
        }
    }
}
