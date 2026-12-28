using UnityEngine;
using static UnityEngine.Mathf;
using Tea = Casino.Tycoon.TeaService;

namespace Casino
{
    public static partial class Shapes
    {
        static void StoneTop(MeshKit k, float width, float depth, float top, float z, bool pale = false)
        {
            k.Box(V(0, top - .025f, z), V(width, .05f, depth), pale ? Pal.Cream : Pal.Black, .014f);
            // Mermerin ön kenarındaki damarlar.
            for (float x = -.41f * width; x < width * .45f; x += .63f)
            {
                float f = z - depth / 2;
                k.Tube(new[] { V(x, top - .036f, f), V(x + .05f, top - .024f, f),
                    V(x + .08f, top - .026f, f), V(x + .12f, top - .014f, f) },
                    .0025f, pale ? Pal.Beige : Pal.DarkGray, 3, false);
            }
        }

        static void NewBar(Shape s)
        {
            var k = s.k;
            float L = s.L, half = L / 2;
            k.Box(V(0, .565f, -.045f), V(L - .08f, .93f, .17f), s.B, .022f);
            for (int e = -1; e <= 1; e += 2)
                k.Box(V(e * (half - .076f), .565f, .18f), V(.07f, .93f, .31f), s.B);
            k.Box(V(0, .41f, .222f), V(L - .2f, .03f, .388f), Pal.Steel, 0);
            for (int i = 0; i < 6; i++) Goblet(k, V(-L * .25f + (i - 2.5f) * .085f, .425f, .383f));
            k.Box(V(0, .05f, .1f), V(L - .04f, .1f, .54f), Pal.WoodBlack);
            StoneTop(k, L, .66f, BarTop, .06f);
            k.Rod(V(-half + .04f, BarTop - .015f, -.264f), V(half - .04f, BarTop - .015f, -.264f), .034f, Pal.LeatherDark, 10);
            k.Rod(V(-half + .05f, .3f, -.245f), V(half - .05f, .3f, -.245f), .019f, Pal.Gold);

            int panels = Min(FloorToInt((L - .14f) / .44f), RoundToInt((L - .14f) / .51f));
            float pitch = (L - .14f) / panels;
            for (int i = 0; i <= panels; i++)
            {
                float x = (i - panels / 2f) * pitch;
                k.Box(V(x, .58f, -.15f), V(.024f, .84f, .04f), Pal.Gold, 0);
                if (i % 2 == 0 || i == panels)
                    k.Rod(V(x, .25f, -.16f), V(x, .3f, -.245f), .012f, Pal.Gold, 5);
                if (i == panels) break;
                x += pitch / 2;
                k.Box(V(x, .58f, -.155f), V(pitch - .04f, .76f, .057f), s.A, .026f);
                for (int j = -2; j <= 2; j++)
                    for (int a = -Abs(j % 2); a <= Abs(j % 2); a += 2)
                        k.Ellipsoid(V(x + a * pitch * .26f, .58f + j * .117f, -.184f),
                            V(.013f, .013f, .008f), Pal.Gold, 4, 2);
                for (int e = -1; e <= 1; e += 2)
                    k.Tube(new[] { V(x, .346f, -.184f), V(x + e * pitch * .26f, .463f, -.184f),
                        V(x, .58f, -.184f), V(x + e * pitch * .26f, .697f, -.184f), V(x, .814f, -.184f) },
                        .003f, Pal.LeatherDark, 3, false);
            }

            int n = s.SeatCount(FloorToInt(L / .72f), Max(1, FloorToInt(L / .5f)));
            for (int i = 0; i < n; i++)
            {
                var at = V((i - (n - 1) / 2f) * L / n, 0, -.52f);
                BarChair(k, at, s.A, n > 10 ? 8 : 12);
                s.Seat(at, 0, BarSeat + .01f, SeatKind.Bar);
                k.Box(V(at.x, BarTop + .003f, -.12f), V(.095f, .006f, .095f), Pal.GoldDark, 0);
            }
            if (HasBeerTaps) BeerTaps(k, L, BarTop);
            else k.Box(V(.22f, BarTop + .005f, .27f), V(.36f, .01f, .14f), Pal.Charcoal, .004f);
            for (int i = 0; i < 3; i++)
                Bottle(k, -half + .14f + i * .11f, BarTop, .18f, i == 0 ? Pal.GreenDark : i == 1 ? Pal.Orange : Pal.RedDark, 1, i + 1);
            for (int i = 0; i < 2; i++) Goblet(k, half - .12f - i * .085f, BarTop, .12f);
            k.Push(V(-half + .2f, BarTop, -.012f));
            k.Lathe(new[] { P(0, 0), P(.05f, 0), P(.058f, .1f), P(.043f, .155f), P(.054f, .19f), P(.046f, .19f), P(0, .13f) }, 10, Pal.Steel);
            k.Tube(new[] { V(-.045f, .14f, 0), V(-.09f, .135f, 0), V(-.09f, .06f, 0), V(-.05f, .045f, 0) }, .009f, Pal.Steel, 5);
            k.Pop();
            s.Seat(V(0, 0, .72f), 180, 0, SeatKind.Bartender);
            s.Foot(L, 1.75f, 0, .1f);
            s.o.height = BarTop + .23f;
        }

