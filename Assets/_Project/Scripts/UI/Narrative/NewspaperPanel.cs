using System;
using System.Collections.Generic;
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
    /// Gazete sayfasi icin tek bir metin dugumunun yerlesim ve punto sozlesmesi.
    /// Rect koordinatlari kagidin sol-ust kosesine gore (1080x780) verilir;
    /// SceneBuilder hem prefabi bu tablodan kurar hem de EditMode testleri
    /// 1920x1080 sinir kutusu / minimum punto / tekrar basim kurallarini
    /// ayni veri uzerinden dogrular.
    /// </summary>
    public sealed class NewspaperTextLayout
    {
        public readonly string Name;
        public readonly Rect Rect;
        public readonly float MinFont;
        public readonly float MaxFont;
        public readonly string DefaultText;

        public NewspaperTextLayout(string name, float x, float y, float width, float height,
            float minFont, float maxFont, string defaultText)
        {
            Name = name;
            Rect = new Rect(x, y, width, height);
            MinFont = minFont;
            MaxFont = maxFont;
            DefaultText = defaultText ?? "";
        }
    }

    /// <summary>
    /// Gazete katman modu: P7 seffaf sablonu (_a) geldiginde tek zemin odur;
    /// kod cizimi kagit yigini/dekoru kapatilir, boylece masthead kurallari,
    /// arka sayfa ve golge iki kez basilmaz.
    /// </summary>
    public struct NewspaperLayerState
    {
        public bool ShowTemplate;
        public bool ShowCodeDecor;
        public bool ShowCodePaperStack;
    }

    /// <summary>
    /// Gazete manseti paneli (W3/D-20): krem gazete kagidi uzerine
    /// masthead + manset + alt baslik + fotograf + govde + yan haber yazar.
    /// Director Show(entry) ile acar; kapaninca Closed firlatir (kuyruktaki
    /// sonraki parca gosterilir). Acikken HUD/plan/host/ogretici gizlenir.
    ///
    /// Cift basim notu (r8): Masthead ve manset Limelight ile basiliyordu;
    /// Limelight Regular TTF'inin glifleri kalin govde + kaymis ince cizgiden
    /// olustugu icin krem kagitta "ikinci soluk kopya" gibi goruluyordu.
    /// Gazete tipografisi bu yuzden tek cizgili Barlow Bold kullanir; TMP
    /// underlay/outline/golge de her acilista sifirlanir.
    ///
    /// Sablon sozlesmesi (docs/ART_REQUESTS.md ART-UI-09): ui_newspaper_template_a
    /// seffaf RGBA, bos masthead + cerceve/sutun cizgileri saglar, okunur metin
    /// ICERMEZ. TemplateImage birincil zemin olur; PaperDecor (kod cetvelleri,
    /// fotograf/alinti cerceveleri), PaperShadow/PaperBackSheet ve NewspaperSheet
    /// dolgusu kapatilir. Okunur masthead/manset/govde TMP metinleri tek kaynak
    /// olarak kalir. Eski opak ui_newspaper_template(_a'siz) hicbir kosulda
    /// kullanilmaz.
    /// </summary>
    public class NewspaperPanel : MonoBehaviour
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        // P11C gazete sablonlari 3:4 dikey (1152x1536); panel sayfasi da ayni orana
        // cekildi (660x880) ki sablon ezilmeden tam sayfayi kaplasin.
        public const float SheetWidth = 660f;
        public const float SheetHeight = 880f;
        public const float MinReadableFontSize = 16f;
        public const float MastheadMaxFontSize = 42f;
        public const float HeadlineMaxFontSize = 46f;
        // P11C bos gazete sablonlari (ART-P11C-01/02). A birincil sablon, B duzeltilmis
        // aksam/ekstra varyant. P7'nin seffaf _a anahtari geriye uyum icin gecerli kalir;
        // eski opak ui_newspaper_template(_0) hicbir kosulda kabul edilmez.
        public const string TemplateSpriteKey = "ui_newspaper_blank_a";
        public const string TemplateVariantSpriteKey = "ui_newspaper_blank_b";
        public const string LegacyTransparentTemplateKey = "ui_newspaper_template_a";
        public const string LegacyTemplateSpriteKey = "ui_newspaper_template";
        // P12 gazete halftone haber fotograflari (3:2, 1200x800).
        public const string PhotoHarborSpriteKey = "ui_newspaper_photo_harbor_a";
        public const string PhotoRivalSpriteKey = "ui_newspaper_photo_rival_a";
        public const string PhotoRaidSpriteKey = "ui_newspaper_photo_raid_a";
        public const float PhotoAspect = 3f / 2f;
        public const string MastheadNodeName = "MastheadText";
        public const string HeadlineNodeName = "HeadlineText";

        // Kagidin 1920x1080 referans tuvalindeki konumu (merkezde 660x880, 3:4).
        public static readonly Rect SheetRectOnScreen = new Rect(630f, 60f, SheetWidth, SheetHeight);
        // CONTINUE dugmesi: alt ortada, alt kenardan 54 px yukarida 280x56.
        public static readonly Rect ContinueRectOnScreen = new Rect(820f, 970f, 280f, 56f);

        // Gazete yuzeyindeki tum TMP dugumleri (ad, rect, min/max punto, varsayilan metin).
        // Rect koordinatlari 660x880 sayfanin sol-ust kosesine goredir ve P11C A
        // sablonunun bos alanlarina (masthead kutusu, manset/alt manset cerceveleri,
        // foto cercevesi + caption, pull-quote braketleri, sidebar ve govde) oturur.
        // Ayni ad iki kez yer alamaz; masthead ve manset tekil dugumdur.
        public static readonly NewspaperTextLayout[] TextLayouts =
        {
            new NewspaperTextLayout("MastheadText", 136f, 72f, 388f, 54f, 24f, 42f, "THE DAILY CHRONICLE"),
            new NewspaperTextLayout("DateLeftText", 48f, 86f, 62f, 24f, 16f, 16f, "VOL. 42"),
            new NewspaperTextLayout("DateCenterText", 58f, 142f, 544f, 21f, 16f, 16f, "HARBOR CITY · MORNING EDITION"),
            new NewspaperTextLayout("DateRightText", 550f, 86f, 62f, 24f, 16f, 16f, "5 CENTS"),
            new NewspaperTextLayout("HeadlineText", 56f, 181f, 548f, 92f, 28f, 46f, ""),
            new NewspaperTextLayout("SubheadlineText", 58f, 287f, 544f, 30f, 16f, 24f, ""),
            new NewspaperTextLayout("PhotoCaptionText", 50f, 622f, 326f, 22f, 16f, 16f, "Harbor City — morning edition photograph"),
            new NewspaperTextLayout("QuoteText", 416f, 334f, 180f, 56f, 16f, 18f, "\"The harbor never sleeps.\nIt just counts.\""),
            new NewspaperTextLayout("QuoteByText", 416f, 392f, 180f, 20f, 16f, 16f, "— Old Docks Proverb"),
            new NewspaperTextLayout("BodyText", 90f, 660f, 288f, 196f, 16f, 21f, ""),
            new NewspaperTextLayout("SideHeaderText", 400f, 415f, 212f, 22f, 17f, 17f, "ALSO INSIDE"),
            new NewspaperTextLayout("SideTitle1Text", 400f, 473f, 212f, 24f, 19f, 19f, "Harbor rents climb"),
            new NewspaperTextLayout("SideBody1Text", 400f, 497f, 212f, 20f, 16f, 16f, "Dockland rents rise again."),
            new NewspaperTextLayout("SideTitle2Text", 400f, 521f, 212f, 24f, 19f, 19f, "Ferry schedule shifts"),
            new NewspaperTextLayout("SideBody2Text", 400f, 545f, 212f, 20f, 16f, 16f, "Ferry runs move to half-hour."),
            new NewspaperTextLayout("SideTitle3Text", 400f, 577f, 212f, 24f, 19f, 19f, "Late fog warning"),
            new NewspaperTextLayout("SideBody3Text", 400f, 601f, 212f, 20f, 16f, 16f, "Beacons kept lit until dawn."),
            new NewspaperTextLayout("SideTitle4Text", 400f, 699f, 212f, 24f, 19f, 19f, "Patrols step up"),
            new NewspaperTextLayout("SideBody4Text", 400f, 723f, 212f, 20f, 16f, 16f, "Extra beat on the pier."),
            new NewspaperTextLayout("WeatherText", 520f, 780f, 92f, 44f, 16f, 16f, "WEATHER\nDawn fog."),
        };

        // ART18-05 / HCI18-02: A şablonundaki dört boş mini kutu ve gövde başındaki
        // boş drop-cap kutusu anlamlı içerikle doldurulur (P13 revizyonunda kutular
        // kalksa bile bu etiketler bölüm/etiket olarak güvenli alanda kalır).
        public static readonly NewspaperTextLayout[] OverlayLayouts =
        {
            new NewspaperTextLayout("DropCapText", 50f, 648f, 36f, 50f, 26f, 42f, ""),
            new NewspaperTextLayout("Slot1Text", 398f, 444f, 100f, 26f, 16f, 16f, "DOCKS"),
            new NewspaperTextLayout("Slot2Text", 516f, 444f, 99f, 26f, 16f, 16f, "FERRY"),
            new NewspaperTextLayout("Slot3Text", 398f, 670f, 100f, 26f, 16f, 16f, "WEATHER"),
            new NewspaperTextLayout("Slot4Text", 516f, 670f, 99f, 26f, 16f, 16f, "PATROL"),
        };

        public static NewspaperTextLayout OverlaySpec(string name)
        {
            for (int i = 0; i < OverlayLayouts.Length; i++)
            {
                if (string.Equals(OverlayLayouts[i].Name, name, StringComparison.Ordinal)) return OverlayLayouts[i];
            }
            return null;
        }

        public static NewspaperTextLayout TextSpec(string name)
        {
            for (int i = 0; i < TextLayouts.Length; i++)
            {
                if (string.Equals(TextLayouts[i].Name, name, StringComparison.Ordinal)) return TextLayouts[i];
            }
            return null;
        }

        /// <summary>
        /// Eski opak ui_newspaper_template(_0) ve turevleri yasak; yalniz P7
        /// seffaf _a sablonu (sprite ya da doku adi) kabul edilir.
        /// </summary>
        public static bool IsUsableTemplateSpriteName(string spriteName, string textureName)
        {
            if (string.IsNullOrEmpty(spriteName) && string.IsNullOrEmpty(textureName)) return false;
            if (IsLegacyTemplateName(spriteName) || IsLegacyTemplateName(textureName)) return false;
            return StartsWithTemplateKey(spriteName) || StartsWithTemplateKey(textureName);
        }

        private static bool StartsWithTemplateKey(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return name.StartsWith(TemplateSpriteKey, StringComparison.OrdinalIgnoreCase)
                || name.StartsWith(TemplateVariantSpriteKey, StringComparison.OrdinalIgnoreCase)
                || name.StartsWith(LegacyTransparentTemplateKey, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsLegacyTemplateName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (StartsWithTemplateKey(name)) return false;
            return name.Equals(LegacyTemplateSpriteKey, StringComparison.OrdinalIgnoreCase)
                || name.StartsWith(LegacyTemplateSpriteKey + "_", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>P11C A (sabah) / B (duzeltilmis aksam-ekstra) sablon anahtari.</summary>
        public static string ResolveTemplateKey(bool eveningVariant)
        {
            return eveningVariant ? TemplateVariantSpriteKey : TemplateSpriteKey;
        }

        /// <summary>Gazete olayina P12 halftone haber fotografi anahtari (yoksa liman fotografi).</summary>
        public static string PhotoKeyForEntry(string entryId)
        {
            switch ((entryId ?? "").Trim())
            {
                case "raid": return PhotoRaidSpriteKey;
                case "rank_changed":
                case "big_jackpot": return PhotoRivalSpriteKey;
                default: return PhotoHarborSpriteKey;
            }
        }

        public static bool IsUsableTemplateSprite(Sprite sprite)
        {
            if (sprite == null) return false;
            string textureName = sprite.texture != null ? sprite.texture.name : null;
            return IsUsableTemplateSpriteName(sprite.name, textureName);
        }

        /// <summary>
        /// Limelight Regular'in kalin+ince kaymis cizgili glifleri krem kagitta
        /// cift basim hayaleti gibi okunur; gazete basligi/manşeti bu fontu kullanmaz.
        /// </summary>
        public static bool IsDoublePrintFontName(string fontName)
        {
            return !string.IsNullOrEmpty(fontName)
                && fontName.IndexOf("limelight", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static NewspaperLayerState ResolveLayers(bool hasUsableTemplate)
        {
            return hasUsableTemplate
                ? new NewspaperLayerState { ShowTemplate = true, ShowCodeDecor = false, ShowCodePaperStack = false }
                : new NewspaperLayerState { ShowTemplate = false, ShowCodeDecor = true, ShowCodePaperStack = true };
        }

        private TextMeshProUGUI _masthead;
        private TextMeshProUGUI _headline;
        private TextMeshProUGUI _subheadline;
        private TextMeshProUGUI _body;
        private TextMeshProUGUI _photoCaption;
        private Image _templateImage;
        private Image _photoImage;
        private Image _photoFrame;
        private Image _paperImage;
        private GameObject _paperDecor;
        private GameObject _paperShadow;
        private GameObject _paperBackSheet;
        private GameObject _photoFrameInner;
        private GameObject _weatherBox;
        private GameObject _backdrop;
        private TextMeshProUGUI _dropCap;
        private readonly TextMeshProUGUI[] _slotLabels = new TextMeshProUGUI[4];
        private bool _hasTemplate;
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
            // QA18 / HCI18-02: eski prefab kokte 100x100 merkez anchor'liydi; tam ekran
            // gerginlik olmayinca arka plan ve CONTINUE dugmesi ekran disina dusuyordu.
            // CutscenePlayer'daki gibi kok her acilista tam ekran gerginlestirilir.
            StretchRoot();
            _masthead = UiLookup.FindText(transform, MastheadNodeName);
            _headline = UiLookup.FindText(transform, HeadlineNodeName);
            _subheadline = UiLookup.FindText(transform, "SubheadlineText");
            _body = UiLookup.FindText(transform, "BodyText");
            _photoCaption = UiLookup.FindText(transform, "PhotoCaptionText");
            _templateImage = UiLookup.FindImage(transform, "TemplateImage");
            _photoImage = UiLookup.FindImage(transform, "PhotoImage");
            _photoFrame = UiLookup.FindImage(transform, "PhotoFrame");
            _paperImage = UiLookup.FindImage(transform, "NewspaperSheet");
            Transform decor = UiLookup.FindChild(transform, "PaperDecor");
            _paperDecor = decor != null ? decor.gameObject : null;
            Transform shadow = UiLookup.FindChild(transform, "PaperShadow");
            _paperShadow = shadow != null ? shadow.gameObject : null;
            Transform backSheet = UiLookup.FindChild(transform, "PaperBackSheet");
            _paperBackSheet = backSheet != null ? backSheet.gameObject : null;
            Transform frameInner = UiLookup.FindChild(transform, "PhotoFrameInner");
            _photoFrameInner = frameInner != null ? frameInner.gameObject : null;
            Transform weatherBox = UiLookup.FindChild(transform, "WeatherBox");
            _weatherBox = weatherBox != null ? weatherBox.gameObject : null;
            Transform backdrop = UiLookup.FindChild(transform, "Backdrop");
            _backdrop = backdrop != null ? backdrop.gameObject : null;
            EnsureOverlayNodes(UiLookup.FindChild(transform, "NewspaperSheet"));
            if (_backdrop != null)
            {
                Image backdropImage = _backdrop.GetComponent<Image>();
                if (backdropImage != null) backdropImage.raycastTarget = true;
                Button backdropButton = _backdrop.GetComponent<Button>();
                if (backdropButton == null) backdropButton = _backdrop.AddComponent<Button>();
                backdropButton.transition = Selectable.Transition.None;
                backdropButton.onClick.RemoveAllListeners();
                backdropButton.onClick.AddListener(delegate
                {
                    AudioManager.Click();
                    Close();
                });
            }
            ApplyContinueButtonRect(UiLookup.FindChild(transform, "CloseButton") as RectTransform);

            // Gazete tipografisi tek cizgili Barlow Bold: Limelight'in kaymis
            // ince cizgileri krem kagitta ikinci basim gibi gorunuyordu (r8).
            UiFontRegistry.ApplyBold(_masthead);
            UiFontRegistry.ApplyBold(_headline);
            UiFontRegistry.ApplySemiBold(_subheadline);
            UiFontRegistry.ApplyBody(_body);
            UiFontRegistry.ApplyBody(_photoCaption);
            ApplyCleanInk(_masthead);
            ApplyCleanInk(_headline);
            ApplyCleanInk(_subheadline);
            ApplyCleanInk(_body);
            ApplyCleanInk(_photoCaption);

            Color ink = UiTheme.PaperInk;
            // A11Y18-05: gazete ikincil metni (yan sütun alt satırları, caption,
            // quoteBy, tarih, hava durumu) koyu mürekkep #4A3E3A — kâğıtta ≥8:1.
            Color muted = UiTheme.PaperSoftInk;
            if (_masthead != null)
            {
                _masthead.color = ink;
                _masthead.enableAutoSizing = true;
                _masthead.fontSizeMax = MastheadMaxFontSize;
                _masthead.fontSizeMin = 24f;
                _masthead.textWrappingMode = TextWrappingModes.NoWrap;
                _masthead.overflowMode = TextOverflowModes.Truncate;
            }
            if (_headline != null)
            {
                _headline.color = ink;
                _headline.enableAutoSizing = true;
                _headline.fontSizeMax = HeadlineMaxFontSize;
                _headline.fontSizeMin = 28f;
                _headline.textWrappingMode = TextWrappingModes.Normal;
                _headline.overflowMode = TextOverflowModes.Truncate;
            }
            if (_subheadline != null)
            {
                _subheadline.color = muted;
                _subheadline.enableAutoSizing = true;
                _subheadline.fontSizeMax = 24f;
                _subheadline.fontSizeMin = 16f;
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
            // Yan sütun/caption/quoteBy düğümleri prefab'da eski PaperMuted ile
            // gelebilir; çalışma anında da okunur mürekkebe çekilir.
            ApplySecondaryInk(muted);

            // P7 seffaf gazete sablonu (_a) varsa birincil zemin odur; yoksa
            // kod cizimi krem kagit dekoru gorunur. Eski opak ui_newspaper_template
            // sprite'i adi/doku adi ne olursa olsun reddedilir.
            _hasTemplate = _templateImage != null && IsUsableTemplateSprite(_templateImage.sprite);
            NewspaperLayerState layers = ResolveLayers(_hasTemplate);
            if (_templateImage != null) _templateImage.gameObject.SetActive(layers.ShowTemplate);
            if (_paperDecor != null) _paperDecor.SetActive(layers.ShowCodeDecor);
            if (_paperShadow != null) _paperShadow.SetActive(layers.ShowCodePaperStack);
            if (_paperBackSheet != null) _paperBackSheet.SetActive(layers.ShowCodePaperStack);
            if (_paperImage != null) _paperImage.enabled = layers.ShowCodePaperStack;
            if (_photoFrameInner != null) _photoFrameInner.SetActive(!_hasTemplate);
            if (_weatherBox != null) _weatherBox.SetActive(!_hasTemplate);

            Button closeButton = UiLookup.FindButton(transform, "CloseButton", delegate
            {
                AudioManager.Click();
                Close();
            });
            if (closeButton != null) closeButton.interactable = true;
            gameObject.SetActive(false);
        }

        private static readonly string[] SecondaryInkNodes =
        {
            "DateLeftText", "DateCenterText", "DateRightText", "SubheadlineText",
            "PhotoCaptionText", "QuoteByText", "WeatherText",
            "SideBody1Text", "SideBody2Text", "SideBody3Text", "SideBody4Text"
        };

        private void ApplySecondaryInk(Color ink)
        {
            for (int i = 0; i < SecondaryInkNodes.Length; i++)
            {
                TextMeshProUGUI text = UiLookup.FindText(transform, SecondaryInkNodes[i]);
                if (text != null) text.color = ink;
            }
            if (_subheadline == null) _subheadline = UiLookup.FindText(transform, "SubheadlineText");
            if (_photoCaption == null) _photoCaption = UiLookup.FindText(transform, "PhotoCaptionText");
            if (_subheadline != null) _subheadline.color = ink;
            if (_photoCaption != null) _photoCaption.color = ink;
        }

        // Kok panel her zaman tam ekran; eski prefabda esnek degilse bile
        // backdrop, gazete ve CONTINUE 1920x1080 referansini kaplasin.
        private void StretchRoot()
        {
            RectTransform rect = transform as RectTransform;
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // CONTINUE dugmesini prefab'daki eski anchor/konumdan bagimsiz olarak
        // ContinueRectOnScreen'e (alt orta 280x56) sabitle.
        public static void ApplyContinueButtonRect(RectTransform rect)
        {
            if (rect == null) return;
            Rect target = ContinueRectOnScreen;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(target.x, -target.y);
            rect.sizeDelta = new Vector2(target.width, target.height);
        }

        private void Update()
        {
            if (!gameObject.activeSelf) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            bool confirm = keyboard.spaceKey.wasPressedThisFrame
                || keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame;
            HandleDismissInput(keyboard.escapeKey.wasPressedThisFrame, confirm);
        }

        /// <summary>
        /// ESC veya Space/Enter ile kapatma. Panel kapaliyken ya da iki giris de
        /// false iken false doner. Kapatma Closed olayini firlatir; NarrativeDirector
        /// kuyruktaki sonraki parcayi (orn. PLAN akisi) ayni yoldan surdurur.
        /// </summary>
        public bool HandleDismissInput(bool escapePressed, bool confirmPressed)
        {
            if (!gameObject.activeSelf) return false;
            if (escapePressed && ModalEscapeGuard.ConsumedThisFrame) escapePressed = false;
            if (!escapePressed && !confirmPressed) return false;
            if (escapePressed) ModalEscapeGuard.Consume();
            Close();
            return true;
        }

        // TMP underlay/outline golgesi krem kagitta ikinci basim yaratmasin:
        // paylasilan materyal temizse dokunulmaz, degilse metne ozel kopyada sifirlanir.
        private static void ApplyCleanInk(TextMeshProUGUI text)
        {
            if (text == null) return;
            Shadow shadow = text.GetComponent<Shadow>();
            if (shadow != null) shadow.enabled = false;
            Outline outline = text.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            Material shared = text.fontSharedMaterial;
            if (shared == null || !NeedsUnderlayCleanup(shared)) return;
            Material instance = text.fontMaterial;
            if (instance == null) return;
            ZeroUnderlay(instance);
        }

        internal static bool NeedsUnderlayCleanup(Material material)
        {
            if (material == null) return false;
            return NonZero(material, "_UnderlayOffsetX") || NonZero(material, "_UnderlayOffsetY")
                || NonZero(material, "_UnderlayDilate") || NonZero(material, "_UnderlaySoftness")
                || NonZero(material, "_OutlineWidth");
        }

        private static bool NonZero(Material material, string property)
        {
            return material.HasProperty(property) && Mathf.Abs(material.GetFloat(property)) > 0.0001f;
        }

        private static void ZeroUnderlay(Material material)
        {
            if (material.HasProperty("_UnderlayOffsetX")) material.SetFloat("_UnderlayOffsetX", 0f);
            if (material.HasProperty("_UnderlayOffsetY")) material.SetFloat("_UnderlayOffsetY", 0f);
            if (material.HasProperty("_UnderlayDilate")) material.SetFloat("_UnderlayDilate", 0f);
            if (material.HasProperty("_UnderlaySoftness")) material.SetFloat("_UnderlaySoftness", 0f);
            if (material.HasProperty("_OutlineWidth")) material.SetFloat("_OutlineWidth", 0f);
        }

        public void Show(NewspaperEntry entry)
        {
            EnsureInitialized();
            if (entry == null)
            {
                Close();
                return;
            }

            UiLookup.SetText(_masthead, "THE DAILY CHRONICLE");
            UiLookup.SetText(_headline, entry.HeadlineEn);
            UiLookup.SetText(_subheadline, entry.SubheadlineEn);
            ApplyBodyWithDropCap(entry.BodyEn);
            ApplySlotLabels();
            ApplyPhoto(entry);
            StretchRoot();
            ApplyContinueButtonRect(UiLookup.FindChild(transform, "CloseButton") as RectTransform);
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            _chrome.Apply(gameObject);
            // A11Y18-01: gazete modalı ilk odak (CONTINUE), odak tuzağı, Esc ile kapanır.
            FocusNavigator.OpenPanel(this, gameObject, new[] { "CloseButton" },
                delegate { HandleDismissInput(true, false); });
        }

        public void Close()
        {
            FocusNavigator.CloseScope(this);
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
            // Sablon modunda cerceve sablondan gelir; kod cercevesi tekrar cizilmez.
            if (_photoFrame != null) _photoFrame.gameObject.SetActive(photo != null && !_hasTemplate);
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

        private void EnsureOverlayNodes(Transform sheet)
        {
            if (sheet == null) sheet = transform;
            _dropCap = UiLookup.FindText(transform, "DropCapText");
            if (_dropCap == null) _dropCap = CreateOverlayText(sheet, OverlaySpec("DropCapText"), true, UiTheme.PaperInk);
            if (_dropCap != null)
            {
                UiFontRegistry.ApplyBold(_dropCap);
                _dropCap.color = UiTheme.PaperInk;
                _dropCap.alignment = TextAlignmentOptions.Center;
                _dropCap.verticalAlignment = VerticalAlignmentOptions.Middle;
                _dropCap.textWrappingMode = TextWrappingModes.NoWrap;
                _dropCap.overflowMode = TextOverflowModes.Overflow;
                _dropCap.raycastTarget = false;
            }
            for (int i = 0; i < _slotLabels.Length; i++)
            {
                string nodeName = "Slot" + (i + 1) + "Text";
                TextMeshProUGUI label = UiLookup.FindText(transform, nodeName);
                if (label == null) label = CreateOverlayText(sheet, OverlaySpec(nodeName), true, UiTheme.InkGold);
                _slotLabels[i] = label;
                if (label == null) continue;
                UiFontRegistry.ApplyBold(label);
                label.color = UiTheme.InkGold;
                label.alignment = TextAlignmentOptions.Center;
                label.verticalAlignment = VerticalAlignmentOptions.Middle;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Truncate;
                label.raycastTarget = false;
            }
        }

        private static TextMeshProUGUI CreateOverlayText(Transform sheet, NewspaperTextLayout spec, bool bold, Color color)
        {
            if (sheet == null || spec == null) return null;
            var obj = new GameObject(spec.Name, typeof(RectTransform));
            obj.transform.SetParent(sheet, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(spec.Rect.x, -spec.Rect.y);
            rect.sizeDelta = new Vector2(spec.Rect.width, spec.Rect.height);
            var text = obj.AddComponent<TextMeshProUGUI>();
            text.fontSize = spec.MaxFont;
            text.fontSizeMax = spec.MaxFont;
            text.fontSizeMin = spec.MinFont;
            text.enableAutoSizing = spec.MinFont < spec.MaxFont - 0.01f;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            text.raycastTarget = false;
            if (bold) UiFontRegistry.ApplyBold(text); else UiFontRegistry.ApplyBody(text);
            return text;
        }

        private void ApplyBodyWithDropCap(string body)
        {
            string text = body ?? "";
            string cap = "";
            string remainder = text;
            if (text.Length > 0 && char.IsLetterOrDigit(text[0]))
            {
                cap = text.Substring(0, 1).ToUpperInvariant();
                remainder = text.Substring(1).TrimStart();
            }
            if (_dropCap != null)
            {
                _dropCap.text = cap;
                _dropCap.gameObject.SetActive(cap.Length > 0);
            }
            UiLookup.SetText(_body, remainder);
        }

        private void ApplySlotLabels()
        {
            for (int i = 0; i < _slotLabels.Length; i++)
            {
                TextMeshProUGUI label = _slotLabels[i];
                if (label == null) continue;
                NewspaperTextLayout spec = OverlaySpec("Slot" + (i + 1) + "Text");
                label.text = spec != null ? spec.DefaultText : "";
            }
        }

        private static string CaptionFor(NewspaperEntry entry)
        {
            string id = entry != null ? entry.Id : "";
            switch (id)
            {
                case "first_venue": return "Back Room on its first night — the docks were watching.";
                case "rank_changed": return "The waterfront ledger, read at dawn.";
                case "rank_one": return "A toast to the new king of the harbor.";
                case "raid": return "Inspectors arrive before the morning tide.";
                case "big_jackpot": return "The night the reels finally agreed.";
                case "foreclosure": return "Sealed shut before the gulls came back.";
                default: return "Harbor City — morning edition photograph.";
            }
        }
    }
}
