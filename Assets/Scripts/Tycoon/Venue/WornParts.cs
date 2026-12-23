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

        public static HallState Of(LayoutData l)
        {
            if (!GameMode.HouseEdge) return null;
            bool Has(RenovationKind k) => l.works.Contains(k.ToString());
            return new HallState { walls = Has(RenovationKind.Walls), floor = Has(RenovationKind.Floor), power = Has(RenovationKind.Electricity), water = Has(RenovationKind.Water), paint = Has(RenovationKind.Paint), front = l.works.Contains(nameof(RoomKind.Front)) };
        }
        /// Odaların dış duvarı da binayla birlikte onarılır ve boyanır.
        public HallState ForRooms => new() { walls = walls, floor = true, power = true, water = true, paint = paint, fresh = true };

        /// Salonun yeniden çizilmesi gerekiyor mu, bununla anlaşılır.
        public string Key => $"{walls}{floor}{power}{water}{paint}{front}";
    }

    /// Tadilat bekleyen salon ve tadilattan çıkan hâli. Her tadilatın kendi izi vardır, hangi sırayla alınırsa alınsın yalnız o iz kaybolur:
    /// duvarda delik ve çatlak, zeminde kırık tahta ve leke, boyada soyulma ve akıntı, tavana yakın sarkık kablo ve damlatan boru.
    static class WornParts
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

            Damage(k, seed, x0, x1, rail, s);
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

        // ---------- duvar: öbür mekânlar ----------
        /// Duvar ve boya bitince RoomView.Run'ın yaldızlı duvarı görünür; burası ondan önceki hâlidir.
        public static void ClubWall(MeshKit k, int seed, float x0, float x1, Pal wall, Pal wood, bool end0, bool end1, HallState s)
        {
            const float rail = .82f;
            float l = x1 - x0, c = (x0 + x1) / 2, a = x0 - (end0 ? T : 0), b = x1 + (end1 ? T : 0);
            Pal trim = s.paint ? Pal.Gold : Pal.GoldDark;
            k.Box(V((a + b) / 2, H / 2, T / 2 + .01f), V(b - a, H, T - .02f), Pal.Beige, .012f);
            k.Box(V((a + b) / 2, H + .03f, T / 2), V(b - a + .04f, .08f, T + .06f), s.walls ? Pal.Cream : Pal.PlasterDark, .015f);
            k.Box(V(c, (H + .8f) / 2, .005f), V(l, H - .8f, .02f), s.paint ? wall : Pal.Plaster, .002f);
            k.Box(V(c, H - .06f, -.012f), V(l, .07f, .04f), trim, .01f);
            k.Box(V(c, .4f, 0), V(l, .8f, .04f), wood, .004f);
            k.Box(V(c, rail, -.02f), V(l, .05f, .07f), trim, .014f);
            k.Box(V(c, .07f, -.02f), V(l, .14f, .05f), Pal.WoodBlack, .012f);

            var dice = new System.Random(seed * 13 + 2);
            int n = Max(1, RoundToInt(l / .85f));
            for (int i = 0; i < n; i++)
            {
                float x = x0 + (i + .5f) * l / n;
                if (!s.walls && !s.fresh && dice.Next(4) == 0) // tahtası düşmüş göz
                {
                    k.Box(V(x, .47f, -.022f), V(l / n - .17f, .47f, .01f), Pal.BrickDark, .003f);
                    for (int r = 0; r < 4; r++) for (float q = -.24f + r % 2 * .1f; q < .16f; q += .19f) k.Box(V(x + q + .09f, .31f + r * .1f, -.026f), V(.175f, .085f, .014f), dice.Next(4) == 0 ? Pal.BrickDark : Pal.Brick, .006f);
                    continue;
                }
                k.Box(V(x, .47f, -.024f), V(l / n - .14f, .5f, .016f), trim == Pal.Gold ? Pal.GoldDark : Pal.WoodBlack, .004f);
                k.Box(V(x, .47f, -.03f), V(l / n - .17f, .47f, .018f), wood == Pal.WoodDark ? Pal.WoodMid : wood, .006f);
            }
            Damage(k, seed, x0, x1, rail, s);
        }

        // ---------- izler ----------
        internal static void Damage(MeshKit k, int seed, float x0, float x1, float rail, HallState s)
        {
            float l = x1 - x0;
            var dice = new System.Random(seed * 31 + 9);
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);

            if (!s.paint && !s.fresh)
            {
                // tavandan inen akıntılar, rutubet lekeleri
                for (float x = x0 + R(.2f, .7f); x < x1 - .4f; x += R(.6f, 1.3f))
                {
                    float w = R(.1f, .26f), low = R(rail + .3f, H - .5f);
                    k.Box(V(x + w / 2, (low + H) / 2, -.005f), V(w, H - low, .006f), Pal.PlasterDark, .002f);
                }
                for (int i = 0, n = Max(1, RoundToInt(l / 4)); i < n; i++) Patch(k, x0 + l * (i + R(.3f, .7f)) / n, H - R(.3f, .5f), R(.3f, .5f), -.0045f, Pal.BeigeDark, dice);
            }
            if (!s.paint && !s.walls && !s.fresh)
                // alt yarıda soyulan boya
                for (int i = 0, n = Max(1, RoundToInt(l / 1.3f)); i < n; i++) Patch(k, x0 + l * (i + R(.2f, .8f)) / n, R(.35f, rail - .3f), R(.12f, .2f), -.013f, i % 3 == 0 ? Pal.Plaster : Pal.PlasterDark, dice);
            if (s.walls) return;
            RoomView.Bricks(k, seed, x0, x1, rail);
            if (s.fresh) return;
            for (int i = 0, n = Max(1, RoundToInt(l / 2)); i < n; i++) Crack(k, x0 + l * (i + R(.2f, .8f)) / n, x0, x1, rail, dice);
        }

        /// Tavandan aşağı zikzak inen çatlak.
        static void Crack(MeshKit k, float x, float x0, float x1, float low, System.Random dice)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            var at = new Vector2(x, H - .05f);
            int turn = dice.Next(2) * 2 - 1, steps = 4 + dice.Next(4);
            for (int i = 0; i < steps; i++, turn = -turn)
            {
                float len = R(.16f, .3f), a = turn * R(12, 48) * Deg2Rad;
                var to = at + new Vector2(Sin(a), -Cos(a)) * len;
                if (to.y < low + .12f || to.x < x0 + .1f || to.x > x1 - .1f) return;
                k.Push(V((at.x + to.x) / 2, (at.y + to.y) / 2, -.009f), Quaternion.Euler(0, 0, a * Rad2Deg));
                k.Box(Vector3.zero, V(Lerp(.04f, .018f, i / (float)steps), len + .02f, .006f), Pal.SlabBrown, .001f);
                k.Pop();
                at = to;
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
                if (boards) Broken(k, p, w, dice); else Torn(k, p, w * .5f, dice);
            }
            Mats.Spawn("Boards", k, g.transform, default, false);

            IntroProps.Stain(g, new[] { V(hall.xMin, .0062f, hall.yMin), V(hall.xMin, .0062f, hall.yMax), V(hall.xMax, .0062f, hall.yMax), V(hall.xMax, .0062f, hall.yMin) }, boards ? .16f : .1f);
            int stains = Max(6, RoundToInt(area / 9));
            for (int i = 0; i < stains; i++) IntroProps.Blot(g, Spot(i, stains), R(.35f, .85f), .0065f + i * .00005f, R(.14f, .3f));
        }

        /// Yan yana birkaç tahta: biri kırılıp düşmüş, öbürleri elde ne varsa onunla değiştirilmiş.
        static void Broken(MeshKit k, Vector2 p, float w, System.Random dice)
        {
            float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
            int rows = 2 + dice.Next(2), hole = dice.Next(rows);
            for (int r = 0; r < rows; r++)
            {
                float len = w * R(.6f, 1), x = p.x + R(-.25f, .25f), z = p.y + (r - (rows - 1) / 2f) * .25f;
                if (r == hole)
                {
                    k.Box(V(x, .001f, z), V(len, .004f, .23f), Pal.LeatherDark, .001f);
                    k.Push(V(x - len * R(.24f, .3f), .0035f, z), Quaternion.Euler(0, R(4, 9), 0)); // yerinde kalan kırık uç
                    k.Box(Vector3.zero, V(len * .42f, .005f, .16f), Pal.SlabBrown, .001f);
                    k.Pop();
                    continue;
                }
                k.Push(V(x, .002f, z), Quaternion.Euler(0, R(-1.5f, 1.5f), 0));
                k.Box(Vector3.zero, V(len, .007f, .22f), dice.Next(3) switch { 0 => Pal.WoodLight, 1 => Pal.BeigeDark, _ => Pal.WoodMid }, .001f);
                foreach (int e in new[] { -1, 1 }) foreach (int q in new[] { -1, 1 }) k.Box(V(e * (len / 2 - .05f), .0037f, q * .07f), V(.022f, .001f, .022f), Pal.Iron, .0003f); // çiviler
                k.Pop();
            }
        }

        /// Halının yırtılıp altındaki tahtanın göründüğü yer.
        static void Torn(MeshKit k, Vector2 p, float r, System.Random dice)
        {
            float turn = (float)dice.NextDouble() * 6;
            Vector2[] Edge(float size)
            {
                var o = new Vector2[22];
                for (int i = 0; i < o.Length; i++)
                {
                    float a = i * 2 * PI / o.Length, q = r * size * (1 + .2f * Sin(a * 3 + turn) + .13f * Sin(a * 7 + turn));
                    o[i] = p + new Vector2(Cos(a) * q * 1.3f, Sin(a) * q * .75f);
                }
                return o;
            }
            k.Slab(Edge(1), 0, .003f, Pal.BeigeDark, .001f);
            k.Slab(Edge(.86f), .003f, .0045f, Pal.SlabBrown, .0005f);
            for (int i = -1; i <= 1; i++) k.Box(V(p.x, .0048f, p.y + i * r * .32f), V(r * (i == 0 ? 1.5f : 1.1f), .0008f, .018f), Pal.WoodBlack, .0002f); // tahta araları
        }
    }
}
