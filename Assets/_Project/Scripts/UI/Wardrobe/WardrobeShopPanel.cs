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
    /// <summary>
    /// W2b kiyafet magazasi paneli (D-11 Dalga 2: 6 parca x 2 varyant).
    /// FIX-9: 1280x820 panel; sol tarafta 7 tam satirlik kaydirmali liste
    /// (RectMask2D + gorunur scrollbar, 68 px zoom'lu parca ikonu), sagda
    /// prova + detay karti, altta krem yesil (Buy) / krem (Wear) / kirmizi
    /// (Remove) 9-slice butonlar. Satir secimi onizlemeyi gunceller;
    /// Buy/Wear/Remove WardrobeManager uzerinden gider.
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
        public const float ContentRightInset = 76f;
        public const float ContentRight = PanelWidth - ContentRightInset;
        public const float ViewportX = 24f;
        public const float ViewportTop = 132f;
        public const float ViewportWidth = 672f;
        public const float ScrollbarX = 700f;
        public const float ScrollbarWidth = 14f;
        public const float PreviewX = 716f;
        public const float PreviewTop = 132f;
        public const float PreviewWidth = 300f;
        public const float PreviewHeight = 520f;
        public const float DetailX = 1032f;
        public const float DetailTop = 132f;
        public const float DetailWidth = ContentRight - DetailX;
        public const float DetailHeight = 520f;
        public const float ButtonTop = 716f;
        public const float ButtonWidth = 156f;
        public const float ButtonHeight = 52f;
        public const float ButtonGap = 10f;
        public const float ButtonFontSize = 22f;
        public const float ButtonFontSizeMin = 16f;
        public const float ScrollHintTop = 752f;
        public const float ScrollHintWidth = 672f;
        public const float SummaryTop = 88f;
        public const float SummaryHeight = 32f;
        public const float PrestigeX = 24f;
        public const float PrestigeWidth = 760f;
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

        public static readonly Color SelectedRowColor = new Color(0.25f, 0.20f, 0.11f, 0.98f);
        public static readonly Color EquippedRowColor = new Color(0.12f, 0.25f, 0.17f, 0.98f);
        public static readonly Color NormalRowColor = new Color(0.12f, 0.17f, 0.24f, 0.96f);
        public static readonly Color LockedRowColor = new Color(0.09f, 0.10f, 0.14f, 0.95f);
        public static readonly Color RowNameColor = UiTheme.Light100;
        public static readonly Color RowMetaColor = UiTheme.ModalBodyText;
        public static readonly Color BuyButtonColor = UiTheme.Green500;
        public static readonly Color BuyButtonTextColor = UiTheme.Ink900;
        public static readonly Color WearButtonColor = UiTheme.Cream100;
        public static readonly Color WearButtonTextColor = UiTheme.Ink900;
        public static readonly Color RemoveButtonColor = UiTheme.Red600;
        public static readonly Color RemoveButtonTextColor = UiTheme.Cream100;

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
        private ScrollRect _listScroll;
        private Button _buyButton;
        private Button _equipButton;
        private Button _unequipButton;
        private string _selectedOutfitId = "";
        private bool _isOpen;
        // FIX-14: acici dugme modal kokunden alinip VenueSideChrome katmanina tasinir.
        private Button _openerButton;
        private bool _openerAttached;

        public bool IsOpen { get { return _isOpen; } }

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

        public static Rect CloseButtonScreenRect()
        {
            return new Rect(PanelScreenX + CloseButtonX, PanelScreenY + CloseButtonTop,
                CloseButtonWidth, CloseButtonHeight);
        }

        /// <summary>Satır içi metin sınırı (ekran uzayı): ad/meta için sağ iç pay 12 px.</summary>
        public static Rect RowTextScreenRect(int rowIndex, float topOffset, float height)
        {
            Rect viewport = ViewportScreenRect();
            float top = viewport.y + ListPadding + rowIndex * (RowHeight + RowSpacing) + topOffset;
            return new Rect(viewport.x + 84f, top, ViewportWidth - 84f - 12f, height);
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
            if (totalCount > VisibleRows)
                return "Showing " + VisibleRows + " of " + totalCount + " pieces — scroll for more";
            return "All " + totalCount + " pieces shown";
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
        }

        private void WireButtons()
        {
            UiLookup.FindButton(transform, "CloseButton", delegate { AudioManager.Click(); Close(); });
            UiLookup.FindButton(transform, "BuyButton", OnBuyClicked);
            UiLookup.FindButton(transform, "EquipButton", OnEquipClicked);
            UiLookup.FindButton(transform, "UnequipButton", OnUnequipClicked);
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
            Refresh();
            SetPanelVisible(true);
            _isOpen = true;
            if (_listScroll != null) _listScroll.verticalNormalizedPosition = 1f;
        }

        public void Close()
        {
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
            if (_effectsText != null)
            {
                _effectsText.text = "";
                if (_effectsText.gameObject.activeSelf) _effectsText.gameObject.SetActive(false);
            }

            List<WardrobeShopEntry> entries = WardrobeShopQuery.GetEntries(state, catalog);
            if (_selectedOutfitId.Length == 0 && entries.Count > 0)
            {
                _selectedOutfitId = entries[0].Definition.Id;
            }
            UiLookup.SetText(_scrollHintText, FormatScrollHint(entries.Count));
            RebuildRows(entries, state, catalog);
            UpdateDetailAndPreview(entries, state, catalog);
        }

        private void RebuildRows(List<WardrobeShopEntry> entries, GameState state, IContentCatalog catalog)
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
            bool selected = definition.Id == _selectedOutfitId;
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

            Color accentColor = entry.IsEquipped ? UiTheme.Green500
                : selected ? UiTheme.Gold400 : new Color(0f, 0f, 0f, 0f);
            var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
            accent.transform.SetParent(row.transform, false);
            var accentRect = accent.GetComponent<RectTransform>();
            accentRect.anchorMin = new Vector2(0f, 0.5f);
            accentRect.anchorMax = new Vector2(0f, 0.5f);
            accentRect.pivot = new Vector2(0f, 0.5f);
            accentRect.anchoredPosition = new Vector2(5f, 0f);
            accentRect.sizeDelta = new Vector2(4f, RowHeight - 24f);
            var accentImage = accent.GetComponent<Image>();
            accentImage.color = accentColor;
            accentImage.raycastTarget = false;

            Sprite sprite = FindOutfitSprite(capturedId);
            CreateThumbnail(row.transform, sprite, RowHeight);

            TextMeshProUGUI nameLabel = CreateRowText(row.transform, "Name", definition.DisplayNameEn,
                RowNameFontSize, RowNameFontSizeMin, RowNameColor, true, 84f, 8f, 30f);
            nameLabel.overflowMode = TextOverflowModes.Ellipsis;
            nameLabel.textWrappingMode = TextWrappingModes.NoWrap;
            CreateRowText(row.transform, "Meta", BuildEntryMeta(entry),
                RowMetaFontSize, RowMetaFontSizeMin, RowMetaColor, false, 84f, 39f, 33f);
        }

        private static void CreateThumbnail(Transform row, Sprite sprite, float rowHeight)
        {
            var thumb = new GameObject("Thumb", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            thumb.transform.SetParent(row, false);
            var thumbRect = thumb.GetComponent<RectTransform>();
            thumbRect.anchorMin = new Vector2(0f, 0.5f);
            thumbRect.anchorMax = new Vector2(0f, 0.5f);
            thumbRect.pivot = new Vector2(0f, 0.5f);
            thumbRect.anchoredPosition = new Vector2(10f, 0f);
            thumbRect.sizeDelta = new Vector2(IconSize, IconSize);
            var thumbImage = thumb.GetComponent<Image>();
            UiRoundedStyle.ApplySurface(thumbImage, new Color(0.07f, 0.10f, 0.16f, 1f));
            thumbImage.raycastTarget = false;

            if (sprite == null) return;
            Vector4 crop = GetOutfitCrop(sprite.name);
            float side = Mathf.Clamp(crop.z, 160f, SourceCanvasWidth);
            float width = IconSize * SourceCanvasWidth / side;
            float height = IconSize * SourceCanvasHeight / side;
            float xLocal = (crop.x / SourceCanvasWidth - 0.5f) * width;
            float yLocal = (0.5f - crop.y / SourceCanvasHeight) * height;

            var icon = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            icon.transform.SetParent(thumb.transform, false);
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
            float fontSize, float minFontSize, Color color, bool bold, float left, float top, float height)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(row, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(left, -(top + height));
            rect.offsetMax = new Vector2(-12f, -top);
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

        private static string BuildEntryMeta(WardrobeShopEntry entry)
        {
            OutfitDefinitionData definition = entry.Definition;
            string text = SlotDisplayName(definition.Slot)
                + " · +" + definition.PrestigeValue + " prestige";
            if (!entry.IsOwned)
            {
                text += " · " + HudTextFormatter.FormatCash(entry.EffectivePrice);
                if (entry.EffectivePrice != definition.Price)
                {
                    text += " (was " + HudTextFormatter.FormatCash(definition.Price) + ")";
                }
            }
            if (entry.IsEquipped) text += " · WORN";
            else if (entry.IsOwned) text += " · Owned";
            if (entry.LockReason.Length > 0) text += " · " + entry.LockReason;
            return text;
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
            if (selected == null)
            {
                UiLookup.SetText(_detailText,
                    "<b>Pick a piece</b>\n<color=#A9B7C4>Select an item on the left to try it on your character.</color>");
                SetButtonInteractable(_buyButton, false);
                SetButtonInteractable(_equipButton, false);
                SetButtonInteractable(_unequipButton, false);
                SetButtonLabel(_buyButton, "Buy");
                ApplyPreview("", state, catalog);
                return;
            }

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

            bool canAfford = state.Resources.Cash >= selected.EffectivePrice;
            SetButtonInteractable(_buyButton,
                !selected.IsOwned && selected.IsTitleUnlocked && selected.IsGenderAllowed && canAfford);
            SetButtonLabel(_buyButton, selected.IsOwned ? "Owned" : "Buy " + HudTextFormatter.FormatCash(selected.EffectivePrice));
            SetButtonInteractable(_equipButton,
                selected.IsOwned && !selected.IsEquipped && selected.IsTitleUnlocked && selected.IsGenderAllowed);
            SetButtonInteractable(_unequipButton, selected.IsEquipped);
            ApplyPreview(definition.Id, state, catalog);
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
            if (_preview == null || state == null || state.Player == null) return;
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
            Toast(ok ? "Bought. Now wear it from the shop panel." : ErrorText(error));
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

        private static void SetButtonInteractable(Button button, bool interactable)
        {
            if (button != null) button.interactable = interactable;
        }

        private static void SetButtonLabel(Button button, string text)
        {
            if (button == null) return;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            UiLookup.SetText(label, text);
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
            Transform viewport = UiLookup.FindChild(transform, "ListViewport");
            _listScroll = viewport != null ? viewport.GetComponent<ScrollRect>() : null;
            _buyButton = UiLookup.FindComponent<Button>(transform, "BuyButton");
            _equipButton = UiLookup.FindComponent<Button>(transform, "EquipButton");
            _unequipButton = UiLookup.FindComponent<Button>(transform, "UnequipButton");

            UiRoundedStyle.ApplyPrefabButton(_buyButton, BuyButtonColor, BuyButtonTextColor, "green",
                ButtonFontSize, ButtonFontSizeMin);
            UiRoundedStyle.ApplyPrefabButton(_equipButton, WearButtonColor, WearButtonTextColor, "cream",
                ButtonFontSize, ButtonFontSizeMin);
            UiRoundedStyle.ApplyPrefabButton(_unequipButton, RemoveButtonColor, RemoveButtonTextColor, "red",
                ButtonFontSize, ButtonFontSizeMin);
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
