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
        // RP-3 referans R-12/R-13/R-21: 1360x840 lacivert+altın modal,
        // üstte 4 oyun sekmesi, ortada illüstratif masa (VisualTableRoot),
        // altta sonuç şeridi + fiş rayı + aksiyon düğmeleri.
        private const float MiniGamePanelWidth = 1360f;
        private const float MiniGamePanelHeight = 840f;
        private static readonly Color ModalNavy = new Color32(0x1C, 0x2D, 0x3F, 0xFF);
        private static readonly Color ModalHeader = new Color32(0x16, 0x21, 0x32, 0xFF);
        private static readonly Color ModalRow = new Color32(0x2C, 0x39, 0x49, 0xFF);
        private static readonly Color ModalTextColor = new Color32(0xEA, 0xF0, 0xF4, 0xFF);
        private static readonly Color ModalMutedColor = new Color32(0xA9, 0xB7, 0xC4, 0xFF);
        private static readonly Color ModalGoldColor = new Color32(0xC9, 0xA4, 0x5C, 0xFF);
        private static readonly Color ModalGoldBright = new Color32(0xF6, 0xC3, 0x4E, 0xFF);
        private static readonly Color ModalSuccessColor = new Color32(0x4A, 0xB1, 0x6C, 0xFF);

        private static void BuildMiniGameHostPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<MiniGamePlayerHost>();
            Child(root, "HiLoView", typeof(RectTransform)).AddComponent<HiLoView>();
            Child(root, "RouletteView", typeof(RectTransform)).AddComponent<RouletteView>();
            Child(root, "SlotView", typeof(RectTransform)).AddComponent<SlotView>();
            Child(root, "BlackjackView", typeof(RectTransform)).AddComponent<BlackjackView>();

            // BUG-16: modal karartma + opak panel (plan yazilari sizmaz).
            AddModalDim(root);
            RectTransform panel = MakeMiniGamePanel(ctx, root);

            // --- Başlık şeridi ---
            TextMeshProUGUI title = MakeText(ctx, panel, "TitleText", "HI-LO MINI-GAME", 30f,
                TextAlignmentOptions.Center, false, ModalTextColor);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 2f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Ellipsis;
            title.enableAutoSizing = true;
            title.fontSizeMax = 30f;
            title.fontSizeMin = 18f;
            PlaceFixed(title.gameObject, 300f, 8f, 760f, 44f);

            MakeModalFlatButton(ctx, panel, "CloseButton", "X", 1296f, 10f, 48f, 40f, 22f,
                ModalRow, ModalTextColor, ModalGoldColor);

            TextMeshProUGUI cash = MakeText(ctx, panel, "CashText", "", 20f,
                TextAlignmentOptions.Left, false, ModalMutedColor);
            cash.fontStyle = FontStyles.Bold;
            PlaceFixed(cash.gameObject, 24f, 12f, 270f, 36f);

            // --- 4 oyun sekmesi (üstte, altın seçili) ---
            string[] kinds = { "KindHiLoButton", "KindRouletteButton", "KindSlotButton", "KindBlackjackButton" };
            string[] kindLabels = { "HI-LO", "ROULETTE", "SLOT", "BLACKJACK" };
            const float tabWidth = 180f;
            const float tabHeight = 44f;
            const float tabGap = 10f;
            float tabsStartX = (MiniGamePanelWidth - (kinds.Length * tabWidth + (kinds.Length - 1) * tabGap)) * 0.5f;
            for (int i = 0; i < kinds.Length; i++)
            {
                MakeModalFlatButton(ctx, panel, kinds[i], kindLabels[i],
                    tabsStartX + i * (tabWidth + tabGap), 64f, tabWidth, tabHeight, 19f,
                    ModalRow, ModalTextColor, ModalGoldColor);
            }

            // --- Görsel masa alanı ---
            var visualRoot = Child(panel, "VisualTableRoot", typeof(RectTransform));
            PlaceFixed(visualRoot, 24f, 116f, 1312f, 416f);
            var visuals = visualRoot.AddComponent<VisualMiniGameViews>();
            FillMiniGameVisualSprites(ctx, visuals);

            // --- Sonuç şeridi (balon altında kalmayan güvenli bant) ---
            var resultCard = Child(panel, "ResultBanner", typeof(RectTransform), typeof(Image), typeof(Outline));
            PlaceFixed(resultCard, 24f, 540f, 1312f, 44f);
            resultCard.GetComponent<Image>().color = ModalHeader;
            var resultOutline = resultCard.GetComponent<Outline>();
            resultOutline.effectDistance = new Vector2(1f, -1f);
            resultOutline.effectColor = new Color(ModalGoldColor.r, ModalGoldColor.g, ModalGoldColor.b, 0.45f);
            TextMeshProUGUI resultText = MakeText(ctx, resultCard.transform, "ResultText", "", 22f,
                TextAlignmentOptions.Center, false, ModalTextColor);
            resultText.fontStyle = FontStyles.Bold;
            resultText.textWrappingMode = TextWrappingModes.NoWrap;
            resultText.overflowMode = TextOverflowModes.Ellipsis;
            resultText.enableAutoSizing = true;
            resultText.fontSizeMax = 22f;
            resultText.fontSizeMin = 14f;
            var resultRect = resultText.rectTransform;
            resultRect.anchorMin = new Vector2(0f, 1f);
            resultRect.anchorMax = new Vector2(1f, 1f);
            resultRect.pivot = new Vector2(0.5f, 1f);
            resultRect.offsetMin = new Vector2(16f, -42f);
            resultRect.offsetMax = new Vector2(-16f, -2f);

            // --- Bahis rayı (fiş seçimi + mevcut bahis + SIT DOWN) ---
            var betRail = Child(panel, "BetRailCard", typeof(RectTransform), typeof(Image), typeof(Outline));
            PlaceFixed(betRail, 24f, 592f, 1312f, 54f);
            betRail.GetComponent<Image>().color = ModalHeader;
            var betOutline = betRail.GetComponent<Outline>();
            betOutline.effectDistance = new Vector2(1f, -1f);
            betOutline.effectColor = new Color(ModalGoldColor.r, ModalGoldColor.g, ModalGoldColor.b, 0.35f);

            TextMeshProUGUI betLabel = MakeText(ctx, betRail.transform, "BetLabel", "BET", 13f,
                TextAlignmentOptions.Left, false, ModalMutedColor);
            betLabel.fontStyle = FontStyles.Bold;
            betLabel.characterSpacing = 1.5f;
            PlaceFixed(betLabel.gameObject, 14f, 17f, 44f, 24f);

            TextMeshProUGUI betAmount = MakeText(ctx, betRail.transform, "BetAmountText", "$50", 24f,
                TextAlignmentOptions.Left, false, ModalGoldBright);
            betAmount.fontStyle = FontStyles.Bold;
            PlaceFixed(betAmount.gameObject, 56f, 8f, 112f, 38f);

            // 200x52 metin kutusu görsel olarak kaldırıldı: Bahis yalnızca fiş
            // rayından seçilir. Eski BetInput alanı değer taşıyıcı olarak
            // görünmez biçimde korunur (host.ParseBet buradan okur).
            BuildHiddenMiniGameInput(ctx, betRail.transform, "BetInput", "50", 0f, 0f);

            var chipsRoot = Child(betRail.transform, "BetChipsRoot", typeof(RectTransform));
            PlaceFixed(chipsRoot, 182f, 4f, 590f, 46f);

            TextMeshProUGUI maxBet = MakeText(ctx, betRail.transform, "MaxBetText", "Max $0", 15f,
                TextAlignmentOptions.Left, false, ModalMutedColor);
            PlaceFixed(maxBet.gameObject, 790f, 16f, 170f, 26f);

            Button startButton = MakeModalFlatButton(ctx, betRail.transform, "StartButton", "SIT DOWN",
                1118f, 4f, 182f, 46f, 20f, ModalSuccessColor, new Color32(0x14, 0x26, 0x1C, 0xFF), ModalSuccessColor);
            var startImage = startButton.GetComponent<Image>();
            Sprite greenSprite = FindSprite(ctx, "ui_button_green_a", "ui_rp3_button_green_a");
            if (greenSprite != null)
            {
                startImage.sprite = greenSprite;
                startImage.type = Image.Type.Sliced;
                startImage.color = Color.white;
            }
            var startLabel = UiLookup.FindText(startButton.transform, "Label");
            if (startLabel != null) startLabel.color = new Color32(0x1E, 0x2B, 0x3A, 0xFF);

            // --- Oturum aksiyon düğmeleri (host çalışma anında doldurur) ---
            var actionsRoot = Child(panel, "ActionsRoot", typeof(RectTransform));
            PlaceFixed(actionsRoot, 24f, 654f, 1312f, 56f);

            // --- Rulet: çuha üzerindeki hücreler gizli bet kodunu yazar ---
            var rouletteSection = Child(panel, "RouletteBetSection", typeof(RectTransform));
            PlaceFixed(rouletteSection, 0f, 0f, 10f, 10f);
            BuildHiddenMiniGameInput(ctx, rouletteSection.transform, "RouletteBetInput", "red", 0f, 0f);

            // Eski tablo metni görünmez kalır (host hâlâ yazar; erişilebilirlik
            // için mantıksal düğüm korunur).
            TextMeshProUGUI tableText = MakeText(ctx, panel, "TableText", "", 8f,
                TextAlignmentOptions.TopLeft, false, new Color(0f, 0f, 0f, 0f));
            tableText.raycastTarget = false;
            PlaceFixed(tableText.gameObject, 0f, 0f, 8f, 8f);

            FillMiniGameCardSprites(root.GetComponent<MiniGamePlayerHost>());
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
                disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f),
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
            tmp.fontSize = fontSize;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Min(12f, fontSize);
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.color = foreground;
            tmp.fontStyle = FontStyles.Bold;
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
            SetSerializedRef(visuals, "rouletteWheelSprite", FindSprite(ctx, "ui_roulette_wheel_ai_a"));
            SetSerializedRef(visuals, "rouletteFeltSprite", FindSprite(ctx, "ui_roulette_felt_a"));
            SetSerializedRef(visuals, "slotCabinetSprite", FindSprite(ctx, "ui_slot_cabinet_a"));
            SetSerializedRef(visuals, "hiLoFeltSprite", FindSprite(ctx, "ui_table_felt_hilo_a"));
            SetSerializedRef(visuals, "chipBlankSprite", FindSprite(ctx, "ui_rp3_chip_a"));
            var sprites = new List<UnityEngine.Object>();
            string atlasPath = ArtGeneratedFolder + "/ui_slot_symbols_a.png";
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(atlasPath);
            string[] names = { "slot_cherry", "slot_lemon", "slot_bell", "slot_bar", "slot_seven", "slot_diamond" };
            for (int i = 0; i < names.Length; i++)
            {
                Sprite found = null;
                if (assets != null)
                {
                    for (int a = 0; a < assets.Length; a++)
                    {
                        var sprite = assets[a] as Sprite;
                        if (sprite != null && sprite.name == names[i])
                        {
                            found = sprite;
                            break;
                        }
                    }
                }
                sprites.Add(found);
            }
            SetSerializedSpriteArray(visuals, "slotSymbolSprites", sprites);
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
            Sprite back = null;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                sprites.Add(sprite);
                if (sprite.name == "card_back") back = sprite;
            }
            sprites.Sort(delegate (UnityEngine.Object a, UnityEngine.Object b)
            {
                return string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
            // AI kart arkasi (840x1200) varsa Kenney 64px yerine onu kullan.
            var aiBack = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Generated/card_back_ai_a.png");
            if (aiBack != null) back = aiBack;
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
