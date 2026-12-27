using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Gece kulübünün kendi eşyaları (#555): ışıklı dans pisti, DJ kabini ve loca. 2. mekândan başlayarak satılır.
    public static partial class Shapes
    {
        /// Pistin üstünün yerden yüksekliği: dansçının ayağı buraya basar (#767).
        public const float DancePadTop = .039f;

        /// Siyah çerçevede ışıklı kareler, köşelerde küçük spotlar, üstünde aynalı top. Düz eşyadır: üstünde yürünür.
        public static void DancePad(Shape s)
        {
            var k = s.k; float L = s.L, W = s.W; const float tile = .6f, h = .03f;
            k.Box(V(0, h / 2, 0), V(L, h, W), Pal.Black, .012f);
            foreach (int e in new[] { -1, 1 }) { k.Rod(V(-L / 2 + .02f, h, e * (W / 2 - .02f)), V(L / 2 - .02f, h, e * (W / 2 - .02f)), .012f, Pal.Steel, 6); k.Rod(V(e * (L / 2 - .02f), h, -W / 2 + .02f), V(e * (L / 2 - .02f), h, W / 2 - .02f), .012f, Pal.Steel, 6); }
            int nx = Max(1, FloorToInt((L - .08f) / tile)), nz = Max(1, FloorToInt((W - .08f) / tile)); float w = (L - .08f) / nx, d = (W - .08f) / nz;
            Pal[] lit = { s.A, Pal.GlowPurple, Pal.GlowBlue };
            for (int x = 0; x < nx; x++) for (int z = 0; z < nz; z++)
            {
                int n = (x * 2 + z * 3) % 5; var c = V(-L / 2 + .04f + (x + .5f) * w, h + .003f, -W / 2 + .04f + (z + .5f) * d);
                if (n < 3) k.S = Sub.Glow;
                k.Box(c, V(w - .045f, .012f, d - .045f), n < 3 ? lit[n] : Pal.Charcoal, .005f); k.S = Sub.Palette;
            }
            // aynalı top: tavandan iner, baş hizasının çok üstünde
            const float y = 2.55f, r = .23f; k.Lathe(new[] { P(0, 2.98f), P(.1f, 2.98f), P(.11f, 3.02f), P(0, 3.04f) }, 16, Pal.SteelDark); k.Rod(V(0, y + r, 0), V(0, 3f, 0), .012f, Pal.Steel, 6);
            k.Cylinder(V(0, y + r - .02f, 0), .05f, .05f, Pal.Steel, 10);
            k.Ellipsoid(V(0, y, 0), Vector3.one * r, (yaw, pitch) => (((int)((yaw + 180) / 20) * 7 + (int)((pitch + 90) / 15) * 5) % 4) switch { 0 => Pal.White, 1 => Pal.MirrorBlue, 2 => Pal.LightGray, _ => Pal.Steel }, null, 18, 12, 1);
            s.Light(V(-L / 4, 1.7f, 0), s.A, 4.2f, 2.6f); s.Light(V(L / 4, 1.7f, 0), Pal.GlowPurple, 4.2f, 2.6f);
            s.Foot(L, W); s.o.nav = new List<Rect>(); s.o.height = h; // halı gibi: üstünde yürünür
        }

        /// DJ'in durduğu basamağın üstü, eşyanın ölçüsünde. Masayla pano arasındadır (#606).
        public static readonly Vector3 DJSpot = new(0, .44f, .07f);
        /// Sağdaki plağın üstünün ortası (soldaki -x'te) ve mikserin DJ'e yakın düğmesi, eşyanın ölçüsünde: DJ'in elleri buralara gider (#767).
        public static readonly Vector3 Platter = new(.42f, 1.072f, -.4f), MixerKnob = new(.08f, 1.095f, -.35f);

        /// Kulaklık: başın iki yanında yastıklar, tepeden geçen bant. Ölçüsü PersonMesh.Head'e göre, başın çocuğu olarak konur.
        public static void Headphones(MeshKit k)
        {
            var band = new List<Vector3>(); for (int i = 0; i <= 12; i++) { float a = (-90 + i * 15) * Deg2Rad; band.Add(V(Sin(a) * .222f, .2f + Cos(a) * .222f, 0)); }
            k.Tube(band.ToArray(), .017f, Pal.Black, 6);
            for (int e = -1; e <= 1; e += 2) { k.Ellipsoid(V(e * .215f, .185f, 0), V(.034f, .066f, .06f), Pal.Black, 12, 8); k.S = Sub.Glow; k.Ellipsoid(V(e * .242f, .185f, 0), V(.012f, .036f, .034f), Pal.GlowPink, 10, 6); k.S = Sub.Palette; }
        }

        /// Neonlu masa, iki pikap ve mikser; arkasında DJ'in basamağı ve ışıklı seviye panosu, iki yanda hoparlör kulesi. Arka kenarı duvara yaslanır.
        public static void DJ(Shape s)
        {
            var k = s.k; const float w = 1.76f, h = .98f;
            // DJ masanın arkasında, basamağın üstünde durur
            k.Box(V(0, DJSpot.y / 2, .1f), V(w - .16f, DJSpot.y, .4f), Pal.Black, .012f);
            k.Push(V(0, 0, -.45f));
            // masa
            k.Box(V(0, .04f, 0), V(w - .1f, .08f, .56f), Pal.Black, .012f); k.Box(V(0, h / 2 + .03f, 0), V(w, h - .06f, .62f), Pal.Charcoal, .03f); k.Box(V(0, h, 0), V(w + .08f, .05f, .7f), Pal.Black, .016f);
            k.Box(V(0, h / 2, -.315f), V(w - .16f, h - .24f, .02f), Pal.Black, .006f);
            k.S = Sub.Glow;
            k.Tube(new[] { V(-w / 2 + .14f, .22f, -.335f), V(-w / 4, h - .22f, -.335f), V(0, .22f, -.335f), V(w / 4, h - .22f, -.335f), V(w / 2 - .14f, .22f, -.335f) }, .016f, s.A, 6);
            k.Rod(V(-w / 2 - .02f, h - .04f, -.35f), V(w / 2 + .02f, h - .04f, -.35f), .013f, Pal.GlowPurple, 6); k.Rod(V(-w / 2 + .05f, .085f, -.32f), V(w / 2 - .05f, .085f, -.32f), .013f, Pal.GlowPurple, 6);
            k.S = Sub.Palette;
            // pikaplar
            for (int e = -1; e <= 1; e += 2)
            {
                k.Push(V(e * Platter.x, h + .025f, Platter.z + .45f)); k.Box(V(0, .025f, 0), V(.46f, .05f, .42f), Pal.SteelDark, .012f);
                k.Lathe(new[] { P(.165f, .05f), P(.17f, .064f), P(.06f, .067f), P(.055f, .069f), P(.008f, .07f), P(.008f, .085f), P(0, .085f) }, 24, (i, _) => i < 2 ? Pal.Black : i < 4 ? e < 0 ? Pal.Pink : Pal.Blue : Pal.Steel);
                k.Rod(V(.19f, .06f, .15f), V(.19f, .1f, .15f), .014f, Pal.Steel, 6); k.Tube(new[] { V(.19f, .098f, .15f), V(.17f, .096f, .02f), V(.1f, .085f, -.07f) }, .008f, Pal.Steel, 5); k.Pop();
            }
            // mikser ve dizüstü
            k.Push(V(0, h + .025f, -.06f)); k.Box(V(0, .035f, 0), V(.34f, .07f, .4f), Pal.Black, .012f);
            for (int x = 0; x < 3; x++) for (int z = 0; z < 2; z++) k.Cylinder(V(-.1f + x * .1f, .07f, .04f + z * .08f), .018f, .02f, Pal.LightGray, 8, .004f);
            for (int x = 0; x < 3; x++) { k.Box(V(-.1f + x * .1f, .072f, -.09f), V(.012f, .006f, .12f), Pal.DarkGray, .002f); k.Box(V(-.1f + x * .1f, .082f, -.12f + x * .03f), V(.034f, .02f, .02f), Pal.White, .004f); } k.Pop();
            k.Pop();
            // seviye panosu: DJ'in arkasında yerden yükselir, ışığı başının üstünde ve iki yanında görünür
            k.Box(V(0, (h + 1.12f) / 2, .355f), V(w - .1f, h + 1.12f, .05f), Pal.Black, .014f); k.S = Sub.Glow; const int bars = 13;
            for (int i = 0; i < bars; i++)
            {
                int tall = 2 + (i * 7 + i * i) % 6; float x = (i - (bars - 1) / 2f) * (w - .3f) / (bars - 1);
                for (int q = 0; q < tall; q++) k.Box(V(x, h + .3f + q * .105f, .327f), V(.082f, .075f, .012f), q > 5 ? Pal.GlowRed : q > 3 ? s.A : q > 1 ? Pal.GlowPurple : Pal.GlowBlue, .004f);
            }
            k.S = Sub.Palette;
            for (int e = -1; e <= 1; e += 2) SpeakerTower(k, V(e * 1.24f, 0, .02f), s.A);
            s.Light(V(0, 1.7f, -1f), s.A, 3.6f, 2.4f); s.Foot(3.04f, 1.22f, 0, -.21f); s.o.height = 2.1f; // arka kenar eskisiyle aynı: kayıtlı kabin duvara girmez
        }

        /// Üst üste iki kabin: altta büyük bas, üstte orta ve tiz. Ön -z.
        static void SpeakerTower(MeshKit k, Vector3 at, Pal ring)
        {
            k.Push(at); k.Box(V(0, .03f, 0), V(.44f, .06f, .4f), Pal.Black, .01f);
            foreach (var (y, tall) in new[] { (.43f, .74f), (1.12f, .6f) }) { k.Box(V(0, y, 0), V(.52f, tall, .5f), Pal.Charcoal, .022f); k.Box(V(0, y, -.246f), V(.46f, tall - .07f, .014f), Pal.Black, .006f); }
            foreach (var (y, r) in new[] { (.43f, .18f), (1.04f, .13f), (1.31f, .055f) })
            {
                k.Push(V(0, y, -.253f), Quaternion.Euler(-90, 0, 0)); k.Lathe(new[] { P(r + .02f, 0), P(r + .016f, .014f), P(r, .014f), P(r * .45f, -.01f), P(r * .38f, .008f), P(0, .016f) }, 18, (i, _) => i < 2 ? Pal.Steel : i < 3 ? Pal.DarkGray : Pal.Gray);
                if (r > .1f) { k.S = Sub.Glow; Ring(k, V(0, .014f, 0), r + .03f, r + .03f, .007f, ring, 20); k.S = Sub.Palette; } k.Pop();
            }
            k.Pop();
        }

        /// Loca: yüksek dikişli sırt, iki yanda kanat, altında ve üstünde neon. Üç kişi oturur, önüne sehpa konur. Oturan yüzü -z.
        public static void Loca(Shape s)
        {
            var k = s.k; const float L = 2.4f, back = .36f; const int cushions = 3; float inner = L - .34f;
            k.Box(V(0, .07f, .03f), V(L - .06f, .14f, .82f), Pal.Black, .02f); k.S = Sub.Glow; k.Rod(V(-L / 2 + .1f, .04f, -.4f), V(L / 2 - .1f, .04f, -.4f), .014f, Pal.GlowPink, 6); k.S = Sub.Palette;
            // sırt: dikey yastıklar, düğmeler
            k.Box(V(0, .58f, back + .06f), V(L, .96f, .12f), s.B, .03f); int pads = 8;
            for (int i = 0; i < pads; i++) { float x = (i - (pads - 1) / 2f) * inner / pads; k.Box(V(x, .72f, back - .03f), V(inner / pads - .012f, .62f, .12f), s.A, .045f); foreach (float y in new[] { .62f, .84f }) if (i < pads - 1) k.Ellipsoid(V(x + inner / pads / 2, y, back - .085f), Vector3.one * .014f, Pal.Steel, 6, 4); }
            // yan kanatlar ve kolçaklar
            for (int e = -1; e <= 1; e += 2)
            {
                k.Box(V(e * (L / 2 - .06f), .46f, .02f), V(.12f, .72f, .84f), s.B, .03f); k.Box(V(e * (L / 2 - .13f), .46f, .0f), V(.08f, .56f, .74f), s.A, .035f); k.Box(V(e * (L / 2 - .08f), .83f, .02f), V(.17f, .05f, .84f), Pal.Black, .016f);
            }
            for (int i = 0; i < cushions; i++) { float x = (i - (cushions - 1) / 2f) * inner / cushions; k.Box(V(x, .28f, -.06f), V(inner / cushions - .014f, .2f, .68f), s.A, .055f); s.Seat(V(x, 0, -.08f), 180, .38f, SeatKind.Lounge); }
            // kırlentler: rengi ve dizilişi kumaşın renginden gelir, iki renk loca birbirinin kopyası olmaz (#606)
            var (one, two) = (s.d.colA % 3) switch { 0 => (Pal.Pink, Pal.Cream), 1 => (Pal.Gold, Pal.Teal), _ => (Pal.Orange, Pal.White) };
            float[] spots = (s.d.colA % 3) switch { 0 => new[] { -.86f, -.6f, .84f }, 1 => new[] { -.84f, .58f, .85f }, _ => new[] { -.3f, .3f } };
            for (int i = 0; i < spots.Length; i++) { k.Push(V(spots[i], .52f, .2f), Quaternion.Euler(-16, 0, i % 2 == 0 ? 12 : -9)); k.Box(Vector3.zero, V(.27f, .27f, .1f), i % 2 == 0 ? one : two, .045f); k.Pop(); }
            k.S = Sub.Glow; k.Tube(new[] { V(-L / 2 + .06f, 1.075f, back + .05f), V(L / 2 - .06f, 1.075f, back + .05f) }, .018f, Pal.GlowPurple, 6); k.S = Sub.Palette;
            s.Foot(L, .92f, 0, .02f); s.o.height = 1.1f;
        }

        /// Üçlü pirinç bira musluk kulesi ve damlalık ölçüleri (#825). Musluklar barmene (+z) bakar.
        public const int BeerTapCount = 3;
        public const float BeerTapZ = .23f, BeerTapSpoutZ = .32f, BeerTapSpacing = .095f;
        public const float BeerTapBarY = .20f, BeerTapSpoutY = .15f, BeerTapHandleGripY = .20f, BeerTapHandleTopY = .34f;
        public const float BeerTapTrayZ = .31f, BeerTapTrayW = .36f, BeerTapTrayD = .13f, BeerTapTrayTop = .018f;

        /// Bar tezgâhında üçlü pirinç bira musluğu var mı (kulüp ve kumarhane)?
        public static bool HasBeerTaps => GameMode.HouseEdge && Tycoon.Game.I?.Venue is { } v && v.hall.room.look is Tycoon.ClubVenue.Look or Tycoon.CasinoVenue.Look;
        public static float BeerTapCenterX(float L) => .22f;
        public static float BeerTapX(float L, int index) => BeerTapCenterX(L) + (Clamp(index, 0, BeerTapCount - 1) - 1) * BeerTapSpacing;
        public static Vector3 BeerTapSpout(float L, float h, int index) => V(BeerTapX(L, index), h + BeerTapSpoutY, BeerTapSpoutZ);
        public static Vector3 BeerTapHandle(float L, float h, int index) => V(BeerTapX(L, index), h + BeerTapHandleGripY, BeerTapSpoutZ - .025f);

        /// Üçlü pirinç bira musluk kulesi, damlalık ve bardak. Taban h yüksekliğine oturur; musluklar barmene (+z) bakar.
        public static void BeerTaps(MeshKit k, float L, float h)
        {
            float tx = BeerTapCenterX(L), barY = h + BeerTapBarY;
            // taban flanşı: geniş koyu dış bilezik, pirinç üst yüz
            k.Push(V(tx, 0, BeerTapZ));
            k.Lathe(new[] { P(0, h), P(.056f, h), P(.054f, h + .014f), P(0, h + .018f) }, 10, (i, _) => i == 1 ? Pal.GoldDark : Pal.Gold);
            // flanştaki dört pirinç cıvata
            for (int i = 0; i < 4; i++)
            {
                float a = (45 + i * 90) * Deg2Rad;
                k.Cylinder(V(Cos(a) * .041f, h + .010f, Sin(a) * .041f), .006f, .008f, Pal.Gold, 6, .0015f);
            }
            // dikey pirinç gövde ve iki süs bileziği
            k.Cylinder(V(0, h, 0), .03f, BeerTapBarY, Pal.Gold, 14, .004f);
            k.Lathe(new[] { P(.029f, h + .085f), P(.039f, h + .093f), P(.029f, h + .101f) }, 8, Pal.GoldDark);
            k.Lathe(new[] { P(.029f, h + .15f), P(.037f, h + .157f), P(.029f, h + .164f) }, 8, Pal.GoldDark);
            k.Pop();
            // yatay T-köprü ve iki ucunda kubbeli kapaklar
            float x0 = tx - BeerTapSpacing - .042f, x1 = tx + BeerTapSpacing + .042f;
            k.Tube(new[] { V(x0, barY, BeerTapZ), V(x1, barY, BeerTapZ) }, .028f, Pal.Gold, 10, false);
            k.Ellipsoid(V(x0, barY, BeerTapZ), Vector3.one * .032f, Pal.GoldDark, 6, 3);
            k.Ellipsoid(V(x1, barY, BeerTapZ), Vector3.one * .032f, Pal.GoldDark, 6, 3);
            // üç musluk: bilezik, gövde, kıvrık ağız, çekme kolu ve madalyon
            for (int i = 0; i < BeerTapCount; i++)
            {
                float x = BeerTapX(L, i); var spout = BeerTapSpout(L, h, i); var grip = BeerTapHandle(L, h, i);
                // T-köprüden +z'ye uzanan koyu bilezik ve pirinç gövde
                k.Tube(new[] { V(x, barY, BeerTapZ + .008f), V(x, barY, BeerTapZ + .046f) }, .036f, Pal.GoldDark, 8, false);
                k.Tube(new[] { V(x, barY, BeerTapZ + .04f), V(x, barY, BeerTapSpoutZ - .012f) }, .024f, Pal.Gold, 8);
                // aşağı kıvrılan musluk ağzı ve ucundaki koyu halka
                k.Tube(new[] { V(x, barY, BeerTapSpoutZ - .016f), V(x, barY - .015f, BeerTapSpoutZ + .008f), V(spout.x, spout.y + .002f, spout.z) }, .014f, Pal.Gold, 6, false);
                k.Push(spout); k.Lathe(new[] { P(.013f, -.016f), P(.021f, -.008f), P(.013f, 0) }, 6, Pal.GoldDark); k.Pop();
                // yukarı ve +z'ye hafif eğik çekme kolu: somun, ahşap sap, madalyon, topuz
                k.Push(V(grip.x, grip.y + .008f, grip.z));
                k.Lathe(new[] { P(0, 0), P(.021f, 0), P(.02f, .018f), P(0, .03f) }, 6, Pal.GoldDark);
                k.Pop();
                var top = V(x, h + BeerTapHandleTopY - .018f, BeerTapSpoutZ + .014f);
                k.Tube(new[] { V(x, grip.y + .022f, grip.z + .002f), top }, .012f, i == 0 ? Pal.WoodBlack : i == 1 ? Pal.RedDark : Pal.WoodMid, 6, false);
                k.Ellipsoid(V(x, h + .296f, .311f), V(.019f, .019f, .008f), i == 0 ? Pal.Yellow : i == 1 ? Pal.Orange : Pal.Red, 6, 3);
                k.Ellipsoid(V(x, h + BeerTapHandleTopY - .016f, top.z + .001f), Vector3.one * .016f, Pal.Gold, 6, 3);
            }
            // damlalık: koyu pirinç çerçeve, siyah hazne, yedi paslanmaz ızgara çubuğu
            k.Push(V(tx, 0, BeerTapTrayZ));
            float hw = BeerTapTrayW / 2, hd = BeerTapTrayD / 2;
            k.Loft(
                new[] { new Vector2(-hw, -hd), new Vector2(hw, -hd), new Vector2(hw, hd), new Vector2(-hw, hd) },
                new[] { P(0, h), P(0, h + BeerTapTrayTop), P(-.012f, h + BeerTapTrayTop), P(-.012f, h + .01f) },
                _ => Pal.GoldDark, false, false);
            k.Box(V(0, h + .005f, 0), V(BeerTapTrayW - .024f, .01f, BeerTapTrayD - .024f), Pal.Black, .002f);
            for (int i = 0; i < 7; i++)
            {
                float z = (i - 3) * .015f;
                k.Tube(new[] { V(-hw + .008f, h + BeerTapTrayTop - .004f, z), V(hw - .008f, h + BeerTapTrayTop - .004f, z) }, .004f, Pal.Steel, 6, false);
            }
            k.Pop();
            // geniş tezgâhta damlalığın sağında sarı bira bardağı
            if (L >= 1.8f) Glass(k, tx + .23f, h, BeerTapTrayZ, Pal.Yellow);
        }
    }
}
