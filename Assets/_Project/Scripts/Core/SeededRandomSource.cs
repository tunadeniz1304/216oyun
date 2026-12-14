using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;

namespace HouseEdge.Core
{
    // ARCHITECTURE §1.3'te kilitli akış kimlikleri. Sabitler WP2 SeedMixer'da
    // da tanımlanacaktır; değerler aynı kalmalıdır.
    public static class GameRandomStreamIds
    {
        public const int NightCustomers = 1;
        public const int NightEvents = 2;
        public const int Staff = 3;
        public const int Debt = 4;
        public const int Rivals = 5;
        public const int MiniGameCustomer = 6;
        public const int StreetCheat = 7;
        public const int BlackjackShoe = 8;
    }

    // (MasterSeed, streamId, night, slice, counter) -> alt akış tohumu.
    // WP2'deki SeedMixer ile aynı sözleşme amaçlanır; algoritma değişirse
    // iki uygulama birlikte güncellenmelidir (aynı gece aynı sonuç, §1.3).
    public static class SeedDerivation
    {
        public static int Derive(int masterSeed, int streamId, int nightNumber = 0, int sliceIndex = 0, int counter = 0)
        {
            unchecked
            {
                uint h = (uint)masterSeed;
                h = Mix(h, (uint)streamId);
                h = Mix(h, (uint)nightNumber);
                h = Mix(h, (uint)sliceIndex);
                h = Mix(h, (uint)counter);
                return ToSeed(h);
            }
        }

        private static uint Mix(uint state, uint value)
        {
            unchecked
            {
                // SplitMix64 finalizer'ın 32 bitlik karşılığı.
                uint z = state + 0x9E3779B9u + value;
                z = (z ^ (z >> 16)) * 0x85EBCA6Bu;
                z = (z ^ (z >> 13)) * 0xC2B2AE35u;
                return z ^ (z >> 16);
            }
        }

        private static int ToSeed(uint value)
        {
            unchecked
            {
                int seed = (int)value;
                return seed == int.MinValue ? int.MaxValue : seed;
            }
        }
    }

    // IGameRandom'ın WP1 köprüsü. ARCHITECTURE §1.3 kanonik
    // HouseEdge.Simulation.SystemRandomSource sınıfını ve SeedMixer'ı
    // WP2'ye ait sayar; bu sınıf Simulation/ klasörüne dokunmadan
    // WP1 kapsamındaki seed'li RNG ihtiyacını (deterministik testler,
    // yeni oyun tohumu türetme) karşılayan adapter'dır. WP2 merge'ünde
    // kanonik sınıfa taşınması entegrasyon kararıdır.
    // System.Random yalnızca bu sarmalayıcının içinde yaratılır (§0.7).
    public class SeededRandomSource : IGameRandom
    {
        private readonly Random _random;

        public int Seed { get; private set; }

        public SeededRandomSource(int seed)
        {
            Seed = seed == int.MinValue ? int.MaxValue : seed;
            _random = new Random(Seed);
        }

        public static SeededRandomSource FromMasterSeed(int masterSeed, int streamId, int nightNumber = 0, int sliceIndex = 0, int counter = 0)
        {
            return new SeededRandomSource(SeedDerivation.Derive(masterSeed, streamId, nightNumber, sliceIndex, counter));
        }

        public SeededRandomSource Derive(int streamId, int nightNumber = 0, int sliceIndex = 0, int counter = 0)
        {
            return FromMasterSeed(Seed, streamId, nightNumber, sliceIndex, counter);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
            {
                throw new ArgumentOutOfRangeException("maxExclusive", "maxExclusive must be greater than minInclusive.");
            }

            return _random.Next(minInclusive, maxExclusive);
        }

        public float NextFloat()
        {
            return (float)_random.NextDouble();
        }

        public bool NextBool(float probability)
        {
            float p = probability;
            if (float.IsNaN(p) || p <= 0f)
            {
                p = 0f;
            }
            else if (p >= 1f)
            {
                p = 1f;
            }

            // Uç değerlerde de akış tüketilir; ardışık zarlar
            // çağrı sırasından bağımsız olarak deterministik kalır.
            return NextFloat() < p;
        }

        public void Shuffle<T>(IList<T> items)
        {
            if (items == null)
            {
                throw new ArgumentNullException("items");
            }

            for (int i = items.Count - 1; i > 0; i--)
            {
                int j = NextInt(0, i + 1);
                T tmp = items[i];
                items[i] = items[j];
                items[j] = tmp;
            }
        }
    }
}