        // En uzun barda on altı tabure var. Ayak ve minder tek profilden çıkar.
        static void BarChair(MeshKit k, Vector3 at, Pal cloth, int seg)
        {
            k.Push(at);
            k.Lathe(new[] { P(0, 0), P(.17f, 0), P(.15f, .035f), P(.03f, .065f), P(.03f, BarSeat - .09f),
                P(.17f, BarSeat - .07f), P(.195f, BarSeat - .035f), P(.17f, BarSeat + .01f), P(0, BarSeat + .015f) },
                seg, (i, _) => i < 5 ? Pal.Gold : cloth);
            for (int e = -1; e <= 1; e += 2)
                k.Rod(V(e * .11f, BarSeat - .04f, -.134f), V(e * .12f, BarSeat + .16f, -.2f), .014f, Pal.Gold, 3);
            k.Box(V(0, BarSeat + .24f, -.2f), V(.34f, .2f, .06f), cloth, 0);
            Ring(k, V(0, .3f, 0), .13f, .13f, .012f, Pal.Gold, 8, 3);
            k.Rod(V(-.13f, .3f, 0), V(.13f, .3f, 0), .008f, Pal.Gold, 3);
            k.Pop();
        }

        static void NewTeaStove(Shape s)
        {
            var k = s.k;
            float L = s.L, w = L / 3;
            const float top = Tea.CounterTop;
            k.Box(V(0, .04f, -.25f), V(L, .08f, .46f), Pal.WoodBlack);
            k.Box(V(0, .435f, -.245f), V(L, .72f, .44f), s.B);
            for (int i = -1; i <= 1; i++)
            {
                k.Box(V(i * w, .435f, -.477f), V(w - .035f, .66f, .025f), Palette.Grain(s.B), .01f);
                k.Box(V(i * w, .435f, -.493f), V(w - .125f, .56f, .015f), s.B, .007f);
                k.Ellipsoid(V(i * w + w / 2 - .093f, .54f, -.506f), Vector3.one * .016f, Pal.Gold, 8, 4);
            }
            StoneTop(k, L + .06f, .52f, top, -.25f, true);
            k.Push(Tea.SamovarAt(L));
            k.Box(V(0, .015f, 0), V(.23f, .03f, .23f), Pal.GoldDark, .012f);
            k.Lathe(new[] { P(.078f, .03f), P(.055f, .065f), P(.092f, .102f), P(.135f, .17f),
                P(.144f, .27f), P(.126f, .34f), P(.085f, .385f), P(.104f, .412f),
                P(.056f, .44f), P(.056f, .478f), P(0, .478f) }, 18, Pal.Gold);
            Ring(k, V(0, .17f, 0), .135f, .135f, .006f, Pal.GoldDark, 18);
            Ring(k, V(0, .34f, 0), .126f, .126f, .006f, Pal.GoldDark, 18);
            for (int e = -1; e <= 1; e += 2)
                k.Tube(new[] { V(e * .13f, .31f, 0), V(e * .185f, .32f, 0),
                    V(e * .185f, .235f, 0), V(e * .14f, .22f, 0) }, .01f, Pal.GoldDark, 7);
            k.Tube(new[] { V(0, .18f, -.13f), V(0, .18f, -.217f), V(0, .14f, -.23f) }, .012f, Pal.GoldDark);
            k.Box(V(0, .198f, -.19f), V(.072f, .02f, .015f), Pal.Gold, .005f);
            CounterPot(k, V(0, .478f, 0), Pal.White);
            k.Pop();

            k.Push(Tea.TrayAt(L));
            k.Lathe(new[] { P(0, 0), P(.16f, 0), P(.17f, .021f), P(.162f, .021f),
                P(.153f, .008f), P(0, .008f) }, 20, Pal.Steel);
            k.Lathe(new[] { P(.03f, .008f), P(.046f, .046f), P(.04f, .046f), P(0, .034f) }, 12, Pal.Porcelain);
            for (int i = 0; i < 4; i++)
                k.Box(V(i % 2 * .025f - .0125f, .048f, i / 2 * .025f - .0125f), Vector3.one * .023f, Pal.White, .002f);
            k.Pop();
            for (int i = 0; i < Tea.TrayCapacity; i++)
                TeaGlass(s.Part(Tea.CupPart(i), Tea.CupAt(L, i)), 0, 0, 0);
            var sink = Tea.SinkAt(L);
            Sink(k, sink.x, sink.y, sink.z, -.51f);
            TeaShelf(k, L, s.B);
            s.Seat(V(0, 0, .16f), 180, 0, SeatKind.Bartender);
            s.Foot(L + .06f, 1.05f, 0, .02f);
            s.o.height = 1.95f;
        }

