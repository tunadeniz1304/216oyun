using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Soldaki casino-chip rayı (#828).
    public class RailTests
    {
        [Test] public void Rail_runs_from_the_map_to_the_records()
        {
            var shuffled = new[] { "Stats", "Loans", "City map", "Something new", "Ranking", "Staff", "Venue", "Rooms" };
            CollectionAssert.AreEqual(new[] { "City map", "Staff", "Rooms", "Venue", "Loans", "Ranking", "Stats", "Something new" }, shuffled.OrderBy(GaugeInfo.RailPlace));
        }

        [Test] public void Names_under_the_chips_are_short()
        {
            Assert.AreEqual("Map", GaugeInfo.RailName("City map"));
            Assert.AreEqual("Ranking", GaugeInfo.RailName("Ranking"));
            foreach (var name in GaugeInfo.Rail) Assert.LessOrEqual(GaugeInfo.RailName(name).Length, 7, name);
        }
    }
}
