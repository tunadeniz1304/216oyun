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
            var stage = Rooms.BehaviorTags(RoomKind.Stage, 3, true).Select(t => t.text).ToList();
            Assert.IsFalse(stage.Contains("Mood +"));
            Assert.IsTrue(stage.Contains("Appeal +10"));

            var restaurant = Rooms.BehaviorTags(RoomKind.Restaurant, 3, true).Select(t => t.text).ToList();
            Assert.IsFalse(restaurant.Contains("VIP bets"));
            Assert.IsTrue(restaurant.Contains("More VIP guests"));

            var kitchen = Rooms.BehaviorTags(RoomKind.Kitchen, 3, true).Select(t => t.text).ToList();
            Assert.IsTrue(kitchen.Any(t => t.StartsWith("Food: stay +")));
        }

        [Test]
        public void Early_close_states_opening_time_at_night_start()
        {
            Assert.IsNotEmpty(EarlyClose.FirstCall(1));
            Assert.IsNotEmpty(EarlyClose.FirstCall(2));
        }

        [Test]
        public void Event_texts_for_raid_are_consistent()
        {
            var raid = EventTexts.Get("5.4");
            Assert.IsTrue(raid.options.Any(o => o.key == "backdoor" && o.label == "Use the secret entrance" && o.needs == "You need the secret entrance."));
        }
    }
}
