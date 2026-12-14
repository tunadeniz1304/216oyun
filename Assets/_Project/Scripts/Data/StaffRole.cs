using UnityEngine;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Data
{
    // Sahip: WP5 (ARCH §3.5). Asset'ler: Assets/_Project/ScriptableObjects/StaffRoles/
    // Unity editoru ile CreateAssetMenu'den uretilir; icerik StaffRoleDefaults ile ayni olmali.
    [CreateAssetMenu(menuName = "House Edge/Staff Role", fileName = "staff_role")]
    public class StaffRole : ScriptableObject
    {
        public string Id = "dealer";
        public StaffRoleKind Kind = StaffRoleKind.Dealer;
        public string DisplayNameEn = "Dealer";
        public int WageMin = 30;
        public int WageMax = 80;
        public bool HasRequiredRoom = false;
        public RoomKind RequiredRoomKind = RoomKind.None;
        public int MinTier = 1;
        public int Wave = 1;
        public bool IsAvailableAtStart = true;

        public StaffRoleData ToData()
        {
            return new StaffRoleData
            {
                Id = Id,
                Kind = Kind,
                DisplayNameEn = DisplayNameEn,
                WageMin = WageMin,
                WageMax = WageMax,
                HasRequiredRoom = HasRequiredRoom,
                RequiredRoomKind = RequiredRoomKind,
                MinTier = MinTier,
                Wave = Wave,
                IsAvailableAtStart = IsAvailableAtStart,
            };
        }

        // Editorde varsayilan tablodan asset kurmak icin (WP1 ContentCatalog entegrasyonu).
        public void ApplyData(StaffRoleData data)
        {
            if (data == null)
            {
                return;
            }
            Id = data.Id;
            Kind = data.Kind;
            DisplayNameEn = data.DisplayNameEn;
            WageMin = data.WageMin;
            WageMax = data.WageMax;
            HasRequiredRoom = data.HasRequiredRoom;
            RequiredRoomKind = data.RequiredRoomKind;
            MinTier = data.MinTier;
            Wave = data.Wave;
            IsAvailableAtStart = data.IsAvailableAtStart;
            OnValidate();
        }

        private void OnValidate()
        {
            if (WageMin < 0) WageMin = 0;
            if (WageMax < WageMin) WageMax = WageMin;
            if (MinTier < 1) MinTier = 1;
            if (MinTier > 3) MinTier = 3;
            if (Wave < 1) Wave = 1;
            if (Wave > 3) Wave = 3;
        }
    }
}
