using HouseEdge.Core.Contracts;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests.UXDEF
{
    /// <summary>
    /// QA18 A11Y ucuz paket dalgası (A11Y18-03/04/05/06): renk sabitleri için
    /// WCAG göreli parlaklık kontrastları, 1080 tabanı tipografi alt sınırları
    /// ve 44×44 hedef / taşma denetimleri. Saf sabit testleri — sahne gerekmez.
    /// </summary>
    [TestFixture]
    public class A11yCheapWaveTests
    {
        private static void AssertContrast(Color fg, Color bg, float min, string label)
        {
            float ratio = UiTheme.ContrastRatio(fg, bg);
            Assert.GreaterOrEqual(ratio, min,
                label + " kontrast " + ratio.ToString("0.00") + " < " + min.ToString("0.00"));
        }

        private static Color DisabledGreenBackground()
        {
            return new Color(
                UiTheme.Green500.r * StreetMiniTableView.DisabledGreenTint.r,
                UiTheme.Green500.g * StreetMiniTableView.DisabledGreenTint.g,
                UiTheme.Green500.b * StreetMiniTableView.DisabledGreenTint.b, 1f);
        }

        // ------------------------------------------------------------ A11Y18-04 sokak masası

        [Test]
        public void A11y04_StartHandCheatAndDisabledAction_MeetContrast()
        {
            Assert.AreEqual(UiTheme.Green700, StreetMiniTableView.StartHandActiveBodyColor,
                "START HAND düz koyu yeşil gövde (gloss sprite yok)");
            Assert.AreEqual(UiTheme.Cream100, StreetMiniTableView.StartHandActiveForeground);
            AssertContrast(StreetMiniTableView.StartHandActiveForeground,
                StreetMiniTableView.StartHandActiveBodyColor, 4.5f, "START HAND aktif krem/koyu yeşil");
            AssertContrast(StreetMiniTableView.DisabledActionForeground,
                StreetMiniTableView.StartHandDisabledBodyColor, 4.5f, "START HAND pasif etiket");

            Assert.AreEqual(UiTheme.Red700, StreetMiniTableView.CheatActiveBodyColor,
                "CHEAT düz koyu kırmızı (gloss şeridi metnin arkasından geçmez)");
            AssertContrast(UiTheme.Cream100, StreetMiniTableView.CheatActiveBodyColor, 4.5f,
                "CHEAT krem/koyu kırmızı");

            // Pasif Roll dice: açık etiket + kilit metni ön eki.
            Assert.GreaterOrEqual(StreetMiniTableView.LockedActionPrefix.IndexOf("Lock", System.StringComparison.Ordinal), 0);
            AssertContrast(StreetMiniTableView.DisabledActionForeground, DisabledGreenBackground(), 4.5f,
                "pasif Roll dice etiketi");
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(StreetMiniTableView.DisabledActionForeground,
                DisabledGreenBackground()), 3f, "pasif etiket ≥3:1");
        }

        [Test]
        public void A11y04_StreetInfoLineAndShellInfoCards_MeetContrast()
        {
            Assert.AreEqual(UiTheme.Light100, StreetMiniTableView.InfoForeground,
                "bilgi satırı Light100 / Cream100");
            AssertContrast(StreetMiniTableView.InfoForeground, UiTheme.Navy800, 7f, "bilgi satırı / Navy800");
            AssertContrast(StreetMiniTableView.InfoForeground, UiTheme.Navy900, 7f, "bilgi satırı / Navy900");
            AssertContrast(StreetMiniTableView.InfoForeground, UiTheme.Felt700, 4.5f, "bilgi satırı / çuha");

            Color cardCream = UiTheme.Hex("F5EAD2");
            Color measuredCard = UiTheme.Hex("EDDFC2");
            Color measuredValueCard = UiTheme.Hex("E5D7BE");
            Assert.AreEqual(UiTheme.Hex("4A3F32"), MiniTableTheme.InfoCardLabelInk);
            Assert.AreEqual(UiTheme.Hex("175E3A"), MiniTableTheme.InfoCardPositiveInk);
            AssertContrast(MiniTableTheme.InfoCardLabelInk, cardCream, 7f, "ShellInfo etiketi / krem kart");
            AssertContrast(MiniTableTheme.InfoCardLabelInk, measuredCard, 7f, "ShellInfo etiketi / ölçülen kart");
            AssertContrast(MiniTableTheme.InfoCardInk, measuredValueCard, 7f, "ShellInfo değeri / ölçülen kart");
            AssertContrast(MiniTableTheme.InfoCardPositiveInk, measuredValueCard, 4.5f,
                "3.15× koyu yeşil / ölçülen kart");
            AssertContrast(MiniTableTheme.InfoCardPositiveInk, cardCream, 4.5f, "3.15× / krem kart");
            AssertContrast(UiTheme.Red700, measuredValueCard, 4.5f, "Pays 0× kırmızı / kart");

            Assert.AreEqual(18f, StreetMiniTableLayout.ShellInfoValueFontSize, 0.01f);
            Assert.AreEqual(18f, StreetMiniTableLayout.ShellInfoLabelFontSize, 0.01f);
            Assert.AreEqual(18f, MiniTableTheme.InfoCardValueFontSize, 0.01f);
            Assert.AreEqual(18f, MiniTableTheme.InfoCardLabelFontSize, 0.01f);
        }

        // ------------------------------------------------------------ A11Y18-05 ikincil kontrastlar

        [Test]
        public void A11y05_NewspaperSoftInk_SaveDate_Ranking_Wardrobe_AndFooter_MeetContrast()
        {
            Assert.AreEqual(UiTheme.Hex("4A3E3A"), UiTheme.PaperSoftInk);
            AssertContrast(UiTheme.PaperSoftInk, UiTheme.Paper100, 7f, "gazete ikincil mürekkep / kâğıt");
            AssertContrast(UiTheme.PaperSoftInk, UiTheme.Hex("F2EAD6"), 7f, "gazete caption / kâğıt");
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(UiTheme.PaperSoftInk, UiTheme.Paper100), 8f);

            Assert.AreEqual(UiTheme.ModalBodyText, SaveSlotsPanel.DateColor, "kayıt tarihi #D8E0E6");
            AssertContrast(SaveSlotsPanel.DateColor, SaveSlotsPanel.AutosaveSurface, 7f, "kayıt tarihi / autosave");
            AssertContrast(SaveSlotsPanel.DateColor, UiTheme.Navy700, 7f, "kayıt tarihi / kart zemini");
            AssertContrast(SaveSlotsPanel.DateColor, SaveSlotsPanel.EmptySurface, 7f, "kayıt tarihi / boş zemin");

            Assert.AreEqual(UiTheme.Cream100, RankingPanel.EmptyPlayerNameColor,
                "sıralama seçili satır metni Cream100");
            AssertContrast(RankingPanel.EmptyPlayerNameColor, RankingPanel.SelectedPlayerRowComposedSurface,
                4.5f, "sıralama seçili satır / ölçülen zemin");
            Assert.GreaterOrEqual(UiTheme.ContrastRatio(RankingPanel.EmptyPlayerNameColor,
                RankingPanel.SelectedPlayerRowComposedSurface), 6f);

            Assert.AreEqual(UiTheme.Light100, WardrobeShopPanel.LockedRowNameColor,
                "gardırop kilitli satır adı Light100");
            AssertContrast(WardrobeShopPanel.LockedRowNameColor, WardrobeShopPanel.SelectedLockedRowComposedSurface,
                4.5f, "gardırop kilitli seçili satır / ölçülen zemin");

            AssertContrast(UiTheme.Ink900, UiTheme.Cream100, 7f, "ayar footer metni / açık zemin");

            AssertContrast(PlanPanelSkin.ReadinessOkMedal, PlanPanelSkin.ReadinessOkBack, 4.5f,
                "PLAN hazır madalyonu");
            AssertContrast(PlanPanelSkin.ReadinessWarnMedal, PlanPanelSkin.ReadinessWarnBack, 4.5f,
                "PLAN uyarı madalyonu");
            AssertContrast(Color.white, PlanPanelSkin.ReadinessOkMedal, 3f, "PLAN hazır ikonu");
            AssertContrast(Color.white, PlanPanelSkin.ReadinessWarnMedal, 3f, "PLAN uyarı ikonu");
            Assert.AreEqual(UiTheme.Hex("1B6E45"), PlanPanelSkin.ReadinessOkMedal);
            Assert.AreEqual(UiTheme.Hex("8A4B00"), PlanPanelSkin.ReadinessWarnMedal);
        }

        [Test]
        public void A11y05_ToggleClosedTrackEdge_IsVisibleOnPanel()
        {
            Assert.That(UiToggleSwitch.TrackEdgeColor.a, Is.EqualTo(0.55f).Within(0.001f),
                "kapalı ray kenarlığı Cream100 %55");
            Assert.That(UiToggleSwitch.EdgeWidth, Is.EqualTo(1.5f).Within(0.001f));
            Color composited = Color.Lerp(UiTheme.Navy800, UiToggleSwitch.TrackEdgeColor,
                UiToggleSwitch.TrackEdgeColor.a);
            AssertContrast(composited, UiTheme.Navy800, 3f, "toggle kenarlığı / panel");
            Color edgeOnTrack = Color.Lerp(UiToggleSwitch.OffTrackColor, UiToggleSwitch.TrackEdgeColor,
                UiToggleSwitch.TrackEdgeColor.a);
            AssertContrast(edgeOnTrack, UiToggleSwitch.OffTrackColor, 3f, "krem kenarlık / kapalı ray");
        }

        // ------------------------------------------------------------ A11Y18-03 tipografi + taşma

        [Test]
        public void A11y03_CriticalTextBasesRaised_AndBoxesFitLineHeight()
        {
            // Sokak
            Assert.That(StreetMiniTableLayout.InfoFontSize, Is.InRange(16f, 18f));
            Assert.That(StreetMiniTableLayout.SubtitleFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(StreetMiniTableLayout.ShellInfoValueFontSize, Is.GreaterThanOrEqualTo(18f));
            Assert.That(StreetMiniTableLayout.ShellInfoLabelFontSize, Is.GreaterThanOrEqualTo(18f));
            Assert.That(StreetMiniTableLayout.InfoText.Height, Is.GreaterThanOrEqualTo(
                StreetMiniTableLayout.InfoFontSize * 1.2f), "bilgi satırı kutusu 18 px satır yüksekliğine yeter");

            // Karar kartı
            Assert.That(DecisionEventCard.ChoiceEffectFontSize, Is.InRange(16f, 17f));
            Assert.That(DecisionEventCard.ChoiceEffectFontSizeMin, Is.GreaterThanOrEqualTo(16f));
            Assert.That(DecisionEventCard.CategoryFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(DecisionEventCard.BodyFontSizeMin, Is.GreaterThanOrEqualTo(16f));
            Assert.That(DecisionEventCard.ChoiceTitleFontSizeMin, Is.GreaterThanOrEqualTo(16f));

            // PLAN
            Assert.That(BuildCatalogRules.PrimaryTabFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(BuildCatalogRules.SecondaryTabFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(BuildCatalogRules.ChipLabelFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(BuildCatalogRules.CardBadgeFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(BuildCatalogRules.CardEffectFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(BuildCatalogRules.CardUpkeepFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(BuildCatalogRules.ContextFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(BuildCatalogRules.ContextChipFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(BuildCatalogRules.FixedCostsFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(BuildCatalogRules.CardTextMinSize, Is.GreaterThanOrEqualTo(16f));
            // Satır yükseklikleri 16 px Barlow (×1.2) satırına yeter — taşma/kesme yok.
            Assert.GreaterOrEqual(BuildCatalogRules.CardEffectChipHeight, BuildCatalogRules.CardEffectFontSize * 1.2f);
            Assert.GreaterOrEqual(BuildCatalogRules.CardBadgeHeight, BuildCatalogRules.CardBadgeFontSize * 1.2f);
            Assert.GreaterOrEqual(BuildCatalogRules.ContextChipHeight, BuildCatalogRules.ContextChipFontSize * 1.2f);
            Assert.GreaterOrEqual(BuildCatalogRules.ContextRowHeight, BuildCatalogRules.ContextFontSize * 1.2f);
            Assert.GreaterOrEqual(BuildCatalogRules.ChipHeight, BuildCatalogRules.ChipLabelFontSize * 1.2f);
            Assert.GreaterOrEqual(BuildCatalogRules.FixedCostsHeight, BuildCatalogRules.FixedCostsFontSize * 1.2f);
            Assert.GreaterOrEqual(BuildCatalogRules.CardNameHeight, BuildCatalogRules.CardNameFontSize * 1.2f);
            Assert.GreaterOrEqual(BuildCatalogRules.CardPriceHeight, BuildCatalogRules.CardPriceFontSize * 1.2f);

            // HUD / toast / personel / gardırop / tutorial
            Assert.That(HudLayout.ObjectivesRowFontSize, Is.GreaterThanOrEqualTo(18f));
            Assert.That(HudLayout.ObjectivesRowFontSizeMin, Is.GreaterThanOrEqualTo(16f));
            Assert.That(HudLayout.ObjectivesRowTextHeight,
                Is.GreaterThanOrEqualTo(HudLayout.ObjectivesRowFontSize * 1.2f - 0.01f));
            Assert.That(HudLayout.ToastRowFontSizeMin, Is.InRange(14f, 16f));
            Assert.That(StaffPanel.RowBodyFontSize, Is.GreaterThanOrEqualTo(18f));
            Assert.That(StaffPanel.CandidateBodyFontSize, Is.GreaterThanOrEqualTo(18f));
            Assert.That(WardrobeShopPanel.DetailDescFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(WardrobeShopPanel.DetailPrestigeHelpFontSizeMin, Is.GreaterThanOrEqualTo(14f));
            Assert.That(WardrobeShopPanel.DetailListHintFontSizeMin, Is.GreaterThanOrEqualTo(16f));
            Assert.That(TutorialController.HintFontSize, Is.GreaterThanOrEqualTo(16f));
            Assert.That(TutorialController.HintFontSizeMin, Is.GreaterThanOrEqualTo(16f));
            Assert.LessOrEqual(TutorialController.HintFontSizeMin, TutorialController.HintFontSize);
        }

        [Test]
        public void A11y03_TutorialHintWrapsAndFitsWithoutTruncation()
        {
            // Eski Truncate + 500×56 kutu yerine 60 px yüksek kutu, 16 px tabanla 3 satır sığar.
            Assert.That(TutorialController.HintRectHeight, Is.GreaterThanOrEqualTo(TutorialController.HintFontSizeMin * 1.2f * 3f - 0.5f),
                "ipucu 3 satırı kesmeden alır");
            Assert.That(TutorialController.HintRectTop + TutorialController.HintRectHeight, Is.LessThanOrEqualTo(76f),
                "ipucu gövde metnine (y=76) binmez");
            Assert.That(TutorialController.HintRectWidth, Is.GreaterThan(0f));
        }

        // ------------------------------------------------------------ A11Y18-06 hedef boyutları

        [Test]
        public void A11y06_TargetsMeet44px_AndLayoutsStayDisjoint()
        {
            Assert.AreEqual(44f, UiTheme.MinTouchTarget, 0.001f);

            // Sokak
            Assert.AreEqual(44f, StreetMiniTableLayout.CloseButton.Width, 0.01f);
            Assert.AreEqual(44f, StreetMiniTableLayout.CloseButton.Height, 0.01f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.StartHandButton.Height, 44f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.CheatButton.Height, 44f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.BetMinusButton.Width, 44f);
            Assert.GreaterOrEqual(StreetMiniTableLayout.BetMinusButton.Height, 44f);

            // PLAN X, toggle, sekmeler ve dikey bantlar
            Assert.AreEqual(44f, HudLayout.PlanCloseButtonWidth, 0.01f);
            Assert.AreEqual(44f, HudLayout.PlanCloseButtonHeight, 0.01f);
            Assert.AreEqual(48f, HudLayout.PlanToggleHeight, 0.01f);
            Assert.GreaterOrEqual(BuildCatalogRules.PrimaryTabHeight, 44f);
            Assert.GreaterOrEqual(BuildCatalogRules.SecondaryTabHeight, 44f);
            float primaryRow2Top = BuildCatalogRules.PrimaryTabsTop + BuildCatalogRules.PrimaryTabHeight
                + BuildCatalogRules.PrimaryRowGap;
            float primaryRow2Bottom = primaryRow2Top + BuildCatalogRules.PrimaryTabHeight;
            Assert.LessOrEqual(primaryRow2Bottom, BuildCatalogRules.SecondaryTabsTop + 0.01f,
                "ana sekmeler alt sekmelere binmez");
            Assert.LessOrEqual(BuildCatalogRules.SecondaryTabsTop + BuildCatalogRules.SecondaryTabHeight,
                BuildCatalogRules.ViewportTop + 0.01f, "alt sekmeler viewport'a binmez");
            Assert.LessOrEqual(BuildCatalogRules.ViewportTop + BuildCatalogRules.ViewportHeight,
                BuildCatalogRules.FooterTop + 0.01f, "viewport footer'a binmez");
            Assert.AreEqual(BuildCatalogRules.ViewportTop + BuildCatalogRules.ViewportHeight,
                BuildCatalogRules.ViewportTop + 4f + BuildCatalogRules.GridHeight(4), 0.01f,
                "4 kartlık ızgara viewport'a tam sığar");
            Assert.LessOrEqual(BuildCatalogRules.FooterTop + BuildCatalogRules.FooterHeight,
                BuildCatalogRules.PanelHeight - 4f + 0.01f, "footer panel içinde kalır");
            Assert.LessOrEqual(BuildCatalogRules.StatusTop + BuildCatalogRules.StatusHeight,
                BuildCatalogRules.PrimaryTabsTop + 0.01f);
            Assert.LessOrEqual(BuildCatalogRules.FixedCostsTop + BuildCatalogRules.FixedCostsHeight,
                BuildCatalogRules.ContextRowTop + 0.01f);
            Assert.LessOrEqual(BuildCatalogRules.ContextRowTop + BuildCatalogRules.ContextRowHeight,
                BuildCatalogRules.StatusHeight + 0.01f);

            // Ayarlar
            Assert.IsTrue(PauseSettingsPanel.ContentFits(), "ayar paneli yeni 44 px satırlarla sığıyor");
            Assert.AreEqual(44f, PauseSettingsPanel.SliderRowHeight, 0.01f);
            Assert.AreEqual(44f, PauseSettingsPanel.ToggleRowHeight, 0.01f);
            Assert.AreEqual(44f, PauseSettingsPanel.BackToMenuHeight, 0.01f);
            for (int i = 0; i < 2; i++)
            {
                Rect row = PauseSettingsPanel.ToggleRowRect(i);
                Rect track = PauseSettingsPanel.ToggleSwitchRect(i);
                Assert.GreaterOrEqual(row.height, 44f, "toggle satırı tıklanabilir 44 px");
                Assert.AreEqual(56f, track.width, 0.01f);
                Assert.AreEqual(32f, track.height, 0.01f);
                Assert.GreaterOrEqual(PauseSettingsPanel.SliderKnobOuter, 28f);
                Assert.LessOrEqual(PauseSettingsPanel.SliderKnobOuter, 32f);
            }
            Assert.LessOrEqual(PauseSettingsPanel.ToggleRowRect(0).yMax + 0.01f,
                PauseSettingsPanel.ResolutionCardTop, "tam ekran satırı çözünürlük kartlarına binmez");
            Assert.LessOrEqual(PauseSettingsPanel.SliderRowRect(0).yMax + 0.01f,
                PauseSettingsPanel.SliderLabelRect(1).yMin, "1. slider satırı 2. etikete binmez");

            // Gardırop / personel / karar / kayıt / tutorial
            Assert.GreaterOrEqual(WardrobeShopPanel.CategoryTabHeight, 44f);
            Assert.GreaterOrEqual(WardrobeShopPanel.CloseButtonHeight, 44f);
            Assert.GreaterOrEqual(WardrobeShopPanel.ButtonHeight, 44f);
            Assert.GreaterOrEqual(StaffPanel.CardActionHeight, 44f);
            Assert.GreaterOrEqual(StaffPanel.RefreshButtonHeight, 44f);
            Assert.GreaterOrEqual(StaffPanel.CandidateHireHeight, 44f);
            Assert.GreaterOrEqual(StaffPanel.AssignmentRowHeight, 44f);
            Assert.GreaterOrEqual(DecisionEventCard.CloseSize, 44f);
            Assert.GreaterOrEqual(SaveSlotsPanel.CardButtonHeight, 44f);
            Assert.GreaterOrEqual(SaveSlotsPanel.CloseButtonHeight, 44f);
            Assert.GreaterOrEqual(TutorialController.CompactButtonHeight, 44f);
            Assert.GreaterOrEqual(TutorialController.NextButtonHeight, 44f);
            Assert.GreaterOrEqual(TutorialController.SkipButtonHeight, 44f);
            Assert.GreaterOrEqual(TutorialController.CompactButtonWidth, 44f);

            // 720p türetmesi: 1080'de ≥36 px olan hedefler 1280×720'de ≥24 CSS px kalır.
            const float scale720 = 2f / 3f;
            Assert.GreaterOrEqual(44f * scale720, 24f, "44 px hedef 720p'de 29.3 CSS px");
            Assert.GreaterOrEqual(36f * scale720, 24f, "asgari 36 px taban 720p'de 24 CSS px");
        }
    }
}
