using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Casino.Tycoon
{
    /// Sabah tek istek. Ödülden önceki hesap yarının ölçüsü olur.
    public class DailyOrder : GameSystem<DailyOrder.Save>
    {
        public enum Kind { None, GameHands, Hands, Drinks, Guests, Profit, Bets, Satisfaction, NoFight, AllPaid }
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
        }

        public override int Order => 71; // gala geliri de kâra girsin, sıralama ödülü saysın
        NightSim Sim => G.Find<NightShift>()?.Sim;
        int fights;
        bool Clean => Data.kind is Kind.NoFight or Kind.AllPaid;
        int Cash => G.Venue.tier switch { 1 => 50, 2 => 220, _ => 900 };
        public string Reward => Clean ? "Reputation +1" : Lang.Money(Cash);
        public bool Visible => Data.kind != Kind.None && !Data.paid && Data.choice != Choice.Refused &&
            (G.Phase == Phase.Day || Data.choice == Choice.Accepted && G.Phase is Phase.Night or Phase.Closing);

        public override void MovedIn()
        {
            Data.kind = Kind.None;
            Data.guests = 0;
        }

        public override void DayStart() => Offer(false);

        static int Target(int last)
        {
            int step = last < 30 ? 1 : last < 100 ? 5 : last < 500 ? 10 : last < 2000 ? 50 : 100;
            return Mathf.RoundToInt(last * 1.1f / step) * step;
        }

        void Offer(bool dev)
        {
            var previous = Data.kind;
            Data.kind = Kind.None;
            Data.choice = Choice.Pending;
            Data.paid = Data.forced = false;
            if (G.Venue == null) return;
            if (!dev && (G.Night < 3 || Data.guests == 0 || G.Find<FirstNight>()?.Guiding == true)) return;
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
            if (guests > 0 && Data.guests > 0)
            {
                var games = Data.games.FindAll(c => plan.tables.Exists(t => t.type == c.key && t.open && t.seats > 0 && (!t.vip || plan.vips > 0)));
                if (games.Count > 0)
                {
                    var game = games[dice.Next(games.Count)];
                    Add(Kind.GameHands, Target(game.n), game.key);
                }
                Add(Kind.Hands, Target(Data.hands));
                Add(Kind.Bets, Target(Data.bets));
                if (plan.bar) Add(Kind.Drinks, Target(Data.drinks));
                Add(Kind.Guests, Math.Min(Target(Data.guests), guests));
                if (Data.profit > 0) Add(Kind.Profit, Target(Data.profit));
                Add(Kind.Satisfaction, Math.Min(100, Target(Data.satisfaction)));
            }
            (Data.kind, Data.target, Data.game) = pool[dice.Next(pool.Count)];
        }

        public void Answer(bool accept)
        {
            if (!Visible || G.Phase != Phase.Day || Data.choice != Choice.Pending) return;
            Data.choice = accept ? Choice.Accepted : Choice.Refused;
            G.Save();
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
            Kind.Bets => $"Take {Lang.Money(Data.target)} in bets.",
            Kind.Satisfaction => $"Reach {Data.target}% satisfaction.",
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
                Kind.NoFight => G.CountOf("fights") == fights ? 1 : 0,
                Kind.AllPaid => Sim.Unpaid == 0 ? 1 : 0,
                _ => 0
            };
        }

        public string Progress => Clean ? (Value() == 1 ? "On track" : G.Phase == Phase.Day ? "Tonight" : "Missed") : $"{Value()} / {Data.target}";

        public override void NightEnd(NightReport report)
        {
            if (Data.paid) return;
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
            }
            if (Data.kind == Kind.None || Data.choice != Choice.Accepted || Value() < Data.target) return;
            Data.paid = true;
            G.Add(Clean ? Stat.Reputation : Stat.Cash, Clean ? 1 : Cash, "Daily order");
            report.good.Add("Daily order done. " + Reward);
        }

        public override void Dev(DevMenu m)
        {
            m.Row("Today", () => Sentence);
            m.Button("New daily order", () => { if (G.Phase == Phase.Day) Offer(true); });
            m.Button("Finish daily order", () =>
            {
                if (Data.kind == Kind.None || Data.paid) return;
                Data.choice = Choice.Accepted;
                Data.forced = true;
            });
        }
    }
}
