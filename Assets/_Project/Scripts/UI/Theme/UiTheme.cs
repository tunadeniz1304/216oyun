using System;
using System.Globalization;
using UnityEngine;

namespace HouseEdge.UI.Theme
{
    /// <summary>Panel yüzey ailesi (ART_DIRECTION_REVIEW §6).</summary>
    public enum PanelVariant
    {
        /// <summary>Açık krem krom: HUD kapsülleri, kartlar, OBJECTIVES, araç çubuğu, seçenek kartları.</summary>
        Cream = 0,
        /// <summary>Lacivert + altın modal: rapor, karar, ayarlar, mini oyunlar, işe alım.</summary>
        Navy = 1,
        /// <summary>Kâğıt: gazete, kişi satırları, aday kartları, rapor içi krem satırlar.</summary>
        Paper = 2
    }

    /// <summary>Buton sınıfı (referans §8 buton tablosu).</summary>
    public enum ButtonVariant
    {
        /// <summary>Altın birincil: NEXT NIGHT, START GAME, CONTINUE, CASH OUT (koyu metin).</summary>
        Primary = 0,
        /// <summary>Krem ikincil: BACK, RANDOMIZE, WORLD STATS, CLEAR BETS (koyu metin).</summary>
        Secondary = 1,
        /// <summary>Yeşil CTA: BUY, HIRE, SPIN, DONE, Buy venue (koyu metin).</summary>
        Success = 2,
        /// <summary>Kırmızı tehlike: LOWER, tehlikeli onay (krem metin).</summary>
        Danger = 3,
        /// <summary>Şeffaf zemin + altın metin (modal içi hayalet eylem).</summary>
        GoldGhost = 4,
        /// <summary>Navy modal içi ikincil: lacivert satır + altın çerçeve (açık metin).</summary>
        NavySecondary = 5
    }

    /// <summary>Tipografi rolü (referans §7 ölçeği, 1920×1080).</summary>
    public enum TextRole
    {
        /// <summary>Logo yedeği / gazete manşeti / kesit başlığı (Limelight ≥ 40).</summary>
        Display = 0,
        /// <summary>H1 ekran başlığı: Barlow Bold 34–36.</summary>
        H1 = 1,
        /// <summary>H2 modal/panel başlığı: Barlow Bold 28–30.</summary>
        H2 = 2,
        /// <summary>H3 bölüm başlığı: Barlow Bold caps 22–24.</summary>
        H3 = 3,
        /// <summary>HUD etiket: Barlow SemiBold caps 22 (kullanıcı kuralı ≥22 px).</summary>
        HudLabel = 4,
        /// <summary>HUD değer: Barlow Bold 32–34.</summary>
        HudValue = 5,
        /// <summary>İkincil HUD değeri: Barlow Bold 28.</summary>
        HudValueSmall = 6,
        /// <summary>Gövde büyük: Barlow SemiBold 24 (butonlar, rapor satır etiketi).</summary>
        BodyL = 7,
        /// <summary>Gövde: Barlow Regular 20–22.</summary>
        Body = 8,
        /// <summary>Küçük / caption: Barlow Regular 16–18.</summary>
        Small = 9,
        /// <summary>Caption: Barlow SemiBold 16.</summary>
        Caption = 10,
        /// <summary>Büyük sayı / vurgu: Barlow Bold 52.</summary>
        LargeNumber = 11
    }

    /// <summary>
    /// House Edge arayüz teması (RP-2): açık krem referans paleti, lacivert+altın
    /// modal dili, tipografi ölçeği, boyutlar, sprite anahtarları ve 9-slice
    /// sınırları tek merkezde. Renk değerleri ART_DIRECTION_REVIEW §6
    /// tablosundaki hex'lerin birebir karşılığıdır. Tüm sabitler statiktir ve
    /// diğer RP paketleri tarafından doğrudan kullanılabilir.
    /// </summary>
    public static class UiTheme
    {
        // ------------------------------------------------------------------
        // Palet (§6 — tek kaynak)
        // ------------------------------------------------------------------

