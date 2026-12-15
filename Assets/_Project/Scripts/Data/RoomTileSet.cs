using HouseEdge.Core.Contracts;

namespace HouseEdge.Data
{
    /// <summary>
    /// Oda karo seti (rom_*): zemin, duvar ve kapi dosya adlarini tek yerden
    /// cozer. Dosyalar Assets/_Project/Art/Generated/Items altinda hazir
    /// durur (28 adet: rom_floor_*, rom_wall_{left,right}_t{1..3}_{damaged,
    /// painted,solid}_a, rom_door_t{1..3}_a, rom_window_boarded_a,
    /// rom_vault_door_a, rom_secret_door_bookshelf_a).
    /// Saf C#: Editor (ContentAssetGenerator) ve calisma zamani
    /// (VenueRoomRenderer) ayni adlandirmayi paylasir.
    /// </summary>
    public static class RoomTileSet
    {
        public const int MinTier = 1;
        public const int MaxTier = 3;

        public const string FloorWood = "rom_floor_wood_a";
        public const string FloorCarpet = "rom_floor_carpet_a";
        public const string FloorTile = "rom_floor_tile_a";
        public const string FloorConcrete = "rom_floor_concrete_a";

        public const string WindowBoard = "rom_window_boarded_a";
        public const string VaultDoor = "rom_vault_door_a";
        public const string SecretDoor = "rom_secret_door_bookshelf_a";

        public const int StateDamaged = 0;
        public const int StatePainted = 1;
        public const int StateSolid = 2;

        public static int ClampTier(int tier)
        {
            if (tier < MinTier) return MinTier;
            if (tier > MaxTier) return MaxTier;
            return tier;
        }

        public static int TierOf(VenueTier tier)
        {
            return ClampTier((int)tier);
        }

        /// <summary>Oda tipine gore tier1 zemin dosyasi (geriye uyum; uzantisiz).</summary>
        public static string FloorFileName(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.MainHall: return FloorWood;
                case RoomKind.Bar: return FloorWood;
                case RoomKind.SlotSalon: return FloorTile;
                case RoomKind.ToiletCloakroom: return FloorTile;
                case RoomKind.Stage: return FloorCarpet;
                case RoomKind.VipRoom: return FloorCarpet;
                default: return FloorConcrete;
            }
        }

        /// <summary>
        /// FIX-16 (r10): basamak kimligine gore zemin dosyasi.
        /// Tier1 = ahsap/beton (eski esleme birebir), Tier2 = mor/koyu kulup
        /// (ana salon + slot salon mor karo, VIP kirmizi hali, bar ahsap, servis
        /// koyu mor-gri), Tier3 = altin/kirmizi salon (ana salon/sahne/VIP/slot
        /// kirmizi-altin hali, bar ahsap, servis koyu tas). Tier3 hicbir odada
        /// mavi-beyaz karo (FloorTile) kullanmaz.
        /// </summary>
        public static string FloorFileName(RoomKind kind, int tier)
        {
            int t = ClampTier(tier);
            if (t == 1) return FloorFileName(kind);
            if (t == 2)
            {
                switch (kind)
                {
                    case RoomKind.MainHall: return FloorTile;
                    case RoomKind.SlotSalon: return FloorTile;
                    case RoomKind.VipRoom: return FloorCarpet;
                    case RoomKind.Bar: return FloorWood;
                    default: return FloorConcrete;
                }
            }
            switch (kind)
            {
                case RoomKind.MainHall: return FloorCarpet;
                case RoomKind.SlotSalon: return FloorCarpet;
                case RoomKind.Stage: return FloorCarpet;
                case RoomKind.VipRoom: return FloorCarpet;
                case RoomKind.Bar: return FloorWood;
                default: return FloorConcrete;
            }
        }

        /// <summary>
        /// Tier zemin tinti (0xRRGGBB). Tier1 tintsiz beyaz; Tier2 mor/koyu
        /// tonlar; Tier3 altin/kirmizi hali dogal renginde, bar sicak ahsap,
        /// servis odalari koyu tas. VenueRoomRenderer bunu sprite rengine carpar.
        /// </summary>
        public static uint FloorTintRgb(RoomKind kind, int tier)
        {
            int t = ClampTier(tier);
            if (t == 1) return 0xFFFFFFu;
            if (t == 2)
            {
                switch (kind)
                {
                    case RoomKind.MainHall: return 0xBF8FFFu;
                    case RoomKind.SlotSalon: return 0xBF8FFFu;
                    case RoomKind.VipRoom: return 0xFFFFFFu;
                    case RoomKind.Bar: return 0xD9C4E6u;
                    default: return 0x9E8CC4u;
                }
            }
            switch (kind)
            {
                case RoomKind.MainHall: return 0xFFFFFFu;
                case RoomKind.SlotSalon: return 0xFFFFFFu;
                case RoomKind.Stage: return 0xFFFFFFu;
                case RoomKind.VipRoom: return 0xFFFFFFu;
                case RoomKind.Bar: return 0xD9A66Bu;
                default: return 0x8A7470u;
            }
        }

        /// <summary>Tadilat seviyesi: 0 hasarli, 1 boyali, 2+ saglam.</summary>
        public static int RenovationState(int completedRenovationCount)
        {
            if (completedRenovationCount <= 0) return StateDamaged;
            if (completedRenovationCount == 1) return StatePainted;
            return StateSolid;
        }

        public static string StateSuffix(int state)
        {
            switch (state)
            {
                case StateDamaged: return "damaged";
                case StatePainted: return "painted";
                default: return "solid";
            }
        }

        public static string WallFileName(bool left, int tier, int state)
        {
            int t = ClampTier(tier);
            int s = state < StateDamaged ? StateDamaged : (state > StateSolid ? StateSolid : state);
            return "rom_wall_" + (left ? "left" : "right") + "_t" + t + "_" + StateSuffix(s) + "_a";
        }

        public static string DoorFileName(int tier)
        {
            return "rom_door_t" + ClampTier(tier) + "_a";
        }

        /// <summary>Oda + mekan tadilat kayit sayisindan duvar asinma durumu.</summary>
        public static int RenovationLevel(RoomInstanceState room, VenueInstanceState venue)
        {
            int completed = 0;
            if (room != null && room.CompletedRenovationIds != null) completed += room.CompletedRenovationIds.Count;
            if (venue != null && venue.CompletedRenovationIds != null) completed += venue.CompletedRenovationIds.Count;
            return completed;
        }

        public static bool IsKnownFloorFileName(string fileName)
        {
            return fileName == FloorWood || fileName == FloorCarpet
                || fileName == FloorTile || fileName == FloorConcrete;
        }

        public static bool IsKnownWallFileName(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            if (!fileName.StartsWith("rom_wall_")) return false;
            for (int tier = MinTier; tier <= MaxTier; tier++)
            {
                for (int state = StateDamaged; state <= StateSolid; state++)
                {
                    if (fileName == WallFileName(true, tier, state) || fileName == WallFileName(false, tier, state))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
