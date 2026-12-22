using System.Collections.Generic;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class EventPickerTests
    {
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static Events With(out Game g, int seed, params GameEvent[] list)
        {
            var events = new Events(list);
            g = Make.Day(events);
            g.Core.seed = seed;
            return events;
        }

        static void Answer(Events e)
        {
            e.Pick(e.Card.choices.First(c => c.why == null).key);
            e.Continue();
        }

        /// Bir günü baştan sona oynar, gelen kartların numaralarını döner ve ertesi sabaha geçer.
        static List<string> PlayDay(Game g, Events e)
        {
            var came = new List<string>();
            void Drain()
            {
                while (e.Card != null) { came.Add(e.Card.what.Id); Answer(e); }
            }
            for (e.Step(); e.Card != null; e.Step()) Drain();
            Assert.IsTrue(g.OpenNight(), g.WhyClosed());
            for (int i = 0; i < 400 && g.Phase is Phase.Night or Phase.Closing; i++) { g.Tick(.5f); Drain(); }
            g.NextDay();
            return came;
        }

        static FakeCard[] Deck(params string[] ids) => ids.Select(id => new FakeCard(id) { cooldown = 1 }).ToArray();
        static readonly string[] Common = { "1.3", "2.6", "3.2", "3.4" };

        [Test] public void The_first_two_nights_have_no_random_cards()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var e = With(out var g, seed, Deck(Common));
                Assert.IsEmpty(PlayDay(g, e));
                Assert.IsEmpty(PlayDay(g, e));
                Game.Close();
            }
        }

        [Test] public void There_are_never_more_than_two_random_cards_a_night()
        {
            var counts = new HashSet<int>();
            for (int seed = 0; seed < 30; seed++)
            {
                var e = With(out var g, seed, Deck(Common));
                for (int night = 1; night <= 20; night++)
                {
                    var came = PlayDay(g, e);
                    Assert.LessOrEqual(came.Count, 2);
                    CollectionAssert.AllItemsAreUnique(came);
                    if (night > 2) counts.Add(came.Count);
                }
                Game.Close();
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, counts);
        }

        [Test] public void Fixed_nights_bring_their_card()
        {
            var expected = new Dictionary<int, string> { { 2, "6.1" }, { 3, "5.1" }, { 5, "9.1" }, { 6, "7.1" }, { 7, "8.4" }, { 14, "8.4" }, { 30, "9.4" }, { 60, "9.4" } };
            var e = With(out var g, 7, Deck("6.1", "5.1", "9.1", "7.1", "8.4", "9.4"));
            g.Core.endless = true;
            for (int night = 1; night <= 60; night++)
            {
                var came = PlayDay(g, e);
                if (expected.TryGetValue(night, out var id)) CollectionAssert.Contains(came, id, "gece " + night);
                Assert.IsTrue(came.Contains("8.4") == (night % 7 == 0), "8.4 yalnız haftalık: gece " + night);
                Assert.IsTrue(came.Contains("9.4") == (night is 30 or 60), "9.4 yalnız bayramda: gece " + night);
            }
        }

        [Test] public void A_fixed_event_does_not_come_earlier()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var e = With(out var g, seed, Deck("1.3", "6.1", "7.1"));
                for (int night = 1; night <= 12; night++)
                {
                    var came = PlayDay(g, e);
                    if (night < 2) CollectionAssert.DoesNotContain(came, "6.1");
                    if (night < 6) CollectionAssert.DoesNotContain(came, "7.1");
                }
                Game.Close();
            }
        }

        [Test] public void The_same_event_does_not_come_back_at_once()
        {
            var e = With(out var g, 3, new FakeCard("1.3") { cooldown = 4 });
            var nights = new List<int>();
            for (int night = 1; night <= 40; night++)
                if (PlayDay(g, e).Count > 0) nights.Add(night);
            Assert.Greater(nights.Count, 2);
            for (int i = 1; i < nights.Count; i++) Assert.GreaterOrEqual(nights[i] - nights[i - 1], 4);
        }

        [Test] public void A_card_waits_for_its_venue_and_its_condition()
        {
            var tier = new FakeCard("1.3") { minTier = 2, cooldown = 1 };
            var shut = new FakeCard("2.6") { can = false, cooldown = 1 };
            var none = new FakeCard("3.2") { weight = 0, cooldown = 1 };
            var e = With(out var g, 3, tier, shut, none);
            for (int night = 1; night <= 15; night++) Assert.IsEmpty(PlayDay(g, e));
            shut.can = true;
            var came = new List<string>();
            for (int night = 1; night <= 15; night++) came.AddRange(PlayDay(g, e));
            CollectionAssert.AreEquivalent(new[] { "2.6" }, came.Distinct());
        }

        [Test] public void Loading_does_not_repeat_a_fixed_night()
        {
            var e = With(out var g, 5, new FakeCard("6.1") { morning = true });
            PlayDay(g, e);
            Assert.AreEqual(2, g.Night);

            // cevaplanmadan kapatılan oyun: aynı kart bir kere daha sorulur, ikinci kez sayılmaz
            e.Step();
            Assert.IsNotNull(e.Card);
            var line = e.Card.line;
            var file = g.ToSave();

            e = new Events(new FakeCard("6.1") { morning = true });
            g = Game.Open(e); g.Load(file);
            Assert.IsNotNull(g.WhyClosed());
            e.Step();
            Assert.AreEqual("6.1", e.Card?.what.Id);
            Assert.AreEqual(line, e.Card.line);
            Assert.AreEqual(1, e.TimesSeen("6.1"));
            Answer(e);
            file = g.ToSave();

            // cevaplanan tekrar gelmez
            e = new Events(new FakeCard("6.1") { morning = true });
            g = Game.Open(e); g.Load(file);
            e.Step();
            Assert.IsNull(e.Card);
            Assert.IsNull(g.WhyClosed());
        }

        [Test] public void A_morning_card_keeps_the_doors_closed_until_answered()
        {
            var e = With(out var g, 5, new FakeCard("6.1") { morning = true });
            PlayDay(g, e);
            Assert.AreEqual("Answer the card first", g.WhyClosed());
            Assert.IsFalse(g.OpenNight());
            e.Step();
            Assert.IsTrue(Sim.Hold);
            Assert.IsFalse(g.OpenNight());
            Answer(e);
            Assert.IsNull(g.WhyClosed());
            Assert.IsTrue(g.OpenNight());
        }

        [Test] public void The_same_evening_gives_the_same_cards()
        {
            List<string> Run()
            {
                var e = With(out var g, 11, Deck(Common));
                var all = new List<string>();
                for (int night = 1; night <= 15; night++) all.Add(string.Join(",", PlayDay(g, e)));
                Game.Close();
                return all;
            }
            var first = Run();
            CollectionAssert.AreEqual(first, Run());
            Assert.IsTrue(first.Any(x => x != ""));
        }

        [Test] public void An_unwritten_event_is_skipped()
        {
            var e = With(out var g, 1);
            for (int night = 1; night <= 8; night++) Assert.IsEmpty(PlayDay(g, e));
            var no = With(out var g2, 1, new FakeCard("6.1") { ready = false, morning = true });
            PlayDay(g2, no);
            Assert.IsEmpty(PlayDay(g2, no));
        }
    }
}
