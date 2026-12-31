using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Limanın arka plan sesi (#1173): 1. mekânda kısık deniz/kıyı döngüsü ve gündüz seyrek, kısık martı.
    /// Yalnız ambiyanstır, hesaba karışmaz; 2. ve 3. mekânda, haritada, raporda ve gemide susar. Bütün sayılar öneri.
    public class HarborSound : MonoBehaviour
    {
        /// Deniz döngüsünün en yüksek sesi: oda tonundan da kısık kalır, asla öne çıkmaz.
        public const float BedMost = .09f;
        /// Tek bir martının en yüksek sesi: sabah martısından kısık, Sfx'in duyulma eşiğinin (.03) üstünde.
        public const float GullMost = .13f;
        /// İlk martı ve sonrakiler arası gerçek saniye; seyrek çalar.
        public const float GullFirst = 2.5f, GullMin = 7f, GullMax = 16f;
        /// Sıra oyunun seslerinde değilse martı bu kadar sonra yeniden dener.
        public const float GullRetry = 1.5f;
        /// Duraklatılmışken sesin kalan payı (HallHum gibi).
        public const float PausedShare = .45f;

        /// Testler martıyı buradan dinler; oyun içi Sfx.Soft ile çalar.
        public Func<string, float, bool> play = (sound, loud) => IsoCamera.I && Sfx.Soft(sound, IsoCamera.I.target, loud);

        static Task<float[]> making;
        static AudioClip clip;
        AudioSource src;
        readonly System.Random dice = new(1173);
        float gullClock, nextGull = GullFirst;

        /// Şu anki deniz döngüsünün sesi, 0-1.
        public float BedVolume => src ? src.volume : 0;

        /// Ambiyans yalnız 1. mekânda (liman) ve salon görünürken duyulur; gemide, eski modlarda susar.
        public static bool Here(Game game, World world) =>
            game != null && !game.OnBoat && game.Venue != null && game.Venue.tier == 1 && game.Venue.hall != null && world != null && world.data == game.Venue.hall;

        /// Faz kapısı: gündüz, gece ve kapanışta açık; harita, rapor, sonuç, atlanan gece, ışık kapalı, duraklat menüsü, sessiz veya gemide kapalı. Duraklamada 0,45.
        public static float Gate(Phase phase, bool skipping, bool lightsOff, bool pauseMenu, bool paused, bool muted, bool onBoat)
        {
            if (phase is not (Phase.Day or Phase.Night or Phase.Closing) || skipping || lightsOff || pauseMenu || muted || onBoat) return 0;
            return paused ? PausedShare : 1f;
        }

        /// Martılar yalnız gündüz, tam açık kapıda uyanır; gece ve duraklamada susar.
        public static float GullGate(Phase phase, bool skipping, bool lightsOff, bool pauseMenu, bool paused, bool muted, bool onBoat) =>
            phase == Phase.Day && Gate(phase, skipping, lightsOff, pauseMenu, paused, muted, onBoat) >= 1f ? 1f : 0f;

        /// Deniz döngüsünün sesi: kapı, Crowd payı, hamle ve kapanış payıyla çarpılır.
        public static float BedLevel(float gate, float crowdLevel, float mood) => BedMost * Mathf.Clamp01(gate) * Mathf.Clamp01(crowdLevel) * Mathf.Clamp01(mood);

        void Update() => Step(Time.unscaledDeltaTime);

        /// Bir kare. Testler zamanı ve duraklamayı buradan verir.
        public void Step(float dt) => Step(dt, Sim.Dt == 0 && !TableLook.On);

        public void Step(float dt, bool paused)
        {
            var g = Game.I;
            if (!Here(g, World.I)) { Hush(); return; }
            float gate = Gate(g.Phase, g.Skipping, g.LightsOff, PauseMenu.On, paused, Sfx.Muted, g.OnBoat);
            float mood = MoveFeel.Sound(ClosingSound.Bar) * (g.Phase == Phase.Closing ? ClosingLights.Sound(ClosingSound.Music) : 1f);
            float crowd = Sfx.Level(SoundPart.Crowd);
            float bed = BedLevel(gate, crowd, mood);

            if (bed > 0f)
            {
                var c = Clip();
                if (c && !src)
                {
                    src = gameObject.AddComponent<AudioSource>();
                    (src.clip, src.loop, src.spatialBlend, src.playOnAwake, src.volume) = (c, true, 0, false, 0);
                }
                if (src)
                {
                    src.volume = bed;
                    if (!src.isPlaying) src.Play();
                }
            }
            else if (src) { src.volume = 0; if (src.isPlaying) src.Stop(); }

            float gull = GullGate(g.Phase, g.Skipping, g.LightsOff, PauseMenu.On, paused, Sfx.Muted, g.OnBoat);
            if (gull <= 0f || crowd <= 0f) { gullClock = 0; nextGull = GullFirst; return; }
            gullClock += dt;
            if (gullClock < nextGull) return;
            float loud = GullMost * mood;
            nextGull = gullClock + (play("gull", loud) ? GullMin + (float)dice.NextDouble() * (GullMax - GullMin) : GullRetry);
        }

        void Hush()
        {
            if (src) { src.volume = 0; if (src.isPlaying) src.Stop(); }
            gullClock = 0; nextGull = GullFirst;
        }

        static AudioClip Clip()
        {
            if (clip) return clip;
            // WebGL'de iş parçacığı yok: tek kayıt ana iş parçacığında bir kere üretilir, tamamlanmış görev gibi hazırdır
            if (making == null) making = WebGLCompat.On ? Task.FromResult(SoundKit.HarborBed()) : Task.Run(() => SoundKit.HarborBed());
            if (!making.IsCompletedSuccessfully) return null;
            var d = making.Result;
            clip = AudioClip.Create("harbor", d.Length, 1, Synth.Hz, false);
            clip.SetData(d, 0);
            making = null;
            return clip;
        }
    }
}
