using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>Mekân duvarındaki kapı/pencere/kasa/gizli geçit türü.</summary>
    public enum VenueOpeningKind
    {
        Door = 0,
        Window = 1,
        Vault = 2,
        Secret = 3
    }

    /// <summary>
    /// Tek bir dış duvar parçası (bitişik hücre dizisi). Left = kuzey-batı
    /// (sol) duvar, false = kuzey-doğu (sağ) duvar. GridX/GridY ilk hücrenin
    /// global ızgara koordinatıdır; duvar tabanı bu hücrenin üst köşesinden
    /// Length hücre boyunca uzanır.
    /// </summary>
    public struct VenueWallRun
    {
        public int RoomIndex;
        public RoomKind Room;
        public bool Left;
        public int GridX;
        public int GridY;
        public int Length;
    }

    /// <summary>Duvar üzerine oturan kapı/pencere planı.</summary>
    public struct VenueOpeningPlan
    {
        public int RoomIndex;
        public RoomKind Room;
        public VenueOpeningKind Kind;
        public bool Left;
        public int CellX;
        public int CellY;
        public int DiagonalSum;
    }

    /// <summary>
    /// Her satır ve sütunda yalnız en arkadaki hücre duvar taşır.
    /// Bir girintinin öte yanında zemin varsa araya duvar girmez.
    /// </summary>
    public static class VenueWallPlanner
    {
        public static List<VenueWallRun> BuildWallRuns(IList<RoomLayout> rooms,
            IList<bool> owned = null)
        {
            var runs = new List<VenueWallRun>();
            if (rooms == null) return runs;
            if (owned != null && owned.Count != rooms.Count)
                throw new System.ArgumentException("Her oda için bir sahiplik bilgisi gerekir.", nameof(owned));

            // Satın alınmamış odalar da zemin silüetinin parçası. Satın alma
            // mevcut odaların duvarlarını başka bir hatta taşımamalı.
            var leftByRow = new Dictionary<int, int>();
            var topByColumn = new Dictionary<int, int>();
            foreach (RoomLayout room in rooms)
            {
                if (room.Width <= 0 || room.Height <= 0) continue;
                RecordEdge(leftByRow, room.GridY, room.Height, room.GridX);
                RecordEdge(topByColumn, room.GridX, room.Width, room.GridY);
            }

            for (int i = 0; i < rooms.Count; i++)
            {
                RoomLayout room = rooms[i];
                if (room.Width <= 0 || room.Height <= 0 || (owned != null && !owned[i])) continue;
                AppendRuns(runs, leftByRow, room, i, true);
                AppendRuns(runs, topByColumn, room, i, false);
            }
            return runs;
        }

        private static void RecordEdge(Dictionary<int, int> edge, int start, int length, int position)
        {
            for (int i = start; i < start + length; i++)
            {
                if (!edge.TryGetValue(i, out int current) || position < current)
                    edge[i] = position;
            }
        }

        private static void AppendRuns(List<VenueWallRun> runs, Dictionary<int, int> edge,
            RoomLayout room, int roomIndex, bool left)
        {
            int position = left ? room.GridX : room.GridY;
            int start = left ? room.GridY : room.GridX;
            int end = start + (left ? room.Height : room.Width);
            int cursor = start;
            while (cursor < end)
            {
                if (edge[cursor] != position)
                {
                    cursor++;
                    continue;
                }
                int first = cursor;
                while (cursor < end && edge[cursor] == position) cursor++;
                // Dış silüette kısa bir kenarı atlamak arka planda delik açar.
                runs.Add(new VenueWallRun
                {
                    RoomIndex = roomIndex,
                    Room = room.Kind,
                    Left = left,
                    GridX = left ? position : first,
                    GridY = left ? first : position,
                    Length = cursor - first
                });
            }
        }

        /// <summary>
        /// Çizilen duvar parçaları üzerinde oda başına kapı/pencere/kasa/gizli
        /// geçit konumlarını çözer. Her açıklık tek bir hücrenin kenar
        /// ortasına oturur; ilgili duvar parçası yoksa açıklık üretilmez.
        /// </summary>
        public static List<VenueOpeningPlan> BuildOpenings(IList<RoomLayout> rooms,
            IList<VenueWallRun> runs)
        {
            var openings = new List<VenueOpeningPlan>();
            if (rooms == null || runs == null) return openings;

            for (int i = 0; i < rooms.Count; i++)
            {
                RoomLayout room = rooms[i];
                if (room.Width <= 0 || room.Height <= 0) continue;

                if (room.Kind == RoomKind.MainHall)
                {
                    // Ana kapı sağ (kuzey-doğu) duvarda orta hücre; tahta
                    // perde pencere sol (kuzey-batı) duvarda sondan ikinci hücre.
                    AddOpeningIfExposed(openings, rooms, runs, i, room, VenueOpeningKind.Door,
                        false, room.Width / 2, true);
                    AddOpeningIfExposed(openings, rooms, runs, i, room, VenueOpeningKind.Window,
                        true, room.Height - 2, false);
                }
                else if (room.Kind == RoomKind.CashOffice)
                {
                    AddOpeningIfExposed(openings, rooms, runs, i, room, VenueOpeningKind.Vault,
                        false, 1, true);
                }
                else if (room.Kind == RoomKind.HiddenEntrance)
                {
                    AddOpeningIfExposed(openings, rooms, runs, i, room, VenueOpeningKind.Secret,
                        true, 1, true);
                }
                else
                {
                    AddOpeningIfExposed(openings, rooms, runs, i, room, VenueOpeningKind.Door,
                        true, room.Height / 3, true);
                }
            }
            return openings;
        }

        private static void AddOpeningIfExposed(List<VenueOpeningPlan> openings,
            IList<RoomLayout> rooms, IList<VenueWallRun> runs, int roomIndex, RoomLayout room,
            VenueOpeningKind kind, bool preferLeft, int preferredIndex, bool allowOtherSide)
        {
            bool left = preferLeft;
            int cellIndex;
            if (!TryFindExposedCell(runs, roomIndex, room, left, preferredIndex, out cellIndex))
            {
                if (!allowOtherSide) return;
                left = !preferLeft;
                int otherIndex = left ? room.Height / 3 : room.Width / 3;
                if (!TryFindExposedCell(runs, roomIndex, room, left, otherIndex, out cellIndex)) return;
            }
            int cellX = left ? room.GridX : room.GridX + cellIndex;
            int cellY = left ? room.GridY + cellIndex : room.GridY;
            openings.Add(new VenueOpeningPlan
            {
                RoomIndex = roomIndex,
                Room = room.Kind,
                Kind = kind,
                Left = left,
                CellX = cellX,
                CellY = cellY,
                DiagonalSum = cellX + cellY
            });
        }

        /// <summary>Verilen odanın o kenarındaki çizilen duvar hücrelerinden hedefe en yakınını seçer.</summary>
        public static bool TryFindExposedCell(IList<VenueWallRun> runs, int roomIndex, RoomLayout room,
            bool left, int preferredIndex, out int cellIndex)
        {
            cellIndex = 0;
            if (runs == null) return false;
            bool found = false;
            int bestDistance = int.MaxValue;
            int best = 0;
            int roomStart = left ? room.GridY : room.GridX;
            int roomCount = left ? room.Height : room.Width;
            for (int r = 0; r < runs.Count; r++)
            {
                VenueWallRun run = runs[r];
                if (run.RoomIndex != roomIndex || run.Left != left) continue;
                int runStart = (left ? run.GridY : run.GridX) - roomStart;
                for (int o = 0; o < run.Length; o++)
                {
                    int idx = runStart + o;
                    if (idx < 0 || idx >= roomCount) continue;
                    int distance = idx >= preferredIndex ? idx - preferredIndex : preferredIndex - idx;
                    if (!found || distance < bestDistance)
                    {
                        found = true;
                        bestDistance = distance;
                        best = idx;
                    }
                }
            }
            if (found) cellIndex = best;
            return found;
        }

        /// <summary>Hücrenin (x,y) herhangi bir oda ayak izinde olup olmadığı.</summary>
        public static bool IsOccupied(IList<RoomLayout> rooms, int x, int y)
        {
            if (rooms == null) return false;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomLayout r = rooms[i];
                if (x >= r.GridX && x < r.GridX + r.Width && y >= r.GridY && y < r.GridY + r.Height)
                    return true;
            }
            return false;
        }
    }
}
