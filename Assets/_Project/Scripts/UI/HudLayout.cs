using System;
using HouseEdge.UI.Theme;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// HUD referans yerleşimi (RP-2, AD-05): 1920×1080 referans çözünürlükte
    /// referans ekranlardan ölçülen konumlar (1024×576 → ×1.875). Hem
    /// SceneBuilder.Hud.cs hem HudController.cs aynı sayıları kullanır; saf
    /// sabitler olduğundan EditMode testlerinde doğrudan doğrulanır.
    ///
    /// Konumlar sol-üst orijinlidir (X sağa, Y aşağıdan yukarıya değil;
    /// Top = üst kenardan aşağı piksel, Right/Bottom = sağ/alt kenardan
    /// içeri piksel). Unity RectTransform için Y gerekirse negatiflenir.
    /// </summary>
    public static class HudLayout
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;

        // ------------------------------------------------------------------
        // UI-2: Kenney UI Pack (CC0) HUD kiti — krem/altin/lacivert palet.
        // Anahtar build (SceneBuilder.Hud) zamaninda okunur; false eski krem
        // kapsul/kart gorunumunu birebir korur.
        // ------------------------------------------------------------------

        /// <summary>true: HUD panelleri/butonlari Kenney 9-slice parcalariyla cizilir.</summary>
        public static bool UseKenneyKit { get; set; } = true;

        public const string KenneyHudFolder = "Assets/_Project/Art/KenneyUI";
        public const string KenneyPanelSpriteKey = "kenney_hud_panel";
        public const string KenneyButtonSpriteKey = "kenney_hud_button";
        public const string KenneyGoldSpriteKey = "kenney_hud_gold";
        public const string KenneyDangerSpriteKey = "kenney_hud_danger";
        public const string KenneyChipSpriteKey = "kenney_hud_chip";
        public const string KenneyFlatSpriteKey = "kenney_hud_flat";
        public const string KenneyStarSpriteKey = "kenney_hud_star";
        /// <summary>Double (384x128) parcalarda 9-slice cerceve dilimi (px).</summary>
        public const int KenneySliceBorderPixels = 24;
        /// <summary>Double (2x) parcalar icin sprite PPU (canvas'a 1x olceklenir).</summary>
        public const float KenneyPixelsPerUnit = 200f;

        /// <summary>Kapsul/rozet/kart/arac cubugu zemini: Kenney panel ya da eski kapsul.</summary>
        public static string PanelSpriteKeyFor(bool kenney)
        {
            return kenney ? KenneyPanelSpriteKey : UiTheme.PillSpriteKey;
        }

        /// <summary>OBJECTIVES karti zemini: Kenney panel ya da eski krem kart.</summary>
        public static string CardSpriteKeyFor(bool kenney)
        {
            return kenney ? KenneyPanelSpriteKey : UiTheme.CardSpriteKey;
        }

        /// <summary>Hiz dugmeleri: Kenney buton ya da eski MakeButton stili (null = dokunma).</summary>
        public static string ButtonSpriteKeyFor(bool kenney)
        {
            return kenney ? KenneyButtonSpriteKey : null;
        }

        /// <summary>PAUSED rozeti: Kenney kirmizi parca ya da eski kapsul.</summary>
        public static string PausedSpriteKeyFor(bool kenney)
        {
            return kenney ? KenneyDangerSpriteKey : UiTheme.PillSpriteKey;
        }

        /// <summary>OBJECTIVES ilerleme cubugu / vurgu cizgisi gibi duz zeminler.</summary>
        public static string BarSpriteKeyFor(bool kenney)
        {
            return kenney ? KenneyFlatSpriteKey : UiTheme.PillSpriteKey;
        }

        /// <summary>Yildiz ikonu: Kenney yildizi ya da mevcut AI ikonu anahtari.</summary>
        public static string ReputationStarSpriteKeyFor(bool kenney)
        {
            return kenney ? KenneyStarSpriteKey : UiTheme.HudReputationIconKey;
        }

        /// <summary>Kenney sprite'inin tam asset yolu (saf; Editor yuklemesi cagirana ait).</summary>
        public static string KenneySpritePath(string spriteKey)
        {
            if (string.IsNullOrEmpty(spriteKey)) return null;
            return KenneyHudFolder + "/" + spriteKey + ".png";
        }

        // --- Üst ortada 5 hücreli krem kapsül (≈1032×88 @ üst 14, yatay merkez) ---
        public const float CapsuleWidth = 1032f;
        public const float CapsuleHeight = 88f;
        public const float CapsuleTop = 14f;
        public const float CapsuleLeft = (ReferenceWidth - CapsuleWidth) / 2f;
        public const int CapsuleCellCount = 5;
        public const float CapsuleCellWidth = CapsuleWidth / CapsuleCellCount;
        public const float CapsuleDividerWidth = 1f;
        public const float CapsuleBlurShadow = 0.28f;

        // Hücre içi dikey ölçüler (88 px yükseklik).
        public const float CellPadLeft = 16f;
        public const float CellIconSize = 40f;
        public const float CellLabelHeight = 26f;
        public const float CellValueHeight = 38f;
        public const float CellValueSmallHeight = 30f;

        // --- Sol üst LICENSED rozeti (219×92 @ 21,21) ---
        public const float LicensedLeft = 21f;
        public const float LicensedTop = 21f;
        public const float LicensedWidth = 219f;
        public const float LicensedHeight = 92f;

        // --- Sağ üst City Rank rozeti (219×73 @ 1680,21) ---
        public const float CityRankRight = 21f;
        public const float CityRankTop = 21f;
        public const float CityRankWidth = 219f;
        public const float CityRankHeight = 73f;
        public const float CityRankLeft = ReferenceWidth - CityRankRight - CityRankWidth;

        // --- Sol üst altında OBJECTIVES / MILESTONES krem kartı (339×166 @ 26,128) ---
        // UI-G3: düz metin satırları yerine ikonlu hedef satırları (22 px madalyon +
        // 17 px metin + satır içi ince ilerleme çubuğu + sağda tamamlandı tiki).
        // Kart yüksekliği bilinçli olarak 166 px'te sabit: EVENT LOG (y=300) ve
        // sokak ipucu kapsülü bu karta göre konumlanır (StreetLayout.HintRect).
        public const float ObjectivesLeft = 26f;
        public const float ObjectivesTop = 128f;
        public const float ObjectivesWidth = 339f;
        public const float ObjectivesMinHeight = 142f;
        public const float ObjectivesMaxHeight = 204f;
        public const float ObjectivesPadding = 12f;
        public const float ObjectivesTitleHeight = 28f;
        /// <summary>Kart içeriğinin 9-slice çerçeveden içeri payı (başlık/satırlar).</summary>
        public const float ObjectivesContentInset = 14f;
        public const float ObjectivesRowHeight = 36f;
        public const float ObjectivesBarHeight = 10f;
        public const int ObjectivesMaxRows = 3;
        public const float ObjectivesTitleFontSize = 18f;
        // A11Y18-03: OBJECTIVES satırı 17→18 px; auto-size tabanı 16 px.
        public const float ObjectivesRowFontSize = 18f;
        public const float ObjectivesRowFontSizeMin = 16f;
        public const float ObjectivesIconSize = 22f;
        public const float ObjectivesIconLeft = 0f;
        public const float ObjectivesTextLeft = 30f;
        public const float ObjectivesTickSize = 16f;
        public const float ObjectivesTickRight = 2f;
        public const float ObjectivesRowTextHeight = 22f;
        public const float ObjectivesRowBarHeight = 4f;
        public const float ObjectivesTitleAccentWidth = 46f;
        public const float ObjectivesTitleAccentHeight = 3f;

        // --- Sol alt ikon araç çubuğu (380×58 @ 21,1000) ---
        public const float ToolbarLeft = 21f;
        public const float ToolbarTop = 1000f;
        public const float ToolbarWidth = 380f;
        public const float ToolbarHeight = 58f;
        public const int ToolbarItemCount = 5;
        public const float ToolbarItemWidth = ToolbarWidth / ToolbarItemCount; // 76
        public const float ToolbarIconSize = 30f;

        // --- Sağ alt hız kapsülü (287×56 @ 1603,1009) ---
        public const float SpeedLeft = 1603f;
        public const float SpeedTop = 1009f;
        public const float SpeedRight = ReferenceWidth - SpeedLeft - SpeedWidth; // 30
        public const float SpeedWidth = 287f;
        public const float SpeedHeight = 56f;
        public const float SpeedBottom = ReferenceHeight - SpeedTop - SpeedHeight; // 15
        public const float SpeedButtonSize = 46f;
        public const float SpeedPausedWidth = 112f;
        public const float SpeedPausedHeight = 30f;

        // --- EVENT LOG krem kartı (sol sütun, OBJECTIVES altı; EVENT LOG + olay satırları) ---
        public const float EventLogLeft = 26f;
        public const float EventLogTop = 300f;
        public const float EventLogWidth = 339f;
        public const float EventLogRowHeight = 48f;
        public const float EventLogRowSpacing = 5f;
        public const float EventLogBottomPadding = 10f;
        public const int EventLogVisibleRows = 4;

        // --- Tipografi alt sınırları (kullanıcı kuralı: HUD etiketleri ≥22 px) ---
        public const float MinLabelFontSize = 22f;
        public const float MinValueFontSize = 20f;
        public const float MinObjectiveFontSize = 18f;

        // Hücre sırası: CASH, REPUTATION, HEAT METER/AUDIT, CUSTOMER TRUST, NIGHT.
        public static readonly string[] CellLabels =
        {
            "CASH", "REPUTATION", "HEAT METER", "CUSTOMER TRUST", "NIGHT"
        };

        public static bool IsCellIndexValid(int index)
        {
            return index >= 0 && index < CapsuleCellCount;
        }

        /// <summary>Hücre merkezinin sol kenardan X'i.</summary>
        public static float CellCenterX(int index)
        {
            return CapsuleLeft + (index + 0.5f) * CapsuleCellWidth;
        }

        /// <summary>Hücrenin kapsül içi dikdörtgeni (x: sol kenardan, y: kapsül üstünden aşağı).</summary>
        public static Rect CellRect(int index)
        {
            if (!IsCellIndexValid(index)) index = 0;
            return new Rect(index * CapsuleCellWidth, 0f, CapsuleCellWidth, CapsuleHeight);
        }

        /// <summary>Kapsül hücrelerini ayıran ince çizginin X'i (i. ayırıcı, 1..4).</summary>
        public static float DividerX(int dividerIndex)
        {
            return CapsuleLeft + dividerIndex * CapsuleCellWidth;
        }

        /// <summary>Hız düğmeleri (II, 1x, 2x, 3x) + saat/sayaç alanı; sağdan sola dizilir.</summary>
        public static Rect SpeedButtonRect(int slotIndex, int slotCount)
        {
            const float pad = 5f;
            float innerWidth = SpeedWidth - pad * 2f - (slotCount - 1) * 4f;
            float width = innerWidth / slotCount;
            float x = SpeedLeft + pad + slotIndex * (width + 4f);
            return new Rect(x, SpeedTop + pad, width, SpeedHeight - pad * 2f);
        }

        /// <summary>PAUSED kırmızı etiketi: hız kapsülünün üstünde ortalanır.</summary>
        public static Rect PausedBadgeRect()
        {
            return new Rect(SpeedLeft + (SpeedWidth - SpeedPausedWidth) * 0.5f,
                SpeedTop - SpeedPausedHeight - 2f, SpeedPausedWidth, SpeedPausedHeight);
        }

        /// <summary>Araç çubuğu öğesinin dikdörtgeni (0..4: BUILD, HIRE, FINANCE, STATS, TEAM).</summary>
        public static Rect ToolbarItemRect(int index)
        {
            return new Rect(ToolbarLeft + index * ToolbarItemWidth, ToolbarTop, ToolbarItemWidth, ToolbarHeight);
        }

        /// <summary>OBJECTIVES kartının yüksekliği: başlık + satırlar + dolgu.</summary>
        public static float ObjectivesHeight(int rowCount)
        {
            if (rowCount < 1) rowCount = 1;
            if (rowCount > ObjectivesMaxRows) rowCount = ObjectivesMaxRows;
            return ObjectivesPadding * 2f + ObjectivesTitleHeight + rowCount * ObjectivesRowHeight + 6f;
        }

        // ------------------------------------------------------------------
        // Çakışma denetimi için ekran bölgeleri (x sağa, y Yukarıdan AŞAĞIYA;
        // Rect ylop = üst kenardan aşağı piksel). Testler bu dikdörtgenlerin
        // kesişmediğini doğrular (QA: hiçbir panel/balon diğerini kapatmaz).
        // ------------------------------------------------------------------

        public static Rect TopLeftRect(float left, float top, float width, float height)
        {
            return new Rect(left, top, width, height);
        }

        public static Rect CapsuleGroupRect()
        {
            return TopLeftRect(CapsuleLeft, CapsuleTop, CapsuleWidth, CapsuleHeight);
        }

        public static Rect LicensedBadgeRect()
        {
            return TopLeftRect(LicensedLeft, LicensedTop, LicensedWidth, LicensedHeight);
        }

        public static Rect CityRankBadgeRect()
        {
            return TopLeftRect(CityRankLeft, CityRankTop, CityRankWidth, CityRankHeight);
        }

        public static Rect ObjectivesCardRect()
        {
            return TopLeftRect(ObjectivesLeft, ObjectivesTop, ObjectivesWidth, ObjectivesHeight(ObjectivesMaxRows));
        }

        public static Rect EventLogCardRect(int rows)
        {
            int clamped = Mathf.Clamp(rows, 1, EventLogVisibleRows);
            float height = 56f + clamped * EventLogRowHeight + (clamped - 1) * EventLogRowSpacing + EventLogBottomPadding;
            return TopLeftRect(EventLogLeft, EventLogTop, EventLogWidth, height);
        }

        public static Rect ToolbarRect()
        {
            return TopLeftRect(ToolbarLeft, ToolbarTop, ToolbarWidth, ToolbarHeight);
        }

        public static Rect SpeedBarRect()
        {
            return TopLeftRect(SpeedLeft, SpeedTop, SpeedWidth, SpeedHeight);
        }

        public static Rect PausedBadgeTopLeftRect()
        {
            return TopLeftRect(SpeedLeft + (SpeedWidth - SpeedPausedWidth) * 0.5f,
                SpeedTop - SpeedPausedHeight - 2f, SpeedPausedWidth, SpeedPausedHeight);
        }

        /// <summary>Sokak ipucu krem kapsülü (üst orta, HUD kapsülünün altında).</summary>
        public static Rect StreetHintRect()
        {
            return TopLeftRect(ReferenceWidth * 0.5f - 360f, 114f, 720f, 46f);
        }

        /// <summary>Sokak gece paneli (sağ alt krem kart 360×128, sağ 21 / alt 22).</summary>
        public static Rect StreetNightPanelRect()
        {
            return TopLeftRect(ReferenceWidth - 21f - 360f, ReferenceHeight - 22f - 128f, 360f, 128f);
        }

        /// <summary>Öğretici balonu (varsayılan): sol alt, 860×226, alt 92'de (araç çubuğu üstü).</summary>
        public static Rect TutorialBubbleDefaultRect()
        {
            float left = 24f;
            float bottom = 92f;
            float width = 860f;
            float height = 226f;
            return TopLeftRect(left, ReferenceHeight - bottom - height, width, height);
        }

        /// <summary>Öğretici balonu (modal açık): modal altı şerit, 1080×124, sol 420 / alt 8.</summary>
        public static Rect TutorialBubbleCompactRect()
        {
            float left = 420f;
            float bottom = 8f;
            float width = 1080f;
            float height = 124f;
            return TopLeftRect(left, ReferenceHeight - bottom - height, width, height);
        }

        /// <summary>
        /// FIX-11 (r10): mekân bağlamı ipucu kartı (sol alt, kompakt). Kart boyutu
        /// içeriğe göre 94–130 px arasında değişir (1–3 satır, 18 px gövde); eski
        /// 860×226 krem kartın ölü alanı ve 560×112 sabit kutudaki boşluk kalktı.
        /// </summary>
        public const float TutorialVenueBubbleWidth = 560f;
        public const float TutorialVenueBubbleMinHeight = 94f;
        public const float TutorialVenueBubbleMaxHeight = 130f;
        public const float TutorialVenueBubbleHeight = TutorialVenueBubbleMaxHeight;
        public const float TutorialVenueBubbleLeft = 24f;
        public const float TutorialVenueBubbleBottom = 92f;
        public const float TutorialVenueBodyFontSize = 18f;
        public const float TutorialVenueLineHeight = 22f;
        public const int TutorialVenueCharsPerLine = 50;
        public const int TutorialVenueMaxLines = 3;

        /// <summary>Gövde metninin 18 px / 460 px sütunda kaç satır tutacağı (1–3).</summary>
        public static int TutorialVenueLineCount(string body)
        {
            if (string.IsNullOrEmpty(body)) return 0;
            string trimmed = body.Trim();
            if (trimmed.Length == 0) return 0;
            int lines = (trimmed.Length + TutorialVenueCharsPerLine - 1) / TutorialVenueCharsPerLine;
            if (lines < 1) lines = 1;
            if (lines > TutorialVenueMaxLines) lines = TutorialVenueMaxLines;
            return lines;
        }

        /// <summary>Kart yüksekliği içerikle büyür: 1–2 satır 94 px, 3 satır 114–130 px arası.</summary>
        public static float TutorialVenueBubbleHeightFor(string body)
        {
            int lines = TutorialVenueLineCount(body);
            if (lines <= 0) return TutorialVenueBubbleMinHeight;
            float content = 48f + lines * TutorialVenueLineHeight;
            float height = Mathf.Max(TutorialVenueBubbleMinHeight, content);
            return Mathf.Min(TutorialVenueBubbleMaxHeight, height);
        }

        /// <summary>Kartın ekrandaki güvenli üst-sınır dikdörtgeni (çakışma denetimleri için).</summary>
        public static Rect TutorialVenueBubbleRectFor(float height)
        {
            float clamped = Mathf.Clamp(height, TutorialVenueBubbleMinHeight, TutorialVenueBubbleMaxHeight);
            return TopLeftRect(TutorialVenueBubbleLeft,
                ReferenceHeight - TutorialVenueBubbleBottom - clamped,
                TutorialVenueBubbleWidth, clamped);
        }

        public static Rect TutorialBubbleVenueCompactRect()
        {
            return TutorialVenueBubbleRectFor(TutorialVenueBubbleMaxHeight);
        }

        // --- Mekân/sokak yan düğmeleri: Wardrobe + Staff (FIX-14) ---
        // Sol alt, öğretici/aksiyon çubuğu bandının üstünde; iki düğme eşit boy
        // (altın kapsül, 18–20 px yazı), her kenardan en az 24 px güvenli pay.
        // Yerleşim VenueSideChrome tarafından bu tek kaynaktan uygulanır.
        public const float SideChromeLeft = 24f;
        public const float SideChromeBottom = 256f;
        public const float SideChromeButtonWidth = 176f;
        public const float SideChromeButtonHeight = 46f;
        public const float SideChromeButtonGap = 12f;
        public const float SideChromeEdgeMargin = 24f;
        public const float SideChromeFontSize = 20f;
        public const float SideChromeMinFontSize = 18f;
        public const int SideChromeButtonCount = 2;

        /// <summary>
        /// i. yan düğmenin (0 = Wardrobe, 1 = Staff) 1920×1080 sol-üst orijinli
        /// dikdörtgeni. İki düğme aynı genişlik/yüksekliktedir.
        /// </summary>
        public static Rect SideChromeButtonRect(int slotIndex)
        {
            int clamped = Mathf.Clamp(slotIndex, 0, SideChromeButtonCount - 1);
            float left = SideChromeLeft + clamped * (SideChromeButtonWidth + SideChromeButtonGap);
            return TopLeftRect(left, ReferenceHeight - SideChromeBottom - SideChromeButtonHeight,
                SideChromeButtonWidth, SideChromeButtonHeight);
        }

        // --- Plan paneli (sağ panel) ve inşa modu çerçevesi (FIX-7 / WP-7) ---
        // SceneBuilder.Build: 560 px panel sağdan 16, üstten 112, alttan 96 (y=984).
        public const float PlanPanelWidth = 560f;
        public const float PlanPanelLeft = ReferenceWidth - 16f - PlanPanelWidth; // 1344
        public const float PlanPanelTop = 112f;
        public const float PlanPanelBottomMargin = 96f;
        public const float PlanPanelHeight = ReferenceHeight - PlanPanelBottomMargin - PlanPanelTop; // 872

        public static Rect PlanPanelRect()
        {
            return TopLeftRect(PlanPanelLeft, PlanPanelTop, PlanPanelWidth, PlanPanelHeight);
        }

        // FIX-11 (r10): gece/plan paneli açma düğmesi — sağ üstte, City Rank
        // rozetinin 8 px altında küçük altın "PLAN" kapsülü. Panel açıkken ve
        // rapor/karartma arkasında gizlenir; kapalıyken diorama tam geniş görünür.
        // A11Y18-06: PLAN açma düğmesi 48 px yükseklik, kapatma X'i 44×44.
        public const float PlanToggleWidth = 144f;
        public const float PlanToggleHeight = 48f;
        public const float PlanToggleRight = 16f;
        public const float PlanToggleTop = 102f;
        public const float PlanCloseButtonWidth = 44f;
        public const float PlanCloseButtonHeight = 44f;
        public const float PlanCloseGap = 8f;

        public static Rect PlanToggleRect()
        {
            return TopLeftRect(ReferenceWidth - PlanToggleRight - PlanToggleWidth, PlanToggleTop,
                PlanToggleWidth, PlanToggleHeight);
        }

        /// <summary>BUILD MODE kurdelesi (üst orta, HUD altı).</summary>
        public static Rect BuildRibbonRect()
        {
            return TopLeftRect(ReferenceWidth * 0.5f - 150f, 108f, 300f, 50f);
        }

        /// <summary>
        /// Alt aksiyon çubuğu (ROTATE/MOVE/SELL/UPKEEP/DONE). WP-7 (V07): sol alt
        /// ikon çubuğu (sağ 401) ile PLAN paneli (sol 1344) arasındaki güvenli
        /// alana oturur; panelin altına/kuşağına taşmaz, DONE düğmesi panel dışında kalır.
        /// </summary>
        public const float BuildActionBarLeft = 412f;
        public const float BuildActionBarBottom = 16f;
        public const float BuildActionBarWidth = 916f;
        public const float BuildActionBarHeight = 72f;
        public const float BuildActionButtonY = 12f;
        public const float BuildActionButtonHeight = 48f;
        public const float BuildRotateButtonX = 14f;
        public const float BuildRotateButtonWidth = 136f;
        public const float BuildMoveButtonX = 156f;
        public const float BuildMoveButtonWidth = 116f;
        public const float BuildSellButtonX = 278f;
        public const float BuildSellButtonWidth = 116f;
        public const float BuildActionDividerX = 404f;
        public const float BuildActionDividerY = 14f;
        public const float BuildActionDividerWidth = 2f;
        public const float BuildActionDividerHeight = 44f;
        public const float BuildActionUpkeepX = 418f;
        public const float BuildActionUpkeepWidth = 262f;
        public const float BuildDoneButtonX = 696f;
        public const float BuildDoneButtonY = 6f;
        public const float BuildDoneButtonWidth = 204f;
        public const float BuildDoneButtonHeight = 60f;
        public const float BuildDoneLabelY = 5f;
        public const float BuildDoneLabelHeight = 24f;
        public const float BuildDoneSubLabelY = 29f;
        public const float BuildDoneSubLabelHeight = 13f;
        public const float BuildDoneSubLabelFontSize = 12f;

        public static Rect BuildActionBarRect()
        {
            return TopLeftRect(BuildActionBarLeft,
                ReferenceHeight - BuildActionBarBottom - BuildActionBarHeight,
                BuildActionBarWidth, BuildActionBarHeight);
        }

        // --- Toast / bildirim paneli (BUG-R7-03) ---
        // Toast artık alt-orta alanda etkileşimli satırların üstüne binmez;
        // ekrana göre güvenli bir sabit köşede durur. Üç satırlık kuyruk
        // korunur (ToastView slotları bu dikdörtgenin içine yerleşir).
        public const int ToastSlotCount = 3;
        public const float ToastPadding = 12f;
        public const float ToastSlotSpacing = 4f;

        // UI-G3 ikonlu bildirim: her satır kendi krem kartı + solda renkli madalyon
        // (başarı tik / bilgi i / uyarı ! / hata x) + 4 px altın sol çizgi + 18 px metin.
        // BUG-R15-02: kısa mesaj 1 satır, uzun mesaj 2 satıra sarılır; kart yüksekliği
        // satır sayısına göre büyür (1 satır 44, 2 satır 50 px). 3 satırlık kuyruk en
        // fazla 170 px → güvenli 172 px dikdörtgenin içinde kalır; metin asla ellipsis
        // ile kesilmez (gerekirse TMP yazıyı 18→12 px küçültür).
        public const float ToastRowFontSize = 18f;
        /// <summary>A11Y18-03: toast auto-size tabanı 12→14 px (okunur alt sınır).</summary>
        public const float ToastRowFontSizeMin = 14f;
        public const float ToastIconSize = 26f;
        public const float ToastIconLeft = 12f;
        public const float ToastTextLeft = 48f;
        public const float ToastTextRightInset = 6f;
        public const float ToastAccentWidth = 4f;
        public const float ToastCardRadius = 14f;
        public const float ToastFadeSeconds = 0.15f;
        public const float ToastSlideInPixels = 8f;
        public const float ToastRowInset = 2f;
        public const float ToastPaddingY = 6f;
        /// <summary>18 px Barlow SemiBold satır adımı (SDF LineHeight 108 / PointSize 90 × 18 = 21,6).</summary>
        public const float ToastRowLineHeight = 22f;
        public const float ToastRowOneLineHeight = 44f;
        public const float ToastRowTwoLineHeight = 50f;
        public const int ToastMaxLines = 2;
        /// <summary>272 px metin alanında 18 px'te satıra sığan yaklaşık karakter (9 px/karakter).</summary>
        public const int ToastCharsPerLine = 30;

        // Geriye uyum adları (eski testler/çağıranlar).
        public const float SingleToastFontSize = 18f;
        public const float SingleToastDuration = 3f;
        public const int SingleToastCharsPerLine = ToastCharsPerLine;
        public const int SingleToastMaxLines = ToastMaxLines;
        public const float SingleToastMinHeight = 56f;
        public const float SingleToastLineHeight = ToastRowLineHeight;
        public const float SingleToastVerticalPadding = ToastPaddingY * 2f;

        /// <summary>Toast metin alanı genişliği: panel genişliği − yan iç paylar (330 → 272 px).</summary>
        public static float ToastTextWidth(float panelWidth)
        {
            return Mathf.Max(40f, panelWidth - 2f * ToastRowInset - ToastTextLeft - ToastTextRightInset);
        }

        /// <summary>
        /// Metnin 272 px satır genişliğinde kaç satıra sarılacağı: 1 veya en fazla
        /// <see cref="ToastMaxLines"/>. Kelime sınırından sarar; tek kelime satırı
        /// aşarsa böler. Saf karakter tahminidir; oyunda TMP'nin ölçtüğü gerçek satır
        /// sayısı kullanılır (ToastView) — bu fonksiyon yerleşim testleri içindir.
        /// </summary>
        public static int ToastWrapLineCount(string text)
        {
            if (string.IsNullOrEmpty(text)) return 1;
            string trimmed = text.Trim();
            if (trimmed.Length == 0) return 1;
            int cpl = Mathf.Max(8, ToastCharsPerLine);
            int lines = 1;
            int lineLen = 0;
            string[] words = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < words.Length; i++)
            {
                int len = words[i].Length;
                if (lineLen == 0)
                {
                    lineLen = len;
                }
                else if (lineLen + 1 + len <= cpl)
                {
                    lineLen += 1 + len;
                }
                else
                {
                    lines++;
                    lineLen = len;
                }
                while (lineLen > cpl)
                {
                    lines++;
                    lineLen -= cpl;
                }
            }
            if (lines < 1) lines = 1;
            if (lines > ToastMaxLines) lines = ToastMaxLines;
            return lines;
        }

        /// <summary>Satır kart yüksekliği (iç pay hariç): 1 satır 44, 2 satır 50 px.</summary>
        public static float ToastRowHeight(int lineCount)
        {
            return lineCount >= ToastMaxLines ? ToastRowTwoLineHeight : ToastRowOneLineHeight;
        }

        /// <summary>Panel yüksekliği: tüm görünür satırlar aynı satır sayısındayken.</summary>
        public static float ToastPanelHeight(int visibleRows, int lineCount)
        {
            if (visibleRows < 1) visibleRows = 1;
            return ToastPaddingY * 2f + visibleRows * ToastRowHeight(lineCount)
                + (visibleRows - 1) * ToastSlotSpacing;
        }

        /// <summary>Panel yüksekliği: her görünür satırın kendi satır sayısıyla.</summary>
        public static float ToastPanelHeight(int[] lineCounts, int count)
        {
            if (lineCounts == null || count <= 0) return ToastPaddingY * 2f + ToastRowHeight(1);
            if (count > lineCounts.Length) count = lineCounts.Length;
            float height = ToastPaddingY * 2f;
            for (int i = 0; i < count; i++)
            {
                if (i > 0) height += ToastSlotSpacing;
                height += ToastRowHeight(lineCounts[i]);
            }
            return height;
        }

        /// <summary>En kötü durum: 3 satır da 2 satıra sarılır (170 px) — güvenli 172 px'e sığar.</summary>
        public static float ToastMaxPanelHeight()
        {
            return ToastPaddingY * 2f + ToastSlotCount * ToastRowTwoLineHeight
                + (ToastSlotCount - 1) * ToastSlotSpacing;
        }

        /// <summary>Tek mesajlık (yerleştirme) toast kartının satır sayısı (1..2).</summary>
        public static int SingleToastLineCount(string text)
        {
            return ToastWrapLineCount(text);
        }

        /// <summary>Tek mesajlık kart yüksekliği: 1 satır 56, 2 satır 62 px.</summary>
        public static float SingleToastHeight(string text)
        {
            int lines = ToastWrapLineCount(text);
            return ToastPaddingY * 2f + ToastRowHeight(lines);
        }

        // Varsayılan: üst-sağ, City Rank rozetinin altı (sokak/ana menü).
        public const float ToastTopRightLeft = 1560f;
        public const float ToastTopRightTop = 112f;
        public const float ToastTopRightWidth = 330f;
        public const float ToastTopRightHeight = 172f;

        // Mekân (plan/gece): sol sütun, EVENT LOG (en çok 5 satır) ile
        // öğretici balonunun arasındaki güvenli boşluk.
        public const float ToastLeftColumnLeft = 26f;
        public const float ToastLeftColumnTop = 582f;
        public const float ToastLeftColumnWidth = 330f;
        public const float ToastLeftColumnHeight = 172f;

        // Herhangi bir modal/kart açıkken: modalın sağında kalan dar dikey
        // şerit (en geniş modal — mini oyun hostu — x=1640'ta biter; 8 px pay).
        public const float ToastModalLeft = 1648f;
        public const float ToastModalTop = 112f;
        public const float ToastModalWidth = 251f;
        public const float ToastModalHeight = 220f;

        // Şehir haritası (modal yokken): başlık/özet satırının hemen altındaki
        // harita alanı; başlık, liderlik/milestone kartları ve HUD ile çakışmaz.
        public const float ToastCityMapLeft = 600f;
        public const float ToastCityMapTop = 172f;
        public const float ToastCityMapWidth = 330f;
        public const float ToastCityMapHeight = 172f;

        public enum ToastPlacement
        {
            TopRight = 0,
            LeftColumn = 1,
            ModalColumn = 2,
            CityMap = 3
        }

        /// <summary>Seçilen toast yerleşiminin 1920×1080 sol-üst orijinli dikdörtgeni.</summary>
        public static Rect ToastRect(ToastPlacement placement)
        {
            switch (placement)
            {
                case ToastPlacement.LeftColumn:
                    return TopLeftRect(ToastLeftColumnLeft, ToastLeftColumnTop,
                        ToastLeftColumnWidth, ToastLeftColumnHeight);
                case ToastPlacement.ModalColumn:
                    return TopLeftRect(ToastModalLeft, ToastModalTop,
                        ToastModalWidth, ToastModalHeight);
                case ToastPlacement.CityMap:
                    return TopLeftRect(ToastCityMapLeft, ToastCityMapTop,
                        ToastCityMapWidth, ToastCityMapHeight);
                default:
                    return TopLeftRect(ToastTopRightLeft, ToastTopRightTop,
                        ToastTopRightWidth, ToastTopRightHeight);
            }
        }

        /// <summary>
        /// Ekrana ve modal durumuna göre sabit toast yerleşimi: modal açıkken
        /// daima sağ şerit; mekânda sol sütun; haritada üst-orta; diğer
        /// sahnelerde üst-sağ.
        /// </summary>
        public static ToastPlacement ToastPlacementFor(string sceneName, bool modalOpen)
        {
            if (modalOpen) return ToastPlacement.ModalColumn;
            if (sceneName == "Venue" || sceneName == "VenueScene") return ToastPlacement.LeftColumn;
            if (sceneName == "CityMap" || sceneName == "CityMapScene") return ToastPlacement.CityMap;
            return ToastPlacement.TopRight;
        }

        /// <summary>Mekân mini oyun host paneli (1160×800 ortada).</summary>
        public static Rect MiniGameHostRect()
        {
            return TopLeftRect((ReferenceWidth - 1160f) * 0.5f, (ReferenceHeight - 800f) * 0.5f, 1160f, 800f);
        }

        /// <summary>Sokak mini masa paneli (1180×800 ortada).</summary>
        public static Rect StreetTableRect()
        {
            return TopLeftRect((ReferenceWidth - 1180f) * 0.5f, (ReferenceHeight - 800f) * 0.5f, 1180f, 800f);
        }

        /// <summary>İki dikdörtgen pozitif alanla kesişiyor mu (kenara temas etmek serbest).</summary>
        public static bool Overlaps(Rect a, Rect b)
        {
            return a.x < b.x + b.width - 0.01f && b.x < a.x + a.width - 0.01f
                && a.y < b.y + b.height - 0.01f && b.y < a.y + a.height - 0.01f;
        }

        /// <summary>Dikdörtgen 1920×1080 referans ekranının içinde mi?</summary>
        public static bool IsOnScreen(Rect rect, float margin = 0f)
        {
            return rect.x >= margin - 0.01f && rect.y >= margin - 0.01f
                && rect.x + rect.width <= ReferenceWidth - margin + 0.01f
                && rect.y + rect.height <= ReferenceHeight - margin + 0.01f;
        }
    }
}
