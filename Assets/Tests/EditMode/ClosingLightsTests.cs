using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Kapanış (#831): mekâna göre saat, şafak ve lambaların sönme sırası.
    public class ClosingLightsTests
    {
        static Game Night(int tier) { var g = Make.Day(); g.Venue.tier = tier; g.RoomEmpty = () => false; g.OpenNight(); return g; }

        [TestCase(1, "03:00")] [TestCase(2, "05:30")] [TestCase(3, "05:30")]
        public void Each_venue_closes_at_its_own_hour_after_the_same_75_seconds(int tier, string hour)
        {
            var g = Night(tier); Assert.AreEqual("21:00", g.ClockText);
            float played = 0; int before = 0;
            while (g.Phase == Phase.Night) { Assert.GreaterOrEqual(g.Minutes, before); before = g.Minutes; g.Tick(.5f); played += .5f; }
            Assert.AreEqual(hour, g.ClockText); Assert.AreEqual(75, played);
        }

        /// Yazan saat geçince de kural değişmez: yazı en çok on dakika erkendir, geç söz vermez.
        [TestCase(1, "02:00")] [TestCase(2, "04:00")]
        public void The_early_close_text_names_the_hour_of_the_rule(int tier, string hour)
        {
            Assert.AreEqual("Less money, less heat", EarlyClose.ShortText);
            Assert.AreEqual($"Before {hour}: Heat −{PoliceNumbers.CalmNight}, no venue Heat", EarlyClose.CalmText(tier));
            var g = Night(tier); string last = null;
            while (g.Clock < Tuning.EarlyUntil - .001f) { last = g.ClockText; g.Tick(.25f); }
            Assert.AreEqual(tier == 1 ? "01:50" : hour, last);
        }

        [Test] public void Dawn_breaks_only_from_the_second_venue_and_not_when_closed_early()
        {
            var g = Night(2); g.Tick(Tuning.NightLength - Tuning.DawnSeconds); Assert.AreEqual(0, g.Dawn);
            g.Tick(Tuning.DawnSeconds / 2); Assert.AreEqual(.5f, g.Dawn, .01f);
            g.Tick(Tuning.DawnSeconds); Assert.AreEqual(Phase.Closing, g.Phase); Assert.AreEqual(1, g.Dawn);
            g = Night(1); g.Tick(Tuning.NightLength); Assert.AreEqual(0, g.Dawn);
            g = Night(2); g.Tick(20); g.CloseEarly(); Assert.AreEqual(0, g.Dawn);
        }

        [Test] public void Slots_go_out_first_then_tables_and_the_bar_last_within_three_seconds()
        {
            int Of(string type) => ClosingLights.GroupOf(Catalog.Get(type).cat);
            Assert.AreEqual((0, 1, 2), (Of("slot"), Of("roulette"), Of("bar")));
            Assert.Less(ClosingLights.TimeOf(0, 9, 10), ClosingLights.TimeOf(1, 0, 10));
            Assert.Less(ClosingLights.TimeOf(1, 9, 10), ClosingLights.TimeOf(2, 0, 1));
            Assert.LessOrEqual(ClosingLights.TimeOf(2, 0, 1), ClosingLights.Seconds); Assert.LessOrEqual(ClosingLights.Seconds, 3);
        }
    }
}
