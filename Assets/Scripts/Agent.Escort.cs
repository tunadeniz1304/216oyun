using UnityEngine;

namespace Casino
{
    /// Kapı dışarı etmenin sonu: fırlatır, tekmeyi basar ya da iter ve öteki kendi ayağına takılıp düşer.
    public enum Throw { None, Fling, Kick, Trip }

    /// Fedai yakaladığı hileciyi yakasından kaldırır, ensesinden ve kemerinden tutup kapıya sürer, sonra kaldırıma atar (#929, #1210, yalnız House Edge).
    /// Yalnız görüntüdür: hileci hesaptan çoktan çıkmıştır, fedai de boşta sayılır ve yeni iş gelince bırakır.
    public partial class Agent
    {
        /// Tutulanla arasındaki uzaklık, metre.
        const float Arm = .34f;
        /// Neredeyse tam arkasındadır, biraz solunda durur (derece): sağ eli enseye, sol eli kemere yetişir.
        const float SideTurn = -9, Inward = -3;
        /// Fedai yetişirken en çok bu hızla yürür, arkasına bu hızla döner (derece/sn). Tutulan, normal hızının bu kadarıyla yürür.
        const float Catch = 2.2f, Swing = 260, Dragged = .95f;
        /// Yetişemezse ya da yol bitmezse bu kadar saniyede bırakır; tutulan, fedaiyi en çok bu kadar bekler.
        const float EscortMost = 60, WaitMost = 1.2f;
        /// Yakasından kaldırıp silkeleme; bu sürede ikisi de yürümez.
        const float YankFor = .42f;
        /// Kapıda gerilir ve atar; sonra elleri bir an havada kalır, ardından ellerini çırpar.
        internal const float Wind = .42f, After = .32f, WipeFor = 1.15f;
        /// Kaldırım doluysa en çok bu kadar bekler, sonra itip bırakır.
        internal const float DoorWait = 2.2f;
        /// Fedai hileciyle kapıya bu kadar yaklaşınca dışarıdan gelenler, düşeceği yerin iki yanında durur (metre).
        const float ClearFrom = 2.4f, StandFrom = 2.25f, StandTo = 3.8f;

        Agent held, holder;
        float escort, yank, waited, toss = -1;
        bool grip;
        Throw throws;
        Vector2 landAt, tossFrom;

        /// Bu fedai birini kapıya mı götürüyor?
        public bool Escorting => held;
        /// Bir fedai bunu kapıya mı götürüyor?
        public bool Held => holder;
        internal Agent Holder => holder;
        /// Fedai yakalamak için ona yürüyor: o gelene kadar yerinden kalkmaz, molaya çıkmaz.
        public bool Awaited => Tycoon.Game.I?.Find<Tycoon.HiddenGuests>()?.Awaits(this) == true;
        /// Götürme kaç saniyedir sürüyor?
        internal float EscortTime => escort;

        /// Nasıl atıldı ve kaldırımda nereye düşecek (Surroundings.WalkOff).
        internal Throw thrown;
        internal Vector2 thrownTo;
        /// Art arda atılanlar aynı biçimde uçmaz: sırayla fırlatır ve tekmeler.
        static int count;
        internal static Throw NextThrow => count % 2 == 0 ? Throw.Fling : Throw.Kick;

        /// Fedai who'yu tutar. İkisi de kalkıp kapıya yönelmiş olmalı.
        internal void TakeOut(Agent who)
        {
            LetGo();
            if (!who || who == this || seat != null) return;
            who.holder?.LetGo();
            (held, who.holder, escort, grip) = (who, this, 0, false);
            who.hurry = Dragged;
            Halt(Act.Idle, 0);
            path.Clear();
        }

