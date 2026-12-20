using System.Collections.Generic;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.RP1
{
    /// <summary>M13 B paketi: kimlikten set arama katmanı (Unity'siz; SurfaceStyleCatalog bunun üstünde durur).</summary>
    public class SurfaceStyleLookupTests
    {
        private static SurfaceStyleLookup<string> Full()
        {
            return new SurfaceStyleLookup<string>(new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("warm_wood", "SET_WARM"),
                new KeyValuePair<string, string>("dark_slate", "SET_DARK"),
                new KeyValuePair<string, string>("mint_teal", "SET_MINT"),
            });
        }

        [Test]
        public void Get_KnownIds_ReturnTheirOwnSets()
        {
            SurfaceStyleLookup<string> lookup = Full();
            Assert.AreEqual(3, lookup.Count);
            Assert.AreEqual("SET_WARM", lookup.Get("warm_wood"));
            Assert.AreEqual("SET_DARK", lookup.Get("dark_slate"));
            Assert.AreEqual("SET_MINT", lookup.Get("mint_teal"));
            Assert.IsEmpty(lookup.MissingKnownStyleIds());
            Assert.IsEmpty(lookup.UnknownRegisteredIds());
        }

        [TestCase("MINT_TEAL", "SET_MINT")]
        [TestCase("  dark_slate ", "SET_DARK")]
        public void Get_IsCaseAndWhitespaceInsensitive(string id, string expected)
        {
            Assert.AreEqual(expected, Full().Get(id));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("kit_t1")]
        [TestCase("neon_pink")]
        public void Get_UnknownOrEmptyFallsBackToDefaultSet(string id)
        {
            Assert.AreEqual("SET_WARM", Full().Get(id));
        }

        [Test]
        public void Get_DefaultSetMissing_ReturnsNull_AndReportsMissing()
        {
            var lookup = new SurfaceStyleLookup<string>(new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("dark_slate", "SET_DARK"),
            });
            Assert.IsNull(lookup.Get("warm_wood"));
            Assert.IsNull(lookup.Get("bilinmeyen"));
            Assert.AreEqual("SET_DARK", lookup.Get("dark_slate"));
            CollectionAssert.AreEquivalent(new[] { "warm_wood", "mint_teal" }, lookup.MissingKnownStyleIds());
        }

        [Test]
        public void Constructor_SkipsNullValuesAndEmptyIds_FirstDuplicateWins()
        {
            var lookup = new SurfaceStyleLookup<string>(new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("", "X"),
                new KeyValuePair<string, string>(null, "Y"),
                new KeyValuePair<string, string>("warm_wood", null),
                new KeyValuePair<string, string>("warm_wood", "FIRST"),
                new KeyValuePair<string, string>("WARM_WOOD", "SECOND"),
            });
            Assert.AreEqual(1, lookup.Count);
            Assert.AreEqual("FIRST", lookup.Get("warm_wood"));
        }

        [Test]
        public void NullEntries_YieldEmptyLookup()
        {
            var lookup = new SurfaceStyleLookup<string>(null);
            Assert.AreEqual(0, lookup.Count);
            Assert.IsNull(lookup.Get("warm_wood"));
            Assert.AreEqual(3, lookup.MissingKnownStyleIds().Count);
        }

        [Test]
        public void TryGetExact_DoesNotFallBack_AndUnknownRegisteredIsReported()
        {
            var lookup = new SurfaceStyleLookup<string>(new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("warm_wood", "SET_WARM"),
                new KeyValuePair<string, string>("future_style", "SET_FUTURE"),
            });
            string value;
            Assert.IsTrue(lookup.TryGetExact("future_style", out value));
            Assert.AreEqual("SET_FUTURE", value);
            Assert.IsFalse(lookup.TryGetExact("neon_pink", out value));
            Assert.IsNull(value);
            Assert.IsTrue(lookup.Contains("warm_wood"));
            Assert.IsFalse(lookup.Contains("mint_teal"));
            CollectionAssert.AreEqual(new[] { "future_style" }, lookup.UnknownRegisteredIds());
            // Kayıtlı ama bilinmeyen kimlik okuma yolunda varsayılana düşer (Resolve kuralı).
            Assert.AreEqual("SET_WARM", lookup.Get("future_style"));
        }
    }
}
