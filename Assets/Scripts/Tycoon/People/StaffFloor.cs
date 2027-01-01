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
            public bool going, parting; public int night; public Phase phase;
        }

        /// Garsonun misafire içki götürme takibi.
        class DrinkOrder
        {
            public Guest guest;
            public Agent target;
            public Action serve;
            public Vector2 at;
            public bool going, giving, toast; // toast: ikram sırasında yoldaydı, alan bardağı kaldırır (#919)
            public RoomZone kitchen; public Vector2? fetching; public bool plated; public float waits = -1; // yemek (#1005): nereden alınır, pencereye gidiyor, tepside
            public int retries;
            public int night;
            public Phase phase;
        }

        static readonly Dictionary<Agent, Errand> errands = new();
        static readonly Dictionary<Agent, DrinkOrder> drinks = new();
        /// Bardak almaya bara giden garson ve varacağı yer.
        static readonly Dictionary<Agent, Vector2> refills = new();
        /// İkram dağıtan garson ve bardak bekleyenler (#919).
        class Treat { public readonly List<Agent> guests = new(); public bool going, giving; public float until; }
        static readonly Dictionary<Agent, Treat> treats = new();
        static readonly List<Vector2> path = new();
        static readonly HashSet<Worker> present = new();

        static Crowd C => Crowd.I;
        static World W => World.I;
        static Staff S => Game.I?.Find<Staff>();

        public static void DropErrands() { errands.Clear(); drinks.Clear(); refills.Clear(); treats.Clear(); (host, hosting) = (null, null); }

        // ---------- karşılama (#933) ----------
        /// Balinayı karşılayan müdür ve ne yapacağını söyleyen (WhaleWelcome). O sırada meşgul sayılır.
        static Agent host; static Action<Agent> hosting;
        internal static bool IsHosting(Agent a) => a && a == host && S is { } s && Employed(s, a);
        /// Yerinden kalkar, ne yapacağını step söyler. Meşgulse false.
        internal static bool StartHosting(Agent a, Action<Agent> step)
        {
            if (S is not { } s || !a || !Employed(s, a) || Busy(a)) return false;
            (host, hosting) = (a, step);
            if (a.seat != null) { a.seat.user = null; a.LoseSeat(); }
            else a.Halt(Act.Idle, 0);
            return true;
        }
        /// İşine döner.
        internal static void EndHosting(Agent a)
        {
            if (!a || a != host) return;
            (host, hosting) = (null, null);
            a.Halt(Act.Idle, 0);
        }

        static bool Employed(Staff s, Agent a) => a.worker != null && !a.wantsOut && Has(s, a.worker);
        static bool Has(Staff s, Worker w)
        {
            if (w == StarNight.Star) return true; // bu geceki ünlü şarkıcı personel değildir ama salondadır
            foreach (var x in s.All) if (x == w) return true;
            return false;
        }

        /// Gece ya da gün değiştiyse iş düşer, done çağrılmaz.
        static bool HasDrink(Agent a) => drinks.TryGetValue(a, out var d) && d.night == Game.I.Night && d.phase == Game.I.Phase;
        static bool Busy(Agent a) => a == host || (errands.TryGetValue(a, out var e) && e.night == Game.I.Night && e.phase == Game.I.Phase) || HasDrink(a);

        public static bool IsBusy(Agent a)
        {
            var s = S;
            return s != null && a && Employed(s, a) && Busy(a);
        }

        /// Personel listesindeki durum (#783). Idle: işi ya da müşterisi yok. Active: yerinde çalışıyor. Busy: gönderildiği işte ya da siparişte.
        public enum Doing { Idle, Active, Busy }

        /// Çalışanın şu anki durumu. Gece değilse ya da salonda bedeni yoksa null.
        public static Doing? DoingOf(Worker w)
        {
            if (w == null || !C || Game.I == null || Game.I.Phase != Phase.Night) return null;
            var a = C.all.Find(x => x && x.worker == w && !x.wantsOut);
            if (!a) return null;
            if (IsBusy(a)) return Doing.Busy;
            switch (w.Role)
            {
                case Role.Dealer: return a.Using && a.seat != null && a.seat.item.seats.Exists(s => !s.IsStaff && s.user) ? Doing.Active : Doing.Idle;
                case Role.Bartender: case Role.Cashier: case Role.Singer: return a.Using ? Doing.Active : Doing.Idle;
                case Role.Waiter: case Role.Technician: return Doing.Idle; // sipariş ya da arıza bekler
                default: return Doing.Active;
            }
        }

        public static bool IsServingDrink(Agent a) => S != null && a && Employed(S, a) && HasDrink(a);
        public static int ActiveDrinkOrders => drinks.Count;
        internal static bool ExpectingDrink(Guest guest)
        {
            foreach (var order in drinks.Values) if (order.guest == guest) return true;
            return false;
        }

        // ---------- bedenler ----------
        /// 1. mekânda gece bitince personel de duraktan evine gider (#925). Yalnız bedenleri: kadro, moral ve maaş bunu bilmez. Sabah hepsi yerindedir.
        public static bool WentHome => homeNight >= 0 && Game.I is { Phase: Phase.Report } g && g.Night == homeNight;
        static int homeNight = -1;
        /// Rapor açılınca çıkarlar: kapanışta çıkınca kapıda müşteriye takılıyor, kapanış yarım saniye uzuyordu (ölçüldü).
        internal static void GoHome()
        {
            if (Game.I is not { Venue: { tier: 1 }, OnBoat: false } g || !C || !Surroundings.I) return;
            homeNight = g.Night;
            foreach (var a in C.all.ToArray()) if (a.worker != null && !a.wantsOut) { a.SendOut(); a.hurry = 1.3f; }
        }
        internal static void Morning()
        {
            if (homeNight < 0) return;
            homeNight = -1;
            if (!C) return;
            foreach (var a in C.all.ToArray()) if (a.worker != null && a.wantsOut) C.Gone(a); // hâlâ yolda olan
            Sync(true);
        }

        static readonly HashSet<Worker> employedSet = new();
        /// Her çalışana bir beden, işten çıkana çıkış. inside: kapıdan yürümeden yerinde belirir.
        public static void Sync(bool inside = false)
        {
            var s = S;
            if (s == null || Game.I.Venue == null || WentHome) return;

            employedSet.Clear();
            foreach (var w in s.All) employedSet.Add(w);
            var star = StarNight.Star;
            if (star != null) employedSet.Add(star);

            present.Clear();
            foreach (var a in C.all)
            {
                if (a.worker == null || a.wantsOut) continue;
                if (employedSet.Contains(a.worker)) present.Add(a.worker);
                else { errands.Remove(a); drinks.Remove(a); DropTreat(a); a.SendOut(); }
            }

            // yer değiştirenler koltuklarını önce bıraksın, yenisi boş bulsun
            foreach (var a in C.all)
            {
                if (a.worker == null || a.wantsOut || !employedSet.Contains(a.worker) || Busy(a) || a.seat == null || a.seat == SeatFor(s, a)) continue;
                a.seat.user = null;
                a.LoseSeat();
            }

            foreach (var w in s.All) if (!present.Contains(w)) Spawn(s, w, inside);
            if (star != null && !present.Contains(star)) Spawn(s, star, inside);

            foreach (var a in C.all)
            {
                if (a.worker == null || a.wantsOut || !employedSet.Contains(a.worker) || Busy(a) || a.seat != null) continue;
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
                    if (a.seat != null && a.seat.item == table) return Agent.Reachable(a.seat) ? a.seat : null;
                    var stands = table.seats.FindAll(s => s.spec.kind == SeatKind.Dealer);
                    if (stands.Count == 1) return Agent.Reachable(stands[0]) ? stands[0] : null;
                    return stands.Find(s => !s.user && Agent.Reachable(s)); // iki krupiyeli masada boş olan yer
                case Role.Bartender: return Post(a, SeatKind.Bartender, SeatKind.Bartender);
                case Role.Cashier:
                    if (a.worker.table == 0 || !W.items.TryGetValue(a.worker.table, out var desk)) return null;
                    if (a.seat != null && a.seat.item == desk) return a.seat;
                    foreach (var post in desk.seats) if (post.spec.kind == SeatKind.Cashier && !post.user && Agent.Reachable(post)) return post;
                    return null;
                case Role.Singer when !a.worker.pianist && StarNight.Star is { } star && a.worker != star: return null; // mikrofon bu gece ünlünün
                case Role.Singer: { var kind = a.worker.pianist ? SeatKind.Pianist : SeatKind.Singer; return Post(a, kind, kind); }
                case Role.Manager: return OfficeChair(a);
                case Role.Guard:
                    if (!s.Watching(a.worker) || !W.items.TryGetValue(a.worker.table, out var cameras) || Game.I.OutOfUse(cameras.data) != null) return null;
                    foreach (var chair in cameras.seats) if (chair.spec.kind == SeatKind.Guard && (a.seat == chair || !chair.user && Agent.Reachable(chair))) return chair;
                    return null;
                default: return null;
            }
        }

        /// Müdür odasının koltuğu eşya değil, odanın parçasıdır (#845). Tektir: ikinci müdür salonda dolaşır.
        static readonly Seat armchair = new() { spec = new SeatSpec { kind = SeatKind.Lounge, height = RoomFixtures.OfficeSeatHeight } };
        static Seat OfficeChair(Agent a)
        {
            if (W.data.rooms.Find(z => z.Is(RoomKind.Office)) is not { } zone || Building.IsFlooded(RoomKind.Office) || Rooms.Unfinished(zone)) return null;
            var at = RoomFixtures.OfficeChair(zone);
            armchair.spec.pos = new Vector3(at.x, 0, at.y);
            return a.seat == armchair || !armchair.user && Agent.Reachable(armchair) ? armchair : null;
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

            if (IsHosting(a)) { hosting(a); return true; }
            if (errands.TryGetValue(a, out var e))
            {
                if (Busy(a) && Has(s, a.worker)) { Run(a, e); return true; }
                errands.Remove(a);
            }

            if (drinks.TryGetValue(a, out var d))
            {
                if (HasDrink(a) && Has(s, a.worker)) { RunDrink(a, d); return true; }
                drinks.Remove(a);
            }

            if (ChipCount.Decide(a)) return true; // gece sonu fişleri sayar (#1002)

            switch (a.worker.Role)
            {
                case Role.Waiter:
                    a.body.Cover(false); // yarıda kalan yemek siparişi (#1005)
                    if (Serve(a) || Refill(a)) return true;
                    if (StaffAlert.On(a.worker)) Stroll(a, Act.Idle, 1.1f, 1.8f); // gergin gecede oyalanmaz (#924)
                    else Stroll(a, Act.Idle, 1.5f, 3.5f);
                    return true;
                case Role.Guard:
                    if (SeatFor(s, a) is not { } screens) return false;
                    if (!a.GoToSeat(screens)) a.Halt(Act.Idle, 2);
                    return true;
                case Role.Dealer:
                case Role.Bartender:
                case Role.Singer:
                case Role.Cashier:
                    var seat = SeatFor(s, a);
                    if (seat != null) { if (!a.GoToSeat(seat)) a.Halt(Act.Idle, 2); }
                    else if (a.worker.Role is Role.Dealer or Role.Cashier) ByTheDoor(a, Place(s, a), Act.Look, Random(3, 6));
                    else Stroll(a, Act.Look, 3, 8);
                    return true;
                case Role.Doorman:
                    ByTheDoor(a, -1 - Place(s, a) % 2, Act.Post, StaffAlert.On(a.worker) ? Random(16, 26) : Random(8, 14));
                    return true;
                case Role.Janitor:
                    if (CartTow.Fetch(a)) return true; // önce arabasını alır (#999)
                    Stroll(a, Act.Sweep, 3, 6);
                    return true;
                case Role.Accountant when Vault() is { } boxes:
                    // kasaların önünde sayım yapar; defteri kameradan görünsün diye yarım döner
                    var spot = CountingSpot(boxes);
                    if (!a.GoNear(spot, Act.Note, Random(8, 16), Beside(spot, 1, -1))) Stroll(a, Act.Look, 4, 10);
                    return true;
                case Role.Manager:
                    // müdür odası varsa masasında oturur (#845)
                    if (SeatFor(s, a) is { } own) { if (!a.GoToSeat(own)) a.Halt(Act.Idle, 2); return true; }
                    // eski mekânı telefonla ve evraktan izler, arada salona bir göz atar
                    if (a.body.act != Act.Note && Desk(a) is { } desk && a.GoNear(desk, Act.Note, Random(10, 16), Beside(desk, -.15f, -1))) return true;
                    Stroll(a, Act.Look, 3, 6);
                    return true;
                default:
                    Stroll(a, Act.Look, 4, 10);
                    return true;
            }
        }

        /// Kasa odasındaki kiralık kasaların yeri. Oda yoksa null.
        static Rect? Vault() => W.data.rooms.Find(z => z.Is(RoomKind.Vault) && !Rooms.Unfinished(z)) is { } z ? RoomFixtures.Boxes(z) : null;

        static Vector3 Beside(Vector2 p, float x, float z) => new(p.x + x, 0, p.y + z);

        /// Kiralık kasaların önünde, önü kapanmayan yerlerden biri. Hepsi kapalıysa en açığı.
        public static Vector2 CountingSpot(Rect boxes)
        {
            Vector2 pick = default; float least = float.MaxValue; int n = 0;
            for (float y = boxes.yMin + .3f; y <= boxes.yMax - .1f; y += .1f)
            {
                var p = new Vector2(boxes.xMin - .4f, y);
                if (!W.nav.IsFree(p)) continue;
                float h = Mathf.Max(0, Around(p));
                if (h < least) { pick = p; least = h; n = 1; }
                else if (h == least && UnityEngine.Random.Range(0, ++n) == 0) pick = p;
            }
            return n > 0 ? pick : new Vector2(boxes.xMin - .4f, boxes.center.y);
        }

        /// Kapının takı ve gelenler müdürü saklar: bu kadar uzakta durur (metre). Öneri.
        const float DoorArch = 3;
        /// Müdürün işini yaptığı yer: kasa bankosunun, çelik kasanın ya da sayım masasının yanı, olmazsa salonda açık bir nokta. Hepsi kameradan görünür. Yoksa null.
        public static Vector2? Desk(Agent a)
        {
            int region = W.nav.Region(a.Pos); var boxes = Vault(); // kiralık kasaların önü muhasebecinin
            bool Good(Vector2 p) => W.nav.IsFree(p) && !(boxes is { } b && p.x > b.xMin - .9f && p.x < b.xMax && p.y > b.yMin - .4f && p.y < b.yMax + .4f) && W.nav.Region(p) == region && Around(p) <= 0 && (p - C.DoorInside).sqrMagnitude > DoorArch * DoorArch;

            var desks = new List<Obb>(); var seats = new List<Seat>();
            foreach (var item in W.items.Values) if (item && item.data.type is "cashier" or "safe") { desks.Add(item.Footprint); seats.AddRange(item.seats); }
            foreach (var z in W.data.rooms) if (z.Is(RoomKind.Vault) && !Rooms.Unfinished(z) && RoomFixtures.CountingTable(z) is { } t) desks.Add(Obb.Of(t.center, 0, Vector2.zero, t.size));

            Vector2? best = null; float near = float.MaxValue;
            foreach (var r in desks)
                foreach (var p in new[] { r.c + r.ax * (r.h.x + .4f), r.c - r.ax * (r.h.x + .4f), r.c + r.ay * (r.h.y + .4f), r.c - r.ay * (r.h.y + .4f) })
                {
                    float d = (p - a.Pos).sqrMagnitude;
                    if (d < near && Good(p) && !seats.Exists(s => (new Vector2(s.Pos.x, s.Pos.z) - p).sqrMagnitude < .3f)) (best, near) = (p, d);
                }
            for (int i = 0; i < 12 && best == null; i++) if (W.nav.RandomFree(region, out var q) && Good(q)) best = q;
            return best;
        }

        /// Varınca bir karış oynasa da görünsün: p'nin çevresindeki en kapalı yer.
        static float Around(Vector2 p) { const float Slack = .2f; return Mathf.Max(Hidden(p), Mathf.Max(Mathf.Max(Hidden(p + Vector2.up * Slack), Hidden(p - Vector2.up * Slack)), Mathf.Max(Hidden(p + Vector2.right * Slack), Hidden(p - Vector2.right * Slack)))); }

        /// p'de ayakta duranın elleri, kameranın ilk açısında önündeki eşyanın ne kadar altında kalır? 0 ve altı: görünür.
        public static float Hidden(Vector2 p)
        {
            const float Hands = .55f; float worst = -1, rise = Mathf.Tan(IsoCamera.Pitch * Mathf.Deg2Rad);
            var toCamera = new Vector2(-1, -1).normalized; p += new Vector2(.12f, -.12f); // elleri önündedir, ekranın sağına bakar
            foreach (var item in W.items.Values)
            {
                if (!item || item.built == null || Catalog.Get(item.data.type).wall) continue;
                float top = item.built.height * item.data.scale; var area = item.Footprint;
                for (float d = .1f; Hands + d * rise < top; d += .1f)
                    if (area.Contains(p + toCamera * d)) { worst = Mathf.Max(worst, top - Hands - d * rise); break; }
            }
            return worst;
        }

        /// Kamera masasının görevlisi koltuğuna oturdu mu? Ekranlar o zaman yanar.
        public static bool WatcherSeated(Game g) => g != null && g.Phase == Phase.Night && C && SecurityRoom.Watcher(g) is { } w && C.all.Exists(a => a && a.worker == w && a.Using && a.seat.spec.kind == SeatKind.Guard);

        /// Tezgâhının başındaki barmen, yoksa null.
        public static Agent Barman() => C ? C.all.Find(a => a && a.worker != null && a.Using && a.body.AtBar) : null;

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
                if (Employed(s, a) && a.worker.Role == r && !Busy(a) && !s.Watching(a.worker) && (best == null || (a.Pos - to).sqrMagnitude < (best.Pos - to).sqrMagnitude)) best = a;
            return best;
        }

        public static bool Send(Agent a, Vector2 to, Act act, float seconds, Action done)
        {
            var s = S;
            if (s == null || !a || !Employed(s, a) || Busy(a)) return false;
            if (!W.nav.Nearest(to, 2.5f, out var at, Mathf.Max(1, W.nav.Region(C.DoorInside))) || !W.nav.FindPath(a.Pos, at, path)) return false;

            DropTreat(a);
            a.LetGo();
            if (act != Act.Fix) seconds /= Staff.Pace(a.worker); // tamir süresini Wear hesapladı
            errands[a] = new Errand { at = at, act = act, seconds = seconds, done = done, night = Game.I.Night, phase = Game.I.Phase };
            if (a.seat != null) { a.seat.user = null; a.LoseSeat(); }
            else a.Halt(Act.Idle, 0);
            return true;
        }

        /// Garsonun misafire içki götürme siparişi. Garson yoksa false: içki hemen satılır.
        public static bool OrderDrink(Guest guest, int pay, Action serve) => Order(guest, pay, serve, null);
        /// Yemek siparişi (#1005): garson mutfağın penceresinden kapaklı tabağı alıp götürür. Garson ya da yol yoksa false: yemek hemen satılır.
        public static bool OrderFood(Guest guest, int pay, Action serve) =>
            W && W.data.rooms.Find(z => z.Is(RoomKind.Kitchen)) is { } kitchen && Kitchen.Open && Order(guest, pay, serve, kitchen);
        static bool Order(Guest guest, int pay, Action serve, RoomZone kitchen)
        {
            var s = S; if (s == null || !C || !W || W.nav == null || Game.I == null || guest == null || guest.why != Leave.None || pay <= 0) return false;
            var target = Game.I.Find<NightFloor>()?.BodyOf(guest);
            if (!target || target.wantsOut) return false;
            var waiter = Nearest(Role.Waiter, target.Pos2);
            if (!waiter) return false;
            int region = Mathf.Max(1, W.nav.Region(C.DoorInside));
            if (!W.nav.Nearest(target.Pos2, 1.8f, out var at, region) || !W.nav.FindPath(waiter.Pos, at, path)) return false;

            DropTreat(waiter); // gerçek sipariş ikramdan önce gelir
            target.StopWatching();
            drinks[waiter] = new DrinkOrder { guest = guest, target = target, serve = serve, kitchen = kitchen, at = at, night = Game.I.Night, phase = Game.I.Phase };
            if (waiter.seat != null) { waiter.seat.user = null; waiter.LoseSeat(); }
            else waiter.Halt(Act.Idle, 0);
            if (kitchen != null) Game.I.Find<Kitchen>()?.Call(waiter);
            if (kitchen == null && Barman() is { } b && b) b.body.Mix(guest.no % PersonBody.FullTray); // sipariş barda da görünür
            return true;
        }

        /// Garson içki siparişini götürür; misafir gittiyse sipariş düşer.
        static void RunDrink(Agent a, DrinkOrder d)
        {
            if (!d.target || d.target.wantsOut || d.guest.why != Leave.None)
            {
                drinks.Remove(a);
                a.body.PutBack();
                a.body.Cover(false);
                a.Halt(Act.Idle, .1f);
                return;
            }
            if (d.kitchen != null && !d.plated && FetchPlate(a, d)) return; // önce mutfağın penceresine uğrar
            if (!d.going)
            {
                if (d.kitchen == null && a.body.TrayGlasses == 0 && Refill(a)) return; // tepsi boş: önce bara uğrar
                int region = Mathf.Max(1, W.nav.Region(C.DoorInside));
                if (W.nav.Nearest(d.target.Pos2, 1.8f, out var at, region) && a.GoNear(at, Act.Idle, .3f, d.target.transform.position))
                {
                    d.at = at;
                    d.going = true;
                    refills.Remove(a);
                }
                else
                {
                    drinks.Remove(a);
                    a.body.Cover(false);
                    a.Halt(Act.Idle, .2f);
                    if (d.kitchen != null) d.serve?.Invoke(); // masaya yol yok: yemek yine satılır, müşteri beklemez
                }
                return;
            }
            // Misafir uzağa taşındıysa birkaç kez yeniden yol al.
            if ((a.Pos - d.target.Pos2).sqrMagnitude > 2.4f * 2.4f && d.retries < 2)
            {
                d.retries++;
                d.going = d.giving = false;
                a.body.PutBack();
                RunDrink(a, d);
                return;
            }
            if (d.kitchen != null)
            {
                // Kapağı kaldırır, tabak masaya geçer.
                float lift = GiveSeconds / Staff.Pace(a.worker);
                if (!d.giving)
                {
                    d.giving = true;
                    a.TurnTo(d.target.transform.position);
                    a.body.Play(Gesture.Give, lift);
                    Game.I.Find<Kitchen>()?.Lay(a, d.target, lift);
                    d.target.TurnTo(a.transform.position);
                    a.Halt(Act.Idle, lift);
                    return;
                }
                drinks.Remove(a);
                bool hadCover = a.body.Covered;
                a.body.Cover(false);
                if (hadCover) Sfx.Now("cloche", a.transform.position, ClocheLoud);
                a.Halt(Act.Idle, .1f);
                d.serve?.Invoke();
                return;
            }
            // Garson misafire vardı: tepsiden bardağı alıp uzatır, sonra içki teslim edilir.
            float give = GiveSeconds / Staff.Pace(a.worker);
            if (!d.giving)
            {
                d.giving = true;
                a.body.LiftGlass(give);
                d.target.TurnTo(a.transform.position);
                d.target.body.TakeFrom(a.body, give);
                a.Halt(Act.Idle, give * PersonBody.MeetAt);
                return;
            }
            drinks.Remove(a);
            a.body.HandTo(d.target.body);
            if (d.toast) d.target.body.Play(Gesture.Toast, PersonBody.ToastSeconds);
            a.Halt(Act.Idle, give * (1 - PersonBody.MeetAt));
            d.serve?.Invoke();
        }

        /// Bardağı uzatma hareketinin süresi. Öneri.
        public const float GiveSeconds = 1.3f;
        /// Kapaklı tepsinin kapağı kalkarken çıkan kısık ses (#1173).
        const float ClocheLoud = .4f;

        // ---------- ikram (#919) ----------
        /// İkramda garsonun gideceği en uzak misafir, metre. Ötekiler kendi bardağını kaldırır.
        const float TreatReach = 7;
        /// Garson bu sürede yetişemezse bekleyen kendi bardağını kaldırır, saniye.
        const float TreatWait = 9;
        /// Boştaki garsonlar tepsilerindeki bardakları yakınlarındakilere dağıtır, siparişte olanın yakına götürdüğü bardak da ikramdan sayılır.
        /// Yalnız görüntüdür: ikram dağıtan boşta sayılır, sipariş gelince bırakır.
        /// Dönen: bardağı garsondan alacak olanlar.
        internal static HashSet<Agent> ServeRound(List<Agent> guests)
        {
            var served = new HashSet<Agent>(); var s = S;
            if (s == null || !C) return served;
            foreach (var (a, d) in drinks) if (a && HasDrink(a) && guests.Contains(d.target) && (d.target.Pos2 - a.Pos).sqrMagnitude < TreatReach * TreatReach) { d.toast = true; served.Add(d.target); }
            foreach (var a in C.all)
            {
                if (!Employed(s, a) || a.worker.Role != Role.Waiter || Busy(a) || a.seat != null || a.StateName is not ("Think" or "Walk")) continue;
                var t = new Treat { until = Game.I.Clock + TreatWait };
                while (t.guests.Count < a.body.TrayGlasses)
                {
                    Agent best = null; float near = TreatReach * TreatReach;
                    foreach (var g in guests) if (!served.Contains(g) && g.StateName != "Walk" && (g.Pos2 - a.Pos).sqrMagnitude is var d && d < near) (best, near) = (g, d);
                    if (!best) break;
                    t.guests.Add(best); served.Add(best);
                }
                if (t.guests.Count == 0) continue;
                treats[a] = t;
                a.Halt(Act.Idle, 0);
            }
            return served;
        }
        /// Sıradaki misafire gider, bardağını uzatır; misafir alınca kaldırır. false: ikram yok ya da bitti.
        static bool Serve(Agent a)
        {
            if (!treats.TryGetValue(a, out var t)) return false;
            if (!t.giving && (Game.I.Clock > t.until || a.body.TrayGlasses == 0)) { DropTreat(a); return false; }
            float give = GiveSeconds / Staff.Pace(a.worker);
            while (t.guests.Count > 0)
            {
                var g = t.guests[0];
                if (t.giving && !g) { a.body.PutBack(); t.giving = false; } // misafir bu arada çıktı
                if (t.giving)
                {
                    a.body.HandTo(g.body);
                    g.body.Play(Gesture.Toast, PersonBody.ToastSeconds);
                    t.guests.RemoveAt(0); t.giving = t.going = false;
                    a.Halt(Act.Idle, give * (1 - PersonBody.MeetAt));
                    return true;
                }
                if (g && !g.wantsOut && g.StateName != "Walk" && (g.Pos2 - a.Pos).sqrMagnitude < 2.4f * 2.4f && g.body.Doing is Gesture.None or Gesture.Win or Gesture.Lose)
                {
                    t.giving = true;
                    a.TurnTo(g.transform.position);
                    a.body.LiftGlass(give);
                    g.TurnTo(a.transform.position);
                    g.body.TakeFrom(a.body, give);
                    a.Halt(Act.Idle, give * PersonBody.MeetAt);
                    return true;
                }
                if (g && !g.wantsOut && !t.going && W.nav.Nearest(g.Pos2, 1.8f, out var at, Mathf.Max(1, W.nav.Region(C.DoorInside))) && a.GoNear(at, Act.Idle, 0, g.transform.position)) { t.going = true; return true; }
                t.guests.RemoveAt(0); t.going = false; // yetişemedi: kendi bardağını kaldırır
                if (g) NightFloor.Toast(g);
            }
            treats.Remove(a);
            return false;
        }
        /// Garsonun daha önemli işi çıktı: bekleyenler kendi bardağını kaldırır.
        static void DropTreat(Agent a)
        {
            if (!treats.Remove(a, out var t)) return;
            a.body.PutBack();
            foreach (var g in t.guests) if (g) NightFloor.Toast(g);
        }

        /// Eksilen tepsiyi barda doldurur. false: tepsi dolu, garson işine baksın.
        static bool Refill(Agent a)
        {
            if (refills.Remove(a, out var spot) && (a.Pos - spot).sqrMagnitude < .09f)
            {
                a.body.FillTray();
                if (Barman() is { } b && b) b.body.ClearBar();
                return false;
            }
            if (a.body.TrayGlasses == PersonBody.FullTray) return false;

            PlacedItem bar = null;
            foreach (var p in W.items.Values)
                if (p && Bars.CanServe(p.data) && (!bar || (Edge(p, a.Pos) - a.Pos).sqrMagnitude < (Edge(bar, a.Pos) - a.Pos).sqrMagnitude)) bar = p;
            int region = Mathf.Max(1, W.nav.Region(C.DoorInside));
            if (!bar) { a.body.FillTray(); return false; }
            bool reach = W.nav.Nearest(Edge(bar, a.Pos), 2.5f, out var at, region);
            if (Window(a, bar, region) is { } front && (!reach || Way(a.Pos, front.at) <= Way(a.Pos, at)) && a.GoExactly(front.at, Act.Idle, WindowGlasses.Seconds, front.face))
            {
                refills[a] = front.at;
                WindowGlasses.Put(a, front.at, front.zone);
                return true;
            }
            if (reach && a.GoNear(at, Act.Idle, 1, bar.transform.position))
            {
                refills[a] = at;
                return true;
            }
            a.body.FillTray(); // bara yol yok
            return false;
        }

        /// Garson mutfaktan tabak almaya mı gidiyor?
        internal static bool FetchesFood(Agent a) => drinks.TryGetValue(a, out var d) && d.kitchen != null && !d.plated;
        /// Garson mutfağın penceresine gider, tabağı alınca true yerine false döner: yoluna devam eder. Pencereye yol yoksa tabağı olduğu yerde alır.
        static bool FetchPlate(Agent a, DrinkOrder d)
        {
            if (d.fetching is { } spot && (a.Pos - spot).sqrMagnitude < .09f)
            {
                // Aşçı tabağı pencereden uzatır (#1172).
                if (d.waits < 0) d.waits = Game.I.Clock;
                if (Game.I.Find<Kitchen>()?.HandTo(a, Game.I.Clock - d.waits) == false) { a.Halt(Act.Idle, .1f); return true; }
                d.plated = true; a.body.Cover(true); return false;
            }
            if (d.fetching == null && Front(a, d.kitchen, Mathf.Max(1, W.nav.Region(C.DoorInside))) is { } front && a.GoExactly(front.at, Act.Idle, WindowGlasses.Seconds, front.face))
            {
                d.fetching = front.at;
                return true;
            }
            d.plated = true;
            a.body.Cover(true);
            return false;
        }

        /// Bar kendi odasındaysa servis penceresinin salondaki önü (#1002): garson odaya girmeden bardağını alır. Önü doluysa null.
        static (Vector2 at, Vector3 face, RoomZone zone)? Window(Agent a, PlacedItem bar, int region)
        {
            if (W.data.rooms.Find(z => z.Is(RoomKind.Bar)) is not { } zone || Rooms.Unfinished(zone) || !HallPlan.Of(zone).Contains(new Vector2(bar.data.x, bar.data.z))) return null;
            return Front(a, zone, region);
        }
        /// Odanın servis penceresinin salondaki önünde boş bir yer, yoksa null.
        static (Vector2 at, Vector3 face, RoomZone zone)? Front(Agent a, RoomZone zone, int region)
        {
            (Vector2 at, float far)? best = null;
            foreach (float side in new[] { 0, .4f, -.4f, .8f, -.8f })
            {
                if (Mathf.Abs(side - RoomFixtures.Along(zone, RoomFixtures.AtWindow(zone, side, 0))) > .5f) continue; // pencereye eli yetişmez
                var p = RoomFixtures.AtWindow(zone, side, WindowGap);
                if (!W.nav.IsFree(p) || W.nav.Region(p) != region || !C.Clear(p, .45f, a)) continue;
                float far = (p - a.Pos).sqrMagnitude;
                if (best == null || far < best.Value.far) best = (p, far);
            }
            if (best is not { } b) return null;
            var c = RoomFixtures.AtWindow(zone, RoomFixtures.Along(zone, b.at), 0);
            return (b.at, new Vector3(c.x, 0, c.y), zone);
        }
        /// Garsonun duvarın ortasına uzaklığı, metre.
        const float WindowGap = .42f;
        /// a'dan b'ye yürünecek yol, metre. Yol yoksa sonsuz.
        static float Way(Vector2 a, Vector2 b)
        {
            if (!W.nav.FindPath(a, b, path)) return float.PositiveInfinity;
            float sum = 0;
            foreach (var p in path) { sum += (p - a).magnitude; a = p; }
            return sum;
        }
        /// Garson bardak almaya gidiyor ya da alıyor.
        internal static bool AtWindow(Agent a) => refills.ContainsKey(a);
        /// F1: boştaki bir garsonun tepsisi eksilir, pencereye gider.
        internal static bool TryWindow()
        {
            if (S is not { } s || !C) return false;
            foreach (var a in C.all)
            {
                if (!Employed(s, a) || a.worker.Role != Role.Waiter || Busy(a) || a.seat != null || treats.ContainsKey(a) || refills.ContainsKey(a) || a.StateName is not ("Think" or "Walk")) continue;
                foreach (var p in W.items.Values)
                    if (p && Bars.CanServe(p.data) && Window(a, p, Mathf.Max(1, W.nav.Region(C.DoorInside))) != null) { a.body.EmptyTray(); a.Halt(Act.Idle, 0); return true; }
            }
            return false;
        }

        /// Eşyanın p'ye en yakın kenarı.
        static Vector2 Edge(PlacedItem item, Vector2 p)
        {
            var r = item.Footprint;
            var d = p - r.c;
            return r.c + r.ax * Mathf.Clamp(Vector2.Dot(d, r.ax), -r.h.x, r.h.x) + r.ay * Mathf.Clamp(Vector2.Dot(d, r.ay), -r.h.y, r.h.y);
        }

        /// Kapıcı müşteriye döner, eliyle durdurup dışarıyı gösterir. Başka işi varsa bakmaz.
        public static void TurnAway(Worker w, Agent guest)
        {
            var a = C ? C.all.Find(x => x.worker == w) : null;
            if (!a || !guest || a.wantsOut || Busy(a) || a.StateName is not ("Think" or "Walk")) return;
            a.Halt(Act.Look, StopSeconds);
            a.body.Play(Gesture.Stop, StopSeconds);
            a.body.StoppedGuest = guest.body.Drawn ? guest.body : null;
            // müşteri uzanan avucun önüne kadar gelir: kapının sütunu ikisini örtmesin, kapıcı yerinden kaymasın (#766)
            var spot = a.Pos + new Vector2(StopGap, 0);
            if (a.body.Drawn && guest.body.Drawn && guest.GoNear(spot, Act.Idle, StopSeconds * .5f, a.transform.position))
            {
                a.TurnTo(new Vector3(spot.x, 0, spot.y));
                return;
            }
            a.TurnTo(guest.transform.position);
            guest.Halt(Act.Idle, StopSeconds * .6f);
            guest.TurnTo(a.transform.position);
        }
        public const float StopSeconds = 2.4f, StopGap = .56f;

        /// Fedai, masadan kaldırdığı kişiyi kapıya kadar tutar (#929). Fedai boşta sayılır: yeni iş gelirse bırakır, öteki kendi çıkar.
        public static void Escort(Agent guard, Agent guest)
        {
            if (!guard || !guest || !guest.wantsOut || !Employed(S, guard) || Busy(guard)) return;
            guard.TakeOut(guest);
        }

        /// Çalışan masadaki kavgaya (1.2) mı gönderildi?
        static bool Brawl(Agent a)
        {
            if (Game.I.Find<Events>() is { } events) foreach (var live in events.Lives) if (live.helper == a && live.what.Id == "1.2") return true;
            return false;
        }
        /// Kavga edenlerin arasına girer, kollarını açıp ikisini de geri iter.
        static void Part(Agent a, Errand e)
        {
            if (Game.I.Find<Events>()?.Find("1.2") is BrawlEvent fight && fight.Separate(a, e.seconds)) return;
            var axis = Vector2.right;
            foreach (var f in C.all)
            {
                if (!f || f == a || f.body.act != Act.Fight || (f.Pos - e.at).sqrMagnitude > 1) continue;
                var away = f.Pos - e.at; away = away.sqrMagnitude < .01f ? Vector2.right : away.normalized; axis = away;
                bool moved = false;
                foreach (int turn in new[] { 0, 35, -35, 70, -70 }) // arkası kapalıysa çapraz çekilir
                {
                    var side = Quaternion.Euler(0, 0, turn) * away; var to = e.at + new Vector2(side.x, side.y) * PartGap;
                    if (W.nav.IsFree(to) && f.GoNear(to, Act.Idle, e.seconds + 4, a.transform.position)) { moved = true; break; }
                }
                if (!moved) f.Halt(Act.Idle, e.seconds + 4);
            }
            var front = new Vector2(axis.y, -axis.x); if (front.x + front.y > 0) front = -front; // yüzü kameraya
            a.Halt(Act.Idle, e.seconds);
            a.TurnTo(Beside(a.Pos, front.x, front.y));
            a.body.Play(Gesture.Part, Mathf.Max(e.seconds, 1.6f));
        }
        /// Ayrılanların fedaiye uzaklığı (metre). Öneri.
        const float PartGap = .62f;

        /// Gidiyorsa vardığında işi yapar; süre dolunca Agent yine sorar.
        static void Run(Agent a, Errand e)
        {
            if (!e.going)
            {
                e.parting = false;
                if (a.GoNear(e.at, e.act, Brawl(a) ? 0 : e.seconds)) e.going = true;
                else errands.Remove(a);
            }
            else if ((a.Pos - e.at).sqrMagnitude > .09f) e.going = false; // yolda kaldı, yeniden
            else if (!e.parting && Brawl(a)) { e.parting = true; Part(a, e); }
            else
            {
                errands.Remove(a);
                a.Halt(Act.Idle, .1f);
                e.done?.Invoke();
            }
        }
    }
}
