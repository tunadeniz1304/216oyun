using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;

namespace HouseEdge.UI
{
    /// <summary>
    /// Karar olayı kartı (MASTER "karar olayları (kartla)"): kart açıldığında
    /// gece durur (DecisionEvent fazı), seçim uygulanınca kaldığı yerden sürer.
    /// Dalga 1'de EventManager.DecisionEventsEnabled=false olduğundan kart
    /// hiç açılmaz; bileşen Dalga 2'de bayrak açılınca hazırdır.
    /// </summary>
    public class DecisionEventCard : MonoBehaviour
    {
        private GameSession _session;
        private EventManager _eventManager;
        private NightController _nightController;

        private bool _showRequested;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;
        private TextMeshProUGUI _speakerText;
        private Transform _choicesRoot;

        public bool IsShowing { get; private set; }
        public string CurrentEventId { get; private set; }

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
            UiFontRegistry.ApplyTitle(_titleText);
            if (!_showRequested) gameObject.SetActive(false);
        }

        private void OnEnable()
        {
        }

        private void OnDisable()
        {
            Unsubscribe();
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
            CurrentEventId = definition.Id;
            UiLookup.SetText(_titleText, definition.TitleEn ?? "");
            UiLookup.SetText(_bodyText, definition.BodyEn ?? "");
            UiLookup.SetText(_speakerText, definition.SpeakerNameEn ?? "");
            UiLookup.ClearChildren(_choicesRoot);
            if (definition.Choices != null)
            {
                for (int i = 0; i < definition.Choices.Count; i++)
                {
                    ExtendedEventChoiceData choice = definition.Choices[i];
                    if (choice == null) continue;
                    string choiceId = choice.Id;
                    UiLookup.CreateListButton(_choicesRoot, choice.LabelEn, delegate
                    {
                        AudioManager.Click();
                        if (_eventManager != null) _eventManager.ResolvePendingDecision(choiceId);
                    }, null);
                }
            }
            gameObject.SetActive(true);
            IsShowing = true;
            if (_nightController != null) _nightController.TryEnterDecisionEvent();
        }

        public void Hide()
        {
            _showRequested = false;
            gameObject.SetActive(false);
            IsShowing = false;
            CurrentEventId = "";
            if (_nightController != null) _nightController.ExitDecisionEvent();
        }

        private void OnDecisionRequested(ExtendedEventDefinitionData definition)
        {
            Show(definition);
        }

        private void OnResolutionApplied(EventsResolutionResult result)
        {
            Hide();
            if (_session != null) _session.RaiseStateChanged();
        }
    }
}
