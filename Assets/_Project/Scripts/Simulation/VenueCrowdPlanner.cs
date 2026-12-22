using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Dünya sprite'ları ile UI Canvas sıralaması (BUG-R4-01).
    /// Canvas ScreenSpaceOverlay olsa da duman sürücüsünün yaptığı gibi
    /// ScreenSpaceCamera'ya çevrildiğinde sıralama sortingOrder'a döner;
    /// bu yüzden tüm dünya düzenleri UI düzeninin çok altında tutulur ve
    /// Canvas, SceneBuilder'da UiCanvasOrder ile kurulur.
    /// </summary>
    public static class VenueSorting
    {
        public const int BackgroundOrder = -2000;
        public const int FloorOrder = -1500;
        public const int WorldBaseOrder = -1000;
        public const int UiCanvasOrder = 1000;

        /// <summary>Eşya düzeni: footprint düzenine dünya tabanı eklenir, UI'ın altında kelepçelenir.</summary>
        public static int ItemOrder(int footprintSortingOrder)
        {
            return ClampBelowUi(WorldBaseOrder + footprintSortingOrder);
        }

        /// <summary>İnsan düzeni: masanın footprint düzeninden küçük bir ofsetle önde/arkada.</summary>
        public static int PersonOrder(int footprintSortingOrder, int offset)
        {
            return ClampBelowUi(WorldBaseOrder + footprintSortingOrder + offset);
        }

        public static int WalkingOrder(float footY)
        {
            float diagonal = -2f * footY / IsometricGridMath.CellSizeY;
            return PersonOrder((int)Math.Round(diagonal * IsometricGridMath.SortingOrderPerDiagonal), 3);
        }

        /// <summary>Balon düzeni: ait olduğu nesnenin hemen üstünde, yine UI altında.</summary>
        public static int BalloonOrder(int ownerWorldOrder)
        {
            return ClampBelowUi(ownerWorldOrder + 6);
        }

        /// <summary>
        /// Duvar düzeni: arka duvar kendi odasının ilk sıra eşyalarının
        /// arkasında kalır (diyagonal * 10 - 6); eşyalar/karakterler önde.
        /// </summary>
        public static int WallOrder(int gridDiagonalSum)
        {
            return ClampBelowUi(WorldBaseOrder + gridDiagonalSum * 10 - 6);
        }

        /// <summary>
        /// VEN-V-05: duvar hattı (ve hattın tüm sprite parçaları) kapsadığı en arka
        /// hücrenin, yani hattın ilk hücresinin diyagonalinden sıralanır. Parça
        /// merkez hücresinden sıralanınca çok hücreli parça, hattın gerisindeki
        /// hücrelerde duran kişi/eşyanın önüne geçip onları yarıdan kesiyordu.
        /// Hattın ilk hücresi odanın en arka hücresinden geride olamadığı için
        /// duvar odadaki her kişi/eşyanın (en küçük ofset: krupiye −2) altında
        /// kalır; daha arka diyagonaldeki (duvarın arkasında kalan) içerik ise
        /// duvarın altında kalmaya devam eder.
        /// </summary>
        public static int WallRunOrder(VenueWallRun run)
        {
            return WallOrder(run.GridX + run.GridY);
        }

        /// <summary>Açıklığın oturduğu duvar hattının üstündeki pay (kişi/eşya bandının altında).</summary>
        public const int OpeningAboveWall = 2;

        /// <summary>
        /// VEN-V-12: kapı/pencere/kasa/gizli geçit, oturduğu duvar hattının hemen
        /// üstünde çizilir (duvar parçası onu örtmez), oda içeriğinin altında kalır
        /// (önünden geçen kişi kapının önünde görünür). Açıklık bir hatta oturmuyorsa
        /// kendi hücresinin diyagonaline düşer.
        /// </summary>
        public static int OpeningOrder(VenueOpeningPlan opening, IList<VenueWallRun> runs)
        {
            if (runs != null)
            {
                for (int i = 0; i < runs.Count; i++)
                {
                    if (WallRunCovers(runs[i], opening))
                        return ClampBelowUi(WallRunOrder(runs[i]) + OpeningAboveWall);
                }
            }
            return ClampBelowUi(WallOrder(opening.DiagonalSum) + OpeningAboveWall);
        }

        /// <summary>Açıklığın hücresi aynı yöndeki duvar hattının üzerinde mi.</summary>
        public static bool WallRunCovers(VenueWallRun run, VenueOpeningPlan opening)
        {
            if (run.Left != opening.Left) return false;
            if (run.Left)
                return opening.CellX == run.GridX && opening.CellY >= run.GridY
                    && opening.CellY < run.GridY + run.Length;
            return opening.CellY == run.GridY && opening.CellX >= run.GridX
                && opening.CellX < run.GridX + run.Length;
        }

        public static int ClampBelowUi(int order)
        {
            if (order >= UiCanvasOrder) return UiCanvasOrder - 1;
            return order;
        }
    }

    /// <summary>Masa üstü durum balonu durumu (H-12 görselleştirme).</summary>
    public enum VenueTableStatus
    {
        Idle = 0,
        Active = 1,
        NoDealer = 2,
        Broken = 3
    }

    /// <summary>Personel konum çapa türü.</summary>
    public enum VenueStaffAnchorKind
    {
        DealerTable = 0,
        Bar = 1,
        Door = 2
    }

    /// <summary>Bir oyun noktasının görsel yuvası (saf veri).</summary>
    public class VenueSeatSlot
    {
        public string PlacementId = "";
        public string ItemDefinitionId = "";
        public GameKind GameKind = GameKind.None;
        public int GridX;
        public int GridY;
        public int WidthCells = 1;
        public int HeightCells = 1;
        public int Capacity;
        public bool IsGame;
        public bool IsBar;
        public bool IsBroken;
        public bool IsActiveGame;
        public bool RequiresDealer;
        public bool HasDealer;
        public string DealerStaffId = "";
        public float CenterX;
        public float CenterY;
        public int FootprintSortingOrder;
        // RP-1: çok odalı yerleşim — eşyanın ait olduğu odanın ızgara köşesi.
        public int RoomGridX;
        public int RoomGridY;
        public RoomKind RoomKind = RoomKind.None;
        public float LocalCenterX;
        public float LocalCenterY;
        internal readonly List<(int x, int y)> SeatCells = new List<(int, int)>();
    }

    /// <summary>Dekoratif (ekonomiden bağımsız) kalabalık üyesi (RP-1).</summary>
    public class VenueAmbientAssignment
    {
        public string Key = "";
        public string SpriteKey = "";
        public bool IsStaff;
        public StaffRoleKind RoleKind = StaffRoleKind.Dealer;
        public float WorldX;
        public float WorldY;
        public int SortingOrder;
        public bool FaceLeft;
        // FP-1b: ambient gezinme hedefleri aynı oda içinde seçilir.
        public RoomKind RoomKind = RoomKind.None;
    }

    /// <summary>FP-1b: ambient misafirin yürüyebileceği boş oda hücresi (saf veri).</summary>
    public class VenueWanderTarget
    {
        public RoomKind RoomKind = RoomKind.None;
        public int CellX;
        public int CellY;
        public float WorldX;
        public float WorldY;
        public bool NearItem;
        public int SortingOrder;
    }

    /// <summary>
    /// M13-QA-09: ambient misafirin yürüyebildiği hücreler (eşya, dekor, engel ve
    /// duvar hücreleri hariç). Yol müşteri rotalarıyla aynı 4 komşulu taramadan çıkar.
    /// </summary>
    public sealed class VenueWalkGrid
    {
        private readonly HashSet<(int, int)> _free;

        internal VenueWalkGrid(HashSet<(int, int)> free)
        {
            _free = free;
        }

        public bool IsFree(int gridX, int gridY)
        {
            return _free.Contains((gridX, gridY));
        }

        /// <summary>
        /// Hücre merkezlerinden geçen yol (oda köküne göre); son nokta hedefin kendisidir,
        /// başlangıç noktası listede yoktur. Hedefe serbest hücrelerden ulaşılamıyorsa null.
        /// </summary>
        public IsoWorldPosition[] FindPath(float fromX, float fromY, float toX, float toY)
        {
            var start = CellAt(fromX, fromY);
            var goal = CellAt(toX, toY);
            if (!_free.Contains(start) || !_free.Contains(goal)) return null;
            var free = new HashSet<(int, int)>(_free);
            var previous = new Dictionary<(int, int), (int x, int y)>();
            VenueCrowdPlanner.FloodFrom(start, free, previous);
            if (!previous.ContainsKey(goal)) return null;
            var points = new List<IsoWorldPosition> { new IsoWorldPosition(toX, toY) };
            var cell = goal;
            while (true)
            {
                points.Add(IsometricGridMath.GridCellCenterToWorld(cell.x, cell.y));
                var back = previous[cell];
                if (back == cell) break;
                cell = back;
            }
            points.Reverse();
            return points.ToArray();
        }

        private static (int x, int y) CellAt(float worldX, float worldY)
        {
            IsometricGridMath.WorldToGrid(worldX, worldY, out float x, out float y);
            return ((int)Math.Round(x), (int)Math.Round(y));
        }
    }

    /// <summary>Görsel müşterinin koltuk ataması (oda köküne göre dünya konumu).</summary>
    public class VenueCustomerAssignment
    {
        public int CustomerIndex;
        public int SlotIndex = -1;
        public string PlacementId = "";
        public int SeatIndexWithinSlot;
        public CustomerArchetypeKind Archetype;
        public string SpriteKey = "";
        // P11C/P12 oturma pozu: müşteri koltuğa varınca yürüyüş sprite'ının yerine geçer (boşsa fallback).
        public string SeatedSpriteKey = "";
        public float SeatOffsetX;
        public float SeatOffsetY;
        public float SeatWorldX;
        public float SeatWorldY;
        public IsoWorldPosition[] Route;
        public int SortingOrder;
    }

    /// <summary>Görsel personelin görev yeri ataması.</summary>
    public class VenueStaffAssignment
    {
        public string StaffId = "";
        public StaffRoleKind RoleKind = StaffRoleKind.Dealer;
        public string SpriteKey = "";
        public int VariantIndex = 1;
        public VenueStaffAnchorKind AnchorKind = VenueStaffAnchorKind.Door;
        public string PlacementId = "";
        public float OffsetX;
        public float OffsetY;
        public float WorldX;
        public float WorldY;
        public int SortingOrder;
    }

    /// <summary>Bir masa için durum balonu kararı.</summary>
    public class VenueTableStatusInfo
    {
        public string PlacementId = "";
        public VenueTableStatus Status = VenueTableStatus.Idle;
        public string Glyph = "";
        public float WorldX;
        public float WorldY;
        public int SortingOrder;
    }

    /// <summary>Gecenin görsel kalabalık planı (saf, deterministik).</summary>
    public class VenueCrowdPlan
    {
        public List<VenueSeatSlot> Slots = new List<VenueSeatSlot>();
        public List<VenueCustomerAssignment> Customers = new List<VenueCustomerAssignment>();
        public List<VenueStaffAssignment> Staff = new List<VenueStaffAssignment>();
        public List<VenueTableStatusInfo> TableStatuses = new List<VenueTableStatusInfo>();
        public int TotalSeatCapacity;
        public int VisibleCustomerCount;
        public int QueuedCustomerCount;
        public float DoorX;
        public float DoorY;
    }

    /// <summary>
    /// Mekân gecesi görselleştirmesinin saf planlayıcısı (UX-C / P5, H-12):
    /// NightSimulator dilimlerinden gelen kümülatif müşteri sayısı ve
    /// VenueNightSnapshot, deterministik koltuk/personel/balon atamalarına
    /// çevrilir. Kapıdan erişilen hücreler tüm koltuklar için bir kez taranır.
    /// Aynı girdiler her zaman aynı planı üretir (string.GetHashCode kullanılmaz).
    /// </summary>
    public static class VenueCrowdPlanner
    {
        /// <summary>Kapı ofseti (eski sabit; artık tier ayak izine göre EntranceWorldPosition kullanılır).</summary>
        public const float DoorOffsetX = -1f;
        public const float DoorOffsetY = -3f;

        // Kapı eşiği (açıklığın taban ortası): hücre merkezinden duvar kenarı ortasına ofset.
        // Renderer.EdgePoint(s=0.5) ve GridKit kapı pivotuyla aynı: sol (-0.25, +0.125), sağ (+0.25, +0.125).
        private const float DoorThresholdOffsetX = 0.25f;
        private const float DoorThresholdOffsetY = 0.125f;

        /// <summary>Verilen basamakta müşteri/personel kapısı (ana salon ön-kenar hücresi).</summary>
        public static IsoWorldPosition DoorPositionFor(VenueTier tier)
        {
            return VenueLayoutDefaults.EntranceWorldPosition(VenueLayoutDefaults.GetLayout(tier));
        }

        private static readonly float[] SeatOffsetX =
        {
            0f, -0.72f, 0.72f, -1.12f, 1.12f, -0.86f, -0.45f, 0.45f
        };

        private static readonly float[] SeatOffsetY =
        {
            -0.62f, -0.38f, -0.38f, -0.05f, -0.05f, 0.38f, -0.88f, -0.88f
        };

        /// <summary>Deterministik FNV-1a 32-bit hash (süreçler arası aynı sonuç).</summary>
        public static uint StableHash(string value)
        {
            unchecked
            {
                uint hash = 2166136261u;
                string text = value ?? "";
                for (int i = 0; i < text.Length; i++)
                {
                    hash ^= text[i];
                    hash *= 16777619u;
                }
                return hash;
            }
        }

        /// <param name="confineStaffToRooms">
        /// M13-D (M13-QA-01): true ise oda dışına düşen personel (garson/barmen/krupiye) en yakın boş oda
        /// hücresine alınır. Yalnız GridKit tek ana salon çiziminde true verilir (alçak duvar, oda dışı
        /// görünür); eski çizimde false kalır ve konumlar bire bir aynıdır.
        /// GridKit'te (true) müşteri rotası ayrıca kapı hücresi merkezi yerine kapı eşiğinden
        /// (açıklığın kenar ortası; duvarın dışından değil) başlar ve orada biter; eski yolda false
        /// iken rota hücre merkezinden başlar ve hiçbir noktası değişmez.
        /// </param>
        public static VenueCrowdPlan BuildPlan(VenueNightSnapshot snapshot, int desiredCustomers, int nightNumber,
            bool nightOpen, bool confineStaffToRooms = false)
        {
            var plan = new VenueCrowdPlan();
            plan.Slots = BuildSlots(snapshot);
            var floor = BuildFloor(snapshot, snapshot?.Tier ?? VenueTier.Tier1, plan.Slots, confineStaffToRooms);
            plan.DoorX = floor.Entrance.X;
            plan.DoorY = floor.Entrance.Y;

            var activeSlots = new List<int>();
            for (int i = 0; i < plan.Slots.Count; i++)
            {
                VenueSeatSlot slot = plan.Slots[i];
                if (slot.IsGame && slot.IsActiveGame && slot.Capacity > 0)
                {
                    activeSlots.Add(i);
                    plan.TotalSeatCapacity += slot.Capacity;
                }
            }

            int desired = Math.Max(0, desiredCustomers);
            int visible = Math.Min(desired, plan.TotalSeatCapacity);

            if (activeSlots.Count > 0 && visible > 0)
            {
                var seatCounts = new Dictionary<int, int>();
                int cursor = 0;
                for (int customerIndex = 0; customerIndex < visible; customerIndex++)
                {
                    // Sırayla dağıt: önce her aktif masaya birer müşteri, sonra ikinci koltuklar;
                    // kapasitesi dolan masa atlanır (toplam tavan tek başına masa tavanını korumaz).
                    int slotIndex = -1;
                    for (int tries = 0; tries < activeSlots.Count; tries++)
                    {
                        int candidate = activeSlots[(cursor + tries) % activeSlots.Count];
                        int taken;
                        if (!seatCounts.TryGetValue(candidate, out taken)) taken = 0;
                        if (taken < plan.Slots[candidate].SeatCells.Count)
                        {
                            slotIndex = candidate;
                            cursor = (cursor + tries + 1) % activeSlots.Count;
                            break;
                        }
                    }
                    if (slotIndex < 0) break;
                    int seatIndex;
                    if (!seatCounts.TryGetValue(slotIndex, out seatIndex)) seatIndex = 0;
                    seatCounts[slotIndex] = seatIndex + 1;

                    VenueSeatSlot slot = plan.Slots[slotIndex];
                    var assignment = new VenueCustomerAssignment();
                    assignment.CustomerIndex = customerIndex;
                    assignment.SlotIndex = slotIndex;
                    assignment.PlacementId = slot.PlacementId;
                    assignment.SeatIndexWithinSlot = seatIndex;
                    assignment.Archetype = PickArchetype(customerIndex, nightNumber, snapshot);
                    assignment.SpriteKey = SpriteKeyForArchetype(assignment.Archetype);
                    assignment.SeatedSpriteKey = PickSeatedSpriteKey(customerIndex, nightNumber);
                    assignment.Route = floor.RouteTo(slot.SeatCells[seatIndex]);
                    var seat = assignment.Route[assignment.Route.Length - 1];
                    assignment.SeatOffsetX = seat.X - slot.CenterX;
                    assignment.SeatOffsetY = seat.Y - slot.CenterY;
                    assignment.SeatWorldX = seat.X;
                    assignment.SeatWorldY = seat.Y;
                    assignment.SortingOrder = VenueSorting.WalkingOrder(seat.Y);
                    plan.Customers.Add(assignment);
                }
            }

            plan.VisibleCustomerCount = plan.Customers.Count;
            plan.QueuedCustomerCount = desired - plan.VisibleCustomerCount;
            plan.Staff = BuildStaffAssignments(snapshot, plan.Slots, floor.Entrance);
            if (confineStaffToRooms) ConfineStaffToRooms(plan.Staff, plan.Slots, floor);
            plan.TableStatuses = BuildTableStatuses(plan.Slots, nightOpen);
            return plan;
        }

        private static void ResolvePlacementRoom(VenueNightSnapshot snapshot, ItemPlacementState placement,
            out RoomLayout roomLayout)
        {
            roomLayout = default(RoomLayout);
            VenueLayout layout = VenueLayoutDefaults.GetLayout(snapshot != null ? snapshot.Tier : VenueTier.Tier1);
            RoomKind kind = RoomKind.None;
            if (snapshot != null && snapshot.Venue != null && snapshot.Venue.Rooms != null && placement != null)
            {
                for (int r = 0; r < snapshot.Venue.Rooms.Count; r++)
                {
                    RoomInstanceState room = snapshot.Venue.Rooms[r];
                    if (room == null || room.Placements == null) continue;
                    for (int p = 0; p < room.Placements.Count; p++)
                    {
                        if (object.ReferenceEquals(room.Placements[p], placement)
                            || (!string.IsNullOrEmpty(placement.PlacementId)
                                && room.Placements[p] != null
                                && room.Placements[p].PlacementId == placement.PlacementId))
                        {
                            kind = VenueLayoutDefaults.ResolveRoomKind(room);
                            break;
                        }
                    }
                    if (kind != RoomKind.None) break;
                }
            }
            if (kind != RoomKind.None && layout.TryGetRoom(kind, out roomLayout))
            {
                return;
            }
            // Oda verisi olmayan eski tek salon snapshot'ı. Gerçek kayıtta
            // sahibi bulunamayan yerleşim için ana salonda koltuk uydurma.
            if (snapshot?.Venue == null) layout.TryGetRoom(RoomKind.MainHall, out roomLayout);
        }

        /// <summary>Snapshot'tan deterministik sırada yuva listesi (önce ön köşe, sonra PlacementId).</summary>
        public static List<VenueSeatSlot> BuildSlots(VenueNightSnapshot snapshot)
        {
            var slots = new List<VenueSeatSlot>();
            if (snapshot == null) return slots;
            List<VenuePlacementSnapshot> source = snapshot.AllPlacements != null && snapshot.AllPlacements.Count > 0
                ? snapshot.AllPlacements
                : snapshot.ActiveGamePlacements;
            if (source == null) return slots;

            for (int i = 0; i < source.Count; i++)
            {
                VenuePlacementSnapshot ps = source[i];
                if (ps == null || ps.Placement == null) continue;
                ItemPlacementState placement = ps.Placement;
                var slot = new VenueSeatSlot();
                slot.PlacementId = placement.PlacementId ?? "";
                slot.ItemDefinitionId = placement.ItemDefinitionId ?? "";
                slot.GameKind = ps.GameKind != GameKind.None ? ps.GameKind
                    : (placement.GameKind != GameKind.None ? placement.GameKind
                    : (ps.Item != null ? ps.Item.GameKind : GameKind.None));
                slot.GridX = placement.GridX;
                slot.GridY = placement.GridY;
                slot.WidthCells = Math.Max(1, placement.WidthCells);
                slot.HeightCells = Math.Max(1, placement.HeightCells);
                slot.IsBroken = placement.IsBroken;
                slot.IsActiveGame = ps.IsActiveGame;
                slot.HasDealer = ps.Dealer != null;
                slot.DealerStaffId = ps.Dealer != null ? (ps.Dealer.StaffId ?? "") : "";
                slot.RequiresDealer = RequiresDealer(ps);
                slot.IsBar = ps.Item != null && IsBarItem(ps.Item);
                slot.IsGame = ps.Item != null && ps.Item.Category == ItemCategory.Game;
                slot.Capacity = ps.Item != null ? Math.Max(0, ps.Item.Capacity) : 0;
                IsoWorldPosition localCenter = IsometricGridMath.FootprintCenterToWorld(
                    slot.GridX, slot.GridY, slot.WidthCells, slot.HeightCells);
                slot.LocalCenterX = localCenter.X;
                slot.LocalCenterY = localCenter.Y;
                RoomLayout roomLayout;
                ResolvePlacementRoom(snapshot, placement, out roomLayout);
                slot.RoomGridX = roomLayout.GridX;
                slot.RoomGridY = roomLayout.GridY;
                slot.RoomKind = roomLayout.Kind;
                IsoWorldPosition origin = IsometricGridMath.GridCellCenterToWorld(roomLayout.GridX, roomLayout.GridY);
                slot.CenterX = origin.X + localCenter.X;
                slot.CenterY = origin.Y + localCenter.Y;
                slot.FootprintSortingOrder = IsometricGridMath.GetSortingOrder(
                    slot.GridX, slot.GridY, slot.WidthCells, slot.HeightCells)
                    + IsometricGridMath.RoomSortingOffset(roomLayout.GridX, roomLayout.GridY);
                slots.Add(slot);
            }

            slots.Sort(delegate (VenueSeatSlot a, VenueSeatSlot b)
            {
                int diagA = a.GridX + a.GridY;
                int diagB = b.GridX + b.GridY;
                if (diagA != diagB) return diagA.CompareTo(diagB);
                if (a.GridX != b.GridX) return a.GridX.CompareTo(b.GridX);
                return string.CompareOrdinal(a.PlacementId ?? "", b.PlacementId ?? "");
            });
            return slots;
        }

        public static bool RequiresDealer(VenuePlacementSnapshot ps)
        {
            if (ps == null) return false;
            if (ps.Item != null && ps.Item.RequiresDealer) return true;
            if (ps.Item != null) return false;
            return VenueSnapshotCalculator.IsDealerGameKind(ps.GameKind);
        }

        public static bool IsBarItem(ItemDefinitionData item)
        {
            return item != null
                && item.Category == ItemCategory.Service
                && !string.IsNullOrEmpty(item.Id)
                && item.Id.IndexOf("bar", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>Koltuk ofseti: ön cephe yayı; büyük footprint'te ölçeklenir.</summary>
        public static float[] SeatOffset(int seatIndexWithinSlot, VenueSeatSlot slot)
        {
            int index = seatIndexWithinSlot;
            if (index < 0) index = 0;
            if (index >= SeatOffsetX.Length) index = SeatOffsetX.Length - 1;
            float scale = 1f;
            if (slot != null)
            {
                int span = Math.Max(slot.WidthCells, slot.HeightCells);
                scale = 0.85f + 0.2f * span;
            }
            return new[] { SeatOffsetX[index] * scale, SeatOffsetY[index] * scale };
        }

        /// <summary>Müşteri arşetipi: (gece, sıra) hash'inden deterministik seçim.</summary>
        public static CustomerArchetypeKind PickArchetype(int customerIndex, int nightNumber, VenueNightSnapshot snapshot)
        {
            uint roll = StableHash("customer|" + nightNumber + "|" + customerIndex) % 100u;
            if (roll < 45u) return CustomerArchetypeKind.LocalRegular;
            if (roll < 70u) return CustomerArchetypeKind.Tourist;
            if (roll < 92u) return CustomerArchetypeKind.Gambler;
            if (roll < 97u) return CustomerArchetypeKind.Cheat;
            if (snapshot != null && snapshot.Tier == VenueTier.Tier3) return CustomerArchetypeKind.Whale;
            return CustomerArchetypeKind.UndercoverCop;
        }

        public static string SpriteKeyForArchetype(CustomerArchetypeKind archetype)
        {
            switch (archetype)
            {
                case CustomerArchetypeKind.Tourist: return "chr_customer_tourist_01";
                case CustomerArchetypeKind.Gambler: return "chr_customer_gambler_01";
                case CustomerArchetypeKind.Cheat: return "chr_customer_cheat_01";
                case CustomerArchetypeKind.UndercoverCop: return "chr_customer_undercover_01";
                case CustomerArchetypeKind.Whale: return "chr_customer_whale_01";
                default: return "chr_customer_shopkeeper_01";
            }
        }

        // P11C/P12 gece mekânı poz varyantları (INT-VENUE). Yürüyüş sprite'ı arşetip
        // hattında (chr_customer_*) kalır; oturma pozu koltuğa varınca devreye girer.
        public const string SeatedToastSpriteKey = "chr_guest_p11_seated_toast_01";
        public const string SeatedLadySpriteKey = "chr_guest_p11_seated_lady_01";
        public const string SeatedGuestP12SpriteKey = "chr_guest_p12_seated_01";
        public const string CustomerGamblerSitSpriteKey = "chr_customer_gambler_sit_01";
        public const string CustomerTouristSitSpriteKey = "chr_customer_tourist_sit_01";

        public static readonly string[] SeatedGuestSpriteKeys =
        {
            SeatedToastSpriteKey,
            SeatedLadySpriteKey,
            SeatedGuestP12SpriteKey,
            CustomerGamblerSitSpriteKey,
            CustomerTouristSitSpriteKey
        };

        /// <summary>Oturma pozu: deterministik havuz (gece, müşteri sırası); boş anahtar dönmez.</summary>
        public static string PickSeatedSpriteKey(int customerIndex, int nightNumber)
        {
            uint hash = StableHash("seated|" + nightNumber + "|" + customerIndex);
            return SeatedGuestSpriteKeys[(int)(hash % (uint)SeatedGuestSpriteKeys.Length)];
        }

        /// <summary>
        /// Personel varyantı (1 veya 2): personel kimliğine göre deterministik;
        /// aynı kişi her gece aynı sprite'ı alır. Varyantı olmayan rolde hep 1.
        /// </summary>
        public static int PickStaffVariantIndex(string staffId, StaffRoleKind roleKind)
        {
            int count = StaffVariantCount(roleKind);
            if (count <= 1) return 1;
            string seed = string.IsNullOrEmpty(staffId) ? roleKind.ToString() : staffId;
            uint roll = StableHash(seed + "|" + roleKind) % (uint)count;
            return (int)roll + 1;
        }

        public static int StaffVariantCount(StaffRoleKind roleKind)
        {
            switch (roleKind)
            {
                case StaffRoleKind.Dealer:
                case StaffRoleKind.Waiter:
                case StaffRoleKind.Bartender:
                case StaffRoleKind.Security:
                case StaffRoleKind.Technician:
                    return 2;
                default:
                    return 1;
            }
        }

        public static string StaffSpritePrefix(StaffRoleKind roleKind)
        {
            switch (roleKind)
            {
                case StaffRoleKind.Dealer: return "chr_staff_dealer";
                case StaffRoleKind.Security: return "chr_staff_security";
                case StaffRoleKind.Waiter: return "chr_staff_waiter";
                case StaffRoleKind.Bartender: return "chr_staff_bartender";
                case StaffRoleKind.Technician: return "chr_staff_technician";
                case StaffRoleKind.Cleaner: return "chr_staff_cleaner";
                case StaffRoleKind.Doorman: return "chr_staff_doorkeeper";
                case StaffRoleKind.Accountant: return "chr_staff_accountant";
                case StaffRoleKind.Manager: return "chr_staff_manager";
                case StaffRoleKind.Artist: return "chr_staff_performer";
                default: return "chr_staff_dealer";
            }
        }

        public static string PickStaffSpriteKey(string staffId, StaffRoleKind roleKind)
        {
            return StaffSpritePrefix(roleKind) + "_0" + PickStaffVariantIndex(staffId, roleKind);
        }

        // INT-VENUE: P11C/P12 gece mekânı personel poz havuzları. Mevcut _01/_02
        // varyantları fallback olarak korunur; deterministik seçim kimliğe bağlıdır.
        public static readonly string[] DealerCrowdSpriteKeys =
        {
            "chr_staff_dealer_01",
            "chr_staff_dealer_02",
            "chr_staff_p11_dealer_stand_01",
            "chr_staff_p12_dealer_idle_01",
            "chr_staff_p12_dealer_deal_01",
            "chr_staff_p12_dealer_cheer_01",
            "chr_staff_p12_dealer_sad_01"
        };

        public static readonly string[] BartenderCrowdSpriteKeys =
        {
            "chr_staff_bartender_01",
            "chr_staff_bartender_02",
            "chr_staff_p11_bartender_stand_01"
        };

        public static readonly string[] ArtistCrowdSpriteKeys =
        {
            "chr_staff_performer_01",
            "chr_staff_p11_performer_stand_01"
        };

        /// <summary>
        /// Sahnedeki personel sprite'ı: rol havuzu varsa (Dealer/Bartender/Artist)
        /// kimlik hash'inden seçilir; diğer roller mevcut _01/_02 varyant kuralını korur.
        /// </summary>
        public static string PickCrowdStaffSpriteKey(string seedId, StaffRoleKind roleKind, int fallbackVariant)
        {
            int variant = Math.Max(1, fallbackVariant);
            string seed = string.IsNullOrEmpty(seedId) ? (roleKind + "|" + variant) : seedId;
            uint hash = StableHash(seed + "|" + roleKind + "|crowd");
            switch (roleKind)
            {
                case StaffRoleKind.Dealer:
                    return DealerCrowdSpriteKeys[(int)(hash % (uint)DealerCrowdSpriteKeys.Length)];
                case StaffRoleKind.Bartender:
                    return BartenderCrowdSpriteKeys[(int)(hash % (uint)BartenderCrowdSpriteKeys.Length)];
                case StaffRoleKind.Artist:
                    return ArtistCrowdSpriteKeys[(int)(hash % (uint)ArtistCrowdSpriteKeys.Length)];
                default:
                    return StaffSpritePrefix(roleKind) + "_0" + variant;
            }
        }

        /// <summary>Masa durumu: arıza &gt; krupiyesiz &gt; aktif (yalnız gece açıkken) &gt; boşta.</summary>
        public static VenueTableStatus GetTableStatus(VenueSeatSlot slot, bool nightOpen)
        {
            if (slot == null || !slot.IsGame) return VenueTableStatus.Idle;
            if (slot.IsBroken) return VenueTableStatus.Broken;
            if (slot.RequiresDealer && !slot.HasDealer && !slot.IsActiveGame) return VenueTableStatus.NoDealer;
            if (nightOpen && slot.IsActiveGame) return VenueTableStatus.Active;
            return VenueTableStatus.Idle;
        }

        public static string StatusGlyph(VenueTableStatus status)
        {
            switch (status)
            {
                case VenueTableStatus.Broken: return "!";
                case VenueTableStatus.NoDealer: return "!";
                case VenueTableStatus.Active: return "●";
                default: return "";
            }
        }

        public static List<VenueTableStatusInfo> BuildTableStatuses(List<VenueSeatSlot> slots, bool nightOpen)
        {
            var result = new List<VenueTableStatusInfo>();
            if (slots == null) return result;
            for (int i = 0; i < slots.Count; i++)
            {
                VenueSeatSlot slot = slots[i];
                VenueTableStatus status = GetTableStatus(slot, nightOpen);
                if (status == VenueTableStatus.Idle) continue;
                var info = new VenueTableStatusInfo();
                info.PlacementId = slot.PlacementId;
                info.Status = status;
                info.Glyph = StatusGlyph(status);
                info.WorldX = slot.CenterX;
                info.WorldY = slot.CenterY + VenueWorldScale.Scaled(0.95f);
                info.SortingOrder = VenueSorting.BalloonOrder(VenueSorting.ItemOrder(slot.FootprintSortingOrder));
                result.Add(info);
            }
            return result;
        }

        private static List<VenueStaffAssignment> BuildStaffAssignments(VenueNightSnapshot snapshot, List<VenueSeatSlot> slots,
            IsoWorldPosition door)
        {
            var result = new List<VenueStaffAssignment>();
            if (snapshot == null || snapshot.WorkingStaff == null) return result;

            VenueSeatSlot barSlot = null;
            VenueSeatSlot firstActiveSlot = null;
            var slotByPlacement = new Dictionary<string, VenueSeatSlot>();
            for (int i = 0; i < slots.Count; i++)
            {
                slotByPlacement[slots[i].PlacementId] = slots[i];
                if (barSlot == null && slots[i].IsBar) barSlot = slots[i];
                if (firstActiveSlot == null && slots[i].IsGame && slots[i].IsActiveGame) firstActiveSlot = slots[i];
            }

            // Krupiyeler önce snapshot'ın masa->krupiye eşlemesinden (atanmış + yedek);
            // aynı kişi iki masaya yazılmaz.
            var addedDealers = new HashSet<string>();
            for (int i = 0; i < slots.Count; i++)
            {
                VenueSeatSlot slot = slots[i];
                if (!slot.HasDealer || string.IsNullOrEmpty(slot.DealerStaffId)) continue;
                if (!addedDealers.Add(slot.DealerStaffId)) continue;
                StaffMemberState dealerMember = FindStaff(snapshot, slot.DealerStaffId);
                var dealerAssignment = dealerMember != null
                    ? NewStaffAssignment(dealerMember, StaffSeed(dealerMember))
                    : NewStaffAssignment(new StaffMemberState { StaffId = slot.DealerStaffId, RoleKind = StaffRoleKind.Dealer }, slot.DealerStaffId);
                dealerAssignment.AnchorKind = VenueStaffAnchorKind.DealerTable;
                dealerAssignment.PlacementId = slot.PlacementId;
                dealerAssignment.OffsetX = 0f;
                dealerAssignment.OffsetY = VenueWorldScale.Scaled(0.62f);
                dealerAssignment.WorldX = slot.CenterX + dealerAssignment.OffsetX;
                dealerAssignment.WorldY = slot.CenterY + dealerAssignment.OffsetY;
                dealerAssignment.SortingOrder = VenueSorting.PersonOrder(slot.FootprintSortingOrder, -2);
                result.Add(dealerAssignment);
            }

            int bartenders = 0;
            int waiters = 0;
            for (int i = 0; i < snapshot.WorkingStaff.Count; i++)
            {
                StaffMemberState member = snapshot.WorkingStaff[i];
                if (member == null) continue;
                string seedId = StaffSeed(member);

                if (member.RoleKind == StaffRoleKind.Dealer)
                {
                    // Yukarıda snapshot eşlemesiyle yazılmadıysa açık atama üzerinden ekle.
                    if (!string.IsNullOrEmpty(member.StaffId) && addedDealers.Contains(member.StaffId)) continue;
                    VenueSeatSlot slot;
                    if (string.IsNullOrEmpty(member.AssignedPlacementId)
                        || !slotByPlacement.TryGetValue(member.AssignedPlacementId, out slot) || slot == null)
                    {
                        continue;
                    }
                    if (!string.IsNullOrEmpty(member.StaffId)) addedDealers.Add(member.StaffId);
                    var dealerAssignment = NewStaffAssignment(member, seedId);
                    dealerAssignment.AnchorKind = VenueStaffAnchorKind.DealerTable;
                    dealerAssignment.PlacementId = slot.PlacementId;
                    dealerAssignment.OffsetX = 0f;
                    dealerAssignment.OffsetY = VenueWorldScale.Scaled(0.62f);
                    dealerAssignment.WorldX = slot.CenterX + dealerAssignment.OffsetX;
                    dealerAssignment.WorldY = slot.CenterY + dealerAssignment.OffsetY;
                    dealerAssignment.SortingOrder = VenueSorting.PersonOrder(slot.FootprintSortingOrder, -2);
                    result.Add(dealerAssignment);
                }
                else if (member.RoleKind == StaffRoleKind.Bartender)
                {
                    var assignment = NewStaffAssignment(member, seedId);
                    if (barSlot != null)
                    {
                        assignment.AnchorKind = VenueStaffAnchorKind.Bar;
                        assignment.PlacementId = barSlot.PlacementId;
                        float side = VenueWorldScale.Scaled(bartenders % 2 == 0 ? 0.85f : -0.85f);
                        assignment.OffsetX = side;
                        assignment.OffsetY = VenueWorldScale.Scaled(0.25f);
                        assignment.WorldX = barSlot.CenterX + side;
                        assignment.WorldY = barSlot.CenterY + VenueWorldScale.Scaled(0.25f);
                        assignment.SortingOrder = VenueSorting.PersonOrder(barSlot.FootprintSortingOrder, 1);
                    }
                    else
                    {
                        assignment.AnchorKind = VenueStaffAnchorKind.Door;
                        assignment.WorldX = door.X - 1f;
                        assignment.WorldY = door.Y - 0.5f;
                        assignment.OffsetX = assignment.WorldX;
                        assignment.OffsetY = assignment.WorldY;
                        assignment.SortingOrder = VenueSorting.WalkingOrder(assignment.WorldY);
                    }
                    bartenders++;
                    result.Add(assignment);
                }
                else if (member.RoleKind == StaffRoleKind.Waiter)
                {
                    var assignment = NewStaffAssignment(member, seedId);
                    VenueSeatSlot anchor = barSlot != null ? barSlot : firstActiveSlot;
                    if (anchor != null)
                    {
                        assignment.AnchorKind = VenueStaffAnchorKind.Bar;
                        assignment.PlacementId = anchor.PlacementId;
                        float side = VenueWorldScale.Scaled(waiters % 2 == 0 ? -0.85f : 0.85f);
                        assignment.OffsetX = side;
                        assignment.OffsetY = VenueWorldScale.Scaled(barSlot != null ? 0.25f : -1.05f);
                        assignment.WorldX = anchor.CenterX + side;
                        assignment.WorldY = anchor.CenterY + assignment.OffsetY;
                        assignment.SortingOrder = VenueSorting.PersonOrder(anchor.FootprintSortingOrder, 2);
                    }
                    else
                    {
                        assignment.AnchorKind = VenueStaffAnchorKind.Door;
                        assignment.WorldX = door.X;
                        assignment.WorldY = door.Y - 1f;
                        assignment.OffsetX = assignment.WorldX;
                        assignment.OffsetY = assignment.WorldY;
                        assignment.SortingOrder = VenueSorting.WalkingOrder(assignment.WorldY);
                    }
                    waiters++;
                    result.Add(assignment);
                }
                // Diğer roller görsel kalabalığa eklenmez (kapı/kasa sahnesi ayrı paketlerin konusu).
            }
            return result;
        }

        /// <summary>
        /// M13-QA-01: personel çapaları (bar yanı ±0,85, krupiye masa arkası +0,62) duvara bitişik eşyada
        /// oda dışına düşer. Oda dışındaki her personel, eşya/koltuk/kapı payı dışındaki en yakın boş oda
        /// hücresinin merkezine alınır (aynı hücreye iki personel konmaz). Oda içindekilere dokunulmaz.
        /// </summary>
        private static void ConfineStaffToRooms(List<VenueStaffAssignment> staff, List<VenueSeatSlot> slots, CrowdFloor floor)
        {
            if (staff == null || staff.Count == 0 || floor == null || floor.Rooms.Count == 0) return;

            var blocked = new HashSet<(int, int)>(floor.Occupied);
            foreach (VenueSeatSlot slot in slots)
                foreach (var seat in slot.SeatCells) blocked.Add(seat);
            IsoWorldPosition entrance = floor.Entrance;
            IsometricGridMath.WorldToGrid(entrance.X, entrance.Y, out float egx, out float egy);
            ReserveAround(blocked, (int)Math.Round(egx), (int)Math.Round(egy));

            // Önce oda içindekiler kendi hücrelerini tutar; sonra dışarıdakiler boş hücreye gider.
            var taken = new HashSet<(int, int)>();
            var outside = new List<VenueStaffAssignment>();
            foreach (VenueStaffAssignment a in staff)
            {
                if (IsInsideAnyRoom(floor.Rooms, a.WorldX, a.WorldY, out var cell)) taken.Add(cell);
                else outside.Add(a);
            }

            foreach (VenueStaffAssignment a in outside)
            {
                bool found = false;
                float bestDist = float.MaxValue;
                (int, int) best = (0, 0);
                IsoWorldPosition bestWorld = default(IsoWorldPosition);
                foreach (RoomLayout room in floor.Rooms)
                {
                    for (int x = 0; x < room.Width; x++)
                    {
                        for (int y = 0; y < room.Height; y++)
                        {
                            var cell = (room.GridX + x, room.GridY + y);
                            if (blocked.Contains(cell) || taken.Contains(cell)) continue;
                            IsoWorldPosition world = IsometricGridMath.GridCellCenterToWorld(cell.Item1, cell.Item2);
                            float dx = world.X - a.WorldX;
                            float dy = (world.Y - a.WorldY) * 2f;
                            float dist = dx * dx + dy * dy;
                            if (dist < bestDist - 0.00001f)
                            {
                                found = true;
                                bestDist = dist;
                                best = cell;
                                bestWorld = world;
                            }
                        }
                    }
                }
                if (!found) continue;
                taken.Add(best);
                float shiftX = bestWorld.X - a.WorldX;
                float shiftY = bestWorld.Y - a.WorldY;
                a.WorldX = bestWorld.X;
                a.WorldY = bestWorld.Y;
                a.OffsetX += shiftX;
                a.OffsetY += shiftY;
                a.SortingOrder = VenueSorting.WalkingOrder(a.WorldY);
            }
        }

        private static bool IsInsideAnyRoom(List<RoomLayout> rooms, float worldX, float worldY, out (int, int) cell)
        {
            // Hücre merkezi tamsayı koordinattadır (sınır -0,5/+0,5): hücre = yuvarlanmış ızgara koordinatı.
            IsometricGridMath.WorldToGrid(worldX, worldY, out float gx, out float gy);
            int cx = (int)Math.Floor(gx + 0.5f);
            int cy = (int)Math.Floor(gy + 0.5f);
            cell = (cx, cy);
            foreach (RoomLayout room in rooms)
            {
                if (cx >= room.GridX && cx < room.GridX + room.Width && cy >= room.GridY && cy < room.GridY + room.Height)
                    return true;
            }
            return false;
        }

        private static VenueStaffAssignment NewStaffAssignment(StaffMemberState member, string seedId)
        {
            var assignment = new VenueStaffAssignment();
            assignment.StaffId = member.StaffId ?? "";
            assignment.RoleKind = member.RoleKind;
            assignment.VariantIndex = PickStaffVariantIndex(seedId, member.RoleKind);
            assignment.SpriteKey = PickCrowdStaffSpriteKey(seedId, member.RoleKind, assignment.VariantIndex);
            return assignment;
        }

        private static string StaffSeed(StaffMemberState member)
        {
            if (member == null) return "";
            return !string.IsNullOrEmpty(member.StaffId) ? member.StaffId : (member.DisplayName ?? "");
        }

        private static StaffMemberState FindStaff(VenueNightSnapshot snapshot, string staffId)
        {
            if (snapshot == null || snapshot.WorkingStaff == null || string.IsNullOrEmpty(staffId)) return null;
            for (int i = 0; i < snapshot.WorkingStaff.Count; i++)
            {
                StaffMemberState member = snapshot.WorkingStaff[i];
                if (member != null && member.StaffId == staffId) return member;
            }
            return null;
        }

        // ---------------------------------------------------------------- ambient kalabalık (RP-1)

        // INT-VENUE: dekoratif kalabalıkta klon görünümü azaltan geniş misafir havuzu
        // (mevcut chr_customer_* + P11C/P12 gece mekânı pozları). Balina yalnız Tier3.
        private static readonly string[] GuestSpriteKeys =
        {
            "chr_customer_shopkeeper_01",
            "chr_customer_tourist_01",
            "chr_customer_gambler_01",
            "chr_customer_cheat_01",
            "chr_customer_undercover_01",
            "chr_guest_p11_stand_chips_01",
            "chr_guest_p11_react_win_01",
            "chr_guest_p11_react_lose_01",
            "chr_guest_p12_lean_01",
            "chr_guest_p12_cheer_01",
            "chr_guest_p12_sad_01"
        };

        public const string WhaleGuestSpriteKey = "chr_customer_whale_01";

        // FP-1b: ayakta duran misafir sprite'ları (oturur poz dönüşümü için).
        private static readonly string[] StandingGuestSpriteKeys =
        {
            "chr_customer_shopkeeper_01",
            "chr_customer_tourist_01",
            "chr_customer_gambler_01",
            "chr_customer_cheat_01",
            "chr_customer_undercover_01",
            "chr_guest_p11_stand_chips_01",
            "chr_guest_p11_react_win_01",
            "chr_guest_p11_react_lose_01"
        };

        /// <summary>Dekoratif misafir sprite anahtarı: deterministik havuz; balina yalnız Tier3.</summary>
        public static string PickAmbientGuestSpriteKey(int nightNumber, VenueTier tier, int index)
        {
            uint hash = StableHash("guest|" + nightNumber + "|" + VenueLayoutDefaults.NormalizeTier(tier) + "|" + index);
            if (VenueLayoutDefaults.NormalizeTier(tier) == VenueTier.Tier3 && hash % 6u == 0u)
                return WhaleGuestSpriteKey;
            return GuestSpriteKeys[(int)((hash / 6u) % (uint)GuestSpriteKeys.Length)];
        }

        /// <summary>FP-1b: sprite oturur pozda mı (açık zeminde havada oturma görünümü verir)?</summary>
        public static bool IsSeatedPoseSpriteKey(string spriteKey)
        {
            if (string.IsNullOrEmpty(spriteKey)) return false;
            switch (spriteKey)
            {
                case "chr_guest_p12_lean_01":
                case "chr_guest_p12_cheer_01":
                case "chr_guest_p12_sad_01":
                case SeatedToastSpriteKey:
                case SeatedLadySpriteKey:
                case SeatedGuestP12SpriteKey:
                case CustomerGamblerSitSpriteKey:
                case CustomerTouristSitSpriteKey:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// FP-1b: oturur pozdaki ambient sprite'ı ayakta karşılığına çevirir
        /// (yoksa deterministik ayakta havuza düşer); böylece açık zeminde
        /// havada oturan figür kalmaz.
        /// </summary>
        public static string StandingGuestSpriteKeyFor(string spriteKey, int nightNumber, VenueTier tier, int index)
        {
            if (!IsSeatedPoseSpriteKey(spriteKey)) return spriteKey;
            switch (spriteKey)
            {
                case CustomerGamblerSitSpriteKey: return "chr_customer_gambler_01";
                case CustomerTouristSitSpriteKey: return "chr_customer_tourist_01";
                case "chr_guest_p12_lean_01": return "chr_guest_p11_stand_chips_01";
                case "chr_guest_p12_cheer_01": return "chr_guest_p11_react_win_01";
                case "chr_guest_p12_sad_01": return "chr_guest_p11_react_lose_01";
                case SeatedToastSpriteKey: return "chr_guest_p11_stand_chips_01";
                case SeatedLadySpriteKey: return "chr_guest_p11_react_win_01";
                default:
                    VenueTier normalized = VenueLayoutDefaults.NormalizeTier(tier);
                    uint hash = StableHash("stand|" + nightNumber + "|" + (int)normalized + "|" + index);
                    return StandingGuestSpriteKeys[(int)(hash % (uint)StandingGuestSpriteKeys.Length)];
            }
        }

        /// <summary>Basamağa göre hedef toplam chibi (gerçek müşteri + personel + ambient).</summary>
        public static int AmbientTargetTotal(VenueTier tier)
        {
            switch (VenueLayoutDefaults.NormalizeTier(tier))
            {
                case VenueTier.Tier2: return 20;
                case VenueTier.Tier3: return 25;
                default: return 11;
            }
        }

        public static int AmbientMinimum(VenueTier tier)
        {
            switch (VenueLayoutDefaults.NormalizeTier(tier))
            {
                case VenueTier.Tier2: return 5;
                case VenueTier.Tier3: return 7;
                default: return 3;
            }
        }

        /// <summary>
        /// Gerçek müşteri/personel sayısına göre eklenecek dekoratif chibi sayısı:
        /// toplam hedefe tamamlar, tabanın altına düşmez (boş oda olmaz).
        /// </summary>
        public static int AmbientCountFor(VenueTier tier, int realCustomerCount, int realStaffCount)
        {
            int target = AmbientTargetTotal(tier);
            int minimum = AmbientMinimum(tier);
            int count = target - Math.Max(0, realCustomerCount) - Math.Max(0, realStaffCount);
            if (count < minimum) count = minimum;
            if (count > target) count = target;
            return count;
        }

        private sealed class CrowdFloor
        {
            public readonly List<RoomLayout> Rooms = new List<RoomLayout>();
            public readonly HashSet<(int, int)> Occupied = new HashSet<(int, int)>();
            // Eşya/yuva ayak izi kimliği; engel hücreleri ve varsayılan dekor burada yok.
            public readonly Dictionary<(int, int), int> Footprints = new Dictionary<(int, int), int>();
            public RoomLayout[] EffectiveRooms;
            public List<VenueWallRun> Walls;
            public List<VenueOpeningPlan> Openings;
            public IsoWorldPosition Entrance;
            private bool _startAtDoorThreshold;
            private VenueOpeningPlan _mainDoor;
            private readonly Dictionary<(int, int), (int x, int y)> _previous =
                new Dictionary<(int, int), (int, int)>();

            /// <summary>Sahip olunan zemin; eşya, engel ve duvar hücreleri hariç.</summary>
            public HashSet<(int, int)> FreeCells()
            {
                var free = new HashSet<(int, int)>();
                foreach (var room in Rooms)
                    for (int x = room.GridX; x < room.GridX + room.Width; x++)
                        for (int y = room.GridY; y < room.GridY + room.Height; y++)
                            free.Add((x, y));
                free.ExceptWith(Occupied);
                foreach (var wall in Walls)
                    for (int i = 0; i < wall.Length; i++)
                        free.Remove((wall.GridX + (wall.Left ? 0 : i), wall.GridY + (wall.Left ? i : 0)));
                return free;
            }

            /// <summary>
            /// TECH1-ROUTE-01: ana kapı hücresi ya da iç eşiği eşyayla kapalıysa (ya da
            /// eşik, eşyaların çoğuna ulaşmayan kapalı bir cebe açılıyorsa) kayda dokunmadan
            /// ana salonun çizili duvarındaki başka bir hücreye geçer. Aday sırası: tercih
            /// edilen kapı, sağ duvar (ortaya yakın), sol duvar. Puan: eşiğin açıldığı serbest
            /// bölgenin dokunduğu eşya sayısı, sonra bölge büyüklüğü; eşitlikte önceki aday
            /// kalır, yani bağlı bir salonda kapı yerinden oynamaz. Erişilebilir hücre yoksa
            /// kapı yerinde kalır ve ConnectSeats güvenli kuyruğa düşer.
            /// Çizim (VenueRoomRenderer) ve rota aynı listeyi kullanır.
            /// </summary>
            public void ResolveEntrance()
            {
                int index = Openings.FindIndex(o => o.Room == RoomKind.MainHall && o.Kind == VenueOpeningKind.Door);
                if (index < 0) return;
                VenueOpeningPlan preferred = Openings[index];
                RoomLayout hall = EffectiveRooms[preferred.RoomIndex];
                var free = FreeCells();
                var component = new Dictionary<(int, int), int>();
                var touched = new List<HashSet<int>>();
                var sizes = new List<int>();

                VenueOpeningPlan best = preferred;
                int bestTouched = -1, bestSize = 0;
                Consider(preferred);
                AddSide(false, hall.Width / 2);
                AddSide(true, hall.Height / 3);
                if (bestTouched < 0) return;
                Openings[index] = best;
                // Kapı sol duvara geçip pencereye denk gelirse pencere çizilmez.
                Openings.RemoveAll(o => o.Kind == VenueOpeningKind.Window && o.RoomIndex == best.RoomIndex
                    && o.Left == best.Left && o.CellX == best.CellX && o.CellY == best.CellY);

                void AddSide(bool left, int preferredIndex)
                {
                    var cells = new List<int>();
                    foreach (var wall in Walls)
                    {
                        if (wall.RoomIndex != preferred.RoomIndex || wall.Left != left) continue;
                        for (int i = 0; i < wall.Length; i++)
                            cells.Add(left ? wall.GridY + i - hall.GridY : wall.GridX + i - hall.GridX);
                    }
                    cells.Sort((a, b) =>
                    {
                        int byDistance = Math.Abs(a - preferredIndex).CompareTo(Math.Abs(b - preferredIndex));
                        return byDistance != 0 ? byDistance : a.CompareTo(b);
                    });
                    foreach (int cell in cells)
                    {
                        int x = left ? hall.GridX : hall.GridX + cell;
                        int y = left ? hall.GridY + cell : hall.GridY;
                        Consider(new VenueOpeningPlan
                        {
                            RoomIndex = preferred.RoomIndex, Room = preferred.Room, Kind = preferred.Kind,
                            Left = left, CellX = x, CellY = y, DiagonalSum = x + y
                        });
                    }
                }

                void Consider(VenueOpeningPlan door)
                {
                    var landing = (door.CellX + (door.Left ? 1 : 0), door.CellY + (door.Left ? 0 : 1));
                    if (Occupied.Contains((door.CellX, door.CellY)) || !free.Contains(landing)) return;
                    if (!component.TryGetValue(landing, out int id)) id = Label(landing);
                    int reach = touched[id].Count;
                    if (reach < bestTouched || (reach == bestTouched && sizes[id] <= bestSize)) return;
                    best = door;
                    bestTouched = reach;
                    bestSize = sizes[id];
                }

                int Label((int, int) start)
                {
                    int id = sizes.Count;
                    var reached = new HashSet<int>();
                    var queue = new Queue<(int x, int y)>();
                    component.Add(start, id);
                    queue.Enqueue(start);
                    int size = 0;
                    while (queue.Count > 0)
                    {
                        var cell = queue.Dequeue();
                        size++;
                        Visit((cell.x, cell.y + 1));
                        Visit((cell.x + 1, cell.y));
                        Visit((cell.x - 1, cell.y));
                        Visit((cell.x, cell.y - 1));
                    }
                    sizes.Add(size);
                    touched.Add(reached);
                    return id;

                    void Visit((int, int) next)
                    {
                        if (Footprints.TryGetValue(next, out int footprint)) reached.Add(footprint);
                        if (!free.Contains(next) || component.ContainsKey(next)) return;
                        component.Add(next, id);
                        queue.Enqueue(next);
                    }
                }
            }

            // Tek, sınırlı tarama. Yalnız ortak kenardan geçilir; köşeden engel kesilmez.
            public void ConnectSeats(List<VenueSeatSlot> slots, bool startAtDoorThreshold = false)
            {
                _startAtDoorThreshold = startAtDoorThreshold;
                if (!VenueLayoutDefaults.TryGetEntrance(Openings, out var opening)) return;
                _mainDoor = opening;
                var door = (opening.CellX, opening.CellY);
                Entrance = IsometricGridMath.GridCellCenterToWorld(opening.CellX, opening.CellY);
                if (Occupied.Contains(door)) return;
                var free = FreeCells();

                FloodFrom(door, free, _previous);

                // Önce aktif masalar. Oturma yayı için en yakın erişilebilir
                // hücreyi seç; aynı hücre ikinci bir masaya da verilemez.
                var taken = new HashSet<(int, int)> { door,
                    (opening.CellX + (opening.Left ? 1 : 0), opening.CellY + (opening.Left ? 0 : 1)) };
                foreach (var slot in slots)
                    if (slot.IsGame && slot.IsActiveGame) AssignSeats(slot, taken);
                foreach (var slot in slots)
                    if (slot.IsGame && !slot.IsActiveGame) AssignSeats(slot, taken);
            }

            private void AssignSeats(VenueSeatSlot slot, HashSet<(int, int)> taken)
            {
                RoomLayout room = Rooms.Find(r => r.Kind == slot.RoomKind);
                if (slot.GridX < 0 || slot.GridY < 0 || slot.GridX > room.Width - slot.WidthCells
                    || slot.GridY > room.Height - slot.HeightCells) return;
                int left = room.GridX + slot.GridX;
                int top = room.GridY + slot.GridY;
                var candidates = new List<(int x, int y)>();
                for (int x = left - 2; x <= left + slot.WidthCells + 1; x++)
                {
                    for (int y = top - 2; y <= top + slot.HeightCells + 1; y++)
                    {
                        if (x < room.GridX || y < room.GridY || x >= room.GridX + room.Width
                            || y >= room.GridY + room.Height) continue;
                        // İkinci sıradaki koltuk ile masa arasında erişilemeyen
                        // hücre varsa masa bir engelin arkasındadır.
                        int nearX = Math.Max(left - 1, Math.Min(left + slot.WidthCells, x));
                        int nearY = Math.Max(top - 1, Math.Min(top + slot.HeightCells, y));
                        if (_previous.ContainsKey((nearX, nearY)) && _previous.ContainsKey((x, y))
                            && !taken.Contains((x, y))) candidates.Add((x, y));
                    }
                }
                while (slot.SeatCells.Count < slot.Capacity && candidates.Count > 0)
                {
                    var offset = SeatOffset(slot.SeatCells.Count, slot);
                    int best = 0;
                    float closest = float.MaxValue;
                    for (int i = 0; i < candidates.Count; i++)
                    {
                        var cell = candidates[i];
                        var center = IsometricGridMath.GridCellCenterToWorld(cell.x, cell.y);
                        float dx = center.X - slot.CenterX - offset[0];
                        float dy = center.Y - slot.CenterY - offset[1];
                        float distance = dx * dx + dy * dy;
                        if (distance >= closest) continue;
                        closest = distance;
                        best = i;
                    }
                    slot.SeatCells.Add(candidates[best]);
                    taken.Add(candidates[best]);
                    candidates.RemoveAt(best);
                }
            }

            public IsoWorldPosition[] RouteTo((int x, int y) cell)
            {
                var points = new List<IsoWorldPosition>();
                while (true)
                {
                    points.Add(IsometricGridMath.GridCellCenterToWorld(cell.x, cell.y));
                    var previous = _previous[cell];
                    if (previous == cell) break;
                    cell = previous;
                }
                points.Reverse();
                if (_startAtDoorThreshold)
                    points.Insert(0, OpeningThreshold(_mainDoor));
                return points.ToArray();
            }
        }

        /// <summary>
        /// Başlangıçtan serbest hücrelere genişlik öncelikli tarama; yalnız ortak
        /// kenardan geçer. <paramref name="previous"/> her hücrenin öncülünü tutar,
        /// gezilen hücreler <paramref name="free"/> kümesinden düşer.
        /// </summary>
        internal static void FloodFrom((int x, int y) start, HashSet<(int, int)> free,
            Dictionary<(int, int), (int x, int y)> previous)
        {
            var queue = new Queue<(int x, int y)>();
            queue.Enqueue(start);
            previous.Add(start, start);
            free.Remove(start);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                Visit((cell.x, cell.y + 1));
                Visit((cell.x + 1, cell.y));
                Visit((cell.x - 1, cell.y));
                Visit((cell.x, cell.y - 1));

                void Visit((int, int) next)
                {
                    if (!free.Remove(next)) return;
                    previous.Add(next, cell);
                    queue.Enqueue(next);
                }
            }
        }

        /// <summary>M13-QA-09: ambient gezinmenin yol ızgarası (BuildAmbientWanderTargets ile aynı zemin).</summary>
        public static VenueWalkGrid BuildAmbientWalkGrid(VenueNightSnapshot snapshot, VenueTier tier)
        {
            var floor = BuildFloorGeometry(snapshot?.Venue, VenueLayoutDefaults.NormalizeTier(tier),
                BuildSlots(snapshot));
            return new VenueWalkGrid(floor.FreeCells());
        }

        /// <summary>Çıkışta ardışık iki müşterinin kapıya kalan yolu arasındaki en küçük fark (wu).</summary>
        public const float ExitSpacing = 0.85f;

        /// <summary>Rotanın koltuktan kapıya yürünen dünya uzunluğu.</summary>
        public static float RouteLength(IsoWorldPosition[] route)
        {
            float length = 0f;
            if (route == null) return length;
            for (int i = 1; i < route.Length; i++)
            {
                float dx = route[i].X - route[i - 1].X;
                float dy = route[i].Y - route[i - 1].Y;
                length += (float)Math.Sqrt(dx * dx + dy * dy);
            }
            return length;
        }

        /// <summary>
        /// TECH1-ROUTE-02: rotalar kapıdan çıkan tek bir öncül ağacındadır, gece sonunda
        /// herkes aynı karede kalkarsa eşit uzunluktaki iki müşteri ortak koridorda üst
        /// üste yürür. Kapıya kalan yola göre sıralanır; ardışık iki müşterinin kalan yolu
        /// yürürken en az <paramref name="spacing"/> farklı kalacak kadar bekleme verilir.
        /// Kalan yolu zaten yeterince farklı olan müşteri beklemez.
        /// </summary>
        public static float[] ExitDelays(IList<float> remainingDistances, float speed, float spacing)
        {
            int count = remainingDistances != null ? remainingDistances.Count : 0;
            var delays = new float[count];
            if (count < 2 || speed <= 0f) return delays;
            var order = new int[count];
            for (int i = 0; i < count; i++) order[i] = i;
            Array.Sort(order, (a, b) =>
            {
                int byDistance = remainingDistances[a].CompareTo(remainingDistances[b]);
                return byDistance != 0 ? byDistance : a.CompareTo(b);
            });
            for (int k = 1; k < count; k++)
            {
                int previous = order[k - 1];
                int current = order[k];
                float gap = remainingDistances[current] - remainingDistances[previous];
                delays[current] = Math.Max(0f, delays[previous] + (spacing - gap) / speed);
            }
            return delays;
        }

        /// <summary>
        /// Kapı açıklığının eşik (taban orta) noktası: duvar kenar ortası; GridKit kapı pivotu ve
        /// Renderer.EdgePoint(0.5) ile aynı. Rota bu noktadan başlar, duvarın dışına taşmaz.
        /// </summary>
        public static IsoWorldPosition OpeningThreshold(VenueOpeningPlan opening)
        {
            IsoWorldPosition center = IsometricGridMath.GridCellCenterToWorld(opening.CellX, opening.CellY);
            return new IsoWorldPosition(center.X + (opening.Left ? -DoorThresholdOffsetX : DoorThresholdOffsetX),
                center.Y + DoorThresholdOffsetY);
        }

        /// <summary>
        /// TECH1-ROUTE-01: mekânın çizilen açıklıkları. Ana kapı, müşteri rotasıyla
        /// aynı kurala göre (kapalı kapı/eşikte erişilebilir duvar hücresi) seçilir;
        /// VenueRoomRenderer bu listeyi çizer, BuildPlan aynı kapıdan rota kurar.
        /// </summary>
        public static List<VenueOpeningPlan> BuildOpenings(VenueInstanceState venue, VenueTier tier)
        {
            return BuildFloorGeometry(venue, tier, null).Openings;
        }

        private static CrowdFloor BuildFloor(VenueNightSnapshot snapshot, VenueTier tier, List<VenueSeatSlot> slots,
            bool startAtDoorThreshold = false)
        {
            var floor = BuildFloorGeometry(snapshot?.Venue, tier, slots);
            floor.ConnectSeats(slots, startAtDoorThreshold);
            return floor;
        }

        private static CrowdFloor BuildFloorGeometry(VenueInstanceState venue, VenueTier tier,
            List<VenueSeatSlot> legacySlots)
        {
            var floor = new CrowdFloor();
            VenueLayout layout = VenueLayoutDefaults.GetLayout(tier);
            var occupied = floor.Occupied;
            var effectiveRooms = (RoomLayout[])layout.Rooms.Clone();
            var ownedFlags = new bool[effectiveRooms.Length];
            var owned = venue?.Rooms;
            int footprintId = 0;
            for (int i = 0; i < effectiveRooms.Length; i++)
            {
                RoomLayout room = effectiveRooms[i];
                RoomInstanceState state = owned?.Find(r => r != null && VenueLayoutDefaults.ResolveRoomKind(r) == room.Kind);
                if (state == null)
                {
                    // Oda bilgisi taşımayan tek salon snapshot'ında yuvalar ana salona aittir.
                    if (venue == null && room.Kind == RoomKind.MainHall)
                    {
                        ownedFlags[i] = true;
                        floor.Rooms.Add(room);
                        if (legacySlots != null)
                            foreach (var slot in legacySlots)
                                Block(room, slot.GridX, slot.GridY, slot.WidthCells, slot.HeightCells, footprintId++);
                    }
                    continue;
                }

                // VenueRoomRenderer ile aynı oda ölçüleri ve dış duvarlar.
                room.Width = Math.Max(1, Math.Min(state.GridWidth, room.Width));
                room.Height = Math.Max(1, Math.Min(state.GridHeight, room.Height));
                effectiveRooms[i] = room;
                floor.Rooms.Add(room);
                ownedFlags[i] = true;
                if (state.Placements != null)
                {
                    foreach (ItemPlacementState item in state.Placements)
                    {
                        if (item == null) continue;
                        Block(room, item.GridX, item.GridY, item.WidthCells, item.HeightCells, footprintId++);
                    }
                }
                if (tier == VenueTier.Tier3 && Tier3DecorPreviewRules.ShouldShowDefaultDecor(true, state.Placements?.Count ?? 0))
                    foreach (var decor in VenueLayoutDefaults.Tier3DefaultDecorFor(room.Kind))
                        Block(room, decor.GridX, decor.GridY, decor.WidthCells, decor.HeightCells, -1);
                foreach (var decor in VenueDecorPlanner.DecorFor(tier, room.Kind))
                    if (VenueDecorPlanner.FitsRoom(decor, room.Width, room.Height))
                        Block(room, decor.GridX, decor.GridY, decor.WidthCells, decor.HeightCells, -1);
                if (state.BlockedCells != null)
                {
                    foreach (GridCellState cell in state.BlockedCells)
                        if (cell != null) occupied.Add((room.GridX + cell.X, room.GridY + cell.Y));
                }
            }

            floor.EffectiveRooms = effectiveRooms;
            floor.Walls = VenueWallPlanner.BuildWallRuns(effectiveRooms, ownedFlags);
            floor.Openings = VenueWallPlanner.BuildOpenings(effectiveRooms, floor.Walls);
            floor.ResolveEntrance();
            return floor;

            void Block(RoomLayout room, int x, int y, int width, int height, int id)
            {
                for (int dx = 0; dx < Math.Min(room.Width, Math.Max(1, width)); dx++)
                    for (int dy = 0; dy < Math.Min(room.Height, Math.Max(1, height)); dy++)
                    {
                        var cell = (room.GridX + x + dx, room.GridY + y + dy);
                        occupied.Add(cell);
                        if (id >= 0) floor.Footprints[cell] = id;
                    }
            }
        }

        /// <summary>
        /// VEN-M-01: sayı yalnızca listenin sonunu keser. Gece, yerleşim ve sıra
        /// değişmedikçe her figür aynı kimlik, poz ve iç hücreyi korur.
        /// </summary>
        public static List<VenueAmbientAssignment> BuildAmbientAssignments(
            VenueNightSnapshot snapshot, VenueTier tier, int nightNumber, int count)
        {
            var result = new List<VenueAmbientAssignment>();
            if (count <= 0) return result;
            var slots = BuildSlots(snapshot);
            var floor = BuildFloor(snapshot, tier, slots);
            var rooms = floor.Rooms;
            var occupied = floor.Occupied;
            foreach (VenueOpeningPlan opening in floor.Openings)
            {
                if (opening.Kind != VenueOpeningKind.Window)
                    ReserveAround(occupied, opening.CellX, opening.CellY);
            }
            // Henüz müşteri gelmemiş koltukları da baştan ayır.
            foreach (var slot in slots)
                foreach (var seat in slot.SeatCells) ReserveAround(occupied, seat.x, seat.y);

            AddRole(RoomKind.Bar, StaffRoleKind.Bartender);
            AddRole(RoomKind.Bar, StaffRoleKind.Waiter);
            AddRole(RoomKind.Stage, StaffRoleKind.Artist);
            // PT19-04: MainHall güvenlik figürü kaldırıldı; gerçek personel BuildPlan/SpawnStaff'tan çizilir.
            // Rol bulunamazsa (yalnız MainHall) AddRole sessizce döner, kalan sayı misafirle dolar.

            // Raf önünü personele, perde arkasını dekora bırak.
            foreach (var room in rooms)
                foreach (var decor in VenueDecorPlanner.DecorFor(tier, room.Kind))
                {
                    if (!VenueDecorPlanner.FitsRoom(decor, room.Width, room.Height)) continue;
                    if (decor.SpriteKey == VenueDecorPlanner.BarShelfSpriteKey)
                        for (int x = decor.GridX - 1; x <= decor.GridX + decor.WidthCells; x++)
                            occupied.Add((room.GridX + x, room.GridY + decor.GridY + 1));
                    if (decor.SpriteKey == VenueDecorPlanner.StagePodiumSpriteKey)
                        for (int x = 2; x <= 5; x++)
                            occupied.Add((room.GridX + x, room.GridY + 2));
                }

            // Her turda dolu odaları atla. Güvenli hücre kalmazsa hedefin altında kal.
            while (result.Count < count)
            {
                int before = result.Count;
                foreach (RoomLayout room in rooms)
                {
                    if (result.Count == count) break;
                    var guest = PickAmbientCell(room, nightNumber, result.Count, occupied);
                    if (guest == null) continue;
                    // FP-1b: oturur pozdaki P12 sprite'ları açık zeminde havada oturmasın; ayakta karşılığa geç.
                    guest.SpriteKey = StandingGuestSpriteKeyFor(
                        PickAmbientGuestSpriteKey(nightNumber, tier, result.Count), nightNumber, tier, result.Count);
                    result.Add(guest);
                }
                if (before == result.Count) break;
            }
            return result;

            void AddRole(RoomKind kind, StaffRoleKind role)
            {
                if (result.Count >= count) return;
                foreach (RoomLayout room in rooms)
                {
                    if (room.Kind != kind) continue;
                    var staff = PickAmbientCell(room, nightNumber, result.Count, occupied, role);
                    if (staff == null) return;
                    staff.IsStaff = true;
                    staff.RoleKind = role;
                    staff.SpriteKey = PickAmbientStaffSpriteKey(role, StableHash("amb|" + nightNumber + "|" + kind + "|" + role));
                    result.Add(staff);
                    return;
                }
            }
        }

        /// <summary>Rol personeli için sabit görünür çapa (raf/podyum önü).</summary>
        private static bool TryPreferredRoleCell(RoomKind kind, StaffRoleKind role, out int cellX, out int cellY)
        {
            cellX = 0;
            cellY = 0;
            if (kind == RoomKind.Bar && role == StaffRoleKind.Bartender) { cellX = 2; cellY = 1; return true; }
            if (kind == RoomKind.Bar && role == StaffRoleKind.Waiter) { cellX = 4; cellY = 1; return true; }
            if (kind == RoomKind.Stage && role == StaffRoleKind.Artist) { cellX = 3; cellY = 4; return true; }
            return false;
        }

        private static void ReserveAround(HashSet<(int, int)> occupied, int x, int y)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    occupied.Add((x + dx, y + dy));
        }

        private static VenueAmbientAssignment PickAmbientCell(RoomLayout room, int night, int index,
            HashSet<(int, int)> occupied, StaffRoleKind? role = null)
        {
            int width = room.Width - 2;
            int height = room.Height - 2;
            if (width <= 0 || height <= 0) return null;
            uint hash = StableHash("cell|" + night + "|" + index + "|" + room.Kind);
            int size = width * height;
            int first = (int)(hash % (uint)size);
            bool preferred = false;
            if (role.HasValue && TryPreferredRoleCell(room.Kind, role.Value, out int px, out int py)
                && px >= 1 && py >= 1 && px <= width && py <= height)
            {
                preferred = true;
                first = (py - 1) * width + px - 1;
            }
            int bestX = 0, bestY = 0, fewestNeighbours = int.MaxValue;
            for (int offset = 0; offset < size; offset++)
            {
                int cell = (first + offset) % size;
                int x = room.GridX + 1 + cell % width;
                int y = room.GridY + 1 + cell / width;
                if (occupied.Contains((x, y))) continue;
                if (room.Kind == RoomKind.Stage && y < room.GridY + 2) continue;
                if (preferred && offset == 0)
                {
                    bestX = x;
                    bestY = y;
                    fewestNeighbours = 0;
                    break;
                }
                // Yakın komşusu az olan hücreyi tercih et, eşitlikte gece sırası belirlesin.
                int neighbours = 0;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if (occupied.Contains((x + dx, y + dy))) neighbours++;
                if (neighbours >= fewestNeighbours) continue;
                bestX = x;
                bestY = y;
                fewestNeighbours = neighbours;
                if (neighbours == 0) break;
            }
            if (fewestNeighbours == int.MaxValue) return null;
            if (role.HasValue) occupied.Add((bestX, bestY));
            else ReserveAround(occupied, bestX, bestY);
            IsoWorldPosition world = IsometricGridMath.GridCellCenterToWorld(bestX, bestY);
            return new VenueAmbientAssignment
            {
                Key = "amb_" + index,
                RoomKind = room.Kind,
                WorldX = world.X,
                WorldY = world.Y,
                SortingOrder = VenueSorting.PersonOrder(IsometricGridMath.GetSortingOrder(bestX, bestY), 1),
                FaceLeft = (hash & 0x80000000u) != 0
            };
        }

        /// <summary>
        /// FP-1b: ambient misafirlerin yürüyebileceği boş oda hücreleri (saf,
        /// deterministik). #171 CrowdFloor zeminini kullanır: oda sınırları
        /// içinde kalır; eşya/dekor/çöp/açıklık/duvar hücrelerini dışlar;
        /// eşyaya komşu hücreleri NearItem olarak işaretler. Dönen
        /// WorldX/WorldY oda köküne göredir (BuildAmbientAssignments ile aynı uzay).
        /// </summary>
        public static List<VenueWanderTarget> BuildAmbientWanderTargets(
            VenueNightSnapshot snapshot, VenueTier tier)
        {
            VenueTier normalized = VenueLayoutDefaults.NormalizeTier(tier);
            var slots = BuildSlots(snapshot);
            var floor = BuildFloor(snapshot, normalized, slots);
            foreach (VenueOpeningPlan opening in floor.Openings)
            {
                if (opening.Kind != VenueOpeningKind.Window)
                    ReserveAround(floor.Occupied, opening.CellX, opening.CellY);
            }
            foreach (var slot in slots)
                foreach (var seat in slot.SeatCells) ReserveAround(floor.Occupied, seat.x, seat.y);
            HashSet<(int, int)> free = floor.FreeCells();
            var rooms = new List<RoomLayout>(floor.Rooms);
            rooms.Sort(delegate(RoomLayout a, RoomLayout b)
            {
                if (a.Kind == RoomKind.MainHall) return b.Kind == RoomKind.MainHall ? 0 : -1;
                if (b.Kind == RoomKind.MainHall) return 1;
                return a.Kind.CompareTo(b.Kind);
            });
            var result = new List<VenueWanderTarget>();
            for (int r = 0; r < rooms.Count; r++)
            {
                RoomLayout roomLayout = rooms[r];
                RoomKind kind = roomLayout.Kind;
                for (int y = 0; y < roomLayout.Height; y++)
                {
                    for (int x = 0; x < roomLayout.Width; x++)
                    {
                        int gx = roomLayout.GridX + x;
                        int gy = roomLayout.GridY + y;
                        if (!free.Contains((gx, gy))) continue;
                        IsoWorldPosition world = IsometricGridMath.RoomCellCenterToWorld(
                            roomLayout.GridX, roomLayout.GridY, x, y);
                        uint jitter = StableHash("wander|" + normalized + "|" + kind + "|" + x + "|" + y);
                        float jx = (((jitter % 1000u) / 1000f) - 0.5f) * 0.24f;
                        float jy = ((((jitter / 1000u) % 1000u) / 1000f) - 0.5f) * 0.10f;
                        var target = new VenueWanderTarget();
                        target.RoomKind = kind;
                        target.CellX = x;
                        target.CellY = y;
                        target.WorldX = world.X + jx;
                        target.WorldY = world.Y + jy;
                        target.NearItem = IsAdjacentToItemFootprint(floor.Footprints, gx, gy);
                        target.SortingOrder = VenueSorting.PersonOrder(
                            IsometricGridMath.GetSortingOrder(gx, gy), 1);
                        result.Add(target);
                    }
                }
            }
            return result;
        }

        private static bool IsAdjacentToItemFootprint(Dictionary<(int, int), int> footprints,
            int gridX, int gridY)
        {
            if (footprints == null) return false;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int footprint;
                    if (footprints.TryGetValue((gridX + dx, gridY + dy), out footprint) && footprint >= 0)
                        return true;
                }
            }
            return false;
        }

        private static string PickAmbientStaffSpriteKey(StaffRoleKind role, uint hash)
        {
            int variants = StaffVariantCount(role);
            int variant = variants <= 1 ? 1 : (int)(hash % (uint)variants) + 1;
            return PickCrowdStaffSpriteKey(hash.ToString() + "|" + role, role, variant);
        }
    }
}
