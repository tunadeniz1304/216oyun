using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Rulet, blackjack, poker ve Hi-Lo masalarının yeni modelleri (#955).
    /// Model yalnız masa gövdesini verir; koltuklar, fişler, kartlar ve krupiyenin eli eskisi gibi yerinde kalır.
    public static partial class Shapes
    {
        /// Modeli istenen boya getirir. at: modelin kendi ekseninde kaydırma.
        static void NewModel(Shape s, string name, float sx, float sy, float sz, Vector3 at)
        {
            s.k.Push(Matrix4x4.TRS(at, Quaternion.identity, new Vector3(sx, sy, sz)));
            s.k.Model(ModelFile.Get(name), n => ModelColour(s, n));
            s.k.Pop();
        }

        /// Oyuncuların arasındaki 80'ler köşesi (#1171): metal kül tablası, içinde yanan sigara; bir yanında kibrit ya da sigara paketi.
        /// Yığın, bahis ve kart yerine binmez, kimin arasına konacağını masa söyler. turn: oyuncunun yönü.
        internal const float AshtraySize = .056f;
        static void Ashtray(MeshKit k, float x, float y, float z, float turn, int kind)
        {
            k.Push(V(x, y, z), turn + kind * 47);
            k.Lathe(new[] { P(0, 0), P(.047f, 0), P(AshtraySize, .021f), P(.053f, .025f), P(.045f, .011f), P(0, .008f) }, 18, Pal.Steel, 1, 1, 40);
            for (int i = 0; i < 3; i++) { k.Push(Vector3.zero, i * 120); k.Box(V(0, .0245f, .0525f), V(.012f, .004f, .009f), Pal.SteelDark, .001f); k.Pop(); }
            k.Ellipsoid(V(-.012f, .011f, -.01f), V(.014f, .004f, .011f), Pal.Gray, 8, 5);
            // sigara: içeride kor, ağızda filtre
            var tip = V(.004f, .014f, .004f); var end = V(.066f, .031f, .03f);
            k.Rod(Vector3.Lerp(tip, end, .08f), Vector3.Lerp(tip, end, .72f), .0042f, Pal.White, 7);
            k.Rod(Vector3.Lerp(tip, end, .72f), end, .0044f, Pal.Orange, 7);
            var old = k.S; k.S = Sub.Glow; k.Rod(tip, Vector3.Lerp(tip, end, .1f), .0045f, Pal.GlowRed, 7); k.S = old;
            k.Pop();
            if (kind % 3 == 2) return;
            k.Push(V(x, y, z), turn + (kind % 2 == 0 ? 12 : -16));
            if (kind % 3 == 0) { k.Box(V(-.004f, .007f, .078f), V(.05f, .014f, .03f), Pal.RedDark, .001f); k.Box(V(-.004f, .0142f, .078f), V(.034f, .001f, .018f), Pal.Cream, 0); }
            else { k.Box(V(.004f, .011f, .088f), V(.056f, .022f, .05f), Pal.White, .002f); k.Box(V(.004f, .0114f, .1f), V(.0566f, .0226f, .02f), Pal.Red, .002f); }
            k.Pop();
        }

        /// Yeni rulet: gövde modelden, çark ayrı dönüyor, eski çanak ve bahis düzeni yerinde.
        public static void NewRoulette(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W, y = Felt; int look = Look(s.d);
            NewModel(s, "roulette", L / 2.9f, Felt / .8f, W / 1.36f, Vector3.zero);
            float wx = -L / 2 + .5f;
            k.Push(V(wx, 0, 0));
            k.Lathe(new[] { P(.36f, y), P(.385f, y + .03f), P(.38f, y + .075f), P(.35f, y + .085f), P(.32f, y + .06f), P(.3f, y + .03f), P(0, y + .03f) }, 32, (i, _) => i < 4 ? s.B : Palette.Grain(s.B), 1, 1, 60);
            k.Pop();
            // Çark modeli sabit boy: topun sabit yörüngesine (RouletteBall) tam oturur.
            var w = s.Part("wheel", V(wx, y + .035f, 0));
            w.Push(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, Vector3.one * .8f));
            w.Model(ModelFile.Get("roulettewheel"), n => ModelColour(s, n));
            w.Pop();
            s.Part("ball", V(wx, y + .035f, 0) + V(.24f, .035f, .05f)).Ellipsoid(Vector3.zero, Vector3.one * .014f, Pal.White, 8, 6);
            float x0 = wx + .46f, x1 = L / 2 - .2f, lw = x1 - x0, ld = Min(W - .42f, lw * .56f);
            k.Decal("roulette", (x0 + x1) / 2, y + .002f, -.04f, lw, ld);
            for (int i = 0; i < 6; i++) Chips(k, wx + .36f + i % 3 * .075f, y, W / 2 - .19f - i / 3 * .075f, 3 + (i * 5 + look * 3) % 7, HouseChip(ChipCols[(i + look * 2) % 6]));
            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero);
            for (int i = 0; i < 5; i++) Chips(still, x0 + lw * (.15f + .17f * i), y + .002f, -.04f + ld * (.3f - (i * 7 % 5) * .13f), 1 + i % 3, ChipCols[(i * 2 + 1) % 6]);
            int max = Max(1, FloorToInt((L - .95f) / .5f)) + 1, n = s.SeatCount(FloorToInt((L - .8f) / .62f), max);
            float seatL = W >= 1.25f ? -L / 2 + .44f : wx + .25f, seatR = L / 2 - .22f;
            for (int i = 0; i < n; i++)
            {
                float x = Lerp(seatL, seatR, n == 1 ? .5f : i / (n - 1f)); SeatAt(s, V(x, 0, -W / 2 - .2f), 0, s.FabricOf(), s.d.variant == 1, SeatKind.Table);
                Bets(s, i, V(x, y, -W / 2 + .18f), V(x + .075f, y, -W / 2 + .18f));
                if (i % 2 == 0 && i < n - 1) Ashtray(k, x + (seatR - seatL) / (n - 1f) * .56f, y + .003f, -W / 2 + .165f, 0, i / 2);
            }
            s.o.bank = V(wx + .43f, y, W / 2 - .3f); s.o.layout = Rect.MinMaxRect(x0 + .08f, -.04f - ld * .28f, x1 - .08f, -.04f + ld * .4f);
            s.Seat(V(wx + .75f, 0, W / 2 + .26f), 180, 0, SeatKind.Dealer);
            s.Foot(L, W + 1f, 0, .02f); s.o.height = .8f;
        }

        /// Yeni blackjack: gövde modelden, tepsi/kutu/ekran ve kartlar bugünkü yerinde.
        public static void NewBlackjack(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W, back = W * .34f, front = W * .66f, y = Felt; int look = Look(s.d);
            NewModel(s, "blackjack", L / 2.5088f, Felt / .82f, W / 1.5f, V(0, 0, W * .0866667f));
            string decal = Tycoon.HouseEdge.Of(s.d.type) is { machine: false } && Tycoon.HouseEdge.RuleOf(s.d) == 1 ? "blackjack65" : "blackjack";
            k.Decal(decal, 0, y + .002f, -W * .1f, L * .82f, L * .41f);
            k.Box(V(0, y + .015f, back - .17f), V(.5f, .03f, .14f), Pal.Charcoal, .008f);
            for (int i = 0; i < 6; i++) { k.Push(V(-.2f + i * .08f, y + .035f, back - .22f), Quaternion.Euler(90, 0, 0)); k.Cylinder(Vector3.zero, .03f, .1f - (i + look) % 3 * .02f, HouseChip(ChipCols[(i + look * 2) % 6]), 10, .004f); k.Pop(); }
            k.Push(V(-L * .36f, y, back - .2f), 25); k.Box(V(0, .05f, 0), V(.13f, .1f, .2f), Pal.Black, .015f); k.Box(V(0, .04f, -.11f), V(.09f, .05f, .02f), Pal.White, .004f); k.Pop();
            k.Push(V(L * .36f, y, back - .16f), Quaternion.Euler(0, -25, 0)); k.Box(V(0, .02f, 0), V(.08f, .04f, .06f), Pal.DarkGray); k.Push(V(0, .14f, 0), Quaternion.Euler(12, 0, 0)); k.Box(Vector3.zero, V(.2f, .16f, .02f), Pal.Charcoal, .008f); k.Print("belly0", V(0, 0, -.0115f), V(.17f, 0, 0), V(0, .13f, 0), Vector3.back, Sub.Screen); k.Pop(); k.Pop();
            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero); Card(still, -.05f, y + .002f, back - .36f, 4, 1); Card(still, .045f, y + .002f, back - .36f, -3, -1);
            for (int c = 0; c < 2; c++) LiveCard(s, Tycoon.TableBets.Dealer + c, V(-.05f + c * .095f, y + .005f, back - .36f), 0); for (int f = 0; f < Tycoon.TableCards.Faces; f++) LiveCard(s, Tycoon.TableCards.Face(f), V(0, y, 0), f);
            s.o.bank = V(0, y + .02f, back - .2f); s.o.shoe = V(-L * .36f, y + .04f, back - .3f);
            int max = Max(2, FloorToInt(L / .42f)), n = s.SeatCount(RoundToInt(L / .55f), max);
            var lo = new Vector2(-L / 2 - .05f, -front - .52f); var hi = new Vector2(L / 2 + .05f, back + .48f);
            for (int i = 0; i < n; i++)
            {
                float a = (n == 1 ? 270 : Lerp(202, 338, i / (n - 1f))) * Deg2Rad, c = Cos(a), sn = Sin(a);
                var e = new Vector2(Sign(c) * Pow(Abs(c), .8f) * L / 2, -Pow(Abs(sn), .8f) * front); var dir = (e - new Vector2(0, back * .4f)).normalized;
                var st = e + dir * .2f; float yaw = Atan2(-dir.x, -dir.y) * Rad2Deg; bool chair = s.d.variant == 1;
                SeatAt(s, V(st.x, 0, st.y), yaw, s.FabricOf(), chair, SeatKind.Table);
                CoverSeat(ref lo, ref hi, st, yaw);
                var sp = e - dir * .24f; k.Decal("spot", sp.x, y + .003f, sp.y, .13f, .13f, yaw);
                if (i % 2 == 0) Chips(still, sp.x, y, sp.y, 2 + i, ChipCols[i % 6]);
                var cp = e - dir * .4f; if (i % 3 != 2) { Card(still, cp.x - .02f, y + .003f, cp.y, yaw + 6, i); Card(still, cp.x + .035f, y + .008f, cp.y + .01f, yaw - 6, i + 2); }
                var by = sp + new Vector2(-dir.y, dir.x) * .1f; Bets(s, i, V(by.x, y, by.y), V(sp.x, y + .004f, sp.y));
                for (int h = 0; h < 2; h++) LiveCard(s, Tycoon.TableBets.Cards(i, h), V(cp.x - .02f + h * .055f, y + .006f + h * .005f, cp.y + h * .01f), 0);
                if (i % 2 == 1 || i == n - 1) continue;
                float am = Lerp(202, 338, (i + .5f) / (n - 1f)) * Deg2Rad, cm = Cos(am), sm = Sin(am); var em = new Vector2(Sign(cm) * Pow(Abs(cm), .8f) * L / 2, -Pow(Abs(sm), .8f) * front); var dm = (em - new Vector2(0, back * .4f)).normalized;
                Ashtray(k, em.x - dm.x * .235f, y + .003f, em.y - dm.y * .235f, Atan2(-dm.x, -dm.y) * Rad2Deg, i / 2);
            }
            s.Seat(V(0, 0, back + .26f), 180, 0, SeatKind.Dealer);
            s.Foot(hi.x - lo.x, hi.y - lo.y, (lo.x + hi.x) / 2, (lo.y + hi.y) / 2);
            s.o.nav = new List<Rect> { new(-L / 2, -front, L, W) }; s.o.height = .85f;
        }

        /// Yeni poker: gövde ve çuha baskısı modelden, kartlar/fişler/koltuklar bugünkü yerinde.
        public static void NewPoker(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W, y = Felt;
            NewModel(s, "poker", L / 2.7f, Felt / .8f, W / 1.45f, Vector3.zero);
            k.Decal("poker", 0, y + .002f, 0, L * (2.55f / 2.7f), W * (1.38f / 1.45f));
            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero);
            for (int i = 0; i < 5; i++) { Card(still, -.2f + i * .1f, y + .003f, -.02f, 0, i < 4 ? i : -1); LiveCard(s, Tycoon.TablePoker.Board(i), V(-.2f + i * .1f, y + .006f, -.02f), 0); }
            for (int f = 0; f < Tycoon.TableCards.Faces; f++) LiveCard(s, Tycoon.TableCards.Face(f), V(0, y, 0), f);
            var deck = s.Part(Tycoon.TablePoker.Deck, V(-.268f, y, W / 2 - .25f)); deck.Box(V(0, .015f, 0), V(.075f, .03f, .11f), Pal.White, .002f); deck.Decal("cardback", 0, .0315f, 0, .07f, .105f); BackMark(deck, 0, .0318f, 0);
            s.o.bank = V(0, y + .035f, W / 2 - .27f); s.o.shoe = V(-.268f, y + .035f, W / 2 - .25f);
            for (int i = 0; i < 9; i++) Chips(still, -.22f + i % 5 * .08f + (i / 5) * .03f, y + .003f, -.19f - i / 5 * .07f, 2 + i * 3 % 6, ChipCols[i % 6]);
            k.Box(V(0, y + .015f, W / 2 - .23f), V(.42f, .03f, .11f), Pal.Charcoal, .008f);
            for (int i = 0; i < 5; i++) { k.Push(V(-.16f + i * .08f, y + .032f, W / 2 - .27f), Quaternion.Euler(90, 0, 0)); k.Cylinder(Vector3.zero, .028f, .08f, ChipCols[i], 10, .004f); k.Pop(); }
            var ring = MeshKit.RoundRect(L + .42f, W + .42f, (W + .42f) / 2 - .01f, 14); float per = 0; int c = ring.Length;
            for (int i = 0; i < c; i++) per += (ring[(i + 1) % c] - ring[i]).magnitude;
            Vector2 At(float t)
            {
                float want = t * per - (L - W) / 2; if (want < 0) want += per; int i0 = 14;
                for (int i = 0; i < c * 2; i++) { var a = ring[(i0 + i) % c]; var b = ring[(i0 + i + 1) % c]; float m = (b - a).magnitude; if (want <= m) return Vector2.Lerp(a, b, m < 1e-5f ? 0 : want / m); want -= m; }
                return ring[0];
            }
            var taken = new List<Vector3> { new(0, W / 2 - .25f, .34f) }; // masada dolu yer: x, z, yarıçap. İlki krupiyenin tepsisi ve destesi
            int max = Max(3, FloorToInt((per - 1.64f) / .58f) + 1), n = s.SeatCount(FloorToInt((per - 1.64f) / .85f) + 1, max);
            var lo = new Vector2(-L / 2 - .425f, -W / 2 - .475f); var hi = new Vector2(L / 2 + .425f, W / 2 + .475f);
            for (int i = 0; i < n; i++)
            {
                float edge = .82f / per; var p = At(Lerp(edge, 1 - edge, n == 1 ? .5f : i / (n - 1f)));
                var near = new Vector2(Clamp(p.x, -(L - W) / 2, (L - W) / 2), 0); var dir = (p - near).normalized; float yaw = Atan2(-dir.x, -dir.y) * Rad2Deg; bool chair = s.d.variant != 1;
                SeatAt(s, V(p.x, 0, p.y), yaw, s.FabricOf(), chair, SeatKind.Table);
                CoverSeat(ref lo, ref hi, p, yaw);
                var q = p - dir * .5f; Card(still, q.x, y + .003f, q.y, yaw + 5, -1); Card(still, q.x + .03f, y + .008f, q.y, yaw - 7, -1);
                var side = new Vector2(-dir.y, dir.x); var r = q + side * .14f; Chips(still, r.x, y, r.y, 3 + i * 2 % 5, ChipCols[(i + 2) % 6]);
                var b = q - dir * .1f; Bets(s, i, V(r.x, y, r.y), V(b.x, y, b.y));
                for (int h = 0; h < 2; h++) { var at = q - side * ((h * 2 - 1) * .0275f); LiveCard(s, Tycoon.TableBets.Cards(i, h), V(at.x, y + .006f + h * .006f, at.y), 0); }
                foreach (var (on, r0) in new[] { (r, .034f), (b, .034f), (q, .07f) }) taken.Add(new Vector3(on.x, on.y, r0));
            }
            // kül tablası iki oyuncunun arasında, fişe, karta ve modeldeki bardak yuvasına (Tools/item_models/m1.py, poker) değmeyen ilk yerde
            for (int c1 = 0; c1 < 10; c1++) { float a = c1 * PI / 5 + .31f; taken.Add(new Vector3((Abs(Cos(a)) > .3f ? .98f : 1.1f) * Cos(a) * 1.17f * L / 2.7f, .655f * Sin(a) * W / 1.45f, .042f)); }
            for (int i = 0; i < n - 1; i += 2)
                foreach (var (t, away) in new[] { (.5f, .4f), (.4f, .4f), (.6f, .4f), (.5f, .48f), (.32f, .4f), (.68f, .4f), (.4f, .5f), (.6f, .5f) })
                {
                    float edge = .82f / per; var pm = At(Lerp(edge, 1 - edge, (i + t) / (n - 1f)));
                    var dm = (pm - new Vector2(Clamp(pm.x, -(L - W) / 2, (L - W) / 2), 0)).normalized; pm -= dm * away; var next = pm - dm * .085f; // yanındaki kibrit ya da paket
                    if (taken.Exists(o => (new Vector2(o.x, o.y) - pm).magnitude < o.z + AshtraySize + .008f || (new Vector2(o.x, o.y) - next).magnitude < o.z + .036f)) continue;
                    Ashtray(k, pm.x, y + .003f, pm.y, Atan2(-dm.x, -dm.y) * Rad2Deg, i / 2); break;
                }
            s.o.layout = new Rect(-n * .018f, -.11f, n * .036f, .18f);
            s.Seat(V(0, 0, W / 2 + .26f), 180, 0, SeatKind.Dealer);
            s.Foot(hi.x - lo.x, hi.y - lo.y, (lo.x + hi.x) / 2, (lo.y + hi.y) / 2);
            s.o.nav = new List<Rect> { new(-L / 2, -W / 2, L, W) }; s.o.height = .85f;
        }

        /// Yeni Hi-Lo: gövde modelden, sandalyeler oyunun kendi sandalyesi, kartlar bugünkü yerinde.
        public static void NewHiLo(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W, y = Felt;
            NewModel(s, "hilo", L / 1.9f, Felt / .78f, W / 1.12f, Vector3.zero);
            float w = Min(L - .22f, (W - .3f) * 2), dp = w / 2, z0 = -.05f; k.Decal("hilo", 0, y + .002f, z0, w, dp); float cz = z0 - .05f * dp, cs = Min(1.9f, dp * 2.1f);
            var f = s.Part("flip", V(0, y + .006f, cz)); f.Box(Vector3.zero, V(.075f * cs, .006f, .11f * cs), Pal.White, .001f); f.Decal("card2", 0, .0045f, 0, .07f * cs, .104f * cs); f.Print("cardback", V(0, -.0045f, 0), V(-.07f * cs, 0, 0), V(0, 0, .104f * cs), Vector3.down);
            float bz = W / 2 - .19f; k.Box(V(-.2f, y + .025f, bz), V(.1f, .05f, .14f), Pal.White, .004f); k.Decal("cardback", -.2f, y + .0515f, bz, .09f, .13f); BackMark(k, -.2f, y + .0518f, bz); for (int i = 0; i < 4; i++) Chips(k, .08f + i * .085f, y, bz, 3 + i * 3 % 5, HouseChip(ChipCols[i]));
            var still = s.Part(Tycoon.TableBets.Still, Vector3.zero);
            for (int i = 0; i < 2; i++) { Chips(still, -w * .33f + i * .08f, y + .002f, z0 - dp * .3f, 2 + i * 2, ChipCols[i + 1]); Chips(still, w * .3f + i * .08f, y + .002f, z0 - dp * .28f, 3 - i, ChipCols[4 - i]); }
            foreach (int c in Tycoon.TableThrow.Cards) HiLoCard(s.Part(Tycoon.TableThrow.Card(c), V(.0375f * cs + .006f, y + .006f, cz)), c, cs);
            s.o.layout = new Rect(-w / 2, z0 - dp / 2, w, dp); s.o.bank = V(.2f, y + .03f, bz); s.o.shoe = V(-.2f, y + .058f, bz); Mark(s, Tycoon.TableThrow.Mark, Tycoon.TableThrow.Side(s.o.layout, false, -1), y + .004f);
            int front = Max(1, FloorToInt((L - .3f) / .62f)), n = s.SeatCount(front + 2, front + 2); const float edge = .113f;
            for (int i = 0; i < n; i++)
            {
                if (i < front) { float x = (i - (front - 1) / 2f) * .64f; SeatAt(s, V(x, 0, -W / 2 - .2f), 0, s.FabricOf(), s.d.variant == 0, SeatKind.Table); Bets(s, i, V(x, y, -W / 2 + edge), V(x + .075f, y, -W / 2 + edge)); if (i % 2 == 0 && i < front - 1) Ashtray(k, x + .35f, y + .003f, -W / 2 + edge + .03f, 0, i / 2); }
                else { int e = i == front ? -1 : 1; SeatAt(s, V(e * (L / 2 + .2f), 0, -.04f), -e * 90, s.FabricOf(), s.d.variant == 0, SeatKind.Table); Bets(s, i, V(e * (L / 2 - edge), y, -.04f), V(e * (L / 2 - edge), y, -.115f)); }
            }
            s.Seat(V(0, 0, W / 2 + .26f), 180, 0, SeatKind.Dealer); s.Foot(L + .84f, W + 1f, 0, .02f); s.o.height = .8f;
        }
    }
}
