#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HouseEdge.Core;
using HouseEdge.Core.Contracts;
using HouseEdge.Data;
using HouseEdge.Managers;
using HouseEdge.MiniGames;
using HouseEdge.Simulation;
using HouseEdge.UI;
using HouseEdge.UI.Theme;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace HouseEdge.Editor
{
    /// <summary>
    /// Sahne/prefab kurulumunu kodla yapan idempotent builder (menü:
    /// House Edge/Build/Rebuild All Scenes).
    /// </summary>
    public static partial class SceneBuilder
    {
        // RP-3 / FIX-1 (R-21 / R-13 / R-12): 1360x800 lacivert+altın modal.
        // Tüm dikdörtgenler MiniGameHostLayout'tan gelir; SceneBuilder ve
        // çalışma zamanı normalizasyonu aynı kaynağı paylaşır.
        private const float MiniGamePanelWidth = MiniGameHostLayout.PanelWidth;
        private const float MiniGamePanelHeight = MiniGameHostLayout.PanelHeight;
        private static readonly Color ModalNavy = UiTheme.Navy800;
        private static readonly Color ModalHeader = UiTheme.Navy900;
        private static readonly Color ModalRow = UiTheme.Navy700;
        private static readonly Color ModalTextColor = UiTheme.Light100;
        private static readonly Color ModalMutedColor = UiTheme.Light400;
        private static readonly Color ModalGoldColor = UiTheme.GoldBorder;
        private static readonly Color ModalGoldBright = UiTheme.Gold400;
        private static readonly Color ModalSuccessColor = UiTheme.Green500;

        private static UiLayoutRect LocalRect(UiLayoutRect local)
        {
            return MiniGameHostLayout.ToScreen(local);
        }

        private static void PlaceLocal(GameObject obj, UiLayoutRect local)
        {
            if (obj == null) return;
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(local.X, -local.Y);
            rect.sizeDelta = new Vector2(local.Width, local.Height);
        }

        private static void PlaceLocalRelative(GameObject obj, UiLayoutRect absLocal, UiLayoutRect parentAbsLocal)
        {
            PlaceLocal(obj, MiniGameHostLayout.RelativeTo(absLocal, parentAbsLocal));
        }

        private static void StyleMiniGameLabel(TextMeshProUGUI tmp, float fontSize, float minFontSize,
            TextAlignmentOptions alignment, FontStyles style, bool autoSize, bool overflowVisible)
        {
            if (tmp == null) return;
            tmp.fontSize = fontSize;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Min(minFontSize, fontSize);
            tmp.enableAutoSizing = autoSize;
            tmp.alignment = alignment;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = overflowVisible ? TextOverflowModes.Overflow : TextOverflowModes.Ellipsis;
            tmp.fontStyle = style;
            tmp.raycastTarget = false;
        }

        private static void BuildMiniGameHostPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<MiniGamePlayerHost>();
            Child(root, "HiLoView", typeof(RectTransform)).AddComponent<HiLoView>();
            Child(root, "RouletteView", typeof(RectTransform)).AddComponent<RouletteView>();
            Child(root, "SlotView", typeof(RectTransform)).AddComponent<SlotView>();
            Child(root, "BlackjackView", typeof(RectTransform)).AddComponent<BlackjackView>();

            // BUG-16: modal karartma + opak panel (plan yazıları sızmasın).
            AddModalDim(root);
            RectTransform panel = MakeMiniGamePanel(ctx, root);

            // --- Başlık bandı (çerçevenin altın iç çizgisinin altında; 18 px nefes) ---
            var headerBand = Child(panel, "HeaderBand", typeof(RectTransform), typeof(Image), typeof(Outline));
            PlaceLocal(headerBand, MiniGameHostLayout.HeaderBand);
            headerBand.GetComponent<Image>().color = ModalHeader;
            headerBand.GetComponent<Image>().raycastTarget = false;
            var bandOutline = headerBand.GetComponent<Outline>();
            bandOutline.effectDistance = new Vector2(1f, -1f);
            bandOutline.effectColor = new Color(ModalGoldColor.r, ModalGoldColor.g, ModalGoldColor.b, 0.30f);

            TextMeshProUGUI title = MakeText(ctx, panel, "TitleText", "HI-LO MINI-GAME",
                MiniGameHostLayout.TitleFontSize, TextAlignmentOptions.Center, false, ModalTextColor);
            title.characterSpacing = 1.5f;
            StyleMiniGameLabel(title, MiniGameHostLayout.TitleFontSize, MiniGameHostLayout.TitleFontSizeMin,
                TextAlignmentOptions.Center, FontStyles.Bold, true, true);
            PlaceLocal(title.gameObject, MiniGameHostLayout.Title);

            Button closeButton = MakeModalFlatButton(ctx, panel, "CloseButton", "X",
                MiniGameHostLayout.CloseButton.X, MiniGameHostLayout.CloseButton.Y,
                MiniGameHostLayout.CloseButton.Width, MiniGameHostLayout.CloseButton.Height,
                MiniGameHostLayout.CloseFontSize, ModalRow, ModalTextColor, ModalGoldColor);

            TextMeshProUGUI cash = MakeText(ctx, panel, "CashText", "", MiniGameHostLayout.CashFontSize,
                TextAlignmentOptions.Left, false, ModalMutedColor);
            cash.fontStyle = FontStyles.Bold;
            PlaceLocal(cash.gameObject, MiniGameHostLayout.Cash);

            // --- 4 oyun sekmesi (üstte; seçili altın) ---
            string[] kinds = { "KindHiLoButton", "KindRouletteButton", "KindSlotButton", "KindBlackjackButton" };
            string[] kindLabels = { "HI-LO", "ROULETTE", "SLOT", "BLACKJACK" };
            for (int i = 0; i < kinds.Length; i++)
            {
                UiLayoutRect tabRect = MiniGameHostLayout.TabRect(i);
                Button tab = MakeModalFlatButton(ctx, panel, kinds[i], kindLabels[i],
                    tabRect.X, tabRect.Y, tabRect.Width, tabRect.Height, MiniGameHostLayout.TabFontSize,
                    ModalRow, ModalTextColor, ModalGoldColor);
                TextMeshProUGUI tabLabel = UiLookup.FindText(tab.transform, "Label");
                StyleMiniGameLabel(tabLabel, MiniGameHostLayout.TabFontSize, MiniGameHostLayout.TabFontSize,
                    TextAlignmentOptions.Center, FontStyles.Bold, false, true);
                if (tabLabel != null) tabLabel.characterSpacing = 1.0f;
                UiLookup.SetText(tabLabel, kindLabels[i]);
            }

            // --- Görsel masa alanı ---
            var visualRoot = Child(panel, "VisualTableRoot", typeof(RectTransform));
            PlaceLocal(visualRoot, MiniGameHostLayout.VisualTable);
            var visuals = visualRoot.AddComponent<VisualMiniGameViews>();
            FillMiniGameVisualSprites(ctx, visuals);

            // --- Sonuç şeridi (güvenli bant; metin tam görünür) ---
            var resultCard = Child(panel, "ResultBanner", typeof(RectTransform), typeof(Image), typeof(Outline));
            PlaceLocal(resultCard, MiniGameHostLayout.ResultBanner);
            resultCard.GetComponent<Image>().color = ModalHeader;
            resultCard.GetComponent<Image>().raycastTarget = false;
            var resultOutline = resultCard.GetComponent<Outline>();
            resultOutline.effectDistance = new Vector2(1f, -1f);
            resultOutline.effectColor = new Color(ModalGoldColor.r, ModalGoldColor.g, ModalGoldColor.b, 0.45f);
            TextMeshProUGUI resultText = MakeText(ctx, resultCard.transform, "ResultText", "",
                MiniGameHostLayout.ResultFontSize, TextAlignmentOptions.Center, false, ModalTextColor);
            StyleMiniGameLabel(resultText, MiniGameHostLayout.ResultFontSize, MiniGameHostLayout.ResultFontSizeMin,
                TextAlignmentOptions.Center, FontStyles.Bold, true, false);
            var resultRect = resultText.rectTransform;
            resultRect.anchorMin = Vector2.zero;
            resultRect.anchorMax = Vector2.one;
            resultRect.offsetMin = new Vector2(16f, 2f);
            resultRect.offsetMax = new Vector2(-16f, -2f);

            // --- Bahis rayı (fiş seçimi + mevcut bahis + SIT DOWN) ---
            var betRail = Child(panel, "BetRailCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            PlaceLocal(betRail, MiniGameHostLayout.BetRail);
            betRail.GetComponent<Image>().color = ModalHeader;
            betRail.GetComponent<Image>().raycastTarget = false;
            var betOutline = betRail.GetComponent<Outline>();
            betOutline.effectDistance = new Vector2(1f, -1f);
            betOutline.effectColor = new Color(ModalGoldColor.r, ModalGoldColor.g, ModalGoldColor.b, 0.35f);

            TextMeshProUGUI betLabel = MakeText(ctx, betRail.transform, "BetLabel", "BET",
                MiniGameHostLayout.BetLabelFontSize, TextAlignmentOptions.Left, false, ModalMutedColor);
            betLabel.fontStyle = FontStyles.Bold;
            betLabel.characterSpacing = 1.2f;
            StyleMiniGameLabel(betLabel, MiniGameHostLayout.BetLabelFontSize, 18f,
                TextAlignmentOptions.Left, FontStyles.Bold, true, false);
            PlaceLocalRelative(betLabel.gameObject, MiniGameHostLayout.BetLabel, MiniGameHostLayout.BetRail);

            TextMeshProUGUI betAmount = MakeText(ctx, betRail.transform, "BetAmountText", "$50",
                MiniGameHostLayout.BetAmountFontSize, TextAlignmentOptions.Left, false, ModalGoldBright);
            betAmount.fontStyle = FontStyles.Bold;
            StyleMiniGameLabel(betAmount, MiniGameHostLayout.BetAmountFontSize, 18f,
                TextAlignmentOptions.Left, FontStyles.Bold, true, false);
            PlaceLocalRelative(betAmount.gameObject, MiniGameHostLayout.BetAmount, MiniGameHostLayout.BetRail);

            // 200x52 metin kutusu görsel olarak kaldırıldı: Bahis yalnızca fiş
            // rayından seçilir. Eski BetInput alanı değer taşıyıcı olarak
            // görünmez biçimde korunur (host.ParseBet buradan okur).
            BuildHiddenMiniGameInput(ctx, betRail.transform, "BetInput", "50", 0f, 0f);

            var chipsRoot = Child(betRail.transform, "BetChipsRoot", typeof(RectTransform));
            PlaceLocalRelative(chipsRoot, MiniGameHostLayout.BetChipsRoot, MiniGameHostLayout.BetRail);

            TextMeshProUGUI maxBet = MakeText(ctx, betRail.transform, "MaxBetText", "Max $0",
                MiniGameHostLayout.MaxBetFontSize, TextAlignmentOptions.Left, false, ModalMutedColor);
            maxBet.fontStyle = FontStyles.Bold;
            StyleMiniGameLabel(maxBet, MiniGameHostLayout.MaxBetFontSize, 18f,
                TextAlignmentOptions.Left, FontStyles.Bold, true, false);
            PlaceLocalRelative(maxBet.gameObject, MiniGameHostLayout.MaxBet, MiniGameHostLayout.BetRail);

            UiLayoutRect startLocal = MiniGameHostLayout.RelativeTo(
                MiniGameHostLayout.StartButton, MiniGameHostLayout.BetRail);
            Button startButton = MakeModalFlatButton(ctx, betRail.transform, "StartButton", "SIT DOWN",
                startLocal.X, startLocal.Y, startLocal.Width, startLocal.Height,
                MiniGameHostLayout.StartFontSize, ModalSuccessColor, new Color32(0x14, 0x26, 0x1C, 0xFF), ModalSuccessColor);
            var startImage = startButton.GetComponent<Image>();
            Sprite greenSprite = FindSprite(ctx, "ui_button_green_a", "ui_rp3_button_green_a");
            if (greenSprite != null)
            {
                startImage.sprite = greenSprite;
                startImage.type = Image.Type.Sliced;
                startImage.color = Color.white;
            }
            var startLabel = UiLookup.FindText(startButton.transform, "Label");
            if (startLabel != null)
            {
                startLabel.color = new Color32(0x1E, 0x2B, 0x3A, 0xFF);
                StyleMiniGameLabel(startLabel, MiniGameHostLayout.StartFontSize, MiniGameHostLayout.StartFontSizeMin,
                    TextAlignmentOptions.Center, FontStyles.Bold, true, false);
            }

            // --- Oturum aksiyon düğmeleri (host çalışma anında doldurur) ---
            var actionsRoot = Child(panel, "ActionsRoot", typeof(RectTransform));
            PlaceLocal(actionsRoot, MiniGameHostLayout.ActionsRoot);

            // --- Rulet: çuha üzerindeki hücreler gizli bet kodunu yazar ---
            var rouletteSection = Child(panel, "RouletteBetSection", typeof(RectTransform));
            PlaceLocal(rouletteSection, new UiLayoutRect(0f, 0f, 10f, 10f));
            BuildHiddenMiniGameInput(ctx, rouletteSection.transform, "RouletteBetInput", "red", 0f, 0f);

            // Eski tablo metni görünmez kalır (host hâlâ yazar; erişilebilirlik
            // için mantıksal düğüm korunur).
            TextMeshProUGUI tableText = MakeText(ctx, panel, "TableText", "", 18f,
                TextAlignmentOptions.TopLeft, false, new Color(0f, 0f, 0f, 0f));
            tableText.raycastTarget = false;
            PlaceLocal(tableText.gameObject, new UiLayoutRect(0f, 0f, 8f, 8f));
            tableText.gameObject.SetActive(false);

            FillMiniGameCardSprites(root.GetComponent<MiniGamePlayerHost>());
            // FIX-6 / BUG-R7-01: host prefabı varsayılan olarak KAPALI kaydedilir;
            // yalnız MiniGamePlayerHost.Open() (Venue + Open + koltuk) aktifleştirir.
            root.gameObject.SetActive(false);
        }

        private static RectTransform MakeMiniGamePanel(BuilderContext ctx, Transform root)
        {
            var obj = Child(root, "MiniGamePanel", typeof(RectTransform), typeof(Image), typeof(Outline));
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(MiniGamePanelWidth, MiniGamePanelHeight);
            var image = obj.GetComponent<Image>();
            Sprite navy = FindSprite(ctx, "ui_panel_frame_ai_dark");
            if (navy != null)
            {
                image.sprite = navy;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = ModalNavy;
            }
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = new Vector2(2f, -2f);
            outline.effectColor = new Color(ModalGoldColor.r, ModalGoldColor.g, ModalGoldColor.b, 0.85f);
            return rect;
        }

        private static Button MakeModalFlatButton(BuilderContext ctx, Transform parent, string name, string label,
            float x, float y, float width, float height, float fontSize, Color background, Color foreground,
            Color outlineColor)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            PlaceFixed(obj, x, y, width, height);
            var image = obj.GetComponent<Image>();
            image.color = background;
            var outline = obj.GetComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(outlineColor.r, outlineColor.g, outlineColor.b, 0.75f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f),
                pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.72f, 0.72f, 0.72f, 0.85f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            obj.AddComponent<UiButtonHover>();
            var labelObj = Child(obj.transform, "Label", typeof(RectTransform));
            var rect = labelObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(6f, 2f);
            rect.offsetMax = new Vector2(-6f, -2f);
            var tmp = labelObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.color = foreground;
            StyleMiniGameLabel(tmp, fontSize, Mathf.Min(18f, fontSize), TextAlignmentOptions.Center,
                FontStyles.Bold, true, false);
            if (ctx.BodyFont != null)
            {
                tmp.font = ctx.BodyFont;
                if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material;
            }
            return button;
        }

        private static void BuildHiddenMiniGameInput(BuilderContext ctx, Transform parent, string name,
            string initialText, float x, float y)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            PlaceFixed(obj, x, y, 10f, 10f);
            var image = obj.GetComponent<Image>();
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = false;
            var input = obj.AddComponent<TMP_InputField>();
            input.text = initialText;
            var textObj = Child(obj.transform, "Text", typeof(RectTransform));
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 10f;
            tmp.color = new Color(0f, 0f, 0f, 0f);
            tmp.raycastTarget = false;
            if (ctx.BodyFont != null) { tmp.font = ctx.BodyFont; if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material; }
            input.textComponent = tmp;
        }

        private static void FillMiniGameVisualSprites(BuilderContext ctx, VisualMiniGameViews visuals)
        {
            if (visuals == null) return;
            // P11A tabanları öncelikli; teslim yoksa eski UI sprite'larına düşer.
            SetSerializedRef(visuals, "rouletteWheelSprite",
                FindSprite(ctx, "mg_roulette_wheel_base_a", "ui_roulette_wheel_ai_a"));
            SetSerializedRef(visuals, "rouletteFeltSprite",
                FindSprite(ctx, "mg_roulette_felt_table_a", "ui_roulette_felt_a"));
            SetSerializedRef(visuals, "slotCabinetSprite",
                FindSprite(ctx, "mg_slot_cabinet_body_a", "ui_slot_cabinet_a"));
            SetSerializedRef(visuals, "hiLoFeltSprite", FindSprite(ctx, "ui_table_felt_hilo_a"));
            SetSerializedRef(visuals, "chipBlankSprite", FindSprite(ctx, "ui_rp3_chip_a"));
            // FIX-15: seçili rulet bahis hücresinin altın kapsülü (9-slice pill).
            SetSerializedRef(visuals, "roulettePillSprite", FindSprite(ctx, "ui_pill_bg_a"));

            // P11A rulet parçaları (top, işaretçi, göbek).
            SetSerializedRef(visuals, "rouletteHubSprite", FindSprite(ctx, "mg_roulette_hub_a"));
            SetSerializedRef(visuals, "rouletteBallArtSprite", FindSprite(ctx, "mg_roulette_ball_a"));
            SetSerializedRef(visuals, "roulettePointerSprite", FindSprite(ctx, "mg_roulette_pointer_a"));

            // P10 kabuk + amblemler + P11A oyun içi arka planlar.
            SetSerializedRef(visuals, "shellBackgroundSprite", FindSprite(ctx, MiniGameVisualPlanner.ShellBackgroundSpriteKey));
            SetSerializedRef(visuals, "marqueeFrameSprite", FindSprite(ctx, MiniGameVisualPlanner.MarqueePanelFrameSpriteKey));
            var emblems = new List<UnityEngine.Object>();
            var backdrops = new List<UnityEngine.Object>();
            for (int i = 0; i < 4; i++)
            {
                emblems.Add(FindSprite(ctx, MiniGameVisualPlanner.EmblemSpriteKeys[i]));
                string backdropKey = MiniGameVisualPlanner.KindBackdropSpriteKeys[i];
                backdrops.Add(string.IsNullOrEmpty(backdropKey) ? null : FindSprite(ctx, backdropKey));
            }
            SetSerializedSpriteArray(visuals, "emblemSprites", emblems);
            SetSerializedSpriteArray(visuals, "kindBackdropSprites", backdrops);

            // P11A ortak kazanç/kayıp VFX'leri (tek kare flash + 4x2 sayfa dilimleri).
            SetSerializedRef(visuals, "vfxWinFlashSprite", FindSprite(ctx, "mg_vfx_win_flash_a"));
            SetSerializedRef(visuals, "vfxLossFlashSprite", FindSprite(ctx, "mg_vfx_loss_flash_a"));
            SetSerializedSpriteArray(visuals, "vfxConfettiSprites",
                LoadSheetSprites("mg_vfx_confetti_gold_sheet_a", MiniGameVisualPlanner.VfxConfettiFrameNames));
            SetSerializedSpriteArray(visuals, "vfxCoinBurstSprites",
                LoadSheetSprites("mg_vfx_coin_burst_sheet_a", MiniGameVisualPlanner.VfxCoinBurstFrameNames));
            SetSerializedSpriteArray(visuals, "vfxStarSprites",
                LoadSheetSprites("mg_vfx_star_sparkle_sheet_a", MiniGameVisualPlanner.VfxStarFrameNames));
            SetSerializedSpriteArray(visuals, "vfxChipSprites",
                LoadSheetSprites("mg_vfx_chip_scatter_sheet_a", MiniGameVisualPlanner.VfxChipFrameNames));

            // Slot sembolleri: yeni P11A sayfası (düz üst satır + madalyon alt satır), yoksa eski atlas.
            List<UnityEngine.Object> slotSymbols = LoadSheetSprites("mg_slot_symbols_sheet_a",
                MiniGameVisualPlanner.SlotSymbolSheetSliceNames);
            if (slotSymbols.Count == 0)
            {
                slotSymbols = LoadSheetSprites("ui_slot_symbols_a",
                    new[] { "slot_cherry", "slot_lemon", "slot_bell", "slot_bar", "slot_seven", "slot_diamond" });
            }
            SetSerializedSpriteArray(visuals, "slotSymbolSprites", slotSymbols);
            List<UnityEngine.Object> slotAltSymbols = LoadSheetSprites("mg_slot_symbols_sheet_a",
                MiniGameVisualPlanner.SlotSymbolAltSheetSliceNames);
            SetSerializedSpriteArray(visuals, "slotSymbolAltSprites", slotAltSymbols);
        }

        /// <summary>Çoklu sprite .meta dilimlerini ad sırasıyla yükler (eksik dilimde null).</summary>
        private static List<UnityEngine.Object> LoadSheetSprites(string sheetKey, string[] spriteNames)
        {
            var result = new List<UnityEngine.Object>();
            string path = ArtGeneratedFolder + "/" + sheetKey + ".png";
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int i = 0; i < spriteNames.Length; i++)
            {
                Sprite found = null;
                if (assets != null)
                {
                    for (int a = 0; a < assets.Length; a++)
                    {
                        var sprite = assets[a] as Sprite;
                        if (sprite != null && sprite.name == spriteNames[i])
                        {
                            found = sprite;
                            break;
                        }
                    }
                }
                result.Add(found);
            }
            return result;
        }

        // H-10: kart sprite'ları Art/Cards klasöründen host'un seri alanına yazılır
        // (çalışma anı sözlüğü prefab'da kaybolduğu için dizi kalıcı taşınır).
        private static void FillMiniGameCardSprites(MiniGamePlayerHost host)
        {
            if (host == null) return;
            const string cardsFolder = "Assets/_Project/Art/Cards";
            if (!AssetDatabase.IsValidFolder(cardsFolder))
            {
                Debug.LogWarning("[SceneBuilder] Kart klasörü yok: " + cardsFolder);
                return;
            }
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { cardsFolder });
            var sprites = new List<UnityEngine.Object>();
            var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            Sprite back = null;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                sprites.Add(sprite);
                seenPaths.Add(path);
                if (sprite.name == "card_back") back = sprite;
            }
            // FIX-21: FindAssets beklenmedik şekilde bir kartı atlarsa 52 kartın
            // tamamını dosya adıyla açıkça yükle (özellikle A/J/Q/K face kartları).
            var suits = new[] { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs };
            for (int s = 0; s < suits.Length; s++)
            {
                for (int rank = 1; rank <= 13; rank++)
                {
                    string fileName = MiniGameVisualPlanner.CardSpriteKey(rank, suits[s]);
                    string assetPath = cardsFolder + "/" + fileName + ".png";
                    if (seenPaths.Contains(assetPath)) continue;
                    var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                    if (sprite != null)
                    {
                        sprites.Add(sprite);
                        seenPaths.Add(assetPath);
                    }
                    else
                    {
                        Debug.LogWarning("[SceneBuilder] Kart sprite'ı yüklenemedi: " + assetPath);
                    }
                }
            }
            sprites.Sort(delegate (UnityEngine.Object a, UnityEngine.Object b)
            {
                return string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
            // P11A kart arkasi (512x720) -> eski AI kart arkasi -> Kenney yedek.
            var p11Back = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Generated/mg_card_back_a.png");
            var aiBack = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Generated/card_back_ai_a.png");
            if (p11Back != null) back = p11Back;
            else if (aiBack != null) back = aiBack;
            var serialized = new SerializedObject(host);
            SerializedProperty property = serialized.FindProperty("cardSprites");
            if (property == null)
            {
                Debug.LogWarning("[SceneBuilder] MiniGamePlayerHost.cardSprites alanı bulunamadı.");
                return;
            }
            property.arraySize = sprites.Count;
            for (int i = 0; i < sprites.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
            SerializedProperty backProperty = serialized.FindProperty("cardBackSprite");
            if (backProperty != null) backProperty.objectReferenceValue = back;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TextMeshProUGUI MakeInputText(BuilderContext ctx, Transform parent)
        {
            var obj = Child(parent, "Text", typeof(RectTransform));
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 4f);
            rect.offsetMax = new Vector2(-12f, -4f);
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 26f;
            tmp.color = TextColor;
            if (ctx.BodyFont != null) { tmp.font = ctx.BodyFont; if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material; }
            return tmp;
        }
    }
}
#endif
