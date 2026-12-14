using System;
using HouseEdge.Managers;
using HouseEdge.Simulation;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Gazete manseti paneli (W3/D-20): krem gazete kagidi uzerine
    /// masthead + manset + alt baslik + fotograf + govde + yan haber yazar.
    /// Director Show(entry) ile acar; kapaninca Closed firlatir (kuyruktaki
    /// sonraki parca gosterilir). Acikken HUD/plan/host/ogretici gizlenir.
    /// </summary>
    public class NewspaperPanel : MonoBehaviour
    {
        private TextMeshProUGUI _headline;
        private TextMeshProUGUI _subheadline;
        private TextMeshProUGUI _body;
        private TextMeshProUGUI _photoCaption;
        private Image _templateImage;
        private Image _photoImage;
        private Image _photoFrame;
        private GameObject _paperDecor;
        private readonly NarrativeModalChrome _chrome = new NarrativeModalChrome();

        // Sahne kurucusu (SceneBuilder) gercek gorselleri baglar; kayit
        // dosyasindaki ImageId sablon anahtaridir, foto icin kullanilmaz.
        [SerializeField] private Sprite photoDefault;
        [SerializeField] private Sprite photoFirstVenue;
        [SerializeField] private Sprite photoRankChanged;
        [SerializeField] private Sprite photoRankOne;
        [SerializeField] private Sprite photoRaid;
        [SerializeField] private Sprite photoBigJackpot;
        [SerializeField] private Sprite photoForeclosure;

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

        private void OnDestroy()
        {
            _chrome.Restore();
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
            _photoCaption = UiLookup.FindText(transform, "PhotoCaptionText");
            _templateImage = UiLookup.FindImage(transform, "TemplateImage");
            _photoImage = UiLookup.FindImage(transform, "PhotoImage");
            _photoFrame = UiLookup.FindImage(transform, "PhotoFrame");
            Transform decor = UiLookup.FindChild(transform, "PaperDecor");
            _paperDecor = decor != null ? decor.gameObject : null;

            TMPro.TMP_FontAsset titleFont = UiFontRegistry.ResolveTitle();
            if (titleFont != null) UiFontRegistry.ApplyFont(_headline, titleFont);
            UiFontRegistry.ApplySemiBold(_subheadline);
            UiFontRegistry.ApplyBody(_body);
            UiFontRegistry.ApplyBody(_photoCaption);

            Color ink = UiTheme.PaperInk;
            Color muted = UiTheme.PaperMuted;
            if (_headline != null)
            {
                _headline.color = ink;
                _headline.enableAutoSizing = true;
                _headline.fontSizeMax = 46f;
                _headline.fontSizeMin = 26f;
                _headline.textWrappingMode = TextWrappingModes.Normal;
                _headline.overflowMode = TextOverflowModes.Truncate;
            }
            if (_subheadline != null)
            {
                _subheadline.color = muted;
                _subheadline.enableAutoSizing = true;
                _subheadline.fontSizeMax = 24f;
                _subheadline.fontSizeMin = 15f;
                _subheadline.textWrappingMode = TextWrappingModes.Normal;
                _subheadline.overflowMode = TextOverflowModes.Truncate;
            }
            if (_body != null)
            {
                _body.color = ink;
                _body.enableAutoSizing = true;
                _body.fontSizeMax = 21f;
                _body.fontSizeMin = 16f;
                _body.lineSpacing = 4f;
                _body.textWrappingMode = TextWrappingModes.Normal;
                _body.overflowMode = TextOverflowModes.Truncate;
            }
            if (_photoCaption != null) _photoCaption.color = muted;

            // P7 seffaf gazete sablonu varsa birincil zemin odur; yoksa kod
            // cizimi kagit dekoru gorunur (opak gri placeholder asla kullanilmaz).
            bool hasTemplate = _templateImage != null && _templateImage.sprite != null
                && _templateImage.sprite.name != "ui_newspaper_template";
            if (_templateImage != null) _templateImage.gameObject.SetActive(hasTemplate);
            if (_paperDecor != null) _paperDecor.SetActive(!hasTemplate);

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
            ApplyPhoto(entry);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _chrome.Apply(gameObject);
        }

        public void Close()
        {
            if (!gameObject.activeSelf)
            {
                return;
            }
            _chrome.Restore();
            gameObject.SetActive(false);
            if (Closed != null) Closed();
        }

        private void ApplyPhoto(NewspaperEntry entry)
        {
            Sprite photo = ResolvePhoto(entry);
            if (_photoImage != null)
            {
                if (photo != null)
                {
                    _photoImage.sprite = photo;
                    _photoImage.preserveAspect = true;
                    _photoImage.enabled = true;
                }
                else
                {
                    _photoImage.enabled = false;
                }
            }
            if (_photoFrame != null) _photoFrame.gameObject.SetActive(photo != null);
            UiLookup.SetText(_photoCaption, CaptionFor(entry));
        }

        private Sprite ResolvePhoto(NewspaperEntry entry)
        {
            string id = entry != null ? entry.Id : "";
            Sprite selected = null;
            switch (id)
            {
                case "first_venue": selected = photoFirstVenue; break;
                case "rank_changed": selected = photoRankChanged; break;
                case "rank_one": selected = photoRankOne; break;
                case "raid": selected = photoRaid; break;
                case "big_jackpot": selected = photoBigJackpot; break;
                case "foreclosure": selected = photoForeclosure; break;
            }
            if (selected != null) return selected;
            return photoDefault;
        }

        private static string CaptionFor(NewspaperEntry entry)
        {
            string id = entry != null ? entry.Id : "";
            switch (id)
            {
                case "first_venue": return "Harbor Bay - a new room opens its doors.";
                case "rank_changed": return "The waterfront ledger, read at dawn.";
                case "rank_one": return "A toast to the new king of the harbor.";
                case "raid": return "Inspectors arrive before the morning tide.";
                case "big_jackpot": return "The night the reels finally agreed.";
                case "foreclosure": return "Sealed shut before the gulls came back.";
                default: return "Harbor Bay - morning edition photograph.";
            }
        }
    }
}
