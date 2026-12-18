using System.Collections.Generic;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>Kart/çip ikon kümesi (runtime üretilen basit vektör glifler).</summary>
    public enum GameIcon
    {
        Star = 0,
        Heart = 1,
        Coin = 2,
        Lock = 3,
        Play = 4,
        Trash = 5,
        Check = 6,
        Chip = 7,
        Shield = 8,
        Cocktail = 9,
        Table = 10,
        Moon = 11,
        Building = 12,
        Sparkle = 13,
        Bag = 14,
        Gift = 15,
        ArrowUp = 16,
        Exit = 17,
        Tag = 18,
        Crown = 19
    }

    /// <summary>Çip/rozet renk ailesi (dolgu + okunur metin).</summary>
    public enum ChipTone
    {
        Cream = 0,
        Gold = 1,
        Green = 2,
        Red = 3,
        Navy = 4,
        Muted = 5
    }

    /// <summary>
    /// UI-G1 ortak "oyun kartı" dili: ikon madalyonu, renkli çip/rozet,
    /// altın çerçeve, kesikli boş-slot çerçevesi ve hover kaldırma efekti.
    /// Tüm görseller çalışma anında üretilir (harici sprite/meta gerekmez);
    /// yerleşim/ölçü yardımcıları saf fonksiyondur ve EditMode testleri
    /// doğrudan çağırır.
    /// </summary>
    public static class UiGameCards
    {
        // ---- Ölçüler (test edilebilir sabitler) ----

        public const float ChipHeight = 24f;
        public const float ChipFontSize = 16f;
        public const float ChipIconSize = 14f;
        public const float ChipPadX = 9f;
        public const float ChipIconGap = 5f;
        public const float ChipGap = 6f;
        public const float MedallionRing = 3f;
        public const float HoverLiftPixels = 2f;
        public const float FrameThickness = 2f;
        public const float MinTouchHeight = 44f;

        /// <summary>Metin genişliği tahmini için ortalama karakter katsayısı.</summary>
        public const float CharWidthFactor = 0.56f;
        /// <summary>Çip metni için güvenli (BÜYÜK HARF dahil) karakter katsayısı (yedek).</summary>
        public const float ChipTextFactor = 0.64f;
        /// <summary>Çip kutusuna eklenen güvenli sağ pay (px).</summary>
        public const float ChipSlack = 6f;
        /// <summary>Çip etiketinin sağ iç payı (px).</summary>
        public const float ChipLabelRightPad = 3f;
        /// <summary>Glif tablosundan hesaplanan metne eklenen güvenlik çarpanı (TMP yuvarlaması).</summary>
        public const float ChipGlyphSafety = 1.08f;
        /// <summary>Bilinmeyen (ASCII dışı) karakter için yedek ilerleme (em).</summary>
        public const float ChipFallbackAdvanceEm = 0.66f;

        // ---- Çip aileleri için sabit alt sınır genişlikleri (px) ----
        // TMP runtime ölçümüne güvenilmez; her aile en az bu genişliktedir,
        // metin daha uzunsa glif tablosu genişletir (bkz. ChipWidth).

        public const float MinPriceChip = 112f;
        public const float MinPriceChipWide = 124f;
        public const float MinPrestigeChip = 140f;
        public const float MinOwnedBadge = 100f;
        public const float MinLockedBadge = 104f;
        public const float MinLockReasonChip = 150f;
        public const float MinRoleChip = 132f;
        public const float MinWageChip = 128f;
        public const float MinTableChip = 150f;
        public const float MinTraitChip = 96f;
        public const float MinStatChip = 92f;
        public const float MinNightChip = 86f;
        public const float MinSaveNightChip = 104f;
        public const float MinSaveSlotChip = 104f;
        public const float MinSaveVenueChip = 170f;
        public const float MinSaveCashChip = 112f;
        public const float MinRibbon = 132f;

        /// <summary>
        /// Barlow Bold 16 px glif ilerlemeleri (em): ASCII 32..126. PIL ile
        /// ölçüldü; çip metni genişliği runtime'da TMP'den değil bu tablodan
        /// hesaplanır (ilk karede/fontsuz TMP ölçümü 0 dönebiliyor).
        /// </summary>
        private static readonly float[] GlyphAdvanceEm =
        {
            0.203f, 0.344f, 0.359f, 0.688f, 0.578f, 0.828f, 0.703f, 0.172f, 0.344f, 0.344f,
            0.406f, 0.484f, 0.266f, 0.406f, 0.266f, 0.469f, 0.562f, 0.359f, 0.562f, 0.547f,
            0.609f, 0.547f, 0.531f, 0.500f, 0.547f, 0.531f, 0.359f, 0.312f, 0.484f, 0.484f,
            0.484f, 0.516f, 0.812f, 0.672f, 0.625f, 0.609f, 0.625f, 0.578f, 0.562f, 0.609f,
            0.625f, 0.266f, 0.578f, 0.625f, 0.578f, 0.719f, 0.672f, 0.625f, 0.594f, 0.594f,
            0.609f, 0.594f, 0.578f, 0.625f, 0.625f, 0.875f, 0.625f, 0.609f, 0.562f, 0.422f,
            0.469f, 0.422f, 0.469f, 0.516f, 0.234f, 0.531f, 0.562f, 0.531f, 0.562f, 0.547f,
            0.391f, 0.562f, 0.547f, 0.250f, 0.250f, 0.531f, 0.250f, 0.828f, 0.547f, 0.562f,
            0.562f, 0.562f, 0.391f, 0.500f, 0.375f, 0.547f, 0.516f, 0.781f, 0.531f, 0.500f,
            0.453f, 0.375f, 0.203f, 0.375f, 0.531f
        };

        // ---- Renkler (krem-lacivert-altın palet) ----

        public static readonly Color CardSurface = UiTheme.Hex("22384F");
        public static readonly Color CardSurfaceHover = UiTheme.Hex("2C465F");
        public static readonly Color CardSurfaceSelected = UiTheme.Hex("3A3320");
        public static readonly Color CardSurfaceSelectedHover = UiTheme.Hex("4A422A");
        public static readonly Color CardSurfaceLocked = UiTheme.Hex("1A2735");
        public static readonly Color CardInset = UiTheme.Hex("162132");
        public static readonly Color FrameGold = UiTheme.Gold400;
        public static readonly Color FrameGoldSoft = UiTheme.GoldBorder;
        public static readonly Color RimCream = UiTheme.Hex("F0E4C8");
        public static readonly Color ChipCreamSurface = UiTheme.Hex("F2EAD6");
        public static readonly Color ChipNavySurface = UiTheme.Hex("152232");
        public static readonly Color ChipMutedSurface = UiTheme.Hex("2C3949");
        public static readonly Color ChipGoldSurface = UiTheme.Gold400;
        public static readonly Color ChipGreenSurface = UiTheme.Green500;
        public static readonly Color ChipRedSurface = UiTheme.Red600;
        public static readonly Color OwnedGreen = UiTheme.Hex("8FE0AE");

        /// <summary>Çip dolgusu.</summary>
        public static Color ChipBackground(ChipTone tone)
        {
            // A11Y18-08: renk korlugu paleti acikken yesil/kirmizi cipler mavi/turuncuya doner.
            if (A11ySettings.Colorblind)
            {
                if (tone == ChipTone.Green) return UiA11y.ColorblindBlueFill;
                if (tone == ChipTone.Red) return UiA11y.ColorblindAmberFill;
            }
            switch (tone)
            {
                case ChipTone.Cream: return ChipCreamSurface;
                case ChipTone.Gold: return ChipGoldSurface;
                case ChipTone.Green: return ChipGreenSurface;
                case ChipTone.Red: return ChipRedSurface;
                case ChipTone.Muted: return ChipMutedSurface;
                default: return ChipNavySurface;
            }
        }

        /// <summary>Çip metni/ikon rengi (her dolgu için ≥4.5:1).</summary>
        public static Color ChipForeground(ChipTone tone)
        {
            switch (tone)
            {
                case ChipTone.Cream:
                case ChipTone.Gold:
                case ChipTone.Green: return UiTheme.Ink900;
                case ChipTone.Red: return UiTheme.Cream100;
                case ChipTone.Muted: return UiTheme.Light400;
                default: return UiTheme.Light100;
            }
        }

        /// <summary>Kaba metin genişliği (px): TMP oto-küçültme için üst sınır tahmini.</summary>
        public static float TextWidth(string text, float fontSize, float factor = CharWidthFactor)
        {
            if (string.IsNullOrEmpty(text) || fontSize <= 0f) return 0f;
            return text.Length * fontSize * factor;
        }

        /// <summary>Metnin Barlow Bold ilerleme toplamı (em): glif tablosundan saf hesap.</summary>
        public static float GlyphAdvanceEmSum(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            float total = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                total += (c >= (char)32 && c <= (char)126)
                    ? GlyphAdvanceEm[c - 32]
                    : ChipFallbackAdvanceEm;
            }
            return total;
        }

        /// <summary>
        /// Çip metni için genişlik (px, saf): glif tablosu toplamı × punto × 1.08
        /// güvenlik + 6 px pay. TMP ölçümü kullanılmaz; tablo PIL ile ölçülen
        /// Barlow Bold ilerlemeleridir ve testte gerçek genişliklerin üstünde
        /// kaldığı doğrulanır.
        /// </summary>
        public static float ChipTextWidth(string text, float fontSize)
        {
            if (string.IsNullOrEmpty(text) || fontSize <= 0f) return 0f;
            return GlyphAdvanceEmSum(text) * fontSize * ChipGlyphSafety + ChipSlack;
        }

        /// <summary>Çip kutusu genişliği: iç pay + opsiyonel ikon + glif tabanlı metin.</summary>
        public static float ChipWidth(string text, bool hasIcon, float fontSize = ChipFontSize,
            float height = ChipHeight)
        {
            float icon = hasIcon ? ChipIconSize + ChipIconGap : 0f;
            float width = ChipPadX * 2f + icon + ChipTextWidth(text, fontSize);
            return Mathf.Max(height, width);
        }

        /// <summary>Çip kutusu genişliği + aile alt sınırı (minWidth).</summary>
        public static float ChipWidth(string text, bool hasIcon, float fontSize, float height, float minWidth)
        {
            return Mathf.Max(minWidth, ChipWidth(text, hasIcon, fontSize, height));
        }

        /// <summary>Fiyat çipi alt sınırı: "$600" 112, "$1,000" ve üstü 124 px.</summary>
        public static float PriceChipMinWidth(string text)
        {
            int len = string.IsNullOrEmpty(text) ? 0 : text.Length;
            return len >= 6 ? MinPriceChipWide : MinPriceChip;
        }

        /// <summary>
        /// Çip içindeki etiket kutusunun genişliği (saf): glif tabanlı metin + 2 px.
        /// </summary>
        public static float ChipLabelWidth(string text, bool hasIcon, float fontSize = ChipFontSize)
        {
            return ChipTextWidth(text, fontSize) + 2f;
        }

        /// <summary>Ardışık çiplerin toplam genişliği (aralıklar dahil).</summary>
        public static float RowWidth(params float[] widths)
        {
            if (widths == null || widths.Length == 0) return 0f;
            float total = 0f;
            for (int i = 0; i < widths.Length; i++)
            {
                total += Mathf.Max(0f, widths[i]);
                if (i > 0) total += ChipGap;
            }
            return total;
        }

        /// <summary>Pip çipi (etiket + 5 yıldız/kalp) genişliği (saf, güvenli tahmin).</summary>
        public static float PipChipWidth(string label, int pipCount, float fontSize = ChipFontSize,
            float pipSize = 11f, float pipGap = 2f)
        {
            int count = Mathf.Max(0, pipCount);
            float pips = count * pipSize + Mathf.Max(0, count - 1) * pipGap;
            return ChipPadX * 2f + ChipTextWidth(label, fontSize) + 6f + pips;
        }

        /// <summary>
        /// Nitelik çipi: "Skill" etiketi + 5 yıldız/kalp. Dolu pip'ler renkli,
        /// boş pip'ler soluk; böylece değer hem ikon hem metinle okunur. Etiket
        /// genişliği TMP'den ölçülür (yedek: güvenli tahmin), pip'ler etiketin
        /// hemen sağından başlar.
        /// </summary>
        public static RectTransform PipChip(Transform parent, string name, string label, int filled, int max,
            GameIcon icon, Color filledColor, ChipTone tone = ChipTone.Navy,
            float fontSize = ChipFontSize, float pipSize = 11f, float pipGap = 2f,
            float height = ChipHeight)
        {
            int count = Mathf.Max(1, max);
            var chip = new GameObject(name, typeof(RectTransform), typeof(Image));
            chip.transform.SetParent(parent, false);
            var chipRect = chip.GetComponent<RectTransform>();
            var image = chip.GetComponent<Image>();
            ApplyPill(image, ChipBackground(tone));
            image.raycastTarget = false;

            Color foreground = ChipForeground(tone);
            TextMeshProUGUI text = Label(chip.transform, "Label", label, fontSize, foreground, true);
            // Çip etiketi: sabit genişlik + taşma modu (asla "..."; ilk karede
            // TMP ölçümüne güvenilmez).
            text.enableAutoSizing = false;
            text.overflowMode = TextOverflowModes.Overflow;
            float textWidth = ChipTextWidth(label, fontSize) + 2f;
            float pipsWidth = count * pipSize + Mathf.Max(0, count - 1) * pipGap;
            float contentWidth = textWidth + 5f + pipsWidth;
            float width = Mathf.Max(MinStatChip, Mathf.Max(height, ChipPadX * 2f + contentWidth));
            float startX = Mathf.Max(0f, (width - contentWidth) * 0.5f);
            chipRect.sizeDelta = new Vector2(width, height);
            Place(text.rectTransform, startX, 1f, textWidth, height - 2f);

            float cursor = startX + textWidth + 5f;
            for (int i = 0; i < count; i++)
            {
                Color pipColor = i < Mathf.Clamp(filled, 0, count)
                    ? filledColor
                    : new Color(UiTheme.Light400.r, UiTheme.Light400.g, UiTheme.Light400.b, 0.28f);
                IconImage(chip.transform, "Pip" + i, icon, pipSize, pipColor, cursor,
                    (height - pipSize) * 0.5f);
                cursor += pipSize + pipGap;
            }
            return chipRect;
        }

        // ---- Yerleşim yardımcıları (sol-üst orijin) ----

        /// <summary>RectTransform'u sol-üst köşeye (x, top) yerleştirir.</summary>
        public static void Place(RectTransform rect, float x, float top, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        /// <summary>Sağ kenara hizalı yerleştirme (kart içi sağ aksiyonlar).</summary>
        public static void PlaceRight(RectTransform rect, float right, float top, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-right, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        public static void Stretch(RectTransform rect)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        // ---- Metin ----

        public static TextMeshProUGUI Label(Transform parent, string name, string text, float fontSize,
            Color color, bool bold = false, TextAlignmentOptions alignment = TextAlignmentOptions.Left,
            float minFontSize = 16f)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = fontSize;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Min(minFontSize, fontSize);
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.alignment = alignment;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.color = color;
            tmp.raycastTarget = false;
            if (bold)
            {
                tmp.fontStyle = FontStyles.Bold;
                UiFontRegistry.ApplyBold(tmp);
            }
            else UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        // ---- Çipler ----

        /// <summary>
        /// Yuvarlak çip: [ikon] + metin. Genişlik, etiketin TMP ölçümü (yoksa
        /// güvenli ChipWidth tahmini) + sağ pay ile belirlenir; etiket asla
        /// kesilmez. Yerleşimi çağıran yapar (Place/PlaceRight).
        /// </summary>
        public static RectTransform Chip(Transform parent, string name, GameIcon? icon, string text,
            ChipTone tone = ChipTone.Navy, float fontSize = ChipFontSize, float height = ChipHeight,
            float minWidth = 0f)
        {
            var chip = new GameObject(name, typeof(RectTransform), typeof(Image));
            chip.transform.SetParent(parent, false);
            var chipRect = chip.GetComponent<RectTransform>();
            var image = chip.GetComponent<Image>();
            ApplyPill(image, ChipBackground(tone));
            image.raycastTarget = false;

            // Sabit, cömert genişlik: glif tablosu + aile alt sınırı. Etiket
            // taşma modunda çizilir (ellipsis kapalı); TMP runtime ölçümü yok.
            // İçerik (ikon + metin) çip içinde yatayda ortalanır: aile alt sınırı
            // genişletirse boşluk iki yana dengeli dağılır.
            float labelWidth = ChipTextWidth(text ?? "", fontSize) + 2f;
            float iconPart = icon.HasValue ? ChipIconSize + ChipIconGap : 0f;
            float contentWidth = iconPart + labelWidth;
            float width = Mathf.Max(height, Mathf.Max(minWidth, ChipPadX * 2f + contentWidth));
            float startX = Mathf.Max(0f, (width - contentWidth) * 0.5f);
            chipRect.sizeDelta = new Vector2(width, height);
            if (icon.HasValue)
            {
                IconImage(chip.transform, "Icon", icon.Value, ChipIconSize, ChipForeground(tone),
                    startX, (height - ChipIconSize) * 0.5f);
            }
            TextMeshProUGUI label = Label(chip.transform, "Label", text, fontSize, ChipForeground(tone), true);
            label.enableAutoSizing = false;
            label.overflowMode = TextOverflowModes.Overflow;
            Place(label.rectTransform, startX + iconPart, 1f, labelWidth, height - 2f);
            return chipRect;
        }

        /// <summary>Oyuncu geri bildirimi çipi: altın çerçeveli, hafif parlak.</summary>
        public static RectTransform AccentChip(Transform parent, string name, GameIcon? icon, string text,
            ChipTone tone = ChipTone.Gold, float fontSize = ChipFontSize, float height = 26f)
        {
            RectTransform chip = Chip(parent, name, icon, text, tone, fontSize, height);
            var glow = chip.gameObject.AddComponent<Outline>();
            glow.effectColor = new Color(FrameGold.r, FrameGold.g, FrameGold.b, 0.55f);
            glow.effectDistance = new Vector2(1f, -1f);
            return chip;
        }

        // ---- İkon madalyonu ----

        /// <summary>
        /// Krem-altın çerçeveli yuvarlak ikon madalyonu. Dönen RectTransform
        /// madalyonun KÖKÜDÜR (çağıran bunu Place ile konumlar); iç ikon/portre
        /// alanı <paramref name="content"/> ile verilir ve dairesel Mask ile
        /// kırpılır. (Kök ayrı döndüğü için altın halka ile iç disk aynı yerde
        /// kalır.)
        /// </summary>
        public static RectTransform Medallion(Transform parent, string name, float size, Color surface,
            Color ring, out RectTransform content, GameIcon? icon = null, Color? iconColor = null)
        {
            var root = new GameObject(name, typeof(RectTransform));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(size, size);

            var ringObj = new GameObject("Ring", typeof(RectTransform), typeof(Image));
            ringObj.transform.SetParent(root.transform, false);
            var ringRect = ringObj.GetComponent<RectTransform>();
            Stretch(ringRect);
            var ringImage = ringObj.GetComponent<Image>();
            ringImage.sprite = DiscSprite();
            ringImage.color = ring;
            ringImage.raycastTarget = false;

            var surfaceObj = new GameObject("Surface", typeof(RectTransform), typeof(Image), typeof(Mask));
            surfaceObj.transform.SetParent(root.transform, false);
            var surfaceRect = surfaceObj.GetComponent<RectTransform>();
            Stretch(surfaceRect);
            surfaceRect.offsetMin = new Vector2(MedallionRing, MedallionRing);
            surfaceRect.offsetMax = new Vector2(-MedallionRing, -MedallionRing);
            var surfaceImage = surfaceObj.GetComponent<Image>();
            surfaceImage.sprite = DiscSprite();
            surfaceImage.color = surface;
            surfaceImage.raycastTarget = false;
            // Dairesel maske: portre/parça ikonu madalyonun dışına taşmaz.
            var mask = surfaceObj.GetComponent<Mask>();
            mask.showMaskGraphic = true;

            var contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.transform.SetParent(surfaceObj.transform, false);
            content = contentObj.GetComponent<RectTransform>();
            Stretch(content);

            if (icon.HasValue)
            {
                var iconObj = new GameObject("Glyph", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(content, false);
                var iconRect = iconObj.GetComponent<RectTransform>();
                Stretch(iconRect);
                float glyph = size * 0.15f;
                iconRect.offsetMin = new Vector2(glyph, glyph);
                iconRect.offsetMax = new Vector2(-glyph, -glyph);
                var iconImage = iconObj.GetComponent<Image>();
                iconImage.sprite = IconSprite(icon.Value);
                iconImage.color = iconColor ?? UiTheme.Cream100;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
            }
            return rect;
        }

        /// <summary>Madalyonun alt-sağ köşesine oturan rol rozeti.</summary>
        public static RectTransform RoleBadge(Transform parent, string name, float size, GameIcon icon,
            Color surface, Color glyph, float rightInset, float bottomInset)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(-rightInset, bottomInset);
            rect.sizeDelta = new Vector2(size, size);
            var image = obj.GetComponent<Image>();
            image.sprite = DiscSprite();
            image.color = surface;
            image.raycastTarget = false;

            var glyphObj = new GameObject("Glyph", typeof(RectTransform), typeof(Image));
            glyphObj.transform.SetParent(obj.transform, false);
            var glyphRect = glyphObj.GetComponent<RectTransform>();
            Stretch(glyphRect);
            glyphRect.offsetMin = new Vector2(size * 0.24f, size * 0.24f);
            glyphRect.offsetMax = new Vector2(-size * 0.24f, -size * 0.24f);
            var glyphImage = glyphObj.GetComponent<Image>();
            glyphImage.sprite = IconSprite(icon);
            glyphImage.color = glyph;
            glyphImage.preserveAspect = true;
            glyphImage.raycastTarget = false;
            return rect;
        }

        /// <summary>Düz ikon (çip/buton içi). Sol-üst orijinli yerleşim.</summary>
        public static Image IconImage(Transform parent, string name, GameIcon icon, float size, Color color,
            float x = 0f, float top = 0f)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            Place(rect, x, top, size, size);
            var image = obj.GetComponent<Image>();
            image.sprite = IconSprite(icon);
            image.color = color;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        // ---- Çerçeveler ----

        /// <summary>Altın seçim/hover çerçevesi (kartın üstüne bindirilir).</summary>
        public static Image Frame(Transform parent, string name, Color color, float inset = 2f)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            Stretch(rect);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
            var image = obj.GetComponent<Image>();
            image.sprite = FrameSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// Boş slot için kesikli altın çerçeve: verilen kart ölçüsünde üretilir
        /// (gerilmiş çizgi değil, sabit dash deseni). Aynı ölçü için önbelleklenir.
        /// </summary>
        public static Image DashedFrame(Transform parent, string name, float width, float height,
            Color color, float thickness = 2f, float dash = 10f, float gap = 7f)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            Stretch(rect);
            var image = obj.GetComponent<Image>();
            image.sprite = DashedSprite(Mathf.RoundToInt(width), Mathf.RoundToInt(height), thickness, dash, gap);
            image.type = Image.Type.Simple;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // ---- Hover ----

        /// <summary>
        /// Kart hover'ı: hedef 2 px yukarı kalkar, yüzey açılır renge döner,
        /// çerçeve belirginleşir. Dokunma alanı değişmez.
        /// </summary>
        public static UiCardHoverFx AddHover(GameObject root, Graphic tintTarget, Color normalColor,
            Color hoverColor, RectTransform liftTarget, Graphic frame = null, Color? frameColor = null,
            float frameBaseAlpha = 0f)
        {
            if (root == null) return null;
            var fx = root.GetComponent<UiCardHoverFx>();
            if (fx == null) fx = root.AddComponent<UiCardHoverFx>();
            fx.Tint = tintTarget;
            fx.NormalColor = normalColor;
            fx.HoverColor = hoverColor;
            fx.Lift = liftTarget;
            fx.LiftPixels = HoverLiftPixels;
            fx.Frame = frame;
            fx.FrameColor = frameColor ?? new Color(FrameGold.r, FrameGold.g, FrameGold.b, 0.95f);
            fx.FrameBaseAlpha = Mathf.Clamp01(frameBaseAlpha);
            fx.Rebind();
            return fx;
        }

        // ---- Yüzey yardımcıları ----

        public static void ApplyPill(Image image, Color color)
        {
            if (image == null) return;
            image.sprite = PillSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        public static void ApplyCard(Image image, Color color)
        {
            if (image == null) return;
            image.sprite = RoundSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
        }

        public static void AddShadow(Graphic graphic, float alpha = 0.32f, float distanceY = -2f)
        {
            if (graphic == null) return;
            var shadow = graphic.gameObject.GetComponent<Shadow>();
            if (shadow == null) shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, alpha);
            shadow.effectDistance = new Vector2(0f, distanceY);
            shadow.useGraphicAlpha = true;
        }

        // ---- Sprite üretimi ----

        private const int SpriteSize = 40;
        private const float PillRadius = 11f;
        private static Sprite _pillSprite;
        private static Sprite _roundSprite;
        private static Sprite _discSprite;
        private static Sprite _frameSprite;
        private static readonly Dictionary<GameIcon, Sprite> IconCache = new Dictionary<GameIcon, Sprite>();
        private static readonly Dictionary<long, Sprite> DashCache = new Dictionary<long, Sprite>();

        /// <summary>Çip/kapsül için küçük yarıçaplı 9-slice kapsül sprite'ı.</summary>
        public static Sprite PillSprite()
        {
            if (_pillSprite != null) return _pillSprite;
            _pillSprite = BuildRounded(PillRadius, SpriteSize, SpriteSize, "ui_g_pill");
            return _pillSprite;
        }

        /// <summary>Kart yüzeyi için 9-slice yuvarlatılmış sprite (16 px köşe).</summary>
        public static Sprite RoundSprite()
        {
            if (_roundSprite != null) return _roundSprite;
            _roundSprite = BuildRounded(16f, 48, 48, "ui_g_card_round");
            return _roundSprite;
        }

        /// <summary>Yuvarlak madalyon zemini.</summary>
        public static Sprite DiscSprite()
        {
            if (_discSprite != null) return _discSprite;
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = ((x + 0.5f) / size) * 2f - 1f;
                    float ny = ((y + 0.5f) / size) * 2f - 1f;
                    float alpha = Mathf.Clamp01((1f - Mathf.Sqrt(nx * nx + ny * ny)) * size * 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            _discSprite = MakeSprite(size, size, pixels, "ui_g_disc", Vector4.zero);
            return _discSprite;
        }

        private static Sprite BuildRounded(float radius, int width, int height, string name)
        {
            var pixels = new Color32[width * height];
            float border = radius + 2f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x - 0.5f, x + 0.5f - (width - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y - 0.5f, y + 0.5f - (height - radius)));
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            return MakeSprite(width, height, pixels, name, new Vector4(border, border, border, border));
        }

        /// <summary>
        /// 64x64 yuvarlatılmış çerçeve (2.5 px çizgi, 14 px köşe); 9-slice 18.
        /// Seçili/hover kart çerçevesi olarak gerilir, çizgi kalınlığı sabit kalır.
        /// </summary>
        public static Sprite FrameSprite()
        {
            if (_frameSprite != null) return _frameSprite;
            const int size = 64;
            const float radius = 14f;
            const float half = size * 0.5f;
            const float thickness = 1.4f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half);
                    float py = Mathf.Abs(y + 0.5f - half);
                    float qx = Mathf.Max(px - (half - radius), 0f);
                    float qy = Mathf.Max(py - (half - radius), 0f);
                    float distance = Mathf.Sqrt(qx * qx + qy * qy) - radius;
                    float alpha = Mathf.Clamp01((thickness - Mathf.Abs(distance)) * 2f + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            _frameSprite = MakeSprite(size, size, pixels, "ui_g_frame", new Vector4(18f, 18f, 18f, 18f));
            return _frameSprite;
        }

        private static Sprite MakeSprite(int width, int height, Color32[] pixels, string name, Vector4 border)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = name;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f),
                100f, 0, SpriteMeshType.FullRect, border);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        /// <summary>Kesikli çerçeve sprite'ı (kart ölçüsünde, dash deseni sabit).</summary>
        public static Sprite DashedSprite(int width, int height, float thickness = 2f,
            float dash = 10f, float gap = 7f)
        {
            if (width <= 0) width = 2;
            if (height <= 0) height = 2;
            long key = ((long)width << 24) ^ ((long)height << 8) ^ (long)(thickness * 10f) * 131
                ^ (long)dash * 17 ^ (long)gap * 7;
            Sprite cached;
            if (DashCache.TryGetValue(key, out cached) && cached != null) return cached;

            const float inset = 4f;
            const float corner = 18f;
            var pixels = new Color32[width * height];
            float half = Mathf.Max(1f, thickness * 0.5f);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    bool on = false;
                    bool onVerticalEdge = Mathf.Abs(px - inset) <= half || Mathf.Abs(px - (width - inset)) <= half;
                    bool onHorizontalEdge = Mathf.Abs(py - inset) <= half || Mathf.Abs(py - (height - inset)) <= half;
                    if (onVerticalEdge)
                    {
                        bool cornerZone = py <= inset + corner || py >= height - inset - corner;
                        on = cornerZone || Mathf.Repeat(py - inset, dash + gap) <= dash;
                    }
                    if (onHorizontalEdge)
                    {
                        bool cornerZone = px <= inset + corner || px >= width - inset - corner;
                        on = on || cornerZone || Mathf.Repeat(px - inset, dash + gap) <= dash;
                    }
                    pixels[y * width + x] = on ? new Color(1f, 1f, 1f, 1f) : new Color32(255, 255, 255, 0);
                }
            }
            Sprite sprite = MakeSprite(width, height, pixels, "ui_g_dashed_frame", Vector4.zero);
            DashCache[key] = sprite;
            return sprite;
        }

        // ---- İkon vektörleri ----

        /// <summary>İkon sprite'ı (beyaz; çağıran Image.color ile boyar).</summary>
        public static Sprite IconSprite(GameIcon icon)
        {
            Sprite cached;
            if (IconCache.TryGetValue(icon, out cached) && cached != null) return cached;
            Sprite sprite = BuildIcon(icon);
            IconCache[icon] = sprite;
            return sprite;
        }

        private static Sprite BuildIcon(GameIcon icon)
        {
            const int size = 64;
            const int samples = 3;
            var pixels = new Color32[size * size];
            float step = 1f / samples;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < samples; sy++)
                    {
                        for (int sx = 0; sx < samples; sx++)
                        {
                            float nx = ((x + (sx + 0.5f) * step) / size) * 2f - 1f;
                            float ny = ((y + (sy + 0.5f) * step) / size) * 2f - 1f;
                            if (InsideIcon(icon, nx, ny)) hits++;
                        }
                    }
                    byte alpha = (byte)(hits * 255 / (samples * samples));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            return MakeSprite(size, size, pixels, "ui_g_icon_" + icon.ToString().ToLowerInvariant(), Vector4.zero);
        }

        private static bool InsideIcon(GameIcon icon, float x, float y)
        {
            switch (icon)
            {
                case GameIcon.Star: return InsideStar(x, y, 0.95f, 0.42f, 8);
                case GameIcon.Sparkle: return InsideStar(x, y, 0.98f, 0.26f, 0f)
                    || InsideStar(x, y, 0.58f, 0.16f, 45f);
                case GameIcon.Heart: return InsideHeart(x, y);
                case GameIcon.Coin:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    if (r > 0.92f) return false;
                    if (r > 0.55f && r < 0.67f) return false;
                    if (Mathf.Abs(x) < 0.075f && Mathf.Abs(y) < 0.34f) return false;
                    return true;
                }
                case GameIcon.Lock: return InsideLock(x, y);
                case GameIcon.Play:
                    return InsidePolygon(x, y, new[]
                    {
                        new Vector2(-0.58f, 0.78f), new Vector2(-0.58f, -0.78f), new Vector2(0.82f, 0f)
                    });
                case GameIcon.Trash: return InsideTrash(x, y);
                case GameIcon.Check: return DistanceToSegment(x, y, -0.68f, 0.04f, -0.14f, -0.5f) <= 0.19f
                    || DistanceToSegment(x, y, -0.14f, -0.5f, 0.76f, 0.56f) <= 0.19f;
                case GameIcon.Chip: return InsideChip(x, y);
                case GameIcon.Shield:
                    return InsidePolygon(x, y, new[]
                    {
                        new Vector2(0f, 0.95f), new Vector2(0.78f, 0.6f), new Vector2(0.64f, -0.35f),
                        new Vector2(0f, -0.95f), new Vector2(-0.64f, -0.35f), new Vector2(-0.78f, 0.6f)
                    });
                case GameIcon.Cocktail: return InsideCocktail(x, y);
                case GameIcon.Table: return InsideTable(x, y);
                case GameIcon.Moon:
                {
                    float r1 = Mathf.Sqrt(x * x + y * y);
                    float dx = x + 0.26f;
                    float dy = y - 0.2f;
                    float r2 = Mathf.Sqrt(dx * dx + dy * dy);
                    return r1 <= 0.9f && r2 > 0.78f;
                }
                case GameIcon.Building: return InsideBuilding(x, y);
                case GameIcon.Bag: return InsideBag(x, y);
                case GameIcon.Gift: return InsideGift(x, y);
                case GameIcon.ArrowUp:
                    return (Mathf.Abs(x) <= 0.2f && y >= -0.85f && y <= 0.32f)
                        || InsidePolygon(x, y, new[]
                        {
                            new Vector2(-0.58f, 0.28f), new Vector2(0.58f, 0.28f), new Vector2(0f, 0.92f)
                        });
                case GameIcon.Exit: return InsideExit(x, y);
                case GameIcon.Tag: return InsideTag(x, y);
                case GameIcon.Crown:
                    return InsidePolygon(x, y, new[]
                    {
                        new Vector2(-0.86f, -0.32f), new Vector2(0.86f, -0.32f), new Vector2(0.86f, 0.26f),
                        new Vector2(0.44f, 0.0f), new Vector2(0f, 0.62f), new Vector2(-0.44f, 0f),
                        new Vector2(-0.86f, 0.26f)
                    }) || (Mathf.Abs(x) <= 0.88f && y >= -0.6f && y <= -0.4f);
                default: return false;
            }
        }

        private static bool InsideStar(float x, float y, float outer, float inner, float rotationDegrees)
        {
            var points = new Vector2[10];
            float rotation = (rotationDegrees + 90f) * Mathf.Deg2Rad;
            for (int i = 0; i < 10; i++)
            {
                float radius = (i % 2 == 0) ? outer : inner;
                float angle = rotation + i * Mathf.PI / 5f;
                points[i] = new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius);
            }
            return InsidePolygon(x, y, points);
        }

        private static bool InsideHeart(float x, float y)
        {
            float sx = x / 0.95f;
            float sy = y / 0.95f - 0.02f;
            float a = sx * sx + sy * sy - 1f;
            return a * a * a - sx * sx * sy * sy * sy <= 0f;
        }

        private static bool InsideLock(float x, float y)
        {
            bool body = x >= -0.68f && x <= 0.68f && y >= -0.86f && y <= 0.12f;
            if (body)
            {
                // Anahtar deliği.
                float r = Mathf.Sqrt(x * x + (y + 0.28f) * (y + 0.28f));
                if (r <= 0.14f) return false;
                if (Mathf.Abs(x) <= 0.07f && y >= -0.62f && y <= -0.28f) return false;
                return true;
            }
            float d = Mathf.Sqrt(x * x + (y - 0.12f) * (y - 0.12f));
            return y >= 0.12f && d >= 0.34f && d <= 0.5f;
        }

        private static bool InsideTrash(float x, float y)
        {
            if (y >= 0.5f && y <= 0.68f && Mathf.Abs(x) <= 0.78f) return true;
            if (y > 0.68f && y <= 0.84f && Mathf.Abs(x) <= 0.26f) return true;
            if (y < 0.5f && y >= -0.66f)
            {
                float t = (0.5f - y) / 1.16f;
                float halfWidth = Mathf.Lerp(0.64f, 0.46f, t);
                if (Mathf.Abs(x) > halfWidth) return false;
                if (Mathf.Abs(Mathf.Abs(x) - 0.22f) < 0.07f && y >= -0.5f && y <= 0.28f) return false;
                return true;
            }
            return false;
        }

        private static bool InsideChip(float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (r > 0.94f) return false;
            if (r > 0.5f && r < 0.6f) return false;
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3f + Mathf.PI / 6f;
                float cx = Mathf.Cos(angle);
                float cy = Mathf.Sin(angle);
                float along = x * cx + y * cy;
                float across = -x * cy + y * cx;
                if (along > 0.6f && Mathf.Abs(across) < 0.13f) return false;
            }
            return true;
        }

        private static bool InsideCocktail(float x, float y)
        {
            if (InsidePolygon(x, y, new[]
            {
                new Vector2(-0.82f, 0.68f), new Vector2(0.82f, 0.68f), new Vector2(0f, -0.12f)
            })) return true;
            if (Mathf.Abs(x) <= 0.075f && y <= -0.1f && y >= -0.68f) return true;
            if (Mathf.Abs(y + 0.76f) <= 0.08f && Mathf.Abs(x) <= 0.38f) return true;
            return false;
        }

        private static bool InsideTable(float x, float y)
        {
            float dx = x / 0.72f;
            float dy = y / 0.4f;
            if (dx * dx + dy * dy <= 1f) return true;
            float[][] seats =
            {
                new[] { 0.88f, 0f }, new[] { -0.88f, 0f }, new[] { 0f, 0.8f }, new[] { 0f, -0.8f }
            };
            for (int i = 0; i < seats.Length; i++)
            {
                float sx = x - seats[i][0];
                float sy = y - seats[i][1];
                if (Mathf.Sqrt(sx * sx + sy * sy) <= 0.14f) return true;
            }
            return false;
        }

        private static bool InsideBuilding(float x, float y)
        {
            if (x >= -0.88f && x <= -0.3f && y >= -0.86f && y <= 0.16f)
            {
                return !WindowHole(x, y, -0.72f, -0.52f, -0.46f, -0.28f)
                    && !WindowHole(x, y, -0.72f, -0.14f, -0.46f, 0.1f);
            }
            if (x >= -0.18f && x <= 0.38f && y >= -0.86f && y <= 0.8f)
            {
                return !WindowHole(x, y, -0.06f, -0.6f, 0.26f, -0.34f)
                    && !WindowHole(x, y, -0.06f, -0.18f, 0.26f, 0.08f)
                    && !WindowHole(x, y, -0.06f, 0.3f, 0.26f, 0.56f);
            }
            if (x >= 0.46f && x <= 0.88f && y >= -0.86f && y <= -0.08f)
            {
                return !WindowHole(x, y, 0.58f, -0.66f, 0.78f, -0.42f);
            }
            return false;
        }

        private static bool WindowHole(float x, float y, float x0, float y0, float x1, float y1)
        {
            return x >= x0 && x <= x1 && y >= y0 && y <= y1;
        }

        private static bool InsideBag(float x, float y)
        {
            if (x >= -0.72f && x <= 0.72f && y >= -0.82f && y <= 0.22f)
            {
                if (y >= -0.82f && y <= -0.66f && Mathf.Abs(x) > 0.5f) return false;
                return true;
            }
            float d = Mathf.Sqrt(x * x + (y - 0.22f) * (y - 0.22f));
            return y >= 0.22f && d >= 0.3f && d <= 0.44f;
        }

        private static bool InsideGift(float x, float y)
        {
            if (x >= -0.82f && x <= 0.82f && y >= -0.86f && y <= 0.3f)
            {
                if (Mathf.Abs(x) <= 0.11f) return false;
                return true;
            }
            if (y > 0.3f && y <= 0.44f && Mathf.Abs(x) <= 0.82f) return true;
            float l = Mathf.Sqrt((x + 0.17f) * (x + 0.17f) + (y - 0.5f) * (y - 0.5f));
            float r = Mathf.Sqrt((x - 0.17f) * (x - 0.17f) + (y - 0.5f) * (y - 0.5f));
            return l <= 0.24f || r <= 0.24f;
        }

        private static bool InsideExit(float x, float y)
        {
            bool frame = (x >= -0.9f && x <= -0.34f && y >= -0.86f && y <= 0.86f)
                && !(x >= -0.74f && x <= -0.42f && y >= -0.62f && y <= 0.62f);
            if (frame) return true;
            if (Mathf.Abs(y) <= 0.1f && x >= -0.2f && x <= 0.56f) return true;
            return InsidePolygon(x, y, new[]
            {
                new Vector2(0.42f, -0.4f), new Vector2(0.42f, 0.4f), new Vector2(0.92f, 0f)
            });
        }

        private static bool InsideTag(float x, float y)
        {
            float u = (x + y) * 0.7071f;
            float v = (y - x) * 0.7071f;
            if (Mathf.Abs(u) > 0.78f || Mathf.Abs(v) > 0.62f) return false;
            if (u > 0.3f)
            {
                float d = Mathf.Sqrt((u - 0.42f) * (u - 0.42f) + v * v);
                if (d <= 0.13f) return false;
            }
            return true;
        }

        private static bool InsidePolygon(float x, float y, Vector2[] points)
        {
            bool inside = false;
            int count = points.Length;
            for (int i = 0, j = count - 1; i < count; j = i++)
            {
                if ((points[i].y > y) != (points[j].y > y))
                {
                    float denom = points[j].y - points[i].y;
                    if (Mathf.Abs(denom) < 0.00001f) continue;
                    float crossX = (points[j].x - points[i].x) * (y - points[i].y) / denom + points[i].x;
                    if (x < crossX) inside = !inside;
                }
            }
            return inside;
        }

        private static float DistanceToSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float vx = bx - ax;
            float vy = by - ay;
            float lengthSquared = vx * vx + vy * vy;
            float t = lengthSquared <= 0.00001f ? 0f : ((px - ax) * vx + (py - ay) * vy) / lengthSquared;
            t = Mathf.Clamp01(t);
            float dx = px - (ax + vx * t);
            float dy = py - (ay + vy * t);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>
    /// Kart hover/pop geri bildirimi: hedef 2 px yukarı kalkar, yüzey açılır
    /// renge döner, altın çerçeve görünür olur. Düzen ölçüsünü değiştirmez.
    /// </summary>
    public class UiCardHoverFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Graphic Tint;
        public Color NormalColor = Color.white;
        public Color HoverColor = Color.white;
        public RectTransform Lift;
        public float LiftPixels = UiGameCards.HoverLiftPixels;
        public Graphic Frame;
        public Color FrameColor = Color.white;
        public float FrameBaseAlpha;

        private Vector2 _basePosition;
        private float _current;
        private float _target;
        private bool _captured;

        private void Awake()
        {
            Capture();
            Apply(0f);
        }

        private void OnDisable()
        {
            _current = 0f;
            _target = 0f;
            if (_captured && Lift != null) Lift.anchoredPosition = _basePosition;
            Apply(0f);
        }

        private void Capture()
        {
            if (_captured) return;
            if (Lift == null) Lift = transform as RectTransform;
            if (Lift != null) _basePosition = Lift.anchoredPosition;
            _captured = true;
        }

        /// <summary>Hedef grafikler atandıktan sonra taban konumu yeniden okur.</summary>
        public void Rebind()
        {
            _captured = false;
            _current = 0f;
            _target = 0f;
            Capture();
            Apply(0f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            // Taban konumu hover anında okunur: kartlar LayoutGroup içinde
            // oluşturulduktan sonra yerleştirildiği için kurulum anındaki
            // anchoredPosition henüz doğru değildir.
            if (_current <= 0.01f && Lift != null) _basePosition = Lift.anchoredPosition;
            _target = 1f;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _target = 0f;
        }

        private void Update()
        {
            if (Mathf.Approximately(_current, _target)) return;
            float dt = Time.unscaledDeltaTime;
            _current = Mathf.MoveTowards(_current, _target, dt * 8f);
            Apply(_current);
        }

        private void Apply(float t)
        {
            if (!_captured) Capture();
            if (Tint != null) Tint.color = Color.Lerp(NormalColor, HoverColor, t);
            if (Lift != null) Lift.anchoredPosition = _basePosition + new Vector2(0f, LiftPixels * t);
            if (Frame != null)
            {
                Color color = FrameColor;
                color.a *= Mathf.Clamp01(Mathf.Max(t, FrameBaseAlpha));
                Frame.color = color;
            }
        }
    }
}
