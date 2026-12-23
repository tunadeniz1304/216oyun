using System;
using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Testlerde kullanılan sahte kart. Gerçek bir olayın numarasını ve yazısını alır.
    public class FakeCard : CardEvent
    {
        public string id = "3.1";
        public bool morning, can = true, ready = true;
        public float weight = 1;
        public int minTier = 1, cooldown = 4;
        public Func<string, int> cost = _ => 0;
        public Func<string, string> whyNot = _ => null;
        public Func<string, Outcome> choose = _ => Outcome.Done;
        public string picked;

        public FakeCard() { }
        public FakeCard(string id) => this.id = id;

        public override string Id => id;
        public override bool Morning => morning;
        public override float Weight => weight;
        public override int MinTier => minTier;
        public override int Cooldown => cooldown;
        public override bool CanHappen() => can;
        public override bool Prepare() => ready;
        public override string Fill(string text) => text.Replace("{name}", "Deniz").Replace("{cost}", "$50");
        public override int Cost(string key) => cost(key);
        public override string WhyNot(string key) => whyNot(key);
        public override Outcome Choose(string key) { picked = key; return choose(key); }
    }

    public class EventsTests
    {
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        static Events With(out Game g, params GameEvent[] list)
        {
            var events = new Events(list);
            g = Make.Day(events);
            return events;
        }

        static Choice Of(Events e, string key) => e.Card.choices.Single(c => c.key == key);

        [Test] public void A_card_stops_time_until_it_is_answered()
        {
            var fake = new FakeCard();
            var e = With(out _, fake);
            Assert.IsTrue(e.Open("3.1"));
            Assert.IsTrue(Sim.Hold);
            Assert.AreSame(fake, e.Card.what);
            Assert.IsNull(e.Card.result);
            e.Continue();
            Assert.IsNotNull(e.Card, "cevaplanmadan kapanmaz");

            e.Pick("accept");
            Assert.AreEqual("accept", fake.picked);
            Assert.AreEqual(fake.Fill(fake.Text.Option("accept").result), e.Card.result);
            Assert.IsTrue(Sim.Hold);
            e.Continue();
            Assert.IsNull(e.Card);
            Assert.IsFalse(Sim.Hold);
        }

        [Test] public void Only_one_card_at_a_time_the_second_waits()
        {
            var first = new FakeCard("3.1"); var second = new FakeCard("1.3");
            var e = With(out _, first, second);
            e.Open("3.1");
            Assert.IsTrue(e.Open("1.3"));
            Assert.IsFalse(e.Open("1.3"), "sırada zaten var");
            Assert.IsFalse(e.Open("3.1"), "zaten açık");
            Assert.AreSame(first, e.Card.what);
            e.Pick("accept"); e.Continue();
            Assert.AreSame(second, e.Card.what);
            Assert.IsTrue(Sim.Hold);
            e.Pick("pay"); e.Continue();
            Assert.IsNull(e.Card);
            Assert.IsFalse(Sim.Hold);
        }

        [Test] public void A_closed_option_says_why_and_cannot_be_picked()
        {
            var fake = new FakeCard("3.2")
            {
                whyNot = k => k == "police" ? "" : k == "raise" ? "Too late" : null,
                cost = k => k == "fire" ? 100000 : 0
            };
            var e = With(out var g, fake);
            e.Open("3.2");
            Assert.AreEqual("You need a camera to prove it.", Of(e, "police").why);
            Assert.AreEqual("Too late", Of(e, "raise").why);
            Assert.AreEqual("Not enough cash", Of(e, "fire").why);
            Assert.IsNull(Of(e, "ignore").why);

            int cash = g.Cash;
            e.Pick("police"); e.Pick("raise"); e.Pick("fire"); e.Pick("nothing");
            Assert.IsNull(fake.picked);
            Assert.IsNull(e.Card.result);
            Assert.AreEqual(cash, g.Cash);
        }

        [Test] public void The_price_is_taken_once_and_written_in_the_report()
        {
            var e = With(out var g, new FakeCard { cost = k => k == "bonus" ? 200 : 0 });
            int cash = g.Cash;
            e.Open("3.1");
            e.Pick("bonus"); e.Pick("bonus");
            Assert.AreEqual(cash - 200, g.Cash);
            var line = g.Core.today.lines.Single(l => l.why == "A raise, please");
            Assert.AreEqual(-200, line.amount);
        }

        [Test] public void In_debt_only_the_paid_options_close()
        {
            var e = With(out var g, new FakeCard { cost = k => k == "bonus" ? 200 : 0 });
            g.Set(Stat.Cash, -50, "test");
            e.Open("3.1");
            foreach (var c in e.Card.choices) Assert.AreEqual(c.key == "bonus" ? "Not enough cash" : null, c.why, c.key);
        }

        [Test] public void When_every_option_is_closed_the_player_can_let_it_go()
        {
            var fake = new FakeCard { whyNot = _ => "No" };
            var e = With(out _, fake);
            e.Open("3.1");
            Assert.IsTrue(e.Card.stuck);
            e.Continue();
            Assert.IsNull(e.Card);
            Assert.IsFalse(Sim.Hold);
            Assert.IsNull(fake.picked);
        }

        [Test] public void A_failed_try_leaves_the_other_options()
        {
            var fake = new FakeCard("5.4");
            var e = With(out _, fake);
            e.Open("5.4");
            var keys = e.Card.choices.Select(c => c.key).ToArray();
            fake.choose = k => k == keys[0] ? Outcome.Again : Outcome.Done;
            e.Pick(keys[0]);
            Assert.AreEqual(fake.Fill(fake.Text.Option(keys[0]).fail), e.Card.line);
            Assert.IsNull(e.Card.result);
            Assert.AreEqual("Already tried", Of(e, keys[0]).why);
            Assert.IsNull(Of(e, keys[1]).why);
            e.Pick(keys[1]);
            Assert.IsNotNull(e.Card.result);
        }

        [Test] public void A_later_answer_closes_without_text()
        {
            var e = With(out _, new FakeCard { choose = _ => Outcome.Later });
            e.Open("3.1");
            e.Pick("accept");
            Assert.IsNull(e.Card);
            Assert.IsFalse(Sim.Hold);
        }

        [Test] public void A_card_opened_in_the_last_second_does_not_lock_the_night()
        {
            var e = With(out var g, new FakeCard { weight = 0 });
            g.OpenNight();
            g.Tick(74.9f);
            Assert.AreEqual(Phase.Night, g.Phase);
            Assert.IsTrue(e.Open("3.1"));
            e.Pick("accept"); e.Continue();
            g.Tick(.2f);
            Assert.AreEqual(Phase.Report, g.Phase);
            Assert.IsFalse(Sim.Hold);
        }

        [Test] public void Skipping_or_ending_the_night_drops_the_card()
        {
            var fake = new FakeCard { weight = 0 };
            var e = With(out var g, fake, new FakeCard("1.3") { weight = 0 });
            g.OpenNight();
            e.Open("3.1"); e.Open("1.3");
            g.SkipNight();
            Assert.IsNull(e.Card);
            Assert.IsFalse(Sim.Hold);
            Assert.IsNull(fake.picked);
            Assert.IsFalse(e.Open("3.1"), "raporda kart açılmaz");
        }

        [Test] public void Game_over_inside_a_choice_closes_the_card()
        {
            var fake = new FakeCard();
            var e = With(out var g, fake, new FakeCard("1.3"));
            fake.choose = _ => { g.GameOver("raid"); return Outcome.Done; };
            e.Open("3.1"); e.Open("1.3");
            e.Pick("accept");
            Assert.IsNull(e.Card);
            Assert.IsFalse(Sim.Hold);
        }

        [Test] public void The_intro_changes_when_it_comes_again()
        {
            var fake = new FakeCard();
            var e = With(out _, fake);
            for (int i = 0; i < 3; i++)
            {
                e.Open("3.1");
                Assert.AreEqual(fake.Fill(fake.Text.Intro(i)), e.Card.line);
                e.Pick("accept"); e.Continue();
            }
            Assert.AreEqual(3, e.TimesSeen("3.1"));
        }

        [Test] public void An_unwritten_card_does_not_open()
        {
            var e = With(out _);
            Assert.IsNull(e.Find("3.1"));
            Assert.IsFalse(e.Open("3.1"));
            Assert.IsNull(e.Card);
        }
    }
}
