using HouseEdge.Managers;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Duraklatma/ayarlar paneli (Esc): ses kaydırıcıları ve tam
    /// ekran/pencere + çözünürlük (D-17: 1920×1080, 1280×720 ölçek desteği
    /// CanvasScaler'dadır; burada ekran modu seçilir).
    /// </summary>
    public class PauseSettingsPanel : MonoBehaviour
    {
        private Slider _masterSlider;
        private Slider _sfxSlider;
        private Toggle _fullscreenToggle;
        private Toggle _tutorialToggle;
        private Button _resolution1920Button;
        private Button _resolution720Button;
        private GameObject _panelObject;
        private int _selectedResolutionHeight = 1080;

        public bool IsOpen { get; private set; }

        public static readonly Color SelectedResolutionColor = UiTheme.Gold400;
        public static readonly Color SelectedResolutionTextColor = UiTheme.Ink900;
        public static readonly Color UnselectedResolutionColor = UiTheme.Navy700;
        public static readonly Color UnselectedResolutionTextColor = UiTheme.Light100;

        private void Awake()
        {
            _masterSlider = UiLookup.FindComponent<Slider>(transform, "MasterVolumeSlider");
            _sfxSlider = UiLookup.FindComponent<Slider>(transform, "SfxVolumeSlider");
            _fullscreenToggle = UiLookup.FindComponent<Toggle>(transform, "FullscreenToggle");
            _tutorialToggle = UiLookup.FindComponent<Toggle>(transform, "TutorialToggle");
            _resolution1920Button = UiLookup.FindComponent<Button>(transform, "Resolution1920Button");
            _resolution720Button = UiLookup.FindComponent<Button>(transform, "Resolution720Button");
            _selectedResolutionHeight = (Screen.width == 1280 && Screen.height == 720) ? 720 : 1080;
            EnsureToggleOutline("FullscreenToggle");
            EnsureToggleOutline("TutorialToggle");
            EnsureSliderTrackContrast("MasterVolumeSlider");
            EnsureSliderTrackContrast("SfxVolumeSlider");
            RefreshResolutionSelection();
            if (_tutorialToggle != null)
            {
                _tutorialToggle.onValueChanged.AddListener(delegate (bool v)
                {
                    SetTutorialEnabled(v);
                });
            }

            if (_masterSlider != null)
            {
                _masterSlider.onValueChanged.AddListener(delegate (float v)
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(v);
                });
            }
            if (_sfxSlider != null)
            {
                _sfxSlider.onValueChanged.AddListener(delegate (float v)
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v);
                });
            }
            UiLookup.FindButton(transform, "Resolution1920Button", delegate { AudioManager.Click(); SetResolution(1920, 1080); });
            UiLookup.FindButton(transform, "Resolution720Button", delegate { AudioManager.Click(); SetResolution(1280, 720); });
            UiLookup.FindButton(transform, "ResumeButton", delegate { AudioManager.Click(); Close(); });
            UiLookup.FindText(transform, "TitleText");
            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            UiFontRegistry.ApplyTitle(title);

            SyncFromAudio();
            SyncTutorialToggle();
            // Kok aktif kalir (Esc Update'i islemeli); gizlenen kismi paneldir.
            _panelObject = UiLookup.FindObject(transform, "SettingsPanel");
            SetPanelVisible(false);
            IsOpen = false;
        }

        private void SetPanelVisible(bool visible)
        {
            if (_panelObject != null) _panelObject.SetActive(visible);
            else gameObject.SetActive(visible);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                if (IsOpen) Close();
                else Open();
            }
        }

        public void Open()
        {
            SyncFromAudio();
            SyncTutorialToggle();
            RefreshResolutionSelection();
            SetPanelVisible(true);
            IsOpen = true;
        }

        public void Close()
        {
            SetPanelVisible(false);
            IsOpen = false;
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        private void SyncFromAudio()
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null) return;
            if (_masterSlider != null) _masterSlider.SetValueWithoutNotify(audio.MasterVolume);
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(audio.SfxVolume);
            if (_fullscreenToggle != null) _fullscreenToggle.SetIsOnWithoutNotify(Screen.fullScreen);
        }

        // UX-D: "Kara Necmi tips" anahtari. Durum PlayerPrefs + GameState
        // bayraginda tutulur; TutorialController balonu buna gore gizler.
        private void SyncTutorialToggle()
        {
            if (_tutorialToggle == null) return;
            bool disabled = PlayerPrefs.GetInt(TutorialController.DisabledPlayerPrefKey, 0) == 1;
            if (!disabled)
            {
                HouseEdge.Core.GameSession session = HouseEdge.Core.GameSession.Instance;
                if (session != null && session.State != null
                    && !HouseEdge.Simulation.NecmiTutorialSession.IsEnabled(session.State))
                {
                    disabled = HouseEdge.Simulation.NecmiTutorialSession.GetFlagBool(
                        session.State, HouseEdge.Simulation.NecmiTutorialSession.DisabledFlagKey);
                }
            }
            _tutorialToggle.SetIsOnWithoutNotify(!disabled);
        }

        private void SetTutorialEnabled(bool enabled)
        {
            TutorialController tutorial = FindAnyObjectByType<TutorialController>(FindObjectsInactive.Include);
            if (tutorial != null)
            {
                tutorial.SetDisabledFromSettings(!enabled);
                return;
            }
            PlayerPrefs.SetInt(TutorialController.DisabledPlayerPrefKey, enabled ? 0 : 1);
            PlayerPrefs.Save();
            HouseEdge.Core.GameSession session = HouseEdge.Core.GameSession.Instance;
            if (session != null && session.State != null)
            {
                HouseEdge.Simulation.NecmiTutorialSession.SetDisabled(session.State, !enabled);
            }
        }

        private void SetResolution(int width, int height)
        {
            bool fullscreen = _fullscreenToggle != null && _fullscreenToggle.isOn;
            Screen.SetResolution(width, height,
                fullscreen ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.Windowed);
            _selectedResolutionHeight = width <= 1280 && height <= 720 ? 720 : 1080;
            RefreshResolutionSelection();
        }

        // R8: secili cozunurluk altin zemin + koyu metin; secili olmayan lacivert
        // + altin cerceve. Ayarlar panelinin krem/lacivert/altin diliyle tutarli.
        private void RefreshResolutionSelection()
        {
            ApplyResolutionState(_resolution1920Button, _selectedResolutionHeight == 1080);
            ApplyResolutionState(_resolution720Button, _selectedResolutionHeight == 720);
        }

        private static void ApplyResolutionState(Button button, bool selected)
        {
            if (button == null) return;
            Image image = button.GetComponent<Image>();
            if (image != null)
                image.color = selected ? SelectedResolutionColor : UnselectedResolutionColor;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
                label.color = selected ? SelectedResolutionTextColor : UnselectedResolutionTextColor;
            Outline outline = button.GetComponent<Outline>();
            if (outline != null)
            {
                outline.effectColor = selected
                    ? UiTheme.Cream100
                    : UiTheme.WithAlpha(UiTheme.GoldBorder, 0.65f);
                outline.effectDistance = selected ? new Vector2(2f, -2f) : new Vector2(1.5f, -1.5f);
            }
        }

        private void EnsureToggleOutline(string toggleName)
        {
            Transform toggle = UiLookup.FindChild(transform, toggleName);
            if (toggle == null) return;
            if (toggle.GetComponent<Outline>() == null)
            {
                Outline outline = toggle.gameObject.AddComponent<Outline>();
                outline.effectColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.85f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }
        }

        private void EnsureSliderTrackContrast(string sliderName)
        {
            Transform slider = UiLookup.FindChild(transform, sliderName);
            if (slider == null) return;
            Transform background = slider.Find("Background");
            if (background == null) return;
            Image image = background.GetComponent<Image>();
            if (image != null) image.color = UiTheme.Hex("46586D");
        }
    }
}
