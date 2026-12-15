using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Karakter yaratma sirasinda secilenlerin gecici taslak modeli.
    /// Indeksler UI secimidir; onayda cozulen Id'ler PlayerState'e yazilir
    /// (HairId/FaceId/SkinToneId sozlesme alanlari). Tabela rengi/sembolunun
    /// sozlesmede karsiligi yoktur: taslakta tutulur, ilk mekan olusturulurken
    /// WP4 (Build) tarafindan okunur (bkz. PR sozlesme onerisi).
    /// </summary>
    [Serializable]
    public class CharacterCreationDraft
    {
        public CharacterGender Gender = CharacterGender.Male;
        public int HairIndex = 0;
        public int FaceIndex = 0;
        public int SkinToneIndex = 1;
        public int OutfitIndex = 0;

        public string DisplayName = "";
        public string Nickname = "";
        public string VenueName = "";
        // FIX-19: secilen koken (CharacterOriginCatalog Id); bos ise eski akis.
        public string OriginId = "";

        public string SignColorId = "sign_gold";
        public string SignSymbolId = "symbol_star";

        // Attribute'lar 1'den baslar; UnspentPoints yaratmada dagitilir (ARCH 2.2).
        public int Charisma = 1;
        public int StreetSmarts = 1;
        public int Cool = 1;
        public int UnspentPoints = 2;

        public string ResolvedHairId => CharacterOptionCatalog.ResolveHairId(Gender, HairIndex);
        public string ResolvedFaceId => CharacterOptionCatalog.ResolveFaceId(FaceIndex);
        public string ResolvedSkinToneId => CharacterOptionCatalog.ResolveSkinToneId(SkinToneIndex);
        public string ResolvedStarterOutfitId => CharacterOptionCatalog.ResolveStarterOutfitId(Gender, OutfitIndex);

        public int SpentAttributePoints
        {
            get { return (Charisma - 1) + (StreetSmarts - 1) + (Cool - 1); }
        }

        public AttributesState ToAttributesState()
        {
            return new AttributesState
            {
                Charisma = Charisma,
                StreetSmarts = StreetSmarts,
                Cool = Cool,
                UnspentPoints = UnspentPoints
            };
        }

        /// <summary>
        /// Onaylanmis taslagi PlayerState'e yazar. Cagiran once
        /// CharacterValidator.ValidateDraft(draft, requireComplete: true)
        /// ile dogrulamalidir; bu metot dogrulama yapmaz, yalnizca tasir.
        /// CheatSkill'e dokunmaz (yeni oyunda 1; artisi WP9/milestone'a aittir).
        /// </summary>
        public void ApplyToPlayer(PlayerState player)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));

            player.DisplayName = CharacterValidator.NormalizeName(DisplayName);
            player.Nickname = CharacterValidator.NormalizeName(Nickname);
            player.OriginId = CharacterOriginCatalog.NormalizeId(OriginId);
            player.Gender = Gender;
            player.HairId = ResolvedHairId;
            player.FaceId = ResolvedFaceId;
            player.SkinToneId = ResolvedSkinToneId;

            if (player.OwnedOutfitIds == null) player.OwnedOutfitIds = new System.Collections.Generic.List<string>();
            if (player.EquippedOutfitIds == null) player.EquippedOutfitIds = new System.Collections.Generic.List<string>();

            string starterId = ResolvedStarterOutfitId;
            if (!string.IsNullOrEmpty(starterId))
            {
                if (!player.OwnedOutfitIds.Contains(starterId))
                {
                    player.OwnedOutfitIds.Add(starterId);
                }
                // Diger baslangic kiyafetleri giyili kalmasin: tek baslangic giyilir.
                string otherStarter = CharacterOptionCatalog.ResolveStarterOutfitId(Gender,
                    OutfitIndex == 0 ? 1 : 0);
                if (!string.IsNullOrEmpty(otherStarter))
                {
                    player.EquippedOutfitIds.Remove(otherStarter);
                }
                if (!player.EquippedOutfitIds.Contains(starterId))
                {
                    player.EquippedOutfitIds.Add(starterId);
                }
            }

            if (player.Attributes == null) player.Attributes = new AttributesState();
            player.Attributes.Charisma = Charisma;
            player.Attributes.StreetSmarts = StreetSmarts;
            player.Attributes.Cool = Cool;
            player.Attributes.UnspentPoints = UnspentPoints;

            player.CheatSkill = Math.Max(1, Math.Min(5, player.CheatSkill));
        }

        /// <summary>
        /// Secilen mekan adini ileride olusacak VenueInstanceState'e tasir.
        /// Tabela rengi/sembolunun sozlesmede alani yoktur; cagiran
        /// SignColorId/SignSymbolId degerlerini taslagin kendisinden okur.
        /// </summary>
        public void ApplyToVenue(VenueInstanceState venue)
        {
            if (venue == null) throw new ArgumentNullException(nameof(venue));
            venue.DisplayName = CharacterValidator.NormalizeName(VenueName);
        }
    }
}
