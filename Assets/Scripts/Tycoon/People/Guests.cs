using System;
using System.Collections.Generic;

namespace Casino.Tycoon
{
    /// Müşteri tipleri: hangi tip ne kadar gelir.
    public class Guests : GameSystem
    {
        static readonly Dictionary<GuestType, Mod> pulls = new();
        /// Tipin karışımdaki çarpanı, 1'den başlar. Her sistem Mods içinde etkileyebilir.
        public static Mod PullOf(GuestType t) => pulls.TryGetValue(t, out var m) ? m : pulls[t] = new Mod(t + "s", 1);
    }
}
