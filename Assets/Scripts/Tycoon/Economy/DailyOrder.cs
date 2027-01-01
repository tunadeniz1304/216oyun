using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Sabah tek istek, sorulmadan kabul edilir: reddetmenin hiçbir faydası yoktu (#1235). Ödülden önceki hesap yarının ölçüsü olur.
    public class DailyOrder : GameSystem<DailyOrder.Save>
    {
        public enum Kind { None, GameHands, Hands, Drinks, Guests, Profit, Bets, Satisfaction, NoFight, AllPaid }
        /// Eski kayıtlar için durur. Yeni sipariş hep Accepted gelir.
        public enum Choice { Pending, Accepted, Refused }

        [Serializable] public class Save
        {
            public Kind kind;
            public Choice choice;
            public string game;
            public int target;
            public bool paid, forced;
            public int hands, drinks, guests, profit, bets, satisfaction;
            public List<Counter> games = new();
            public List<Sample> nights = new();
            public bool recorded;
            public int streak;
        }

        [Serializable] public class Sample
        {
            public int hands, drinks, guests, profit, bets, satisfaction;
            public List<Counter> games = new();
        }

        public override int Order => 71; // gala geliri de kâra girsin, sıralama ödülü saysın
        NightSim Sim => G.Find<NightShift>()?.Sim;
        int fights;
        bool Clean => Data.kind is Kind.NoFight or Kind.AllPaid;
        bool Money => Data.kind is Kind.Drinks or Kind.Profit or Kind.Bets;
        int Cash => G.Venue.tier switch { 1 => 50, 2 => 220, _ => 900 };
        public string Reward => Clean ? "Reputation +1" : Lang.Money(Cash);
        public bool Visible => Data.kind != Kind.None && !BoatNight.Tonight && !Data.paid && Data.choice != Choice.Refused &&
            (G.Phase == Phase.Day || Data.choice == Choice.Accepted && G.Phase is Phase.Night or Phase.Closing);

        public override void MovedIn() => ResetData();
        /// Eski kayıtta cevap bekleyen sipariş kabul edilmiş sayılır.
        public override void Loaded() { if (Data.choice == Choice.Pending) Data.choice = Choice.Accepted; }

        Sample Last() => new()
        {
            hands = Data.hands, drinks = Data.drinks, guests = Data.guests, profit = Data.profit,
            bets = Data.bets, satisfaction = Data.satisfaction, games = new List<Counter>(Data.games)
        };

        // Eski kayıtta tek gece var. Özel geceyle boş listeyi doldurma.
        List<Sample> History()
        {
            Data.nights ??= new();
            if (!Data.recorded && Data.nights.Count == 0 && Data.guests > 0) return new List<Sample> { Last() };
            return Data.nights;
        }

        static int Median(IEnumerable<int> values)
        {
            var sorted = values.OrderBy(x => x).ToArray();
            return sorted[(sorted.Length - 1) / 2];
        }

        bool Boosted()
        {
            var city = G.Find<CityNights>()?.Data;
            return G.Find<LateGoals>()?.GalaBooked == true || city != null &&
                (city.holiday == G.Night || city.pressFrom <= G.Night && G.Night <= city.pressUntil);
        }

        public override void DayStart() => Offer(false);

        static int Target(int last)
        {
            int step = last < 30 ? 1 : last < 100 ? 5 : last < 500 ? 10 : last < 2000 ? 50 : 100;
            return Mathf.RoundToInt(last * 1.1f / step) * step;
        }

        // Bu gecenin masaları ve misafirleri ne kadar bahis kaldırabilir? Teklif öncesi üst sınır.
        public static int BetCapacity(NightPlan plan)
        {
            if (plan == null || plan.tables == null || plan.guests + plan.vips <= 0) return 0;
            float pocket = NightNumbers.Pocket(plan.tier, plan.trust);
            float Budget(GuestRow row) => (row.minBudget + row.maxBudget) * .5f * row.risk * pocket;
            float all = 0, weighted = 0;
            foreach (var row in NightNumbers.Types)
            {
                float w = NightNumbers.Share(row, plan.tier) * (plan.pull != null && plan.pull.TryGetValue(row.kind, out var k) ? k : 1f);
                all += w; weighted += w * Budget(row);
            }
            if (all <= 0)
            {
                all = 0; weighted = 0;
                foreach (var row in NightNumbers.Types)
                {
                    float w = NightNumbers.Share(row, plan.tier);
                    all += w; weighted += w * Budget(row);
                }
            }
            float regBudget = all > 0 ? weighted / all : 0;
            var gambler = NightNumbers.Of(GuestType.Gambler);
            float vipBudget = Budget(gambler) * NightNumbers.VipPocket;
            float activeSeatSec = Math.Max(0f, Tuning.NightLength - NightNumbers.WalkTime);
            float guestPlaySec = (NightNumbers.StayMin + NightNumbers.StayMax) * .5f;
            float vipSeatSec = 0, vipRateWeighted = 0, regSeatSec = 0, regRateWeighted = 0;
            foreach (var t in plan.tables)
            {
                if (!t.open || t.seats <= 0) continue;
                var game = HouseEdge.Of(t.type);
                if (game == null || game.pace <= 0) continue;
                float sec = t.seats * activeSeatSec;
                float betPerSec = Math.Max(2f, (t.vip ? vipBudget : regBudget) * game.stake) * t.Speed / game.pace;
                if (t.vip)
                {
                    if (plan.vips <= 0) continue;
                    vipSeatSec += sec;
                    vipRateWeighted += sec * betPerSec;
                }
                else
                {
                    regSeatSec += sec;
                    regRateWeighted += sec * betPerSec;
                }
            }
            float total = 0;
            if (vipSeatSec > 0) total += Math.Min(vipSeatSec, plan.vips * guestPlaySec) * (vipRateWeighted / vipSeatSec);
            if (regSeatSec > 0)
            {
                int regGuests = vipSeatSec > 0 ? plan.guests : plan.guests + plan.vips;
                if (regGuests > 0) total += Math.Min(regSeatSec, regGuests * guestPlaySec) * (regRateWeighted / regSeatSec);
            }
            return Mathf.FloorToInt(total);
        }

        void Offer(bool dev)
        {
            var previous = Data.kind;
            Data.kind = Kind.None;
            Data.choice = Choice.Accepted;
            Data.paid = Data.forced = false;
            if (G.Venue == null) return;
            var nights = History();
            if (!dev && (G.Night < 3 || nights.Count == 0 || G.Find<FirstNight>()?.Guiding == true)) return;
            var plan = G.Find<NightShift>()?.Plan();
            int guests = plan == null ? 0 : plan.guests + plan.vips;
            if (!dev && guests == 0) return;

            var dice = G.Dice("daily order");
            var pool = new List<(Kind kind, int target, string game)>();
            void Add(Kind kind, int target, string game = null)
            {
                if (target > 0 && kind != previous) pool.Add((kind, target, game));
            }

            Add(Kind.NoFight, 1);
            Add(Kind.AllPaid, 1);
            if (guests > 0 && nights.Count > 0)
            {
                int Goal(Func<Sample, int> value) => Target(Median(nights.Select(value)));
                var games = nights.SelectMany(n => n.games).Where(c => c.n > 0)
                    .GroupBy(c => c.key).Where(g => plan.tables.Exists(t => t.type == g.Key && t.open && t.seats > 0 && (!t.vip || plan.vips > 0))).ToList();
                if (games.Count > 0)
                {
                    var game = games[dice.Next(games.Count)];
                    Add(Kind.GameHands, Target(Median(game.Select(c => c.n))), game.Key);
                }
                Add(Kind.Hands, Goal(n => n.hands));
                int betGoal = Goal(n => n.bets);
                int betCap = BetCapacity(plan);
                if (betCap > 0 && betGoal <= betCap) Add(Kind.Bets, betGoal);
                if (plan.bar) Add(Kind.Drinks, Goal(n => n.drinks));
                Add(Kind.Guests, Math.Min(Goal(n => n.guests), guests));
                Add(Kind.Profit, Goal(n => n.profit));
                Add(Kind.Satisfaction, Math.Min(100, Goal(n => n.satisfaction)));
            }
            (Data.kind, Data.target, Data.game) = pool[dice.Next(pool.Count)];
        }

        public override void NightStart() => fights = G.CountOf("fights");

        string Hands => Data.target == 1 ? "1 hand" : $"{Data.target} hands";
        public string Sentence => Data.kind switch
        {
            Kind.GameHands => $"Play {Hands} of {HouseEdge.Of(Data.game).name} tonight.",
            Kind.Hands => $"Play {Hands} tonight.",
            Kind.Drinks => $"Earn {Lang.Money(Data.target)} at the bar.",
            Kind.Guests => Data.target == 1 ? "Welcome 1 guest." : $"Welcome {Data.target} guests.",
            Kind.Profit => $"Make {Lang.Money(Data.target)} profit.",
            Kind.Bets => $"Reach {Lang.Money(Data.target)} in bets placed.",
            Kind.Satisfaction => $"Reach {Data.target}% Mood.",
            Kind.NoFight => "Keep the night free of fights.",
            Kind.AllPaid => "Pay every win tonight.",
            _ => "None"
        };

        int Value()
        {
            if (Data.forced) return Data.target;
            if (G.Phase is not (Phase.Night or Phase.Closing)) return 0;
            return Data.kind switch
            {
                Kind.GameHands => Sim.Plan.tables.Where(t => t.type == Data.game).Sum(t => t.hands),
                Kind.Hands => Sim.Plan.tables.Sum(t => t.hands),
                Kind.Drinks => Sim.Drinks,
                Kind.Guests => Sim.Guests.Count,
                Kind.Profit => G.Core.today.Profit,
                Kind.Bets => Sim.Plan.tables.Sum(t => t.bets),
                Kind.Satisfaction => Sim.Guests.Count == 0 ? 0 : Mathf.FloorToInt(G.Get(Stat.Satisfaction)),
                Kind.NoFight => Sim.Plan.tables.Sum(t => t.hands) > 0 && G.CountOf("fights") == fights ? 1 : 0,
                Kind.AllPaid => Sim.Plan.tables.Sum(t => t.hands) > 0 && Sim.Unpaid == 0 ? 1 : 0,
                _ => 0
            };
        }

        public string Progress => Clean
            ? (G.Phase == Phase.Day || Sim.Plan.tables.Sum(t => t.hands) == 0 ? "Tonight" : Value() == 1 ? "On track" : "Missed")
            : Money ? $"{Lang.Money(Value())} / {Lang.Money(Data.target)}" : $"{Value()} / {Data.target}";

        public override void NightEnd(NightReport report)
        {
            if (Data.paid || G.OnBoat) return; // gemi gecesi ne siparişi bozar ne ölçüsüne girer
            Data.nights = History();
            Data.recorded = true;
            Data.guests = Sim?.Guests.Count ?? 0;
            Data.games.Clear();
            if (Data.guests > 0)
            {
                foreach (var t in Sim.Plan.tables.Where(t => t.hands > 0).GroupBy(t => t.type))
                    Data.games.Add(new Counter { key = t.Key, n = t.Sum(x => x.hands) });
                Data.hands = Data.games.Sum(c => c.n);
                Data.bets = Sim.Plan.tables.Sum(t => t.bets);
                Data.drinks = Sim.Drinks;
                Data.profit = report.Profit;
                Data.satisfaction = Mathf.FloorToInt(G.Get(Stat.Satisfaction));
                if (!Boosted())
                {
                    Data.nights.Add(Last());
                    if (Data.nights.Count > 3) Data.nights.RemoveAt(0);
                }
            }
            if (Data.kind == Kind.None) return;
            if (Data.choice != Choice.Accepted || Value() < Data.target)
            {
                Data.streak = 0;
                return;
            }
            Data.paid = true;
            G.Add(Clean ? Stat.Reputation : Stat.Cash, Clean ? 1 : Cash, "Daily order");
            report.good.Add("Daily order done. " + Reward);
            if (++Data.streak < 3) return;
            Data.streak = 0;
            G.Add(Stat.Reputation, 1, "Daily order streak");
            report.good.Add("3 daily orders in a row. Reputation +1");
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Today", () => Sentence);
            m.Row("Bet capacity", () => G.Venue == null ? "-" : Lang.Money(BetCapacity(G.Find<NightShift>()?.Plan())));
            m.Button("New daily order", () => { if (G.Phase == Phase.Day) Offer(true); });
            m.Button("Bet daily order", () => { if (G.Phase != Phase.Day || G.Venue == null) return; int cap = BetCapacity(G.Find<NightShift>()?.Plan()); if (cap <= 0) { if (Hud.I) Hud.I.Toast("No open tables"); return; } Data.kind = Kind.Bets; Data.game = null; Data.target = Target(Math.Max(50, cap / 2)); Data.choice = Choice.Pending; Data.paid = Data.forced = false; });
            m.Button("Finish daily order", () =>
            {
                if (Data.kind == Kind.None || Data.paid) return;
                Data.choice = Choice.Accepted;
                Data.forced = true;
            });
        }
    }
}
