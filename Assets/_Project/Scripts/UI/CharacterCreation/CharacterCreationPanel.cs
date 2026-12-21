using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Karakter yaratma ekranı (WP10 denetleyicisine bağlanır): cinsiyet →
    /// görünüm → isim/mekân → attribute → onay adımları (D-11 Dalga 1 seti).
    /// Onayda GameSession.StartNewGame taslağı uygular, ardından WP10
    /// TryConfirm Player alanlarını yazar; tamamlanınca çağıran sahneye gider.
    /// </summary>
    public class CharacterCreationPanel : MonoBehaviour
    {
        // R7: R-11 adim gostergesi — yuvarlak/kapsul noktalar (metin glif satiri yok).
        public const int StepCount = CharacterCreationCopy.StepCount;
        public const float StepPipSlot = 34f;
        public const float StepPipCurrentWidth = 32f;
        public const float StepPipDoneWidth = 20f;
        public const float StepPipUpcomingWidth = 16f;
        public const float StepPipHeight = 12f;

        // UI-G2: adim rozetleri (ikon + etiket). Rozet seridi isim alaninin
        // altinda, kartlarin ustunde; saginda "2 / 5" sayaci durur.
        public const int StepBadgeCount = CharacterCreationCopy.StepCount;
        public const float StepBadgeRowTop = 100f;
        public const float StepBadgeRowX = 488f;
        public const float StepBadgeWidth = 164f;
        public const float StepBadgeHeight = 44f;
        public const float StepBadgeGap = 8f;
        public const float StepBadgeIconSize = 18f;
        public const float StepBadgeIconX = 10f;
        public const float StepBadgeLabelX = 34f;
        public const float StepBadgeFontSize = 17f;
        public const float StepBadgeCheckSize = 16f;
        public const float StepBadgeCheckInset = 7f;
        // Etiket tamamlandı tikinin solunda biter (inset + tik + 4 px boşluk).
        public const float StepBadgeLabelRightInset = StepBadgeCheckInset + StepBadgeCheckSize + 4f;
        public const float StepBadgeFontSizeMin = 15f;
        public const float StepCounterX = 1356f;
        public const float StepCounterWidth = 76f;

        // Sol kart: her satirda secili deger etiketi ("Hair 1/4").
        public const float AppearanceValueX = 190f;
        public const float AppearanceValueWidth = 84f;
        public const float AppearanceValueFontSize = 18f;

        // Sag kart: nitelik renk cubugu (5 pip) + deger madalyonu.
        public const int AttributePipCount = 5;
        public const float AttributePipWidth = 20f;
        public const float AttributePipHeight = 8f;
        public const float AttributePipGap = 3f;
        public const float AttributePipTopOffset = 32f;
        public const float AttributeMedallionSize = 40f;
        public const float AttributeMedallionX = 281f;

        // Ipuclari (Gender/Appearance) satirlari: kucuk pip cubugu + madalyon.
        public const int HintPipCount = 5;
        public const float HintPipX = 224f;
        public const float HintPipTopOffset = 7f;
        public const float HintPipWidth = 18f;
        public const float HintPipHeight = 8f;
        public const float HintPipGap = 4f;
        public const float HintMedallionSize = 40f;
        public const float HintMedallionX = 338f;
        public const float HintDescWidth = 280f;

        // R8: Kart geometrisi ve ic bosluklar (1920x1080 referans). Kurucu ve
        // sinir kutusu testleri ayni sabitleri kullanir.
        public const string StartingAttributesTitle = "STARTING ATTRIBUTES";
        public const float CardTop = 184f;
        public const float CardHeight = 716f;
        public const float LeftCardX = 36f;
        public const float LeftCardWidth = 420f;
        public const float PreviewX = 728f;
        public const float PreviewWidth = 460f;
        public const float RightCardX = 1456f;
        public const float RightCardWidth = 428f;
        public const float CardContentTop = 88f;
        public const float CardBottomPadding = 24f;
        // WP-8 (V34): Kart icindeki altin ic cizgi kartin dis kenarindan
        // ~21 px iceride baslar; icerik bu cizgiden en az 24 px daha iceride
        // durur (Toplam >= 45 px kart kenarina). Iki kart da ayni icerik
        // genisligini paylasir.
        public const float CardFrameInnerInset = 21f;
        public const float MinCardInnerPadding = 24f;
        public const float LeftContentLeft = 46f;
        public const float LeftContentRight = 374f;
        public const float RightContentLeft = 50f;
        public const float RightContentRight = 378f;
        public const float ContentWidth = 328f;
        public const float MinCardRightPadding = 24f;

        // Sol APPEARANCE kart satirlari.
        public const float AppearanceRowStartY = 6f;
        public const float AppearanceRowStepY = 74f;
        public const float AppearanceLabelWidth = 140f;
        public const float AppearancePrevX = 278f;
        public const float AppearanceNextX = 330f;
        public const float AppearanceButtonWidth = 44f;
        public const float AppearanceButtonHeight = 44f;
        public const float AppearanceLastRowBottom = 3f * AppearanceRowStepY + 6f + AppearanceButtonHeight;

        // WP-8 (V34): cinsiyet dugmeleri icerik genisligini paylasir (158+12+158=328).
        public const float GenderButtonY = 34f;
        public const float GenderButtonWidth = 158f;
        public const float GenderButtonHeight = 48f;
        public const float GenderButtonGap = 12f;
        public const float GenderHintY = 90f;
        public const float GenderHintHeight = 26f;

        // WP-8 (V34): ten tonu swatch'lari 3 x 104 + 2 x 8 = 328.
        public const float SkinSwatchY = 330f;
        public const float SkinSwatchWidth = 104f;
        public const float SkinSwatchHeight = 56f;
        public const float SkinSwatchGap = 8f;

        public static float SkinSwatchX(int index)
        {
            return LeftContentLeft + index * (SkinSwatchWidth + SkinSwatchGap);
        }

        // FIX-19: varsayilan ad, giris sinirlari ve ust-orta isim alani.
        public const string DefaultPlayerName = "Tony";
        public const string NamePlaceholder = "Enter your name";
        public const int MaxPlayerNameLength = 16;
        public const float TopNameX = 750f;
        public const float TopNameY = 52f;
        public const float TopNameWidth = 420f;
        public const float TopNameHeight = 44f;
        public const float TopNamePrefixWidth = 60f;
        public const float TopNameDividerX = 80f;
        public const float TopNameTextX = 92f;
        public const float TopNameFontSize = 22f;
        public const float TopNamePrefixFontSize = 18f;
        public const float TopNamePlaceholderFontSize = 22f;

        // FIX-19: podyum karti altindaki isim levhasi (kart-goreli koordinat).
        // WP-8 (V39): levha ad + takma ad (ust satir) ve mekan adini (alt
        // satir) ayni taslaktan gosterir; altin cizgiden >= 24 px icerde kalir.
        public const float PreviewNamePlateX = 70f;
        public const float PreviewNamePlateY = 616f;
        public const float PreviewNamePlateWidth = 320f;
        public const float PreviewNamePlateHeight = 54f;
        public const float PreviewNameTextTop = 4f;
        public const float PreviewNameTextHeight = 26f;
        public const float PreviewVenueTextTop = 30f;
        public const float PreviewVenueTextHeight = 20f;
        public const float PreviewNameFontSize = 20f;
        public const float PreviewVenueFontSize = 16f;

        // INT-MENU (P12): ışıklı podyum sprite'ı 2:1 çerçevede isim levhasının
        // arkasında; eski prosedürel podyum yedeği korunur.
        public const float PodiumSpriteX = 10f;
        public const float PodiumSpriteY = 436f;
        public const float PodiumSpriteWidth = 440f;
        public const float PodiumSpriteHeight = 220f;
        public const float PodiumSpriteAspect = 2f;

        public static Rect PodiumSpriteRect()
        {
            return new Rect(PodiumSpriteX, PodiumSpriteY, PodiumSpriteWidth, PodiumSpriteHeight);
        }

        public static bool PodiumSpriteFits()
        {
            return PodiumSpriteX >= 0f && PodiumSpriteY >= 0f
                && PodiumSpriteX + PodiumSpriteWidth <= PreviewWidth + 0.01f
                && PodiumSpriteY + PodiumSpriteHeight <= CardHeight + 0.01f
                && Mathf.Abs(PodiumSpriteWidth / PodiumSpriteHeight - PodiumSpriteAspect) <= 0.001f;
        }

        // FIX-19: sag kartin altinda her adimda gorunen kompakt koken bolumu.
        // WP-8 (V40): attributes adimina baslik + aciklama + sayac sigar;
        // baslik 348'de baslar, kartlar 372..600 araliginda kalir.
        public const float OriginTitleTopY = 348f;
        public const float OriginTitleHeight = 24f;
        public const float OriginCardTopY = 372f;
        public const float OriginCardHeight = 72f;
        public const float OriginCardGap = 6f;
        public const float OriginCardTitleFontSize = 20f;
        public const float OriginCardDescFontSize = 16f;
        public const float OriginCardBonusFontSize = 16f;
        public const float OriginTitleFontSize = 18f;

        // INT-MENU (P12): origin mini ikonları (64x64 RGBA). Sıra katalogla
        // aynıdır: Dock Rat, Ex-Bookkeeper, Street Hustler.
        public static readonly string[] OriginIconSpriteKeys =
        {
            "ui_icon_origin_dock_rat_a",
            "ui_icon_origin_ex_bookkeeper_a",
            "ui_icon_origin_street_hustler_a"
        };
        public const float OriginIconBackPixels = 38f;
        public const float OriginIconP12Size = 34f;
        public const float OriginIconP12X = 12f;
        public const float OriginIconP12Y = 20f;
        public const float OriginIconFallbackSize = 26f;
        public const float OriginIconFallbackX = 16f;
        public const float OriginIconFallbackY = 24f;

        public static string OriginIconSpriteKey(string originId)
        {
            switch (originId)
            {
                case CharacterOriginCatalog.DockRatId:
                    return OriginIconSpriteKeys[0];
                case CharacterOriginCatalog.ExBookkeeperId:
                    return OriginIconSpriteKeys[1];
                case CharacterOriginCatalog.StreetHustlerId:
                    return OriginIconSpriteKeys[2];
                default:
                    return "";
            }
        }

        // Sag kart: adim bolumleri (FIX-19: koken bolumu icin sikistirilmis).
        public const float SectionHeight = 604f;
        public const float StepContentMaxBottom = 346f;
        public const float HintTitleTopY = 2f;
        public const float HintTitleHeight = 28f;
        public const float HintBodyTopY = 30f;
        public const float HintBodyHeight = 40f;
        public const float HintRuleTopY = 74f;
        public const float HintStatsTitleTopY = 82f;
        public const float HintStatsTitleHeight = 24f;
        public const float HintPointsTopY = 82f;
        public const float HintPointsWidth = 118f;
        public const float HintPointsX = RightContentRight - HintPointsWidth;
        public const float HintStatsTitleWidth = HintPointsX - 8f - RightContentLeft;
        public const float HintPointsHeight = 24f;
        public const float HintValueX = RightContentRight - HintValueWidth;
        public const float HintValueWidth = 40f;
        public const float HintRowStartY = 110f;
        public const float HintRowStepY = 68f;
        public const float HintRowNameHeight = 24f;
        public const float HintRowDescOffset = 24f;
        public const float HintRowDescHeight = 40f;
        public const float HintLastDescBottom = HintRowStartY + 2f * HintRowStepY
            + HintRowDescOffset + HintRowDescHeight;
        public const float IdentityRowStartY = 4f;
        public const float IdentityRowStepY = 76f;
        public const float IdentityLabelHeight = 24f;
        public const float IdentityInputOffsetY = 26f;
        public const float IdentityInputHeight = 44f;
        public const float IdentityTipTopY = 240f;
        public const float IdentityTipHeight = 70f;
        // WP-8 (V40): attributes adimi baslik + aciklama + sayac + 3 satir.
        public const string AttributesTitleText = "BUILD YOUR ATTRIBUTES";
        public const string AttributesBodyText = "Spend all points to raise your stats.";
        public const float AttributeTitleTopY = 0f;
        public const float AttributeTitleHeight = 26f;
        public const float AttributeBodyTopY = 28f;
        public const float AttributeBodyHeight = 20f;
        public const float AttributePointsTopY = 50f;
        public const float AttributePointsHeight = 28f;
        public const float AttributeRowStartY = 82f;
        public const float AttributeLabelWidth = 166f;
        public const float AttributeLabelHeight = 26f;
        public const float AttributeLabelLift = 0f;
        public const float AttributeRowStepY = 90f;
        public const float AttributeButtonSize = 42f;
        public const float AttributeMinusX = 224f;
        public const float AttributeValueX = 279f;
        public const float AttributeValueWidth = 44f;
        public const float AttributePlusX = 336f;
        public const float AttributeDescTopOffset = 44f;
        public const float AttributeDescHeight = 38f;
        public const float AttributeLastDescBottom = AttributeRowStartY + 2f * AttributeRowStepY
            + AttributeDescTopOffset + AttributeDescHeight;
        public const float ConfirmTitleTopY = 4f;
        public const float ConfirmTitleHeight = 34f;
        public const float ConfirmSubTopY = 38f;
        public const float ConfirmSubHeight = 24f;
        public const float ConfirmSummaryCardTopY = 66f;
        public const float ConfirmSummaryCardHeight = 224f;
        public const float ConfirmSummaryInnerPadX = 20f;
        public const float ConfirmSummaryInnerPadY = 12f;
        public const float ConfirmSummaryFontSize = 16f;
        public const float ConfirmNoteTopY = 296f;
        public const float ConfirmNoteHeight = 22f;
        public const float ConfirmLastBottom = ConfirmNoteTopY + ConfirmNoteHeight;

        /// <summary>R8: Sag kart bolum koordinatlarinin kart sinirlari icinde kaldigini dogrular.</summary>
        public static bool RightCardRectFits(float x, float y, float width, float height)
        {
            float top = CardContentTop + y;
            return x >= RightContentLeft - 0.01f
                && x + width <= RightContentRight + 0.01f
                && top >= CardContentTop - 0.01f
                && top + height <= CardHeight - CardBottomPadding + 0.01f;
        }

        /// <summary>R8: Sol kart (APPEARANCE) koordinatlarinin kart sinirlari icinde kaldigini dogrular.</summary>
        public static bool LeftCardRectFits(float x, float y, float width, float height)
        {
            float top = CardContentTop + y;
            return x >= LeftContentLeft - 0.01f
                && x + width <= LeftContentRight + 0.01f
                && top >= CardContentTop - 0.01f
                && top + height <= CardHeight - CardBottomPadding + 0.01f;
        }

        /// <summary>FIX-19: koken karti dikey konumu (sag kart section-goreli).</summary>
        public static float OriginCardY(int index)
        {
            return OriginCardTopY + index * (OriginCardHeight + OriginCardGap);
        }

        /// <summary>FIX-19: koken karti sag kart sinirlari icinde mi?</summary>
        public static bool OriginCardRectFits(int index)
        {
            if (index < 0 || index >= CharacterOriginCatalog.Count) return false;
            return RightCardRectFits(RightContentLeft, OriginCardY(index), ContentWidth, OriginCardHeight);
        }

        /// <summary>FIX-19: ust-orta isim alani 1920x1080 sinirlari icinde mi?</summary>
        public static bool TopNameRectFits()
        {
            return TopNameX >= 0f && TopNameY >= 0f
                && TopNameX + TopNameWidth <= 1920f
                && TopNameY + TopNameHeight <= CardTop - 0.01f
                && TopNameX >= LeftCardX + LeftCardWidth - 0.01f
                && TopNameX + TopNameWidth <= RightCardX + 0.01f;
        }

        /// <summary>FIX-19: podyum karti isim levhasi pano sinirlari icinde mi?</summary>
        public static bool PreviewNamePlateFits()
        {
            float minInset = CardFrameInnerInset + MinCardInnerPadding;
            return PreviewNamePlateX >= minInset
                && PreviewNamePlateY >= 600f
                && PreviewNamePlateX + PreviewNamePlateWidth <= PreviewWidth - minInset + 0.01f
                && PreviewNamePlateY + PreviewNamePlateHeight <= CardHeight - minInset + 0.01f;
        }

        // ------------------------------------------------------------------
        // UI-G2: adim rozetleri, deger etiketleri, nitelik pip/madalyon
        // yerlesimi (saf; kurucu ve testler ayni sabitleri kullanir).
        // ------------------------------------------------------------------

        /// <summary>Adim rozetlerinin kisa etiketleri (aktif adim BUYUK harf).</summary>
        public static readonly string[] StepBadgeLabels =
        {
            "GENDER", "LOOK", "IDENTITY", "ATTRIBUTES", "CONFIRM"
        };

        /// <summary>Adim rozetlerinin ikon anahtarlari (Art/Generated).</summary>
        public static readonly string[] StepBadgeIconKeys =
        {
            "ui_g_icon_person", "ui_g_icon_look", "ui_g_icon_identity",
            "ui_g_icon_attributes", "ui_g_icon_confirm"
        };

        /// <summary>Oyuncuya görünen özellik adları (nesne adları "StreetSmarts" kalır).</summary>
        public static readonly string[] AttributeDisplayNames = { "Charisma", "Street Smarts", "Cool" };

        public static string AttributeDisplayName(int index)
        {
            if (index < 0 || index >= AttributeDisplayNames.Length) return "";
            return AttributeDisplayNames[index];
        }

        public static string StepBadgeLabel(int index)
        {
            if (index < 0 || index >= StepBadgeLabels.Length) return "";
            return StepBadgeLabels[index];
        }

        public static string StepBadgeIconKey(int index)
        {
            if (index < 0 || index >= StepBadgeIconKeys.Length) return "ui_g_icon_confirm";
            return StepBadgeIconKeys[index];
        }

        public static Rect StepBadgeRect(int index)
        {
            if (index < 0) index = 0;
            if (index >= StepBadgeCount) index = StepBadgeCount - 1;
            return new Rect(StepBadgeRowX + index * (StepBadgeWidth + StepBadgeGap),
                StepBadgeRowTop, StepBadgeWidth, StepBadgeHeight);
        }

        public static Rect StepCounterRect()
        {
            return new Rect(StepCounterX, StepBadgeRowTop + (StepBadgeHeight - 26f) * 0.5f,
                StepCounterWidth, 26f);
        }

        /// <summary>Rozet seridi isim alaninin altinda, kartlarin ustunde mi?</summary>
        public static bool StepBadgeRowFits()
        {
            if (!TopNameRectFits()) return false;
            float rowBottom = StepBadgeRowTop + StepBadgeHeight;
            float nameBottom = TopNameY + TopNameHeight + 2f;
            if (StepBadgeRowTop < nameBottom) return false;
            if (rowBottom > CardTop - 32f) return false;
            for (int i = 0; i < StepBadgeCount; i++)
            {
                Rect rect = StepBadgeRect(i);
                if (rect.xMin < 0f || rect.xMax > 1920f) return false;
                if (i > 0)
                {
                    Rect prev = StepBadgeRect(i - 1);
                    if (rect.xMin - prev.xMax < StepBadgeGap - 0.01f) return false;
                }
            }
            Rect counter = StepCounterRect();
            return counter.xMin >= StepBadgeRect(StepBadgeCount - 1).xMax + 8f
                && counter.xMax <= 1920f - 16f;
        }

        public static Rect AppearanceValueRect(int index)
        {
            if (index < 0) index = 0;
            float y = AppearanceRowStartY + index * AppearanceRowStepY;
            return new Rect(AppearanceValueX, y + 3f, AppearanceValueWidth, 42f);
        }

        /// <summary>Satir deger etiketi: "Hair 1/4" bicimi.</summary>
        public static string FormatAppearanceValue(string label, int index, int count)
        {
            int current = index < 0 ? 1 : index + 1;
            if (count < 1) count = 1;
            if (current > count) current = count;
            return label + " " + current + "/" + count;
        }

        public static Rect AttributePipRect(int row, int pip)
        {
            if (row < 0) row = 0;
            if (pip < 0) pip = 0;
            if (pip >= AttributePipCount) pip = AttributePipCount - 1;
            float y = AttributeRowStartY + row * AttributeRowStepY + AttributePipTopOffset;
            return new Rect(RightContentLeft + pip * (AttributePipWidth + AttributePipGap),
                y, AttributePipWidth, AttributePipHeight);
        }

        public static Rect AttributeMedallionRect(int row)
        {
            if (row < 0) row = 0;
            float y = AttributeRowStartY + row * AttributeRowStepY - 1f;
            return new Rect(AttributeMedallionX, y, AttributeMedallionSize, AttributeMedallionSize + 2f);
        }

        public static Rect HintPipRect(int row, int pip)
        {
            if (row < 0) row = 0;
            if (pip < 0) pip = 0;
            if (pip >= HintPipCount) pip = HintPipCount - 1;
            float y = HintRowStartY + row * HintRowStepY + HintPipTopOffset;
            return new Rect(HintPipX + pip * (HintPipWidth + HintPipGap), y, HintPipWidth, HintPipHeight);
        }

        public static Rect HintMedallionRect(int row)
        {
            if (row < 0) row = 0;
            float y = HintRowStartY + row * HintRowStepY + 1f;
            return new Rect(HintMedallionX, y, HintMedallionSize, HintMedallionSize);
        }

        /// <summary>Nitelik degeri 0..5 araliginda kac pip doldurur (tasma yok).</summary>
        public static int FilledPipCount(int value, int pipCount)
        {
            if (pipCount <= 0) return 0;
            if (value <= 0) return 0;
            return value > pipCount ? pipCount : value;
        }

        /// <summary>R8: Sag ic bosluk (kart kenari - icerik sag kenari) >= 24 px.</summary>
        public static float RightInnerPadding => RightCardWidth - RightContentRight;
        public static readonly Color OriginSelectedFrameColor = UiTheme.Gold500;        public static readonly Color OriginUnselectedFrameColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.55f);
        public static readonly Color OriginSelectedSurfaceColor = Color.white;
        public static readonly Color OriginUnselectedSurfaceColor = new Color(0.955f, 0.935f, 0.895f, 1f);
        public static readonly Color OriginCheckBadgeColor = UiTheme.Gold400;
        public static readonly Color OriginCheckmarkColor = UiTheme.Ink900;
        public static readonly Color OriginBonusColor = UiTheme.InkGold;
        public static readonly Color NamePlaceholderColor = UiTheme.Hex("4F6072");
        public static readonly Color StepPipCurrentColor = UiTheme.Gold400;
        public static readonly Color StepPipDoneColor = UiTheme.GoldBorder;
        public static readonly Color StepPipUpcomingColor = UiTheme.Hex("566B80");

        // UI-G2 adim rozetleri / deger etiketleri / nitelik gorselleri.
        public static readonly Color StepBadgeActiveColor = UiTheme.Gold400;
        public static readonly Color StepBadgeActiveTextColor = UiTheme.Ink900;
        public static readonly Color StepBadgeDoneColor = UiTheme.Cream100;
        public static readonly Color StepBadgeDoneTextColor = UiTheme.Ink900;
        public static readonly Color StepBadgeDoneIconColor = UiTheme.Green700;
        public static readonly Color StepBadgeUpcomingColor = UiTheme.Navy700;
        public static readonly Color StepBadgeUpcomingTextColor = UiTheme.Light400;
        public static readonly Color StepBadgeCheckColor = UiTheme.Green500;
        public static readonly Color StepBadgeCheckMarkColor = UiTheme.Ink900;
        public static readonly Color AppearanceValueColor = UiTheme.InkGold;
        public static readonly Color AttributePipOnColor = UiTheme.InkGold;
        public static readonly Color AttributePipOffColor = UiTheme.WithAlpha(UiTheme.Ink600, 0.30f);
        public static readonly Color AttributeMedallionColor = UiTheme.Gold400;
        public static readonly Color AttributeMedallionRingColor = UiTheme.GoldBorder;
        public static readonly Color UnspentChipColor = UiTheme.Gold400;
        public static readonly Color UnspentChipTextColor = UiTheme.Ink900;
        // WP-8 (V39/V40): kimlik seridi, levha ve pasif nitelik dugmeleri.
        public static readonly Color SummaryTextColor = UiTheme.Cream100;
        public static readonly Color PreviewVenueTextColor = UiTheme.Light400;
        public static readonly Color AttributeButtonTextColor = UiTheme.Ink900;
        public static readonly Color AttributeButtonDisabledTextColor = UiTheme.WithAlpha(UiTheme.Ink900, 0.35f);
        public const float AttributeButtonDisabledAlpha = 0.35f;

        // Merkez podyum sahne isigi / vinyet / zemin yansimasi ve nefes animasyonu.
        public const float PreviewVignetteAlpha = 0.32f;
        public const float StageGlowAlpha = 0.13f;
        public const float FloorSheenAlpha = 0.12f;
        public const float PreviewBreathAmplitude = 0.012f;
        public static readonly Color PreviewVignetteColor = new Color(0f, 0f, 0f, PreviewVignetteAlpha);
        public static readonly Color StageGlowColor = UiTheme.WithAlpha(UiTheme.Gold400, StageGlowAlpha);
        public static readonly Color FloorSheenColor = UiTheme.WithAlpha(UiTheme.Cream100, FloorSheenAlpha);

        private CharacterCreationController _controller;
        private GameSession _session;
        private Action<GameState> _onConfirmed;
        private bool _showRequested;

        /// <summary>Panel gizlendiginde (iptal/onay) yayinlanir; ana menu geri doner.</summary>
        public event Action Hidden;

        private TextMeshProUGUI _stepText;
        private TextMeshProUGUI _summaryText;
        private TextMeshProUGUI _validationText;
        private TextMeshProUGUI _pointsText;
        private TextMeshProUGUI _charismaText;
        private TextMeshProUGUI _streetSmartsText;
        private TextMeshProUGUI _coolText;
        private TextMeshProUGUI _stepIndicatorText;
        private TextMeshProUGUI _charismaDescText;
        private TextMeshProUGUI _streetSmartsDescText;
        private TextMeshProUGUI _coolDescText;
        private readonly Button[] _attributeMinusButtons = new Button[3];
        private readonly Button[] _attributePlusButtons = new Button[3];
        private readonly TextMeshProUGUI[] _attributeMinusLabels = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _attributePlusLabels = new TextMeshProUGUI[3];
        private readonly Image[] _attributeMinusImages = new Image[3];
        private readonly Image[] _attributePlusImages = new Image[3];
        private readonly Color[] _attributeMinusBaseColors = new Color[3];
        private readonly Color[] _attributePlusBaseColors = new Color[3];
        private readonly Image[] _stepPipImages = new Image[StepCount];
        private readonly RectTransform[] _stepPipRects = new RectTransform[StepCount];
        private readonly Image[] _stepBadgeSurfaces = new Image[StepBadgeCount];
        private readonly Image[] _stepBadgeIcons = new Image[StepBadgeCount];
        private readonly TextMeshProUGUI[] _stepBadgeLabels = new TextMeshProUGUI[StepBadgeCount];
        private readonly GameObject[] _stepBadgeChecks = new GameObject[StepBadgeCount];
        private readonly RectTransform[] _stepBadgeRectTransforms = new RectTransform[StepBadgeCount];
        private readonly TextMeshProUGUI[] _appearanceValueTexts = new TextMeshProUGUI[4];
        private readonly Image[] _attributePips = new Image[3 * AttributePipCount];
        private readonly Image[] _hintPips = new Image[3 * HintPipCount];
        private Image _unspentChip;
        private TextMeshProUGUI _hintCharismaValueText;
        private TextMeshProUGUI _hintStreetSmartsValueText;
        private TextMeshProUGUI _hintCoolValueText;
        private TextMeshProUGUI _hintPointsText;
        private TextMeshProUGUI _confirmSummaryText;
        private TMP_InputField _nameInput;
        private TMP_InputField _nicknameInput;
        private TMP_InputField _venueNameInput;
        private TMP_InputField _topNameInput;
        private TextMeshProUGUI _previewNameText;
        private TextMeshProUGUI _previewVenueText;
        private Image[] _originFrames;
        private Image[] _originSurfaces;
        private Image[] _originCheckBadges;
        private Image _genderMaleImage;
        private Image _genderFemaleImage;
        private Image[] _skinSwatchImages;

        public void Bind(CharacterCreationController controller, GameSession session)
        {
            _controller = controller;
            _session = session;
        }

        private void Awake()
        {
            if (_controller == null) _controller = GetComponent<CharacterCreationController>();
            if (_controller == null) _controller = GetComponentInChildren<CharacterCreationController>();
            _session = GameSession.Instance;

            _stepText = UiLookup.FindText(transform, "StepText");
            _stepIndicatorText = UiLookup.FindText(transform, "StepIndicatorText");
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _validationText = UiLookup.FindText(transform, "ValidationText");
            _pointsText = UiLookup.FindText(transform, "AttributesSection/PointsText");
            _charismaText = UiLookup.FindText(transform, "AttributesSection/CharismaValueText");
            _streetSmartsText = UiLookup.FindText(transform, "AttributesSection/StreetSmartsValueText");
            _coolText = UiLookup.FindText(transform, "AttributesSection/CoolValueText");
            _charismaDescText = UiLookup.FindText(transform, "AttributesSection/CharismaDescText");
            _streetSmartsDescText = UiLookup.FindText(transform, "AttributesSection/StreetSmartsDescText");
            _coolDescText = UiLookup.FindText(transform, "AttributesSection/CoolDescText");
            UiLookup.SetText(_charismaDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.Charisma));
            UiLookup.SetText(_streetSmartsDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.StreetSmarts));
            UiLookup.SetText(_coolDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.Cool));
            for (int p = 0; p < StepCount; p++)
            {
                _stepPipImages[p] = UiLookup.FindComponent<Image>(transform, "StepPips/StepPip" + p);
                _stepPipRects[p] = _stepPipImages[p] != null ? _stepPipImages[p].rectTransform : null;
            }
            // UI-G2: ikon + etiketli adim rozetleri (aktif altin, biten yesil tik).
            for (int b = 0; b < StepBadgeCount; b++)
            {
                string badgePath = "StepBadges/StepBadge" + b;
                _stepBadgeSurfaces[b] = UiLookup.FindComponent<Image>(transform, badgePath);
                _stepBadgeIcons[b] = UiLookup.FindComponent<Image>(transform, badgePath + "/BadgeIcon");
                _stepBadgeLabels[b] = UiLookup.FindText(transform, badgePath + "/BadgeLabel");
                _stepBadgeChecks[b] = UiLookup.FindObject(transform, badgePath + "/BadgeCheck");
                _stepBadgeRectTransforms[b] = UiLookup.FindChild(transform, badgePath) as RectTransform;
            }
            string[] appearanceValueNames = { "HairValueText", "FaceValueText", "SkinValueText", "OutfitValueText" };
            for (int a = 0; a < appearanceValueNames.Length; a++)
            {
                _appearanceValueTexts[a] = UiLookup.FindText(transform, "AppearanceSection/" + appearanceValueNames[a]);
            }
            string[] attributeNames = { "Charisma", "StreetSmarts", "Cool" };
            for (int r = 0; r < attributeNames.Length; r++)
            {
                for (int pip = 0; pip < AttributePipCount; pip++)
                {
                    _attributePips[r * AttributePipCount + pip] =
                        UiLookup.FindComponent<Image>(transform,
                            "AttributesSection/" + attributeNames[r] + "Pip" + pip);
                    _hintPips[r * HintPipCount + pip] =
                        UiLookup.FindComponent<Image>(transform,
                            "StepHintSection/Hint" + attributeNames[r] + "Pip" + pip);
                }
            }
            _unspentChip = UiLookup.FindComponent<Image>(transform, "AttributesSection/PointsChip");
            _hintCharismaValueText = UiLookup.FindText(transform, "StepHintSection/HintCharismaValueText");
            _hintStreetSmartsValueText = UiLookup.FindText(transform, "StepHintSection/HintStreetSmartsValueText");
            _hintCoolValueText = UiLookup.FindText(transform, "StepHintSection/HintCoolValueText");
            _hintPointsText = UiLookup.FindText(transform, "StepHintSection/HintPointsText");
            _confirmSummaryText = UiLookup.FindText(transform, "ConfirmSection/ConfirmSummaryText");
            _previewNameText = UiLookup.FindText(transform, "PreviewNameText");
            _previewVenueText = UiLookup.FindText(transform, "PreviewVenueText");

            _topNameInput = UiLookup.FindInput(transform, "TopNameInput");
            if (_topNameInput != null)
            {
                _topNameInput.onValueChanged.AddListener(delegate (string v) { OnNameFieldChanged(_topNameInput, v); });
                _topNameInput.onEndEdit.AddListener(OnNameFieldEndEdit);
            }

            _originFrames = new Image[CharacterOriginCatalog.Count];
            _originSurfaces = new Image[CharacterOriginCatalog.Count];
            _originCheckBadges = new Image[CharacterOriginCatalog.Count];
            for (int o = 0; o < CharacterOriginCatalog.Count; o++)
            {
                int originIndex = o;
                string cardPath = "OriginSection/OriginCard" + o;
                _originFrames[o] = UiLookup.FindComponent<Image>(transform, cardPath);
                _originSurfaces[o] = UiLookup.FindComponent<Image>(transform, cardPath + "/Surface");
                _originCheckBadges[o] = UiLookup.FindComponent<Image>(transform, cardPath + "/CheckBadge");
                UiLookup.FindButton(transform, cardPath, delegate
                {
                    AudioManager.Click();
                    Controller().SelectOrigin(originIndex);
                });
            }

            _genderMaleImage = UiLookup.FindComponent<Image>(transform, "GenderSection/GenderMaleButton");
            _genderFemaleImage = UiLookup.FindComponent<Image>(transform, "GenderSection/GenderFemaleButton");
            UiLookup.FindButton(transform, "GenderSection/GenderMaleButton", delegate { AudioManager.Click(); Controller().SelectGender(CharacterGender.Male); });
            UiLookup.FindButton(transform, "GenderSection/GenderFemaleButton", delegate { AudioManager.Click(); Controller().SelectGender(CharacterGender.Female); });

            _skinSwatchImages = new Image[CharacterOptionCatalog.SkinToneCount];
            for (int i = 0; i < _skinSwatchImages.Length; i++)
            {
                int skinIndex = i;
                _skinSwatchImages[i] = UiLookup.FindComponent<Image>(transform, "AppearanceSection/SkinToneSwatch" + i);
                UiLookup.FindButton(transform, "AppearanceSection/SkinToneSwatch" + i, delegate
                {
                    AudioManager.Click();
                    Controller().SetSkinToneIndex(skinIndex);
                });
            }

            WireCycle("AppearanceSection/HairPrevButton", "AppearanceSection/HairNextButton", CharacterOptionCatalog.HairOptionCount,
                delegate (int i) { Controller().SetHairIndex(i); }, delegate { return Controller().Draft.HairIndex; });
            WireCycle("AppearanceSection/FacePrevButton", "AppearanceSection/FaceNextButton", CharacterOptionCatalog.FaceOptionCount,
                delegate (int i) { Controller().SetFaceIndex(i); }, delegate { return Controller().Draft.FaceIndex; });
            WireCycle("AppearanceSection/SkinPrevButton", "AppearanceSection/SkinNextButton", CharacterOptionCatalog.SkinToneCount,
                delegate (int i) { Controller().SetSkinToneIndex(i); }, delegate { return Controller().Draft.SkinToneIndex; });
            WireCycle("AppearanceSection/OutfitPrevButton", "AppearanceSection/OutfitNextButton", CharacterOptionCatalog.StarterOutfitOptionCount,
                delegate (int i) { Controller().SetOutfitIndex(i); }, delegate { return Controller().Draft.OutfitIndex; });

            _nameInput = UiLookup.FindInput(transform, "IdentitySection/NameInput");
            _nicknameInput = UiLookup.FindInput(transform, "IdentitySection/NicknameInput");
            _venueNameInput = UiLookup.FindInput(transform, "IdentitySection/VenueNameInput");
            if (_nameInput != null)
            {
                _nameInput.onValueChanged.AddListener(delegate (string v) { OnNameFieldChanged(_nameInput, v); });
                _nameInput.onEndEdit.AddListener(OnNameFieldEndEdit);
            }
            WireInput("IdentitySection/NicknameInput", delegate (string v) { Controller().SetNickname(v); });
            WireInput("IdentitySection/VenueNameInput", delegate (string v) { Controller().SetVenueName(v); });

            WireAttribute("AttributesSection/CharismaMinusButton", "AttributesSection/CharismaPlusButton", PlayerAttributeKind.Charisma);
            WireAttribute("AttributesSection/StreetSmartsMinusButton", "AttributesSection/StreetSmartsPlusButton", PlayerAttributeKind.StreetSmarts);
            WireAttribute("AttributesSection/CoolMinusButton", "AttributesSection/CoolPlusButton", PlayerAttributeKind.Cool);
            HardenAttributeSectionRaycasts();

            UiLookup.FindButton(transform, "RandomizeButton", delegate
            {
                AudioManager.Click();
                Controller().Randomize();
            });
            UiLookup.FindButton(transform, "BackButton", OnBackClicked);
            UiLookup.FindButton(transform, "NextButton", OnNextClicked);
            UiLookup.FindButton(transform, "ConfirmButton", OnConfirmClicked);
            UiLookup.FindButton(transform, "CancelButton", delegate { AudioManager.Click(); Hide(); });

            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            UiFontRegistry.ApplyTitle(title);
            // Panel prefab'i inaktif kurulur; Awake ilk aktivasyonda calisir.
            // Show() bu bayragi onceden set ettiginden yalnizca dogrudan
            // (Show'suz) aktivasyonlarda kendini gizler.
            if (!_showRequested) gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            CharacterCreationController controller = Controller();
            if (controller != null)
            {
                controller.StepChanged += OnStepChanged;
                controller.DraftChanged += Refresh;
            }
            Refresh();
        }

        private void OnDisable()
        {
            CharacterCreationController controller = Controller();
            if (controller != null)
            {
                controller.StepChanged -= OnStepChanged;
                controller.DraftChanged -= Refresh;
            }
        }

        /// <summary>Paneli açar; onayda onConfirmed yeni GameState ile çağrılır.</summary>
        public void Show(Action<GameState> onConfirmed)
        {
            _showRequested = true;
            _onConfirmed = onConfirmed;
            if (_session == null) _session = GameSession.Instance;
            int points = 2;
            if (_session != null && _session.Catalog != null && _session.Catalog.Balance != null)
            {
                points = _session.Catalog.Balance.AttributePointsAtStart;
            }
            Controller().StartNew(points);
            gameObject.SetActive(true);
            Refresh();
            OpenFocusScope(false);
        }

        public void Hide()
        {
            _showRequested = false;
            FocusNavigator.CloseScope(this);
            gameObject.SetActive(false);
            if (Hidden != null) Hidden.Invoke();
        }

        // HE-08 (#180): diğer modallar gibi odak kapsamı açar; Esc CANCEL ile aynı işi yapar.
        // Kapsam açıldığı andaki düğmeleri tuttuğundan her adım değişiminde yeniden kurulur.
        private void OpenFocusScope(bool keepSelection)
        {
            GameObject selected = keepSelection ? FocusNavigator.CurrentSelected() : null;
            string selectedName = selected != null && selected.transform.IsChildOf(transform) ? selected.name : "";
            FocusNavigator.OpenPanel(this, gameObject,
                new[] { selectedName, "NextButton", "ConfirmButton" }, OnEscapePressed);
        }

        private void OnStepChanged()
        {
            Refresh();
            if (FocusNavigator.IsOpen(this)) OpenFocusScope(true);
        }

        private void OnEscapePressed()
        {
            // Yazı alanı seçiliyken Esc yalnız alandan çıkar; taslak tek tuşla kaybolmasın.
            GameObject selected = FocusNavigator.CurrentSelected();
            if (selected != null && selected.GetComponentInParent<TMP_InputField>() != null)
            {
                OpenFocusScope(false);
                return;
            }
            Hide();
        }

        private CharacterCreationController Controller()
        {
            if (_controller == null) _controller = GetComponentInChildren<CharacterCreationController>();
            return _controller;
        }

        private void OnBackClicked()
        {
            AudioManager.Click();
            Controller().GoBack();
            Refresh();
        }

        private void OnNextClicked()
        {
            AudioManager.Click();
            CommitNameField();
            CharacterValidationResult result;
            if (!Controller().GoNext(out result))
            {
                ShowValidation(result);
                return;
            }
            UiLookup.SetText(_validationText, "");
            Refresh();
        }

        private void OnConfirmClicked()
        {
            AudioManager.Click();
            CommitNameField();
            if (_session == null) _session = GameSession.Instance;
            if (_session == null) { UiLookup.SetText(_validationText, "No game session."); return; }

            // Once dogrula: gecersiz taslakta StartNewGame calismasin.
            CharacterCreationSession session = Controller().Session;
            if (session == null) { UiLookup.SetText(_validationText, "No creation session."); return; }
            CharacterValidationResult precheck = session.ValidateStep(CharacterCreationStep.Confirm);
            if (precheck == null || !precheck.IsValid) { ShowValidation(precheck); return; }

            CharacterCreationDraft draft = Controller().Draft;
            var options = new NewGameOptions();
            options.PlayerDisplayName = draft.DisplayName;
            options.PlayerNickname = draft.Nickname;
            options.OriginId = draft.OriginId;
            options.Gender = draft.Gender;
            options.HairId = draft.ResolvedHairId;
            options.FaceId = draft.ResolvedFaceId;
            options.SkinToneId = draft.ResolvedSkinToneId;
            options.Charisma = draft.Charisma;
            options.StreetSmarts = draft.StreetSmarts;
            options.Cool = draft.Cool;
            if (!string.IsNullOrEmpty(draft.ResolvedStarterOutfitId))
            {
                options.StartingOutfitIds.Add(draft.ResolvedStarterOutfitId);
            }

            GameState state = _session.StartNewGame(options);
            CharacterValidationResult result;
            if (!Controller().TryConfirm(state, out result))
            {
                ShowValidation(result);
                return;
            }
            Hide();
            if (_onConfirmed != null) _onConfirmed(state);
        }

        private void ShowValidation(CharacterValidationResult result)
        {
            if (result == null || result.Errors.Count == 0) return;
            UiLookup.SetText(_validationText, ValidationMessage(result.Errors[0]));
        }

        public static string ValidationMessage(string code)
        {
            if (code == "attribute_points_unspent") return "Spend your remaining attribute points to continue.";
            if (code.StartsWith("attribute_")) return "Check your attribute points.";
            if (code.StartsWith("sign_")) return "Choose a sign color and symbol.";
            string field;
            string range;
            if (code.StartsWith("display_name_")) { field = "Name"; range = "2-16"; }
            else if (code.StartsWith("nickname_")) { field = "Nickname"; range = "2-12"; }
            else if (code.StartsWith("venue_name_")) { field = "Venue name"; range = "3-24"; }
            else return "Check your character choices before continuing.";
            if (code.EndsWith("_empty")) return "Fill in the missing names or click FILL BLANKS.";
            if (code.EndsWith("_invalid_start")) return field + " must start with a letter (A-Z).";
            if (code.EndsWith("_invalid_end")) return field + " must end with a letter or number.";
            if (code.EndsWith("_invalid_characters")) return field + " can use A-Z, numbers, spaces, hyphens, apostrophes and periods.";
            return field + " must be " + range + " characters long.";
        }

        private void Refresh()
        {
            CharacterCreationController controller = Controller();
            if (controller == null || controller.Draft == null) return;
            CharacterCreationDraft draft = controller.Draft;
            CharacterCreationStep step = controller.CurrentStep;
            UiLookup.SetText(_validationText, "");
            UiLookup.SetText(UiLookup.FindText(transform, "RandomizeButton/Label"),
                step == CharacterCreationStep.Identity ? "FILL BLANKS" : "RANDOMIZE");
            if (step == CharacterCreationStep.Identity)
                UiLookup.SetText(UiLookup.FindText(transform, "IdentitySection/IdentityTipCard/IdentityTipText"),
                    "Name 2-16 · Nickname 2-12 · Venue 3-24. FILL BLANKS keeps your other choices.");

            // BUG-R5-04: adım metni iki kez yazılmasın — StepText yalnız adım
            // adını ("APPEARANCE"), StepPips + StepIndicatorText yalnız
            // "2 / 5" sayacını ve kapsül noktaları taşır (R7).
            UiLookup.SetText(_stepText, CharacterCreationCopy.StepNameEn(step).ToUpperInvariant());
            UiLookup.SetText(_stepIndicatorText, FormatStepCounter(step));
            RefreshStepBadges(step);
            RefreshGenderAndSkinHighlights(draft);
            RefreshOriginCards(draft);
            SyncIdentityInputs(draft);
            // R-11: sol APPEARANCE kartı (cinsiyet + görünüm) her adımda görünür;
            // sağ kart adıma göre kimlik / nitelik / onay / ipucu gösterir.
            UiLookup.SetActive(transform, "GenderSection", true);
            UiLookup.SetActive(transform, "AppearanceSection", true);
            UiLookup.SetActive(transform, "IdentitySection", step == CharacterCreationStep.Identity);
            UiLookup.SetActive(transform, "AttributesSection", step == CharacterCreationStep.Attributes);
            UiLookup.SetActive(transform, "ConfirmSection", step == CharacterCreationStep.Confirm);
            UiLookup.SetActive(transform, "StepHintSection", step == CharacterCreationStep.Gender || step == CharacterCreationStep.Appearance);
            UiLookup.SetActive(transform, "NextButton", step != CharacterCreationStep.Confirm);
            UiLookup.SetActive(transform, "ConfirmButton", step == CharacterCreationStep.Confirm);
            UiLookup.SetActive(transform, "BackButton", controller.Session != null && controller.Session.CanGoBack);

            UiLookup.SetText(_charismaText, draft.Charisma.ToString());
            UiLookup.SetText(_streetSmartsText, draft.StreetSmarts.ToString());
            UiLookup.SetText(_coolText, draft.Cool.ToString());
            UiLookup.SetText(_charismaDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.Charisma));
            UiLookup.SetText(_streetSmartsDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.StreetSmarts));
            UiLookup.SetText(_coolDescText, CharacterCreationCopy.GetAttributeDescriptionEn(PlayerAttributeKind.Cool));
            UiLookup.SetText(_pointsText, FormatUnspentCounter(draft));
            UiLookup.SetText(_hintCharismaValueText, draft.Charisma.ToString());
            UiLookup.SetText(_hintStreetSmartsValueText, draft.StreetSmarts.ToString());
            UiLookup.SetText(_hintCoolValueText, draft.Cool.ToString());
            UiLookup.SetText(_hintPointsText, "Unspent: " + draft.UnspentPoints);
            UiLookup.SetText(_confirmSummaryText, FormatConfirmSummary(draft));
            RefreshAppearanceValueLabels(draft);
            RefreshAttributePips(draft);
            RefreshUnspentChip(draft);
            RefreshAttributeButtons(draft);

            UiLookup.SetText(_summaryText, FormatSummaryLine(draft));
            RefreshPreviewIdentity(draft);
            controller.RefreshPreview();
        }

        /// <summary>Onay adımındaki BOSS PROFILE özeti (R7/R8) — boş alan yerine boss kartı.</summary>
        public static string FormatConfirmSummary(CharacterCreationDraft draft)
        {
            if (draft == null) return "";
            string name = FormatDisplayName(draft);
            string nickname = string.IsNullOrWhiteSpace(draft.Nickname)
                ? "No nickname" : "\"" + SanitizeVisibleName(draft.Nickname, DefaultPlayerName, false) + "\"";
            string venue = SanitizeVisibleName(draft.VenueName, "No sign yet", true);
            string originLine = CharacterOriginCatalog.FormatSummaryLine(draft.OriginId);
            return "Name: " + name
                + "\nNickname: " + nickname
                + "\nOrigin: " + originLine
                + "\nVenue sign: " + venue
                + "\n\nCharisma " + draft.Charisma + " · Street Smarts " + draft.StreetSmarts + " · Cool " + draft.Cool
                + "\n" + draft.Gender + " · Hair " + (draft.HairIndex + 1) + "/" + CharacterOptionCatalog.HairOptionCount
                + " · Face " + (draft.FaceIndex + 1) + "/" + CharacterOptionCatalog.FaceOptionCount
                + "\nSkin " + (draft.SkinToneIndex + 1) + "/" + CharacterOptionCatalog.SkinToneCount
                + " · Outfit " + (draft.OutfitIndex + 1) + "/" + CharacterOptionCatalog.StarterOutfitOptionCount;
        }

        /// <summary>WP-8 (V40): UNSPENT sayaci metni ("UNSPENT POINTS: 0").</summary>
        public static string FormatUnspentCounter(CharacterCreationDraft draft)
        {
            int unspent = draft != null ? Math.Max(0, draft.UnspentPoints) : 0;
            return "UNSPENT POINTS: " + unspent;
        }

        /// <summary>
        /// WP-8 (V39): isim levhasinin ust satiri — ad + varsa tirnakli takma ad.
        /// Ozet satiri, levha ve onay ekrani ayni taslak alanlarindan beslenir.
        /// </summary>
        public static string FormatIdentityPlateName(CharacterCreationDraft draft)
        {
            if (draft == null) return DefaultPlayerName;
            string line = FormatDisplayName(draft);
            if (!string.IsNullOrWhiteSpace(draft.Nickname))
            {
                string nickname = SanitizeVisibleName(draft.Nickname, DefaultPlayerName, false);
                // R4-04: "Lucky Tony \"Tony\"" gibi takma ad adın içinde zaten geçiyorsa
                // tekrar etme; tırnak yalnız gerçekten farklı bir kimlik katıyorsa eklenir.
                bool duplicate = line.IndexOf(nickname, System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (!duplicate) line += " \"" + nickname + "\"";
            }
            return line;
        }

        /// <summary>
        /// WP-8 (V39): isim levhasinin alt satiri — mekan adi (bos ise "").
        /// Ozet satirindaki "Venue:" ile ayni SanitizeVisibleName kuralini kullanir.
        /// </summary>
        public static string FormatIdentityPlateVenue(CharacterCreationDraft draft)
        {
            if (draft == null || string.IsNullOrWhiteSpace(draft.VenueName)) return "";
            return SanitizeVisibleName(draft.VenueName, "Back Room", true);
        }

        /// <summary>WP-8 (V40): '+' dugmesi tiklanabilir mi (puan var ve ust sinirin alti).</summary>
        public static bool CanSpendPoint(CharacterCreationDraft draft, PlayerAttributeKind kind)
        {
            if (draft == null || draft.UnspentPoints <= 0) return false;
            return GetDraftAttribute(draft, kind) < CharacterValidator.MaxAttributeValue;
        }

        /// <summary>
        /// WP-8 (V40): '-' dugmesi tiklanabilir mi — koken bonusu geri alinamaz;
        /// taban deger 1 + koken bonusudur (CharacterCreationSession ile ayni kural).
        /// </summary>
        public static bool CanRefundPoint(CharacterCreationDraft draft, PlayerAttributeKind kind)
        {
            if (draft == null) return false;
            int minimum = CharacterValidator.MinAttributeValue
                + CharacterOriginCatalog.GetAttributeBonus(draft.OriginId, kind);
            return GetDraftAttribute(draft, kind) > minimum;
        }

        private static int GetDraftAttribute(CharacterCreationDraft draft, PlayerAttributeKind kind)
        {
            switch (kind)
            {
                case PlayerAttributeKind.Charisma: return draft.Charisma;
                case PlayerAttributeKind.StreetSmarts: return draft.StreetSmarts;
                case PlayerAttributeKind.Cool: return draft.Cool;
                default: return CharacterValidator.MinAttributeValue;
            }
        }

        /// <summary>FIX-19: ozet/podyum/onay icin gorunen ad (bos ise "Tony").</summary>
        public static string FormatDisplayName(CharacterCreationDraft draft)
        {
            if (draft == null) return DefaultPlayerName;
            return SanitizeVisibleName(draft.DisplayName, DefaultPlayerName, false);
        }

        /// <summary>
        /// FIX-19: isim alani canli girdi temizligi — yalniz ASCII harf, bosluk
        /// ve tire; ustuste bosluk/tire yok, bas bosluk/tire yok; en fazla 16
        /// karakter. Kullanici kelime arasi bosluk yazabilsin diye sondaki tek
        /// bosluk/tire yazim sirasinda korunur (Commit'te kirpilir).
        /// Rakam, noktalama ve ASCII disi karakterler (Turkce harfler dahil) atilir.
        /// </summary>
        public static string SanitizeNameInput(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new System.Text.StringBuilder(MaxPlayerNameLength);
            for (int i = 0; i < raw.Length && sb.Length < MaxPlayerNameLength; i++)
            {
                char c = raw[i];
                if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
                {
                    sb.Append(c);
                    continue;
                }
                if (c == ' ' || c == '-')
                {
                    if (sb.Length == 0) continue;
                    char last = sb[sb.Length - 1];
                    if (last == ' ' || last == '-') continue;
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        /// <summary>
        /// FIX-19: alandan cikarken / NEXT-onay oncesi son deger. Sondaki bosluk
        /// ve tire kirpilir; bos kalirsa varsayilan "Tony" kullanilir.
        /// </summary>
        public static string NormalizeNameForCommit(string raw)
        {
            string cleaned = SanitizeNameInput(raw).Trim().TrimEnd('-').Trim();
            return cleaned.Length == 0 ? DefaultPlayerName : cleaned;
        }

        private void OnNameFieldChanged(TMP_InputField source, string raw)
        {
            string sanitized = SanitizeNameInput(raw);
            if (source != null && source.text != sanitized)
            {
                source.SetTextWithoutNotify(sanitized);
                source.caretPosition = sanitized.Length;
                source.selectionAnchorPosition = sanitized.Length;
                source.selectionFocusPosition = sanitized.Length;
            }
            Controller().SetDisplayName(sanitized);
        }

        private void OnNameFieldEndEdit(string raw)
        {
            CharacterCreationController controller = Controller();
            if (controller == null || controller.Draft == null) return;
            string committed = NormalizeNameForCommit(controller.Draft.DisplayName);
            if (committed != controller.Draft.DisplayName)
            {
                controller.SetDisplayName(committed);
            }
        }

        private void CommitNameField()
        {
            CharacterCreationController controller = Controller();
            if (controller == null || controller.Draft == null) return;
            string committed = NormalizeNameForCommit(controller.Draft.DisplayName);
            if (committed != controller.Draft.DisplayName)
            {
                controller.SetDisplayName(committed);
            }
        }

        private void RefreshOriginCards(CharacterCreationDraft draft)
        {
            if (_originFrames == null) return;
            string selectedId = CharacterOriginCatalog.NormalizeId(draft.OriginId);
            for (int i = 0; i < _originFrames.Length; i++)
            {
                CharacterOriginOption option = CharacterOriginCatalog.Get(i);
                bool selected = option != null && option.Id == selectedId;
                if (_originFrames[i] != null)
                {
                    _originFrames[i].color = selected ? OriginSelectedFrameColor : OriginUnselectedFrameColor;
                }
                if (_originSurfaces != null && i < _originSurfaces.Length && _originSurfaces[i] != null)
                {
                    _originSurfaces[i].color = selected ? OriginSelectedSurfaceColor : OriginUnselectedSurfaceColor;
                }
                if (_originCheckBadges != null && i < _originCheckBadges.Length && _originCheckBadges[i] != null)
                {
                    _originCheckBadges[i].gameObject.SetActive(selected);
                }
            }
        }

        /// <summary>Adım sayacı: "2 / 5" (R7; eski [x][>] glif satırı kaldırıldı).</summary>
        public static string FormatStepCounter(CharacterCreationStep step)
        {
            int current = (int)step;
            if (current < 0) current = 0;
            if (current >= StepCount) current = StepCount - 1;
            return (current + 1) + " / " + StepCount;
        }

        /// <summary>
        /// R7/VP7-49: QA/test profil adlari ("Smoke Tester", "Smoke", "Smoke Club",
        /// "Unnamed") arayuzde gorunmesin; yalniz gorsel fallback, veri degismez.
        /// </summary>
        public static string SanitizeVisibleName(string value, string fallback, bool venue)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            string trimmed = value.Trim();
            string lower = trimmed.ToLowerInvariant();
            if (lower == "unnamed" || lower == "smoke tester" || lower == "smoke")
                return venue ? "Back Room" : (lower == "smoke" && !venue ? "Tony" : "Lucky Tony");
            if (venue && (lower == "smoke club" || lower == "smoke")) return "Back Room";
            return trimmed;
        }

        /// <summary>
        /// R7/FIX-19 ozet satiri: girilen ad aninda gorunur; alan bos ise
        /// varsayilan "Tony" yazilir ("No name yet" kaldirildi). Lakap yoksa
        /// tirnak/"?" uretilmez; tasmasiz tek satir. Saf C#, test edilebilir.
        /// </summary>
        public static string FormatSummaryLine(CharacterCreationDraft draft)
        {
            if (draft == null) return "";
            // WP-8 (V39): ad + takma ad, isim levhasiyla ayni yardimcidan gelir.
            string line = FormatIdentityPlateName(draft);
            line += " · " + draft.Gender
                + " · Hair " + (draft.HairIndex + 1) + "/" + CharacterOptionCatalog.HairOptionCount
                + " · Face " + (draft.FaceIndex + 1) + "/" + CharacterOptionCatalog.FaceOptionCount
                + " · Skin " + (draft.SkinToneIndex + 1) + "/" + CharacterOptionCatalog.SkinToneCount
                + " · Outfit " + (draft.OutfitIndex + 1) + "/" + CharacterOptionCatalog.StarterOutfitOptionCount;
            string venue = FormatIdentityPlateVenue(draft);
            if (!string.IsNullOrEmpty(venue)) line += " · Venue: " + venue;
            return line;
        }

        private void RefreshGenderAndSkinHighlights(CharacterCreationDraft draft)
        {
            bool male = draft.Gender == CharacterGender.Male;
            if (_genderMaleImage != null)
            {
                _genderMaleImage.color = male ? UiTheme.Gold400 : Color.white;
            }
            if (_genderFemaleImage != null)
            {
                _genderFemaleImage.color = male ? Color.white : UiTheme.Gold400;
            }
            if (_skinSwatchImages != null)
            {
                for (int i = 0; i < _skinSwatchImages.Length; i++)
                {
                    Image swatch = _skinSwatchImages[i];
                    if (swatch == null) continue;
                    Color baseColor = LayeredCharacterView.GetSkinToneSwatchColor(i);
                    bool selected = draft.SkinToneIndex == i;
                    swatch.color = selected
                        ? new Color(Mathf.Min(1f, baseColor.r * 1.15f), Mathf.Min(1f, baseColor.g * 1.15f), Mathf.Min(1f, baseColor.b * 1.15f))
                        : baseColor;
                    swatch.rectTransform.localScale = selected ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
                    // Açık ten tonunda koyu mürekkep, koyu ten tonunda krem etiket.
                    TextMeshProUGUI label = swatch.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (label != null)
                    {
                        label.color = UiTheme.RelativeLuminance(baseColor) < 0.32f ? UiTheme.Cream100 : UiTheme.Ink900;
                    }
                }
            }
        }

        /// <summary>
        /// UI-G2 adım rozetleri: aktif adım altın zemin + koyu metin, tamamlanan
        /// adım krem zemin + yeşil tik, sıradaki adım lacivert zemin + soluk
        /// metin. Rozet etiketi/ikonu sabittir (StepBadgeLabel/IconKey).
        /// </summary>
        private void RefreshStepBadges(CharacterCreationStep step)
        {
            int current = (int)step;
            for (int i = 0; i < StepBadgeCount; i++)
            {
                bool done = i < current;
                bool now = i == current;
                Color surface = now ? StepBadgeActiveColor : (done ? StepBadgeDoneColor : StepBadgeUpcomingColor);
                Color text = now ? StepBadgeActiveTextColor : (done ? StepBadgeDoneTextColor : StepBadgeUpcomingTextColor);
                if (_stepBadgeSurfaces[i] != null) _stepBadgeSurfaces[i].color = surface;
                if (_stepBadgeLabels[i] != null) _stepBadgeLabels[i].color = text;
                if (_stepBadgeIcons[i] != null)
                {
                    _stepBadgeIcons[i].color = done ? StepBadgeDoneIconColor : text;
                }
                if (_stepBadgeChecks[i] != null && _stepBadgeChecks[i].activeSelf != done)
                {
                    _stepBadgeChecks[i].SetActive(done);
                }
                if (_stepBadgeRectTransforms[i] != null)
                {
                    _stepBadgeRectTransforms[i].localScale = now ? new Vector3(1.04f, 1.04f, 1f) : Vector3.one;
                }
            }
        }

        /// <summary>Sol kart satırlarında seçili değer etiketi: "Hair 1/4".</summary>
        private void RefreshAppearanceValueLabels(CharacterCreationDraft draft)
        {
            if (_appearanceValueTexts == null) return;
            int[] indices = { draft.HairIndex, draft.FaceIndex, draft.SkinToneIndex, draft.OutfitIndex };
            string[] labels = { "Hair", "Face", "Skin", "Outfit" };
            int[] counts =
            {
                CharacterOptionCatalog.HairOptionCount,
                CharacterOptionCatalog.FaceOptionCount,
                CharacterOptionCatalog.SkinToneCount,
                CharacterOptionCatalog.StarterOutfitOptionCount
            };
            for (int i = 0; i < _appearanceValueTexts.Length && i < labels.Length; i++)
            {
                UiLookup.SetText(_appearanceValueTexts[i], FormatAppearanceValue(labels[i], indices[i], counts[i]));
            }
        }

        /// <summary>Nitelik renk çubukları (5 pip) — sağ kart ve ipucu bölümü.</summary>
        private void RefreshAttributePips(CharacterCreationDraft draft)
        {
            int[] values = { draft.Charisma, draft.StreetSmarts, draft.Cool };
            for (int r = 0; r < values.Length; r++)
            {
                int filled = FilledPipCount(values[r], AttributePipCount);
                for (int pip = 0; pip < AttributePipCount; pip++)
                {
                    Image image = _attributePips[r * AttributePipCount + pip];
                    if (image != null)
                    {
                        image.color = pip < filled ? AttributePipOnColor : AttributePipOffColor;
                    }
                    Image hintImage = _hintPips[r * HintPipCount + pip];
                    if (hintImage != null)
                    {
                        hintImage.color = pip < filled ? AttributePipOnColor : AttributePipOffColor;
                    }
                }
            }
        }

        /// <summary>"Unspent" altın çipi: puan varken altın, bitince nötr krem.</summary>
        private void RefreshUnspentChip(CharacterCreationDraft draft)
        {
            bool hasPoints = draft.UnspentPoints > 0;
            if (_unspentChip != null)
            {
                _unspentChip.color = hasPoints ? UnspentChipColor : UiTheme.CreamDisabled;
            }
            if (_pointsText != null)
            {
                _pointsText.color = UnspentChipTextColor;
            }
        }

        /// <summary>
        /// WP-8 (V40): nitelik +/- dugmeleri taban/ust sinirda veya puan
        /// bitince pasiflesir (tiklanamaz + soluk gri gorunum).
        /// </summary>
        private void RefreshAttributeButtons(CharacterCreationDraft draft)
        {
            PlayerAttributeKind[] kinds =
            {
                PlayerAttributeKind.Charisma, PlayerAttributeKind.StreetSmarts, PlayerAttributeKind.Cool
            };
            for (int i = 0; i < kinds.Length; i++)
            {
                ApplyAttributeButtonState(_attributeMinusButtons[i], _attributeMinusLabels[i],
                    _attributeMinusImages[i], _attributeMinusBaseColors[i], CanRefundPoint(draft, kinds[i]));
                ApplyAttributeButtonState(_attributePlusButtons[i], _attributePlusLabels[i],
                    _attributePlusImages[i], _attributePlusBaseColors[i], CanSpendPoint(draft, kinds[i]));
            }
        }

        /// <summary>
        /// WP-8 (V39): podyum levhasi — ad/takma ad her zaman ustte; mekan
        /// varsa alt satira yazilir, yoksa ad levha ortasina ortalanir.
        /// </summary>
        private void RefreshPreviewIdentity(CharacterCreationDraft draft)
        {
            string name = FormatIdentityPlateName(draft);
            string venue = FormatIdentityPlateVenue(draft);
            UiLookup.SetText(_previewNameText, name);
            UiLookup.SetText(_previewVenueText, venue);
            if (_previewNameText != null)
            {
                bool hasVenue = !string.IsNullOrEmpty(venue);
                RectTransform rect = _previewNameText.rectTransform;
                float top = hasVenue ? PreviewNameTextTop : 0f;
                float height = hasVenue ? PreviewNameTextHeight : PreviewNamePlateHeight;
                rect.anchoredPosition = new Vector2(PreviewNamePlateX, -(PreviewNamePlateY + top));
                rect.sizeDelta = new Vector2(PreviewNamePlateWidth, height);
            }
        }

        private static void ApplyAttributeButtonState(Button button, TextMeshProUGUI label, Image image,
            Color baseColor, bool enabled)
        {
            if (button != null) button.interactable = enabled;
            if (label != null)
            {
                label.color = enabled ? AttributeButtonTextColor : AttributeButtonDisabledTextColor;
            }
            if (image != null)
            {
                image.color = enabled
                    ? baseColor
                    : new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * AttributeButtonDisabledAlpha);
            }
        }

        // Randomize bos isimleri doldurunca input metinleri de guncellenir;
        // kullanicinin yazdigi metinle ayni degerdeyse dokunulmaz. FIX-19:
        // ust-orta isim alani ve kimlik adimi ayni DisplayName'e baglidir.
        private void SyncIdentityInputs(CharacterCreationDraft draft)
        {
            SetInputWithoutNotify(_topNameInput, draft.DisplayName);
            SetInputWithoutNotify(_nameInput, draft.DisplayName);
            SetInputWithoutNotify(_nicknameInput, draft.Nickname);
            SetInputWithoutNotify(_venueNameInput, draft.VenueName);
        }

        private static void SetInputWithoutNotify(TMP_InputField input, string value)
        {
            if (input == null) return;
            string wanted = value ?? "";
            if (input.text == wanted) return;
            input.SetTextWithoutNotify(wanted);
        }

        private void WireCycle(string prevPath, string nextPath, int count, Action<int> set, Func<int> get)
        {
            UiLookup.FindButton(transform, prevPath, delegate
            {
                AudioManager.Click();
                int next = get() - 1;
                if (next < 0) next = count - 1;
                set(next);
            });
            UiLookup.FindButton(transform, nextPath, delegate
            {
                AudioManager.Click();
                int next = get() + 1;
                if (next >= count) next = 0;
                set(next);
            });
        }

        private void WireInput(string path, Action<string> onChange)
        {
            TMP_InputField input = UiLookup.FindInput(transform, path);
            if (input != null) input.onValueChanged.AddListener(delegate (string v) { onChange(v); });
        }

        private int _lastAttributeActionFrame = -1;
        private int _lastAttributeActionKind = -1;
        private bool _lastAttributeActionRefund;

        private void WireAttribute(string minusPath, string plusPath, PlayerAttributeKind kind)
        {
            int index = (int)kind;
            Button minus = UiLookup.FindButton(transform, minusPath, delegate
            {
                HandleAttributeAction(kind, true);
            });
            Button plus = UiLookup.FindButton(transform, plusPath, delegate
            {
                HandleAttributeAction(kind, false);
            });
            if (index < 0 || index >= 3) return;
            _attributeMinusButtons[index] = minus;
            _attributePlusButtons[index] = plus;
            _attributeMinusLabels[index] = minus != null ? UiLookup.FindText(minus.transform, "Label") : null;
            _attributePlusLabels[index] = plus != null ? UiLookup.FindText(plus.transform, "Label") : null;
            _attributeMinusImages[index] = minus != null ? minus.GetComponent<Image>() : null;
            _attributePlusImages[index] = plus != null ? plus.GetComponent<Image>() : null;
            _attributeMinusBaseColors[index] = _attributeMinusImages[index] != null
                ? _attributeMinusImages[index].color : Color.white;
            _attributePlusBaseColors[index] = _attributePlusImages[index] != null
                ? _attributePlusImages[index].color : Color.white;
            WireAttributePointerUp(minus, kind, true);
            WireAttributePointerUp(plus, kind, false);
        }

        // PT263-02: InputSystemUIInputModule bir tıklamayı yalnız basış ve
        // bırakış aynı IPointerClickHandler hedefinde kalırsa gönderir. 42x42
        // yuvarlak düğmede basışta UiButtonHover ölçeği küçülürken imleç
        // kenara yakınsa bırakış Button yerine kartı vurabilir; onClick hiç
        // çalışmaz. PointerUp, basışın başladığı Button GameObject'ine her
        // durumda gider; bu yüzden aynı işleyiciyi PointerUp'a da bağlarız.
        // onClick ile aynı karede ikisi birden gelirse tek işlem yapılır.
        private void WireAttributePointerUp(Button button, PlayerAttributeKind kind, bool refund)
        {
            if (button == null) return;
            EventTrigger trigger = button.GetComponent<EventTrigger>();
            if (trigger == null) trigger = button.gameObject.AddComponent<EventTrigger>();
            if (trigger.triggers == null) trigger.triggers = new List<EventTrigger.Entry>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            entry.callback.AddListener(delegate (BaseEventData data)
            {
                PointerEventData pointer = data as PointerEventData;
                if (pointer != null && pointer.button != PointerEventData.InputButton.Left) return;
                HandleAttributeAction(kind, refund);
            });
            trigger.triggers.Add(entry);
        }

        // PT263-02: deger etiketi/aciklama/pip/rozet gibi süs grafikleri
        // raycast hedefi olmasın; yalnız altı düğmenin kendi Image'i ışın alsın.
        private void HardenAttributeSectionRaycasts()
        {
            Transform attributes = UiLookup.FindChild(transform, "AttributesSection");
            if (attributes == null) return;
            Graphic[] graphics = attributes.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic graphic = graphics[i];
                if (graphic == null) continue;
                if (graphic.GetComponent<Button>() != null) continue;
                graphic.raycastTarget = false;
            }
        }

        private void HandleAttributeAction(PlayerAttributeKind kind, bool refund)
        {
            int kindIndex = (int)kind;
            int frame = Time.frameCount;
            if (frame == _lastAttributeActionFrame && kindIndex == _lastAttributeActionKind
                && refund == _lastAttributeActionRefund)
            {
                return;
            }
            CharacterCreationController controller = Controller();
            if (controller == null || controller.Draft == null) return;
            CharacterCreationDraft draft = controller.Draft;
            if (refund ? !CanRefundPoint(draft, kind) : !CanSpendPoint(draft, kind)) return;
            _lastAttributeActionFrame = frame;
            _lastAttributeActionKind = kindIndex;
            _lastAttributeActionRefund = refund;
            AudioManager.Click();
            bool changed = refund ? controller.TryRefundPoint(kind) : controller.TrySpendPoint(kind);
            if (changed) Refresh();
        }
    }
}
