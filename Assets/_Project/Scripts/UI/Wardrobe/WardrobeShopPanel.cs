using System.Collections.Generic;
using System.Text;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>Gardırop kategorisi (üst sekmeler).</summary>
    public enum ShopCategory
    {
        All = 0,
        Suits = 1,
        Hats = 2,
        Accessories = 3
    }

    /// <summary>
    /// W2b kıyafet mağazası paneli (UI-G1 "butik vitrini").
    /// Sol tarafta 7 tam satırlık kaydırmalı liste: her satırda altın çerçeveli
    /// 68 px ikon madalyonu, 20 px parça adı, altın prestij çipi, krem fiyat
    /// çipi (coin ikonlu), yeşil OWNED/WORN rozeti ve kilitli parçalarda kilit
    /// ikonlu neden çipi. Sağda prova sahnesi (ayna + spot + zemin + daha büyük
    /// karakter) ve yapılandırılmış detay kartı; altta ikonlu Buy/Wear/Remove.
    /// Satır seçimi önizlemeyi günceller; Buy/Wear/Remove WardrobeManager
    /// üzerinden gider.
    /// </summary>
    public class WardrobeShopPanel : MonoBehaviour
    {
        [SerializeField] private Outfit[] outfitAssets;
        [SerializeField] private LayeredCharacterView previewView;

        private const int RowHeightInternal = 80;
        private const int RowSpacingInternal = 6;
        private const float IconSizeInternal = 68f;
        private const int VisibleRowsInternal = 7;
        private const float ListPaddingInternal = 8f;

        // FIX-9: yerlesim olculeri tek yerde; SceneBuilder ve 1920x1080 sinir
        // kutusu testleri ayni sabitleri kullanir.
        public const int RowHeight = RowHeightInternal;
        public const int RowSpacing = RowSpacingInternal;
        public const float IconSize = IconSizeInternal;
        public const int VisibleRows = VisibleRowsInternal;
        public const float ListPadding = ListPaddingInternal;
        public const float ViewportHeight = 2f * ListPadding + VisibleRows * RowHeight
            + (VisibleRows - 1) * RowSpacing;
        public const float PanelWidth = 1280f;
        public const float PanelHeight = 820f;
        public const float PanelScreenX = 320f;
        public const float PanelScreenY = 130f;
        // FIX-22 / VP10-08 + FIX-25 (r11 / BUG-R11-09): 9-slice lacivert-altın
        // çerçevenin görünür iç altın çizgisi panelin 25 px içinde kalır; sağ kenar
        // metin/çiplerinden en az 48 px iç pay (önceki 27 px'e göre +24 px) bırakmak
        // için tüm sağ sütun contentRight = 1204'te (dış kenardan 76 px, altın
        // çizgiden 51 px) biter. "Quality: Standard" panel çizgisinin içinde kalır.
        public const float VisibleFrameInset = 25f;
        public const float MinRightInnerPadding = 48f;
        public const float ContentRightInset = 96f;
        public const float ContentRight = PanelWidth - ContentRightInset;
        public const float ViewportX = 24f;
        public const float ViewportTop = 132f;
        public const float ViewportWidth = 660f;
        public const float ScrollbarX = 688f;
        public const float ScrollbarWidth = 12f;
        public const float PreviewX = 704f;
        public const float PreviewTop = 132f;
        public const float PreviewWidth = 300f;
        public const float PreviewHeight = 520f;
        public const float DetailX = 1016f;
        public const float DetailTop = 132f;
        public const float DetailWidth = ContentRight - DetailX;
        // HCI-R11-03: alt açıklama bloğu 14 px okunur punto ile 5 satıra sığsın
        // diye detay kartı 40 px uzar (bilek/buton bandı 716'da başlar, 24 px nefes).
        public const float DetailHeight = 560f;
        public const float ButtonTop = 716f;
        public const float ButtonWidth = 156f;
        public const float ButtonHeight = 52f;
        public const float ButtonGap = 6f;
        // V45: 20 px punto + sabit ikon yuvası + 8 px sağ pay ile "Buy $600"
        // tek satırda rahat sığar; "Buy $1,000" 16 px'e otomatik küçülür.
        public const float ButtonFontSize = 20f;
        // Ana eylem düğmeleri: ikon solda 12 px, 18 px; 8 px boşluk; metin 38 px'ten
        // başlar, sağda 8 px pay (ikon metne asla binmez).
        // ART retest12 (16*): ikon sol yuvarlak yaydan kırpılmasın diye 18 px
        // içeride ve 20 px; etiket 46 px'ten başlar, sağda 8 px pay kalır.
        public const float ButtonIconX = 18f;
        public const float ButtonIconSize = 20f;
        public const float ButtonIconGap = 8f;
        public const float ButtonTextLeft = ButtonIconX + ButtonIconSize + ButtonIconGap;
        public const float ButtonTextRightPad = 8f;
        public const float ButtonCharacterSpacing = 0.5f;
        public const float ButtonFontSizeMin = 16f;
        public const string BuyLockedLabel = "Locked";
        public const string BuyOwnedLabel = "Owned";
        public const float ScrollHintTop = 744f;
        public const float ScrollHintWidth = 672f;
        public const float SummaryTop = 88f;
        public const float SummaryHeight = 32f;
        public const float PrestigeX = 24f;
        public const float PrestigeWidth = 740f;
        public const float QualityWidth = 400f;
        public const float QualityX = ContentRight - QualityWidth;
        public const float CloseButtonX = ContentRight - 120f;
        public const float CloseButtonTop = 14f;
        public const float CloseButtonWidth = 120f;
        public const float CloseButtonHeight = 44f;
        public const float PrestigeFontSize = 22f;
        public const float PrestigeFontSizeMin = 16f;
        public const float QualityFontSize = 21f;
        public const float QualityFontSizeMin = 16f;
        public const float RowNameFontSize = 21f;
        public const float RowNameFontSizeMin = 16f;
        public const float RowMetaFontSize = 16f;
        public const float RowMetaFontSizeMin = 16f;
        public const float DetailFontSize = 20f;
        public const float DetailFontSizeMin = 16f;
        public const float ScrollHintFontSize = 16f;
        public const float ScrollHintFontSizeMin = 16f;
        public const float MinReachableIconPx = 64f;

        // ---- UI-G1 "oyun kartı" satır ölçüleri ----

        /// <summary>Satır ikon madalyonu (altın çerçeveli, 64–72 px hedefi).</summary>
        public const float RowMedallionSize = 68f;
        public const float RowMedallionX = 8f;
        public const float RowMedallionTop = 6f;
        /// <summary>Ad ve çiplerin sol hizası (madalyonun sağı).</summary>
        public const float RowTextLeft = 84f;
        public const float RowNameTop = 4f;
        public const float RowNameHeight = 28f;
        public const float RowChipTop = 38f;
        public const float RowChipHeight = 24f;
        public const float StatusBadgeTop = 7f;
        public const float StatusBadgeRight = 10f;
        public const float RowAccentWidth = 4f;
        /// <summary>Ad sütununun sağ boşluğu (durum rozeti için).</summary>
        public const float RowStatusReserve = 128f;

        // ---- kategori sekmeleri (başlık şeridi) ----

        public const int CategoryTabCount = 4;
        // A11Y18-06: sekmeler 44 px yükseklik (dokunma hedefi).
        public const float CategoryTabHeight = 44f;
        public const float CategoryTabGap = 8f;
        public const float CategoryTabTop = 20f;
        public const float CategoryTabWidth = 160f;
        public const float CategoryTabFontSize = 18f;
        public const string CategoryTabAllName = "CategoryTabAll";
        public const string CategoryTabSuitsName = "CategoryTabSuits";
        public const string CategoryTabHatsName = "CategoryTabHats";
        public const string CategoryTabAccessoriesName = "CategoryTabAccessories";

        // ---- prova sahnesi (ayna + spot + zemin) ----

        public const float StageCharacterWidth = 375f;
        public const float StageCharacterHeight = 500f;
        public const float StageCharacterTop = 4f;
        public const float MirrorWidth = 264f;
        public const float MirrorHeight = 436f;
        public const float MirrorTop = 26f;
        public const float FloorWidth = 244f;
        public const float FloorHeight = 34f;
        public const float FloorTop = 452f;
        public const float PlateTop = 480f;
        public const float PlateHeight = 30f;

        // ---- detay kartı (yapılandırılmış) ----

        public const float DetailPadX = 16f;
        public const float DetailInnerWidth = DetailWidth - 2f * DetailPadX;
        public const float DetailSlotTop = 14f;
        /// <summary>Detay kartı parça çipi başlangıç genişliği (metne göre büyür).</summary>
        public const float DetailSlotChipWidth = 84f;
        public const float DetailNameTop = 44f;
        public const float DetailNameHeight = 72f;
        public const float DetailDividerATop = 122f;
        public const float DetailNameFontSize = 22f;
        public const float DetailPrestigeTop = 130f;
        public const float DetailPrestigeLabelTop = 182f;
        public const float DetailPrestigeValueFontSize = 40f;
        public const float DetailPrestigeLabelFontSize = 16f;
        public const float DetailPriceTop = 210f;
        public const float DetailPriceFontSize = 22f;
        public const float DetailStatusTop = 244f;
        public const float DetailStatusHeight = 40f;
        public const float DetailDividerBTop = 288f;
        public const float DetailDescTop = 300f;
        public const float DetailDescFontSize = 16f;
        // V46: seçili satır görünüm dışına kaydırıldığında detay kartının
        // altındaki mini etiket ("Selected: Fedora / Above in list").
        public const float DetailListHintTop = 420f;
        public const float DetailListHintHeight = 48f;
        public const float DetailListHintFontSize = 16f;
        public const float DetailListHintFontSizeMin = 16f;
        // HCI18-26: Prestige/Quality'nin oyunda ne yaptığını kısa açıklama (mevcut PrestigeEffects).
        // HCI-R11-03 + A11Y18-03: 10-13 px auto-size yerine okunur 14 px taban
        // (min 14 — daha fazla küçülmez) ve 2 satır yüksekliğinde yeterli kutu.
        public const float DetailPrestigeHelpTop = 468f;
        public const float DetailPrestigeHelpHeight = 88f;
        // Daha kısa satırlar: 15 px'te 3-4 satıra sığar, 10-11 px'e küçülmez.
        public const float DetailPrestigeHelpFontSize = 15f;
        public const float DetailPrestigeHelpFontSizeMin = 14f;
        public const string PrestigeHelpText =
            "Quality = hire quality:\n100+ Boosted · 300+ Strong.\nHigher Prestige brings more VIPs.";

        public static readonly Color SelectedRowColor = new Color(0.25f, 0.20f, 0.11f, 0.98f);
        public static readonly Color EquippedRowColor = new Color(0.12f, 0.25f, 0.17f, 0.98f);
        public static readonly Color NormalRowColor = new Color(0.12f, 0.17f, 0.24f, 0.96f);
        public static readonly Color LockedRowColor = new Color(0.09f, 0.10f, 0.14f, 0.95f);
        public static readonly Color RowNameColor = UiTheme.Light100;
        // A11Y18-05: kilitli (seçili) satır adı Light100 (#EAF0F4) — seçili kahve
        // satır zemininde 5.97:1 (eski Light400 3.35:1 kalıyordu).
        public static readonly Color LockedRowNameColor = UiTheme.Light100;
        /// <summary>Ölçülen seçili+kilitli satır zemini (ekran karesi 16d #6B582F) — kontrast testi.</summary>
        public static readonly Color SelectedLockedRowComposedSurface = UiTheme.Hex("6B582F");
        public static readonly Color RowMetaColor = UiTheme.ModalBodyText;
        public static readonly Color BuyButtonColor = UiTheme.Green500;
        public static readonly Color BuyButtonTextColor = UiTheme.Ink900;
        public static readonly Color WearButtonColor = UiTheme.Cream100;
        public static readonly Color WearButtonTextColor = UiTheme.Ink900;
        public static readonly Color RemoveButtonColor = UiTheme.Red600;
        public static readonly Color RemoveButtonTextColor = UiTheme.Cream100;
        // V44: kilitli / sahipsiz / giyili olmayan CTA'lar belirgin sönük
        // (koyu lacivert zemin + soluk çelik metin/ikon) görünür.
        public static readonly Color DisabledButtonColor = UiTheme.NavyDisabled;
        public static readonly Color DisabledButtonTextColor = new Color(0.61f, 0.67f, 0.74f, 1f);

        private const float SourceCanvasWidth = 768f;
        private const float SourceCanvasHeight = 1024f;

        // wrd_*.png kaynak tuvalleri 768x1024; her parca tuvalin farkli bir
        // bolgesinde. (x merkez, y merkez, kare kirpma kenari) -> ikon 68 px
        // kutuda parca ~56 px'e yakin okunur bicimde dolar.
        private static readonly Dictionary<string, Vector4> OutfitCrops = new Dictionary<string, Vector4>
        {
            { "wrd_glasses_01", new Vector4(383.5f, 327.5f, 444.3f, 0f) },
            { "wrd_glasses_02", new Vector4(384.0f, 329.0f, 438.5f, 0f) },
            { "wrd_hat_01", new Vector4(384.0f, 196.0f, 556.8f, 0f) },
            { "wrd_hat_02", new Vector4(397.5f, 198.5f, 472.1f, 0f) },
            { "wrd_leather_jacket_01", new Vector4(381.5f, 686.5f, 583.5f, 0f) },
            { "wrd_leather_jacket_02", new Vector4(381.0f, 685.0f, 584.6f, 0f) },
            { "wrd_ring_01", new Vector4(551.0f, 512.0f, 320.0f, 0f) },
            { "wrd_ring_02", new Vector4(573.5f, 667.5f, 320.0f, 0f) },
            { "wrd_suit_01", new Vector4(380.5f, 688.5f, 574.2f, 0f) },
            { "wrd_suit_02", new Vector4(381.5f, 687.0f, 575.4f, 0f) },
            { "wrd_watch_01", new Vector4(524.0f, 627.5f, 320.0f, 0f) },
            { "wrd_watch_02", new Vector4(524.0f, 623.0f, 320.0f, 0f) }
        };

        private static readonly Vector4 DefaultOutfitCrop = new Vector4(384f, 640f, 600f, 0f);

        private GameSession _session;
        private WardrobeManager _wardrobe;
        private GameObject _panelObject;
        private GameObject _dimObject;
        private Transform _listContent;
        private LayeredCharacterView _preview;
        private TextMeshProUGUI _prestigeText;
        private TextMeshProUGUI _qualityText;
        private TextMeshProUGUI _effectsText;
        private TextMeshProUGUI _detailText;
        private TextMeshProUGUI _scrollHintText;
        private TextMeshProUGUI _detailNameText;
        private TextMeshProUGUI _detailSlotText;
        private TextMeshProUGUI _detailPrestigeValueText;
        private TextMeshProUGUI _detailPrestigeLabelText;
        private TextMeshProUGUI _detailPriceText;
        private TextMeshProUGUI _detailStatusText;
        private TextMeshProUGUI _detailDescText;
        private TextMeshProUGUI _detailListHintText;
        private TextMeshProUGUI _detailPrestigeHelpText;
        private TextMeshProUGUI _previewLabelText;
        private GameObject _detailCoinIcon;
        private ScrollRect _listScroll;
        private Button _buyButton;
        private Button _equipButton;
        private Button _unequipButton;
        private Image _buyIcon;
        private Image _equipIcon;
        private Image _unequipIcon;
        private Sprite _buyIconNormal;
        private Sprite _equipIconNormal;
        private Sprite _unequipIconNormal;
        private Sprite _lockIconSprite;
        private bool _buyColoredSprite;
        private bool _equipColoredSprite;
        private bool _unequipColoredSprite;
        private readonly Button[] _categoryTabs = new Button[CategoryTabCount];
        private ShopCategory _category = ShopCategory.All;
        private string _selectedOutfitId = "";
        private List<WardrobeShopEntry> _visibleEntries = new List<WardrobeShopEntry>();
        private string _lastHintText = "";
        private string _lastMiniText = "";
        private float _lastNormalizedPosition = float.NaN;
        private bool _isOpen;
        // FIX-14: acici dugme modal kokunden alinip VenueSideChrome katmanina tasinir.
        private Button _openerButton;
        private bool _openerAttached;

        public bool IsOpen { get { return _isOpen; } }

        public ShopCategory ActiveCategory { get { return _category; } }

        // ---- 1920x1080 sinir kutusu yardimcilari (saf, test edilebilir) ----

        public static Rect PanelScreenRect()
        {
            return new Rect(PanelScreenX, PanelScreenY, PanelWidth, PanelHeight);
        }

        public static Rect ViewportScreenRect()
        {
            return new Rect(PanelScreenX + ViewportX, PanelScreenY + ViewportTop, ViewportWidth, ViewportHeight);
        }

        public static Rect ScrollbarScreenRect()
        {
            return new Rect(PanelScreenX + ScrollbarX, PanelScreenY + ViewportTop, ScrollbarWidth, ViewportHeight);
        }

        public static Rect PreviewScreenRect()
        {
            return new Rect(PanelScreenX + PreviewX, PanelScreenY + PreviewTop, PreviewWidth, PreviewHeight);
        }

        public static Rect DetailScreenRect()
        {
            return new Rect(PanelScreenX + DetailX, PanelScreenY + DetailTop, DetailWidth, DetailHeight);
        }

        /// <summary>Düğme ikonunun sağ kenarı (px, düğme içi).</summary>
        public static float ActionButtonIconRight
        {
            get { return ButtonIconX + ButtonIconSize; }
        }

        /// <summary>Düğme metin alanının genişliği: ikon + boşluk + sağ pay düşülür.</summary>
        public static float ActionButtonLabelWidth
        {
            get { return ButtonWidth - ButtonTextLeft - ButtonTextRightPad; }
        }

        public static Rect ActionButtonScreenRect(int index)
        {
            float x = PreviewX + index * (ButtonWidth + ButtonGap);
            return new Rect(PanelScreenX + x, PanelScreenY + ButtonTop, ButtonWidth, ButtonHeight);
        }

        public static Rect PrestigeTextScreenRect()
        {
            return new Rect(PanelScreenX + PrestigeX, PanelScreenY + SummaryTop,
                PrestigeWidth, SummaryHeight);
        }

        public static Rect QualityTextScreenRect()
        {
            return new Rect(PanelScreenX + QualityX, PanelScreenY + SummaryTop,
                QualityWidth, SummaryHeight);
        }

        public static Rect ScrollHintScreenRect()
        {
            return new Rect(PanelScreenX + ViewportX, PanelScreenY + ScrollHintTop,
                ScrollHintWidth, 24f);
        }

        /// <summary>Düğme etiketi için düğme-içi metin kutusu (sol-üst orijin).</summary>
        public static Rect ActionButtonLabelRect()
        {
            return new Rect(ButtonTextLeft, 4f, ActionButtonLabelWidth, ButtonHeight - 8f);
        }

        public static Rect CloseButtonScreenRect()
        {
            return new Rect(PanelScreenX + CloseButtonX, PanelScreenY + CloseButtonTop,
                CloseButtonWidth, CloseButtonHeight);
        }

        /// <summary>Kategori sekmesi (ekran uzayı): başlık şeridinde, Close'un solunda.</summary>
        public static Rect CategoryTabScreenRect(int index)
        {
            float tabsTotal = CategoryTabCount * CategoryTabWidth + (CategoryTabCount - 1) * CategoryTabGap;
            float x = CloseButtonX - 10f - tabsTotal + index * (CategoryTabWidth + CategoryTabGap);
            return new Rect(PanelScreenX + x, PanelScreenY + CategoryTabTop, CategoryTabWidth, CategoryTabHeight);
        }

        /// <summary>Satır içi metin sınırı (ekran uzayı): ad/meta için sağ iç pay 12 px.</summary>
        public static Rect RowTextScreenRect(int rowIndex, float topOffset, float height)
        {
            Rect viewport = ViewportScreenRect();
            float top = viewport.y + ListPadding + rowIndex * (RowHeight + RowSpacing) + topOffset;
            return new Rect(viewport.x + RowTextLeft, top, ViewportWidth - RowTextLeft - 12f, height);
        }

        /// <summary>Satır çip şeridi (ekran uzayı, sağda durum rozeti payı bırakır).</summary>
        public static Rect RowChipStripScreenRect(int rowIndex)
        {
            Rect viewport = ViewportScreenRect();
            float top = viewport.y + ListPadding + rowIndex * (RowHeight + RowSpacing) + RowChipTop;
            float width = ViewportWidth - RowTextLeft - 12f - RowStatusReserve;
            return new Rect(viewport.x + RowTextLeft, top, width, RowChipHeight);
        }

        /// <summary>Satır durum rozeti (OWNED / WORN) dikdörtgeni.</summary>
        public static Rect RowStatusBadgeScreenRect(int rowIndex)
        {
            Rect viewport = ViewportScreenRect();
            float top = viewport.y + ListPadding + rowIndex * (RowHeight + RowSpacing) + StatusBadgeTop;
            float right = viewport.x + ViewportWidth - StatusBadgeRight;
            return new Rect(right - RowStatusReserve + 16f, top, RowStatusReserve - 16f, RowChipHeight);
        }

        public static Rect PreviewCharacterScreenRect()
        {
            Rect preview = PreviewScreenRect();
            return new Rect(preview.x + (PreviewWidth - StageCharacterWidth) * 0.5f,
                preview.y + StageCharacterTop, StageCharacterWidth, StageCharacterHeight);
        }

        public static Rect MirrorScreenRect()
        {
            Rect preview = PreviewScreenRect();
            return new Rect(preview.x + (PreviewWidth - MirrorWidth) * 0.5f,
                preview.y + MirrorTop, MirrorWidth, MirrorHeight);
        }

        public static Rect FloorScreenRect()
        {
            Rect preview = PreviewScreenRect();
            return new Rect(preview.x + (PreviewWidth - FloorWidth) * 0.5f,
                preview.y + FloorTop, FloorWidth, FloorHeight);
        }

        public static Rect PreviewPlateScreenRect()
        {
            Rect preview = PreviewScreenRect();
            return new Rect(preview.x + 24f, preview.y + PlateTop, PreviewWidth - 48f, PlateHeight);
        }

        public static Rect DetailNameScreenRect()
        {
            Rect detail = DetailScreenRect();
            return new Rect(detail.x + DetailPadX, detail.y + DetailNameTop, DetailInnerWidth, DetailNameHeight);
        }

        public static Rect DetailSlotScreenRect()
        {
            Rect detail = DetailScreenRect();
            return new Rect(detail.x + DetailPadX, detail.y + DetailSlotTop, DetailSlotChipWidth, 24f);
        }

        public static Rect DetailPrestigeScreenRect()
        {
            Rect detail = DetailScreenRect();
            return new Rect(detail.x + DetailPadX, detail.y + DetailPrestigeTop, DetailInnerWidth, 48f);
        }

        public static Rect DetailStatusScreenRect()
        {
            Rect detail = DetailScreenRect();
            return new Rect(detail.x + DetailPadX, detail.y + DetailStatusTop, DetailInnerWidth, DetailStatusHeight);
        }

        public static Rect DetailDescScreenRect()
        {
            Rect detail = DetailScreenRect();
            float height = Mathf.Max(0f, DetailListHintTop - DetailDescTop - 4f);
            return new Rect(detail.x + DetailPadX, detail.y + DetailDescTop, DetailInnerWidth, height);
        }

        public static Rect DetailListHintScreenRect()
        {
            Rect detail = DetailScreenRect();
            return new Rect(detail.x + DetailPadX, detail.y + DetailListHintTop,
                DetailInnerWidth, DetailListHintHeight);
        }

        public static Rect DetailPrestigeHelpScreenRect()
        {
            Rect detail = DetailScreenRect();
            return new Rect(detail.x + DetailPadX, detail.y + DetailPrestigeHelpTop,
                DetailInnerWidth, DetailPrestigeHelpHeight);
        }

        public static Rect DetailPriceScreenRect()
        {
            Rect detail = DetailScreenRect();
            return new Rect(detail.x + DetailPadX, detail.y + DetailPriceTop, DetailInnerWidth, 30f);
        }

        public static float ContentHeightForCount(int entryCount)
        {
            if (entryCount <= 0) return 2f * ListPadding;
            return 2f * ListPadding + entryCount * RowHeight + (entryCount - 1) * RowSpacing;
        }

        public static Vector4 GetOutfitCrop(string spriteName)
        {
            Vector4 crop;
            if (!string.IsNullOrEmpty(spriteName) && OutfitCrops.TryGetValue(spriteName, out crop)) return crop;
            return DefaultOutfitCrop;
        }

        public static string FormatPrestigeLine(int prestige, int cash)
        {
            return "Prestige " + prestige + "  ·  Cash " + HudTextFormatter.FormatCash(cash);
        }

        public static string QualityLabelForPrestige(int prestige)
        {
            int tier = PrestigeEffects.GetCandidateQualityTier(prestige);
            string label = tier == 2 ? "Strong" : tier == 1 ? "Boosted" : "Standard";
            return "Quality: " + label;
        }

        public static string FormatScrollHint(int totalCount)
        {
            return FormatScrollHint(totalCount, false);
        }

        /// <summary>
        /// V46: ipucu kaydırma konumuna duyarlıdır; liste dibindeyken "scroll for
        /// more" demez, "End of clothing list — N pieces" gösterir.
        /// </summary>
        public static string FormatScrollHint(int totalCount, bool scrolledToEnd)
        {
            if (totalCount > VisibleRows)
            {
                if (scrolledToEnd)
                    return "End of clothing list — " + totalCount + " pieces";
                return "Showing " + VisibleRows + " of " + totalCount + " pieces — scroll for more";
            }
            return "All " + totalCount + " pieces shown";
        }

        /// <summary>ScrollRect normalizedPosition (1 = üst, 0 = alt) → piksel kaydırma.</summary>
        public static float ScrollOffsetForNormalizedPosition(float normalizedPosition, int entryCount)
        {
            float max = Mathf.Max(0f, ContentHeightForCount(entryCount) - ViewportHeight);
            return Mathf.Clamp01(1f - normalizedPosition) * max;
        }

        public static bool IsScrolledToEnd(float normalizedPosition, int entryCount)
        {
            float max = ContentHeightForCount(entryCount) - ViewportHeight;
            if (max <= 0.5f) return false;
            return ScrollOffsetForNormalizedPosition(normalizedPosition, entryCount) >= max - 0.5f;
        }

        /// <summary>Satırın dikey merkezi görünür pencerede mi?</summary>
        public static bool IsRowVisible(int rowIndex, int entryCount, float scrollOffset, float viewportHeight)
        {
            if (rowIndex < 0 || entryCount <= 0) return false;
            float center = ListPadding + rowIndex * (RowHeight + RowSpacing) + RowHeight * 0.5f;
            return center >= scrollOffset - 0.5f && center <= scrollOffset + viewportHeight + 0.5f;
        }

        /// <summary>
        /// Seçili satır listeden kaydırılıp çıktıysa detay kartındaki mini etiket;
        /// görünürken boş döner.
        /// </summary>
        public static string SelectionMiniLabel(string displayName, int selectedIndex,
            int entryCount, float scrollOffset)
        {
            if (string.IsNullOrEmpty(displayName) || selectedIndex < 0 || entryCount <= 0) return "";
            if (IsRowVisible(selectedIndex, entryCount, scrollOffset, ViewportHeight)) return "";
            float center = ListPadding + selectedIndex * (RowHeight + RowSpacing) + RowHeight * 0.5f;
            bool above = center < scrollOffset;
            return "Selected: " + displayName + "\n" + (above ? "Above in list" : "Below in list");
        }

        // ---- V44: CTA durum metinleri (saf, test edilebilir) ----

        public static string BuyButtonLabel(WardrobeShopEntry entry)
        {
            if (entry == null) return "Buy";
            if (entry.IsOwned) return BuyOwnedLabel;
            if (entry.LockReason.Length > 0) return BuyLockedLabel;
            return "Buy " + HudTextFormatter.FormatCash(entry.EffectivePrice);
        }

        public static bool CanBuy(WardrobeShopEntry entry, int cash)
        {
            if (entry == null) return false;
            return !entry.IsOwned && entry.IsTitleUnlocked && entry.IsGenderAllowed
                && entry.LockReason.Length == 0 && cash >= entry.EffectivePrice;
        }

        public static bool CanWear(WardrobeShopEntry entry)
        {
            if (entry == null) return false;
            return entry.IsOwned && !entry.IsEquipped && entry.IsTitleUnlocked && entry.IsGenderAllowed;
        }

        public static bool CanRemove(WardrobeShopEntry entry)
        {
            return entry != null && entry.IsEquipped;
        }

        // ---- kategori (saf yardimcilar) ----

        public static ShopCategory CategoryForSlot(OutfitSlot slot)
        {
            switch (slot)
            {
                case OutfitSlot.FullBody:
                case OutfitSlot.Top:
                case OutfitSlot.Bottom:
                    return ShopCategory.Suits;
                case OutfitSlot.Hat:
                    return ShopCategory.Hats;
                default:
                    return ShopCategory.Accessories;
            }
        }

        public static string CategoryLabel(ShopCategory category)
        {
            switch (category)
            {
                case ShopCategory.Suits: return "Suits";
                case ShopCategory.Hats: return "Hats";
                case ShopCategory.Accessories: return "Accessories";
                default: return "All";
            }
        }

        public static string CategoryTabName(ShopCategory category)
        {
            switch (category)
            {
                case ShopCategory.Suits: return CategoryTabSuitsName;
                case ShopCategory.Hats: return CategoryTabHatsName;
                case ShopCategory.Accessories: return CategoryTabAccessoriesName;
                default: return CategoryTabAllName;
            }
        }

        public static GameIcon CategoryIcon(ShopCategory category)
        {
            switch (category)
            {
                case ShopCategory.Suits: return GameIcon.Tag;
                case ShopCategory.Hats: return GameIcon.Crown;
                case ShopCategory.Accessories: return GameIcon.Sparkle;
                default: return GameIcon.Bag;
            }
        }

        public static List<WardrobeShopEntry> FilterEntries(List<WardrobeShopEntry> entries, ShopCategory category)
        {
            var result = new List<WardrobeShopEntry>();
            if (entries == null) return result;
            for (int i = 0; i < entries.Count; i++)
            {
                WardrobeShopEntry entry = entries[i];
                if (entry == null || entry.Definition == null) continue;
                if (category != ShopCategory.All && CategoryForSlot(entry.Definition.Slot) != category) continue;
                result.Add(entry);
            }
            return result;
        }

        /// <summary>Sekme etiketi: "All" / "Suits" / "Hats" / "Accessories".</summary>
        public static string CategoryTabText(ShopCategory category)
        {
            return CategoryLabel(category);
        }

        // ---- satır çip metinleri (saf) ----

        public static string FormatPrestigeChip(int prestige)
        {
            return "+" + Mathf.Max(0, prestige) + " Prestige";
        }

        public static string FormatPriceChip(int price)
        {
            return HudTextFormatter.FormatCash(price);
        }

        /// <summary>
        /// Kilit nedenini kısa çipe indirger: "Requires title: Club Boss" → "Needs Club Boss",
        /// "Cut for the other look." → "Other look". Cinsiyet kilidi tam cümleyle
        /// çip şeridine sığmaz; kısa etiket + kilit ikonu aynı bilgiyi taşır.
        /// </summary>
        public static string ShortLockReason(string lockReason)
        {
            if (string.IsNullOrEmpty(lockReason)) return "";
            const string requiresTitle = "Requires title: ";
            if (lockReason.StartsWith(requiresTitle, System.StringComparison.Ordinal))
                return lockReason.Substring(requiresTitle.Length);
            if (lockReason.StartsWith("Cut for the other look", System.StringComparison.Ordinal))
                return "Other look";
            return lockReason;
        }

        /// <summary>Detay kartındaki kilit açıklaması (çipten uzun, 2 satıra sarabilir).</summary>
        public static string DetailLockText(string lockReason)
        {
            if (string.IsNullOrEmpty(lockReason)) return "";
            const string requiresTitle = "Requires title: ";
            if (lockReason.StartsWith(requiresTitle, System.StringComparison.Ordinal))
                return "Needs " + lockReason.Substring(requiresTitle.Length);
            return lockReason;
        }

        /// <summary>Detay kartı parça çipi için kısa etiket: SUIT, HAT, GLASSES, ACCESSORY...</summary>
        public static string SlotChipLabel(OutfitSlot slot)
        {
            switch (slot)
            {
                case OutfitSlot.Hair: return "HAIR";
                case OutfitSlot.Top: return "TOP";
                case OutfitSlot.Bottom: return "BOTTOM";
                case OutfitSlot.FullBody: return "SUIT";
                case OutfitSlot.Shoes: return "SHOES";
                case OutfitSlot.Hat: return "HAT";
                case OutfitSlot.Eyewear: return "GLASSES";
                case OutfitSlot.Accessory: return "ACCESSORY";
                default: return slot.ToString().ToUpperInvariant();
            }
        }

        public static float DetailSlotChipWidthFor(string label)
        {
            return Mathf.Min(DetailInnerWidth, Mathf.Max(DetailSlotChipWidth,
                UiGameCards.ChipWidth(label ?? "", false, 16f, 24f)));
        }

        public static GameIcon SlotIcon(OutfitSlot slot)
        {
            switch (slot)
            {
                case OutfitSlot.Hat: return GameIcon.Crown;
                case OutfitSlot.Eyewear: return GameIcon.Sparkle;
                case OutfitSlot.Accessory: return GameIcon.Sparkle;
                case OutfitSlot.Shoes: return GameIcon.ArrowUp;
                default: return GameIcon.Tag;
            }
        }

        /// <summary>GameBootstrap/ilerideki baglayicilar icin (panel kendi kendini de cozer).</summary>
        public void Bind(GameSession session, WardrobeManager wardrobe)
        {
            Unsubscribe();
            _session = session;
            _wardrobe = wardrobe;
            Resolve();
            EnsureOpener();
            EnsureWardrobe();
            Subscribe();
            Refresh();
        }

        private void Awake()
        {
            Resolve();
            WireButtons();
            EnsureOpener();
            EnsureWardrobe();
            Subscribe();
            SetPanelVisible(false);
            _isOpen = false;
            Refresh();
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            Resolve();
            EnsureOpener();
            EnsureWardrobe();
            Subscribe();
            Refresh();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (_listScroll != null) _listScroll.onValueChanged.RemoveListener(OnListScrolled);
        }

        private void WireButtons()
        {
            UiLookup.FindButton(transform, "CloseButton", delegate { AudioManager.Click(); Close(); });
            UiLookup.FindButton(transform, "BuyButton", OnBuyClicked);
            UiLookup.FindButton(transform, "EquipButton", OnEquipClicked);
            UiLookup.FindButton(transform, "UnequipButton", OnUnequipClicked);
            for (int i = 0; i < CategoryTabCount; i++)
            {
                ShopCategory category = (ShopCategory)i;
                Button tab = UiLookup.FindComponent<Button>(transform, CategoryTabName(category));
                _categoryTabs[i] = tab;
                if (tab == null) continue;
                tab.onClick.RemoveAllListeners();
                tab.onClick.AddListener(delegate
                {
                    AudioManager.Click();
                    SelectCategory(category);
                });
            }
        }

        private void SelectCategory(ShopCategory category)
        {
            if (_category == category) return;
            _category = category;
            if (_listScroll != null)
            {
                _listScroll.StopMovement();
                _listScroll.verticalNormalizedPosition = 1f;
            }
            Refresh();
        }

        // FIX-14: "Wardrobe" kapsulu artik ShopPanel/ModalDim ile ayni kokte
        // degil, tum modallarin altindaki VenueSideChrome katmanindadir.
        // Tiklama burada bir kez baglanir; katman her karede modal durumuna gore
        // acip kapatir.
        private void EnsureOpener()
        {
            if (_openerAttached) return;
            if (_openerButton == null)
                _openerButton = UiLookup.FindComponent<Button>(transform, VenueChromeVisibility.WardrobeButtonName);
            if (_openerButton == null) return;
            _openerButton.onClick.RemoveListener(OnOpenerClicked);
            _openerButton.onClick.AddListener(OnOpenerClicked);
            VenueSideChrome.Attach(transform, _openerButton, VenueSideChrome.WardrobeSlot);
            _openerAttached = true;
        }

        private void OnOpenerClicked()
        {
            AudioManager.Click();
            Toggle();
        }

        private void Subscribe()
        {
            if (_session != null)
            {
                _session.StateChanged -= Refresh;
                _session.StateChanged += Refresh;
            }
            if (_wardrobe != null)
            {
                _wardrobe.WardrobeChanged -= Refresh;
                _wardrobe.WardrobeChanged += Refresh;
            }
        }

        private void Unsubscribe()
        {
            if (_session != null) _session.StateChanged -= Refresh;
            if (_wardrobe != null) _wardrobe.WardrobeChanged -= Refresh;
        }

        public void Open()
        {
            EnsureWardrobe();
            if (_listScroll != null)
            {
                _listScroll.StopMovement();
                _listScroll.verticalNormalizedPosition = 1f;
            }
            Refresh();
            SetPanelVisible(true);
            _isOpen = true;
            UpdateScrollState();
            UiPopTween tween = _panelObject != null ? UiPopTween.Ensure(_panelObject) : null;
            if (tween != null) tween.PlayPanelIntro();
            // A11Y18-01: gardırop modalı ilk odak + odak tuzağı + Esc ile kapatma.
            FocusNavigator.OpenPanel(this, _panelObject != null ? _panelObject : gameObject,
                null, delegate { Close(); });
        }

        public void Close()
        {
            FocusNavigator.CloseScope(this);
            SetPanelVisible(false);
            _isOpen = false;
        }

        public void Toggle()
        {
            if (_isOpen) Close();
            else Open();
        }

        private void SetPanelVisible(bool visible)
        {
            if (_panelObject != null) _panelObject.SetActive(visible);
            if (_dimObject != null) _dimObject.SetActive(visible);
        }

        public void Refresh()
        {
            EnsureWardrobe();
            GameState state = _session != null ? _session.State : null;
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            if (state == null || catalog == null || state.Player == null) return;

            int prestige = _wardrobe != null ? _wardrobe.RecalculatePrestige() : state.Secondary.Prestige;
            UiLookup.SetText(_prestigeText, FormatPrestigeLine(prestige, state.Resources.Cash));
            UiLookup.SetText(_qualityText, QualityLabelForPrestige(prestige));
            if (_detailPrestigeHelpText == null) _detailPrestigeHelpText = EnsureDetailPrestigeHelp();
            if (_detailPrestigeHelpText != null) _detailPrestigeHelpText.text = PrestigeHelpText;
            if (_effectsText != null)
            {
                _effectsText.text = "";
                if (_effectsText.gameObject.activeSelf) _effectsText.gameObject.SetActive(false);
            }

            List<WardrobeShopEntry> entries = WardrobeShopQuery.GetEntries(state, catalog);
            List<WardrobeShopEntry> visible = FilterEntries(entries, _category);
            if (FindEntry(visible, _selectedOutfitId) == null && visible.Count > 0)
            {
                _selectedOutfitId = visible[0].Definition.Id;
            }
            _visibleEntries = visible;
            RefreshCategoryTabs(entries);
            RebuildRows(visible);
            UpdateDetailAndPreview(visible, state, catalog);
            UpdateScrollState();
        }

        private void RefreshCategoryTabs(List<WardrobeShopEntry> entries)
        {
            for (int i = 0; i < CategoryTabCount; i++)
            {
                Button tab = _categoryTabs[i];
                if (tab == null) continue;
                ShopCategory category = (ShopCategory)i;
                bool active = category == _category;
                TextMeshProUGUI label = tab.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null)
                {
                    label.text = CategoryTabText(category);
                    label.color = active ? UiTheme.Ink900 : UiTheme.Light100;
                    label.fontSize = CategoryTabFontSize;
                    label.fontSizeMax = CategoryTabFontSize;
                    label.fontSizeMin = 16f;
                    label.enableAutoSizing = true;
                }
                var image = tab.GetComponent<Image>();
                if (image != null) UiGameCards.ApplyPill(image, active ? UiTheme.Gold400 : UiTheme.Navy900);
                var outline = tab.GetComponent<Outline>();
                if (outline == null) outline = tab.gameObject.AddComponent<Outline>();
                outline.effectColor = active ? UiTheme.Cream100 : UiTheme.GoldBorder;
                outline.effectDistance = new Vector2(1.5f, -1.5f);

                Image icon = UiLookup.FindImage(tab.transform, "Icon");
                if (icon == null)
                {
                    icon = UiGameCards.IconImage(tab.transform, "Icon", CategoryIcon(category), 18f,
                        UiTheme.Gold400, 12f, (CategoryTabHeight - 18f) * 0.5f);
                    if (label != null && active)
                    {
                        label.alignment = TextAlignmentOptions.Left;
                        label.rectTransform.offsetMin = new Vector2(34f, 2f);
                        label.rectTransform.offsetMax = new Vector2(-8f, -2f);
                    }
                }
                if (label != null && icon != null)
                {
                    label.alignment = TextAlignmentOptions.Left;
                    label.rectTransform.offsetMin = new Vector2(34f, 2f);
                    label.rectTransform.offsetMax = new Vector2(-8f, -2f);
                }
                if (icon != null) icon.color = active ? UiTheme.Ink900 : UiTheme.Gold400;
            }
        }

        private void RebuildRows(List<WardrobeShopEntry> entries)
        {
            if (_listContent == null) return;
            UiLookup.ClearChildren(_listContent);
            for (int i = 0; i < entries.Count; i++)
            {
                CreateShopRow(entries[i]);
            }
            var rect = _listContent as RectTransform;
            if (rect != null)
            {
                float height = ContentHeightForCount(entries.Count);
                rect.offsetMin = new Vector2(rect.offsetMin.x, -height);
                rect.offsetMax = new Vector2(rect.offsetMax.x, 0f);
            }
        }

        private static Color RowColorFor(WardrobeShopEntry entry, bool selected)
        {
            if (entry.IsEquipped) return EquippedRowColor;
            if (selected) return SelectedRowColor;
            if (entry.LockReason.Length > 0) return LockedRowColor;
            return NormalRowColor;
        }

        private void CreateShopRow(WardrobeShopEntry entry)
        {
            OutfitDefinitionData definition = entry.Definition;
            bool selected = definition.Id == _selectedOutfitId;
            bool locked = entry.LockReason.Length > 0;

            var row = new GameObject("Row", typeof(RectTransform), typeof(Image), typeof(Button));
            row.transform.SetParent(_listContent, false);
            var rowRect = row.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0f, 1f);
            rowRect.anchorMax = new Vector2(1f, 1f);
            rowRect.pivot = new Vector2(0.5f, 1f);
            rowRect.sizeDelta = new Vector2(0f, RowHeight);
            var layout = row.AddComponent<LayoutElement>();
            layout.preferredHeight = RowHeight;
            layout.minHeight = RowHeight;
            layout.flexibleHeight = 0f;
            layout.flexibleWidth = 1f;

            var image = row.GetComponent<Image>();
            Color rowColor = RowColorFor(entry, selected);
            UiRoundedStyle.ApplySurface(image, rowColor);

            var button = row.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.04f, 0.98f, 1f),
                pressedColor = new Color(0.90f, 0.88f, 0.84f, 1f),
                selectedColor = Color.white,
                disabledColor = Color.white,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            string capturedId = definition.Id;
            button.onClick.AddListener(delegate
            {
                AudioManager.Click();
                _selectedOutfitId = capturedId;
                Refresh();
            });

            // Seçili satır: altın çerçeve + hafif parlama; hover'da çerçeve belirir.
            Image frame = UiGameCards.Frame(row.transform, "SelectFrame", Color.clear, 1.5f);
            if (selected)
            {
                frame.color = UiTheme.Gold400;
                var glow = new GameObject("Glow", typeof(RectTransform), typeof(Image));
                glow.transform.SetParent(row.transform, false);
                glow.transform.SetSiblingIndex(1);
                var glowRect = glow.GetComponent<RectTransform>();
                UiGameCards.Stretch(glowRect);
                glowRect.offsetMin = new Vector2(2f, 3f);
                glowRect.offsetMax = new Vector2(-2f, -1f);
                var glowImage = glow.GetComponent<Image>();
                UiRoundedStyle.ApplySurface(glowImage, new Color(1f, 0.85f, 0.45f, 0.10f));
                glowImage.raycastTarget = false;
            }

            Color accentColor = entry.IsEquipped ? UiTheme.Green500
                : selected ? UiTheme.Gold400 : new Color(UiTheme.GoldBorder.r, UiTheme.GoldBorder.g, UiTheme.GoldBorder.b, 0.45f);
            var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(row.transform, false);
            var accentRect = accent.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0.5f);
            accentRect.anchorMax = new Vector2(0f, 0.5f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = new Vector2(4f, 0f);
            accentRect.sizeDelta = new Vector2(RowAccentWidth, RowHeight - 24f);
            var accentImage = accent.GetComponent<Image>();
            UiGameCards.ApplyPill(accentImage, accentColor);
            accentImage.raycastTarget = false;

            Sprite sprite = FindOutfitSprite(capturedId);
            RectTransform medallionContent;
            RectTransform medallion = UiGameCards.Medallion(row.transform, "Medallion", RowMedallionSize,
                UiGameCards.CardInset, selected ? UiTheme.Gold400 : UiGameCards.RimCream, out medallionContent);
            UiGameCards.Place(medallion, RowMedallionX, RowMedallionTop, RowMedallionSize, RowMedallionSize);
            CreateOutfitThumbnail(medallionContent, sprite, RowMedallionSize - 8f);

            if (locked)
            {
                UiGameCards.IconImage(medallionContent, "LockGlyph", GameIcon.Lock, 22f, UiTheme.Gold400, 19f, 19f);
            }

            TextMeshProUGUI nameLabel = CreateRowText(row.transform, "Name", definition.DisplayNameEn,
                RowNameFontSize, RowNameFontSizeMin, RowNameColor, true, RowTextLeft, RowNameTop, RowNameHeight,
                -12f - RowStatusReserve);
            nameLabel.overflowMode = TextOverflowModes.Ellipsis;
            nameLabel.textWrappingMode = TextWrappingModes.NoWrap;
            if (locked) nameLabel.color = LockedRowNameColor;

            CreateRowChips(row.transform, entry);

            // Sağ üst: sahiplik / giyili durum rozeti.
            if (entry.IsEquipped)
            {
                RectTransform badge = UiGameCards.Chip(row.transform, "WornBadge", GameIcon.Check, "WORN",
                    ChipTone.Green, 16f, RowChipHeight, UiGameCards.MinOwnedBadge);
                UiGameCards.PlaceRight(badge, StatusBadgeRight, StatusBadgeTop, badge.sizeDelta.x, RowChipHeight);
            }
            else if (entry.IsOwned)
            {
                RectTransform badge = UiGameCards.Chip(row.transform, "OwnedBadge", GameIcon.Check, "OWNED",
                    ChipTone.Green, 16f, RowChipHeight, UiGameCards.MinOwnedBadge);
                UiGameCards.PlaceRight(badge, StatusBadgeRight, StatusBadgeTop, badge.sizeDelta.x, RowChipHeight);
            }
            else if (locked)
            {
                RectTransform badge = UiGameCards.Chip(row.transform, "LockBadge", GameIcon.Lock, "LOCKED",
                    ChipTone.Muted, 16f, RowChipHeight, UiGameCards.MinLockedBadge);
                UiGameCards.PlaceRight(badge, StatusBadgeRight, StatusBadgeTop, badge.sizeDelta.x, RowChipHeight);
            }

            Color hoverColor = selected ? UiGameCards.CardSurfaceSelectedHover : UiGameCards.CardSurfaceHover;
            UiGameCards.AddHover(row, image, rowColor, hoverColor, rowRect, frame,
                new Color(UiTheme.Gold400.r, UiTheme.Gold400.g, UiTheme.Gold400.b, 1f), selected ? 1f : 0f);
        }

        /// <summary>Satır çip şeridi: prestij (altın), fiyat (krem + coin), kilit nedeni.</summary>
        private static void CreateRowChips(Transform row, WardrobeShopEntry entry)
        {
            OutfitDefinitionData definition = entry.Definition;
            bool locked = entry.LockReason.Length > 0;
            float cursor = 0f;

            RectTransform prestigeChip = UiGameCards.Chip(row, "PrestigeChip", GameIcon.Star,
                FormatPrestigeChip(definition.PrestigeValue), ChipTone.Gold, 16f, RowChipHeight,
                UiGameCards.MinPrestigeChip);
            UiGameCards.Place(prestigeChip, RowTextLeft + cursor, RowChipTop, prestigeChip.sizeDelta.x, RowChipHeight);
            cursor += prestigeChip.sizeDelta.x + UiGameCards.ChipGap;

            // Kilitli parçada fiyat gösterilmez (alınamaz); çip şeridi kısa kilit
            // etiketine yer açar, fiyat detay kartında kalır.
            if (!entry.IsOwned && !locked)
            {
                string priceText = FormatPriceChip(entry.EffectivePrice);
                RectTransform priceChip = UiGameCards.Chip(row, "PriceChip", GameIcon.Coin,
                    priceText, ChipTone.Cream, 16f, RowChipHeight, UiGameCards.PriceChipMinWidth(priceText));
                UiGameCards.Place(priceChip, RowTextLeft + cursor, RowChipTop, priceChip.sizeDelta.x, RowChipHeight);
                cursor += priceChip.sizeDelta.x + UiGameCards.ChipGap;
            }

            if (locked)
            {
                string reason = ShortLockReason(entry.LockReason);
                RectTransform lockChip = UiGameCards.Chip(row, "LockChip", GameIcon.Lock, reason,
                    ChipTone.Navy, 16f, RowChipHeight, UiGameCards.MinLockReasonChip);
                UiGameCards.Place(lockChip, RowTextLeft + cursor, RowChipTop, lockChip.sizeDelta.x, RowChipHeight);
            }
        }

        /// <summary>Madalyon içine parça ikonunu kırpılmış olarak yerleştirir.</summary>
        private static void CreateOutfitThumbnail(Transform medallionContent, Sprite sprite, float boxSize)
        {
            if (sprite == null) return;
            Vector4 crop = GetOutfitCrop(sprite.name);
            float side = Mathf.Clamp(crop.z, 160f, SourceCanvasWidth);
            float width = boxSize * SourceCanvasWidth / side;
            float height = boxSize * SourceCanvasHeight / side;
            float xLocal = (crop.x / SourceCanvasWidth - 0.5f) * width;
            float yLocal = (0.5f - crop.y / SourceCanvasHeight) * height;

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(medallionContent, false);
            var iconRect = icon.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.5f, 0.5f);
            iconRect.anchorMax = new Vector2(0.5f, 0.5f);
            iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.sizeDelta = new Vector2(width, height);
            iconRect.anchoredPosition = new Vector2(-xLocal, -yLocal);
            var iconImage = icon.GetComponent<Image>();
            iconImage.sprite = sprite;
            iconImage.preserveAspect = false;
            iconImage.color = Color.white;
            iconImage.raycastTarget = false;
        }

        private static TextMeshProUGUI CreateRowText(Transform row, string name, string text,
            float fontSize, float minFontSize, Color color, bool bold, float left, float top, float height,
            float rightInset)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(row, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -(top + height));
            rect.offsetMax = new Vector2(rightInset, -top);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.fontSize = fontSize;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = minFontSize;
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = color;
            tmp.richText = false;
            tmp.raycastTarget = false;
            if (bold) tmp.fontStyle = FontStyles.Bold;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        public static string SlotDisplayName(OutfitSlot slot)
        {
            switch (slot)
            {
                case OutfitSlot.Hair: return "Hair";
                case OutfitSlot.Top: return "Top";
                case OutfitSlot.Bottom: return "Bottom";
                case OutfitSlot.FullBody: return "Suit / Jacket";
                case OutfitSlot.Shoes: return "Shoes";
                case OutfitSlot.Hat: return "Hat";
                case OutfitSlot.Eyewear: return "Glasses";
                case OutfitSlot.Accessory: return "Accessory";
                default: return slot.ToString();
            }
        }

        private void UpdateDetailAndPreview(List<WardrobeShopEntry> entries, GameState state, IContentCatalog catalog)
        {
            WardrobeShopEntry selected = FindEntry(entries, _selectedOutfitId);
            bool structured = _detailNameText != null;
            if (selected == null)
            {
                if (structured) ShowEmptyDetail();
                else UiLookup.SetText(_detailText, "");
                StyleActionButton(_buyButton, false, "Buy", BuyButtonColor, BuyButtonTextColor,
                    UiTheme.Ink900, _buyIcon, _buyIconNormal, _buyColoredSprite, false);
                StyleActionButton(_equipButton, false, "Wear", WearButtonColor, WearButtonTextColor,
                    UiTheme.Ink900, _equipIcon, _equipIconNormal, _equipColoredSprite, false);
                StyleActionButton(_unequipButton, false, "Remove", RemoveButtonColor, RemoveButtonTextColor,
                    UiTheme.Cream100, _unequipIcon, _unequipIconNormal, _unequipColoredSprite, false);
                ApplyPreview("", state, catalog);
                return;
            }

            OutfitDefinitionData definition = selected.Definition;
            bool canAfford = state.Resources.Cash >= selected.EffectivePrice;
            bool locked = selected.LockReason.Length > 0;
            if (structured) ShowDetail(selected, canAfford);
            else ShowDetailText(selected, state);

            bool buyEnabled = CanBuy(selected, state.Resources.Cash);
            bool wearEnabled = CanWear(selected);
            bool removeEnabled = CanRemove(selected);
            StyleActionButton(_buyButton, buyEnabled, BuyButtonLabel(selected), BuyButtonColor, BuyButtonTextColor,
                UiTheme.Ink900, _buyIcon, _buyIconNormal, _buyColoredSprite, locked);
            StyleActionButton(_equipButton, wearEnabled, "Wear", WearButtonColor, WearButtonTextColor,
                UiTheme.Ink900, _equipIcon, _equipIconNormal, _equipColoredSprite, false);
            StyleActionButton(_unequipButton, removeEnabled, "Remove", RemoveButtonColor, RemoveButtonTextColor,
                UiTheme.Cream100, _unequipIcon, _unequipIconNormal, _unequipColoredSprite, false);
            ApplyPreview(definition.Id, state, catalog);
        }

        /// <summary>
        /// V44: butonun etiketi, etkileşimi, zemini, metni ve ikonu tek yerden
        /// ayarlanır. Pasif CTA koyu zemin + soluk metin/ikonla belirgin şekilde
        /// sönükleşir; kilitli Buy'da para ikonu kilit ikonuna döner.
        /// </summary>
        private void StyleActionButton(Button button, bool interactable, string text,
            Color enabledBackground, Color enabledText, Color enabledIconColor,
            Image icon, Sprite normalIcon, bool coloredSprite, bool useLockIcon)
        {
            if (button == null) return;
            button.interactable = interactable;
            SetButtonLabel(button, text);
            Image background = button.GetComponent<Image>();
            if (background != null)
            {
                background.color = interactable
                    ? (coloredSprite ? Color.white : enabledBackground)
                    : DisabledButtonColor;
            }
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.color = interactable ? enabledText : DisabledButtonTextColor;
            if (icon != null)
            {
                if (useLockIcon)
                {
                    if (_lockIconSprite == null) _lockIconSprite = UiGameCards.IconSprite(GameIcon.Lock);
                    icon.sprite = _lockIconSprite;
                    icon.preserveAspect = true;
                }
                else if (normalIcon != null)
                {
                    icon.sprite = normalIcon;
                }
                icon.color = interactable ? enabledIconColor : DisabledButtonTextColor;
            }
        }

        /// <summary>Yapılandırılmış detay kartı (ad, parça, büyük prestij, fiyat, durum, açıklama).</summary>
        private void ShowDetail(WardrobeShopEntry entry, bool canAfford)
        {
            OutfitDefinitionData definition = entry.Definition;
            UiLookup.SetText(_detailNameText, definition.DisplayNameEn);
            string slotLabel = SlotChipLabel(definition.Slot);
            UiLookup.SetText(_detailSlotText, slotLabel);
            ResizeDetailSlotChip(slotLabel);
            UiLookup.SetText(_detailPrestigeValueText, "+" + Mathf.Max(0, definition.PrestigeValue));
            UiLookup.SetText(_detailPrestigeLabelText, "PRESTIGE");
            UiLookup.SetText(_detailPriceText, entry.IsOwned
                ? "Owned"
                : HudTextFormatter.FormatCash(entry.EffectivePrice));
            if (_detailCoinIcon != null) _detailCoinIcon.SetActive(!entry.IsOwned);

            string status;
            Color statusColor;
            if (entry.IsEquipped)
            {
                status = "Worn right now";
                statusColor = UiTheme.ModalSuccess;
            }
            else if (entry.IsOwned)
            {
                status = "In your wardrobe";
                statusColor = UiTheme.ModalSuccess;
            }
            else if (entry.LockReason.Length > 0)
            {
                status = DetailLockText(entry.LockReason);
                statusColor = UiTheme.Gold400;
            }
            else if (!canAfford)
            {
                status = "Not enough cash";
                statusColor = UiTheme.Gold400;
            }
            else
            {
                status = "Ready to buy";
                statusColor = UiTheme.ModalBodyText;
            }
            UiLookup.SetText(_detailStatusText, status);
            if (_detailStatusText != null) _detailStatusText.color = statusColor;

            var desc = new StringBuilder();
            desc.Append(entry.EffectivePrice != definition.Price && !entry.IsOwned
                ? "Was " + HudTextFormatter.FormatCash(definition.Price) + " — sale price now.\n"
                : "");
            desc.Append(definition.Slot == OutfitSlot.FullBody
                ? "A full suit that sets the room's tone."
                : "A finishing piece for the look.");
            if (!entry.IsGenderAllowed) desc.Append("\nCut for the other look.");
            UiLookup.SetText(_detailDescText, desc.ToString());
            if (_detailText != null && _detailText.gameObject.activeSelf) _detailText.gameObject.SetActive(false);
        }

        /// <summary>Parça çipini etikete göre büyütür (SUIT / GLASSES / ACCESSORY sığar).</summary>
        private void ResizeDetailSlotChip(string label)
        {
            Transform chip = _detailSlotText != null ? _detailSlotText.transform.parent : null;
            if (chip == null || chip.name != "DetailSlotChip") return;
            float width = DetailSlotChipWidthFor(label);
            var rect = chip as RectTransform;
            if (rect != null) rect.sizeDelta = new Vector2(width, 24f);
            if (_detailSlotText != null) _detailSlotText.rectTransform.sizeDelta = new Vector2(width, 24f);
        }

        private void ShowEmptyDetail()
        {
            UiLookup.SetText(_detailNameText, "Pick a piece");
            UiLookup.SetText(_detailSlotText, "SHOP");
            ResizeDetailSlotChip("SHOP");
            UiLookup.SetText(_detailPrestigeValueText, "");
            UiLookup.SetText(_detailPrestigeLabelText, "");
            UiLookup.SetText(_detailPriceText, "");
            UiLookup.SetText(_detailStatusText, "Nothing selected");
            UiLookup.SetText(_detailDescText, "Select a piece on the left to try it on.");
            if (_detailCoinIcon != null) _detailCoinIcon.SetActive(false);
            if (_detailText != null && _detailText.gameObject.activeSelf) _detailText.gameObject.SetActive(false);
        }

        /// <summary>Eski (tek metin) detay kartı yedeği.</summary>
        private void ShowDetailText(WardrobeShopEntry selected, GameState state)
        {
            OutfitDefinitionData definition = selected.Definition;
            string look = state.Player.Gender == CharacterGender.Female ? "Female" : "Male";
            var detail = new StringBuilder();
            detail.Append("<b>").Append(definition.DisplayNameEn).Append("</b>");
            detail.Append("\n").Append(SlotDisplayName(definition.Slot))
                .Append(" · +").Append(definition.PrestigeValue).Append(" prestige");
            if (selected.IsOwned)
            {
                detail.Append("\n<color=#7ED9A0><b>").Append(selected.IsEquipped ? "Worn now" : "Owned").Append("</b></color>");
            }
            else
            {
                detail.Append("\n<color=#F6C34E><b>").Append(HudTextFormatter.FormatCash(selected.EffectivePrice)).Append("</b>");
                if (selected.EffectivePrice != definition.Price)
                    detail.Append("\n<color=#D8E0E6>(was ").Append(HudTextFormatter.FormatCash(definition.Price)).Append(")</color>");
                detail.Append("</color>");
            }
            if (selected.LockReason.Length > 0)
                detail.Append("\n<color=#FFB37A>").Append(selected.LockReason).Append("</color>");
            if (selected.IsEquipped) detail.Append("\n<color=#7ED9A0>You are wearing this.</color>");
            detail.Append("\n<color=#A9B7C4>Shown on your ").Append(look).Append(" look.</color>");
            UiLookup.SetText(_detailText, detail.ToString());
        }

        private static WardrobeShopEntry FindEntry(List<WardrobeShopEntry> entries, string outfitId)
        {
            if (entries == null) return null;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i] != null && entries[i].Definition != null && entries[i].Definition.Id == outfitId)
                {
                    return entries[i];
                }
            }
            return null;
        }

        private void ApplyPreview(string outfitId, GameState state, IContentCatalog catalog)
        {
            if (state == null || state.Player == null) return;
            if (_previewLabelText != null)
            {
                _previewLabelText.text = (state.Player.Gender == CharacterGender.Female ? "FEMALE" : "MALE") + " LOOK";
            }
            if (_preview == null) return;
            var previewPlayer = new PlayerState
            {
                Gender = state.Player.Gender,
                HairId = state.Player.HairId,
                FaceId = state.Player.FaceId,
                SkinToneId = state.Player.SkinToneId,
                EquippedOutfitIds = WardrobeShopQuery.BuildPreviewEquippedIds(state, catalog, outfitId),
            };
            _preview.Apply(previewPlayer, outfitAssets);
        }

        private void OnBuyClicked()
        {
            EnsureWardrobe();
            if (_wardrobe == null || _selectedOutfitId.Length == 0) return;
            AudioManager.Click();
            string error;
            bool ok = _wardrobe.TryPurchase(_selectedOutfitId, out error);
            Toast(ok ? "Bought. Press WEAR to put it on." : ErrorText(error));
            AfterAction();
        }

        private void OnEquipClicked()
        {
            EnsureWardrobe();
            if (_wardrobe == null || _selectedOutfitId.Length == 0) return;
            AudioManager.Click();
            string error;
            bool ok = _wardrobe.TryEquip(_selectedOutfitId, out error);
            Toast(ok ? "Wearing it. Prestige updated." : ErrorText(error));
            AfterAction();
        }

        private void OnUnequipClicked()
        {
            EnsureWardrobe();
            if (_wardrobe == null || _selectedOutfitId.Length == 0) return;
            AudioManager.Click();
            string error;
            bool ok = _wardrobe.TryUnequip(_selectedOutfitId, out error);
            Toast(ok ? "Taken off." : ErrorText(error));
            AfterAction();
        }

        private void AfterAction()
        {
            if (_session != null) _session.RaiseStateChanged();
            Refresh();
        }

        // ---- V46: kaydırma durumu, ipucu ve seçili satır mini etiketi ----

        private void OnListScrolled(Vector2 position)
        {
            UpdateScrollState();
        }

        private void Update()
        {
            if (!_isOpen || _listScroll == null) return;
            float normalized = _listScroll.verticalNormalizedPosition;
            if (float.IsNaN(normalized)) return;
            if (!float.IsNaN(_lastNormalizedPosition)
                && Mathf.Abs(normalized - _lastNormalizedPosition) < 0.0005f) return;
            UpdateScrollState();
        }

        private void UpdateScrollState()
        {
            int count = _visibleEntries != null ? _visibleEntries.Count : 0;
            float normalized = _listScroll != null ? _listScroll.verticalNormalizedPosition : 1f;
            if (float.IsNaN(normalized)) normalized = 1f;
            _lastNormalizedPosition = normalized;
            bool atEnd = IsScrolledToEnd(normalized, count);
            string hint = FormatScrollHint(count, atEnd);
            if (hint != _lastHintText)
            {
                _lastHintText = hint;
                UiLookup.SetText(_scrollHintText, hint);
            }
            if (_detailListHintText == null) return;
            int selectedIndex = -1;
            string displayName = "";
            if (_visibleEntries != null)
            {
                for (int i = 0; i < _visibleEntries.Count; i++)
                {
                    WardrobeShopEntry entry = _visibleEntries[i];
                    if (entry == null || entry.Definition == null) continue;
                    if (entry.Definition.Id == _selectedOutfitId)
                    {
                        selectedIndex = i;
                        displayName = entry.Definition.DisplayNameEn;
                        break;
                    }
                }
            }
            float offset = ScrollOffsetForNormalizedPosition(normalized, count);
            string mini = SelectionMiniLabel(displayName, selectedIndex, count, offset);
            if (mini != _lastMiniText)
            {
                _lastMiniText = mini;
                UiLookup.SetText(_detailListHintText, mini);
            }
        }

        private TextMeshProUGUI EnsureDetailPrestigeHelp()
        {
            Transform detailCard = UiLookup.FindChild(transform, "DetailCard");
            if (detailCard == null) return null;
            var obj = new GameObject("DetailPrestigeHelpText", typeof(RectTransform));
            obj.transform.SetParent(detailCard, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(DetailPadX, -DetailPrestigeHelpTop);
            rect.sizeDelta = new Vector2(DetailInnerWidth, DetailPrestigeHelpHeight);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = PrestigeHelpText;
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.verticalAlignment = VerticalAlignmentOptions.Top;
            tmp.fontSize = DetailPrestigeHelpFontSize;
            tmp.fontSizeMax = DetailPrestigeHelpFontSize;
            tmp.fontSizeMin = DetailPrestigeHelpFontSizeMin;
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = UiTheme.Light400;
            tmp.raycastTarget = false;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        private TextMeshProUGUI EnsureDetailListHint()
        {
            Transform detailCard = UiLookup.FindChild(transform, "DetailCard");
            if (detailCard == null) return null;
            var obj = new GameObject("DetailListHintText", typeof(RectTransform));
            obj.transform.SetParent(detailCard, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(DetailPadX, -DetailListHintTop);
            rect.sizeDelta = new Vector2(DetailInnerWidth, DetailListHintHeight);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = "";
            tmp.alignment = TextAlignmentOptions.TopLeft;
            tmp.verticalAlignment = VerticalAlignmentOptions.Top;
            tmp.fontSize = DetailListHintFontSize;
            tmp.fontSizeMax = DetailListHintFontSize;
            tmp.fontSizeMin = DetailListHintFontSizeMin;
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = UiTheme.Gold400;
            tmp.raycastTarget = false;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        private Sprite FindOutfitSprite(string outfitId)
        {
            Outfit outfit = LayeredCharacterView.FindOutfit(outfitAssets, outfitId);
            return outfit != null ? outfit.LayerSprite : null;
        }

        private static string ErrorText(string errorCode)
        {
            switch (errorCode)
            {
                case WardrobeErrorCodes.OutfitNotFound: return "That piece is not in the shop.";
                case WardrobeErrorCodes.TitleLocked: return "Locked behind a title you have not earned yet.";
                case WardrobeErrorCodes.InsufficientCash: return "Not enough cash for that piece.";
                case WardrobeErrorCodes.AlreadyOwned: return "You already own that piece.";
                case WardrobeErrorCodes.NotOwned: return "Buy it first, then wear it.";
                case WardrobeErrorCodes.NotEquipped: return "That piece is not worn right now.";
                case WardrobeErrorCodes.GenderMismatch: return "That cut does not fit your look.";
                case WardrobeErrorCodes.InvalidOutfitSlot: return "That slot is managed on the character screen.";
                default: return "That did not work.";
            }
        }

        private void EnsureWardrobe()
        {
            if (_session == null) _session = GameSession.Instance;
            if (_wardrobe == null)
            {
                _wardrobe = FindAnyObjectByType<WardrobeManager>(FindObjectsInactive.Include);
            }
            if (_wardrobe == null)
            {
                var obj = new GameObject("WardrobeManagerRuntime");
                obj.transform.SetParent(transform, false);
                _wardrobe = obj.AddComponent<WardrobeManager>();
            }
            if (_session != null && _session.State != null && _wardrobe.BoundState == null)
            {
                IContentCatalog catalog = GameBootstrap.SnapshotOf(_session) ?? _session.Catalog;
                if (catalog != null) _wardrobe.Initialize(_session.State, catalog);
            }
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
            else Debug.Log(message);
        }

        private static void SetButtonLabel(Button button, string text)
        {
            if (button == null) return;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            UiLookup.SetText(label, text);
        }

        private static void ConfigureActionButtonTint(Button button)
        {
            if (button == null) return;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.05f, 1.02f, 1f),
                pressedColor = new Color(0.88f, 0.86f, 0.82f, 1f),
                selectedColor = Color.white,
                disabledColor = Color.white,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
        }

        /// <summary>
        /// V45: ikon yuvası ve etiket dikdörtgenini sabitlerden zorlar (sahne
        /// eski kalmış olsa bile ikon metne binmez, metin sağdan kesilmez).
        /// </summary>
        private static void ApplyActionButtonLayout(Button button, Image icon)
        {
            if (button == null) return;
            if (icon != null)
            {
                RectTransform iconRect = icon.rectTransform;
                iconRect.anchorMin = new Vector2(0f, 0.5f);
                iconRect.anchorMax = new Vector2(0f, 0.5f);
                iconRect.pivot = new Vector2(0f, 0.5f);
                iconRect.anchoredPosition = new Vector2(ButtonIconX, 0f);
                iconRect.sizeDelta = new Vector2(ButtonIconSize, ButtonIconSize);
                icon.preserveAspect = true;
            }
            Transform label = button.transform.Find("Label");
            if (label == null)
            {
                TextMeshProUGUI any = button.GetComponentInChildren<TextMeshProUGUI>(true);
                if (any != null) label = any.transform;
            }
            var labelRect = label as RectTransform;
            if (labelRect != null)
            {
                labelRect.anchorMin = Vector2.zero;
                labelRect.anchorMax = Vector2.one;
                labelRect.offsetMin = new Vector2(ButtonTextLeft, 4f);
                labelRect.offsetMax = new Vector2(-ButtonTextRightPad, -4f);
            }
            TextMeshProUGUI text = label != null ? label.GetComponent<TextMeshProUGUI>() : null;
            if (text != null)
            {
                text.alignment = TextAlignmentOptions.Center;
                text.verticalAlignment = VerticalAlignmentOptions.Middle;
                text.enableAutoSizing = true;
                text.fontSizeMax = ButtonFontSize;
                text.fontSizeMin = ButtonFontSizeMin;
                text.characterSpacing = ButtonCharacterSpacing;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.raycastTarget = false;
            }
        }

        private static Image ResolveActionIcon(Button button, GameIcon fallbackIcon,
            ref Sprite normalSprite, ref bool coloredSprite)
        {
            if (button == null) return null;
            Image background = button.GetComponent<Image>();
            coloredSprite = background != null && background.sprite != null
                && background.sprite != UiRoundedStyle.RoundedSprite();
            ConfigureActionButtonTint(button);
            Image icon = UiLookup.FindImage(button.transform, "Icon");
            if (icon == null)
            {
                var iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(button.transform, false);
                icon = iconObj.GetComponent<Image>();
            }
            if (normalSprite == null) normalSprite = icon.sprite;
            if (normalSprite == null)
            {
                normalSprite = UiGameCards.IconSprite(fallbackIcon);
                icon.sprite = normalSprite;
            }
            ApplyActionButtonLayout(button, icon);
            return icon;
        }

        // FIX-22 / VP10-08: sağ kenar metin/çiplerini ve sağ sütun elemanlarını
        // panel içi sağ payı >=24 px kalacak şekilde hizalar (prefab eski
        // yerleşimle kalmış olsa bile çalışma anında taşma engellenir).
        private void ApplyPanelLayout()
        {
            if (_panelObject == null) return;
            Transform panel = _panelObject.transform;
            PlaceChildRect(_prestigeText != null ? _prestigeText.gameObject : null,
                PrestigeX, SummaryTop, PrestigeWidth, SummaryHeight);
            PlaceChildRect(_qualityText != null ? _qualityText.gameObject : null,
                QualityX, SummaryTop, QualityWidth, SummaryHeight);
            PlaceChildRect(_scrollHintText != null ? _scrollHintText.gameObject : null,
                ViewportX, ScrollHintTop, ScrollHintWidth, 24f);
            PlaceChildRect(panel.Find("DetailCard") != null ? panel.Find("DetailCard").gameObject : null,
                DetailX, DetailTop, DetailWidth, DetailHeight);
            // Sahne eski kalmışsa bile sağ sütun ve liste yeni ölçülerle hizalanır.
            PlaceChildRect(panel.Find("PreviewRoot") != null ? panel.Find("PreviewRoot").gameObject : null,
                PreviewX, PreviewTop, PreviewWidth, PreviewHeight);
            PlaceChildRect(panel.Find("ListViewport") != null ? panel.Find("ListViewport").gameObject : null,
                ViewportX, ViewportTop, ViewportWidth, ViewportHeight);
            PlaceChildRect(panel.Find("ListScrollbar") != null ? panel.Find("ListScrollbar").gameObject : null,
                ScrollbarX, ViewportTop, ScrollbarWidth, ViewportHeight);
            PlaceChildRect(panel.Find("CloseButton") != null ? panel.Find("CloseButton").gameObject : null,
                CloseButtonX, CloseButtonTop, CloseButtonWidth, CloseButtonHeight);
            PlaceChildRect(_buyButton != null ? _buyButton.gameObject : null,
                PreviewX, ButtonTop, ButtonWidth, ButtonHeight);
            PlaceChildRect(_equipButton != null ? _equipButton.gameObject : null,
                PreviewX + ButtonWidth + ButtonGap, ButtonTop, ButtonWidth, ButtonHeight);
            PlaceChildRect(_unequipButton != null ? _unequipButton.gameObject : null,
                PreviewX + 2f * (ButtonWidth + ButtonGap), ButtonTop, ButtonWidth, ButtonHeight);
        }

        private static void PlaceChildRect(GameObject obj, float x, float top, float width, float height)
        {
            if (obj == null) return;
            var rect = obj.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private void Resolve()
        {
            _panelObject = UiLookup.FindObject(transform, "ShopPanel");
            _dimObject = UiLookup.FindObject(transform, "ModalDim");
            _listContent = UiLookup.FindChild(transform, "ListContent");
            _prestigeText = UiLookup.FindText(transform, "PrestigeText");
            _qualityText = UiLookup.FindText(transform, "QualityText");
            _effectsText = UiLookup.FindText(transform, "EffectsText");
            _detailText = UiLookup.FindText(transform, "DetailText");
            _scrollHintText = UiLookup.FindText(transform, "ScrollHintText");
            _detailNameText = UiLookup.FindText(transform, "DetailNameText");
            _detailSlotText = UiLookup.FindText(transform, "DetailSlotText");
            _detailPrestigeValueText = UiLookup.FindText(transform, "DetailPrestigeValueText");
            _detailPrestigeLabelText = UiLookup.FindText(transform, "DetailPrestigeLabelText");
            _detailPriceText = UiLookup.FindText(transform, "DetailPriceText");
            _detailStatusText = UiLookup.FindText(transform, "DetailStatusText");
            _detailDescText = UiLookup.FindText(transform, "DetailDescText");
            _detailListHintText = UiLookup.FindText(transform, "DetailListHintText");
            if (_detailListHintText == null) _detailListHintText = EnsureDetailListHint();
            _detailPrestigeHelpText = UiLookup.FindText(transform, "DetailPrestigeHelpText");
            if (_detailPrestigeHelpText == null) _detailPrestigeHelpText = EnsureDetailPrestigeHelp();
            _previewLabelText = UiLookup.FindText(transform, "PreviewLabel");
            _detailCoinIcon = UiLookup.FindObject(transform, "DetailCoinIcon");
            Transform viewport = UiLookup.FindChild(transform, "ListViewport");
            _listScroll = viewport != null ? viewport.GetComponent<ScrollRect>() : null;
            if (_listScroll != null)
            {
                _listScroll.onValueChanged.RemoveListener(OnListScrolled);
                _listScroll.onValueChanged.AddListener(OnListScrolled);
            }
            _buyButton = UiLookup.FindComponent<Button>(transform, "BuyButton");
            _equipButton = UiLookup.FindComponent<Button>(transform, "EquipButton");
            _unequipButton = UiLookup.FindComponent<Button>(transform, "UnequipButton");

            UiRoundedStyle.ApplyPrefabButton(_buyButton, BuyButtonColor, BuyButtonTextColor, "green",
                ButtonFontSize, ButtonFontSizeMin);
            UiRoundedStyle.ApplyPrefabButton(_equipButton, WearButtonColor, WearButtonTextColor, "cream",
                ButtonFontSize, ButtonFontSizeMin);
            UiRoundedStyle.ApplyPrefabButton(_unequipButton, RemoveButtonColor, RemoveButtonTextColor, "red",
                ButtonFontSize, ButtonFontSizeMin);
            _buyIcon = ResolveActionIcon(_buyButton, GameIcon.Coin,
                ref _buyIconNormal, ref _buyColoredSprite);
            _equipIcon = ResolveActionIcon(_equipButton, GameIcon.Check,
                ref _equipIconNormal, ref _equipColoredSprite);
            _unequipIcon = ResolveActionIcon(_unequipButton, GameIcon.Trash,
                ref _unequipIconNormal, ref _unequipColoredSprite);
            ApplyPanelLayout();

            if (_preview == null)
            {
                _preview = previewView != null ? previewView
                    : GetComponentInChildren<LayeredCharacterView>(true);
            }
            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            UiFontRegistry.ApplyTitle(title);
            TextMeshProUGUI[] texts = GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == title) continue;
                UiFontRegistry.ApplyBody(texts[i]);
            }
        }
    }
}
