using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Kayıt slotu seçim paneli (W3/D-10; UI-G1 "kayıt kartı" dili): autosave +
    /// 3 manuel slot. Her kartta solda altın çerçeveli 72 px slot madalyonu,
    /// altın "NIGHT n" rozeti, 24 px oyuncu adı, mekân çipi, yeşil kasa çipi ve
    /// küçük tarih satırı bulunur; autosave kartı altın "AUTOSAVE" kurdelesiyle
    /// ayrışır, boş slotlar kesikli altın çerçeveyle "Empty slot" der. Load
    /// seçilen slotu SlotPicked ile bildirir (MainMenu sahne rotasını yapar);
    /// Delete iki tıklamalı onay ister (ilki kolu kurar, ikincisi siler).
    /// </summary>
    public class SaveSlotsPanel : MonoBehaviour
    {
        private GameSession _session;
        private Transform _cardsRoot;
        private int _armedDeleteSlot = -1;
        private int _armedSaveSlot = -1;
        private int _lastSavedSlotId = -1;
        private bool _saving;

        public event Action<int> SlotPicked;
        public event Action Closed;

        public bool IsOpen
        {
            get { return gameObject.activeSelf; }
        }

        public void Bind(GameSession session)
        {
            _session = session;
        }

        private bool _initialized;

        private void Awake()
        {
            EnsureInitialized();
        }

        // Panel inaktif kurulursa Awake ertelenir ve ilk Open() kendini
        // gizlerdi; tembel kurulum bunu onler (QA r6).
        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _cardsRoot = UiLookup.FindChild(transform, "CardsRoot");
            UiLookup.FindButton(transform, "CloseButton", delegate
            {
                AudioManager.Click();
                Close();
            });
            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            UiFontRegistry.ApplyTitle(title);
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            Refresh();
        }

        public void Open() => OpenPanel(false);

        public void OpenForSave() => OpenPanel(true);

        /// <summary>
        /// Menü illüstrasyonu zemini (BUG-R7-08) yalnız ana menüden açılan Load
        /// görünümü içindir; oyun içi Save'de oyun karartmanın altında görünür kalır.
        /// Eskiden mekânda Save'e basınca ekranı sokak illüstrasyonu kaplıyor, oyun
        /// mekândan çıkmış gibi görünüyordu.
        /// </summary>
        public static bool ShowsMenuBackdrop(bool saving)
        {
            return !saving;
        }

        private void OpenPanel(bool saving)
        {
            _saving = saving;
            _armedSaveSlot = -1;
            _lastSavedSlotId = -1;
            GameObject backdrop = UiLookup.FindObject(transform, "BackdropImage");
            if (backdrop != null && backdrop.activeSelf != ShowsMenuBackdrop(saving))
                backdrop.SetActive(ShowsMenuBackdrop(saving));
            transform.SetAsLastSibling();
            UiLookup.SetText(UiLookup.FindText(transform, "TitleText"), saving ? "SAVE GAME" : "LOAD GAME");
            EnsureInitialized();
            if (_session == null) _session = GameSession.Instance;
            _armedDeleteSlot = -1;
            if (gameObject.activeSelf) Refresh();
            else gameObject.SetActive(true); // OnEnable refreshes the cards.
            UiPopTween tween = UiPopTween.Ensure(gameObject);
            if (tween != null)
            {
                Transform panel = UiLookup.FindChild(transform, "SlotsPanel");
                UiPopTween panelTween = panel != null ? UiPopTween.Ensure(panel.gameObject) : tween;
                panelTween.PlayPanelIntro();
            }
            // A11Y18-01: kayıt yuvaları modalı ilk odak + odak tuzağı + Esc ile kapanır.
            FocusNavigator.OpenPanel(this, gameObject, new[] { "CloseButton" }, delegate { Close(); });
        }

        public void Close()
        {
            FocusNavigator.CloseScope(this);
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            if (Closed != null) Closed();
        }

        public void Refresh()
        {
            if (_cardsRoot == null) _cardsRoot = UiLookup.FindChild(transform, "CardsRoot");
            if (_cardsRoot == null) return;
            UiLookup.ClearChildren(_cardsRoot);
            // 23c: save modunda yalnız 3 manuel slot vardır; kartları dikeyde
            // ortalayarak alt bölümdeki büyük boşluğu dengeleriz (load modu 4 kart üstten).
            var cardsLayout = _cardsRoot.GetComponent<VerticalLayoutGroup>();
            if (cardsLayout != null)
                cardsLayout.childAlignment = _saving ? TextAnchor.MiddleCenter : TextAnchor.UpperCenter;
            List<SaveSlotSummary> summaries = _session != null
                ? _session.GetSlotSummaries()
                : EmptySummaries();
            for (int i = 0; i < summaries.Count; i++)
            {
                if (!_saving || SaveSlots.IsManual(summaries[i].SlotId))
                    BuildCard(_cardsRoot, summaries[i]);
            }
        }

        private static List<SaveSlotSummary> EmptySummaries()
        {
            var summaries = new List<SaveSlotSummary>();
            for (int slotId = SaveSlots.Autosave; slotId <= SaveSlots.LastManual; slotId++)
            {
                summaries.Add(SaveSlotSummary.Empty(slotId));
            }
            return summaries;
        }

        public const float PanelHeight = 720f;
        public const float PanelWidth = 1240f;
        public const float HeaderBottom = 74f;
        public const float CardHeight = 118f;
        public const float CardSpacing = 12f;
        public const float CardsTopGap = 120f;
        public const float CardsBottomGap = 72f;
        public const float CloseButtonTop = 640f;
        public const float CloseButtonHeight = 56f;

        // R8: kart satiri olculeri (kurucu + sinir kutusu testleri ayni kaynagi kullanir).
        public const float CardsRootPaddingX = 32f;
        public const float CardContentWidth = PanelWidth - 2f * CardsRootPaddingX; // 1176
        public const float CardTitleFontSize = 24f;
        public const float CardTitleMinFontSize = 17f;
        public const float CardButtonX = 800f;
        public const float CardButtonSpacing = 12f;
        public const float CardButtonWidth = 170f;
        public const float CardButtonHeight = 44f;
        public const float CardDeleteButtonX = CardButtonX + CardButtonWidth + CardButtonSpacing; // 982
        public const float CardButtonTopY = 64f;

        // ---- UI-G1 kayıt kartı ölçüleri ----

        public const float CardMedallionSize = 72f;
        public const float CardMedallionX = 16f;
        public const float CardMedallionTop = 23f;
        public const float CardNightTop = 12f;
        public const float CardNightX = 156f;
        public const float CardNameTop = 6f;
        public const float CardNameHeight = 40f;
        public const float CardNameX = 296f;
        public const float CardChipTop = 46f;
        public const float CardChipHeight = 26f;
        public const float CardDateTop = 78f;
        public const float CardDateHeight = 24f;
        public const float CardDateFontSize = 16f;
        public const float CardRibbonWidth = 132f;
        public const float CardRibbonHeight = 24f;
        public const float CardRibbonTop = -10f;
        public const float CardTextRightLimit = CardButtonX - 8f;
        /// <summary>Sağ üstteki "SLOT n" etiketi için ad satırında ayrılan pay.</summary>
        public const float CardSlotTagReserve = 112f;
        /// <summary>Mekân çipinin kart içi üst sınırı (kasa çipi + Load için yer kalır).</summary>
        public const float CardVenueChipMaxWidth =
            CardTextRightLimit - CardNightX - UiGameCards.MinSaveCashChip - UiGameCards.ChipGap;

        public static readonly Color CardBackgroundColor = UiTheme.WithAlpha(UiTheme.Navy700, 0.96f);
        public static readonly Color CardTitleColor = UiTheme.Cream100;
        public static readonly Color CardDetailColor = UiTheme.ModalBodyText;
        public static readonly Color LoadButtonColor = UiTheme.Cream100;
        public static readonly Color LoadButtonTextColor = UiTheme.Ink900;
        public static readonly Color DeleteButtonColor = UiTheme.Red600;
        public static readonly Color DeleteButtonTextColor = UiTheme.Cream100;
        public static readonly Color DisabledButtonTint = new Color(0.55f, 0.58f, 0.62f, 0.38f);
        public static readonly Color DisabledButtonLabelColor = UiTheme.Hex("8C97A3");
        public static readonly Color AutosaveSurface = UiTheme.Hex("24413F");
        public static readonly Color EmptySurface = UiTheme.Hex("1A2634");
        public static readonly Color CardHoverSurface = UiTheme.Hex("35485F");
        // A11Y18-05: kayıt tarihi koyu zeminlerde (autosave #24413F ~8.3:1, kart #2C3949 ~8.8:1).
        public static readonly Color DateColor = UiTheme.ModalBodyText;

        /// <summary>Kartın durumu (renk/rozet/çerçeve seçimini belirler).</summary>
        public enum SlotCardState
        {
            Empty = 0,
            Damaged = 1,
            Saved = 2,
            Autosave = 3
        }

        public static SlotCardState StateFor(SaveSlotSummary summary)
        {
            if (summary == null) return SlotCardState.Empty;
            if (summary.Exists) return summary.SlotId == SaveSlots.Autosave
                ? SlotCardState.Autosave
                : SlotCardState.Saved;
            return summary.FileExists ? SlotCardState.Damaged : SlotCardState.Empty;
        }

        /// <summary>Gece rozeti: "NIGHT 6"; kayıtlı değilse "EMPTY".</summary>
        public static string FormatNightBadge(SaveSlotSummary summary)
        {
            if (summary == null || !summary.Exists || summary.NightNumber <= 0) return "EMPTY";
            return "NIGHT " + summary.NightNumber;
        }

        /// <summary>Kasa çipi: binlik ayırıcılı ("$78,038").</summary>
        public static string FormatCashChip(int cash)
        {
            // HCI18-04 / A11Y18-08: negatif kasa cipi kalici uyari sembolu tasir.
            string formatted = HudTextFormatter.FormatCash(cash);
            return cash < 0 ? NegativeCashGlyph + " " + formatted : formatted;
        }

        /// <summary>HCI18-04: negatif kasa cipi yesil degil kirmizi/uyari tonundadir.</summary>
        public static ChipTone CashChipTone(int cash)
        {
            return cash < 0 ? ChipTone.Red : ChipTone.Green;
        }

        public const string NegativeCashGlyph = "\u25BC"; // ▼

        /// <summary>Mekân çipi metni: kayıt varsa mekân, boşsa yönlendirme.</summary>
        public static string FormatVenueChip(SaveSlotSummary summary)
        {
            if (summary == null) return "";
            if (summary.Exists)
            {
                return string.IsNullOrEmpty(summary.VenueName) ? "Street" : summary.VenueName;
            }
            return summary.FileExists ? "Damaged save" : "No save yet";
        }

        /// <summary>Kart başlığı: kayıtta oyuncu adı, boşta "Empty slot".</summary>
        public static string FormatCardTitle(SaveSlotSummary summary)
        {
            if (summary == null) return "Empty slot";
            if (summary.Exists) return string.IsNullOrEmpty(summary.PlayerName) ? "Player" : summary.PlayerName;
            return summary.FileExists ? "Damaged save" : "Empty slot";
        }

        /// <summary>Tarih satırı (küçük gri); bilinmeyen tarih boş kalır.</summary>
        public static string FormatDateLine(SaveSlotSummary summary)
        {
            if (summary == null || !summary.Exists) return "";
            string text = summary.SavedDateText ?? "";
            return text == "Unknown date" ? "" : text;
        }

        /// <summary>Manuel slot etiketi ("SLOT 2"); autosave'de kurdele kullanılır.</summary>
        public static string FormatSlotTag(SaveSlotSummary summary)
        {
            if (summary == null) return "";
            if (summary.SlotId == SaveSlots.Autosave) return "";
            return summary.SlotLabel != null ? summary.SlotLabel.ToUpperInvariant() : "";
        }

        /// <summary>HCI18-33 / 23b: boş autosave satırında da "AUTOSAVE" etiketi.</summary>
        public static string FormatSlotTagForCard(SaveSlotSummary summary)
        {
            if (summary == null) return "";
            if (summary.SlotId == SaveSlots.Autosave)
                return summary.Exists ? "" : "AUTOSAVE";
            return FormatSlotTag(summary);
        }

        /// <summary>Slot madalyonu (72 px altın çerçeveli ikon).</summary>
        public static Rect CardMedallionRect()
        {
            return new Rect(CardMedallionX, CardMedallionTop, CardMedallionSize, CardMedallionSize);
        }

        /// <summary>"NIGHT n" altın rozeti.</summary>
        public static Rect CardNightBadgeRect()
        {
            return new Rect(CardNightX, CardNightTop, 110f, CardChipHeight);
        }

        /// <summary>Oyuncu adı satırı (24 px) — slot etiketi çipine yer bırakır.</summary>
        public static Rect CardNameRect()
        {
            return new Rect(CardNameX, CardNameTop,
                CardTextRightLimit - CardNameX - CardSlotTagReserve, CardNameHeight);
        }

        /// <summary>Mekân çipi (genişlik metne göre; burada üst sınır).</summary>
        public static Rect CardVenueChipRect(float width)
        {
            return new Rect(CardNightX, CardChipTop, Mathf.Min(width, CardTextRightLimit - CardNightX),
                CardChipHeight);
        }

        /// <summary>Tarih satırı (küçük gri).</summary>
        public static Rect CardDateRect()
        {
            return new Rect(CardNightX, CardDateTop, CardTextRightLimit - CardNightX, CardDateHeight);
        }

        /// <summary>Load (oyna) / Delete (çöp) düğmeleri: 44 px dokunma hedefi.</summary>
        public static Rect CardButtonRect(bool delete)
        {
            return new Rect(delete ? CardDeleteButtonX : CardButtonX, CardButtonTopY,
                CardButtonWidth, CardButtonHeight);
        }

        /// <summary>
        /// UI-G1: yeni kart yerleşiminin tüm parçaları kart ve içerik sınırları
        /// içinde mi (madalyon, gece rozeti, ad, çipler, tarih, Load/Delete)?
        /// </summary>
        public static bool CardPiecesFit()
        {
            Rect medallion = CardMedallionRect();
            Rect night = CardNightBadgeRect();
            Rect name = CardNameRect();
            Rect venue = CardVenueChipRect(240f);
            Rect date = CardDateRect();
            Rect load = CardButtonRect(false);
            Rect delete = CardButtonRect(true);
            return InsideCard(medallion) && InsideCard(night) && InsideCard(name)
                && InsideCard(venue) && InsideCard(date) && InsideCard(load) && InsideCard(delete)
                && name.xMin >= night.xMin
                && name.yMin <= night.yMin
                && date.yMin >= venue.yMax
                && name.xMax <= load.xMin - 8f
                && venue.xMax <= load.xMin - 8f
                && date.xMax <= load.xMin - 8f
                && medallion.yMax <= CardHeight - 8f;
        }

        private static bool InsideCard(Rect rect)
        {
            return rect.xMin >= 0f && rect.yMin >= 0f
                && rect.xMax <= CardContentWidth && rect.yMax <= CardHeight;
        }

        /// <summary>Kart alanı ilk kartın üstünü başlık bandının altına güvenli payla koyar.</summary>
        public static bool CardsClearHeader(float cardCount)
        {
            float firstCardTop = CardsTopGap;
            float titleBandBottom = HeaderBottom;
            float cardBlock = cardCount * CardHeight + Mathf.Max(0f, cardCount - 1f) * CardSpacing;
            float closeTop = CloseButtonTop;
            return firstCardTop - titleBandBottom >= 8f
                && firstCardTop + cardBlock <= closeTop - 8f
                && closeTop + CloseButtonHeight <= PanelHeight - 8f;
        }

        private void BuildCard(Transform parent, SaveSlotSummary summary)
        {
            var card = new GameObject("SlotCard" + summary.SlotId, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            var cardRect = card.GetComponent<RectTransform>();
            // BUG-R7-08: kart ust-gerdirilmis olmali; aksi halde LayoutGroup
            // kartlari merkez pivotundan dizip baslik seridinin ustune tasiyor.
            cardRect.anchorMin = new Vector2(0f, 1f);
            cardRect.anchorMax = new Vector2(1f, 1f);
            cardRect.pivot = new Vector2(0.5f, 1f);
            cardRect.sizeDelta = new Vector2(0f, CardHeight);
            var layout = card.AddComponent<LayoutElement>();
            layout.preferredHeight = CardHeight;
            layout.minHeight = CardHeight;
            layout.flexibleHeight = 0f;
            layout.flexibleWidth = 1f;

            SlotCardState state = StateFor(summary);
            bool empty = state == SlotCardState.Empty;
            bool autosave = state == SlotCardState.Autosave;
            bool damaged = state == SlotCardState.Damaged;
            bool justSaved = _saving && summary.Exists && summary.SlotId == _lastSavedSlotId;

            Color surface = justSaved ? AutosaveSurface : (autosave ? AutosaveSurface : (empty ? EmptySurface : CardBackgroundColor));
            var cardImage = card.GetComponent<Image>();
            UiGameCards.ApplyCard(cardImage, surface);
            Image frame = UiGameCards.Frame(card.transform, "HoverFrame",
                justSaved ? UiTheme.Gold400 : new Color(UiTheme.Gold400.r, UiTheme.Gold400.g, UiTheme.Gold400.b, 0f), 1.5f);
            UiGameCards.AddHover(card, cardImage, surface, CardHoverSurface, cardRect, frame,
                UiTheme.Gold400, 0f);

            if (empty || damaged)
            {
                Image dashed = UiGameCards.DashedFrame(card.transform, "EmptyFrame",
                    CardContentWidth, CardHeight, damaged ? UiTheme.Red600 : UiTheme.GoldBorder);
                dashed.transform.SetSiblingIndex(1);
            }

            if (autosave) CreateAutosaveRibbon(card.transform);

            Rect medallion = CardMedallionRect();
            GameIcon glyph = autosave ? GameIcon.Moon : (empty || damaged ? GameIcon.Lock : GameIcon.Building);
            RectTransform medallionContent;
            RectTransform medallionRoot = UiGameCards.Medallion(card.transform, "SlotMedallion",
                CardMedallionSize, UiGameCards.CardInset,
                autosave ? UiTheme.Gold400 : (empty ? UiTheme.GoldBorder : UiGameCards.RimCream),
                out medallionContent, glyph,
                autosave ? UiTheme.Gold400 : (empty ? UiTheme.GoldBorder : UiTheme.Cream100));
            UiGameCards.Place(medallionRoot, medallion.x, medallion.y,
                CardMedallionSize, CardMedallionSize);

            // Gece rozeti (altın çip).
            Rect nightRect = CardNightBadgeRect();
            RectTransform nightChip = UiGameCards.Chip(card.transform, "NightBadge", GameIcon.Moon,
                FormatNightBadge(summary), summary.Exists ? ChipTone.Gold : ChipTone.Muted, 16f,
                CardChipHeight, UiGameCards.MinSaveNightChip);
            UiGameCards.Place(nightChip, nightRect.x, nightRect.y, nightChip.sizeDelta.x, CardChipHeight);

            // Oyuncu adı (24 px) / "Empty slot".
            Rect nameRect = CardNameRect();
            TextMeshProUGUI title = UiGameCards.Label(card.transform, "CardTitleText", FormatCardTitle(summary),
                CardTitleFontSize, state == SlotCardState.Saved || autosave
                    ? CardTitleColor
                    : UiTheme.Light400, true);
            UiGameCards.Place(title.rectTransform, nameRect.x, nameRect.y, nameRect.width, nameRect.height);

            string slotTag = FormatSlotTagForCard(summary);
            if (!string.IsNullOrEmpty(slotTag))
            {
                RectTransform tag = UiGameCards.Chip(card.transform, "SlotTag", GameIcon.Tag, slotTag,
                    ChipTone.Navy, 16f, CardChipHeight, UiGameCards.MinSaveSlotChip);
                UiGameCards.PlaceRight(tag, CardContentWidth - CardTextRightLimit, CardNameTop + 4f,
                    tag.sizeDelta.x, CardChipHeight);
            }

            // Mekân çipi + kasa çipi (yeşil) aynı satırda.
            float cursor = nightRect.x;
            string venueText = FormatVenueChip(summary);
            if (!string.IsNullOrEmpty(venueText))
            {
                RectTransform venueChip = UiGameCards.Chip(card.transform, "VenueChip",
                    damaged ? GameIcon.Lock : GameIcon.Building, venueText,
                    damaged ? ChipTone.Red : (empty ? ChipTone.Muted : ChipTone.Cream), 16f, CardChipHeight,
                    empty ? UiGameCards.MinNightChip : UiGameCards.MinSaveVenueChip);
                // Aşırı uzun mekân adı kasa çipini/Load'u itmesin (kart içi üst sınır).
                float maxVenue = CardTextRightLimit - CardNightX - UiGameCards.MinSaveCashChip
                    - UiGameCards.ChipGap;
                float width = Mathf.Min(venueChip.sizeDelta.x, maxVenue);
                UiGameCards.Place(venueChip, cursor, CardChipTop, width, CardChipHeight);
                cursor += width + UiGameCards.ChipGap;
            }
            if (summary.Exists)
            {
                RectTransform cashChip = UiGameCards.Chip(card.transform, "CashChip", GameIcon.Coin,
                    FormatCashChip(summary.Cash), CashChipTone(summary.Cash), 16f, CardChipHeight,
                    UiGameCards.MinSaveCashChip);
                UiGameCards.Place(cashChip, cursor, CardChipTop, cashChip.sizeDelta.x, CardChipHeight);
                cursor += cashChip.sizeDelta.x + UiGameCards.ChipGap;
            }

            string dateLine = FormatDateLine(summary);
            if (dateLine.Length > 0)
            {
                Rect dateRect = CardDateRect();
                TextMeshProUGUI date = UiGameCards.Label(card.transform, "CardDateText", dateLine,
                    CardDateFontSize, DateColor);
                UiGameCards.Place(date.rectTransform, dateRect.x, dateRect.y, dateRect.width,
                    dateRect.height);
            }

            int slotId = summary.SlotId;
            Rect loadRect = CardButtonRect(false);
            if (_saving)
            {
                bool occupied = summary.FileExists || summary.Exists;
                Button save = AddFixedButton(card.transform, "SaveButton",
                    _armedSaveSlot == slotId ? "Confirm overwrite" : occupied ? "Overwrite" : "Save",
                    new Vector2(loadRect.x, loadRect.y),
                    new Vector2(CardButtonRect(true).xMax - loadRect.x, loadRect.height),
                    LoadButtonColor, LoadButtonTextColor, true, GameIcon.Check, UiTheme.Ink900);
                save.onClick.AddListener(delegate { SaveManual(slotId); });
                return;
            }
            Button loadButton = AddFixedButton(card.transform, "LoadButton", "Load",
                new Vector2(loadRect.x, loadRect.y), new Vector2(loadRect.width, loadRect.height),
                LoadButtonColor, LoadButtonTextColor, summary.Exists, GameIcon.Play, UiTheme.Ink900);
            loadButton.onClick.AddListener(delegate
            {
                AudioManager.Click();
                OnLoadClicked(slotId);
            });

            Rect deleteRect = CardButtonRect(true);
            bool canDelete = summary.Exists || summary.FileExists;
            Button deleteButton = AddFixedButton(card.transform, "DeleteButton",
                _armedDeleteSlot == slotId ? "Sure?" : "Delete",
                new Vector2(deleteRect.x, deleteRect.y), new Vector2(deleteRect.width, deleteRect.height),
                DeleteButtonColor, DeleteButtonTextColor, canDelete, GameIcon.Trash, UiTheme.Cream100);
            deleteButton.onClick.AddListener(delegate
            {
                AudioManager.Click();
                OnDeleteClicked(slotId);
            });
        }

        /// <summary>Autosave kartının sol üstünde altın kurdele.</summary>
        private static void CreateAutosaveRibbon(Transform card)
        {
            RectTransform ribbon = UiGameCards.Chip(card, "AutosaveRibbon", GameIcon.Moon, "AUTOSAVE",
                ChipTone.Gold, 16f, CardRibbonHeight, UiGameCards.MinRibbon);
            float ribbonWidth = Mathf.Max(UiGameCards.MinRibbon, ribbon.sizeDelta.x);
            UiGameCards.Place(ribbon, 14f, CardRibbonTop, ribbonWidth, CardRibbonHeight);
            UiGameCards.AddShadow(ribbon.GetComponent<Image>(), 0.35f, -2f);
        }

        private void OnLoadClicked(int slotId)
        {
            if (SlotPicked != null)
            {
                SlotPicked(slotId);
            }
            else
            {
                LoadSlot(slotId);
            }
        }

        /// <summary>Dinleyen yoksa (dogrudan panel kullanimi) yukler ve rotayi yapar.</summary>
        public bool LoadSlot(int slotId)
        {
            if (_session == null) _session = GameSession.Instance;
            if (_session == null) return false;
            if (!_session.TryLoadSlot(slotId)) return false;
            Close();
            RouteToLoadedGame(_session.State);
            return true;
        }

        private void SaveManual(int slotId)
        {
            AudioManager.Click();
            if (_session == null || _session.State == null || !SaveSlots.IsManual(slotId)
                || _session.State.CurrentPhase != NightPhase.Plan) return;

            if (_session.HasSlot(slotId) && _armedSaveSlot != slotId)
            {
                _armedSaveSlot = slotId;
                Refresh();
                return;
            }

            _armedSaveSlot = -1;
            bool saved = _session.SaveToSlot(slotId);
            if (saved) _lastSavedSlotId = slotId;
            UiLookup.SetText(UiLookup.FindText(transform, "TitleText"),
                saved ? "SAVED TO SLOT " + slotId : "SAVE FAILED · TRY AGAIN");
            Refresh();
        }

        private void OnDeleteClicked(int slotId)
        {
            if (_armedDeleteSlot != slotId)
            {
                _armedDeleteSlot = slotId;
                Refresh();
                if (_session != null) _session.ShowToast("Press Delete again to erase " + SaveSlots.DisplayName(slotId) + ".");
                return;
            }

            _armedDeleteSlot = -1;
            if (_session == null) _session = GameSession.Instance;
            if (_session != null)
            {
                _session.DeleteSlot(slotId);
                _session.ShowToast(SaveSlots.DisplayName(slotId)
                    + (_session.HasSlot(slotId) ? " could not be deleted." : " deleted."));
            }
            Refresh();
        }

        private void RouteToLoadedGame(GameState state)
        {
            // MainMenuController.RouteToLoadedGame ile ayni rota: panel
            // dinleyensiz kullanildiginda bile oyun dogru sahneye gider.
            if (state == null) { SceneFlow.LoadMainMenu(); return; }
            if (GameEndChecker.ShouldShowCareerSummary(state))
            {
                SceneFlow.LoadCareerSummary();
                return;
            }
            if (state.CurrentMode == NightMode.Street)
            {
                GameSession session = _session != null ? _session : GameSession.Instance;
                var balance = session != null && session.Catalog != null ? session.Catalog.Balance : null;
                if (!BuildCityMapService.IsUnlocked(state, balance)
                    || RelocationCalculator.FindActiveVenue(state) != null)
                {
                    SceneFlow.LoadStreet();
                }
                else if (state.Venues == null || state.Venues.Count == 0)
                {
                    SceneFlow.LoadCityMap();
                }
                else
                {
                    SceneFlow.LoadStreet();
                }
                return;
            }
            SceneFlow.LoadVenue();
        }

        private static Button AddFixedButton(Transform parent, string name, string label,
            Vector2 anchoredPosition, Vector2 sizeDelta, Color buttonColor, Color textColor,
            bool interactable, GameIcon icon, Color iconColor)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            UiGameCards.ApplyPill(image, buttonColor);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(anchoredPosition.x, -anchoredPosition.y);
            rect.sizeDelta = sizeDelta;
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.05f, 1.02f, 1f),
                pressedColor = new Color(0.88f, 0.86f, 0.82f, 1f),
                selectedColor = Color.white,
                disabledColor = DisabledButtonTint,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            button.interactable = interactable;
            UiGameCards.AddShadow(image);

            UiGameCards.IconImage(obj.transform, "Icon", icon, 18f,
                interactable ? iconColor : DisabledButtonLabelColor, 14f, (sizeDelta.y - 18f) * 0.5f);

            TextMeshProUGUI tmp = UiGameCards.Label(obj.transform, "Label", label ?? "", 20f,
                interactable ? textColor : DisabledButtonLabelColor, true, TextAlignmentOptions.Center);
            UiGameCards.Place(tmp.rectTransform, 30f, 2f, sizeDelta.x - 36f, sizeDelta.y - 4f);
            if (obj.GetComponent<UiButtonHover>() == null) obj.AddComponent<UiButtonHover>();
            return button;
        }
    }
}
