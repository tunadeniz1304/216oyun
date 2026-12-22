using System.Linq;
using System.Text.RegularExpressions;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP10
{
    /// <summary>
    /// HE-35 (M02): perk seçiminde tam 5 perk çıkar, perk_daredevil (PT19-01) geri gelmez ve
    /// hiçbir perk metninde bahis/kumar oynama geçmez. Yasak liste CharacterTextBanTests
    /// (HE-34) ile aynıdır. Test saf C# kaynağından okur (SO/prefab gerekmez).
    /// </summary>
    [TestFixture]
    public class PerkCatalogD30Tests
    {
        private static readonly Regex Banned = new Regex(
            @"\b(cheat|wager|gambl)|\b(bets?|betting|odds)\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly string[] ExpectedIds =
        {
            "perk_accountant_mind",
            "perk_bargain_hunter",
            "perk_handyman",
            "perk_police_friend",
            "perk_sweet_talker"
        };

        [Test]
        public void Catalog_HasExactlyTheFiveDecidedPerks()
        {
            string[] ids = CharacterPerkCatalog.CreateExamplePerks().Select(p => p.Id).ToArray();

            Assert.That(ids, Is.EquivalentTo(ExpectedIds));
        }

        [Test]
        public void Catalog_HasNoDaredevil()
        {
            foreach (PerkDefinitionData perk in CharacterPerkCatalog.CreateExamplePerks())
            {
                Assert.That(perk.Id, Does.Not.Contain("daredevil").IgnoreCase);
                Assert.That(perk.Code, Does.Not.Contain("daredevil").IgnoreCase);
            }
            Assert.That(CharacterPerkCatalog.GetByCode("daredevil"), Is.Null);
        }

        [TestCaseSource(nameof(ExpectedIds))]
        public void PerkTexts_AreNotEmpty_AndHaveNoBannedWord(string id)
        {
            PerkDefinitionData perk = CharacterPerkCatalog.CreateExamplePerks().SingleOrDefault(p => p.Id == id);
            Assert.That(perk, Is.Not.Null, id + " katalogda yok");

            Assert.That(string.IsNullOrWhiteSpace(perk.DisplayNameEn), Is.False, id + " adı boş");
            Assert.That(string.IsNullOrWhiteSpace(perk.DescriptionEn), Is.False, id + " açıklaması boş");
            Assert.That(Banned.IsMatch(perk.DisplayNameEn), Is.False, id + " adı: \"" + perk.DisplayNameEn + "\"");
            Assert.That(Banned.IsMatch(perk.DescriptionEn), Is.False, id + " açıklaması: \"" + perk.DescriptionEn + "\"");
        }
    }
}
