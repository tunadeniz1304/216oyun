using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// House Edge'in koltuğu, sandalyesi ve taburesi (#956). Oturma yüksekliği ve kapladığı yer eskisiyle aynıdır; eski modlar kendi modelini çizer.
    /// Masaların çevresinde çok kez tekrar ettikleri için dosyadan değil, az üçgenli parçalardan kurulur.
    public static partial class Shapes
    {
        static void Stud(MeshKit k, Vector3 at, float r = .0085f) => k.Ellipsoid(at, V(r, r, r), Pal.Gold, 5, 3);

        /// Arkaya doğru kıvrılan sırt: iç ve dış yarıçap arasında kalan yay. half: yarı açı, derece.
        static Vector2[] Curve(float inner, float outer, float half, int n = 6)
        {
            var o = new Vector2[2 * (n + 1)];
            for (int i = 0; i <= n; i++)
            {
                float a = Lerp(-half, half, i / (float)n) * Deg2Rad;
                o[i] = P(Sin(a) * outer, -Cos(a) * outer);
                o[2 * n + 1 - i] = P(Sin(a) * inner, -Cos(a) * inner);
            }
            return o;
        }

        /// look 0 pirinç, 1 krom, 2 koyu ayak ve alçak sırt.
        static void NewStool(MeshKit k, Vector3 p, float yaw, Pal fabric, float h, bool back, int look)
        {
            var metal = look switch { 1 => Pal.SteelBright, 2 => Pal.Charcoal, _ => Pal.Gold };
            var trim = look == 1 ? Pal.SteelBright : Pal.Gold;
            k.Push(p, yaw);
            k.Lathe(new[] { P(0, 0), P(.175f, 0), P(.175f, .012f), P(.13f, .032f), P(.045f, .05f), P(.026f, .09f), P(.024f, h - .1f), P(.08f, h - .075f), P(0, h - .075f) }, 14, metal);
            if (h < .5f) // bar taburesinin halkasını bar çizer
            {
                const float y = .17f, r = .115f;
                Ring(k, V(0, y, 0), r, r, .011f, trim);
                for (int i = 0; i < 3; i++) { float a = i * 2 * PI / 3; k.Rod(V(0, y, 0), V(Sin(a) * r, y, Cos(a) * r), .008f, trim, 3); }
            }
            k.Lathe(new[] { P(.17f, h - .08f), P(.185f, h - .075f), P(.185f, h - .06f) }, 16, trim);
            k.Lathe(new[] { P(.18f, h - .062f), P(.195f, h - .035f), P(.185f, h - .005f), P(.13f, h + .013f), P(0, h + .015f) }, 16, fabric, 1, 1, 80);
            if (back)
            {
                float low = h + .13f, top = h + (look == 2 ? .27f : .33f);
                for (int s = -1; s <= 1; s += 2) k.Tube(new[] { V(s * .1f, h - .06f, -.14f), V(s * .105f, h + .05f, -.182f), V(s * .105f, low + .09f, -.186f) }, .011f, metal, 5);
                k.Slab(Curve(.172f, .21f, 52), low, top, fabric, .012f);
                if (look > 0) // üst kenarda ince metal
                {
                    var rail = new Vector3[7];
                    for (int i = 0; i < 7; i++) { float a = Lerp(-52, 52, i / 6f) * Deg2Rad; rail[i] = V(Sin(a) * .191f, top + .004f, -Cos(a) * .191f); }
                    k.Tube(rail, .01f, trim, 5);
                }
            }
            k.Pop();
        }

        /// look 0 düğmeli minder, 1 çıtalı, 2 oval sırt. Üçünde de arka ayaklar sırtın yanına kadar tek parça çıkar.
        static void NewChair(MeshKit k, Vector3 p, float yaw, Pal fabric, Pal wood, int look)
        {
            k.Push(p, yaw);
            for (int x = -1; x <= 1; x += 2)
            {
                k.Push(V(x * .165f, 0, .15f)); k.Lathe(new[] { P(0, 0), P(.013f, 0), P(.02f, .24f), P(.013f, .27f), P(.024f, .3f), P(.024f, .36f) }, 7, wood); k.Pop();
                k.Tube(new[] { V(x * .172f, .002f, -.19f), V(x * .172f, .38f, -.168f), V(x * .168f, .6f, -.185f), V(x * .15f, .79f, -.22f) }, .018f, wood, 6);
            }
            k.Box(V(0, .36f, 0), V(.39f, .05f, .37f), wood, .014f);
            k.Box(V(0, .4f, .008f), V(.37f, .07f, .345f), fabric, .03f);
            k.Tube(new[] { V(-.152f, .785f, -.219f), V(-.08f, .825f, -.227f), V(.08f, .825f, -.227f), V(.152f, .785f, -.219f) }, .02f, wood, 6);
            // sırt: arka ayakların eğimine yatar, minderin ön yüzü oturana (+z) bakar
            k.Push(V(0, .62f, -.19f), Quaternion.Euler(-9, 0, 0));
            if (look == 1)
            {
                k.Box(V(0, -.14f, 0), V(.33f, .035f, .026f), wood, .008f);
                for (int i = -1; i <= 1; i++) k.Box(V(i * .085f, .03f, 0), V(i == 0 ? .06f : .03f, .32f, .018f), wood, .006f);
            }
            else if (look == 2)
            {
                k.Ellipsoid(V(0, .03f, -.004f), V(.155f, .15f, .02f), wood, 12, 5); k.Ellipsoid(V(0, .03f, .01f), V(.125f, .12f, .026f), fabric, 12, 5);
                k.Box(V(0, -.14f, 0), V(.33f, .035f, .026f), wood, .008f);
            }
            else
            {
                k.Box(V(0, .015f, 0), V(.31f, .31f, .045f), fabric, .02f);
                for (int row = 0; row < 3; row++) for (int i = 0; i < 2 - row % 2; i++) Stud(k, V(row % 2 == 1 ? 0 : (i - .5f) * .15f, .1f - row * .085f, .023f));
            }
            k.Pop();
            k.Pop();
        }

        /// Kolları ve sırtının üstü yuvarlak koltuk. Oturan yüzü -z tarafına bakar.
        static void NewArmchair(Shape s)
        {
            var k = s.k; float L = Max(s.L, .8f), arm = L / 2 - .087f; var seam = Palette.Seam(s.A);
            k.Box(V(0, .17f, 0), V(L - .04f, .16f, .66f), s.A, .04f);
            k.Box(V(0, .4f, .27f), V(L - .06f, .5f, .17f), s.A, .05f);
            k.Rod(V(-L / 2 + .015f, .635f, .275f), V(L / 2 - .015f, .635f, .275f), .08f, s.A, 14);
            for (int e = -1; e <= 1; e += 2)
            {
                float x = e * arm;
                k.Box(V(x, .3f, -.02f), V(.145f, .32f, .64f), s.A, .035f);
                k.Rod(V(x, .465f, -.35f), V(x, .465f, .27f), .085f, s.A, 14);
                Stud(k, V(x, .465f, -.352f), .014f); Stud(k, V(e * (L / 2 - .015f), .635f, .275f), .014f);
                for (int i = 0; i < 8; i++) { float a = i * PI / 4; Stud(k, V(x + Sin(a) * .063f, .465f + Cos(a) * .063f, -.351f)); }
                for (int z = -1; z <= 1; z += 2) { k.Push(V(e * (L / 2 - .09f), 0, z * .27f)); k.Lathe(new[] { P(0, 0), P(.02f, 0), P(.026f, .03f), P(.02f, .045f), P(.042f, .075f), P(.042f, .095f) }, 9, s.B); k.Pop(); }
            }
            for (int i = 0; i < 9; i++) Stud(k, V((i - 4) * (L - .16f) / 8, .145f, -.331f));
            float one = L - .32f;
            k.Box(V(0, .3f, -.07f), V(one, .14f, .54f), s.A, .05f); Piping(k, V(0, .345f, -.07f), Quaternion.Euler(90, 0, 0), one - .05f, .49f, .05f, seam);
            k.Push(V(0, .5f, .165f), Quaternion.Euler(10, 0, 0)); k.Box(Vector3.zero, V(one, .3f, .11f), s.A, .045f); Tufts(k, one - .1f, .15f, -.0555f, seam);
            for (int i = 0; i < 3; i++) Stud(k, V((i - 1) * (one - .1f) / 2, .075f, -.06f));
            k.Pop();
            s.Seat(V(0, 0, -.08f), 180, .38f, SeatKind.Lounge);
            s.Foot(L, .74f, 0, 0); s.o.height = .72f;
        }

        // ---------- ayrı satılan üç eşya: PackSalon ----------
        public static void FanLamp(Shape s)
        {
            s.k.Model(ModelFile.Get("decolamp"), name => ModelColour(s, name));
            s.Light(V(0, 1.15f, -.1f), Pal.GlowWarm, 4f, 3f); s.Foot(.6f, .42f); s.o.height = 1.32f;
        }
        public static void MirrorColumn(Shape s)
        {
            s.k.Model(ModelFile.Get("mirrorcolumn"), name => ModelColour(s, name));
            s.Foot(.56f, .56f); s.o.height = 1.66f;
        }
        /// Taburesi önünde (-z), kapağı açık. Sahnedeki piyanistin çaldığı piyano bu değildir, o eskisi.
        public static void GrandPiano(Shape s)
        {
            s.k.Push(V(0, 0, .12f)); s.k.Model(ModelFile.Get("pianogold"), name => ModelColour(s, name)); s.k.Pop();
            s.Foot(1.2f, 2.06f); s.o.height = 1.5f;
        }
    }
}
