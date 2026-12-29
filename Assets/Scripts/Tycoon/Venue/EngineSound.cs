using UnityEngine;

namespace Casino.Tycoon
{
    /// Yoldan geçen aracın motoru (#560, yalnız House Edge): araç yolda olduğu sürece çalar, kameradan uzaklaştıkça kısılır, araçla birlikte biter.
    public class EngineSound : MonoBehaviour
    {
        /// En yakındaki aracın yüksekliği: arka planda kısık kalır (#1173). Öneri.
        public const float Most = .18f;
        static AudioClip clip, paddles;

        AudioSource src;
        float loud, share; Vector3 origin; bool boat;

        /// O anki hız, metre/saniye. 0: rölanti.
        public float Speed;
        /// Motorun kalınlığı: otobüs 1'den az (#925).
        public float Deep = 1;
        /// Şu anki yükseklik, 0-1. Ses kapalıyken de hesaplanır.
        public float Loud => loud;

        /// share: devriye 1, arka plandaki araçlar daha az.
        public static EngineSound On(Transform car, float share)
        {
            if (!clip) clip = Clip("engine loop", Wave());
            return Make(car, share, clip);
        }
        static AudioClip Clip(string name, float[] d) { var c = AudioClip.Create(name, d.Length, 1, Synth.Hz, false); c.SetData(d, 0); return c; }
        static EngineSound Make(Transform car, float share, AudioClip clip)
        {
            var e = car.gameObject.AddComponent<EngineSound>();
            e.share = share;
            e.src = car.gameObject.AddComponent<AudioSource>();
            (e.src.clip, e.src.loop, e.src.spatialBlend, e.src.volume) = (clip, true, 0, 0);
            e.src.Play();
            return e;
        }

        // ---------- nehir gemisi (#838) ----------
        /// Geminin çarkı: suya vuran pallar. Gemi dururken susar. origin: geminin kurulduğu yer, kameranın hedefi ona göre ölçülür.
        public static EngineSound OnBoat(Transform wheel, Vector3 origin, float share)
        {
            if (!paddles) paddles = Clip("paddle loop", Paddles());
            var e = Make(wheel, share, paddles); (e.origin, e.boat) = (origin, true);
            return e;
        }

        /// İki saniyelik çark döngüsü: saniyede üç pal şapırtısı, altında alçak makine uğultusu. Baş ile son birleşince tıklamaz.
        public static float[] Paddles()
        {
            int n = Synth.Hz * 2; var dice = new System.Random(38); var d = new float[n]; var noise = new float[n];
            for (int i = 0; i < n; i++) noise[i] = (float)dice.NextDouble() * 2 - 1;
            float slow = 0, slower = 0, a = 1 - Mathf.Exp(-2 * Mathf.PI * 1100 / Synth.Hz), b = 1 - Mathf.Exp(-2 * Mathf.PI * 220 / Synth.Hz);
            for (int turn = 0; turn < 2; turn++) // ilk tur süzgeci ısıtır
                for (int i = 0; i < n; i++)
                {
                    slow += a * (noise[i] - slow); slower += b * (slow - slower);
                    float t = i / (float)n, beat = t * 6 % 1, slap = Mathf.Min(1, beat * 14) * Mathf.Exp(-beat * 4.5f) * Mathf.Min(1, (1 - beat) * 14);
                    d[i] = (slow - slower) * (.12f + slap) + .1f * Mathf.Sin(2 * Mathf.PI * 104 * t) + .05f * Mathf.Sin(2 * Mathf.PI * 208 * t); // 52 ve 104 Hz
                }
            return Even(d, .45f);
        }

        /// Kalkış düdüğü: buharlı, üç sesli; bir kısa bir uzun.
        public static float[] Whistle()
        {
            const float length = 2.6f; int n = (int)(Synth.Hz * length); var d = new float[n]; var dice = new System.Random(8); float air = 0; double turn = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Synth.Hz, on = Blast(t, .02f, .45f) + Blast(t, .62f, 1.85f);
                turn += 2 * System.Math.PI * (1 - .05f * Mathf.Exp(-(t < .6f ? t : t - .6f) * 9)) / Synth.Hz; // ses aşağıdan yükselip oturur
                air += .25f * ((float)dice.NextDouble() * 2 - 1 - air);
                float s = 0; foreach (float hz in new[] { 220f, 277, 330 }) s += (float)(System.Math.Sin(turn * hz) + .35 * System.Math.Sin(turn * hz * 2) + .12 * System.Math.Sin(turn * hz * 3));
                d[i] = on * (s / 3 + air * .5f);
            }
            return Even(d, .5f);
            static float Blast(float t, float from, float len) { float u = t - from; return u < 0 || u > len ? 0 : Mathf.Min(1, u * 18) * Mathf.Min(1, (len - u) * 5); }
        }
        static float[] Even(float[] d, float top)
        {
            float mean = 0, peak = 1e-6f; foreach (float x in d) mean += x / d.Length;
            foreach (float x in d) peak = Mathf.Max(peak, Mathf.Abs(x - mean));
            for (int i = 0; i < d.Length; i++) d[i] = (d[i] - mean) * top / peak;
            return d;
        }

