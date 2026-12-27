using System.Collections.Generic;
using UnityEngine;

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
        public static readonly int[] Damage = { 50, 230, 1000 }; // mekâna göre, gecelik kârın ~%8,5'i (#652)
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
        public override float Chance => HallTuning.DrunkChance;
        public override Role[] Helpers => new[] { Role.Waiter, Role.Guard };
        public override bool Alone => false;
        public override string GrowsInto => "1.2";

        NightSim Sim => G.Find<NightShift>()?.Sim;
        public override bool CanHappen() => Sim != null && Sim.Plan.bar;

        /// Masada oturan biri içkiyi fazla kaçırır.
        public override bool Place(Live e)
        {
            if (!CanHappen()) return false;
            var seated = Sim.Inside.FindAll(g => g.table != null && !g.vip && g.kind != GuestType.Undercover); // VIP odanın müşterisi salondaki olaylara karışmaz, sivil polis görevde içmez
            if (seated.Count == 0) return false;

            e.guest = seated[Random.Range(0, seated.Count)];
            e.guest.stay = Mathf.Max(e.guest.stay, HallTuning.DrunkStay); // olay sürerken kalkıp gitmesin
            e.agent = G.Find<NightFloor>()?.BodyOf(e.guest);
            return true;
        }

        public override bool Over(Live e) => e.guest.why != Leave.None;
        public override void Solved(Live e) => Sim?.SendAway(e.guest);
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
        public override float Chance => Mathf.Clamp(
            HallTuning.FightBase + (Sim?.Plan.guests ?? 0) * HallTuning.FightPerGuest - G.Value(Mod.Security) * HallTuning.FightPerSecurity,
            HallTuning.FightLeast, HallTuning.FightMost);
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
            Fight(first, e.spot, -.3f);
            Fight(second, e.spot, .3f);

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
            a.brain = x => x.GoNear(mid + new Vector2(side, 0), Act.Fight, 60, face);
            fighters.Add(a);
        }

        /// Kavga bitti: ikisi de kapıya.
        public void Release()
        {
            foreach (var a in fighters)
                if (a) a.SendOut();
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
            if (tonight >= HallTuning.QueuePerNight || Waiting.Count < HallTuning.QueueLeast) return;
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
}
