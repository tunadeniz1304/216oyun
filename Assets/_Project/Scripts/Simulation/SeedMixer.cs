namespace HouseEdge.Simulation
{
    /// <summary>Sabit RNG alt-akış kimlikleri (ARCH §1.3). İsimler sözleşmede kilitlidir.</summary>
    public static class StreamIds
    {
        public const int NightCustomers = 1;
        public const int NightEvents = 2;
        public const int Staff = 3;
        public const int Debt = 4;
        public const int Rivals = 5;
        public const int MiniGameCustomer = 6;
        // 7: D-29 ile kaldirilan sokak hile akisi; deger yeniden kullanilmaz.
        public const int BlackjackShoe = 8;
    }

    /// <summary>
    /// MasterSeed'den tüketim noktasına göre bağımsız alt akış tohumu türetir.
    /// Aynı girdiler her platformda aynı sonucu verir (string hash kullanılmaz).
    /// </summary>
    public static class SeedMixer
    {
        public static int Derive(int masterSeed, int streamId, int nightNumber, int sliceIndex, int counter)
        {
            unchecked
            {
                uint h = (uint)masterSeed;
                h = Mix(h, (uint)streamId + 0x9E3779B9u);
                h = Mix(h, (uint)nightNumber * 2654435761u);
                h = Mix(h, (uint)sliceIndex * 2246822519u);
                h = Mix(h, (uint)counter * 3266489917u);
                return (int)h;
            }
        }

        private static uint Mix(uint h, uint value)
        {
            unchecked
            {
                h ^= value + 0x9E3779B9u + (h << 6) + (h >> 2);
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                h *= 0x846CA68Bu;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
