using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    /// 1. mekânın planı (#986): odalar salonun sol, arka ve sağ kenarına dağılır, her kenarda bir oda durur.
    /// Hesap tek yerde yapılsın diye her oda önce ön kenardaymış gibi düşünülür (Plain), sonra kenarına döndürülür (Out). Dönüş salonun ortası çevresindedir.
    public static partial class HallPlan
    {
        /// RoomZone.edge. Sol kenar sokağa bakar.
        public const int AtFront = 0, AtBack = 1, AtRight = 2, AtLeft = 3;

        /// Odaları kenarlara dağılan bina mı? Yalnız 1. mekân; öteki mekânlarda odalar ön kenarda yan yanadır.
        public static bool Spread(LayoutData l) => l.room.look == 1;

        static int Steps(int edge) => edge switch { AtLeft => 1, AtBack => 2, AtRight => 3, _ => 0 };
        public static float Yaw(int edge) => Steps(edge) * 90;
        /// Ön kenardaki odanın wall numaralı duvarı, oda bu kenardayken hangi duvardır (World.WallFrame sırası)?
        public static int WallOf(int edge, int wall) => (wall + Steps(edge)) % 4;

        /// Ön kenardaki yerinden gerçek yerine.
        public static Vector2 Out(int edge, Vector2 p) => edge switch { AtBack => -p, AtRight => new Vector2(-p.y, p.x), AtLeft => new Vector2(p.y, -p.x), _ => p };
        /// Gerçek yerinden ön kenardaki yerine.
        public static Vector2 In(int edge, Vector2 p) => edge switch { AtBack => -p, AtRight => new Vector2(p.y, -p.x), AtLeft => new Vector2(-p.y, p.x), _ => p };
        public static Rect Out(int edge, Rect r) => edge == AtFront ? r : Span(Out(edge, r.min), Out(edge, r.max));
        static Rect Span(Vector2 a, Vector2 b) => Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));

        /// Salon, oda ön kenardaymış gibi döndürülünce.
        public static Rect PlainHall(LayoutData l, int edge) => edge is AtRight or AtLeft ? new Rect(-l.room.d / 2, -l.room.w / 2, l.room.d, l.room.w) : Hall(l);

        /// Oda, ön kenardaymış gibi. Ön kenardaki odada kendisi.
        public static RoomZone Plain(RoomZone z)
        {
            if (z.edge == AtFront) return z;
            var c = In(z.edge, new Vector2(z.x, z.z));
            bool side = z.edge is AtRight or AtLeft;
            return new RoomZone { room = z.room, level = z.level, opens = z.opens, x = c.x, z = c.y, w = side ? z.d : z.w, d = side ? z.w : z.d, door = z.edge == AtRight ? z.door : -z.door };
        }
        /// Ön kenarda düşünülen odayı bu kenara koyar.
        public static RoomZone Turned(RoomZone plain, int edge)
        {
            var c = Out(edge, new Vector2(plain.x, plain.z));
            bool side = edge is AtRight or AtLeft;
            return new RoomZone { room = plain.room, level = plain.level, opens = plain.opens, edge = edge, x = c.x, z = c.y, w = side ? plain.d : plain.w, d = side ? plain.w : plain.d, door = edge is AtBack or AtLeft ? -plain.door : plain.door };
        }
        /// Odanın salona bakan kenarının boyu. Fiyat ve kira buna göredir.
        public static float WidthOf(RoomZone z) => z.edge is AtRight or AtLeft ? z.d : z.w;
        /// Kapısı odanın ortasında, sol ucu left olan oda; ön kenardaymış gibi.
        public static RoomZone PlainAt(LayoutData l, string room, int edge, float left, float width)
        {
            if (edge == AtLeft) width = ShopWidth;
            float deep = edge == AtLeft ? ShopDepth : DepthOf(l);
            return new RoomZone { room = room, x = left + width / 2, z = PlainHall(l, edge).yMin - Wall - deep / 2, w = width, d = deep, door = left + width / 2 };
        }

        /// Odanın salonla arasındaki duvar, kapının iki yanında; ön kenardaymış gibi.
        public static IEnumerable<Rect> DoorWall(LayoutData l, RoomZone z)
        {
            var p = Plain(z);
            var r = Of(p);
            float y = r.yMax;
            yield return Rect.MinMaxRect(r.xMin, y, p.door - Doorway / 2, y + Wall);
            yield return Rect.MinMaxRect(p.door + Doorway / 2, y, r.xMax, y + Wall);
        }

        /// Binanın dört yanını saran dikdörtgende salonun ve odaların dışında kalan yerler: orası sokaktır, yürünmez.
        static IEnumerable<Rect> Outside(LayoutData l)
        {
            var (h, all) = (Hall(l), All(l));
            foreach (var z in l.rooms)
            {
                var r = Of(z);
                Rect a, b;
                if (z.edge == AtLeft) (a, b) = (Rect.MinMaxRect(all.xMin, h.yMin, h.xMin, r.yMin), Rect.MinMaxRect(all.xMin, r.yMax, h.xMin, h.yMax));
                else if (z.edge == AtRight) (a, b) = (Rect.MinMaxRect(h.xMax, h.yMin, all.xMax, r.yMin), Rect.MinMaxRect(h.xMax, r.yMax, all.xMax, h.yMax));
                else
                {
                    float y0 = z.edge == AtBack ? h.yMax : all.yMin, y1 = z.edge == AtBack ? all.yMax : h.yMin;
                    (a, b) = (Rect.MinMaxRect(all.xMin, y0, r.xMin, y1), Rect.MinMaxRect(r.xMax, y0, all.xMax, y1));
                }
                if (a.width > Tiny && a.height > Tiny) yield return a;
                if (b.width > Tiny && b.height > Tiny) yield return b;
            }
        }

        // ---------- dış duvarlar ----------
        /// Salonun ortasından duvarın (World.WallFrame) düzlemine uzaklık.
        public static float Far(LayoutData l, int wall) => wall == 2 && !Spread(l) ? -All(l).yMin : (wall is 0 or 2 ? l.room.d : l.room.w) / 2;

        /// Bir duvarın düz giden parçası. off: salonun duvarından ne kadar dışarıda; room: odanın adı, salonda boş; wall: odanın kendi duvarı (Plain).
        public readonly struct Run
        {
            public readonly float a, b, off; public readonly string room; public readonly int wall;
            public Run(float a, float b, float off, string room, int wall) => (this.a, this.b, this.off, this.room, this.wall) = (a, b, off, room, wall);
        }

        /// 1. mekânda duvarın bütün parçaları: salonunki ve o yöne bakan oda duvarları. Aynı duvarda iki parça aynı aralığa düşmez,
        /// o yüzden duvardaki eşyanın yeri yine yalnız duvarı ve u'sudur (ItemData).
        public static List<Run> Runs(LayoutData l, int wall)
        {
            var list = new List<Run>();
            float half = (wall is 0 or 2 ? l.room.w : l.room.d) / 2, plane = Far(l, wall);
            var open = Openings(l, wall);
            float at = -half;
            foreach (var (a, b) in open)
            {
                if (a > at + Tiny) list.Add(new Run(at, a, 0, "", wall));
                at = Mathf.Max(at, b);
            }
            if (half > at + Tiny) list.Add(new Run(at, half, 0, "", wall));
            foreach (var z in l.rooms)
            {
                var p = Plain(z);
                var r = Of(p);
                if (WallOf(z.edge, 2) == wall)
                {
                    // Sokak yüzünde kapı ve vitrin boş kalır.
                    float end = z.edge == AtLeft ? -World.DoorWidth / 2 - .1f : -r.xMin;
                    list.Add(new Run(-r.xMax, end, -r.yMin - plane, z.room, 2));
                }
                if (WallOf(z.edge, 1) == wall) list.Add(new Run(-r.yMax, -r.yMin, r.xMax - plane, z.room, 1));
                if (WallOf(z.edge, 3) != wall) continue;
                if (z.edge == AtFront && HasShop(z)) { list.Add(new Run(r.yMin, p.z - Shop / 2, -r.xMin - plane, z.room, 3)); list.Add(new Run(p.z + Shop / 2, r.yMax, -r.xMin - plane, z.room, 3)); }
                else list.Add(new Run(r.yMin, r.yMax, -r.xMin - plane, z.room, 3));
            }
            return list;
        }
        /// Salon duvarının odaya açılan aralıkları, sırayla.
        static List<(float a, float b)> Openings(LayoutData l, int wall)
        {
            var list = new List<(float a, float b)>();
            foreach (var z in l.rooms) if (WallOf(z.edge, 2) == wall) { var r = Of(Plain(z)); list.Add((-r.xMax, -r.xMin)); }
            list.Sort((x, y) => x.a.CompareTo(y.a));
            return list;
        }
        /// Duvarın u'daki parçası salonun duvarından ne kadar dışarıda?
        public static float Off(LayoutData l, int wall, float u)
        {
            if (!Spread(l) || l.rooms.Count == 0) return 0;
            if (wall == World.DoorWall && Mathf.Abs(u) < ShopWidth / 2 && DoorX(l) < -l.room.w / 2) return ShopOut;
            float best = 0, near = float.MaxValue;
            foreach (var r in Runs(l, wall)) { float gap = Mathf.Max(r.a - u, u - r.b, 0); if (gap < near) (near, best) = (gap, r.off); }
            return best;
        }
        /// Bir noktanın duvar eksenindeki yeri.
        public static float Along(int wall, Vector2 p) => wall switch { 0 => p.x, 1 => -p.y, 2 => -p.x, _ => p.y };

        /// Odanın yanındaki salon duvarı bu kadar metre boyunca, yan taraftan bakınca odayı kapatırdı: o yönden bakılırken alçalır.
        public const float Flap = 3;
        /// Salon duvarının u'daki parçası bir odanın önünü kesiyor mu? along: bakış yönünün duvar eksenindeki payı.
        public static bool Hides(LayoutData l, int wall, float u, float along)
        {
            if (!Spread(l) || l.rooms.Count == 0 || Mathf.Abs(u) > (wall is 0 or 2 ? l.room.w : l.room.d) / 2) return false;
            foreach (var (a, b) in Openings(l, wall))
                if (along > .15f && u < a && a - u < Flap || along < -.15f && u > b && u - b < Flap) return true;
            return false;
        }
        /// Salon duvarının çizilen parçaları: birlikte alçalan yerler ayrı parçadır.
        public static List<(float a, float b)> Pieces(LayoutData l, int wall)
        {
            var list = new List<(float a, float b)>();
            var open = Openings(l, wall);
            foreach (var r in Runs(l, wall))
            {
                if (r.room != "") continue;
                var cuts = new List<float> { r.a, r.b };
                foreach (var (a, b) in open) foreach (float c in new[] { a - Flap, b + Flap }) if (c > r.a + .6f && c < r.b - .6f) cuts.Add(c);
                cuts.Sort();
                for (int i = 1; i < cuts.Count; i++) list.Add((cuts[i - 1], cuts[i]));
            }
            return list;
        }
    }
}
