using UnityEngine;

namespace Casino
{
    /// Gündüz, gece ve ışıkların söndüğü an arasında yumuşak geçiş.
    public class Mood : MonoBehaviour
    {
        public static Mood I; public bool day, dark, dim, club, casino, blackout; /* kapanışta salon ne kadar karardı, şafak ne kadar söktü (0-1, #831) */ public float hush, dawn; /* gündüz göğü ne kadar kapalı (0-1), bulut kar bulutu mu (#918) */ public float cloud; public bool cloudSnow; float h, d; float k, n = 1, a, b, c; Light key; Camera cam; bool lampsOn = true; Color glow, screen; Vector3 hue = Vector3.one, lamp = Vector3.one; static Vector3 Rgb(Color x) => new(x.r, x.g, x.b); static Color By(Color x, Vector3 t) => new(x.r * t.x, x.g * t.y, x.b * t.z, x.a);
        static readonly Color DawnBg = new(.97f, .56f, .46f), DawnKey = new(1, .76f, .58f), NightBg = new(.165f, .255f, .333f), DayBg = new(.36f, .55f, .62f), AlleyBg = new(.115f, .16f, .235f), DarkBg = new(.035f, .05f, .09f), NightKey = new(1, .941f, .847f), DayKey = new(1, .97f, .9f), MoonKey = new(.5f, .66f, 1), ClubBg = new(.12f, .075f, .2f), ClubKey = new(.86f, .76f, 1), CasinoBg = new(.13f, .04f, .065f), CasinoKey = new(1, .87f, .66f), RainBg = new(.33f, .41f, .47f), SnowBg = new(.55f, .63f, .69f), CloudKey = new(.88f, .94f, 1);
        /// Gece kulübünün neonu ya da kumarhanenin aplikleri ne kadar yanıyor, 0-1. Gündüz, şafak sökünce ve ışıklar kapalıyken 0.
        public float Neon => Mathf.Max(b, c) * n * (1 - h) * (1 - d);
        /// Lambaların seçilen renge ne kadar yaklaştığı: neon tabelanın kendi rengi okunmalı.
        const float LampShare = .3f;
        float lampsLeft = 1;
        void Awake() { I = this; key = RenderSettings.sun; if (!key) { var g = GameObject.Find("Key Light"); if (g) key = g.GetComponent<Light>(); } glow = Mats.Of(Sub.Glow).GetColor("_BaseColor"); screen = Mats.Of(Sub.Screen).GetColor("_BaseColor"); }
        void Update()
        {
            if (!cam) cam = IsoCamera.I ? IsoCamera.I.cam : null; if (!cam || !key) return; float dt = Time.unscaledDeltaTime; k = Mathf.MoveTowards(k, day ? 1 : 0, dt * .9f); n = Mathf.MoveTowards(n, dark ? 0 : 1, dt * 7); a = Mathf.MoveTowards(a, dim && !day ? 1 : 0, dt * .9f); b = Mathf.MoveTowards(b, club && !day ? 1 : 0, dt * .9f); c = Mathf.MoveTowards(c, casino && !day ? 1 : 0, dt * .9f); float w = Mathf.SmoothStep(0, 1, c), e = Mathf.SmoothStep(0, 1, k), q = Mathf.SmoothStep(0, 1, a), u = Mathf.SmoothStep(0, 1, b);
            // arka oda geceleri loştur, lambaların altı aydınlıktır; ışık kapanınca yalnız ay ışığı kalır
            var bg = Color.Lerp(Color.Lerp(NightBg, AlleyBg, q), DayBg, e); var kc = Color.Lerp(NightKey, DayKey, e); float ki = Mathf.Lerp(Mathf.Lerp(1.25f, .78f, q), 1.5f, e); var sky = Color.Lerp(Color.Lerp(new Color(.62f, .64f, .72f), new Color(.47f, .5f, .62f), q), new Color(.78f, .82f, .86f), e);
            var mid = new Color(.5f, .46f, .48f); var low = new Color(.3f, .25f, .25f);
            // yağmurlu ya da karlı gecenin gündüzü kapalıdır (#918); salon yine rahat okunur
            if (cloud > 0 && e > 0) { float g = cloud * e; bg = Color.Lerp(bg, cloudSnow ? SnowBg : RainBg, .85f * g); kc = Color.Lerp(kc, CloudKey, g); ki *= 1 - .2f * g; }
            // kulüp geceleri mora çalar: anahtar ışık kısılır, rengi neon ve gölgeler verir; yüzler ve kartlar yine seçilir
            if (u > 0) { bg = Color.Lerp(bg, ClubBg, u); kc = Color.Lerp(kc, ClubKey, u); ki = Mathf.Lerp(ki, .85f, u); sky = Color.Lerp(sky, new Color(.56f, .47f, .76f), u); mid = Color.Lerp(mid, new Color(.46f, .36f, .6f), u); low = Color.Lerp(low, new Color(.3f, .2f, .4f), u); }
            // kumarhane geceleri sıcak altın: arka plan koyu bordo, anahtar ışık kulüpten güçlü
            if (w > 0) { bg = Color.Lerp(bg, CasinoBg, w); kc = Color.Lerp(kc, CasinoKey, w); ki = Mathf.Lerp(ki, .95f, w); sky = Color.Lerp(sky, new Color(.7f, .54f, .5f), w); mid = Color.Lerp(mid, new Color(.56f, .38f, .34f), w); low = Color.Lerp(low, new Color(.38f, .2f, .18f), w); }
            // şafak: gökyüzü turuncu pembe, ışık alçak ve sıcak
            bool closing = h != hush; h = Mathf.MoveTowards(h, hush, dt * 2.5f); if (!day || Mathf.Max(b, c) == 0 || dawn > d) d = Mathf.MoveTowards(d, dawn, dt * .9f); /* sabah önce neonun payı biter, yoksa şafak çekilirken bir an yeniden yanardı (#917) */ float f = Mathf.SmoothStep(0, 1, d) * (1 - e);
            if (f > 0) { bg = Color.Lerp(bg, DawnBg, f); kc = Color.Lerp(kc, DawnKey, f); ki = Mathf.Lerp(ki, 1.05f, f); sky = Color.Lerp(sky, new Color(.8f, .6f, .58f), f); mid = Color.Lerp(mid, new Color(.6f, .42f, .4f), f); low = Color.Lerp(low, new Color(.36f, .24f, .24f), f); }
            // kapanış: salon kararır; şafakta dışarıdan ışık geldiği için daha az
            if (h > 0) { float left = 1 - Mathf.Lerp(.74f, .34f, f) * h * (1 - e); bg *= 1 - .6f * h * (1 - f) * (1 - e); ki *= left; sky *= left; mid *= left; low *= left; }
            // gece hamlesi (#919): limit yükselince salon, sessiz saatte salonla lambalar hafifçe kısılır
            float move = Tycoon.MoveFeel.Light, lamps = Tycoon.MoveFeel.Lamps; if (move < 1) { ki *= move; sky *= move; mid *= move; low *= move; }
            bool moving = lamps != lampsLeft; lampsLeft = lamps;
            // oyuncunun seçtiği salon ışığı (#683): küçük bir çarpan. Gündüz üçte biri kadar, ışıklar kapalıyken hiç.
            var pick = Tycoon.Branding.At(Tycoon.Branding.Lights, Tycoon.Branding.Current.light); float turn = dt * .5f, much = Mathf.Lerp(1, .33f, e); bool turning = lamp != Rgb(pick.lamp); hue = Vector3.MoveTowards(hue, Vector3.Scale(Rgb(pick.key), Tycoon.HouseWay.Light), turn); lamp = Vector3.MoveTowards(lamp, Rgb(pick.lamp), turn);
            if (hue != Vector3.one) { var by = Vector3.Lerp(Vector3.one, hue, much); kc = By(kc, by); sky = By(sky, by); mid = By(mid, by); }
            if (blackout && e < 1) bg = Color.Lerp(bg, DarkBg, .85f * (1 - e));
            var lit = By(glow, Vector3.Lerp(Vector3.one, lamp, LampShare));
            cam.backgroundColor = Color.Lerp(DarkBg, bg, n); key.color = Color.Lerp(MoonKey, kc, n); key.intensity = Mathf.Lerp(.2f, ki, n); RenderSettings.ambientSkyColor = Color.Lerp(new Color(.13f, .17f, .3f), sky, n); RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.09f, .11f, .2f), mid, n); RenderSettings.ambientGroundColor = Color.Lerp(new Color(.05f, .05f, .1f), low, n);
            if (n < 1 || !lampsOn || turning || closing || moving) { Mats.Of(Sub.Glow).SetColor("_BaseColor", Color.Lerp(lit * .3f, lit, n * (1 - h) * lamps)); Mats.Of(Sub.Screen).SetColor("_BaseColor", Color.Lerp(screen * .1f, screen, n * (1 - h) * lamps)); }
            bool on = n > .5f; if (on != lampsOn || !on) { lampsOn = on; foreach (var p in World.I.items.Values) p.Lamps(on); }
        }
    }
}
