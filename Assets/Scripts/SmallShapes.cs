using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Küçük parçaların yeni çeşitleri (#958). Kartları PackSmall.cs'te. Eski parçalar ItemShapes ve WallShapes'te durur.
    public static partial class Shapes
    {
        static void FromFile(Shape s, string file) => s.k.Model(ModelFile.Get(file), name => ModelColour(s, name));

        public static void TulipSconce(Shape s) { FromFile(s, "tulipsconce"); s.Light(V(0, .06f, -.42f), Pal.GlowWarm, 3f, 1.7f); s.Foot(.36f, .32f); }

        public static void Generator(Shape s) { FromFile(s, "generator"); s.Light(V(.12f, .44f, -.32f), Pal.GlowGreen, 1.4f, .9f); s.Foot(.92f, .64f); s.o.height = 1f; }

        public static void MarbleTable(Shape s)
        {
            FromFile(s, "marbletable"); const float r = .4f;
            int n = s.SeatCount(3, 4);
            for (int i = 0; i < n; i++) { float a = i * 2 * PI / n + PI; var p = V(Sin(a), 0, Cos(a)) * (r + .22f); float yaw = a * Rad2Deg + 180; NewChair(s.k, p, yaw, s.A, s.B, 0); s.Seat(p, yaw, .43f, SeatKind.Lounge); }
            float f = 2 * r + (n > 0 ? .96f : .02f); s.Foot(f, f); s.o.height = .85f;
        }

        /// Desensiz kırmızı halı, ince altın kenar.
        public static void RedRug(Shape s)
        {
            float L = s.L, W = s.W; var o = MeshKit.RoundRect(L, W, .03f, 3);
            s.k.Loft(o, new[] { P(0, 0), P(0, .008f), P(-.035f, .01f) }, Pal.Gold, false, false); s.k.Loft(o, new[] { P(-.035f, .01f), P(-.045f, .013f) }, Pal.Red);
            s.Foot(L, W); s.o.nav = new List<Rect>(); s.o.height = .02f;
        }

        public static void SunsetPainting(Shape s) { FromFile(s, "sunsetpainting"); s.Foot(1f, .8f); }

        public static void SunburstClock(Shape s)
        {
            FromFile(s, "sunburstclock"); // akrep ve yelkovanı PlacedItem döndürür
            var hour = s.Part("hour", V(0, 0, -.041f)); hour.Box(V(0, .034f, 0), V(.014f, .08f, .005f), Pal.Black, .001f);
            var minute = s.Part("minute", V(0, 0, -.047f)); minute.Box(V(0, .05f, 0), V(.009f, .115f, .005f), Pal.Black, .001f);
            minute.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); minute.Cylinder(Vector3.zero, .014f, .008f, Pal.Gold, 10, .002f); minute.Pop();
            s.Foot(.68f, .68f);
        }

        /// Zikzak ışık çubuğu: koyu rayın üstünde tek renk.
        public static void ZigzagLed(Shape s)
        {
            var k = s.k; float w = s.L; int n = Max(3, RoundToInt(w / .22f)); var p = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) p[i] = V(-w / 2 + .02f + i * (w - .04f) / n, i % 2 == 0 ? -.07f : .07f, -.035f);
            for (int i = 0; i <= n; i++) k.Rod(V(p[i].x, p[i].y, 0), p[i], .01f, s.B, 5);
            k.S = Sub.Glow; k.Tube(p, .016f, s.A, 6); k.S = Sub.Palette;
            int lights = Max(1, RoundToInt(w / 2)); for (int i = 0; i < lights; i++) s.Light(V((i - (lights - 1) / 2f) * w / lights, 0, -.4f), s.A, 2.6f, 1.1f);
            s.Foot(w, .2f);
        }

        public static void RetroMic(Shape s) { FromFile(s, "retromic"); s.Foot(.34f, .34f); s.o.height = 1.15f; }
        public static void TravelTrunk(Shape s) { FromFile(s, "traveltrunk"); s.Foot(.8f, .46f); s.o.height = .43f; }

        public static void GlassScreen(Shape s)
        {
            FromFile(s, "glassscreen");
            for (int i = 0; i < 3; i++) // üç kanadın camı, iki yüzünden görünür
            {
                s.k.Push(V((i - 1) * .545f, 0, i == 1 ? .05f : 0), i == 1 ? 12 : -12);
                s.k.GlassPane(V(0, 1.04f, 0), V(.5f, 0, 0), V(0, .8f, 0)); s.k.GlassPane(V(0, 1.04f, .004f), V(-.5f, 0, 0), V(0, .8f, 0));
                s.k.Pop();
            }
            s.Foot(1.7f, .26f, 0, .02f); s.o.height = 1.56f;
        }
    }
}
