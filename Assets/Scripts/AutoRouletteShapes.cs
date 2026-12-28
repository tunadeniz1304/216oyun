using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    public static partial class Shapes
    {
        public static void AutoRoulette(Shape s)
        {
            NewModel(s, "autoroulette", 1, 1, 1, Vector3.zero);
            var centre = V(0, .87f, 0);
            var wheel = s.Part("wheel", centre);
            wheel.Push(Vector3.zero, 0, .8f);
            wheel.Model(ModelFile.Get("roulettewheel"), n => ModelColour(s, n));
            wheel.Pop();
            s.Part("ball", centre + V(.24f, .033f, 0)).Ellipsoid(Vector3.zero, Vector3.one * .018f, Pal.White, 8, 6);

            for (int i = 0; i < 8; i++)
            {
                float yaw = i * 45;
                var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                SeatAt(s, dir * 1.45f + Vector3.up * .0015f, yaw + 180, s.FabricOf(), s.d.variant == 1, SeatKind.Table);
                var screen = dir * .86f + Vector3.up * .94f;
                var glow = s.Part(AutoRouletteRound.Glow(i), screen);
                glow.S = Sub.Glow;
                glow.Push(Vector3.zero, Quaternion.Euler(30, 0, 0));
                glow.Box(Vector3.zero, V(.32f, .008f, .18f), Pal.GlowWarm, .003f);
                glow.Box(V(0, .006f, 0), V(.27f, .006f, .13f), i % 2 == 0 ? Pal.GlowRed : Pal.Black, .002f);
                glow.Pop();

                // TableBets koltuğu bu iki parçadan bulur. Fişler gövdenin içinde kalır.
                var marker = V(0, -.25f, 0);
                s.Part(TableBets.Stack(i), screen).Box(marker, Vector3.one * .001f, Pal.Black, 0);
                s.Part(TableBets.Bet(i), screen).Box(marker, Vector3.one * .001f, Pal.Black, 0);
            }
            s.o.bank = V(0, .7f, 0);
            s.Foot(3.4f, 3.4f);
            s.o.nav = new List<Rect> { new(-1.1f, -.65f, 2.2f, 1.3f), new(-.65f, -1.1f, 1.3f, 2.2f) };
            s.o.height = 1.3f;
        }
    }
}
