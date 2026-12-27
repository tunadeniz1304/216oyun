using System.Linq;
using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    /// Üst çubuktaki beş parçalı ısı göstergesi (#827).
    public class CapsuleTests
    {
        [Test] public void Warning_lines_are_edges_of_the_heat_parts()
        {
            Assert.AreEqual(5, GaugeInfo.HeatParts.Length);
            CollectionAssert.IsSubsetOf(GaugeInfo.HeatThresholds, GaugeInfo.HeatParts);
        }

        [TestCase(0, 0)] [TestCase(30, 2)] [TestCase(60, 3)] [TestCase(80, 4)] [TestCase(100, 5)]
        public void Parts_fill_one_after_the_other(float heat, int full) =>
            CollectionAssert.AreEqual(Enumerable.Range(0, 5).Select(i => i < full ? 1f : 0f), Enumerable.Range(0, 5).Select(i => GaugeInfo.HeatFill(i, heat)));

        [Test] public void A_part_fills_little_by_little() => Assert.AreEqual(.5f, GaugeInfo.HeatFill(3, 70), .001f);
    }
}
