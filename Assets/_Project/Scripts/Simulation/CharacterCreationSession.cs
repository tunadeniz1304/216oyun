using System;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>
    /// Yaratma ekrani adim sirasi (WP10 gorevi):
    /// cinsiyet -> gorunum -> isim/mekan -> attribute -> onay.
    /// </summary>
    public enum CharacterCreationStep
    {
        Gender = 0,
        Appearance = 1,
        Identity = 2,
        Attributes = 3,
        Confirm = 4
    }

    /// <summary>
    /// Adim adim ilerleyen saf oturum; UI denetleyicisi (CharacterCreationController)
    /// bunu sarar. Bir adimdan ileri gecis, o adimin dogrulamasindan gecer;
    /// Attribute adimindan gecis tum puanlarin harcanmasini ister.
    /// </summary>
    public class CharacterCreationSession
    {
        private readonly int _attributePointsAtStart;

        public CharacterCreationDraft Draft { get; }
        public CharacterCreationStep Step { get; private set; }

        public CharacterCreationSession()
            : this(CharacterOptionCatalog.CreateDefaultDraft(), CharacterValidator.AttributePointsAtCreation)
        {
        }

        public CharacterCreationSession(CharacterCreationDraft draft, int attributePointsAtStart)
        {
            Draft = draft ?? CharacterOptionCatalog.CreateDefaultDraft();
            _attributePointsAtStart = Math.Max(0, attributePointsAtStart);
            Step = CharacterCreationStep.Gender;
        }

        public bool CanGoBack => Step != CharacterCreationStep.Gender;

        public bool IsComplete
        {
            get
            {
                return Step == CharacterCreationStep.Confirm
                    && CharacterValidator.ValidateDraft(Draft, true, _attributePointsAtStart).IsValid;
            }
        }

        public void SelectGender(CharacterGender gender)
        {
            Draft.Gender = gender;
            Draft.HairIndex = ClampIndex(Draft.HairIndex, CharacterOptionCatalog.HairOptionCount);
            Draft.OutfitIndex = ClampIndex(Draft.OutfitIndex, CharacterOptionCatalog.StarterOutfitOptionCount);
        }

        public CharacterValidationResult ValidateStep(CharacterCreationStep step)
        {
            switch (step)
            {
                case CharacterCreationStep.Gender:
                    return ValidateGenderStep();
                case CharacterCreationStep.Appearance:
                    return CharacterValidator.ValidateIndices(Draft);
                case CharacterCreationStep.Identity:
                    return CharacterValidator.ValidateIdentity(Draft);
                case CharacterCreationStep.Attributes:
                    return CharacterValidator.ValidateAttributes(
                        Draft.Charisma, Draft.StreetSmarts, Draft.Cool, Draft.UnspentPoints,
                        _attributePointsAtStart, true);
                case CharacterCreationStep.Confirm:
                    return CharacterValidator.ValidateDraft(Draft, true, _attributePointsAtStart);
                default:
                    var unknown = new CharacterValidationResult();
                    unknown.Add("step_unknown");
                    return unknown;
            }
        }

        public bool TryAdvance(out CharacterValidationResult result)
        {
            result = ValidateStep(Step);
            if (!result.IsValid) return false;
            if (Step == CharacterCreationStep.Confirm) return false;
            Step = (CharacterCreationStep)((int)Step + 1);
            return true;
        }

        public bool GoBack()
        {
            if (!CanGoBack) return false;
            Step = (CharacterCreationStep)((int)Step - 1);
            return true;
        }

        public bool TrySpendPoint(PlayerAttributeKind kind)
        {
            return AttributeAllocator.TrySpendPoint(Draft, kind);
        }

        public bool TryRefundPoint(PlayerAttributeKind kind)
        {
            return AttributeAllocator.TryRefundPoint(Draft, kind);
        }

        /// <summary>
        /// Taslagi dogrulayip PlayerState'e yazar. Basarisizsa durum
        /// degismez (yarim karakter yazilmaz).
        /// </summary>
        public bool TryConfirm(GameState state, out CharacterValidationResult result)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            result = CharacterValidator.ValidateDraft(Draft, true, _attributePointsAtStart);
            if (!result.IsValid) return false;
            Draft.ApplyToPlayer(state.Player);
            return true;
        }

        /// <summary>
        /// Secilen mekan adini ilk mekana tasir (tabela rengi/sembolunu
        /// sozlesmede alan olmadigi icin cagiran taslaktan okur).
        /// </summary>
        public bool TryApplyVenueName(VenueInstanceState venue, out CharacterValidationResult result)
        {
            if (venue == null) throw new ArgumentNullException(nameof(venue));
            result = CharacterValidator.ValidateIdentity(Draft);
            if (!result.IsValid) return false;
            Draft.ApplyToVenue(venue);
            return true;
        }

        private CharacterValidationResult ValidateGenderStep()
        {
            var result = new CharacterValidationResult();
            if (Draft.Gender != CharacterGender.Male && Draft.Gender != CharacterGender.Female)
            {
                result.Add("gender_invalid");
            }
            return result;
        }

        private static int ClampIndex(int index, int count)
        {
            if (index < 0) return 0;
            if (index >= count) return count - 1;
            return index;
        }
    }
}
