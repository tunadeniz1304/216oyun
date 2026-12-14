using System.Collections.Generic;

namespace HouseEdge.Core.Contracts
{
    public interface IGameRandom
    {
        int NextInt(int minInclusive, int maxExclusive);
        float NextFloat();
        bool NextBool(float probability);
        void Shuffle<T>(IList<T> items);
    }
}
