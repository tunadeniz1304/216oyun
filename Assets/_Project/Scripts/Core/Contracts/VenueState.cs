using System;
using System.Collections.Generic;

namespace HouseEdge.Core.Contracts
{
    [Serializable]
    public class VenueMetrics
    {
        public int Attraction = 0;
        public int Comfort = 0;
        public int Capacity = 0;
        public int Security = 0;
        public int Concealment = 0;
    }

    [Serializable]
    public class GridCellState
    {
        public int X = 0;
        public int Y = 0;
    }

    [Serializable]
    public class ItemPlacementState
    {
        public string PlacementId = "";
        public string ItemDefinitionId = "";
        public GameKind GameKind = GameKind.None;
        public ItemQuality Quality = ItemQuality.Standard;
        public int GridX = 0;
        public int GridY = 0;
        public int RotationQuarterTurns = 0;
        public int WidthCells = 1;
        public int HeightCells = 1;
        public int Durability = 100;
        public bool IsBroken = false;
        public bool IsRigged = false;
        public RiskTier RigRiskTier = RiskTier.Low;
        public string RuleVariantId = "";
        public float TargetRtp = 0f;
        public string AssignedDealerStaffId = "";
        public string ThemeKindId = "";
    }

    [Serializable]
    public class RoomInstanceState
    {
        public string RoomInstanceId = "";
        public string RoomDefinitionId = "";
        public RoomKind Kind = RoomKind.MainHall;
        public int GridWidth = 1;
        public int GridHeight = 1;
        public List<ItemPlacementState> Placements = new List<ItemPlacementState>();
        public List<GridCellState> BlockedCells = new List<GridCellState>();
        public List<string> CompletedRenovationIds = new List<string>();
        public ThemeKind ActiveTheme = ThemeKind.None;
    }

    [Serializable]
    public class VenueInstanceState
    {
        public string InstanceId = "";
        public string VenueDefinitionId = "";
        public VenueTier Tier = VenueTier.Street;
        public Neighborhood Neighborhood = Neighborhood.Harbor;
        public string DisplayName = "";
        public string SignColorId = "";
        public string SignSymbolId = "";
        /// <summary>
        /// M13-B: mekânın duvar+zemin yüzey stili (tek alan; VenueSurfaceStyles kimlikleri).
        /// Boş = varsayılan stil. Bilinmeyen kimlik kayıtta korunur; okuma tarafında
        /// <c>VenueSurfaceStyles.Resolve</c> ile varsayılana düşer. Şema v3 kalır (alan yoksa "" kalır).
        /// </summary>
        public string SurfaceStyleId = "";
        public VenueStatus Status = VenueStatus.Active;
        public int ParavanLevel = 0;
        public bool FullGridUnlocked = false;
        public List<RoomInstanceState> Rooms = new List<RoomInstanceState>();
        public List<string> CompletedRenovationIds = new List<string>();
        public VenueMetrics Metrics = new VenueMetrics();
        public string ManagerStaffId = "";
        /// <summary>
        /// Son aktif gecelerin ortalama brüt geliri ($; BALANCE Bölüm 9 pasif
        /// formülü girdisi, örn. son 7 gece). Pasif dönemde güncellenmez.
        /// </summary>
        public int LastActiveGrossAverage = 0;

        public int LastPassiveNetCash = 0;
        public int LastPassiveHeatDelta = 0;
        public int SoldPrice = 0;
        public int SoldNight = 0;
        public bool ElectricalInstalled = false;
        public bool PlumbingInstalled = false;
    }
}
