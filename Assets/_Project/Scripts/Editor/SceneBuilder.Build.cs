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
        // RP-3 referans R-19/R-05: sağda 520px krem panel (sekmeli kart ızgarası),
        // altta ortada aksiyon çubuğu, HUD altında BUILD MODE kurdelesi.
        private const float BuildPanelWidth = 520f;
        private static float BuildPanelTopValue { get { return Mathf.Max(HudBottomOffset + 20f, 116f); } }
        private const float BuildPanelBottom = 96f;
        private const float BuildBarWidth = 1100f;
        private const float BuildBarHeight = 72f;
        private const float BuildBarBottom = 16f;

        private static readonly Color BuildRibbonInk = new Color32(0x1E, 0x2B, 0x3A, 0xFF);
        private static readonly Color BuildSuccessGreen = new Color32(0x4A, 0xB1, 0x6C, 0xFF);

        private static void BuildPlanPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<PlanPanelController>();
            root.gameObject.AddComponent<BuildPanelController>();
            var catalogView = root.gameObject.AddComponent<BuildCatalogView>();

            var panel = PanelRoot(ctx, root, "PlanPanel", new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-16f - BuildPanelWidth, BuildPanelBottom), new Vector2(-16f, -BuildPanelTopValue));

            // --- Başlık satırı: PLAN + kapat (X) + açık altın OPEN NIGHT CTA'sı ---
            // FIX-11 (r10): başlık 28 px Bold lacivert, OPEN NIGHT 190×40 altın parlak
            // ana CTA (20 px Bold), solunda 34×36 krem "X" (paneli kapatır; gece açılan
            // panelden tam geniş görünüme dönüş). Hepsi 9-slice çerçevenin İÇİNDE.
            TextMeshProUGUI title = MakeText(ctx, panel, "TitleText", "PLAN",
                BuildCatalogRules.HeaderTitleFontSize, TextAlignmentOptions.Left, false, UiTheme.Ink900);
            title.fontStyle = FontStyles.Bold;
            title.characterSpacing = 4f;
            title.verticalAlignment = VerticalAlignmentOptions.Middle;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.overflowMode = TextOverflowModes.Overflow;
            PlaceFixed(panel.transform.Find("TitleText").gameObject,
                BuildCatalogRules.PanelPadX, BuildCatalogRules.HeaderTop, 200f, BuildCatalogRules.HeaderHeight);

            const float openNightWidth = 190f;
            const float closeWidth = HudLayout.PlanCloseButtonWidth;
            float openNightLeft = BuildCatalogRules.PanelPadX + BuildCatalogRules.PanelInnerWidth - openNightWidth;
            MakeButton(ctx, panel, "OpenNightButton", "OPEN NIGHT", BuildCatalogRules.OpenNightFontSize);
            PlaceFixed(panel.transform.Find("OpenNightButton").gameObject,
                openNightLeft, BuildCatalogRules.HeaderTop, openNightWidth, BuildCatalogRules.HeaderHeight);
            SetButtonLabelBold(panel.transform.Find("OpenNightButton").gameObject);

            MakeButton(ctx, panel, "PlanCloseButton", "X", 20f, ButtonVariant.Secondary);
            PlaceFixed(panel.transform.Find("PlanCloseButton").gameObject,
                openNightLeft - HudLayout.PlanCloseGap - closeWidth,
                BuildCatalogRules.HeaderTop + 2f, closeWidth, HudLayout.PlanCloseButtonHeight);
            SetButtonLabelBold(panel.transform.Find("PlanCloseButton").gameObject);

            // --- Başlık altı altın şerit (PLAN başlığını taçlandırır) ---
            var titleAccent = Child(panel, "PlanTitleAccent", typeof(RectTransform), typeof(Image));
            titleAccent.GetComponent<Image>().color = UiTheme.Gold400;
            titleAccent.GetComponent<Image>().raycastTarget = false;
            PlaceFixed(titleAccent, BuildCatalogRules.PanelPadX, BuildCatalogRules.HeaderTop + 32f, 56f, 3f);

            // --- Durum kartı (UI-G3): 5 hazırlık rozeti + 3 istatistik çipi + seçili eşya satırı ---
            // Eski iki sütun [OK]/[!] metin listesi kaldırıldı; her koşul kendi mini
            // kartında yeşil tik / amber ünlem ikonuyla görünür (2 sütun × 3 satır).
            Color statusColor = new Color32(0xFB, 0xF7, 0xEE, 0xFF);
            var statusObj = Child(panel, "StatusCard", typeof(RectTransform), typeof(Image), typeof(Shadow), typeof(Outline));
            PlaceFixed(statusObj, BuildCatalogRules.PanelPadX, BuildCatalogRules.StatusTop,
                BuildCatalogRules.PanelInnerWidth, BuildCatalogRules.StatusHeight);
            statusObj.GetComponent<Image>().color = statusColor;
            statusObj.GetComponent<Image>().raycastTarget = false;
            var statusShadow = statusObj.GetComponent<Shadow>();
            statusShadow.effectColor = new Color(0.12f, 0.16f, 0.22f, 0.16f);
            statusShadow.effectDistance = new Vector2(0f, -2f);
            var statusOutline = statusObj.GetComponent<Outline>();
            statusOutline.effectDistance = new Vector2(1.25f, -1.25f);
            statusOutline.effectColor = new Color32(0xC9, 0xA4, 0x5C, 0x9C);

            for (int i = 0; i < BuildCatalogRules.ReadinessChipCount; i++)
            {
                float chipX;
                float chipY;
                BuildCatalogRules.ReadinessChipOffset(i, out chipX, out chipY);
                var chip = Child(statusObj.transform, "ReadinessChip" + (i + 1),
                    typeof(RectTransform), typeof(Image), typeof(Outline));
                PlaceFixed(chip, chipX, chipY, BuildCatalogRules.ChipWidth, BuildCatalogRules.ChipHeight);
                var chipImage = chip.GetComponent<Image>();
                chipImage.color = new Color32(0xF6, 0xF1, 0xE4, 0xFF);
                chipImage.raycastTarget = false;
                var chipOutline = chip.GetComponent<Outline>();
                chipOutline.effectDistance = new Vector2(1f, -1f);
                chipOutline.effectColor = new Color32(0xC9, 0xA4, 0x5C, 0x66);
                var accent = Child(chip.transform, "ChipAccent", typeof(RectTransform), typeof(Image));
                PlaceFixed(accent, 0f, 3f, BuildCatalogRules.ChipAccentWidth,
                    BuildCatalogRules.ChipHeight - 6f);
                accent.GetComponent<Image>().color = UiTheme.Green500;
                accent.GetComponent<Image>().raycastTarget = false;
                var icon = Child(chip.transform, "ChipIcon", typeof(RectTransform), typeof(Image));
                PlaceFixed(icon, BuildCatalogRules.ChipIconLeft,
                    (BuildCatalogRules.ChipHeight - BuildCatalogRules.ChipIconSize) * 0.5f,
                    BuildCatalogRules.ChipIconSize, BuildCatalogRules.ChipIconSize);
                var iconImage = icon.GetComponent<Image>();
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                TextMeshProUGUI chipLabel = MakeText(ctx, chip.transform, "ChipLabel", "",
                    BuildCatalogRules.ChipLabelFontSize, TextAlignmentOptions.Left, false, UiTheme.Ink900);
                chipLabel.fontStyle = FontStyles.Bold;
                chipLabel.fontSizeMax = BuildCatalogRules.ChipLabelFontSize;
                chipLabel.fontSizeMin = 14f;
                chipLabel.enableAutoSizing = true;
                chipLabel.textWrappingMode = TextWrappingModes.NoWrap;
                chipLabel.overflowMode = TextOverflowModes.Ellipsis;
                chipLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceFixed(chipLabel.gameObject, BuildCatalogRules.ChipLabelLeft, 0f,
                    BuildCatalogRules.ChipWidth - BuildCatalogRules.ChipLabelLeft - 6f,
                    BuildCatalogRules.ChipHeight);
            }

            for (int i = 0; i < BuildCatalogRules.StatChipCount; i++)
            {
                float statX;
                float statY;
                float statWidth;
                BuildCatalogRules.StatChipRect(i, out statX, out statY, out statWidth);
                var stat = Child(statusObj.transform, "StatChip" + (i + 1),
                    typeof(RectTransform), typeof(Image), typeof(Outline));
                PlaceFixed(stat, statX, statY, statWidth, BuildCatalogRules.StatChipHeight);
                var statImage = stat.GetComponent<Image>();
                statImage.color = new Color32(0xF1, 0xEC, 0xDD, 0xFF);
                statImage.raycastTarget = false;
                var statOutline = stat.GetComponent<Outline>();
                statOutline.effectDistance = new Vector2(1f, -1f);
                statOutline.effectColor = new Color32(0xC9, 0xA4, 0x5C, 0x59);
                var statIcon = Child(stat.transform, "ChipIcon", typeof(RectTransform), typeof(Image));
                PlaceFixed(statIcon, BuildCatalogRules.StatIconLeft,
                    (BuildCatalogRules.StatChipHeight - BuildCatalogRules.StatIconSize) * 0.5f,
                    BuildCatalogRules.StatIconSize, BuildCatalogRules.StatIconSize);
                var statIconImage = statIcon.GetComponent<Image>();
                statIconImage.preserveAspect = true;
                statIconImage.color = UiTheme.Ink600;
                statIconImage.raycastTarget = false;
                TextMeshProUGUI statValue = MakeText(ctx, stat.transform, "ChipValue", "",
                    BuildCatalogRules.StatValueFontSize, TextAlignmentOptions.Left, false, UiTheme.Ink900);
                statValue.fontStyle = FontStyles.Bold;
                statValue.fontSizeMax = BuildCatalogRules.StatValueFontSize;
                statValue.fontSizeMin = 14f;
                statValue.enableAutoSizing = true;
                statValue.textWrappingMode = TextWrappingModes.NoWrap;
                statValue.overflowMode = TextOverflowModes.Ellipsis;
                statValue.verticalAlignment = VerticalAlignmentOptions.Middle;
                PlaceFixed(statValue.gameObject, BuildCatalogRules.StatValueLeft, 0f,
                    statWidth - BuildCatalogRules.StatValueLeft - 6f, BuildCatalogRules.StatChipHeight);
            }

            var context = Child(statusObj.transform, "ContextRow", typeof(RectTransform));
            PlaceFixed(context, BuildCatalogRules.StatusPadLeft, BuildCatalogRules.ContextRowTop,
                BuildCatalogRules.PanelInnerWidth - 2f * BuildCatalogRules.StatusPadLeft,
                BuildCatalogRules.ContextRowHeight);
            var contextIcon = Child(context.transform, "ContextIcon", typeof(RectTransform), typeof(Image));
            PlaceFixed(contextIcon, 0f, (BuildCatalogRules.ContextRowHeight - BuildCatalogRules.ContextIconSize) * 0.5f,
                BuildCatalogRules.ContextIconSize, BuildCatalogRules.ContextIconSize);
            var contextIconImage = contextIcon.GetComponent<Image>();
            contextIconImage.preserveAspect = true;
            contextIconImage.color = UiTheme.Ink600;
            contextIconImage.raycastTarget = false;
            TextMeshProUGUI contextText = MakeText(ctx, context.transform, "ContextText", "",
                BuildCatalogRules.ContextFontSize, TextAlignmentOptions.Left, false, UiTheme.Ink900);
            contextText.fontSizeMax = BuildCatalogRules.ContextFontSize;
            contextText.fontSizeMin = 15f;
            contextText.enableAutoSizing = true;
            contextText.textWrappingMode = TextWrappingModes.NoWrap;
            contextText.overflowMode = TextOverflowModes.Ellipsis;
            contextText.verticalAlignment = VerticalAlignmentOptions.Middle;
            // Genişliği PlanPanelController çip görünürlüğüne göre ayarlar.
            PlaceFixed(contextText.gameObject, BuildCatalogRules.ContextTextLeft, 0f,
                BuildCatalogRules.ContextTextWidth(true), BuildCatalogRules.ContextRowHeight);
            var contextChip = Child(context.transform, "ContextChip",
                typeof(RectTransform), typeof(Image), typeof(Outline));
            PlaceFixed(contextChip, BuildCatalogRules.PanelInnerWidth - 2f * BuildCatalogRules.StatusPadLeft
                - BuildCatalogRules.ContextChipWidth,
                (BuildCatalogRules.ContextRowHeight - BuildCatalogRules.ContextChipHeight) * 0.5f,
                BuildCatalogRules.ContextChipWidth, BuildCatalogRules.ContextChipHeight);
            var contextChipImage = contextChip.GetComponent<Image>();
            contextChipImage.color = new Color32(0xF6, 0xE3, 0xB0, 0xFF);
            contextChipImage.raycastTarget = false;
            var contextChipOutline = contextChip.GetComponent<Outline>();
            contextChipOutline.effectDistance = new Vector2(1.25f, -1.25f);
            contextChipOutline.effectColor = UiTheme.Gold500;
            TextMeshProUGUI contextChipText = MakeText(ctx, contextChip.transform, "Label", "",
                BuildCatalogRules.ContextChipFontSize, TextAlignmentOptions.Center, false, UiTheme.Ink900);
            contextChipText.fontStyle = FontStyles.Bold;
            contextChipText.characterSpacing = 1f;
            contextChipText.fontSizeMax = BuildCatalogRules.ContextChipFontSize;
            contextChipText.fontSizeMin = 10f;
            contextChipText.enableAutoSizing = true;
            contextChipText.textWrappingMode = TextWrappingModes.NoWrap;
            contextChipText.overflowMode = TextOverflowModes.Ellipsis;
            contextChipText.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceFixed(contextChipText.gameObject, 4f, 0f,
                BuildCatalogRules.ContextChipWidth - 8f, BuildCatalogRules.ContextChipHeight);
            contextChip.SetActive(false);

            // Eski düz metin durum blokları (debug/smoke günlükleri aynı metni
            // okuyabilsin diye korunur) görünmez; panel artık rozetlerle konuşur.
            float statusFont = BuildCatalogRules.StatusFontSize;
            TextMeshProUGUI summary = MakeText(ctx, statusObj.transform, "SummaryText", "",
                BuildCatalogRules.SummaryFontSize, TextAlignmentOptions.TopLeft, false, UiTheme.Ink900);
            summary.gameObject.SetActive(false);
            TextMeshProUGUI readiness = MakeText(ctx, statusObj.transform, "ReadinessText", "", statusFont,
                TextAlignmentOptions.TopLeft, false, UiTheme.Ink900);
            ConfigureStatusBlock(readiness, statusFont);
            readiness.gameObject.SetActive(false);
            TextMeshProUGUI readiness2 = MakeText(ctx, statusObj.transform, "ReadinessText2", "", statusFont,
                TextAlignmentOptions.TopLeft, false, UiTheme.Ink900);
            ConfigureStatusBlock(readiness2, statusFont);
            readiness2.gameObject.SetActive(false);
            TextMeshProUGUI estimate = MakeText(ctx, statusObj.transform, "TonightEstimateText", "",
                BuildCatalogRules.EstimateFontSize, TextAlignmentOptions.TopLeft, false, UiTheme.Ink900);
            estimate.gameObject.SetActive(false);
            TextMeshProUGUI hint = MakeText(ctx, statusObj.transform, "PlacementHintText", "",
                BuildCatalogRules.HintFontSize, TextAlignmentOptions.TopLeft, false, UiTheme.DimTextColor);
            hint.gameObject.SetActive(false);

            // --- 5 birincil sekme (GAMES / COMFORT / DECOR / SECURITY / INFRASTRUCTURE) ---
            float tabGap = BuildCatalogRules.PrimaryTabGap;
            float row1Width = BuildCatalogRules.PrimaryRow1Width();
            float row1Top = BuildCatalogRules.PrimaryTabsTop;
            float row2Top = row1Top + BuildCatalogRules.PrimaryTabHeight + BuildCatalogRules.PrimaryRowGap;
            float primaryFont = BuildCatalogRules.PrimaryTabFontSize;
            MakeCatalogTab(ctx, panel, "TabGamesButton", "GAMES", BuildCatalogRules.PanelPadX, row1Top,
                row1Width, BuildCatalogRules.PrimaryTabHeight, primaryFont);
            MakeCatalogTab(ctx, panel, "TabComfortButton", "COMFORT", BuildCatalogRules.PanelPadX + row1Width + tabGap, row1Top,
                row1Width, BuildCatalogRules.PrimaryTabHeight, primaryFont);
            MakeCatalogTab(ctx, panel, "TabDecorButton", "DECOR", BuildCatalogRules.PanelPadX + 2f * (row1Width + tabGap), row1Top,
                row1Width, BuildCatalogRules.PrimaryTabHeight, primaryFont);
            float row2Width = BuildCatalogRules.PrimaryRow2Width();
            MakeCatalogTab(ctx, panel, "TabSecurityButton", "SECURITY", BuildCatalogRules.PanelPadX, row2Top,
                row2Width, BuildCatalogRules.PrimaryTabHeight, primaryFont);
            MakeCatalogTab(ctx, panel, "TabInfrastructureButton", "INFRASTRUCTURE", BuildCatalogRules.PanelPadX + row2Width + tabGap, row2Top,
                row2Width, BuildCatalogRules.PrimaryTabHeight, primaryFont);

            // --- İkincil sekmeler: ROOMS / RENOVATE / STAFF / FINANCE / CITY MAP ---
            float secondaryGap = BuildCatalogRules.SecondaryTabGap;
            float secondaryWidth = BuildCatalogRules.SecondaryTabWidth();
            float secondaryTop = BuildCatalogRules.SecondaryTabsTop;
            float secondaryHeight = BuildCatalogRules.SecondaryTabHeight;
            float secondaryFont = BuildCatalogRules.SecondaryTabFontSize;
            MakeCatalogTab(ctx, panel, "TabRoomsButton", "ROOMS", BuildCatalogRules.PanelPadX, secondaryTop,
                secondaryWidth, secondaryHeight, secondaryFont);
            MakeCatalogTab(ctx, panel, "TabRenovationButton", "RENOVATE", BuildCatalogRules.PanelPadX + (secondaryWidth + secondaryGap), secondaryTop,
                secondaryWidth, secondaryHeight, secondaryFont);
            MakeCatalogTab(ctx, panel, "TabStaffButton", "STAFF", BuildCatalogRules.PanelPadX + 2f * (secondaryWidth + secondaryGap), secondaryTop,
                secondaryWidth, secondaryHeight, secondaryFont);
            MakeCatalogTab(ctx, panel, "TabFinanceButton", "FINANCE", BuildCatalogRules.PanelPadX + 3f * (secondaryWidth + secondaryGap), secondaryTop,
                secondaryWidth, secondaryHeight, secondaryFont);
            // Map butonu eski isim sözleşmesiyle (PlanPanelController.Awake bağlar).
            MakeFlatButton(ctx, panel, "CityMapButton", "CITY MAP", secondaryFont, BuildCatalogRules.TabCream,
                BuildCatalogRules.TabInk, BuildCatalogRules.TabGoldOutline);
            PlaceFixed(panel.transform.Find("CityMapButton").gameObject,
                BuildCatalogRules.PanelPadX + 4f * (secondaryWidth + secondaryGap), secondaryTop, secondaryWidth, secondaryHeight);

            // --- Kart ızgarası (viewport + mask + scroll) ---
            var viewportObj = Child(panel, "CatalogViewport", typeof(RectTransform), typeof(Image),
                typeof(RectMask2D), typeof(ScrollRect));
            // 4 px görsel taşma payı: seçili kartın altın çerçevesi (Outline)
            // maske tarafından kırpılmasın (içerik 464 px, viewport 472 px).
            // FIX-7: viewport panel iç genişliğiyle hizalı; sağ kart kenarı panel
            // çerçevesine dayanmaz (28 px iç pay + 4 px maske payı).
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

            TextMeshProUGUI emptyText = MakeText(ctx, viewportObj.transform, "EmptyText",
                "No entries in this category.", 18f, TextAlignmentOptions.Center, false, UiTheme.DimTextColor);
            emptyText.gameObject.SetActive(false);
            var emptyRect = emptyText.rectTransform;
            emptyRect.anchorMin = new Vector2(0f, 1f);
            emptyRect.anchorMax = new Vector2(1f, 1f);
            emptyRect.pivot = new Vector2(0.5f, 1f);
            emptyRect.offsetMin = new Vector2(0f, -60f);
            emptyRect.offsetMax = new Vector2(0f, -20f);

            // --- Alt bağlam satırı: küçük QUALITY çipi + krem CANCEL (viewport ile çakışmaz) ---
            // FIX-11: kalite küçük krem çip (172×34, altın çerçeve), CANCEL krem kapsül
            // buton (168×40, lacivert metin). İkisi de E6 bandı dışındaki sıcak kremde.
            const float qualityWidth = 172f;
            const float cancelWidth = 168f;
            MakeFlatButton(ctx, panel, "QualityButton", "QUALITY: STANDARD", 16f, BuildCatalogRules.TabCream,
                UiTheme.Ink600, BuildCatalogRules.TabGoldOutline);
            PlaceFixed(panel.transform.Find("QualityButton").gameObject,
                BuildCatalogRules.PanelPadX, BuildCatalogRules.FooterTop + 3f, qualityWidth, 34f);
            MakeButton(ctx, panel, "CancelPlacementButton", "CANCEL", 18f, ButtonVariant.Secondary);
            PlaceFixed(panel.transform.Find("CancelPlacementButton").gameObject,
                BuildCatalogRules.PanelPadX + BuildCatalogRules.PanelInnerWidth - cancelWidth,
                BuildCatalogRules.FooterTop, cancelWidth, BuildCatalogRules.FooterHeight);
            SetButtonLabelBold(panel.transform.Find("CancelPlacementButton").gameObject);

            // --- Sağ üst: küçük altın PLAN açma düğmesi (panel kapalıyken görünür) ---
            // FIX-11: City Rank rozetinin 8 px altında, 144×38 altın kapsül; gece/plan
            // paneli kapalıyken diorama tam geniş görünür, tıklayınca panel açılır ve
            // VenueRoomRenderer kamerayı panel payıyla yeniden çerçeveler.
            Button planToggle = MakeButton(ctx, root, "PlanToggleButton", "PLAN", 20f, ButtonVariant.Primary);
            PlaceTopRight(planToggle.gameObject, HudLayout.PlanToggleRight, HudLayout.PlanToggleTop,
                HudLayout.PlanToggleWidth, HudLayout.PlanToggleHeight);
            SetButtonLabelBold(planToggle.gameObject);

            // --- BUILD MODE kurdelesi (HUD altı, üst orta) ---
            BuildModeRibbon(ctx, root);

            // --- Alt aksiyon çubuğu (ROTATE/MOVE/SELL/NIGHTLY UPKEEP/DONE) ---
            BuildActionBar(ctx, root);

            FillCatalogItemSprites(ctx, catalogView);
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
            TextMeshProUGUI staffSummary = MakeText(ctx, staffSection, "StaffSummaryText", "", 13.5f,
                TextAlignmentOptions.TopLeft, false, UiTheme.DimTextColor);
            staffSummary.fontSizeMax = 13.5f;
            staffSummary.fontSizeMin = 9f;
            staffSummary.enableAutoSizing = true;
            PlaceFixed(staffSummary.gameObject, 0f, 0f, sectionWidth, 36f);
            MakeButton(ctx, staffSection, "RefreshCandidatesButton", "NEW CANDIDATES", 16f);
            PlaceFixed(staffSection.transform.Find("RefreshCandidatesButton").gameObject, 0f, 40f, 220f, 40f);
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
            creditText.fontSizeMin = 10f;
            creditText.enableAutoSizing = true;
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
            bribeText.fontSizeMin = 10f;
            bribeText.enableAutoSizing = true;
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
            // FIX-11 (r10): sekme zemini sıcak krem #F5F1E8 (E6 bandı dışı) + altın çerçeve
            // + ince gölge; seçili sekme parlak altın (BuildCatalogView.RefreshTabVisuals).
            Button button = MakeFlatButton(ctx, parent, name, label, fontSize, BuildCatalogRules.TabCream,
                BuildCatalogRules.TabInk, BuildCatalogRules.TabGoldOutline);
            PlaceFixed(parent.Find(name).gameObject, x, y, width, height);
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
            barRect.anchorMin = new Vector2(0.5f, 0f);
            barRect.anchorMax = new Vector2(0.5f, 0f);
            barRect.pivot = new Vector2(0.5f, 0f);
            barRect.anchoredPosition = new Vector2(0f, BuildBarBottom);
            barRect.sizeDelta = new Vector2(BuildBarWidth, BuildBarHeight);
            var barImage = barObj.GetComponent<Image>();
            barImage.color = UiTheme.ChipColor;
            var barOutline = barObj.GetComponent<Outline>();
            barOutline.effectDistance = new Vector2(1.5f, -1.5f);
            barOutline.effectColor = new Color(UiTheme.DimTextColor.r, UiTheme.DimTextColor.g,
                UiTheme.DimTextColor.b, 0.45f);

            MakeBarAction(ctx, barObj.transform, "BuildRotateButton", "ROTATE", "R", 16f, 164f);
            MakeBarAction(ctx, barObj.transform, "BuildMoveButton", "MOVE", "M", 184f, 148f);
            MakeBarAction(ctx, barObj.transform, "BuildSellButton", "SELL", "S", 336f, 148f);

            var divider = Child(barObj.transform, "Divider", typeof(RectTransform), typeof(Image));
            PlaceFixed(divider, 498f, 14f, 2f, 44f);
            divider.GetComponent<Image>().color = new Color(UiTheme.DimTextColor.r, UiTheme.DimTextColor.g,
                UiTheme.DimTextColor.b, 0.45f);
            divider.GetComponent<Image>().raycastTarget = false;

            TextMeshProUGUI upkeepLabel = MakeText(ctx, barObj.transform, "UpkeepLabel", "NIGHTLY UPKEEP",
                12f, TextAlignmentOptions.Left, false, UiTheme.DimTextColor);
            upkeepLabel.characterSpacing = 1.5f;
            upkeepLabel.fontStyle = FontStyles.Bold;
            PlaceFixed(upkeepLabel.gameObject, 516f, 12f, 260f, 18f);

            TextMeshProUGUI upkeepValue = MakeText(ctx, barObj.transform, "UpkeepValueText", "$0",
                24f, TextAlignmentOptions.Left, false, UiTheme.TextColor);
            upkeepValue.fontStyle = FontStyles.Bold;
            PlaceFixed(upkeepValue.gameObject, 516f, 31f, 260f, 32f);

            MakeDoneButton(ctx, barObj.transform, "BuildDoneButton", "DONE", "EXIT BUILD", 908f, 8f, 172f, 56f);
        }

        private static void MakeBarAction(BuilderContext ctx, Transform parent, string name, string label,
            string key, float x, float width)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            PlaceFixed(obj, x, 12f, width, 48f);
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
            // ui_button_green_a: 52 px dilim kenarının alt 28 px'i koyu çizgi + bombe. 56 px
            // butonda kenar 28 px'e ölçeklenir, alttaki ~15 px yüz değildir; iki satır yeşil
            // yüzde (5..40) kalır. Eskiden 48 px butonda EXIT BUILD koyu bombenin üstündeydi.
            PlaceFixed(labelText.gameObject, 4f, 5f, width - 8f, 24f);
            labelText.textWrappingMode = TextWrappingModes.NoWrap;
            labelText.enableAutoSizing = true;
            labelText.fontSizeMax = 22f;
            labelText.fontSizeMin = 12f;
            TextMeshProUGUI subText = MakeText(ctx, obj.transform, "SubLabel", sublabel, 11f,
                TextAlignmentOptions.Center, false, UiTheme.ButtonTextColor);
            subText.characterSpacing = 1.5f;
            subText.fontStyle = FontStyles.Bold;
            PlaceFixed(subText.gameObject, 4f, 28f, width - 8f, 12f);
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
                bool preferCardArt = entry.Data.Category != ItemCategory.Game;
                Sprite sprite = preferCardArt
                    ? FindSprite(ctx,
                        "ui_rp3_card_" + entry.Data.Id + "_a",
                        "ui_rp3_card_" + entry.Data.Id,
                        "ui_rp3_card_" + stem + "_a",
                        "ui_rp3_card_" + stem,
                        "itm_" + stem + "_standard_a",
                        "itm_" + stem + "_a",
                        "itm_" + entry.Data.Id + "_standard_a",
                        "itm_" + entry.Data.Id + "_a")
                    : FindSprite(ctx,
                        "itm_" + stem + "_standard_a",
                        "itm_" + stem + "_a",
                        "itm_" + entry.Data.Id + "_standard_a",
                        "itm_" + entry.Data.Id + "_a",
                        "ui_rp3_card_" + entry.Data.Id + "_a",
                        "ui_rp3_card_" + entry.Data.Id);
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
