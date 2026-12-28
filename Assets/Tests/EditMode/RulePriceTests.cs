using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Sert masa kuralının bedeli ve mekânla büyüyen içki fiyatı (#603).
    public class RulePriceTests
    {
        [TearDown] public void Down() => Game.Close();

        static ItemData Item(string type, int? rule = null) { var d = Catalog.Get(type).NewData(); if (rule is { } r) HouseEdge.SetRule(d, r); return d; }

        [Test] public void A_new_hilo_table_earns_money()
        {
            var d = Item("hilo"); Assert.AreEqual("Ties: house wins", HouseEdge.Of("hilo").rules[HouseEdge.RuleOf(d)].name); Assert.AreEqual(.05f, HouseEdge.Edge(d), 1e-5f);
        }

        [TestCase("hilo")] [TestCase("roulette")] [TestCase("blackjack")] public void The_strict_rule_feels_harder_than_it_is(string game)
        {
            float kind = HouseEdge.Edge(Item(game, 0)), hard = HouseEdge.Edge(Item(game, 1));
            Assert.AreEqual(kind, HouseEdge.Felt(game, kind), 1e-5f, "yumuşak kuralın ek bedeli yok"); Assert.Greater(HouseEdge.Felt(game, hard), hard + .01f);
            foreach (var t in NightNumbers.Types) Assert.LessOrEqual(NightNumbers.EdgeMood(t, HouseEdge.Felt(game, hard)), NightNumbers.EdgeMood(t, HouseEdge.Felt(game, kind)), t.name);
        }
        [Test] public void Other_games_feel_as_they_are() { foreach (var g in HouseEdge.Games) if (g.strict <= 0) foreach (float e in new[] { .02f, .1f, .2f }) Assert.AreEqual(e, HouseEdge.Felt(g.key, e), 1e-6f, g.key); }

        [TestCase("hilo")] [TestCase("roulette")] [TestCase("blackjack")] public void The_panel_warns_about_the_strict_rule(string game)
        {
            for (int tier = 1; tier <= 3; tier++) { StringAssert.Contains("Too much for tourists", EdgePanel.Say(Item(game, 1), tier)); StringAssert.Contains("Everyone is fine with this", EdgePanel.Say(Item(game, 0), tier)); }
        }
        [Test] public void The_panel_says_when_a_rule_earns_nothing()
        {
            Assert.AreEqual("House keeps 0%. Everyone is fine with this, but it earns nothing.", EdgePanel.Say(Item("hilo", 0), 1)); StringAssert.DoesNotContain("nothing", EdgePanel.Say(Item("hilo", 1), 1));
        }

        static (float joy, float trust) Week(string game, int rule)
        {
            float joy = 0, trust = 0; const int runs = 20;
            for (int seed = 0; seed < runs; seed++)
            {
                var g = Make.Day(new NightShift()); g.Core.seed = seed; g.Add(Stat.Cash, 50000, "Test"); var d = Item(game, rule); d.id = g.Venue.hall.nextId++; g.Venue.hall.items.Add(d);
                for (int n = 0; n < 5; n++) { if (n > 0) g.NextDay(); g.SkipNight(); }
                joy += g.Get(Stat.Satisfaction); trust += g.Get(Stat.Trust);
            }
            return (joy / runs, trust / runs);
        }
        [TestCase("hilo")] [TestCase("roulette")] [TestCase("blackjack")] public void The_strict_rule_costs_satisfaction_and_trust(string game)
        {
            var kind = Week(game, 0); var hard = Week(game, 1); Debug.Log($"KURAL {game}: memnuniyet {kind.joy:0.0} / {hard.joy:0.0}, güven {kind.trust:0.0} / {hard.trust:0.0}");
            Assert.Less(hard.joy, kind.joy - 3); Assert.Less(hard.trust, kind.trust - 2); Assert.Greater(hard.joy, 50, "sert kural salonu boşaltmaz");
        }

        /// Barın bir gecelik gideri: kira, ortanca barmen, elektrik.
        static int BarCosts(int tier) => RoomDefs.RentAt(RoomDefs.Of(RoomKind.Bar), tier) + StaffTuning.Wage(Role.Bartender, 3, tier) + ItemStats.Nightly(Item("bar"));
        /// Müşterilerin kendi siparişleri; büyük kazananın turu (#931) sayılmaz.
        static float Drinks(int tier, int guests)
        {
            float sum = 0; const int runs = 20;
            for (int seed = 0; seed < runs; seed++)
            {
                var sim = new NightSim(new NightPlan { seed = seed, guests = guests, tier = tier, bar = true, tables = new List<GameTable> { new() { id = 1, type = "roulette", edge = .027f, seats = guests } } });
                sim.Drank += (_, pay) => sum += pay;
                for (float t = 0; t < Tuning.NightLength; t += 1) sim.Run(1); sim.Close();
            }
            return sum / runs;
        }
        [Test] public void Drink_prices_grow_with_the_venue()
        {
            Assert.AreEqual(1, NightNumbers.DrinkPrice(1), "1. mekân aynı"); float a = Drinks(1, 24), b = Drinks(2, 24), c = Drinks(3, 24);
            Assert.AreEqual(1.5f, b / a, .08f); Assert.AreEqual(2, c / a, .08f); // içen sayısı müşteri karışımıyla biraz oynar
        }
        /// Sakin salonda bile (1. mekânda iki masa) bar kendini öder, garson ve barmen çarpanı olmadan.
        [TestCase(1, 12)] [TestCase(2, 20)] [TestCase(3, 30)] public void The_bar_pays_for_itself(int tier, int guests)
        {
            float income = Drinks(tier, guests); int costs = BarCosts(tier); Debug.Log($"BAR {tier}. mekân: {guests} misafir, gelir {income:0}, gider {costs}"); Assert.Greater(income, costs * 1.1f); // 400 gecede 3. mekân 1,17 katı: 1,2 yirmi gecenin şansına kalıyordu (#689)
        }
    }
}
