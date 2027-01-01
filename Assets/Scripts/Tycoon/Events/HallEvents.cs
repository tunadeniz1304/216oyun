using System.Collections.Generic;
using UnityEngine;

namespace Casino
{
    public partial class Agent
    {
        // Izgara son adımı yuvarlar. Poz ile çıkış yolunun başlangıcı aynı yerde olsun.
        internal void BrawlSpot(Vector2 at, Vector2 front)
        {
            pos = at;
            facing = 0;
            yaw = Mathf.Atan2(front.x, front.y) * Mathf.Rad2Deg;
            Apply(0);
        }
    }
}

namespace Casino.Tycoon
{
    /// Salon krizlerinin (OLAYLAR.md 1. grup) bütün sayıları.
    public static class HallTuning
    {
        // 1.1 sarhoş: bar açıkken kabaca yedi gecede bir (#602). Dörtte birken 60 gecede 12-13 kez çıkıyordu
        public const float DrunkSeconds = 18, DrunkChance = .15f, DrunkStay = 30;
        // 1.2 kavga: ihtimal müşteriyle artar, güvenlikle azalır (BALANCE)
        public const float FightSeconds = 20, FightWork = 1.5f;
        public const float FightBase = .06f, FightPerGuest = .001f, FightPerSecurity = .002f, FightLeast = .01f, FightMost = .25f;
        public const int FightHeat = 5, FightReputation = 2;
        // 1.3 masada kavga
        public const int BrawlMood = 10, PoliceHeat = 10, BanReputation = 4;
        public static readonly int[] Damage = { 75, 340, 1700 }; // mekâna göre, gecelik kârın ~%8,5'i (#652, #1234)
        // 1.4 kuyruk: sabır ve bekleme süreleri saniye
        public const float QueueSeconds = 14, ExtraWait = 25;
        public const int QueueLeast = 3, QueuePerNight = 2, QueueReputation = 2;
        /// Kapıya bakacak kimse yokken birikmenin simge olma ihtimali; kumarhanede yarısı (#435, #552). Ötekiler sessizce dağılır.
        public const float QueueShown = .5f, QueueShownCasino = .25f;
        /// Kapıdan başlayan bekleme yerleri (x: kapıya doğru, y: duvar boyunca). Hepsi kapı sahanlığında:
        /// sahanlığın dışında zemin yok, sokakta da araba yolu var.
        public static readonly Vector2[] Line = { new(0, 0), new(0, -.55f), new(0, .55f), new(.5f, 0), new(.5f, -.55f), new(.5f, .55f) };
    }

    /// 1.1 Sarhoş müşteri: tıklanınca garson ya da fedai kapıya götürür, bırakılırsa kavga çıkar.
    public class DrunkEvent : InstantEvent
    {
        public override string Id => "1.1";
        public override Ico Icon => Ico.Bottle;
        public override float Seconds => HallTuning.DrunkSeconds;
        public override float Chance => HallTuning.DrunkChance * (Rain.CurrentSeason(G) == Season.Summer ? 1.25f : 1f);
        public override Role[] Helpers => new[] { Role.Waiter, Role.Guard };
        public override bool Alone => false;
        public override string GrowsInto => "1.2";

        NightSim Sim => G.Find<NightShift>()?.Sim;
        public override bool CanHappen() => Sim != null && Sim.Plan.bar;

        /// Masada oturan biri içkiyi fazla kaçırır.
        public override bool Place(Live e)
        {
            if (!CanHappen()) return false;
            var seated = Sim.Inside.FindAll(g => g.table != null && !g.vip && g.kind is not (GuestType.Undercover or GuestType.NightShift)); // VIP odanın müşterisi salondaki olaylara karışmaz, sivil polis görevde içmez, vardiyadan çıkan tek içki içer
            if (seated.Count == 0) return false;

            e.guest = seated[Random.Range(0, seated.Count)];
            e.guest.stay = Mathf.Max(e.guest.stay, HallTuning.DrunkStay); // olay sürerken kalkıp gitmesin
            e.agent = G.Find<NightFloor>()?.BodyOf(e.guest);
            if (e.agent && e.agent.body.Drawn) e.agent.drunk = Mathf.Max(e.agent.drunk, Seconds);
            return true;
        }

