using System.IO;
using System.Text.RegularExpressions;
using Casino.Tycoon;
using NUnit.Framework;
using UnityEngine;

namespace Casino.Tests
{
    /// Isı yazısı gerçek baskın şansıyla uyuşuyor mu, rapordaki mühür okunuyor mu (#729)?
    public class HudTextTests
    {
        [TearDown] public void Down() => Game.Close();

        [Test] public void High_heat_reads_as_danger_not_as_a_raid()
        {
            Assert.AreEqual("Danger", GaugeInfo.HeatState(80));
            Assert.AreEqual("Danger", GaugeInfo.HeatState(100));
            Assert.Less(PoliceNumbers.RaidChance(100), .5f, "baskın kesinleştiyse yazı yeniden düşünülmeli");
        }

        [TestCase(0, "Calm")]
        [TestCase(45, "Safe")]
        [TestCase(70, "Safe")]
        [TestCase(95, "Safe")]
        public void Nights_without_raids_never_warn(float heat, string says) => Assert.AreEqual(says, GaugeInfo.HeatState(heat, true));

        [Test] public void The_tip_agrees_with_the_real_chance()
        {
            var g = Make.Day(new Police());
            g.Set(Stat.Heat, 90, "Test");
            for (int night = 1; night <= PoliceNumbers.SafeNights + 1; night++)
            {
                g.Core.night = night;
                bool safe = night <= PoliceNumbers.SafeNights;
                Assert.AreEqual(safe, GaugeInfo.RaidFree(g), $"gece {night}");
                Assert.AreEqual(safe, RaidRisk.Chance(g) == 0, $"gece {night}");
                StringAssert.Contains(safe ? "No raids on nights 1-3" : RaidRisk.Percent(g), GaugeInfo.HeatNote(g));
            }
        }

        /// Saydamlık yazıyı kâğıda karıştırır: mühür tam renkle basılır.
        [TestCase(".rp-stamp")]
        [TestCase(".rp-stamp.neg")]
        public void The_report_stamp_is_solid_and_readable(string rule)
        {
            string uss = File.ReadAllText(Path.Combine(Application.dataPath, "Resources", "UI", "Tycoon", "Report.uss"));
            foreach (Match m in Regex.Matches(uss, @"\.rp-stamp[^{]*\{([^}]*)\}")) StringAssert.DoesNotContain("opacity", m.Groups[1].Value);
            new ContrastTests().Text_stands_out_from_its_background("Tycoon/Report.uss|" + rule, "Tycoon/Report.uss|.rp");
        }
    }
}
