using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Kasa bankosu ve önündeki sıra (#693): parası kalan müşteri çıkmadan önce bir gişeye uğrar, gişeler doluysa kısa bir sırada bekler.
    /// Yalnız görüntüdür; beklemenin hesabı PayLine'dadır (#850). Kasiyeri olmayan gişe çalışmaz. Eski modlar kendi yolunu kullanır (Agent.GoOut).
    public class CashLine : GameSystem
    {
        /// Bir bankonun önünde en çok kaç kişi bekler, aralarında kaç metre olur, en çok kaç saniye beklerler. Öneri.
        public const int Longest = 4;
        public const float Space = .6f, Patience = 20;
        /// Gişenin önündekiyle sıranın başı arası.
        const float Behind = .75f;

        public override int Order => 11; // müşteriler NightFloor'dan (10) sonra gelir

        class Line { public readonly List<Agent> waiting = new(); public List<Vector2> spots; public int nav = -1; }
        readonly Dictionary<int, Line> lines = new();
        readonly Dictionary<Agent, float> since = new();

        /// Bu gece gişeye varan, sıra uzun olduğu için uğramadan çıkan müşteri.
        public int Served { get; private set; }
        public int Skipped { get; private set; }
        public int Waiting => lines.Values.Sum(l => l.waiting.Count(a => a));

        static World W => World.I;

        public override void NightStart()
        {
            lines.Clear();
            since.Clear();
            (Served, Skipped) = (0, 0);
        }
        public override void NightEnd(NightReport report)
        {
            lines.Clear();
            since.Clear();
        }

        // ---------- gişeler ----------
        /// Pencerenin öbür yanında duran kasiyer. Yerinde değilse null.
        public static Agent Teller(Seat window)
        {
            foreach (var s in window.item.seats)
                if (s.spec.kind == SeatKind.Cashier && Mathf.Abs(s.spec.pos.x - window.spec.pos.x) < .01f && s.user && s.user.Using) return s.user;
            return null;
        }
        static bool Works(Seat s) => s.spec.kind == SeatKind.Stand && Teller(s) && Agent.Reachable(s);
        static Seat FreeWindow(PlacedItem desk, Vector2 from)
        {
            Seat best = null;
            foreach (var s in desk.seats)
                if (Works(s) && !s.user && (best == null || (Flat(s.Pos) - from).sqrMagnitude < (Flat(best.Pos) - from).sqrMagnitude)) best = s;
            return best;
        }
        static Vector2 Flat(Vector3 p) => new(p.x, p.z);

        // ---------- sıra ----------
        /// Çıkmak isteyen müşteri karar verirken sorar (Agent.GoOut). true: gişeye ya da sıraya gidiyor. false: doğru kapıya.
        public bool Next(Agent a)
        {
            foreach (var l in lines.Values) l.waiting.RemoveAll(x => !x || !x.wantsOut || !x.HasChips);
            var (id, line) = lines.Where(x => x.Value.waiting.Contains(a)).Select(x => (x.Key, x.Value)).FirstOrDefault();
            // kapanışta herkes çıkar, sıra dağılır
            if (G.Phase != Phase.Night || G.LightsOff) { line?.waiting.Remove(a); return false; }

            if (line == null)
            {
                // en az bekleyeni olan, sonra en yakın banko
                var desk = W.items.Values.Where(p => p && Staff.IsDesk(p.data) && G.OutOfUse(p.data) == null && p.seats.Exists(Works))
                    .OrderBy(p => LineOf(p).waiting.Count).ThenBy(p => (p.Footprint.c - a.Pos).sqrMagnitude).FirstOrDefault();
                if (!desk) return false;
                (id, line) = (desk.data.id, LineOf(desk));
                if (line.waiting.Count == 0 && FreeWindow(desk, a.Pos) is { } now) return Take(a, now);
                if (line.waiting.Count >= Spots(desk).Count) { Skipped++; return false; }
                line.waiting.Add(a);
                since[a] = G.Clock;
            }
            if (!W.items.TryGetValue(id, out var at) || !at) { line.waiting.Remove(a); return false; }

            int place = line.waiting.IndexOf(a);
            if (place == 0 && FreeWindow(at, a.Pos) is { } free) { line.waiting.RemoveAt(0); return Take(a, free); }
            var spots = Spots(at);
            if (place >= spots.Count || G.Clock - since.GetValueOrDefault(a) > Patience || !a.StandAt(spots[place], Act.Look, .3f, at.transform.position)) { line.waiting.Remove(a); Skipped++; return false; }
            return true;
        }

        Line LineOf(PlacedItem desk)
        {
            if (!lines.TryGetValue(desk.data.id, out var l)) lines[desk.data.id] = l = new Line();
            return l;
        }

        bool Take(Agent a, Seat window)
        {
            since.Remove(a);
            return a.TakeWindow(window);
        }

        /// Müşteri gişeye vardı (Agent): kasiyer parayı uzatır.
        public static void Arrived(Agent a)
        {
            if (Game.I?.Find<CashLine>() is not { } me || a.seat == null || Teller(a.seat) is not { } teller) return;
            me.Served++;
            teller.body.PayTo(a.body);
        }

        // ---------- bekleme yerleri ----------
        /// Bankonun önündeki yerler, ilki sıranın başı. Salon değişince yeniden bulunur.
        List<Vector2> Spots(PlacedItem desk)
        {
            var l = LineOf(desk);
            if (l.spots == null || l.nav != W.NavVersion) (l.spots, l.nav) = (SpotsOf(desk), W.NavVersion);
            return l.spots;
        }

        /// Sıra gişelerin önünden salona uzanır, yol kapalıysa döner. Gişelere, birbirine ve kapıya değmez, geçitleri tıkamaz.
        public static List<Vector2> SpotsOf(PlacedItem desk)
        {
            var list = new List<Vector2>();
            var windows = desk.seats.Where(s => s.spec.kind == SeatKind.Stand).Select(s => Flat(s.Pos)).ToList();
            if (windows.Count == 0) return list;
            Vector2 away = -desk.Footprint.ay.normalized, side = desk.Footprint.ax.normalized, middle = windows.Aggregate(Vector2.zero, (x, y) => x + y) / windows.Count;
            int region = W.nav.Region(Crowd.I.DoorInside);

            bool Fits(Vector2 p, float space) => W.nav.IsFree(p) && W.nav.Region(p) == region && (p - Crowd.I.DoorInside).sqrMagnitude > 1.7f && !W.data.rooms.Exists(z => HallPlan.Way(W.data, z).Contains(p, .1f))
                && windows.TrueForAll(w => (w - p).sqrMagnitude > .3f) && list.TrueForAll(q => (q - p).sqrMagnitude >= space * space);

            // başı: gişelerin ortasının önü, kapalıysa en yakını
            for (int ring = 0; ring < 7 && list.Count == 0; ring++)
                foreach (float x in new[] { 0, ring * .2f, -ring * .2f })
                    if (Fits(middle + away * Behind + side * x, 0)) { list.Add(middle + away * Behind + side * x); break; }

            var way = away;
            while (list.Count is > 0 and < Longest)
            {
                Vector2? best = null;
                float most = float.MinValue;
                for (int i = 0; i < 16; i++)
                {
                    float r = i * Mathf.PI / 8;
                    var d = new Vector2(Mathf.Cos(r), Mathf.Sin(r));
                    var p = list[^1] + d * Space;
                    float good = Vector2.Dot(d, way) + .4f * Vector2.Dot(d, away); // düz gitsin, olmuyorsa bankodan uzağa dönsün
                    if (good > most && Fits(p, Space - .02f)) (best, most) = (p, good);
                }
                if (best is not { } next) break;
                way = (next - list[^1]).normalized;
                list.Add(next);
            }
            return list;
        }

        // ---------- deneme ----------
        public override void Dev(DevMenu m)
        {
            m.Row("Cash desk", () => $"{Served} paid, {Waiting} waiting, {Skipped} went straight out", ("Send 6", () => Send(6)));
        }

        /// Oynayanlardan n kişi parasını alıp çıkmak ister.
        public int Send(int n)
        {
            if (G.Phase != Phase.Night || G.Find<NightShift>()?.Sim is not { } sim || G.Find<NightFloor>() is not { } floor) return 0;
            var list = sim.Inside.Where(g => g.why == Leave.None && g.wallet > 0 && floor.BodyOf(g)).Take(n).ToList();
            foreach (var g in list) sim.SendAway(g, Leave.Done);
            return list.Count;
        }
    }
}
