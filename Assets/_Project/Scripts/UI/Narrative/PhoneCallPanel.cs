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
        public const string EscHintText = "ESC · CLOSE";
        // HCI-R11-01: ipucu altın çerçeve çizgisinin üstünde, GOT IT ile çerçeve
        // arasındaki güvenli iç payda durur (çizgiye binmez).
        public const float EscHintX = 780f;
        public const float EscHintTop = 548f;
        public const float EscHintWidth = 260f;
        public const float EscHintHeight = 22f;
        public const float EscHintFontSize = 15f;
        public const float EscHintFontSizeMin = 13f;

        private TextMeshProUGUI _caller;
        private TextMeshProUGUI _line;
        private TextMeshProUGUI _subLine;
        private TextMeshProUGUI _escHint;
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
            _escHint = UiLookup.FindText(transform, "EscHintText");
            if (_escHint == null) _escHint = EnsureEscHint();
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
            // HCI18-16 / R8-01: telefon her zaman en üst modal katmanında görünür
            // (açık sokak mini masası/HUD dahil); kapanınca pasif zaten.
            transform.SetAsLastSibling();
            gameObject.SetActive(true);
            // A11Y18-01: telefon modalı ilk odak (GOT IT), odak tuzağı, Esc ile kapanır.
            FocusNavigator.OpenPanel(this, gameObject, new[] { "CloseButton" }, delegate { HandleDismissInput(true); });
        }

        private TextMeshProUGUI EnsureEscHint()
        {
            Transform sheet = UiLookup.FindChild(transform, "PhoneSheet");
            if (sheet == null) return null;
            var obj = new GameObject("EscHintText", typeof(RectTransform));
            obj.transform.SetParent(sheet, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(EscHintX, -EscHintTop);
            rect.sizeDelta = new Vector2(EscHintWidth, EscHintHeight);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = EscHintText;
            tmp.fontSize = EscHintFontSize;
            tmp.fontSizeMax = EscHintFontSize;
            tmp.fontSizeMin = EscHintFontSizeMin;
            tmp.enableAutoSizing = true;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.color = UiTheme.ModalMuted;
            tmp.raycastTarget = false;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        public void Close()
        {
            FocusNavigator.CloseScope(this);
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
            if (ModalEscapeGuard.ConsumedThisFrame) return;
            HandleDismissInput(keyboard.escapeKey.wasPressedThisFrame);
        }

        /// <summary>ESC ile kapatma (HCI18-16). Test edilebilir ortak kapatma yolu.</summary>
        public bool HandleDismissInput(bool escapePressed)
        {
            if (escapePressed && ModalEscapeGuard.ConsumedThisFrame) return false;
            if (!escapePressed || !gameObject.activeSelf) return false;
            ModalEscapeGuard.Consume();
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
