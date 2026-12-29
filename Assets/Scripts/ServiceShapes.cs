using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Kumarhanenin servis eşyaları (#1003). Ölçüler Berke'nin resimlerinden (docs/gorseller/atmosfer, Tools/item_models/m4.py ve machines.py). Ön yüz -z.
    public static partial class Shapes
    {
        /// Puro dolabı (Tools/item_models/machines.py): camlı iki kapağın ardında üç raf açık puro kutusu, altta iki çekmece.
        public static void CigarCabinet(Shape s)
        {
            FromFile(s, "cigarcabinet");
            s.Light(V(0, 1.4f, -.35f), Pal.GlowWarm, 1.6f, .8f);
            s.Foot(1.06f, .6f);
            s.o.height = 1.82f;
        }

        /// Şampanya kulesi: örtülü masa, beş kat kadeh, iki buz kovası.
        public static void ChampagneTower(Shape s)
        {
            FromFile(s, "champagne");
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
            FromFile(s, "goldphonetable");
            s.Part(Ringer, V(0, top, 0)).Model(ModelFile.Get("goldphone"), name => ModelColour(s, name));
            s.Foot(.62f, .62f);
            s.o.height = top + .27f;
        }
    }
}
