using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Hesaptaki müşterileri salonda gösterir: kim geldi, nereye oturdu, kazandı mı, neden gitti.
    /// Hesaba karışmaz. Salon yoksa (testte ve gece atlanırken) hiçbir şey yapmaz.
    public class NightFloor : GameSystem
    {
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
            bodies.Clear(); unseen.Clear(); pours.Clear(); Cheer.Clear(); Cheer.Started = Cheered; if (Sim == null) return; Sim.Arrived += Arrived; Sim.Seated += Seated; Sim.Played += Played; Sim.Drank += Drank; Sim.NotPaid += NotPaid; Sim.Left += Left;
        }
        public override void NightEnd(NightReport report) { bodies.Clear(); unseen.Clear(); pours.Clear(); Cheer.Clear(); }

        bool Hidden => !Stage || G.Skipping;
        void Arrived(Guest g) { if (Hidden) return; var a = C.Send(Role.Guest); a.brain = x => Think(x, g); a.hurry = 1.35f; bodies[g] = a; }

        /// Boşta kalan insan ne yapacağını buradan öğrenir.
        void Think(Agent a, Guest g)
        {
            if (g.why != Leave.None) { a.SendOut(); return; }
            if (g.table == null && Sim.Kept(g)) { if (!a.GoNear(C.DoorInside + BesideDoor, Act.Look, 1, a.transform.position + Vector3.right)) a.Halt(Act.Look, 1); return; }
            if (g.table != null && Item(g.table.id) is { } p && p) { if (Free(p, a) is { } s && a.GoToSeat(s)) return; if (a.GoNear(new Vector2(p.data.x, p.data.z), Act.Look, 1.5f, p.transform.position)) return; }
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
        static Seat Lounge(Guest g) { Seat pick = null; int n = 0; foreach (var p in W.items.Values) if (VipRoom.MayEnter(g, new Vector2(p.data.x, p.data.z))) foreach (var s in p.seats) if (s.spec.kind is SeatKind.Lounge or SeatKind.Bar && !s.user && Agent.Reachable(s) && Random.Range(0, ++n) == 0) pick = s; return pick; }

        /// Yer açıldı ya da masa değişti: elindekini bırakıp yeniden düşünsün.
        void Seated(Guest g)
        {
            if (BodyOf(g) is not { } a) return; if (a.StateName is "Use" or "SitDown") { a.StandUp(); return; } if (a.StateName != "Walk") return; if (a.seat != null) { a.seat.user = null; a.seat = null; } a.Halt(Act.Idle, 0);
        }

        /// Hesap, masasından uzaktaki müşteriyi de oynatır: gecenin parası ekrandan bağımsızdır. O elin görüntüsü olmaz (#694):
        /// boş masada top dönmez, kazancı da o masada oynayan biri olunca yazılır.
        void Played(Guest g, GameTable t, int gain)
        {
            if (Hidden) return;
            var item = Item(t.id);
            var a = BodyOf(g);
            bool here = item && a && a.Using && a.seat.item == item, big = HouseEdge.Big(t.type, g.bet, gain);
            if (item)
            {
                item.earned += gain;
                Show(item, gain, here);
                if (here) item.Hand();
            }
            if (!a) return;
            if (here) item.Bets?.Played(item.seats.IndexOf(a.seat), gain, big);
            a.Stay(HouseEdge.Of(t.type).pace);
            if (item) G.Played(a, item);

            if (big) { if (here || G.Find<RoomVisits>()?.Away(a) != true) Cheer.Won(a, item, G.Clock); }
            else if (gain < 0) Cheer.Small(a, item, true, Random.value < .15f, G.Clock);
            else if (gain > 0 && (g.wallet < g.bet * 2 || g.hands % 2 == 0)) Cheer.Small(a, item, false, g.wallet < g.bet * 2, G.Clock);
        }
        static void Cheered(Agent a) { Icon(a, Ico.Coin); Sfx.Play("win"); }
        public override void Tick(float dt)
        {
            if (Hidden) return;
            foreach (var (g, a) in bodies) if (a && a.Using && g.why == Leave.None && g.table != null && a.seat.item == Item(g.table.id)) a.KeepSeat();
            Cheer.Tick(G.Clock);
            NextPour();
        }
        /// Küçük kazançlar birikip görünür: ekrandaki sayıların toplamı kasaya girenle aynı kalır.
        void Show(PlacedItem item, int gain, bool now = true) { int sum = unseen.GetValueOrDefault(item.data.id) + gain; if (!now || Mathf.Abs(sum) < 20) { unseen[item.data.id] = sum; return; } unseen[item.data.id] = 0; StoryUI.I.Gain(item, sum); }

        void Drank(Guest g, int pay) { if (Hidden) return; if (BodyOf(g) is { } a) { Icon(a, Ico.Glass); if (a.body.HasGlass || !Pour(g)) a.body.GiveGlass(PersonBody.GlassSeconds, a.body.HasGlass ? -1 : g.no % PersonBody.FullTray); } foreach (var p in W.items.Values) if (p.data.type == "bar") { Show(p, pay); return; } }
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
        void NotPaid(Guest g, int owed) { if (!Hidden && BodyOf(g) is { } a) { Icon(a, Ico.Bang); Sfx.Play("no"); } }
        void Left(Guest g)
        {
            var a = BodyOf(g); bodies.Remove(g); if (!a) return; a.body.DropGlass(); if (g.why == Leave.Broke) Icon(a, Ico.Sad); else if (g.why is Leave.Angry or Leave.NotPaid) Icon(a, Ico.Fist); else if (g.why == Leave.NoSeat) Icon(a, Ico.Seat); if (g.why == Leave.Done && g.wallet > 0) a.KeepChips(); a.SendOut();
        }
        static void Icon(Agent a, Ico i) => StoryUI.I.Bubble(a.transform, 1.62f, i, 2.4f);

        /// Oynayanlardan biri büyük kazanmış gibi yapar, para değişmez.
        public override void Dev(DevMenu m)
        {
            m.Button("Order at the bar", () => { foreach (var g in bodies.Keys) if (g.why == Leave.None && Pour(g)) break; });
            m.Row("Big wins tonight", () => $"{Cheer.Wins}, hall looked {Cheer.Noticed}", ("Big win", () =>
        {
            var playing = new List<Agent>(); foreach (var b in bodies.Values) if (b && b.Using && IsPlay(b.seat)) playing.Add(b);
            if (playing.Count == 0) return;
            int selected = G.Find<EdgePanel>()?.Shown ?? 0;
            var a = playing.Find(b => b.seat.item.data.id == selected) ?? playing[Random.Range(0, playing.Count)];
            var item = a.seat.item;
            int seat = item.seats.IndexOf(a.seat);
            if (item.Bets != null && item.Ball == null) item.Bets.Played(seat, -1, true);
            else if (seat >= 0 && seat < item.Screens.Count) item.Screens[seat].Play(MachineGames.PreviewWin(item.data));
            Cheer.Won(a, item, G.Clock);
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
