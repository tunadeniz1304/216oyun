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
    /// House Edge/Build/Rebuild All Scenes). Bilinen kökler (Canvas,
    /// EventSystem, Systems, Main Camera, Global Light 2D) her koşuda
    /// silinip yeniden kurulur; UI prefab'ları Assets/_Project/Prefabs/UI/
    /// altında aynı isimlerle yenilenir. Katalog, fontlar, sprite ve ses
    /// klipleri AssetDatabase yolundan bulunur; bulunamazsa uyarı verilir
    /// ama kurulum çökmeden tamamlanır.
    ///
    /// Canvas: 1920×1080 referans, ScaleWithScreenSize, match 0.5 (D-17).
    /// EventSystem: InputSystemUIInputModule (yeni Input System).
    /// Venue ızgarası: Grid cellSize (1, 0.5) izometrik taban.
    /// </summary>
    public static partial class SceneBuilder
    {
        // ------------------------------------------------------------------
        // RP-4 CityMap diorama paneli (R-04 referans düzeni)
        // 1920x1080 referans: sol-orta 16:9 diorama, sağ 460px sütun
        // (CITY LEADERBOARD + CITY MILESTONES), sağ altta altın RETURN TO
        // CASINO + krem WORLD STATS, sol altta MAP ZOOM kapsülü.
        // ------------------------------------------------------------------

        private const float CityMapLeftX = 24f;
        private const float CityMapTopY = 152f;
        private const float CityMapWidthPx = CityMapPanel.MapWidth;   // 1380 (16:9 -> 776)
        private const float CityMapHeightPx = CityMapPanel.MapHeight; // 776
        private const float CityMapRightX = 1436f;
        private const float CityMapRightWidth = 460f;
        private const float CityMapCardGap = 14f;

        private enum CityMapButtonKind
        {
            Gold = 0,
            Green = 1,
            Cream = 2
        }

        private static Color CityMapAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        // Referans kartlari yumusak kisa golgeli (0 4px 10px rgba(0,0,0,.28)).
        private static void CityMapAddShadow(GameObject obj, float alpha = 0.34f, float yOffset = -4f)
        {
            if (obj == null) return;
            Shadow shadow = obj.AddComponent<Shadow>();
            shadow.effectColor = CityMapAlpha(Color.black, alpha);
            shadow.effectDistance = new Vector2(0f, yOffset);
            shadow.useGraphicAlpha = true;
        }

        private static Image CityMapCard(BuilderContext ctx, Transform parent, string name, bool navy,
            float x, float y, float width, float height)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            Image image = obj.GetComponent<Image>();
            Sprite sprite = navy
                ? FindSprite(ctx, "ui_panel_frame_ai_dark", "ui_panel_frame_ai_a")
                : FindSprite(ctx, "ui_card_cream_a", "ui_panel_frame_ai_a");
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = navy ? UiTheme.ModalDimColor : UiTheme.PanelColor;
            }
            PlaceFixed(obj, x, y, width, height);
            CityMapAddShadow(obj, 0.38f, -5f);
            return image;
        }

        private static Image CityMapRoundedImage(BuilderContext ctx, Transform parent, string name,
            params string[] spriteKeys)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            Image image = obj.GetComponent<Image>();
            Sprite sprite = FindSprite(ctx, spriteKeys);
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = UiTheme.PanelColor;
            }
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI CityMapText(BuilderContext ctx, Transform parent, string name, string text,
            float size, TextAlignmentOptions alignment, Color color, bool bold = false)
        {
            TextMeshProUGUI tmp = MakeText(ctx, parent, name, text, size, alignment, false, color);
            if (bold) tmp.fontStyle = FontStyles.Bold;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static void CityMapPlace(TextMeshProUGUI tmp, float x, float y, float width, float height,
            bool noWrap = false, bool ellipsis = false, bool autoSize = false, float minSize = 10f)
        {
            PlaceFixed(tmp.gameObject, x, y, width, height);
            if (noWrap) tmp.textWrappingMode = TextWrappingModes.NoWrap;
            if (ellipsis) tmp.overflowMode = TextOverflowModes.Ellipsis;
            if (autoSize)
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMax = tmp.fontSize;
                tmp.fontSizeMin = minSize;
            }
        }

        private static Button CityMapButton(BuilderContext ctx, Transform parent, string name, string label,
            float fontSize, CityMapButtonKind kind)
        {
            if (kind == CityMapButtonKind.Gold)
            {
                return MakeButton(ctx, parent, name, label, fontSize);
            }
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            Image image = obj.GetComponent<Image>();
            Sprite sprite = kind == CityMapButtonKind.Green
                ? FindSprite(ctx, "ui_button_green_a")
                : FindSprite(ctx, "ui_button_cream_a");
            bool hasSprite = sprite != null;
            if (hasSprite)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = kind == CityMapButtonKind.Green ? UiTheme.BarFillColor : UiTheme.PanelColor;
            }
            Button button = obj.GetComponent<Button>();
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
            rect.offsetMin = new Vector2(8f, 2f);
            rect.offsetMax = new Vector2(-8f, -2f);
            TextMeshProUGUI tmp = labelObj.AddComponent<TextMeshProUGUI>();
            tmp.text = label;
            tmp.fontSize = fontSize;
            tmp.fontSizeMax = fontSize;
            tmp.fontSizeMin = Mathf.Min(18f, fontSize);
            tmp.enableAutoSizing = true;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = kind == CityMapButtonKind.Green ? UiTheme.ButtonTextColor : UiTheme.TextColor;
            tmp.raycastTarget = false;
            if (ctx.BodyFont != null)
            {
                tmp.font = ctx.BodyFont;
                if (ctx.BodyFont.material != null) tmp.material = ctx.BodyFont.material;
            }
            return button;
        }

        private static Image CityMapProgressBar(BuilderContext ctx, Transform parent, string name,
            float x, float y, float width, float height, Color trackColor, Color fillColor)
        {
            GameObject bgObj = Child(parent, name, typeof(RectTransform), typeof(Image));
            Image bg = bgObj.GetComponent<Image>();
            bg.color = trackColor;
            bg.raycastTarget = false;
            PlaceFixed(bgObj, x, y, width, height);

            GameObject fillObj = Child(bgObj.transform, "ProgressFill", typeof(RectTransform), typeof(Image));
            Image fill = fillObj.GetComponent<Image>();
            fill.color = fillColor;
            fill.raycastTarget = false;
            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0.5f);
            fillRect.anchorMax = new Vector2(0f, 0.5f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = new Vector2(width, height);
            return fill;
        }

        private static Sprite CityMapFindVenuePinSprite()
        {
            // P6 (PR #66) Items/ altinda mekan binasi pini getirir; varsa detay kartinda kullanilir.
            string[] candidates =
            {
                "Assets/_Project/Art/Generated/Items/map_pin_venue_a.png",
                "Assets/_Project/Art/Generated/Items/map_pin_venue.png"
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(candidates[i]);
                if (sprite != null) return sprite;
            }
            return null;
        }

        private static void BuildCityMapPanel(BuilderContext ctx, Transform root)
        {
            var panelComponent = root.gameObject.AddComponent<CityMapPanel>();

            // Kok: tam ekran seffaf katman (kamera arka plani koyu slate; HUD
            // ayri prefab oldugu icin ustte kalir, kartlar yalniz kendi alanini kaplar).
            GameObject canvasObj = Child(root, "CityMapRoot", typeof(RectTransform));
            RectTransform canvasRect = canvasObj.GetComponent<RectTransform>();
            canvasRect.anchorMin = Vector2.zero;
            canvasRect.anchorMax = Vector2.one;
            canvasRect.offsetMin = Vector2.zero;
            canvasRect.offsetMax = Vector2.zero;
            Transform canvasRoot = canvasObj.transform;

            // ------------------------------------------------------------
            // 1) Diorama haritasi: 1380x776 = tam 16:9, preserveAspect
            // ------------------------------------------------------------
            GameObject mapRoot = Child(canvasRoot, "MapRoot", typeof(RectTransform), typeof(Image));
            Image mapRootImage = mapRoot.GetComponent<Image>();
            mapRootImage.color = Color.clear;
            mapRootImage.raycastTarget = false;
            PlaceFixed(mapRoot, CityMapLeftX, CityMapTopY, CityMapWidthPx, CityMapHeightPx);

            GameObject mapImageObj = Child(mapRoot.transform, "MapImage", typeof(RectTransform), typeof(Image));
            RectTransform mapImageRect = mapImageObj.GetComponent<RectTransform>();
            mapImageRect.anchorMin = Vector2.zero;
            mapImageRect.anchorMax = Vector2.one;
            mapImageRect.offsetMin = Vector2.zero;
            mapImageRect.offsetMax = Vector2.zero;
            Image mapImage = mapImageObj.GetComponent<Image>();
            mapImage.color = Color.white;
            mapImage.preserveAspect = true;
            mapImage.raycastTarget = false;
            Sprite mapSprite = FindSprite(ctx, "map_city_overview", "map_city");
            if (mapSprite != null) mapImage.sprite = mapSprite;
            else Debug.LogWarning("[SceneBuilder] City map sprite bulunamadi (map_city_overview/map_city).");

            var pinsRoot = Child(mapRoot.transform, "PinsRoot", typeof(RectTransform));
            RectTransform pinsRect = pinsRoot.GetComponent<RectTransform>();
            pinsRect.anchorMin = Vector2.zero;
            pinsRect.anchorMax = Vector2.one;
            pinsRect.offsetMin = Vector2.zero;
            pinsRect.offsetMax = Vector2.zero;

            // ------------------------------------------------------------
            // 2) Sol ust baslik: pusula + CITY OVERVIEW: HARBOR BAY
            //    (HUD kapsulu ~102px + LICENSED 113px altinda baslar)
            // ------------------------------------------------------------
            Image compass = CityMapRoundedImage(ctx, canvasRoot, "CompassBadge",
                "ui_pill_bg_a", "ui_card_cream_a", "ui_panel_frame_ai_a");
            PlaceFixed(compass.gameObject, 24f, 120f, 38f, 38f);
            CityMapAddShadow(compass.gameObject, 0.3f, -3f);
            TextMeshProUGUI compassText = CityMapText(ctx, compass.transform, "CompassText", "N",
                20f, TextAlignmentOptions.Center, UiTheme.TextColor, true);
            RectTransform compassTextRect = compassText.GetComponent<RectTransform>();
            compassTextRect.anchorMin = Vector2.zero;
            compassTextRect.anchorMax = Vector2.one;
            compassTextRect.offsetMin = Vector2.zero;
            compassTextRect.offsetMax = Vector2.zero;
            compassText.alignment = TextAlignmentOptions.Center;

            TextMeshProUGUI titleText = CityMapText(ctx, canvasRoot, "TitleText",
                "CITY OVERVIEW: HARBOR BAY", 34f, TextAlignmentOptions.MidlineLeft, Color.white, true);
            CityMapPlace(titleText, 72f, 116f, 620f, 44f, true, false, true, 24f);
            titleText.characterSpacing = 4f;

            TextMeshProUGUI summaryText = CityMapText(ctx, canvasRoot, "SummaryText", "",
                14f, TextAlignmentOptions.TopRight, CityMapAlpha(Color.white, 0.78f), false);
            CityMapPlace(summaryText, 700f, 104f, 700f, 58f, false, true, false);
            summaryText.lineSpacing = 2f;

            // ------------------------------------------------------------
            // 3) Sol alt: MAP ZOOM / VIEW kapsulu + mahalle dugmeleri
            // ------------------------------------------------------------
            Image footer = CityMapRoundedImage(ctx, canvasRoot, "MapFooterBar",
                "ui_pill_bg_a", "ui_card_cream_a", "ui_panel_frame_ai_a");
            PlaceFixed(footer.gameObject, 24f, 992f, 720f, 60f);
            CityMapAddShadow(footer.gameObject, 0.34f, -4f);

            TextMeshProUGUI mapInfo = CityMapText(ctx, footer.transform, "MapInfoText",
                "MAP ZOOM: 100%  |  VIEW: CASINO VENUES", 17f,
                TextAlignmentOptions.MidlineLeft, UiTheme.TextColor, false);
            CityMapPlace(mapInfo, 20f, 0f, 350f, 60f, true, false, false);

            string[] hoodButtons = { "NeighborhoodHarborButton", "NeighborhoodMarketButton", "NeighborhoodSeasideButton" };
            string[] hoodLabels = { "HARBOR", "MARKET", "SEASIDE" };
            for (int i = 0; i < hoodButtons.Length; i++)
            {
                Button hoodButton = MakeButton(ctx, footer.transform, hoodButtons[i], hoodLabels[i], 16f);
                PlaceFixed(hoodButton.gameObject, 376f + i * 112f, 9f, 106f, 42f);
            }

            TextMeshProUGUI mapHint = CityMapText(ctx, canvasRoot, "MapHintText",
                "Tap a neighborhood or a pin for details.", 15f,
                TextAlignmentOptions.MidlineLeft, CityMapAlpha(Color.white, 0.62f), false);
            CityMapPlace(mapHint, 28f, 936f, 700f, 24f, true, true, false);

            // ------------------------------------------------------------
            // 4) Secili pin detay karti (krem, harita sol-alt ustunde)
            //    Global x=44..564, y=636..904 -> harita icinde 20..540 / 484..752
            // ------------------------------------------------------------
            Image detailCard = CityMapCard(ctx, canvasRoot, "DetailCard", false, 44f, 636f, 520f, 268f);
            Transform detail = detailCard.transform;
            Sprite venuePinSprite = CityMapFindVenuePinSprite();
            bool hasVenueIcon = venuePinSprite != null;
            if (hasVenueIcon)
            {
                GameObject iconObj = Child(detail, "DetailVenueIcon", typeof(RectTransform), typeof(Image));
                Image icon = iconObj.GetComponent<Image>();
                icon.sprite = venuePinSprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                PlaceFixed(iconObj, 418f, 12f, 84f, 84f);
            }
            float detailTextWidth = hasVenueIcon ? 376f : 482f;
            TextMeshProUGUI detailTitle = CityMapText(ctx, detail, "DetailTitleText", "Select a pin",
                23f, TextAlignmentOptions.MidlineLeft, UiTheme.TextColor, true);
            CityMapPlace(detailTitle, 18f, 10f, detailTextWidth, 34f, true, true, true, 15f);

            TextMeshProUGUI detailBody = CityMapText(ctx, detail, "DetailBodyText", "",
                16f, TextAlignmentOptions.TopLeft, UiTheme.DimTextColor, false);
            CityMapPlace(detailBody, 18f, 46f, detailTextWidth, 122f, false, true, false);
            detailBody.lineSpacing = 1f;

            TextMeshProUGUI detailLock = CityMapText(ctx, detail, "DetailLockText", "",
                16f, TextAlignmentOptions.MidlineLeft, UiTheme.DangerColor, true);
            CityMapPlace(detailLock, 18f, 170f, 482f, 26f, false, true, true, 12f);

            Button buyButton = CityMapButton(ctx, detail, "BuyButton", "Buy venue", 20f, CityMapButtonKind.Green);
            PlaceFixed(buyButton.gameObject, 18f, 206f, 200f, 46f);
            CityMapAddShadow(buyButton.gameObject, 0.28f, -3f);

            // ------------------------------------------------------------
            // 5) Sag sutun: CITY LEADERBOARD (navy + altin cerceve)
            // ------------------------------------------------------------
            float leaderboardHeight = 424f;
            Image leaderboardCard = CityMapCard(ctx, canvasRoot, "CityLeaderboardCard", true,
                CityMapRightX, CityMapTopY, CityMapRightWidth, leaderboardHeight);
            Transform leaderboard = leaderboardCard.transform;
            Sprite trophySprite = FindSprite(ctx, "icon_ai_star_a", "icon_ai_cash_a");
            float cardTitleX = 20f;
            if (trophySprite != null)
            {
                GameObject iconObj = Child(leaderboard, "LeaderboardIcon", typeof(RectTransform), typeof(Image));
                Image icon = iconObj.GetComponent<Image>();
                icon.sprite = trophySprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                PlaceFixed(iconObj, 18f, 16f, 28f, 28f);
                cardTitleX = 54f;
            }
            TextMeshProUGUI leaderboardTitle = CityMapText(ctx, leaderboard, "LeaderboardTitleText",
                "CITY LEADERBOARD", 24f, TextAlignmentOptions.MidlineLeft, Color.white, true);
            CityMapPlace(leaderboardTitle, cardTitleX, 12f, 460f - cardTitleX - 16f, 36f, true, true, false);

            var leaderboardRows = Child(leaderboard, "LeaderboardRows", typeof(RectTransform));
            RectTransform lrRect = leaderboardRows.GetComponent<RectTransform>();
            lrRect.anchorMin = Vector2.zero;
            lrRect.anchorMax = Vector2.one;
            lrRect.offsetMin = Vector2.zero;
            lrRect.offsetMax = Vector2.zero;
            for (int i = 0; i < 5; i++)
            {
                float rowY = 58f + i * 70f;
                GameObject row = Child(leaderboardRows.transform, "LeaderboardRow" + (i + 1), typeof(RectTransform));
                PlaceFixed(row, 16f, rowY, 428f, 64f);

                Image rowBorder = CityMapRoundedImage(ctx, row.transform, "RowBorder",
                    "ui_card_cream_a", "ui_pill_bg_a");
                rowBorder.color = CityMapAlpha(UiTheme.AccentGold, 0.8f);
                PlaceFixed(rowBorder.gameObject, 0f, 0f, 428f, 64f);
                CityMapAddShadow(rowBorder.gameObject, 0.25f, -2f);

                Image rowFill = CityMapRoundedImage(ctx, row.transform, "RowFill",
                    "ui_card_cream_a", "ui_pill_bg_a");
                rowFill.color = UiTheme.ModalDimColor;
                PlaceFixed(rowFill.gameObject, 2f, 2f, 424f, 60f);

                TextMeshProUGUI rankText = CityMapText(ctx, row.transform, "RankText", "#" + (i + 1),
                    22f, TextAlignmentOptions.MidlineLeft, UiTheme.AccentGold, true);
                CityMapPlace(rankText, 12f, 8f, 46f, 44f, true, false, true, 16f);

                TextMeshProUGUI nameText = CityMapText(ctx, row.transform, "NameText", "",
                    19f, TextAlignmentOptions.MidlineLeft, Color.white, true);
                CityMapPlace(nameText, 58f, 6f, 184f, 28f, true, true, true, 13f);

                TextMeshProUGUI weeklyText = CityMapText(ctx, row.transform, "WeeklyText", "",
                    16f, TextAlignmentOptions.MidlineRight, Color.white, true);
                CityMapPlace(weeklyText, 242f, 6f, 176f, 28f, true, true, true, 11f);

                TextMeshProUGUI metaText = CityMapText(ctx, row.transform, "MetaText", "",
                    14f, TextAlignmentOptions.MidlineLeft, CityMapAlpha(Color.white, 0.82f), false);
                CityMapPlace(metaText, 58f, 33f, 356f, 22f, true, true, true, 10f);

                CityMapProgressBar(ctx, row.transform, "ProgressBg", 58f, 55f, 354f, 5f,
                    CityMapAlpha(Color.white, 0.18f), UiTheme.AccentGold);
            }
            TextMeshProUGUI leaderboardFooter = CityMapText(ctx, leaderboard, "LeaderboardFooterText", "",
                15f, TextAlignmentOptions.Center, CityMapAlpha(Color.white, 0.75f), false);
            CityMapPlace(leaderboardFooter, 16f, 338f, 428f, 64f, false, true, false);
            leaderboardFooter.lineSpacing = 4f;

            // ------------------------------------------------------------
            // 6) Sag sutun: CITY MILESTONES (navy kart + 3 krem satir)
            // ------------------------------------------------------------
            float milestonesTop = CityMapTopY + leaderboardHeight + CityMapCardGap;
            float milestonesHeight = 360f;
            Image milestonesCard = CityMapCard(ctx, canvasRoot, "CityMilestonesCard", true,
                CityMapRightX, milestonesTop, CityMapRightWidth, milestonesHeight);
            Transform milestones = milestonesCard.transform;
            Sprite milestoneIconSprite = FindSprite(ctx, "icon_ai_event_badge_a", "icon_ai_star_a");
            if (milestoneIconSprite != null)
            {
                GameObject iconObj = Child(milestones, "MilestonesIcon", typeof(RectTransform), typeof(Image));
                Image icon = iconObj.GetComponent<Image>();
                icon.sprite = milestoneIconSprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                PlaceFixed(iconObj, 18f, 15f, 28f, 28f);
            }
            float milestonesTitleX = milestoneIconSprite != null ? 54f : 20f;
            TextMeshProUGUI milestonesTitle = CityMapText(ctx, milestones, "MilestonesTitleText",
                "CITY MILESTONES", 24f, TextAlignmentOptions.MidlineLeft, Color.white, true);
            CityMapPlace(milestonesTitle, milestonesTitleX, 11f, 460f - milestonesTitleX - 16f, 36f, true, true, false);

            var milestonesRoot = Child(milestones, "MilestonesRoot", typeof(RectTransform));
            RectTransform msRect = milestonesRoot.GetComponent<RectTransform>();
            msRect.anchorMin = Vector2.zero;
            msRect.anchorMax = Vector2.one;
            msRect.offsetMin = Vector2.zero;
            msRect.offsetMax = Vector2.zero;
            for (int i = 0; i < 3; i++)
            {
                float rowY = 52f + i * 98f;
                Image row = CityMapRoundedImage(ctx, milestonesRoot.transform, "MilestoneRow" + (i + 1),
                    "ui_card_cream_a", "ui_panel_frame_ai_a");
                if (row.sprite == null) row.color = UiTheme.PanelColor;
                PlaceFixed(row.gameObject, 16f, rowY, 428f, 92f);
                CityMapAddShadow(row.gameObject, 0.26f, -3f);

                TextMeshProUGUI tickText = CityMapText(ctx, row.transform, "TickText", "•",
                    13f, TextAlignmentOptions.Center, UiTheme.BarFillColor, true);
                CityMapPlace(tickText, 10f, 9f, 30f, 24f, true, false, true, 9f);

                TextMeshProUGUI nameText = CityMapText(ctx, row.transform, "NameText", "",
                    17f, TextAlignmentOptions.MidlineLeft, UiTheme.TextColor, true);
                CityMapPlace(nameText, 42f, 7f, 236f, 24f, true, true, true, 12f);

                TextMeshProUGUI descText = CityMapText(ctx, row.transform, "DescText", "",
                    13f, TextAlignmentOptions.TopLeft, UiTheme.DimTextColor, false);
                CityMapPlace(descText, 42f, 29f, 236f, 34f, false, true, true, 10f);

                TextMeshProUGUI rewardText = CityMapText(ctx, row.transform, "RewardText", "",
                    12f, TextAlignmentOptions.MidlineLeft, UiTheme.DimTextColor, false);
                CityMapPlace(rewardText, 42f, 62f, 236f, 18f, true, true, true, 9f);

                CityMapProgressBar(ctx, row.transform, "ProgressBg", 42f, 81f, 236f, 5f,
                    CityMapAlpha(UiTheme.DimTextColor, 0.28f), UiTheme.BarFillColor);

                Image badgeBg = CityMapRoundedImage(ctx, row.transform, "BadgeBg",
                    "ui_pill_bg_a", "ui_card_cream_a");
                badgeBg.color = CityMapAlpha(UiTheme.AccentGold, 0.55f);
                PlaceFixed(badgeBg.gameObject, 286f, 26f, 128f, 40f);
                TextMeshProUGUI badgeText = CityMapText(ctx, badgeBg.transform, "BadgeText", "",
                    12f, TextAlignmentOptions.Center, UiTheme.TextColor, true);
                RectTransform badgeTextRect = badgeText.GetComponent<RectTransform>();
                badgeTextRect.anchorMin = Vector2.zero;
                badgeTextRect.anchorMax = Vector2.one;
                badgeTextRect.offsetMin = new Vector2(4f, 0f);
                badgeTextRect.offsetMax = new Vector2(-4f, 0f);
                badgeText.textWrappingMode = TextWrappingModes.NoWrap;
                badgeText.overflowMode = TextOverflowModes.Ellipsis;
                badgeText.enableAutoSizing = true;
                badgeText.fontSizeMax = 12f;
                badgeText.fontSizeMin = 8.5f;
            }

            // ------------------------------------------------------------
            // 7) Sag alt: krem aksiyon cubugu icinde altin RETURN TO CASINO
            //    + krem WORLD STATS (referans R-04 alt sag panel)
            // ------------------------------------------------------------
            float actionBarY = 980f;
            Image actionBar = CityMapRoundedImage(ctx, canvasRoot, "ActionBar",
                "ui_pill_bg_a", "ui_card_cream_a", "ui_panel_frame_ai_a");
            if (actionBar.sprite == null) actionBar.color = UiTheme.PanelColor;
            PlaceFixed(actionBar.gameObject, CityMapRightX, actionBarY, CityMapRightWidth, 80f);
            CityMapAddShadow(actionBar.gameObject, 0.4f, -4f);

            Button leaveButton = CityMapButton(ctx, actionBar.transform, "LeaveButton", "RETURN TO CASINO", 22f,
                CityMapButtonKind.Gold);
            PlaceFixed(leaveButton.gameObject, 14f, 12f, 260f, 56f);
            CityMapAddShadow(leaveButton.gameObject, 0.24f, -3f);
            Button rankingsButton = CityMapButton(ctx, actionBar.transform, "RankingsButton", "WORLD STATS", 20f,
                CityMapButtonKind.Cream);
            PlaceFixed(rankingsButton.gameObject, 286f, 12f, 160f, 56f);
            CityMapAddShadow(rankingsButton.gameObject, 0.22f, -3f);

            // Eski liste yolu icin gorunmez uyumluluk koku.
            var venuesRoot = Child(canvasRoot, "VenuesRoot", typeof(RectTransform));
            RectTransform venuesRect = venuesRoot.GetComponent<RectTransform>();
            venuesRect.anchorMin = Vector2.zero;
            venuesRect.anchorMax = Vector2.one;
            venuesRect.offsetMin = Vector2.zero;
            venuesRect.offsetMax = Vector2.zero;
            venuesRoot.SetActive(false);

            // ------------------------------------------------------------
            // 8) W2c taşınma onay penceresi (lacivert+altin modal)
            // ------------------------------------------------------------
            var confirm = Child(canvasRoot, "RelocationConfirmPanel", typeof(RectTransform), typeof(Image));
            Image confirmHit = confirm.GetComponent<Image>();
            confirmHit.color = Color.clear;
            PlaceFixed(confirm, 600f, 230f, 720f, 620f);

            GameObject confirmDimObj = Child(confirm.transform, "ConfirmDim", typeof(RectTransform), typeof(Image));
            Image confirmDim = confirmDimObj.GetComponent<Image>();
            confirmDim.color = UiTheme.ModalDimColor;
            RectTransform confirmDimRect = confirmDimObj.GetComponent<RectTransform>();
            confirmDimRect.anchorMin = Vector2.zero;
            confirmDimRect.anchorMax = Vector2.one;
            confirmDimRect.offsetMin = new Vector2(-600f, -230f);
            confirmDimRect.offsetMax = new Vector2(600f, 230f);

            Image dialogBg = CityMapRoundedImage(ctx, confirm.transform, "DialogBg",
                "ui_panel_frame_ai_dark");
            if (dialogBg.sprite == null) dialogBg.color = UiTheme.ModalDimColor;
            PlaceFixed(dialogBg.gameObject, 0f, 0f, 720f, 620f);

            TextMeshProUGUI confirmTitle = CityMapText(ctx, confirm.transform, "TitleText", "Relocate?",
                30f, TextAlignmentOptions.MidlineLeft, Color.white, true);
            CityMapPlace(confirmTitle, 24f, 18f, 672f, 48f, true, true, false);

            TextMeshProUGUI confirmBody = CityMapText(ctx, confirm.transform, "BodyText", "",
                21f, TextAlignmentOptions.TopLeft, CityMapAlpha(Color.white, 0.92f), false);
            CityMapPlace(confirmBody, 24f, 78f, 672f, 258f, false, true, false);
            confirmBody.lineSpacing = 6f;

            Button itemsModeButton = CityMapButton(ctx, confirm.transform, "ItemsModeButton",
                "Items: move (unfitting sold)", 20f, CityMapButtonKind.Cream);
            PlaceFixed(itemsModeButton.gameObject, 24f, 350f, 672f, 54f);
            Button oldVenueButton = CityMapButton(ctx, confirm.transform, "OldVenueButton",
                "Old venue: sold", 20f, CityMapButtonKind.Cream);
            PlaceFixed(oldVenueButton.gameObject, 24f, 414f, 672f, 54f);
            Button confirmButton = CityMapButton(ctx, confirm.transform, "ConfirmButton",
                "Confirm relocation", 22f, CityMapButtonKind.Gold);
            PlaceFixed(confirmButton.gameObject, 24f, 518f, 328f, 64f);
            Button cancelButton = CityMapButton(ctx, confirm.transform, "CancelButton",
                "Cancel", 22f, CityMapButtonKind.Cream);
            PlaceFixed(cancelButton.gameObject, 368f, 518f, 328f, 64f);
            confirm.SetActive(false);

            // Pin gorselleri prefab'a seri referans olarak baglanir (runtime sprite yuklemesi yok).
            SetSerializedRef(panelComponent, "pinCasinoSprite", FindSprite(ctx, "ui_pin_casino_a"));
            SetSerializedRef(panelComponent, "pinClubSprite", FindSprite(ctx, "ui_pin_club_a"));
            SetSerializedRef(panelComponent, "pinDiceSprite", FindSprite(ctx, "ui_pin_dice_a"));
            SetSerializedRef(panelComponent, "pinBreezeSprite", FindSprite(ctx, "ui_pin_breeze_a"));
            SetSerializedRef(panelComponent, "pinYouSprite", FindSprite(ctx, "ui_pin_you_a"));
            // Yuvarlak etiket kapsulu: yalniz kapsul/kart sprite'i (buyuk 9-slice
            // cerceve 34-40px kapsulde bozulmasin); yoksa duz krem renk yedegi.
            SetSerializedRef(panelComponent, "pinLabelSprite",
                FindSprite(ctx, "ui_pill_bg_a", "ui_card_cream_a"));
        }

        private static void BuildCityMapScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            CreateSystems(scene, ctx, delegate (GameObject systems)
            {
                systems.AddComponent<RelocationManager>();
                systems.AddComponent<CityMapController>();
                systems.AddComponent<MilestoneManager>();
            });
            InstantiatePanel(ctx, "HudPanel", canvas);
            InstantiatePanel(ctx, "CityMapPanel", canvas);
            InstantiatePanel(ctx, "RankingPanel", canvas);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "ToastView", canvas);
        }
    }
}
#endif
