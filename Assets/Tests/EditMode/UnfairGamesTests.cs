using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Yüksek kasa payının bedeli (#652): oynanan ellerin ortalama payı sınırı geçerse gece sonunda ısı artar, itibar düşer.
    public class UnfairGamesTests
    {
        World oldWorld; Crowd oldCrowd; UnityEngine.Random.State oldRandom;
        [SetUp] public void Up() { (oldWorld, oldCrowd) = (World.I, Crowd.I); oldRandom = UnityEngine.Random.state; World.I = null; Crowd.I = null; }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; (World.I, Crowd.I) = (oldWorld, oldCrowd); UnityEngine.Random.state = oldRandom; }

        /// Bir gece barbut oynatır. rule: 0 yumuşak (%8,3), 1 sert (%16,7). idle: krupiyesiz, sert ayarlı boş masa da olsun.
        static Game Night(int rule, bool idle = false, int tier = 3)
        {
            var g = Game.Open(Game.FindSystems()); g.NewGame(652);
            Assert.IsNull(g.Find<Moving>().Jump(tier));
            g.Venue.hall.items.RemoveAll(d => HouseEdge.Of(d.type) != null);
            var staff = g.Find<Staff>();
            for (int i = 0; i < (idle ? 4 : 3); i++)
            {
                var d = Catalog.Get("barbut").NewData(); d.id = g.Venue.hall.nextId++; HouseEdge.SetRule(d, i == 3 ? 1 : rule); g.Venue.hall.items.Add(d);
                if (i < 3) staff.Assign(staff.ForceHire(Role.Dealer), d.id);
            }
            g.Find<Shop>().Settle();
            g.Set(Stat.Cash, 20000, "test"); g.Set(Stat.Reputation, 50, "test"); g.Set(Stat.Heat, 0, "test");
            var e = g.Find<Events>();
            void Answer() { for (int i = 0; i < 20 && e.Card != null; i++) { if (e.Card.result == null && e.Card.choices.Find(c => c.why == null) is { } c) e.Pick(c.key); e.Continue(); } }
            Answer();
            Assert.IsNull(g.WhyClosed());
            for (int i = 0; i < 50 && !g.SkipNight(); i++) Answer();
            Assert.AreEqual(Phase.Report, g.Phase);
            return g;
        }
        /// Sınır kural seçilirken yazar, gece bitmeden (#1166).
        [Test] public void The_panel_warns_before_the_night()
        {
            var d = Catalog.Get("barbut").NewData(); HouseEdge.SetRule(d, 0); for (int t = 1; t <= 3; t++) Assert.IsNull(EdgePanel.Unfair(d, t));
            HouseEdge.SetRule(d, 1); Assert.IsNull(EdgePanel.Unfair(d, 1), "1. mekânda cezası yok");
            foreach (int t in new[] { 2, 3 }) { string say = EdgePanel.Unfair(d, t); StringAssert.Contains("over 10%", say); StringAssert.Contains("heat rises and reputation falls", say); Assert.Less(ItemCard.Brief(say).Length, 46); }
        }

        static float Line(Game g, Stat s) => g.Report.lines.Where(l => l.stat == s && l.why == PoliceNumbers.Unfair).Sum(l => l.amount);
        static bool Told(Game g) => g.Report.notes.Any(n => n.Contains("your games are unfair"));

        [TestCase(2)] [TestCase(3)] public void Harsh_tables_bring_heat_cost_reputation_and_the_report_says_why(int tier)
        {
            var g = Night(rule: 1, tier: tier);
            float points = PoliceNumbers.UnfairPoints(1 / 6f);
            Assert.AreEqual(1 / 6f, g.Find<Heat>().PlayedEdge, .01f);
            Assert.AreEqual(points * PoliceNumbers.UnfairHeat[tier - 1], Line(g, Stat.Heat), .2f);
            Assert.AreEqual(-points * PoliceNumbers.UnfairReputation[tier - 1], Line(g, Stat.Reputation), .2f);
            Assert.IsTrue(Told(g)); Assert.IsFalse(g.Report.notes.Any(LangCheck.IsTurkish));
        }

        [Test] public void Nobody_minds_in_the_back_room() { var g = Night(rule: 1, tier: 1); Assert.AreEqual(0, Line(g, Stat.Heat)); Assert.AreEqual(0, Line(g, Stat.Reputation)); Assert.IsFalse(Told(g)); }

        [TestCase(false)] [TestCase(true)] public void Soft_tables_pay_nothing_and_an_idle_table_does_not_count(bool idle)
        {
            var g = Night(rule: 0, idle);
            Assert.AreEqual(1 / 12f, g.Find<Heat>().PlayedEdge, .01f);
            Assert.AreEqual(0, Line(g, Stat.Heat)); Assert.AreEqual(0, Line(g, Stat.Reputation)); Assert.IsFalse(Told(g));
        }

        /// Ayarına dokunmayan oyuncu hiçbir oyunda ceza görmez.
        [Test] public void Every_game_is_fair_as_it_comes()
        {
            foreach (var game in HouseEdge.Games)
                Assert.AreEqual(0, PoliceNumbers.UnfairPoints(HouseEdge.Edge(Catalog.Get(game.key).NewData())), .001f, game.key);
        }
    }
}
