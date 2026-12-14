using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// Şehir haritası ekranı (UX-E / H-18, D-13; RP-4 diorama düzeni):
    /// sol-orta 16:9 map_city_overview dioraması üzerinde renkli yüzen
    /// pinler + krem etiket kapsülleri + YOU balonu; sağda CITY LEADERBOARD
    /// ve CITY MILESTONES kartları; sol üstte CITY OVERVIEW başlığı, sol
    /// altta MAP ZOOM / mahalle kapsülü; sağ altta RETURN TO CASINO + WORLD
    /// STATS. Seçili pin için krem detay kartı + Buy/Relocate ve W2c taşınma
    /// onay penceresi korunur. Yeni nesneler yoksa (eski prefab) VenuesRoot
    /// liste davranışına düşer.
    /// </summary>
    public class CityMapPanel : MonoBehaviour
    {
        // Harita kökü ölçüsü (SceneBuilder.CityMap ile aynı 16:9 oran).
        public const float MapWidth = 1380f;
        public const float MapHeight = 776f;
        private const int LeaderboardRowCount = 5;
        private const int MilestoneRowCount = 3;
        private const float MilestoneBarWidth = 236f;
        private const float LeaderboardBarWidth = 354f;
        // SceneBuilder.CityMap detay karti: global (44, 636) 520x268; harita koku (24, 152).
        private const float DetailCardOverlayX = 20f;
        private const float DetailCardOverlayY = 484f;
        private const float DetailCardOverlayWidth = 520f;
        private const float DetailCardOverlayHeight = 268f;

        [SerializeField] private Sprite pinCasinoSprite;
        [SerializeField] private Sprite pinClubSprite;
        [SerializeField] private Sprite pinDiceSprite;
        [SerializeField] private Sprite pinBreezeSprite;
        [SerializeField] private Sprite pinYouSprite;
        [SerializeField] private Sprite pinLabelSprite;

        private GameSession _session;
        private CityMapController _controller;
        private MilestoneManager _milestoneManager;

        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _summaryText;
        private Transform _venuesRoot;
        private Transform _pinsRoot;
        private bool _isMapLayout;
        private TextMeshProUGUI _detailTitleText;
        private TextMeshProUGUI _detailBodyText;
        private TextMeshProUGUI _detailLockText;
        private Button _buyButton;
        private TextMeshProUGUI _buyLabel;

        private readonly Button[] _neighborhoodButtons = new Button[3];
        private readonly Image[] _neighborhoodImages = new Image[3];
        private readonly LeaderboardRowView[] _leaderboardRows = new LeaderboardRowView[LeaderboardRowCount];
        private readonly MilestoneRowView[] _milestoneRows = new MilestoneRowView[MilestoneRowCount];
        private TextMeshProUGUI _leaderboardFooterText;

        // Taşınma onay penceresi (W2c): haritadan 2./3. basamak seçiminde açılır.
        private GameObject _confirmRoot;
        private TextMeshProUGUI _confirmTitleText;
        private TextMeshProUGUI _confirmBodyText;
        private Button _confirmButton;
        private Button _itemsModeButton;
        private TextMeshProUGUI _itemsModeLabel;
        private Button _oldVenueButton;
        private TextMeshProUGUI _oldVenueLabel;
        private CityMapPin _pendingPin;
        private RelocationOptions _pendingOptions = new RelocationOptions();
        private bool _confirmOpen;

        private class LeaderboardRowView
        {
            public GameObject Root;
            public Image Border;
            public Image Background;
            public TextMeshProUGUI RankText;
            public TextMeshProUGUI NameText;
            public TextMeshProUGUI WeeklyText;
            public TextMeshProUGUI MetaText;
            public Image ProgressFill;
        }

        private class MilestoneRowView
        {
            public GameObject Root;
            public TextMeshProUGUI TickText;
            public TextMeshProUGUI NameText;
            public TextMeshProUGUI DescriptionText;
            public TextMeshProUGUI RewardText;
            public TextMeshProUGUI BadgeText;
            public Image BadgeBackground;
            public Image ProgressFill;
        }

        public string LastFailureReason { get; private set; }

        public void Bind(GameSession session, CityMapController controller)
        {
            _session = session;
            _controller = controller;
            if (_controller != null)
            {
                _controller.VenueSelected -= OnVenueSelected;
                _controller.VenueSelected += OnVenueSelected;
            }
            Refresh();
        }

        private void Awake()
        {
            _titleText = UiLookup.FindText(transform, "TitleText");
            _summaryText = UiLookup.FindText(transform, "SummaryText");
            _venuesRoot = UiLookup.FindChild(transform, "VenuesRoot");
            _pinsRoot = UiLookup.FindChild(transform, "PinsRoot");
            _isMapLayout = _pinsRoot != null;
            if (_pinsRoot == null) _pinsRoot = _venuesRoot;
            _detailTitleText = UiLookup.FindText(transform, "DetailTitleText");
            _detailBodyText = UiLookup.FindText(transform, "DetailBodyText");
            _detailLockText = UiLookup.FindText(transform, "DetailLockText");
            _buyButton = UiLookup.FindButton(transform, "BuyButton", OnBuyClicked);
            _buyLabel = UiLookup.FindText(transform, "BuyButton/Label");

            _neighborhoodButtons[0] = UiLookup.FindButton(transform, "NeighborhoodHarborButton",
                delegate { AudioManager.Click(); SelectNeighborhood(Neighborhood.Harbor); });
            _neighborhoodButtons[1] = UiLookup.FindButton(transform, "NeighborhoodMarketButton",
                delegate { AudioManager.Click(); SelectNeighborhood(Neighborhood.Market); });
            _neighborhoodButtons[2] = UiLookup.FindButton(transform, "NeighborhoodSeasideButton",
                delegate { AudioManager.Click(); SelectNeighborhood(Neighborhood.Seaside); });
            for (int i = 0; i < _neighborhoodButtons.Length; i++)
            {
                _neighborhoodImages[i] = _neighborhoodButtons[i] != null ? _neighborhoodButtons[i].GetComponent<Image>() : null;
            }

            UiLookup.FindButton(transform, "LeaveButton", delegate
            {
                AudioManager.Click();
                LeaveMap();
            });
            UiLookup.FindButton(transform, "RankingsButton", delegate
            {
                AudioManager.Click();
                ShowRankings();
            });

            ResolveDioramaRefs();
            UiFontRegistry.ApplyBody(_titleText);
            if (_titleText != null) _titleText.fontStyle = FontStyles.Bold;

            _confirmRoot = UiLookup.FindObject(transform, "RelocationConfirmPanel");
            _confirmTitleText = UiLookup.FindText(transform, "RelocationConfirmPanel/TitleText");
            _confirmBodyText = UiLookup.FindText(transform, "RelocationConfirmPanel/BodyText");
            _confirmButton = UiLookup.FindButton(transform, "RelocationConfirmPanel/ConfirmButton", delegate
            {
                AudioManager.Click();
                ConfirmRelocation();
            });
            UiLookup.FindButton(transform, "RelocationConfirmPanel/CancelButton", delegate
            {
                AudioManager.Click();
                CloseConfirmation();
            });
            _itemsModeButton = UiLookup.FindButton(transform, "RelocationConfirmPanel/ItemsModeButton", delegate
            {
                AudioManager.Click();
                ToggleItemsMode();
            });
            _itemsModeLabel = UiLookup.FindText(transform, "RelocationConfirmPanel/ItemsModeButton/Label");
            _oldVenueButton = UiLookup.FindButton(transform, "RelocationConfirmPanel/OldVenueButton", delegate
            {
                AudioManager.Click();
                ToggleOldVenueDisposition();
            });
            _oldVenueLabel = UiLookup.FindText(transform, "RelocationConfirmPanel/OldVenueButton/Label");
            if (_session == null) _session = GameSession.Instance;
            HideConflictingHudCards();
        }

        private void ResolveDioramaRefs()
        {
            for (int i = 0; i < LeaderboardRowCount; i++)
            {
                string rowPath = "CityLeaderboardCard/LeaderboardRows/LeaderboardRow" + (i + 1);
                LeaderboardRowView view = new LeaderboardRowView();
                Transform root = UiLookup.FindChild(transform, rowPath);
                if (root == null) continue;
                view.Root = root.gameObject;
                view.Border = UiLookup.FindImage(root, "RowBorder");
                view.Background = UiLookup.FindImage(root, "RowFill");
                view.RankText = UiLookup.FindText(root, "RankText");
                view.NameText = UiLookup.FindText(root, "NameText");
                view.WeeklyText = UiLookup.FindText(root, "WeeklyText");
                view.MetaText = UiLookup.FindText(root, "MetaText");
                view.ProgressFill = UiLookup.FindImage(root, "ProgressBg/ProgressFill");
                if (view.Background == null) view.Background = root.GetComponent<Image>();
                _leaderboardRows[i] = view;
            }
            _leaderboardFooterText = UiLookup.FindText(transform, "LeaderboardFooterText");

            for (int i = 0; i < MilestoneRowCount; i++)
            {
                string rowPath = "CityMilestonesCard/MilestonesRoot/MilestoneRow" + (i + 1);
                MilestoneRowView view = new MilestoneRowView();
                Transform root = UiLookup.FindChild(transform, rowPath);
                if (root == null) continue;
                view.Root = root.gameObject;
                view.TickText = UiLookup.FindText(root, "TickText");
                view.NameText = UiLookup.FindText(root, "NameText");
                view.DescriptionText = UiLookup.FindText(root, "DescText");
                view.RewardText = UiLookup.FindText(root, "RewardText");
                view.BadgeText = UiLookup.FindText(root, "BadgeBg/BadgeText");
                view.BadgeBackground = UiLookup.FindImage(root, "BadgeBg");
                view.ProgressFill = UiLookup.FindImage(root, "ProgressBg/ProgressFill");
                _milestoneRows[i] = view;
            }
        }

        // R-04 referansında şehir haritasında OBJECTIVES/MILESTONES krem kartı
        // ve eski GoalsPanel yoktur; başlık ve harita sol üstü kapsül/rozetlerin
        // altında temiz kalır.
        private void HideConflictingHudCards()
        {
            Transform parent = transform.parent;
            if (parent == null) return;
            Transform hud = parent.Find("HudPanel");
            if (hud == null) return;
            HideChildIfPresent(hud, "GoalsPanel");
            HideChildIfPresent(hud, "ObjectivesCard");
            // R-04 sehr haritasi ekraninda alt arac cubugu / hiz kapsulu yoktur;
            // RP-2 HUD'u bunlari baska adlarla eklerse sol alt MAP ZOOM kapsulu
            // ve sag alt aksiyon cubuguyla cakismasin.
            HideChildIfPresent(hud, "BottomToolbar");
            // RP-2 HUD hiz kapsulu "SpeedControls" adli; eski prefab adi "SpeedBar" yedek tutulur.
            HideChildIfPresent(hud, "SpeedControls");
            HideChildIfPresent(hud, "SpeedBar");
        }

        private static void HideChildIfPresent(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return;
            Transform child = UiLookup.FindChild(root, name);
            if (child != null && child.gameObject.activeSelf) child.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            HideConflictingHudCards();
            Refresh();
        }

        private void OnDisable()
        {
            if (_controller != null) _controller.VenueSelected -= OnVenueSelected;
        }

        private CityMapController EnsureController()
        {
            if (_controller == null)
                _controller = FindAnyObjectByType<CityMapController>(FindObjectsInactive.Include);
            if (_controller != null)
            {
                // OnDisable aboneligi kaldirmis olabilir; -/+ ile her zaman tek abonelik.
                _controller.VenueSelected -= OnVenueSelected;
                _controller.VenueSelected += OnVenueSelected;
            }
            return _controller;
        }

        private MilestoneManager EnsureMilestoneManager()
        {
            if (_milestoneManager == null)
                _milestoneManager = FindAnyObjectByType<MilestoneManager>(FindObjectsInactive.Include);
            return _milestoneManager;
        }

        public void Refresh()
        {
            if (EnsureController() == null)
            {
                UiLookup.SetText(_summaryText, AppendFirstVenuePackageLine("City map is unavailable."));
                RefreshDetail();
                RefreshLeaderboard();
                RefreshMilestones();
                return;
            }
            _controller.Refresh();
            UiLookup.SetText(_summaryText, AppendFirstVenuePackageLine(_controller.SummaryText ?? ""));
            RefreshPins();
            RefreshDetail();
            RefreshLeaderboard();
            RefreshMilestones();
        }

        // ------------------------------------------------------------------
        // Harita pinleri (diorama)
        // ------------------------------------------------------------------

        private void RefreshPins()
        {
            if (_pinsRoot == null) return;
            UiLookup.ClearChildren(_pinsRoot);
            var pins = _controller != null ? _controller.Pins : null;
            if (pins == null) return;

            if (pins.Count > 0 && _isMapLayout)
            {
                // Detay karti haritanin sol-alt kosesini kaplar; pin/etiketler altinda kalmasin.
                List<CityMapPinRect> avoidRects = new List<CityMapPinRect>();
                avoidRects.Add(new CityMapPinRect
                {
                    X = DetailCardOverlayX,
                    Y = DetailCardOverlayY,
                    Width = DetailCardOverlayWidth,
                    Height = DetailCardOverlayHeight
                });
                IReadOnlyList<CityMapPinMarker> placements = CityMapPinLayout.Compute(
                    pins, MapWidth, MapHeight, CityMapPinLayout.DefaultPinWidth,
                    CityMapPinLayout.DefaultPinHeight, CityMapPinLayout.DefaultLabelHeight, avoidRects);
                int youIndex = FindYouPinIndex(pins);
                GameState state = _session != null ? _session.State : null;
                IContentCatalog catalog = _session != null ? _session.Catalog : null;
                int playerRank = RivalSimulator.CalculateLivePlayerRank(state, catalog);
                if (playerRank <= 0) playerRank = 1;
                for (int i = 0; i < pins.Count; i++)
                {
                    CityMapPin pin = pins[i];
                    if (pin == null) continue;
                    CityMapPinMarker marker = i < placements.Count ? placements[i] : new CityMapPinMarker
                    {
                        PinCenterX = pin.NormalizedX * MapWidth,
                        PinCenterY = (1f - pin.NormalizedY) * MapHeight - CityMapPinLayout.DefaultPinHeight * 0.5f,
                        LabelCenterX = pin.NormalizedX * MapWidth,
                        LabelCenterY = (1f - pin.NormalizedY) * MapHeight + 20f,
                        LabelWidth = 160f,
                        LabelHeight = CityMapPinLayout.DefaultLabelHeight
                    };
                    CreatePinButton(pin, marker, i, i == youIndex, playerRank);
                }
            }
            else if (!_isMapLayout)
            {
                for (int i = 0; i < pins.Count; i++)
                {
                    CityMapPin pin = pins[i];
                    if (pin == null) continue;
                    CityMapPin captured = pin;
                    string label = PinListLabel(pin);
                    UiLookup.CreateListButton(_pinsRoot, label, delegate
                    {
                        AudioManager.Click();
                        OnPinClicked(captured);
                    }, null);
                }
            }

            if (pins.Count == 0)
            {
                UiLookup.SetText(_summaryText,
                    AppendFirstVenuePackageLine("No venue available right now."));
            }
        }

        private int FindYouPinIndex(IReadOnlyList<CityMapPin> pins)
        {
            if (pins == null || pins.Count == 0) return -1;
            for (int i = 0; i < pins.Count; i++)
                if (pins[i] != null && pins[i].Kind == CityMapPinKind.Owned) return i;
            Neighborhood current = _session != null && _session.State != null
                ? _session.State.CurrentNeighborhood : Neighborhood.Harbor;
            for (int i = 0; i < pins.Count; i++)
                if (pins[i] != null && pins[i].Kind == CityMapPinKind.ForSale && pins[i].Neighborhood == current) return i;
            for (int i = 0; i < pins.Count; i++)
                if (pins[i] != null && pins[i].Kind == CityMapPinKind.ForSale) return i;
            return 0;
        }

        private void CreatePinButton(CityMapPin pin, CityMapPinMarker marker, int index, bool isYou, int playerRank)
        {
            bool selected = _controller != null && ReferenceEquals(_controller.SelectedPin, pin);
            bool locked = pin.Kind == CityMapPinKind.LockedTier
                || (pin.Kind == CityMapPinKind.ForSale && !pin.CanBuy);

            GameObject root = new GameObject("Pin_" + index, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(_pinsRoot, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(marker.PinCenterX, -marker.PinCenterY);
            rect.sizeDelta = new Vector2(CityMapPinLayout.DefaultPinWidth, CityMapPinLayout.DefaultPinHeight);

            Image pinImage = root.GetComponent<Image>();
            pinImage.sprite = PinSpriteFor(pin);
            pinImage.preserveAspect = true;
            pinImage.raycastTarget = true;
            if (pinImage.sprite != null)
            {
                pinImage.color = locked ? WithAlpha(Color.Lerp(Color.white, Color.gray, 0.72f), 0.72f) : Color.white;
            }
            else
            {
                pinImage.color = locked
                    ? WithAlpha(Color.Lerp(UiTheme.AccentGold, Color.gray, 0.7f), 0.72f)
                    : PinFallbackColor(pin);
            }
            if (selected) root.transform.localScale = new Vector3(1.07f, 1.07f, 1f);

            Button button = root.GetComponent<Button>();
            button.targetGraphic = pinImage;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = UiTheme.ButtonHighlightedColor,
                pressedColor = UiTheme.ButtonPressedColor,
                selectedColor = UiTheme.ButtonSelectedColor,
                disabledColor = UiTheme.ButtonDisabledColor,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            root.AddComponent<UiButtonHover>();
            CityMapPin captured = pin;
            button.onClick.AddListener(delegate
            {
                AudioManager.Click();
                OnPinClicked(captured);
            });

            if (selected)
            {
                // Secili pinin arkasina altin halka/parıltı: pinin altinda cizilsin diye kardes olarak once eklenir.
                GameObject glowObj = new GameObject("SelectedGlow", typeof(RectTransform), typeof(Image));
                glowObj.transform.SetParent(_pinsRoot, false);
                glowObj.transform.SetSiblingIndex(root.transform.GetSiblingIndex());
                RectTransform glowRect = glowObj.GetComponent<RectTransform>();
                glowRect.anchorMin = new Vector2(0f, 1f);
                glowRect.anchorMax = new Vector2(0f, 1f);
                glowRect.pivot = new Vector2(0.5f, 0.5f);
                glowRect.anchoredPosition = new Vector2(marker.PinCenterX, -marker.PinCenterY);
                glowRect.sizeDelta = new Vector2(88f, 88f);
                Image glow = glowObj.GetComponent<Image>();
                glow.sprite = pinLabelSprite;
                glow.type = pinLabelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                glow.color = WithAlpha(UiTheme.AccentGold, 0.55f);
                glow.raycastTarget = false;
            }

            // Krem etiket kapsülü (çakışma önleme yerleşiminden gelen konum).
            GameObject labelObj = new GameObject("LabelBubble", typeof(RectTransform), typeof(Image));
            labelObj.transform.SetParent(root.transform, false);
            RectTransform labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0.5f, 0.5f);
            labelRect.anchorMax = new Vector2(0.5f, 0.5f);
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.anchoredPosition = new Vector2(
                marker.LabelCenterX - marker.PinCenterX,
                -(marker.LabelCenterY - marker.PinCenterY));
            labelRect.sizeDelta = new Vector2(marker.LabelWidth, marker.LabelHeight);
            Image labelImage = labelObj.GetComponent<Image>();
            labelImage.sprite = pinLabelSprite;
            labelImage.type = pinLabelSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            labelImage.color = pinLabelSprite != null
                ? (selected ? UiTheme.AccentGold : Color.white)
                : (selected ? UiTheme.AccentGold : UiTheme.PanelColor);
            labelImage.raycastTarget = false;

            GameObject labelTextObj = new GameObject("LabelText", typeof(RectTransform));
            labelTextObj.transform.SetParent(labelObj.transform, false);
            RectTransform textRect = labelTextObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 0f);
            textRect.offsetMax = new Vector2(-8f, 0f);
            TextMeshProUGUI labelText = labelTextObj.AddComponent<TextMeshProUGUI>();
            labelText.text = CityMapPinCatalog.GetPinLabelEn(pin);
            labelText.fontSize = 18f;
            labelText.fontSizeMax = 18f;
            labelText.fontSizeMin = 11f;
            labelText.enableAutoSizing = true;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.overflowMode = TextOverflowModes.Ellipsis;
            labelText.alignment = TextAlignmentOptions.Center;
            labelText.fontStyle = FontStyles.Bold;
            labelText.color = selected ? UiTheme.ButtonTextColor : UiTheme.TextColor;
            labelText.raycastTarget = false;
            UiFontRegistry.ApplyBody(labelText);

            if (isYou)
            {
                CreateYouBubble(root.transform, playerRank);
            }
        }

        private void CreateYouBubble(Transform pinRoot, int playerRank)
        {
            GameObject bubble = new GameObject("YouBubble", typeof(RectTransform), typeof(Image));
            bubble.transform.SetParent(pinRoot, false);
            RectTransform rect = bubble.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, CityMapPinLayout.DefaultPinHeight * 0.5f + 22f);
            rect.sizeDelta = new Vector2(112f, 36f);
            Image image = bubble.GetComponent<Image>();
            image.sprite = pinYouSprite;
            image.type = pinYouSprite != null ? Image.Type.Simple : Image.Type.Simple;
            image.color = pinYouSprite != null ? Color.white : UiTheme.AccentGold;
            image.raycastTarget = false;

            GameObject textObj = new GameObject("YouText", typeof(RectTransform));
            textObj.transform.SetParent(bubble.transform, false);
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(6f, 3f);
            textRect.offsetMax = new Vector2(-6f, -7f);
            TextMeshProUGUI text = textObj.AddComponent<TextMeshProUGUI>();
            text.text = "YOU (#" + playerRank + ")";
            text.fontSize = 14f;
            text.fontSizeMax = 14f;
            text.fontSizeMin = 10f;
            text.enableAutoSizing = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.alignment = TextAlignmentOptions.Center;
            text.fontStyle = FontStyles.Bold;
            text.color = UiTheme.ButtonTextColor;
            text.raycastTarget = false;
            UiFontRegistry.ApplyBody(text);
        }

        private Sprite PinSpriteFor(CityMapPin pin)
        {
            if (pin == null) return pinCasinoSprite;
            if (pin.Kind == CityMapPinKind.Owned) return pinCasinoSprite;
            if (pin.Kind == CityMapPinKind.Rival)
            {
                string rivalId = pin.Rival != null ? pin.Rival.RivalId : "";
                if (rivalId == RivalDefaults.GoldenPalaceId) return pinCasinoSprite;
                if (rivalId == RivalDefaults.VelvetClubId) return pinClubSprite;
                if (rivalId == RivalDefaults.HarborCoffeeId) return pinBreezeSprite;
            }
            switch (pin.Neighborhood)
            {
                case Neighborhood.Market: return pinClubSprite;
                case Neighborhood.Seaside: return pinBreezeSprite;
                default: return pinDiceSprite;
            }
        }

        private static Color PinFallbackColor(CityMapPin pin)
        {
            if (pin == null) return UiTheme.AccentGold;
            if (pin.Kind == CityMapPinKind.Owned) return UiTheme.AccentGold;
            if (pin.Kind == CityMapPinKind.Rival) return UiTheme.DangerColor;
            switch (pin.Neighborhood)
            {
                case Neighborhood.Market: return UiTheme.DangerColor;
                case Neighborhood.Seaside: return UiTheme.DimTextColor;
                default: return UiTheme.AccentNeon;
            }
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        // H-02 (UX-A): $500 haritayı açar ama ilk mekân paketi (mekân + ilk masa)
        // ayrıca yazılıdır. Mekân zaten varsa satır gizlenir (taşınma bağlamı).
        // UX-E görsel harita paneliyle aynı özet alanında ikinci satırdır.
        private string AppendFirstVenuePackageLine(string summary)
        {
            string result = summary ?? "";
            string line = FormatFirstVenuePackageLine(
                _session != null ? _session.State : null,
                _session != null ? _session.Catalog : null);
            if (!string.IsNullOrEmpty(line))
                result = string.IsNullOrEmpty(result) ? line : result + "\n" + line;
            // D-14: son haftalık sıra harita özetinde de görünür (tablo Rankings düğmesinde).
            string rankLine = FormatRankSummaryLine(_session != null ? _session.State : null);
            if (!string.IsNullOrEmpty(rankLine))
                result = string.IsNullOrEmpty(result) ? rankLine : result + "\n" + rankLine;
            return result;
        }

        public static string FormatRankSummaryLine(GameState state)
        {
            if (state == null || state.LatestRankSnapshot == null || state.LatestRankSnapshot.Entries == null
                || state.LatestRankSnapshot.Entries.Count == 0) return "";
            int rank = RivalSimulator.GetSnapshotPlayerRank(state);
            if (rank <= 0) return "";
            return "City rank #" + rank + " · weekly table night " + state.LatestRankSnapshot.NightNumber;
        }

        public static string FormatFirstVenuePackageLine(GameState state, IContentCatalog catalog)
        {
            if (state == null || GoalProgress.HasOwnedVenue(state)) return "";
            int cash = state.Resources != null ? state.Resources.Cash : 0;
            return GoalProgress.FormatFirstVenuePackage(cash,
                GoalProgress.GetFirstVenuePriceCash(catalog),
                GoalProgress.GetFirstTablePriceCash(catalog));
        }

        private static string PinListLabel(CityMapPin pin)
        {
            string label = pin.TitleEn + " · " + CityMapPinCatalog.FormatCash(pin.Price);
            if (!string.IsNullOrEmpty(pin.LockReasonEn)) label += " — " + pin.LockReasonEn;
            return label;
        }

        private void OnPinClicked(CityMapPin pin)
        {
            if (EnsureController() == null || pin == null) return;
            CloseConfirmation();
            _controller.SelectPin(pin);
            if (!_isMapLayout && _buyButton == null && pin.CanBuy)
            {
                // Eski prefabda detay karti yok: liste davranisi korunur.
                BuySelectedPin();
                return;
            }
            RefreshPins();
            RefreshDetail();
        }

        private void SelectNeighborhood(Neighborhood neighborhood)
        {
            if (EnsureController() == null) return;
            CityMapPin chosen = null;
            CityMapPinKind[] preference =
            {
                CityMapPinKind.ForSale, CityMapPinKind.Owned,
                CityMapPinKind.LockedTier, CityMapPinKind.Rival
            };
            var pins = _controller.Pins;
            if (pins != null)
            {
                for (int p = 0; p < preference.Length && chosen == null; p++)
                {
                    for (int i = 0; i < pins.Count; i++)
                    {
                        if (pins[i] != null && pins[i].Neighborhood == neighborhood
                            && pins[i].Kind == preference[p])
                        {
                            chosen = pins[i];
                            break;
                        }
                    }
                }
            }
            if (chosen != null) _controller.SelectPin(chosen);
            RefreshPins();
            RefreshDetail();
        }

        private void RefreshDetail()
        {
            CityMapPin pin = _controller != null ? _controller.SelectedPin : null;
            GameState state = _session != null ? _session.State : null;
            UiLookup.SetText(_detailTitleText, pin != null ? pin.TitleEn : "City Map");
            string body = CityMapPinCatalog.DescribePinEn(pin, state);
            string lockReason = pin != null ? (pin.LockReasonEn ?? "") : "";
            if (!string.IsNullOrEmpty(lockReason) && body.EndsWith(lockReason))
            {
                body = body.Substring(0, body.Length - lockReason.Length).TrimEnd();
            }
            UiLookup.SetText(_detailBodyText, body);
            UiLookup.SetText(_detailLockText, lockReason);
            RefreshNeighborhoodHighlight(pin != null ? pin.Neighborhood : state != null ? state.CurrentNeighborhood : Neighborhood.Harbor);

            if (_buyButton == null) return;
            bool hasActiveVenue = state != null && RelocationCalculator.FindActiveVenue(state) != null;
            if (pin == null)
            {
                _buyButton.interactable = false;
                UiLookup.SetText(_buyLabel, "Buy venue");
            }
            else if (pin.Kind == CityMapPinKind.Rival)
            {
                _buyButton.interactable = false;
                UiLookup.SetText(_buyLabel, "Rival venue");
            }
            else if (pin.Kind == CityMapPinKind.Owned)
            {
                _buyButton.interactable = false;
                UiLookup.SetText(_buyLabel, "Your venue");
            }
            else if (!pin.CanBuy)
            {
                _buyButton.interactable = false;
                UiLookup.SetText(_buyLabel, "Locked");
            }
            else
            {
                _buyButton.interactable = true;
                UiLookup.SetText(_buyLabel, hasActiveVenue ? "Relocate here" : "Buy venue");
            }
        }

        private void RefreshNeighborhoodHighlight(Neighborhood selected)
        {
            Neighborhood[] hoods = { Neighborhood.Harbor, Neighborhood.Market, Neighborhood.Seaside };
            for (int i = 0; i < _neighborhoodImages.Length; i++)
            {
                if (_neighborhoodImages[i] == null) continue;
                _neighborhoodImages[i].color = hoods[i] == selected
                    ? Color.white
                    : WithAlpha(Color.white, 0.55f);
            }
        }

        // ------------------------------------------------------------------
        // CITY LEADERBOARD (salt okunur RivalLeaderboard)
        // ------------------------------------------------------------------

        private void RefreshLeaderboard()
        {
            GameState state = _session != null ? _session.State : null;
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            IReadOnlyList<RivalLeaderboardRow> rows = RivalLeaderboard.Build(state, catalog, LeaderboardRowCount);
            int maxValue = 1;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] != null && rows[i].VenueValue > maxValue) maxValue = rows[i].VenueValue;
            }
            for (int i = 0; i < LeaderboardRowCount; i++)
            {
                LeaderboardRowView view = _leaderboardRows[i];
                if (view == null || view.Root == null) continue;
                if (i >= rows.Count)
                {
                    if (view.Root.activeSelf) view.Root.SetActive(false);
                    continue;
                }
                if (!view.Root.activeSelf) view.Root.SetActive(true);
                RivalLeaderboardRow row = rows[i];
                Color accent = LeaderboardRowAccent(row.Rank, row.IsPlayer);
                Color baseDark = WithAlpha(UiTheme.ModalDimColor, 1f);
                if (view.Border != null)
                {
                    view.Border.color = row.IsPlayer
                        ? accent
                        : WithAlpha(Color.Lerp(baseDark, accent, 0.72f), 1f);
                }
                if (view.Background != null)
                {
                    view.Background.color = WithAlpha(Color.Lerp(baseDark, accent, row.IsPlayer ? 0.44f : 0.28f), 1f);
                }
                if (view.RankText != null)
                {
                    view.RankText.text = "#" + row.Rank;
                    view.RankText.color = Color.Lerp(accent, Color.white, 0.30f);
                }
                if (view.NameText != null) view.NameText.text = row.Name + (row.IsPlayer ? " (YOU)" : "");
                if (view.WeeklyText != null)
                {
                    view.WeeklyText.text = HudTextFormatter.FormatCash(row.WeeklyValue) + "/wk";
                    view.WeeklyText.color = row.IsPlayer ? Color.white : Color.Lerp(accent, Color.white, 0.55f);
                }
                if (view.MetaText != null)
                {
                    view.MetaText.text = "Rating " + row.RatingOutOfFive.ToString("0.0", CultureInfo.InvariantCulture)
                        + " · Venue " + HudTextFormatter.FormatCash(row.VenueValue);
                }
                if (view.ProgressFill != null)
                {
                    view.ProgressFill.color = accent;
                    float ratio = Mathf.Clamp01((float)row.VenueValue / Mathf.Max(1, maxValue));
                    Vector2 size = view.ProgressFill.rectTransform.sizeDelta;
                    size.x = LeaderboardBarWidth * ratio;
                    view.ProgressFill.rectTransform.sizeDelta = size;
                }
            }
            if (_leaderboardFooterText != null)
            {
                bool showFooter = rows.Count < LeaderboardRowCount;
                _leaderboardFooterText.gameObject.SetActive(showFooter);
                if (showFooter) _leaderboardFooterText.text = BuildLeaderboardFooter(state, catalog);
            }
        }

        private static Color LeaderboardRowAccent(int rank, bool isPlayer)
        {
            if (isPlayer) return UiTheme.AccentGold;
            switch (rank)
            {
                case 1: return UiTheme.AccentGold;
                case 2: return UiTheme.DimTextColor;
                case 3: return UiTheme.DangerColor;
                case 4: return UiTheme.AccentNeon;
                default: return UiTheme.BarTrackColor;
            }
        }

        private static string BuildLeaderboardFooter(GameState state, IContentCatalog catalog)
        {
            if (state == null) return "No city data yet.";
            int interval = RivalSimulator.GetRankInterval(catalog);
            WeeklyRankSnapshotState snapshot = state.LatestRankSnapshot;
            if (snapshot != null && snapshot.Entries != null && snapshot.Entries.Count > 0)
            {
                return "Weekly table · night " + snapshot.NightNumber
                    + "\nRanked by venue value · weekly income shown";
            }
            int liveRank = RivalSimulator.CalculateLivePlayerRank(state, catalog);
            return "Live city rank #" + liveRank + " · first weekly table on night " + interval
                + "\nWeekly income accumulates until the table";
        }

        // ------------------------------------------------------------------
        // CITY MILESTONES (salt okunur MilestoneManager / MilestoneDefinitions)
        // ------------------------------------------------------------------

        private void RefreshMilestones()
        {
            GameState state = _session != null ? _session.State : null;
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            MilestoneManager manager = EnsureMilestoneManager();
            IReadOnlyList<MilestoneCardEntry> entries = manager != null
                ? manager.GetCityMilestones(state, catalog, MilestoneRowCount)
                : MilestoneDefinitions.BuildCityMilestones(state, catalog, MilestoneRowCount);

            for (int i = 0; i < MilestoneRowCount; i++)
            {
                MilestoneRowView view = _milestoneRows[i];
                if (view == null || view.Root == null) continue;
                if (i >= entries.Count)
                {
                    if (view.Root.activeSelf) view.Root.SetActive(false);
                    continue;
                }
                if (!view.Root.activeSelf) view.Root.SetActive(true);
                MilestoneCardEntry entry = entries[i];
                if (view.TickText != null)
                {
                    view.TickText.text = entry.IsCompleted ? "OK" : (entry.IsActive ? "•" : "LOCK");
                    view.TickText.color = entry.IsCompleted
                        ? UiTheme.BarFillColor
                        : (entry.IsActive ? UiTheme.AccentGold : UiTheme.DimTextColor);
                }
                if (view.NameText != null) view.NameText.text = entry.DisplayNameEn;
                if (view.DescriptionText != null) view.DescriptionText.text = entry.DescriptionEn;
                if (view.RewardText != null) view.RewardText.text = entry.RewardLabelEn;
                if (view.BadgeText != null) view.BadgeText.text = entry.BadgeLabelEn;
                if (view.BadgeBackground != null)
                {
                    Color badgeAccent = entry.IsCompleted
                        ? UiTheme.BarFillColor
                        : (entry.IsActive ? UiTheme.AccentGold : UiTheme.DimTextColor);
                    view.BadgeBackground.color = WithAlpha(badgeAccent, entry.IsActive ? 0.62f : 0.32f);
                }
                if (view.ProgressFill != null)
                {
                    float ratio = Mathf.Clamp01(entry.Progress01);
                    Vector2 size = view.ProgressFill.rectTransform.sizeDelta;
                    size.x = MilestoneBarWidth * ratio;
                    view.ProgressFill.rectTransform.sizeDelta = size;
                    view.ProgressFill.color = entry.IsUnlocked ? UiTheme.BarFillColor : UiTheme.DimTextColor;
                }
            }
        }

        // ------------------------------------------------------------------
        // Satın alma / taşınma (W2c) akışı korunur
        // ------------------------------------------------------------------

        private void OnBuyClicked()
        {
            AudioManager.Click();
            BuySelectedPin();
        }

        private void BuySelectedPin()
        {
            if (EnsureController() == null)
            {
                // Sessiz donme (BUG-03 belirti) yerine neden hem gorunur hem loglu olsun.
                LastFailureReason = "missing_manager";
                Debug.LogWarning("[CityMapPanel] CityMapController bulunamadi; mekan secimi yapilamadi.");
                Toast("Cannot take this venue (missing_manager).");
                Refresh();
                return;
            }
            // Taşınma (aktif mekân varken) doğrudan uygulanmaz: onay penceresi açılır.
            // İlk alım ve onay paneli olmayan eski prefab davranışı eskisi gibi sürer.
            GameState stateForSelection = _session != null ? _session.State : null;
            CityMapPin selectedPin = _controller.SelectedPin;
            if (_confirmRoot != null && stateForSelection != null && selectedPin != null
                && selectedPin.CanBuy && RelocationCalculator.FindActiveVenue(stateForSelection) != null)
            {
                OpenConfirmation(selectedPin);
                return;
            }

            bool ok = _controller.TryBuySelectedPin();
            LastFailureReason = _controller.LastFailureReason;
            if (!ok)
            {
                string reason = !string.IsNullOrEmpty(_controller.LastLockReasonEn)
                    ? _controller.LastLockReasonEn
                    : LastFailureReason;
                Toast("Cannot take this venue (" + reason + ").");
                Refresh();
            }
        }

        private void OpenConfirmation(CityMapPin pin)
        {
            if (EnsureController() == null || pin == null) return;
            _pendingPin = pin;
            _pendingOptions = new RelocationOptions();
            _pendingOptions.ItemHandling = RelocationItemHandling.TransportItems;
            _pendingOptions.SellUnfittingItems = true;
            RelocationPreview autoPreview = _controller.PreviewSelectedPin(_pendingOptions);
            // D-12 varsayılanı: müdürlü 2→3 mekân pasifte kalır; oyuncu onayda satışa çevirebilir.
            _pendingOptions.OldVenueDisposition = autoPreview.PassiveEligible
                ? OldVenueDisposition.KeepPassive
                : OldVenueDisposition.Sell;
            _confirmOpen = true;
            if (_confirmRoot != null) _confirmRoot.SetActive(true);
            RefreshConfirmation();
        }

        private void CloseConfirmation()
        {
            _confirmOpen = false;
            _pendingPin = null;
            if (_confirmRoot != null && _confirmRoot.activeSelf) _confirmRoot.SetActive(false);
        }

        private void ToggleItemsMode()
        {
            if (!_confirmOpen) return;
            _pendingOptions.ItemHandling = _pendingOptions.ItemHandling == RelocationItemHandling.TransportItems
                ? RelocationItemHandling.SellItems
                : RelocationItemHandling.TransportItems;
            RefreshConfirmation();
        }

        private void ToggleOldVenueDisposition()
        {
            if (!_confirmOpen) return;
            _pendingOptions.OldVenueDisposition = _pendingOptions.OldVenueDisposition == OldVenueDisposition.KeepPassive
                ? OldVenueDisposition.Sell
                : OldVenueDisposition.KeepPassive;
            RefreshConfirmation();
        }

        private void RefreshConfirmation()
        {
            if (!_confirmOpen || _pendingPin == null || EnsureController() == null) return;
            RelocationPreview preview = _controller.PreviewSelectedPin(_pendingOptions);
            UiLookup.SetText(_confirmTitleText, "Relocate to " + preview.TargetNameEn);
            UiLookup.SetText(_confirmBodyText, FormatPreviewBody(preview, _session != null ? _session.State : null));
            UiLookup.SetText(_itemsModeLabel, _pendingOptions.ItemHandling == RelocationItemHandling.TransportItems
                ? "Items: move (unfitting sold)"
                : "Items: sell all");
            if (_oldVenueButton != null) _oldVenueButton.interactable = preview.PassiveEligible;
            UiLookup.SetText(_oldVenueLabel, FormatOldVenueLabel(preview));
            if (_confirmButton != null) _confirmButton.interactable = preview.CanRelocate;
        }

        private string FormatOldVenueLabel(RelocationPreview preview)
        {
            if (preview == null) return "Old venue";
            if (preview.PassiveEligible && preview.WillKeepPassive) return "Old venue: keep passive (manager)";
            if (preview.PassiveEligible) return "Old venue: sell for " + HudTextFormatter.FormatCash(preview.SaleValue);
            if (preview.SaleValue > 0) return "Old venue: sold for " + HudTextFormatter.FormatCash(preview.SaleValue);
            return "Old venue: sold";
        }

        /// <summary>Onay gövdesi (İngilizce, D-18): bedel, eski mekân, eşyalar, net nakit, kira.</summary>
        public static string FormatPreviewBody(RelocationPreview preview, GameState state)
        {
            if (preview == null) return "";
            var lines = new List<string>();
            lines.Add("New venue: " + HudTextFormatter.FormatCash(preview.PurchasePrice)
                + " · rent " + HudTextFormatter.FormatCash(preview.NewBaseRentPerNight) + "/night");
            if (state != null && RelocationCalculator.FindActiveVenue(state) != null)
            {
                lines.Add(preview.WillKeepPassive
                    ? "Old venue: kept passive — your manager keeps it running."
                    : "Old venue sold: " + HudTextFormatter.FormatSignedCash(preview.SaleValue));
                if (!preview.WillKeepPassive)
                {
                    if (preview.ItemsToSell > 0 && preview.ItemsToMove == 0 && preview.ItemSaleProceeds > 0)
                        lines.Add("All items sold: " + HudTextFormatter.FormatSignedCash(preview.ItemSaleProceeds));
                    else
                    {
                        lines.Add("Items moved: " + preview.ItemsToMove
                            + (preview.ItemsToSell > 0 ? " · items that do not fit are sold: " + preview.ItemsToSell : ""));
                        if (preview.ItemSaleProceeds > 0)
                            lines.Add("Unfitting items sold: " + HudTextFormatter.FormatSignedCash(preview.ItemSaleProceeds));
                        if (preview.TransportCost > 0)
                            lines.Add("Transport: -" + HudTextFormatter.FormatCash(preview.TransportCost).Substring(1));
                    }
                }
            }
            lines.Add("Cash after relocation: " + HudTextFormatter.FormatCash(preview.CashAfter));
            if (!preview.CanRelocate)
                lines.Add(FormatPreviewFailure(preview.ReasonCode));
            return string.Join("\n", lines);
        }

        public static string FormatPreviewFailure(string reasonCode)
        {
            switch (reasonCode)
            {
                case "insufficient_cash": return "Not enough cash after the sale and costs.";
                case "items_do_not_fit": return "Some items do not fit in the new venue.";
                case "passive_not_eligible": return "The old venue can only be kept passive with a manager assigned.";
                case "tier_skip": return "Tiers cannot be skipped — take the next tier first.";
                case "already_owned": return "You already own this venue.";
                case "city_map_locked": return "The city map is not open yet.";
                default: return "Cannot relocate (" + (reasonCode ?? "unknown") + ").";
            }
        }

        private void ConfirmRelocation()
        {
            if (!_confirmOpen || EnsureController() == null) return;
            bool ok = _controller.TryRelocateSelectedPin(_pendingOptions);
            LastFailureReason = _controller.LastFailureReason;
            if (ok)
            {
                CloseConfirmation();
                // OnVenueSelected Venue sahnesine taşır.
            }
            else
            {
                Toast("Cannot relocate (" + LastFailureReason + ").");
                RefreshConfirmation();
            }
        }

        private void ShowRankings()
        {
            RankingPanel ranking = FindAnyObjectByType<RankingPanel>(FindObjectsInactive.Include);
            if (ranking == null)
            {
                Toast("Weekly rankings are unavailable here.");
                return;
            }
            ranking.ShowLatest();
        }

        private void SelectVenue(string venueDefinitionId)
        {
            if (EnsureController() == null)
            {
                LastFailureReason = "missing_manager";
                Debug.LogWarning("[CityMapPanel] CityMapController bulunamadi; mekan secimi yapilamadi.");
                Toast("Cannot take this venue (missing_manager).");
                Refresh();
                return;
            }
            if (_controller.Pins != null)
            {
                for (int i = 0; i < _controller.Pins.Count; i++)
                {
                    CityMapPin pin = _controller.Pins[i];
                    if (pin != null && pin.VenueId == venueDefinitionId) _controller.SelectPin(pin);
                }
            }
            BuySelectedPin();
        }

        private void OnVenueSelected(RelocationExecutionResult result)
        {
            if (result != null && result.Success)
            {
                AudioManager audio = AudioManager.Instance;
                if (audio != null) audio.PlayCashRegister();
                SceneFlow.LoadVenue();
            }
        }

        private void LeaveMap()
        {
            GameState state = _session != null ? _session.State : null;
            if (state != null && RelocationCalculator.FindActiveVenue(state) != null)
            {
                SceneFlow.LoadVenue();
            }
            else
            {
                SceneFlow.LoadStreet();
            }
        }

        private void Toast(string message)
        {
            if (_session != null) _session.ShowToast(message);
        }
    }
}
