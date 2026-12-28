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

        // ---------- sesler (#917) ----------
        [Test] public void Sounds_leave_in_the_order_of_the_lamps_and_end_in_a_short_silence()
        {
            var order = new[] { ClosingSound.Machines, ClosingSound.Tables, ClosingSound.Bar, ClosingSound.Music };
            float Gone(ClosingSound s) { for (float t = 0; t < 5; t += .02f) if (ClosingLights.SoundAt(s, t) <= .001f) return t; return 99; }
            float before = 0;
            foreach (var s in order)
            {
                Assert.AreEqual(1, ClosingLights.SoundAt(s, 0)); float gone = Gone(s);
                Assert.Greater(gone, before, s + " sırası"); before = gone;
                for (float t = 0; t < 3; t += .1f) Assert.GreaterOrEqual(ClosingLights.SoundAt(s, t), ClosingLights.SoundAt(s, t + .1f), "ses geri gelmez");
            }
            Assert.That(before, Is.InRange(ClosingLights.Seconds - .5f, ClosingLights.Seconds - .1f), "müzikten sonra kısa suskunluk");
            // sıradaki ses, önceki neredeyse bitmeden kısılmaya başlamaz
            for (int i = 1; i < order.Length; i++) for (float t = 0; t < 3; t += .05f) if (ClosingLights.SoundAt(order[i], t) < .95f) Assert.Less(ClosingLights.SoundAt(order[i - 1], t), .5f, $"{order[i]} {t}");
        }

        [Test] public void A_click_cuts_every_sound_and_the_morning_gives_them_back()
        {
            var world = new GameObject("World").AddComponent<World>(); var closing = new ClosingLights();
            try
            {
                foreach (ClosingSound s in System.Enum.GetValues(typeof(ClosingSound))) Assert.AreEqual(1, ClosingLights.Sound(s));
                closing.Begin(world); closing.Step(1); Assert.AreEqual(0, ClosingLights.Sound(ClosingSound.Machines)); Assert.AreEqual(1, ClosingLights.Sound(ClosingSound.Music));
                closing.Skip(); foreach (ClosingSound s in System.Enum.GetValues(typeof(ClosingSound))) Assert.AreEqual(0, ClosingLights.Sound(s));
                closing.End(); foreach (ClosingSound s in System.Enum.GetValues(typeof(ClosingSound))) Assert.AreEqual(1, ClosingLights.Sound(s));
            }
            finally { closing.End(); Object.DestroyImmediate(world.gameObject); }
        }
    }
}
