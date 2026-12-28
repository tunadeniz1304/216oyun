using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    /// Kapıdan geçiş ve çevredekileri fark etme (#559, yalnız House Edge).
    public partial class Agent
    {
        // ---------- kapı ----------
        bool unborn; int lane; internal Vector2Int? cell;
        /// Sırası gelmedi: kapının önünde henüz görünmüyor.
        public bool Unborn => unborn;
        /// Kapıdan geçtiği şerit: 0 orta, -1 ve 1 yanlar.
        public int DoorLane => lane;
        /// Kapıya doğru ya da kapıdan içeri yürüyor. Sırada duran sayılmaz.
        public bool Passing => !unborn && (st is St.Leave or St.Exit || st == St.Enter && waitAt == null);
        public bool Inbound => st == St.Enter;
        /// Kapıdan geçişinin bitmesine kalan yol. Az olan öndedir.
        public float ToGo => st switch
        {
            St.Enter => (road is { Count: > 0 } ? 10 : 0) + (via is { } v ? (v - pos).magnitude + (Lane(C.DoorInside) - v).magnitude : Lane(C.DoorInside).x - pos.x),
            St.Leave => (Lane(C.DoorInside) - pos).magnitude + C.DoorInside.x - C.DoorOutside.x,
            _ => pos.x - C.DoorOutside.x,
        };
        public bool Strolling => st is St.Walk or St.Enter or St.Leave;
        /// Yürürken hızı, dururken sıfır.
        public Vector2 Pace => Strolling ? Heading * lastSpeed : default;

        // ---------- sıkışma (#769) ----------
        /// Bu kadar saniye yerinde sayan, bir süre kimseye yol vermeden yürür.
        const float JamAfter = .9f, SqueezeFor = .9f;
        float jam, squeeze;
        public bool Squeezing => squeeze > 0;
        void Jam(float gained, float hoped, float dt)
        {
            squeeze -= dt; if (hoped <= 0) return;
            jam = gained < hoped * .25f ? jam + dt : Mathf.Max(0, jam - 2 * dt);
            if (jam > JamAfter) (jam, squeeze) = (0, SqueezeFor);
        }

        public Vector2 Heading => new(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        /// Kapıdan gelen bir şerit tutar; şeridi doluysa boşalana kadar belirmez.
        void AtTheDoor()
        {
            if (!GameMode.HouseEdge || !C) return;
            unborn = true; TakeLane(); pos = Lane(pos); Apply(0); transform.localScale = Vector3.one * .001f;
        }
        /// Kaldırımdan gelen de şeridine göre biraz yandan yürür.
        void Spread() { if (via is { } v && GameMode.HouseEdge) { var side = new Vector2((lane - 1) * .3f, 0); pos += side; via = new Vector2(v.x + side.x, lane * Crowd.LaneWidth + Mathf.Sign(v.y) * .12f); } }
        void TakeLane() { if (GameMode.HouseEdge) { lane = 0; lane = C.FreeLane(this); } }
        Vector2 Lane(Vector2 door) { var p = door + new Vector2(0, lane * Crowd.LaneWidth); return lane == 0 || p.x < C.DoorInside.x || Nav.IsFree(p) ? p : door; }

        /// Yeri boşaldıysa belirir. Kapıdan çevrilecek olan da gelir; gece bittiyse hiç gelmez.
        bool Born(float dt)
        {
            if (wantsOut && dt > 0 && Tycoon.Game.I?.Phase == Tycoon.Phase.Closing) { C.Gone(this); return false; }
            if (dt <= 0 || !C.Clear(pos, .5f, this)) { transform.localScale = Vector3.one * .001f; return false; }
            unborn = false; grow = Mathf.Min(grow, .3f); return true;
        }

        /// İtilen yer kapalıysa duvar ya da masa boyunca kayar.
        Vector2 Pushed(Vector2 at, Vector2 by)
        {
            bool Open(Vector2 p) => Nav.IsFree(p) || Passing && C.InDoorway(p);
            if (Open(at + by)) return at + by;
            Vector2 x = at + new Vector2(by.x, 0), y = at + new Vector2(0, by.y); bool wide = Mathf.Abs(by.x) > Mathf.Abs(by.y);
            return Open(wide ? x : y) ? wide ? x : y : Open(wide ? y : x) ? wide ? y : x : at;
        }

        // ---------- kapanış ----------
        /// En çok bu kadar saniye oyalanır; kapıya uzak olan yetişemeyeceği için daha az.
        const float LingerMost = 1.8f, WalkBudget = 5.5f, ClosingHurry = 1.8f;
        float lingers; bool Lingering => lingers > 0 && brain == null;
        /// Kapanışta masadakiler hep birden değil, birer ikişer kalkar. Tünele koşan (brain) beklemez.
        bool Linger()
        {
            if (role != Role.Guest || !GameMode.HouseEdge || Tycoon.Game.I.Phase != Tycoon.Phase.Closing) return false;
            float walk = (Pos2 - C.DoorInside).magnitude * 1.2f / (World.I.data.people.speed * speed * ClosingHurry);
            lingers = Random.Range(0, Mathf.Clamp(WalkBudget - walk, 0, LingerMost)); return lingers > 0;
        }

        // ---------- fark etme ----------
        /// Yürüyen kaç metreden fark edilir; yan yana oturanın uzaklığı.
        const float Sight = 1.6f, Beside = 1.35f;
        static readonly List<Agent> near = new(); float noticeIn = float.NaN;
        /// Bakabilir: sevinen, üzülen, kavga eden, tuvaletteki ve zaten bakan başkasına bakmaz.
        bool Aware => !unborn && !GameMode.Dark && !(glance && glance.On) && sad <= 0 && seat?.spec.kind != SeatKind.Stall
            && (st is St.Walk or St.Enter or St.Leave || st == St.Use && body.act is not (Act.Cheer or Act.Sad) || st == St.Think && body.act is Act.Idle or Act.Look);

        void Notice(float dt)
        {
            bool sits = st == St.Use;
            if (float.IsNaN(noticeIn)) noticeIn = Random.Range(0, sits ? 9f : 1);
            if ((noticeIn -= dt) > 0) return;
            noticeIn = sits ? Random.Range(6, 15f) : Random.Range(.35f, .6f);
            if (!Aware) return;
            C.Near(pos, near); Agent seen = null; float best = float.MaxValue; var ahead = Heading; var me = Pos2;
            foreach (var o in near)
            {
                if (o == this || o.unborn) continue;
                var d = o.Pos2 - me; float m = d.magnitude; if (m < .2f || m >= best) continue;
                bool fits = sits ? o.Using && m < Beside && o.seat.spec.kind != SeatKind.Stall
                    : o.Strolling && m < Sight && Vector2.Dot(d / m, ahead) > .35f && (!Strolling || Vector2.Dot(ahead, o.Heading) < 0);
                if (fits) (seen, best) = (o, m);
            }
            if (!seen) return;
            if (sits)
            {
                float sec = Random.Range(1.1f, 1.9f); LookAt(seen, 0, sec);
                if (seen.Aware) seen.LookAt(this, .35f, sec - .1f); // o da döner
                return;
            }
            if (Random.value < .65f) LookAt(seen, 0, Random.Range(.55f, .8f));
            noticeIn = Random.Range(2.5f, 4.5f); // her geçene bakmaz
        }
        void LookAt(Agent o, float wait, float sec) => glance = Casino.Glance.At(this, o.transform.position, wait, sec, true);
        /// Gelişigüzel bir bakışta mı?
        public bool Noticing => glance && glance.On && glance.Casual;
    }
}
