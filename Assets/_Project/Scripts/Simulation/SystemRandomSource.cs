using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Simulation
{
    /// <summary>System.Random sarmalayıcısı. Sistemde System.Random örneği üreten tek yer burasıdır.</summary>
    public class SystemRandomSource : IGameRandom
    {
        private readonly Random _random;

        public SystemRandomSource(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                return minInclusive;
            }
            return _random.Next(minInclusive, maxExclusive);
        }

        public float NextFloat()
        {
            return (float)_random.NextDouble();
        }

        public bool NextBool(float probability)
        {
            if (probability <= 0f)
            {
                return false;
            }
            if (probability >= 1f)
            {
                return true;
            }
            return _random.NextDouble() < probability;
        }

        public void Shuffle<T>(IList<T> items)
        {
            if (items == null)
            {
                return;
            }
            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = _random.Next(0, i + 1);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }
}
