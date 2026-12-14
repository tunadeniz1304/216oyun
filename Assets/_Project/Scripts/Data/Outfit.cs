using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>
    /// Kiyafet/sac tanimi (ARCH 3.7). Alanlar OutfitDefinitionData ile birebir
    /// ayni; LayerSprite sunum alanidir ve DTO'ya gitmez. Katman sprite'lari
    /// (chr_player_*_hair_*, chr_player_*_outfit_*, wrd_*) bu referansla gelir;
    /// ContentCatalog/Resources uzerinden yukleme yapilmaz.
    /// </summary>
    [CreateAssetMenu(fileName = "Outfit", menuName = "House Edge/Outfit")]
    public class Outfit : ScriptableObject
    {
        public string Id = "";
        public string DisplayNameEn = "";
        public OutfitSlot Slot = OutfitSlot.Top;
        public CharacterGender Gender = CharacterGender.Any;
        public int Price = 0;
        public int PrestigeValue = 0;
        public string RequiredTitleId = "";
        public int Wave = 1;
        public bool IsStarter = false;

        [Header("Layer")]
        public Sprite LayerSprite;

        public OutfitDefinitionData ToData()
        {
            return new OutfitDefinitionData
            {
                Id = Id,
                DisplayNameEn = DisplayNameEn,
                Slot = Slot,
                Gender = Gender,
                Price = Price,
                PrestigeValue = PrestigeValue,
                RequiredTitleId = RequiredTitleId,
                Wave = Wave,
                IsStarter = IsStarter
            };
        }

        private void OnValidate()
        {
            if (Price < 0) Price = 0;
            if (PrestigeValue < 0) PrestigeValue = 0;
            if (Wave < 1) Wave = 1;
        }
    }
}
