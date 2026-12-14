using System.Collections.Generic;
using HouseEdge.Simulation;
using NUnit.Framework;

namespace HouseEdge.Tests.WP2
{
    [TestFixture]
    public class SeedAndRandomTests
    {
        [Test]
        public void SeedMixer_SameInputsSameSeed()
        {
            int a = SeedMixer.Derive(12345, StreamIds.NightCustomers, 7, 2, 10);
            int b = SeedMixer.Derive(12345, StreamIds.NightCustomers, 7, 2, 10);
            Assert.AreEqual(a, b);
        }

        [Test]
        public void SeedMixer_EachDimensionChangesSeed()
        {
            int baseline = SeedMixer.Derive(12345, StreamIds.NightCustomers, 7, 2, 10);
            Assert.AreNotEqual(baseline, SeedMixer.Derive(999, StreamIds.NightCustomers, 7, 2, 10));
            Assert.AreNotEqual(baseline, SeedMixer.Derive(12345, StreamIds.NightEvents, 7, 2, 10));
            Assert.AreNotEqual(baseline, SeedMixer.Derive(12345, StreamIds.NightCustomers, 8, 2, 10));
            Assert.AreNotEqual(baseline, SeedMixer.Derive(12345, StreamIds.NightCustomers, 7, 3, 10));
            Assert.AreNotEqual(baseline, SeedMixer.Derive(12345, StreamIds.NightCustomers, 7, 2, 11));
            Assert.AreNotEqual(SeedMixer.Derive(1, StreamIds.Staff, 1, 0, 0),
                SeedMixer.Derive(1, StreamIds.Debt, 1, 0, 0));
        }

        [Test]
        public void SystemRandomSource_SameSeedSameSequence()
        {
            SystemRandomSource a = new SystemRandomSource(42);
            SystemRandomSource b = new SystemRandomSource(42);
            for (int i = 0; i < 20; i++)
            {
                Assert.AreEqual(a.NextInt(0, 1000), b.NextInt(0, 1000));
                Assert.AreEqual(a.NextFloat(), b.NextFloat(), 0f);
            }
        }

        [Test]
        public void SystemRandomSource_RangesAndExtremes()
        {
            SystemRandomSource rng = new SystemRandomSource(7);
            for (int i = 0; i < 500; i++)
            {
                int v = rng.NextInt(5, 8);
                Assert.GreaterOrEqual(v, 5);
                Assert.Less(v, 8);
                float f = rng.NextFloat();
                Assert.GreaterOrEqual(f, 0f);
                Assert.Less(f, 1f);
            }
            Assert.IsFalse(rng.NextBool(0f));
            Assert.IsTrue(rng.NextBool(1f));
            Assert.AreEqual(5, rng.NextInt(5, 5));
        }

        [Test]
        public void SystemRandomSource_ShuffleIsDeterministicPermutation()
        {
            List<int> a = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 };
            List<int> b = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 };
            new SystemRandomSource(99).Shuffle(a);
            new SystemRandomSource(99).Shuffle(b);
            CollectionAssert.AreEqual(a, b);
            List<int> sorted = new List<int>(a);
            sorted.Sort();
            CollectionAssert.AreEqual(new List<int> { 1, 2, 3, 4, 5, 6, 7, 8 }, sorted);
        }
    }
}
