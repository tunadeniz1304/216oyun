using System;
using System.Collections.Generic;
using HouseEdge.Core;
using NUnit.Framework;

namespace HouseEdge.Tests.WP1
{
    public class SeededRandomSourceTests
    {
        [Test]
        public void SameSeed_ProducesSameSequence()
        {
            SeededRandomSource first = new SeededRandomSource(12345);
            SeededRandomSource second = new SeededRandomSource(12345);

            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(first.NextInt(-1000, 1000), second.NextInt(-1000, 1000));
                Assert.AreEqual(first.NextFloat(), second.NextFloat());
                Assert.AreEqual(first.NextBool(0.37f), second.NextBool(0.37f));
            }
        }

        [Test]
        public void DifferentSeeds_ProduceDifferentSequences()
        {
            SeededRandomSource first = new SeededRandomSource(1);
            SeededRandomSource second = new SeededRandomSource(2);

            bool differs = false;
            for (int i = 0; i < 20; i++)
            {
                if (first.NextInt(0, 1000000) != second.NextInt(0, 1000000))
                {
                    differs = true;
                }
            }

            Assert.IsTrue(differs);
        }

        [Test]
        public void NextInt_RespectsBounds()
        {
            SeededRandomSource rng = new SeededRandomSource(99);
            for (int i = 0; i < 1000; i++)
            {
                int value = rng.NextInt(5, 8);
                Assert.GreaterOrEqual(value, 5);
                Assert.Less(value, 8);
            }
        }

        [Test]
        public void NextInt_RejectsEmptyRange()
        {
            SeededRandomSource rng = new SeededRandomSource(7);
            Assert.Throws<ArgumentOutOfRangeException>(delegate { rng.NextInt(5, 5); });
            Assert.Throws<ArgumentOutOfRangeException>(delegate { rng.NextInt(6, 5); });
        }

        [Test]
        public void NextFloat_IsInZeroToOne()
        {
            SeededRandomSource rng = new SeededRandomSource(2024);
            for (int i = 0; i < 1000; i++)
            {
                float value = rng.NextFloat();
                Assert.GreaterOrEqual(value, 0f);
                Assert.Less(value, 1f);
            }
        }

        [Test]
        public void NextBool_ZeroAndOne()
        {
            SeededRandomSource rng = new SeededRandomSource(5);
            for (int i = 0; i < 100; i++)
            {
                Assert.IsFalse(rng.NextBool(0f));
                Assert.IsTrue(rng.NextBool(1f));
            }
        }

        [Test]
        public void Shuffle_SameSeedSameOrderAndPreservesItems()
        {
            List<int> first = new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
            List<int> second = new List<int>(first);

            new SeededRandomSource(77).Shuffle(first);
            new SeededRandomSource(77).Shuffle(second);

            Assert.AreEqual(second, first);
            first.Sort();
            Assert.AreEqual(new List<int> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, first);
        }

        [Test]
        public void Derive_DifferentStreamsProduceDifferentSeedsAndSequences()
        {
            int customersSeed = SeedDerivation.Derive(1000, GameRandomStreamIds.NightCustomers, 3, 1, 0);
            int eventsSeed = SeedDerivation.Derive(1000, GameRandomStreamIds.NightEvents, 3, 1, 0);
            Assert.AreNotEqual(customersSeed, eventsSeed);

            SeededRandomSource master = new SeededRandomSource(1000);
            SeededRandomSource a = master.Derive(GameRandomStreamIds.NightCustomers, 3, 1, 0);
            SeededRandomSource b = new SeededRandomSource(1000).Derive(GameRandomStreamIds.NightCustomers, 3, 1, 0);
            for (int i = 0; i < 10; i++)
            {
                Assert.AreEqual(a.NextInt(0, 100000), b.NextInt(0, 100000));
            }

            // Dilim değişimi başka akışın zarını kaydırmamalıdır: aynı
            // akış + aynı gece + farklı dilim tohumu farklıdır, fakat
            // her biri kendi içinde deterministiktir (yukarıdaki kontrol).
            int slice0 = SeedDerivation.Derive(1000, GameRandomStreamIds.NightCustomers, 3, 0, 0);
            int slice1 = SeedDerivation.Derive(1000, GameRandomStreamIds.NightCustomers, 3, 1, 0);
            Assert.AreNotEqual(slice0, slice1);
        }

        [Test]
        public void MinValueSeed_DoesNotThrow()
        {
            SeededRandomSource rng = new SeededRandomSource(int.MinValue);
            Assert.AreEqual(int.MaxValue, rng.Seed);
            Assert.DoesNotThrow(delegate { rng.NextInt(0, 10); });
        }
    }
}