        /// Elini çeker ve olduğu yerde durur; tutulan yoluna gider.
        internal void LetGo()
        {
            if (toss >= 0) { toss = -1; body.Toss(PersonBody.TossPose.None); }
            if (held is null) return;
            if (held) { held.holder = null; held.body.heldBy = null; held.hurry = 1; held.body.Toss(PersonBody.TossPose.None); }
            held = null;
            body.holding = null;
            grip = false;
            waited = yank = 0;
            lastSpeed = 0;
            if (!Nav.IsFree(pos) && Nav.Nearest(pos, 2.5f, out var free)) pos = free;
            Halt(Act.Idle, .8f);
        }

        /// true: bu kareyi tutan ya da tutulan olarak geçirdi.
        bool Escort(float dt)
        {
            if (!(held is null)) return Push(dt);
            if (toss >= 0) return AfterThrow(dt);
            if (!holder) return false;
            // eller ensesine gelmeden, silkelenirken ve kapının ağzında yürümez
            bool stays = st is St.Think or St.Leave && (holder.grip ? holder.yank > 0 : holder.escort <= WaitMost) || st == St.Exit && holder.grip;
            if (!stays) return false;
            body.act = Act.Idle;
            lastSpeed = 0;
            return true;
        }

        bool Push(float dt)
        {
            escort += dt;
            if (!held || wantsOut || escort > EscortMost) { LetGo(); return true; }
            if (held.st == St.Exit) return AtDoor(dt);

            if (grip && (held.Pos2 - C.DoorInside).sqrMagnitude < ClearFrom * ClearFrom) thrower = this;
            var at = held.Pos2;
            Vector2 from = pos - at, ahead = held.Heading, right = new(ahead.y, -ahead.x);
            var back = -ahead * Mathf.Cos(SideTurn * Mathf.Deg2Rad) + right * Mathf.Sin(SideTurn * Mathf.Deg2Rad);
            if (from.sqrMagnitude < .0001f) from = back;
            // tutulanın çevresinden dolaşıp arkasına geçer
            float now = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg, behind = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg;
            float turn = Mathf.MoveTowardsAngle(now, behind, Swing * dt) * Mathf.Deg2Rad;
            var want = at + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (Arm * Mathf.Min(held.transform.localScale.y, transform.localScale.y));
            var next = Vector2.MoveTowards(pos, want, Catch * dt);
            float moved = (next - pos).magnitude;
            pos = next;
            if (!grip && (pos - want).sqrMagnitude < .01f && held.st is not (St.Use or St.SitDown or St.StandUp))
            {
                (grip, yank) = (true, YankFor);
                body.holding = held.body;
                held.body.heldBy = body;
            }
            else if (grip && yank > 0) yank -= dt;

            var look = at - pos;
            float face = grip ? Mathf.Atan2(ahead.x, ahead.y) * Mathf.Rad2Deg - Inward : Mathf.Atan2(look.x, look.y) * Mathf.Rad2Deg;
            yaw = Mathf.LerpAngle(yaw, face, 1 - Mathf.Exp(-12 * dt));
            March(moved, dt);
            return true;
        }

        void March(float moved, float dt)
        {
            bool walks = moved > .15f * dt;
            body.act = walks ? Act.Walk : Act.Idle;
            body.seated = false;
            body.walkSpeed = walks ? moved / dt : 0;
            if (walks) body.Step(moved, 0);
            Apply(dt);
        }

        // ---------- kapıda ----------
        static Agent thrower;
        /// Kapıdan birini atmak üzere olan ya da şu an atan fedai var mı?
        static bool DoorTaken => thrower && (thrower.grip || thrower.toss >= 0);

        /// Kaldırımdan gelen, atılan uçarken ve yerdeyken yaklaşmaz: durup kapıya bakar. Kapının önündekiler içeri girer.
        bool StandsBack(float dt)
        {
            float off = Mathf.Abs(pos.y);
            if (waitAt != null || pos.x > C.DoorOutside.x + .4f || off < StandFrom || off > StandTo) return false;
            if (!DoorTaken && !Tycoon.ThrownGuest.InTheWay(pos.y)) return false;
            body.act = Act.Idle;
            lastSpeed = 0;
            var d = C.DoorInside - pos;
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 1 - Mathf.Exp(-6 * dt));
            Apply(dt);
            return true;
        }

