using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// PT263-02: karakter yaratma ATTRIBUTES adimi +/- dugmeleri. Deger
    /// artirma/azaltma, taban (koken bonusu dahil) ve tavan sinirlari, UNSPENT
    /// sayaci ve NEXT dogrulama kapisi.
    /// </summary>
    [TestFixture]
    public class CharacterAttributeButtonsTests
    {
        private static CharacterCreationSession NewSession(out CharacterCreationDraft draft)
        {
            draft = CharacterOptionCatalog.CreateDefaultDraft();
            draft.UnspentPoints = 2;
            var session = new CharacterCreationSession(draft, 2);
            Assert.That(session.SelectOrigin(CharacterOriginCatalog.DockRatId), Is.True);
            return session;
        }

        [Test]
        public void Plus_IncreasesValue_DecrementsUnspent_AndUpdatesCounter()
        {
            CharacterCreationDraft draft;
            CharacterCreationSession session = NewSession(out draft);

            Assert.That(draft.Charisma, Is.EqualTo(1));
            Assert.That(draft.StreetSmarts, Is.EqualTo(2)); // Dock Rat +1
            Assert.That(draft.Cool, Is.EqualTo(1));
            Assert.That(CharacterCreationPanel.FormatUnspentCounter(draft), Is.EqualTo("UNSPENT POINTS: 2"));
            Assert.That(CharacterCreationPanel.CanSpendPoint(draft, PlayerAttributeKind.Charisma), Is.True);

            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(draft.Charisma, Is.EqualTo(2));
            Assert.That(draft.UnspentPoints, Is.EqualTo(1));
            Assert.That(CharacterCreationPanel.FormatUnspentCounter(draft), Is.EqualTo("UNSPENT POINTS: 1"));
            Assert.That(CharacterCreationPanel.CanSpendPoint(draft, PlayerAttributeKind.Charisma), Is.True);

            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Cool), Is.True);
            Assert.That(draft.Cool, Is.EqualTo(2));
            Assert.That(draft.UnspentPoints, Is.EqualTo(0));
            Assert.That(CharacterCreationPanel.FormatUnspentCounter(draft), Is.EqualTo("UNSPENT POINTS: 0"));
            foreach (PlayerAttributeKind kind in new[]
            {
                PlayerAttributeKind.Charisma, PlayerAttributeKind.StreetSmarts, PlayerAttributeKind.Cool
            })
            {
                Assert.That(CharacterCreationPanel.CanSpendPoint(draft, kind), Is.False,
                    "puan bitince + pasif: " + kind);
                Assert.That(session.TrySpendPoint(kind), Is.False, "puan yokken + reddedilir: " + kind);
            }

            CharacterValidationResult next = CharacterValidator.ValidateAttributes(
                draft.Charisma, draft.StreetSmarts, draft.Cool, draft.UnspentPoints,
                session.TotalGrantedPoints, true);
            Assert.That(next.IsValid, Is.True, string.Join(",", next.Errors));
            Assert.That(next.HasError("attribute_points_unspent"), Is.False);
        }

        [Test]
        public void Minus_RefundsPoint_ButStopsAtBaseAndOriginBonusFloor()
        {
            CharacterCreationDraft draft;
            CharacterCreationSession session = NewSession(out draft);

            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(draft.Charisma, Is.EqualTo(3));
            Assert.That(draft.UnspentPoints, Is.EqualTo(0));

            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.Charisma), Is.True);
            Assert.That(session.TryRefundPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(draft.Charisma, Is.EqualTo(2));
            Assert.That(draft.UnspentPoints, Is.EqualTo(1));
            Assert.That(CharacterCreationPanel.FormatUnspentCounter(draft), Is.EqualTo("UNSPENT POINTS: 1"));

            Assert.That(session.TryRefundPoint(PlayerAttributeKind.Charisma), Is.True);
            Assert.That(draft.Charisma, Is.EqualTo(1));
            Assert.That(draft.UnspentPoints, Is.EqualTo(2));
            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.Charisma), Is.False);
            Assert.That(session.TryRefundPoint(PlayerAttributeKind.Charisma), Is.False,
                "taban degerin altina inilmez");
            Assert.That(draft.Charisma, Is.EqualTo(1));
            Assert.That(draft.UnspentPoints, Is.EqualTo(2));

            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.StreetSmarts), Is.False,
                "koken bonusu geri alinamaz");
            Assert.That(session.TryRefundPoint(PlayerAttributeKind.StreetSmarts), Is.False);
            Assert.That(CharacterCreationPanel.CanRefundPoint(draft, PlayerAttributeKind.Cool), Is.False);
            Assert.That(session.TryRefundPoint(PlayerAttributeKind.Cool), Is.False);
            Assert.That(draft.StreetSmarts, Is.EqualTo(2));
            Assert.That(draft.Cool, Is.EqualTo(1));
            Assert.That(draft.UnspentPoints, Is.EqualTo(2));
        }

        [Test]
        public void Plus_StopsAtMaxAttribute_AndWhenUnspentIsZero()
        {
            var draft = CharacterOptionCatalog.CreateDefaultDraft();
            draft.OriginId = CharacterOriginCatalog.DockRatId;
            draft.StreetSmarts = 2;
            draft.Charisma = CharacterValidator.MaxAttributeValue;
            draft.Cool = 1;
            draft.UnspentPoints = 1;
            var session = new CharacterCreationSession(draft, 1);

            Assert.That(CharacterCreationPanel.CanSpendPoint(draft, PlayerAttributeKind.Charisma), Is.False,
                "tavandaki nitelige + pasif");
            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Charisma), Is.False);
            Assert.That(draft.Charisma, Is.EqualTo(CharacterValidator.MaxAttributeValue));
            Assert.That(draft.UnspentPoints, Is.EqualTo(1));

            Assert.That(CharacterCreationPanel.CanSpendPoint(draft, PlayerAttributeKind.Cool), Is.True);
            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Cool), Is.True);
            Assert.That(draft.UnspentPoints, Is.EqualTo(0));
            Assert.That(CharacterCreationPanel.CanSpendPoint(draft, PlayerAttributeKind.StreetSmarts), Is.False);
            Assert.That(session.TrySpendPoint(PlayerAttributeKind.StreetSmarts), Is.False,
                "puan yokken + reddedilir");
            Assert.That(draft.StreetSmarts, Is.EqualTo(2));
        }

        [Test]
        public void NextGate_OpensOnlyWhenAllPointsAreSpent()
        {
            CharacterCreationDraft draft;
            CharacterCreationSession session = NewSession(out draft);

            CharacterValidationResult before = CharacterValidator.ValidateAttributes(
                draft.Charisma, draft.StreetSmarts, draft.Cool, draft.UnspentPoints,
                session.TotalGrantedPoints, true);
            Assert.That(before.IsValid, Is.False);
            Assert.That(before.HasError("attribute_points_unspent"), Is.True);

            Assert.That(session.TrySpendPoint(PlayerAttributeKind.StreetSmarts), Is.True);
            CharacterValidationResult half = CharacterValidator.ValidateAttributes(
                draft.Charisma, draft.StreetSmarts, draft.Cool, draft.UnspentPoints,
                session.TotalGrantedPoints, true);
            Assert.That(half.HasError("attribute_points_unspent"), Is.True,
                "tek puan kalinca NEXT bloklu");

            Assert.That(session.TrySpendPoint(PlayerAttributeKind.Charisma), Is.True);
            CharacterValidationResult after = CharacterValidator.ValidateAttributes(
                draft.Charisma, draft.StreetSmarts, draft.Cool, draft.UnspentPoints,
                session.TotalGrantedPoints, true);
            Assert.That(after.IsValid, Is.True, string.Join(",", after.Errors));
            Assert.That(CharacterCreationPanel.FormatUnspentCounter(draft), Is.EqualTo("UNSPENT POINTS: 0"));
            Assert.That(CharacterCreationPanel.FormatUnspentCounter(null), Is.EqualTo("UNSPENT POINTS: 0"));
        }
    }
}
