using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Duvar süslerinin modelleri. Merkez duvar yüzeyindedir, süs -z yönüne (odaya) çıkar.
    public static partial class Shapes
    {
        static void Frame(MeshKit k, float w, float h, float t, float depth, Pal c)
        {
            for (int e = -1; e <= 1; e += 2) { k.Box(V(0, e * (h - t) / 2, -depth / 2), V(w, t, depth), c, .012f); k.Box(V(e * (w - t) / 2, 0, -depth / 2), V(t, h - t * 1.2f, depth * .96f), c, .012f); }
        }

        public static void Sconce(Shape s)
        {
            var k = s.k; k.Box(V(0, 0, -.015f), V(.12f, .3f, .03f), s.B, .012f); k.Rod(V(0, -.08f, -.02f), V(0, -.08f, -.12f), .014f, s.B, 6);
            for (int e = -1; e <= 1; e += 2) k.Box(V(0, e * .125f, -.12f), V(.2f, .025f, .17f), s.B, .01f);
            k.S = Sub.Glow; k.Box(V(0, 0, -.12f), V(.17f, .23f, .14f), s.A, .03f); k.S = Sub.Palette;
            s.Light(V(0, .02f, -.42f), s.A, 3f, 1.7f); s.Foot(.22f, .34f);
        }

        public static void Painting(Shape s)
        {
            var k = s.k; float w = s.L, h = s.W; Frame(k, w, h, .07f, .06f, s.B); k.Box(V(0, 0, -.015f), V(w - .08f, h - .08f, .03f), Pal.Cream, .004f);
            float iw = w - .12f, ih = h - .12f, r = iw / ih; var crop = r >= 1 ? new Rect(0, .5f - .5f / r, 1, 1 / r) : new Rect(.5f - r / 2, 0, r, 1);
            k.Print("art" + s.d.variant, V(0, 0, -.034f), V(iw, 0, 0), V(0, ih, 0), Vector3.back, Sub.Print, crop); s.Foot(w, h);
        }

        public static void Mirror(Shape s)
        {
            var k = s.k; float w = s.L, h = s.W; k.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); var o = s.d.variant == 1 ? MeshKit.RoundRect(w, h, Min(w, h) / 2 - .01f, 14) : MeshKit.RoundRect(w, h, .08f, 5);
            k.Loft(o, new[] { P(-.02f, 0), P(0, .02f), P(-.02f, .055f), P(-.055f, .05f), P(-.07f, .03f) }, s.B, false, false); k.Loft(o, new[] { P(-.06f, .03f), P(-.065f, .032f) }, Pal.MirrorBlue); k.Pop();
            k.Push(V(-w * .12f, h * .1f, -.036f), Quaternion.Euler(0, 0, -35)); k.Box(Vector3.zero, V(.05f, Min(w, h) * .5f, .002f), Pal.White, .0005f); k.Box(V(.07f, 0, 0), V(.02f, Min(w, h) * .4f, .002f), Pal.White, .0005f); k.Pop(); s.Foot(w, h);
        }

        public static void Clock(Shape s)
        {
            var k = s.k; float r = s.L / 2; k.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); k.Lathe(new[] { P(r, 0), P(r, .04f), P(r - .02f, .055f), P(r - .045f, .045f), P(r - .05f, .025f), P(0, .025f) }, 32, (i, _) => i < 4 ? s.B : Pal.White, 1, 1, 60); k.Pop();
            float q = (r - .05f) * 1.36f; k.Print("clock", V(0, 0, -.027f), V(q, 0, 0), V(0, q, 0), Vector3.back);
            var hh = s.Part("hour", V(0, 0, -.034f)); hh.Box(V(0, r * .22f, 0), V(.03f, r * .5f, .006f), Pal.Black, .002f); var mm = s.Part("minute", V(0, 0, -.042f)); mm.Box(V(0, r * .32f, 0), V(.02f, r * .74f, .006f), Pal.Black, .002f); mm.Push(Vector3.zero, Quaternion.Euler(-90, 0, 0)); mm.Cylinder(Vector3.zero, .025f, .01f, Pal.Red, 10, .002f); mm.Pop(); s.Foot(s.L, s.L);
        }

        static readonly Pal[] NeonGlow = { Pal.GlowPink, Pal.GlowWarm, Pal.GlowPink, Pal.GlowBlue, Pal.GlowGreen, Pal.GlowWarm };
        public static void Neon(Shape s)
        {
            var k = s.k; float w = s.L, h = w / 2; k.Box(V(0, 0, -.025f), V(w, h, .05f), Pal.Black, .02f); Frame(k, w + .04f, h + .04f, .035f, .06f, s.B); k.Print("neon" + s.d.variant, V(0, 0, -.0515f), V(w - .05f, 0, 0), V(0, h - .03f, 0), Vector3.back, Sub.Screen);
            s.Light(V(0, 0, -.6f), NeonGlow[s.d.variant], 1.8f + w, 1.5f); s.Foot(w + .04f, h + .04f);
        }

        public static void TV(Shape s)
        {
            var k = s.k; float w = s.L, h = w * .56f; k.Box(V(0, 0, -.03f), V(w, h, .06f), Pal.Black, .015f); k.Print("tv", V(0, 0, -.0615f), V(w - .06f, 0, 0), V(0, h - .06f, 0), Vector3.back, Sub.Screen, new Rect(.05f, 0, .9f, 1)); s.Foot(w, h);
        }

        public static void Drape(Shape s)
        {
            var k = s.k; float w = s.L, h = s.W; Pal b = s.A == Pal.Red ? Pal.RedDark : s.A; k.Rod(V(-w / 2 - .06f, h / 2, -.08f), V(w / 2 + .06f, h / 2, -.08f), .022f, s.B); for (int e = -1; e <= 1; e += 2) k.Ellipsoid(V(e * (w / 2 + .07f), h / 2, -.08f), Vector3.one * .038f, s.B, 10, 8);
            if (s.d.variant == 0) k.Cloth(-w / 2, w / 2, h / 2, _ => -h / 2, -.07f, .035f, .15f, s.A, b);
            else { k.Cloth(-w / 2, -w / 2 + w * .3f, h / 2, t => -h / 2 + h * .18f * t, -.07f, .035f, .13f, s.A, b); k.Cloth(w / 2 - w * .3f, w / 2, h / 2, t => -h / 2 + h * .18f * (1 - t), -.07f, .035f, .13f, s.A, b); k.Cloth(-w / 2, w / 2, h / 2, t => h / 2 - .16f - .12f * Abs(Sin(t * PI * 3)), -.1f, .025f, .13f, s.A, b); }
            s.Foot(w + .1f, h + .06f);
        }

        public static void Pilaster(Shape s)
        {
            var k = s.k; float h = s.W; k.Box(V(0, 0, -.06f), V(.4f, h, .12f), s.A, .015f); k.Box(V(0, 0, -.125f), V(.24f, h - .5f, .02f), s.A == Pal.WoodDark ? Pal.WoodMid : s.A, .012f); Frame2(k, .28f, h - .44f, s.B); for (int e = -1; e <= 1; e += 2) { k.Box(V(0, e * (h / 2 - .07f), -.08f), V(.48f, .14f, .17f), s.A, .02f); k.Box(V(0, e * (h / 2 - .16f), -.075f), V(.44f, .03f, .15f), s.B, .01f); } s.Foot(.48f, h);
        }
        static void Frame2(MeshKit k, float w, float h, Pal c) { for (int e = -1; e <= 1; e += 2) { k.Box(V(0, e * h / 2, -.128f), V(w, .018f, .02f), c, .005f); k.Box(V(e * w / 2, 0, -.128f), V(.018f, h, .02f), c, .005f); } }

        public static void LedStrip(Shape s)
        {
            var k = s.k; float w = s.L; k.Box(V(0, 0, -.015f), V(w, .07f, .03f), s.B, .01f); k.S = Sub.Glow; k.Box(V(0, 0, -.032f), V(w - .04f, .035f, .02f), s.A, .008f); k.S = Sub.Palette; int n = Max(1, RoundToInt(w / 2)); for (int i = 0; i < n; i++) s.Light(V((i - (n - 1) / 2f) * w / n, 0, -.4f), s.A, 2.6f, 1.1f); s.Foot(w, .1f);
        }

        public static void Suits(Shape s)
        {
            var k = s.k; float z = s.L / 4.6f; for (int i = 0; i < 4; i++)
            {
                Pal c = i % 2 == 0 ? s.A : s.B; k.Push(Matrix4x4.TRS(V((i - 1.5f) * z * 1.18f, 0, 0), Quaternion.Euler(-90, 0, 0), new Vector3(z, 1, z)));
                void Slab(Vector2[] o) => k.Loft(o, new[] { P(-.02f, 0), P(0, .02f), P(0, .05f), P(-.025f, .065f) }, c);
                Vector2[] Heart(float f, float dy) { var o = new Vector2[36]; for (int j = 0; j < 36; j++) { float a = j * 2 * PI / 36, sn = Sin(a); o[j] = new Vector2(16 * sn * sn * sn, f * (13 * Cos(a) - 5 * Cos(2 * a) - 2 * Cos(3 * a) - Cos(4 * a))) / 34f + new Vector2(0, dy); } return o; }
                void Stem() => k.Loft(new[] { new Vector2(-.17f, -.46f), new(.17f, -.46f), new(.04f, -.1f), new(-.04f, -.1f) }, new[] { P(0, 0), P(0, .05f), P(-.01f, .06f) }, c);
                if (i == 0) Slab(Heart(1, .03f)); else if (i == 1) { Slab(Heart(-1, .06f)); Stem(); } else if (i == 2) Slab(new[] { new Vector2(0, .5f), new(-.36f, 0), new(0, -.5f), new(.36f, 0) }); else { Slab(Mv(MeshKit.Circle(.21f), 0, .24f)); Slab(Mv(MeshKit.Circle(.21f), -.23f, -.08f)); Slab(Mv(MeshKit.Circle(.21f), .23f, -.08f)); Stem(); }
                k.Pop();
            }
            s.Foot(s.L, z * 1.1f);
        }
        static Vector2[] Mv(Vector2[] o, float x, float z) => o.Move(x, z);

        // ---------- yıpranmış duvar (#953) ----------
        /// Hasarın odaya en çok çıktığı derinlik. Asılı süslerin ön yüzü en az bundan daha derindedir; süs hasarın önünde durur.
        public const float WallRelief = .0175f;

        /// Duvar rengine uyan dört ton: deep çatlak göbeği, dark gölge/oyuk, mid ara kat, light kalkık kenar.
        public static (Pal deep, Pal dark, Pal mid, Pal light) WallTones(Pal paint) => paint switch
        {
            Pal.WallRed => (Pal.WallVelvet, Pal.RedDark, Pal.WoodRed, Pal.Red),
            Pal.WallNavy => (Pal.WallMidnight, Pal.Navy, Pal.Asphalt, Pal.CarBlue),
            Pal.WallGreen => (Pal.WoodBlack, Pal.GreenDark, Pal.BottleGreen, Pal.Green),
            Pal.WallPurple => (Pal.WallMidnight, Pal.WallViolet, Pal.WallCharcoal, Pal.Purple),
            Pal.WallTeal => (Pal.WallMidnight, Pal.WallGreen, Pal.FeltTeal, Pal.Teal),
            Pal.WallBlush => (Pal.LeatherDark, Pal.SlabBrown, Pal.WoodLight, Pal.Blush),
            Pal.WallCream => (Pal.SlabBrown, Pal.BeigeDark, Pal.PlasterDark, Pal.Cream),
            Pal.WallCharcoal => (Pal.Black, Pal.Charcoal, Pal.DarkGray, Pal.Gray),
            Pal.WallViolet => (Pal.WallMidnight, Pal.WallPurple, Pal.WallCharcoal, Pal.Purple),
            Pal.WallMidnight => (Pal.Black, Pal.Charcoal, Pal.Asphalt, Pal.WallViolet),
            Pal.WallMagenta => (Pal.WallVelvet, Pal.RedDark, Pal.WallPurple, Pal.Pink),
            Pal.WallVelvet => (Pal.WoodBlack, Pal.LeatherDark, Pal.SlabBrown, Pal.Red),
            Pal.WallIvory => (Pal.SlabBrown, Pal.BeigeDark, Pal.PlasterDark, Pal.Cream),
            _ => (Pal.SlabBrown, Pal.BeigeDark, Pal.PlasterDark, Pal.Cream),
        };

        static Vector2 Turn(Vector2 p, float a) => new(p.x * Cos(a) - p.y * Sin(a), p.x * Sin(a) + p.y * Cos(a));

        /// Kenarı girintili, yuvarlak organik leke.
        static Vector2[] WallBlob(float rx, float ry, int n, System.Random dice, float wobble = .22f)
        {
            float p1 = (float)dice.NextDouble() * 6.283f, p2 = (float)dice.NextDouble() * 6.283f;
            float a1 = wobble * (.55f + (float)dice.NextDouble() * .5f), a2 = wobble * (.3f + (float)dice.NextDouble() * .35f);
            float top = 1 + a1 + a2 * 1.5f;
            var o = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float a = i * 2 * PI / n;
                float q = (1 + a1 * Sin(a * 3 + p1) + a2 * Sin(a * 5 + p2) + a2 * .5f * Sin(a * 7 + p1 + p2)) / top;
                o[i] = new Vector2(Cos(a) * rx * q, Sin(a) * ry * q);
            }
            return o;
        }

        /// Duvara yapışık ince, düz renkli levha. z: odaya bakan yüz.
        static void WallFlatPoly(MeshKit k, float cx, float cy, Vector2[] o, float z, Pal colour)
        {
            var uv = Palette.UV(colour);
            var v = new List<Vector3>(o.Length + 1); var u = new List<Vector2>(o.Length + 1); var t = new List<int>(o.Length * 3);
            v.Add(new Vector3(cx, cy, z)); u.Add(uv);
            for (int i = 0; i < o.Length; i++) { v.Add(new Vector3(cx + o[i].x, cy + o[i].y, z)); u.Add(uv); }
            for (int i = 0; i < o.Length; i++)
            {
                int a = 1 + i, b = 1 + (i + 1) % o.Length;
                var pa = v[a] - v[0]; var pb = v[b] - v[0];
                if (pa.x * pb.y - pa.y * pb.x > 0f) { t.Add(0); t.Add(b); t.Add(a); } else { t.Add(0); t.Add(a); t.Add(b); }
            }
            k.Raw(v, u, t, Vector3.back);
        }

        /// Kabartma levha: ön yüz zFront'ta, kalınlık duvara doğru.
        static void WallPlate(MeshKit k, float cx, float cy, Vector2[] o, float zFront, float thick, Pal colour, float bevel = .0012f)
        {
            k.Push(new Vector3(cx, cy, zFront), Quaternion.Euler(-90, 0, 0));
            k.Slab(o, -thick, 0, colour, Min(bevel, thick * .45f));
            k.Pop();
        }

        /// İki ucu farklı genişlikte, düğüm noktalarından geçen ince şerit (çatlak).
        static void WallRibbon(MeshKit k, IList<Vector2> nodes, IList<float> widths, Pal colour, float z)
        {
            int n = nodes.Count; if (n < 2) return;
            var uv = Palette.UV(colour);
            var v = new List<Vector3>(n * 2); var u = new List<Vector2>(n * 2); var t = new List<int>((n - 1) * 6);
            for (int i = 0; i < n; i++)
            {
                var a = nodes[Max(0, i - 1)]; var b = nodes[Min(n - 1, i + 1)]; var tan = b - a;
                if (tan.sqrMagnitude < 1e-8f) tan = Vector2.down; else tan.Normalize();
                var nor = new Vector2(-tan.y, tan.x) * (Max(.0008f, widths[i]) * .5f);
                v.Add(new Vector3(nodes[i].x + nor.x, nodes[i].y + nor.y, z)); v.Add(new Vector3(nodes[i].x - nor.x, nodes[i].y - nor.y, z));
                u.Add(uv); u.Add(uv);
            }
            void Tri(int a, int b, int c)
            {
                var pa = v[b] - v[a]; var pb = v[c] - v[a];
                if (pa.x * pb.y - pa.y * pb.x > 0f) (b, c) = (c, b);
                t.Add(a); t.Add(b); t.Add(c);
            }
            for (int i = 0; i < n - 1; i++) { int a = i * 2, b = a + 1, c = a + 2, d = a + 3; Tri(a, c, d); Tri(a, d, b); }
            k.Raw(v, u, t, Vector3.back);
        }

        /// Kalından inceye giden, dallanan çatlak. x,y başlangıç; floor alt sınır.
        public static void WallCrack(MeshKit k, System.Random dice, float x, float y, float floor, float x0, float x1, Pal surface, float zHalo, float zCore, float scale = 1f)
        {
            var tone = WallTones(surface);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            var parts = new List<(List<Vector2> pts, List<float> w)>();
            void Branch(Vector2 start, float dir, int steps, float w0, float w1, int depth)
            {
                var pts = new List<Vector2> { start };
                var ws = new List<float> { w0 };
                var cur = start; float ang = dir;
                for (int i = 1; i <= steps; i++)
                {
                    ang = Lerp(ang, -PI / 2, .3f) + R(-.72f, .72f) * (depth == 0 ? 1f : 1.15f);
                    float len = R(.11f, .21f) * (scale < .8f ? .82f : 1f);
                    var next = cur + new Vector2(Cos(ang), Sin(ang)) * len;
                    if (next.y < floor || next.x < x0 + .06f || next.x > x1 - .06f || next.y > y + .03f) break;
                    cur = next; pts.Add(cur);
                    float w = Lerp(w0, w1, i / (float)steps); ws.Add(w);
                    if (depth < 2 && i >= 1 && i < steps - 1 && dice.NextDouble() < (depth == 0 ? .34 : .26))
                        Branch(cur, ang + (dice.Next(2) == 0 ? -1 : 1) * R(.45f, 1.05f), 2 + dice.Next(3), w * .7f, w1 * .85f, depth + 1);
                }
                if (pts.Count > 1) parts.Add((pts, ws));
            }
            Branch(new Vector2(x, y), -PI / 2 + R(-.2f, .2f), 12 + dice.Next(4), R(.03f, .048f) * scale, R(.004f, .0065f) * Max(.65f, scale), 0);
            foreach (var (pts, ws) in parts)
            {
                var hw = new List<float>(ws.Count); for (int i = 0; i < ws.Count; i++) hw.Add(ws[i] * 2f + .004f);
                WallRibbon(k, pts, hw, tone.mid, zHalo);
            }
            foreach (var (pts, ws) in parts) WallRibbon(k, pts, ws, tone.deep, zCore);
        }

        /// Sıvanın altından görünen tuğla: koyu oyuk, harç, dizili tuğlalar ve kırık sıva kenarı.
        public static void WallBrick(MeshKit k, System.Random dice, float x, float y, float rx, float ry, float x0, float x1, float y0, float y1, Pal surface, float zSurf, float zMax)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            rx = Min(rx, Max(.001f, (x1 - x0 - .18f) / 2.4f)); ry = Min(ry, Max(.001f, (y1 - y0 - .16f) / 2.4f));
            if (rx < .15f || ry < .11f) return;
            x = Clamp(x, x0 + rx * 1.18f + .02f, x1 - rx * 1.18f - .02f);
            y = Clamp(y, y0 + ry * 1.18f + .04f, y1 - ry * 1.18f - .04f);
            var tone = WallTones(surface);
            float span = Max(.001f, zSurf - zMax);
            float Z(float t) => Lerp(zSurf, zMax, t);

            // Yırtılan sıvanın dış halkası ve altındaki karanlık harç
            WallFlatPoly(k, x, y, WallBlob(rx * 1.16f, ry * 1.16f, 18, dice, .15f), Z(.08f), tone.mid);
            WallFlatPoly(k, x, y, WallBlob(rx * 1.02f, ry * 1.02f, 16, dice, .13f), Z(.20f), Pal.SlabBrown);

            float brickH = .066f, mortar = .008f, step = brickH + mortar;
            int rows = Max(3, RoundToInt(2 * ry / step) - 1);
            float rowSpan = (rows - 1) * step;
            float brickFront = Z(.63f), brickDepth = Max(.0012f, span * .24f);
            for (int r = 0; r < rows; r++)
            {
                float by = y - rowSpan / 2 + r * step;
                float t = Clamp((by - y) / ry, -.96f, .96f);
                float half = rx * Sqrt(1 - t * t) * .86f;
                if (half < .05f) continue;
                float start = -half + (r % 2 == 0 ? 0f : -.075f) + R(-.015f, .015f);
                for (float bx = start; bx < half - .04f; )
                {
                    float bw = .17f * R(.82f, 1.1f);
                    float a = bx, b = Min(bx + bw, half - .015f);
                    bx += bw + mortar;
                    float len = b - a; if (len < .055f) continue;
                    bool edge = b > half - .07f;
                    if (edge && dice.Next(4) == 0) continue;
                    if (dice.Next(11) == 0) continue;
                    float cy = by + R(-.004f, .004f), rot = R(-2.5f, 2.5f);
                    Pal c = dice.Next(10) switch { < 5 => Pal.Brick, < 8 => Pal.BrickDark, < 9 => Pal.SlabBrown, _ => Pal.BrickDark };
                    k.Push(V(x + (a + b) / 2f, cy, brickFront + brickDepth * .5f), Quaternion.Euler(0, 0, rot));
                    k.Box(Vector3.zero, V(len, brickH * R(.88f, 1f), brickDepth), c, .004f);
                    k.Pop();
                }
            }

            // Kırık sıva kenarı: düzensiz kabartma parçaları
            int chunks = Max(10, RoundToInt((rx + ry) * 15f));
            for (int i = 0; i < chunks; i++)
            {
                float a = (i + R(-.32f, .32f)) / chunks * 2 * PI;
                float outR = R(.012f, .045f);
                float px = x + rx * 1.03f * Cos(a) + Cos(a) * outR, py = y + ry * 1.03f * Sin(a) + Sin(a) * outR;
                if (px < x0 + .03f || px > x1 - .03f || py < y0 + .02f || py > y1 - .02f) continue;
                float cl = R(.07f, .145f), cw = R(.04f, .075f);
                int n = 5 + dice.Next(3); var o = new Vector2[n]; float rot = a + PI / 2 + R(-.28f, .28f);
                for (int j = 0; j < n; j++)
                {
                    float ja = j * 2 * PI / n; float q = 1 + R(-.22f, .2f);
                    o[j] = Turn(new Vector2(Cos(ja) * cl, Sin(ja) * cw * q), rot);
                }
                Pal c = dice.Next(10) switch { < 4 => Pal.Plaster, < 6 => Pal.PlasterDark, < 8 => tone.light, < 9 => tone.mid, _ => tone.dark };
                WallPlate(k, px, py, o, Z(R(.78f, .96f)), Max(.0012f, span * .34f), c, .0012f);
            }

            // Dökülen birkaç sıva kırıntısı
            for (int i = 0, n = 2 + dice.Next(3); i < n; i++)
            {
                float cx = x + R(-rx * 1.1f, rx * 1.1f), cy = y - ry * R(.55f, 1.2f);
                if (cx < x0 + .04f || cx > x1 - .04f || cy < y0 + .03f || cy > y1 - .03f) continue;
                var o = WallBlob(R(.025f, .055f), R(.018f, .035f), 6, dice, .25f);
                WallFlatPoly(k, cx, cy, o, Z(R(.28f, .55f)), dice.Next(3) == 0 ? tone.mid : Pal.PlasterDark);
            }
        }

        /// Kat kat soyulan boya: koyu kenar, ara boya, sıva ve kalkık boya parçaları.
        public static void WallPeeling(MeshKit k, System.Random dice, float x, float y, float rx, float ry, float x0, float x1, float y0, float y1, Pal surface, float zSurf, float zMax)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            rx = Min(rx, Max(.001f, (x1 - x0 - .16f) / 2.5f)); ry = Min(ry, Max(.001f, (y1 - y0 - .12f) / 2.4f));
            if (rx < .06f || ry < .05f) return;
            x = Clamp(x, x0 + rx * 1.18f, x1 - rx * 1.18f); y = Clamp(y, y0 + ry * 1.18f, y1 - ry * 1.18f);
            var tone = WallTones(surface);
            float Z(float t) => Lerp(zSurf, zMax, t);
            WallFlatPoly(k, x, y, WallBlob(rx * 1.05f, ry * 1.05f, 18, dice, .24f), Z(.08f), tone.dark);
            WallFlatPoly(k, x + R(-.01f, .01f), y + R(-.01f, .01f), WallBlob(rx * .86f, ry * .86f, 16, dice, .22f), Z(.30f), tone.mid);
            WallFlatPoly(k, x + R(-.015f, .015f), y + R(-.015f, .015f), WallBlob(rx * .66f, ry * .66f, 14, dice, .2f), Z(.54f), Pal.PlasterDark);
            WallFlatPoly(k, x + R(-.02f, .02f), y + R(-.02f, .02f), WallBlob(rx * .46f, ry * .46f, 12, dice, .18f), Z(.76f), Pal.Plaster);

            // Kenarda kıvrılan boya parçaları
            for (int i = 0, n = 4 + dice.Next(4); i < n; i++)
            {
                float a = R(0, 2 * PI);
                float cx = x + Cos(a) * rx * R(.7f, .98f), cy = y + Sin(a) * ry * R(.7f, .98f);
                if (cx < x0 + .04f || cx > x1 - .04f || cy < y0 + .03f || cy > y1 - .03f) continue;
                float len = R(.04f, .085f), wid = R(.012f, .026f), rot = a + R(-.5f, .5f);
                int nv = 5; var o = new Vector2[nv];
                for (int j = 0; j < nv; j++)
                {
                    float ja = j * 2 * PI / nv, q = 1 + R(-.2f, .2f);
                    o[j] = Turn(new Vector2(Cos(ja) * len, Sin(ja) * wid * q), rot);
                }
                Pal c = dice.Next(3) switch { 0 => tone.light, 1 => tone.dark, _ => tone.mid };
                WallFlatPoly(k, cx, cy, o, Z(R(.76f, .97f)), c);
            }
            WallChips(k, dice, x, y, rx * 1.55f, ry * 1.4f, 5 + dice.Next(6), x0, x1, y0, y1, surface, zSurf, zMax);
        }

        /// Duvar yüzeyine saçılmış küçük boya ve sıva kırıntıları.
        public static void WallChips(MeshKit k, System.Random dice, float x, float y, float spreadX, float spreadY, int count, float x0, float x1, float y0, float y1, Pal surface, float zSurf, float zMax)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            var tone = WallTones(surface);
            float Z(float t) => Lerp(zSurf, zMax, t);
            for (int i = 0; i < count; i++)
            {
                float a = R(0, 2 * PI), r = Sqrt(R(0f, 1f));
                float cx = x + Cos(a) * spreadX * r, cy = y + Sin(a) * spreadY * r;
                if (cx < x0 + .04f || cx > x1 - .04f || cy < y0 + .025f || cy > y1 - .025f) continue;
                float len = R(.018f, .055f), wid = R(.01f, .03f), rot = R(0, 2 * PI);
                int nv = 4 + dice.Next(3); var o = new Vector2[nv];
                for (int j = 0; j < nv; j++)
                {
                    float ja = j * 2 * PI / nv, q = R(.65f, 1.15f);
                    o[j] = Turn(new Vector2(Cos(ja) * len * q, Sin(ja) * wid * q), rot);
                }
                Pal c = dice.Next(8) switch { < 3 => tone.light, < 5 => tone.mid, < 7 => tone.dark, 7 => Pal.Cream, _ => Pal.PlasterDark };
                WallFlatPoly(k, cx, cy, o, Z(R(.3f, .97f)), c);
            }
        }

        /// Borudan ya da tavandan sızan nem: iç içe, kenarı dalgalı lekeler.
        public static void WallDamp(MeshKit k, System.Random dice, float x, float y, float rx, float ry, float x0, float x1, float y0, float y1, Pal surface, float zSurf, float zMax)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            rx = Min(rx, Max(.001f, (x1 - x0 - .14f) / 2.4f)); ry = Min(ry, Max(.001f, (y1 - y0 - .12f) / 2.4f));
            if (rx < .04f || ry < .04f) return;
            x = Clamp(x, x0 + rx * 1.15f, x1 - rx * 1.15f); y = Clamp(y, y0 + ry * 1.15f, y1 - ry * 1.15f);
            var tone = WallTones(surface);
            float Z(float t) => Lerp(zSurf, zMax, t);
            WallFlatPoly(k, x, y, WallBlob(rx, ry, 20, dice, .26f), Z(.08f), tone.mid);
            WallFlatPoly(k, x + R(-.02f, .02f), y + R(-.02f, .02f), WallBlob(rx * .72f, ry * .72f, 18, dice, .24f), Z(.40f), tone.dark);
            WallFlatPoly(k, x + R(-.03f, .03f), y + R(-.03f, .03f), WallBlob(rx * .4f, ry * .42f, 14, dice, .2f), Z(.72f), tone.deep);
        }
    }
}
