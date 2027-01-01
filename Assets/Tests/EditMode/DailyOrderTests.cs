using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
using Kind = Casino.Tycoon.DailyOrder.Kind;
using Choice = Casino.Tycoon.DailyOrder.Choice;

namespace Casino.Tests
{
    public class DailyOrderTests
    {
        Game g;
        DailyOrder order;
        NightSim Sim => g.Find<NightShift>().Sim;

        [TearDown] public void Down() => Game.Close();

        void Start(int tier = 1)
        {
            g = Make.Map(order = new DailyOrder(), new NightShift());
            g.MoveIn(Make.Room(tier), 0);
            g.Core.seed = 9;
            var table = Catalog.Get("hilo").NewData();
            table.id = g.Venue.hall.nextId++;
            g.Venue.hall.items.Add(table);
        }

        void Next()
        {
            g.SkipNight();
            g.NextDay();
        }

        [Test] public void From_the_third_morning_even_after_skipping_and_never_twice_in_a_row()
        {
            Start();
            Assert.IsFalse(order.Visible);
            Next();
            Assert.IsFalse(order.Visible);
            for (int i = 3; i <= 12; i++)
            {
                var last = order.Data.kind;
                Next();
                Assert.AreEqual(i, g.Night);
                Assert.IsTrue(order.Visible);
                Assert.AreNotEqual(last, order.Data.kind);
                Assert.AreNotEqual(Kind.Drinks, order.Data.kind);
                Assert.AreEqual(Sim.Guests.Count, order.Data.guests);
                Assert.AreEqual(Sim.Plan.tables.Sum(t => t.hands), order.Data.hands);
                Assert.AreEqual(Choice.Accepted, order.Data.choice, "sorulmadan kabul edilir (#1235)");
            }
        }

        [Test] public void No_offer_without_history_or_a_working_game_or_during_the_guide()
        {
            var guide = new FirstNight();
            g = Make.Day(order = new DailyOrder(), guide, new NightShift());
            g.Core.night = 3;
            g.Venue.hall.items.Add(Catalog.Get("hilo").NewData());
            order.Data.guests = 5;
            Assert.IsTrue(guide.Guiding);
            order.DayStart();
            Assert.IsFalse(order.Visible);
            guide.Again(false);
            order.Data.guests = 0;
            order.DayStart();
            Assert.IsFalse(order.Visible);
            order.Data.guests = 5;
            order.DayStart();
            Assert.IsTrue(order.Visible);
            g.Venue.hall.items.Clear();
            order.DayStart();
            Assert.IsFalse(order.Visible);
        }

        [Test] public void Targets_use_yesterday_and_the_same_seed_gives_the_same_offer()
        {
            Start();
            g.Core.night = 3;
            order.Data.guests = 5;
            order.Data.hands = 36;
            order.Data.games.Add(new Counter { key = "hilo", n = 36 });
            order.Data.games.Add(new Counter { key = "blackjack", n = 200 });
            order.Data.drinks = 100;
            for (int i = 0; i < 100; i++)
            {
                g.Core.seed = i;
                order.Data.kind = Kind.None;
                order.DayStart();
                Assert.AreNotEqual(Kind.Drinks, order.Data.kind);
                if (order.Data.kind != Kind.GameHands) continue;
                Assert.AreEqual("hilo", order.Data.game);
                Assert.AreEqual(40, order.Data.target);
                order.Data.kind = Kind.None;
                order.DayStart();
                Assert.AreEqual(Kind.GameHands, order.Data.kind);
                return;
            }
            Assert.Fail("No game order");
        }

        /// Eski kayıtta cevap bekleyen sipariş kabul edilmiş sayılır, reddedilmiş olan o gün için reddedilmiş kalır (#1235).
        [TestCase(Choice.Accepted)]
        [TestCase(Choice.Refused)]
        [TestCase(Choice.Pending)]
        public void The_order_survives_reload_and_old_answers_are_understood(Choice choice)
        {
            Start();
            Next(); Next();
            order.Data.choice = choice;
            var before = order.Sentence;
            var save = JsonUtility.FromJson<SaveFile>(JsonUtility.ToJson(g.ToSave()));
            g = Game.Open(order = new DailyOrder(), new NightShift());
            g.Load(save);
            Assert.AreEqual(before, order.Sentence);
            bool on = choice != Choice.Refused;
            Assert.AreEqual(on ? Choice.Accepted : Choice.Refused, order.Data.choice);
            Assert.AreEqual(on, order.Visible);
            g.OpenNight();
            Assert.AreEqual(on, order.Visible);
            g.SkipNight();
            if (!on) Assert.IsEmpty(g.Report.good);
            g.NextDay();
            Assert.IsTrue(order.Visible, "ertesi gün yeni sipariş gelir");
        }

        void Accept(Kind kind, int target)
        {
            order.Data.kind = kind;
            order.Data.game = "hilo";
            order.Data.target = target;
            order.Data.choice = Choice.Accepted;
            Assert.IsTrue(g.OpenNight());
        }

