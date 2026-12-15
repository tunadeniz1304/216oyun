using System.Collections;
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
    /// Ana menü (UIS yenilemesi): tam ekran illüstrasyon arka plan (hafif
    /// paralaks + neon soluklanma), sol sütunda logo ve dikey butonlar
    /// (New Game / Continue / Load / Settings / Credits / Quit), sağ altta
    /// sürüm + sorumluluk notu, açılışta fade-in. Load paneli W3'ün kayıt
    /// slotlarıdır; bulunursa açılır, bulunmazsa Continue ile aynı kapıya
    /// gider. Credits paneli Resources/Credits metnini kaydırılabilir
    /// listede gösterir. Menü ambiyansı AudioManager üzerinden (varsa).
    /// Sorumluluk notu D-18/D-20'ye uygun sabit İngilizce metindir.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        public const string ResponsibilityNote =
            "This game is fiction and does not promote real gambling.";

        /// <summary>Resources altındaki credits metni (SceneBuilder CREDITS.md'den senkronlar).</summary>
        public const string CreditsResourceKey = "Credits";

        /// <summary>R8: CONTINUE pasif (kayıt yok) buton tinti — aktif kremden belirgin gri/soluk.</summary>
        public static readonly Color ContinueDisabledTint = new Color(0.75f, 0.75f, 0.73f, 0.86f);

        /// <summary>R8: CONTINUE pasif etiket rengi — gri zemin üzerinde ≥4.5:1 kontrast.</summary>
        public static readonly Color ContinueDisabledTextColor = UiTheme.Hex("1F2D3D");

        /// <summary>R8: pasif CONTINUE yanındaki "NO SAVE YET" kapsülü (krem zemin + koyu metin).</summary>
        public static readonly Color ContinueHintBackgroundColor = UiTheme.Cream100;
        public static readonly Color ContinueHintTextColor = UiTheme.Ink900;

        // R7: Menü sütunu geometrisi (merkez-origin, 1920×1080 referans) — kurucu
        // ve çakışma testleri aynı kaynağı kullanır.
        public const float MenuColumnCenterX = -640f;
        public const float MenuFirstButtonY = 40f;
        public const float ContinueHintWidth = 164f;
        public const float ContinueHintHeight = 36f;
        public const float ContinueHintGap = 14f;

        public static Vector2 MenuButtonCenter(int index)
        {
            return new Vector2(MenuColumnCenterX,
                MenuFirstButtonY - index * (UiTheme.MenuButtonHeight + UiTheme.ButtonSpacing));
        }

        public static Rect MenuButtonRect(int index)
        {
            Vector2 center = MenuButtonCenter(index);
            return new Rect(center.x - UiTheme.MenuButtonWidth * 0.5f,
                center.y - UiTheme.MenuButtonHeight * 0.5f,
                UiTheme.MenuButtonWidth, UiTheme.MenuButtonHeight);
        }

        /// <summary>CONTINUE satırının sağındaki "NO SAVE YET" kapsülü (merkez-origin).</summary>
        public static Rect ContinueHintRect()
        {
            Vector2 continueCenter = MenuButtonCenter(1);
            float x = continueCenter.x + UiTheme.MenuButtonWidth * 0.5f + ContinueHintGap;
            return new Rect(x, continueCenter.y - ContinueHintHeight * 0.5f,
                ContinueHintWidth, ContinueHintHeight);
        }

        // W3 kayıt slotu paneli tip güvenli çözülür (bkz. ResolveSlotsPanel);
        // isim tabanlı arama yok.

        private GameSession _session;
        private CharacterCreationPanel _creationPanel;
        private PauseSettingsPanel _settingsPanel;
        private SaveSlotsPanel _slotsPanel;
        private Button _continueButton;
        private Button _loadButton;
        private TextMeshProUGUI _continueLabel;
        private GameObject _continueHintObject;
        private Image _continueHintImage;
        private TextMeshProUGUI _continueHintLabel;
        private Outline _continueOutline;
        private GameObject _creditsPanelObject;
        private TextMeshProUGUI _creditsText;
        private Image _backgroundImage;
        private Image _logoImage;
        private Image _fadeOverlay;
        private CanvasGroup _columnGroup;
        private Vector2 _backgroundBasePosition;
        private bool _creditsOpen;
        private bool _ambienceStarted;
        private Coroutine _fadeRoutine;

        public bool HasSave
        {
            get { return _session != null && _session.HasAnySlot(); }
        }

        public bool IsCreditsOpen
        {
            get { return _creditsOpen; }
        }

        public void Bind(GameSession session, CharacterCreationPanel creationPanel, PauseSettingsPanel settingsPanel)
        {
            Bind(session, creationPanel, settingsPanel, null);
        }

        public void Bind(GameSession session, CharacterCreationPanel creationPanel, PauseSettingsPanel settingsPanel, SaveSlotsPanel slotsPanel)
        {
            _session = session;
            _creationPanel = creationPanel;
            _settingsPanel = settingsPanel;
            if (slotsPanel != null)
            {
                _slotsPanel = slotsPanel;
            }
            if (_slotsPanel == null)
            {
                _slotsPanel = FindAnyObjectByType<SaveSlotsPanel>(FindObjectsInactive.Include);
            }
            if (_slotsPanel != null)
            {
                _slotsPanel.Bind(session);
                _slotsPanel.SlotPicked -= OnSlotPicked;
                _slotsPanel.SlotPicked += OnSlotPicked;
                _slotsPanel.Closed -= OnSlotsClosed;
                _slotsPanel.Closed += OnSlotsClosed;
            }
            if (_creationPanel != null)
            {
                _creationPanel.Hidden -= OnCreationHidden;
                _creationPanel.Hidden += OnCreationHidden;
            }
            RefreshContinue();
        }

        private void OnSlotsClosed()
        {
            gameObject.SetActive(true);
            RefreshContinue();
        }

        private void OnSlotPicked(int slotId)
        {
            if (_session == null) return;
            if (!_session.TryLoadSlot(slotId)) { RefreshContinue(); return; }
            if (_slotsPanel != null) _slotsPanel.Close();
            RouteToLoadedGame(_session.State);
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
            _slotsPanel = FindAnyObjectByType<SaveSlotsPanel>(FindObjectsInactive.Include);
            if (_slotsPanel != null)
            {
                _slotsPanel.Bind(_session);
                _slotsPanel.SlotPicked += OnSlotPicked;
                _slotsPanel.Closed += OnSlotsClosed;
            }
            UiLookup.FindButton(transform, "NewGameButton", OnNewGameClicked);
            _continueButton = UiLookup.FindButton(transform, "ContinueButton", OnContinueClicked);
            _loadButton = UiLookup.FindButton(transform, "LoadButton", OnLoadClicked);
            UiLookup.FindButton(transform, "CreditsButton", delegate
            {
                AudioManager.Click();
                OpenCredits();
            });
            UiLookup.FindButton(transform, "SettingsButton", delegate
            {
                AudioManager.Click();
                if (_settingsPanel != null) _settingsPanel.Open();
            });
            UiLookup.FindButton(transform, "QuitButton", OnQuitClicked);
            UiLookup.FindButton(transform, "CreditsCloseButton", delegate
            {
                AudioManager.Click();
                CloseCredits();
            });

            _continueLabel = UiLookup.FindText(transform, "ContinueButton/Label");
            if (_continueLabel == null && _continueButton != null)
                _continueLabel = UiLookup.FindText(_continueButton.transform, "Label");
            _continueHintObject = UiLookup.FindObject(transform, "ContinueHintText");
            if (_continueHintObject == null)
                _continueHintObject = UiLookup.FindObject(transform, "MenuColumn/ContinueHintText");
            _continueHintImage = _continueHintObject != null ? _continueHintObject.GetComponent<Image>() : null;
            _continueHintLabel = _continueHintObject != null
                ? UiLookup.FindText(_continueHintObject.transform, "ContinueHintLabel")
                : null;
            if (_continueHintObject != null)
            {
                // R8: pasif ipucu krem kapsul + koyu metin (eski prefab'da da okunur kalir).
                if (_continueHintImage != null) _continueHintImage.color = ContinueHintBackgroundColor;
                if (_continueHintLabel != null) _continueHintLabel.color = ContinueHintTextColor;
            }

            TextMeshProUGUI note = UiLookup.FindText(transform, "ResponsibilityText");
            UiLookup.SetText(note, ResponsibilityNote);
            UiFontRegistry.ApplyBody(note);
            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            TMP_FontAsset displayFont = UiFontRegistry.ResolveTitle();
            if (title != null && displayFont != null)
            {
                title.font = displayFont;
                if (displayFont.material != null) title.material = displayFont.material;
            }

            TextMeshProUGUI version = UiLookup.FindText(transform, "VersionText");
            UiLookup.SetText(version, "v" + Application.version);
            UiFontRegistry.ApplySemiBold(version);

            _backgroundImage = UiLookup.FindImage(transform, "BackgroundImage");
            if (_backgroundImage != null)
            {
                _backgroundBasePosition = _backgroundImage.rectTransform.anchoredPosition;
            }
            _logoImage = UiLookup.FindImage(transform, "LogoImage");
            _fadeOverlay = UiLookup.FindImage(transform, "FadeOverlay");
            Transform column = UiLookup.FindChild(transform, "MenuColumn");
            _columnGroup = column != null ? column.GetComponent<CanvasGroup>() : null;

            _creditsPanelObject = UiLookup.FindObject(transform, "CreditsPanel");
            _creditsText = UiLookup.FindText(transform, "CreditsPanel/CreditsText");
            if (_creditsText == null) _creditsText = UiLookup.FindText(transform, "CreditsText");
            LoadCreditsText();
            CloseCredits();

            RefreshContinue();
        }

        private void OnEnable()
        {
            if (_session == null) _session = GameSession.Instance;
            RefreshContinue();
            StartFadeIn();
        }

        private void Start()
        {
            StartMenuAmbience();
        }

        private void OnDisable()
        {
            if (_fadeRoutine != null)
            {
                StopCoroutine(_fadeRoutine);
                _fadeRoutine = null;
            }
        }

        private void Update()
        {
            UpdateMenuMotion();
        }

        public void RefreshContinue()
        {
            if (_session == null) _session = GameSession.Instance;
            bool hasSave = HasSave;
            if (_continueButton != null)
            {
                _continueButton.interactable = hasSave;
                ColorBlock colors = _continueButton.colors;
                colors.disabledColor = ContinueDisabledTint;
                _continueButton.colors = colors;
                if (_continueOutline == null)
                {
                    _continueOutline = _continueButton.GetComponent<Outline>();
                    if (_continueOutline == null)
                        _continueOutline = _continueButton.gameObject.AddComponent<Outline>();
                    _continueOutline.effectColor = UiTheme.GoldBorder;
                    _continueOutline.effectDistance = new Vector2(2f, -2f);
                }
                // R8: kayit varken CONTINUE altin cerceveyle aktif gorunur;
                // pasifken cerceve kapali, gri ton + NO SAVE YET kapsulu.
                _continueOutline.enabled = hasSave;
            }
            // BUG-09 / QA r5 / R8: Continue pasifken diger krem butonlardan
            // belirgin ayirt edilir — gri tint + koyu-gri etiket + krem
            // "NO SAVE YET" kapsulu; kayit varsa ipucu gizlenir.
            if (_continueLabel != null)
            {
                _continueLabel.color = hasSave
                    ? UiTheme.ButtonTextColorFor(ButtonVariant.Secondary)
                    : ContinueDisabledTextColor;
            }
            if (_continueHintObject != null)
            {
                bool hintActive = !hasSave;
                if (_continueHintObject.activeSelf != hintActive) _continueHintObject.SetActive(hintActive);
                if (hintActive)
                {
                    if (_continueHintImage != null) _continueHintImage.color = ContinueHintBackgroundColor;
                    if (_continueHintLabel != null) _continueHintLabel.color = ContinueHintTextColor;
                }
            }
            if (_loadButton != null) _loadButton.interactable = hasSave || ResolveSlotsPanel() != null;
        }

        // ------------------------------------------------------------------
        // Butonlar
        // ------------------------------------------------------------------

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
            ContinueInternal();
        }

        private void OnLoadClicked()
        {
            AudioManager.Click();
            // W3 doğrudan bağlama: tip güvenli panel Open() ile açılır (kart
            // özetleri tazelenir); panel yoksa Continue ile aynı kapıya git.
            if (OpenSlotsPanel()) return;
            ContinueInternal();
        }

        private SaveSlotsPanel ResolveSlotsPanel()
        {
            if (_slotsPanel == null)
                _slotsPanel = FindAnyObjectByType<SaveSlotsPanel>(FindObjectsInactive.Include);
            return _slotsPanel;
        }

        /// <summary>W3 slot panelini baglayip acar ve menuyu gizler; panel yoksa false.</summary>
        private bool OpenSlotsPanel()
        {
            SaveSlotsPanel panel = ResolveSlotsPanel();
            if (panel == null || _session == null) return false;
            panel.Bind(_session);
            panel.SlotPicked -= OnSlotPicked;
            panel.SlotPicked += OnSlotPicked;
            panel.Closed -= OnSlotsClosed;
            panel.Closed += OnSlotsClosed;
            panel.Open();
            gameObject.SetActive(false);
            return true;
        }

        private void ContinueInternal()
        {
            if (_session == null) return;
            // W3: coklu slot paneli varsa Continue kartlari acar; yoksa
            // eski tek-slot autosave davranisi korunur (eski sahne varliklari).
            if (OpenSlotsPanel()) return;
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

        // ------------------------------------------------------------------
        // Credits
        // ------------------------------------------------------------------

        public void OpenCredits()
        {
            LoadCreditsText();
            if (_creditsPanelObject != null) _creditsPanelObject.SetActive(true);
            _creditsOpen = true;
        }

        public void CloseCredits()
        {
            if (_creditsPanelObject != null) _creditsPanelObject.SetActive(false);
            _creditsOpen = false;
        }

        private void LoadCreditsText()
        {
            if (_creditsText == null) return;
            TextAsset asset = Resources.Load<TextAsset>(CreditsResourceKey);
            if (asset != null && !string.IsNullOrEmpty(asset.text))
            {
                UiLookup.SetText(_creditsText, asset.text);
            }
            // Bulunamazsa SceneBuilder'ın prefab'a yazdığı gömülü metin kalır.
        }

        // ------------------------------------------------------------------
        // Açılış / arka plan hareketi
        // ------------------------------------------------------------------

        private void StartFadeIn()
        {
            if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
            _fadeRoutine = StartCoroutine(FadeInRoutine());
        }

        private IEnumerator FadeInRoutine()
        {
            float duration = UiTheme.FadeDurationSeconds;
            if (_columnGroup != null) _columnGroup.alpha = 0f;
            if (_fadeOverlay != null)
            {
                _fadeOverlay.gameObject.SetActive(true);
                _fadeOverlay.raycastTarget = false;
                Color c = _fadeOverlay.color;
                c.a = 1f;
                _fadeOverlay.color = c;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = duration > 0f ? Mathf.Clamp01(elapsed / duration) : 1f;
                if (_columnGroup != null) _columnGroup.alpha = k;
                if (_fadeOverlay != null)
                {
                    Color c = _fadeOverlay.color;
                    c.a = 1f - k;
                    _fadeOverlay.color = c;
                }
                yield return null;
            }

            if (_columnGroup != null) _columnGroup.alpha = 1f;
            if (_fadeOverlay != null) _fadeOverlay.gameObject.SetActive(false);
            _fadeRoutine = null;
        }

        // Ucuz ve tahsissiz: arka plan yavaş paralaks + neon soluklanma titremesi.
        private void UpdateMenuMotion()
        {
            float t = Time.unscaledTime;
            if (_backgroundImage != null)
            {
                Vector2 offset = _backgroundBasePosition;
                offset.x += Mathf.Sin(t * 0.12f) * 10f;
                offset.y += Mathf.Cos(t * 0.09f) * 6f;
                _backgroundImage.rectTransform.anchoredPosition = offset;

                float flicker = 0.97f + 0.03f * (0.5f + 0.5f * Mathf.Sin(t * 1.7f) * Mathf.Sin(t * 0.23f));
                _backgroundImage.color = new Color(flicker, flicker, flicker, 1f);
            }
            if (_logoImage != null)
            {
                float pulse = 0.94f + 0.06f * (0.5f + 0.5f * Mathf.Sin(t * 1.3f));
                Color c = _logoImage.color;
                c.a = pulse;
                _logoImage.color = c;
            }
        }

        private void StartMenuAmbience()
        {
            if (_ambienceStarted) return;
            _ambienceStarted = true;
            AudioManager audio = AudioManager.Instance;
            if (audio != null && audio.HasAmbienceClip(AmbienceKind.StreetRain))
            {
                audio.StartAmbience(AmbienceKind.StreetRain);
            }
        }

        // ------------------------------------------------------------------
        // Yönlendirme
        // ------------------------------------------------------------------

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