        static void CounterPot(MeshKit k, Vector3 at, Pal enamel)
        {
            k.Push(at);
            k.Lathe(new[] { P(0, 0), P(.054f, 0), P(.082f, .026f), P(.091f, .063f),
                P(.081f, .103f), P(.059f, .132f), P(.062f, .14f), P(0, .14f) }, 16, enamel);
            k.Lathe(new[] { P(.065f, .14f), P(.064f, .147f), P(.045f, .157f), P(0, .162f) }, 16, enamel);
            k.Ellipsoid(V(0, .173f, 0), Vector3.one * .016f, enamel == Pal.Blue ? Pal.Black : Pal.Red, 9, 5);
            k.Tube(new[] { V(.075f, .046f, 0), V(.115f, .065f, 0), V(.135f, .093f, 0),
                V(.148f, .134f, 0), V(.17f, .15f, 0) }, .016f, enamel);
            k.Tube(new[] { V(-.068f, .115f, 0), V(-.116f, .126f, 0), V(-.145f, .112f, 0),
                V(-.15f, .081f, 0), V(-.127f, .046f, 0), V(-.08f, .035f, 0) }, .011f, Pal.Black);
            k.Pop();
        }

        static void TeaShelf(MeshKit k, float L, Pal wood)
        {
            // Fayans arka panoda kalır, ocakçı ile tepsi arasına girmez.
            k.Box(V(0, .95f, .5f), V(L, 1.9f, .06f), wood);
            k.Box(V(0, 1.2f, .46f), V(L - .04f, .8f, .02f), Pal.Teal, .004f);
            int cols = RoundToInt(L / .16f);
            for (int i = 1; i < cols; i++)
                k.Box(V((i / (float)cols - .5f) * (L - .04f), 1.2f, .448f), V(.006f, .8f, .005f), Pal.Cream, 0);
            for (int i = 1; i < 5; i++)
                k.Box(V(0, .8f + i * .16f, .446f), V(L - .04f, .006f, .005f), Pal.Cream, 0);
            for (int r = 0; r < 2; r++)
            {
                float y = 1.02f + r * .34f;
                k.Box(V(0, y, .36f), V(L - .06f, .03f, .2f), wood, .006f);
                for (int e = -1; e <= 1; e += 2)
                {
                    float x = e * (L / 2 - .18f);
                    k.Rod(V(x, y - .16f, .45f), V(x, y - .015f, .28f), .011f, Pal.Zinc, 6);
                    TeaBoxes(k, e * (L / 2 - .19f), y + .015f, .35f, r == 0 ? Pal.Red : Pal.Teal, Pal.Yellow, Pal.GreenDark);
                }
            }
            float sw = Min(L - .1f, 1.3f);
            k.Box(V(0, 1.78f, .45f), V(sw + .05f, sw / 4 + .05f, .05f), Pal.WoodDark);
            k.Print("cay", V(0, 1.78f, .422f), V(sw, 0, 0), V(0, sw / 4, 0), Vector3.back);
        }

