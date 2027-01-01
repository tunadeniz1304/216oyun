using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class Turn12WordingTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test]
        public void Room_behavior_tags_match_actual_effects()
        {
            var stage = RoomPanel.BehaviorTags(RoomKind.Stage, 3, true).Select(t => t.text).ToList();
            Assert.IsFalse(stage.Contains("Mood +"));
            Assert.IsTrue(stage.Contains("Appeal +10"));

            var restaurant = RoomPanel.BehaviorTags(RoomKind.Restaurant, 3, true).Select(t => t.text).ToList();
            Assert.IsFalse(restaurant.Contains("VIP bets"));
            Assert.IsTrue(restaurant.Contains("More VIP guests"));

            var kitchen = RoomPanel.BehaviorTags(RoomKind.Kitchen, 3, true).Select(t => t.text).ToList();
            Assert.IsTrue(kitchen.Any(t => t.StartsWith("Food: stay +")));
        }

        [Test]
        public void Early_close_states_opening_time_at_night_start()
        {
            var g = Make.Day(new EarlyClose());
            g.NextNight();
            g.StartNight();
            string why = g.Find<EarlyClose>().WhyNot();
            Assert.IsNotNull(why);
            StringAssert.StartsWith("Opens at ", why);
        }

        [Test]
        public void Event_texts_for_raid_and_cheater_are_consistent()
        {
            var raid = EventTexts.Get("5.4");
            Assert.IsTrue(raid.options.Any(o => o.key == "backdoor" && o.label == "Use the secret entrance" && o.needs == "You need the secret entrance."));

            var cheat = EventTexts.Get("4.1");
            Assert.AreEqual("Caught. You take back what they still have.", cheat.good);
        }
    }
}
