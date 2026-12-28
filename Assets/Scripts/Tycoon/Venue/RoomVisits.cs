using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Casino.Tycoon
{
    /// Müşteriler gece bara, tuvalete ve kahvehaneye uğrar, sahnede biri varsa onu seyreder, ışıklı pistte sırayla dans eder (#606), müzik kutusu ya da tablo gibi süslerin önünde durur (#914). Yalnız görüntüdür: gecenin hesabına (NightSim) karışmaz.
    /// Salon yoksa ve gece atlanırken NightFloor'un bedenleri de yoktur, hiçbir şey olmaz.
    public class RoomVisits : GameSystem
    {
        public override int Order => 20; // bedenler oluştuktan sonra (NightFloor 10)

        // ihtimaller ve saniyeler
        const float DrinkAtBar = .7f, ToiletWhilePlaying = .35f, StopOnTheWayOut = .6f;
        const float WatchWhilePlaying = .5f, WatchStar = .9f, WatchFrom = 7, WatchTo = 26, WatchSeconds = 8;
        /// Pistte aynı anda en çok kaç kişi, kaç müşteriye bir dansçı, kaç saniye, aralarında kaç metre.
        const int MostDancers = 5, GuestsPerDancer = 4;
        const float DanceFrom = 14, DanceTo = 26, DanceSpace = .8f, DanceEdge = .4f;
        /// Süsün önünde kaç saniye durulur; insan meşgulse uğrayış kaç saniye bekler?
        const float EnjoyFrom = 5, EnjoyTo = 8, EnjoyWait = 16;
        /// Terasta kaç saniye durulur?
        const float AirFrom = 5, AirTo = 9;
        /// Tayfanın turu: insan masasına yürüyorsa barı kaç saniye bekler?
        const float RoundWait = 8;
        const float ToiletFrom = 9, ToiletTo = 22, SitSeconds = 7, ToiletSeconds = 4.5f;

        /// Bir müşterinin salondaki hâli. mind: NightFloor'un verdiği akıl; brain ondan farklıysa insanı bir olay almıştır.
        class Body { public Guest guest; public Agent agent; public Action<Agent> mind; public float toiletIn, watchIn; public bool drank; public int danced; public int decor; public float decorLeft, roundLeft, airLeft; }
        /// Süren bir uğrama. Bitince insan next ile eski işine döner.
        class Visit { public Agent agent; public PlacedItem item; public Action<Agent> mind, next; public bool started; public float left, clapIn = float.MaxValue; public Vector2? dance, spot; }
        /// Yuvarlak locaya birlikte oturanlar: kaç müşteriden biri kalkar, ne kadar otururlar, loca ne kadar boş durur (#980).
        const int GuestsPerSeat = 4, LeastParty = 2;
        const float PartySeconds = 14, PartyFrom = 10, PartyTo = 18;
        float danceIn, partyIn, peekIn;
        /// VIP camından bakmak (#1002): kaç saniyede bir biri denenir, ne kadar bakar, cama ne kadar yakın durur.
        const float PeekFrom = 7, PeekTo = 14, PeekSeconds = 4, PeekGap = .5f;

        readonly Dictionary<Guest, Body> bodies = new();
        readonly List<Visit> visits = new();

        readonly Dictionary<RoomKind, int> count = new();
        /// Bu gece odaya kaç kere uğrandı? Testler ve deneme menüsü okur.
        public int Count(RoomKind room) => count.GetValueOrDefault(room);
        /// Şu an sahnenin önünde duranlar.
        public int Watching => Rooms.Area(RoomKind.Stage) is { } r ? visits.FindAll(v => v.agent && v.started && r.Contains(v.agent.Pos)).Count : 0;

        /// Barda, tuvalette, sahnede ya da pistte mi, yoksa yolunda mı?
        public bool Away(Agent a) => visits.Exists(v => v.agent == a);

        /// Şu an pistte dans edenler; yolda olan sayılmaz.
        public int Dancing => visits.FindAll(Dances).Count;
        static bool Dances(Visit v) => v.dance != null && v.agent && v.started && v.agent.brain == v.mind && v.agent.StateName == "Think" && v.agent.body.act == Act.Look;

        static World W => World.I;

        public override void NightStart()
        {
            bodies.Clear();
            visits.Clear();
            count.Clear();
            danceIn = 3;
            partyIn = PartyFrom;
            peekIn = PeekFrom;
            if (G.Find<NightShift>()?.Sim is not { } sim) return;
            sim.Arrived += Arrived;
            sim.Drank += Drank;
            sim.Enjoyed += Enjoyed;
            sim.Aired += Aired;
            sim.Left += Left;
        }

        public override void NightEnd(NightReport report)
        {
            bodies.Clear();
            visits.Clear();
        }

        // ---------- kim, ne zaman ----------
        void Arrived(Guest g)
        {
            if (G.Find<NightFloor>()?.BodyOf(g) is not { } a) return;
            bodies[g] = new Body { guest = g, agent = a, mind = a.brain, toiletIn = Random.value < ToiletWhilePlaying ? Random.Range(ToiletFrom, ToiletTo) : float.MaxValue, watchIn = Random.value < (StarNight.On ? WatchStar : WatchWhilePlaying) ? Random.Range(WatchFrom, WatchTo) : float.MaxValue };
        }

        /// İçkisini söyleyen kimi zaman tezgâha gidip içer. Tayfa turunu hep barda içer.
        void Drank(Guest g, int pay)
        {
            if (!bodies.TryGetValue(g, out var b) || b.drank) return;
            if (g.crew) { b.roundLeft = RoundWait; return; }
            if (!Free(b) || Random.value > DrinkAtBar) return;
            b.drank = Sit(b.agent, RoomKind.Bar, b.mind);
        }

        /// Hesap bu müşteriyi bir süse yolladı: işi biter bitmez gider.
        void Enjoyed(Guest g, int item) { if (bodies.TryGetValue(g, out var b)) (b.decor, b.decorLeft) = (item, EnjoyWait); }

        /// Hesap kaybeden bu müşteriyi terasa yolladı (#1006).
        void Aired(Guest g) { if (bodies.TryGetValue(g, out var b)) b.airLeft = EnjoyWait; }

        /// Keyfi yerinde kalkan, çıkmadan önce bir yere uğrar.
        void Left(Guest g)
        {
            if (!bodies.Remove(g, out var b) || !b.agent || g.why != Leave.Done || Random.value > StopOnTheWayOut) return;
            int first = Random.Range(0, Stops.Length);
            for (int i = 0; i < Stops.Length; i++)
            {
                var room = Stops[(first + i) % Stops.Length];
                if (room switch { RoomKind.Toilet => Wash(b.agent, Out), RoomKind.Stage => Watch(b.agent, Out), RoomKind.Vip => !g.vip && Peek(b.agent, Out), _ => Sit(b.agent, room, Out) }) return;
            }
        }
        static readonly RoomKind[] Stops = { RoomKind.Bar, RoomKind.Toilet, RoomKind.Front, RoomKind.Stage, RoomKind.Vip };
        static void Out(Agent a) => a.SendOut();

        public override void Tick(float dt)
        {
            foreach (var b in bodies.Values)
            {
                if (!b.agent || b.guest.walk > 0) continue; // tünelden masasına yürüyen balina hiçbir yere uğramaz (#933)
                b.toiletIn -= dt;
                b.watchIn -= dt;
                if (b.roundLeft > 0)
                {
                    b.roundLeft -= dt;
                    if (Free(b) || LeavesWalk(b)) { b.drank = true; b.roundLeft = 0; if (!Sit(b.agent, RoomKind.Bar, b.mind)) Go(b.agent, RoomKind.Bar, null, 0, b.mind, DoorQueue.GoToBar); }
                    continue;
                }
                if (b.airLeft > 0)
                {
                    b.airLeft -= dt;
                    if (Free(b) && TakeAir(b.agent, b.mind)) b.airLeft = 0;
                    continue;
                }
                if (b.decorLeft > 0)
                {
                    b.decorLeft -= dt;
                    if ((Free(b) || Strolls(b) || Pauses(b)) && W.items.TryGetValue(b.decor, out var decor) && decor && Enjoy(b.agent, decor, b.mind)) b.decorLeft = 0;
                    continue;
                }
                if (b.toiletIn > 0 && b.watchIn > 0 || !Free(b)) continue;
                if (b.toiletIn <= 0) { b.toiletIn = float.MaxValue; Wash(b.agent, b.mind); }
                else { b.watchIn = float.MaxValue; Watch(b.agent, b.mind); }
            }
            if (bodies.Count > 0 && (danceIn -= dt) <= 0) { danceIn = Random.Range(.8f, 2); FillFloor(); }
            if (bodies.Count > 0 && (partyIn -= dt) <= 0) { partyIn = PartySeconds + Random.Range(PartyFrom, PartyTo); FillBooths(); }
            if (bodies.Count > 0 && (peekIn -= dt) <= 0) { peekIn = Random.Range(PeekFrom, PeekTo); PeekNow(false); }
            for (int i = visits.Count - 1; i >= 0; i--)
            {
                var v = visits[i];
                if (!v.agent || v.agent.brain != v.mind) { visits.RemoveAt(i); continue; } // olay araya girdi ya da gece kapandı
                if (Dances(v) && !v.agent.TryGetComponent<DanceMove>(out _)) DanceMove.Of(v.agent.body, () => v.agent && Dances(v), Random.Range(0, 1000));
                if (v.started && v.agent.Using && (v.left -= dt) <= 0 && !v.agent.Awaited) v.agent.StandUp();
                if (v.started && v.agent.StateName == "Think" && (v.clapIn -= dt) <= 0) Clap(v);
            }
        }

        /// Alkışlayan durup yeniden seyreder.
        static void Clap(Visit v)
        {
            bool claps = v.agent.body.act != Act.Cheer;
            v.agent.body.act = claps ? Act.Cheer : Act.Look;
            v.clapIn = claps ? Random.Range(1.2f, 2) : Random.Range(3, 5f);
        }

        /// Masasında oynuyor ya da boşta dolaşıyor; başka bir işin peşinde değil. Beklerken oyalanan rahat bırakılır (#995).
        static bool Free(Body b) => b.agent && b.guest.walk <= 0 && b.guest.pastime == null && !b.guest.atBar && b.agent.brain == b.mind && !b.agent.wantsOut && b.agent.waitAt == null && b.agent.StateName is "Use" or "Think" && !b.agent.Awaited;

        /// Yürüyen denizci gideceği yerden vazgeçer, tuttuğu yer boşalır.
        static bool LeavesWalk(Body b)
        {
            var a = b.agent;
            if (a.brain != b.mind || a.wantsOut || a.waitAt != null || a.StateName != "Walk") return false;
            if (a.seat != null) { a.seat.user = null; a.seat = null; }
            return true;
        }

        /// Boşta, salonda bir yerden bir yere yürüyor.
        static bool Strolls(Body b) => b.agent.brain == b.mind && !b.agent.wantsOut && b.agent.waitAt == null && b.agent.seat == null && b.agent.StateName == "Walk";

        /// Dans ediyor ya da ayakta seyrediyor: süs için bırakabilir.
        bool Pauses(Body b) => !b.agent.wantsOut && b.agent.StateName == "Think" && visits.Exists(v => v.agent == b.agent && v.started && v.next == b.mind && v.agent.brain == v.mind && (v.dance ?? v.spot) != null);

        // ---------- uğramak ----------
        /// Barda tezgâhın taburesine (tezgâh nerede olursa olsun), kahvehanede bir sandalyeye oturur.
        bool Sit(Agent a, RoomKind room, Action<Agent> next)
        {
            var area = Rooms.Area(room);
            if (area == null && room != RoomKind.Bar) return false;
            var kind = room == RoomKind.Bar ? SeatKind.Bar : SeatKind.Lounge;
            Seat best = null;
            int n = 0;
            foreach (var p in W.items.Values)
            {
                if (Pastimes.Is(p.data.type)) continue; // orası yer bekleyenindir
                if (room != RoomKind.Bar && !area.Value.Contains(new Vector2(p.data.x, p.data.z))) continue;
                foreach (var s in p.seats)
                    if (s.spec.kind == kind && !s.user && G.OutOfUse(p.data) == null && Agent.Reachable(s) && Random.Range(0, ++n) == 0) best = s;
            }
            if (best == null) return false;
            Go(a, room, null, SitSeconds + Random.Range(0, 4f), next, x => x.GoToSeat(best));
            return true;
        }

        /// Boş bir kabine girer ya da lavabonun önünde durur.
        public bool Wash(Agent a, Action<Agent> next)
        {
            PlacedItem best = null;
            int n = 0;
            foreach (var p in W.items.Values)
                if (p.data.type == "wc" && G.OutOfUse(p.data) == null && !visits.Exists(v => v.item == p) && Vacant(p) && Random.Range(0, ++n) == 0) best = p;
            if (!best) return false;
            float seconds = ToiletSeconds + Random.Range(0, 2f);
            Go(a, RoomKind.Toilet, best, seconds, next, x => Cabin(best) is { } s ? x.GoToSeat(s) : x.GoNear(InFront(best), Act.Tend, seconds, best.transform.position));
            return true;
        }
        /// Klozetin kabini. Lavaboda yoktur.
        static Seat Cabin(PlacedItem p) => p.seats.Count > 0 ? p.seats[0] : null;
        static bool Vacant(PlacedItem p) => Cabin(p) is { } s ? !s.user && Agent.Reachable(s) : W.nav.IsFree(InFront(p));

        /// Sahnenin önünde durup seyreder, kimi alkışlar. Sahnede kimse yoksa gitmez.
        bool Watch(Agent a, Action<Agent> next)
        {
            if (!StageRoom.On || W.data.rooms.Find(z => z.Is(RoomKind.Stage)) is not { } zone) return false;
            // herkesin yeri ayrıdır, yoldaki de yerini tutar (#693). Yer kalmadıysa kimse gelmez
            var free = StageRoom.Spots(zone).FindAll(p => W.nav.IsFree(p) && !visits.Exists(v => v.agent && v.spot == p));
            if (free.Count == 0) return false;
            var spot = free[Random.Range(0, Mathf.Min(3, free.Count))]; // önler önce dolar
            var stage = new Vector3(HallPlan.Of(zone).xMax, 0, StageRoom.Audience(zone).center.y);
            Go(a, RoomKind.Stage, null, 0, next, x => x.GoExactly(spot, Act.Look, WatchSeconds + Random.Range(0, 6f), stage)).spot = spot;
            if (Random.value < .35f) visits[^1].clapIn = Random.Range(.5f, 2);
            return true;
        }

        // ---------- teras (#1006) ----------
        /// Korkuluğun önünde durup dışarı bakar; yer yoksa terastaki bir koltuğa oturur. Teras kapalıysa gitmez.
        public bool TakeAir(Agent a, Action<Agent> next)
        {
            if (!Terrace.Works || W.data.rooms.Find(z => z.Is(RoomKind.Terrace)) is not { } zone) return false;
            int door = Mathf.Max(1, W.nav.Region(Crowd.I.DoorInside));
            var free = RoomFixtures.RailSpots(zone).FindAll(p => W.nav.IsFree(p) && W.nav.Region(p) == door && !visits.Exists(v => v.agent && v.spot is { } t && (t - p).sqrMagnitude < .2f));
            if (free.Count == 0) return Sit(a, RoomKind.Terrace, next);
            var spot = free[Random.Range(0, free.Count)];
            Go(a, RoomKind.Terrace, null, 0, next, x => x.GoExactly(spot, Act.Look, Random.Range(AirFrom, AirTo), new Vector3(spot.x, 0, spot.y - 5))).spot = spot;
            return true;
        }

        // ---------- VIP camı (#1002) ----------
        /// Boşta duran ya da dolaşan bir müşteri gidip camdan içeri bakar. any: boşta kimse yoksa masasından biri kalkar (F1).
        public bool PeekNow(bool any = true)
        {
            Body best = null; int n = 0;
            foreach (var (g, b) in bodies) if (!g.vip && (Free(b) && !b.agent.Using || Strolls(b)) && Random.Range(0, ++n) == 0) best = b;
            if (best == null && any) foreach (var (g, b) in bodies) if (MayLeave(g, b) && Random.Range(0, ++n) == 0) best = b;
            return best != null && Peek(best.agent, best.mind);
        }

        /// Camın önünde durup içeride oynayana bakar. İçeride kimse yoksa gitmez.
        bool Peek(Agent a, Action<Agent> next)
        {
            if (W.data.rooms.Find(z => z.Is(RoomKind.Vip)) is not { } zone || Rooms.Unfinished(zone)) return false;
            Agent star = null;
            foreach (var p in W.items.Values) if (VipRoom.Holds(p.data)) foreach (var s in p.seats) if (!s.IsStaff && s.user && s.user.Using) star = s.user;
            if (!star) return false;
            int door = Mathf.Max(1, W.nav.Region(Crowd.I.DoorInside));
            Vector2? best = null; float near = float.MaxValue;
            foreach (var spot in VipRoom.GlassSpots(zone, PeekGap))
            {
                float far = (spot - star.Pos2).sqrMagnitude;
                if (far >= near || !W.nav.IsFree(spot) || W.nav.Region(spot) != door || visits.Exists(v => v.agent && v.spot is { } t && (t - spot).sqrMagnitude < .3f) || !Crowd.I.Clear(spot, .45f, a)) continue;
                (best, near) = (spot, far);
            }
            if (best is not { } at) return false;
            var face = star.transform.position;
            Go(a, RoomKind.Vip, null, 0, next, x => x.GoExactly(at, Act.Look, PeekSeconds + Random.Range(0, 2f), face)).spot = at;
            return true;
        }

        // ---------- süsler (#914) ----------
        /// Süslerin önünde şu an duranlar.
        public int Enjoying => visits.FindAll(v => v.agent && v.started && v.item && ItemStats.Enjoyed(v.item.data.type) != null && v.agent.StateName == "Think").Count;

        /// Süsün önünde durup dinler ya da bakar. Önünde yer yoksa gitmez.
        bool Enjoy(Agent a, PlacedItem p, Action<Agent> next)
        {
            if (Before(p, s => !visits.Exists(v => v.agent && v.spot is { } t && (t - s).sqrMagnitude < .25f)) is not { } spot) return false;
            Go(a, null, p, 0, next, x => x.GoExactly(spot, Act.Look, Random.Range(EnjoyFrom, EnjoyTo), p.transform.position)).spot = spot;
            return true;
        }

        /// Müşterinin eşyanın önünde durabileceği yer. Kapıdan yürünemiyorsa null.
        public static Vector2? Before(PlacedItem p, Func<Vector2, bool> also = null)
        {
            // duvardaki eşyanın kaydındaki yer zemindeki yeri değildir
            var at = p.transform.position;
            var o = p.def.wall ? Obb.Of(new Vector2(at.x, at.z), p.transform.eulerAngles.y, Vector2.zero, new Vector2(p.built.footS.x, .1f)) : p.Footprint;
            int door = Mathf.Max(1, W.nav.Region(Crowd.I ? Crowd.I.DoorInside : Vector2.zero));
            var area = HallPlan.At(W.data, o.c - o.ay * (o.h.y + .1f));
            foreach (float far in p.def.wall ? WallSteps : FloorSteps)
                foreach (float side in Sides)
                {
                    var spot = o.c - o.ay * (o.h.y + far) + o.ax * side;
                    if (area.Contains(spot) && W.nav.Region(spot) == door && !StageRoom.InFront(W.data, spot) && also?.Invoke(spot) != false) return spot;
                }
            return null;
        }
        static readonly float[] WallSteps = { .9f, 1.2f, .6f, 1.5f }, FloorSteps = { .45f, .7f, 1 }, Sides = { 0, .4f, -.4f };

        /// VIP masasındaki yerinden kalkmaz, karşılanmayı bekleyen balina kapıda kalır.
        static bool MayLeave(Guest g, Body b) => !g.vip && !(g.table != null && W.items.TryGetValue(g.table.id, out var t) && VipRoom.Holds(t.data)) && Free(b);

        // ---------- loca ----------
        /// Boş duran her yuvarlak locaya birkaç müşteri birlikte gelir, biraz oturup oyununa döner.
        void FillBooths()
        {
            foreach (var p in W.items.Values)
            {
                if (p.data.type != RoundBoothPack.Id || G.OutOfUse(p.data) != null || p.seats.Exists(s => s.user || !Agent.Reachable(s))) continue;
                var party = new List<Body>();
                foreach (var (g, b) in bodies) if (MayLeave(g, b)) party.Insert(Random.Range(0, party.Count + 1), b);
                int size = Mathf.Min(p.seats.Count, party.Count, Mathf.CeilToInt(bodies.Count / (float)GuestsPerSeat));
                if (size < LeastParty) return;
                for (int i = 0; i < size; i++)
                {
                    var seat = p.seats[i + (p.seats.Count - size) / 2]; // ortadan başlayarak yan yana
                    Go(party[i].agent, null, p, PartySeconds + Random.Range(0, 3f), party[i].mind, x => x.GoToSeat(seat));
                }
            }
        }

        // ---------- dans ----------
        /// Pist gece boyunca boş kalmasın: yer açıldıkça boştaki ya da masasındaki müşterilerden biri kalkıp gelir. En az dans etmiş olan önce.
        void FillFloor()
        {
            int now = 0;
            foreach (var v in visits) if (v.dance != null) now++;
            if (now >= DanceLimit(bodies.Count)) return;
            Body best = null;
            int n = 0;
            foreach (var (g, b) in bodies)
            {
                if (!MayLeave(g, b)) continue;
                if (best != null && b.danced > best.danced) continue;
                if (best == null || b.danced < best.danced) n = 0;
                if (Random.Range(0, ++n) == 0) best = b;
            }
            if (best != null && Dance(best.agent, best.mind, now >= BaseLimit(bodies.Count))) best.danced++;
        }

        /// Çalışan ve müşterinin girebildiği bir pistte boş yer bulup oraya yollar. Pist yoksa, doluysa ya da oda kapalıysa false.
        public bool Dance(Agent a, Action<Agent> next) => Dance(a, next, false);

        static int BaseLimit(int guests) => Mathf.Min(MostDancers, Mathf.CeilToInt(guests / (float)GuestsPerDancer));

        bool Amplified(ItemData pad)
        {
            var hall = G.Venue.hall;
            var at = HallPlan.Spot(hall, pad);
            foreach (var i in hall.items)
                if (i.type == SpeakerStackPack.Id && GuestMind.WithinEarshot(hall, i, at) && G.OutOfUse(i) == null) return true;
            return false;
        }

        public int DanceLimit(int guests)
        {
            int limit = BaseLimit(guests);
            foreach (var pad in G.Venue.hall.items)
                if (pad.type == "dancepad" && Amplified(pad) && G.OutOfUse(pad) == null) return Mathf.Min(guests, limit + 2);
            return limit;
        }

        bool Dance(Agent a, Action<Agent> next, bool extra)
        {
            var guest = GuestOf(a);
            foreach (var p in W.items.Values)
            {
                if (p.data.type != "dancepad" || G.OutOfUse(p.data) != null || extra && !Amplified(p.data)) continue;
                var o = p.Footprint;
                if (!VipRoom.MayEnter(guest, o.c)) continue;
                float x = Mathf.Max(0, o.h.x - DanceEdge), y = Mathf.Max(0, o.h.y - DanceEdge);
                for (int i = 0; i < 12; i++)
                {
                    var spot = o.c + o.ax * Random.Range(-x, x) + o.ay * Random.Range(-y, y);
                    if (!VipRoom.MayEnter(guest, spot)) continue;
                    if (!W.nav.IsFree(spot) || !Crowd.I.Clear(spot, DanceSpace, a) || visits.Exists(v => v.dance is { } d && (d - spot).sqrMagnitude < DanceSpace * DanceSpace)) continue;
                    var centre = o.c + Random.insideUnitCircle * .5f; // yüzler aşağı yukarı ortaya
                    var v = Go(a, null, null, 0, next, z => z.GoNear(spot, Act.Look, Random.Range(DanceFrom, DanceTo), new Vector3(centre.x, 0, centre.y)));
                    v.dance = spot;
                    return true;
                }
            }
            return false;
        }

        /// Salondaki insanın hesaptaki müşterisi. Bulunamazsa null.
        Guest GuestOf(Agent a)
        {
            if (G.Find<NightFloor>()?.GuestOf(a) is { } g) return g;
            foreach (var (guest, b) in bodies) if (b.agent == a) return guest;
            return null;
        }

        /// Lavabonun önü.
        static Vector2 InFront(PlacedItem p)
        {
            var o = p.Footprint;
            return o.c - o.ay * (o.h.y + .25f);
        }

        /// İnsanı işinden kaldırır, go ile yollar; işi bitince ya da gidemezse next.
        Visit Go(Agent a, RoomKind? room, PlacedItem item, float seconds, Action<Agent> next, Func<Agent, bool> go)
        {
            var v = new Visit { agent = a, item = item, next = next, left = seconds };
            v.mind = x =>
            {
                if (!v.started) { v.started = true; if (go(x)) return; }
                visits.Remove(v);
                if (x.brain == v.mind) x.brain = next;
                next(x);
            };
            visits.Add(v);
            if (room is { } r) count[r] = Count(r) + 1;
            a.wantsOut = false;
            a.brain = v.mind;
            if (a.Using) a.StandUp();
            else a.Halt(Act.Idle, 0);
            return v;
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Room visits", () => string.Join(", ", Array.ConvertAll(Stops, r => $"{r} {Count(r)}")) + $", {RoomKind.Terrace} {Count(RoomKind.Terrace)}");
            m.Row("Decor visits", () => G.Find<NightShift>()?.Sim is { } sim ? $"{sim.DecorVisits} tonight, {Enjoying} there now" : "-", ("Visit now", () => G.Find<NightShift>()?.Sim?.HurryDecor()));
        }
    }
}
