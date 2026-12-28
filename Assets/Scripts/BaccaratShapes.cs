using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    public static partial class Shapes
    {
        public static void Baccarat(Shape s)
        {
            const float L = 2.8f, W = 1.42f;
            NewModel(s, "baccarat", L / 2.8f, Felt / .8f, W / 1.42f, Vector3.zero);

            var still = s.Part(TableBets.Still, Vector3.zero);
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -.22f : .22f) + (i / 2 - .5f) * .1f;
                LiveCard(s, TablePoker.Board(i), V(x, Felt + .007f, .17f), 0);
                Card(still, x, Felt + .003f, .17f, 0, i);
            }
            for (int f = 0; f < TableCards.Faces; f++) LiveCard(s, TableCards.Face(f), V(0, Felt, 0), f);
            s.o.bank = V(0, Felt + .035f, W / 2 - .23f);
            s.o.shoe = V(-.56f, Felt + .07f, W / 2 - .25f);

            var lo = new Vector2(-L / 2, -W / 2);
            var hi = new Vector2(L / 2, W / 2 + .48f);
            int n = s.SeatCount(7, 7);
            for (int i = 0; i < n; i++)
            {
                // Düz kenarda üç yer, iki yayda ikişer yer.
                float slot = n == 1 ? 0 : Lerp(-3, 3, i / (n - 1f));
                float yaw = -Sign(slot) * Max(0, Abs(slot) - 1) * 45;
                var dir = new Vector2(-Sin(yaw * Deg2Rad), -Cos(yaw * Deg2Rad));
                var center = new Vector2(Clamp(slot, -1, 1) * (L - W) / 2, 0);
                var p = center + dir * (W / 2 + .21f);
                SeatAt(s, V(p.x, .0015f, p.y), yaw, s.FabricOf(), s.d.variant != 1, SeatKind.Table);
                CoverSeat(ref lo, ref hi, p, yaw);
                var stack = p - dir * .43f;
                var bet = stack - dir * .14f;
                Chips(still, stack.x, Felt, stack.y, 3 + i % 4, ChipCols[i % 6]);
                Bets(s, i, V(stack.x, Felt, stack.y), V(bet.x, Felt, bet.y));
            }
            s.Seat(V(0, 0, W / 2 + .26f), 180, 0, SeatKind.Dealer);
            s.Foot(hi.x - lo.x, hi.y - lo.y, (lo.x + hi.x) / 2, (lo.y + hi.y) / 2);
            s.o.nav = new List<Rect> { new(-L / 2, -W / 2, L, W) };
            s.o.height = .85f;
        }
    }
}
