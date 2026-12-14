using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP10
{
    [TestFixture]
    public class CharacterValidatorTests
    {
        [Test]
        public void ValidEnglishNames_Pass()
        {
            Assert.That(CharacterValidator.ValidateDisplayName("Jack Mercer").IsValid, Is.True);
            Assert.That(CharacterValidator.ValidateNickname("Joker").IsValid, Is.True);
            Assert.That(CharacterValidator.ValidateVenueName("Velvet Ace Club").IsValid, Is.True);
        }

        [Test]
        public void Names_AllowApostropheHyphenDigitInside()
        {
            Assert.That(CharacterValidator.ValidateDisplayName("O'Brien").IsValid, Is.True);
            Assert.That(CharacterValidator.ValidateNickname("Mary-Jane").IsValid, Is.True);
            Assert.That(CharacterValidator.ValidateVenueName("Ace 2").IsValid, Is.True);
        }

        [Test]
        public void Names_AreTrimmedBeforeChecks()
        {
            Assert.That(CharacterValidator.ValidateDisplayName("  Jack  ").IsValid, Is.True);
        }

        [Test]
        public void TurkishCharacters_AreRejected()
        {
            CharacterValidationResult result = CharacterValidator.ValidateDisplayName("Şahin");
            Assert.That(result.IsValid, Is.False);
            Assert.That(result.HasError("display_name_invalid_characters"), Is.True);

            CharacterValidationResult nick = CharacterValidator.ValidateNickname("Kralı");
            Assert.That(nick.HasError("nickname_invalid_characters"), Is.True);
        }

        [Test]
        public void EmptyNames_AreRejected()
        {
            Assert.That(CharacterValidator.ValidateDisplayName("   ").HasError("display_name_empty"), Is.True);
            Assert.That(CharacterValidator.ValidateNickname("").HasError("nickname_empty"), Is.True);
            Assert.That(CharacterValidator.ValidateVenueName(null).HasError("venue_name_empty"), Is.True);
        }

        [Test]
        public void TooShortAndTooLongNames_AreRejected()
        {
            Assert.That(CharacterValidator.ValidateDisplayName("A").HasError("display_name_too_short"), Is.True);
            Assert.That(CharacterValidator.ValidateDisplayName("Abcdefghijklmnopq").HasError("display_name_too_long"), Is.True);
            Assert.That(CharacterValidator.ValidateNickname("Abcdefghijklm").HasError("nickname_too_long"), Is.True);
            Assert.That(CharacterValidator.ValidateVenueName("Ab").HasError("venue_name_too_short"), Is.True);
            Assert.That(CharacterValidator.ValidateVenueName("Abcdefghijklmnopqrstuvwxy").HasError("venue_name_too_long"), Is.True);
        }

        [Test]
        public void InvalidNameCharacters_AreRejected()
        {
            Assert.That(CharacterValidator.ValidateDisplayName("Jack!").HasError("display_name_invalid_characters"), Is.True);
            Assert.That(CharacterValidator.ValidateNickname("Jack_M").HasError("nickname_invalid_characters"), Is.True);
            Assert.That(CharacterValidator.ValidateVenueName("Ace*Club").HasError("venue_name_invalid_characters"), Is.True);
        }

        [Test]
        public void NameStartAndEndRules_AreEnforced()
        {
            Assert.That(CharacterValidator.ValidateDisplayName("1Jack").HasError("display_name_invalid_start"), Is.True);
            Assert.That(CharacterValidator.ValidateDisplayName("Jack-").HasError("display_name_invalid_end"), Is.True);
            Assert.That(CharacterValidator.ValidateNickname("Joker'").HasError("nickname_invalid_end"), Is.True);
        }

        [Test]
        public void InvalidIndices_AreRejected()
        {
            var draft = CharacterOptionCatalog.CreateDefaultDraft();
            draft.HairIndex = 4;
            draft.FaceIndex = -1;
            draft.SkinToneIndex = 3;
            draft.OutfitIndex = 2;

            CharacterValidationResult result = CharacterValidator.ValidateIndices(draft);
            Assert.That(result.HasError("hair_index_out_of_range"), Is.True);
            Assert.That(result.HasError("face_index_out_of_range"), Is.True);
            Assert.That(result.HasError("skin_tone_index_out_of_range"), Is.True);
            Assert.That(result.HasError("outfit_index_out_of_range"), Is.True);
        }

        [Test]
        public void GenderAny_IsRejectedForCreation()
        {
            var draft = CharacterOptionCatalog.CreateDefaultDraft();
            draft.Gender = CharacterGender.Any;
            Assert.That(CharacterValidator.ValidateIndices(draft).HasError("gender_invalid"), Is.True);
        }

        [Test]
        public void UnknownSignChoices_AreRejected()
        {
            var draft = CharacterOptionCatalog.CreateDefaultDraft();
            draft.SignColorId = "sign_pink";
            draft.SignSymbolId = "symbol_skull";

            CharacterValidationResult result = CharacterValidator.ValidateSign(draft);
            Assert.That(result.HasError("sign_color_unknown"), Is.True);
            Assert.That(result.HasError("sign_symbol_unknown"), Is.True);
        }

        [Test]
        public void AttributeRange_IsEnforced()
        {
            CharacterValidationResult result = CharacterValidator.ValidateAttributes(6, 1, 1, 0, 2, false);
            Assert.That(result.HasError("charisma_out_of_range"), Is.True);

            CharacterValidationResult low = CharacterValidator.ValidateAttributes(1, 0, 1, 2, 2, false);
            Assert.That(low.HasError("street_smarts_out_of_range"), Is.True);
        }

        [Test]
        public void AttributePointMismatch_IsRejected()
        {
            // Harcanan 2 + kalan 2 = 4, verilen toplam 2 degil.
            CharacterValidationResult result = CharacterValidator.ValidateAttributes(3, 1, 1, 2, 2, false);
            Assert.That(result.HasError("attribute_points_mismatch"), Is.True);
        }

        [Test]
        public void UnspentPoints_OnlyFailWhenCompleteRequired()
        {
            CharacterValidationResult partial = CharacterValidator.ValidateAttributes(2, 1, 1, 1, 2, false);
            Assert.That(partial.IsValid, Is.True);

            CharacterValidationResult required = CharacterValidator.ValidateAttributes(2, 1, 1, 1, 2, true);
            Assert.That(required.HasError("attribute_points_unspent"), Is.True);
            Assert.That(required.IsValid, Is.False);
        }

        [Test]
        public void SpendAndRefund_OnDraft()
        {
            var draft = CharacterOptionCatalog.CreateDefaultDraft();

            Assert.That(AttributeAllocator.TrySpendPoint(draft, PlayerAttributeKind.Charisma), Is.True);
            Assert.That(draft.Charisma, Is.EqualTo(2));
            Assert.That(draft.UnspentPoints, Is.EqualTo(1));

            Assert.That(AttributeAllocator.TrySpendPoint(draft, PlayerAttributeKind.Charisma), Is.True);
            Assert.That(draft.Charisma, Is.EqualTo(3));
            Assert.That(draft.UnspentPoints, Is.EqualTo(0));

            // Puan kalmadi: ucuncu harcama basarisiz, durum ayni.
            Assert.That(AttributeAllocator.TrySpendPoint(draft, PlayerAttributeKind.Cool), Is.False);
            Assert.That(draft.Cool, Is.EqualTo(1));

            Assert.That(AttributeAllocator.TryRefundPoint(draft, PlayerAttributeKind.Charisma), Is.True);
            Assert.That(draft.Charisma, Is.EqualTo(2));
            Assert.That(draft.UnspentPoints, Is.EqualTo(1));
        }

        [Test]
        public void Spend_BeyondMaxValueFails()
        {
            var draft = CharacterOptionCatalog.CreateDefaultDraft();
            draft.Charisma = 5;
            draft.UnspentPoints = 3;

            Assert.That(AttributeAllocator.TrySpendPoint(draft, PlayerAttributeKind.Charisma), Is.False);
            Assert.That(draft.Charisma, Is.EqualTo(5));
            Assert.That(draft.UnspentPoints, Is.EqualTo(3));
        }

        [Test]
        public void Refund_BelowMinValueFails()
        {
            var draft = CharacterOptionCatalog.CreateDefaultDraft();

            Assert.That(AttributeAllocator.TryRefundPoint(draft, PlayerAttributeKind.Cool), Is.False);
            Assert.That(draft.Cool, Is.EqualTo(1));
            Assert.That(draft.UnspentPoints, Is.EqualTo(2));
        }

        [Test]
        public void SpendAndRefund_OnPlayerAttributesState()
        {
            var attributes = new AttributesState();
            Assert.That(AttributeAllocator.TrySpendPoint(attributes, PlayerAttributeKind.StreetSmarts), Is.True);
            Assert.That(attributes.StreetSmarts, Is.EqualTo(2));
            Assert.That(attributes.UnspentPoints, Is.EqualTo(1));
            Assert.That(AttributeAllocator.TryRefundPoint(attributes, PlayerAttributeKind.StreetSmarts), Is.True);
            Assert.That(attributes.StreetSmarts, Is.EqualTo(1));
            Assert.That(attributes.UnspentPoints, Is.EqualTo(2));
        }

        [Test]
        public void FullDistribution_IsComplete()
        {
            var draft = CharacterOptionCatalog.CreateDefaultDraft();
            AttributeAllocator.TrySpendPoint(draft, PlayerAttributeKind.Charisma);
            AttributeAllocator.TrySpendPoint(draft, PlayerAttributeKind.Cool);

            Assert.That(CharacterValidator.IsAttributeDistributionComplete(draft), Is.True);
            Assert.That(draft.SpentAttributePoints, Is.EqualTo(2));
        }
    }
}
