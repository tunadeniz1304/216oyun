using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino
{
    /// Ayarlardan ayrı kısılan ses bölümleri (#670). Rest: düğmeler gibi yalnız genel sese bağlı olanlar.
    public enum SoundPart { Rest, Tables, Crowd, Warnings }

    /// Kısa sesler. Çoğu kodla üretilir: eskiler burada, House Edge'in yenileri SoundKit içinde. Resources/Audio içinde aynı adla kayıt varsa onun yerine o çalar (#695).
    public class Sfx : MonoBehaviour
    {
        static Sfx I; AudioSource src; readonly Dictionary<string, AudioClip> clips = new(); public static bool Muted;
        readonly List<(string sound, float at)> delayed = new();
        void Awake()
        {
            I = this; src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 0; src.volume = .5f;
            foreach (var (name, make) in SoundKit.All) { var d = make(); var c = clips[name] = AudioClip.Create(name, d.Length, 1, Synth.Hz, false); c.SetData(d, 0); }
            for (int i = 0; i < places.Length; i++) { places[i] = gameObject.AddComponent<AudioSource>(); places[i].spatialBlend = 0; }
            for (int i = 0; i < hands.Length; i++) { hands[i] = gameObject.AddComponent<AudioSource>(); hands[i].spatialBlend = 0; }
            foreach (var g in Recorded()) { takes[g.Key] = g.ToArray(); foreach (var c in g) c.LoadAudioData(); } // ilk çalışta diskten beklenmesin
            clips["place"] = Make(.16f, (t, r) => Mathf.Sin(2 * Mathf.PI * (170 - 500 * t) * t) * Mathf.Exp(-t * 26) + r * .25f * Mathf.Exp(-t * 90));
            clips["turn"] = Make(.06f, (t, r) => (Mathf.Sin(2 * Mathf.PI * 640 * t) * .4f + r * .2f) * Mathf.Exp(-t * 80)); clips["lift"] = Make(.12f, (t, _) => Mathf.Sin(2 * Mathf.PI * (260 + 1500 * t) * t) * .4f * Mathf.Exp(-t * 24)); clips["remove"] = Make(.2f, (t, r) => Mathf.Sin(2 * Mathf.PI * (330 - 800 * t) * t) * .5f * Mathf.Exp(-t * 16) + r * .12f * Mathf.Exp(-t * 30));
            float Bell(float t, float f) => Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 7) * .3f + Mathf.Sin(2 * Mathf.PI * f * 2.76f * t) * Mathf.Exp(-t * 14) * .12f;
            clips["bell"] = Make(1.1f, (t, _) => Bell(t, 784) + (t > .16f ? Bell(t - .16f, 1047) : 0)); clips["door"] = Make(.5f, (t, _) => Bell(t, 1318) * .5f); clips["win"] = Make(.8f, (t, _) => { float s = 0; for (int i = 0; i < 4; i++) if (t > i * .085f) s += Bell(t - i * .085f, new[] { 659f, 784f, 988f, 1318f }[i]) * .6f; return s; });
            clips["chip"] = Make(.09f, (t, r) => (Mathf.Sin(2 * Mathf.PI * 2350 * t) * .1f + r * .07f) * Mathf.Exp(-t * 70) + (t > .035f ? Mathf.Sin(2 * Mathf.PI * 2700 * t) * .09f * Mathf.Exp(-(t - .035f) * 80) : 0)); clips["talk"] = Make(.07f, (t, _) => Mathf.Sin(2 * Mathf.PI * 420 * t) * .16f * Mathf.Exp(-t * 45)); clips["paper"] = Make(.32f, (t, r) => r * .16f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .32f)) * (.6f + .4f * Mathf.Sin(t * 90)));
            clips["switch"] = Make(.09f, (t, r) => (r * .35f * Mathf.Exp(-t * 160) + Mathf.Sin(2 * Mathf.PI * 210 * t) * .35f * Mathf.Exp(-t * 60)) + (t > .03f ? r * .2f * Mathf.Exp(-(t - .03f) * 220) : 0)); clips["whistle"] = Make(.62f, (t, r) => { float g = t < .2f ? 1 : t < .27f ? 0 : 1, f = 1950 + 60 * Mathf.Sin(t * 170) + (t > .27f ? 380 : 0); return Mathf.Sin(2 * Mathf.PI * f * t) * .16f * g * Mathf.Clamp01(t * 40) * Mathf.Clamp01((.62f - t) * 9) + r * .015f * g; }); clips["engine"] = Make(1.1f, (t, r) => (Mathf.Sin(2 * Mathf.PI * 62 * t) * .2f + Mathf.Sin(2 * Mathf.PI * 93 * t) * .1f + r * .035f) * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.1f)));
            { float ph = 0; clips["siren"] = Make(1.7f, (t, _) => { ph += (760 + 260 * Mathf.Sin(t * 7.4f)) / 44100f; return Mathf.Sin(2 * Mathf.PI * ph) * .13f * Mathf.Clamp01(t * 12) * Mathf.Clamp01((1.7f - t) * 3); }); }
            clips["ring"] = Make(1.15f, (t, _) => { float u = t < .5f ? t : t - .62f; return u is > 0 and < .5f ? (Mathf.Sin(2 * Mathf.PI * 1180 * t) + .7f * Mathf.Sin(2 * Mathf.PI * 1480 * t)) * .11f * (.55f + .45f * Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 21 * t))) * Mathf.Clamp01(u * 60) * Mathf.Clamp01((.5f - u) * 14) : 0; }); // çevirmeli telefon: iki kısa zil
            clips["no"] = Make(.18f, (t, _) => Mathf.Sign(Mathf.Sin(2 * Mathf.PI * 130 * t)) * .16f * Mathf.Exp(-t * 14)); clips["click"] = Make(.035f, (t, _) => Mathf.Sin(2 * Mathf.PI * 900 * t) * .3f * Mathf.Exp(-t * 120));
        }
        // ---------- kayıtlı sesler ----------
        readonly Dictionary<string, AudioClip[]> takes = new();
        /// Resources/Audio içindeki kayıtlar, sesin adına göre: "flip_1" ve "flip_2" aynı sesin iki çekimidir, arka arkaya aynısı çalmasın diye. Kaynakları CREDITS.md içinde.
        public static IEnumerable<IGrouping<string, AudioClip>> Recorded() => Resources.LoadAll<AudioClip>("Audio").OrderBy(c => c.name).GroupBy(c => c.name.Split('_')[0]);
        AudioClip Clip(string k) => takes.TryGetValue(k, out var t) ? t[Random.Range(0, t.Length)] : clips.GetValueOrDefault(k);

        // ---------- ses bölümleri ----------
        static readonly Dictionary<string, SoundPart> parts = new(); static readonly float[] levels = { 1, 1, 1, 1 };
        static Sfx()
        {
            void Are(SoundPart p, string names) { foreach (var n in names.Split(' ')) parts[n] = p; }
            Are(SoundPart.Tables, "card deal flip show gather dice rattle wheel hop clack chips slot beep mine rocket peg jackpot chip cash win pay count cheerup");
            Are(SoundPart.Crowd, "glass entry door hiccup queue litter sit stand leave cabin flush tap piano mic murmur sweep wrench shaker pour tea tray papers phone notes tussle hinge sigh clap walk step vinyl cheer engine talk vip");
            Are(SoundPart.Warnings, "no siren whistle alarm radio halt ring broken wobble water shady fight knock pound shutter ask drawer psst scuffle toolbox coins pen patrol page hotelbell tear");
        }
        /// Yeni ses yukarıdaki listelerden birine yazılır; yazılmazsa yalnız genel sese bağlı kalır.
        public static SoundPart PartOf(string k) => parts.GetValueOrDefault(k);
        /// 0-1. Uğultu ve motor gibi süren sesler de bununla çarpar.
        public static float Level(SoundPart p) => levels[(int)p];
        public static void SetLevel(SoundPart p, float level) => levels[(int)p] = Mathf.Clamp01(level);

        static AudioClip Make(float len, System.Func<float, float, float> f) { const int hz = 44100; int n = (int)(len * hz); var d = new float[n]; var rnd = new System.Random(4); for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)hz, (float)rnd.NextDouble() * 2 - 1), -1, 1); var c = AudioClip.Create("sfx", n, 1, hz, false); c.SetData(d, 0); return c; }
        /// Çalan her sesin adı. Galeri ve testler dinler.
        public static event System.Action<string> Heard;
        public static bool Knows(string k) => I && I.clips.ContainsKey(k);
        public static void Play(string k) { if (!I || I.Clip(k) is not { } c) return; Heard?.Invoke(k); if (!Muted) I.src.PlayOneShot(c, Level(PartOf(k))); }
        /// Gecikmeli tek seferlik ses: oyun duraklatılmış olsa da gerçek zamanda çalar.
        public static void After(string k, float seconds)
        {
            if (!I || I.Clip(k) == null) return;
            if (seconds <= 0) { Play(k); return; }
            I.delayed.Add((k, Time.unscaledTime + seconds));
        }
        void Update()
        {
            if (delayed.Count == 0) return;
            float now = Time.unscaledTime;
            for (int i = delayed.Count - 1; i >= 0; i--)
            {
                if (delayed[i].at > now) continue;
                string k = delayed[i].sound;
                delayed.RemoveAt(i);
                Play(k);
            }
        }

        // ---------- salonun bir yerinden gelen ses ----------
        readonly AudioSource[] places = new AudioSource[8]; readonly Dictionary<string, float> next = new(); int turn; float free, ducked;
        /// Önemli bir ses çalarken salonun küçük sesleri kısılır.
        public static void Duck(float seconds) { if (I) I.ducked = Time.unscaledTime + seconds; }
        /// Ekranın ortasına ve kameraya yakın olan yüksek, uzaktaki kısık duyulur. Aynı ses üst üste binmez; kalabalıkta da saniyede en çok altı ses başlar. Üç saniyedir duyulmayan ses sıra beklemez.
        public static void At(string k, Vector3 at, float loud = 1, float pitch = 1)
        {
            if (!I) return; float now = Time.unscaledTime, ready = I.next.GetValueOrDefault(k); if (ready > now || I.free > now && ready + 3 > now) return; Begin(k, at, loud, pitch * Random.Range(.94f, 1.06f), I.Voice() ?? I.places[I.turn = (I.turn + 1) % I.places.Length]);
        }
        /// Küçük ses (oturma, süpürge, tepsi): sıra hep oyunun seslerindedir, çalan hiçbir sesi kesmez. Duyulmadıysa false. exact: perdesi oynamaz.
        public static bool Soft(string k, Vector3 at, float loud, float pitch = 1, bool exact = false)
        {
            if (!I) return false; float now = Time.unscaledTime; if (I.free > now || I.next.GetValueOrDefault(k) > now || I.Voice() is not { } voice) return false; return Begin(k, at, loud, exact ? pitch : pitch * Random.Range(.94f, 1.06f), voice);
        }
        readonly AudioSource[] hands = new AudioSource[NowChannels]; readonly Dictionary<string, float> struck = new();
        readonly float[] handEnd = new float[NowChannels]; float nowFree;
        /// Aynı anda en çok bu kadar anlık ses çalar.
        public const int NowChannels = 3;
        /// Farklı anlık sesler arasında en az bu kadar genel nefes var.
        public const float NowBreath = .06f;
        /// Testler saati kendisi ilerletir.
        internal static System.Func<float> Clock = () => Time.unscaledTime;
        internal static void ResetNow()
        {
            if (!I) return;
            I.nowFree = 0; I.struck.Clear(); System.Array.Clear(I.handEnd, 0, I.handEnd.Length);
        }
        /// Aynı anlık ses en az bu kadar arayla çalar: hızlı dağıtılan kartlar tek hışırtıya dönmesin.
        const float Strike = .05f;
        /// Görünen hareketle aynı anda çalan ses (#695): kart, zar, shaker. Sıra beklemez, sıra da bekletmez; kendi hoparlörleri vardır. Duyulmadıysa false.
        public static bool Now(string k, Vector3 at, float loud, float pitch = 1)
        {
            if (!I || I.Clip(k) is not { } c) return false;
            float now = Clock();
            loud *= Near(at) * (I.ducked > now ? .3f : 1);
            if (loud < .02f || now < I.nowFree || now - I.struck.GetValueOrDefault(k, float.NegativeInfinity) < Strike) return false;
            int slot = -1;
            for (int i = 0; i < I.hands.Length; i++)
                if (!I.hands[i].isPlaying && now >= I.handEnd[i]) { slot = i; break; }
            if (slot < 0) return false;
            float actualPitch = pitch * Random.Range(.95f, 1.05f);
            I.struck[k] = now;
            I.nowFree = now + NowBreath;
            I.handEnd[slot] = now + c.length / Mathf.Max(.25f, actualPitch);
            Heard?.Invoke(k);
            if (Muted) return true;
            var s = I.hands[slot]; s.pitch = actualPitch; s.clip = c; s.volume = loud * Level(PartOf(k)); s.Play(); return true;
        }
        /// Boşta duran hoparlör; hepsi çalıyorsa null.
        AudioSource Voice() { foreach (var s in places) if (!s.isPlaying) return s; return null; }
        static bool Begin(string k, Vector3 at, float loud, float pitch, AudioSource s)
        {
            if (I.Clip(k) is not { } c) return false; float now = Time.unscaledTime; loud *= Near(at) * (I.ducked > now ? .3f : 1); if (loud < .03f) return false;
            I.next[k] = now + c.length * .5f + .3f; I.free = now + .17f; Heard?.Invoke(k); if (Muted) return true; s.pitch = pitch; s.clip = c; s.volume = loud * Level(PartOf(k)); s.Play(); return true;
        }
        /// 0-1. Kamera uzaklaştıkça bütün salon kısılır.
        public static float Near(Vector3 at)
        {
            var cam = IsoCamera.I; if (!cam) return 0; var d = at - cam.target; d.y = 0; return Mathf.Clamp01(1.25f - d.magnitude / (cam.size * 1.9f)) * Mathf.Lerp(1, .4f, Mathf.InverseLerp(4, 16, cam.size));
        }
    }
}
