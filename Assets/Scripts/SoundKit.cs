using System;
using System.Collections.Generic;

namespace Casino
{
    /// Kısa sesleri toplayarak kuran küçük sentez: ton, hışırtı ve uğultu. Unity'ye dokunmaz, testte ve arka planda da çalışır.
    public sealed class Synth
    {
        public enum Wave { Sine, Square, Saw }
        public const int Hz = 44100;
        readonly float[] d;
        readonly Random dice;

        public Synth(float seconds, int seed = 4) { d = new float[(int)(seconds * Hz)]; dice = new Random(seed); }
        /// 0-1 arası sabit tohumlu zar: aynı ses her açılışta aynıdır.
        public float Roll(float from, float to) => from + (float)dice.NextDouble() * (to - from);

        /// at. saniyede başlayan ton. from'dan to'ya kayar; fade büyüdükçe çabuk söner.
        public Synth Tone(float at, float len, float from, float to, float loud, float fade, Wave wave = Wave.Sine, float attack = .002f)
        {
            int a = (int)(at * Hz), n = (int)(len * Hz);
            double turn = 0;
            for (int i = 0; i < n && a + i < d.Length; i++)
            {
                float t = i / (float)Hz;
                turn += (from + (to - from) * i / n) / Hz;
                double x = turn - Math.Floor(turn);
                double s = wave switch
                {
                    Wave.Square => Math.Tanh(Math.Sin(x * 2 * Math.PI) * 4) * .7, // köşesi yumuşak
                    Wave.Saw => (Math.Sin(x * 2 * Math.PI) + Math.Sin(x * 4 * Math.PI) / 2 + Math.Sin(x * 6 * Math.PI) / 3 + Math.Sin(x * 8 * Math.PI) / 4) * .6,
                    _ => Math.Sin(x * 2 * Math.PI)
                };
                d[a + i] += (float)s * loud * Shape(t, len, fade, attack);
            }
            return this;
        }

        /// Süzülmüş hışırtı: from ve to süzgecin ortası (Hz), narrow küçüldükçe ıslık gibi olur.
        public Synth Hiss(float at, float len, float from, float to, float loud, float fade, float attack = .002f, float narrow = .7f)
        {
            int a = (int)(at * Hz), n = (int)(len * Hz);
            float low = 0, band = 0;
            for (int i = 0; i < n && a + i < d.Length; i++)
            {
                float f = 2 * (float)Math.Sin(Math.PI * Math.Min(7000, from + (to - from) * i / n) / Hz);
                low += f * band;
                band += f * (Roll(-1, 1) - low - narrow * band);
                d[a + i] += band * loud * Shape(i / (float)Hz, len, fade, attack);
            }
            return this;
        }

        /// Anlaşılmayan konuşma: her ses kendi perdesinde hece hece konuşur, arada susar. loop: sonu başına bağlanır.
        public Synth Babble(int voices, float loud, bool loop = false)
        {
            int n = d.Length;
            for (int v = 0; v < voices; v++)
            {
                float pitch = Roll(0, 1) < .5f ? Roll(95, 140) : Roll(165, 235), own = loud * Roll(.5f, 1), turn = 0;
                float l1 = 0, b1 = 0, l2 = 0, b2 = 0;
                int i = 0, start = loop ? (int)Roll(0, n) : 0;
                while (i < n)
                {
                    bool quiet = Roll(0, 1) < .22f;
                    int len = Math.Min(n - i, (int)(Roll(quiet ? .18f : .09f, quiet ? .7f : .24f) * Hz));
                    float f1 = 2 * (float)Math.Sin(Math.PI * Roll(300, 780) / Hz), f2 = 2 * (float)Math.Sin(Math.PI * Roll(950, 2100) / Hz), step = pitch * Roll(.88f, 1.16f) / Hz, up = quiet ? 0 : own * Roll(.6f, 1);
                    for (int k = 0; k < len; k++, i++)
                    {
                        turn += step;
                        if (turn >= 1) turn -= 1;
                        float source = (1 - 2 * turn) * .8f + Roll(-.25f, .25f);
                        l1 += f1 * b1; b1 += f1 * (source - l1 - .16f * b1);
                        l2 += f2 * b2; b2 += f2 * (source - l2 - .14f * b2);
                        float hill = (float)Math.Sin(Math.PI * k / len);
                        int at = start + i;
                        d[at >= n ? at - n : at] += (b1 * .7f + b2 * .3f) * up * hill;
                    }
                }
            }
            return this;
        }

