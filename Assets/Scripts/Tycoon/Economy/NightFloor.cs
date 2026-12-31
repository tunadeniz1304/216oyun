using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Hesaptaki müşterileri salonda gösterir: kim geldi, nereye oturdu, kazandı mı, neden gitti.
    /// Hesaba karışmaz. Salon yoksa (testte ve gece atlanırken) hiçbir şey yapmaz.
    public class NightFloor : GameSystem<NightFloor.Save>
    {
        /// record: müşteriye tek elde ödenen en çok para (#921).
        [System.Serializable] public class Save { public int record; }

        public override int Order => 10;
        readonly Dictionary<Guest, Agent> bodies = new(); readonly Dictionary<int, int> unseen = new();
        /// Büyük kazancı gören salon (#509).
        public readonly HallCheer Cheer = new();
        static Crowd C => Crowd.I; static World W => World.I; static bool Stage => C && W && W.nav != null; NightSim Sim => G.Find<NightShift>()?.Sim;

        /// Salondaki insanın hesaptaki karşılığı. Müşteri değilse null.
        public Guest GuestOf(Agent a) { foreach (var (g, b) in bodies) if (b == a) return g; return null; }
        /// Hesaptaki müşterinin salondaki hâli. Gitmişse null.
        public Agent BodyOf(Guest g) => bodies.TryGetValue(g, out var a) && a ? a : null;

        /// Karşılanmayı bekleyen (6.2) kapının sağında durur: kemer onu saklamaz, girenlerin yolunu da kesmez.
        static readonly Vector2 BesideDoor = new(.6f, -1.5f);
        static bool IsPlay(Seat s) => s.spec.kind is SeatKind.Table or SeatKind.Slot;
        static PlacedItem Item(int id) => W.items.TryGetValue(id, out var p) ? p : null;
        /// Eşyada müşterinin ulaşabildiği yer sayısı. Salon yoksa null.
        public int? Seats(ItemData d) { if (!Stage || Item(d.id) is not { } p || !p) return null; int n = 0; foreach (var s in p.seats) if (IsPlay(s) && Agent.Reachable(s)) n++; return n; }

        /// Müşterileri tek tek burası yollar; kalabalık kendiliğinden kimse eklemesin, çıkarmasın.
        public override int? Guests() => Stage ? C.Count(Role.Guest) : null;

        public override void NightStart()
        {
            bodies.Clear(); unseen.Clear(); pours.Clear(); Cheer.Clear(); Cheer.Started = Cheered; rounder = null; unpaidTold = false;
            trustToastAt = 0; trustMurmurAt = 6;
            ClearTable(); cooldown.Clear(); toasts.Clear();
            derby = G.Find<CityNights>() is { DerbyTonight: true } city && (city.HasTv || city.TakesBets) ? city : null;
            nextMatch = 12;
            Cheer.NoticedTable = Gather;
            if (Sim == null) return;
            Sim.Arrived += Arrived; Sim.Seated += Seated; Sim.Played += Played; Sim.Drank += Drank; Sim.NotPaid += NotPaid; Sim.Left += Left; Sim.Rounded += Rounded; Sim.Distrusted += Distrusted;
        }
        public override void NightEnd(NightReport report) { bodies.Clear(); unseen.Clear(); pours.Clear(); Cheer.Clear(); ClearTable(); cooldown.Clear(); toasts.Clear(); trustToastAt = 0; trustMurmurAt = 0; }

        /// F1: "Big win" sırayla üç kademeyi gösterir.
        WinTier nextWin;

        bool Hidden => !Stage || G.Skipping;
        void Arrived(Guest g) { if (Hidden) return; bool tunnel = HatchView.I && G.Find<Whales>()?.Discreet(g) == true; var a = tunnel ? C.SendInside(HatchView.I.At) : C.Send(Role.Guest, cruise: g.cruise); if (tunnel) HatchView.I.Raise(a); a.floorMind = a.brain = x => Think(x, g); a.hurry = 1.35f; bodies[g] = a; }

        /// Boşta kalan insan ne yapacağını buradan öğrenir.
        void Think(Agent a, Guest g)
        {
            if (g.why != Leave.None) { a.SendOut(); return; }
            if (g.table == null && Sim.Kept(g)) { if (!a.GoNear(C.DoorInside + BesideDoor, Act.Look, 1, a.transform.position + Vector3.right)) a.Halt(Act.Look, 1); return; }
            if (g.table != null && Item(g.table.id) is { } p && p) { if (Free(p, a) is { } s && a.GoToSeat(s)) return; if (a.GoNear(new Vector2(p.data.x, p.data.z), Act.Look, 1.5f, p.transform.position)) return; }
            else if ((g.Patient || g.atBar) && DoorQueue.GoToBar(a)) return;
            else if (g.pastime != null && Item(g.pastime.id) is { } fun && fun && Pastimes.Join(a, fun)) return;
            else if (Random.value < .5f && Lounge(g) is { } s && a.GoToSeat(s)) return;
            if (!FreeSpot(out var spot) || !a.GoNear(spot, Act.Look, Random.Range(1.5f, 3))) a.Halt(Act.Look, 1);
        }
        /// Salonda rastgele bir yer; sahnenin önü seyredenlerindir (#693).
        static bool FreeSpot(out Vector2 spot)
        {
            int region = W.nav.Region(C.DoorInside);
            for (int i = 0; i < 8; i++)
            {
                if (!W.nav.RandomFree(region, out spot)) return false;
                if (!StageRoom.InFront(W.data, spot)) return true;
            }
            spot = default; return false;
        }
        static Seat Free(PlacedItem p, Agent a) { Seat best = null; float near = float.MaxValue; foreach (var s in p.seats) if (IsPlay(s) && !s.user && Agent.Reachable(s) && (s.Pos - a.transform.position).sqrMagnitude is var d && d < near) { near = d; best = s; } return best; }
        static Seat Lounge(Guest g) { Seat pick = null; int n = 0; foreach (var p in W.items.Values) if (!Pastimes.Is(p.data.type) && VipRoom.MayEnter(g, new Vector2(p.data.x, p.data.z))) foreach (var s in p.seats) if (s.spec.kind is SeatKind.Lounge or SeatKind.Bar && !s.user && Agent.Reachable(s) && Random.Range(0, ++n) == 0) pick = s; return pick; }

        /// Yer açıldı ya da masa değişti: elindekini bırakıp yeniden düşünsün.
        void Seated(Guest g)
        {
            if (BodyOf(g) is not { } a) return;
            a.StopWatching();
            if (a.StateName is "Use" or "SitDown") { a.StandUp(); return; } if (a.StateName != "Walk") return; if (a.seat != null) { a.seat.user = null; a.seat = null; } a.Halt(Act.Idle, 0);
        }

        /// Hesap, masasından uzaktaki müşteriyi de oynatır: gecenin parası ekrandan bağımsızdır. O elin görüntüsü olmaz (#694):
        /// boş masada top dönmez, kazancı da o masada oynayan biri olunca yazılır.
        void Played(Guest g, GameTable t, int gain)
        {
            var tier = HallCheer.TierOf(g.bet, -gain, Data.record);
            Data.record = Mathf.Max(Data.record, -gain);
            if (Hidden) return;
            var item = Item(t.id);
            var a = BodyOf(g);
            bool here = item && a && a.Using && a.seat.item == item, big = HouseEdge.Big(t.type, g.bet, gain);
            if (item)
            {
                item.earned += gain;
                Show(item, gain, here || g.table != t); // bardan oynayanın kazancı da panoda yazar
                if (here) item.Hand();
            }
            if (!a) return;
            if (here && t.Result >= 0) item.Bets?.Expect(t.Result);
            if (here) item.Bets?.Played(item.seats.IndexOf(a.seat), gain, big);
            a.Stay(HouseEdge.Of(t.type).pace);
            if (item) G.Played(a, item);
            if (here && GamePacks.Of(t.type)?.DrawsCrowd == true) Gather(item, G.Clock);

            if (big) { if (here || !a.WatchingTable && G.Find<RoomVisits>()?.Away(a) != true) Cheer.Won(a, item, G.Clock, tier); }
            else if (gain < 0) Cheer.Small(a, item, true, Random.value < .15f, G.Clock);
            else if (gain > 0 && (g.wallet < g.bet * 2 || g.hands % 2 == 0)) Cheer.Small(a, item, false, g.wallet < g.bet * 2, G.Clock);
        }
        void Cheered(Agent a) { Icon(a, Ico.Coin); if (G.Find<Whales>()?.WillLook(a) != true) Sfx.Play("win"); if (rounder != null && BodyOf(rounder) == a) roundAt = Mathf.Min(roundAt, G.Clock + RoundAfter); }
        public override void Tick(float dt)
        {
            if (spectators.Count > 0) WatchTable(dt);
            else if (derby != null && G.Clock >= nextMatch && CanGather) WatchDerby();
            if (Hidden) return;
            foreach (var (g, a) in bodies) if (a && a.Using && g.why == Leave.None && (g.table?.id ?? g.pastime?.id) is { } id && a.seat.item == Item(id)) a.KeepSeat();
            Cheer.Tick(G.Clock);
            NextPour();
            NextToast();
            if (rounder != null && G.Clock >= roundAt) NextRound();
            if (G.Trust == TrustLevel.Low && Sim != null && G.Clock >= trustMurmurAt && bodies.Count > 0) LowTrustFloor();
        }
        float trustToastAt, trustMurmurAt;
        void Distrusted(Guest g)
        {
            if (Hidden) return;
            if (BodyOf(g) is { } a)
            {
                if (a.Using && g.why == Leave.None) a.StandUp();
                a.body.Play(Gesture.Lose, HallCheer.SmallSeconds);
                Icon(a, g.why == Leave.Angry ? Ico.Fist : Ico.Sad);
                Sfx.At("murmur", a.transform.position, .45f);
                Sfx.At("sigh", a.transform.position, .4f, PeopleSounds.Grumble);
            }
            if (Hud.I && G.Clock >= trustToastAt) { trustToastAt = G.Clock + 10f; Hud.I.Toast("Guests are losing trust."); }
        }
        void LowTrustFloor()
        {
            trustMurmurAt = G.Clock + Random.Range(7f, 11f);
            Agent pick = null; int n = 0;
            foreach (var a in bodies.Values)
                if (a && !a.Unborn && !a.wantsOut && a.body.Doing == Gesture.None && Random.Range(0, ++n) == 0) pick = a;
            if (!pick) return;
            pick.body.Play(Gesture.Lose, HallCheer.SmallSeconds);
            Icon(pick, Ico.Sad);
            Sfx.At("murmur", pick.transform.position, .36f);
        }
        /// Küçük kazançlar birikip görünür: ekrandaki sayıların toplamı kasaya girenle aynı kalır.
        void Show(PlacedItem item, int gain, bool now = true) { int sum = unseen.GetValueOrDefault(item.data.id) + gain; if (!now || Mathf.Abs(sum) < 20) { unseen[item.data.id] = sum; return; } unseen[item.data.id] = 0; StoryUI.I.Gain(item, sum); }

        // Seyirci koltuk tutmaz. Yeni yol veya görev eski bekleyişi keser.
        class Spectator
        {
            public Guest guest;
            public Agent agent;
            public Vector2 spot;
            public float left;
            public bool walking, arrived;
        }
        readonly List<Spectator> spectators = new(5);
        readonly Dictionary<int, float> cooldown = new();
        readonly List<Vector2> approaches = new();
        PlacedItem hot;
        float joinIn, nextMatch;
        CityNights derby;
        bool match;

        void WatchDerby()
        {
            nextMatch = G.Clock + 4;
            if (bodies.Count < 3) return;
            foreach (var d in W.data.items)
            {
                if (!derby.WorkingTv(d) && !(derby.TakesBets && RaceBookPack.Usable(G, d))) continue;
                StartCrowd(Item(d.id), G.Clock, true);
                if (spectators.Count == 0) continue;
                derby = null;
                nextMatch = G.Clock + 1;
                break;
            }
        }

        bool CanGather => !Hidden && G.Phase == Phase.Night && G.Clock < Tuning.NightLength && !G.LightsOff
            && G.Find<Police>()?.Raiding != true && G.Find<Events>()?.Card == null && G.Find<SecretExit>()?.Running != true;

        bool Available(Guest g, Agent a)
        {
            if (!a || a.Unborn || a.wantsOut || a.waitAt != null || a.role != Role.Guest || a.drunk > 0
                || a.brain != a.floorMind || g.why != Leave.None || g.vip
                || g.kind is GuestType.Cheat or GuestType.Undercover or GuestType.Whale || Sim.Kept(g)) return false;
            if (G.Find<Events>()?.Lives is { } events)
                for (int i = 0; i < events.Count; i++)
                    if (events[i].guest == g || events[i].agent == a) return false;
            return true;
        }

        /// Boşta gezen ya da yakındaki başka bir masada, makinede oynayan. Oynayanın hesabı yerinde sürer, yalnız bedeni kalkar (dans pistindeki gibi).
        bool CanCome(Agent a) => a.WaitingOnFloor && a.seat == null
            || a.Using && IsPlay(a.seat) && a.seat.item != hot && !VipRoom.Holds(a.seat.item.data);
        static Vector2 Feet(Agent a) => a.Using ? Agent.Approach(a.seat) : a.Pos;

        void Gather(PlacedItem item, float now)
        {
            if (item && now >= cooldown.GetValueOrDefault(item.data.id)) StartCrowd(item, now);
        }

        void StartCrowd(PlacedItem item, float now, bool tv = false)
        {
            if (!item || spectators.Count > 0 || !CanGather) return;
            hot = item;
            match = tv;
            joinIn = -1;
            Invite(tv ? 4 : Random.Range(2, 4));
            if (spectators.Count < Minimum) { ClearTable(); return; }
            cooldown[item.data.id] = now + 40;
        }

        int Minimum => match ? 3 : 2;
        const float Reach = 12;
        const int Along = 7, Rings = 3; // masanın her yanında denenen yerler
        readonly List<(Guest guest, Agent agent)> nearby = new();
        void Invite(int count)
        {
            var o = hot.Footprint;
            if (match && hot.def.wall)
            {
                // Duvar ekranının kayıt konumu zemindeki yeri değildir.
                var t = hot.transform;
                var at = new Vector2(t.position.x, t.position.z);
                o = Obb.Of(at, t.eulerAngles.y, new Vector2(0, -.1f), new Vector2(hot.built.footS.x, .2f));
            }
            var room = HallPlan.At(W.data, o.c);
            int region = W.nav.Region(C.DoorInside);
            if (region <= 0) return;
            nearby.Clear();
            foreach (var (g, a) in bodies)
                if (a && !a.WatchingTable && CanCome(a) && (a.Pos - o.c).sqrMagnitude < Reach * Reach
                    && room.Contains(a.Pos) && W.nav.Region(Feet(a)) == region && Available(g, a)
                    && !StaffFloor.ExpectingDrink(g) && !pours.Contains(g) && !StageRoom.InFront(W.data, a.Pos) && !a.Awaited)
                    nearby.Add((g, a));
            if (nearby.Count < (spectators.Count == 0 ? Minimum : 1)) return;
            // Önce boşta olan, sonra yakındaki. Derbi dışında masadan tek kişi kalkar.
            nearby.Sort((x, y) => x.agent.Using != y.agent.Using ? x.agent.Using.CompareTo(y.agent.Using)
                : (x.agent.Pos - o.c).sqrMagnitude.CompareTo((y.agent.Pos - o.c).sqrMagnitude));
            for (int i = nearby.Count - 1; i > 0; i--)
                if (!match && nearby[i].agent.Using && nearby.FindIndex(n => n.agent.Using && n.agent.seat.item == nearby[i].agent.seat.item) < i) nearby.RemoveAt(i);

            ReserveApproaches(o.c);
            ChooseSpots(o, room, region, count);
        }

        void ReserveApproaches(Vector2 center)
        {
            approaches.Clear();
            foreach (var item in W.items.Values)
                foreach (var seat in item.seats)
                {
                    var p = new Vector2(seat.Pos.x, seat.Pos.z);
                    if ((p - center).sqrMagnitude > 36) continue;
                    approaches.Add(p);
                    approaches.Add(Agent.Approach(seat));
                }
        }

        void ChooseSpots(Obb o, Rect room, int region, int count)
        {
            // Krupiye tarafını ve dış geçişi boş bırak.
            Vector2 back = o.ay, across = o.ax;
            float depth = o.h.y, width = o.h.x;
            foreach (var s in hot.seats)
                if (s.spec.kind == SeatKind.Dealer)
                {
                    var d = new Vector2(s.Pos.x, s.Pos.z) - o.c;
                    if (Mathf.Abs(Vector2.Dot(d, o.ax)) > Mathf.Abs(Vector2.Dot(d, o.ay)))
                    {
                        (back, across) = (across, back);
                        (depth, width) = (width, depth);
                    }
                    if (Vector2.Dot(d, back) < 0) back = -back;
                    break;
                }
            int first = match ? 0 : Random.Range(0, 3), taken = 0;
            for (int i = 0; i < 3 * Along * Rings && taken < count && taken < nearby.Count && spectators.Count < 5; i++)
            {
                int side = (first + i) % 3;
                if (match && side != 0) continue;
                var outward = side == 0 ? -back : side == 1 ? across : -across;
                float along = (i / 3 % Along - Along / 2) * .6f, off = 1.25f + i / (3 * Along) * .35f;
                var spot = o.c + outward * ((side == 0 ? depth : width) + off) + (side == 0 ? across : back) * along;
                if (side != 0 && along > depth || !room.Contains(spot) || W.nav.Region(spot) != region
                    || !W.nav.LineFree(spot, spot + outward * .85f) || !OpenSpot(spot)) continue;
                var (guest, agent) = nearby[taken];
                if (!VipRoom.MayEnter(guest, spot)) continue;
                spectators.Add(new Spectator { guest = guest, agent = agent, spot = spot, left = .32f * taken + Random.Range(.1f, .35f) });
                taken++;
            }
            if (spectators.Count < Minimum) return;
            for (int i = spectators.Count - taken; i < spectators.Count; i++)
            {
                var a = spectators[i].agent;
                if (a.Using) a.StandUp(); else a.Halt(Act.Look, 1.5f);
                a.WatchingTable = true;
            }
        }

        bool OpenSpot(Vector2 p)
        {
            if ((p - C.DoorInside).sqrMagnitude < 4 || StageRoom.InFront(W.data, p) || !C.Clear(p, .75f)) return false;
            foreach (var z in W.data.rooms) if (HallPlan.Way(W.data, z).Contains(p, .4f)) return false;
            foreach (var q in approaches) if ((p - q).sqrMagnitude < .64f) return false;
            foreach (var v in spectators) if ((p - v.spot).sqrMagnitude < .56f) return false;
            return true;
        }

        bool KeepWatching(Spectator v, float dt)
        {
            var a = v.agent;
            if (!a || !a.WatchingTable || a.seat != null || !Available(v.guest, a)) return false;
            v.left -= dt;
            if (!v.walking)
            {
                if (v.left > 0 || a.StateName == "StandUp") return true;
                if (!C.Clear(v.spot, .65f, a) || !a.GoExactly(v.spot, Act.Look, 16, hot.transform.position)) return false;
                a.WatchingTable = v.walking = true;
                v.left = 9; // Yolda takılırsa vazgeçer.
                return true;
            }
            if (v.left <= 0) return false;
            if (v.arrived || a.Strolling) return true;
            if (!a.WaitingOnFloor || (a.Pos - v.spot).sqrMagnitude > .04f) return false;
            a.body.JoinCheer(.1f);
            v.arrived = true;
            v.left = Random.Range(10f, 15f);
            if (!match && joinIn < 0) joinIn = Random.Range(3f, 5f);
            return true;
        }

        void WatchTable(float dt)
        {
            if (!hot || Hidden || G.Phase != Phase.Night || G.LightsOff) { ClearTable(); return; }
            if (match && G.Clock >= nextMatch)
            {
                if (G.OutOfUse(hot.data) != null) { ClearTable(); return; }
                nextMatch = G.Clock + 1;
            }
            bool watching = false;
            bool joining = joinIn > 0 && joinIn <= dt;
            if (joinIn > 0) joinIn = Mathf.Max(0, joinIn - dt);
            for (int i = spectators.Count - 1; i >= 0; i--)
            {
                var v = spectators[i];
                if (KeepWatching(v, dt)) { watching |= v.arrived; continue; }
                if (v.agent) v.agent.StopWatching();
                spectators.RemoveAt(i);
            }
            if (spectators.Count == 0) { ClearTable(); return; }
            if (joining && watching && CanGather) Invite(Random.Range(1, 3));
        }

        void ClearTable()
        {
            foreach (var v in spectators) if (v.agent) v.agent.StopWatching();
            spectators.Clear();
            nearby.Clear();
            hot = null;
        }

        void Drank(Guest g, int pay) { if (Hidden) return; if (BodyOf(g) is { } a) { Icon(a, Ico.Glass); if (a.body.HasGlass || !Pour(g)) a.body.GiveGlass(PersonBody.GlassSeconds, a.body.HasGlass ? -1 : g.no % PersonBody.FullTray); } foreach (var p in W.items.Values) if (Bars.CanServe(p.data)) { Show(p, pay); return; } }
        // ---------- kazananın turu (#931) ----------
        public const string RoundLine = "Next round is on me";
        /// Kazancın zilinden sonra bu kadar beklenir; turda bu kadar bardak kalkar.
        const float RoundAfter = 1.1f; const int RoundRaised = 3;
        Guest rounder; float roundAt;
        /// Para el oynanınca geçer, sözü kazanç masada görününce söyler. Görünmezse en geç bu saatte.
        void Rounded(Guest g, int pay) { if (!Hidden) (rounder, roundAt) = (g, G.Clock + HallCheer.Latest + HallCheer.Breath + RoundAfter); }
        void NextRound()
        {
            var who = BodyOf(rounder); rounder = null;
            if (!who) return;
            if (Hud.I) Hud.I.Toast(RoundLine, true);
            Sfx.Soft("hotelbell", IsoCamera.I ? IsoCamera.I.target : who.transform.position, .4f);
            if (Rooms.Area(RoomKind.Bar) is { } bar) Glance.At(who, new Vector3(bar.center.x, 0, bar.center.y), 0, 1.6f);
            var near = new List<Agent>();
            foreach (var (g, a) in bodies) if (a && g.why == Leave.None && CanToast(a)) near.Add(a);
            near.Sort((x, y) => (x.Pos2 - who.Pos2).sqrMagnitude.CompareTo((y.Pos2 - who.Pos2).sqrMagnitude)); // kendisi başta
            for (int i = 0; i < near.Count && i < RoundRaised; i++) toasts.Add((near[i], G.Clock + .3f + i * .25f));
        }

        // ---------- ikram (#919) ----------
        /// Kadehini kaldıracak olanlar ve ne zaman; hepsi aynı anda kalkmaz.
        readonly List<(Agent who, float at)> toasts = new();
        /// Kaldırışlar bu kadar saniyeye yayılır.
        const float ToastSpread = .7f;
        /// İkramda içeridekiler bardak kaldırır. Garson yakınındakilere tepsiden verir, onlar alınca kaldırır.
        /// who: yalnız bu müşteriler (şampanya, #1003); boşsa içerideki herkes.
        public void Round(ICollection<Guest> who = null)
        {
            if (Hidden) return;
            var all = new List<Agent>();
            foreach (var (g, a) in bodies) if (a && g.why == Leave.None && CanToast(a) && (who == null || who.Contains(g))) all.Add(a);
            var served = StaffFloor.ServeRound(all);
            foreach (var a in all) if (!served.Contains(a)) toasts.Add((a, G.Clock + Random.value * ToastSpread));
        }
        static bool CanToast(Agent a) => !a.Unborn && !a.wantsOut && a.seat?.spec.kind != SeatKind.Stall && a.body.act != Act.Fight;
        void NextToast()
        {
            for (int i = toasts.Count - 1; i >= 0; i--)
            {
                if (toasts[i].at > G.Clock) continue;
                var a = toasts[i].who; toasts.RemoveAt(i);
                if (a) Toast(a);
            }
        }
        internal static void Toast(Agent a) { if (CanToast(a) && a.body.Toast(Random.Range(0, PersonBody.FullTray))) Sfx.At("glass", a.transform.position, .22f); }

        /// Garsonsuz satılan içkiyi barmen hazırlar; barda oturana tezgâhtan kaydırır. false: hazırlayacak kimse yok ya da sıra uzun, bardak hemen gelir.
        readonly List<Guest> pours = new(); const int LongestQueue = 2;
        bool Pour(Guest g)
        {
            if (!StaffFloor.Barman() || pours.Count >= LongestQueue) return false;
            pours.Add(g); NextPour(); return true;
        }
        void NextPour()
        {
            if (pours.Count == 0 || StaffFloor.Barman() is not { } b || !b || b.body.Mixing) return;
            var g = pours[0]; pours.RemoveAt(0); if (BodyOf(g) is not { } a || a.wantsOut) return;
            b.body.Mix(g.no % PersonBody.FullTray, () =>
            {
                if (BodyOf(g) != a || !a || a.wantsOut) return;
                if (a.Using && a.seat.item == b.seat?.item) b.body.SlideTo(a.body); else a.body.GiveGlass(PersonBody.GlassSeconds, g.no % PersonBody.FullTray);
            });
        }
        void NotPaid(Guest g, int owed)
        {
            if (Hidden) return;
            if (BodyOf(g) is { } a) { Icon(a, Ico.Bang); Sfx.Play("no"); }
            if (UnpaidNews(owed) is { } news && Hud.I) Hud.I.Toast(news);
        }
        bool unpaidTold;
        /// Gecenin ilk ödenemeyen kazancında tek kısa bildirim (#1139). Aynı gece bir daha söylenmez: null.
        internal string UnpaidNews(int owed)
        {
            if (unpaidTold) return null;
            unpaidTold = true;
            return $"No cash for a {Lang.Money(owed)} win. Guests trust you less.";
        }
        void Left(Guest g)
        {
            var a = BodyOf(g); bodies.Remove(g); if (!a) return; a.body.DropGlass(); if (g.why == Leave.Broke) Icon(a, Ico.Sad); else if (g.why is Leave.Angry or Leave.NotPaid) Icon(a, Ico.Fist); else if (g.why == Leave.NoSeat) Icon(a, Ico.Seat); if (g.why == Leave.Done && g.wallet > 0 && !g.paidAtMachine) a.KeepChips(); a.SendOut();
        }
        static void Icon(Agent a, Ico i) { if (StoryUI.I) StoryUI.I.Bubble(a.transform, 1.62f, i, 2.4f); }

        /// Oynayanlardan biri büyük kazanmış gibi yapar, para değişmez.
        public override void Dev(DevMenu m)
        {
            m.Button("Crowd at the table", () =>
            {
                if (!CanGather) return;
                int selected = G.Find<EdgePanel>()?.Shown ?? 0;
                if (Item(selected) is { } p && HouseEdge.Of(p.data.type) != null) { StartCrowd(p, G.Clock); return; }
                foreach (var b in bodies.Values)
                    if (b && b.Using && IsPlay(b.seat)) { StartCrowd(b.seat.item, G.Clock); if (spectators.Count > 0) break; }
            });
            m.Button("Raise the glasses", () => Round());
            m.Row("Winner's round", () => Sim is not { } s ? "-" : s.RoundBy == null ? "Not yet" : $"Guest {s.RoundBy.no}, toke {Lang.Money(s.Toke)}", ("Buy one", () =>
            {
                foreach (var (g, b) in bodies) if (b && b.Using && IsPlay(b.seat) && Sim.BuyRound(g, NightNumbers.RoundLeast(G.Venue.tier))) { roundAt = G.Clock; break; }
            }));
            m.Button("Order at the bar", () => { foreach (var g in bodies.Keys) if (g.why == Leave.None && Pour(g)) break; });
            m.Row("Big wins tonight", () => $"{Cheer.Wins}, hall looked {Cheer.Noticed}, last {Cheer.Tier}, record {Lang.Money(Data.record)}", ("Big win", () =>
        {
            var playing = new List<Agent>(); foreach (var b in bodies.Values) if (b && b.Using && IsPlay(b.seat)) playing.Add(b);
            if (playing.Count == 0) return;
            int selected = G.Find<EdgePanel>()?.Shown ?? 0;
            var a = playing.Find(b => b.seat.item.data.id == selected) ?? playing[Random.Range(0, playing.Count)];
            var item = a.seat.item;
            int seat = item.seats.IndexOf(a.seat);
            if (item.Bets != null && item.Ball == null) item.Bets.Played(seat, -1, true);
            else if (seat >= 0 && seat < item.Screens.Count) item.Screens[seat].Play(MachineGames.PreviewWin(item.data));
            Cheer.Won(a, item, G.Clock, nextWin);
            nextWin = (WinTier)(((int)nextWin + 1) % 3);
        }));
            // kalabalık gecenin yazıları ve balonları bir anda (#738); para değişmez
            m.Button("Crowded floor signs", () =>
            {
                int n = 0;
                foreach (var p in W.items.Values) if (HouseEdge.Of(p.data.type) != null) StoryUI.I.Gain(p, (n++ % 4) switch { 0 => 60, 1 => -120, 2 => 210, _ => 640 });
                n = 0;
                foreach (var b in bodies.Values) if (b && !b.wantsOut) Icon(b, n++ % 6 == 5 ? Ico.Coin : Ico.Glass);
            });
            // herkes sırayla küçük kazanç ya da kayıp yaşar ve bir bardak alır
            m.Button("Small reactions and drinks", () => { int n = 0; foreach (var b in bodies.Values) if (b && !b.wantsOut) { b.body.GiveGlass(PersonBody.GlassSeconds, n % PersonBody.FullTray); if (b.Using) b.body.Play(n % 2 == 0 ? Gesture.Win : Gesture.Lose, HallCheer.SmallSeconds); n++; } });
        }
    }
}
