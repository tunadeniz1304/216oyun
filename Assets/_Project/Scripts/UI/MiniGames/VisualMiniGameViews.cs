using System;
using System.Collections.Generic;
using System.Globalization;
using HouseEdge.Core.Contracts;
using HouseEdge.MiniGames;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace HouseEdge.UI
{
    /// <summary>
    /// Mini oyun modalinin (lacivert + altın) ortak görsel dili: renkler,
    /// sekme/aksiyon butonu üreticileri. Renkler RP-2 UiTheme tek kaynağından
    /// bağlanır (değerler bire bir aynı).
    /// </summary>
    public static class MiniGameUiStyle
    {
        public static readonly Color Navy = UiTheme.Navy800;
        public static readonly Color Header = UiTheme.Navy900;
        public static readonly Color Row = UiTheme.Navy700;
        public static readonly Color RowHover = UiTheme.Navy600;
        public static readonly Color Text = UiTheme.Light100;
        public static readonly Color Muted = UiTheme.Light400;
        public static readonly Color Gold = UiTheme.Gold400;
        public static readonly Color GoldBorder = UiTheme.GoldBorder;
        public static readonly Color GoldDeep = UiTheme.Gold500;
        public static readonly Color Success = UiTheme.Green500;
        public static readonly Color SuccessText = UiTheme.ModalSuccess;
        public static readonly Color Danger = UiTheme.Red600;
        public static readonly Color DangerText = UiTheme.ModalDanger;
        public static readonly Color Felt = UiTheme.Felt700;
        public static readonly Color FeltDark = new Color32(0x1C, 0x4E, 0x33, 0xFF);
        public static readonly Color Wood = UiTheme.Wood600;
        public static readonly Color WoodDark = new Color32(0x5A, 0x3E, 0x2A, 0xFF);
        public static readonly Color Ink = UiTheme.Ink900;
        public static readonly Color Cream = UiTheme.Cream100;
        public static readonly Color RedPocket = UiTheme.Red600;
        public static readonly Color GreenPocket = UiTheme.Green700;
        public static readonly Color BlackPocket = new Color32(0x22, 0x28, 0x31, 0xFF);
        public static readonly Color FeltText = UiTheme.Amber300;
        public static readonly Color OnFelt = UiTheme.Light100;

        // --- Sekme renkleri (seçili = altın zemin + koyu mürekkep; pasif okunur) ---

        public static Color TabBackground(bool selected, bool interactable)
        {
            if (selected && interactable) return Gold;
            if (selected) return RowHover;
            if (interactable) return Row;
            return Navy;
        }

        public static Color TabForeground(bool selected, bool interactable)
        {
            if (selected && interactable) return Ink;
            if (selected) return Text;
            if (interactable) return Text;
            return Muted;
        }

        public static Color TabBorder(bool selected, bool interactable)
        {
            if (selected && interactable) return UiTheme.Amber300;
            if (selected) return GoldBorder;
            if (interactable) return new Color(GoldBorder.r, GoldBorder.g, GoldBorder.b, 0.75f);
            return new Color(UiTheme.Navy600.r, UiTheme.Navy600.g, UiTheme.Navy600.b, 0.9f);
        }

        public static void StyleTab(Button button, bool selected)
        {
            if (button == null) return;
            bool interactable = button.interactable;
            var image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = TabBackground(selected, interactable);
                image.sprite = null;
            }
            var outline = button.GetComponent<Outline>();
            if (outline != null)
            {
                outline.effectColor = TabBorder(selected, interactable);
                outline.effectDistance = selected ? new Vector2(2f, -2f) : new Vector2(1f, -1f);
                outline.useGraphicAlpha = true;
            }
            // Buton ColorTint pasif rengiyle seçili altını kirletmesin.
            ColorBlock colors = button.colors;
            colors.disabledColor = Color.white;
            button.colors = colors;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null)
            {
                label.color = TabForeground(selected, interactable);
                label.fontStyle = FontStyles.Bold;
            }
        }

        // --- Rulet hücre/geçmiş renkleri (beyaz placeholder yok) ---

        /// <summary>FIX-15: seçili hücre opak altın kapsül; içindeki koyu etiket (RED/BLACK/EVEN…) okunur.</summary>
        public static Color CellHighlightColor(bool selected)
        {
            return selected ? Gold : new Color(Gold.r, Gold.g, Gold.b, 0f);
        }

        public static Color CellFrameColor(bool selected)
        {
            return selected ? UiTheme.Amber300 : new Color(Gold.r, Gold.g, Gold.b, 0f);
        }

        /// <summary>Seçili bahis etiketi rengi: altın üzerinde koyu mürekkep (≥4.5:1).</summary>
        public static Color CellLabelColor { get { return UiTheme.Ink900; } }

        public static Color HistoryRowColor { get { return UiTheme.Navy700; } }
        public static Color HistoryEmptyChipColor { get { return UiTheme.Navy600; } }
        public static Color HistoryEmptyTextColor { get { return UiTheme.Light400; } }

        public static Color PocketTextColor(string pocketLabel)
        {
            string token = MiniGameVisualPlanner.RoulettePocketColorLabel(pocketLabel);
            if (token == "red") return DangerText;
            if (token == "green") return SuccessText;
            return Text;
        }

        public static Button CreateSolidButton(Transform parent, string name, string label, Color background,
            Color foreground, float x, float y, float width, float height, float fontSize, Action onClick,
            Sprite surfaceSprite = null, MiniGameIconKind icon = MiniGameIconKind.None)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            obj.transform.SetParent(parent, false);
            PlaceFixed(obj, x, y, width, height);
            var image = obj.GetComponent<Image>();
            if (surfaceSprite != null)
            {
                // FIX-21 / VP10-16: 9-slice kapsül (ui_pill_bg_a) + renk tonu; düz bar değil.
                image.sprite = surfaceSprite;
                image.type = Image.Type.Sliced;
                image.color = background;
            }
            else
            {
                image.color = background;
            }
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = surfaceSprite != null ? new Vector2(2f, -2f) : new Vector2(1.5f, -1.5f);
            outline.effectColor = new Color(GoldBorder.r, GoldBorder.g, GoldBorder.b,
                surfaceSprite != null ? 0.9f : 0.65f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f),
                pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            obj.AddComponent<Theme.UiButtonHover>();
            TextMeshProUGUI text = CreateText(obj.transform, "Label", label, fontSize, foreground);
            text.fontStyle = FontStyles.Bold;
            Stretch(text.rectTransform, 8f, 2f);
            text.alignment = TextAlignmentOptions.Center;
            text.verticalAlignment = VerticalAlignmentOptions.Middle;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = Mathf.Min(18f, fontSize);
            // UI-G4: eylem kapsüllerinde ikon (yalnız görsel) + basınca küçük pop.
            if (icon != MiniGameIconKind.None)
            {
                const float iconSize = 22f;
                CreateImage(obj.transform, "ActionIcon", MiniGameJuiceSprites.Icon(icon), foreground,
                    14f, (height - iconSize) * 0.5f, iconSize, iconSize, true);
                text.rectTransform.offsetMin = new Vector2(42f, 2f);
                text.rectTransform.offsetMax = new Vector2(-12f, -2f);
            }
            UiPressPop.Attach(button);
            if (onClick != null)
            {
                button.onClick.AddListener(delegate { onClick(); });
            }
            return button;
        }

        public static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Color color)
        {
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(parent, false);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = Mathf.Min(18f, size);
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            UiFontRegistry.ApplyBody(tmp);
            return tmp;
        }

        public static void PlaceFixed(GameObject obj, float x, float y, float width, float height)
        {
            if (obj == null) return;
            var rect = obj.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        public static void PlaceCentered(GameObject obj, float left, float top, float width, float height)
        {
            if (obj == null) return;
            var rect = obj.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(left + width * 0.5f, -(top + height * 0.5f));
            rect.sizeDelta = new Vector2(width, height);
        }

        public static void Stretch(RectTransform rect, float horizontal, float vertical)
        {
            if (rect == null) return;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(horizontal, vertical);
            rect.offsetMax = new Vector2(-horizontal, -vertical);
        }

        public static Image CreateImage(Transform parent, string name, Sprite sprite, Color color,
            float x, float y, float width, float height, bool preserveAspect = false)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            PlaceFixed(obj, x, y, width, height);
            return image;
        }

        public static Image CreatePanel(Transform parent, string name, Color background, Color border,
            float x, float y, float width, float height, float borderAlpha = 0.55f)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            image.color = background;
            image.raycastTarget = false;
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(border.r, border.g, border.b, borderAlpha);
            PlaceFixed(obj, x, y, width, height);
            return image;
        }

        /// <summary>
        /// UI-G4: kumar masası çuhasına ince altın iç çizgi + köşe elması süsü
        /// ("gerçek masa" hissi). Çuha yerel koordinatlarında çizilir.
        /// </summary>
        public static void AddFeltInlay(Transform felt, Color gold, float alpha = 0.34f)
        {
            if (felt == null) return;
            const float inset = 14f;
            float w = MiniGameVisualLayout.FeltWidth;
            float h = MiniGameVisualLayout.FeltHeight;
            Color line = new Color(gold.r, gold.g, gold.b, alpha);
            CreateImage(felt, "FeltInlayTop", null, line, inset, inset, w - inset * 2f, 2f);
            CreateImage(felt, "FeltInlayBottom", null, line, inset, h - inset - 2f, w - inset * 2f, 2f);
            CreateImage(felt, "FeltInlayLeft", null, line, inset, inset, 2f, h - inset * 2f);
            CreateImage(felt, "FeltInlayRight", null, line, w - inset - 2f, inset, 2f, h - inset * 2f);
            Sprite diamond = MiniGameJuiceSprites.Icon(MiniGameIconKind.Diamond);
            if (diamond == null) return;
            float[] xs = { inset - 5f, w - inset - 5f };
            float[] ys = { inset - 5f, h - inset - 5f };
            for (int i = 0; i < xs.Length; i++)
            {
                for (int j = 0; j < ys.Length; j++)
                {
                    CreateImage(felt, "FeltCorner" + i + j, diamond,
                        new Color(gold.r, gold.g, gold.b, alpha + 0.22f), xs[i], ys[j], 20f, 20f, true);
                }
            }
        }
    }

    public enum MiniGameVisualLayerKind
    {
        Background = 0,
        Surface = 1,
        Content = 2
    }

    /// <summary>Görsel masa içindeki tek bir katmanın (ad, ebeveyn, sıra türü, dikdörtgen) saf tanımı.</summary>
    public struct MiniGameVisualLayerSpec
    {
        public string Name;
        public string Parent;
        public MiniGameVisualLayerKind Kind;
        public UiLayoutRect Rect;
        public bool InitiallyActive;

        public MiniGameVisualLayerSpec(string name, string parent, MiniGameVisualLayerKind kind, UiLayoutRect rect,
            bool initiallyActive = true)
        {
            Name = name;
            Parent = parent;
            Kind = kind;
            Rect = rect;
            InitiallyActive = initiallyActive;
        }
    }

    /// <summary>
    /// FIX-6 (BUG-R8-02): Mini oyun görsel masalarının tek yerleşim kaynağı.
    /// Hem VisualMiniGameViews çalışma anı hem EditMode görsel içerik testleri
    /// aynı dikdörtgenleri kullanır. Tüm dikdörtgenler 1300x442 VisualTableRoot
    /// alanına (ya da ebeveynine) göre sol-üst orijinlidir; zemin katmanı
    /// (TableFrame/Backdrop) daima ilk, çuha (Felt) ve içerik onun üstündedir.
    /// </summary>
    public static class MiniGameVisualLayout
    {
        public const float TableWidth = 1300f;
        public const float TableHeight = 442f;
        public const float FeltInset = 10f;
        public const float FeltWidth = TableWidth - FeltInset * 2f;
        public const float FeltHeight = TableHeight - FeltInset * 2f;

        public static readonly UiLayoutRect FrameRect = new UiLayoutRect(0f, 0f, TableWidth, TableHeight);
        public static readonly UiLayoutRect FeltRect = new UiLayoutRect(FeltInset, FeltInset, FeltWidth, FeltHeight);

        // Hi-Lo (ebeveyn: HiLoFelt / 1280x422)
        public static readonly UiLayoutRect HiLoCurrentCardLabel = new UiLayoutRect(36f, 140f, 124f, 54f);
        public static readonly UiLayoutRect HiLoCardBack = new UiLayoutRect(170f, 71f, 164f, 226f);
        public static readonly UiLayoutRect HiLoCard = new UiLayoutRect(150f, 64f, 164f, 226f);
        public static readonly UiLayoutRect HiLoPot = new UiLayoutRect(460f, 58f, 280f, 54f);
        // UI-G4: altın çarpan çipi + kazanan kart altın parlaması.
        public static readonly UiLayoutRect HiLoMultiplierChip = new UiLayoutRect(746f, 58f, 104f, 54f);
        public static readonly UiLayoutRect HiLoWinGlow = new UiLayoutRect(136f, 50f, 192f, 254f);
        public static readonly UiLayoutRect HiLoInfo = new UiLayoutRect(440f, 130f, 400f, 84f);
        public static readonly UiLayoutRect HiLoRules = new UiLayoutRect(860f, 58f, 370f, 230f);
        // V16: "double" yerine mevcut çarpan formülü — doğru çağrı potu kart olasılığının
        // ödediği oranla çarpar; altın rozet biriken güncel çarpanı gösterir.
        public const string HiLoRulesText =
            "Guess if the next card is\nHIGHER or LOWER.\n\nCorrect calls multiply the pot\nby the next-card odds.\nWrong call loses the hand.";
        public static readonly UiLayoutRect HiLoDivider = new UiLayoutRect(40f, 290f, 1220f, 2f);
        public static readonly UiLayoutRect HiLoPrevLabel = new UiLayoutRect(400f, 294f, 500f, 22f);
        public const int HiLoHistoryCount = 5;
        // FIX-21 / VP10-16: önceki kartlar 72x100 (okunur face/pip, çuhaya sığar).
        public const float HiLoMiniCardWidth = 72f;
        public const float HiLoMiniCardHeight = 100f;
        public const float HiLoMiniCardGap = 12f;
        public const float HiLoMiniCardTop = 318f;

        public static UiLayoutRect RelativeTo(UiLayoutRect childAbs, UiLayoutRect parentAbs)
        {
            return new UiLayoutRect(childAbs.X - parentAbs.X, childAbs.Y - parentAbs.Y, childAbs.Width, childAbs.Height);
        }

        public static UiLayoutRect HiLoPrevCard(int index)
        {
            float total = HiLoHistoryCount * HiLoMiniCardWidth + (HiLoHistoryCount - 1) * HiLoMiniCardGap;
            float startX = (FeltWidth - total) * 0.5f;
            return new UiLayoutRect(startX + index * (HiLoMiniCardWidth + HiLoMiniCardGap),
                HiLoMiniCardTop, HiLoMiniCardWidth, HiLoMiniCardHeight);
        }

        // Rulet (ebeveyn: RouletteFelt / 1280x422)
        public static readonly UiLayoutRect RouletteWheel = new UiLayoutRect(43f, 22f, 322f, 322f);
        public static readonly UiLayoutRect RouletteGrid = new UiLayoutRect(392f, 10f, 720f, 384f);
        public static readonly UiLayoutRect RouletteInfo = new UiLayoutRect(392f, 396f, 720f, 24f);
        public static readonly UiLayoutRect LastNumbersPanel = new UiLayoutRect(1120f, 10f, 150f, 410f);
        // LastNumbersPanel çocukları (tablo koordinatı = panel X/Y + panel içi konum).
        public static readonly UiLayoutRect LastNumbersTitle = new UiLayoutRect(1124f, 22f, 142f, 26f);
        public static readonly UiLayoutRect LastNumbersEmpty = new UiLayoutRect(1130f, 190f, 130f, 60f);

        public static UiLayoutRect RouletteStat(int index)
        {
            return new UiLayoutRect(40f + index * 118f, 352f, 108f, 68f);
        }

        public static UiLayoutRect RouletteHistoryRow(int index)
        {
            return new UiLayoutRect(LastNumbersPanel.X + 10f, LastNumbersPanel.Y + 48f + index * 52f,
                130f, 44f);
        }

        // FIX-15: seçili bahis hücresinin etiketi (RED/BLACK/EVEN/2:1...) 18 px koyu metin.
        public const float RouletteCellLabelFontSize = 18f;

        // Slot (ebeveyn: SlotVisualRoot / 1300x442)
        public static readonly UiLayoutRect SlotBackdrop = new UiLayoutRect(0f, 0f, TableWidth, TableHeight);
        public static readonly UiLayoutRect SlotPaytable = new UiLayoutRect(20f, 10f, 290f, 422f);
        public static readonly UiLayoutRect SlotCabinet = new UiLayoutRect(456f, 10f, 388f, 420f);
        public static readonly UiLayoutRect SlotInfo = new UiLayoutRect(880f, 10f, 400f, 422f);
        // UI-G4: kabin "makine" gibi okunsun diye cam penceresi, altın kazanç çizgisi,
        // üst tabela ve alt bilgi şeridi. Hepsi kabin dikdörtgeni içinde.
        public static readonly UiLayoutRect SlotMarquee = new UiLayoutRect(478f, 30f, 344f, 66f);
        // P11A slot kabini (1200x1300): makara pencereleri x=%22/%46.2/%70.5, y≈%42.
        public static readonly UiLayoutRect SlotReelWindow = new UiLayoutRect(486f, 136f, 296f, 101f);
        public static readonly UiLayoutRect SlotWinGlow = new UiLayoutRect(470f, 108f, 360f, 156f);
        public static readonly UiLayoutRect SlotPayline = new UiLayoutRect(488f, 185f, 292f, 3f);
        public static readonly UiLayoutRect SlotFooter = new UiLayoutRect(478f, 336f, 344f, 84f);
        // SlotInfo kartı çocukları (tablo koordinatı = SlotInfo.X/Y + kart içi konum).
        public static readonly UiLayoutRect SlotWinRow = new UiLayoutRect(896f, 98f, 368f, 60f);
        public static readonly UiLayoutRect SlotBetRow = new UiLayoutRect(896f, 172f, 368f, 60f);
        public static readonly UiLayoutRect SlotInfoText = new UiLayoutRect(900f, 264f, 360f, 100f);
        public static readonly UiLayoutRect SlotFootnote = new UiLayoutRect(892f, 390f, 376f, 26f);
        public const float SlotReelSize = 92f;
        public const float SlotReelCenterYFraction = 0.42f;
        // P11A kabin pencere merkezleri (kabin dikdörtgenine oranla).
        public static readonly float[] SlotReelCenterXFractions = { 0.22f, 0.462f, 0.705f };

        public static UiLayoutRect SlotReel(int index)
        {
            int i = index <= 0 ? 0 : (index == 1 ? 1 : 2);
            float fracX = SlotReelCenterXFractions[i];
            float centerX = SlotCabinet.X + SlotCabinet.Width * fracX;
            float centerY = SlotCabinet.Y + SlotCabinet.Height * SlotReelCenterYFraction;
            return new UiLayoutRect(centerX - SlotReelSize * 0.5f, centerY - SlotReelSize * 0.5f,
                SlotReelSize, SlotReelSize);
        }

        // Blackjack (ebeveyn: BjFelt / 1280x422)
        // FIX-15: kartlar 100x138 (ekranda ~98x138 px ≥ 96x134), aralık 14 px;
        // Dealer/You etiketleri 26 px kalın ve kart satırlarından ayrı.
        public static readonly UiLayoutRect BlackjackDealerLabel = new UiLayoutRect(42f, 12f, 320f, 36f);
        public static readonly UiLayoutRect BlackjackPlayerLabel = new UiLayoutRect(42f, 198f, 320f, 36f);
        public static readonly UiLayoutRect BlackjackRule = new UiLayoutRect(280f, 388f, 720f, 26f);
        // UI-G4: toplam kapsülleri + "BLACKJACK PAYS 3:2" masa tabelası.
        public static readonly UiLayoutRect BlackjackDealerCapsule = new UiLayoutRect(34f, 10f, 336f, 42f);
        public static readonly UiLayoutRect BlackjackPlayerCapsule = new UiLayoutRect(34f, 196f, 336f, 42f);
        public static readonly UiLayoutRect BlackjackRulePlaque = new UiLayoutRect(330f, 380f, 620f, 40f);
        public const float BlackjackCardWidth = 100f;
        public const float BlackjackCardHeight = 138f;
        public const float BlackjackCardGap = 14f;
        public const float BlackjackDealerRowTop = 54f;
        public const float BlackjackPlayerRowTop = 240f;
        public const float BlackjackLabelFontSize = 26f;

        public static UiLayoutRect BlackjackRow(int count, float top)
        {
            count = Mathf.Max(1, count);
            float total = count * BlackjackCardWidth + (count - 1) * BlackjackCardGap;
            float startX = (FeltWidth - total) * 0.5f;
            return new UiLayoutRect(startX, top, total, BlackjackCardHeight);
        }

        /// <summary>Bir türün görsel masa katmanları; ilk öğe daima zemin, sonrakiler üstteki içeriktir.</summary>
        public static List<MiniGameVisualLayerSpec> ContentSpecs(GameKind kind)
        {
            var list = new List<MiniGameVisualLayerSpec>();
            switch (kind)
            {
                case GameKind.Roulette:
                    list.Add(new MiniGameVisualLayerSpec("RouletteTableFrame", "RouletteVisualRoot", MiniGameVisualLayerKind.Background, FrameRect));
                    list.Add(new MiniGameVisualLayerSpec("RouletteFelt", "RouletteTableFrame", MiniGameVisualLayerKind.Surface, FeltRect));
                    list.Add(new MiniGameVisualLayerSpec("WheelRoot", "RouletteFelt", MiniGameVisualLayerKind.Content, RouletteWheel));
                    list.Add(new MiniGameVisualLayerSpec("RouletteStat0", "RouletteFelt", MiniGameVisualLayerKind.Content, RouletteStat(0)));
                    list.Add(new MiniGameVisualLayerSpec("RouletteStat1", "RouletteFelt", MiniGameVisualLayerKind.Content, RouletteStat(1)));
                    list.Add(new MiniGameVisualLayerSpec("RouletteStat2", "RouletteFelt", MiniGameVisualLayerKind.Content, RouletteStat(2)));
                    list.Add(new MiniGameVisualLayerSpec("RouletteGrid", "RouletteFelt", MiniGameVisualLayerKind.Content, RouletteGrid));
                    list.Add(new MiniGameVisualLayerSpec("RouletteInfoText", "RouletteFelt", MiniGameVisualLayerKind.Content, RouletteInfo));
                    list.Add(new MiniGameVisualLayerSpec("LastNumbersPanel", "RouletteFelt", MiniGameVisualLayerKind.Content, LastNumbersPanel));
                    break;
                case GameKind.Slot:
                    list.Add(new MiniGameVisualLayerSpec("SlotBackdrop", "SlotVisualRoot", MiniGameVisualLayerKind.Background, SlotBackdrop));
                    list.Add(new MiniGameVisualLayerSpec("PaytableCard", "SlotVisualRoot", MiniGameVisualLayerKind.Content, SlotPaytable));
                    list.Add(new MiniGameVisualLayerSpec("SlotCabinet", "SlotVisualRoot", MiniGameVisualLayerKind.Content, SlotCabinet));
                    list.Add(new MiniGameVisualLayerSpec("SlotMarquee", "SlotVisualRoot", MiniGameVisualLayerKind.Content, SlotMarquee));
                    list.Add(new MiniGameVisualLayerSpec("SlotReelWindow", "SlotVisualRoot", MiniGameVisualLayerKind.Content, SlotReelWindow));
                    list.Add(new MiniGameVisualLayerSpec("Reel0", "SlotVisualRoot", MiniGameVisualLayerKind.Content, SlotReel(0)));
                    list.Add(new MiniGameVisualLayerSpec("Reel1", "SlotVisualRoot", MiniGameVisualLayerKind.Content, SlotReel(1)));
                    list.Add(new MiniGameVisualLayerSpec("Reel2", "SlotVisualRoot", MiniGameVisualLayerKind.Content, SlotReel(2)));
                    list.Add(new MiniGameVisualLayerSpec("SlotPayline", "SlotVisualRoot", MiniGameVisualLayerKind.Content, SlotPayline));
                    list.Add(new MiniGameVisualLayerSpec("SlotFooter", "SlotVisualRoot", MiniGameVisualLayerKind.Content, SlotFooter));
                    list.Add(new MiniGameVisualLayerSpec("SlotInfoCard", "SlotVisualRoot", MiniGameVisualLayerKind.Content, SlotInfo));
                    break;
                case GameKind.Blackjack:
                    list.Add(new MiniGameVisualLayerSpec("BjTableFrame", "BlackjackVisualRoot", MiniGameVisualLayerKind.Background, FrameRect));
                    list.Add(new MiniGameVisualLayerSpec("BjFelt", "BjTableFrame", MiniGameVisualLayerKind.Surface, FeltRect));
                    list.Add(new MiniGameVisualLayerSpec("DealerHandCapsule", "BjFelt", MiniGameVisualLayerKind.Content, BlackjackDealerCapsule));
                    list.Add(new MiniGameVisualLayerSpec("DealerHandLabel", "BjFelt", MiniGameVisualLayerKind.Content, BlackjackDealerLabel));
                    list.Add(new MiniGameVisualLayerSpec("DealerCardsRoot", "BjFelt", MiniGameVisualLayerKind.Content, FeltRect));
                    list.Add(new MiniGameVisualLayerSpec("PlayerHandCapsule", "BjFelt", MiniGameVisualLayerKind.Content, BlackjackPlayerCapsule));
                    list.Add(new MiniGameVisualLayerSpec("PlayerHandLabel", "BjFelt", MiniGameVisualLayerKind.Content, BlackjackPlayerLabel));
                    list.Add(new MiniGameVisualLayerSpec("PlayerCardsRoot", "BjFelt", MiniGameVisualLayerKind.Content, FeltRect));
                    list.Add(new MiniGameVisualLayerSpec("BjRulePlaque", "BjFelt", MiniGameVisualLayerKind.Content, BlackjackRulePlaque));
                    list.Add(new MiniGameVisualLayerSpec("BjRuleLabel", "BjFelt", MiniGameVisualLayerKind.Content, BlackjackRule));
                    break;
                default:
                    list.Add(new MiniGameVisualLayerSpec("HiLoTableFrame", "HiLoVisualRoot", MiniGameVisualLayerKind.Background, FrameRect));
                    list.Add(new MiniGameVisualLayerSpec("HiLoFelt", "HiLoTableFrame", MiniGameVisualLayerKind.Surface, FeltRect));
                    list.Add(new MiniGameVisualLayerSpec("CurrentCardLabel", "HiLoFelt", MiniGameVisualLayerKind.Content, HiLoCurrentCardLabel));
                    list.Add(new MiniGameVisualLayerSpec("HiLoCardBack", "HiLoFelt", MiniGameVisualLayerKind.Content, HiLoCardBack));
                    list.Add(new MiniGameVisualLayerSpec("HiLoCardImage", "HiLoFelt", MiniGameVisualLayerKind.Content, HiLoCard));
                    list.Add(new MiniGameVisualLayerSpec("HiLoPotCapsule", "HiLoFelt", MiniGameVisualLayerKind.Content, HiLoPot));
                    list.Add(new MiniGameVisualLayerSpec("HiLoMultiplierChip", "HiLoFelt", MiniGameVisualLayerKind.Content, HiLoMultiplierChip));
                    list.Add(new MiniGameVisualLayerSpec("HiLoInfoText", "HiLoFelt", MiniGameVisualLayerKind.Content, HiLoInfo));
                    list.Add(new MiniGameVisualLayerSpec("HiLoRulesCard", "HiLoFelt", MiniGameVisualLayerKind.Content, HiLoRules));
                    list.Add(new MiniGameVisualLayerSpec("HiLoDivider", "HiLoFelt", MiniGameVisualLayerKind.Content, HiLoDivider));
                    list.Add(new MiniGameVisualLayerSpec("PreviousCardsLabel", "HiLoFelt", MiniGameVisualLayerKind.Content, HiLoPrevLabel));
                    for (int i = 0; i < HiLoHistoryCount; i++)
                    {
                        list.Add(new MiniGameVisualLayerSpec("PrevCard" + i, "HiLoFelt",
                            MiniGameVisualLayerKind.Content, HiLoPrevCard(i), false));
                    }
                    break;
            }
            return list;
        }
    }

    /// <summary>
    /// Mekân mini oyunlarının görsel masa katmanı (UX-C / P5, H-10, RP-3):
    /// Her tür kendi çerçeveli masasını (ahşap + çuha) doldurur: Hi-Lo kart
    /// masası, rulet çarkı + çuha ızgarası + LAST NUMBERS, slot kabini ve
    /// blackjack çuhası. Kararların saf kısmı MiniGameVisualPlanner'dadır.
    /// Görünürlük ve tür seçimi host'un tek kaynağından (ShowForKind) gelir.
    /// </summary>
    public class VisualMiniGameViews : MonoBehaviour
    {
        public const float TableWidth = MiniGameVisualLayout.TableWidth;
        public const float TableHeight = MiniGameVisualLayout.TableHeight;

        private const int MaxHandSlots = 7;
        private const int MaxHiLoHistory = 5;
        private const int MaxRouletteHistory = MiniGameVisualPlanner.RouletteHistoryLimit;

        [SerializeField] private Sprite rouletteWheelSprite;
        [SerializeField] private Sprite rouletteFeltSprite;
        [SerializeField] private Sprite slotCabinetSprite;
        [SerializeField] private Sprite[] slotSymbolSprites;
        [SerializeField] private Sprite hiLoFeltSprite;
        [SerializeField] private Sprite chipBlankSprite;
        [SerializeField] private Sprite roulettePillSprite;
        // P10 + P11A mini oyun sanat bağlantıları (SceneBuilder doldurur; boşsa eski fallback).
        [SerializeField] private Sprite rouletteHubSprite;
        [SerializeField] private Sprite rouletteBallArtSprite;
        [SerializeField] private Sprite roulettePointerSprite;
        [SerializeField] private Sprite[] slotSymbolAltSprites;
        [SerializeField] private Sprite shellBackgroundSprite;
        [SerializeField] private Sprite marqueeFrameSprite;
        [SerializeField] private Sprite[] emblemSprites;
        [SerializeField] private Sprite[] kindBackdropSprites;
        [SerializeField] private Sprite vfxWinFlashSprite;
        [SerializeField] private Sprite vfxLossFlashSprite;
        [SerializeField] private Sprite[] vfxConfettiSprites;
        [SerializeField] private Sprite[] vfxCoinBurstSprites;
        [SerializeField] private Sprite[] vfxStarSprites;
        [SerializeField] private Sprite[] vfxChipSprites;

        private Image _shellKindBackdrop;
        private Image _titleEmblem;
        private Image _fxWinFlash;
        private JuiceFlash _fxWinFlashComp;
        private Image _fxLossFlash;
        private JuiceFlash _fxLossFlashComp;
        private MiniGameSheetFx _fxConfetti;
        private MiniGameSheetFx _fxCoinBurst;
        private MiniGameSheetFx _fxStar;
        private MiniGameSheetFx _fxChip;
        private IMiniGameSession _fxSession;
        private bool _rouletteMarkerUsesArt;
        private bool _rouletteBallUsesArt;

        private MiniGamePlayerHost _host;
        private Transform _panelRoot;
        private Transform _visualRoot;
        private Transform _betChipsRoot;
        private TextMeshProUGUI _maxBetText;
        private readonly Dictionary<int, Image> _betChipRings = new Dictionary<int, Image>();
        private int _selectedBetChip;

        public GameKind ShownKind { get; private set; }

        /// <summary>Eylem düğmeleri için 9-slice kapsül sprite'ı (ui_pill_bg_a); yoksa null.</summary>
        public Sprite ActionPillSprite { get { return roulettePillSprite; } }

        // Hi-Lo
        private GameObject _hiLoRoot;
        private TextMeshProUGUI _hiLoInfoText;
        private Image _hiLoCardImage;
        private Image _hiLoCardBackImage;
        private Outline _hiLoCardOutline;
        private TextMeshProUGUI _hiLoCardLabel;
        private TextMeshProUGUI _hiLoPotText;
        private TextMeshProUGUI _hiLoMultiplierText;
        private Image _hiLoWinGlow;
        private JuiceFlash _hiLoWinFlash;
        private readonly List<Image> _hiLoHistoryImages = new List<Image>();
        private readonly List<TextMeshProUGUI> _hiLoHistoryLabels = new List<TextMeshProUGUI>();
        private readonly List<GameObject> _hiLoHistorySlots = new List<GameObject>();
        private readonly List<CardState> _hiLoHistory = new List<CardState>();
        private string _hiLoSeenKey = "";
        private HiLoSession _hiLoSessionRef;

        // Blackjack
        private GameObject _blackjackRoot;
        private TextMeshProUGUI _dealerLabel;
        private TextMeshProUGUI _playerLabel;
        private Image _bjWinGlow;
        private JuiceFlash _bjWinFlash;
        private readonly List<CardSlot> _dealerSlots = new List<CardSlot>();
        private readonly List<CardSlot> _playerSlots = new List<CardSlot>();

        // Rulet
        private static Sprite _rouletteRingSprite;
        private static Sprite _rouletteBallSprite;
        private GameObject _rouletteRoot;
        private Image _wheelImage;
        private RectTransform _rouletteMarkerRect;
        private Image _rouletteBallImage;
        private TextMeshProUGUI _rouletteCenterText;
        private TextMeshProUGUI _rouletteInfoText;
        private TextMeshProUGUI _rouletteWinNumText;
        private TextMeshProUGUI _rouletteLastBetText;
        private TextMeshProUGUI _rouletteTotalWinText;
        private TextMeshProUGUI _lastNumbersEmptyText;
        private readonly List<RouletteCellRef> _rouletteCells = new List<RouletteCellRef>();
        private readonly List<RouletteHistoryRow> _rouletteHistoryRows = new List<RouletteHistoryRow>();
        // FIX-15: geçmiş spin oturumları arasında korunur (her spin yeni session yaratır).
        private readonly RouletteHistoryLog _rouletteHistory = new RouletteHistoryLog();
        private RouletteSession _rouletteSessionRef;
        private int _rouletteLastNet = 0;

        // Slot
        private GameObject _slotRoot;
        private readonly List<Image> _reelImages = new List<Image>();
        private readonly List<TextMeshProUGUI> _reelLabels = new List<TextMeshProUGUI>();
        private TextMeshProUGUI _slotInfoText;
        private TextMeshProUGUI _slotWinText;
        private TextMeshProUGUI _slotBetText;
        private Image _slotWinGlow;
        private JuiceFlash _slotWinFlash;
        private IMiniGameSession _juicedSession;

        private bool _ensured;
        private const float PulseDurationSeconds = 0.45f;
        private float _pulseElapsed = PulseDurationSeconds;
        // UI-G4: spin sonrası makara "oturma" popu (kademeli, 0.22 sn).
        private const float ReelLandDuration = 0.22f;
        private const float ReelLandStagger = 0.06f;
        private const float ReelLandIdle = 99f;
        private float _reelLandElapsed = ReelLandIdle;
        private IMiniGameSession _slotLandedSession;

        private class CardSlot
        {
            public GameObject Root;
            public Image Image;
            public Outline Outline;
            public TextMeshProUGUI Label;
            public GameObject Shadow;
        }

        private class RouletteCellRef
        {
            public string Code;
            public Image Highlight;
            public Outline HighlightOutline;
            public Image Chip;
            public GameObject WinFrame;
            public TextMeshProUGUI Label;
            public string LabelText;
        }

        private class RouletteHistoryRow
        {
            public GameObject Root;
            public Image Chip;
            public TextMeshProUGUI Number;
            public TextMeshProUGUI ColorName;
        }

        public void Bind(MiniGamePlayerHost host)
        {
            _host = host;
        }

        /// <summary>Büyük kazançta görsel masa kökünü kısa süre nabızlandırır (H-16).</summary>
        public void PulseResult()
        {
            _pulseElapsed = 0f;
        }

        private void Update()
        {
            if (_visualRoot == null) return;
            UpdateReelLand();
            if (_pulseElapsed >= PulseDurationSeconds)
            {
                if (_visualRoot.localScale != Vector3.one) _visualRoot.localScale = Vector3.one;
                return;
            }
            _pulseElapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_pulseElapsed / PulseDurationSeconds);
            float scale = 1f + 0.05f * Mathf.Sin(t * Mathf.PI);
            _visualRoot.localScale = new Vector3(scale, scale, 1f);
            if (t >= 1f) _visualRoot.localScale = Vector3.one;
        }

        /// <summary>UI-G4: her makara sırayla kısa "oturma" popu yapar (duruş net okunur).</summary>
        private void UpdateReelLand()
        {
            if (_reelLandElapsed >= ReelLandIdle) return;
            _reelLandElapsed += Time.unscaledDeltaTime;
            for (int i = 0; i < _reelImages.Count; i++)
            {
                Image reel = _reelImages[i];
                if (reel == null) continue;
                float local = Mathf.Clamp01((_reelLandElapsed - i * ReelLandStagger) / ReelLandDuration);
                float s = 1f + 0.10f * Mathf.Sin(local * Mathf.PI);
                reel.rectTransform.localScale = new Vector3(s, s, 1f);
            }
            if (_reelLandElapsed < ReelLandDuration + (_reelImages.Count - 1) * ReelLandStagger) return;
            for (int i = 0; i < _reelImages.Count; i++)
            {
                if (_reelImages[i] != null) _reelImages[i].rectTransform.localScale = Vector3.one;
            }
            _reelLandElapsed = ReelLandIdle;
        }

        /// <summary>Paneldeki görsel kökleri bulur veya kurar.</summary>
        public void EnsureElements(Transform panelRoot)
        {
            if (_ensured || panelRoot == null) return;
            _ensured = true;
            _panelRoot = panelRoot;
            if (hiLoFeltSprite != null && hiLoFeltSprite.name.Length == 0) hiLoFeltSprite = null;

            _visualRoot = UiLookup.FindChild(panelRoot, "VisualTableRoot");
            if (_visualRoot == null)
            {
                var visualObj = new GameObject("VisualTableRoot", typeof(RectTransform));
                visualObj.transform.SetParent(panelRoot, false);
                _visualRoot = visualObj.transform;
            }
            MiniGameUiStyle.PlaceFixed(_visualRoot.gameObject,
                MiniGameHostLayout.VisualTable.X, MiniGameHostLayout.VisualTable.Y,
                TableWidth, TableHeight);

            EnsureShellPresentation(panelRoot);
            EnsureHiLoRoot();
            EnsureBlackjackRoot();
            EnsureRouletteRoot();
            EnsureSlotRoot();
            EnsureResultFx();
            EnsureBetChips(panelRoot);
            ShowForKind(GameKind.HiLo);
        }

        public void ShowForKind(GameKind kind)
        {
            ShownKind = kind;
            if (_hiLoRoot != null) _hiLoRoot.SetActive(kind == GameKind.HiLo);
            if (_blackjackRoot != null) _blackjackRoot.SetActive(kind == GameKind.Blackjack);
            if (_rouletteRoot != null) _rouletteRoot.SetActive(kind == GameKind.Roulette);
            if (_slotRoot != null) _slotRoot.SetActive(kind == GameKind.Slot);
            UpdateShellForKind(kind);
        }

        // ---------------------------------------------------------------- casino kabuğu (P10 + P11A)

        private Sprite KindSprite(Sprite[] sprites, int index)
        {
            if (sprites == null || index < 0 || index >= sprites.Length) return null;
            return sprites[index];
        }

        private void EnsureShellPresentation(Transform panelRoot)
        {
            if (panelRoot == null) return;
            Transform hostRoot = panelRoot.parent;
            if (hostRoot == null) return;
            bool hasShell = shellBackgroundSprite != null || marqueeFrameSprite != null
                || (kindBackdropSprites != null && kindBackdropSprites.Length > 0);
            if (hasShell)
            {
                Transform shell = hostRoot.Find("MiniGameShellRoot");
                if (shell == null)
                {
                    var shellObj = new GameObject("MiniGameShellRoot", typeof(RectTransform));
                    shellObj.transform.SetParent(hostRoot, false);
                    MiniGameUiStyle.Stretch(shellObj.GetComponent<RectTransform>(), 0f, 0f);
                    shell = shellObj.transform;
                    int panelIndex = panelRoot.GetSiblingIndex();
                    shell.SetSiblingIndex(Mathf.Max(0, panelIndex));
                }
                Image common = UiLookup.FindImage(shell, "MiniGameShellBackdrop");
                if (common == null && shellBackgroundSprite != null)
                {
                    common = MiniGameUiStyle.CreateImage(shell, "MiniGameShellBackdrop", shellBackgroundSprite,
                        Color.white, 0f, 0f, 0f, 0f, false);
                    var rect = common.rectTransform;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                }
                _shellKindBackdrop = UiLookup.FindImage(shell, "MiniGameKindBackdrop");
                if (_shellKindBackdrop == null)
                {
                    _shellKindBackdrop = MiniGameUiStyle.CreateImage(shell, "MiniGameKindBackdrop", null,
                        Color.white, 0f, 0f, 0f, 0f, false);
                    var rect = _shellKindBackdrop.rectTransform;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                }
                Transform existingFrame = hostRoot.Find("MiniGameMarqueeFrame");
                if (existingFrame == null && marqueeFrameSprite != null)
                {
                    Image frame = MiniGameUiStyle.CreateImage(hostRoot, "MiniGameMarqueeFrame", marqueeFrameSprite,
                        Color.white, 0f, 0f, 0f, 0f, true);
                    var rect = frame.rectTransform;
                    rect.anchorMin = new Vector2(0.5f, 0.5f);
                    rect.anchorMax = new Vector2(0.5f, 0.5f);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.anchoredPosition = Vector2.zero;
                    rect.sizeDelta = new Vector2(1580f, 888f);
                    frame.transform.SetSiblingIndex(panelRoot.GetSiblingIndex());
                }
            }
            _titleEmblem = UiLookup.FindImage(panelRoot, "TitleEmblem");
            if (_titleEmblem == null && emblemSprites != null && emblemSprites.Length > 0)
            {
                _titleEmblem = MiniGameUiStyle.CreateImage(panelRoot, "TitleEmblem", null, Color.white,
                    424f, 30f, 78f, 54f, true);
                _titleEmblem.gameObject.SetActive(false);
            }
        }

        private void UpdateShellForKind(GameKind kind)
        {
            if (_shellKindBackdrop != null)
            {
                Sprite backdrop = KindSprite(kindBackdropSprites, MiniGameVisualPlanner.HostKindIndex(kind));
                _shellKindBackdrop.sprite = backdrop;
                _shellKindBackdrop.enabled = backdrop != null;
            }
            if (_titleEmblem != null)
            {
                Sprite emblem = KindSprite(emblemSprites, MiniGameVisualPlanner.HostKindIndex(kind));
                _titleEmblem.sprite = emblem;
                if (_titleEmblem.gameObject.activeSelf != (emblem != null))
                    _titleEmblem.gameObject.SetActive(emblem != null);
            }
        }

        // ---------------------------------------------------------------- kazanç/kayıp VFX (P11A)

        private void EnsureResultFx()
        {
            if (_visualRoot == null) return;
            bool anyVfx = vfxWinFlashSprite != null || vfxLossFlashSprite != null
                || (vfxConfettiSprites != null && vfxConfettiSprites.Length > 0)
                || (vfxCoinBurstSprites != null && vfxCoinBurstSprites.Length > 0)
                || (vfxStarSprites != null && vfxStarSprites.Length > 0)
                || (vfxChipSprites != null && vfxChipSprites.Length > 0);
            if (!anyVfx) return;
            Transform root = _visualRoot.Find("ResultFxRoot");
            if (root == null)
            {
                var rootObj = new GameObject("ResultFxRoot", typeof(RectTransform));
                rootObj.transform.SetParent(_visualRoot, false);
                root = rootObj.transform;
                MiniGameUiStyle.Stretch(rootObj.GetComponent<RectTransform>(), 0f, 0f);
            }
            _fxWinFlash = CreateFxImage(root, "WinFlash", vfxWinFlashSprite, 435f, 6f, 430f, 430f, out _fxWinFlashComp);
            _fxLossFlash = CreateFxImage(root, "LossFlash", vfxLossFlashSprite, 470f, 41f, 360f, 360f, out _fxLossFlashComp);
            _fxConfetti = CreateSheetFx(root, "ConfettiFx", 460f, 7f, 380f, 428f);
            _fxCoinBurst = CreateSheetFx(root, "CoinBurstFx", 460f, 7f, 380f, 428f);
            _fxStar = CreateSheetFx(root, "StarFx", 500f, 52f, 300f, 338f);
            _fxChip = CreateSheetFx(root, "ChipFx", 460f, 7f, 380f, 428f);
        }

        private Image CreateFxImage(Transform parent, string name, Sprite sprite, float x, float y,
            float width, float height, out JuiceFlash flash)
        {
            flash = null;
            Image image = MiniGameUiStyle.CreateImage(parent, name, sprite, new Color(1f, 1f, 1f, 0.9f),
                x, y, width, height, true);
            if (image == null) return null;
            image.gameObject.SetActive(false);
            if (sprite != null)
            {
                flash = image.gameObject.AddComponent<JuiceFlash>();
            }
            return image;
        }

        private MiniGameSheetFx CreateSheetFx(Transform parent, string name, float x, float y, float width, float height)
        {
            Image image = MiniGameUiStyle.CreateImage(parent, name, null, Color.white, x, y, width, height, true);
            if (image == null) return null;
            image.enabled = false;
            return image.gameObject.AddComponent<MiniGameSheetFx>();
        }

        private static bool HasSprites(Sprite[] sprites)
        {
            return sprites != null && sprites.Length > 0;
        }

        private void ObserveResultFx(IMiniGameSession session)
        {
            if (session == null)
            {
                _fxSession = null;
                return;
            }
            if (session.State != MiniGameSessionState.Resolved || session.Result == null) return;
            if (_fxSession == session) return;
            _fxSession = session;
            int net = session.Result.NetProfit;
            if (net > 0) PlayWinFx();
            else if (net < 0) PlayLossFx();
        }

        private void PlayWinFx()
        {
            if (_fxWinFlash != null)
            {
                _fxWinFlash.gameObject.SetActive(true);
                if (_fxWinFlashComp != null) _fxWinFlashComp.Play(0.38f);
            }
            if (_fxConfetti != null && HasSprites(vfxConfettiSprites)) _fxConfetti.Play(vfxConfettiSprites, 0.62f);
            if (_fxCoinBurst != null && HasSprites(vfxCoinBurstSprites)) _fxCoinBurst.Play(vfxCoinBurstSprites, 0.62f);
            if (_fxStar != null && HasSprites(vfxStarSprites)) _fxStar.Play(vfxStarSprites, 0.5f);
        }

        private void PlayLossFx()
        {
            if (_fxLossFlash != null)
            {
                _fxLossFlash.gameObject.SetActive(true);
                if (_fxLossFlashComp != null) _fxLossFlashComp.Play(0.35f);
            }
            if (_fxChip != null && HasSprites(vfxChipSprites)) _fxChip.Play(vfxChipSprites, 0.6f);
        }

        public void SetMaxBet(int cash)
        {
            if (_maxBetText == null)
            {
                Transform scope = _panelRoot != null ? _panelRoot : transform;
                _maxBetText = UiLookup.FindText(scope, "MaxBetText");
            }
            UiLookup.SetText(_maxBetText, MiniGameVisualPlanner.MaxBetLabel(cash));
        }

        public void RefreshVisuals(IMiniGameSession session)
        {
            if (!_ensured) return;
            if (session == null)
            {
                _juicedSession = null;
                _fxSession = null;
                RefreshBlackjack(null);
                RefreshRoulette(null);
                RefreshSlot(null);
                RefreshHiLo(null);
                return;
            }

            ShowForKind(session.Kind);
            var hiLo = session as HiLoSession;
            if (hiLo != null) { RefreshHiLo(hiLo); ObserveJuice(session); ObserveResultFx(session); return; }
            var blackjack = session as BlackjackSession;
            if (blackjack != null) { RefreshBlackjack(blackjack); ObserveJuice(session); ObserveResultFx(session); return; }
            var roulette = session as RouletteSession;
            if (roulette != null) { RefreshRoulette(roulette); ObserveResultFx(session); return; }
            var slot = session as SlotSession;
            if (slot != null) { RefreshSlot(slot); ObserveJuice(session); ObserveResultFx(session); }
        }

        // ---------------------------------------------------------------- kazanç juice'u (MR-06)

        /// <summary>
        /// UI-G4 / MR-06: kazanç anı paketi — masanın üstünde "+$X" yüzen etiketi,
        /// kart/makara çevresinde kısa altın parlama ve altın parçacıklar aynı anda.
        /// Aynı oturum için yalnız bir kez tetiklenir (tazeleme tekrarı etiket yağdırmaz).
        /// </summary>
        private void ObserveJuice(IMiniGameSession session)
        {
            if (session == null || _juicedSession == session) return;
            if (session.State != MiniGameSessionState.Resolved || session.Result == null) return;
            _juicedSession = session;
            int net = session.Result.NetProfit;
            if (net <= 0) return;
            switch (session.Kind)
            {
                case GameKind.Slot:
                {
                    FloatingCashText.Play(_slotRoot != null ? _slotRoot.transform : _visualRoot, 650f, 258f,
                        MiniGameJuice.WinLabelText(net), MiniGameJuice.GainGold, 42f);
                    if (_slotWinGlow != null)
                    {
                        _slotWinGlow.gameObject.SetActive(true);
                        if (_slotWinFlash != null) _slotWinFlash.Play();
                        CoinBurst.SpawnAt(_slotWinGlow, true, 16);
                    }
                    break;
                }
                case GameKind.HiLo:
                {
                    FloatingCashText.Play(_hiLoRoot != null ? _hiLoRoot.transform : _visualRoot, 232f, 300f,
                        MiniGameJuice.WinLabelText(net), MiniGameJuice.GainGold, 40f);
                    if (_hiLoWinGlow != null)
                    {
                        _hiLoWinGlow.gameObject.SetActive(true);
                        if (_hiLoWinFlash != null) _hiLoWinFlash.Play();
                        CoinBurst.SpawnAt(_hiLoWinGlow, true, 14);
                    }
                    break;
                }
                case GameKind.Blackjack:
                {
                    FloatingCashText.Play(_blackjackRoot != null ? _blackjackRoot.transform : _visualRoot,
                        640f, 236f, MiniGameJuice.WinLabelText(net), MiniGameJuice.GainGold, 42f);
                    if (_bjWinGlow != null)
                    {
                        _bjWinGlow.gameObject.SetActive(true);
                        if (_bjWinFlash != null) _bjWinFlash.Play();
                        CoinBurst.SpawnAt(_bjWinGlow, true, 14);
                    }
                    break;
                }
            }
        }

        // ---------------------------------------------------------------- ortak masa çerçevesi

        private static Transform CreateTableFrame(Transform root, string prefix)
        {
            UiLayoutRect frame = MiniGameVisualLayout.FrameRect;
            UiLayoutRect feltRect = MiniGameVisualLayout.FeltRect;
            Image outer = MiniGameUiStyle.CreatePanel(root, prefix + "TableFrame", MiniGameUiStyle.WoodDark,
                MiniGameUiStyle.GoldBorder, frame.X, frame.Y, frame.Width, frame.Height, 0.95f);
            outer.transform.SetAsFirstSibling();
            Image felt = MiniGameUiStyle.CreatePanel(outer.transform, prefix + "Felt", MiniGameUiStyle.Felt,
                MiniGameUiStyle.GoldBorder, feltRect.X, feltRect.Y, feltRect.Width, feltRect.Height, 0.55f);
            return felt.transform;
        }

        // ---------------------------------------------------------------- Hi-Lo

        private void EnsureHiLoRoot()
        {
            _hiLoRoot = FindOrCreateRoot("HiLoVisualRoot");
            Transform root = _hiLoRoot.transform;
            if (root.Find("HiLoTableFrame") == null)
            {
                Transform table = CreateTableFrame(root, "HiLo");

                UiLayoutRect labelRect = MiniGameVisualLayout.HiLoCurrentCardLabel;
                TextMeshProUGUI currentLabel = MiniGameUiStyle.CreateText(table, "CurrentCardLabel",
                    "CURRENT\nCARD", MiniGameHostLayout.TableCaptionFontSize, MiniGameUiStyle.FeltText);
                currentLabel.alignment = TextAlignmentOptions.Center;
                currentLabel.fontStyle = FontStyles.Bold;
                currentLabel.textWrappingMode = TextWrappingModes.Normal;
                MiniGameUiStyle.PlaceFixed(currentLabel.gameObject, labelRect.X, labelRect.Y, labelRect.Width, labelRect.Height);

                // Arka kart yığını (hafif eğik) + öndeki büyük kart.
                // FIX-15: arka kart krem dikdörtgen değil gerçek kart arkası sprite'ı
                // (yoksa krem yedek); eğim -5°, ön kart kendi koyu konturunu taşır.
                UiLayoutRect backRect = MiniGameVisualLayout.HiLoCardBack;
                Image backCard = MiniGameUiStyle.CreateImage(table, "HiLoCardBack", null,
                    new Color(0.95f, 0.92f, 0.84f, 0.88f), backRect.X, backRect.Y, backRect.Width, backRect.Height, true);
                backCard.rectTransform.anchorMin = new Vector2(0f, 1f);
                backCard.rectTransform.anchorMax = new Vector2(0f, 1f);
                backCard.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                backCard.rectTransform.anchoredPosition = new Vector2(backRect.X + backRect.Width * 0.5f,
                    -(backRect.Y + backRect.Height * 0.5f));
                backCard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -5f);
                _hiLoCardBackImage = backCard;

                UiLayoutRect cardRect = MiniGameVisualLayout.HiLoCard;
                var cardObj = new GameObject("HiLoCardImage", typeof(RectTransform), typeof(Image), typeof(Outline));
                cardObj.transform.SetParent(table, false);
                var cardImage = cardObj.GetComponent<Image>();
                cardImage.color = MiniGameUiStyle.Cream;
                cardImage.preserveAspect = true;
                cardImage.raycastTarget = false;
                var cardOutline = cardObj.GetComponent<Outline>();
                cardOutline.effectDistance = new Vector2(2f, -2f);
                cardOutline.effectColor = new Color(0f, 0f, 0f, 0.35f);
                cardOutline.enabled = false;
                _hiLoCardOutline = cardOutline;
                MiniGameUiStyle.PlaceFixed(cardObj, cardRect.X, cardRect.Y, cardRect.Width, cardRect.Height);
                _hiLoCardImage = cardImage;
                _hiLoCardLabel = MiniGameUiStyle.CreateText(cardObj.transform, "HiLoCardLabel", "", 36f, MiniGameUiStyle.Ink);
                _hiLoCardLabel.fontStyle = FontStyles.Bold;
                _hiLoCardLabel.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.Stretch(_hiLoCardLabel.rectTransform, 6f, 6f);

                UiLayoutRect potRect = MiniGameVisualLayout.HiLoPot;
                Image potBack = MiniGameUiStyle.CreatePanel(table, "HiLoPotCapsule", MiniGameUiStyle.Header,
                    MiniGameUiStyle.Gold, potRect.X, potRect.Y, potRect.Width, potRect.Height, 0.9f);
                _hiLoPotText = MiniGameUiStyle.CreateText(potBack.transform, "HiLoPotText", "POT: $0", 22f,
                    MiniGameUiStyle.Gold);
                _hiLoPotText.fontStyle = FontStyles.Bold;
                _hiLoPotText.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.Stretch(_hiLoPotText.rectTransform, 8f, 2f);

                // UI-G4: pot'un yanında altın çarpan çipi (x2.42) — "oyun gibi" sayaç dili.
                UiLayoutRect chipRect = MiniGameVisualLayout.HiLoMultiplierChip;
                Image chipBack = MiniGameUiStyle.CreatePanel(table, "HiLoMultiplierChip", MiniGameUiStyle.Gold,
                    MiniGameJuice.GainGold, chipRect.X, chipRect.Y, chipRect.Width, chipRect.Height, 0.95f);
                _hiLoMultiplierText = MiniGameUiStyle.CreateText(chipBack.transform, "HiLoMultiplierText",
                    HudTextFormatter.FormatMultiplier(1f), 22f,
                    MiniGameUiStyle.Ink);
                _hiLoMultiplierText.fontStyle = FontStyles.Bold;
                _hiLoMultiplierText.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.Stretch(_hiLoMultiplierText.rectTransform, 4f, 2f);

                // UI-G4: kazanan kartın arkasında kısa altın parlama (JuiceFlash ile).
                // Kartın hemen altına yerleştirilir; kart sprite'ının üstünü örtmez.
                UiLayoutRect glowRect = MiniGameVisualLayout.HiLoWinGlow;
                _hiLoWinGlow = MiniGameUiStyle.CreateImage(table, "HiLoWinGlow",
                    MiniGameJuiceSprites.Glow(), new Color(1f, 0.86f, 0.45f, 0.55f),
                    glowRect.X, glowRect.Y, glowRect.Width, glowRect.Height, false);
                _hiLoWinFlash = _hiLoWinGlow.gameObject.AddComponent<JuiceFlash>();
                _hiLoWinGlow.transform.SetSiblingIndex(cardObj.transform.GetSiblingIndex());
                _hiLoWinGlow.gameObject.SetActive(false);

                UiLayoutRect infoRect = MiniGameVisualLayout.HiLoInfo;
                _hiLoInfoText = MiniGameUiStyle.CreateText(table, "HiLoInfoText", "Place your bet and press SIT DOWN",
                    20f, MiniGameUiStyle.OnFelt);
                _hiLoInfoText.fontStyle = FontStyles.Bold;
                _hiLoInfoText.alignment = TextAlignmentOptions.Center;
                _hiLoInfoText.textWrappingMode = TextWrappingModes.Normal;
                _hiLoInfoText.overflowMode = TextOverflowModes.Ellipsis;
                MiniGameUiStyle.PlaceFixed(_hiLoInfoText.gameObject, infoRect.X, infoRect.Y, infoRect.Width, infoRect.Height);

                // Sağ: masa kuralları kartı (ölü alanı doldurur, 18 px okunur metin).
                UiLayoutRect rulesRect = MiniGameVisualLayout.HiLoRules;
                Image rulesCard = MiniGameUiStyle.CreatePanel(table, "HiLoRulesCard", MiniGameUiStyle.Header,
                    MiniGameUiStyle.GoldBorder, rulesRect.X, rulesRect.Y, rulesRect.Width, rulesRect.Height, 0.55f);
                TextMeshProUGUI rulesTitle = MiniGameUiStyle.CreateText(rulesCard.transform, "HiLoRulesTitle",
                    "HOW TO PLAY", 20f, MiniGameUiStyle.Gold);
                rulesTitle.fontStyle = FontStyles.Bold;
                rulesTitle.alignment = TextAlignmentOptions.Center;
                rulesTitle.characterSpacing = 1.2f;
                MiniGameUiStyle.PlaceFixed(rulesTitle.gameObject, 14f, 16f, rulesRect.Width - 28f, 30f);
                TextMeshProUGUI rulesBody = MiniGameUiStyle.CreateText(rulesCard.transform, "HiLoRulesBody",
                    MiniGameVisualLayout.HiLoRulesText, 18f, MiniGameUiStyle.Text);
                rulesBody.fontStyle = FontStyles.Normal;
                rulesBody.alignment = TextAlignmentOptions.Center;
                rulesBody.textWrappingMode = TextWrappingModes.Normal;
                rulesBody.overflowMode = TextOverflowModes.Ellipsis;
                MiniGameUiStyle.PlaceFixed(rulesBody.gameObject, 14f, 58f, rulesRect.Width - 28f, rulesRect.Height - 76f);

                UiLayoutRect dividerRect = MiniGameVisualLayout.HiLoDivider;
                MiniGameUiStyle.CreateImage(table, "HiLoDivider", null, new Color(1f, 1f, 1f, 0.18f),
                    dividerRect.X, dividerRect.Y, dividerRect.Width, dividerRect.Height);

                UiLayoutRect prevRect = MiniGameVisualLayout.HiLoPrevLabel;
                TextMeshProUGUI prevLabel = MiniGameUiStyle.CreateText(table, "PreviousCardsLabel",
                    "PREVIOUS CARDS", MiniGameHostLayout.TableCaptionFontSize, MiniGameUiStyle.FeltText);
                prevLabel.fontStyle = FontStyles.Bold;
                prevLabel.alignment = TextAlignmentOptions.Center;
                prevLabel.characterSpacing = 1.2f;
                MiniGameUiStyle.PlaceFixed(prevLabel.gameObject, prevRect.X, prevRect.Y, prevRect.Width, prevRect.Height);

                for (int i = 0; i < MaxHiLoHistory; i++)
                {
                    UiLayoutRect slotRect = MiniGameVisualLayout.HiLoPrevCard(i);
                    var slotObj = new GameObject("PrevCard" + i, typeof(RectTransform), typeof(Image));
                    slotObj.transform.SetParent(table, false);
                    var slotImage = slotObj.GetComponent<Image>();
                    slotImage.color = new Color(0.95f, 0.92f, 0.84f, 0.35f);
                    slotImage.preserveAspect = true;
                    slotImage.raycastTarget = false;
                    MiniGameUiStyle.PlaceFixed(slotObj, slotRect.X, slotRect.Y, slotRect.Width, slotRect.Height);
                    var label = MiniGameUiStyle.CreateText(slotObj.transform, "Label", "", 18f, MiniGameUiStyle.Ink);
                    label.fontStyle = FontStyles.Bold;
                    label.alignment = TextAlignmentOptions.Center;
                    MiniGameUiStyle.Stretch(label.rectTransform, 2f, 2f);
                    slotObj.SetActive(false);
                    _hiLoHistoryImages.Add(slotImage);
                    _hiLoHistoryLabels.Add(label);
                    _hiLoHistorySlots.Add(slotObj);
                }
            }
            else
            {
                _hiLoInfoText = UiLookup.FindText(_hiLoRoot.transform, "HiLoInfoText");
                _hiLoCardImage = UiLookup.FindImage(_hiLoRoot.transform, "HiLoCardImage");
                _hiLoCardBackImage = UiLookup.FindImage(_hiLoRoot.transform, "HiLoCardBack");
                _hiLoCardOutline = _hiLoCardImage != null ? _hiLoCardImage.GetComponent<Outline>() : null;
                _hiLoCardLabel = UiLookup.FindText(_hiLoRoot.transform, "HiLoCardLabel");
                _hiLoPotText = UiLookup.FindText(_hiLoRoot.transform, "HiLoPotText");
                _hiLoMultiplierText = UiLookup.FindText(_hiLoRoot.transform, "HiLoMultiplierText");
                _hiLoWinGlow = UiLookup.FindImage(_hiLoRoot.transform, "HiLoWinGlow");
                if (_hiLoWinGlow != null)
                    _hiLoWinFlash = _hiLoWinGlow.gameObject.GetComponent<JuiceFlash>();
                _hiLoHistoryImages.Clear();
                _hiLoHistoryLabels.Clear();
                _hiLoHistorySlots.Clear();
                for (int i = 0; i < MaxHiLoHistory; i++)
                {
                    Transform slot = UiLookup.FindChild(_hiLoRoot.transform, "PrevCard" + i);
                    if (slot == null) continue;
                    _hiLoHistoryImages.Add(slot.GetComponent<Image>());
                    _hiLoHistoryLabels.Add(UiLookup.FindText(slot, "Label"));
                    _hiLoHistorySlots.Add(slot.gameObject);
                }
            }
            RefreshHiLo(null);
        }

        private void RefreshHiLo(HiLoSession session)
        {
            if (_hiLoRoot == null || !_hiLoRoot.activeSelf) return;
            if (session == null)
            {
                _hiLoSessionRef = null;
                _hiLoHistory.Clear();
                _hiLoSeenKey = "";
                UiLookup.SetText(_hiLoPotText, "POT: $0");
                UiLookup.SetText(_hiLoMultiplierText, HudTextFormatter.FormatMultiplier(1f));
                UiLookup.SetText(_hiLoInfoText, "Place your bet and press SIT DOWN");
                SetHiLoCard(null, true);
                ApplyHiLoWinStyle(false);
                RefreshHiLoHistory();
                return;
            }
            if (_hiLoSessionRef != session)
            {
                _hiLoSessionRef = session;
                _hiLoHistory.Clear();
                _hiLoSeenKey = "";
            }

            string key = session.CurrentCard.Rank + ":" + (int)session.CurrentCard.Suit;
            if (!string.IsNullOrEmpty(_hiLoSeenKey) && _hiLoSeenKey != key)
            {
                CardState previous = session.CurrentCard;
                ParseCardKey(_hiLoSeenKey, out previous);
                _hiLoHistory.Insert(0, previous);
                if (_hiLoHistory.Count > MaxHiLoHistory) _hiLoHistory.RemoveAt(_hiLoHistory.Count - 1);
            }
            _hiLoSeenKey = key;

            SetHiLoCard(session.CurrentCard, false);
            int shownPot;
            if (session.State == MiniGameSessionState.Resolved && session.Result != null)
            {
                shownPot = Math.Max(0, session.Result.GrossPayout);
            }
            else
            {
                shownPot = Math.Max(0, session.GetCashOutAmount());
            }
            UiLookup.SetText(_hiLoPotText, "POT: " + HudTextFormatter.FormatCash(shownPot));
            UiLookup.SetText(_hiLoMultiplierText, HudTextFormatter.FormatMultiplier(session.CurrentMultiplier));
            string info = "Multiplier " + HudTextFormatter.FormatMultiplier(session.CurrentMultiplier);
            if (session.State == MiniGameSessionState.AwaitingAction)
            {
                info = "Pick HIGHER or LOWER";
            }
            else if (session.State == MiniGameSessionState.Resolved && session.Result != null)
            {
                info = session.Result.NetProfit > 0 ? "NICE CALL — POT PAID" : "HAND LOST — DEAL AGAIN";
            }
            bool won = session.State == MiniGameSessionState.Resolved && session.Result != null
                && session.Result.NetProfit > 0;
            ApplyHiLoWinStyle(won);
            UiLookup.SetText(_hiLoInfoText, info);
            RefreshHiLoHistory();
        }

        /// <summary>UI-G4: kazanan kart altın çerçeve; kayıpta nötr koyu kontur.</summary>
        private void ApplyHiLoWinStyle(bool won)
        {
            if (_hiLoCardOutline == null) return;
            if (won)
            {
                _hiLoCardOutline.enabled = true;
                _hiLoCardOutline.effectColor = new Color(MiniGameUiStyle.Gold.r, MiniGameUiStyle.Gold.g,
                    MiniGameUiStyle.Gold.b, 0.95f);
                _hiLoCardOutline.effectDistance = new Vector2(3f, -3f);
            }
            else
            {
                _hiLoCardOutline.effectDistance = new Vector2(2f, -2f);
                _hiLoCardOutline.effectColor = new Color(0f, 0f, 0f, 0.35f);
            }
        }

        private static void ParseCardKey(string key, out CardState card)
        {
            card = new CardState(1, Suit.Spades);
            if (string.IsNullOrEmpty(key)) return;
            string[] parts = key.Split(':');
            int rank;
            int suit;
            if (parts.Length == 2 && int.TryParse(parts[0], out rank) && int.TryParse(parts[1], out suit))
            {
                card = new CardState(rank, (Suit)suit);
            }
        }

        private void SetHiLoCard(CardState? card, bool showBack)
        {
            if (_hiLoCardImage == null) return;
            Sprite sprite = null;
            if (!showBack && card.HasValue && _host != null) sprite = _host.ResolveCardSprite(card.Value);
            if (showBack)
            {
                sprite = _host != null ? _host.CardBackSprite : null;
            }
            _hiLoCardImage.sprite = sprite;
            _hiLoCardImage.color = sprite != null ? Color.white : MiniGameUiStyle.Cream;
            // Sprite'ın kendi koyu konturu varken dikdörtgen Outline'ı kapat (köşeler kare görünmesin).
            if (_hiLoCardOutline != null) _hiLoCardOutline.enabled = sprite == null;
            if (_hiLoCardBackImage != null)
            {
                Sprite backSprite = _host != null ? _host.CardBackSprite : null;
                _hiLoCardBackImage.sprite = backSprite;
                _hiLoCardBackImage.color = backSprite != null
                    ? Color.white : new Color(0.95f, 0.92f, 0.84f, 0.88f);
            }
            if (_hiLoCardLabel != null)
            {
                if (sprite != null)
                {
                    _hiLoCardLabel.text = "";
                }
                else if (showBack)
                {
                    _hiLoCardLabel.text = "?";
                    _hiLoCardLabel.color = MiniGameUiStyle.Ink;
                }
                else if (card.HasValue)
                {
                    _hiLoCardLabel.text = CardShortLabel(card.Value);
                    _hiLoCardLabel.color = (card.Value.Suit == Suit.Hearts || card.Value.Suit == Suit.Diamonds)
                        ? new Color(0.72f, 0.12f, 0.12f, 1f) : MiniGameUiStyle.Ink;
                }
                else
                {
                    _hiLoCardLabel.text = "?";
                    _hiLoCardLabel.color = MiniGameUiStyle.Ink;
                }
            }
        }

        private void RefreshHiLoHistory()
        {
            for (int i = 0; i < _hiLoHistoryImages.Count; i++)
            {
                bool show = i < _hiLoHistory.Count;
                // BUG-R8-02: PrevCard görseli doğrudan HiLoFelt altındadır; ebeveynini
                // (HiLoFelt'i) değil yalnızca kendi yuva nesnesini aç/kapat.
                GameObject slot = i < _hiLoHistorySlots.Count ? _hiLoHistorySlots[i] : null;
                if (slot != null && slot != _hiLoRoot && slot.name != "HiLoFelt")
                    slot.SetActive(show);
                if (!show || _hiLoHistoryImages[i] == null) continue;
                CardState card = _hiLoHistory[i];
                Sprite sprite = _host != null ? _host.ResolveCardSprite(card) : null;
                _hiLoHistoryImages[i].sprite = sprite;
                _hiLoHistoryImages[i].color = sprite != null ? Color.white : MiniGameUiStyle.Cream;
                if (i < _hiLoHistoryLabels.Count && _hiLoHistoryLabels[i] != null)
                {
                    _hiLoHistoryLabels[i].text = sprite != null ? "" : CardShortLabel(card);
                }
            }
        }

        private static string CardShortLabel(CardState card)
        {
            string rank;
            switch (card.Rank)
            {
                case 1: rank = "A"; break;
                case 11: rank = "J"; break;
                case 12: rank = "Q"; break;
                case 13: rank = "K"; break;
                default: rank = card.Rank.ToString(); break;
            }
            string suit = card.Suit == Suit.Hearts ? "♥"
                : card.Suit == Suit.Diamonds ? "♦"
                : card.Suit == Suit.Clubs ? "♣" : "♠";
            return rank + suit;
        }

        // ---------------------------------------------------------------- Blackjack

        private void EnsureBlackjackRoot()
        {
            _blackjackRoot = FindOrCreateRoot("BlackjackVisualRoot");
            Transform root = _blackjackRoot.transform;
            if (root.Find("DealerCardsRoot") == null)
            {
                Transform felt = CreateTableFrame(root, "Bj");
                // UI-G4: ince altın iç çizgi + köşe elmasları (gerçek masa çuhası).
                MiniGameUiStyle.AddFeltInlay(felt, MiniGameUiStyle.Gold, 0.30f);

                // UI-G4: kazanç parlaması — oyuncu kartlarının arkasında (kısa altın flash).
                _bjWinGlow = MiniGameUiStyle.CreateImage(felt, "BjWinGlow", MiniGameJuiceSprites.Glow(),
                    new Color(1f, 0.86f, 0.45f, 0.5f), 430f, 236f, 420f, 150f, false);
                _bjWinFlash = _bjWinGlow.gameObject.AddComponent<JuiceFlash>();
                _bjWinGlow.gameObject.SetActive(false);

                // Toplam kapsülleri: Dealer altın çerçeveli lacivert, You krem kapsül.
                UiLayoutRect dealerCapsuleRect = MiniGameVisualLayout.BlackjackDealerCapsule;
                MiniGameUiStyle.CreatePanel(felt, "DealerHandCapsule", MiniGameUiStyle.Header,
                    MiniGameUiStyle.Gold, dealerCapsuleRect.X, dealerCapsuleRect.Y,
                    dealerCapsuleRect.Width, dealerCapsuleRect.Height, 0.85f);
                UiLayoutRect playerCapsuleRect = MiniGameVisualLayout.BlackjackPlayerCapsule;
                MiniGameUiStyle.CreatePanel(felt, "PlayerHandCapsule", MiniGameUiStyle.Cream,
                    MiniGameUiStyle.GoldDeep, playerCapsuleRect.X, playerCapsuleRect.Y,
                    playerCapsuleRect.Width, playerCapsuleRect.Height, 0.95f);

                UiLayoutRect dealerLabelRect = MiniGameVisualLayout.BlackjackDealerLabel;
                _dealerLabel = MiniGameUiStyle.CreateText(felt, "DealerHandLabel", "Dealer",
                    MiniGameVisualLayout.BlackjackLabelFontSize, MiniGameUiStyle.Gold);
                _dealerLabel.fontStyle = FontStyles.Bold;
                _dealerLabel.alignment = TextAlignmentOptions.Left;
                _dealerLabel.enableAutoSizing = false;
                _dealerLabel.fontSize = MiniGameVisualLayout.BlackjackLabelFontSize;
                _dealerLabel.fontSizeMin = MiniGameVisualLayout.BlackjackLabelFontSize;
                _dealerLabel.fontSizeMax = MiniGameVisualLayout.BlackjackLabelFontSize;
                MiniGameUiStyle.PlaceFixed(_dealerLabel.gameObject,
                    dealerLabelRect.X, dealerLabelRect.Y, dealerLabelRect.Width, dealerLabelRect.Height);

                var dealerRow = new GameObject("DealerCardsRoot", typeof(RectTransform));
                dealerRow.transform.SetParent(felt, false);
                MiniGameUiStyle.Stretch(dealerRow.GetComponent<RectTransform>(), 0f, 0f);
                for (int i = 0; i < MaxHandSlots; i++)
                    _dealerSlots.Add(CreateCardSlot(dealerRow.transform, i));

                UiLayoutRect playerLabelRect = MiniGameVisualLayout.BlackjackPlayerLabel;
                _playerLabel = MiniGameUiStyle.CreateText(felt, "PlayerHandLabel", "You",
                    MiniGameVisualLayout.BlackjackLabelFontSize, MiniGameUiStyle.Ink);
                _playerLabel.fontStyle = FontStyles.Bold;
                _playerLabel.alignment = TextAlignmentOptions.Left;
                _playerLabel.enableAutoSizing = false;
                _playerLabel.fontSize = MiniGameVisualLayout.BlackjackLabelFontSize;
                _playerLabel.fontSizeMin = MiniGameVisualLayout.BlackjackLabelFontSize;
                _playerLabel.fontSizeMax = MiniGameVisualLayout.BlackjackLabelFontSize;
                MiniGameUiStyle.PlaceFixed(_playerLabel.gameObject,
                    playerLabelRect.X, playerLabelRect.Y, playerLabelRect.Width, playerLabelRect.Height);

                var playerRow = new GameObject("PlayerCardsRoot", typeof(RectTransform));
                playerRow.transform.SetParent(felt, false);
                MiniGameUiStyle.Stretch(playerRow.GetComponent<RectTransform>(), 0f, 0f);
                for (int i = 0; i < MaxHandSlots; i++)
                    _playerSlots.Add(CreateCardSlot(playerRow.transform, i));

                // UI-G4: "BLACKJACK PAYS 3:2" masa tabelası (altın çerçeveli plaka).
                UiLayoutRect plaqueRect = MiniGameVisualLayout.BlackjackRulePlaque;
                MiniGameUiStyle.CreatePanel(felt, "BjRulePlaque", MiniGameUiStyle.Header,
                    MiniGameUiStyle.Gold, plaqueRect.X, plaqueRect.Y, plaqueRect.Width, plaqueRect.Height, 0.75f);
                UiLayoutRect ruleRect = MiniGameVisualLayout.BlackjackRule;
                TextMeshProUGUI rule = MiniGameUiStyle.CreateText(felt, "BjRuleLabel",
                    "BLACKJACK PAYS 3:2  ·  DEALER STANDS ON 17", MiniGameHostLayout.TableCaptionFontSize,
                    MiniGameUiStyle.Gold);
                rule.fontStyle = FontStyles.Bold;
                rule.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.PlaceFixed(rule.gameObject, ruleRect.X, ruleRect.Y, ruleRect.Width, ruleRect.Height);
            }
            else
            {
                _dealerLabel = UiLookup.FindText(root, "DealerHandLabel");
                _playerLabel = UiLookup.FindText(root, "PlayerHandLabel");
                CollectSlots(UiLookup.FindChild(root, "DealerCardsRoot"), _dealerSlots);
                CollectSlots(UiLookup.FindChild(root, "PlayerCardsRoot"), _playerSlots);
            }
            RefreshBlackjack(null);
        }

        private CardSlot CreateCardSlot(Transform row, int index)
        {
            // UI-G4: kartın altında hafif yumuşak gölge (kart masaya oturmuş hissi).
            var shadowObj = new GameObject("CardShadow" + index, typeof(RectTransform), typeof(Image));
            shadowObj.transform.SetParent(row, false);
            Image shadowImage = shadowObj.GetComponent<Image>();
            shadowImage.sprite = MiniGameJuiceSprites.Glow();
            shadowImage.color = new Color(0f, 0f, 0f, 0.5f);
            shadowImage.raycastTarget = false;
            MiniGameUiStyle.PlaceFixed(shadowObj, 0f, MiniGameVisualLayout.BlackjackDealerRowTop,
                MiniGameVisualLayout.BlackjackCardWidth, MiniGameVisualLayout.BlackjackCardHeight);
            shadowObj.SetActive(false);

            var obj = new GameObject("CardSlot" + index, typeof(RectTransform), typeof(Image), typeof(Outline));
            obj.transform.SetParent(row, false);
            var slot = new CardSlot();
            slot.Root = obj;
            slot.Shadow = shadowObj;
            slot.Image = obj.GetComponent<Image>();
            slot.Image.color = MiniGameUiStyle.Cream;
            slot.Image.preserveAspect = true;
            slot.Image.raycastTarget = false;
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(0f, 0f, 0f, 0.35f);
            outline.enabled = false;
            slot.Outline = outline;
            MiniGameUiStyle.PlaceFixed(obj, 0f, MiniGameVisualLayout.BlackjackDealerRowTop,
                MiniGameVisualLayout.BlackjackCardWidth, MiniGameVisualLayout.BlackjackCardHeight);
            slot.Label = MiniGameUiStyle.CreateText(obj.transform, "CardLabel", "", 22f, MiniGameUiStyle.Ink);
            slot.Label.fontStyle = FontStyles.Bold;
            slot.Label.alignment = TextAlignmentOptions.Center;
            slot.Label.enableAutoSizing = false;
            slot.Label.fontSize = 22f;
            slot.Label.fontSizeMin = 22f;
            slot.Label.fontSizeMax = 22f;
            MiniGameUiStyle.Stretch(slot.Label.rectTransform, 4f, 4f);
            obj.SetActive(false);
            return slot;
        }

        private void RefreshBlackjack(BlackjackSession session)
        {
            if (_blackjackRoot == null || !_blackjackRoot.activeSelf) return;
            ClearSlots(_playerSlots);
            ClearSlots(_dealerSlots);
            if (session == null)
            {
                UiLookup.SetText(_dealerLabel, "Dealer");
                UiLookup.SetText(_playerLabel, "You");
                return;
            }

            UiLookup.SetText(_playerLabel,
                MiniGameVisualPlanner.BlackjackPlayerLabel(session.PlayerEvaluation.Total));
            int playerCount = Mathf.Min(session.PlayerHand.Count, _playerSlots.Count);
            for (int i = 0; i < playerCount; i++)
                FillCardSlot(_playerSlots[i], session.PlayerHand[i]);
            LayoutBlackjackRow(_playerSlots, playerCount, MiniGameVisualLayout.BlackjackPlayerRowTop);

            if (session.IsDealerHoleHidden)
            {
                UiLookup.SetText(_dealerLabel,
                    MiniGameVisualPlanner.BlackjackDealerLabel(true, session.DealerUpCard, 0));
                if (_dealerSlots.Count > 0) FillCardSlot(_dealerSlots[0], session.DealerUpCard);
                if (_dealerSlots.Count > 1) FillBackSlot(_dealerSlots[1]);
                LayoutBlackjackRow(_dealerSlots, 2, MiniGameVisualLayout.BlackjackDealerRowTop);
            }
            else
            {
                UiLookup.SetText(_dealerLabel,
                    MiniGameVisualPlanner.BlackjackDealerLabel(false, session.DealerUpCard, session.DealerEvaluation.Total));
                int dealerCount = Mathf.Min(session.DealerHand.Count, _dealerSlots.Count);
                for (int i = 0; i < dealerCount; i++)
                    FillCardSlot(_dealerSlots[i], session.DealerHand[i]);
                LayoutBlackjackRow(_dealerSlots, dealerCount, MiniGameVisualLayout.BlackjackDealerRowTop);
            }
        }

        private static void LayoutBlackjackRow(List<CardSlot> slots, int count, float top)
        {
            if (slots == null || count <= 0) return;
            const float cardW = MiniGameVisualLayout.BlackjackCardWidth;
            const float cardH = MiniGameVisualLayout.BlackjackCardHeight;
            const float gap = MiniGameVisualLayout.BlackjackCardGap;
            count = Mathf.Min(count, slots.Count);
            float total = count * cardW + (count - 1) * gap;
            float startX = (MiniGameVisualLayout.FeltWidth - total) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                if (slots[i] == null || slots[i].Root == null) continue;
                float x = startX + i * (cardW + gap);
                MiniGameUiStyle.PlaceFixed(slots[i].Root, x, top, cardW, cardH);
                // Gölge kartın 4 px sağında/8 px altında, kenarlardan taşarak yumuşak düşer.
                if (slots[i].Shadow != null)
                {
                    MiniGameUiStyle.PlaceFixed(slots[i].Shadow, x - 8f + 4f, top - 7f + 8f,
                        cardW + 16f, cardH + 14f);
                }
            }
        }

        private void FillCardSlot(CardSlot slot, CardState card)
        {
            if (slot == null || slot.Root == null) return;
            slot.Root.SetActive(true);
            if (slot.Shadow != null) slot.Shadow.SetActive(true);
            Sprite sprite = _host != null ? _host.ResolveCardSprite(card) : null;
            if (slot.Image != null)
            {
                slot.Image.sprite = sprite;
                slot.Image.color = sprite != null ? Color.white : MiniGameUiStyle.Cream;
            }
            // Sprite kendi yuvarlatılmış koyu konturunu taşır; dikdörtgen Outline yalnız yedekte.
            if (slot.Outline != null) slot.Outline.enabled = sprite == null;
            if (slot.Label != null)
            {
                slot.Label.text = sprite != null ? "" : CardShortLabel(card);
                slot.Label.color = (card.Suit == Suit.Hearts || card.Suit == Suit.Diamonds)
                    ? new Color(0.72f, 0.12f, 0.12f, 1f) : MiniGameUiStyle.Ink;
            }
        }

        private void FillBackSlot(CardSlot slot)
        {
            if (slot == null || slot.Root == null) return;
            slot.Root.SetActive(true);
            if (slot.Shadow != null) slot.Shadow.SetActive(true);
            Sprite back = _host != null ? _host.CardBackSprite : null;
            if (slot.Image != null)
            {
                slot.Image.sprite = back;
                slot.Image.color = back != null ? Color.white : new Color(0.55f, 0.12f, 0.18f, 1f);
            }
            if (slot.Outline != null) slot.Outline.enabled = back == null;
            if (slot.Label != null)
            {
                slot.Label.text = back != null ? "" : "?";
                slot.Label.color = MiniGameUiStyle.Cream;
            }
        }

        private static void ClearSlots(List<CardSlot> slots)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                if (slots[i].Root != null) slots[i].Root.SetActive(false);
                if (slots[i].Shadow != null) slots[i].Shadow.SetActive(false);
            }
        }

        // ---------------------------------------------------------------- Rulet

        private void EnsureRouletteRoot()
        {
            _rouletteRoot = FindOrCreateRoot("RouletteVisualRoot");
            Transform root = _rouletteRoot.transform;
            if (root.Find("WheelRoot") == null)
            {
                Transform table = CreateTableFrame(root, "Roulette");

                // Sol: büyük çark + göbek göstergesi
                UiLayoutRect wheelRect = MiniGameVisualLayout.RouletteWheel;
                var wheelObj = new GameObject("WheelRoot", typeof(RectTransform));
                wheelObj.transform.SetParent(table, false);
                MiniGameUiStyle.PlaceFixed(wheelObj, wheelRect.X, wheelRect.Y, wheelRect.Width, wheelRect.Height);
                var wheelImageObj = new GameObject("WheelImage", typeof(RectTransform), typeof(Image));
                wheelImageObj.transform.SetParent(wheelObj.transform, false);
                MiniGameUiStyle.Stretch(wheelImageObj.GetComponent<RectTransform>(), 0f, 0f);
                _wheelImage = wheelImageObj.GetComponent<Image>();
                _wheelImage.sprite = rouletteWheelSprite;
                _wheelImage.preserveAspect = true;
                _wheelImage.raycastTarget = false;
                _wheelImage.color = rouletteWheelSprite != null ? Color.white : MiniGameUiStyle.WoodDark;
                bool wheelArt = rouletteWheelSprite != null
                    && MiniGameVisualPlanner.IsRouletteWheelArtSpriteName(rouletteWheelSprite.name);

                // V57: eski statik çark sprite'ı 0..37 sıralı / 38 cep olduğundan, doğru
                // Avrupa dizilimi (37 cep) + numaralar kaplama olarak çizilirdi. P11A çark
                // tabanı doğru Avrupa dizilimini taşıdığı için yalnız numaralar çizilir.
                BuildRouletteWheelOverlay(wheelObj.transform, wheelRect.Width, wheelArt);

                // Üst işaretçi — P11A altın elmas işaretçi varsa o, yoksa eski elmas kare.
                if (roulettePointerSprite != null)
                {
                    Image pointer = MiniGameUiStyle.CreateImage(wheelObj.transform, "WheelMarker",
                        roulettePointerSprite, Color.white, 0f, 0f, 34f, 34f, true);
                    _rouletteMarkerRect = pointer.rectTransform;
                    CenterRouletteNode(_rouletteMarkerRect, 34f, 34f);
                    _rouletteMarkerUsesArt = true;
                }
                else
                {
                    var marker = MiniGameUiStyle.CreateImage(wheelObj.transform, "WheelMarker", null,
                        MiniGameUiStyle.Gold, 153f, -4f, 16f, 16f);
                    _rouletteMarkerRect = marker.rectTransform;
                    CenterRouletteNode(_rouletteMarkerRect, 16f, 16f);
                    _rouletteMarkerRect.localRotation = Quaternion.Euler(0f, 0f, 45f);
                    _rouletteMarkerUsesArt = false;
                }

                // V57: top kazanan cebin üzerinde durur (P11A fildişi top sprite'ı öncelikli).
                Sprite ballSprite = rouletteBallArtSprite != null ? rouletteBallArtSprite : RouletteBallSprite();
                float ballSize = rouletteBallArtSprite != null ? 24f : 14f;
                _rouletteBallUsesArt = rouletteBallArtSprite != null;
                _rouletteBallImage = MiniGameUiStyle.CreateImage(wheelObj.transform, "WheelBall",
                    ballSprite, Color.white, 0f, 0f, ballSize, ballSize, true);
                CenterRouletteNode(_rouletteBallImage.rectTransform, ballSize, ballSize);
                _rouletteBallImage.gameObject.SetActive(false);

                // Göbek: P11A madalyon (boş koyu merkeze kazanan sayı basılır) veya eski daire.
                Image hub;
                float hubSize = rouletteHubSprite != null ? 118f : 84f;
                float hubPos = (322f - hubSize) * 0.5f;
                if (rouletteHubSprite != null)
                {
                    hub = MiniGameUiStyle.CreateImage(wheelObj.transform, "RouletteHub", rouletteHubSprite,
                        Color.white, hubPos, hubPos, hubSize, hubSize, true);
                }
                else if (chipBlankSprite != null)
                {
                    hub = MiniGameUiStyle.CreateImage(wheelObj.transform, "RouletteHub", chipBlankSprite,
                        MiniGameUiStyle.Header, hubPos, hubPos, hubSize, hubSize);
                }
                else
                {
                    hub = MiniGameUiStyle.CreatePanel(wheelObj.transform, "RouletteHub", MiniGameUiStyle.Header,
                        MiniGameUiStyle.Gold, hubPos, hubPos, hubSize, hubSize, 0.9f);
                }
                _rouletteCenterText = MiniGameUiStyle.CreateText(hub.transform, "RoulettePocketText", "—", 28f,
                    MiniGameUiStyle.Gold);
                _rouletteCenterText.fontStyle = FontStyles.Bold;
                _rouletteCenterText.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.Stretch(_rouletteCenterText.rectTransform, 2f, 2f);

                // Sol alt: 3 istatistik kutusu (etiket 18 px, değer 20 px)
                string[] statLabels = { "WINNING", "LAST BET", "TOTAL WIN" };
                const float statW = 108f;
                for (int i = 0; i < 3; i++)
                {
                    UiLayoutRect statRect = MiniGameVisualLayout.RouletteStat(i);
                    Image box = MiniGameUiStyle.CreatePanel(table, "RouletteStat" + i, MiniGameUiStyle.Header,
                        MiniGameUiStyle.GoldBorder, statRect.X, statRect.Y, statRect.Width, statRect.Height, 0.55f);
                    TextMeshProUGUI lab = MiniGameUiStyle.CreateText(box.transform, "Label", statLabels[i], 18f,
                        MiniGameUiStyle.Muted);
                    lab.fontStyle = FontStyles.Bold;
                    lab.alignment = TextAlignmentOptions.Center;
                    MiniGameUiStyle.PlaceFixed(lab.gameObject, 2f, 6f, statW - 4f, 24f);
                    TextMeshProUGUI val = MiniGameUiStyle.CreateText(box.transform, "Value", "—", 20f,
                        MiniGameUiStyle.Text);
                    val.fontStyle = FontStyles.Bold;
                    val.alignment = TextAlignmentOptions.Center;
                    MiniGameUiStyle.PlaceFixed(val.gameObject, 4f, 32f, statW - 8f, 30f);
                    if (i == 0) _rouletteWinNumText = val;
                    else if (i == 1) _rouletteLastBetText = val;
                    else _rouletteTotalWinText = val;
                }

                // Orta: yeşil çuha ızgarası (tıklanabilir hücre katmanı ile).
                // Ad "RouletteGrid": ebeveyn çuha "RouletteFelt" ile aynı adı taşımasın.
                UiLayoutRect gridRect = MiniGameVisualLayout.RouletteGrid;
                var feltObj = new GameObject("RouletteGrid", typeof(RectTransform), typeof(Image));
                feltObj.transform.SetParent(table, false);
                MiniGameUiStyle.PlaceFixed(feltObj, gridRect.X, gridRect.Y, gridRect.Width, gridRect.Height);
                var feltImage = feltObj.GetComponent<Image>();
                feltImage.sprite = rouletteFeltSprite;
                feltImage.preserveAspect = true;
                feltImage.raycastTarget = false;
                feltImage.color = rouletteFeltSprite != null ? Color.white : MiniGameUiStyle.Felt;
                BuildRouletteCells(feltObj.transform);

                UiLayoutRect infoRect = MiniGameVisualLayout.RouletteInfo;
                _rouletteInfoText = MiniGameUiStyle.CreateText(table, "RouletteInfoText",
                    "Pick a bet on the felt, then SPIN", MiniGameHostLayout.TableCaptionFontSize,
                    MiniGameUiStyle.OnFelt);
                _rouletteInfoText.fontStyle = FontStyles.Bold;
                _rouletteInfoText.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.PlaceFixed(_rouletteInfoText.gameObject, infoRect.X, infoRect.Y, infoRect.Width, infoRect.Height);

                // Sağ: LAST NUMBERS dikey şeridi (150x410, çuha içinde, beyaz placeholder yok)
                UiLayoutRect lastRect = MiniGameVisualLayout.LastNumbersPanel;
                Image lastPanel = MiniGameUiStyle.CreatePanel(table, "LastNumbersPanel", MiniGameUiStyle.Header,
                    MiniGameUiStyle.GoldBorder, lastRect.X, lastRect.Y, lastRect.Width, lastRect.Height, 0.55f);
                UiLayoutRect lastTitleRect = MiniGameVisualLayout.RelativeTo(
                    MiniGameVisualLayout.LastNumbersTitle, lastRect);
                TextMeshProUGUI lastTitle = MiniGameUiStyle.CreateText(lastPanel.transform, "LastNumbersTitle",
                    "LAST NUMBERS", 18f, MiniGameUiStyle.Gold);
                lastTitle.fontStyle = FontStyles.Bold;
                lastTitle.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.PlaceFixed(lastTitle.gameObject,
                    lastTitleRect.X, lastTitleRect.Y, lastTitleRect.Width, lastTitleRect.Height);

                UiLayoutRect lastEmptyRect = MiniGameVisualLayout.RelativeTo(
                    MiniGameVisualLayout.LastNumbersEmpty, lastRect);
                _lastNumbersEmptyText = MiniGameUiStyle.CreateText(lastPanel.transform, "LastNumbersEmptyText",
                    "No spins yet", 18f, MiniGameUiStyle.HistoryEmptyTextColor);
                _lastNumbersEmptyText.fontStyle = FontStyles.Bold;
                _lastNumbersEmptyText.alignment = TextAlignmentOptions.Center;
                _lastNumbersEmptyText.textWrappingMode = TextWrappingModes.Normal;
                _lastNumbersEmptyText.overflowMode = TextOverflowModes.Ellipsis;
                MiniGameUiStyle.PlaceFixed(_lastNumbersEmptyText.gameObject,
                    lastEmptyRect.X, lastEmptyRect.Y, lastEmptyRect.Width, lastEmptyRect.Height);

                for (int i = 0; i < MaxRouletteHistory; i++)
                {
                    var rowObj = new GameObject("HistoryRow" + i, typeof(RectTransform), typeof(Image));
                    rowObj.transform.SetParent(lastPanel.transform, false);
                    // BUG-R8-02: Image zaten kurucuda eklendi; ikinci AddComponent<Image>
                    // null döndürüp NullReferenceException fırlatıyordu.
                    var rowImage = rowObj.GetComponent<Image>();
                    rowImage.color = MiniGameUiStyle.HistoryRowColor;
                    rowImage.raycastTarget = false;
                    UiLayoutRect rowRect = MiniGameVisualLayout.RelativeTo(
                        MiniGameVisualLayout.RouletteHistoryRow(i), lastRect);
                    MiniGameUiStyle.PlaceFixed(rowObj, rowRect.X, rowRect.Y, rowRect.Width, rowRect.Height);
                    var row = new RouletteHistoryRow();
                    row.Root = rowObj;
                    row.Chip = chipBlankSprite != null
                        ? MiniGameUiStyle.CreateImage(rowObj.transform, "Chip", chipBlankSprite,
                            MiniGameUiStyle.RedPocket, 5f, 5f, 34f, 34f)
                        : MiniGameUiStyle.CreatePanel(rowObj.transform, "Chip", MiniGameUiStyle.RedPocket,
                            MiniGameUiStyle.GoldBorder, 5f, 5f, 34f, 34f, 0.4f);
                    row.Number = MiniGameUiStyle.CreateText(row.Chip.transform, "Number", "0", 18f, Color.white);
                    row.Number.fontStyle = FontStyles.Bold;
                    row.Number.alignment = TextAlignmentOptions.Center;
                    MiniGameUiStyle.Stretch(row.Number.rectTransform, 0f, 0f);
                    row.ColorName = MiniGameUiStyle.CreateText(rowObj.transform, "ColorName", "", 18f,
                        MiniGameUiStyle.Text);
                    row.ColorName.fontStyle = FontStyles.Bold;
                    row.ColorName.alignment = TextAlignmentOptions.Left;
                    MiniGameUiStyle.PlaceFixed(row.ColorName.gameObject, 44f, 10f, 82f, 24f);
                    rowObj.SetActive(false);
                    _rouletteHistoryRows.Add(row);
                }
            }
            else
            {
                _rouletteInfoText = UiLookup.FindText(root, "RouletteInfoText");
                _rouletteCenterText = UiLookup.FindText(root, "RoulettePocketText");
                _rouletteWinNumText = UiLookup.FindText(root, "RouletteStat0/Value");
                _rouletteLastBetText = UiLookup.FindText(root, "RouletteStat1/Value");
                _rouletteTotalWinText = UiLookup.FindText(root, "RouletteStat2/Value");
                _lastNumbersEmptyText = UiLookup.FindText(root, "LastNumbersEmptyText");
            }
            RefreshRoulette(null);
        }

        private void BuildRouletteCells(Transform felt)
        {
            var cellsRoot = new GameObject("FeltCellsRoot", typeof(RectTransform));
            cellsRoot.transform.SetParent(felt, false);
            var rootRect = cellsRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            // Çuha sprite'ı 1240x660 tasarım koordinatlarıyla birebir eşleşir.
            const float designW = 1240f;
            const float designH = 660f;

            // P11A çuha: 0 sütunu x≈26..80, y=61..431 (sayı ızgarası ve düzine satırıyla çakışmaz).
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "straight:0", 26f, 61f, 80f, 431f);
            for (int col = 0; col < 12; col++)
            {
                for (int row = 0; row < 3; row++)
                {
                    int num = col * 3 + (3 - row);
                    float x0 = 82f + col * 90f;
                    float y0 = 60f + row * 124f;
                    AddRouletteCell(felt, cellsRoot.transform, designW, designH,
                        "straight:" + num, x0 + 1f, y0 + 1f, x0 + 89f, y0 + 123f);
                }
            }
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "column3", 1162f, 60f, 1216f, 184f);
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "column2", 1162f, 184f, 1216f, 308f);
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "column1", 1162f, 308f, 1216f, 432f);
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "dozen1", 82f, 432f, 442f, 492f);
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "dozen2", 442f, 432f, 802f, 492f);
            AddRouletteCell(felt, cellsRoot.transform, designW, designH, "dozen3", 802f, 432f, 1162f, 492f);
            float cw = (1216f - 24f) / 6f;
            string[] outside = { "low", "even", "red", "black", "odd", "high" };
            for (int i = 0; i < outside.Length; i++)
            {
                AddRouletteCell(felt, cellsRoot.transform, designW, designH, outside[i],
                    24f + i * cw + 1f, 493f, 24f + (i + 1) * cw - 1f, 551f);
            }
        }

        private void AddRouletteCell(Transform felt, Transform parent, float designW, float designH,
            string code, float x0, float y0, float x1, float y1)
        {
            var obj = new GameObject("Cell_" + code.Replace(":", "_"), typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(x0 / designW, 1f - y1 / designH);
            rect.anchorMax = new Vector2(x1 / designW, 1f - y0 / designH);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var image = obj.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.001f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.None;
            string captured = code;
            button.onClick.AddListener(delegate
            {
                if (_host != null) _host.OnRouletteBetSelected(captured);
                RefreshRouletteSelection();
            });

            var highlightObj = new GameObject("Highlight", typeof(RectTransform), typeof(Image), typeof(Outline));
            highlightObj.transform.SetParent(obj.transform, false);
            var highlightRect = highlightObj.GetComponent<RectTransform>();
            highlightRect.anchorMin = Vector2.zero;
            highlightRect.anchorMax = Vector2.one;
            // FIX-15: seçili hücrede opak altın kapsül (pill 9-slice varsa) + amber çerçeve.
            highlightRect.offsetMin = new Vector2(2f, 2f);
            highlightRect.offsetMax = new Vector2(-2f, -2f);
            var highlight = highlightObj.GetComponent<Image>();
            highlight.sprite = roulettePillSprite;
            highlight.type = roulettePillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            highlight.color = MiniGameUiStyle.CellHighlightColor(false);
            highlight.raycastTarget = false;
            var highlightOutline = highlightObj.GetComponent<Outline>();
            highlightOutline.effectDistance = new Vector2(2f, -2f);
            highlightOutline.effectColor = MiniGameUiStyle.CellFrameColor(false);

            Image chip = null;
            if (chipBlankSprite != null)
            {
                var chipObj = new GameObject("ChipMarker", typeof(RectTransform), typeof(Image));
                chipObj.transform.SetParent(obj.transform, false);
                chip = chipObj.GetComponent<Image>();
                chip.sprite = chipBlankSprite;
                chip.color = new Color32(0xF6, 0xC3, 0x4E, 0xFF);
                chip.raycastTarget = false;
                var chipRect = chipObj.GetComponent<RectTransform>();
                chipRect.anchorMin = new Vector2(0.5f, 0.5f);
                chipRect.anchorMax = new Vector2(0.5f, 0.5f);
                chipRect.pivot = new Vector2(0.5f, 0.5f);
                chipRect.sizeDelta = new Vector2(26f, 26f);
                chipRect.anchoredPosition = Vector2.zero;
                chipObj.SetActive(false);
            }

            // V57: kazanan cep çerçevesi (seçili bahisten bağımsız altın vurgu).
            var winFrameObj = new GameObject("WinFrame", typeof(RectTransform), typeof(Image), typeof(Outline));
            winFrameObj.transform.SetParent(obj.transform, false);
            var winFrameRect = winFrameObj.GetComponent<RectTransform>();
            winFrameRect.anchorMin = Vector2.zero;
            winFrameRect.anchorMax = Vector2.one;
            winFrameRect.offsetMin = new Vector2(1f, 1f);
            winFrameRect.offsetMax = new Vector2(-1f, -1f);
            var winFrameImage = winFrameObj.GetComponent<Image>();
            winFrameImage.sprite = roulettePillSprite;
            winFrameImage.type = roulettePillSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            winFrameImage.color = new Color(1f, 0.86f, 0.45f, 0.16f);
            winFrameImage.raycastTarget = false;
            var winFrameOutline = winFrameObj.GetComponent<Outline>();
            winFrameOutline.effectDistance = new Vector2(3f, -3f);
            winFrameOutline.effectColor = MiniGameUiStyle.Gold;
            winFrameObj.SetActive(false);

            // FIX-15: seçili bahis etiketi ("RED", "BLACK", "EVEN", "2:1", "0".."36").
            // Yalnız seçiliyken görünür; altın kapsül üzerinde koyu 18 px metin.
            string labelText = MiniGameVisualPlanner.RouletteCellLabel(code);
            TextMeshProUGUI betLabel = null;
            if (!string.IsNullOrEmpty(labelText))
            {
                betLabel = MiniGameUiStyle.CreateText(obj.transform, "BetLabel", labelText,
                    MiniGameVisualLayout.RouletteCellLabelFontSize, MiniGameUiStyle.CellLabelColor);
                betLabel.fontStyle = FontStyles.Bold;
                betLabel.alignment = TextAlignmentOptions.Center;
                betLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
                betLabel.enableAutoSizing = false;
                betLabel.fontSize = MiniGameVisualLayout.RouletteCellLabelFontSize;
                betLabel.fontSizeMin = MiniGameVisualLayout.RouletteCellLabelFontSize;
                betLabel.fontSizeMax = MiniGameVisualLayout.RouletteCellLabelFontSize;
                betLabel.textWrappingMode = TextWrappingModes.NoWrap;
                betLabel.overflowMode = TextOverflowModes.Overflow;
                MiniGameUiStyle.Stretch(betLabel.rectTransform, 2f, 2f);
                if (code.StartsWith("column", StringComparison.Ordinal))
                    betLabel.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                betLabel.gameObject.SetActive(false);
            }

            _rouletteCells.Add(new RouletteCellRef
            {
                Code = code,
                Highlight = highlight,
                HighlightOutline = highlightOutline,
                Chip = chip,
                WinFrame = winFrameObj,
                Label = betLabel,
                LabelText = labelText
            });
        }

        private void RefreshRoulette(RouletteSession session)
        {
            if (_rouletteRoot == null || !_rouletteRoot.activeSelf) return;
            if (session != _rouletteSessionRef)
            {
                _rouletteSessionRef = session;
                _rouletteLastNet = 0;
                // FIX-15: her spin yeni bir oturum nesnesi yaratır; LAST NUMBERS geçmişi
                // oturum değişiminde korunur, yalnız host kapanınca/tür değişince temizlenir.
                if (session == null) _rouletteHistory.Reset();
                else _rouletteHistory.BeginSession();
            }
            string pocket = session != null ? session.LastPocketLabel : "";
            if (session != null) _rouletteHistory.Observe(pocket);
            if (session != null && session.State == MiniGameSessionState.Resolved && session.Result != null)
            {
                _rouletteLastNet = session.Result.NetProfit;
            }
            UpdateRouletteWheelIndicator(pocket);
            UiLookup.SetText(_rouletteCenterText, string.IsNullOrEmpty(pocket) ? "—" : pocket);
            if (_rouletteWinNumText != null)
            {
                _rouletteWinNumText.text = string.IsNullOrEmpty(pocket) ? "—" : pocket;
                _rouletteWinNumText.color = string.IsNullOrEmpty(pocket)
                    ? MiniGameUiStyle.Text : MiniGameUiStyle.PocketTextColor(pocket);
            }
            string bet = session != null && !string.IsNullOrEmpty(session.CurrentBetType)
                ? session.CurrentBetType : "";
            if (string.IsNullOrEmpty(bet) && _host != null) bet = _host.SelectedRouletteBetCode;
            string betLabel = BetDisplayLabel(bet);
            if (_rouletteLastBetText != null)
                _rouletteLastBetText.text = string.IsNullOrEmpty(betLabel) ? "—" : betLabel;
            if (_rouletteTotalWinText != null)
            {
                _rouletteTotalWinText.text = _rouletteLastNet != 0
                    ? HudTextFormatter.FormatSignedCash(_rouletteLastNet) : "—";
                _rouletteTotalWinText.color = _rouletteLastNet > 0 ? MiniGameUiStyle.SuccessText
                    : (_rouletteLastNet < 0 ? MiniGameUiStyle.DangerText : MiniGameUiStyle.Text);
            }
            if (_rouletteInfoText != null)
            {
                _rouletteInfoText.text = string.IsNullOrEmpty(betLabel)
                    ? "Pick a bet on the felt, then SPIN"
                    : "BET: " + betLabel + "  ·  " + OddsLabel(bet);
            }
            RefreshRouletteSelection();
            RefreshRouletteHistory();
        }

        public void RefreshRouletteSelection()
        {
            if (_rouletteRoot == null || !_rouletteRoot.activeSelf) return;
            string code = "";
            var roulette = _host != null ? _host.ActiveSession as RouletteSession : null;
            if (roulette != null && !string.IsNullOrEmpty(roulette.CurrentBetType)) code = roulette.CurrentBetType;
            if (string.IsNullOrEmpty(code) && _host != null) code = _host.SelectedRouletteBetCode;
            code = NormalizeBetCode(code);
            string pocket = roulette != null ? roulette.LastPocketLabel : "";
            string winningCode = MiniGameVisualPlanner.RouletteWinningCellCode(pocket);
            for (int i = 0; i < _rouletteCells.Count; i++)
            {
                RouletteCellRef cell = _rouletteCells[i];
                bool selected = cell.Code == code;
                if (cell.Highlight != null)
                {
                    cell.Highlight.color = MiniGameUiStyle.CellHighlightColor(selected);
                }
                if (cell.HighlightOutline != null)
                {
                    cell.HighlightOutline.effectColor = MiniGameUiStyle.CellFrameColor(selected);
                }
                bool hasLabel = !string.IsNullOrEmpty(cell.LabelText);
                if (cell.Label != null) cell.Label.gameObject.SetActive(selected && hasLabel);
                // Etiketli hücrede altın kapsülün üstünde koyu yazı var; ayrı çip işareti gerekmez.
                if (cell.Chip != null) cell.Chip.gameObject.SetActive(selected && !hasLabel);
                // V57: kazanan sayı hücresi altın çerçeveyle her zaman vurgulanır.
                bool winning = !string.IsNullOrEmpty(winningCode) && cell.Code == winningCode;
                if (cell.WinFrame != null && cell.WinFrame.activeSelf != winning) cell.WinFrame.SetActive(winning);
            }
        }

        // ---------------------------------------------------------------- V57: rulet çarkı kaplaması

        private static void CenterRouletteNode(RectTransform rect, float width, float height)
        {
            if (rect == null) return;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = Vector2.zero;
        }

        /// <summary>
        /// Statik çark sprite'ının yanlış numaralarını örten, gerçek Avrupa dizilimini
        /// (37 cep, 0 saat 12 yönünde, listedeki sırayla saat yönünde) ve cep
        /// numaralarını çizen kaplama. Dış ahşap bant sprite üzerindeki eski topu da kapatır.
        /// </summary>
        private static void BuildRouletteWheelOverlay(Transform wheelRoot, float wheelSize, bool useArtWheel)
        {
            if (!useArtWheel)
            {
                var overlay = MiniGameUiStyle.CreateImage(wheelRoot, "WheelCorrectRing", RouletteRingSprite(),
                    Color.white, 0f, 0f, wheelSize, wheelSize);
                overlay.preserveAspect = true;
            }

            string[] order = MiniGameVisualPlanner.EuropeanWheelOrder;
            float half = wheelSize * 0.5f;
            float labelRadius = half * (useArtWheel ? 0.575f : 0.60f);
            float segmentAngle = 360f / order.Length;
            for (int i = 0; i < order.Length; i++)
            {
                string pocket = order[i];
                TextMeshProUGUI label = MiniGameUiStyle.CreateText(wheelRoot, "WheelLabel" + i,
                    pocket, 10f, new Color32(0xFF, 0xF4, 0xD6, 0xFF));
                label.fontStyle = FontStyles.Bold;
                label.alignment = TextAlignmentOptions.Center;
                label.verticalAlignment = VerticalAlignmentOptions.Middle;
                label.enableAutoSizing = false;
                label.fontSize = 10f;
                label.fontSizeMin = 10f;
                label.fontSizeMax = 10f;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.overflowMode = TextOverflowModes.Overflow;
                CenterRouletteNode(label.rectTransform, 24f, 14f);
                float theta = i * segmentAngle;
                float rad = theta * Mathf.Deg2Rad;
                label.rectTransform.anchoredPosition = new Vector2(
                    Mathf.Sin(rad) * labelRadius, Mathf.Cos(rad) * labelRadius);
                label.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -theta);
            }
        }

        private void UpdateRouletteWheelIndicator(string pocket)
        {
            if (_rouletteRoot == null) return;
            float half = MiniGameVisualLayout.RouletteWheel.Width * 0.5f;
            bool hasPocket = !string.IsNullOrEmpty(pocket) && MiniGameVisualPlanner.RouletteWheelIndex(pocket) >= 0;
            float angle = hasPocket ? MiniGameVisualPlanner.RouletteWheelAngleDegrees(pocket) : 0f;
            float rad = angle * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
            if (_rouletteMarkerRect != null)
            {
                if (_rouletteMarkerUsesArt)
                {
                    _rouletteMarkerRect.anchoredPosition = dir * (half * 0.90f);
                    _rouletteMarkerRect.localRotation = Quaternion.Euler(0f, 0f, -angle);
                }
                else
                {
                    _rouletteMarkerRect.anchoredPosition = dir * (half * 0.925f);
                    _rouletteMarkerRect.localRotation = Quaternion.Euler(0f, 0f, 45f - angle);
                }
            }
            if (_rouletteBallImage != null)
            {
                if (_rouletteBallImage.gameObject.activeSelf != hasPocket)
                    _rouletteBallImage.gameObject.SetActive(hasPocket);
                if (hasPocket)
                {
                    _rouletteBallImage.rectTransform.anchoredPosition =
                        dir * (half * (_rouletteBallUsesArt ? 0.66f : 0.735f));
                }
            }
        }

        private static Sprite RouletteRingSprite()
        {
            if (_rouletteRingSprite != null) return _rouletteRingSprite;
            const int size = 512;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            string[] order = MiniGameVisualPlanner.EuropeanWheelOrder;
            float center = (size - 1) * 0.5f;
            float half = size * 0.5f;
            float rInner = half * 0.371f;
            float rOuter = half * 0.799f;
            float rGoldOuter = half * 0.813f;
            float rWoodOuter = half * 0.892f;
            float rEdgeOuter = half * 0.905f;
            Color gold = new Color32(0xC9, 0xA4, 0x5C, 0xFF);
            Color wood = new Color32(0x8B, 0x64, 0x45, 0xFF);
            Color red = new Color32(0xB8, 0x2A, 0x28, 0xFF);
            Color black = new Color32(0x1C, 0x1E, 0x24, 0xFF);
            Color green = new Color32(0x26, 0x8C, 0x4A, 0xFF);
            float segment = 360f / order.Length;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c = new Color(0f, 0f, 0f, 0f);
                    if (r >= rInner && r <= rEdgeOuter)
                    {
                        if (r < rOuter)
                        {
                            float theta = Mathf.Atan2(dx, dy) * Mathf.Rad2Deg;
                            if (theta < 0f) theta += 360f;
                            int index = Mathf.FloorToInt((theta + segment * 0.5f) / segment) % order.Length;
                            string pocket = order[index];
                            if (pocket == "0") c = green;
                            else c = MiniGameVisualPlanner.IsRedNumber(int.Parse(pocket, CultureInfo.InvariantCulture))
                                ? red : black;
                            float localAngle = Mathf.Repeat(theta + segment * 0.5f, segment) - segment * 0.5f;
                            float boundary = Mathf.Abs(localAngle) / segment; // 0..0.5
                            if (boundary > 0.435f) c = gold;
                            if (r - rInner < 2.2f || rOuter - r < 2.2f) c = gold;
                        }
                        else if (r < rGoldOuter) c = gold;
                        else if (r < rWoodOuter) c = wood;
                        else c = gold;
                    }
                    pixels[y * size + x] = c;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _rouletteRingSprite = Sprite.Create(texture, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            _rouletteRingSprite.name = "RouletteEuropeanRing";
            return _rouletteRingSprite;
        }

        private static Sprite RouletteBallSprite()
        {
            if (_rouletteBallSprite != null) return _rouletteBallSprite;
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    Color c;
                    if (d <= center * 0.66f) c = new Color32(0xFF, 0xF4, 0xD6, 0xFF);
                    else if (d <= center * 0.86f) c = new Color32(0x2A, 0x1C, 0x12, 0xFF);
                    else c = new Color(0f, 0f, 0f, 0f);
                    pixels[y * size + x] = c;
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, true);
            _rouletteBallSprite = Sprite.Create(texture, new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f), 100f);
            _rouletteBallSprite.name = "RouletteWheelBall";
            return _rouletteBallSprite;
        }

        private void RefreshRouletteHistory()
        {
            bool hasHistory = _rouletteHistory.Count > 0;
            if (_lastNumbersEmptyText != null) _lastNumbersEmptyText.gameObject.SetActive(!hasHistory);
            IReadOnlyList<string> pockets = _rouletteHistory.Pockets;
            for (int i = 0; i < _rouletteHistoryRows.Count; i++)
            {
                RouletteHistoryRow row = _rouletteHistoryRows[i];
                bool show = i < pockets.Count;
                if (row.Root != null) row.Root.SetActive(show);
                if (!show) continue;
                string pocket = pockets[i];
                if (row.Chip != null) row.Chip.color = PocketColor(pocket);
                if (row.Number != null)
                {
                    row.Number.text = pocket;
                    row.Number.color = MiniGameUiStyle.Text;
                }
                if (row.ColorName != null)
                {
                    string token = MiniGameVisualPlanner.RoulettePocketColorLabel(pocket);
                    row.ColorName.text = token.ToUpperInvariant();
                    row.ColorName.color = token == "red" ? MiniGameUiStyle.DangerText
                        : token == "green" ? MiniGameUiStyle.SuccessText : MiniGameUiStyle.Text;
                }
            }
        }

        private static string NormalizeBetCode(string code)
        {
            return MiniGameVisualPlanner.NormalizeRouletteBetCode(code);
        }

        private static string BetDisplayLabel(string betCode)
        {
            string code = NormalizeBetCode(betCode);
            if (string.IsNullOrEmpty(code)) return "";
            if (code.StartsWith("straight:")) return "NUMBER " + code.Substring("straight:".Length);
            switch (code)
            {
                case "low": return "1-18";
                case "high": return "19-36";
                case "dozen1": return "1st 12";
                case "dozen2": return "2nd 12";
                case "dozen3": return "3rd 12";
                case "column1": return "COLUMN 1";
                case "column2": return "COLUMN 2";
                case "column3": return "COLUMN 3";
                default: return code.ToUpperInvariant();
            }
        }

        private static string OddsLabel(string betCode)
        {
            string code = NormalizeBetCode(betCode);
            if (string.IsNullOrEmpty(code)) return "";
            if (code.StartsWith("straight:")) return "PAYS 35:1";
            if (code.StartsWith("dozen") || code.StartsWith("column")) return "PAYS 2:1";
            return "PAYS 1:1";
        }

        private static Color PocketColor(string pocketLabel)
        {
            string token = MiniGameVisualPlanner.RoulettePocketColorLabel(pocketLabel);
            if (token == "red") return MiniGameUiStyle.RedPocket;
            if (token == "green") return MiniGameUiStyle.GreenPocket;
            return MiniGameUiStyle.BlackPocket;
        }

        // ---------------------------------------------------------------- Slot

        private void EnsureSlotRoot()
        {
            _slotRoot = FindOrCreateRoot("SlotVisualRoot");
            Transform root = _slotRoot.transform;
            if (root.Find("Reel0") == null)
            {
                // Zemin: lacivert + altın çerçeveli slot masası (diğer türlerle ortak çerçeve dili)
                UiLayoutRect backdropRect = MiniGameVisualLayout.SlotBackdrop;
                MiniGameUiStyle.CreatePanel(root, "SlotBackdrop", MiniGameUiStyle.Header,
                    MiniGameUiStyle.GoldBorder, backdropRect.X, backdropRect.Y,
                    backdropRect.Width, backdropRect.Height, 0.55f);

                // Sol: ödeme tablosu kartı
                UiLayoutRect payRect = MiniGameVisualLayout.SlotPaytable;
                Image paytable = MiniGameUiStyle.CreatePanel(root, "PaytableCard", MiniGameUiStyle.Header,
                    MiniGameUiStyle.GoldBorder, payRect.X, payRect.Y, payRect.Width, payRect.Height, 0.55f);
                TextMeshProUGUI payTitle = MiniGameUiStyle.CreateText(paytable.transform, "PaytableTitle",
                    "PAYTABLE", 18f, MiniGameUiStyle.Gold);
                payTitle.fontStyle = FontStyles.Bold;
                payTitle.alignment = TextAlignmentOptions.Center;
                payTitle.characterSpacing = 1.5f;
                MiniGameUiStyle.PlaceFixed(payTitle.gameObject, 8f, 14f, 274f, 28f);
                string[] symbolIds = { "seven", "bar", "bell", "lemon", "cherry", "diamond" };
                string[] labels = { "7 · 7 · 7", "BAR", "BELL", "LEMON", "CHERRY", "DIAMOND" };
                string[] payouts = { "×120", "×50", "×20", "×12", "×8", "×800" };
                for (int i = 0; i < symbolIds.Length; i++)
                {
                    float rowY = 54f + i * 58f;
                    MiniGameUiStyle.CreatePanel(paytable.transform, "PayRow" + i, MiniGameUiStyle.Row,
                        MiniGameUiStyle.GoldBorder, 10f, rowY, 270f, 48f, 0.25f);
                    Sprite sym = ResolveSlotSymbolAlt(symbolIds[i]);
                    if (sym == null) sym = ResolveSlotSymbol(symbolIds[i]);
                    if (sym != null)
                    {
                        MiniGameUiStyle.CreateImage(paytable.transform, "PayIcon" + i, sym, Color.white,
                            16f, rowY + 7f, 34f, 34f, true);
                    }
                    TextMeshProUGUI label = MiniGameUiStyle.CreateText(paytable.transform, "PayLabel" + i,
                        labels[i], 18f, MiniGameUiStyle.Text);
                    label.fontStyle = FontStyles.Bold;
                    label.alignment = TextAlignmentOptions.Left;
                    MiniGameUiStyle.PlaceFixed(label.gameObject, sym != null ? 54f : 18f, rowY + 11f, 104f, 26f);
                    // UI-G4: çarpan bir "çip" gibi okunsun (altın kapsül + kalın altın sayı).
                    Image chip = CreateMultiplierChip(paytable.transform, "PayChip" + i,
                        162f, rowY + 8f, 112f, 32f);
                    TextMeshProUGUI pay = MiniGameUiStyle.CreateText(chip != null ? chip.transform : paytable.transform,
                        "PayValue" + i, payouts[i], 20f, MiniGameUiStyle.Gold);
                    pay.fontStyle = FontStyles.Bold;
                    pay.alignment = TextAlignmentOptions.Right;
                    MiniGameUiStyle.PlaceFixed(pay.gameObject, chip != null ? 6f : 166f,
                        chip != null ? 3f : rowY + 10f, chip != null ? 102f : 104f, chip != null ? 26f : 28f);
                }

                // Orta: slot kabini + 3 makara sembolü (1200x1300 oranı korunur)
                UiLayoutRect cabRect = MiniGameVisualLayout.SlotCabinet;
                Image cabinet = MiniGameUiStyle.CreateImage(root, "SlotCabinet", slotCabinetSprite,
                    slotCabinetSprite != null ? Color.white : new Color32(0x66, 0x27, 0x25, 0xFF),
                    cabRect.X, cabRect.Y, cabRect.Width, cabRect.Height, slotCabinetSprite != null);
                if (cabinet != null) cabinet.transform.SetSiblingIndex(2);

                // UI-G4: üst tabela (BOŞ alanı doldurur) — "TOP PAY ×800" altın plaka.
                UiLayoutRect marqueeRect = MiniGameVisualLayout.SlotMarquee;
                Image marquee = MiniGameUiStyle.CreatePanel(root, "SlotMarquee", new Color32(0x2A, 0x0F, 0x12, 0xD9),
                    MiniGameJuice.GainGold, marqueeRect.X, marqueeRect.Y,
                    marqueeRect.Width, marqueeRect.Height, 0.95f);
                Sprite coinIcon = MiniGameJuiceSprites.Icon(MiniGameIconKind.Coin);
                MiniGameUiStyle.CreateImage(marquee.transform, "MarqueeCoinLeft", coinIcon,
                    MiniGameUiStyle.Gold, 12f, 18f, 30f, 30f, true);
                MiniGameUiStyle.CreateImage(marquee.transform, "MarqueeCoinRight", coinIcon,
                    MiniGameUiStyle.Gold, marqueeRect.Width - 42f, 18f, 30f, 30f, true);
                TextMeshProUGUI marqueeTitle = MiniGameUiStyle.CreateText(marquee.transform, "MarqueeTitle",
                    "TOP PAY ×800", 26f, MiniGameJuice.GainGold);
                marqueeTitle.fontStyle = FontStyles.Bold;
                marqueeTitle.alignment = TextAlignmentOptions.Center;
                marqueeTitle.characterSpacing = 1.5f;
                MiniGameUiStyle.PlaceFixed(marqueeTitle.gameObject, 40f, 6f, marqueeRect.Width - 80f, 34f);
                TextMeshProUGUI marqueeSub = MiniGameUiStyle.CreateText(marquee.transform, "MarqueeSub",
                    "MATCH 3 ON THE GOLD LINE", 18f, MiniGameUiStyle.Cream);
                marqueeSub.fontStyle = FontStyles.Bold;
                marqueeSub.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.PlaceFixed(marqueeSub.gameObject, 40f, 38f, marqueeRect.Width - 80f, 24f);

                // UI-G4: kazanç parlaması (makara camının arkasında) + kısa altın flash.
                UiLayoutRect glowRect = MiniGameVisualLayout.SlotWinGlow;
                _slotWinGlow = MiniGameUiStyle.CreateImage(root, "SlotWinGlow", MiniGameJuiceSprites.Glow(),
                    new Color(1f, 0.86f, 0.45f, 0.65f), glowRect.X, glowRect.Y,
                    glowRect.Width, glowRect.Height, false);
                _slotWinFlash = _slotWinGlow.gameObject.AddComponent<JuiceFlash>();
                _slotWinGlow.gameObject.SetActive(false);

                for (int i = 0; i < 3; i++)
                {
                    UiLayoutRect reelRectSpec = MiniGameVisualLayout.SlotReel(i);
                    var reelObj = new GameObject("Reel" + i, typeof(RectTransform), typeof(Image));
                    reelObj.transform.SetParent(root, false);
                    var reelImage = reelObj.GetComponent<Image>();
                    reelImage.preserveAspect = true;
                    reelImage.raycastTarget = false;
                    var reelRect = reelObj.GetComponent<RectTransform>();
                    reelRect.anchorMin = new Vector2(0f, 1f);
                    reelRect.anchorMax = new Vector2(0f, 1f);
                    reelRect.pivot = new Vector2(0.5f, 0.5f);
                    reelRect.anchoredPosition = new Vector2(
                        reelRectSpec.X + reelRectSpec.Width * 0.5f,
                        -(reelRectSpec.Y + reelRectSpec.Height * 0.5f));
                    reelRect.sizeDelta = new Vector2(reelRectSpec.Width, reelRectSpec.Height);
                    _reelImages.Add(reelImage);
                    var label = MiniGameUiStyle.CreateText(reelObj.transform, "SymbolText", "•", 22f,
                        MiniGameUiStyle.Ink);
                    label.fontStyle = FontStyles.Bold;
                    label.alignment = TextAlignmentOptions.Center;
                    MiniGameUiStyle.Stretch(label.rectTransform, 2f, 2f);
                    _reelLabels.Add(label);
                }

                // UI-G4: makara camı — ince ışık şeridi + altın kazanan çizgi.
                UiLayoutRect windowRect = MiniGameVisualLayout.SlotReelWindow;
                MiniGameUiStyle.CreateImage(root, "SlotReelGlass", null,
                    new Color(1f, 1f, 1f, 0.07f), windowRect.X, windowRect.Y,
                    windowRect.Width, windowRect.Height, false);
                UiLayoutRect sheenRect = new UiLayoutRect(windowRect.X + 10f, windowRect.Y + 14f,
                    windowRect.Width - 20f, 18f);
                MiniGameUiStyle.CreateImage(root, "SlotReelSheen", null,
                    new Color(1f, 1f, 1f, 0.10f), sheenRect.X, sheenRect.Y,
                    sheenRect.Width, sheenRect.Height, false);

                UiLayoutRect lineRect = MiniGameVisualLayout.SlotPayline;
                MiniGameUiStyle.CreateImage(root, "SlotPayline", null, MiniGameJuice.GainGold,
                    lineRect.X, lineRect.Y, lineRect.Width, lineRect.Height);
                Sprite diamond = MiniGameJuiceSprites.Icon(MiniGameIconKind.Diamond);
                MiniGameUiStyle.CreateImage(root, "PaylineCapLeft", diamond, MiniGameUiStyle.Gold,
                    lineRect.X - 7f, lineRect.Y - 5f, 13f, 13f, true);
                MiniGameUiStyle.CreateImage(root, "PaylineCapRight", diamond, MiniGameUiStyle.Gold,
                    lineRect.Right - 6f, lineRect.Y - 5f, 13f, 13f, true);

                // UI-G4: alt şerit (kabinin boş alt paneli) — çip ikonları + kural notu.
                UiLayoutRect footerRect = MiniGameVisualLayout.SlotFooter;
                Image footer = MiniGameUiStyle.CreatePanel(root, "SlotFooter", new Color32(0x2A, 0x0F, 0x12, 0xCC),
                    MiniGameUiStyle.GoldBorder, footerRect.X, footerRect.Y,
                    footerRect.Width, footerRect.Height, 0.75f);
                Sprite chipIcon = MiniGameJuiceSprites.Icon(MiniGameIconKind.Coin);
                for (int i = 0; i < 5; i++)
                {
                    MiniGameUiStyle.CreateImage(footer.transform, "FooterCoin" + i, chipIcon,
                        i == 2 ? MiniGameJuice.GainGold : MiniGameUiStyle.Gold,
                        footerRect.Width * 0.5f - 62f + i * 26f, 10f, 20f, 20f, true);
                }
                TextMeshProUGUI footerText = MiniGameUiStyle.CreateText(footer.transform, "SlotFooterText",
                    "PAYS LEFT TO RIGHT · ×800 TOP", 18f, MiniGameUiStyle.Cream);
                footerText.fontStyle = FontStyles.Bold;
                footerText.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.PlaceFixed(footerText.gameObject, 8f, 40f, footerRect.Width - 16f, 30f);

                // Sağ: sonuç/bilgi kartı
                UiLayoutRect infoCardRect = MiniGameVisualLayout.SlotInfo;
                Image info = MiniGameUiStyle.CreatePanel(root, "SlotInfoCard", MiniGameUiStyle.Header,
                    MiniGameUiStyle.GoldBorder, infoCardRect.X, infoCardRect.Y, infoCardRect.Width, infoCardRect.Height, 0.55f);
                TextMeshProUGUI infoTitle = MiniGameUiStyle.CreateText(info.transform, "SlotTitle",
                    "LUCKY SLOTS", 24f, MiniGameUiStyle.Gold);
                infoTitle.fontStyle = FontStyles.Bold;
                infoTitle.alignment = TextAlignmentOptions.Center;
                infoTitle.characterSpacing = 2f;
                MiniGameUiStyle.PlaceFixed(infoTitle.gameObject, 12f, 24f, 376f, 34f);

                CreateSlotInfoRow(info.transform, "WIN", 88f, MiniGameUiStyle.SuccessText, out _slotWinText);
                CreateSlotInfoRow(info.transform, "BET", 162f, MiniGameUiStyle.Gold, out _slotBetText);
                _slotInfoText = MiniGameUiStyle.CreateText(info.transform, "SlotInfoText",
                    "Choose a bet and press SPIN", 20f, MiniGameUiStyle.Text);
                _slotInfoText.fontStyle = FontStyles.Bold;
                _slotInfoText.alignment = TextAlignmentOptions.Center;
                _slotInfoText.textWrappingMode = TextWrappingModes.Normal;
                _slotInfoText.overflowMode = TextOverflowModes.Ellipsis;
                MiniGameUiStyle.PlaceFixed(_slotInfoText.gameObject, 20f, 254f, 360f, 100f);
                TextMeshProUGUI footnote = MiniGameUiStyle.CreateText(info.transform, "SlotFootnote",
                    "MATCH 3 SYMBOLS TO WIN", MiniGameHostLayout.TableCaptionFontSize, MiniGameUiStyle.Muted);
                footnote.fontStyle = FontStyles.Bold;
                footnote.alignment = TextAlignmentOptions.Center;
                MiniGameUiStyle.PlaceFixed(footnote.gameObject, 12f, 380f, 376f, 26f);
            }
            else
            {
                _slotInfoText = UiLookup.FindText(root, "SlotInfoText");
                _slotWinText = UiLookup.FindText(root, "SlotWinValue");
                _slotBetText = UiLookup.FindText(root, "SlotBetValue");
                _slotWinGlow = UiLookup.FindImage(root, "SlotWinGlow");
                if (_slotWinGlow != null)
                    _slotWinFlash = _slotWinGlow.gameObject.GetComponent<JuiceFlash>();
                _reelImages.Clear();
                _reelLabels.Clear();
                for (int i = 0; i < 3; i++)
                {
                    Transform reel = UiLookup.FindChild(root, "Reel" + i);
                    if (reel == null) continue;
                    _reelImages.Add(reel.GetComponent<Image>());
                    _reelLabels.Add(UiLookup.FindText(reel, "SymbolText"));
                }
            }
            RefreshSlot(null);
        }

        /// <summary>
        /// UI-G4: çarpan "çipi": yuvarlak kapsül (pill sprite varsa 9-slice) + altın çerçeve.
        /// Paytable satırlarında ve rapor rozetlerinde kullanılır.
        /// </summary>
        private Image CreateMultiplierChip(Transform parent, string name, float x, float y, float width, float height)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Outline));
            obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>();
            if (roulettePillSprite != null)
            {
                image.sprite = roulettePillSprite;
                image.type = Image.Type.Sliced;
            }
            image.color = new Color(MiniGameUiStyle.Gold.r, MiniGameUiStyle.Gold.g, MiniGameUiStyle.Gold.b, 0.20f);
            image.raycastTarget = false;
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(MiniGameUiStyle.GoldBorder.r, MiniGameUiStyle.GoldBorder.g,
                MiniGameUiStyle.GoldBorder.b, 0.8f);
            MiniGameUiStyle.PlaceFixed(obj, x, y, width, height);
            return image;
        }

        private static void CreateSlotInfoRow(Transform parent, string label, float top, Color valueColor,
            out TextMeshProUGUI valueText)
        {
            Image row = MiniGameUiStyle.CreatePanel(parent, "SlotRow" + label, MiniGameUiStyle.Row,
                MiniGameUiStyle.GoldBorder, 16f, top, 368f, 60f, 0.25f);
            TextMeshProUGUI lab = MiniGameUiStyle.CreateText(row.transform, "Label", label, 18f,
                MiniGameUiStyle.Muted);
            lab.fontStyle = FontStyles.Bold;
            lab.characterSpacing = 1.2f;
            lab.alignment = TextAlignmentOptions.Left;
            MiniGameUiStyle.PlaceFixed(lab.gameObject, 14f, 18f, 100f, 24f);
            valueText = MiniGameUiStyle.CreateText(row.transform, "Slot" + label + "Value", "—", 26f, valueColor);
            valueText.fontStyle = FontStyles.Bold;
            valueText.alignment = TextAlignmentOptions.Right;
            MiniGameUiStyle.PlaceFixed(valueText.gameObject, 112f, 10f, 242f, 40f);
        }

        private static int SlotSymbolIndex(string symbolId)
        {
            if (string.IsNullOrEmpty(symbolId)) return -1;
            string id = symbolId.ToLowerInvariant();
            if (id.Contains("cherry")) return 0;
            if (id.Contains("lemon")) return 1;
            if (id.Contains("bell")) return 2;
            if (id.Contains("bar")) return 3;
            if (id.Contains("seven") || id == "7") return 4;
            if (id.Contains("diamond")) return 5;
            return -1;
        }

        private Sprite ResolveSlotSymbol(string symbolId)
        {
            int index = SlotSymbolIndex(symbolId);
            if (index < 0 || slotSymbolSprites == null || index >= slotSymbolSprites.Length) return null;
            return slotSymbolSprites[index];
        }

        private Sprite ResolveSlotSymbolAlt(string symbolId)
        {
            int index = SlotSymbolIndex(symbolId);
            if (index < 0 || slotSymbolAltSprites == null || index >= slotSymbolAltSprites.Length) return null;
            return slotSymbolAltSprites[index];
        }

        private void RefreshSlot(SlotSession session)
        {
            if (_slotRoot == null || !_slotRoot.activeSelf) return;
            bool winning = session != null && MiniGameVisualPlanner.SlotIsWinningLine(session.ReelSymbolIds);
            if (session == null)
            {
                _slotLandedSession = null;
            }
            else if (session.State == MiniGameSessionState.Resolved && _slotLandedSession != session)
            {
                _slotLandedSession = session;
                _reelLandElapsed = 0f;
            }
            string[] sample = { "cherry", "seven", "bell" };
            bool hasReels = session != null && session.ReelSymbolIds != null && session.ReelSymbolIds.Count >= 3;
            for (int i = 0; i < _reelImages.Count; i++)
            {
                string symbol = hasReels ? session.ReelSymbolIds[i] : sample[i % sample.Length];
                Sprite sprite = ResolveSlotSymbol(symbol);
                if (_reelImages[i] != null)
                {
                    _reelImages[i].sprite = sprite;
                    _reelImages[i].color = sprite != null ? Color.white : SymbolColor(symbol);
                }
                if (i < _reelLabels.Count && _reelLabels[i] != null)
                {
                    _reelLabels[i].text = sprite != null ? "" : SymbolLabel(symbol);
                    _reelLabels[i].color = MiniGameUiStyle.Cream;
                }
            }
            if (_slotWinText != null)
            {
                int win = session != null && session.Result != null ? Math.Max(0, session.Result.GrossPayout) : 0;
                _slotWinText.text = win > 0 ? HudTextFormatter.FormatCash(win) : "$0";
                _slotWinText.color = win > 0 ? MiniGameUiStyle.SuccessText : MiniGameUiStyle.Text;
            }
            if (_slotBetText != null)
            {
                _slotBetText.text = session != null ? HudTextFormatter.FormatCash(session.Bet) : "—";
            }
            if (_slotInfoText != null)
            {
                int net = session != null && session.Result != null ? session.Result.NetProfit : 0;
                _slotInfoText.text = winning
                    ? (net > 0 ? "THREE OF A KIND! " + MiniGameJuice.WinLabelText(net) : "THREE OF A KIND!")
                    : (hasReels ? "SPIN AGAIN OR CHANGE BET" : "Choose a bet and press SPIN");
                _slotInfoText.color = winning ? MiniGameUiStyle.Gold : MiniGameUiStyle.Text;
            }
        }

        private static string SymbolLabel(string symbolId)
        {
            if (string.IsNullOrEmpty(symbolId)) return "•";
            string id = symbolId.ToLowerInvariant();
            if (id.Contains("seven")) return "7";
            if (id.Contains("cherry")) return "CH";
            if (id.Contains("lemon")) return "LE";
            if (id.Contains("bell")) return "BE";
            if (id.Contains("bar")) return "BAR";
            if (id.Contains("diamond")) return "DI";
            return symbolId.ToUpperInvariant();
        }

        private static Color SymbolColor(string symbolId)
        {
            string token = MiniGameVisualPlanner.SlotSymbolColorToken(symbolId);
            switch (token)
            {
                case "gold": return new Color(0.9f, 0.68f, 0.2f, 1f);
                case "amber": return new Color(0.9f, 0.55f, 0.15f, 1f);
                case "cyan": return new Color(0.2f, 0.65f, 0.8f, 1f);
                case "red": return new Color(0.75f, 0.18f, 0.2f, 1f);
                case "yellow": return new Color(0.9f, 0.82f, 0.25f, 1f);
                case "navy": return new Color(0.16f, 0.2f, 0.45f, 1f);
                case "purple": return new Color(0.55f, 0.3f, 0.75f, 1f);
                case "orange": return new Color(0.9f, 0.5f, 0.18f, 1f);
                case "green": return new Color(0.25f, 0.65f, 0.3f, 1f);
                case "blue": return new Color(0.25f, 0.4f, 0.8f, 1f);
                default: return new Color(0.45f, 0.45f, 0.48f, 1f);
            }
        }

        // ---------------------------------------------------------------- bahis fişleri

        private void EnsureBetChips(Transform panelRoot)
        {
            _betChipsRoot = UiLookup.FindChild(panelRoot, "BetRailCard/BetChipsRoot");
            if (_betChipsRoot == null) _betChipsRoot = UiLookup.FindChild(panelRoot, "BetChipsRoot");
            if (_betChipsRoot == null)
            {
                var chipsObj = new GameObject("BetChipsRoot", typeof(RectTransform));
                chipsObj.transform.SetParent(panelRoot, false);
                MiniGameUiStyle.PlaceFixed(chipsObj,
                    MiniGameHostLayout.BetChipsRoot.X, MiniGameHostLayout.BetChipsRoot.Y,
                    MiniGameHostLayout.BetChipsRoot.Width, MiniGameHostLayout.BetChipsRoot.Height);
                _betChipsRoot = chipsObj.transform;
            }
            _maxBetText = UiLookup.FindText(panelRoot, "MaxBetText");

            if (UiLookup.FindChild(_betChipsRoot, "BetChip10Button") == null)
            {
                float x = 0f;
                x = MakeStepButton(_betChipsRoot, "BetMinusButton", "−", x,
                    delegate { if (_host != null) _host.OnBetStepClicked(-10); }) + 8f;
                int[] denominations = MiniGameVisualPlanner.BetChipDenominations;
                for (int i = 0; i < denominations.Length; i++)
                {
                    int amount = denominations[i];
                    x = MakeChipButton(_betChipsRoot, "BetChip" + amount + "Button", amount.ToString(), x, ChipColor(amount), amount,
                        delegate { if (_host != null) _host.OnBetChipClicked(amount); }) + 8f;
                }
                x = MakeStepButton(_betChipsRoot, "BetPlusButton", "+", x,
                    delegate { if (_host != null) _host.OnBetStepClicked(10); });
            }
            EnsureBetChipRings();
        }

        /// <summary>
        /// FIX-21: seçili bahis fişi altın halkayla (arkada 54 px altın fiş silueti)
        /// vurgulanır. Bet tutarı bir fiş değerine eşit değilse halka gizlenir.
        /// </summary>
        public void SetSelectedBetChip(int bet)
        {
            _selectedBetChip = MiniGameVisualPlanner.SelectedBetChip(bet);
            EnsureBetChipRings();
            foreach (KeyValuePair<int, Image> pair in _betChipRings)
            {
                if (pair.Value != null) pair.Value.gameObject.SetActive(pair.Key == _selectedBetChip);
            }
        }

        private void EnsureBetChipRings()
        {
            if (_betChipsRoot == null) return;
            for (int i = 0; i < MiniGameVisualPlanner.BetChipDenominations.Length; i++)
            {
                int amount = MiniGameVisualPlanner.BetChipDenominations[i];
                if (_betChipRings.ContainsKey(amount) && _betChipRings[amount] != null) continue;
                Transform chip = _betChipsRoot.Find("BetChip" + amount + "Button");
                if (chip == null) continue;
                CreateChipRing(amount, chip);
            }
            foreach (KeyValuePair<int, Image> pair in _betChipRings)
            {
                if (pair.Value != null) pair.Value.gameObject.SetActive(pair.Key == _selectedBetChip);
            }
        }

        private void CreateChipRing(int amount, Transform chip)
        {
            var ringObj = new GameObject("BetChip" + amount + "SelectedRing", typeof(RectTransform), typeof(Image));
            ringObj.transform.SetParent(chip.parent, false);
            ringObj.transform.SetSiblingIndex(chip.GetSiblingIndex());
            var chipRect = chip.GetComponent<RectTransform>();
            const float pad = 5f;
            if (chipRect != null)
            {
                float w = chipRect.sizeDelta.x;
                float h = chipRect.sizeDelta.y;
                float top = -chipRect.anchoredPosition.y;
                MiniGameUiStyle.PlaceFixed(ringObj, chipRect.anchoredPosition.x - pad, top - pad,
                    w + pad * 2f, h + pad * 2f);
            }
            var ring = ringObj.GetComponent<Image>();
            ring.sprite = chipBlankSprite;
            ring.preserveAspect = true;
            ring.color = MiniGameUiStyle.Gold;
            ring.raycastTarget = false;
            ringObj.SetActive(false);
            _betChipRings[amount] = ring;
        }

        private static Color ChipColor(int amount)
        {
            if (amount <= 10) return new Color(0.29f, 0.44f, 0.65f, 1f);
            if (amount <= 25) return new Color(0.72f, 0.25f, 0.23f, 1f);
            if (amount <= 50) return new Color(0.25f, 0.48f, 0.32f, 1f);
            if (amount <= 100) return new Color(0.13f, 0.15f, 0.19f, 1f);
            return new Color(0.55f, 0.32f, 0.66f, 1f);
        }

        private float MakeChipButton(Transform parent, string name, string label, float x, Color color, int amount, Action onClick)
        {
            const float size = 44f;
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            MiniGameUiStyle.PlaceFixed(obj, x, 0f, size, size);
            var image = obj.GetComponent<Image>();
            if (chipBlankSprite != null)
            {
                image.sprite = chipBlankSprite;
                image.preserveAspect = true;
                image.color = color;
            }
            else
            {
                image.color = color;
            }
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f),
                pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            obj.AddComponent<Theme.UiButtonHover>();
            UiPressPop.Attach(button);
            TextMeshProUGUI text = MiniGameUiStyle.CreateText(obj.transform, "Label", label,
                MiniGameHostLayout.ChipFontSize, MiniGameUiStyle.Text);
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.enableAutoSizing = false;
            text.fontSize = MiniGameHostLayout.ChipFontSize;
            text.fontSizeMin = MiniGameHostLayout.ChipFontSize;
            text.fontSizeMax = MiniGameHostLayout.ChipFontSize;
            MiniGameUiStyle.Stretch(text.rectTransform, 1f, 1f);
            if (onClick != null) button.onClick.AddListener(delegate { onClick(); });
            CreateChipRing(amount, obj.transform);
            return x + size;
        }

        private float MakeStepButton(Transform parent, string name, string label, float x, Action onClick)
        {
            const float width = 38f;
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            obj.transform.SetParent(parent, false);
            MiniGameUiStyle.PlaceFixed(obj, x, 1f, width, 42f);
            var image = obj.GetComponent<Image>();
            image.color = MiniGameUiStyle.Row;
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(MiniGameUiStyle.GoldBorder.r, MiniGameUiStyle.GoldBorder.g,
                MiniGameUiStyle.GoldBorder.b, 0.7f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            UiPressPop.Attach(button);
            TextMeshProUGUI text = MiniGameUiStyle.CreateText(obj.transform, "Label", label, MiniGameHostLayout.StepFontSize,
                MiniGameUiStyle.Text);
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            MiniGameUiStyle.Stretch(text.rectTransform, 0f, 0f);
            if (onClick != null) button.onClick.AddListener(delegate { onClick(); });
            return x + width;
        }

        // ---------------------------------------------------------------- ortak kurulum

        private GameObject FindOrCreateRoot(string name)
        {
            Transform found = _visualRoot != null ? _visualRoot.Find(name) : null;
            if (found != null) return found.gameObject;
            var obj = new GameObject(name, typeof(RectTransform));
            obj.transform.SetParent(_visualRoot, false);
            MiniGameUiStyle.Stretch(obj.GetComponent<RectTransform>(), 0f, 0f);
            return obj;
        }

        private static void CollectSlots(Transform row, List<CardSlot> slots)
        {
            slots.Clear();
            if (row == null) return;
            for (int i = 0; i < row.childCount; i++)
            {
                Transform child = row.GetChild(i);
                var slot = new CardSlot();
                slot.Root = child.gameObject;
                slot.Image = child.GetComponent<Image>();
                slot.Outline = child.GetComponent<Outline>();
                slot.Label = UiLookup.FindText(child, "CardLabel");
                slots.Add(slot);
            }
        }
    }

    /// <summary>
    /// P11A 4x2 VFX sayfalarını (8 kare) tek seferlik oynatan hafif UI oynatıcı.
    /// Kareler SceneBuilder tarafından dilim sprite'ları olarak atanır; boşsa no-op.
    /// </summary>
    public class MiniGameSheetFx : MonoBehaviour
    {
        private Image _image;
        private Sprite[] _frames;
        private float _duration = 0.6f;
        private float _elapsed;
        private bool _playing;

        public bool IsPlaying { get { return _playing; } }

        public void Play(Sprite[] frames, float duration)
        {
            if (frames == null || frames.Length == 0) return;
            if (_image == null) _image = GetComponent<Image>();
            if (_image == null) return;
            _frames = frames;
            _duration = Mathf.Max(0.05f, duration);
            _elapsed = 0f;
            _playing = true;
            Apply(0f);
        }

        public void Stop()
        {
            _playing = false;
            if (_image != null) _image.enabled = false;
        }

        private void Update()
        {
            if (!_playing) return;
            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            Apply(t);
            if (t >= 1f)
            {
                _playing = false;
                if (_image != null) _image.enabled = false;
            }
        }

        private void Apply(float t)
        {
            if (_image == null || _frames == null || _frames.Length == 0) return;
            int index = Mathf.Min(_frames.Length - 1, Mathf.FloorToInt(t * _frames.Length));
            Sprite frame = _frames[index];
            if (frame == null) return;
            _image.enabled = true;
            _image.sprite = frame;
            _image.color = Color.white;
        }
    }
}
