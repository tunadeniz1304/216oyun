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

        /// Tek kutuplu yumuşak alçak-geçiren süzgeç. loop: iki geçişli sarma, baş-son tıklaması olmaz.
        public Synth LowPass(float hz, bool loop = false)
        {
            int n = d.Length;
            float a = 1 - (float)Math.Exp(-2 * Math.PI * Math.Max(20, hz) / Hz), y = 0;
            int passes = loop ? 2 : 1;
            for (int p = 0; p < passes; p++)
                for (int i = 0; i < n; i++)
                {
                    y += a * (d[i] - y);
                    if (p == passes - 1) d[i] = y;
                }
            return this;
        }

        /// Sıcak salon havası/uğultu yatağı: iki katlı alçak-geçirilmiş yumuşak gürültü. loop: dikişsiz.
        public Synth Air(float hz, float loud, bool loop = false)
        {
            int n = d.Length;
            var noise = new float[n];
            for (int i = 0; i < n; i++) noise[i] = Roll(-1, 1);
            float a = 1 - (float)Math.Exp(-2 * Math.PI * Math.Max(20, hz) / Hz), y1 = 0, y2 = 0;
            int passes = loop ? 2 : 1;
            for (int p = 0; p < passes; p++)
                for (int i = 0; i < n; i++)
                {
                    y1 += a * (noise[i] - y1);
                    y2 += a * (y1 - y2);
                    if (p == passes - 1) d[i] += y2 * loud * 4f;
                }
            return this;
        }

        /// Dikişsiz alçak sabit ton (boru/tesisat vızıltısı): tam devir sayısına yuvarlanır, başta ve sonda tıklama olmaz.
        public Synth Drone(float hz, float loud, float swayHz = 0, float swayAmt = 0)
        {
            int n = d.Length;
            double dur = n / (double)Hz;
            double cycles = Math.Max(1, Math.Round(hz * dur));
            double swayCycles = swayHz > 0 ? Math.Max(1, Math.Round(swayHz * dur)) : 0;
            for (int i = 0; i < n; i++)
            {
                double u = i / (double)n;
                double mod = swayCycles > 0 ? 1 + swayAmt * Math.Sin(2 * Math.PI * swayCycles * u) : 1;
                d[i] += (float)(Math.Sin(2 * Math.PI * cycles * u) * loud * mod);
            }
            return this;
        }

        /// Anlaşılmayan konuşma: sıcak ses kaynağı, nefes hışırtısı, yumuşak perde kayması ve doğal aralar. loop: sonu başına bağlanır.
        public Synth Babble(int voices, float loud, bool loop = false)
        {
            int n = d.Length, fade = loop ? (int)(.06f * Hz) : 0, total = n + fade;
            var buf = new float[total];
            for (int v = 0; v < voices; v++)
            {
                float pitch = Roll(0, 1) < .5f ? Roll(92, 138) : Roll(160, 232), own = loud * Roll(.5f, 1);
                float l1 = 0, b1 = 0, l2 = 0, b2 = 0, warm = 0, breath = 0, turn = 0;
                int i = 0;
                while (i < total)
                {
                    bool quiet = Roll(0, 1) < .22f;
                    int len = Math.Min(total - i, (int)(Roll(quiet ? .16f : .08f, quiet ? .6f : .23f) * Hz));
                    float f1 = 2 * (float)Math.Sin(Math.PI * Roll(280, 760) / Hz), f2 = 2 * (float)Math.Sin(Math.PI * Roll(950, 2150) / Hz);
                    float f0 = pitch * (quiet ? 1 : Roll(.9f, 1.1f)), glide = quiet ? 0 : Roll(-.06f, .06f) * pitch;
                    float up = quiet ? own * Roll(.06f, .12f) : own * Roll(.6f, 1), breathAmt = quiet ? Roll(.4f, .65f) : Roll(.12f, .24f);
                    for (int k = 0; k < len; k++, i++)
                    {
                        float u = k / (float)len;
                        turn += (f0 + glide * u) / Hz; // hece içi yumuşak perde kayması
                        if (turn >= 1) turn -= 1;
                        float raw = (1 - 2 * turn) * .8f;
                        warm += .16f * (raw - warm); // alçak-geçirilmiş sıcak ses kaynağı
                        breath += .35f * (Roll(-1, 1) - breath); // doğal nefes hışırtısı
                        float source = warm * .85f + breath * breathAmt;
                        l1 += f1 * b1; b1 += f1 * (source - l1 - .26f * b1);
                        l2 += f2 * b2; b2 += f2 * (source - l2 - .24f * b2);
                        float hill = (float)Math.Sin(Math.PI * u);
                        buf[i] += (b1 * .72f + b2 * .28f) * up * hill;
                    }
                }
            }
            if (loop) // kuyruğu başa çapraz geçir: dikişsiz döngü
                for (int i = 0; i < fade; i++)
                {
                    float w = .5f - .5f * (float)Math.Cos(Math.PI * i / fade);
                    buf[i] = buf[n + i] * (1 - w) + buf[i] * w;
                }
            for (int i = 0; i < n; i++) d[i] += buf[i];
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

        /// Rulet topunun bir göze tok düşüşü.
        static Synth Drop(Synth s, float t, float loud) =>
            s.Tone(t, .05f, 1950, 1720, .55f * loud, 115, Synth.Wave.Sine, .001f)
             .Hiss(t, .015f, 4800, 3900, .25f * loud, 220)
             .Tone(t, .12f, 560, 360, .6f * loud, 50, Synth.Wave.Sine, .003f)
             .Tone(t, .14f, 230, 150, .5f * loud, 42, Synth.Wave.Sine, .004f)
             .Hiss(t, .05f, 900, 600, .2f * loud, 80);

        public static readonly (string name, Func<float[]> make)[] All =
        {
            // ---------- masalar ve makineler ----------
            ("deal", () => // elden kayan tek kart, çuhaya değer
                new Synth(.2f).Hiss(0, .1f, 2200, 4600, .8f, 26, .012f).Hiss(.085f, .03f, 1500, 1000, .6f, 95).Tone(.085f, .05f, 300, 190, .35f, 70).Done(.2f)),
            ("flip", () => // tek kart ters çevrilir: kenarı çıtlar, yüzü masaya düşer
                new Synth(.26f).Hiss(0, .05f, 3000, 5600, .7f, 50, .004f).Hiss(.07f, .02f, 4800, 4200, .8f, 170).Tone(.1f, .06f, 420, 240, .6f, 62).Hiss(.1f, .03f, 1700, 1200, .7f, 100).Done(.28f)),
            ("show", () => // eller açılır: yelpaze gibi arka arkaya kartlar
            {
                var s = new Synth(.5f);
                for (int i = 0; i < 8; i++) s.Hiss(i * .038f, .035f, 2600 + i * 180, 5000, .5f + i * .05f, 60).Tone(i * .038f + .01f, .02f, 560, 380, .22f, 130);
                return s.Hiss(.33f, .08f, 1500, 900, .7f, 45).Done(.26f);
            }),
            ("gather", () => // kartlar toplanır, desteye vurulur
                new Synth(.36f).Hiss(0, .2f, 3400, 1500, .7f, 9, .03f).Tone(.22f, .06f, 360, 230, .6f, 60).Hiss(.22f, .03f, 2200, 1600, .5f, 100).Done(.2f)),
            ("chips", () => // birbirine sürtünen birkaç fiş, sonra yığına oturur
            {
                var s = new Synth(.4f);
                foreach (float t in new[] { 0, .045f, .08f, .135f, .2f }) { float f = s.Roll(2100, 2900); s.Tone(t, .06f, f, f * .97f, .5f, 85).Tone(t, .03f, f * 1.62f, f * 1.6f, .22f, 130).Hiss(t, .012f, 5200, 4400, .3f, 230); }
                return s.Tone(.255f, .07f, 760, 620, .4f, 62).Done(.24f);
            }),
            ("card", () => // pokerin ortasına gelen üç kart
            {
                var s = new Synth(.34f);
                for (int i = 0; i < 3; i++) s.Hiss(i * .09f, .05f, 2600, 5200, .9f, 55).Tone(i * .09f + .035f, .03f, 520, 300, .4f, 120);
                return s.Done(.3f);
            }),
            ("rattle", () => // avuçta birbirine vuran zarlar
            {
                var s = new Synth(.46f);
                foreach (float t in new[] { 0, .045f, .08f, .13f, .165f, .22f, .26f, .31f, .35f, .4f }) { float f = s.Roll(2300, 3600); s.Tone(t, .03f, f, f * .9f, .55f, 190).Hiss(t, .02f, 4200, 3000, .4f, 200); }
                return s.Done(.24f);
            }),
            ("dice", () => // masada seken iki zar: TableThrow'un üç sekişiyle aynı arada (.36 saniye), her seferinde alçalır
            {
                var s = new Synth(.92f);
                for (int i = 0; i < 3; i++)
                    foreach (float late in new[] { 0, .035f + i * .02f })
                    {
                        float t = i * .36f + late, loud = 1 - i * .3f, f = s.Roll(740, 900);
                        s.Tone(t, .08f, f, f * .74f, loud, 65).Hiss(t, .03f, 2600, 1600, .5f * loud, 120).Tone(t, .02f, 2900, 2500, .25f * loud, 200);
                    }
                return s.Done(.34f);
            }),
            ("wheel", () => // rulet topu: ahşap kanalda yuvarlanma, gitgide seyrekleşen fildişi çıtlar ve komşu göze tok düşüş (RouletteBall.SitAt)
            {
                const float sit = Tycoon.RouletteBall.SitAt - Tycoon.RouletteBall.Grab;
                var s = new Synth(2.95f);
                s.Hiss(0, 2.02f, 170, 110, .45f, .6f, .08f, 1.15f)
                 .Hiss(0, 2.0f, 620, 420, .22f, .8f, .1f, .95f);
                for (float t = 0, gap = .055f; t < sit - .1f; t += gap, gap *= 1.1f)
                {
                    float f = s.Roll(1850, 2050);
                    s.Tone(t, .024f, f, f * .86f, .34f, 190, Synth.Wave.Sine, .001f).Hiss(t, .01f, 3600, 2900, .13f, 220);
                }
                return Drop(s, sit, 1).Done(.26f);
            }),
            ("hop", () => // topun son sıçrayışı: bölmeye değip kalkar, bir göz öteye düşer (RouletteBall.JumpAt)
            {
                const float fall = Tycoon.RouletteBall.Seconds - Tycoon.RouletteBall.JumpAt;
                var s = new Synth(.55f).Tone(0, .035f, 2250, 2050, .5f, 150, Synth.Wave.Sine, .001f).Hiss(0, .012f, 5200, 4300, .25f, 230);
                return Drop(s, fall, .9f).Done(.26f);
            }),
            ("clack", () => // çarkıfeleğin dili: çivilere vurur, çark yavaşladıkça seyrelir (FortuneWheel'in dönüşü)
            {
                const int ticks = 52; const float turn = 2.1f; // Land - Push
                var s = new Synth(2.25f);
                for (int i = 0; i < ticks; i++)
                {
                    float t = turn * (1 - (float)Math.Pow(1 - i / (double)ticks, 1 / 3.0));
                    s.Tone(t, .028f, 1080, 860, .7f, 150).Hiss(t, .012f, 3200, 2600, .5f, 260);
                }
                return s.Tone(turn, .09f, 520, 400, 1, 48).Hiss(turn, .02f, 2600, 2000, .6f, 160).Done(.28f);
            }),
            ("slot", () => // mekanik makara tıkırtıları, yumuşak zil tonları ve üç tok duruş
            {
                var s = new Synth(.88f);
                for (int i = 0; i < 17; i++)
                {
                    float t = i / 26f, f = s.Roll(780, 980);
                    s.Tone(t, .022f, f, f * .82f, .28f, 170, Synth.Wave.Sine, .002f).Hiss(t, .012f, 2600, 2000, .16f, 190);
                }
                for (int i = 0; i < 4; i++)
                {
                    float f = major[i];
                    s.Tone(i * .1f, .22f, f, f, .24f, 9, Synth.Wave.Sine, .01f)
                     .Tone(i * .1f, .16f, f * 2, f * 2, .08f, 14, Synth.Wave.Sine, .012f);
                }
                foreach (float t in new[] { .46f, .6f, .74f })
                    s.Tone(t, .09f, 210, 150, .95f, 48, Synth.Wave.Sine, .003f).Hiss(t, .025f, 1500, 1000, .3f, 140);
                return s.Done(.28f);
            }),

            // ---------- yeni oyun imzaları (#1173) ----------
            ("tombala", () => // kafes içinde dönen toplar: sık, kuru metal tık ve hafif kafes uğultusu
            {
                var s = new Synth(1.2f, 31);
                s.Hiss(0, .95f, 360, 540, .16f, 1.8f, .05f, .85f);
                for (int i = 0; i < 19; i++)
                {
                    float t = Math.Max(0f, i * .047f + s.Roll(-.007f, .007f)), f = s.Roll(1720, 2550);
                    s.Tone(t, .036f, f, f * .82f, .55f, 150, Synth.Wave.Sine, .001f)
                     .Hiss(t, .012f, 4100, 3300, .22f, 230)
                     .Tone(t, .05f, s.Roll(520, 700), 380, .26f, 95);
                }
                return Settle(s.LowPass(5200).Done(.26f), .26f);
            }),
            ("bingo", () => // kauçuk damga toku ve iki kısa bingo zili
            {
                var s = new Synth(.95f, 37);
                void Ding(float t, float f) => s.Tone(t, .55f, f, f, .55f, 8.5f, Synth.Wave.Sine, .0015f)
                    .Tone(t, .32f, f * 2.41f, f * 2.41f, .2f, 13, Synth.Wave.Sine, .0015f)
                    .Tone(t, .2f, f * 3.86f, f * 3.86f, .07f, 19, Synth.Wave.Sine, .002f)
                    .Hiss(t, .012f, 3600, 3000, .25f, 200);
                Ding(0, 1568); Ding(.14f, 1865);
                s.Tone(0, .1f, 165, 105, .55f, 55, Synth.Wave.Sine, .003f).Hiss(0, .035f, 900, 600, .35f, 90);
                return Settle(s.Done(.3f), .3f);
            }),
            ("coinpusher", () => // arkaya akan jetonlar: sık tiz şıngırtı ve altında yumuşak makine uğultusu
            {
                var s = new Synth(1.45f, 43);
                s.Hiss(0, 1.34f, 2300, 3600, .24f, 1.7f, .05f, .85f)
                 .Hiss(0, 1.3f, 680, 860, .16f, 1.9f, .06f, 1f);
                for (int i = 0; i < 29; i++)
                {
                    float t = .02f + i * .043f + s.Roll(-.012f, .012f), f = s.Roll(2900, 5200);
                    s.Tone(t, .09f, f, f * .96f, s.Roll(.28f, .5f), 70, Synth.Wave.Sine, .001f)
                     .Tone(t, .04f, f * 1.48f, f * 1.46f, .16f, 110)
                     .Hiss(t, .01f, 5200, 4400, .16f, 240);
                }
                s.Tone(.9f, .34f, 185, 140, .3f, 10, Synth.Wave.Sine, .02f);
                return Settle(s.LowPass(6000).Done(.25f), .25f);
            }),
            ("keno", () => // hava akıntısıyla top çekilir: kısa tık, yumuşak üfleme ve boruda tok pop
            {
                var s = new Synth(.95f, 47);
                s.Tone(0, .04f, 640, 460, .32f, 90).Hiss(0, .022f, 2800, 2200, .32f, 150)
                 .Hiss(.01f, .52f, 420, 1500, .42f, 2.2f, .05f, .9f)
                 .Hiss(.03f, .48f, 1600, 1100, .18f, 3, .06f, 1f)
                 .Tone(.24f, .16f, 320, 460, .3f, 16, Synth.Wave.Sine, .02f)
                 .Tone(.52f, .14f, 980, 720, .4f, 38, Synth.Wave.Sine, .002f)
                 .Tone(.52f, .22f, 490, 430, .24f, 22)
                 .Hiss(.52f, .035f, 3000, 2200, .26f, 120)
                 .Tone(.7f, .1f, 760, 640, .22f, 46).Hiss(.7f, .02f, 2600, 2000, .2f, 160);
                return Settle(s.LowPass(4200).Done(.24f), .24f);
            }),
            ("giantslot", () => // dev slot: ağır kol mandalı, kalın makara tıkırtıları ve üç tok duruş
            {
                var s = new Synth(1.75f, 53);
                s.Tone(0, .14f, 140, 72, .9f, 28, Synth.Wave.Sine, .003f).Hiss(0, .05f, 1100, 650, .5f, 60)
                 .Tone(.16f, .07f, 260, 160, .5f, 70).Hiss(.16f, .018f, 2400, 1700, .4f, 170)
                 .Tone(.26f, .07f, 240, 150, .45f, 70).Hiss(.26f, .018f, 2200, 1600, .35f, 170);
                for (int i = 0; i < 13; i++)
                {
                    float t = .36f + i * .045f, f = s.Roll(520, 680);
                    s.Tone(t, .035f, f, f * .78f, .34f, 120).Hiss(t, .015f, 1700, 1200, .2f, 190);
                }
                foreach (float t in new[] { 1.02f, 1.22f, 1.42f })
                    s.Tone(t, .18f, 170, 105, .85f, 32).Hiss(t, .035f, 1200, 760, .35f, 90);
                return Settle(s.LowPass(3600).Done(.3f), .3f);
            }),
            ("crapsdice", () => // Craps zarı: sert el savurması, arka duvara çarpma ve çuhada sık seken zarlar
            {
                var s = new Synth(1.15f, 59);
                s.Tone(0, .055f, 290, 180, .55f, 90, Synth.Wave.Sine, .002f).Hiss(0, .035f, 1500, 1100, .42f, 70)
                 .Hiss(0, .13f, 700, 1500, .32f, 14, .015f, .8f);
                s.Tone(.16f, .1f, 320, 170, .95f, 40).Hiss(.16f, .035f, 1800, 1000, .75f, 95).Tone(.16f, .03f, 2100, 1800, .3f, 150);
                for (int i = 0; i < 12; i++)
                {
                    float t = .28f + i * .052f + s.Roll(-.009f, .009f), f = s.Roll(980, 1450);
                    s.Tone(t, .045f, f, f * .72f, s.Roll(.3f, .55f), 120).Hiss(t, .018f, 2600, 1800, .25f, 170);
                }
                s.Tone(.94f, .1f, 620, 410, .7f, 55).Hiss(.94f, .03f, 1700, 1100, .35f, 120)
                 .Tone(1f, .1f, 560, 380, .55f, 58).Hiss(1f, .025f, 1500, 1000, .3f, 130);
                return Settle(s.LowPass(4200).Done(.3f), .3f);
            }),
            ("sicbodice", () => // Sic Bo zar kabı: içinde sallanan zarlar, masaya oturan kap ve üç sekme
            {
                var s = new Synth(1.35f, 61);
                for (int i = 0; i < 10; i++)
                {
                    float t = .02f + i * .045f + s.Roll(-.008f, .008f), f = s.Roll(1500, 2600);
                    s.Tone(t, .035f, f, f * .85f, .35f, 130).Hiss(t, .02f, 3400, 2400, .22f, 190);
                }
                s.Tone(.56f, .16f, 190, 110, .95f, 30).Hiss(.56f, .04f, 1200, 700, .5f, 80);
                foreach (var (t, f) in new[] { (.7f, 1200f), (.84f, 1040f), (1f, 1320f) })
                    s.Tone(t, .08f, f, f * .7f, .55f, 78).Hiss(t, .02f, 2600, 1800, .26f, 160);
                return Settle(s.LowPass(4000).Done(.28f), .28f);
            }),

            // ---------- eğlence masaları ve akvaryum (#1241) ----------
            ("pool", () => // bilardo: ıstaka vuruşu, sert iki top toku ve çuhada kısa kayma
            {
                var s = new Synth(.55f, 71);
                s.Tone(0, .035f, 520, 310, .45f, 90, Synth.Wave.Sine, .001f).Hiss(0, .016f, 2400, 1800, .3f, 180)
                 .Tone(.08f, .05f, 2750, 2550, .85f, 120, Synth.Wave.Sine, .0008f).Tone(.08f, .03f, 4100, 3700, .35f, 160)
                 .Hiss(.08f, .014f, 4800, 3800, .4f, 220)
                 .Tone(.19f, .045f, 2480, 2280, .55f, 130, Synth.Wave.Sine, .0008f).Hiss(.19f, .012f, 4400, 3500, .25f, 220)
                 .Hiss(.1f, .32f, 900, 520, .14f, 5f, .02f, 1f);
                return Settle(s.LowPass(5400).Done(.24f), .24f);
            }),
            ("foosball", () => // langırt: çubuk tıkı, sert plastik top vuruşu ve yan tahta sekmesi
            {
                var s = new Synth(.5f, 73);
                s.Hiss(0, .04f, 1600, 2200, .35f, 75).Tone(.05f, .07f, 410, 240, .85f, 65, Synth.Wave.Sine, .0015f)
                 .Tone(.05f, .035f, 1650, 1350, .6f, 120).Hiss(.05f, .02f, 3400, 2600, .45f, 160)
                 .Tone(.22f, .06f, 320, 190, .55f, 75).Hiss(.22f, .018f, 2400, 1800, .3f, 170);
                return Settle(s.LowPass(4600).Done(.24f), .24f);
            }),
            ("airhockey", () => // hava hokeyi: ince hava yatağı, plastik disk vuruşu ve kenar sekmesi
            {
                var s = new Synth(.48f, 79);
                s.Hiss(0, .42f, 1200, 1500, .12f, 2.5f, .03f, .9f)
                 .Tone(.02f, .045f, 1180, 880, .85f, 110, Synth.Wave.Sine, .001f).Hiss(.02f, .018f, 3800, 2900, .45f, 180)
                 .Tone(.17f, .04f, 1420, 1100, .55f, 120).Hiss(.17f, .015f, 3400, 2700, .3f, 190)
                 .Tone(.31f, .035f, 980, 780, .35f, 130);
                return Settle(s.LowPass(4800).Done(.22f), .22f);
            }),
            ("arcade", () => // atari: buton tıkı ve kısa retro bip dizisi
            {
                var s = new Synth(.45f, 83);
                s.Hiss(0, .012f, 3200, 2400, .35f, 200)
                 .Tone(.02f, .07f, 880, 880, .65f, 32, Synth.Wave.Square, .002f)
                 .Tone(.11f, .07f, 1318, 1318, .6f, 32, Synth.Wave.Square, .002f)
                 .Tone(.21f, .12f, 1047, 1175, .55f, 22, Synth.Wave.Square, .002f);
                return Settle(s.LowPass(3800).Done(.2f), .2f);
            }),
            ("pinball", () => // pinball: palet bobini vuruşu, kısa zil bipi ve metal top tıkı
            {
                var s = new Synth(.62f, 89);
                s.Tone(0, .08f, 185, 105, .85f, 52, Synth.Wave.Sine, .002f).Hiss(0, .025f, 2200, 1500, .45f, 140)
                 .Tone(.09f, .16f, 1568, 1568, .55f, 18, Synth.Wave.Sine, .002f)
                 .Tone(.18f, .18f, 2093, 2093, .5f, 16, Synth.Wave.Sine, .002f)
                 .Tone(.36f, .05f, 260, 160, .6f, 70).Hiss(.36f, .02f, 2800, 2100, .35f, 160);
                return Settle(s.LowPass(4800).Done(.24f), .24f);
            }),
            ("aquarium", () => // akvaryum: çok kısık su hareketi ve birkaç yumuşak yükselen kabarcık
            {
                var s = new Synth(.85f, 97);
                s.Hiss(0, .78f, 340, 620, .3f, 1.4f, .08f, 1.1f);
                foreach (var (t, f) in new[] { (.06f, 440f), (.21f, 560f), (.38f, 490f), (.55f, 640f), (.68f, 520f) })
                    s.Tone(t, .085f, f, f * 1.85f, .55f, 28, Synth.Wave.Sine, .01f);
                return Settle(s.LowPass(1800).Done(.12f), .12f);
            }),

            ("beep", () => // yumuşak CRT/arcade tonu: sinüs, hafif 3. harmonik ve ufak tuş tıkı
            {
                var s = new Synth(.3f)
                    .Tone(0, .08f, 988, 988, .55f, 13, Synth.Wave.Sine, .004f)
                    .Tone(0, .08f, 2964, 2964, .09f, 18, Synth.Wave.Sine, .004f)
                    .Tone(.11f, .14f, 1319, 1319, .55f, 14, Synth.Wave.Sine, .004f)
                    .Tone(.11f, .14f, 3957, 3957, .08f, 16, Synth.Wave.Sine, .004f)
                    .Hiss(0, .012f, 2800, 2200, .22f, 190).Tone(0, .012f, 520, 380, .3f, 170);
                return s.Done(.16f);
            }),
            ("mine", () => // mayın kutusu açılır: kısa tahta tıkırtısı ve kilit sesi
                new Synth(.24f).Tone(0, .06f, 540, 290, .85f, 75).Hiss(0, .022f, 2400, 1500, .7f, 160)
                    .Tone(.09f, .07f, 680, 380, .65f, 70).Hiss(.09f, .02f, 2900, 1900, .55f, 170).Done(.22f)),
            ("peg", () => // plinko topu pirinç çiviye değer: kısa, ince tık
                new Synth(.24f).Tone(0, .05f, 1520, 1260, .55f, 90, Synth.Wave.Sine, .001f).Tone(0, .06f, 610, 430, .6f, 70, Synth.Wave.Sine, .001f).Hiss(0, .01f, 4200, 3200, .3f, 230).Done(.2f)),
            ("rocket", () => // süzülmüş itki uğultusu ve yumuşak yükselen ton
            {
                var s = new Synth(.85f)
                    .Hiss(0, .78f, 240, 1500, .7f, 1.8f, .12f, .85f)
                    .Hiss(0, .72f, 110, 320, .5f, 2.2f, .12f, 1.1f);
                for (int h = 1; h <= 3; h++) s.Tone(.04f, .62f, 150 * h, 560 * h, .3f / (h * h + .4f), 2.6f, Synth.Wave.Sine, .12f);
                return s.Done(.24f);
            }),
            ("jackpot", () => // zil, yükselen ezgi, dökülen paralar
            {
                var s = new Synth(2.9f);
                for (int i = 0; i < 27; i++) s.Tone(i * .07f, .16f, i % 2 == 0 ? 2093 : 2349, i % 2 == 0 ? 2093 : 2349, .3f, 22);
                for (int i = 0; i < 14; i++) s.Tone(i * .11f, .5f, major[i % 7], major[i % 7], .6f, 6).Tone(i * .11f, .3f, major[i % 7] * 2, major[i % 7] * 2, .2f, 10);
                for (int i = 0; i < 36; i++) { float f = s.Roll(3200, 5400); s.Tone(s.Roll(.5f, 2.6f), .06f, f, f, .24f, 80); }
                foreach (float f in new[] { 1047f, 1319, 1568 }) s.Tone(1.9f, .95f, f, f, .5f, 4);
                return s.Done(.5f);
            }),
            ("glass", () => // ufak cam dokunuşu tıkı, harmonik dışı cam tınısı ve çok hafif ahşap tezgâh oturuşu
            {
                var s = new Synth(.4f)
                    .Hiss(0, .014f, 3400, 2600, .32f, 190).Tone(0, .02f, 420, 300, .24f, 120)
                    .Tone(0, .35f, 3136, 3136, .6f, 14).Tone(0, .3f, 4820, 4820, .35f, 20).Tone(.01f, .2f, 6900, 6900, .1f, 30)
                    .Tone(.002f, .32f, 3710, 3680, .22f, 17).Tone(.004f, .26f, 5730, 5760, .12f, 24).Tone(.008f, .18f, 8230, 8190, .05f, 36)
                    .Tone(.015f, .11f, 150, 96, .45f, 38, Synth.Wave.Sine, .004f).Hiss(.015f, .06f, 420, 260, .16f, 60, .008f);
                return s.Done(.18f);
            }),

            // ---------- kapı ve kasa ----------
            ("entry", () => // mandal, süzülmüş ahşap kapı sesi ve zengin pirinç kapı çanı
            {
                var s = new Synth(.65f)
                    .Hiss(0, .02f, 2800, 2200, .35f, 150).Tone(0, .035f, 340, 250, .35f, 90, Synth.Wave.Sine, .003f)
                    .Hiss(.05f, .27f, 260, 430, .34f, 4.5f, .04f, .75f).Tone(.05f, .25f, 190, 255, .16f, 6, Synth.Wave.Sine, .05f).Hiss(.1f, .2f, 520, 640, .12f, 7, .05f, .9f)
                    .Tone(.2f, .42f, 1568, 1568, .45f, 8.5f, Synth.Wave.Sine, .003f)
                    .Tone(.2f, .34f, 3136, 3136, .22f, 12, Synth.Wave.Sine, .003f)
                    .Tone(.2f, .3f, 4328, 4300, .12f, 15, Synth.Wave.Sine, .003f)
                    .Tone(.2f, .24f, 5960, 6000, .06f, 19, Synth.Wave.Sine, .003f)
                    .Tone(.2f, .2f, 1745, 1745, .1f, 20, Synth.Wave.Sine, .003f)
                    .Hiss(.2f, .02f, 4200, 3400, .2f, 160);
                return s.Done(.2f);
            }),
            ("cash", () => // çekmece ve yazar kasa zili
            {
                var s = new Synth(.9f).Hiss(0, .05f, 1800, 3000, .9f, 45).Hiss(.07f, .04f, 2600, 1800, .7f, 60).Tone(.12f, .1f, 170, 110, .9f, 38);
                foreach (var (f, loud) in new[] { (2093f, .6f), (2637f, .45f), (4186f, .2f) }) s.Tone(.15f, .72f, f, f, loud, 6);
                return s.Done(.32f);
            }),

            // ---------- yeni odaların sesleri (#1173) ----------
            ("crate", () => // yükleme kapısında yere inen ağır tahta kasa: tok gövde, kısa tahta sarsıntısı
            {
                var s = new Synth(.58f, 67);
                s.Tone(0, .22f, 125, 62, 1, 26, Synth.Wave.Sine, .003f)
                 .Hiss(0, .06f, 520, 260, .55f, 60).Tone(0, .06f, 460, 300, .4f, 80)
                 .Hiss(.05f, .06f, 1300, 800, .25f, 70).Tone(.11f, .07f, 280, 190, .32f, 60)
                 .Hiss(.11f, .03f, 2100, 1500, .2f, 130);
                return Settle(s.LowPass(3000).Done(.33f), .33f);
            }),
            ("cloche", () => // mutfakta kalkan metal tepsi kapağı: kısa çınlama ve ince titrek tını
            {
                var s = new Synth(.78f, 71);
                s.Tone(0, .03f, 1600, 1200, .45f, 140).Hiss(0, .015f, 4200, 3400, .35f, 200)
                 .Tone(.015f, .62f, 2349, 2349, .46f, 7.5f, Synth.Wave.Sine, .002f)
                 .Tone(.015f, .5f, 3560, 3540, .24f, 11).Tone(.015f, .4f, 5320, 5340, .1f, 16)
                 .Tone(.03f, .48f, 2790, 2800, .16f, 13).Tone(.035f, .3f, 6420, 6400, .05f, 22)
                 .Hiss(.05f, .38f, 1500, 2600, .14f, 4, .08f, .9f);
                return Settle(s.LowPass(8000).Done(.27f), .27f);
            }),
            ("cashcount", () => // sayım makinesi: kısa motor uğultusu, hızla geçen banknotlar ve duruş
            {
                var s = new Synth(1.3f, 73);
                s.Tone(0, 1.08f, 118, 132, .35f, 1.2f, Synth.Wave.Saw, .04f)
                 .Hiss(0, 1.08f, 420, 560, .22f, 1.4f, .04f, 1f);
                for (int i = 0; i < 24; i++)
                {
                    float t = .04f + i * .043f, f = s.Roll(2100, 3400);
                    s.Hiss(t, .032f, 2300, 3900, .55f, 85, .004f, .9f)
                     .Tone(t + .006f, .025f, f, f * .94f, .18f, 130);
                }
                s.Tone(1.08f, .12f, 150, 90, .55f, 32).Hiss(1.08f, .05f, 900, 500, .3f, 70);
                return Settle(s.LowPass(5200).Done(.24f), .24f);
            }),
            ("curtain", () => // 1 gecelik odanın perdesi düşer: yumuşak kumaş hışırtısı ve yere oturan boğuk uç
            {
                var s = new Synth(.95f, 79);
                s.Hiss(0, .72f, 1500, 650, .42f, 2.8f, .05f, 1.15f)
                 .Hiss(.06f, .6f, 450, 700, .26f, 3.4f, .09f, 1f);
                for (int i = 0; i < 9; i++)
                {
                    float t = .05f + i * .075f + s.Roll(-.01f, .01f);
                    s.Hiss(t, .06f, 1100, 2300, .25f, 28, .02f, 1.1f);
                }
                s.Tone(.72f, .14f, 145, 84, .55f, 36, Synth.Wave.Sine, .02f).Hiss(.72f, .04f, 700, 420, .22f, 60);
                return Settle(s.LowPass(4200).Done(.21f), .21f);
            }),
            ("revolving", () => // döner kapı: yumuşak süpürme, alçak gıcırtı ve kanat geçerken üç yumuşak tık
            {
                var s = new Synth(1.3f, 83);
                s.Hiss(0, .98f, 260, 540, .42f, 2.2f, .08f, .8f)
                 .Hiss(.1f, .8f, 900, 1400, .17f, 2.6f, .1f, 1f)
                 .Tone(.06f, .72f, 215, 268, .2f, 5.5f, Synth.Wave.Saw, .05f)
                 .Tone(.1f, .64f, 430, 520, .09f, 6.5f, Synth.Wave.Sine, .06f);
                foreach (float t in new[] { .34f, .72f, 1.04f })
                    s.Hiss(t, .045f, 1300, 800, .28f, 70, .01f, .85f).Tone(t, .05f, 165, 100, .32f, 70);
                return Settle(s.LowPass(3400).Done(.22f), .22f);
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
            ("queue", () => // sırada bekleyen kalabalığın fısıltılı uğultusu
                new Synth(1.1f, 9).Babble(6, .8f).Hiss(.05f, .12f, 500, 420, .5f, 12, .02f)
                    .Hiss(.02f, .9f, 3000, 3600, .45f, .5f, .1f, .85f).Done(.34f)),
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
            ("gunshot", () => // üç hızlı silah sesi: patlama ve yankı
            {
                var s = new Synth(.95f);
                foreach (float t in new[] { 0f, .19f, .36f })
                    s.Tone(t, .09f, 190, 48, 1, 34, Synth.Wave.Saw).Hiss(t, .16f, 2400, 650, 1, 18, .001f, .45f);
                return s.Done(.58f);
            }),
            ("glassbreak", () => // kırılan vitrin camı: tiz şangırtı ve dökülen parçalar
            {
                var s = new Synth(1.1f);
                s.Hiss(0, .18f, 5200, 2400, 1, 14, .001f, .35f);
                for (int i = 0; i < 12; i++)
                {
                    float t = .03f + i * .07f, f = s.Roll(2600, 6400);
                    s.Tone(t, .14f, f, f * .92f, .45f, 28);
                }
                return s.Done(.45f);
            }),
            ("sledgehammer", () => // balyoz darbesi: ağır güm ve kırılan tahta
                new Synth(.75f).Tone(0, .24f, 115, 36, 1, 14).Hiss(.01f, .2f, 1400, 420, .9f, 16).Tone(.06f, .14f, 480, 180, .55f, 24, Synth.Wave.Saw).Done(.55f)),
            // ---------- kendi sesi olmayan on bir kart (#695) ----------
            ("ask", () => // çekingen iki tık, sonra boğazını temizler: zam isteyen çalışan
                new Synth(.75f).Tone(0, .07f, 430, 340, .7f, 62).Hiss(0, .012f, 1500, 1100, .4f, 190).Tone(.15f, .07f, 440, 345, .6f, 62).Hiss(.15f, .012f, 1500, 1100, .3f, 190)
                    .Tone(.42f, .11f, 175, 150, .55f, 15, Synth.Wave.Saw, .015f).Tone(.57f, .13f, 160, 128, .5f, 14, Synth.Wave.Saw, .015f).Done(.3f)),
            ("drawer", () => // kasa çekmecesi: rayında takırdayarak açılır, içi neredeyse boş
            {
                var s = new Synth(.9f);
                for (int i = 0; i < 9; i++) s.Tone(i * .03f, .025f, 880 + i * 45, 820 + i * 45, .6f, 130);
                s.Tone(.29f, .22f, 740, 730, .9f, 17).Tone(.29f, .18f, 1660, 1650, .45f, 22);
                foreach (float t in new[] { .5f, .6f, .74f }) { float f = s.Roll(3300, 3900); s.Tone(t, .12f, f, f, .4f, 40); }
                return s.Done(.3f);
            }),
            ("psst", () => // gizlice çağıran: "pst", bir daha
                new Synth(.8f).Hiss(0, .02f, 1300, 1000, .8f, 160).Hiss(.03f, .26f, 6200, 6800, .9f, 7, .015f, .5f).Hiss(.42f, .02f, 1300, 1000, .7f, 160).Hiss(.45f, .22f, 6000, 6600, .75f, 9, .015f, .5f).Done(.26f)),
            ("scuffle", () => // itişme: kayan ayaklar, devrilen sandalye, homurtu
                new Synth(.95f).Hiss(0, .18f, 700, 1500, .8f, 9, .02f, .6f).Hiss(.2f, .16f, 1300, 650, .7f, 10, .02f, .6f).Tone(.05f, .28f, 190, 130, .4f, 6, Synth.Wave.Saw, .03f)
                    .Tone(.48f, .16f, 145, 82, 1, 26).Hiss(.48f, .05f, 1200, 700, .7f, 70).Tone(.62f, .1f, 175, 120, .6f, 40).Tone(.71f, .08f, 185, 130, .35f, 45).Done(.42f)),
            ("toolbox", () => // alet çantası: kapağı açılır, anahtarlar birbirine vurur
            {
                var s = new Synth(1f).Tone(0, .05f, 900, 700, .6f, 90).Tone(.06f, .22f, 340, 460, .14f, 7, Synth.Wave.Saw, .02f);
                foreach (float t in new[] { .3f, .37f, .48f, .54f, .68f }) { float f = s.Roll(1500, 2500); s.Tone(t, .24f, f, f, .5f, 20).Tone(t, .16f, f * 2.41f, f * 2.4f, .24f, 30).Hiss(t, .012f, 4200, 3400, .4f, 230); }
                return s.Done(.28f);
            }),
            ("coins", () => // avuçtan tablaya dökülen az sayıda madeni para, sonuncusu döne döne durur
            {
                var s = new Synth(1.15f);
                foreach (float t in new[] { 0, .07f, .13f, .24f }) { float f = s.Roll(3600, 4700); s.Tone(t, .2f, f, f, .55f, 24).Tone(t, .1f, f * 1.51f, f * 1.51f, .25f, 40); }
                for (float t = .36f, gap = .085f; gap > .016f; t += gap, gap *= .86f) s.Tone(t, .04f, 4100, 4050, .38f, 75);
                return s.Done(.26f);
            }),
            ("pen", () => // veresiye defteri: üç kısa çizik, sonra basılan mühür
            {
                var s = new Synth(1f);
                foreach (var (t, len) in new[] { (0f, .09f), (.12f, .07f), (.22f, .13f) }) s.Hiss(t, len, 3300, 4600, .5f, 9, .01f, .45f);
                return s.Tone(.56f, .2f, 175, 105, 1, 22).Hiss(.56f, .04f, 1100, 700, .6f, 80).Tone(.8f, .07f, 420, 330, .45f, 60).Done(.3f);
            }),
            ("patrol", () => // uzaktan geçen devriye: iki kısa vın, sonra bir ıslık
            {
                var s = new Synth(1.5f);
                foreach (float t in new[] { 0, .42f }) s.Tone(t, .2f, 620, 980, .6f, .8f, Synth.Wave.Sine, .03f).Tone(t + .2f, .2f, 980, 640, .55f, 2, Synth.Wave.Sine, .004f);
                for (int i = 0; i < 9; i++) s.Tone(.95f + i * .045f, .043f, i % 2 == 0 ? 2350 : 2150, i % 2 == 0 ? 2350 : 2150, .5f, 3);
                return s.Hiss(.95f, .4f, 3000, 2800, .15f, 2, .01f, .4f).Done(.24f);
            }),
            ("page", () => // defterde ağır ağır çevrilen iki yaprak
                new Synth(1.3f).Hiss(0, .42f, 520, 1500, .7f, 2.2f, .14f, .8f).Tone(.4f, .05f, 520, 400, .22f, 60).Hiss(.66f, .46f, 480, 1400, .6f, 2.2f, .16f, .8f).Tone(1.1f, .05f, 500, 390, .2f, 60).Done(.2f)),
            ("hotelbell", () => // resepsiyon zili: bir dokunuş
                new Synth(1.4f).Tone(0, .02f, 3000, 2600, .4f, 200).Tone(0, 1.35f, 2217, 2217, .7f, 3.2f).Tone(0, .9f, 4435, 4435, .28f, 5).Tone(0, .5f, 6650, 6650, .12f, 9).Done(.24f)),
            ("derbybell", () => // at yarışı makinesi (#932): kapı açılırken dört çabuk vuruş
            {
                var s = new Synth(.75f);
                for (int i = 0; i < 4; i++) s.Tone(i * .075f, .42f, 1568, 1568, .5f, 9).Tone(i * .075f, .25f, 3136, 3136, .16f, 14);
                return s.Done(.2f);
            }),
            ("tear", () => // duvardan sökülen eski kâğıt: çatlar, boydan boya yırtılır
            {
                var s = new Synth(.95f).Hiss(.02f, .7f, 1700, 4200, .5f, .8f, .02f, 1.2f);
                for (int i = 0; i < 26; i++) s.Hiss(s.Roll(0, .7f), .014f, 2600, 4600, .9f, 170);
                return s.Hiss(.76f, .1f, 1100, 600, .6f, 30).Done(.26f);
            }),

            // ---------- insanların hareketleri (PeopleSounds): kısa ve yumuşak ----------
            ("sit", () => // minder çöker, ahşap sandalye hafif esner
            {
                var s = new Synth(.3f)
                    .Hiss(0, .19f, 400, 220, .9f, 8.5f, .006f, .8f)
                    .Tone(.005f, .19f, 118, 68, .9f, 13, Synth.Wave.Sine, .006f)
                    .Tone(.015f, .17f, 210, 158, .4f, 15, Synth.Wave.Sine, .012f)
                    .Hiss(.05f, .23f, 560, 340, .3f, 8, .025f, 1f)
                    .Tone(.07f, .2f, 260, 330, .08f, 6, Synth.Wave.Sine, .03f);
                return s.Done(.2f);
            }),
            ("stand", () => // ahşap sandalye gıcırdar, minder bırakır
            {
                var s = new Synth(.34f)
                    .Hiss(0, .22f, 720, 1050, .55f, 7.5f, .025f, .55f)
                    .Tone(.02f, .16f, 175, 228, .22f, 10, Synth.Wave.Sine, .025f)
                    .Tone(.02f, .13f, 350, 420, .06f, 15, Synth.Wave.Sine, .03f)
                    .Hiss(.04f, .18f, 340, 520, .16f, 12, .03f, 1f)
                    .Tone(.22f, .08f, 150, 98, .5f, 42, Synth.Wave.Sine, .004f)
                    .Hiss(.22f, .03f, 640, 420, .2f, 90);
                return s.Done(.18f);
            }),
            ("leave", () => // ahşap kapı yumuşakça döner, tok kapanır; girişteki çan yok
                new Synth(.72f).Hiss(0, .3f, 320, 175, .5f, 4.5f, .04f, .7f).Tone(.02f, .26f, 240, 155, .18f, 6, Synth.Wave.Sine, .04f)
                    .Hiss(.18f, .2f, 480, 700, .2f, 5, .04f, .9f)
                    .Tone(.4f, .17f, 118, 66, .9f, 24, Synth.Wave.Sine, .004f).Hiss(.4f, .06f, 620, 340, .45f, 60, .004f)
                    .Hiss(.49f, .02f, 2500, 2100, .25f, 160).Done(.22f)),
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
            ("piano", () => // tek bir yumuşak akor: keçe çekiç, hafif unison sıcaklığı, doğal sönen harmonikler. Müzik değil
            {
                var s = new Synth(2.2f);
                float[] chord = { 130.8f, 196, 246.9f, 329.6f };
                for (int i = 0; i < chord.Length; i++)
                {
                    float t = i * .042f, len = 2.2f - t, f = chord[i];
                    foreach (float det in new[] { -.45f, .45f })
                        for (int h = 1; h <= 5; h++)
                            s.Tone(t, len, (f + det) * h, (f + det) * h, .32f / (h * h + .2f * h), 1.15f + h * .75f, Synth.Wave.Sine, .008f + h * .002f);
                    s.Hiss(t, .045f, 520, 240, .32f, 42, .005f, .9f) // keçe çekiç
                     .Tone(t, .07f, 95, 62, .28f, 45, Synth.Wave.Sine, .004f);
                }
                return s.LowPass(3200).Done(.25f);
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
            ("shaker", () => // buzlu çalkalayıcı: yumuşak sallama ve birbirine değen buzlar
            {
                var s = new Synth(1.15f);
                for (int i = 0; i < 9; i++)
                {
                    float t = Math.Max(0, i * .118f + s.Roll(-.008f, .008f)), f = s.Roll(2400, 3600);
                    s.Hiss(t, .095f, 2600, 3900, i % 2 == 0 ? .62f : .46f, 30, .014f, .85f)
                     .Tone(t + .012f, .045f, f, f * .93f, .24f, 95, Synth.Wave.Sine, .006f);
                }
                return s.Hiss(.02f, .98f, 1200, 1700, .12f, 1.8f, .12f, 1.1f).Done(.17f);
            }),
            ("tray", () => // tepside birbirine değen bardaklar
                new Synth(.45f).Tone(0, .07f, 430, 300, .5f, 55).Tone(0, .26f, 2637, 2637, .45f, 19).Tone(.075f, .24f, 3322, 3322, .35f, 21).Tone(.15f, .26f, 2960, 2960, .28f, 21).Done(.16f)),

            // ---------- hareketle aynı anda çalanlar (#695) ----------
            ("pour", () => // bardağa dökülen içki: yumuşak akan sıvı ve yükselen köpürtü
            {
                var s = new Synth(.68f)
                    .Hiss(0, .62f, 720, 1550, .5f, 1.5f, .06f, .75f)
                    .Hiss(.04f, .5f, 2400, 3200, .14f, 2.2f, .08f, 1f);
                for (int i = 0; i < 11; i++)
                {
                    float t = .02f + i * .052f + s.Roll(-.015f, .015f), f = 380 + i * 46 + s.Roll(-35, 35);
                    s.Tone(t, .085f, f, f * 1.6f, .34f, 26, Synth.Wave.Sine, .012f);
                }
                return s.Done(.17f);
            }),
            ("tea", () => // demlikten ince belliye çay: yumuşak akış ve tabağa değen bardak
            {
                var s = new Synth(.6f)
                    .Hiss(0, .41f, 1250, 2450, .5f, 2.3f, .05f, .72f)
                    .Hiss(.02f, .38f, 600, 900, .16f, 2.6f, .06f, .9f);
                for (int i = 0; i < 7; i++)
                {
                    float t = .015f + i * .052f + s.Roll(-.01f, .01f), f = 720 + i * 82 + s.Roll(-40, 40);
                    s.Tone(t, .075f, f, f * 1.45f, .3f, 28, Synth.Wave.Sine, .01f);
                }
                return s.Tone(.43f, .16f, 2350, 2350, .6f, 30, Synth.Wave.Sine, .002f)
                    .Tone(.43f, .1f, 3890, 3290, .22f, 46).Tone(.43f, .05f, 700, 560, .3f, 80).Hiss(.43f, .015f, 3600, 3000, .18f, 160).Done(.2f);
            }),
            ("papers", () => // karıştırılan evrak, masada düzeltilir
                new Synth(.72f).Hiss(0, .2f, 1900, 3600, .7f, 7, .03f, 1f).Hiss(.23f, .17f, 3300, 1800, .6f, 9, .02f, 1f).Tone(.48f, .05f, 380, 250, .5f, 70).Hiss(.48f, .03f, 1800, 1300, .5f, 100).Tone(.59f, .05f, 380, 250, .4f, 70).Done(.18f)),
            ("phone", () => // kaldırılan ahize, iki kısa hat sesi
                new Synth(.7f).Hiss(0, .018f, 2400, 1900, .8f, 170).Tone(0, .05f, 520, 360, .6f, 70).Hiss(.09f, .014f, 3200, 2700, .5f, 200).Tone(.24f, .14f, 425, 425, .32f, 2, Synth.Wave.Sine, .01f).Tone(.46f, .18f, 425, 425, .3f, 6, Synth.Wave.Sine, .01f).Done(.16f)),
            ("notes", () => // sayılan üç banknot ve tezgâha bırakılan deste
                new Synth(.56f).Hiss(0, .07f, 2300, 4000, .8f, 40, .006f).Hiss(.12f, .07f, 2500, 4200, .7f, 40, .006f).Hiss(.24f, .08f, 2300, 3900, .75f, 36, .006f).Tone(.4f, .07f, 260, 180, .55f, 55).Hiss(.4f, .04f, 1500, 1000, .5f, 75).Done(.17f)),
            ("thud", () => // kaldırıma düşen gövde: tok vuruş, küçük sekme, ayakkabının sürtmesi (#1210)
                new Synth(.5f).Tone(0, .22f, 118, 44, 1, 16, Synth.Wave.Sine, .003f).Hiss(0, .06f, 700, 260, .8f, 46, .003f).Tone(.15f, .12f, 96, 52, .45f, 26).Hiss(.15f, .05f, 520, 280, .35f, 55).Hiss(.24f, .16f, 1500, 800, .16f, 12, .03f, .8f).Done(.42f)),
            ("tussle", () => // fedai araya girer: tok iki itiş, sürtünen kumaş
                new Synth(.62f).Tone(0, .16f, 155, 78, 1, 24).Hiss(0, .07f, 1100, 600, .7f, 48).Hiss(.09f, .16f, 900, 1700, .4f, 11, .02f, .8f).Tone(.26f, .17f, 140, 70, .85f, 23).Hiss(.26f, .07f, 1000, 560, .6f, 48).Done(.36f)),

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
            ("clap", () => // birkaç kişinin seyrek alkışı: birbirini aralayan çift el sesleri
            {
                var s = new Synth(.95f, 8);
                for (int i = 0; i < 11; i++)
                {
                    float t = i * .08f + s.Roll(0, .035f), f = s.Roll(1050, 1850), l = s.Roll(.5f, .85f);
                    s.Hiss(t, .07f, f, f * .72f, l, 48, .0012f, .85f)
                     .Hiss(t + .004f, .05f, f * 1.5f, f * 1.05f, l * .35f, 75, .002f, 1f)
                     .Tone(t, .04f, 210, 150, l * .28f, 70, Synth.Wave.Sine, .001f);
                }
                return s.Done(.2f);
            }),

            // ---------- dans pisti ve DJ kabini (#649): müzik değil, tek tek hareketler ----------
            ("walk", () => // sakin salonda yürüyen ayak: iki yumuşak adım, kısık taban
                new Synth(.38f).Tone(0, .06f, 135, 82, .75f, 58, Synth.Wave.Sine, .004f).Hiss(0, .04f, 760, 420, .3f, 85, .004f)
                    .Tone(.22f, .065f, 128, 78, .65f, 56, Synth.Wave.Sine, .004f).Hiss(.22f, .045f, 700, 390, .28f, 80, .004f).Done(.12f)),
            ("step", () => // yere basan ayakkabı: tok topuk, ardından yumuşak taban
                new Synth(.22f).Tone(0, .09f, 160, 95, .8f, 46, Synth.Wave.Sine, .004f).Hiss(0, .05f, 900, 520, .35f, 70, .004f).Hiss(.055f, .07f, 1500, 900, .3f, 50, .008f).Done(.11f)),
            ("vinyl", () => // elin altında ileri geri kayan plak, sonra mikserin küçük tıkı
                new Synth(.34f).Hiss(0, .11f, 1100, 2300, .6f, 14, .015f, .6f).Hiss(.11f, .1f, 2100, 1000, .5f, 16, .015f, .6f).Tone(.25f, .03f, 1150, 850, .5f, 130, Synth.Wave.Sine, .003f).Hiss(.25f, .015f, 3000, 2500, .35f, 180, .003f).Done(.1f)),

            ("canary", () => // kafesteki kanaryanın kısa, neşeli ötüşü: birkaç heceli cıvıl (#975)
                new Synth(.72f, 11).Tone(0, .09f, 2350, 3300, .55f, 18, Synth.Wave.Sine, .008f)
                    .Tone(.11f, .08f, 2850, 3900, .5f, 22, Synth.Wave.Sine, .008f)
                    .Tone(.24f, .12f, 2500, 3600, .55f, 15, Synth.Wave.Sine, .008f)
                    .Tone(.39f, .07f, 3200, 4100, .42f, 26, Synth.Wave.Sine, .006f)
                    .Tone(.48f, .13f, 2700, 3400, .45f, 14, Synth.Wave.Sine, .01f).Done(.45f)),

            ("ooh", () => // yan masadan birkaç kişinin kısık "oo"su: yükselip inen, boğuk sesler
            {
                var s = new Synth(1.05f, 23);
                for (int i = 0; i < 7; i++)
                {
                    float t = s.Roll(0, .09f), f = s.Roll(165, 285), l = s.Roll(.3f, .5f);
                    s.Tone(t, .3f, f * .94f, f * 1.1f, l, .6f, Synth.Wave.Sine, .11f).Tone(t + .26f, .6f, f * 1.1f, f * .84f, l, 4.5f, Synth.Wave.Sine, .05f)
                     .Tone(t, .7f, f * 2, f * 1.8f, l * .2f, 3, Synth.Wave.Sine, .12f);
                }
                return s.LowPass(1100).Done(.22f);
            }),
            ("cheer", () => new Synth(1.4f, 6).Hiss(0, 1.4f, 800, 1300, .5f, .9f, .3f).Babble(5, .5f).Done(.3f)),

            // ---------- şafak (#917) ----------
            ("gull", () => // iki uzun, bir kısa çığlık: sesi tepeden aşağı kırılır
            {
                var s = new Synth(1.5f, 17);
                foreach (var (at, len, top) in new[] { (0f, .42f, 1500f), (.5f, .36f, 1420f), (.93f, .26f, 1340f) })
                    s.Tone(at, len, top, top * .62f, .42f, 5, Synth.Wave.Saw, .03f).Tone(at + .02f, len - .02f, top * 1.5f, top * .95f, .1f, 7, Synth.Wave.Sine, .03f).Hiss(at, len, 2600, 1700, .06f, 7, .03f, .5f);
                return s.LowPass(2600).Done(.3f);
            }),
            ("ferry", () => Far(Tycoon.EngineSound.Whistle(), 620, .3f)), // uzaktaki vapurun düdüğü: tizleri suyun üstünde kalır
            ("firstcar", () => // boş sokaktan geçen ilk araba
                new Synth(2.6f, 23).Hiss(0, 2.5f, 300, 170, .5f, .9f, .7f, .95f).Hiss(0, 2.4f, 620, 330, .16f, 1, .7f, 1.1f).Tone(0, 2.4f, 92, 68, .2f, 1, Synth.Wave.Sine, .6f).LowPass(1100).Done(.3f)),
        };

        /// Uzaktan gelen ses: hz üstü süzülür, tepesi peak olur.
        static float[] Far(float[] d, float hz, float peak)
        {
            float a = 1 - (float)Math.Exp(-2 * Math.PI * hz / Synth.Hz), y = 0;
            for (int i = 0; i < d.Length; i++) d[i] = y += a * (d[i] - y);
            return Settle(d, peak);
        }

        /// Salonun uğultusu: sıcak hava yatağı, doğal kalabalık ve çok kısık uzak salon dokunuşları. Dikişsiz döner.
        public const float HumSeconds = 8;
        public static float[] Hum(bool crowd)
        {
            var s = new Synth(HumSeconds, crowd ? 21 : 12);
            s.Air(300, 2.2f, true).Babble(crowd ? 18 : 4, 1, true);
            var dice = new Random(crowd ? 53 : 29);
            int touches = crowd ? 8 : 5;
            for (int i = 0; i < touches; i++)
            {
                float t = .3f + (float)dice.NextDouble() * (HumSeconds - 1.1f);
                if (i % 2 == 0)
                {
                    float f = 1900 + (float)dice.NextDouble() * 2200;
                    s.Tone(t, .34f, f, f, .022f, 9, Synth.Wave.Sine, .004f)
                     .Tone(t, .22f, f * 1.57f, f * 1.57f, .007f, 14, Synth.Wave.Sine, .004f);
                }
                else s.Hiss(t, .3f, 1500, 2300, .03f, 9, .07f, .9f);
            }
            return Settle(s.LowPass(2100, true).Done(.8f), .8f);
        }

        /// Boş salonun oda tonu (#898): alçak boru vızıltısı, yumuşak oda havası ve seyrek damlayan musluk. Dikişsiz döner.
        public const float RoomSeconds = 8;
        public static float[] RoomTone()
        {
            var s = new Synth(RoomSeconds, 41);
            s.Air(180, .65f, true)
             .Drone(50, .14f, .25f, .15f)
             .Drone(100, .055f, .125f, .1f)
             .Drone(150, .02f);
            // seyrek damlalar: uçlardan uzak, döngü dikişini bozmaz
            foreach (var (t, f, loud) in new[] { (1.35f, 820f, .18f), (4.25f, 760f, .15f), (6.65f, 860f, .17f) })
                s.Tone(t, .05f, f, f * 1.75f, loud, 62, Synth.Wave.Sine, .002f)
                 .Tone(t + .01f, .035f, f * 1.9f, f * 2.4f, loud * .32f, 85, Synth.Wave.Sine, .002f);
            return Settle(s.LowPass(1900, true).Done(.55f), .55f);
        }

        /// Uzak sokak döngüsü (#898): alçak şehir havası ve seyrek uzak araba geçişi. Yağmur sesi Rain içindedir. Dikişsiz döner.
        public const float StreetSeconds = 8;
        public static float[] StreetBed()
        {
            var s = new Synth(StreetSeconds, 67);
            s.Air(210, 1.1f, true);
            foreach (var (t, len, f0, f1) in new[] { (.9f, 2.5f, 76f, 62f), (4.6f, 2.4f, 84f, 68f) })
                s.Hiss(t, len, 280, 170, .38f, 1.1f, .75f, .95f)
                 .Hiss(t + .15f, len - .2f, 520, 310, .14f, 1.2f, .7f, 1.1f)
                 .Tone(t + .1f, len - .2f, f0, f1, .16f, 1.1f, Synth.Wave.Sine, .7f);
            return Settle(s.LowPass(900, true).Done(.5f), .5f);
        }

        /// Limanın arka plan döngüsü (#1173): alçak deniz havası, iki yumuşak kıyı dalgası ve köpük hışırtısı. Dikişsiz döner.
        public const float HarborSeconds = 8;
        public static float[] HarborBed()
        {
            var s = new Synth(HarborSeconds, 97);
            s.Air(190, .85f, true).Air(520, .2f, true);
            foreach (var (t, len, f0, f1) in new[] { (.55f, 2.9f, 460f, 210f), (4.35f, 2.8f, 520f, 230f) })
                s.Hiss(t, len, f0, f1, .42f, 1.5f, .95f, 1.05f)
                 .Hiss(t + .25f, len - .5f, 240, 360, .16f, 1.7f, .9f, 1.1f);
            s.Hiss(1.4f, 1.4f, 1400, 700, .07f, 2.4f, .5f, 1.15f)
             .Hiss(5.2f, 1.3f, 1500, 760, .06f, 2.6f, .5f, 1.15f);
            return Settle(s.LowPass(1500, true).Done(.34f), .34f);
        }

        /// Duvar saatinin tek tıkı (#898): kısa, kuru mekanik tık ve hafif ahşap gövde.
        public static float[] ClockTick()
        {
            var d = Settle(new Synth(.065f, 83)
                .Tone(0, .018f, 1850, 1200, .55f, 220, Synth.Wave.Sine, .0008f)
                .Tone(.002f, .028f, 420, 260, .45f, 120, Synth.Wave.Sine, .001f)
                .Hiss(0, .012f, 3400, 2200, .35f, 260, .0008f, .8f)
                .LowPass(3600).Done(.35f), .35f);
            int edge = Math.Min(44, d.Length / 4); // 1 ms yumuşak uç: tıklama kalmaz
            for (int i = 0; i < edge; i++) { float w = i / (float)edge; d[i] *= w; d[d.Length - 1 - i] *= w; }
            return d;
        }

        /// DC kaymasını sıfırlar ve tepesini peak değerine oturtur.
        static float[] Settle(float[] d, float peak)
        {
            double mean = 0;
            for (int i = 0; i < d.Length; i++) mean += d[i];
            mean /= d.Length;
            float most = 1e-6f;
            for (int i = 0; i < d.Length; i++) { d[i] -= (float)mean; most = Math.Max(most, Math.Abs(d[i])); }
            for (int i = 0; i < d.Length; i++) d[i] *= peak / most;
            return d;
        }
    }
}
