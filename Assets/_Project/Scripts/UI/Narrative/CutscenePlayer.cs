using System;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    public enum CutsceneSpeakerPortrait
    {
        None = 0,
        KaraNecmi = 1,
        CommissionerHaydar = 2,
        Riza = 3
    }

    /// <summary>
    /// Siyah bantli kisa ara sahne oynatici (W3/D-20): ust/alt bantlar,
    /// ortada 16:9 kare gorseli + guvenli alt bantta konusmaci portresi,
    /// konusmaci adi ve 24 px altyazi. Space veya fare tiklamasi bir sonraki
    /// kareye gecer; son karede ya da Skip ile kapanir ve Finished firlatir.
    /// Acikken HUD/plan/host/ogretici gizlenir. Saf durum makinesi
    /// CutsceneSession'dadir.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float TopBarHeight = 110f;
        public const float BottomBarHeight = 180f;
        public const float TitleMaxFontSize = 42f;
        public const float TitleMinFontSize = 28f;
        public const float SpeakerFontSize = 20f;
        // Altyazi 24 px okunur kalir; otomatik kucultme en fazla 22 px'e iner.
        public const float CaptionMaxFontSize = 24f;
        public const float CaptionMinFontSize = 22f;
        public const float ProgressFontSize = 18f;
        // P11C Opening Night 2/3 ve 3/3 kareleri (1/3 mevcut cut_opening_night_tier1).
        public const string OpeningTier1Page1Key = "cut_opening_night_tier1";
        public const string OpeningTier1Page2Key = "cut_opening_night_tier1_2";
        public const string OpeningTier1Page3Key = "cut_opening_night_tier1_3";

        // 16:9 kesit cercevesi (1344x756) ust/alt bantlarin arasina ortalanir.
        public static readonly Rect FrameRect = new Rect(288f, 127f, 1344f, 756f);
        public static readonly Rect FrameBackdropRect = new Rect(280f, 119f, 1360f, 772f);
        public static readonly Rect TitleRect = new Rect(160f, 22f, 1600f, 64f);
        // Guvenli alt bant: portre sol altta, altyazi/konusmaci onun saginda;
        // SKIP ve ilerleme sag kenarda ayni hizada.
        public static readonly Rect PortraitRect = new Rect(56f, 948f, 84f, 84f);
        public static readonly Rect SpeakerRect = new Rect(168f, 946f, 1372f, 30f);
        public static readonly Rect CaptionRect = new Rect(168f, 978f, 1372f, 76f);
        public static readonly Rect ProgressRect = new Rect(1600f, 954f, 160f, 26f);
        public static readonly Rect SkipRect = new Rect(1600f, 992f, 160f, 48f);
        // Tam opak gece siyahi; arkadaki sahne/paneller sizamaz.
        public static readonly Color BlackoutColor = new Color(0.012f, 0.016f, 0.024f, 1f);

        private readonly CutsceneSession _session = new CutsceneSession();
        private TextMeshProUGUI _caption;
        private TextMeshProUGUI _speaker;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _progress;
        private Image _frameImage;
        private GameObject _portraitRoot;
        private Image _portraitImage;
        private Button _skipButton;
        private bool _finishedRaised;
        private readonly NarrativeModalChrome _chrome = new NarrativeModalChrome();

        // Sahne kurucusu kesit gorsellerini baglar (Resources altinda degil).
        [SerializeField] private Sprite frameOpeningTier1;
        [SerializeField] private Sprite frameOpeningTier1Page2;
        [SerializeField] private Sprite frameOpeningTier1Page3;
        [SerializeField] private Sprite frameOpeningTier2;
        [SerializeField] private Sprite frameOpeningTier3;
        [SerializeField] private Sprite frameRaid;
        [SerializeField] private Sprite frameForeclosure;
        [SerializeField] private Sprite frameRankOne;
        // Konusan karakter portreleri: yalniz konusmaci adi eslesince gosterilir.
        [SerializeField] private Sprite portraitKaraNecmi;
        [SerializeField] private Sprite portraitCommissionerHaydar;
        [SerializeField] private Sprite portraitRiza;

        public event Action Finished;

        public bool IsPlaying
        {
            get { return _session.IsPlaying; }
        }

        public CutsceneSession Session
        {
            get { return _session; }
        }

        private bool _initialized;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void OnDestroy()
        {
            _chrome.Restore();
        }

        /// <summary>Konusmaci adindan portre anahtari (saf; test edilebilir).</summary>
        public static CutsceneSpeakerPortrait ResolvePortraitKey(string speaker)
        {
            if (string.IsNullOrWhiteSpace(speaker)) return CutsceneSpeakerPortrait.None;
            string lower = speaker.ToLowerInvariant();
            if (lower.Contains("necmi")) return CutsceneSpeakerPortrait.KaraNecmi;
            if (lower.Contains("haydar") || lower.Contains("commissioner")) return CutsceneSpeakerPortrait.CommissionerHaydar;
            if (lower.Contains("riza") || lower.Contains("collector")) return CutsceneSpeakerPortrait.Riza;
            return CutsceneSpeakerPortrait.None;
        }

        /// <summary>Konusmaci adi buyuk harf etiket; bos ad bos satir.</summary>
        public static string FormatSpeakerLabel(string speaker)
        {
            return string.IsNullOrWhiteSpace(speaker) ? "" : speaker.Trim().ToUpperInvariant();
        }

        /// <summary>Opening Night sayfa sirasi (0..2) -> P11C illüstrasyon anahtari.</summary>
        public static string OpeningTier1FrameKeyForPage(int pageIndex)
        {
            switch (pageIndex)
            {
                case 0: return OpeningTier1Page1Key;
                case 1: return OpeningTier1Page2Key;
                case 2: return OpeningTier1Page3Key;
                default: return "";
            }
        }

        // Panel inaktif kurulursa Awake ertelenir ve ilk Play() kendini
        // gizlerdi; tembel kurulum bunu onler (QA r6).
        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            StretchRoot();
            _caption = UiLookup.FindText(transform, "CaptionText");
            _speaker = UiLookup.FindText(transform, "SpeakerText");
            _title = UiLookup.FindText(transform, "TitleText");
            _progress = UiLookup.FindText(transform, "ProgressText");
            _frameImage = UiLookup.FindImage(transform, "FrameImage");
            Transform portraitRoot = UiLookup.FindChild(transform, "SpeakerPortrait");
            _portraitRoot = portraitRoot != null ? portraitRoot.gameObject : null;
            _portraitImage = UiLookup.FindImage(transform, "SpeakerPortraitImage");
            Image blackout = UiLookup.FindImage(transform, "Blackout");
            if (blackout != null)
            {
                blackout.color = BlackoutColor;
                blackout.raycastTarget = true;
            }
            UiFontRegistry.ApplyBody(_caption);
            UiFontRegistry.ApplyBold(_speaker);
            TMP_FontAsset titleFont = UiFontRegistry.ResolveTitle();
            if (titleFont != null) UiFontRegistry.ApplyFont(_title, titleFont);
            UiFontRegistry.ApplySemiBold(_progress);
            ApplyCleanInk(_title);
            ApplyCleanInk(_speaker);
            ApplyCleanInk(_caption);
            ApplyCleanInk(_progress);

            if (_title != null)
            {
                _title.color = UiTheme.Light100;
                _title.enableAutoSizing = true;
                _title.fontSizeMax = TitleMaxFontSize;
                _title.fontSizeMin = TitleMinFontSize;
                _title.textWrappingMode = TextWrappingModes.NoWrap;
                _title.overflowMode = TextOverflowModes.Truncate;
            }
            if (_speaker != null)
            {
                _speaker.color = UiTheme.Amber300;
                _speaker.enableAutoSizing = false;
                _speaker.fontSize = SpeakerFontSize;
                _speaker.characterSpacing = 1.5f;
                _speaker.textWrappingMode = TextWrappingModes.NoWrap;
                _speaker.overflowMode = TextOverflowModes.Truncate;
            }
            if (_caption != null)
            {
                _caption.color = UiTheme.Light100;
                _caption.alignment = TextAlignmentOptions.Left;
                _caption.enableAutoSizing = true;
                _caption.fontSizeMax = CaptionMaxFontSize;
                _caption.fontSizeMin = CaptionMinFontSize;
                _caption.lineSpacing = 4f;
                _caption.textWrappingMode = TextWrappingModes.Normal;
                _caption.overflowMode = TextOverflowModes.Truncate;
            }
            if (_progress != null)
            {
                _progress.color = UiTheme.Light400;
                _progress.enableAutoSizing = false;
                _progress.fontSize = ProgressFontSize;
                _progress.textWrappingMode = TextWrappingModes.NoWrap;
                _progress.overflowMode = TextOverflowModes.Ellipsis;
            }
            if (_frameImage != null) _frameImage.preserveAspect = true;
            if (_portraitRoot != null) _portraitRoot.SetActive(false);

            UiLookup.FindButton(transform, "SkipButton", delegate
            {
                AudioManager.Click();
                Skip();
            });
            _skipButton = UiLookup.FindComponent<Button>(transform, "SkipButton");
            if (_skipButton != null) UiFocusRing.Ensure(_skipButton.gameObject);
            gameObject.SetActive(false);
        }

        private static void ApplyCleanInk(TextMeshProUGUI text)
        {
            if (text == null) return;
            Shadow shadow = text.GetComponent<Shadow>();
            if (shadow != null) shadow.enabled = false;
            Outline outline = text.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            Material shared = text.fontSharedMaterial;
            if (shared == null || !NewspaperPanel.NeedsUnderlayCleanup(shared)) return;
            Material instance = text.fontMaterial;
            if (instance == null) return;
            if (instance.HasProperty("_UnderlayOffsetX")) instance.SetFloat("_UnderlayOffsetX", 0f);
            if (instance.HasProperty("_UnderlayOffsetY")) instance.SetFloat("_UnderlayOffsetY", 0f);
            if (instance.HasProperty("_UnderlayDilate")) instance.SetFloat("_UnderlayDilate", 0f);
            if (instance.HasProperty("_UnderlaySoftness")) instance.SetFloat("_UnderlaySoftness", 0f);
            if (instance.HasProperty("_OutlineWidth")) instance.SetFloat("_OutlineWidth", 0f);
        }

        // Kok panel her zaman tam ekran; eski prefabda esnek degilse bile
        // backdrop ve bantlar 1920x1080 referansini kaplasin.
        private void StretchRoot()
        {
            RectTransform rect = transform as RectTransform;
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        public void Play(CutsceneEntry entry)
        {
            EnsureInitialized();
            _session.Play(entry);
            _finishedRaised = false;
            if (_session.IsFinished)
            {
                Finish();
                return;
            }
            UiLookup.SetText(_title, entry != null ? entry.TitleEn : "");
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _chrome.Apply(gameObject);
            RefreshFrame();
            // A11Y18-01: cutscene SKIP düğmesi odaklanabilir; Space ilerletir, Esc/SKIP kapatır.
            FocusNavigator.OpenPanel(this, gameObject, new[] { "SkipButton" }, delegate { Skip(); });
        }

        /// <summary>Bir sonraki kareye gec; son kareden sonra oynatici kapanir.</summary>
        public bool Advance()
        {
            if (!_session.IsPlaying) return false;
            bool changed = _session.Advance();
            if (changed && _session.IsFinished)
            {
                Finish();
                return true;
            }
            if (changed) RefreshFrame();
            return changed;
        }

        public void Skip()
        {
            _session.Skip();
            Finish();
        }

        private void Update()
        {
            if (!_session.IsPlaying) return;
            Keyboard keyboard = Keyboard.current;
            bool spacePressed = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
            Mouse mouse = Mouse.current;
            bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
            if (spacePressed || clicked)
            {
                Advance();
            }
        }

        private void RefreshFrame()
        {
            CutsceneFrame frame = _session.CurrentFrame;
            string caption = frame != null ? frame.CaptionEn : "";
            string speakerName = frame != null ? frame.SpeakerEn : "";
            UiLookup.SetText(_caption, caption);
            UiLookup.SetText(_speaker, FormatSpeakerLabel(speakerName));
            UiLookup.SetText(_progress, _session.ProgressText);
            ApplySpeakerPortrait(speakerName);
            ApplyFrameSprite(frame != null ? frame.ImageId : "");
        }

        private void ApplySpeakerPortrait(string speakerName)
        {
            CutsceneSpeakerPortrait key = ResolvePortraitKey(speakerName);
            Sprite portrait = ResolvePortraitSprite(key);
            if (_portraitImage != null)
            {
                _portraitImage.sprite = portrait;
                _portraitImage.enabled = portrait != null;
            }
            if (_portraitRoot != null) _portraitRoot.SetActive(portrait != null);
        }

        private Sprite ResolvePortraitSprite(CutsceneSpeakerPortrait key)
        {
            switch (key)
            {
                case CutsceneSpeakerPortrait.KaraNecmi: return portraitKaraNecmi;
                case CutsceneSpeakerPortrait.CommissionerHaydar: return portraitCommissionerHaydar;
                case CutsceneSpeakerPortrait.Riza: return portraitRiza;
                default: return null;
            }
        }

        private void Finish()
        {
            FocusNavigator.CloseScope(this);
            _chrome.Restore();
            gameObject.SetActive(false);
            if (!_finishedRaised)
            {
                _finishedRaised = true;
                if (Finished != null) Finished();
            }
        }

        private void ApplyFrameSprite(string imageId)
        {
            if (_frameImage == null) return;
            Sprite sprite = ResolveFrameSprite(imageId);
            if (sprite != null) _frameImage.sprite = sprite;
        }

        private Sprite ResolveFrameSprite(string imageId)
        {
            Sprite mapped = null;
            switch (imageId)
            {
                case OpeningTier1Page1Key: mapped = frameOpeningTier1; break;
                case OpeningTier1Page2Key:
                    mapped = frameOpeningTier1Page2 != null ? frameOpeningTier1Page2 : frameOpeningTier1;
                    break;
                case OpeningTier1Page3Key:
                    mapped = frameOpeningTier1Page3 != null ? frameOpeningTier1Page3 : frameOpeningTier1;
                    break;
                case "cut_opening_club_tier2": mapped = frameOpeningTier2; break;
                case "cut_opening_casino_tier3": mapped = frameOpeningTier3; break;
                case "cut_first_raid": mapped = frameRaid; break;
                case "cut_foreclosure": mapped = frameForeclosure; break;
                case "cut_rank_one": mapped = frameRankOne; break;
            }
            if (mapped != null) return mapped;
            if (!string.IsNullOrEmpty(imageId))
            {
                Sprite loaded = Resources.Load<Sprite>(imageId);
                if (loaded != null) return loaded;
            }
            return null;
        }
    }
}
