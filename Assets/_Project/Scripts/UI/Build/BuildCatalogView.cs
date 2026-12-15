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
        // FIX-11 (r10): ad 19 (alt sınır 18), fiyat 17, bakım/etki 16 px; kart 224×196.
        public const float CardTextMinSize = 16f;
        public const float CardNameTop = 116f;
        public const float CardNameHeight = 26f;
        public const float CardPriceTop = 143f;
        public const float CardEffectTop = 167f;
        public const float CardTextHeight = 22f;
        public const float CardPriceLeft = 12f;
        public const float CardPriceWidth = 110f;
        public const float CardUpkeepLeft = 122f;
        public const float CardUpkeepRightMargin = 12f;
        public const float CardSidePadding = 12f;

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

        // FIX-7/FIX-11 PLAN paneli iç yerleşimi (PanelRoot koordinatları, 520×854).
        // İçerik yatayda 28 px içeride (464 px): 9-slice altın çerçevenin iç
        // kenarına 0 px dayanmaz, kartlar/sekme/başlık panel kenarından kesilmez.
        // PanelRoot yüksekliği 854 px (üst 130, alt 96; HUD altı + 96 alt çubuk payı).
        // 9-slice çerçeve kalınlığı 36 px: içerik üstte 34, altta en fazla 818'de biter.
        // FIX-11 (r10): gövde 16-18 px (eski 12-16), başlık 18-20 px; durum kartı 160 px,
        // sekmeler 34/30 px, kart alanı 2 satır (2×196+12=404) + 8 px maske payı = 412 px.
        public const float PanelWidth = 520f;
        public const float PanelHeight = 854f;
        public const float PanelPadX = 28f;
        public const float PanelInnerWidth = 464f;
        public const float HeaderTop = 34f;
        public const float HeaderHeight = 40f;
        public const float StatusTop = 78f;
        public const float StatusHeight = 160f;
        public const float StatusPadLeft = 10f;
        public const float StatusPadRight = 10f;
        public const float StatusColumnGap = 8f;
        public const float PrimaryTabsTop = 244f;
        public const float PrimaryTabHeight = 34f;
        public const float PrimaryTabGap = 8f;
        public const float PrimaryRowGap = 4f;
        public const float SecondaryTabsTop = 322f;
        public const float SecondaryTabHeight = 30f;
        public const float SecondaryTabGap = 6f;
        public const float ViewportTop = 356f;
        public const float ViewportHeight = 412f;
        public const float FooterTop = 774f;
        public const float FooterHeight = 40f;
        public const float StatusFontSize = 17f;
        public const float SummaryFontSize = 18f;
        public const float EstimateFontSize = 16f;
        public const float HintFontSize = 16f;
        public const float PrimaryTabFontSize = 18f;
        public const float SecondaryTabFontSize = 16f;
        public const float HeaderTitleFontSize = 28f;
        public const float OpenNightFontSize = 20f;

        // FIX-11 krem paleti (E6 bandına düşmeyen sıcak krem ailesi):
        // panel #F4F1E8, durum kartı #FBF7EE, sekmeler #F5F1E8 + altın çerçeve/gölge.
        public static readonly Color TabCream = new Color32(0xF5, 0xF1, 0xE8, 0xFF);
        public static readonly Color TabGoldOutline = new Color32(0xC9, 0xA4, 0x5C, 0xB8);
        public static readonly Color TabInk = new Color32(0x1E, 0x2B, 0x3A, 0xFF);
        public static readonly Color TabSelected = new Color32(0xF6, 0xC3, 0x4E, 0xFF);
        public static readonly Color TabSelectedOutline = new Color32(0x8A, 0x5E, 0x14, 0xCC);

        public static float ColLeftWidth()
        {
            return (PanelInnerWidth - 2f * StatusPadLeft - StatusColumnGap) * 0.5f;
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

        /// <summary>Kartın ızgaradaki sol-üst köşesi (x sağa, y aşağı; kart 236x200).</summary>
        public static void GridCardOffset(int index, out float x, out float y)
        {
            int safe = index < 0 ? 0 : index;
            int col = safe % GridColumnCount;
            int row = safe / GridColumnCount;
            x = col * (UiLookup.CatalogCardWidth + UiLookup.CatalogCardGap);
            y = row * (UiLookup.CatalogCardHeight + UiLookup.CatalogCardRowGap);
        }

        public static float GridHeight(int count)
        {
            if (count <= 0) return 0f;
            int rows = (count + GridColumnCount - 1) / GridColumnCount;
            return rows * UiLookup.CatalogCardHeight + (rows - 1) * UiLookup.CatalogCardRowGap;
        }

        public static float GridWidth()
        {
            return GridColumnCount * UiLookup.CatalogCardWidth + (GridColumnCount - 1) * UiLookup.CatalogCardGap;
        }
    }

    /// <summary>
    /// RP-3 görünüm bileşeni: sağdaki krem katalog panelinin sekmeleri, 2
    /// sütunlu kart ızgarası, alt aksiyon çubuğu (ROTATE/MOVE/SELL/NIGHTLY
    /// UPKEEP/DONE) ve BUILD MODE kurdelesi. Mantık (satın alma, personel,
    /// borç) PlanPanelController'dadır; bu sınıf yalnızca düzeni, seçili
    /// sekme/sekme renklerini, kart yerleşimini ve tıklama olaylarını yönetir.
    /// </summary>
    public class BuildCatalogView : MonoBehaviour
    {
        [SerializeField] private string[] itemIds = new string[0];
        [SerializeField] private Sprite[] itemSprites = new Sprite[0];

        public event Action<BuildCatalogTab> TabSelected;
        public event Action RotateRequested;
        public event Action MoveRequested;
        public event Action SellRequested;
        public event Action DoneRequested;

        private static readonly Color SelectedTabColor = BuildCatalogRules.TabSelected;
        private static readonly Color SelectedTabTextColor = BuildCatalogRules.TabInk;
        private static readonly Color UnselectedTextOnDark = new Color32(0xF4, 0xF1, 0xE8, 0xFF);

        private class TabRef
        {
            public BuildCatalogTab Tab;
            public Button Button;
            public Image Image;
            public Outline Outline;
            public TextMeshProUGUI Label;
            public bool Secondary;
        }

        private readonly List<TabRef> _tabs = new List<TabRef>();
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
            if (!_bound) return;
            // FIX-11 (r10): PLAN paneli gece/kapalıyken [M]/[S] kısayolları çalışmasın.
            if (_panel != null && !_panel.gameObject.activeInHierarchy) return;
            // [M]/[S] kısayolları (ROTATE zaten PlacementModeController'da R
            // tuşuna bağlı). Metin alanı odaktaysa karışma.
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
            _activeTab = tab;
            _scrollTopPending = true;
            RefreshTabVisuals();
            RefreshSectionVisibility();
            ApplyLayout();
            ResetScroll();
        }

        private void RefreshTabVisuals()
        {
            // FIX-11 (r10): pasif sekmeler gri-mavi krem karışımı (#EEEFEC, E6 bandı)
            // yerine sıcak krem #F5F1E8 + altın çerçeve; seçili sekme parlak altın.
            bool lightPanel = IsLight(UiTheme.PanelColor);
            Color unselectedBg = lightPanel ? BuildCatalogRules.TabCream : UiTheme.ChipColor;
            Color unselectedText = lightPanel ? BuildCatalogRules.TabInk : UnselectedTextOnDark;
            Color unselectedOutline = lightPanel
                ? BuildCatalogRules.TabGoldOutline
                : new Color(UiTheme.DimTextColor.r, UiTheme.DimTextColor.g, UiTheme.DimTextColor.b, 0.25f);
            for (int i = 0; i < _tabs.Count; i++)
            {
                TabRef tab = _tabs[i];
                bool selected = tab.Tab == _activeTab;
                if (tab.Image != null) tab.Image.color = selected ? SelectedTabColor : unselectedBg;
                if (tab.Label != null)
                {
                    tab.Label.color = selected ? SelectedTabTextColor : unselectedText;
                    tab.Label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
                }
                if (tab.Outline != null)
                {
                    tab.Outline.effectColor = selected
                        ? BuildCatalogRules.TabSelectedOutline
                        : unselectedOutline;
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
            Action onClick)
        {
            // FIX-20 / BUG-R10-06: tema kartı "TH" monogramı yerine oda/tema
            // paleti önizlemesi kullanır; monogram hiç basılmaz.
            bool themeCard = BuildCatalogRules.IsThemeCard(cardName, monogram);
            if (themeCard)
            {
                sprite = ResolveThemePreviewSprite(title);
                monogram = "";
            }
            // Sprite yoksa boş/tek harfli monogram yerine başlıktan 2 harf.
            if (sprite == null && (string.IsNullOrEmpty(monogram) || monogram.Trim().Length < 2))
                monogram = BuildCatalogRules.FallbackMonogram(title);

            Button button = UiLookup.CreateItemCard(_itemRoot, cardName, sprite, monogram, title, price,
                upkeep, effect, badge, locked, selected, imageAreaColor,
                onClick != null ? new UnityEngine.Events.UnityAction(delegate { onClick(); }) : null);
            ApplyCatalogIconFraming(button, sprite, themeCard);
            PlaceCard(button, _itemCount++);
            return button;
        }

        private void ApplyCatalogIconFraming(Button button, Sprite sprite, bool themeCard)
        {
            if (button == null) return;
            Transform icon = button.transform.Find("ItemSprite");
            if (icon == null) return;
            var rect = icon.GetComponent<RectTransform>();
            if (rect == null) return;
            if (themeCard)
            {
                rect.sizeDelta = new Vector2(BuildCatalogRules.ThemePreviewIconWidth,
                    BuildCatalogRules.ThemePreviewIconHeight);
                return;
            }
            if (sprite == null) return;
            Rect crop;
            if (!BuildCatalogRules.TryGetCardArtCrop(sprite.name, out crop))
            {
                if (BuildCatalogRules.IsCompactCardSprite(sprite))
                {
                    float legacy = BuildCatalogRules.CardIconSizeFor(sprite);
                    rect.sizeDelta = new Vector2(legacy, legacy);
                }
                return;
            }
            var image = icon.GetComponent<Image>();
            Sprite cropped = ResolveCroppedCardSprite(sprite, crop);
            if (image != null && cropped != null)
            {
                image.sprite = cropped;
                image.preserveAspect = true;
                image.color = Color.white;
            }
            Vector2 fit = BuildCatalogRules.CardIconFitSize(crop.width, crop.height);
            rect.sizeDelta = fit;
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
                // v = 0 üst (duvar), v = 1 alt (zemin)
                float v = 1f - (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    // Yuvarlatılmış köşe maskesi (2x çözünürlük).
                    float qx = Mathf.Max(0f, Mathf.Max(cornerRadius - (x + 0.5f), (x + 0.5f) - (width - cornerRadius)));
                    float qy = Mathf.Max(0f, Mathf.Max(cornerRadius - (y + 0.5f), (y + 0.5f) - (height - cornerRadius)));
                    float cornerDist = Mathf.Sqrt(qx * qx + qy * qy);
                    float mask = Mathf.Clamp01(cornerRadius - cornerDist + 0.5f);
                    if (mask <= 0f) { pixels[y * width + x] = new Color(0f, 0f, 0f, 0f); continue; }

                    Color c;
                    if (v < 0.60f)
                    {
                        // Duvar: üstte açık, tabana doğru koyulaşan panel + ince dikey çıtalar.
                        float t = v / 0.60f;
                        c = Color.Lerp(wall, wallDark, t * 0.85f);
                        float panel = Mathf.Abs(Mathf.Repeat(u * 6f, 1f) - 0.5f);
                        if (panel > 0.47f) c = Color.Lerp(c, wallDark, 0.35f);
                        // Altın süpürgelik + ince ışık çizgisi.
                        if (v > 0.565f && v < 0.60f) c = accent;
                        else if (v > 0.545f && v <= 0.565f) c = accentDark;
                        // Tavan gölgesi.
                        if (v < 0.07f) c = Color.Lerp(c, new Color(0f, 0f, 0f, 1f), 0.22f * (1f - v / 0.07f));
                    }
                    else
                    {
                        // Zemin: ana renk + çapraz parke dokusu.
                        c = floor;
                        float diag = Mathf.Abs(Mathf.Repeat((u * width + (height - y)) / 34f, 1f) - 0.5f);
                        if (diag > 0.45f) c = Color.Lerp(c, accentDark, 0.22f);
                        // Ortada halı (izometrik eşkenar dörtgen) + altın kenar.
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
                        // Zemin kenarına doğru hafif gölge.
                        float depth = Mathf.Clamp01((v - 0.60f) / 0.40f);
                        c = Color.Lerp(c, new Color(0f, 0f, 0f, 1f), 0.10f + 0.10f * depth);
                    }
                    // Yandan hafif vinyet; "Automatic" kartında ekstra renk noktaları.
                    float side = Mathf.Abs(u - 0.5f) * 2f;
                    c = Color.Lerp(c, new Color(0f, 0f, 0f, 1f), 0.14f * side * side);
                    if (key == "automatic" && v > 0.40f && v < 0.54f && u > 0.62f && u < 0.90f)
                    {
                        // Otomatik tema: dört tema renginden küçük palet noktaları.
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
            Button button = UiLookup.CreateItemCard(_roomRoot, cardName, sprite, monogram, title, price,
                upkeep, effect, badge, false, selected, imageAreaColor,
                onClick != null ? new UnityEngine.Events.UnityAction(delegate { onClick(); }) : null);
            PlaceCard(button, _roomCount++);
            return button;
        }

        public Button AddRenovationCard(string cardName, Sprite sprite, string monogram, string title, string price,
            string upkeep, string effect, string badge, bool selected, Color imageAreaColor, Action onClick)
        {
            Button button = UiLookup.CreateItemCard(_renovationRoot, cardName, sprite, monogram, title, price,
                upkeep, effect, badge, false, selected, imageAreaColor,
                onClick != null ? new UnityEngine.Events.UnityAction(delegate { onClick(); }) : null);
            PlaceCard(button, _renovationCount++);
            return button;
        }

        public Button AddCandidateCard(string cardName, Sprite sprite, string monogram, string title, string price,
            string upkeep, string effect, string badge, bool selected, Color imageAreaColor, Action onClick)
        {
            Button button = UiLookup.CreateItemCard(_candidateRoot, cardName, sprite, monogram, title, price,
                upkeep, effect, badge, false, selected, imageAreaColor,
                onClick != null ? new UnityEngine.Events.UnityAction(delegate { onClick(); }) : null);
            PlaceCard(button, _candidateCount++);
            return button;
        }

        private static void PlaceCard(Button card, int index)
        {
            if (card == null) return;
            var rect = card.GetComponent<RectTransform>();
            if (rect == null) return;
            float x;
            float y;
            BuildCatalogRules.GridCardOffset(index, out x, out y);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(UiLookup.CatalogCardWidth, UiLookup.CatalogCardHeight);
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
            // FIX-7: bölüm genişliği panelin iç genişliği (464) — kart ızgarası
            // (2×224 + 16 = 464) panelle aynı hizada, taşma/kesilme yok.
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
                // 4 px taşma payı: seçili kartın Outline çerçevesi maskede kırpılmaz.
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
