using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// INT-VENUE: gece mekânı bar/podyum dekor yerleşimi (P11C ART-P11C-13/14).
    /// Dekoratif arka plan sprite'ları oda hücresine göre konumlanır; tıklanabilir
    /// Tier3 dekor önizlemesi değildir, yerleşim/ekonomi durumuna yazılmaz.
    /// </summary>
    public struct VenueBackdropDecorSpec
    {
        public VenueTier MinTier;
        public VenueTier MaxTier;
        public RoomKind Room;
        public string SpriteKey;
        public int GridX;
        public int GridY;
        public int WidthCells;
        public int HeightCells;
        public float Scale;
        public int SortingBias;
    }

    public static class VenueDecorPlanner
    {
        public const string BarShelfSpriteKey = "itm_bar_shelf_bottles_a";
        public const string StagePodiumSpriteKey = "itm_stage_podium_decor_a";

        // 512x512 item sprite'ları PPU 128'de 4 wu tuvaldir; içerik %80'e normalize
        // edildiği için ölçekler görünür boyu mevcut bar/sahne dekoruyla eşler
        // (raf ~1.9x2.7 wu, podyum ~3.1x2.9 wu).
        public const float BarShelfScale = 0.86f;
        public const float StagePodiumScale = 0.96f;

        private static readonly VenueBackdropDecorSpec[] Specs =
        {
            // Bar odası arka duvarı: tezgahın (2,1,2x1) arkasında, aynı sıradan bir diyagonal geride.
            new VenueBackdropDecorSpec
            {
                MinTier = VenueTier.Tier2, MaxTier = VenueTier.Tier3, Room = RoomKind.Bar,
                SpriteKey = BarShelfSpriteKey, GridX = 2, GridY = 0, WidthCells = 2, HeightCells = 1,
                Scale = BarShelfScale, SortingBias = 0
            },
            // Sahne odası: platformun (3,2,2x2) arkasında kadife perde + mikrofonlu podyum.
            new VenueBackdropDecorSpec
            {
                MinTier = VenueTier.Tier3, MaxTier = VenueTier.Tier3, Room = RoomKind.Stage,
                SpriteKey = StagePodiumSpriteKey, GridX = 3, GridY = 1, WidthCells = 2, HeightCells = 1,
                Scale = StagePodiumScale, SortingBias = 0
            }
        };

        public static VenueBackdropDecorSpec[] SpecsForTests()
        {
            return Specs;
        }

        public static List<VenueBackdropDecorSpec> DecorFor(VenueTier tier, RoomKind room)
        {
            var result = new List<VenueBackdropDecorSpec>();
            int tierNumber = (int)VenueLayoutDefaults.NormalizeTier(tier);
            for (int i = 0; i < Specs.Length; i++)
            {
                VenueBackdropDecorSpec spec = Specs[i];
                if (spec.Room != room) continue;
                if (tierNumber < (int)spec.MinTier || tierNumber > (int)spec.MaxTier) continue;
                result.Add(spec);
            }
            return result;
        }

        public static bool FitsRoom(VenueBackdropDecorSpec spec, int roomWidth, int roomHeight)
        {
            if (spec.WidthCells < 1 || spec.HeightCells < 1) return false;
            if (spec.GridX < 0 || spec.GridY < 0) return false;
            return spec.GridX + spec.WidthCells <= roomWidth && spec.GridY + spec.HeightCells <= roomHeight;
        }

        public static int SortingOrder(VenueBackdropDecorSpec spec, int roomGridX, int roomGridY)
        {
            int order = IsometricGridMath.GetSortingOrder(spec.GridX, spec.GridY,
                spec.WidthCells, spec.HeightCells)
                + IsometricGridMath.RoomSortingOffset(roomGridX, roomGridY)
                + spec.SortingBias;
            return VenueSorting.ItemOrder(order);
        }

        public static IsoWorldPosition WorldPosition(VenueBackdropDecorSpec spec, int roomGridX, int roomGridY)
        {
            return IsometricGridMath.RoomFootprintCenterToWorld(roomGridX, roomGridY,
                spec.GridX, spec.GridY, spec.WidthCells, spec.HeightCells);
        }
    }
}