        public static readonly Color SceneSlate = Hex("2A3949");
        public static readonly Color SceneDeep = Hex("1B2A38");
        public static readonly Color Cream100 = Hex("F4F1E8");
        public static readonly Color Cream200 = Hex("EEF2F4");
        public static readonly Color CreamLine = Hex("D6D0C2");
        public static readonly Color Ink900 = Hex("1E2B3A");
        public static readonly Color Ink600 = Hex("56677A");
        public static readonly Color InkGold = Hex("8A5E14");
        public static readonly Color Navy900 = Hex("162132");
        public static readonly Color Navy800 = Hex("1C2D3F");
        public static readonly Color Navy700 = Hex("2C3949");
        public static readonly Color Navy600 = Hex("38495C");
        public static readonly Color GoldBorder = Hex("C9A45C");
        public static readonly Color Gold400 = Hex("F6C34E");
        public static readonly Color Gold500 = Hex("E7A24A");
        public static readonly Color Green500 = Hex("4AB16C");
        public static readonly Color Green700 = Hex("1B6E45");
        public static readonly Color GreenSoft = Hex("BFE3CC");
        public static readonly Color Red600 = Hex("B8413A");
        public static readonly Color Red700 = Hex("8E2A26");
        public static readonly Color Amber300 = Hex("FDD67B");
        public static readonly Color Teal500 = Hex("5AA19D");
        public static readonly Color Neon500 = Hex("B563F5");
        public static readonly Color Felt700 = Hex("265F3E");
        public static readonly Color Wood600 = Hex("8B6445");
        public static readonly Color Paper100 = Hex("EFE9DA");
        public static readonly Color PaperMuted = Hex("5E5158");
        public static readonly Color Light100 = Hex("EAF0F4");
        public static readonly Color Light400 = Hex("A9B7C4");
        public static readonly Color ModalSuccess = Hex("7ED9A0");
        public static readonly Color ModalDanger = Hex("FF8C73");
        public static readonly Color GoldBorderSoft = new Color(GoldBorder.r, GoldBorder.g, GoldBorder.b, 0.75f);
        public static readonly Color GreenHover = Hex("5FC27F");
        public static readonly Color CreamDisabled = Hex("D9D4C7");
        public static readonly Color InkDisabled = Hex("8E8A80");
        public static readonly Color NavyDisabled = Hex("2A3848");
        public static readonly Color NavyDisabledText = Hex("6E7C8C");
        public static readonly Color ModalTrack = Hex("33455A");
        public static readonly Color NetProfitCard = Hex("1F3E40");
        public static readonly Color NetProfitBorder = Hex("3F8F7A");
        public static readonly Color ModalBodyText = Hex("D8E0E6");
        public static readonly Color PaperInk = Hex("2A2320");
        /// <summary>A11Y18-05: gazete ikincil mürekkebi (#4A3E3A) — kâğıt üzerinde ≥8:1.</summary>
        public static readonly Color PaperSoftInk = Hex("4A3E3A");

        // ---- Geriye uyum aliases (ana kod + diğer RP paketleri) ----

        /// <summary>Krem krom gövde / düz panel yedeği (#F4F1E8).</summary>
        public static readonly Color PanelColor = Cream100;

        /// <summary>Krem sprite tintsiz kullanılır (geriye uyum için beyaz).</summary>
        public static readonly Color PanelTint = Color.white;

        /// <summary>Eski üst çubuk zemini — artık krem krom.</summary>
        public static readonly Color BarColor = new Color(Cream100.r, Cream100.g, Cream100.b, 0.96f);

        /// <summary>Krem kart içi / ikincil çip zemini (#EEF2F4).</summary>
        public static readonly Color ChipColor = Cream200;

        /// <summary>Modal karartma: rgba(10,16,24,0.62).</summary>
        public static readonly Color ModalDimColor = new Color(10f / 255f, 16f / 255f, 24f / 255f, 0.62f);

        /// <summary>Krem üstü birincil metin (#1E2B3A).</summary>
        public static readonly Color TextColor = Ink900;

        /// <summary>Başlık metni (krem üstü koyu mürekkep).</summary>
        public static readonly Color TitleColor = Ink900;

        /// <summary>Krem üstü ikincil metin (#56677A).</summary>
        public static readonly Color DimTextColor = Ink600;

