using System;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Telefon gorusmesi paneli (W3/D-20): ui_phone_template ustune arayan
    /// portresi + konusma metni. Komiser/Riza/Necmi aramalari director
    /// tarafindan Show(entry) ile acilir; kapaninca Closed firlatir.
    /// </summary>
    public class PhoneCallPanel : MonoBehaviour
    {
        private TextMeshProUGUI _caller;
        private TextMeshProUGUI _line;
        private TextMeshProUGUI _subLine;
        private Image _portraitImage;

        public event Action Closed;

        public bool IsOpen
        {
            get { return gameObject.activeSelf; }
        }

        private bool _initialized;

        private void Awake()
        {
            EnsureInitialized();
        }

        // Panel inaktif kurulursa Awake ertelenir ve ilk Show() kendini
        // gizlerdi; tembel kurulum bunu onler (QA r6).
        private void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _caller = UiLookup.FindText(transform, "CallerText");
            _line = UiLookup.FindText(transform, "LineText");
            _subLine = UiLookup.FindText(transform, "SubLineText");
            _portraitImage = UiLookup.FindImage(transform, "PortraitImage");
            UiFontRegistry.ApplyTitle(_caller);
            UiFontRegistry.ApplyBody(_line);
            UiFontRegistry.ApplyBody(_subLine);
            UiLookup.FindButton(transform, "CloseButton", delegate
            {
                AudioManager.Click();
                Close();
            });
            gameObject.SetActive(false);
        }

        public void Show(PhoneCallEntry entry)
        {
            EnsureInitialized();
            if (entry == null)
            {
                Close();
                return;
            }

            UiLookup.SetText(_caller, entry.CallerEn);
            UiLookup.SetText(_line, entry.LineEn);
            UiLookup.SetText(_subLine, entry.SubLineEn);
            ApplySprite(_portraitImage, entry.PortraitId);
            gameObject.SetActive(true);
        }

        public void Close()
        {
            if (!gameObject.activeSelf)
            {
                return;
            }
            gameObject.SetActive(false);
            if (Closed != null) Closed();
        }

        private static void ApplySprite(Image image, string imageId)
        {
            if (image == null || string.IsNullOrEmpty(imageId)) return;
            Sprite sprite = Resources.Load<Sprite>(imageId);
            if (sprite != null) image.sprite = sprite;
        }
    }
}
