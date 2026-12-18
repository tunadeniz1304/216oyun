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
    /// çevrilir. Yol bulma yoktur (MASTER): müşteri kapıdan boş koltuğa kayar.
    /// Aynı girdiler her zaman aynı planı üretir (string.GetHashCode kullanılmaz).
    /// </summary>
    public static class VenueCrowdPlanner
    {
        /// <summary>Kapı ofseti (eski sabit; artık tier ayak izine göre EntranceWorldPosition kullanılır).</summary>
        public const float DoorOffsetX = -1f;
        public const float DoorOffsetY = -3f;

        /// <summary>Verilen basamakta müşteri/personel kapısı (ana salon ön-kenar hücresi).</summary>
        public static IsoWorldPosition DoorPositionFor(VenueTier tier)
        {
            return VenueLayoutDefaults.EntranceWorldPosition(VenueLayoutDefaults.GetLayout(tier));
        }

        private static readonly float[] SeatOffsetX =
        {
            0f, -0.72f, 0.72f, -1.12f, 1.12f, 0f, -0.45f, 0.45f
        };

        private static readonly float[] SeatOffsetY =
        {
            -0.62f, -0.38f, -0.38f, -0.05f, -0.05f, -0.98f, -0.88f, -0.88f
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

        public static VenueCrowdPlan BuildPlan(VenueNightSnapshot snapshot, int desiredCustomers, int nightNumber, bool nightOpen)
        {
            var plan = new VenueCrowdPlan();
            IsoWorldPosition door = EntryPoint(snapshot);
            plan.DoorX = door.X;
            plan.DoorY = door.Y;
            plan.Slots = BuildSlots(snapshot);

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
            plan.VisibleCustomerCount = visible;
            plan.QueuedCustomerCount = Math.Max(0, desired - visible);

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
                        if (taken < plan.Slots[candidate].Capacity)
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
                    float[] offset = SeatOffset(seatIndex, slot);
                    assignment.SeatOffsetX = offset[0];
                    assignment.SeatOffsetY = offset[1];
                    assignment.SeatWorldX = slot.CenterX + offset[0];
                    assignment.SeatWorldY = slot.CenterY + offset[1];
                    assignment.SortingOrder = VenueSorting.PersonOrder(slot.FootprintSortingOrder, 3);
                    plan.Customers.Add(assignment);
                }
            }

            plan.Staff = BuildStaffAssignments(snapshot, plan.Slots);
            plan.TableStatuses = BuildTableStatuses(plan.Slots, nightOpen);
            return plan;
        }

        private static IsoWorldPosition EntryPoint(VenueNightSnapshot snapshot)
        {
            if (snapshot == null || snapshot.Venue == null)
            {
                return DoorPositionFor(VenueTier.Tier1);
            }
            VenueLayout layout = VenueLayoutDefaults.GetLayout(snapshot.Tier);
            IsoWorldPosition entrance = VenueLayoutDefaults.EntranceWorldPosition(layout);
            return entrance;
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
            // Bilinmeyen/oda dışı yerleşim: ana salon (0,0) kabul edilir (eski testler).
            if (layout.TryGetRoom(RoomKind.MainHall, out roomLayout))
            {
                roomLayout.GridX = 0;
                roomLayout.GridY = 0;
            }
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
                info.WorldY = slot.CenterY + 0.95f;
                info.SortingOrder = VenueSorting.BalloonOrder(VenueSorting.ItemOrder(slot.FootprintSortingOrder));
                result.Add(info);
            }
            return result;
        }

        private static List<VenueStaffAssignment> BuildStaffAssignments(VenueNightSnapshot snapshot, List<VenueSeatSlot> slots)
        {
            var result = new List<VenueStaffAssignment>();
            if (snapshot == null || snapshot.WorkingStaff == null) return result;

            VenueSeatSlot barSlot = null;
            VenueSeatSlot firstActiveSlot = null;
            IsoWorldPosition entrance = EntryPoint(snapshot);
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
                dealerAssignment.OffsetY = 0.62f;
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
                    dealerAssignment.OffsetY = 0.62f;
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
                        float side = bartenders % 2 == 0 ? 0.85f : -0.85f;
                        assignment.OffsetX = side;
                        assignment.OffsetY = 0.25f;
                        assignment.WorldX = barSlot.CenterX + side;
                        assignment.WorldY = barSlot.CenterY + 0.25f;
                        assignment.SortingOrder = VenueSorting.PersonOrder(barSlot.FootprintSortingOrder, 1);
                    }
                    else
                    {
                        assignment.AnchorKind = VenueStaffAnchorKind.Door;
                        assignment.WorldX = entrance.X + 0.9f;
                        assignment.WorldY = entrance.Y;
                        assignment.OffsetX = assignment.WorldX;
                        assignment.OffsetY = assignment.WorldY;
                        assignment.SortingOrder = VenueSorting.PersonOrder(0, 30);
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
                        float side = waiters % 2 == 0 ? -0.85f : 0.85f;
                        assignment.OffsetX = side;
                        assignment.OffsetY = barSlot != null ? 0.25f : -1.05f;
                        assignment.WorldX = anchor.CenterX + side;
                        assignment.WorldY = anchor.CenterY + assignment.OffsetY;
                        assignment.SortingOrder = VenueSorting.PersonOrder(anchor.FootprintSortingOrder, 2);
                    }
                    else
                    {
                        assignment.AnchorKind = VenueStaffAnchorKind.Door;
                        assignment.WorldX = entrance.X + 1.4f;
                        assignment.WorldY = entrance.Y - 0.3f;
                        assignment.OffsetX = assignment.WorldX;
                        assignment.OffsetY = assignment.WorldY;
                        assignment.SortingOrder = VenueSorting.PersonOrder(0, 31);
                    }
                    waiters++;
                    result.Add(assignment);
                }
                // Diğer roller görsel kalabalığa eklenmez (kapı/kasa sahnesi ayrı paketlerin konusu).
            }
            return result;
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

        private sealed class AmbientCellContext
        {
            public List<RoomKind> Rooms = new List<RoomKind>();
            public HashSet<string> Occupied = new HashSet<string>();
            public HashSet<string> HardOccupied = new HashSet<string>();
            public HashSet<string> ItemCells = new HashSet<string>();
            public Dictionary<RoomKind, int> PlacementCounts = new Dictionary<RoomKind, int>();
            public HashSet<string> WallAdjacent = new HashSet<string>();
        }

        // RP-1 yerleşim kurallarının ortak özeti: sahip olunan odalar, eşya/dekor/çöp
        // dolu hücreler ve duvar kaidesi hücreleri. Hem ambient yerleşimi hem FP-1b
        // gezinme hedefleri aynı kuralları kullanır (eşyanın üstüne gidilmez).
        private static AmbientCellContext BuildAmbientCellContext(
            VenueNightSnapshot snapshot, VenueTier normalized, VenueLayout layout)
        {
            var ctx = new AmbientCellContext();
            if (snapshot != null && snapshot.Venue != null && snapshot.Venue.Rooms != null)
            {
                for (int r = 0; r < snapshot.Venue.Rooms.Count; r++)
                {
                    RoomInstanceState room = snapshot.Venue.Rooms[r];
                    if (room == null) continue;
                    RoomKind kind = VenueLayoutDefaults.ResolveRoomKind(room);
                    if (kind == RoomKind.None || ctx.Rooms.Contains(kind)) continue;
                    RoomLayout layoutRoom;
                    if (!layout.TryGetRoom(kind, out layoutRoom)) continue;
                    ctx.Rooms.Add(kind);
                    ctx.PlacementCounts[kind] = room.Placements != null ? room.Placements.Count : 0;
                    if (room.Placements != null)
                    {
                        for (int p = 0; p < room.Placements.Count; p++)
                        {
                            ItemPlacementState placement = room.Placements[p];
                            if (placement == null) continue;
                            int w = Math.Max(1, placement.WidthCells);
                            int h = Math.Max(1, placement.HeightCells);
                            for (int dx = 0; dx < w; dx++)
                                for (int dy = 0; dy < h; dy++)
                                {
                                    string pk = kind + "|" + (placement.GridX + dx) + "|" + (placement.GridY + dy);
                                    ctx.Occupied.Add(pk);
                                    ctx.HardOccupied.Add(pk);
                                    ctx.ItemCells.Add(pk);
                                }
                        }
                    }
                    if (room.BlockedCells != null)
                    {
                        for (int b = 0; b < room.BlockedCells.Count; b++)
                        {
                            GridCellState cell = room.BlockedCells[b];
                            if (cell != null)
                            {
                                string ck = kind + "|" + cell.X + "|" + cell.Y;
                                ctx.Occupied.Add(ck);
                                ctx.HardOccupied.Add(ck);
                            }
                        }
                    }
                }
            }
            if (ctx.Rooms.Count == 0)
            {
                // Snapshot'ta mekan yoksa bile ana salon tabanı kullanılır.
                ctx.Rooms.Add(RoomKind.MainHall);
            }
            // Görsel çakışma önleme: Tier3 varsayılan dekor önizlemesi (podyum,
            // bar tezgahı/tabure, VIP masa, avize) ve P11C arka plan dekoru
            // (bar rafı, sahne podyumu) gerçek yerleşim sayılmadığından konuk
            // hücresi seçiminde dolu sayılır. Ayrıca raf/perde çevresi (komşu
            // hücreler) boş bırakılır: konuk rafın veya podyum perdesinin arkasında
            // yarım görünmez (C6 kuralı tüm tier'lara genişletildi).
            for (int r = 0; r < ctx.Rooms.Count; r++)
            {
                RoomKind kind = ctx.Rooms[r];
                RoomLayout roomLayout;
                layout.TryGetRoom(kind, out roomLayout);
                int placed = ctx.PlacementCounts.ContainsKey(kind) ? ctx.PlacementCounts[kind] : 0;
                if (normalized == VenueTier.Tier3 && Tier3DecorPreviewRules.ShouldShowDefaultDecor(placed > 0, placed))
                {
                    List<Tier3DecorSpec> defaultDecor = VenueLayoutDefaults.Tier3DefaultDecorFor(kind);
                    for (int d = 0; d < defaultDecor.Count; d++)
                    {
                        Tier3DecorSpec spec = defaultDecor[d];
                        int w = Math.Max(1, spec.WidthCells);
                        int h = Math.Max(1, spec.HeightCells);
                        for (int dx = 0; dx < w; dx++)
                            for (int dy = 0; dy < h; dy++)
                            {
                                string dk = kind + "|" + (spec.GridX + dx) + "|" + (spec.GridY + dy);
                                ctx.Occupied.Add(dk);
                                ctx.HardOccupied.Add(dk);
                            }
                    }
                }
                List<VenueBackdropDecorSpec> backdrop = VenueDecorPlanner.DecorFor(normalized, kind);
                for (int d = 0; d < backdrop.Count; d++)
                {
                    VenueBackdropDecorSpec spec = backdrop[d];
                    int w = Math.Max(1, spec.WidthCells);
                    int h = Math.Max(1, spec.HeightCells);
                    for (int dx = 0; dx < w; dx++)
                        for (int dy = 0; dy < h; dy++)
                        {
                            string bk = kind + "|" + (spec.GridX + dx) + "|" + (spec.GridY + dy);
                            ctx.Occupied.Add(bk);
                            ctx.HardOccupied.Add(bk);
                        }
                    if (spec.SpriteKey == VenueDecorPlanner.BarShelfSpriteKey && roomLayout.Width > 0)
                    {
                        // Raf sırası (y=0) ve rafın hemen önü (x=1..4, y=1): barmen/konuk
                        // rafın arkasında veya sol kenarında yarım kalmasın.
                        for (int x = 0; x < roomLayout.Width; x++) ctx.Occupied.Add(kind + "|" + x + "|" + spec.GridY);
                        int yFront = spec.GridY + 1;
                        if (yFront < roomLayout.Height)
                        {
                            for (int x = Math.Max(0, spec.GridX - 1);
                                 x <= Math.Min(roomLayout.Width - 1, spec.GridX + spec.WidthCells); x++)
                                ctx.Occupied.Add(kind + "|" + x + "|" + yFront);
                        }
                    }
                    if (spec.SpriteKey == VenueDecorPlanner.StagePodiumSpriteKey && roomLayout.Width > 0)
                    {
                        // Podyum perdesi arkası (y=0..1 tüm sıra) ve podyum ön kenarı (x=2..5, y=2):
                        // konuk perdenin arkasında yarım görünmez, podyum hücrelerine binmez.
                        for (int x = 0; x < roomLayout.Width; x++)
                        {
                            ctx.Occupied.Add(kind + "|" + x + "|0");
                            ctx.Occupied.Add(kind + "|" + x + "|1");
                        }
                        for (int x = 2; x <= Math.Min(5, roomLayout.Width - 1); x++)
                            ctx.Occupied.Add(kind + "|" + x + "|2");
                    }
                }
            }
            // Duvar hücrelerine (x=0 sol duvar / y=0 sağ duvar sırası) hiçbir konuk
            // seçilmez: konuk duvar kaidesine oturmaz, duvarın arkasında/üstünde kalmaz.
            ctx.WallAdjacent = BuildWallAdjacentCells(layout);
            return ctx;
        }

        /// <summary>
        /// Deterministik dekoratif kalabalık: sahip olunan odaların boş
        /// hücrelerine (öncelikle kenar/köşe) yerleştirilir; olay/ekonomi
        /// etkisi yoktur. Aynı (snapshot, gece, sayı) her zaman aynı sonucu verir.
        /// </summary>
        public static List<VenueAmbientAssignment> BuildAmbientAssignments(
            VenueNightSnapshot snapshot, VenueTier tier, int nightNumber, int count)
        {
            var result = new List<VenueAmbientAssignment>();
            if (count <= 0) return result;
            VenueTier normalized = VenueLayoutDefaults.NormalizeTier(tier);
            VenueLayout layout = VenueLayoutDefaults.GetLayout(normalized);
            AmbientCellContext ctx = BuildAmbientCellContext(snapshot, normalized, layout);
            List<RoomKind> rooms = ctx.Rooms;
            HashSet<string> occupied = ctx.Occupied;
            HashSet<string> hardOccupied = ctx.HardOccupied;
            HashSet<string> wallAdjacent = ctx.WallAdjacent;
            // Ana salon önce gelsin (eski bağlantı/tutarlılık).
            rooms.Sort(delegate(RoomKind a, RoomKind b)
            {
                if (a == RoomKind.MainHall) return -1;
                if (b == RoomKind.MainHall) return 1;
                return a.CompareTo(b);
            });

            // Rol planı: sahip olunan bara barmen+garson, sahneye performansçı.
            var plannedRoles = new List<KeyValuePair<RoomKind, StaffRoleKind>>();
            if (rooms.Contains(RoomKind.Bar))
            {
                plannedRoles.Add(new KeyValuePair<RoomKind, StaffRoleKind>(RoomKind.Bar, StaffRoleKind.Bartender));
                plannedRoles.Add(new KeyValuePair<RoomKind, StaffRoleKind>(RoomKind.Bar, StaffRoleKind.Waiter));
            }
            if (rooms.Contains(RoomKind.Stage))
            {
                plannedRoles.Add(new KeyValuePair<RoomKind, StaffRoleKind>(RoomKind.Stage, StaffRoleKind.Artist));
            }
            if (rooms.Contains(RoomKind.MainHall) && count >= 6)
            {
                plannedRoles.Add(new KeyValuePair<RoomKind, StaffRoleKind>(RoomKind.MainHall, StaffRoleKind.Security));
            }

            var usedCells = new HashSet<string>();
            var usedGlobal = new HashSet<long>();
            int index = 0;
            // 1) Rol personeli: raf/podyum önünde sabit görünür çapa hücreleri.
            for (int r = 0; r < plannedRoles.Count && index < count; r++)
            {
                RoomKind kind = plannedRoles[r].Key;
                StaffRoleKind role = plannedRoles[r].Value;
                RoomLayout roomLayout;
                if (!layout.TryGetRoom(kind, out roomLayout)) continue;
                int cx = 0, cy = 0;
                bool found = false;
                int prefX, prefY;
                if (TryPreferredRoleCell(kind, role, out prefX, out prefY)
                    && prefX >= 0 && prefY >= 0 && prefX < roomLayout.Width && prefY < roomLayout.Height)
                {
                    string pk = kind + "|" + prefX + "|" + prefY;
                    if (!hardOccupied.Contains(pk) && !usedCells.Contains(pk))
                    {
                        cx = prefX;
                        cy = prefY;
                        found = true;
                    }
                }
                if (!found)
                {
                    if (!PickAmbientCell(roomLayout, kind, nightNumber, index, occupied, usedCells,
                        true, wallAdjacent, usedGlobal, out cx, out cy))
                    {
                        continue;
                    }
                }
                else
                {
                    usedCells.Add(kind + "|" + cx + "|" + cy);
                    usedGlobal.Add(GlobalCellKey(roomLayout.GridX + cx, roomLayout.GridY + cy));
                }
                var assignment = BuildAmbientAt(layout, roomLayout, kind, cx, cy, index, nightNumber);
                assignment.IsStaff = true;
                assignment.RoleKind = role;
                assignment.SpriteKey = PickAmbientStaffSpriteKey(role, StableHash("amb|" + nightNumber + "|" + kind + "|" + role));
                assignment.Key = "amb_" + index;
                result.Add(assignment);
                index++;
            }
            // 2) Misafirler: odalar arasında alan ağırlıklı sıra ile dağıtılır.
            var roomOrder = new List<RoomLayout>();
            for (int r = 0; r < rooms.Count; r++)
            {
                RoomLayout roomLayout;
                if (layout.TryGetRoom(rooms[r], out roomLayout)) roomOrder.Add(roomLayout);
            }
            int guard = 0;
            int roomCursor = 0;
            while (index < count && guard < count * 8)
            {
                guard++;
                if (roomOrder.Count == 0) break;
                RoomLayout roomLayout = roomOrder[roomCursor % roomOrder.Count];
                roomCursor++;
                int cx, cy;
                if (!PickAmbientCell(roomLayout, roomLayout.Kind, nightNumber, index, occupied, usedCells,
                    false, wallAdjacent, usedGlobal, out cx, out cy))
                {
                    continue;
                }
                var assignment = BuildAmbientAt(layout, roomLayout, roomLayout.Kind, cx, cy, index, nightNumber);
                // FP-1b: oturur pozdaki P12 sprite'ları açık zeminde havada oturmasın; ayakta karşılığa geç.
                assignment.SpriteKey = StandingGuestSpriteKeyFor(
                    PickAmbientGuestSpriteKey(nightNumber, normalized, index), nightNumber, normalized, index);
                assignment.Key = "amb_" + index;
                result.Add(assignment);
                index++;
            }
            return result;
        }

        private static bool IsAdjacentToItemCell(HashSet<string> itemCells, RoomKind kind,
            int cellX, int cellY, int width, int height)
        {
            if (itemCells == null) return false;
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = cellX + dx;
                    int ny = cellY + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    if (itemCells.Contains(kind + "|" + nx + "|" + ny)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// FP-1b: ambient misafirlerin yürüyebileceği boş oda hücreleri (saf,
        /// deterministik). Oda sınırları içinde kalır; eşya/dekor/çöp/duvar
        /// hücrelerini dışlar; eşyaya komşu hücreleri NearItem olarak işaretler.
        /// Dönen WorldX/WorldY oda köküne göredir (BuildAmbientAt ile aynı uzay).
        /// </summary>
        public static List<VenueWanderTarget> BuildAmbientWanderTargets(
            VenueNightSnapshot snapshot, VenueTier tier)
        {
            VenueTier normalized = VenueLayoutDefaults.NormalizeTier(tier);
            VenueLayout layout = VenueLayoutDefaults.GetLayout(normalized);
            AmbientCellContext ctx = BuildAmbientCellContext(snapshot, normalized, layout);
            var rooms = new List<RoomKind>(ctx.Rooms);
            rooms.Sort(delegate(RoomKind a, RoomKind b)
            {
                if (a == RoomKind.MainHall) return b == RoomKind.MainHall ? 0 : -1;
                if (b == RoomKind.MainHall) return 1;
                return a.CompareTo(b);
            });
            var result = new List<VenueWanderTarget>();
            for (int r = 0; r < rooms.Count; r++)
            {
                RoomKind kind = rooms[r];
                RoomLayout roomLayout;
                if (!layout.TryGetRoom(kind, out roomLayout)) continue;
                for (int y = 0; y < roomLayout.Height; y++)
                {
                    for (int x = 0; x < roomLayout.Width; x++)
                    {
                        string key = kind + "|" + x + "|" + y;
                        if (ctx.Occupied.Contains(key)) continue;
                        if (ctx.WallAdjacent.Contains(key)) continue;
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
                        target.NearItem = IsAdjacentToItemCell(ctx.ItemCells, kind, x, y,
                            roomLayout.Width, roomLayout.Height);
                        int diag = (roomLayout.GridX + x) + (roomLayout.GridY + y);
                        target.SortingOrder = VenueSorting.PersonOrder(
                            diag * IsometricGridMath.SortingOrderPerDiagonal, 1);
                        result.Add(target);
                    }
                }
            }
            return result;
        }

        /// <summary>Rol personeli için sabit görünür çapa (raf/podyum önü).</summary>
        private static bool TryPreferredRoleCell(RoomKind kind, StaffRoleKind role, out int cellX, out int cellY)
        {
            cellX = 0;
            cellY = 0;
            if (kind == RoomKind.Bar && role == StaffRoleKind.Bartender) { cellX = 2; cellY = 1; return true; }
            if (kind == RoomKind.Bar && role == StaffRoleKind.Waiter) { cellX = 4; cellY = 1; return true; }
            if (kind == RoomKind.Stage && role == StaffRoleKind.Artist) { cellX = 3; cellY = 4; return true; }
            if (kind == RoomKind.MainHall && role == StaffRoleKind.Security) { cellX = 5; cellY = 7; return true; }
            return false;
        }

        private static long GlobalCellKey(int gridX, int gridY)
        {
            return ((long)gridX << 32) ^ (uint)gridY;
        }

        private static HashSet<string> BuildWallAdjacentCells(VenueLayout layout)
        {
            var result = new HashSet<string>();
            if (layout == null) return result;
            List<VenueWallRun> runs = VenueWallPlanner.BuildWallRuns(layout.Rooms);
            for (int i = 0; i < runs.Count; i++)
            {
                VenueWallRun run = runs[i];
                RoomLayout room;
                if (!layout.TryGetRoom(run.Room, out room)) continue;
                for (int o = 0; o < run.Length; o++)
                {
                    int gx = run.Left ? run.GridX : run.GridX + o;
                    int gy = run.Left ? run.GridY + o : run.GridY;
                    int lx = gx - room.GridX;
                    int ly = gy - room.GridY;
                    if (lx >= 0 && ly >= 0 && lx < room.Width && ly < room.Height)
                        result.Add(room.Kind + "|" + lx + "|" + ly);
                }
            }
            return result;
        }

        private static bool PickAmbientCell(RoomLayout roomLayout, RoomKind kind, int nightNumber, int index,
            HashSet<string> occupied, HashSet<string> usedCells, bool preferBackEdge,
            HashSet<string> wallAdjacent, HashSet<long> usedGlobal, out int cellX, out int cellY)
        {
            cellX = 0;
            cellY = 0;
            int bestScore = int.MaxValue;
            bool found = false;
            int roomW = roomLayout.Width;
            int roomH = roomLayout.Height;
            for (int y = 0; y < roomH; y++)
            {
                for (int x = 0; x < roomW; x++)
                {
                    string key = kind + "|" + x + "|" + y;
                    if (occupied.Contains(key) || usedCells.Contains(key)) continue;
                    // Duvar hücreleri (duvar kaidesi) tamamen dışarıda.
                    if (wallAdjacent != null && wallAdjacent.Contains(key)) continue;
                    int gx = roomLayout.GridX + x;
                    int gy = roomLayout.GridY + y;
                    uint h = StableHash("cell|" + nightNumber + "|" + index + "|" + key);
                    int score = (int)(h % 997u);
                    // Komşuluk yasağı: aynı/bitişik hücrede başka konuk varsa ağır ceza,
                    // 2-3 karo yakında hafif ceza (sol üst köşe yığılması kapanır).
                    int minDist = 99;
                    if (usedGlobal != null)
                    {
                        foreach (long gk in usedGlobal)
                        {
                            int ugx = (int)(gk >> 32);
                            int ugy = (int)(gk & 0xFFFFFFFFL);
                            int ddx = Math.Abs(ugx - gx);
                            int ddy = Math.Abs(ugy - gy);
                            int d = ddx > ddy ? ddx : ddy;
                            if (d < minDist) minDist = d;
                        }
                    }
                    if (minDist <= 1) score += 30000;
                    else if (minDist == 2) score += 3500;
                    else if (minDist == 3) score += 600;
                    bool nearCorner = (x <= 1 || x >= roomW - 2) && (y <= 1 || y >= roomH - 2);
                    if (nearCorner) score += 1200;
                    if (preferBackEdge && y <= 1) score -= 400;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        cellX = x;
                        cellY = y;
                        found = true;
                    }
                }
            }
            if (found)
            {
                usedCells.Add(kind + "|" + cellX + "|" + cellY);
                if (usedGlobal != null) usedGlobal.Add(GlobalCellKey(roomLayout.GridX + cellX, roomLayout.GridY + cellY));
            }
            return found;
        }

        private static VenueAmbientAssignment BuildAmbientAt(VenueLayout layout, RoomLayout roomLayout,
            RoomKind kind, int cellX, int cellY, int index, int nightNumber)
        {
            var assignment = new VenueAmbientAssignment();
            assignment.RoomKind = kind;
            IsoWorldPosition world = IsometricGridMath.RoomCellCenterToWorld(
                roomLayout.GridX, roomLayout.GridY, cellX, cellY);
            uint jitter = StableHash("jitter|" + nightNumber + "|" + kind + "|" + cellX + "|" + cellY);
            float jx = (((jitter % 1000u) / 1000f) - 0.5f) * 0.24f;
            float jy = ((((jitter / 1000u) % 1000u) / 1000f) - 0.5f) * 0.10f;
            assignment.WorldX = world.X + jx;
            assignment.WorldY = world.Y + jy;
            int diag = (roomLayout.GridX + cellX) + (roomLayout.GridY + cellY);
            assignment.SortingOrder = VenueSorting.PersonOrder(diag * IsometricGridMath.SortingOrderPerDiagonal, 1);
            assignment.FaceLeft = ((jitter / 1000000u) & 1u) == 0u;
            return assignment;
        }

        private static string PickAmbientStaffSpriteKey(StaffRoleKind role, uint hash)
        {
            int variants = StaffVariantCount(role);
            int variant = variants <= 1 ? 1 : (int)(hash % (uint)variants) + 1;
            return PickCrowdStaffSpriteKey(hash.ToString() + "|" + role, role, variant);
        }
    }
}
