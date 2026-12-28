using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    public static partial class Shapes
    {
        /// Oyuncuların kartının yeri ve yönü; modeldeki kartlarla aynı (Tools/item_models/newgames_tombala.py).
        static readonly (Vector3 at, float yaw)[] tombalaCards = { (new(-.15f, 0, -.2f), 0), (new(.4f, 0, -.2f), 0), (new(.3f, 0, .2f), 180), (new(.71f, 0, 0), -90) };
        static readonly Pal[] tombalaBalls = { Pal.White, Pal.Yellow, Pal.Red, Pal.Blue, Pal.White };

        /// Tombala masası (#966): solda dönen kafes, ortada çekilen toplar, dört oyuncu ve kartları. Krupiye yok.
        public static void Tombala(Shape s)
        {
            const float L = 1.7f, W = .8f, up = Felt / .78f; float y = Felt;
            NewModel(s, "tombala", 1, up, 1, Vector3.zero);
            var cage = s.Part(Tycoon.TombalaRound.Cage, V(-.55f, 1.07f * up, .1f));
            cage.Model(ModelFile.Get("tombalacage"), n => ModelColour(s, n));
            for (int i = 0; i < Tycoon.TombalaRound.Balls; i++)
                s.Part(Tycoon.TombalaRound.Ball(i), V(-.18f + i * .08f, y + .032f, 0)).Ellipsoid(Vector3.zero, Vector3.one * .027f, tombalaBalls[i], 10, 8);

            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero);
            for (int i = 0; i < Tycoon.Tombala.Players; i++)
            {
                var (at, yaw) = tombalaCards[i]; var turn = Quaternion.Euler(0, yaw, 0);
                Vector3 On(float x, float h, float z) => at + turn * V(x, 0, z) + Vector3.up * (y + h);
                var seat = i switch { 0 or 1 => V(at.x, 0, -W / 2 - .2f), 2 => V(at.x, 0, W / 2 + .2f), _ => V(L / 2 + .2f, 0, 0) };
                SeatAt(s, seat + V(0, .0015f, 0), yaw, s.FabricOf(), s.d.variant == 0, SeatKind.Table);
                Bets(s, i, On(-.205f, 0, -.045f), On(-.205f, 0, .04f));
                var chip = On(-.205f, 0, -.045f); Chips(still, chip.x, y, chip.z, 3 + i % 3, ChipCols[i]);
                // İşaretler orta sırada soldan sağa dizilir; dolunca kart altın çerçeve alır
                for (int m = 0; m < Tycoon.TombalaRound.Marks; m++)
                    s.Part(Tycoon.TombalaRound.Mark(i, m), On(-.136f + m * .068f, .012f, 0)).Cylinder(Vector3.zero, .017f, .006f, Pal.Charcoal, 10, .001f);
                var gold = s.Part(Tycoon.TombalaRound.Full(i), On(0, .008f, 0)); gold.Push(Vector3.zero, yaw);
                for (int e = -1; e <= 1; e += 2) { gold.Box(V(e * .165f, 0, 0), V(.016f, .014f, .2f), Pal.Gold, .003f); gold.Box(V(0, 0, e * .092f), V(.346f, .014f, .016f), Pal.Gold, .003f); }
                gold.Pop();
            }
            s.o.bank = V(-.42f, y + .03f, -.2f);
            s.Foot(L + .84f, W + 1f, .1f, 0);
            s.o.nav = new List<Rect> { new(-L / 2, -W / 2, L, W) }; s.o.height = 1.1f;
        }
    }
}