        public override bool Over(Live e) => e.guest.why != Leave.None;
        public override void Solved(Live e)
        {
            if (e.agent && e.agent.body.Drawn) e.agent.drunk = Mathf.Max(e.agent.drunk, 6);
            Sim?.SendAway(e.guest);
        }
    }

    /// 1.2 Kavga: iki kişi oyunu bırakıp birbirine girer. Fedai kendisi ayırır, yoksa oyuncu tıklar.
    public class BrawlEvent : InstantEvent
    {
        /// Kavga edenlerin salondaki bedenleri. Kavga kart olursa cevaplanana kadar sürer.
        readonly List<Agent> fighters = new();
        internal int firstNo, secondNo;
        bool fought; // ısı ve itibar gecede bir kere

        public override string Id => "1.2";
        public override Ico Icon => Ico.Punch;
        public override float Seconds => HallTuning.FightSeconds;
        public override bool Tiring => true;
        public override float Chance => Mathf.Clamp(
            HallTuning.FightBase + (Sim?.Plan.guests ?? 0) * HallTuning.FightPerGuest - G.Value(Mod.Security) * HallTuning.FightPerSecurity,
            HallTuning.FightLeast, HallTuning.FightMost) * G.Value(StaffHelp.FightTimes);
        public override Role[] Helpers => new[] { Role.Guard };
        public override float WorkSeconds => HallTuning.FightWork;
        public override float IconHeight => 1.9f;
        public override string GrowsInto => "1.3";

        NightSim Sim => G.Find<NightShift>()?.Sim;
        Agent BodyOf(Guest g) => G.Find<NightFloor>()?.BodyOf(g);

        public override bool Place(Live e)
        {
            if (Sim == null) return false;
            var one = e.guest ?? Loser(); // sarhoştan büyüdüyse sarhoş
            if (one == null || one.why != Leave.None) return false;

            var other = Nearest(one);
            if (other == null)
            {
                if (e.guest != null) Sim.SendAway(one); // kavga edecek kimse yok, sarhoş kendi gider
                return false;
            }

            (firstNo, secondNo) = (one.no, other.no);
            Agent first = BodyOf(one), second = BodyOf(other);
            Sim.SendAway(one); // kavga ederken oynamasınlar
            Sim.SendAway(other);

            e.agent = null;
            e.guest = null;
            var world = World.I;
            if (world && Crowd.I)
            {
                // kavga başladığı yerde döner: ikisinin arasındaki en yakın boş nokta
                var mid = first && second ? (first.Pos2 + second.Pos2) / 2 : Crowd.I.DoorInside;
                if (!world.nav.Nearest(mid, 4, out e.spot, Mathf.Max(1, world.nav.Region(Crowd.I.DoorInside)))) e.spot = Crowd.I.DoorInside;
            }
            center = e.spot;
            axis = Vector2.right;
            float half = .3f;
            halfGap = 0;
            staged = world && Crowd.I && first && second && first.body.Drawn && second.body.Drawn;
            started = -1;
            guard = null;
            if (staged)
            {
                half = first.body.FightGap(second.body) * .5f;
                float best = -1;
                // İki yana da geri adım sığan doğrultuyu seç.
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * Mathf.PI / 8;
                    var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    float room = world.nav.LineFree(center - dir * .68f, center + dir * .68f) ? .68f :
                        world.nav.LineFree(center - dir * half, center + dir * half) ? half : 0;
                    if (room <= best) continue;
                    axis = dir;
                    best = room;
                    if (best >= .68f) break;
                }
            }
            Fight(first, center, -half);
            Fight(second, center, half);

            G.Count("fights");
            if (!fought)
            {
                fought = true;
                G.Add(Stat.Heat, HallTuning.FightHeat, "Fight");
                G.Add(Stat.Reputation, -HallTuning.FightReputation, "Fight");
            }
            return true;
        }

        /// Masadakilerden en çok kaybeden.
        Guest Loser()
        {
            Guest worst = null;
            foreach (var g in Sim.Inside)
                if (g.table != null && !g.vip && (worst == null || g.Net < worst.Net)) worst = g;
            return worst;
        }

