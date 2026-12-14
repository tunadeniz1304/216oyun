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

        /// <summary>Oda tipine gore zemin dosyasi (uzantisiz).</summary>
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
