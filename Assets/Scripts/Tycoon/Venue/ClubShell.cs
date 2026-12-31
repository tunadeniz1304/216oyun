using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Gece kulübünün kabuğu: koyu duvar, döşemeli lambri, mor ve pembe neon borular, neonlu kapı, mor halılı giriş.
    /// RoomView kurar (RoomData.look = ClubVenue.Look). Tadilat bekleyen hâli eski depodur: çıplak tuğla, dökülmüş badana, paslı kiriş (WornParts.ClubDamage).
    static class ClubShell
    {
        const float T = RoomView.T, H = World.WallH, Low = RoomView.LowH, Rail = .82f;
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        // ---------- duvar ----------
        /// Bir dış duvar; kapı duvarında kapının iki yanı ve üstü.
        public static void Side(MeshKit k, int wall, float e, bool hi, Pal paint, Pal wood, bool end0, bool end1, HallState fix)
        {
            float g = World.DoorWidth / 2;
            if (wall != World.DoorWall) { Run(k, wall, -e, e, hi, paint, wood, end0, end1, fix); return; }
            Run(k, wall, -e, -g, hi, paint, wood, end0, false, fix);
            Run(k, wall + 10, g, e, hi, paint, wood, false, end1, fix);
            if (!hi) return;
            const float y0 = 2.3f;
            k.Box(V(0, (y0 + H) / 2, T / 2 + .01f), V(g * 2, H - y0, T - .02f), Pal.Charcoal, .012f);
            k.Box(V(0, (y0 + H) / 2, .005f), V(g * 2, H - y0, .02f), Painted(fix) ? paint : Pal.Plaster, .002f);
            k.Box(V(0, H + .03f, T / 2), V(g * 2, .08f, T + .06f), Pal.Black, .015f);
        }
        static bool Painted(HallState fix) => fix == null || fix.paint;

        public static void Run(MeshKit k, int seed, float x0, float x1, bool hi, Pal paint, Pal wood, bool end0, bool end1, HallState fix)
        {
            float h = hi ? H : Low, l = x1 - x0, c = (x0 + x1) / 2, a = x0 - (end0 ? T : 0), b = x1 + (end1 ? T : 0);
            k.Box(V((a + b) / 2, h / 2, T / 2 + .01f), V(b - a, h, T - .02f), Pal.Charcoal, .012f);
            if (!hi)
            {
                k.Box(V(c, h / 2 - .02f, .005f), V(l, h - .05f, .02f), wood, .004f);
                k.Box(V((a + b) / 2, h + .008f, T / 2), V(b - a, .02f, T), Pal.Black, .006f);
                return;
            }
            bool whole = fix == null || fix.walls, fresh = fix is { fresh: true };
            k.Box(V((a + b) / 2, H + .03f, T / 2), V(b - a + .04f, .08f, T + .06f), whole ? Pal.Black : Pal.PlasterDark, .015f);
            k.Box(V(c, (H + Rail) / 2, .005f), V(l, H - Rail, .02f), Painted(fix) ? paint : Pal.Plaster, .002f);
            k.Box(V(c, Rail / 2, 0), V(l, Rail, .04f), Pal.Black, .004f);
            k.Box(V(c, Rail, -.02f), V(l, .05f, .07f), Pal.SteelDark, .014f);
            k.Box(V(c, .06f, -.02f), V(l, .12f, .05f), Pal.Black, .012f);

            // döşemeli lambri: yumuşak kenarlı kareler; onarılmamış depoda döşeme yok, çıplak tuğla var
            if (!whole && !fresh) Shapes.WallBrickBand(k, new System.Random(seed * 13 + 2), x0, x1, .12f, Rail - .02f, -.0212f);
            else
            {
                int n = Max(1, RoundToInt(l / .66f));
                for (int i = 0; i < n; i++) k.Box(V(x0 + (i + .5f) * l / n, .46f, -.03f), V(l / n - .05f, .6f, .06f), wood, .028f);
            }

            // siyah dikmeler duvarı bölmelere ayırır; depoda yerlerinde paslı kirişler durur
            int ribs = Max(1, RoundToInt(l / 2.5f));
            if (whole || fresh) for (int i = 0; i <= ribs; i++) k.Box(V(Clamp(x0 + i * l / ribs, x0 + .05f, x1 - .05f), (H + Rail) / 2, -.012f), V(.1f, H - Rail, .03f), Pal.Black, .006f);
            if (fix != null && !(fix.walls && fix.paint)) WornParts.ClubDamage(k, seed, x0, x1, Rail, paint, fix);
        }

        // ---------- neon ----------
        /// Duvarın neon boruları, kendi malzemesiyle: gece yanar, gündüz sönüktür (ClubGlow).
        public static void Neon(Transform wall, int index, float e, bool hi)
        {
            var k = new MeshKit { S = Sub.Glow };
            float g = World.DoorWidth / 2;
            void Line(float x0, float x1)
            {
                if (!hi) { k.Rod(V(x0, Low + .035f, T / 2), V(x1, Low + .035f, T / 2), .02f, Pal.GlowPurple, 6); return; }
                k.Rod(V(x0 + .06f, H - .1f, -.055f), V(x1 - .06f, H - .1f, -.055f), .026f, Pal.GlowPurple, 8);
                k.Rod(V(x0 + .06f, Rail + .055f, -.045f), V(x1 - .06f, Rail + .055f, -.045f), .014f, Pal.GlowPink, 6);
            }
            if (index == World.DoorWall) { Line(-e, -g - .15f); Line(g + .15f, e); } else Line(-e, e);
            Lit(Mats.Spawn("Neon", k, wall, default, false));
        }

        internal static void Lit(GameObject g) => g.GetComponent<MeshRenderer>().sharedMaterial = ClubGlow.Tube;

        /// Mor ışıklar, yalnız gece: arka iki duvarın dibinde ve kapının üstünde.
        public static void Lights(Transform root, LayoutData l)
        {
            float w = l.room.w / 2, d = l.room.d / 2;
            var glow = root.gameObject.AddComponent<ClubGlow>();
            void At(float x, float y, float z, Pal colour, float range, float power)
            {
                var g = new GameObject("NeonLight");
                g.transform.SetParent(root, false);
                g.transform.localPosition = V(x, y, z);
                var light = g.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Palette.Get(colour);
                light.range = range;
                light.intensity = 0;
                light.shadows = LightShadows.None;
                glow.lights.Add((light, power));
            }
            int along = Max(2, RoundToInt(w * 2 / 5)), side = Max(1, RoundToInt(d * 2 / 6));
            for (int i = 0; i < along; i++) At(-w + (i + .5f) * w * 2 / along, 2.1f, d - .9f, i % 2 == 0 ? Pal.GlowPurple : Pal.GlowPink, 5.5f, 5);
            for (int i = 0; i < side; i++) At(w - .9f, 2.1f, -d + (i + .5f) * d * 2 / side, i % 2 == 0 ? Pal.GlowPink : Pal.GlowPurple, 5.5f, 5);
            At(-w - .5f, 2, 0, Pal.GlowPurple, 4.5f, 5);
            foreach (var z in l.rooms)
            {
                if (z.Is(RoomKind.SlotHall)) At(z.x, 1.9f, z.z, Pal.GlowPink, 5, 4);
                if (z.Is(RoomKind.Vip)) At(z.x, 2, z.z - .6f, Pal.GlowWarm, 5.5f, 5);
                if (z.Is(RoomKind.Vault)) At(z.x - .2f, 1.9f, z.z, Pal.GlowWhite, 3.8f, 2.6f);
                if (z.Is(RoomKind.SecretEntrance)) At(z.x, 1.5f, z.z - .9f, Pal.GlowWarm, 3.2f, 3);
                if (z.Is(RoomKind.Office)) { At(z.x - .2f, 1.6f, z.z - .8f, Pal.GlowWarm, 3.4f, 3); glow.office = glow.lights.Count; }
                if (z.Is(RoomKind.Security)) At(z.x, 1.6f, z.z - .4f, Pal.GlowBlue, 3.4f, 2.6f);
                if (z.Is(RoomKind.LoadingDoor)) At(z.x, 1.9f, z.z, Pal.GlowWarm, 3.6f, 2.4f);
                if (z.Is(RoomKind.Terrace)) At(z.x, 1.8f, z.z - .9f, Pal.GlowWarm, 3.8f, 2.6f);
                if (z.Is(RoomKind.CountRoom)) At(z.x, 1.8f, z.z - .4f, Pal.GlowWhite, 3.6f, 2.4f);
            }
        }

        // ---------- giriş ----------
        /// Çelik kanatlı kapı.
        public static void Door(MeshKit k, HallState fix, bool leaves = true)
        {
            float w = World.DoorWidth, h = 2.2f, z = T / 2;
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * (w / 2 + .05f), h / 2, z), V(.16f, h, T + .08f), Pal.Black, .02f);
            k.Box(V(0, h + .07f, z), V(w + .26f, .16f, T + .1f), Pal.Black, .02f);
            if (leaves) foreach (int e in new[] { -1, 1 }) { k.Push(V(e * (w / 2 - .03f), 0, 0), Quaternion.Euler(0, e * 82, 0)); Leaf(k, e, fix); k.Pop(); }
        }
        /// Demir kanat. Menteşesi başlangıçta, e yanından ortaya uzanır.
        public static void Leaf(MeshKit k, int e, HallState fix)
        {
            Pal leaf = Painted(fix) ? Pal.SteelDark : Pal.Iron;
            const float h = 2.2f; float s = -e * .42f;
            k.Box(V(s, h / 2, 0), V(.82f, h - .04f, .05f), leaf, .012f);
            foreach (float q in new[] { -.032f, .032f })
            {
                k.Box(V(s, .5f, q), V(.62f, .62f, .012f), Pal.Charcoal, .006f);
                k.Box(V(s, 1.55f, q), V(.62f, .8f, .012f), Pal.Charcoal, .006f);
            }
            foreach (float q in new[] { -.06f, .06f }) k.Rod(V(s - e * .3f, .85f, q), V(s - e * .3f, 1.35f, q), .018f, Pal.Steel, 6);
        }

        /// Kapının neonu: dışarıda ve içeride kapıyı çeviren boru. front: ön yüzü yenilenmiş kapı.
        public static void DoorNeon(Transform door, bool front = false)
        {
            var k = new MeshKit { S = Sub.Glow };
            float x = World.DoorWidth / 2 + .05f, y = 2.29f;
            if (front) Shapes.ClubFrontNeon(k, T);
            k.Tube(new[] { V(-x, .06f, T + .07f), V(-x, y, T + .07f), V(x, y, T + .07f), V(x, .06f, T + .07f) }, .026f, Pal.GlowPurple, 8);
            k.Tube(new[] { V(-x, .06f, -.05f), V(-x, y, -.05f), V(x, y, -.05f), V(x, .06f, -.05f) }, .02f, Pal.GlowPink, 6);
            Lit(Mats.Spawn("DoorNeon", k, door, default, false));
        }

        /// Kapının önü: mor halı ve iki yanında kordon. x: dış duvarın dış yüzü.
        public static void Step(MeshKit k, float x) => Step(k, x, Pal.Steel, Pal.WallViolet, Pal.Purple);
        /// post: halının kenarı ve direkler. Kumarhane aynı girişi altın ve kırmızı kurar.
        internal static void Step(MeshKit k, float x, Pal post, Pal carpet, Pal cord, bool rug = true, bool ropes = true)
        {
            if (rug)
            {
                k.Box(V(x - .72f, .006f, 0), V(1.24f, .02f, 2.2f), post, .004f);
                k.Box(V(x - .72f, .012f, 0), V(1.14f, .02f, 2.1f), carpet, .004f);
            }
            if (!ropes) return;
            foreach (int e in new[] { -1, 1 })
            {
                foreach (float at in new[] { .3f, 1.3f })
                {
                    k.Push(V(x - at, 0, e * 1.17f));
                    k.Lathe(new[] { new Vector2(0, 0), new(.12f, 0), new(.12f, .025f), new(.03f, .06f), new(.024f, .1f), new(.024f, .78f), new(0, .8f) }, 14, post);
                    k.Ellipsoid(V(0, .82f, 0), V(.045f, .045f, .045f), post, 10, 8);
                    k.Pop();
                }
                var rope = new Vector3[7];
                for (int i = 0; i < rope.Length; i++) { float t = i / (rope.Length - 1f); rope[i] = V(x - .3f - t, .72f - .72f * t * (1 - t), e * 1.17f); }
                k.Tube(rope, .024f, cord, 8);
            }
        }
    }

    /// Kulübün neonu: gündüz ve ışıklar kapalıyken sönük, gece yanar. Açılış gecesi titreyerek yanar.
    public class ClubGlow : MonoBehaviour
    {
        internal readonly List<(Light light, float power)> lights = new();
        /// Müdür odasının ışığının sırası (1'den), yoksa 0. Gergin gecede güçlenir (#924).
        internal int office;
        const float OfficeAlert = 6;
        float bright;
        static Material tube;
        static float flicker, subtleFlicker;
        const float FlickerTime = 1.7f, SubtleTime = 2.4f;

        /// Boruların malzemesi: eşyaların ışıyan parçalarından ayrı, birlikte sönmesinler.
        internal static Material Tube => tube ? tube : tube = Instantiate(Resources.Load<Material>("Mats/Glow"));
        static readonly Color Bright = new(1.6f, 1.6f, 1.6f), Off = new(.36f, .36f, .4f);
        float shown = -1;

        public static void Flicker() => flicker = FlickerTime;
        /// Polis veya hileci yaklaşırken kapı neonu hafifçe titrer (#1293): açılış kadar sert değil, doğal ve düşük dozlu.
        public static void SubtleFlicker(float seconds = SubtleTime) => subtleFlicker = Max(subtleFlicker, seconds);

        /// Kalan süreye göre hafif titreşim çarpanı (0.52-1.0). Testler doğrudan okuyabilir.
        public static float SubtleFlickerFactor(float remaining)
        {
            if (remaining <= 0) return 1f;
            float wave = Repeat(remaining * 6.7f, 1f) + Repeat(remaining * 2.9f, 1f);
            return wave < .42f ? .52f : wave < .78f ? .78f : 1f;
        }

        void Update()
        {
            float on = Mood.I ? Mood.I.Neon : 0;
            if (flicker > 0)
            {
                flicker -= Time.unscaledDeltaTime;
                on *= Repeat(flicker * 7.3f, 1) + Repeat(flicker * 3.1f, 1) > .55f + flicker / FlickerTime * .6f ? 1 : .12f;
            }
            else if (subtleFlicker > 0)
            {
                subtleFlicker = Max(0, subtleFlicker - Time.unscaledDeltaTime);
                on *= SubtleFlickerFactor(subtleFlicker);
            }
            float want = office > 0 && Game.I is { } g && StaffAlert.Tense(g) ? 1 : 0;
            if (bright != want) { bright = MoveTowards(bright, want, Time.unscaledDeltaTime * .8f); lights[office - 1].light.intensity = OfficePower * on; }
            if (Approximately(on, shown)) return;
            shown = on;
            Tube.SetColor("_BaseColor", Color.Lerp(Off, Bright, on));
            foreach (var (light, power) in lights)
            {
                light.intensity = power * on;
                light.enabled = on > .01f;
            }
            if (office > 0) lights[office - 1].light.intensity = OfficePower * on;
        }
        float OfficePower => lights[office - 1].power * Lerp(1, OfficeAlert, bright);
    }
}
