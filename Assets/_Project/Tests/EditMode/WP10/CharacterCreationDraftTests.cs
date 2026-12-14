using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP10
{
    [TestFixture]
    public class CharacterCreationDraftTests
    {
        [Test]
        public void DefaultDraft_MatchesWave1Defaults()
        {
            CharacterCreationDraft draft = CharacterOptionCatalog.CreateDefaultDraft();

            Assert.That(draft.Gender, Is.EqualTo(CharacterGender.Male));
            Assert.That(draft.HairIndex, Is.EqualTo(0));
            Assert.That(draft.FaceIndex, Is.EqualTo(0));
            Assert.That(draft.SkinToneIndex, Is.EqualTo(1));
            Assert.That(draft.OutfitIndex, Is.EqualTo(0));
            Assert.That(draft.Charisma, Is.EqualTo(1));
            Assert.That(draft.StreetSmarts, Is.EqualTo(1));
            Assert.That(draft.Cool, Is.EqualTo(1));
            Assert.That(draft.UnspentPoints, Is.EqualTo(2));
            Assert.That(draft.ResolvedHairId, Is.EqualTo("hair_m_01"));
            Assert.That(draft.ResolvedFaceId, Is.EqualTo("face_01"));
            Assert.That(draft.ResolvedSkinToneId, Is.EqualTo("skin_medium"));
            Assert.That(draft.ResolvedStarterOutfitId, Is.EqualTo("starter_outfit_m_01"));
        }

        [Test]
        public void DefaultDraft_HasValidIndicesAndSign()
        {
            CharacterCreationDraft draft = CharacterOptionCatalog.CreateDefaultDraft();
            Assert.That(CharacterValidator.ValidateIndices(draft).IsValid, Is.True);
            Assert.That(CharacterValidator.ValidateSign(draft).IsValid, Is.True);
        }

        [Test]
        public void FemaleDraft_ResolvesFemaleHairAndOutfit()
        {
            var draft = new CharacterCreationDraft
            {
                Gender = CharacterGender.Female,
                HairIndex = 3,
                FaceIndex = 2,
                SkinToneIndex = 2,
                OutfitIndex = 1
            };

            Assert.That(draft.ResolvedHairId, Is.EqualTo("hair_f_04"));
            Assert.That(draft.ResolvedFaceId, Is.EqualTo("face_03"));
            Assert.That(draft.ResolvedSkinToneId, Is.EqualTo("skin_dark"));
            Assert.That(draft.ResolvedStarterOutfitId, Is.EqualTo("starter_outfit_f_02"));
        }

        [Test]
        public void OutOfRangeIndices_ResolveToEmpty()
        {
            Assert.That(CharacterOptionCatalog.ResolveHairId(CharacterGender.Male, 4), Is.EqualTo(""));
            Assert.That(CharacterOptionCatalog.ResolveFaceId(-1), Is.EqualTo(""));
            Assert.That(CharacterOptionCatalog.ResolveSkinToneId(3), Is.EqualTo(""));
            Assert.That(CharacterOptionCatalog.ResolveStarterOutfitId(CharacterGender.Any, 0), Is.EqualTo(""));
        }

        [Test]
        public void SkinTones_HaveArtRequestHexesAndMediumBaseTint()
        {
            SkinToneOption light = CharacterOptionCatalog.GetSkinTone(0);
            SkinToneOption medium = CharacterOptionCatalog.GetSkinTone(1);
            SkinToneOption dark = CharacterOptionCatalog.GetSkinTone(2);

            Assert.That(light.Hex, Is.EqualTo("F2C9A0"));
            Assert.That(medium.Hex, Is.EqualTo("CF9A5F"));
            Assert.That(dark.Hex, Is.EqualTo("8D5A33"));
            Assert.That(medium.TintR, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(medium.TintG, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(medium.TintB, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(light.TintR, Is.GreaterThan(1f));
            Assert.That(dark.TintR, Is.LessThan(1f));
            Assert.That(dark.TintB, Is.LessThan(1f));
        }

        [Test]
        public void ApplyToPlayer_WritesIdsAttributesAndStarterOutfit()
        {
            var draft = new CharacterCreationDraft
            {
                Gender = CharacterGender.Female,
                HairIndex = 1,
                FaceIndex = 1,
                SkinToneIndex = 0,
                OutfitIndex = 1,
                DisplayName = "  Jack Mercer ",
                Nickname = "Joker",
                VenueName = "Velvet Ace",
                Charisma = 2,
                StreetSmarts = 1,
                Cool = 2,
                UnspentPoints = 0
            };
            var player = new PlayerState();

            draft.ApplyToPlayer(player);

            Assert.That(player.DisplayName, Is.EqualTo("Jack Mercer"));
            Assert.That(player.Nickname, Is.EqualTo("Joker"));
            Assert.That(player.Gender, Is.EqualTo(CharacterGender.Female));
            Assert.That(player.HairId, Is.EqualTo("hair_f_02"));
            Assert.That(player.FaceId, Is.EqualTo("face_02"));
            Assert.That(player.SkinToneId, Is.EqualTo("skin_light"));
            Assert.That(player.OwnedOutfitIds, Does.Contain("starter_outfit_f_02"));
            Assert.That(player.EquippedOutfitIds, Does.Contain("starter_outfit_f_02"));
            Assert.That(player.EquippedOutfitIds, Does.Not.Contain("starter_outfit_f_01"));
            Assert.That(player.Attributes.Charisma, Is.EqualTo(2));
            Assert.That(player.Attributes.Cool, Is.EqualTo(2));
            Assert.That(player.Attributes.UnspentPoints, Is.EqualTo(0));
            Assert.That(player.CheatSkill, Is.EqualTo(1));
        }

        [Test]
        public void ApplyToVenue_SetsVenueDisplayNameTrimmed()
        {
            var draft = new CharacterCreationDraft { VenueName = "  Velvet Ace  " };
            var venue = new VenueInstanceState();

            draft.ApplyToVenue(venue);

            Assert.That(venue.DisplayName, Is.EqualTo("Velvet Ace"));
        }

        [Test]
        public void FreshPlayerState_HasCreationDefaults()
        {
            var player = new PlayerState();
            Assert.That(player.Gender, Is.EqualTo(CharacterGender.Male));
            Assert.That(player.Attributes.Charisma, Is.EqualTo(1));
            Assert.That(player.Attributes.StreetSmarts, Is.EqualTo(1));
            Assert.That(player.Attributes.Cool, Is.EqualTo(1));
            Assert.That(player.Attributes.UnspentPoints, Is.EqualTo(2));
            Assert.That(player.CheatSkill, Is.EqualTo(1));
        }

        [Test]
        public void Wave1OutfitDefinitions_CountsAndUniqueIds()
        {
            List<OutfitDefinitionData> wave1 = CharacterOptionCatalog.CreateWave1OutfitDefinitions();
            Assert.That(wave1.Count, Is.EqualTo(12)); // 8 sac + 4 baslangic

            var ids = new HashSet<string>();
            foreach (OutfitDefinitionData outfit in wave1)
            {
                Assert.That(ids.Add(outfit.Id), Is.True, "duplicate id " + outfit.Id);
                Assert.That(outfit.Wave, Is.EqualTo(1));
            }
        }

        [Test]
        public void Wave2ShopDefinitions_CountsAndSlots()
        {
            List<OutfitDefinitionData> wave2 = CharacterOptionCatalog.CreateWave2ShopOutfitDefinitions();
            Assert.That(wave2.Count, Is.EqualTo(12)); // 6 parca x 2 varyant

            var ids = new HashSet<string>();
            foreach (OutfitDefinitionData outfit in wave2)
            {
                Assert.That(ids.Add(outfit.Id), Is.True, "duplicate id " + outfit.Id);
                Assert.That(outfit.Wave, Is.EqualTo(2));
                Assert.That(outfit.IsStarter, Is.False);
            }
        }
    }
}
