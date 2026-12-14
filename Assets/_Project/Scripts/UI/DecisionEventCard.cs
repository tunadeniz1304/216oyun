using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Karar olayı kartı (MASTER "karar olayları (kartla)", Dalga 2a aktif):
    /// gece ortasında açılır, gece durur (DecisionEvent fazı); seçenekler
    /// etki önizlemesiyle gelir, gereksinimi tutmayan seçenek pasiftir ve
    /// nedenini gösterir. Seçim uygulanınca kart outcomeTextEn'i gösterip
    /// Continue ister; devam edilince gece kaldığı yerden sürer (kuyruktaki
    /// kart varsa o açılır).
    ///
    /// Portre: EventCard.PortraitSprite (yoksa IconSprite); ikisi de yoksa
    /// kategori monogramı renkli karede gösterilir. Eski prefab'da portre
    /// yerleşiği yoksa çalışma anında kurulur (SceneBuilder yeniden
    /// kurulduğunda yerleşik yerleşim kullanılır).
    /// </summary>
    public class DecisionEventCard : MonoBehaviour
    {
        private GameSession _session;
        private EventManager _eventManager;
        private NightController _nightController;

        private bool _showRequested;
        private bool _outcomeShowing;
        private ExtendedEventDefinitionData _currentDefinition;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;
        private TextMeshProUGUI _speakerText;
        private Transform _choicesRoot;
        private Image _portraitImage;
        private TextMeshProUGUI _portraitFallbackText;

        public bool IsShowing { get; private set; }
        public string CurrentEventId { get; private set; }
        public bool IsOutcomeShowing { get { return _outcomeShowing; } }

        public void Bind(GameSession session, EventManager eventManager, NightController nightController)
        {
            Unsubscribe();
            _session = session;
            _eventManager = eventManager;
            _nightController = nightController;
            Subscribe();
        }

        private void Awake()
        {
            _titleText = UiLookup.FindText(transform, "CardPanel/TitleText");
            _bodyText = UiLookup.FindText(transform, "CardPanel/BodyText");
            _speakerText = UiLookup.FindText(transform, "CardPanel/SpeakerText");
            _choicesRoot = UiLookup.FindChild(transform, "CardPanel/ChoicesRoot");
            _portraitImage = UiLookup.FindImage(transform, "CardPanel/PortraitImage");
            _portraitFallbackText = UiLookup.FindText(transform, "CardPanel/PortraitImage/FallbackText");
            // R-14 tipografisi: başlık Barlow Bold 32, konuşmacı sekmesi Bold 22,
            // alıntı gövdesi Barlow Regular 22 (Limelight kullanılmaz).
            if (_titleText != null)
            {
                _titleText.fontSize = 32f;
                _titleText.fontSizeMax = 32f;
                _titleText.fontSizeMin = 22f;
                _titleText.enableAutoSizing = true;
                _titleText.textWrappingMode = TextWrappingModes.Normal;
                _titleText.overflowMode = TextOverflowModes.Ellipsis;
                _titleText.color = UiTheme.Light100;
                UiFontRegistry.ApplyBold(_titleText);
            }
            if (_speakerText != null)
            {
                _speakerText.fontSize = 22f;
                _speakerText.fontSizeMax = 22f;
                _speakerText.fontSizeMin = 16f;
                _speakerText.enableAutoSizing = true;
                _speakerText.color = UiTheme.Light100;
                UiFontRegistry.ApplyBold(_speakerText);
            }
            if (_bodyText != null)
            {
                _bodyText.fontSize = 22f;
                _bodyText.fontSizeMax = 22f;
                _bodyText.fontSizeMin = 16f;
                _bodyText.enableAutoSizing = true;
                _bodyText.textWrappingMode = TextWrappingModes.Normal;
                _bodyText.overflowMode = TextOverflowModes.Ellipsis;
                _bodyText.color = UiTheme.ModalBodyText;
                UiFontRegistry.ApplyBody(_bodyText);
            }
            EnsurePortraitSlot();
            if (!_showRequested) gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            // Hide() pasiflesince abonelik korunur: Continue sonrasi
            // ShowNextQueuedDecision'in DecisionRequested'i bu karta
            // ulasabilmeli (OnDisable'da aboneligi koparmak ikinci karti oldurur).
            Subscribe();
        }

        private void Subscribe()
        {
            if (_eventManager == null) return;
            _eventManager.DecisionRequested -= OnDecisionRequested;
            _eventManager.DecisionRequested += OnDecisionRequested;
            _eventManager.ResolutionApplied -= OnResolutionApplied;
            _eventManager.ResolutionApplied += OnResolutionApplied;
        }

        private void Unsubscribe()
        {
            if (_eventManager == null) return;
            _eventManager.DecisionRequested -= OnDecisionRequested;
            _eventManager.ResolutionApplied -= OnResolutionApplied;
        }

        public void Show(ExtendedEventDefinitionData definition)
        {
            if (definition == null) return;
            // Inaktif kurulan panelde Awake ilk aktivasyonda calisir; once
            // aktive edip alanlari doldurt, sonra metinleri yaz.
            _showRequested = true;
            gameObject.SetActive(true);
            _outcomeShowing = false;
            _currentDefinition = definition;
            CurrentEventId = definition.Id;
            EnsurePortraitSlot();
            UiLookup.SetText(_titleText, definition.TitleEn ?? "");
            UiLookup.SetText(_bodyText, definition.BodyEn ?? "");
            UiLookup.SetText(_speakerText, SpeakerLabel(definition));
            ApplyPortrait(definition);
            UiLookup.ClearChildren(_choicesRoot);
            BuildChoiceButtons(definition);
            gameObject.SetActive(true);
            IsShowing = true;
            if (_nightController != null) _nightController.TryEnterDecisionEvent();
        }

        public void Hide()
        {
            _showRequested = false;
            _outcomeShowing = false;
            _currentDefinition = null;
            gameObject.SetActive(false);
            IsShowing = false;
            CurrentEventId = "";
            if (_nightController != null) _nightController.ExitDecisionEvent();
        }

        private void BuildChoiceButtons(ExtendedEventDefinitionData definition)
        {
            if (definition.Choices == null || _choicesRoot == null) return;
            GameState state = _session != null ? _session.State : null;
            IContentCatalog catalog = _session != null ? _session.Catalog : null;
            int count = 0;
            for (int i = 0; i < definition.Choices.Count; i++)
            {
                if (definition.Choices[i] != null) count++;
            }
            // R-14: seçenek satırları 920×68 hedefi; 3–4 seçenek 280 px alana sığar.
            float rowHeight = count <= 0 ? 68f : Mathf.Clamp((280f - (count - 1) * 8f) / count, 58f, 76f);
            for (int i = 0; i < definition.Choices.Count; i++)
            {
                ExtendedEventChoiceData choice = definition.Choices[i];
                if (choice == null) continue;
                bool usable = DecisionEffectPreview.CanUse(choice, state, catalog);
                string reason = usable ? ""
                    : DecisionEffectPreview.DescribeUnmetRequirement(choice, state, catalog);
                string previewRich = usable
                    ? DecisionEffectPreview.FormatRichLine(choice.Effects)
                    : "<color=#FF8C73>" + reason + "</color>";
                string choiceId = choice.Id;
                CreateChoiceButton(choice.LabelEn ?? "", previewRich, usable, delegate
                {
                    AudioManager.Click();
                    // Cozum ResolutionApplied ile outcome ekranina gecer;
                    // basarisizlikta (kosul yarisi) kart secenekleriyle kalir.
                    if (_eventManager != null) _eventManager.ResolvePendingDecision(choiceId);
                    if (_session != null) _session.RaiseStateChanged();
                }, rowHeight);
            }
        }

        private Button CreateChoiceButton(string label, string previewRich, bool usable, UnityAction onClick,
            float height = 68f)
        {
            var row = new GameObject("ChoiceButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            row.transform.SetParent(_choicesRoot, false);
            var element = row.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            element.flexibleHeight = 0f;
            row.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, height);
            var image = row.GetComponent<Image>();
            image.color = usable ? UiTheme.Navy700 : UiTheme.Navy900;
            // R-14: lacivert secenek satiri ince altin cerceveli.
            var outline = row.AddComponent<Outline>();
            outline.effectColor = usable
                ? UiTheme.WithAlpha(UiTheme.GoldBorder, 0.72f)
                : UiTheme.WithAlpha(UiTheme.Light400, 0.30f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            var button = row.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.22f, 1.22f, 1.26f, 1f), // #2C3949 → #38495C hover
                pressedColor = new Color(0.88f, 0.88f, 0.92f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.78f, 0.78f, 0.82f, 1f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            button.interactable = usable;
            if (onClick != null) button.onClick.AddListener(onClick);

            bool hasPreview = !string.IsNullOrEmpty(previewRich);
            var labelObj = new GameObject("Label", typeof(RectTransform));
            labelObj.transform.SetParent(row.transform, false);
            var labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.offsetMin = new Vector2(18f, hasPreview ? 30f : 2f);
            labelRect.offsetMax = new Vector2(-18f, hasPreview ? -4f : -2f);
            var labelText = labelObj.AddComponent<TextMeshProUGUI>();
            labelText.text = label ?? "";
            labelText.alignment = TextAlignmentOptions.Left;
            labelText.verticalAlignment = hasPreview ? VerticalAlignmentOptions.Bottom : VerticalAlignmentOptions.Middle;
            labelText.fontSize = 22f;
            labelText.fontSizeMax = 22f;
            labelText.fontSizeMin = 16f;
            labelText.enableAutoSizing = true;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.overflowMode = TextOverflowModes.Ellipsis;
            labelText.color = usable ? UiTheme.Light100 : UiTheme.ModalMuted;
            labelText.raycastTarget = false;
            UiFontRegistry.ApplyBold(labelText);

            if (hasPreview)
            {
                var previewObj = new GameObject("Preview", typeof(RectTransform));
                previewObj.transform.SetParent(row.transform, false);
                var previewRect = previewObj.GetComponent<RectTransform>();
                previewRect.anchorMin = new Vector2(0f, 0f);
                previewRect.anchorMax = new Vector2(1f, 0f);
                previewRect.pivot = new Vector2(0.5f, 0f);
                previewRect.anchoredPosition = new Vector2(0f, 6f);
                previewRect.sizeDelta = new Vector2(-36f, 24f);
                var previewText = previewObj.AddComponent<TextMeshProUGUI>();
                previewText.text = previewRich;
                previewText.alignment = TextAlignmentOptions.Left;
                previewText.verticalAlignment = VerticalAlignmentOptions.Middle;
                previewText.fontSize = 16f;
                previewText.fontSizeMax = 16f;
                previewText.fontSizeMin = 13f;
                previewText.enableAutoSizing = true;
                previewText.textWrappingMode = TextWrappingModes.NoWrap;
                previewText.overflowMode = TextOverflowModes.Ellipsis;
                previewText.raycastTarget = false;
                UiFontRegistry.ApplySemiBold(previewText);
            }
            return button;
        }

        private void ShowOutcome(EventsResolutionResult result)
        {
            _outcomeShowing = true;
            string outcome = result != null ? (result.OutcomeTextEn ?? "") : "";
            if (string.IsNullOrEmpty(outcome) && _currentDefinition != null && result != null)
            {
                ExtendedEventChoiceData choice = EventsLifecycle.FindChoice(_currentDefinition, result.ChoiceId);
                if (choice != null) outcome = choice.OutcomeTextEn ?? "";
            }
            UiLookup.SetText(_bodyText, outcome);
            UiLookup.ClearChildren(_choicesRoot);
            CreateChoiceButton("CONTINUE", "", true, delegate
            {
                AudioManager.Click();
                Hide();
                if (_eventManager != null) _eventManager.ShowNextQueuedDecision();
                if (_session != null) _session.RaiseStateChanged();
            }, 56f);
            gameObject.SetActive(true);
            IsShowing = true;
        }

        private void OnDecisionRequested(ExtendedEventDefinitionData definition)
        {
            Show(definition);
        }

        private void OnResolutionApplied(EventsResolutionResult result)
        {
            // Yalniz kendi kartinin secim cozumu outcome ekranina gecer;
            // anlik olay cozümleri kartı kapatmaz (gece zaten durmuştur).
            if (result == null || result.Kind != EventsResolutionKind.Choice) return;
            if (!IsShowing || _outcomeShowing) return;
            if (!string.Equals(result.EventId ?? "", CurrentEventId ?? "")) return;
            ShowOutcome(result);
            if (_session != null) _session.RaiseStateChanged();
        }

        // --- Portre ----------------------------------------------------------

        private void ApplyPortrait(ExtendedEventDefinitionData definition)
        {
            EnsurePortraitSlot();
            if (_portraitImage == null) return;
            _portraitImage.sprite = ResolvePortraitSprite(definition);
            _portraitImage.color = _portraitImage.sprite != null
                ? Color.white
                : CategoryColor(definition.Category);
            _portraitImage.preserveAspect = true;
            if (_portraitFallbackText != null)
            {
                _portraitFallbackText.gameObject.SetActive(_portraitImage.sprite == null);
                UiLookup.SetText(_portraitFallbackText, CategoryMonogram(definition.Category));
            }
        }

        private Sprite ResolvePortraitSprite(ExtendedEventDefinitionData definition)
        {
            if (_eventManager == null || _eventManager.EventCards == null || definition == null) return null;
            var cards = _eventManager.EventCards;
            for (int i = 0; i < cards.Count; i++)
            {
                EventCard card = cards[i];
                if (card != null && card.Id == definition.Id && card.PortraitSprite != null)
                {
                    return card.PortraitSprite;
                }
            }
            for (int i = 0; i < cards.Count; i++)
            {
                EventCard card = cards[i];
                if (card != null && card.Id == definition.Id && card.IconSprite != null)
                {
                    return card.IconSprite;
                }
            }
            for (int i = 0; i < cards.Count; i++)
            {
                EventCard card = cards[i];
                if (card == null) continue;
                bool portraitMatch = !string.IsNullOrEmpty(definition.PortraitId) &&
                                     card.PortraitId == definition.PortraitId && card.PortraitSprite != null;
                bool iconMatch = !string.IsNullOrEmpty(definition.IconId) &&
                                 card.IconId == definition.IconId && card.IconSprite != null;
                if (portraitMatch) return card.PortraitSprite;
                if (iconMatch) return card.IconSprite;
            }
            return null;
        }

        // Eski prefabda PortraitImage yoksa yerlesimi kurar ve govde metnini
        // portrenin sagina kaydirir; SceneBuilder ile kurulan prefabda hazirdir.
        private void EnsurePortraitSlot()
        {
            if (_portraitImage != null) return;
            _portraitImage = UiLookup.FindImage(transform, "CardPanel/PortraitImage");
            _portraitFallbackText = UiLookup.FindText(transform, "CardPanel/PortraitImage/FallbackText");
            if (_portraitImage != null) return;
            Transform cardPanel = UiLookup.FindChild(transform, "CardPanel");
            if (cardPanel == null) return;
            var portraitObj = new GameObject("PortraitImage", typeof(RectTransform), typeof(Image));
            portraitObj.transform.SetParent(cardPanel, false);
            var rect = portraitObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(40f, -100f);
            rect.sizeDelta = new Vector2(220f, 300f);
            var image = portraitObj.GetComponent<Image>();
            image.color = UiTheme.Navy700;
            _portraitImage = image;

            var fallbackObj = new GameObject("FallbackText", typeof(RectTransform));
            fallbackObj.transform.SetParent(portraitObj.transform, false);
            var fallbackRect = fallbackObj.GetComponent<RectTransform>();
            fallbackRect.anchorMin = Vector2.zero;
            fallbackRect.anchorMax = Vector2.one;
            fallbackRect.offsetMin = Vector2.zero;
            fallbackRect.offsetMax = Vector2.zero;
            _portraitFallbackText = fallbackObj.AddComponent<TextMeshProUGUI>();
            _portraitFallbackText.fontSize = 64f;
            _portraitFallbackText.alignment = TextAlignmentOptions.Center;
            _portraitFallbackText.verticalAlignment = VerticalAlignmentOptions.Middle;
            _portraitFallbackText.color = UiTheme.Light100;
            UiFontRegistry.ApplyBold(_portraitFallbackText);

            if (_bodyText != null)
            {
                RectTransform bodyRect = _bodyText.rectTransform;
                bodyRect.offsetMin = new Vector2(300f, bodyRect.offsetMin.y);
            }
        }

        private static string SpeakerLabel(ExtendedEventDefinitionData definition)
        {
            if (definition == null) return "";
            if (!string.IsNullOrEmpty(definition.SpeakerNameEn)) return definition.SpeakerNameEn;
            return Prettify(definition.Category);
        }

        internal static string CategoryMonogram(string category)
        {
            if (string.IsNullOrEmpty(category)) return "?";
            return category.Substring(0, 1).ToUpperInvariant();
        }

        internal static Color CategoryColor(string category)
        {
            switch ((category ?? "").ToLowerInvariant())
            {
                case "staff": return UiTheme.Navy700;
                case "customer": return UiTheme.Navy700;
                case "venue": return UiTheme.Navy700;
                case "police": return UiTheme.Navy800;
                case "underworld": return UiTheme.Navy700;
                case "rival": return UiTheme.Navy700;
                case "opportunity": return UiTheme.NetProfitCard;
                default: return UiTheme.Navy700;
            }
        }

        private static string Prettify(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            string[] parts = value.Replace('_', ' ').Replace('-', ' ').Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0)
                {
                    parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
                }
            }
            return string.Join(" ", parts);
        }
    }
}
