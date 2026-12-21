using System.Text.RegularExpressions;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP10
{
    /// <summary>
    /// HE-34 (M02): karakter yaratmada nitelik ve köken açıklamaları yalnız mekân etkisini anlatır;
    /// hile/bahis kelimesi geçmez. Yasak liste: cheat, bet, wager, gambl, odds (büyük/küçük harf duyarsız).
    /// "bet" ve "odds" tam kelime olarak aranır; aksi halde "better" gibi masum kelimeler yakalanırdı.
    /// Test saf C# kaynağından okur (SO/prefab gerekmez).
    /// </summary>
    [TestFixture]
    public class CharacterTextBanTests
    {
        private static readonly Regex Banned = new Regex(
            @"\b(cheat|wager|gambl)|\b(bets?|betting|odds)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly PlayerAttributeKind[] Attributes =
        {
            PlayerAttributeKind.Charisma,
            PlayerAttributeKind.StreetSmarts,
            PlayerAttributeKind.Cool
        };

        [Test]
        public void BanRegex_CatchesBannedWords_AndSparesInnocentOnes()
        {
            Assert.That(Banned.IsMatch("spot cheats, traps"), Is.True);
            Assert.That(Banned.IsMatch("Cheating dealer"), Is.True);
            Assert.That(Banned.IsMatch("high street BETS"), Is.True);
            Assert.That(Banned.IsMatch("place a Wager"), Is.True);
            Assert.That(Banned.IsMatch("Gambling den"), Is.True);
            Assert.That(Banned.IsMatch("long odds"), Is.True);
            Assert.That(Banned.IsMatch("better deals, easier bribes"), Is.False);
            Assert.That(Banned.IsMatch("Street Smarts — spot traps and trouble sooner."), Is.False);
        }

        [TestCaseSource(nameof(Attributes))]
        public void AttributeDescription_IsNotEmpty_AndHasNoBannedWord(PlayerAttributeKind kind)
        {
            string text = CharacterCreationCopy.GetAttributeDescriptionEn(kind);
            Assert.That(string.IsNullOrWhiteSpace(text), Is.False, kind + " açıklaması boş");
            Assert.That(Banned.IsMatch(text), Is.False, kind + ": yasak kelime: \"" + text + "\"");
        }

        [Test]
        public void AttributeNames_StayAsDecided()
        {
            Assert.That(CharacterOriginCatalog.GetAttributeDisplayName(PlayerAttributeKind.Charisma), Is.EqualTo("Charisma"));
            Assert.That(CharacterOriginCatalog.GetAttributeDisplayName(PlayerAttributeKind.StreetSmarts), Is.EqualTo("Street Smarts"));
            Assert.That(CharacterOriginCatalog.GetAttributeDisplayName(PlayerAttributeKind.Cool), Is.EqualTo("Cool"));
        }

        [Test]
        public void OriginTexts_AreNotEmpty_AndHaveNoBannedWord()
        {
            Assert.That(CharacterOriginCatalog.All.Count, Is.EqualTo(CharacterOriginCatalog.Count));
            foreach (CharacterOriginOption origin in CharacterOriginCatalog.All)
            {
                Assert.That(string.IsNullOrWhiteSpace(origin.Title), Is.False, origin.Id + " başlığı boş");
                Assert.That(string.IsNullOrWhiteSpace(origin.Description), Is.False, origin.Id + " açıklaması boş");
                Assert.That(Banned.IsMatch(origin.Title), Is.False, origin.Id + " başlığı: \"" + origin.Title + "\"");
                Assert.That(Banned.IsMatch(origin.Description), Is.False, origin.Id + " açıklaması: \"" + origin.Description + "\"");
                string summary = CharacterOriginCatalog.FormatSummaryLine(origin.Id);
                Assert.That(Banned.IsMatch(summary), Is.False, origin.Id + " özet satırı: \"" + summary + "\"");
            }
        }
    }
}
