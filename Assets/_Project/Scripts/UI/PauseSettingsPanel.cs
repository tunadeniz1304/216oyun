using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using System.Globalization;
using HouseEdge.Managers;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Duraklatma/ayarlar paneli (Esc): "oyun ayarları" ekranı.
    /// Ses kaydırıcıları (altın dolgulu ray + krem-altın tutorunç + yüzde
    /// çipi), gerçek anahtar (52×28 switch) ile tam ekran / Kara Necmi
    /// ipuçları, 16:9 ikonlu segment kartlarıyla çözünürlük seçimi (1920×1080
    /// / 1280×720 — CanvasScaler ölçek desteği D-17'de), altta altın RESUME
    /// CTA'sı ve "Back to menu" bağlantısı. Bölümler (AUDIO / DISPLAY /
    /// GAMEPLAY) ikon + krem-altın ince başlık çizgisiyle ayrılır.
    /// </summary>
    public class PauseSettingsPanel : MonoBehaviour
    {
        // ------------------------------------------------------------------
        // Panel geometrisi (PanelRoot içi, PlaceFixed uzayı: sol-üst orijin)
        // Kurucu ve 1920×1080 sınır kutusu testleri aynı sabitleri kullanır.
        // ------------------------------------------------------------------
        public const float PanelWidth = 840f;
        // A11Y18-02: ACCESSIBILITY bolumu (metin olcegi, hareket azaltma,
        // renk korlugu paleti, hile/refleks yardimi) eklendi; panel 964 px.
        public const float PanelHeight = 964f;
        /// <summary>
        /// İçeriğin panel kenarından boşluğu. ui_panel_frame_ai_dark'ın altın çizgisi
        /// kenardan 24..29 px içeride; eskiden içerik 28'den başlayıp çizgiye değiyordu
        /// (slider, yüzde çipi, çözünürlük kartları). Çizgiden 15 px içeride başlar.
        /// </summary>
        public const float FrameLineInset = 29f;
        public const float ContentLeft = 44f;
        public const float ContentWidth = PanelWidth - 2f * ContentLeft;
        public const float HeaderHeight = 60f;
        public const float SectionTitleHeight = 26f;
        // A11Y18-06: slider satırı 44 px, toggle satırı 44 px (tüm satır tıklanır),
        // kompakt düğmeler ≥44 px. Dikey bütçe 640 px panele sığacak şekilde yeniden
        // aralıklandı (ContentFits testi tek kaynak).
        public const float AudioSectionTop = 88f;
        public const float DisplaySectionTop = 270f;
        public const float GameplaySectionTop = 440f;
        // A11Y18-02: 4. bolum ACCESSIBILITY — oyun ayarlarinin altinda, scroll
        // gerektirmeyen kompakt 4 satir (3 secenek dugmesi / 2 anahtar).
        public const float AccessibilitySectionTop = 600f;
        public const float AccessibilityRowHeight = 44f;
        public const float AccessibilityRowStep = 48f;
        public const float AccessibilityOptionWidth = 104f;
        public const float AccessibilityOptionGap = 8f;
        public const float AccessibilityLabelFontSize = 19f;
        public const float AccessibilityOptionFontSize = 18f;
        public const float SectionRuleX = 168f;
        public const float SectionIconSize = 22f;
        public const float SectionTitleFontSize = 19f;

        public const float SliderLabelTop = 118f;
        public const float SliderRowTop = 144f;
        public const float SliderRowStep = 74f;
        public const float RowLabelHeight = 26f;
        public const float RowLabelFontSize = 21f;
        public const float SliderRowHeight = 44f;
        public const float SliderWidth = ContentWidth - ValueChipWidth - ValueChipGap;
        public const float ValueChipGap = 16f;
        public const float SliderTrackHeight = 16f;
        public const float SliderKnobOuter = 32f;
        public const float SliderKnobInner = 24f;
        public const float ValueChipX = ContentLeft + ContentWidth - ValueChipWidth;
        public const float ValueChipWidth = 162f;
        public const float ValueChipHeight = 32f;
        public const float PercentFontSize = 20f;

        public const float FullscreenRowTop = 300f;
        public const float ResolutionCardTop = 352f;
        public const float ResolutionCardWidth = (ContentWidth - ResolutionCardGap) * 0.5f;
        public const float ResolutionCardHeight = 76f;
        public const float ResolutionCardGap = 16f;
        public const float TipsRowTop = 470f;
        public const float SwitchWidth = UiToggleSwitch.TrackWidth;
        public const float SwitchHeight = UiToggleSwitch.TrackHeight;
        public const float SwitchKnobSize = UiToggleSwitch.KnobSize;
        public const float ToggleLabelX = ContentLeft + 66f;
        public const float ToggleLabelFontSize = 21f;
        public const float ToggleRowHeight = 44f;

        public const float ResumeTop = 846f;
        public const float ResumeHeight = 56f;
        public const float ResumeWidth = 320f;
        public const float BackToMenuTop = 912f;
        // A11Y18-06: "Back to menu" düğmesi 44 px dokunma hedefi (18 px etiket sığar).
        public const float BackToMenuHeight = UiTheme.MinTouchTarget;
        public const float BackToMenuFontSize = 18f;

        // Çözünürlük kartı iç düzeni (kart-göreli).
        public const float CardGlyphX = 16f;
        public const float CardGlyphY = 17.75f;
        public const float CardGlyphWidth = 72f;
        // 72/40.5 = 16:9: P12 çözünürlük thumbnail'ları (480x270) bozulmadan oturur.
        public const float CardGlyphHeight = 40.5f;
        public const float CardTitleX = 100f;
        public const float CardTitleTop = 6f;
        public const float CardTitleHeight = 32f;
        public const float CardTitleFontSize = 23f;
        public const float CardSubTop = 38f;
        public const float CardSubHeight = 24f;
        public const float CardSubFontSize = 16f;
        public const float CardBadgeSize = 26f;

        // Renkler (krem-lacivert-altın paleti; kontrast testleri bunları kullanır).
        public static readonly Color SelectedResolutionColor = UiTheme.Navy600;
        public static readonly Color SelectedResolutionTextColor = UiTheme.Cream100;
        public static readonly Color UnselectedResolutionColor = UiTheme.Navy700;
        public static readonly Color UnselectedResolutionTextColor = UiTheme.Light100;
        public static readonly Color ResolutionSubColor = UiTheme.Light400;
        public static readonly Color ResolutionSubSelectedColor = UiTheme.Gold400;
        public static readonly Color ResolutionSelectedFrameColor = UiTheme.Gold400;
        public static readonly Color ResolutionUnselectedFrameColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.5f);
        public static readonly Color ResolutionCheckBadgeColor = UiTheme.Gold400;
        public static readonly Color ResolutionCheckmarkColor = UiTheme.Ink900;
        public static readonly Color ResolutionGlyphColor = UiTheme.GoldBorder;
        // INT-MENU (P12): seçili kart thumbnail'ı parlak, seçili olmayan hafif soluk.
        public static readonly Color ResolutionThumbnailSelectedTint = Color.white;
        public static readonly Color ResolutionThumbnailUnselectedTint = new Color(0.76f, 0.79f, 0.84f, 1f);

        public static readonly Color SectionTitleColor = UiTheme.Gold400;
        public static readonly Color SectionRuleColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.45f);
        public static readonly Color RowLabelColor = UiTheme.Light100;
        public static readonly Color HintTextColor = UiTheme.Light400;
        public static readonly Color SliderTrackColor = UiTheme.ModalTrack;
        public static readonly Color SliderFillColor = UiTheme.Gold400;
        public static readonly Color SliderKnobColor = UiTheme.Cream100;
        public static readonly Color SliderKnobRingColor = UiTheme.GoldBorder;
        public static readonly Color ValueChipColor = UiTheme.Navy700;
        public static readonly Color ValueChipBorderColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.55f);
        public static readonly Color PercentColor = UiTheme.Gold400;
        public static readonly Color ToggleOnColor = UiToggleSwitch.OnTrackColor;
        public static readonly Color ToggleOffColor = UiToggleSwitch.OffTrackColor;
        public static readonly Color ToggleKnobColor = UiToggleSwitch.OffKnobColor;
        public static readonly Color ToggleOnKnobColor = UiToggleSwitch.OnKnobColor;
        public static readonly Color ToggleEdgeColor = UiToggleSwitch.TrackEdgeColor;

        // ------------------------------------------------------------------
        // Saf yerleşim yardımcıları (test edilebilir)
        // ------------------------------------------------------------------

        public static float SectionTop(int index)
        {
            if (index <= 0) return AudioSectionTop;
            if (index == 1) return DisplaySectionTop;
            if (index == 2) return GameplaySectionTop;
            return AccessibilitySectionTop;
        }

        public static Rect SectionTitleRect(int index)
        {
            return new Rect(ContentLeft, SectionTop(index), ContentWidth, SectionTitleHeight);
        }

        public static Rect SliderLabelRect(int index)
        {
            return new Rect(ContentLeft, SliderLabelTop + index * SliderRowStep, SliderWidth - 40f, RowLabelHeight);
        }

        public static Rect SliderRowRect(int index)
        {
            return new Rect(ContentLeft, SliderRowTop + index * SliderRowStep, SliderWidth, SliderRowHeight);
        }

        public static Rect ValueChipRect(int index)
        {
            return new Rect(ValueChipX, SliderRowTop + index * SliderRowStep + (SliderRowHeight - ValueChipHeight) * 0.5f,
                ValueChipWidth, ValueChipHeight);
        }

        /// <summary>A11Y18-06: tüm satırın tıklanabilir 44 px hedef dikdörtgeni.</summary>
        public static Rect ToggleRowRect(int index)
        {
            float top = index == 0 ? FullscreenRowTop : TipsRowTop;
            return new Rect(ContentLeft, top, ContentWidth, ToggleRowHeight);
        }

        /// <summary>Görünür anahtar rayı (56×32) satır içinde dikey ortalanır.</summary>
        public static Rect ToggleSwitchRect(int index)
        {
            Rect row = ToggleRowRect(index);
            return new Rect(row.x, row.y + (ToggleRowHeight - SwitchHeight) * 0.5f, SwitchWidth, SwitchHeight);
        }

        public static Rect ResolutionCardRect(int index)
        {
            return new Rect(ContentLeft + index * (ResolutionCardWidth + ResolutionCardGap),
                ResolutionCardTop, ResolutionCardWidth, ResolutionCardHeight);
        }

        public static Rect ResumeRect()
        {
            return new Rect((PanelWidth - ResumeWidth) * 0.5f, ResumeTop, ResumeWidth, ResumeHeight);
        }

        /// <summary>A11Y18-02: ACCESSIBILITY satirlari (0 metin olcegi, 1 hareket azaltma, 2 renk korlugu, 3 hile yardimi).</summary>
        public static float AccessibilityRowTop(int index)
        {
            return AccessibilitySectionTop + SectionTitleHeight + 8f + index * AccessibilityRowStep;
        }

        public static Rect AccessibilityRowRect(int index)
        {
            return new Rect(ContentLeft, AccessibilityRowTop(index), ContentWidth, AccessibilityRowHeight);
        }

        /// <summary>Satir 0 (metin olcegi) ve satir 3 (hile yardimi) icin 3 secenekli parcali dugme.</summary>
        public static Rect AccessibilityOptionRect(int rowIndex, int optionIndex)
        {
            float total = 3f * AccessibilityOptionWidth + 2f * AccessibilityOptionGap;
            float start = ContentLeft + ContentWidth - total;
            return new Rect(start + optionIndex * (AccessibilityOptionWidth + AccessibilityOptionGap),
                AccessibilityRowTop(rowIndex), AccessibilityOptionWidth, AccessibilityRowHeight);
        }

        /// <summary>Satir 1 (hareket azaltma) ve satir 2 (renk korlugu) anahtar kutusu.</summary>
        public static Rect AccessibilityToggleRect(int rowIndex)
        {
            float top = AccessibilityRowTop(rowIndex) + (AccessibilityRowHeight - SwitchHeight) * 0.5f;
            return new Rect(ContentLeft + ContentWidth - SwitchWidth, top, SwitchWidth, SwitchHeight);
        }

        public static bool ResolutionCardsFit()
        {
            Rect last = ResolutionCardRect(1);
            return ResolutionCardRect(0).xMin >= 0f && last.xMax <= PanelWidth;
        }

        /// <summary>Tüm ayar öğeleri 840×640 panel içinde ve alt alta çakışmadan mı?</summary>
        public static bool ContentFits()
        {
            if (!ResolutionCardsFit()) return false;
            if (ResumeRect().yMax > PanelHeight) return false;
            float footerBottom = BackToMenuTop + BackToMenuHeight;
            if (footerBottom > PanelHeight) return false;
            Rect prev = SectionTitleRect(0);
            for (int i = 0; i < 2; i++)
            {
                Rect label = SliderLabelRect(i);
                Rect row = SliderRowRect(i);
                Rect chip = ValueChipRect(i);
                if (label.yMin < prev.yMax + 4f) return false;
                if (row.yMin < label.yMax) return false;
                if (chip.yMin < row.yMin || chip.yMax > row.yMax + 2f) return false;
                if (chip.xMin < row.xMax + 8f) return false;
                if (chip.xMax > PanelWidth - ContentLeft + 0.01f) return false;
                prev = row;
            }
            Rect displayTitle = SectionTitleRect(1);
            if (displayTitle.yMin < prev.yMax + 8f) return false;
            Rect fullscreen = ToggleRowRect(0);
            if (fullscreen.yMin < displayTitle.yMax + 4f) return false;
            if (ResolutionCardTop < fullscreen.yMax + 8f) return false;
            Rect gameplayTitle = SectionTitleRect(2);
            if (gameplayTitle.yMin < ResolutionCardRect(0).yMax + 12f) return false;
            Rect tips = ToggleRowRect(1);
            if (tips.yMin < gameplayTitle.yMax + 4f) return false;
            Rect accessibilityTitle = SectionTitleRect(3);
            if (accessibilityTitle.yMin < tips.yMax + 8f) return false;
            Rect prevA11y = accessibilityTitle;
            for (int i = 0; i < 4; i++)
            {
                Rect row = AccessibilityRowRect(i);
                if (row.height < UiTheme.MinTouchTarget) return false;
                if (row.yMin < prevA11y.yMax + 4f) return false;
                if (row.xMin < ContentLeft - 0.01f || row.xMax > PanelWidth - ContentLeft + 0.01f) return false;
                prevA11y = row;
            }
            for (int i = 0; i < 3; i++)
            {
                Rect textOption = AccessibilityOptionRect(0, i);
                Rect assistOption = AccessibilityOptionRect(3, i);
                if (textOption.xMax > ContentLeft + ContentWidth + 0.01f) return false;
                if (assistOption.xMax > ContentLeft + ContentWidth + 0.01f) return false;
                if (textOption.yMin < AccessibilityRowRect(0).yMin - 0.01f) return false;
                if (assistOption.yMax > AccessibilityRowRect(3).yMax + 0.01f) return false;
            }
            Rect reduceToggle = AccessibilityToggleRect(1);
            Rect colorblindToggle = AccessibilityToggleRect(2);
            if (reduceToggle.xMax > ContentLeft + ContentWidth + 0.01f) return false;
            if (colorblindToggle.xMax > ContentLeft + ContentWidth + 0.01f) return false;
            if (ResumeRect().yMin < prevA11y.yMax + 12f) return false;
            if (BackToMenuTop < ResumeRect().yMax + 8f) return false;
            if (BackToMenuHeight < UiTheme.MinTouchTarget) return false;
            return true;
        }

        /// <summary>
        /// INT-MENU (P12): çözünürlük kartı için thumbnail sprite anahtarı.
        /// 0 = 1920x1080 (tam ekran açıkken Yüksek/Fullscreen, değilse Orta/Full HD),
        /// 1 = 1280x720 (Düşük/pencere). Bilinmeyen indeks Düşük'e düşer.
        /// </summary>
        public static string ResolutionThumbnailKey(int cardIndex, bool fullscreen)
        {
            if (cardIndex == 0)
            {
                return fullscreen ? UiTheme.SettingsResolutionHighKey : UiTheme.SettingsResolutionMedKey;
            }
            return UiTheme.SettingsResolutionLowKey;
        }

        /// <summary>Ses değerini yüzde etiketine çevirir: 0.7 → "70%".</summary>
        public static string FormatPercent(float value)
        {
            if (float.IsNaN(value)) value = 0f;
            int percent = Mathf.RoundToInt(Mathf.Clamp01(value) * 100f);
            return percent.ToString(CultureInfo.InvariantCulture) + "%";
        }

        // ------------------------------------------------------------------
        // A11Y18-02: ACCESSIBILITY bolumu (runtime idempotent kurucu)
        // ------------------------------------------------------------------

        private void EnsureAccessibilitySection()
        {
            if (_a11ySectionReady) return;
            Transform parent = _panelObject != null ? _panelObject.transform : transform;
            RectTransform panelRect = _panelObject != null ? _panelObject.transform as RectTransform : null;
            if (panelRect != null)
            {
                Vector2 size = panelRect.sizeDelta;
                if (size.x < PanelWidth - 0.01f || size.y < PanelHeight - 0.01f)
                    panelRect.sizeDelta = new Vector2(Mathf.Max(size.x, PanelWidth), Mathf.Max(size.y, PanelHeight));
            }
            // Eski (Rebuild oncesi) prefabda alt dugmeler eski panele gore
            // konumlanmis olabilir; yeni panel yuksekligine tasinir.
            RepositionChild(parent, "ResumeButton", ResumeRect());
            RepositionChild(parent, "SaveGameButton", new Rect(ContentLeft, ResumeTop, 212f, ResumeHeight));
            RectTransform back = UiLookup.FindChild(parent, "BackToMenuButton") as RectTransform;
            if (back != null) PlaceTopLeft(back, (PanelWidth - 240f) * 0.5f, BackToMenuTop, 240f, BackToMenuHeight);

            EnsureA11ySectionTitle(parent);
            EnsureA11yLabel(parent, "A11yTextSizeLabel", "Text size", AccessibilityRowTop(0),
                ContentWidth - (3f * AccessibilityOptionWidth + 2f * AccessibilityOptionGap) - 16f);
            EnsureA11yLabel(parent, "A11yReduceMotionLabel", "Reduce Motion", AccessibilityRowTop(1),
                ContentWidth - SwitchWidth - 16f);
            EnsureA11yLabel(parent, "A11yColorblindLabel", "Colorblind-friendly palette", AccessibilityRowTop(2),
                ContentWidth - SwitchWidth - 16f);
            EnsureA11yLabel(parent, "A11yAssistLabel", "Cheat / Reflex assist", AccessibilityRowTop(3),
                ContentWidth - (3f * AccessibilityOptionWidth + 2f * AccessibilityOptionGap) - 16f);

            for (int i = 0; i < 3; i++)
            {
                _textSizeButtons[i] = EnsureA11yOption(parent, "A11yTextSizeOption" + i,
                    AccessibilityOptionRect(0, i), A11ySettings.TextScaleLabels[i], false, i,
                    _textSizeSurfaces, _textSizeOutlines, _textSizeLabels, i);
                _assistButtons[i] = EnsureA11yOption(parent, "A11yAssistOption" + i,
                    AccessibilityOptionRect(3, i), A11ySettings.AssistLabels[i], true, i,
                    _assistSurfaces, _assistOutlines, _assistLabels, i);
            }

            _reduceMotionToggle = EnsureA11yToggle(parent, "A11yReduceMotionToggle", "A11yReduceMotionRowHit",
                1, false);
            _colorblindToggle = EnsureA11yToggle(parent, "A11yColorblindToggle", "A11yColorblindRowHit",
                2, true);
            _a11ySectionReady = true;
            SyncAccessibilityControls();
        }

        private static void RepositionChild(Transform parent, string name, Rect rect)
        {
            if (parent == null) return;
            RectTransform child = UiLookup.FindChild(parent, name) as RectTransform;
            if (child == null) return;
            PlaceTopLeft(child, rect.x, rect.y, rect.width, rect.height);
        }

        private static void PlaceTopLeft(RectTransform rect, float x, float top, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void StretchRect(RectTransform rect, float left, float top, float right, float bottom)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, -top);
        }

        private void EnsureA11ySectionTitle(Transform parent)
        {
            TextMeshProUGUI title = UiLookup.FindText(parent, "AccessibilitySectionTitle");
            if (title == null)
            {
                var obj = new GameObject("AccessibilitySectionTitle", typeof(RectTransform));
                obj.transform.SetParent(parent, false);
                title = obj.AddComponent<TextMeshProUGUI>();
                UiFontRegistry.ApplyBold(title);
            }
            title.text = "ACCESSIBILITY";
            title.fontSize = SectionTitleFontSize;
            title.color = SectionTitleColor;
            title.fontStyle = FontStyles.Bold;
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.verticalAlignment = VerticalAlignmentOptions.Middle;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.raycastTarget = false;
            PlaceTopLeft(title.rectTransform, ContentLeft, AccessibilitySectionTop, 300f, SectionTitleHeight);

            Transform rule = UiLookup.FindChild(parent, "AccessibilitySectionRule");
            Image ruleImage = rule != null ? rule.GetComponent<Image>() : null;
            if (ruleImage == null)
            {
                var ruleObj = new GameObject("AccessibilitySectionRule", typeof(RectTransform), typeof(Image));
                ruleObj.transform.SetParent(parent, false);
                ruleImage = ruleObj.GetComponent<Image>();
            }
            ruleImage.color = SectionRuleColor;
            ruleImage.raycastTarget = false;
            PlaceTopLeft(ruleImage.rectTransform, SectionRuleX, AccessibilitySectionTop + SectionTitleHeight * 0.5f - 1f,
                ContentWidth - SectionRuleX, 2f);
        }

        private TextMeshProUGUI EnsureA11yLabel(Transform parent, string name, string text, float top, float width)
        {
            TextMeshProUGUI label = UiLookup.FindText(parent, name);
            if (label == null)
            {
                var obj = new GameObject(name, typeof(RectTransform));
                obj.transform.SetParent(parent, false);
                label = obj.AddComponent<TextMeshProUGUI>();
                UiFontRegistry.ApplyBody(label);
            }
            label.text = text;
            label.fontSize = AccessibilityLabelFontSize;
            label.color = RowLabelColor;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            PlaceTopLeft(label.rectTransform, ContentLeft, top, Mathf.Max(40f, width), AccessibilityRowHeight);
            return label;
        }

        private Button EnsureA11yOption(Transform parent, string name, Rect rect, string text, bool assist, int optionIndex,
            Image[] surfaces, Outline[] outlines, TextMeshProUGUI[] labels, int slot)
        {
            Transform existing = UiLookup.FindChild(parent, name);
            GameObject obj;
            if (existing != null)
            {
                obj = existing.gameObject;
                PlaceTopLeft(obj.transform as RectTransform, rect.x, rect.y, rect.width, rect.height);
            }
            else
            {
                obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline), typeof(Button));
                obj.transform.SetParent(parent, false);
                PlaceTopLeft(obj.transform as RectTransform, rect.x, rect.y, rect.width, rect.height);
            }
            Image image = obj.GetComponent<Image>();
            if (image == null) image = obj.AddComponent<Image>();
            UiRoundedStyle.ApplySurface(image, UiTheme.Navy700);
            Outline outline = obj.GetComponent<Outline>();
            if (outline == null) outline = obj.AddComponent<Outline>();
            outline.effectColor = UiTheme.WithAlpha(UiTheme.GoldBorder, 0.55f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            Button button = obj.GetComponent<Button>();
            if (button == null) button = obj.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f),
                pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            TextMeshProUGUI label = UiLookup.FindText(obj.transform, "Label");
            if (label == null)
            {
                var labelObj = new GameObject("Label", typeof(RectTransform));
                labelObj.transform.SetParent(obj.transform, false);
                label = labelObj.AddComponent<TextMeshProUGUI>();
                UiFontRegistry.ApplyBody(label);
                label.alignment = TextAlignmentOptions.Center;
                label.verticalAlignment = VerticalAlignmentOptions.Middle;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Ellipsis;
                label.raycastTarget = false;
                StretchRect(label.rectTransform, 6f, 2f, -6f, -2f);
            }
            label.text = text;
            label.fontSize = AccessibilityOptionFontSize;
            label.fontStyle = FontStyles.Bold;
            button.onClick.RemoveAllListeners();
            if (assist)
            {
                int captured = optionIndex;
                button.onClick.AddListener(delegate
                {
                    AudioManager.Click();
                    A11ySettings.AssistOption = captured;
                    SyncAccessibilityControls();
                });
            }
            else
            {
                int captured = optionIndex;
                button.onClick.AddListener(delegate
                {
                    AudioManager.Click();
                    A11ySettings.TextScaleOption = captured;
                    SyncAccessibilityControls();
                });
            }
            surfaces[slot] = image;
            outlines[slot] = outline;
            labels[slot] = label;
            return button;
        }

        private Toggle EnsureA11yToggle(Transform parent, string toggleName, string hitName, int rowIndex, bool colorblind)
        {
            Rect toggleRect = AccessibilityToggleRect(rowIndex);
            Transform existing = UiLookup.FindChild(parent, toggleName);
            GameObject obj;
            if (existing != null)
            {
                obj = existing.gameObject;
                PlaceTopLeft(obj.transform as RectTransform, toggleRect.x, toggleRect.y, toggleRect.width, toggleRect.height);
            }
            else
            {
                obj = new GameObject(toggleName, typeof(RectTransform), typeof(Image), typeof(Outline));
                obj.transform.SetParent(parent, false);
                PlaceTopLeft(obj.transform as RectTransform, toggleRect.x, toggleRect.y, toggleRect.width, toggleRect.height);
                Image track = obj.GetComponent<Image>();
                UiRoundedStyle.ApplySurface(track, UiToggleSwitch.OffTrackColor);
                Outline edge = obj.GetComponent<Outline>();
                edge.effectColor = UiToggleSwitch.TrackEdgeColor;
                edge.effectDistance = new Vector2(UiToggleSwitch.EdgeWidth, -UiToggleSwitch.EdgeWidth);

                var knobObj = new GameObject("Knob", typeof(RectTransform), typeof(Image));
                knobObj.transform.SetParent(obj.transform, false);
                Image knobImage = knobObj.GetComponent<Image>();
                UiRoundedStyle.ApplySurface(knobImage, UiToggleSwitch.OffKnobColor);
                knobImage.raycastTarget = false;
                RectTransform knobRect = knobObj.GetComponent<RectTransform>();
                knobRect.anchorMin = new Vector2(0f, 0.5f);
                knobRect.anchorMax = new Vector2(0f, 0.5f);
                knobRect.pivot = new Vector2(0.5f, 0.5f);
                knobRect.anchoredPosition = new Vector2(UiToggleSwitch.KnobPadding + UiToggleSwitch.KnobSize * 0.5f, 0f);
                knobRect.sizeDelta = new Vector2(UiToggleSwitch.KnobSize, UiToggleSwitch.KnobSize);

                var toggle = obj.AddComponent<Toggle>();
                toggle.targetGraphic = track;
                toggle.transition = Selectable.Transition.ColorTint;
                toggle.colors = new ColorBlock
                {
                    normalColor = Color.white,
                    highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f),
                    pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f),
                    selectedColor = Color.white,
                    disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f),
                    colorMultiplier = 1f,
                    fadeDuration = UiTheme.ButtonFadeDuration
                };
                toggle.isOn = false;
                obj.AddComponent<UiToggleSwitch>();
            }
            Toggle bound = obj.GetComponent<Toggle>();
            if (bound == null) bound = obj.AddComponent<Toggle>();
            // UiToggleSwitch kendi gorsel dinleyicisini onValueChanged'e ekler;
            // RemoveAllListeners cagirma (gorsel guncellemeyi koparir).
            bound.onValueChanged.AddListener(delegate (bool value)
            {
                if (_a11ySyncing) return;
                AudioManager.Click();
                if (colorblind) A11ySettings.Colorblind = value;
                else A11ySettings.ReduceMotion = value;
                SyncAccessibilityControls();
            });

            // 44 px satir tiklanabilirligi (odak sirasini bozmayan yardimci hedef).
            Transform hitExisting = UiLookup.FindChild(parent, hitName);
            GameObject hitObj;
            if (hitExisting != null) hitObj = hitExisting.gameObject;
            else
            {
                hitObj = new GameObject(hitName, typeof(RectTransform), typeof(Image), typeof(Button));
                hitObj.transform.SetParent(parent, false);
            }
            Rect row = AccessibilityRowRect(rowIndex);
            PlaceTopLeft(hitObj.transform as RectTransform, row.x, row.y, row.width, row.height);
            Image hitImage = hitObj.GetComponent<Image>();
            if (hitImage == null) hitImage = hitObj.AddComponent<Image>();
            hitImage.color = new Color(0f, 0f, 0f, 0f);
            hitImage.raycastTarget = true;
            Button hit = hitObj.GetComponent<Button>();
            if (hit == null) hit = hitObj.AddComponent<Button>();
            hit.targetGraphic = hitImage;
            hit.transition = Selectable.Transition.None;
            hit.navigation = new Navigation { mode = Navigation.Mode.None };
            hit.onClick.RemoveAllListeners();
            Toggle capturedToggle = bound;
            hit.onClick.AddListener(delegate
            {
                if (_a11ySyncing) return;
                capturedToggle.isOn = !capturedToggle.isOn;
            });
            hitObj.transform.SetAsLastSibling();
            return bound;
        }

        /// <summary>ACCESSIBILITY kontrollerini kalici ayarlardan senkronlar.</summary>
        public void SyncAccessibilityControls()
        {
            if (!_a11ySectionReady) return;
            _a11ySyncing = true;
            if (_reduceMotionToggle != null) _reduceMotionToggle.SetIsOnWithoutNotify(A11ySettings.ReduceMotion);
            if (_colorblindToggle != null) _colorblindToggle.SetIsOnWithoutNotify(A11ySettings.Colorblind);
            int textSelected = A11ySettings.TextScaleOption;
            int assistSelected = A11ySettings.AssistOption;
            for (int i = 0; i < 3; i++)
            {
                ApplyA11yOptionVisual(_textSizeSurfaces[i], _textSizeOutlines[i], _textSizeLabels[i], i == textSelected);
                ApplyA11yOptionVisual(_assistSurfaces[i], _assistOutlines[i], _assistLabels[i], i == assistSelected);
            }
            _a11ySyncing = false;
        }

        private static void ApplyA11yOptionVisual(Image surface, Outline outline, TextMeshProUGUI label, bool selected)
        {
            if (surface != null) surface.color = selected ? UiTheme.Gold400 : UiTheme.Navy700;
            if (outline != null)
            {
                outline.effectColor = selected ? UiTheme.Gold400 : UiTheme.WithAlpha(UiTheme.GoldBorder, 0.55f);
                outline.effectDistance = selected ? new Vector2(2.5f, -2.5f) : new Vector2(1.5f, -1.5f);
            }
            if (label != null) label.color = selected ? UiTheme.Ink900 : UiTheme.Light100;
        }

        // ------------------------------------------------------------------
        // Çalışma zamanı
        // ------------------------------------------------------------------

        private Slider _masterSlider;
        private Slider _sfxSlider;
        private Toggle _fullscreenToggle;
        private Toggle _tutorialToggle;
        private TextMeshProUGUI _masterValueText;
        private TextMeshProUGUI _sfxValueText;
        private Button _resolution1920Button;
        private Button _resolution720Button;
        private readonly Image[] _resolutionSurfaces = new Image[2];
        private readonly Outline[] _resolutionOutlines = new Outline[2];
        private readonly TextMeshProUGUI[] _resolutionTitles = new TextMeshProUGUI[2];
        private readonly TextMeshProUGUI[] _resolutionSubs = new TextMeshProUGUI[2];
        private readonly GameObject[] _resolutionBadges = new GameObject[2];
        private readonly Image[] _resolutionThumbnails = new Image[2];
        // INT-MENU (P12): thumbnail sprite referansları SceneBuilder'dan atanır.
        [SerializeField] private Sprite resolutionLowThumbnail;
        [SerializeField] private Sprite resolutionMedThumbnail;
        [SerializeField] private Sprite resolutionHighThumbnail;
        private GameObject _panelObject;
        private GameObject _dimObject;
        private NightController _night;
        private SaveSlotsPanel _slots;
        private Button _saveButton;
        private Button _backButton;
        private Button _resumeButton;
        private TextMeshProUGUI _resumeLabel;
        private TextMeshProUGUI _headerKicker;
        private bool _exitArmed;

        // HCI18-03 / COPY18-51: menüde ayarlar "ESC · CLOSE" + alt CLOSE;
        // oyun içi duraklatma yalnız alt RESUME (çift RESUME/ESC·RESUME yok).
        public const string MenuHeaderKicker = "ESC \u00B7 CLOSE";
        public const string GameplayHeaderKicker = "";
        public const string MenuPrimaryLabel = "CLOSE";
        public const string GameplayPrimaryLabel = "RESUME";

        public static string HeaderKickerFor(bool gameplay)
        {
            return gameplay ? GameplayHeaderKicker : MenuHeaderKicker;
        }

        public static string PrimaryLabelFor(bool gameplay)
        {
            return gameplay ? GameplayPrimaryLabel : MenuPrimaryLabel;
        }

        // A11Y18-02: ACCESSIBILITY bolumu runtime dugumleri (prefab Rebuild
        // oncesi/sonrasi ayni adlarla idempotent kurulur/baglanir).
        private readonly Button[] _textSizeButtons = new Button[3];
        private readonly Button[] _assistButtons = new Button[3];
        private readonly Image[] _textSizeSurfaces = new Image[3];
        private readonly Image[] _assistSurfaces = new Image[3];
        private readonly Outline[] _textSizeOutlines = new Outline[3];
        private readonly Outline[] _assistOutlines = new Outline[3];
        private readonly TextMeshProUGUI[] _textSizeLabels = new TextMeshProUGUI[3];
        private readonly TextMeshProUGUI[] _assistLabels = new TextMeshProUGUI[3];
        private Toggle _reduceMotionToggle;
        private Toggle _colorblindToggle;
        private bool _a11ySyncing;
        private bool _a11ySectionReady;

        public void BindGameplay(NightController night, SaveSlotsPanel slots)
        {
            _night = night;
            _slots = slots;
        }

        private void SetBackLabel(string text)
        {
            if (_backButton != null)
                UiLookup.SetText(UiLookup.FindText(_backButton.transform, "Label"), text);
        }

        private void BackToMenu()
        {
            AudioManager.Click();
            var session = GameSession.Instance;
            if (session != null && session.HasActiveGame)
            {
                // An active hand and the live simulation cannot be restored from a Plan save.
                if (session.State.CurrentPhase != NightPhase.Plan)
                {
                    if (!_exitArmed)
                    {
                        _exitArmed = true;
                        SetBackLabel("Exit without saving?");
                        return;
                    }
                }
                else if (!session.SaveNightEnd())
                {
                    SetBackLabel("Save failed · Retry");
                    return;
                }
            }
            Close();
            SceneFlow.LoadMainMenu();
        }

        private int _selectedResolutionHeight = 1080;
        private int _selectedWidth = 1920;
        private int _selectedHeight = 1080;
        private bool _syncing;
        private bool _desiredFullscreen;

        public bool IsOpen { get; private set; }

        /// <summary>Kullanıcının seçtiği tam ekran tercihi (Toggle.isOn ile eşitlenir).</summary>
        public bool DesiredFullscreen
        {
            get { return _desiredFullscreen; }
        }

        /// <summary>Seçili çözünürlük yüksekliği (1080 / 720) — QA ve testler için.</summary>
        public int SelectedResolutionHeight
        {
            get { return _selectedResolutionHeight; }
        }

        private void Awake()
        {
            _desiredFullscreen = Screen.fullScreen;
            _masterSlider = UiLookup.FindComponent<Slider>(transform, "MasterVolumeSlider");
            _sfxSlider = UiLookup.FindComponent<Slider>(transform, "SfxVolumeSlider");
            _fullscreenToggle = UiLookup.FindComponent<Toggle>(transform, "FullscreenToggle");
            _tutorialToggle = UiLookup.FindComponent<Toggle>(transform, "TutorialToggle");
            _masterValueText = UiLookup.FindText(transform, "MasterVolumeValueText");
            _sfxValueText = UiLookup.FindText(transform, "SfxVolumeValueText");
            _resolution1920Button = UiLookup.FindComponent<Button>(transform, "Resolution1920Button");
            _resolution720Button = UiLookup.FindComponent<Button>(transform, "Resolution720Button");
            BindResolutionCard(0, _resolution1920Button);
            BindResolutionCard(1, _resolution720Button);

            if (Screen.width == 1280 && Screen.height == 720)
            {
                _selectedResolutionHeight = 720;
                _selectedWidth = 1280;
                _selectedHeight = 720;
            }
            else
            {
                _selectedResolutionHeight = 1080;
                _selectedWidth = 1920;
                _selectedHeight = 1080;
            }
            RefreshResolutionSelection();

            if (_tutorialToggle != null)
            {
                _tutorialToggle.onValueChanged.AddListener(delegate (bool v)
                {
                    SetTutorialEnabled(v);
                });
            }
            if (_fullscreenToggle != null)
            {
                _fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
            }
            if (_masterSlider != null)
            {
                _masterSlider.onValueChanged.AddListener(delegate (float v)
                {
                    if (_masterValueText != null) _masterValueText.text = FormatPercent(v);
                    if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(v);
                });
            }
            if (_sfxSlider != null)
            {
                _sfxSlider.onValueChanged.AddListener(delegate (float v)
                {
                    if (_sfxValueText != null) _sfxValueText.text = FormatPercent(v);
                    if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(v);
                });
            }
            UiLookup.FindButton(transform, "Resolution1920Button", delegate { AudioManager.Click(); SetResolution(1920, 1080); });
            UiLookup.FindButton(transform, "Resolution720Button", delegate { AudioManager.Click(); SetResolution(1280, 720); });
            _resumeButton = UiLookup.FindButton(transform, "ResumeButton", delegate { AudioManager.Click(); Close(); });
            _resumeLabel = _resumeButton != null ? UiLookup.FindText(_resumeButton.transform, "Label") : null;
            _headerKicker = UiLookup.FindText(transform, "Header/HeaderKicker");
            ApplyContextLabels(IsGameplayContext());
            _backButton = UiLookup.FindButton(transform, "BackToMenuButton", BackToMenu);
            _saveButton = UiLookup.FindButton(transform, "SaveGameButton", delegate
            {
                AudioManager.Click();
                if (_slots != null) _slots.OpenForSave();
            });
            TextMeshProUGUI title = UiLookup.FindText(transform, "TitleText");
            UiFontRegistry.ApplyTitle(title);

            SyncFromAudio();
            SyncTutorialToggle();
            // Kok aktif kalir (Esc Update'i islemeli); gizlenen kismi paneldir.
            _panelObject = UiLookup.FindObject(transform, "SettingsPanel");
            _dimObject = _panelObject != null ? UiLookup.FindObject(_panelObject.transform, "ModalDim") : null;
            EnsureRowHitAreas();
            EnsureAccessibilitySection();
            SetPanelVisible(false);
            IsOpen = false;
        }

        /// <summary>
        /// A11Y18-06: toggle satırının tamamı (44 px yükseklik) tıklanabilir ve
        /// slider'ın kendi rayı 44 px yükseklikte saydam bir tıklama yüzeyi alır.
        /// Eski prefab'larda da çalışır; yeniden kurulumda SceneBuilder aynı
        /// geometriyi üretir.
        /// </summary>
        private void EnsureRowHitAreas()
        {
            Transform parent = _panelObject != null ? _panelObject.transform : transform;
            EnsureToggleRowHitArea(parent, "FullscreenRowHit", 0, _fullscreenToggle);
            EnsureToggleRowHitArea(parent, "TutorialRowHit", 1, _tutorialToggle);
            EnsureSliderHitSurface(_masterSlider, 0);
            EnsureSliderHitSurface(_sfxSlider, 1);
        }

        private static void EnsureToggleRowHitArea(Transform parent, string name, int index, Toggle toggle)
        {
            if (parent == null || toggle == null) return;
            if (parent.Find(name) != null) return;
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            obj.transform.SetAsLastSibling();
            Rect row = ToggleRowRect(index);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(row.x, -row.y);
            rect.sizeDelta = new Vector2(row.width, row.height);
            var image = obj.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = true;
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            // Saydam yardimci tiklama alani Tab sirasina girmez; anahtar kendisi odaklanir.
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            Toggle captured = toggle;
            button.onClick.AddListener(delegate
            {
                AudioManager.Click();
                captured.isOn = !captured.isOn;
            });
        }

        private static void EnsureSliderHitSurface(Slider slider, int index)
        {
            if (slider == null) return;
            Rect row = SliderRowRect(index);
            var rect = slider.transform as RectTransform;
            if (rect != null)
            {
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(row.x, -row.y);
                rect.sizeDelta = new Vector2(row.width, row.height);
            }
            Image hit = slider.GetComponent<Image>();
            if (hit == null) hit = slider.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
        }

        private void BindResolutionCard(int index, Button button)
        {
            if (button == null) return;
            _resolutionSurfaces[index] = button.GetComponent<Image>();
            Outline outline = button.GetComponent<Outline>();
            _resolutionOutlines[index] = outline;
            _resolutionTitles[index] = UiLookup.FindText(button.transform, "TitleText");
            _resolutionSubs[index] = UiLookup.FindText(button.transform, "SubText");
            _resolutionBadges[index] = UiLookup.FindObject(button.transform, "CheckBadge");
            _resolutionThumbnails[index] = UiLookup.FindComponent<Image>(button.transform, "ResolutionThumbnail");
        }

        private Sprite ResolutionThumbnailSprite(int cardIndex, bool fullscreen)
        {
            if (cardIndex == 1) return resolutionLowThumbnail;
            return fullscreen ? resolutionHighThumbnail : resolutionMedThumbnail;
        }

        private void ApplyResolutionThumbnail(int index, bool selected)
        {
            Image thumbnail = _resolutionThumbnails[index];
            if (thumbnail == null) return;
            Sprite desired = ResolutionThumbnailSprite(index, _desiredFullscreen);
            if (desired != null) thumbnail.sprite = desired;
            thumbnail.color = selected ? ResolutionThumbnailSelectedTint : ResolutionThumbnailUnselectedTint;
        }

        private void SetPanelVisible(bool visible)
        {
            if (_panelObject != null) _panelObject.SetActive(visible);
            else gameObject.SetActive(visible);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !ModalEscapeGuard.ConsumedThisFrame)
            {
                HandleEscapePressed();
            }
        }

        /// <summary>
        /// REV-05: ESC yalnızca en üst modalı kapatır. Pause açıkken ESC önce
        /// açık kayıt slotlarını, sonra Pause'u kapatır; Pause kapalıyken başka
        /// bir engelleyici modal açıksa ya da aynı karede bir modal ESC'yi
        /// tükettiyse Ayarlar açılmaz.
        /// </summary>
        public static bool ShouldOpenOnEscape(bool isOpen, bool slotsOpen, bool otherModalOpen, bool escapeConsumedThisFrame)
        {
            if (isOpen || slotsOpen) return false;
            if (escapeConsumedThisFrame) return false;
            if (otherModalOpen) return false;
            return true;
        }

        /// <summary>ESC girişini işler (test edilebilir; klavye olayından bağımsız).</summary>
        public bool HandleEscapePressed()
        {
            if (IsOpen)
            {
                if (_slots != null && _slots.IsOpen) _slots.Close();
                else Close();
                ModalEscapeGuard.Consume();
                return true;
            }
            bool slotsOpen = _slots != null && _slots.IsOpen;
            bool otherModalOpen = IsOtherModalOpen();
            if (!ShouldOpenOnEscape(IsOpen, slotsOpen, otherModalOpen, ModalEscapeGuard.ConsumedThisFrame))
                return false;
            Open();
            ModalEscapeGuard.Consume();
            return true;
        }

        private bool IsOtherModalOpen()
        {
            if (NarrativeModalCoordinator.Shared.HasActiveModal) return true;
            // A11Y18-01: odak kapsami kayitli herhangi bir modal (gazete, telefon,
            // rapor, PLAN, personel, gardirop, kayit yuvalari, harita onayi vb.)
            // acikken ESC yalniz onu kapatir; Ayarlar bunun ustune acilmaz.
            if (FocusNavigator.HasOpenScopeOtherThan(gameObject)) return true;
            // A11Y18-01: yerleştirme modu açıkken ESC önce yerleştirmeyi iptal eder,
            // Ayarlar'ı açmaz (PlacementModeController ESC'yi tüketir).
            PlacementModeController placement = Object.FindAnyObjectByType<PlacementModeController>(
                FindObjectsInactive.Include);
            if (placement != null && placement.Mode != PlacementInteractionMode.None) return true;
            Transform scope = transform.parent;
            if (scope == null) return false;
            return NarrativeModalChrome.IsAnyBlockingModalOpen(scope, gameObject);
        }

        public bool IsGameplayContext()
        {
            var session = GameSession.Instance;
            return gameObject.scene.name != SceneNames.MainMenu
                && session != null && session.HasActiveGame;
        }

        private void ApplyContextLabels(bool gameplay)
        {
            if (_resumeLabel != null) _resumeLabel.text = PrimaryLabelFor(gameplay);
            if (_headerKicker != null)
            {
                string kicker = HeaderKickerFor(gameplay);
                _headerKicker.text = kicker;
                _headerKicker.gameObject.SetActive(!string.IsNullOrEmpty(kicker));
            }
        }

        public void Open()
        {
            SyncFromAudio();
            SyncTutorialToggle();
            RefreshResolutionSelection();
            var session = GameSession.Instance;
            bool gameplay = gameObject.scene.name != SceneNames.MainMenu
                && session != null && session.HasActiveGame;
            ApplyContextLabels(gameplay);
            bool canSave = gameplay && session.State.CurrentPhase == NightPhase.Plan;
            if (_night != null) _night.SettingsOpen = true;
            if (_saveButton != null)
            {
                _saveButton.gameObject.SetActive(gameplay && _slots != null);
                _saveButton.interactable = canSave;
                UiLookup.SetText(UiLookup.FindText(_saveButton.transform, "Label"),
                    canSave ? "SAVE GAME" : "SAVE IN PLAN");
            }
            _exitArmed = false;
            if (_backButton != null) _backButton.gameObject.SetActive(gameplay);
            SetBackLabel(canSave ? "Save & return to menu" : "Back to menu");
            SetPanelVisible(true);
            IsOpen = true;
            UiPanelTween.Show(_panelObject, _dimObject);
            SyncAccessibilityControls();
            // A11Y18-01: ilk odak RESUME; arka plan (HUD/PLAN vb.) odak kapsami
            // acikken etkilesimsiz kalir, kapanista onceki odak geri yuklenir.
            FocusNavigator.OpenPanel(this, _panelObject != null ? _panelObject : gameObject,
                new[] { "ResumeButton" }, delegate { HandleEscapePressed(); });
        }

        private void OnDisable()
        {
            if (_night != null) _night.SettingsOpen = false;
            if (IsOpen) FocusNavigator.CloseScope(this);
        }

        public void Close()
        {
            if (_night != null) _night.SettingsOpen = false;
            if (IsOpen && _slots != null && _slots.IsOpen) _slots.Close();
            FocusNavigator.CloseScope(this);
            IsOpen = false;
            UiPanelTween.Hide(_panelObject, _dimObject, delegate { if (!IsOpen) SetPanelVisible(false); });
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        private void SyncFromAudio()
        {
            AudioManager audio = AudioManager.Instance;
            _syncing = true;
            if (audio != null)
            {
                if (_masterSlider != null) _masterSlider.SetValueWithoutNotify(audio.MasterVolume);
                if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(audio.SfxVolume);
            }
            if (_masterValueText != null)
                _masterValueText.text = FormatPercent(_masterSlider != null ? _masterSlider.value : 1f);
            if (_sfxValueText != null)
                _sfxValueText.text = FormatPercent(_sfxSlider != null ? _sfxSlider.value : 1f);
            // Tam ekran tercihi tek modelde tutulur (_desiredFullscreen): Editor
            // gibi Screen.fullScreen'in aninda guncellenmedigi ortamlarda da
            // panel kapanip acildiginda anahtar secili durumu korur.
            if (_fullscreenToggle != null) _fullscreenToggle.SetIsOnWithoutNotify(_desiredFullscreen);
            _syncing = false;
        }

        // UX-D: "Kara Necmi tips" anahtari. Durum PlayerPrefs + GameState
        // bayraginda tutulur; TutorialController balonu buna gore gizler.
        private void SyncTutorialToggle()
        {
            if (_tutorialToggle == null) return;
            bool disabled = PlayerPrefs.GetInt(TutorialController.DisabledPlayerPrefKey, 0) == 1;
            if (!disabled)
            {
                HouseEdge.Core.GameSession session = HouseEdge.Core.GameSession.Instance;
                if (session != null && session.State != null
                    && !HouseEdge.Simulation.NecmiTutorialSession.IsEnabled(session.State))
                {
                    disabled = HouseEdge.Simulation.NecmiTutorialSession.GetFlagBool(
                        session.State, HouseEdge.Simulation.NecmiTutorialSession.DisabledFlagKey);
                }
            }
            _tutorialToggle.SetIsOnWithoutNotify(!disabled);
        }

        private void SetTutorialEnabled(bool enabled)
        {
            TutorialController tutorial = FindAnyObjectByType<TutorialController>(FindObjectsInactive.Include);
            if (tutorial != null)
            {
                tutorial.SetDisabledFromSettings(!enabled);
                return;
            }
            PlayerPrefs.SetInt(TutorialController.DisabledPlayerPrefKey, enabled ? 0 : 1);
            PlayerPrefs.Save();
            HouseEdge.Core.GameSession session = HouseEdge.Core.GameSession.Instance;
            if (session != null && session.State != null)
            {
                HouseEdge.Simulation.NecmiTutorialSession.SetDisabled(session.State, !enabled);
            }
        }

        private void OnFullscreenChanged(bool fullscreen)
        {
            _desiredFullscreen = fullscreen;
            if (_syncing) return;
            // Tam ekran değişince 1920x1080 kartının thumbnail'ı Orta ↔ Yüksek
            // arasında güncellenir (seçim durumu korunarak).
            RefreshResolutionSelection();
            ApplyDisplayMode();
        }

        private void ApplyDisplayMode()
        {
            // Tek dogruluk kaynagi Toggle.isOn: hangi yoldan degisirse degilsin
            // (tik, programatik atama) ekran modu ve tercih ondan turetilir.
            if (_fullscreenToggle != null) _desiredFullscreen = _fullscreenToggle.isOn;
            Screen.SetResolution(_selectedWidth, _selectedHeight,
                _desiredFullscreen ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.Windowed);
        }

        private void SetResolution(int width, int height)
        {
            _selectedResolutionHeight = width <= 1280 && height <= 720 ? 720 : 1080;
            _selectedWidth = _selectedResolutionHeight == 720 ? 1280 : 1920;
            _selectedHeight = _selectedResolutionHeight;
            ApplyDisplayMode();
            RefreshResolutionSelection();
        }

        // Seçili kart: koyu çelik yüzey + 2.5 px altın çerçeve + altın onay
        // rozeti + altın alt başlık. Seçili olmayan: lacivert satır + soluk
        // altın çerçeve. Palet krem/lacivert/altın diliyle uyumlu.
        private void RefreshResolutionSelection()
        {
            ApplyResolutionState(0, _selectedResolutionHeight == 1080);
            ApplyResolutionState(1, _selectedResolutionHeight == 720);
        }

        private void ApplyResolutionState(int index, bool selected)
        {
            Image surface = _resolutionSurfaces[index];
            if (surface != null)
                surface.color = selected ? SelectedResolutionColor : UnselectedResolutionColor;
            Outline outline = _resolutionOutlines[index];
            if (outline != null)
            {
                outline.effectColor = selected ? ResolutionSelectedFrameColor : ResolutionUnselectedFrameColor;
                outline.effectDistance = selected ? new Vector2(2.5f, -2.5f) : new Vector2(1.5f, -1.5f);
            }
            TextMeshProUGUI title = _resolutionTitles[index];
            if (title != null)
                title.color = selected ? SelectedResolutionTextColor : UnselectedResolutionTextColor;
            TextMeshProUGUI sub = _resolutionSubs[index];
            if (sub != null)
                sub.color = selected ? ResolutionSubSelectedColor : ResolutionSubColor;
            GameObject badge = _resolutionBadges[index];
            if (badge != null && badge.activeSelf != selected) badge.SetActive(selected);
            ApplyResolutionThumbnail(index, selected);
        }
    }
}
