using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Tests.Fakes;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// RP-2 tema testleri: açık krem referans paleti (§6 hex birebir), WCAG AA
    /// kontrastları, 9-slice sınırları (panel 36 / buton 52 / kapsül 32 / kart 20),
    /// varyant yardımcıları, tipografi ölçeği, HUD referans yerleşimi ve
    /// çakışma denetimi (HudLayout), kısa HUD biçimleri ve yapılandırılmış
    /// rapor yardımcıları.
    /// </summary>
    public class UiThemeTests
    {
        // --- Palet (§6) ---

        [Test]
        public void PaletteHexMatchesReferenceTable()
        {
            Assert.AreEqual("#F4F1E8", UiTheme.ToHex(UiTheme.Cream100));
            Assert.AreEqual("#EEF2F4", UiTheme.ToHex(UiTheme.Cream200));
            Assert.AreEqual("#D6D0C2", UiTheme.ToHex(UiTheme.CreamLine));
            Assert.AreEqual("#1E2B3A", UiTheme.ToHex(UiTheme.Ink900));
            Assert.AreEqual("#56677A", UiTheme.ToHex(UiTheme.Ink600));
            Assert.AreEqual("#8A5E14", UiTheme.ToHex(UiTheme.InkGold));
            Assert.AreEqual("#162132", UiTheme.ToHex(UiTheme.Navy900));
            Assert.AreEqual("#1C2D3F", UiTheme.ToHex(UiTheme.Navy800));
            Assert.AreEqual("#2C3949", UiTheme.ToHex(UiTheme.Navy700));
            Assert.AreEqual("#38495C", UiTheme.ToHex(UiTheme.Navy600));
            Assert.AreEqual("#C9A45C", UiTheme.ToHex(UiTheme.GoldBorder));
            Assert.AreEqual("#F6C34E", UiTheme.ToHex(UiTheme.Gold400));
            Assert.AreEqual("#E7A24A", UiTheme.ToHex(UiTheme.Gold500));
            Assert.AreEqual("#4AB16C", UiTheme.ToHex(UiTheme.Green500));
            Assert.AreEqual("#1B6E45", UiTheme.ToHex(UiTheme.Green700));
            Assert.AreEqual("#BFE3CC", UiTheme.ToHex(UiTheme.GreenSoft));
            Assert.AreEqual("#B8413A", UiTheme.ToHex(UiTheme.Red600));
            Assert.AreEqual("#8E2A26", UiTheme.ToHex(UiTheme.Red700));
            Assert.AreEqual("#FDD67B", UiTheme.ToHex(UiTheme.Amber300));
            Assert.AreEqual("#5AA19D", UiTheme.ToHex(UiTheme.Teal500));
            Assert.AreEqual("#EFE9DA", UiTheme.ToHex(UiTheme.Paper100));
            Assert.AreEqual("#EAF0F4", UiTheme.ToHex(UiTheme.Light100));
            Assert.AreEqual("#A9B7C4", UiTheme.ToHex(UiTheme.Light400));
            Assert.AreEqual("#7ED9A0", UiTheme.ToHex(UiTheme.ModalSuccess));
            Assert.AreEqual("#FF8C73", UiTheme.ToHex(UiTheme.ModalDanger));
            Assert.AreEqual("#2A3949", UiTheme.ToHex(UiTheme.SceneSlate));
        }

        [Test]
        public void LegacyAliasesPointAtCreamTheme()
        {
            Assert.AreEqual(UiTheme.Cream100, UiTheme.PanelColor);
            Assert.AreEqual(Color.white, UiTheme.PanelTint);
            Assert.AreEqual(UiTheme.Ink900, UiTheme.TextColor);
            Assert.AreEqual(UiTheme.Ink900, UiTheme.TitleColor);
            Assert.AreEqual(UiTheme.Ink600, UiTheme.DimTextColor);
            Assert.AreEqual(UiTheme.Gold400, UiTheme.AccentGold);
            Assert.AreEqual(UiTheme.Green500, UiTheme.BarFillColor);
            Assert.AreEqual(UiTheme.CreamLine, UiTheme.BarTrackColor);
            Assert.AreEqual(UiTheme.Ink900, UiTheme.ButtonTextColor);
            Assert.AreEqual(1f, UiTheme.PanelColor.a, 0.001f);
            Assert.AreEqual(1f, UiTheme.TextColor.a, 0.001f);
        }

        [Test]
        public void ModalDimIsTranslucentSlate()
        {
            Assert.AreEqual(10f / 255f, UiTheme.ModalDimColor.r, 0.001f);
            Assert.AreEqual(16f / 255f, UiTheme.ModalDimColor.g, 0.001f);
            Assert.AreEqual(24f / 255f, UiTheme.ModalDimColor.b, 0.001f);
            Assert.AreEqual(0.62f, UiTheme.ModalDimColor.a, 0.001f);
        }

        [Test]
        public void HexParserRoundTripsAndHandlesHashAndAlpha()
        {
            Assert.AreEqual("#F6C34E", UiTheme.ToHex(UiTheme.Hex("#F6C34E")));
            Assert.AreEqual("#F6C34E", UiTheme.ToHex(UiTheme.Hex("f6c34e")));
            Color withAlpha = UiTheme.Hex("1E2B3A80");
            Assert.AreEqual(0x80 / 255f, withAlpha.a, 0.002f);
            Assert.AreEqual("#1E2B3A", UiTheme.ToHex(withAlpha));
        }

        // --- WCAG AA kontrast (>= 4.5) ---

        [Test]
        public void TextPairsMeetContrastAA()
        {
            AssertContrastAtLeast(UiTheme.Ink900, UiTheme.Cream100, 4.5f, "ink on cream");
            AssertContrastAtLeast(UiTheme.Ink600, UiTheme.Cream100, 4.5f, "muted ink on cream");
            AssertContrastAtLeast(UiTheme.InkGold, UiTheme.Cream100, 4.5f, "ink-gold on cream");
            AssertContrastAtLeast(UiTheme.SuccessTextOnCream, UiTheme.Cream100, 4.5f, "green-700 on cream");
            AssertContrastAtLeast(UiTheme.DangerTextOnCream, UiTheme.Cream100, 4.5f, "red-700 on cream");
            AssertContrastAtLeast(UiTheme.Light100, UiTheme.Navy800, 4.5f, "light on navy");
            AssertContrastAtLeast(UiTheme.Light400, UiTheme.Navy800, 4.5f, "muted light on navy");
            AssertContrastAtLeast(UiTheme.Light100, UiTheme.Navy700, 4.5f, "light on navy row");
            AssertContrastAtLeast(UiTheme.ModalSuccess, UiTheme.Navy800, 4.5f, "modal success on navy");
            AssertContrastAtLeast(UiTheme.ModalDanger, UiTheme.Navy800, 4.5f, "modal danger on navy");
            AssertContrastAtLeast(UiTheme.GoldBorder, UiTheme.Navy800, 4.5f, "gold border on navy");
            AssertContrastAtLeast(UiTheme.Ink900, UiTheme.Amber300, 4.5f, "ink on amber");
            AssertContrastAtLeast(UiTheme.Light100, UiTheme.Green700, 4.5f, "light on green-700");
        }

        [Test]
        public void ButtonTextColorsMeetContrast()
        {
            AssertContrastAtLeast(UiTheme.ButtonTextColorFor(ButtonVariant.Primary), UiTheme.Gold400, 4.5f, "primary gold");
            AssertContrastAtLeast(UiTheme.ButtonTextColorFor(ButtonVariant.Secondary), UiTheme.Cream100, 4.5f, "secondary cream");
            AssertContrastAtLeast(UiTheme.ButtonTextColorFor(ButtonVariant.Success), UiTheme.Green500, 4.5f, "success green");
            AssertContrastAtLeast(UiTheme.ButtonTextColorFor(ButtonVariant.Danger), UiTheme.Red600, 4.5f, "danger red");
            AssertContrastAtLeast(UiTheme.ButtonTextColorFor(ButtonVariant.NavySecondary), UiTheme.Navy700, 4.5f, "navy secondary");
            // Yeşil butonda metin daima koyu, kırmızıda daima krem.
            Assert.AreEqual(UiTheme.Ink900, UiTheme.ButtonTextColorFor(ButtonVariant.Success));
            Assert.AreEqual(UiTheme.Cream100, UiTheme.ButtonTextColorFor(ButtonVariant.Danger));
        }

        [Test]
        public void ToastColorsAreDistinctAndReadableOnCream()
        {
            var hexes = new HashSet<string>
            {
                ToastView.KindColorHex(ToastKind.Info),
                ToastView.KindColorHex(ToastKind.Warning),
                ToastView.KindColorHex(ToastKind.Error),
                ToastView.KindColorHex(ToastKind.Success)
            };
            Assert.AreEqual(4, hexes.Count);
            ToastKind[] kinds = { ToastKind.Info, ToastKind.Warning, ToastKind.Error, ToastKind.Success };
            for (int i = 0; i < kinds.Length; i++)
            {
                AssertContrastAtLeast(UiTheme.Hex(ToastView.KindColorHex(kinds[i])), UiTheme.Cream100, 4.5f,
                    "toast " + kinds[i]);
            }
        }

        // --- 9-slice sınırları ---

        [Test]
        public void PanelSpriteBorderIs36OnAllSides()
        {
            Vector4 border;
            Assert.IsTrue(UiTheme.TryGetUiSpriteBorder("ui_panel_frame_ai_a.png", out border));
            Assert.AreEqual(new Vector4(36f, 36f, 36f, 36f), border);
            Assert.AreEqual(36, UiTheme.PanelBorderPixels);
        }

        [Test]
        public void DarkPanelVariantAlsoUses36Border()
        {
            Vector4 border;
            Assert.IsTrue(UiTheme.TryGetUiSpriteBorder("ui_panel_frame_ai_dark.png", out border));
            Assert.AreEqual(new Vector4(36f, 36f, 36f, 36f), border);
        }

        [Test]
        public void ButtonSpritesUse52Border()
        {
            Vector4 border;
            string[] buttons = { "ui_button_ai_a.png", "ui_button_cream_a.png", "ui_button_green_a.png", "ui_button_red_a.png" };
            for (int i = 0; i < buttons.Length; i++)
            {
                Assert.IsTrue(UiTheme.TryGetUiSpriteBorder(buttons[i], out border), buttons[i]);
                Assert.AreEqual(new Vector4(52f, 52f, 52f, 52f), border, buttons[i]);
            }
            Assert.AreEqual(52, UiTheme.ButtonBorderPixels);
        }

        [Test]
        public void PillUses32BorderAndCreamCardUses20Border()
        {
            Vector4 border;
            Assert.IsTrue(UiTheme.TryGetUiSpriteBorder("ui_pill_bg_a.png", out border));
            Assert.AreEqual(new Vector4(32f, 32f, 32f, 32f), border);
            Assert.IsTrue(UiTheme.TryGetUiSpriteBorder("ui_card_cream_a.png", out border));
            Assert.AreEqual(new Vector4(20f, 20f, 20f, 20f), border);
            Assert.AreEqual(32, UiTheme.PillBorderPixels);
            Assert.AreEqual(20, UiTheme.CardBorderPixels);
        }

        [Test]
        public void BorderLookupHandlesPathsCaseAndMissingExtension()
        {
            Vector4 border;
            Assert.IsTrue(UiTheme.TryGetUiSpriteBorder(
                "Assets/_Project/Art/Generated/UI_PANEL_FRAME_AI_A.PNG", out border));
            Assert.AreEqual(36f, border.x);
            Assert.IsTrue(UiTheme.TryGetUiSpriteBorder(
                "Assets\\_Project\\Art\\Generated\\ui_button_ai_a", out border));
            Assert.AreEqual(52f, border.y);
            Assert.IsTrue(UiTheme.TryGetUiSpriteBorder("UI_PILL_BG_A", out border));
            Assert.AreEqual(32f, border.z);
            Assert.IsTrue(UiTheme.TryGetUiSpriteBorder("ui_card_cream_a", out border));
            Assert.AreEqual(20f, border.w);
            Assert.IsTrue(UiTheme.IsUiFrameSprite("ui_button_green_a.png"));
        }

        [Test]
        public void NonUiSpritesHaveNoBorder()
        {
            Vector4 border;
            Assert.IsFalse(UiTheme.TryGetUiSpriteBorder("bg_menu_main.png", out border));
            Assert.AreEqual(Vector4.zero, border);
            Assert.IsFalse(UiTheme.TryGetUiSpriteBorder("icon_ai_cash_a.png", out border));
            Assert.IsFalse(UiTheme.TryGetUiSpriteBorder("icon_ai_tool_build_a.png", out border));
            Assert.IsFalse(UiTheme.TryGetUiSpriteBorder(null, out border));
            Assert.IsFalse(UiTheme.TryGetUiSpriteBorder("", out border));
        }

        // --- Sprite anahtarları ve varyant yardımcıları ---

        [Test]
        public void SpriteKeysPointAtCreamAndNavyDeliveredArt()
        {
            Assert.AreEqual("ui_panel_frame_ai_a", UiTheme.PanelSpriteKey);
            Assert.AreEqual("ui_card_cream_a", UiTheme.PanelSpriteFallbackKey);
            Assert.AreEqual("ui_panel_frame_ai_dark", UiTheme.ModalPanelSpriteKey);
            Assert.AreEqual("ui_button_ai_a", UiTheme.ButtonSpriteKey);
            Assert.AreEqual("ui_button_cream_a", UiTheme.ButtonCreamSpriteKey);
            Assert.AreEqual("ui_button_green_a", UiTheme.ButtonGreenSpriteKey);
            Assert.AreEqual("ui_button_red_a", UiTheme.ButtonRedSpriteKey);
            Assert.AreEqual("ui_pill_bg_a", UiTheme.PillSpriteKey);
            Assert.AreEqual("ui_card_cream_a", UiTheme.CardSpriteKey);
            Assert.AreEqual("bg_menu_main", UiTheme.MenuBackgroundKey);
            Assert.AreEqual("logo_house_edge", UiTheme.LogoSpriteKey);
        }

        [Test]
        public void HudAndToolbarIconKeysAreAiSet()
        {
            Assert.AreEqual("icon_ai_cash_a", UiTheme.HudCashIconKey);
            Assert.AreEqual("icon_ai_star_a", UiTheme.HudReputationIconKey);
            Assert.AreEqual("icon_ai_flame_a", UiTheme.HudHeatIconKey);
            Assert.AreEqual("icon_ai_heart_a", UiTheme.HudSatisfactionIconKey);
            Assert.AreEqual("icon_ai_shield_empty_a", UiTheme.HudTrustLowIconKey);
            Assert.AreEqual("icon_ai_shield_half_a", UiTheme.HudTrustMedIconKey);
            Assert.AreEqual("icon_ai_shield_check_a", UiTheme.HudTrustHighIconKey);
            Assert.AreEqual("icon_ai_handshake_a", UiTheme.HudCommissionerIconKey);
            Assert.AreEqual("icon_ai_card_a", UiTheme.HudCreditIconKey);
            Assert.AreEqual("icon_ai_event_badge_a", UiTheme.HudLicensedIconKey);
            Assert.AreEqual("icon_ai_event_trophy_a", UiTheme.HudRankIconKey);
            Assert.AreEqual("icon_ai_tool_build_a", UiTheme.HudToolBuildIconKey);
            Assert.AreEqual("icon_ai_tool_hire_a", UiTheme.HudToolHireIconKey);
            Assert.AreEqual("icon_ai_tool_finance_a", UiTheme.HudToolFinanceIconKey);
            Assert.AreEqual("icon_ai_tool_stats_a", UiTheme.HudToolStatsIconKey);
            Assert.AreEqual("icon_ai_tool_team_a", UiTheme.HudToolTeamIconKey);
        }

        [Test]
        public void PanelVariantHelpersMapCreamNavyPaper()
        {
            Assert.AreEqual("ui_panel_frame_ai_a", UiTheme.PanelSpriteKeyFor(PanelVariant.Cream));
            Assert.AreEqual("ui_panel_frame_ai_dark", UiTheme.PanelSpriteKeyFor(PanelVariant.Navy));
            Assert.AreEqual("ui_card_cream_a", UiTheme.PanelSpriteKeyFor(PanelVariant.Paper));
            Assert.AreEqual(UiTheme.Cream100, UiTheme.PanelColorFor(PanelVariant.Cream));
            Assert.AreEqual(UiTheme.Navy800, UiTheme.PanelColorFor(PanelVariant.Navy));
            Assert.AreEqual(UiTheme.Paper100, UiTheme.PanelColorFor(PanelVariant.Paper));
            Assert.AreEqual(UiTheme.Ink900, UiTheme.TextColorFor(PanelVariant.Cream));
            Assert.AreEqual(UiTheme.Light100, UiTheme.TextColorFor(PanelVariant.Navy));
            Assert.AreEqual(UiTheme.Ink600, UiTheme.MutedTextColorFor(PanelVariant.Cream));
            Assert.AreEqual(UiTheme.Light400, UiTheme.MutedTextColorFor(PanelVariant.Navy));
        }

        [Test]
        public void ButtonVariantHelpersMapSpritesAndText()
        {
            Assert.AreEqual("ui_button_ai_a", UiTheme.ButtonSpriteKeyFor(ButtonVariant.Primary));
            Assert.AreEqual("ui_button_cream_a", UiTheme.ButtonSpriteKeyFor(ButtonVariant.Secondary));
            Assert.AreEqual("ui_button_green_a", UiTheme.ButtonSpriteKeyFor(ButtonVariant.Success));
            Assert.AreEqual("ui_button_red_a", UiTheme.ButtonSpriteKeyFor(ButtonVariant.Danger));
            Assert.IsNull(UiTheme.ButtonSpriteKeyFor(ButtonVariant.GoldGhost));
            Assert.AreEqual(UiTheme.Gold400, UiTheme.ButtonColorFor(ButtonVariant.Primary));
            Assert.AreEqual(UiTheme.Cream100, UiTheme.ButtonColorFor(ButtonVariant.Secondary));
            Assert.AreEqual(UiTheme.Green500, UiTheme.ButtonColorFor(ButtonVariant.Success));
            Assert.AreEqual(UiTheme.Red600, UiTheme.ButtonColorFor(ButtonVariant.Danger));
            Assert.AreEqual(UiTheme.Navy700, UiTheme.ButtonColorFor(ButtonVariant.NavySecondary));
        }

        // --- Buton durumları ---

        [Test]
        public void ButtonStatesAreOrderedAndSelectable()
        {
            float normal = Luminance(UiTheme.ButtonNormalColor);
            float highlighted = Luminance(UiTheme.ButtonHighlightedColor);
            float pressed = Luminance(UiTheme.ButtonPressedColor);
            float disabled = Luminance(UiTheme.ButtonDisabledColor);
            Assert.Greater(highlighted, normal);
            Assert.Less(pressed, normal);
            Assert.Less(disabled, normal);
            Assert.AreEqual(UiTheme.ButtonHighlightedColor, UiTheme.ButtonSelectedColor);
            Assert.Greater(UiTheme.ButtonFadeDuration, 0f);
            Assert.Greater(UiTheme.ButtonHoverScale, 1f);
            Assert.Less(UiTheme.ButtonPressedScale, 1f);
            Assert.LessOrEqual(UiTheme.ButtonHoverScale, 1.05f);
        }

        // --- Tipografi ölçeği (§7) ---

        [Test]
        public void TypographyScaleMatchesReferenceRoles()
        {
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.H1), 34f);
            Assert.LessOrEqual(UiTheme.FontSizeFor(TextRole.H1), 36f);
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.H2), 28f);
            Assert.LessOrEqual(UiTheme.FontSizeFor(TextRole.H2), 30f);
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.H3), 22f);
            Assert.LessOrEqual(UiTheme.FontSizeFor(TextRole.H3), 24f);
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.HudLabel), 22f);
            Assert.AreEqual(UiTheme.HudLabelFontSize, UiTheme.FontSizeFor(TextRole.HudLabel));
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.HudValue), 32f);
            Assert.LessOrEqual(UiTheme.FontSizeFor(TextRole.HudValue), 34f);
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.HudValueSmall), 28f);
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.BodyL), 24f);
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.Body), 20f);
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.Small), 16f);
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.Caption), 16f);
            Assert.GreaterOrEqual(UiTheme.FontSizeFor(TextRole.LargeNumber), 48f);
            Assert.LessOrEqual(UiTheme.FontSizeFor(TextRole.LargeNumber), 56f);
            // HUD etiketleri kullanıcı kuralı: 22 px altına inilmez.
            Assert.GreaterOrEqual(UiTheme.HudLabelFontSize, 22f);
            Assert.GreaterOrEqual(HudLayout.MinValueFontSize, 20f);
            Assert.GreaterOrEqual(HudLayout.MinLabelFontSize, 22f);
            // Ağırlık: başlık/değer Bold (2), etiket/buton SemiBold (1), gövde Regular (0).
            Assert.AreEqual(2, UiTheme.FontWeightFor(TextRole.H1));
            Assert.AreEqual(2, UiTheme.FontWeightFor(TextRole.HudValue));
            Assert.AreEqual(1, UiTheme.FontWeightFor(TextRole.HudLabel));
            Assert.AreEqual(1, UiTheme.FontWeightFor(TextRole.BodyL));
            Assert.AreEqual(0, UiTheme.FontWeightFor(TextRole.Body));
            Assert.IsTrue(UiTheme.IsUppercaseRole(TextRole.H1));
            Assert.IsTrue(UiTheme.IsUppercaseRole(TextRole.HudLabel));
            Assert.IsFalse(UiTheme.IsUppercaseRole(TextRole.Body));
            Assert.Greater(UiTheme.CharacterSpacingFor(TextRole.H1), 0f);
        }

        [Test]
        public void MenuMeasuresArePositiveAndStackable()
        {
            Assert.Greater(UiTheme.MenuButtonWidth, 0f);
            Assert.Greater(UiTheme.MenuButtonHeight, 0f);
            Assert.Greater(UiTheme.ButtonSpacing, 0f);
            // Altı menü düğmesi sütunu ekranın sol yarısına sığar (1080 referans).
            float columnHeight = 6f * UiTheme.MenuButtonHeight + 5f * UiTheme.ButtonSpacing;
            Assert.Less(columnHeight, 1080f);
            Assert.Greater(UiTheme.FadeDurationSeconds, 0f);
        }

        // --- HUD referans yerleşimi ve çakışma denetimi (QA: hiçbir öğe diğerini kapatmaz) ---

        [Test]
        public void HudSkeletonMatchesReferenceMeasurements()
        {
            Assert.AreEqual(1032f, HudLayout.CapsuleWidth);
            Assert.AreEqual(88f, HudLayout.CapsuleHeight);
            Assert.AreEqual(14f, HudLayout.CapsuleTop);
            Assert.AreEqual(444f, HudLayout.CapsuleLeft);
            Assert.AreEqual(5, HudLayout.CapsuleCellCount);
            Assert.AreEqual(5, HudLayout.CellLabels.Length);
            Assert.AreEqual(1032f, HudLayout.CapsuleCellWidth * HudLayout.CapsuleCellCount, 0.01f);
            Assert.AreEqual(219f, HudLayout.LicensedWidth);
            Assert.AreEqual(92f, HudLayout.LicensedHeight);
            Assert.AreEqual(21f, HudLayout.LicensedLeft);
            Assert.AreEqual(21f, HudLayout.LicensedTop);
            Assert.AreEqual(219f, HudLayout.CityRankWidth);
            Assert.AreEqual(73f, HudLayout.CityRankHeight);
            Assert.AreEqual(1680f, HudLayout.CityRankLeft);
            Assert.AreEqual(21f, HudLayout.CityRankTop);
            Assert.AreEqual(339f, HudLayout.ObjectivesWidth);
            Assert.AreEqual(26f, HudLayout.ObjectivesLeft);
            Assert.AreEqual(128f, HudLayout.ObjectivesTop);
            Assert.AreEqual(380f, HudLayout.ToolbarWidth);
            Assert.AreEqual(58f, HudLayout.ToolbarHeight);
            Assert.AreEqual(287f, HudLayout.SpeedWidth);
            Assert.AreEqual(56f, HudLayout.SpeedHeight);
            Assert.AreEqual(1603f, HudLayout.SpeedLeft);
            Assert.AreEqual(1009f, HudLayout.SpeedTop);
        }

        [Test]
        public void HudWidgetsDoNotOverlapEachOtherOrScreenEdges()
        {
            Rect capsule = HudLayout.CapsuleGroupRect();
            Rect licensed = HudLayout.LicensedBadgeRect();
            Rect cityRank = HudLayout.CityRankBadgeRect();
            Rect objectives = HudLayout.ObjectivesCardRect();
            Rect eventLog = HudLayout.EventLogCardRect(HudLayout.EventLogVisibleRows);
            Rect toolbar = HudLayout.ToolbarRect();
            Rect speed = HudLayout.SpeedBarRect();
            Rect paused = HudLayout.PausedBadgeTopLeftRect();
            Rect[] rects = { capsule, licensed, cityRank, objectives, eventLog, toolbar, speed };
            for (int i = 0; i < rects.Length; i++)
            {
                Assert.IsTrue(HudLayout.IsOnScreen(rects[i]), "on screen #" + i);
                for (int j = i + 1; j < rects.Length; j++)
                {
                    Assert.IsFalse(HudLayout.Overlaps(rects[i], rects[j]), "HUD overlap #" + i + " x #" + j);
                }
            }
            Assert.IsTrue(HudLayout.IsOnScreen(paused));
            Assert.IsFalse(HudLayout.Overlaps(paused, speed), "PAUSED speed barına binmez");
            Assert.IsFalse(HudLayout.Overlaps(paused, capsule), "PAUSED üst kapsüle binmez");
            Assert.IsFalse(HudLayout.Overlaps(objectives, eventLog), "EVENT LOG hedef kartının altında");
        }

        [Test]
        public void HudCellsAndButtonsFitInsideTheirBars()
        {
            for (int i = 0; i < HudLayout.CapsuleCellCount; i++)
            {
                Rect cell = HudLayout.CellRect(i);
                Assert.AreEqual(i * HudLayout.CapsuleCellWidth, cell.x, 0.01f);
                Assert.AreEqual(HudLayout.CapsuleCellWidth, cell.width, 0.01f);
                Assert.AreEqual(HudLayout.CapsuleLeft + (i + 0.5f) * HudLayout.CapsuleCellWidth,
                    HudLayout.CellCenterX(i), 0.01f);
            }
            Assert.AreEqual(HudLayout.CapsuleLeft + HudLayout.CapsuleCellWidth, HudLayout.DividerX(1), 0.01f);
            Rect speed = HudLayout.SpeedBarRect();
            for (int i = 0; i < 4; i++)
            {
                Rect button = HudLayout.SpeedButtonRect(i, 4);
                Assert.IsTrue(HudLayout.IsOnScreen(button));
                Assert.IsFalse(HudLayout.Overlaps(button, HudLayout.PausedBadgeTopLeftRect()));
                Assert.LessOrEqual(button.x + button.width, speed.x + speed.width + 0.01f);
                Assert.GreaterOrEqual(button.x, speed.x - 0.01f);
                for (int j = i + 1; j < 4; j++)
                {
                    Assert.IsFalse(HudLayout.Overlaps(button, HudLayout.SpeedButtonRect(j, 4)));
                }
            }
            Rect bar = HudLayout.ToolbarRect();
            for (int i = 0; i < HudLayout.ToolbarItemCount; i++)
            {
                Rect item = HudLayout.ToolbarItemRect(i);
                Assert.IsTrue(HudLayout.IsOnScreen(item));
                Assert.GreaterOrEqual(item.x, bar.x - 0.01f);
                Assert.LessOrEqual(item.x + item.width, bar.x + bar.width + 0.01f);
            }
        }

        [Test]
        public void TutorialBubbleNeverCoversToolbarEventLogOrModalResult()
        {
            Rect bubbleDefault = HudLayout.TutorialBubbleDefaultRect();
            Rect bubbleCompact = HudLayout.TutorialBubbleCompactRect();
            Rect toolbar = HudLayout.ToolbarRect();
            Rect eventLog = HudLayout.EventLogCardRect(HudLayout.EventLogVisibleRows);
            Rect objectives = HudLayout.ObjectivesCardRect();
            Rect capsule = HudLayout.CapsuleGroupRect();
            Rect speed = HudLayout.SpeedBarRect();
            Rect host = HudLayout.MiniGameHostRect();
            Rect streetTable = HudLayout.StreetTableRect();
            Assert.IsTrue(HudLayout.IsOnScreen(bubbleDefault));
            Assert.IsTrue(HudLayout.IsOnScreen(bubbleCompact));
            // Varsayılan balon: araç çubuğu, olay günlüğü, hedef kartı, HUD ve hız barı ile çakışmaz.
            Assert.IsFalse(HudLayout.Overlaps(bubbleDefault, toolbar), "balon x araç çubuğu");
            Assert.IsFalse(HudLayout.Overlaps(bubbleDefault, eventLog), "balon x EVENT LOG");
            Assert.IsFalse(HudLayout.Overlaps(bubbleDefault, objectives), "balon x OBJECTIVES");
            Assert.IsFalse(HudLayout.Overlaps(bubbleDefault, capsule), "balon x HUD kapsülü");
            Assert.IsFalse(HudLayout.Overlaps(bubbleDefault, speed), "balon x hız barı");
            // Modal açıkken kompakt balon: modalin (sonuç metni dahil) ve araç çubuğunun altında.
            Assert.IsFalse(HudLayout.Overlaps(bubbleCompact, host), "kompakt balon x mini oyun modali");
            Assert.IsFalse(HudLayout.Overlaps(bubbleCompact, streetTable), "kompakt balon x sokak masası");
            Assert.IsFalse(HudLayout.Overlaps(bubbleCompact, toolbar), "kompakt balon x araç çubuğu");
            Assert.IsFalse(HudLayout.Overlaps(bubbleCompact, HudLayout.StreetNightPanelRect()), "kompakt balon x gece paneli");
            // Sokak ipucu kapsülü üst HUD ile çakışmaz.
            Rect hint = HudLayout.StreetHintRect();
            Assert.IsTrue(HudLayout.IsOnScreen(hint));
            Assert.IsFalse(HudLayout.Overlaps(hint, capsule), "ipucu x HUD kapsülü");
            Assert.IsFalse(HudLayout.Overlaps(hint, objectives), "ipucu x OBJECTIVES");
            Assert.IsFalse(HudLayout.Overlaps(hint, HudLayout.CityRankBadgeRect()), "ipucu x City Rank");
        }

        [Test]
        public void StreetNightPanelAndSpeedBarDoNotOverlapToolbarOrBubble()
        {
            Rect night = HudLayout.StreetNightPanelRect();
            Assert.IsTrue(HudLayout.IsOnScreen(night));
            Assert.IsFalse(HudLayout.Overlaps(night, HudLayout.ToolbarRect()), "gece paneli x araç çubuğu");
            Assert.IsFalse(HudLayout.Overlaps(night, HudLayout.TutorialBubbleDefaultRect()), "gece paneli x varsayılan balon");
            // Sokakta hız barı yalnız mekân gecesi açıkken görünür; gece paneliyle aynı köşede olsa da
            // ShowVenueNightControls(Street) false olduğundan asla birlikte görünmez.
            Assert.IsFalse(HudTextFormatter.ShowVenueNightControls(NightMode.Street, NightPhase.Open));
            Assert.IsFalse(HudTextFormatter.ShowVenueNightControls(NightMode.Venue, NightPhase.Plan));
            Assert.IsTrue(HudTextFormatter.ShowVenueNightControls(NightMode.Venue, NightPhase.Open));
        }

        // --- Kısa HUD biçimleri (AD-24) ---

        [Test]
        public void NightReportReputation_UsesTheHudStarScale()
        {
            // HUD 20 → 21.6 puanı 1.0 → 1.1 yıldız gösterir; rapor ham "+1.6" yazmaz.
            Assert.AreEqual("+0.08", HudTextFormatter.FormatReputationRatingDelta(1.6f));
            Assert.AreEqual("+0.2", HudTextFormatter.FormatReputationRatingDelta(4f));
            Assert.AreEqual("-0.5", HudTextFormatter.FormatReputationRatingDelta(-10f));
            Assert.AreEqual("0.0", HudTextFormatter.FormatReputationRatingDelta(0f));
            Assert.AreEqual("0.0", HudTextFormatter.FormatReputationRatingDelta(0.05f));
            float before = 20f, delta = 1.6f;
            float hudChange = HudTextFormatter.ReputationRating(before + delta) - HudTextFormatter.ReputationRating(before);
            Assert.AreEqual(hudChange.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture),
                HudTextFormatter.FormatReputationRatingDelta(delta).TrimStart('+'),
                "rapordaki itibar değişimi HUD yıldız değerinin değişimiyle aynı ölçekte");
        }

        [Test]
        public void HudFormatsAreShortReferenceValues()
        {
            Assert.AreEqual(4.8f, HudTextFormatter.ReputationRating(96f), 0.001f);
            Assert.AreEqual(5f, HudTextFormatter.ReputationRating(140f), 0.001f);
            Assert.AreEqual(0f, HudTextFormatter.ReputationRating(-10f), 0.001f);
            Assert.AreEqual("4.8", HudTextFormatter.FormatReputationDecimal(96f));
            Assert.AreEqual("1.0", HudTextFormatter.FormatReputationDecimal(20f));
            Assert.AreEqual(4, HudTextFormatter.FilledStarCount(96f));
            Assert.AreEqual(5, HudTextFormatter.FilledStarCount(100f));
            Assert.AreEqual(0, HudTextFormatter.FilledStarCount(0f));
            Assert.AreEqual("94%", HudTextFormatter.FormatPercentShort(94.2f));
            Assert.AreEqual("15%", HudTextFormatter.FormatPercentShort(15f));
            Assert.AreEqual("LOW RISK", HudTextFormatter.FormatHeatRisk(10f));
            Assert.AreEqual("MED RISK", HudTextFormatter.FormatHeatRisk(50f));
            Assert.AreEqual("HIGH RISK", HudTextFormatter.FormatHeatRisk(88f));
            Assert.AreEqual("42", HudTextFormatter.FormatNightValue(42));
            Assert.AreEqual("#1", HudTextFormatter.FormatCityRank(1));
            Assert.AreEqual("#3", HudTextFormatter.FormatCityRank(3));
            Assert.AreEqual("#1", HudTextFormatter.FormatCityRank(0));
            // Eski uzun biçimler testleri için korunur.
            Assert.AreEqual("Satisfaction (last night) 50/100", HudTextFormatter.FormatSatisfaction(50f));
        }

        [Test]
        public void CityRankComesFromWeeklySnapshotPlayerEntry()
        {
            var snapshot = new WeeklyRankSnapshotState();
            snapshot.Entries.Add(new RankEntryState { Name = "Rival", Rank = 1, IsPlayer = false });
            snapshot.Entries.Add(new RankEntryState { Name = "Player", Rank = 2, IsPlayer = true });
            Assert.AreEqual(2, HudTextFormatter.FindPlayerRank(snapshot));
            Assert.AreEqual("#2", HudTextFormatter.FormatCityRank(snapshot));
            Assert.AreEqual(0, HudTextFormatter.FindPlayerRank(null));
            Assert.AreEqual("#1", HudTextFormatter.FormatCityRank((WeeklyRankSnapshotState)null));
        }

        [Test]
        public void StaffScrollHint_StopsPointingDownAtTheEndOfTheList()
        {
            Assert.AreEqual("Scroll for more ↓", StaffPanel.FormatScrollHint(1000f, 705f, false));
            Assert.AreEqual("End of staff list", StaffPanel.FormatScrollHint(1000f, 705f, true));
            Assert.AreEqual("All staff sections shown", StaffPanel.FormatScrollHint(300f, 705f, true));
            Assert.AreEqual(StaffPanel.FormatScrollHint(1000f, 705f, false), StaffPanel.FormatScrollHint(1000f, 705f));
        }

        [Test]
        public void StaffAssignFailure_SaysWhyInsideThePanel()
        {
            // Personel paneli modal; açıkken toast katmanı gizli (FIX-17). Bu yüzden
            // atama sonucu panelin kendi satırında ve nedeniyle gösterilir.
            Assert.IsTrue(ToastView.IsModalRootName("StaffPanel"));
            Assert.IsFalse(ToastView.ShouldShowToastPanel(true, true));
            Assert.Greater(StaffPanel.FeedbackSeconds, 2f);

            Assert.AreEqual("No dealer on staff — press New candidates and hire one first.",
                StaffPanel.AssignmentFailureMessage("Dealer", 0, ""));
            Assert.AreEqual("No manager on staff — the Manager role is locked (Tier 3 venue).",
                StaffPanel.AssignmentFailureMessage("Manager", 0, "Tier 3 venue"));
            Assert.AreEqual("Could not change the dealer assignment.",
                StaffPanel.AssignmentFailureMessage("Dealer", 2, ""));
        }

        [Test]
        public void GoalProgress_FormatsByMetric_AndStopsAtTarget()
        {
            // Para hedefi: iki taraf da "$"; hedef aşıldıysa hedefte durur (eskiden "$1,000/500").
            Assert.AreEqual("$500/$500",
                HudTextFormatter.FormatGoalProgress(MilestoneMetric.CashOnHand, 1000f, 500f, false));
            Assert.AreEqual("$320/$500",
                HudTextFormatter.FormatGoalProgress(MilestoneMetric.CashOnHand, 320f, 500f, false));
            Assert.AreEqual("$1,000/$1,000",
                HudTextFormatter.FormatGoalProgress(MilestoneMetric.BestNightProfit, 1450f, 1000f, false));
            // Sayaçlar düz sayı kalır.
            Assert.AreEqual("0/3",
                HudTextFormatter.FormatGoalProgress(MilestoneMetric.SuccessfulStreetCheats, 0f, 3f, false));
            Assert.AreEqual("1/1",
                HudTextFormatter.FormatGoalProgress(MilestoneMetric.FirstVenueOwned, 1f, 1f, false));
            // Hedefler kartı yeni biçimi tamamlandı olarak okur.
            float fraction;
            bool complete;
            Assert.IsTrue(UiGameBits.TryObjectiveProgress("First $500 $500/$500", out fraction, out complete));
            Assert.IsTrue(complete);
            Assert.IsTrue(UiGameBits.TryObjectiveProgress("First $500 $320/$500", out fraction, out complete));
            Assert.IsFalse(complete);
            Assert.AreEqual(0.64f, fraction, 0.001f);
        }

        [Test]
        public void HudCityRank_UsesLiveRankUntilFirstWeeklyTable()
        {
            // Haftalık tablo yokken HUD haritadaki canlı sırayı gösterir (eskiden hep "#1").
            var state = new GameState();
            state.Rivals.Add(new RivalState { DisplayName = "Golden Palace", VenueValue = 15000 });
            state.Rivals.Add(new RivalState { DisplayName = "Velvet Club", VenueValue = 6000 });
            state.Rivals.Add(new RivalState { DisplayName = "Harbor Coffee", VenueValue = 1500 });
            Assert.AreEqual("#4", HudTextFormatter.FormatCityRank(state, null));

            // Tablo geldiğinde tablodaki sıra kazanır.
            state.LatestRankSnapshot = new WeeklyRankSnapshotState();
            state.LatestRankSnapshot.Entries.Add(new RankEntryState { Name = "Player", Rank = 2, IsPlayer = true });
            Assert.AreEqual("#2", HudTextFormatter.FormatCityRank(state, null));
        }

        // --- Yapılandırılmış gece raporu yardımcıları (R-09) ---

        [Test]
        public void ReportIncomeAndExpenseRowsAreBalancedAndCapped()
        {
            var report = new NightReport
            {
                GrossGamingRevenue = 24850,
                DrinkRevenue = 4900,
                PassiveNetTotal = 0,
                EventsCashDelta = -500,
                OtherCashDelta = 0,
                TheftAmount = 200,
                Expenses = new ExpenseBreakdown
                {
                    Rent = 6500,
                    Wages = 12400,
                    Electricity = 2100,
                    Maintenance = 3800,
                    Agreements = 4500
                }
            };
            List<NightReportPanel.ReportRow> income = NightReportPanel.BuildIncomeRows(report);
            List<NightReportPanel.ReportRow> expenses = NightReportPanel.BuildExpenseRows(report);
            Assert.LessOrEqual(income.Count, NightReportPanel.MaxIncomeRows);
            Assert.LessOrEqual(expenses.Count, NightReportPanel.MaxExpenseRows);
            Assert.AreEqual(29750, NightReportPanel.SumAmounts(income));
            // 6500+12400+2100+3800+4500 + 200 hırsızlık + 500 negatif olay = 30000
            Assert.AreEqual(30000, NightReportPanel.SumAmounts(expenses));
            Assert.AreEqual("Gaming revenue", income[0].Label);
            Assert.IsTrue(expenses.Exists(r => r.Label == "Theft" && r.Value == "-$200"));
            Assert.IsTrue(expenses.Exists(r => r.Label == "Events" && r.Value == "-$500"));
        }

        [Test]
        public void ReportExpenseRowsCapAtEightWithWorstCase()
        {
            var report = new NightReport
            {
                Expenses = new ExpenseBreakdown { Rent = 1, Wages = 2, Electricity = 3, Maintenance = 4, Agreements = 5 },
                TheftAmount = 6,
                PassiveNetTotal = -7,
                EventsCashDelta = -8,
                OtherCashDelta = -9
            };
            List<NightReportPanel.ReportRow> expenses = NightReportPanel.BuildExpenseRows(report);
            Assert.AreEqual(NightReportPanel.MaxExpenseRows, expenses.Count);
            Assert.AreEqual(45, NightReportPanel.SumAmounts(expenses));
            Assert.AreEqual("-$17", expenses[expenses.Count - 1].Value);
        }

        [Test]
        public void ReportSignedFormatsAndSevenNightHistory()
        {
            Assert.AreEqual("+0.2", NightReportPanel.FormatSignedDecimal(0.2f, 1));
            Assert.AreEqual("-1.4", NightReportPanel.FormatSignedDecimal(-1.4f, 1));
            Assert.AreEqual("+2%", NightReportPanel.FormatHeatDelta(2f));
            Assert.AreEqual("-4%", NightReportPanel.FormatHeatDelta(-3.6f));
            Assert.AreEqual("0%", NightReportPanel.FormatHeatDelta(0f));
            var history = new List<int> { 10, 20, 30, 40, 50, 60, 70 };
            List<int> next = NightReportPanel.PushSevenNightHistory(history, 80);
            Assert.AreEqual(7, next.Count);
            Assert.AreEqual(20, next[0]);
            Assert.AreEqual(80, next[6]);
            List<int> fresh = NightReportPanel.PushSevenNightHistory(null, -5);
            Assert.AreEqual(1, fresh.Count);
            Assert.AreEqual(-5, fresh[0]);
        }

        [Test]
        public void LoanReminderFormatsNearestActiveDebt()
        {
            var state = new GameState();
            Assert.AreEqual("", NightReportPanel.FormatLoanReminder(state, 42));
            state.Debts.Add(new DebtState { Status = DebtStatus.Active, InstallmentAmount = 5000, NextDueNight = 45 });
            state.Debts.Add(new DebtState { Status = DebtStatus.Active, InstallmentAmount = 999, NextDueNight = 43 });
            state.Debts.Add(new DebtState { Status = DebtStatus.PaidOff, InstallmentAmount = 100, NextDueNight = 42 });
            Assert.AreEqual("LOAN REMINDER: $999 due in 1 night", NightReportPanel.FormatLoanReminder(state, 42));
            Assert.AreEqual("LOAN REMINDER: $999 due now", NightReportPanel.FormatLoanReminder(state, 43));
        }

        [Test]
        public void ReportNotesUseMilestoneNamesNeverRawIds()
        {
            FakeContentCatalog catalog = FakeContentCatalog.CreateEmpty();
            catalog.AddMilestone(new MilestoneDefinitionData
            {
                Id = "first_venue", DisplayNameEn = "Back Room Owner", Threshold = 1f
            });
            var report = new NightReport { TheftAmount = 35, DebtInstallmentPaid = 100 };
            report.MilestoneIdsCompleted.Add("first_venue");
            string notes = NightReportPanel.FormatReportNotes(report, catalog, new GameState());
            StringAssert.Contains("Milestones: Back Room Owner", notes);
            StringAssert.DoesNotContain("first_venue", notes);
            StringAssert.Contains("Theft: -$35", notes);
            StringAssert.Contains("Debt installments: -$100", notes);
        }

        // --- BUG-R7-03: toast guvenli yerlesim dikdortgenleri ---

        [Test]
        public void ToastPlacementsStayOffHudPanelsAndInteractiveRows()
        {
            Rect topRight = HudLayout.ToastRect(HudLayout.ToastPlacement.TopRight);
            Rect leftColumn = HudLayout.ToastRect(HudLayout.ToastPlacement.LeftColumn);
            Rect modalColumn = HudLayout.ToastRect(HudLayout.ToastPlacement.ModalColumn);
            Rect cityMap = HudLayout.ToastRect(HudLayout.ToastPlacement.CityMap);
            Rect[] all = { topRight, leftColumn, modalColumn, cityMap };
            for (int i = 0; i < all.Length; i++)
            {
                Assert.IsTrue(HudLayout.IsOnScreen(all[i], 16f), "toast on screen with 16 px margin #" + i);
            }

            Rect capsule = HudLayout.CapsuleGroupRect();
            Rect licensed = HudLayout.LicensedBadgeRect();
            Rect cityRank = HudLayout.CityRankBadgeRect();
            Rect objectives = HudLayout.ObjectivesCardRect();
            Rect eventLogMax = HudLayout.EventLogCardRect(5);
            Rect toolbar = HudLayout.ToolbarRect();
            Rect speed = HudLayout.SpeedBarRect();
            Rect streetNight = HudLayout.StreetNightPanelRect();
            Rect bubbleDefault = HudLayout.TutorialBubbleDefaultRect();
            Rect bubbleCompact = HudLayout.TutorialBubbleCompactRect();
            Rect streetTable = HudLayout.StreetTableRect();
            Rect host = HudLayout.MiniGameHostRect();
            Rect hint = HudLayout.StreetHintRect();

            // Ust-sag: HUD rozetleri, OBJECTIVES, EVENT LOG, araclar, sokak ipucu
            // ve mini masa/host ile cakismaz (kenar payi >= 8 px).
            Assert.IsFalse(HudLayout.Overlaps(topRight, capsule));
            Assert.IsFalse(HudLayout.Overlaps(topRight, cityRank));
            Assert.IsFalse(HudLayout.Overlaps(topRight, licensed));
            Assert.IsFalse(HudLayout.Overlaps(topRight, objectives));
            Assert.IsFalse(HudLayout.Overlaps(topRight, eventLogMax));
            Assert.IsFalse(HudLayout.Overlaps(topRight, toolbar));
            Assert.IsFalse(HudLayout.Overlaps(topRight, speed));
            Assert.IsFalse(HudLayout.Overlaps(topRight, streetNight));
            Assert.IsFalse(HudLayout.Overlaps(topRight, bubbleDefault));
            Assert.IsFalse(HudLayout.Overlaps(topRight, bubbleCompact));
            Assert.IsFalse(HudLayout.Overlaps(topRight, streetTable));
            Assert.IsFalse(HudLayout.Overlaps(topRight, host));
            Assert.IsFalse(HudLayout.Overlaps(topRight, hint));

            // Mekan sol sutunu: OBJECTIVES + 5 satirlik EVENT LOG alti, ogretici
            // balonu ve arac cubugu ustu; plan paneli (x>=1344) ile cakismaz.
            Rect planPanel = HudLayout.PlanPanelRect();
            Rect buildRibbon = HudLayout.BuildRibbonRect();
            Rect buildActionBar = HudLayout.BuildActionBarRect();
            Rect venueBubble = HudLayout.TutorialBubbleVenueCompactRect();
            Assert.AreEqual(1344f, planPanel.x, 0.01f);
            Assert.AreEqual(112f, planPanel.y, 0.01f);
            Assert.AreEqual(1904f, planPanel.x + planPanel.width, 0.01f);
            Assert.AreEqual(984f, planPanel.y + planPanel.height, 0.01f);
            Assert.IsFalse(HudLayout.Overlaps(buildActionBar, planPanel), "alt aksiyon cubugu PLAN panelinin altina tasmaz");
            Assert.IsFalse(HudLayout.Overlaps(buildActionBar, toolbar), "alt aksiyon cubugu sol ikon cubuguyla cakismaz");
            Assert.LessOrEqual(buildActionBar.x + buildActionBar.width, planPanel.x - 16f + 0.01f);
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, objectives));
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, eventLogMax));
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, toolbar));
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, bubbleDefault));
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, venueBubble));
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, planPanel), "toast PLAN panelini kapatmamali");
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, buildRibbon));
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, buildActionBar));
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, speed));
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, capsule));
            Assert.IsFalse(HudLayout.Overlaps(leftColumn, HudLayout.MiniGameHostRect()));
            Assert.LessOrEqual(leftColumn.x + leftColumn.width, 1344f - 8f);
            Assert.GreaterOrEqual(leftColumn.y - (eventLogMax.y + eventLogMax.height), 8f);
            Assert.GreaterOrEqual(bubbleDefault.y - (leftColumn.y + leftColumn.height), 8f);

            // FIX-7: mekân bağlamı kompakt ipucu kartı (560x112) — eski 860x226 kartın
            // yarısından küçük; HUD/butonlar/PLAN paneliyle çakışmaz, ekran içindedir.
            Assert.IsTrue(HudLayout.IsOnScreen(venueBubble, 16f));
            Assert.Less(venueBubble.width * venueBubble.height, bubbleDefault.width * bubbleDefault.height * 0.5f);
            Assert.IsFalse(HudLayout.Overlaps(venueBubble, planPanel));
            Assert.IsFalse(HudLayout.Overlaps(venueBubble, buildActionBar));
            Assert.IsFalse(HudLayout.Overlaps(venueBubble, buildRibbon));
            Assert.IsFalse(HudLayout.Overlaps(venueBubble, toolbar));
            Assert.IsFalse(HudLayout.Overlaps(venueBubble, speed));
            Assert.IsFalse(HudLayout.Overlaps(venueBubble, objectives));
            Assert.IsFalse(HudLayout.Overlaps(venueBubble, eventLogMax));
            Assert.IsFalse(HudLayout.Overlaps(venueBubble, capsule));
            Assert.GreaterOrEqual(venueBubble.y - (leftColumn.y + leftColumn.height), 8f);

            // Modal acikken sag serit: bilinen butun modal panelleri ve HUD
            // elemanlariyla cakismaz; host'un gercek sag kenari 1640'tir.
            Rect[] modalPanels =
            {
                HudLayout.TopLeftRect(280f, 120f, 1360f, 840f), // mini oyun hostu (gercek 1360x840)
                streetTable,
                HudLayout.TopLeftRect(320f, 140f, 1280f, 800f), // kiyafet / personel
                HudLayout.TopLeftRect(340f, 140f, 1240f, 800f), // kayit slotlari
                HudLayout.TopLeftRect(360f, 150f, 1200f, 780f), // gece raporu
                HudLayout.TopLeftRect(440f, 190f, 1040f, 700f), // karar karti
                HudLayout.TopLeftRect(480f, 200f, 960f, 680f),  // siralama
                HudLayout.TopLeftRect(540f, 220f, 840f, 640f),  // ayarlar
                HudLayout.TopLeftRect(440f, 160f, 1040f, 760f)  // gazete
            };
            Assert.IsFalse(HudLayout.Overlaps(modalColumn, capsule));
            Assert.IsFalse(HudLayout.Overlaps(modalColumn, cityRank));
            Assert.IsFalse(HudLayout.Overlaps(modalColumn, speed));
            Assert.IsFalse(HudLayout.Overlaps(modalColumn, streetNight));
            Assert.IsFalse(HudLayout.Overlaps(modalColumn, toolbar));
            Assert.IsFalse(HudLayout.Overlaps(modalColumn, bubbleCompact));
            Assert.IsFalse(HudLayout.Overlaps(modalColumn, bubbleDefault));
            for (int i = 0; i < modalPanels.Length; i++)
            {
                Assert.IsFalse(HudLayout.Overlaps(modalColumn, modalPanels[i]), "toast modal x #" + i);
            }

            // Sehir haritasi ust-orta: HUD kapsulu, harita baslik/ozet satiri ve
            // sehir haritasi kartlariyla cakismaz (liderlik x>=1436, detay y>=636).
            Assert.IsFalse(HudLayout.Overlaps(cityMap, capsule));
            Assert.IsFalse(HudLayout.Overlaps(cityMap, cityRank));
            Assert.IsFalse(HudLayout.Overlaps(cityMap, objectives));
            Assert.IsFalse(HudLayout.Overlaps(cityMap, toolbar));
            Assert.IsFalse(HudLayout.Overlaps(cityMap, speed));
            Assert.IsFalse(HudLayout.Overlaps(cityMap, bubbleDefault));
            Assert.IsFalse(HudLayout.Overlaps(cityMap, HudLayout.TopLeftRect(72f, 116f, 620f, 44f)), "toast x harita basligi");
            Assert.IsFalse(HudLayout.Overlaps(cityMap, HudLayout.TopLeftRect(700f, 104f, 700f, 58f)), "toast x harita ozeti");
            Assert.LessOrEqual(cityMap.x + cityMap.width, 1436f - 8f);
            Assert.LessOrEqual(cityMap.y + cityMap.height, 636f - 8f);

            // Yerlesim secimi: modal > sahne.
            Assert.AreEqual(HudLayout.ToastPlacement.ModalColumn,
                HudLayout.ToastPlacementFor("Venue", true));
            Assert.AreEqual(HudLayout.ToastPlacement.LeftColumn,
                HudLayout.ToastPlacementFor("Venue", false));
            Assert.AreEqual(HudLayout.ToastPlacement.CityMap,
                HudLayout.ToastPlacementFor("CityMap", false));
            Assert.AreEqual(HudLayout.ToastPlacement.TopRight,
                HudLayout.ToastPlacementFor("Street", false));
            Assert.AreEqual(HudLayout.ToastPlacement.TopRight,
                HudLayout.ToastPlacementFor("MainMenu", false));
            Assert.AreEqual(3, HudLayout.ToastSlotCount);
        }

        // --- BUG-R7-07: personel paneli bolum yerlesimi ---

        [Test]
        public void StaffPanelSectionsDoNotOverlapAndKeepClearGaps()
        {
            StaffPanel.SectionLayout layout = StaffPanel.ComputeLayout(2, 3, 4, 3);
            Rect[] rects =
            {
                layout.RosterHeading, layout.RosterList, layout.CandidatesHeading,
                layout.RefreshButton, layout.CandidateList, layout.AssignmentsHeading,
                layout.AssignmentList, layout.LockedRoles
            };
            for (int i = 0; i < rects.Length; i++)
            {
                Assert.GreaterOrEqual(rects[i].x, StaffPanel.ContentPaddingX - 0.01f, "left #" + i);
                Assert.LessOrEqual(rects[i].x + rects[i].width,
                    StaffPanel.DefaultContentWidth - StaffPanel.ContentPaddingX + 0.01f, "right #" + i);
                Assert.GreaterOrEqual(rects[i].y, 0f, "top #" + i);
                Assert.LessOrEqual(rects[i].y + rects[i].height,
                    layout.ContentHeight - StaffPanel.ContentBottomPadding + 0.01f, "bottom #" + i);
                for (int j = i + 1; j < rects.Length; j++)
                {
                    Assert.IsFalse(HudLayout.Overlaps(rects[i], rects[j]), "staff section #" + i + " x #" + j);
                }
            }
            // "New candidates" dugmesi ilk aday satirinin ustunde, en az 12 px boslukla.
            Assert.GreaterOrEqual(layout.CandidateList.y - (layout.RefreshButton.y + layout.RefreshButton.height),
                StaffPanel.RefreshGap - 0.01f);
            Assert.Greater(layout.CandidateList.y, layout.RefreshButton.y);
            // FIX-25 (r11): aday kartlari esit 88 px, personel 110 px yukseklikte;
            // portre kutulari (74/92 px) kartin icine sigar; liste uc satiri tam gosterir.
            Assert.AreEqual(88, StaffPanel.CandidateRowHeight);
            Assert.That(StaffPanel.RosterRowHeight, Is.InRange(110, 116));
            Assert.GreaterOrEqual(StaffPanel.CandidateRowHeight, StaffPanel.PortraitSizeCandidate + 12f);
            Assert.GreaterOrEqual(layout.CandidateList.height,
                3f * StaffPanel.CandidateRowHeight + 2f * StaffPanel.RowSpacing - 0.01f);
            // Basliklar ile listeler arasi en az 8 px.
            Assert.GreaterOrEqual(layout.RosterList.y - (layout.RosterHeading.y + layout.RosterHeading.height),
                StaffPanel.HeadingGap - 0.01f);
            Assert.GreaterOrEqual(layout.CandidatesHeading.y - (layout.RosterList.y + layout.RosterList.height),
                StaffPanel.SectionGap - 0.01f);
            // Bos listeler de (InfoRow 52 px) bolumleri ust uste bindirmez.
            StaffPanel.SectionLayout empty = StaffPanel.ComputeLayout(0, 0, 0, 0);
            Assert.IsFalse(HudLayout.Overlaps(empty.RosterList, empty.CandidatesHeading));
            Assert.IsFalse(HudLayout.Overlaps(empty.CandidateList, empty.AssignmentsHeading));
            Assert.IsFalse(HudLayout.Overlaps(empty.RefreshButton, empty.CandidateList));
        }

        // --- BUG-R7-05: rapor bos satirlari ---

        [Test]
        public void ReportEmptySlotsAreHiddenAndEmptyColumnsReported()
        {
            Assert.IsFalse(NightReportPanel.IsRowFilled(0, 0));
            Assert.IsFalse(NightReportPanel.IsRowFilled(3, 3));
            Assert.IsTrue(NightReportPanel.IsRowFilled(0, 1));
            Assert.IsTrue(NightReportPanel.IsRowFilled(2, 3));
            Assert.AreEqual(0, NightReportPanel.BuildExpenseRows(new NightReport()).Count);
            // Sokak raporu: gider listesi bos, gelir listesi en az bir satir.
            Assert.AreEqual(0, NightReportPanel.BuildExpenseRows(new NightReport()).Count);
            Assert.AreEqual(1, NightReportPanel.BuildIncomeRows(new NightReport()).Count);
            // Genis gider senaryosu 8 satiri asmaz; bosluklar (0) satir uretmez.
            Assert.AreEqual(0, NightReportPanel.BuildIncomeRows(new NightReport()).Count - 1);
        }

        [Test]
        public void ModalSecondaryTextPairsMeetContrastAA()
        {
            AssertContrastAtLeast(UiTheme.ModalBodyText, UiTheme.Navy700, 4.5f, "body on navy row");
            AssertContrastAtLeast(UiTheme.Light400, UiTheme.Navy700, 4.5f, "muted light on navy row");
            AssertContrastAtLeast(UiTheme.Gold400, UiTheme.Navy700, 4.5f, "gold on navy row");
            AssertContrastAtLeast(UiTheme.Ink600, UiTheme.Paper100, 4.5f, "ink on paper");
            AssertContrastAtLeast(UiTheme.Ink900, UiTheme.PaperColor, 4.5f, "ink on newspaper paper");
        }

        // --- VP7-13: 7-gece grafiği (düz çubuklar, 7 gece geçmişi, boş günler) ---

        [Test]
        public void SevenNightChartSlotsCoverSevenNightsWithEmptyDays()
        {
            var history = new List<NightReportPanel.NightNetPoint>
            {
                new NightReportPanel.NightNetPoint { Night = 7, Value = 120 },
                new NightReportPanel.NightNetPoint { Night = 8, Value = -253 }
            };
            NightReportPanel.SevenNightSlot[] slots = NightReportPanel.BuildSevenNightSlots(history, 8);
            Assert.AreEqual(7, slots.Length);
            Assert.AreEqual(2, slots[0].Night);
            Assert.AreEqual(8, slots[6].Night);
            // V63: geçmişte kaydı olmayan geceler "—" değil $0 verisiyle dolu görünür.
            for (int i = 0; i < 5; i++)
            {
                Assert.IsTrue(slots[i].HasData, "missing past night #" + slots[i].Night);
                Assert.AreEqual(0, slots[i].Value);
            }
            Assert.IsTrue(slots[5].HasData);
            Assert.AreEqual(7, slots[5].Night);
            Assert.AreEqual(120, slots[5].Value);
            Assert.IsTrue(slots[6].HasData);
            Assert.AreEqual(-253, slots[6].Value);

            // Geçmiş yokken de pozitif geceler $0 ile dolu; oyun öncesi (<=0) yuvalar boş.
            NightReportPanel.SevenNightSlot[] empty = NightReportPanel.BuildSevenNightSlots(null, 3);
            Assert.AreEqual(-3, empty[0].Night);
            Assert.AreEqual(3, empty[6].Night);
            for (int i = 0; i < empty.Length; i++)
            {
                bool pastNight = empty[i].Night > 0;
                Assert.AreEqual(pastNight, empty[i].HasData, "night #" + empty[i].Night);
                Assert.AreEqual(0, empty[i].Value);
            }
        }

        [Test]
        public void SevenNightChart_FirstNightShowsZeroInsteadOfDashWhenHistoryStartsAtNight2()
        {
            // V63: yakalama senaryosu gece 2'den başlasa bile 1. gece $0 ile görünür.
            var history = new List<NightReportPanel.NightNetPoint>
            {
                new NightReportPanel.NightNetPoint { Night = 2, Value = 77 },
                new NightReportPanel.NightNetPoint { Night = 3, Value = -55 }
            };
            NightReportPanel.SevenNightSlot[] slots = NightReportPanel.BuildSevenNightSlots(history, 3);
            NightReportPanel.SevenNightSlot first = slots[slots.Length - 3];
            Assert.AreEqual(1, first.Night);
            Assert.IsTrue(first.HasData, "1. gece veri kaybı olmamalı");
            Assert.AreEqual(0, first.Value);
            Assert.AreEqual("$0", NightReportPanel.FormatChartValue(first.Value));
            Assert.AreEqual(77, slots[slots.Length - 2].Value);
            Assert.AreEqual(-55, slots[slots.Length - 1].Value);
            foreach (NightReportPanel.SevenNightSlot slot in slots)
                if (slot.Night > 0) Assert.IsTrue(slot.HasData, "pozitif gece #" + slot.Night + " veri/$0 taşımalı");
        }

        [Test]
        public void SevenNightHistoryRecordsOncePerNightAndKeepsLastSeven()
        {
            var history = new List<NightReportPanel.NightNetPoint>();
            NightReportPanel.RecordNightHistory(history, 8, -253);
            NightReportPanel.RecordNightHistory(history, 8, -100); // aynı gece tekrarı çoğaltmaz
            Assert.AreEqual(1, history.Count);
            Assert.AreEqual(-100, history[0].Value);
            for (int night = 9; night <= 15; night++) NightReportPanel.RecordNightHistory(history, night, night * 10);
            Assert.AreEqual(7, history.Count);
            Assert.AreEqual(9, history[0].Night);
            Assert.AreEqual(15, history[6].Night);
            NightReportPanel.RecordNightHistory(history, 1, 50); // yeni oyun/1. gece sıfırlar
            Assert.AreEqual(1, history.Count);
            Assert.AreEqual(1, history[0].Night);
        }

        [Test]
        public void SevenNightBarsAreProportionalFlatAndReadable()
        {
            Assert.AreEqual(0f, NightReportPanel.ChartBarHeight(0, 100), 0.001f);
            Assert.AreEqual(NightReportPanel.ChartMaxBarHeight, NightReportPanel.ChartBarHeight(100, 100), 0.001f);
            Assert.AreEqual(NightReportPanel.ChartMaxBarHeight * 0.5f,
                NightReportPanel.ChartBarHeight(-50, 100), 0.001f);
            Assert.AreEqual(NightReportPanel.ChartMaxBarHeight * 0.25f,
                NightReportPanel.ChartBarHeight(25, 100), 0.001f);
            Assert.GreaterOrEqual(NightReportPanel.ChartBarHeight(1, 100000), 4f);
            Assert.AreEqual("$0", NightReportPanel.FormatChartValue(0));
            Assert.AreEqual("+$57", NightReportPanel.FormatChartValue(57));
            Assert.AreEqual("-$253", NightReportPanel.FormatChartValue(-253));
            Assert.AreEqual("+$1.2k", NightReportPanel.FormatChartValue(1234));
            Assert.AreEqual("-$1k", NightReportPanel.FormatChartValue(-1000));
            Assert.AreEqual(7, NightReportPanel.SevenNightCount);
            Assert.Greater(NightReportPanel.ChartBaselineY, NightReportPanel.ChartMaxBarHeight);
            // Değer etiketi çubuk tepesinin üstünde kalır; en yüksek çubukta bile başlıkla çakışmaz.
            float highestLabelTop = NightReportPanel.ChartBaselineY - NightReportPanel.ChartMaxBarHeight
                - NightReportPanel.ChartValueGap - NightReportPanel.ChartValueLabelHeight;
            Assert.GreaterOrEqual(highestLabelTop, 8f + 26f + 8f);
        }

        [Test]
        public void ReportFooterAndRightColumnShareEdges()
        {
            Assert.AreEqual(NightReportPanel.FooterButtonCenterY(), NightReportPanel.TotalCashCenterY(), 0.01f);
            Assert.AreEqual(721f, NightReportPanel.FooterButtonCenterY(), 0.01f);
            Assert.AreEqual(1160f, NightReportPanel.RightColumnRight(), 0.01f);
            // İç altın çerçeveden en az 16 px içeride (panel 1200).
            Assert.LessOrEqual(NightReportPanel.RightColumnRight(), NightReportPanel.ReportPanelWidth - 40f);
            Assert.LessOrEqual(NightReportPanel.TotalCashTop + NightReportPanel.TotalCashHeight,
                780f - 24f);
            Assert.GreaterOrEqual(NightReportPanel.FooterButtonLeft, 0f);
            Assert.LessOrEqual(NightReportPanel.FooterButtonLeft + NightReportPanel.FooterButtonWidth,
                NightReportPanel.RightColumnLeft - 8f);
        }

        // --- VP7-16: kayıt paneli başlık bandı / kart boşlukları ---

        [Test]
        public void SaveSlotsCardsClearHeaderAndCloseButton()
        {
            Assert.GreaterOrEqual(SaveSlotsPanel.CardsTopGap - SaveSlotsPanel.HeaderBottom, 8f);
            Assert.IsTrue(SaveSlotsPanel.CardsClearHeader(1));
            Assert.IsTrue(SaveSlotsPanel.CardsClearHeader(4));
            Assert.IsFalse(SaveSlotsPanel.CardsClearHeader(8));
            Assert.LessOrEqual(SaveSlotsPanel.CloseButtonTop + SaveSlotsPanel.CloseButtonHeight,
                SaveSlotsPanel.PanelHeight - 8f);
            Assert.GreaterOrEqual(SaveSlotsPanel.CardSpacing, 8f);
        }

        // --- VP7: karar kartı 1920x1080 sınır kutusu ---

        [Test]
        public void DecisionCardFitsScreenAndInsideElementsDoNotOverlap()
        {
            Rect panel = DecisionEventCard.PanelRect();
            Rect tab = DecisionEventCard.SpeakerTabRect();
            Rect portrait = DecisionEventCard.PortraitFrameRect();
            Rect title = DecisionEventCard.TitleRect();
            Rect body = DecisionEventCard.BodyRect();
            Rect choices = DecisionEventCard.ChoicesRootRect();
            Assert.IsTrue(HudLayout.IsOnScreen(panel, 16f));
            Assert.IsTrue(HudLayout.IsOnScreen(tab, 16f));
            Assert.IsFalse(HudLayout.Overlaps(tab, HudLayout.CapsuleGroupRect()), "tab x HUD kapsulu");
            Assert.IsFalse(HudLayout.Overlaps(tab, HudLayout.CityRankBadgeRect()));
            Rect close = DecisionEventCard.CloseButtonRect();
            Rect categoryPlate = DecisionEventCard.CategoryPlateRect();
            Rect titleDivider = DecisionEventCard.TitleDividerRect();
            Rect bodyDivider = DecisionEventCard.BodyDividerRect();
            Rect[] inside = { portrait, title, body, choices, close, categoryPlate };
            for (int i = 0; i < inside.Length; i++)
            {
                Assert.GreaterOrEqual(inside[i].x, panel.x + 8f, "left #" + i);
                Assert.GreaterOrEqual(inside[i].y, panel.y + 8f, "top #" + i);
                Assert.LessOrEqual(inside[i].x + inside[i].width, panel.x + panel.width - 8f, "right #" + i);
                Assert.LessOrEqual(inside[i].y + inside[i].height, panel.y + panel.height - 8f, "bottom #" + i);
                for (int j = i + 1; j < inside.Length; j++)
                {
                    Assert.IsFalse(HudLayout.Overlaps(inside[i], inside[j]), "decision inner #" + i + " x #" + j);
                }
            }
            Assert.GreaterOrEqual(body.y - (title.y + title.height), 8f);
            Assert.GreaterOrEqual(choices.y - (body.y + body.height), 8f);
            Assert.GreaterOrEqual(choices.x - (portrait.x + portrait.width), 8f);
            Assert.GreaterOrEqual(categoryPlate.y - (portrait.y + portrait.height), 8f);
            Assert.GreaterOrEqual(panel.y + panel.height - (choices.y + choices.height), 8f);
            Assert.IsTrue(HudLayout.IsOnScreen(titleDivider, 8f));
            Assert.IsTrue(HudLayout.IsOnScreen(bodyDivider, 8f));
            Assert.IsFalse(HudLayout.Overlaps(titleDivider, title));
            Assert.IsFalse(HudLayout.Overlaps(titleDivider, body));
            Assert.IsFalse(HudLayout.Overlaps(bodyDivider, body));
            Assert.IsFalse(HudLayout.Overlaps(bodyDivider, choices));
            Assert.IsFalse(HudLayout.Overlaps(close, title), "X x baslik");
            // İçerikte en fazla 3 seçenek var; 1..5 seçenek 318 px alana sığar.
            for (int count = 1; count <= 5; count++)
            {
                Assert.IsTrue(DecisionEventCard.ChoiceRowsFit(count), "choice rows fit #" + count);
                Assert.GreaterOrEqual(DecisionEventCard.ChoiceRowHeight(count), DecisionEventCard.ChoiceMinHeight);
                Assert.LessOrEqual(DecisionEventCard.ChoiceRowHeight(count), DecisionEventCard.ChoiceMaxHeight);
            }
            Assert.AreEqual(73.5f, DecisionEventCard.ChoiceRowHeight(4), 0.01f);
            Assert.AreEqual(100f, DecisionEventCard.ChoiceRowHeight(3), 0.01f);
        }

        // --- VP7-05 / FIX-1, FIX-2, FIX-5: toast modal adları ---

        [Test]
        public void ToastModalRootNamesIncludeHostCutsceneAndNewspaperPanels()
        {
            string[] required =
            {
                "ShopPanel", "StaffPanel", "ReportPanel", "CardPanel", "RankingPanelRoot",
                "SlotsPanel", "SettingsPanel", "SummaryPanel",
                "MiniGameHostPanel", "MiniGamePanel", "TablePanel",
                "CutscenePanel", "NewspaperPanel", "NewspaperSheet",
                "PhoneCallPanel", "PhoneSheet"
            };
            for (int i = 0; i < required.Length; i++)
            {
                Assert.IsTrue(ToastView.IsModalRootName(required[i]), "missing modal root " + required[i]);
            }
            Assert.IsFalse(ToastView.IsModalRootName("ToastPanel"));
            Assert.IsFalse(ToastView.IsModalRootName("HudPanel"));
            Assert.IsFalse(ToastView.IsModalRootName("PlanPanel"));
            Assert.IsFalse(ToastView.IsModalRootName(null));
        }

        private static void AssertContrastAtLeast(Color foreground, Color background, float minimum, string label)
        {
            float ratio = UiTheme.ContrastRatio(foreground, background);
            Assert.GreaterOrEqual(ratio, minimum,
                label + " contrast " + ratio.ToString("0.00") + " < " + minimum.ToString("0.00"));
        }

        private static float Luminance(Color color)
        {
            return 0.2126f * color.r + 0.7152f * color.g + 0.0722f * color.b;
        }
    }
}