        /// <summary>Altın vurgu (#F6C34E).</summary>
        public static readonly Color AccentGold = Gold400;

        /// <summary>Altın alt tonu (#E7A24A).</summary>
        public static readonly Color AccentGoldDeep = Gold500;

        /// <summary>Yalnız tier2 dekoratif neon (#B563F5).</summary>
        public static readonly Color AccentNeon = Neon500;

        /// <summary>Krem üstü olumsuz metin / tehlike butonu (#B8413A).</summary>
        public static readonly Color DangerColor = Red600;

        /// <summary>Krem üstü başarı / CTA (#4AB16C).</summary>
        public static readonly Color SuccessColor = Green500;

        /// <summary>Krem üstü yeşil metin (fiyat, pozitif değer) (#1B6E45).</summary>
        public static readonly Color SuccessTextOnCream = Green700;

        /// <summary>Krem üstü kırmızı metin (gider, uyarı) (#8E2A26).</summary>
        public static readonly Color DangerTextOnCream = Red700;

        /// <summary>Lacivert modal gövde (#1C2D3F).</summary>
        public static readonly Color ModalPanelColor = Navy800;

        /// <summary>Lacivert modal başlık şeridi (#162132).</summary>
        public static readonly Color ModalHeaderColor = Navy900;

        /// <summary>Modal içi satır / seçenek kartı (#2C3949).</summary>
        public static readonly Color ModalRowColor = Navy700;

        /// <summary>Modal satır hover / input zemini (#38495C).</summary>
        public static readonly Color ModalRowHoverColor = Navy600;

        /// <summary>Modal üstü birincil metin (#EAF0F4).</summary>
        public static readonly Color ModalText = Light100;

        /// <summary>Modal üstü ikincil metin (#A9B7C4).</summary>
        public static readonly Color ModalMuted = Light400;

        /// <summary>Modal üstü pozitif değer (#7ED9A0).</summary>
        public static readonly Color ModalSuccessColor = ModalSuccess;

        /// <summary>Modal üstü negatif değer (#FF8C73).</summary>
        public static readonly Color ModalDangerColor = ModalDanger;

        /// <summary>Kâğıt yüzey (#EFE9DA).</summary>
        public static readonly Color PaperColor = Paper100;

        // Butonlar: altın sprite birincil, koyu metin.
        public static readonly Color ButtonSolidColor = Gold400;
        public static readonly Color ButtonTextColor = Ink900;
        public static readonly Color ButtonTextFallbackColor = Ink900;

        // Buton durum renkleri (ColorBlock; sprite üzerine çarpan).
        public static readonly Color ButtonNormalColor = new Color(1f, 1f, 1f, 1f);
        public static readonly Color ButtonHighlightedColor = new Color(1.06f, 1.04f, 1.00f, 1f);
        public static readonly Color ButtonPressedColor = new Color(0.90f, 0.86f, 0.78f, 1f);
        public static readonly Color ButtonSelectedColor = new Color(1.06f, 1.04f, 1.00f, 1f);
        public static readonly Color ButtonDisabledColor = new Color(0.72f, 0.72f, 0.70f, 0.80f);
        public const float ButtonFadeDuration = 0.12f;

        // Hover ölçek geçişleri (UiButtonHover).
        public const float ButtonHoverScale = 1.03f;
        public const float ButtonPressedScale = 0.97f;

        // İlerleme çubuğu: krem üstünde yeşil dolum, koyu ayırıcı ray.
        public static readonly Color BarTrackColor = CreamLine;
        public static readonly Color BarFillColor = Green500;
        public static readonly Color BarTrackOnNavy = ModalTrack;

        // Ana menü tonları (slate zemin + krem/altın butonlar).
        public static readonly Color MenuDimColor = new Color(10f / 255f, 16f / 255f, 24f / 255f, 0.28f);
        public static readonly Color MenuSideShadeColor = new Color(10f / 255f, 16f / 255f, 24f / 255f, 0.58f);

        // ------------------------------------------------------------------
        // Yazı boyutları (1920x1080 referans, §7)
        // ------------------------------------------------------------------

