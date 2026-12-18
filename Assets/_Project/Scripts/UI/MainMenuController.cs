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
        // HCI18-05: kayıt varken NEW GAME ikincil (uyarı çipli), CONTINUE birincil altın.
        public const float NewGameWarningWidth = 196f;
        public const string NewGameWarningText = "OVERWRITES SAVE";
        public const string PrimaryRoleWhenSave = "Continue";
        public const string SecondaryRoleWhenSave = "NewGame";

        // UI-G2: logo alti altin kimlik satiri + buton ikonlari (22 px).
        public const string MenuTagline = "EST. 1987 · HARBOR CITY";
        public const float TaglineY = 196f;
        public const float TaglineWidth = 420f;
        public const float TaglineHeight = 24f;
        public const float TaglineFontSize = 18f;
        public const float ButtonIconSize = 22f;
        public const float ButtonIconInset = 22f;

        public static readonly Color TaglineColor = UiTheme.Gold400;
        public static readonly Color WarmLampColor = UiTheme.Gold400;
        public static readonly Color PoliceRedColor = UiTheme.Hex("C2453C");
        public static readonly Color PoliceBlueColor = UiTheme.Hex("4A6BC6");

        /// <summary>Menu satiri sirasina gore ikon anahtarlari.</summary>
        public static readonly string[] MenuIconKeys =
        {
            "ui_g_icon_play", "ui_g_icon_clock", "ui_g_icon_folder",
            "ui_g_icon_gear", "ui_g_icon_star", "ui_g_icon_exit"
        };

        public static string MenuIconKey(int index)
        {
            if (index < 0 || index >= MenuIconKeys.Length) return "ui_g_icon_play";
            return MenuIconKeys[index];
        }

        /// <summary>Logo alti kimlik satiri (merkez-origin, 1920×1080).</summary>
        public static Rect MenuTaglineRect()
        {
            return new Rect(MenuColumnCenterX - TaglineWidth * 0.5f,
                TaglineY - TaglineHeight * 0.5f, TaglineWidth, TaglineHeight);
        }

        /// <summary>Menü butonundaki ikonun ekran dikdörtgeni (merkez-origin).</summary>
        public static Rect MenuButtonIconRect(int index)
        {
            Rect button = MenuButtonRect(index);
            return new Rect(button.x + ButtonIconInset,
                button.y + (button.height - ButtonIconSize) * 0.5f,
                ButtonIconSize, ButtonIconSize);
        }

        /// <summary>Etiket alaninin sol kenari (ikonun saginda, 10 px bosluk).</summary>
        public static float MenuButtonLabelLeft(int index)
        {
            Rect icon = MenuButtonIconRect(index);
            return icon.xMax + 10f;
        }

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

        /// <summary>HCI18-05: kayıt varken NEW GAME satırının sağındaki "OVERWRITES SAVE" uyarı çipi.</summary>
        public static Rect NewGameWarningRect()
        {
            Vector2 newGameCenter = MenuButtonCenter(0);
            float x = newGameCenter.x + UiTheme.MenuButtonWidth * 0.5f + ContinueHintGap;
            return new Rect(x, newGameCenter.y - ContinueHintHeight * 0.5f,
                NewGameWarningWidth, ContinueHintHeight);
        }

        // W3 kayıt slotu paneli tip güvenli çözülür (bkz. ResolveSlotsPanel);
        // isim tabanlı arama yok.

        private GameSession _session;
        private CharacterCreationPanel _creationPanel;
        private PauseSettingsPanel _settingsPanel;
        private SaveSlotsPanel _slotsPanel;
        [SerializeField] private Sprite goldButtonSprite;
        [SerializeField] private Sprite creamButtonSprite;
        private Button _newGameButton;
        private Button _continueButton;
        private Button _loadButton;
        private Image _newGameImage;
        private Image _continueImage;
        private Sprite _newGameDefaultSprite;
        private Sprite _continueDefaultSprite;
        private TextMeshProUGUI _newGameLabel;
        private Image _newGameIcon;
        private GameObject _newGameWarningObject;
        private TextMeshProUGUI _continueLabel;
        private Image _continueIcon;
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
        private Image _warmGlow;
        private Image _warmGlowLeft;
        private Image _policeGlow;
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
            _newGameButton = UiLookup.FindButton(transform, "NewGameButton", OnNewGameClicked);
            _continueButton = UiLookup.FindButton(transform, "ContinueButton", OnContinueClicked);
            _loadButton = UiLookup.FindButton(transform, "LoadButton", OnLoadClicked);
            _newGameImage = _newGameButton != null ? _newGameButton.GetComponent<Image>() : null;
            _continueImage = _continueButton != null ? _continueButton.GetComponent<Image>() : null;
            _newGameDefaultSprite = _newGameImage != null ? _newGameImage.sprite : null;
            _continueDefaultSprite = _continueImage != null ? _continueImage.sprite : null;
            _newGameLabel = UiLookup.FindText(transform, "NewGameButton/Label");
            _newGameIcon = UiLookup.FindImage(transform, "NewGameButton/Icon");
            _newGameWarningObject = UiLookup.FindObject(transform, "NewGameWarningText");
            if (_newGameWarningObject == null)
                _newGameWarningObject = UiLookup.FindObject(transform, "MenuColumn/NewGameWarningText");
            // Eski prefab'larda da çalışsın: uyarı çipi yoksa çalışma anında kurulur.
            if (_newGameWarningObject == null) _newGameWarningObject = EnsureNewGameWarningObject();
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
            _continueIcon = UiLookup.FindImage(transform, "ContinueButton/Icon");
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
            if (note != null) note.color = UiTheme.Ink900;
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
            _warmGlow = UiLookup.FindImage(transform, "WarmLampGlow");
            _warmGlowLeft = UiLookup.FindImage(transform, "WarmLampGlowLeft");
            _policeGlow = UiLookup.FindImage(transform, "PolicePulse");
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
            // HCI18-05: kayıt varken CONTINUE birincil altın, NEW GAME ikincil krem + uyarı çipi.
            ApplyMenuButtonRole(_continueButton, _continueImage, _continueLabel, _continueIcon,
                hasSave, _continueDefaultSprite);
            ApplyMenuButtonRole(_newGameButton, _newGameImage, _newGameLabel, _newGameIcon,
                !hasSave, _newGameDefaultSprite);
            if (_newGameWarningObject != null && _newGameWarningObject.activeSelf != hasSave)
                _newGameWarningObject.SetActive(hasSave);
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
                    ? UiTheme.ButtonTextColorFor(ButtonVariant.Primary)
                    : ContinueDisabledTextColor;
            }
            if (_continueIcon != null)
            {
                _continueIcon.color = hasSave ? UiTheme.Ink900 : ContinueDisabledTextColor;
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
            if (_loadButton != null)
            {
                // HCI18-33: kayıt yokken LOAD GAME pasif (krem/aktif görünmez).
                _loadButton.interactable = hasSave;
                ColorBlock loadColors = _loadButton.colors;
                loadColors.disabledColor = ContinueDisabledTint;
                _loadButton.colors = loadColors;
            }
        }

        private GameObject EnsureNewGameWarningObject()
        {
            Transform column = UiLookup.FindChild(transform, "MenuColumn");
            if (column == null) column = transform;
            var obj = new GameObject("NewGameWarningText", typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(column, false);
            Rect rect = NewGameWarningRect();
            var rectTransform = obj.GetComponent<RectTransform>();
            rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f);
            rectTransform.sizeDelta = new Vector2(rect.width, rect.height);
            Image image = obj.GetComponent<Image>();
            UiRoundedStyle.ApplySurface(image, UiTheme.Amber300);
            image.raycastTarget = false;
            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(0f, -4f);
            shadow.useGraphicAlpha = true;
            TextMeshProUGUI label = UiGameCards.Label(obj.transform, "NewGameWarningLabel",
                NewGameWarningText, 16f, UiTheme.Ink900, true, TextAlignmentOptions.Center, 1.2f);
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(8f, 1f);
            labelRect.offsetMax = new Vector2(-8f, -1f);
            obj.SetActive(false);
            return obj;
        }

        private void ApplyMenuButtonRole(Button button, Image image, TextMeshProUGUI label, Image icon,
            bool primary, Sprite defaultSprite)
        {
            if (button == null) return;
            if (image != null)
            {
                Sprite roleSprite = primary ? goldButtonSprite : creamButtonSprite;
                if (roleSprite == null) roleSprite = defaultSprite;
                if (roleSprite != null)
                {
                    image.sprite = roleSprite;
                    image.type = Image.Type.Sliced;
                    image.color = Color.white;
                }
                else
                {
                    image.sprite = null;
                    image.color = UiTheme.ButtonColorFor(primary ? ButtonVariant.Primary : ButtonVariant.Secondary);
                }
            }
            if (label != null) label.color = UiTheme.ButtonTextColorFor(primary ? ButtonVariant.Primary : ButtonVariant.Secondary);
            if (icon != null) icon.color = UiTheme.Ink900;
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

        public enum ContinueRoute
        {
            None = 0,
            LoadAutosave = 1,
            OpenSlots = 2,
        }

        /// <summary>
        /// Continue son otomatik kaydı doğrudan yükler (QA rehberi: "Save &amp; return to
        /// menu → Continue: son otomatik kayıt yüklenir"). Otomatik kayıt yoksa kayıt
        /// kartları açılır; Load Game her zaman kartları açar. Eskiden Continue da
        /// kartları açıyordu, iki düğme aynı işi yapıyordu.
        /// </summary>
        public static ContinueRoute ResolveContinueRoute(bool hasAutosave, bool hasSlotsPanel)
        {
            if (hasAutosave) return ContinueRoute.LoadAutosave;
            return hasSlotsPanel ? ContinueRoute.OpenSlots : ContinueRoute.None;
        }

        private void ContinueInternal()
        {
            if (_session == null) return;
            ContinueRoute route = ResolveContinueRoute(_session.HasSlot(SaveSlots.Autosave),
                ResolveSlotsPanel() != null);
            if (route == ContinueRoute.LoadAutosave && _session.TryLoadSlot(SaveSlots.Autosave))
            {
                RouteToLoadedGame(_session.State);
                return;
            }
            // Otomatik kayıt yok ya da okunamadı: manuel yuvalar kartlardan seçilir.
            if (OpenSlotsPanel()) return;
            RefreshContinue();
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
            UpdateMenuGlow(t);
        }

        // UI-G2: cok hafif sahne isigi — kapi/lamba cevresinde sicak altin
        // nabiz, uzakta polis lambasi kirmizi-mavi gecisi (tepe alfa 0.14).
        private void UpdateMenuGlow(float t)
        {
            if (_warmGlow != null)
            {
                float alpha = 0.13f + 0.035f * (0.5f + 0.5f * Mathf.Sin(t * 0.8f));
                _warmGlow.color = new Color(WarmLampColor.r, WarmLampColor.g, WarmLampColor.b, alpha);
            }
            if (_warmGlowLeft != null)
            {
                float alpha = 0.08f + 0.025f * (0.5f + 0.5f * Mathf.Sin(t * 0.55f + 1.7f));
                _warmGlowLeft.color = new Color(WarmLampColor.r, WarmLampColor.g, WarmLampColor.b, alpha);
            }
            if (_policeGlow != null)
            {
                float phase = 0.5f + 0.5f * Mathf.Sin(t * 1.9f);
                Color tint = Color.Lerp(PoliceBlueColor, PoliceRedColor, phase);
                float alpha = 0.05f + 0.09f * Mathf.Abs(phase * 2f - 1f);
                _policeGlow.color = new Color(tint.r, tint.g, tint.b, alpha);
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
