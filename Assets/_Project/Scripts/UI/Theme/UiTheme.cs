using System;
using UnityEngine;

namespace HouseEdge.UI.Theme
{
    /// <summary>
    /// House Edge arayüz teması (UIS): palet, yazı boyutları, boşluklar,
    /// sprite anahtarları ve 9-slice sınırları tek merkezde. SceneBuilder'ın
    /// ortak kurucuları (PanelRoot, MakeButton, MakeText, modal karartma)
    /// içten bu temayı kullanır; paraleldeki paneller aynı yardımcıları
    /// çağırdıkça otomatik temalanır. Palet, ART_REQUESTS stil bloğundaki
    /// 1980'ler yeraltı kumarhane dili: koyu lacivert/bordo zemin, altın
    /// vurgu, krem metin, ikincil mor neon.
    /// </summary>
    public static class UiTheme
    {
        // ------------------------------------------------------------------
        // Palet
        // ------------------------------------------------------------------

        /// <summary>Panel gövdesi (sprite bulunamazsa düz renk yedeği).</summary>
        public static readonly Color PanelColor = new Color(0.086f, 0.075f, 0.180f, 1f);

        /// <summary>Krem panel sprite'ı bulunursa koyu laciverta çarpan tint.</summary>
        public static readonly Color PanelTint = new Color(0.32f, 0.28f, 0.52f, 1f);

        /// <summary>Üst çubuk / alt bilgi şeritleri zemini.</summary>
        public static readonly Color BarColor = new Color(0.05f, 0.05f, 0.09f, 0.95f);

        /// <summary>HUD kaynak kutucuğu zemini.</summary>
        public static readonly Color ChipColor = new Color(0.10f, 0.09f, 0.17f, 0.95f);

        /// <summary>Modal karartma: %60 siyahlık.</summary>
        public static readonly Color ModalDimColor = new Color(0f, 0f, 0f, 0.6f);

        /// <summary>Krem gövde metni.</summary>
        public static readonly Color TextColor = new Color(0.95f, 0.92f, 0.82f, 1f);

        /// <summary>Başlık metni: sıcak altın kremi.</summary>
        public static readonly Color TitleColor = new Color(0.98f, 0.87f, 0.60f, 1f);

        /// <summary>İkincil / soluk metin.</summary>
        public static readonly Color DimTextColor = new Color(0.72f, 0.68f, 0.60f, 1f);

        /// <summary>Altın vurgu (ayracılar, ilerleme dolumu).</summary>
        public static readonly Color AccentGold = new Color(0.87f, 0.64f, 0.15f, 1f);

        /// <summary>İkincil neon mor (vurgu, ileride rozetler).</summary>
        public static readonly Color AccentNeon = new Color(0.62f, 0.35f, 0.95f, 1f);

        /// <summary>Olumsuz / doğrulama metni.</summary>
        public static readonly Color DangerColor = new Color(1f, 0.55f, 0.45f, 1f);

        /// <summary>İlerleme çubuğu boş kanalı.</summary>
        public static readonly Color BarTrackColor = new Color(0.25f, 0.25f, 0.30f, 0.9f);

        /// <summary>İlerleme çubuğu dolumu (altın).</summary>
        public static readonly Color BarFillColor = new Color(0.87f, 0.65f, 0.20f, 1f);

        // Buton: altın AI sprite'ı beyazla, sprite yoksa koyu altın düz renkle.
        public static readonly Color ButtonSolidColor = new Color(0.55f, 0.40f, 0.10f, 1f);
        public static readonly Color ButtonTextColor = new Color(0.16f, 0.12f, 0.18f, 1f);
        public static readonly Color ButtonTextFallbackColor = TextColor;

