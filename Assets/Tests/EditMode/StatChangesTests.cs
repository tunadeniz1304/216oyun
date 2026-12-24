using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Seçimin göstergelerde neyi değiştirdiği (#436).
    public class StatChangesTests
    {
        Game g; Events events;

        [SetUp] public void Up()
        {
            g = Game.Open(Game.FindSystems());
            g.NewGame();
            g.MoveIn(VenueDefs.Of(2).Make(), 0);
            events = g.Find<Events>();
            events.Data.waiting.Clear();
            g.Set(Stat.Cash, 9000, "test");
            g.Set(Stat.Heat, 40, "test");
        }
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static int Read(Game g, Stat s) => int.Parse(g.Get(s).ToString("0"));

        /// Her seçenekte yazan sayı, göstergede okunan farkın kendisidir.
        [TestCase("2.6")] [TestCase("5.1")] [TestCase("3.1")]
        public void The_tags_say_what_the_gauges_did(string id)
        {
            foreach (var option in EventTexts.Get(id).options)
            {
                g.Set(Stat.Heat, 40.3f, "test");
                g.Set(Stat.Cash, 9000, "test");
                Assert.IsNull(events.Try(id));
                Assert.IsEmpty(events.Card.changes, "seçimden önce görünmez");
                var stats = new[] { Stat.Cash, Stat.Reputation, Stat.Heat, Stat.Satisfaction, Stat.Trust };
                var before = stats.ToDictionary(s => s, s => Read(g, s));
                events.Pick(option.key);
                var card = events.Card;
                Assert.IsNotNull(card?.result, option.key);
                foreach (var s in stats) Assert.AreEqual(Read(g, s) - before[s], card.changes.Where(c => c.stat == s).Sum(c => c.amount), $"{option.key} {s}");
                Assert.IsFalse(card.changes.Exists(c => c.amount == 0));
                events.Continue();
            }
        }

        [Test] public void A_choice_that_changes_no_gauge_has_no_tags()
        {
            Assert.IsNull(events.Try("3.1"));
            StringAssert.IsMatch(@"^.+ \(\+\$\d+ .+\)$", events.Card.choices[0].label);
            events.Pick("accept");
            Assert.IsEmpty(events.Card.changes);
        }

        [Test] public void Changes_read_like_the_top_bar()
        {
            var list = StatChanges.During(g, () =>
            {
                g.Add(Stat.Heat, 5, "a");
                g.Add(Stat.Heat, 3, "b");
                g.Add(Stat.Cash, -60, "c");
                g.Add(Stat.Trust, 2, "d");
                g.Add(Stat.Trust, -2, "e");
            });
            CollectionAssert.AreEqual(new[] { "Cash −$60", "Heat +8" }, list.Select(c => c.ToString()));
            CollectionAssert.AreEqual(new[] { false, false }, list.Select(c => c.Good));
            Assert.AreEqual("Cash −$60, heat +8.", StatChanges.Sentence(list));
            Assert.AreEqual("", StatChanges.Sentence(StatChanges.During(g, () => { })));
            g.Set(Stat.Heat, 97, "test");
            Assert.AreEqual(3, StatChanges.During(g, () => g.Add(Stat.Heat, 8, "a")).Single().amount, "100'de durur");
        }

        [Test] public void Throwing_out_the_wrong_guest_says_what_it_cost()
        {
            g.Set(Stat.Trust, 50, "test");
            g.Set(Stat.Reputation, 40, "test");
            var lost = StatChanges.During(g, () =>
            {
                g.Add(Stat.Trust, -HiddenNumbers.WrongTrust, "x");
                g.Add(Stat.Reputation, -HiddenNumbers.WrongReputation, "x");
            });
            CollectionAssert.AreEquivalent(new[] { "Trust −2", "Reputation −1" }, lost.Select(c => c.ToString()));
        }
    }
}
