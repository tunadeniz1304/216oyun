using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    /// Kaç misafir ve personel olacağını yönetir; boş koltukları ve görevleri dağıtır.
    public partial class Crowd : MonoBehaviour
    {
        public static Crowd I;
        public readonly List<Agent> all = new(); readonly List<Seat> tmp = new(); readonly List<(Seat seat, int weight)> weightedSeats = new(); readonly Dictionary<Role, int> count = new(); float spawnIn; bool warm;
        void Awake() => I = this;
        static World W => World.I;
        public Vector2 DoorInside => new(-W.data.room.w / 2 + .5f, 0); public Vector2 DoorOutside => new(HallPlan.DoorX(W.data) - 1.2f, 0);
        public int Count(Role r) { int n = 0; foreach (var a in all) if (a.role == r && !a.wantsOut) n++; return n; }
        public int SeatedGuests { get { int n = 0; foreach (var a in all) if (a.role == Role.Guest && a.Seated) n++; return n; } }

        static Role RoleOf(SeatKind k) => k switch { SeatKind.Dealer => Role.Dealer, SeatKind.Cashier => Role.Cashier, SeatKind.Bartender => Role.Bartender, SeatKind.Pianist => Role.Pianist, SeatKind.Singer => Role.Singer, _ => Role.Guest };

        void Update()
        {
            if (W == null || W.items == null) return; spawnIn -= Sim.Dt; if (spawnIn > 0 || Sim.Speed == 0 && warm) return; spawnIn = warm ? .45f : 0;
            var p = W.data.people; count.Clear();
            if (!GameMode.HouseEdge) foreach (var it in W.items.Values) foreach (var s in it.seats) if (s.IsStaff && Agent.Reachable(s)) { var r = RoleOf(s.spec.kind); count[r] = count.GetValueOrDefault(r) + 1; }
            count[Role.Guest] = GameMode.GuestTarget(p.guests); count[Role.Waiter] = p.waiters; count[Role.Guard] = p.guards; bool spawned = false;
            for (var r = Role.Guest; r <= Role.Singer; r++)
            {
                if (GameMode.HouseEdge && r != Role.Guest) continue; // House Edge personelini StaffFloor getirir, kasiyer de işe alınır (#693)
                int want = count.GetValueOrDefault(r), have = Count(r); if (have > want) { for (int i = all.Count - 1; i >= 0 && have > want; i--) if (all[i].role == r && !all[i].wantsOut) { all[i].wantsOut = true; if (r != Role.Guest && all[i].Using) all[i].StandUp(); have--; } }
                else if (r != Role.Guest || !spawned) { int n = warm ? 1 : Mathf.CeilToInt((want - have) * (r == Role.Guest ? .8f : 1)); for (int i = 0; i < n && have < want; i++, have++) { Spawn(r, !warm); spawned = true; } }
            }
            if (GameMode.HouseEdge) Tycoon.StaffFloor.Sync(!warm);
            warm = true;
        }

        void Spawn(Role r, bool inside, Look? look = null, bool cruise = false)
        {
            if (r == Role.Bartender && Story.Rise && Story.I.d.hasan == 3) look = Look.Of(Who.Hasan);
            var at = DoorOutside; if (inside && W.nav.RandomFree(W.nav.Region(DoorInside), out var p)) at = p; else inside = false;
            var a = new GameObject(r.ToString()).AddComponent<Agent>(); a.transform.SetParent(transform); a.Init(r, at, inside, look); all.Add(a);
            if (!inside && r == Role.Guest) Tycoon.Surroundings.Arrive(a, cruise);
            if (!inside || r is Role.Waiter or Role.Guard) return; var s = r == Role.Guest ? Random.value < .7f ? PickSeat(a) : null : PickPost(r); if (s != null) a.StartAt(s);
        }
        /// House Edge: krupiyesi olmayan masa kapalıdır, VIP masası da burayı soranlara (Hasan Amca) değildir; koltuğu verilmez.
        static bool Closed(PlacedItem it) => GameMode.HouseEdge && (Tycoon.Game.I.Find<Tycoon.Staff>()?.OutOfUse(it.data) != null || Tycoon.VipRoom.Holds(it.data));
        /// Hikâye karakteri kapıdan girer.
        public Agent Send(Role r, Look? look = null, bool cruise = false) { if (r == Role.Guest && look == null) { look = nextLook; nextLook = null; } Spawn(r, false, look, cruise); return all[^1]; }
        /// Müşteri kapıdan değil, içeride at'te belirir (tünelden gelen balina, #933).
        public Agent SendInside(Vector2 at)
        {
            var a = new GameObject(nameof(Role.Guest)).AddComponent<Agent>();
            a.transform.SetParent(transform);
            a.Init(Role.Guest, at, true, nextLook);
            nextLook = null;
            all.Add(a);
            return a;
        }
        /// Sıradaki müşterinin görünüşü: bir kere kullanılır (House Edge müşteri tipleri).
        public Look? nextLook;
        public Seat FreeSeat(string type) { foreach (var it in W.items.Values) if (it.data.type == type && !Closed(it)) foreach (var s in it.seats) if (!s.user && !s.IsStaff && Agent.Reachable(s)) return s; return null; }
        public Seat GameSeat() { tmp.Clear(); foreach (var it in W.items.Values) if (Economy.IsGame(it.data) && !Closed(it)) foreach (var s in it.seats) if (!s.user && !s.IsStaff && Agent.Reachable(s)) tmp.Add(s); return tmp.Count > 0 ? tmp[Random.Range(0, tmp.Count)] : null; }
        public Seat CashierSpot() { Seat best = null; foreach (var it in W.items.Values) foreach (var s in it.seats) if (s.spec.kind == SeatKind.Stand && !s.user && (best == null || Random.value < .5f) && Agent.Reachable(s)) best = s; return best; }
        public Seat SlotNear(Vector2 p, float r) { foreach (var it in W.items.Values) if (it.data.type == "slot") foreach (var s in it.seats) if (!s.user) { var q = s.Pos; if ((new Vector2(q.x, q.z) - p).sqrMagnitude < r * r) return s; } return null; }
        /// byDoor: kapıdan kendi yürüyüp çıktı. House Edge'de kaldırımda uzaklaşır, kalabalıktan o an düşer.
        public void Gone(Agent a, bool byDoor = false) { if (a.seat != null) { a.seat.user = null; a.seat = null; } all.Remove(a); Forget(a); if (byDoor && (a.role == Role.Guest || Tycoon.StaffFloor.WentHome && a.worker != null) && Tycoon.Surroundings.WalkOff(a)) return; Destroy(a.gameObject); }
        public void Clear() { foreach (var a in all) { if (a.seat != null) a.seat.user = null; Destroy(a.gameObject); } all.Clear(); cells.Clear(); warm = false; nextLook = null; }

        public Seat PickSeat(Agent a)
        {
            weightedSeats.Clear(); int total = 0;
            foreach (var it in W.items.Values) if (!Closed(it)) foreach (var s in it.seats) if (!s.user && !s.IsStaff && s.spec.kind != SeatKind.Stall && !(GameMode.Playing && s.spec.kind == SeatKind.Stand && it.data.type == "cashier"))
            {
                int w = s.spec.kind switch { SeatKind.Table => 4, SeatKind.Slot => 3, SeatKind.Bar => 2, SeatKind.Stand => 1, _ => 1 };
                weightedSeats.Add((s, w)); total += w;
            }
            for (int t = 0; t < 8 && weightedSeats.Count > 0 && total > 0; t++)
            {
                int pick = Random.Range(0, total), idx = 0;
                for (int i = 0; i < weightedSeats.Count; i++) { pick -= weightedSeats[i].weight; if (pick < 0) { idx = i; break; } }
                var (s, w) = weightedSeats[idx];
                if (Agent.Reachable(s)) return s;
                total -= w;
                int last = weightedSeats.Count - 1;
                weightedSeats[idx] = weightedSeats[last];
                weightedSeats.RemoveAt(last);
            }
            return null;
        }
        public Seat PickPost(Role r) { foreach (var it in W.items.Values) foreach (var s in it.seats) if (!s.user && s.IsStaff && RoleOf(s.spec.kind) == r && Agent.Reachable(s)) return s; return null; }
        public Agent PickCustomer() { int n = 0; Agent r = null; foreach (var a in all) if (a.role == Role.Guest && a.Seated && Random.Range(0, ++n) == 0) r = a; return r; }
        public bool HasPlayers(PlacedItem it) { foreach (var s in it.seats) if (s.spec.kind == SeatKind.Table && s.user && s.user.Seated) return true; return false; }

        public Vector2 Separation(Agent me, Vector2 dir)
        {
            var push = Vector2.zero; foreach (var o in all) { if (o == me || o.Using) continue; var d = me.Pos - o.Pos; float m = d.sqrMagnitude; if (m > .2f || m < 1e-5f) continue; float dist = Mathf.Sqrt(m); var side = new Vector2(dir.y, -dir.x); push += (side * .7f + d / dist * .5f) * (1 - dist / .45f); }
            return Vector2.ClampMagnitude(push, .8f);
        }
    }
}
