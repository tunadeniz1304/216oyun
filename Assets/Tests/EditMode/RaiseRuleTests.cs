using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class RaiseRuleTests
    {
        Game g;
        EdgePanel panel;
        NightShift shift;
        NightSim Night => shift.Sim;
        GameTable Table => Night.Plan.tables[0];

        [TearDown] public void Down() => Game.Close();

        ItemData Start(string type, int rule = 0, int tier = 1, params string[] others)
        {
            g = Make.Map(shift = new NightShift(), panel = new EdgePanel(), new Heat());
            g.MoveIn(Make.Room(tier), 0);
            g.Core.seed = 843;
            g.Set(Stat.Cash, 50000, "test");
            foreach (var key in new[] { type }.Concat(others))
            {
                var d = Catalog.Get(key).NewData();
                d.id = g.Venue.hall.nextId++;
                g.Venue.hall.items.Add(d);
            }
            var first = g.Venue.hall.items[0];
            if (HouseEdge.Of(type).machine) HouseEdge.SetPayout(first, rule);
            else HouseEdge.SetRule(first, rule);
            Assert.IsTrue(g.OpenNight());
            return first;
        }

        [Test] public void One_raise_for_the_floor_then_the_original_rule_and_a_fresh_raise()
        {
            var d = Start("roulette", 0, 2, "barbut");
            int saved = d.rule;
            var other = Night.Plan.tables[1];
            Assert.AreEqual("Keeps 2.7% → 5.3%. Nobody here minds. Heat +2", panel.RaiseText(Table, out _));
            Assert.IsNull(panel.TryRaise(Table));
            Assert.AreEqual(2 / 38f, Table.edge);
            Assert.AreEqual("Used tonight", panel.TryRaise(other));
            Assert.AreEqual("Used tonight", panel.RaiseText(Table, out _));
            Assert.AreEqual(1 / 12f, other.edge);
            Assert.AreEqual(saved, d.rule);
            g.SkipNight();
            g.NextDay();
            Assert.AreEqual("Only at night", panel.TryRaise(other));
            Assert.IsTrue(g.OpenNight());
            Assert.AreEqual(1 / 37f, Table.edge);
            Assert.IsNull(panel.TryRaise(Night.Plan.tables[1]));
        }

        class Natural : Random
        {
            int calls;
            public override double NextDouble() => calls++ == 0 ? .99 : 0;
        }

        [Test] public void Blackjack_changes_the_natural_and_felt_edge()
        {
            Start("blackjack");
            Assert.AreEqual(Table.edge, Table.Felt);
            Assert.AreEqual(-150, Table.Hand(100, new Natural()));
            Assert.IsNull(panel.TryRaise(Table));
            Assert.AreEqual(.02f, Table.edge);
            Assert.AreEqual(.07f, Table.Felt, .00001f);
            Assert.AreEqual(-120, Table.Hand(100, new Natural()));
        }

        [Test] public void Machine_loses_one_payout_point_only_tonight()
        {
            var d = Start("mines", 93);
            Assert.IsNull(panel.TryRaise(Table));
            Assert.AreEqual(.08f, Table.edge);
            Assert.AreEqual(93, HouseEdge.PayoutOf(d));
        }

        [Test] public void Video_poker_uses_the_new_pay_table_even_with_luck_correction()
        {
            Start("videopoker");
            Assert.IsNull(panel.TryRaise(Table));
            var dice = new Random(4);
            for (int i = 0; i < 50; i++)
            {
                Table.Hand(10, dice);
                Assert.AreEqual(1, ((PokerRound)MachineGames.Last).table);
            }
        }

        [TestCase("slot", 85)]
        [TestCase("plinko", 0)]
        [TestCase("poker", 2)]
        public void A_blocked_raise_costs_nothing(string type, int rule)
        {
            Start(type, rule, 1, "fortune");
            float heat = g.Get(Stat.Heat);
            Assert.AreEqual("Already the harshest rule", panel.TryRaise(Table));
            var other = Night.Plan.tables[1];
            other.open = false;
            Assert.AreEqual("Table closed", panel.TryRaise(other));
            Assert.AreEqual(heat, g.Get(Stat.Heat));
            other.open = true;
            Assert.IsNull(panel.TryRaise(other));
            Assert.AreEqual(.15f, other.edge);
        }

        Guest Seat(GuestType kind)
        {
            var guest = Night.Bring(kind, 1)[0];
            guest.table = Table;
            Table.players.Add(guest);
            return guest;
        }

        [Test] public void Preview_counts_only_new_objections_and_they_can_all_stand_without_leaving()
        {
            Start("barbut");
            Night.Plan.seed = 0x843 ^ 1; // ilk üç zar yarımdan küçük
            var tourist = Seat(GuestType.Tourist);
            var local = Seat(GuestType.Local);
            var cheat = Seat(GuestType.Cheat);
            var gambler = Seat(GuestType.Gambler);
            Assert.AreEqual("Keeps 8.3% → 16.7%. Up to 3 may leave the table. Heat +1", panel.RaiseText(Table, out _));
            Assert.IsNull(panel.TryRaise(Table));
            CollectionAssert.AreEqual(new[] { tourist }, Table.players);
            foreach (var guest in new[] { local, cheat, gambler })
            {
                Assert.IsNull(guest.table);
                Assert.Contains(guest, Night.Inside);
                Assert.AreEqual(Leave.None, guest.why);
            }
        }

        [Test] public void A_whale_that_stands_still_needs_a_fair_vip_table()
        {
            Start("roulette", 0, 3, "roulette", "roulette");
            Night.Plan.seed = 0x843 ^ 1;
            Table.vip = true;
            var whale = Seat(GuestType.Whale);
            whale.vip = true;
            Assert.IsNull(panel.TryRaise(Table));
            Assert.IsNull(whale.table);
            Night.Run(NightSim.Step);
            Assert.IsNull(whale.table);
            var fair = Night.Plan.tables[2];
            fair.vip = true;
            Night.Run(NightSim.Step);
            Assert.AreSame(fair, whale.table);
        }

        [Test] public void Undercover_counts_as_a_player_and_a_content_guest_stays()
        {
            Start("roulette");
            Seat(GuestType.Undercover);
            var gambler = Seat(GuestType.Gambler);
            Assert.AreEqual("Keeps 2.7% → 5.3%. Up to 1 may leave the table. Heat +1", panel.RaiseText(Table, out _));
            Assert.IsNull(panel.TryRaise(Table));
            Assert.AreSame(Table, gambler.table);
        }

        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        public void Heat_is_immediate_and_unfairness_weights_completed_hands(int tier, int cost)
        {
            Start("fortune", 0, tier);
            var dice = new Random(8);
            Table.Hand(10, dice);
            float heat = g.Get(Stat.Heat);
            Assert.IsNull(panel.TryRaise(Table));
            Assert.AreEqual(heat + cost, g.Get(Stat.Heat));
            Table.Hand(20, dice);
            Table.Hand(20, dice);
            Table.Cancel(10, Table.Hand(10, dice));
            Assert.AreEqual((.1f + 2 * .15f) / 3, g.Find<Heat>().PlayedEdge, .00001f);
        }

        [Test] public void Reading_the_card_leaves_the_same_seed_night_unchanged()
        {
            Start("roulette", 0, 2, "slot");
            var control = new NightSim(shift.Plan()) { Till = () => g.Cash };
            Assert.AreEqual(control.Plan.seed, Night.Plan.seed);
            for (int i = 0; i < Tuning.NightLength / NightSim.Step; i++)
            {
                panel.RaiseText(Table, out _);
                Night.Run(NightSim.Step);
                control.Run(NightSim.Step);
            }
            Assert.Greater(Table.hands + Night.Plan.tables[1].hands, 0);
            Assert.AreEqual(control.Take, Night.Take);
            Assert.AreEqual(control.TrustSum, Night.TrustSum);
            CollectionAssert.AreEqual(control.Guests.Select(x => (x.wallet, x.hands, x.why)),
                Night.Guests.Select(x => (x.wallet, x.hands, x.why)));
        }
    }
}
