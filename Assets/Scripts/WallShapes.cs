using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Duvar süslerinin modelleri. Merkez duvar yüzeyindedir, süs -z yönüne (odaya) çıkar.
    public static partial class Shapes
    {
        static void Frame(MeshKit k, float w, float h, float t, float depth, Pal c)
        {
            for (int e = -1; e <= 1; e += 2) { k.Box(V(0, e * (h - t) / 2, -depth / 2), V(w, t, depth), c, .012f); k.Box(V(e * (w - t) / 2, 0, -depth / 2), V(t, h - t * 1.2f, depth * .96f), c, .012f); }
        }

        public static void Sconce(Shape s)
        {
            var k = s.k; k.Box(V(0, 0, -.015f), V(.12f, .3f, .03f), s.B, .012f); k.Rod(V(0, -.08f, -.02f), V(0, -.08f, -.12f), .014f, s.B, 6);
            for (int e = -1; e <= 1; e += 2) k.Box(V(0, e * .125f, -.12f), V(.2f, .025f, .17f), s.B, .01f);
            k.S = Sub.Glow; k.Box(V(0, 0, -.12f), V(.17f, .23f, .14f), s.A, .03f); k.S = Sub.Palette;
            s.Light(V(0, .02f, -.42f), s.A, 3f, 1.7f); s.Foot(.22f, .34f);
        }

        public static void Painting(Shape s)
        {
            var k = s.k; float w = s.L, h = s.W; Frame(k, w, h, .07f, .06f, s.B); k.Box(V(0, 0, -.015f), V(w - .08f, h - .08f, .03f), Pal.Cream, .004f);
            float iw = w - .12f, ih = h - .12f, r = iw / ih; var crop = r >= 1 ? new Rect(0, .5f - .5f / r, 1, 1 / r) : new Rect(.5f - r / 2, 0, r, 1);
            k.Print("art" + s.d.variant, V(0, 0, -.034f), V(iw, 0, 0), V(0, ih, 0), Vector3.back, Sub.Print, crop); s.Foot(w, h);
        }

        public static void Mirror(Shape s)
        {
            var k = s.k; float w = s.L, h = s.W; k.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); var o = s.d.variant == 1 ? MeshKit.RoundRect(w, h, Min(w, h) / 2 - .01f, 14) : MeshKit.RoundRect(w, h, .08f, 5);
            k.Loft(o, new[] { P(-.02f, 0), P(0, .02f), P(-.02f, .055f), P(-.055f, .05f), P(-.07f, .03f) }, s.B, false, false); k.Loft(o, new[] { P(-.06f, .03f), P(-.065f, .032f) }, Pal.MirrorBlue); k.Pop();
            k.Push(V(-w * .12f, h * .1f, -.036f), Quaternion.Euler(0, 0, -35)); k.Box(Vector3.zero, V(.05f, Min(w, h) * .5f, .002f), Pal.White, .0005f); k.Box(V(.07f, 0, 0), V(.02f, Min(w, h) * .4f, .002f), Pal.White, .0005f); k.Pop(); s.Foot(w, h);
        }

        public static void Clock(Shape s)
        {
            var k = s.k; float r = s.L / 2; k.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); k.Lathe(new[] { P(r, 0), P(r, .04f), P(r - .02f, .055f), P(r - .045f, .045f), P(r - .05f, .025f), P(0, .025f) }, 32, (i, _) => i < 4 ? s.B : Pal.White, 1, 1, 60); k.Pop();
            float q = (r - .05f) * 1.36f; k.Print("clock", V(0, 0, -.027f), V(q, 0, 0), V(0, q, 0), Vector3.back);
            var hh = s.Part("hour", V(0, 0, -.034f)); hh.Box(V(0, r * .22f, 0), V(.03f, r * .5f, .006f), Pal.Black, .002f); var mm = s.Part("minute", V(0, 0, -.042f)); mm.Box(V(0, r * .32f, 0), V(.02f, r * .74f, .006f), Pal.Black, .002f); mm.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); mm.Cylinder(Vector3.zero, .025f, .01f, Pal.Red, 10, .002f); mm.Pop(); s.Foot(s.L, s.L);
        }

        static readonly Pal[] NeonGlow = { Pal.GlowPink, Pal.GlowWarm, Pal.GlowPink, Pal.GlowBlue, Pal.GlowGreen, Pal.GlowWarm };
        public static void Neon(Shape s)
        {
            var k = s.k; float w = s.L, h = w / 2; k.Box(V(0, 0, -.025f), V(w, h, .05f), Pal.Black, .02f); Frame(k, w + .04f, h + .04f, .035f, .06f, s.B); k.Print("neon" + s.d.variant, V(0, 0, -.0515f), V(w - .05f, 0, 0), V(0, h - .03f, 0), Vector3.back, Sub.Screen);
            s.Light(V(0, 0, -.6f), NeonGlow[s.d.variant], 1.8f + w, 1.5f); s.Foot(w + .04f, h + .04f);
        }

        public static void TV(Shape s)
        {
            var k = s.k; float w = s.L, h = w * .56f; k.Box(V(0, 0, -.03f), V(w, h, .06f), Pal.Black, .015f); k.Print("tv", V(0, 0, -.0615f), V(w - .06f, 0, 0), V(0, h - .06f, 0), Vector3.back, Sub.Screen, new Rect(.05f, 0, .9f, 1)); s.Foot(w, h);
        }

        public static void Drape(Shape s)
        {
            var k = s.k; float w = s.L, h = s.W; Pal b = s.A == Pal.Red ? Pal.RedDark : s.A; k.Rod(V(-w / 2 - .06f, h / 2, -.08f), V(w / 2 + .06f, h / 2, -.08f), .022f, s.B); for (int e = -1; e <= 1; e += 2) k.Ellipsoid(V(e * (w / 2 + .07f), h / 2, -.08f), Vector3.one * .038f, s.B, 10, 8);
            if (s.d.variant == 0) k.Cloth(-w / 2, w / 2, h / 2, _ => -h / 2, -.07f, .035f, .15f, s.A, b);
            else { k.Cloth(-w / 2, -w / 2 + w * .3f, h / 2, t => -h / 2 + h * .18f * t, -.07f, .035f, .13f, s.A, b); k.Cloth(w / 2 - w * .3f, w / 2, h / 2, t => -h / 2 + h * .18f * (1 - t), -.07f, .035f, .13f, s.A, b); k.Cloth(-w / 2, w / 2, h / 2, t => h / 2 - .16f - .12f * Abs(Sin(t * PI * 3)), -.1f, .025f, .13f, s.A, b); }
            s.Foot(w + .1f, h + .06f);
        }

        public static void Pilaster(Shape s)
        {
            var k = s.k; float h = s.W; k.Box(V(0, 0, -.06f), V(.4f, h, .12f), s.A, .015f); k.Box(V(0, 0, -.125f), V(.24f, h - .5f, .02f), s.A == Pal.WoodDark ? Pal.WoodMid : s.A, .012f); Frame2(k, .28f, h - .44f, s.B); for (int e = -1; e <= 1; e += 2) { k.Box(V(0, e * (h / 2 - .07f), -.08f), V(.48f, .14f, .17f), s.A, .02f); k.Box(V(0, e * (h / 2 - .16f), -.075f), V(.44f, .03f, .15f), s.B, .01f); } s.Foot(.48f, h);
        }
        static void Frame2(MeshKit k, float w, float h, Pal c) { for (int e = -1; e <= 1; e += 2) { k.Box(V(0, e * h / 2, -.128f), V(w, .018f, .02f), c, .005f); k.Box(V(e * w / 2, 0, -.128f), V(.018f, h, .02f), c, .005f); } }

        public static void LedStrip(Shape s)
        {
            var k = s.k; float w = s.L; k.Box(V(0, 0, -.015f), V(w, .07f, .03f), s.B, .01f); k.S = Sub.Glow; k.Box(V(0, 0, -.032f), V(w - .04f, .035f, .02f), s.A, .008f); k.S = Sub.Palette; int n = Max(1, RoundToInt(w / 2)); for (int i = 0; i < n; i++) s.Light(V((i - (n - 1) / 2f) * w / n, 0, -.4f), s.A, 2.6f, 1.1f); s.Foot(w, .1f);
        }

        public static void Suits(Shape s)
        {
            var k = s.k; float z = s.L / 4.6f; for (int i = 0; i < 4; i++)
            {
                Pal c = i % 2 == 0 ? s.A : s.B; k.Push(Matrix4x4.TRS(V((i - 1.5f) * z * 1.18f, 0, 0), Quaternion.Euler(-90, 0, 0), new Vector3(z, 1, z)));
                void Slab(Vector2[] o) => k.Loft(o, new[] { P(-.02f, 0), P(0, .02f), P(0, .05f), P(-.025f, .065f) }, c);
                Vector2[] Heart(float f, float dy) { var o = new Vector2[36]; for (int j = 0; j < 36; j++) { float a = j * 2 * PI / 36, sn = Sin(a); o[j] = new Vector2(16 * sn * sn * sn, f * (13 * Cos(a) - 5 * Cos(2 * a) - 2 * Cos(3 * a) - Cos(4 * a))) / 34f + new Vector2(0, dy); } return o; }
                void Stem() => k.Loft(new[] { new Vector2(-.17f, -.46f), new(.17f, -.46f), new(.04f, -.1f), new(-.04f, -.1f) }, new[] { P(0, 0), P(0, .05f), P(-.01f, .06f) }, c);
                if (i == 0) Slab(Heart(1, .03f)); else if (i == 1) { Slab(Heart(-1, .06f)); Stem(); } else if (i == 2) Slab(new[] { new Vector2(0, .5f), new(-.36f, 0), new(0, -.5f), new(.36f, 0) }); else { Slab(Mv(MeshKit.Circle(.21f), 0, .24f)); Slab(Mv(MeshKit.Circle(.21f), -.23f, -.08f)); Slab(Mv(MeshKit.Circle(.21f), .23f, -.08f)); Stem(); }
                k.Pop();
            }
            s.Foot(s.L, z * 1.1f);
        }
        static Vector2[] Mv(Vector2[] o, float x, float z) => o.Move(x, z);
    }
}