        /// Salondaki en yakın başka müşteri; ekran yoksa ilk başkası.
        Guest Nearest(Guest one)
        {
            var from = BodyOf(one);
            Guest best = null;
            float near = float.MaxValue;
            foreach (var g in Sim.Inside)
            {
                if (g == one || g.vip) continue;
                var body = BodyOf(g);
                if (body && body.waitAt != null) continue; // kapıda bekleyen kavgaya girmez
                float d = from && body ? (body.Pos - from.Pos).sqrMagnitude : float.MaxValue;
                if (best != null && d >= near) continue;
                best = g;
                near = d;
            }
            return best;
        }

        /// Hesaptan çıkan müşterinin bedenini kapıya gitmeden geri alır.
        void Fight(Agent a, Vector2 mid, float side)
        {
            if (!a) return;
            a.wantsOut = false;
            a.hurry = 1.5f;
            var face = new Vector3(mid.x, 0, mid.y);
            var at = mid + axis * side;
            a.brain = x => x.GoNear(at, Act.Fight, 60, face);
            fighters.Add(a);
        }

        Vector2 center, axis, leftEnd, rightEnd;
        bool staged;
        float started, halfGap;
        Agent guard;
        internal Agent Left => fighters.Count > 0 ? fighters[0] : null;
        internal Agent Right => fighters.Count > 1 ? fighters[1] : null;

        public override void Watch()
        {
            if (!staged) return;
            var a = Left; var b = Right;
            if (guard)
            {
                float u = Mathf.Clamp01((G.Clock - started) / .62f);
                if (guard.body.partLeft) Back(a, -axis, leftEnd, u);
                if (guard.body.partRight) Back(b, axis, rightEnd, u);
                return;
            }
            if (!a || !b || a.body.act != Act.Fight || b.body.act != Act.Fight) return;
            if (started < 0)
            {
                halfGap = a.body.FightGap(b.body) * .5f;
                if (!World.I.nav.LineFree(center - axis * halfGap, center + axis * halfGap))
                {
                    var mid = (a.Pos + b.Pos) * .5f;
                    if (!World.I.nav.LineFree(mid - axis * halfGap, mid + axis * halfGap)) return;
                    center = mid;
                }
                started = G.Clock;
                a.BrawlSpot(center - axis * halfGap, axis);
                b.BrawlSpot(center + axis * halfGap, -axis);
                a.body.rival = b.body;
                b.body.rival = a.body;
                b.body.second = true;
            }
            a.body.exchange = b.body.exchange = G.Clock - started;
        }

        internal bool Separate(Agent helper, float seconds)
        {
            if (!staged || !helper.body.Drawn) return false;
            var nav = World.I.nav;
            int region = Mathf.Max(1, nav.Region(helper.Pos));
            if (nav.Region(center) != region && !nav.Nearest(center, 2.5f, out center, region)) return false;
            if (axis.x > axis.y) { axis = -axis; fighters.Reverse(); } // ayıranın yüzü kameraya
            guard = helper;
            started = G.Clock;
            guard.Halt(Act.Idle, seconds);
            guard.BrawlSpot(center, new Vector2(-axis.y, axis.x));
            guard.body.partLeft = Prepare(Left, -axis, out leftEnd);
            guard.body.partRight = Prepare(Right, axis, out rightEnd);
            guard.body.Play(Gesture.Part, Mathf.Max(seconds, 1.6f));
            return true;

            PersonBody Prepare(Agent a, Vector2 dir, out Vector2 end)
            {
                end = center;
                if (!a) return null;
                if (a.body.act != Act.Fight && (a.Pos - center).sqrMagnitude > 1)
                {
                    a.Halt(Act.Idle, seconds + 4);
                    return null;
                }
                a.Halt(Act.Idle, seconds + 4);
                float gap = guard.body.PartDistance(a.body);
                for (int i = 0; i <= 8; i++)
                {
                    float turn = ((i + 1) / 2) * (i % 2 == 0 ? 22.5f : -22.5f);
                    Vector2 away = Quaternion.Euler(0, 0, turn) * dir;
                    end = center + away * gap;
                    if (!nav.LineFree(center, end)) continue;
                    Back(a, dir, end, 0);
                    return a.body;
                }
                end = a.Pos;
                a.body.retreat = 1;
                return a.body;
            }
        }

