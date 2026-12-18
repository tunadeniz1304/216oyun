using System;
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

    /// <summary>
    /// Aynı düz çizgi üzerinde bitişik oda duvar koşularının birleştirilmiş
    /// geometrik parçası (oda başına ayrı ölçeklenen kopuk panelleri önler).
    /// </summary>
    public struct VenueWallSegment
    {
        public bool Left;
        public int GridX;
        public int GridY;
        public int Length;
        /// <summary>Segmentin tek sahibi olan oda (sprite durumu/tint/shell geçişi bu sınırda değişir).</summary>
        public int RoomIndex;
        public RoomKind Room;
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
    /// RP-1 / görsel düzeltme: çok odalı mekânın duvarlarını oda başına
    /// bağımsız iki arka duvar olarak değil, tüm odaların birleşik
    /// ayak izinin (footprint) dışa bakan kuzey-batı / kuzey-doğu
    /// sınırlarından üretir. Böylece:
    ///  - Ortak oda sınırlarındaki iç kenarlara duvar çizilmez (öndeki odanın
    ///    arka duvarı arkadaki odayı kesmez).
    ///  - Kısa çıkıntı/oyuk kenarlarındaki tek hücrelik yüzen duvar kırıntıları
    ///    (MinWallRunLength altı) çizilmez.
    ///  - Kapı/pencere/kasa/gizli geçit yalnız gerçekten çizilen bir duvar
    ///    hücresinin üzerine konur; duvarsız odada havada kapı kalmaz.
    /// Saf C# (UnityEngine yok): EditMode testlerinde doğrudan doğrulanır.
    /// </summary>
    public static class VenueWallPlanner
    {
        public const int MinWallRunLength = 3;

        public static List<VenueWallRun> BuildWallRuns(IList<RoomLayout> rooms)
        {
            var runs = new List<VenueWallRun>();
            if (rooms == null) return runs;
            var occupied = BuildOccupancy(rooms);

            for (int i = 0; i < rooms.Count; i++)
            {
                RoomLayout room = rooms[i];
                if (room.Width <= 0 || room.Height <= 0) continue;

                // Sol (kuzey-batı) duvar: x = GridX kenarı, y boyunca Height hücre.
                // Cutaway: arkasında (ekranda yukarısında, kuzey-batı çaprazında)
                // başka bir oda hücresi olan duvar hücresi çizilmez; aksi halde ön
                // plandaki odanın duvarı arkadaki odanın içini/podyumunu keser.
                int runStart = -1;
                for (int y = 0; y <= room.Height; y++)
                {
                    bool exposed = y < room.Height && !occupied.Contains(Key(room.GridX - 1, room.GridY + y))
                        && !OccludesInterior(occupied, room.GridX, room.GridY + y);
                    if (exposed)
                    {
                        if (runStart < 0) runStart = y;
                    }
                    else if (runStart >= 0)
                    {
                        int length = y - runStart;
                        if (length >= MinWallRunLength)
                        {
                            runs.Add(new VenueWallRun
                            {
                                RoomIndex = i,
                                Room = room.Kind,
                                Left = true,
                                GridX = room.GridX,
                                GridY = room.GridY + runStart,
                                Length = length
                            });
                        }
                        runStart = -1;
                    }
                }

                // Sağ (kuzey-doğu) duvar: y = GridY kenarı, x boyunca Width hücre.
                runStart = -1;
                for (int x = 0; x <= room.Width; x++)
                {
                    bool exposed = x < room.Width && !occupied.Contains(Key(room.GridX + x, room.GridY - 1))
                        && !OccludesInterior(occupied, room.GridX + x, room.GridY);
                    if (exposed)
                    {
                        if (runStart < 0) runStart = x;
                    }
                    else if (runStart >= 0)
                    {
                        int length = x - runStart;
                        if (length >= MinWallRunLength)
                        {
                            runs.Add(new VenueWallRun
                            {
                                RoomIndex = i,
                                Room = room.Kind,
                                Left = false,
                                GridX = room.GridX + runStart,
                                GridY = room.GridY,
                                Length = length
                            });
                        }
                        runStart = -1;
                    }
                }
            }
            return runs;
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

        /// <summary>
        /// Duvar hücresinin (cellX, cellY) görüş hattında (ekranda aynı X'te
        /// yukarı = ızgarada (-1,-1) çaprazı) başka bir oda hücresi var mı?
        /// Varsa bu duvar parçası arkadaki odayı keser; cutaway için çizilmez.
        /// </summary>
        private static bool OccludesInterior(HashSet<long> occupied, int cellX, int cellY)
        {
            for (int t = 1; t < 128; t++)
            {
                if (occupied.Contains(Key(cellX - t, cellY - t))) return true;
            }
            return false;
        }

        /// <summary>
        /// Duvar koşularını oda sınırında bölünmüş segmentlere çevirir: her segment
        /// tek bir odanın kenarıdır (sahiplik/tint/shell geçişi oda sınırında olur;
        /// bir panel iki odaya birden ait olmaz). Aynı odanın aynı çizgideki bitişik
        /// koşuları yine tek segmentte birleşir.
        /// </summary>
        public static List<VenueWallSegment> BuildWallSegments(IList<VenueWallRun> runs)
        {
            var segments = new List<VenueWallSegment>();
            if (runs == null || runs.Count == 0) return segments;
            var leftGroups = new Dictionary<long, List<VenueWallRun>>();
            var rightGroups = new Dictionary<long, List<VenueWallRun>>();
            for (int i = 0; i < runs.Count; i++)
            {
                VenueWallRun run = runs[i];
                if (run.Length <= 0) continue;
                Dictionary<long, List<VenueWallRun>> groups = run.Left ? leftGroups : rightGroups;
                long key = GroupKey(run.Left ? run.GridX : run.GridY, run.RoomIndex);
                List<VenueWallRun> list;
                if (!groups.TryGetValue(key, out list))
                {
                    list = new List<VenueWallRun>();
                    groups[key] = list;
                }
                list.Add(run);
            }
            MergeGroups(leftGroups, true, segments);
            MergeGroups(rightGroups, false, segments);
            return segments;
        }

        private static long GroupKey(int lineKey, int roomIndex)
        {
            return ((long)lineKey << 32) ^ (uint)roomIndex;
        }

        private static void MergeGroups(Dictionary<long, List<VenueWallRun>> groups, bool left,
            List<VenueWallSegment> segments)
        {
            var keys = new List<long>(groups.Keys);
            keys.Sort();
            for (int k = 0; k < keys.Count; k++)
            {
                long groupKey = keys[k];
                int lineKey = (int)(groupKey >> 32);
                int roomIndex = (int)(uint)(groupKey & 0xFFFFFFFFL);
                List<VenueWallRun> list = groups[groupKey];
                list.Sort(delegate(VenueWallRun a, VenueWallRun b)
                {
                    int sa = left ? a.GridY : a.GridX;
                    int sb = left ? b.GridY : b.GridX;
                    if (sa != sb) return sa.CompareTo(sb);
                    return a.Length.CompareTo(b.Length);
                });
                int start = left ? list[0].GridY : list[0].GridX;
                int end = start + list[0].Length;
                RoomKind room = list[0].Room;
                for (int i = 1; i < list.Count; i++)
                {
                    int s = left ? list[i].GridY : list[i].GridX;
                    int e = s + list[i].Length;
                    if (s <= end)
                    {
                        if (e > end) end = e;
                        continue;
                    }
                    segments.Add(MakeSegment(left, lineKey, start, end, roomIndex, room));
                    start = s;
                    end = e;
                }
                segments.Add(MakeSegment(left, lineKey, start, end, roomIndex, room));
            }
        }

        private static VenueWallSegment MakeSegment(bool left, int key, int start, int end,
            int roomIndex, RoomKind room)
        {
            return new VenueWallSegment
            {
                Left = left,
                GridX = left ? key : start,
                GridY = left ? start : key,
                Length = end - start,
                RoomIndex = roomIndex,
                Room = room
            };
        }

        /// <summary>Hücreyi (x,y) içeren ilk odanın indeksi; yoksa -1.</summary>
        public static int RoomIndexAt(IList<RoomLayout> rooms, int x, int y)
        {
            if (rooms == null) return -1;
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomLayout r = rooms[i];
                if (x >= r.GridX && x < r.GridX + r.Width && y >= r.GridY && y < r.GridY + r.Height)
                    return i;
            }
            return -1;
        }

        /// <summary>
        /// Duvara sığdırılacak panel sayısı: tabana yuvarlanmış (ceil) değer,
        /// böylece her panel doğal uzunluğundan kısa kalır ve duvar yüksekliği
        /// hedefe yakın/altında kalır; panel başına aşırı uzama/ksalma olmaz.
        /// </summary>
        public static int WallPieceCount(float spanWorld, float naturalLenWorld)
        {
            if (naturalLenWorld <= 0.01f || spanWorld <= 0f) return 1;
            int count = (int)Math.Ceiling(spanWorld / naturalLenWorld);
            return count < 1 ? 1 : count;
        }

        /// <summary>Panelin kapsadığı ilk hücre indeksi (sıralama için arka hücre).</summary>
        public static int WallPieceStartCell(int pieceIndex, int pieceCount, int length)
        {
            if (pieceCount < 1) pieceCount = 1;
            if (length < 1) length = 1;
            if (pieceIndex < 0) pieceIndex = 0;
            if (pieceIndex >= pieceCount) pieceIndex = pieceCount - 1;
            return (int)Math.Floor(pieceIndex * (double)length / pieceCount);
        }

        private static HashSet<long> BuildOccupancy(IList<RoomLayout> rooms)
        {
            var occupied = new HashSet<long>();
            for (int i = 0; i < rooms.Count; i++)
            {
                RoomLayout r = rooms[i];
                for (int y = 0; y < r.Height; y++)
                    for (int x = 0; x < r.Width; x++)
                        occupied.Add(Key(r.GridX + x, r.GridY + y));
            }
            return occupied;
        }

        private static long Key(int x, int y)
        {
            return ((long)x << 32) ^ (uint)y;
        }
    }
}
