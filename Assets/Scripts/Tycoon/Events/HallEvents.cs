using System.Collections.Generic;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Salon krizlerinin (OLAYLAR.md 1. grup) bütün sayıları.
    public static class HallTuning
    {
        // 1.1 sarhoş
        public const float DrunkSeconds = 18, DrunkChance = .35f, DrunkStay = 30;
        // 1.2 kavga: ihtimal müşteriyle artar, güvenlikle azalır (BALANCE)
        public const float FightSeconds = 20, FightWork = 1.5f;
        public const float FightBase = .06f, FightPerGuest = .001f, FightPerSecurity = .002f, FightLeast = .01f, FightMost = .25f;
        public const int FightHeat = 5, FightReputation = 2;
        // 1.3 masada kavga
        public const int BrawlMood = 10, PoliceHeat = 10, BanReputation = 4;
        public static readonly int[] Damage = { 50, 100, 200 }; // mekâna göre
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
            var seated = Sim.Inside.FindAll(g => g.table != null);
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
        bool fought; // ısı ve itibar gecede bir kere

        public override string Id => "1.2";
        public override Ico Icon => Ico.Punch;
        public override float Seconds => HallTuning.FightSeconds;
        public override float Chance => Mathf.Clamp(
            HallTuning.FightBase + (Sim?.Plan.guests ?? 0) * HallTuning.FightPerGuest - G.Value(Mod.Security) * HallTuning.FightPerSecurity,
            HallTuning.FightLeast, HallTuning.FightMost);
        public override Role[] Helpers => new[] { Role.Guard };
        public override float WorkSeconds => HallTuning.FightWork;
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

            Agent first = BodyOf(one), second = BodyOf(other);
            Sim.SendAway(one); // kavga ederken oynamasınlar
            Sim.SendAway(other);

            e.agent = null;
            e.guest = null;
            var world = World.I;
            if (world && Crowd.I && !world.nav.RandomFree(world.nav.Region(Crowd.I.DoorInside), out e.spot)) e.spot = Crowd.I.DoorInside;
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
                if (g.table != null && (worst == null || g.Net < worst.Net)) worst = g;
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
                if (g == one) continue;
                var body = BodyOf(g);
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
        }

        public override void Solved(Live e) => Release();

        public override void Missed(Live e)
        {
            if (Sim == null) return;
            foreach (var g in Sim.Inside) g.mood = Mathf.Max(0, g.mood - HallTuning.BrawlMood);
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
        public override float Weight => 0;

        public override int Cost(string key) =>
            key == "pay" ? HallTuning.Damage[Mathf.Clamp(G.Venue.tier, 1, HallTuning.Damage.Length) - 1] : 0;

        public override Outcome Choose(string key)
        {
            if (key == "police") G.Add(Stat.Heat, HallTuning.PoliceHeat, "Police visit");
            else if (key == "ban") G.Add(Stat.Reputation, -HallTuning.BanReputation, "Bad word of mouth");

            (owner.Find("1.2") as BrawlEvent)?.Release();
            return Outcome.Done;
        }
    }
}