        /// Kapının ağzı: kaldırım boşsa gerilip atar. Atılacak yer yoksa bırakır, eliyle dışarıyı gösterir.
        bool AtDoor(float dt)
        {
            if (toss < 0)
            {
                if (!grip || !held.body.Drawn || !body.Drawn || !Tycoon.Surroundings.Throwable)
                {
                    LetGo();
                    body.Play(Gesture.Stop, 1.4f);
                    timer = 1.4f;
                    TurnTo(new Vector3(C.DoorOutside.x, 0, C.DoorOutside.y));
                    return true;
                }
                // döner kapıdan uçarak geçilmez; az efekt isteyene kısa hâli oynar
                bool brief = Tycoon.Effects.Fewer || Tycoon.RevolvingDoor.Here, clear = Tycoon.Surroundings.Landing(held, this, out landAt);
                if (!brief && !clear && (waited += dt) < DoorWait) { March(0, dt); return true; }
                throws = brief || !clear ? Throw.Trip : NextThrow;
                if (throws != Throw.Trip) count++;
                (toss, waited, tossFrom, thrower) = (0, 0, held.pos, this);
                body.Toss(throws == Throw.Kick ? PersonBody.TossPose.Boot : PersonBody.TossPose.Haul);
            }

            toss += dt;
            var way = throws == Throw.Trip ? Vector2.left : (landAt - tossFrom).normalized;
            float heading = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, k = 1 - Mathf.Exp(-16 * dt), swing;
            if (throws == Throw.Kick)
            {
                // elini çeker: hileci bir an parmak ucunda sallanır, sonra tekme gelir
                if (toss > .1f && body.holding)
                {
                    body.holding = held.body.heldBy = null;
                    held.body.Toss(PersonBody.TossPose.Teeter);
                }
                swing = .06f * Mathf.Clamp01(toss / Wind);
            }
            else swing = toss < .24f ? -.1f * Mathf.Sin(toss / .24f * Mathf.PI / 2) : Mathf.Lerp(-.1f, .18f, Mathf.SmoothStep(0, 1, (toss - .24f) / (Wind - .24f)));
            held.pos = tossFrom + way * swing;
            held.yaw = Mathf.LerpAngle(held.yaw, heading, k);
            held.body.act = Act.Idle;
            held.Apply(dt);
            float gap = (throws == Throw.Kick ? Arm + .12f : Arm) * Mathf.Min(held.transform.localScale.y, transform.localScale.y);
            pos = Vector2.Lerp(pos, held.pos - way * gap + new Vector2(way.y, -way.x) * .08f, k);
            yaw = Mathf.LerpAngle(yaw, heading, k);
            March(0, dt);
            if (toss >= Wind) Release();
            return true;
        }

        void Release()
        {
            var a = held;
            a.holder = null;
            a.body.heldBy = body.holding = null;
            held = null;
            grip = false;
            a.thrown = throws;
            a.hurry = 1;
            if (throws == Throw.Trip)
            {
                // kapıdan kendi ayaklarıyla, sendeleyerek çıkar; kaldırımda takılır
                a.hurry = 1.6f;
                a.body.Toss(PersonBody.TossPose.Stumble);
                return;
            }
            a.thrownTo = landAt;
            Sfx.Now(throws == Throw.Kick ? "thud" : "tussle", transform.position, .6f, throws == Throw.Kick ? 1.5f : 1);
            C.Gone(a, true);
        }

        /// Attıktan sonra: kolu ya da bacağı bir an havada kalır, sonra ellerini çırpıp işine döner.
        bool AfterThrow(float dt)
        {
            toss += dt;
            if (toss < Wind + After) { March(0, dt); return true; }
            toss = -1;
            if (!Nav.IsFree(pos) && Nav.Nearest(pos, 2.5f, out var free)) pos = free;
            body.Toss(PersonBody.TossPose.Wipe, WipeFor);
            Halt(Act.Idle, WipeFor + .1f);
            return true;
        }
    }
}
