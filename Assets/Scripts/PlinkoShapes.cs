using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Plinko duvarının ölçüleri ve topun yolu (#837). Model de hareket de buradan okur: top gerçekten çivilere değer.
    /// Hangi kutuya düşeceği baştan bellidir (PlinkoRound); burada yalnız o kutuya giden yol çizilir.
    public static class PlinkoBoard
    {
        public const string Key = "plinko";
        public const int Rows = MachineGames.PegRows, Boxes = Rows + 1;
        /// İki çivi ve iki kutu arası; çivi sıraları arası; en üst sıra. Metre.
        public const float Gap = .18f, Step = .2f, Top = 1.98f;
        public const float Ball = .046f, Peg = .013f;
        /// Tahtanın yüzü ve topun ortası (z), topun beklediği ve düştüğü yer (y).
        public const float Face = .26f, BallZ = Face - .054f, Hopper = 2.21f, Landing = .425f;
        /// Kolun mili ve topuzu, milden ölçülür.
        public static readonly Vector3 Pivot = new(.84f, .74f, .17f), Knob = new(.05f, .29f, -.06f);
        /// Müşterinin durduğu yer: tahtanın sağında, kolun yanında, topa bakar.
        public static readonly Vector3 Stand = new(.54f, 0, -.33f); public const float StandYaw = -14;

        /// Kolun çekilme süresi; topun düşüş ivmesi. Gerçekten yavaştır, göz topu izleyebilsin.
        const float Pull = .32f, G = 11;

        public static float PegY(int row) => Top - row * Step;
        public static float BoxX(int box) => (box - (Boxes - 1) / 2f) * Gap;
        /// Bu sırada topun değdiği çivi.
        static float PegX(PlinkoRound r, int row)
        {
            int right = 0;
            for (int i = 0; i < row; i++) right += r.path >> i & 1;
            return (right - row / 2f) * Gap;
        }
        static int Way(PlinkoRound r, int row) => (r.path >> row & 1) == 1 ? 1 : -1;
        /// Her değişte biraz başka zıplar. Aynı el hep aynı yolu çizer.
        static float Chance(PlinkoRound r, int row, int salt) => Repeat(Sin((r.shake * 97 + row * 13.7f + salt * 5.1f) * 12.9898f) * 43758.55f, 1);

        /// Topun çiviye değdiği yer: gideceği yana biraz kayık.
        static Vector2 Touch(PlinkoRound r, int row)
        {
            float a = Lerp(16, 34, Chance(r, row, 0)) * Deg2Rad;
            return new Vector2(PegX(r, row) + Way(r, row) * Sin(a) * (Ball + Peg), PegY(row) + Cos(a) * (Ball + Peg));
        }

        /// Topun t anındaki yeri (x, y), kaç kere bir yere değdiği (son değiş kutunun dibi) ve kutuya vardığı an.
        static (Vector2 at, int taps, float end) Trace(PlinkoRound r, float t)
        {
            var from = new Vector2(0, Hopper); float start = Pull, up = 0; var at = from; int taps = 0;
            for (int leg = 0; leg <= Rows; leg++)
            {
                bool last = leg == Rows;
                var to = last ? new Vector2(BoxX(r.Box), Landing) : Touch(r, leg);
                float drop = from.y - to.y, span = (up + Sqrt(up * up + 2 * G * drop)) / G, s = t - start;
                if (s >= 0 && s < span)
                {
                    // kutuya girerken yana erkenden geçer: bölmenin üstüne basmaz
                    float k = last ? Min(1, s / span * 2.2f) : s / span;
                    // yön değiştirirken önce değdiği çividen açılır, yanından geçer
                    float turn = leg > 0 && !last && Way(r, leg) != Way(r, leg - 1) ? Way(r, leg - 1) * .016f * Sin(k * PI) : 0;
                    at = new Vector2(Lerp(from.x, to.x, k) + turn, from.y + up * s - G * s * s / 2);
                }
                else if (s >= span) { at = to; taps = leg + 1; }
                start += span; from = to; up = last ? 0 : Lerp(.42f, .84f, Chance(r, leg, 1));
            }
            return (at, taps, start);
        }

        /// Sonucun belli olduğu an: top kutunun dibinde.
        public static float End(PlinkoRound r) => Trace(r, 0).end;
        public static int Taps(PlinkoRound r, float t) => Trace(r, t).taps;
        public static Vector3 At(PlinkoRound r, float t)
        {
            var (at, _, end) = Trace(r, t);
            if (t > end) at.y += Abs(Sin((t - end) * 14)) * .05f * Exp(-(t - end) * 7); // dipte bir iki sekiş
            return new Vector3(at.x, at.y, BallZ);
        }
        /// Topun kendi çevresinde dönüşü: gittiği yana yuvarlanır.
        public static float Spin(PlinkoRound r, float t) => -At(r, t).x / Ball * Rad2Deg * 1.4f;

        /// Kolun eğimi: hızla iner, yavaş kalkar.
        public static float Tilt(float t) => -58 * (t < .2f ? SmoothStep(0, 1, t / .2f) : 1 - SmoothStep(0, 1, (t - .34f) / .5f));
        /// Müşterinin eli bu ana kadar kolun topuzundadır.
        public const float Grip = .42f;
        /// Kolun topuzunun yeri, eşyanın ölçüsünde.
        public static Vector3 KnobAt(float t) => Pivot + Quaternion.Euler(Tilt(t), 0, 0) * Knob;
    }

    /// Oynanan tahtanın canlı parçaları: top, kol, ampuller ve kazanan kutunun ışığı. MachineScreen çağırır.
    public class PlinkoDrop
    {
        public const string Lever = "plinkolever", Bulbs = "plinkobulbs", Lit = "plinkolit";
        readonly Transform ball, lever, bulbs; GameObject lit; Mesh mesh; bool dark;
        public PlinkoDrop(Transform ball) { this.ball = ball; lever = ball.parent.Find(Lever); bulbs = ball.parent.Find(Bulbs); }

        public void Rest() { dark = false; Pose(new Vector3(0, PlinkoBoard.Hopper, PlinkoBoard.BallZ), 0, 0); Light(true); if (lit) lit.SetActive(false); }
        /// Elektriksiz ya da bozuk tahta: top yuvasında, ampuller sönük.
        public void Dark() { Rest(); dark = true; Light(false); }

        public void Show(PlinkoRound r, float t, bool steady = false)
        {
            Pose(PlinkoBoard.At(r, t), PlinkoBoard.Spin(r, t), PlinkoBoard.Tilt(t));
            float late = t - PlinkoBoard.End(r); bool won = late >= 0 && r.Won;
            // kazanan kutu yanıp söner, büyük ödülde ampuller de
            bool on = won && (steady || Repeat(late, .3f) < .2f);
            if (on && !lit) Make();
            if (lit) { lit.SetActive(on); lit.transform.localPosition = new Vector3(PlinkoBoard.BoxX(r.Box), 0, 0); }
            Light(steady || !won || r.pays < NightNumbers.BigWin || Repeat(late, .24f) < .14f);
        }

        void Pose(Vector3 at, float spin, float tilt)
        {
            ball.localPosition = at; ball.localRotation = Quaternion.Euler(0, 0, spin);
            if (lever) lever.localRotation = Quaternion.Euler(tilt, 0, 0);
        }
        void Light(bool on) { on &= !dark; if (bulbs && bulbs.gameObject.activeSelf != on) bulbs.gameObject.SetActive(on); }
        void Make()
        {
            var k = new MeshKit(); Shapes.PlinkoLit(k); mesh = k.ToMesh(Lit, out var subs);
            lit = Mats.Spawn(Lit, mesh, subs, ball.parent, Vector3.zero);
        }
        public void Clear() { if (!mesh) return; if (Application.isPlaying) Object.Destroy(mesh); else Object.DestroyImmediate(mesh); }
    }

    /// Plinko duvarının modeli: ahşap dolap, pirinç çiviler, renkli kutular, ip ışıklar. Sırtı duvara dayanır, ön yüz -z.
    public static partial class Shapes
    {
        const float PlinkoBack = .4f, PlinkoHalf = PlinkoBoard.Boxes * PlinkoBoard.Gap / 2, BoxTop = .5f, BoxLow = .15f, BoxFront = .02f, FieldTop = 2.3f;

        static Pal PlinkoColour(int pays) => pays switch { >= 10 => Pal.Yellow, >= 4 => Pal.Purple, >= 1 => Pal.Teal, _ => Pal.Pink };

        public static void Plinko(Shape s)
        {
            var k = s.k; Pal wood = s.B, trim = wood is Pal.WoodDark or Pal.WoodBlack ? Pal.WoodBlack : Pal.WoodDark, glow = s.A;
            // tahta kasadan açık, koyu kasada orta ton: pirinç çivi her renkte seçilir
            Pal field = wood switch { Pal.WoodMid => Pal.WoodLight, Pal.WoodDark or Pal.WoodBlack or Pal.WoodRed => Pal.WoodMid, _ => wood };
            float w = PlinkoHalf * 2, post = .1f, outer = PlinkoHalf + post, mid = (PlinkoBack + PlinkoBoard.Face) / 2;

            // ---------- gövde ----------
            k.Box(V(0, .07f, .2f), V(outer * 2 + .06f, .14f, .42f), trim, .014f);                                                  // kaide
            k.Box(V(0, .145f, -.012f), V(outer * 2 + .02f, .018f, .02f), Pal.Gold, .004f);
            k.Box(V(0, (FieldTop + .14f) / 2, mid + .012f), V(w + .02f, FieldTop - .14f, PlinkoBack - PlinkoBoard.Face - .02f), trim, .004f); // arkalık
            for (int i = 0; i < PlinkoBoard.Boxes; i++)                                                                              // tahtalar: araları ince derz
                k.Box(V(PlinkoBoard.BoxX(i), (FieldTop + BoxTop) / 2, PlinkoBoard.Face + .012f), V(PlinkoBoard.Gap - .005f, FieldTop - BoxTop, .024f), i % 2 == 0 ? field : Palette.Grain(field), .003f);
            foreach (int e in new[] { -1, 1 })
            {
                float x = e * (PlinkoHalf + post / 2);
                k.Box(V(x, (FieldTop + .14f) / 2, .21f), V(post, FieldTop - .14f, .38f), wood, .014f);
                k.Box(V(x, (FieldTop + BoxTop) / 2 + .02f, .014f), V(post - .05f, FieldTop - BoxTop - .12f, .012f), Palette.Grain(wood), .004f); // gömme pano
                k.Box(V(e * (PlinkoHalf + .003f), (FieldTop + BoxTop) / 2, .024f), V(.012f, FieldTop - BoxTop, .014f), Pal.Gold, .004f);
                k.Box(V(x, BoxTop - .03f, .012f), V(post + .012f, .05f, .03f), Pal.Gold, .008f);
            }

            // ---------- çiviler ----------
            for (int row = 0; row < PlinkoBoard.Rows; row++)
            {
                int n = row % 2 == 0 ? PlinkoBoard.Boxes - 1 : PlinkoBoard.Boxes;
                for (int i = 0; i < n; i++)
                {
                    var p = V((i - (n - 1) / 2f) * PlinkoBoard.Gap, PlinkoBoard.PegY(row), PlinkoBoard.Face);
                    k.Push(p, Quaternion.Euler(-90, 0, 0));
                    k.Lathe(new[] { P(.024f, 0), P(.02f, .008f), P(PlinkoBoard.Peg, .012f), P(PlinkoBoard.Peg, .082f), P(.019f, .086f), P(.02f, .096f), P(.013f, .104f), P(0, .106f) }, 12, (j, _) => j < 2 ? Pal.GoldDark : Pal.Gold);
                    k.Pop();
                }
            }

            // ---------- kutular ----------
            for (int i = 0; i < PlinkoBoard.Boxes; i++)
            {
                float x = PlinkoBoard.BoxX(i), high = BoxTop - BoxLow, y = (BoxTop + BoxLow) / 2, deep = PlinkoBoard.Face - BoxFront, z = (PlinkoBoard.Face + BoxFront) / 2, side = PlinkoBoard.Gap - .008f; var c = PlinkoColour(MachineGames.PlinkoPays[i]);
                k.Box(V(x, y, BoxFront + .012f), V(side, high, .024f), c, .008f);                                                   // ön yüz
                foreach (int e in new[] { -1, 1 }) k.Box(V(x + e * (side / 2 - .008f), y, z), V(.016f, high, deep), c, .005f);
                k.Box(V(x, y - .06f, z + .012f), V(side - .03f, high - .12f, deep - .03f), Pal.Black, .002f);                        // içi karanlık
                k.Box(V(x, BoxTop - .006f, BoxFront + .012f), V(side + .004f, .014f, .03f), Pal.Gold, .004f);
                k.Box(V(x, y + .035f, BoxFront - .003f), V(.128f, .125f, .012f), Pal.Gold, .006f);
                k.Box(V(x, y + .035f, BoxFront - .009f), V(.112f, .109f, .008f), Pal.Cream, .004f);
                PlinkoNumber(k, MachineGames.PlinkoPays[i], V(x, y + .035f, BoxFront - .015f), c is Pal.Yellow ? Pal.RedDark : Pal.Charcoal);
                k.Push(V(x, BoxLow + .055f, BoxFront), Quaternion.Euler(-90, 0, 0)); k.Lathe(new[] { P(.022f, 0), P(.022f, .006f), P(.012f, .02f), P(0, .022f) }, 12, Pal.Gold); k.Pop(); // topuz
            }
            // bölmeler: topu kutusuna indirir
            for (int i = 0; i <= PlinkoBoard.Boxes; i++)
            {
                float x = (i - PlinkoBoard.Boxes / 2f) * PlinkoBoard.Gap, h = .17f;
                if (i is 0 || i == PlinkoBoard.Boxes) continue;
                k.Box(V(x, BoxTop + h / 2, PlinkoBoard.Face - .06f), V(.012f, h, .12f), wood, .004f); k.Box(V(x, BoxTop + h, PlinkoBoard.Face - .06f), V(.018f, .012f, .126f), Pal.Gold, .005f);
            }

            // ---------- topun yuvası: iki pirinç kaşık ve küçük huni ----------
            foreach (int e in new[] { -1, 1 })
            {
                k.Push(V(e * .066f, PlinkoBoard.Hopper - .035f, PlinkoBoard.BallZ), Quaternion.Euler(0, 0, e * 38)); k.Box(Vector3.zero, V(.075f, .012f, .1f), Pal.Gold, .004f); k.Pop();
                k.Box(V(e * .1f, PlinkoBoard.Hopper + .02f, PlinkoBoard.BallZ), V(.012f, .09f, .1f), Pal.Gold, .004f);
            }

            // ---------- tepe: kemerli tabela ----------
            k.Box(V(0, FieldTop + .035f, .2f), V(outer * 2 + .05f, .09f, .42f), trim, .016f); k.Box(V(0, FieldTop + .035f, -.012f), V(outer * 2 + .03f, .02f, .016f), Pal.Gold, .005f);
            const int seg = 14; float half = .56f, rise = .2f, foot = FieldTop + .075f; var arch = new Vector2[seg + 3]; var ring = new Vector3[seg + 1];
            for (int i = 0; i <= seg; i++) { float a = i * PI / seg; arch[i] = new(Cos(a) * half, foot + .11f + Sin(a) * rise); ring[i] = V(Cos(a) * (half - .02f), foot + .11f + Sin(a) * (rise - .02f), .042f); }
            arch[seg + 1] = new(-half, foot); arch[seg + 2] = new(half, foot);
            k.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); k.Slab(arch, -.16f, -.05f, wood, .016f); k.Pop();
            k.Tube(ring, .012f, Pal.Gold, 6);
            k.Box(V(0, foot + .125f, .046f), V(.84f, .2f, .016f), Pal.Gold, .012f); k.Box(V(0, foot + .125f, .038f), V(.8f, .165f, .016f), Pal.Black, .01f);
            NeonText(k, "PLINKO", V(0, foot + .125f, .02f), .62f, .1f, glow, .0095f);

            // ---------- kol ----------
            k.Push(PlinkoBoard.Pivot); k.Push(V(-.02f, 0, 0), Quaternion.Euler(0, 0, -90)); k.Cylinder(Vector3.zero, .055f, .035f, Pal.Gold, 14); k.Pop(); k.Pop();
            var arm = s.Part(PlinkoDrop.Lever, PlinkoBoard.Pivot);
            arm.Rod(V(.022f, 0, 0), PlinkoBoard.Knob, .013f, Pal.Steel, 8); arm.Ellipsoid(PlinkoBoard.Knob, Vector3.one * .042f, Pal.Red, 14, 10); arm.Ellipsoid(V(.022f, 0, 0), Vector3.one * .024f, Pal.SteelDark, 10, 6);

            // ---------- ip ışıklar: tepeden iki yana sarkan tel ----------
            var bulbs = s.Part(PlinkoDrop.Bulbs, Vector3.zero); bulbs.S = Sub.Glow; int hung = 0;
            void String(Vector3 a, Vector3 b, float sag, int n)
            {
                var wire = new Vector3[n * 2 + 1];
                for (int i = 0; i < wire.Length; i++) { float u = i / (wire.Length - 1f); wire[i] = Vector3.Lerp(a, b, u) + Vector3.down * (sag * 4 * u * (1 - u)); }
                k.Tube(wire, .0045f, Pal.Black, 5);
                for (int i = 0; i < n; i++)
                {
                    var p = wire[i * 2 + 1]; k.Cylinder(p + V(0, -.022f, 0), .011f, .02f, Pal.Charcoal, 8, .002f);
                    var at = p + V(0, -.04f, 0); k.Ellipsoid(at, Vector3.one * .017f, Pal.Cream, 8, 6); // sönük ampul
                    bulbs.Ellipsoid(at, Vector3.one * .021f, hung++ % 4 == 3 ? glow : Pal.GlowWarm, 8, 6);
                }
            }
            foreach (int e in new[] { -1, 1 })
            {
                String(V(e * .54f, foot + .1f, .03f), V(e * outer, FieldTop + .06f, -.02f), .05f, 3);
                String(V(e * outer, FieldTop + .03f, -.02f), V(e * (outer - .01f), 1.42f, -.012f), 0, 5);
                String(V(e * (outer - .01f), 1.42f, -.012f), V(e * outer, .56f, -.012f), 0, 5);
            }
            String(V(-outer, FieldTop + .02f, -.03f), V(0, FieldTop - .005f, -.03f), .07f, 6); String(V(0, FieldTop - .005f, -.03f), V(outer, FieldTop + .02f, -.03f), .07f, 6);

            // ---------- top ----------
            var ball = s.Part("screen", V(0, PlinkoBoard.Hopper, PlinkoBoard.BallZ));
            ball.Ellipsoid(Vector3.zero, Vector3.one * PlinkoBoard.Ball, (_, pitch) => Abs(pitch) < 15 ? Pal.Red : Pal.White, null, 24, 14);

            // ---------- arka yüz: duvardan çekilirse çıplak kalmaz ----------
            for (int i = -1; i <= 1; i++) k.Box(V(i * .6f, FieldTop / 2 + .05f, PlinkoBack - .002f), V(.08f, FieldTop - .2f, .012f), trim, .003f);

            s.Light(V(0, 1.75f, -.5f), glow, 2.4f, 1);
            s.Seat(PlinkoBoard.Stand, PlinkoBoard.StandYaw, 0, SeatKind.Table);
            s.Foot(outer * 2 + .12f, PlinkoBack + .8f, 0, (PlinkoBack - .8f) / 2); s.o.height = foot + .34f;
            s.o.nav = new() { new Rect(-outer - .03f, -.02f, outer * 2 + .06f, PlinkoBack + .02f) }; // önü yürünür, yalnız dolap kapatır
        }

        /// Kutunun üstündeki kat: 5 kare boyunda rakamlar.
        static void PlinkoNumber(MeshKit k, int n, Vector3 at, Pal c)
        {
            string text = n.ToString(); const float px = .0135f; float x = at.x - ScreenCanvas.Width(text) * px / 2;
            foreach (char ch in text)
            {
                var g = PixelFont.Of(ch);
                for (int r = 0; r < g.Length; r++)
                    for (int i = 0; i < g[r].Length;)
                    {
                        int j = i; while (j < g[r].Length && g[r][j] == g[r][i]) j++;
                        if (g[r][i] == '#') k.Box(V(x + (i + j) / 2f * px, at.y + (g.Length / 2f - r - .5f) * px, at.z), V((j - i) * px, px, .004f), c, 0);
                        i = j;
                    }
                x += (g[0].Length + 1) * px;
            }
        }

        /// Kazanan kutunun çevresindeki ışıklı çerçeve.
        public static void PlinkoLit(MeshKit k)
        {
            k.S = Sub.Glow; float w = PlinkoBoard.Gap - .004f, y = (BoxTop + BoxLow) / 2, h = BoxTop - BoxLow + .016f, z = BoxFront - .012f;
            foreach (int e in new[] { -1, 1 }) { k.Box(V(e * (w / 2 - .007f), y, z), V(.014f, h, .02f), Pal.GlowWarm, .004f); k.Box(V(0, y + e * (h / 2 - .007f), z), V(w, .014f, .02f), Pal.GlowWarm, .004f); }
        }
    }
}
