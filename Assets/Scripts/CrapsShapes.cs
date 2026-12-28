using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;

namespace Casino
{
    public static partial class Shapes
    {
        public static void Craps(Shape s)
        {
            NewModel(s, "craps", 1, Felt / .72f, 1, Vector3.zero);
            const float cloth = Felt + .008f;
            var still = s.Part(TableBets.Still, Vector3.zero);
            for (int i = 0; i < 2; i++)
                Die(s.Part(CrapsRound.Die(i), V(i * .16f - .08f, cloth + TableThrow.DieHalf, 0)), TableThrow.DieHalf);

            s.o.bank = V(0, cloth, .46f);
            int n = s.SeatCount(8, 8);
            for (int i = 0; i < n; i++)
            {
                float side = i < 5 ? -1 : 1;
                var seat = i < 3 ? V((i - 1) * .88f, 0, -.94f)
                    : i < 7 ? V(side * 1.64f, 0, i % 2 == 0 ? .29f : -.29f)
                    : V(1.13f, 0, .94f);
                float yaw = i < 3 ? 0 : i < 7 ? -side * 90 : 180;
                s.Seat(seat, yaw, 0, SeatKind.Table);
                var inward = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                var stack = seat + inward * .46f + Vector3.up * cloth;
                Chips(still, stack.x, cloth, stack.z, 3 + i % 4, ChipCols[i % 6]);
                Bets(s, i, stack, stack + inward * .14f);
            }
            s.Seat(V(-.5f, 0, .96f), 180, 0, SeatKind.Dealer);
            s.Seat(V(.5f, 0, .96f), 180, 0, SeatKind.Dealer);
            s.Foot(3.7f, 2.4f, 0, 0);
            s.o.nav = new List<Rect> { new(-1.4f, -.7f, 2.8f, 1.4f) };
            s.o.height = Felt / .72f * 1.035f;
        }
    }
}
