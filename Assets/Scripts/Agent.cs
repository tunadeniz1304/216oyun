using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    /// Salondaki bir insan: nereye gideceğine karar verir, yürür, oturur, oynar.
    public partial class Agent : MonoBehaviour
    {
        enum St { Enter, Think, Walk, SitDown, Use, StandUp, Leave, Exit }
        public Role role; public PersonBody body; public Seat seat; public bool wantsOut;
        public Tycoon.Worker worker; // House Edge çalışanı; müşteride ve eski modlarda null
        public Vector2? waitAt; // doluysa içeri girmez, burada bekler (House Edge kapı kuyruğu)
        St st; float timer, vary, speed, lastSpeed; readonly List<Vector2> path = new(); int pi, navSeen; Vector2 pos, goal; float yaw, lerp, yaw0; Vector3 from; System.Action arrive; int stuck; int visits;
        // hikâye modu
        public System.Action<Agent> brain; public float wallet, bet, net, drunk, hurry = 1; public bool counter, spotted; float betIn, sad, duckFor; bool cashing, cashed, tempted, hushed; CapsuleCollider col;
        /// Silah sesinde müşteri yere kapaklanır (#1262).
        public void Duck(float seconds) { duckFor = Mathf.Max(duckFor, seconds); if (body) body.duck = true; }
        static Crowd C => Crowd.I; static NavGrid Nav => World.I.nav;
        public bool Seated => st == St.Use && seat != null && (seat.spec.height > .1f || seat.spec.kind == SeatKind.Table); public bool Using => st == St.Use && seat != null; public Vector2 Pos => pos;
        static readonly string[] StateNames = { "Enter", "Think", "Walk", "SitDown", "Use", "StandUp", "Leave", "Exit" };
        public string StateName => StateNames[(int)st];
        internal System.Action<Agent> floorMind;
        internal bool WaitingOnFloor => st == St.Think && body.act is Act.Idle or Act.Look;
        public bool WatchingTable { get; internal set; }
        internal void StopWatching()
        {
            if (!WatchingTable) return;
            WatchingTable = false;
            Halt(Act.Idle, 0);
        }

        public void Init(Role r, Vector2 at, bool inside, Look? look = null)
        {
            role = r; body = gameObject.AddComponent<PersonBody>(); body.Init(look ?? Look.For(r)); vary = body.look.build == Build.None ? Random.Range(.93f, 1.05f) : Random.Range(.88f, 1.1f); speed = Random.Range(.88f, 1.12f); pos = at; yaw = 90; st = inside ? St.Think : St.Enter; navSeen = World.I.NavVersion; visits = Random.Range(3, 8); Apply(0);
            bet = GameMode.GuestBet(); wallet = bet * Random.Range(12f, 28f); col = gameObject.AddComponent<CapsuleCollider>(); col.radius = .26f; col.height = 1.4f; col.center = new Vector3(0, .75f, 0); col.isTrigger = true; col.enabled = GameMode.InNight;
            if (!inside) AtTheDoor();
        }

        /// Kaldırımdan gelen müşteri: at'te belirir (bir anda değil, büyüyerek), önce to'ya yürür, sonra kapıdan girer. first: to'dan önce basacağı yerler (arabadan inen, #922).
        public void ComeFrom(Vector2 at, Vector2 to, List<Vector2> first = null) { pos = at; via = to; grow = .05f; lastScale = -1f; Spread(); if (first != null) { pos = at; road = first; } Apply(0); transform.localScale = Vector3.one * grow; }
        Vector2? via; List<Vector2> road; float grow = 1, lastScale = -1f; Seat lastSeat; Vector2 lastSeatPos;

        /// Oyun açılırken yürümeden doğrudan yerine geçer.
        public void StartAt(Seat s) { seat = s; s.user = this; SetUseAct(); st = St.Use; timer = role == Role.Guest ? Random.Range(6f, 40f) : float.MaxValue; cheer = Random.Range(6f, 20f); transform.position = s.Pos; pos = new Vector2(s.Pos.x, s.Pos.z); if (C) C.Moved(this); }

        float MaxSpeed => World.I.data.people.speed * speed * (role == Role.Guard ? .8f : role == Role.Waiter ? 1.15f : 1) * hurry * (worker != null && Tycoon.Fatigue.On ? Tycoon.Fatigue.Walk : 1);

        void Update() { if (!body || !body.Still(Sim.Dt)) Step(Sim.Dt); }
        /// Bir kare. Testler zamanı buradan ilerletir.
        public void Step(float dt)
        {
            if (unborn && !Born(dt)) return;
            grow = Mathf.MoveTowards(grow, 1, dt * 3);
            float targetScale = vary * World.I.data.people.height * grow;
            if (!Mathf.Approximately(lastScale, targetScale)) { lastScale = targetScale; transform.localScale = Vector3.one * targetScale; }
            if (col.enabled != GameMode.InNight) col.enabled = GameMode.InNight;
            if (dt <= 0) return;
            if (duckFor > 0) { duckFor -= dt; body.duck = duckFor > 0; if (duckFor > 0) return; }
            if (GameMode.Dark) { if (st == St.Use) body.act = body.seated ? Act.Sit : Act.Idle; else if (st is not (St.SitDown or St.StandUp)) body.act = Act.Idle; if (st is not (St.SitDown or St.StandUp)) { hushed = true; return; } } else if (hushed) { hushed = false; if (st == St.Use) SetUseAct(); } timer -= dt; drunk -= dt; sad -= dt; lingers -= dt; if (GameMode.HouseEdge) Notice(dt);
            if (navSeen != World.I.NavVersion && st is St.Think or St.Walk or St.Leave && navSeen != World.I.NavVersion) { navSeen = World.I.NavVersion; if (!Nav.IsFree(pos) && Nav.Nearest(pos, 4, out var q)) { pos = q; Apply(0); } if (st is St.Walk or St.Leave) { if (seat != null) goal = Approach(seat); if (!Nav.FindPath(pos, goal, path)) GiveUp(); else pi = 0; } }
            if ((held is not null || holder || toss >= 0) && Escort(dt)) return;
            switch (st)
            {
                case St.Enter: if (HeldUp(dt) || StandsBack(dt)) break; if (road is { Count: > 0 }) { MoveTo(road[0], dt * 1.6f); if ((pos - road[0]).sqrMagnitude < .06f) road.RemoveAt(0); break; } if (waitAt is { } w) { Wait(w, dt); break; } if (via is { } v) { MoveTo(v, dt * 1.6f); if ((pos - v).sqrMagnitude < .06f) via = null; break; } { var inside = Lane(C.DoorInside); MoveTo(inside, dt); if (GameMode.HouseEdge ? pos.x > inside.x - .15f : (pos - inside).sqrMagnitude < .02f) { st = St.Think; timer = 0; } break; }
                case St.Think: body.act = body.act is Act.Look or Act.Note or Act.Fight or Act.Fix or Act.Sweep or Act.Post or Act.Cheer or Act.Tend ? body.act : Act.Idle; body.seated = false; if (timer <= 0) Decide(); break;
                case St.Walk: case St.Leave: if (cashing && !tempted && !GameMode.HouseEdge && Tempt()) break; if (Follow(dt)) { var a = arrive; arrive = null; if (st == St.Leave) st = St.Exit; else { st = St.Think; timer = .2f; } a?.Invoke(); } break;
                case St.SitDown:
                    {
                        if (GameMode.HouseEdge && body.look.figure != null)
                        {
                            bool sitSeat = seat.spec.height > .1f;
                            lerp += dt / (sitSeat ? .7f : .45f);
                            float p = Mathf.Clamp01(lerp);
                            float turn = Mathf.SmoothStep(0, 1, Mathf.Clamp01(p / (sitSeat ? .3f : 1f)));
                            float k = sitSeat ? Mathf.SmoothStep(0, 1, Mathf.Clamp01((p - .25f) / .75f)) : Mathf.SmoothStep(0, 1, p);
                            transform.position = Vector3.Lerp(from, seat.Pos, k);
                            yaw = Mathf.LerpAngle(yaw0, seat.Yaw, turn);
                            transform.rotation = Quaternion.Euler(0, yaw, 0);
                            body.seatHeight = seat.Height / Mathf.Max(.3f, transform.localScale.y);
                            body.act = Act.Idle; body.seated = false;
                            body.tipsy = drunk > 0f ? 1f : 0f; body.rising = 0f;
                            body.sitting = sitSeat ? p : -1f;
                            if (lerp >= 1f)
                            {
                                body.sitting = sitSeat ? 1f : -1f;
                                SetUseAct(); st = St.Use;
                                if (cashing && GameMode.HouseEdge) Tycoon.CashLine.Arrived(this);
                                timer = role == Role.Guest ? cashing ? 2.4f : Random.Range(14f, 42f) * Story.StayFactor : role == Role.Rich ? 45 : float.MaxValue;
                                cheer = Random.Range(6f, 20f); betIn = Random.Range(.8f, 2.5f);
                            }
                            break;
                        }
                        lerp += dt / .45f; float kOld = Mathf.SmoothStep(0, 1, lerp); var pOld = Vector3.Lerp(from, seat.Pos, kOld); transform.position = pOld; yaw = Mathf.LerpAngle(yaw0, seat.Yaw, kOld); transform.rotation = Quaternion.Euler(0, yaw, 0); if (lerp >= .35f) SetUseAct(); if (lerp >= 1) { st = St.Use; if (cashing && GameMode.HouseEdge) Tycoon.CashLine.Arrived(this); timer = role == Role.Guest ? cashing ? 2.4f : Random.Range(14f, 42f) * Story.StayFactor : role == Role.Rich ? 45 : float.MaxValue; cheer = Random.Range(6f, 20f); betIn = Random.Range(.8f, 2.5f); }
                        break;
                    }
                case St.Use: Use(dt); break;
                case St.StandUp:
                    {
                        if (GameMode.HouseEdge && body.look.figure != null)
                        {
                            bool sitSeat = body.sitting > 0f || body.rising > 0f || body.seated;
                            if (lerp <= 0f) body.standFrom = body.sitting >= 0f ? Mathf.Clamp01(body.sitting) : body.seated ? 1f : 0f;
                            lerp += dt / (sitSeat ? .55f : .4f);
                            float p = Mathf.Clamp01(lerp), k = Mathf.SmoothStep(0, 1, p);
                            body.act = Act.Idle; body.seated = false;
                            body.tipsy = drunk > 0f ? 1f : 0f;
                            if (sitSeat) { body.rising = p; body.sitting = body.standFrom * (1f - p); }
                            else { body.rising = 0f; body.sitting = -1f; }
                            transform.position = Vector3.Lerp(from, new Vector3(goal.x, 0, goal.y), k);
                            if (lerp >= 1f) { body.sitting = -1f; body.rising = 0f; pos = goal; st = St.Think; timer = .1f; }
                            break;
                        }
                        lerp += dt / .4f; float kOld = Mathf.SmoothStep(0, 1, lerp); body.act = Act.Idle; body.seated = false; transform.position = Vector3.Lerp(from, new Vector3(goal.x, 0, goal.y), kOld); if (lerp >= 1) { pos = goal; st = St.Think; timer = .1f; }
                        break;
                    }
                case St.Exit: { var o = Lane(C.DoorOutside); MoveTo(o, dt); if (GameMode.HouseEdge ? pos.x < o.x + .15f : (pos - o).sqrMagnitude < .02f) C.Gone(this, true); break; }
            }
        }

        /// Kapının önünde sırada durur, yüzü kapıda. Beklerken gönderilirse oradan döner gider.
        void Wait(Vector2 w, float dt)
        {
            via = null; if (wantsOut) { st = St.Exit; return; } // kuyruktan çıkan kaldırıma dönmez, doğru kapıya yürür
            if ((pos - w).sqrMagnitude > .001f) { MoveTo(w, dt); return; }
            body.act = Act.Idle; lastSpeed = 0; var d = C.DoorInside - pos; yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 1 - Mathf.Exp(-6 * dt)); Apply(dt);
        }

        float cheer;
        void Use(float dt)
        {
            if (seat == null) { st = St.Think; lastSeat = null; return; }
            var sp = new Vector2(seat.Pos.x, seat.Pos.z);
            if (lastSeat != seat || lastSeatPos != sp || !Mathf.Approximately(yaw, seat.Yaw))
            {
                transform.position = seat.Pos; yaw = seat.Yaw; transform.rotation = Quaternion.Euler(0, yaw, 0);
                lastSeat = seat; lastSeatPos = sp;
            }
            body.seatHeight = seat.Height / Mathf.Max(.3f, transform.localScale.y); if (cheer < 0 || !GameMode.Playing) cheer -= dt;
            if (GameMode.InNight && role is Role.Guest or Role.Rich && GameMode.InNight && seat.spec.kind is SeatKind.Table or SeatKind.Slot && GameMode.InNight && (betIn -= dt) <= 0) { betIn = Economy.BetEvery * Random.Range(.8f, 1.2f); GameMode.Bet(this, seat.item); if (seat == null) return; }
            if (sad > 0 && cheer >= 0) { body.act = Act.Sad; return; } if (body.act == Act.Sad) SetUseAct();
            if (cheer < 0 && seat.spec.kind is SeatKind.Table or SeatKind.Slot && cheer < 0) { body.act = Act.Cheer; if (cheer < -joy) { cheer = Random.Range(12f, 40f); joy = ShortJoy; SetUseAct(); } } else if (seat.spec.kind == SeatKind.Dealer) body.act = C.HasPlayers(seat.item) ? Act.Deal : Act.Idle;
            if (role is Role.Guest or Role.Rich && !Rejoicing && (up || timer <= 0 && !Awaited || wantsOut && !cashing) && !Lingering) StandUp();
        }

        /// Bar tezgâhının üstü (ItemShapes.Bar).
        void SetUseAct()
        {
            body.seated = seat.spec.height > .1f; body.seatHeight = seat.Height / Mathf.Max(.3f, transform.localScale.y);
            body.counter = seat.spec.kind == SeatKind.Bartender && Bars.Is(seat.item.data.type) ? Shapes.BarTop * seat.item.data.scale : 0;
            body.barTop = seat.spec.kind == SeatKind.Bar ? Shapes.BarTop * seat.item.data.scale : 0;
            body.act = seat.spec.kind switch { SeatKind.Table => seat.item.data.type == PlinkoBoard.Key ? Act.Look : Act.PlayTable, SeatKind.Slot => Act.PlaySlot, SeatKind.Bar => Act.Drink, SeatKind.Lounge => !seat.item ? Act.Sit : Tycoon.Pastimes.ActOf(seat.item.data.type, seat.item.seats.IndexOf(seat)), SeatKind.Dealer => Act.Deal, SeatKind.Cashier or SeatKind.Bartender => Act.Tend, SeatKind.Pianist => Act.Piano, SeatKind.Singer => Act.Sing, _ => Act.Look };
        }

        /// Büyük kazancına sevinen, kim kaldırırsa kaldırsın önce sevincini bitirir.
        public void StandUp()
        {
            up = Rejoicing || Tycoon.PlinkoCrowd.Falling(this); if (up) return; // plinkoda topu yere inmeden gitmez
            lastSeat = null;
            if (seat != null) { goal = Approach(seat); seat.user = null; seat = null; } else if (!Nav.Nearest(new Vector2(transform.position.x, transform.position.z), 4, out goal)) goal = pos;
            from = transform.position; pos = goal; lerp = 0; st = St.StandUp;
        }

        /// Eşya silindiğinde ya da değiştiğinde çağrılır.
        public void LoseSeat()
        {
            seat = null; lastSeat = null; up = false; if (st is St.Use or St.SitDown) { var p = new Vector2(transform.position.x, transform.position.z); if (!Nav.Nearest(p, 4, out goal)) goal = p; from = transform.position; lerp = 0; st = St.StandUp; } else if (st == St.Walk) { path.Clear(); st = St.Think; timer = Random.Range(.2f, .8f); arrive = null; }
        }

        internal static Vector2 Approach(Seat s)
        {
            if (s.item && s.item.data.type == Tycoon.RoundBoothPack.Id)
            {
                var entry = s.item.transform.TransformPoint(new Vector3(Mathf.Sign(s.spec.pos.x) * .48f, 0, -.68f));
                return new Vector2(entry.x, entry.z);
            }
            var p = s.Pos; var back = Quaternion.Euler(0, s.Yaw, 0) * Vector3.back * (s.spec.height > .1f ? .5f : .3f); var w = new Vector2(p.x + back.x, p.z + back.z); return Nav.Nearest(w, s.IsStaff ? 4 : 1.6f, out var q, Nav.Region(C.DoorInside)) ? q : w;
        }
        public static bool Reachable(Seat s)
        {
            if (s.blocked) return false;
            if (s.item && (s.item.data.type is Bars.Glass or Tycoon.RoundBoothPack.Id) && Tycoon.Game.I?.OutOfUse(s.item.data) != null) return false;
            int ver = World.I.NavVersion, reg = Mathf.Max(1, Nav.Region(C.DoorInside));
            if (s.navVer == ver && s.navRegion == reg) return s.navReachable;
            s.navVer = ver; s.navRegion = reg;
            if (s.item && s.item.data.type == Tycoon.RoundBoothPack.Id) return s.navReachable = Nav.Region(Approach(s)) == reg;
            var p = s.Pos; return s.navReachable = Nav.Nearest(new Vector2(p.x, p.z), s.IsStaff ? 4 : 1.6f, out _, reg);
        }

        void Decide()
        {
            if (wantsOut) { GoOut(); return; }
            if (WatchingTable) { timer = .2f; return; } // sırasını NightFloor söyler
            if (brain != null) { brain(this); return; }
            if (worker != null && Tycoon.StaffFloor.Decide(this)) return;
            if (role is Role.Guest) { if (visits-- <= 0) { wantsOut = true; GoOut(); return; } var s = Random.value < .88f ? C.PickSeat(this) : null; if (s != null) { GoSeat(s); return; } Wander(Act.Look, 3, 8); }
            else if (role == Role.Waiter) { var p = C.PickCustomer(); if (p != null && Nav.Nearest(p.Pos2, 1.8f, out var q, Nav.Region(pos))) Go(q, () => { body.act = Act.Idle; if (p) Face(p.transform.position); timer = Random.Range(1.2f, 2.6f); }); else Wander(Act.Idle, 1, 3); }
            else if (role == Role.Guard) Wander(Act.Idle, 8, 20);
            else { var s = C.PickPost(role); if (s != null) GoSeat(s); else { wantsOut = true; GoOut(); } }
        }
        public Vector2 Pos2 => new(transform.position.x, transform.position.z);

        void Wander(Act a, float min, float max) { if (Nav.RandomFree(Nav.Region(pos), out var p)) Go(p, () => { body.act = a; timer = Random.Range(min, max); }); else timer = 1; }
        void GoSeat(Seat s) { seat = s; s.user = this; if (!Go(Approach(s), () => { st = St.SitDown; from = transform.position; yaw0 = yaw; lerp = 0; })) { s.user = null; seat = null; timer = .8f; if (role != Role.Guest) timer = 2; } }
        /// Kasaya giderken boş bir slotun yanından geçen misafir bazen dayanamaz.
        bool Tempt()
        {
            var s = C.SlotNear(pos, 1.5f); if (s == null) return false; tempted = true; if (Random.value > .45f) return false; if (seat != null) seat.user = null; seat = null; cashing = cashed = wantsOut = false; visits = 0; arrive = null; st = St.Think; Story.I.Icon(this, Ico.Seven); GoSeat(s); return true;
        }

        /// Kısa sevinç ya da üzüntü. Uzun sevinç sürerken gelen küçük kazanç onu yeniden başlatmaz.
        public void React(bool win) { if (!win) sad = 1.6f; else if (cheer >= 0 || joy <= ShortJoy) { cheer = -.01f; joy = ShortJoy; } }
        const float ShortJoy = 1.4f; float joy = ShortJoy;
        /// Büyük kazandı: sec saniye sevinir (House Edge). Çağrılsa da gitme vakti gelse de sevinci bitmeden kalkmaz.
        public void Celebrate(float sec) { cheer = -.01f; joy = sec; sad = 0; }
        bool up; bool Rejoicing => joy > ShortJoy && cheer < 0 && cheer >= -joy && st == St.Use;
        /// wait saniye sonra kısa süre p'ye bakar: oturan başını çevirir, ayaktaki olduğu yerde döner.
        public void Glance(Vector3 p, float wait, float sec) => glance = Casino.Glance.At(this, p, wait, sec);
        public bool Glancing => glance && glance.On && !glance.Casual; Glance glance;
        /// Boş duran insan p'ye döner. Yürüyen, oturan ve işi olan dönmez.
        public void TurnTo(Vector3 p) { if (st == St.Think && body.act is (Act.Look or Act.Idle)) { Face(p); timer = Mathf.Max(timer, 1.6f); } }
        /// Çay ısmarlanan misafir biraz daha oturur. Oynanan her el de buraya yazılır: House Edge'de masadan kalkmış olan bununla donup kalmaz (#559).
        public void Stay(float s) { if (st != St.Think || !GameMode.HouseEdge) timer += s; }
        /// Hesapta hâlâ oynayan masadan kalkmaz: House Edge'de kalkacağı anı süre değil gecenin hesabı söyler (#694).
        public void KeepSeat() { if (st == St.Use) timer = Mathf.Max(timer, 1); }
        public bool GoToSeat(Seat s) { if (s == null || s.user || s.blocked) return false; GoSeat(s); return seat == s; }
        public bool GoNear(Vector2 p, Act a, float sec, Vector3? face = null) => Nav.Nearest(p, 2.5f, out var q, Mathf.Max(1, Nav.Region(C.DoorInside))) && Go(q, () => { body.act = a; timer = sec; if (face is { } f) Face(f); });
        public void Halt(Act a, float sec) { if (st is St.Walk or St.Think) { WatchingTable = false; path.Clear(); arrive = null; st = St.Think; body.act = a; timer = sec; } }
        /// Elindeki işi bırakıp çıkışa yönelir.
        public void SendOut() { WatchingTable = false; wantsOut = true; cashed = true; brain = null; if (st is St.Use && Linger()) return; if (st is St.Use or St.SitDown) StandUp(); else if (st is St.Walk) { if (seat != null) { seat.user = null; seat = null; } path.Clear(); arrive = null; st = St.Think; timer = 0; } else if (st == St.Think) timer = 0; }

        void GoOut() {
            if (GameMode.HouseEdge) { if (CashFirst()) return; }
            else if (GameMode.InNight && role == Role.Guest && !cashed) { cashed = true; var s = C.CashierSpot(); if (s != null) { cashing = true; GoSeat(s); if (seat != null) return; cashing = false; } } cashing = false; TakeLane(); if (Go(Lane(C.DoorInside), null)) st = St.Leave; else { timer = 2; if (++stuck > 3) C.Gone(this); } }
        bool Go(Vector2 to, System.Action then) { if (!Nav.FindPath(pos, to, path)) return false; WatchingTable = false; goal = to; pi = 0; arrive = then; st = St.Walk; navSeen = World.I.NavVersion; stuck = 0; return true; }
        void GiveUp() { if (seat != null) { seat.user = null; seat = null; } st = St.Think; timer = Random.Range(.3f, 1); arrive = null; path.Clear(); }
        void Face(Vector3 p) { var d = p - transform.position; if (d.sqrMagnitude > .01f) faceYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; facing = 1; }
        float faceYaw, facing;
        void LateUpdate() { if (st == St.Think && facing > 0) { facing -= Sim.Dt; yaw = Mathf.LerpAngle(yaw, faceYaw, 1 - Mathf.Exp(-6 * Sim.Dt)); transform.rotation = Quaternion.Euler(0, yaw, 0); } }

        bool Follow(float dt)
        {
            if (pi >= path.Count) return true; MoveTo(path[pi], dt); if ((path[pi] - pos).sqrMagnitude < (pi == path.Count - 1 ? st == St.Leave && GameMode.HouseEdge ? .06f : .004f : .03f)) pi++; return pi >= path.Count;
        }

        void MoveTo(Vector2 to, float dt)
        {
            var d = to - pos; float dist = d.magnitude; var dir = dist > 1e-4f ? d / dist : Vector2.zero; bool edge = GameMode.HouseEdge; var push = edge ? C.Avoid(this, dir) : st is St.Walk or St.Leave ? C.Separation(this, dir) : Vector2.zero; float v = MaxSpeed, want = edge ? v * C.Room(this, dir) : v; lastSpeed = Mathf.MoveTowards(lastSpeed, want, dt * (want < lastSpeed ? 14 : 4));
            var step = dir * Mathf.Min(dist, lastSpeed * dt); var next = pos + step; var side = next + push * dt; if (push != Vector2.zero && edge) next = Pushed(next, push * dt); else if (push != Vector2.zero && Nav.IsFree(side)) next = side;
            if (edge && !Squeezing && !C.AtDoor(this) && C.Apart(this, next, v * dt) is var fix && fix != Vector2.zero) next = Pushed(next, fix);
            if (edge && !C.AtDoor(this)) Jam(dist - (to - next).magnitude, Mathf.Min(dist, v * dt), dt);
            float moved = (next - pos).magnitude; pos = next; if (dir != Vector2.zero) yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 1 - Mathf.Exp(-9 * dt)); body.act = role == Role.Waiter ? Act.Serve : Act.Walk; body.seated = false; body.walkSpeed = v; body.Step(moved, lastSpeed < v ? 1 : 0); Apply(dt);
        }
        void Apply(float dt) { transform.SetPositionAndRotation(new Vector3(pos.x, 0, pos.y), Quaternion.Euler(0, yaw, 0)); if (st is St.Think) lastSpeed = 0; if (C) C.Moved(this); }
    }
}
