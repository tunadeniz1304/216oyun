using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Sokak mini masası modal yerleşimi (FIX-1 / VP7-06). 1180x800 panel ekran
    /// merkezli: (370,140)-(1550,940). Başlık bandı çerçevenin altın iç
    /// çizgisinin altında; tüm denetimler 1920x1080 içinde kesilmeden sığar.
    /// Hem StreetMiniTableView (çalışma anı) hem EditMode testleri kullanır.
    /// </summary>
    public static class StreetMiniTableLayout
    {
        public const float ScreenWidth = 1920f;
        public const float ScreenHeight = 1080f;
        public const float PanelWidth = 1180f;
        public const float PanelHeight = 800f;
        public const float PanelLeft = (ScreenWidth - PanelWidth) * 0.5f;   // 370
        public const float PanelTop = (ScreenHeight - PanelHeight) * 0.5f;   // 140

        public static UiLayoutRect PanelScreen
        {
            get { return new UiLayoutRect(PanelLeft, PanelTop, PanelWidth, PanelHeight); }
        }

        public static UiLayoutRect ToScreen(UiLayoutRect local)
        {
            return new UiLayoutRect(PanelLeft + local.X, PanelTop + local.Y, local.Width, local.Height);
        }

        public static readonly UiLayoutRect SafeContent = new UiLayoutRect(28f, 28f, 1124f, 744f);

        // GAMEART-1: başlık bandı altın çerçevenin (36 px) altından başlar; altın
        // kurdele üzerinde oyun adı (27 px), hemen altında küçük altın alt başlık
        // (14 px, ör. "3 CUPS · ONE PEARL"); bilgi satırı 94..116'da nefes alır.
        public static readonly UiLayoutRect HeaderBand = new UiLayoutRect(30f, 36f, 1120f, 54f);
        public static readonly UiLayoutRect Title = new UiLayoutRect(250f, 36f, 680f, 38f);
        // A11Y18-03: alt başlık 16 px; en uzun alt başlık ("HIGHER OR LOWER — BEAT THE
        // HOUSE") kutuya sığsın diye genişlik 400→420 (merkez sabit, kapatma düğmesine uzak).
        public static readonly UiLayoutRect Subtitle = new UiLayoutRect(350f, 74f, 420f, 16f);
        public static readonly UiLayoutRect CloseButton = new UiLayoutRect(1088f, 42f, 44f, 44f);
        public static readonly UiLayoutRect InfoText = new UiLayoutRect(30f, 94f, 1120f, 22f);
        public static readonly UiLayoutRect VisualRoot = new UiLayoutRect(30f, 126f, 1120f, 300f);
        public static readonly UiLayoutRect ResultBar = new UiLayoutRect(30f, 434f, 1120f, 44f);
        public static readonly UiLayoutRect ResultText = new UiLayoutRect(44f, 437f, 1092f, 38f);
        public static readonly UiLayoutRect BetMinusButton = new UiLayoutRect(30f, 488f, 56f, 56f);
        public static readonly UiLayoutRect BetText = new UiLayoutRect(96f, 488f, 180f, 56f);
        public static readonly UiLayoutRect BetPlusButton = new UiLayoutRect(286f, 488f, 56f, 56f);
        public static readonly UiLayoutRect StartHandButton = new UiLayoutRect(840f, 488f, 310f, 54f);
        public static readonly UiLayoutRect MaxBetText = new UiLayoutRect(42f, 555f, 398f, 28f);
        public static readonly UiLayoutRect CheatButton = new UiLayoutRect(840f, 554f, 310f, 52f);
        public static readonly UiLayoutRect CheatHintText = new UiLayoutRect(30f, 614f, 1120f, 30f);
        public static readonly UiLayoutRect ActionsRoot = new UiLayoutRect(30f, 654f, 1120f, 88f);
        public static readonly UiLayoutRect TimingBarRoot = new UiLayoutRect(30f, 650f, 1120f, 120f);
        public static readonly UiLayoutRect ReflexViewRoot = new UiLayoutRect(40f, 664f, 1100f, 42f);

        // GAMEART-1: 5 gerçek kumar fişi ($10/$25/$50/$100/$500). Düğme kutusu 80×56;
        // yuvarlak fiş yüzü 56×56 (bkz. MiniTableTheme.BetChip*), seçili fiş 4 px kalkar.
        public const int ChipCount = 5;
        public const float ChipWidth = 80f;
        public const float ChipHeight = 56f;
        public const float ChipGap = 8f;
        public const float ChipStartX = 356f;
        public const float ChipTop = 488f;
        public const float ChipIconSize = 36f;
        public const float ChipIconOffsetX = -24f;
        public const float ChipLabelFontSize = 18f;
        public const float ChipLabelFontSizeMin = 16f;

        public static UiLayoutRect ChipRect(int index)
        {
            return new UiLayoutRect(ChipStartX + index * (ChipWidth + ChipGap), ChipTop, ChipWidth, ChipHeight);
        }

        // Görsel kök içi (VisualRoot 1120x300) barbut tahmin düğmeleri.
        public static readonly UiLayoutRect UnderButton = new UiLayoutRect(225f, 232f, 320f, 60f);
        public static readonly UiLayoutRect OverButton = new UiLayoutRect(575f, 232f, 320f, 60f);

        // Üç kâğıt (03d): çuha üstü ipucu kupaların üstünde (y 3..33), kupalar
        // 52..248 bandında, işaretler 251..285 bandında; hiçbiri diğerinin üstüne binmez.
        public static readonly UiLayoutRect ShellPrompt = new UiLayoutRect(280f, 3f, 560f, 30f);
        public static readonly UiLayoutRect ShellCupsBand = new UiLayoutRect(0f, 52f, 1120f, 200f);
        public const float ShellPromptFontSize = 20f;
        public const float ShellPromptFontSizeMin = 18f;

        // FIX-20 / BUG-R10-04 + FIX-25 (r11) + FIX-25b (r14 / BUG-R14-04):
        // kupa tabanının altında koyu, yumuşak elips temas gölgesi. Çuha düz
        // yeşil olduğu ve doğrusal renk uzayında alfa daha zayıf okunduğu için
        // gölge kupa tabanından geniş (132x36) ve %35 siyah çekirdeklidir;
        // kupa yükselince (karıştırma lift 0..18 px) küçülür ve hafifçe solar.
        public const float ShellShadowWidth = 132f;
        public const float ShellShadowHeight = 36f;
        public const float ShellShadowOffsetY = -66f;
        public const float ShellShadowBaseAlpha = 0.35f;
        public const float ShellShadowCoreRatio = 0.60f;
        public const float ShellShadowLiftShrink = 0.30f;
        public const float ShellShadowLiftAlphaDrop = 0.10f;
        public const float ShellCupMaxLift = 18f;

        // FIX-25b (r14): üç kâğıt modalının alt bandını dolduran ikonlu
        // "Payouts / How to play" şeridi (4 sütun; yalnız ShellGame açıkken görünür).
        public static readonly UiLayoutRect ShellInfoStrip = new UiLayoutRect(30f, 654f, 1120f, 96f);
        public const float ShellInfoCellWidth = 280f;
        public const int ShellInfoColumnCount = 4;
        // A11Y18-04/03: üç kâğıt bilgi kartı değer/etiket 18 px (1080 tabanı).
        public const float ShellInfoValueFontSize = 18f;
        public const float ShellInfoLabelFontSize = 18f;
        public const float ShellInfoIconSize = 32f;
        public const float ShellInfoIconFontSize = 18f;
        public static readonly string[] ShellInfoValues =
        {
            "3 CUPS", "Pays " + HudTextFormatter.FormatTimes(3.15f),
            "Pays " + HudTextFormatter.FormatTimes(0f), "CHEAT"
        };
        // HCI18-36: CHEAT kartı yalnız amacı söyler ("Mark the cup"); tam dizi/komut
        // tek yerde, üst ipucu satırında (StreetPlayPanel.CheatHintText) verilir.
        public static readonly string[] ShellInfoLabels =
        {
            "Pick one cup", "Right cup", "Wrong cup", "Mark the cup"
        };
        public static readonly string[] ShellInfoIconSymbols =
        {
            "1", "+", "-", "!"
        };

        public static UiLayoutRect ShellInfoCellRect(int index)
        {
            int clamped = Mathf.Clamp(index, 0, ShellInfoColumnCount - 1);
            return new UiLayoutRect(
                ShellInfoStrip.X + clamped * ShellInfoCellWidth,
                ShellInfoStrip.Y, ShellInfoCellWidth, ShellInfoStrip.Height);
        }

        public static float ShellShadowScaleForLift(float lift)
        {
            float t = Mathf.Clamp01(lift / ShellCupMaxLift);
            return 1f - ShellShadowLiftShrink * t;
        }

        public static float ShellShadowAlphaForLift(float lift)
        {
            float t = Mathf.Clamp01(lift / ShellCupMaxLift);
            return ShellShadowBaseAlpha - ShellShadowLiftAlphaDrop * t;
        }

        // FIX-22 (r10 VP10-04): R-13 kompozisyonu — çuha üstünde ipucu şeridi
        // (solda soru, sağda pot), solda deste, ortada büyük açık kart + sıradaki
        // kart (altın ok rozetiyle bağlı), sağda 2×2 fiş rafı (seçili fiş altın
        // halkalı) ve kart altı etiketleri. Rect'ler VisualRoot-yerel (0..1120,
        // 0..300) SOL-ÜST orijinlidir. Yalnız görsel yerleşim; oyun mantığı yok.
        public const float HiLoPromptX = 14f;
        public const float HiLoPromptY = 10f;
        public const float HiLoPromptWidth = 1092f;
        public const float HiLoPromptHeight = 34f;
        public static readonly UiLayoutRect HiLoPromptStrip = new UiLayoutRect(
            HiLoPromptX, HiLoPromptY, HiLoPromptWidth, HiLoPromptHeight);
        public static readonly UiLayoutRect HiLoPromptIdleRect = new UiLayoutRect(28f, HiLoPromptY, 1064f, HiLoPromptHeight);
        public static readonly UiLayoutRect HiLoPromptActiveRect = new UiLayoutRect(28f, HiLoPromptY, 720f, HiLoPromptHeight);
        public static readonly UiLayoutRect HiLoPotRect = new UiLayoutRect(756f, HiLoPromptY, 340f, HiLoPromptHeight);
        public const string HiLoPromptIdleText = "Higher or Lower? Pick a chip · START HAND";
        public const string HiLoPromptActiveText = "Higher or Lower? Ace is low.";

        public const float HiLoCardWidth = 146f;
        public const float HiLoCardHeight = 204f;
        public const float HiLoCardTop = 50f;
        public const float HiLoOpenCardCenterX = 390f;
        public const float HiLoNextCardCenterX = 650f;
        public const float HiLoOpenSlotWidth = 154f;
        public const float HiLoOpenSlotHeight = 212f;
        public const float HiLoCardLabelWidth = 240f;
        public const float HiLoCardLabelHeight = 28f;
        public const float HiLoCardLabelTop = 262f;
        public const float HiLoLabelWidth = HiLoCardLabelWidth;
        public const float HiLoLabelHeight = HiLoCardLabelHeight;
        public const float HiLoArrowSize = 44f;

        public static readonly UiLayoutRect HiLoOpenCardSlot = new UiLayoutRect(
            HiLoOpenCardCenterX - HiLoCardWidth * 0.5f, HiLoCardTop, HiLoCardWidth, HiLoCardHeight);
        public static readonly UiLayoutRect HiLoNextCardSlot = new UiLayoutRect(
            HiLoNextCardCenterX - HiLoCardWidth * 0.5f, HiLoCardTop, HiLoCardWidth, HiLoCardHeight);
        public static readonly UiLayoutRect HiLoOpenSlotFrameRect = new UiLayoutRect(
            HiLoOpenCardCenterX - HiLoOpenSlotWidth * 0.5f, HiLoCardTop - 4f,
            HiLoOpenSlotWidth, HiLoOpenSlotHeight);
        public const float HiLoOpenSlotTop = HiLoCardTop - 4f;
        public static readonly UiLayoutRect HiLoOpenLabelRect = new UiLayoutRect(
            HiLoOpenCardCenterX - HiLoCardLabelWidth * 0.5f, HiLoCardLabelTop,
            HiLoCardLabelWidth, HiLoCardLabelHeight);
        public static readonly UiLayoutRect HiLoNextLabelRect = new UiLayoutRect(
            HiLoNextCardCenterX - HiLoCardLabelWidth * 0.5f, HiLoCardLabelTop,
            HiLoCardLabelWidth, HiLoCardLabelHeight);
        public static readonly UiLayoutRect HiLoArrowRect = new UiLayoutRect(498f, 130f, HiLoArrowSize, HiLoArrowSize);

        // Sol deste: 3 kartlık yelpaze + "Deck" etiketi.
        public const float HiLoDeckCenterX = 130f;
        public const float HiLoDeckCenterY = 146f;
        public const float HiLoDeckCardWidth = 84f;
        public const float HiLoDeckCardHeight = 118f;
        public const int HiLoDeckCardCount = 3;
        public const float HiLoDeckFanGapX = 9f;
        public const float HiLoDeckFanGapY = 3f;
        public const float HiLoDeckFanAngle = 7f;
        public static readonly UiLayoutRect HiLoDeckRect = new UiLayoutRect(68f, 72f, 124f, 148f);
        public static readonly UiLayoutRect HiLoDeckLabelRect = new UiLayoutRect(
            60f, HiLoCardLabelTop, 140f, HiLoCardLabelHeight);

        // Sağ fiş rafı: 314×236 lacivert-altın tepsi, başlık + 2×2 fiş hücresi.
        public const float HiLoRailX = 792f;
        public const float HiLoRailTop = 52f;
        public const float HiLoRailWidth = 314f;
        public const float HiLoRailHeight = 236f;
        public static readonly UiLayoutRect HiLoRailRect = new UiLayoutRect(
            HiLoRailX, HiLoRailTop, HiLoRailWidth, HiLoRailHeight);
        public static readonly UiLayoutRect HiLoRailTitleRect = new UiLayoutRect(802f, 58f, 294f, 26f);
        public const int HiLoRailChipCount = 5;
        public const float HiLoRailChipSize = 48f;
        public const float HiLoRailSelectedRingSize = 64f;
        public const float HiLoRailGridX = 802f;
        public const float HiLoRailGridY = 90f;
        public const float HiLoRailCellWidth = 96f;
        public const float HiLoRailCellHeight = 72f;
        public const float HiLoRailCellGapX = 8f;
        public const float HiLoRailCellGapY = 10f;
        public const float HiLoRailChipTop = 4f;
        public const float HiLoRailLabelTop = 52f;
        public const float HiLoRailLabelHeight = 20f;
        // V66: raf pasif bilgi göstergesidir; tıklanabilir tek seçici alttaki
        // 5'li fiş sırasıdır. Aynı set ve aynı seçim durumu kullanılır.
        public static readonly int[] HiLoRailChipValues = { 10, 25, 50, 100, 500 };
        public static readonly string[] HiLoRailChipLabels = { "$10", "$25", "$50", "$100", "$500" };

        public static UiLayoutRect HiLoRailCellRect(int index)
        {
            int clamped = Mathf.Clamp(index, 0, HiLoRailChipCount - 1);
            int row = clamped / 3;
            int col = clamped % 3;
            int rowCount = row == 0 ? 3 : 2;
            float rowWidth = rowCount * HiLoRailCellWidth + (rowCount - 1) * HiLoRailCellGapX;
            float rowX = HiLoRailGridX + (HiLoRailWidth - (HiLoRailGridX - HiLoRailX) - rowWidth) * 0.5f;
            return new UiLayoutRect(
                rowX + col * (HiLoRailCellWidth + HiLoRailCellGapX),
                HiLoRailGridY + row * (HiLoRailCellHeight + HiLoRailCellGapY),
                HiLoRailCellWidth, HiLoRailCellHeight);
        }

        public static UiLayoutRect HiLoRailChipRect(int index)
        {
            UiLayoutRect cell = HiLoRailCellRect(index);
            return new UiLayoutRect(
                cell.X + (HiLoRailCellWidth - HiLoRailChipSize) * 0.5f,
                cell.Y + HiLoRailChipTop, HiLoRailChipSize, HiLoRailChipSize);
        }

        public static UiLayoutRect HiLoRailChipLabelRect(int index)
        {
            UiLayoutRect cell = HiLoRailCellRect(index);
            return new UiLayoutRect(cell.X + 4f, cell.Y + HiLoRailLabelTop, HiLoRailCellWidth - 8f,
                HiLoRailLabelHeight);
        }

        /// <summary>Bahse göre rafda altın halkayla seçili fişin indeksi (alt sırayla tek kaynak).</summary>
        public static int SelectedRailChipIndex(int bet)
        {
            return MiniTableTheme.SelectedBetChipIndex(bet);
        }

        /// <summary>V66: pre-hand dahil START HAND butonu hiçbir durumda gizlenmez.</summary>
        public static bool StartHandButtonVisible(bool editable)
        {
            return true;
        }

        // Hi-Lo ipucu/raf/düğme yazı boyutları (tümü >= 16 px).
        public const float HiLoPromptFontSize = 20f;
        public const float HiLoPromptFontSizeMin = 18f;
        public const float HiLoPotFontSize = 20f;
        public const float HiLoPotFontSizeMin = 18f;
        public const float HiLoRailTitleFontSize = 18f;
        public const float HiLoRailTitleFontSizeMin = 16f;
        public const float HiLoRailChipLabelFontSize = 16f;
        public const float HiLoRailChipLabelFontSizeMin = 16f;
        public const float HiLoDeckLabelFontSize = 18f;
        public const float HiLoDeckLabelFontSizeMin = 16f;
        public const float HiLoOpenSubLabelFontSize = 16f;
        public const float HiLoOpenCaptionFontSize = 20f;
        public const float HiLoGuideFontSize = 18f;
        public const float HiLoGuideFontSizeMin = 16f;

        // El içi aksiyon düğmeleri (Higher/Lower/Cash out): ferah 3 sütun.
        public const float ActionButtonHeight = 64f;
        public const float ActionButtonHeightRoll = 58f;
        public const float ActionButtonGap = 14f;
        public const float ActionButtonWidthSingle = 320f;
        public const float ActionButtonWidthTwo = 420f;
        public const float ActionButtonWidthThree = 360f;
        public const float ActionButtonRollWidth = 300f;
        public const float ActionsRootWidth = 1120f;
        public const float ActionsRootHeight = 88f;

        public static UiLayoutRect ActionButtonRect(int index, int count, bool isRoll)
        {
            if (count <= 0) return new UiLayoutRect(0f, 0f, 0f, 0f);
            if (isRoll && count == 1)
                return new UiLayoutRect((ActionsRootWidth - ActionButtonRollWidth) * 0.5f, 15f,
                    ActionButtonRollWidth, ActionButtonHeightRoll);
            float width = count == 1 ? ActionButtonWidthSingle
                : count == 2 ? ActionButtonWidthTwo : ActionButtonWidthThree;
            float gap = ActionButtonGap;
            float total = count * width + (count - 1) * gap;
            if (total > ActionsRootWidth)
            {
                width = (ActionsRootWidth - (count - 1) * gap) / count;
                total = ActionsRootWidth;
            }
            float x = (ActionsRootWidth - total) * 0.5f + index * (width + gap);
            float y = (ActionsRootHeight - ActionButtonHeight) * 0.5f;
            return new UiLayoutRect(x, y, width, ActionButtonHeight);
        }

        // Boş (el öncesi) Hi-Lo masasının alt kılavuz şeridi: 3 adım kapsülü.
        public const float HiLoGuideX = 30f;
        public const float HiLoGuideTop = 654f;
        public const float HiLoGuideWidth = 1120f;
        public const float HiLoGuideHeight = 88f;
        public const float HiLoGuidePillHeight = 60f;
        public const float HiLoGuidePillGap = 14f;
        public static readonly string[] HiLoGuideSteps =
        {
            "1  Pick a chip", "2  Press START HAND", "3  Call Higher or Lower"
        };

        public static UiLayoutRect HiLoGuidePillRect(int index)
        {
            float width = (HiLoGuideWidth - 2f * HiLoGuidePillGap) / 3f;
            return new UiLayoutRect(
                HiLoGuideX + index * (width + HiLoGuidePillGap),
                HiLoGuideTop + (HiLoGuideHeight - HiLoGuidePillHeight) * 0.5f,
                width, HiLoGuidePillHeight);
        }

        // Yazı boyutları
        public const float TitleFontSize = 27f;
        public const float TitleFontSizeMin = 22f;
        // A11Y18-03/04: alt başlık 14→16, bilgi satırı 20→18 taban (1080).
        public const float SubtitleFontSize = 16f;
        public const float CloseFontSize = 20f;
        public const float InfoFontSize = 18f;
        public const float InfoFontSizeMin = 18f;
        public const float ResultFontSize = 22f;
        public const float ResultFontSizeMin = 18f;
        public const float BetFontSize = 28f;
        public const float MaxBetFontSize = 18f;
        public const float MaxBetFontSizeMin = 18f;
        public const float CheatFontSize = 22f;
        public const float CheatHintFontSize = 20f;
        public const float CheatHintFontSizeMin = 18f;
        public const float GuessFontSize = 24f;
        public const float GuessFontSizeMin = 18f;
        public const float ActionFontSize = 24f;
        public const float ActionFontSizeRoll = 24f;
        public const float ActionFontSizeMin = 18f;
        public const float CardLabelFontSize = 22f;
        public const float CardLabelFontSizeMin = 18f;

        public static readonly UiLayoutRect[] ContentBands =
        {
            HeaderBand, VisualRoot, ResultBar,
            BetMinusButton, BetPlusButton,
            ChipRect(0), ChipRect(1), ChipRect(2), ChipRect(3), ChipRect(4),
            StartHandButton, CheatButton, ActionsRoot, ShellInfoStrip
        };

        public static float ContentCoverageRatio()
        {
            float covered = 0f;
            for (int i = 0; i < ContentBands.Length; i++) covered += ContentBands[i].Area;
            return covered / (PanelWidth * PanelHeight);
        }

        public static float EmptySpaceRatio()
        {
            return 1f - ContentCoverageRatio();
        }
    }

    /// <summary>GAMEART-1 ui_tbl_* tema sprite'ları (SceneBuilder.FillStreetTableSprites doldurur).</summary>
    [Serializable]
    public class MiniTableSpriteSet
    {
        public Sprite ModalBg;
        public Sprite HeaderRibbon;
        public Sprite WoodPanel;
        public Sprite FeltPanel;
        public Sprite SpotGlow;
        public Sprite RailBand;
        public Sprite Plaque;
        public Sprite InfoCard;
        public Sprite BtnGreen;
        public Sprite BtnRed;
        public Sprite BtnGold;
        public Sprite BtnNavy;
        public Sprite BtnRound;
        public Sprite CloseBtn;
        public Sprite ChipBlue;
        public Sprite ChipRed;
        public Sprite ChipGreen;
        public Sprite ChipBlack;
        public Sprite ChipGold;
        public Sprite ChipRing;
        public Sprite ChipCream;
        public Sprite ShellCup;
        public Sprite ShellCupEmpty;
        public Sprite Pearl;
        public Sprite DiceTray;
        public Sprite HiloTray;
        public Sprite IconPlay;
        public Sprite IconKeyboard;
        public Sprite Spark;
        public Sprite GoldBurst;
        public Sprite RedVignette;
    }

    /// <summary>
    /// Sokak mini masası (H-03/H-06/H-07/H-09): ortalanmış modal masa; oyuna göre
    /// açık kart + sıradaki kartın arkası (Hi-Lo), iki zar (barbut), üç kupa
    /// (üç kâğıt, basit karıştırma tween'iyle) veya iki kart (yüksek kart)
    /// görselleşir. Oturum mantığı StreetPlayPanel'dedir; bu görünüm yalnızca
    /// sprite/metin durumunu boyar ve tahmin seçimlerini yayımlar.
    /// Kart dizisi: suit sırası Spades,Hearts,Diamonds,Clubs × rütbe 1..13
    /// (SceneBuilder, Art/Cards dosya adlarından bu sırayla doldurur).
    /// GAMEART-1: ahşap masa + koyu yeşil çuha + altın çerçeve + gerçek fişler.
    /// </summary>
    public class StreetMiniTableView : MonoBehaviour
    {
        // SceneBuilder doldurur (dizi sırası sınıf yorumunda).
        [SerializeField] private Sprite[] _cardSprites;
        [SerializeField] private Sprite _cardBackSprite;
        [SerializeField] private Sprite[] _diceFaceSprites;
        [SerializeField] private Sprite _cupSprite;
        // INT-STREET / P12: kupa kaldırma/kırılma/patlama 6 kareli FX dizisi ve
        // P10 köşe sahneleri (mini masa modalı açılırken arka perde).
        [SerializeField] private Sprite[] _shellCupFxSprites;
        [SerializeField] private Sprite _cornerHiLoSprite;
        [SerializeField] private Sprite _cornerCrapsSprite;
        [SerializeField] private Sprite _cornerShellSprite;
        [SerializeField] private Sprite _cornerHighCardSprite;
        [SerializeField] private MiniTableSpriteSet _themeSprites = new MiniTableSpriteSet();

        public event Action<string> CrapsGuessSelected;
        public event Action<int> CupClicked;
        public event Action<int> ChipSelected;

        private GameObject _root;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _infoText;
        private TextMeshProUGUI _resultText;
        private TextMeshProUGUI _betText;
        private TextMeshProUGUI _maxBetText;
        private TextMeshProUGUI _cheatHintText;

        private GameObject _hiLoVisual;
        private Image _openCardImage;
        private Outline _openCardOutline;
        private Image _openCardGlow;
        private JuiceFlash _openCardGlowFlash;
        private bool _diceResultHighlight;
        private Image _nextCardImage;
        private TextMeshProUGUI _openCardLabel;
        private TextMeshProUGUI _nextCardLabel;
        private TextMeshProUGUI _potText;

        private GameObject _crapsVisual;
        private Image _dice1Image;
        private Image _dice2Image;
        private TextMeshProUGUI _diceSumText;
        private Image _underImage;
        private Image _overImage;
        private GuessButtonSkin _underSkin;
        private GuessButtonSkin _overSkin;
        private TextMeshProUGUI _underLabel;
        private TextMeshProUGUI _overLabel;
        private string _lastGuess = "";

        private GameObject _shellVisual;
        private TextMeshProUGUI _shellPromptText;
        private Button[] _cupButtons;
        private RectTransform[] _cupRects;
        private Vector2[] _cupBasePositions;
        private Image[] _cupMarks;
        private Image[] _cupShadows;
        private Vector2[] _cupShadowBasePositions;
        private bool _shuffling;
        private float _shuffleSeconds;
        private bool _cupsPlayable;

        private GameObject _highVisual;
        private Image _playerCardImage;
        private Image _drawnCardImage;
        private TextMeshProUGUI _playerCardLabel;
        private TextMeshProUGUI _drawnCardLabel;

        private GameObject _shellInfoStrip;
        private GameObject _shellInfoContent;
        private Transform _timingBarRoot;
        private bool _isShellKind;
        private static Sprite _shellShadowSprite;

        private GameObject _hiLoOpenPlaceholder;
        private GameObject _hiLoDeck;
        private GameObject _hiLoRail;
        private GameObject _hiLoPromptStrip;
        private TextMeshProUGUI _hiLoPromptText;
        private GameObject _hiLoArrow;
        private GameObject _hiLoIdleGuide;
        private Image[] _hiLoRailCells;
        private Image[] _hiLoRailRings;
        private TextMeshProUGUI[] _hiLoRailLabels;
        private int _selectedRailChipIndex;

        // GAMEART-1 tema düğümleri ve animasyon durumu.
        private bool _themeBuilt;
        private GameKind _currentKind = GameKind.HiLo;
        private Image _tblRibbon;
        private TextMeshProUGUI _subtitleText;
        private Image _spotGlow;
        private Image _winBurst;
        private JuiceFlash _winBurstFlash;
        private Image _lossVignette;
        private JuiceFlash _lossVignetteFlash;
        private TableParticleFx _particleFx;
        private Image _maxBetChip;
        private Image _cupPearl;
        private Image _cupPearlGlow;
        private Image[] _cupImages;
        private Sprite _baseCupSprite;
        private bool _shellRevealFxActive;
        private bool _shellRevealFxCorrect;
        private int _shellRevealFxStep;
        private float _shellRevealFxTimer;
        private int _shellRevealFxCupIndex = -1;
        private Image _cornerBackdrop;
        private Image[] _cupShadowCores;
        private bool[] _cupHovered;
        private float[] _cupLift;
        private float[] _cupLiftTarget;
        private float[] _cupTilt;
        private float[] _cupTiltTarget;
        private float[] _cupShakeRemaining;
        private int _lastClickedCup = -1;
        private int _cupMarkPosition = -1;
        private bool _revealDone;
        private string _lastResultText = "";
        private bool _lastResultFavourable = true;
        private Image[] _betChipRings;
        private Image[] _betChipGlows;
        private Image[] _betChipFaces;
        private RectTransform[] _betChipVisuals;
        private int _selectedBetChipIndex;
        private Image _diceTray;
        private Image _dice1Shadow;
        private Image _dice2Shadow;
        private Image _diceSumGlow;
        private JuiceFlash _diceSumGlowFlash;
        private bool _dicePopActive;
        private float _dicePopElapsed;
        private const float SpotBaseAlpha = 0.16f;

        // UiTheme tek kaynağı (FIX-1: krem/lacivert tutarlılığı).
        private static readonly Color StreetWood = UiTheme.Wood600;
        private static readonly Color StreetWoodDark = new Color32(0x5A, 0x3E, 0x2A, 0xFF);
        private static readonly Color StreetFelt = UiTheme.Felt700;
        private static readonly Color StreetGold = UiTheme.Gold400;
        private static readonly Color StreetGoldBorder = UiTheme.GoldBorder;
        private static readonly Color StreetNavy = UiTheme.Navy900;
        private static readonly Color StreetRow = UiTheme.Navy700;
        private static readonly Color StreetInk = UiTheme.Ink900;
        private static readonly Color StreetCream = UiTheme.Cream100;
        private static readonly Color StreetSuccess = UiTheme.Green500;
        private static readonly Color StreetDanger = UiTheme.Red600;
        private static readonly Color StreetSuccessText = UiTheme.ModalSuccess;
        private static readonly Color StreetDangerText = UiTheme.ModalDanger;

        // FIX-13 / BUG-R9-03: $10 fişi geçici (placeholder) görsel paleti.
        // Mevcut chip_stack_25/50/100 paletinden türetilmiş mavi gövdeli fiş:
        // #4A6FA5 gövde + beyaz kenar blokları; değer etiketi krem düğmede koyu mürekkep.
        public static readonly Color ChipFallbackBodyColor = new Color32(0x4A, 0x6F, 0xA5, 0xFF);
        public static readonly Color ChipFallbackEdgeColor = new Color32(0xFF, 0xFF, 0xFF, 0xFF);

        /// <summary>
        /// Birincil fiş sprite'ı yoksa ya da placeholder (ör. 9 KB opak chip_stack_10_a)
        /// ise renkli geçici fiş kurulur; gerçek asset gelince birincil otomatik döner.
        /// </summary>
        public static bool UseChipFallback(bool primarySpriteAvailable, bool primaryIsPlaceholder)
        {
            return !primarySpriteAvailable || primaryIsPlaceholder;
        }

        // FIX-13 / VP8-17: aksiyon düğmesi renk çiftleri (metin/zemin ≥ 4.5:1).
        public static Color ActionButtonBackground(string label)
        {
            string lower = (label ?? "").ToLowerInvariant();
            Color color;
            if (lower.Contains("lower")) color = UiTheme.Red600;
            else if (lower.Contains("cash")) return UiTheme.Gold400;
            else if (lower.Contains("higher") || lower.Contains("roll")) color = UiTheme.Green500;
            else return UiTheme.Navy700;
            // A11Y18-08: renk korlugu paleti yesil/kirmizi aksiyonlarini mavi/turuncuya cevirir.
            return A11ySettings.Colorblind ? UiA11y.MapColor(color) : color;
        }

        public static Color ActionButtonForeground(string label)
        {
            string lower = (label ?? "").ToLowerInvariant();
            if (lower.Contains("lower")) return UiTheme.Cream100;
            if (lower.Contains("cash")) return UiTheme.Ink900;
            if (lower.Contains("higher") || lower.Contains("roll")) return UiTheme.Ink900;
            return UiTheme.Cream100;
        }

        public static readonly Color ActionIdleBorderColor = new Color(UiTheme.GoldBorder.r, UiTheme.GoldBorder.g, UiTheme.GoldBorder.b, 0.65f);
        public static readonly Color ActionHighlightBorderColor = UiTheme.Amber300;
        public const float ActionIdleBorderWidth = 1.5f;
        public const float ActionHighlightBorderWidth = 3f;

        // HCI18-11 / A11Y18-04: START HAND artık gloss sprite'sız DÜZ gövde kullanır.
        // Aktif: düz koyu yeşil #1B6E45 + Cream100 = 5.53:1 (24 bold büyük eşiği
        // rahat aşar). Pasifken (el açık/limit/kilit) yeşil aktif gibi görünmez:
        // desatüre koyu yeşil-gri zemin (Green500 × tint = #354A49) + açık gri
        // etiket (6.86:1). CHEAT de gloss şeridi metnin arkasından geçmeyen düz
        // koyu kırmızı #8E2A26 üzerine Cream100 (7.41:1) kullanır.
        public static readonly Color StartHandActiveForeground = UiTheme.Cream100;
        public static readonly Color StartHandActiveBodyColor = UiTheme.Green700;
        public static readonly Color CheatActiveBodyColor = UiTheme.Red700;
        public static readonly Color DisabledActionForeground = UiTheme.Hex("D5DDE3");
        public static readonly Color DisabledGreenTint = new Color(0.72f, 0.42f, 0.68f, 0.80f);
        public static readonly Color StartHandDisabledBodyColor = new Color(
            UiTheme.Green500.r * DisabledGreenTint.r,
            UiTheme.Green500.g * DisabledGreenTint.g,
            UiTheme.Green500.b * DisabledGreenTint.b, 1f);

        // Kupalar yalnız "Pick a cup" anında tıklanır; geri kalan zamanda (boşta,
        // karıştırma, açılış) Button varsayılan disabledColor'ı (alfa 0.5) kupaları
        // cam gibi yarı saydam gösteriyordu. Devre dışı ton tam opak kalır.
        public static readonly Color CupDisabledTint = Color.white;

        public const string StartHandLabel = "START HAND";
        public const string HandInProgressLabel = "HAND IN PROGRESS";
        /// <summary>A11Y18-04: pasif aksiyon etiketi ön eki (ör. "Locked · Roll dice").</summary>
        public const string LockedActionPrefix = "Locked · ";

        // HCI18-14: Barbut seçim düğmeleri ödeme oranını kendi üzerinde taşır.
        public static readonly string CrapsUnderLabel = "Under 7 · " + HudTextFormatter.FormatPays(2f);
        public static readonly string CrapsOverLabel = "Over 7 · " + HudTextFormatter.FormatPays(2f);

        // V60: üç kâğıt masa ipucu durumları tek kaynaktan; sonuçtan sonra eski
        // "Pick a cup to lift." metni kalmaz. HCI18-13: el öncesi/boşta ipucu
        // "Choose a bet and press START HAND."; kupa kaldırma yalnız el içinde.
        public const string ShellIdlePrompt = "Choose a bet and press START HAND.";
        public const string ShellShufflePrompt = "Watch the cups...";
        public const string ShellPickPrompt = "Pick a cup to lift.";
        public const string ShellCaughtPrompt = "Caught! Hand voided.";

        /// <summary>V60: sonuçtan sonra kupa/inci durumunu açıkça söyleyen taze ipucu.</summary>
        public static string ShellOutcomePrompt(bool correct, int position)
        {
            int cup = Mathf.Clamp(position, 0, MiniTableTheme.CupCount - 1) + 1;
            return correct
                ? "You picked the pearl! Cup " + cup + " pays."
                : "Empty cup — the pearl was under cup " + cup + ".";
        }

        private string _startHandBlockedLabel = "";

        public static Color GuessBackground(bool selected)
        {
            return selected ? UiTheme.Gold400 : UiTheme.Cream100;
        }

        /// <summary>Barbut tahmin düğmesinin prefab'daki (seçili değil) görünümü.</summary>
        public struct GuessButtonSkin
        {
            public Sprite Sprite;
            public Image.Type Type;
            public float PixelsPerUnit;
            public bool Captured;

            public static GuessButtonSkin Capture(Image image)
            {
                if (image == null) return new GuessButtonSkin();
                return new GuessButtonSkin
                {
                    Sprite = image.sprite,
                    Type = image.type,
                    PixelsPerUnit = image.pixelsPerUnitMultiplier,
                    Captured = true,
                };
            }
        }

        /// <summary>
        /// Seçili tahmin altın sprite'a geçer, seçili olmayan kendi krem sprite'ına döner.
        /// Eskiden seçilmeyen düğme yalnız renk alıyordu; temada krem sprite olmadığı için
        /// bir kez altına dönen düğme altında kalıyor, iki tahmin birden seçili görünüyordu.
        /// </summary>
        public static void ApplyGuessSkin(Image image, bool selected, Sprite goldSprite, GuessButtonSkin baseSkin)
        {
            if (image == null) return;
            if (selected && goldSprite != null)
            {
                image.sprite = goldSprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f;
                image.color = Color.white;
                return;
            }
            if (baseSkin.Captured)
            {
                image.sprite = baseSkin.Sprite;
                image.type = baseSkin.Type;
                image.pixelsPerUnitMultiplier = baseSkin.PixelsPerUnit;
            }
            image.color = GuessBackground(selected);
        }

        public static Color GuessForeground(bool selected)
        {
            return UiTheme.Ink900;
        }

        public static Color ResultForeground(bool favourable)
        {
            return favourable ? UiTheme.ModalSuccess : UiTheme.ModalDanger;
        }

        /// <summary>A11Y18-04: bilgi satırı koyu zemin üzerinde Light100 (#EAF0F4, ≥10:1).</summary>
        public static Color InfoForeground { get { return UiTheme.Light100; } }
        public static Color TitleForeground { get { return UiTheme.Light100; } }

        private Transform _actionsRoot;
        private Transform _visualRoot;
        private string _actionsSignature = "";
        private bool _viewSkinApplied;
        private bool _initialized;
        // PT263-01: masa kapatma hattı. CloseButton'ın onClick'i StreetPlayPanel.Awake'te
        // runtime bağlanır; Esc/panel dışı tıklama aynı hattı RequestClose üzerinden tetikler.
        private Button _closeButton;
        private MiniTableBackdropRelay _backdropRelay;
        // PT263-03: fiş rayı elde düzenlenebilir mi (el açıkken false).
        private bool _betEditable = true;

        private void Awake()
        {
            EnsureInitialized();
        }

        // MiniTableRoot prefab'da inaktif kaydedilirse Awake ertelenir ve _root
        // null kalir; ShowFor/Hide ilk cagridan tembel kurulum yapar (QA r5).
        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _root = transform.parent != null ? transform.parent.gameObject : gameObject;
            _titleText = UiLookup.FindText(transform, "TitleText");
            _infoText = UiLookup.FindText(transform, "InfoText");
            _resultText = UiLookup.FindText(transform, "ResultText");
            _betText = UiLookup.FindText(transform, "BetText");
            _maxBetText = UiLookup.FindText(transform, "MaxBetText");
            _cheatHintText = UiLookup.FindText(transform, "CheatHintText");

            _hiLoVisual = UiLookup.FindObject(transform, "HiLoVisual");
            _openCardImage = UiLookup.FindImage(transform, "HiLoVisual/OpenCardImage");
            _nextCardImage = UiLookup.FindImage(transform, "HiLoVisual/NextCardImage");
            _openCardLabel = UiLookup.FindText(transform, "HiLoVisual/OpenCardLabel");
            _nextCardLabel = UiLookup.FindText(transform, "HiLoVisual/NextCardLabel");
            _potText = UiLookup.FindText(transform, "HiLoVisual/PotText");

            _crapsVisual = UiLookup.FindObject(transform, "CrapsVisual");
            _dice1Image = UiLookup.FindImage(transform, "CrapsVisual/Dice1Image");
            _dice2Image = UiLookup.FindImage(transform, "CrapsVisual/Dice2Image");
            _diceSumText = UiLookup.FindText(transform, "CrapsVisual/DiceSumText");
            _underImage = UiLookup.FindImage(transform, "CrapsVisual/UnderButton");
            _overImage = UiLookup.FindImage(transform, "CrapsVisual/OverButton");
            _underLabel = _underImage != null ? UiLookup.FindText(_underImage.transform, "Label") : null;
            _overLabel = _overImage != null ? UiLookup.FindText(_overImage.transform, "Label") : null;
            UiLookup.SetText(_underLabel, CrapsUnderLabel);
            UiLookup.SetText(_overLabel, CrapsOverLabel);
            _underSkin = GuessButtonSkin.Capture(_underImage);
            _overSkin = GuessButtonSkin.Capture(_overImage);
            EnsureStreetJuice();
            WireButton("CrapsVisual/UnderButton", delegate { if (CrapsGuessSelected != null) CrapsGuessSelected(StreetCrapsSession.GuessUnder); });
            WireButton("CrapsVisual/OverButton", delegate { if (CrapsGuessSelected != null) CrapsGuessSelected(StreetCrapsSession.GuessOver); });

            _shellVisual = UiLookup.FindObject(transform, "ShellVisual");
            _shellPromptText = UiLookup.FindText(transform, "ShellVisual/ShellPromptText");
            _cupButtons = new Button[3];
            _cupRects = new RectTransform[3];
            _cupImages = new Image[3];
            _cupBasePositions = new Vector2[3];
            _cupMarks = new Image[3];
            _cupShadows = new Image[3];
            _cupShadowCores = new Image[3];
            _cupShadowBasePositions = new Vector2[3];
            _cupHovered = new bool[3];
            _cupLift = new float[3];
            _cupLiftTarget = new float[3];
            _cupTilt = new float[3];
            _cupTiltTarget = new float[3];
            _cupShakeRemaining = new float[3];
            Sprite cupSprite = _cupSprite != null ? _cupSprite
                : (_themeSprites != null ? _themeSprites.ShellCup : null);
            _baseCupSprite = cupSprite;
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                _cupButtons[i] = UiLookup.FindComponent<Button>(transform, "ShellVisual/CupButton" + i);
                Image cupImage = UiLookup.FindImage(transform, "ShellVisual/CupButton" + i);
                _cupImages[i] = cupImage;
                if (cupImage != null)
                {
                    if (cupSprite != null) cupImage.sprite = cupSprite;
                    cupImage.preserveAspect = true;
                    cupImage.raycastTarget = true;
                    cupImage.rectTransform.localScale = Vector3.one;
                    cupImage.rectTransform.localRotation = Quaternion.identity;
                    cupImage.rectTransform.sizeDelta = new Vector2(MiniTableTheme.CupWidth, MiniTableTheme.CupHeight);
                    cupImage.rectTransform.anchoredPosition = new Vector2(MiniTableTheme.CupCenterX[i],
                        MiniTableTheme.CupCenterOffsetY);
                    _cupRects[i] = cupImage.rectTransform;
                    _cupBasePositions[i] = cupImage.rectTransform.anchoredPosition;
                    TablePointerRelay relay = cupImage.GetComponent<TablePointerRelay>();
                    if (relay == null) relay = cupImage.gameObject.AddComponent<TablePointerRelay>();
                    relay.HoverChanged = delegate(bool on) { _cupHovered[index] = on; };
                }
                if (_cupButtons[i] != null)
                {
                    ColorBlock cupColors = _cupButtons[i].colors;
                    cupColors.disabledColor = CupDisabledTint;
                    _cupButtons[i].colors = cupColors;
                    _cupButtons[i].onClick.AddListener(delegate { OnCupButtonClicked(index); });
                }
                _cupMarks[i] = UiLookup.FindImage(transform, "ShellVisual/CupMark" + i);
                if (_cupMarks[i] != null)
                {
                    _cupMarks[i].gameObject.SetActive(false);
                    if (_themeSprites != null && _themeSprites.Spark != null) _cupMarks[i].sprite = _themeSprites.Spark;
                    _cupMarks[i].rectTransform.sizeDelta = new Vector2(34f, 34f);
                }
            }
            EnsureCupShadows();

            _highVisual = UiLookup.FindObject(transform, "HighCardVisual");
            _playerCardImage = UiLookup.FindImage(transform, "HighCardVisual/PlayerCardImage");
            _drawnCardImage = UiLookup.FindImage(transform, "HighCardVisual/DrawnCardImage");
            _playerCardLabel = UiLookup.FindText(transform, "HighCardVisual/PlayerCardLabel");
            _drawnCardLabel = UiLookup.FindText(transform, "HighCardVisual/DrawnCardLabel");
            _actionsRoot = UiLookup.FindChild(transform, "ActionsRoot");
            _visualRoot = UiLookup.FindChild(transform, "VisualRoot");
            _timingBarRoot = UiLookup.FindChild(transform, "TimingBarRoot");
            if (_root != null)
            {
                _cornerBackdrop = UiLookup.FindImage(_root.transform, "DimImage");
                EnsureBackdropRelay();
            }
            ApplyViewSkin();
            EnsureShellInfoStrip();
            UpdateShellInfoVisibility();
        }

        // GAMEART-1: üç kâğıt alt bilgi satırı — düz koyu şerit yerine 3 krem-altın
        // mini kart (ikon + değer + etiket) ve sağda altın ünlemli CHEAT ipucu.
        private void EnsureShellInfoStrip()
        {
            if (_shellInfoStrip != null) return;
            _shellInfoStrip = new GameObject("ShellInfoStrip", typeof(RectTransform), typeof(Image));
            _shellInfoStrip.transform.SetParent(transform, false);
            PlaceFixedNode(_shellInfoStrip.transform, StreetMiniTableLayout.ShellInfoStrip);
            var background = _shellInfoStrip.GetComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0f);
            background.raycastTarget = false;
            _shellInfoContent = new GameObject("Content", typeof(RectTransform));
            _shellInfoContent.transform.SetParent(_shellInfoStrip.transform, false);
            var contentRect = _shellInfoContent.GetComponent<RectTransform>();
            contentRect.anchorMin = Vector2.zero;
            contentRect.anchorMax = Vector2.one;
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;
            int textCount = 0;
            Sprite cardSprite = _themeSprites != null ? _themeSprites.InfoCard : null;
            Sprite plaqueSprite = _themeSprites != null ? _themeSprites.Plaque : null;
            for (int i = 0; i < StreetMiniTableLayout.ShellInfoColumnCount; i++)
            {
                UiLayoutRect cardAbs = MiniTableTheme.InfoCardRect(i);
                UiLayoutRect card = new UiLayoutRect(cardAbs.X - StreetMiniTableLayout.ShellInfoStrip.X,
                    cardAbs.Y - StreetMiniTableLayout.ShellInfoStrip.Y, cardAbs.Width, cardAbs.Height);
                bool hint = i >= 3;
                var cardObj = new GameObject(hint ? "CheatHintCard" : "InfoCard" + i,
                    typeof(RectTransform), typeof(Image));
                cardObj.transform.SetParent(_shellInfoContent.transform, false);
                PlaceFixedNode(cardObj.transform, card);
                var cardImage = cardObj.GetComponent<Image>();
                cardImage.raycastTarget = false;
                if (hint)
                {
                    if (plaqueSprite != null)
                    {
                        cardImage.sprite = plaqueSprite;
                        cardImage.type = Image.Type.Sliced;
                        cardImage.pixelsPerUnitMultiplier = 1f;
                        cardImage.color = new Color(1f, 1f, 1f, 0.82f);
                    }
                    else
                    {
                        cardImage.color = new Color(0.12f, 0.16f, 0.25f, 0.78f);
                    }
                }
                else if (cardSprite != null)
                {
                    cardImage.sprite = cardSprite;
                    cardImage.type = Image.Type.Sliced;
                    cardImage.pixelsPerUnitMultiplier = 1f;
                    cardImage.color = Color.white;
                }
                else
                {
                    cardImage.sprite = UiRoundedStyle.RoundedSprite();
                    cardImage.type = Image.Type.Sliced;
                    cardImage.color = new Color32(0xF4, 0xE9, 0xD2, 0xFF);
                }

                float iconSize = StreetMiniTableLayout.ShellInfoIconSize;
                float iconX = card.X + (hint ? 8f : 10f);
                float iconY = card.Y + (card.Height - iconSize) * 0.5f;
                var iconObj = new GameObject("Icon" + i, typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(_shellInfoContent.transform, false);
                PlaceFixedNode(iconObj.transform, new UiLayoutRect(iconX, iconY, iconSize, iconSize));
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = GetShellInfoIconSprite();
                iconImage.color = ShellInfoIconColor(i);
                iconImage.raycastTarget = false;
                var symbol = CreateShellInfoText(iconObj.transform, "Symbol", StreetMiniTableLayout.ShellInfoIconSymbols[i],
                    StreetMiniTableLayout.ShellInfoIconFontSize, ShellInfoIconGlyphColor(i), FontStyles.Bold, true);
                symbol.alignment = TextAlignmentOptions.Center;
                var symbolRect = symbol.rectTransform;
                symbolRect.anchorMin = Vector2.zero;
                symbolRect.anchorMax = Vector2.one;
                symbolRect.offsetMin = Vector2.zero;
                symbolRect.offsetMax = Vector2.zero;
                textCount++;

                float textX = card.X + (hint ? 48f : MiniTableTheme.InfoCardTextLeft);
                float textWidth = card.Width - (hint ? 54f : MiniTableTheme.InfoCardTextLeft + 6f);
                Color valueColor = hint ? UiTheme.Gold400
                    : (i == 1 ? MiniTableTheme.InfoCardPositiveInk
                        : (i == 2 ? UiTheme.Red700 : MiniTableTheme.InfoCardInk));
                var valueObj = CreateShellInfoText(_shellInfoContent.transform, "Value" + i,
                    StreetMiniTableLayout.ShellInfoValues[i],
                    StreetMiniTableLayout.ShellInfoValueFontSize, valueColor, FontStyles.Bold, true);
                PlaceFixedNode(valueObj.transform, new UiLayoutRect(textX, card.Y + 10f, textWidth, 26f));
                var labelObj = CreateShellInfoText(_shellInfoContent.transform, "Label" + i,
                    StreetMiniTableLayout.ShellInfoLabels[i],
                    StreetMiniTableLayout.ShellInfoLabelFontSize,
                    hint ? UiTheme.Light100 : MiniTableTheme.InfoCardLabelInk, FontStyles.Normal, false);
                PlaceFixedNode(labelObj.transform, new UiLayoutRect(textX, card.Y + 40f, textWidth, 26f));
                textCount += 2;
            }
            // Güvenlik: metin yoksa boş şeridi hiç çizme.
            if (textCount < StreetMiniTableLayout.ShellInfoColumnCount * 3)
            {
                Destroy(_shellInfoStrip);
                _shellInfoStrip = null;
                _shellInfoContent = null;
                return;
            }
            if (_timingBarRoot != null)
                _shellInfoStrip.transform.SetSiblingIndex(_timingBarRoot.GetSiblingIndex());
        }

        private static Color ShellInfoIconColor(int index)
        {
            switch (index)
            {
                case 1: return UiTheme.Green500;
                case 2: return UiTheme.Red600;
                default: return UiTheme.Gold400;
            }
        }

        private static Color ShellInfoIconGlyphColor(int index)
        {
            return index == 2 ? UiTheme.Cream100 : UiTheme.Ink900;
        }

        private static Sprite _shellInfoIconSprite;

        private static Sprite GetShellInfoIconSprite()
        {
            if (_shellInfoIconSprite != null) return _shellInfoIconSprite;
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            float center = size * 0.5f - 0.5f;
            float radius = size * 0.46f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius + 0.5f - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _shellInfoIconSprite = Sprite.Create(texture, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), 64f);
            _shellInfoIconSprite.name = "ShellInfoIconDisc";
            return _shellInfoIconSprite;
        }

        private static TextMeshProUGUI CreateShellInfoText(Transform parent, string name, string text,
            float fontSize, Color color, FontStyles style, bool bold)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Max(13f, fontSize - 1f);
            tmp.enableAutoSizing = true;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
            if (bold) UiFontRegistry.ApplyBold(tmp);
            else UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        private void UpdateShellInfoVisibility()
        {
            if (_shellInfoStrip == null) return;
            bool timingVisible = _timingBarRoot != null && _timingBarRoot.gameObject.activeInHierarchy;
            bool show = _isShellKind && !timingVisible;
            if (_shellInfoStrip.activeSelf != show) _shellInfoStrip.SetActive(show);
        }

        // GAMEART-1 (VP: piyasa seviyesi): sokak mini masası kadife modal zemin +
        // altın kurdele başlık + ahşap masa + koyu yeşil çuha iç panel + spot ışığı;
        // bahis rayı ahşap bant üzerinde gerçek fişler ve altın BET yazısı.
        private void ApplyViewSkin()
        {
            if (_viewSkinApplied) return;
            _viewSkinApplied = true;

            EnsureTableTheme();
            ApplyPanelLayout();
            ApplyVisualTextStyles();

            if (_actionsRoot != null)
            {
                var actionsRect = _actionsRoot.GetComponent<RectTransform>();
                actionsRect.anchorMin = new Vector2(0f, 1f);
                actionsRect.anchorMax = new Vector2(0f, 1f);
                actionsRect.pivot = new Vector2(0f, 1f);
                UiLayoutRect actionsLocal = StreetMiniTableLayout.ActionsRoot;
                actionsRect.anchoredPosition = new Vector2(actionsLocal.X, -actionsLocal.Y);
                actionsRect.sizeDelta = new Vector2(actionsLocal.Width, actionsLocal.Height);
            }
            EnsureHiLoIdleGuide();
        }

        // Eski düz lacivert başlık bandı kaldırıldı (yerine altın kurdele geldi).
        private void EnsureHeaderBand()
        {
            Transform legacy = transform.Find("StreetHeaderBand");
            if (legacy != null) legacy.gameObject.SetActive(false);
        }

        public static Sprite ThemeSprite(MiniTableSpriteSet set, string field)
        {
            if (set == null || string.IsNullOrEmpty(field)) return null;
            switch (field)
            {
                case "ModalBg": return set.ModalBg;
                case "HeaderRibbon": return set.HeaderRibbon;
                case "WoodPanel": return set.WoodPanel;
                case "FeltPanel": return set.FeltPanel;
                case "SpotGlow": return set.SpotGlow;
                case "RailBand": return set.RailBand;
                case "Plaque": return set.Plaque;
                case "InfoCard": return set.InfoCard;
                case "BtnGreen": return set.BtnGreen;
                case "BtnRed": return set.BtnRed;
                case "BtnGold": return set.BtnGold;
                case "BtnNavy": return set.BtnNavy;
                case "BtnRound": return set.BtnRound;
                case "CloseBtn": return set.CloseBtn;
                case "ChipBlue": return set.ChipBlue;
                case "ChipRed": return set.ChipRed;
                case "ChipGreen": return set.ChipGreen;
                case "ChipBlack": return set.ChipBlack;
                case "ChipGold": return set.ChipGold;
                case "ChipRing": return set.ChipRing;
                case "ChipCream": return set.ChipCream;
                case "ShellCup": return set.ShellCup;
                case "ShellCupEmpty": return set.ShellCupEmpty;
                case "Pearl": return set.Pearl;
                case "DiceTray": return set.DiceTray;
                case "HiloTray": return set.HiloTray;
                case "IconPlay": return set.IconPlay;
                case "IconKeyboard": return set.IconKeyboard;
                case "Spark": return set.Spark;
                case "GoldBurst": return set.GoldBurst;
                case "RedVignette": return set.RedVignette;
                default: return null;
            }
        }

        private Sprite ThemeSprite(string field)
        {
            return ThemeSprite(_themeSprites, field);
        }

        // ---------------------------------------------------------- P10 köşe arka perdesi

        /// <summary>Koyu perde tonu: P10 köşe sahnesi modalın arkasında karartılarak okunur kalır.</summary>
        public static readonly Color CornerBackdropTint = new Color(0.36f, 0.38f, 0.46f, 1f);

        /// <summary>Sokak oyun noktasına karşılık gelen P10 köşe arka plan sprite anahtarı.</summary>
        public static string CornerBackdropKey(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.StreetCraps: return "bgd_street_corner_barbut_wall";
                case GameKind.ShellGame: return "bgd_street_corner_shell_box";
                case GameKind.HighCard: return "bgd_street_corner_highcard_lamp";
                case GameKind.HiLo: return "bgd_street_corner_hilo_case";
                default: return "";
            }
        }

        private Sprite CornerBackdropSpriteFor(GameKind kind)
        {
            switch (kind)
            {
                case GameKind.StreetCraps: return _cornerCrapsSprite;
                case GameKind.ShellGame: return _cornerShellSprite;
                case GameKind.HighCard: return _cornerHighCardSprite;
                case GameKind.HiLo: return _cornerHiLoSprite;
                default: return null;
            }
        }

        private void ApplyCornerBackdrop(GameKind kind)
        {
            if (_cornerBackdrop == null) return;
            Sprite sprite = CornerBackdropSpriteFor(kind);
            if (sprite != null)
            {
                _cornerBackdrop.sprite = sprite;
                _cornerBackdrop.color = CornerBackdropTint;
                _cornerBackdrop.raycastTarget = true;
            }
            else
            {
                _cornerBackdrop.sprite = null;
                _cornerBackdrop.color = UiTheme.ModalDimColor;
            }
            // Panel dışı tıklama DimImage'e düşer (masa içi TablePanel görseli öndedir).
            _cornerBackdrop.raycastTarget = true;
        }

        private Image CreateFixedImage(string name, UiLayoutRect rect, Sprite sprite, Color fallback, bool sliced)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(transform, false);
            PlaceFixedNode(obj.transform, rect);
            var image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                image.pixelsPerUnitMultiplier = 1f;
                image.color = Color.white;
            }
            else
            {
                image.sprite = UiRoundedStyle.RoundedSprite();
                image.type = Image.Type.Sliced;
                image.color = fallback;
            }
            return image;
        }

        private void EnsureTableTheme()
        {
            if (_themeBuilt) return;
            _themeBuilt = true;
            EnsureHeaderBand();

            // 1) Modal zemini: koyu lacivert + kadife bordo/yeşil + sıcak spot.
            Image selfImage = GetComponent<Image>();
            if (selfImage != null)
            {
                Sprite modalBg = ThemeSprite("ModalBg");
                if (modalBg != null)
                {
                    selfImage.sprite = modalBg;
                    selfImage.type = Image.Type.Simple;
                    selfImage.color = Color.white;
                }
                else
                {
                    selfImage.color = MiniTableTheme.PanelNavy;
                }
                selfImage.raycastTarget = true;
            }

            // 2) Altın kurdele + alt başlık (başlığın arkasında/altında).
            Sprite ribbonSprite = ThemeSprite("HeaderRibbon");
            Image ribbon = CreateFixedImage("TblHeaderRibbon", MiniTableTheme.HeaderRibbon, ribbonSprite,
                MiniTableTheme.WineBand, true);
            if (_titleText != null)
                ribbon.transform.SetSiblingIndex(_titleText.transform.GetSiblingIndex());
            else
                ribbon.transform.SetAsFirstSibling();
            _tblRibbon = ribbon;

            if (transform.Find("TblSubtitle") == null)
            {
                var subObj = new GameObject("TblSubtitle", typeof(RectTransform));
                subObj.transform.SetParent(transform, false);
                PlaceFixedNode(subObj.transform, StreetMiniTableLayout.Subtitle);
                _subtitleText = subObj.AddComponent<TextMeshProUGUI>();
                _subtitleText.text = "";
                _subtitleText.fontSize = StreetMiniTableLayout.SubtitleFontSize;
                _subtitleText.fontSizeMax = StreetMiniTableLayout.SubtitleFontSize;
                _subtitleText.fontSizeMin = StreetMiniTableLayout.SubtitleFontSize;
                _subtitleText.enableAutoSizing = true;
                _subtitleText.alignment = TextAlignmentOptions.Center;
                _subtitleText.verticalAlignment = VerticalAlignmentOptions.Middle;
                _subtitleText.textWrappingMode = TextWrappingModes.NoWrap;
                _subtitleText.overflowMode = TextOverflowModes.Overflow;
                _subtitleText.color = MiniTableTheme.SubtitleCream;
                _subtitleText.fontStyle = FontStyles.Bold;
                _subtitleText.characterSpacing = 2.2f;
                _subtitleText.raycastTarget = false;
                UiFontRegistry.ApplyBold(_subtitleText);
            }
            else
            {
                _subtitleText = transform.Find("TblSubtitle").GetComponent<TextMeshProUGUI>();
            }
            if (_subtitleText != null && _titleText != null)
                _subtitleText.transform.SetSiblingIndex(_titleText.transform.GetSiblingIndex() + 1);

            // 3) Ahşap masa yüzeyi + koyu yeşil çuha iç panel + sıcak spot (görsel kökün arkasında).
            int visualIndex = _visualRoot != null ? _visualRoot.GetSiblingIndex() : transform.childCount;
            Image wood = CreateFixedImage("TblTableWood", MiniTableTheme.TableWood, ThemeSprite("WoodPanel"),
                StreetWoodDark, true);
            wood.transform.SetSiblingIndex(Mathf.Min(visualIndex, transform.childCount - 1));
            int feltIndex = _visualRoot != null ? _visualRoot.GetSiblingIndex() : transform.childCount;
            Image felt = CreateFixedImage("TblFeltPanel", MiniTableTheme.FeltPanel, ThemeSprite("FeltPanel"),
                MiniTableTheme.FeltDeep, true);
            felt.transform.SetSiblingIndex(Mathf.Min(feltIndex, transform.childCount - 1));
            int spotIndex = _visualRoot != null ? _visualRoot.GetSiblingIndex() : transform.childCount;
            Image spot = CreateFixedImage("TblSpotLight", MiniTableTheme.Spotlight, ThemeSprite("SpotGlow"),
                new Color(1f, 0.9f, 0.72f, 0.35f), false);
            spot.color = new Color(1f, 0.92f, 0.78f, SpotBaseAlpha);
            spot.transform.SetSiblingIndex(Mathf.Min(spotIndex, transform.childCount - 1));
            _spotGlow = spot;

            // 4) Sonuç plaketi (ResultText'in altında).
            if (_resultText != null && transform.Find("ResultBar") == null)
            {
                var barObj = new GameObject("ResultBar", typeof(RectTransform), typeof(Image));
                barObj.transform.SetParent(transform, false);
                PlaceFixedNode(barObj.transform, StreetMiniTableLayout.ResultBar);
                barObj.transform.SetSiblingIndex(_resultText.transform.GetSiblingIndex());
            }
            StyleResultPlaque();

            // 5) Bahis rayı ahşap bandı + kremsi maks/min/cash çipi.
            int betIndex = transform.Find("BetMinusButton") != null
                ? transform.Find("BetMinusButton").GetSiblingIndex() : transform.childCount;
            Image railBand = CreateFixedImage("TblBetRailBand", MiniTableTheme.BetRailBand,
                ThemeSprite("RailBand"), new Color32(0x2B, 0x1B, 0x14, 0xFF), true);
            railBand.transform.SetSiblingIndex(Mathf.Min(betIndex, transform.childCount - 1));
            int maxBetIndex = _maxBetText != null ? _maxBetText.transform.GetSiblingIndex() : transform.childCount;
            _maxBetChip = CreateFixedImage("TblMaxBetChip", MiniTableTheme.MaxBetChip,
                ThemeSprite("ChipCream"), new Color32(0xF4, 0xE9, 0xD2, 0xFF), true);
            _maxBetChip.transform.SetSiblingIndex(Mathf.Min(maxBetIndex, transform.childCount - 1));

            // 6) Kazanç patlaması / kayıp vinyeti / kıvılcım parçacıkları.
            if (transform.Find("TblWinBurst") == null)
            {
                var burstObj = new GameObject("TblWinBurst", typeof(RectTransform), typeof(Image));
                burstObj.transform.SetParent(transform, false);
                PlaceFixedNode(burstObj.transform, new UiLayoutRect(410f, 166f, 360f, 220f));
                _winBurst = burstObj.GetComponent<Image>();
                _winBurst.sprite = ThemeSprite("GoldBurst");
                if (_winBurst.sprite == null) _winBurst.sprite = MiniGameJuiceSprites.Glow();
                _winBurst.color = new Color(1f, 0.88f, 0.55f, 0.85f);
                _winBurst.raycastTarget = false;
                _winBurstFlash = burstObj.AddComponent<JuiceFlash>();
                burstObj.SetActive(false);
            }
            if (transform.Find("TblLossVignette") == null)
            {
                var vigObj = new GameObject("TblLossVignette", typeof(RectTransform), typeof(Image));
                vigObj.transform.SetParent(transform, false);
                PlaceFixedNode(vigObj.transform,
                    new UiLayoutRect(0f, 0f, StreetMiniTableLayout.PanelWidth, StreetMiniTableLayout.PanelHeight));
                _lossVignette = vigObj.GetComponent<Image>();
                _lossVignette.sprite = ThemeSprite("RedVignette");
                _lossVignette.color = new Color(1f, 1f, 1f, 0.62f);
                _lossVignette.raycastTarget = false;
                _lossVignetteFlash = vigObj.AddComponent<JuiceFlash>();
                vigObj.SetActive(false);
            }
            if (transform.Find("TblParticles") == null)
            {
                var fxObj = new GameObject("TblParticles", typeof(RectTransform));
                fxObj.transform.SetParent(transform, false);
                PlaceFixedNode(fxObj.transform,
                    new UiLayoutRect(0f, 0f, StreetMiniTableLayout.PanelWidth, StreetMiniTableLayout.PanelHeight));
                _particleFx = fxObj.AddComponent<TableParticleFx>();
                _particleFx.EnsureBuilt(ThemeSprite("Spark"));
            }
            else
            {
                _particleFx = transform.Find("TblParticles").GetComponent<TableParticleFx>();
            }

            EnsureShellDecor();
            EnsureCrapsDecor();
            _panelPop = UiPopTween.Ensure(gameObject);
        }

        private void StyleResultPlaque()
        {
            Transform bar = transform.Find("ResultBar");
            if (bar == null) return;
            var image = bar.GetComponent<Image>();
            if (image != null)
            {
                Sprite plaque = ThemeSprite("Plaque");
                if (plaque != null)
                {
                    image.sprite = plaque;
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 1f;
                    image.color = Color.white;
                }
                else
                {
                    image.sprite = UiRoundedStyle.RoundedSprite();
                    image.type = Image.Type.Sliced;
                    image.color = new Color(0.13f, 0.10f, 0.13f, 0.92f);
                }
                image.raycastTarget = false;
            }
            Outline outline = bar.GetComponent<Outline>();
            if (outline != null) outline.effectColor = new Color(0f, 0f, 0f, 0f);
        }

        private UiPopTween _panelPop;

        private static void PlaceFixedNode(Transform node, UiLayoutRect local)
        {
            if (node == null) return;
            var rect = node.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(local.X, -local.Y);
            rect.sizeDelta = new Vector2(local.Width, local.Height);
        }

        private static void StyleText(TextMeshProUGUI text, float fontSize, float fontSizeMin, Color color,
            TextAlignmentOptions alignment, FontStyles style, bool wrap, bool ellipsis)
        {
            if (text == null) return;
            text.fontSize = fontSize;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = Mathf.Min(fontSizeMin, fontSize);
            text.enableAutoSizing = true;
            text.alignment = alignment;
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            text.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            text.overflowMode = ellipsis ? TextOverflowModes.Ellipsis : TextOverflowModes.Overflow;
            text.color = color;
            text.fontStyle = style;
            text.raycastTarget = false;
        }

        private void StyleResultText()
        {
            if (_resultText == null) return;
            StyleText(_resultText, StreetMiniTableLayout.ResultFontSize, StreetMiniTableLayout.ResultFontSizeMin,
                StreetSuccessText, TextAlignmentOptions.Center, FontStyles.Bold, false, true);
        }

        private void ApplyPanelLayout()
        {
            // Altın kurdele üzerinde altın başlık + hemen altında küçük alt başlık.
            PlaceFixedNode(_titleText != null ? _titleText.transform : null, StreetMiniTableLayout.Title);
            StyleText(_titleText, StreetMiniTableLayout.TitleFontSize, StreetMiniTableLayout.TitleFontSizeMin,
                MiniTableTheme.GoldBright, TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            if (_titleText != null)
            {
                _titleText.characterSpacing = 3f;
                UiFontRegistry.ApplyBold(_titleText);
            }
            if (_subtitleText != null)
            {
                PlaceFixedNode(_subtitleText.transform, StreetMiniTableLayout.Subtitle);
                StyleText(_subtitleText, StreetMiniTableLayout.SubtitleFontSize,
                    StreetMiniTableLayout.SubtitleFontSize, MiniTableTheme.SubtitleCream,
                    TextAlignmentOptions.Center, FontStyles.Bold, false, false);
                _subtitleText.characterSpacing = 2.2f;
                UiFontRegistry.ApplyBold(_subtitleText);
            }

            StyleCloseButton();

            PlaceFixedNode(_infoText != null ? _infoText.transform : null, StreetMiniTableLayout.InfoText);
            StyleText(_infoText, StreetMiniTableLayout.InfoFontSize, StreetMiniTableLayout.InfoFontSizeMin,
                InfoForeground, TextAlignmentOptions.Center, FontStyles.Bold, false, true);

            PlaceFixedNode(_visualRoot, StreetMiniTableLayout.VisualRoot);

            Transform resultBar = transform.Find("ResultBar");
            if (resultBar != null)
                PlaceFixedNode(resultBar, StreetMiniTableLayout.ResultBar);
            PlaceFixedNode(_resultText != null ? _resultText.transform : null, StreetMiniTableLayout.ResultText);
            StyleResultText();

            PlaceFixedNode(transform.Find("BetMinusButton"), StreetMiniTableLayout.BetMinusButton);
            PlaceFixedNode(_betText != null ? _betText.transform : null, StreetMiniTableLayout.BetText);
            StyleText(_betText, StreetMiniTableLayout.BetFontSize, 24f, MiniTableTheme.GoldBright,
                TextAlignmentOptions.Left, FontStyles.Bold, false, true);
            if (_betText != null) _betText.characterSpacing = 1.0f;
            PlaceFixedNode(transform.Find("BetPlusButton"), StreetMiniTableLayout.BetPlusButton);
            StyleBetRailControls();

            StyleCapsuleButton(transform.Find("StartHandButton"), ThemeSprite("BtnGreen"),
                StartHandActiveForeground, 24f, "IconPlay", 42f, 12f, true, StartHandActiveBodyColor);
            PlaceFixedNode(transform.Find("StartHandButton"), StreetMiniTableLayout.StartHandButton);

            PlaceFixedNode(_maxBetText != null ? _maxBetText.transform : null, StreetMiniTableLayout.MaxBetText);
            StyleText(_maxBetText, StreetMiniTableLayout.MaxBetFontSize, StreetMiniTableLayout.MaxBetFontSizeMin,
                MiniTableTheme.InfoCardInk, TextAlignmentOptions.Left, FontStyles.Bold, false, true);
            if (_maxBetText != null) UiFontRegistry.ApplySemiBold(_maxBetText);

            Transform cheatButton = transform.Find("CheatButton");
            StyleCapsuleButton(cheatButton, ThemeSprite("BtnRed"), UiTheme.Cream100, 21f, "IconKeyboard", 42f, 10f, false,
                CheatActiveBodyColor);
            PlaceFixedNode(cheatButton, StreetMiniTableLayout.CheatButton);

            PlaceFixedNode(_cheatHintText != null ? _cheatHintText.transform : null, StreetMiniTableLayout.CheatHintText);
            StyleText(_cheatHintText, StreetMiniTableLayout.CheatHintFontSize, StreetMiniTableLayout.CheatHintFontSizeMin,
                UiTheme.Light100, TextAlignmentOptions.Left, FontStyles.Normal, false, true);

            PlaceFixedNode(transform.Find("TimingBarRoot"), StreetMiniTableLayout.TimingBarRoot);
            PlaceFixedNode(transform.Find("ReflexViewRoot"), StreetMiniTableLayout.ReflexViewRoot);

            Button startButton = transform.Find("StartHandButton") != null
                ? transform.Find("StartHandButton").GetComponent<Button>() : null;
            if (startButton != null)
            {
                ColorBlock colors = startButton.colors;
                colors.disabledColor = Color.white;
                colors.colorMultiplier = 1f;
                startButton.colors = colors;
            }
            ApplyStartHandVisual(startButton == null || startButton.interactable);

            StyleGuessButton(_underImage, _underLabel, false, _underSkin);
            StyleGuessButton(_overImage, _overLabel, false, _overSkin);
            ApplyCrapsGuessVisual();
        }

        private void StyleCloseButton()
        {
            Transform close = transform.Find("CloseButton");
            if (close == null) return;
            PlaceFixedNode(close, StreetMiniTableLayout.CloseButton);
            var image = close.GetComponent<Image>();
            Sprite round = ThemeSprite("CloseBtn");
            if (image != null)
            {
                if (round != null)
                {
                    // 44×44 dokunma hedefi; görünür koyu-altın disk 38 px.
                    image.sprite = null;
                    image.color = new Color(1f, 1f, 1f, 0f);
                }
                else
                {
                    image.sprite = UiRoundedStyle.RoundedSprite();
                    image.type = Image.Type.Sliced;
                    image.color = new Color(0.09f, 0.12f, 0.2f, 0.95f);
                }
                image.raycastTarget = true;
            }
            if (round != null && close.Find("CloseDisc") == null)
            {
                var discObj = new GameObject("CloseDisc", typeof(RectTransform), typeof(Image));
                discObj.transform.SetParent(close, false);
                var discRect = discObj.GetComponent<RectTransform>();
                discRect.anchorMin = new Vector2(0.5f, 0.5f);
                discRect.anchorMax = new Vector2(0.5f, 0.5f);
                discRect.pivot = new Vector2(0.5f, 0.5f);
                discRect.sizeDelta = new Vector2(38f, 38f);
                discRect.anchoredPosition = Vector2.zero;
                var discImage = discObj.GetComponent<Image>();
                discImage.sprite = round;
                discImage.type = Image.Type.Simple;
                discImage.color = Color.white;
                discImage.raycastTarget = false;
                discObj.transform.SetAsFirstSibling();
            }
            TextMeshProUGUI closeLabel = UiLookup.FindText(close, "Label");
            StyleText(closeLabel, StreetMiniTableLayout.CloseFontSize, 16f, MiniTableTheme.GoldBright,
                TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            Button button = close.GetComponent<Button>();
            _closeButton = button;
            if (button != null) UiPressPop.Attach(button);
        }

        private static void PlayUiClickSound()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayUiClick();
        }

        private void StyleRoundBetButton(Transform buttonTransform)
        {
            if (buttonTransform == null) return;
            var image = buttonTransform.GetComponent<Image>();
            if (image != null)
            {
                Sprite round = ThemeSprite("BtnRound");
                if (round != null)
                {
                    image.sprite = round;
                    image.type = Image.Type.Simple;
                    image.color = Color.white;
                }
                else
                {
                    image.sprite = UiRoundedStyle.RoundedSprite();
                    image.type = Image.Type.Sliced;
                    image.color = new Color32(0xF4, 0xE4, 0xBE, 0xFF);
                }
                image.raycastTarget = true;
            }
            TextMeshProUGUI label = UiLookup.FindText(buttonTransform, "Label");
            StyleText(label, 30f, 24f, UiTheme.Ink900, TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            Button button = buttonTransform.GetComponent<Button>();
            if (button != null)
            {
                ColorBlock colors = button.colors;
                colors.disabledColor = Color.white;
                button.colors = colors;
                UiPressPop.Attach(button);
                button.onClick.AddListener(PlayUiClickSound);
            }
            EnsureCanvasGroup(buttonTransform);
        }

        private static CanvasGroup EnsureCanvasGroup(Transform target)
        {
            if (target == null) return null;
            CanvasGroup group = target.GetComponent<CanvasGroup>();
            if (group == null) group = target.gameObject.AddComponent<CanvasGroup>();
            return group;
        }

        /// <summary>Bahis rayındaki fiş / −/+ düğmesini açar-kapar ve kapalıyken söndürür.</summary>
        private void SetBetControlAvailable(string path, bool available)
        {
            Transform target = transform.Find(path);
            if (target == null) return;
            Button button = target.GetComponent<Button>();
            if (button != null) button.interactable = available;
            CanvasGroup group = target.GetComponent<CanvasGroup>();
            if (group != null) group.alpha = available ? 1f : MiniTableTheme.BetControlDisabledAlpha;
        }

        private Sprite BetChipSpriteFor(int index)
        {
            switch (index)
            {
                case 0: return ThemeSprite("ChipBlue");
                case 1: return ThemeSprite("ChipRed");
                case 2: return ThemeSprite("ChipGreen");
                case 3: return ThemeSprite("ChipBlack");
                default: return ThemeSprite("ChipGold");
            }
        }

        private void StyleBetRailControls()
        {
            StyleRoundBetButton(transform.Find("BetMinusButton"));
            StyleRoundBetButton(transform.Find("BetPlusButton"));
            if (_betChipVisuals == null)
            {
                _betChipVisuals = new RectTransform[MiniTableTheme.BetChipCount];
                _betChipRings = new Image[MiniTableTheme.BetChipCount];
                _betChipGlows = new Image[MiniTableTheme.BetChipCount];
                _betChipFaces = new Image[MiniTableTheme.BetChipCount];
            }
            string[] chipNames = { "Chip10Button", "Chip25Button", "Chip50Button", "Chip100Button", "Chip500Button" };
            for (int i = 0; i < chipNames.Length; i++)
            {
                Transform chip = transform.Find(chipNames[i]);
                if (chip == null) continue;
                PlaceFixedNode(chip, StreetMiniTableLayout.ChipRect(i));
                Transform legacyIcon = chip.Find("ChipImage");
                if (legacyIcon == null) legacyIcon = chip.Find("ChipFallback");
                if (legacyIcon != null) legacyIcon.gameObject.SetActive(false);
                var buttonImage = chip.GetComponent<Image>();
                if (buttonImage != null)
                {
                    buttonImage.sprite = null;
                    buttonImage.color = new Color(1f, 1f, 1f, 0f);
                    buttonImage.raycastTarget = true;
                }
                Transform visual = chip.Find("ChipVisual");
                if (visual == null)
                {
                    var visObj = new GameObject("ChipVisual", typeof(RectTransform));
                    visObj.transform.SetParent(chip, false);
                    var visRect = visObj.GetComponent<RectTransform>();
                    visRect.anchorMin = new Vector2(0.5f, 0.5f);
                    visRect.anchorMax = new Vector2(0.5f, 0.5f);
                    visRect.pivot = new Vector2(0.5f, 0.5f);
                    visRect.sizeDelta = new Vector2(MiniTableTheme.BetChipSize, MiniTableTheme.BetChipSize);
                    visRect.anchoredPosition = Vector2.zero;
                    visual = visObj.transform;

                    var glowObj = new GameObject("Glow", typeof(RectTransform), typeof(Image));
                    glowObj.transform.SetParent(visual, false);
                    var glowRect = glowObj.GetComponent<RectTransform>();
                    glowRect.anchorMin = new Vector2(0.5f, 0.5f);
                    glowRect.anchorMax = new Vector2(0.5f, 0.5f);
                    glowRect.pivot = new Vector2(0.5f, 0.5f);
                    glowRect.sizeDelta = new Vector2(MiniTableTheme.BetChipGlowSize, MiniTableTheme.BetChipGlowSize);
                    glowRect.anchoredPosition = Vector2.zero;
                    var glowImage = glowObj.GetComponent<Image>();
                    glowImage.sprite = ThemeSprite("SpotGlow");
                    if (glowImage.sprite == null) glowImage.sprite = MiniGameJuiceSprites.Glow();
                    glowImage.color = new Color(1f, 0.82f, 0.42f, 0f);
                    glowImage.raycastTarget = false;
                    glowObj.SetActive(false);

                    var ringObj = new GameObject("Ring", typeof(RectTransform), typeof(Image));
                    ringObj.transform.SetParent(visual, false);
                    var ringRect = ringObj.GetComponent<RectTransform>();
                    ringRect.anchorMin = new Vector2(0.5f, 0.5f);
                    ringRect.anchorMax = new Vector2(0.5f, 0.5f);
                    ringRect.pivot = new Vector2(0.5f, 0.5f);
                    ringRect.sizeDelta = new Vector2(MiniTableTheme.BetChipRingSize, MiniTableTheme.BetChipRingSize);
                    ringRect.anchoredPosition = Vector2.zero;
                    var ringImage = ringObj.GetComponent<Image>();
                    ringImage.sprite = ThemeSprite("ChipRing");
                    if (ringImage.sprite == null) ringImage.sprite = GetHiLoSelectedRingSprite();
                    ringImage.color = UiTheme.Amber300;
                    ringImage.raycastTarget = false;

                    var faceObj = new GameObject("Face", typeof(RectTransform), typeof(Image));
                    faceObj.transform.SetParent(visual, false);
                    var faceRect = faceObj.GetComponent<RectTransform>();
                    faceRect.anchorMin = new Vector2(0.5f, 0.5f);
                    faceRect.anchorMax = new Vector2(0.5f, 0.5f);
                    faceRect.pivot = new Vector2(0.5f, 0.5f);
                    faceRect.sizeDelta = new Vector2(MiniTableTheme.BetChipSize, MiniTableTheme.BetChipSize);
                    faceRect.anchoredPosition = Vector2.zero;
                    var faceImage = faceObj.GetComponent<Image>();
                    faceImage.raycastTarget = false;
                    faceImage.preserveAspect = true;

                    TextMeshProUGUI existingLabel = UiLookup.FindText(chip, "Label");
                    if (existingLabel != null)
                    {
                        existingLabel.transform.SetParent(visual, false);
                        existingLabel.transform.SetAsLastSibling();
                    }
                }
                Image face = visual.Find("Face") != null ? visual.Find("Face").GetComponent<Image>() : null;
                if (face != null)
                {
                    Sprite chipSprite = BetChipSpriteFor(i);
                    if (chipSprite != null)
                    {
                        face.sprite = chipSprite;
                        face.color = Color.white;
                        face.enabled = true;
                    }
                    else
                    {
                        face.sprite = MiniGameJuiceSprites.Icon(MiniGameIconKind.Circle);
                        face.color = MiniTableTheme.BetChipColor(i);
                        face.enabled = true;
                    }
                }
                TextMeshProUGUI label = UiLookup.FindText(visual, "Label");
                StyleText(label, MiniTableTheme.BetChipLabelFontSize, MiniTableTheme.BetChipLabelFontSizeMin,
                    MiniTableTheme.BetChipTextColor(i), TextAlignmentOptions.Center, FontStyles.Bold, false, true);
                if (label != null)
                {
                    // V66: etiketler tek kaynaktan yazılır; altın fiş her zaman "$500"
                    // (pasiflik yalnız CanvasGroup opaklığıyla verilir, metin değişmez).
                    label.text = MiniTableTheme.BetChipLabels[i];
                    var labelRect = label.rectTransform;
                    labelRect.anchorMin = Vector2.zero;
                    labelRect.anchorMax = Vector2.one;
                    labelRect.offsetMin = new Vector2(0f, 1f);
                    labelRect.offsetMax = new Vector2(0f, -1f);
                }
                _betChipVisuals[i] = visual as RectTransform;
                _betChipRings[i] = visual.Find("Ring") != null ? visual.Find("Ring").GetComponent<Image>() : null;
                _betChipGlows[i] = visual.Find("Glow") != null ? visual.Find("Glow").GetComponent<Image>() : null;
                _betChipFaces[i] = face;
                Button button = chip.GetComponent<Button>();
                if (button != null)
                {
                    UiPressPop.Attach(button);
                    button.onClick.AddListener(PlayUiClickSound);
                }
                EnsureCanvasGroup(chip);
            }
            ApplyBetChipSelection();
        }

        private void ApplyBetChipSelection()
        {
            if (_betChipVisuals == null) return;
            for (int i = 0; i < _betChipVisuals.Length; i++)
            {
                bool selected = i == _selectedBetChipIndex;
                if (_betChipVisuals[i] != null)
                    _betChipVisuals[i].anchoredPosition = new Vector2(0f, selected ? MiniTableTheme.BetChipLift : 0f);
                if (_betChipRings[i] != null)
                {
                    _betChipRings[i].enabled = selected;
                    _betChipRings[i].color = selected ? UiTheme.Amber300 : new Color(0f, 0f, 0f, 0f);
                }
                if (_betChipGlows[i] != null)
                {
                    _betChipGlows[i].gameObject.SetActive(selected);
                    Color gc = _betChipGlows[i].color;
                    gc.a = selected ? 0.55f : 0f;
                    _betChipGlows[i].color = gc;
                }
            }
        }

        /// <summary>START HAND / CHEAT / aksiyon kapsüllerini tema sprite'ı + ikonla boyar.
        /// flatSurfaceColor verilirse gloss sprite'ı yerine düz yuvarlak yüzey kullanılır
        /// (A11Y18-04: metnin arkasından gloss şeridi geçmez, kontrast garanti edilir).</summary>
        private void StyleCapsuleButton(Transform buttonTransform, Sprite sprite, Color textColor,
            float fontSize, string iconField, float labelLeftInset, float labelRightInset, bool hoverGlow,
            Color? flatSurfaceColor = null)
        {
            if (buttonTransform == null) return;
            var image = buttonTransform.GetComponent<Image>();
            if (image != null)
            {
                if (flatSurfaceColor.HasValue)
                {
                    UiRoundedStyle.ApplySurface(image, flatSurfaceColor.Value);
                }
                else if (sprite != null)
                {
                    image.sprite = sprite;
                    image.type = Image.Type.Sliced;
                    image.pixelsPerUnitMultiplier = 1f;
                    image.color = Color.white;
                }
                image.raycastTarget = true;
            }
            if (hoverGlow && buttonTransform.Find("TblHoverGlow") == null)
            {
                var glowObj = new GameObject("TblHoverGlow", typeof(RectTransform), typeof(Image));
                glowObj.transform.SetParent(buttonTransform, false);
                var glowRect = glowObj.GetComponent<RectTransform>();
                glowRect.anchorMin = new Vector2(0.5f, 0.5f);
                glowRect.anchorMax = new Vector2(0.5f, 0.5f);
                glowRect.pivot = new Vector2(0.5f, 0.5f);
                glowRect.sizeDelta = new Vector2(326f, 68f);
                glowRect.anchoredPosition = Vector2.zero;
                var glowImage = glowObj.GetComponent<Image>();
                glowImage.sprite = ThemeSprite("SpotGlow");
                if (glowImage.sprite == null) glowImage.sprite = MiniGameJuiceSprites.Glow();
                glowImage.color = new Color(1f, 0.88f, 0.5f, 0f);
                glowImage.raycastTarget = false;
                glowObj.transform.SetAsFirstSibling();
                TableHoverGlow hover = buttonTransform.GetComponent<TableHoverGlow>();
                if (hover == null) hover = buttonTransform.gameObject.AddComponent<TableHoverGlow>();
                hover.Glow = glowImage;
                hover.PeakAlpha = 0.5f;
            }
            Sprite iconSprite = ThemeSprite(iconField);
            if (iconSprite != null && buttonTransform.Find("TblButtonIcon") == null)
            {
                var iconObj = new GameObject("TblButtonIcon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(buttonTransform, false);
                var iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.sizeDelta = new Vector2(24f, 24f);
                iconRect.anchoredPosition = new Vector2(25f, 0f);
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = iconSprite;
                iconImage.color = textColor;
                iconImage.raycastTarget = false;
            }
            Transform icon = buttonTransform.Find("TblButtonIcon");
            if (icon != null)
            {
                var iconImage = icon.GetComponent<Image>();
                if (iconImage != null) iconImage.color = textColor;
            }
            TextMeshProUGUI label = UiLookup.FindText(buttonTransform, "Label");
            StyleText(label, fontSize, 18f, textColor, TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            if (label != null)
            {
                var labelRect = label.rectTransform;
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(icon != null ? labelLeftInset : 6f, 2f);
                labelRect.offsetMax = new Vector2(-labelRightInset, -2f);
            }
            Button button = buttonTransform.GetComponent<Button>();
            if (button != null) UiPressPop.Attach(button);
        }

        // FIX-20 / BUG-R10-04: üç kupanın altına temas gölgesi (mevcut yumuşak
        // elips gölge sprite'ı; prefab değişmeden çalışma anında kurulur).
        private void EnsureCupShadows()
        {
            if (_shellVisual == null || _cupRects == null) return;
            Transform shell = _shellVisual.transform;
            for (int i = 0; i < 3; i++)
            {
                if (_cupRects[i] == null || _cupShadows == null) continue;
                Transform cup = _cupRects[i];
                Image shadow = _cupShadows[i];
                if (shadow == null)
                {
                    Transform existing = shell.Find("CupShadow" + i);
                    if (existing != null)
                    {
                        shadow = existing.GetComponent<Image>();
                    }
                    else
                    {
                        var shadowObj = new GameObject("CupShadow" + i, typeof(RectTransform), typeof(Image));
                        shadowObj.transform.SetParent(shell, false);
                        shadow = shadowObj.GetComponent<Image>();
                        shadow.raycastTarget = false;
                        shadow.preserveAspect = false;
                        // Kupanın hemen gerisinde (önce çizilir) dur ki kupa zemine bassın.
                        shadowObj.transform.SetSiblingIndex(cup.GetSiblingIndex());
                    }
                    _cupShadows[i] = shadow;
                }
                if (shadow == null) continue;
                shadow.sprite = GetShellShadowSprite();
                shadow.enabled = true;
                shadow.color = new Color(0f, 0f, 0f, StreetMiniTableLayout.ShellShadowBaseAlpha);
                var shadowRect = shadow.rectTransform;
                shadowRect.anchorMin = new Vector2(0.5f, 0.5f);
                shadowRect.anchorMax = new Vector2(0.5f, 0.5f);
                shadowRect.pivot = new Vector2(0.5f, 0.5f);
                shadowRect.sizeDelta = new Vector2(StreetMiniTableLayout.ShellShadowWidth,
                    StreetMiniTableLayout.ShellShadowHeight);
                shadowRect.localScale = Vector3.one;
                Vector2 basePos = new Vector2(_cupBasePositions[i].x,
                    _cupBasePositions[i].y + StreetMiniTableLayout.ShellShadowOffsetY);
                _cupShadowBasePositions[i] = basePos;
                shadowRect.anchoredPosition = basePos;
                shadow.color = new Color(0f, 0f, 0f, StreetMiniTableLayout.ShellShadowBaseAlpha);

                // GAMEART-1: ikinci, daha koyu çekirdek temas gölgesi (güçlü basma hissi).
                Image coreShadow = _cupShadowCores[i];
                if (coreShadow == null)
                {
                    Transform existingCore = shell.Find("CupShadowCore" + i);
                    if (existingCore != null)
                    {
                        coreShadow = existingCore.GetComponent<Image>();
                    }
                    else
                    {
                        var coreObj = new GameObject("CupShadowCore" + i, typeof(RectTransform), typeof(Image));
                        coreObj.transform.SetParent(shell, false);
                        coreShadow = coreObj.GetComponent<Image>();
                        coreShadow.raycastTarget = false;
                        coreShadow.preserveAspect = false;
                        coreObj.transform.SetSiblingIndex(cup.GetSiblingIndex());
                    }
                    _cupShadowCores[i] = coreShadow;
                }
                if (coreShadow != null)
                {
                    coreShadow.sprite = GetShellShadowSprite();
                    coreShadow.enabled = true;
                    var coreRect = coreShadow.rectTransform;
                    coreRect.anchorMin = new Vector2(0.5f, 0.5f);
                    coreRect.anchorMax = new Vector2(0.5f, 0.5f);
                    coreRect.pivot = new Vector2(0.5f, 0.5f);
                    coreRect.sizeDelta = new Vector2(92f, 26f);
                    coreRect.localScale = Vector3.one;
                    coreRect.anchoredPosition = new Vector2(basePos.x, basePos.y + 2f);
                    coreShadow.color = new Color(0f, 0f, 0f, 0.32f);
                }
            }
        }

        // FIX-25 (BUG-R11-04): kupanın altına özel yumuşak temas gölgesi — geniş
        // düz çekirdek (kupa tabanı altında) + kenara doğru yumuşayan alfa.
        public static Sprite GetShellShadowSprite()
        {
            if (_shellShadowSprite != null) return _shellShadowSprite;
            const int width = 128;
            const int height = 64;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[width * height];
            float core = StreetMiniTableLayout.ShellShadowCoreRatio;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = (x + 0.5f - width * 0.5f) / (width * 0.5f);
                    float dy = (y + 0.5f - height * 0.5f) / (height * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = 0f;
                    if (d < core) alpha = 1f;
                    else if (d < 1f) alpha = Mathf.SmoothStep(1f, 0f, (d - core) / (1f - core));
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _shellShadowSprite = Sprite.Create(texture, new Rect(0, 0, width, height),
                new Vector2(0.5f, 0.5f), 64f);
            _shellShadowSprite.name = "ShellContactShadow";
            return _shellShadowSprite;
        }

        private void ApplyCupShadowLift(int index, float offsetX, float lift)
        {
            if (_cupShadows == null || index < 0 || index >= _cupShadows.Length) return;
            Image shadow = _cupShadows[index];
            float scale = StreetMiniTableLayout.ShellShadowScaleForLift(lift);
            if (shadow != null)
            {
                Vector2 basePos = _cupShadowBasePositions[index];
                var rect = shadow.rectTransform;
                rect.anchoredPosition = new Vector2(basePos.x + offsetX, basePos.y);
                rect.localScale = new Vector3(scale, scale, 1f);
                shadow.color = new Color(0f, 0f, 0f, StreetMiniTableLayout.ShellShadowAlphaForLift(lift));
            }
            if (_cupShadowCores != null && _cupShadowCores[index] != null)
            {
                Image core = _cupShadowCores[index];
                Vector2 basePos = _cupShadowBasePositions[index];
                var coreRect = core.rectTransform;
                coreRect.anchoredPosition = new Vector2(basePos.x + offsetX, basePos.y + 2f);
                coreRect.localScale = new Vector3(scale, scale, 1f);
                float t = Mathf.Clamp01(lift / StreetMiniTableLayout.ShellCupMaxLift);
                core.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.32f, 0.16f, t));
            }
        }

        private void ResetCupShadows()
        {
            if (_cupShadows == null) return;
            for (int i = 0; i < _cupShadows.Length; i++)
            {
                Image shadow = _cupShadows[i];
                if (shadow != null)
                {
                    var rect = shadow.rectTransform;
                    rect.anchoredPosition = _cupShadowBasePositions[i];
                    rect.localScale = Vector3.one;
                    shadow.color = new Color(0f, 0f, 0f, StreetMiniTableLayout.ShellShadowBaseAlpha);
                }
                if (_cupShadowCores != null && _cupShadowCores[i] != null)
                {
                    Image core = _cupShadowCores[i];
                    var coreRect = core.rectTransform;
                    coreRect.anchoredPosition = new Vector2(_cupShadowBasePositions[i].x, _cupShadowBasePositions[i].y + 2f);
                    coreRect.localScale = Vector3.one;
                    core.color = new Color(0f, 0f, 0f, 0.32f);
                }
            }
        }

        // GAMEART-1: kupa kaldırılınca altında görünen inci + altın parlama.
        private void EnsureShellDecor()
        {
            if (_shellVisual == null) return;
            Transform shell = _shellVisual.transform;
            if (_cupPearl != null) return;
            Transform existingPearl = shell.Find("ShellPearl");
            if (existingPearl != null)
            {
                _cupPearl = existingPearl.GetComponent<Image>();
                Transform existingGlow = shell.Find("ShellPearlGlow");
                if (existingGlow != null) _cupPearlGlow = existingGlow.GetComponent<Image>();
                return;
            }
            var glowObj = new GameObject("ShellPearlGlow", typeof(RectTransform), typeof(Image));
            glowObj.transform.SetParent(shell, false);
            var glowRect = glowObj.GetComponent<RectTransform>();
            glowRect.anchorMin = new Vector2(0.5f, 0.5f);
            glowRect.anchorMax = new Vector2(0.5f, 0.5f);
            glowRect.pivot = new Vector2(0.5f, 0.5f);
            glowRect.sizeDelta = new Vector2(MiniTableTheme.PearlGlowSize, MiniTableTheme.PearlGlowSize);
            glowRect.anchoredPosition = new Vector2(0f, MiniTableTheme.PearlOffsetY);
            _cupPearlGlow = glowObj.GetComponent<Image>();
            _cupPearlGlow.sprite = ThemeSprite("SpotGlow");
            if (_cupPearlGlow.sprite == null) _cupPearlGlow.sprite = MiniGameJuiceSprites.Glow();
            _cupPearlGlow.color = new Color(1f, 0.86f, 0.45f, 0.85f);
            _cupPearlGlow.raycastTarget = false;
            glowObj.SetActive(false);

            var pearlObj = new GameObject("ShellPearl", typeof(RectTransform), typeof(Image));
            pearlObj.transform.SetParent(shell, false);
            var pearlRect = pearlObj.GetComponent<RectTransform>();
            pearlRect.anchorMin = new Vector2(0.5f, 0.5f);
            pearlRect.anchorMax = new Vector2(0.5f, 0.5f);
            pearlRect.pivot = new Vector2(0.5f, 0.5f);
            pearlRect.sizeDelta = new Vector2(MiniTableTheme.PearlSize, MiniTableTheme.PearlSize);
            pearlRect.anchoredPosition = new Vector2(0f, MiniTableTheme.PearlOffsetY);
            _cupPearl = pearlObj.GetComponent<Image>();
            _cupPearl.sprite = ThemeSprite("Pearl");
            if (_cupPearl.sprite == null) _cupPearl.sprite = MiniGameJuiceSprites.Icon(MiniGameIconKind.Diamond);
            _cupPearl.preserveAspect = true;
            _cupPearl.raycastTarget = false;
            pearlObj.SetActive(false);

            pearlObj.transform.SetAsFirstSibling();
            glowObj.transform.SetAsFirstSibling();
        }

        private void ShowPearlAt(int cupIndex)
        {
            if (_cupPearl == null) return;
            float x = MiniTableTheme.CupCenterX[Mathf.Clamp(cupIndex, 0, MiniTableTheme.CupCount - 1)];
            var pearlRect = _cupPearl.rectTransform;
            pearlRect.anchoredPosition = new Vector2(x, MiniTableTheme.PearlOffsetY);
            _cupPearl.gameObject.SetActive(true);
            if (_cupPearlGlow != null)
            {
                _cupPearlGlow.rectTransform.anchoredPosition = new Vector2(x, MiniTableTheme.PearlOffsetY);
                _cupPearlGlow.color = new Color(1f, 0.86f, 0.45f, 0.85f);
                _cupPearlGlow.gameObject.SetActive(true);
            }
        }

        private void HidePearl()
        {
            if (_cupPearl != null) _cupPearl.gameObject.SetActive(false);
            if (_cupPearlGlow != null) _cupPearlGlow.gameObject.SetActive(false);
        }

        // GAMEART-1: barbut masası — ahşap zar tepsisi, 64 px gölgeli zarlar,
        // sonuç toplamı için altın parlama.
        private void EnsureCrapsDecor()
        {
            if (_crapsVisual == null) return;
            Transform craps = _crapsVisual.transform;
            Transform existingTray = craps.Find("TblDiceTray");
            if (existingTray == null)
            {
                var trayObj = new GameObject("TblDiceTray", typeof(RectTransform), typeof(Image));
                trayObj.transform.SetParent(craps, false);
                _diceTray = trayObj.GetComponent<Image>();
                Sprite traySprite = ThemeSprite("DiceTray");
                if (traySprite != null)
                {
                    _diceTray.sprite = traySprite;
                    _diceTray.type = Image.Type.Sliced;
                    _diceTray.pixelsPerUnitMultiplier = 1f;
                    _diceTray.color = Color.white;
                }
                else
                {
                    _diceTray.sprite = UiRoundedStyle.RoundedSprite();
                    _diceTray.type = Image.Type.Sliced;
                    _diceTray.color = new Color(0.14f, 0.32f, 0.23f, 1f);
                }
                _diceTray.raycastTarget = false;
                PlaceLocalNode(trayObj.transform, MiniTableTheme.DiceTrayRect);
                trayObj.transform.SetAsFirstSibling();
            }
            else
            {
                _diceTray = existingTray.GetComponent<Image>();
                PlaceLocalNode(existingTray, MiniTableTheme.DiceTrayRect);
            }

            _dice1Shadow = EnsureDiceShadow(craps, "TblDice1Shadow", MiniTableTheme.Dice1Rect, _dice1Image);
            _dice2Shadow = EnsureDiceShadow(craps, "TblDice2Shadow", MiniTableTheme.Dice2Rect, _dice2Image);

            if (_dice1Shadow != null) _dice1Shadow.gameObject.SetActive(false);
            if (_dice2Shadow != null) _dice2Shadow.gameObject.SetActive(false);
            if (_dice1Image != null)
            {
                PlaceCenterNode(_dice1Image.transform, -MiniTableTheme.DieSpacing, MiniTableTheme.DieCenterY,
                    MiniTableTheme.DieSize, MiniTableTheme.DieSize);
                _dice1Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -7f);
                _dice1Image.preserveAspect = true;
            }
            if (_dice2Image != null)
            {
                PlaceCenterNode(_dice2Image.transform, MiniTableTheme.DieSpacing, MiniTableTheme.DieCenterY,
                    MiniTableTheme.DieSize, MiniTableTheme.DieSize);
                _dice2Image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 6f);
                _dice2Image.preserveAspect = true;
            }
            if (_diceSumText != null)
                PlaceCenterNode(_diceSumText.transform, 0f, -52f, 560f, 50f);

            if (craps.Find("TblDiceSumGlow") == null)
            {
                var glowObj = new GameObject("TblDiceSumGlow", typeof(RectTransform), typeof(Image));
                glowObj.transform.SetParent(craps, false);
                var glowRect = glowObj.GetComponent<RectTransform>();
                glowRect.anchorMin = new Vector2(0.5f, 0.5f);
                glowRect.anchorMax = new Vector2(0.5f, 0.5f);
                glowRect.pivot = new Vector2(0.5f, 0.5f);
                glowRect.sizeDelta = new Vector2(340f, 92f);
                glowRect.anchoredPosition = new Vector2(0f, -52f);
                _diceSumGlow = glowObj.GetComponent<Image>();
                _diceSumGlow.sprite = ThemeSprite("SpotGlow");
                if (_diceSumGlow.sprite == null) _diceSumGlow.sprite = MiniGameJuiceSprites.Glow();
                _diceSumGlow.color = new Color(1f, 0.84f, 0.42f, 0.8f);
                _diceSumGlow.raycastTarget = false;
                _diceSumGlowFlash = glowObj.AddComponent<JuiceFlash>();
                if (_diceSumText != null)
                    glowObj.transform.SetSiblingIndex(_diceSumText.transform.GetSiblingIndex());
                glowObj.SetActive(false);
            }
            else
            {
                Transform existingGlow = craps.Find("TblDiceSumGlow");
                _diceSumGlow = existingGlow.GetComponent<Image>();
                _diceSumGlowFlash = existingGlow.GetComponent<JuiceFlash>();
            }
        }

        private Image EnsureDiceShadow(Transform craps, string name, UiLayoutRect dieRect, Image die)
        {
            Transform existing = craps.Find(name);
            Image shadow;
            if (existing != null)
            {
                shadow = existing.GetComponent<Image>();
            }
            else
            {
                var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
                obj.transform.SetParent(craps, false);
                shadow = obj.GetComponent<Image>();
                shadow.sprite = GetShellShadowSprite();
                shadow.color = new Color(0f, 0f, 0f, 0.52f);
                shadow.raycastTarget = false;
                if (die != null) obj.transform.SetSiblingIndex(die.transform.GetSiblingIndex());
            }
            float centerX = dieRect.X + dieRect.Width * 0.5f - 560f;
            float centerY = 150f - (dieRect.Y + dieRect.Height + 4f);
            PlaceCenterNode(shadow.transform, centerX, centerY, 78f, 24f);
            return shadow;
        }

        // FIX-22 / VP10-04: Hi-Lo çuhası R-13 kompozisyonu — üstte ipucu+pot şeridi,
        // solda deste, ortada açık/sıradaki kart, sağda seçili fişi altın halkalı
        // raf. Tüm düğümler VisualRoot-yerel sol-üst rect'lerle yerleşir; oturum
        // mantığına dokunmaz.
        private void ApplyHiLoTableLayout()
        {
            if (_hiLoVisual == null) return;
            Transform hiLo = _hiLoVisual.transform;
            PlaceLocalNode(_openCardImage != null ? _openCardImage.transform : null,
                StreetMiniTableLayout.HiLoOpenCardSlot);
            PlaceLocalNode(_nextCardImage != null ? _nextCardImage.transform : null,
                StreetMiniTableLayout.HiLoNextCardSlot);
            PlaceLocalNode(_openCardLabel != null ? _openCardLabel.transform : null,
                StreetMiniTableLayout.HiLoOpenLabelRect);
            PlaceLocalNode(_nextCardLabel != null ? _nextCardLabel.transform : null,
                StreetMiniTableLayout.HiLoNextLabelRect);
            PlaceLocalNode(_potText != null ? _potText.transform : null,
                StreetMiniTableLayout.HiLoPotRect);

            EnsureHiLoPrompt(hiLo);
            if (_potText != null) _potText.transform.SetAsLastSibling();
            EnsureHiLoArrow(hiLo);
            EnsureHiLoOpenPlaceholder(hiLo);
            EnsureHiLoDeck(hiLo);
            EnsureHiLoChipRail(hiLo);
            RefreshHiLoPromptState();
            ApplyHiLoRailSelection();
        }

        private static void PlaceLocalNode(Transform node, UiLayoutRect local)
        {
            if (node == null) return;
            var rect = node.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(local.X, -local.Y);
            rect.sizeDelta = new Vector2(local.Width, local.Height);
        }

        private static void PlaceCenterNode(Transform node, float x, float y, float width, float height)
        {
            if (node == null) return;
            var rect = node.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void StretchToParent(Transform node)
        {
            var rect = node.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static TextMeshProUGUI CreateHiLoLabel(Transform parent, string name, string text,
            float fontSize, float fontSizeMin, Color color, TextAlignmentOptions alignment, FontStyles style)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var label = obj.AddComponent<TextMeshProUGUI>();
            label.text = text ?? "";
            label.fontSize = fontSize;
            label.fontSizeMax = fontSize;
            label.fontSizeMin = Mathf.Min(fontSizeMin, fontSize);
            label.enableAutoSizing = true;
            label.color = color;
            label.alignment = alignment;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            label.fontStyle = style;
            if (style == FontStyles.Bold) UiFontRegistry.ApplyBold(label);
            else UiFontRegistry.ApplySemiBold(label);
            return label;
        }

        private void EnsureHiLoPrompt(Transform hiLo)
        {
            if (_hiLoPromptStrip == null)
            {
                Transform existing = hiLo.Find("HiLoPromptStrip");
                if (existing != null)
                {
                    _hiLoPromptStrip = existing.gameObject;
                }
                else
                {
                    var strip = new GameObject("HiLoPromptStrip", typeof(RectTransform), typeof(Image), typeof(Outline));
                    strip.transform.SetParent(hiLo, false);
                    PlaceLocalNode(strip.transform, StreetMiniTableLayout.HiLoPromptStrip);
                    var stripImage = strip.GetComponent<Image>();
                    Sprite stripSprite = ThemeSprite("Plaque");
                    if (stripSprite != null)
                    {
                        stripImage.sprite = stripSprite;
                        stripImage.type = Image.Type.Sliced;
                        stripImage.pixelsPerUnitMultiplier = 2f;
                        stripImage.color = new Color(1f, 1f, 1f, 0.95f);
                    }
                    else
                    {
                        stripImage.color = new Color(StreetNavy.r, StreetNavy.g, StreetNavy.b, 0.94f);
                    }
                    stripImage.raycastTarget = false;
                    var stripOutline = strip.GetComponent<Outline>();
                    stripOutline.effectDistance = new Vector2(1f, -1f);
                    stripOutline.effectColor = new Color(StreetGoldBorder.r, StreetGoldBorder.g, StreetGoldBorder.b, 0.70f);
                    _hiLoPromptStrip = strip;
                }
            }
            if (_hiLoPromptText == null)
            {
                Transform existingText = hiLo.Find("HiLoPromptText");
                _hiLoPromptText = existingText != null
                    ? existingText.GetComponent<TextMeshProUGUI>()
                    : CreateHiLoLabel(hiLo, "HiLoPromptText", StreetMiniTableLayout.HiLoPromptIdleText,
                        StreetMiniTableLayout.HiLoPromptFontSize, StreetMiniTableLayout.HiLoPromptFontSizeMin,
                        StreetCream, TextAlignmentOptions.Center, FontStyles.Bold);
            }
            if (_hiLoPromptText != null)
            {
                _hiLoPromptText.fontSize = StreetMiniTableLayout.HiLoPromptFontSize;
                _hiLoPromptText.fontSizeMax = StreetMiniTableLayout.HiLoPromptFontSize;
                _hiLoPromptText.fontSizeMin = StreetMiniTableLayout.HiLoPromptFontSizeMin;
                _hiLoPromptText.color = StreetCream;
                _hiLoPromptText.alignment = TextAlignmentOptions.Center;
                _hiLoPromptText.fontStyle = FontStyles.Bold;
                UiFontRegistry.ApplyBold(_hiLoPromptText);
            }
        }

        private void EnsureHiLoArrow(Transform hiLo)
        {
            if (_hiLoArrow != null) return;
            Transform existing = hiLo.Find("HiLoArrow");
            if (existing != null)
            {
                _hiLoArrow = existing.gameObject;
                return;
            }
            var badge = new GameObject("HiLoArrow", typeof(RectTransform), typeof(Image), typeof(Outline));
            badge.transform.SetParent(hiLo, false);
            PlaceLocalNode(badge.transform, StreetMiniTableLayout.HiLoArrowRect);
            var badgeImage = badge.GetComponent<Image>();
            badgeImage.sprite = GetHiLoBadgeSprite();
            badgeImage.color = new Color(StreetNavy.r, StreetNavy.g, StreetNavy.b, 0.96f);
            badgeImage.raycastTarget = false;
            var outline = badge.GetComponent<Outline>();
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.effectColor = StreetGoldBorder;
            var arrow = CreateHiLoLabel(badge.transform, "ArrowLabel", ">", 26f, 22f,
                StreetGold, TextAlignmentOptions.Center, FontStyles.Bold);
            StretchToParent(arrow.transform);
            _hiLoArrow = badge;
        }

        private void EnsureHiLoOpenPlaceholder(Transform hiLo)
        {
            if (hiLo.Find("HiLoOpenPlaceholder") == null)
            {
                var holder = new GameObject("HiLoOpenPlaceholder", typeof(RectTransform));
                holder.transform.SetParent(hiLo, false);
                var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image), typeof(Outline));
                frame.transform.SetParent(holder.transform, false);
                StretchToParent(frame.transform);
                var frameImage = frame.GetComponent<Image>();
                frameImage.sprite = GetHiLoSlotFrameSprite();
                frameImage.type = Image.Type.Simple;
                frameImage.color = new Color(1f, 1f, 1f, 0.80f);
                frameImage.raycastTarget = false;
                var frameOutline = frame.GetComponent<Outline>();
                frameOutline.effectDistance = new Vector2(1f, -1f);
                frameOutline.effectColor = new Color(StreetGoldBorder.r, StreetGoldBorder.g, StreetGoldBorder.b, 0.55f);

                var caption = CreateHiLoLabel(holder.transform, "Caption", "Current card",
                    StreetMiniTableLayout.HiLoOpenCaptionFontSize, StreetMiniTableLayout.HiLoOpenCaptionFontSize,
                    StreetCream, TextAlignmentOptions.Center, FontStyles.Bold);
                var captionRect = caption.rectTransform;
                captionRect.anchorMin = new Vector2(0.5f, 0.5f);
                captionRect.anchorMax = new Vector2(0.5f, 0.5f);
                captionRect.pivot = new Vector2(0.5f, 0.5f);
                captionRect.anchoredPosition = new Vector2(0f, 18f);
                captionRect.sizeDelta = new Vector2(StreetMiniTableLayout.HiLoOpenSlotWidth - 16f, 28f);

                var sub = CreateHiLoLabel(holder.transform, "SubCaption", "On START HAND",
                    StreetMiniTableLayout.HiLoOpenSubLabelFontSize, StreetMiniTableLayout.HiLoOpenSubLabelFontSize,
                    UiTheme.Light100, TextAlignmentOptions.Center, FontStyles.Normal);
                var subRect = sub.rectTransform;
                subRect.anchorMin = new Vector2(0.5f, 0.5f);
                subRect.anchorMax = new Vector2(0.5f, 0.5f);
                subRect.pivot = new Vector2(0.5f, 0.5f);
                subRect.anchoredPosition = new Vector2(0f, -16f);
                subRect.sizeDelta = new Vector2(StreetMiniTableLayout.HiLoOpenSlotWidth - 8f, 24f);
                _hiLoOpenPlaceholder = holder;
            }
            else
            {
                _hiLoOpenPlaceholder = hiLo.Find("HiLoOpenPlaceholder").gameObject;
            }
            if (_hiLoOpenPlaceholder != null)
            {
                PlaceLocalNode(_hiLoOpenPlaceholder.transform, StreetMiniTableLayout.HiLoOpenSlotFrameRect);
                _hiLoOpenPlaceholder.transform.SetAsFirstSibling();
                _hiLoOpenPlaceholder.SetActive(_openCardImage == null || _openCardImage.sprite == null || !_openCardImage.enabled);
            }
        }

        private void EnsureHiLoDeck(Transform hiLo)
        {
            if (_hiLoDeck == null)
            {
                if (_cardBackSprite == null) return;
                Transform existing = hiLo.Find("HiLoDeck");
                if (existing != null)
                {
                    _hiLoDeck = existing.gameObject;
                }
                else
                {
                    var deck = new GameObject("HiLoDeck", typeof(RectTransform));
                    deck.transform.SetParent(hiLo, false);
                    deck.transform.SetAsFirstSibling();
                    PlaceLocalNode(deck.transform, StreetMiniTableLayout.HiLoDeckRect);
                    for (int i = 0; i < StreetMiniTableLayout.HiLoDeckCardCount; i++)
                    {
                        var cardObj = new GameObject("DeckCard" + i, typeof(RectTransform), typeof(Image));
                        cardObj.transform.SetParent(deck.transform, false);
                        var cardRect = cardObj.GetComponent<RectTransform>();
                        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
                        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
                        cardRect.pivot = new Vector2(0.5f, 0.5f);
                        cardRect.sizeDelta = new Vector2(StreetMiniTableLayout.HiLoDeckCardWidth,
                            StreetMiniTableLayout.HiLoDeckCardHeight);
                        float centered = i - (StreetMiniTableLayout.HiLoDeckCardCount - 1) * 0.5f;
                        cardRect.anchoredPosition = new Vector2(
                            centered * StreetMiniTableLayout.HiLoDeckFanGapX,
                            centered * StreetMiniTableLayout.HiLoDeckFanGapY);
                        cardRect.localRotation = Quaternion.Euler(0f, 0f,
                            -centered * StreetMiniTableLayout.HiLoDeckFanAngle);
                        var cardImage = cardObj.GetComponent<Image>();
                        cardImage.sprite = _cardBackSprite;
                        cardImage.preserveAspect = true;
                        cardImage.raycastTarget = false;
                    }
                    _hiLoDeck = deck;
                }
            }
            if (_hiLoDeck != null)
            {
                PlaceLocalNode(_hiLoDeck.transform, StreetMiniTableLayout.HiLoDeckRect);
                _hiLoDeck.transform.SetAsFirstSibling();
            }
            if (hiLo.Find("HiLoDeckLabel") == null)
            {
                CreateHiLoLabel(hiLo, "HiLoDeckLabel", "Deck", StreetMiniTableLayout.HiLoDeckLabelFontSize,
                    StreetMiniTableLayout.HiLoDeckLabelFontSizeMin, StreetCream,
                    TextAlignmentOptions.Center, FontStyles.Bold);
            }
            Transform deckLabel = hiLo.Find("HiLoDeckLabel");
            if (deckLabel != null) PlaceLocalNode(deckLabel, StreetMiniTableLayout.HiLoDeckLabelRect);
        }

        private Sprite HiLoTileSpriteForIndex(int index)
        {
            Sprite themed = BetChipSpriteFor(index);
            if (themed != null) return themed;
            string[] chipButtons = { "Chip10Button", "Chip25Button", "Chip50Button", "Chip100Button", "Chip500Button" };
            if (index < 0 || index >= chipButtons.Length) return null;
            Transform chipIcon = transform.Find(chipButtons[index] + "/ChipImage");
            Image icon = chipIcon != null ? chipIcon.GetComponent<Image>() : null;
            return icon != null ? icon.sprite : null;
        }

        private void EnsureHiLoChipRail(Transform hiLo)
        {
            if (_hiLoRail == null)
            {
                Transform existing = hiLo.Find("HiLoChipRail");
                if (existing != null)
                {
                    _hiLoRail = existing.gameObject;
                }
                else
                {
                    var rail = new GameObject("HiLoChipRail", typeof(RectTransform));
                    rail.transform.SetParent(hiLo, false);
                    rail.transform.SetAsFirstSibling();
                    PlaceLocalNode(rail.transform, StreetMiniTableLayout.HiLoRailRect);

                    var trayObj = new GameObject("Tray", typeof(RectTransform), typeof(Image));
                    trayObj.transform.SetParent(rail.transform, false);
                    StretchToParent(trayObj.transform);
                    var tray = trayObj.GetComponent<Image>();
                    Sprite hiloTray = ThemeSprite("HiloTray");
                    if (hiloTray != null)
                    {
                        tray.sprite = hiloTray;
                        tray.type = Image.Type.Sliced;
                        tray.pixelsPerUnitMultiplier = 1f;
                        tray.color = Color.white;
                    }
                    else
                    {
                        tray.sprite = GetHiLoRailTraySprite();
                        tray.type = Image.Type.Sliced;
                        tray.pixelsPerUnitMultiplier = 1f;
                    }
                    tray.raycastTarget = false;

                    var titleObj = CreateHiLoLabel(rail.transform, "RailTitle", "CHIP RAIL",
                        StreetMiniTableLayout.HiLoRailTitleFontSize, StreetMiniTableLayout.HiLoRailTitleFontSizeMin,
                        StreetGold, TextAlignmentOptions.Center, FontStyles.Bold);
                    PlaceRelativeNode(titleObj.transform, new UiLayoutRect(
                        StreetMiniTableLayout.HiLoRailTitleRect.X - StreetMiniTableLayout.HiLoRailX,
                        StreetMiniTableLayout.HiLoRailTitleRect.Y - StreetMiniTableLayout.HiLoRailTop,
                        StreetMiniTableLayout.HiLoRailTitleRect.Width, StreetMiniTableLayout.HiLoRailTitleRect.Height));

                    _hiLoRailCells = new Image[StreetMiniTableLayout.HiLoRailChipCount];
                    _hiLoRailRings = new Image[StreetMiniTableLayout.HiLoRailChipCount];
                    _hiLoRailLabels = new TextMeshProUGUI[StreetMiniTableLayout.HiLoRailChipCount];
                    for (int i = 0; i < StreetMiniTableLayout.HiLoRailChipCount; i++)
                    {
                        UiLayoutRect cellGlobal = StreetMiniTableLayout.HiLoRailCellRect(i);
                        UiLayoutRect cellLocal = new UiLayoutRect(
                            cellGlobal.X - StreetMiniTableLayout.HiLoRailX,
                            cellGlobal.Y - StreetMiniTableLayout.HiLoRailTop,
                            cellGlobal.Width, cellGlobal.Height);
                        var cellObj = new GameObject("RailCell" + i, typeof(RectTransform), typeof(Image));
                        cellObj.transform.SetParent(rail.transform, false);
                        PlaceRelativeNode(cellObj.transform, cellLocal);
                        var cellImage = cellObj.GetComponent<Image>();
                        UiRoundedStyle.ApplySurface(cellImage, HiLoRailCellColor(false));
                        // V66: raf pasif bilgi göstergesidir; tıklama yalnız alttaki fiş sırasında.
                        cellImage.raycastTarget = false;
                        _hiLoRailCells[i] = cellImage;

                        UiLayoutRect chipGlobal = StreetMiniTableLayout.HiLoRailChipRect(i);
                        float chipCenterX = chipGlobal.X + chipGlobal.Width * 0.5f - cellGlobal.X;
                        float chipCenterY = chipGlobal.Y + chipGlobal.Height * 0.5f - cellGlobal.Y;

                        var ringObj = new GameObject("SelectRing", typeof(RectTransform), typeof(Image));
                        ringObj.transform.SetParent(cellObj.transform, false);
                        var ringRect = ringObj.GetComponent<RectTransform>();
                        ringRect.anchorMin = new Vector2(0f, 1f);
                        ringRect.anchorMax = new Vector2(0f, 1f);
                        ringRect.pivot = new Vector2(0.5f, 0.5f);
                        ringRect.sizeDelta = new Vector2(StreetMiniTableLayout.HiLoRailSelectedRingSize,
                            StreetMiniTableLayout.HiLoRailSelectedRingSize);
                        ringRect.anchoredPosition = new Vector2(chipCenterX, -chipCenterY);
                        var ringImage = ringObj.GetComponent<Image>();
                        ringImage.sprite = GetHiLoSelectedRingSprite();
                        ringImage.color = UiTheme.Amber300;
                        ringImage.raycastTarget = false;
                        ringImage.enabled = false;
                        _hiLoRailRings[i] = ringImage;

                        var chipObj = new GameObject("RailChip" + i, typeof(RectTransform), typeof(Image));
                        chipObj.transform.SetParent(cellObj.transform, false);
                        var chipRect = chipObj.GetComponent<RectTransform>();
                        chipRect.anchorMin = new Vector2(0f, 1f);
                        chipRect.anchorMax = new Vector2(0f, 1f);
                        chipRect.pivot = new Vector2(0.5f, 0.5f);
                        chipRect.sizeDelta = new Vector2(StreetMiniTableLayout.HiLoRailChipSize,
                            StreetMiniTableLayout.HiLoRailChipSize);
                        chipRect.anchoredPosition = new Vector2(chipCenterX, -chipCenterY);
                        var chipImage = chipObj.GetComponent<Image>();
                        Sprite sprite = HiLoTileSpriteForIndex(i);
                        if (sprite != null)
                        {
                            chipImage.sprite = sprite;
                            chipImage.preserveAspect = true;
                        }
                        else
                        {
                            // P7 chip_stack_10_a gelene kadar $10 (ve olası eksik) için
                            // renkli yedek fiş: gövde rengi alt sırayla aynı kaynaktan.
                            chipImage.sprite = GetHiLoBadgeSprite();
                            chipImage.color = MiniTableTheme.BetChipColor(i);
                            BuildHiLoTileFallback(chipObj.transform, ChipFallbackEdgeColor);
                        }
                        chipImage.raycastTarget = false;

                        UiLayoutRect labelGlobal = StreetMiniTableLayout.HiLoRailChipLabelRect(i);
                        UiLayoutRect labelLocal = new UiLayoutRect(
                            labelGlobal.X - cellGlobal.X, labelGlobal.Y - cellGlobal.Y,
                            labelGlobal.Width, labelGlobal.Height);
                        TextMeshProUGUI valueLabel = CreateHiLoLabel(cellObj.transform, "ChipLabel",
                            MiniTableTheme.BetChipLabels[i],
                            StreetMiniTableLayout.HiLoRailChipLabelFontSize,
                            StreetMiniTableLayout.HiLoRailChipLabelFontSizeMin,
                            StreetCream, TextAlignmentOptions.Center, FontStyles.Bold);
                        PlaceRelativeNode(valueLabel.transform, labelLocal);
                        _hiLoRailLabels[i] = valueLabel;
                    }
                    _hiLoRail = rail;
                }
            }
            if (_hiLoRail != null) PlaceLocalNode(_hiLoRail.transform, StreetMiniTableLayout.HiLoRailRect);
        }

        private static void BuildHiLoTileFallback(Transform chip, Color edgeColor)
        {
            float[] angles = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };
            float size = StreetMiniTableLayout.HiLoRailChipSize;
            for (int k = 0; k < angles.Length; k++)
            {
                float rad = angles[k] * Mathf.Deg2Rad;
                var blockObj = new GameObject("EdgeBlock" + k, typeof(RectTransform), typeof(Image));
                blockObj.transform.SetParent(chip, false);
                var blockRect = blockObj.GetComponent<RectTransform>();
                blockRect.anchorMin = new Vector2(0.5f, 0.5f);
                blockRect.anchorMax = new Vector2(0.5f, 0.5f);
                blockRect.pivot = new Vector2(0.5f, 0.5f);
                blockRect.sizeDelta = new Vector2(7f, 9f);
                blockRect.anchoredPosition = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (size * 0.36f);
                blockRect.localRotation = Quaternion.Euler(0f, 0f, angles[k]);
                var blockImage = blockObj.GetComponent<Image>();
                blockImage.color = edgeColor;
                blockImage.raycastTarget = false;
            }
        }

        private static void PlaceRelativeNode(Transform node, UiLayoutRect local)
        {
            if (node == null) return;
            var rect = node.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(local.X, -local.Y);
            rect.sizeDelta = new Vector2(local.Width, local.Height);
        }

        public static Color HiLoRailCellColor(bool selected)
        {
            return selected ? UiTheme.Navy600 : UiTheme.Navy700;
        }

        private void ApplyHiLoRailSelection()
        {
            if (_hiLoRailCells == null || _hiLoRailRings == null) return;
            for (int i = 0; i < _hiLoRailCells.Length; i++)
            {
                bool selected = i == _selectedRailChipIndex;
                if (_hiLoRailCells[i] != null)
                    _hiLoRailCells[i].color = HiLoRailCellColor(selected);
                if (_hiLoRailRings[i] != null)
                {
                    _hiLoRailRings[i].enabled = selected;
                    _hiLoRailRings[i].color = selected ? UiTheme.Amber300 : new Color(0f, 0f, 0f, 0f);
                }
                if (_hiLoRailLabels[i] != null)
                    _hiLoRailLabels[i].color = selected ? UiTheme.Gold400 : StreetCream;
            }
        }

        private void RefreshHiLoPromptState()
        {
            if (_hiLoPromptText == null) return;
            bool idle = _openCardImage == null || _openCardImage.sprite == null || !_openCardImage.enabled;
            _hiLoPromptText.text = idle ? StreetMiniTableLayout.HiLoPromptIdleText
                : StreetMiniTableLayout.HiLoPromptActiveText;
            PlaceLocalNode(_hiLoPromptText.transform, idle
                ? StreetMiniTableLayout.HiLoPromptIdleRect
                : StreetMiniTableLayout.HiLoPromptActiveRect);
        }

        private void EnsureHiLoIdleGuide()
        {
            if (_hiLoIdleGuide != null) return;
            if (transform.Find("HiLoIdleGuide") != null)
            {
                _hiLoIdleGuide = transform.Find("HiLoIdleGuide").gameObject;
                return;
            }
            var guide = new GameObject("HiLoIdleGuide", typeof(RectTransform));
            guide.transform.SetParent(transform, false);
            StretchToParent(guide.transform);
            guide.transform.SetAsLastSibling();
            for (int i = 0; i < StreetMiniTableLayout.HiLoGuideSteps.Length; i++)
            {
                UiLayoutRect pill = StreetMiniTableLayout.HiLoGuidePillRect(i);
                var pillObj = new GameObject("GuideStep" + i, typeof(RectTransform), typeof(Image), typeof(Outline));
                pillObj.transform.SetParent(guide.transform, false);
                var pillRect = pillObj.GetComponent<RectTransform>();
                pillRect.anchorMin = new Vector2(0f, 1f);
                pillRect.anchorMax = new Vector2(0f, 1f);
                pillRect.pivot = new Vector2(0f, 1f);
                pillRect.anchoredPosition = new Vector2(pill.X, -pill.Y);
                pillRect.sizeDelta = new Vector2(pill.Width, pill.Height);
                var pillImage = pillObj.GetComponent<Image>();
                pillImage.sprite = UiRoundedStyle.RoundedSprite();
                pillImage.type = Image.Type.Sliced;
                pillImage.color = new Color32(0xF4, 0xE9, 0xD2, 0xFF);
                pillImage.raycastTarget = false;
                var outline = pillObj.GetComponent<Outline>();
                outline.effectDistance = new Vector2(2f, -2f);
                outline.effectColor = new Color(StreetGoldBorder.r, StreetGoldBorder.g, StreetGoldBorder.b, 0.9f);
                var label = CreateHiLoLabel(pillObj.transform, "Label",
                    StreetMiniTableLayout.HiLoGuideSteps[i], StreetMiniTableLayout.HiLoGuideFontSize,
                    StreetMiniTableLayout.HiLoGuideFontSizeMin, UiTheme.Ink900,
                    TextAlignmentOptions.Center, FontStyles.Bold);
                StretchToParent(label.transform);
                var labelRect = label.rectTransform;
                labelRect.offsetMin = new Vector2(10f, 2f);
                labelRect.offsetMax = new Vector2(-10f, -2f);
            }
            _hiLoIdleGuide = guide;
            _hiLoIdleGuide.SetActive(false);
        }

        private void RefreshHiLoIdleGuideVisibility()
        {
            if (_hiLoIdleGuide == null) return;
            bool hiLoIdle = _hiLoVisual != null && _hiLoVisual.activeSelf
                && (_openCardImage == null || _openCardImage.sprite == null || !_openCardImage.enabled)
                && (_actionsRoot == null || _actionsRoot.childCount == 0);
            if (_hiLoIdleGuide.activeSelf != hiLoIdle) _hiLoIdleGuide.SetActive(hiLoIdle);
        }

        private static Sprite _hiLoOpenSlotFrameSprite;
        private static Sprite _hiLoRailTraySprite;
        private static Sprite _hiLoBadgeSprite;
        private static Sprite _hiLoSelectedRingSprite;

        /// <summary>Boş kart yuvası için yumuşak köşeli, kesikli çerçeve (154×212).</summary>
        public static Sprite GetHiLoSlotFrameSprite()
        {
            if (_hiLoOpenSlotFrameSprite != null) return _hiLoOpenSlotFrameSprite;
            int w = Mathf.RoundToInt(StreetMiniTableLayout.HiLoOpenSlotWidth);
            int h = Mathf.RoundToInt(StreetMiniTableLayout.HiLoOpenSlotHeight);
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[w * h];
            float radius = 14f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (w - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (h - radius)));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float inside = Mathf.Clamp01(radius - dist + 0.5f);
                    // 6 px aralık, 5 px çizgi: kesikli ama yumuşak bir yuva çerçevesi.
                    bool dash = ((x + y) / 13) % 2 == 0;
                    float line = (dist > radius - 3.2f && dash) ? 1f : 0f;
                    float alpha = Mathf.Min(inside, Mathf.Max(inside * 0.16f, line * inside));
                    pixels[y * w + x] = new Color(1f, 0.95f, 0.82f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _hiLoOpenSlotFrameSprite = Sprite.Create(texture, new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f), 100f);
            _hiLoOpenSlotFrameSprite.name = "HiLoOpenSlotFrame";
            return _hiLoOpenSlotFrameSprite;
        }

        /// <summary>Fiş rafı tepsisi: koyu lacivert zemin + ince altın kenar (9-slice 22 px).</summary>
        public static Sprite GetHiLoRailTraySprite()
        {
            if (_hiLoRailTraySprite != null) return _hiLoRailTraySprite;
            const int size = 64;
            const float radius = 16f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            Color fill = new Color32(0x1B, 0x25, 0x3D, 0xF2);
            Color border = new Color32(0xD9, 0xAE, 0x5E, 0xF0);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float qx = Mathf.Max(0f, Mathf.Max(radius - (x + 0.5f), (x + 0.5f) - (size - radius)));
                    float qy = Mathf.Max(0f, Mathf.Max(radius - (y + 0.5f), (y + 0.5f) - (size - radius)));
                    float dist = Mathf.Sqrt(qx * qx + qy * qy);
                    float inside = Mathf.Clamp01(radius - dist + 0.5f);
                    if (inside <= 0f) { pixels[y * size + x] = new Color(0f, 0f, 0f, 0f); continue; }
                    float borderWidth = 2.4f;
                    bool isBorder = dist > radius - borderWidth - 0.5f;
                    Color c = isBorder ? border : fill;
                    c.a *= inside;
                    pixels[y * size + x] = c;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _hiLoRailTraySprite = Sprite.Create(texture, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(22f, 22f, 22f, 22f));
            _hiLoRailTraySprite.name = "HiLoRailTray";
            return _hiLoRailTraySprite;
        }

        /// <summary>Daire rozet/fiş gövdesi sprite'ı (yumuşak kenarlı beyaz disk; renkle boyanır).</summary>
        public static Sprite GetHiLoBadgeSprite()
        {
            if (_hiLoBadgeSprite != null) return _hiLoBadgeSprite;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float radius = size * 0.46f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _hiLoBadgeSprite = Sprite.Create(texture, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            _hiLoBadgeSprite.name = "HiLoBadgeDisc";
            return _hiLoBadgeSprite;
        }

        /// <summary>Seçili fişin altın halkası: dış parlaklık + 4 px amber çember.</summary>
        public static Sprite GetHiLoSelectedRingSprite()
        {
            if (_hiLoSelectedRingSprite != null) return _hiLoSelectedRingSprite;
            const int size = 80;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float outer = size * 0.49f;
            float inner = size * 0.38f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float ring = Mathf.Clamp01((outer - dist) * 1.4f) * Mathf.Clamp01((dist - inner) * 1.1f);
                    float glow = dist > inner - 4f && dist < outer ? 0.35f : 0f;
                    float alpha = Mathf.Clamp01(Mathf.Max(ring, glow) * Mathf.Clamp01((outer + 2f - dist)));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _hiLoSelectedRingSprite = Sprite.Create(texture, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            _hiLoSelectedRingSprite.name = "HiLoSelectedRing";
            return _hiLoSelectedRingSprite;
        }

        /// <summary>
        /// UI-G4: sokak masasında host ile aynı oyun dili — Hi-Lo açık kartı için altın
        /// çerçeve + parlama, barbut UNDER/OVER kapsüllerinde ikon, tüm eylem
        /// kapsüllerinde basma popu. Tek sefer kurulur.
        /// </summary>
        private void EnsureStreetJuice()
        {
            if (_openCardImage != null)
            {
                _openCardOutline = _openCardImage.GetComponent<Outline>();
                if (_openCardOutline == null) _openCardOutline = _openCardImage.gameObject.AddComponent<Outline>();
                _openCardOutline.effectDistance = new Vector2(3f, -3f);
                _openCardOutline.effectColor = new Color(0f, 0f, 0f, 0f);
                Transform parent = _openCardImage.transform.parent;
                if (parent != null && _openCardGlow == null)
                {
                    Transform found = parent.Find("OpenCardWinGlow");
                    if (found != null) _openCardGlow = found.GetComponent<Image>();
                    if (_openCardGlow == null)
                    {
                        var obj = new GameObject("OpenCardWinGlow", typeof(RectTransform), typeof(Image));
                        obj.transform.SetParent(parent, false);
                        _openCardGlow = obj.GetComponent<Image>();
                        _openCardGlow.sprite = MiniGameJuiceSprites.Glow();
                        _openCardGlow.color = new Color(1f, 0.86f, 0.45f, 0.55f);
                        _openCardGlow.raycastTarget = false;
                        var glowRect = obj.GetComponent<RectTransform>();
                        glowRect.anchorMin = new Vector2(0.5f, 0.5f);
                        glowRect.anchorMax = new Vector2(0.5f, 0.5f);
                        glowRect.pivot = new Vector2(0.5f, 0.5f);
                        glowRect.sizeDelta = new Vector2(196f, 258f);
                        var cardRect = _openCardImage.rectTransform;
                        glowRect.anchoredPosition = cardRect.anchoredPosition;
                        glowRect.SetSiblingIndex(cardRect.GetSiblingIndex());
                    }
                    if (_openCardGlow != null)
                    {
                        _openCardGlowFlash = _openCardGlow.gameObject.GetComponent<JuiceFlash>();
                        if (_openCardGlowFlash == null)
                            _openCardGlowFlash = _openCardGlow.gameObject.AddComponent<JuiceFlash>();
                        _openCardGlow.gameObject.SetActive(false);
                    }
                }
            }
            AddGuessButtonIcon(_underImage, MiniGameIconKind.Down);
            AddGuessButtonIcon(_overImage, MiniGameIconKind.Up);
            UiPressPop.Attach(_underImage != null ? _underImage.GetComponent<Button>() : null);
            UiPressPop.Attach(_overImage != null ? _overImage.GetComponent<Button>() : null);
        }

        private static void AddGuessButtonIcon(Image button, MiniGameIconKind kind)
        {
            if (button == null) return;
            if (button.transform.Find("GuessIcon") != null) return;
            var obj = new GameObject("GuessIcon", typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(button.transform, false);
            var image = obj.GetComponent<Image>();
            image.sprite = MiniGameJuiceSprites.Icon(kind);
            image.color = UiTheme.Ink900;
            image.raycastTarget = false;
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(26f, 0f);
            rect.sizeDelta = new Vector2(22f, 22f);
            TextMeshProUGUI label = UiLookup.FindText(button.transform, "Label");
            if (label != null)
            {
                label.rectTransform.offsetMin = new Vector2(40f, 2f);
                label.rectTransform.offsetMax = new Vector2(-10f, -2f);
            }
        }

        private void ApplyVisualTextStyles()
        {
            StyleText(_potText, StreetMiniTableLayout.HiLoPotFontSize, StreetMiniTableLayout.HiLoPotFontSizeMin,
                UiTheme.Gold400, TextAlignmentOptions.Right, FontStyles.Bold, false, true);
            StyleText(_openCardLabel, StreetMiniTableLayout.CardLabelFontSize, StreetMiniTableLayout.CardLabelFontSizeMin,
                StreetCream, TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            StyleText(_nextCardLabel, StreetMiniTableLayout.CardLabelFontSize, StreetMiniTableLayout.CardLabelFontSizeMin,
                StreetCream, TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            // GAMEART-1: zar sonucu büyük ve altın (masanın en okunur öğesi).
            StyleText(_diceSumText, _diceResultHighlight ? MiniTableTheme.DiceResultFontSize : 24f, 20f,
                _diceResultHighlight ? MiniTableTheme.GoldBright : UiTheme.Cream100,
                TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            StyleText(_shellPromptText, StreetMiniTableLayout.ShellPromptFontSize, StreetMiniTableLayout.ShellPromptFontSizeMin,
                UiTheme.Cream100, TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            if (_diceSumGlow != null && !_diceResultHighlight) _diceSumGlow.gameObject.SetActive(false);
            StyleText(_playerCardLabel, StreetMiniTableLayout.CardLabelFontSize, 18f, UiTheme.Light100,
                TextAlignmentOptions.Center, FontStyles.Normal, false, true);
            StyleText(_drawnCardLabel, StreetMiniTableLayout.CardLabelFontSize, 18f, UiTheme.Light100,
                TextAlignmentOptions.Center, FontStyles.Normal, false, true);
            TextMeshProUGUI versus = UiLookup.FindText(transform, "HighCardVisual/VersusText");
            StyleText(versus, 32f, 20f, UiTheme.Amber300, TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            ApplyHiLoTableLayout();
        }

        private void StyleGuessButton(Image image, TextMeshProUGUI label, bool selected, GuessButtonSkin baseSkin)
        {
            if (image != null)
            {
                ApplyGuessSkin(image, selected, ThemeSprite("BtnGold"), baseSkin);
                Outline outline = image.GetComponent<Outline>();
                if (outline == null) outline = image.gameObject.AddComponent<Outline>();
                outline.effectDistance = selected ? new Vector2(3f, -3f) : new Vector2(1.5f, -1.5f);
                outline.effectColor = selected
                    ? UiTheme.Amber300
                    : new Color(UiTheme.GoldBorder.r, UiTheme.GoldBorder.g, UiTheme.GoldBorder.b, 0.85f);
            }
            if (label != null)
            {
                StyleText(label, StreetMiniTableLayout.GuessFontSize, StreetMiniTableLayout.GuessFontSizeMin,
                    GuessForeground(selected), TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            }
        }

        private void ApplyCrapsGuessVisual()
        {
            bool underSelected = _lastGuess == StreetCrapsSession.GuessUnder;
            bool overSelected = _lastGuess == StreetCrapsSession.GuessOver;
            StyleGuessButton(_underImage, _underLabel, underSelected, _underSkin);
            StyleGuessButton(_overImage, _overLabel, overSelected, _overSkin);
        }

        private void Update()
        {
            if (_root != null && _root.activeSelf)
            {
                ApplyViewSkin();
                RefreshActionStylesIfChanged();
                RefreshHiLoIdleGuideVisibility();
                UpdateShellInfoVisibility();
                UpdateTableFx(Time.unscaledDeltaTime);
                UpdateCupMotion(Time.unscaledDeltaTime);
                UpdateShellRevealFx(Time.unscaledDeltaTime);
            }
            if (!_shuffling) return;
            _shuffleSeconds += Time.deltaTime;
            const float duration = 1.2f;
            float phase = _shuffleSeconds / duration;
            if (phase >= 1f)
            {
                StopShuffle();
                SetCupsPlayable(_cupsPlayable);
                return;
            }
            for (int i = 0; i < _cupRects.Length; i++)
            {
                if (_cupRects[i] == null) continue;
                float wave = Mathf.Sin(phase * Mathf.PI * 4f + i * 2.094f);
                // FIX-13: 18 px kaldırma — karıştırmada kupa üstteki ipucu metnine binmez.
                float lift = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 4f + i * 2.094f)) * 18f;
                _cupRects[i].anchoredPosition = new Vector2(
                    _cupBasePositions[i].x + wave * 85f,
                    _cupBasePositions[i].y + lift);
                _cupRects[i].localRotation = Quaternion.Euler(0f, 0f, wave * 6f);
                ApplyCupShadowLift(i, wave * 85f, lift);
            }
        }

        // GAMEART-1: canlı arka plan (spot ışığı nabzı) + barbut zar popu.
        private void UpdateTableFx(float dt)
        {
            bool reduceMotion = A11ySettings.ReduceMotion;
            if (_spotGlow != null)
            {
                Color c = _spotGlow.color;
                c.a = reduceMotion ? SpotBaseAlpha : SpotBaseAlpha + Mathf.Sin(Time.unscaledTime * 1.1f) * 0.035f;
                _spotGlow.color = c;
            }
            if (reduceMotion && _dicePopActive)
            {
                _dicePopActive = false;
                if (_dice1Image != null) _dice1Image.rectTransform.localScale = Vector3.one;
                if (_dice2Image != null) _dice2Image.rectTransform.localScale = Vector3.one;
            }
            if (_dicePopActive)
            {
                _dicePopElapsed += dt;
                float t = Mathf.Clamp01(_dicePopElapsed / 0.26f);
                float s = Mathf.Lerp(1.26f, 1f, MiniGameJuiceMath.EaseOutCubic(t));
                if (_dice1Image != null) _dice1Image.rectTransform.localScale = new Vector3(s, s, 1f);
                if (_dice2Image != null) _dice2Image.rectTransform.localScale = new Vector3(s, s, 1f);
                if (t >= 1f)
                {
                    _dicePopActive = false;
                    if (_dice1Image != null) _dice1Image.rectTransform.localScale = Vector3.one;
                    if (_dice2Image != null) _dice2Image.rectTransform.localScale = Vector3.one;
                }
            }
        }

        // GAMEART-1: kupa hover (2 px) + seçim/kaldırma (24 px + hafif eğiklik) +
        // yanlışta sönümlü sarsıntı. Karıştırma sırasında kupa hareketini Update'in
        // üst bloğu yönetir.
        private void UpdateCupMotion(float dt)
        {
            if (_shuffling || _cupRects == null || dt <= 0f) return;
            for (int i = 0; i < _cupRects.Length; i++)
            {
                RectTransform rect = _cupRects[i];
                if (rect == null) continue;
                float hover = (_cupHovered != null && _cupHovered[i] && _cupsPlayable)
                    ? MiniTableTheme.CupHoverLift : 0f;
                float targetLift = _cupLiftTarget[i] + hover;
                float blend = 1f - Mathf.Exp(-MiniTableTheme.CupRevealSpeed * dt);
                _cupLift[i] = Mathf.Lerp(_cupLift[i], targetLift, blend);
                _cupTilt[i] = Mathf.Lerp(_cupTilt[i], _cupTiltTarget[i], blend);
                if (Mathf.Abs(_cupLift[i] - targetLift) < 0.04f) _cupLift[i] = targetLift;
                if (Mathf.Abs(_cupTilt[i] - _cupTiltTarget[i]) < 0.04f) _cupTilt[i] = _cupTiltTarget[i];
                float shakeX = 0f;
                if (_cupShakeRemaining[i] > 0f)
                {
                    _cupShakeRemaining[i] = Mathf.Max(0f, _cupShakeRemaining[i] - dt);
                    float progress = 1f - (_cupShakeRemaining[i] / MiniTableTheme.CupShakeDuration);
                    // A11Y18-07: Reduce Motion acikken fincan sarsintisi kapali.
                    shakeX = A11ySettings.ReduceMotion ? 0f : PopMath.ShakeOffset(progress, MiniTableTheme.CupShakeAmplitude);
                }
                rect.anchoredPosition = new Vector2(_cupBasePositions[i].x + shakeX,
                    _cupBasePositions[i].y + _cupLift[i]);
                rect.localRotation = Quaternion.Euler(0f, 0f, _cupTilt[i]);
                ApplyCupShadowLift(i, shakeX, _cupLift[i]);
            }
        }

        private void RefreshActionStylesIfChanged()
        {
            if (_actionsRoot == null) return;
            var signature = new System.Text.StringBuilder();
            Button[] buttons = _actionsRoot.GetComponentsInChildren<Button>(false);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                var label = buttons[i].GetComponentInChildren<TextMeshProUGUI>(true);
                // Yeni üretilen düğmeler aynı etiketle gelse bile yeniden stillenir.
                signature.Append(buttons[i].GetEntityId().ToString()).Append(':')
                    .Append(buttons[i].interactable ? '1' : '0').Append(':')
                    .Append(label != null ? label.text : buttons[i].name).Append('|');
            }
            string sig = signature.ToString();
            if (sig == _actionsSignature) return;
            _actionsSignature = sig;
            StyleStreetActions(buttons);
        }

        private Image FindTemplateImage(string childName)
        {
            Transform child = transform.Find(childName);
            return child != null ? child.GetComponent<Image>() : null;
        }

        private void StyleStreetActions(Button[] buttons)
        {
            int count = 0;
            for (int i = 0; i < buttons.Length; i++) if (buttons[i] != null) count++;
            if (count == 0) return;
            Image greenTemplate = FindTemplateImage("StartHandButton");
            Image redTemplate = FindTemplateImage("CheatButton");
            Image creamTemplate = FindTemplateImage("BetMinusButton");
            int index = 0;
            for (int i = 0; i < buttons.Length; i++)
            {
                Button button = buttons[i];
                if (button == null) continue;
                string labelText = "";
                TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null) labelText = label.text ?? "";
                // A11Y18-04: pasif aksiyon (ör. çağrı seçilmeden Roll dice) kilit
                // metniyle işaretlenir; taban etiket deterministik geri alınır.
                const string lockPrefix = LockedActionPrefix;
                bool hadLockPrefix = labelText.StartsWith(lockPrefix, StringComparison.OrdinalIgnoreCase);
                string baseLabel = hadLockPrefix ? labelText.Substring(lockPrefix.Length) : labelText;
                string lower = baseLabel.ToLowerInvariant();
                bool isRoll = lower.Contains("roll");
                bool enabled = button.interactable;
                if (label != null)
                {
                    string displayed = enabled ? baseLabel : lockPrefix + baseLabel;
                    if (label.text != displayed) label.text = displayed;
                }
                Color bg = ActionButtonBackground(baseLabel);
                Color fg = ActionButtonForeground(baseLabel);

                // VP8-17 / BUG-R9-04: yeşil Higher/Roll ve altın Cash out koyu mürekkep,
                // kırmızı Lower krem metin (tümü ≥4.5:1). Düğmeler panelin kapsül diliyle
                // (START HAND yeşil, CHEAT kırmızı, krem ikincil) aynı 9-slice sprite'ı kullanır.
                var rect = button.GetComponent<RectTransform>();
                UiLayoutRect actionRect = StreetMiniTableLayout.ActionButtonRect(index, count, isRoll);
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(actionRect.X, -actionRect.Y);
                rect.sizeDelta = new Vector2(actionRect.Width, actionRect.Height);

                var layoutElement = button.GetComponent<LayoutElement>();
                if (layoutElement != null) layoutElement.ignoreLayout = true;

                var image = button.GetComponent<Image>();
                if (image != null)
                {
                    Sprite themed = null;
                    if (lower.Contains("cash")) themed = ThemeSprite("BtnGold");
                    else if (lower.Contains("lower")) themed = ThemeSprite("BtnRed");
                    else if (lower.Contains("higher") || isRoll) themed = ThemeSprite("BtnGreen");
                    else themed = ThemeSprite("BtnNavy");
                    if (themed != null)
                    {
                        image.sprite = themed;
                        image.type = Image.Type.Sliced;
                        image.pixelsPerUnitMultiplier = 1f;
                        image.color = Color.white;
                    }
                    else
                    {
                        Image template = null;
                        bool tint = false;
                        if (lower.Contains("cash"))
                        {
                            template = creamTemplate;
                            tint = true;
                        }
                        else if (lower.Contains("lower"))
                        {
                            template = redTemplate;
                        }
                        else if (lower.Contains("higher") || isRoll)
                        {
                            template = greenTemplate;
                        }
                        Sprite pill = template != null ? template.sprite : null;
                        if (pill != null)
                        {
                            image.sprite = pill;
                            image.type = Image.Type.Sliced;
                            image.color = tint ? bg : Color.white;
                            if (template != null) image.pixelsPerUnitMultiplier = template.pixelsPerUnitMultiplier;
                        }
                        else
                        {
                            image.sprite = null;
                            image.type = Image.Type.Simple;
                            image.color = bg;
                        }
                    }
                    // HCI18-11: pasif aksiyon (çağrı seçilmeden Roll dice) aktif yeşil
                    // görünmesin — desatüre koyu ton, açık gri etiket, tıklanamaz.
                    image.color = enabled ? image.color : DisabledGreenTint;
                }
                ColorBlock actionColors = button.colors;
                actionColors.disabledColor = Color.white;
                actionColors.colorMultiplier = 1f;
                button.colors = actionColors;
                if (!enabled)
                {
                    // CanvasRenderer'ı yeni disabled tonuyla tazele (eski 0.75 gri kalmasın).
                    button.interactable = true;
                    button.interactable = false;
                }
                var outline = button.GetComponent<Outline>();
                if (outline == null) outline = button.gameObject.AddComponent<Outline>();
                var frame = button.GetComponent<StreetActionHoverFrame>();
                if (frame == null) frame = button.gameObject.AddComponent<StreetActionHoverFrame>();
                frame.ResetFrame(outline);
                UiPressPop.Attach(button);

                if (label != null)
                {
                    StyleText(label, isRoll ? StreetMiniTableLayout.ActionFontSizeRoll : StreetMiniTableLayout.ActionFontSize,
                        StreetMiniTableLayout.ActionFontSizeMin, enabled ? fg : DisabledActionForeground,
                        TextAlignmentOptions.Center, FontStyles.Bold, false, true);
                    var labelRect = label.rectTransform;
                    labelRect.anchorMin = Vector2.zero;
                    labelRect.anchorMax = Vector2.one;
                    labelRect.offsetMin = new Vector2(16f, 2f);
                    labelRect.offsetMax = new Vector2(-16f, -2f);
                }
                index++;
            }
        }

        private void WireButton(string path, UnityEngine.Events.UnityAction onClick)
        {
            Button button = UiLookup.FindComponent<Button>(transform, path);
            if (button != null) button.onClick.AddListener(onClick);
        }

        public bool IsTableOpen
        {
            get
            {
                if (_root == null) EnsureInitialized();
                return _root != null && _root.activeSelf;
            }
        }

        public void ShowFor(GameKind kind, string displayName)
        {
            EnsureInitialized();
            _currentKind = kind;
            _isShellKind = kind == GameKind.ShellGame;
            ApplyCornerBackdrop(kind);
            if (_root != null) _root.SetActive(true);
            UiLookup.SetText(_titleText, MiniTableTheme.HeadingFor(kind));
            if (_subtitleText != null) _subtitleText.text = MiniTableTheme.SubtitleFor(kind);
            SetResult("", true);
            if (_hiLoVisual != null) _hiLoVisual.SetActive(kind == GameKind.HiLo);
            if (_crapsVisual != null) _crapsVisual.SetActive(kind == GameKind.StreetCraps);
            if (_shellVisual != null) _shellVisual.SetActive(kind == GameKind.ShellGame);
            if (_highVisual != null) _highVisual.SetActive(kind == GameKind.HighCard);
            UpdateShellInfoVisibility();
            StopShuffle();
            _cupMarkPosition = -1;
            if (_cupMarks != null)
                for (int i = 0; i < _cupMarks.Length; i++)
                    if (_cupMarks[i] != null) _cupMarks[i].gameObject.SetActive(false);
            ResetCupReveal();
            if (_lossVignette != null) _lossVignette.gameObject.SetActive(false);
            // V60: masa yeniden açılınca START HAND görünür ve üç kâğıt ipucu
            // el öncesi durumuna döner (önceki elin sonuç metni kalmaz).
            UiLookup.SetActive(transform, "StartHandButton", StreetMiniTableLayout.StartHandButtonVisible(true));
            if (_isShellKind) SetCupsPlayable(false);
            // GAMEART-1: modal açılışı 180 ms fade + scale (PopMath.PanelIntro).
            if (_panelPop == null) _panelPop = UiPopTween.Ensure(gameObject);
            if (_panelPop != null) _panelPop.PlayPanelIntro(0.18f, true);
            OpenCloseScope();
        }

        public void Hide()
        {
            EnsureInitialized();
            CloseCloseScope();
            StopShuffle();
            ResetCupReveal();
            if (_root != null) _root.SetActive(false);
        }

        // PT263-01: panel dışı karartma (DimImage) tıklaması da kapatma isteği üretir.
        private void EnsureBackdropRelay()
        {
            if (_cornerBackdrop == null) return;
            _cornerBackdrop.raycastTarget = true;
            _backdropRelay = _cornerBackdrop.GetComponent<MiniTableBackdropRelay>();
            if (_backdropRelay == null)
                _backdropRelay = _cornerBackdrop.gameObject.AddComponent<MiniTableBackdropRelay>();
            _backdropRelay.Clicked = RequestClose;
        }

        // A11Y18-01 deseni: masa açıkken FocusNavigator kapsamı açılır; Esc en üstteki
        // kapsamın EscapeAction'ını (RequestClose) çalıştırır. Hide kapsamı kapatır.
        private void OpenCloseScope()
        {
            if (_root == null) return;
            FocusNavigator.OpenScope(this, _root, null, RequestClose);
        }

        private void CloseCloseScope()
        {
            FocusNavigator.CloseScope(this);
        }

        /// <summary>
        /// PT263-01: X / Esc / panel dışı DimImage tıklamasının ortak kapatma isteği.
        /// El sürerken (fiş rayı pasifken) masa açık kalır. Aksi halde CloseButton'ın
        /// runtime onClick hattı (StreetPlayPanel.Awake → OnCloseTableClicked →
        /// CloseTableModal) çalıştırılır; dinleyici yoksa görünüm kapanır.
        /// </summary>
        public void RequestClose()
        {
            EnsureInitialized();
            if (!IsTableOpen) return;
            if (!_betEditable) return;
            if (_closeButton == null)
            {
                Transform close = transform.Find("CloseButton");
                if (close != null) _closeButton = close.GetComponent<Button>();
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.Invoke();
                if (!IsTableOpen) return;
            }
            Hide();
        }

        public void SetInfoText(string text)
        {
            UiLookup.SetText(_infoText, text ?? "");
        }

        public void SetCheatHint(string text)
        {
            UiLookup.SetText(_cheatHintText, text ?? "");
        }

        public void SetResult(string text, bool favourable)
        {
            string value = text ?? "";
            _lastResultText = value;
            _lastResultFavourable = favourable;
            UiLookup.SetText(_resultText, value);
            if (_resultText != null)
                _resultText.color = ResultForeground(favourable);
            // UI-G4: kazanan Hi-Lo kartı altın çerçeve + kısa parlama (host ile aynı dil).
            bool winCard = favourable && !string.IsNullOrEmpty(value) && _openCardImage != null
                && _openCardImage.sprite != null && _openCardImage.enabled;
            if (_openCardOutline != null)
            {
                _openCardOutline.effectColor = winCard
                    ? new Color(UiTheme.Gold400.r, UiTheme.Gold400.g, UiTheme.Gold400.b, 0.95f)
                    : new Color(0f, 0f, 0f, 0f);
            }
            if (winCard && _openCardGlow != null)
            {
                _openCardGlow.gameObject.SetActive(true);
                if (_openCardGlowFlash != null) _openCardGlowFlash.Play();
            }
            if (string.IsNullOrEmpty(value))
            {
                _revealDone = false;
                return;
            }
            int net;
            if (!MiniTableTheme.TryParseNetAmount(value, out net))
            {
                if (value.StartsWith("Cheat", StringComparison.OrdinalIgnoreCase)) _revealDone = false;
                return;
            }
            if (net == 0) return;
            bool won = MiniTableTheme.IsWinningResult(favourable, net);
            if (won) CoinFlyFx.PlayFrom(_resultText != null ? _resultText.transform : transform, net);
            Vector2 floatPoint = MiniTableTheme.CashFloatPoint(_currentKind, _lastClickedCup);
            FloatingCashText.Play(transform, floatPoint.x, floatPoint.y, MiniTableTheme.SignedCashText(net),
                won ? MiniGameJuice.GainGold : MiniGameJuice.LossRed, 42f);
            if (won)
            {
                if (!_isShellKind)
                {
                    PlayWinBurst(new Vector2(590f, 280f));
                    if (_particleFx != null) _particleFx.Play(18, new Vector2(590f, 280f), UiTheme.Gold400, 430f);
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
                }
            }
            else if (net < 0 && !_isShellKind)
            {
                PlayLossVignette();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
            }
        }

        private void PlayWinBurst(Vector2 panelPoint)
        {
            if (_winBurst == null) return;
            PlaceFixedNode(_winBurst.transform,
                new UiLayoutRect(panelPoint.x - 180f, panelPoint.y - 110f, 360f, 220f));
            if (_particleFx != null && _particleFx.transform.parent == transform)
                _winBurst.transform.SetSiblingIndex(_particleFx.transform.GetSiblingIndex());
            _winBurst.gameObject.SetActive(true);
            if (_winBurstFlash != null) _winBurstFlash.Play(0.55f);
        }

        private void PlayLossVignette()
        {
            if (_lossVignette == null) return;
            _lossVignette.gameObject.SetActive(true);
            if (_particleFx != null && _particleFx.transform.parent == transform)
                _lossVignette.transform.SetSiblingIndex(_particleFx.transform.GetSiblingIndex());
            if (_lossVignetteFlash != null) _lossVignetteFlash.Play(0.62f);
        }

        /// <summary>
        /// PT263-03: fiş tıklanabilir mi — el düzenlenebilirken fiş değeri bahse
        /// eklenir ve tavan kırpması sonrası bahis değişir. Ör. bahis $15, tavan $29
        /// iken $25 fişi $29 yapacağı için seçilebilir kalır (StreetBetChips.AddChip
        /// ile kırpılır); yalnız bahis zaten tavan/el açıkken fiş pasifleşir.
        /// </summary>
        public static bool IsBetChipSelectable(int bet, int chipValue, int minBet, int maxBet, bool editable)
        {
            if (!editable || chipValue <= 0) return false;
            return StreetBetChips.AddChip(bet, chipValue, minBet, maxBet) != bet;
        }

        public void SetBetInfo(int bet, int minBet, int maxBet, int cash, bool editable)
        {
            _betEditable = editable;
            UiLookup.SetText(_betText, "BET $" + bet);
            UiLookup.SetText(_maxBetText,
                "Max $" + maxBet + " · min $" + minBet + " · cash $" + cash);
            _selectedRailChipIndex = StreetMiniTableLayout.SelectedRailChipIndex(bet);
            ApplyHiLoRailSelection();
            _selectedBetChipIndex = MiniTableTheme.SelectedBetChipIndex(bet);
            ApplyBetChipSelection();
            SetBetControlAvailable("BetMinusButton", editable && bet > minBet);
            SetBetControlAvailable("BetPlusButton", editable && bet < maxBet);
            for (int i = 0; i < MiniTableTheme.BetChipValues.Length; i++)
            {
                int amount = MiniTableTheme.BetChipValues[i];
                SetBetControlAvailable("Chip" + amount + "Button",
                    IsBetChipSelectable(bet, amount, minBet, maxBet, editable));
            }
            // V66: raf pasif olduğu için kapalı fiş solmaz; etkileşimli alttaki
            // sıra zaten SetBetControlAvailable ile opaklıkla pasifleşir.
            UiLookup.SetActive(transform, "StartHandButton", StreetMiniTableLayout.StartHandButtonVisible(editable));
            bool canStartHand = editable && maxBet >= minBet && string.IsNullOrEmpty(_startHandBlockedLabel);
            SetButtonInteractable("StartHandButton", canStartHand);
            ApplyStartHandVisual(canStartHand);
        }

        /// <summary>
        /// HCI18-11: START HAND görünümü etkileşim durumuyla tek kaynaktan senkron.
        /// Aktif: parlak yeşil + krem etiket; pasif (el açık / limit / kilit):
        /// desatüre koyu zemin + açık gri etiket, tıklanamaz. Sahne koyu
        /// ColorTint disabled rengini kullanmadığı için zemin Image.color ile verilir.
        /// </summary>
        private void ApplyStartHandVisual(bool interactable)
        {
            Transform start = transform.Find("StartHandButton");
            if (start == null) return;
            var image = start.GetComponent<Image>();
            if (image != null)
                image.color = interactable ? StartHandActiveBodyColor : StartHandDisabledBodyColor;
            Color foreground = interactable ? StartHandActiveForeground : DisabledActionForeground;
            TextMeshProUGUI label = UiLookup.FindText(start, "Label");
            if (label != null) label.color = foreground;
            Transform icon = start.Find("TblButtonIcon");
            if (icon != null)
            {
                var iconImage = icon.GetComponent<Image>();
                if (iconImage != null) iconImage.color = foreground;
            }
            Button button = start.GetComponent<Button>();
            if (button != null)
            {
                ColorBlock colors = button.colors;
                colors.disabledColor = Color.white;
                colors.colorMultiplier = 1f;
                button.colors = colors;
            }
        }

        /// <summary>
        /// Masa başı / gece el sınırı ya da kapalı masa: START HAND kilitlenir ve
        /// etiketi nedeni söyler. Boş metin normal "START HAND"e döner. SetBetInfo'dan
        /// önce çağrılır; etkileşim orada hesaplanır.
        /// </summary>
        public void SetStartHandBlocked(string blockedLabel)
        {
            _startHandBlockedLabel = blockedLabel ?? "";
            Transform start = transform.Find("StartHandButton");
            TextMeshProUGUI label = start != null ? UiLookup.FindText(start, "Label") : null;
            UiLookup.SetText(label, _startHandBlockedLabel.Length > 0 ? _startHandBlockedLabel : StartHandLabel);
            // Oynat oku "bas" der; kilitliyken yalnız neden okunur.
            Transform icon = start != null ? start.Find("TblButtonIcon") : null;
            if (icon != null) icon.gameObject.SetActive(_startHandBlockedLabel.Length == 0);
        }

        private void SetButtonInteractable(string path, bool interactable)
        {
            Button button = UiLookup.FindComponent<Button>(transform, path);
            if (button != null) button.interactable = interactable;
        }

        // ---------------------------------------------------------- Hi-Lo

        public void SetHiLoCards(Sprite openSprite, string openLabel, Sprite nextSprite, string nextLabel, string potText)
        {
            SetCardImage(_openCardImage, openSprite);
            SetCardImage(_nextCardImage, nextSprite);
            UiLookup.SetText(_openCardLabel, openLabel ?? "");
            UiLookup.SetText(_nextCardLabel, nextLabel ?? "");
            UiLookup.SetText(_potText, potText ?? "");
            if (_hiLoOpenPlaceholder != null)
                _hiLoOpenPlaceholder.SetActive(openSprite == null);
            RefreshHiLoPromptState();
            RefreshHiLoIdleGuideVisibility();
        }

        public void ShowHiLoResult(CardState previous, CardState drawn, string actionId)
        {
            bool cashOut = actionId == MiniGameActionIds.CashOut;
            SetHiLoCards(GetCardSprite(previous), CardLabel(previous),
                cashOut ? null : GetCardSprite(drawn), cashOut ? "" : CardLabel(drawn), "");
            string call = actionId == MiniGameActionIds.GuessHigh ? "Higher" : "Lower";
            string actual = drawn.Rank == previous.Rank ? "Same rank"
                : drawn.Rank > previous.Rank ? "Higher" : "Lower";
            UiLookup.SetText(_hiLoPromptText, cashOut ? "Cashed out" : "Your call: " + call + " · Draw: " + actual);
        }

        public Sprite CardBackSprite { get { return _cardBackSprite; } }

        public Sprite GetCardSprite(CardState card)
        {
            int index = CardSpriteIndex(card.Rank, card.Suit);
            if (index < 0 || _cardSprites == null || index >= _cardSprites.Length) return null;
            return _cardSprites[index];
        }

        public static int CardSpriteIndex(int rank, Suit suit)
        {
            if (rank < 1 || rank > 13) return -1;
            return (int)suit * 13 + (rank - 1);
        }

        /// <summary>Art/Cards dosya adı rütbe belirteci (As=A, 2..9=02..09, 10, J/Q/K).</summary>
        public static string CardRankToken(int rank)
        {
            switch (rank)
            {
                case 1: return "A";
                case 11: return "J";
                case 12: return "Q";
                case 13: return "K";
                default:
                    if (rank == 10) return "10";
                    return rank >= 2 && rank <= 9 ? "0" + rank : rank.ToString();
            }
        }

        public static string CardLabel(CardState card)
        {
            string rank;
            switch (card.Rank)
            {
                case 1: rank = "A"; break;
                case 11: rank = "J"; break;
                case 12: rank = "Q"; break;
                case 13: rank = "K"; break;
                default: rank = card.Rank.ToString(); break;
            }
            string suit;
            switch (card.Suit)
            {
                case Suit.Hearts: suit = "hearts"; break;
                case Suit.Diamonds: suit = "diamonds"; break;
                case Suit.Clubs: suit = "clubs"; break;
                default: suit = "spades"; break;
            }
            return rank + " of " + suit;
        }

        private static void SetCardImage(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.enabled = sprite != null;
            image.preserveAspect = true;
        }

        // ---------------------------------------------------------- Barbut

        private int _lastDie1;
        private int _lastDie2;

        public void SetDiceFaces(int die1, int die2, string sumText)
        {
            bool changed = die1 != _lastDie1 || die2 != _lastDie2;
            _lastDie1 = die1;
            _lastDie2 = die2;
            SetCardImage(_dice1Image, GetDiceSprite(die1));
            SetCardImage(_dice2Image, GetDiceSprite(die2));
            _diceResultHighlight = die1 > 0 && die2 > 0;
            if (_dice1Shadow != null) _dice1Shadow.gameObject.SetActive(_diceResultHighlight);
            if (_dice2Shadow != null) _dice2Shadow.gameObject.SetActive(_diceResultHighlight);
            UiLookup.SetText(_diceSumText, sumText ?? "");
            StyleText(_diceSumText, _diceResultHighlight ? MiniTableTheme.DiceResultFontSize : 24f, 20f,
                _diceResultHighlight ? MiniTableTheme.GoldBright : UiTheme.Cream100,
                TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            if (_diceSumGlow != null)
            {
                _diceSumGlow.gameObject.SetActive(_diceResultHighlight);
                if (_diceResultHighlight && changed && _diceSumGlowFlash != null) _diceSumGlowFlash.Play(0.5f);
            }
            if (_diceResultHighlight && changed)
            {
                _dicePopActive = true;
                _dicePopElapsed = 0f;
                if (_dice1Image != null) _dice1Image.rectTransform.localScale = new Vector3(1.26f, 1.26f, 1f);
                if (_dice2Image != null) _dice2Image.rectTransform.localScale = new Vector3(1.26f, 1.26f, 1f);
                if (_particleFx != null) _particleFx.Play(10, new Vector2(590f, 324f), UiTheme.Gold400, 300f);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayDice();
            }
        }

        public void HideDiceFaces(string sumText)
        {
            SetCardImage(_dice1Image, null);
            SetCardImage(_dice2Image, null);
            _lastDie1 = 0;
            _lastDie2 = 0;
            _diceResultHighlight = false;
            _dicePopActive = false;
            if (_dice1Shadow != null) _dice1Shadow.gameObject.SetActive(false);
            if (_dice2Shadow != null) _dice2Shadow.gameObject.SetActive(false);
            if (_dice1Image != null) _dice1Image.rectTransform.localScale = Vector3.one;
            if (_dice2Image != null) _dice2Image.rectTransform.localScale = Vector3.one;
            UiLookup.SetText(_diceSumText, sumText ?? "");
            StyleText(_diceSumText, 24f, 20f, UiTheme.Cream100,
                TextAlignmentOptions.Center, FontStyles.Bold, false, true);
            if (_diceSumGlow != null) _diceSumGlow.gameObject.SetActive(false);
        }

        public void SetCrapsGuess(string guess)
        {
            _lastGuess = guess ?? "";
            ApplyCrapsGuessVisual();
        }

        public Sprite GetDiceSprite(int face)
        {
            if (face < 1 || face > 6 || _diceFaceSprites == null || face >= _diceFaceSprites.Length) return null;
            return _diceFaceSprites[face];
        }

        // ---------------------------------------------------------- Üç kâğıt

        /// <summary>Üç kâğıt ipucu metnini doğrudan yazar (durum makinesi dışından).</summary>
        public void SetShellPrompt(string text)
        {
            if (_shellPromptText != null) UiLookup.SetText(_shellPromptText, text ?? "");
        }

        public void StartShuffle()
        {
            // FP-6: uc kagit karistirma sesi (card-shuffle + card-fan havuzu).
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCardShuffle();
            _shuffling = true;
            _shuffleSeconds = 0f;
            _revealDone = false;
            SetShellPrompt(ShellShufflePrompt);
            _cupsPlayable = false;
            SetCupsInteractable(false);
            ResetCupReveal();
        }

        public bool IsShuffling { get { return _shuffling; } }

        public void SetCupsPlayable(bool playable)
        {
            _cupsPlayable = playable;
            if (!_shuffling && !_revealDone)
                SetShellPrompt(playable ? ShellPickPrompt : ShellIdlePrompt);
            SetCupsInteractable(playable && !_shuffling);
            if (!playable && !_shuffling && _isShellKind && !_revealDone
                && _cupMarkPosition >= 0 && _lastClickedCup >= 0 && !string.IsNullOrEmpty(_lastResultText))
            {
                RevealCupOutcome(_cupMarkPosition);
            }
        }

        private void SetCupsInteractable(bool interactable)
        {
            if (_cupButtons == null) return;
            for (int i = 0; i < _cupButtons.Length; i++)
                if (_cupButtons[i] != null) _cupButtons[i].interactable = interactable;
        }

        /// <summary>Hile işareti/ortaya çıkan kupa işareti: -1 gizler.</summary>
        public void SetCupMark(int position)
        {
            _cupMarkPosition = position;
            if (position < 0 && !_shuffling)
            {
                ResetCupPositions();
                if (!_cupsPlayable) SetCupsPlayable(false);
            }
            if (_cupMarks != null)
            {
                for (int i = 0; i < _cupMarks.Length; i++)
                {
                    if (_cupMarks[i] == null) continue;
                    _cupMarks[i].gameObject.SetActive(i == position);
                    _cupMarks[i].color = UiTheme.Gold400;
                }
            }
            if (_isShellKind && position >= 0 && _lastClickedCup >= 0 && !_revealDone
                && !string.IsNullOrEmpty(_lastResultText))
            {
                RevealCupOutcome(position);
            }
        }

        private void OnCupButtonClicked(int index)
        {
            if (_shuffling || !_cupsPlayable) return;
            _lastClickedCup = index;
            _revealDone = false;
            StopShellRevealFx();
            HidePearl();
            if (_cupLiftTarget != null)
            {
                for (int i = 0; i < _cupLiftTarget.Length; i++)
                {
                    if (i == index) continue;
                    _cupLiftTarget[i] = 0f;
                    _cupTiltTarget[i] = 0f;
                }
            }
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCard();
            if (CupClicked != null) CupClicked(index);
        }

        private void RevealCupOutcome(int revealedPosition)
        {
            if (_revealDone) return;
            if (!_isShellKind || _lastClickedCup < 0 || _lastClickedCup >= MiniTableTheme.CupCount) return;
            if (revealedPosition < 0) return;
            _revealDone = true;
            _cupsPlayable = false;
            SetCupsInteractable(false);
            int clicked = _lastClickedCup;
            bool correct = revealedPosition == clicked;
            _cupLiftTarget[clicked] = MiniTableTheme.CupRevealLift;
            _cupTiltTarget[clicked] = MiniTableTheme.CupRevealTiltFor(clicked);
            Vector2 cupPoint = new Vector2(590f + MiniTableTheme.CupCenterX[clicked], 292f);
            SetShellPrompt(ShellOutcomePrompt(correct, revealedPosition));
            StartShellRevealFx(clicked, correct);
            if (correct)
            {
                ShowPearlAt(clicked);
                PlayWinBurst(cupPoint);
                if (_particleFx != null) _particleFx.Play(18, cupPoint, UiTheme.Gold400, 430f);
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
            }
            else
            {
                HidePearl();
                _cupShakeRemaining[clicked] = MiniTableTheme.CupShakeDuration;
                PlayLossVignette();
                if (AudioManager.Instance != null) AudioManager.Instance.PlayError();
            }
        }

        private void ResetCupReveal()
        {
            if (_cupLift != null)
            {
                for (int i = 0; i < _cupLift.Length; i++)
                {
                    _cupLift[i] = 0f;
                    _cupLiftTarget[i] = 0f;
                    _cupTilt[i] = 0f;
                    _cupTiltTarget[i] = 0f;
                    _cupShakeRemaining[i] = 0f;
                }
            }
            if (_cupRects != null && !_shuffling)
            {
                for (int i = 0; i < _cupRects.Length; i++)
                {
                    if (_cupRects[i] == null) continue;
                    _cupRects[i].anchoredPosition = _cupBasePositions[i];
                    _cupRects[i].localRotation = Quaternion.identity;
                }
            }
            if (_cupHovered != null)
                for (int i = 0; i < _cupHovered.Length; i++) _cupHovered[i] = false;
            StopShellRevealFx();
            HidePearl();
            ResetCupShadows();
            _revealDone = false;
            _lastClickedCup = -1;
        }

        // ---------------------------------------------------------- P12 kupa FX (kaldırma → çatlama/patlama)

        public const int ShellRevealFxFrameCount = 6;
        public const float ShellRevealFxFrameSeconds = 0.085f;
        public const int ShellRevealFxWinHoldFrame = 2;

        /// <summary>Kazanma dizisi: kaldırma (1) → eğilme (2) → havada parıltı (3).</summary>
        public static readonly int[] ShellRevealFxWinFrames = { 0, 1, 2 };
        /// <summary>Kayıp dizisi: kaldırma (1) → devirme (4) → çatlama (5) → patlama (6).</summary>
        public static readonly int[] ShellRevealFxLoseFrames = { 0, 3, 4, 5 };

        public static int ShellRevealFxStepCount(bool correct)
        {
            return correct ? ShellRevealFxWinFrames.Length : ShellRevealFxLoseFrames.Length;
        }

        public static int ShellRevealFxFrameAt(bool correct, int step)
        {
            int[] frames = correct ? ShellRevealFxWinFrames : ShellRevealFxLoseFrames;
            int clamped = Mathf.Clamp(step, 0, frames.Length - 1);
            return frames[clamped];
        }

        private Sprite ShellCupFxSprite(int frameIndex)
        {
            if (_shellCupFxSprites == null || frameIndex < 0 || frameIndex >= _shellCupFxSprites.Length)
                return null;
            return _shellCupFxSprites[frameIndex];
        }

        private void StartShellRevealFx(int cupIndex, bool correct)
        {
            if (_cupImages == null || cupIndex < 0 || cupIndex >= _cupImages.Length) return;
            if (ShellCupFxSprite(ShellRevealFxFrameAt(correct, 0)) == null) return;
            _shellRevealFxActive = true;
            _shellRevealFxCorrect = correct;
            _shellRevealFxStep = 0;
            _shellRevealFxTimer = 0f;
            _shellRevealFxCupIndex = cupIndex;
            ApplyShellRevealFxSprite(ShellRevealFxFrameAt(correct, 0));
        }

        private void ApplyShellRevealFxSprite(int frameIndex)
        {
            if (_cupImages == null || _shellRevealFxCupIndex < 0 || _shellRevealFxCupIndex >= _cupImages.Length)
                return;
            Image image = _cupImages[_shellRevealFxCupIndex];
            Sprite sprite = ShellCupFxSprite(frameIndex);
            if (image != null && sprite != null) image.sprite = sprite;
        }

        private void UpdateShellRevealFx(float dt)
        {
            if (!_shellRevealFxActive || dt <= 0f) return;
            _shellRevealFxTimer += dt;
            while (_shellRevealFxActive && _shellRevealFxTimer >= ShellRevealFxFrameSeconds)
            {
                _shellRevealFxTimer -= ShellRevealFxFrameSeconds;
                _shellRevealFxStep++;
                if (_shellRevealFxStep >= ShellRevealFxStepCount(_shellRevealFxCorrect))
                {
                    FinishShellRevealFx();
                    break;
                }
                ApplyShellRevealFxSprite(ShellRevealFxFrameAt(_shellRevealFxCorrect, _shellRevealFxStep));
            }
        }

        private void FinishShellRevealFx()
        {
            _shellRevealFxActive = false;
            if (_cupImages == null || _shellRevealFxCupIndex < 0 || _shellRevealFxCupIndex >= _cupImages.Length)
                return;
            Image image = _cupImages[_shellRevealFxCupIndex];
            if (image == null) return;
            if (_shellRevealFxCorrect)
            {
                Sprite hold = ShellCupFxSprite(ShellRevealFxWinHoldFrame);
                image.sprite = hold != null ? hold : _baseCupSprite;
            }
            else
            {
                Sprite empty = ThemeSprite("ShellCupEmpty");
                image.sprite = empty != null ? empty : _baseCupSprite;
            }
        }

        private void StopShellRevealFx()
        {
            _shellRevealFxActive = false;
            _shellRevealFxTimer = 0f;
            _shellRevealFxCupIndex = -1;
            if (_cupImages == null) return;
            for (int i = 0; i < _cupImages.Length; i++)
            {
                if (_cupImages[i] == null || _baseCupSprite == null) continue;
                _cupImages[i].sprite = _baseCupSprite;
            }
        }

        public void RevealCup(int position)
        {
            StopShuffle();
            // Önce işaret: SetCupsPlayable(false) açılışı _cupMarkPosition ile tetikler.
            SetCupMark(position);
            SetCupsPlayable(false);
            if (_cupRects == null || position < 0 || position >= _cupRects.Length) return;
            // UpdateCupMotion konumu her karede yazar; kazanan kupa kaldırma hedefiyle açılır.
            if (_cupLiftTarget != null && position < _cupLiftTarget.Length)
                _cupLiftTarget[position] = MiniTableTheme.CupRevealLift;
            ShowPearlAt(position);
            // Oyuncu seçim yaptıysa sonuç ipucu (RevealCupOutcome) korunur; yalnız nötr
            // açılışta "Pearl under cup N" yazılır. Eski "Pick a cup to lift." geri gelmez.
            if (!_revealDone || _lastClickedCup < 0)
                SetShellPrompt(ShellRevealPrompt(position));
        }

        /// <summary>Açılış ipucu masanın başlığıyla aynı dili konuşur ("3 CUPS · ONE PEARL").</summary>
        public static string ShellRevealPrompt(int position)
        {
            return "Pearl under cup " + (position + 1);
        }

        private void StopShuffle()
        {
            _shuffling = false;
            ResetCupPositions();
        }

        private void ResetCupPositions()
        {
            if (_cupRects != null)
            {
                for (int i = 0; i < _cupRects.Length; i++)
                {
                    if (_cupRects[i] == null) continue;
                    _cupRects[i].anchoredPosition = _cupBasePositions[i];
                    _cupRects[i].localRotation = Quaternion.identity;
                }
            }
            if (_cupLift != null)
                for (int i = 0; i < _cupLift.Length; i++)
                {
                    _cupLift[i] = 0f;
                    _cupTilt[i] = 0f;
                }
            ResetCupShadows();
        }

        // ---------------------------------------------------------- Yüksek kart

        public void SetHighCards(Sprite playerSprite, string playerLabel, Sprite drawnSprite, string drawnLabel)
        {
            SetCardImage(_playerCardImage, playerSprite);
            SetCardImage(_drawnCardImage, drawnSprite);
            UiLookup.SetText(_playerCardLabel, playerLabel ?? "");
            UiLookup.SetText(_drawnCardLabel, drawnLabel ?? "");
        }
    }

    /// <summary>
    /// FIX-13 / VP8-17: sokak mini masa aksiyon düğmelerinde hover/seçili durumu
    /// altın çerçeveyle (Amber300, 3 px) gösterir. Tıklanan düğme seçili kalır;
    /// aynı kökteki diğer aksiyonların seçimi temizlenir.
    /// </summary>
    public class StreetActionHoverFrame : UnityEngine.MonoBehaviour,
        UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler,
        UnityEngine.EventSystems.IPointerClickHandler
    {
        private Outline _outline;
        private bool _hovered;
        private bool _selected;

        public bool IsHighlighted { get { return _hovered || _selected; } }

        private void Awake()
        {
            if (_outline == null) _outline = GetComponent<Outline>();
            Apply();
        }

        private void OnDisable()
        {
            _hovered = false;
            _selected = false;
            Apply();
        }

        public void ResetFrame(Outline outline)
        {
            _outline = outline != null ? outline : GetComponent<Outline>();
            if (_outline == null) _outline = gameObject.AddComponent<Outline>();
            _hovered = false;
            _selected = false;
            Apply();
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            Apply();
        }

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData eventData)
        {
            _hovered = true;
            Apply();
        }

        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData eventData)
        {
            _hovered = false;
            Apply();
        }

        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData eventData)
        {
            Transform parent = transform.parent;
            if (parent != null)
            {
                StreetActionHoverFrame[] siblings = parent.GetComponentsInChildren<StreetActionHoverFrame>(true);
                for (int i = 0; i < siblings.Length; i++)
                    if (siblings[i] != this) siblings[i].SetSelected(false);
            }
            SetSelected(true);
        }

        private void Apply()
        {
            if (_outline == null) return;
            bool on = _hovered || _selected;
            _outline.effectColor = on
                ? StreetMiniTableView.ActionHighlightBorderColor
                : StreetMiniTableView.ActionIdleBorderColor;
            float width = on ? StreetMiniTableView.ActionHighlightBorderWidth
                : StreetMiniTableView.ActionIdleBorderWidth;
            _outline.effectDistance = new Vector2(width, -width);
        }
    }

    /// <summary>
    /// PT263-01: panel dışı karartma (DimImage) sol tıklamasını görünümün kapatma
    /// isteğine iletir. Selectable değildir; FocusNavigator odak halkasına girmez.
    /// </summary>
    public class MiniTableBackdropRelay : MonoBehaviour, UnityEngine.EventSystems.IPointerClickHandler
    {
        public Action Clicked;

        public void OnPointerClick(UnityEngine.EventSystems.PointerEventData eventData)
        {
            if (eventData == null || eventData.button != UnityEngine.EventSystems.PointerEventData.InputButton.Left) return;
            if (Clicked != null) Clicked();
        }
    }
}
