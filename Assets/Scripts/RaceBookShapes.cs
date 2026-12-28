using System.Collections.Generic;
using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Bahis salonunun altı ekranı (#1008): yarış, maç, oranlar; altında son kazananlar, günün maçları ve kazanan at.
    /// Değişmeyen yerler eşyanın modelindedir (Still), oyunda yalnız oynayanlar çizilir (Draw).
    public static class RaceWall
    {
        public static readonly ScreenFrame Glass = new() { at = new Vector3(0, 1.39f, .738f), w = 2.46f, h = 1.111f, cols = 186, rows = 84 };
        /// Bir ekranın eni ve iki ekranın arası, piksel. Üst sıra High boyunda.
        public const int Wide = 58, Pitch = 64, Low = 32, Up = 40, High = 44;
        const int Finish = 50, Lane = 4;
        static readonly Pal[] silks = { Pal.Red, Pal.Blue, Pal.Yellow, Pal.White, Pal.Purple, Pal.Leaf }, coats = { Pal.Leather, Pal.LeatherDark, Pal.Charcoal, Pal.Leather, Pal.Black, Pal.LeatherDark };
        static readonly string[][] gallop =
        {
            new[] { "...ss..h.", "hhhsshhhh", ".hhhhhh..", "h..h..h.h" },
            new[] { "...ss..h.", "hhhsshhhh", ".hhhhhh..", ".hh..hh.." }
        };
        static readonly (string home, string away, string at)[] matches = { ("HARBOR", "MARKET", "21.00"), ("COAST", "UNITED", "22.30"), ("ROVERS", "CITY", "23.15") };

        static void Left(ScreenCanvas c, string text, float x, float y, float size, Pal ink, int layer) => c.Text(text, x, y, ScreenCanvas.Width(text) * size, size, ink, layer);
        static void Right(ScreenCanvas c, string text, float x, float y, float size, Pal ink, int layer) => c.Text(text, x - ScreenCanvas.Width(text) * size, y, ScreenCanvas.Width(text) * size, size, ink, layer);
        static float Row(int horse) => Up + High - 12.5f - horse * 5.8f;

        internal static void Still(MeshKit k)
        {
            var c = new ScreenCanvas(Glass);
            // yarış: gök, ağaçlar, çim, pist
            c.Box(0, Up, Wide, High, Pal.GlowBlue, 0);
            for (int i = 0; i < 8; i++) c.Box(i * 8 - 1, Up + 32, 7, 3 + i * 5 % 4, Pal.GreenDark, 1);
            c.Box(0, Up, Wide, 33, Pal.Leaf, 1);
            c.Box(0, Up + 3, Wide, Lane * 6 + 3, Pal.WoodLight, 2);
            for (int i = 0; i < 2; i++) c.Box(0, Up + 2.5f + i * (Lane * 6 + 3), Wide, 1, Pal.White, 3);
            for (int i = 0; i < Lane * 3; i++) c.Box(Finish + i % 2, Up + 4 + i * 2, 1, 2, Pal.White, 3);
            // maç: saha
            float x = Pitch;
            for (int i = 0; i < 6; i++) c.Box(x + i * Wide / 6f, Up, Wide / 6f, High, i % 2 == 0 ? Pal.FeltGreen : Pal.Leaf, 0);
            void Line(float a, float b, float w, float h) => c.Box(x + a, Up + b, w, h, Pal.White, 1);
            Line(3, 3, 52, 1); Line(3, 40, 52, 1); Line(3, 3, 1, 38); Line(54, 3, 1, 38); Line(28.5f, 3, 1, 38);
            foreach (int e in new[] { 0, 1 }) { Line(e * 43 + 3, 12, 9, 1); Line(e * 43 + 3, 31, 9, 1); Line(e * 34 + 11.5f, 12, 1, 20); }
            for (int i = 0; i < 16; i++) { float a = i * PI / 8; Line(28.5f + Cos(a) * 7, 21.5f + Sin(a) * 7, 1.4f, 1.4f); }
            // oranlar
            x = Pitch * 2;
            c.Box(x, Up, Wide, High, Pal.Black, 0);
            c.Text("TO WIN", x, Up + High - 4.5f, Wide, 1, Pal.GlowWarm, 1);
            for (int i = 0; i < RaceBookPack.Horses.Length; i++)
            {
                c.Box(x + 3, Row(i) - 1.7f, 3.4f, 3.4f, silks[i], 2);
                Left(c, RaceBookPack.Horses[i], x + 9, Row(i), .82f, Pal.White, 3);
                Right(c, RaceBookPack.Odds[i] + "/1", x + Wide - 3, Row(i), .82f, Pal.GlowGreen, 3);
            }
            // alt sıra
            for (int i = 0; i < 3; i++) c.Box(i * Pitch, 0, Wide, Low, Pal.Black, 0);
            c.Text("RESULTS", 0, Low - 4.5f, Wide, 1, Pal.GlowWarm, 1);
            c.Text("TONIGHT", Pitch, Low - 4.5f, Wide, 1, Pal.GlowWarm, 1);
            c.Text("WINNER", Pitch * 2, Low - 4.5f, Wide, 1, Pal.GlowWarm, 1);
            for (int i = 0; i < matches.Length; i++)
            {
                float y = Low - 12.5f - i * 6.5f;
                Left(c, matches[i].home, Pitch + 3, y, .66f, Pal.White, 1);
                c.Box(Pitch + 21, y - .4f, 2, .8f, Pal.Gray, 1);
                Left(c, matches[i].away, Pitch + 25, y, .66f, Pal.White, 1);
                Right(c, matches[i].at, Pitch + Wide - 2, y, .66f, Pal.GlowGreen, 1);
            }
            c.Into(k);
        }

        public static void Draw(ScreenCanvas c, RaceBookRound r, float t)
        {
            bool still = Effects.Fewer;
            for (int i = RaceBookPack.Odds.Length - 1; i >= 0; i--)
            {
                int n = i;
                float along = r?.Along(i) ?? 0, nose = 12 + (Finish - 12) * along;
                bool runs = r is { Winner: >= 0, Told: false } && !still;
                var frame = gallop[runs ? (int)(t * 9 + i * .7f) % 2 : 0];
                c.Sprite(frame, nose - 9, Up + 4 + (5 - i) * Lane, 1, p => p == 's' ? silks[n] : coats[n], 4 + i);
            }
            // maç: iki takım yavaşça gezer, top aralarında
            float clock = still || r == null ? 0 : t;
            for (int i = 0; i < 10; i++)
            {
                float a = i * 2.4f, x = 8 + i % 5 * 10 + Sin(clock * .9f + a) * 2.5f, y = 9 + i * 7 % 27 + Cos(clock * .7f + a) * 2;
                c.Box(Pitch + x, Up + y, 2, 2, i < 5 ? Pal.Red : Pal.White, 3);
            }
            c.Box(Pitch + 29 + Sin(clock * 1.7f) * 16, Up + 21 + Sin(clock * 2.6f) * 11, 1.6f, 1.6f, Pal.Yellow, 4);

            bool told = r is { Told: true };
            if (told) c.Box(Pitch * 2 + 1, Row(r.Winner) - 2.9f, Wide - 2, 5.8f, Pal.GreenDark, 1);
            var last = r?.Last;
            for (int i = 0; last != null && i < last.Count; i++)
            {
                float y = Low - 11.5f - i * 5.6f;
                c.Box(3, y - 1.6f, 3.2f, 3.2f, silks[last[i]], 1);
                Left(c, RaceBookPack.Horses[last[i]], 9, y, .8f, i == 0 && told ? Pal.GlowGreen : Pal.White, 1);
            }
            if (!told) { bool runs = r is { Winner: >= 0 }; c.Text(runs ? "RUNNING" : "NEXT RACE", Pitch * 2 + 4, 12, Wide - 8, 1.1f, runs ? Pal.GlowWarm : Pal.Gray, 1); return; }
            c.Text(RaceBookPack.Horses[r.Winner], Pitch * 2 + 2, 17, Wide - 4, 1.4f, Pal.White, 1);
            c.Text(RaceBookPack.Odds[r.Winner] + "/1", Pitch * 2, 7, Wide, 1.4f, Pal.GlowGreen, 1);
        }
    }

    public static partial class Shapes
    {
        /// Bahis salonunun gişesi (docs/gorseller/atmosfer/g_racebook.webp): maun duvarda altı ekran, önünde üç masa ve koltuk. Sırtı duvara dayanır (WallBacked).
        public static void RaceBook(Shape s)
        {
            var k = s.k;
            const float wide = 2.66f, back = .88f, high = 2.06f, desk = -.02f, top = .76f;
            // duvar
            k.Box(V(0, high / 2, back - .05f), V(wide, high, .1f), s.B, .012f);
            k.Box(V(0, .06f, back - .06f), V(wide + .02f, .12f, .14f), Pal.WoodBlack, .008f);
            k.Rod(V(-wide / 2, high + .01f, back - .05f), V(wide / 2, high + .01f, back - .05f), .028f, Pal.Gold, 10);
            // ekranların kasası
            float px = RaceWall.Glass.w / RaceWall.Glass.cols;
            for (int i = 0; i < 6; i++)
            {
                bool up = i < 3;
                float h = (up ? RaceWall.High : RaceWall.Low) * px, y = RaceWall.Glass.at.y - RaceWall.Glass.h / 2 + (up ? RaceWall.Up * px : 0) + h / 2;
                k.Box(V((i % 3 - 1) * RaceWall.Pitch * px, y, back - .12f), V(RaceWall.Wide * px + .05f, h + .05f, .04f), Pal.Black, .008f);
            }
            RaceWall.Still(k);
            var live = new ScreenCanvas(RaceWall.Glass);
            RaceWall.Draw(live, null, 0);
            live.Into(s.Part(RaceBookRound.Board, Vector3.zero));

            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * .87f;
                k.Box(V(x, .36f, desk), V(.72f, .72f, .42f), s.B, .012f);
                foreach (int e in new[] { -1, 1 }) k.Box(V(x + e * .17f, .38f, desk - .213f), V(.28f, .5f, .012f), Pal.WoodDark, .004f);
                k.Box(V(x, top - .02f, desk), V(.8f, .045f, .5f), Pal.Charcoal, .01f);
                k.Box(V(x, top - .02f, desk - .252f), V(.78f, .02f, .008f), Pal.Gold, .002f);
                // masa lambası
                var lamp = V(x - .27f, top, desk + .12f);
                k.Cylinder(lamp + V(0, .035f, 0), .04f, .07f, Pal.Gold, 14, .008f);
                k.S = Sub.Glow;
                k.Push(lamp + V(0, .075f, 0));
                k.Lathe(new[] { P(.022f, 0), P(.055f, .17f), P(0, .17f) }, 14, Pal.GlowWarm);
                k.Pop();
                k.S = Sub.Palette;
                // küçük bilet ekranı
                k.Push(V(x + .24f, top + .1f, desk + .13f), Quaternion.Euler(12, 0, 0));
                k.Box(V(0, 0, 0), V(.2f, .15f, .025f), Pal.Black, .006f);
                k.S = Sub.Glow;
                for (int a = 0; a < 5; a++) for (int b = 0; b < 3; b++) k.Box(V((a - 2) * .034f, (b - 1) * .04f, -.014f), V(.024f, .026f, .004f), (a * 2 + b + i) % 4 == 0 ? Pal.GlowWarm : Pal.GlowBlue, 0);
                k.S = Sub.Palette;
                k.Pop();
                // kupon ve kalem
                k.Push(V(x + .02f, top + .005f, desk - .08f), Quaternion.Euler(0, 8 - i * 9, 0));
                k.Box(Vector3.zero, V(.15f, .004f, .1f), Pal.Cream, 0);
                k.Box(V(0, .003f, .03f), V(.11f, .003f, .012f), Pal.Red, 0);
                k.Pop();
                k.Rod(V(x + .13f, top + .01f, desk - .13f), V(x + .16f, top + .01f, desk - .03f), .006f, Pal.Yellow, 6);

                Bets(s, i, V(x - .2f, top + .003f, desk - .1f), V(x - .09f, top + .003f, desk - .04f));
                var glow = s.Part(RaceBookRound.Glow(i), V(x, top + .012f, desk - .215f));
                glow.S = Sub.Glow;
                glow.Box(Vector3.zero, V(.6f, .02f, .02f), Pal.GlowGreen, .003f);
                SeatAt(s, V(x, .0015f, desk - .56f), 0, s.A, true, SeatKind.Table);
            }
            s.o.bank = V(0, top, desk + .1f);
            s.Light(V(0, 1.7f, -.3f), Pal.GlowWarm, 2.8f, .9f);
            s.Foot(wide + .04f, back + .86f, 0, (back - .86f) / 2);
            s.o.nav = new List<Rect> { new(-wide / 2, desk - .26f, wide, back - desk + .26f) };
            s.o.height = high + .04f;
        }
    }
}
