namespace Casino.Tycoon
{
    /// Yorgunluk (#850): gecenin ikinci yarısında personel yorulur. Yer kirlenmesi, kavga ve arıza biraz daha sık olur; çalışanlar esner, ağır yürür.
    /// Kişi başına değer, izin ve düğme yoktur (KARARLAR.md). Erken kapatan yorgun saatleri görmez.
    public class Fatigue : GameSystem
    {
        /// Öneri: yorgunluğun başladığı saniye, kötü olayların ihtimaline çarpan ve yürüyüş hızına çarpan.
        public const float From = 40, Times = 1.3f, Walk = .8f;

        bool forced;

        /// Şu an yorgunlar mı?
        public static bool On => Game.I is { Phase: Phase.Night or Phase.Closing } g && (g.Clock >= From || g.Find<Fatigue>()?.forced == true);

        /// Gecenin `at` saniyesine düşen bir aksiliğin ihtimali.
        public static float Odds(float chance, float at) => at >= From ? chance * Times : chance;

        public override void NightStart() => forced = false;

        public override void Dev(DevMenu m) => m.Button("Tire the staff now", () => forced = true);
    }
}