        const float CashierTop = .885f;

        static void CashTray(MeshKit k, float x)
        {
            const float y = PersonBody.DeskTop, h = y - CashierTop;
            k.Box(V(x, y - h / 2, .04f), V(.36f, h, .32f), Pal.Steel, .006f);
            for (int e = -1; e <= 1; e += 2)
                k.Box(V(x + e * .175f, y + .008f, .04f), V(.01f, .016f, .32f), Pal.Steel, 0);
        }

        static void GoldOutline(MeshKit k, Vector3 c, float w, float h)
        {
            var a = V(w / 2, 0, 0);
            var b = V(0, h / 2, 0);
            k.Tube(new[] { c - a - b, c + a - b, c + a + b, c - a + b, c - a - b }, .006f, Pal.Gold, 4, false);
        }

        static void NewCashier(Shape s)
        {
            var k = s.k;
            float L = s.L;
            const float top = CashierTop, rail = 1.52f;
            k.Box(V(0, .47f, 0), V(L, .73f, .3f), s.B, .018f);
            k.Box(V(0, .06f, 0), V(L + .03f, .12f, .34f), Pal.WoodBlack);
            StoneTop(k, L + .06f, .46f, top, -.04f);
            int panels = RoundToInt(L / .56f);
            float pitch = L / panels;
            for (int i = 0; i < panels; i++)
            {
                float x = (i - (panels - 1) / 2f) * pitch;
                k.Box(V(x, .47f, -.16f), V(pitch - .06f, .61f, .024f), Palette.Grain(s.B), .01f);
                k.Box(V(x, .47f, -.18f), V(pitch - .15f, .52f, .016f), s.B, .007f);
                GoldOutline(k, V(x, .47f, -.19f), pitch - .22f, .44f);
            }
            CashierSides(s, .84f, top, rail);
            k.Rod(V(-L / 2, rail, 0), V(L / 2, rail, 0), .024f, Pal.Gold);
            k.Rod(V(-L / 2, 1.26f, 0), V(L / 2, 1.26f, 0), .009f, Pal.Gold, 5);
            k.S = Sub.Glass;
            k.Box(V(0, 1.36f, -.028f), V(L - .08f, .3f, .006f), Pal.GlassClear, 0);
            k.S = Sub.Palette;

            int windows = Max(1, RoundToInt(L / 1.4f));
            float width = L / windows;
            for (int i = 0; i < windows; i++)
            {
                float x = (i - (windows - 1) / 2f) * L / windows;
                if (i > 0) k.Rod(V(x - width / 2, top, 0), V(x - width / 2, rail, 0), .031f, Pal.Gold);
                CashWindow(k, x, width);
                TellerDesk(k, x, top, true);
                s.Seat(V(x, 0, .42f), 180, 0, SeatKind.Cashier);
                s.Seat(V(x, 0, -.6f), 0, 0, SeatKind.Stand);
            }

            k.Box(V(0, 1.69f, 0), V(L + .06f, .3f, .06f), Pal.WoodRed, .018f);
            for (int e = -1; e <= 1; e += 2)
            {
                GoldOutline(k, V(0, 1.69f, e * .033f), L - .025f, .26f);
                k.Print("cashier", V(0, 1.69f, e * .033f), V(-e * .94f, 0, 0), V(0, .24f, 0), Vector3.forward * e);
                k.S = Sub.Glow;
                for (int i = 0; i < 3; i++)
                    k.Ellipsoid(V(e * (.55f + i * .075f), 1.69f, -.034f), Vector3.one * .023f, Pal.GlowWarm, 6, 3);
                k.S = Sub.Palette;
            }
        }

