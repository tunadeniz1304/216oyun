using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Salonda şu an süren bir anlık olay.
    public class Live
    {
        public InstantEvent what;
        /// Olayın kişisi, eşyası ya da yeri. Üçünden biri dolu.
        public Agent agent;
        /// Olayın kişisinin hesaptaki karşılığı; büyüyerek gelen olaya da geçer.
        public Guest guest;
        public int item;
        public Vector2 spot;
        /// Kaçmasına kalan saniye. Personel yoldayken azalmaz.
        public float left;
        /// İşi üstlenen personel, yoksa null.
        public Agent helper;
        /// true: sahibi kendisi hallediyor, salonda simge çıkmaz (#435).
        public bool Quiet { get; internal set; }

        /// Oyuncuya ipucunda söylenen bedel. Sonradan artarsa ilk tıklama ödemez, yeni bedeli söyler (#597).
        public int Told { get; internal set; }

        /// Oyuncunun bu olay için ödediği. 0: personel gitti ya da bedeli yok.
        public int Spent { get; internal set; }

        internal float age, retry;
        internal bool paid, hadAgent, hadItem;

        public Vector3 At
        {
            get
            {
                if (agent) return agent.transform.position;
                if (item != 0 && World.I && World.I.items.TryGetValue(item, out var p) && p) return p.transform.position;
                return new Vector3(spot.x, 0, spot.y);
            }
        }
    }

    /// Anlık olaylar: süre, personel gönderme, büyüme.
    public partial class Events
    {
        const float AloneAfter = 3, RetryEvery = 1, ChanceFrom = 6, ChanceTo = 60;

        readonly List<Live> lives = new();
        readonly List<(float at, InstantEvent what)> instants = new();

        public IReadOnlyList<Live> Lives => lives;

        /// Olayı salonda başlatır. from: büyüyerek geldiği olay, yeri ondan alır. Olmadıysa null.
        public Live Start(string id, Live from = null)
        {
            if (Find(id) is not InstantEvent what) return null;
            if (G.Skipping || G.Phase != Phase.Night) return null;
            if (lives.Exists(l => l.what == what)) return null;

            var e = new Live { what = what, left = what.Seconds };
            if (from != null)
            {
                e.agent = from.agent;
                e.item = from.item;
                e.spot = from.spot;
                e.guest = from.guest;
            }
            if (!what.Prepare() || !what.Place(e)) return null;
            e.Told = what.Cost(e);

            e.hadAgent = e.agent;
            e.hadItem = e.item != 0 && World.I && World.I.items.ContainsKey(e.item);
            lives.Add(e);
            HandOver(e);
            Changed?.Invoke();
            return e;
        }

        /// Görevi bu olan biri boştaysa işi simge çıkmadan üstlenir. Ekran yoksa yürünecek yol da yoktur: iş o an biter.
        void HandOver(Live e)
        {
            var duty = e.what.Duty;
            if (duty.Length == 0 || G.Find<Staff>() is not { } staff) return;

            if (!Crowd.I || !World.I)
            {
                e.Quiet = System.Array.Exists(duty, staff.OnFloor);
                if (e.Quiet) Finish(e);
                return;
            }
            e.Quiet = true;
            if (!SendHelper(e, duty)) e.Quiet = false;
        }

        /// Oyuncu olaya tıkladı: uygun personel gider, yoksa oyuncu kendisi çözer.
        public void Attend(Live e)
        {
            if (!lives.Contains(e) || e.helper || !e.what.CanAttend) return;

            if (!e.paid)
            {
                int cost = e.what.Cost(e);
                if (cost > G.Cash)
                {
                    if (Hud.I) Hud.I.Toast("Not enough cash");
                    return;
                }
                if (cost > e.Told)
                {
                    e.Told = cost; // teknisyen artık gidemiyor
                    if (Hud.I) Hud.I.Toast($"It costs {Lang.Money(cost)} now. Click again");
                    return;
                }
                if (cost > 0) G.Add(Stat.Cash, -cost, e.what.Text.title);
                e.Spent = Mathf.Max(0, cost);
                e.paid = true;
            }
            if (!SendHelper(e, e.what.Helpers)) Finish(e);
        }

        bool SendHelper(Live e, Role[] roles)
        {
            var staff = G.Find<Staff>();
            if (staff == null || !Crowd.I || !World.I) return false;

            var at = e.what.Meet(e);
            var to = new Vector2(at.x, at.z);
            foreach (var role in roles)
            {
                var a = staff.Nearest(role, to);
                if (!a || !staff.Send(a, to, e.what.Work, e.what.WorkSeconds, () => { if (e.helper == a) Finish(e); })) continue;
                e.helper = a;
                Changed?.Invoke();
                return true;
            }
            return false;
        }

        void Finish(Live e)
        {
            if (!lives.Remove(e)) return;
            e.what.Solved(e);
            if (Hud.I && !e.Quiet) Hud.I.Toast(e.what.SolvedText(e), true);
            Changed?.Invoke();
        }

        void Miss(Live e)
        {
            lives.Remove(e);
            e.what.Missed(e);
            if (Hud.I) Hud.I.Toast(e.what.Text.missed);
            Changed?.Invoke();

            var next = e.what.GrowsInto;
            if (next == null) return;
            if (Find(next) is InstantEvent) Start(next, e);
            else Open(next);
        }

        void PlanInstants()
        {
            ClearInstants();
            if (G.Skipping) return;

            foreach (var x in events)
            {
                if (x is not InstantEvent what || what.Chance <= 0 || (G.Venue?.tier ?? 0) < what.MinTier) continue;
                var dice = G.Dice("instant " + what.Id);
                double pick = dice.NextDouble();
                float at = ChanceFrom + (float)dice.NextDouble() * (ChanceTo - ChanceFrom);
                if (pick < (what.Tiring ? Fatigue.Odds(what.Chance, at) : what.Chance)) instants.Add((at, what));
            }
        }

        void TickInstants(float dt)
        {
            // gece atlanırken kimse bakamaz: olaylar cezasız kalkar
            if (G.Skipping)
            {
                ClearInstants();
                return;
            }

            for (int i = 0; i < instants.Count; i++)
            {
                if (G.Clock < instants[i].at) continue;
                var what = instants[i].what;
                instants.RemoveAt(i--);
                if (what.CanHappen()) Start(what.Id);
            }
            foreach (var x in events)
                if (x is InstantEvent what) what.Watch();

            liveScratch.Clear();
            liveScratch.AddRange(lives);
            foreach (var e in liveScratch)
                if (lives.Contains(e)) TickLive(e, dt);
        }
        readonly List<Live> liveScratch = new();

        void TickLive(Live e, float dt)
        {
            // kişisi ya da eşyası gittiyse olay sessizce kalkar
            if (e.hadAgent && !e.agent || e.hadItem && World.I && !World.I.items.ContainsKey(e.item))
            {
                lives.Remove(e);
                Changed?.Invoke();
                return;
            }
            if (e.what.Over(e))
            {
                lives.Remove(e);
                Changed?.Invoke();
                return;
            }

            if (!ReferenceEquals(e.helper, null))
            {
                var staff = G.Find<Staff>();
                if (e.helper && staff != null && staff.IsBusy(e.helper)) return;
                e.helper = null; // kovuldu ya da işi düştü: süre kaldığı yerden sürer
                e.Quiet = false; // yetişemedi: simge çıkar
                Changed?.Invoke();
            }

            e.left -= dt;
            e.age += dt;
            if (e.what.Alone && e.age >= AloneAfter && (e.retry -= dt) <= 0 && !SendHelper(e, e.what.Helpers)) e.retry = RetryEvery;
            if (!e.helper && e.left <= 0) Miss(e);
        }

        void ClearInstants()
        {
            instants.Clear();
            if (lives.Count == 0) return;
            lives.Clear();
            Changed?.Invoke();
        }

        // ---------- salondan tıklama ----------
        public override bool Clicked(Agent a) => Click(e => a && e.agent == a);
        public override bool Clicked(PlacedItem item) => Click(e => item && e.item == item.data.id);

        bool Click(System.Predicate<Live> match)
        {
            var e = lives.Find(l => l.what.CanAttend && match(l));
            if (e == null) return false;
            Attend(e);
            return true;
        }
    }
}
