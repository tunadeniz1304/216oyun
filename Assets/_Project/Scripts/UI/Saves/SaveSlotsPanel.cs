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
    /// Kayit slotu secim paneli (W3/D-10): autosave + 3 manuel slotun
    /// kartlari (karakter adi, gece, mekan, kasa, tarih). Load secilen
    /// slotu SlotPicked ile bildirir (MainMenu sahne rotasini yapar);
    /// Delete iki tiklamali onay ister (ilki kol kurar, ikincisi siler),
    /// sonra kartlar tazelenir. Kartlar CardsRoot altina runtime'da kurulur.
    /// </summary>
    public class SaveSlotsPanel : MonoBehaviour
    {
        private GameSession _session;
        private Transform _cardsRoot;
        private int _armedDeleteSlot = -1;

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

        public void Open()
        {
            EnsureInitialized();
            if (_session == null) _session = GameSession.Instance;
            _armedDeleteSlot = -1;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            if (!gameObject.activeSelf) return;
            gameObject.SetActive(false);
            if (Closed != null) Closed();
        }

        public void Refresh()
        {
            if (_cardsRoot == null) _cardsRoot = UiLookup.FindChild(transform, "CardsRoot");
            if (_cardsRoot == null) return;
            UiLookup.ClearChildren(_cardsRoot);
            _armedDeleteSlot = -1;

            List<SaveSlotSummary> summaries = _session != null
                ? _session.GetSlotSummaries()
                : EmptySummaries();
            for (int i = 0; i < summaries.Count; i++)
            {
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
        public const float CardTextX = 24f;
        public const float CardTextWidth = 760f;
        // FIX-14 (VP9-23): hiyerarsi ad -> meta. Slot adi 24 px ustte, bilgi
        // satiri (gece/mekan/kasa/tarih) 16 px altta; dikey bosluklar dengeli
        // (ust 24, alt 24) ve Load/Delete hizasi (y=64, 44 px) degismedi.
        public const float CardTitleFontSize = 24f;
        public const float CardTitleMinFontSize = 17f;
        public const float CardMetaFontSize = 16f;
        public const float CardMetaMinFontSize = 16f;
        // Geriye uyumlu adlar (eski cagrilar/telemetri).
        public const float CardDetailFontSize = CardMetaFontSize;
        public const float CardDetailMinFontSize = CardMetaMinFontSize;
        public const float CardTitleTop = 24f;
        public const float CardTitleHeight = 38f;
        public const float CardMetaTop = 66f;
        public const float CardMetaHeight = 28f;
        public const float CardButtonX = 800f;
        public const float CardButtonSpacing = 12f;
        public const float CardButtonWidth = 170f;
        public const float CardButtonHeight = 44f;
        public const float CardDeleteButtonX = CardButtonX + CardButtonWidth + CardButtonSpacing; // 982
        public const float CardButtonTopY = 64f;

        public static readonly Color CardBackgroundColor = UiTheme.WithAlpha(UiTheme.Navy700, 0.96f);
        public static readonly Color CardTitleColor = UiTheme.Cream100;
        public static readonly Color CardDetailColor = UiTheme.ModalBodyText;
        public static readonly Color LoadButtonColor = UiTheme.Cream100;
        public static readonly Color LoadButtonTextColor = UiTheme.Ink900;
        public static readonly Color DeleteButtonColor = UiTheme.Red600;
        public static readonly Color DeleteButtonTextColor = UiTheme.Cream100;
        public static readonly Color DisabledButtonTint = new Color(0.55f, 0.58f, 0.62f, 0.38f);
        public static readonly Color DisabledButtonLabelColor = UiTheme.Hex("8C97A3");

        /// <summary>Slot adi (birincil baslik): kartin ustunde, tek gercek ad.</summary>
        public static Rect CardTitleRect()
        {
            return new Rect(CardTextX, CardTitleTop, CardTextWidth, CardTitleHeight);
        }

        /// <summary>Meta satiri (gece · mekan · kasa · tarih): adin ALTINDA.</summary>
        public static Rect CardMetaRect()
        {
            return new Rect(CardTextX, CardMetaTop, CardTextWidth, CardMetaHeight);
        }

        public static Rect CardButtonRect(bool delete)
        {
            return new Rect(delete ? CardDeleteButtonX : CardButtonX, CardButtonTopY,
                CardButtonWidth, CardButtonHeight);
        }

        /// <summary>
        /// FIX-14: kart basligi slot adi+oyuncu; meta satiri ayni bilgileri
        /// tekrar etmeden gece/mekan/kasa/tarihi tasir (bos/bozuk slotlar dahil).
        /// </summary>
        public static string SlotTitleText(string slotLabel, string playerName, bool exists)
        {
            string label = slotLabel ?? "";
            if (!exists) return label;
            string name = playerName ?? "";
            if (name.Length == 0) return label;
            return label + " — " + name;
        }

        /// <summary>
        /// Meta satiri: kasa HudTextFormatter.FormatCash ile binlik ayiricili
        /// yazilir; bos slot "Empty slot", bozuk dosya "Damaged save — ...".
        /// </summary>
        public static string SlotMetaText(bool exists, bool fileExists, int nightNumber, string venueName,
            int cash, string savedDateText)
        {
            if (exists)
            {
                return "Night " + nightNumber + "  •  " + (venueName ?? "")
                    + "  •  " + HudTextFormatter.FormatCash(cash)
                    + "  •  " + (savedDateText ?? "");
            }
            if (fileExists) return "Damaged save — the harbor could not read this one.";
            return "Empty slot";
        }

        /// <summary>
        /// FIX-14: kart icindeki metin/dugme bloklari kart genisligi icinde mi
        /// ve baslik meta satirinin gercekten ustunde mi?
        /// </summary>
        public static bool CardContentFits()
        {
            Rect title = CardTitleRect();
            Rect meta = CardMetaRect();
            Rect load = CardButtonRect(false);
            Rect delete = CardButtonRect(true);
            return CardTextX >= 0f
                && title.yMax <= meta.yMin - 2f
                && title.xMax <= load.xMin - 8f
                && meta.xMax <= load.xMin - 8f
                && title.yMin >= 16f
                && meta.yMax <= CardHeight - 16f
                && delete.xMax <= CardContentWidth - 24f
                && load.xMax <= delete.xMin
                && CardButtonTopY + CardButtonHeight <= CardHeight - 4f;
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
            card.GetComponent<Image>().color = CardBackgroundColor;
            var layout = card.AddComponent<LayoutElement>();
            layout.preferredHeight = CardHeight;
            layout.minHeight = CardHeight;
            layout.flexibleHeight = 0f;
            layout.flexibleWidth = 1f;

            int slotId = summary.SlotId;
            string titleText = SlotTitleText(summary.SlotLabel, summary.PlayerName, summary.Exists);
            string detailText = SlotMetaText(summary.Exists, summary.FileExists, summary.NightNumber,
                summary.VenueName, summary.Cash, summary.SavedDateText);

            // FIX-14: ad once (ustte), meta altta; eski ters sira kaldirildi.
            Rect titleRect = CardTitleRect();
            AddFixedText(card.transform, "TitleText", titleText, CardTitleFontSize, CardTitleMinFontSize, true,
                new Vector2(titleRect.x, titleRect.y), new Vector2(titleRect.width, titleRect.height), CardTitleColor);
            Rect metaRect = CardMetaRect();
            AddFixedText(card.transform, "DetailText", detailText, CardMetaFontSize, CardMetaMinFontSize, false,
                new Vector2(metaRect.x, metaRect.y), new Vector2(metaRect.width, metaRect.height), CardDetailColor);

            Rect loadRect = CardButtonRect(false);
            Button loadButton = AddFixedButton(card.transform, "LoadButton", "Load",
                new Vector2(loadRect.x, loadRect.y), new Vector2(loadRect.width, loadRect.height),
                LoadButtonColor, LoadButtonTextColor, summary.Exists);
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
                DeleteButtonColor, DeleteButtonTextColor, canDelete);
            deleteButton.onClick.AddListener(delegate
            {
                AudioManager.Click();
                OnDeleteClicked(slotId);
            });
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
                _session.ShowToast(SaveSlots.DisplayName(slotId) + " deleted.");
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

        private static void AddFixedText(Transform parent, string name, string text, float fontSize, float minFontSize,
            bool title, Vector2 anchoredPosition, Vector2 sizeDelta, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            // Top-left anchor/pivot: pozitif y yukari gider; satirlar kartin
            // ustunden asagi yerlessin diye y negatiflenir (BUG-R7-08).
            rect.anchoredPosition = new Vector2(anchoredPosition.x, -anchoredPosition.y);
            rect.sizeDelta = sizeDelta;
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Left;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = minFontSize;
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = color;
            if (title) UiFontRegistry.ApplyTitle(tmp);
            else UiFontRegistry.ApplyBody(tmp);
        }

        private static Sprite _roundedButtonSprite;

        /// <summary>
        /// R8: krem/kirmizi dugmeler icin 9-slice yuvarlatilmis cerceve sprite'i
        /// (runtime uretilir; harici sprite referansi gerektirmez).
        /// </summary>
        private static Sprite RoundedButtonSprite()
        {
            if (_roundedButtonSprite != null) return _roundedButtonSprite;
            const int size = 48;
            const float radius = 18f;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "save_slot_button_rounded";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius)));
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            float border = radius + 2f;
            _roundedButtonSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(border, border, border, border));
            _roundedButtonSprite.name = "save_slot_button_rounded";
            _roundedButtonSprite.hideFlags = HideFlags.HideAndDontSave;
            return _roundedButtonSprite;
        }

        private static Button AddFixedButton(Transform parent, string name, string label,
            Vector2 anchoredPosition, Vector2 sizeDelta, Color buttonColor, Color textColor, bool interactable)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            Sprite rounded = RoundedButtonSprite();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.color = buttonColor;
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
            var shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.30f);
            shadow.effectDistance = new Vector2(0f, -2f);
            shadow.useGraphicAlpha = true;

            var labelObj = new GameObject("Label", typeof(RectTransform));
            labelObj.transform.SetParent(obj.transform, false);
            UiLookup.Stretch(labelObj.GetComponent<RectTransform>());
            var tmp = labelObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label ?? "";
            tmp.fontSize = 22f;
            tmp.fontSizeMax = 22f;
            tmp.fontSizeMin = 16f;
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.color = interactable ? textColor : DisabledButtonLabelColor;
            UiFontRegistry.ApplyBody(tmp);
            return button;
        }
    }
}
