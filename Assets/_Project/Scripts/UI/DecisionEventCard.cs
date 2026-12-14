using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.Simulation;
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
            UiFontRegistry.ApplyTitle(_titleText);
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
            for (int i = 0; i < definition.Choices.Count; i++)
            {
                ExtendedEventChoiceData choice = definition.Choices[i];
                if (choice == null) continue;
                bool usable = DecisionEffectPreview.CanUse(choice, state, catalog);
                string reason = usable ? ""
                    : DecisionEffectPreview.DescribeUnmetRequirement(choice, state, catalog);
                string previewRich = usable
                    ? DecisionEffectPreview.FormatRichLine(choice.Effects)
                    : "<color=#ff8a7a>" + reason + "</color>";
                string choiceId = choice.Id;
                CreateChoiceButton(choice.LabelEn ?? "", previewRich, usable, delegate
                {
                    AudioManager.Click();
                    // Cozum ResolutionApplied ile outcome ekranina gecer;
                    // basarisizlikta (kosul yarisi) kart secenekleriyle kalir.
                    if (_eventManager != null) _eventManager.ResolvePendingDecision(choiceId);
                    if (_session != null) _session.RaiseStateChanged();
                });
            }
        }

        private Button CreateChoiceButton(string label, string previewRich, bool usable, UnityAction onClick)
        {
            float height = string.IsNullOrEmpty(previewRich) ? 52f : 76f;
            var row = new GameObject("ChoiceButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            row.transform.SetParent(_choicesRoot, false);
            var element = row.GetComponent<LayoutElement>();
            element.preferredHeight = height;
            element.minHeight = height;
            element.flexibleHeight = 0f;
            var image = row.GetComponent<Image>();
            image.color = usable ? new Color(0.16f, 0.13f, 0.20f, 1f) : new Color(0.10f, 0.09f, 0.12f, 1f);
            var button = row.GetComponent<Button>();
            button.targetGraphic = image;
            button.interactable = usable;
            if (onClick != null) button.onClick.AddListener(onClick);

            var labelObj = new GameObject("Label", typeof(RectTransform));
            labelObj.transform.SetParent(row.transform, false);
            var labelRect = labelObj.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(0f, 1f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.pivot = new Vector2(0.5f, 1f);
            labelRect.anchoredPosition = new Vector2(0f, -6f);
            labelRect.sizeDelta = new Vector2(-24f, 34f);
            var labelText = labelObj.AddComponent<TextMeshProUGUI>();
            labelText.text = label ?? "";
            labelText.alignment = TextAlignmentOptions.Left;
            labelText.verticalAlignment = VerticalAlignmentOptions.Middle;
            labelText.fontSize = 24f;
            labelText.fontSizeMax = 24f;
            labelText.fontSizeMin = 18f;
            labelText.enableAutoSizing = true;
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.overflowMode = TextOverflowModes.Ellipsis;
            labelText.color = usable ? new Color(0.95f, 0.92f, 0.82f, 1f) : new Color(0.55f, 0.52f, 0.48f, 1f);
            UiFontRegistry.ApplyBody(labelText);

            if (!string.IsNullOrEmpty(previewRich))
            {
                var previewObj = new GameObject("Preview", typeof(RectTransform));
                previewObj.transform.SetParent(row.transform, false);
                var previewRect = previewObj.GetComponent<RectTransform>();
                previewRect.anchorMin = new Vector2(0f, 0f);
                previewRect.anchorMax = new Vector2(1f, 0f);
                previewRect.pivot = new Vector2(0.5f, 0f);
                previewRect.anchoredPosition = new Vector2(0f, 6f);
                previewRect.sizeDelta = new Vector2(-24f, 28f);
                var previewText = previewObj.AddComponent<TextMeshProUGUI>();
                previewText.text = previewRich;
                previewText.alignment = TextAlignmentOptions.Left;
                previewText.verticalAlignment = VerticalAlignmentOptions.Middle;
                previewText.fontSize = 20f;
                previewText.fontSizeMax = 20f;
                previewText.fontSizeMin = 16f;
                previewText.enableAutoSizing = true;
                previewText.textWrappingMode = TextWrappingModes.NoWrap;
                previewText.overflowMode = TextOverflowModes.Ellipsis;
                UiFontRegistry.ApplyBody(previewText);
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
            CreateChoiceButton("Continue", "", true, delegate
            {
                AudioManager.Click();
                Hide();
                if (_eventManager != null) _eventManager.ShowNextQueuedDecision();
                if (_session != null) _session.RaiseStateChanged();
            });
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
            rect.anchoredPosition = new Vector2(32f, -116f);
            rect.sizeDelta = new Vector2(120f, 120f);
            var image = portraitObj.GetComponent<Image>();
            image.color = new Color(0.35f, 0.28f, 0.16f, 1f);
            _portraitImage = image;

            var fallbackObj = new GameObject("FallbackText", typeof(RectTransform));
            fallbackObj.transform.SetParent(portraitObj.transform, false);
            var fallbackRect = fallbackObj.GetComponent<RectTransform>();
            fallbackRect.anchorMin = Vector2.zero;
            fallbackRect.anchorMax = Vector2.one;
            fallbackRect.offsetMin = Vector2.zero;
            fallbackRect.offsetMax = Vector2.zero;
            _portraitFallbackText = fallbackObj.AddComponent<TextMeshProUGUI>();
            _portraitFallbackText.fontSize = 44f;
            _portraitFallbackText.alignment = TextAlignmentOptions.Center;
            _portraitFallbackText.verticalAlignment = VerticalAlignmentOptions.Middle;
            _portraitFallbackText.color = new Color(0.95f, 0.92f, 0.82f, 1f);
            UiFontRegistry.ApplyTitle(_portraitFallbackText);

            if (_bodyText != null)
            {
                RectTransform bodyRect = _bodyText.rectTransform;
                bodyRect.offsetMin = new Vector2(168f, bodyRect.offsetMin.y);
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
                case "staff": return new Color(0.45f, 0.35f, 0.15f, 1f);
                case "customer": return new Color(0.20f, 0.35f, 0.45f, 1f);
                case "venue": return new Color(0.30f, 0.40f, 0.25f, 1f);
                case "police": return new Color(0.25f, 0.30f, 0.50f, 1f);
                case "underworld": return new Color(0.40f, 0.20f, 0.30f, 1f);
                case "rival": return new Color(0.50f, 0.30f, 0.20f, 1f);
                case "opportunity": return new Color(0.20f, 0.45f, 0.40f, 1f);
                default: return new Color(0.35f, 0.28f, 0.16f, 1f);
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
