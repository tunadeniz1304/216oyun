using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>
    /// Satılık mekân tanımı SO'su (ARCH §3.7, D-13: mahalle başına tek tanım).
    /// Alanlar VenueDefinitionData ile bire bir aynıdır.
    /// </summary>
    [CreateAssetMenu(fileName = "NewVenue", menuName = "House Edge/Venue")]
    public class Venue : ScriptableObject
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public string ParavanNameEn = "";
        public VenueTier Tier = VenueTier.Tier1;
        public Neighborhood Neighborhood = Neighborhood.Harbor;
        public int PurchasePrice = 1500;
        public int BaseRentPerNight = 20;
        public int MaxRooms = 3;
        public List<RoomKind> InitialRoomKinds = new List<RoomKind>();
        public List<string> AllowedRoomDefinitionIds = new List<string>();
        public int InitialTrashPileCount = 0;
        public int Wave = 1;

        public VenueDefinitionData ToData()
        {
            return new VenueDefinitionData
            {
                Id = Id,
                DisplayNameEn = DisplayNameEn,
                ParavanNameEn = ParavanNameEn,
                Tier = Tier,
                Neighborhood = Neighborhood,
                PurchasePrice = PurchasePrice,
                BaseRentPerNight = BaseRentPerNight,
                MaxRooms = MaxRooms,
                InitialRoomKinds = InitialRoomKinds != null
                    ? new List<RoomKind>(InitialRoomKinds)
                    : new List<RoomKind>(),
                AllowedRoomDefinitionIds = AllowedRoomDefinitionIds != null
                    ? new List<string>(AllowedRoomDefinitionIds)
                    : new List<string>(),
                InitialTrashPileCount = InitialTrashPileCount,
                Wave = Wave
            };
        }

        private void OnValidate()
        {
            PurchasePrice = Mathf.Max(0, PurchasePrice);
            BaseRentPerNight = Mathf.Max(0, BaseRentPerNight);
            MaxRooms = Mathf.Max(1, MaxRooms);
            InitialTrashPileCount = Mathf.Max(0, InitialTrashPileCount);
        }
    }
}
