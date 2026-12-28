using UnityEngine;

namespace Casino.Tycoon
{
    /// Gece hamlesinin salonda bıraktığı his (#919): limit yükselince masalar ısınır, sessiz saatte lambalar ve sesler çekilir.
    /// Yalnız görüntü ve sestir, hesaba karışmaz. Yumuşak gelir, yumuşak döner; hiçbir ses tam susmaz, hiçbir lamba sönmez. Bütün sayılar öneri.
    public static class MoveFeel
    {
        /// Gelişi ve dönüşü, saniye. Soft: "Fewer flashes" ya da efekt azaltma açıkken.
        public const float Seconds = 1.5f, Soft = 3;
        /// Limit yükselince salonun genel ışığından eksilen pay; masaların ışığı bunun üstünde okunur.
        public const float RaiseDim = .14f;
        /// Sessiz saatte genel ışıktan ve lambalarla ekranlardan eksilen pay. Işık kapatma değildir: salon rahat okunur.
        public const float QuietDim = .1f, QuietLamps = .35f;
        /// Tok fiş ve rulet topu: perde bu kadar iner, ses bu kadar dolar.
        public const float Deep = .16f, Full = .2f;

        static float raise, quiet;
        /// Hamlenin şu anki gücü, 0-1.
        public static float Raise => Mathf.SmoothStep(0, 1, raise);
        public static float Quiet => Mathf.SmoothStep(0, 1, quiet);
        /// Salonun genel ışığının kalan payı.
        public static float Light => (1 - RaiseDim * Raise) * (1 - QuietDim * Quiet);
        /// Lambaların ve ekranların kalan payı.
        public static float Lamps => 1 - QuietLamps * Quiet;

        /// Sesin kalan payı. En kısık anında bile yarısından çoğu durur.
        public static float Sound(ClosingSound s) => 1 - Quiet * s switch { ClosingSound.Machines => .4f, ClosingSound.Bar => .4f, ClosingSound.Music => .35f, _ => .3f };
        /// Limit yükselince masada tok duyulan sesler: fişler ve topun son sıçrayışları.
        public static bool IsDeep(string sound) => sound is "chips" or "hop";
        public static float Pitch(string sound) => IsDeep(sound) ? 1 - Deep * Raise : 1;
        public static float Body(string sound) => IsDeep(sound) ? 1 + Full * Raise : 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() { raise = quiet = 0; TablePools.Hide(); }

        /// Her kare. running: süren hamle. dark: salonun ışığı kapalı, hamle ışığı da onunla çekilir.
        public static void Step(NightMove? running, bool dark, float dt)
        {
            float by = dt / (Settings.FewerFlashes || Effects.Fewer ? Soft : Seconds);
            raise = Mathf.MoveTowards(raise, running == NightMove.Raise && !dark ? 1 : 0, dark ? dt * 7 : by);
            quiet = Mathf.MoveTowards(quiet, running == NightMove.Quiet && !dark ? 1 : 0, by);
            TablePools.Show(Raise);
        }
    }
}
