using System;
using System.Collections.Generic;
using System.Globalization;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 fix dalga C3: personel etiketleri + Fire onayı (HCI18-27/28),
    /// Barbut/High Card/Shell sonuç netliği (HCI18-14, R6-05, HCI18-36),
    /// tek merkezli kültürden bağımsız sayı biçimi (tr-TR), R6-01 Wages
    /// açıklaması ve küçük kopya düzeltmeleri.
    /// </summary>
    [TestFixture]
    public class Fix18C3CopyTests
    {
        private static float EstimateWidth(string text, float fontSize, float spacing = 0f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float width = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') width += 0.34f;
                else if (c == '·' || c == '—' || c == '–' || c == '×') width += 0.60f;
                else if (c == '(' || c == ')' || c == '$' || c == '%' || c == ',') width += 0.52f;
                else if (char.IsUpper(c)) width += 0.68f;
                else if (char.IsDigit(c)) width += 0.60f;
                else width += 0.54f;
            }
            return width * fontSize + Mathf.Max(0, text.Length - 1) * spacing;
        }

        // ------------------------------------------------------------ HCI18-27 / 28

        [Test]
        public void StaffPanel_TraitStatesAndLabels_AreMeaningfulAndSingleSource()
        {
            Assert.AreEqual("Trait: reveals after first shift", StaffPanel.HiddenTraitLabel);
            Assert.AreEqual("No trait", StaffPanel.FormatTraitChipText(StaffTrait.Unknown, true));
            Assert.AreEqual(StaffPanel.HiddenTraitLabel, StaffPanel.FormatTraitChipText(StaffTrait.Honest, false));
            Assert.AreEqual("Honest", StaffPanel.FormatTraitChipText(StaffTrait.Honest, true));
            StringAssert.Contains("steals from the till", StaffPanel.FormatTraitChipText(StaffTrait.LightFingers, true));
            StringAssert.Contains("scares guests", StaffPanel.FormatTraitChipText(StaffTrait.Bruiser, true));
            StringAssert.Contains("heat +3/night", StaffPanel.FormatTraitChipText(StaffTrait.Informant, true));
            StringAssert.Contains("learns fast", StaffPanel.FormatTraitChipText(StaffTrait.Eager, true));
            StringAssert.Contains("tires quickly", StaffPanel.FormatTraitChipText(StaffTrait.Lazy, true));

            foreach (StaffTrait trait in Enum.GetValues(typeof(StaffTrait)))
            {
                string hidden = StaffPanel.FormatTraitChipText(trait, false);
                string revealed = StaffPanel.FormatTraitChipText(trait, true);
                Assert.IsFalse(hidden.Contains("?"), "gizli trait placeholder '?' içermemeli: " + trait);
                Assert.IsFalse(hidden.Contains("Hidden trait"), "gizli trait placeholder metni kalmamalı: " + trait);
                Assert.IsFalse(revealed.Contains("?"), "açık trait placeholder '?' içermemeli: " + trait);
                Assert.IsFalse(revealed.Contains("Hidden trait"), "açık trait placeholder metni kalmamalı: " + trait);
            }

            Assert.AreEqual("Assign", StaffPanel.AssignDealerButtonLabel);
            Assert.AreNotEqual("Table", StaffPanel.AssignDealerButtonLabel, "Table eylem adı değil nesneydi");
            Assert.AreEqual("Dealer assigned to a free table.", StaffPanel.DealerAssignedToast);
            Assert.AreEqual("New candidates", StaffPanel.RefreshCandidatesButtonLabel);
            Assert.IsFalse(StaffPanel.RefreshCandidatesButtonLabel.Contains("("),
                "aday sayısı düğme metnine gömülmemeli; başlık çipi tek sayaç");

            // Aksiyon satırı yeni 'Assign' etiketiyle karta sığar.
            float rowWidth = StaffPanel.ActionRowWidth("Leave", "Bonus $30", "Raise $66",
                StaffPanel.AssignDealerButtonLabel, "Fire");
            Assert.LessOrEqual(StaffPanel.CardActionLeft + rowWidth, StaffPanel.CardRightEdge + 0.01f,
                "beş eylem tek satırda karta sığar");
            // Gizli trait chip'i sağdaki atama chip'ine taşmaz.
            float traitChipWidth = UiGameCards.ChipWidth(StaffPanel.HiddenTraitLabel, true, 16f, 24f,
                UiGameCards.MinTraitChip);
            Assert.Less(traitChipWidth, 480f, "trait chip'i kartta ferah kalır");

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/UI/StaffPanel.prefab");
            Assert.IsNotNull(prefab, "StaffPanel.prefab bulunmalı");
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/_Project/Prefabs/UI/StaffPanel.prefab");
            try
            {
                bool found = false;
                bool oldLabel = false;
                TextMeshProUGUI[] texts = root.GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i].text == StaffPanel.RefreshCandidatesButtonLabel) found = true;
                    if (texts[i].text == "New candidates (3)") oldLabel = true;
                }
                Assert.IsTrue(found, "prefab 'New candidates' etiketini taşır");
                Assert.IsFalse(oldLabel, "prefab eski 'New candidates (3)' sayaç metnini taşımaz");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void StaffFireConfirmation_RequiresExplicitConfirm_CancelDoesNothing()
        {
            var state = new StaffPanel.FireConfirmState();
            Assert.IsFalse(state.IsPending);
            Assert.IsFalse(state.Request(""));
            string confirmed = state.Confirm();
            Assert.AreEqual("", confirmed, "istek yokken onay bir şey döndürmez");

            Assert.IsTrue(state.Request("staff_elena"));
            Assert.IsTrue(state.IsPending);
            Assert.AreEqual("staff_elena", state.PendingStaffId);
            state.Cancel();
            Assert.IsFalse(state.IsPending);
            Assert.AreEqual("", state.Confirm(), "iptalden sonra onay işten çıkarmaz");

            Assert.IsTrue(state.Request("staff_hassan"));
            Assert.AreEqual("staff_hassan", state.Confirm(), "onayda mevcut davranış çağrılır");
            Assert.IsFalse(state.IsPending);
            Assert.AreEqual("", state.Confirm(), "onay tek kullanımlık");

            Assert.AreEqual("FIRE STAFF?", StaffPanel.FireConfirmTitleText);
            Assert.AreEqual("Fire", StaffPanel.FireConfirmConfirmLabel);
            Assert.AreEqual("Cancel", StaffPanel.FireConfirmCancelLabel);
            string message = StaffPanel.BuildFireConfirmMessage("Elena");
            StringAssert.Contains("Elena", message);
            StringAssert.Contains("can't be undone", message);
            StringAssert.Contains("this staff member", StaffPanel.BuildFireConfirmMessage(" "));
        }

        // ------------------------------------------------------------ HCI18-14 Barbut

        [Test]
        public void Barbut_PromptKeepsRuleDuringHand_AndButtonsShowPayout()
        {
            Assert.AreEqual("Under 7 · pays 2×", StreetMiniTableView.CrapsUnderLabel);
            Assert.AreEqual("Over 7 · pays 2×", StreetMiniTableView.CrapsOverLabel);
            Assert.LessOrEqual(EstimateWidth(StreetMiniTableView.CrapsUnderLabel, StreetMiniTableLayout.GuessFontSize),
                StreetMiniTableLayout.UnderButton.Width - 50f);
            Assert.LessOrEqual(EstimateWidth(StreetMiniTableView.CrapsOverLabel, StreetMiniTableLayout.GuessFontSize),
                StreetMiniTableLayout.OverButton.Width - 50f);

            string rule = StreetPlayPanel.CrapsRulePrompt;
            StringAssert.Contains("2×", rule);
            StringAssert.Contains("a 7 refunds", rule);
            StringAssert.DoesNotContain("2x", rule);
            Assert.AreEqual(rule, StreetPlayPanel.CrapsPrompt("", false));

            string preHandChosen = StreetPlayPanel.CrapsPrompt(StreetCrapsSession.GuessUnder, false);
            StringAssert.Contains("Under 7", preHandChosen);
            StringAssert.Contains("2×", preHandChosen);
            StringAssert.Contains("7 refunds", preHandChosen);
            StringAssert.Contains("START HAND", preHandChosen);

            string openNone = StreetPlayPanel.CrapsPrompt("", true);
            StringAssert.Contains("2×", openNone);
            StringAssert.Contains("7 refunds", openNone);
            StringAssert.Contains("roll", openNone.ToLowerInvariant());

            string openUnder = StreetPlayPanel.CrapsPrompt(StreetCrapsSession.GuessUnder, true);
            StringAssert.Contains("Under 7", openUnder);
            StringAssert.Contains("2×", openUnder);
            StringAssert.Contains("7 refunds", openUnder);
            StringAssert.Contains("roll", openUnder.ToLowerInvariant());

            string openOver = StreetPlayPanel.CrapsPrompt(StreetCrapsSession.GuessOver, true);
            StringAssert.Contains("Over 7", openOver);
            StringAssert.Contains("2×", openOver);
            StringAssert.Contains("7 refunds", openOver);

            string[] prompts = { rule, preHandChosen, openNone, openUnder, openOver };
            for (int i = 0; i < prompts.Length; i++)
            {
                Assert.LessOrEqual(EstimateWidth(prompts[i], 24f), 560f - 16f, prompts[i]);
            }
        }

        // ------------------------------------------------------------ R6-05 High Card + Shell

        [Test]
        public void HighCardResult_ShowsChosenDirectionAndDrawnCard()
        {
            Assert.AreEqual("Higher than 7 · Drawn Jack",
                StreetPlayPanel.HighCardResultLead(HighCardSession.ActionGuessHigh, 7, 11));
            Assert.AreEqual("Lower than King · Drawn Queen",
                StreetPlayPanel.HighCardResultLead(HighCardSession.ActionGuessLow, 13, 12));

            var won = new MiniGameRoundResult
            {
                Kind = GameKind.HighCard, Bet = 10, GrossPayout = 11, NetProfit = 1,
                Outcome = MiniGameOutcome.Won
            };
            Assert.AreEqual("Higher than 7 · Drawn Jack · Won · payout $11 · net +$1",
                StreetPlayPanel.FormatHandResultText(won, GameKind.HighCard,
                    HighCardSession.ActionGuessHigh, 7, 11));

            var lost = new MiniGameRoundResult
            {
                Kind = GameKind.HighCard, Bet = 25, GrossPayout = 0, NetProfit = -25,
                Outcome = MiniGameOutcome.Lost
            };
            string line = StreetPlayPanel.FormatHandResultText(lost, GameKind.HighCard,
                HighCardSession.ActionGuessLow, 13, 12);
            Assert.AreEqual("Lower than King · Drawn Queen · Lost · payout $0 · net -$25", line);
            Assert.LessOrEqual(EstimateWidth(line, StreetMiniTableLayout.ResultFontSize),
                StreetMiniTableLayout.ResultText.Width - 8f, "High Card sonuç satırı kutuya sığar");
        }

        [Test]
        public void Shell_ResultAndPayoutCard_ClearWrongCupAndEmptyCup()
        {
            var lost = new MiniGameRoundResult
            {
                Kind = GameKind.ShellGame, Bet = 30, GrossPayout = 0, NetProfit = -30,
                Outcome = MiniGameOutcome.Lost
            };
            Assert.AreEqual("Wrong cup · lost $30 · payout $0 · net -$30",
                StreetPlayPanel.FormatHandResultText(lost, GameKind.ShellGame, "pick_1", -1, -1));

            var won = new MiniGameRoundResult
            {
                Kind = GameKind.ShellGame, Bet = 30, GrossPayout = 95, NetProfit = 65,
                Outcome = MiniGameOutcome.Won
            };
            Assert.AreEqual("Right cup · won $65 · payout $95 · net +$65",
                StreetPlayPanel.FormatHandResultText(won, GameKind.ShellGame, "pick_2", -1, -1));

            Assert.AreEqual("Empty cup — the pearl was under cup 2.",
                StreetMiniTableView.ShellOutcomePrompt(false, 1));
            Assert.AreEqual("You picked the pearl! Cup 2 pays.",
                StreetMiniTableView.ShellOutcomePrompt(true, 1));
            StringAssert.DoesNotContain("Pick a cup", StreetMiniTableView.ShellOutcomePrompt(false, 1));
            StringAssert.DoesNotContain("Pick a cup", StreetMiniTableView.ShellOutcomePrompt(true, 1));

            Assert.AreEqual("Pays 3.15×", StreetMiniTableLayout.ShellInfoValues[1]);
            Assert.AreEqual("Pays 0×", StreetMiniTableLayout.ShellInfoValues[2]);
            StringAssert.Contains("Right cup", StreetMiniTableLayout.ShellInfoLabels[1]);
            StringAssert.Contains("Wrong cup", StreetMiniTableLayout.ShellInfoLabels[2]);
        }

        // ------------------------------------------------------------ biçim: kültürden bağımsız

        [Test]
        public void NumberFormatting_IsInvariantUnderTurkishCulture()
        {
            CultureInfo oldCulture = CultureInfo.CurrentCulture;
            CultureInfo oldUiCulture = CultureInfo.CurrentUICulture;
            try
            {
                CultureInfo tr = CultureInfo.GetCultureInfo("tr-TR");
                CultureInfo.CurrentCulture = tr;
                CultureInfo.CurrentUICulture = tr;

                Assert.AreEqual("$1,234", HudTextFormatter.FormatCash(1234));
                Assert.AreEqual("-$1,234", HudTextFormatter.FormatCash(-1234));
                Assert.AreEqual("+$1,234", HudTextFormatter.FormatSignedCash(1234));
                Assert.AreEqual("×1.91", HudTextFormatter.FormatMultiplier(1.91f));
                Assert.AreEqual("×13.39", HudTextFormatter.FormatMultiplier(13.39f));
                Assert.AreEqual("Pot ×1.00", HudTextFormatter.FormatPot(1f));
                Assert.AreEqual("2×", HudTextFormatter.FormatTimes(2f));
                Assert.AreEqual("3.15×", HudTextFormatter.FormatTimes(3.15f));
                Assert.AreEqual("pays 2×", HudTextFormatter.FormatPays(2f));
                Assert.AreEqual("+0.2", HudTextFormatter.FormatReputationRatingDelta(4f));
                Assert.AreEqual("4.8", HudTextFormatter.FormatReputationDecimal(96f));
                Assert.AreEqual("+1.50", HudTextFormatter.FormatSignedFloat(1.5f, 2));

                StringAssert.Contains("2×", StreetPlayPanel.CrapsRulePrompt);
                Assert.IsFalse(StreetPlayPanel.CrapsRulePrompt.Contains("2,"),
                    "çarpan ondalık virgülle basılmamalı");

                var won = new MiniGameRoundResult
                {
                    Kind = GameKind.ShellGame, Bet = 30, GrossPayout = 95, NetProfit = 65,
                    Outcome = MiniGameOutcome.Won
                };
                Assert.AreEqual("Right cup · won $65 · payout $95 · net +$65",
                    StreetPlayPanel.FormatHandResultText(won, GameKind.ShellGame, "pick_2", -1, -1));
            }
            finally
            {
                CultureInfo.CurrentCulture = oldCulture;
                CultureInfo.CurrentUICulture = oldUiCulture;
            }
        }

        // ------------------------------------------------------------ copy / terminoloji

        [Test]
        public void Terminology_VisibleNames_AreConsistent_KeysUnchanged()
        {
            List<ItemCatalogEntry> items = ItemCatalogDefaults.CreateAll();
            ItemCatalogEntry streetTable = items.Find(i => i.Data.Id == "street_craps_table");
            ItemCatalogEntry wheel = items.Find(i => i.Data.Id == "wheel_of_fortune");
            Assert.IsNotNull(streetTable);
            Assert.IsNotNull(wheel);
            Assert.AreEqual("Barbut Table", streetTable.Data.DisplayNameEn);
            Assert.AreEqual("Prize Wheel", wheel.Data.DisplayNameEn);
            Assert.AreEqual("Barbut Table", MiniGameDefaults.CrapsTable().DisplayNameEn);
            Assert.AreEqual("Prize Wheel", MiniGameDefaults.Wheel().DisplayNameEn);
            Assert.AreEqual("wheel_of_fortune", MiniGameDefaults.Wheel().Id, "kod anahtarı değişmez");
            Assert.AreEqual("street_craps_table", streetTable.Data.Id, "kod anahtarı değişmez");

            List<MilestoneDefinitionData> milestones = MilestoneDefinitions.CreateWave1Milestones();
            MilestoneDefinitionData clean = milestones.Find(m => m.Id == MilestoneDefinitions.IdStreetCheats3);
            Assert.IsNotNull(clean);
            Assert.AreEqual("Clean Getaway", clean.DisplayNameEn);
            StringAssert.Contains("3 street cheats without getting caught", clean.DescriptionEn);
            Assert.AreEqual(1, clean.RewardCheatSkill);

            List<NecmiTutorialStep> steps = NecmiDialogueCatalog.CreateDefaultSteps();
            NecmiTutorialStep pick = steps.Find(s => s.Id == "pick_spot");
            Assert.IsNotNull(pick);
            Assert.AreEqual(
                "See those corners? High card, Hi-Lo, Barbut, shells. Pick one and step up like you own the pavement.",
                pick.TextEn);

            Assert.AreEqual("Riza", EventsDefinitionMapper.SpeakerNameForPortrait("tefeci_riza"));
            EventCard riza = AssetDatabase.LoadAssetAtPath<EventCard>(
                "Assets/_Project/ScriptableObjects/Events/decision_loan_shark_collectors_at_door.asset");
            Assert.IsNotNull(riza, "Riza olay asset'i bulunmalı");
            Assert.AreEqual("Riza", riza.SpeakerNameEn);
            StringAssert.Contains("Riza's money", riza.BodyEn);
            Assert.IsFalse(riza.BodyEn.Contains("Tefeci"), "Tefeci Riza ekranda kalmamalı");

            EventCard hasan = AssetDatabase.LoadAssetAtPath<EventCard>(
                "Assets/_Project/ScriptableObjects/Events/decision_hasan_amca_again.asset");
            Assert.IsNotNull(hasan, "Hasan Amca olay asset'i bulunmalı");
            StringAssert.Contains("Uncle Hasan", hasan.BodyEn);
            Assert.AreEqual("Hasan Amca", EventsDefinitionMapper.SpeakerNameForPortrait("hasan_amca"));
        }

        [Test]
        public void LuckyTonyNickname_IsNotRepeated_WhenItMatchesDisplayName()
        {
            var draft = new CharacterCreationDraft { DisplayName = "Lucky Tony", Nickname = "Tony" };
            Assert.AreEqual("Lucky Tony", CharacterCreationPanel.FormatIdentityPlateName(draft));
            string summary = CharacterCreationPanel.FormatSummaryLine(draft);
            StringAssert.StartsWith("Lucky Tony · ", summary);
            Assert.IsFalse(summary.Contains("\"Tony\""), "ad içindeki takma ad tekrar edilmez");
            draft.Nickname = "Fingers";
            Assert.AreEqual("Lucky Tony \"Fingers\"", CharacterCreationPanel.FormatIdentityPlateName(draft));
        }

        [Test]
        public void ReportOps_UnpaidWagesRowAndCarriedNote_Readable_WithoutMathChange()
        {
            var report = new NightReport
            {
                NightNumber = 3,
                GrossGamingRevenue = 669,
                Expenses = new ExpenseBreakdown { Rent = 20, Wages = 0, Electricity = 15 },
                WagesDue = 142,
                OtherCashDelta = -40000
            };
            report.NetProfit = 669 - (20 + 0 + 15 + 40000);
            List<NightReportPanel.ReportRow> expenses = NightReportPanel.BuildExpenseRows(report);
            int unpaidIndex = expenses.FindIndex(r => r.Label == "Wages (unpaid)");
            Assert.GreaterOrEqual(unpaidIndex, 0, "ödenmeyen maaş satırı 'Wages (unpaid)' olarak açıklanır");
            NightReportPanel.ReportRow unpaid = expenses[unpaidIndex];
            Assert.AreEqual("$0", unpaid.Value);
            Assert.AreEqual(0, unpaid.Amount);
            Assert.AreEqual(40035, NightReportPanel.SumAmounts(expenses));
            Assert.AreEqual("wages", NightReportPanel.RowIconKey("Wages (unpaid)", true));

            string notes = NightReportPanel.FormatReportNotes(report, null, new GameState());
            StringAssert.Contains("Unpaid wages (carried): -$142", notes);
            Assert.IsFalse(notes.Contains("Unpaid wages: -$142"), "eski belirsiz etiket kalmaz");
            StringAssert.Contains("Wages (unpaid): $0", NightReportPanel.FormatVenueReport(report));

            var street = new StreetNightReport
            {
                NecmiOddJobCash = 30,
                NetChangeTonight = 30,
                CashAfter = 230,
                HandsPlayedTonight = 6
            };
            NightReportPanel.BuildStreetRows(street, out List<NightReportPanel.ReportRow> income,
                out List<NightReportPanel.ReportRow> streetExpenses);
            Assert.IsTrue(income.Exists(r => r.Label == "Kara Necmi's odd jobs" && r.Value == "+$30"),
                "sokak raporu satırı Kara Necmi'nin tam adını kullanır");
            string streetNotes = NightReportPanel.BuildStreetReportNotes(street);
            StringAssert.Contains("Kara Necmi's odd jobs: paid after 6+ street hands tonight.", streetNotes);
            string streetBody = NightReportPanel.FormatStreetReport(street);
            StringAssert.Contains("Kara Necmi's odd jobs:", streetBody);
            Assert.IsFalse(streetBody.Contains("Necmi odd jobs"));
        }
    }
}
