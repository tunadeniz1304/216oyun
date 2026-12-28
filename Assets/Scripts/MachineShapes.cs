using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Roket, mayın ve video poker makinelerinin modelleri. Ekranda ne göründüğü MachineScreen.cs içinde.
    /// Üçü de slotla aynı yere sığar: önünde bir tabure, ön yüz -z.
    public static partial class Shapes
    {
        const float MachineZ = .25f;

        // ---------- neon yazı ----------
        /// Harflerin çizgileri: her sayı çifti 0-9 arası bir nokta (x, y), boşluk çizgiyi keser.
        static readonly Dictionary<char, string> NeonLines = new()
        {
            ['R'] = "00 09 79 98 96 75 05,45 90", ['O'] = "20 02 07 29 79 97 92 70 20", ['C'] = "97 79 29 07 02 20 70 92", ['K'] = "00 09,99 04,35 90", ['E'] = "99 09 00 90,05 75", ['T'] = "09 99,59 50",
            ['M'] = "00 09 44 99 90", ['I'] = "50 59", ['N'] = "00 09 90 99", ['S'] = "98 79 29 07 25 74 92 70 20 01", ['V'] = "09 50 99", ['D'] = "00 09 69 97 92 60 00", ['P'] = "00 09 79 98 96 75 05", ['L'] = "09 00 80",
            ['G'] = "97 79 29 07 02 20 70 92 95 55", ['A'] = "00 49 90,13 73", ['7'] = "09 99 30", [' '] = "",
        };
        /// Bükülmüş cam borudan yazı. at: yazının ortası, -z yönüne bakar.
        static void NeonText(MeshKit k, string text, Vector3 at, float w, float h, Pal c, float r = .009f)
        {
            var old = k.S; k.S = Sub.Glow; float all = 0; foreach (char ch in text) all += ch == 'I' ? .55f : 1.45f; all -= .45f;
            float one = w / all, x = at.x - w / 2;
            foreach (char ch in text)
            {
                foreach (var line in NeonLines[ch].Split(','))
                {
                    if (line == "") continue;
                    var p = line.Split(' '); var pts = new Vector3[p.Length];
                    for (int i = 0; i < p.Length; i++) pts[i] = V(x + (ch == 'I' ? .05f : (p[i][0] - '0') / 9f) * one, at.y + ((p[i][1] - '0') / 9f - .5f) * h, at.z);
                    k.Tube(pts, r, c, 6);
                }
                x += (ch == 'I' ? .55f : 1.45f) * one;
            }
            k.S = old;
        }
        /// Köşeleri yuvarlak neon çerçeve.
        static void NeonRing(MeshKit k, Vector3 at, float w, float h, Pal c, float r = .007f)
        {
            var o = MeshKit.RoundRect(w, h, .04f, 3); var p = new Vector3[o.Length + 1]; for (int i = 0; i < p.Length; i++) p[i] = at + V(o[i % o.Length].x, o[i % o.Length].y, 0);
            var old = k.S; k.S = Sub.Glow; k.Tube(p, r, c, 6, false); k.S = old;
        }

        // ---------- ortak parçalar ----------
        /// Yandan görünüşü (yükseklik, derinlik) verilen levha; x yönünde kalınlaşır.
        static void SidePanel(MeshKit k, float x, float thick, Pal c, params Vector2[] outline) { k.Push(V(x, 0, 0), Quaternion.Euler(0, 0, 90)); k.Slab(outline, -thick / 2, thick / 2, c, .01f); k.Pop(); }
        static void Knob(MeshKit k, Vector3 p, float r, Pal c, bool lit = false) { k.Cylinder(p, r * 1.25f, .012f, Pal.Charcoal, 12, .003f); var old = k.S; if (lit) k.S = Sub.Glow; k.Cylinder(p + V(0, .01f, 0), r, .016f, c, 12, .005f); k.S = old; }
        /// Slottaki gibi sağda duran çekme kolu.
        static void Lever(MeshKit k, float x, float y, float z, Pal ball)
        {
            k.Push(V(x, y, z)); k.Push(Vector3.zero, Quaternion.Euler(0, 0, -90)); k.Cylinder(Vector3.zero, .05f, .03f, Pal.Gold, 12); k.Pop();
            k.Rod(V(.03f, 0, 0), V(.045f, .25f, -.07f), .013f, Pal.Steel, 6); k.Ellipsoid(V(.045f, .28f, -.078f), Vector3.one * .042f, ball, 12, 8); k.Pop();
        }
        /// Tüplü ekranın kasası ve bekleme resmi.
        static void Tube(Shape s, Pal bezel, float edge)
        {
            var f = ScreenArt.Frame(s.def.key); var k = s.k; k.Push(f.at, f.Rot);
            k.Box(V(0, 0, .05f), V(f.w + edge, f.h + edge, .1f), Pal.Black, .01f); Frame(k, f.w + edge, f.h + edge, edge / 2 + .005f, .034f, bezel); k.Pop();
            var c = new ScreenCanvas(f); ScreenArt.Draw(c, s.def.key, null, 0, ScreenLook(s.d)); c.Into(s.Part("screen", Vector3.zero));
        }
        static void MachineSeat(Shape s, Pal fabric, float height)
        {
            if (GameMode.HouseEdge && s.d.id > 0)
            {
                int st = s.d.id % 3;
                float yaw = (st - 1) * 7f;
                Pal seatCol = st == 1 ? Pal.Charcoal : st == 2 ? (fabric == Pal.Red ? Pal.Navy : Pal.Red) : fabric;
                Stool(s.k, V(0, 0, -.5f), yaw, seatCol, .44f, true, st);
            }
            else Stool(s.k, V(0, 0, -.5f), 0, fabric, .44f);
            s.Seat(V(0, 0, -.5f), 0, .45f, SeatKind.Slot);
            s.Foot(.8f, 1.36f, 0, -.06f); s.o.height = height;
        }
        /// Makinenin arka yüzündeki servis kapağı: koyu gövde, gömme çelik plaka, havalandırma lamelleri ve güç kablosu.
        static void MachineBackPanel(MeshKit k, float y0, float y1, float zBack, float w = .52f)
        {
            float h = y1 - y0, mid = (y0 + y1) / 2;
            k.Box(V(0, mid, zBack + .007f), V(w, h, .014f), Pal.Charcoal, .004f);
            float plateH = h * .38f, plateY = y0 + h * .62f;
            k.Box(V(0, plateY, zBack + .013f), V(w - .12f, plateH, .006f), Pal.SteelDark, .002f);
            float top = plateY + plateH / 2f + .05f;
            for (int i = 0; i < 3; i++)
                k.Box(V(0, top + i * .046f, zBack + .017f), V(w - .2f, .014f, .006f), Pal.Black, .002f);
            float sy = y0 + .14f;
            k.Box(V(0, sy, zBack + .016f), V(.15f, .1f, .008f), Pal.Black, .003f);
            k.Box(V(0, sy + .01f, zBack + .02f), V(.08f, .05f, .003f), Pal.Steel, .001f);
            k.Tube(new[] { V(0, sy - .05f, zBack + .016f), V(0, y0 + .03f, zBack + .016f), V(.06f, y0 + .015f, zBack + .016f) }, .0045f, Pal.Steel, 6);
        }

        // ---------- roket ----------
        /// Ahşap salon oyunu kasası, tüplü ekran, neon yazı, tepesinde kalkan roket.
        public static void Rocket(Shape s)
        {
            var k = s.k; Pal wood = s.B, dark = wood is Pal.WoodDark or Pal.WoodBlack ? Pal.WoodBlack : Pal.WoodDark, glow = s.A;
            Tube(s, Pal.Charcoal, .1f); k.Push(V(0, 0, MachineZ));
            k.Box(V(0, .03f, .02f), V(.7f, .06f, .56f), Pal.Black, .01f);
            foreach (int e in new[] { -1, 1 }) SidePanel(k, e * .325f, .05f, wood, new(.05f, .3f), new(.05f, -.27f), new(.6f, -.27f), new(.69f, -.4f), new(.78f, -.41f), new(.9f, -.21f), new(1.4f, -.085f), new(1.4f, .3f));
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * .3515f, .36f, .02f), V(.005f, .5f, .46f), Palette.Grain(wood), .002f); // yan levhada açık pano
            k.Box(V(0, .36f, .02f), V(.6f, .62f, .5f), dark, .01f); k.Box(V(0, .75f, .12f), V(.6f, 1.3f, .32f), dark, .01f);
            // ön kapak: jeton yuvaları ve para kapağı
            k.Box(V(0, .34f, -.238f), V(.34f, .4f, .02f), Pal.Charcoal, .01f); k.Box(V(0, .24f, -.252f), V(.22f, .14f, .012f), Pal.SteelDark, .006f); k.S = Sub.Glow; foreach (int e in new[] { -1, 1 }) k.Box(V(e * .07f, .44f, -.25f), V(.06f, .08f, .012f), Pal.GlowRed, .004f); k.S = Sub.Palette;
            foreach (int e in new[] { -1, 1 }) k.Box(V(e * .07f, .44f, -.258f), V(.01f, .045f, .008f), Pal.Black, .002f);
            // kumanda: kol, büyük kırmızı düğme, iki küçük düğme
            k.Push(V(0, .775f, -.27f), Quaternion.Euler(-10, 0, 0)); k.Box(V(0, 0, 0), V(.6f, .05f, .29f), Pal.Charcoal, .012f); k.Box(V(0, .026f, -.143f), V(.6f, .012f, .012f), Pal.Gold, .004f);
            k.Rod(V(-.17f, .02f, 0), V(-.17f, .11f, .01f), .011f, Pal.Steel, 8); k.Ellipsoid(V(-.17f, .125f, .012f), Vector3.one * .032f, Pal.Yellow, 12, 8); Knob(k, V(.06f, .024f, 0), .045f, Pal.Red); Knob(k, V(.17f, .024f, -.04f), .022f, Pal.Yellow); Knob(k, V(.17f, .024f, .045f), .022f, Pal.Blue); k.Pop();
            Lever(k, .35f, .86f, -.02f, Pal.Red);
            // yanlarda iki renkli şerit
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) { k.Push(V(e * .351f, .8f - i * .1f, .02f + i * .02f), Quaternion.Euler(-48, 0, 0)); k.Box(Vector3.zero, V(.006f, .055f, .62f - i * .1f), i == 0 ? Pal.Orange : Pal.Yellow, .002f); k.Pop(); }
            // tabela
            k.Box(V(0, 1.53f, .1f), V(.74f, .3f, .36f), wood, .025f); k.Box(V(0, 1.53f, -.083f), V(.67f, .235f, .02f), Pal.Black, .012f); NeonText(k, "ROCKET", V(0, 1.53f, -.105f), .52f, .125f, glow, .0105f); NeonRing(k, V(0, 1.53f, -.1f), .625f, .195f, glow == Pal.GlowBlue ? Pal.GlowPink : Pal.GlowBlue);
            // tepedeki roket
            k.Rod(V(0, 1.66f, .1f), V(-.03f, 1.8f, .1f), .02f, Pal.Gold, 8);
            k.Push(V(-.075f, 1.79f, .1f), Quaternion.Euler(0, 0, -32));
            k.Lathe(new[] { P(0, 0), P(.05f, 0), P(.078f, .07f), P(.085f, .16f), P(.074f, .25f), P(.04f, .33f), P(0, .37f) }, 18, (i, _) => i > 3 ? Pal.Red : i == 0 ? Pal.SteelDark : Pal.White, 1, 1, 60);
            for (int i = 0; i < 3; i++) { k.Push(V(0, .06f, 0), 90 + i * 120); k.Push(V(0, -.01f, .1f), Quaternion.Euler(-24, 0, 0)); k.Box(Vector3.zero, V(.02f, .13f, .085f), Pal.Red, .008f); k.Pop(); k.Pop(); }
            k.Ellipsoid(V(0, .2f, -.076f), V(.03f, .03f, .014f), Pal.Blue, 12, 8); k.S = Sub.Glow; k.Lathe(new[] { P(0, -.13f), P(.024f, -.07f), P(.042f, -.015f), P(0, 0) }, 12, (i, _) => i == 0 ? Pal.GlowRed : Pal.GlowWarm); k.S = Sub.Palette; k.Pop();
            MachineBackPanel(k, .08f, 1.2f, .275f);
            k.Pop();
            s.Light(V(0, 1.45f, -.45f), glow, 2, 1); MachineSeat(s, Pal.Purple, 2.14f);
        }

        // ---------- mayın ----------
        /// Bodur metal konsol: büyük ekranı yatık durur, eteği tehlike şeritli, tepesinde deniz mayını.
        public static void Mines(Shape s)
        {
            var k = s.k; Pal c = s.A; Tube(s, Pal.SteelDark, .09f); k.Push(V(0, 0, MachineZ));
            k.Box(V(0, .03f, .02f), V(.72f, .06f, .56f), Pal.Black, .01f); k.Box(V(0, .4f, .06f), V(.68f, .7f, .48f), c, .03f);
            // yanlar: ekranın iki yanında yükselen saclar
            foreach (int e in new[] { -1, 1 }) SidePanel(k, e * .335f, .05f, c, new(.5f, .3f), new(.5f, -.2f), new(.69f, -.3f), new(.77f, -.29f), new(1.33f, .13f), new(1.33f, .3f));
            k.Box(V(0, .94f, .2f), V(.64f, .74f, .16f), c, .02f);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) k.Ellipsoid(V(e * .362f, new[] { .58f, .8f, 1f, 1.2f }[i], .22f), V(.008f, .016f, .016f), Pal.Steel, 8, 5);
            // tehlike şeridi
            k.Box(V(0, .2f, -.186f), V(.62f, .16f, .02f), Pal.Black, .006f);
            for (int i = 0; i < 5; i++) { k.Push(V(-.24f + i * .12f, .2f, -.197f), Quaternion.Euler(0, 0, -35)); k.Box(Vector3.zero, V(.05f, .165f, .008f), Pal.Yellow, .002f); k.Pop(); }
            foreach (int e in new[] { -1, 1 }) k.Box(V(0, .2f + e * .1f, -.19f), V(.66f, .045f, .03f), c, .008f);
            k.Box(V(0, .47f, -.186f), V(.3f, .2f, .016f), Pal.SteelDark, .008f); k.Box(V(0, .5f, -.196f), V(.14f, .02f, .008f), Pal.Black, .003f); k.Box(V(0, .43f, -.196f), V(.18f, .06f, .01f), Pal.Black, .006f);
            // kumanda rafı
            k.Push(V(0, .72f, -.262f), Quaternion.Euler(-8, 0, 0)); k.Box(Vector3.zero, V(.62f, .05f, .17f), Pal.SteelDark, .012f); foreach (var (x, p, r) in new[] { (-.2f, Pal.GlowGreen, .032f), (-.1f, Pal.GlowWarm, .024f), (-.02f, Pal.GlowWarm, .024f) }) Knob(k, V(x, .024f, 0), r, p, true);
            Knob(k, V(.17f, .024f, 0), .05f, Pal.Red); k.Pop(); Lever(k, .37f, .84f, 0, Pal.Yellow);
            // tabela ve mayın
            k.Box(V(0, 1.45f, .22f), V(.66f, .24f, .14f), c, .02f); k.Box(V(0, 1.45f, .145f), V(.59f, .175f, .02f), Pal.Black, .01f); NeonText(k, "MINES", V(0, 1.45f, .122f), .44f, .105f, Pal.GlowGreen, .0105f);
            foreach (int e in new[] { -1, 1 }) { k.Cylinder(V(e * .24f, 1.56f, .22f), .035f, .03f, Pal.Charcoal, 12); k.S = Sub.Glow; k.Lathe(new[] { P(.03f, 0), P(.03f, .035f), P(.018f, .058f), P(0, .062f) }.Shift(e * .24f, 1.585f, .22f, k), 12, Pal.GlowRed); EndShift(k); k.S = Sub.Palette; }
            k.Cylinder(V(0, 1.56f, .22f), .07f, .03f, Pal.Charcoal, 14); var m = V(0, 1.71f, .22f); k.Ellipsoid(m, Vector3.one * .12f, Pal.Iron, 20, 14); k.Lathe(new[] { P(.119f, -.012f), P(.126f, 0), P(.119f, .012f) }.Shift(m.x, m.y, m.z, k), 20, Pal.SteelDark); EndShift(k);
            foreach (var d in Spikes) { var u = d.normalized; k.Rod(m + u * .11f, m + u * .16f, .014f, Pal.Steel, 6); k.Ellipsoid(m + u * .165f, Vector3.one * .019f, Pal.Red, 8, 6); }
            MachineBackPanel(k, .08f, 1.28f, .30f);
            k.Pop();
            s.Light(V(0, 1.4f, -.35f), Pal.GlowGreen, 1.8f, .8f); MachineSeat(s, Pal.Charcoal, 1.91f);
        }
        static readonly Vector3[] Spikes = { V(0, 1, 0), V(1, .75f, 0), V(-1, .75f, 0), V(0, .75f, -1), V(0, .75f, 1), V(1, -.1f, -.8f), V(-1, -.1f, -.8f), V(1, -.1f, .8f), V(-1, -.1f, .8f) };

        // ---------- video poker ----------
        /// Cilalı dolap: üç farklı kabin silueti (0 eğik alçak, 1 klasik dev kart yelpazeli, 2 kemerli neon taçlı) (#733).
        public static void VideoPoker(Shape s)
        {
            int hand = ScreenLook(s.d); // yan yana makinelerin resimli kartları başka sıradan başlar
            int style = GameMode.HouseEdge && s.d.id > 0 ? hand % 3 : 1;
            var k = s.k; Pal c = s.A; Tube(s, style == 0 ? Pal.Steel : Pal.Gold, .07f); k.Push(V(0, 0, MachineZ));
            k.Box(V(0, .03f, .02f), V(.68f, .06f, .54f), Pal.Black, .01f); k.Box(V(0, .37f, .05f), V(.64f, .64f, .48f), c, .03f);
            // ön pano: dört kart resmi
            k.Box(V(0, .38f, -.196f), V(.52f, .4f, .02f), style == 0 ? Pal.Steel : Pal.Gold, .008f); k.Box(V(0, .38f, -.206f), V(.48f, .36f, .012f), Pal.Navy, .005f);
            for (int i = 0; i < 4; i++) BigCard(k, V(-.165f + i * .11f, .38f, -.216f - i * .002f), (1.5f - i) * 9, .125f, i + hand);
            // düğmeler: kartların altında beş tutma, sağda yeşil dağıt
            k.Push(V(0, .76f, -.24f), Quaternion.Euler(style == 0 ? -15 : -10, 0, 0)); k.Box(Vector3.zero, V(.66f, .06f, .28f), c, .02f); k.Box(V(0, .032f, 0), V(.58f, .01f, .2f), Pal.Black, .004f); k.S = Sub.Glow; for (int i = 0; i < 5; i++) k.Box(V(-.22f + i * .085f, .043f, .02f), V(.064f, .02f, .06f), Pal.GlowWarm, .006f); k.Box(V(.225f, .043f, .005f), V(.09f, .024f, .11f), Pal.GlowGreen, .008f); k.S = Sub.Palette; k.Box(V(-.05f, .04f, -.06f), V(.4f, .008f, .02f), Pal.Gold, .003f);
            if (style == 0) k.Box(V(0, .034f, -.135f), V(.64f, .036f, .048f), Pal.LeatherDark, .016f); // eğik kabinde bilek yastığı
            k.Pop();
            float topH;
            if (style == 0)
            {
                // eğik alçak salon kabini (slant-top): üstte kompakt kavisli siperlik, kol yok
                foreach (int e in new[] { -1, 1 }) SidePanel(k, e * .32f, .045f, c, new(.7f, .28f), new(.7f, -.15f), new(.86f, -.2f), new(1.32f, -.03f), new(1.36f, .1f), new(1.36f, .28f));
                k.Box(V(0, 1.02f, .14f), V(.6f, .62f, .26f), c, .02f);
                k.Push(V(0, 1.43f, .11f), Quaternion.Euler(14, 0, 0));
                k.Box(Vector3.zero, V(.68f, .19f, .24f), Pal.Charcoal, .025f);
                k.Box(V(0, 0, -.122f), V(.62f, .145f, .016f), Pal.Steel, .008f);
                k.Box(V(0, 0, -.13f), V(.58f, .115f, .012f), Pal.Navy, .005f);
                NeonText(k, "VIDEO", V(0, .028f, -.145f), .22f, .036f, Pal.GlowBlue, .0055f);
                NeonText(k, "POKER", V(0, -.026f, -.145f), .36f, .054f, Pal.GlowWarm, .0075f);
                k.Pop();
                topH = 1.56f;
            }
            else if (style == 2)
            {
                // kemerli neon taçlı kabin: orta boy, üstte yuvarlak kemer ve iki yanda dikey ışık borusu
                foreach (int e in new[] { -1, 1 }) SidePanel(k, e * .32f, .045f, c, new(.7f, .28f), new(.7f, -.12f), new(.84f, -.18f), new(1.36f, -.05f), new(1.36f, .28f));
                k.Box(V(0, 1.02f, .13f), V(.6f, .62f, .28f), c, .02f);
                Lever(k, .345f, .86f, .02f, Pal.Gold);
                k.Box(V(0, .14f, -.21f), V(.44f, .07f, .06f), Pal.Steel, .012f); // para tepsisi
                const int seg = 10; var arch = new Vector2[seg + 3]; var rim = new Vector3[seg + 1];
                for (int i = 0; i <= seg; i++) { float a = i * PI / seg; arch[i] = new(Cos(a) * .33f, 1.38f + Sin(a) * .28f); rim[i] = V(Cos(a) * .305f, 1.38f + Sin(a) * .255f, -.055f); }
                arch[seg + 1] = new(-.33f, 1.34f); arch[seg + 2] = new(.33f, 1.34f);
                k.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); k.Slab(arch, -.05f, .25f, c, .022f); k.Pop();
                k.Box(V(0, 1.46f, -.055f), V(.54f, .17f, .018f), Pal.Gold, .008f);
                k.Box(V(0, 1.46f, -.064f), V(.5f, .135f, .014f), Pal.Navy, .006f);
                NeonText(k, "VIDEO", V(0, 1.498f, -.08f), .22f, .038f, Pal.GlowBlue, .006f);
                NeonText(k, "POKER", V(0, 1.43f, -.08f), .36f, .058f, Pal.GlowWarm, .008f);
                var was = k.S; k.S = Sub.Glow;
                k.Tube(rim, .012f, Pal.GlowWarm, 6);
                foreach (int e in new[] { -1, 1 }) k.Rod(V(e * .325f, .84f, -.13f), V(e * .325f, 1.36f, -.06f), .011f, Pal.GlowBlue, 6);
                k.S = was;
                topH = 1.74f;
            }
            else
            {
                // klasik dik kabin: tepede yelpaze gibi açılmış beş dev kart
                foreach (int e in new[] { -1, 1 }) SidePanel(k, e * .32f, .045f, c, new(.7f, .28f), new(.7f, -.12f), new(.84f, -.18f), new(1.34f, -.05f), new(1.34f, .28f));
                k.Box(V(0, 1.02f, .13f), V(.6f, .62f, .28f), c, .02f);
                Lever(k, .345f, .86f, .02f, Pal.Black);
                k.Box(V(0, 1.45f, .1f), V(.7f, .27f, .3f), c, .03f); k.Box(V(0, 1.45f, -.053f), V(.64f, .215f, .02f), Pal.Gold, .01f); k.Box(V(0, 1.45f, -.062f), V(.6f, .18f, .02f), Pal.Navy, .008f); NeonText(k, "VIDEO", V(0, 1.504f, -.082f), .26f, .046f, Pal.GlowBlue, .0065f); NeonText(k, "POKER", V(0, 1.421f, -.082f), .42f, .072f, Pal.GlowWarm, .009f);
                for (int i = 0; i < 5; i++) { float a = (2 - i) * 24; BigCard(k, V(-Sin(a * Deg2Rad) * .3f, 1.47f + Cos(a * Deg2Rad) * .3f, .1f - i * .012f), a, .2f, i + hand); }
                topH = 1.94f;
            }
            MachineBackPanel(k, .08f, 1.24f, .285f);
            k.Pop();
            s.Light(V(0, 1.45f, -.4f), Pal.GlowWarm, 1.9f, .9f); MachineSeat(s, c == Pal.RedDark ? Pal.Red : c, topH);
        }
        /// -z yönüne bakan dik kart. w: kartın eni.
        static void BigCard(MeshKit k, Vector3 at, float lean, float w, int face)
        {
            k.Push(at, Quaternion.Euler(0, 0, lean)); k.Box(Vector3.zero, V(w, w * 1.45f, .01f), Pal.White, .003f); k.Print("card" + face % 4, V(0, 0, -.0065f), V(w * .9f, 0, 0), V(0, w * 1.3f, 0), Vector3.back); k.Pop();
        }
    }
}
