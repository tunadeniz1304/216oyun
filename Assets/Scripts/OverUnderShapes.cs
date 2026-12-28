using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Under and over 7 masasının ölçüleri ve canlı parçaları. Kural Economy/Games/OverUnder.cs içinde.
    public static class OverUnderBoard
    {
        public const string Cup = "oucup", Die0 = "oudie0", Die1 = "oudie1";
        public const string GlowUnder = "ouglowunder", GlowOver = "ouglowover", Glow7 = "ouglow7";
        public const float DieR = .032f, CupR = .06f, CupH = .17f, FeltY = .66f;

        public static Vector3 CupAt(float L, float W) => new((L - .22f) * .335f, FeltY, (W - .22f) * .26f);

        public static Vector3 DieAt(int i, float L, float W) => i == 0
            ? new Vector3((L - .22f) * .03f, FeltY + DieR + .002f, -(W - .22f) * .04f)
            : new Vector3((L - .22f) * .14f, FeltY + DieR + .002f, (W - .22f) * .03f);
    }

    public static partial class Shapes
    {
        /// <summary>Felt üstüne küçük karelerle yazı yazar; yazı ön yüze (-z) bakar, üstü +z yönündedir.</summary>
        static float PixelWidth(string text)
        {
            float w = 0; foreach (char c in text) w += (c == ' ' ? 2 : PixelFont.Of(c)[0].Length) + 1;
            return w - 1;
        }

        static void FeltText(MeshKit k, string text, float cx, float y, float cz, float maxW, float cell, Pal c)
        {
            float units = PixelWidth(text), scale = Min(cell, maxW / Max(1f, units)), x = cx - units * scale / 2f;
            foreach (char ch in text)
            {
                if (ch == ' ') { x += 3 * scale; continue; }
                var g = PixelFont.Of(ch); int cols = g[0].Length;
                for (int r = 0; r < g.Length; r++)
                    for (int i = 0; i < cols; i++)
                        if (g[r][i] == '#') k.Box(V(x + (i + .5f) * scale, y, cz + (2 - r) * scale), V(scale * .98f, .0018f, scale * .98f), c, 0);
                x += (cols + 1) * scale;
            }
        }

        static void FeltFrame(MeshKit k, float cx, float cz, float w, float d, float r, float y, Pal c, float thick)
        {
            var o = MeshKit.RoundRect(w, d, r, 5); var pts = new Vector3[o.Length + 1];
            for (int i = 0; i < pts.Length; i++) { var q = o[i % o.Length]; pts[i] = V(cx + q.x, y, cz + q.y); }
            k.Tube(pts, thick, c, 5, false);
        }

        static void FeltRing(MeshKit k, float cx, float cz, float r, float y, Pal c, float thick)
        {
            const int n = 28; var pts = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float a = i * 2 * PI / n; pts[i] = V(cx + Sin(a) * r, y, cz + Cos(a) * r); }
            k.Tube(pts, thick, c, 5, false);
        }

        static void GlowFrame(MeshKit k, float w, float d, float t)
        {
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(V(0, 0, e * (d - t) / 2f), V(w, .006f, t), Pal.GlowWarm, .002f);
                k.Box(V(e * (w - t) / 2f, 0, 0), V(t, .006f, d), Pal.GlowWarm, .002f);
            }
        }

        static void GlowRing(MeshKit k, float r, float t)
        {
            const int n = 28; var pts = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float a = i * 2 * PI / n; pts[i] = V(Sin(a) * r, 0, Cos(a) * r); }
            k.Tube(pts, t, Pal.GlowWarm, 6, false);
        }

        /// Under and over 7 masası: ceviz ayaklı, bordo çuhalı, altın çizgili dikdörtgen masa; üç oyuncu sandalyesi ve sağda krupiye.
        public static void OverUnder(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W, y = Felt; Pal wood = s.B, grain = Palette.Grain(wood), felt = s.A;
            float iw = Max(.4f, L - .22f), id = Max(.3f, W - .22f);

            // ---------- ayaklar ve etek ----------
            float lx = L / 2 - .16f, lz = W / 2 - .16f;
            foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 })
            {
                k.Push(V(sx * lx, 0, sz * lz));
                k.Lathe(new[] { P(0, 0), P(.034f, 0), P(.048f, .012f), P(.04f, .035f), P(.03f, .06f), P(.04f, .11f), P(.044f, .18f), P(.036f, .3f), P(.032f, .4f), P(.044f, .5f), P(.058f, .56f), P(.054f, .59f), P(0, .59f) }, 12,
                    (i, _) => i is 4 or 5 or 6 ? grain : (i is 1 or 8 ? Pal.Gold : wood));
                k.Pop();
            }
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(V(0, .52f, e * (W / 2 - .16f)), V(L - .38f, .10f, .07f), wood, .012f);
                k.Box(V(e * (L / 2 - .16f), .52f, 0), V(.07f, .10f, W - .38f), wood, .012f);
            }

            // ---------- masa gövdesi, çuha, altın çizgi ve yuvarlak kenar ----------
            var outer = MeshKit.RoundRect(L, W, .11f, 6);
            var inner = MeshKit.RoundRect(iw, id, .075f, 6);
            k.Loft(outer, new[] { P(0f, .555f), P(.015f, .58f), P(.012f, .62f), P(0f, .64f) }, wood, true, true);
            k.Loft(inner, new[] { P(0f, .625f), P(0f, y) }, felt, false, true);
            FeltFrame(k, 0, 0, iw - .03f, id - .03f, .06f, y + .003f, Pal.Gold, .0055f);
            var rail = new Vector3[outer.Length + 1];
            for (int i = 0; i < rail.Length; i++) { var q = outer[i % outer.Length]; rail[i] = V(q.x, y + .034f, q.y); }
            k.Tube(rail, .048f, wood, 8, false);
            var piping = new Vector3[outer.Length + 1];
            for (int i = 0; i < piping.Length; i++) { var q = outer[i % outer.Length]; piping[i] = V(q.x, y + .078f, q.y); }
            k.Tube(piping, .006f, Pal.Gold, 5, false);

            // ---------- çuha yazıları ----------
            float boxW = iw * .36f, boxD = id * .56f, cxU = -iw * .275f, cxO = iw * .275f;
            float textY = y + .002f, cell = id * .018f;
            foreach (int side in new[] { -1, 1 })
            {
                float cx = side < 0 ? cxU : cxO;
                FeltFrame(k, cx, 0, boxW, boxD, .035f, y + .003f, Pal.Gold, .0055f);
                FeltText(k, side < 0 ? "UNDER" : "OVER", cx, textY, boxD * .25f, boxW * .82f, cell, Pal.Cream);
                FeltText(k, side < 0 ? "2.3.4.5.6" : "8.9.10.11.12", cx, textY, -boxD * .26f, boxW * .82f, cell, Pal.Gold);
            }
            float cr = Min(iw, id) * .19f;
            FeltRing(k, 0, 0, cr, y + .003f, Pal.Gold, .007f);
            FeltText(k, "7", 0, textY, .012f, cr * 1.2f, cr * .26f, Pal.Gold);

            // ---------- çuhadaki sabit fişler (kutuların dışında, yazıları kapatmaz) ----------
            float chipOut = boxD * .5f + .055f;
            Chips(k, cxO + boxW * .40f, y + .001f, -chipOut, 5, HouseChip(ChipCols[0]));
            Chips(k, cxU - boxW * .36f, y + .001f, chipOut, 4, HouseChip(ChipCols[2]));

            // ---------- bardak ----------
            var cup = s.Part(OverUnderBoard.Cup, OverUnderBoard.CupAt(L, W));
            float r = OverUnderBoard.CupR, h = OverUnderBoard.CupH;
            cup.Lathe(new[] { P(0, 0), P(r * .84f, 0), P(r * .95f, .012f), P(r, .03f), P(r * .94f, .09f), P(r * .9f, h - .03f), P(r, h - .012f), P(r * .96f, h), P(r * .86f, h - .004f), P(r * .82f, h - .015f), P(r * .8f, .04f), P(0, .03f) }, 18,
                (i, _) => i is 0 or 2 or 9 or 10 ? Pal.Gold : Pal.LeatherDark);
            cup.Lathe(new[] { P(r * .95f, .02f), P(r * 1.01f, .026f), P(r * 1.01f, .036f), P(r * .94f, .042f) }, 18, Pal.Gold);
            cup.Lathe(new[] { P(r * .91f, h - .042f), P(r * 1.01f, h - .036f), P(r * 1.01f, h - .024f), P(r * .94f, h - .018f) }, 18, Pal.Gold);

            // ---------- zarlar ----------
            for (int i = 0; i < 2; i++)
            {
                var die = s.Part(i == 0 ? OverUnderBoard.Die0 : OverUnderBoard.Die1, OverUnderBoard.DieAt(i, L, W));
                Die(die, OverUnderBoard.DieR);
            }

            // ---------- kazanan tarafın ışığı ----------
            var gu = s.Part(OverUnderBoard.GlowUnder, V(cxU, y + .006f, 0)); gu.S = Sub.Glow; GlowFrame(gu, boxW, boxD, .016f);
            var go = s.Part(OverUnderBoard.GlowOver, V(cxO, y + .006f, 0)); go.S = Sub.Glow; GlowFrame(go, boxW, boxD, .016f);
            var g7 = s.Part(OverUnderBoard.Glow7, V(0, y + .006f, 0)); g7.S = Sub.Glow; GlowRing(g7, cr, .012f);

            // ---------- koltuklar, bahisler ve krupiye ----------
            int n = s.SeatCount(3, 3); bool chair = s.d.variant == 0;
            var seat0 = V(0, 0, -(W / 2 + .24f)); var seat1 = V(0, 0, W / 2 + .24f); var seat2 = V(-(L / 2 + .24f), 0, 0);
            var seats = new[] { seat0, seat1, seat2 }; var yaws = new[] { 0f, 180f, 90f };
            var lo = new Vector2(-L / 2, -W / 2); var hi = new Vector2(L / 2, W / 2);
            Pal fabric = s.A == Pal.FeltRed ? Pal.Red : s.FabricOf(); int look = Look(s.d);
            for (int i = 0; i < n; i++)
            {
                if (chair) { NewChair(k, seats[i], yaws[i], fabric, Pal.WoodDark, look); s.Seat(seats[i], yaws[i], .43f, SeatKind.Table); }
                else { NewStool(k, seats[i], yaws[i], fabric, .44f, true, look); s.Seat(seats[i], yaws[i], .45f, SeatKind.Table); }
                CoverSeat(ref lo, ref hi, new Vector2(seats[i].x, seats[i].z), yaws[i]);
                var stack = i == 0 ? V(0, y, -W / 2 + .15f) : i == 1 ? V(0, y, W / 2 - .15f) : V(-L / 2 + .15f, y, 0);
                var bet = i == 0 ? V(.075f, y, -W / 2 + .15f) : i == 1 ? V(-.075f, y, W / 2 - .15f) : V(-L / 2 + .15f, y, .075f);
                Bets(s, i, stack, bet);
            }
            s.Seat(V(L / 2 + .26f, 0, 0), -90, 0, SeatKind.Dealer);
            hi.x = Max(hi.x, L / 2 + .30f); hi.y = Max(hi.y, W / 2 + .30f); lo.y = Min(lo.y, -W / 2 - .30f);
            s.o.bank = V(L / 2 - .22f, y + .02f, 0);
            s.o.layout = new Rect(-boxW / 2, -boxD / 2, boxW, boxD);
            s.Foot(hi.x - lo.x, hi.y - lo.y, (lo.x + hi.x) / 2, (lo.y + hi.y) / 2);
            s.o.nav = new List<Rect> { new(-L / 2, -W / 2, L, W) };
            s.o.height = .95f;
        }
    }
}
