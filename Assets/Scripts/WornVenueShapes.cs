using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Kulübün ve kumarhanenin yıpranmış duvarından parçalar (#961): açık tuğla yüzey, yırtık afiş, duvar kâğıdı, kırık fayans, paslı kiriş.
    /// Hepsi düz yüzlü ve az üçgenlidir; asılı süslerin arkasında kalır (WallRelief). Yerlerini WornParts seçer.
    public static partial class Shapes
    {
        static Vector2[] WallRect(float w, float h) => new[] { P(-w / 2, -h / 2), P(w / 2, -h / 2), P(w / 2, h / 2), P(-w / 2, h / 2) };

        /// Tek tuğla: eski badananın kaldığı tuğla açık renktir.
        static Pal BrickTone(System.Random dice) => dice.Next(20) switch { < 9 => Pal.Brick, < 15 => Pal.BrickDark, < 17 => Pal.SlabBrown, < 19 => Pal.Gray, _ => Pal.PlasterDark };

        /// Bir şeridi baştan başa örülü tuğla doldurur. z: tuğlanın yüzü, harç hemen arkasındadır.
        public static void WallBrickBand(MeshKit k, System.Random dice, float x0, float x1, float y0, float y1, float z)
        {
            WallFlatPoly(k, (x0 + x1) / 2, (y0 + y1) / 2, WallRect(x1 - x0, y1 - y0), z + .0010f, Pal.SlabBrown);
            BrickRows(k, dice, x0, x1, y0, y1, z, null, 0, 0);
        }

        static void BrickRows(MeshKit k, System.Random dice, float x0, float x1, float y0, float y1, float z, Vector2[] inside, float cx, float cy)
        {
            const float step = .088f, long_ = .2f, gap = .012f;
            for (int r = CeilToInt(y0 / step); (r + 1) * step <= y1 + .001f; r++) // satırlar bütün duvarda aynı hizada
                for (int i = FloorToInt(x0 / long_) - 1; i * long_ < x1; i++)
                {
                    float a = Max(x0, i * long_ + (r & 1) * long_ / 2), b = Min(x1, i * long_ + (r & 1) * long_ / 2 + long_ - gap), lo = r * step, hi = lo + step - gap;
                    if (b - a < .04f) continue;
                    if (inside != null && !(In(a, lo) && In(b, lo) && In(a, hi) && In(b, hi))) continue;
                    WallFlatPoly(k, (a + b) / 2, (lo + hi) / 2, WallRect(b - a, hi - lo), z, BrickTone(dice));
                }
            bool In(float x, float y)
            {
                bool hit = false; x -= cx; y -= cy;
                for (int i = 0, j = inside.Length - 1; i < inside.Length; j = i++)
                    if (inside[i].y > y != inside[j].y > y && x < (inside[j].x - inside[i].x) * (y - inside[i].y) / (inside[j].y - inside[i].y) + inside[i].x) hit = !hit;
                return hit;
            }
        }

        /// Badanası dökülmüş geniş yüzey: kalkık kireç kenarı ve ortada örülü tuğla.
        public static void WallBrickField(MeshKit k, System.Random dice, float x, float y, float rx, float ry, Pal rim, float z)
        {
            var o = WallBlob(rx, ry, 34, dice, .16f);
            var edge = new Vector2[o.Length]; for (int i = 0; i < o.Length; i++) edge[i] = o[i] * (1.05f + (float)dice.NextDouble() * .05f);
            WallFlatPoly(k, x, y, edge, z, rim);
            WallFlatPoly(k, x, y, o, z - .0012f, Pal.SlabBrown);
            BrickRows(k, dice, x - rx, x + rx, y - ry, y + ry, z - .0024f, o, x, y);
        }

        /// Eski bir gecenin afişi: eğri asılmış, alt kenarı yırtık. kind: 0 disko topu, 1 konser, 2 plak.
        public static void TornPoster(MeshKit k, System.Random dice, float x, float y, float w, float tilt, int kind)
        {
            float h = w * 1.42f; const float z = -.0150f;
            var (paper, disc, band) = kind switch { 0 => (Pal.Purple, Pal.Pink, Pal.Yellow), 1 => (Pal.Orange, Pal.RedDark, Pal.Cream), _ => (Pal.Teal, Pal.Black, Pal.Cream) };
            k.Push(V(x, y, 0), Quaternion.Euler(0, 0, tilt));
            Vector2[] Sheet(float s)
            {
                const int teeth = 7; var o = new Vector2[teeth + 4];
                for (int i = 0; i <= teeth; i++) o[i] = P(Lerp(-w / 2, w / 2, i / (float)teeth) * s, -h / 2 * s + (i % 2 == 0 ? .02f : .07f) + .05f * i / teeth);
                o[teeth + 1] = P(w / 2 * s, h / 2 * s - .09f); o[teeth + 2] = P(w / 2 * s - .11f, h / 2 * s); o[teeth + 3] = P(-w / 2 * s, h / 2 * s); // sağ üst köşesi kopuk
                return o;
            }
            WallFlatPoly(k, 0, 0, Sheet(1.07f), z, Pal.Cream);
            WallFlatPoly(k, 0, 0, Sheet(1), z - .0006f, paper);
            WallFlatPoly(k, -w * .02f, h * .14f, MeshKit.Circle(w * .27f, 18), z - .0012f, disc);
            WallFlatPoly(k, -w * .02f, h * .14f, MeshKit.Circle(w * (kind == 0 ? .17f : .09f), 14), z - .0018f, kind == 1 ? Pal.Orange : kind == 0 ? Pal.White : Pal.Pink);
            WallFlatPoly(k, 0, -h * .17f, WallRect(w * .74f, h * .085f), z - .0012f, band);
            WallFlatPoly(k, -w * .06f, -h * .28f, WallRect(w * .5f, h * .04f), z - .0012f, band);
            k.Pop();
        }

        /// Pas tutmuş çelik kiriş, z'si duvardan .03 çıkar. Dikey ya da yatay.
        public static void RustyBeam(MeshKit k, System.Random dice, Vector2 a, Vector2 b)
        {
            bool up = Abs(b.y - a.y) > Abs(b.x - a.x); float l = (b - a).magnitude; var c = (a + b) / 2;
            Vector3 Size(float across, float deep) => up ? V(across, l, deep) : V(l, across, deep);
            k.Box(V(c.x, c.y, -.008f), Size(.17f, .024f), Pal.LeatherDark, .003f);
            foreach (int e in new[] { -1, 1 }) k.Box(up ? V(c.x + e * .078f, c.y, -.015f) : V(c.x, c.y + e * .078f, -.015f), Size(.03f, .032f), Pal.SlabBrown, .004f);
            for (int i = 0, n = Max(2, RoundToInt(l / .7f)); i < n; i++)
            {
                var p = Vector2.Lerp(a, b, (i + .25f + (float)dice.NextDouble() * .5f) / n);
                WallFlatPoly(k, p.x, p.y, up ? WallBlob(.055f, .16f, 9, dice, .3f) : WallBlob(.16f, .055f, 9, dice, .3f), -.0212f, dice.Next(2) == 0 ? Pal.Brick : Pal.BrickDark);
                WallFlatPoly(k, p.x + (up ? .035f : .2f), p.y + (up ? .2f : .03f), MeshKit.Circle(.012f, 6), -.0216f, Pal.Iron);
            }
        }

        /// Otelin eski duvar kâğıdı: bordo üstüne sıra sıra yaldızlı baklava.
        public static void WallPaper(MeshKit k, float x0, float x1, float y0, float y1, float z)
        {
            WallFlatPoly(k, (x0 + x1) / 2, (y0 + y1) / 2, WallRect(x1 - x0, y1 - y0), z, Pal.WallRed);
            int across = Max(1, RoundToInt((x1 - x0) / .34f)), rows = Max(1, RoundToInt((y1 - y0) / .27f));
            float sx = (x1 - x0) / across, sy = (y1 - y0) / rows;
            Vector2[] Gem(float s) => new[] { P(0, -.088f * s), P(.062f * s, 0), P(0, .088f * s), P(-.062f * s, 0) };
            for (int r = 0; r < rows; r++)
                for (int i = 0; i < across; i++)
                {
                    float x = x0 + (i + (r % 2 == 0 ? .28f : .78f)) * sx, y = y0 + (r + .5f) * sy;
                    if (x > x1 - .05f) continue;
                    WallFlatPoly(k, x, y, Gem(1), z - .0004f, Pal.GoldDark); WallFlatPoly(k, x, y, Gem(.5f), z - .0008f, Pal.WallRed);
                }
        }

        /// Soyulan kâğıt: altından sıva görünür, kopan parça alt kenardan ters yüzüyle sarkar.
        public static void PaperTear(MeshKit k, System.Random dice, float x, float y, float rx, float ry, float z)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            var o = WallBlob(rx, ry, 26, dice, .18f);
            var edge = new Vector2[o.Length]; for (int i = 0; i < o.Length; i++) edge[i] = o[i] * 1.07f;
            WallFlatPoly(k, x, y, edge, z, Pal.Cream); WallFlatPoly(k, x, y, o, z - .0008f, Pal.PlasterDark);
            WallFlatPoly(k, x + R(-.04f, .04f), y + R(-.02f, .03f), WallBlob(rx * .62f, ry * .6f, 14, dice, .25f), z - .0014f, Pal.Plaster);
            // yırtığın alt kenarından aşağı katlanan tek parça: kâğıdın ters yüzü
            float w = rx * R(.6f, .8f), l = ry * R(.55f, .85f), px = x + R(-.2f, .2f) * rx, py = y - ry * .72f; const int n = 9;
            var flap = new Vector2[n + 1];
            for (int i = 0; i <= n; i++) { float a = PI * i / n; flap[i] = P(-Cos(a) * w * (i is 0 or n ? 1 : R(.9f, 1.02f)), -Sin(a) * l * R(.88f, 1.05f)); }
            WallFlatPoly(k, px, py, flap, z - .0030f, Pal.BeigeDark);
            WallFlatPoly(k, px, py - .008f, WallRect(w * 1.96f, .024f), z - .0036f, Pal.Cream);
        }

        /// Tavandan inen su: üstte dalgalı bir leke, altından uçları yuvarlak birkaç ince akıntı.
        public static void WaterRun(MeshKit k, System.Random dice, float x, float top, float low, float w, float z)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            const int n = 12; var o = new Vector2[n + 2]; float deep = Min(.34f, (top - low) * .4f);
            for (int i = 0; i < n; i++) { float t = i / (n - 1f); o[i] = P(Lerp(-w, w, t), -deep * Sin(PI * t) * R(.6f, 1) - .02f); }
            o[n] = P(w, 0); o[n + 1] = P(-w, 0);
            WallFlatPoly(k, x, top, o, z, Pal.WallVelvet);
            for (int i = 0, drips = 3 + dice.Next(2); i < drips; i++)
            {
                float at = x + Lerp(-w * .62f, w * .62f, i / (drips - 1f)) + R(-.02f, .02f), half = R(.012f, .028f), end = Lerp(low, top - deep, R(0, .6f)), l = top - .04f - end;
                WallFlatPoly(k, at, top - .04f - l / 2, new[] { P(half * 1.6f, l / 2), P(-half * 1.6f, l / 2), P(-half, 0), P(-half, -l / 2), P(-half * .5f, -l / 2 - half), P(half * .5f, -l / 2 - half), P(half, -l / 2), P(half, 0) }, z - .0004f, Pal.WallVelvet);
            }
        }

        /// Alt duvarın fayansı: bazıları düşmüş (harç görünür), bazıları çatlak ya da köşesi kırık.
        public static void BrokenTiles(MeshKit k, System.Random dice, float x0, float x1, float y0, float y1, float z)
        {
            WallFlatPoly(k, (x0 + x1) / 2, (y0 + y1) / 2, WallRect(x1 - x0, y1 - y0), z + .0014f, Pal.PlasterDark);
            const float gap = .012f; int rows = 3, across = Max(1, RoundToInt((x1 - x0) / ((y1 - y0) / rows)));
            float sx = (x1 - x0) / across, sy = (y1 - y0) / rows, w = sx - gap, h = sy - gap;
            int hole = dice.Next(across), wide = 0;
            for (int i = 0; i < across; i++)
            {
                if (i > hole + wide) { hole = i + 2 + dice.Next(4); wide = 1 + dice.Next(3); } // yan yana düşenler: delikler öbek öbek
                for (int r = 0; r < rows; r++)
                {
                    float x = x0 + (i + .5f) * sx, y = y0 + (r + .5f) * sy; var c = r == rows - 1 ? Pal.BottleGreen : dice.Next(5) == 0 ? Pal.BeigeDark : Pal.Beige; // üstte yeşil sıra
                    bool gone = i >= hole && i <= hole + wide && dice.Next(4) != 0;
                    if (gone)
                    {
                        if (dice.Next(2) == 0) WallFlatPoly(k, x - w * .22f, y - h * .2f, new[] { P(-w * .28f, -h * .3f), P(w * .3f, -h * .3f), P(w * .05f, h * .02f), P(-w * .28f, h * .22f) }, z, c); // yerinde kalan kırık
                        continue;
                    }
                    bool chipped = dice.Next(7) == 0;
                    WallFlatPoly(k, x, y, chipped ? new[] { P(-w / 2, -h / 2), P(w / 2, -h / 2), P(w / 2, h * .1f), P(w * .2f, h * .2f), P(w * .08f, h / 2), P(-w / 2, h / 2) } : WallRect(w, h), z, c);
                    if (dice.Next(9) == 0) WallRibbon(k, new[] { P(x - w * .42f, y + h * .34f), P(x - w * .06f, y + h * .06f), P(x + w * .1f, y - h * .14f), P(x + w * .4f, y - h * .4f) }, new[] { .012f, .008f, .007f, .004f }, Pal.SlabBrown, z - .0006f);
                }
            }
        }

        /// Halının yırtığından görünen eski zemin: kumarhanede damalı fayans, kulüpte çatlak beton.
        public static void OldFloorPatch(MeshKit k, Vector2 p, float r, System.Random dice, bool tiles)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            Vector2[] At(Vector2[] o) { for (int i = 0; i < o.Length; i++) o[i] += p; return o; }
            k.Slab(At(WallBlob(r * 1.5f, r * .98f, 22, dice, .24f)), 0, .0030f, tiles ? Pal.LeatherDark : Pal.Charcoal, .001f);
            if (!tiles)
            {
                k.Slab(At(WallBlob(r * 1.28f, r * .8f, 18, dice, .2f)), .0030f, .0040f, Pal.DarkGray, .0004f);
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 2.1f + R(0, 1), l = r * R(.5f, .8f);
                    k.Push(V(p.x + Cos(a) * l * .45f, .0043f, p.y + Sin(a) * l * .4f), -a * Rad2Deg + R(-15, 15)); k.Box(Vector3.zero, V(l, .0006f, .018f), Pal.Black, .0002f); k.Pop();
                }
                return;
            }
            const float s = .26f; float turn = R(-6, 6);
            for (int x = -2; x <= 2; x++)
                for (int y = -1; y <= 1; y++)
                {
                    if (Square(x * s / (r * 1.3f)) + Square(y * s / (r * .85f)) > .85f || dice.Next(6) == 0) continue; // düşen fayans
                    var q = Quaternion.Euler(0, turn, 0) * V(x * s, 0, y * s); bool loose = dice.Next(5) == 0;
                    k.Push(V(p.x + q.x, loose ? .0050f : .0041f, p.y + q.z), turn + (loose ? R(8, 22) : 0));
                    k.Box(Vector3.zero, V(s - .016f, .0016f, (s - .016f) * (dice.Next(6) == 0 ? .6f : 1)), (x + y & 1) == 0 ? Pal.Cream : Pal.Charcoal, .0004f); k.Pop();
                }
        }
        static float Square(float v) => v * v;
    }
}
