using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    public static partial class Shapes
    {
        /// Bu masanın tek kartı büyüktür, uzaktan okunsun.
        const float HighCardBig = 1.5f;

        /// High card masası (#964): gövde ve yazı modelden (Tools/item_models/newgames.py), önde üç oyuncu, arkada krupiye.
        public static void HighCard(Shape s)
        {
            const float R = .62f; var k = s.k; float y = Felt;
            NewModel(s, "highcard", 1, Felt / .78f, 1, Vector3.zero);
            // Kasanın fişleri ve destesi krupiyenin iki yanında
            for (int i = 0; i < 3; i++) Chips(k, -.33f + i * .075f, y, .3f + i * .05f, 4 + i * 3 % 5, HouseChip(ChipCols[i]));
            k.Box(V(.29f, y + .025f, .33f), V(.1f, .05f, .14f), Pal.White, .004f); k.Decal("cardback", .29f, y + .0515f, .33f, .09f, .13f); BackMark(k, .29f, y + .0518f, .33f);
            s.o.bank = V(-.25f, y + .03f, .33f); s.o.shoe = V(.29f, y + .06f, .33f);

            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero);
            for (int i = 0; i < Tycoon.HighCard.Players; i++)
            {
                float yaw = (i - 1) * 62, a = yaw * Deg2Rad; var way = V(Sin(a), 0, -Cos(a)); var side = V(Cos(a), 0, Sin(a));
                SeatAt(s, way * (R + .2f) + V(0, .0015f, 0), -yaw, s.FabricOf(), s.d.variant == 0, SeatKind.Table);
                Bets(s, i, way * .455f + side * .05f + Vector3.up * y, way * .455f - side * .035f + Vector3.up * y);
                BigCard(s, Tycoon.HighCardRound.Card(i), way * .3f + Vector3.up * (y + .008f), 0);
                Chips(still, way.x * .455f, y, way.z * .455f, 3 + i, ChipCols[i]);
            }
            BigCard(s, Tycoon.HighCardRound.DealerCard, V(0, y + .008f, .25f), 0);
            for (int f = 0; f < Tycoon.TableCards.Faces; f++) BigCard(s, Tycoon.TableCards.Face(f), V(0, y + .008f, .25f), f);
            // Dükkân resminde ve boş masada iki açık kart
            still.Push(Matrix4x4.TRS(V(0, y, .25f), Quaternion.identity, Vector3.one * HighCardBig)); Card(still, 0, 0, 0, 0, 2); still.Pop();
            still.Push(Matrix4x4.TRS(V(0, y, -.3f), Quaternion.identity, Vector3.one * HighCardBig)); Card(still, 0, 0, 0, 0, 1); still.Pop();

            s.Seat(V(0, 0, R + .26f), 180, 0, SeatKind.Dealer);
            s.Foot(2.1f, 2 * R + 1f, 0, -.04f);
            s.o.nav = new List<Rect> { new(-R, -R, 2 * R, 2 * R) }; s.o.height = .85f;
        }

        /// LiveCard'ın büyüğü: ortasından döner, üstü yüz, altı sırt.
        static void BigCard(Shape s, string kind, Vector3 at, int face)
        {
            const float c = HighCardBig; var k = s.Part(kind, at);
            k.Box(Vector3.zero, V(.075f * c, .006f, .11f * c), Pal.White, .001f); k.Decal("card" + face, 0, .0042f, 0, .07f * c, .105f * c);
            k.Print("cardback", V(0, -.0042f, 0), V(-.07f * c, 0, 0), V(0, 0, .105f * c), Vector3.down); BackMark(k, 0, -.0045f, 0, true);
        }
    }
}
