using HouseEdge.UI.Theme;
using NUnit.Framework;
using UnityEngine;

namespace HouseEdge.Tests
{
    /// <summary>
    /// UIS tema testleri: palet/ölçü sabitleri ve UiTheme.TryGetUiSpriteBorder
    /// saf fonksiyonu (UiSpriteImportPostprocessor aynı eşlemeyi kullanır).
    /// </summary>
    public class UiThemeTests
    {
        [Test]
        public void ModalDimIsSixtyPercentBlack()
        {
            Assert.AreEqual(0f, UiTheme.ModalDimColor.r, 0.001f);
            Assert.AreEqual(0f, UiTheme.ModalDimColor.g, 0.001f);
            Assert.AreEqual(0f, UiTheme.ModalDimColor.b, 0.001f);
            Assert.AreEqual(0.6f, UiTheme.ModalDimColor.a, 0.001f);
        }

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
        public void ButtonSpriteBorderIs52OnAllSides()
        {
            Vector4 border;
            Assert.IsTrue(UiTheme.TryGetUiSpriteBorder("ui_button_ai_a.png", out border));
            Assert.AreEqual(new Vector4(52f, 52f, 52f, 52f), border);
            Assert.AreEqual(52, UiTheme.ButtonBorderPixels);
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
            Assert.IsTrue(UiTheme.IsUiFrameSprite("ui_button_ai_a.png"));
        }

        [Test]
        public void NonUiSpritesHaveNoBorder()
        {
            Vector4 border;
            Assert.IsFalse(UiTheme.TryGetUiSpriteBorder("bg_menu_main.png", out border));
            Assert.AreEqual(Vector4.zero, border);
            Assert.IsFalse(UiTheme.TryGetUiSpriteBorder("icon_ai_cash_a.png", out border));
            Assert.IsFalse(UiTheme.TryGetUiSpriteBorder(null, out border));
            Assert.IsFalse(UiTheme.TryGetUiSpriteBorder("", out border));
        }

        [Test]
        public void SpriteKeysPointAtDeliveredArt()
        {
            Assert.AreEqual("ui_panel_frame_ai_dark", UiTheme.PanelSpriteKey);
            Assert.AreEqual("ui_panel_frame_ai_a", UiTheme.PanelSpriteFallbackKey);
            Assert.AreEqual("ui_button_ai_a", UiTheme.ButtonSpriteKey);
            Assert.AreEqual("bg_menu_main", UiTheme.MenuBackgroundKey);
            Assert.AreEqual("logo_house_edge", UiTheme.LogoSpriteKey);
        }

        [Test]
        public void HudIconKeysAreAiSet()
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
        }

        [Test]
        public void ButtonStatesAreOrderedAndSelectable()
        {
            // Altın sprite üzerine: vurgulanan normalden, basılanından parlak.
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

        [Test]
        public void PaletteIsOpaqueAndReadable()
        {
            Assert.AreEqual(1f, UiTheme.PanelColor.a, 0.001f);
            Assert.AreEqual(1f, UiTheme.TextColor.a, 0.001f);
            Assert.AreEqual(1f, UiTheme.TitleColor.a, 0.001f);
            // Krem metin koyu panelden belirgin parlak.
            Assert.Greater(Luminance(UiTheme.TextColor), Luminance(UiTheme.PanelColor) + 0.3f);
            // Koyu mürekkep metin altın butondan koyu.
            Assert.Less(Luminance(UiTheme.ButtonTextColor), Luminance(UiTheme.AccentGold));
        }

        private static float Luminance(Color color)
        {
            return 0.2126f * color.r + 0.7152f * color.g + 0.0722f * color.b;
        }
    }
}
