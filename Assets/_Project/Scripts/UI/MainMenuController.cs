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
    /// Ana menü: New Game (karakter yaratma panelini açar) / Continue
    /// (autosave yükleyip doğru sahneye gider) / Settings / Quit.
    /// Sorumluluk notu D-18/D-20'ye uygun sabit İngilizce metindir.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public const string ResponsibilityNote =
            "This game is fiction and does not promote real gambling.";

        private GameSession _session;
        private CharacterCreationPanel _creationPanel;
        private PauseSettingsPanel _settingsPanel;
        private Button _continueButton;

        public bool HasSave
        {
            get { return _session != null && _session.HasAutosave(); }
        }

        public void Bind(GameSession session, CharacterCreationPanel creationPanel, PauseSettingsPanel settingsPanel)
        {
            _session = session;
            _creationPanel = creationPanel;
            _settingsPanel = settingsPanel;
            if (_creationPanel != null)
            {
                _creationPanel.Hidden -= OnCreationHidden;
                _creationPanel.Hidden += OnCreationHidden;
            }
            RefreshContinue();
        }

        private void OnCreationHidden()
        {
            // BUG-09: yaratma paneli kapaninca ana menu geri doner.
            gameObject.SetActive(true);
            RefreshContinue();
        }

        private void Awake()
        {
            _session = GameSession.Instance;
            UiLookup.FindButton(transform, "NewGameButton", OnNewGameClicked);
            _continueButton = UiLookup.FindButton(transform, "ContinueButton", OnContinueClicked);
            UiLookup.FindButton(transform, "SettingsButton", delegate
            {
                AudioManager.Click();
                if (_settingsPanel != null) _settingsPanel.Open();
            });
            UiLookup.FindButton(transform, "QuitButton", OnQuitClicked);

            TextMeshProUGUI note = UiLookup.FindText(transform, "ResponsibilityText");
            UiLookup.SetText(note, ResponsibilityNote);
            UiFontRegistry.ApplyBody(note);
            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            UiFontRegistry.ApplyTitle(title);
            RefreshContinue();
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            RefreshContinue();
        }

        public void RefreshContinue()
        {
            if (_session == null) _session = GameSession.Instance;
            if (_continueButton != null) _continueButton.interactable = HasSave;
        }

        private void OnNewGameClicked()
        {
            AudioManager.Click();
            if (_creationPanel != null)
            {
                _creationPanel.Show(delegate (GameState state)
                {
                    RouteAfterNewGame(state);
                });
                // BUG-09: yaratma acilinca ana menu gizlenir (panel arkasinda
                // hayalet gorunmez); Hide durumunda OnCreationHidden geri acar.
                gameObject.SetActive(false);
            }
            else
            {
                RouteAfterNewGame(_session != null ? _session.StartNewGame(new NewGameOptions()) : null);
            }
        }

        private void OnContinueClicked()
        {
            AudioManager.Click();
            if (_session == null) return;
            if (!_session.TryLoadAutosave()) { RefreshContinue(); return; }
            RouteToLoadedGame(_session.State);
        }

        private void OnQuitClicked()
        {
            AudioManager.Click();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void RouteAfterNewGame(GameState state)
        {
            if (state == null) return;
            SceneFlow.LoadStreet();
        }

        private void RouteToLoadedGame(GameState state)
        {
            if (state == null) { SceneFlow.LoadMainMenu(); return; }
            if (GameEndChecker.ShouldShowCareerSummary(state))
            {
                SceneFlow.LoadCareerSummary();
                return;
            }
            if (state.CurrentMode == NightMode.Street)
            {
                if (!BuildCityMapService.IsUnlocked(state, _session.Catalog != null ? _session.Catalog.Balance : null)
                    || RelocationCalculator.FindActiveVenue(state) != null)
                {
                    SceneFlow.LoadStreet();
                }
                else if (state.Venues == null || state.Venues.Count == 0)
                {
                    // $500 barajı aşıldı ama mekân henüz yok: harita.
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
    }
}
