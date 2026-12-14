using HouseEdge.Core.Contracts;
using UnityEngine;

namespace HouseEdge.Data
{
    /// <summary>
    /// Baz govde + yuz katman sprite'lari (sunum SO'su; ContentCatalog DTO'su
    /// yoktur, bu yuzden ToData/Catalog girdisi degildir - bkz. PR sozlesme
    /// onerisi). Dosya adlari ART_REQUESTS chr_player_* ile eslesir:
    /// chr_player_m_body_base, chr_player_f_body_base, chr_player_face_01..03.
    /// Tum katmanlar ayni 3:4 canvas'ta ust uste biner; ten rengi bu SO'da
    /// tutulmaz, CharacterOptionCatalog tint faktorlerinden uygulanir.
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterAppearanceSet", menuName = "House Edge/Character Appearance")]
    public class CharacterAppearanceSet : ScriptableObject
    {
        public string Id = "appearance_set_wave1";

        [Header("Base bodies")]
        public Sprite MaleBaseSprite;
        public Sprite FemaleBaseSprite;

        [Header("Faces (face_01..03 order)")]
        public Sprite[] FaceSprites = new Sprite[3];

        public Sprite GetBaseSprite(CharacterGender gender)
        {
            return gender == CharacterGender.Female ? FemaleBaseSprite : MaleBaseSprite;
        }

        public Sprite GetFaceSprite(int index)
        {
            if (FaceSprites == null) return null;
            if (index < 0 || index >= FaceSprites.Length) return null;
            return FaceSprites[index];
        }
    }
}
