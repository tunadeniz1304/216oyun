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

        // --- Sol üst altında OBJECTIVES / MILESTONES krem kartı (339×~142 @ 26,128) ---
        public const float ObjectivesLeft = 26f;
        public const float ObjectivesTop = 128f;
        public const float ObjectivesWidth = 339f;
        public const float ObjectivesMinHeight = 142f;
        public const float ObjectivesMaxHeight = 204f;
        public const float ObjectivesPadding = 14f;
        public const float ObjectivesTitleHeight = 30f;
        public const float ObjectivesRowHeight = 30f;
        public const float ObjectivesBarHeight = 10f;
        public const int ObjectivesMaxRows = 3;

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
        public const float EventLogRowHeight = 34f;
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

        /// <summary>OBJECTIVES kartının yüksekliği: başlık + satırlar + ilerleme çubuğu + dolgu.</summary>
        public static float ObjectivesHeight(int rowCount)
        {
            if (rowCount < 1) rowCount = 1;
            if (rowCount > ObjectivesMaxRows) rowCount = ObjectivesMaxRows;
            return ObjectivesPadding * 2f + ObjectivesTitleHeight + rowCount * ObjectivesRowHeight
                + 8f + ObjectivesBarHeight;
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
            int clamped = Mathf.Clamp(rows, 1, 5);
            float height = 56f + clamped * EventLogRowHeight + (clamped - 1) * 4f + 10f;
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
        /// FIX-7: mekân bağlamı ipucu kartı (sol alt, kompakt). Eski 860×226 krem
        /// kartın ölü alanı kaldırıldı; dioramanın sol alt köşesini daha az kapatır.
        /// </summary>
        public const float TutorialVenueBubbleWidth = 560f;
        public const float TutorialVenueBubbleHeight = 112f;
        public const float TutorialVenueBubbleLeft = 24f;
        public const float TutorialVenueBubbleBottom = 92f;

        public static Rect TutorialBubbleVenueCompactRect()
        {
            return TopLeftRect(TutorialVenueBubbleLeft,
                ReferenceHeight - TutorialVenueBubbleBottom - TutorialVenueBubbleHeight,
                TutorialVenueBubbleWidth, TutorialVenueBubbleHeight);
        }

        // --- Plan paneli (sağ panel) ve inşa modu çerçevesi (FIX-7) ---
        // SceneBuilder.Build: BuildPanelTopValue = HudBottomOffset(110) + 20 = 130.
        public const float PlanPanelLeft = 1920f - 16f - 520f; // 1384
        public const float PlanPanelTop = 130f;
        public const float PlanPanelBottomMargin = 96f;
        public const float PlanPanelWidth = 520f;
        public const float PlanPanelHeight = ReferenceHeight - PlanPanelBottomMargin - PlanPanelTop; // 854

        public static Rect PlanPanelRect()
        {
            return TopLeftRect(PlanPanelLeft, PlanPanelTop, PlanPanelWidth, PlanPanelHeight);
        }

        /// <summary>BUILD MODE kurdelesi (üst orta, HUD altı).</summary>
        public static Rect BuildRibbonRect()
        {
            return TopLeftRect(ReferenceWidth * 0.5f - 150f, 108f, 300f, 50f);
        }

        /// <summary>Alt aksiyon çubuğu (ROTATE/MOVE/SELL/UPKEEP/DONE), alt orta.</summary>
        public static Rect BuildActionBarRect()
        {
            return TopLeftRect(ReferenceWidth * 0.5f - 550f, ReferenceHeight - 16f - 72f, 1100f, 72f);
        }

        // --- Toast / bildirim paneli (BUG-R7-03) ---
        // Toast artık alt-orta alanda etkileşimli satırların üstüne binmez;
        // ekrana göre güvenli bir sabit köşede durur. Üç satırlık kuyruk
        // korunur (ToastView slotları bu dikdörtgenin içine yerleşir).
        public const int ToastSlotCount = 3;
        public const float ToastPadding = 12f;
        public const float ToastSlotSpacing = 4f;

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
