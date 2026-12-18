using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;

namespace HouseEdge.Tests.WP5Visual
{
    /// <summary>
    /// WP-5 görsel denetim dalgası (V60, V65, V66): Shell akışı, HUD $500 hedefi
    /// ve tek etkileşimli çip seçici için saf kural/metin/yerleşim testleri.
    /// </summary>
    [TestFixture]
    public class ShellHudChipWaveTests
    {
        // ------------------------------------------------------------ V60: Shell

        [Test]
        public void ShellPrompts_IdleMatchesStartHand_AndOutcomeReplacesPickPrompt()
        {
            Assert.AreEqual("Choose a bet and press START HAND.", StreetMiniTableView.ShellIdlePrompt);
            Assert.AreEqual("Pick a cup to lift.", StreetMiniTableView.ShellPickPrompt);
            Assert.AreEqual("Watch the cups...", StreetMiniTableView.ShellShufflePrompt);

            string win = StreetMiniTableView.ShellOutcomePrompt(true, 1);
            string lose = StreetMiniTableView.ShellOutcomePrompt(false, 1);
            StringAssert.Contains("pearl", win.ToLowerInvariant());
            StringAssert.Contains("Cup 2", win);
            StringAssert.Contains("Empty cup", lose);
            StringAssert.Contains("cup 2", lose.ToLowerInvariant());
            Assert.AreNotEqual(StreetMiniTableView.ShellPickPrompt, win, "sonuçtan sonra eski seçim ipucu kalmaz");
            Assert.AreNotEqual(StreetMiniTableView.ShellPickPrompt, lose);
            Assert.AreNotEqual(StreetMiniTableView.ShellIdlePrompt, win);
            Assert.AreNotEqual(win, lose, "kazanma ve kayıp metni ayrışır");
            Assert.LessOrEqual(EstimateWidth(win, StreetMiniTableLayout.ShellPromptFontSize),
                StreetMiniTableLayout.ShellPrompt.Width - 16f, "kazanma ipucu kutuya sığar");
            Assert.LessOrEqual(EstimateWidth(lose, StreetMiniTableLayout.ShellPromptFontSize),
                StreetMiniTableLayout.ShellPrompt.Width - 16f, "kayıp ipucu kutuya sığar");
            Assert.LessOrEqual(EstimateWidth(StreetMiniTableView.ShellIdlePrompt,
                StreetMiniTableLayout.ShellPromptFontSize), StreetMiniTableLayout.ShellPrompt.Width - 16f);
            Assert.LessOrEqual(EstimateWidth(StreetMiniTableView.ShellCaughtPrompt,
                StreetMiniTableLayout.ShellPromptFontSize), StreetMiniTableLayout.ShellPrompt.Width - 16f);
        }

        [Test]
        public void StartHandButton_NeverHidden_PreHandAndBlockedStates()
        {
            // V60: pre-hand'de (editable) ve el sırasında/kilitliyken buton görünür kalır.
            Assert.IsTrue(StreetMiniTableLayout.StartHandButtonVisible(true));
            Assert.IsTrue(StreetMiniTableLayout.StartHandButtonVisible(false));
            // HCI18-11: el açıkken buton pasif ve nedeni etikette yazar (parlak yeşil kalmaz).
            Assert.AreEqual("HAND IN PROGRESS", StreetMiniTableView.HandInProgressLabel);
            Assert.AreEqual(StreetMiniTableView.HandInProgressLabel,
                StreetPlayPanel.BlockedStartLabel(StreetMiniTableView.HandInProgressLabel));
            Assert.AreEqual(HouseEdge.Simulation.StreetGameRules.MaxHandsPerGamePerNight + "/"
                + HouseEdge.Simulation.StreetGameRules.MaxHandsPerGamePerNight + " HANDS PLAYED",
                StreetPlayPanel.BlockedStartLabel("hand_limit_reached"));
            Assert.AreEqual("NO HANDS LEFT", StreetPlayPanel.BlockedStartLabel("night_hand_limit_reached"));
            Assert.AreEqual("CLOSED TONIGHT", StreetPlayPanel.BlockedStartLabel("game_closed_tonight"));
            Assert.AreEqual("", StreetPlayPanel.BlockedStartLabel(""));
        }

