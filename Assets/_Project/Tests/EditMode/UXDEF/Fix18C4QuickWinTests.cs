using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Simulation;
using HouseEdge.Tests.Fakes;
using HouseEdge.Tests.WP2;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 fix dalga C4: kalan HCI/copy/UI quick win'leri — sokak raporu KEY METRICS
    /// delta dili (HCI18-15), Relocate/sıralama net eylem & tek başlık (HCI18-29/30),
    /// gardırop Prestige/Quality açıklaması (HCI18-26), Shell cheat tekrarı (HCI18-36),
    /// 17c atama kartı kolon başlıkları (R10-03), rapor not yoğunluğu + Wages farkı
    /// (R10-04), telefon katmanı/ESC ipucu (HCI18-16/R8-01), NEW GAME uyarısı
    /// (HCI18-05) ve mini masa HUD dim (HCI18-10).
    /// </summary>
    [TestFixture]
    public class Fix18C4QuickWinTests
    {
        private static void AssertInside(Rect inner, Rect outer, string label)
        {
            const float eps = 0.01f;
            Assert.GreaterOrEqual(inner.xMin, outer.xMin - eps, label + " sol");
            Assert.GreaterOrEqual(inner.yMin, outer.yMin - eps, label + " ust");
            Assert.LessOrEqual(inner.xMax, outer.xMax + eps, label + " sag");
            Assert.LessOrEqual(inner.yMax, outer.yMax + eps, label + " alt");
        }

        private static bool Overlaps(Rect a, Rect b)
        {
            return a.xMin < b.xMax - 0.01f && b.xMin < a.xMax - 0.01f
                && a.yMin < b.yMax - 0.01f && b.yMin < a.yMax - 0.01f;
        }

        // ------------------------------------------------------------ HCI18-15

        [Test]
        public void KeyMetrics_UseDeltaLanguage_AndZeroIsExplicitNoChange()
        {
            StringAssert.Contains("Δ", NightReportPanel.KeyMetricsTitleText);
            Assert.AreEqual(NightReportPanel.MetricNoChangeText,
                NightReportPanel.FormatReputationMetricDelta(0f));
            Assert.AreEqual(NightReportPanel.MetricNoChangeText,
                NightReportPanel.FormatReputationMetricDelta(0.05f),
                "5'lik ölçekte 0'a yuvarlanan değişim sıfır sayılır");
            Assert.AreEqual("+0.2", NightReportPanel.FormatReputationMetricDelta(4f));
            Assert.AreEqual("-0.1", NightReportPanel.FormatReputationMetricDelta(-2f));
            Assert.AreEqual(NightReportPanel.MetricNoChangeText, NightReportPanel.FormatPercentMetricDelta(0f));
            Assert.AreEqual("+2%", NightReportPanel.FormatPercentMetricDelta(2f));
            Assert.AreEqual("-4%", NightReportPanel.FormatPercentMetricDelta(-3.6f));

            var report = new StreetNightReport
            {
                NightNumber = 1,
                HandsPlayedTonight = 6,
                HandWinnings = 162,
                HandLosses = 115,
                NecmiOddJobCash = 30,
                CashAfter = 277,
                CashAtNightStart = 200,
                HasCashBaseline = true
            };
            string body = NightReportPanel.FormatStreetReport(report);
            StringAssert.Contains("Changes tonight: Reputation No change · Heat No change · Customer Trust No change", body);
            // Mevcut gelir/gider/net değerleri değişmez.
            StringAssert.Contains("Winning hands: +$162", body);
            StringAssert.Contains("Kara Necmi's odd jobs: +$30", body);
            StringAssert.Contains("Net change: +$77", body);
            StringAssert.Contains("Cash on hand: $277", body);

            report.ReputationDelta = 4f;
            report.HeatDelta = -2f;
            report.CustomerTrustDelta = 1.2f;
            string changed = NightReportPanel.FormatStreetReport(report);
            StringAssert.Contains("Reputation +0.2 · Heat -2% · Customer Trust +1%", changed);
        }

        // ------------------------------------------------------------ HCI18-29 / 30

        [Test]
        public void RelocateConfirm_UsesClearActionLabels_NoAmbiguousSwitch()
        {
            Assert.AreEqual("Relocate here", CityMapPanel.ConfirmButtonLabel);
            var move = new RelocationOptions { ItemHandling = RelocationItemHandling.TransportItems };
            var sell = new RelocationOptions { ItemHandling = RelocationItemHandling.SellItems };
            Assert.AreEqual("Sell items", CityMapPanel.ItemsToggleLabel(move));
            Assert.AreEqual("Move items", CityMapPanel.ItemsToggleLabel(sell));

            var keep = new RelocationOptions { OldVenueDisposition = OldVenueDisposition.KeepPassive };
            var sold = new RelocationOptions { OldVenueDisposition = OldVenueDisposition.Sell };
            Assert.AreEqual("Sell venue", CityMapPanel.OldVenueToggleLabel(keep));
            Assert.AreEqual("Keep venue", CityMapPanel.OldVenueToggleLabel(sold));
            Assert.AreNotEqual("SWITCH", CityMapPanel.ConfirmButtonLabel);
            Assert.IsFalse(CityMapPanel.ItemsToggleLabel(move).ToUpperInvariant().Contains("SWITCH"));
            Assert.IsFalse(CityMapPanel.OldVenueToggleLabel(keep).ToUpperInvariant().Contains("SWITCH"));
        }

        [Test]
        public void RankingModal_SingleHeading_SinglePrimaryCta_AndInfoBadgeIsSecondary()
        {
            Assert.AreEqual("CLOSE", RankingPanel.PrimaryCtaLabel);
            Assert.IsFalse(RankingPanel.ShowDuplicateInnerHeading, "iç başlık modal başlığını tekrar etmez");
            Assert.IsFalse(RankingPanel.ShowTableHeading, "tablo kartı ikinci bir başlık taşımaz");
            Assert.AreNotEqual(UiTheme.Gold400, RankingPanel.BadgeInfoBackground,
                "LIVE · WEEK rozeti artık altın buton değil");
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(RankingPanel.BadgeInfoTextColor,
                RankingPanel.BadgeInfoBackground), 4.5f, "bilgi çipi kontrastı");
            // Mevcut durum modeli bozulmaz (başlık metni tek kaynakta kalır).
            RankingPanel.RankingHeaderModel h = RankingPanel.BuildHeader(8, 7, 0, false);
            StringAssert.Contains("Week 2 live standings", h.ModalTitle);
            Assert.AreEqual("Week 2 live standings", h.EmptyTitle);
        }

        // ------------------------------------------------------------ HCI18-26

        [Test]
        public void Wardrobe_DetailCardExplainsPrestigeAndQuality_WithoutChangingData()
        {
            StringAssert.Contains("100+", WardrobeShopPanel.PrestigeHelpText);
            StringAssert.Contains("300+", WardrobeShopPanel.PrestigeHelpText);
            StringAssert.Contains("Boosted", WardrobeShopPanel.PrestigeHelpText);
            StringAssert.Contains("Strong", WardrobeShopPanel.PrestigeHelpText);
            StringAssert.Contains("VIP", WardrobeShopPanel.PrestigeHelpText);
            StringAssert.Contains("hire quality", WardrobeShopPanel.PrestigeHelpText);
            // Mevcut etiket/hesap değişmez.
            Assert.AreEqual("Quality: Standard", WardrobeShopPanel.QualityLabelForPrestige(10));
            Assert.AreEqual("Quality: Boosted", WardrobeShopPanel.QualityLabelForPrestige(100));
            Assert.AreEqual("Quality: Strong", WardrobeShopPanel.QualityLabelForPrestige(300));
            Assert.AreEqual("Prestige 10  ·  Cash $1,440", WardrobeShopPanel.FormatPrestigeLine(10, 1440));

            Rect detail = WardrobeShopPanel.DetailScreenRect();
            Rect help = WardrobeShopPanel.DetailPrestigeHelpScreenRect();
            Rect listHint = WardrobeShopPanel.DetailListHintScreenRect();
            AssertInside(help, detail, "prestige açıklaması");
            AssertInside(listHint, detail, "mini etiket");
            Assert.IsFalse(Overlaps(help, listHint), "açıklama mini etiketle çakışmaz");
            Assert.GreaterOrEqual(WardrobeShopPanel.DetailPrestigeHelpFontSizeMin, 10f);
        }

        // ------------------------------------------------------------ HCI18-36

        [Test]
        public void ShellCheatCard_DoesNotRepeatTheSequenceInstruction()
        {
            string sequence = StreetPlayPanel.ShellCheatSequence(1);
            string spaced = StreetSequenceDisplay.FormatTarget(sequence);
            string hint = StreetPlayPanel.CheatHintText(GameKind.ShellGame, 1);
            StringAssert.Contains(spaced, hint, "dizi tek yerde (üst ipucu) görünür");
            StringAssert.Contains(StreetPlayPanel.ShellCheatAction, hint);
            Assert.IsFalse(StreetMiniTableLayout.ShellInfoLabels[3].Contains("Type the sequence"));
            Assert.IsFalse(StreetMiniTableLayout.ShellInfoLabels[3].Contains(spaced));
            Assert.AreEqual("Mark the cup", StreetMiniTableLayout.ShellInfoLabels[3]);
            Assert.AreEqual("Pays 3.15×", StreetMiniTableLayout.ShellInfoValues[1]);
            Assert.AreEqual("Pays 0×", StreetMiniTableLayout.ShellInfoValues[2]);
        }

        // ------------------------------------------------------------ R10-03

        [Test]
        public void StaffAssignmentCard_StatColumnsHaveShortHeaders()
        {
            CollectionAssert.AreEqual(new[] { "Skill", "Loyalty", "Morale", "Fatigue" },
                StaffPanel.AssignmentStatHeaders);
            Assert.AreEqual(StaffPanel.AssignmentStatHeaders.Length, StaffPanel.AssignmentStatColumnX.Length);
            for (int i = 0; i < StaffPanel.AssignmentStatColumnX.Length; i++)
            {
                Assert.GreaterOrEqual(StaffPanel.AssignmentStatColumnX[i],
                    StaffPanel.AssignmentCardContentLeft);
                Assert.LessOrEqual(StaffPanel.AssignmentStatColumnX[i] + 54f,
                    StaffPanel.AssignmentCardWidth);
                if (i > 0) Assert.Greater(StaffPanel.AssignmentStatColumnX[i],
                    StaffPanel.AssignmentStatColumnX[i - 1]);
            }
            Assert.LessOrEqual(StaffPanel.AssignmentStatHeaderTop + StaffPanel.AssignmentStatHeaderHeight,
                StaffPanel.AssignmentCardRowsTop, "başlık satırı ilk personel satırının üstünde");
            float lastRowBottom = StaffPanel.AssignmentCardRowsTop
                + (StaffPanel.AssignmentCardMaxRows - 1) * (StaffPanel.AssignmentCardRowHeight
                    + StaffPanel.AssignmentCardRowSpacing) + StaffPanel.AssignmentCardRowHeight;
            Assert.LessOrEqual(lastRowBottom, 412f, "5 satır Cancel düğmesiyle çakışmaz");
        }

        // ------------------------------------------------------------ R10-04

        [Test]
        public void ReportNotes_CompactDecisions_AndExplainWageRaiseVsPlan()
        {
            var report = new NightReport
            {
                NightNumber = 10,
                GrossGamingRevenue = 1221,
                Expenses = new ExpenseBreakdown { Rent = 130, Wages = 181, Electricity = 15 },
                WagesDue = 181,
                WagesPlanned = 161,
                TheftAmount = 11,
                OtherCashDelta = -200,
                PassiveNetTotal = 11
            };
            report.DecisionResolutions.Add(new DecisionResolutionState
            {
                EventId = "decision_rival_poaching_best_dealer",
                ChoiceId = "choice_1",
                TitleEn = "A Rival Wants Your Best Dealer",
                ChoiceLabelEn = "Make a counter-offer",
                OutcomeTextEn = "You beat the offer and shake his hand in front of the staff. The Golden Palace gets a polite no, and your floor keeps its star."
            });
            string notes = NightReportPanel.FormatReportNotes(report, null, new GameState());
            StringAssert.Contains("Decisions: A Rival Wants Your Best Dealer — Make a counter-offer", notes);
            StringAssert.DoesNotContain("You beat the offer", notes,
                "panel notları uzun sonuç metnini tekrar etmez (ferah düzen)");
            StringAssert.Contains("Wage raise tonight: +$20/night (plan $161).", notes);
            // Gövde metni tam karar kaydını korur.
            StringAssert.Contains("You beat the offer", NightReportPanel.FormatVenueReport(report));

            // Karar yokken plan farkı notu çıkmaz.
            var noDecision = new NightReport
            {
                Expenses = new ExpenseBreakdown { Wages = 181 },
                WagesDue = 181,
                WagesPlanned = 161
            };
            StringAssert.DoesNotContain("Wage raise tonight",
                NightReportPanel.FormatReportNotes(noDecision, null, new GameState()));
        }

        [Test]
        public void Simulator_RecordsPlannedWages_ForReportExplanation()
        {
            FakeContentCatalog catalog = new FakeContentCatalog();
            GameState state = WP2ScenarioBuilder.CreateTier1VenueState(2024);
            NightReport report = new NightSimulator().SimulateWholeNight(state, catalog, null);
            Assert.AreEqual(60, report.Expenses.Wages);
            Assert.AreEqual(report.WagesDue, report.WagesPlanned);
        }

        // ------------------------------------------------------------ HCI18-16 / R8-01

        [Test]
        public void PhoneCallPanel_EscHintLabelExistsInPrefab()
        {
            Assert.AreEqual("ESC · CLOSE", PhoneCallPanel.EscHintText);
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/UI/PhoneCallPanel.prefab");
            Assert.IsNotNull(prefab, "PhoneCallPanel.prefab bulunmalı");
            GameObject root = PrefabUtility.LoadPrefabContents(
                "Assets/_Project/Prefabs/UI/PhoneCallPanel.prefab");
            try
            {
                bool found = false;
                TextMeshProUGUI[] texts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int i = 0; i < texts.Length; i++)
                    if (texts[i].text == PhoneCallPanel.EscHintText) found = true;
                Assert.IsTrue(found, "telefon modalında görünür ESC ipucu etiketi olmalı");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // ------------------------------------------------------------ HCI18-05

        [Test]
        public void MainMenu_SaveStateWarning_IsPresentInPrefabAndHasRoom()
        {
            Assert.AreEqual("OVERWRITES SAVE", MainMenuController.NewGameWarningText);
            Assert.AreEqual("Continue", MainMenuController.PrimaryRoleWhenSave);
            Assert.AreEqual("NewGame", MainMenuController.SecondaryRoleWhenSave);
            Rect panel = new Rect(-960f, -540f, 1920f, 1080f);
            Rect warning = MainMenuController.NewGameWarningRect();
            Rect newGame = MainMenuController.MenuButtonRect(0);
            Assert.GreaterOrEqual(warning.xMin, newGame.xMax + 8f, "uyarı çipi NEW GAME ile çakışmaz");
            Assert.IsFalse(Overlaps(warning, MainMenuController.MenuButtonRect(1)), "CONTINUE satırına binmez");
            Assert.LessOrEqual(warning.xMax, panel.xMax - 16f, "uyarı çipi ekran içinde");
        }

        // ------------------------------------------------------------ HCI18-10

        [Test]
        public void StreetMiniTable_DimsHudWhileOpen_ConstantIsReadable()
        {
            Assert.That(HudController.StreetModalDimAlpha, Is.InRange(0.2f, 0.6f),
                "HUD karartması okunur aralıkta olmalı");
            Assert.Less(HudController.StreetModalDimAlpha, 1f);
        }
    }
}