        [TestCase(Kind.GameHands)]
        [TestCase(Kind.Hands)]
        [TestCase(Kind.Guests)]
        [TestCase(Kind.Profit)]
        [TestCase(Kind.Bets)]
        [TestCase(Kind.Drinks)]
        [TestCase(Kind.Satisfaction)]
        [TestCase(Kind.NoFight)]
        [TestCase(Kind.AllPaid)]
        public void Each_kind_can_finish_and_pays_once(Kind kind)
        {
            Start();
            Accept(kind, 1);
            g.Tick(2);
            var table = Sim.Plan.tables.Single();
            table.hands = 1;
            table.bets = 10;
            Sim.ServeDrink(Sim.Guests.First(), 10);
            Assert.IsNotEmpty(order.Progress);
            Assert.IsFalse(LangCheck.IsTurkish(order.Sentence));
            Assert.IsFalse(LangCheck.IsTurkish(order.Reward));
            g.CloseEarly();
            Assert.IsTrue(order.Data.paid);
            bool clean = kind is Kind.NoFight or Kind.AllPaid;
            var line = g.Report.lines.Single(l => l.why == "Daily order");
            Assert.AreEqual(clean ? Stat.Reputation : Stat.Cash, line.stat);
            Assert.AreEqual(clean ? 1 : 50, line.amount);
            Assert.IsFalse(line.day);
            int cash = g.Cash;
            float reputation = g.Get(Stat.Reputation);
            order.NightEnd(g.Report);
            Assert.AreEqual(cash, g.Cash);
            Assert.AreEqual(reputation, g.Get(Stat.Reputation));
            Assert.AreEqual(1, g.Report.good.Count);
        }

        [TestCase(1, 50)]
        [TestCase(2, 220)]
        [TestCase(3, 900)]
        public void Skipping_pays_the_venue_rate_and_keeps_the_original_profit(int tier, int cash)
        {
            Start(tier);
            Accept(Kind.Guests, 1);
            g.SkipNight();
            Assert.AreEqual(cash, g.Report.lines.Single(l => l.why == "Daily order").amount);
            Assert.AreEqual(g.Report.Profit - cash, order.Data.profit);
        }

        [Test] public void The_reward_cannot_cover_a_shortfall()
        {
            Start();
            Accept(Kind.Profit, 40);
            g.Add(Stat.Cash, 23, "Drinks");
            Assert.AreEqual("$23 / $40", order.Progress);
            g.CloseEarly();
            Assert.IsEmpty(g.Report.good);
            Assert.AreEqual(23, g.Report.Profit);
        }

        [Test] public void Only_tonights_fights_count()
        {
            Start();
            g.Count("fights");
            Accept(Kind.NoFight, 1);
            Sim.Plan.tables.Single().hands = 1;
            Assert.AreEqual("On track", order.Progress);
            g.Count("fights");
            g.CloseEarly();
            Assert.IsEmpty(g.Report.good);
        }

        [TestCase(Kind.NoFight)]
        [TestCase(Kind.AllPaid)]
        public void Clean_orders_require_at_least_one_hand_played(Kind kind)
        {
            Start();
            Accept(kind, 1);
            g.CloseEarly();
            Assert.IsFalse(order.Data.paid);
            Assert.IsEmpty(g.Report.good);
        }

        [Test] public void Old_opening_keys_load_silently_and_do_not_set_the_title()
        {
            var goals = new Goals();
            g = Make.Day(goals);
            goals.Data.done.AddRange(new[] { Goals.OpenClub, Goals.OpenCasino });
            var save = g.ToSave();
            g = Game.Open(goals = new Goals(), new DailyOrder());
            goals.Reached += goal => Assert.Fail(goal.key);
            g.Load(save);
            Assert.AreEqual("Back Room Owner", goals.Title);
            for (int tier = 2; tier <= 3; tier++)
            {
                g.OpenMap();
                g.MoveIn(VenueDefs.Of(tier).Make(), 0);
                Assert.AreEqual(VenueDefs.Of(tier).title, goals.Title);
            }
            Assert.IsEmpty(g.Core.today.solved);
            goals.Data.done.Add(Goals.NumberOne);
            Assert.AreEqual("King of the Harbor", goals.Title);
        }

        [Test] public void Stamps_show_the_map_numbers_and_fill_to_the_target()
        {
            var map = new CityMap();
            g = Make.Day(map);
            g.Set(Stat.Cash, 6000, "Test");
            var row = new VisualElement();
            foreach (var t in map.CanBuy(VenueDefs.Of(2)).terms) GoalsView.Stamp(row, t);
            var stamps = row.Query(className: "goals-stamp").ToList();
            CollectionAssert.AreEqual(new[] { Ico.Check, Ico.Star, Ico.Coin }, stamps.Select(s => s.Q<Icon>().Kind));
            Assert.AreEqual("Reputation 20 / 45", stamps[1].tooltip);
            Assert.AreEqual(PickingMode.Position, stamps[1].pickingMode);
            Assert.IsFalse(stamps[1].ClassListContains("done"));
            Assert.IsTrue(stamps[2].ClassListContains("done"));
            Assert.AreEqual(100f * 20 / 45, stamps[1].Q(className: "goals-fill").style.height.value.value, .01f);
            Assert.AreEqual(100, stamps[2].Q(className: "goals-fill").style.height.value.value);
        }

        [TestCase(true, false)]
        [TestCase(false, true)]
        public void Celebration_waits_for_help_and_pause(bool help, bool paused)
        {
            float left = 3;
            Assert.IsFalse(GoalsView.AdvanceCard(help, paused, false, 8, ref left));
            Assert.AreEqual(3, left);
            Assert.IsTrue(GoalsView.AdvanceCard(false, false, false, 1, ref left));
            Assert.AreEqual(2, left);
        }
    }
}
