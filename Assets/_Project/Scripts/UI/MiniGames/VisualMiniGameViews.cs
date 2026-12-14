using System;
using System.Collections.Generic;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Mekân mini oyunlarının görsel masa katmanı (UX-C / P5, H-10):
    /// Hi-Lo kartı, blackjack el kartları (delikli kart arkada), rulet çarkı +
    /// sonuç vurgusu, slot makaraları (renkli blok + sembol metni) ve bahis fişi rayı.
    /// Kararların saf kısmı MiniGameVisualPlanner'dadır; bu sınıf yalnızca çizer.
    /// Öğeler SceneBuilder şablonunda yoksa host açılışında kodla kurulur (EnsureElements).
    /// </summary>
    public class VisualMiniGameViews : MonoBehaviour
    {
        private const int MaxHandSlots = 7;

        private MiniGamePlayerHost _host;
        private Transform _visualRoot;
        private Transform _betChipsRoot;
        private TextMeshProUGUI _maxBetText;

        private GameObject _hiLoRoot;
        private TextMeshProUGUI _hiLoInfoText;

        private GameObject _blackjackRoot;
        private TextMeshProUGUI _dealerLabel;
        private TextMeshProUGUI _playerLabel;
        private readonly List<CardSlot> _dealerSlots = new List<CardSlot>();
        private readonly List<CardSlot> _playerSlots = new List<CardSlot>();

        private GameObject _rouletteRoot;
        private readonly List<RectTransform> _wheelSegments = new List<RectTransform>();
        private Image _wheelMarker;
        private TextMeshProUGUI _rouletteCenterText;
        private TextMeshProUGUI _rouletteInfoText;

        private GameObject _slotRoot;
        private readonly List<Image> _reelImages = new List<Image>();
        private readonly List<TextMeshProUGUI> _reelLabels = new List<TextMeshProUGUI>();
        private TextMeshProUGUI _slotInfoText;

        private bool _ensured;

        // H-16: büyük kazançta kısa ölçek nabzı.
        private const float PulseDurationSeconds = 0.45f;
        private float _pulseElapsed = PulseDurationSeconds;

        private class CardSlot
        {
            public GameObject Root;
            public Image Image;
            public TextMeshProUGUI Label;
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
            float scale = 1f + 0.07f * Mathf.Sin(t * Mathf.PI);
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
                PlaceFixed(visualObj, 200f, 495f, 720f, 160f);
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
                UiLookup.SetText(_hiLoInfoText, "Card is on the left.");
                return;
            }

            ShowForKind(session.Kind);
            var hiLo = session as HiLoSession;
            if (hiLo != null)
            {
                UiLookup.SetText(_hiLoInfoText,
                    "Multiplier x" + hiLo.CurrentMultiplier.ToString("0.00"));
                return;
            }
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
            if (_hiLoRoot.transform.Find("HiLoInfoText") == null)
            {
                _hiLoInfoText = MakeText(_hiLoRoot.transform, "HiLoInfoText", "Card is on the left.", 26f);
                PlaceFixed(_hiLoInfoText.gameObject, 0f, 55f, 720f, 44f);
                _hiLoInfoText.alignment = TextAlignmentOptions.Center;
            }
            else
            {
                _hiLoInfoText = UiLookup.FindText(_hiLoRoot.transform, "HiLoInfoText");
            }
        }

        // ---------------------------------------------------------------- Blackjack

        private void EnsureBlackjackRoot()
        {
            _blackjackRoot = FindOrCreateRoot("BlackjackVisualRoot");
            Transform root = _blackjackRoot.transform;
            if (root.Find("DealerCardsRoot") == null)
            {
                _dealerLabel = MakeText(root, "DealerHandLabel", "Dealer", 22f);
                PlaceFixed(_dealerLabel.gameObject, 0f, 0f, 360f, 28f);
                var dealerRow = CreateRow(root, "DealerCardsRoot", 0f, 28f);
                for (int i = 0; i < MaxHandSlots; i++) _dealerSlots.Add(CreateCardSlot(dealerRow, i));

                _playerLabel = MakeText(root, "PlayerHandLabel", "You", 22f);
                PlaceFixed(_playerLabel.gameObject, 0f, 94f, 360f, 28f);
                var playerRow = CreateRow(root, "PlayerCardsRoot", 0f, 122f);
                for (int i = 0; i < MaxHandSlots; i++) _playerSlots.Add(CreateCardSlot(playerRow, i));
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
            for (int i = 0; i < session.PlayerHand.Count && i < _playerSlots.Count; i++)
                FillCardSlot(_playerSlots[i], session.PlayerHand[i]);

            if (session.IsDealerHoleHidden)
            {
                UiLookup.SetText(_dealerLabel, "Dealer");
                if (_dealerSlots.Count > 0) FillCardSlot(_dealerSlots[0], session.DealerUpCard);
                if (_dealerSlots.Count > 1) FillBackSlot(_dealerSlots[1]);
            }
            else
            {
                UiLookup.SetText(_dealerLabel, "Dealer: " + session.DealerEvaluation.Total);
                for (int i = 0; i < session.DealerHand.Count && i < _dealerSlots.Count; i++)
                    FillCardSlot(_dealerSlots[i], session.DealerHand[i]);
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
                slot.Image.color = sprite != null ? Color.white : new Color(0.93f, 0.91f, 0.85f, 1f);
            }
            if (slot.Label != null)
            {
                slot.Label.text = sprite != null ? "" : CardLabel(card);
                slot.Label.color = (card.Suit == Suit.Hearts || card.Suit == Suit.Diamonds)
                    ? new Color(0.75f, 0.12f, 0.12f, 1f)
                    : new Color(0.12f, 0.12f, 0.18f, 1f);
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

        private static string CardLabel(CardState card)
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

        // ---------------------------------------------------------------- Rulet

        private void EnsureRouletteRoot()
        {
            _rouletteRoot = FindOrCreateRoot("RouletteVisualRoot");
            Transform root = _rouletteRoot.transform;
            if (root.Find("WheelRoot") == null)
            {
                var wheelObj = new GameObject("WheelRoot", typeof(RectTransform));
                wheelObj.transform.SetParent(root, false);
                PlaceFixed(wheelObj, 0f, 5f, 150f, 150f);
                Transform wheel = wheelObj.transform;

                var disc = new GameObject("WheelDisc", typeof(RectTransform), typeof(Image));
                disc.transform.SetParent(wheel, false);
                StretchInset(disc.GetComponent<RectTransform>(), 8f);
                disc.GetComponent<Image>().color = new Color(0.16f, 0.1f, 0.08f, 1f);

                int count = MiniGameVisualPlanner.RouletteWheelSegmentCount;
                for (int i = 0; i < count; i++)
                {
                    string pocket = i < MiniGameVisualPlanner.EuropeanWheelOrder.Length
                        ? MiniGameVisualPlanner.EuropeanWheelOrder[i] : "00";
                    var segment = new GameObject("Pocket_" + pocket, typeof(RectTransform), typeof(Image));
                    segment.transform.SetParent(wheel, false);
                    var rect = segment.GetComponent<RectTransform>();
                    rect.anchorMin = new Vector2(0.5f, 0.5f);
                    rect.anchorMax = new Vector2(0.5f, 0.5f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.sizeDelta = new Vector2(15f, 30f);
                    float angle = i * 360f / count;
                    float radians = angle * Mathf.Deg2Rad;
                    rect.anchoredPosition = new Vector2(Mathf.Sin(radians) * 56f, Mathf.Cos(radians) * 56f);
                    rect.localRotation = Quaternion.Euler(0f, 0f, -angle);
                    segment.GetComponent<Image>().color = PocketColor(pocket);
                    _wheelSegments.Add(rect);
                }

                var marker = new GameObject("PocketMarker", typeof(RectTransform), typeof(Image));
                marker.transform.SetParent(wheel, false);
                var markerRect = marker.GetComponent<RectTransform>();
                markerRect.anchorMin = new Vector2(0.5f, 0.5f);
                markerRect.anchorMax = new Vector2(0.5f, 0.5f);
                markerRect.pivot = new Vector2(0.5f, 0.5f);
                markerRect.sizeDelta = new Vector2(20f, 20f);
                _wheelMarker = marker.GetComponent<Image>();
                _wheelMarker.color = new Color(1f, 0.82f, 0.25f, 1f);
                marker.SetActive(false);

                _rouletteCenterText = MakeText(wheel, "RoulettePocketText", "—", 26f);
                var centerRect = _rouletteCenterText.GetComponent<RectTransform>();
                centerRect.anchorMin = new Vector2(0.5f, 0.5f);
                centerRect.anchorMax = new Vector2(0.5f, 0.5f);
                centerRect.pivot = new Vector2(0.5f, 0.5f);
                centerRect.sizeDelta = new Vector2(64f, 36f);
                centerRect.anchoredPosition = Vector2.zero;
                _rouletteCenterText.alignment = TextAlignmentOptions.Center;

                _rouletteInfoText = MakeText(root, "RouletteInfoText", "Place a bet, then spin.", 26f);
                PlaceFixed(_rouletteInfoText.gameObject, 180f, 55f, 520f, 44f);
            }
            else
            {
                _rouletteInfoText = UiLookup.FindText(root, "RouletteInfoText");
                _rouletteCenterText = UiLookup.FindText(root, "RoulettePocketText");
                Transform wheel = UiLookup.FindChild(root, "WheelRoot");
                _wheelMarker = wheel != null ? UiLookup.FindImage(wheel, "PocketMarker") : null;
                _wheelSegments.Clear();
                if (wheel != null)
                {
                    for (int i = 0; i < wheel.childCount; i++)
                    {
                        var rect = wheel.GetChild(i) as RectTransform;
                        if (rect != null && rect.name.StartsWith("Pocket_")) _wheelSegments.Add(rect);
                    }
                }
            }
            RefreshRoulette(null);
        }

        private void RefreshRoulette(RouletteSession session)
        {
            if (_rouletteRoot == null || !_rouletteRoot.activeSelf) return;
            string pocket = session != null ? session.LastPocketLabel : "";
            int index = MiniGameVisualPlanner.RouletteWheelIndex(pocket);
            if (_wheelMarker != null)
            {
                bool show = index >= 0 && index < _wheelSegments.Count;
                _wheelMarker.gameObject.SetActive(show);
                if (show)
                {
                    _wheelMarker.transform.SetParent(_wheelSegments[index].parent, false);
                    _wheelMarker.rectTransform.anchoredPosition = _wheelSegments[index].anchoredPosition;
                    _wheelMarker.rectTransform.localRotation = Quaternion.identity;
                }
            }
            UiLookup.SetText(_rouletteCenterText, string.IsNullOrEmpty(pocket) ? "—" : pocket);
            string colorLabel = MiniGameVisualPlanner.RoulettePocketColorLabel(pocket);
            string bet = session != null && !string.IsNullOrEmpty(session.CurrentBetType) ? session.CurrentBetType : "—";
            UiLookup.SetText(_rouletteInfoText, string.IsNullOrEmpty(pocket)
                ? "Place a bet, then spin."
                : "Pocket " + pocket + " (" + colorLabel + ") · Bet: " + bet);
        }

        private static Color PocketColor(string pocketLabel)
        {
            string token = MiniGameVisualPlanner.RoulettePocketColorLabel(pocketLabel);
            if (token == "red") return new Color(0.72f, 0.14f, 0.14f, 1f);
            if (token == "green") return new Color(0.1f, 0.52f, 0.24f, 1f);
            return new Color(0.13f, 0.13f, 0.16f, 1f);
        }

        // ---------------------------------------------------------------- Slot

        private void EnsureSlotRoot()
        {
            _slotRoot = FindOrCreateRoot("SlotVisualRoot");
            Transform root = _slotRoot.transform;
            if (root.Find("Reel0") == null)
            {
                for (int i = 0; i < 3; i++)
                {
                    var reel = new GameObject("Reel" + i, typeof(RectTransform), typeof(Image));
                    reel.transform.SetParent(root, false);
                    PlaceFixed(reel, 30f + i * 150f, 20f, 120f, 120f);
                    var image = reel.GetComponent<Image>();
                    image.color = new Color(0.3f, 0.3f, 0.34f, 1f);
                    _reelImages.Add(image);
                    var label = MakeText(reel.transform, "SymbolText", "•", 26f);
                    StretchInset(label.GetComponent<RectTransform>(), 4f);
                    label.alignment = TextAlignmentOptions.Center;
                    _reelLabels.Add(label);
                }
                _slotInfoText = MakeText(root, "SlotInfoText", "", 26f);
                PlaceFixed(_slotInfoText.gameObject, 500f, 55f, 200f, 88f);
            }
            else
            {
                _slotInfoText = UiLookup.FindText(root, "SlotInfoText");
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

        private void RefreshSlot(SlotSession session)
        {
            if (_slotRoot == null || !_slotRoot.activeSelf) return;
            bool winning = session != null && MiniGameVisualPlanner.SlotIsWinningLine(session.ReelSymbolIds);
            for (int i = 0; i < _reelImages.Count; i++)
            {
                string symbol = session != null && session.ReelSymbolIds != null && i < session.ReelSymbolIds.Count
                    ? session.ReelSymbolIds[i] : "";
                if (_reelImages[i] != null)
                {
                    _reelImages[i].color = string.IsNullOrEmpty(symbol)
                        ? new Color(0.3f, 0.3f, 0.34f, 1f)
                        : winning ? new Color(0.95f, 0.78f, 0.25f, 1f) : SymbolColor(symbol);
                }
                if (i < _reelLabels.Count && _reelLabels[i] != null)
                {
                    _reelLabels[i].text = string.IsNullOrEmpty(symbol) ? "•" : symbol.ToUpperInvariant();
                }
            }
            UiLookup.SetText(_slotInfoText, winning ? "Three of a kind!" : "");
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
            _betChipsRoot = UiLookup.FindChild(panelRoot, "BetChipsRoot");
            if (_betChipsRoot == null)
            {
                var chipsObj = new GameObject("BetChipsRoot", typeof(RectTransform));
                chipsObj.transform.SetParent(panelRoot, false);
                PlaceFixed(chipsObj, 340f, 260f, 600f, 52f);
                _betChipsRoot = chipsObj.transform;
            }

            if (UiLookup.FindChild(_betChipsRoot, "BetChip10Button") == null)
            {
                float x = 0f;
                x = MakeChipButton(_betChipsRoot, "BetMinusButton", "−", x, new Color(0.4f, 0.3f, 0.2f, 1f),
                    delegate { if (_host != null) _host.OnBetStepClicked(-10); }) + 8f;
                int[] denominations = MiniGameVisualPlanner.BetChipDenominations;
                for (int i = 0; i < denominations.Length; i++)
                {
                    int amount = denominations[i];
                    x = MakeChipButton(_betChipsRoot, "BetChip" + amount + "Button", "$" + amount, x, ChipColor(amount),
                        delegate { if (_host != null) _host.OnBetChipClicked(amount); }) + 8f;
                }
                x = MakeChipButton(_betChipsRoot, "BetPlusButton", "+", x, new Color(0.4f, 0.3f, 0.2f, 1f),
                    delegate { if (_host != null) _host.OnBetStepClicked(10); }) + 8f;

                _maxBetText = MakeText(panelRoot, "MaxBetText", "Max $0", 22f);
                PlaceFixed(_maxBetText.gameObject, 800f, 272f, 130f, 32f);
            }
            else
            {
                _maxBetText = UiLookup.FindText(panelRoot, "MaxBetText");
            }
        }

        private static Color ChipColor(int amount)
        {
            if (amount <= 10) return new Color(0.2f, 0.55f, 0.3f, 1f);
            if (amount <= 25) return new Color(0.2f, 0.35f, 0.75f, 1f);
            if (amount <= 50) return new Color(0.8f, 0.25f, 0.25f, 1f);
            if (amount <= 100) return new Color(0.2f, 0.2f, 0.22f, 1f);
            return new Color(0.9f, 0.68f, 0.2f, 1f);
        }

        private static float MakeChipButton(Transform parent, string name, string label, float x, Color color, Action onClick)
        {
            float width = label.Length <= 1 ? 44f : 64f;
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            PlaceFixed(obj, x, 0f, width, 52f);
            var image = obj.GetComponent<Image>();
            image.color = color;
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            var text = MakeText(obj.transform, "Label", label, 22f);
            StretchInset(text.GetComponent<RectTransform>(), 2f);
            text.alignment = TextAlignmentOptions.Center;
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
            StretchInset(obj.GetComponent<RectTransform>(), 0f);
            return obj;
        }

        private static Transform CreateRow(Transform parent, string name, float x, float y)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            PlaceFixed(obj, x, y, 360f, 62f);
            return obj.transform;
        }

        private static CardSlot CreateCardSlot(Transform row, int index)
        {
            var obj = new GameObject("CardSlot" + index, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(row, false);
            PlaceFixed(obj, index * 52f, 0f, 46f, 62f);
            var slot = new CardSlot();
            slot.Root = obj;
            slot.Image = obj.GetComponent<Image>();
            slot.Image.color = new Color(0.93f, 0.91f, 0.85f, 1f);
            slot.Label = MakeText(obj.transform, "CardLabel", "", 18f);
            StretchInset(slot.Label.GetComponent<RectTransform>(), 2f);
            slot.Label.alignment = TextAlignmentOptions.Center;
            obj.SetActive(false);
            return slot;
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

        private static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.color = new Color(0.95f, 0.92f, 0.82f, 1f);
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = Mathf.Min(16f, size);
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        private static void PlaceFixed(GameObject obj, float x, float y, float width, float height)
        {
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void StretchInset(RectTransform rect, float inset)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }
    }
}
