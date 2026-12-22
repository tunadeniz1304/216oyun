using Casino.Tycoon;
using NUnit.Framework;

namespace Casino.Tests
{
    public class StatTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test] public void Gauges_stay_between_0_and_100_and_the_report_shows_the_real_change()
        {
            var g = Make.Day(); g.OpenNight(); g.Add(Stat.Reputation, 200, "Miracle"); Assert.AreEqual(100, g.Get(Stat.Reputation)); g.Add(Stat.Heat, -5, "Calm"); Assert.AreEqual(0, g.Get(Stat.Heat)); g.SkipNight();
            Assert.AreEqual(80, g.Report.Total(Stat.Reputation)); Assert.IsFalse(g.Report.lines.Exists(l => l.stat == Stat.Heat));
        }
        [Test] public void Cash_may_go_below_zero() { var g = Make.Day(); g.Add(Stat.Cash, -2000, "Rent"); Assert.AreEqual(-500, g.Cash); }
        [Test] public void Cash_moves_in_whole_dollars() { var g = Make.Day(); g.Add(Stat.Cash, 10.6f, "Bar"); Assert.AreEqual(1511, g.Cash); }
        [Test] public void The_same_reason_is_one_line() { var g = Make.Day(); g.OpenNight(); g.Add(Stat.Cash, 40, "Hi-Lo"); g.Add(Stat.Cash, -15, "Hi-Lo"); g.SkipNight(); var l = g.Report.lines.FindAll(x => x.why == "Hi-Lo"); Assert.AreEqual(1, l.Count); Assert.AreEqual(25, l[0].amount); Assert.AreEqual(2, l[0].times); }
        [Test] public void Day_and_night_money_are_told_apart() { var g = Make.Day(); g.Add(Stat.Cash, -400, "Hi-Lo table"); g.OpenNight(); g.Add(Stat.Cash, 90, "Hi-Lo"); g.SkipNight(); Assert.AreEqual(90, g.Report.Total(Stat.Cash, false)); Assert.AreEqual(-1900, g.Report.Total(Stat.Cash, true)); }

        [Test] public void Report_total_equals_the_change_in_the_safe()
        {
            var p = new Probe { onEnd = _ => Game.I.Add(Stat.Cash, -137, "Rent") }; var g = Make.Day(p); Make.PlayNight(g); g.NextDay(); int before = g.Cash; g.Add(Stat.Cash, -90, "Plant"); g.OpenNight(); for (int i = 0; i < 300; i++) g.Add(Stat.Cash, i % 7 - 2.4f, "Barbut"); g.SkipNight();
            Assert.AreEqual(g.Cash - before, g.Report.Total(Stat.Cash)); Assert.AreEqual(before, g.Report.Start(Stat.Cash)); Assert.AreEqual(g.Cash, g.Report.End(Stat.Cash));
        }
        [Test] public void Set_moves_the_gauge_to_the_value() { var g = Make.Day(); g.Set(Stat.Satisfaction, 72, "Tonight"); Assert.AreEqual(72, g.Get(Stat.Satisfaction)); }
        [Test] public void Broken_numbers_are_ignored() { var g = Make.Day(); var log = UnityEngine.Debug.unityLogger; log.logEnabled = false; try { g.Add(Stat.Cash, float.NaN, "Bug"); g.Add(Stat.Heat, float.PositiveInfinity, "Bug"); } finally { log.logEnabled = true; } Assert.AreEqual(1500, g.Cash); Assert.AreEqual(0, g.Get(Stat.Heat)); }

        [TestCase(0, TrustLevel.Low)] [TestCase(33, TrustLevel.Low)] [TestCase(34, TrustLevel.Medium)] [TestCase(66, TrustLevel.Medium)] [TestCase(67, TrustLevel.High)] [TestCase(100, TrustLevel.High)]
        public void Trust_is_shown_in_three_steps(float v, TrustLevel want) { var g = Make.Day(); g.Set(Stat.Trust, v, "test"); Assert.AreEqual(want, g.Trust); }

        [Test] public void Listeners_hear_the_change() { var g = Make.Day(); string heard = null; g.Changed += (s, v, w) => heard = $"{s} {v} {w}"; g.Add(Stat.Heat, 12, "Fight"); Assert.AreEqual("Heat 12 Fight", heard); }
        [Test] public void Counters_add_up() { var g = Make.Day(); g.Count("fights"); g.Count("fights", 2); Assert.AreEqual(3, g.CountOf("fights")); Assert.AreEqual(0, g.CountOf("raids")); }
        [Test] public void Career_numbers_are_kept_from_the_first_night() { var g = Make.Day(); g.OpenNight(); g.Add(Stat.Cash, 500, "Barbut"); g.SkipNight(); g.NextDay(); g.OpenNight(); g.Add(Stat.Cash, -120, "Barbut"); g.SkipNight(); Assert.AreEqual(380, g.Core.career.profit); Assert.AreEqual(500, g.Core.career.bestNight); Assert.AreEqual(1, g.Core.career.bestNightNo); }
    }

    public class ModTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test] public void A_value_starts_from_its_base() { var g = Make.Day(); Assert.AreEqual(1, g.Value(Mod.Demand)); Assert.AreEqual(0, g.Value(Mod.Comfort)); }
        [Test] public void Additions_come_before_multipliers()
        {
            var a = new Probe { mods = m => m.Times(Mod.Comfort, 1.5f, "Heating") }; var b = new LateProbe { mods = m => { m.Add(Mod.Comfort, 10, "Cleaner"); m.Add(Mod.Comfort, 4, "Sofa"); } }; var g = Make.Day(a, b); Assert.AreEqual(21, g.Value(Mod.Comfort), .001f);
            var why = g.Explain(Mod.Comfort); Assert.AreEqual(3, why.Count); Assert.IsTrue(why.Exists(l => l.why == "Cleaner" && l.add == 10)); Assert.IsTrue(why.Exists(l => l.why == "Heating" && l.times == 1.5f));
        }
        [Test] public void A_value_never_drops_below_zero() { var g = Make.Day(new Probe { mods = m => m.Add(Mod.Privacy, -30, "Neon") }); Assert.AreEqual(0, g.Value(Mod.Privacy)); }
        [Test] public void Everyone_can_add_a_new_kind_of_value() { var luck = new Mod("Luck", 2); var g = Make.Day(new Probe { mods = m => m.Add(luck, 3, "Horseshoe") }); Assert.AreEqual(5, g.Value(luck)); }
        [Test] public void Asking_a_value_while_values_are_collected_fails_loudly() { Game g = null; var p = new Probe(); g = Make.Day(p); p.mods = m => m.Add(Mod.Demand, g.Value(Mod.Appeal), "Loop"); Assert.Throws<System.InvalidOperationException>(() => g.Value(Mod.Demand)); p.mods = null; Assert.AreEqual(1, g.Value(Mod.Demand)); }
    }
}
