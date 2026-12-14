using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// W2b kiyafet magazasi paneli (D-11 Dalga 2: 6 parca x 2 varyant).
    /// Kendi sol-alt "Wardrobe" dugmesiyle acilir (Plan panelinin disinda);
    /// Plan/HUD denetleyicilerine dokunulmaz. Satir secimi onizlemeyi
    /// (LayeredCharacterView, oyuncunun cinsiyet baz gorunumu uzerinde)
    /// gunceller; Buy/Wear/Remove WardrobeManager uzerinden gider.
    /// Sahne baglama isi SceneBuilder BuildWardrobeShopPanel'dedir.
    /// </summary>
    public class WardrobeShopPanel : MonoBehaviour
    {
        [SerializeField] private Outfit[] outfitAssets;
        [SerializeField] private LayeredCharacterView previewView;

        private const int RowHeight = 84;
        private const int RowSpacing = 8;

        private GameSession _session;
        private WardrobeManager _wardrobe;
        private GameObject _panelObject;
        private GameObject _dimObject;
        private Transform _listContent;
        private LayeredCharacterView _preview;
        private TextMeshProUGUI _prestigeText;
        private TextMeshProUGUI _effectsText;
        private TextMeshProUGUI _detailText;
        private Button _buyButton;
        private Button _equipButton;
        private Button _unequipButton;
        private string _selectedOutfitId = "";
        private bool _isOpen;

        public bool IsOpen { get { return _isOpen; } }

        /// <summary>GameBootstrap/ilerideki baglayicilar icin (panel kendi kendini de cozer).</summary>
        public void Bind(GameSession session, WardrobeManager wardrobe)
        {
            Unsubscribe();
            _session = session;
            _wardrobe = wardrobe;
            Resolve();
            EnsureWardrobe();
            Subscribe();
            Refresh();
        }

        private void Awake()
        {
            Resolve();
            WireButtons();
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
            UiLookup.FindButton(transform, "WardrobeButton", delegate { AudioManager.Click(); Toggle(); });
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
            int equippedPrestige = WardrobeShopQuery.GetEquippedPrestige(state, catalog);
            int titlePrestige = WardrobeShopQuery.GetTitlePrestige(state);
            UiLookup.SetText(_prestigeText,
                "Prestige " + prestige + "  (worn " + equippedPrestige + " + titles " + titlePrestige
                + ")  ·  Cash " + HudTextFormatter.FormatCash(state.Resources.Cash));
            UiLookup.SetText(_effectsText, PrestigeEffects.BuildSummary(state));

            List<WardrobeShopEntry> entries = WardrobeShopQuery.GetEntries(state, catalog);
            if (_selectedOutfitId.Length == 0 && entries.Count > 0)
            {
                _selectedOutfitId = entries[0].Definition.Id;
            }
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
                float height = entries.Count * (RowHeight + RowSpacing);
                rect.offsetMin = new Vector2(rect.offsetMin.x, -height);
                rect.offsetMax = new Vector2(rect.offsetMax.x, 0f);
            }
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
            if (entry.IsEquipped) image.color = new Color(0.14f, 0.26f, 0.16f, 0.95f);
            else if (selected) image.color = new Color(0.32f, 0.24f, 0.10f, 0.98f);
            else if (entry.LockReason.Length > 0) image.color = new Color(0.09f, 0.09f, 0.11f, 0.95f);
            else image.color = new Color(0.13f, 0.13f, 0.20f, 0.95f);

            var button = row.GetComponent<Button>();
            button.targetGraphic = image;
            string capturedId = definition.Id;
            button.onClick.AddListener(delegate
            {
                AudioManager.Click();
                _selectedOutfitId = capturedId;
                Refresh();
            });

            var thumb = new GameObject("Thumb", typeof(RectTransform), typeof(Image));
            thumb.transform.SetParent(row.transform, false);
            var thumbRect = thumb.GetComponent<RectTransform>();
            thumbRect.anchorMin = new Vector2(0f, 0.5f);
            thumbRect.anchorMax = new Vector2(0f, 0.5f);
            thumbRect.pivot = new Vector2(0f, 0.5f);
            thumbRect.anchoredPosition = new Vector2(10f, 0f);
            thumbRect.sizeDelta = new Vector2(64f, 64f);
            var thumbImage = thumb.GetComponent<Image>();
            thumbImage.preserveAspect = true;
            thumbImage.raycastTarget = false;
            thumbImage.sprite = FindOutfitSprite(capturedId);
            thumbImage.color = new Color(0.16f, 0.16f, 0.22f, 1f);
            if (thumbImage.sprite != null) thumbImage.color = Color.white;

            var labelObject = new GameObject("Label", typeof(RectTransform));
            labelObject.transform.SetParent(row.transform, false);
            var labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(86f, 4f);
            labelRect.offsetMax = new Vector2(-12f, -4f);
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            label.text = BuildEntryLabel(entry);
            label.alignment = TextAlignmentOptions.Left;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.fontSizeMax = 23f;
            label.fontSizeMin = 17f;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.color = new Color(0.95f, 0.92f, 0.82f, 1f);
            label.raycastTarget = false;
            UiFontRegistry.ApplyBody(label);
        }

        private static string BuildEntryLabel(WardrobeShopEntry entry)
        {
            OutfitDefinitionData definition = entry.Definition;
            string text = definition.DisplayNameEn + " (" + SlotDisplayName(definition.Slot) + ")"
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
                UiLookup.SetText(_detailText, "Pick a piece to try it on.");
                SetButtonInteractable(_buyButton, false);
                SetButtonInteractable(_equipButton, false);
                SetButtonInteractable(_unequipButton, false);
                ApplyPreview("", state, catalog);
                return;
            }

            OutfitDefinitionData definition = selected.Definition;
            string look = state.Player.Gender == CharacterGender.Female ? "Female" : "Male";
            var detail = new System.Text.StringBuilder();
            detail.Append(definition.DisplayNameEn).Append(" — ").Append(SlotDisplayName(definition.Slot));
            detail.Append("\nPrestige +").Append(definition.PrestigeValue);
            if (selected.IsOwned)
            {
                detail.Append(" · Owned");
            }
            else
            {
                detail.Append(" · ").Append(HudTextFormatter.FormatCash(selected.EffectivePrice));
            }
            if (selected.LockReason.Length > 0) detail.Append("\n").Append(selected.LockReason);
            if (selected.IsEquipped) detail.Append("\nYou are wearing this.");
            detail.Append("\nShown on your ").Append(look).Append(" look.");
            UiLookup.SetText(_detailText, detail.ToString());

            bool canAfford = state.Resources.Cash >= selected.EffectivePrice;
            SetButtonInteractable(_buyButton,
                !selected.IsOwned && selected.IsTitleUnlocked && selected.IsGenderAllowed && canAfford);
            SetButtonLabel(_buyButton, "Buy " + HudTextFormatter.FormatCash(selected.EffectivePrice));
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

        private void Resolve()
        {
            _panelObject = UiLookup.FindObject(transform, "ShopPanel");
            _dimObject = UiLookup.FindObject(transform, "ModalDim");
            _listContent = UiLookup.FindChild(transform, "ListContent");
            _prestigeText = UiLookup.FindText(transform, "PrestigeText");
            _effectsText = UiLookup.FindText(transform, "EffectsText");
            _detailText = UiLookup.FindText(transform, "DetailText");
            _buyButton = UiLookup.FindComponent<Button>(transform, "BuyButton");
            _equipButton = UiLookup.FindComponent<Button>(transform, "EquipButton");
            _unequipButton = UiLookup.FindComponent<Button>(transform, "UnequipButton");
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
                // Krem/altin buton etiketleri koyu, lacivert panel metinleri acik
                // kalsin; ApplyBody yalniz font ailesini degistirir.
            }
        }
    }
}
