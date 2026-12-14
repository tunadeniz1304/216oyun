using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>Tadilat kalemi SO'su (ARCH §3.3). Alanlar RenovationDefinitionData ile bire bir aynıdır.</summary>
    [CreateAssetMenu(fileName = "NewRenovation", menuName = "House Edge/Renovation")]
    public class Renovation : ScriptableObject
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public RenovationKind Kind = RenovationKind.WallRepair;
        public int Cost = 0;
        public int MinTier = 1;
        public int Wave = 1;
        public bool IsPerTrashPile = false;
        public bool IsRepeatablePerRoom = false;
        public int ComfortBonus = 0;
        public int AttractionBonus = 0;
        public int ConcealmentBonus = 0;
        public string UnlocksFeatureId = "";

        public RenovationDefinitionData ToData()
        {
            return new RenovationDefinitionData
            {
                Id = Id,
                DisplayNameEn = DisplayNameEn,
                Kind = Kind,
                Cost = Cost,
                MinTier = MinTier,
                Wave = Wave,
                IsPerTrashPile = IsPerTrashPile,
                IsRepeatablePerRoom = IsRepeatablePerRoom,
                ComfortBonus = ComfortBonus,
                AttractionBonus = AttractionBonus,
                ConcealmentBonus = ConcealmentBonus,
                UnlocksFeatureId = UnlocksFeatureId
            };
        }

        private void OnValidate()
        {
            Cost = Mathf.Max(0, Cost);
        }
    }
}
