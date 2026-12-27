using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Sahneye tek mikrofon ve tek piyano (#779).
    public class StageLimitTests
    {
        Game g;
        [TearDown] public void Down() { Game.Close(); }

        LayoutData Open()
        {
            var rooms = new Rooms();
            g = Make.Map(rooms, new StageRoom());
            g.MoveIn(VenueDefs.Of(3).Make(), 0);
            Assert.IsTrue(rooms.OpenStage());
            return g.Venue.hall;
        }
        static Obb Foot(ItemData d) => PlacedItem.FootprintOf(d, Catalog.Build(d));

        [TestCase("mic", "One microphone is enough")] [TestCase("piano", "One piano is enough")]
        public void A_second_one_is_refused_but_the_first_can_move_and_be_replaced(string type, string why)
        {
            var hall = Open();
            var first = hall.items.Single(i => i.type == type);
            Assert.AreEqual(why, Rooms.WhyNotHere(type, Foot(first)));
            Assert.IsNull(Rooms.WhyNotHere(type, Foot(first), first.id), "duran eşya taşınabilmeli");
            hall.items.Remove(first);
            Assert.IsNull(Rooms.WhyNotHere(type, Foot(first)), "satılınca yenisi alınabilmeli");
        }

        [Test] public void An_old_save_with_two_microphones_can_still_move_both()
        {
            var hall = Open();
            var extra = hall.items.Single(i => i.type == "mic").Clone();
            extra.id = hall.nextId++;
            hall.items.Add(extra);
            foreach (var m in hall.items.Where(i => i.type == "mic")) Assert.IsNull(Rooms.WhyNotHere("mic", Foot(m), m.id));
        }

        [Test] public void Other_items_have_no_limit() => Assert.IsNull(StageRoom.WhyNoMore(Open(), "stage", 0));
    }
}
