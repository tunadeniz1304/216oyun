using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino.Tycoon
{
    /// Nehir gemisinin parçaları (#826): gövde, güverte, küpeşte, salonun duvarları, arka kabin, bacalar, yan çark, su.
    /// Gemi x boyunca uzanır, burnu -x'tedir. Salonun zemini ve güverte y = 0, su Waterline'dadır. Yalnız çizer, RiverBoat kurar.
    static class RiverBoatShapes
    {
        public const float Waterline = -1.05f;
        /// Gövdenin yarı eni, burnu ve kıçı.
        public const float Beam = 5.05f, Bow = -14, Stern = 13.9f;
        const float BowStart = -8.6f, SternStart = 11.5f, T = RoomView.T;
        /// Arka kabin: salonun arka duvarından başlar. Yarı eni ve sonu.
        const float CabinDeep = 3.3f, CabinEnd = 12.3f;
        /// Yan çark: ekseni, yarıçapı, eni ve ortasının gövdeden uzaklığı.
        public const float WheelX = 10.3f, WheelY = .15f, WheelR = 1.7f, WheelWide = 1.1f, WheelZ = Beam + .78f;
        const float MastX = -12.4f, MastH = 4.7f;
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        // ---------- gövde ----------
        /// Gövdenin x'teki yarı eni; geminin dışında 0.
        public static float Half(float x)
        {
            if (x <= Bow || x >= Stern) return 0;
            if (x < BowStart) { float t = (BowStart - x) / (BowStart - Bow); return Beam * Pow(1 - t * t, .9f); }
            if (x > SternStart) { float t = (x - SternStart) / (Stern - SternStart); return Beam * Sqrt(1 - t * t); }
            return Beam;
        }

        /// Burundan başlayıp gemiyi dolaşan hat (x, z).
        public static Vector2[] Outline()
        {
            var side = new List<float> { };
            for (int i = 1; i <= 12; i++) side.Add(Lerp(Bow, BowStart, i / 12f));
            for (int i = 1; i <= 16; i++) side.Add(Lerp(BowStart, SternStart, i / 16f));
            for (int i = 1; i < 10; i++) side.Add(SternStart + Sin(i / 10f * PI / 2) * (Stern - SternStart));
            var l = new List<Vector2> { new(Bow, 0) };
            foreach (float x in side) l.Add(new Vector2(x, Half(x)));
            l.Add(new Vector2(Stern, 0));
            for (int i = side.Count - 1; i >= 0; i--) l.Add(new Vector2(side[i], -Half(side[i])));
            return l.ToArray();
        }

        public static void Hull(MeshKit k)
        {
            var line = Outline();
            var rows = new (float off, float y, Pal colour)[]
            {
                (-1.3f, -1.75f, Pal.RedDark), (-.42f, -1.3f, Pal.RedDark), (-.24f, -.88f, Pal.Charcoal), (-.1f, -.42f, Pal.Gold), (-.08f, -.36f, Pal.WoodWhite),
                (0, -.04f, Pal.WoodRed), (.05f, -.02f, Pal.WoodRed), (.05f, .05f, Pal.WoodRed), (-.1f, .05f, Pal.WoodRed), (-.1f, -.03f, Pal.WoodLight),
            };
            k.Loft(line, System.Array.ConvertAll(rows, r => new Vector2(r.off, r.y)), i => rows[i].colour, true);

            // güvertenin tahta araları
            for (float z = -Beam + .35f; z < Beam - .2f; z += .34f)
            {
                float a = Bow, b = Stern;
                while (Half(a) - .16f < Abs(z)) a += .05f;
                while (Half(b) - .16f < Abs(z)) b -= .05f;
                k.Box(V((a + b) / 2, -.028f, z), V(b - a, .008f, .018f), Pal.GrainMid, 0);
            }

            // lombozlar: gövdenin iki yanında, suyun üstünde, ışıklı
            foreach (int e in new[] { -1, 1 })
                for (float x = -8; x < WheelX - 2.2f; x += 1.6f) Porthole(k, V(x, -.62f, e * (Beam - .15f)), e > 0 ? 180 : 0, .15f, Pal.GlowWarm);

            // baş güverte: halat babaları, sarılı halat, çan
            foreach (int e in new[] { -1, 1 }) { k.Cylinder(V(-11.4f, -.03f, e * 1.75f), .1f, .34f, Pal.Iron, 10); k.Ellipsoid(V(-11.4f, .34f, e * 1.75f), V(.15f, .08f, .15f), Pal.Iron, 10, 6); }
            for (int r = 0; r < 3; r++) Ring(k, V(-10.3f, .02f + r * .07f, 2.2f), .34f - r * .03f, .045f, Pal.Beige, Vector3.right, Vector3.forward);
            k.Rod(V(-9.4f, -.03f, -2.5f), V(-9.4f, 1.05f, -2.5f), .03f, Pal.Gold);
            k.Push(V(-9.4f, 1, -2.5f)); k.Lathe(new[] { new Vector2(0, 0), new(.15f, 0), new(.13f, .05f), new(.09f, .15f), new(0, .2f) }, 14, Pal.Gold); k.Pop();
        }

        /// yaw 0: camı -z'ye bakar.
        static void Porthole(MeshKit k, Vector3 at, float yaw, float r, Pal pane)
        {
            k.Push(at, Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(-90, 0, 0));
            k.Lathe(new[] { new Vector2(r * .8f, -.04f), new(r * 1.25f, -.04f), new(r * 1.25f, .02f), new(r * 1.05f, .045f), new(r * .8f, .02f) }, 16, Pal.Gold);
            var was = k.S; k.S = Sub.Glow; k.Cylinder(V(0, -.04f, 0), r * .9f, .05f, pane, 16, .001f); k.S = was;
            k.Pop();
        }

        /// a ve b düzleminde halka.
        static void Ring(MeshKit k, Vector3 at, float r, float thick, Pal p, Vector3 a, Vector3 b, int seg = 20)
        {
            var pts = new Vector3[seg + 1];
            for (int i = 0; i <= seg; i++) { float t = i * 2 * PI / seg; pts[i] = at + (a * Cos(t) + b * Sin(t)) * r; }
            k.Tube(pts, thick, p, 6, false);
        }

        // ---------- küpeşte ve ışıklar ----------
        /// Güvertenin kenarını dolaşan küpeşte; direklerinin tepesinde birer ampul. Çarkların durduğu yer boştur.
        public static void Rail(MeshKit k, bool landing = false)
        {
            var at = RailPosts();
            for (int i = 0; i < at.Count; i++)
            {
                var a = at[i]; var b = at[(i + 1) % at.Count];
                if (landing && a.y > 0 && Abs(a.x) < .85f) continue;
                if (!AtWheel(a)) { k.Rod(V(a.x, -.03f, a.y), V(a.x, .92f, a.y), .026f, Pal.White, 6); Bulb(k, V(a.x, .985f, a.y), .055f); }
                if (AtWheel(a) || AtWheel(b) || landing && b.y > 0 && Abs(b.x) < .85f) continue;
                foreach (float y in new[] { .25f, .55f, .88f }) k.Rod(V(a.x, y, a.y), V(b.x, y, b.y), y > .8f ? .032f : .014f, y > .8f ? Pal.WoodRed : Pal.White, 6);
            }
            // cankurtaran simitleri: iki küpeşte direğinin arasında, demirlere bağlı
            foreach (int e in new[] { -1, 1 })
                foreach (float x in new[] { -6.1f, 1.2f })
                {
                    var c = V(x, .56f, e * (Beam - .1f));
                    Buoy(k, c);
                }
        }

        static void Buoy(MeshKit k, Vector3 c)
        {
            for (int q = 0; q < 8; q++)
            {
                var arc = new Vector3[5];
                for (int i = 0; i < 5; i++) { float t = (q + i / 4f) * PI / 4; arc[i] = c + V(Cos(t), Sin(t), 0) * .27f; }
                k.Tube(arc, .065f, q % 2 == 0 ? Pal.White : Pal.Red, 8);
            }
        }

        internal static void PhotoCamera(MeshKit k)
        {
            k.Box(Vector3.zero, V(.19f, .12f, .08f), Pal.Charcoal, .014f);
            k.Box(V(0, .05f, 0), V(.19f, .025f, .08f), Pal.White, .006f);
            k.Rod(V(0, 0, .03f), V(0, 0, .105f), .05f, Pal.Black, 10);
            k.Rod(V(0, 0, .105f), V(0, 0, .11f), .036f, Pal.MirrorBlue, 10);
        }

        internal static void Case(MeshKit k, Pal color)
        {
            k.Box(V(0, .15f, 0), V(.48f, .3f, .2f), color, .035f);
            foreach (int e in new[] { -1, 1 })
            {
                k.Box(V(e * .15f, .15f, 0), V(.036f, .312f, .21f), Pal.Beige, .006f);
                k.Box(V(e * .07f, .32f, 0), V(.018f, .06f, .02f), Pal.Gold, 0);
            }
            k.Box(V(0, .35f, 0), V(.16f, .025f, .025f), Pal.WoodDark, 0);
        }

        internal static void Luggage(MeshKit k)
        {
            for (int i = 0; i < 4; i++)
            {
                k.Push(V(5.6f + i * .56f, 0, 3.18f), i * 11 - 20);
                Case(k, i % 2 == 0 ? Pal.WoodRed : Pal.Navy);
                k.Pop();
            }
            k.Push(V(6.3f, 0, 2.72f), 12);
            Case(k, Pal.Teal);
            k.Pop();
            Buoy(k, V(6.4f, .48f, 3.69f));
        }
        static bool AtWheel(Vector2 p) => Abs(p.x - WheelX) < WheelR + .35f;

        /// Küpeşte direklerinin yeri (x, z), hat boyunca yaklaşık bir metrede bir.
        public static List<Vector2> RailPosts()
        {
            var line = Outline(); var l = new List<Vector2>();
            float whole = 0; for (int i = 0; i < line.Length; i++) whole += (line[(i + 1) % line.Length] - line[i]).magnitude;
            int n = RoundToInt(whole / 1.02f); float step = whole / n, next = 0, gone = 0;
            for (int i = 0; i < line.Length; i++)
            {
                Vector2 a = line[i], b = line[(i + 1) % line.Length]; float len = (b - a).magnitude;
                while (next < gone + len - .001f && l.Count < n)
                {
                    var p = Vector2.Lerp(a, b, (next - gone) / len);
                    p.y *= 1 - .16f / Beam; p.x = Clamp(p.x, Bow + .3f, Stern - .16f);
                    l.Add(p); next += step;
                }
                gone += len;
            }
            return l;
        }

        static void Bulb(MeshKit k, Vector3 at, float r) { var was = k.S; k.S = Sub.Glow; k.Ellipsoid(at, V(r, r, r), Pal.GlowWarm, 8, 6); k.S = was; }

        /// Baş direk ve oradan bacalara uzanan iki ip ışık.
        public static void Lights(MeshKit k)
        {
            k.Rod(V(MastX, -.03f, 0), V(MastX, MastH, 0), .055f, Pal.WoodRed, 10); k.Ellipsoid(V(MastX, MastH + .05f, 0), Vector3.one * .1f, Pal.Gold, 10, 8);
            foreach (int e in new[] { -1, 1 })
            {
                Vector3 a = V(MastX, MastH - .1f, 0), b = V(FunnelX, 5.1f, e * FunnelZ); const int n = 36; var rope = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) { float t = i / (float)n; rope[i] = Vector3.Lerp(a, b, t) + Vector3.down * (4 * t * (1 - t) * .75f); }
                k.Tube(rope, .012f, Pal.Charcoal, 5);
                for (int i = 2; i < n - 1; i += 2) { k.Rod(rope[i], rope[i] + Vector3.down * .07f, .014f, Pal.Charcoal, 5); Bulb(k, rope[i] + Vector3.down * .12f, .065f); }
            }
        }

        // ---------- salon ----------
        /// Salonun bir duvarı (World.WallFrame sırası). Kameraya yakın olan alçak çizilir.
        public static void Wall(MeshKit k, int wall, float e, bool hi)
        {
            const Pal paint = Pal.WallIvory, wood = Pal.WoodRed; float g = World.DoorWidth / 2;
            if (wall == World.DoorWall)
            {
                RoomView.Run(k, -e, -g, hi, paint, wood, true, false); RoomView.Run(k, g, e, hi, paint, wood, false, true);
                if (hi) RoomView.Lintel(k, paint, g * 2);
            }
            else RoomView.Run(k, -e, e, hi, paint, wood, true, true);
            // dış yüz: beyaz boya, altın çizgi
            foreach (var (a, b) in wall == World.DoorWall ? new[] { (-e - T, -g - .1f), (g + .1f, e + T) } : new[] { (-e - T, e + T) })
            {
                k.Box(V((a + b) / 2, (hi ? World.WallH : RoomView.LowH) / 2, T), V(b - a, (hi ? World.WallH : RoomView.LowH) - .02f, .02f), Pal.WoodWhite, .004f);
                if (!hi) k.Box(V((a + b) / 2, RoomView.LowH + .012f, T / 2), V(b - a, .03f, T + .05f), Pal.Gold, .01f);
            }
            if (!hi || wall == World.DoorWall) return;
            int n = Max(1, RoundToInt(e * 2 / 1.9f));
            for (int i = 0; i < n; i++) { float x = -e + (i + .5f) * e * 2 / n; Porthole(k, V(x, 2.2f, -.01f), 0, .24f, Pal.GlowBlue); Porthole(k, V(x, 1.7f, T + .01f), 180, .3f, Pal.GlowWarm); }
        }

        // ---------- arka kabin ----------
        internal const float FunnelX = 11.55f, FunnelZ = 2.25f;
        /// hi: iki katlı kabin ve kaptan köşkü. Değilse kesiği: alçak duvarın içinde kazan dairesi. x0: salonun arka duvarının dışı.
        public static void Cabin(MeshKit k, float x0, bool hi)
        {
            float c = (x0 + CabinEnd) / 2, w = CabinEnd - x0;
            if (!hi)
            {
                const float low = RoomView.LowH;
                foreach (int e in new[] { -1, 1 }) k.Box(V(c, low / 2 - .015f, e * (CabinDeep - .07f)), V(w, low + .03f, .14f), Pal.WoodWhite, .01f);
                k.Box(V(CabinEnd - .07f, low / 2 - .015f, 0), V(.14f, low + .03f, CabinDeep * 2), Pal.WoodWhite, .01f);
                k.Box(V(c, -.015f, 0), V(w - .2f, .03f, CabinDeep * 2 - .2f), Pal.DarkGray, .002f);
                // kazan: iki ayağın üstünde yatar, ağzı kor
                foreach (float z in new[] { -.7f, .7f }) k.Box(V(10.1f, .16f, z), V(1, .34f, .16f), Pal.Iron, .02f);
                k.Push(V(10.1f, .82f, -1.15f), Quaternion.Euler(90, 0, 0)); k.Lathe(new[] { new Vector2(0, 0), new(.5f, 0), new(.58f, .08f), new(.58f, 2.2f), new(.5f, 2.3f), new(0, 2.3f) }, 20, Pal.SteelDark); k.Pop();
                foreach (float z in new[] { -.7f, 0, .7f }) Ring(k, V(10.1f, .82f, z), .585f, .025f, Pal.Copper, Vector3.right, Vector3.up);
                var was = k.S; k.S = Sub.Glow; k.Box(V(10.1f, .74f, -1.16f), V(.36f, .26f, .04f), Pal.GlowRed, .02f); k.S = was;
                return;
            }
            // alt kat
            k.Box(V(c, 1.44f, 0), V(w, 2.94f, CabinDeep * 2), Pal.WoodWhite, .03f);
            k.Box(V(c, .25f, 0), V(w + .04f, .5f, CabinDeep * 2 + .04f), Pal.WoodRed, .02f);
            k.Box(V(c + .1f, 2.98f, 0), V(w + .45f, .12f, CabinDeep * 2 + .6f), Pal.WoodRed, .03f);
            k.Box(V(c + .1f, 3.05f, 0), V(w + .3f, .04f, CabinDeep * 2 + .45f), Pal.Gold, .01f);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Window(k, V(x0 + .75f + i * 1.25f, 1.6f, e * CabinDeep), e > 0 ? 180 : 0, .72f, 1);
            for (int i = 0; i < 4; i++) Window(k, V(CabinEnd, 1.6f, -2.3f + i * 1.53f), 270, .8f, 1);
            // kaptan köşkü
            const float hx = 9.7f, hw = 2.2f, hd = 1.55f, y0 = 3.05f, y1 = 4.75f;
            k.Box(V(hx, (y0 + y1) / 2, 0), V(hw, y1 - y0, hd * 2), Pal.WoodWhite, .03f);
            k.Box(V(hx, y1 + .06f, 0), V(hw + .5f, .12f, hd * 2 + .5f), Pal.WoodRed, .03f);
            k.Box(V(hx, y1 + .13f, 0), V(hw + .3f, .04f, hd * 2 + .3f), Pal.Gold, .01f);
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++) Window(k, V(hx - .5f + i, 4.05f, e * hd), e > 0 ? 180 : 0, .75f, .8f);
            for (int i = 0; i < 3; i++) { Window(k, V(hx - hw / 2, 4.05f, -.98f + i * .98f), 90, .75f, .8f); Window(k, V(hx + hw / 2, 4.05f, -.98f + i * .98f), 270, .75f, .8f); }
            // üst güvertenin küpeştesi
            float ex = c + .1f + (w + .3f) / 2 - .08f, ez = CabinDeep + .15f, sx = x0 + .12f;
            var rim = new[] { V(sx, 0, -ez), V(ex, 0, -ez), V(ex, 0, ez), V(sx, 0, ez) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = rim[i], b = rim[(i + 1) % 4]; int n = RoundToInt((b - a).magnitude / .9f);
                foreach (float y in new[] { 3.4f, 3.72f }) k.Rod(a + Vector3.up * y, b + Vector3.up * y, y > 3.5f ? .026f : .014f, Pal.White, 6);
                for (int j = 0; j < n; j++) { var p = Vector3.Lerp(a, b, j / (float)n); k.Rod(p + Vector3.up * 3.05f, p + Vector3.up * 3.72f, .022f, Pal.White, 6); Bulb(k, p + Vector3.up * 3.78f, .05f); }
            }
        }

        /// Işıklı pencere, yaw 0: -z'ye bakar.
        static void Window(MeshKit k, Vector3 at, float yaw, float w, float h)
        {
            k.Push(at, yaw);
            k.Box(V(0, 0, -.005f), V(w + .14f, h + .14f, .05f), Pal.Gold, .012f);
            var was = k.S; k.S = Sub.Glow; k.Box(V(0, 0, -.025f), V(w, h, .03f), Pal.GlowWarm, .004f); k.S = was;
            k.Box(V(0, 0, -.04f), V(.04f, h, .02f), Pal.Gold, .004f); k.Box(V(0, .1f, -.04f), V(w, .04f, .02f), Pal.Gold, .004f);
            k.Pop();
        }

        /// İki baca, güverteden yükselir; ağzı taçlıdır.
        public static void Funnels(MeshKit k)
        {
            foreach (int e in new[] { -1, 1 })
            {
                k.Push(V(FunnelX, 0, e * FunnelZ));
                var pr = new[] { new Vector2(0, -.03f), new(.36f, -.03f), new(.36f, 4.2f), new(.37f, 4.21f), new(.37f, 4.7f), new(.36f, 4.71f), new(.36f, 5.2f), new(.52f, 5.5f), new(.52f, 5.56f), new(.4f, 5.56f), new(.32f, 5.2f), new(0, 5.2f) };
                k.Lathe(pr, 20, (i, _) => i is 2 or 3 or 4 ? Pal.Red : i is 7 or 8 ? Pal.Gold : Pal.Charcoal);
                foreach (float y in new[] { 4.2f, 4.71f }) Ring(k, V(0, y, 0), .37f, .025f, Pal.Gold, Vector3.right, Vector3.forward);
                k.Pop();
            }
        }

        // ---------- yan çark ----------
        /// Dönen çark, ortası başlangıçta, ekseni z.
        public static void Wheel(MeshKit k)
        {
            const int n = 12; float z = WheelWide / 2 - .06f;
            foreach (int e in new[] { -1, 1 })
            {
                foreach (float r in new[] { WheelR - .22f, WheelR * .52f }) Ring(k, V(0, 0, e * z), r, .045f, Pal.White, Vector3.right, Vector3.up, 24);
                for (int i = 0; i < n; i++) { float t = i * 2 * PI / n; k.Rod(V(0, 0, e * z), V(Cos(t), Sin(t), 0) * (WheelR - .05f) + V(0, 0, e * z), .035f, Pal.White, 6); }
            }
            for (int i = 0; i < n; i++)
            {
                k.Push(Vector3.zero, Quaternion.Euler(0, 0, i * 360f / n)); k.Box(V(WheelR - .19f, 0, 0), V(.38f, .05f, WheelWide), Pal.Red, .01f); k.Pop();
            }
            k.Push(V(0, 0, -z - .1f), Quaternion.Euler(90, 0, 0)); k.Cylinder(Vector3.zero, .17f, z * 2 + .2f, Pal.Gold, 14); k.Pop();
        }

        /// Çarkı tutan kısım: gövdeden çıkan kirişler, dış yatak, mil ve üstündeki yarım kasnak. side: -1 ön, 1 arka.
        public static void WheelHouse(MeshKit k, int side)
        {
            float inner = side * (Beam - .1f), outer = side * (WheelZ + WheelWide / 2 + .16f);
            foreach (int e in new[] { -1, 1 }) k.Box(V(WheelX + e * (WheelR + .22f), -.02f, (inner + outer) / 2), V(.2f, .16f, Abs(outer - inner) + .1f), Pal.WoodRed, .02f);
            k.Box(V(WheelX, -.02f, outer), V(WheelR * 2 + .64f, .16f, .16f), Pal.WoodRed, .02f);
            k.Box(V(WheelX, .1f, outer), V(.4f, .3f, .2f), Pal.Iron, .03f);
            k.Rod(V(WheelX, WheelY, side * (CabinDeep - .2f)), V(WheelX, WheelY, outer), .07f, Pal.Steel, 10);
            const int n = 14; float r0 = WheelR + .14f;
            foreach (float z in new[] { inner + side * .16f, outer })
            {
                var arc = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) { float t = PI * i / n; arc[i] = V(WheelX + Cos(t) * r0, Max(.04f, WheelY + Sin(t) * r0), z); }
                k.Tube(arc, .07f, Pal.WoodWhite, 8);
            }
            // kasnağın üst dilimi tahta kaplı, yanları açık: çark görünür
            for (int i = 4; i < 10; i++)
            {
                float t = PI * (i + .5f) / n;
                k.Push(V(WheelX + Cos(t) * r0, WheelY + Sin(t) * r0, (inner + side * .16f + outer) / 2), Quaternion.Euler(0, 0, t * Rad2Deg - 90));
                k.Box(Vector3.zero, V(PI * r0 / n + .02f, .06f, Abs(outer - inner) - .16f), i % 2 == 0 ? Pal.WoodWhite : Pal.Cream, .012f); k.Pop();
            }
        }

        // ---------- su ----------
        public const float Sea = 130;
        public static void Water(MeshKit k) => k.Box(V(0, Waterline - .2f, 0), V(Sea * 2, .4f, Sea * 2), Pal.Teal, 0);

        /// Suyun dalgaları; set 0-2. Her takım WaveSpan boyunca uzanır ve yan yana iki kez konur: akarken başa sardığı görünmez.
        public const float WaveSpan = 120;
        public static void Waves(MeshKit k, int set)
        {
            var dice = new System.Random(40 + set);
            for (int i = 0; i < 80; i++)
            {
                float x = Lerp(-WaveSpan / 2, WaveSpan / 2, (float)dice.NextDouble()), z = Lerp(-60, 60, (i + (float)dice.NextDouble()) / 80), l = .9f + (float)dice.NextDouble() * 1.7f;
                SurroundingShapes.Crest(k, V(x, Waterline + .008f, z), l, .09f, Pal.MirrorBlue);
            }
        }

        /// Gövdenin çevresindeki köpük, gemi dururken de vardır.
        public static void Foam(MeshKit k)
        {
            const float y = Waterline + .012f;
            k.Loft(Outline(), new[] { new Vector2(.14f, y), new(-.5f, y + .004f) }, Pal.White, false, false);
        }

        /// Yol alırken bıraktığı iz: burundan açılan iki dalga, çarkların ve kıçın ardı. part 0-2: gemi hızlandıkça uzar.
        public const int WakeParts = 3;
        public static void Wake(MeshKit k, int part)
        {
            const float y = Waterline + .013f;
            foreach (int e in new[] { -1, 1 })
            {
                for (int i = part * 3; i < part * 3 + 3; i++) { float t = i / 8f; k.Push(V(Lerp(Bow + .6f, 1, t), y, e * Lerp(1.1f, Beam + 3.4f, t)), e * 24); SurroundingShapes.Crest(k, Vector3.zero, 1.9f, .2f * (1 - t * .55f), Pal.White); k.Pop(); }
                for (int i = part * 4; i < part * 4 + 4; i++) SurroundingShapes.Crest(k, V(WheelX + 1.6f + i * .95f, y, e * (WheelZ + (i % 3 - 1) * .3f)), 1.3f - i * .06f, .2f - i * .012f, Pal.White);
            }
            for (int i = part * 5; i < Min(14, part * 5 + 5); i++) SurroundingShapes.Crest(k, V(Stern + .7f + i * .8f, y, (i % 5 - 2) * .8f), 1.5f, .18f - i * .009f, Pal.White);
        }

        /// Gece suya vuran lamba ışıkları.
        public static void Glints(MeshKit k)
        {
            var dice = new System.Random(7); k.S = Sub.Glow;
            for (int i = 0; i < 46; i++)
            {
                float x = Lerp(Bow, Stern, (float)dice.NextDouble()), far = 1.3f + (float)dice.NextDouble() * 5; int e = i % 2 * 2 - 1;
                k.Box(V(x, Waterline + .012f, e * (Half(x) + far)), V(.3f + (float)dice.NextDouble() * .8f, .01f, .07f), Pal.GlowWarm, .002f);
            }
        }
    }
}
