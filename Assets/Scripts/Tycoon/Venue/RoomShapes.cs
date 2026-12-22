using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    /// Odaların salona açılan kapıları ve üstlerindeki tabelalar.
    public static partial class Shapes
    {
        /// Kapı kasası ve tabelası. Merkez duvarın ortasında, zeminde; iki yüzü de aynıdır.
        public static void RoomDoor(MeshKit k, float gap, float wall, Pal frame, RoomKind kind)
        {
            const float h = 2.02f;
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (gap / 2 + .03f), h / 2, 0), V(.1f, h, wall + .06f), frame, .012f);
            k.Box(V(0, h + .05f, 0), V(gap + .2f, .12f, wall + .08f), frame, .012f);
            if (kind is not (RoomKind.Front or RoomKind.Toilet or RoomKind.Bar)) return;

            for (int e = -1; e <= 1; e += 2) k.Rod(V(e * .2f, h + .1f, 0), V(e * .2f, h + .2f, 0), .016f, Pal.Iron, 6);
            for (int e = 0; e < 2; e++)
            {
                k.Push(V(0, h + .42f, 0), e * 180);
                if (kind == RoomKind.Bar) BarSign(k);
                else if (kind == RoomKind.Toilet) ToiletSign(k);
                else CoffeeSign(k);
                k.Pop();
            }
        }

        static void Board(MeshKit k, float w, float h, Pal back, Pal edge)
        {
            k.Box(V(0, 0, -.02f), V(w, h, .04f), edge, .01f);
            k.Box(V(0, 0, -.026f), V(w - .05f, h - .05f, .04f), back, .006f);
        }

        static void BarSign(MeshKit k)
        {
            Board(k, .92f, .48f, Pal.Black, Pal.Gold);
            k.Print("neon3", V(0, 0, -.0475f), V(.86f, 0, 0), V(0, .42f, 0), Vector3.back, Sub.Screen);
        }

        /// Kadın ve erkek figürü.
        static void ToiletSign(MeshKit k)
        {
            Board(k, .66f, .48f, Pal.WallTeal, Pal.White);
            k.Box(V(0, 0, -.048f), V(.014f, .32f, .01f), Pal.White, .002f);
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * .15f;
                Facing(k, x, .13f, -.045f); k.Cylinder(Vector3.zero, .038f, .014f, Pal.White, 16, .003f); k.Pop();
                Facing(k, x, 0, -.045f);
                if (e < 0) k.Slab(new[] { new Vector2(-.045f, .075f), new(.045f, .075f), new(.1f, -.09f), new(-.1f, -.09f) }, 0, .014f, Pal.White, .003f);
                else k.Slab(new[] { new Vector2(-.07f, .075f), new(.07f, .075f), new(.055f, -.06f), new(-.055f, -.06f) }, 0, .014f, Pal.White, .003f);
                k.Pop();
                for (int f = -1; f <= 1; f += 2) k.Box(V(x + f * .028f, e < 0 ? -.13f : -.12f, -.052f), V(.034f, e < 0 ? .1f : .14f, .014f), Pal.White, .003f);
            }
        }

        /// Dumanı tüten fincan.
        static void CoffeeSign(MeshKit k)
        {
            Board(k, .66f, .48f, Pal.WoodDark, Pal.Gold);
            Facing(k, -.02f, -.045f, -.045f);
            k.Slab(new[] { new Vector2(-.12f, .07f), new(.12f, .07f), new(.09f, -.06f), new(.05f, -.09f), new(-.05f, -.09f), new(-.09f, -.06f) }, 0, .02f, Pal.White, .004f);
            k.Pop();
            k.Tube(new[] { V(.095f, 0, -.055f), V(.155f, .005f, -.055f), V(.165f, -.045f, -.055f), V(.125f, -.09f, -.055f), V(.07f, -.09f, -.055f) }, .011f, Pal.White, 6);
            k.Box(V(-.02f, -.155f, -.055f), V(.32f, .022f, .02f), Pal.White, .006f);
            for (int i = -1; i <= 1; i++) k.Tube(new[] { V(-.02f + i * .06f, .06f, -.052f), V(-.005f + i * .06f, .09f, -.052f), V(-.035f + i * .06f, .125f, -.052f), V(-.015f + i * .06f, .165f, -.052f) }, .008f, Pal.Cream, 6);
        }
    }
}
