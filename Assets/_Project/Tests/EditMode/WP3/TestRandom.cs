using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Tests.WP3
{
    /// <summary>Seeded IGameRandom for tests (wraps System.Random; production code must use IGameRandom only).</summary>
    public sealed class TestRandom : IGameRandom
    {
        private readonly Random _random;

        public TestRandom(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive) throw new ArgumentOutOfRangeException(nameof(maxExclusive));
            return _random.Next(minInclusive, maxExclusive);
        }

        public float NextFloat()
        {
            return (float)_random.NextDouble();
        }

        public bool NextBool(float probability)
        {
            if (probability <= 0f) return false;
            if (probability >= 1f) return true;
            return _random.NextDouble() < probability;
        }

        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = NextInt(0, i + 1);
                var tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }

    /// <summary>
    /// Queue-driven IGameRandom for deterministic unit tests. NextInt values are range-checked so a
    /// stale script fails loudly instead of silently dealing the wrong card/pocket.
    /// </summary>
    public sealed class ScriptedRandom : IGameRandom
    {
        private readonly Queue<int> _ints;
        private readonly Queue<float> _floats;

        public ScriptedRandom(IEnumerable<int> ints = null, IEnumerable<float> floats = null)
        {
            _ints = ints != null ? new Queue<int>(ints) : new Queue<int>();
            _floats = floats != null ? new Queue<float>(floats) : new Queue<float>();
        }

        public int RemainingInts => _ints.Count;

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (_ints.Count == 0) throw new InvalidOperationException("ScriptedRandom: int script exhausted.");
            int value = _ints.Dequeue();
            if (value < minInclusive || value >= maxExclusive)
                throw new InvalidOperationException(
                    "ScriptedRandom: scripted int " + value + " outside [" + minInclusive + ", " + maxExclusive + ").");
            return value;
        }

        public float NextFloat()
        {
            if (_floats.Count == 0) throw new InvalidOperationException("ScriptedRandom: float script exhausted.");
            return _floats.Dequeue();
        }

        public bool NextBool(float probability)
        {
            if (probability <= 0f) return false;
            if (probability >= 1f) return true;
            return NextFloat() < probability;
        }

        public void Shuffle<T>(IList<T> items)
        {
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = NextInt(0, i + 1);
                var tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }
}