        public const float TitleLargeFontSize = 96f;
        public const float DisplayFontSize = 52f;
        public const float ScreenTitleFontSize = 36f;
        public const float TitleFontSize = 34f;
        public const float HeadingFontSize = 28f;
        public const float SectionFontSize = 24f;
        public const float BodyLargeFontSize = 24f;
        public const float BodyFontSize = 22f;
        public const float SmallFontSize = 18f;
        public const float CaptionFontSize = 16f;
        public const float ButtonFontSize = 24f;
        public const float ButtonFontSizeMedium = 22f;
        public const float ButtonFontSizeSmall = 20f;
        public const float HudLabelFontSize = 22f;
        public const float HudValueFontSize = 34f;
        public const float HudValueSmallFontSize = 28f;
        public const float LargeNumberFontSize = 52f;

        // ------------------------------------------------------------------
        // Boşluklar / ölçüler
        // ------------------------------------------------------------------

        /// <summary>A11Y18-06: 1080p referansında asgari dokunma hedefi (44×44).</summary>
        public const float MinTouchTarget = 44f;
        public const float PanelPadding = 24f;
        public const float ModalPadding = 28f;
        public const float ButtonSpacing = 14f;
        public const float MenuButtonWidth = 420f;
        public const float MenuButtonHeight = 62f;
        public const float FadeDurationSeconds = 0.7f;
        public const float ButtonHeightLarge = 60f;
        public const float ButtonHeightMedium = 56f;
        public const float ButtonHeightSmall = 48f;
        public const float ModalHeaderHeight = 64f;

        // ------------------------------------------------------------------
        // Sprite anahtarları (dosya kök adları; SceneBuilder çözer)
        // ------------------------------------------------------------------

        /// <summary>Krem panel çerçevesi (9-slice 36) — krom/HUD/kart panelleri.</summary>
        public const string PanelSpriteKey = "ui_panel_frame_ai_a";

        /// <summary>Krem panel yedeği (yeni krem kart).</summary>
        public const string PanelSpriteFallbackKey = "ui_card_cream_a";

        /// <summary>Lacivert + altın modal panel çerçevesi (9-slice 36).</summary>
        public const string ModalPanelSpriteKey = "ui_panel_frame_ai_dark";

        /// <summary>Navy modal yedeği.</summary>
        public const string ModalPanelFallbackKey = "ui_panel_frame_ai_a";

        /// <summary>Altın birincil buton sprite'ı (9-slice 52).</summary>
        public const string ButtonSpriteKey = "ui_button_ai_a";
        public const string ButtonSpriteFallbackKey = "ui_button";
        public const string ButtonCreamSpriteKey = "ui_button_cream_a";
        public const string ButtonCreamFallbackKey = "ui_pill_bg_a";
        public const string ButtonGreenSpriteKey = "ui_button_green_a";
        public const string ButtonRedSpriteKey = "ui_button_red_a";
        public const string PillSpriteKey = "ui_pill_bg_a";
        public const string CardSpriteKey = "ui_card_cream_a";

        public const string MenuBackgroundKey = "bg_menu_main";
        public const string LogoSpriteKey = "logo_house_edge";

        // P12 sanat entegrasyonu (INT-MENU): ana menü, karakter ekranı ve
        // ayarlar. Eski anahtarlar yedek olarak korunur.
        public const string MenuBackgroundP12Key = "bgd_menu_main_balanced_a";
        public const string CharacterBackstageKey = "bgd_char_backstage_a";
        public const string CharacterPodiumKey = "ui_char_podium_lit_a";
        public const string CharacterPaperPanelKey = "ui_char_panel_paper_a";
        public const string CharacterCardPanelKey = "ui_char_panel_card_a";
        public const string SettingsResolutionLowKey = "ui_settings_res_low_a";
        public const string SettingsResolutionMedKey = "ui_settings_res_med_a";
        public const string SettingsResolutionHighKey = "ui_settings_res_high_a";

