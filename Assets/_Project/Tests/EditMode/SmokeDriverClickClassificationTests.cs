using System.Collections.Generic;
using HouseEdge.SmokeTest;
using NUnit.Framework;

namespace HouseEdge.Tests
{
    /// <summary>
    /// AutoPlaySmokeDriver gercek tiklama siniflandirmasi: beklenen pasiflik ve
    /// surucu sira hatalari FAIL sayacini sismesin; gercek engellenmeler FAIL kalsin.
    /// Saf fonksiyon testleri (Unity sahnesi/coroutine gerekmez).
    /// </summary>
    [TestFixture]
    public class SmokeDriverClickClassificationTests
    {
        private const string HiloSpot = "Canvas/StreetPlayPanel/SpotsRoot/HiLoSpot";
        private const string CrapsSpot = "Canvas/StreetPlayPanel/SpotsRoot/CrapsSpot";
        private const string StartHand = "Canvas/StreetPlayPanel/MiniTableRoot/TablePanel/StartHandButton";
        private const string OverButton = "Canvas/StreetPlayPanel/MiniTableRoot/TablePanel/VisualRoot/CrapsVisual/OverButton";
        private const string BetMinus = "Canvas/StreetPlayPanel/MiniTableRoot/TablePanel/BetMinusButton";
        private const string Chip10 = "Canvas/StreetPlayPanel/MiniTableRoot/TablePanel/Chip10Button";
        private const string DimImage = "Canvas/StreetPlayPanel/MiniTableRoot/DimImage";

        [Test]
        public void TargetActiveAndInteractable_Proceeds()
        {
            string reason;
            var cls = AutoPlaySmokeDriver.ClassifyClickTarget(true, true, true, out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.Proceed, cls);
            Assert.IsNull(reason);
        }

        [Test]
        public void TargetInteractableFalse_IsExpectedSkip_NotFail()
        {
            string reason;
            var cls = AutoPlaySmokeDriver.ClassifyClickTarget(true, true, false, out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.ExpectedSkip, cls);
            Assert.AreEqual("interactable_false", reason);
            string line = AutoPlaySmokeDriver.FormatRealClickSkipLine(BetMinus, reason);
            StringAssert.StartsWith("REALCLICK_SKIP ", line);
            StringAssert.Contains("reason=interactable_false", line);
            StringAssert.DoesNotContain("FAIL", line);
        }

        [Test]
        public void TargetInactive_IsExpectedSkip()
        {
            string reason;
            var cls = AutoPlaySmokeDriver.ClassifyClickTarget(true, false, true, out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.ExpectedSkip, cls);
            Assert.AreEqual("inactive", reason);
        }

        [Test]
        public void MissingTarget_IsRealFail()
        {
            string reason;
            var cls = AutoPlaySmokeDriver.ClassifyClickTarget(false, true, true, out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.RealFail, cls);
            Assert.AreEqual("not_found", reason);
        }

        [Test]
        public void SelfHit_WhenInteractable_ProceedsToClick()
        {
            string reason;
            var cls = AutoPlaySmokeDriver.ClassifyRaycastHit(true, true, StartHand, StartHand, out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.Proceed, cls);
            Assert.IsNull(reason);
        }

        [Test]
        public void ChildHit_OfTarget_ProceedsToClick()
        {
            string reason;
            string label = StartHand + "/Label";
            var cls = AutoPlaySmokeDriver.ClassifyRaycastHit(true, false, StartHand, label, out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.Proceed, cls);
        }

        [Test]
        public void ModalOpen_BackgroundSpotHitByDimImage_IsDriverOrder()
        {
            string reason;
            var cls = AutoPlaySmokeDriver.ClassifyRaycastHit(true, false, CrapsSpot, DimImage, out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.DriverOrder, cls);
            Assert.AreEqual("modal_open", reason);
            string line = AutoPlaySmokeDriver.FormatDriverOrderLine(CrapsSpot, DimImage);
            StringAssert.StartsWith("DRIVER_ORDER ", line);
            StringAssert.DoesNotContain("FAIL", line);
        }

