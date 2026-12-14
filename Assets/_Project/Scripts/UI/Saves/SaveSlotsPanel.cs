using System;
using System.Collections.Generic;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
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
        public const float HeaderBottom = 74f;
        public const float CardHeight = 118f;
        public const float CardSpacing = 12f;
        public const float CardsTopGap = 120f;
        public const float CardsBottomGap = 72f;
        public const float CloseButtonTop = 640f;
        public const float CloseButtonHeight = 56f;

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
            card.GetComponent<Image>().color = new Color(0.17f, 0.22f, 0.29f, 0.96f);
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

            AddFixedText(card.transform, "TitleText", titleText, 28f, true, new Vector2(24f, 66f), new Vector2(760f, 40f));
            AddFixedText(card.transform, "DetailText", detailText, 22f, false, new Vector2(24f, 24f), new Vector2(760f, 34f));

            Button loadButton = AddFixedButton(card.transform, "LoadButton", "Load", new Vector2(800f, 64f), new Vector2(170f, 44f));
            loadButton.interactable = summary.Exists;
            loadButton.onClick.AddListener(delegate
            {
                AudioManager.Click();
                OnLoadClicked(slotId);
            });

            Button deleteButton = AddFixedButton(card.transform, "DeleteButton",
                _armedDeleteSlot == slotId ? "Sure?" : "Delete", new Vector2(982f, 64f), new Vector2(170f, 44f));
            deleteButton.interactable = summary.Exists || summary.FileExists;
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

        private static void AddFixedText(Transform parent, string name, string text, float fontSize, bool title,
            Vector2 anchoredPosition, Vector2 sizeDelta)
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
            tmp.fontSizeMin = 16f;
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = new Color(0.95f, 0.92f, 0.82f, 1f);
            if (title) UiFontRegistry.ApplyTitle(tmp);
            else UiFontRegistry.ApplyBody(tmp);
        }

        private static Button AddFixedButton(Transform parent, string name, string label,
            Vector2 anchoredPosition, Vector2 sizeDelta)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            obj.GetComponent<Image>().color = new Color(0.32f, 0.24f, 0.10f, 1f);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(anchoredPosition.x, -anchoredPosition.y);
            rect.sizeDelta = sizeDelta;
            var button = obj.GetComponent<Button>();
            button.targetGraphic = obj.GetComponent<Image>();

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
            tmp.color = new Color(0.95f, 0.92f, 0.82f, 1f);
            UiFontRegistry.ApplyBody(tmp);
            return button;
        }
    }
}
