using Casino.Tycoon;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Casino
{
    /// Salonun hangi tadilatları bitti? Yalnız House Edge'de vardır; eski modlarda null'dur ve salon eskisi gibi çizilir.
    public class HallState
    {
        public bool walls, floor, power, water, paint;
        /// Kulübün sokağa bakan yüzü yenilendi mi (RoomDefs.FrontOf)?
        public bool front;
        /// Yeni yapılmış yer (alınan odalar): boyası solmamış, duvarı akmamış.
        public bool fresh;
        /// Bugün onarılan duvar (#962): delikler macunlanmış, daha bitmemiş.
        public bool patched;
        /// Bugün boyanan duvar: ilk kat duvarın yarısına bu renkte sürülmüş. Boya işi yoksa null.
        public Pal? roller;

        public static HallState Of(LayoutData l)
        {
            if (!GameMode.HouseEdge) return null;
            bool Has(RenovationKind k) => l.works.Contains(k.ToString());
            bool Half(RenovationKind k) => Has(k) && Renovation.Half(k); // yarım iş, ertesi sabaha kadar bitmemiş sayılır
            return new HallState { patched = Half(RenovationKind.Walls), roller = Half(RenovationKind.Paint) ? Palette.RoomWalls[l.room.wall] : null, walls = Has(RenovationKind.Walls) && !Half(RenovationKind.Walls), floor = Has(RenovationKind.Floor), power = Has(RenovationKind.Electricity), water = Has(RenovationKind.Water), paint = Has(RenovationKind.Paint) && !Half(RenovationKind.Paint), front = l.works.Contains(nameof(RoomKind.Front)) };
        }
        /// Odaların dış duvarı da binayla birlikte onarılır ve boyanır.
        public HallState ForRooms => new() { walls = walls, floor = true, power = true, water = true, paint = paint, fresh = true, patched = patched, roller = roller };

        /// Salonun yeniden çizilmesi gerekiyor mu, bununla anlaşılır.
        public string Key => $"{walls}{floor}{power}{water}{paint}{front}{patched}{roller}";
    }

    /// Tadilat bekleyen salon ve tadilattan çıkan hâli. Her tadilatın kendi izi vardır, hangi sırayla alınırsa alınsın yalnız o iz kaybolur:
    /// duvarda delik ve çatlak, zeminde kırık tahta ve leke, boyada soyulma ve akıntı, tavana yakın sarkık kablo ve damlatan boru.
    public static class WornParts
    {
        const float T = RoomView.T, H = World.WallH;
        static Vector3 V(float x, float y, float z) => new(x, y, z);

        // ---------- duvar: kahvehanenin arka odası ----------
        public static void BackRoomWall(MeshKit k, int seed, float x0, float x1, Pal paint, Pal wood, bool end0, bool end1, HallState s)
        {
            const float rail = 1.12f;
            float l = x1 - x0, c = (x0 + x1) / 2, a = x0 - (end0 ? T : 0), b = x1 + (end1 ? T : 0);
            k.Box(V((a + b) / 2, H / 2, T / 2 + .01f), V(b - a, H, T - .02f), Pal.BrickDark, .012f);
            k.Box(V((a + b) / 2, H + .02f, T / 2), V(b - a + .02f, .05f, T + .03f), s.walls ? Pal.Cream : Pal.PlasterDark, .01f);
            k.Box(V(c, (H + rail) / 2, .005f), V(l, H - rail, .02f), s.paint ? paint : Pal.Plaster, .002f);

            if (s.walls) Panels(k, x0, x1, rail, wood, s.paint ? Lighter(wood) : paint);
            else
            {
                k.Box(V(c, rail / 2, .001f), V(l, rail, .026f), paint, .003f);
                k.Box(V(c, rail, -.014f), V(l, .035f, .016f), wood, .004f);
                k.Box(V(c, .06f, -.018f), V(l, .12f, .04f), wood, .008f);
            }
            if (s.paint) k.Box(V(c, H - .07f, -.012f), V(l, .06f, .03f), Pal.Cream, .008f);

            BackRoomDamage(k, seed, x0, x1, rail, paint, s);
        }

        /// Onarılan duvarın alt yarısı: lambri.
        static void Panels(MeshKit k, float x0, float x1, float top, Pal wood, Pal inset)
        {
            float l = x1 - x0, c = (x0 + x1) / 2;
            k.Box(V(c, top / 2, 0), V(l, top, .03f), wood, .003f);
            k.Box(V(c, top, -.025f), V(l, .05f, .07f), wood, .014f);
            k.Box(V(c, .08f, -.022f), V(l, .16f, .05f), wood, .012f);
            int n = Max(1, RoundToInt(l / .62f));
            for (int i = 0; i < n; i++) k.Box(V(x0 + (i + .5f) * l / n, (top + .1f) / 2, -.018f), V(l / n - .13f, top - .36f, .016f), inset, .006f);
        }
        static Pal Lighter(Pal wood) => wood switch { Pal.WoodDark => Pal.WoodMid, Pal.WoodMid => Pal.WoodLight, Pal.WoodBlack => Pal.WoodDark, Pal.WoodRed => Pal.WoodMid, _ => wood };

        // ---------- duvar: kumarhane, otelin bodrumu ----------
        /// Duvar ve boya bitince RoomView.Run'ın yaldızlı duvarı görünür; burası ondan önceki hâlidir (#961):
        /// boya gelene kadar soyulan duvar kâğıdı ve su izi, duvar onarılana kadar kırık fayans, tuğla ve çatlak.
        public static void CasinoWall(MeshKit k, int seed, float x0, float x1, Pal wall, Pal wood, bool end0, bool end1, HallState s)
        {
            const float rail = .82f;
            float l = x1 - x0, c = (x0 + x1) / 2, a = x0 - (end0 ? T : 0), b = x1 + (end1 ? T : 0);
            bool tiled = !s.walls && !s.fresh, papered = !s.paint && s.roller == null && !s.fresh;
            Pal trim = s.paint ? Pal.Gold : Pal.GoldDark;
            k.Box(V((a + b) / 2, H / 2, T / 2 + .01f), V(b - a, H, T - .02f), Pal.Beige, .012f);
            k.Box(V((a + b) / 2, H + .03f, T / 2), V(b - a + .04f, .08f, T + .06f), s.walls ? Pal.Cream : Pal.PlasterDark, .015f);
            k.Box(V(c, (H + .8f) / 2, .005f), V(l, H - .8f, .02f), s.paint ? wall : Pal.Plaster, .002f);
            k.Box(V(c, H - .06f, -.012f), V(l, .07f, .04f), trim, .01f);
            k.Box(V(c, .4f, tiled ? .012f : 0), V(l, .8f, .04f), tiled ? Pal.PlasterDark : wood, .004f);
            k.Box(V(c, rail, -.02f), V(l, .05f, .07f), trim, .014f);
            k.Box(V(c, .07f, -.02f), V(l, .14f, .05f), Pal.WoodBlack, .012f);

            var dice = new System.Random(seed * 31 + 9);
            float R(float p, float q) => p + (float)dice.NextDouble() * (q - p);
            if (papered) Shapes.WallPaper(k, x0, x1, rail, H - .09f, -.0054f);
            if (tiled) Shapes.BrokenTiles(k, dice, x0, x1, .14f, rail - .02f, -.0104f);
            else
            {
                int n = Max(1, RoundToInt(l / .85f));
                for (int i = 0; i < n; i++)
                {
                    float x = x0 + (i + .5f) * l / n;
                    k.Box(V(x, .47f, -.024f), V(l / n - .14f, .5f, .016f), s.paint ? Pal.GoldDark : Pal.WoodBlack, .004f);
                    k.Box(V(x, .47f, -.03f), V(l / n - .17f, .47f, .018f), wood == Pal.WoodDark ? Pal.WoodMid : wood, .006f);
                }
            }
            if (l < .3f) return;

            if (papered)
            {
                int runs = Max(1, RoundToInt(l / 1.7f)), tears = Max(1, RoundToInt(l / 3.4f));
                for (int i = 0; i < runs; i++) Shapes.WaterRun(k, dice, Inside(x0 + (i + R(.15f, .85f)) * l / runs, .25f, x0, x1), H - .1f, R(rail + .45f, H - .75f), R(.22f, .42f), -.0066f);
                for (int i = 0; i < tears; i++)
                {
                    float rx = Min(R(.42f, .66f), l * .3f), ry = R(.26f, .38f);
                    Shapes.PaperTear(k, dice, Inside(x0 + (i + R(.2f, .8f)) * l / tears, rx * 1.15f, x0, x1), R(rail + .75f, H - .6f), rx, ry, -.0080f);
                }
            }
            Mended(k, seed, x0, x1, rail, s);
            if (s.walls || s.patched) return;
            var face = s.paint ? wall : papered ? Pal.WallRed : Pal.Plaster;
            int holes = Max(1, RoundToInt(l / 4.2f));
            for (int i = 0; i < holes; i++)
                Shapes.WallBrick(k, dice, x0 + (i + R(.2f, .8f)) * l / holes, R(rail + .5f, H - .5f), R(.42f, .66f), R(.28f, .42f), x0 + .07f, x1 - .07f, rail + .1f, H - .15f, face, -.0110f, -Shapes.WallRelief);
            if (s.fresh) return;
            int cracks = Max(1, RoundToInt(l / 3.2f));
            for (int i = 0; i < cracks; i++) Shapes.WallCrack(k, dice, x0 + (i + R(.2f, .8f)) * l / cracks, H - .1f, rail + .1f, x0, x1, face, -.0125f, -.0132f, R(.8f, 1.05f));
        }
        static float Inside(float x, float half, float x0, float x1) => x1 - x0 <= half * 2 + .1f ? (x0 + x1) / 2 : Clamp(x, x0 + half + .05f, x1 - half - .05f);

        // ---------- duvar: kulüp, eski depo ----------
        /// Badanası dökülmüş tuğla, paslı kiriş ve üst üste yapıştırılmış eski afişler (#961). Düz yüzeyi ClubShell kurar.
        /// Boya nemi ve afişi, duvar tadilatı tuğlayı, kirişi ve çatlağı kaldırır.
        internal static void ClubDamage(MeshKit k, int seed, float x0, float x1, float rail, Pal paint, HallState s)
        {
            float l = x1 - x0; if (l < .3f) return;
            var dice = new System.Random(seed * 31 + 9);
            float R(float p, float q) => p + (float)dice.NextDouble() * (q - p);
            var face = s.paint ? paint : Pal.Plaster; float up0 = rail + .05f, up1 = H - .05f, mid = (up0 + up1) / 2;

            if (!s.walls && !s.patched)
            {
                int fields = Max(1, RoundToInt(l / (s.fresh ? 5f : 2.9f)));
                for (int i = 0; i < fields; i++)
                {
                    float rx = Min((s.fresh ? .5f : 1) * R(1.1f, 1.5f), l * .42f), ry = (s.fresh ? .5f : 1) * R(.62f, .88f);
                    Shapes.WallBrickField(k, dice, Inside(x0 + (i + R(.25f, .75f)) * l / fields, rx * 1.1f, x0, x1), Clamp(mid + R(-.25f, .25f), up0 + ry * 1.1f, up1 - ry * 1.1f), rx, ry, s.paint ? Shapes.WallTones(paint).light : Pal.Cream, -.0064f);
                }
            }
            Mended(k, seed, x0, x1, rail, s);
            if (s.fresh) return;
            if (!s.paint && s.roller == null)
            {
                for (int i = 0, n = Max(1, RoundToInt(l / 2.2f)); i < n; i++)
                    Shapes.WallDamp(k, dice, x0 + (i + R(.1f, .9f)) * l / n, H - R(.3f, .5f), R(.2f, .42f), R(.2f, .34f), x0 + .08f, x1 - .08f, up0, up1, Pal.Plaster, -.0092f, -.0110f);
                for (int i = 0, n = RoundToInt(l / 4.5f); i < n; i++) // yan yana iki üç afiş
                {
                    int bays = Max(1, RoundToInt(l / 2.5f)); float at = x0 + (Min(bays - 1, (int)((i + R(.2f, .8f)) * bays / n)) + .5f) * l / bays; /* iki kirişin arasında */ int first = dice.Next(3), many = l > 2 ? 2 + dice.Next(2) : 1;
                    for (int j = 0; j < many; j++) Shapes.TornPoster(k, dice, at + (j - (many - 1) / 2f) * .56f, mid + R(-.12f, .16f), R(.42f, .5f), R(-7, 7), (first + j) % 3);
                }
            }
            if (s.walls) return;
            if (!s.patched) for (int i = 0, n = Max(1, RoundToInt(l / 5)); i < n; i++) Shapes.WallCrack(k, dice, x0 + (i + R(.2f, .8f)) * l / n, H - .1f, up0 + .1f, x0, x1, face, -.0112f, -.0118f, .9f);
            int ribs = Max(1, RoundToInt(l / 2.5f));
            for (int i = 0; i <= ribs; i++) { float x = Clamp(x0 + i * l / ribs, x0 + .09f, x1 - .09f); Shapes.RustyBeam(k, dice, new Vector2(x, rail + .03f), new Vector2(x, H - .02f)); }
            Shapes.RustyBeam(k, dice, new Vector2(x0, H - .1f), new Vector2(x1, H - .1f));
        }

        // ---------- izler ----------
        /// 1. mekânın yıpranmış duvarı (#953): beş hasar resimdeki gibi kurulur, renkler duvarın rengine uyar.
        static void BackRoomDamage(MeshKit k, int seed, float x0, float x1, float rail, Pal paint, HallState s)
        {
            float l = x1 - x0; if (l < .3f) return;
            var dice = new System.Random(seed * 31 + 9);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);

            // Oyuncunun parça parça boyadığı yerler: o parçanın rengi hasara da geçer.
            var strip = new System.Collections.Generic.List<(float a, float b, Pal c)>();
            float stripY0 = 0, stripY1 = -1;
            var data = World.I ? World.I.data : null;
            if (data != null && data.paints != null && data.paints.Count > 0 && Decor.PaintShows(data))
            {
                bool lowerRoom = data.room.look == 1 && !data.works.Contains(nameof(RenovationKind.Paint)) && !data.works.Contains(nameof(RenovationKind.Walls));
                stripY0 = lowerRoom ? .12f : .84f; stripY1 = lowerRoom ? 1.1f : H - .02f;
                int wall = seed % 10;
                foreach (var spot in Decor.Walls(data))
                    if (spot.room == "" && spot.wall == wall && data.paints.Exists(p => p.room == spot.room && p.wall == wall && p.i == spot.i))
                        strip.Add((spot.u - spot.width / 2f, spot.u + spot.width / 2f, Decor.WallAt(data, spot)));
            }
            Pal Surface(float px, float py)
            {
                if (strip.Count > 0 && py >= stripY0 && py <= stripY1)
                    foreach (var sp in strip) if (px >= sp.a && px <= sp.b) return sp.c;
                return py < rail ? paint : s.paint ? paint : Pal.Plaster;
            }
            float winX = seed == 0 ? Clamp((x0 + x1) / 2f + l * .2f, x0 + .8f, x1 - .8f) : -99f;
            bool NearWindow(float px, float py) => seed == 0 && Abs(px - winX) < .64f && py > 1.98f && py < 2.72f;
            float up0 = rail + .06f, up1 = H - .08f, lo0 = .14f, lo1 = rail - .08f;
            float zMax = -Shapes.WallRelief;

            // 1) Borudan ve tavandan sızan nem (boya tadilatı temizler)
            if (!s.paint && s.roller == null && !s.fresh)
            {
                int n = Max(2, RoundToInt(l / 1.45f));
                for (int i = 0; i < n; i++)
                {
                    float cx = x0 + (i + R(.2f, .8f)) * l / n;
                    if (NearWindow(cx, H - .55f)) cx = Clamp(cx + (cx < winX ? -.72f : .72f), x0 + .35f, x1 - .35f);
                    float cy = R(rail + .32f, H - .4f);
                    float rx = R(.16f, .36f), ry = R(.18f, .42f);
                    Shapes.WallDamp(k, dice, cx, cy, rx, ry, x0 + .1f, x1 - .1f, rail + .1f, H - .12f, Pal.Plaster, -.0062f, -.0080f);
                    if (dice.Next(3) != 0)
                        Shapes.WallDamp(k, dice, cx + R(-.3f, .3f), cy + R(-.44f, .28f), rx * R(.35f, .58f), ry * R(.35f, .58f),
                            x0 + .1f, x1 - .1f, rail + .1f, H - .12f, Pal.Plaster, -.0058f, -.0074f);
                }
                if (seed % 10 == 1)
                    foreach (float t in new[] { .2f, .5f, .8f })
                    {
                        float px = Lerp(x0, x1, t);
                        Shapes.WallDamp(k, dice, px, H - .52f, R(.11f, .2f), R(.34f, .58f), x0 + .1f, x1 - .1f, rail + .1f, H - .1f, Pal.Plaster, -.0064f, -.0084f);
                        if (dice.Next(2) == 0)
                            Shapes.WallDamp(k, dice, px + R(-.12f, .12f), rail + R(.35f, .65f), R(.07f, .15f), R(.12f, .24f),
                                x0 + .1f, x1 - .1f, rail + .1f, H - .1f, Pal.Plaster, -.0060f, -.0078f);
                    }
            }

            // 2) Kat kat soyulan boya (boya tadilatı temizler, duvar tadilatı da lambri yapar)
            if (!s.paint && s.roller == null && !s.walls && !s.patched && !s.fresh)
            {
                float py0 = .12f, py1 = rail - .04f;
                int big = Max(1, RoundToInt(l / 3.4f));
                for (int i = 0; i < big; i++)
                {
                    float cx = x0 + (i + R(.15f, .85f)) * l / big, cy = R(py0 + .28f, py1 - .22f);
                    Shapes.WallPeeling(k, dice, cx, cy, R(.3f, .5f), R(.18f, .32f), x0 + .08f, x1 - .08f, py0, py1, Surface(cx, cy), -.0133f, -.0162f);
                }
                int mid = Max(2, RoundToInt(l / 1.7f));
                for (int i = 0; i < mid; i++)
                {
                    float cx = x0 + (i + R(.1f, .9f)) * l / mid, cy = R(py0 + .14f, py1 - .14f);
                    Shapes.WallPeeling(k, dice, cx, cy, R(.14f, .27f), R(.09f, .19f), x0 + .08f, x1 - .08f, py0, py1, Surface(cx, cy), -.0133f, -.0162f);
                }
                int chips = Max(3, RoundToInt(l / .75f));
                for (int i = 0; i < chips; i++)
                {
                    float cx = x0 + (i + R(.05f, .95f)) * l / chips, cy = R(py0 + .08f, py1 - .08f);
                    Shapes.WallChips(k, dice, cx, cy, R(.08f, .2f), R(.05f, .13f), 2 + dice.Next(3), x0 + .06f, x1 - .06f, py0, py1, Surface(cx, cy), -.0136f, -.0170f);
                }
            }

            Mended(k, seed, x0, x1, rail, s);
            // Duvarcılık tadilatı çatlakları ve tuğlaları kapatır (boya onları kapatmaz).
            if (s.walls || s.patched) return;

            // 3) Sıvanın altından görünen tuğla
            float ub0 = rail + .14f, ub1 = H - .15f;
            int nUp = Max(1, RoundToInt(l / 2.7f));
            for (int i = 0; i < nUp; i++)
            {
                float cx = x0 + (i + R(.18f, .82f)) * l / nUp, cy = R(ub0 + .22f, ub1 - .22f);
                if (NearWindow(cx, cy))
                {
                    float alt = cx < winX ? winX - .72f : winX + .72f;
                    if (alt > x0 + .35f && alt < x1 - .35f) cx = alt; else continue;
                }
                float rx = R(.25f, .43f), ry = R(.17f, .29f);
                Pal surf = Surface(cx, cy);
                Shapes.WallBrick(k, dice, cx, cy, rx, ry, x0 + .07f, x1 - .07f, ub0, ub1, surf, -.0062f, zMax);
                if (dice.Next(3) != 0)
                    Shapes.WallCrack(k, dice, cx + R(-rx * .5f, rx * .5f), cy - ry * .88f, up0, x0, x1, surf, -.0084f, -.0090f, .52f);
            }
            int nLow = Max(0, RoundToInt(l / 4.2f));
            for (int i = 0; i < nLow; i++)
            {
                float cx = x0 + (i + R(.18f, .82f)) * l / Max(1, nLow), cy = R(.34f, .58f);
                float rx = R(.2f, .34f), ry = R(.13f, .2f);
                Pal surf = Surface(cx, cy);
                Shapes.WallBrick(k, dice, cx, cy, rx, ry, x0 + .07f, x1 - .07f, .15f, rail - .07f, surf, -.0130f, -.0173f);
                if (dice.Next(2) == 0)
                    Shapes.WallCrack(k, dice, cx + R(-rx * .45f, rx * .45f), cy - ry * .82f, .16f, x0, x1, surf, -.0164f, -.0171f, .42f);
            }
            if (s.fresh) return;

            // 4) Kalından inceye giden çatlaklar
            int nCrack = Max(1, RoundToInt(l / 2.5f));
            for (int i = 0; i < nCrack; i++)
            {
                float cx = x0 + (i + R(.15f, .85f)) * l / nCrack;
                if (seed == 0 && Abs(cx - winX) < .62f)
                {
                    float alt = winX + (cx <= winX ? -.68f : .68f);
                    if (alt > x0 + .2f && alt < x1 - .2f) cx = alt;
                }
                Shapes.WallCrack(k, dice, cx, H - .085f, up0, x0, x1, Surface(cx, H - .4f), -.0085f, -.0092f, R(.85f, 1.15f));
            }
            int nLowCrack = Max(1, RoundToInt(l / 4.4f));
            for (int i = 0; i < nLowCrack; i++)
            {
                float cx = x0 + (i + R(.2f, .8f)) * l / nLowCrack, cy = R(.62f, lo1 - .06f);
                Shapes.WallCrack(k, dice, cx, cy, lo0, x0, x1, Surface(cx, cy), -.0166f, -.0172f, R(.45f, .65f));
            }
        }

        /// Yarım iş (#962): duvarın bir yarısında rulonun ilk katı, kapatılmış deliklerin üstünde macun.
        static void Mended(MeshKit k, int seed, float x0, float x1, float rail, HallState s)
        {
            float l = x1 - x0; if (l < .3f) return;
            var dice = new System.Random(seed * 47 + 3);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            if (s.roller is { } colour)
                for (float x = x0; x < x0 + l * .5f; x += .24f)
                {
                    float w = Min(.25f, x1 - x), low = rail + R(.06f, .3f), top = H - R(.12f, .3f);
                    k.Box(V(x + w / 2, (low + top) / 2, -.0055f), V(w, top - low, .003f), colour, .001f);
                }
            if (!s.patched) return;
            int n = Max(2, RoundToInt(l / .95f));
            for (int i = 0; i < n; i++)
            {
                float x = x0 + l * (i + R(.25f, .75f)) / n, y = R(rail + .3f, H - .4f), r = Min(R(.13f, .26f), (l - .1f) / 3.2f);
                x = Clamp(x, x0 + r * 1.6f, x1 - r * 1.6f);
                Patch(k, x, y, r, -.0075f, Pal.PlasterDark, dice);
                Patch(k, x + r * .1f, y + r * .08f, r * .74f, -.0095f, Pal.White, dice);
            }
        }

        /// Duvarda kenarı girintili leke. z: yüzünün derinliği.
        static void Patch(MeshKit k, float x, float y, float r, float z, Pal colour, System.Random dice)
        {
            float turn = (float)dice.NextDouble() * 6;
            var o = new Vector2[18];
            for (int i = 0; i < o.Length; i++)
            {
                float a = i * 2 * PI / o.Length, q = r * (1 + .22f * Sin(a * 3 + turn) + .14f * Sin(a * 5 + turn * 2));
                o[i] = new Vector2(Cos(a) * q * 1.25f, Sin(a) * q * .8f);
            }
            k.Push(V(x, y, z), Quaternion.Euler(-90, 0, 0));
            k.Slab(o, -.004f, 0, colour, .001f);
            k.Pop();
        }

        // ---------- tesisat ----------
        /// Doğu duvarının üstündeki boru. Eskisi paslı, yamalı ve damlatır; yenisi arka odada açıktan geçer, öbür mekânlarda duvarın içindedir.
        public static void Pipes(MeshKit k, float x0, float x1, bool done, bool backRoom)
        {
            float y = H - .32f;
            if (done && !backRoom) return;
            if (done)
            {
                foreach (float up in new[] { 0f, .11f })
                {
                    k.Rod(V(x0, y - up, -.07f), V(x1, y - up, -.07f), .03f, up == 0 ? Pal.GoldDark : Pal.Steel, 10);
                    for (float x = x0 + .7f; x < x1; x += 1.7f) k.Box(V(x, y - up, -.035f), V(.05f, .1f, .07f), Pal.SteelDark, .006f);
                }
                float at = x0 + .55f; // vana
                k.Push(V(at, y, -.15f), Quaternion.Euler(-90, 0, 0));
                k.Lathe(new[] { new Vector2(.06f, 0), new(.095f, .012f), new(.095f, .03f), new(.06f, .04f), new(.06f, 0) }, 20, Pal.Red);
                for (int i = 0; i < 2; i++) { k.Push(V(0, .02f, 0), i * 90); k.Box(Vector3.zero, V(.15f, .016f, .02f), Pal.Red, .004f); k.Pop(); }
                k.Pop();
                k.Rod(V(at, y, -.07f), V(at, y, -.15f), .018f, Pal.SteelDark, 8);
                return;
            }
            k.Rod(V(x0, y, -.07f), V(x1, y, -.07f), .035f, Pal.Iron, 10);
            for (float x = x0 + .7f; x < x1; x += 1.7f) k.Box(V(x, y, -.035f), V(.05f, .11f, .07f), Pal.Zinc, .006f);
            for (int i = 0; i < 3; i++)
            {
                float x = Lerp(x0, x1, .2f + i * .3f);
                k.Rod(V(x - .11f, y, -.07f), V(x + .11f, y, -.07f), .052f, i == 1 ? Pal.PlasterDark : Pal.Brick, 10); // pas ve sarılmış bez
                k.Box(V(x, y - .45f, -.0095f), V(.05f, .9f, .005f), Pal.SlabBrown, .002f); // duvarda kurumuş akıntı
                k.Box(V(x + .07f, y - .28f, -.0092f), V(.03f, .56f, .005f), Pal.SlabBrown, .002f);
                k.Ellipsoid(V(x, y - .075f, -.07f), V(.016f, .026f, .016f), Pal.MirrorBlue, 10, 8);
            }
        }

        /// Kuzey duvarının üstündeki kablo. Eskisi porselenlerden sarkar, ucu açıkta; yenisi düz borudan sigorta kutusuna iner.
        public static void Wires(MeshKit k, float x0, float x1, bool done, bool backRoom)
        {
            if (done && !backRoom) return;
            float y = H - .13f;
            if (done)
            {
                float box = x1 - .5f;
                k.Rod(V(x0, y, -.03f), V(box, y, -.03f), .02f, Pal.Zinc, 8);
                for (float x = x0 + .9f; x < box - .3f; x += 1.8f) k.Box(V(x, y, -.03f), V(.12f, .1f, .06f), Pal.Zinc, .012f);
                k.Rod(V(box, y, -.03f), V(box, y - .3f, -.03f), .02f, Pal.Zinc, 8);
                k.Box(V(box, y - .5f, -.05f), V(.42f, .5f, .1f), Pal.LightGray, .015f);
                k.Box(V(box, y - .5f, -.103f), V(.34f, .42f, .01f), Pal.Steel, .004f);
                for (int i = 0; i < 4; i++) k.Box(V(box - .1f + i * .067f, y - .46f, -.112f), V(.035f, .1f, .014f), Pal.Charcoal, .004f);
                var s = k.S;
                k.S = Sub.Glow;
                k.Box(V(box, y - .62f, -.11f), V(.05f, .035f, .012f), Pal.GlowGreen, .004f);
                k.S = s;
                return;
            }
            int n = Max(2, RoundToInt((x1 - x0) / 1.5f));
            float step = (x1 - x0 - .4f) / n;
            for (int i = 0; i <= n; i++)
            {
                float x = x0 + .2f + i * step;
                k.Cylinder(V(x, y - .04f, -.045f), .03f, .07f, Pal.White, 10);
                if (i == n) break;
                foreach (float sag in new[] { .16f, .24f })
                {
                    if (i == n - 1 && sag > .2f) continue; // ikinci kablo burada kopuk
                    var p = new Vector3[9];
                    for (int j = 0; j < p.Length; j++) { float t = j / 8f; p[j] = V(x + t * step, y - sag * 4 * t * (1 - t), -.05f - sag * .1f); }
                    k.Tube(p, .016f, Pal.Black, 6);
                }
            }
            float end = x0 + .2f + (n - 1) * step;
            k.Tube(new[] { V(end, y, -.06f), V(end + .1f, y - .2f, -.08f), V(end + .06f, y - .42f, -.09f), V(end + .14f, y - .62f, -.1f) }, .016f, Pal.Black, 6);
            k.Tube(new[] { V(end + .14f, y - .62f, -.1f), V(end + .19f, y - .7f, -.11f) }, .012f, Pal.GoldDark, 6);
        }

        // ---------- zemin ----------
        /// Zemin yenilenene kadar: lekeler, kırılmış ve başka tahtayla kapatılmış yerler. Hepsi halının altında kalacak kadar incedir.
        public static void Floor(Transform root, Rect hall, bool boards)
        {
            var g = new GameObject("WornFloor");
            g.transform.SetParent(root, false);
            var dice = new System.Random(23);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            float area = hall.width * hall.height;
            Vector2 Spot(int i, int n) // salona dağılsın, üst üste gelmesin
            {
                int across = Max(1, CeilToInt(Sqrt(n * hall.width / hall.height))), down = CeilToInt(n / (float)across);
                return new Vector2(hall.xMin + (i % across + R(.2f, .8f)) * hall.width / across, hall.yMin + (i / across + R(.2f, .8f)) * hall.height / down);
            }

            var k = new MeshKit();
            int spots = Max(5, RoundToInt(area / 8));
            for (int i = 0; i < spots; i++)
            {
                var p = Spot(i, spots);
                float w = R(.7f, 1.2f);
                p.x = Clamp(p.x, hall.xMin + w, hall.xMax - w);
                p.y = Clamp(p.y, hall.yMin + .6f, hall.yMax - .6f);
                if (boards) Shapes.BrokenFloor(k, p, w, dice, hall); else Shapes.OldFloorPatch(k, p, w * .5f, dice, World.I && World.I.data?.room?.look == CasinoVenue.Look);
            }
            if (boards)
            {
                Shapes.FloorDebris(k, new Vector2(hall.xMin + .52f, hall.yMax - .35f), .42f, 8, hall, new System.Random(41));
                Shapes.FloorDebris(k, new Vector2(hall.xMax - .55f, hall.yMax - .4f), .4f, 7, hall, new System.Random(42));
                Shapes.FloorDebris(k, new Vector2(hall.xMax - .5f, hall.yMin + .42f), .36f, 6, hall, new System.Random(43));
            }
            Mats.Spawn("Boards", k, g.transform, default, false);

            IntroProps.Stain(g, new[] { V(hall.xMin, .0062f, hall.yMin), V(hall.xMin, .0062f, hall.yMax), V(hall.xMax, .0062f, hall.yMax), V(hall.xMax, .0062f, hall.yMin) }, boards ? .16f : .1f);
            int stains = Max(6, RoundToInt(area / 9));
            for (int i = 0; i < stains; i++) IntroProps.Blot(g, Spot(i, stains), R(.35f, .85f), .0065f + i * .00005f, R(.14f, .3f));
        }
    }
}