        // Buton durum renkleri (ColorBlock; altın sprite üzerine çarpan).
        public static readonly Color ButtonNormalColor = new Color(1f, 1f, 1f, 1f);
        public static readonly Color ButtonHighlightedColor = new Color(1.15f, 1.10f, 1.02f, 1f);
        public static readonly Color ButtonPressedColor = new Color(0.80f, 0.70f, 0.52f, 1f);
        public static readonly Color ButtonSelectedColor = new Color(1.15f, 1.10f, 1.02f, 1f);
        public static readonly Color ButtonDisabledColor = new Color(0.45f, 0.44f, 0.44f, 0.75f);
        public const float ButtonFadeDuration = 0.12f;

        // Hover ölçek geçişleri (UiButtonHover).
        public const float ButtonHoverScale = 1.04f;
        public const float ButtonPressedScale = 0.97f;

        // Ana menü karartmaları.
        public static readonly Color MenuDimColor = new Color(0f, 0f, 0f, 0.18f);
        public static readonly Color MenuSideShadeColor = new Color(0.03f, 0.03f, 0.08f, 0.55f);

        // ------------------------------------------------------------------
        // Yazı boyutları (1920x1080 referans)
        // ------------------------------------------------------------------

        public const float TitleLargeFontSize = 72f;
        public const float TitleFontSize = 44f;
        public const float HeadingFontSize = 28f;
        public const float BodyFontSize = 24f;
        public const float SmallFontSize = 20f;
        public const float CaptionFontSize = 16f;
        public const float ButtonFontSize = 24f;

        // ------------------------------------------------------------------
        // Boşluklar / ölçüler
        // ------------------------------------------------------------------

        public const float PanelPadding = 24f;
        public const float ButtonSpacing = 14f;
        public const float MenuButtonWidth = 420f;
        public const float MenuButtonHeight = 62f;
        public const float FadeDurationSeconds = 0.7f;

        // ------------------------------------------------------------------
        // Sprite anahtarları (dosya kök adları; SceneBuilder çözer)
        // ------------------------------------------------------------------

        /// <summary>Koyu lacivert türevi panel çerçevesi (ai_a'dan türetildi).</summary>
        public const string PanelSpriteKey = "ui_panel_frame_ai_dark";

        /// <summary>Orijinal krem panel çerçevesi.</summary>
        public const string PanelSpriteFallbackKey = "ui_panel_frame_ai_a";

        /// <summary>Altın buton sprite'ı.</summary>
        public const string ButtonSpriteKey = "ui_button_ai_a";

        public const string ButtonSpriteFallbackKey = "ui_button";
        public const string MenuBackgroundKey = "bg_menu_main";
        public const string LogoSpriteKey = "logo_house_edge";

        // HUD AI ikonları (P3 AIH kümesi; game-icons yerine bunlar).
        public const string HudCashIconKey = "icon_ai_cash_a";
        public const string HudReputationIconKey = "icon_ai_star_a";
        public const string HudHeatIconKey = "icon_ai_flame_a";
        public const string HudSatisfactionIconKey = "icon_ai_heart_a";
        public const string HudTrustLowIconKey = "icon_ai_shield_empty_a";
        public const string HudTrustMedIconKey = "icon_ai_shield_half_a";
        public const string HudTrustHighIconKey = "icon_ai_shield_check_a";
        public const string HudCommissionerIconKey = "icon_ai_handshake_a";
        public const string HudCreditIconKey = "icon_ai_card_a";

        // ------------------------------------------------------------------
        // 9-slice sınırları (UiSpriteImportPostprocessor saf fonksiyonu)
        // ------------------------------------------------------------------

        public const int PanelBorderPixels = 36;
        public const int ButtonBorderPixels = 52;

        /// <summary>
        /// UI çerçeve/buton dosyası için 9-slice sınırını verir. Saf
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

            if (name.Contains("ui_panel_frame"))
            {
                border = new Vector4(PanelBorderPixels, PanelBorderPixels,
                    PanelBorderPixels, PanelBorderPixels);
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

        /// <summary>Dosya adı bir UI panel/buton sprite'ı mı?</summary>
        public static bool IsUiFrameSprite(string fileName)
        {
            Vector4 border;
            return TryGetUiSpriteBorder(fileName, out border);
        }
    }
}
