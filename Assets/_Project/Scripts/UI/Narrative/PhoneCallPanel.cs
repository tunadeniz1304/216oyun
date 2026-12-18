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
    /// Telefon gorusmesi paneli (W3/D-20): ui_phone_template ustune arayan
    /// portresi + konusma metni. Komiser/Riza/Necmi aramalari director
    /// tarafindan Show(entry) ile acilir; kapaninca Closed firlatir.
    /// QA18 / HCI18-16: portre seri eslemeyle cozulur (Resources.Load yolu
    /// yoktu, hep prefab varsayilani komiser kaliyordu); eslesmeyen portre
    /// yanlis kisiyi gostermek yerine gizlenir.
    /// </summary>
    public class PhoneCallPanel : MonoBehaviour
    {
        public enum CallerPortrait
        {
            None = 0,
            CommissionerHaydar = 1,
            Riza = 2,
            KaraNecmi = 3
        }

        // SceneBuilder.Modals.BuildPhoneCallPanel bu seri alanlari prefab'a baglar.
        [SerializeField] private Sprite portraitCommissioner;
        [SerializeField] private Sprite portraitRiza;
        [SerializeField] private Sprite portraitNecmi;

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
            ApplyPortrait(entry);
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

        private void Update()
        {
            if (!gameObject.activeSelf) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            HandleDismissInput(keyboard.escapeKey.wasPressedThisFrame);
        }

        /// <summary>ESC ile kapatma (HCI18-16). Test edilebilir ortak kapatma yolu.</summary>
        public bool HandleDismissInput(bool escapePressed)
        {
            if (!escapePressed || !gameObject.activeSelf) return false;
            Close();
            return true;
        }

        /// <summary>
        /// Portre id'si (content/narrative/phone_calls.json portrait_id) once,
        /// bos/tanimsizsa arayan adi eslesir. Bilinmeyen portre None doner;
        /// panel yanlis portre gostermez.
        /// </summary>
        public static CallerPortrait ResolvePortraitKey(string portraitId, string callerEn = "")
        {
            CallerPortrait fromId = ResolvePortraitToken(portraitId);
            if (fromId != CallerPortrait.None) return fromId;
            return ResolvePortraitToken(callerEn);
        }

        private static CallerPortrait ResolvePortraitToken(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return CallerPortrait.None;
            string lower = value.ToLowerInvariant();
            if (lower.Contains("necmi")) return CallerPortrait.KaraNecmi;
            if (lower.Contains("haydar") || lower.Contains("commissioner")) return CallerPortrait.CommissionerHaydar;
            if (lower.Contains("riza") || lower.Contains("tefeci")) return CallerPortrait.Riza;
            return CallerPortrait.None;
        }

        public static string ExpectedSpriteName(CallerPortrait key)
        {
            switch (key)
            {
                case CallerPortrait.CommissionerHaydar: return "chr_commissioner_haydar_portrait_angry";
                case CallerPortrait.Riza: return "chr_tefeci_riza_portrait_cold";
                case CallerPortrait.KaraNecmi: return "chr_kara_necmi_portrait_serious";
                default: return "";
            }
        }

        private void ApplyPortrait(PhoneCallEntry entry)
        {
            if (_portraitImage == null) return;
            CallerPortrait key = ResolvePortraitKey(entry != null ? entry.PortraitId : "", entry != null ? entry.CallerEn : "");
            Sprite sprite = ResolvePortraitSprite(key);
            _portraitImage.sprite = sprite;
            _portraitImage.enabled = sprite != null;
        }

        private Sprite ResolvePortraitSprite(CallerPortrait key)
        {
            switch (key)
            {
                case CallerPortrait.CommissionerHaydar: return portraitCommissioner;
                case CallerPortrait.Riza: return portraitRiza;
                case CallerPortrait.KaraNecmi: return portraitNecmi;
                default: return null;
            }
        }
    }
}
