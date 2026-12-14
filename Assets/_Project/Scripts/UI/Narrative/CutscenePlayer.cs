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
    /// <summary>
    /// Siyah bantli kisa ara sahne oynatici (W3/D-20): ust/alt bantlar,
    /// ortada kare gorseli + guvenli alt bantta altyazi. Space veya fare
    /// tiklamasi bir sonraki kareye gecer; son karede ya da Skip ile kapanir ve
    /// Finished firlatir. Acikken HUD/plan/host/ogretici gizlenir.
    /// Saf durum makinesi CutsceneSession'dadir.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        private readonly CutsceneSession _session = new CutsceneSession();
        private TextMeshProUGUI _caption;
        private TextMeshProUGUI _speaker;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _progress;
        private Image _frameImage;
        private bool _finishedRaised;
        private readonly NarrativeModalChrome _chrome = new NarrativeModalChrome();

        // Sahne kurucusu kesit gorsellerini baglar (Resources altinda degil).
        [SerializeField] private Sprite frameOpeningTier1;
        [SerializeField] private Sprite frameOpeningTier2;
        [SerializeField] private Sprite frameOpeningTier3;
        [SerializeField] private Sprite frameRaid;
        [SerializeField] private Sprite frameForeclosure;
        [SerializeField] private Sprite frameRankOne;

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
            Image blackout = UiLookup.FindImage(transform, "Blackout");
            if (blackout != null)
            {
                Color c = blackout.color;
                c.a = 1f;
                blackout.color = c;
            }
            UiFontRegistry.ApplyBody(_caption);
            UiFontRegistry.ApplyBold(_speaker);
            TMP_FontAsset titleFont = UiFontRegistry.ResolveTitle();
            if (titleFont != null) UiFontRegistry.ApplyFont(_title, titleFont);
            UiFontRegistry.ApplyBody(_progress);

            if (_title != null)
            {
                _title.color = UiTheme.Light100;
                _title.enableAutoSizing = true;
                _title.fontSizeMax = 42f;
                _title.fontSizeMin = 28f;
                _title.textWrappingMode = TextWrappingModes.NoWrap;
                _title.overflowMode = TextOverflowModes.Truncate;
            }
            if (_speaker != null)
            {
                _speaker.color = UiTheme.Amber300;
                _speaker.textWrappingMode = TextWrappingModes.NoWrap;
                _speaker.overflowMode = TextOverflowModes.Truncate;
            }
            if (_caption != null)
            {
                _caption.color = UiTheme.Light100;
                _caption.alignment = TextAlignmentOptions.Left;
                _caption.enableAutoSizing = true;
                _caption.fontSizeMax = 24f;
                _caption.fontSizeMin = 18f;
                _caption.lineSpacing = 6f;
                _caption.textWrappingMode = TextWrappingModes.Normal;
                _caption.overflowMode = TextOverflowModes.Truncate;
            }
            if (_progress != null) _progress.color = UiTheme.Light400;
            if (_frameImage != null) _frameImage.preserveAspect = true;

            UiLookup.FindButton(transform, "SkipButton", delegate
            {
                AudioManager.Click();
                Skip();
            });
            gameObject.SetActive(false);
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
            UiLookup.SetText(_caption, frame != null ? frame.CaptionEn : "");
            UiLookup.SetText(_speaker, frame != null && !string.IsNullOrEmpty(frame.SpeakerEn)
                ? frame.SpeakerEn + ":"
                : "");
            UiLookup.SetText(_progress, _session.ProgressText);
            ApplyFrameSprite(frame != null ? frame.ImageId : "");
        }

        private void Finish()
        {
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
                case "cut_opening_night_tier1": mapped = frameOpeningTier1; break;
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
