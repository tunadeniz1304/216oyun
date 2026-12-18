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
    ///
    /// RP-2 HUD (AD-05, referans R-02/R-16/R-17/R-20):
    ///  - Üst ortada 5 hücreli krem kapsül (1032×88 @ üst 14) — CASH, REPUTATION
    ///    (5 yıldız + ondalık), HEAT METER (bar + %), CUSTOMER TRUST (%), NIGHT.
    ///  - Sol üst LICENSED rozeti (219×92 @ 21,21) + basamak satırı.
    ///  - Sağ üst City Rank rozeti (219×73 @ 1680,21).
    ///  - Sol üst altında krem OBJECTIVES kartı (339 px, 3 satır + yeşil bar).
    ///  - Sol alt ikon araç çubuğu (5 öğe, krem kapsül 380×58).
    ///  - Sağ alt krem hız kapsülü (287×56; II/1x/2x/3x + süre, seçili yeşil,
    ///    üstte kırmızı PAUSED etiketi).
    /// Tüm ölçüler HudLayout'tan gelir; etiketler 22 px, değerler 32–34 px Bold.
    /// </summary>
    public static partial class SceneBuilder
    {
        private static void BuildHudPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<HudController>();

            // UI-2: tek anahtar (HudLayout.UseKenneyKit) Kenney 9-slice HUD'a gecirir.
            bool kenney = HudLayout.UseKenneyKit;
            Sprite kenneyPanel = kenney ? FindKenneyHudSprite(HudLayout.PanelSpriteKeyFor(true)) : null;
            Sprite kenneyButton = kenney ? FindKenneyHudSprite(HudLayout.ButtonSpriteKeyFor(true)) : null;
            Sprite kenneyDanger = kenney ? FindKenneyHudSprite(HudLayout.PausedSpriteKeyFor(true)) : null;
            Sprite kenneyChip = kenney ? FindKenneyHudSprite(HudLayout.KenneyChipSpriteKey) : null;
            Sprite kenneyFlat = kenney ? FindKenneyHudSprite(HudLayout.BarSpriteKeyFor(true)) : null;
            Sprite kenneyStar = kenney ? FindKenneyHudSprite(HudLayout.ReputationStarSpriteKeyFor(true)) : null;
            bool kenneyActive = kenney && kenneyPanel != null;
            if (kenney && kenneyPanel == null)
                Debug.LogWarning("[SceneBuilder] Kenney HUD sprite'lari bulunamadi; eski HUD stiline donuldu: " + HudLayout.KenneyHudFolder);

            // --- Üst ortada 5 hücreli krem kapsül ---
            var capsuleShadow = Child(root, "HudCapsuleShadow", typeof(RectTransform), typeof(Image));
            var capsuleShadowImage = capsuleShadow.GetComponent<Image>();
            if (kenneyActive)
            {
                ApplyKenneySlice(capsuleShadowImage, kenneyPanel, new Color(0.05f, 0.08f, 0.12f, 0.30f));
            }
            else
            {
                ApplyPillStyle(ctx, capsuleShadowImage, new Color(0f, 0f, 0f, 0.28f));
                capsuleShadowImage.color = new Color(0f, 0f, 0f, 0.28f);
            }
            AnchorTopCenter(capsuleShadow, 0f, -HudLayout.CapsuleTop - 4f, HudLayout.CapsuleWidth, HudLayout.CapsuleHeight);
            PlaceAt(capsuleShadow, HudLayout.CapsuleLeft, HudLayout.CapsuleTop, HudLayout.CapsuleWidth, HudLayout.CapsuleHeight);

            var capsule = MakePill(ctx, root, "HudCapsule");
            if (kenneyActive) ApplyKenneySlice(capsule, kenneyPanel, Color.white);
            PlaceTopLeft(capsule.transform, HudLayout.CapsuleLeft, HudLayout.CapsuleTop,
                HudLayout.CapsuleWidth, HudLayout.CapsuleHeight);

            // 4 dikey ayırıcı (1 px cream-line).
            for (int i = 1; i < HudLayout.CapsuleCellCount; i++)
            {
                var divider = Child(capsule.transform, "CellDivider" + i, typeof(RectTransform), typeof(Image));
                divider.GetComponent<Image>().color = UiTheme.CreamLine;
                divider.GetComponent<Image>().raycastTarget = false;
                float x = i * HudLayout.CapsuleCellWidth;
                PlaceTopLeft(divider.transform, x, 18f, HudLayout.CapsuleDividerWidth, HudLayout.CapsuleHeight - 36f);
            }

            // Hücre 0 — CASH
            var cashCell = Child(capsule.transform, "CashCell", typeof(RectTransform));
            PlaceTopLeft(cashCell.transform, 0f, 0f, HudLayout.CapsuleCellWidth, HudLayout.CapsuleHeight);
            MakeHudCellIcon(ctx, cashCell.transform, "CashIcon", UiTheme.HudCashIconKey, 12f, 26f);
            MakeHudCellLabel(ctx, cashCell.transform, "CashLabel", HudLayout.CellLabels[0], 52f, 8f, 146f);
            var cashValue = MakeHudCellValue(ctx, cashCell.transform, "CashText", "$0", 52f, 34f, 146f, 34f);
            cashValue.characterSpacing = -0.5f;

            // Hücre 1 — REPUTATION (5 yıldız + ondalık değer)
            var repCell = Child(capsule.transform, "ReputationCell", typeof(RectTransform));
            PlaceTopLeft(repCell.transform, HudLayout.CapsuleCellWidth, 0f, HudLayout.CapsuleCellWidth, HudLayout.CapsuleHeight);
            MakeHudCellIcon(ctx, repCell.transform, "ReputationIcon", UiTheme.HudReputationIconKey, 12f, 30f);
            MakeHudCellLabel(ctx, repCell.transform, "ReputationLabel", HudLayout.CellLabels[1], 52f, 8f, 146f);
            Sprite starSprite = kenneyActive && kenneyStar != null
                ? kenneyStar
                : FindSprite(ctx, UiTheme.HudReputationIconKey, "star-medal");
            for (int s = 0; s < 5; s++)
            {
                var star = Child(repCell.transform, "ReputationStar" + s, typeof(RectTransform), typeof(Image));
                var starImage = star.GetComponent<Image>();
                if (starSprite != null) starImage.sprite = starSprite;
                starImage.preserveAspect = true;
                starImage.raycastTarget = false;
                starImage.color = kenneyActive && kenneyStar != null ? Color.white : UiTheme.Gold400;
                PlaceTopLeft(star.transform, 52f + s * 18f, 50f, 17f, 17f);
            }
            MakeHudCellValue(ctx, repCell.transform, "ReputationText", "1.0", 146f, 40f, 52f, 28f);

            // Hücre 2 — HEAT METER (bar + %)
            var heatCell = Child(capsule.transform, "HeatCell", typeof(RectTransform));
            PlaceTopLeft(heatCell.transform, HudLayout.CapsuleCellWidth * 2f, 0f, HudLayout.CapsuleCellWidth, HudLayout.CapsuleHeight);
            MakeHudCellIcon(ctx, heatCell.transform, "HeatIcon", UiTheme.HudHeatIconKey, 12f, 27f);
            MakeHudCellLabel(ctx, heatCell.transform, "HeatLabel", HudLayout.CellLabels[2], 52f, 8f, 146f);
            var heatTrack = Child(heatCell.transform, "HeatBarTrack", typeof(RectTransform), typeof(Image));
            var heatTrackImage = heatTrack.GetComponent<Image>();
            if (kenneyActive && kenneyFlat != null)
            {
                heatTrackImage.sprite = kenneyFlat;
                heatTrackImage.type = Image.Type.Simple;
                heatTrackImage.color = UiTheme.CreamLine;
            }
            else
            {
                ApplyPillStyle(ctx, heatTrackImage, UiTheme.CreamLine);
                heatTrackImage.color = UiTheme.CreamLine;
            }
            heatTrackImage.raycastTarget = false;
            PlaceTopLeft(heatTrack.transform, 52f, 52f, 96f, 12f);
            var heatFillObj = Child(heatTrack.transform, "HeatBarFill", typeof(RectTransform), typeof(Image));
            var heatFill = heatFillObj.GetComponent<Image>();
            heatFill.color = UiTheme.Green500;
            if (kenneyActive && kenneyFlat != null) heatFill.sprite = kenneyFlat;
            heatFill.type = Image.Type.Filled;
            heatFill.fillMethod = Image.FillMethod.Horizontal;
            heatFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            heatFill.fillAmount = 0f;
            heatFill.raycastTarget = false;
            var heatFillRect = heatFillObj.GetComponent<RectTransform>();
            heatFillRect.anchorMin = new Vector2(4f, 0f);
            heatFillRect.anchorMax = new Vector2(1f, 1f);
            heatFillRect.offsetMin = Vector2.zero;
            heatFillRect.offsetMax = Vector2.zero;
            MakeHudCellValue(ctx, heatCell.transform, "HeatText", "0%", 154f, 40f, 52f, 26f);

            // Hücre 3 — CUSTOMER TRUST (%)
            var trustCell = Child(capsule.transform, "TrustCell", typeof(RectTransform));
            PlaceTopLeft(trustCell.transform, HudLayout.CapsuleCellWidth * 3f, 0f, HudLayout.CapsuleCellWidth, HudLayout.CapsuleHeight);
            MakeHudCellIcon(ctx, trustCell.transform, "TrustIcon", UiTheme.HudTrustMedIconKey, 12f, 26f);
            MakeHudCellLabel(ctx, trustCell.transform, "TrustLabel", HudLayout.CellLabels[3], 52f, 8f, 146f);
            MakeHudCellValue(ctx, trustCell.transform, "TrustText", "50%", 52f, 40f, 146f, 32f);

            // Hücre 4 — NIGHT
            var nightCell = Child(capsule.transform, "NightCell", typeof(RectTransform));
            PlaceTopLeft(nightCell.transform, HudLayout.CapsuleCellWidth * 4f, 0f, HudLayout.CapsuleCellWidth, HudLayout.CapsuleHeight);
            MakeHudCellIcon(ctx, nightCell.transform, "NightIcon", LegacyModeIconKey(ctx), 12f, 26f);
            MakeHudCellLabel(ctx, nightCell.transform, "NightLabel", HudLayout.CellLabels[4], 52f, 8f, 146f);
            MakeHudCellValue(ctx, nightCell.transform, "NightText", "1", 52f, 40f, 146f, 34f);

            // --- Sol üst LICENSED rozeti (219×92 @ 21,21) ---
            var licensed = MakePill(ctx, root, "LicensedBadge");
            if (kenneyActive) ApplyKenneySlice(licensed, kenneyPanel, Color.white);
            PlaceTopLeft(licensed.transform, HudLayout.LicensedLeft, HudLayout.LicensedTop,
                HudLayout.LicensedWidth, HudLayout.LicensedHeight);
            var licenseIcon = Child(licensed.transform, "LicensedIcon", typeof(RectTransform), typeof(Image));
            var licenseImage = licenseIcon.GetComponent<Image>();
            Sprite badgeSprite = FindSprite(ctx, UiTheme.HudLicensedIconKey, UiTheme.HudTrustHighIconKey, "police-badge");
            if (badgeSprite != null) licenseImage.sprite = badgeSprite;
            licenseImage.preserveAspect = true;
            licenseImage.raycastTarget = false;
            PlaceTopLeft(licenseIcon.transform, 12f, 20f, 50f, 50f);
            var licensedText = MakeTextRole(ctx, licensed.transform, "LicensedText", "LICENSED", TextRole.H3,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink900);
            licensedText.fontSize = 23f;
            licensedText.characterSpacing = 1f;
            licensedText.enableAutoSizing = true;
            licensedText.fontSizeMax = 23f;
            licensedText.fontSizeMin = 18f;
            licensedText.textWrappingMode = TextWrappingModes.NoWrap;
            licensedText.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(licensedText.transform, 66f, 16f, 145f, 32f);
            var tierText = MakeTextRole(ctx, licensed.transform, "TierText", "STREET", TextRole.Caption,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.InkGold);
            tierText.enableAutoSizing = true;
            tierText.fontSizeMax = UiTheme.CaptionFontSize;
            tierText.fontSizeMin = 12f;
            tierText.textWrappingMode = TextWrappingModes.NoWrap;
            tierText.overflowMode = TextOverflowModes.Ellipsis;
            tierText.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(tierText.transform, 66f, 48f, 145f, 24f);

            // --- Sağ üst City Rank rozeti (219×73 @ 1680,21) ---
            var rank = MakePill(ctx, root, "CityRankBadge");
            if (kenneyActive) ApplyKenneySlice(rank, kenneyPanel, Color.white);
            PlaceTopLeft(rank.transform, HudLayout.CityRankLeft, HudLayout.CityRankTop,
                HudLayout.CityRankWidth, HudLayout.CityRankHeight);
            var rankIcon = Child(rank.transform, "CityRankIcon", typeof(RectTransform), typeof(Image));
            var rankImage = rankIcon.GetComponent<Image>();
            Sprite trophy = FindSprite(ctx, UiTheme.HudRankIconKey, UiTheme.HudReputationIconKey);
            if (trophy != null) rankImage.sprite = trophy;
            rankImage.preserveAspect = true;
            rankImage.raycastTarget = false;
            PlaceTopLeft(rankIcon.transform, 12f, 15f, 42f, 42f);
            var rankLabel = MakeTextRole(ctx, rank.transform, "CityRankLabel", "CITY RANK", TextRole.HudLabel,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink600);
            rankLabel.fontSize = 20f;
            rankLabel.characterSpacing = 1f;
            rankLabel.enableAutoSizing = true;
            rankLabel.fontSizeMax = 20f;
            rankLabel.fontSizeMin = 15f;
            rankLabel.textWrappingMode = TextWrappingModes.NoWrap;
            rankLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(rankLabel.transform, 62f, 8f, 148f, 24f);
            var rankValue = MakeTextRole(ctx, rank.transform, "CityRankText", "#1", TextRole.HudValueSmall,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink900);
            rankValue.fontSize = 30f;
            rankValue.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(rankValue.transform, 62f, 32f, 148f, 34f);

            // --- OBJECTIVES krem kartı (339 × 166 @ 26,128; UI-G3 ikonlu hedefler) ---
            // Düz metin satırları kaldırıldı: her hedef kendi satırında 22 px madalyon
            // (para çantası/yıldız/maske/bina...), 17 px metin, ince altın ilerleme
            // çubuğu ve tamamlanınca yeşil tik taşır (ObjectivesCardView doldurur).
            float objectivesHeight = HudLayout.ObjectivesHeight(HudLayout.ObjectivesMaxRows);
            var goalsImage = MakeCard(ctx, root, "GoalsPanel");
            var goals = goalsImage.gameObject;
            PlaceTopLeft(goals.transform, HudLayout.ObjectivesLeft, HudLayout.ObjectivesTop,
                HudLayout.ObjectivesWidth, objectivesHeight);
            var goalsShadow = goals.AddComponent<Shadow>();
            goalsShadow.effectColor = new Color(0.10f, 0.14f, 0.20f, 0.22f);
            goalsShadow.effectDistance = new Vector2(0f, -2f);
            var goalsOutline = goals.AddComponent<Outline>();
            goalsOutline.effectDistance = new Vector2(1.25f, -1.25f);
            goalsOutline.effectColor = new Color(0.72f, 0.60f, 0.36f, 0.45f);
            if (kenneyActive)
            {
                // Kenney paneli kendi tam cercevesini ve alt dudagini tasir;
                // Unity Outline/Shadow cift cerceve yapmasin (keskin kenar).
                ApplyKenneySlice(goalsImage, kenneyPanel, Color.white);
                goalsShadow.enabled = false;
                goalsOutline.enabled = false;
            }
            goals.AddComponent<ObjectivesCardView>();

            var objectivesTitle = MakeTextRole(ctx, goals.transform, "ObjectivesTitle", "OBJECTIVES", TextRole.H3,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink900);
            objectivesTitle.fontSize = HudLayout.ObjectivesTitleFontSize;
            objectivesTitle.fontSizeMax = HudLayout.ObjectivesTitleFontSize;
            objectivesTitle.fontSizeMin = HudLayout.ObjectivesTitleFontSize;
            objectivesTitle.enableAutoSizing = false;
            objectivesTitle.fontStyle = FontStyles.Bold;
            objectivesTitle.characterSpacing = 2f;
            objectivesTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(objectivesTitle.transform, HudLayout.ObjectivesContentInset, 10f,
                HudLayout.ObjectivesWidth - HudLayout.ObjectivesContentInset * 2f, 24f);
            var titleAccent = Child(goals.transform, "ObjectivesAccent", typeof(RectTransform), typeof(Image));
            var titleAccentImage = titleAccent.GetComponent<Image>();
            if (kenneyActive && kenneyFlat != null)
            {
                titleAccentImage.sprite = kenneyFlat;
                titleAccentImage.type = Image.Type.Simple;
            }
            titleAccentImage.color = UiTheme.Gold400;
            titleAccentImage.raycastTarget = false;
            PlaceTopLeft(titleAccent.transform, HudLayout.ObjectivesContentInset, 33f,
                HudLayout.ObjectivesTitleAccentWidth, HudLayout.ObjectivesTitleAccentHeight);

            float rowTop = 40f;
            float rowWidth = HudLayout.ObjectivesWidth - HudLayout.ObjectivesContentInset * 2f;
            float textWidth = rowWidth - HudLayout.ObjectivesTextLeft
                - HudLayout.ObjectivesTickSize - HudLayout.ObjectivesTickRight - 4f;
            for (int r = 0; r < HudLayout.ObjectivesMaxRows; r++)
            {
                int index = r + 1;
                float rowY = rowTop + r * HudLayout.ObjectivesRowHeight;
                var row = Child(goals.transform, "GoalRow" + index, typeof(RectTransform));
                PlaceTopLeft(row.transform, HudLayout.ObjectivesContentInset, rowY, rowWidth,
                    HudLayout.ObjectivesRowHeight - 2f);
                var medal = Child(row.transform, "GoalMedal" + index, typeof(RectTransform), typeof(Image));
                var medalImage = medal.GetComponent<Image>();
                medalImage.color = UiTheme.Gold500;
                medalImage.raycastTarget = false;
                PlaceTopLeft(medal.transform, HudLayout.ObjectivesIconLeft, 2f,
                    HudLayout.ObjectivesIconSize, HudLayout.ObjectivesIconSize);
                var icon = Child(row.transform, "GoalIcon" + index, typeof(RectTransform), typeof(Image));
                var iconImage = icon.GetComponent<Image>();
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                PlaceTopLeft(icon.transform, HudLayout.ObjectivesIconLeft + 4f, 6f,
                    HudLayout.ObjectivesIconSize - 8f, HudLayout.ObjectivesIconSize - 8f);
                var goal = MakeTextRole(ctx, row.transform, "Goal" + index + "Text", "", TextRole.Small,
                    TextAlignmentOptions.TopLeft, PanelVariant.Cream, UiTheme.Ink900);
                goal.fontSize = HudLayout.ObjectivesRowFontSize;
                goal.fontSizeMax = HudLayout.ObjectivesRowFontSize;
                goal.fontSizeMin = HudLayout.ObjectivesRowFontSizeMin;
                goal.enableAutoSizing = true;
                goal.textWrappingMode = TextWrappingModes.NoWrap;
                goal.overflowMode = TextOverflowModes.Ellipsis;
                goal.verticalAlignment = VerticalAlignmentOptions.Top;
                PlaceTopLeft(goal.transform, HudLayout.ObjectivesTextLeft, 1f, textWidth,
                    HudLayout.ObjectivesRowTextHeight);
                var barTrack = Child(row.transform, "GoalBarTrack" + index, typeof(RectTransform), typeof(Image));
                var barTrackImage = barTrack.GetComponent<Image>();
                Sprite barSprite = kenneyActive && kenneyFlat != null
                    ? kenneyFlat
                    : FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
                if (barSprite != null)
                {
                    barTrackImage.sprite = barSprite;
                    barTrackImage.type = Image.Type.Simple;
                }
                barTrackImage.color = UiTheme.CreamLine;
                barTrackImage.raycastTarget = false;
                PlaceTopLeft(barTrack.transform, HudLayout.ObjectivesTextLeft, 25f,
                    textWidth - HudLayout.ObjectivesTickSize - 6f, HudLayout.ObjectivesRowBarHeight);
                var barFill = Child(barTrack.transform, "GoalBarFill" + index, typeof(RectTransform), typeof(Image));
                var barFillImage = barFill.GetComponent<Image>();
                if (barSprite != null) barFillImage.sprite = barSprite;
                barFillImage.type = Image.Type.Filled;
                barFillImage.fillMethod = Image.FillMethod.Horizontal;
                barFillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
                barFillImage.color = UiTheme.Gold400;
                barFillImage.fillAmount = 0f;
                barFillImage.raycastTarget = false;
                var fillRect = barFill.GetComponent<RectTransform>();
                fillRect.anchorMin = Vector2.zero;
                fillRect.anchorMax = Vector2.one;
                fillRect.offsetMin = Vector2.zero;
                fillRect.offsetMax = Vector2.zero;
                var tick = Child(row.transform, "GoalTick" + index, typeof(RectTransform), typeof(Image));
                var tickImage = tick.GetComponent<Image>();
                tickImage.preserveAspect = true;
                tickImage.color = UiTheme.Green700;
                tickImage.raycastTarget = false;
                PlaceTopLeft(tick.transform, rowWidth - HudLayout.ObjectivesTickSize - HudLayout.ObjectivesTickRight,
                    10f, HudLayout.ObjectivesTickSize, HudLayout.ObjectivesTickSize);
            }


            // --- Sol alt ikon araç çubuğu (380×58 @ 21,1000) ---
            var toolbar = MakePill(ctx, root, "BottomToolbar");
            if (kenneyActive) ApplyKenneySlice(toolbar, kenneyPanel, Color.white);
            PlaceTopLeft(toolbar.transform, HudLayout.ToolbarLeft, HudLayout.ToolbarTop,
                HudLayout.ToolbarWidth, HudLayout.ToolbarHeight);
            // 5. öğe "Tables" (MiniGameButton): mekân gecesinde masa host'unu açar;
            // AutoPlaySmoke/mevcut akış bu isimle butonu arar.
            string[] toolNames = { "ToolbarBuildButton", "ToolbarHireButton", "ToolbarFinanceButton", "ToolbarStatsButton", "MiniGameButton" };
            string[] toolIcons = { UiTheme.HudToolBuildIconKey, UiTheme.HudToolHireIconKey, UiTheme.HudToolFinanceIconKey, UiTheme.HudToolStatsIconKey, "icon_ai_event_roulette_a" };
            string[] toolFallbacks = { "icon_ai_event_wrench_a", "icon_ai_handshake_a", "icon_ai_cash_a", "icon_ai_star_a", "icon_ai_card_a" };
            string[] toolLabels = { "Build", "Hire", "Finance", "Stats", "Tables" };
            for (int i = 0; i < toolNames.Length; i++)
            {
                var toolObj = Child(toolbar.transform, toolNames[i], typeof(RectTransform), typeof(Image), typeof(Button));
                var toolImage = toolObj.GetComponent<Image>();
                toolImage.color = new Color(1f, 1f, 1f, 0f);
                var toolButton = toolObj.GetComponent<Button>();
                toolButton.targetGraphic = toolImage;
                toolButton.transition = Button.Transition.ColorTint;
                toolButton.colors = new ButtonColors(UiTheme.ButtonNormalColor, UiTheme.ButtonHighlightedColor,
                    UiTheme.ButtonPressedColor, UiTheme.ButtonSelectedColor, UiTheme.ButtonDisabledColor).ToBlock();
                toolObj.AddComponent<UiButtonHover>();
                PlaceTopLeft(toolObj.transform, i * HudLayout.ToolbarItemWidth + 4f, 5f,
                    HudLayout.ToolbarItemWidth - 8f, HudLayout.ToolbarHeight - 10f);
                if (kenneyActive && kenneyChip != null)
                {
                    var chipObj = Child(toolObj.transform, "Chip", typeof(RectTransform), typeof(Image));
                    var chipImage = chipObj.GetComponent<Image>();
                    chipImage.sprite = kenneyChip;
                    chipImage.type = Image.Type.Simple;
                    chipImage.preserveAspect = true;
                    chipImage.color = Color.white;
                    chipImage.raycastTarget = false;
                    const float chipSize = 40f;
                    PlaceTopLeft(chipObj.transform,
                        (HudLayout.ToolbarItemWidth - 8f - chipSize) * 0.5f,
                        (HudLayout.ToolbarHeight - 10f - chipSize) * 0.5f,
                        chipSize, chipSize);
                }
                Sprite icon = FindSprite(ctx, toolIcons[i], toolFallbacks[i]);
                var iconObj = Child(toolObj.transform, "Icon", typeof(RectTransform), typeof(Image));
                var iconImage = iconObj.GetComponent<Image>();
                if (icon != null) iconImage.sprite = icon;
                iconImage.preserveAspect = true;
                iconImage.raycastTarget = false;
                PlaceTopLeft(iconObj.transform, (HudLayout.ToolbarItemWidth - 8f - 34f) * 0.5f, 7f, 34f, 34f);
                var tip = MakeText(ctx, toolObj.transform, "Tooltip", toolLabels[i].ToUpperInvariant(), 14f,
                    TextAlignmentOptions.Center, false, UiTheme.Ink600);
                tip.enableAutoSizing = true;
                tip.fontSizeMax = 14f;
                tip.fontSizeMin = 10f;
                tip.textWrappingMode = TextWrappingModes.NoWrap;
                tip.gameObject.SetActive(false);
            }

            // --- Sağ alt hız kapsülü (287×56 @ 1603,1009) ---
            var speedObj = Child(root, "SpeedControls", typeof(RectTransform));
            var speedBg = speedObj.AddComponent<Image>();
            if (kenneyActive)
            {
                ApplyKenneySlice(speedBg, kenneyPanel, Color.white);
            }
            else
            {
                ApplyPillStyle(ctx, speedBg);
            }
            speedBg.raycastTarget = false;
            var speed = speedObj.GetComponent<RectTransform>();
            speed.anchorMin = new Vector2(1f, 0f);
            speed.anchorMax = new Vector2(1f, 0f);
            speed.pivot = new Vector2(1f, 0f);
            speed.sizeDelta = new Vector2(HudLayout.SpeedWidth, HudLayout.SpeedHeight);
            speed.anchoredPosition = new Vector2(-HudLayout.SpeedRight, HudLayout.SpeedBottom);

            string[] speedButtons = { "PauseButton", "Speed1Button", "Speed2Button", "Speed3Button" };
            string[] speedLabels = { "II", "1x", "2x", "3x" };
            for (int i = 0; i < speedButtons.Length; i++)
            {
                Button b = MakeButton(ctx, speed, speedButtons[i], speedLabels[i], 22f, ButtonVariant.Secondary);
                var bImage = b.GetComponent<Image>();
                if (bImage != null && kenneyActive && kenneyButton != null)
                {
                    bImage.sprite = kenneyButton;
                    bImage.type = Image.Type.Sliced;
                    bImage.pixelsPerUnitMultiplier = 1f;
                    bImage.color = Color.white;
                }
                else if (bImage != null)
                {
                    bImage.pixelsPerUnitMultiplier = 2f; // 9-slice 52 → 26: 42×46 düğmeye sığar
                }
                PlaceFixed(b.gameObject, 5f + i * 46f, 5f, 42f, 46f);
            }
            MakeTextRole(ctx, speed, "TimeLeftText", "16s", TextRole.BodyL,
                TextAlignmentOptions.Center, PanelVariant.Cream, UiTheme.Ink900).fontSize = 22f;
            var timeLeft = speed.Find("TimeLeftText").GetComponent<TextMeshProUGUI>();
            timeLeft.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceFixed(timeLeft.gameObject, 190f, 5f, 90f, 46f);
            MakeText(ctx, speed, "SpeedStateText", "", 14f, TextAlignmentOptions.Center, false, UiTheme.DimTextColor)
                .gameObject.SetActive(false);

            // PAUSED kırmızı kapsülü hız barının üstünde (R-15/R-17).
            var paused = MakePill(ctx, root, "PausedBadge");
            paused.color = Color.white;
            if (kenneyActive && kenneyDanger != null)
            {
                ApplyKenneySlice(paused, kenneyDanger, Color.white);
            }
            else
            {
                Sprite pillSprite = FindSprite(ctx, UiTheme.PillSpriteKey);
                if (pillSprite != null)
                {
                    paused.sprite = pillSprite;
                    paused.type = Image.Type.Sliced;
                    paused.color = UiTheme.Red600;
                }
                else
                {
                    paused.color = UiTheme.Red600;
                }
            }
            PlaceTopLeft(paused.transform, HudLayout.SpeedLeft + (HudLayout.SpeedWidth - HudLayout.SpeedPausedWidth) * 0.5f,
                HudLayout.SpeedTop - HudLayout.SpeedPausedHeight - 2f, HudLayout.SpeedPausedWidth, HudLayout.SpeedPausedHeight);
            var pausedText = MakeText(ctx, paused.transform, "PausedText", "PAUSED", 22f, TextAlignmentOptions.Center,
                false, UiTheme.Cream100);
            ApplyFont(pausedText, ctx.BodyBoldFont ?? ctx.BodyFont);
            pausedText.characterSpacing = 1.5f;
            pausedText.verticalAlignment = VerticalAlignmentOptions.Middle;
            StretchFull(pausedText.rectTransform, 6f, 1f, -6f, -1f);
            paused.gameObject.SetActive(false);
        }

        /// <summary>UI-2: Kenney HUD sprite'ini sabit klasorden yukler (yoksa null).</summary>
        private static Sprite FindKenneyHudSprite(string spriteKey)
        {
            string path = HudLayout.KenneySpritePath(spriteKey);
            if (string.IsNullOrEmpty(path)) return null;
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Image ApplyKenneySlice(Image image, Sprite sprite, Color color)
        {
            if (image == null) return null;
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f;
            }
            image.color = color;
            return image;
        }

        private struct ButtonColors
        {
            public Color Normal, Highlighted, Pressed, Selected, Disabled;
            public ButtonColors(Color n, Color h, Color p, Color s, Color d)
            {
                Normal = n; Highlighted = h; Pressed = p; Selected = s; Disabled = d;
            }
            public ColorBlock ToBlock()
            {
                return new ColorBlock
                {
                    normalColor = Normal, highlightedColor = Highlighted, pressedColor = Pressed,
                    selectedColor = Selected, disabledColor = Disabled, colorMultiplier = 1f,
                    fadeDuration = UiTheme.ButtonFadeDuration
                };
            }
        }

        private static string LegacyModeIconKey(BuilderContext ctx)
        {
            // Ay ikonu: AI ikon kümesinde ay yoksa eski game-icons "moon" yedeği kullanılır.
            if (FindSprite(ctx, "moon") != null) return "moon";
            return UiTheme.HudCreditIconKey;
        }

        private static void PlaceTopLeft(Transform child, float x, float y, float width, float height)
        {
            var rect = child.GetComponent<RectTransform>();
            if (rect == null) rect = child.gameObject.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void PlaceAt(GameObject obj, float x, float y, float width, float height)
        {
            PlaceTopLeft(obj.transform, x, y, width, height);
        }

        private static void AnchorTopCenter(GameObject obj, float x, float y, float width, float height)
        {
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(x, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void StretchFull(RectTransform rect, float left, float bottom, float right, float top)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(right, top);
        }

        private static void MakeHudCellIcon(BuilderContext ctx, Transform cell, string name, string spriteKey,
            float x, float y)
        {
            var obj = Child(cell, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            Sprite sprite = FindSprite(ctx, spriteKey);
            if (sprite == null)
            {
                string legacy = LegacyHudIconKey(spriteKey);
                if (legacy != null) sprite = FindSprite(ctx, legacy);
            }
            if (sprite != null) image.sprite = sprite;
            PlaceTopLeft(obj.transform, x, y, 34f, 34f);
        }

        private static TextMeshProUGUI MakeHudCellLabel(BuilderContext ctx, Transform cell, string name, string text,
            float x, float y, float width, string uppercaseText = null, float minSize = 15f)
        {
            var label = MakeTextRole(ctx, cell, name, uppercaseText ?? text, TextRole.HudLabel,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink600);
            label.fontSize = UiTheme.HudLabelFontSize;
            label.fontSizeMax = UiTheme.HudLabelFontSize;
            label.fontSizeMin = minSize;
            label.enableAutoSizing = true;
            label.characterSpacing = 1.2f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(label.transform, x, y, width, 27f);
            return label;
        }

        private static TextMeshProUGUI MakeHudCellValue(BuilderContext ctx, Transform cell, string name, string text,
            float x, float y, float width, float fontSize)
        {
            var value = MakeTextRole(ctx, cell, name, text, TextRole.HudValue,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink900);
            value.fontSize = fontSize;
            value.fontSizeMax = fontSize;
            value.fontSizeMin = 20f;
            value.enableAutoSizing = true;
            value.textWrappingMode = TextWrappingModes.NoWrap;
            value.overflowMode = TextOverflowModes.Ellipsis;
            value.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(value.transform, x, y, width, 40f);
            return value;
        }

        // Geriye uyum: AIH ikonu eksikse eski game-icons dosya adı (yedek zinciri).
        private static string LegacyHudIconKey(string spriteKey)
        {
            switch (spriteKey)
            {
                case UiTheme.HudCashIconKey: return "cash";
                case UiTheme.HudReputationIconKey: return "star-medal";
                case UiTheme.HudHeatIconKey: return "flame";
                case UiTheme.HudTrustLowIconKey:
                case UiTheme.HudTrustMedIconKey:
                case UiTheme.HudTrustHighIconKey: return "thumb-up";
                case UiTheme.HudSatisfactionIconKey: return "meeple-group";
                case UiTheme.HudCommissionerIconKey: return "police-badge";
                case UiTheme.HudCreditIconKey: return "credits-currency";
                default: return null;
            }
        }
    }
}
#endif
