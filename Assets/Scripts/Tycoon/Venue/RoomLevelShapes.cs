using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Oda basamaklarının süsleri ve kapı üstündeki yıldızlar (#684). Süsler alçak iç duvarın ya da kapı kasasının üstünde durur: yer kaplamaz, yolu kapatmaz.
    public static partial class Shapes
    {
        /// Odanın 2. basamağının süsü kapının geniş yanına, 3.nünki öbür yanına gelir; orada yer yoksa aynı yanı paylaşırlar.
        public static void RoomLevel(MeshKit k, RoomZone z, RoomKind kind, int level)
        {
            if (level < 2) return;
            if (kind == RoomKind.SecretEntrance) // alçak duvarı kitaplık örter; tabelası da olmadığı için süsü kapı kasasının üstündedir
            {
                k.Push(V(z.door, 2.035f, HallPlan.Of(z).yMax + HallPlan.Wall / 2));
                Lantern(k, -.42f); // gözcünün feneri
                if (level >= 3) // tünelin ikinci feneri ve kazması
                {
                    Lantern(k, .42f);
                    k.Rod(V(-.24f, .03f, 0), V(.22f, .07f, 0), .02f, Pal.WoodLight, 6);
                    k.Tube(new[] { V(-.24f, .02f, -.14f), V(-.2f, .07f, 0), V(-.24f, .02f, .14f) }, .026f, Pal.Steel, 6);
                }
                k.Pop();
                return;
            }
            var r = HallPlan.Of(z);
            const float off = .16f;
            float half = HallPlan.Doorway / 2 + off;
            (float a, float b) left = (r.xMin + .08f, z.door - half), right = (z.door + half, r.xMax - .08f);
            var (wide, other) = left.b - left.a >= right.b - right.a ? (left, right) : (right, left);
            if (other.b - other.a < .04f) { float mid = (wide.a + wide.b) / 2; (wide, other) = ((wide.a, mid), (mid, wide.b)); }
            wide = AtLeast(wide); other = AtLeast(other);
            k.Push(V(0, RoomView.LowH + .018f, r.yMax + HallPlan.Wall / 2));
            Second(k, kind, wide.a, wide.b);
            if (level >= 3) Third(k, kind, other.a, other.b);
            k.Pop();
        }

        /// Dar odada da görülsün: süs en az bu kadar uzun, kapı kasasına değmez.
        static (float, float) AtLeast((float a, float b) s) { const float min = .26f; float mid = (s.a + s.b) / 2; return s.b - s.a < min ? (mid - min / 2, mid + min / 2) : s; }

        /// a..b arasına en çok most tane, eşit aralıkla dizer.
        static void Row(float a, float b, float step, int most, System.Action<float, int> put)
        {
            int n = Mathf.Clamp(Mathf.FloorToInt((b - a) / step), 1, most);
            for (int i = 0; i < n; i++) put((a + b) / 2 + (i - (n - 1) / 2f) * step, i);
        }

        static void Second(MeshKit k, RoomKind kind, float a, float b)
        {
            float mid = (a + b) / 2;
            switch (kind)
            {
                case RoomKind.Bar: // bakır musluk kulesi
                    Row(a, b, .2f, 4, (x, _) =>
                    {
                        k.Cylinder(V(x, 0, 0), .045f, .3f, Pal.Copper, 12);
                        k.Rod(V(x, .24f, 0), V(x, .22f, .1f), .016f, Pal.SteelBright, 6);
                        k.Cylinder(V(x, .3f, 0), .018f, .13f, Pal.WoodBlack, 8);
                    });
                    break;
                case RoomKind.Toilet: // yeni borular ve vana
                    k.Rod(V(a, .09f, 0), V(b, .09f, 0), .035f, Pal.Copper, 10);
                    k.Rod(V(a, .19f, 0), V(b, .19f, 0), .024f, Pal.SteelBright, 8);
                    Row(a, b, .5f, 3, (x, _) => k.Box(V(x, .1f, 0), V(.05f, .24f, .1f), Pal.Steel));
                    k.Rod(V(mid + .1f, .19f, 0), V(mid + .1f, .32f, 0), .014f, Pal.Steel, 6);
                    k.Cylinder(V(mid + .1f, .32f, 0), .07f, .025f, Pal.Red, 14);
                    break;
                case RoomKind.SlotHall: // tamirci takımı
                    k.Box(V(mid, .09f, 0), V(.32f, .16f, .15f), Pal.Red, .015f);
                    k.Box(V(mid, .18f, 0), V(.33f, .03f, .16f), Pal.Steel, .008f);
                    k.Tube(new[] { V(mid - .09f, .19f, 0), V(mid - .09f, .26f, 0), V(mid + .09f, .26f, 0), V(mid + .09f, .19f, 0) }, .013f, Pal.Black, 6);
                    break;
                case RoomKind.Vault: // saatli kilit
                    k.Box(V(mid, .03f, 0), V(.3f, .06f, .15f), Pal.SteelDark);
                    k.Cylinder(V(mid, .05f, 0), .03f, .08f, Pal.Steel, 10);
                    for (int e = 0; e < 2; e++)
                    {
                        k.Push(V(mid, .26f, 0), e * 180);
                        Facing(k, 0, 0, 0);
                        k.Cylinder(Vector3.zero, .15f, .05f, Pal.Gold, 24);
                        k.Cylinder(V(0, .05f, 0), .12f, .008f, Pal.White, 24, .002f);
                        k.Box(V(0, .062f, .04f), V(.016f, .008f, .09f), Pal.Black, .002f);
                        k.Box(V(.03f, .062f, 0), V(.07f, .008f, .016f), Pal.Black, .002f);
                        k.Pop();
                        k.Pop();
                    }
                    break;
                case RoomKind.Vip: // buz kovasında şampanya
                    Row(a, b, .5f, 2, (x, _) =>
                    {
                        k.Cylinder(V(x, 0, 0), .09f, .15f, Pal.SteelBright, 16);
                        k.Cylinder(V(x, .1f, 0), .035f, .16f, Pal.BottleGreen, 10);
                        k.Cylinder(V(x, .26f, 0), .017f, .1f, Pal.Gold, 8);
                    });
                    break;
                case RoomKind.Stage: // sahneye bakan spotlar
                    Row(a, b, .42f, 4, (x, i) =>
                    {
                        k.Rod(V(x, 0, 0), V(x, .16f, 0), .016f, Pal.Iron, 6);
                        k.Push(V(x, .22f, 0), Quaternion.Euler(-70, 0, 0));
                        k.Cylinder(V(0, -.09f, 0), .07f, .18f, Pal.Black, 14);
                        Lit(k, () => k.Cylinder(V(0, .088f, 0), .055f, .01f, i % 2 == 0 ? Pal.GlowWarm : Pal.GlowPink, 14, .002f));
                        k.Pop();
                    });
                    break;
                case RoomKind.Office: // eski küre
                    k.Cylinder(V(mid, 0, 0), .06f, .03f, Pal.WoodDark, 14);
                    k.Cylinder(V(mid, .03f, 0), .012f, .06f, Pal.Gold, 8);
                    k.Ellipsoid(V(mid, .18f, 0), V(.1f, .1f, .1f), Pal.Blue, 16, 12);
                    k.Cylinder(V(mid, .175f, 0), .104f, .01f, Pal.Gold, 20, .002f);
                    break;
            }
        }

        static void Third(MeshKit k, RoomKind kind, float a, float b)
        {
            float mid = (a + b) / 2;
            switch (kind)
            {
                case RoomKind.Bar: // renkli şişeler
                    Row(a, b, .13f, 8, (x, i) =>
                    {
                        var c = (i % 4) switch { 0 => Pal.BottleRed, 1 => Pal.BottleTeal, 2 => Pal.BottleYellow, _ => Pal.BottlePurple };
                        k.Cylinder(V(x, 0, 0), .042f, .19f, c, 10);
                        k.Cylinder(V(x, .19f, 0), .017f, .09f, Pal.Gold, 8);
                    });
                    break;
                case RoomKind.Toilet: // havlu, sabun, bahşiş tabağı
                    for (int i = 0; i < 4; i++) k.Box(V(mid - .08f, .03f + i * .055f, 0), V(.22f, .05f, .16f), i % 2 == 0 ? Pal.White : Pal.WallTeal, .02f);
                    k.Cylinder(V(mid + .11f, 0, 0), .035f, .12f, Pal.Pink, 10);
                    k.Rod(V(mid + .11f, .12f, 0), V(mid + .11f, .17f, 0), .01f, Pal.Gold, 6);
                    break;
                case RoomKind.SlotHall or RoomKind.Stage: // yanıp sönen değil, dizi ampul
                    k.Box(V(mid, .04f, 0), V(b - a, .07f, .1f), Pal.Black, .012f);
                    Row(a, b, .16f, 14, (x, i) => Lit(k, () => k.Ellipsoid(V(x, .12f, 0), V(.05f, .05f, .05f), kind == RoomKind.Stage ? Pal.GlowWarm : (i % 3) switch { 0 => Pal.GlowPink, 1 => Pal.GlowBlue, _ => Pal.GlowGreen }, 10, 6)));
                    break;
                case RoomKind.Vault: // iki defter
                    k.Box(V(mid, .035f, 0), V(.3f, .06f, .17f), Pal.GreenDark, .008f);
                    k.Push(V(mid, .095f, 0), 12);
                    k.Box(Vector3.zero, V(.28f, .06f, .16f), Pal.RedDark, .008f);
                    k.Box(V(0, .032f, 0), V(.05f, .006f, .16f), Pal.Gold, .002f);
                    k.Pop();
                    break;
                case RoomKind.Vip: // altın küreler
                    Row(a, b, .3f, 6, (x, _) =>
                    {
                        k.Cylinder(V(x, 0, 0), .06f, .05f, Pal.GoldDark, 14);
                        k.Cylinder(V(x, .05f, 0), .022f, .1f, Pal.Gold, 8);
                        k.Ellipsoid(V(x, .21f, 0), V(.075f, .075f, .075f), Pal.Gold, 14, 10);
                    });
                    break;
                case RoomKind.Office: // pirinç masa saati, iki yüzü de okunur
                    k.Box(V(mid, .02f, 0), V(.24f, .04f, .1f), Pal.WoodDark, .008f);
                    k.Box(V(mid, .13f, 0), V(.18f, .18f, .07f), Pal.GoldDark, .03f);
                    for (int e = -1; e <= 1; e += 2)
                    {
                        k.Rod(V(mid, .14f, e * .03f), V(mid, .14f, e * .042f), .065f, Pal.Porcelain, 20);
                        k.Box(V(mid, .16f, e * .045f), V(.01f, .045f, .006f), Pal.Black, .001f);
                        k.Box(V(mid + .015f, .14f, e * .045f), V(.036f, .01f, .006f), Pal.Black, .001f);
                    }
                    break;
            }
        }

        static void Lantern(MeshKit k, float x)
        {
            k.Box(V(x, .02f, 0), V(.16f, .04f, .16f), Pal.Iron, .008f);
            Lit(k, () => k.Cylinder(V(x, .04f, 0), .05f, .15f, Pal.GlowWarm, 12));
            for (int e = -1; e <= 1; e += 2) k.Rod(V(x + e * .07f, .03f, 0), V(x + e * .07f, .2f, 0), .009f, Pal.Iron, 6);
            k.Box(V(x, .21f, 0), V(.17f, .03f, .15f), Pal.Iron, .008f);
            k.Tube(new[] { V(x - .05f, .22f, 0), V(x, .3f, 0), V(x + .05f, .22f, 0) }, .009f, Pal.Iron, 6);
        }

        static void Lit(MeshKit k, System.Action draw)
        {
            var was = k.S;
            k.S = Sub.Glow;
            draw();
            k.S = was;
        }

        /// Kapı üstündeki yıldız tabelası, iki yüzü de okunur; çerçevesi odanın malzemesine uyar (#733). Merkezi tabelanın ortasında.
        public static void RoomStarBoard(MeshKit k, int stars, int of, RoomKind kind = RoomKind.Vip)
        {
            const float step = .2f, big = .1f;
            Pal border = kind switch { RoomKind.Vip or RoomKind.Stage => Pal.Gold, RoomKind.Vault or RoomKind.Toilet => Pal.Steel, RoomKind.Bar => Pal.Copper, RoomKind.SlotHall => Pal.Charcoal, _ => Pal.WoodMid };
            k.Box(Vector3.zero, V(step * of + .1f, .27f, .05f), border, .012f);
            k.Box(Vector3.zero, V(step * of + .06f, .23f, .062f), Pal.Black, .008f);
            for (int e = 0; e < 2; e++)
            {
                k.Push(Vector3.zero, e * 180);
                for (int i = 0; i < of; i++)
                {
                    Facing(k, (i - (of - 1) / 2f) * step, 0, -.03f);
                    Star(k, i < stars ? big : big * .72f, i < stars ? Pal.Yellow : Pal.DarkGray);
                    k.Pop();
                }
                k.Pop();
            }
        }

        /// Beş köşeli düz yıldız: ortada birleşen beş uçurtma.
        static void Star(MeshKit k, float r, Pal c)
        {
            Vector2 At(float turn, float far) => new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * far;
            const float part = Mathf.PI * 2 / 5;
            for (int i = 0; i < 5; i++) k.Slab(new[] { At(i * part - part / 2, r * .45f), At(i * part, r), At(i * part + part / 2, r * .45f), Vector2.zero }, 0, .014f, c, .001f);
        }
    }
}
