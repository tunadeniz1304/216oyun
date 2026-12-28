using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Üç kart pokeri masası (#968): yarım yuvarlak gövde modelden, sandalyeler, fişler, kart kutusu ve canlı kartlar burada.
    public static partial class Shapes
    {
        // Modelin ölçüsü (Tools/item_models/g.py): genişlik, derinlik, çuha yüksekliği ve model merkezinin kayması.
        const float ThreeCardModelW = 2.36f, ThreeCardModelD = 1.41f, ThreeCardModelH = .82f, ThreeCardModelZ = .345f;

        public static void ThreeCard(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W, y = Felt;
            float sx = L / ThreeCardModelW, sy = y / ThreeCardModelH, sz = W / ThreeCardModelD;
            NewModel(s, "g_threecard", sx, sy, sz, V(0, 0, ThreeCardModelZ * sz));
            Vector3 On(float mx, float mz, float dy = 0) => V(mx * sx, y + dy, (mz + ThreeCardModelZ) * sz);

            // Fiş tepsisi ve kart kutusu modelde yok: masanın arkasında dururlar.
            k.Box(On(0, .2f, .015f), V(.60f, .03f, .16f), Pal.Charcoal, .008f);
            for (int i = 0; i < 6; i++)
            {
                var p = On(-.2f + i * .08f, .2f, .035f);
                k.Push(p, Quaternion.Euler(90, 0, 0));
                k.Cylinder(Vector3.zero, .03f, .1f - i % 3 * .02f, HouseChip(ChipCols[i]), 10, .004f);
                k.Pop();
            }
            k.Push(On(-.75f, .15f), 25);
            k.Box(V(0, .05f, 0), V(.13f, .1f, .18f), Pal.Black, .015f);
            k.Box(V(0, .04f, -.10f), V(.09f, .05f, .02f), Pal.White, .004f);
            k.Pop();

            int n = s.SeatCount(3, 3);
            var lo = new Vector2(-L / 2, -W / 2); var hi = new Vector2(L / 2, W / 2);
            for (int i = 0; i < n; i++)
            {
                float an = (-90f + (i - 1) * 42f) * Deg2Rad;
                float ox = Cos(an) * sx, oz = Sin(an) * sz;
                var seatPos = V(1.48f * Cos(an) * 1.08f * sx, .002f, (1.42f * Sin(an) + ThreeCardModelZ) * sz);
                var dir = new Vector2(ox, oz).normalized;
                float yaw = Atan2(-dir.x, -dir.y) * Rad2Deg;
                SeatAt(s, seatPos, yaw, s.FabricOf(), s.d.variant == 1, SeatKind.Table);
                CoverSeat(ref lo, ref hi, new Vector2(seatPos.x, seatPos.z), yaw);

                // Fişler yığını oyuncunun önünde ortaya yakın, bahis biraz daha içeride durur.
                var stack = On(.86f * Cos(an) * 1.09f, .86f * Sin(an));
                var bet = On(.72f * Cos(an) * 1.08f, .72f * Sin(an));
                Bets(s, i, stack, bet);

                // Üç kart oyuncunun önünde yan yana açılır; yönünü ThreeCardRound verir.
                var center = On(.60f * Cos(an) * 1.1f, .60f * Sin(an), .006f);
                var right = Quaternion.Euler(0, yaw, 0) * Vector3.right;
                for (int c = 0; c < 3; c++) LiveCard(s, Tycoon.TableBets.Cards(i, c), center + right * ((c - 1) * .075f), 0);
            }
            if (n > 0) for (int f = 0; f < Tycoon.TableCards.Faces; f++) LiveCard(s, Tycoon.TableCards.Face(f), V(0, y, 0), f);

            var dealer = V(0, 0, W / 2 + .26f);
            s.Seat(dealer, 180, 0, SeatKind.Dealer);
            CoverSeat(ref lo, ref hi, new Vector2(dealer.x, dealer.z), 180);

            s.o.bank = On(0, .2f, .03f);
            s.o.shoe = On(-.75f, .15f, .05f);
            s.Foot(hi.x - lo.x, hi.y - lo.y, (lo.x + hi.x) / 2, (lo.y + hi.y) / 2);
            s.o.nav = new List<Rect> { new(-L / 2, -W / 2, L, W) };
            s.o.height = .85f;
        }
    }
}
