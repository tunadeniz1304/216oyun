using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Karar olayı kartı (MASTER "karar olayları (kartla)", Dalga 2a aktif):
    /// gece ortasında açılır, gece durur (DecisionEvent fazı); seçenekler
    /// etki önizlemesiyle gelir, gereksinimi tutmayan seçenek pasiftir ve
    /// nedenini gösterir.
    ///
    /// FIX-12 (r9): 1024x680 lacivert-altın kart; solda 360x480 lacivert-altın
    /// çerçeveli illüstrasyon paneli (kategoriye göre mekân/sokak arka planı +
    /// karakter portresi/katmanı + altın vinyet + hafif kenar parlaması), sağda
    /// başlık + gövde + altın ayraçlı seçenek satırları. Tek harflik monogram
    /// ("S") kaldırıldı; görsel anahtarı çözülemezse sırasıyla olay ikonu,
    /// nötr dedektif silueti (dec_placeholder_detective) kullanılır. Kart
    /// açıkken arka plan (PLAN/BUILD MODE/DONE) NarrativeModalChrome ile
    /// gizlenir; kapanınca geri gelir.
    /// </summary>
    public class DecisionEventCard : MonoBehaviour
    {
        // FIX-12 kompozisyon sabitleri (1920x1080 referans; PanelRect, SceneBuilder
        // ve EditMode sınır kutusu testleri aynı tek kaynağı kullanır).
        public const float PanelWidth = 1024f;
        public const float PanelHeight = 680f;
        public const float SpeakerTabWidth = 520f;
        public const float SpeakerTabHeight = 52f;
        public const float PortraitLeft = 28f;
        public const float PortraitTop = 92f;
        public const float PortraitWidth = 360f;
        public const float PortraitHeight = 480f;
        public const float CategoryPlateTop = 584f;
        public const float CategoryPlateHeight = 34f;
        public const float CategoryPlateWidth = 300f;
        public const float ContentLeft = 416f;
        // ART18-09: sağ içerik güvenli payı 48 px; kâğıt dokusunun sağ köşe
        // süsleri panelin sağ güvenli bandında kalır, seçenek satırlarının/
        // metinlerin üstüne binmez.
        public const float ContentRightGap = 48f;
        public const float TitleTop = 54f;
        public const float TitleHeight = 74f;
        public const float TitleRightGap = 78f;
        public const float DividerOneTop = 136f;
        public const float BodyTop = 148f;
        public const float BodyHeight = 160f;
        public const float DividerTwoTop = 314f;
        public const float ChoicesTop = 330f;
        public const float ChoicesBottom = 648f;
        public const float ChoiceSpacing = 8f;
        public const float ChoiceMinHeight = 56f;
        public const float ChoiceMaxHeight = 100f;
        // FIX-23 (r10 / VP10-12): kapatma X düğmesi 44×44 krem-altın kapsül,
        // kartın sağ üst köşesinden 16 px iç pay; koyu lacivert 22 px X,
        // hover'da altın dolgu (kontrast ≥4,5:1).
        public const float CloseSize = 44f;
        public const float CloseSizeMin = 44f;
        public const float CloseTop = 16f;
        public const float CloseRight = 16f;
        public const float CloseBorderThickness = 2.2f;
        public const float DividerHeight = 2f;
        public static readonly Color CloseSurfaceColor = UiTheme.Cream100;
        public static readonly Color CloseHoverColor = UiTheme.Gold400;
        public static readonly Color CloseBorderColor = UiTheme.GoldBorder;
        public static readonly Color CloseLabelColor = UiTheme.Navy900;
        // Button ColorTint çarpımsaldır: Cream100 × CloseHoverTint = Gold400.
        public static readonly Color CloseHoverTint = new Color(
            Mathf.Min(1f, CloseHoverColor.r / Mathf.Max(0.01f, CloseSurfaceColor.r)),
            Mathf.Min(1f, CloseHoverColor.g / Mathf.Max(0.01f, CloseSurfaceColor.g)),
            Mathf.Min(1f, CloseHoverColor.b / Mathf.Max(0.01f, CloseSurfaceColor.b)),
            1f);

        // Tipografi (FIX-12): başlık 28 Bold, gövde 19 Regular, seçenek başlığı
        // 18 Bold, etkiler 15 SemiBold, konuşmacı 20 Bold, kategori 14 Bold.
        public const float TitleFontSize = 28f;
        public const float TitleFontSizeMin = 22f;
        public const float BodyFontSize = 19f;
        public const float BodyFontSizeMin = 16f;
        public const float ChoiceTitleFontSize = 18f;
        public const float ChoiceTitleFontSizeMin = 16f;
        // A11Y18-03: karar etki satırı 15 (min 13) → 16 px taban; kategori 14 → 16.
        public const float ChoiceEffectFontSize = 16f;
        public const float ChoiceEffectFontSizeMin = 16f;
        public const float SpeakerFontSize = 20f;
        public const float SpeakerFontSizeMin = 16f;
        public const float CategoryFontSize = 16f;
        public const float CategoryFontSizeMin = 14f;
        public const float CloseFontSize = 22f;
        public const float FadeInSeconds = 0.15f;

        // İllüstrasyon kaynak anahtarları (Art/Generated ve Resources/DecisionArt).
        // SceneBuilder bu anahtarların sprite referanslarını prefab'a bağlar;
        // eski prefab'da referans yoksa EventCard portresi/ikonu ve Resources
        // yedeği kullanılır.
        public const string FallbackBackdropKey = "dec_fallback_backdrop";
        public const string PlaceholderKey = "dec_placeholder_detective";
        public const string VignetteKey = "dec_gold_vignette";
        public const string GlowKey = "dec_gold_glow";
        // INT-MODALS (P12-23/24): kâğıt dokusu (9-slice 64) + etki ikonları.
        public const string PaperTextureKey = "ui_decision_card_paper_a";
        public const string EffectCashKey = "ui_decision_effect_cash_a";
        public const string EffectReputationKey = "ui_decision_effect_reputation_a";
        public const string EffectHeatKey = "ui_decision_effect_heat_a";
        public const string EffectTrustKey = "ui_decision_effect_trust_a";
        public const string EffectRiskKey = "ui_decision_effect_risk_a";
        public const string EffectCommissionerKey = "ui_decision_effect_commissioner_a";
        public static readonly string[] EffectIconKeys =
        {
            EffectCashKey, EffectReputationKey, EffectHeatKey,
            EffectTrustKey, EffectRiskKey, EffectCommissionerKey
        };
        public const float EffectIconSize = 16f;
        public const float EffectIconGap = 3f;
        public const float EffectEntryGap = 10f;
        // ART18-09: kâğıt dokusu artık seçenek satırlarına uygulanmaz (her satıra
        // kopyalanan altın köşe süsleri koyu tintte siyah leke gibi okunuyordu).
        // Doku tek bir arka plan katmanıdır; tint açıldı (0.30/0.32/0.38) ki kâğıt
        // damarı görünür olsun, Light100/Gold400 kontrastı ≥4.5:1 korunur.
        // Sabitler geriye uyum/fallback için tutulur.
        public static readonly Color ChoicePaperUsableTint = new Color(0.185f, 0.255f, 0.375f, 1f);
        public static readonly Color ChoicePaperDisabledTint = new Color(0.105f, 0.155f, 0.225f, 1f);
        public static readonly Color PaperBackdropTint = new Color(0.30f, 0.32f, 0.38f, 1f);
        public const float PaperBackdropLeft = 0f;
        public const float PaperBackdropTop = 0f;
        public const float PaperBackdropRight = 0f;
        public const float PaperBackdropBottom = 0f;
        public const float PaperCornerSafeMargin = 48f;
        public const bool PaperTextureOnChoiceRows = false;

        /// <summary>Etki kaynağı → etki ikonu dosya anahtarı (Risk bilinmeyen/kredi).</summary>
        public static string EffectIconKeyFor(ResourceKind resource)
        {
            switch (resource)
            {
                case ResourceKind.Cash: return EffectCashKey;
                case ResourceKind.Reputation: return EffectReputationKey;
                case ResourceKind.Heat: return EffectHeatKey;
                case ResourceKind.CustomerTrust:
                case ResourceKind.Satisfaction: return EffectTrustKey;
                case ResourceKind.CommissionerRelation: return EffectCommissionerKey;
                case ResourceKind.Prestige: return EffectReputationKey;
                case ResourceKind.CreditScore:
                default: return EffectRiskKey;
            }
        }

        /// <summary>WP-25: ısı artışı (kötü) kırmızı, ısı azalışı yeşil; diğerleri işaret rengi.</summary>
        public static Color EffectEntryColor(DecisionEffectPreviewEntry entry)
        {
            Color positive = new Color32(0x7b, 0xe4, 0x95, 0xFF);
            Color negative = new Color32(0xff, 0x8a, 0x7a, 0xFF);
            // A11Y18-08: renk korlugu paleti acikken yesil/kirmizi ciftler mavi/turuncuya doner.
            bool cvd = A11ySettings.Colorblind;
            if (entry == null) return cvd ? UiA11y.MapColor(positive) : positive;
            if (entry.Resource == ResourceKind.Heat)
                return cvd ? UiA11y.MapColor(entry.Amount > 0f ? negative : positive)
                    : (entry.Amount > 0f ? negative : positive);
            Color chosen = entry.IsPositive ? positive : negative;
            return cvd ? UiA11y.MapColor(chosen) : chosen;
        }

        /// <summary>Etki ikonu için satır metni: "Cash -$180", "Heat +5".</summary>
        public static string EffectEntryText(DecisionEffectPreviewEntry entry)
        {
            if (entry == null) return "";
            string signed = entry.SignedText ?? "";
            string text = string.IsNullOrEmpty(signed) ? entry.Label ?? "" : (entry.Label ?? "") + " " + signed;
            // A11Y18-08: renk korlugu modunda anlam renkten bagimsiz bir sembolle de tasinir.
            if (!A11ySettings.Colorblind || string.IsNullOrEmpty(text)) return text;
            if (text.IndexOf('+') >= 0 || text.IndexOf('-') >= 0 || text.IndexOf('\u2212') >= 0) return text;
            return text + (entry.IsPositive ? " " + UiA11y.GlyphPositive : " " + UiA11y.GlyphNegative);
        }

        public static readonly string[] ArtSpriteKeys =
        {
            // Arka planlar
            "bgd_street_corner",
            "bgd_tier1_room_renovated",
            "bgd_tier1_room_ruined",
            "bgd_tier2_room_renovated",
            "bgd_tier2_room_worn",
            "bgd_tier3_room_luxury",
            "cut_first_raid",
            "cut_foreclosure",
            "cut_opening_night_tier1",
            "cut_opening_club_tier2",
            "cut_opening_casino_tier3",
            "cut_rank_one",
            "dec_fallback_backdrop",
            // Karakter portreleri
            "chr_commissioner_haydar_portrait_neutral",
            "chr_commissioner_haydar_portrait_angry",
            "chr_hasan_amca_portrait_gentle",
            "chr_hasan_amca_portrait_downcast",
            "chr_kara_necmi_portrait_neutral",
            "chr_kara_necmi_portrait_serious",
            "chr_kara_necmi_portrait_teasing",
            "chr_tefeci_riza_portrait_friendly",
            "chr_tefeci_riza_portrait_cold",
            "chr_rival_a_portrait_confident",
            "chr_rival_a_portrait_irritated",
            "chr_rival_b_portrait_furious",
            "chr_rival_b_portrait_smug",
            "chr_rival_c_portrait_hearty",
            "chr_rival_c_portrait_suspicious",
            // Karakter katmanları (tam boy chibi)
            "chr_staff_security_01",
            "chr_staff_doorkeeper_01",
            "chr_staff_dealer_01",
            "chr_staff_dealer_02",
            "chr_staff_manager_01",
            "chr_staff_performer_01",
            "chr_staff_technician_01",
            "chr_staff_accountant_01",
            "chr_customer_cheat_01",
            "chr_customer_gambler_01",
            "chr_customer_shopkeeper_01",
            "chr_customer_tourist_01",
            "chr_customer_undercover_01",
            "chr_customer_whale_01",
            // Olay ikonları (karakter yoksa)
            "icon_ai_event_alarm_a",
            "icon_ai_event_badge_a",
            "icon_ai_event_bottle_a",
            "icon_ai_event_eye_a",
            "icon_ai_event_glove_a",
            "icon_ai_event_pipe_a",
            "icon_ai_event_power_a",
            "icon_ai_event_queue_a",
            "icon_ai_event_roulette_a",
            "icon_ai_event_trash_a",
            "icon_ai_event_trophy_a",
            "icon_ai_event_vipstar_a",
            "icon_ai_event_wrench_a",
            "icon_ai_flame_a",
            "icon_ai_handshake_a",
            "icon_ai_card_a",
            "icon_ai_cash_a",
            // Çerçeve efektleri
            "ui_glow_radial_a",
            "dec_placeholder_detective",
            "dec_gold_vignette",
            "dec_gold_glow",
            // INT-MODALS: karar kartı kâğıt dokusu + etki ikonları
            "ui_decision_card_paper_a",
            "ui_decision_effect_cash_a",
            "ui_decision_effect_reputation_a",
            "ui_decision_effect_heat_a",
            "ui_decision_effect_trust_a",
            "ui_decision_effect_risk_a",
            "ui_decision_effect_commissioner_a"
        };

        [Serializable]
        public class DecisionArtSpriteEntry
        {
            public string key = "";
            public Sprite sprite;
        }

        /// <summary>Olaydan türetilen illüstrasyon tarifi (saf veri, test edilebilir).</summary>
        public class DecisionArtSpec
        {
            public string BackdropKey = FallbackBackdropKey;
            public string CharacterKey = "";
            public string IconKey = "";
            public string CategoryLabel = "DECISION";
        }

        public static Rect PanelRect()
        {
            return new Rect((HudLayout.ReferenceWidth - PanelWidth) * 0.5f,
                (HudLayout.ReferenceHeight - PanelHeight) * 0.5f, PanelWidth, PanelHeight);
        }

        /// <summary>Konuşmacı sekmesi panelin üst kenarından 26 px taşar (ekran içinde kalır).</summary>
        public static Rect SpeakerTabRect()
        {
            Rect panel = PanelRect();
            float centerX = panel.x + panel.width * 0.5f;
            float centerY = panel.y + 2f;
            return new Rect(centerX - SpeakerTabWidth * 0.5f, centerY - SpeakerTabHeight * 0.5f,
                SpeakerTabWidth, SpeakerTabHeight);
        }

        public static Rect PortraitFrameRect()
        {
            Rect panel = PanelRect();
            return new Rect(panel.x + PortraitLeft, panel.y + PortraitTop, PortraitWidth, PortraitHeight);
        }

        public static Rect CategoryPlateRect()
        {
            Rect panel = PanelRect();
            float x = PortraitLeft + (PortraitWidth - CategoryPlateWidth) * 0.5f;
            return new Rect(panel.x + x, panel.y + CategoryPlateTop, CategoryPlateWidth, CategoryPlateHeight);
        }

        public static Rect TitleRect()
        {
            Rect panel = PanelRect();
            return new Rect(panel.x + ContentLeft, panel.y + TitleTop,
                PanelWidth - ContentLeft - TitleRightGap, TitleHeight);
        }

        public static Rect CloseButtonRect()
        {
            Rect panel = PanelRect();
            return new Rect(panel.x + panel.width - CloseRight - CloseSize, panel.y + CloseTop, CloseSize, CloseSize);
        }

        public static Rect TitleDividerRect()
        {
            Rect panel = PanelRect();
            return new Rect(panel.x + ContentLeft, panel.y + DividerOneTop,
                PanelWidth - ContentLeft - ContentRightGap, DividerHeight);
        }

        public static Rect BodyRect()
        {
            Rect panel = PanelRect();
            return new Rect(panel.x + ContentLeft, panel.y + BodyTop,
                PanelWidth - ContentLeft - ContentRightGap, BodyHeight);
        }

        public static Rect BodyDividerRect()
        {
            Rect panel = PanelRect();
            return new Rect(panel.x + ContentLeft, panel.y + DividerTwoTop,
                PanelWidth - ContentLeft - ContentRightGap, DividerHeight);
        }

        public static Rect ChoicesRootRect()
        {
            Rect panel = PanelRect();
            return new Rect(panel.x + ContentLeft, panel.y + ChoicesTop,
                PanelWidth - ContentLeft - ContentRightGap, ChoicesBottom - ChoicesTop);
        }

        /// <summary>Seçenek satırı yüksekliği; 1..5 seçenekte mevcut 318 px alana sığar.</summary>
        public static float ChoiceRowHeight(int choiceCount)
        {
            if (choiceCount <= 0) return 68f;
            float available = ChoicesBottom - ChoicesTop;
            float height = (available - (choiceCount - 1) * ChoiceSpacing) / choiceCount;
            return Mathf.Clamp(height, ChoiceMinHeight, ChoiceMaxHeight);
        }

        public static bool ChoiceRowsFit(int choiceCount)
        {
            if (choiceCount <= 0) return true;
            float available = ChoicesBottom - ChoicesTop;
            float height = ChoiceRowHeight(choiceCount);
            float total = choiceCount * height + (choiceCount - 1) * ChoiceSpacing;
            return total <= available + 0.01f && height >= ChoiceMinHeight - 0.01f;
        }

        /// <summary>Kart içi içerik kapsama oranı (hedef: ölü alan &lt;= %30).</summary>
        public static float ContentCoverageRatio()
        {
            Rect panel = PanelRect();
            float panelArea = panel.width * panel.height;
            if (panelArea <= 0f) return 0f;
            Rect portrait = PortraitFrameRect();
            Rect title = TitleRect();
            Rect body = BodyRect();
            Rect choices = ChoicesRootRect();
            Rect plate = CategoryPlateRect();
            float covered = portrait.width * portrait.height + title.width * title.height
                + body.width * body.height + choices.width * choices.height
                + plate.width * plate.height;
            return Mathf.Clamp01(covered / panelArea);
        }

        // --- Görsel çözümleme (saf; EditMode testleri doğrudan çağırır) -----

        /// <summary>
        /// Olay tanımından illüstrasyon anahtarlarını çözer: önce PortraitId,
        /// sonra başlık/gövde anahtar kelimeleri, sonra kategori eşlemesi.
        /// Her dal en az bir gerçek karakter/ikon ve arka plan anahtarı döndürür;
        /// eşleşmeyen olay nötr dedektif siluetine düşer (asla tek harf yok).
        /// </summary>
        public static DecisionArtSpec ResolveArtSpec(ExtendedEventDefinitionData definition)
        {
            var spec = new DecisionArtSpec();
            if (definition == null)
            {
                spec.BackdropKey = FallbackBackdropKey;
                spec.CharacterKey = PlaceholderKey;
                spec.IconKey = "icon_ai_event_alarm_a";
                spec.CategoryLabel = "DECISION";
                return spec;
            }
            string id = (definition.Id ?? "").ToLowerInvariant();
            string portrait = (definition.PortraitId ?? "").ToLowerInvariant();
            string category = (definition.Category ?? "").ToLowerInvariant();
            string title = (definition.TitleEn ?? "").ToLowerInvariant();
            string body = (definition.BodyEn ?? "").ToLowerInvariant();
            string text = id + " " + title + " " + body;

            switch (portrait)
            {
                case "bouncer_generic":
                    spec.CharacterKey = "chr_staff_security_01";
                    spec.BackdropKey = id.Contains("fight") || title.Contains("fight")
                        ? "bgd_tier1_room_renovated" : "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_glove_a";
                    break;
                case "commissioner_haydar":
                    spec.CharacterKey = id.Contains("raid") && !id.Contains("rumor")
                        ? "chr_commissioner_haydar_portrait_angry"
                        : "chr_commissioner_haydar_portrait_neutral";
                    if (id.Contains("raid") && !id.Contains("rumor"))
                        spec.BackdropKey = "cut_first_raid";
                    else if (id.Contains("rumor"))
                        spec.BackdropKey = "bgd_street_corner";
                    else
                        spec.BackdropKey = "bgd_tier1_room_renovated";
                    spec.IconKey = "icon_ai_event_badge_a";
                    break;
                case "auctioneer_generic":
                    spec.CharacterKey = "chr_staff_accountant_01";
                    spec.BackdropKey = "bgd_tier2_room_worn";
                    spec.IconKey = "icon_ai_event_vipstar_a";
                    break;
                case "celebrity_customer":
                    spec.CharacterKey = "chr_customer_whale_01";
                    spec.BackdropKey = "cut_opening_night_tier1";
                    spec.IconKey = "icon_ai_event_vipstar_a";
                    break;
                case "furniture_seller":
                    spec.CharacterKey = "chr_customer_shopkeeper_01";
                    spec.BackdropKey = "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_queue_a";
                    break;
                case "caught_cheater":
                    spec.CharacterKey = "chr_customer_cheat_01";
                    spec.BackdropKey = "bgd_tier1_room_renovated";
                    spec.IconKey = "icon_ai_event_eye_a";
                    break;
                case "customer_generic":
                    spec.CharacterKey = "chr_customer_gambler_01";
                    spec.BackdropKey = "bgd_tier1_room_renovated";
                    spec.IconKey = "icon_ai_card_a";
                    break;
                case "dealer_generic":
                    if (id.Contains("roulette"))
                    {
                        spec.CharacterKey = "chr_staff_dealer_01";
                        spec.BackdropKey = "cut_opening_night_tier1";
                        spec.IconKey = "icon_ai_event_roulette_a";
                    }
                    else if (id.Contains("stealing"))
                    {
                        spec.CharacterKey = "chr_staff_dealer_02";
                        spec.BackdropKey = "bgd_tier1_room_renovated";
                        spec.IconKey = "icon_ai_event_eye_a";
                    }
                    else
                    {
                        spec.CharacterKey = "chr_staff_dealer_01";
                        spec.BackdropKey = "bgd_tier1_room_renovated";
                        spec.IconKey = "icon_ai_event_eye_a";
                    }
                    break;
                case "gang_enforcer":
                    spec.CharacterKey = "chr_rival_b_portrait_furious";
                    spec.BackdropKey = "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_alarm_a";
                    break;
                case "hasan_amca":
                    spec.CharacterKey = "chr_hasan_amca_portrait_gentle";
                    spec.BackdropKey = "cut_opening_night_tier1";
                    spec.IconKey = "icon_ai_event_queue_a";
                    break;
                case "staff_generic":
                    if (id.Contains("holiday") || title.Contains("holiday"))
                    {
                        spec.CharacterKey = "chr_staff_performer_01";
                        spec.BackdropKey = "cut_opening_night_tier1";
                        spec.IconKey = "icon_ai_event_vipstar_a";
                    }
                    else if (id.Contains("technician"))
                    {
                        spec.CharacterKey = "chr_staff_technician_01";
                        spec.BackdropKey = "bgd_tier2_room_worn";
                        spec.IconKey = "icon_ai_event_wrench_a";
                    }
                    else
                    {
                        spec.CharacterKey = "chr_staff_dealer_02";
                        spec.BackdropKey = "bgd_tier1_room_renovated";
                        spec.IconKey = "icon_ai_cash_a";
                    }
                    break;
                case "jackpot_winner":
                    spec.CharacterKey = "chr_customer_gambler_01";
                    spec.BackdropKey = "cut_opening_night_tier1";
                    spec.IconKey = "icon_ai_event_trophy_a";
                    break;
                case "journalist_generic":
                    spec.CharacterKey = "chr_customer_undercover_01";
                    spec.BackdropKey = "bgd_tier1_room_renovated";
                    spec.IconKey = "icon_ai_event_eye_a";
                    break;
                case "kara_necmi":
                    spec.CharacterKey = "chr_kara_necmi_portrait_teasing";
                    spec.BackdropKey = "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_vipstar_a";
                    break;
                case "landlord_generic":
                    spec.CharacterKey = "chr_staff_manager_01";
                    spec.BackdropKey = "bgd_tier1_room_renovated";
                    spec.IconKey = "icon_ai_cash_a";
                    break;
                case "tefeci_riza":
                    spec.CharacterKey = "chr_tefeci_riza_portrait_cold";
                    spec.BackdropKey = "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_alarm_a";
                    break;
                case "crowd_generic":
                    spec.CharacterKey = "chr_customer_gambler_01";
                    spec.BackdropKey = "cut_opening_night_tier1";
                    spec.IconKey = "icon_ai_event_queue_a";
                    break;
                case "businessman_generic":
                    spec.CharacterKey = "chr_rival_c_portrait_suspicious";
                    spec.BackdropKey = "bgd_tier1_room_renovated";
                    spec.IconKey = "icon_ai_cash_a";
                    break;
                case "neighbor_generic":
                    spec.CharacterKey = "chr_customer_shopkeeper_01";
                    spec.BackdropKey = "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_queue_a";
                    break;
                case "hotel_manager_generic":
                    spec.CharacterKey = "chr_staff_manager_01";
                    spec.BackdropKey = "cut_opening_club_tier2";
                    spec.IconKey = "icon_ai_event_vipstar_a";
                    break;
                case "plainclothes_officer":
                    spec.CharacterKey = "chr_staff_doorkeeper_01";
                    spec.BackdropKey = "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_badge_a";
                    break;
                case "rival_boss_generic":
                    if (id.Contains("rigged") || id.Contains("rumor"))
                    {
                        spec.CharacterKey = "chr_rival_b_portrait_smug";
                        spec.BackdropKey = "bgd_street_corner";
                        spec.IconKey = "icon_ai_event_eye_a";
                    }
                    else if (id.Contains("poaching"))
                    {
                        spec.CharacterKey = "chr_rival_a_portrait_confident";
                        spec.BackdropKey = "cut_opening_club_tier2";
                        spec.IconKey = "icon_ai_event_alarm_a";
                    }
                    else
                    {
                        spec.CharacterKey = "chr_rival_a_portrait_irritated";
                        spec.BackdropKey = "cut_opening_club_tier2";
                        spec.IconKey = "icon_ai_event_alarm_a";
                    }
                    break;
                case "fence_seller_generic":
                    spec.CharacterKey = "chr_rival_b_portrait_smug";
                    spec.BackdropKey = "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_alarm_a";
                    break;
                case "tax_inspector":
                    spec.CharacterKey = "chr_staff_accountant_01";
                    spec.BackdropKey = "bgd_tier1_room_renovated";
                    spec.IconKey = "icon_ai_event_badge_a";
                    break;
                case "technician_generic":
                    spec.CharacterKey = "chr_staff_technician_01";
                    spec.BackdropKey = "bgd_tier2_room_worn";
                    spec.IconKey = "icon_ai_event_wrench_a";
                    break;
                case "tourist_guide":
                    spec.CharacterKey = "chr_customer_tourist_01";
                    spec.BackdropKey = "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_queue_a";
                    break;
            }

            // Portre bilinmiyorsa başlık/gövde anahtar kelimeleriyle eşle.
            if (string.IsNullOrEmpty(spec.CharacterKey))
            {
                if (text.Contains("raid") || text.Contains("police") || text.Contains("bribe"))
                {
                    spec.CharacterKey = "chr_commissioner_haydar_portrait_neutral";
                    spec.BackdropKey = "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_badge_a";
                }
                else if (text.Contains("bouncer") || text.Contains("fight") || text.Contains("security"))
                {
                    spec.CharacterKey = "chr_staff_security_01";
                    spec.BackdropKey = "bgd_street_corner";
                    spec.IconKey = "icon_ai_event_glove_a";
                }
                else if (text.Contains("cheat") || text.Contains("thief") || text.Contains("steal"))
                {
                    spec.CharacterKey = "chr_customer_cheat_01";
                    spec.BackdropKey = "bgd_tier1_room_renovated";
                    spec.IconKey = "icon_ai_event_eye_a";
                }
                else if (text.Contains("journal") || text.Contains("reporter") || text.Contains("press"))
                {
                    spec.CharacterKey = "chr_customer_undercover_01";
                    spec.BackdropKey = "bgd_tier1_room_renovated";
                    spec.IconKey = "icon_ai_event_eye_a";
                }
                else if (text.Contains("rival"))
                {
                    spec.CharacterKey = "chr_rival_a_portrait_confident";
                    spec.BackdropKey = "cut_opening_club_tier2";
                    spec.IconKey = "icon_ai_event_alarm_a";
                }
            }

            // Kategori yedeği (bilinmeyen portreli olaylar dahil).
            if (string.IsNullOrEmpty(spec.CharacterKey))
            {
                switch (category)
                {
                    case "staff":
                        spec.CharacterKey = "chr_staff_manager_01";
                        spec.BackdropKey = "bgd_tier1_room_renovated";
                        spec.IconKey = "icon_ai_cash_a";
                        break;
                    case "customer":
                        spec.CharacterKey = "chr_customer_gambler_01";
                        spec.BackdropKey = "bgd_tier1_room_renovated";
                        spec.IconKey = "icon_ai_event_queue_a";
                        break;
                    case "venue":
                        spec.CharacterKey = "chr_customer_shopkeeper_01";
                        spec.BackdropKey = "bgd_tier1_room_renovated";
                        spec.IconKey = "icon_ai_event_wrench_a";
                        break;
                    case "police":
                        spec.CharacterKey = "chr_commissioner_haydar_portrait_neutral";
                        spec.BackdropKey = "bgd_street_corner";
                        spec.IconKey = "icon_ai_event_badge_a";
                        break;
                    case "underworld":
                        spec.CharacterKey = "chr_rival_c_portrait_suspicious";
                        spec.BackdropKey = "bgd_street_corner";
                        spec.IconKey = "icon_ai_event_alarm_a";
                        break;
                    case "rival":
                        spec.CharacterKey = "chr_rival_a_portrait_confident";
                        spec.BackdropKey = "cut_opening_club_tier2";
                        spec.IconKey = "icon_ai_event_alarm_a";
                        break;
                    case "opportunity":
                        spec.CharacterKey = "chr_staff_performer_01";
                        spec.BackdropKey = "cut_opening_night_tier1";
                        spec.IconKey = "icon_ai_event_vipstar_a";
                        break;
                }
            }

            // Yangın/acil durum gibi özel olaylar (P9 öncesi mevcut ikonla).
            if (string.IsNullOrEmpty(spec.CharacterKey) && (text.Contains("fire") || text.Contains("burn")))
            {
                spec.IconKey = "icon_ai_flame_a";
                spec.BackdropKey = "bgd_tier1_room_ruined";
            }

            // Hiçbiri yoksa: nötr dedektif silueti + atmosferik yedek zemin.
            if (string.IsNullOrEmpty(spec.CharacterKey) && string.IsNullOrEmpty(spec.IconKey))
            {
                spec.BackdropKey = FallbackBackdropKey;
                spec.CharacterKey = PlaceholderKey;
                spec.IconKey = "icon_ai_event_alarm_a";
            }
            if (string.IsNullOrEmpty(spec.CharacterKey) && string.IsNullOrEmpty(spec.IconKey))
            {
                spec.IconKey = "icon_ai_event_alarm_a";
            }
            if (string.IsNullOrEmpty(spec.BackdropKey))
            {
                spec.BackdropKey = FallbackBackdropKey;
            }
            spec.CategoryLabel = CategoryLabel(category);
            return spec;
        }

        public static string CategoryLabel(string category)
        {
            string pretty = Prettify(category).ToUpperInvariant();
            return string.IsNullOrEmpty(pretty) ? "DECISION" : pretty + " DECISION";
        }

        public static string SpeakerDisplayLabel(ExtendedEventDefinitionData definition)
        {
            return (SpeakerLabel(definition) ?? "").ToUpperInvariant();
        }

        // --- Bileşen durumu ------------------------------------------------

        private GameSession _session;
        private EventManager _eventManager;
        private NightController _nightController;

        private bool _showRequested;
        private bool _outcomeShowing;
        private ExtendedEventDefinitionData _currentDefinition;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;
        private TextMeshProUGUI _speakerText;
        private TextMeshProUGUI _categoryText;
        private Transform _choicesRoot;
        private Image _illustrationGlow;
        private Image _bgImage;
        private Image _portraitImage;
        private Image _iconImage;
        private Image _haloImage;
        private Image _vignetteImage;
        private RectTransform _illustrationBackdrop;
        private Button _closeButton;
        private UiPopTween _tween;
        private readonly NarrativeModalChrome _chrome = new NarrativeModalChrome();
        // FIX-24 (BUG-R11-01): tek modal sahipliği Canvas başına ortak
        // NarrativeModalCoordinator'dadır. Karar kartı ve rapor aynı kuyruğu
        // paylaşır; açık modal kapanınca sıradaki aynı çağrı içinde açılır.
        private NarrativeModalCoordinator _coordinator;

        public List<DecisionArtSpriteEntry> artSprites = new List<DecisionArtSpriteEntry>();

        public bool IsShowing { get; private set; }
        public string CurrentEventId { get; private set; }
        public bool IsOutcomeShowing { get { return _outcomeShowing; } }

        // Teşhis/test için son uygulanan görsel anahtarları.
        public string LastBackdropKey { get; private set; }
        public string LastCharacterKey { get; private set; }
        public string LastIconKey { get; private set; }
        public bool LastUsedPlaceholder { get; private set; }

        public void Bind(GameSession session, EventManager eventManager, NightController nightController)
        {
            Unsubscribe();
            _session = session;
            _eventManager = eventManager;
            _nightController = nightController;
            EnsurePumpListener();
            EnsureModalRegistration();
            Subscribe();
        }

        private void Awake()
        {
            _titleText = UiLookup.FindText(transform, "CardPanel/TitleText");
            _bodyText = UiLookup.FindText(transform, "CardPanel/BodyText");
            _speakerText = UiLookup.FindText(transform, "CardPanel/SpeakerText");
            _choicesRoot = UiLookup.FindChild(transform, "CardPanel/ChoicesRoot");
            ApplyTypography();
            EnsureChrome();
            EnsurePumpListener();
            EnsureModalRegistration();
            if (!_showRequested) gameObject.SetActive(false);
        }

        private Transform CanvasScope()
        {
            return transform.parent != null ? transform.parent : transform;
        }

        private NarrativeModalCoordinator EnsureCoordinator()
        {
            if (_coordinator == null)
                _coordinator = NarrativeModalChrome.GetCoordinator(CanvasScope());
            return _coordinator;
        }

        private void EnsurePumpListener()
        {
            // Geriye uyum adı: artık ortak koordinatörü çözer (pompa gerekirse kurar).
            EnsureCoordinator();
        }

        private void EnsureModalRegistration()
        {
            NarrativeModalCoordinator coordinator = EnsureCoordinator();
            if (coordinator != null)
                NarrativeModalChrome.RegisterModalRoot(this, gameObject, ForceDeactivateFromCoordinator);
        }

        /// <summary>
        /// FIX-27: Koordinatör bu kartı başka bir modal lehine kuyruğa aldığında
        /// veya başka modal açılırken kartın kökü etkin kalmışsa sessizce kapatır;
        /// koordinatör çağrılarını (Release/Pump) tetiklemez.
        /// </summary>
        private void ForceDeactivateFromCoordinator()
        {
            _showRequested = false;
            _outcomeShowing = false;
            _currentDefinition = null;
            if (_chrome != null) _chrome.Restore();
            if (gameObject != null) gameObject.SetActive(false);
            IsShowing = false;
            CurrentEventId = "";
            if (_nightController != null) _nightController.ExitDecisionEvent();
        }

        /// <summary>Bekleyen karar isteği var mı? (teşhis/test)</summary>
        public int PendingDecisionCount
        {
            get { return _coordinator != null ? _coordinator.PendingCountFor(this) : 0; }
        }

        private bool BlockedByOtherModal()
        {
            return NarrativeModalChrome.IsAnyBlockingModalOpen(CanvasScope(), gameObject);
        }

        private void EnqueuePending(ExtendedEventDefinitionData definition)
        {
            if (definition == null) return;
            NarrativeModalCoordinator coordinator = EnsureCoordinator();
            if (coordinator == null) return;
            string id = definition.Id ?? "";
            coordinator.Enqueue(this, id, BlockedByOtherModal, delegate
            {
                ShowNow(definition);
                return IsShowing;
            });
        }

        private void ApplyTypography()
        {
            if (_titleText != null)
            {
                _titleText.fontSize = TitleFontSize;
                _titleText.fontSizeMax = TitleFontSize;
                _titleText.fontSizeMin = TitleFontSizeMin;
                _titleText.enableAutoSizing = true;
                _titleText.textWrappingMode = TextWrappingModes.Normal;
                _titleText.overflowMode = TextOverflowModes.Ellipsis;
                _titleText.color = UiTheme.Light100;
                _titleText.lineSpacing = 0f;
                _titleText.alignment = TextAlignmentOptions.TopLeft;
                UiFontRegistry.ApplyBold(_titleText);
            }
            if (_speakerText != null)
            {
                _speakerText.fontSize = SpeakerFontSize;
                _speakerText.fontSizeMax = SpeakerFontSize;
                _speakerText.fontSizeMin = SpeakerFontSizeMin;
                _speakerText.enableAutoSizing = true;
                _speakerText.color = UiTheme.Light100;
                _speakerText.alignment = TextAlignmentOptions.Center;
                _speakerText.verticalAlignment = VerticalAlignmentOptions.Middle;
                _speakerText.textWrappingMode = TextWrappingModes.NoWrap;
                _speakerText.overflowMode = TextOverflowModes.Ellipsis;
                UiFontRegistry.ApplyBold(_speakerText);
            }
            if (_bodyText != null)
            {
                _bodyText.fontSize = BodyFontSize;
                _bodyText.fontSizeMax = BodyFontSize;
                _bodyText.fontSizeMin = BodyFontSizeMin;
                _bodyText.enableAutoSizing = true;
                _bodyText.textWrappingMode = TextWrappingModes.Normal;
                _bodyText.overflowMode = TextOverflowModes.Ellipsis;
                _bodyText.color = UiTheme.ModalBodyText;
                _bodyText.lineSpacing = 4f;
                _bodyText.alignment = TextAlignmentOptions.TopLeft;
                UiFontRegistry.ApplyBody(_bodyText);
            }
            if (_categoryText != null)
            {
                _categoryText.fontSize = CategoryFontSize;
                _categoryText.fontSizeMax = CategoryFontSize;
                _categoryText.fontSizeMin = CategoryFontSizeMin;
                _categoryText.enableAutoSizing = true;
                _categoryText.color = UiTheme.Gold400;
                _categoryText.characterSpacing = 2.5f;
                _categoryText.alignment = TextAlignmentOptions.Center;
                _categoryText.verticalAlignment = VerticalAlignmentOptions.Middle;
                _categoryText.textWrappingMode = TextWrappingModes.NoWrap;
                _categoryText.overflowMode = TextOverflowModes.Ellipsis;
                _categoryText.raycastTarget = false;
                UiFontRegistry.ApplyBold(_categoryText);
            }
        }

        private void OnEnable()
        {
            // Hide() pasiflesince abonelik korunur: Continue sonrasi
            // ShowNextQueuedDecision'in DecisionRequested'i bu karta
            // ulasabilmeli (OnDisable'da aboneligi koparmak ikinci karti oldurur).
            Subscribe();
        }

        private void OnDestroy()
        {
            NarrativeModalChrome.UnregisterModalRoot(this);
            if (_coordinator != null) _coordinator.Abandon(this);
            _coordinator = null;
            if (_chrome != null) _chrome.Restore();
        }

        private void Subscribe()
        {
            if (_eventManager == null) return;
            _eventManager.DecisionRequested -= OnDecisionRequested;
            _eventManager.DecisionRequested += OnDecisionRequested;
            _eventManager.ResolutionApplied -= OnResolutionApplied;
            _eventManager.ResolutionApplied += OnResolutionApplied;
        }

        private void Unsubscribe()
        {
            if (_eventManager == null) return;
            _eventManager.DecisionRequested -= OnDecisionRequested;
            _eventManager.ResolutionApplied -= OnResolutionApplied;
        }

        public void Show(ExtendedEventDefinitionData definition)
        {
            if (definition == null) return;
            NarrativeModalCoordinator coordinator = EnsureCoordinator();
            EnsureModalRegistration();
            // Kart zaten açıkken gelen yeni karar hemen açılmaz; kuyruğa alınır.
            if (IsShowing)
            {
                EnqueuePending(definition);
                return;
            }
            // FIX-27: Her Show çağrısı senkron kayıt + kuyruk üzerinden gider;
            // koordinatör daima vardır (süreç geneli tek örnek). Rapor ya da
            // başka modal açıksa istek kuyruğa girer ve kart inactive kalır.
            coordinator.RequestShow(this, definition.Id ?? "", BlockedByOtherModal, delegate
            {
                ShowNow(definition);
                return IsShowing;
            });
        }

        private void ShowNow(ExtendedEventDefinitionData definition)
        {
            if (definition == null) return;
            // Inaktif kurulan panelde Awake ilk aktivasyonda calisir; once
            // aktive edip alanlari doldurt, sonra metinleri yaz.
            _showRequested = true;
            _outcomeShowing = false;
            _currentDefinition = definition;
            CurrentEventId = definition.Id ?? "";
            // FIX-24: IsShowing aynı çağrıda, ilk kare çizilmeden önce işaretlenir;
            // aynı karede gelen rapor isteği kartı açık görür ve kuyruğa girer.
            IsShowing = true;
            gameObject.SetActive(true);
            EnsureChrome();
            EnsureModalRegistration();
            UiLookup.SetText(_titleText, definition.TitleEn ?? "");
            UiLookup.SetText(_bodyText, definition.BodyEn ?? "");
            UiLookup.SetText(_speakerText, SpeakerDisplayLabel(definition));
            ApplyIllustration(definition);
            UiLookup.ClearChildren(_choicesRoot);
            BuildChoiceButtons(definition);
            // FIX-12: arka plan (PLAN paneli, BUILD MODE, DONE, HUD) kart acikken
            // gizlenir; mevcut anlati modali yonetimiyle (NarrativeModalChrome)
            // ayni dil. Kart kapaninca onceki gorunurlukler geri gelir.
            _chrome.Apply(gameObject);
            NarrativeModalChrome.PresentActiveModal(this, gameObject);
            // 150 ms fade-in (mevcut UiPopTween).
            if (_tween == null) _tween = UiPopTween.Ensure(gameObject);
            if (_tween != null) _tween.PlayPanelIntro(FadeInSeconds, true);
            if (_nightController != null) _nightController.TryEnterDecisionEvent();
            // A11Y18-01: karar kartı ilk odak + odak tuzağı + Esc ile kapatma.
            FocusNavigator.OpenPanel(this, gameObject, null, delegate { Dismiss(); });
        }

        public void Hide()
        {
            FocusNavigator.CloseScope(this);
            _showRequested = false;
            _outcomeShowing = false;
            _currentDefinition = null;
            if (_chrome != null) _chrome.Restore();
            gameObject.SetActive(false);
            IsShowing = false;
            CurrentEventId = "";
            if (_nightController != null) _nightController.ExitDecisionEvent();
            // FIX-24: bu kart kapandı; koordinatör kuyruğundaki rapor (varsa)
            // aynı çağrı içinde, aynı karede açılır. Kuyruk tek sahiplidir;
            // dinleyici sırasına veya Update zamanlamasına bağlı değildir.
            if (_coordinator != null)
            {
                if (_coordinator.IsActive(this)) _coordinator.Release(this);
                else _coordinator.Pump();
            }
        }

        /// <summary>Kapat X: outcome açıkken devam eder; karar aşamasında olayı
        /// sonuçsuz kapatır ve geceyi kaldığı yerden sürdürür.</summary>
        public void Dismiss()
        {
            if (!IsShowing) return;
            AudioManager.Click();
            bool wasOutcome = _outcomeShowing;
            if (!wasOutcome && _session != null && _session.State != null)
            {
                if (string.Equals(_session.State.PendingDecisionEventId, CurrentEventId ?? ""))
                {
                    _session.State.PendingDecisionEventId = "";
                    _session.State.PendingDecisionEventInstanceId = "";
                }
            }
            Hide();
            if (_eventManager != null) _eventManager.ShowNextQueuedDecision();
            if (_session != null) _session.RaiseStateChanged();
        }

        private void OnCloseClicked()
        {
            Dismiss();
        }

        private void BuildChoiceButtons(ExtendedEventDefinitionData definition)
        {
            if (definition.Choices == null || _choicesRoot == null) return;
            GameState state = _session != null ? _session.State : null;
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            int count = 0;
            for (int i = 0; i < definition.Choices.Count; i++)
            {
                if (definition.Choices[i] != null) count++;
            }
            // FIX-12: satır yüksekliği tek kaynaktan; 1..5 seçenek 318 px alana sığar.
            float rowHeight = ChoiceRowHeight(count);
            for (int i = 0; i < definition.Choices.Count; i++)
            {
                ExtendedEventChoiceData choice = definition.Choices[i];
                if (choice == null) continue;
                bool usable = DecisionEffectPreview.CanUse(choice, state, catalog);
                string reason = usable ? ""
                    : DecisionEffectPreview.DescribeUnmetRequirement(choice, state, catalog);
                string previewRich = usable
                    ? DecisionEffectPreview.FormatRichLine(choice.Effects)
                    : "<color=#FF8C73>" + reason + "</color>";
                List<DecisionEffectPreviewEntry> effects = usable
                    ? DecisionEffectPreview.BuildEntries(choice.Effects)
                    : null;
                string choiceId = choice.Id;
                CreateChoiceButton(choice.LabelEn ?? "", previewRich, usable, delegate
                {
                    AudioManager.Click();
                    // Cozum ResolutionApplied ile outcome ekranina gecer;
                    // basarisizlikta (kosul yarisi) kart secenekleriyle kalir.
                    if (_eventManager != null) _eventManager.ResolvePendingDecision(choiceId);
                    if (_session != null) _session.RaiseStateChanged();
                }, rowHeight, effects, usable ? "" : reason);
            }
        }

        private Button CreateChoiceButton(string label, string previewRich, bool usable, UnityAction onClick,
            float height = 68f, List<DecisionEffectPreviewEntry> effects = null, string reasonText = null)
        {
            var row = new GameObject("ChoiceButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            row.transform.SetParent(_choicesRoot, false);
            var element = row.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            element.flexibleHeight = 0f;
            var rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.sizeDelta = new Vector2(0f, height);
            var image = row.GetComponent<Image>();
            // ART18-09: seçenek satırı düz kadife lacivert yüzey + altın çerçeve;
            // kâğıt dokusu ve köşe süsleri yalnız arka plan katmanında kalır.
            UiRoundedStyle.ApplySurface(image, usable ? UiTheme.Navy700 : UiTheme.Navy900);
            // R-14: lacivert secenek satiri ince altin cerceveli.
            var outline = row.AddComponent<Outline>();
            outline.effectColor = usable
                ? UiTheme.WithAlpha(UiTheme.GoldBorder, 0.72f)
                : UiTheme.WithAlpha(UiTheme.Light400, 0.30f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            // FIX-12: sol altin aksan cizgisi (pasifte soluk).
            var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(row.transform, false);
            var accentRect = accent.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0f);
            accentRect.anchorMax = new Vector2(0f, 1f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.offsetMin = new Vector2(0f, 8f);
            accentRect.offsetMax = new Vector2(3f, -8f);
            var accentImage = accent.GetComponent<Image>();
            accentImage.color = usable ? UiTheme.Gold400 : UiTheme.WithAlpha(UiTheme.Light400, 0.30f);
            accentImage.raycastTarget = false;

            var button = row.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.22f, 1.22f, 1.26f, 1f), // #2C3949 → #38495C hover
                pressedColor = new Color(0.88f, 0.88f, 0.92f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.78f, 0.78f, 0.82f, 1f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            button.interactable = usable;
            if (onClick != null) button.onClick.AddListener(onClick);

            // INT-MODALS (P12-24): etki ikonları (para/itibar/ısı/güven/risk/komiser).
            // En az bir ikon sprite'ı çözülürse ikonlu satır kurulur; yoksa eski
            // zengin metin önizlemesi birebir çalışır (fallback).
            bool hasReason = !string.IsNullOrEmpty(reasonText);
            bool useIconPreview = CanRenderEffectIcons(effects, hasReason);
            bool hasPreview = useIconPreview || !string.IsNullOrEmpty(previewRich);
            var labelObj = new GameObject("Label", typeof(RectTransform));
            labelObj.transform.SetParent(row.transform, false);
            var labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.offsetMin = new Vector2(20f, hasPreview ? 24f : 2f);
            labelRect.offsetMax = new Vector2(-16f, hasPreview ? -4f : -2f);
            var labelText = labelObj.AddComponent<TextMeshProUGUI>();
            labelText.text = label ?? "";
            labelText.alignment = TextAlignmentOptions.Left;
            labelText.verticalAlignment = VerticalAlignmentOptions.Middle;
            labelText.fontSize = ChoiceTitleFontSize;
            labelText.fontSizeMax = ChoiceTitleFontSize;
            labelText.fontSizeMin = ChoiceTitleFontSizeMin;
            labelText.enableAutoSizing = true;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.overflowMode = TextOverflowModes.Ellipsis;
            labelText.color = usable ? UiTheme.Light100 : UiTheme.ModalMuted;
            labelText.raycastTarget = false;
            UiFontRegistry.ApplyBold(labelText);

            if (useIconPreview)
            {
                BuildEffectPreviewRow(row.transform, hasReason ? null : effects, hasReason ? reasonText : "");
            }
            else if (hasPreview)
            {
                var previewObj = new GameObject("Preview", typeof(RectTransform));
                previewObj.transform.SetParent(row.transform, false);
                var previewRect = previewObj.GetComponent<RectTransform>();
                previewRect.anchorMin = new Vector2(0f, 0f);
                previewRect.anchorMax = new Vector2(1f, 0f);
                previewRect.pivot = new Vector2(0.5f, 0f);
                previewRect.anchoredPosition = new Vector2(0f, 4f);
                previewRect.sizeDelta = new Vector2(-36f, 22f);
                var previewText = previewObj.AddComponent<TextMeshProUGUI>();
                previewText.text = previewRich;
                previewText.alignment = TextAlignmentOptions.Left;
                previewText.verticalAlignment = VerticalAlignmentOptions.Middle;
                previewText.fontSize = ChoiceEffectFontSize;
                previewText.fontSizeMax = ChoiceEffectFontSize;
                previewText.fontSizeMin = ChoiceEffectFontSizeMin;
                previewText.enableAutoSizing = true;
                previewText.textWrappingMode = TextWrappingModes.NoWrap;
                previewText.overflowMode = TextOverflowModes.Ellipsis;
                previewText.raycastTarget = false;
                UiFontRegistry.ApplySemiBold(previewText);
            }
            return button;
        }

        private bool CanRenderEffectIcons(List<DecisionEffectPreviewEntry> effects, bool hasReason)
        {
            if (hasReason) return ResolveArtSprite(EffectRiskKey) != null;
            if (effects == null) return false;
            for (int i = 0; i < effects.Count; i++)
            {
                DecisionEffectPreviewEntry entry = effects[i];
                if (entry == null) continue;
                if (ResolveArtSprite(EffectIconKeyFor(entry.Resource)) != null) return true;
            }
            return false;
        }

        private void BuildEffectPreviewRow(Transform row, List<DecisionEffectPreviewEntry> effects, string reasonText)
        {
            var previewObj = new GameObject("Preview", typeof(RectTransform));
            previewObj.transform.SetParent(row, false);
            var previewRect = previewObj.GetComponent<RectTransform>();
            previewRect.anchorMin = new Vector2(0f, 0f);
            previewRect.anchorMax = new Vector2(1f, 0f);
            previewRect.pivot = new Vector2(0.5f, 0f);
            previewRect.anchoredPosition = new Vector2(0f, 4f);
            previewRect.sizeDelta = new Vector2(-36f, 22f);
            float maxWidth = Mathf.Max(200f, PanelWidth - ContentLeft - ContentRightGap - 36f);
            if (!string.IsNullOrEmpty(reasonText))
            {
                Color danger = new Color32(0xff, 0x8a, 0x7a, 0xFF);
                Sprite riskSprite = ResolveArtSprite(EffectRiskKey);
                AddEffectEntry(previewRect, "Reason", riskSprite, reasonText, 0f, danger);
            }
            else if (effects != null)
            {
                float cursor = 0f;
                int shown = 0;
                for (int i = 0; i < effects.Count; i++)
                {
                    DecisionEffectPreviewEntry entry = effects[i];
                    if (entry == null) continue;
                    string text = EffectEntryText(entry);
                    if (string.IsNullOrEmpty(text)) continue;
                    Sprite icon = ResolveArtSprite(EffectIconKeyFor(entry.Resource));
                    float textWidth = UiGameCards.ChipTextWidth(text, ChoiceEffectFontSize);
                    float entryWidth = (icon != null ? EffectIconSize + EffectIconGap : 0f) + textWidth;
                    if (shown > 0 && cursor + entryWidth > maxWidth) break;
                    cursor = AddEffectEntry(previewRect, "Effect" + i, icon, text, cursor, EffectEntryColor(entry));
                    cursor += EffectEntryGap;
                    shown++;
                }
            }
        }

        private float AddEffectEntry(Transform parent, string name, Sprite icon, string text, float x, Color color)
        {
            float textWidth = UiGameCards.ChipTextWidth(text, ChoiceEffectFontSize);
            float textX = x;
            if (icon != null)
            {
                var iconObj = new GameObject(name + "Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(parent, false);
                var iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0f, 1f);
                iconRect.anchorMax = new Vector2(0f, 1f);
                iconRect.pivot = new Vector2(0f, 1f);
                iconRect.anchoredPosition = new Vector2(x, -(22f - EffectIconSize) * 0.5f);
                iconRect.sizeDelta = new Vector2(EffectIconSize, EffectIconSize);
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = icon;
                iconImage.color = Color.white;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                textX = x + EffectIconSize + EffectIconGap;
            }
            var textObj = new GameObject(name + "Text", typeof(RectTransform));
            textObj.transform.SetParent(parent, false);
            var rect = textObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(textX, 0f);
            rect.sizeDelta = new Vector2(textWidth, 22f);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.fontSize = ChoiceEffectFontSize;
            tmp.fontSizeMax = ChoiceEffectFontSize;
            tmp.fontSizeMin = ChoiceEffectFontSizeMin;
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = color;
            tmp.raycastTarget = false;
            UiFontRegistry.ApplySemiBold(tmp);
            return x + (icon != null ? EffectIconSize + EffectIconGap : 0f) + textWidth;
        }

        private void ShowOutcome(EventsResolutionResult result)
        {
            // FIX-27: Outcome yalnız bu kart koordinatörde aktif sahipken açılır;
            // başka bir modal (rapor vb.) açıkken karta üstte çizilme yolu yoktur.
            if (_coordinator != null && !_coordinator.IsActive(this)) return;
            _outcomeShowing = true;
            string outcome = result != null ? (result.OutcomeTextEn ?? "") : "";
            if (string.IsNullOrEmpty(outcome) && _currentDefinition != null && result != null)
            {
                ExtendedEventChoiceData choice = EventsLifecycle.FindChoice(_currentDefinition, result.ChoiceId);
                if (choice != null) outcome = choice.OutcomeTextEn ?? "";
            }
            UiLookup.SetText(_bodyText, outcome);
            UiLookup.ClearChildren(_choicesRoot);
            CreateChoiceButton("CONTINUE", "", true, delegate
            {
                AudioManager.Click();
                Hide();
                if (_eventManager != null) _eventManager.ShowNextQueuedDecision();
                if (_session != null) _session.RaiseStateChanged();
            }, 56f);
            gameObject.SetActive(true);
            IsShowing = true;
        }

        private void OnDecisionRequested(ExtendedEventDefinitionData definition)
        {
            Show(definition);
        }

        private void OnResolutionApplied(EventsResolutionResult result)
        {
            // Yalniz kendi kartinin secim cozumu outcome ekranina gecer;
            // anlik olay cozümleri kartı kapatmaz (gece zaten durmuştur).
            if (result == null || result.Kind != EventsResolutionKind.Choice) return;
            if (!IsShowing || _outcomeShowing) return;
            if (!string.Equals(result.EventId ?? "", CurrentEventId ?? "")) return;
            ShowOutcome(result);
            if (_session != null) _session.RaiseStateChanged();
        }

        // --- İllüstrasyon ----------------------------------------------------

        private void ApplyIllustration(ExtendedEventDefinitionData definition)
        {
            EnsureChrome();
            DecisionArtSpec spec = ResolveArtSpec(definition);
            LastBackdropKey = spec.BackdropKey;
            LastCharacterKey = spec.CharacterKey;
            LastIconKey = spec.IconKey;
            LastUsedPlaceholder = false;

            Sprite backdrop = ResolveArtSprite(spec.BackdropKey);
            if (backdrop == null) backdrop = ResolveArtSprite(FallbackBackdropKey);
            if (backdrop == null) backdrop = ResolveEventCardSprite(definition, true);
            if (backdrop == null) backdrop = ResolveArtSprite("bgd_street_corner");

            Sprite character = ResolveArtSprite(spec.CharacterKey);
            if (character == null) character = ResolveEventCardSprite(definition, true);

            Sprite icon = null;
            if (character == null)
            {
                icon = ResolveEventCardSprite(definition, false);
                if (icon == null) icon = ResolveArtSprite(spec.IconKey);
            }
            bool placeholder = false;
            if (character == null && icon == null)
            {
                character = ResolveArtSprite(PlaceholderKey);
                placeholder = character != null;
            }
            LastUsedPlaceholder = placeholder;

            if (_bgImage != null)
            {
                _bgImage.sprite = backdrop;
                _bgImage.enabled = backdrop != null;
                _bgImage.color = Color.white;
                ApplyCover(_bgImage);
            }
            if (_illustrationGlow != null)
            {
                Sprite glow = ResolveArtSprite(GlowKey);
                _illustrationGlow.sprite = glow;
                _illustrationGlow.enabled = glow != null;
                _illustrationGlow.color = glow != null ? Color.white : new Color(0f, 0f, 0f, 0f);
            }
            if (_haloImage != null)
            {
                Sprite halo = ResolveArtSprite("ui_glow_radial_a");
                _haloImage.sprite = halo;
                _haloImage.enabled = halo != null && (character != null || icon != null);
                _haloImage.color = UiTheme.WithAlpha(UiTheme.Gold400, 0.34f);
            }
            if (_portraitImage != null)
            {
                _portraitImage.sprite = character;
                _portraitImage.enabled = character != null;
                _portraitImage.color = character != null ? Color.white : UiTheme.Navy700;
                _portraitImage.preserveAspect = true;
                ConfigurePortraitRect(character);
                _portraitImage.gameObject.SetActive(character != null);
            }
            if (_iconImage != null)
            {
                _iconImage.sprite = icon;
                _iconImage.enabled = icon != null;
                _iconImage.color = Color.white;
                _iconImage.preserveAspect = true;
                _iconImage.gameObject.SetActive(icon != null);
            }
            if (_vignetteImage != null)
            {
                Sprite vignette = ResolveArtSprite(VignetteKey);
                _vignetteImage.sprite = vignette;
                _vignetteImage.enabled = vignette != null;
                _vignetteImage.color = Color.white;
            }
            if (_categoryText != null)
            {
                UiLookup.SetText(_categoryText, spec.CategoryLabel);
            }
        }

        /// <summary>Portre (göğüs plan, tuvali doldurur) 344x456; tam boy chibi
        /// katmanları tuvalde dar durduğu için 430x570 ölçeklenip alt kenara oturtulur.</summary>
        private void ConfigurePortraitRect(Sprite character)
        {
            if (_portraitImage == null) return;
            string name = character != null ? (character.name ?? "") : "";
            bool bust = name.IndexOf("portrait", StringComparison.OrdinalIgnoreCase) >= 0
                || name.StartsWith("dec_placeholder", StringComparison.OrdinalIgnoreCase);
            RectTransform rect = _portraitImage.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            if (bust || string.IsNullOrEmpty(name))
            {
                rect.anchoredPosition = new Vector2(0f, 2f);
                rect.sizeDelta = new Vector2(PortraitWidth - 16f, PortraitHeight - 24f);
            }
            else
            {
                rect.anchoredPosition = new Vector2(0f, -56f);
                rect.sizeDelta = new Vector2(430f, 570f);
            }
            _portraitImage.preserveAspect = true;
        }

        private Sprite ResolveArtSprite(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            string normalized = key.ToLowerInvariant();
            if (artSprites != null)
            {
                for (int i = 0; i < artSprites.Count; i++)
                {
                    DecisionArtSpriteEntry entry = artSprites[i];
                    if (entry == null || entry.sprite == null || string.IsNullOrEmpty(entry.key)) continue;
                    if (string.Equals(entry.key.ToLowerInvariant(), normalized, StringComparison.Ordinal))
                    {
                        return entry.sprite;
                    }
                }
            }
            // Eski prefab (yeniden kurulmadan once) icin Resources yedegi.
            Sprite resource = Resources.Load<Sprite>("DecisionArt/" + normalized);
            return resource;
        }

        private Sprite ResolveEventCardSprite(ExtendedEventDefinitionData definition, bool portrait)
        {
            if (_eventManager == null || _eventManager.EventCards == null || definition == null) return null;
            var cards = _eventManager.EventCards;
            for (int i = 0; i < cards.Count; i++)
            {
                EventCard card = cards[i];
                if (card == null || card.Id != definition.Id) continue;
                if (portrait && card.PortraitSprite != null) return card.PortraitSprite;
                if (!portrait && card.IconSprite != null) return card.IconSprite;
            }
            if (portrait)
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    EventCard card = cards[i];
                    if (card == null) continue;
                    if (!string.IsNullOrEmpty(definition.PortraitId) && card.PortraitId == definition.PortraitId
                        && card.PortraitSprite != null)
                    {
                        return card.PortraitSprite;
                    }
                }
            }
            for (int i = 0; i < cards.Count; i++)
            {
                EventCard card = cards[i];
                if (card == null) continue;
                if (!string.IsNullOrEmpty(definition.IconId) && card.IconId == definition.IconId && card.IconSprite != null)
                {
                    return card.IconSprite;
                }
            }
            return null;
        }

        private void ApplyCover(Image image)
        {
            if (image == null || image.sprite == null) return;
            Rect containerRect = _illustrationBackdrop != null ? _illustrationBackdrop.rect : new Rect(0f, 0f, 0f, 0f);
            float cw = containerRect.width > 1f ? containerRect.width : PortraitWidth - 8f;
            float ch = containerRect.height > 1f ? containerRect.height : PortraitHeight - 8f;
            Rect sr = image.sprite.rect;
            float aspect = sr.height > 0f ? sr.width / sr.height : 16f / 9f;
            if (aspect <= 0.01f) aspect = 16f / 9f;
            float w, h;
            if (cw / ch > aspect)
            {
                w = cw;
                h = cw / aspect;
            }
            else
            {
                h = ch;
                w = ch * aspect;
            }
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(w, h);
            image.preserveAspect = false;
        }

        // --- Yerleşik/eksik düğümleri güvenceye alma (eski prefab uyumu) -----

        private void EnsureChrome()
        {
            Transform cardPanel = UiLookup.FindChild(transform, "CardPanel");
            if (cardPanel == null) return;

            RectTransform panelRect = cardPanel as RectTransform;
            if (panelRect != null)
            {
                panelRect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
                panelRect.anchoredPosition = Vector2.zero;
            }

            Transform tab = cardPanel.Find("SpeakerTab");
            if (tab != null)
            {
                RectTransform tabRect = tab as RectTransform;
                if (tabRect != null)
                {
                    tabRect.anchorMin = new Vector2(0.5f, 1f);
                    tabRect.anchorMax = new Vector2(0.5f, 1f);
                    tabRect.pivot = new Vector2(0.5f, 0.5f);
                    tabRect.anchoredPosition = new Vector2(0f, -2f);
                    tabRect.sizeDelta = new Vector2(SpeakerTabWidth, SpeakerTabHeight);
                }
            }

            if (_titleText != null)
            {
                Rect titleRect = TitleRect();
                Rect panel = PanelRect();
                RectTransform r = _titleText.rectTransform;
                SetTopLeft(r, titleRect.x - panel.x, titleRect.y - panel.y, titleRect.width, titleRect.height);
            }
            if (_bodyText != null)
            {
                Rect bodyRect = BodyRect();
                Rect panel = PanelRect();
                RectTransform r = _bodyText.rectTransform;
                SetTopLeft(r, bodyRect.x - panel.x, bodyRect.y - panel.y, bodyRect.width, bodyRect.height);
            }
            if (_choicesRoot != null)
            {
                RectTransform cr = _choicesRoot as RectTransform;
                if (cr != null)
                {
                    cr.anchorMin = new Vector2(0f, 1f);
                    cr.anchorMax = new Vector2(1f, 1f);
                    cr.pivot = new Vector2(0.5f, 1f);
                    cr.offsetMin = new Vector2(ContentLeft, -ChoicesBottom);
                    cr.offsetMax = new Vector2(-ContentRightGap, -ChoicesTop);
                }
                VerticalLayoutGroup layout = _choicesRoot.GetComponent<VerticalLayoutGroup>();
                if (layout != null)
                {
                    layout.spacing = ChoiceSpacing;
                    layout.childAlignment = TextAnchor.MiddleLeft;
                    layout.childControlHeight = false;
                    layout.childControlWidth = true;
                    layout.childForceExpandHeight = false;
                    layout.childForceExpandWidth = true;
                }
            }

            EnsureDividers(cardPanel);
            EnsureCategoryPlate(cardPanel);
            EnsureIllustrationNodes(cardPanel);
            EnsureCloseButton(cardPanel);
        }

        private void EnsureDividers(Transform cardPanel)
        {
            EnsureDivider(cardPanel, "TitleDivider", DividerOneTop);
            EnsureDivider(cardPanel, "BodyDivider", DividerTwoTop);
        }

        private static void EnsureDivider(Transform cardPanel, string name, float top)
        {
            Transform existing = cardPanel.Find(name);
            Image image;
            if (existing == null)
            {
                image = CreateImage(cardPanel, name);
            }
            else
            {
                image = existing.GetComponent<Image>();
                if (image == null) image = existing.gameObject.AddComponent<Image>();
            }
            image.color = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.62f);
            image.raycastTarget = false;
            if (image.sprite != null) image.sprite = null;
            SetTopLeft(image.rectTransform, ContentLeft, top,
                PanelWidth - ContentLeft - ContentRightGap, DividerHeight);
        }

        private void EnsureCategoryPlate(Transform cardPanel)
        {
            Transform plate = cardPanel.Find("CategoryPlate");
            Image plateImage;
            if (plate == null)
            {
                plateImage = CreateImage(cardPanel, "CategoryPlate");
                plateImage.color = UiTheme.Navy900;
                var outline = plateImage.gameObject.AddComponent<Outline>();
                outline.effectColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.55f);
                outline.effectDistance = new Vector2(1.2f, -1.2f);
                plate = plateImage.transform;
            }
            else
            {
                plateImage = plate.GetComponent<Image>();
                if (plateImage == null) plateImage = plate.gameObject.AddComponent<Image>();
                plateImage.color = UiTheme.Navy900;
            }
            Rect plateRect = CategoryPlateRect();
            Rect panel = PanelRect();
            SetTopLeft(plate as RectTransform, plateRect.x - panel.x, plateRect.y - panel.y,
                plateRect.width, plateRect.height);
            Transform textT = plate.Find("CategoryText");
            if (textT == null)
            {
                var textObj = new GameObject("CategoryText", typeof(RectTransform));
                textObj.transform.SetParent(plate, false);
                _categoryText = textObj.AddComponent<TextMeshProUGUI>();
                StretchInset(textObj.GetComponent<RectTransform>(), 8f, 0f, 8f, 0f);
            }
            else
            {
                _categoryText = textT.GetComponent<TextMeshProUGUI>();
            }
            if (_categoryText != null)
            {
                _categoryText.fontSize = CategoryFontSize;
                _categoryText.fontSizeMax = CategoryFontSize;
                _categoryText.fontSizeMin = CategoryFontSizeMin;
                _categoryText.enableAutoSizing = true;
                _categoryText.color = UiTheme.Gold400;
                _categoryText.characterSpacing = 2.5f;
                _categoryText.alignment = TextAlignmentOptions.Center;
                _categoryText.verticalAlignment = VerticalAlignmentOptions.Middle;
                _categoryText.textWrappingMode = TextWrappingModes.NoWrap;
                _categoryText.overflowMode = TextOverflowModes.Ellipsis;
                _categoryText.raycastTarget = false;
                UiFontRegistry.ApplyBold(_categoryText);
            }
        }

        private void EnsureIllustrationNodes(Transform cardPanel)
        {
            Transform frame = cardPanel.Find("PortraitFrame");
            if (frame == null)
            {
                Image frameImg = CreateImage(cardPanel, "PortraitFrame");
                frameImg.color = UiTheme.GoldBorder;
                frame = frameImg.transform;
            }
            SetTopLeft(frame as RectTransform, PortraitLeft, PortraitTop, PortraitWidth, PortraitHeight);
            Image frameImage = frame.GetComponent<Image>();
            if (frameImage != null)
            {
                frameImage.raycastTarget = false;
                if (frameImage.sprite == null && frameImage.color.a < 0.5f) frameImage.color = UiTheme.GoldBorder;
            }

            Transform glow = cardPanel.Find("IllustrationGlow");
            if (glow == null)
            {
                Image glowImg = CreateImage(cardPanel, "IllustrationGlow");
                glow = glowImg.transform;
                glow.SetSiblingIndex(frame.GetSiblingIndex());
            }
            _illustrationGlow = glow.GetComponent<Image>();
            if (_illustrationGlow == null) _illustrationGlow = glow.gameObject.AddComponent<Image>();
            _illustrationGlow.raycastTarget = false;
            _illustrationGlow.preserveAspect = false;
            SetTopLeft(glow as RectTransform, PortraitLeft - 18f, PortraitTop - 18f,
                PortraitWidth + 36f, PortraitHeight + 36f);

            Transform backdrop = frame.Find("PortraitBackdrop");
            if (backdrop == null)
            {
                Image b = CreateImage(frame, "PortraitBackdrop");
                b.color = UiTheme.Navy900;
                backdrop = b.transform;
            }
            Image backdropImage = backdrop.GetComponent<Image>();
            if (backdropImage == null)
            {
                backdropImage = backdrop.gameObject.AddComponent<Image>();
                backdropImage.color = UiTheme.Navy900;
            }
            backdropImage.raycastTarget = false;
            _illustrationBackdrop = backdrop as RectTransform;
            if (_illustrationBackdrop != null) StretchInset(_illustrationBackdrop, 4f, 4f, 4f, 4f);
            if (backdrop.GetComponent<RectMask2D>() == null) backdrop.gameObject.AddComponent<RectMask2D>();

            _bgImage = EnsureChildImage(backdrop, "IllustrationBG");
            _haloImage = EnsureChildImage(backdrop, "IllustrationHalo");
            _portraitImage = EnsureChildImage(backdrop, "PortraitImage");
            _iconImage = EnsureChildImage(backdrop, "IllustrationIcon");
            _vignetteImage = EnsureChildImage(backdrop, "IllustrationVignette");
            _bgImage.transform.SetSiblingIndex(0);
            _haloImage.transform.SetSiblingIndex(1);
            _portraitImage.transform.SetSiblingIndex(2);
            _iconImage.transform.SetSiblingIndex(3);
            _vignetteImage.transform.SetSiblingIndex(4);

            // Arka plan: kapsayacak şekilde büyük, RectMask2D ile kırpılır.
            RectTransform bgRect = _bgImage.rectTransform;
            bgRect.anchorMin = new Vector2(0.5f, 0.5f);
            bgRect.anchorMax = new Vector2(0.5f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(PortraitHeight * 16f / 9f, PortraitHeight);
            _bgImage.preserveAspect = false;
            _bgImage.raycastTarget = false;

            // Altın hale (karakterin arkasında).
            RectTransform haloRect = _haloImage.rectTransform;
            haloRect.anchorMin = new Vector2(0.5f, 0.5f);
            haloRect.anchorMax = new Vector2(0.5f, 0.5f);
            haloRect.pivot = new Vector2(0.5f, 0.5f);
            haloRect.anchoredPosition = new Vector2(0f, 24f);
            haloRect.sizeDelta = new Vector2(300f, 300f);
            _haloImage.preserveAspect = true;
            _haloImage.raycastTarget = false;

            // Karakter portresi/katmanı: alt kenara hizalı, 3:4 oran.
            RectTransform portraitRect = _portraitImage.rectTransform;
            portraitRect.anchorMin = new Vector2(0.5f, 0f);
            portraitRect.anchorMax = new Vector2(0.5f, 0f);
            portraitRect.pivot = new Vector2(0.5f, 0f);
            portraitRect.anchoredPosition = new Vector2(0f, 0f);
            portraitRect.sizeDelta = new Vector2(PortraitWidth - 16f, PortraitHeight - 24f);
            _portraitImage.preserveAspect = true;
            _portraitImage.raycastTarget = false;

            // Olay ikonu (karakter yoksa).
            RectTransform iconRect = _iconImage.rectTransform;
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(0f, 10f);
            iconRect.sizeDelta = new Vector2(200f, 200f);
            _iconImage.preserveAspect = true;
            _iconImage.raycastTarget = false;
            _iconImage.enabled = false;
            _iconImage.gameObject.SetActive(false);

            // İnce altın vinyet kaplaması.
            if (_vignetteImage != null)
            {
                StretchInset(_vignetteImage.rectTransform, 0f, 0f, 0f, 0f);
                _vignetteImage.preserveAspect = false;
                _vignetteImage.raycastTarget = false;
            }

            // Eski prefab'daki tek harflik monogram yedeğini kapat.
            Transform oldFallback = backdrop.Find("FallbackText");
            if (oldFallback != null) oldFallback.gameObject.SetActive(false);
            Transform nestedFallback = UiLookup.FindChild(backdrop, "PortraitImage/FallbackText");
            if (nestedFallback != null) nestedFallback.gameObject.SetActive(false);
        }

        private void EnsureCloseButton(Transform cardPanel)
        {
            Transform close = cardPanel.Find("CloseButton");
            if (close == null)
            {
                var go = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(cardPanel, false);
                close = go.transform;
            }
            Image target = close.GetComponent<Image>();
            if (target == null) target = close.gameObject.AddComponent<Image>();
            // Eski prefab'daki koyu iç kutuyu kapat; krem kapsül + altın çerçeve kullan.
            Transform legacyInner = close.Find("Inner");
            if (legacyInner != null) legacyInner.gameObject.SetActive(false);
            if (target.sprite == null)
            {
                Transform frame = cardPanel.Find("PortraitFrame");
                if (frame != null)
                {
                    Image frameImage = frame.GetComponent<Image>();
                    if (frameImage != null && frameImage.sprite != null)
                    {
                        target.sprite = frameImage.sprite;
                        target.type = Image.Type.Sliced;
                    }
                }
            }
            target.color = CloseSurfaceColor;
            target.raycastTarget = true;
            Outline outline = close.GetComponent<Outline>();
            if (outline == null) outline = close.gameObject.AddComponent<Outline>();
            outline.effectColor = CloseBorderColor;
            outline.effectDistance = new Vector2(CloseBorderThickness, -CloseBorderThickness);
            outline.useGraphicAlpha = false;

            Transform labelTransform = close.Find("Label");
            if (labelTransform == null)
            {
                var labelObj = new GameObject("Label", typeof(RectTransform));
                labelObj.transform.SetParent(close, false);
                labelTransform = labelObj.transform;
            }
            TextMeshProUGUI label = labelTransform.GetComponent<TextMeshProUGUI>();
            if (label == null) label = labelTransform.gameObject.AddComponent<TextMeshProUGUI>();
            label.text = "X";
            label.fontSize = CloseFontSize;
            label.fontSizeMax = CloseFontSize;
            label.fontSizeMin = 14f;
            label.enableAutoSizing = true;
            label.alignment = TextAlignmentOptions.Center;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.color = CloseLabelColor;
            label.raycastTarget = false;
            UiFontRegistry.ApplyBold(label);
            StretchInset(label.rectTransform, 0f, 0f, 0f, 0f);

            SetAnchorTopRight(close as RectTransform, CloseRight, CloseTop, CloseSize, CloseSize);
            _closeButton = close.GetComponent<Button>();
            if (_closeButton == null) _closeButton = close.gameObject.AddComponent<Button>();
            _closeButton.targetGraphic = target;
            _closeButton.transition = Selectable.Transition.ColorTint;
            _closeButton.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = CloseHoverTint,
                pressedColor = new Color(0.88f, 0.86f, 0.82f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.78f, 0.78f, 0.82f, 1f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            _closeButton.onClick.RemoveListener(OnCloseClicked);
            _closeButton.onClick.AddListener(OnCloseClicked);
        }

        private static Image EnsureChildImage(Transform parent, string name)
        {
            Transform existing = parent.Find(name);
            Image image;
            if (existing == null)
            {
                image = CreateImage(parent, name);
            }
            else
            {
                image = existing.GetComponent<Image>();
                if (image == null) image = existing.gameObject.AddComponent<Image>();
            }
            image.raycastTarget = false;
            return image;
        }

        private static Image CreateImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        private static void SetTopLeft(RectTransform rect, float x, float y, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void SetAnchorTopRight(RectTransform rect, float right, float top, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-right, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void StretchInset(RectTransform rect, float left, float bottom, float right, float top)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        private static string SpeakerLabel(ExtendedEventDefinitionData definition)
        {
            if (definition == null) return "";
            if (!string.IsNullOrEmpty(definition.SpeakerNameEn)) return definition.SpeakerNameEn;
            return Prettify(definition.Category);
        }

        internal static string CategoryMonogram(string category)
        {
            if (string.IsNullOrEmpty(category)) return "?";
            return category.Substring(0, 1).ToUpperInvariant();
        }

        internal static Color CategoryColor(string category)
        {
            switch ((category ?? "").ToLowerInvariant())
            {
                case "staff": return UiTheme.Navy700;
                case "customer": return UiTheme.Navy700;
                case "venue": return UiTheme.Navy700;
                case "police": return UiTheme.Navy800;
                case "underworld": return UiTheme.Navy700;
                case "rival": return UiTheme.Navy700;
                case "opportunity": return UiTheme.NetProfitCard;
                default: return UiTheme.Navy700;
            }
        }

        private static string Prettify(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            string[] parts = value.Replace('_', ' ').Replace('-', ' ').Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0)
                {
                    parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
                }
            }
            return string.Join(" ", parts);
        }
    }
}
