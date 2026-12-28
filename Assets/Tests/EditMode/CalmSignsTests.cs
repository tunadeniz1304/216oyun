using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// #738: kalabalık gecede olağan para yazısı çıkmaz (#897), içki balonu geri planda kalır, dikkat isteyen kalmaz.
    public class CalmSignsTests
    {
        [TestCase(249f, true)]
        [TestCase(-249f, true)]
        [TestCase(250f, false)]
        [TestCase(-1280f, false)]
        public void Only_small_gains_and_losses_are_routine(float gain, bool routine)
        {
            Assert.AreEqual(routine, FloorSigns.IsRoutine(gain));
            Assert.AreEqual(routine, FloorSigns.GainWait(gain) > FloorSigns.GainWait(1000), "olağan olan daha uzun birikir");
        }

        [Test] public void Only_the_drink_bubble_is_routine()
        {
            foreach (Ico i in System.Enum.GetValues(typeof(Ico))) Assert.AreEqual(i == Ico.Glass, FloorSigns.IsRoutine(i), i.ToString());
        }

        [Test] public void A_service_bubble_stops_taking_guests_when_it_gets_old()
        {
            Assert.IsTrue(FloorSigns.Joins(10, 10));
            Assert.IsTrue(FloorSigns.Joins(10, 10 + FloorSigns.LongestService - .1f));
            Assert.IsFalse(FloorSigns.Joins(10, 10 + FloorSigns.LongestService));
        }

        [Test] public void Without_a_room_the_spot_counts_as_the_hall() => Assert.AreEqual("Hall", FloorSigns.RoomKey(new Vector3(500, 0, 500)));
    }
}