        [Test]
        public void ShellIdlePrompt_IsSingleSource_AndDiffersFromPickPrompt()
        {
            // HCI18-13: el öncesi/boşta tek kaynak "Choose a bet and press START HAND.";
            // "Pick a cup to lift." yalnız el başladıktan sonra (kupalar oynanabilirken) görünür.
            Assert.AreEqual("Choose a bet and press START HAND.", StreetMiniTableView.ShellIdlePrompt);
            Assert.AreEqual("Pick a cup to lift.", StreetMiniTableView.ShellPickPrompt);
            Assert.AreNotEqual(StreetMiniTableView.ShellIdlePrompt, StreetMiniTableView.ShellPickPrompt);
            StringAssert.Contains("START HAND", StreetMiniTableView.ShellIdlePrompt);
            StringAssert.Contains("cup", StreetMiniTableView.ShellPickPrompt.ToLowerInvariant());
        }

        [Test]
        public void ShellCheatHint_ShowsActualSequence_OnScreen()
        {
            string sequence = StreetPlayPanel.ShellCheatSequence(1);
            Assert.AreEqual(4, sequence.Length, "dizi 4 tuş");
            string spaced = StreetSequenceDisplay.FormatTarget(sequence);
            string hint = StreetPlayPanel.CheatHintText(GameKind.ShellGame, 1);
            StringAssert.Contains(spaced, hint, "cheat ipucu ekranda gösterilen diziyi içerir");
            StringAssert.DoesNotContain("shown sequence", hint.ToLowerInvariant());
            Assert.LessOrEqual(EstimateWidth(hint, StreetMiniTableLayout.CheatHintFontSizeMin),
                StreetMiniTableLayout.CheatHintText.Width - 8f, "cheat ipucu satırına sığar");

            // Aynı config aynı diziyi üretir; gösterilen dizi ile klavye hedefi aynı.
            ReflexChallengeConfig config = StreetGameRules.BuildReflexConfig(GameKind.ShellGame, 1);
            Assert.AreEqual(ReflexChallengeSession.GenerateSequence(config), sequence);

            var challenge = new ReflexChallengeSession();
            challenge.Start(config, sequence);
            Assert.AreEqual(sequence, challenge.TargetSequence);
            ReflexResult perfect = challenge.Submit(new ReflexSubmission { EnteredSequence = sequence });
            Assert.AreEqual(ReflexGrade.Perfect, perfect.Grade);
            Assert.IsTrue(perfect.IsSuccess);

            // Diğer oyunların cheat ipuçları değişmez.
            StringAssert.Contains("time the bar", StreetPlayPanel.CheatHintText(GameKind.HiLo));
            StringAssert.Contains("Space", StreetPlayPanel.CheatHintText(GameKind.HighCard));
        }

        // ------------------------------------------------------------ V66: çipler

        [Test]
        public void ChipSetAndLabels_SingleSource_PassiveGoldChipIs500()
        {
            Assert.AreEqual(MiniTableTheme.BetChipCount, MiniTableTheme.BetChipValues.Length);
            Assert.AreEqual(MiniTableTheme.BetChipCount, MiniTableTheme.BetChipLabels.Length);
            Assert.AreEqual(MiniTableTheme.BetChipValues, StreetMiniTableLayout.HiLoRailChipValues);
            Assert.AreEqual(MiniTableTheme.BetChipLabels, StreetMiniTableLayout.HiLoRailChipLabels);
            Assert.AreEqual(StreetBetChips.ChipValues, StreetMiniTableLayout.HiLoRailChipValues);
            Assert.AreEqual(5, StreetBetChips.ChipValues.Length);
            Assert.AreEqual(500, StreetBetChips.ChipValues[4]);
            Assert.AreEqual("$500", MiniTableTheme.BetChipLabels[4]);
            Assert.AreNotEqual("$50", MiniTableTheme.BetChipLabels[4]);
            for (int i = 0; i < MiniTableTheme.BetChipLabels.Length; i++)
            {
                Assert.LessOrEqual(EstimateWidth(MiniTableTheme.BetChipLabels[i], MiniTableTheme.BetChipLabelFontSize),
                    MiniTableTheme.BetChipSize - 4f, "fiş etiketi " + MiniTableTheme.BetChipLabels[i] + " yüzeye sığar");
                Assert.AreEqual(i, StreetMiniTableLayout.SelectedRailChipIndex(MiniTableTheme.BetChipValues[i]));
                Assert.AreEqual(MiniTableTheme.SelectedBetChipIndex(MiniTableTheme.BetChipValues[i]),
                    StreetMiniTableLayout.SelectedRailChipIndex(MiniTableTheme.BetChipValues[i]));
            }
            // Pasiflik yalnız opaklıkla verilir (metin değişmez); sabit korunur.
            Assert.That(MiniTableTheme.BetControlDisabledAlpha, Is.InRange(0.3f, 0.5f));
            Assert.IsTrue(MiniTableTheme.IsBetChipAvailable(30, 10, 50, true));
            Assert.IsFalse(MiniTableTheme.IsBetChipAvailable(30, 500, 50, true),
                "$500 fişi sınırı aşınca pasif (opaklık) kalır");
        }