        /// İki saniyelik motor döngüsü: egzoz uğultusu, gövde homurtusu, 4 silindir ateşleme zarfı ve hafif yol hışırtısı.
        /// Bütün süzgeçler döngüseldir; baş ile son birleşince tıklamaz.
        public static float[] Wave()
        {
            int n = Synth.Hz * 2;
            var dice = new System.Random(11);
            var white = new float[n];
            for (int i = 0; i < n; i++) white[i] = (float)dice.NextDouble() * 2 - 1;

            // İki geçişli döngüsel alçak-geçiren: birinci geçiş süzgeci ısıtır, ikinci çıktıyı yazar.
            float[] Low(float hz, float[] src)
            {
                float a = 1 - Mathf.Exp(-2 * Mathf.PI * hz / Synth.Hz), y = 0;
                for (int i = 0; i < n; i++) y += a * (src[i] - y);
                var o = new float[n];
                for (int i = 0; i < n; i++) { y += a * (src[i] - y); o[i] = y; }
                return o;
            }
            float Rms(float[] s)
            {
                float sum = 0;
                foreach (var x in s) sum += x * x;
                return Mathf.Sqrt(sum / n) + 1e-6f;
            }
            void Weigh(float[] s, float loud) { float g = loud / Rms(s); for (int i = 0; i < n; i++) s[i] *= g; }

            var exhaust = Low(115, Low(115, white)); // iki aşamalı egzoz uğultusu
            var body = Low(360, white);
            var bodyLow = Low(140, white);
            for (int i = 0; i < n; i++) body[i] -= bodyLow[i]; // 140-360 Hz motor gövdesi
            var road = Low(520, white); // hafif asfalt/lastik hışırtısı
            Weigh(exhaust, 1); Weigh(body, .8f); Weigh(road, .12f);

            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n * 2 * Mathf.PI;
                float fire = .5f + .5f * Mathf.Cos(t * 26); // döngüde 26 vuruş, saniyede 13: 4 silindir rölanti ateşlemesi
                float rough = .5f + .5f * Mathf.Cos(t * 13 + .6f); // saniyede 6.5 hafif pürüz
                float env = .4f + .6f * fire * (.78f + .22f * rough);
                d[i] = (exhaust[i] + body[i]) * env + road[i];
            }
            double mean = 0;
            for (int i = 0; i < n; i++) mean += d[i];
            mean /= n;
            float peak = 1e-6f;
            for (int i = 0; i < n; i++) { d[i] -= (float)mean; peak = Mathf.Max(peak, Mathf.Abs(d[i])); }
            float gain = .45f / peak;
            for (int i = 0; i < n; i++) d[i] *= gain;
            return d;
        }

        /// Kameranın baktığı yere uzaklığa göre 0-1. Yolun ekrandaki bölümünde hep duyulur.
        public static float Near(Vector3 at)
        {
            var cam = IsoCamera.I;
            if (!cam) return 0;
            var d = at - cam.target; d.y = 0;
            return Mathf.Clamp01(1.3f - d.magnitude / (cam.size * 2.6f)) * Mathf.Lerp(1, .5f, Mathf.InverseLerp(4, 16, cam.size));
        }

        void Update()
        {
            float want = PauseMenu.On || Sim.Dt == 0 ? 0 : Near(transform.position - origin) * share * (boat ? Mathf.Clamp01(Speed) : Rain.Snowing ? .55f : 1); // kar sokağın sesini yutar
            loud = Mathf.MoveTowards(loud, want, Time.unscaledDeltaTime * 1.6f);
            src.volume = Volume(loud, Sfx.Level(SoundPart.Crowd), Sfx.Muted);
            src.pitch = Mathf.Lerp(src.pitch, (.8f + Mathf.Clamp(Speed, 0, 6) * .09f) * Deep, 1 - Mathf.Exp(-3 * Time.unscaledDeltaTime));
        }

        /// Motorun ses yüksekliği: en yakında bile Most'u geçmez, Crowd 0'da ve sessizde susar.
        public static float Volume(float loud, float crowdLevel, bool muted) => muted ? 0f : Mathf.Clamp01(loud) * Most * Mathf.Clamp01(crowdLevel);
    }
}