        // HUD AI ikonları (P3 AIH kümesi).
        public const string HudCashIconKey = "icon_ai_cash_a";
        public const string HudReputationIconKey = "icon_ai_star_a";
        public const string HudHeatIconKey = "icon_ai_flame_a";
        public const string HudSatisfactionIconKey = "icon_ai_heart_a";
        public const string HudTrustLowIconKey = "icon_ai_shield_empty_a";
        public const string HudTrustMedIconKey = "icon_ai_shield_half_a";
        public const string HudTrustHighIconKey = "icon_ai_shield_check_a";
        public const string HudCommissionerIconKey = "icon_ai_handshake_a";
        public const string HudCreditIconKey = "icon_ai_card_a";
        public const string HudLicensedIconKey = "icon_ai_event_badge_a";
        public const string HudRankIconKey = "icon_ai_event_trophy_a";
        public const string HudMoonIconKey = "icon_ai_event_badge_a";

        // Araç çubuğu ikonları (ART-UI-10; yoksa AI olay ikonlarına düşer).
        public const string HudToolBuildIconKey = "icon_ai_tool_build_a";
        public const string HudToolHireIconKey = "icon_ai_tool_hire_a";
        public const string HudToolFinanceIconKey = "icon_ai_tool_finance_a";
        public const string HudToolStatsIconKey = "icon_ai_tool_stats_a";
        public const string HudToolTeamIconKey = "icon_ai_tool_team_a";

        // ------------------------------------------------------------------
        // 9-slice sınırları (UiSpriteImportPostprocessor aynı eşlemeyi kullanır)
        // ------------------------------------------------------------------

        public const int PanelBorderPixels = 36;
        public const int ButtonBorderPixels = 52;
        public const int PillBorderPixels = 32;
        public const int CardBorderPixels = 20;
        // P12 krem kâğıt panel (1024x1024): çift altın çerçeve 51-71 px
        // aralığında; 80 px dilim çerçeve ve köşe süslerini kesmeden korur.
        public const int CharacterPaperPanelBorderPixels = 80;

        // ------------------------------------------------------------------
        // Saf yardımcılar (test edilebilir; UnityEditor gerektirmez)
        // ------------------------------------------------------------------