        /// Hızla açılır, üstel söner; sonunda tıklama kalmasın diye son 4 ms sıfıra iner.
        static float Shape(float t, float len, float fade, float attack) => Math.Min(1, t / attack) * (float)Math.Exp(-t * fade) * Math.Min(1, (len - t) / .004f);

        /// En yüksek yeri peak olacak biçimde ölçekler.
        public float[] Done(float peak)
        {
            float most = 1e-6f;
            foreach (var x in d) most = Math.Max(most, Math.Abs(x));
            for (int i = 0; i < d.Length; i++) d[i] *= peak / most;
            return d;
        }
    }

    /// House Edge'in kodla üretilen sesleri. Eski sesler Sfx.cs içinde durur. Yeni ses: buraya bir satır, çalmak için Sfx.Play("ad").
    public static class SoundKit
    {
        static readonly float[] major = { 523, 659, 784, 1047, 1319, 1568, 2093 };

        public static readonly (string name, Func<float[]> make)[] All =
        {
            // ---------- masalar ve makineler ----------
            ("card", () => // üç kâğıt açılır
            {
                var s = new Synth(.34f);
                for (int i = 0; i < 3; i++) s.Hiss(i * .09f, .05f, 2600, 5200, .9f, 55).Tone(i * .09f + .035f, .03f, 520, 300, .4f, 120);
                return s.Done(.3f);
            }),
            ("dice", () => // avuçta tıkırtı, sonra masaya iki vuruş
            {
                var s = new Synth(.75f);
                foreach (float t in new[] { 0, .045f, .08f, .13f, .165f, .22f, .26f, .31f, .35f }) { float f = s.Roll(2300, 3600); s.Tone(t, .03f, f, f * .9f, .55f, 190).Hiss(t, .02f, 4200, 3000, .4f, 200); }
                foreach (float t in new[] { .46f, .59f }) s.Tone(t, .08f, 820, 600, 1, 65).Hiss(t, .03f, 2400, 1600, .5f, 120);
                return s.Done(.34f);
            }),
            ("wheel", () => // yavaşlayan bilye, sonunda yuvaya düşer
            {
                var s = new Synth(1.55f);
                for (float t = 0, gap = .03f; t < 1.32f; t += gap, gap *= 1.13f) s.Tone(t, .025f, 1750, 1500, .75f, 220).Hiss(t, .012f, 5000, 4500, .3f, 250);
                return s.Hiss(0, 1.1f, 900, 400, .16f, 2).Tone(1.38f, .1f, 700, 480, .8f, 45).Done(.26f);
            }),
            ("slot", () => // dönen makaralar ve üç duruş
            {
                var s = new Synth(.88f);
                for (int i = 0; i < 17; i++) s.Tone(i / 26f, .02f, 1300, 1200, .3f, 200, Synth.Wave.Square);
                for (int i = 0; i < 4; i++) s.Tone(i * .1f, .1f, major[i], major[i], .28f, 18, Synth.Wave.Square);
                foreach (float t in new[] { .46f, .6f, .74f }) s.Tone(t, .08f, 210, 150, 1, 55).Hiss(t, .02f, 2500, 2000, .5f, 150);
                return s.Done(.28f);
            }),
            ("beep", () => new Synth(.3f).Tone(0, .08f, 988, 988, .6f, 12, Synth.Wave.Square).Tone(.11f, .14f, 1319, 1319, .6f, 14, Synth.Wave.Square).Done(.16f)),
            ("rocket", () => new Synth(.85f).Hiss(0, .8f, 400, 3400, .9f, 1.2f, .16f).Tone(0, .7f, 180, 760, .3f, 2, Synth.Wave.Saw, .08f).Done(.24f)),
            ("jackpot", () => // zil, yükselen ezgi, dökülen paralar
            {
                var s = new Synth(2.9f);
                for (int i = 0; i < 27; i++) s.Tone(i * .07f, .16f, i % 2 == 0 ? 2093 : 2349, i % 2 == 0 ? 2093 : 2349, .3f, 22);
                for (int i = 0; i < 14; i++) s.Tone(i * .11f, .5f, major[i % 7], major[i % 7], .6f, 6).Tone(i * .11f, .3f, major[i % 7] * 2, major[i % 7] * 2, .2f, 10);
                for (int i = 0; i < 36; i++) { float f = s.Roll(3200, 5400); s.Tone(s.Roll(.5f, 2.6f), .06f, f, f, .24f, 80); }
                foreach (float f in new[] { 1047f, 1319, 1568 }) s.Tone(1.9f, .95f, f, f, .5f, 4);
                return s.Done(.5f);
            }),
            ("glass", () => new Synth(.4f).Tone(0, .35f, 3136, 3136, .6f, 14).Tone(0, .3f, 4820, 4820, .35f, 20).Tone(.01f, .2f, 6900, 6900, .1f, 30).Done(.18f)),

            // ---------- kapı ve kasa ----------
            ("entry", () => // mandal, gıcırtı, küçük çan
                new Synth(.65f).Hiss(0, .02f, 2800, 2200, .7f, 150).Tone(0, .04f, 340, 260, .6f, 90).Tone(.05f, .26f, 300, 420, .16f, 5, Synth.Wave.Saw, .03f).Tone(.2f, .42f, 1568, 1568, .45f, 9).Tone(.2f, .3f, 4328, 4328, .12f, 16).Done(.2f)),
            ("cash", () => // çekmece ve yazar kasa zili
            {
                var s = new Synth(.9f).Hiss(0, .05f, 1800, 3000, .9f, 45).Hiss(.07f, .04f, 2600, 1800, .7f, 60).Tone(.12f, .1f, 170, 110, .9f, 38);
                foreach (var (f, loud) in new[] { (2093f, .6f), (2637f, .45f), (4186f, .2f) }) s.Tone(.15f, .72f, f, f, loud, 6);
                return s.Done(.32f);
            }),

            // ---------- gecenin olayları (EventSounds) ----------
            ("fight", () => // dört yumruk, sürüklenen sandalye, kırılan cam
            {
                var s = new Synth(1f);
                foreach (float t in new[] { 0, .19f, .33f, .62f }) s.Tone(t, .15f, 150, 55, 1, 24).Hiss(t, .05f, 1400, 700, .8f, 70);
                s.Hiss(.42f, .2f, 700, 1200, .4f, 8, .03f);
                for (int i = 0; i < 8; i++) { float f = s.Roll(2600, 6200); s.Tone(.68f + i * .03f, .1f, f, f, .22f, 35); }
                return s.Done(.5f);
            }),
            ("hiccup", () => new Synth(.75f).Tone(0, .1f, 260, 640, .9f, 12, Synth.Wave.Saw, .012f).Tone(.34f, .08f, 300, 720, .7f, 16, Synth.Wave.Saw, .01f).Tone(.52f, .2f, 2900, 2900, .2f, 20).Done(.28f)),
            ("queue", () => new Synth(1.1f, 9).Babble(6, .8f).Hiss(.05f, .12f, 500, 420, .5f, 12, .02f).Done(.34f)),
            ("litter", () => // yuvarlanan şişe
            {
                var s = new Synth(.95f);
                for (float t = .02f, gap = .05f; t < .85f; t += gap, gap *= 1.2f) s.Tone(t, .07f, 1180, 1120, .6f, 40).Tone(t, .04f, 3150, 3000, .3f, 70);
                return s.Done(.24f);
            }),
            ("broken", () => // gücü kesilen makine, çatırtı, güm
            {
                var s = new Synth(1.1f).Tone(0, .85f, 420, 48, .7f, 1.4f, Synth.Wave.Saw);
                for (int i = 0; i < 11; i++) s.Hiss(s.Roll(0, .8f), .014f, 3800, 3000, .9f, 160);
                return s.Tone(.86f, .18f, 130, 70, 1, 22).Done(.34f);
            }),
            ("wobble", () => // yağsız mil: ince gıcırtı
            {
                var s = new Synth(1.3f);
                for (int i = 0; i < 7; i++) s.Tone(i * .17f, .15f, i % 2 == 0 ? 980 : 720, i % 2 == 0 ? 760 : 1010, .5f, 5, Synth.Wave.Saw, .03f).Tone(i * .17f + (i % 2) * .05f, .02f, 1700, 1500, .5f, 200);
                return s.Done(.26f);
            }),
            ("water", () => // fışkıran su ve kabarcıklar
            {
                var s = new Synth(1.6f).Hiss(0, 1.6f, 700, 1900, .8f, .8f, .03f, 1.1f);
                for (int i = 0; i < 14; i++) { float f = s.Roll(380, 900); s.Tone(s.Roll(.1f, 1.4f), .07f, f, f * 1.7f, .4f, 26, Synth.Wave.Sine, .008f); }
                return s.Done(.34f);
            }),
            ("shady", () => new Synth(.95f).Tone(0, .34f, 147, 147, .9f, 6, Synth.Wave.Saw, .01f).Tone(.27f, .5f, 139, 139, .9f, 5, Synth.Wave.Saw, .01f).Hiss(.66f, .05f, 2600, 5000, .5f, 55).Hiss(.75f, .05f, 2600, 5000, .5f, 55).Done(.3f)),
            ("alarm", () =>
            {
                var s = new Synth(1.25f);
                for (int i = 0; i < 8; i++) s.Tone(i * .15f, .145f, i % 2 == 0 ? 1175 : 880, i % 2 == 0 ? 1175 : 880, .7f, 1.5f, Synth.Wave.Square);
                return s.Done(.24f);
            }),
            ("radio", () => // telsiz: cızırtı, iki bip, cızırtı
                new Synth(.85f).Hiss(0, .22f, 1500, 1500, .8f, 1, .01f, .25f).Tone(.25f, .09f, 1400, 1400, .7f, 3, Synth.Wave.Square).Tone(.38f, .09f, 1400, 1400, .7f, 3, Synth.Wave.Square).Hiss(.52f, .28f, 1700, 1500, .8f, 3, .01f, .25f).Done(.24f)),
            ("vip", () => // yukarı süzülen arp
            {
                var s = new Synth(1.2f);
                float[] harp = { 784, 988, 1175, 1568, 1976, 2349 };
                for (int i = 0; i < harp.Length; i++) s.Tone(i * .075f, .7f, harp[i], harp[i], .5f, 6);
                return s.Done(.3f);
            }),

            // ---------- kartların girişi ----------
            ("knock", () =>
            {
                var s = new Synth(.55f);
                for (int i = 0; i < 3; i++) s.Tone(i * .17f, .1f, 210, 150, 1, 42).Hiss(i * .17f, .015f, 900, 700, .5f, 150);
                return s.Done(.36f);
            }),
            ("pound", () => // kapıya yumruk
            {
                var s = new Synth(.85f);
                for (int i = 0; i < 3; i++) s.Tone(i * .27f, .22f, 110, 58, 1, 18).Hiss(i * .27f, .05f, 500, 350, .8f, 55);
                return s.Done(.55f);
            }),
            ("shutter", () => new Synth(.36f).Hiss(0, .02f, 4200, 4000, 1, 160).Hiss(.09f, .03f, 3000, 2600, .8f, 120).Tone(.1f, .05f, 1200, 800, .3f, 80).Tone(.12f, .22f, 5600, 7600, .07f, 6).Done(.28f)),
            // ---------- insanların hareketleri (PeopleSounds): kısa ve yumuşak ----------
            ("sit", () => // minder çöker, sandalye hafif esner
                new Synth(.3f).Hiss(0, .14f, 420, 260, .8f, 20, .005f).Tone(.01f, .1f, 125, 80, .8f, 36).Tone(.09f, .15f, 300, 345, .05f, 9, Synth.Wave.Saw, .02f).Done(.2f)),
            ("stand", () => // sandalye ayağı yerde sürtünür
                new Synth(.34f).Hiss(0, .22f, 850, 1250, .7f, 8, .02f, .4f).Tone(.02f, .15f, 185, 235, .16f, 9, Synth.Wave.Saw, .02f).Tone(.22f, .07f, 150, 105, .5f, 48).Done(.18f)),
            ("leave", () => // kapı döner, tok kapanır; girişteki çan yok
                new Synth(.72f).Tone(0, .26f, 420, 285, .16f, 5, Synth.Wave.Saw, .02f).Hiss(0, .36f, 500, 850, .3f, 3, .03f).Tone(.4f, .18f, 125, 68, 1, 26).Hiss(.4f, .05f, 1300, 800, .6f, 75).Hiss(.49f, .02f, 2800, 2400, .45f, 150).Done(.24f)),
            ("cabin", () => // ince kapı ve sürgü
                new Synth(.42f).Tone(0, .2f, 520, 650, .16f, 6, Synth.Wave.Saw, .01f).Tone(.22f, .08f, 270, 180, .8f, 55).Hiss(.22f, .025f, 2200, 1700, .6f, 130).Hiss(.32f, .015f, 3400, 3000, .8f, 170).Tone(.32f, .03f, 1500, 1350, .3f, 130).Done(.2f)),
            ("flush", () => // kol, boşalan su, son guruldama
            {
                var s = new Synth(1.7f).Tone(0, .05f, 620, 420, .5f, 80).Hiss(.03f, 1.45f, 1500, 420, .9f, 1.7f, .05f, 1f);
                for (int i = 0; i < 6; i++) { float f = s.Roll(180, 330); s.Tone(1.05f + i * .09f, .09f, f, f * 1.6f, .28f, 18, Synth.Wave.Sine, .01f); }
                return s.Done(.22f);
            }),
            ("tap", () => // lavaboda akan su, kapanınca iki damla
                new Synth(1.25f).Hiss(0, .85f, 2700, 2300, .7f, .9f, .02f, 1.3f).Tone(.98f, .06f, 900, 1500, .4f, 40).Tone(1.14f, .06f, 800, 1350, .28f, 40).Done(.14f)),
            ("piano", () => // tek bir yumuşak akor, elle kırılmış gibi arka arkaya. Müzik değil
            {
                var s = new Synth(2.2f);
                float[] chord = { 130.8f, 196, 246.9f, 329.6f };
                for (int i = 0; i < chord.Length; i++)
                    for (int h = 1; h <= 4; h++) s.Tone(i * .045f, 2.2f - i * .045f, chord[i] * h, chord[i] * h, .7f / (h * h), 1.6f + h * .9f, Synth.Wave.Sine, .006f);
                return s.Hiss(0, .02f, 1200, 800, .12f, 150).Done(.26f);
            }),
            ("mic", () => // parmakla iki dokunuş, sonra nefes
                new Synth(.8f).Tone(0, .12f, 100, 62, 1, 34).Hiss(0, .02f, 700, 500, .4f, 120).Tone(.2f, .12f, 104, 64, .8f, 34).Hiss(.2f, .02f, 700, 500, .3f, 120).Hiss(.42f, .34f, 1500, 900, .22f, 5, .1f).Done(.22f)),
            ("murmur", () => new Synth(1.5f, 17).Hiss(0, 1.4f, 450, 620, .1f, 1, .03f).Babble(8, .6f).Done(.24f)), // seyircinin fısıltısı
            ("sweep", () => new Synth(1.3f).Hiss(0, .46f, 1800, 3300, .8f, 3.5f, .09f, 1.2f).Hiss(.62f, .5f, 3200, 1700, .7f, 3.5f, .09f, 1.2f).Done(.15f)), // süpürgenin gidip gelmesi
            ("wrench", () => // cırcır, sonra oturan somun
            {
                var s = new Synth(.72f);
                for (int i = 0; i < 8; i++) s.Tone(i * .048f, .02f, 2150, 1900, .5f, 190).Hiss(i * .048f, .01f, 4200, 3600, .35f, 260);
                return s.Tone(.47f, .22f, 910, 900, .6f, 18).Tone(.47f, .16f, 2460, 2450, .3f, 26).Tone(.47f, .05f, 240, 160, .5f, 60).Done(.2f);
            }),
            ("shaker", () => // buzlu çalkalayıcı
            {
                var s = new Synth(1.15f);
                for (int i = 0; i < 9; i++) { float t = i * .118f, f = s.Roll(2500, 3900); s.Hiss(t, .075f, 3300, 4700, i % 2 == 0 ? .8f : .55f, 36, .004f).Tone(t + .012f, .035f, f, f * .95f, .3f, 110); }
                return s.Done(.17f);
            }),
            ("tray", () => // tepside birbirine değen bardaklar
                new Synth(.45f).Tone(0, .07f, 430, 300, .5f, 55).Tone(0, .26f, 2637, 2637, .45f, 19).Tone(.075f, .24f, 3322, 3322, .35f, 21).Tone(.15f, .26f, 2960, 2960, .28f, 21).Done(.16f)),

            // ---------- kapı, kasa ve küçük tepkiler (#610) ----------
            ("hinge", () => // iki kanat ağırca döner: alçak menteşe ve hava
                new Synth(.5f).Hiss(0, .4f, 320, 620, .5f, 5, .06f).Tone(0, .05f, 260, 200, .5f, 70).Tone(.04f, .3f, 215, 290, .16f, 6, Synth.Wave.Saw, .04f).Done(.16f)),
            ("count", () => // parmakla sayılan banknotlar, sonunda kalem ucu
            {
                var s = new Synth(1.05f);
                for (int i = 0; i < 7; i++) s.Hiss(i * .105f, .06f, 2300, 3600, i % 2 == 0 ? .8f : .6f, 48, .006f);
                return s.Hiss(.84f, .1f, 4200, 3000, .5f, 26, .01f).Tone(.94f, .03f, 900, 700, .35f, 130).Done(.15f);
            }),
            ("halt", () => // iki kısa, tok uyarı: "dur"
                new Synth(.42f).Tone(0, .13f, 196, 165, .8f, 14, Synth.Wave.Saw, .008f).Hiss(0, .04f, 900, 600, .5f, 70).Tone(.19f, .18f, 165, 131, .8f, 12, Synth.Wave.Saw, .008f).Done(.2f)),
            ("cheerup", () => // küçük kazanç: iki yumuşak nota, büyük kazancın zilinden kısık
                new Synth(.38f).Tone(0, .16f, 784, 784, .6f, 16, Synth.Wave.Sine, .005f).Tone(.09f, .27f, 1047, 1047, .6f, 13, Synth.Wave.Sine, .005f).Done(.14f)),
            ("sigh", () => // verilen nefes
                new Synth(.55f).Hiss(0, .5f, 900, 420, .8f, 4.5f, .08f, 1.1f).Tone(.02f, .36f, 210, 150, .16f, 6, Synth.Wave.Sine, .05f).Done(.12f)),
            ("pay", () => // tablaya konan jetonlar ve sayılan iki banknot; kasanın zili yok
            {
                var s = new Synth(.55f);
                for (int i = 0; i < 4; i++) { float f = s.Roll(2500, 3300); s.Tone(i * .055f, .05f, f, f * .94f, .6f, 95).Hiss(i * .055f, .014f, 4200, 3400, .3f, 200); }
                return s.Hiss(.3f, .07f, 2200, 3600, .6f, 45, .006f).Hiss(.41f, .08f, 2400, 3800, .5f, 42, .006f).Done(.18f);
            }),
            ("clap", () => // birkaç kişinin seyrek alkışı
            {
                var s = new Synth(.95f, 8);
                for (int i = 0; i < 11; i++) { float f = s.Roll(1100, 1900); s.Hiss(i * .08f + s.Roll(0, .035f), .05f, f, f * .75f, s.Roll(.5f, .9f), 75, .001f, .9f); }
                return s.Done(.2f);
            }),

            // ---------- dans pisti ve DJ kabini (#649): müzik değil, tek tek hareketler ----------
            ("step", () => // yere basan ayakkabı: tok topuk, ardından yumuşak taban
                new Synth(.22f).Tone(0, .09f, 160, 95, .8f, 46, Synth.Wave.Sine, .004f).Hiss(0, .05f, 900, 520, .35f, 70, .004f).Hiss(.055f, .07f, 1500, 900, .3f, 50, .008f).Done(.11f)),
            ("vinyl", () => // elin altında ileri geri kayan plak, sonra mikserin küçük tıkı
                new Synth(.34f).Hiss(0, .11f, 1100, 2300, .6f, 14, .015f, .6f).Hiss(.11f, .1f, 2100, 1000, .5f, 16, .015f, .6f).Tone(.25f, .03f, 1150, 850, .5f, 130, Synth.Wave.Sine, .003f).Hiss(.25f, .015f, 3000, 2500, .35f, 180, .003f).Done(.1f)),

            ("cheer", () => new Synth(1.4f, 6).Hiss(0, 1.4f, 800, 1300, .5f, .9f, .3f).Babble(5, .5f).Done(.3f)),
        };

        /// Salonun uğultusu: az kişi ve kalabalık. Dikişsiz döner.
        public const float HumSeconds = 8;
        public static float[] Hum(bool crowd) => new Synth(HumSeconds, crowd ? 21 : 12).Babble(crowd ? 18 : 4, 1, true).Done(.8f);
    }
}
