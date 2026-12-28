using UnityEngine;

namespace Casino.Tycoon
{
    /// Tünelden gelen balinayı müdür karşılar, masasına götürür, sandalyesini tutar ve yerine döner (#933).
    /// Yalnız görüntüdür: gecenin hesabı beklemez, balina o sırada kalkarsa karşılama biter.
    public class WhaleWelcome
    {
        /// Müdür balinadan bu kadar saniye önce kalkar. Balina deliğin başında onu en çok Wait saniye bekler, sonra tek başına yürür.
        public const float Lead = 10, Wait = 4;
        /// Tünel VIP odadan uzaktır: balina bu hızla yürür, müdür biraz önden gider. Erken kalkanın vakti dardır, selam beklemez, daha hızlı yürür (#834).
        public const float Pace = 1.8f, EarlyPace = 2.1f;
        /// Tünelden masaya yol, ön kapıdan gelene göre bu kadar saniye uzundur (ölçüldü). Bu kadar erken gelir, ilk elini bu kadar geç oynar: masadaki süresi değişmez.
        public const float Longer = 9, EarlyLonger = 4.5f;
        public static float LongerFor(Quirk q) => q == Quirk.Early ? EarlyLonger : Longer;
        const float HostFaster = .25f;
        /// Selamın süresi ve müdürün önden gitme payı. Karşılama en çok Longest saniye sürer.
        const float Greet = 1.3f, Ahead = .8f, Longest = 28;
        /// Müdür deliğin ortasından bu kadar uzakta bekler; balina bu kadar yaklaşınca sandalyeyi tutar.
        const float Aside = .95f, Near = 1.7f;

        enum Step { Meet, Greet, Lead, Walk, Chair }
        Step step;
        Agent host, guest;
        Guest who;
        Seat chair;
        float at, total;
        bool held;

        static Crowd C => Crowd.I;
        static NavGrid Nav => World.I.nav;

        /// Müdür şu an balina için ayakta mı?
        public bool On => host;
        internal Agent Host => host;

        /// Boştaki müdür deliğin başına yürür. Salon ya da boşta müdür yoksa bir şey olmaz.
        public void Call()
        {
            if (On || !HatchView.I || !C) return;
            var a = StaffFloor.Nearest(Role.Manager, HatchView.I.At);
            if (!a || !StaffFloor.StartHosting(a, Think)) return;
            (host, guest, who, chair, held) = (a, null, null, null, false);
            host.hurry = 1.8f;
            total = 0;
            Go(Step.Meet);
        }

        /// Balina tünelden çıkıyor.
        public void Meet(Guest g, Agent body)
        {
            if (!On || !body) return;
            (who, guest) = (g, body);
            total = 0;
            guest.brain = Hold;
            Go(Step.Meet);
        }
        bool Early => who.nature?.quirk == Quirk.Early;
        public static float PaceOf(Guest g) => g.nature?.quirk == Quirk.Early ? EarlyPace : Pace;

        void Go(Step next) => (step, at) = (next, 0);
        static void Hold(Agent a) => a.Halt(Act.Idle, .1f);

        /// Müdür yerine, balina kendi işine döner.
        public void End()
        {
            if (guest && guest.brain == Hold) Free();
            if (guest && (guest.Using || guest.wantsOut)) guest.hurry = 1.35f; // yoldaysa hızını masaya kadar korur
            if (host) { host.hurry = 1; StaffFloor.EndHosting(host); }
            (host, guest, who, chair) = (null, null, null, null);
        }
        void Free() { guest.brain = guest.floorMind; guest.Halt(Act.Idle, 0); }