        // ------------------------------------------------------------ V65: HUD + tutorial

        [Test]
        public void HudMapGoalLine_Shows500Progress_WithMapIconAndBarParse()
        {
            string locked = GoalProgress.FormatHudMapGoal(144, 500, false);
            Assert.AreEqual("Map: $144 / $500 \u00b7 $356 to go", locked);
            Assert.AreEqual(UiGameBits.UiGameIcon.Map, UiGameBits.ObjectiveIconFor(locked),
                "harita hedefi satırı harita ikonu taşır");
            float fraction;
            bool complete;
            Assert.IsTrue(UiGameBits.TryObjectiveProgress(locked, out fraction, out complete));
            Assert.AreEqual(144f / 500f, fraction, 0.001f);
            Assert.IsFalse(complete);

            string open = GoalProgress.FormatHudMapGoal(520, 500, true);
            Assert.AreEqual("Map OPEN \u00b7 $500 reached", open);
            Assert.AreEqual(UiGameBits.UiGameIcon.Map, UiGameBits.ObjectiveIconFor(open));
            Assert.IsFalse(UiGameBits.TryObjectiveProgress(open, out fraction, out complete),
                "açık satırında ilerleme çubuğu yok (tamamlandı tiki)");
            Assert.IsTrue(complete, "Map OPEN tamamlanmış sayılır");
            Assert.LessOrEqual(EstimateWidth(locked, HudLayout.ObjectivesRowFontSizeMin),
                HudLayout.ObjectivesWidth - HudLayout.ObjectivesContentInset * 2f
                    - HudLayout.ObjectivesTextLeft - HudLayout.ObjectivesTickSize - HudLayout.ObjectivesTickRight - 4f,
                "HUD satırı 339 px karta 18→16 px otomatik küçültmeyle kesilmeden sığar");
        }

        [Test]
        public void Night2GoalTutorial_IsCompactAndDismissible()
        {
            NecmiTutorialStep chase = null;
            NecmiTutorialStep others = null;
            List<NecmiTutorialStep> steps = NecmiDialogueCatalog.CreateDefaultSteps();
            for (int i = 0; i < steps.Count; i++)
            {
                if (steps[i].Id == TutorialController.StreetGoalStepId) chase = steps[i];
                if (steps[i].Id == "pick_spot") others = steps[i];
            }
            Assert.IsNotNull(chase);
            Assert.IsNotNull(others);

            string body, hint;
            bool compact;
            TutorialController.ResolveBubbleText(SceneNames.Street, chase, NightPhase.Open,
                out body, out hint, out compact);
            Assert.IsTrue(compact, "Night 2 $500 adımı sokakta kompakttir");
            StringAssert.Contains("$500", body);
            Assert.AreEqual("", hint, "kompakt kartta alt ipucu gizlenir");

            TutorialController.ResolveBubbleText(SceneNames.Street, others, NightPhase.Open,
                out body, out hint, out compact);
            Assert.IsFalse(compact, "diğer sokak adımları tam kart kalır");

            bool dismissible = TutorialController.CompactHintDismissible(SceneNames.Street, chase);
            Assert.IsTrue(dismissible);
            Assert.IsTrue(TutorialController.ShowNextButtonFor(chase, true, dismissible), "GOT IT ile kapatılır");
            Assert.IsFalse(TutorialController.ShowSkipButtonFor(chase, true, dismissible),
                "kompakt ipuçta SKIP TUTORIAL yerine GOT IT var");
            Assert.IsFalse(TutorialController.CompactHintDismissible(SceneNames.Street, others));

            float height = HudLayout.TutorialVenueBubbleHeightFor(chase.TextEn);
            Assert.LessOrEqual(height, HudLayout.TutorialVenueBubbleMaxHeight,
                "kompakt kart en fazla 130 px yükseklikte");
            Assert.LessOrEqual(HudLayout.TutorialVenueBubbleWidth, 560f,
                "kompakt kart 860 px tam genişlik diyalogdan dar");
        }

        private static float EstimateWidth(string text, float fontSize, float spacing = 0f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float width = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') width += 0.34f;
                else if (c == '\u00b7' || c == '\u2014' || c == '\u2013') width += 0.60f;
                else if (char.IsUpper(c)) width += 0.70f;
                else if (char.IsDigit(c)) width += 0.60f;
                else width += 0.56f;
            }
            return width * fontSize + UnityEngine.Mathf.Max(0, text.Length - 1) * spacing;
        }
    }
}
