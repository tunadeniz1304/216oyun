using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.MiniGames;
using NUnit.Framework;

namespace HouseEdge.Tests.WP4
{
    /// <summary>
    /// HE-41 (D-30 C): 1. basamakta yalnız Hi-Lo ve barbut açıktır. Slot, çarkıfelek, rulet, blackjack,
    /// crash ve mines 2. basamakta, video poker 3. basamakta açılır. Test saf C# kaynağından
    /// (ItemCatalogDefaults.CreateAll, MiniGameDefaults) okur; ScriptableObject gerekmez.
    /// </summary>
    [TestFixture]
    public class Tier1GameSetTests
    {
        private static readonly Dictionary<GameKind, int> ExpectedMinTier = new Dictionary<GameKind, int>
        {
            { GameKind.HiLo, 1 },
            { GameKind.StreetCraps, 1 },
            { GameKind.Slot, 2 },
            { GameKind.Wheel, 2 },
            { GameKind.Roulette, 2 },
            { GameKind.Blackjack, 2 },
            { GameKind.Crash, 2 },
            { GameKind.Mines, 2 },
            { GameKind.VideoPoker, 3 }
        };

        [Test]
        public void ItemCatalog_Tier1Games_AreExactlyHiLoAndCraps()
        {
            var tier1 = new List<GameKind>();
            foreach (ItemCatalogEntry entry in ItemCatalogDefaults.CreateAll())
            {
                if (entry.Data.Category == ItemCategory.Game && entry.Data.MinTier == 1)
                    tier1.Add(entry.Data.GameKind);
            }
            CollectionAssert.AreEquivalent(new[] { GameKind.HiLo, GameKind.StreetCraps }, tier1);
        }

        [Test]
        public void ItemCatalog_GameItems_HaveExpectedMinTier()
        {
            var seen = new HashSet<GameKind>();
            foreach (ItemCatalogEntry entry in ItemCatalogDefaults.CreateAll())
            {
                if (entry.Data.Category != ItemCategory.Game) continue;
                int expected;
                Assert.That(ExpectedMinTier.TryGetValue(entry.Data.GameKind, out expected), Is.True,
                    "beklenmeyen oyun eşyası: " + entry.Data.Id);
                Assert.That(entry.Data.MinTier, Is.EqualTo(expected), entry.Data.Id);
                seen.Add(entry.Data.GameKind);
            }
            Assert.That(seen.Count, Is.EqualTo(ExpectedMinTier.Count), "her oyun için bir eşya olmalı");
        }

        [Test]
        public void GameDefinitions_Tier1Games_AreExactlyHiLoAndCraps()
        {
            var tier1 = new List<GameKind>();
            foreach (KeyValuePair<GameKind, int> pair in ExpectedMinTier)
            {
                GameDefinitionData def = MiniGameDefaults.ForKind(pair.Key);
                Assert.That(def, Is.Not.Null, pair.Key.ToString());
                Assert.That(def.MinTier, Is.EqualTo(pair.Value), def.Id);
                if (def.MinTier == 1) tier1.Add(def.Kind);
            }
            CollectionAssert.AreEquivalent(new[] { GameKind.HiLo, GameKind.StreetCraps }, tier1);
        }

        [Test]
        public void ItemCatalog_AndGameDefinitions_AgreeOnMinTier()
        {
            foreach (ItemCatalogEntry entry in ItemCatalogDefaults.CreateAll())
            {
                if (entry.Data.Category != ItemCategory.Game) continue;
                GameDefinitionData def = MiniGameDefaults.ForKind(entry.Data.GameKind);
                Assert.That(def, Is.Not.Null, entry.Data.Id);
                Assert.That(entry.Data.MinTier, Is.EqualTo(def.MinTier), entry.Data.Id);
            }
        }
    }
}
