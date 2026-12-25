using UnityEngine;

namespace Casino.Tycoon
{
    /// Demo (#671): yalnız arka oda oynanır, gece kulübünün şartları dolunca haritada biter. Tam oyunda kapalıdır.
    /// Bayrak kayda yazılmaz ve kayıt klasörü aynıdır: demoda başlayan oyun tam oyunda kaldığı yerden sürer.
    public static class Demo
    {
        /// Demoda alınabilen son mekân.
        public const int LastTier = 1;
        /// Mağaza sayfası. Boşken düğmesi çıkmaz.
        public const string StoreUrl = "";
        public const string EndTitle = "Demo ends here", EndText = "You are ready for the nightclub. It opens in the full game, and your save goes on from here.";

#if HOUSE_EDGE_DEMO
        const bool Built = true;
#else
        const bool Built = false;
#endif
        /// Demo derlemesinde hep açık; F1 menüsü ve testler de açar.
        public static bool On = Built;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() => On = Built;

        public static bool Locks(int tier) => On && tier > LastTier;
    }
}