        /// <summary>RRGGBB / RRGGBBAA veya #RRGGBB hex'ini Color'a çevirir (saf C#).</summary>
        public static Color Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.magenta;
            string value = hex.Trim();
            if (value.StartsWith("#")) value = value.Substring(1);
            if (value.Length != 6 && value.Length != 8) return Color.magenta;
            int r = int.Parse(value.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            int g = int.Parse(value.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            int b = int.Parse(value.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            int a = value.Length == 8
                ? int.Parse(value.Substring(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
                : 255;
            return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
        }

        /// <summary>Color'ı "#RRGGBB" metnine çevirir (günlük/test karşılaştırması).</summary>
        public static string ToHex(Color color)
        {
            int r = Mathf.Clamp(Mathf.RoundToInt(color.r * 255f), 0, 255);
            int g = Mathf.Clamp(Mathf.RoundToInt(color.g * 255f), 0, 255);
            int b = Mathf.Clamp(Mathf.RoundToInt(color.b * 255f), 0, 255);
            return "#" + r.ToString("X2", CultureInfo.InvariantCulture)
                + g.ToString("X2", CultureInfo.InvariantCulture)
                + b.ToString("X2", CultureInfo.InvariantCulture);
        }

        /// <summary>Alfa kanalını değiştirilmiş kopya.</summary>
        public static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        /// <summary>WCAG 2.1 göreli parlaklık (0..1).</summary>
        public static float RelativeLuminance(Color color)
        {
            return 0.2126f * Linear(color.r) + 0.7152f * Linear(color.g) + 0.0722f * Linear(color.b);
        }

        /// <summary>WCAG 2.1 kontrast oranı (1..21).</summary>
        public static float ContrastRatio(Color a, Color b)
        {
            float la = RelativeLuminance(a);
            float lb = RelativeLuminance(b);
            float lighter = Mathf.Max(la, lb);
            float darker = Mathf.Min(la, lb);
            return (lighter + 0.05f) / (darker + 0.05f);
        }

        private static float Linear(float channel)
        {
            return channel <= 0.03928f ? channel / 12.92f : Mathf.Pow((channel + 0.055f) / 1.055f, 2.4f);
        }

        /// <summary>Panel varyantının sprite anahtarı.</summary>
        public static string PanelSpriteKeyFor(PanelVariant variant)
        {
            switch (variant)
            {
                case PanelVariant.Navy: return ModalPanelSpriteKey;
                case PanelVariant.Paper: return CardSpriteKey;
                default: return PanelSpriteKey;
            }
        }

        /// <summary>Panel varyantının yedek sprite anahtarı.</summary>
        public static string PanelFallbackSpriteKeyFor(PanelVariant variant)
        {
            switch (variant)
            {
                case PanelVariant.Navy: return ModalPanelFallbackKey;
                case PanelVariant.Paper: return PanelSpriteFallbackKey;
                default: return PanelSpriteFallbackKey;
            }
        }

        /// <summary>Panel varyantının sprite'sız düz renk yedeği.</summary>
        public static Color PanelColorFor(PanelVariant variant)
        {
            switch (variant)
            {
                case PanelVariant.Navy: return ModalPanelColor;
                case PanelVariant.Paper: return PaperColor;
                default: return Cream100;
            }
        }

        /// <summary>Panel varyantının üzerindeki birincil metin rengi.</summary>
        public static Color TextColorFor(PanelVariant variant)
        {
            switch (variant)
            {
                case PanelVariant.Navy: return ModalText;
                case PanelVariant.Paper: return PaperInk;
                default: return Ink900;
            }
        }

        /// <summary>Panel varyantının üzerindeki ikincil metin rengi.</summary>
        public static Color MutedTextColorFor(PanelVariant variant)
        {
            switch (variant)
            {
                case PanelVariant.Navy: return ModalMuted;
                case PanelVariant.Paper: return PaperMuted;
                default: return Ink600;
            }
        }

        /// <summary>Buton sınıfının sprite anahtarı.</summary>
        public static string ButtonSpriteKeyFor(ButtonVariant variant)
        {
            switch (variant)
            {
                case ButtonVariant.Secondary: return ButtonCreamSpriteKey;
                case ButtonVariant.Success: return ButtonGreenSpriteKey;
                case ButtonVariant.Danger: return ButtonRedSpriteKey;
                case ButtonVariant.GoldGhost: return null;
                case ButtonVariant.NavySecondary: return null;
                default: return ButtonSpriteKey;
            }
        }

        /// <summary>Buton sınıfının yedek sprite anahtarı.</summary>
        public static string ButtonFallbackSpriteKeyFor(ButtonVariant variant)
        {
            switch (variant)
            {
                case ButtonVariant.Secondary: return ButtonCreamFallbackKey;
                case ButtonVariant.Success:
                case ButtonVariant.Danger: return ButtonSpriteKey;
                default: return ButtonSpriteFallbackKey;
            }
        }

        /// <summary>Buton sınıfının sprite'sız düz renk yedeği.</summary>
        public static Color ButtonColorFor(ButtonVariant variant)
        {
            switch (variant)
            {
                case ButtonVariant.Secondary: return Cream100;
                case ButtonVariant.Success: return Green500;
                case ButtonVariant.Danger: return Red600;
                case ButtonVariant.GoldGhost: return new Color(0f, 0f, 0f, 0f);
                case ButtonVariant.NavySecondary: return Navy700;
                default: return Gold400;
            }
        }

        /// <summary>
        /// Buton sınıfının metin rengi: yeşil/altın/krem butonlarda daima koyu
        /// mürekkep, kırmızıda krem, navy ikincilde açık, hayalette altın.
        /// </summary>
        public static Color ButtonTextColorFor(ButtonVariant variant)
        {
            switch (variant)
            {
                case ButtonVariant.Danger: return Cream100;
                case ButtonVariant.GoldGhost: return Gold400;
                case ButtonVariant.NavySecondary: return Light100;
                default: return Ink900;
            }
        }

        /// <summary>Tipografi rolünün punto boyutu (1920×1080).</summary>
        public static float FontSizeFor(TextRole role)
        {
            switch (role)
            {
                case TextRole.Display: return DisplayFontSize;
                case TextRole.H1: return ScreenTitleFontSize;
                case TextRole.H2: return HeadingFontSize;
                case TextRole.H3: return SectionFontSize;
                case TextRole.HudLabel: return HudLabelFontSize;
                case TextRole.HudValue: return HudValueFontSize;
                case TextRole.HudValueSmall: return HudValueSmallFontSize;
                case TextRole.BodyL: return BodyLargeFontSize;
                case TextRole.Body: return BodyFontSize;
                case TextRole.Small: return SmallFontSize;
                case TextRole.Caption: return CaptionFontSize;
                case TextRole.LargeNumber: return LargeNumberFontSize;
                default: return BodyFontSize;
            }
        }

        /// <summary>Tipografi rolünün harf aralığı (TMP characterSpacing).</summary>
        public static float CharacterSpacingFor(TextRole role)
        {
            switch (role)
            {
                case TextRole.H1:
                case TextRole.H2: return 6f;
                case TextRole.H3: return 4f;
                case TextRole.HudLabel: return 3f;
                default: return 0f;
            }
        }

        /// <summary>Rolün Barlow ağırlığı: 0 Regular, 1 SemiBold, 2 Bold.</summary>
        public static int FontWeightFor(TextRole role)
        {
            switch (role)
            {
                case TextRole.Display: return 2;
                case TextRole.H1:
                case TextRole.H2:
                case TextRole.H3:
                case TextRole.HudValue:
                case TextRole.HudValueSmall:
                case TextRole.LargeNumber: return 2;
                case TextRole.HudLabel:
                case TextRole.BodyL:
                case TextRole.Caption: return 1;
                default: return 0;
            }
        }

        /// <summary>Rolün varsayılan olarak BÜYÜK HARF basılıp basılmayacağı.</summary>
        public static bool IsUppercaseRole(TextRole role)
        {
            switch (role)
            {
                case TextRole.H1:
                case TextRole.H2:
                case TextRole.H3:
                case TextRole.HudLabel: return true;
                default: return false;
            }
        }

        /// <summary>
        /// UI çerçeve/buton/kapsül/kart dosyası için 9-slice sınırını verir. Saf
        /// fonksiyondur (UnityEditor gerekmez): içe aktarma sonrası işleyici
        /// ve testler aynı eşlemeyi kullanır. Dosya yolu ya da adı olabilir;
        /// büyük/küçük harf duyarsızdır, uzantı atılır.
        /// </summary>
        public static bool TryGetUiSpriteBorder(string fileName, out Vector4 border)
        {
            border = Vector4.zero;
            if (string.IsNullOrEmpty(fileName)) return false;

            string name = fileName.Replace('\\', '/');
            int slash = name.LastIndexOf('/');
            if (slash >= 0) name = name.Substring(slash + 1);
            int dot = name.LastIndexOf('.');
            if (dot > 0) name = name.Substring(0, dot);
            name = name.ToLowerInvariant();

            if (name.Contains("ui_pill"))
            {
                border = new Vector4(PillBorderPixels, PillBorderPixels,
                    PillBorderPixels, PillBorderPixels);
                return true;
            }
            if (name.Contains("ui_card_cream"))
            {
                border = new Vector4(CardBorderPixels, CardBorderPixels,
                    CardBorderPixels, CardBorderPixels);
                return true;
            }
            if (name.Contains("ui_panel_frame"))
            {
                border = new Vector4(PanelBorderPixels, PanelBorderPixels,
                    PanelBorderPixels, PanelBorderPixels);
                return true;
            }
            if (name.Contains("ui_char_panel_paper"))
            {
                border = new Vector4(CharacterPaperPanelBorderPixels, CharacterPaperPanelBorderPixels,
                    CharacterPaperPanelBorderPixels, CharacterPaperPanelBorderPixels);
                return true;
            }
            if (name.Contains("ui_button"))
            {
                border = new Vector4(ButtonBorderPixels, ButtonBorderPixels,
                    ButtonBorderPixels, ButtonBorderPixels);
                return true;
            }
            return false;
        }

        /// <summary>Dosya adı 9-slice UI panel/buton/kapsül/kart sprite'ı mı?</summary>
        public static bool IsUiFrameSprite(string fileName)
        {
            Vector4 border;
            return TryGetUiSpriteBorder(fileName, out border);
        }
    }
}
