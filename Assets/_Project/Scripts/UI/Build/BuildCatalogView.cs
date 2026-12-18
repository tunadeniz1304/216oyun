using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>RP-3 build panel sekmeleri (referans R-05/R-19).</summary>
    public enum BuildCatalogTab
    {
        Games = 0,
        Comfort = 1,
        Decor = 2,
        Security = 3,
        Infrastructure = 4,
        Rooms = 5,
        Renovation = 6,
        Staff = 7,
        Finance = 8
    }

    /// <summary>
    /// Katalog kart ızgarasının saf kuralları (test edilebilir; Unity
    /// nesnesi oluşturmaz): kategori → sekme eşlemesi, 2 sütunlu ızgara
    /// konumu ve kart metin yerleşimi. Hem PlanPanelController hem
    /// BuildCatalogView hem UiLookup card üreticisi bu sabitleri kullanır.
    /// </summary>
    public static class BuildCatalogRules
    {
        public const int GridColumnCount = 2;
        // GAMEART-2 (v3): kart 236×208, 2 sütun 12 px aralık (ızgara 484 =
        // panel iç genişliği); üstte 116 px pastel vitrin, altta ad 19 Bold,
        // fiyat 18 Bold, bakım/etki 15 px; tüm metinler ≥15 px.
        public const float CardWidth = 236f;
        public const float CardHeight = 208f;
        public const float CardGap = 12f;
        public const float CardRowGap = 12f;
        // A11Y18-03: kart metin tabanı 16 px (ad/fiyat auto-size 16'nın altına inmez).
        public const float CardTextMinSize = 16f;
        public const float CardCornerRadius = 16f;
        public const float CardShowcaseInset = 5f;
        public const float CardShowcaseTop = 5f;
        public const float CardShowcaseHeight = 116f;
        public const float CardShowcaseRadius = 12f;
        public const float CardShowcaseWidth = 226f;
        public const float CardNameTop = 123f;
        public const float CardNameHeight = 24f;
        public const float CardNameFontSize = 19f;
        public const float CardPriceTop = 149f;
        public const float CardPriceHeight = 24f;
        public const float CardPriceFontSize = 18f;
        public const float CardEffectTop = 175f;
        public const float CardEffectHeight = 22f;
        public const float CardEffectFontSize = 16f;
        public const float CardTextHeight = 24f;
        public const float CardCoinLeft = 12f;
        public const float CardCoinTop = 153f;
        public const float CardCoinSize = 16f;
        public const float CardPriceLeft = 32f;
        public const float CardPriceWidth = 92f;
        public const float CardUpkeepLeft = 128f;
        public const float CardUpkeepRightMargin = 12f;
        public const float CardUpkeepFontSize = 16f;
        public const float CardSidePadding = 12f;
        public const float CardBadgeHeight = 22f;
        public const float CardBadgeTop = 11f;
        public const float CardBadgeRight = 11f;
        public const float CardBadgeFontSize = 16f;
        public const float CardBadgeMaxWidth = 124f;
        public const float CardBadgeIconSize = 13f;
        public const float CardLockMedalSize = 52f;
        public const float CardLockMedalTop = 30f;
        public const float CardLockChipWidth = 86f;
        public const float CardLockChipHeight = 24f;
        public const float CardLockChipTop = 86f;
        public const float CardLiftPixels = 4f;
        public const float CardEffectChipHeight = 22f;
        public const float CardEffectChipGap = 6f;
        public const float CardEffectIconSize = 12f;

        // FIX-20 / BUG-R10-06: DECOR/Comfort kartları ui_rp3_card_* kullanır.
        // FIX-26 (BUG-R11-06): 256x256 kart görsellerinin içeriği tuvalde farklı
        // oranlarda küçük kalıyordu (avize 78x110, bitki 80x110, sahne 111x70).
        // Kartta saydam olmayan içerik kutusu kırpılır ve yüksekliği TAM 112 px
        // görsel alanına oturacak şekilde ölçeklenir; böylece tüm DECOR
        // ikonları tutarlı boyda görsel alanını doldurur.
        public const float CompactCardIconSize = 122f;
        public const float CardIconVisibleHeight = 112f;
        public const float CardIconMaxWidth = 216f;
        public const float ThemePreviewIconWidth = 204f;
        public const float ThemePreviewIconHeight = 108f;
        public const string ThemeCardName = "DecorThemeCard";
        public const string ThemeCardMonogram = "TH";

        public static bool IsCompactCardSpriteName(string spriteName)
        {
            return !string.IsNullOrEmpty(spriteName)
                && spriteName.StartsWith("ui_rp3_card_", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsCompactCardSprite(Sprite sprite)
        {
            return sprite != null && IsCompactCardSpriteName(sprite.name);
        }

        public static float CardIconSizeFor(Sprite sprite)
        {
            return sprite != null && IsCompactCardSprite(sprite) ? CompactCardIconSize : UiLookup.CatalogCardIconSize;
        }

        public static float CardIconSizeForName(string spriteName)
        {
            return IsCompactCardSpriteName(spriteName) ? CompactCardIconSize : UiLookup.CatalogCardIconSize;
        }

        /// <summary>
        /// Kırpılmış içerik kutusunun en-boy oranından 112 px görsel alanına
        /// sığan ikon dikdörtgeni: yükseklik daima 112 px, genişlik orana göre
        /// (en fazla 216 px; kart 224 px geniş).
        /// </summary>
        public static Vector2 CardIconFitSize(float contentWidth, float contentHeight)
        {
            if (contentWidth <= 0f || contentHeight <= 0f)
                return new Vector2(CardIconVisibleHeight, CardIconVisibleHeight);
            float height = CardIconVisibleHeight;
            float width = height * (contentWidth / contentHeight);
            if (width > CardIconMaxWidth)
            {
                width = CardIconMaxWidth;
                height = width * (contentHeight / contentWidth);
            }
            return new Vector2(width, height);
        }

        // Sprite adı -> saydam olmayan içerik kutusu (tam dokuya göre normalize,
        // sol-alt orijinli). ui_rp3_card_* kart görselleri (256x256) ve kaynak
        // kart görseli olmayan DECOR eşyaları için itm_* yedekleri (512x512).
        private static Dictionary<string, Rect> _cardArtCrops;

        private static Dictionary<string, Rect> CardArtCrops()
        {
            if (_cardArtCrops != null) return _cardArtCrops;
            var map = new Dictionary<string, Rect>(StringComparer.OrdinalIgnoreCase)
            {
                // ui_rp3_card_* (256x256)
                { "ui_rp3_card_air_conditioner", new Rect(0.046875f, 0.136719f, 0.906250f, 0.726562f) },
                { "ui_rp3_card_bar_counter", new Rect(0.046875f, 0.160156f, 0.906250f, 0.679688f) },
                { "ui_rp3_card_bar_stool", new Rect(0.265625f, 0.046875f, 0.464844f, 0.906250f) },
                { "ui_rp3_card_blackjack_table", new Rect(0.046875f, 0.136719f, 0.906250f, 0.726562f) },
                { "ui_rp3_card_cash_register", new Rect(0.144531f, 0.046875f, 0.710938f, 0.906250f) },
                { "ui_rp3_card_cassette_radio", new Rect(0.109375f, 0.046875f, 0.781250f, 0.906250f) },
                { "ui_rp3_card_chair", new Rect(0.195312f, 0.046875f, 0.605469f, 0.906250f) },
                { "ui_rp3_card_chandelier", new Rect(0.179688f, 0.046875f, 0.640625f, 0.906250f) },
                { "ui_rp3_card_coat_rack", new Rect(0.347656f, 0.046875f, 0.300781f, 0.906250f) },
                { "ui_rp3_card_crash_machine", new Rect(0.242188f, 0.050781f, 0.515625f, 0.902344f) },
                { "ui_rp3_card_crt_tv", new Rect(0.109375f, 0.046875f, 0.781250f, 0.902344f) },
                { "ui_rp3_card_generator", new Rect(0.046875f, 0.054688f, 0.906250f, 0.894531f) },
                { "ui_rp3_card_hilo_table", new Rect(0.046875f, 0.117188f, 0.906250f, 0.769531f) },
                { "ui_rp3_card_jukebox", new Rect(0.207031f, 0.046875f, 0.582031f, 0.906250f) },
                { "ui_rp3_card_mines_machine", new Rect(0.230469f, 0.046875f, 0.535156f, 0.906250f) },
                { "ui_rp3_card_neon_sign", new Rect(0.074219f, 0.046875f, 0.851562f, 0.906250f) },
                { "ui_rp3_card_painting", new Rect(0.320312f, 0.046875f, 0.359375f, 0.906250f) },
                { "ui_rp3_card_payphone", new Rect(0.238281f, 0.046875f, 0.523438f, 0.906250f) },
                { "ui_rp3_card_plant", new Rect(0.171875f, 0.046875f, 0.656250f, 0.902344f) },
                { "ui_rp3_card_roulette_table", new Rect(0.046875f, 0.183594f, 0.906250f, 0.632812f) },
                { "ui_rp3_card_rug", new Rect(0.046875f, 0.265625f, 0.906250f, 0.472656f) },
                { "ui_rp3_card_seat_set", new Rect(0.046875f, 0.175781f, 0.906250f, 0.648438f) },
                { "ui_rp3_card_security_camera", new Rect(0.046875f, 0.097656f, 0.906250f, 0.804688f) },
                { "ui_rp3_card_slot_machine", new Rect(0.246094f, 0.046875f, 0.503906f, 0.906250f) },
                { "ui_rp3_card_stage_platform", new Rect(0.046875f, 0.214844f, 0.906250f, 0.570312f) },
                { "ui_rp3_card_steel_safe", new Rect(0.070312f, 0.046875f, 0.855469f, 0.902344f) },
                { "ui_rp3_card_street_craps_table", new Rect(0.046875f, 0.183594f, 0.906250f, 0.632812f) },
                { "ui_rp3_card_toilet_sink", new Rect(0.140625f, 0.046875f, 0.714844f, 0.906250f) },
                { "ui_rp3_card_video_poker_machine", new Rect(0.222656f, 0.046875f, 0.550781f, 0.906250f) },
                { "ui_rp3_card_vip_lounge_table", new Rect(0.160156f, 0.046875f, 0.679688f, 0.906250f) },
                { "ui_rp3_card_wheel_of_fortune", new Rect(0.136719f, 0.046875f, 0.722656f, 0.906250f) },
                // itm_* DECOR yedekleri (512x512; kart görseli yoksa kırp/türet)
                { "itm_cassette_radio_cheap_a", new Rect(0.443359f, 0.437500f, 0.109375f, 0.123047f) },
                { "itm_cassette_radio_luxury_a", new Rect(0.443359f, 0.437500f, 0.107422f, 0.123047f) },
                { "itm_cassette_radio_standard_a", new Rect(0.443359f, 0.435547f, 0.109375f, 0.126953f) },
                { "itm_chandelier_cheap_a", new Rect(0.455078f, 0.414062f, 0.083984f, 0.150391f) },
                { "itm_chandelier_coffeehouse_a", new Rect(0.439453f, 0.412109f, 0.119141f, 0.154297f) },
                { "itm_chandelier_luxury_a", new Rect(0.441406f, 0.414062f, 0.109375f, 0.150391f) },
                { "itm_chandelier_neonclub_a", new Rect(0.439453f, 0.412109f, 0.117188f, 0.154297f) },
                { "itm_chandelier_palace_a", new Rect(0.439453f, 0.412109f, 0.117188f, 0.154297f) },
                { "itm_chandelier_standard_a", new Rect(0.443359f, 0.412109f, 0.109375f, 0.154297f) },
                { "itm_chandelier_vegas_a", new Rect(0.439453f, 0.412109f, 0.117188f, 0.154297f) },
                { "itm_crt_tv_cheap_a", new Rect(0.458984f, 0.445312f, 0.087891f, 0.099609f) },
                { "itm_crt_tv_luxury_a", new Rect(0.458984f, 0.445312f, 0.087891f, 0.099609f) },
                { "itm_crt_tv_standard_a", new Rect(0.458984f, 0.445312f, 0.085938f, 0.099609f) },
                { "itm_jukebox_cheap_a", new Rect(0.398438f, 0.345703f, 0.183594f, 0.287109f) },
                { "itm_jukebox_luxury_a", new Rect(0.396484f, 0.341797f, 0.191406f, 0.298828f) },
                { "itm_jukebox_standard_a", new Rect(0.396484f, 0.341797f, 0.191406f, 0.298828f) },
                { "itm_neon_sign_cheap_a", new Rect(0.384766f, 0.343750f, 0.230469f, 0.244141f) },
                { "itm_neon_sign_luxury_a", new Rect(0.380859f, 0.337891f, 0.242188f, 0.228516f) },
                { "itm_neon_sign_standard_a", new Rect(0.382812f, 0.339844f, 0.238281f, 0.253906f) },
                { "itm_payphone_cheap_a", new Rect(0.464844f, 0.427734f, 0.074219f, 0.128906f) },
                { "itm_payphone_luxury_a", new Rect(0.462891f, 0.425781f, 0.078125f, 0.123047f) },
                { "itm_payphone_standard_a", new Rect(0.464844f, 0.427734f, 0.074219f, 0.128906f) },
                { "itm_plant_cheap_a", new Rect(0.462891f, 0.392578f, 0.070312f, 0.089844f) },
                { "itm_plant_coffeehouse_a", new Rect(0.462891f, 0.392578f, 0.070312f, 0.089844f) },
                { "itm_plant_luxury_a", new Rect(0.462891f, 0.392578f, 0.070312f, 0.089844f) },
                { "itm_plant_neonclub_a", new Rect(0.462891f, 0.392578f, 0.070312f, 0.089844f) },
                { "itm_plant_palace_a", new Rect(0.462891f, 0.392578f, 0.070312f, 0.089844f) },
                { "itm_plant_standard_a", new Rect(0.462891f, 0.392578f, 0.070312f, 0.095703f) },
                { "itm_plant_vegas_a", new Rect(0.462891f, 0.392578f, 0.070312f, 0.089844f) },
                { "itm_rug_cheap_a", new Rect(0.310547f, 0.402344f, 0.375000f, 0.195312f) },
                { "itm_rug_coffeehouse_a", new Rect(0.312500f, 0.402344f, 0.373047f, 0.195312f) },
                { "itm_rug_luxury_a", new Rect(0.312500f, 0.402344f, 0.373047f, 0.195312f) },
                { "itm_rug_neonclub_a", new Rect(0.312500f, 0.402344f, 0.373047f, 0.195312f) },
                { "itm_rug_palace_a", new Rect(0.308594f, 0.402344f, 0.378906f, 0.195312f) },
                { "itm_rug_standard_a", new Rect(0.312500f, 0.402344f, 0.373047f, 0.195312f) },
                { "itm_rug_vegas_a", new Rect(0.310547f, 0.402344f, 0.375000f, 0.195312f) },
                { "itm_stage_platform_cheap_a", new Rect(0.226562f, 0.250000f, 0.531250f, 0.355469f) },
                { "itm_stage_platform_luxury_a", new Rect(0.226562f, 0.250000f, 0.531250f, 0.353516f) },
                { "itm_stage_platform_standard_a", new Rect(0.226562f, 0.250000f, 0.531250f, 0.333984f) },
                { "itm_vip_lounge_table_cheap_a", new Rect(0.439453f, 0.421875f, 0.117188f, 0.156250f) },
                { "itm_vip_lounge_table_luxury_a", new Rect(0.439453f, 0.421875f, 0.117188f, 0.156250f) },
                { "itm_vip_lounge_table_standard_a", new Rect(0.439453f, 0.421875f, 0.117188f, 0.156250f) },
                { "itm_wall_painting_cheap_a", new Rect(0.468750f, 0.427734f, 0.054688f, 0.138672f) },
                { "itm_wall_painting_coffeehouse_a", new Rect(0.468750f, 0.425781f, 0.058594f, 0.148438f) },
                { "itm_wall_painting_luxury_a", new Rect(0.468750f, 0.427734f, 0.054688f, 0.136719f) },
                { "itm_wall_painting_neonclub_a", new Rect(0.468750f, 0.425781f, 0.058594f, 0.148438f) },
                { "itm_wall_painting_palace_a", new Rect(0.468750f, 0.425781f, 0.058594f, 0.148438f) },
                { "itm_wall_painting_standard_a", new Rect(0.468750f, 0.425781f, 0.058594f, 0.148438f) },
                { "itm_wall_painting_vegas_a", new Rect(0.468750f, 0.425781f, 0.058594f, 0.148438f) }
            };
            _cardArtCrops = map;
            return map;
        }

        /// <summary>Sprite için saydam olmayan içerik kutusu (tam dokuya göre 0..1 normalize).</summary>
        public static bool TryGetCardArtCrop(string spriteName, out Rect normalizedCrop)
        {
            normalizedCrop = new Rect(0f, 0f, 1f, 1f);
            if (string.IsNullOrEmpty(spriteName)) return false;
            return CardArtCrops().TryGetValue(spriteName, out normalizedCrop);
        }

        public static bool IsThemeCard(string cardName, string monogram)
        {
            if (string.Equals(cardName, ThemeCardName, StringComparison.Ordinal)) return true;
            return string.Equals(monogram, ThemeCardMonogram, StringComparison.OrdinalIgnoreCase)
                && (string.IsNullOrEmpty(cardName) || cardName.StartsWith("DecorTheme", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Tema adı anahtarı: başlıktaki "Theme: X" metninden sözlüğe bakılmaz.</summary>
        public static string ThemePreviewKey(string title)
        {
            string lower = (title ?? "").ToLowerInvariant();
            if (lower.Contains("coffee")) return "coffeehouse";
            if (lower.Contains("neon")) return "neonclub";
            if (lower.Contains("vegas")) return "vegas";
            if (lower.Contains("palace") || lower.Contains("luxury")) return "palace";
            return "automatic";
        }

        /// <summary>Tema kartı önizleme paleti (duvar, zemin, vurgu/halı).</summary>
        public static void ThemePreviewPalette(string key, out Color wall, out Color floor, out Color accent)
        {
            switch (key)
            {
                case "coffeehouse":
                    wall = new Color32(0x6E, 0x4B, 0x32, 0xFF);
                    floor = new Color32(0x8C, 0x5C, 0x38, 0xFF);
                    accent = new Color32(0xE0, 0xB9, 0x7E, 0xFF);
                    return;
                case "neonclub":
                    wall = new Color32(0x2E, 0x1C, 0x52, 0xFF);
                    floor = new Color32(0x3B, 0x2A, 0x70, 0xFF);
                    accent = new Color32(0xF2, 0x5F, 0xA8, 0xFF);
                    return;
                case "vegas":
                    wall = new Color32(0x6C, 0x26, 0x30, 0xFF);
                    floor = new Color32(0x7C, 0x2B, 0x28, 0xFF);
                    accent = new Color32(0xF2, 0xC1, 0x4E, 0xFF);
                    return;
                case "palace":
                    wall = new Color32(0x58, 0x1F, 0x2E, 0xFF);
                    floor = new Color32(0x8A, 0x2B, 0x2E, 0xFF);
                    accent = new Color32(0xE6, 0xB9, 0x5C, 0xFF);
                    return;
                default:
                    wall = new Color32(0x2F, 0x3D, 0x56, 0xFF);
                    floor = new Color32(0x22, 0x2D, 0x42, 0xFF);
                    accent = new Color32(0xF6, 0xC3, 0x4E, 0xFF);
                    return;
            }
        }

        /// <summary>Sprite yokken boş/tek harfli monogram basılmaz; başlıktan 2 harf türetilir.</summary>
        public static string FallbackMonogram(string title)
        {
            if (string.IsNullOrWhiteSpace(title)) return "??";
            string[] words = title.Split(new[] { ' ', '-', '&', '/', '·', ':', ',' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 2)
            {
                return (char.ToUpperInvariant(words[0][0]).ToString()
                    + char.ToUpperInvariant(words[1][0])).ToUpperInvariant();
            }
            string single = words.Length == 1 ? words[0] : title.Trim();
            if (single.Length >= 2) return single.Substring(0, 2).ToUpperInvariant();
            return single.Length == 1 ? single.ToUpperInvariant() + "?" : "??";
        }

        // GAMEART-2 (v3) PLAN paneli iç yerleşimi (PanelRoot 560×872).
        // Panel ekranda sağ üstte: üst 112, alt 96 (HUD altı 10 px nefes, alt
        // aksiyon çubuğunun 8 px üstü). İçerik yatayda 38 px içeride (484 px);
        // 560 = 38 + 484 + 38. Dikey bantlar (üstten):
        //   8..60 başlık (52), 64..256 durum bölgesi (192: READY TO READY başlığı,
        //   3×24 px hazırlık karoları, 3×44 px istatistik madalyonu, 26 px lacivert
        //   seçili eşya şeridi), 262..356 ana sekmeler (2×44, 6 px), 362..394 alt
        //   sekmeler (32), 400..832 katalog viewport (2×208 + 12 = 428 + 4 px maske
        //   payı), 836..864 alt satır (28).
        public const float PanelWidth = 560f;
        public const float PanelHeight = 872f;
        public const float PanelPadX = 38f;
        public const float PanelInnerWidth = 484f;
        public const float HeaderTop = 8f;
        public const float HeaderHeight = 52f;
        public const float StatusTop = 64f;
        // HCI18-20: 192 -> 198 px; sabit gider döküm satırı (FixedCostsText) sığar,
        // StatusTop + StatusHeight = 262 = PrimaryTabsTop (taşma yok).
        public const float StatusHeight = 198f;
        public const float StatusPadLeft = 0f;
        public const float StatusPadRight = 0f;
        public const float StatusColumnGap = 8f;
        public const float ReadinessHeadingTop = 0f;
        public const float ReadinessHeadingHeight = 20f;
        public const float ReadinessTilesTop = 20f;
        public const float PrimaryTabsTop = 262f;
        // A11Y18-06: ana ve alt sekmeler 44 px yükseklik; A11Y18-03: sekme yazıları 16 px.
        public const float PrimaryTabHeight = 44f;
        public const float PrimaryTabGap = 6f;
        public const float PrimaryRowGap = 4f;
        public const float SecondaryTabsTop = 358f;
        public const float SecondaryTabHeight = 44f;
        public const float SecondaryTabGap = 6f;
        public const float ViewportTop = 404f;
        public const float ViewportHeight = 432f;
        public const float FooterTop = 840f;
        public const float FooterHeight = 28f;
        public const float StatusFontSize = 17f;
        public const float SummaryFontSize = 18f;
        public const float EstimateFontSize = 16f;
        public const float HintFontSize = 16f;
        public const float PrimaryTabFontSize = 16f;
        public const float SecondaryTabFontSize = 16f;
        public const float HeaderTitleFontSize = 28f;
        public const float OpenNightFontSize = 19f;
        public const float ReadinessHeadingFontSize = 18f;

        // --- Hazırlık karoları (2 sütun × 3 satır, 24 px yüksek, 8 px boşluk) ---
        public const int ReadinessChipCount = 5;
        public const float ChipPadX = 0f;
        public const float ChipGapX = 8f;
        public const float ChipWidth = 238f;
        public const float ChipHeight = 24f;
        public const float ChipGapY = 8f;
        public const float ChipRowTop = 20f;
        public const float ChipIconSize = 12f;
        public const float ChipMedalSize = 18f;
        public const float ChipIconLeft = 10f;
        public const float ChipLabelLeft = 34f;
        public const float ChipLabelFontSize = 16f;
        public const float ChipAccentWidth = 0f;
        public const float ChipCornerRadius = 10f;

        // --- Gece istatistik madalyonları (kişi / ciro / net; eşit 3 karo) ---
        public const int StatChipCount = 3;
        public const float StatRowTop = 110f;
        public const float StatChipHeight = 40f;
        public const float StatChipGap = 8f;
        public const float StatChipWidth = 156f;
        public const float StatGuestsWidth = 156f;
        public const float StatRevenueWidth = 156f;
        public const float StatNetWidth = 156f;
        public const float StatMedalSize = 30f;
        public const float StatMedalLeft = 8f;
        public const float StatIconSize = 16f;
        public const float StatIconLeft = 8f;
        public const float StatValueLeft = 42f;
        public const float StatValueFontSize = 18f;
        public const float StatLabelFontSize = 15f;

        // --- HCI18-20: sabit gider döküm satırı (Rent + Wages + Electricity + Agreements) ---
        public const float FixedCostsTop = 150f;
        public const float FixedCostsHeight = 22f;
        public const float FixedCostsFontSize = 16f;

        // --- Seçili eşya / ipucu şeridi (yumuşak lacivert şerit, 24 px) ---
        public const float ContextRowTop = 174f;
        public const float ContextRowHeight = 24f;
        public const float ContextIconSize = 16f;
        public const float ContextIconLeft = 10f;
        public const float ContextTextLeft = 32f;
        public const float ContextFontSize = 16f;
        public const float ContextChipWidth = 184f;
        public const float ContextChipHeight = 22f;
        public const float ContextChipRight = 4f;
        public const float ContextChipFontSize = 16f;

        // Alt sekmeler: eşit olmayan kompakt genişlikler (metin 15 px'in altına
        // inmesin): ROOMS 78, RENOVATE 106, STAFF 76, FINANCE 94, CITY MAP 106.
        public static readonly float[] SecondaryTabWidths = { 78f, 106f, 76f, 94f, 106f };

        // FIX-11 krem paleti (E6 bandına düşmeyen sıcak krem ailesi):
        // yeni görünümde renkler PlanPanelSkin'den gelir; eski alan adları
        // geriye uyum için korunur.
        public static readonly Color TabCream = PlanPanelSkin.TabUnselected;
        public static readonly Color TabGoldOutline = PlanPanelSkin.GoldBorder;
        public static readonly Color TabInk = PlanPanelSkin.TabInk;
        public static readonly Color TabSelected = PlanPanelSkin.TabSelected;
        public static readonly Color TabSelectedOutline = PlanPanelSkin.TabSelectedBorder;

        public static float ColLeftWidth()
        {
            return (PanelInnerWidth - StatusColumnGap) * 0.5f;
        }

        /// <summary>i. hazırlık karosunun sol-üst köşesi (StatusCard içi, 2 sütun × 3 satır).</summary>
        public static void ReadinessChipOffset(int index, out float x, out float y)
        {
            int safe = Mathf.Clamp(index, 0, ReadinessChipCount - 1);
            int col = safe % 2;
            int row = safe / 2;
            x = ChipPadX + col * (ChipWidth + ChipGapX);
            y = ChipRowTop + row * (ChipHeight + ChipGapY);
        }

        /// <summary>i. istatistik madalyonunun konumu ve genişliği (eşit üç karo).</summary>
        public static void StatChipRect(int index, out float x, out float y, out float width)
        {
            int safe = Mathf.Clamp(index, 0, StatChipCount - 1);
            width = StatChipWidth;
            x = safe * (StatChipWidth + StatChipGap);
            y = StatRowTop;
        }

        /// <summary>i. alt sekmenin sol konumu ve genişliği (6 px boşluk).</summary>
        public static void SecondaryTabRect(int index, out float x, out float width)
        {
            int safe = Mathf.Clamp(index, 0, SecondaryTabWidths.Length - 1);
            width = SecondaryTabWidths[safe];
            x = 0f;
            for (int i = 0; i < safe; i++)
            {
                x += SecondaryTabWidths[i] + SecondaryTabGap;
            }
        }

        /// <summary>
        /// Rozet metnini kart içine sığacak şekilde kısaltır (kelime sınırında,
        /// tek "…" ile). Katalog kartının birincil ad/tutar ellipsis kuralı
        /// değişmez; burada yalnız küçük durum etiketi kısalır.
        /// </summary>
        public static string CompactChipLabel(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string trimmed = text.Trim();
            if (maxChars <= 0 || trimmed.Length <= maxChars) return trimmed;
            int cut = Mathf.Clamp(maxChars, 1, trimmed.Length);
            int space = trimmed.LastIndexOf(' ', cut - 1);
            if (space >= Mathf.Max(4, cut / 2)) cut = space;
            return trimmed.Substring(0, cut).TrimEnd() + "…";
        }

        public static float PrimaryRow1Width()
        {
            return (PanelInnerWidth - 2f * PrimaryTabGap) / 3f;
        }

        public static float PrimaryRow2Width()
        {
            return (PanelInnerWidth - PrimaryTabGap) * 0.5f;
        }

        public static float SecondaryTabWidth()
        {
            return (PanelInnerWidth - 4f * SecondaryTabGap) / 5f;
        }

        public static bool MatchesTab(ItemCategory category, BuildCatalogTab tab)
        {
            switch (tab)
            {
                case BuildCatalogTab.Games:
                    return category == ItemCategory.Game;
                case BuildCatalogTab.Comfort:
                    return category == ItemCategory.Comfort || category == ItemCategory.Service;
                case BuildCatalogTab.Decor:
                    return category == ItemCategory.Decor || category == ItemCategory.Entertainment;
                case BuildCatalogTab.Security:
                    return category == ItemCategory.Security;
                case BuildCatalogTab.Infrastructure:
                    return category == ItemCategory.Infrastructure;
                default:
                    return false;
            }
        }

        public static bool IsItemTab(BuildCatalogTab tab)
        {
            return tab == BuildCatalogTab.Games || tab == BuildCatalogTab.Comfort
                || tab == BuildCatalogTab.Decor || tab == BuildCatalogTab.Security
                || tab == BuildCatalogTab.Infrastructure;
        }

        /// <summary>Kartın ızgaradaki sol-üst köşesi (x sağa, y aşağı; kart 236×208).</summary>
        public static void GridCardOffset(int index, out float x, out float y)
        {
            int safe = index < 0 ? 0 : index;
            int col = safe % GridColumnCount;
            int row = safe / GridColumnCount;
            x = col * (CardWidth + CardGap);
            y = row * (CardHeight + CardRowGap);
        }

        public static float GridHeight(int count)
        {
            if (count <= 0) return 0f;
            int rows = (count + GridColumnCount - 1) / GridColumnCount;
            return rows * CardHeight + (rows - 1) * CardRowGap;
        }

        public static float GridWidth()
        {
            return GridColumnCount * CardWidth + (GridColumnCount - 1) * CardGap;
        }
    }

    /// <summary>
    /// GAMEART-2 PLAN katalog görünümü: hap sekmeler, 2 sütunlu kart ızgarası
    /// (236×208, pastel vitrin + etki çipleri + kilit katmanı), alt aksiyon
    /// çubuğu (ROTATE/MOVE/SELL/ITEM UPKEEP ONLY/DONE) ve BUILD MODE kurdelesi.
    /// Mantık (satın alma, personel, borç) PlanPanelController'dadır; bu sınıf
    /// yalnızca düzeni, sekme/kart görsellerini ve tıklama olaylarını yönetir.
    /// </summary>
    public class BuildCatalogView : MonoBehaviour
    {
        [SerializeField] private string[] itemIds = new string[0];
        [SerializeField] private Sprite[] itemSprites = new Sprite[0];

        // GAMEART-2 ui_plan_* sprite'ları (SceneBuilder doldurur; yoksa güvenli
        // çalışma zamanı yedekleri kullanılır).
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite itemShadowSprite;
        [SerializeField] private Sprite lockMedalSprite;
        [SerializeField] private Sprite cardBorderSprite;

        // INT-THEME (P12): PLAN v3 Theme kartı için 3 tema illüstrasyonu
        // (Coffeehouse/Neon Club/Palace Luxury). Boşsa eski prosedürel
        // palet önizlemesi kullanılır.
        [SerializeField] private Sprite themeCardArtCoffeehouse;
        [SerializeField] private Sprite themeCardArtNeonClub;
        [SerializeField] private Sprite themeCardArtPalace;
        // ART18-06: P13 ART-REV-04/05 kartları (dosya yoksa null kalır, prosedürel önizleme).
        [SerializeField] private Sprite themeCardArtAutomatic;
        [SerializeField] private Sprite themeCardArtVegas;

        public event Action<BuildCatalogTab> TabSelected;
        public event Action RotateRequested;
        public event Action MoveRequested;
        public event Action SellRequested;
        public event Action DoneRequested;

        private class TabRef
        {
            public BuildCatalogTab Tab;
            public Button Button;
            public Image Image;
            public Outline Outline;
            public TextMeshProUGUI Label;
            public bool Secondary;
        }

        private class CardFade
        {
            public CanvasGroup Group;
            public float Elapsed;
        }

        private readonly List<TabRef> _tabs = new List<TabRef>();
        private readonly List<Button> _cards = new List<Button>();
        private readonly List<CardFade> _fades = new List<CardFade>();
        private readonly Dictionary<string, Sprite> _spritesById = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> _themePreviewSprites = new Dictionary<string, Sprite>();
        private readonly Dictionary<string, Sprite> _croppedCardSprites = new Dictionary<string, Sprite>();

        private Transform _panel;
        private RectTransform _viewport;
        private RectTransform _content;
        private ScrollRect _scrollRect;
        private Transform _buildSection;
        private Transform _itemRoot;
        private Transform _roomRoot;
        private Transform _renovationRoot;
        private Transform _staffSection;
        private Transform _candidateRoot;
        private Transform _financeSection;
        private GameObject _cleanTrashButton;
        private TextMeshProUGUI _emptyText;

        private GameObject _ribbon;
        private GameObject _actionBar;
        private TextMeshProUGUI _upkeepValueText;
        private Button _rotateButton;
        private Button _moveButton;
        private Button _sellButton;
        private Button _doneButton;

        private bool _resolved;
        private bool _bound;
        private bool _scrollTopPending = true;
        private bool _tabFadePending;
        private BuildCatalogTab _activeTab = BuildCatalogTab.Games;
        private int _itemCount;
        private int _roomCount;
        private int _renovationCount;
        private int _candidateCount;

        public BuildCatalogTab ActiveTab { get { return _activeTab; } }

        private void Awake()
        {
            Resolve();
        }

        private void OnEnable()
        {
            Resolve();
            if (_scrollTopPending) ResetScroll();
        }

        public void Resolve()
        {
            if (_resolved && _panel != null) return;
            _resolved = true;
            _panel = UiLookup.FindChild(transform, "PlanPanel");
            if (_panel == null && transform.name == "PlanPanel") _panel = transform;
            Transform scope = _panel != null ? _panel : transform;

            _viewport = UiLookup.FindChild(scope, "CatalogViewport") as RectTransform;
            _content = _viewport != null ? UiLookup.FindChild(_viewport, "Content") as RectTransform : null;
            _scrollRect = _viewport != null ? _viewport.GetComponent<ScrollRect>() : null;

            _buildSection = UiLookup.FindChild(scope, "CatalogViewport/Content/BuildSection");
            _itemRoot = UiLookup.FindChild(scope, "CatalogViewport/Content/BuildSection/ItemButtonsRoot");
            _roomRoot = UiLookup.FindChild(scope, "CatalogViewport/Content/BuildSection/RoomButtonsRoot");
            _renovationRoot = UiLookup.FindChild(scope, "CatalogViewport/Content/BuildSection/RenovationButtonsRoot");
            _staffSection = UiLookup.FindChild(scope, "CatalogViewport/Content/StaffSection");
            _candidateRoot = UiLookup.FindChild(scope, "CatalogViewport/Content/StaffSection/CandidateButtonsRoot");
            _financeSection = UiLookup.FindChild(scope, "CatalogViewport/Content/FinanceSection");
            _emptyText = UiLookup.FindText(scope, "CatalogViewport/EmptyText");
            Transform trash = UiLookup.FindChild(scope, "CatalogViewport/Content/BuildSection/CleanTrashButton");
            _cleanTrashButton = trash != null ? trash.gameObject : null;

            Transform ribbon = UiLookup.FindChild(transform, "BuildRibbon");
            _ribbon = ribbon != null ? ribbon.gameObject : null;
            Transform bar = UiLookup.FindChild(transform, "BuildActionBar");
            _actionBar = bar != null ? bar.gameObject : null;
            _upkeepValueText = UiLookup.FindText(transform, "BuildActionBar/UpkeepValueText");
            _rotateButton = UiLookup.FindComponent<Button>(transform, "BuildActionBar/BuildRotateButton");
            _moveButton = UiLookup.FindComponent<Button>(transform, "BuildActionBar/BuildMoveButton");
            _sellButton = UiLookup.FindComponent<Button>(transform, "BuildActionBar/BuildSellButton");
            _doneButton = UiLookup.FindComponent<Button>(transform, "BuildActionBar/BuildDoneButton");

            _tabs.Clear();
            AddTab("TabGamesButton", BuildCatalogTab.Games, false);
            AddTab("TabComfortButton", BuildCatalogTab.Comfort, false);
            AddTab("TabDecorButton", BuildCatalogTab.Decor, false);
            AddTab("TabSecurityButton", BuildCatalogTab.Security, false);
            AddTab("TabInfrastructureButton", BuildCatalogTab.Infrastructure, false);
            AddTab("TabRoomsButton", BuildCatalogTab.Rooms, true);
            AddTab("TabRenovationButton", BuildCatalogTab.Renovation, true);
            AddTab("TabStaffButton", BuildCatalogTab.Staff, true);
            AddTab("TabFinanceButton", BuildCatalogTab.Finance, true);
            ApplyTabIcons();

            _spritesById.Clear();
            if (itemIds != null && itemSprites != null)
            {
                int count = Mathf.Min(itemIds.Length, itemSprites.Length);
                for (int i = 0; i < count; i++)
                {
                    if (!string.IsNullOrEmpty(itemIds[i]) && itemSprites[i] != null && !_spritesById.ContainsKey(itemIds[i]))
                    {
                        _spritesById.Add(itemIds[i], itemSprites[i]);
                    }
                }
            }
        }

        private void AddTab(string buttonName, BuildCatalogTab tab, bool secondary)
        {
            Button button = UiLookup.FindComponent<Button>(_panel != null ? _panel : transform, buttonName);
            if (button == null) return;
            var entry = new TabRef
            {
                Tab = tab,
                Button = button,
                Image = button.GetComponent<Image>(),
                Outline = button.GetComponent<Outline>(),
                Label = UiLookup.FindText(button.transform, "Label"),
                Secondary = secondary
            };
            _tabs.Add(entry);
        }

        /// <summary>
        /// Sekmelere 18 px (ana) / 16 px (alt) ikon ekler; ikon + etiket grubu
        /// hap butonun içinde ortalanır. Yalnız çalışma anında çalışır (üretilen
        /// doku sprite'ları serileşemez).
        /// </summary>
        private void ApplyTabIcons()
        {
            if (!Application.isPlaying) return;
            for (int i = 0; i < _tabs.Count; i++)
            {
                TabRef tab = _tabs[i];
                float size = tab.Secondary ? UiGameBits.SecondaryTabIconSize : UiGameBits.TabIconSize;
                AddTabIcon(tab.Button, TabIconFor(tab.Tab), size, tab.Label);
            }
            Button cityMap = UiLookup.FindComponent<Button>(_panel != null ? _panel : transform, "CityMapButton");
            if (cityMap != null)
            {
                StyleCityMapTab(cityMap);
                TextMeshProUGUI cityMapLabel = UiLookup.FindText(cityMap.transform, "Label");
                AddTabIcon(cityMap, UiGameBits.UiGameIcon.Map, UiGameBits.SecondaryTabIconSize, cityMapLabel);
            }
        }

        private void StyleCityMapTab(Button cityMap)
        {
            Image image = cityMap.GetComponent<Image>();
            if (image != null)
            {
                PlanPanelSkin.ApplyRounded(image, 16);
                image.color = PlanPanelSkin.TabUnselected;
            }
            Outline outline = cityMap.GetComponent<Outline>();
            if (outline != null)
            {
                outline.effectDistance = new Vector2(2f, -2f);
                outline.effectColor = new Color(PlanPanelSkin.TabHoverBorder.r, PlanPanelSkin.TabHoverBorder.g,
                    PlanPanelSkin.TabHoverBorder.b, 0f);
            }
            Shadow shadow = cityMap.GetComponent<Shadow>();
            if (shadow != null)
            {
                shadow.effectColor = new Color(0.07f, 0.11f, 0.17f, 0.14f);
                shadow.effectDistance = new Vector2(0f, -2f);
            }
            TextMeshProUGUI label = UiLookup.FindText(cityMap.transform, "Label");
            if (label != null)
            {
                UiFontRegistry.ApplyBold(label);
                label.color = PlanPanelSkin.TabInk;
                label.fontStyle = FontStyles.Normal;
            }
            var lift = cityMap.GetComponent<UiCardLift>();
            if (lift == null) lift = cityMap.gameObject.AddComponent<UiCardLift>();
            lift.Configure(0f, false);
            lift.ConfigureHover(null, PlanPanelSkin.TabHoverBorder, 1f, null, null, outline,
                PlanPanelSkin.TabHoverBorder);
            lift.RefreshBaseState();
        }

        private static UiGameBits.UiGameIcon TabIconFor(BuildCatalogTab tab)
        {
            switch (tab)
            {
                case BuildCatalogTab.Games: return UiGameBits.UiGameIcon.Cards;
                case BuildCatalogTab.Comfort: return UiGameBits.UiGameIcon.Chair;
                case BuildCatalogTab.Decor: return UiGameBits.UiGameIcon.Plant;
                case BuildCatalogTab.Security: return UiGameBits.UiGameIcon.Shield;
                case BuildCatalogTab.Infrastructure: return UiGameBits.UiGameIcon.Building;
                case BuildCatalogTab.Rooms: return UiGameBits.UiGameIcon.Door;
                case BuildCatalogTab.Renovation: return UiGameBits.UiGameIcon.Wrench;
                case BuildCatalogTab.Staff: return UiGameBits.UiGameIcon.Staff;
                case BuildCatalogTab.Finance: return UiGameBits.UiGameIcon.Finance;
                default: return UiGameBits.UiGameIcon.Sparkle;
            }
        }

        private static void AddTabIcon(Button button, UiGameBits.UiGameIcon kind, float size,
            TextMeshProUGUI label)
        {
            if (button == null) return;
            if (label != null)
            {
                UiFontRegistry.ApplyBold(label);
                label.fontStyle = FontStyles.Normal;
            }
            Image image = null;
            Transform existing = button.transform.Find("TabIcon");
            if (existing == null)
            {
                var obj = new GameObject("TabIcon", typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(button.transform, false);
                image = obj.GetComponent<Image>();
                image.raycastTarget = false;
            }
            else
            {
                image = existing.GetComponent<Image>();
            }
            if (image != null)
            {
                image.sprite = UiGameBits.Icon(kind);
                image.preserveAspect = true;
                image.color = PlanPanelSkin.TabInk;
                image.raycastTarget = false;
            }
            LayoutTabContent(button, label, image, size);
        }

        private static void LayoutTabContent(Button button, TextMeshProUGUI label, Image icon, float iconSize)
        {
            if (button == null || label == null) return;
            var buttonRect = button.transform as RectTransform;
            float bw = buttonRect != null && buttonRect.sizeDelta.x > 1f ? buttonRect.sizeDelta.x : 100f;
            float bh = buttonRect != null && buttonRect.sizeDelta.y > 1f ? buttonRect.sizeDelta.y : 40f;
            string text = label.text ?? "";
            float maxFont = label.fontSizeMax > 0f ? label.fontSizeMax : label.fontSize;
            if (maxFont <= 0f) maxFont = BuildCatalogRules.PrimaryTabFontSize;
            float fs = PlanPanelSkin.TabLabelFontSize(text, bw, maxFont, iconSize);
            label.fontSize = fs;
            label.fontSizeMax = fs;
            label.fontSizeMin = fs;
            label.enableAutoSizing = false;
            label.characterSpacing = 0.4f;
            float labelW = PlanPanelSkin.EstimateBoldTextWidth(text, fs) + 4f;
            float maxLabelW = bw - iconSize - 5f - 8f;
            if (labelW > maxLabelW) labelW = Mathf.Max(10f, maxLabelW);
            float startX = PlanPanelSkin.TabContentStartX(bw, iconSize, labelW - 4f, 5f);
            if (icon != null)
            {
                var iconRect = icon.rectTransform;
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.anchoredPosition = new Vector2(startX, 0f);
                iconRect.sizeDelta = new Vector2(iconSize, iconSize);
            }
            var labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0.5f);
            labelRect.anchorMax = new Vector2(0f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = new Vector2(startX + iconSize + 5f, 0f);
            labelRect.sizeDelta = new Vector2(labelW, bh);
            label.alignment = TextAlignmentOptions.Left;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
        }

        public void EnsureBound()
        {
            Resolve();
            if (_bound) return;
            _bound = true;
            for (int i = 0; i < _tabs.Count; i++)
            {
                BuildCatalogTab tab = _tabs[i].Tab;
                if (_tabs[i].Button != null)
                {
                    _tabs[i].Button.onClick.AddListener(delegate { HandleTabClicked(tab); });
                }
            }
            if (_rotateButton != null) _rotateButton.onClick.AddListener(delegate { Raise(RotateRequested); });
            if (_moveButton != null) _moveButton.onClick.AddListener(delegate { Raise(MoveRequested); });
            if (_sellButton != null) _sellButton.onClick.AddListener(delegate { Raise(SellRequested); });
            if (_doneButton != null) _doneButton.onClick.AddListener(delegate { Raise(DoneRequested); });
        }

        private static void Raise(Action handler)
        {
            if (handler != null) handler();
        }

        private void HandleTabClicked(BuildCatalogTab tab)
        {
            AudioManager.Click();
            SetActiveTab(tab);
            Action<BuildCatalogTab> handler = TabSelected;
            if (handler != null) handler(tab);
        }

        private void Update()
        {
            UpdateCardFades();
            if (!_bound) return;
            // PLAN paneli gece/kapalıyken [M]/[S] kısayolları çalışmasın.
            if (_panel != null && !_panel.gameObject.activeInHierarchy) return;
            var selected = UnityEngine.EventSystems.EventSystem.current != null
                ? UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject : null;
            if (selected != null && selected.GetComponentInParent<TMP_InputField>() != null) return;
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.mKey.wasPressedThisFrame && MoveRequested != null) Raise(MoveRequested);
            if (keyboard.sKey.wasPressedThisFrame && SellRequested != null) Raise(SellRequested);
        }

        public Sprite ResolveItemSprite(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            Resolve();
            Sprite sprite;
            return _spritesById.TryGetValue(itemId, out sprite) ? sprite : null;
        }

        public void SetActiveTab(BuildCatalogTab tab)
        {
            Resolve();
            if (tab != _activeTab) _tabFadePending = true;
            _activeTab = tab;
            _scrollTopPending = true;
            RefreshTabVisuals();
            RefreshSectionVisibility();
            ApplyLayout();
            ResetScroll();
        }

        private void RefreshTabVisuals()
        {
            for (int i = 0; i < _tabs.Count; i++)
            {
                TabRef tab = _tabs[i];
                bool selected = tab.Tab == _activeTab;
                if (tab.Image != null)
                {
                    tab.Image.sprite = UiGameBits.Rounded(tab.Secondary ? 16 : 22);
                    tab.Image.type = Image.Type.Sliced;
                    tab.Image.preserveAspect = false;
                    tab.Image.color = selected ? PlanPanelSkin.TabSelected : PlanPanelSkin.TabUnselected;
                }
                if (tab.Label != null)
                {
                    UiFontRegistry.ApplyBold(tab.Label);
                    tab.Label.color = PlanPanelSkin.TabInk;
                    tab.Label.fontStyle = FontStyles.Normal;
                }
                if (tab.Outline != null)
                {
                    tab.Outline.effectDistance = new Vector2(2f, -2f);
                    tab.Outline.effectColor = selected
                        ? PlanPanelSkin.TabSelectedBorder
                        : new Color(PlanPanelSkin.TabHoverBorder.r, PlanPanelSkin.TabHoverBorder.g,
                            PlanPanelSkin.TabHoverBorder.b, 0f);
                }
                Shadow shadow = tab.Button != null ? tab.Button.GetComponent<Shadow>() : null;
                if (shadow != null)
                {
                    shadow.effectColor = selected
                        ? new Color(0.07f, 0.11f, 0.17f, 0.26f)
                        : new Color(0.07f, 0.11f, 0.17f, 0.14f);
                    shadow.effectDistance = new Vector2(0f, -2f);
                }
                if (Application.isPlaying && tab.Button != null)
                {
                    var lift = tab.Button.GetComponent<UiCardLift>();
                    if (lift == null) lift = tab.Button.gameObject.AddComponent<UiCardLift>();
                    lift.Configure(0f, false);
                    lift.ConfigureHover(null, PlanPanelSkin.TabHoverBorder, 1f, null, null, tab.Outline,
                        PlanPanelSkin.TabHoverBorder);
                    lift.RefreshBaseState();
                }
            }
        }

        private static bool IsLight(Color color)
        {
            return (color.r + color.g + color.b) / 3f > 0.5f;
        }

        private static bool IsItemTab(BuildCatalogTab tab)
        {
            return BuildCatalogRules.IsItemTab(tab);
        }

        private void RefreshSectionVisibility()
        {
            bool items = IsItemTab(_activeTab);
            bool rooms = _activeTab == BuildCatalogTab.Rooms;
            bool renovation = _activeTab == BuildCatalogTab.Renovation;
            bool staff = _activeTab == BuildCatalogTab.Staff;
            bool finance = _activeTab == BuildCatalogTab.Finance;
            SetActive(_buildSection, items || rooms || renovation);
            SetActive(_itemRoot, items);
            SetActive(_roomRoot, rooms);
            SetActive(_renovationRoot, renovation);
            SetActive(_cleanTrashButton, rooms);
            SetActive(_staffSection, staff);
            SetActive(_financeSection, finance);
            if (_candidateRoot != null) _candidateRoot.gameObject.SetActive(staff);
        }

        private static void SetActive(Transform target, bool active)
        {
            if (target != null && target.gameObject.activeSelf != active) target.gameObject.SetActive(active);
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active) target.SetActive(active);
        }

        public void BeginRebuild()
        {
            Resolve();
            UiLookup.ClearChildren(_itemRoot);
            UiLookup.ClearChildren(_roomRoot);
            UiLookup.ClearChildren(_renovationRoot);
            UiLookup.ClearChildren(_candidateRoot);
            _cards.Clear();
            _fades.Clear();
            _itemCount = 0;
            _roomCount = 0;
            _renovationCount = 0;
            _candidateCount = 0;
            if (_emptyText != null) _emptyText.gameObject.SetActive(false);
        }

        public void EndRebuild()
        {
            Resolve();
            RefreshSectionVisibility();
            ApplyLayout();
            UpdateEmptyState();
            if (_scrollTopPending) ResetScroll();
            if (_tabFadePending)
            {
                _tabFadePending = false;
                if (Application.isPlaying) StartTabFade();
            }
        }

        private void StartTabFade()
        {
            _fades.Clear();
            for (int i = 0; i < _cards.Count; i++)
            {
                Button card = _cards[i];
                if (card == null) continue;
                CanvasGroup group = card.GetComponent<CanvasGroup>();
                if (group == null) group = card.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0f;
                _fades.Add(new CardFade { Group = group, Elapsed = 0f });
            }
        }

        private void UpdateCardFades()
        {
            if (_fades.Count == 0) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = _fades.Count - 1; i >= 0; i--)
            {
                CardFade fade = _fades[i];
                if (fade == null || fade.Group == null)
                {
                    _fades.RemoveAt(i);
                    continue;
                }
                fade.Elapsed += dt;
                float alpha = PlanPanelSkin.TabFadeAlpha(fade.Elapsed);
                fade.Group.alpha = alpha;
                if (fade.Elapsed >= PlanPanelSkin.TabFadeSeconds)
                {
                    fade.Group.alpha = 1f;
                    _fades.RemoveAt(i);
                }
            }
        }

        private void UpdateEmptyState()
        {
            if (_emptyText == null) return;
            bool show = false;
            if (IsItemTab(_activeTab)) show = _itemCount == 0;
            else if (_activeTab == BuildCatalogTab.Rooms) show = _roomCount == 0;
            else if (_activeTab == BuildCatalogTab.Renovation) show = _renovationCount == 0;
            else if (_activeTab == BuildCatalogTab.Staff) show = _candidateCount == 0;
            _emptyText.gameObject.SetActive(show);
        }

        public Button AddItemCard(string cardName, Sprite sprite, string monogram, string title, string price,
            string upkeep, string effect, string badge, bool locked, bool selected, Color imageAreaColor,
            Action onClick, bool affordable = true, string lockHint = null)
        {
            bool themeCard = BuildCatalogRules.IsThemeCard(cardName, monogram);
            if (themeCard)
            {
                // INT-THEME: önce controller'ın ThemeKind'a göre geçirdiği P12
                // illüstrasyonu; yoksa başlıktan çözülen P12 illüstrasyonu;
                // o da yoksa eski prosedürel palet önizlemesi (fallback).
                if (sprite == null) sprite = ResolveThemeArtSpriteByTitle(title);
                if (sprite == null) sprite = ResolveThemePreviewSprite(title);
                monogram = "";
            }
            if (sprite == null && (string.IsNullOrEmpty(monogram) || monogram.Trim().Length < 2))
                monogram = BuildCatalogRules.FallbackMonogram(title);

            PlanCardState state = PlanPanelSkin.CardStateFor(locked, selected, affordable);
            Button button = CreatePlanCard(_itemRoot, cardName, sprite, monogram, title, price, upkeep, effect,
                badge, state, imageAreaColor, onClick, lockHint);
            ApplyCatalogIconFraming(button, sprite, themeCard, state);
            PlaceCard(button, _itemCount++);
            ApplyCardChrome(button, badge, locked, affordable, lockHint);
            return button;
        }

        /// <summary>
        /// Yeni nesil katalog kartı: yuvarlak 16 px sıcak krem gövde + çift yumuşak
        /// gölge, pastel vitrin (eşya + zemin gölgesi), tip rozeti, 19 Bold ad,
        /// coin + 18 Bold altın fiyat, sağda gri bakım, renkli etki çipleri,
        /// altın çerçeve (seçili/hover) ve kilitliyse lacivert katman + altın kilit
        /// madalyonu + "Tier 2" çipi.
        /// </summary>
        private Button CreatePlanCard(Transform parent, string cardName, Sprite sprite, string monogram,
            string title, string price, string upkeep, string effect, string badge, PlanCardState state,
            Color showcaseColor, Action onClick, string lockHint)
        {
            if (parent == null) return null;
            bool locked = state == PlanCardState.Locked;
            var obj = new GameObject(string.IsNullOrEmpty(cardName) ? "CatalogCard" : cardName,
                typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(BuildCatalogRules.CardWidth, BuildCatalogRules.CardHeight);

            var image = obj.GetComponent<Image>();
            PlanPanelSkin.ApplyRounded(image, Mathf.RoundToInt(BuildCatalogRules.CardCornerRadius));
            image.color = PlanPanelSkin.CardSurfaceFor(state);
            image.raycastTarget = true;

            var shadowPrimary = obj.AddComponent<Shadow>();
            shadowPrimary.effectColor = PlanPanelSkin.CardShadow;
            shadowPrimary.effectDistance = new Vector2(0f, -3f);
            shadowPrimary.useGraphicAlpha = true;
            var shadowSecondary = obj.AddComponent<Shadow>();
            shadowSecondary.effectColor = PlanPanelSkin.CardShadowSoft;
            shadowSecondary.effectDistance = new Vector2(0f, -7f);
            shadowSecondary.useGraphicAlpha = true;

            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.03f, 1.03f, 1.03f, 1f),
                pressedColor = new Color(0.97f, 0.97f, 0.97f, 1f),
                selectedColor = Color.white,
                disabledColor = Color.white,
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            button.interactable = !locked;
            if (onClick != null) button.onClick.AddListener(delegate { onClick(); });

            // 1) Pastel vitrin
            Image showcase = CreateCardImage("ImageArea", obj.transform,
                PlanPanelSkin.CardShowcaseColorFor(showcaseColor, state), 12);
            PlaceCardRect(showcase.rectTransform, BuildCatalogRules.CardShowcaseInset,
                BuildCatalogRules.CardShowcaseTop, BuildCatalogRules.CardShowcaseWidth,
                BuildCatalogRules.CardShowcaseHeight);

            // 2) Eşya zemin gölgesi + büyük eşya görseli / monogram
            Image itemShadow = CreateCardImage("ItemShadow", obj.transform,
                new Color(1f, 1f, 1f, state == PlanCardState.Unaffordable ? 0.55f : 1f), 0);
            itemShadow.sprite = itemShadowSprite;
            if (itemShadow.sprite == null)
            {
                itemShadow.enabled = false;
            }
            PlaceCardRect(itemShadow.rectTransform, 40f, 97f, 156f, 16f);

            if (sprite != null)
            {
                Image icon = CreateCardImage("ItemSprite", obj.transform, PlanPanelSkin.CardSpriteTintFor(state), 0);
                icon.sprite = sprite;
                icon.preserveAspect = true;
                PlaceCardRect(icon.rectTransform, 62f, 6f, BuildCatalogRules.CardIconVisibleHeight,
                    BuildCatalogRules.CardIconVisibleHeight);
            }
            else if (!string.IsNullOrEmpty(monogram))
            {
                TextMeshProUGUI mono = CreateCardText("MonogramText", obj.transform, monogram, 36f,
                    PlanPanelSkin.CardNameColorFor(state), true, false, TextAlignmentOptions.Center);
                PlaceCardRect(mono.rectTransform, BuildCatalogRules.CardShowcaseInset,
                    BuildCatalogRules.CardShowcaseTop, BuildCatalogRules.CardShowcaseWidth,
                    BuildCatalogRules.CardShowcaseHeight);
            }

            // 3) Üst köşe tip rozeti (TABLE / SLOT / DECOR ...)
            string badgeLabel = string.IsNullOrEmpty(badge) ? "" : badge.Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(badgeLabel)) CreateTypeBadge(obj.transform, badgeLabel);

            // 4) Ad (19 Bold lacivert)
            TextMeshProUGUI nameText = CreateCardText("NameText", obj.transform, title,
                BuildCatalogRules.CardNameFontSize, PlanPanelSkin.CardNameColorFor(state), true, false,
                TextAlignmentOptions.Left);
            PlaceCardRect(nameText.rectTransform, BuildCatalogRules.CardSidePadding,
                BuildCatalogRules.CardNameTop, BuildCatalogRules.CardWidth - 2f * BuildCatalogRules.CardSidePadding,
                BuildCatalogRules.CardNameHeight);
            nameText.enableAutoSizing = true;
            nameText.fontSizeMax = BuildCatalogRules.CardNameFontSize;
            nameText.fontSizeMin = BuildCatalogRules.CardTextMinSize;
            nameText.overflowMode = TextOverflowModes.Ellipsis;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;

            // 5) Fiyat satırı: coin + 18 Bold altın fiyat, sağda 15 px gri bakım
            bool hasPrice = !string.IsNullOrEmpty(price);
            if (hasPrice)
            {
                Image coin = CreateCardImage("CoinIcon", obj.transform,
                    coinSprite != null ? Color.white : PlanPanelSkin.CardPriceGold, 0);
                coin.sprite = coinSprite != null ? coinSprite : UiGameBits.Icon(UiGameBits.UiGameIcon.Revenue);
                coin.preserveAspect = true;
                PlaceCardRect(coin.rectTransform, BuildCatalogRules.CardCoinLeft,
                    BuildCatalogRules.CardCoinTop, BuildCatalogRules.CardCoinSize, BuildCatalogRules.CardCoinSize);
                TextMeshProUGUI priceText = CreateCardText("PriceText", obj.transform, price,
                    BuildCatalogRules.CardPriceFontSize, PlanPanelSkin.CardPriceColorFor(state), true, false,
                    TextAlignmentOptions.Left);
                PlaceCardRect(priceText.rectTransform, BuildCatalogRules.CardPriceLeft,
                    BuildCatalogRules.CardPriceTop, BuildCatalogRules.CardPriceWidth,
                    BuildCatalogRules.CardPriceHeight);
                priceText.enableAutoSizing = true;
                priceText.fontSizeMax = BuildCatalogRules.CardPriceFontSize;
                priceText.fontSizeMin = BuildCatalogRules.CardTextMinSize;
                priceText.overflowMode = TextOverflowModes.Ellipsis;
                priceText.textWrappingMode = TextWrappingModes.NoWrap;
            }
            if (!string.IsNullOrEmpty(upkeep))
            {
                TextMeshProUGUI upkeepText = CreateCardText("UpkeepText", obj.transform, upkeep,
                    BuildCatalogRules.CardUpkeepFontSize, PlanPanelSkin.CardUpkeepColorFor(state), false, true,
                    TextAlignmentOptions.Right);
                PlaceCardRect(upkeepText.rectTransform, BuildCatalogRules.CardUpkeepLeft,
                    BuildCatalogRules.CardPriceTop + 2f,
                    BuildCatalogRules.CardWidth - BuildCatalogRules.CardUpkeepLeft -
                    BuildCatalogRules.CardUpkeepRightMargin, BuildCatalogRules.CardEffectChipHeight);
                upkeepText.overflowMode = TextOverflowModes.Ellipsis;
                upkeepText.textWrappingMode = TextWrappingModes.NoWrap;
            }

            // 6) Renkli etki çipleri ("+4 Cap" yeşil, "+2 Att" altın ...) veya düz ipucu
            CreateEffectChips(obj.transform, effect);

            // 7) Altın çerçeve (seçili/hover)
            Image border = null;
            Outline outlineFallback = null;
            if (cardBorderSprite != null)
            {
                border = CreateCardImage("CardBorder", obj.transform, PlanPanelSkin.CardBorderColorFor(state), 0);
                border.sprite = cardBorderSprite;
                border.type = Image.Type.Sliced;
                var borderRect = border.rectTransform;
                borderRect.anchorMin = Vector2.zero;
                borderRect.anchorMax = Vector2.one;
                borderRect.offsetMin = Vector2.zero;
                borderRect.offsetMax = Vector2.zero;
            }
            else
            {
                outlineFallback = obj.AddComponent<Outline>();
                outlineFallback.effectDistance = new Vector2(2f, -2f);
                outlineFallback.effectColor = PlanPanelSkin.CardBorderColorFor(state);
            }

            // 8) Kilit katmanı: yarı saydam lacivert örtü + altın kilit madalyonu + "Tier 2" çipi
            if (locked)
            {
                Image overlay = CreateCardImage("LockOverlay", obj.transform, PlanPanelSkin.CardLockOverlay, 16);
                var overlayRect = overlay.rectTransform;
                overlayRect.anchorMin = Vector2.zero;
                overlayRect.anchorMax = Vector2.one;
                overlayRect.offsetMin = Vector2.zero;
                overlayRect.offsetMax = Vector2.zero;

                float medalSize = BuildCatalogRules.CardLockMedalSize;
                Image medal = CreateCardImage("LockMedal", obj.transform, Color.white, 0);
                if (lockMedalSprite != null)
                {
                    medal.sprite = lockMedalSprite;
                    medal.color = Color.white;
                }
                else
                {
                    medal.sprite = UiGameBits.Circle();
                    medal.color = PlanPanelSkin.Gold;
                    Image glyph = CreateCardImage("LockGlyph", medal.transform, PlanPanelSkin.InkNavy, 0);
                    glyph.sprite = UiGameBits.Icon(UiGameBits.UiGameIcon.Lock);
                    glyph.preserveAspect = true;
                    var glyphRect = glyph.rectTransform;
                    glyphRect.anchorMin = new Vector2(0.5f, 0.5f);
                    glyphRect.anchorMax = new Vector2(0.5f, 0.5f);
                    glyphRect.pivot = new Vector2(0.5f, 0.5f);
                    glyphRect.anchoredPosition = Vector2.zero;
                    glyphRect.sizeDelta = new Vector2(medalSize * 0.46f, medalSize * 0.46f);
                }
                PlaceCardRect(medal.rectTransform, (BuildCatalogRules.CardWidth - medalSize) * 0.5f,
                    BuildCatalogRules.CardLockMedalTop, medalSize, medalSize);

                Image lockChip = CreateCardImage("LockChip", obj.transform, PlanPanelSkin.Gold, 12);
                PlaceCardRect(lockChip.rectTransform,
                    (BuildCatalogRules.CardWidth - BuildCatalogRules.CardLockChipWidth) * 0.5f,
                    BuildCatalogRules.CardLockChipTop, BuildCatalogRules.CardLockChipWidth,
                    BuildCatalogRules.CardLockChipHeight);
                TextMeshProUGUI lockLabel = CreateCardText("Label", lockChip.transform,
                    string.IsNullOrEmpty(lockHint) ? "Tier 2" : lockHint.Trim(), BuildCatalogRules.CardBadgeFontSize,
                    PlanPanelSkin.ContextChipInk, true, false, TextAlignmentOptions.Center);
                var lockLabelRect = lockLabel.rectTransform;
                lockLabelRect.anchorMin = Vector2.zero;
                lockLabelRect.anchorMax = Vector2.one;
                lockLabelRect.offsetMin = new Vector2(4f, 0f);
                lockLabelRect.offsetMax = new Vector2(-4f, 0f);
            }
            return button;
        }

        private static Image CreateCardImage(string name, Transform parent, Color color, int radius)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            if (radius > 0)
            {
                image.sprite = UiGameBits.Rounded(radius);
                image.type = Image.Type.Sliced;
            }
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI CreateCardText(string name, Transform parent, string text, float size,
            Color color, bool bold, bool semiBold, TextAlignmentOptions alignment)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = size;
            tmp.enableAutoSizing = false;
            tmp.alignment = alignment;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            if (bold) UiFontRegistry.ApplyBold(tmp);
            else if (semiBold) UiFontRegistry.ApplySemiBold(tmp);
            else UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        private static void PlaceCardRect(RectTransform rect, float x, float top, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void CreateTypeBadge(Transform card, string label)
        {
            float textWidth = PlanPanelSkin.EstimateBoldTextWidth(label, BuildCatalogRules.CardBadgeFontSize);
            float width = Mathf.Clamp(textWidth + 18f, 44f, BuildCatalogRules.CardBadgeMaxWidth);
            var badgeObj = new GameObject("TypeBadge", typeof(RectTransform), typeof(Image));
            badgeObj.transform.SetParent(card, false);
            var badgeRect = badgeObj.GetComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(1f, 1f);
            badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.pivot = new Vector2(1f, 1f);
            badgeRect.anchoredPosition = new Vector2(-BuildCatalogRules.CardBadgeRight,
                -BuildCatalogRules.CardBadgeTop);
            badgeRect.sizeDelta = new Vector2(width, BuildCatalogRules.CardBadgeHeight);
            var badgeImage = badgeObj.GetComponent<Image>();
            badgeImage.sprite = UiGameBits.Rounded(11);
            badgeImage.type = Image.Type.Sliced;
            badgeImage.color = PlanPanelSkin.CardBadgeBack;
            badgeImage.raycastTarget = false;
            TextMeshProUGUI text = CreateCardText("Label", badgeObj.transform, label,
                BuildCatalogRules.CardBadgeFontSize, PlanPanelSkin.InkNavy, true, false,
                TextAlignmentOptions.Center);
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(5f, 0f);
            textRect.offsetMax = new Vector2(-5f, 0f);
        }

        private static void CreateEffectChips(Transform card, string effect)
        {
            var rootObj = new GameObject("EffectChips", typeof(RectTransform));
            rootObj.transform.SetParent(card, false);
            var root = rootObj.GetComponent<RectTransform>();
            PlaceCardRect(root, BuildCatalogRules.CardSidePadding, BuildCatalogRules.CardEffectTop,
                BuildCatalogRules.CardWidth - 2f * BuildCatalogRules.CardSidePadding,
                BuildCatalogRules.CardEffectHeight);
            var chips = PlanPanelSkin.ParseEffectChips(effect);
            if (chips.Count == 0) return;
            if (chips.Count == 1 && chips[0].Kind == PlanEffectKind.Text)
            {
                TextMeshProUGUI plain = CreateCardText("EffectText", root, chips[0].Label,
                    BuildCatalogRules.CardEffectFontSize, PlanPanelSkin.InkMuted, false, true,
                    TextAlignmentOptions.Left);
                var plainRect = plain.rectTransform;
                plainRect.anchorMin = Vector2.zero;
                plainRect.anchorMax = Vector2.one;
                plainRect.offsetMin = Vector2.zero;
                plainRect.offsetMax = Vector2.zero;
                plain.overflowMode = TextOverflowModes.Ellipsis;
                plain.enableAutoSizing = true;
                plain.fontSizeMax = BuildCatalogRules.CardEffectFontSize;
                plain.fontSizeMin = BuildCatalogRules.CardTextMinSize;
                return;
            }
            float x = 0f;
            int max = Mathf.Min(chips.Count, 2);
            for (int i = 0; i < max; i++)
            {
                PlanEffectChip chip = chips[i];
                float chipWidth = PlanPanelSkin.EffectChipWidth(chip.Label);
                if (i > 0 && x + chipWidth > BuildCatalogRules.CardWidth - 2f * BuildCatalogRules.CardSidePadding)
                {
                    chipWidth = Mathf.Max(40f, BuildCatalogRules.CardWidth - 2f * BuildCatalogRules.CardSidePadding - x);
                }
                Image bg = CreateCardImage("EffectChip" + (i + 1), root, PlanPanelSkin.EffectBack(chip.Kind), 11);
                PlaceCardRect(bg.rectTransform, x, 0f, chipWidth, BuildCatalogRules.CardEffectChipHeight);
                Image icon = CreateCardImage("Icon", bg.transform, PlanPanelSkin.EffectInk(chip.Kind), 0);
                icon.sprite = UiGameBits.Icon(PlanPanelSkin.EffectIcon(chip.Kind));
                icon.preserveAspect = true;
                PlaceCardRect(icon.rectTransform, 7f, 5f, BuildCatalogRules.CardEffectIconSize,
                    BuildCatalogRules.CardEffectIconSize);
                TextMeshProUGUI label = CreateCardText("Label", bg.transform, chip.Label,
                    BuildCatalogRules.CardEffectFontSize, PlanPanelSkin.EffectInk(chip.Kind), true, false,
                    TextAlignmentOptions.Left);
                PlaceCardRect(label.rectTransform, 22f, 0f, chipWidth - 26f,
                    BuildCatalogRules.CardEffectChipHeight);
                label.overflowMode = TextOverflowModes.Ellipsis;
                x += chipWidth + BuildCatalogRules.CardEffectChipGap;
            }
        }

        /// <summary>Kart cilası: 4 px hover kalkması, gölge büyümesi, altın çerçeve ve basınca pop.</summary>
        private void ApplyCardChrome(Button card, string badge, bool locked, bool affordable, string lockHint)
        {
            if (card == null) return;
            Image border = UiLookup.FindImage(card.transform, "CardBorder");
            Outline outline = border == null ? card.GetComponent<Outline>() : null;
            Shadow[] shadows = card.GetComponents<Shadow>();
            var lift = card.GetComponent<UiCardLift>();
            if (lift == null) lift = card.gameObject.AddComponent<UiCardLift>();
            lift.Configure(BuildCatalogRules.CardLiftPixels, locked);
            lift.ConfigureHover(border, PlanPanelSkin.CardBorderHover, PlanPanelSkin.CardPressScale,
                shadows.Length > 0 ? shadows[0] : null,
                shadows.Length > 1 ? shadows[1] : null,
                outline, outline != null ? PlanPanelSkin.CardBorderGold : (Color?)null);
            lift.RefreshBaseState();
        }

        private void ApplyCatalogIconFraming(Button button, Sprite sprite, bool themeCard, PlanCardState state)
        {
            if (button == null) return;
            Transform icon = button.transform.Find("ItemSprite");
            Transform shadow = button.transform.Find("ItemShadow");
            if (themeCard)
            {
                if (shadow != null) shadow.gameObject.SetActive(false);
                if (icon == null) return;
                var themeRect = icon.GetComponent<RectTransform>();
                if (themeRect == null) return;
                themeRect.sizeDelta = new Vector2(BuildCatalogRules.ThemePreviewIconWidth,
                    BuildCatalogRules.ThemePreviewIconHeight);
                themeRect.anchoredPosition = new Vector2(
                    (BuildCatalogRules.CardWidth - BuildCatalogRules.ThemePreviewIconWidth) * 0.5f,
                    -(BuildCatalogRules.CardShowcaseTop +
                      (BuildCatalogRules.CardShowcaseHeight - BuildCatalogRules.ThemePreviewIconHeight) * 0.5f));
                return;
            }
            if (sprite == null)
            {
                // Monogram kartları: vitrin ortasında yumuşak zemin gölgesi
                if (shadow != null)
                {
                    shadow.gameObject.SetActive(true);
                    var shadowRect = shadow.GetComponent<RectTransform>();
                    if (shadowRect != null)
                    {
                        shadowRect.sizeDelta = new Vector2(96f, 16f);
                        shadowRect.anchoredPosition = new Vector2(
                            (BuildCatalogRules.CardWidth - 96f) * 0.5f,
                            -(BuildCatalogRules.CardShowcaseTop + BuildCatalogRules.CardShowcaseHeight - 22f));
                    }
                }
                return;
            }
            if (icon == null) return;
            var rect = icon.GetComponent<RectTransform>();
            if (rect == null) return;
            var image = icon.GetComponent<Image>();
            Vector2 fit = new Vector2(BuildCatalogRules.CardIconVisibleHeight, BuildCatalogRules.CardIconVisibleHeight);
            Rect crop;
            if (BuildCatalogRules.TryGetCardArtCrop(sprite.name, out crop))
            {
                Sprite cropped = ResolveCroppedCardSprite(sprite, crop);
                if (image != null && cropped != null)
                {
                    image.sprite = cropped;
                    image.preserveAspect = true;
                    image.color = PlanPanelSkin.CardSpriteTintFor(state);
                }
                fit = BuildCatalogRules.CardIconFitSize(crop.width, crop.height);
            }
            else if (BuildCatalogRules.IsCompactCardSprite(sprite))
            {
                float legacy = BuildCatalogRules.CardIconSizeFor(sprite);
                fit = new Vector2(legacy, legacy);
            }
            rect.sizeDelta = fit;
            rect.anchoredPosition = new Vector2(
                (BuildCatalogRules.CardWidth - fit.x) * 0.5f,
                -(BuildCatalogRules.CardShowcaseTop + (BuildCatalogRules.CardShowcaseHeight - fit.y) * 0.5f));
            if (shadow != null)
            {
                shadow.gameObject.SetActive(true);
                var shadowRect = shadow.GetComponent<RectTransform>();
                if (shadowRect != null)
                {
                    float shadowWidth = Mathf.Clamp(fit.x * 0.74f, 72f, 156f);
                    shadowRect.sizeDelta = new Vector2(shadowWidth, 16f);
                    shadowRect.anchoredPosition = new Vector2(
                        (BuildCatalogRules.CardWidth - shadowWidth) * 0.5f,
                        -(BuildCatalogRules.CardShowcaseTop + BuildCatalogRules.CardShowcaseHeight - 22f));
                }
            }
        }

        /// <summary>
        /// Kart ikonunu saydam olmayan içerik kutusuna kırpar; görsel alanı
        /// (112 px yükseklik) tutarlı doldurur. Kaynak doku okunabilir olmak
        /// zorunda değildir (Sprite.Create alt-dikdörtgen kullanır).
        /// </summary>
        private Sprite ResolveCroppedCardSprite(Sprite source, Rect normalizedCrop)
        {
            if (source == null || source.texture == null) return source;
            string key = source.name + "|" + Mathf.RoundToInt(source.rect.width) + "x"
                + Mathf.RoundToInt(source.rect.height);
            Sprite cached;
            if (_croppedCardSprites.TryGetValue(key, out cached) && cached != null) return cached;
            Rect src = source.rect;
            var pixelRect = new Rect(
                src.x + normalizedCrop.x * src.width,
                src.y + normalizedCrop.y * src.height,
                normalizedCrop.width * src.width,
                normalizedCrop.height * src.height);
            float ppu = source.pixelsPerUnit > 0f ? source.pixelsPerUnit : 100f;
            Sprite cropped = Sprite.Create(source.texture, pixelRect, new Vector2(0.5f, 0.5f), ppu, 0,
                SpriteMeshType.FullRect);
            cropped.name = source.name + "_fit";
            _croppedCardSprites[key] = cropped;
            return cropped;
        }

        /// <summary>
        /// P12 tema kartı illüstrasyonu (INT-THEME): ThemeKind → atanmış sprite.
        /// Ressam atanmamışsa veya tema kapsam dışıysa (Automatic / Retro Las Vegas)
        /// null döner; çağıran eski prosedürel önizlemeye düşer.
        /// </summary>
        public Sprite ResolveThemeArtSprite(ThemeKind theme)
        {
            return ResolveThemeArtSpriteByKey(PlanPanelSkin.ThemeArtSpriteKey(theme));
        }

        public Sprite ResolveThemeArtSpriteByTitle(string title)
        {
            return ResolveThemeArtSpriteByKey(PlanPanelSkin.ThemeArtSpriteKeyForTitle(title));
        }

        private Sprite ResolveThemeArtSpriteByKey(string key)
        {
            switch (key)
            {
                case PlanPanelSkin.ThemeArtCoffeehouseKey: return themeCardArtCoffeehouse;
                case PlanPanelSkin.ThemeArtNeonClubKey: return themeCardArtNeonClub;
                case PlanPanelSkin.ThemeArtPalaceKey: return themeCardArtPalace;
                case PlanPanelSkin.ThemeArtAutomaticKey: return themeCardArtAutomatic;
                case PlanPanelSkin.ThemeArtVegasKey: return themeCardArtVegas;
                default: return null;
            }
        }

        /// <summary>Tema kartı için oda duvar/zemin/vurgu paletini gösteren önizleme sprite'ı.</summary>
        public Sprite ResolveThemePreviewSprite(string title)
        {
            string key = BuildCatalogRules.ThemePreviewKey(title);
            Sprite cached;
            if (_themePreviewSprites.TryGetValue(key, out cached) && cached != null) return cached;
            Color wall, floor, accent;
            BuildCatalogRules.ThemePreviewPalette(key, out wall, out floor, out accent);
            Sprite sprite = BuildThemePreviewSprite(key, wall, floor, accent);
            _themePreviewSprites[key] = sprite;
            return sprite;
        }

        private static Sprite BuildThemePreviewSprite(string key, Color wall, Color floor, Color accent)
        {
            const int width = 392;
            const int height = 208;
            const float cornerRadius = 26f;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[width * height];
            Color wallDark = new Color(wall.r * 0.72f, wall.g * 0.72f, wall.b * 0.72f, 1f);
            Color accentDark = new Color(accent.r * 0.62f, accent.g * 0.62f, accent.b * 0.62f, 1f);
            for (int y = 0; y < height; y++)
            {
                float v = 1f - (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float qx = Mathf.Max(0f, Mathf.Max(cornerRadius - (x + 0.5f), (x + 0.5f) - (width - cornerRadius)));
                    float qy = Mathf.Max(0f, Mathf.Max(cornerRadius - (y + 0.5f), (y + 0.5f) - (height - cornerRadius)));
                    float cornerDist = Mathf.Sqrt(qx * qx + qy * qy);
                    float mask = Mathf.Clamp01(cornerRadius - cornerDist + 0.5f);
                    if (mask <= 0f) { pixels[y * width + x] = new Color(0f, 0f, 0f, 0f); continue; }

                    Color c;
                    if (v < 0.60f)
                    {
                        float t = v / 0.60f;
                        c = Color.Lerp(wall, wallDark, t * 0.85f);
                        float panel = Mathf.Abs(Mathf.Repeat(u * 6f, 1f) - 0.5f);
                        if (panel > 0.47f) c = Color.Lerp(c, wallDark, 0.35f);
                        if (v > 0.565f && v < 0.60f) c = accent;
                        else if (v > 0.545f && v <= 0.565f) c = accentDark;
                        if (v < 0.07f) c = Color.Lerp(c, new Color(0f, 0f, 0f, 1f), 0.22f * (1f - v / 0.07f));
                    }
                    else
                    {
                        c = floor;
                        float diag = Mathf.Abs(Mathf.Repeat((u * width + (height - y)) / 34f, 1f) - 0.5f);
                        if (diag > 0.45f) c = Color.Lerp(c, accentDark, 0.22f);
                        float dx = Mathf.Abs(u - 0.5f) / 0.26f;
                        float dy = Mathf.Abs(v - 0.81f) / 0.13f;
                        float diamond = dx + dy;
                        if (diamond < 0.94f)
                        {
                            c = accent;
                            if (diamond > 0.80f) c = Color.Lerp(accent, accentDark, 0.55f);
                            else if (diamond < 0.42f) c = Color.Lerp(accent, accentDark, 0.35f);
                        }
                        else if (diamond < 1.04f)
                        {
                            c = Color.Lerp(c, accentDark, 0.75f);
                        }
                        float depth = Mathf.Clamp01((v - 0.60f) / 0.40f);
                        c = Color.Lerp(c, new Color(0f, 0f, 0f, 1f), 0.10f + 0.10f * depth);
                    }
                    float side = Mathf.Abs(u - 0.5f) * 2f;
                    c = Color.Lerp(c, new Color(0f, 0f, 0f, 1f), 0.14f * side * side);
                    if (key == "automatic" && v > 0.40f && v < 0.54f && u > 0.62f && u < 0.90f)
                    {
                        int dot = Mathf.Clamp((int)((u - 0.62f) / 0.07f), 0, 3);
                        Color[] dots =
                        {
                            new Color32(0xE0, 0xB9, 0x7E, 0xFF), new Color32(0xF2, 0x5F, 0xA8, 0xFF),
                            new Color32(0xF2, 0xC1, 0x4E, 0xFF), new Color32(0xE6, 0xB9, 0x5C, 0xFF)
                        };
                        float cx = 0.62f + (dot + 0.5f) * 0.07f;
                        float du = (u - cx) / 0.028f;
                        float dv = (v - 0.47f) / 0.053f;
                        if (du * du + dv * dv < 1f) c = dots[dot];
                    }
                    c.a = 1f;
                    pixels[y * width + x] = new Color(c.r, c.g, c.b, mask);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
            sprite.name = "ThemePreview_" + key;
            return sprite;
        }

        public Button AddRoomCard(string cardName, Sprite sprite, string monogram, string title, string price,
            string upkeep, string effect, string badge, bool selected, Color imageAreaColor, Action onClick)
        {
            return AddSecondaryCard(_roomRoot, "ROOM", ref _roomCount, cardName, sprite, monogram, title, price,
                upkeep, effect, badge, selected, imageAreaColor, onClick);
        }

        public Button AddRenovationCard(string cardName, Sprite sprite, string monogram, string title, string price,
            string upkeep, string effect, string badge, bool selected, Color imageAreaColor, Action onClick)
        {
            return AddSecondaryCard(_renovationRoot, "UPGRADE", ref _renovationCount, cardName, sprite, monogram,
                title, price, upkeep, effect, badge, selected, imageAreaColor, onClick);
        }

        public Button AddCandidateCard(string cardName, Sprite sprite, string monogram, string title, string price,
            string upkeep, string effect, string badge, bool selected, Color imageAreaColor, Action onClick)
        {
            return AddSecondaryCard(_candidateRoot, "CANDIDATE", ref _candidateCount, cardName, sprite, monogram,
                title, price, upkeep, effect, badge, selected, imageAreaColor, onClick);
        }

        private Button AddSecondaryCard(Transform parent, string kind, ref int counter, string cardName, Sprite sprite,
            string monogram, string title, string price, string upkeep, string effect, string badge, bool selected,
            Color imageAreaColor, Action onClick)
        {
            if (sprite == null && (string.IsNullOrEmpty(monogram) || monogram.Trim().Length < 2))
                monogram = BuildCatalogRules.FallbackMonogram(title);
            PlanCardState state = PlanPanelSkin.CardStateFor(false, selected, true);
            Button button = CreatePlanCard(parent, cardName, sprite, monogram, title, price, upkeep, effect, badge,
                state, imageAreaColor, onClick, null);
            ApplyCatalogIconFraming(button, sprite, false, state);
            PlaceCard(button, counter++);
            ApplyCardChrome(button, badge, false, true, null);
            return button;
        }

        private void PlaceCard(Button card, int index)
        {
            if (card == null) return;
            var rect = card.GetComponent<RectTransform>();
            if (rect == null) return;
            float x;
            float y;
            BuildCatalogRules.GridCardOffset(index, out x, out y);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x + BuildCatalogRules.CardWidth * 0.5f,
                -(y + BuildCatalogRules.CardHeight * 0.5f));
            rect.sizeDelta = new Vector2(BuildCatalogRules.CardWidth, BuildCatalogRules.CardHeight);
            if (!_cards.Contains(card)) _cards.Add(card);
        }

        private static float GridHeight(int count)
        {
            return BuildCatalogRules.GridHeight(count);
        }

        private void ApplyLayout()
        {
            float itemHeight = GridHeight(_itemCount);
            float roomHeight = GridHeight(_roomCount);
            float renovationHeight = GridHeight(_renovationCount);
            float candidateHeight = GridHeight(_candidateCount);
            // Bölüm genişliği panelin iç genişliği (484) — kart ızgarası
            // (2×236 + 12 = 484) panelle aynı hizada, taşma/kesilme yok.
            const float width = BuildCatalogRules.PanelInnerWidth;

            PlaceSection(_itemRoot as RectTransform, 0f, width, itemHeight);
            const float trashBand = 48f;
            PlaceSection(_roomRoot as RectTransform, trashBand, width, roomHeight);
            PlaceSection(_renovationRoot as RectTransform, 0f, width, renovationHeight);
            float buildHeight = 0f;
            if (IsItemTab(_activeTab)) buildHeight = itemHeight;
            else if (_activeTab == BuildCatalogTab.Rooms) buildHeight = trashBand + roomHeight;
            else if (_activeTab == BuildCatalogTab.Renovation) buildHeight = renovationHeight;
            PlaceSection(_buildSection as RectTransform, 0f, width, buildHeight);

            const float staffHeader = 88f;
            PlaceSection(_candidateRoot as RectTransform, staffHeader, width, candidateHeight);
            PlaceSection(_staffSection as RectTransform, 0f, width, staffHeader + candidateHeight);

            float financeHeight = 340f;
            PlaceSection(_financeSection as RectTransform, 0f, width, financeHeight);

            float contentHeight = 0f;
            if (IsItemTab(_activeTab)) contentHeight = buildHeight;
            else if (_activeTab == BuildCatalogTab.Rooms || _activeTab == BuildCatalogTab.Renovation) contentHeight = buildHeight;
            else if (_activeTab == BuildCatalogTab.Staff) contentHeight = staffHeader + candidateHeight;
            else if (_activeTab == BuildCatalogTab.Finance) contentHeight = financeHeight;

            if (_content != null)
            {
                _content.anchorMin = new Vector2(0f, 1f);
                _content.anchorMax = new Vector2(1f, 1f);
                _content.pivot = new Vector2(0.5f, 1f);
                // 4 px taşma payı: üst sıradaki kartın hover kalkması/çerçevesi kırpılmaz.
                _content.offsetMin = new Vector2(4f, -Mathf.Max(contentHeight + 8f, 1f));
                _content.offsetMax = new Vector2(-4f, -4f);
            }
        }

        private static void PlaceSection(RectTransform rect, float top, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(0f, -top);
            rect.sizeDelta = new Vector2(width, Mathf.Max(1f, height));
        }

        public void ResetScroll()
        {
            _scrollTopPending = false;
            if (_scrollRect == null) return;
            _scrollRect.verticalNormalizedPosition = 1f;
            if (_content != null) _content.anchoredPosition = new Vector2(_content.anchoredPosition.x, 0f);
        }

        public void SetBuildChromeVisible(bool visible)
        {
            Resolve();
            if (_ribbon != null && _ribbon.activeSelf != visible) _ribbon.SetActive(visible);
            if (_actionBar != null && _actionBar.activeSelf != visible) _actionBar.SetActive(visible);
        }

        public void SetNightlyUpkeep(int amount)
        {
            UiLookup.SetText(_upkeepValueText, HudTextFormatter.FormatCash(Mathf.Max(0, amount)));
        }

        public void SetActionStates(bool canRotate, bool canMove, bool canSell, bool canDone)
        {
            if (_rotateButton != null) _rotateButton.interactable = canRotate;
            if (_moveButton != null) _moveButton.interactable = canMove;
            if (_sellButton != null) _sellButton.interactable = canSell;
            if (_doneButton != null) _doneButton.interactable = canDone;
        }
    }
}
