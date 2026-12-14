using System;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Gazete manseti paneli (W3/D-20): ui_newspaper_template sablonu ustune
    /// TMP manset + alt baslik + govde yazar. Director Show(entry) ile acar;
    /// kapaninca Closed firlatir (kuyruktaki sonraki parca gosterilir).
    /// </summary>
    public class NewspaperPanel : MonoBehaviour
    {
        private TextMeshProUGUI _headline;
        private TextMeshProUGUI _subheadline;
        private TextMeshProUGUI _body;
        private Image _templateImage;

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
            _headline = UiLookup.FindText(transform, "HeadlineText");
            _subheadline = UiLookup.FindText(transform, "SubheadlineText");
            _body = UiLookup.FindText(transform, "BodyText");
            _templateImage = UiLookup.FindImage(transform, "TemplateImage");
            UiFontRegistry.ApplyTitle(_headline);
            UiFontRegistry.ApplySemiBold(_subheadline);
            UiFontRegistry.ApplyBody(_body);
            // Gazete sablonu krem zeminli; tema acik renkleri burada okunmaz,
            // metinler koyu murekkep rengine cekilir (QA r6).
            var ink = new Color(0.16f, 0.12f, 0.17f, 1f);
            if (_headline != null) _headline.color = ink;
            if (_subheadline != null) _subheadline.color = ink;
            if (_body != null) _body.color = ink;
            if (_headline != null)
            {
                _headline.textWrappingMode = TextWrappingModes.Normal;
                _headline.overflowMode = TextOverflowModes.Ellipsis;
            }
            if (_subheadline != null)
            {
                _subheadline.textWrappingMode = TextWrappingModes.NoWrap;
                _subheadline.overflowMode = TextOverflowModes.Ellipsis;
            }
            if (_body != null)
            {
                _body.textWrappingMode = TextWrappingModes.Normal;
                _body.overflowMode = TextOverflowModes.Ellipsis;
            }
            UiLookup.FindButton(transform, "CloseButton", delegate
            {
                AudioManager.Click();
                Close();
            });
            gameObject.SetActive(false);
        }

        public void Show(NewspaperEntry entry)
        {
            EnsureInitialized();
            if (entry == null)
            {
                Close();
                return;
            }

            UiLookup.SetText(_headline, entry.HeadlineEn);
            UiLookup.SetText(_subheadline, entry.SubheadlineEn);
            UiLookup.SetText(_body, entry.BodyEn);
            ApplySprite(_templateImage, entry.ImageId);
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
