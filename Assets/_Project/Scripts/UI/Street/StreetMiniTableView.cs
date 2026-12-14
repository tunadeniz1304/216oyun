using System;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Sokak mini masası (H-03/H-06/H-07/H-09): ortalanmış modal masa; oyuna göre
    /// açık kart + sıradaki kartın arkası (Hi-Lo), iki zar (barbut), üç kupa
    /// (üç kâğıt, basit karıştırma tween'iyle) veya iki kart (yüksek kart)
    /// görselleşir. Oturum mantığı StreetPlayPanel'dedir; bu görünüm yalnızca
    /// sprite/metin durumunu boyar ve tahmin seçimlerini yayımlar.
    /// Kart dizisi: suit sırası Spades,Hearts,Diamonds,Clubs × rütbe 1..13
    /// (SceneBuilder, Art/Cards dosya adlarından bu sırayla doldurur).
    /// </summary>
    public class StreetMiniTableView : MonoBehaviour
    {
        // SceneBuilder doldurur (dizi sırası sınıf yorumunda).
        [SerializeField] private Sprite[] _cardSprites;
        [SerializeField] private Sprite _cardBackSprite;
        [SerializeField] private Sprite[] _diceFaceSprites;
        [SerializeField] private Sprite _cupSprite;

        public event Action<string> CrapsGuessSelected;
        public event Action<int> CupClicked;

        private GameObject _root;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _infoText;
        private TextMeshProUGUI _resultText;
        private TextMeshProUGUI _betText;
        private TextMeshProUGUI _maxBetText;
        private TextMeshProUGUI _cheatHintText;

        private GameObject _hiLoVisual;
        private Image _openCardImage;
        private Image _nextCardImage;
        private TextMeshProUGUI _openCardLabel;
        private TextMeshProUGUI _nextCardLabel;
        private TextMeshProUGUI _potText;

        private GameObject _crapsVisual;
        private Image _dice1Image;
        private Image _dice2Image;
        private TextMeshProUGUI _diceSumText;
        private Image _underImage;
        private Image _overImage;

        private GameObject _shellVisual;
        private Button[] _cupButtons;
        private RectTransform[] _cupRects;
        private Vector2[] _cupBasePositions;
        private Image[] _cupMarks;
        private bool _shuffling;
        private float _shuffleSeconds;
        private bool _cupsPlayable;

        private GameObject _highVisual;
        private Image _playerCardImage;
        private Image _drawnCardImage;
        private TextMeshProUGUI _playerCardLabel;
        private TextMeshProUGUI _drawnCardLabel;

        private static readonly Color SelectedGuessColor = new Color(0.62f, 0.48f, 0.16f, 1f);
        private static readonly Color UnselectedGuessColor = new Color(0.32f, 0.24f, 0.10f, 1f);

        private bool _initialized;

        private void Awake()
        {
            EnsureInitialized();
        }

        // MiniTableRoot prefab'da inaktif kaydedilirse Awake ertelenir ve _root
        // null kalir; ShowFor/Hide ilk cagridan tembel kurulum yapar (QA r5).
        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _root = transform.parent != null ? transform.parent.gameObject : gameObject;
            _titleText = UiLookup.FindText(transform, "TitleText");
            _infoText = UiLookup.FindText(transform, "InfoText");
            _resultText = UiLookup.FindText(transform, "ResultText");
            _betText = UiLookup.FindText(transform, "BetText");
            _maxBetText = UiLookup.FindText(transform, "MaxBetText");
            _cheatHintText = UiLookup.FindText(transform, "CheatHintText");

            _hiLoVisual = UiLookup.FindObject(transform, "HiLoVisual");
            _openCardImage = UiLookup.FindImage(transform, "HiLoVisual/OpenCardImage");
            _nextCardImage = UiLookup.FindImage(transform, "HiLoVisual/NextCardImage");
            _openCardLabel = UiLookup.FindText(transform, "HiLoVisual/OpenCardLabel");
            _nextCardLabel = UiLookup.FindText(transform, "HiLoVisual/NextCardLabel");
            _potText = UiLookup.FindText(transform, "HiLoVisual/PotText");

            _crapsVisual = UiLookup.FindObject(transform, "CrapsVisual");
            _dice1Image = UiLookup.FindImage(transform, "CrapsVisual/Dice1Image");
            _dice2Image = UiLookup.FindImage(transform, "CrapsVisual/Dice2Image");
            _diceSumText = UiLookup.FindText(transform, "CrapsVisual/DiceSumText");
            _underImage = UiLookup.FindImage(transform, "CrapsVisual/UnderButton");
            _overImage = UiLookup.FindImage(transform, "CrapsVisual/OverButton");
            WireButton("CrapsVisual/UnderButton", delegate { if (CrapsGuessSelected != null) CrapsGuessSelected(StreetCrapsSession.GuessUnder); });
            WireButton("CrapsVisual/OverButton", delegate { if (CrapsGuessSelected != null) CrapsGuessSelected(StreetCrapsSession.GuessOver); });

            _shellVisual = UiLookup.FindObject(transform, "ShellVisual");
            _cupButtons = new Button[3];
            _cupRects = new RectTransform[3];
            _cupBasePositions = new Vector2[3];
            _cupMarks = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                _cupButtons[i] = UiLookup.FindComponent<Button>(transform, "ShellVisual/CupButton" + i);
                Image cupImage = UiLookup.FindImage(transform, "ShellVisual/CupButton" + i);
                if (cupImage != null)
                {
                    if (_cupSprite != null) cupImage.sprite = _cupSprite;
                    cupImage.preserveAspect = true;
                    _cupRects[i] = cupImage.rectTransform;
                    _cupBasePositions[i] = cupImage.rectTransform.anchoredPosition;
                }
                if (_cupButtons[i] != null)
                    _cupButtons[i].onClick.AddListener(delegate { if (CupClicked != null) CupClicked(index); });
                _cupMarks[i] = UiLookup.FindImage(transform, "ShellVisual/CupMark" + i);
                if (_cupMarks[i] != null) _cupMarks[i].gameObject.SetActive(false);
            }

            _highVisual = UiLookup.FindObject(transform, "HighCardVisual");
            _playerCardImage = UiLookup.FindImage(transform, "HighCardVisual/PlayerCardImage");
            _drawnCardImage = UiLookup.FindImage(transform, "HighCardVisual/DrawnCardImage");
            _playerCardLabel = UiLookup.FindText(transform, "HighCardVisual/PlayerCardLabel");
            _drawnCardLabel = UiLookup.FindText(transform, "HighCardVisual/DrawnCardLabel");
        }

        private void WireButton(string path, UnityEngine.Events.UnityAction onClick)
        {
            Button button = UiLookup.FindComponent<Button>(transform, path);
            if (button != null) button.onClick.AddListener(onClick);
        }

        public bool IsTableOpen
        {
            get
            {
                if (_root == null) EnsureInitialized();
                return _root != null && _root.activeSelf;
            }
        }

        public void ShowFor(GameKind kind, string displayName)
        {
            EnsureInitialized();
            if (_root != null) _root.SetActive(true);
            UiLookup.SetText(_titleText, displayName);
            SetResult("", true);
            if (_hiLoVisual != null) _hiLoVisual.SetActive(kind == GameKind.HiLo);
            if (_crapsVisual != null) _crapsVisual.SetActive(kind == GameKind.StreetCraps);
            if (_shellVisual != null) _shellVisual.SetActive(kind == GameKind.ShellGame);
            if (_highVisual != null) _highVisual.SetActive(kind == GameKind.HighCard);
            StopShuffle();
        }

        public void Hide()
        {
            EnsureInitialized();
            StopShuffle();
            if (_root != null) _root.SetActive(false);
        }

        public void SetInfoText(string text)
        {
            UiLookup.SetText(_infoText, text ?? "");
        }

        public void SetCheatHint(string text)
        {
            UiLookup.SetText(_cheatHintText, text ?? "");
        }

        public void SetResult(string text, bool favourable)
        {
            UiLookup.SetText(_resultText, text ?? "");
            if (_resultText != null)
                _resultText.color = favourable
                    ? new Color(0.55f, 1f, 0.65f, 1f)
                    : new Color(1f, 0.55f, 0.45f, 1f);
        }

        public void SetBetInfo(int bet, int minBet, int maxBet, int cash, bool editable)
        {
            UiLookup.SetText(_betText, "Bet $" + bet);
            UiLookup.SetText(_maxBetText,
                "Max $" + maxBet + " · min $" + minBet + " · cash $" + cash);
            SetButtonInteractable("BetMinusButton", editable);
            SetButtonInteractable("BetPlusButton", editable);
            SetButtonInteractable("Chip10Button", editable);
            SetButtonInteractable("Chip25Button", editable);
            SetButtonInteractable("Chip50Button", editable);
            SetButtonInteractable("Chip100Button", editable);
            SetButtonInteractable("StartHandButton", editable);
        }

        private void SetButtonInteractable(string path, bool interactable)
        {
            Button button = UiLookup.FindComponent<Button>(transform, path);
            if (button != null) button.interactable = interactable;
        }

        // ---------------------------------------------------------- Hi-Lo

        public void SetHiLoCards(Sprite openSprite, string openLabel, Sprite nextSprite, string nextLabel, string potText)
        {
            SetCardImage(_openCardImage, openSprite);
            SetCardImage(_nextCardImage, nextSprite);
            UiLookup.SetText(_openCardLabel, openLabel ?? "");
            UiLookup.SetText(_nextCardLabel, nextLabel ?? "");
            UiLookup.SetText(_potText, potText ?? "");
        }

        public Sprite CardBackSprite { get { return _cardBackSprite; } }

        public Sprite GetCardSprite(CardState card)
        {
            int index = CardSpriteIndex(card.Rank, card.Suit);
            if (index < 0 || _cardSprites == null || index >= _cardSprites.Length) return null;
            return _cardSprites[index];
        }

        public static int CardSpriteIndex(int rank, Suit suit)
        {
            if (rank < 1 || rank > 13) return -1;
            return (int)suit * 13 + (rank - 1);
        }

        /// <summary>Art/Cards dosya adı rütbe belirteci (As=A, 2..9=02..09, 10, J/Q/K).</summary>
        public static string CardRankToken(int rank)
        {
            switch (rank)
            {
                case 1: return "A";
                case 11: return "J";
                case 12: return "Q";
                case 13: return "K";
                default:
                    if (rank == 10) return "10";
                    return rank >= 2 && rank <= 9 ? "0" + rank : rank.ToString();
            }
        }

        public static string CardLabel(CardState card)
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
            string suit;
            switch (card.Suit)
            {
                case Suit.Hearts: suit = "hearts"; break;
                case Suit.Diamonds: suit = "diamonds"; break;
                case Suit.Clubs: suit = "clubs"; break;
                default: suit = "spades"; break;
            }
            return rank + " of " + suit;
        }

        private static void SetCardImage(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.enabled = sprite != null;
            image.preserveAspect = true;
        }

        // ---------------------------------------------------------- Barbut

        public void SetDiceFaces(int die1, int die2, string sumText)
        {
            SetCardImage(_dice1Image, GetDiceSprite(die1));
            SetCardImage(_dice2Image, GetDiceSprite(die2));
            UiLookup.SetText(_diceSumText, sumText ?? "");
        }

        public void HideDiceFaces(string sumText)
        {
            SetCardImage(_dice1Image, null);
            SetCardImage(_dice2Image, null);
            UiLookup.SetText(_diceSumText, sumText ?? "");
        }

        public void SetCrapsGuess(string guess)
        {
            if (_underImage != null)
                _underImage.color = guess == StreetCrapsSession.GuessUnder ? SelectedGuessColor : UnselectedGuessColor;
            if (_overImage != null)
                _overImage.color = guess == StreetCrapsSession.GuessOver ? SelectedGuessColor : UnselectedGuessColor;
        }

        public Sprite GetDiceSprite(int face)
        {
            if (face < 1 || face > 6 || _diceFaceSprites == null || face >= _diceFaceSprites.Length) return null;
            return _diceFaceSprites[face];
        }

        // ---------------------------------------------------------- Üç kâğıt

        public void StartShuffle()
        {
            _shuffling = true;
            _shuffleSeconds = 0f;
            _cupsPlayable = false;
            SetCupsInteractable(false);
        }

        public bool IsShuffling { get { return _shuffling; } }

        public void SetCupsPlayable(bool playable)
        {
            _cupsPlayable = playable;
            SetCupsInteractable(playable && !_shuffling);
        }

        private void SetCupsInteractable(bool interactable)
        {
            if (_cupButtons == null) return;
            for (int i = 0; i < _cupButtons.Length; i++)
                if (_cupButtons[i] != null) _cupButtons[i].interactable = interactable;
        }

        /// <summary>Hile işareti/ortaya çıkan kupa işareti: -1 gizler.</summary>
        public void SetCupMark(int position)
        {
            if (_cupMarks == null) return;
            for (int i = 0; i < _cupMarks.Length; i++)
                if (_cupMarks[i] != null) _cupMarks[i].gameObject.SetActive(i == position);
        }

        private void StopShuffle()
        {
            _shuffling = false;
            ResetCupPositions();
        }

        private void ResetCupPositions()
        {
            if (_cupRects == null) return;
            for (int i = 0; i < _cupRects.Length; i++)
                if (_cupRects[i] != null) _cupRects[i].anchoredPosition = _cupBasePositions[i];
        }

        private void Update()
        {
            if (!_shuffling) return;
            _shuffleSeconds += Time.deltaTime;
            const float duration = 1.2f;
            float phase = _shuffleSeconds / duration;
            if (phase >= 1f)
            {
                StopShuffle();
                SetCupsInteractable(_cupsPlayable);
                return;
            }
            for (int i = 0; i < _cupRects.Length; i++)
            {
                if (_cupRects[i] == null) continue;
                float wave = Mathf.Sin(phase * Mathf.PI * 4f + i * 2.094f);
                float lift = Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 4f + i * 2.094f)) * 26f;
                _cupRects[i].anchoredPosition = new Vector2(
                    _cupBasePositions[i].x + wave * 85f,
                    _cupBasePositions[i].y + lift);
            }
        }

        // ---------------------------------------------------------- Yüksek kart

        public void SetHighCards(Sprite playerSprite, string playerLabel, Sprite drawnSprite, string drawnLabel)
        {
            SetCardImage(_playerCardImage, playerSprite);
            SetCardImage(_drawnCardImage, drawnSprite);
            UiLookup.SetText(_playerCardLabel, playerLabel ?? "");
            UiLookup.SetText(_drawnCardLabel, drawnLabel ?? "");
        }
    }
}
