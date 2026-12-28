using System;
using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class HouseEdgeTests
    {
        static ItemData Item(string type) => new() { type = type, id = 1 };

        [Test] public void All_games_are_in_the_table()
        {
            CollectionAssert.AreEquivalent(new[] { "hilo", "barbut", "slot", "fortune", "roulette", "blackjack", "poker", "rocket", "mines", "videopoker", "plinko" }.Concat(ItemPacks.All.OfType<GamePack>().Select(p => p.Key)), HouseEdge.Games.Select(g => g.key));
            Assert.IsNotNull(HouseEdge.Of("poker")); Assert.IsNull(HouseEdge.Of("plant"));
        }

        [TestCase("hilo", 0f, .05f)] [TestCase("barbut", .083f, .167f)] [TestCase("fortune", .10f, .20f)] [TestCase("roulette", .027f, .0526f)] [TestCase("blackjack", .005f, .02f)] [TestCase("poker", .03f, .08f)] [TestCase("videopoker", .005f, .05f)]
        public void Tables_have_the_agreed_rules(string key, float low, float high)
        {
            var g = HouseEdge.Of(key); Assert.IsFalse(g.machine); Assert.AreEqual(low, g.rules.Min(r => r.edge), .0005f); Assert.AreEqual(high, g.rules.Max(r => r.edge), .0005f);
        }

        [TestCase("slot", 85, 95)] [TestCase("rocket", 92, 97)] [TestCase("mines", 92, 97)]
        public void Machines_have_a_payout_slider(string key, int low, int high)
        {
            var d = Item(key); var g = HouseEdge.Of(key); Assert.IsTrue(g.machine); HouseEdge.SetPayout(d, 1); Assert.AreEqual(low, HouseEdge.PayoutOf(d)); Assert.AreEqual((100 - low) / 100f, HouseEdge.Edge(d), 1e-5f);
            HouseEdge.SetPayout(d, 100); Assert.AreEqual(high, HouseEdge.PayoutOf(d)); Assert.AreEqual((100 - high) / 100f, HouseEdge.Edge(d), 1e-5f);
        }

        [Test] public void A_new_table_never_starts_with_a_rule_that_earns_nothing() { foreach (var g in HouseEdge.Games) Assert.Greater(HouseEdge.Edge(Item(g.key)), .01f, g.key); }
        [Test] public void The_chosen_rule_is_kept_in_the_item() { var d = Item("hilo"); HouseEdge.SetRule(d, 0); Assert.AreEqual(0, HouseEdge.RuleOf(d)); Assert.AreEqual(0, HouseEdge.Edge(d)); var copy = d.Clone(); Assert.AreEqual(0, HouseEdge.RuleOf(copy)); HouseEdge.SetRule(d, 1); Assert.AreEqual(.05f, HouseEdge.Edge(d), 1e-5f); }

        [TestCase(.05f, "Everyone is fine with this")] [TestCase(.083f, "Too much for tourists")] [TestCase(.10f, "Too much for shopkeepers and tourists")] [TestCase(.167f, "Too much for everyone")]
        public void The_panel_says_who_minds(float edge, string want) => Assert.AreEqual(want, EdgePanel.WhoMinds(edge, 1));
        [TestCase(.05f, "5%")] [TestCase(1 / 37f, "2.7%")] [TestCase(1 / 6f, "16.7%")] [TestCase(0, "0%")] public void Percent_is_short(float edge, string want) => Assert.AreEqual(want, EdgePanel.Percent(edge));

        /// Her oyunun her ayarı.
        static IEnumerable<TestCaseData> Settings()
        {
            foreach (var g in HouseEdge.Games) foreach (float e in g.machine ? new[] { 1 - g.maxPayout / 100f, 1 - g.minPayout / 100f } : g.rules.Select(r => r.edge)) yield return new TestCaseData(g.key, e).SetName($"House_share_{g.key}_{e:0.000}");
        }

        [TestCaseSource(nameof(Settings))] public void After_ten_thousand_hands_the_house_keeps_the_chosen_share(string key, float edge)
        {
            var t = new GameTable { type = key, edge = edge, skill = 5, seats = 4 }; var dice = new Random(7); for (int i = 0; i < 10000; i++) t.Hand(20, dice);
            Assert.AreEqual(edge, t.take / (float)t.bets, .006f); Assert.AreEqual(200000, t.bets);
        }
        [TestCaseSource(nameof(Settings))] public void A_single_hand_is_fair_to_the_chosen_share(string key, float edge)
        {
            var g = HouseEdge.Of(key); var dice = new Random(11); double take = 0; const int n = 400000; for (int i = 0; i < n; i++) take += HouseEdge.Deal(g, 10, edge, dice); Assert.AreEqual(edge, take / (n * 10.0), .02);
        }

        [Test] public void A_clumsy_dealer_loses_part_of_the_take_but_machines_have_no_dealer()
        {
            float Share(string key, int skill) { var t = new GameTable { type = key, edge = .15f, skill = skill, seats = 4 }; var dice = new Random(3); for (int i = 0; i < 20000; i++) t.Hand(20, dice); return t.take / (float)t.bets; }
            Assert.Greater(Share("barbut", 5), Share("barbut", 1) + .015f); Assert.AreEqual(Share("slot", 5), Share("slot", 1), 1e-6f);
        }
    }
}
