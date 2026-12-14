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

        private void Awake()
        {
            _headline = UiLookup.FindText(transform, "HeadlineText");
            _subheadline = UiLookup.FindText(transform, "SubheadlineText");
            _body = UiLookup.FindText(transform, "BodyText");
            _templateImage = UiLookup.FindImage(transform, "TemplateImage");
            UiFontRegistry.ApplyTitle(_headline);
            UiFontRegistry.ApplyBody(_subheadline);
            UiFontRegistry.ApplyBody(_body);
            UiLookup.FindButton(transform, "CloseButton", delegate
            {
                AudioManager.Click();
                Close();
            });
            gameObject.SetActive(false);
        }

        public void Show(NewspaperEntry entry)
        {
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
