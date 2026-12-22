using UnityEngine;

namespace Casino
{
    /// Gündüz, gece ve ışıkların söndüğü an arasında yumuşak geçiş.
    public class Mood : MonoBehaviour
    {
        public static Mood I; public bool day, dark, dim; float k, n = 1, a; Light key; Camera cam; bool lampsOn = true; Color glow, screen;
        static readonly Color NightBg = new(.165f, .255f, .333f), DayBg = new(.36f, .55f, .62f), AlleyBg = new(.115f, .16f, .235f), DarkBg = new(.035f, .05f, .09f), NightKey = new(1, .941f, .847f), DayKey = new(1, .97f, .9f), MoonKey = new(.5f, .66f, 1);
        void Awake() { I = this; key = RenderSettings.sun; if (!key) { var g = GameObject.Find("Key Light"); if (g) key = g.GetComponent<Light>(); } glow = Mats.Of(Sub.Glow).GetColor("_BaseColor"); screen = Mats.Of(Sub.Screen).GetColor("_BaseColor"); }
        void Update()
        {
            if (!cam) cam = IsoCamera.I ? IsoCamera.I.cam : null; if (!cam || !key) return; float dt = Time.unscaledDeltaTime; k = Mathf.MoveTowards(k, day ? 1 : 0, dt * .9f); n = Mathf.MoveTowards(n, dark ? 0 : 1, dt * 7); a = Mathf.MoveTowards(a, dim && !day ? 1 : 0, dt * .9f); float e = Mathf.SmoothStep(0, 1, k), q = Mathf.SmoothStep(0, 1, a);
            // arka oda geceleri loştur, lambaların altı aydınlıktır; ışık kapanınca yalnız ay ışığı kalır
            var bg = Color.Lerp(Color.Lerp(NightBg, AlleyBg, q), DayBg, e); var kc = Color.Lerp(NightKey, DayKey, e); float ki = Mathf.Lerp(Mathf.Lerp(1.25f, .78f, q), 1.5f, e); var sky = Color.Lerp(Color.Lerp(new Color(.62f, .64f, .72f), new Color(.47f, .5f, .62f), q), new Color(.78f, .82f, .86f), e);
            cam.backgroundColor = Color.Lerp(DarkBg, bg, n); key.color = Color.Lerp(MoonKey, kc, n); key.intensity = Mathf.Lerp(.2f, ki, n); RenderSettings.ambientSkyColor = Color.Lerp(new Color(.13f, .17f, .3f), sky, n); RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.09f, .11f, .2f), new Color(.5f, .46f, .48f), n); RenderSettings.ambientGroundColor = Color.Lerp(new Color(.05f, .05f, .1f), new Color(.3f, .25f, .25f), n);
            if (n < 1 || !lampsOn) { Mats.Of(Sub.Glow).SetColor("_BaseColor", Color.Lerp(glow * .3f, glow, n)); Mats.Of(Sub.Screen).SetColor("_BaseColor", Color.Lerp(screen * .1f, screen, n)); }
            bool on = n > .5f; if (on != lampsOn || !on) { lampsOn = on; foreach (var p in World.I.items.Values) p.Lamps(on); }
        }
    }
}
