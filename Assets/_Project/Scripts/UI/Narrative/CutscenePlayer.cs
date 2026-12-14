using System;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Siyah bantli kisa ara sahne oynatici (W3/D-20): ust/alt siyah
    /// bantlar, ortada kare gorseli + altyazi. Space veya fare tiklamasi
    /// bir sonraki kareye gecer; son karede ya da Skip ile kapanir ve
    /// Finished firlatir. Saf durum makinesi CutsceneSession'dadir.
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

        // Panel inaktif kurulursa Awake ertelenir ve ilk Play() kendini
        // gizlerdi; tembel kurulum bunu onler (QA r6).
        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _caption = UiLookup.FindText(transform, "CaptionText");
            _speaker = UiLookup.FindText(transform, "SpeakerText");
            _title = UiLookup.FindText(transform, "TitleText");
            _progress = UiLookup.FindText(transform, "ProgressText");
            _frameImage = UiLookup.FindImage(transform, "FrameImage");
            UiFontRegistry.ApplyBody(_caption);
            UiFontRegistry.ApplyBody(_speaker);
            UiFontRegistry.ApplyTitle(_title);
            UiFontRegistry.ApplyBody(_progress);
            UiLookup.FindButton(transform, "SkipButton", delegate
            {
                AudioManager.Click();
                Skip();
            });
            gameObject.SetActive(false);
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
            ApplySprite(_frameImage, frame != null ? frame.ImageId : "");
        }

        private void Finish()
        {
            gameObject.SetActive(false);
            if (!_finishedRaised)
            {
                _finishedRaised = true;
                if (Finished != null) Finished();
            }
        }

        private static void ApplySprite(Image image, string imageId)
        {
            if (image == null || string.IsNullOrEmpty(imageId)) return;
            Sprite sprite = Resources.Load<Sprite>(imageId);
            if (sprite != null) image.sprite = sprite;
        }
    }
}