        static void CashWindow(MeshKit k, float x, float width)
        {
            k.Push(V(x, CashierTop, 0));
            // Çubuklar kemerin üstünde biter, para kabının önü açık kalır.
            float Arch(float dx) => .065f + .22f * Sqrt(Max(0, 1 - dx * dx / .0625f));
            var arc = new Vector3[13];
            arc[0] = V(-.25f, 0, 0);
            arc[12] = V(.25f, 0, 0);
            for (int i = 0; i <= 10; i++)
            {
                float dx = -.25f * Cos(i * PI / 10);
                arc[i + 1] = V(dx, Arch(dx), 0);
            }
            k.Tube(arc, .014f, Pal.Gold, 5, false);
            int count = RoundToInt(width / .095f);
            for (int i = 1; i < count; i++)
            {
                float dx = width * (i / (float)count - .5f);
                if (Abs(Abs(dx) - .25f) < .02f) continue;
                k.Tube(new[] { V(dx, Abs(dx) < .25f ? Arch(dx) - .005f : 0, 0), V(dx, .635f, 0) }, .0075f, Pal.Gold, 4, false);
            }
            for (int e = -1; e <= 1; e += 2)
            {
                k.Rod(V(e * .25f, .016f, 0), V(e * width / 2, .016f, 0), .013f, Pal.Gold, 5);
                k.Push(V(e * width * .25f, .415f, 0), Quaternion.Euler(90, 0, 0));
                Ring(k, Vector3.zero, .04f, .04f, .006f, Pal.Gold, 8, 3);
                k.Pop();
            }
            for (int i = 0; i < 2; i++)
            {
                k.Push(V(.12f + .07f * i, 0, -.19f));
                float h = i == 0 ? .078f : .052f;
                Pal colour = HouseChip(i == 0 ? Pal.Red : Pal.Blue);
                k.Lathe(new[] { P(.032f, 0), P(.032f, .026f), P(.032f, .039f), P(.032f, h), P(0, h) },
                    8, (j, _) => j == 1 ? Pal.White : colour);
                // Küçük fişte amblemin yalnız üst yüzü görünür.
                var mark = Emblem.Of(Tycoon.Branding.Current.emblem);
                foreach (var outline in mark.flats)
                    k.Loft(System.Array.ConvertAll(outline, p => p * .021f), new[] { P(0, h + .002f) }, Pal.White);
                foreach (var dot in mark.dots)
                {
                    k.Push(V(dot.x * .021f, h + .002f, dot.y * .021f));
                    k.Lathe(new[] { P(dot.z * .021f, 0), P(0, 0) }, 8, Pal.White);
                    k.Pop();
                }
                k.Pop();
            }
            k.Box(V(-.32f, .025f, -.14f), V(.16f, .05f, .08f), Pal.Green, 0);
            k.Box(V(-.32f, .027f, -.14f), V(.027f, .054f, .086f), Pal.Cream, 0);
            k.Pop();
        }

