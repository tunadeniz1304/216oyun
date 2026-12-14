using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>
    /// Perks (yetenek karti) tanimi (ARCH 3.7). Alanlar PerkDefinitionData
    /// ile birebir ayni. Code, etkinin uygulanacagi hesap noktasinda
    /// PlayerState.PerkIds ile birlikte okunur; merkezi perk servisi yoktur.
    /// </summary>
    [CreateAssetMenu(fileName = "Perk", menuName = "House Edge/Perk")]
    public class Perk : ScriptableObject
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public string DescriptionEn = "";
        public string Code = "";
        public int Wave = 3;

        public PerkDefinitionData ToData()
        {
            return new PerkDefinitionData
            {
                Id = Id,
                DisplayNameEn = DisplayNameEn,
                DescriptionEn = DescriptionEn,
                Code = Code,
                Wave = Wave
            };
        }

        private void OnValidate()
        {
            if (Wave < 1) Wave = 1;
        }
    }
}
