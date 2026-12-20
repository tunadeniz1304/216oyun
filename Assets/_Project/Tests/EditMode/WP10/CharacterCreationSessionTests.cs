using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP10
{
    [TestFixture]
    public class CharacterCreationSessionTests
    {
        [Test]
        public void Session_StartsAtGenderStepWithDefaultDraft()
        {
            var session = new CharacterCreationSession();
            Assert.That(session.Step, Is.EqualTo(CharacterCreationStep.Gender));
            Assert.That(session.CanGoBack, Is.False);
            Assert.That(session.GoBack(), Is.False);
            Assert.That(session.Draft.Gender, Is.EqualTo(CharacterGender.Male));
        }

        [Test]
        public void GenderStep_InvalidGenderBlocksAdvance()
        {
            var session = new CharacterCreationSession();
            session.SelectGender(CharacterGender.Any);

            Assert.That(session.TryAdvance(out CharacterValidationResult result), Is.False);
            Assert.That(result.HasError("gender_invalid"), Is.True);
            Assert.That(session.Step, Is.EqualTo(CharacterCreationStep.Gender));
        }

        [Test]
        public void AppearanceStep_InvalidIndexBlocksAdvance()
        {
            var session = new CharacterCreationSession();
            Assert.That(session.TryAdvance(out _), Is.True); // Gender -> Appearance
            session.Draft.HairIndex = 9;

            Assert.That(session.TryAdvance(out CharacterValidationResult result), Is.False);
            Assert.That(result.HasError("hair_index_out_of_range"), Is.True);
            Assert.That(session.Step, Is.EqualTo(CharacterCreationStep.Appearance));
        }

        [Test]
        public void IdentityStep_RequiresValidNames()
        {
            var session = new CharacterCreationSession();
            session.TryAdvance(out _);
            session.TryAdvance(out _);
            Assert.That(session.Step, Is.EqualTo(CharacterCreationStep.Identity));

            // Varsayilan isimler bos: gecilemez.
            Assert.That(session.TryAdvance(out CharacterValidationResult blocked), Is.False);
            Assert.That(blocked.HasError("display_name_empty"), Is.True);

            session.Draft.DisplayName = "Jack Mercer";
            session.Draft.Nickname = "Joker";
            session.Draft.VenueName = "Velvet Ace";
            Assert.That(session.TryAdvance(out _), Is.True);
            Assert.That(session.Step, Is.EqualTo(CharacterCreationStep.Attributes));
        }

        [Test]
        public void AttributesStep_RequiresSpendingAllPoints()
        {
            var session = AdvanceToAttributes();

            Assert.That(session.TryAdvance(out CharacterValidationResult result), Is.False);
            Assert.That(result.HasError("attribute_points_unspent"), Is.True);
            Assert.That(session.Step, Is.EqualTo(CharacterCreationStep.Attributes));

            session.TrySpendPoint(PlayerAttributeKind.Charisma);
            session.TrySpendPoint(PlayerAttributeKind.Cool);
            Assert.That(session.TryAdvance(out _), Is.True);
            Assert.That(session.Step, Is.EqualTo(CharacterCreationStep.Confirm));
        }

        [Test]
        public void GoBack_FromConfirmReturnsToAttributes()
        {
            var session = AdvanceToAttributes();
            session.TrySpendPoint(PlayerAttributeKind.StreetSmarts);
            session.TrySpendPoint(PlayerAttributeKind.StreetSmarts);
            session.TryAdvance(out _);
            Assert.That(session.Step, Is.EqualTo(CharacterCreationStep.Confirm));

            Assert.That(session.GoBack(), Is.True);
            Assert.That(session.Step, Is.EqualTo(CharacterCreationStep.Attributes));
        }

        [Test]
        public void FullWalkthrough_ConfirmAppliesToPlayer()
        {
            var session = AdvanceToAttributes();
            session.SelectGender(CharacterGender.Female);
            session.Draft.HairIndex = 2;
            session.Draft.SkinToneIndex = 2;
            session.TrySpendPoint(PlayerAttributeKind.Cool);
            session.TrySpendPoint(PlayerAttributeKind.Charisma);
            Assert.That(session.TryAdvance(out _), Is.True);

            var state = new GameState();
            bool ok = session.TryConfirm(state, out CharacterValidationResult result);

            Assert.That(ok, Is.True, string.Join(",", result.Errors));
            Assert.That(state.Player.DisplayName, Is.EqualTo("Jack Mercer"));
            Assert.That(state.Player.Gender, Is.EqualTo(CharacterGender.Female));
            Assert.That(state.Player.HairId, Is.EqualTo("hair_f_03"));
            Assert.That(state.Player.SkinToneId, Is.EqualTo("skin_dark"));
            Assert.That(state.Player.Attributes.Charisma, Is.EqualTo(2));
            Assert.That(state.Player.Attributes.Cool, Is.EqualTo(2));
            Assert.That(state.Player.Attributes.UnspentPoints, Is.EqualTo(0));
            Assert.That(CharacterWardrobe.IsEquipped(state.Player, "starter_outfit_f_01"), Is.True);
        }

        [Test]
        public void FailedConfirm_LeavesPlayerUntouched()
        {
            var session = new CharacterCreationSession(); // isimler bos, puanlar harcanmamis
            var state = new GameState();
            state.Player.DisplayName = "Original";
            state.Player.HairId = "hair_m_02";

            bool ok = session.TryConfirm(state, out _);

            Assert.That(ok, Is.False);
            Assert.That(state.Player.DisplayName, Is.EqualTo("Original"));
            Assert.That(state.Player.HairId, Is.EqualTo("hair_m_02"));
        }

        [Test]
        public void SelectGender_ClampsIndices()
        {
            var session = new CharacterCreationSession();
            session.Draft.HairIndex = 99;
            session.SelectGender(CharacterGender.Female);
            Assert.That(session.Draft.HairIndex, Is.EqualTo(CharacterOptionCatalog.HairOptionCount - 1));
        }

        private static CharacterCreationSession AdvanceToAttributes()
        {
            var session = new CharacterCreationSession();
            session.TryAdvance(out _); // Gender
            session.TryAdvance(out _); // Appearance
            session.Draft.DisplayName = "Jack Mercer";
            session.Draft.Nickname = "Joker";
            session.Draft.VenueName = "Velvet Ace";
            session.TryAdvance(out _); // Identity
            return session;
        }
    }

    [TestFixture]
    public class CharacterPerkCatalogTests
    {
        [Test]
        public void ExamplePerks_HaveFiveMasterPerks_NoGamblingPerk()
        {
            var perks = CharacterPerkCatalog.CreateExamplePerks();
            Assert.That(perks.Count, Is.EqualTo(5));

            var codes = new System.Collections.Generic.HashSet<string>();
            foreach (PerkDefinitionData perk in perks)
            {
                Assert.That(codes.Add(perk.Code), Is.True, "duplicate code " + perk.Code);
                Assert.That(perk.Wave, Is.EqualTo(3));
                Assert.That(perk.DisplayNameEn, Is.Not.Empty);
            }

            Assert.That(codes.Contains("bargain_hunter"), Is.True);
            Assert.That(codes.Contains("police_friend"), Is.True);
            // PT19-01: kumarla ilgili tek perk (mini oyun bahis limiti) kaldirildi.
            Assert.That(codes.Contains("daredevil"), Is.False);
            Assert.That(CharacterPerkCatalog.GetByCode("daredevil"), Is.Null);
        }

        [Test]
        public void GetByCode_UnknownReturnsNull()
        {
            Assert.That(CharacterPerkCatalog.GetByCode("bargain_hunter").Id, Is.EqualTo("perk_bargain_hunter"));
            Assert.That(CharacterPerkCatalog.GetByCode("nope"), Is.Null);
        }
    }
}
