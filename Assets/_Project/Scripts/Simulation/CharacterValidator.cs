using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    public enum PlayerAttributeKind
    {
        Charisma = 0,
        StreetSmarts = 1,
        Cool = 2
    }

    /// <summary>
    /// Karakter yaratma dogrulama sonucu. Hata kodlari makine okur Ingilizce
    /// sabitlerdir; UI bunlari yerellesmis metne cevirir (D-18).
    /// </summary>
    public class CharacterValidationResult
    {
        public readonly List<string> Errors = new List<string>();

        public bool IsValid => Errors.Count == 0;

        public void Add(string errorCode)
        {
            if (!string.IsNullOrEmpty(errorCode) && !Errors.Contains(errorCode))
            {
                Errors.Add(errorCode);
            }
        }

        public void AddRange(CharacterValidationResult other)
        {
            if (other == null) return;
            foreach (string code in other.Errors)
            {
                Add(code);
            }
        }

        public bool HasError(string errorCode)
        {
            return Errors.Contains(errorCode);
        }
    }

    /// <summary>
    /// Isim/lakap/mekan adi, gorunum indeksleri, tabela ve attribute kurallari.
    /// Isimler: yalnizca ASCII harf/rakam/bosluk/'/-/nokta; harfle baslar,
    /// harf ya da rakamla biter. Turkce karakterler reddedilir (D-18 Ingilizce set).
    /// Uzunluk sinirlari WP10 kararidir (sozlesmede yoktu); PR'da onerilir.
    /// </summary>
    public static class CharacterValidator
    {
        public const int MinDisplayNameLength = 2;
        public const int MaxDisplayNameLength = 16;
        public const int MinNicknameLength = 2;
        public const int MaxNicknameLength = 12;
        public const int MinVenueNameLength = 3;
        public const int MaxVenueNameLength = 24;

        public const int MinAttributeValue = 1;
        public const int MaxAttributeValue = 5;
        public const int BaseAttributeValue = 1;
        public const int AttributePointsAtCreation = 2;

        public static string NormalizeName(string value)
        {
            return value == null ? "" : value.Trim();
        }

        public static CharacterValidationResult ValidateDisplayName(string value)
        {
            return ValidateName(value, MinDisplayNameLength, MaxDisplayNameLength, "display_name");
        }

        public static CharacterValidationResult ValidateNickname(string value)
        {
            return ValidateName(value, MinNicknameLength, MaxNicknameLength, "nickname");
        }

        public static CharacterValidationResult ValidateVenueName(string value)
        {
            return ValidateName(value, MinVenueNameLength, MaxVenueNameLength, "venue_name");
        }

        public static CharacterValidationResult ValidateName(string value, int minLength, int maxLength, string prefix)
        {
            var result = new CharacterValidationResult();
            string trimmed = NormalizeName(value);

            if (trimmed.Length == 0)
            {
                result.Add(prefix + "_empty");
                return result;
            }
            if (trimmed.Length < minLength) result.Add(prefix + "_too_short");
            if (trimmed.Length > maxLength) result.Add(prefix + "_too_long");

            for (int i = 0; i < trimmed.Length; i++)
            {
                if (!IsAllowedNameChar(trimmed[i]))
                {
                    result.Add(prefix + "_invalid_characters");
                    break;
                }
            }

            if (!IsAsciiLetter(trimmed[0]))
            {
                result.Add(prefix + "_invalid_start");
            }
            char last = trimmed[trimmed.Length - 1];
            if (!IsAsciiLetter(last) && !IsAsciiDigit(last))
            {
                result.Add(prefix + "_invalid_end");
            }

            return result;
        }

        public static CharacterValidationResult ValidateIndices(CharacterCreationDraft draft)
        {
            var result = new CharacterValidationResult();
            if (draft == null)
            {
                result.Add("draft_missing");
                return result;
            }

            if (draft.Gender != CharacterGender.Male && draft.Gender != CharacterGender.Female)
            {
                result.Add("gender_invalid");
            }
            if (draft.HairIndex < 0 || draft.HairIndex >= CharacterOptionCatalog.HairOptionCount)
            {
                result.Add("hair_index_out_of_range");
            }
            if (draft.FaceIndex < 0 || draft.FaceIndex >= CharacterOptionCatalog.FaceOptionCount)
            {
                result.Add("face_index_out_of_range");
            }
            if (draft.SkinToneIndex < 0 || draft.SkinToneIndex >= CharacterOptionCatalog.SkinToneCount)
            {
                result.Add("skin_tone_index_out_of_range");
            }
            if (draft.OutfitIndex < 0 || draft.OutfitIndex >= CharacterOptionCatalog.StarterOutfitOptionCount)
            {
                result.Add("outfit_index_out_of_range");
            }
            return result;
        }

        public static CharacterValidationResult ValidateSign(CharacterCreationDraft draft)
        {
            var result = new CharacterValidationResult();
            if (draft == null)
            {
                result.Add("draft_missing");
                return result;
            }
            if (!CharacterOptionCatalog.IsSignColorId(draft.SignColorId))
            {
                result.Add("sign_color_unknown");
            }
            if (!CharacterOptionCatalog.IsSignSymbolId(draft.SignSymbolId))
            {
                result.Add("sign_symbol_unknown");
            }
            return result;
        }

        public static CharacterValidationResult ValidateIdentity(CharacterCreationDraft draft)
        {
            var result = new CharacterValidationResult();
            if (draft == null)
            {
                result.Add("draft_missing");
                return result;
            }
            result.AddRange(ValidateDisplayName(draft.DisplayName));
            result.AddRange(ValidateNickname(draft.Nickname));
            result.AddRange(ValidateVenueName(draft.VenueName));
            result.AddRange(ValidateSign(draft));
            return result;
        }

        /// <summary>
        /// Attribute araligi + puan toplami denetimi. requireAllSpent ancak
        /// onay adiminda dogrudur; adim adim UI ara durumda bunu istemez.
        /// </summary>
        public static CharacterValidationResult ValidateAttributes(
            int charisma, int streetSmarts, int cool, int unspentPoints,
            int totalGrantedPoints, bool requireAllSpent)
        {
            var result = new CharacterValidationResult();

            if (charisma < MinAttributeValue || charisma > MaxAttributeValue)
            {
                result.Add("charisma_out_of_range");
            }
            if (streetSmarts < MinAttributeValue || streetSmarts > MaxAttributeValue)
            {
                result.Add("street_smarts_out_of_range");
            }
            if (cool < MinAttributeValue || cool > MaxAttributeValue)
            {
                result.Add("cool_out_of_range");
            }
            if (unspentPoints < 0)
            {
                result.Add("attribute_points_negative");
            }

            int spent = (charisma - BaseAttributeValue)
                      + (streetSmarts - BaseAttributeValue)
                      + (cool - BaseAttributeValue);
            if (spent < 0 || spent + unspentPoints != totalGrantedPoints)
            {
                result.Add("attribute_points_mismatch");
            }
            else if (requireAllSpent && unspentPoints != 0)
            {
                result.Add("attribute_points_unspent");
            }

            return result;
        }

        public static CharacterValidationResult ValidateDraft(CharacterCreationDraft draft, bool requireAttributesComplete)
        {
            return ValidateDraft(draft, requireAttributesComplete, AttributePointsAtCreation);
        }

        public static CharacterValidationResult ValidateDraft(CharacterCreationDraft draft, bool requireAttributesComplete, int totalGrantedPoints)
        {
            var result = new CharacterValidationResult();
            if (draft == null)
            {
                result.Add("draft_missing");
                return result;
            }
            result.AddRange(ValidateIndices(draft));
            result.AddRange(ValidateIdentity(draft));
            result.AddRange(ValidateAttributes(
                draft.Charisma, draft.StreetSmarts, draft.Cool, draft.UnspentPoints,
                totalGrantedPoints, requireAttributesComplete));
            return result;
        }

        public static bool IsAttributeDistributionComplete(CharacterCreationDraft draft)
        {
            if (draft == null) return false;
            return ValidateAttributes(
                draft.Charisma, draft.StreetSmarts, draft.Cool, draft.UnspentPoints,
                AttributePointsAtCreation, true).IsValid;
        }

        private static bool IsAllowedNameChar(char c)
        {
            return IsAsciiLetter(c) || IsAsciiDigit(c) || c == ' ' || c == '-' || c == '\'' || c == '.';
        }

        private static bool IsAsciiLetter(char c)
        {
            return (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z');
        }

        private static bool IsAsciiDigit(char c)
        {
            return c >= '0' && c <= '9';
        }
    }

    /// <summary>
    /// Attribute puani harca/geri al. Degerler 1-5 arasinda kalir; harcanacak
    /// puan yoksa ya da deger tavandaysa islem basarisizdir ve durum degismez.
    /// Hem yaratma taslaginda hem canli PlayerState.Attributes'ta kullanilir.
    /// </summary>
    public static class AttributeAllocator
    {
        public static int GetValue(AttributesState attributes, PlayerAttributeKind kind)
        {
            if (attributes == null) return CharacterValidator.MinAttributeValue;
            switch (kind)
            {
                case PlayerAttributeKind.Charisma: return attributes.Charisma;
                case PlayerAttributeKind.StreetSmarts: return attributes.StreetSmarts;
                case PlayerAttributeKind.Cool: return attributes.Cool;
                default: return CharacterValidator.MinAttributeValue;
            }
        }

        public static int GetValue(CharacterCreationDraft draft, PlayerAttributeKind kind)
        {
            if (draft == null) return CharacterValidator.MinAttributeValue;
            switch (kind)
            {
                case PlayerAttributeKind.Charisma: return draft.Charisma;
                case PlayerAttributeKind.StreetSmarts: return draft.StreetSmarts;
                case PlayerAttributeKind.Cool: return draft.Cool;
                default: return CharacterValidator.MinAttributeValue;
            }
        }

        public static bool TrySpendPoint(AttributesState attributes, PlayerAttributeKind kind)
        {
            if (attributes == null) return false;
            if (attributes.UnspentPoints <= 0) return false;
            if (GetValue(attributes, kind) >= CharacterValidator.MaxAttributeValue) return false;
            SetValue(attributes, kind, GetValue(attributes, kind) + 1);
            attributes.UnspentPoints--;
            return true;
        }

        public static bool TryRefundPoint(AttributesState attributes, PlayerAttributeKind kind)
        {
            if (attributes == null) return false;
            if (GetValue(attributes, kind) <= CharacterValidator.MinAttributeValue) return false;
            SetValue(attributes, kind, GetValue(attributes, kind) - 1);
            attributes.UnspentPoints++;
            return true;
        }

        public static bool TrySpendPoint(CharacterCreationDraft draft, PlayerAttributeKind kind)
        {
            if (draft == null) return false;
            if (draft.UnspentPoints <= 0) return false;
            if (GetValue(draft, kind) >= CharacterValidator.MaxAttributeValue) return false;
            SetValue(draft, kind, GetValue(draft, kind) + 1);
            draft.UnspentPoints--;
            return true;
        }

        public static bool TryRefundPoint(CharacterCreationDraft draft, PlayerAttributeKind kind)
        {
            if (draft == null) return false;
            if (GetValue(draft, kind) <= CharacterValidator.MinAttributeValue) return false;
            SetValue(draft, kind, GetValue(draft, kind) - 1);
            draft.UnspentPoints++;
            return true;
        }

        private static void SetValue(AttributesState attributes, PlayerAttributeKind kind, int value)
        {
            switch (kind)
            {
                case PlayerAttributeKind.Charisma: attributes.Charisma = value; break;
                case PlayerAttributeKind.StreetSmarts: attributes.StreetSmarts = value; break;
                case PlayerAttributeKind.Cool: attributes.Cool = value; break;
            }
        }

        private static void SetValue(CharacterCreationDraft draft, PlayerAttributeKind kind, int value)
        {
            switch (kind)
            {
                case PlayerAttributeKind.Charisma: draft.Charisma = value; break;
                case PlayerAttributeKind.StreetSmarts: draft.StreetSmarts = value; break;
                case PlayerAttributeKind.Cool: draft.Cool = value; break;
            }
        }
    }
}
