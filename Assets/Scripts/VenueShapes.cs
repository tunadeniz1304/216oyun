using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// House Edge ile gelen eşyalar: klima, avize, kamera, müzik kutusu, lavabo ve WC, vestiyer, yazar kasa, telefon, radyo ve yerdeki çöp.
    public static partial class Shapes
    {
        /// -z'ye bakan yüzde çalışmak için: içeride y öne, z yukarı olur.
        static void Facing(MeshKit k, float x, float y, float z) => k.Push(V(x, y, z), Quaternion.Euler(-90, 0, 0));

        // ---------- hedef ödülleri ----------
        /// Kupaların ortak rafı: ahşap pano, altın çerçeve, raf ve plaket. Rafın üstü y = -.27.
        static MeshKit TrophyShelf(Shape s)
        {
            var k = s.k; k.Box(V(0, .04f, -.02f), V(.72f, .86f, .04f), Pal.Gold, .015f); k.Box(V(0, .04f, -.045f), V(.64f, .78f, .02f), Pal.RedDark, .008f);
            k.Box(V(0, -.3f, -.16f), V(.62f, .06f, .26f), Pal.WoodDark, .015f); k.Box(V(0, -.3f, -.295f), V(.26f, .045f, .014f), Pal.Gold, .005f);
            s.Light(V(0, .1f, -.6f), Pal.GlowWarm, 1.6f, .9f); s.Foot(.74f, .9f); s.o.height = .4f; return k;
        }
        public static void TrophyCup(Shape s)
        {
            var k = TrophyShelf(s); k.Push(V(0, -.27f, -.17f));
            k.Box(V(0, .035f, 0), V(.2f, .07f, .2f), Pal.WoodBlack, .012f);
            k.Lathe(new[] { P(0, .07f), P(.085f, .07f), P(.08f, .09f), P(.03f, .12f), P(.024f, .19f), P(.05f, .22f), P(.11f, .29f), P(.14f, .4f), P(.15f, .52f), P(.158f, .53f), P(.15f, .54f), P(.135f, .53f), P(.12f, .4f), P(0, .32f) }, 24, Pal.Gold);
            for (int e = -1; e <= 1; e += 2) k.Tube(new[] { V(e * .14f, .49f, 0), V(e * .2f, .5f, 0), V(e * .235f, .45f, 0), V(e * .22f, .37f, 0), V(e * .17f, .31f, 0), V(e * .11f, .3f, 0) }, .015f, Pal.Gold, 8);
            k.Pop();
        }
        public static void TrophyWhale(Shape s)
        {
            var k = TrophyShelf(s); k.Push(V(0, -.27f, -.17f));
            k.Box(V(0, .025f, 0), V(.3f, .05f, .2f), Pal.WoodBlack, .012f); k.Rod(V(0, .05f, 0), V(0, .2f, 0), .018f, Pal.Gold);
            // gövde sola bakar, kuyruk sağda yukarı kalkar
            k.Ellipsoid(V(-.05f, .27f, 0), V(.19f, .115f, .1f), Pal.Gold, 20, 12); k.Ellipsoid(V(-.07f, .235f, -.012f), V(.15f, .075f, .092f), Pal.Cream, 18, 10);
            k.Tube(new[] { V(.05f, .28f, 0), V(.14f, .3f, 0), V(.2f, .36f, 0), V(.225f, .44f, 0) }, .04f, Pal.Gold, 10);
            for (int e = -1; e <= 1; e += 2) { k.Push(V(.225f + e * .055f, .475f, 0), Quaternion.Euler(0, 0, e * 28)); k.Ellipsoid(Vector3.zero, V(.075f, .026f, .04f), Pal.Gold, 12, 8); k.Pop(); }
            k.Push(V(-.03f, .2f, -.1f), Quaternion.Euler(0, 0, -30)); k.Ellipsoid(Vector3.zero, V(.065f, .022f, .03f), Pal.GoldDark, 12, 8); k.Pop();
            k.Ellipsoid(V(-.165f, .29f, -.075f), Vector3.one * .013f, Pal.Black, 8, 6);
            // fışkıran su
            for (int e = -1; e <= 1; e += 2) k.Tube(new[] { V(-.09f, .38f, 0), V(-.09f + e * .02f, .45f, 0), V(-.09f + e * .06f, .475f, 0), V(-.09f + e * .085f, .44f, 0) }, .01f, Pal.MirrorBlue, 6);
            k.Pop();
        }
        public static void TrophyKey(Shape s)
        {
            var k = TrophyShelf(s); k.Push(V(0, -.27f, -.17f));
            k.Box(V(0, .03f, 0), V(.22f, .06f, .18f), Pal.WoodBlack, .012f);
            var ring = new Vector3[17]; for (int i = 0; i <= 16; i++) { float a = PI * 2 * i / 16; ring[i] = V(Cos(a) * .1f, .47f + Sin(a) * .1f, 0); }
            k.Tube(ring, .026f, Pal.Gold, 10); k.Rod(V(0, .06f, 0), V(0, .38f, 0), .026f, Pal.Gold, 12); k.Ellipsoid(V(0, .36f, 0), V(.045f, .025f, .045f), Pal.GoldDark, 12, 8);
            k.Box(V(.065f, .11f, 0), V(.11f, .04f, .035f), Pal.Gold, .008f); k.Box(V(.055f, .185f, 0), V(.09f, .04f, .035f), Pal.Gold, .008f); k.Pop();
        }

        // ---------- duvarda duranlar ----------

        public static void AirConditioner(Shape s)
        {
            var k = s.k; float w = s.L; const float f = -.262f; Pal line = s.A == Pal.Charcoal ? Pal.Gray : Pal.SteelDark;
            k.Box(V(0, .02f, -.015f), V(w - .1f, .3f, .03f), Pal.SteelDark, .01f); k.Box(V(0, .02f, -.145f), V(w, .36f, .23f), s.A, .045f);
            // hava girişi: koyu yarık ve panjurlar
            k.Box(V(0, .1f, f), V(w - .13f, .13f, .012f), Pal.Black, .004f); for (int i = 0; i < 4; i++) { k.Push(V(0, .052f + i * .032f, f - .008f), Quaternion.Euler(28, 0, 0)); k.Box(Vector3.zero, V(w - .14f, .02f, .012f), s.A, .004f); k.Pop(); }
            k.Box(V(0, .012f, f), V(w - .13f, .012f, .012f), line, .003f);
            // üfleyen ağız, açık kanat ve uçuşan kurdeleler
            float vw = w - .34f, vx = -.09f; k.Box(V(vx, -.07f, f), V(vw, .075f, .012f), Pal.Black, .004f); k.Push(V(vx, -.108f, f), Quaternion.Euler(-32, 0, 0)); k.Box(V(0, 0, -.045f), V(vw, .014f, .1f), s.A, .005f); k.Pop();
            Pal[] c = { Pal.Red, Pal.Blue, Pal.Yellow }; for (int i = 0; i < 3; i++) { float x = vx + (i - 1) * vw * .32f; k.Push(V(x, -.16f, f - .08f), Quaternion.Euler(-48, 0, 0)); k.Box(V(0, 0, -.05f), V(.028f, .006f, .11f), c[i], .001f); k.Pop(); k.Push(V(x, -.232f, f - .15f), Quaternion.Euler(-70, 0, 0)); k.Box(V(0, 0, -.045f), V(.028f, .006f, .1f), c[i], .001f); k.Pop(); }
            // düğmeler, çalışma ışığı ve boru
            for (int i = 0; i < 2; i++) { Facing(k, w / 2 - .16f + i * .08f, -.07f, f + .004f); k.Cylinder(Vector3.zero, .028f, .03f, Pal.Charcoal, 14, .006f); k.Pop(); }
            k.S = Sub.Glow; k.Box(V(w / 2 - .12f, -.112f, f), V(.05f, .012f, .01f), Pal.GlowGreen, .003f); k.S = Sub.Palette;
            k.Tube(new[] { V(w / 2 - .02f, -.06f, -.09f), V(w / 2 + .045f, -.06f, -.09f), V(w / 2 + .065f, -.08f, -.06f), V(w / 2 + .065f, -.08f, -.004f) }, .02f, Pal.LightGray, 8);
            s.Foot(w + .1f, .44f); s.o.height = .4f;
        }

        public static void SecurityCamera(Shape s)
        {
            var k = s.k; float yaw = s.d.variant == 1 ? 38 : s.d.variant == 2 ? -38 : 0; Pal hood = s.A is Pal.Charcoal or Pal.Black ? Pal.LightGray : Pal.Charcoal;
            Facing(k, 0, -.03f, 0); k.Lathe(new[] { P(0, 0), P(.1f, 0), P(.1f, .018f), P(.07f, .035f), P(0, .035f) }, 18, Pal.SteelDark); k.Pop(); k.Rod(V(0, -.03f, -.03f), V(0, -.03f, -.16f), .026f, Pal.SteelDark); k.Ellipsoid(V(0, -.03f, -.17f), Vector3.one * .046f, Pal.Steel, 12, 8);
            // Oyuncu yukarıdan bakar: gövde az eğik, güneşlik koyu ve kısa ki mercek görünsün.
            k.Push(V(0, -.01f, -.17f), Quaternion.Euler(-9, yaw, 0)); k.Box(V(0, .01f, -.15f), V(.2f, .18f, .4f), s.A, .03f); k.Box(V(0, .112f, -.14f), V(.225f, .022f, .43f), hood, .01f); k.Box(V(0, .01f, -.03f), V(.205f, .185f, .05f), hood, .02f);
            k.Box(V(0, .005f, -.352f), V(.17f, .15f, .014f), Pal.Black, .006f); Facing(k, -.012f, -.004f, -.355f); k.Lathe(new[] { P(.066f, 0), P(.069f, .06f), P(.056f, .068f), P(.051f, .04f), P(.03f, .05f), P(0, .056f) }, 22, (i, _) => i < 3 ? Pal.SteelDark : i == 3 ? Pal.Blue : Pal.MirrorBlue, 1, 1, 40); k.Pop();
            k.S = Sub.Glow; k.Ellipsoid(V(.066f, .058f, -.36f), V(.017f, .017f, .012f), Pal.GlowRed, 8, 6); k.S = Sub.Palette; k.Pop();
            s.Foot(yaw == 0 ? .3f : .62f, .34f); s.o.height = .3f;
        }

        public static void Payphone(Shape s)
        {
            var k = s.k; const float px = .05f; k.Box(V(0, 0, -.012f), V(.52f, .88f, .024f), Pal.Steel, .008f);
            // yan kanatlar, alınlık ve üstündeki ahize resmi
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * .25f, .05f, -.11f), V(.022f, .72f, .2f), Pal.SteelDark, .008f);
            k.Box(V(0, .42f, -.12f), V(.54f, .13f, .23f), s.A, .025f); k.Box(V(0, .435f, -.238f), V(.19f, .026f, .012f), Pal.White, .008f); for (int e = -1; e <= 1; e += 2) k.Box(V(e * .078f, .413f, -.238f), V(.045f, .045f, .012f), Pal.White, .012f);
            // telefonun gövdesi: jeton yeri, kadran, para iadesi
            k.Box(V(px, .01f, -.1f), V(.31f, .52f, .15f), s.A, .035f); k.Box(V(px, .035f, -.178f), V(.25f, .38f, .012f), Pal.LightGray, .012f); k.Box(V(px, .165f, -.187f), V(.13f, .07f, .014f), Pal.SteelDark, .006f); k.Box(V(px, .168f, -.195f), V(.07f, .012f, .006f), Pal.Black, .002f);
            Facing(k, px, .02f, -.184f); k.Lathe(new[] { P(0, 0), P(.095f, 0), P(.095f, .016f), P(.088f, .022f), P(.036f, .022f), P(.034f, .03f), P(0, .032f) }, 24, (i, _) => i >= 5 ? s.A : Pal.Charcoal); for (int i = 0; i < 10; i++) { float a = (i * 30 + 45) * Deg2Rad; k.Cylinder(V(Cos(a) * .063f, .02f, Sin(a) * .063f), .013f, .005f, Pal.White, 8, .001f); } k.Pop();
            k.Box(V(px, -.115f, -.187f), V(.12f, .06f, .014f), Pal.SteelDark, .006f); k.Box(V(px, -.118f, -.194f), V(.085f, .034f, .008f), Pal.Black, .003f);
            // ahize ve kıvrımlı kordonu
            const float hx = -.165f; k.Box(V(hx + .03f, .1f, -.09f), V(.08f, .05f, .12f), Pal.Steel, .012f); k.Tube(new[] { V(hx, .17f, -.155f), V(hx, .09f, -.185f), V(hx, 0, -.185f), V(hx, -.08f, -.155f) }, .027f, Pal.Black, 10); k.Ellipsoid(V(hx, .175f, -.135f), V(.046f, .046f, .042f), Pal.Black, 12, 8); k.Ellipsoid(V(hx, -.085f, -.135f), V(.046f, .046f, .042f), Pal.Black, 12, 8);
            var cord = new Vector3[97]; for (int i = 0; i < cord.Length; i++) { float t = i / 96f, a = t * 2 * PI * 12, r = .017f * Clamp01(Min(t, 1 - t) * 12); cord[i] = V(Lerp(hx, px, t) + Cos(a) * r, Lerp(-.12f, -.24f, t) - .13f * Sin(PI * t), -.14f + Sin(a) * r); } k.Tube(cord, .0075f, Pal.Charcoal, 5);
            // alttaki raf ve rehber
            k.Box(V(0, -.42f, -.12f), V(.52f, .028f, .22f), Pal.Steel, .008f); k.Box(V(.08f, -.387f, -.115f), V(.24f, .04f, .17f), Pal.White, .004f); k.Box(V(.08f, -.363f, -.115f), V(.25f, .01f, .18f), Pal.Yellow, .003f); k.Box(V(-.045f, -.387f, -.115f), V(.012f, .056f, .18f), Pal.Yellow, .003f);
            s.Foot(.56f, .94f); s.o.height = .9f;
        }

        // ---------- tavandan sarkan ----------

        public static void Chandelier(Shape s)
        {
            // Ekip kararı (#733): House Edge'de tavan avizeleri tamamen kaldırıldı; eski modlar korunur.
            if (GameMode.HouseEdge) { s.Foot(1.14f, 1.14f); s.o.nav = new(); s.o.height = 0; return; }
            var k = s.k; float y = s.L; Pal g = s.B;
            k.Lathe(new[] { P(0, 2.97f), P(.04f, 2.97f), P(.13f, 3.02f), P(.14f, 3.05f), P(0, 3.05f) }, 20, g); k.Rod(V(0, y + .68f, 0), V(0, 3f, 0), .012f, g, 6); for (float q = y + .76f; q < 2.94f; q += .1f) k.Ellipsoid(V(0, q, 0), V(.024f, .04f, .024f), g, 8, 6);
            k.Lathe(new[] { P(0, y), P(.03f, y + .012f), P(.042f, y + .045f), P(.02f, y + .08f), P(.05f, y + .1f), P(.14f, y + .15f), P(.15f, y + .18f), P(.05f, y + .22f), P(.032f, y + .28f), P(.058f, y + .35f), P(.032f, y + .42f), P(.095f, y + .47f), P(.1f, y + .5f), P(.032f, y + .55f), P(.02f, y + .68f), P(0, y + .68f) }, 20, g, 1, 1, 60);
            void Drop(Vector3 at, float z) { k.Push(at, 0, z); k.Lathe(new[] { P(0, -.1f), P(.022f, -.045f), P(.012f, -.012f), P(0, 0) }, 6, Pal.MirrorBlue, 1, 1, 20); k.Pop(); }
            void Ring(int n, float r, float y0, float turn)
            {
                Vector3 At(float a, float q, float h) => V(Sin(a) * q, y0 + h, Cos(a) * q);
                for (int i = 0; i < n; i++)
                {
                    float a = (i + turn) * 2 * PI / n, b = (i + 1 + turn) * 2 * PI / n;
                    k.Tube(new[] { At(a, .05f, .01f), At(a, r * .3f, -.05f), At(a, r * .62f, -.065f), At(a, r * .88f, -.02f), At(a, r, .07f) }, .015f, g, 6); Drop(At(a, r * .6f, -.075f), 1);
                    k.Push(At(a, r, .06f)); k.Lathe(new[] { P(0, 0), P(.03f, .004f), P(.062f, .03f), P(.056f, .034f), P(0, .028f) }, 14, g); k.Cylinder(V(0, .03f, 0), .02f, .085f, Pal.Cream, 10, .003f); k.S = Sub.Glow; k.Lathe(new[] { P(0, .11f), P(.024f, .135f), P(.026f, .155f), P(.012f, .195f), P(0, .215f) }, 10, s.A, 1, 1, 80); k.S = Sub.Palette; k.Pop(); Drop(At(a, r + .045f, .085f), .7f);
                    for (int j = 1; j < 6; j++) { float t = j / 6f; k.Ellipsoid(Vector3.Lerp(At(a, r, .07f), At(b, r, .07f), t) + Vector3.down * (.32f * t * (1 - t)), Vector3.one * .013f, j == 3 ? Pal.White : Pal.MirrorBlue, 6, 5); }
                }
            }
            Ring(8, .5f, y + .17f, 0); Ring(5, .27f, y + .47f, .5f); Drop(V(0, y + .005f, 0), 1.2f);
            s.Light(V(0, y + .1f, 0), s.A, 5.5f, 3.4f); s.Foot(1.14f, 1.14f); s.o.nav = new(); s.o.height = y + .7f;
        }

        // ---------- yerde duranlar ----------

        /// Üstü yarım daire, altı düz pano. hw: yarı genişlik, h: yükseklik, up: yerden yükseklik.
        static Vector2[] ArchShape(float hw, float h, float up)
        {
            const int seg = 18; var o = new Vector2[seg + 3]; o[0] = new Vector2(hw, up); for (int i = 0; i <= seg; i++) { float a = PI * i / seg; o[i + 1] = new Vector2(Cos(a) * hw, up + h - hw + Sin(a) * hw); } o[seg + 2] = new Vector2(-hw, up); return o;
        }

        public static void Jukebox(Shape s)
        {
            var k = s.k; const float f = -.2f, cy = 1f; Pal dark = s.B is Pal.WoodDark or Pal.WoodBlack ? Pal.WoodMid : Pal.WoodDark;
            k.Box(V(0, .05f, .02f), V(.98f, .1f, .58f), Pal.WoodBlack, .02f);
            Facing(k, 0, 0, .28f); k.Loft(ArchShape(.47f, 1.39f, .08f), new[] { P(-.03f, 0), P(0, .03f), P(0, .44f), P(-.03f, .47f), P(-.05f, .48f) }, i => i == 0 ? dark : s.B, true); k.Loft(ArchShape(.45f, 1.36f, .09f), new[] { P(0, .46f), P(0, .495f), P(-.012f, .505f), P(-.03f, .505f), P(-.036f, .48f) }, Pal.Gold, false, false); k.Pop();
            // gövdeyi dolanan ışıklı borular
            Vector3[] Arc(float r, float y0) { var p = new Vector3[21]; p[0] = V(r, y0, f - .025f); for (int i = 0; i <= 18; i++) { float a = PI * i / 18; p[i + 1] = V(Cos(a) * r, cy + Sin(a) * r, f - .025f); } p[20] = V(-r, y0, f - .025f); return p; }
            k.S = Sub.Glow; k.Tube(Arc(.365f, .17f), .032f, s.A, 10); k.Tube(Arc(.29f, .74f), .018f, Pal.GlowWarm, 8); k.S = Sub.Palette;
            for (int e = -1; e <= 1; e += 2) foreach (float y in new[] { .17f, .62f, 1f }) k.Box(V(e * .365f, y, f - .025f), V(.09f, .04f, .085f), Pal.Gold, .012f); k.Box(V(0, cy + .365f, f - .025f), V(.05f, .1f, .085f), Pal.Gold, .015f);
            // camın arkasında dönen plak ve iğne kolu
            Facing(k, 0, 0, f + .01f); k.Loft(ArchShape(.25f, .5f, .75f), new[] { P(0, 0), P(0, .012f) }, Pal.Navy); k.Pop();
            k.Push(V(0, cy + .015f, f - .008f), Quaternion.Euler(-90, 0, 0)); k.Lathe(new[] { P(.2f, 0), P(.2f, .012f), P(.15f, .014f), P(.145f, .011f), P(.1f, .013f), P(.075f, .013f), P(.072f, .017f), P(.012f, .018f), P(0, .024f) }, 28, (i, _) => i < 5 ? i == 2 ? Pal.DarkGray : Pal.Black : i == 7 ? Pal.Steel : i == 5 ? Pal.Gold : Pal.Red); k.Pop();
            k.Rod(V(.19f, cy + .13f, f - .03f), V(.07f, cy - .03f, f - .036f), .009f, Pal.Steel, 6); k.Ellipsoid(V(.19f, cy + .13f, f - .026f), Vector3.one * .024f, Pal.Gold, 8, 6);
            // şarkı listesi ve seçme düğmeleri
            k.Push(V(0, .72f, f - .03f), Quaternion.Euler(38, 0, 0)); k.Box(Vector3.zero, V(.62f, .15f, .06f), Pal.Gold, .012f); k.Box(V(0, .005f, -.03f), V(.58f, .115f, .008f), Pal.Cream, .003f); for (int r = 0; r < 2; r++) for (int i = 0; i < 6; i++) k.Box(V(-.235f + i * .094f, .033f - r * .054f, -.035f), V(.08f, .02f, .006f), (i + r) % 2 == 0 ? Pal.Red : Pal.Teal, .002f); k.Pop();
            k.Box(V(0, .625f, f - .02f), V(.62f, .055f, .06f), Pal.Charcoal, .012f); for (int i = 0; i < 9; i++) k.Box(V(-.256f + i * .064f, .628f, f - .055f), V(.042f, .03f, .02f), i % 3 == 2 ? Pal.Red : Pal.White, .006f);
            // hoparlör: kumaşın önünde yaldızlı çubuklar
            k.Box(V(0, .355f, f - .004f), V(.62f, .44f, .02f), Pal.RedDark, .006f); for (int i = -4; i <= 4; i++) k.Rod(V(i * .064f, .15f, f - .022f), V(i * .064f, .56f, f - .022f), .01f, Pal.Gold, 6); for (int e = -1; e <= 1; e += 2) { k.Box(V(0, .355f + e * .215f, f - .02f), V(.64f, .03f, .035f), Pal.Gold, .008f); k.Box(V(e * .31f, .355f, f - .02f), V(.03f, .44f, .035f), Pal.Gold, .008f); }
            Facing(k, 0, .355f, f - .02f); k.Lathe(new[] { P(.12f, 0), P(.12f, .02f), P(.105f, .03f), P(.09f, .022f), P(.05f, .026f), P(.03f, .036f), P(0, .04f) }, 22, (i, _) => i < 3 ? Pal.Gold : i < 5 ? Pal.Red : Pal.Gold); k.Pop();
            s.Light(V(0, 1f, -.7f), s.A, 2.8f, 1.5f); s.Foot(.98f, .62f, 0, 0); s.o.height = 1.5f;
        }

        /// Lavabo ve klozetin malzemesi mekâna göre (#554): arka oda eskimiş, kulüp siyah ve neonlu, kumarhane koyu ahşap, mermer ve altın.
        /// Oyuncunun seçtiği renk (Shape.A) üçünde de görünür: fayansta ya da şeritte ve kapının panosunda. Eski modlarda ilk hali.
        class Washing
        {
            public Pal wall, seam, line = Pal.White, trim = Pal.Steel, dark = Pal.SteelDark, door = Pal.WoodWhite, inset, knob = Pal.Gold;
            public Pal tile, top = Pal.White, band, grout = Pal.Gray, cap = Pal.White;
            public Pal frame = Pal.Gold, seat = Pal.WoodMid, glow = Pal.GlowWarm;
            public bool worn, neon, bin;
        }
        static int WashLook => GameMode.HouseEdge && Tycoon.Game.I?.Venue is { } v ? v.hall.room.look : 0;
        /// Catalog.Build aynı eşyanın modelini saklar: mekân değişince yeniden çizilsin.
        internal static string WashKey => "|wc" + WashLook;
        static Washing WashOf(Pal a)
        {
            Pal pale = a == Pal.White ? Pal.LightGray : a;
            var m = new Washing { wall = pale, seam = a == Pal.Navy ? Pal.Steel : Pal.SteelDark, inset = pale, tile = a, band = a == Pal.White ? Pal.Teal : Pal.GoldDark, bin = WashLook > 0 };
            switch (WashLook)
            {
                case 1:
                    (m.trim, m.dark, m.knob, m.frame, m.door, m.top, m.cap, m.line, m.grout) = (Pal.Zinc, Pal.Iron, Pal.Iron, Pal.WoodMid, Pal.Beige, Pal.Cream, Pal.Beige, Pal.Beige, Pal.BeigeDark);
                    m.worn = true; break;
                case Tycoon.ClubVenue.Look:
                    (m.wall, m.seam, m.line, m.door, m.dark, m.knob) = (Pal.Charcoal, Pal.Black, Pal.Steel, Pal.Black, Pal.DarkGray, Pal.Steel);
                    (m.tile, m.top, m.band, m.grout, m.cap) = (Pal.Charcoal, Pal.Black, a, Pal.DarkGray, Pal.Steel);
                    (m.frame, m.seat, m.glow, m.neon) = (Pal.Black, Pal.Black, Pal.GlowPink, true); break;
                case Tycoon.CasinoVenue.Look:
                    (m.wall, m.seam, m.line, m.door, m.trim, m.dark) = (Pal.WoodDark, Pal.GoldDark, Pal.Gold, Pal.WoodRed, Pal.Gold, Pal.GoldDark);
                    (m.tile, m.top, m.band, m.grout, m.cap) = (Pal.White, Pal.White, pale, Pal.LightGray, Pal.Gold);
                    m.seat = Pal.WoodDark; break;
            }
            return m;
        }

        /// Lavabonun ve klozetin sırtındaki fayanslı pano.
        static void TileBack(MeshKit k, float w, float h, float z, Washing m)
        {
            // koyu derz arka planı fayans çizgilerini belirginleştirir
            k.Box(V(0, h / 2, z), V(w, h, .05f), m.grout, .008f); int nx = 5, ny = RoundToInt(h / (w / nx)); float a = (w - .02f) / nx, b = (h - .05f) / ny;
            for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
            {
                Pal c = y >= ny - 2 ? m.top : y == ny - 3 ? m.band : m.tile;
                if (m.worn && (x * 7 + y * 5) % 13 == 4) continue; // düşmüş fayansın yerinde sıva
                k.Box(V((x - (nx - 1) / 2f) * a, .015f + (y + .5f) * b, z - .026f), V(a - .015f, b - .015f, .013f), c, .004f);
            }
            k.Box(V(0, h, z - .005f), V(w + .03f, .035f, .075f), m.cap, .01f);
        }

        /// Klozetin kabini: iki yanda çerçeveli bölme, önde kilit/göstergeli kapı. Bölmeler yere değmez, çelik ayaklarla durur. Kapı ayrı parçadır, PlacedItem açar.
        static void Stall(Shape s)
        {
            const float front = -.74f, back = .375f, half = .38f, gap = .29f, low = .12f, top = 1.5f;
            var k = s.k; var m = WashOf(s.A); Pal wall = m.wall, seam = m.seam;
            float y = (low + top) / 2, h = top - low, depth = back - front, midZ = (front + back) / 2;
            for (int e = -1; e <= 1; e += 2)
            {
                float sx = e * (half - .005f);
                // kalınlaştırılmış yan bölme + dış/iç panel ve fayans derz çizgileri
                k.Box(V(sx, y, midZ), V(.046f, h, depth), wall, .008f);
                // yatay panel kuşakları ve fayans bölmeleri (yan duvarın düz kutu gibi görünmesini kırar)
                foreach (float hy in new[] { low + .04f, low + h * .34f, low + h * .67f, top - .04f })
                    k.Box(V(sx, hy, midZ), V(.054f, .016f, depth - .02f), hy > low + h * .5f ? m.line : seam, .003f);
                for (int i = 1; i <= 3; i++)
                {
                    float pz = Lerp(front, back, i / 4f);
                    k.Box(V(sx, y, pz), V(.052f, h - .06f, .012f), seam, .002f);
                }
                // ön pilaster (kapı yanı dikmesi) + yatay derz çizgileri
                float px = e * (gap + half) / 2, pw = half - gap + .035f;
                k.Box(V(px, y, front), V(pw, h, .045f), wall, .008f);
                foreach (float hy in new[] { low + h * .34f, low + h * .67f })
                    k.Box(V(px, hy, front), V(pw + .004f, .014f, .052f), seam, .002f);
                // köşe çelik dikmeler, ayaklar ve taban rozetleri
                foreach (float z in new[] { front, back - .03f })
                {
                    k.Box(V(e * (half - .004f), y, z), V(.052f, h + .01f, .048f), m.dark, .006f);
                    k.Cylinder(V(e * half, 0, z), .024f, low, m.trim, 10, .003f);
                    k.Cylinder(V(e * half, 0, z), .038f, .018f, m.dark, 10, .003f);
                }
                k.Box(V(e * half, top, midZ), V(.058f, .036f, depth + .03f), m.trim, .008f);
            }
            // üst alınlık kirişi ve köşe bağlantıları
            k.Box(V(0, top, front), V(half * 2 + .05f, .04f, .056f), m.trim, .008f);
            k.Box(V(0, top - .028f, front - .004f), V(gap * 2 + .04f, .018f, .044f), m.dark, .004f);

            // kapı: çerçeveli gövde, çelik tekme plakası, menteşeler, kol ve dolu/boş göstergesi
            var d = s.Part("door", V(gap, 0, front));
            float dw = gap * 2 - .015f, dh = h - .04f;
            d.Box(V(-gap, y, 0), V(dw, dh, .032f), m.door, .008f);
            // üst ve alt gömme paneller + orta kuşak
            d.Box(V(-gap, y + .3f, -.018f), V(gap * 2 - .15f, h * .35f, .009f), m.inset, .003f);
            d.Box(V(-gap, y - .26f, -.018f), V(gap * 2 - .15f, h * .32f, .009f), m.inset, .003f);
            d.Box(V(-gap, y + .03f, -.018f), V(dw - .04f, .018f, .008f), seam, .002f);
            // alt tekme plakası (iki yüzde)
            d.Box(V(-gap, low + .11f, 0), V(dw - .02f, .14f, .038f), m.trim, .004f);
            // menteşeler (sağ kenarda)
            foreach (float hy in new[] { low + .28f, top - .26f })
                d.Box(V(-.012f, hy, -.012f), V(.026f, .075f, .034f), m.dark, .004f);
            // kapı kolları (iki yüzde)
            foreach (int e in new[] { -1, 1 }) d.Box(V(-gap * 2 + .075f, y - .01f, e * .03f), V(.026f, .11f, .03f), m.knob, .008f);
            // dolu/boş gösterge plakası (dış yüzde, kolun üstünde, oyun mesafesinden okunur)
            float lx = -gap * 2 + .095f, ly = y + .13f;
            d.Box(V(lx, ly, -.02f), V(.082f, .072f, .018f), m.dark, .005f);
            d.Box(V(lx, ly + .014f, -.028f), V(.064f, .026f, .008f), Pal.White, .002f);
            d.S = Sub.Glow;
            d.Box(V(lx - .011f, ly + .014f, -.033f), V(.036f, .02f, .006f), Pal.GlowGreen, .002f); // boş (yeşil) gösterge
            d.S = Sub.Palette;
            d.Box(V(lx + .019f, ly + .014f, -.032f), V(.016f, .02f, .005f), Pal.Red, .001f); // dolu (kırmızı) ayrımı
            d.Box(V(lx, ly - .017f, -.03f), V(.024f, .014f, .01f), m.trim, .003f); // kilit yuvası
            // iç yüzde sürgü kilidi
            d.Box(V(lx, ly - .01f, .022f), V(.068f, .038f, .014f), m.dark, .004f);
            d.Box(V(lx - .01f, ly - .01f, .032f), V(.036f, .012f, .012f), m.knob, .003f);

            if (m.neon) { k.S = Sub.Glow; k.Rod(V(-half, top + .035f, front - .01f), V(half, top + .035f, front - .01f), .014f, m.glow, 6); k.S = Sub.Palette; }
            if (m.worn) // yan bölmenin dibinde pas, kapıda soyulmuş boya
            {
                for (int e = -1; e <= 1; e += 2) for (int i = 0; i < 3; i++) k.Box(V(e * (half - .005f), low + .05f + i % 2 * .03f, Lerp(front, back, .2f + i * .3f)), V(.056f, .07f + i * .02f, .1f), i == 1 ? Pal.BrickDark : Pal.Brick, .004f);
                d.Box(V(-gap * 1.5f, low + .3f, -.019f), V(.1f, .06f, .006f), Pal.WoodMid, .002f); d.Box(V(-gap * .6f, y + .12f, -.019f), V(.06f, .09f, .006f), Pal.WoodMid, .002f);
            }

            s.Seat(V(0, 0, -.5f), 0, 0, SeatKind.Stall); s.Foot(half * 2 + .04f, back - front + .035f, 0, (front + back) / 2); s.o.height = top + .03f;
        }

        public static void Washroom(Shape s)
        {
            var k = s.k; var m = WashOf(s.A); Pal w = Pal.Porcelain; const float W = .72f;
            if (s.d.variant == 1)
            {
                float zb = .35f; TileBack(k, W, 1.2f, zb, m);
                // klozet: ayak, tekne, ahşap oturak, kalkık kapak, rezervuar
                k.Push(V(0, 0, -.1f)); k.Lathe(new[] { P(0, 0), P(.13f, 0), P(.135f, .03f), P(.1f, .1f), P(.105f, .2f), P(.19f, .34f), P(.2f, .395f), P(.19f, .405f), P(.135f, .4f), P(.1f, .33f), P(0, .27f) }, 26, (i, _) => i == 9 ? Pal.MirrorBlue : w, .98f, 1.22f, 60); k.Lathe(new[] { P(.125f, .405f), P(.2f, .403f), P(.208f, .415f), P(.2f, .432f), P(.135f, .434f), P(.122f, .425f), P(.125f, .405f) }, 26, m.seat, .98f, 1.22f, 60); k.Pop();
                k.Box(V(0, .28f, .15f), V(.2f, .26f, .24f), w, .03f); k.Box(V(0, .385f, .19f), V(.3f, .05f, .2f), w, .02f);
                var lid = MeshKit.Circle(1, 24); for (int i = 0; i < lid.Length; i++) lid[i] = new Vector2(lid[i].x * .185f, lid[i].y * .175f + .175f); k.Push(V(0, .432f, .135f), Quaternion.Euler(-88, 0, 0)); k.Slab(lid, 0, .025f, m.seat, .008f); k.Pop();
                k.Box(V(0, .62f, .245f), V(.45f, .38f, .15f), w, .035f); k.Box(V(0, .825f, .24f), V(.48f, .04f, .18f), w, .015f); k.Cylinder(V(0, .843f, .24f), .03f, .014f, m.trim, 12, .004f);
                // tuvalet kâğıdı ve fırça
                k.Box(V(.29f, .66f, .315f), V(.1f, .1f, .02f), m.trim, .006f); k.Push(V(.345f, .63f, .265f), Quaternion.Euler(0, 0, 90)); k.Cylinder(Vector3.zero, .055f, .1f, Pal.White, 16, .006f); k.Cylinder(V(0, -.004f, 0), .02f, .108f, Pal.WoodLight, 10, .002f); k.Pop(); k.Box(V(.295f, .565f, .212f), V(.095f, .09f, .006f), Pal.White, .001f);
                k.Cylinder(V(-.28f, 0, .24f), .055f, .14f, s.A == Pal.White ? Pal.Teal : s.A, 14, .012f); k.Rod(V(-.28f, .12f, .24f), V(-.28f, .36f, .24f), .012f, w, 8);
                Stall(s); return;
            }
            float z = .24f; TileBack(k, W, 1.52f, z, m);
            // lavabo: ayak, tekne, musluk, sabun, ayna, duvar aksesuarları
            k.Push(V(0, 0, -.03f)); k.Lathe(new[] { P(0, 0), P(.15f, 0), P(.155f, .03f), P(.09f, .1f), P(.07f, .34f), P(.11f, .54f), P(.24f, .64f), P(.29f, .73f), P(.292f, .775f), P(.27f, .785f), P(.235f, .765f), P(.17f, .69f), P(.04f, .665f), P(0, .665f) }, 28, (i, _) => i == 12 ? Pal.DarkGray : i is 10 or 11 ? Pal.GlassClear : w, 1, .84f, 60); k.Pop();
            // lavabo altı krom gider borusu ve su vanası
            k.Tube(new[] { V(0, .58f, .02f), V(0, .48f, .06f), V(0, .48f, .21f) }, .02f, m.trim, 8);
            k.Box(V(0, .75f, .15f), V(.5f, .075f, .14f), w, .025f); k.Tube(new[] { V(0, .78f, .16f), V(0, .92f, .16f), V(0, .96f, .13f), V(0, .955f, .06f), V(0, .915f, .035f) }, .017f, m.trim, 8); for (int e = -1; e <= 1; e += 2) { k.Cylinder(V(e * .13f, .785f, .155f), .017f, .05f, m.trim, 10, .004f); k.Cylinder(V(e * .13f, .83f, .155f), .032f, .022f, e < 0 ? Pal.Red : Pal.Blue, 12, .006f); }
            k.Box(V(.2f, .8f, .11f), V(.075f, .03f, .05f), Pal.Pink, .012f);
            // duvar tipi sıvı sabunluk (sol) ve kâğıt havluluk (sağ)
            k.Box(V(-.28f, 1.02f, z - .05f), V(.075f, .13f, .06f), m.trim, .012f);
            k.Box(V(-.28f, 1.03f, z - .082f), V(.048f, .07f, .01f), Pal.Teal, .003f);
            k.Box(V(-.28f, .94f, z - .058f), V(.022f, .028f, .024f), m.dark, .004f);
            k.Box(V(.28f, 1.03f, z - .055f), V(.11f, .15f, .07f), m.trim, .012f);
            k.Box(V(.28f, .935f, z - .065f), V(.085f, .055f, .012f), Pal.White, .002f);
            // ayna ve üst aydınlatma çubuğu
            k.Push(V(0, 1.24f, z - .035f)); Frame(k, .5f, .48f, .045f, .035f, m.frame); k.Box(V(0, 0, -.012f), V(.42f, .4f, .02f), Pal.MirrorBlue, .004f); k.Push(V(-.06f, .03f, -.0235f), Quaternion.Euler(0, 0, -35)); k.Box(Vector3.zero, V(.035f, .24f, .002f), w, .0005f); k.Box(V(.055f, 0, 0), V(.015f, .18f, .002f), w, .0005f); k.Pop(); k.Pop();
            k.Box(V(0, 1.505f, z - .065f), V(.38f, .032f, .05f), m.frame, .008f);
            k.S = Sub.Glow; k.Box(V(0, 1.49f, z - .072f), V(.32f, .014f, .028f), m.glow, .004f); k.S = Sub.Palette;
            if (m.neon) { k.S = Sub.Glow; k.Tube(new[] { V(-.27f, .98f, z - .06f), V(-.27f, 1.5f, z - .06f), V(.27f, 1.5f, z - .06f), V(.27f, .98f, z - .06f), V(-.27f, .98f, z - .06f) }, .01f, m.glow, 6); k.S = Sub.Palette; }
            if (m.worn) { k.Push(V(.06f, 1.2f, z - .06f), Quaternion.Euler(0, 0, 24)); k.Box(Vector3.zero, V(.006f, .3f, .003f), Pal.DarkGray, .001f); k.Box(V(.04f, .05f, 0), V(.09f, .005f, .003f), Pal.DarkGray, .001f); k.Pop(); } // aynadaki çatlak
            if (m.bin) // çöp kovası, havluluğun altında
            {
                k.Cylinder(V(.29f, 0, .1f), .075f, .3f, m.worn ? Pal.Zinc : m.wall == Pal.Charcoal ? Pal.Black : m.dark, 14, .01f);
                k.Cylinder(V(.29f, .3f, .1f), .08f, .02f, m.trim, 14, .006f); k.Ellipsoid(V(.285f, .325f, .095f), V(.045f, .03f, .04f), w, 8, 6);
            }
            s.Foot(.76f, .62f, 0, -.02f); s.o.height = 1.55f;
        }

        static readonly Pal[] CoatCols = { Pal.Navy, Pal.BeigeDark, Pal.RedDark, Pal.Charcoal, Pal.GreenDark, Pal.Leather, Pal.Gray };
        static void Hat(MeshKit k, Vector3 p, float yaw, Pal c, Pal band)
        {
            k.Push(p, yaw); k.Lathe(new[] { P(0, 0), P(.15f, .004f), P(.158f, .018f), P(.1f, .02f), P(.1f, .05f), P(.098f, .052f), P(.092f, .12f), P(.075f, .138f), P(.03f, .12f), P(0, .118f) }, 20, (i, _) => i == 3 ? band : c, 1, 1.1f, 60); k.Pop();
        }

        public static void CoatCheck(Shape s)
        {
            var k = s.k; float L = s.L; Pal b = s.B, back = b == Pal.WoodDark ? Pal.WoodMid : b == Pal.WoodMid ? Pal.WoodLight : b == Pal.WoodBlack ? Pal.WoodDark : b;
            int n = Max(4, RoundToInt(L / .2f)); for (int i = 0; i < n; i++) k.Box(V((i - (n - 1) / 2f) * (L - .06f) / n, .86f, .2f), V((L - .06f) / n - .008f, 1.64f, .035f), back, .006f);
            for (int e = -1; e <= 1; e += 2) k.Box(V(e * (L / 2 - .025f), .87f, 0), V(.055f, 1.74f, .44f), b, .012f); k.Box(V(0, .09f, 0), V(L - .08f, .14f, .42f), b, .012f); k.Box(V(0, 1.47f, 0), V(L - .08f, .035f, .42f), b, .01f); k.Box(V(0, 1.75f, 0), V(L + .06f, .055f, .48f), b, .015f);
            k.Rod(V(-L / 2 + .04f, 1.36f, 0), V(L / 2 - .04f, 1.36f, 0), .016f, Pal.Gold); foreach (float x in new[] { -L / 4, L / 4 }) k.Rod(V(x, 1.36f, 0), V(x, 1.46f, 0), .01f, Pal.Gold, 6);
            // askılar: ara sıra boş kalan var, her birinin numarası rafın alnında
            int c = Max(3, RoundToInt((L - .24f) / .2f));
            for (int i = 0; i < c; i++)
            {
                float x = (i - (c - 1) / 2f) * (L - .3f) / Max(1, c - 1); Facing(k, x, 1.47f, -.208f); k.Cylinder(Vector3.zero, .03f, .012f, Pal.Gold, 12, .003f); k.Pop();
                k.Push(V(x, 1.36f, 0), 58 + i * 7 % 3 * 9); k.Tube(new[] { V(0, .018f, .01f), V(0, 0, .02f), V(0, -.035f, 0), V(0, -.05f, 0) }, .006f, Pal.Steel, 5); for (int e = -1; e <= 1; e += 2) k.Rod(V(0, -.045f, 0), V(e * .15f, -.1f, 0), .012f, Pal.WoodLight, 6);
                if (i % 6 != 3)
                {
                    Pal p = CoatCols[i * 3 % CoatCols.Length], q = p is Pal.BeigeDark or Pal.Gray ? Pal.WoodDark : Pal.Cream; float len = .7f + i * 5 % 3 * .1f;
                    k.Lathe(new[] { P(0, -len), P(.165f, -len), P(.17f, -len + .02f), P(.145f, -len * .55f), P(.155f, -.24f), P(.15f, -.14f), P(.06f, -.07f), P(0, -.065f) }, 18, p, 1, .46f, 60); for (int e = -1; e <= 1; e += 2) k.Tube(new[] { V(e * .13f, -.13f, 0), V(e * .175f, -.3f, -.01f), V(e * .175f, -.55f, -.025f) }, .042f, p, 8);
                    if (i % 3 == 0) for (int e = -1; e <= 1; e += 2) { k.Push(V(e * .045f, -.27f, -.074f), Quaternion.Euler(0, 0, e * 6)); k.Box(Vector3.zero, V(.045f, .36f, .02f), i % 2 == 0 ? Pal.Red : q, .006f); k.Pop(); } else for (int j = 0; j < 3; j++) k.Ellipsoid(V(0, -.24f - j * .13f, -.072f), V(.012f, .012f, .006f), q, 8, 5);
                }
                k.Pop();
            }
            // rafta şapkalar ve bavul, altta ayakkabılar
            Hat(k, V(-L * .3f, 1.488f, -.02f), 20, Pal.Charcoal, Pal.Red); if (L > 1.5f) Hat(k, V(-L * .3f + .36f, 1.488f, 0), -15, Pal.BeigeDark, Pal.WoodDark); k.Push(V(L * .27f, 1.488f, .02f), -6); k.Box(V(0, .095f, 0), V(.38f, .19f, .22f), Pal.Leather, .025f); foreach (float x in new[] { -.1f, .1f }) k.Box(V(x, .095f, 0), V(.03f, .195f, .228f), Pal.LeatherDark, .006f); k.Pop();
            for (int i = 0; i < 2; i++) for (int e = 0; e < 2; e++) { k.Push(V(-L * .25f + i * L * .45f + e * .11f, .16f, -.08f), 4 - e * 8); Pal p = i == 0 ? Pal.Black : Pal.Leather; k.Box(V(0, .025f, -.03f), V(.075f, .05f, .2f), p, .022f); k.Box(V(0, .05f, .035f), V(.07f, .08f, .08f), p, .022f); k.Pop(); }
            s.Foot(L + .06f, .5f); s.o.height = 1.8f;
        }

        public static void CashRegister(Shape s)
        {
            var k = s.k; const float h = .82f; Pal b = s.B, back = b == Pal.WoodDark ? Pal.WoodMid : b; Pal key = s.A == Pal.Cream ? Pal.Charcoal : Pal.Cream;
            // tezgâh, barla aynı boyda
            k.Box(V(0, .4f, 0), V(.72f, .74f, .46f), b, .02f); k.Box(V(0, .05f, 0), V(.75f, .1f, .49f), Pal.WoodBlack, .015f); k.Slab(MeshKit.RoundRect(.8f, .54f, .05f), h - .05f, h, Pal.WoodBlack, .012f); k.Box(V(0, .43f, -.232f), V(.58f, .52f, .02f), back, .012f); k.Box(V(0, .43f, -.244f), V(.46f, .4f, .016f), b, .01f); k.Ellipsoid(V(.18f, .47f, -.262f), Vector3.one * .02f, Pal.Gold, 8, 6);
            // para çekmecesi: açık, banknotlar görünür
            k.Box(V(0, h + .075f, .05f), V(.54f, .15f, .38f), s.A, .018f); k.Box(V(0, h + .06f, -.2f), V(.47f, .09f, .16f), Pal.SteelDark, .008f); k.Box(V(0, h + .068f, -.288f), V(.52f, .125f, .024f), s.A, .01f); k.Box(V(0, h + .075f, -.304f), V(.13f, .022f, .014f), Pal.Gold, .006f);
            for (int i = 0; i < 3; i++) k.Box(V(-.155f + i * .115f, h + .108f, -.2f), V(.095f, .022f, .13f), i == 1 ? Pal.Leaf : Pal.Green, .003f); for (int i = 0; i < 3; i++) k.Cylinder(V(.18f, h + .1f, -.245f + i * .045f), .02f, .016f, i == 1 ? Pal.Steel : Pal.Gold, 10, .003f);
            // gövde, eğik tuş takımı, gösterge
            k.Box(V(0, h + .28f, .14f), V(.5f, .3f, .2f), s.A, .03f); k.Box(V(0, h + .19f, .03f), V(.48f, .12f, .28f), s.A, .02f); k.Push(V(0, h + .27f, -.015f), Quaternion.Euler(48, 0, 0)); k.Box(Vector3.zero, V(.5f, .27f, .08f), s.A, .02f); k.Box(V(-.005f, 0, -.04f), V(.45f, .225f, .01f), Pal.Black, .004f);
            for (int r = 0; r < 4; r++) for (int i = 0; i < 6; i++) k.Box(V(-.185f + i * .072f, .077f - r * .052f, -.052f), V(.054f, .036f, .024f), i == 5 ? r == 3 ? Pal.Green : Pal.Red : i == 0 ? Pal.Yellow : key == Pal.Charcoal ? Pal.White : key, .008f); k.Pop();
            k.Box(V(0, h + .43f, .15f), V(.12f, .1f, .1f), Pal.SteelDark, .01f); k.Box(V(0, h + .52f, .13f), V(.46f, .16f, .13f), s.A, .025f); k.Box(V(0, h + .52f, .063f), V(.4f, .11f, .01f), Pal.Black, .004f);
            // 7.77: üç yedi, bir nokta
            k.S = Sub.Glow; for (int i = 0; i < 3; i++) { float x = -.11f + i * .115f; k.Box(V(x, h + .556f, .056f), V(.062f, .013f, .008f), Pal.GlowGreen, .003f); for (int e = -1; e <= 1; e += 2) k.Box(V(x + .031f, h + .521f + e * .019f, .056f), V(.013f, .031f, .008f), Pal.GlowGreen, .003f); } k.Box(V(-.052f, h + .486f, .056f), V(.014f, .014f, .008f), Pal.GlowGreen, .003f); k.S = Sub.Palette;
            // fiş
            k.Push(V(.17f, h + .44f, .1f), Quaternion.Euler(28, 0, 0)); k.Box(V(0, .03f, 0), V(.085f, .13f, .006f), Pal.White, .001f); for (int i = 0; i < 3; i++) k.Box(V(-.008f, .06f - i * .026f, -.0035f), V(.05f, .007f, .002f), Pal.Gray, .0005f); k.Pop();
            s.Foot(.82f, .62f, 0, -.03f); s.o.height = 1.42f;
        }

        public static void CassetteRadio(Shape s)
        {
            var k = s.k; const float W = .86f, D = .36f, y = .5f; Pal b = s.B, trim = s.A is Pal.Charcoal ? Pal.Steel : Pal.Charcoal;
            // kaset dolu alçak dolap
            k.Box(V(0, y - .02f, 0), V(W, .04f, D + .02f), b, .012f); k.Box(V(0, .04f, 0), V(W - .02f, .08f, D), b, .012f); for (int e = -1; e <= 1; e += 2) k.Box(V(e * (W / 2 - .025f), y / 2, 0), V(.04f, y - .02f, D), b, .01f); k.Box(V(0, y / 2, D / 2 - .02f), V(W - .04f, y - .04f, .03f), Pal.WoodBlack, .004f); k.Box(V(0, .27f, 0), V(W - .06f, .024f, D - .03f), b, .006f);
            Pal[] sp = { Pal.Red, Pal.Cream, Pal.Teal, Pal.Yellow, Pal.Navy, Pal.Orange, Pal.White, Pal.Purple, Pal.Green }; const int n = 14; const float step = (W - .12f) / n;
            for (int r = 0; r < 2; r++) for (int i = 0; i < n; i++) { if ((i * 5 + r * 4) % 13 == 6) continue; float y0 = r == 0 ? .08f : .282f, hh = .135f + (i * 7 + r) % 3 * .008f, x = (i - (n - 1) / 2f) * step; Pal p = sp[(i * 4 + r * 5) % sp.Length]; k.Box(V(x, y0 + hh / 2, -.06f), V(step - .007f, hh, .16f), p, .005f); k.Box(V(x, y0 + hh * .55f, -.141f), V(step - .02f, hh * .42f, .004f), p is Pal.White or Pal.Cream ? Pal.Red : Pal.White, .001f); }
            // iki hoparlörlü radyo
            float c = y + .185f; k.Box(V(0, c, .01f), V(.76f, .33f, .18f), s.A, .035f); k.Box(V(0, y + .012f, .01f), V(.6f, .024f, .14f), Pal.Black, .006f); const float f = -.082f;
            for (int e = -1; e <= 1; e += 2) { Facing(k, e * .245f, c - .025f, f); k.Lathe(new[] { P(.12f, 0), P(.12f, .014f), P(.108f, .022f), P(.098f, .012f), P(.045f, .002f), P(.036f, .014f), P(0, .022f) }, 24, (i, _) => i < 3 ? Pal.Steel : i < 5 ? Pal.Black : Pal.Gold, 1, 1, 40); k.Pop(); }
            k.Box(V(0, c - .015f, f), V(.21f, .13f, .014f), trim, .006f); k.Box(V(0, c - .01f, f - .008f), V(.17f, .095f, .008f), Pal.Black, .003f); k.Box(V(0, c - .008f, f - .012f), V(.13f, .066f, .006f), Pal.Cream, .003f); for (int e = -1; e <= 1; e += 2) { Facing(k, e * .034f, c - .01f, f - .013f); k.Cylinder(Vector3.zero, .017f, .008f, Pal.Charcoal, 12, .002f); k.Cylinder(V(0, .004f, 0), .007f, .008f, Pal.White, 8, .001f); k.Pop(); } k.Box(V(0, c + .018f, f - .015f), V(.13f, .012f, .004f), Pal.Red, .001f);
            for (int i = 0; i < 5; i++) k.Box(V(-.084f + i * .042f, c - .105f, f - .01f), V(.034f, .026f, .026f), i == 0 ? Pal.Red : Pal.LightGray, .006f);
            k.Box(V(0, c + .115f, f), V(.66f, .05f, .012f), Pal.Black, .005f); k.S = Sub.Glow; k.Box(V(-.06f, c + .115f, f - .007f), V(.44f, .028f, .008f), Pal.GlowWarm, .003f); k.Box(V(-.13f, c + .115f, f - .012f), V(.012f, .034f, .006f), Pal.GlowRed, .002f); k.S = Sub.Palette; for (int i = 0; i < 2; i++) { Facing(k, .22f + i * .07f, c + .115f, f - .004f); k.Cylinder(Vector3.zero, .024f, .024f, Pal.Steel, 12, .005f); k.Pop(); }
            // kulp ve anten
            float t = c + .16f; k.Tube(new[] { V(-.31f, t, .02f), V(-.31f, t + .085f, .02f), V(-.27f, t + .115f, .02f), V(.27f, t + .115f, .02f), V(.31f, t + .085f, .02f), V(.31f, t, .02f) }, .018f, trim, 8); k.Rod(V(.34f, t - .01f, .07f), V(.47f, t + .36f, .07f), .007f, Pal.Steel, 6); k.Ellipsoid(V(.47f, t + .365f, .07f), Vector3.one * .014f, Pal.Steel, 8, 6);
            s.Foot(W + .04f, D + .06f); s.o.height = 1.25f;
        }

        // ---------- yerdeki çöp (kirlilik olayı) ----------

        /// Eşya değildir, dükkânda görünmez: Tycoon/Venue/Litter.cs koyar. 0: kâğıtlar, 1: dökülen içki, 2: şişeler ve kutular.
        public static void Litter(MeshKit k, int kind)
        {
            void Ball(float x, float z, float r, Pal c, int seed) => k.Ellipsoid(V(x, r * .8f, z), V(r, r * .85f, r), (_, _) => c, (a, p) => 1 + .16f * Sin(a * .09f + seed) * Cos(p * .11f + seed * 2) + .1f * Sin(a * .05f - p * .13f + seed), 9, 7, 12);
            void Paper(float x, float y, float z, float w, float d, float yaw, Pal c) { k.Push(V(x, y, z), Quaternion.Euler(-3, yaw, 2)); k.Box(V(0, .006f, 0), V(w, .006f, d), c, .001f); k.Pop(); }
            void Butt(float x, float z, float yaw) { k.Push(V(x, .013f, z), Quaternion.Euler(0, yaw, 90)); k.Cylinder(Vector3.zero, .012f, .05f, Pal.White, 8, .001f); k.Cylinder(V(0, .05f, 0), .0125f, .028f, Pal.Orange, 8, .001f); k.Pop(); }
            void Cup(float x, float z, float yaw, Pal c) { k.Push(V(x, .055f, z), Quaternion.Euler(0, yaw, 82)); k.Lathe(new[] { P(0, 0), P(.038f, 0), P(.054f, .13f), P(.058f, .134f), P(.05f, .13f), P(.036f, .01f), P(0, .01f) }, 16, (i, _) => i is 2 or 3 ? Pal.White : i > 3 ? Pal.Cream : c, 1, 1, 40); k.Pop(); }
            void Lying(float x, float z, float yaw, Pal c) { k.Push(V(x, .042f, z), Quaternion.Euler(0, yaw, 90)); Bottle(k, 0, 0, 0, c, 1.1f); k.Pop(); }
            void Can(float x, float z, float yaw, Pal c) { k.Push(V(x, .042f, z), Quaternion.Euler(0, yaw, 90)); k.Lathe(new[] { P(0, 0), P(.036f, 0), P(.042f, .012f), P(.042f, .125f), P(.036f, .137f), P(0, .134f) }, 14, (i, _) => i == 2 ? c : Pal.Steel); k.Pop(); }
            if (kind == 0)
            {
                Ball(-.2f, .08f, .075f, Pal.White, 1); Ball(.12f, .2f, .06f, Pal.Cream, 4); Ball(.26f, -.12f, .068f, Pal.White, 7); Paper(-.05f, 0, -.14f, .2f, .14f, 24, Pal.Cream); Paper(.02f, .004f, -.06f, .17f, .12f, -38, Pal.White); Paper(-.33f, 0, -.12f, .09f, .2f, 62, Pal.Yellow);
                Card(k, .3f, .001f, .1f, 50, 1); Card(k, -.12f, .001f, .28f, -20, -1); Cup(-.02f, .04f, 35, Pal.Red); Butt(.14f, -.26f, 10); Butt(.18f, -.02f, 80); Butt(-.24f, -.26f, -35);
            }
            else if (kind == 1)
            {
                var o = MeshKit.Circle(1, 26); for (int i = 0; i < o.Length; i++) { float a = i * 2 * PI / o.Length; o[i] *= .27f * (1 + .2f * Sin(a * 3 + .6f) + .1f * Sin(a * 5)); } k.Loft(o, new[] { P(0, .001f), P(-.012f, .008f), P(-.03f, .009f) }, Pal.Orange); for (int i = 0; i < 4; i++) { float a = i * 1.7f + .4f; k.Lathe(new[] { P(.032f - i * .004f, .001f), P(.022f, .007f), P(0, .008f) }.Shift(Cos(a) * .38f, 0, Sin(a) * .36f, k), 12, Pal.Orange); EndShift(k); }
                Lying(.1f, -.03f, 28, Pal.GreenDark); k.Push(V(-.12f, .038f, .08f), Quaternion.Euler(0, 130, 86)); Glass(k, 0, 0, 0, Pal.LightGray); k.Pop(); Ball(-.28f, -.2f, .055f, Pal.White, 3); for (int i = 0; i < 4; i++) { float a = i * 2.1f; k.Push(V(-.02f + Cos(a) * .13f, .014f, -.15f + Sin(a) * .07f), Quaternion.Euler(i * 40, i * 70, 12)); k.Box(Vector3.zero, V(.04f, .012f, .03f), Pal.MirrorBlue, .003f); k.Pop(); }
                Butt(.3f, .18f, 60); Butt(-.2f, .28f, 15);
            }
            else
            {
                Lying(-.12f, .14f, -18, Pal.GreenDark); Lying(.24f, .02f, 74, Pal.Leather); Can(-.24f, -.12f, 40, Pal.Red); Can(.02f, -.24f, -62, Pal.Blue); k.Cylinder(V(.05f, 0, .02f), .042f, .13f, Pal.Yellow, 14, .012f); Cup(.18f, .26f, 200, Pal.Teal); Ball(-.03f, -.06f, .07f, Pal.Cream, 2); Ball(.3f, -.2f, .058f, Pal.White, 5);
                Paper(-.3f, 0, .06f, .15f, .2f, -30, Pal.White); Butt(-.08f, -.32f, 25); Butt(.16f, -.12f, -50); Butt(-.36f, .24f, 70);
            }
        }
    }
}
