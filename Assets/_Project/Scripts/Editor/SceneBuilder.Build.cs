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
        // GAMEART-2 (v3): sağda 560×872 sıcak krem karton PLAN paneli (üst 112,
        // alt 96; HUD altı 10 px nefes, alt aksiyon çubuğunun 8 px üstü), yumuşak
        // gölge + parşömen dokusu + altın köşe süsleri; hap sekmeler, pastel
        // vitrinli 236×208 kartlar, madalyonlu hazırlık/istatistik karoları.
        private const float BuildPanelWidth = 560f;
        private static float BuildPanelTopValue { get { return 112f; } }
        private const float BuildPanelBottom = 96f;
        private const float BuildBarWidth = HudLayout.BuildActionBarWidth;
        private const float BuildBarHeight = HudLayout.BuildActionBarHeight;
        private const float BuildBarBottom = HudLayout.BuildActionBarBottom;

        private static readonly Color BuildRibbonInk = new Color32(0x1E, 0x2B, 0x3A, 0xFF);
        private static readonly Color BuildSuccessGreen = new Color32(0x4A, 0xB1, 0x6C, 0xFF);

        private static TextMeshProUGUI MakePlanText(BuilderContext ctx, Transform parent, string name, string text,
            float size, TMP_FontAsset font, Color color, TextAlignmentOptions alignment)
        {
            var obj = Child(parent, name, typeof(RectTransform));
            var tmp = obj.AddComponent<TextMeshProUGUI>();
            tmp.text = text ?? "";
            tmp.fontSize = size;
            tmp.fontSizeMax = size;
            tmp.fontSizeMin = size;
            tmp.alignment = alignment;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            TMP_FontAsset chosen = font != null ? font : (ctx.BodyFont != null ? ctx.BodyFont : ctx.BodyRegularFont);
            if (chosen != null)
            {
                ApplyFont(tmp, chosen);
                if (chosen.material != null) tmp.fontSharedMaterial = chosen.material;
            }
            return tmp;
        }

        private static Button MakePlanPillButton(BuilderContext ctx, Transform parent, string name, string label,
            float fontSize, Color background, Color foreground, Color outlineColor)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            var image = obj.GetComponent<Image>();
            Sprite pill = FindSprite(ctx, "ui_plan_pill", "ui_pill_bg_a");
            if (pill != null)
            {
                image.sprite = pill;
                image.type = Image.Type.Sliced;
            }
            image.color = background;
            var shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.07f, 0.11f, 0.17f, 0.16f);
            shadow.effectDistance = new Vector2(0f, -2f);
            shadow.useGraphicAlpha = true;
            var outline = obj.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.effectColor = outlineColor;
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = UiTheme.ButtonNormalColor,
                highlightedColor = new Color(1.04f, 1.04f, 1.04f, 1f),
                pressedColor = new Color(0.94f, 0.94f, 0.94f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.72f, 0.72f, 0.70f, 0.80f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            obj.AddComponent<UiButtonHover>();
            TextMeshProUGUI tmp = MakePlanText(ctx, obj.transform, "Label", label, fontSize, ctx.BodyBoldFont,
                foreground, TextAlignmentOptions.Center);
            var rect = tmp.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(4f, 1f);
            rect.offsetMax = new Vector2(-4f, -1f);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Min(12f, fontSize);
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            return button;
        }

        private static void BuildPlanPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<PlanPanelController>();
            root.gameObject.AddComponent<BuildPanelController>();
            var catalogView = root.gameObject.AddComponent<BuildCatalogView>();

            var panel = PanelRoot(ctx, root, "PlanPanel", new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-16f - BuildPanelWidth, BuildPanelBottom), new Vector2(-16f, -BuildPanelTopValue));
            // Kök görseli saydam raycast kalkanıdır; kağıt, gölge ve parşömen
            // dokusu çocuk katmanlardır (gölge kağıdın ARKASINDA kalır).
            var panelRootImage = panel.GetComponent<Image>();
            panelRootImage.sprite = null;
            panelRootImage.color = new Color(0f, 0f, 0f, 0f);
            panelRootImage.raycastTarget = true;

            var panelShadowObj = Child(panel, "PanelShadow", typeof(RectTransform), typeof(Image));
            var panelShadowRect = panelShadowObj.GetComponent<RectTransform>();
            panelShadowRect.anchorMin = Vector2.zero;
            panelShadowRect.anchorMax = Vector2.one;
            panelShadowRect.offsetMin = new Vector2(-22f, -28f);
            panelShadowRect.offsetMax = new Vector2(22f, 20f);
            var panelShadowImage = panelShadowObj.GetComponent<Image>();
            Sprite shadowSprite = FindSprite(ctx, "ui_plan_panel_shadow");
            if (shadowSprite != null)
            {
                panelShadowImage.sprite = shadowSprite;
                panelShadowImage.type = Image.Type.Sliced;
                panelShadowImage.color = Color.white;
            }
            else
            {
                panelShadowImage.color = new Color(0f, 0f, 0f, 0f);
            }
            panelShadowImage.raycastTarget = false;

            var paperObj = Child(panel, "PanelPaper", typeof(RectTransform), typeof(Image));
            var paperRect = paperObj.GetComponent<RectTransform>();
            paperRect.anchorMin = Vector2.zero;
            paperRect.anchorMax = Vector2.one;
            paperRect.offsetMin = Vector2.zero;
            paperRect.offsetMax = Vector2.zero;
            var paperImage = paperObj.GetComponent<Image>();
            Sprite paperSprite = FindSprite(ctx, "ui_plan_panel_paper");
            if (paperSprite != null)
            {
                paperImage.sprite = paperSprite;
                paperImage.type = Image.Type.Sliced;
                paperImage.color = Color.white;
            }
            else
            {
                paperImage.sprite = FindSprite(ctx, UiTheme.PanelSpriteKey);
                paperImage.type = Image.Type.Sliced;
                paperImage.color = PlanPanelSkin.PaperColor;
            }
            paperImage.raycastTarget = false;

            var grainObj = Child(panel, "PaperGrain", typeof(RectTransform), typeof(Image));
            var grainRect = grainObj.GetComponent<RectTransform>();
            grainRect.anchorMin = Vector2.zero;
            grainRect.anchorMax = Vector2.one;
            grainRect.offsetMin = new Vector2(2f, 2f);
            grainRect.offsetMax = new Vector2(-2f, -2f);
            var grainImage = grainObj.GetComponent<Image>();
            Sprite grainSprite = FindSprite(ctx, "ui_plan_parchment_512");
            if (grainSprite != null)
            {
                grainImage.sprite = grainSprite;
                grainImage.type = Image.Type.Tiled;
                grainImage.color = Color.white;
            }
            else
            {
                grainImage.enabled = false;
            }
            grainImage.raycastTarget = false;

            // Altın köşe süsleri + küçük pirinç vidalar (4 köşe).
            Sprite cornerSprite = FindSprite(ctx, "ui_plan_corner");
            if (cornerSprite != null)
            {
                CreatePlanCorner(panel, "CornerTL", cornerSprite, 6f, 6f, 0f);
                CreatePlanCorner(panel, "CornerTR", cornerSprite, BuildPanelWidth - 36f, 6f, -90f);
                CreatePlanCorner(panel, "CornerBL", cornerSprite, 6f, BuildCatalogRules.PanelHeight - 36f, 90f);
                CreatePlanCorner(panel, "CornerBR", cornerSprite, BuildPanelWidth - 36f,
                    BuildCatalogRules.PanelHeight - 36f, 180f);
            }

            // --- Başlık: altın madalyon + PLAN + küçük X + büyük altın OPEN NIGHT ---
            Sprite medalSprite = FindSprite(ctx, "ui_plan_medal_gold");
            var medalObj = Child(panel, "PlanMedal", typeof(RectTransform), typeof(Image));
            PlaceFixed(medalObj, 38f, 12f, 44f, 44f);
            var medalImage = medalObj.GetComponent<Image>();
            if (medalSprite != null)
            {
                medalImage.sprite = medalSprite;
                medalImage.color = Color.white;
            }
            else
            {
                medalImage.sprite = FindSprite(ctx, "ui_g_medallion_gold");
                medalImage.color = Color.white;
            }
            medalImage.raycastTarget = false;
            var medalIconObj = Child(medalObj.transform, "PlanMedalIcon", typeof(RectTransform), typeof(Image));
            var medalIconRect = medalIconObj.GetComponent<RectTransform>();
            medalIconRect.anchorMin = new Vector2(0.5f, 0.5f);
            medalIconRect.anchorMax = new Vector2(0.5f, 0.5f);
            medalIconRect.pivot = new Vector2(0.5f, 0.5f);
            medalIconRect.anchoredPosition = Vector2.zero;
            medalIconRect.sizeDelta = new Vector2(22f, 22f);
            var medalIconImage = medalIconObj.GetComponent<Image>();
            medalIconImage.preserveAspect = true;
            medalIconImage.color = PlanPanelSkin.Gold;
            medalIconImage.raycastTarget = false;

            TextMeshProUGUI title = MakePlanText(ctx, panel, "TitleText", "PLAN",
                BuildCatalogRules.HeaderTitleFontSize, ctx.BodyBoldFont, PlanPanelSkin.InkNavy, TextAlignmentOptions.Left);
            title.characterSpacing = 2.5f;
            title.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceFixed(title.gameObject, 92f, 12f, 170f, 40f);

            const float openNightWidth = 200f;
            const float openNightHeight = 52f;
            // A11Y18-06: PLAN kapatma X 44×44 dokunma hedefi.
            float closeWidth = HudLayout.PlanCloseButtonWidth;
            float closeHeight = HudLayout.PlanCloseButtonHeight;
            float openNightLeft = BuildCatalogRules.PanelPadX + BuildCatalogRules.PanelInnerWidth - openNightWidth;
            float closeLeft = openNightLeft - 8f - closeWidth;
            Button closeButton = MakePlanPillButton(ctx, panel, "PlanCloseButton", "X", 16f,
                PlanPanelSkin.CloseSurface, PlanPanelSkin.InkNavy, new Color(0f, 0f, 0f, 0f));
            PlaceFixed(closeButton.gameObject, closeLeft, BuildCatalogRules.HeaderTop + (openNightHeight - closeHeight) * 0.5f,
                closeWidth, closeHeight);
            // C1: başlıkta daraltma düğmesi (»), kapatma X'inin solunda 44×44 hedef.
            Button collapseButton = MakePlanPillButton(ctx, panel, "PlanCollapseButton", "»", 16f,
                PlanPanelSkin.CloseSurface, PlanPanelSkin.InkNavy, new Color(0f, 0f, 0f, 0f));
            PlaceFixed(collapseButton.gameObject, closeLeft - 8f - closeWidth,
                BuildCatalogRules.HeaderTop + (openNightHeight - closeHeight) * 0.5f,
                closeWidth, closeHeight);

            var openObj = Child(panel, "OpenNightButton", typeof(RectTransform), typeof(Image), typeof(Button));
            PlaceFixed(openObj, openNightLeft, BuildCatalogRules.HeaderTop, openNightWidth, openNightHeight);
            var openImage = openObj.GetComponent<Image>();
            Sprite goldButtonSprite = FindSprite(ctx, "ui_plan_button_gold", "ui_button_ai_a");
            if (goldButtonSprite != null)
            {
                openImage.sprite = goldButtonSprite;
                openImage.type = Image.Type.Sliced;
                openImage.color = Color.white;
            }
            else
            {
                openImage.color = PlanPanelSkin.Gold;
            }
            var openButton = openObj.GetComponent<Button>();
            openButton.targetGraphic = openImage;
            openButton.transition = Button.Transition.ColorTint;
            openButton.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.04f, 1.04f, 1.04f, 1f),
                pressedColor = new Color(0.94f, 0.94f, 0.94f, 1f),
                selectedColor = Color.white,
                // HCI18-19: hazırlık eksikken OPEN NIGHT belirgin pasif (soluk gri-altın, yarı saydam).
                disabledColor = new Color(0.58f, 0.60f, 0.58f, 0.55f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            openObj.AddComponent<UiCardLift>();
            Sprite playSprite = FindSprite(ctx, "ui_g_icon_play");
            var playObj = Child(openObj.transform, "PlayIcon", typeof(RectTransform), typeof(Image));
            PlaceFixed(playObj, 38f, (openNightHeight - 18f) * 0.5f, 18f, 18f);
            var playImage = playObj.GetComponent<Image>();
            playImage.sprite = playSprite;
            playImage.preserveAspect = true;
            playImage.color = PlanPanelSkin.OpenNightInk;
            playImage.raycastTarget = false;
            TextMeshProUGUI openLabel = MakePlanText(ctx, openObj.transform, "Label", "OPEN NIGHT",
                BuildCatalogRules.OpenNightFontSize, ctx.BodyBoldFont, PlanPanelSkin.OpenNightInk,
                TextAlignmentOptions.Left);
            openLabel.characterSpacing = 0.6f;
            openLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceFixed(openLabel.gameObject, 62f, 0f, 132f, openNightHeight);

            // --- Durum bölgesi (kutu değil, doğrudan kağıt üzerinde) ---
            var statusObj = Child(panel, "StatusCard", typeof(RectTransform));
            PlaceFixed(statusObj, BuildCatalogRules.PanelPadX, BuildCatalogRules.StatusTop,
                BuildCatalogRules.PanelInnerWidth, BuildCatalogRules.StatusHeight);

            // "READY TO OPEN?" mini başlığı + altın nokta
            var headingDot = Child(statusObj.transform, "ReadinessHeadingDot", typeof(RectTransform), typeof(Image));
            PlaceFixed(headingDot, 1f, 6f, 8f, 8f);
            Sprite pillSprite = FindSprite(ctx, "ui_plan_pill");
            var headingDotImage = headingDot.GetComponent<Image>();
            if (pillSprite != null)
            {
                headingDotImage.sprite = pillSprite;
                headingDotImage.type = Image.Type.Sliced;
            }
            headingDotImage.color = PlanPanelSkin.Gold;
            headingDotImage.raycastTarget = false;
            TextMeshProUGUI heading = MakePlanText(ctx, statusObj.transform, "ReadinessHeading",
                "READY TO OPEN?", BuildCatalogRules.ReadinessHeadingFontSize, ctx.BodyBoldFont,
                PlanPanelSkin.InkNavy, TextAlignmentOptions.Left);
            heading.characterSpacing = 1.4f;
            // HCI18-19: başlık hazır değilken somut engeli yazar ("NOT READY · Assign a dealer first").
            heading.enableAutoSizing = true;
            heading.fontSizeMax = BuildCatalogRules.ReadinessHeadingFontSize;
            heading.fontSizeMin = 16f;
            heading.textWrappingMode = TextWrappingModes.NoWrap;
            heading.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(heading.gameObject, 15f, BuildCatalogRules.ReadinessHeadingTop,
                BuildCatalogRules.PanelInnerWidth - 15f, BuildCatalogRules.ReadinessHeadingHeight);

            // Hazırlık karoları (2 sütun × 3 satır): yumuşak renkli karo + madalyon + 15 Bold metin
            Sprite tileSprite = FindSprite(ctx, "ui_plan_tile", "ui_plan_pill");
            for (int i = 0; i < BuildCatalogRules.ReadinessChipCount; i++)
            {
                float chipX;
                float chipY;
                BuildCatalogRules.ReadinessChipOffset(i, out chipX, out chipY);
                bool initialOk = i == 0 || i == 1 || i == 4;
                var chip = Child(statusObj.transform, "ReadinessChip" + (i + 1), typeof(RectTransform), typeof(Image));
                PlaceFixed(chip, chipX, chipY, BuildCatalogRules.ChipWidth, BuildCatalogRules.ChipHeight);
                var chipImage = chip.GetComponent<Image>();
                if (tileSprite != null)
                {
                    chipImage.sprite = tileSprite;
                    chipImage.type = Image.Type.Sliced;
                }
                chipImage.color = PlanPanelSkin.ReadinessTileColor(initialOk);
                chipImage.raycastTarget = false;
                var chipShadow = chip.AddComponent<Shadow>();
                chipShadow.effectColor = new Color(0.07f, 0.11f, 0.17f, 0.12f);
                chipShadow.effectDistance = new Vector2(0f, -1f);
                chipShadow.useGraphicAlpha = true;

                var medal = Child(chip.transform, "ChipMedal", typeof(RectTransform), typeof(Image));
                PlaceFixed(medal, BuildCatalogRules.ChipIconLeft,
                    (BuildCatalogRules.ChipHeight - BuildCatalogRules.ChipMedalSize) * 0.5f,
                    BuildCatalogRules.ChipMedalSize, BuildCatalogRules.ChipMedalSize);
                var medalImage2 = medal.GetComponent<Image>();
                medalImage2.color = PlanPanelSkin.ReadinessMedalColor(initialOk);
                medalImage2.raycastTarget = false;
                var icon = Child(medal.transform, "ChipIcon", typeof(RectTransform), typeof(Image));
                var iconRect = icon.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = Vector2.zero;
                iconRect.sizeDelta = new Vector2(BuildCatalogRules.ChipIconSize, BuildCatalogRules.ChipIconSize);
                var iconImage = icon.GetComponent<Image>();
                iconImage.preserveAspect = true;
                iconImage.color = Color.white;
                iconImage.raycastTarget = false;

                TextMeshProUGUI chipLabel = MakePlanText(ctx, chip.transform, "ChipLabel", "",
                    BuildCatalogRules.ChipLabelFontSize, ctx.BodyBoldFont, PlanPanelSkin.ReadinessInk,
                    TextAlignmentOptions.Left);
                chipLabel.enableAutoSizing = true;
                chipLabel.fontSizeMax = BuildCatalogRules.ChipLabelFontSize;
                chipLabel.fontSizeMin = BuildCatalogRules.CardTextMinSize;
                chipLabel.textWrappingMode = TextWrappingModes.NoWrap;
                chipLabel.overflowMode = TextOverflowModes.Ellipsis;
                chipLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceFixed(chipLabel.gameObject, BuildCatalogRules.ChipLabelLeft, 0f,
                    BuildCatalogRules.ChipWidth - BuildCatalogRules.ChipLabelLeft - 6f,
                    BuildCatalogRules.ChipHeight);
            }

            // Gece istatistik madalyonları (eşit 3 pastel karo)
            for (int i = 0; i < BuildCatalogRules.StatChipCount; i++)
            {
                float statX;
                float statY;
                float statWidth;
                BuildCatalogRules.StatChipRect(i, out statX, out statY, out statWidth);
                var stat = Child(statusObj.transform, "StatChip" + (i + 1), typeof(RectTransform), typeof(Image));
                PlaceFixed(stat, statX, statY, statWidth, BuildCatalogRules.StatChipHeight);
                var statImage = stat.GetComponent<Image>();
                if (tileSprite != null)
                {
                    statImage.sprite = tileSprite;
                    statImage.type = Image.Type.Sliced;
                }
                statImage.color = PlanPanelSkin.StatBackColor(i);
                statImage.raycastTarget = false;
                var statShadow = stat.AddComponent<Shadow>();
                statShadow.effectColor = new Color(0.07f, 0.11f, 0.17f, 0.10f);
                statShadow.effectDistance = new Vector2(0f, -1f);
                statShadow.useGraphicAlpha = true;

                var statMedal = Child(stat.transform, "ChipMedal", typeof(RectTransform), typeof(Image));
                PlaceFixed(statMedal, BuildCatalogRules.StatMedalLeft,
                    (BuildCatalogRules.StatChipHeight - BuildCatalogRules.StatMedalSize) * 0.5f,
                    BuildCatalogRules.StatMedalSize, BuildCatalogRules.StatMedalSize);
                var statMedalImage = statMedal.GetComponent<Image>();
                statMedalImage.color = PlanPanelSkin.StatMedalColor(i);
                statMedalImage.raycastTarget = false;
                var statIcon = Child(statMedal.transform, "ChipIcon", typeof(RectTransform), typeof(Image));
                var statIconRect = statIcon.GetComponent<RectTransform>();
                statIconRect.anchorMin = new Vector2(0.5f, 0.5f);
                statIconRect.anchorMax = new Vector2(0.5f, 0.5f);
                statIconRect.pivot = new Vector2(0.5f, 0.5f);
                statIconRect.anchoredPosition = Vector2.zero;
                statIconRect.sizeDelta = new Vector2(BuildCatalogRules.StatIconSize, BuildCatalogRules.StatIconSize);
                var statIconImage = statIcon.GetComponent<Image>();
                statIconImage.preserveAspect = true;
                statIconImage.color = Color.white;
                statIconImage.raycastTarget = false;

                TextMeshProUGUI statValue = MakePlanText(ctx, stat.transform, "ChipValue", "",
                    BuildCatalogRules.StatValueFontSize, ctx.BodyBoldFont, PlanPanelSkin.InkNavy,
                    TextAlignmentOptions.Left);
                statValue.enableAutoSizing = true;
                statValue.fontSizeMax = BuildCatalogRules.StatValueFontSize;
                statValue.fontSizeMin = BuildCatalogRules.CardTextMinSize;
                statValue.textWrappingMode = TextWrappingModes.NoWrap;
                statValue.overflowMode = TextOverflowModes.Ellipsis;
                PlaceFixed(statValue.gameObject, BuildCatalogRules.StatValueLeft, 2f,
                    statWidth - BuildCatalogRules.StatValueLeft - 4f, 22f);
                TextMeshProUGUI statLabel = MakePlanText(ctx, stat.transform, "ChipLabel",
                    PlanPanelSkin.StatLabel(i), BuildCatalogRules.StatLabelFontSize, ctx.BodySemiBoldFont,
                    PlanPanelSkin.StatLabelColor(i), TextAlignmentOptions.Left);
                statLabel.textWrappingMode = TextWrappingModes.NoWrap;
                PlaceFixed(statLabel.gameObject, BuildCatalogRules.StatValueLeft, 23f,
                    statWidth - BuildCatalogRules.StatValueLeft - 4f, 17f);
            }

            // HCI18-20: sabit gider dökümü (Rent + Wages + Electricity + Agreements) —
            // net tahminin altında tek satır, tek kaynak TonightEstimate.FixedExpenses.
            TextMeshProUGUI fixedCosts = MakePlanText(ctx, statusObj.transform, "FixedCostsText", "",
                BuildCatalogRules.FixedCostsFontSize, ctx.BodySemiBoldFont, PlanPanelSkin.InkMuted,
                TextAlignmentOptions.Left);
            fixedCosts.enableAutoSizing = true;
            fixedCosts.fontSizeMax = BuildCatalogRules.FixedCostsFontSize;
            fixedCosts.fontSizeMin = BuildCatalogRules.CardTextMinSize;
            fixedCosts.textWrappingMode = TextWrappingModes.NoWrap;
            fixedCosts.overflowMode = TextOverflowModes.Ellipsis;
            fixedCosts.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceFixed(fixedCosts.gameObject, 0f, BuildCatalogRules.FixedCostsTop,
                BuildCatalogRules.PanelInnerWidth, BuildCatalogRules.FixedCostsHeight);

            // Seçili eşya şeridi: yumuşak lacivert şerit + ikon + krem metin + altın çip
            var context = Child(statusObj.transform, "ContextRow", typeof(RectTransform), typeof(Image));
            PlaceFixed(context, 0f, BuildCatalogRules.ContextRowTop, BuildCatalogRules.PanelInnerWidth,
                BuildCatalogRules.ContextRowHeight);
            var contextImage = context.GetComponent<Image>();
            if (pillSprite != null)
            {
                contextImage.sprite = pillSprite;
                contextImage.type = Image.Type.Sliced;
            }
            contextImage.color = PlanPanelSkin.ContextStrip;
            contextImage.raycastTarget = false;
            var contextIcon = Child(context.transform, "ContextIcon", typeof(RectTransform), typeof(Image));
            PlaceFixed(contextIcon, BuildCatalogRules.ContextIconLeft,
                (BuildCatalogRules.ContextRowHeight - BuildCatalogRules.ContextIconSize) * 0.5f,
                BuildCatalogRules.ContextIconSize, BuildCatalogRules.ContextIconSize);
            var contextIconImage = contextIcon.GetComponent<Image>();
            contextIconImage.preserveAspect = true;
            contextIconImage.color = PlanPanelSkin.ContextText;
            contextIconImage.raycastTarget = false;
            TextMeshProUGUI contextText = MakePlanText(ctx, context.transform, "ContextText", "",
                BuildCatalogRules.ContextFontSize, ctx.BodySemiBoldFont, PlanPanelSkin.ContextText,
                TextAlignmentOptions.Left);
            contextText.enableAutoSizing = true;
            contextText.fontSizeMax = BuildCatalogRules.ContextFontSize;
            contextText.fontSizeMin = BuildCatalogRules.CardTextMinSize;
            contextText.textWrappingMode = TextWrappingModes.NoWrap;
            contextText.overflowMode = TextOverflowModes.Ellipsis;
            contextText.verticalAlignment = VerticalAlignmentOptions.Middle;
            // Genişliği PlanPanelController çip görünürlüğüne göre ayarlar.
            PlaceFixed(contextText.gameObject, BuildCatalogRules.ContextTextLeft, 0f,
                PlanPanelSkin.ContextTextWidth(BuildCatalogRules.PanelInnerWidth,
                    BuildCatalogRules.ContextChipWidth, BuildCatalogRules.ContextTextLeft),
                BuildCatalogRules.ContextRowHeight);
            var contextChip = Child(context.transform, "ContextChip", typeof(RectTransform), typeof(Image));
            PlaceFixed(contextChip, BuildCatalogRules.PanelInnerWidth - BuildCatalogRules.ContextChipWidth -
                BuildCatalogRules.ContextChipRight,
                (BuildCatalogRules.ContextRowHeight - BuildCatalogRules.ContextChipHeight) * 0.5f,
                BuildCatalogRules.ContextChipWidth, BuildCatalogRules.ContextChipHeight);
            var contextChipImage = contextChip.GetComponent<Image>();
            if (pillSprite != null)
            {
                contextChipImage.sprite = pillSprite;
                contextChipImage.type = Image.Type.Sliced;
            }
            contextChipImage.color = PlanPanelSkin.ContextChip;
            contextChipImage.raycastTarget = false;
            TextMeshProUGUI contextChipText = MakePlanText(ctx, contextChip.transform, "Label", "",
                BuildCatalogRules.ContextChipFontSize, ctx.BodyBoldFont, PlanPanelSkin.ContextChipInk,
                TextAlignmentOptions.Center);
            var contextChipTextRect = contextChipText.rectTransform;
            contextChipTextRect.anchorMin = Vector2.zero;
            contextChipTextRect.anchorMax = Vector2.one;
            contextChipTextRect.offsetMin = new Vector2(2f, 0f);
            contextChipTextRect.offsetMax = new Vector2(-2f, 0f);
            contextChipText.enableAutoSizing = true;
            contextChipText.fontSizeMax = BuildCatalogRules.ContextChipFontSize;
            contextChipText.fontSizeMin = BuildCatalogRules.CardTextMinSize;
            contextChipText.textWrappingMode = TextWrappingModes.NoWrap;
            contextChipText.overflowMode = TextOverflowModes.Ellipsis;
            contextChipText.alignment = TextAlignmentOptions.Center;
            contextChipText.verticalAlignment = VerticalAlignmentOptions.Middle;
            contextChip.SetActive(false);

            // Eski düz metin durum blokları (debug/smoke günlükleri aynı metni
            // okuyabilsin diye korunur) görünmez; panel artık rozetlerle konuşur.
            float statusFont = BuildCatalogRules.StatusFontSize;
            TextMeshProUGUI summary = MakePlanText(ctx, statusObj.transform, "SummaryText", "",
                BuildCatalogRules.SummaryFontSize, ctx.BodyRegularFont, UiTheme.Ink900, TextAlignmentOptions.TopLeft);
            summary.gameObject.SetActive(false);
            TextMeshProUGUI readiness = MakePlanText(ctx, statusObj.transform, "ReadinessText", "",
                statusFont, ctx.BodyRegularFont, UiTheme.Ink900, TextAlignmentOptions.TopLeft);
            ConfigureStatusBlock(readiness, statusFont);
            readiness.gameObject.SetActive(false);
            TextMeshProUGUI readiness2 = MakePlanText(ctx, statusObj.transform, "ReadinessText2", "",
                statusFont, ctx.BodyRegularFont, UiTheme.Ink900, TextAlignmentOptions.TopLeft);
            ConfigureStatusBlock(readiness2, statusFont);
            readiness2.gameObject.SetActive(false);
            TextMeshProUGUI estimate = MakePlanText(ctx, statusObj.transform, "TonightEstimateText", "",
                BuildCatalogRules.EstimateFontSize, ctx.BodyRegularFont, UiTheme.Ink900, TextAlignmentOptions.TopLeft);
            estimate.gameObject.SetActive(false);
            TextMeshProUGUI hint = MakePlanText(ctx, statusObj.transform, "PlacementHintText", "",
                BuildCatalogRules.HintFontSize, ctx.BodyRegularFont, UiTheme.DimTextColor, TextAlignmentOptions.TopLeft);
            hint.gameObject.SetActive(false);

            // --- Hap sekmeler: 5 ana (2 satır: 3 + 2, 44 px) + 5 alt (32 px) ---
            float tabGap = BuildCatalogRules.PrimaryTabGap;
            float row1Width = BuildCatalogRules.PrimaryRow1Width();
            float row1Top = BuildCatalogRules.PrimaryTabsTop;
            float row2Top = row1Top + BuildCatalogRules.PrimaryTabHeight + BuildCatalogRules.PrimaryRowGap;
            float primaryFont = BuildCatalogRules.PrimaryTabFontSize;
            MakeCatalogTab(ctx, panel, "TabGamesButton", "GAMES", BuildCatalogRules.PanelPadX, row1Top,
                row1Width, BuildCatalogRules.PrimaryTabHeight, primaryFont);
            MakeCatalogTab(ctx, panel, "TabComfortButton", "COMFORT",
                BuildCatalogRules.PanelPadX + row1Width + tabGap, row1Top,
                row1Width, BuildCatalogRules.PrimaryTabHeight, primaryFont);
            MakeCatalogTab(ctx, panel, "TabDecorButton", "DECOR",
                BuildCatalogRules.PanelPadX + 2f * (row1Width + tabGap), row1Top,
                row1Width, BuildCatalogRules.PrimaryTabHeight, primaryFont);
            float row2Width = BuildCatalogRules.PrimaryRow2Width();
            MakeCatalogTab(ctx, panel, "TabSecurityButton", "SECURITY", BuildCatalogRules.PanelPadX, row2Top,
                row2Width, BuildCatalogRules.PrimaryTabHeight, primaryFont);
            MakeCatalogTab(ctx, panel, "TabInfrastructureButton", "INFRASTRUCTURE",
                BuildCatalogRules.PanelPadX + row2Width + tabGap, row2Top,
                row2Width, BuildCatalogRules.PrimaryTabHeight, primaryFont);

            float secondaryTop = BuildCatalogRules.SecondaryTabsTop;
            float secondaryHeight = BuildCatalogRules.SecondaryTabHeight;
            float secondaryFont = BuildCatalogRules.SecondaryTabFontSize;
            string[] secondaryNames = { "TabRoomsButton", "TabRenovationButton", "TabStaffButton", "TabFinanceButton" };
            string[] secondaryLabels = { "ROOMS", "RENOVATE", "STAFF", "FINANCE" };
            for (int i = 0; i < secondaryNames.Length; i++)
            {
                float sx;
                float sw;
                BuildCatalogRules.SecondaryTabRect(i, out sx, out sw);
                MakeCatalogTab(ctx, panel, secondaryNames[i], secondaryLabels[i],
                    BuildCatalogRules.PanelPadX + sx, secondaryTop, sw, secondaryHeight, secondaryFont);
            }
            float mapX;
            float mapWidth;
            BuildCatalogRules.SecondaryTabRect(4, out mapX, out mapWidth);
            Button cityMapButton = MakeCatalogTab(ctx, panel, "CityMapButton", "CITY MAP",
                BuildCatalogRules.PanelPadX + mapX, secondaryTop, mapWidth, secondaryHeight, secondaryFont);
            if (cityMapButton != null) cityMapButton.name = "CityMapButton";

            // --- Kart ızgarası (viewport + mask + scroll) ---
            var viewportObj = Child(panel, "CatalogViewport", typeof(RectTransform), typeof(Image),
                typeof(RectMask2D), typeof(ScrollRect));
            // 4 px görsel taşma payı: üst sıradaki kartın hover kalkması/çerçevesi
            // maske tarafından kırpılmasın (içerik 484 px, viewport 492 px).
            float viewportPadX = BuildCatalogRules.PanelPadX - 4f;
            PlaceFixed(viewportObj, viewportPadX, BuildCatalogRules.ViewportTop,
                BuildCatalogRules.PanelInnerWidth + 8f, BuildCatalogRules.ViewportHeight);
            var viewportImage = viewportObj.GetComponent<Image>();
            viewportImage.color = new Color(0f, 0f, 0f, 0f);
            viewportImage.raycastTarget = false;
            var viewportRect = viewportObj.GetComponent<RectTransform>();

            var contentObj = Child(viewportObj.transform, "Content", typeof(RectTransform));
            var content = contentObj.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(4f, -BuildCatalogRules.ViewportHeight - 4f);
            content.offsetMax = new Vector2(-4f, -4f);

            var scroll = viewportObj.GetComponent<ScrollRect>();
            scroll.viewport = viewportRect;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            scroll.verticalNormalizedPosition = 1f;

            BuildCatalogScrollbar(panel, scroll);
            BuildCatalogSections(ctx, content);

            TextMeshProUGUI emptyText = MakePlanText(ctx, viewportObj.transform, "EmptyText",
                "No entries in this category.", 16f, ctx.BodySemiBoldFont, UiTheme.DimTextColor, TextAlignmentOptions.Center);
            emptyText.gameObject.SetActive(false);
            var emptyRect = emptyText.rectTransform;
            emptyRect.anchorMin = new Vector2(0f, 1f);
            emptyRect.anchorMax = new Vector2(1f, 1f);
            emptyRect.pivot = new Vector2(0.5f, 1f);
            emptyRect.offsetMin = new Vector2(0f, -60f);
            emptyRect.offsetMax = new Vector2(0f, -20f);

            // --- Alt satır: altın çerçeveli QUALITY çipi (sol) + krem CANCEL kapsülü (sağ) ---
            const float qualityWidth = 172f;
            const float cancelWidth = 140f;
            const float footerHeight = BuildCatalogRules.FooterHeight;
            Button qualityButton = MakePlanPillButton(ctx, panel, "QualityButton", "QUALITY: STANDARD",
                15f, PlanPanelSkin.FooterCream, PlanPanelSkin.GoldInk, PlanPanelSkin.GoldBorder);
            qualityButton.gameObject.name = "QualityButton";
            PlaceFixed(panel.transform.Find("QualityButton").gameObject, BuildCatalogRules.PanelPadX,
                BuildCatalogRules.FooterTop, qualityWidth, footerHeight);
            Outline qualityOutline = qualityButton.GetComponent<Outline>();
            if (qualityOutline != null)
            {
                qualityOutline.effectDistance = new Vector2(1.6f, -1.6f);
                qualityOutline.effectColor = PlanPanelSkin.GoldBorder;
            }
            Button cancelButton = MakePlanPillButton(ctx, panel, "CancelPlacementButton", "CANCEL",
                15f, PlanPanelSkin.FooterCream, PlanPanelSkin.InkNavy, new Color(0f, 0f, 0f, 0f));
            PlaceFixed(panel.transform.Find("CancelPlacementButton").gameObject,
                BuildCatalogRules.PanelPadX + BuildCatalogRules.PanelInnerWidth - cancelWidth,
                BuildCatalogRules.FooterTop, cancelWidth, footerHeight);

            // --- Sağ üst: küçük altın PLAN açma düğmesi (panel kapalıyken görünür) ---
            Button planToggle = MakeButton(ctx, root, "PlanToggleButton", "PLAN", 20f, ButtonVariant.Primary);
            PlaceTopRight(planToggle.gameObject, HudLayout.PlanToggleRight, HudLayout.PlanToggleTop,
                HudLayout.PlanToggleWidth, HudLayout.PlanToggleHeight);
            SetButtonLabelBold(planToggle.gameObject);

            // --- C1: sağ kenarda ince dikey PLAN sekmesi + OPEN NIGHT ---
            BuildPlanSideTab(ctx, root);

            // --- BUILD MODE kurdelesi (HUD altı, üst orta) ---
            BuildModeRibbon(ctx, root);

            // --- Alt aksiyon çubuğu (ROTATE/MOVE/SELL/ITEM UPKEEP ONLY/DONE) ---
            BuildActionBar(ctx, root);

            FillCatalogItemSprites(ctx, catalogView);
            FillCatalogPlanSprites(ctx, catalogView);
        }

        /// <summary>
        /// C1: panel daraltıldığında sağ kenarda kalan ince dikey sekme — dikey
        /// PLAN yazısı (tıklayınca paneli açar) + altta OPEN NIGHT düğmesi.
        /// PlanPanelController çalışma anında aynı adlarla bulup bağlar.
        /// </summary>
        private static void BuildPlanSideTab(BuilderContext ctx, Transform root)
        {
            var tabObj = Child(root, "PlanSideTab", typeof(RectTransform), typeof(Image),
                typeof(Button), typeof(CanvasGroup));
            var rect = tabObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-PlanPanelSkin.SideTabRightInset, 0f);
            rect.sizeDelta = new Vector2(PlanPanelSkin.SideTabWidth, PlanPanelSkin.SideTabHeight);

            var image = tabObj.GetComponent<Image>();
            Sprite pill = FindSprite(ctx, "ui_plan_pill", "ui_plan_tile", "ui_pill_bg_a");
            if (pill != null)
            {
                image.sprite = pill;
                image.type = Image.Type.Sliced;
                image.color = PlanPanelSkin.PaperColor;
            }
            else
            {
                image.color = PlanPanelSkin.PaperColor;
            }
            image.raycastTarget = true;
            var outline = tabObj.AddComponent<Outline>();
            outline.effectColor = PlanPanelSkin.GoldBorder;
            outline.effectDistance = new Vector2(2f, -2f);
            var shadow = tabObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.07f, 0.11f, 0.17f, 0.22f);
            shadow.effectDistance = new Vector2(-2f, -2f);
            shadow.useGraphicAlpha = true;

            var button = tabObj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.04f, 1.04f, 1.04f, 1f),
                pressedColor = new Color(0.94f, 0.94f, 0.94f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.72f, 0.72f, 0.70f, 0.80f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };

            TextMeshProUGUI label = MakePlanText(ctx, tabObj.transform, "Label", "P\nL\nA\nN",
                24f, ctx.BodyBoldFont, PlanPanelSkin.InkNavy, TextAlignmentOptions.Center);
            var labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0f, 0f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.offsetMin = new Vector2(2f,
                PlanPanelSkin.SideTabOpenHeight + PlanPanelSkin.SideTabOpenBottom + 4f);
            labelRect.offsetMax = new Vector2(-2f, -PlanPanelSkin.SideTabLabelTop);

            Button openButton = MakePlanPillButton(ctx, tabObj.transform, "OpenNightButton", "OPEN\nNIGHT",
                15f, PlanPanelSkin.Gold, PlanPanelSkin.OpenNightInk, PlanPanelSkin.GoldBorder);
            var openRect = openButton.GetComponent<RectTransform>();
            openRect.anchorMin = new Vector2(0.5f, 0f);
            openRect.anchorMax = new Vector2(0.5f, 0f);
            openRect.pivot = new Vector2(0.5f, 0f);
            openRect.anchoredPosition = new Vector2(0f, PlanPanelSkin.SideTabOpenBottom);
            openRect.sizeDelta = new Vector2(PlanPanelSkin.SideTabOpenWidth, PlanPanelSkin.SideTabOpenHeight);
        }

        private static void CreatePlanCorner(Transform panel, string name, Sprite sprite, float x, float y,
            float rotationZ)
        {
            var obj = Child(panel, name, typeof(RectTransform), typeof(Image));
            PlaceFixed(obj, x, y, 30f, 30f);
            obj.GetComponent<RectTransform>().localEulerAngles = new Vector3(0f, 0f, rotationZ);
            var image = obj.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = false;
        }

        private static void FillCatalogPlanSprites(BuilderContext ctx, BuildCatalogView view)
        {
            if (view == null) return;
            SetSerializedRef(view, "coinSprite", FindSprite(ctx, "ui_plan_coin"));
            SetSerializedRef(view, "itemShadowSprite", FindSprite(ctx, "ui_plan_item_shadow"));
            SetSerializedRef(view, "lockMedalSprite", FindSprite(ctx, "ui_plan_lock_medal"));
            SetSerializedRef(view, "cardBorderSprite", FindSprite(ctx, "ui_plan_card_border"));
            // INT-THEME (P12): PLAN v3 Theme kartı illüstrasyonları (3 tema; yoksa fallback).
            SetSerializedRef(view, "themeCardArtCoffeehouse",
                FindSprite(ctx, PlanPanelSkin.ThemeArtCoffeehouseKey));
            SetSerializedRef(view, "themeCardArtNeonClub",
                FindSprite(ctx, PlanPanelSkin.ThemeArtNeonClubKey));
            SetSerializedRef(view, "themeCardArtPalace",
                FindSprite(ctx, PlanPanelSkin.ThemeArtPalaceKey));
            // ART18-06: P13 Automatic / Retro Las Vegas kartları geldiğinde otomatik bağlanır;
            // dosya yoksa FindSprite null döner ve prosedürel önizleme fallback'i korunur.
            SetSerializedRef(view, "themeCardArtAutomatic",
                FindSprite(ctx, PlanPanelSkin.ThemeArtAutomaticKey));
            SetSerializedRef(view, "themeCardArtVegas",
                FindSprite(ctx, PlanPanelSkin.ThemeArtVegasKey));
        }

        private static void SetButtonLabelBold(GameObject buttonObject)
        {
            if (buttonObject == null) return;
            TextMeshProUGUI[] labels = buttonObject.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] != null) labels[i].fontStyle = FontStyles.Bold;
            }
        }

        private static void PlaceTopRight(GameObject obj, float right, float top, float width, float height)
        {
            if (obj == null) return;
            var rect = obj.GetComponent<RectTransform>();
            if (rect == null) return;
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-right, -top);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void ConfigureStatusBlock(TextMeshProUGUI text, float fontSize)
        {
            if (text == null) return;
            // FIX-11: durum kartı 2 sütun hazırlık listesi — 17 px, 3 satır, sıkı ama
            // okunur satır aralığı (lineSpacing 0); satırlar kısa tutulur.
            text.fontSize = fontSize;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = fontSize;
            text.enableAutoSizing = false;
            text.lineSpacing = 0f;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            text.verticalAlignment = VerticalAlignmentOptions.Top;
        }

        private static void BuildCatalogScrollbar(RectTransform panel, ScrollRect scroll)
        {
            var trackObj = Child(panel, "CatalogScrollbar", typeof(RectTransform), typeof(Image), typeof(Scrollbar));
            PlaceFixed(trackObj, BuildCatalogRules.PanelPadX + BuildCatalogRules.PanelInnerWidth + 5f,
                BuildCatalogRules.ViewportTop, 4f, BuildCatalogRules.ViewportHeight);
            var trackImage = trackObj.GetComponent<Image>();
            trackImage.color = new Color(UiTheme.DimTextColor.r, UiTheme.DimTextColor.g, UiTheme.DimTextColor.b, 0.22f);
            var trackRect = trackObj.GetComponent<RectTransform>();
            var scrollbar = trackObj.GetComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            var handleArea = Child(trackObj.transform, "SlidingArea", typeof(RectTransform));
            var areaRect = handleArea.GetComponent<RectTransform>();
            areaRect.anchorMin = Vector2.zero;
            areaRect.anchorMax = Vector2.one;
            areaRect.offsetMin = Vector2.zero;
            areaRect.offsetMax = Vector2.zero;

            var handle = Child(handleArea.transform, "Handle", typeof(RectTransform), typeof(Image));
            var handleImage = handle.GetComponent<Image>();
            handleImage.color = new Color(UiTheme.DimTextColor.r, UiTheme.DimTextColor.g, UiTheme.DimTextColor.b, 0.65f);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0f);
            handleRect.anchorMax = new Vector2(1f, 0f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.sizeDelta = new Vector2(0f, 120f);
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handleImage;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        private static void BuildCatalogSections(BuilderContext ctx, RectTransform content)
        {
            // BuildSection: ItemButtonsRoot / RoomButtonsRoot / RenovationButtonsRoot (+ CleanTrashButton)
            const float sectionWidth = BuildCatalogRules.PanelInnerWidth;
            var buildSection = MakeTopLeftRect(ctx, content, "BuildSection", sectionWidth, 10f);
            MakeTopLeftRect(ctx, buildSection, "ItemButtonsRoot", sectionWidth, 10f);
            MakeTopLeftRect(ctx, buildSection, "RoomButtonsRoot", sectionWidth, 10f);
            MakeTopLeftRect(ctx, buildSection, "RenovationButtonsRoot", sectionWidth, 10f);

            MakeFlatButton(ctx, buildSection, "CleanTrashButton", "CLEAN TRASH", 16f, UiTheme.ChipColor,
                UiTheme.TextColor, new Color(UiTheme.DimTextColor.r, UiTheme.DimTextColor.g, UiTheme.DimTextColor.b, 0.35f));
            PlaceFixed(buildSection.transform.Find("CleanTrashButton").gameObject, 0f, 0f, 200f, 38f);

            // StaffSection: özet + yeni adaylar + aday/atama kartları
            var staffSection = MakeTopLeftRect(ctx, content, "StaffSection", sectionWidth, 10f);
            TextMeshProUGUI staffSummary = MakePlanText(ctx, staffSection, "StaffSummaryText", "", 15f,
                ctx.BodyRegularFont, UiTheme.DimTextColor, TextAlignmentOptions.TopLeft);
            staffSummary.fontSizeMax = 15f;
            staffSummary.fontSizeMin = 15f;
            staffSummary.enableAutoSizing = false;
            staffSummary.textWrappingMode = TextWrappingModes.Normal;
            staffSummary.verticalAlignment = VerticalAlignmentOptions.Top;
            PlaceFixed(staffSummary.gameObject, 0f, 0f, sectionWidth, 40f);
            MakeButton(ctx, staffSection, "RefreshCandidatesButton", "NEW CANDIDATES", 16f);
            PlaceFixed(staffSection.transform.Find("RefreshCandidatesButton").gameObject, 0f, 42f, 220f, 38f);
            MakeTopLeftRect(ctx, staffSection, "CandidateButtonsRoot", sectionWidth, 10f);
            var candidateRoot = staffSection.transform.Find("CandidateButtonsRoot");
            if (candidateRoot != null)
            {
                var rect = candidateRoot.GetComponent<RectTransform>();
                rect.anchoredPosition = new Vector2(0f, -88f);
                rect.sizeDelta = new Vector2(sectionWidth, 10f);
            }

            // FinanceSection: kredi/borç ve rüşvet (mevcut mantık aynen bağlanır)
            var financeSection = MakeTopLeftRect(ctx, content, "FinanceSection", sectionWidth, 340f);
            TextMeshProUGUI creditText = MakeText(ctx, financeSection, "CreditText", "", 15f,
                TextAlignmentOptions.TopLeft, false, UiTheme.TextColor);
            creditText.fontSizeMax = 15f;
            creditText.fontSizeMin = 15f;
            creditText.enableAutoSizing = false;
            PlaceFixed(creditText.gameObject, 0f, 0f, sectionWidth, 50f);

            TextMeshProUGUI loanLabel = MakeText(ctx, financeSection, "LoanAmountInputLabel", "Loan amount", 15f,
                TextAlignmentOptions.TopLeft, false, UiTheme.TextColor);
            PlaceFixed(loanLabel.gameObject, 0f, 58f, 220f, 24f);

            Color inputBg = IsLightSurface(UiTheme.PanelColor)
                ? Color.Lerp(UiTheme.PanelColor, Color.white, 0.75f)
                : Color.Lerp(UiTheme.PanelColor, UiTheme.TextColor, 0.14f);
            BuildPanelInput(ctx, financeSection, "LoanAmountInput", 0f, 88f, 260f, 44f, inputBg);

            MakeButton(ctx, financeSection, "BankLoanButton", "BANK LOAN", 19f);
            PlaceFixed(financeSection.transform.Find("BankLoanButton").gameObject, 0f, 148f, 230f, 44f);
            MakeButton(ctx, financeSection, "LoanSharkButton", "LOAN SHARK", 19f);
            PlaceFixed(financeSection.transform.Find("LoanSharkButton").gameObject, 246f, 148f, 230f, 44f);

            TextMeshProUGUI bribeText = MakeText(ctx, financeSection, "BribeText", "", 15f,
                TextAlignmentOptions.TopLeft, false, UiTheme.TextColor);
            bribeText.fontSizeMax = 15f;
            bribeText.fontSizeMin = 15f;
            bribeText.enableAutoSizing = false;
            PlaceFixed(bribeText.gameObject, 0f, 208f, sectionWidth, 48f);

            MakeButton(ctx, financeSection, "BribeButton", "PAY BRIBE STEP", 19f);
            PlaceFixed(financeSection.transform.Find("BribeButton").gameObject, 0f, 268f, 230f, 44f);
        }

        private static RectTransform MakeTopLeftRect(BuilderContext ctx, Transform parent, string name, float width, float height)
        {
            var obj = Child(parent, name, typeof(RectTransform));
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static Button MakeCatalogTab(BuilderContext ctx, Transform parent, string name, string label,
            float x, float y, float width, float height, float fontSize)
        {
            // GAMEART-2: hap (pill) sekme — seçili altın, pasif krem; altın çerçeve
            // hover'da belirir (BuildCatalogView.RefreshTabVisuals + UiCardLift).
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            PlaceFixed(obj, x, y, width, height);
            var image = obj.GetComponent<Image>();
            Sprite pill = FindSprite(ctx, "ui_plan_pill", "ui_pill_bg_a");
            if (pill != null)
            {
                image.sprite = pill;
                image.type = Image.Type.Sliced;
            }
            image.color = PlanPanelSkin.TabUnselected;
            var shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.07f, 0.11f, 0.17f, 0.14f);
            shadow.effectDistance = new Vector2(0f, -2f);
            shadow.useGraphicAlpha = true;
            var outline = obj.AddComponent<Outline>();
            outline.effectDistance = new Vector2(2f, -2f);
            outline.effectColor = new Color(PlanPanelSkin.TabHoverBorder.r, PlanPanelSkin.TabHoverBorder.g,
                PlanPanelSkin.TabHoverBorder.b, 0f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.03f, 1.03f, 1.03f, 1f),
                pressedColor = new Color(0.95f, 0.95f, 0.95f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.72f, 0.72f, 0.70f, 0.80f),
                colorMultiplier = 1f,
                fadeDuration = 0.1f
            };
            TextMeshProUGUI tmp = MakePlanText(ctx, obj.transform, "Label", label, fontSize, ctx.BodyBoldFont,
                PlanPanelSkin.TabInk, TextAlignmentOptions.Center);
            var rect = tmp.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(4f, 1f);
            rect.offsetMax = new Vector2(-4f, -1f);
            tmp.enableAutoSizing = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            return button;
        }

        private static Button MakeFlatButton(BuilderContext ctx, Transform parent, string name, string label,
            float fontSize, Color background, Color foreground, Color outlineColor)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            var image = obj.GetComponent<Image>();
            image.color = background;
            if (IsLightSurface(background))
            {
                var shadow = obj.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.12f, 0.16f, 0.22f, 0.16f);
                shadow.effectDistance = new Vector2(0f, -2f);
            }
            var outline = obj.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.25f, -1.25f);
            outline.effectColor = outlineColor;
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = UiTheme.ButtonNormalColor,
                highlightedColor = UiTheme.ButtonHighlightedColor,
                pressedColor = UiTheme.ButtonPressedColor,
                selectedColor = UiTheme.ButtonSelectedColor,
                disabledColor = UiTheme.ButtonDisabledColor,
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            obj.AddComponent<UiButtonHover>();
            var labelObj = Child(obj.transform, "Label", typeof(RectTransform));
            var rect = labelObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(4f, 2f);
            rect.offsetMax = new Vector2(-4f, -2f);
            var tmp = labelObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Min(13f, fontSize);
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
            tmp.color = foreground;
            tmp.characterSpacing = 1.0f;
            if (ctx.BodyFont != null)
            {
                tmp.font = ctx.BodyFont;
                if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material;
            }
            return button;
        }

        private static bool IsLightSurface(Color color)
        {
            return (color.r + color.g + color.b) / 3f > 0.5f;
        }

        private static void BuildPanelInput(BuilderContext ctx, Transform parent, string name,
            float x, float y, float width, float height, Color background)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            PlaceFixed(obj, x, y, width, height);
            obj.GetComponent<Image>().color = background;
            var outline = obj.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1f, -1f);
            outline.effectColor = new Color(UiTheme.DimTextColor.r, UiTheme.DimTextColor.g, UiTheme.DimTextColor.b, 0.5f);
            var input = obj.AddComponent<TMP_InputField>();
            var textObj = Child(obj.transform, "Text", typeof(RectTransform));
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 20f;
            tmp.color = UiTheme.TextColor;
            tmp.alignment = TextAlignmentOptions.Left;
            if (ctx.BodyFont != null) { tmp.font = ctx.BodyFont; if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material; }
            input.textComponent = tmp;
        }

        private static void BuildModeRibbon(BuilderContext ctx, Transform root)
        {
            var ribbonObj = Child(root, "BuildRibbon", typeof(RectTransform), typeof(Image));
            var rect = ribbonObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -Mathf.Max(HudBottomOffset + 12f, 108f));
            rect.sizeDelta = new Vector2(300f, 50f);
            var image = ribbonObj.GetComponent<Image>();
            Sprite ribbonSprite = FindSprite(ctx, "ui_build_mode_ribbon_a");
            if (ribbonSprite != null)
            {
                image.sprite = ribbonSprite;
                image.preserveAspect = false;
                image.color = Color.white;
            }
            else
            {
                image.color = BuildSuccessGreen;
            }
            image.raycastTarget = false;

            TextMeshProUGUI label = MakeText(ctx, ribbonObj.transform, "BuildRibbonText", "BUILD MODE",
                23f, TextAlignmentOptions.Center, false, BuildRibbonInk);
            var labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(24f, 4f);
            labelRect.offsetMax = new Vector2(-24f, -2f);
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = 3f;
            label.fontSizeMax = 23f;
            label.fontSizeMin = 14f;
            label.enableAutoSizing = true;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.raycastTarget = false;
        }

        private static void BuildActionBar(BuilderContext ctx, Transform root)
        {
            var barObj = Child(root, "BuildActionBar", typeof(RectTransform), typeof(Image), typeof(Outline));
            var barRect = barObj.GetComponent<RectTransform>();
            // WP-7 (V07): panelin solundaki güvenli alana (x 412..1328) sol-alt hizalı
            // çubuk; DONE düğmesi PLAN panelinin altında/kuşağında kalmaz.
            barRect.anchorMin = new Vector2(0f, 0f);
            barRect.anchorMax = new Vector2(0f, 0f);
            barRect.pivot = new Vector2(0f, 0f);
            barRect.anchoredPosition = new Vector2(HudLayout.BuildActionBarLeft, BuildBarBottom);
            barRect.sizeDelta = new Vector2(BuildBarWidth, BuildBarHeight);
            var barImage = barObj.GetComponent<Image>();
            barImage.color = UiTheme.ChipColor;
            var barOutline = barObj.GetComponent<Outline>();
            barOutline.effectDistance = new Vector2(1.5f, -1.5f);
            barOutline.effectColor = new Color(UiTheme.DimTextColor.r, UiTheme.DimTextColor.g,
                UiTheme.DimTextColor.b, 0.45f);

            MakeBarAction(ctx, barObj.transform, "BuildRotateButton", "ROTATE", "R",
                HudLayout.BuildRotateButtonX, HudLayout.BuildRotateButtonWidth);
            MakeBarAction(ctx, barObj.transform, "BuildMoveButton", "MOVE", "M",
                HudLayout.BuildMoveButtonX, HudLayout.BuildMoveButtonWidth);
            MakeBarAction(ctx, barObj.transform, "BuildSellButton", "SELL", "S",
                HudLayout.BuildSellButtonX, HudLayout.BuildSellButtonWidth);

            var divider = Child(barObj.transform, "Divider", typeof(RectTransform), typeof(Image));
            PlaceFixed(divider, HudLayout.BuildActionDividerX, HudLayout.BuildActionDividerY,
                HudLayout.BuildActionDividerWidth, HudLayout.BuildActionDividerHeight);
            divider.GetComponent<Image>().color = new Color(UiTheme.DimTextColor.r, UiTheme.DimTextColor.g,
                UiTheme.DimTextColor.b, 0.45f);
            divider.GetComponent<Image>().raycastTarget = false;

            TextMeshProUGUI upkeepLabel = MakeText(ctx, barObj.transform, "UpkeepLabel", PlanPanelController.ItemUpkeepLabel,
                12f, TextAlignmentOptions.Left, false, UiTheme.Ink600);
            upkeepLabel.characterSpacing = 1.5f;
            upkeepLabel.fontStyle = FontStyles.Bold;
            PlaceFixed(upkeepLabel.gameObject, HudLayout.BuildActionUpkeepX, 12f,
                HudLayout.BuildActionUpkeepWidth, 18f);

            TextMeshProUGUI upkeepValue = MakeText(ctx, barObj.transform, "UpkeepValueText", "$0",
                24f, TextAlignmentOptions.Left, false, UiTheme.TextColor);
            upkeepValue.fontStyle = FontStyles.Bold;
            PlaceFixed(upkeepValue.gameObject, HudLayout.BuildActionUpkeepX, 31f,
                HudLayout.BuildActionUpkeepWidth, 32f);

            MakeDoneButton(ctx, barObj.transform, "BuildDoneButton", "DONE", "EXIT BUILD",
                HudLayout.BuildDoneButtonX, HudLayout.BuildDoneButtonY,
                HudLayout.BuildDoneButtonWidth, HudLayout.BuildDoneButtonHeight);
        }

        private static void MakeBarAction(BuilderContext ctx, Transform parent, string name, string label,
            string key, float x, float width)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            PlaceFixed(obj, x, HudLayout.BuildActionButtonY, width, HudLayout.BuildActionButtonHeight);
            var image = obj.GetComponent<Image>();
            image.color = new Color(1f, 1f, 1f, 0.001f);
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f),
                pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.5f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            obj.AddComponent<UiButtonHover>();

            TextMeshProUGUI labelText = MakeText(ctx, obj.transform, "Label", label, 19f,
                TextAlignmentOptions.Left, false, UiTheme.TextColor);
            labelText.fontStyle = FontStyles.Bold;
            labelText.characterSpacing = 1.5f;
            PlaceFixed(labelText.gameObject, 10f, 6f, width - 52f, 36f);
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.fontSizeMax = 19f;
            labelText.fontSizeMin = 11f;
            labelText.enableAutoSizing = true;

            var keyObj = Child(obj.transform, "KeyBadge", typeof(RectTransform), typeof(Image));
            PlaceFixed(keyObj, width - 38f, 11f, 28f, 26f);
            keyObj.GetComponent<Image>().color = UiTheme.TextColor;
            keyObj.GetComponent<Image>().raycastTarget = false;
            TextMeshProUGUI keyText = MakeText(ctx, keyObj.transform, "KeyText", key, 15f,
                TextAlignmentOptions.Center, false, UiTheme.PanelColor);
            var keyRect = keyText.rectTransform;
            keyRect.anchorMin = Vector2.zero;
            keyRect.anchorMax = Vector2.one;
            keyRect.offsetMin = Vector2.zero;
            keyRect.offsetMax = Vector2.zero;
            keyText.fontStyle = FontStyles.Bold;
            keyText.raycastTarget = false;
        }

        private static void MakeDoneButton(BuilderContext ctx, Transform parent, string name, string label,
            string sublabel, float x, float y, float width, float height)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            PlaceFixed(obj, x, y, width, height);
            var image = obj.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, "ui_button_green_a", "ui_rp3_button_green_a");
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = BuildSuccessGreen;
            }
            var button = obj.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Button.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f),
                pressedColor = new Color(0.86f, 0.86f, 0.86f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.7f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            obj.AddComponent<UiButtonHover>();
            TextMeshProUGUI labelText = MakeText(ctx, obj.transform, "Label", label, 22f,
                TextAlignmentOptions.Center, false, UiTheme.ButtonTextColor);
            labelText.fontStyle = FontStyles.Bold;
            // ui_button_green_a: 52 px dilim kenarının alt 28 px'i koyu çizgi + bombe. 60 px
            // butonda kenar ~16 px'e ölçeklenir, koyu bombenin üstünde ~44 px yeşil yüz kalır;
            // DONE (22 px) + EXIT BUILD (12 px, açık satır aralığı) ikisi de yeşil yüzde okunur.
            PlaceFixed(labelText.gameObject, 4f, HudLayout.BuildDoneLabelY, width - 8f,
                HudLayout.BuildDoneLabelHeight);
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.enableAutoSizing = true;
            labelText.fontSizeMax = 22f;
            labelText.fontSizeMin = 12f;
            TextMeshProUGUI subText = MakeText(ctx, obj.transform, "SubLabel", sublabel,
                HudLayout.BuildDoneSubLabelFontSize, TextAlignmentOptions.Center, false, UiTheme.ButtonTextColor);
            subText.characterSpacing = 1.5f;
            subText.fontStyle = FontStyles.Bold;
            PlaceFixed(subText.gameObject, 4f, HudLayout.BuildDoneSubLabelY, width - 8f,
                HudLayout.BuildDoneSubLabelHeight);
            subText.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private static void FillCatalogItemSprites(BuilderContext ctx, BuildCatalogView view)
        {
            if (view == null) return;
            List<ItemCatalogEntry> entries = ItemCatalogDefaults.CreateAll();
            var ids = new List<string>();
            var sprites = new List<Sprite>();
            for (int i = 0; i < entries.Count; i++)
            {
                ItemCatalogEntry entry = entries[i];
                if (entry == null || entry.Data == null || string.IsNullOrEmpty(entry.Data.Id)) continue;
                string stem = string.IsNullOrEmpty(entry.SpriteStem) ? entry.Data.Id : entry.SpriteStem;
                // FIX-20 / BUG-R10-06: oyun disi katalog kartlari (DECOR, Comfort,
                // Security...) ui_rp3_card_<id> kirpilmis/cercevelenmis kopyayi
                // tercih eder — itm_* sahne sprite'lari 512 tuvalde ~%7-12 doldugu
                // icin 290 px kartta ~30-40 px kaliyordu. Oyunlar itm_* kullanmaya
                // devam eder (zaten ~%30-36 doldurur); ui_rp3_card_* yedek kalir.
                // FIX-26: DECOR kartları ui_rp3_card_<id> (yoksa <stem>) kart
                // görselini kullanır; o da yoksa itm_* sahne sprite'ına düşer
                // (BuildCatalogView içerik kutusunu kırpıp 112 px'e ölçekler).
                // GAMEART-2: tüm kategoriler (oyunlar dahil) kırpılmış kart
                // görselini (ui_rp3_card_*) tercih eder; kartta 112 px yüksekliğe
                // tam oturur. Yoksa itm_* sahne sprite'ına düşer.
                Sprite sprite = FindSprite(ctx,
                    "ui_rp3_card_" + entry.Data.Id + "_a",
                    "ui_rp3_card_" + entry.Data.Id,
                    "ui_rp3_card_" + stem + "_a",
                    "ui_rp3_card_" + stem,
                    "itm_" + stem + "_standard_a",
                    "itm_" + stem + "_a",
                    "itm_" + entry.Data.Id + "_standard_a",
                    "itm_" + entry.Data.Id + "_a");
                ids.Add(entry.Data.Id);
                sprites.Add(sprite);
            }
            var serialized = new SerializedObject(view);
            SerializedProperty idsProperty = serialized.FindProperty("itemIds");
            SerializedProperty spritesProperty = serialized.FindProperty("itemSprites");
            if (idsProperty == null || spritesProperty == null)
            {
                Debug.LogWarning("[SceneBuilder] BuildCatalogView.itemIds/itemSprites alanları bulunamadı.");
                return;
            }
            idsProperty.arraySize = ids.Count;
            spritesProperty.arraySize = sprites.Count;
            for (int i = 0; i < ids.Count; i++)
            {
                idsProperty.GetArrayElementAtIndex(i).stringValue = ids[i];
                spritesProperty.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Eski yardımcılar (geriye uyum için korunur; yeni panel kullanmaz).
        private static float PlanListHeight(int count)
        {
            return Mathf.Max(1, count) * 50f - 6f;
        }

        private static void MakePlanHeading(BuilderContext ctx, Transform content, string name, string text, float top)
        {
            var heading = MakeText(ctx, content, name, text, 26f, TextAlignmentOptions.TopLeft, false);
            heading.fontSizeMax = 26f;
            heading.fontSizeMin = 18f;
            heading.enableAutoSizing = true;
            heading.textWrappingMode = TextWrappingModes.NoWrap;
            heading.overflowMode = TextOverflowModes.Ellipsis;
            StretchTop(content.transform.Find(name), top, 36f);
        }

        private static RectTransform AddPlanScrollContent(RectTransform panel, float contentHeight)
        {
            var viewportObj = Child(panel, "Viewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D));
            viewportObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
            viewportObj.GetComponent<Image>().raycastTarget = false;
            var viewport = viewportObj.GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(18f, 12f);
            viewport.offsetMax = new Vector2(-18f, -12f);

            var contentObj = Child(viewportObj.transform, "Content", typeof(RectTransform));
            var content = contentObj.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, -contentHeight);
            content.offsetMax = Vector2.zero;

            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 24f;
            scroll.verticalNormalizedPosition = 1f;
            content.anchoredPosition = Vector2.zero;
            return content;
        }

        private static void MakeIdentityRowOnPanel(BuilderContext ctx, Transform panel, string inputName, string label, float x, float y, float width)
        {
            MakeText(ctx, panel, inputName + "Label", label, 24f, TextAlignmentOptions.Left, false);
            PlaceFixed(panel.transform.Find(inputName + "Label").gameObject, x, y + 18f, 200f, 32f);
            var inputObj = Child(panel, inputName, typeof(RectTransform), typeof(Image));
            PlaceFixed(inputObj, x + 210f, y + 50f, width - 210f, 48f);
            inputObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            var input = inputObj.AddComponent<TMP_InputField>();
            var textObj = Child(inputObj.transform, "Text", typeof(RectTransform));
            var textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(12f, 4f);
            textRect.offsetMax = new Vector2(-12f, -4f);
            var tmp = textObj.AddComponent<TextMeshProUGUI>();
            tmp.fontSize = 24f;
            tmp.color = TextColor;
            if (ctx.BodyFont != null) { tmp.font = ctx.BodyFont; if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material; }
            input.textComponent = tmp;
        }
    }
}
#endif
