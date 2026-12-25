using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// İki örnek olay: 1.5 kirlilik ve 3.1 zam isteği.
    public class EventSamplesTests
    {
        [TearDown] public void Down() { Game.Close(); Sim.Hold = false; }

        [Test] public void Ignored_litter_lowers_comfort_until_the_next_day()
        {
            var events = new Events(new LitterEvent());
            var probe = new Probe { mods = m => m.Add(Mod.Comfort, 20, "Chairs") };
            var g = Make.Day(probe, events);
            g.OpenNight();
            float reputation = g.Get(Stat.Reputation);
            Assert.IsNotNull(events.Start("1.5"));
            g.Tick(26);
            Assert.IsEmpty(events.Lives);
            Assert.AreEqual(12, g.Value(Mod.Comfort));
            Assert.AreEqual(reputation - 1, g.Get(Stat.Reputation));
            g.SkipNight(); g.NextDay();
            Assert.AreEqual(20, g.Value(Mod.Comfort));
        }

        [Test] public void Litter_needs_a_crowd()
        {
            var litter = new LitterEvent();
            var g = Make.Day(new Events(litter));
            Assert.IsFalse(litter.CanHappen());
        }

        static (Game, Events, Staff, Worker) Card(int cash = 1000)
        {
            var events = new Events(new RaiseEvent());
            var staff = new Staff();
            var g = Make.Day(staff, events);
            var w = staff.ForceHire(Role.Guard);
            w.loyalty = 1;
            g.Set(Stat.Cash, cash, "test");
            Assert.IsTrue(events.Open("3.1"), "elle çağırmada süre aranmaz");
            return (g, events, staff, w);
        }

        [Test] public void The_least_loyal_worker_asks_with_their_own_name()
        {
            var (_, events, _, w) = Card();
            Assert.AreEqual(w.name, events.Card.what.SpeakerName);
            Assert.AreEqual(w.MakeLook().Key, events.Card.what.MakeFace().Key);
            CollectionAssert.AreEqual(new[] { "accept", "refuse", "bonus" }, events.Card.choices.Select(c => c.key));
        }

        [Test] public void Giving_the_raise_costs_more_every_night_and_survives_training()
        {
            var (_, events, staff, w) = Card();
            int wage = w.wage, raise = System.Math.Max(5, UnityEngine.Mathf.RoundToInt(wage * .2f));
            events.Pick("accept");
            Assert.AreEqual(wage + raise, w.wage);
            Assert.AreEqual(2, w.loyalty);
            StringAssert.Contains(w.name, events.Card.result);
            staff.AddSkill(w, 1);
            Assert.AreEqual(StaffTuning.Wage(w.Role, w.skill) + raise, w.wage);
        }

        [Test] public void Saying_no_lowers_loyalty()
        {
            var (_, events, _, w) = Card();
            w.loyalty = 3;
            int wage = w.wage;
            events.Pick("refuse");
            Assert.AreEqual(2, w.loyalty);
            Assert.AreEqual(wage, w.wage);
        }

        [Test] public void The_bonus_is_two_nights_of_pay_once()
        {
            var (g, events, _, w) = Card();
            int wage = w.wage, cash = g.Cash;
            events.Pick("bonus");
            Assert.AreEqual(cash - 2 * wage, g.Cash);
            Assert.AreEqual(wage, w.wage);
            Assert.AreEqual(1, w.loyalty, "sadakati zam artırır, bonus artırmaz (#645)");
        }

        [Test] public void It_comes_only_after_someone_has_worked_three_nights()
        {
            var card = new RaiseEvent();
            var staff = new Staff();
            var g = Make.Day(staff, new Events(card));
            staff.Fire(staff.All[0]); // hediye çırak
            Assert.IsFalse(card.CanHappen());
            Assert.IsFalse(card.Prepare(), "kimse yok");
            staff.ForceHire(Role.Guard);
            Assert.IsFalse(card.CanHappen(), "yeni geldi");
            for (int i = 0; i < 3; i++) { g.SkipNight(); g.NextDay(); }
            Assert.IsTrue(card.CanHappen());
        }
    }
}
