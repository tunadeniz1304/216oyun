using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Masa bulamadan kapıya gelenler dışarıda sıraya girer. Yalnız görüntüdür, sabrı hesap tutar.
    class DoorQueue
    {
        readonly List<(Guest guest, Agent body)> line = new();
        /// Bara yönlendirilenler: artık kapıda bekleyen sayılmaz.
        readonly HashSet<Guest> atBar = new();

        /// Kapıda yer bekleyenler. Ekran olmasa da hesaptan bilinir. Tayfa ve gece vardiyası beklemez, bara geçer; oyalanacak yer bulan (#995) ve bardan Keno oynayan (#973) da içeridedir.
        public List<Guest> Waiting(NightSim sim) =>
            sim == null ? new() : sim.Inside.FindAll(g => g.table == null && g.pastime == null && !g.atBar && !g.Patient && !atBar.Contains(g) && !sim.Kept(g));

        public void Clear()
        {
            line.Clear();
            atBar.Clear();
        }

        public void Tick(Game game)
        {
            var floor = game.Find<NightFloor>();
            var sim = game.Find<NightShift>()?.Sim;
            if (floor == null || sim == null || game.Skipping || !Crowd.I) return;

            for (int i = line.Count - 1; i >= 0; i--)
            {
                var (guest, body) = line[i];
                if (body && guest.why == Leave.None && guest.table == null && guest.pastime == null && !guest.atBar) continue;
                // yer açıldıysa içeri girer; gidiyorsa waitAt kalır, kapıdan girmeden döner
                if (body && guest.why == Leave.None) body.waitAt = null;
                line.RemoveAt(i);
            }

            foreach (var guest in sim.Inside)
            {
                if (line.Count >= HallTuning.Line.Length) break;
                if (guest.table != null || guest.pastime != null || guest.atBar || guest.Patient || atBar.Contains(guest) || sim.Kept(guest)) continue;
                var body = floor.BodyOf(guest);
                if (!body || body.StateName != "Enter" || line.Exists(x => x.guest == guest)) continue;
                line.Add((guest, body));
            }

            // öndeki gidince arkadakiler kayar
            for (int i = 0; i < line.Count; i++)
                line[i].body.waitAt = Crowd.I.DoorOutside + HallTuning.Line[i];
        }

        /// İçeri alınır, yer açılana kadar barda bir içkiyle bekler.
        public void SendToBar(Guest guest)
        {
            atBar.Add(guest);
            int at = line.FindIndex(x => x.guest == guest);
            if (at < 0) return;

            var body = line[at].body;
            line.RemoveAt(at);
            if (!body) return;
            body.waitAt = null;

            var think = body.brain;
            body.brain = a =>
            {
                if (guest.why != Leave.None || guest.table != null || !GoToBar(a)) think?.Invoke(a);
            };
        }

        internal static bool GoToBar(Agent a)
        {
            foreach (var item in World.I.items.Values)
            {
                if (!Bars.CanServe(item.data)) continue;
                foreach (var seat in item.seats)
                    if (seat.spec.kind == SeatKind.Bar && Agent.Reachable(seat) && a.GoToSeat(seat)) return true;
                var at = item.transform.position;
                return a.GoNear(new Vector2(at.x, at.z), Act.Drink, 4, at);
            }
            return false;
        }
    }
}