        [Test]
        public void ModalOpen_BackgroundSpotHitByModalChild_IsDriverOrder()
        {
            string reason;
            var cls = AutoPlaySmokeDriver.ClassifyRaycastHit(true, false, HiloSpot, Chip10, out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.DriverOrder, cls);
            Assert.AreEqual("modal_open", reason);
        }

        [Test]
        public void NonModalBlocker_OnReadyTarget_IsRealFail()
        {
            string reason;
            string blocker = "Canvas/StreetPlayPanel/SpotsRoot/ShellSpot";
            var cls = AutoPlaySmokeDriver.ClassifyRaycastHit(true, false, HiloSpot, blocker, out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.RealFail, cls);
            Assert.AreEqual("blocked", reason);
            string line = AutoPlaySmokeDriver.FormatRealClickFailLine(HiloSpot, blocker, reason);
            StringAssert.StartsWith("REALCLICK_FAIL ", line);
            StringAssert.Contains("blocked_by=" + blocker, line);
        }

        [Test]
        public void BlockerInsideSameModal_IsRealFail()
        {
            // Hedef de ayni modal icinde: modal engeli surucu sirasi degil, gercek engellenme.
            string reason;
            var cls = AutoPlaySmokeDriver.ClassifyRaycastHit(true, false, StartHand, Chip10, out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.RealFail, cls);
        }

        [Test]
        public void NoRaycastHit_IsRealFail()
        {
            string reason;
            var cls = AutoPlaySmokeDriver.ClassifyRaycastHit(false, false, HiloSpot, "<none>", out reason);
            Assert.AreEqual(AutoPlaySmokeDriver.ClickClassification.RealFail, cls);
            Assert.AreEqual("raycast_none", reason);
        }

        [Test]
        public void RepeatedSameSkip_MergesIntoOneLineWithCounter()
        {
            var merger = new AutoPlaySmokeDriver.ConsecutiveResultMerger();
            string line = AutoPlaySmokeDriver.FormatRealClickSkipLine(BetMinus, "interactable_false");
            string key = "REALCLICK_SKIP|" + BetMinus + "|interactable_false";
            var emitted = new List<string>();
            for (int i = 0; i < 4; i++) emitted.AddRange(merger.Add(key, line));

            Assert.AreEqual(0, emitted.Count, "dizi bitmeden satir yazilmaz");
            Assert.AreEqual(1, merger.Count);
            Assert.AreEqual(line + " (x4)", merger.Lines[0]);

            emitted.AddRange(merger.Flush());
            CollectionAssert.AreEqual(new[] { line + " (x4)" }, emitted);
        }

        [Test]
        public void DifferentKey_BreaksSequence_AndResetsCounter()
        {
            var merger = new AutoPlaySmokeDriver.ConsecutiveResultMerger();
            string a = "REALCLICK_SKIP " + BetMinus + " reason=interactable_false";
            string b = "REALCLICK_SKIP " + StartHand + " reason=interactable_false";
            var emitted = new List<string>();
            emitted.AddRange(merger.Add("skip|bet", a));
            emitted.AddRange(merger.Add("skip|bet", a));
            emitted.AddRange(merger.Add("skip|bet", a));
            emitted.AddRange(merger.Add("skip|start", b));
            emitted.AddRange(merger.Add("skip|start", b));
            emitted.AddRange(merger.Add(null, "PASS bir adim"));
            emitted.AddRange(merger.Flush());

            CollectionAssert.AreEqual(new[]
            {
                a + " (x3)",
                b + " (x2)",
                "PASS bir adim"
            }, emitted);
            Assert.AreEqual(3, merger.Count);
        }

        [Test]
        public void Summary_ReportsRealFailSeparatelyFromSkipAndDriverOrder()
        {
            string summary = AutoPlaySmokeDriver.FormatSummary(12, 3, 40, 5);
            Assert.AreEqual("SUMMARY PASS=12 FAIL=3 REALCLICK_SKIP=40 DRIVER_ORDER=5", summary);
        }
    }
}
