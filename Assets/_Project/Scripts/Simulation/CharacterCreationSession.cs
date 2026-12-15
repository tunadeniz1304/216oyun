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
        private string _selectedOriginId;

        public CharacterCreationDraft Draft { get; }
        public CharacterCreationStep Step { get; private set; }

        /// <summary>FIX-19: secili koken Id'si (henuz secilmediyse bos).</summary>
        public string SelectedOriginId => _selectedOriginId ?? "";

        /// <summary>Koken bonusunun nitelik degerine ekledigi ek puan (0/1).</summary>
        public int OriginBonusPoints => CharacterOriginCatalog.IsValidId(_selectedOriginId) ? 1 : 0;

        /// <summary>Toplam verilen nitelik puani = baslangic puani + koken bonusu.</summary>
        public int TotalGrantedPoints => _attributePointsAtStart + OriginBonusPoints;

        public CharacterCreationSession()
            : this(CharacterOptionCatalog.CreateDefaultDraft(), CharacterValidator.AttributePointsAtCreation)
        {
        }

        public CharacterCreationSession(CharacterCreationDraft draft, int attributePointsAtStart)
        {
            Draft = draft ?? CharacterOptionCatalog.CreateDefaultDraft();
            _attributePointsAtStart = Math.Max(0, attributePointsAtStart);
            _selectedOriginId = CharacterOriginCatalog.IsValidId(Draft.OriginId) ? Draft.OriginId : "";
            Step = CharacterCreationStep.Gender;
        }

        public bool CanGoBack => Step != CharacterCreationStep.Gender;

        public bool IsComplete
        {
            get
            {
                return Step == CharacterCreationStep.Confirm
                    && CharacterValidator.ValidateDraft(Draft, true, TotalGrantedPoints).IsValid;
            }
        }

        /// <summary>
        /// FIX-19: koken secer. Onceki kokenin +1 bonusu ilgili nitelikten
        /// geri alinir, yeni kokenin niteligine +1 eklenir; UnspentPoints ve
        /// oyuncunun harcadigi puanlar degismez. Bilinmeyen Id reddedilir.
        /// </summary>
        public bool SelectOrigin(string originId)
        {
            CharacterOriginOption next = CharacterOriginCatalog.Find(originId);
            if (next == null) return false;
            if (_selectedOriginId == next.Id)
            {
                Draft.OriginId = next.Id;
                return true;
            }

            CharacterOriginOption previous = CharacterOriginCatalog.Find(_selectedOriginId);
            if (previous != null && previous.BonusAttribute == next.BonusAttribute)
            {
                _selectedOriginId = next.Id;
                Draft.OriginId = next.Id;
                return true;
            }

            int targetValue = CharacterOriginCatalog.GetAttribute(Draft, next.BonusAttribute);
            if (targetValue >= CharacterValidator.MaxAttributeValue) return false;

            if (previous != null)
            {
                int previousValue = CharacterOriginCatalog.GetAttribute(Draft, previous.BonusAttribute);
                CharacterOriginCatalog.SetAttribute(Draft, previous.BonusAttribute,
                    Math.Max(CharacterValidator.MinAttributeValue, previousValue - 1));
            }
            CharacterOriginCatalog.SetAttribute(Draft, next.BonusAttribute, targetValue + 1);
            _selectedOriginId = next.Id;
            Draft.OriginId = next.Id;
            return true;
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
                        TotalGrantedPoints, true);
                case CharacterCreationStep.Confirm:
                    return CharacterValidator.ValidateDraft(Draft, true, TotalGrantedPoints);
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
            // FIX-19: koken bonusu harcanmis puan gibi geri alinamaz; taban
            // deger ilgili nitelikte 1 + koken bonusu (1 veya 2) olur.
            if (Draft == null) return false;
            int minimum = CharacterValidator.MinAttributeValue
                + CharacterOriginCatalog.GetAttributeBonus(_selectedOriginId, kind);
            int current = CharacterOriginCatalog.GetAttribute(Draft, kind);
            if (current <= minimum) return false;
            CharacterOriginCatalog.SetAttribute(Draft, kind, current - 1);
            Draft.UnspentPoints++;
            return true;
        }

        /// <summary>
        /// Taslagi dogrulayip PlayerState'e yazar. Basarisizsa durum
        /// degismez (yarim karakter yazilmaz).
        /// </summary>
        public bool TryConfirm(GameState state, out CharacterValidationResult result)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            result = CharacterValidator.ValidateDraft(Draft, true, TotalGrantedPoints);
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
