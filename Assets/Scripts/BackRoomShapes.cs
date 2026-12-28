using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Arka odanın eşyaları: Hi-Lo, barbut, çarkıfelek ve kahvehaneden kalanlar.
    public static partial class Shapes
    {
        /// Yaldızsız, dört ayaklı kahvehane masası.
        static void PlainTable(MeshKit k, float L, float W, Pal felt, Pal wood)
        {
            var o = MeshKit.RoundRect(L, W, .1f, 5); const float y = Felt;
            k.Loft(o, new[] { P(-.03f, y - .1f), P(0, y - .09f), P(.004f, y - .012f), P(-.012f, y + .012f), P(-.07f, y + .012f), P(-.076f, y - .004f) }, wood, true, false); k.Loft(o, new[] { P(-.075f, y - .004f), P(-.076f, y) }, felt);
            for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) k.Box(V(a * (L / 2 - .13f), (y - .09f) / 2, b * (W / 2 - .13f)), V(.075f, y - .09f, .075f), wood, .012f);
            for (int b = -1; b <= 1; b += 2) k.Box(V(0, .16f, b * (W / 2 - .13f)), V(L - .28f, .045f, .04f), wood, .008f); for (int a = -1; a <= 1; a += 2) k.Box(V(a * (L / 2 - .13f), .16f, 0), V(.04f, .045f, W - .28f), wood, .008f);
        }

        public static void HiLo(Shape s)
        {
            if (GameMode.HouseEdge) { NewHiLo(s); return; }
            var k = s.k; float L = s.L, W = s.W, y = Felt; PlainTable(k, L, W, s.A, s.B);
            float w = Min(L - .22f, (W - .3f) * 2), dp = w / 2, z0 = -.05f; k.Decal("hilo", 0, y + .002f, z0, w, dp); float cz = z0 - .05f * dp, cs = Min(1.9f, dp * 2.1f);
            var f = s.Part("flip", V(0, y + .006f, cz)); f.Box(Vector3.zero, V(.075f * cs, .006f, .11f * cs), Pal.White, .001f); f.Decal("card2", 0, .0045f, 0, .07f * cs, .104f * cs); f.Print("cardback", V(0, -.0045f, 0), V(-.07f * cs, 0, 0), V(0, 0, .104f * cs), Vector3.down);
            float bz = W / 2 - .19f; k.Box(V(-.2f, y + .025f, bz), V(.1f, .05f, .14f), Pal.White, .004f); k.Decal("cardback", -.2f, y + .0515f, bz, .09f, .13f); BackMark(k, -.2f, y + .0518f, bz); for (int i = 0; i < 4; i++) Chips(k, .08f + i * .085f, y, bz, 3 + i * 3 % 5, HouseChip(ChipCols[i]));
            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero); // eski modların hiç değişmeyen fişleri; House Edge'de oyuncularınki, açılan kart ve yanan yer (TableBets)
            for (int i = 0; i < 2; i++) { Chips(still, -w * .33f + i * .08f, y + .002f, z0 - dp * .3f, 2 + i * 2, ChipCols[i + 1]); Chips(still, w * .3f + i * .08f, y + .002f, z0 - dp * .28f, 3 - i, ChipCols[4 - i]); }
            foreach (int c in Tycoon.TableThrow.Cards) HiLoCard(s.Part(Tycoon.TableThrow.Card(c), V(.0375f * cs + .006f, y + .006f, cz)), c, cs);
            s.o.layout = new Rect(-w / 2, z0 - dp / 2, w, dp); s.o.bank = V(.2f, y + .03f, bz); s.o.shoe = V(-.2f, y + .058f, bz); Mark(s, Tycoon.TableThrow.Mark, Tycoon.TableThrow.Side(s.o.layout, false, -1), y + .004f);
            int front = Max(1, FloorToInt((L - .3f) / .62f)), n = s.SeatCount(front + 2, front + 2); const float edge = .113f; // fişler LOW ve HIGH çizgisinin dışında, çuhanın kenarında
            for (int i = 0; i < n; i++)
            {
                if (i < front) { float x = (i - (front - 1) / 2f) * .64f; SeatAt(s, V(x, 0, -W / 2 - .2f), 0, s.FabricOf(), s.d.variant == 0, SeatKind.Table); Bets(s, i, V(x, y, -W / 2 + edge), V(x + .075f, y, -W / 2 + edge)); }
                else { int e = i == front ? -1 : 1; SeatAt(s, V(e * (L / 2 + .2f), 0, -.04f), -e * 90, s.FabricOf(), s.d.variant == 0, SeatKind.Table); Bets(s, i, V(e * (L / 2 - edge), y, -.04f), V(e * (L / 2 - edge), y, -.115f)); }
            }
            s.Seat(V(0, 0, W / 2 + .26f), 180, 0, SeatKind.Dealer); s.Foot(L + .84f, W + 1f, 0, .02f); s.o.height = .8f;
        }

        /// Kazanan tarafı çevreleyen ışık (TableThrow yerine koyar).
        static void Mark(Shape s, string kind, Rect r, float y)
        {
            var k = s.Part(kind, V(r.center.x, y, r.center.y)); k.S = Sub.Glow; const float t = .03f;
            for (int e = -1; e <= 1; e += 2) { k.Box(V(0, 0, e * (r.height - t) / 2), V(r.width, .008f, t), Pal.GlowWarm, .003f); k.Box(V(e * (r.width - t) / 2, 0, 0), V(t, .008f, r.height), Pal.GlowWarm, .003f); }
        }

        /// Hi-Lo'nun açılan kartı. 7, 10 ve papazın yüzü baskıda var, ötekilerin sayısı çizgiyle yazılır.
        static void HiLoCard(MeshKit f, int number, float cs)
        {
            f.Box(Vector3.zero, V(.075f * cs, .006f, .11f * cs), Pal.White, .001f); f.Print("cardback", V(0, -.0045f, 0), V(-.07f * cs, 0, 0), V(0, 0, .104f * cs), Vector3.down);
            int print = number switch { 7 => 2, 10 => 3, 13 => 1, _ => -1 }; if (print >= 0) { f.Decal("card" + print, 0, .0045f, 0, .07f * cs, .104f * cs); return; }
            var ink = number % 2 == 0 ? Pal.Black : Pal.WheelRed;
            f.Push(Matrix4x4.TRS(V(0, .003f, 0), Quaternion.identity, V(cs, .25f * cs, cs))); f.Tube(System.Array.ConvertAll(DigitOf(number), p => V(p.x * .036f, 0, -.004f + p.y * .044f)), .0038f, ink, 6);
            if (ink == Pal.Black) f.Cylinder(V(0, 0, -.027f), .012f, .004f, ink, 14, .001f); else { f.Push(V(0, 0, -.027f), 45); f.Box(Vector3.zero, V(.018f, .008f, .018f), ink, .001f); f.Pop(); }
            f.Pop();
        }
        /// Sayının çizgisi: x ortadan, y alttan, boyu 1.
        static Vector2[] DigitOf(int n) => n switch
        {
            2 => new[] { P(-.3f, .76f), P(-.2f, .93f), P(0, 1), P(.2f, .93f), P(.3f, .74f), P(.22f, .5f), P(-.32f, 0), P(.34f, 0) },
            3 => new[] { P(-.3f, .86f), P(-.12f, .99f), P(.12f, .99f), P(.28f, .84f), P(.24f, .64f), P(.02f, .54f), P(.26f, .43f), P(.32f, .22f), P(.16f, .03f), P(-.1f, 0), P(-.32f, .14f) },
            5 => new[] { P(.28f, 1), P(-.22f, 1), P(-.28f, .54f), P(-.05f, .64f), P(.2f, .56f), P(.32f, .32f), P(.2f, .06f), P(-.08f, 0), P(-.32f, .12f) },
            _ => new[] { P(.28f, .6f), P(.1f, .44f), P(-.14f, .46f), P(-.3f, .66f), P(-.22f, .9f), P(0, 1), P(.22f, .92f), P(.3f, .68f), P(.22f, .3f), P(0, 0) } // 9
        };

        static void Die(MeshKit k, float r)
        {
            k.Box(Vector3.zero, V(r * 2, r * 2, r * 2), Pal.White, r * .3f); float q = r * .5f, e = r * 1.0f, d = r * .19f; void Dot(Vector3 p, Vector3 n) => k.Ellipsoid(p, V(n.x != 0 ? d * .3f : d, n.y != 0 ? d * .3f : d, n.z != 0 ? d * .3f : d), Pal.Black, 6, 4);
            Dot(V(0, e, 0), Vector3.up); foreach (var (a, b) in new[] { (-q, -q), (q, q), (-q, q), (q, -q), (-q, 0f), (q, 0f) }) Dot(V(a, -e, b), Vector3.up); foreach (var (a, b) in new[] { (-q, -q), (q, q) }) Dot(V(e, a, b), Vector3.right); foreach (var (a, b) in new[] { (-q, -q), (q, q), (-q, q), (q, -q), (0f, 0f) }) Dot(V(-e, a, b), Vector3.right); foreach (var (a, b) in new[] { (-q, -q), (q, q), (0f, 0f) }) Dot(V(a, b, e), Vector3.forward); foreach (var (a, b) in new[] { (-q, -q), (q, q), (-q, q), (q, -q) }) Dot(V(a, b, -e), Vector3.forward);
        }

        public static void Barbut(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W, y = Felt, rim = y + .15f; const float t = .06f;
            // kasa tahtasından çakılmış yüksek kenarlı masa
            foreach (var (n, len, yaw) in new[] { (V(0, 0, -W / 2 + t / 2), L, 0f), (V(0, 0, W / 2 - t / 2), L, 180f), (V(-L / 2 + t / 2, 0, 0), W - t * 2, 90f), (V(L / 2 - t / 2, 0, 0), W - t * 2, 270f) })
            {
                k.Push(n, yaw); for (int i = 0; i < 3; i++) k.Box(V(0, y - .2f + i * .125f, 0), V(len, .115f, t), i == 1 ? s.B : s.B == Pal.WoodDark ? Pal.WoodMid : s.B, .01f); k.Box(V(0, rim + .005f, 0), V(len + .02f, .035f, t + .035f), Pal.WoodBlack, .01f); k.Box(V(0, y + .06f, t / 2 + .004f), V(len - .04f, .13f, .012f), s.A, .003f); k.Pop();
            }
            k.Box(V(0, y - .02f, 0), V(L - t, .04f, W - t), s.A, .004f); for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) { k.Box(V(a * (L / 2 - .1f), rim / 2, b * (W / 2 - .1f)), V(.09f, rim - .02f, .09f), Pal.WoodDark, .012f); }
            for (int a = -1; a <= 1; a += 2) k.Rod(V(a * (L / 2 - .1f), .1f, -W / 2 + .12f), V(a * (L / 2 - .1f), y - .22f, W / 2 - .12f), .022f, Pal.WoodDark, 6);
            float w = Min(L - .3f, (W - .24f) * 2), dp = w / 2; k.Decal("barbut", 0, y + .003f, 0, w, dp); for (int i = 0; i < 2; i++) Die(s.Part("die" + i, V(-.12f + i * .15f, y + .038f, .02f - i * .05f)), Tycoon.TableThrow.DieHalf);
            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero); // örtüdeki fişler: eski modlarda hep aynı, House Edge'de oyuncularınki kenarda durur (TableBets)
            for (int i = 0; i < 6; i++) Chips(still, -w * .42f + i * w * .15f, y + .003f, (i % 2 == 0 ? -1 : 1) * dp * .33f, 1 + i * 3 % 4, ChipCols[i]); for (int i = 0; i < 5; i++) Chips(k, -.2f + i * .09f, rim + .022f, W / 2 - t / 2, 2 + i % 3, HouseChip(ChipCols[(i + 2) % 6]));
            s.o.layout = new Rect(-w / 2, -dp / 2, w, dp); s.o.bank = V(-.02f, rim + .03f, W / 2 - t / 2); Mark(s, Tycoon.TableThrow.Mark, Tycoon.TableThrow.Side(s.o.layout, true, -1), y + .005f); Mark(s, Tycoon.TableThrow.SevenMark, Tycoon.TableThrow.Field(s.o.layout, true, 7), y + .005f);
            int front = Max(2, FloorToInt((L - .2f) / .52f)), nS = s.SeatCount(front + 2, front + 2); const float edge = .035f; float ry = rim + .022f; // fişler ahşap kenarın üstünde: çuhada dursa kenarın arkasında kalırdı
            for (int i = 0; i < nS; i++)
            {
                if (i < front) { float x = (i - (front - 1) / 2f) * .54f; s.Seat(V(x, 0, -W / 2 - .24f), 0, 0, SeatKind.Table); Bets(s, i, V(x, ry, -W / 2 + edge), V(x + .075f, ry, -W / 2 + edge)); }
                else { int e = i == front ? -1 : 1; s.Seat(V(e * (L / 2 + .24f), 0, 0), -e * 90, 0, SeatKind.Table); Bets(s, i, V(e * (L / 2 - edge), ry, 0), V(e * (L / 2 - edge), ry, -.075f)); }
            }
            s.Seat(V(0, 0, W / 2 + .26f), 180, 0, SeatKind.Dealer); s.Foot(L + .9f, W + 1f, 0, .0f); s.o.height = .95f;
        }

        /// Çarkın yüzü: 12'den sağa doğru on altı dilim (FortuneWheel.Slices), kırmızı göbek ve yıldız. Renk ve sayılar öndeki bahis kutularının baskısıdır.
        static void WheelFace(MeshKit k, float r, float z)
        {
            const float inner = .45f, line = .003f; // dilimlerin arasından tahta görünür
            var cloth = PrintAtlas.Get("bets"); var p = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            // baskıdaki yer: kutunun içinde, 512 x 128'lik resmin noktasıyla
            Vector2 At(int box, float x, float y) => new(cloth.x + (8 + box * 99.5f + x) / 512 * cloth.width, cloth.yMax - y / 128 * cloth.height);
            Vector3 Out(float a, float far, float side = 0) => V(Sin(a) * far + Cos(a) * side, Cos(a) * far - Sin(a) * side, z);
            void Quad(params int[] i) { int o = p.Count - i.Length; for (int n = 1; n + 1 < i.Length; n++) tri.AddRange(new[] { o, o + n, o + n + 1 }); }
            for (int i = 0; i < Tycoon.FortuneWheel.Slices.Length; i++)
            {
                float mid = i * 22.5f * Deg2Rad, half = 11.25f * Deg2Rad; int box = Tycoon.FortuneWheel.BoxOf(Tycoon.FortuneWheel.Slices[i]);
                p.AddRange(new[] { Out(mid - half, r * inner, line), Out(mid - half, r, line), Out(mid - half / 2, r), Out(mid, r), Out(mid + half / 2, r), Out(mid + half, r, -line), Out(mid + half, r * inner, -line) });
                for (int n = 0; n < 7; n++) uv.Add(At(box, 46, 28));
                Quad(0, 1, 2, 3, 4, 5, 6);
                // sayı: kutunun ortası, zemini dilimle aynı renk
                const float w = .078f, h = .065f; float at = r * .79f;
                foreach (var (x, y) in new[] { (-1, -1), (-1, 1), (1, 1), (1, -1) }) { p.Add(Out(mid, at + y * h, x * w) + V(0, 0, -.001f)); uv.Add(At(box, 46 + x * 36, 64 - y * 30)); }
                Quad(0, 1, 2, 3);
            }
            var old = k.S; k.S = Sub.Print; k.Raw(p, uv, tri, Vector3.back); k.S = old;
            void Disc(float far, float dz, Pal c) { var o = new List<Vector3> { V(0, 0, z - dz) }; var u = new List<Vector2>(); var t = new List<int>(); for (int i = 0; i < 32; i++) { float a = i * PI / 16; o.Add(V(Sin(a) * far, Cos(a) * far, z - dz)); t.AddRange(new[] { 0, i + 1, (i + 1) % 32 + 1 }); } foreach (var _ in o) u.Add(Palette.UV(c)); k.Raw(o, u, t, Vector3.back); }
            k.S = Sub.Palette; Disc(r * .465f, .001f, Pal.Gold); Disc(r * .43f, .002f, Pal.RedDark);
            var star = new List<Vector3> { V(0, 0, z - .003f) }; var gold = new List<Vector2> { Palette.UV(Pal.Gold) }; var fan = new List<int>();
            for (int i = 0; i < 10; i++) { float a = i * PI / 5, far = r * (i % 2 == 0 ? .28f : .118f); star.Add(V(Sin(a) * far, Cos(a) * far, z - .003f)); gold.Add(Palette.UV(Pal.Gold)); fan.AddRange(new[] { 0, i + 1, (i + 1) % 10 + 1 }); }
            k.Raw(star, gold, fan, Vector3.back); k.S = old;
        }

        public static void Fortune(Shape s)
        {
            var k = s.k; float L = s.L, y = Felt, zw = .34f, cy = 1.32f; const float R = .62f;
            var w = s.Part(Tycoon.FortuneWheel.Part, V(0, cy, zw - .03f));
            if (GameMode.HouseEdge)
            {
                // hazır model (#998): duran ayaklar ve ibre, dönen çark; dilimlerin resmi oyunun
                k.Push(V(0, 0, zw - .06f)); k.Model(ModelFile.Get("fortunestand"), n => ModelColour(s, n)); k.Pop();
                w.Model(ModelFile.Get("fortunewheel"), n => ModelColour(s, n)); WheelFace(w, R - .012f, -.007f);
            }
            else
            {
                for (int e = -1; e <= 1; e += 2) { k.Box(V(e * .3f, .04f, zw), V(.12f, .08f, .62f), s.B, .02f); k.Rod(V(e * .3f, .06f, zw + .05f), V(e * .06f, cy, zw + .06f), .04f, s.B, 8); } k.Rod(V(0, cy, zw + .1f), V(0, cy, zw - .06f), .05f, Pal.Gold, 12);
                w.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); w.Lathe(new[] { P(0, -.035f), P(R, -.035f), P(R + .04f, -.02f), P(R + .045f, .012f), P(R + .01f, .03f), P(R - .005f, .016f), P(0, .016f) }, 40, (i, _) => i is >= 1 and <= 4 ? Pal.Gold : Pal.WoodDark, 1, 1, 50); w.Pop();
                WheelFace(w, R - .012f, -.019f); for (int i = 0; i < 16; i++) { float a = (i * 22.5f + 11.25f) * Deg2Rad; w.Rod(V(Sin(a) * (R - .02f), Cos(a) * (R - .02f), -.01f), V(Sin(a) * (R - .02f), Cos(a) * (R - .02f), -.06f), .012f, Pal.Gold, 6); }
                k.Push(V(0, cy + R + .1f, zw - .06f), Quaternion.Euler(0, 0, 180)); k.Lathe(new[] { P(0, 0), P(.05f, 0), P(.035f, .06f), P(0, .15f) }, 10, Pal.Red); k.Pop(); k.Box(V(0, cy + R + .13f, zw + .03f), V(.1f, .06f, .2f), Pal.Gold, .015f); k.Rod(V(0, cy, zw + .1f), V(0, cy + R + .12f, zw + .1f), .03f, s.B, 8);
                var old = k.S; k.S = Sub.Glow; for (int i = 0; i < 5; i++) { float a = (i - 2) * 16 * Deg2Rad; if (i != 2) k.Ellipsoid(V(Sin(a) * (R + .11f), cy + Cos(a) * (R + .11f), zw + .05f), Vector3.one * .024f, i % 2 == 0 ? Pal.GlowRed : Pal.GlowWarm, 8, 6); } k.S = old;
            }
            // öndeki bahis tezgâhı
            float zc = -.62f; var o = MeshKit.RoundRect(L, .5f, .1f, 5).Move(0, zc); k.Loft(MeshKit.RoundRect(L - .1f, .4f, .08f, 5).Move(0, zc), new[] { P(0, 0), P(0, .06f), P(-.03f, .07f), P(-.03f, y - .06f) }, i => i == 0 ? Pal.Gold : s.B, false, false); k.Loft(o, new[] { P(-.03f, y - .07f), P(0, y - .05f), P(0, y), P(-.012f, y + .012f), P(-.05f, y + .012f), P(-.055f, y - .002f) }, s.B, true, false); k.Loft(o, new[] { P(-.054f, y - .002f), P(-.055f, y) }, s.A);
            float bw = Min(L - .24f, 1.5f); k.Decal("bets", 0, y + .003f, zc - .02f, bw, bw / 4);
            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero); // eski modların sabit fişleri; House Edge'de oyuncuların fişleri, bahisleri ve yanan kutular (TableBets, FortuneWheel)
            for (int i = 0; i < 4; i++) Chips(still, -bw * .4f + i * bw * .25f, y + .004f, zc + (i % 2 == 0 ? -.05f : .06f), 1 + i * 2 % 4, ChipCols[i]);
            float bd = bw / 4f; s.o.layout = new Rect(-bw / 2f, zc - .02f - bd / 2f, bw, bd); s.o.bank = V(0, y + .02f, zc + .18f);
            int max = Max(2, FloorToInt((L - .1f) / .5f)), n = s.SeatCount(max, max);
            for (int i = 0; i < n; i++)
            {
                float sx = (i - (n - 1) / 2f) * Min(.56f, (L - .3f) / Max(1, n - 1));
                SeatAt(s, V(sx, 0, zc - .47f), 0, s.FabricOf(), s.d.variant == 1, SeatKind.Table);
                Bets(s, i, V(sx - .04f, y, zc - .195f), V(sx + .04f, y, zc - .195f));
            }
            // kazanan dilimi çevreleyen yeşil ışık, slotun kazanç çizgisi gibi (FortuneWheel yakar): üstte 12 hizasındaki 22.5 derecelik dilim
            var g = s.Part(Tycoon.FortuneWheel.SliceGlow, V(0, cy, zw - .03f)); g.S = Sub.Glow; const float gz = -.027f;
            Vector3 Rim(float a, float r) => V(Sin(a) * r, Cos(a) * r, gz);
            foreach (int e in new[] { -1, 1 }) { float a = e * 11.25f * Deg2Rad; g.Rod(Rim(a, R * .44f), Rim(a, R * .98f), .02f, Pal.GlowGreen, 6); }
            var outer = new Vector3[6]; for (int i = 0; i <= 5; i++) outer[i] = Rim(Lerp(-11.25f, 11.25f, i / 5f) * Deg2Rad, R * .98f); g.Tube(outer, .022f, Pal.GlowGreen, 8, false);
            var inner = new Vector3[6]; for (int i = 0; i <= 5; i++) inner[i] = Rim(Lerp(-11.25f, 11.25f, i / 5f) * Deg2Rad, R * .44f); g.Tube(inner, .018f, Pal.GlowGreen, 8, false);
            g.Ellipsoid(V(0, R + .01f, -.045f), Vector3.one * .032f, Pal.GlowWarm, 10, 8);
            Mark(s, Tycoon.FortuneWheel.BoxGlow, Tycoon.FortuneWheel.Box(s.o.layout, 0), y + .006f);
            s.Seat(V(L / 2 - .2f, 0, -.08f), 180, 0, SeatKind.Dealer); s.Light(V(0, 1.9f, -.35f), Pal.GlowWarm, 2.6f, 1.2f); s.Foot(L, 2.02f, 0, -.35f); s.o.height = 2.05f;
        }

        // ---------- kahvehaneden kalanlar ----------

        static void TeaGlass(MeshKit k, float x, float y, float z) { k.Lathe(new[] { P(0, 0), P(.04f, 0), P(.044f, .006f), P(0, .006f) }.Shift(x, y, z, k), 12, Pal.White); EndShift(k); k.Lathe(new[] { P(0, 0), P(.017f, 0), P(.021f, .02f), P(.015f, .038f), P(.022f, .06f), P(0, .06f) }.Shift(x, y + .006f, z, k), 10, Pal.RedDark); EndShift(k); var old = k.S; k.S = Sub.Glass; k.Lathe(new[] { P(.019f, 0), P(.023f, .02f), P(.017f, .038f), P(.026f, .074f) }.Shift(x, y + .006f, z, k), 10, Pal.White); EndShift(k); k.S = old; }

        /// Boş ince belli. down: ters çevrilmiş, yeni yıkanmış.
        static void EmptyTea(MeshKit k, float x, float y, float z, bool down = false)
        {
            k.Push(V(x, y + (down ? .074f : 0), z), Quaternion.Euler(down ? 180 : 0, 0, 0)); k.Lathe(new[] { P(.017f, 0), P(.018f, .008f), P(0, .008f) }, 10, Pal.LightGray); k.Lathe(new[] { P(.0245f, .069f), P(.028f, .072f), P(.025f, .074f) }, 10, Pal.White);
            var old = k.S; k.S = Sub.Glass; k.Lathe(new[] { P(.019f, 0), P(.023f, .02f), P(.017f, .038f), P(.026f, .074f) }, 10, down ? Pal.MirrorBlue : Pal.White); k.S = old; k.Pop();
        }
        static void Saucers(MeshKit k, float x, float y, float z, int count) { for (int i = 0; i < count; i++) { k.Push(V(x + i % 2 * .003f, y + i * .009f, z)); k.Lathe(new[] { P(0, 0), P(.03f, 0), P(.044f, .008f), P(.04f, .009f), P(0, .004f) }, 14, i % 3 == 2 ? Pal.RedDark : Pal.White); k.Pop(); } }

        /// Bakır semaver, tepesinde küçük demliği.
        static void Samovar(MeshKit k, float x, float y, float z)
        {
            k.Push(V(x, y, z), 180); k.Lathe(new[] { P(0, 0), P(.062f, 0), P(.066f, .012f), P(.036f, .03f), P(.034f, .05f), P(.074f, .085f), P(.086f, .15f), P(.078f, .215f), P(.05f, .24f), P(.054f, .25f), P(.054f, .262f), P(.03f, .272f), P(0, .272f) }, 22, (i, _) => i is 1 or 9 or 10 ? Pal.Gold : Pal.Copper);
            for (int e = -1; e <= 1; e += 2) k.Tube(new[] { V(e * .078f, .2f, 0), V(e * .115f, .195f, 0), V(e * .115f, .135f, 0), V(e * .084f, .125f, 0) }, .008f, Pal.WoodBlack, 6);
            k.Rod(V(0, .095f, -.07f), V(0, .088f, -.125f), .01f, Pal.Gold, 7); k.Rod(V(0, .09f, -.118f), V(0, .066f, -.12f), .008f, Pal.Gold, 6); k.Rod(V(-.018f, .112f, -.1f), V(.018f, .112f, -.1f), .006f, Pal.Gold, 6);
            k.Lathe(new[] { P(0, .272f), P(.03f, .272f), P(.042f, .295f), P(.036f, .325f), P(.014f, .338f), P(0, .345f) }, 14, Pal.White); k.Ellipsoid(V(0, .35f, 0), Vector3.one * .009f, Pal.RedDark, 6, 4);
            k.Tube(new[] { V(.036f, .295f, 0), V(.06f, .305f, 0), V(.068f, .328f, 0) }, .007f, Pal.White, 6); k.Tube(new[] { V(-.036f, .32f, 0), V(-.062f, .315f, 0), V(-.038f, .29f, 0) }, .005f, Pal.White, 5); k.Pop();
        }

        /// Tezgâha gömülü lavabo: kenarı, dibi, kuğu boyunlu musluğu, içinde kirli bardak; önünden havlu sarkar. front: tezgâhın ön kenarı.
        static void Sink(MeshKit k, float x, float y, float z, float front)
        {
            const float w = .34f, d = .27f, t = .022f, rim = .024f; k.Box(V(x, y + .003f, z), V(w - t, .006f, d - t), Pal.SteelDark, .002f);
            for (int e = -1; e <= 1; e += 2) { k.Box(V(x + e * (w - t) / 2, y + rim / 2, z), V(t, rim, d), Pal.Steel, .006f); k.Box(V(x, y + rim / 2, z + e * (d - t) / 2), V(w, rim, t), Pal.Steel, .006f); }
            k.Cylinder(V(x, y + .006f, z), .018f, .003f, Pal.Black, 10, .001f); EmptyTea(k, x - .09f, y + .006f, z + .04f); Saucers(k, x + .08f, y + .006f, z - .04f, 2);
            float b = z - d / 2 - .02f; /* musluk karşı kenarda, ağzı çaycıya bakar */ k.Cylinder(V(x, y, b), .024f, .018f, Pal.Steel, 12, .004f); k.Tube(new[] { V(x, y, b), V(x, y + .17f, b), V(x, y + .205f, b + .03f), V(x, y + .205f, b + .075f), V(x, y + .175f, b + .1f) }, .011f, Pal.Steel, 8);
            for (int e = -1; e <= 1; e += 2) { k.Rod(V(x + e * .055f, y, b), V(x + e * .055f, y + .035f, b), .008f, Pal.Steel, 6); k.Ellipsoid(V(x + e * .055f, y + .042f, b), V(.017f, .01f, .017f), e < 0 ? Pal.Red : Pal.Blue, 8, 6); }
            float tx = x + .02f; k.Box(V(tx, y + .006f, front + .017f), V(.17f, .012f, .054f), Pal.White, .005f); k.Box(V(tx, y - .1f, front - .009f), V(.17f, .22f, .016f), Pal.White, .006f); foreach (float h in new[] { -.15f, -.175f }) k.Box(V(tx, y + h, front - .0105f), V(.172f, .012f, .016f), Pal.RedDark, .002f);
        }

        /// Raftaki öbek: bakır tepside üç dolu çay.
        static void TeaTray(MeshKit k, float x, float y, float z)
        {
            k.Push(V(x, y, z)); k.Lathe(new[] { P(0, 0), P(.092f, 0), P(.1f, .014f), P(.094f, .014f), P(.086f, .006f), P(0, .006f) }, 20, Pal.Copper); k.Pop();
            for (int i = 0; i < 3; i++) { float a = (i * 120 + 180) * Deg2Rad; TeaGlass(k, x + Sin(a) * .05f, y + .006f, z + Cos(a) * .05f); }
        }
        /// Üst üste ve yan yana çay kutuları: kapağı koyu, ortasında açık renk etiketi.
        static void TeaBoxes(MeshKit k, float x, float y, float z, Pal a, Pal b, Pal c)
        {
            void One(float dx, float dy, float w, float h, float yaw, Pal p) { k.Push(V(x + dx, y + dy, z), yaw); k.Box(V(0, h / 2, 0), V(w, h, .085f), p, .006f); k.Box(V(0, h * .52f, -.043f), V(w * .62f, h * .46f, .004f), Pal.Cream, .001f); k.Pop(); }
            One(-.048f, 0, .085f, .145f, 4, a); One(.05f, 0, .095f, .075f, -3, b); One(.047f, .075f, .085f, .065f, 6, c);
        }
        /// Tabak öbeği: önde yatık yığın, arkada yüzü salona dönük dik duran bir servis tabağı.
        static void Plates(MeshKit k, float x, float y, float z, int count, Pal rim)
        {
            k.Push(V(x - .035f, y + .078f, z + .07f), Quaternion.Euler(-80, 0, 0)); k.Lathe(new[] { P(0, 0), P(.045f, 0), P(.078f, .012f), P(.074f, .014f), P(.056f, .008f), P(.044f, .005f), P(0, .005f) }, 22, (i, _) => i is 2 or 3 ? rim : Pal.White); k.Pop();
            for (int i = 0; i < count; i++) { k.Push(V(x + .045f + i % 2 * .003f, y + i * .011f, z - .045f)); k.Lathe(new[] { P(0, 0), P(.036f, 0), P(.054f, .009f), P(.05f, .011f), P(0, .005f) }, 16, i % 3 == 1 ? rim : Pal.White); k.Pop(); }
        }
        /// Emaye çaydanlık.
        static void Kettle(MeshKit k, float x, float y, float z, Pal c)
        {
            k.Push(V(x, y, z)); k.Lathe(new[] { P(0, 0), P(.055f, 0), P(.07f, .015f), P(.072f, .05f), P(.05f, .09f), P(.03f, .098f), P(.02f, .11f), P(0, .112f) }, 18, c); k.Ellipsoid(V(0, .118f, 0), Vector3.one * .011f, Pal.Black, 8, 6);
            k.Tube(new[] { V(.06f, .035f, 0), V(.095f, .06f, 0), V(.105f, .095f, 0) }, .01f, c, 7); k.Tube(new[] { V(-.055f, .08f, 0), V(-.1f, .078f, 0), V(-.1f, .035f, 0), V(-.066f, .025f, 0) }, .007f, Pal.Black, 6); k.Pop();
        }
        static void Tins(MeshKit k, float x, float y, float z, Pal c)
        {
            k.Cylinder(V(x - .04f, y, z), .047f, .135f, c, 14); k.Lathe(new[] { P(.0475f, .04f), P(.0475f, .095f) }.Shift(x - .04f, y, z, k), 14, Pal.Cream); EndShift(k); k.Cylinder(V(x - .04f, y + .135f, z), .035f, .012f, Pal.Gold, 14, .004f); k.Cylinder(V(x + .055f, y, z + .02f), .036f, .1f, Pal.Copper, 12);
        }

        public static void TeaStove(Shape s)
        {
            if (GameMode.HouseEdge) { NewTeaStove(s); return; }
            var k = s.k; float L = s.L, h = .82f, zf = -.25f; k.Box(V(0, h / 2 - .02f, zf), V(L, h - .04f, .46f), s.B, .015f); int n = Max(2, RoundToInt(L / .42f)); for (int i = 0; i < n; i++) k.Box(V(-L / 2 + (i + .5f) * L / n, h / 2 - .02f, zf - .236f), V(L / n - .05f, h - .16f, .02f), s.B == Pal.WoodDark ? Pal.WoodMid : s.B, .006f); k.Box(V(0, h, zf), V(L + .06f, .045f, .52f), Pal.Zinc, .012f); k.Box(V(0, .04f, zf), V(L + .02f, .08f, .47f), Pal.WoodBlack, .008f);
            // ocak ve üst üste iki demlik
            float ox = -L / 2 + .3f; k.Box(V(ox, h + .055f, zf), V(.36f, .07f, .32f), Pal.Iron, .012f); var old = k.S; k.S = Sub.Glow; k.Lathe(new[] { P(.06f, 0), P(.075f, .012f), P(.06f, .02f) }.Shift(ox, h + .088f, zf, k), 14, Pal.GlowBlue); EndShift(k); k.S = old;
            void Pot(float y0, float r, float hh) { k.Push(V(ox, y0, zf)); k.Lathe(new[] { P(0, 0), P(r * .9f, 0), P(r, .02f), P(r * .98f, hh * .55f), P(r * .72f, hh), P(0, hh) }, 20, Pal.Steel); k.Tube(new[] { V(r * .9f, hh * .3f, 0), V(r * 1.35f, hh * .55f, 0), V(r * 1.55f, hh * .95f, 0) }, .017f, Pal.Steel, 7); k.Tube(new[] { V(-r * .8f, hh * .85f, 0), V(-r * 1.5f, hh * .8f, 0), V(-r * 1.45f, hh * .3f, 0), V(-r * .95f, hh * .2f, 0) }, .013f, Pal.Black, 6); k.Pop(); }
            Pot(h + .108f, .12f, .15f); Pot(h + .258f, .085f, .11f); k.Lathe(new[] { P(.065f, 0), P(.03f, .02f), P(0, .022f) }.Shift(ox, h + .368f, zf, k), 14, Pal.Steel); EndShift(k); k.Ellipsoid(V(ox, h + .4f, zf), Vector3.one * .016f, Pal.Black, 8, 6);
            // tepside ince belliler ve şekerlik; yer varsa arkada semaver, solda süzülen bardaklar, sağda lavabo
            bool room = L > 1.45f; float top = h + .0225f, tx = room ? ox + .69f : Min(L / 2 - .24f, ox + .62f), tz = room ? zf - .05f : zf - .03f; k.Lathe(new[] { P(0, 0), P(.19f, 0), P(.205f, .02f), P(.195f, .02f), P(.182f, .008f), P(0, .008f) }.Shift(tx, top, tz, k), 24, Pal.Steel); EndShift(k); for (int i = 0; i < 6; i++) { float a = i * PI / 3; TeaGlass(s.Part(Tycoon.TeaService.CupPart(i), V(tx + Sin(a) * .12f, top + .008f, tz + Cos(a) * .12f)), 0, 0, 0); }
            k.Lathe(new[] { P(0, 0), P(.03f, 0), P(.04f, .035f), P(.036f, .036f), P(0, .028f) }.Shift(tx, top + .008f, tz, k), 12, Pal.Copper); EndShift(k); for (int i = 0; i < 4; i++) k.Box(V(tx + Sin(i * 1.6f) * .016f, top + .043f + i % 2 * .008f, tz + Cos(i * 1.6f) * .016f), V(.017f, .015f, .017f), Pal.White, .002f);
            if (room)
            {
                Samovar(k, ox + .36f, top, zf + .1f); k.Box(V(ox + .335f, top + .005f, zf - .16f), V(.2f, .01f, .16f), Pal.Teal, .004f); for (int i = 0; i < 5; i++) EmptyTea(k, ox + .335f + (i % 3 - 1) * .06f + i / 3 * .03f, top + .01f, zf - .19f + i / 3 * .062f, true);
                Sink(k, L / 2 - .2f, top, zf + .01f, zf - .26f);
            }
            // arka raf: iki yanda dikme, rafların altında, tepeden bakınca da seçilen çinko destek; üstünde dolu çay, kutu, tabak ve çaydanlık öbekleri, iki rafta ayrı sırayla
            float zb = .5f; k.Box(V(0, .95f, zb), V(L, 1.9f, .06f), s.B, .012f); var frame = s.B == Pal.WoodDark ? Pal.WoodMid : Pal.WoodDark;
            // panonun arka yüzü (#783): çerçeve, orta kuşak ve dik lambri
            float back = zb + .034f; foreach (float y in new[] { .06f, .8f, 1.86f }) k.Box(V(0, y, back), V(L - .01f, y < .1f ? .11f : .07f, .026f), frame, .005f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (L / 2 - .04f), .95f, back), V(.07f, 1.86f, .026f), frame, .005f);
            int boards = Max(4, RoundToInt((L - .14f) / .16f)); for (int i = 0; i < boards; i++) k.Box(V(-(L - .14f) / 2 + (i + .5f) * (L - .14f) / boards, .95f, back - .008f), V((L - .14f) / boards - .014f, 1.8f, .014f), i % 2 == 0 ? s.B : Pal.WoodMid, .003f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (L / 2 - .02f), 1.27f, zb - .08f), V(.04f, .82f, .11f), frame, .008f); // dar: yandan bakınca ilk öbeği örtmesin
            for (int r = 0; r < 2; r++)
            {
                float y = 1.02f + r * .34f, e = L / 2 - .06f; k.Box(V(0, y, zb - .13f), V(L - .06f, .03f, .24f), Pal.WoodMid, .006f); k.Box(V(0, y, zb - .252f), V(L - .06f, .042f, .014f), frame, .004f);
                int under = Max(2, RoundToInt(L / .7f)); for (int i = 0; i < under; i++)
                {
                    float x = (i - (under - 1) / 2f) * (L - .36f) / (under - 1); k.Box(V(x, y - .125f, zb - .037f), V(.028f, .22f, .014f), Pal.Zinc, .003f); k.Box(V(x, y - .021f, zb - .135f), V(.028f, .012f, .2f), Pal.Zinc, .003f); k.Rod(V(x, y - .22f, zb - .045f), V(x, y - .026f, zb - .225f), .011f, Pal.Zinc, 6);
                }
                y += .015f; int c = Max(3, RoundToInt(e * 2 / .245f));
                for (int i = 0; i < c; i++)
                {
                    float x = -e + e * 2 * (i + .5f) / c, z = zb - .135f;
                    switch ((i + r * 2) % 7)
                    {
                        case 0: TeaBoxes(k, x, y, z, Pal.Red, Pal.Yellow, Pal.GreenDark); break;
                        case 1: case 5: TeaTray(k, x, y, z); break;
                        case 2: Plates(k, x, y, z, 8, r == 0 ? Pal.Blue : Pal.RedDark); break;
                        case 3: Tins(k, x, y, z, r == 0 ? Pal.GreenDark : Pal.Red); break;
                        case 4: TeaBoxes(k, x, y, z, Pal.Teal, Pal.Red, Pal.Orange); break;
                        default: Kettle(k, x, y, z, r == 0 ? Pal.Blue : Pal.Red); break;
                    }
                }
            }
            float sw = Min(L - .1f, 1.3f); k.Box(V(0, 1.78f, zb - .05f), V(sw + .05f, sw / 4 + .05f, .05f), Pal.WoodDark, .012f); k.Print("cay", V(0, 1.78f, zb - .077f), V(sw, 0, 0), V(0, sw / 4, 0), Vector3.back);
            s.Seat(V(0, 0, .16f), 180, 0, SeatKind.Bartender); s.Foot(L + .06f, 1.05f, 0, .02f); s.o.height = 1.95f;
        }

        public static void Soba(Shape s)
        {
            if (GameMode.HouseEdge) { NewSoba(s); return; }
            var k = s.k; for (int i = 0; i < 3; i++) { float a = i * 2 * PI / 3 + .5f; k.Rod(V(Sin(a) * .2f, 0, Cos(a) * .2f), V(Sin(a) * .15f, .14f, Cos(a) * .15f), .022f, Pal.Iron, 6); } k.Box(V(0, .012f, -.03f), V(.62f, .02f, .62f), Pal.Zinc, .006f);
            k.Lathe(new[] { P(0, .13f), P(.2f, .13f), P(.215f, .16f), P(.2f, .2f), P(.2f, .5f), P(.215f, .53f), P(.2f, .57f), P(.19f, .84f), P(.225f, .86f), P(.225f, .89f), P(0, .895f) }, 26, (i, _) => i is 1 or 2 or 4 or 5 or 7 or 8 ? Pal.Iron : s.A, 1, 1, 40);
            k.Box(V(0, .36f, -.2f), V(.17f, .17f, .03f), Pal.Iron, .01f); var old = k.S; k.S = Sub.Glow; for (int i = 0; i < 3; i++) k.Box(V(0, .315f + i * .045f, -.217f), V(.11f, .02f, .008f), Pal.GlowRed, .003f); k.S = old; k.Ellipsoid(V(.07f, .43f, -.222f), Vector3.one * .014f, Pal.Gold, 8, 6);
            k.Rod(V(0, .88f, .02f), V(0, 2.35f, .02f), .058f, Pal.Iron, 14); k.Rod(V(0, 2.33f, .0f), V(0, 2.33f, .42f), .058f, Pal.Iron, 14); k.Cylinder(V(0, 1.5f, .02f), .064f, .04f, Pal.Zinc, 14); for (int e = -1; e <= 1; e += 2) k.Cylinder(V(0, 1.1f + e * .06f, .02f), .062f, .02f, Pal.Zinc, 14);
            k.Push(V(.04f, .895f, -.14f), 0, .8f); /* borunun önünde: değmez (#783) */ k.Lathe(new[] { P(0, 0), P(.1f, 0), P(.11f, .02f), P(.1f, .09f), P(.06f, .13f), P(0, .14f) }, 16, Pal.Blue); k.Tube(new[] { V(.09f, .04f, 0), V(.15f, .08f, 0), V(.17f, .13f, 0) }, .015f, Pal.Blue, 6); k.Tube(new[] { V(-.07f, .12f, 0), V(0, .22f, 0), V(.07f, .12f, 0) }, .01f, Pal.Black, 6); k.Pop();
            s.Light(V(0, .5f, -.5f), Pal.GlowRed, 1.7f, .7f); s.Foot(.62f, .72f, 0, .05f); s.o.nav = new() { new Rect(-.31f, -.34f, .62f, .75f) }; s.o.height = 2.4f;
        }

        public static void Pendant(Shape s)
        {
            // Ekip kararı (#733): House Edge'de tavan lambaları tamamen kaldırıldı; eski modlar korunur.
            if (GameMode.HouseEdge) { s.Foot(.5f, .5f); s.o.nav = new(); s.o.height = 0; return; }
            var k = s.k; float y = s.L; k.Rod(V(0, y + .16f, 0), V(0, 3.05f, 0), .009f, Pal.Black, 5); k.Lathe(new[] { P(0, y + .09f), P(.085f, y + .085f), P(.24f, y - .03f), P(.25f, y - .03f), P(.24f, y - .01f), P(.09f, y + .1f), P(.035f, y + .13f), P(.03f, y + .17f), P(0, y + .175f) }, 26, (i, _) => i < 2 ? Pal.White : s.A, 1, 1, 50); var old = k.S; k.S = Sub.Glow; k.Ellipsoid(V(0, y + .01f, 0), V(.045f, .055f, .045f), Pal.GlowWarm, 12, 8); k.S = old;
            s.Light(V(0, y - .1f, 0), Pal.GlowWarm, 3.8f, 2.7f); s.Foot(.5f, .5f); s.o.nav = new(); s.o.height = y + .2f;
        }

        public static void Crates(Shape s)
        {
            var k = s.k; void Crate(Vector3 p, float yaw, float w, float h, Pal a, Pal b) { k.Push(p, yaw); k.Box(V(0, h / 2, 0), V(w - .05f, h - .03f, w - .05f), Pal.WoodBlack, .004f); for (int f = 0; f < 4; f++) { k.Push(Vector3.zero, f * 90); for (int i = 0; i < 3; i++) k.Box(V(0, h * (i + .5f) / 3, -w / 2 + .012f), V(w, h / 3 - .018f, .024f), i == 1 ? b : a, .005f); for (int e = -1; e <= 1; e += 2) k.Box(V(e * (w / 2 - .035f), h / 2, -w / 2 - .006f), V(.06f, h, .02f), b, .004f); k.Pop(); } for (int i = 0; i < 4; i++) k.Box(V(-w / 2 + (i + .5f) * w / 4, h - .004f, 0), V(w / 4 - .014f, .022f, w), i % 2 == 0 ? a : b, .005f); k.Pop(); }
            Pal A = s.B, B = s.B == Pal.WoodMid ? Pal.WoodLight : Pal.WoodMid; float r = .25f;
            if (s.d.variant == 2) { k.Lathe(new[] { P(0, 0), P(.22f, 0), P(.25f, .12f), P(.275f, .35f), P(.25f, .58f), P(.22f, .7f), P(.2f, .7f), P(.2f, .67f), P(0, .67f) }, 26, (_, a) => (int)(a / (2 * PI) * 13) % 2 == 0 ? A : B, 1, 1, 40); foreach (var (y, q) in new[] { (.1f, .25f), (.56f, .257f) }) k.Lathe(new[] { P(q, y - .025f), P(q + .012f, y - .02f), P(q + .012f, y + .02f), P(q, y + .025f) }, 26, Pal.Iron); s.Foot(.56f, .56f); s.o.height = .72f; return; }
            Crate(V(s.d.variant == 1 ? -.27f : 0, 0, 0), s.d.variant == 1 ? 0 : 6, .5f, .42f, A, B); s.o.height = .44f; if (s.d.variant == 1) { Crate(V(.27f, 0, .02f), 0, .48f, .4f, B, A); Crate(V(-.06f, .43f, .01f), 14, .46f, .38f, A, B); s.Foot(1.06f, .54f); s.o.height = .82f; } else s.Foot(r * 2.1f, r * 2.1f);
        }

        public static void Poster(Shape s)
        {
            var k = s.k; float w = s.L, h = w * 4 / 3;
            if (GameMode.HouseEdge)
            {
                // Afiş hasarın ve boya katmanının (en çok -0.0175) önünde durur; karton arkası ve resim onun üstünde.
                k.Box(V(0, 0, -.0105f), V(w, h, .018f), Pal.Cream, .001f); k.Print("poster" + Clamp(s.d.variant, 0, 2), V(0, 0, -.0205f), V(w, 0, 0), V(0, h, 0), Vector3.back, Sub.Print); for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) k.Ellipsoid(V(a * (w / 2 - .03f), b * (h / 2 - .03f), -.022f), Vector3.one * .011f, Pal.Red, 8, 6);
            }
            else
            {
                // Eski modların afişi eskisi gibi duvara yapışık kalır.
                k.Print("poster" + Clamp(s.d.variant, 0, 2), V(0, 0, -.012f), V(w, 0, 0), V(0, h, 0), Vector3.back, Sub.Print); k.Box(V(0, 0, -.005f), V(w, h, .008f), Pal.Cream, .001f); for (int a = -1; a <= 1; a += 2) for (int b = -1; b <= 1; b += 2) k.Ellipsoid(V(a * (w / 2 - .03f), b * (h / 2 - .03f), -.014f), Vector3.one * .011f, Pal.Red, 8, 6);
            }
            s.Foot(w, h); s.o.height = h;
        }

        // ---------- yıpranmış zemin (#953) ----------
        /// Eski tahtada çöken döşeme: karanlık oyuk, kırık tahta uçları, yerinden oynamış tahta ve moloz. Halının altında kalacak kadar ince kalır.
        public static void BrokenFloor(MeshKit k, Vector2 p, float w, System.Random dice, Rect hall)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            float hx = w * R(.40f, .52f), hz = R(.17f, .23f);
            p.x = Clamp(p.x, hall.xMin + hx + .55f, hall.xMax - hx - .55f);
            p.y = Clamp(p.y, hall.yMin + hz + .5f, hall.yMax - hz - .5f);
            Vector2[] At(Vector2[] o, Vector2 c) { var r = new Vector2[o.Length]; for (int i = 0; i < o.Length; i++) r[i] = o[i] + c; return r; }
            k.Slab(At(WallBlob(hx, hz, 20, dice, .17f), p), .0020f, .0032f, Pal.WoodBlack, .0004f);
            k.Slab(At(WallBlob(hx * .76f, hz * .7f, 16, dice, .16f), p + new Vector2(R(-.02f, .02f), R(-.015f, .015f))), .0034f, .0040f, Pal.Black, .0003f);

            // kırık tahta uçları: oyuğun iki yanından içeri taşan kırık uçlar
            void Side(float outer, float inner, float z, float dir, Pal c)
            {
                float len = Abs(outer - inner); if (len < .08f) return;
                k.Box(V((outer + inner) / 2f, .0042f, z), V(len, .0018f, .17f), c, .0005f);
                for (int i = 0; i < 3; i++)
                {
                    float l = R(.055f, .12f), wd = R(.034f, .056f);
                    k.Push(V(inner + dir * l * .42f, .0046f + i * .0002f, z + (i - 1) * .052f + R(-.012f, .012f)), Quaternion.Euler(0, R(-18f, 18f), 0));
                    k.Box(Vector3.zero, V(l, .0015f, wd), i == 1 ? c : (c == Pal.WoodMid ? Pal.WoodDark : Pal.WoodMid), .0004f);
                    k.Pop();
                }
                foreach (int e in new[] { -1, 1 }) k.Box(V(outer - dir * .08f, .0052f, z + e * .055f), V(.018f, .0006f, .018f), Pal.Iron, .0002f);
            }
            float topZ = p.y + hz + .035f, botZ = p.y - hz - .035f;
            Pal[] planks = { Pal.WoodMid, Pal.WoodLight, Pal.BeigeDark };
            for (int r = 0; r < 2; r++)
            {
                float z = r == 0 ? topZ : botZ;
                Pal a = planks[dice.Next(planks.Length)], b = planks[dice.Next(planks.Length)];
                Side(p.x - hx - R(.35f, .7f), p.x - hx + R(.03f, .12f), z + R(-.01f, .01f), 1, a);
                Side(p.x + hx + R(.35f, .7f), p.x + hx - R(.03f, .12f), z - R(.01f, .01f), -1, b);
            }
            // yerinden oynamış, ucu kırık tahta
            {
                float bx = p.x + R(-hx * .25f, hx * .25f), bz = p.y + R(-hz * .3f, hz * .3f), bl = w * R(.42f, .6f), yaw = R(16f, 36f);
                Pal c = dice.Next(2) == 0 ? Pal.WoodLight : Pal.WoodMid;
                k.Push(V(bx, .0058f, bz), Quaternion.Euler(0, yaw, 0));
                k.Box(Vector3.zero, V(bl, .0013f, .16f), c, .0004f);
                k.Push(V(bl / 2f - .01f, .0002f, .02f), Quaternion.Euler(0, -12, 0)); k.Box(Vector3.zero, V(.11f, .0011f, .07f), Pal.WoodMid, .0003f); k.Pop();
                foreach (int e in new[] { -1, 1 }) k.Box(V(-bl / 2 + .08f, .0009f, e * .05f), V(.017f, .0005f, .017f), Pal.Iron, .0002f);
                k.Pop();
            }
            // çevreye saçılan sıva, tuğla ve tahta kırıntıları
            for (int i = 0, n = 9 + dice.Next(5); i < n; i++)
            {
                float cx = Clamp(p.x + R(-hx - .45f, hx + .45f), hall.xMin + .14f, hall.xMax - .14f);
                float cz = Clamp(p.y + R(-hz - .38f, hz + .38f), hall.yMin + .14f, hall.yMax - .14f);
                FloorChips(k, dice, new Vector2(cx, cz), R(.022f, .06f), .0042f + (i % 3) * .0006f);
            }
        }

        /// Duvardan düşmüş, yere yayılmış sıva ve tuğla kırıntıları.
        public static void FloorDebris(MeshKit k, Vector2 at, float spread, int count, Rect hall, System.Random dice)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            for (int i = 0; i < count; i++)
            {
                float cx = Clamp(at.x + R(-spread, spread), hall.xMin + .14f, hall.xMax - .14f);
                float cz = Clamp(at.y + R(-spread * .62f, spread * .62f), hall.yMin + .14f, hall.yMax - .14f);
                FloorChips(k, dice, new Vector2(cx, cz), R(.028f, .072f), .0040f + (i % 4) * .0006f);
            }
        }

        static void FloorChips(MeshKit k, System.Random dice, Vector2 at, float size, float y)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            int n = 5 + dice.Next(3); var o = new Vector2[n]; float rot = R(0, 2 * PI);
            for (int j = 0; j < n; j++)
            {
                float ja = j * 2 * PI / n, q = R(.65f, 1.2f);
                o[j] = Turn(new Vector2(Cos(ja) * size * R(.8f, 1.35f) * q, Sin(ja) * size * R(.55f, .95f) * q), rot) + at;
            }
            Pal c = dice.Next(11) switch { < 3 => Pal.Plaster, < 5 => Pal.PlasterDark, < 7 => Pal.Brick, < 8 => Pal.BrickDark, < 10 => Pal.BeigeDark, _ => Pal.WoodLight };
            k.Slab(o, y, y + .0009f, c, .0003f);
        }
    }
}
