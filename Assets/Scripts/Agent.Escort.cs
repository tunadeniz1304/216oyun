using UnityEngine;

namespace Casino
{
    /// Fedai yakaladığı hileciyi omzundan ve kolundan tutup kapıya kadar iter (#929, yalnız House Edge). Yalnız görüntüdür:
    /// hileci hesaptan çoktan çıkmıştır, fedai de boşta sayılır ve yeni iş gelince bırakır.
    public partial class Agent
    {
        /// Tutulanla arasındaki uzaklık, metre.
        const float Arm = .42f;
        /// Fedai yetişirken en çok bu hızla yürür, arkasına bu hızla döner (derece/sn). Tutulan, normal hızının bu kadarıyla yürür.
        const float Catch = 2.2f, Swing = 260, Dragged = .85f;
        /// Yetişemezse ya da yol bitmezse bu kadar saniyede bırakır; tutulan, fedaiyi en çok bu kadar bekler.
        const float EscortMost = 14, WaitMost = 1.2f;

        Agent held, holder;
        float escort;
        bool grip;

        /// Bu fedai birini kapıya mı götürüyor?
        public bool Escorting => held;
        /// Bir fedai bunu kapıya mı götürüyor?
        public bool Held => holder;
        internal Agent Holder => holder;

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
            if (held is null) return;
            if (held) { held.holder = null; held.body.heldBy = null; held.hurry = 1; }
            held = null;
            body.holding = null;
            grip = false;
            lastSpeed = 0;
            if (!Nav.IsFree(pos) && Nav.Nearest(pos, 2.5f, out var free)) pos = free;
            Halt(Act.Idle, .8f);
        }

        /// true: bu kareyi tutan ya da tutulan olarak geçirdi.
        bool Escort(float dt)
        {
            if (!(held is null)) return Push(dt);
            // tutulan, eller omzuna gelmeden yürümez
            if (!holder || holder.grip || st is not (St.Think or St.Leave) || holder.escort > WaitMost) return false;
            body.act = Act.Idle;
            lastSpeed = 0;
            return true;
        }

        bool Push(float dt)
        {
            escort += dt;
            // kapının ağzında bırakır: dışarısını eliyle gösterir
            bool out_ = held && held.st == St.Exit;
            if (!held || out_ || wantsOut || escort > EscortMost)
            {
                LetGo();
                if (out_)
                {
                    body.Play(Gesture.Stop, 1.4f);
                    timer = 1.4f;
                    TurnTo(new Vector3(C.DoorOutside.x, 0, C.DoorOutside.y));
                }
                return true;
            }

            var at = held.Pos2;
            Vector2 from = pos - at, back = -held.Heading;
            if (from.sqrMagnitude < .0001f) from = back;
            // tutulanın çevresinden dolaşıp arkasına geçer
            float now = Mathf.Atan2(from.y, from.x) * Mathf.Rad2Deg, behind = Mathf.Atan2(back.y, back.x) * Mathf.Rad2Deg;
            float turn = Mathf.MoveTowardsAngle(now, behind, Swing * dt) * Mathf.Deg2Rad;
            var want = at + new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (Arm * held.transform.localScale.y);
            var next = Vector2.MoveTowards(pos, want, Catch * dt);
            float moved = (next - pos).magnitude;
            pos = next;
            if (!grip && (pos - want).sqrMagnitude < .01f && held.st is not (St.Use or St.SitDown or St.StandUp))
            {
                grip = true;
                body.holding = held.body;
                held.body.heldBy = body;
            }

            var look = at - pos;
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(look.x, look.y) * Mathf.Rad2Deg, 1 - Mathf.Exp(-12 * dt));
            bool walks = moved > .15f * dt;
            body.act = walks ? Act.Walk : Act.Idle;
            body.seated = false;
            body.walkSpeed = walks ? moved / dt : 0;
            if (walks) body.Step(moved, 0);
            Apply(dt);
            return true;
        }
    }
}
