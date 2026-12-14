using System;
using System.Collections.Generic;
using System.Globalization;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Mini oyun modalinin (lacivert + altın) ortak görsel dili: renkler,
    /// sekme/aksiyon butonu üreticileri. RP-2 sonrası UiTheme modal sabitleri
    /// eklendiğinde bu sabitler oraya bağlanacak.
    /// </summary>
    public static class MiniGameUiStyle
    {
        public static readonly Color Navy = new Color32(0x1C, 0x2D, 0x3F, 0xFF);
        public static readonly Color Header = new Color32(0x16, 0x21, 0x32, 0xFF);
        public static readonly Color Row = new Color32(0x2C, 0x39, 0x49, 0xFF);
        public static readonly Color RowHover = new Color32(0x38, 0x49, 0x5C, 0xFF);
        public static readonly Color Text = new Color32(0xEA, 0xF0, 0xF4, 0xFF);
        public static readonly Color Muted = new Color32(0xA9, 0xB7, 0xC4, 0xFF);
        public static readonly Color Gold = new Color32(0xF6, 0xC3, 0x4E, 0xFF);
        public static readonly Color GoldBorder = new Color32(0xC9, 0xA4, 0x5C, 0xFF);
        public static readonly Color GoldDeep = new Color32(0xE7, 0xA2, 0x4A, 0xFF);
        public static readonly Color Success = new Color32(0x4A, 0xB1, 0x6C, 0xFF);
        public static readonly Color SuccessText = new Color32(0x7E, 0xD9, 0xA0, 0xFF);
        public static readonly Color Danger = new Color32(0xB8, 0x41, 0x3A, 0xFF);
        public static readonly Color DangerText = new Color32(0xFF, 0x8C, 0x73, 0xFF);
        public static readonly Color Felt = new Color32(0x26, 0x5F, 0x3E, 0xFF);
        public static readonly Color FeltDark = new Color32(0x1C, 0x4E, 0x33, 0xFF);
        public static readonly Color Wood = new Color32(0x8B, 0x64, 0x45, 0xFF);
        public static readonly Color WoodDark = new Color32(0x5A, 0x3E, 0x2A, 0xFF);
        public static readonly Color Ink = new Color32(0x1E, 0x2B, 0x3A, 0xFF);
        public static readonly Color Cream = new Color32(0xF4, 0xF1, 0xE8, 0xFF);
        public static readonly Color RedPocket = new Color32(0xB8, 0x41, 0x3A, 0xFF);
        public static readonly Color GreenPocket = new Color32(0x2E, 0x9E, 0x58, 0xFF);
        public static readonly Color BlackPocket = new Color32(0x22, 0x28, 0x31, 0xFF);

        public static void StyleTab(Button button, bool selected)
        {
            if (button == null) return;
            var image = button.GetComponent<Image>();
            if (image != null) image.color = selected ? Gold : Row;
            var outline = button.GetComponent<Outline>();
            if (outline != null)
            {
                Color border = selected ? Gold : GoldBorder;
                outline.effectColor = new Color(border.r, border.g, border.b, selected ? 1f : 0.75f);
            }
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.color = selected ? Ink : Text;
        }

        public static Button CreateSolidButton(Transform parent, string name, string label, Color background,
            Color foreground, float x, float y, float width, float height, float fontSize, Action onClick)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            obj.transform.SetParent(parent, false);
            PlaceFixed(obj, x, y, width, height);
            var image = obj.GetComponent<Image>();
            image.color = background;
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(GoldBorder.r, GoldBorder.g, GoldBorder.b, 0.55f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f),
                pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            obj.AddComponent<Theme.UiButtonHover>();
            TextMeshProUGUI text = CreateText(obj.transform, "Label", label, fontSize, foreground);
            text.fontStyle = FontStyles.Bold;
            Stretch(text.rectTransform, 8f, 2f);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = Mathf.Min(13f, fontSize);
            if (onClick != null)
            {
                button.onClick.AddListener(delegate { onClick(); });
            }
            return button;
        }

        public static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = Mathf.Min(10f, size);
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        public static void PlaceFixed(GameObject obj, float x, float y, float width, float height)
        {
            if (obj == null) return;
            var rect = obj.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public static void PlaceCentered(GameObject obj, float left, float top, float width, float height)
        {
            if (obj == null) return;
            var rect = obj.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(left + width * 0.5f, -(top + height * 0.5f));
            rect.sizeDelta = new Vector2(width, height);
        }

        public static void Stretch(RectTransform rect, float horizontal, float vertical)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontal, vertical);
            rect.offsetMax = new Vector2(-horizontal, -vertical);
        }

        public static Image CreateImage(Transform parent, string name, Sprite sprite, Color color,
            float x, float y, float width, float height, bool preserveAspect = false)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            PlaceFixed(obj, x, y, width, height);
            return image;
        }

        public static Image CreatePanel(Transform parent, string name, Color background, Color border,
            float x, float y, float width, float height, float borderAlpha = 0.55f)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            image.color = background;
            image.raycastTarget = false;
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(border.r, border.g, border.b, borderAlpha);
            PlaceFixed(obj, x, y, width, height);
            return image;
        }
    }

    /// <summary>
    /// Mekân mini oyunlarının görsel masa katmanı (UX-C / P5, H-10, RP-3):
    /// Hi-Lo ahşap+çuha masa (büyük kart, pot, önceki kartlar), rulet
    /// (UI çark + çuha ızgarası tıklanabilir hücreler + LAST NUMBERS), slot
    /// kabini (3 makara + ödeme tablosu) ve blackjack (çuha + kart elleri).
    /// Kararların saf kısmı MiniGameVisualPlanner'dadır; bu sınıf yalnızca
    /// görünümü kurar/boyar.
    /// </summary>
    public class VisualMiniGameViews : MonoBehaviour
    {
        private const int MaxHandSlots = 7;
        private const int MaxHiLoHistory = 5;
        private const int MaxRouletteHistory = 7;

        [SerializeField] private Sprite rouletteWheelSprite;
        [SerializeField] private Sprite rouletteFeltSprite;
        [SerializeField] private Sprite slotCabinetSprite;
        [SerializeField] private Sprite[] slotSymbolSprites;
        [SerializeField] private Sprite hiLoFeltSprite;
        [SerializeField] private Sprite chipBlankSprite;

        private MiniGamePlayerHost _host;
        private Transform _visualRoot;
        private Transform _betChipsRoot;
        private TextMeshProUGUI _maxBetText;

        // Hi-Lo
        private GameObject _hiLoRoot;
        private TextMeshProUGUI _hiLoInfoText;
        private Image _hiLoCardImage;
        private TextMeshProUGUI _hiLoCardLabel;
        private TextMeshProUGUI _hiLoPotText;
        private readonly List<Image> _hiLoHistoryImages = new List<Image>();
        private readonly List<TextMeshProUGUI> _hiLoHistoryLabels = new List<TextMeshProUGUI>();
        private readonly List<CardState> _hiLoHistory = new List<CardState>();
        private string _hiLoSeenKey = "";
        private HiLoSession _hiLoSessionRef;

        // Blackjack
        private GameObject _blackjackRoot;
        private TextMeshProUGUI _dealerLabel;
        private TextMeshProUGUI _playerLabel;
        private readonly List<CardSlot> _dealerSlots = new List<CardSlot>();
        private readonly List<CardSlot> _playerSlots = new List<CardSlot>();

        // Rulet
        private GameObject _rouletteRoot;
        private Image _wheelImage;
        private TextMeshProUGUI _rouletteCenterText;
        private TextMeshProUGUI _rouletteInfoText;
        private TextMeshProUGUI _rouletteWinNumText;
        private TextMeshProUGUI _rouletteLastBetText;
        private TextMeshProUGUI _rouletteTotalWinText;
        private readonly List<RouletteCellRef> _rouletteCells = new List<RouletteCellRef>();
        private readonly List<RouletteHistoryRow> _rouletteHistoryRows = new List<RouletteHistoryRow>();
        private readonly List<string> _rouletteHistory = new List<string>();
        private string _lastPocketSeen = "";
        private RouletteSession _rouletteSessionRef;
        private int _rouletteLastNet = 0;

        // Slot
        private GameObject _slotRoot;
        private readonly List<Image> _reelImages = new List<Image>();
        private readonly List<TextMeshProUGUI> _reelLabels = new List<TextMeshProUGUI>();
        private TextMeshProUGUI _slotInfoText;
        private TextMeshProUGUI _slotWinText;
        private TextMeshProUGUI _slotBetText;

        private bool _ensured;
        private const float PulseDurationSeconds = 0.45f;
        private float _pulseElapsed = PulseDurationSeconds;

        private class CardSlot
        {
            public GameObject Root;
            public Image Image;
            public TextMeshProUGUI Label;
        }

        private class RouletteCellRef
        {
            public string Code;
            public Image Highlight;
            public Image Chip;
        }

        private class RouletteHistoryRow
        {
            public GameObject Root;
            public Image Chip;
            public TextMeshProUGUI Number;
            public TextMeshProUGUI ColorName;
        }

        public void Bind(MiniGamePlayerHost host)
        {
            _host = host;
        }

        /// <summary>Büyük kazançta görsel masa kökünü kısa süre nabızlandırır (H-16).</summary>
        public void PulseResult()
        {
            _pulseElapsed = 0f;
        }

        private void Update()
        {
            if (_visualRoot == null) return;
            if (_pulseElapsed >= PulseDurationSeconds)
            {
                if (_visualRoot.localScale != Vector3.one) _visualRoot.localScale = Vector3.one;
                return;
            }
            _pulseElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_pulseElapsed / PulseDurationSeconds);
            float scale = 1f + 0.05f * Mathf.Sin(t * Mathf.PI);
            _visualRoot.localScale = new Vector3(scale, scale, 1f);
            if (t >= 1f) _visualRoot.localScale = Vector3.one;
        }

        /// <summary>Paneldeki görsel kökleri bulur veya kurar (eski prefab'da da çalışsın diye).</summary>
        public void EnsureElements(Transform panelRoot)
        {
            if (_ensured || panelRoot == null) return;
            _ensured = true;

            _visualRoot = UiLookup.FindChild(panelRoot, "VisualTableRoot");
            if (_visualRoot == null)
            {
                var visualObj = new GameObject("VisualTableRoot", typeof(RectTransform));
                visualObj.transform.SetParent(panelRoot, false);
                MiniGameUiStyle.PlaceFixed(visualObj, 24f, 116f, 1312f, 416f);
                _visualRoot = visualObj.transform;
            }

            EnsureHiLoRoot();
            EnsureBlackjackRoot();
            EnsureRouletteRoot();
            EnsureSlotRoot();
            EnsureBetChips(panelRoot);
            ShowForKind(GameKind.HiLo);
        }

        public void ShowForKind(GameKind kind)
        {
            if (_hiLoRoot != null) _hiLoRoot.SetActive(kind == GameKind.HiLo);
            if (_blackjackRoot != null) _blackjackRoot.SetActive(kind == GameKind.Blackjack);
            if (_rouletteRoot != null) _rouletteRoot.SetActive(kind == GameKind.Roulette);
            if (_slotRoot != null) _slotRoot.SetActive(kind == GameKind.Slot);
        }

        public void SetMaxBet(int cash)
        {
            int max = MiniGameVisualPlanner.MaxBetForCash(cash);
            UiLookup.SetText(_maxBetText, "Max $" + max);
        }

        public void RefreshVisuals(IMiniGameSession session)
        {
            if (!_ensured) return;
            if (session == null)
            {
                RefreshBlackjack(null);
                RefreshRoulette(null);
                RefreshSlot(null);
                RefreshHiLo(null);
                return;
            }

            ShowForKind(session.Kind);
            var hiLo = session as HiLoSession;
            if (hiLo != null) { RefreshHiLo(hiLo); return; }
            var blackjack = session as BlackjackSession;
            if (blackjack != null) { RefreshBlackjack(blackjack); return; }
            var roulette = session as RouletteSession;
            if (roulette != null) { RefreshRoulette(roulette); return; }
            var slot = session as SlotSession;
            if (slot != null) RefreshSlot(slot);
        }

        // ---------------------------------------------------------------- Hi-Lo

        private void EnsureHiLoRoot()
        {
            _hiLoRoot = FindOrCreateRoot("HiLoVisualRoot");
            if (_hiLoRoot.transform.Find("HiLoFelt") == null)
            {
                Transform root = _hiLoRoot.transform;
                const float tableW = 624f;
                const float tableH = 416f;
                float tableX = (1312f - tableW) * 0.5f;
                var tableObj = new GameObject("HiLoTable", typeof(RectTransform));
                tableObj.transform.SetParent(root, false);
                MiniGameUiStyle.PlaceFixed(tableObj, tableX, 0f, tableW, tableH);
                Transform table = tableObj.transform;

                Image felt = MiniGameUiStyle.CreateImage(table, "HiLoFelt", hiLoFeltSprite,
                    hiLoFeltSprite != null ? Color.white : MiniGameUiStyle.Felt,
                    0f, 0f, tableW, tableH, hiLoFeltSprite != null);
                if (hiLoFeltSprite == null)
                {
                    var feltOutline = felt.gameObject.AddComponent<Outline>();
                    feltOutline.effectDistance = new Vector2(3f, -3f);
                    feltOutline.effectColor = MiniGameUiStyle.Wood;
                }

                TextMeshProUGUI currentLabel = MiniGameUiStyle.CreateText(table, "CurrentCardLabel",
                    "CURRENT\nCARD", 12f, MiniGameUiStyle.Muted);
                currentLabel.alignment = TextAlignmentOptions.Center;
                currentLabel.fontStyle = FontStyles.Bold;
                currentLabel.characterSpacing = 1.2f;
                MiniGameUiStyle.PlaceFixed(currentLabel.gameObject, 14f, 168f, 96f, 46f);

                // Arka kart yığını (hafif eğik) + öndeki büyük kart.
                Image backCard = MiniGameUiStyle.CreateImage(table, "HiLoCardBack", null,
                    new Color(0.95f, 0.92f, 0.84f, 0.85f), 286f, 104f, 150f, 210f, false);
                backCard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -7f);
                backCard.rectTransform.anchoredPosition = new Vector2(134f + 75f, -(94f + 105f));

                var cardObj = new GameObject("HiLoCardImage", typeof(RectTransform), typeof(Image));
                cardObj.transform.SetParent(table, false);
                var cardImage = cardObj.GetComponent<Image>();
                cardImage.color = MiniGameUiStyle.Cream;
                cardImage.preserveAspect = true;
                cardImage.raycastTarget = false;
                MiniGameUiStyle.PlaceCentered(cardObj, 140f, 90f, 150f, 210f);
                _hiLoCardImage = cardImage;
                _hiLoCardLabel = MiniGameUiStyle.CreateText(cardObj.transform, "HiLoCardLabel", "", 34f, MiniGameUiStyle.Ink);
                _hiLoCardLabel.fontStyle = FontStyles.Bold;
                _hiLoCardLabel.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.Stretch(_hiLoCardLabel.rectTransform, 6f, 6f);

                Image potBack = MiniGameUiStyle.CreatePanel(table, "HiLoPotCapsule", MiniGameUiStyle.Header,
                    MiniGameUiStyle.Gold, 376f, 26f, 220f, 46f, 0.9f);
                _hiLoPotText = MiniGameUiStyle.CreateText(potBack.transform, "HiLoPotText", "POT: $0", 22f,
                    MiniGameUiStyle.Gold);
                _hiLoPotText.fontStyle = FontStyles.Bold;
                _hiLoPotText.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.Stretch(_hiLoPotText.rectTransform, 8f, 2f);

                _hiLoInfoText = MiniGameUiStyle.CreateText(table, "HiLoInfoText", "Place your bet and press SIT DOWN",
                    20f, MiniGameUiStyle.Text);
                _hiLoInfoText.fontStyle = FontStyles.Bold;
                _hiLoInfoText.alignment = TextAlignmentOptions.Center;
                _hiLoInfoText.textWrappingMode = TextWrappingModes.Normal;
                MiniGameUiStyle.PlaceFixed(_hiLoInfoText.gameObject, 344f, 92f, 252f, 72f);

                MiniGameUiStyle.CreateImage(table, "HiLoDivider", null, new Color(1f, 1f, 1f, 0.14f),
                    38f, 296f, 548f, 2f);

                TextMeshProUGUI prevLabel = MiniGameUiStyle.CreateText(table, "PreviousCardsLabel",
                    "PREVIOUS CARDS", 12f, MiniGameUiStyle.GoldBorder);
                prevLabel.fontStyle = FontStyles.Bold;
                prevLabel.alignment = TextAlignmentOptions.Center;
                prevLabel.characterSpacing = 1.5f;
                MiniGameUiStyle.PlaceFixed(prevLabel.gameObject, 162f, 300f, 300f, 18f);

                const float miniW = 58f;
                const float miniH = 81f;
                const float miniGap = 10f;
                float startX = (tableW - (MaxHiLoHistory * miniW + (MaxHiLoHistory - 1) * miniGap)) * 0.5f;
                for (int i = 0; i < MaxHiLoHistory; i++)
                {
                    var slotObj = new GameObject("PrevCard" + i, typeof(RectTransform), typeof(Image));
                    slotObj.transform.SetParent(table, false);
                    var slotImage = slotObj.GetComponent<Image>();
                    slotImage.color = new Color(0.95f, 0.92f, 0.84f, 0.35f);
                    slotImage.preserveAspect = true;
                    slotImage.raycastTarget = false;
                    MiniGameUiStyle.PlaceCentered(slotObj, startX + i * (miniW + miniGap), 322f, miniW, miniH);
                    var label = MiniGameUiStyle.CreateText(slotObj.transform, "Label", "", 16f, MiniGameUiStyle.Ink);
                    label.fontStyle = FontStyles.Bold;
                    label.alignment = TextAlignmentOptions.Center;
                    MiniGameUiStyle.Stretch(label.rectTransform, 2f, 2f);
                    slotObj.SetActive(false);
                    _hiLoHistoryImages.Add(slotImage);
                    _hiLoHistoryLabels.Add(label);
                }
            }
            else
            {
                _hiLoInfoText = UiLookup.FindText(_hiLoRoot.transform, "HiLoInfoText");
                _hiLoCardImage = UiLookup.FindImage(_hiLoRoot.transform, "HiLoCardImage");
                _hiLoCardLabel = UiLookup.FindText(_hiLoRoot.transform, "HiLoCardLabel");
                _hiLoPotText = UiLookup.FindText(_hiLoRoot.transform, "HiLoPotText");
                _hiLoHistoryImages.Clear();
                _hiLoHistoryLabels.Clear();
                for (int i = 0; i < MaxHiLoHistory; i++)
                {
                    Transform slot = UiLookup.FindChild(_hiLoRoot.transform, "PrevCard" + i);
                    if (slot == null) continue;
                    _hiLoHistoryImages.Add(slot.GetComponent<Image>());
                    _hiLoHistoryLabels.Add(UiLookup.FindText(slot, "Label"));
                }
            }
            RefreshHiLo(null);
        }

        private void RefreshHiLo(HiLoSession session)
        {
            if (_hiLoRoot == null || !_hiLoRoot.activeSelf) return;
            if (session == null)
            {
                _hiLoSessionRef = null;
                _hiLoHistory.Clear();
                _hiLoSeenKey = "";
                UiLookup.SetText(_hiLoPotText, "POT: $0");
                UiLookup.SetText(_hiLoInfoText, "Place your bet and press SIT DOWN");
                SetHiLoCard(null, true);
                RefreshHiLoHistory();
                return;
            }
            if (_hiLoSessionRef != session)
            {
                _hiLoSessionRef = session;
                _hiLoHistory.Clear();
                _hiLoSeenKey = "";
            }

            string key = session.CurrentCard.Rank + ":" + (int)session.CurrentCard.Suit;
            if (!string.IsNullOrEmpty(_hiLoSeenKey) && _hiLoSeenKey != key)
            {
                CardState previous = session.CurrentCard;
                ParseCardKey(_hiLoSeenKey, out previous);
                _hiLoHistory.Insert(0, previous);
                if (_hiLoHistory.Count > MaxHiLoHistory) _hiLoHistory.RemoveAt(_hiLoHistory.Count - 1);
            }
            _hiLoSeenKey = key;

            SetHiLoCard(session.CurrentCard, false);
            int shownPot;
            if (session.State == MiniGameSessionState.Resolved && session.Result != null)
            {
                shownPot = Math.Max(0, session.Result.GrossPayout);
            }
            else
            {
                shownPot = Math.Max(0, session.GetCashOutAmount());
            }
            UiLookup.SetText(_hiLoPotText, "POT: " + HudTextFormatter.FormatCash(shownPot));
            string info = "Multiplier x" + session.CurrentMultiplier.ToString("0.00", CultureInfo.InvariantCulture);
            if (session.State == MiniGameSessionState.AwaitingAction)
            {
                info += "\nPick HIGHER or LOWER";
            }
            UiLookup.SetText(_hiLoInfoText, info);
            RefreshHiLoHistory();
        }

        private static void ParseCardKey(string key, out CardState card)
        {
            card = new CardState(1, Suit.Spades);
            if (string.IsNullOrEmpty(key)) return;
            string[] parts = key.Split(':');
            int rank;
            int suit;
            if (parts.Length == 2 && int.TryParse(parts[0], out rank) && int.TryParse(parts[1], out suit))
            {
                card = new CardState(rank, (Suit)suit);
            }
        }

        private void SetHiLoCard(CardState? card, bool showBack)
        {
            if (_hiLoCardImage == null) return;
            Sprite sprite = null;
            if (!showBack && card.HasValue && _host != null) sprite = _host.ResolveCardSprite(card.Value);
            if (showBack)
            {
                sprite = _host != null ? _host.CardBackSprite : null;
            }
            _hiLoCardImage.sprite = sprite;
            _hiLoCardImage.color = sprite != null ? Color.white : MiniGameUiStyle.Cream;
            if (_hiLoCardLabel != null)
            {
                if (sprite != null || showBack)
                {
                    _hiLoCardLabel.text = "";
                }
                else if (card.HasValue)
                {
                    _hiLoCardLabel.text = CardShortLabel(card.Value);
                    _hiLoCardLabel.color = (card.Value.Suit == Suit.Hearts || card.Value.Suit == Suit.Diamonds)
                        ? new Color(0.72f, 0.12f, 0.12f, 1f) : MiniGameUiStyle.Ink;
                }
                else
                {
                    _hiLoCardLabel.text = "?";
                    _hiLoCardLabel.color = MiniGameUiStyle.Ink;
                }
            }
        }

        private void RefreshHiLoHistory()
        {
            for (int i = 0; i < _hiLoHistoryImages.Count; i++)
            {
                bool show = i < _hiLoHistory.Count;
                Transform slot = _hiLoHistoryImages[i] != null ? _hiLoHistoryImages[i].transform.parent : null;
                if (slot != null) slot.gameObject.SetActive(show);
                if (!show || _hiLoHistoryImages[i] == null) continue;
                CardState card = _hiLoHistory[i];
                Sprite sprite = _host != null ? _host.ResolveCardSprite(card) : null;
                _hiLoHistoryImages[i].sprite = sprite;
                _hiLoHistoryImages[i].color = sprite != null ? Color.white : MiniGameUiStyle.Cream;
                if (i < _hiLoHistoryLabels.Count && _hiLoHistoryLabels[i] != null)
                {
                    _hiLoHistoryLabels[i].text = sprite != null ? "" : CardShortLabel(card);
                }
            }
        }

        private static string CardShortLabel(CardState card)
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
            string suit = card.Suit == Suit.Hearts ? "♥"
                : card.Suit == Suit.Diamonds ? "♦"
                : card.Suit == Suit.Clubs ? "♣" : "♠";
            return rank + suit;
        }

        // ---------------------------------------------------------------- Blackjack

        private void EnsureBlackjackRoot()
        {
            _blackjackRoot = FindOrCreateRoot("BlackjackVisualRoot");
            Transform root = _blackjackRoot.transform;
            if (root.Find("DealerCardsRoot") == null)
            {
                // Tek parça çuha masası: ahşap dış çerçeve + yeşil çuha.
                var outer = new GameObject("BjTableFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
                outer.transform.SetParent(root, false);
                var outerImage = outer.GetComponent<Image>();
                outerImage.color = MiniGameUiStyle.WoodDark;
                outerImage.raycastTarget = false;
                var outerOutline = outer.GetComponent<Outline>();
                outerOutline.effectDistance = new Vector2(2f, -2f);
                outerOutline.effectColor = MiniGameUiStyle.GoldBorder;
                MiniGameUiStyle.PlaceFixed(outer, 150f, 4f, 1012f, 408f);

                var felt = MiniGameUiStyle.CreatePanel(root, "BjFelt", MiniGameUiStyle.Felt,
                    MiniGameUiStyle.GoldBorder, 160f, 14f, 992f, 388f, 0.8f);
                felt.raycastTarget = false;

                _dealerLabel = MiniGameUiStyle.CreateText(root, "DealerHandLabel", "Dealer", 22f, MiniGameUiStyle.Text);
                _dealerLabel.fontStyle = FontStyles.Bold;
                _dealerLabel.alignment = TextAlignmentOptions.Left;
                MiniGameUiStyle.PlaceFixed(_dealerLabel.gameObject, 196f, 28f, 420f, 32f);

                var dealerRow = new GameObject("DealerCardsRoot", typeof(RectTransform));
                dealerRow.transform.SetParent(root, false);
                MiniGameUiStyle.PlaceFixed(dealerRow, 0f, 0f, 1312f, 416f);
                for (int i = 0; i < MaxHandSlots; i++)
                    _dealerSlots.Add(CreateCardSlot(dealerRow.transform, i, 68f));

                _playerLabel = MiniGameUiStyle.CreateText(root, "PlayerHandLabel", "You", 22f, MiniGameUiStyle.Text);
                _playerLabel.fontStyle = FontStyles.Bold;
                _playerLabel.alignment = TextAlignmentOptions.Left;
                MiniGameUiStyle.PlaceFixed(_playerLabel.gameObject, 196f, 206f, 420f, 32f);

                var playerRow = new GameObject("PlayerCardsRoot", typeof(RectTransform));
                playerRow.transform.SetParent(root, false);
                MiniGameUiStyle.PlaceFixed(playerRow, 0f, 0f, 1312f, 416f);
                for (int i = 0; i < MaxHandSlots; i++)
                    _playerSlots.Add(CreateCardSlot(playerRow.transform, i, 246f));
            }
            else
            {
                _dealerLabel = UiLookup.FindText(root, "DealerHandLabel");
                _playerLabel = UiLookup.FindText(root, "PlayerHandLabel");
                CollectSlots(UiLookup.FindChild(root, "DealerCardsRoot"), _dealerSlots);
                CollectSlots(UiLookup.FindChild(root, "PlayerCardsRoot"), _playerSlots);
            }
            RefreshBlackjack(null);
        }

        private CardSlot CreateCardSlot(Transform row, int index, float top)
        {
            var obj = new GameObject("CardSlot" + index, typeof(RectTransform), typeof(Image), typeof(Outline));
            obj.transform.SetParent(row, false);
            var slot = new CardSlot();
            slot.Root = obj;
            slot.Image = obj.GetComponent<Image>();
            slot.Image.color = MiniGameUiStyle.Cream;
            slot.Image.preserveAspect = true;
            slot.Image.raycastTarget = false;
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(0f, 0f, 0f, 0.35f);
            MiniGameUiStyle.PlaceFixed(obj, 300f, top, 86f, 118f);
            slot.Label = MiniGameUiStyle.CreateText(obj.transform, "CardLabel", "", 20f, MiniGameUiStyle.Ink);
            slot.Label.fontStyle = FontStyles.Bold;
            slot.Label.alignment = TextAlignmentOptions.Center;
            MiniGameUiStyle.Stretch(slot.Label.rectTransform, 4f, 4f);
            obj.SetActive(false);
            return slot;
        }

        private void RefreshBlackjack(BlackjackSession session)
        {
            if (_blackjackRoot == null || !_blackjackRoot.activeSelf) return;
            ClearSlots(_playerSlots);
            ClearSlots(_dealerSlots);
            if (session == null)
            {
                UiLookup.SetText(_dealerLabel, "Dealer");
                UiLookup.SetText(_playerLabel, "You");
                return;
            }

            UiLookup.SetText(_playerLabel, "You: " + session.PlayerEvaluation.Total);
            int playerCount = Mathf.Min(session.PlayerHand.Count, _playerSlots.Count);
            for (int i = 0; i < playerCount; i++)
                FillCardSlot(_playerSlots[i], session.PlayerHand[i]);
            LayoutBlackjackRow(_playerSlots, playerCount, 248f);

            if (session.IsDealerHoleHidden)
            {
                UiLookup.SetText(_dealerLabel, "Dealer");
                if (_dealerSlots.Count > 0) FillCardSlot(_dealerSlots[0], session.DealerUpCard);
                if (_dealerSlots.Count > 1) FillBackSlot(_dealerSlots[1]);
                LayoutBlackjackRow(_dealerSlots, 2, 66f);
            }
            else
            {
                UiLookup.SetText(_dealerLabel, "Dealer: " + session.DealerEvaluation.Total);
                int dealerCount = Mathf.Min(session.DealerHand.Count, _dealerSlots.Count);
                for (int i = 0; i < dealerCount; i++)
                    FillCardSlot(_dealerSlots[i], session.DealerHand[i]);
                LayoutBlackjackRow(_dealerSlots, dealerCount, 66f);
            }
        }

        private static void LayoutBlackjackRow(List<CardSlot> slots, int count, float top)
        {
            if (slots == null || count <= 0) return;
            const float cardW = 86f;
            const float gap = 10f;
            count = Mathf.Min(count, slots.Count);
            float total = count * cardW + (count - 1) * gap;
            float startX = (1312f - total) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                if (slots[i] == null || slots[i].Root == null) continue;
                MiniGameUiStyle.PlaceFixed(slots[i].Root, startX + i * (cardW + gap), top, cardW, 118f);
            }
        }

        private void FillCardSlot(CardSlot slot, CardState card)
        {
            if (slot == null || slot.Root == null) return;
            slot.Root.SetActive(true);
            Sprite sprite = _host != null ? _host.ResolveCardSprite(card) : null;
            if (slot.Image != null)
            {
                slot.Image.sprite = sprite;
                slot.Image.color = sprite != null ? Color.white : MiniGameUiStyle.Cream;
            }
            if (slot.Label != null)
            {
                slot.Label.text = sprite != null ? "" : CardShortLabel(card);
                slot.Label.color = (card.Suit == Suit.Hearts || card.Suit == Suit.Diamonds)
                    ? new Color(0.72f, 0.12f, 0.12f, 1f) : MiniGameUiStyle.Ink;
            }
        }

        private void FillBackSlot(CardSlot slot)
        {
            if (slot == null || slot.Root == null) return;
            slot.Root.SetActive(true);
            Sprite back = _host != null ? _host.CardBackSprite : null;
            if (slot.Image != null)
            {
                slot.Image.sprite = back;
                slot.Image.color = back != null ? Color.white : new Color(0.55f, 0.12f, 0.18f, 1f);
            }
            if (slot.Label != null) slot.Label.text = back != null ? "" : "?";
        }

        private static void ClearSlots(List<CardSlot> slots)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] != null && slots[i].Root != null) slots[i].Root.SetActive(false);
            }
        }

        // ---------------------------------------------------------------- Rulet

        private void EnsureRouletteRoot()
        {
            _rouletteRoot = FindOrCreateRoot("RouletteVisualRoot");
            Transform root = _rouletteRoot.transform;
            if (root.Find("WheelRoot") == null)
            {
                // Sol: büyük çark + göbek göstergesi + 3 istatistik kutusu
                var wheelObj = new GameObject("WheelRoot", typeof(RectTransform));
                wheelObj.transform.SetParent(root, false);
                MiniGameUiStyle.PlaceFixed(wheelObj, 36f, 10f, 336f, 336f);
                var wheelRect = wheelObj.GetComponent<RectTransform>();
                var wheelImageObj = new GameObject("WheelImage", typeof(RectTransform), typeof(Image));
                wheelImageObj.transform.SetParent(wheelObj.transform, false);
                MiniGameUiStyle.Stretch(wheelImageObj.GetComponent<RectTransform>(), 0f, 0f);
                _wheelImage = wheelImageObj.GetComponent<Image>();
                _wheelImage.sprite = rouletteWheelSprite;
                _wheelImage.preserveAspect = true;
                _wheelImage.raycastTarget = false;
                if (rouletteWheelSprite == null)
                {
                    _wheelImage.color = MiniGameUiStyle.WoodDark;
                }

                // Üst işaretçi (altın elmas)
                var marker = MiniGameUiStyle.CreateImage(wheelObj.transform, "WheelMarker", null,
                    MiniGameUiStyle.Gold, 160f, -4f, 16f, 16f);
                marker.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

                // Göbek: koyu daire + son sayı
                Image hub = null;
                if (chipBlankSprite != null)
                {
                    hub = MiniGameUiStyle.CreateImage(wheelObj.transform, "RouletteHub", chipBlankSprite,
                        MiniGameUiStyle.Header, 168f - 42f, 168f - 42f, 84f, 84f);
                }
                else
                {
                    hub = MiniGameUiStyle.CreatePanel(wheelObj.transform, "RouletteHub", MiniGameUiStyle.Header,
                        MiniGameUiStyle.Gold, 168f - 42f, 168f - 42f, 84f, 84f, 0.9f);
                }
                _rouletteCenterText = MiniGameUiStyle.CreateText(hub.transform, "RoulettePocketText", "—", 28f,
                    MiniGameUiStyle.Gold);
                _rouletteCenterText.fontStyle = FontStyles.Bold;
                _rouletteCenterText.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.Stretch(_rouletteCenterText.rectTransform, 2f, 2f);

                string[] statLabels = { "WINNING NUMBER", "LAST BET", "TOTAL WIN" };
                float statW = 106f;
                float statGap = 9f;
                for (int i = 0; i < 3; i++)
                {
                    Image box = MiniGameUiStyle.CreatePanel(root, "RouletteStat" + i, MiniGameUiStyle.Header,
                        MiniGameUiStyle.GoldBorder, 36f + i * (statW + statGap), 352f, statW, 54f, 0.55f);
                    TextMeshProUGUI lab = MiniGameUiStyle.CreateText(box.transform, "Label", statLabels[i], 9f,
                        MiniGameUiStyle.Muted);
                    lab.fontStyle = FontStyles.Bold;
                    lab.alignment = TextAlignmentOptions.Center;
                    lab.characterSpacing = 0.8f;
                    MiniGameUiStyle.PlaceFixed(lab.gameObject, 2f, 5f, statW - 4f, 16f);
                    TextMeshProUGUI val = MiniGameUiStyle.CreateText(box.transform, "Value", "—", 17f,
                        MiniGameUiStyle.Text);
                    val.fontStyle = FontStyles.Bold;
                    val.alignment = TextAlignmentOptions.Center;
                    MiniGameUiStyle.PlaceFixed(val.gameObject, 4f, 22f, statW - 8f, 26f);
                    if (i == 0) _rouletteWinNumText = val;
                    else if (i == 1) _rouletteLastBetText = val;
                    else _rouletteTotalWinText = val;
                }

                // Orta: yeşil çuha ızgarası (tıklanabilir hücre katmanı ile)
                var feltObj = new GameObject("RouletteFelt", typeof(RectTransform), typeof(Image));
                feltObj.transform.SetParent(root, false);
                MiniGameUiStyle.PlaceFixed(feltObj, 392f, 8f, 680f, 362f);
                var feltImage = feltObj.GetComponent<Image>();
                feltImage.sprite = rouletteFeltSprite;
                feltImage.preserveAspect = true;
                feltImage.raycastTarget = false;
                feltImage.color = rouletteFeltSprite != null ? Color.white : MiniGameUiStyle.Felt;
                BuildRouletteCells(feltObj.transform);

                _rouletteInfoText = MiniGameUiStyle.CreateText(root, "RouletteInfoText",
                    "Pick a bet on the felt, then SPIN", 17f, MiniGameUiStyle.GoldBorder);
                _rouletteInfoText.fontStyle = FontStyles.Bold;
                _rouletteInfoText.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.PlaceFixed(_rouletteInfoText.gameObject, 392f, 378f, 680f, 28f);

                // Sağ: LAST NUMBERS dikey şeridi
                Image lastPanel = MiniGameUiStyle.CreatePanel(root, "LastNumbersPanel", MiniGameUiStyle.Header,
                    MiniGameUiStyle.GoldBorder, 1088f, 8f, 170f, 362f, 0.55f);
                TextMeshProUGUI lastTitle = MiniGameUiStyle.CreateText(lastPanel.transform, "LastNumbersTitle",
                    "LAST\nNUMBERS", 12f, MiniGameUiStyle.Gold);
                lastTitle.fontStyle = FontStyles.Bold;
                lastTitle.alignment = TextAlignmentOptions.Center;
                lastTitle.characterSpacing = 1.2f;
                MiniGameUiStyle.PlaceFixed(lastTitle.gameObject, 8f, 8f, 154f, 34f);
                for (int i = 0; i < MaxRouletteHistory; i++)
                {
                    var rowObj = new GameObject("HistoryRow" + i, typeof(RectTransform), typeof(Image));
                    rowObj.transform.SetParent(lastPanel.transform, false);
                    var rowImage = rowObj.AddComponent<Image>();
                    rowImage.color = new Color32(0x2C, 0x39, 0x49, 0xFF);
                    rowImage.raycastTarget = false;
                    MiniGameUiStyle.PlaceFixed(rowObj, 12f, 46f + i * 43f, 146f, 38f);
                    var row = new RouletteHistoryRow();
                    row.Root = rowObj;
                    row.Chip = chipBlankSprite != null
                        ? MiniGameUiStyle.CreateImage(rowObj.transform, "Chip", chipBlankSprite,
                            MiniGameUiStyle.RedPocket, 4f, 4f, 30f, 30f)
                        : MiniGameUiStyle.CreatePanel(rowObj.transform, "Chip", MiniGameUiStyle.RedPocket,
                            MiniGameUiStyle.GoldBorder, 4f, 4f, 30f, 30f, 0.4f);
                    row.Number = MiniGameUiStyle.CreateText(row.Chip.transform, "Number", "0", 13f, Color.white);
                    row.Number.fontStyle = FontStyles.Bold;
                    row.Number.alignment = TextAlignmentOptions.Center;
                    MiniGameUiStyle.Stretch(row.Number.rectTransform, 0f, 0f);
                    row.ColorName = MiniGameUiStyle.CreateText(rowObj.transform, "ColorName", "", 12f,
                        MiniGameUiStyle.Muted);
                    row.ColorName.fontStyle = FontStyles.Bold;
                    row.ColorName.alignment = TextAlignmentOptions.Left;
                    MiniGameUiStyle.PlaceFixed(row.ColorName.gameObject, 40f, 9f, 102f, 20f);
                    rowObj.SetActive(false);
                    _rouletteHistoryRows.Add(row);
                }
            }
            else
            {
                _rouletteInfoText = UiLookup.FindText(root, "RouletteInfoText");
                _rouletteCenterText = UiLookup.FindText(root, "RoulettePocketText");
                _rouletteWinNumText = UiLookup.FindText(root, "RouletteStat0/Value");
                _rouletteLastBetText = UiLookup.FindText(root, "RouletteStat1/Value");
                _rouletteTotalWinText = UiLookup.FindText(root, "RouletteStat2/Value");
            }
            RefreshRoulette(null);
        }

        private void BuildRouletteCells(Transform felt)
        {
            var cellsRoot = new GameObject("FeltCellsRoot", typeof(RectTransform));
            cellsRoot.transform.SetParent(felt, false);
            var rootRect = cellsRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Çuha sprite'ı 1240x660 tasarım koordinatlarıyla birebir eşleşir
            // (ui_roulette_felt_a.png: 0 hücresi x24..82 y60..432, sayılar
            // x82..1162 y60..432 12x3, 2to1 x1162..1216, düzineler y432..492,
            // dış bahisler y492..552).
            const float designW = 1240f;
            const float designH = 660f;

            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "straight:0", 24f, 60f, 82f, 432f);
            for (int col = 0; col < 12; col++)
            {
                for (int row = 0; row < 3; row++)
                {
                    int num = col * 3 + (3 - row);
                    float x0 = 82f + col * 90f;
                    float y0 = 60f + row * 124f;
                    AddRouletteCell(felt, cellsRoot.transform, designW, designH,
                        "straight:" + num, x0 + 1f, y0 + 1f, x0 + 89f, y0 + 123f);
                }
            }
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "column3", 1162f, 60f, 1216f, 184f);
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "column2", 1162f, 184f, 1216f, 308f);
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "column1", 1162f, 308f, 1216f, 432f);
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "dozen1", 82f, 432f, 442f, 492f);
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "dozen2", 442f, 432f, 802f, 492f);
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "dozen3", 802f, 432f, 1162f, 492f);
            float cw = (1216f - 24f) / 6f;
            string[] outside = { "low", "even", "red", "black", "odd", "high" };
            for (int i = 0; i < outside.Length; i++)
            {
                AddRouletteCell(felt, cellsRoot.transform, designW, designH, outside[i],
                    24f + i * cw + 1f, 493f, 24f + (i + 1) * cw - 1f, 551f);
            }
        }

        private void AddRouletteCell(Transform felt, Transform parent, float designW, float designH,
            string code, float x0, float y0, float x1, float y1)
        {
            var obj = new GameObject("Cell_" + code.Replace(":", "_"), typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(x0 / designW, 1f - y1 / designH);
            rect.anchorMax = new Vector2(x1 / designW, 1f - y0 / designH);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = obj.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.001f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.None;
            string captured = code;
            button.onClick.AddListener(delegate
            {
                if (_host != null) _host.OnRouletteBetSelected(captured);
                RefreshRouletteSelection();
            });

            var highlightObj = new GameObject("Highlight", typeof(RectTransform), typeof(Image));
            highlightObj.transform.SetParent(obj.transform, false);
            var highlightRect = highlightObj.GetComponent<RectTransform>();
            highlightRect.anchorMin = Vector2.zero;
            highlightRect.anchorMax = Vector2.one;
            highlightRect.offsetMin = new Vector2(1f, 1f);
            highlightRect.offsetMax = new Vector2(-1f, -1f);
            var highlight = highlightObj.GetComponent<Image>();
            highlight.color = new Color(MiniGameUiStyle.Gold.r, MiniGameUiStyle.Gold.g, MiniGameUiStyle.Gold.b, 0f);
            highlight.raycastTarget = false;

            Image chip = null;
            if (chipBlankSprite != null)
            {
                var chipObj = new GameObject("ChipMarker", typeof(RectTransform), typeof(Image));
                chipObj.transform.SetParent(obj.transform, false);
                chip = chipObj.GetComponent<Image>();
                chip.sprite = chipBlankSprite;
                chip.color = new Color32(0xF6, 0xC3, 0x4E, 0xFF);
                chip.raycastTarget = false;
                var chipRect = chipObj.GetComponent<RectTransform>();
                chipRect.anchorMin = new Vector2(0.5f, 0.5f);
                chipRect.anchorMax = new Vector2(0.5f, 0.5f);
                chipRect.pivot = new Vector2(0.5f, 0.5f);
                chipRect.sizeDelta = new Vector2(26f, 26f);
                chipRect.anchoredPosition = Vector2.zero;
                chipObj.SetActive(false);
            }
            _rouletteCells.Add(new RouletteCellRef { Code = code, Highlight = highlight, Chip = chip });
        }

        private void RefreshRoulette(RouletteSession session)
        {
            if (_rouletteRoot == null || !_rouletteRoot.activeSelf) return;
            if (session != _rouletteSessionRef)
            {
                _rouletteSessionRef = session;
                _rouletteHistory.Clear();
                _lastPocketSeen = "";
                _rouletteLastNet = 0;
            }
            string pocket = session != null ? session.LastPocketLabel : "";
            string colorLabel = MiniGameVisualPlanner.RoulettePocketColorLabel(pocket);
            if (session != null && !string.IsNullOrEmpty(pocket) && pocket != _lastPocketSeen)
            {
                _lastPocketSeen = pocket;
                _rouletteHistory.Insert(0, pocket);
                if (_rouletteHistory.Count > MaxRouletteHistory)
                    _rouletteHistory.RemoveAt(_rouletteHistory.Count - 1);
            }
            if (session != null && session.State == MiniGameSessionState.Resolved && session.Result != null)
            {
                _rouletteLastNet = session.Result.NetProfit;
            }
            UiLookup.SetText(_rouletteCenterText, string.IsNullOrEmpty(pocket) ? "—" : pocket);
            if (_rouletteWinNumText != null)
            {
                _rouletteWinNumText.text = string.IsNullOrEmpty(pocket) ? "—" : pocket;
                _rouletteWinNumText.color = PocketColor(pocket);
                if (_rouletteWinNumText.color.r < 0.3f && _rouletteWinNumText.color.g < 0.3f)
                    _rouletteWinNumText.color = MiniGameUiStyle.Text;
            }
            string bet = session != null && !string.IsNullOrEmpty(session.CurrentBetType)
                ? session.CurrentBetType : "";
            if (string.IsNullOrEmpty(bet) && _host != null) bet = _host.SelectedRouletteBetCode;
            string betLabel = BetDisplayLabel(bet);
            if (_rouletteLastBetText != null) _rouletteLastBetText.text = string.IsNullOrEmpty(betLabel) ? "—" : betLabel;
            if (_rouletteTotalWinText != null)
            {
                _rouletteTotalWinText.text = _rouletteLastNet > 0
                    ? HudTextFormatter.FormatSignedCash(_rouletteLastNet)
                    : (_rouletteLastNet < 0 ? HudTextFormatter.FormatSignedCash(_rouletteLastNet) : "—");
                _rouletteTotalWinText.color = _rouletteLastNet > 0 ? MiniGameUiStyle.SuccessText
                    : (_rouletteLastNet < 0 ? MiniGameUiStyle.DangerText : MiniGameUiStyle.Text);
            }
            if (_rouletteInfoText != null)
            {
                _rouletteInfoText.text = string.IsNullOrEmpty(betLabel)
                    ? "Pick a bet on the felt, then SPIN"
                    : "BET: " + betLabel + "  ·  " + OddsLabel(bet);
            }
            RefreshRouletteSelection();
            RefreshRouletteHistory();
        }

        public void RefreshRouletteSelection()
        {
            if (_rouletteRoot == null || !_rouletteRoot.activeSelf) return;
            string code = "";
            var roulette = _host != null ? _host.ActiveSession as RouletteSession : null;
            if (roulette != null && !string.IsNullOrEmpty(roulette.CurrentBetType)) code = roulette.CurrentBetType;
            if (string.IsNullOrEmpty(code) && _host != null) code = _host.SelectedRouletteBetCode;
            code = NormalizeBetCode(code);
            for (int i = 0; i < _rouletteCells.Count; i++)
            {
                RouletteCellRef cell = _rouletteCells[i];
                bool selected = cell.Code == code;
                if (cell.Highlight != null)
                {
                    cell.Highlight.color = new Color(MiniGameUiStyle.Gold.r, MiniGameUiStyle.Gold.g,
                        MiniGameUiStyle.Gold.b, selected ? 0.38f : 0f);
                }
                if (cell.Chip != null) cell.Chip.gameObject.SetActive(selected);
            }
        }

        private void RefreshRouletteHistory()
        {
            for (int i = 0; i < _rouletteHistoryRows.Count; i++)
            {
                RouletteHistoryRow row = _rouletteHistoryRows[i];
                bool show = i < _rouletteHistory.Count;
                if (row.Root != null) row.Root.SetActive(show);
                if (!show) continue;
                string pocket = _rouletteHistory[i];
                Color color = PocketColor(pocket);
                if (row.Chip != null) row.Chip.color = color;
                if (row.Number != null) row.Number.text = pocket;
                if (row.ColorName != null)
                {
                    string token = MiniGameVisualPlanner.RoulettePocketColorLabel(pocket);
                    row.ColorName.text = token.ToUpperInvariant();
                    row.ColorName.color = token == "red" ? MiniGameUiStyle.DangerText
                        : token == "green" ? MiniGameUiStyle.SuccessText : MiniGameUiStyle.Text;
                }
            }
        }

        private static string NormalizeBetCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return "";
            string value = code.Trim().ToLowerInvariant();
            int number;
            if (int.TryParse(value, out number) && number >= 0 && number <= 36)
                return "straight:" + number.ToString();
            if (value == "00") return "straight:00";
            return value;
        }

        private static string BetDisplayLabel(string betCode)
        {
            string code = NormalizeBetCode(betCode);
            if (string.IsNullOrEmpty(code)) return "";
            if (code.StartsWith("straight:")) return "NUMBER " + code.Substring("straight:".Length);
            switch (code)
            {
                case "low": return "1-18";
                case "high": return "19-36";
                case "dozen1": return "1st 12";
                case "dozen2": return "2nd 12";
                case "dozen3": return "3rd 12";
                case "column1": return "COLUMN 1";
                case "column2": return "COLUMN 2";
                case "column3": return "COLUMN 3";
                default: return code.ToUpperInvariant();
            }
        }

        private static string OddsLabel(string betCode)
        {
            string code = NormalizeBetCode(betCode);
            if (string.IsNullOrEmpty(code)) return "";
            if (code.StartsWith("straight:")) return "PAYS 35:1";
            if (code.StartsWith("dozen") || code.StartsWith("column")) return "PAYS 2:1";
            return "PAYS 1:1";
        }

        private static Color PocketColor(string pocketLabel)
        {
            string token = MiniGameVisualPlanner.RoulettePocketColorLabel(pocketLabel);
            if (token == "red") return MiniGameUiStyle.RedPocket;
            if (token == "green") return MiniGameUiStyle.GreenPocket;
            return MiniGameUiStyle.BlackPocket;
        }

        // ---------------------------------------------------------------- Slot

        private void EnsureSlotRoot()
        {
            _slotRoot = FindOrCreateRoot("SlotVisualRoot");
            Transform root = _slotRoot.transform;
            if (root.Find("Reel0") == null)
            {
                // Sol: ödeme tablosu kartı
                Image paytable = MiniGameUiStyle.CreatePanel(root, "PaytableCard", MiniGameUiStyle.Header,
                    MiniGameUiStyle.GoldBorder, 24f, 16f, 286f, 384f, 0.55f);
                TextMeshProUGUI payTitle = MiniGameUiStyle.CreateText(paytable.transform, "PaytableTitle",
                    "PAYTABLE", 18f, MiniGameUiStyle.Gold);
                payTitle.fontStyle = FontStyles.Bold;
                payTitle.alignment = TextAlignmentOptions.Center;
                payTitle.characterSpacing = 1.5f;
                MiniGameUiStyle.PlaceFixed(payTitle.gameObject, 8f, 12f, 270f, 28f);
                string[] symbolIds = { "seven", "bar", "bell", "lemon", "cherry", "diamond" };
                string[] labels = { "7 · 7 · 7", "BAR", "BELL", "LEMON", "CHERRY", "DIAMOND" };
                string[] payouts = { "x120", "x50", "x20", "x12", "x8", "x800" };
                for (int i = 0; i < symbolIds.Length; i++)
                {
                    float rowY = 52f + i * 48f;
                    MiniGameUiStyle.CreatePanel(paytable.transform, "PayRow" + i, MiniGameUiStyle.Row,
                        MiniGameUiStyle.GoldBorder, 12f, rowY, 262f, 40f, 0.25f);
                    Sprite sym = ResolveSlotSymbol(symbolIds[i]);
                    if (sym != null)
                    {
                        MiniGameUiStyle.CreateImage(paytable.transform, "PayIcon" + i, sym, Color.white,
                            18f, rowY + 4f, 32f, 32f, true);
                    }
                    TextMeshProUGUI label = MiniGameUiStyle.CreateText(paytable.transform, "PayLabel" + i,
                        labels[i], 14f, MiniGameUiStyle.Text);
                    label.fontStyle = FontStyles.Bold;
                    label.alignment = TextAlignmentOptions.Left;
                    MiniGameUiStyle.PlaceFixed(label.gameObject, sym != null ? 56f : 20f, rowY + 9f, 120f, 24f);
                    TextMeshProUGUI pay = MiniGameUiStyle.CreateText(paytable.transform, "PayValue" + i,
                        payouts[i], 15f, MiniGameUiStyle.Gold);
                    pay.fontStyle = FontStyles.Bold;
                    pay.alignment = TextAlignmentOptions.Right;
                    MiniGameUiStyle.PlaceFixed(pay.gameObject, 168f, rowY + 9f, 96f, 24f);
                }

                // Orta: slot kabini (1200x1300) + 3 makara sembolü
                const float cabX = 464f;
                const float cabY = 0f;
                const float cabW = 384f;
                const float cabH = 416f;
                Image cabinet = MiniGameUiStyle.CreateImage(root, "SlotCabinet", slotCabinetSprite,
                    slotCabinetSprite != null ? Color.white : new Color32(0x66, 0x27, 0x25, 0xFF),
                    cabX, cabY, cabW, cabH, slotCabinetSprite != null);

                float[] reelCentersX = { 285f / 1200f, 600f / 1200f, 915f / 1200f };
                const float reelCenterY = 545f / 1300f;
                for (int i = 0; i < 3; i++)
                {
                    var reelObj = new GameObject("Reel" + i, typeof(RectTransform), typeof(Image));
                    reelObj.transform.SetParent(root, false);
                    var reelImage = reelObj.GetComponent<Image>();
                    reelImage.preserveAspect = true;
                    reelImage.raycastTarget = false;
                    var reelRect = reelObj.GetComponent<RectTransform>();
                    reelRect.anchorMin = new Vector2(0f, 1f);
                    reelRect.anchorMax = new Vector2(0f, 1f);
                    reelRect.pivot = new Vector2(0.5f, 0.5f);
                    float centerX = cabX + cabW * reelCentersX[i];
                    float centerY = cabY + cabH * reelCenterY;
                    reelRect.anchoredPosition = new Vector2(centerX, -centerY);
                    reelRect.sizeDelta = new Vector2(88f, 88f);
                    _reelImages.Add(reelImage);
                    var label = MiniGameUiStyle.CreateText(reelObj.transform, "SymbolText", "•", 22f,
                        MiniGameUiStyle.Ink);
                    label.fontStyle = FontStyles.Bold;
                    label.alignment = TextAlignmentOptions.Center;
                    MiniGameUiStyle.Stretch(label.rectTransform, 2f, 2f);
                    _reelLabels.Add(label);
                }

                // Sağ: sonuç/bilgi kartı
                Image info = MiniGameUiStyle.CreatePanel(root, "SlotInfoCard", MiniGameUiStyle.Header,
                    MiniGameUiStyle.GoldBorder, 880f, 16f, 408f, 384f, 0.55f);
                TextMeshProUGUI infoTitle = MiniGameUiStyle.CreateText(info.transform, "SlotTitle",
                    "LUCKY SLOTS", 24f, MiniGameUiStyle.Gold);
                infoTitle.fontStyle = FontStyles.Bold;
                infoTitle.alignment = TextAlignmentOptions.Center;
                infoTitle.characterSpacing = 2f;
                MiniGameUiStyle.PlaceFixed(infoTitle.gameObject, 12f, 18f, 384f, 34f);

                CreateSlotInfoRow(info.transform, "WIN", 74f, MiniGameUiStyle.SuccessText, out _slotWinText);
                CreateSlotInfoRow(info.transform, "BET", 146f, MiniGameUiStyle.Gold, out _slotBetText);
                _slotInfoText = MiniGameUiStyle.CreateText(info.transform, "SlotInfoText",
                    "Choose a bet and press SPIN", 19f, MiniGameUiStyle.Text);
                _slotInfoText.fontStyle = FontStyles.Bold;
                _slotInfoText.alignment = TextAlignmentOptions.Center;
                _slotInfoText.textWrappingMode = TextWrappingModes.Normal;
                MiniGameUiStyle.PlaceFixed(_slotInfoText.gameObject, 20f, 250f, 368f, 86f);
            }
            else
            {
                _slotInfoText = UiLookup.FindText(root, "SlotInfoText");
                _slotWinText = UiLookup.FindText(root, "SlotWinValue");
                _slotBetText = UiLookup.FindText(root, "SlotBetValue");
                _reelImages.Clear();
                _reelLabels.Clear();
                for (int i = 0; i < 3; i++)
                {
                    Transform reel = UiLookup.FindChild(root, "Reel" + i);
                    if (reel == null) continue;
                    _reelImages.Add(reel.GetComponent<Image>());
                    _reelLabels.Add(UiLookup.FindText(reel, "SymbolText"));
                }
            }
            RefreshSlot(null);
        }

        private static void CreateSlotInfoRow(Transform parent, string label, float top, Color valueColor,
            out TextMeshProUGUI valueText)
        {
            Image row = MiniGameUiStyle.CreatePanel(parent, "SlotRow" + label, MiniGameUiStyle.Row,
                MiniGameUiStyle.GoldBorder, 20f, top, 368f, 56f, 0.25f);
            TextMeshProUGUI lab = MiniGameUiStyle.CreateText(row.transform, "Label", label, 15f,
                MiniGameUiStyle.Muted);
            lab.fontStyle = FontStyles.Bold;
            lab.characterSpacing = 1.5f;
            lab.alignment = TextAlignmentOptions.Left;
            MiniGameUiStyle.PlaceFixed(lab.gameObject, 14f, 16f, 110f, 24f);
            valueText = MiniGameUiStyle.CreateText(row.transform, "Slot" + label + "Value", "—", 26f, valueColor);
            valueText.fontStyle = FontStyles.Bold;
            valueText.alignment = TextAlignmentOptions.Right;
            MiniGameUiStyle.PlaceFixed(valueText.gameObject, 120f, 10f, 234f, 36f);
        }

        private Sprite ResolveSlotSymbol(string symbolId)
        {
            if (slotSymbolSprites == null || slotSymbolSprites.Length == 0 || string.IsNullOrEmpty(symbolId))
                return null;
            string id = symbolId.ToLowerInvariant();
            int index;
            if (id.Contains("cherry")) index = 0;
            else if (id.Contains("lemon")) index = 1;
            else if (id.Contains("bell")) index = 2;
            else if (id.Contains("bar")) index = 3;
            else if (id.Contains("seven") || id == "7") index = 4;
            else if (id.Contains("diamond")) index = 5;
            else return null;
            return index < slotSymbolSprites.Length ? slotSymbolSprites[index] : null;
        }

        private void RefreshSlot(SlotSession session)
        {
            if (_slotRoot == null || !_slotRoot.activeSelf) return;
            bool winning = session != null && MiniGameVisualPlanner.SlotIsWinningLine(session.ReelSymbolIds);
            string[] sample = { "cherry", "seven", "bell" };
            bool hasReels = session != null && session.ReelSymbolIds != null && session.ReelSymbolIds.Count >= 3;
            for (int i = 0; i < _reelImages.Count; i++)
            {
                string symbol = hasReels ? session.ReelSymbolIds[i] : sample[i % sample.Length];
                Sprite sprite = ResolveSlotSymbol(symbol);
                if (_reelImages[i] != null)
                {
                    _reelImages[i].sprite = sprite;
                    _reelImages[i].color = sprite != null ? Color.white : SymbolColor(symbol);
                }
                if (i < _reelLabels.Count && _reelLabels[i] != null)
                {
                    _reelLabels[i].text = sprite != null ? "" : SymbolLabel(symbol);
                    _reelLabels[i].color = MiniGameUiStyle.Cream;
                }
            }
            if (_slotWinText != null)
            {
                int win = session != null && session.Result != null ? Math.Max(0, session.Result.GrossPayout) : 0;
                _slotWinText.text = win > 0 ? HudTextFormatter.FormatCash(win) : "$0";
                _slotWinText.color = win > 0 ? MiniGameUiStyle.SuccessText : MiniGameUiStyle.Text;
            }
            if (_slotBetText != null)
            {
                _slotBetText.text = session != null ? HudTextFormatter.FormatCash(session.Bet) : "—";
            }
            if (_slotInfoText != null)
            {
                _slotInfoText.text = winning ? "THREE OF A KIND!" : (hasReels ? "SPIN AGAIN OR CHANGE BET" : "Choose a bet and press SPIN");
                _slotInfoText.color = winning ? MiniGameUiStyle.Gold : MiniGameUiStyle.Text;
            }
        }

        private static string SymbolLabel(string symbolId)
        {
            if (string.IsNullOrEmpty(symbolId)) return "•";
            string id = symbolId.ToLowerInvariant();
            if (id.Contains("seven")) return "7";
            if (id.Contains("cherry")) return "CH";
            if (id.Contains("lemon")) return "LE";
            if (id.Contains("bell")) return "BE";
            if (id.Contains("bar")) return "BAR";
            if (id.Contains("diamond")) return "DI";
            return symbolId.ToUpperInvariant();
        }

        private static Color SymbolColor(string symbolId)
        {
            string token = MiniGameVisualPlanner.SlotSymbolColorToken(symbolId);
            switch (token)
            {
                case "gold": return new Color(0.9f, 0.68f, 0.2f, 1f);
                case "amber": return new Color(0.9f, 0.55f, 0.15f, 1f);
                case "cyan": return new Color(0.2f, 0.65f, 0.8f, 1f);
                case "red": return new Color(0.75f, 0.18f, 0.2f, 1f);
                case "yellow": return new Color(0.9f, 0.82f, 0.25f, 1f);
                case "navy": return new Color(0.16f, 0.2f, 0.45f, 1f);
                case "purple": return new Color(0.55f, 0.3f, 0.75f, 1f);
                case "orange": return new Color(0.9f, 0.5f, 0.18f, 1f);
                case "green": return new Color(0.25f, 0.65f, 0.3f, 1f);
                case "blue": return new Color(0.25f, 0.4f, 0.8f, 1f);
                default: return new Color(0.45f, 0.45f, 0.48f, 1f);
            }
        }

        // ---------------------------------------------------------------- bahis fişleri

        private void EnsureBetChips(Transform panelRoot)
        {
            _betChipsRoot = UiLookup.FindChild(panelRoot, "BetRailCard/BetChipsRoot");
            if (_betChipsRoot == null) _betChipsRoot = UiLookup.FindChild(panelRoot, "BetChipsRoot");
            if (_betChipsRoot == null)
            {
                var chipsObj = new GameObject("BetChipsRoot", typeof(RectTransform));
                chipsObj.transform.SetParent(panelRoot, false);
                MiniGameUiStyle.PlaceFixed(chipsObj, 182f, 596f, 590f, 46f);
                _betChipsRoot = chipsObj.transform;
            }
            _maxBetText = UiLookup.FindText(panelRoot, "MaxBetText");

            if (UiLookup.FindChild(_betChipsRoot, "BetChip10Button") == null)
            {
                float x = 0f;
                x = MakeStepButton(_betChipsRoot, "BetMinusButton", "−", x,
                    delegate { if (_host != null) _host.OnBetStepClicked(-10); }) + 8f;
                int[] denominations = MiniGameVisualPlanner.BetChipDenominations;
                for (int i = 0; i < denominations.Length; i++)
                {
                    int amount = denominations[i];
                    x = MakeChipButton(_betChipsRoot, "BetChip" + amount + "Button", "$" + amount, x, ChipColor(amount),
                        delegate { if (_host != null) _host.OnBetChipClicked(amount); }) + 8f;
                }
                x = MakeStepButton(_betChipsRoot, "BetPlusButton", "+", x,
                    delegate { if (_host != null) _host.OnBetStepClicked(10); });
            }
        }

        private static Color ChipColor(int amount)
        {
            if (amount <= 10) return new Color(0.29f, 0.44f, 0.65f, 1f);
            if (amount <= 25) return new Color(0.72f, 0.25f, 0.23f, 1f);
            if (amount <= 50) return new Color(0.25f, 0.48f, 0.32f, 1f);
            if (amount <= 100) return new Color(0.13f, 0.15f, 0.19f, 1f);
            return new Color(0.55f, 0.32f, 0.66f, 1f);
        }

        private float MakeChipButton(Transform parent, string name, string label, float x, Color color, Action onClick)
        {
            const float size = 44f;
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            MiniGameUiStyle.PlaceFixed(obj, x, 1f, size, size);
            var image = obj.GetComponent<Image>();
            if (chipBlankSprite != null)
            {
                image.sprite = chipBlankSprite;
                image.color = color;
            }
            else
            {
                image.color = color;
            }
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f),
                pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            obj.AddComponent<Theme.UiButtonHover>();
            TextMeshProUGUI text = MiniGameUiStyle.CreateText(obj.transform, "Label", label, 13f, Color.white);
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            MiniGameUiStyle.Stretch(text.rectTransform, 2f, 2f);
            if (onClick != null) button.onClick.AddListener(delegate { onClick(); });
            return x + size;
        }

        private float MakeStepButton(Transform parent, string name, string label, float x, Action onClick)
        {
            const float width = 38f;
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            obj.transform.SetParent(parent, false);
            MiniGameUiStyle.PlaceFixed(obj, x, 2f, width, 42f);
            var image = obj.GetComponent<Image>();
            image.color = MiniGameUiStyle.Row;
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(MiniGameUiStyle.GoldBorder.r, MiniGameUiStyle.GoldBorder.g,
                MiniGameUiStyle.GoldBorder.b, 0.7f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            TextMeshProUGUI text = MiniGameUiStyle.CreateText(obj.transform, "Label", label, 22f, MiniGameUiStyle.Text);
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            MiniGameUiStyle.Stretch(text.rectTransform, 0f, 0f);
            if (onClick != null) button.onClick.AddListener(delegate { onClick(); });
            return x + width;
        }

        // ---------------------------------------------------------------- ortak kurulum

        private GameObject FindOrCreateRoot(string name)
        {
            Transform found = _visualRoot != null ? _visualRoot.Find(name) : null;
            if (found != null) return found.gameObject;
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(_visualRoot, false);
            MiniGameUiStyle.Stretch(obj.GetComponent<RectTransform>(), 0f, 0f);
            return obj;
        }

        private static void CollectSlots(Transform row, List<CardSlot> slots)
        {
            slots.Clear();
            if (row == null) return;
            for (int i = 0; i < row.childCount; i++)
            {
                Transform child = row.GetChild(i);
                var slot = new CardSlot();
                slot.Root = child.gameObject;
                slot.Image = child.GetComponent<Image>();
                slot.Label = UiLookup.FindText(child, "CardLabel");
                slots.Add(slot);
            }
        }
    }
}
