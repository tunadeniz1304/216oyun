using System.Diagnostics;
using NUnit.Framework;

namespace Casino.Tests
{
    public class Tur12UiTests
    {
        [TearDown]
        public void Down()
        {
            ConfirmGate.Now = Stopwatch.GetTimestamp;
            ConfirmGate.Clear();
        }

        [Test]
        public void ConfirmGate_blocks_rapid_double_click_and_allows_after_cooldown()
        {
            long t = 10_000_000;
            ConfirmGate.Now = () => t;

            ConfirmGate.Arm("ps-reset");
            Assert.IsFalse(ConfirmGate.Ready("ps-reset"));
            Assert.IsTrue(ConfirmGate.Cooling("ps-reset"));

            t += (long)(0.20 * Stopwatch.Frequency);
            Assert.IsFalse(ConfirmGate.Ready("ps-reset"));

            t += (long)(0.20 * Stopwatch.Frequency);
            Assert.IsTrue(ConfirmGate.Ready("ps-reset"));
            Assert.IsFalse(ConfirmGate.Cooling("ps-reset"));

            ConfirmGate.Clear();
            Assert.IsFalse(ConfirmGate.Ready("ps-reset"));
        }
    }
}
