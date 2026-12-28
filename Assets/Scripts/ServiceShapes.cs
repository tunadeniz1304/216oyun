using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Kumarhanenin servis eşyaları (#1003). Ölçüler Berke'nin resimlerinden (docs/gorseller/atmosfer, Tools/item_models/m4.py). Ön yüz -z.
    public static partial class Shapes
    {
        /// Puro dolabı: dört raf, her rafta üç kutu puro, iki kanatlı ince çerçeve.
        public static void CigarCabinet(Shape s)
        {
            var k = s.k;
            Pal wood = s.B, trim = Palette.Grain(wood);
            k.Box(V(0, .06f, 0), V(1, .12f, .5f), trim, .015f);
            k.Box(V(0, .92f, .22f), V(.96f, 1.6f, .05f), trim, .01f);
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * .465f, .92f, 0), V(.05f, 1.6f, .44f), wood, .01f);
            k.Box(V(0, 1.77f, 0), V(1.06f, .1f, .56f), wood, .03f);
            k.Rod(V(-.5f, 1.725f, -.27f), V(.5f, 1.725f, -.27f), .012f, Pal.Gold, 6);
            var boxes = new[] { Pal.WoodLight, Pal.WoodMid, Pal.Beige };
            for (int row = 0; row < 4; row++)
            {
                float y = .15f + row * .39f;
                k.Box(V(0, y, 0), V(.88f, .02f, .4f), Pal.WoodMid, .004f);
                for (int i = 0; i < 3; i++)
                {
                    float x = (i - 1) * .29f;
                    var box = boxes[(i + row) % 3];
                    k.Box(V(x, y + .045f, .02f), V(.25f, .07f, .26f), box, .006f);
                    for (int c = 0; c < 7; c++) k.Rod(V(x - .096f + c * .032f, y + .093f, -.13f), V(x - .096f + c * .032f, y + .093f, .1f), .0135f, Pal.LeatherDark, 5);
                    k.Box(V(x, y + .106f, -.05f), V(.222f, .006f, .016f), i % 2 == 1 ? Pal.Red : Pal.Gold, 0);
                    if (row % 2 != 0) continue;
                    k.Push(V(x, y + .2f, .14f), Quaternion.Euler(-12, 0, 0));
                    k.Box(Vector3.zero, V(.25f, .2f, .012f), box, .004f);
                    k.Box(V(0, 0, -.009f), V(.16f, .1f, .004f), i == 1 ? Pal.Yellow : Pal.Cream, 0);
                    k.Pop();
                }
            }
            // kanatlar: yalnız çerçeve ve cam
            foreach (int e in new[] { -1, 1 })
            {
                k.Push(V(e * .235f, .93f, -.235f));
                Frame(k, .46f, 1.56f, .034f, .03f, wood);
                k.Pop();
                k.Rod(V(e * .05f, .86f, -.275f), V(e * .05f, 1.02f, -.275f), .01f, Pal.Gold, 6);
            }
            k.S = Sub.Glow;
            k.Box(V(0, 1.705f, -.1f), V(.8f, .012f, .05f), Pal.GlowWarm, 0);
            k.S = Sub.Palette;
            s.Light(V(0, 1.4f, -.35f), Pal.GlowWarm, 1.6f, .8f);
            s.Foot(1.06f, .6f);
            s.o.height = 1.82f;
        }

        /// Şampanya kulesi: örtülü masa, beş kat kadeh, iki şişe.
        public static void ChampagneTower(Shape s)
        {
            var k = s.k;
            k.Box(V(0, .36f, 0), V(.9f, .72f, .9f), s.A, .03f);
            foreach (int x in new[] { -1, 1 }) foreach (int z in new[] { -1, 1 }) k.Rod(V(x * .44f, .02f, z * .44f), V(x * .44f, .715f, z * .44f), .024f, s.A, 8);
            k.Cylinder(V(0, .72f, 0), .42f, .02f, Pal.Gold, 28, .006f);
            float y = .74f;
            for (int n = 5; n > 0; n--, y += .128f)
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        if (n > 2 && i > 0 && i < n - 1 && j > 0 && j < n - 1) continue; // içerdekiler görünmez
                        k.Push(V((i - (n - 1) / 2f) * .125f, y, (j - (n - 1) / 2f) * .125f));
                        k.S = Sub.Glass;
                        k.Lathe(new[] { P(.032f, 0), P(.005f, .012f), P(.004f, .06f), P(.05f, .09f), P(.062f, .125f) }, 9, Pal.White);
                        k.S = Sub.Glow;
                        k.Lathe(new[] { P(0, .068f), P(.045f, .092f), P(.052f, .112f), P(0, .112f) }, 9, Pal.Yellow);
                        k.S = Sub.Palette;
                        k.Pop();
                    }
            Bottle(k, .34f, .72f, -.33f, Pal.BottleGreen, 1.15f, 0, true);
            Bottle(k, -.35f, .72f, -.33f, Pal.BottleGreen, 1.15f, 0, true);
            s.Light(V(0, 1.5f, -.3f), Pal.GlowWarm, 2, 1);
            s.Foot(.98f, .98f);
            s.o.height = 1.42f;
        }

        /// Açık büfe: örtülü uzun masa, üç sıcak tepsi, tabaklar, mum ve üç katlı tatlı standı.
        public static void Buffet(Shape s)
        {
            var k = s.k;
            k.Box(V(0, .42f, 0), V(2.1f, .84f, .75f), Pal.White, .025f);
            for (int i = 0; i < 11; i++)
            {
                float drop = .26f - .05f * (i % 2);
                k.Box(V(-.95f + i * .19f, .82f - drop / 2, -.385f), V(.186f, drop, .02f), s.A, .008f);
            }
            k.Rod(V(-1.05f, .83f, -.395f), V(1.05f, .83f, -.395f), .012f, Pal.Gold, 6);

            var dice = new System.Random(3);
            float R(float half) => ((float)dice.NextDouble() * 2 - 1) * half;
            Pal[] foods = { Pal.Orange, Pal.SlabBrown, Pal.Leaf }, dark = { Pal.Yellow, Pal.LeatherDark, Pal.LeafDark };
            for (int t = 0; t < 3; t++)
            {
                k.Push(V(-.68f + t * .5f, .84f, .08f));
                k.Box(V(0, .09f, 0), V(.44f, .1f, .36f), Pal.SteelBright, .02f);
                k.Box(V(0, .14f, 0), V(.38f, .02f, .3f), foods[t], .004f);
                for (int i = 0; i < 14; i++) k.Ellipsoid(V(R(.15f), .155f, R(.11f)), V(.036f, .025f, .036f), i % 4 == 3 ? dark[t] : foods[t], 7, 5);
                k.Push(V(0, .15f, .18f), Quaternion.Euler(-62, 0, 0)); // açık kapak
                k.Lathe(new[] { P(.2f, 0), P(.2f, .03f), P(.13f, .11f), P(0, .14f) }, 20, Pal.SteelBright, 1.05f, .85f);
                k.Pop();
                k.Pop();
            }

            k.Push(V(.82f, .84f, .05f));
            k.Rod(V(0, 0, 0), V(0, .56f, 0), .011f, Pal.Gold, 6);
            k.Ellipsoid(V(0, .57f, 0), Vector3.one * .022f, Pal.Gold, 8, 6);
            var sweets = new[] { Pal.Pink, Pal.Cream, Pal.Red, Pal.Yellow };
            foreach (var (y, r, n) in new[] { (.05f, .22f, 11), (.24f, .16f, 8), (.42f, .1f, 5) })
            {
                k.Cylinder(V(0, y, 0), r, .014f, Pal.SteelBright, 20, .004f);
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2 * PI / n;
                    k.Ellipsoid(V(Cos(a) * r * .74f, y + .042f, Sin(a) * r * .74f), Vector3.one * .034f, sweets[(i + n) % 4], 8, 6);
                }
            }
            k.Pop();

            for (int i = 0; i < 7; i++) k.Cylinder(V(-.75f + i % 3 * .004f, .84f + i * .014f, -.24f), .125f, .012f, Pal.Porcelain, 20, .004f);
            k.Push(V(-.18f, .84f, -.24f));
            k.Lathe(new[] { P(.05f, 0), P(.03f, .02f), P(.02f, .2f), P(.03f, .24f), P(0, .24f) }, 12, Pal.Gold);
            k.Cylinder(V(0, .24f, 0), .012f, .14f, Pal.Cream, 8, .002f);
            k.S = Sub.Glow;
            k.Ellipsoid(V(0, .395f, 0), V(.012f, .022f, .012f), Pal.GlowWarm, 8, 6);
            k.S = Sub.Palette;
            k.Pop();
            s.Light(V(-.18f, 1.4f, -.3f), Pal.GlowWarm, 2, .9f);
            s.Foot(2.14f, .84f);
            s.o.height = 1.42f;
        }

        /// Döner kapı: mermer taban, ahşap tambur, iki yanda kavisli cam; dört kanat ayrı parçadır (RevolvingDoor.Turn). Girişin içine sığsın diye resimdekinden ince.
        public static void RevolvingDoor(Shape s)
        {
            const float r = .84f, top = 1.98f;
            var k = s.k;
            k.Cylinder(V(0, .004f, 0), r + .02f, .02f, Pal.Cream, 40, .006f);
            k.Cylinder(V(0, top, 0), r + .04f, .2f, s.B, 44, .01f);
            foreach (float y in new[] { top + .02f, top + .19f }) Ring(k, y, r + .045f, .014f);
            Ring(k, .03f, r, .012f);
            // giriş -x, salon +x: camlar ön ve arka yanda
            foreach (int e in new[] { -1, 1 })
            {
                const int parts = 7;
                float half = .82f;
                Vector3 At(float a, float y) => V(Sin(a) * r, y, e * Cos(a) * r);
                for (int i = 0; i < parts; i++)
                {
                    float a = Lerp(-half, half, i / (float)parts), b = Lerp(-half, half, (i + 1f) / parts);
                    var from = At(a, 0);
                    var to = At(b, 0);
                    k.GlassPane((from + to) / 2 + Vector3.up * (.03f + top) / 2, to - from, Vector3.up * (top - .03f));
                }
                foreach (float a in new[] { -half, 0, half }) k.Rod(At(a, .02f), At(a, top), .02f, Pal.Gold, 8);
            }
            var wings = s.Part(Tycoon.RevolvingDoor.Wings, Vector3.zero);
            wings.Rod(V(0, .02f, 0), V(0, top, 0), .03f, Pal.Gold, 10);
            for (int i = 0; i < 4; i++)
            {
                const float outer = r - .07f;
                wings.Push(Vector3.zero, 25 + i * 90);
                foreach (float x in new[] { .05f, outer }) wings.Rod(V(x, .06f, 0), V(x, top - .05f, 0), .016f, Pal.Gold, 6);
                wings.Box(V((outer + .05f) / 2, .15f, 0), V(outer - .05f, .18f, .02f), Pal.Gold, .004f);
                wings.Box(V((outer + .05f) / 2, top - .06f, 0), V(outer - .05f, .03f, .02f), Pal.Gold, .004f);
                wings.Rod(V(.36f, 1.02f, -.04f), V(outer - .06f, 1.02f, -.04f), .012f, Pal.Gold, 6);
                wings.GlassPane(V((outer + .05f) / 2, top / 2 + .05f, 0), V(outer - .05f, 0, 0), V(0, top - .3f, 0));
                wings.Pop();
            }
            s.Light(V(.3f, 1.8f, 0), Pal.GlowWarm, 2.2f, .9f);
            s.Foot(r * 2, r * 2);
            s.o.nav = new List<Rect>(); // içinden geçilir
            s.o.height = top + .2f;
        }
        static void Ring(MeshKit k, float y, float r, float thick)
        {
            var p = new Vector3[37];
            for (int i = 0; i < p.Length; i++) p[i] = V(Cos(i * PI / 18) * r, y, Sin(i * PI / 18) * r);
            k.Tube(p, thick, Pal.Gold, 6, false);
        }

        /// Altın telefon: mermer sehpanın üstünde krem gövde, altın ahize. Telefon ayrı parçadır, çalınca yalnız o titrer (PlacedItem.Ring).
        public static void GoldPhone(Shape s)
        {
            const float top = .7f;
            s.k.Lathe(new[] { P(.26f, 0), P(.26f, .03f), P(.06f, .07f), P(.035f, .12f), P(.035f, .62f), P(.06f, .66f), P(0, .66f) }, 28, Pal.Gold);
            s.k.Cylinder(V(0, .66f, 0), .3f, .035f, Pal.Cream, 32, .01f);
            Ring(s.k, .678f, .3f, .012f);
            var k = s.Part(Ringer, V(0, top, 0));
            k.Box(V(0, .018f, 0), V(.32f, .034f, .26f), Pal.Cream, .014f);
            k.Lathe(new[] { P(.14f, .03f), P(.11f, .07f), P(.09f, .13f), P(.07f, .15f), P(0, .155f) }, 22, Pal.Cream, 1.05f, .9f);
            k.Push(V(0, .085f, -.105f), Quaternion.Euler(-52, 0, 0)); // çevirmeli kadran
            k.Cylinder(Vector3.zero, .075f, .014f, Pal.Gold, 22, .004f);
            for (int i = 0; i < 10; i++) k.Cylinder(V(Cos(i * PI / 6) * .052f, .013f, Sin(i * PI / 6) * .052f), .011f, .005f, Pal.Black, 8, 0);
            k.Cylinder(V(0, .013f, 0), .025f, .006f, Pal.White, 14, .002f);
            k.Pop();
            foreach (int e in new[] { -1, 1 })
            {
                k.Rod(V(e * .09f, .13f, 0), V(e * .1f, .2f, 0), .013f, Pal.Gold, 8);
                k.Push(V(e * .18f, .17f, 0));
                k.Lathe(new[] { P(0, 0), P(.05f, 0), P(.045f, .02f), P(.02f, .05f), P(0, .055f) }, 16, Pal.Gold);
                k.Pop();
            }
            k.Tube(new[] { V(-.18f, .215f, 0), V(-.1f, .245f, 0), V(.1f, .245f, 0), V(.18f, .215f, 0) }, .02f, Pal.Gold, 8);
            k.Tube(new[] { V(-.18f, .175f, 0), V(-.25f, .1f, -.02f), V(-.22f, .03f, -.07f), V(-.13f, .02f, -.1f) }, .008f, Pal.RedDark, 6);
            s.Foot(.62f, .62f);
            s.o.height = top + .27f;
        }
    }
}
