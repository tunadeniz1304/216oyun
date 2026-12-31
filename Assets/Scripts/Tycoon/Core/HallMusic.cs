using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Mekânın şarkıları (#846): Resources/Audio/Music içindeki klasöründen karışık sırayla, yumuşak geçişle çalar. Klasör boşsa sessizdir, hata vermez.
    /// Şarkı eklemek: dosyayı mekânın klasörüne koy, kaynağını ve iznini KAYNAK.md içine yaz. Kod değişmez.
    public class HallMusic : MonoBehaviour
    {
        public const string Root = "Audio/Music";
        /// Müziğin en yüksek sesi: konuşma ve olay sesleri üstünde duyulsun.
        const float Most = .32f;
        /// Kartta, baskında ve menüde kalan pay.
        public const float Low = .3f;
        /// Bir şarkıdan ötekine geçiş, saniye.
        const float Fade = 3;

        /// Mekânın klasörü: "BackRoom", "Nightclub", "Casino".
        public static string FolderOf(int tier) => tier switch { 1 => "BackRoom", 2 => "Nightclub", 3 => "Casino", _ => null };
        public static AudioClip[] Load(string folder) => folder == null ? new AudioClip[0] : Resources.LoadAll<AudioClip>(Root + "/" + folder);

        /// Müziğin payı, 0-1.
        public static float Share(bool silent, bool busy) => silent ? 0 : busy ? Low : 1;
        /// Şafak sökerken müzik geri çekilir, kapanışta en son o susar (#917). Raporda yeniden açılır.
        public static float NightShare(Phase phase, float dawn, float closing) => phase switch
        {
            Phase.Night => 1 - .5f * dawn,
            Phase.Closing => (1 - .5f * dawn) * closing,
            _ => 1
        };
        /// Kısa kayıtta geçiş de kısalır.
        public static float FadeOf(float length) => Mathf.Min(Fade, length / 3);

        /// Karışık sıra: hepsi birer kez çalmadan hiçbiri yinelenmez, yeni tur biten şarkıyla başlamaz.
        public sealed class Deck
        {
            readonly System.Random dice;
            readonly List<int> left = new();
            readonly int count;
            int last = -1;
            public Deck(int count, int seed) => (this.count, dice) = (count, new System.Random(seed));
            /// Sıradaki şarkı. Hiç yoksa -1.
            public int Next()
            {
                if (count == 0) return -1;
                if (left.Count == 0) for (int i = 0; i < count; i++) left.Add(i);
                int k = dice.Next(left.Count);
                if (left[k] == last && left.Count > 1) k = (k + 1) % left.Count;
                last = left[k];
                left.RemoveAt(k);
                return last;
            }
        }

        Game game;
        AudioSource now, old; // çalan ve sönen
        AudioClip[] songs = new AudioClip[0];
        Deck deck = new(0, 0);
        string folder;
        bool test;
        /// Kamera balinanın masasındayken müzikten kalan pay (#923).
        public const float LookShare = .35f;
        float look, share, night = 1, inTime = 1, outTime = 1, outFrom, nowLoud;

        public int Count => songs.Length;
        /// Çalan şarkı. Yoksa null.
        public string Playing => now && now.isPlaying ? now.clip.name : null;
        /// Şu anki pay, 0-1.
        public float Loud => HallHum.Duck(share, look, LookShare) * night * MoveFeel.Sound(ClosingSound.Music);

        public static HallMusic Attach(Game game)
        {
            var m = new GameObject("HallMusic").AddComponent<HallMusic>();
            m.game = game;
            m.now = m.Source();
            m.old = m.Source();
            return m;
        }
        AudioSource Source()
        {
            var s = gameObject.AddComponent<AudioSource>();
            (s.playOnAwake, s.loop, s.spatialBlend, s.volume, s.priority) = (false, false, 0, 0, 0);
            return s;
        }

        /// Kapanışta tıklayıp geçince müzik tek karede kesilmesin diye yumuşak iner (#1280).
        public static float StepNightShare(float current, float target, float dt) =>
            target < current ? Mathf.MoveTowards(current, target, dt * 4.5f) : Mathf.MoveTowards(current, target, dt * .4f);
        /// Gece atlanırken ve ışıklar kapalıyken susar. Kartta, baskında ve menüde kısılır.
        bool Silent => game.Skipping || game.LightsOff;
        bool Busy => PauseMenu.On || RaidMoment.On || Patrol.Outside || game.Find<Events>()?.Card != null;

        void Update()
        {
            if (Game.I != game) { Destroy(gameObject); return; }
            string want = game.Venue == null ? null : FolderOf(game.Venue.tier);
            if (want != folder) { folder = want; test = false; Use(Load(want)); }

            float dt = Time.unscaledDeltaTime;
            share = Mathf.MoveTowards(share, Share(Silent, Busy), dt * (Silent ? 3 : 1.2f));
            look = Mathf.MoveTowards(look, TableLook.Focus, dt * HallHum.LookSpeed);
            float left = NightShare(game.Phase, game.Dawn, ClosingLights.Sound(ClosingSound.Music));
            night = StepNightShare(night, left, dt); // suskunluktan sonra yavaşça döner, skip'te tek karede kesilmez
            // tek şarkı kendisiyle üst üste binmez: söner, biter, baştan başlar
            if (songs.Length > 0 && (!now.isPlaying || songs.Length > 1 && now.clip.length - now.time <= FadeOf(now.clip.length))) Next();

            nowLoud = Mathf.MoveTowards(nowLoud, 1, dt / inTime);
            outFrom = Mathf.MoveTowards(outFrom, 0, dt / outTime);
            if (outFrom <= 0 && old.isPlaying) old.Stop();
            float all = Sfx.Muted ? 0 : Loud * Most * Sfx.Level(SoundPart.Music);
            now.volume = all * Mathf.Sqrt(nowLoud); // iki şarkı geçişte birlikte çökmesin
            old.volume = all * Mathf.Sqrt(outFrom);
        }

        void Use(AudioClip[] list)
        {
            songs = list;
            deck = new Deck(list.Length, Environment.TickCount);
            if (list.Length > 0) Next(); else LetGo();
        }

        /// Çalan söner, sıradaki açılır.
        public void Next()
        {
            if (songs.Length == 0) return;
            LetGo();
            now.clip = songs[deck.Next()];
            inTime = Mathf.Max(.05f, FadeOf(now.clip.length));
            nowLoud = 0;
            now.volume = 0;
            now.Play();
        }

        void LetGo()
        {
            (now, old) = (old, now);
            now.Stop();
            (outFrom, nowLoud) = (old.isPlaying ? nowLoud : 0, 0);
            outTime = old.clip ? Mathf.Max(.05f, FadeOf(old.clip.length)) : 1;
        }

        // ---------- F1 ----------
        /// Şarkı seçilmeden de geçiş ve kısılma dinlensin diye üretilen iki kısa ezgi. Oyunda kendiliğinden çalmaz.
        internal static AudioClip[] TestSongs()
        {
            AudioClip Make(string name, float[] notes, float beat)
            {
                const int hz = 22050, turns = 4;
                var d = new float[(int)(notes.Length * turns * beat * hz)];
                for (int i = 0; i < d.Length; i++)
                {
                    float t = i / (float)hz;
                    int n = (int)(t / beat);
                    float u = t - n * beat, f = notes[n % notes.Length];
                    d[i] = (Mathf.Sin(2 * Mathf.PI * f * t) + .3f * Mathf.Sin(4 * Mathf.PI * f * t)) * .3f * Mathf.Exp(-u * 4) * Mathf.Clamp01(u * 200) * Mathf.Clamp01((beat - u) * 100);
                }
                var c = AudioClip.Create(name, d.Length, 1, hz, false);
                c.SetData(d, 0);
                return c;
            }
            return new[] { Make("test one", new[] { 220f, 262, 330, 392, 330, 262 }, .5f), Make("test two", new[] { 175f, 220, 262, 349 }, .75f) };
        }

        public void Test(bool on)
        {
            if (test == on) return;
            test = on;
            Use(on ? TestSongs() : Load(folder));
        }

        public void Dev(DevMenu m)
        {
            m.Row("Songs", () => $"{Count} in {(test ? "test" : folder ?? "-")}");
            m.Row("Playing", () => Playing == null ? "-" : $"{Playing}, {Loud * 100:0}%");
            m.Button("Music: next song", Next);
            m.Button("Music: test songs on/off", () => Test(!test));
        }
    }
}