        static void NewSafe(Shape s)
        {
            var k = s.k;
            const float mid = .64f, face = -.315f;
            for (int e = -1; e <= 1; e += 2)
            {
                for (int f = -1; f <= 1; f += 2)
                    k.Box(V(e * .31f, .045f, .04f + f * .24f), V(.13f, .09f, .13f), Pal.Charcoal);
            }
            k.Box(V(0, mid, .04f), V(.82f, 1.12f, .66f), s.A, .04f);
            k.Box(V(0, mid, -.295f), V(.7f, .99f, .018f), Pal.Black, .008f);
            k.Box(V(0, mid, -.308f), V(.64f, .93f, .014f), s.A, .006f);
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(e * .365f, mid, -.309f), V(.08f, 1.045f, .074f), s.A, .018f);
                k.Box(V(0, mid + e * .515f, -.306f), V(.68f, .09f, .078f), s.A, .016f);
                float y = mid + e * .305f;
                k.Box(V(-.307f, y, -.334f), V(.114f, .086f, .045f), Pal.SteelDark, .009f);
                k.Cylinder(V(-.36f, y - .088f, -.35f), .03f, .176f, Pal.Steel, 12);
            }
            GoldOutline(k, V(0, mid, face - .003f), .55f, .84f);
            SafeDial(k, mid, face + .1f, Pal.Steel);
            k.Push(V(.03f, mid - .075f, face), Quaternion.Euler(-90, 0, 0));
            k.Lathe(new[] { P(.07f, 0), P(.07f, .02f), P(.037f, .032f), P(.037f, .09f), P(0, .095f) }, 16, Pal.Gold);
            Ring(k, V(0, .073f, 0), .15f, .15f, .014f, Pal.Gold, 24, 6);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 2 * PI / 5;
                var end = V(.19f * Sin(a), .073f, .19f * Cos(a));
                k.Rod(V(0, .073f, 0), end, .011f, Pal.Gold, 7);
                k.Ellipsoid(end, Vector3.one * .021f, Pal.Gold, 8, 5);
            }
            k.Pop();
            s.Foot(.84f, .78f, 0, -.02f);
            s.o.height = 1.2f;
        }

        static void NewSoba(Shape s)
        {
            var k = s.k;
            k.Box(V(0, .01f, -.03f), V(.62f, .02f, .62f), Pal.Zinc, .006f);
            for (int i = 0; i < 4; i++)
            {
                float a = .3f + i * PI / 2;
                k.Rod(V(.2f * Sin(a), .02f, .2f * Cos(a)), V(.15f * Sin(a), .15f, .15f * Cos(a)), .018f, Pal.Iron, 7);
            }
            k.Lathe(new[] { P(0, .14f), P(.19f, .14f), P(.218f, .18f), P(.195f, .24f),
                P(.2f, .48f), P(.195f, .77f), P(.225f, .845f), P(.215f, .88f), P(0, .88f) }, 24, s.A);
            for (int i = 0; i < 3; i++)
                Ring(k, V(0, .265f + i * .24f, 0), .2f, .2f, .013f, Pal.Iron, 24, 5);
            for (int i = 0; i < 2; i++)
            {
                float y = .385f + i * .24f;
                k.Box(V(0, y, -.203f), V(.19f, .16f, .05f), Pal.Iron);
                k.S = Sub.Glow;
                for (int j = 0; j < 4; j++)
                    k.Box(V(0, y - .039f + .026f * j, -.23f), V(.128f, .009f, .006f), Pal.Orange, .002f);
                k.S = Sub.Palette;
                k.Tube(new[] { V(.079f, y - .03f, -.222f), V(.079f, y, -.254f), V(.079f, y + .03f, -.222f) }, .008f, Pal.Gold, 6);
            }
            k.Tube(new[] { V(0, .88f, .02f), V(0, 2.2f, .02f), V(0, 2.29f, .055f),
                V(0, 2.33f, .15f), V(0, 2.33f, .42f) }, .058f, Pal.Iron, 16);
            for (int i = 0; i < 2; i++) k.Cylinder(V(0, 1.25f + .55f * i, .02f), .065f, .035f, Pal.Charcoal, 16);
            CounterPot(k, V(.01f, .88f, -.145f), Pal.Blue);
            k.Push(V(-.222f, .02f, -.226f));
            k.Lathe(new[] { P(0, 0), P(.065f, 0), P(.087f, .18f), P(.08f, .18f), P(.076f, .145f), P(0, .145f) }, 14, Pal.Steel);
            for (int i = 0; i < 7; i++)
            {
                float a = i * PI / 3, r = i == 6 ? 0 : .048f;
                k.Ellipsoid(V(r * Sin(a), .161f + .009f * (i % 3), r * Cos(a)), V(.03f, .027f, .03f), Pal.Black, 6, 4);
            }
            k.Pop();
            s.Light(V(0, .5f, -.5f), Pal.GlowRed, 1.7f, .7f);
            s.Foot(.62f, .72f, 0, .05f);
            s.o.nav = new() { new Rect(-.31f, -.34f, .62f, .75f) };
            s.o.height = 2.4f;
        }
    }
}
