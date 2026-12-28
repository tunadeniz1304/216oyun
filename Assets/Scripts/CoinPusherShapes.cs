using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    public static partial class Shapes
    {
        /// Modelin oyundaki boyu ve yeri: ölçüler Tools/item_models/newgames_coin.py'den bu ikisiyle çevrilir.
        const float PusherSize = .86f, PusherZ = .23f;
        static Vector3 InPusher(float x, float h, float z) => V(x * PusherSize, h * PusherSize, z * PusherSize + PusherZ);

        /// Jeton itici (#969): camın ardında ileri geri giden raf, önde kazanılan jetonların düştüğü tepsi. Krupiye yok.
        public static void CoinPusher(Shape s)
        {
            NewModel(s, "coinpusher", PusherSize, PusherSize, PusherSize, V(0, 0, PusherZ));
            var shelf = s.Part(Tycoon.CoinRound.Shelf, V(0, 0, PusherZ));
            shelf.Push(Matrix4x4.Scale(Vector3.one * PusherSize)); shelf.Model(ModelFile.Get("coinpushershelf"), n => ModelColour(s, n)); shelf.Pop();

            // Atılan jeton rafta, kazanılanlar tepside durur; TableBets oynatır.
            PusherCoin(s, Tycoon.CoinRound.Thrown, InPusher(.05f, 1.012f, .1f));
            for (int i = 0; i < Tycoon.CoinRound.Prize; i++)
                PusherCoin(s, Tycoon.CoinRound.Won(i), InPusher(-.16f + i * .08f, .82f + i % 2 * .012f, -.51f + i % 2 * .02f));
            Bets(s, 0, InPusher(-.37f, .81f, -.505f), InPusher(.37f, .81f, -.505f));
            var idle = InPusher(-.37f, .81f, -.505f); Chips(s.Part(Tycoon.TableBets.Still, Vector3.zero), idle.x, idle.y, idle.z, 4, ChipCols[0]);

            var seat = V(0, 0, -.7f);
            Stool(s.k, seat, 0, Pal.Purple, .44f); s.Seat(seat, 0, .45f, SeatKind.Slot);
            s.o.bank = InPusher(.05f, 1.3f, 0);
            s.Light(V(0, 1.6f, -.45f), Pal.GlowWarm, 1.9f, .9f);
            s.Foot(.94f, 1.54f, 0, -.14f); s.o.height = 1.78f;
        }
        static void PusherCoin(Shape s, string part, Vector3 at) => s.Part(part, at).Cylinder(Vector3.zero, .036f, .01f, Pal.Gold, 12, .001f);
    }
}
