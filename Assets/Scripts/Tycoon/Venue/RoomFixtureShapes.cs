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
            float w = a.height, t = a.width;
            PushLeaf(k, a);
            k.Box(V(0, .95f, 0), V(w, 1.88f, t * .7f), Pal.SteelDark, .03f);
            k.Box(V(0, .95f, -t * .36f), V(w - .14f, 1.7f, .03f), Pal.Steel, .012f);
            Facing(k, 0, 1.02f, -t * .4f);
            k.Lathe(new[] { P(0, 0), P(.36f, 0), P(.36f, .03f), P(.33f, .05f), P(.24f, .05f), P(.22f, .035f), P(0, .035f) }, 28, (i, _) => i < 4 ? Pal.SteelDark : Pal.Zinc);
            for (int i = 0; i < 8; i++) { float q = (i + .5f) * PI / 4; k.Cylinder(V(Sin(q) * .29f, .045f, Cos(q) * .29f), .022f, .02f, Pal.Gold, 8, .004f); }
            var ring = new Vector3[25];
            for (int i = 0; i < ring.Length; i++) { float q = i * 2 * PI / 24; ring[i] = V(Sin(q) * .17f, .12f, Cos(q) * .17f); }
            k.Tube(ring, .018f, Pal.Gold, 6, false);
            for (int i = 0; i < 3; i++) { float q = i * PI / 3; var d = V(Sin(q) * .17f, 0, Cos(q) * .17f); k.Rod(V(0, .12f, 0) - d, V(0, .12f, 0) + d, .013f, Pal.Gold, 6); }
            k.Cylinder(V(0, .04f, 0), .035f, .1f, Pal.Gold, 12, .008f);
            k.Pop();
            foreach (float y in new[] { .35f, .95f, 1.55f }) k.Rod(V(w / 2 - .02f, y, 0), V(w / 2 + .06f, y, 0), .035f, Pal.Steel, 10); // sürgüler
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

        /// VIP kapısının iki yana toplanmış perdesi. gap: kapının genişliği.
        public static void DoorDrapes(MeshKit k, float gap)
        {
            const float top = 1.92f;
            for (int e = -1; e <= 1; e += 2)
            {
                float x0 = e < 0 ? -gap / 2 : gap / 2 - .24f;
                k.Cloth(x0, x0 + .24f, top, t => .06f + .25f * (e < 0 ? t : 1 - t), 0, .03f, .08f, Pal.Red, Pal.RedDark);
                k.Box(V(e * (gap / 2 - .1f), .95f, 0), V(.2f, .05f, .12f), Pal.Gold, .012f);
            }
            k.Cloth(-gap / 2, gap / 2, top, t => top - .1f - .12f * Abs(Sin(t * PI * 3)), -.02f, .025f, .1f, Pal.Red, Pal.RedDark);
        }

        // ---------- odaların içi ----------
        /// Kiralık kasalar ve üstünde duran para. a: yerdeki yeri, sırtı sağ duvarda.
        public static void DepositBoxes(MeshKit k, Rect a)
        {
            const float h = 1.32f;
            float w = a.height, d = a.width;
            k.Push(V(a.xMax, 0, a.center.y), 90);
            k.Box(V(0, h / 2, -d / 2), V(w, h, d), Pal.SteelDark, .02f);
            k.Box(V(0, h + .02f, -d / 2), V(w + .03f, .05f, d + .03f), Pal.Steel, .012f);
            int nx = Max(1, RoundToInt(w / .34f)), ny = 4;
            float cw = (w - .08f) / nx, ch = (h - .14f) / ny;
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    var c = V((x - (nx - 1) / 2f) * cw, .1f + (y + .5f) * ch, -d - .004f);
                    k.Box(c, V(cw - .03f, ch - .03f, .03f), (x * 5 + y * 3) % 7 == 0 ? Pal.Zinc : Pal.Steel, .008f);
                    k.Box(c + V(cw * .28f, 0, -.02f), V(.035f, .06f, .02f), Pal.Gold, .006f);
                }
            // külçeler ve desteler
            for (int i = 0; i < 6; i++) { k.Push(V(-w * .3f + (i % 3 - 1) * .13f + i / 3 * .06f, h + .08f + i / 3 * .062f, -d * .5f), 8); k.Box(Vector3.zero, V(.11f, .06f, .24f), Pal.Gold, .018f); k.Pop(); }
            for (int i = 0; i < 7; i++) { k.Push(V(w * .18f + i % 4 * .15f, h + .075f + i / 4 * .055f, -d * .5f + i % 2 * .02f), i * 7 % 13 - 6); k.Box(Vector3.zero, V(.12f, .05f, .22f), Pal.Green, .006f); k.Box(Vector3.zero, V(.124f, .053f, .05f), Pal.Cream, .004f); k.Pop(); }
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

        /// Yaldızlı direk ve duvara giden kadife ip. to: ipin bağlandığı yer, direğe göre.
        public static void GoldPost(MeshKit k, Vector2 at, Vector2 to)
        {
            k.Push(V(at.x, 0, at.y));
            k.Lathe(new[] { P(0, 0), P(.12f, 0), P(.12f, .025f), P(.03f, .06f), P(.024f, .1f), P(.024f, .78f), P(0, .8f) }, 14, Pal.Gold);
            k.Ellipsoid(V(0, .82f, 0), Vector3.one * .045f, Pal.Gold, 10, 8);
            var rope = new Vector3[7];
            for (int i = 0; i < rope.Length; i++) { float t = i / (rope.Length - 1f); rope[i] = V(to.x * t, .74f - .5f * t * (1 - t), to.y * t); }
            k.Tube(rope, .024f, Pal.Red, 8);
            k.Pop();
        }

        /// Yerden yükselen yaldızlı ayak üstünde ışıklı küre.
        public static void GlobeLamp(MeshKit k, Vector2 at)
        {
            k.Push(V(at.x, 0, at.y));
            k.Lathe(new[] { P(0, 0), P(.13f, 0), P(.13f, .03f), P(.05f, .07f), P(.028f, .16f), P(.022f, 1.02f), P(.07f, 1.08f), P(.06f, 1.11f), P(0, 1.11f) }, 16, Pal.Gold);
            var old = k.S; k.S = Sub.Glow; k.Ellipsoid(V(0, 1.21f, 0), Vector3.one * .12f, Pal.GlowWarm, 16, 12); k.S = old;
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
            for (int i = 0; i < club.Length; i++)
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
        /// Kapının üstünde altın saçaklı kırmızı tente, "HOTEL" yazısı ve ampuller, iki yanda fildişi sütunlar. Eksenler ClubFront ile aynı.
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
            for (int i = 0; i < hotel.Length; i++)
                foreach (var line in hotel[i])
                    k.Tube(System.Array.ConvertAll(line, p => V(-((i - 2) * .36f + (p.x - .5f) * .23f), y0 + .08f + p.y * .25f, z + d / 2 + .025f)), .021f, Pal.GlowWarm, 6);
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
