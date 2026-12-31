using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Polis veya hileci yaklaşırken verilen dolaylı atmosfer ipuçları (#1293).
    public class ApproachCueTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test] public void Subtle_flicker_stays_gentle_and_recovers()
        {
            Assert.AreEqual(1f, ClubGlow.SubtleFlickerFactor(0f), .001f);
            Assert.AreEqual(1f, ClubGlow.SubtleFlickerFactor(-1f), .001f);
            for (float t = .05f; t <= 2.4f; t += .05f)
            {
                float k = ClubGlow.SubtleFlickerFactor(t);
                Assert.GreaterOrEqual(k, .5f, "kapı neonu tamamen sönmez, doz düşük kalır");
                Assert.LessOrEqual(k, 1f);
            }
        }

        [Test] public void Heavy_hum_lowers_pitch_and_dips_volume_briefly()
        {
            Assert.AreEqual(1f, HallHum.ApproachPitch(1f, 0f), .001f);
            Assert.AreEqual(1f, HallHum.ApproachDip(1f, 0f), .001f);

            float pitch = HallHum.ApproachPitch(1f, 2f);
            float dip = HallHum.ApproachDip(1f, 2f);
            Assert.Less(pitch, 1f);
            Assert.Greater(pitch, .85f, "doğal kalır, aşırı bozulmaz");
            Assert.Less(dip, 1f);
            Assert.Greater(dip, .4f);
        }

        [Test] public void Cue_triggers_once_per_approach_and_respects_cooldown()
        {
            Assert.IsTrue(ApproachCue.ShouldTrigger(true, false, 15f, -999f));
            Assert.IsFalse(ApproachCue.ShouldTrigger(true, true, 16f, 15f), "sürerken tekrar tetiklenmez");
            Assert.IsFalse(ApproachCue.ShouldTrigger(true, false, 20f, 15f), "bekleme süresi dolmadan tetiklenmez");
            Assert.IsTrue(ApproachCue.ShouldTrigger(true, false, 27f, 15f), "bekleme süresi dolunca yeniden tetiklenebilir");
        }

        [Test] public void Cheater_arrival_triggers_cue_and_fades_out()
        {
            var cue = new ApproachCue();
            var shift = new NightShift();
            var g = Make.Day(shift, new HiddenGuests(), cue);
            g.Core.night = 1;
            g.OpenNight();

            var cheater = shift.Sim.Bring(GuestType.Cheat, 1)[0];
            Assert.IsNotNull(cheater);
            Assert.AreEqual(ThreatKind.Cheater, cue.Active);
            Assert.AreEqual(1, cue.CuesTonight);
            Assert.Greater(cue.Remaining, 0f);

            g.Tick(ApproachCue.HumSeconds + .2f);
            Assert.AreEqual(ThreatKind.None, cue.Active);
            Assert.AreEqual(0f, cue.Remaining, .001f);
        }

        [Test] public void Forced_police_approach_triggers_police_cue()
        {
            var cue = new ApproachCue();
            var police = new Police();
            var g = Make.Day(new NightShift(), police, cue);
            g.Core.night = PoliceNumbers.SafeNights + 1;
            g.Set(Stat.Heat, 85, "Test");
            g.OpenNight();

            cue.Trigger(ThreatKind.Police);
            Assert.AreEqual(ThreatKind.Police, cue.Active);
            Assert.AreEqual(1, cue.CuesTonight);
            Assert.IsFalse(police.Approaching);
        }
    }
}
