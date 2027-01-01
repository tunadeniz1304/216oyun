using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    public static partial class Shapes
    {
        // Ölçüler Tools/item_models/newgames_bingo.py ile aynı. Oyuncular masanın ön yarısında oturur: kimse panoya ve çağırıcıya sırtını dönmez (#1171).
        static readonly Vector2[] bingoTables = { new(-.98f, -1.3f), new(.98f, -1.3f), new(-.98f, .45f), new(.98f, .45f) };
        static readonly float[] bingoSeats = { -150, -120, -90, -60, -30 };
        static readonly Pal[] bingoBalls = { Pal.Red, Pal.Yellow, Pal.White, Pal.Blue, Pal.Green };

        /// Bingo salonu (#984): arkada panolu sahne, küre ve çağırıcı; önde beşer kişilik dört masa.
        public static void Bingo(Shape s)
        {
            const float up = Felt / .744f, cards = .4f; float y = Felt + .0045f;
            // Masa yüksekliği öteki masalarınkiyle bir olsun diye yalnız boyu değişir.
            NewModel(s, "bingo", 1, up, 1, Vector3.zero);
            // Panonun arka yüzü boş kırmızı levha kalmasın diye ahşap/pirinç destek ve kontrol kutusu arka yüze eklenir.
            var k = s.k;
            for (int e = -1; e <= 1; e++)
                k.Box(V(e * .85f, 1.05f * up, 2.42f), V(.08f, 1.65f * up, .04f), Pal.WoodDark, .01f);
            k.Box(V(0, 1.38f * up, 2.42f), V(1.95f, .07f, .04f), Pal.GoldDark, .008f);
            k.Box(V(0, .72f * up, 2.42f), V(1.95f, .07f, .04f), Pal.GoldDark, .008f);
            k.Box(V(-.45f, 1.05f * up, 2.43f), V(.32f, .24f, .05f), Pal.Charcoal, .01f);
            var globe = s.Part(Tycoon.TombalaRound.Cage, V(1.42f, 1.02f * up, 1.95f)); globe.Model(ModelFile.Get("bingoglobe"), n => ModelColour(s, n));
            // Çağırıcının çevirdiği kol (#1172).
            var grip = Tycoon.TombalaRound.BingoGrip; float elbow = grip.x + .035f;
            globe.Rod(V(-.3f, 0, 0), V(elbow, 0, 0), .011f, Pal.Gold, 8); globe.Rod(V(elbow, 0, 0), V(elbow, 0, grip.z), .011f, Pal.Gold, 8); globe.Rod(V(elbow, 0, grip.z), V(grip.x - .035f, 0, grip.z), .016f, Pal.WoodDark, 10);
            // Çekilen toplar panonun altındaki rafa dizilir, her biri bir harfin altına.
            for (int i = 0; i < Tycoon.TombalaRound.Balls; i++)
                s.Part(Tycoon.TombalaRound.Ball(i), V(-1.42f + i * .4f, 1.01f * up + .075f, 2.26f)).Ellipsoid(Vector3.zero, Vector3.one * .07f, bingoBalls[i], 14, 10);

            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero);
            for (int i = 0; i < Tycoon.Bingo.Players; i++)
            {
                var table = bingoTables[i / bingoSeats.Length]; float a = bingoSeats[i % bingoSeats.Length] * Deg2Rad;
                var way = V(Cos(a), 0, Sin(a)); float yaw = Atan2(-way.x, -way.z) * Rad2Deg; var turn = Quaternion.Euler(0, yaw, 0);
                Vector3 On(float x, float h, float z) => V(table.x, y + h, table.y) + way * cards + turn * V(x, 0, z);
                SeatAt(s, V(table.x, .0015f, table.y) + way * .78f, yaw, s.FabricOf(), true, SeatKind.Table);
                var stack = On(.125f, 0, -.05f); Bets(s, i, stack, On(.02f, 0, .125f)); Chips(still, stack.x, stack.y, stack.z, 3 + i % 3, ChipCols[i % 6]);
                for (int m = 0; m < Tycoon.Bingo.Marks; m++)
                    s.Part(Tycoon.TombalaRound.Mark(i, m), On(-.05f + m * .05f, .006f, 0)).Cylinder(Vector3.zero, .016f, .006f, Pal.Charcoal, 8, .001f);
                var gold = s.Part(Tycoon.TombalaRound.Full(i), On(0, .004f, 0)); gold.Push(Vector3.zero, yaw);
                for (int e = -1; e <= 1; e += 2) { gold.Box(V(e * .09f, 0, 0), V(.014f, .012f, .194f), Pal.Gold, .002f); gold.Box(V(0, 0, e * .09f), V(.194f, .012f, .014f), Pal.Gold, .002f); }
                gold.Pop();
            }
            s.Seat(V(.8f, .22f * up, 2.02f), 180, 0, SeatKind.Dealer);
            s.o.bank = V(.8f, y, 1.4f);
            s.Light(V(-.6f, 1.9f, 1.6f), Pal.GlowWarm, 3.4f, 1.6f);
            s.Foot(3.9f, 4.8f, 0, .06f);
            s.o.nav = new List<Rect> { new(-1.85f, 1.47f, 3.7f, .96f) };
            foreach (var t in bingoTables) s.o.nav.Add(new Rect(t.x - .4f, t.y - .4f, .8f, .8f));
            s.o.height = 2.05f;
        }
    }
}
