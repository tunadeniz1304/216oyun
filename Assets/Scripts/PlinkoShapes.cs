using System.Collections.Generic;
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

        /// Kolun çekilme süresi: top bu an bırakılır.
        public const float Pull = .32f;

        public static float PegY(int row) => Top - row * Step;
        public static float BoxX(int box) => (box - (Boxes - 1) / 2f) * Gap;
        /// Bu sıradaki çivi sayısı ve çivinin yeri.
        public static int Pegs(int row) => row % 2 == 0 ? Boxes - 1 : Boxes;
        public static float PegX(int row, int i) => (i - (Pegs(row) - 1) / 2f) * Gap;

        /// Sonucun belli olduğu an: top kutusunun ortasında.
        public static float End(PlinkoRound r) => PlinkoFall.Of(r).End;
        /// Bu ana kadar duyulan çarpma; bütün düşüşte duyulan (sonuncusu kutunun dibi).
        public static int Taps(PlinkoRound r, float t) => PlinkoFall.Of(r).Hits(t);
        public static int Taps(PlinkoRound r) => PlinkoFall.Of(r).Taps;
        public static Vector3 At(PlinkoRound r, float t) { var p = PlinkoFall.Of(r).Place(t); return new Vector3(p.x, p.y, BallZ); }
        /// Topun kendi çevresinde dönüşü, derece: sürtündüğü çividen gelir.
        public static float Spin(PlinkoRound r, float t) => PlinkoFall.Of(r).Turn(t) * Rad2Deg;

        /// Kolun eğimi: hızla iner, yavaş kalkar.
        public static float Tilt(float t) => -58 * (t < .2f ? SmoothStep(0, 1, t / .2f) : 1 - SmoothStep(0, 1, (t - .34f) / .5f));
        /// Müşterinin eli bu ana kadar kolun topuzundadır.
        public const float Grip = .42f;
        /// Kolun topuzunun yeri, eşyanın ölçüsünde.
        public static Vector3 KnobAt(float t) => Pivot + Quaternion.Euler(Tilt(t), 0, 0) * Knob;
    }

    /// Topun baştan hesaplanan düşüşü (#1206): yer çekimi, çarpmada kaybolan hız, sürtünmeyle dönüş. Her çarpmada küçük bir pay
    /// denenir; top elin yolundan ayrılırsa o pay atılır, bir başkası denenir. Unity fiziği karışmaz, aynı el hep aynı düşer.
    public class PlinkoFall
    {
        /// Bir uçuş: bu andan sonraki değişe kadar top yalnız düşer. hit: bu uçuş duyulan bir çarpmayla başladı.
        public struct Leg { public float t, x, y, vx, vy, angle, spin; public bool hit; }
        public readonly List<Leg> legs = new();
        /// Topun kutunun dibine ilk değdiği ve yerine oturduğu an; ilk değişe kadarki sesli çarpmalar.
        public float Floor, End; public int Taps;

        /// Yer çekimi; çarpmada hızın geri dönen payı (en az, en çok); çivinin yanından sürterek geçerken kalan hız; bir çarpmanın en çok kaç derece sapabildiği.
        const float G = 10, Soft = .25f, Hard = .45f, Slip = .95f, Tilt = 24;
        /// Düşüşün en kısa ve en uzun süresi, topun en hızlı düşüşü. Bir çarpmada denenen pay, bir tohumda denenen çarpma.
        const float Quick = 1.95f, Slow = 2.72f, Fast = 3.4f; const int Tries = 4, Budget = 80;
        /// Hesabın adımı; bundan yavaş çarpma duyulmaz; topun ortasının yan duvara, bölmenin tepesine ve çiviye değdiği uzaklıklar.
        const float Slice = 1 / 120f, Quiet = .3f, Wall = PlinkoBoard.Boxes * PlinkoBoard.Gap / 2 - PlinkoBoard.Ball - .004f, Post = .009f, PostTop = .667f, Reach = PlinkoBoard.Ball + PlinkoBoard.Peg;
        /// Aynı yolun kaç ayrı düşüşü var.
        public const int Looks = 32;
        static readonly Dictionary<int, PlinkoFall> made = new();

        readonly int[] gaps = new int[PlinkoBoard.Rows]; readonly int box; uint dice; int left;

        public static PlinkoFall Of(PlinkoRound r)
        {
            int look = Min((int)(r.shake * Looks), Looks - 1), key = r.path * Looks + look;
            if (!made.TryGetValue(key, out var f)) made[key] = f = new PlinkoFall(r, key);
            return f;
        }
        PlinkoFall(PlinkoRound r, int key)
        {
            box = r.Box; for (int row = 0, right = 0; row < gaps.Length; row++) gaps[row] = right += r.path >> row & 1;
            for (uint seed = 1; ; seed++)
            {
                dice = (uint)(key + 1) * 2654435761u ^ seed * 40503u; left = Budget; legs.Clear();
                legs.Add(new Leg { t = PlinkoBoard.Pull, y = PlinkoBoard.Hopper, vx = Lerp(-.14f, .14f, Luck()) });
                if (Next(0) && End is > Quick and < Slow) break;
            }
        }
        float Luck() { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return (dice & 0xffffff) / (float)0x1000000; }

        static (float x, float y) At(in Leg l, float s) => (l.x + l.vx * s, l.y + l.vy * s - G * s * s / 2);
        /// Bu sırada topun geçmesi gereken aralığın ortası.
        float Way(int row) => (gaps[row] - (row + 1) / 2f) * PlinkoBoard.Gap;

        /// Son uçuşu bir sonraki değişe kadar sürer, oradan devam eder. row: topun daha geçmediği ilk sıra. Yoldan çıkarsa false.
        bool Next(int row)
        {
            if (--left < 0) return false;
            var l = legs[^1]; float s = 0, nx = 0, ny = 0;
            while (true)
            {
                float was = s; s += Slice; var (x, y) = At(l, s);
                if (Touch(x, y, out nx, out ny))
                {
                    for (int i = 0; i < 6; i++) { float half = (was + s) / 2; var (hx, hy) = At(l, half); if (Touch(hx, hy, out float ax, out float ay)) { s = half; nx = ax; ny = ay; } else was = half; }
                    s = was; break;
                }
                if (G * s - l.vy > Fast) return false; // çivilere değmeden boşluğa düşüyor
                if (y <= PlinkoBoard.Landing) return Land(l, (l.vy + Sqrt(l.vy * l.vy + 2 * G * (l.y - PlinkoBoard.Landing))) / G);
                if (row < PlinkoBoard.Rows && y < PlinkoBoard.PegY(row)) { if (Abs(x - Way(row)) > PlinkoBoard.Gap / 2) return false; row++; }
                if (y < PostTop && Abs(x - PlinkoBoard.BoxX(box)) > PlinkoBoard.Gap / 2) return false;
                if (row > 0 && y > PlinkoBoard.PegY(row - 1) + Reach) return false;
            }
            var (px, py) = At(l, s); // bundan sonra hiç takılmasa da geç kalır
            if (l.t + s + Sqrt(2 * (py - PlinkoBoard.Landing) / G) > Slow - .27f) return false;
            float vx = l.vx, vy = l.vy - G * s, into = -(vx * nx + vy * ny);
            // sapma daha çok gitmesi gereken yana denenir
            float want = Sign(px - (row < PlinkoBoard.Rows ? Way(row) : PlinkoBoard.BoxX(box)));
            for (int i = 0, n = legs.Count; i < Tries; i++)
            {
                float a = want * Lerp(-Tilt * .3f, Tilt, Luck()) * Deg2Rad * Clamp01(into), mx = nx * Cos(a) - ny * Sin(a), my = nx * Sin(a) + ny * Cos(a);
                float hard = vx * mx + vy * my, slide = -vx * my + vy * mx, back = Max(-hard * Lerp(Soft, Hard, Luck()), .12f);
                float grip = slide * Slip; // çivi topu biraz tutar, kaybolan hız dönüşe geçer
                var to = new Leg { t = l.t + s, x = px, y = py, vx = mx * back - my * grip, vy = my * back + mx * grip, angle = l.angle + l.spin * s, spin = Lerp(l.spin, slide / PlinkoBoard.Ball, .6f), hit = into > Quiet && s > .02f }; // iki yere birden değen top tek ses verir
                if (to.vx * nx + to.vy * ny < .1f) { float more = .1f - (to.vx * nx + to.vy * ny); to.vx += nx * more; to.vy += ny * more; }
                legs.Add(to);
                if (Next(row)) return true;
                legs.RemoveRange(n, legs.Count - n);
                if (left < 0) return false;
            }
            return false;
        }

        /// Çanak gibi dip: ilk sekiş topu ortaya getirir, ikincisi küçüktür, sonra durur.
        bool Land(in Leg l, float s)
        {
            float vy = l.vy - G * s, x = l.x + l.vx * s, t = l.t + s, angle = l.angle + l.spin * s, mid = PlinkoBoard.BoxX(box), up = -vy * .36f, air = 2 * up / G;
            if (l.hit && s < .02f) { var one = l; one.hit = false; legs[^1] = one; } // dibin sesiyle üst üste binmesin
            Floor = t; Taps = 1; foreach (var a in legs) if (a.hit) Taps++;
            float vx = (mid - x) / air, spin = -vx / PlinkoBoard.Ball;
            legs.Add(new Leg { t = t, x = x, y = PlinkoBoard.Landing, vx = vx, vy = up, angle = angle, spin = spin, hit = true });
            End = t + air; up *= .42f;
            legs.Add(new Leg { t = End, x = mid, y = PlinkoBoard.Landing, vy = up, angle = angle + spin * air });
            legs.Add(new Leg { t = End + 2 * up / G, x = mid, y = PlinkoBoard.Landing, angle = angle + spin * air });
            return true;
        }

        /// Top burada çiviye, yan duvara ya da kutu bölmesine değiyor mu? Yön, değilen yerden topa.
        static bool Touch(float x, float y, out float nx, out float ny)
        {
            nx = ny = 0;
            if (Abs(x) > Wall) { nx = -Sign(x); return true; }
            int row = RoundToInt((PlinkoBoard.Top - y) / PlinkoBoard.Step);
            if (row is >= 0 and < PlinkoBoard.Rows)
            {
                int last = PlinkoBoard.Pegs(row) - 1, i = Clamp(RoundToInt(x / PlinkoBoard.Gap + last / 2f), 0, last);
                if (Near(x - PlinkoBoard.PegX(row, i), y - PlinkoBoard.PegY(row), Reach, ref nx, ref ny)) return true;
            }
            float dx = x - Clamp(RoundToInt(x / PlinkoBoard.Gap), 1 - PlinkoBoard.Boxes / 2, PlinkoBoard.Boxes / 2 - 1) * PlinkoBoard.Gap; // iki uçta bölme yok, duvar var
            if (y > PostTop) return Near(dx, y - PostTop, PlinkoBoard.Ball + Post, ref nx, ref ny);
            if (Abs(dx) < PlinkoBoard.Ball + Post) { nx = Sign(dx); return true; }
            return false;
        }
        static bool Near(float dx, float dy, float r, ref float nx, ref float ny)
        {
            float d = dx * dx + dy * dy; if (d >= r * r) return false;
            d = Sqrt(d); nx = dx / d; ny = dy / d; return true;
        }

        /// Bu andaki uçuş ve başından beri geçen süre. Top bırakılmadan önce ve durduktan sonra süre ilerlemez.
        Leg Now(float t, out float s)
        {
            int i = legs.Count - 1; while (i > 0 && legs[i].t > t) i--;
            s = i == legs.Count - 1 ? 0 : Max(t - legs[i].t, 0); return legs[i];
        }
        public Vector2 Place(float t) { var (x, y) = At(Now(t, out float s), s); return new Vector2(x, y); }
        public float Turn(float t) { var l = Now(t, out float s); return l.angle + l.spin * s; }
        public int Hits(float t) { int n = 0; foreach (var l in legs) if (l.hit && l.t <= t) n++; return n; }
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
                for (int i = 0; i < PlinkoBoard.Pegs(row); i++)
                {
                    var p = V(PlinkoBoard.PegX(row, i), PlinkoBoard.PegY(row), PlinkoBoard.Face);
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
