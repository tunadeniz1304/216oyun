using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.UXDEF
{
    [TestFixture]
    public class CharacterRandomizerTests
    {
        [Test]
        public void FillMissingNames_PreservesAllOtherChoices()
        {
            var draft = CharacterRandomizer.RandomizeDraft(null, new SystemRandomSource(31), 2);
            var expected = CharacterRandomizer.RandomizeDraft(null, new SystemRandomSource(31), 2);
            draft.Nickname = " ";
            draft.VenueName = "";
            CharacterRandomizer.FillMissingNames(draft, new SystemRandomSource(17));
            Assert.That(CharacterValidator.ValidateIdentity(draft).IsValid, Is.True);
            expected.Nickname = draft.Nickname;
            expected.VenueName = draft.VenueName;
            AssertDraftsEqual(expected, draft);
        }

        private static void AssertDraftsEqual(CharacterCreationDraft a, CharacterCreationDraft b)
        {
            Assert.That(b.Gender, Is.EqualTo(a.Gender));
            Assert.That(b.HairIndex, Is.EqualTo(a.HairIndex));
            Assert.That(b.FaceIndex, Is.EqualTo(a.FaceIndex));
            Assert.That(b.SkinToneIndex, Is.EqualTo(a.SkinToneIndex));
            Assert.That(b.OutfitIndex, Is.EqualTo(a.OutfitIndex));
            Assert.That(b.DisplayName, Is.EqualTo(a.DisplayName));
            Assert.That(b.Nickname, Is.EqualTo(a.Nickname));
            Assert.That(b.VenueName, Is.EqualTo(a.VenueName));
            Assert.That(b.SignColorId, Is.EqualTo(a.SignColorId));
            Assert.That(b.SignSymbolId, Is.EqualTo(a.SignSymbolId));
            Assert.That(b.Charisma, Is.EqualTo(a.Charisma));
            Assert.That(b.StreetSmarts, Is.EqualTo(a.StreetSmarts));
            Assert.That(b.Cool, Is.EqualTo(a.Cool));
            Assert.That(b.UnspentPoints, Is.EqualTo(a.UnspentPoints));
        }

        [Test]
        public void Randomize_SameSeedProducesIdenticalDraft()
        {
            CharacterCreationDraft first = CharacterRandomizer.RandomizeDraft(
                CharacterOptionCatalog.CreateDefaultDraft(), new SystemRandomSource(42), 2);
            CharacterCreationDraft second = CharacterRandomizer.RandomizeDraft(
                CharacterOptionCatalog.CreateDefaultDraft(), new SystemRandomSource(42), 2);

            AssertDraftsEqual(first, second);
        }

        [Test]
        public void Randomize_DistributesAllPointsAndValidates()
        {
            CharacterCreationDraft draft = CharacterRandomizer.RandomizeDraft(
                CharacterOptionCatalog.CreateDefaultDraft(), new SystemRandomSource(7), 2);

            Assert.That(draft.UnspentPoints, Is.EqualTo(0));
            Assert.That(draft.SpentAttributePoints, Is.EqualTo(2));
            Assert.That(draft.Charisma, Is.InRange(1, 5));
            Assert.That(draft.StreetSmarts, Is.InRange(1, 5));
            Assert.That(draft.Cool, Is.InRange(1, 5));
            Assert.That(CharacterValidator.ValidateDraft(draft, true).IsValid, Is.True,
                string.Join(",", CharacterValidator.ValidateDraft(draft, true).Errors));
        }

        [Test]
        public void Randomize_KeepsTypedNames()
        {
            CharacterCreationDraft draft = CharacterOptionCatalog.CreateDefaultDraft();
            draft.DisplayName = "Custom Name";
            draft.Nickname = "Chief";
            draft.VenueName = "My Joint";

            CharacterRandomizer.RandomizeDraft(draft, new SystemRandomSource(3), 2);

            Assert.That(draft.DisplayName, Is.EqualTo("Custom Name"));
            Assert.That(draft.Nickname, Is.EqualTo("Chief"));
            Assert.That(draft.VenueName, Is.EqualTo("My Joint"));
        }

        [Test]
        public void Randomize_ManySeedsStayInRange()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                CharacterCreationDraft draft = CharacterRandomizer.RandomizeDraft(
                    CharacterOptionCatalog.CreateDefaultDraft(), new SystemRandomSource(seed), 2);

                Assert.That(draft.HairIndex, Is.InRange(0, CharacterOptionCatalog.HairOptionCount - 1), "seed " + seed);
                Assert.That(draft.FaceIndex, Is.InRange(0, CharacterOptionCatalog.FaceOptionCount - 1), "seed " + seed);
                Assert.That(draft.SkinToneIndex, Is.InRange(0, CharacterOptionCatalog.SkinToneCount - 1), "seed " + seed);
                Assert.That(draft.OutfitIndex, Is.InRange(0, CharacterOptionCatalog.StarterOutfitOptionCount - 1), "seed " + seed);
                Assert.That(draft.ResolvedHairId, Is.Not.Empty, "seed " + seed);
                Assert.That(CharacterValidator.ValidateDraft(draft, true).IsValid, Is.True, "seed " + seed);
            }
        }

        [Test]
        public void Copy_StepLabelsAndAttributeDescriptionsAreEnglish()
        {
            Assert.That(CharacterCreationCopy.FormatStepLabel(CharacterCreationStep.Gender),
                Is.EqualTo("Step 1 of 5 — Gender"));
            Assert.That(CharacterCreationCopy.FormatStepLabel(CharacterCreationStep.Appearance),
                Is.EqualTo("Step 2 of 5 — Appearance"));
            Assert.That(CharacterCreationCopy.FormatStepLabel(CharacterCreationStep.Confirm),
                Is.EqualTo("Step 5 of 5 — Confirm"));
            Assert.That(CharacterCreationCopy.FormatStepIndicator(CharacterCreationStep.Identity),
                Does.Contain("[>]"));

            Assert.That(CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.Charisma),
                Does.Contain("bribes"));
            Assert.That(CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.StreetSmarts),
                Does.Contain("cheats"));
            // D-29: oyuncu mini oyun bahis limiti kalkti; Cool metni limiti anmaz.
            Assert.That(CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.Cool),
                Does.Contain("pressure").And.Not.Contain("bet limit"));

            Assert.That(CharacterCreationCopy.GetSkinToneLabelEn(0), Is.EqualTo("Light"));
            Assert.That(CharacterCreationCopy.GetSkinToneLabelEn(1), Is.EqualTo("Medium"));
            Assert.That(CharacterCreationCopy.GetSkinToneLabelEn(2), Is.EqualTo("Dark"));
        }
    }
}
