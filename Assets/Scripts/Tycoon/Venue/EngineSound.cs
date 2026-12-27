using UnityEngine;

namespace Casino.Tycoon
{
    /// Yoldan geçen aracın motoru (#560, yalnız House Edge): araç yolda olduğu sürece çalar, kameradan uzaklaştıkça kısılır, araçla birlikte biter.
    public class EngineSound : MonoBehaviour
    {
        /// En yakındaki aracın yüksekliği. Öneri.
        const float Most = .5f;
        static AudioClip clip;

        AudioSource src;
        float loud, share;

        /// O anki hız, metre/saniye. 0: rölanti.
        public float Speed;
        /// Şu anki yükseklik, 0-1. Ses kapalıyken de hesaplanır.
        public float Loud => loud;

        /// share: devriye 1, arka plandaki araçlar daha az.
        public static EngineSound On(Transform car, float share)
        {
            var e = car.gameObject.AddComponent<EngineSound>();
            e.share = share;
            if (!clip) { var d = Wave(); clip = AudioClip.Create("engine loop", d.Length, 1, Synth.Hz, false); clip.SetData(d, 0); }
            e.src = car.gameObject.AddComponent<AudioSource>();
            (e.src.clip, e.src.loop, e.src.spatialBlend, e.src.volume) = (clip, true, 0, 0);
            e.src.Play();
            return e;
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
            float want = PauseMenu.On || Sim.Dt == 0 ? 0 : Near(transform.position) * share;
            loud = Mathf.MoveTowards(loud, want, Time.unscaledDeltaTime * 1.6f);
            src.volume = Sfx.Muted ? 0 : loud * Most * Sfx.Level(SoundPart.Crowd);
            src.pitch = Mathf.Lerp(src.pitch, .8f + Mathf.Clamp(Speed, 0, 6) * .09f, 1 - Mathf.Exp(-3 * Time.unscaledDeltaTime));
        }
    }
}