        public void Tick(float dt)
        {
            if (host is null) return;
            total += dt;
            at += dt;
            // işten çıktı, balina gelmedi, vazgeçip gidiyor ya da herkes tünele koşuyor
            if (!host || !StaffFloor.IsHosting(host) || total > Longest || who != null && (!guest || guest.wantsOut || who.why != Leave.None)
                || Game.I.Find<SecretExit>()?.Running == true) { End(); return; }
            if (who == null) return;
            switch (step)
            {
                case Step.Meet:
                    if (!guest.enabled) { at = 0; return; } // daha basamaklarda
                    if (!Early && host.StateName == "Think" && (host.Pos - guest.Pos).sqrMagnitude < 2)
                    {
                        Go(Step.Greet);
                        host.TurnTo(guest.transform.position);
                        guest.TurnTo(host.transform.position);
                        host.body.Play(Gesture.Bow, Greet);
                    }
                    else if (Early || at > Wait) { host.hurry = guest.hurry + HostFaster; chair = Pick(); host.Halt(Act.Idle, 0); Go(Step.Walk); Free(); }
                    break;
                case Step.Greet:
                    if (at < Greet) return;
                    Go(Step.Lead);
                    host.hurry = guest.hurry + HostFaster;
                    chair = Pick();
                    host.Halt(Act.Idle, 0);
                    break;
                case Step.Lead:
                    if (at < Ahead) return;
                    Go(Step.Walk);
                    Free();
                    break;
                case Step.Walk:
                    if (guest.seat is { item: not null } s && s != chair && s.spec.kind == SeatKind.Table) { chair = s; host.Halt(Act.Idle, 0); } // başka yere oturacak
                    if (guest.Using) { End(); return; }
                    if (chair == null || guest.seat != chair || host.StateName != "Think" || !Beside(host.Pos)) return;
                    if (guest.StateName != "SitDown" && (guest.Pos - chair.Behind).sqrMagnitude > Near * Near) return;
                    Go(Step.Chair);
                    held = true;
                    host.TurnTo(chair.Pos);
                    host.body.HoldChair(chair.Pos + Vector3.up * (chair.Height + .34f), ChairSeconds);
                    break;
                case Step.Chair:
                    if (at >= ChairSeconds) End();
                    break;
            }
        }
        const float ChairSeconds = 2;
        /// Bu karşılamada sandalye tutuldu mu (testler)?
        internal bool Held => held;

        /// Balinanın masasında boş yer. Kesin yerini kendisi seçer; değişirse müdür de oraya döner.
        Seat Pick()
        {
            if (who.table == null || !World.I.items.TryGetValue(who.table.id, out var item) || !item) return null;
            Seat best = null;
            foreach (var s in item.seats)
                if (s.spec.kind == SeatKind.Table && !s.user && Agent.Reachable(s) && (best == null || Far(s) < Far(best))) best = s;
            return best;
        }
        float Far(Seat s) => (s.Behind - guest.Pos).sqrMagnitude;
        bool Beside(Vector2 p) => (p - new Vector2(chair.Pos.x, chair.Pos.z)).sqrMagnitude < 1;

        /// Müdür boş kaldıkça sorar: nereye?
        void Think(Agent a)
        {
            if (step is Step.Meet && HatchView.I)
            {
                var hole = HatchView.I.At;
                if (Mathf.Abs((a.Pos - hole).magnitude - Aside) < .3f) { a.Halt(Act.Idle, .3f); a.TurnTo(new Vector3(hole.x, 0, hole.y)); return; }
                if (Spot(hole, Aside, default, out var by) && a.GoExactly(by, Act.Idle, .2f, new Vector3(hole.x, 0, hole.y))) return;
            }
            else if (step is Step.Lead or Step.Walk && chair != null && !Beside(a.Pos))
            {
                // sandalyenin iki yanından biri: balinanın geldiği yeri kapatmaz
                Vector2 seat = new(chair.Pos.x, chair.Pos.z), back = (chair.Behind - seat).normalized;
                if (Spot(seat, .68f, back, out var by) && a.GoExactly(by, Act.Idle, .2f, chair.Pos)) return;
            }
            a.Halt(Act.Idle, .2f);
        }

        /// c'nin çevresinde a'ya en yakın boş yer. back doluysa yalnız o yönün çaprazları: tam arkası ve önü değil.
        bool Spot(Vector2 c, float far, Vector2 back, out Vector2 best)
        {
            best = default;
            float near = float.MaxValue;
            int region = Mathf.Max(1, Nav.Region(C.DoorInside));
            for (int i = 0; i < 16; i++)
            {
                float turn = i * Mathf.PI / 8;
                var way = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                if (back != default && Vector2.Dot(way, back) is < .1f or > .75f) continue;
                var p = c + way * far;
                float d = (p - host.Pos).sqrMagnitude;
                if (d >= near || !Nav.IsFree(p) || Nav.Region(p) != region || !C.Clear(p, .4f, host)) continue;
                (best, near) = (p, d);
            }
            return near < float.MaxValue;
        }
    }
}