        void Back(Agent a, Vector2 dir, Vector2 end, float u)
        {
            if (!a || a.body.retreat >= 1) return;
            var delta = end - center;
            float distance = Mathf.Max(0, delta.magnitude - Mathf.Max(halfGap, .39f));
            a.body.retreat = u;
            a.body.backStep = distance / a.transform.lossyScale.y;
            a.BrawlSpot(end - delta.normalized * (distance * (1 - u)), delta.sqrMagnitude > .001f ? -delta : -dir);
        }

        /// Kavga bitti: ikisi de kapıya.
        public void Release()
        {
            foreach (var a in fighters)
                if (a)
                {
                    a.body.rival = null;
                    a.body.retreat = -1;
                    a.SendOut();
                }
            staged = false;
            guard = null;
            fighters.Clear();
            firstNo = secondNo = 0;
        }

        public override void Solved(Live e) => Release();

        public override void Missed(Live e)
        {
            if (Sim == null) return;
            foreach (var g in Sim.Inside) g.mood = Mathf.Max(0, g.mood - HallTuning.BrawlMood);
            if (owner.Find(GrowsInto) is CardEvent { Unspoken: true }) Release(); // kartı soracak kimse yok: kavga kendi biter
        }

        public override void NightEnd(NightReport report)
        {
            Release();
            fought = false;
        }
    }

    /// 1.3 Masada kavga: durdurulmayan kavga büyür. Yalnız 1.2'den ya da F1'den gelir.
    public class BrawlCard : CardEvent
    {
        public override string Id => "1.3";
        public override string Default => "ban";
        public const string BannedIntro = " One is {banned}, the guest you barred.";
        string returning;
        public override string Intro(int times)
        {
            returning = RememberedName.Pick(G.Find<Guests>()?.Data.banned, times);
            return base.Intro(times) + (returning == null ? "" : BannedIntro.Replace("{banned}", returning));
        }
        public override StatChange[] Effects(string key) => key switch
        {
            "police" => new[] { Change(Stat.Heat, HallTuning.PoliceHeat) },
            "ban" => new[] { Change(Stat.Reputation, -HallTuning.BanReputation) },
            _ => None
        };
        public override float Weight => 0;
        public override bool Prepare() => !Unspoken;

        public override int Cost(string key) =>
            key == "pay" ? HallTuning.Damage[Mathf.Clamp(G.Venue.tier, 1, HallTuning.Damage.Length) - 1] : 0;

        public override Outcome Choose(string key)
        {
            if (key == "police") G.Add(Stat.Heat, HallTuning.PoliceHeat, "Police visit");
            else if (key == "ban")
            {
                G.Add(Stat.Reputation, -HallTuning.BanReputation, "Bad word of mouth");
                if (G.Find<Guests>() is { } guests)
                {
                    var fight = owner.Find("1.2") as BrawlEvent;
                    string first = returning ?? guests.NameOf(fight?.firstNo ?? 0);
                    int other = fight?.secondNo ?? 0;
                    string second = guests.NameOf(other);
                    guests.Ban(first);
                    guests.Ban(second == first ? guests.NameOf(other + 1) : second);
                }
            }

            (owner.Find("1.2") as BrawlEvent)?.Release();
            return Outcome.Done;
        }
    }

    /// 1.4 Kapıda kuyruk: salon dolunca bekleyenler birikir. Bara yönlendirilmezse gider.
    public class QueueEvent : InstantEvent
    {
        int tonight;

        public override string Id => "1.4";
        public override Ico Icon => Ico.Queue;
        public override float Seconds => HallTuning.QueueSeconds;
        public override Role[] Helpers => new[] { Role.Waiter, Role.Doorman, Role.Manager };
        /// Garson en sonda: kapıya bakan biri varsa içki servisi bölünmesin (#552).
        public override Role[] Duty => new[] { Role.Doorman, Role.Manager, Role.Waiter };
        public override float IconHeight => 1.9f;

        NightSim Sim => G.Find<NightShift>()?.Sim;
        List<Guest> Waiting => owner.Queue.Waiting(Sim);

        /// Zarla değil şartla gelir: yeterince kişi birikince.
        public override void Watch()
        {
            if (tonight >= HallTuning.QueuePerNight || Waiting.Count < HallTuning.QueueLeast + (Service.Has(G, Service.Door) ? 1 : 0)) return; // döner kapı yığılmayı geciktirir (#1003)
            float shown = G.Venue?.tier >= 3 ? HallTuning.QueueShownCasino : HallTuning.QueueShown;
            if (!(G.Find<Staff>() is { } staff && System.Array.Exists(Duty, staff.Has)) && G.Dice("queue " + tonight).NextDouble() >= shown)
            {
                tonight++;
                return;
            }
            if (owner.Start(Id) != null) tonight++;
        }

        public override bool Place(Live e)
        {
            if (Sim == null || !Sim.Plan.bar) return false;
            var waiting = Waiting;
            if (waiting.Count == 0) return false;

            foreach (var g in waiting) g.waited = 0; // süre dolmadan sabırları tükenmesin
            if (World.I && Crowd.I) e.spot = Crowd.I.DoorInside; // personel dışarı çıkmaz
            return true;
        }

        public override bool Over(Live e) => Waiting.Count == 0;

        public override void Solved(Live e)
        {
            foreach (var g in Waiting)
            {
                g.waited = NightNumbers.Patience - HallTuning.ExtraWait;
                g.thirst = 0; // hemen bir içki alır
                owner.Queue.SendToBar(g);
            }
        }

        public override void Missed(Live e)
        {
            // hesap kendi yoluyla gönderir: sabrı bitmiş sayılır
            foreach (var g in Waiting) g.waited = NightNumbers.Patience + 1;
            G.Add(Stat.Reputation, -HallTuning.QueueReputation, "Queue at the door");
        }

        public override void NightEnd(NightReport report) => tonight = 0;
    }

    /// 1.6 Masada ödeme tartışması (#1282): ileri safhada tam kadro olsa bile personel kendisi çözemez, patronun karar vermesi gerekir.
    public class TableDisputeEvent : InstantEvent
    {
        public override string Id => "1.6";
        public override Ico Icon => Ico.Bang;
        public override int MinTier => 2;
        public override float Seconds => 18f;
        public override float Chance => .12f;
        public override bool Alone => false;

        NightSim Sim => G.Find<NightShift>()?.Sim;

        public override bool CanHappen() => Sim != null && Sim.Inside.Exists(g => g.table != null && !g.vip);

        public override bool Place(Live e)
        {
            if (Sim == null) return false;
            var seated = Sim.Inside.FindAll(g => g.table != null && !g.vip);
            if (seated.Count == 0) return false;
            e.guest = seated[G.Dice("dispute").Next(seated.Count)];
            e.guest.stay = Mathf.Max(e.guest.stay, 25f);
            e.agent = G.Find<NightFloor>()?.BodyOf(e.guest);
            return true;
        }

        public override bool Over(Live e) => e.guest.why != Leave.None;

        public override void Solved(Live e) => owner.Open("1.7");

        public override void Missed(Live e)
        {
            G.Add(Stat.Trust, -3, "Table dispute");
            G.Add(Stat.Reputation, -1, "Table dispute");
        }
    }

    /// 1.7 Masa tartışması kararı (#1282): 1.6'ya tıklanınca açılır, rastgele seçilmez.
    public class TableDisputeCard : CardEvent
    {
        static readonly int[] PayCost = { 180, 650, 2400 }, CompCost = { 80, 280, 1000 };

        public override string Id => "1.7";
        public override string Default => "stand";
        public override int MinTier => 2;
        public override float Weight => 0;

        public override int Cost(string key) => key switch
        {
            "pay" => StaffEventTuning.ByTier(PayCost, G.Venue?.tier ?? 1),
            "comp" => StaffEventTuning.ByTier(CompCost, G.Venue?.tier ?? 1),
            _ => 0
        };

        public override StatChange[] Effects(string key) => key switch
        {
            "pay" => new[] { Change(Stat.Trust, 2), Change(Stat.Reputation, 1) },
            "comp" => new[] { Change(Stat.Trust, 1) },
            _ => new[] { Change(Stat.Trust, -2), Change(Stat.Reputation, -1) }
        };

        public override Outcome Choose(string key)
        {
            if (key == "pay") { G.Add(Stat.Trust, 2, Text.title); G.Add(Stat.Reputation, 1, Text.title); }
            else if (key == "comp") G.Add(Stat.Trust, 1, Text.title);
            else { G.Add(Stat.Trust, -2, Text.title); G.Add(Stat.Reputation, -1, Text.title); }
            return Outcome.Done;
        }
    }
}
