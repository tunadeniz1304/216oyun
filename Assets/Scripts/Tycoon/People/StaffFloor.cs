using System;
using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    public partial class Staff
    {
        /// Boştaki en yakın çalışan, yoksa null.
        public Agent Nearest(Role r, Vector2 to) => StaffFloor.Nearest(r, to);

        /// Çalışan gider, işi yapar, done çağrılır, eski işine döner. Gidemiyorsa false.
        public bool Send(Agent a, Vector2 to, Act act, float seconds, Action done = null) => StaffFloor.Send(a, to, act, seconds, done);

        /// Gönderildiği işi hâlâ sürüyor mu? Kovulan ya da işi düşen için false.
        public bool IsBusy(Agent a) => StaffFloor.IsBusy(a);

        public override void NightStart() => StaffFloor.DropErrands();
        public override void NightEnd(NightReport report) => StaffFloor.DropErrands();
    }

    /// Çalışanların salondaki bedenleri: her kişiye bir beden, herkese bir yer.
    public static class StaffFloor
    {
        class Errand
        {
            public Vector2 at; public Act act; public float seconds; public Action done;
            public bool going; public int night; public Phase phase;
        }

        static readonly Dictionary<Agent, Errand> errands = new();
        static readonly List<Vector2> path = new();
        static readonly HashSet<Worker> present = new();

        static Crowd C => Crowd.I;
        static World W => World.I;
        static Staff S => Game.I?.Find<Staff>();

        public static void DropErrands() => errands.Clear();

        static bool Employed(Staff s, Agent a) => a.worker != null && !a.wantsOut && Has(s, a.worker);
        static bool Has(Staff s, Worker w)
        {
            if (w == StarNight.Star) return true; // bu geceki ünlü şarkıcı personel değildir ama salondadır
            foreach (var x in s.All) if (x == w) return true;
            return false;
        }

        /// Gece ya da gün değiştiyse iş düşer, done çağrılmaz.
        static bool Busy(Agent a) => errands.TryGetValue(a, out var e) && e.night == Game.I.Night && e.phase == Game.I.Phase;

        public static bool IsBusy(Agent a)
        {
            var s = S;
            return s != null && a && Employed(s, a) && Busy(a);
        }

        // ---------- bedenler ----------
        /// Her çalışana bir beden, işten çıkana çıkış. inside: kapıdan yürümeden yerinde belirir.
        public static void Sync(bool inside = false)
        {
            var s = S;
            if (s == null || Game.I.Venue == null) return;

            present.Clear();
            foreach (var a in C.all)
            {
                if (a.worker == null || a.wantsOut) continue;
                if (Has(s, a.worker)) present.Add(a.worker);
                else { errands.Remove(a); a.SendOut(); }
            }

            // yer değiştirenler koltuklarını önce bıraksın, yenisi boş bulsun
            foreach (var a in C.all)
            {
                if (!Employed(s, a) || Busy(a) || a.seat == null || a.seat == SeatFor(s, a)) continue;
                a.seat.user = null;
                a.LoseSeat();
            }

            foreach (var w in s.All) if (!present.Contains(w)) Spawn(s, w, inside);
            if (StarNight.Star is { } star && !present.Contains(star)) Spawn(s, star, inside);

            foreach (var a in C.all)
            {
                if (!Employed(s, a) || Busy(a) || a.seat != null) continue;
                var seat = SeatFor(s, a);
                if (seat != null && !seat.user && a.StateName is "Think" or "Walk") a.Halt(Act.Idle, 0); // hemen yerine gitsin
            }
        }

        static void Spawn(Staff s, Worker w, bool inside)
        {
            var at = C.DoorOutside;
            if (inside && W.nav.RandomFree(W.nav.Region(C.DoorInside), out var p)) at = p;
            else inside = false;

            var a = new GameObject(w.role).AddComponent<Agent>();
            a.transform.SetParent(C.transform);
            a.worker = w;
            a.Init(w.Role, at, inside, w.MakeLook());
            C.all.Add(a);

            var seat = inside ? SeatFor(s, a) : null;
            if (seat != null && !seat.user) a.StartAt(seat);
        }

        /// Çalışanın olması gereken koltuk; ayakta çalışıyorsa null.
        static Seat SeatFor(Staff s, Agent a)
        {
            switch (a.worker.Role)
            {
                case Role.Dealer:
                    if (a.worker.table == 0 || !W.items.TryGetValue(a.worker.table, out var table)) return null;
                    foreach (var seat in table.seats)
                        if (seat.spec.kind == SeatKind.Dealer) return Agent.Reachable(seat) ? seat : null;
                    return null;
                case Role.Bartender: return Post(a, SeatKind.Bartender, SeatKind.Bartender);
                case Role.Singer when !a.worker.pianist && StarNight.Star is { } star && a.worker != star: return null; // mikrofon bu gece ünlünün
                case Role.Singer: { var kind = a.worker.pianist ? SeatKind.Pianist : SeatKind.Singer; return Post(a, kind, kind); }
                default: return null;
            }
        }

        static Seat Post(Agent a, SeatKind kind, SeatKind other)
        {
            if (a.seat != null && (a.seat.spec.kind == kind || a.seat.spec.kind == other)) return a.seat;
            foreach (var wanted in new[] { kind, other })
                foreach (var it in W.items.Values)
                    foreach (var seat in it.seats)
                        if (seat.spec.kind == wanted && !seat.user && Agent.Reachable(seat)) return seat;
            return null;
        }

        // ---------- ne yapacak ----------
        /// Agent karar verirken sorar. false: eski davranış sürsün (garson, güvenlik).
        public static bool Decide(Agent a)
        {
            var s = S;
            if (s == null) return false;

            if (errands.TryGetValue(a, out var e))
            {
                if (Busy(a) && Has(s, a.worker)) { Run(a, e); return true; }
                errands.Remove(a);
            }

            switch (a.worker.Role)
            {
                case Role.Waiter:
                case Role.Guard:
                    return false;
                case Role.Dealer:
                case Role.Bartender:
                case Role.Singer:
                    var seat = SeatFor(s, a);
                    if (seat != null) { if (!a.GoToSeat(seat)) a.Halt(Act.Idle, 2); }
                    else if (a.worker.Role == Role.Dealer) ByTheDoor(a, Place(s, a), Act.Look, Random(3, 6));
                    else Stroll(a, Act.Look, 3, 8);
                    return true;
                case Role.Doorman:
                    ByTheDoor(a, -1 - Place(s, a) % 2, Act.Post, Random(8, 14));
                    return true;
                case Role.Janitor:
                    Stroll(a, Act.Sweep, 3, 6);
                    return true;
                case Role.Accountant when Vault() is { } boxes:
                    // kasaların önünde sayım yapar
                    var spot = new Vector2(boxes.xMin - .35f, Random(boxes.yMin + .3f, boxes.yMax - .2f));
                    if (!a.GoNear(spot, Act.Note, Random(8, 16), new Vector3(boxes.center.x, 0, spot.y))) Stroll(a, Act.Look, 4, 10);
                    return true;
                default:
                    Stroll(a, Act.Look, 4, 10);
                    return true;
            }
        }

        /// Kasa odasındaki kiralık kasaların yeri. Oda yoksa null.
        static Rect? Vault() => W.data.rooms.Find(z => z.Is(RoomKind.Vault)) is { } z ? RoomFixtures.Boxes(z) : null;

        static float Random(float min, float max) => UnityEngine.Random.Range(min, max);

        /// Aynı işi yapıp masası olmayanlar arasında kaçıncı? Kimse kimsenin üstünde beklemesin.
        static int Place(Staff s, Agent a)
        {
            int n = 0;
            foreach (var w in s.All)
            {
                if (w == a.worker) break;
                if (w.Role == a.worker.Role && w.table == 0) n++;
            }
            return n;
        }

        /// Kapının içinde yan yana bekleme yerleri, dörtten sonrası arka sıraya; eksi numara kapının öbür yanı.
        static void ByTheDoor(Agent a, int slot, Act act, float seconds)
        {
            float side = slot >= 0 ? .9f + slot % 4 * .55f : slot == -1 ? -.9f : -1.45f;
            var spot = C.DoorInside + new Vector2(.2f + Mathf.Max(0, slot / 4) * .55f, side);
            var outside = new Vector3(C.DoorOutside.x, 0, C.DoorOutside.y);
            if (!a.GoNear(spot, act, seconds, act == Act.Post ? outside : null)) a.Halt(Act.Idle, 2);
        }

        static void Stroll(Agent a, Act act, float min, float max)
        {
            if (!W.nav.RandomFree(W.nav.Region(a.Pos), out var p) || !a.GoNear(p, act, Random(min, max))) a.Halt(Act.Idle, 2);
        }

        // ---------- gönderme ----------
        public static Agent Nearest(Role r, Vector2 to)
        {
            var s = S;
            Agent best = null;
            if (s == null) return null;
            foreach (var a in C.all)
                if (Employed(s, a) && a.worker.Role == r && !Busy(a) && (best == null || (a.Pos - to).sqrMagnitude < (best.Pos - to).sqrMagnitude)) best = a;
            return best;
        }

        public static bool Send(Agent a, Vector2 to, Act act, float seconds, Action done)
        {
            var s = S;
            if (s == null || !a || !Employed(s, a) || Busy(a)) return false;
            if (!W.nav.Nearest(to, 2.5f, out var at, Mathf.Max(1, W.nav.Region(C.DoorInside))) || !W.nav.FindPath(a.Pos, at, path)) return false;

            errands[a] = new Errand { at = at, act = act, seconds = seconds, done = done, night = Game.I.Night, phase = Game.I.Phase };
            if (a.seat != null) { a.seat.user = null; a.LoseSeat(); }
            else a.Halt(Act.Idle, 0);
            return true;
        }

        /// Gidiyorsa vardığında işi yapar; süre dolunca Agent yine sorar.
        static void Run(Agent a, Errand e)
        {
            if (!e.going)
            {
                if (a.GoNear(e.at, e.act, e.seconds)) e.going = true;
                else errands.Remove(a);
            }
            else if ((a.Pos - e.at).sqrMagnitude > .09f) e.going = false; // yolda kaldı, yeniden
            else
            {
                errands.Remove(a);
                a.Halt(Act.Idle, .1f);
                e.done?.Invoke();
            }
        }
    }
}
