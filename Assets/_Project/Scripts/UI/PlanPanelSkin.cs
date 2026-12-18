using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.UI.Theme;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>Katalog kartının görsel durumu (seçili / kilitli / alınamaz / normal).</summary>
    public enum PlanCardState
    {
        Normal = 0,
        Selected = 1,
        Locked = 2,
        Unaffordable = 3
    }

    /// <summary>Kart etki çipinin türü (renk + ikon ailesini belirler).</summary>
    public enum PlanEffectKind
    {
        Capacity = 0,
        Attraction = 1,
        Comfort = 2,
        Security = 3,
        Concealment = 4,
        Grid = 5,
        Text = 6
    }

    /// <summary>Tek bir etki çipi: kısa etiket + tür.</summary>
    public struct PlanEffectChip
    {
        public string Label;
        public PlanEffectKind Kind;

        public PlanEffectChip(string label, PlanEffectKind kind)
        {
            Label = label;
            Kind = kind;
        }
    }

    /// <summary>
    /// GAMEART-2 PLAN paneli görsel dili: palet, kategori vitrin renkleri, kart
    /// durum renkleri, etki çipi eşlemesi, sekme/bağlam ölçüleri ve açılış/geçiş
    /// eğrileri. Sınıf Unity nesnesi üretmez; tüm kurallar saftır ve EditMode
    /// testlerinden doğrudan sürülür. Görünüm bileşenleri (PlanPanelController,
    /// BuildCatalogView) buradan okur; UiTheme/UiLookup'a dokunmaz.
    /// </summary>
    public static class PlanPanelSkin
    {
        // ------------------------------------------------------------------
        // Panel / yüzey paleti
        // ------------------------------------------------------------------
        public static readonly Color PaperColor = Hex("F8F1E2");
        public static readonly Color PaperEdge = Hex("BFA072");
        public static readonly Color InkNavy = Hex("1E2B3A");
        public static readonly Color InkMuted = Hex("56677A");
        public static readonly Color Gold = Hex("F6C34E");
        public static readonly Color GoldDeep = Hex("E7A24A");
        public static readonly Color GoldInk = Hex("8A5E14");
        public static readonly Color GoldBorder = Hex("C9A45C");
        public static readonly Color GoldBorderDark = Hex("8A5E14");

        // Kart yüzeyi / metin
        public static readonly Color CardSurface = Hex("FFFCF4");
        public static readonly Color CardSurfaceSelected = Hex("FFF6DC");
        public static readonly Color CardSurfaceUnaffordable = Hex("F8F3E8");
        public static readonly Color CardBorderGold = Hex("F6C34E");
        public static readonly Color CardBorderHover = Hex("E7A24A");
        public static readonly Color CardPriceGold = Hex("8A5E14");
        public static readonly Color CardPriceGray = Hex("5F6B7A");
        public static readonly Color CardNameMuted = Hex("56677A");
        public static readonly Color CardUpkeepGray = Hex("56677A");
        public static readonly Color CardBadgeBack = Hex("FFFDF8");
        public static readonly Color CardLockOverlay = new Color32(0x18, 0x27, 0x3A, 0xA8);
        public static readonly Color CardShadow = new Color(0.07f, 0.11f, 0.17f, 0.16f);
        public static readonly Color CardShadowSoft = new Color(0.07f, 0.11f, 0.17f, 0.08f);
        public static readonly Color CardShadowHover = new Color(0.07f, 0.11f, 0.17f, 0.22f);
        public static readonly Color CardShadowHoverSoft = new Color(0.07f, 0.11f, 0.17f, 0.12f);

        // Kategori vitrin (showcase) renkleri
        public static readonly Color ShowcaseGames = Hex("DDF2E2");
        public static readonly Color ShowcaseComfort = Hex("FFE6CF");
        public static readonly Color ShowcaseDecor = Hex("FBDDE8");
        public static readonly Color ShowcaseSecurity = Hex("DCE8F0");
        public static readonly Color ShowcaseInfrastructure = Hex("EAE0F7");
        public static readonly Color ShowcaseNeutral = Hex("E4EEF6");
        public static readonly Color ShowcaseStaff = Hex("E7E9F7");

        // Hazırlık karoları
        public static readonly Color ReadinessOkBack = Hex("E8F4EA");
        public static readonly Color ReadinessWarnBack = Hex("FFF3DC");
        // A11Y18-05: madalyonlar zeminden ≥5.5:1 ayrışır (eski 2.96 / 3.00 sınırdaydı).
        public static readonly Color ReadinessOkMedal = Hex("1B6E45");
        public static readonly Color ReadinessWarnMedal = Hex("8A4B00");
        public static readonly Color ReadinessInk = Hex("1E2B3A");

        // Gece istatistik madalyonları (sıra: kişi / ciro / net)
        public static readonly Color[] StatBacks =
        {
            Hex("E1EDFB"), Hex("FFF1CF"), Hex("E1F3E5")
        };
        public static readonly Color[] StatMedals =
        {
            Hex("3F7FC4"), Hex("B77A12"), Hex("2F8F5B")
        };
        public static readonly Color[] StatLabels =
        {
            Hex("2F5E93"), Hex("7A5A12"), Hex("1B6E45")
        };
        public static readonly string[] StatLabelTexts = { "GUESTS", "REVENUE", "NET" };

        // Seçili eşya şeridi
        public static readonly Color ContextStrip = Hex("24384F");
        public static readonly Color ContextText = Hex("F7F2E6");
        public static readonly Color ContextChip = Hex("F6C34E");
        public static readonly Color ContextChipInk = Hex("1E2B3A");

        // Sekmeler
        public static readonly Color TabUnselected = Hex("FBF3E2");
        public static readonly Color TabSelected = Hex("F6C34E");
        public static readonly Color TabInk = Hex("1E2B3A");
        public static readonly Color TabHoverBorder = Hex("C9A45C");
        public static readonly Color TabSelectedBorder = Hex("8A5E14");

        // Footer / butonlar
        public static readonly Color FooterCream = Hex("FBF4E4");
        public static readonly Color CloseSurface = Hex("F1E6CF");
        public static readonly Color OpenNightInk = Hex("1E2B3A");

        // Etki çipleri (zemin / metin)
        public static readonly Color EffectCapBack = Hex("DDF2E0");
        public static readonly Color EffectCapInk = Hex("175E3A");
        public static readonly Color EffectAttBack = Hex("FFF0C9");
        public static readonly Color EffectAttInk = Hex("7A520F");
        public static readonly Color EffectComBack = Hex("FFE4D2");
        public static readonly Color EffectComInk = Hex("8A4718");
        public static readonly Color EffectSecBack = Hex("DFEAF6");
        public static readonly Color EffectSecInk = Hex("2A5688");
        public static readonly Color EffectConBack = Hex("ECE1F8");
        public static readonly Color EffectConInk = Hex("563486");
        public static readonly Color EffectGridBack = Hex("F0E8D8");
        public static readonly Color EffectGridInk = Hex("4A5A6B");

        // Panel açılış / sekme geçiş animasyonları
        public const float PanelIntroSeconds = 0.16f;
        public const float PanelIntroSlidePixels = 12f;
        public const float TabFadeSeconds = 0.12f;
        public const float CardPressScale = 0.96f;

        // C1 (sahne önde, panel geride): PLAN paneli katlanma / ince yan sekme.
        // Panel 0.25 sn yatay kaymayla sağ kenara çekilir; daraltılmış hâlde
        // yalnızca dikey PLAN sekmesi + OPEN NIGHT düğmesi kalır.
        public const float CollapseSeconds = 0.25f;
        public const float CollapseTravelPixels = 576f; // 560 panel + 16 sağ pay
        public const float SideTabWidth = 64f;
        public const float SideTabHeight = 336f;
        public const float SideTabRightInset = 0f;
        public const float SideTabSlidePixels = 28f;
        public const float SideTabOpenWidth = 52f;
        public const float SideTabOpenHeight = 92f;
        public const float SideTabOpenBottom = 12f;
        public const float SideTabLabelTop = 14f;
        // Reduce Motion açıkken kayma genliği %80 azalır (en fazla %20 kalır).
        public const float CollapseReducedMotionScale = 0.2f;

        public static Color Hex(string value)
        {
            return UiTheme.Hex(value);
        }

        // ------------------------------------------------------------------
        // Saf renk / durum kuralları
        // ------------------------------------------------------------------

        public static Color ShowcaseColor(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.Game: return ShowcaseGames;
                case ItemCategory.Comfort:
                case ItemCategory.Service: return ShowcaseComfort;
                case ItemCategory.Decor:
                case ItemCategory.Entertainment: return ShowcaseDecor;
                case ItemCategory.Security: return ShowcaseSecurity;
                case ItemCategory.Infrastructure: return ShowcaseInfrastructure;
                default: return ShowcaseNeutral;
            }
        }

        public static PlanCardState CardStateFor(bool locked, bool selected, bool affordable)
        {
            if (locked) return PlanCardState.Locked;
            if (selected) return PlanCardState.Selected;
            if (!affordable) return PlanCardState.Unaffordable;
            return PlanCardState.Normal;
        }

        public static Color CardSurfaceFor(PlanCardState state)
        {
            switch (state)
            {
                case PlanCardState.Selected: return CardSurfaceSelected;
                case PlanCardState.Unaffordable: return CardSurfaceUnaffordable;
                default: return CardSurface;
            }
        }

        public static Color CardNameColorFor(PlanCardState state)
        {
            return state == PlanCardState.Unaffordable ? CardNameMuted : InkNavy;
        }

        public static Color CardPriceColorFor(PlanCardState state)
        {
            return state == PlanCardState.Unaffordable ? CardPriceGray : CardPriceGold;
        }

        public static Color CardUpkeepColorFor(PlanCardState state)
        {
            return CardUpkeepGray;
        }

        public static Color CardShowcaseColorFor(Color baseColor, PlanCardState state)
        {
            if (state == PlanCardState.Unaffordable)
                return Color.Lerp(baseColor, CardSurface, 0.5f);
            if (state == PlanCardState.Selected)
                return Color.Lerp(baseColor, Color.white, 0.18f);
            return baseColor;
        }

        public static Color CardSpriteTintFor(PlanCardState state)
        {
            return state == PlanCardState.Unaffordable
                ? new Color(1f, 1f, 1f, 0.55f)
                : Color.white;
        }

        public static Color CardBorderColorFor(PlanCardState state)
        {
            return state == PlanCardState.Selected ? CardBorderGold : new Color(1f, 1f, 1f, 0f);
        }

        // ------------------------------------------------------------------
        // P12 tema/dekor kartı illüstrasyonları (INT-THEME, ART-P12-20..22)
        // 3 tema için 4:3 opak PNG; Retro Las Vegas ve Automatic eski
        // prosedürel palet önizlemesine düşer.
        // ------------------------------------------------------------------
        public const string ThemeArtCoffeehouseKey = "ui_plan_theme_card_coffeehouse_a";
        public const string ThemeArtNeonClubKey = "ui_plan_theme_card_neonclub_a";
        public const string ThemeArtPalaceKey = "ui_plan_theme_card_palace_a";
        // ART18-06 / ART-REV-04/05: P13 revizyon paketiyle gelecek Automatic ve
        // Retro Las Vegas kartları. Dosya/bağlama yokken ResolveThemeArtSprite null
        // döner ve mevcut prosedürel palet önizlemesi güvenli fallback olarak kalır.
        public const string ThemeArtAutomaticKey = "ui_plan_theme_card_automatic_a";
        public const string ThemeArtVegasKey = "ui_plan_theme_card_vegas_a";
        public const float ThemeArtAspect = 4f / 3f;

        /// <summary>Tema türü → tema kartı sprite anahtarı.</summary>
        public static string ThemeArtSpriteKey(ThemeKind theme)
        {
            switch (theme)
            {
                case ThemeKind.Coffeehouse: return ThemeArtCoffeehouseKey;
                case ThemeKind.NeonClub: return ThemeArtNeonClubKey;
                case ThemeKind.PalaceLuxury: return ThemeArtPalaceKey;
                case ThemeKind.RetroLasVegas: return ThemeArtVegasKey;
                case ThemeKind.None: return ThemeArtAutomaticKey;
                default: return "";
            }
        }

        /// <summary>Önizleme anahtarı ("coffeehouse" / "neonclub" / "palace" / "vegas" / "automatic") → sprite anahtarı.</summary>
        public static string ThemeArtSpriteKeyForPreviewKey(string previewKey)
        {
            switch (previewKey)
            {
                case "coffeehouse": return ThemeArtCoffeehouseKey;
                case "neonclub": return ThemeArtNeonClubKey;
                case "palace": return ThemeArtPalaceKey;
                case "vegas": return ThemeArtVegasKey;
                case "automatic": return ThemeArtAutomaticKey;
                default: return "";
            }
        }

        /// <summary>Kart başlığı ("Theme: Coffeehouse" ...) → P12 tema kartı sprite anahtarı.</summary>
        public static string ThemeArtSpriteKeyForTitle(string title)
        {
            if (string.IsNullOrEmpty(title)) return "";
            return ThemeArtSpriteKeyForPreviewKey(BuildCatalogRules.ThemePreviewKey(title));
        }

        public static Color ReadinessTileColor(bool ok)
        {
            return ok ? ReadinessOkBack : ReadinessWarnBack;
        }

        public static Color ReadinessMedalColor(bool ok)
        {
            return ok ? ReadinessOkMedal : ReadinessWarnMedal;
        }

        public static Color StatBackColor(int index)
        {
            return StatBacks[Mathf.Clamp(index, 0, StatBacks.Length - 1)];
        }

        public static Color StatMedalColor(int index)
        {
            return StatMedals[Mathf.Clamp(index, 0, StatMedals.Length - 1)];
        }

        public static Color StatLabelColor(int index)
        {
            return StatLabels[Mathf.Clamp(index, 0, StatLabels.Length - 1)];
        }

        public static string StatLabel(int index)
        {
            return StatLabelTexts[Mathf.Clamp(index, 0, StatLabelTexts.Length - 1)];
        }

        public static Color EffectBack(PlanEffectKind kind)
        {
            switch (kind)
            {
                case PlanEffectKind.Capacity: return EffectCapBack;
                case PlanEffectKind.Attraction: return EffectAttBack;
                case PlanEffectKind.Comfort: return EffectComBack;
                case PlanEffectKind.Security: return EffectSecBack;
                case PlanEffectKind.Concealment: return EffectConBack;
                default: return EffectGridBack;
            }
        }

        public static Color EffectInk(PlanEffectKind kind)
        {
            switch (kind)
            {
                case PlanEffectKind.Capacity: return EffectCapInk;
                case PlanEffectKind.Attraction: return EffectAttInk;
                case PlanEffectKind.Comfort: return EffectComInk;
                case PlanEffectKind.Security: return EffectSecInk;
                case PlanEffectKind.Concealment: return EffectConInk;
                default: return EffectGridInk;
            }
        }

        public static UiGameBits.UiGameIcon EffectIcon(PlanEffectKind kind)
        {
            switch (kind)
            {
                case PlanEffectKind.Capacity: return UiGameBits.UiGameIcon.Guests;
                case PlanEffectKind.Attraction: return UiGameBits.UiGameIcon.Star;
                case PlanEffectKind.Comfort: return UiGameBits.UiGameIcon.Chair;
                case PlanEffectKind.Security: return UiGameBits.UiGameIcon.Shield;
                case PlanEffectKind.Concealment: return UiGameBits.UiGameIcon.Mask;
                default: return UiGameBits.UiGameIcon.Table;
            }
        }

        /// <summary>Etiket → etki türü ("+4 Cap" → Capacity, "-4 Con" → Concealment ...).</summary>
        public static PlanEffectKind ClassifyEffect(string label)
        {
            if (string.IsNullOrEmpty(label)) return PlanEffectKind.Grid;
            string trimmed = label.Trim();
            if (!(trimmed.StartsWith("+", StringComparison.Ordinal)
                || trimmed.StartsWith("-", StringComparison.Ordinal)))
            {
                int x = trimmed.IndexOf('x');
                if (x > 0 && x < trimmed.Length - 1 && char.IsDigit(trimmed[x - 1]) && char.IsDigit(trimmed[x + 1]))
                    return PlanEffectKind.Grid;
                return PlanEffectKind.Text;
            }
            string lower = trimmed.ToLowerInvariant();
            if (lower.EndsWith("cap")) return PlanEffectKind.Capacity;
            if (lower.EndsWith("att")) return PlanEffectKind.Attraction;
            if (lower.EndsWith("com")) return PlanEffectKind.Comfort;
            if (lower.EndsWith("sec")) return PlanEffectKind.Security;
            if (lower.EndsWith("con")) return PlanEffectKind.Concealment;
            return PlanEffectKind.Grid;
        }

        /// <summary>
        /// Etki özetini (çift boşlukla ayrılmış kısa parçalar) en fazla iki çipe
        /// ayırır. Çip olmayan açıklama metinleri ("Tap to change the decor theme")
        /// tek Text çipi olarak döner. Parça sayısı 2'yi aşarsa kalanlar atlanmaz;
        /// ikinci etikete " · " ile eklenir ki bilgi kaybolmasın.
        /// </summary>
        public static List<PlanEffectChip> ParseEffectChips(string summary)
        {
            var chips = new List<PlanEffectChip>();
            if (string.IsNullOrWhiteSpace(summary)) return chips;
            string[] parts = summary.Split(new[] { "  " }, StringSplitOptions.RemoveEmptyEntries);
            var labels = new List<string>();
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                if (part.Length > 0) labels.Add(part);
            }
            if (labels.Count == 0) return chips;
            PlanEffectKind firstKind = ClassifyEffect(labels[0]);
            if (firstKind == PlanEffectKind.Text)
            {
                chips.Add(new PlanEffectChip(string.Join(" ", labels.ToArray()), PlanEffectKind.Text));
                return chips;
            }
            for (int i = 0; i < labels.Count; i++)
            {
                if (i == 0)
                {
                    chips.Add(new PlanEffectChip(labels[i], ClassifyEffect(labels[i])));
                }
                else if (i == 1)
                {
                    PlanEffectChip second = new PlanEffectChip(labels[i], ClassifyEffect(labels[i]));
                    if (labels.Count > 2)
                    {
                        for (int k = 2; k < labels.Count; k++)
                        {
                            second.Label += " · " + labels[k];
                        }
                    }
                    chips.Add(second);
                }
            }
            return chips;
        }

        /// <summary>Etki çipi genişliği (16 Bold etiket + 12 px ikon + iç pay; A11Y18-03).</summary>
        public static float EffectChipWidth(string label)
        {
            int length = string.IsNullOrEmpty(label) ? 0 : label.Length;
            return Mathf.Clamp(30f + length * 9.2f, 66f, 103f);
        }

        /// <summary>"Tier 2" / "Tier 3" kilit çipi metni.</summary>
        public static string LockHintFor(int minTier)
        {
            return "Tier " + Mathf.Max(2, minTier);
        }

        /// <summary>Bağlam çipi genişliği (16 Bold; MOVE · ROTATE · SELL 186 px'e sığar).</summary>
        public static float ContextChipWidth(string chip)
        {
            if (string.IsNullOrEmpty(chip)) return 0f;
            return Mathf.Clamp(40f + chip.Length * 8.8f, 78f, 186f);
        }

        /// <summary>Bağlam metni sığdığında genişletilmiş kutu genişliği.</summary>
        public static float ContextTextWidth(float innerWidth, float chipWidth, float left)
        {
            float rightPad = chipWidth > 0f ? chipWidth + 8f : 8f;
            return Mathf.Max(80f, innerWidth - left - rightPad);
        }

        // ------------------------------------------------------------------
        // Sekme ölçüleri
        // ------------------------------------------------------------------

        /// <summary>Barlow Bold için yaklaşık metin genişliği (px).</summary>
        public static float EstimateBoldTextWidth(string text, float fontSize)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float count = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == ' ') count += 1;
                else if (c == 'I' || c == 'i' || c == 'l' || c == '1' || c == '·') count += 0.55f;
                else if (c == 'M' || c == 'W' || c == 'm' || c == 'w') count += 1.15f;
                else count += 1.0f;
            }
            return count * fontSize * 0.58f;
        }

        /// <summary>
        /// Sekme etiketi punto boyutu: 16 px tabanın altına inmeden ikon + etiket
        /// butona sığacak şekilde (gerekirse) küçültülür (A11Y18-03).
        /// </summary>
        public static float TabLabelFontSize(string label, float buttonWidth, float maxFont, float iconSize,
            float horizontalPadding = 5f, float iconGap = 5f, float minFont = 16f)
        {
            float available = buttonWidth - iconSize - iconGap - horizontalPadding * 2f;
            float floor = Mathf.Min(minFont, maxFont);
            if (available <= 0f) return floor;
            float widthAtMax = EstimateBoldTextWidth(label, maxFont);
            if (widthAtMax <= available) return maxFont;
            float scaled = maxFont * available / widthAtMax;
            return Mathf.Max(floor, Mathf.Min(maxFont, scaled));
        }

        /// <summary>İkon + etiket grubunun buton içindeki sol başlangıç x'i (ortalı).</summary>
        public static float TabContentStartX(float buttonWidth, float iconSize, float labelWidth, float iconGap = 5f)
        {
            float group = iconSize + iconGap + labelWidth;
            return Mathf.Max(4f, (buttonWidth - group) * 0.5f);
        }

        // ------------------------------------------------------------------
        // Animasyon eğrileri (saf)
        // ------------------------------------------------------------------

        public static float Clamp01(float value)
        {
            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }

        public static float EaseOutCubic(float t)
        {
            float u = 1f - Clamp01(t);
            return 1f - u * u * u;
        }

        /// <summary>160 ms panel açılışının alfa değeri (0→1).</summary>
        public static float IntroAlpha(float elapsedSeconds, float durationSeconds = PanelIntroSeconds)
        {
            return EaseOutCubic(Clamp01(elapsedSeconds / Mathf.Max(0.0001f, durationSeconds)));
        }

        /// <summary>160 ms panel açılışının yatay kayması (12 px → 0).</summary>
        public static float IntroOffsetX(float elapsedSeconds, float durationSeconds = PanelIntroSeconds)
        {
            float p = Clamp01(elapsedSeconds / Mathf.Max(0.0001f, durationSeconds));
            return PanelIntroSlidePixels * (1f - EaseOutCubic(p));
        }

        /// <summary>120 ms sekme geçişi kart alfa değeri (0→1).</summary>
        public static float TabFadeAlpha(float elapsedSeconds, float durationSeconds = TabFadeSeconds)
        {
            return EaseOutCubic(Clamp01(elapsedSeconds / Mathf.Max(0.0001f, durationSeconds)));
        }

        /// <summary>Simetrik yavaşla-hızlan eğrisi (0→1); katlanma kayması için.</summary>
        public static float EaseInOutCubic(float t)
        {
            float p = Clamp01(t);
            if (p < 0.5f) return 4f * p * p * p;
            float u = -2f * p + 2f;
            return 1f - u * u * u * 0.5f;
        }

        /// <summary>
        /// C1: 0.25 sn'lik katlanma/açılma ilerlemesi (0 = açık, 1 = daraltılmış).
        /// Ham süre oranına EaseInOutCubic uygulanır; süre bitince 1 döner.
        /// </summary>
        public static float CollapseProgress(float elapsedSeconds,
            float durationSeconds = CollapseSeconds)
        {
            float p = Clamp01(elapsedSeconds / Mathf.Max(0.0001f, durationSeconds));
            return EaseInOutCubic(p);
        }

        /// <summary>Reduce Motion açıkken hareket genliği çarpanı (0.2 → %80 azalma).</summary>
        public static float CollapseMotionScale(bool reduceMotion)
        {
            return reduceMotion ? CollapseReducedMotionScale : 1f;
        }

        /// <summary>Panelin sağa doğru yatay kayma ofseti (px, pozitif = sağ).</summary>
        public static float CollapsePanelOffsetX(float progress01, float travelPixels, bool reduceMotion)
        {
            return Clamp01(progress01) * Mathf.Max(0f, travelPixels) * CollapseMotionScale(reduceMotion);
        }

        /// <summary>Yan sekmenin sağdan içeri kayma ofseti (px; daraltılmışta 0).</summary>
        public static float CollapseTabOffsetX(float progress01, float travelPixels, bool reduceMotion)
        {
            return (1f - Clamp01(progress01)) * Mathf.Max(0f, travelPixels) * CollapseMotionScale(reduceMotion);
        }

        /// <summary>Panel gövdesinin katlanma boyunca alfa değeri (1→0).</summary>
        public static float CollapsePanelAlpha(float progress01)
        {
            return 1f - Clamp01(progress01);
        }

        /// <summary>Basılı bırakma pop eğrisi: 0.96 → 1.0 (hafif taşma ile).</summary>
        public static float PressPopScale(float progress01, float pressScale = CardPressScale)
        {
            float p = Clamp01(progress01);
            if (p <= 0f) return pressScale;
            if (p >= 1f) return 1f;
            const float overshoot = 1.035f;
            if (p < 0.55f)
            {
                float u = EaseOutCubic(p / 0.55f);
                return Mathf.Lerp(pressScale, overshoot, u);
            }
            float down = EaseOutCubic((p - 0.55f) / 0.45f);
            return Mathf.Lerp(overshoot, 1f, down);
        }

        // ------------------------------------------------------------------
        // Çalışma zamanı yardımcıları (sahne yeniden kurulmadan da tutarlı görünüm)
        // ------------------------------------------------------------------

        /// <summary>Beyaz yuvarlak 9-slice sprite'ı atar (tint Image.color ile yapılır).</summary>
        public static void ApplyRounded(Image image, int radius)
        {
            if (image == null) return;
            image.sprite = UiGameBits.Rounded(radius);
            image.type = Image.Type.Sliced;
            image.preserveAspect = false;
        }

        /// <summary>Metin için Barlow Bold fontunu ve sabit boyutu uygular.</summary>
        public static void StyleBold(TMPro.TextMeshProUGUI text, float size, Color color)
        {
            if (text == null) return;
            UiFontRegistry.ApplyBold(text);
            text.fontSize = size;
            text.fontSizeMax = size;
            text.color = color;
            text.enableAutoSizing = false;
            text.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        }
    }
}
