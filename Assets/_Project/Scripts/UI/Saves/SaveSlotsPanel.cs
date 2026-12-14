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
        public const float CardTitleFontSize = 28f;
        public const float CardTitleMinFontSize = 20f;
        public const float CardDetailFontSize = 22f;
        public const float CardDetailMinFontSize = 16f;
        public const float CardButtonX = 800f;
        public const float CardButtonSpacing = 12f;
        public const float CardButtonWidth = 170f;
        public const float CardButtonHeight = 44f;
        public const float CardDeleteButtonX = CardButtonX + CardButtonWidth + CardButtonSpacing; // 982
        public const float CardButtonTopY = 64f;

        public static readonly Color CardBackgroundColor = UiTheme.WithAlpha(UiTheme.Navy700, 0.96f);
        public static readonly Color CardTitleColor = UiTheme.Cream100;
        public static readonly Color CardDetailColor = UiTheme.Cream100;
        public static readonly Color LoadButtonColor = UiTheme.Cream100;
        public static readonly Color LoadButtonTextColor = UiTheme.Ink900;
        public static readonly Color DeleteButtonColor = UiTheme.Red600;
        public static readonly Color DeleteButtonTextColor = UiTheme.Cream100;
        public static readonly Color DisabledButtonTint = new Color(0.55f, 0.58f, 0.62f, 0.38f);
        public static readonly Color DisabledButtonLabelColor = UiTheme.Hex("8C97A3");

        public static Rect CardButtonRect(bool delete)
        {
            return new Rect(delete ? CardDeleteButtonX : CardButtonX, CardButtonTopY,
                CardButtonWidth, CardButtonHeight);
        }

        /// <summary>R8: kart icindeki metin/dugme bloklari kart genisligi icinde mi?</summary>
        public static bool CardContentFits()
        {
            Rect load = CardButtonRect(false);
            Rect delete = CardButtonRect(true);
            return CardTextX >= 0f
                && CardTextX + CardTextWidth <= load.xMin - 8f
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
            string titleText = summary.Exists
                ? summary.SlotLabel + " — " + summary.PlayerName
                : summary.SlotLabel;
            string detailText;
            if (summary.Exists)
            {
                detailText = "Night " + summary.NightNumber + "  •  " + summary.VenueName
                    + "  •  $" + summary.Cash + "  •  " + summary.SavedDateText;
            }
            else if (summary.FileExists)
            {
                detailText = "Damaged save — the harbor could not read this one.";
            }
            else
            {
                detailText = "Empty slot";
            }

            AddFixedText(card.transform, "TitleText", titleText, CardTitleFontSize, CardTitleMinFontSize, true,
                new Vector2(CardTextX, 66f), new Vector2(CardTextWidth, 40f), CardTitleColor);
            AddFixedText(card.transform, "DetailText", detailText, CardDetailFontSize, CardDetailMinFontSize, false,
                new Vector2(CardTextX, 24f), new Vector2(CardTextWidth, 34f), CardDetailColor);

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
