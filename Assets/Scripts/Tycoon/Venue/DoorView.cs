using UnityEngine;

namespace Casino.Tycoon
{
    /// Kapıdan görünen yer (#934): giren müşteri salonun en çekici odasına (çapa: sahne, yoksa VIP, yoksa bar) doğru yürür.
    /// Yolun üstündeki masa daha sık, uzak köşedeki ya da ara duvarın arkasındaki daha seyrek seçilir (NightSim.Choose).
    /// Etki küçüktür, yalnız masaların arasındaki seçimi değiştirir: gelen müşteri sayısı aynı kalır. Bütün sayılar öneri.
    public static class DoorView
    {
        public enum Place { Plain, OnTheWay, HiddenCorner }

        /// Seçilme ağırlığı.
        public const float WayPull = 1.2f, CornerPull = .8f;
        /// Yolun her yanında bu kadar metre yol üstü sayılır. Köşe: salonun köşesine, eniyle boyunun toplamının bu kadarından yakın olan (kumarhanede 5 m).
        public const float Beside = 2.6f, CornerShare = .125f;
        public const string Hint = "Guests walk toward the liveliest room; tables on the way fill first.";

        static readonly RoomKind[] lively = { RoomKind.Stage, RoomKind.Vip, RoomKind.Bar };

        /// Müşterinin yürüdüğü oda. Yapımı süren oda çekmez. Yoksa null: bütün masalar eşittir.
        public static RoomZone Anchor(LayoutData l)
        {
            if (l == null) return null;
            foreach (var kind in lively)
                if (l.rooms.Find(z => z.room == kind.ToString() && !Rooms.Unfinished(z)) is { } room) return room;
            return null;
        }

        /// Yolun iki ucu: girişin içi ve çapa odanın kapısının önü.
        public static (Vector2 from, Vector2 to) Way(LayoutData l, RoomZone anchor) =>
            (new Vector2(-l.room.w / 2 + .5f, 0), HallPlan.AtDoor(l, anchor, .3f));

        public static Place Of(LayoutData l, ItemData d)
        {
            if (Anchor(l) is not { } anchor || HouseEdge.Of(d.type) == null) return Place.Plain;
            var hall = HallPlan.Hall(l);
            var p = HallPlan.Spot(l, d);
            if (!hall.Contains(p)) return Place.Plain; // odadaki masanın kendi müşterisi var
            var (from, to) = Way(l, anchor);
            var near = Nearest(from, to, p);
            if ((p - near).magnitude <= Beside && !Behind(l, near, p)) return Place.OnTheWay;
            return Behind(l, from, p) || FarCorner(hall, from, p) ? Place.HiddenCorner : Place.Plain;
        }

        /// Masanın seçilme ağırlığına çarpılır.
        public static float Pull(LayoutData l, ItemData d) => Of(l, d) switch { Place.OnTheWay => WayPull, Place.HiddenCorner => CornerPull, _ => 1 };

        /// Masa kartındaki cümle. Söylenecek bir şey yoksa null.
        public static string Say(LayoutData l, ItemData d) => Of(l, d) switch
        {
            Place.OnTheWay => "On the way: guests see it first and sit here more often.",
            Place.HiddenCorner => "Hidden corner: only guests who love this game look for it.",
            _ => null
        };

        static Vector2 Nearest(Vector2 a, Vector2 b, Vector2 p)
        {
            var way = b - a;
            return way.sqrMagnitude < 1e-4f ? a : a + way * Mathf.Clamp01(Vector2.Dot(p - a, way) / way.sqrMagnitude);
        }
        /// Kapının yanındaki köşeler sayılmaz: giren onları görür.
        static bool FarCorner(Rect hall, Vector2 from, Vector2 p)
        {
            var gap = new Vector2(hall.width / 2 - Mathf.Abs(p.x - hall.center.x), hall.height / 2 - Mathf.Abs(p.y - hall.center.y));
            return gap.magnitude <= (hall.width + hall.height) * CornerShare && (p - from).magnitude >= hall.width / 2;
        }

        /// a ile b arasında salondaki bir ara duvar var mı? Cam, kemer ve alçak bölme görüşü kapatmaz.
        static bool Behind(LayoutData l, Vector2 a, Vector2 b)
        {
            foreach (var d in l.items)
            {
                if (d.type != "wall" || Shapes.IsLow(d)) continue;
                float turn = d.rot * Mathf.Deg2Rad;
                var half = new Vector2(Mathf.Cos(turn), -Mathf.Sin(turn)) * (d.len * d.scale / 2);
                if (Cross(a, b, new Vector2(d.x, d.z) - half, new Vector2(d.x, d.z) + half)) return true;
            }
            return false;
        }
        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            static float Side(Vector2 o, Vector2 p, Vector2 q) => (p.x - o.x) * (q.y - o.y) - (p.y - o.y) * (q.x - o.x);
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0;
        }
    }
}
