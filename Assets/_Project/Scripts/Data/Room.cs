using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>Oda tanımı SO'su (ARCH §3.3). Alanlar RoomDefinitionData ile bire bir aynıdır.</summary>
    [CreateAssetMenu(fileName = "NewRoom", menuName = "House Edge/Room")]
    public class Room : ScriptableObject
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public RoomKind Kind = RoomKind.MainHall;
        public int InstallCost = 0;
        public int NightlyRentIncrease = 0;
        public int GridWidth = 6;
        public int GridHeight = 4;
        public int MinTier = 1;
        public int Wave = 1;
        public int AttractionBonus = 0;
        public int ComfortBonus = 0;
        public int SecurityBonus = 0;
        public int ConcealmentBonus = 0;
        public int CapacityBonus = 0;

        // Sunum alanlari (DTO'ya gitmez): rom_* oda karo seti sprite'lari
        // (Assets/_Project/Art/Generated/Items/). RP-1: zemin + hasarli/
        // boyali/saglam duvar varyantlari + kapi/pencere/kasa/gizli kapi.
        public Sprite FloorSprite;
        public Sprite WallLeftSprite;
        public Sprite WallRightSprite;
        public Sprite WallLeftPaintedSprite;
        public Sprite WallLeftDamagedSprite;
        public Sprite WallRightPaintedSprite;
        public Sprite WallRightDamagedSprite;
        public Sprite DoorSprite;
        public Sprite WindowSprite;
        public Sprite VaultDoorSprite;
        public Sprite SecretDoorSprite;

        public RoomDefinitionData ToData()
        {
            return new RoomDefinitionData
            {
                Id = Id,
                DisplayNameEn = DisplayNameEn,
                Kind = Kind,
                InstallCost = InstallCost,
                NightlyRentIncrease = NightlyRentIncrease,
                GridWidth = GridWidth,
                GridHeight = GridHeight,
                MinTier = MinTier,
                Wave = Wave,
                AttractionBonus = AttractionBonus,
                ComfortBonus = ComfortBonus,
                SecurityBonus = SecurityBonus,
                ConcealmentBonus = ConcealmentBonus,
                CapacityBonus = CapacityBonus
            };
        }

        private void OnValidate()
        {
            GridWidth = Mathf.Max(1, GridWidth);
            GridHeight = Mathf.Max(1, GridHeight);
            InstallCost = Mathf.Max(0, InstallCost);
            NightlyRentIncrease = Mathf.Max(0, NightlyRentIncrease);
        }
    }
}
