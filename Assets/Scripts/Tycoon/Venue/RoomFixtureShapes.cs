using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Kulübün odalarıyla gelen sabit parçalar: kasa kapısı ve kiralık kasalar, kitaplık kapı ve tünelin kapağı, VIP kapısının perdesi ve direkleri, ön yüzün tabelası.
    /// Yerlerini RoomFixtures, hangi odada durduklarını RoomParts bilir.
    public static partial class Shapes
    {
        // ---------- kapı kanatları ----------
        /// a: kanadın yerdeki yeri. İçeride x duvar boyunca, ön yüz -z; kanat odanın soluna bakar.
        static void PushLeaf(MeshKit k, Rect a) => k.Push(V(a.center.x, 0, a.center.y), 90);

        public static void VaultDoor(MeshKit k, Rect a)
        {
            float w = a.height, t = a.width, half = w / 2;
            PushLeaf(k, a);
            // dış çelik kasa ve iki kanadı ayıran güvenlik derzi (#691)
            k.Box(V(0, .95f, 0), V(w, 1.88f, t * .72f), Pal.SteelDark, .025f);
            k.Box(V(0, .95f, -t * .37f), V(.032f, 1.78f, .026f), Pal.Black, .004f);

            // sol kanat: çark, şifre kadranı ve sürgüler
            float lx = -half / 2 - .008f, lw = half - .05f;
            k.Box(V(lx, .95f, -t * .36f), V(lw, 1.7f, .03f), Pal.Steel, .012f);
            Facing(k, lx, 1.02f, -t * .4f);
            k.Lathe(new[] { P(0, 0), P(.2f, 0), P(.2f, .028f), P(.18f, .045f), P(.13f, .045f), P(.115f, .032f), P(0, .032f) }, 24, (i, _) => i < 4 ? Pal.SteelDark : Pal.Zinc);
            for (int i = 0; i < 6; i++) { float q = (i + .5f) * PI / 3; k.Cylinder(V(Sin(q) * .16f, .042f, Cos(q) * .16f), .016f, .016f, Pal.Gold, 8, .003f); }
            var ring = new Vector3[21];
            for (int i = 0; i < ring.Length; i++) { float q = i * 2 * PI / 20; ring[i] = V(Sin(q) * .11f, .105f, Cos(q) * .11f); }
            k.Tube(ring, .014f, Pal.Gold, 6, false);
            for (int i = 0; i < 3; i++) { float q = i * PI / 3; var d = V(Sin(q) * .11f, 0, Cos(q) * .11f); k.Rod(V(0, .105f, 0) - d, V(0, .105f, 0) + d, .011f, Pal.Gold, 6); }
            k.Cylinder(V(0, .035f, 0), .028f, .085f, Pal.Gold, 12, .006f);
            k.Pop();
            foreach (float y in new[] { .35f, .95f, 1.55f }) k.Rod(V(half - .02f, y, 0), V(half + .06f, y, 0), .035f, Pal.Steel, 10);

            // sağ kanat: zırhlı gözetleme camı, şifre paneli ve kol
            float rx = half / 2 + .008f;
            k.Box(V(rx, .95f, -t * .36f), V(lw, 1.7f, .03f), Pal.Steel, .012f);
            k.Box(V(rx, 1.38f, -t * .38f), V(.24f, .14f, .02f), Pal.Charcoal, .006f);
            var old = k.S; k.S = Sub.Glass;
            k.Box(V(rx, 1.38f, -t * .392f), V(.19f, .09f, .014f), Pal.GlassClear, .002f);
            k.S = old;
            k.Box(V(rx - .02f, 1.02f, -t * .39f), V(.13f, .18f, .028f), Pal.Black, .006f);
            k.S = Sub.Glow;
            k.Ellipsoid(V(rx + .015f, 1.08f, -t * .41f), Vector3.one * .014f, Pal.GlowGreen, 8, 6);
            k.S = old;
            k.Rod(V(rx - .12f, .92f, -t * .41f), V(rx - .12f, 1.12f, -t * .41f), .012f, Pal.SteelBright, 8);

            // üst alarm lambası
            k.Box(V(0, 1.91f, 0), V(.28f, .06f, t * .66f), Pal.Charcoal, .01f);
            k.S = Sub.Glow;
            k.Ellipsoid(V(0, 1.96f, 0), V(.048f, .042f, .048f), Pal.GlowRed, 10, 8);
            k.S = old;
            k.Pop();
        }

        /// Kitaplığın arkasındaki kapı: açılınca rafıyla birlikte içeri döner.
        public static void BookcaseDoor(MeshKit k, Rect a)
        {
            float w = a.height, t = a.width;
            PushLeaf(k, a);
            Bookcase(k, w, 1.9f, t, 4, 11);
            k.Pop();
        }
        static readonly Pal[] spines = { Pal.RedDark, Pal.Navy, Pal.GreenDark, Pal.Leather, Pal.Cream, Pal.Purple, Pal.Teal, Pal.GoldDark };
        static void Bookcase(MeshKit k, float w, float h, float t, int shelves, int seed)
        {
            var dice = new System.Random(seed);
            const float side = .035f;
            k.Box(V(0, h / 2, t / 2 - .015f), V(w, h, .03f), Pal.WoodDark, .006f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (w / 2 - side / 2), h / 2, 0), V(side, h, t), Pal.WoodDark, .008f);
            float step = (h - side) / shelves;
            for (int i = 0; i <= shelves; i++) k.Box(V(0, side / 2 + i * step, 0), V(w, side, t), i == shelves ? Pal.WoodMid : Pal.WoodDark, .008f);
            for (int i = 0; i < shelves; i++)
                for (float x = -w / 2 + side + .01f; x < w / 2 - side - .06f;)
                {
                    float b = .045f + (float)dice.NextDouble() * .045f, tall = step * (.58f + (float)dice.NextDouble() * .24f);
                    if (dice.Next(9) == 0) { x += b; continue; }
                    k.Box(V(x + b / 2, side + i * step + tall / 2, -.02f), V(b - .008f, tall, t * .62f), spines[dice.Next(spines.Length)], .006f);
                    x += b;
                }
        }

        /// Müdür odasının odayla gelen takımı (#845): halı, pencere, ağır masa, deri koltuk, dosya dolabı, küçük kasa. Lamba hep yanar.
        public static void OfficeFurniture(MeshKit k, RoomZone z)
        {
            var r = HallPlan.Of(z);
            var desk = RoomFixtures.OfficeDesk(z);
            var chair = RoomFixtures.OfficeChair(z);

            k.Box(V(desk.center.x + .15f, .008f, r.yMin + 1.45f), V(1.6f, .012f, 2.1f), Pal.RedDark, .004f);
            k.Box(V(desk.center.x + .15f, .012f, r.yMin + 1.45f), V(1.36f, .012f, 1.86f), Pal.Red, .004f);
            OfficeWindow(k, r.center.x, r.yMin + .04f);

            // masa: iki ayaklı gövde, kalın tabla, kapıya bakan yüzü kapalı
            float x = desk.center.x, mz = desk.center.y;
            for (int e = -1; e <= 1; e += 2) k.Box(V(x + e * (desk.width / 2 - .18f), .36f, mz), V(.32f, .72f, desk.height - .08f), Pal.WoodDark, .015f);
            k.Box(V(x, .42f, desk.yMax - .08f), V(desk.width - .1f, .56f, .05f), Pal.WoodDark, .01f);
            k.Box(V(x, .43f, desk.yMax - .05f), V(desk.width - .34f, .38f, .012f), Pal.WoodMid, .004f);
            k.Box(V(x, .76f, mz), V(desk.width, .08f, desk.height), Pal.WoodRed, .018f);
            k.Box(V(x, .802f, mz - .06f), V(.56f, .008f, .34f), Pal.GreenDark, .003f); // sümen
            k.Box(V(x + .08f, .81f, mz - .07f), V(.2f, .008f, .26f), Pal.White, .001f);
            k.Box(V(x + .45f, .83f, mz), V(.17f, .06f, .13f), Pal.Black, .02f); // telefon
            k.Rod(V(x + .39f, .88f, mz), V(x + .51f, .88f, mz), .022f, Pal.Black, 8);

            // yeşil banka lambası
            float lx = x - .42f, lz = mz + .1f;
            k.Cylinder(V(lx, .8f, lz), .07f, .025f, Pal.Gold, 16);
            k.Rod(V(lx, .82f, lz), V(lx, 1.07f, lz), .013f, Pal.Gold, 8);
            Lit(k, () => k.Box(V(lx, 1.055f, lz - .03f), V(.22f, .02f, .09f), Pal.GlowWarm, .006f));
            k.Box(V(lx, 1.095f, lz - .02f), V(.26f, .065f, .13f), Pal.Green, .028f);

            // deri koltuk
            float cx = chair.x, cz = chair.y, seat = RoomFixtures.OfficeSeatHeight;
            k.Cylinder(V(cx, .02f, cz), .2f, .04f, Pal.Iron, 16);
            k.Cylinder(V(cx, .05f, cz), .04f, seat - .15f, Pal.Iron, 10);
            k.Box(V(cx, seat - .06f, cz), V(.54f, .12f, .5f), Pal.Leather, .04f);
            k.Box(V(cx, seat + .36f, cz - .27f), V(.56f, .78f, .12f), Pal.Leather, .055f);
            k.Box(V(cx, seat + .68f, cz - .215f), V(.44f, .11f, .05f), Pal.LeatherDark, .025f);
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(cx + e * .3f, seat + .08f, cz - .03f), V(.09f, .2f, .46f), Pal.Leather, .035f);
                k.Box(V(cx + e * .3f, seat + .19f, cz - .03f), V(.1f, .03f, .48f), Pal.LeatherDark, .012f);
            }

            // dosya dolabı, çekmeceleri odaya bakar
            var cab = RoomFixtures.OfficeCabinet(z);
            k.Box(V(cab.center.x, .6f, cab.center.y), V(cab.width, 1.2f, cab.height), Pal.SteelDark, .018f);
            for (int i = 0; i < 3; i++)
                for (int e = -1; e <= 1; e += 2)
                {
                    float y = .22f + i * .38f, dz = cab.center.y + e * cab.height / 4;
                    k.Box(V(cab.xMax + .005f, y, dz), V(.015f, .33f, cab.height / 2 - .05f), Pal.Steel, .005f);
                    k.Box(V(cab.xMax + .022f, y + .07f, dz), V(.02f, .025f, .12f), Pal.Black, .004f);
                }
            for (int i = 0; i < 3; i++) k.Box(V(cab.center.x, 1.225f + i * .045f, cab.center.y - .15f), V(.26f, .04f, .34f), i % 2 == 0 ? Pal.BeigeDark : Pal.Cream, .006f);

            // küçük kasa, kadranı odaya bakar
            var safe = RoomFixtures.OfficeSafe(z);
            k.Box(V(safe.center.x, .33f, safe.center.y), V(safe.width, .62f, safe.height), Pal.Charcoal, .045f);
            k.Box(V(safe.xMin - .005f, .33f, safe.center.y), V(.02f, .48f, safe.height - .12f), Pal.SteelDark, .008f);
            k.Rod(V(safe.xMin - .012f, .38f, safe.center.y), V(safe.xMin - .045f, .38f, safe.center.y), .065f, Pal.Steel, 18);
            k.Rod(V(safe.xMin - .045f, .38f, safe.center.y), V(safe.xMin - .065f, .38f, safe.center.y), .022f, Pal.Gold, 10);
            k.Box(V(safe.xMin - .03f, .22f, safe.center.y), V(.03f, .03f, .14f), Pal.Gold, .008f);
        }

        /// Arkadaki pencere: dış duvar alçalınca da ayakta kalır (ShopWindow gibi), camdan içerisi görünür. z: duvarın iç yüzü.
        static void OfficeWindow(MeshKit k, float x, float z)
        {
            const float w = 1.2f, sill = .9f, top = 1.8f;
            k.Box(V(x, sill, z + .03f), V(w + .12f, .06f, .14f), Pal.WoodDark, .012f);
            k.Box(V(x, top, z), V(w + .1f, .08f, .08f), Pal.WoodDark, .012f);
            for (int i = -1; i <= 1; i++)
            {
                k.Box(V(x + i * w / 2, (sill + top) / 2, z), V(i == 0 ? .035f : .07f, top - sill, .06f), Pal.WoodDark, .008f);
                if (i == 0) continue;
                // pencerenin altı: alçak duvarın üstünde duran ayaklar ve yana toplanmış perde
                k.Box(V(x + i * w / 2, sill / 2, z), V(.07f, sill, .05f), Pal.WoodDark, .008f);
                k.Cloth(x + i * (w / 2 + .02f) - .11f, x + i * (w / 2 + .02f) + .11f, top + .03f, _ => .42f, z + .07f, .025f, .07f, Pal.Red, Pal.RedDark);
            }
            k.GlassPane(V(x, (sill + top) / 2, z), V(w, 0, 0), V(0, top - sill, 0));
            k.GlassPane(V(x, (sill + top) / 2, z + .004f), V(-w, 0, 0), V(0, top - sill, 0));
            k.Rod(V(x - w / 2 - .18f, top + .06f, z + .07f), V(x + w / 2 + .18f, top + .06f, z + .07f), .016f, Pal.Gold, 8);
        }

        /// VIP ve sahne kapısının iki yana toplanmış perdesi. gap: kapının genişliği. shut: perde kapalıdır, ortasındaki aralıktan geçilir (VIP, #554).
        public static void DoorDrapes(MeshKit k, float gap, bool shut = false, int look = CasinoVenue.Look)
        {
            const float top = 1.92f;
            if (shut)
            {
                var p = RoomFixtures.VipLook(look);
                for (int e = -1; e <= 1; e += 2)
                {
                    // iki kanat ortada buluşur, etekleri geçenin ayağına takılmasın diye biraz açılır
                    float x0 = e < 0 ? -gap / 2 : .02f, x1 = e < 0 ? -.02f : gap / 2;
                    k.Cloth(x0, x1, top, t => .05f + .34f * Pow(e < 0 ? t : 1 - t, 5), e * .012f, .032f, .1f, p.fabric, p.fabricDark);
                    k.Box(V(e * (gap / 2 - .03f), .95f, 0), V(.05f, .07f, .13f), p.metal, .012f);
                }
                k.Rod(V(-gap / 2, top - .02f, 0), V(gap / 2, top - .02f, 0), .022f, p.metal, 8);
                k.Cloth(-gap / 2, gap / 2, top, t => top - .1f - .12f * Abs(Sin(t * PI * 3)), -.05f, .025f, .1f, p.fabricDark, p.fabric);
                return;
            }
            for (int e = -1; e <= 1; e += 2)
            {
                float x0 = e < 0 ? -gap / 2 : gap / 2 - .24f;
                k.Cloth(x0, x0 + .24f, top, t => .06f + .25f * (e < 0 ? t : 1 - t), 0, .03f, .08f, Pal.Red, Pal.RedDark);
                k.Box(V(e * (gap / 2 - .1f), .95f, 0), V(.2f, .05f, .12f), Pal.Gold, .012f);
            }
            k.Cloth(-gap / 2, gap / 2, top, t => top - .1f - .12f * Abs(Sin(t * PI * 3)), -.02f, .025f, .1f, Pal.Red, Pal.RedDark);
        }

        // ---------- odaların içi ----------
        /// Kiralık kasalar: alt sırada geniş kasalar, üstte numaralı metal plakalı bölmeler. Açık para ve külçeler dolap üstünde değil sayım masasında durur (#733).
        public static void DepositBoxes(MeshKit k, Rect a)
        {
            const float h = 1.32f;
            float w = a.height, d = a.width;
            k.Push(V(a.xMax, 0, a.center.y), 90);
            k.Box(V(0, h / 2, -d / 2), V(w, h, d), Pal.SteelDark, .02f);
            k.Box(V(0, h + .02f, -d / 2), V(w + .03f, .04f, d + .03f), Pal.Steel, .01f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (w / 2 - .05f), h + .022f, -d / 2), V(.08f, .046f, d + .036f), Pal.Charcoal, .006f);
            int nx = Max(2, RoundToInt(w / .34f)), ny = 4;
            float cw = (w - .08f) / nx, ch = (h - .14f) / ny;
            // alt sıra: geniş kasa kapakları ve çelik kulplar
            int lowN = Max(1, nx / 2);
            float lw = (w - .08f) / lowN;
            for (int x = 0; x < lowN; x++)
            {
                var c = V((x - (lowN - 1) / 2f) * lw, .1f + .5f * ch, -d - .004f);
                k.Box(c, V(lw - .03f, ch - .03f, .03f), x % 2 == 0 ? Pal.Zinc : Pal.Steel, .008f);
                k.Box(c + V(-lw * .22f, ch * .2f, -.018f), V(.11f, .034f, .008f), Pal.Cream, .002f);
                k.Box(c + V(-lw * .22f, ch * .2f, -.022f), V(.07f, .01f, .004f), Pal.Charcoal, .001f);
                k.Box(c + V(lw * .28f, 0, -.02f), V(.038f, .075f, .02f), Pal.Gold, .006f);
                k.Rod(c + V(-lw * .02f, -.05f, -.026f), c + V(-lw * .02f, .05f, -.026f), .009f, Pal.SteelBright, 6);
            }
            // üst sıralar: numaralı metal plakalı kiralık kasalar
            for (int y = 1; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    var c = V((x - (nx - 1) / 2f) * cw, .1f + (y + .5f) * ch, -d - .004f);
                    Pal door = ((x * 5 + y * 3) % 5) switch { 0 => Pal.Zinc, 2 => Pal.SteelBright, _ => Pal.Steel };
                    k.Box(c, V(cw - .03f, ch - .03f, .03f), door, .008f);
                    k.Box(c + V(-cw * .16f, ch * .18f, -.018f), V(cw * .38f, .03f, .008f), Pal.Cream, .002f);
                    k.Box(c + V(-cw * .16f, ch * .18f, -.022f), V(cw * .24f, .009f, .004f), Pal.Charcoal, .001f);
                    k.Box(c + V(cw * .28f, -.02f, -.02f), V(.034f, .058f, .02f), Pal.Gold, .006f);
                }
            k.Pop();
        }

        /// Para sayım masası, sol duvarda (#554, #691): saydam gri-mavi cam tabla, altında sayılmış bozukluk tepsisi, para sayma makinesi, desteler, defter, lamba ve tabure. a: yerdeki yeri, tabure içinde.
        public static void CountingTable(MeshKit k, Rect a)
        {
            const float y = .74f, d = .46f, rail = .04f;
            float w = a.height;
            var old = k.S;
            k.Push(V(a.xMin, 0, a.center.y), 270); // x duvar boyunca, sırtı duvarda, ön yüz -z odaya bakar
            // cam tablanın çevresi açık çelik çerçeve (#691)
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(0, y - .022f, -d / 2 + e * (d / 2 - rail / 2)), V(w, .04f, rail), Pal.SteelDark, .008f);
                k.Box(V(e * (w / 2 - rail / 2), y - .022f, -d / 2), V(rail, .04f, d - rail * 2), Pal.SteelDark, .008f);
            }
            k.S = Sub.Glass;
            k.Box(V(0, y - .008f, -d / 2), V(w - .07f, .016f, d - .07f), Pal.GlassClear, .003f);
            k.S = old;
            // camın hemen altında sayılmış bozukluk tepsisi ve yedek desteler
            float trayY = y - .15f;
            k.Box(V(0, trayY, -d / 2), V(w - .14f, .018f, d - .12f), Pal.SteelDark, .006f);
            k.Box(V(0, trayY + .02f, -d / 2), V(.56f, .025f, .24f), Pal.Charcoal, .005f);
            for (int i = -1; i <= 1; i++) k.Box(V(i * .16f, trayY + .035f, -d / 2), V(.012f, .026f, .22f), Pal.Steel, .002f);
            for (int i = 0; i < 6; i++)
            {
                float cx = -.21f + i * .082f, h = .024f + (i * 5 % 4) * .012f;
                Pal coin = (i % 3) switch { 0 => Pal.Gold, 1 => Pal.SteelBright, _ => Pal.Copper };
                k.Cylinder(V(cx, trayY + .032f, -d / 2 + (i % 2 == 0 ? -.045f : .045f)), .022f, h, coin, 12, .003f);
            }
            for (int i = 0; i < 2; i++)
            {
                float bx = .35f + (i - .5f) * .09f;
                k.Box(V(bx, trayY + .03f, -d / 2), V(.08f, .036f, .17f), Pal.Green, .004f);
                k.Box(V(bx, trayY + .03f, -d / 2), V(.083f, .038f, .036f), Pal.Cream, .002f);
            }
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (w / 2 - .04f), (y - .042f) / 2, -d / 2), V(.05f, y - .042f, d - .06f), Pal.Steel, .01f);
            k.Box(V(0, .2f, -d / 2), V(w - .1f, .03f, d - .1f), Pal.Steel, .008f);
            // sol yanda para torbası, sağ yanda alçak tepside altın külçeleri ve bantlı desteler (#733)
            k.Ellipsoid(V(-.3f, .33f, -d / 2), V(.13f, .13f, .13f), Pal.BeigeDark, 12, 8); k.Cylinder(V(-.3f, .43f, -d / 2), .04f, .05f, Pal.BeigeDark, 10, .01f); k.Cylinder(V(-.3f, .43f, -d / 2), .045f, .015f, Pal.WoodMid, 10, .004f);
            k.Box(V(.14f, .23f, -d / 2), V(.44f, .026f, .26f), Pal.Charcoal, .006f);
            for (int i = 0; i < 4; i++) { k.Push(V(.02f + (i % 2) * .115f + (i / 2) * .04f, .265f + (i / 2) * .046f, -d / 2), 6); k.Box(Vector3.zero, V(.095f, .044f, .19f), Pal.Gold, .012f); k.Pop(); }
            for (int i = 0; i < 2; i++) { k.Push(V(.28f, .265f + i * .045f, -d / 2), -4); k.Box(Vector3.zero, V(.095f, .04f, .18f), Pal.Green, .005f); k.Box(Vector3.zero, V(.098f, .042f, .04f), Pal.Cream, .003f); k.Pop(); }
            // sayma makinesi: üstte bekleyen desteler, önde sayılan ve ışıklı sayı
            k.Box(V(-.02f, y + .09f, -.2f), V(.26f, .17f, .2f), Pal.LightGray, .025f); k.Box(V(-.02f, y + .2f, -.17f), V(.2f, .07f, .1f), Pal.DarkGray, .012f); k.Box(V(-.02f, y + .235f, -.17f), V(.13f, .06f, .055f), Pal.Green, .004f);
            k.Box(V(-.02f, y + .04f, -.33f), V(.2f, .02f, .08f), Pal.DarkGray, .005f); k.Box(V(-.02f, y + .065f, -.33f), V(.14f, .03f, .06f), Pal.Green, .004f);
            k.Box(V(-.02f, y + .125f, -.303f), V(.13f, .05f, .01f), Pal.Black, .003f); k.S = Sub.Glow; for (int i = 0; i < 3; i++) k.Box(V(-.06f + i * .04f, y + .125f, -.31f), V(.018f, .03f, .004f), Pal.GlowGreen, .001f); k.S = old;
            // sayım tepsisi ve içinde bantlı desteler
            k.Box(V(.34f, y + .012f, -.13f), V(.32f, .018f, .22f), Pal.Charcoal, .005f);
            for (int i = 0; i < 9; i++) { k.Push(V(.24f + i % 3 * .1f, y + .034f + i / 3 * .045f, -.13f - i % 2 * .008f), i * 5 % 7 - 3); k.Box(Vector3.zero, V(.085f, .04f, .18f), Pal.Green, .005f); k.Box(Vector3.zero, V(.088f, .043f, .04f), i % 4 == 1 ? Pal.Red : Pal.Cream, .003f); k.Pop(); }
            // bozukluk tepsisi
            k.Box(V(.33f, y + .015f, -.34f), V(.26f, .02f, .12f), Pal.WoodDark, .005f); for (int i = 0; i < 5; i++) k.Cylinder(V(.23f + i * .05f, y + .025f, -.34f), .02f, .02f + i * 3 % 4 * .014f, i % 2 == 0 ? Pal.Gold : Pal.Steel, 10, .003f);
            // defter ve yeşil başlıklı lamba
            k.Push(V(-.3f, y + .018f, -.33f), 8); k.Box(Vector3.zero, V(.2f, .02f, .15f), Pal.RedDark, .004f); k.Box(V(0, .012f, 0), V(.185f, .008f, .135f), Pal.Cream, .002f); k.Rod(V(.03f, .025f, -.03f), V(.08f, .025f, .05f), .006f, Pal.Navy, 5); k.Pop();
            k.Cylinder(V(-.36f, y, -.12f), .06f, .02f, Pal.Gold, 14, .005f); k.Rod(V(-.36f, y, -.12f), V(-.36f, y + .26f, -.12f), .01f, Pal.Gold, 6); k.Box(V(-.36f, y + .28f, -.15f), V(.22f, .06f, .1f), Pal.GreenDark, .028f);
            k.S = Sub.Glow; k.Box(V(-.36f, y + .248f, -.15f), V(.18f, .008f, .07f), Pal.GlowWarm, .003f); k.S = old;
            // tabure
            k.Push(V(.02f, 0, -.44f)); k.Cylinder(Vector3.zero, .12f, .025f, Pal.SteelDark, 14, .006f); k.Cylinder(Vector3.zero, .022f, .44f, Pal.Steel, 10, .004f); k.Cylinder(V(0, .43f, 0), .14f, .06f, Pal.Leather, 16, .02f); k.Pop();
            k.Pop();
        }

        /// Sayım masasının cam yüzeyine dik bakan duvar konsollu kamera (#691, #733). Sol duvara cıvatalı çelik kanal ve konsol koluyla bağlanır.
        public static void OverheadCamera(MeshKit k, Rect table)
        {
            const float baseY = .72f, h = 2.06f, arm = -.24f;
            k.Push(V(table.xMin, 0, table.center.y), 270);
            // duvara sıfır çelik kablo kanalı ve üç duvar bağlantı flanşı
            k.Box(V(0, (baseY + h) / 2, -.016f), V(.07f, h - baseY + .04f, .032f), Pal.SteelDark, .006f);
            foreach (float fy in new[] { .76f, 1.4f, 2.02f }) k.Box(V(0, fy, -.012f), V(.12f, .085f, .024f), Pal.Charcoal, .005f);
            k.Box(V(0, h, -.04f), V(.095f, .075f, .08f), Pal.Charcoal, .008f);
            k.Box(V(0, h, arm / 2), V(.038f, .038f, Abs(arm)), Pal.SteelDark, .006f);
            k.Push(V(0, h - .05f, arm), Quaternion.Euler(82, 0, 0));
            k.Box(V(0, .02f, .06f), V(.12f, .1f, .24f), Pal.White, .018f);
            k.Box(V(0, .08f, .07f), V(.14f, .02f, .28f), Pal.LightGray, .006f);
            k.Box(V(0, .02f, .185f), V(.09f, .08f, .02f), Pal.Black, .006f);
            k.Ellipsoid(V(0, .02f, .195f), V(.032f, .032f, .018f), Pal.MirrorBlue, 12, 8);
            var old = k.S; k.S = Sub.Glow;
            k.Ellipsoid(V(.036f, .046f, .198f), Vector3.one * .012f, Pal.GlowRed, 8, 6);
            k.S = old;
            k.Pop();
            k.Pop();
        }

        /// Köşedeki duvar sütununa cıvatalı güvenlik kamerası, look noktasına bakar (#733).
        public static void SecurityCamera(MeshKit k, Vector2 at, Vector2 look)
        {
            const float h = 1.95f;
            var to = look - at;
            // ince serbest direk yerine köşe duvar sütunu ve kelepçe plakaları
            k.Box(V(at.x, .05f, at.y), V(.12f, .1f, .12f), Pal.SteelDark, .008f);
            k.Box(V(at.x, h / 2, at.y), V(.088f, h, .088f), Pal.Charcoal, .008f);
            foreach (float fy in new[] { .65f, 1.3f, 1.88f }) k.Box(V(at.x, fy, at.y), V(.11f, .06f, .11f), Pal.SteelDark, .006f);
            k.Push(V(at.x, h, at.y), Quaternion.Euler(28, Atan2(to.x, to.y) * Rad2Deg, 0));
            k.Box(V(0, .01f, .04f), V(.05f, .05f, .1f), Pal.SteelDark, .006f);
            k.Box(V(0, .02f, .14f), V(.13f, .12f, .3f), Pal.White, .02f); k.Box(V(0, .09f, .16f), V(.16f, .02f, .36f), Pal.LightGray, .008f); k.Box(V(0, .02f, .295f), V(.1f, .09f, .02f), Pal.Black, .008f);
            k.Ellipsoid(V(0, .02f, .305f), V(.034f, .034f, .02f), Pal.MirrorBlue, 12, 8);
            var old = k.S; k.S = Sub.Glow; k.Ellipsoid(V(.042f, .052f, .308f), Vector3.one * .012f, Pal.GlowRed, 8, 6); k.S = old;
            k.Pop();
        }

        /// VIP odanın kadife koltuğu ve sehpası, sırtı kapı duvarında (#554, #691). a: yerdeki yeri. look: mekân paleti.
        public static void VipSofa(MeshKit k, Rect a, int look = CasinoVenue.Look)
        {
            var p = RoomFixtures.VipLook(look);
            bool side = a.width > 1.2f; // dar odada sehpasız
            float w = side ? a.width - .4f : a.width, d = a.height;
            k.Push(V(a.xMin + w / 2, 0, a.yMax)); // sırtı +z, ön yüz -z odaya bakar
            foreach (int e in new[] { -1, 1 }) foreach (float z in new[] { -.08f, -d + .08f }) k.Cylinder(V(e * (w / 2 - .08f), 0, z), .022f, .1f, p.metal, 10, .004f);
            k.Box(V(0, .2f, -d / 2), V(w, .22f, d - .02f), p.body, .03f);
            int n = w > 1 ? 2 : 1; float sw = (w - .24f) / n;
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * sw;
                k.Box(V(x, .36f, -d / 2 - .04f), V(sw - .015f, .14f, d - .16f), p.fabric, .045f);
                k.Box(V(x, .6f, -.13f), V(sw - .015f, .42f, .15f), p.fabric, .05f);
                for (int b = 0; b < 4; b++) k.Ellipsoid(V(x + (b % 2 - .5f) * sw * .45f, .54f + b / 2 * .15f, -.207f), Vector3.one * .014f, p.metal, 8, 6);
            }
            k.Box(V(0, .6f, -.045f), V(w, .56f, .07f), p.fabricDark, .03f); k.Box(V(0, .885f, -.05f), V(w + .01f, .03f, .09f), p.metal, .01f);
            for (int e = -1; e <= 1; e += 2) { k.Box(V(e * (w / 2 - .06f), .4f, -d / 2), V(.12f, .32f, d - .03f), p.fabricDark, .045f); k.Box(V(e * (w / 2 - .06f), .565f, -d / 2 - .02f), V(.07f, .02f, d - .14f), p.metal, .008f); }
            k.Push(V(-w * .22f, .53f, -.25f), Quaternion.Euler(-18, 0, 12)); k.Box(Vector3.zero, V(.24f, .24f, .08f), p.pillow, .035f); k.Pop();
            k.Pop();
            if (!side) return;
            // sehpa: mermer/siyah cam tabla, iki kadeh ve küllük
            k.Push(V(a.xMax - .18f, 0, a.center.y));
            k.Lathe(new[] { P(0, 0), P(.12f, 0), P(.12f, .02f), P(.03f, .05f), P(.022f, .4f), P(.06f, .45f), P(0, .45f) }, 16, p.metal); k.Cylinder(V(0, .45f, 0), .17f, .03f, p.top, 22, .008f); k.Cylinder(V(0, .445f, 0), .175f, .012f, p.metal, 22, .004f);
            Flute(k, V(-.07f, .48f, .03f)); Flute(k, V(.02f, .48f, .08f)); k.Cylinder(V(.05f, .48f, -.06f), .045f, .02f, Pal.Black, 12, .006f);
            k.Pop();
        }
        /// Şampanya kadehi.
        static void Flute(MeshKit k, Vector3 at)
        {
            k.Push(at); k.Lathe(new[] { P(0, 0), P(.026f, 0), P(.004f, .01f), P(.004f, .06f), P(.02f, .085f), P(.022f, .15f), P(0, .15f) }, 10, (i, _) => i >= 4 ? Pal.Yellow : Pal.MirrorBlue); k.Pop();
        }

        /// VIP odanın servis dolabı: mekân paletiyle boyanır, üstünde buz kovasında şampanya, şişeler ve kadeh tepsisi (#554, #691). a: yerdeki yeri, sırtı kapı duvarında.
        public static void VipDrinks(MeshKit k, Rect a, int look = CasinoVenue.Look)
        {
            var p = RoomFixtures.VipLook(look);
            const float h = .86f; float w = a.width, d = a.height;
            k.Push(V(a.center.x, 0, a.yMax));
            k.Box(V(0, .04f, -d / 2), V(w - .06f, .08f, d - .06f), p.metal, .01f); k.Box(V(0, h / 2 + .02f, -d / 2), V(w, h - .1f, d), p.body, .02f);
            k.Box(V(0, h, -d / 2), V(w + .02f, .04f, d + .02f), p.top, .012f); k.Box(V(0, h - .035f, -d / 2), V(w + .01f, .02f, d + .01f), p.metal, .006f);
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(e * w / 4, h / 2 + .01f, -d - .004f), V(w / 2 - .07f, h - .24f, .016f), p.accent, .006f);
                k.Cylinder(V(e * .035f, h / 2 - .05f, -d - .022f), .009f, .14f, p.metal, 8, .003f);
            }
            // buz kovası ve şampanya
            float y = h + .02f, bx = -w / 2 + .17f;
            k.Push(V(bx, y, -d / 2)); k.Lathe(new[] { P(0, 0), P(.075f, 0), P(.1f, .17f), P(.108f, .18f), P(.095f, .175f), P(.085f, .14f), P(0, .14f) }, 18, (i, _) => i == 5 ? Pal.White : p.metalBright);
            k.Push(V(.02f, .08f, 0), Quaternion.Euler(0, 0, -16)); k.Lathe(new[] { P(0, 0), P(.036f, 0), P(.036f, .14f), P(.014f, .22f), P(.014f, .28f), P(0, .285f) }, 12, (i, _) => i >= 3 ? p.metal : Pal.GreenDark); k.Pop(); k.Pop();
            // şişeler
            for (int i = 0; i < 3; i++) { k.Push(V(-.06f + i * .085f, y, -.13f - i % 2 * .04f)); Pal glass = i == 0 ? Pal.WoodRed : i == 1 ? Pal.GreenDark : Pal.GoldDark; k.Lathe(new[] { P(0, 0), P(.03f, 0), P(.03f, .13f), P(.011f, .18f), P(.011f, .23f), P(0, .235f) }, 12, (j, _) => j >= 4 ? Pal.Black : glass); k.Cylinder(V(0, .045f, 0), .0315f, .055f, Pal.Cream, 12, .001f); k.Pop(); }
            // kadeh tepsisi
            float tx = w / 2 - .2f; k.Cylinder(V(tx, y, -d / 2 - .02f), .14f, .012f, p.tray, 20, .004f); for (int i = 0; i < 4; i++) { float q = i * PI / 2 + .5f; Flute(k, V(tx + Sin(q) * .075f, y + .012f, -d / 2 - .02f + Cos(q) * .075f)); }
            k.Pop();
        }

        /// Gizli girişin sandıkları ve üstündeki fener. a: yerdeki yeri.
        public static void SmugglerCrates(MeshKit k, Rect a)
        {
            k.Push(V(a.center.x, 0, a.center.y), 90);
            Crates(new Shape { k = k, o = new Built(), d = new ItemData { variant = 1 }, B = Pal.WoodMid });
            k.Pop();
            k.Push(V(a.center.x, .82f, a.center.y - .06f));
            k.Cylinder(Vector3.zero, .09f, .03f, Pal.Iron, 14, .006f);
            var old = k.S; k.S = Sub.Glow; k.Ellipsoid(V(0, .12f, 0), V(.06f, .08f, .06f), Pal.GlowWarm, 12, 8); k.S = old;
            for (int i = 0; i < 4; i++) { float q = (i + .5f) * PI / 2; k.Rod(V(Sin(q) * .075f, .02f, Cos(q) * .075f), V(Sin(q) * .075f, .22f, Cos(q) * .075f), .008f, Pal.Iron, 5); }
            k.Cylinder(V(0, .22f, 0), .085f, .035f, Pal.Iron, 14, .01f);
            k.Tube(new[] { V(-.05f, .25f, 0), V(0, .33f, 0), V(.05f, .25f, 0) }, .008f, Pal.Iron, 5);
            k.Pop();
        }

        /// VIP giriş direği ve duvara giden kadife ip (#691). to: ipin bağlandığı yer, direğe göre. look: mekân paleti.
        public static void GoldPost(MeshKit k, Vector2 at, Vector2 to, int look = CasinoVenue.Look)
        {
            var p = RoomFixtures.VipLook(look);
            k.Push(V(at.x, 0, at.y));
            k.Lathe(new[] { P(0, 0), P(.12f, 0), P(.12f, .025f), P(.03f, .06f), P(.024f, .1f), P(.024f, .78f), P(0, .8f) }, 14, p.metal);
            k.Ellipsoid(V(0, .82f, 0), Vector3.one * .045f, p.metal, 10, 8);
            var rope = new Vector3[7];
            for (int i = 0; i < rope.Length; i++) { float t = i / (rope.Length - 1f); rope[i] = V(to.x * t, .74f - .5f * t * (1 - t), to.y * t); }
            k.Tube(rope, .024f, p.fabric, 8);
            k.Pop();
        }

        /// Yerden yükselen ayak üstünde ışıklı küre (#691). look: mekân paleti.
        public static void GlobeLamp(MeshKit k, Vector2 at, int look = CasinoVenue.Look)
        {
            var p = RoomFixtures.VipLook(look);
            k.Push(V(at.x, 0, at.y));
            k.Lathe(new[] { P(0, 0), P(.13f, 0), P(.13f, .03f), P(.05f, .07f), P(.028f, .16f), P(.022f, 1.02f), P(.07f, 1.08f), P(.06f, 1.11f), P(0, 1.11f) }, 16, p.metal);
            var old = k.S; k.S = Sub.Glow; k.Ellipsoid(V(0, 1.21f, 0), Vector3.one * .12f, p.glow, 16, 12); k.S = old;
            k.Pop();
        }

        // ---------- tünelin kapağı ----------
        /// Yerdeki delik ve çerçevesi. Zemin tek düzlemdir: deliğin dibi siyah bir levhadır, inen insan zeminin altında kaybolur. Merkez deliğin ortası.
        public static void HatchHole(MeshKit k, float w, float d)
        {
            k.Box(V(0, .008f, 0), V(w - .08f, .014f, d - .08f), Pal.Black, .002f);
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(e * (w / 2 - .04f), .025f, 0), V(.08f, .05f, d), Pal.WoodBlack, .01f);
                k.Box(V(0, .025f, e * (d / 2 - .04f)), V(w, .05f, .08f), Pal.WoodBlack, .01f);
            }
            // merdivenin ilk basamakları, derine indikçe kararır
            for (int i = 0; i < 3; i++) k.Box(V(0, .018f - i * .001f, d / 2 - .17f - i * .16f), V(w - .22f - i * .05f, .012f, .07f), i == 0 ? Pal.WoodMid : i == 1 ? Pal.WoodDark : Pal.WoodBlack, .003f);
        }
        /// Kapak: menteşesi x = 0'da, sola doğru uzanır.
        public static void HatchLid(MeshKit k, float w, float d)
        {
            const int n = 5;
            for (int i = 0; i < n; i++) k.Box(V(-(i + .5f) * w / n, .02f, 0), V(w / n - .012f, .035f, d), i % 2 == 0 ? Pal.WoodMid : Pal.WoodDark, .008f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(-w / 2, .045f, e * d * .32f), V(w - .06f, .02f, .09f), Pal.Iron, .006f);
            var ring = new Vector3[13];
            for (int i = 0; i < ring.Length; i++) { float q = i * 2 * PI / 12; ring[i] = V(-w + .16f + Sin(q) * .06f, .06f, Cos(q) * .06f); }
            k.Tube(ring, .012f, Pal.Iron, 6, false);
        }

        // ---------- tabelalar ----------
        static void SlotSign(MeshKit k) => NeonSign(k, "neon1", Pal.WallMagenta);
        static void VipSign(MeshKit k) => NeonSign(k, "neon2", Pal.Gold);
        static void NeonSign(MeshKit k, string print, Pal edge)
        {
            Board(k, .92f, .48f, Pal.Black, edge);
            k.Print(print, V(0, 0, -.0475f), V(.86f, 0, 0), V(0, .42f, 0), Vector3.back, Sub.Screen);
        }
        /// Asma kilit.
        static void VaultSign(MeshKit k)
        {
            Board(k, .5f, .48f, Pal.Charcoal, Pal.Steel);
            k.Box(V(0, -.06f, -.055f), V(.24f, .19f, .03f), Pal.Gold, .02f);
            k.Tube(new[] { V(-.075f, .03f, -.055f), V(-.075f, .1f, -.055f), V(-.045f, .15f, -.055f), V(0, .165f, -.055f), V(.045f, .15f, -.055f), V(.075f, .1f, -.055f), V(.075f, .03f, -.055f) }, .02f, Pal.Zinc, 8);
            Facing(k, 0, -.045f, -.07f); k.Cylinder(Vector3.zero, .026f, .01f, Pal.Black, 12, .003f); k.Pop();
            k.Box(V(0, -.085f, -.074f), V(.02f, .06f, .01f), Pal.Black, .003f);
        }

        /// Mikrofon ve çevresinde yanan ampuller.
        static void StageSign(MeshKit k)
        {
            const float w = .78f, h = .52f;
            Board(k, w, h, Pal.RedDark, Pal.Gold);
            k.Rod(V(.075f, -.15f, -.075f), V(-.03f, .035f, -.075f), .026f, Pal.Gold, 10);
            k.Ellipsoid(V(-.055f, .085f, -.08f), V(.075f, .085f, .05f), Pal.Steel, 14, 10);
            k.Tube(new[] { V(-.115f, .045f, -.08f), V(-.055f, .035f, -.125f), V(.005f, .075f, -.08f) }, .01f, Pal.Gold, 6);
            var s = k.S;
            k.S = Sub.Glow;
            for (int i = 0; i < 7; i++) foreach (int e in new[] { -1, 1 }) k.Ellipsoid(V(Lerp(-w / 2 + .05f, w / 2 - .05f, i / 6f), e * (h / 2 - .045f), -.052f), Vector3.one * .02f, Pal.GlowWarm, 8, 6);
            foreach (float y in new[] { -.1f, 0, .1f }) foreach (int e in new[] { -1, 1 }) k.Ellipsoid(V(e * (w / 2 - .05f), y, -.052f), Vector3.one * .02f, Pal.GlowWarm, 8, 6);
            k.S = s;
        }

        // ---------- kulübün ön yüzü ----------
        /// Kapının üstündeki ışıklı saçak ve iki yanındaki sütunlar. Kapı duvarının ekseninde: z dışarı, t duvarın kalınlığı.
        /// Saçak kısadır: uzun olsaydı girişin arkasındaki masaları örterdi.
        public static void ClubFront(MeshKit k, float t)
        {
            const float w = 2.7f, y0 = 2.36f, h = .4f, d = .46f;
            float z = t + d / 2 + .02f;
            k.Box(V(0, y0 + h / 2, z), V(w, h, d), Pal.Black, .03f);
            k.Box(V(0, y0 + h + .02f, z), V(w + .1f, .05f, d + .1f), Pal.Gold, .015f);
            k.Box(V(0, y0 + h + .04f, z), V(w, .04f, d), Pal.Charcoal, .01f);
            k.Box(V(0, y0 - .015f, z), V(w + .06f, .05f, d + .06f), Pal.Gold, .012f);
            for (int e = -1; e <= 1; e += 2)
            {
                k.Push(V(e * (w / 2 - .22f), y0 + h / 2, z + d / 2 + .012f), Quaternion.Euler(0, 180, 0) * Quaternion.Euler(-90, 0, 0));
                Suit(k, e < 0 ? 1 : 0, Pal.Red);
                k.Pop();
                float x = e * (World.DoorWidth / 2 + .27f);
                k.Box(V(x, .06f, z), V(.3f, .12f, .3f), Pal.Gold, .015f);
                k.Box(V(x, y0 / 2, z), V(.2f, y0, .2f), Pal.Charcoal, .02f);
            }
            var old = k.S; k.S = Sub.Glow;
            for (int i = 0; i < 14; i++) k.Ellipsoid(V((i - 6.5f) * w / 14, y0 - .055f, z + d / 2 - .02f), Vector3.one * .032f, i % 2 == 0 ? Pal.GlowWarm : Pal.GlowWhite, 8, 6);
            if (Branding.Current is { sign: not "" } named) FrontName(k, V(0, y0 + .18f, z + d / 2 + .025f), 1.95f, .2f, named);
            else for (int i = 0; i < club.Length; i++)
                foreach (var line in club[i])
                    k.Tube(System.Array.ConvertAll(line, p => V(-((i - 1.5f) * .36f + (p.x - .5f) * .23f), y0 + .07f + p.y * .26f, z + d / 2 + .025f)), .021f, Pal.GlowPink, 6);
            k.S = old;
        }
        /// "CLUB" yazısının neon boruları, harf başına bir ya da iki çizgi; 0-1 arası kutuda.
        static readonly Vector2[][][] club =
        {
            new[] { new Vector2[] { new(1, .9f), new(.75f, 1), new(.25f, 1), new(0, .75f), new(0, .25f), new(.25f, 0), new(.75f, 0), new(1, .1f) } },
            new[] { new Vector2[] { new(0, 1), new(0, 0), new(.95f, 0) } },
            new[] { new Vector2[] { new(0, 1), new(0, .25f), new(.25f, 0), new(.75f, 0), new(1, .25f), new(1, 1) } },
            new[] { new Vector2[] { new(.7f, .52f), new(0, .52f), new(0, 1), new(.7f, 1), new(.95f, .87f), new(.95f, .65f), new(.7f, .52f), new(1, .36f), new(1, .14f), new(.75f, 0), new(0, 0), new(0, .52f) } },
        };
        /// Sütunların ve saçağın neonu, kulübün öbür borularıyla birlikte yanar.
        public static void ClubFrontNeon(MeshKit k, float t)
        {
            float z = t + .37f;
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * (World.DoorWidth / 2 + .27f);
                k.Rod(V(x, .2f, z), V(x, 2.26f, z), .022f, Pal.GlowPink, 8);
                k.Rod(V(x + e * .115f, .2f, z - .12f), V(x + e * .115f, 2.26f, z - .12f), .016f, Pal.GlowPurple, 6);
            }
            k.Tube(new[] { V(-1.39f, 2.44f, z + .16f), V(-1.39f, 2.7f, z + .16f), V(1.39f, 2.7f, z + .16f), V(1.39f, 2.44f, z + .16f) }, .018f, Pal.GlowPurple, 6);
        }

        // ---------- otelin ön yüzü ----------
        /// Kapının üstünde altın saçaklı kırmızı tente, varsayılan "CASINO" yazısı ve ampuller, iki yanda fildişi sütunlar. Eksenler ClubFront ile aynı.
        public static void HotelFront(MeshKit k, float t)
        {
            const float w = 2.7f, y0 = 2.36f, h = .44f, d = .46f;
            float z = t + d / 2 + .02f;
            k.Box(V(0, y0 + h / 2, z), V(w, h, d), Pal.WallVelvet, .03f);
            k.Box(V(0, y0 + h + .025f, z), V(w + .14f, .06f, d + .14f), Pal.Gold, .015f);
            k.Box(V(0, y0 + h + .09f, z), V(w * .5f, .08f, d * .8f), Pal.Gold, .03f);
            k.Ellipsoid(V(0, y0 + h + .18f, z), V(.09f, .09f, .09f), Pal.Gold, 12, 8);
            k.Box(V(0, y0 - .015f, z), V(w + .08f, .05f, d + .08f), Pal.Gold, .012f);
            int teeth = 11; // tentenin dilimli eteği
            for (int i = 0; i < teeth; i++) k.Ellipsoid(V((i - (teeth - 1) / 2f) * w / teeth, y0 - .05f, z + d / 2 + .02f), V(w / teeth / 2, .07f, .02f), i % 2 == 0 ? Pal.Red : Pal.Cream, 10, 6);
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * (World.DoorWidth / 2 + .27f);
                k.Box(V(x, .08f, z), V(.3f, .16f, .3f), Pal.Gold, .015f);
                k.Cylinder(V(x, .14f, z), .1f, y0 - .28f, Pal.Cream, 14, .01f);
                k.Box(V(x, y0 - .1f, z), V(.3f, .14f, .3f), Pal.Gold, .03f);
            }
            var old = k.S; k.S = Sub.Glow;
            for (int i = 0; i < 12; i++) k.Ellipsoid(V((i - 5.5f) * w / 12, y0 + h - .045f, z + d / 2 + .02f), Vector3.one * .028f, Pal.GlowWarm, 8, 6);
            CasinoFrontSign(k, V(0, y0 + .2f, z + d / 2 + .025f), 2.5f, .24f);
            k.S = old;
        }
        /// Otelin çatısındaki büyük yazı. at: yazının alt ortası, high: harflerin boyu. -z'den bakana düz okunur.
        internal static void HotelLetters(MeshKit k, Vector3 at, float high, float r)
        {
            for (int i = 0; i < hotel.Length; i++)
                foreach (var line in hotel[i])
                    k.Tube(System.Array.ConvertAll(line, p => at + V(((i - 2) * .95f + (p.x - .5f) * .6f) * high, p.y * high, 0)), r, Pal.GlowRed, 6);
        }
        /// "HOTEL" harfleri, "CLUB" ile aynı kutuda.
        static readonly Vector2[][][] hotel =
        {
            new[] { new Vector2[] { new(0, 0), new(0, 1) }, new Vector2[] { new(1, 0), new(1, 1) }, new Vector2[] { new(0, .5f), new(1, .5f) } },
            new[] { new Vector2[] { new(.25f, 0), new(.75f, 0), new(1, .25f), new(1, .75f), new(.75f, 1), new(.25f, 1), new(0, .75f), new(0, .25f), new(.25f, 0) } },
            new[] { new Vector2[] { new(0, 1), new(1, 1) }, new Vector2[] { new(.5f, 1), new(.5f, 0) } },
            new[] { new Vector2[] { new(.95f, 1), new(0, 1), new(0, 0), new(.95f, 0) }, new Vector2[] { new(0, .52f), new(.75f, .52f) } },
            new[] { new Vector2[] { new(0, 1), new(0, 0), new(.95f, 0) } },
        };
    }
}
