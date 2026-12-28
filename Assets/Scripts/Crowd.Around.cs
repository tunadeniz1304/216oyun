using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    /// Kim kimin yakınında (#559, yalnız House Edge): kapı şeritleri, sıra ve yol verme.
    /// Salon karelere bölünür, herkes yalnız kendi karesine ve komşularına bakar: 130 kişide de ucuz.
    public partial class Crowd
    {
        /// Yanında kimlere bakılacağını belirleyen karenin kenarı; hiçbir yakınlık bundan uzağı sormaz.
        public const float Cell = 1.6f;
        /// Kapı 1,8 m: üç kişi yan yana geçer.
        public const float LaneWidth = .5f;
        /// Kapı ağzında öndekiyle arası bu kadarken durur, NearDoor içinde sıra geçerlidir.
        const float Stop = .38f, NearDoor = 4;

        readonly Dictionary<Vector2Int, List<Agent>> cells = new(); readonly List<Agent> around = new();
        static Vector2Int CellOf(Vector2 p) => new(Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.y / Cell));

        /// İnsan yürüdü, oturdu ya da belirdi.
        public void Moved(Agent a)
        {
            var c = CellOf(a.Pos); if (a.cell == c) return;
            Forget(a);
            if (!cells.TryGetValue(c, out var list)) cells[c] = list = new();
            list.Add(a); a.cell = c;
        }
        void Forget(Agent a) { if (a.cell is { } c && cells.TryGetValue(c, out var list)) list.Remove(a); a.cell = null; }

        /// p'nin karesindekiler ve komşu karelerdekiler.
        public void Near(Vector2 p, List<Agent> into)
        {
            into.Clear(); var c = CellOf(p);
            for (int x = -1; x <= 1; x++) for (int y = -1; y <= 1; y++)
                if (cells.TryGetValue(new Vector2Int(c.x + x, c.y + y), out var list)) foreach (var a in list) if (a) into.Add(a);
        }
        /// p'nin çevresinde görünen kimse yok mu? Kapı kuyruğunda duran sayılmaz: gelenler onu beklemez.
        public bool Clear(Vector2 p, float r, Agent but = null)
        {
            Near(p, around); foreach (var o in around) if (o != but && !o.Unborn && o.waitAt == null && (o.Pos - p).sqrMagnitude < r * r) return false; return true;
        }

        /// Kapıdan geçen en az kişinin şeridi. Eşitse giren kendi sağından, çıkan kendi sağından.
        public int FreeLane(Agent me)
        {
            int right = me.wantsOut ? 1 : -1, best = right, few = int.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                int lane = i == 0 ? right : i == 1 ? 0 : -right, n = 0;
                foreach (var o in all) if (o != me && o.DoorLane == lane && (o.Unborn || o.Passing)) n += o.wantsOut == me.wantsOut ? 2 : 3; // karşıdan gelenin şeridine girmesin
                if (n < few) (best, few) = (lane, n);
            }
            return best;
        }

        /// Kapı ağzı ve dışarısı: yürünebilir harita burayı bilmez.
        public bool InDoorway(Vector2 p) => p.x < DoorInside.x + .1f && (Mathf.Abs(p.y) < World.DoorWidth / 2 - .22f || p.x < DoorOutside.x + .3f);

        /// Kapıya yakınken aynı yöne giden öndekini bekler: 1 yol açık, 0 dur. En öndekinin önünde kimse olmadığından sıra kilitlenmez.
        /// Başka yerde aynı yöne yürüyenin ensesine binmez, yavaşlar ama durmaz.
        public float Room(Agent me, Vector2 dir)
        {
            if (seen != me) Near(me.Pos, around); // Avoid aynı adımda zaten baktıysa komşular hazır
            seen = null; float room = 1, mine;
            if (!me.Passing || (me.Pos - DoorInside).sqrMagnitude > NearDoor * NearDoor)
            {
                if (me.hurry > 1.5f || me.Squeezing) return 1; // kapanışta acelesi olan yanından geçer
                foreach (var o in around)
                {
                    if (o == me || !o.Strolling || o.Unborn) continue;
                    var d = o.Pos - me.Pos; float same = Vector2.Dot(o.Heading, dir);
                    if (same < .3f)
                    {
                        // önünden geçene, biri yol verir: solundan gelen bekler
                        if (same > -.6f && d.sqrMagnitude < .64f && Vector2.Dot(d, dir) > .1f && d.x * dir.y - d.y * dir.x > 0 && Vector2.Dot(d, dir * .6f - o.Heading) > .2f) room = .45f;
                        continue;
                    }
                    if (d.sqrMagnitude < .3f && Vector2.Dot(d, dir) > .08f && Mathf.Abs(d.x * dir.y - d.y * dir.x) < .3f) return .4f;
                }
                return room;
            }
            mine = me.ToGo;
            foreach (var o in around)
            {
                if (o == me || !o.Passing || o.Inbound != me.Inbound || o.ToGo >= mine) continue;
                var d = o.Pos - me.Pos; float ahead = Vector2.Dot(d, dir); if (ahead <= 0) continue;
                if (Mathf.Abs(d.x * dir.y - d.y * dir.x) < .34f) room = Mathf.Min(room, Mathf.Clamp01((d.magnitude - Stop) / .2f));
            }
            return room;
        }

        /// Kapı ağzında sıra kuralı geçer (Room), orada kimse çarpışmayı önceden hesaplamaz.
        public bool AtDoor(Agent a) => a.Passing && (a.Pos - DoorInside).sqrMagnitude < NearDoor * NearDoor;

        /// Komşularına en son bakan: aynı adımda ikinci kez aranmaz.
        Agent seen;

        /// Gövdeler bu kadar yaklaşınca birbirini iter, yollar bu kadar yakından geçecekse baştan yana kayılır (metre); kaç saniye önceden görülür (#769).
        const float Body = .44f, Berth = .52f, Foresee = 1.3f;

        /// Salonda yürüyen: çarpışacağını önceden görür ve yana kayar, dibine girdiğinden uzaklaşır, sevdiği hızı böylece pek kaybetmez.
        Vector2 Pass(Agent me, Vector2 dir)
        {
            Vector2 push = default, right = new(dir.y, -dir.x), pace = dir * Mathf.Max(.3f, me.Pace.magnitude);
            foreach (var o in around)
            {
                if (o == me || o.Unborn || o.Using) continue;
                var d = o.Pos - me.Pos; float m = d.magnitude; if (m > Cell) continue;
                if (m < Body) push += (m > .01f ? d / -m : me.GetHashCode() < o.GetHashCode() ? right : -right) * (1.6f * (1 - m / Body));
                var toward = pace - o.Pace; float closing = Vector2.Dot(d, toward); if (closing <= 0) continue; // uzaklaşıyorlar
                float t = closing / Mathf.Max(.01f, toward.sqrMagnitude); if (t > Foresee) continue;
                var c = d - toward * t; float gap = c.magnitude; if (gap >= Berth) continue;
                float aside = Vector2.Dot(c, right); // tam karşıdan gelende ikisi de kendi sağına
                push += right * ((aside < .06f ? 1 : -1) * .9f * (1 - gap / Berth) * (1 - .6f * t / Foresee));
            }
            return Vector2.ClampMagnitude(push, 1.1f);
        }

        /// Buna rağmen iç içe girenleri ayırır: ikisi de payına düşen kadar geri çekilir, bir karede en çok most metre.
        public Vector2 Apart(Agent me, Vector2 at, float most)
        {
            const float touch = .34f; var fix = Vector2.zero; // around, Avoid'in bu karede baktığı komşulardır
            foreach (var o in around)
            {
                if (o == me || o.Unborn || o.Using) continue;
                var d = at - o.Pos; float m = d.magnitude; if (m >= touch || m < .001f) continue;
                fix += d / m * ((touch - m) * (o.Strolling ? .5f : 1));
            }
            return Vector2.ClampMagnitude(fix, most);
        }

        /// Dip dibe olanı iter, karşıdan gelene erkenden sağından yol verir, ayakta duranın çevresinden dolaşır.
        public Vector2 Avoid(Agent me, Vector2 dir)
        {
            Near(me.Pos, around); seen = me;
            if (me.Held) around.Remove(me.Holder); // kolundan tutan onu yoldan itmez
            if (me.Squeezing) return default;
            if (!AtDoor(me)) return Pass(me, dir);
            const float close = .5f, far = 1.2f; var push = Vector2.zero; var right = new Vector2(dir.y, -dir.x);
            foreach (var o in around)
            {
                if (o == me || o.Unborn || o.Using) continue;
                var d = o.Pos - me.Pos; float m = d.magnitude; if (m > far) continue;
                if (m < close) push += (m > .01f ? d / -m : me.GetHashCode() < o.GetHashCode() ? right : -right) * (.9f * (1 - m / close)) + right * (.35f * (1 - m / close));
                float ahead = Vector2.Dot(d, dir), aside = Vector2.Dot(d, right);
                if (ahead <= 0 || Mathf.Abs(aside) > .5f) continue;
                bool meets = o.Strolling && Vector2.Dot(o.Heading, dir) < -.3f;
                if (!meets && o.Strolling) continue; // aynı yöne giden
                push += right * ((meets || aside <= 0 ? 1 : -1) * .7f * (1 - m / far));
            }
            return Vector2.ClampMagnitude(push, .8f);
        }
    }
}
