using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using Kind = Casino.Tycoon.DailyOrder.Kind;
using Choice = Casino.Tycoon.DailyOrder.Choice;

namespace Casino.Tests
{
    public class DailyOrderBetTests
    {
        Game g;
        DailyOrder order;
        NightSim Sim => g.Find<NightShift>().Sim;

        [TearDown] public void Down() => Game.Close();

        void Start()
        {
            g = Make.Map(order = new DailyOrder(), new NightShift());
            g.MoveIn(Make.Room(), 0);
            g.Core.seed = 9;
            var table = Catalog.Get("hilo").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
        }

        [Test]
        public void Money_orders_format_progress_with_dollar_signs_and_non_money_orders_keep_plain_numbers()
        {
            Start();
            order.Data.kind = Kind.Hands;
            order.Data.target = 40;
            order.Data.choice = Choice.Accepted;
            Assert.IsTrue(g.OpenNight());
            g.Tick(2);
            var table = Sim.Plan.tables.Single();

            table.bets = 450;
            order.Data.kind = Kind.Bets;
            order.Data.target = 1200;
            Assert.AreEqual("$450 / $1,200", order.Progress);

            g.Add(Stat.Cash, 23, "Drinks");
            order.Data.kind = Kind.Profit;
            order.Data.target = 40;
            Assert.AreEqual("$23 / $40", order.Progress);

            Sim.ServeDrink(Sim.Guests.First(), 15);
            order.Data.kind = Kind.Drinks;
            order.Data.target = 120;
            Assert.AreEqual("$15 / $120", order.Progress);

            table.hands = 5;
            order.Data.kind = Kind.Hands;
            order.Data.target = 40;
            Assert.AreEqual("5 / 40", order.Progress);

            order.Data.kind = Kind.Guests;
            order.Data.target = 40;
            Assert.AreEqual($"{Sim.Guests.Count} / 40", order.Progress);
            StringAssert.DoesNotContain("$", order.Progress);
        }

        [Test]
        public void Bet_order_sentence_explains_bets_placed_in_english()
        {
            Start();
            order.Data.kind = Kind.Bets;
            order.Data.target = 1200;
            Assert.AreEqual("Reach $1,200 in bets placed.", order.Sentence);
            Assert.IsFalse(LangCheck.IsTurkish(order.Sentence));
        }

        [Test]
        public void Bet_capacity_requires_open_playable_tables_and_guests()
        {
            Assert.AreEqual(0, DailyOrder.BetCapacity(null));

            var plan = new NightPlan { tier = 1, trust = 50, guests = 5 };
            Assert.AreEqual(0, DailyOrder.BetCapacity(plan));

            plan.tables.Add(new GameTable { type = "hilo", seats = 6, open = false });
            Assert.AreEqual(0, DailyOrder.BetCapacity(plan));

            plan.tables.Clear();
            plan.tables.Add(new GameTable { type = "hilo", seats = 6, open = true, vip = true });
            Assert.AreEqual(0, DailyOrder.BetCapacity(plan));

            plan.tables.Clear();
            plan.tables.Add(new GameTable { type = "hilo", seats = 6, open = true });
            Assert.Greater(DailyOrder.BetCapacity(plan), 0);

            plan.guests = 0;
            Assert.AreEqual(0, DailyOrder.BetCapacity(plan));
            plan.guests = 5;
            plan.tables = null;
            Assert.AreEqual(0, DailyOrder.BetCapacity(plan));
        }

        [Test]
        public void Bet_order_is_not_offered_when_target_exceeds_todays_table_capacity()
        {
            Start();
            g.Core.night = 3;
            order.Data.guests = 5;
            order.Data.bets = 50000;
            for (int seed = 0; seed < 100; seed++)
            {
                g.Core.seed = seed;
                order.Data.kind = Kind.None;
                order.DayStart();
                Assert.AreNotEqual(Kind.Bets, order.Data.kind, $"seed {seed}");
            }
        }

        [Test]
        public void Bet_order_is_offered_when_target_fits_todays_table_capacity()
        {
            Start();
            g.Core.night = 3;
            order.Data.guests = 5;
            order.Data.bets = 500;
            for (int seed = 0; seed < 100; seed++)
            {
                g.Core.seed = seed;
                order.Data.kind = Kind.None;
                order.DayStart();
                if (order.Data.kind != Kind.Bets) continue;
                Assert.AreEqual(550, order.Data.target);
                return;
            }
            Assert.Fail("No bet order");
        }

        [Test]
        public void Bet_order_survives_reload_and_pays_once_when_bets_reach_target()
        {
            Start();
            order.Data.kind = Kind.Bets;
            order.Data.target = 200;
            order.Data.choice = Choice.Accepted;
            Assert.AreEqual(Choice.Accepted, order.Data.choice);

            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(order = new DailyOrder(), new NightShift());
            g.Load(save);
            Assert.AreEqual(Kind.Bets, order.Data.kind);
            Assert.AreEqual(200, order.Data.target);
            Assert.AreEqual(Choice.Accepted, order.Data.choice);
            Assert.IsTrue(order.Visible);

            Assert.IsTrue(g.OpenNight());
            var table = Sim.Plan.tables.Single();
            table.bets = 250;
            Assert.AreEqual("$250 / $200", order.Progress);

            int cash = g.Cash;
            g.CloseEarly();
            Assert.IsTrue(order.Data.paid);
            var line = g.Report.lines.Single(l => l.why == "Daily order");
            Assert.AreEqual(Stat.Cash, line.stat);
            Assert.AreEqual(50, line.amount);
            Assert.AreEqual(cash + 50, g.Cash);
            Assert.AreEqual(1, g.Report.good.Count);

            int after = g.Cash;
            order.NightEnd(g.Report);
            Assert.AreEqual(after, g.Cash);
            Assert.AreEqual(1, g.Report.good.Count);
        }
    }
}
