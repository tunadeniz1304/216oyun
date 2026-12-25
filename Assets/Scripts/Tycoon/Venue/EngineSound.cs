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

        /// Bir saniyelik döngü. Bütün titreşimler saniyede tam sayıdır, baş ile son birleşince tıklamaz.
        public static float[] Wave()
        {
            var d = new float[Synth.Hz];
            var dice = new System.Random(7);
            var hiss = new (int hz, float at)[14];
            for (int i = 0; i < hiss.Length; i++) hiss[i] = (dice.Next(130, 520), (float)dice.NextDouble() * 6.28f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Synth.Hz * 2 * Mathf.PI, beat = .8f + .2f * Mathf.Sin(t * 31), s = Mathf.Sin(t * 62) * .3f + Mathf.Sin(t * 93) * .16f + Mathf.Sin(t * 124) * .08f;
                foreach (var (hz, at) in hiss) s += Mathf.Sin(t * hz + at) * .012f;
                d[i] = s * beat;
            }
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
