using UnityEngine;

namespace Casino
{
    /// Salondaki hayatın hızı. Durdurulduğunda sadece insanlar durur, kurmaya devam edilebilir.
    public static class Sim
    {
        public static int Speed = 1;
        public static bool Hold;
        /// Duraklat menüsü açık. Hold'dan ayrıdır: kart açıkken menü açılıp kapanınca kart beklemeyi sürdürür.
        public static bool Paused;
        /// Ara sahne oynuyor (SceneStage): saat ve salondakiler bekler.
        public static bool Scene;
        /// Hikâye bir karar beklerken zaman durur.
        public static float Dt => Hold || Paused || Scene ? 0 : Mathf.Min(Time.deltaTime, .05f) * Speed;
        public static float Clock;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { Speed = 1; Clock = 0; Hold = Paused = Scene = false; }
    }
}
