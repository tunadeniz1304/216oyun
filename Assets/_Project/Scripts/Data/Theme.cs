using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>Dekor teması SO'su (ARCH §3.7, §9.3: sahibi WP4). Alanlar ThemeDefinitionData ile aynıdır.</summary>
    [CreateAssetMenu(fileName = "NewTheme", menuName = "House Edge/Theme")]
    public class Theme : ScriptableObject
    {
        public string Id = "";
        public ThemeKind Kind = ThemeKind.None;
        public string DisplayNameEn = "";
        public int RequiredDecorCount = 5;
        public int AttractionBonus = 5;
        public CustomerArchetypeKind BonusArchetype = CustomerArchetypeKind.LocalRegular;
        public int MinTier = 1;
        public int Wave = 2;

        public ThemeDefinitionData ToData()
        {
            return new ThemeDefinitionData
            {
                Id = Id,
                Kind = Kind,
                DisplayNameEn = DisplayNameEn,
                RequiredDecorCount = RequiredDecorCount,
                AttractionBonus = AttractionBonus,
                BonusArchetype = BonusArchetype,
                MinTier = MinTier,
                Wave = Wave
            };
        }

        private void OnValidate()
        {
            RequiredDecorCount = Mathf.Max(1, RequiredDecorCount);
        }
    }
}
