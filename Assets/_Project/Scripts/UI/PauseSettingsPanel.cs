using HouseEdge.Managers;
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
        private GameObject _panelObject;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            _masterSlider = UiLookup.FindComponent<Slider>(transform, "MasterVolumeSlider");
            _sfxSlider = UiLookup.FindComponent<Slider>(transform, "SfxVolumeSlider");
            _fullscreenToggle = UiLookup.FindComponent<Toggle>(transform, "FullscreenToggle");
            _tutorialToggle = UiLookup.FindComponent<Toggle>(transform, "TutorialToggle");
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
        }
    }
}
