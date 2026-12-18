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
            CityMapAddShadow(obj, 0.42f, -6f);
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
                // R7: Pasif secenek butonu koyu metinle okunur kalacak kadar
                // acik krem-gri kalir (eski 0.72 gri + %80 alfa kontrasti dusuruyordu).
                disabledColor = new Color(0.80f, 0.79f, 0.75f, 0.96f),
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
                "CITY OVERVIEW: HARBOR CITY", 34f, TextAlignmentOptions.MidlineLeft, Color.white, true);
            CityMapPlace(titleText, 72f, 116f, 600f, 44f, true, false, true, 24f);
            titleText.characterSpacing = 4f;

            TextMeshProUGUI summaryText = CityMapText(ctx, canvasRoot, "SummaryText", "",
                17f, TextAlignmentOptions.TopRight, CityMapAlpha(Color.white, 0.94f), false);
            CityMapPlace(summaryText, 684f, 102f, 720f, 58f, false, true, false);
            summaryText.lineSpacing = 0f;

            // ------------------------------------------------------------
            // 3) Sol alt: MAP ZOOM / VIEW kapsulu + mahalle dugmeleri
            //    (x=24..744, y=984..1056; sag aksiyon cubugu ile ayni hizada)
            // ------------------------------------------------------------
            Image footer = CityMapRoundedImage(ctx, canvasRoot, "MapFooterBar",
                "ui_pill_bg_a", "ui_card_cream_a", "ui_panel_frame_ai_a");
            PlaceFixed(footer.gameObject, 24f, 984f, 720f, 72f);
            CityMapAddShadow(footer.gameObject, 0.34f, -4f);

            TextMeshProUGUI mapInfo = CityMapText(ctx, footer.transform, "MapInfoText",
                "MAP ZOOM: 100%  |  VIEW: CASINO VENUES", 17f,
                TextAlignmentOptions.MidlineLeft, UiTheme.TextColor, false);
            CityMapPlace(mapInfo, 18f, 0f, 352f, 72f, true, false, false);

            string[] hoodButtons = { "NeighborhoodHarborButton", "NeighborhoodMarketButton", "NeighborhoodSeasideButton" };
            string[] hoodLabels = { "HARBOR", "MARKET", "SEASIDE" };
            for (int i = 0; i < hoodButtons.Length; i++)
            {
                Button hoodButton = MakeButton(ctx, footer.transform, hoodButtons[i], hoodLabels[i], 17f);
                PlaceFixed(hoodButton.gameObject, 380f + i * 104f, 14f, 96f, 44f);
            }

            TextMeshProUGUI mapHint = CityMapText(ctx, canvasRoot, "MapHintText",
                "Tap a neighborhood or a pin for details.", 16f,
                TextAlignmentOptions.MidlineLeft, CityMapAlpha(Color.white, 0.82f), false);
            CityMapPlace(mapHint, 28f, 940f, 700f, 24f, true, true, false);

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
                PlaceFixed(iconObj, 416f, 12f, 84f, 84f);
            }
            float detailTextWidth = hasVenueIcon ? 384f : 480f;
            TextMeshProUGUI detailTitle = CityMapText(ctx, detail, "DetailTitleText", "Select a pin",
                24f, TextAlignmentOptions.MidlineLeft, UiTheme.TextColor, true);
            CityMapPlace(detailTitle, 20f, 10f, detailTextWidth, 34f, true, true, true, 16f);

            // R7: govde 16px soluk #56677A yerine 18px koyu lacivert-gri (~8.9:1);
            // satirlar kisaltildi (baslik tekrari ve aksiyon satiri govdeden cikar).
            Color detailInk = UiTheme.Hex("2D3E50");
            TextMeshProUGUI detailBody = CityMapText(ctx, detail, "DetailBodyText", "",
                18f, TextAlignmentOptions.TopLeft, detailInk, false);
            CityMapPlace(detailBody, 20f, 48f, detailTextWidth, 108f, false, true, false);
            detailBody.lineSpacing = -4f;

            TextMeshProUGUI detailLock = CityMapText(ctx, detail, "DetailLockText", "",
                17f, TextAlignmentOptions.MidlineLeft, UiTheme.DangerTextOnCream, true);
            CityMapPlace(detailLock, 20f, 158f, 480f, 28f, true, true, true, 14f);

            Button buyButton = CityMapButton(ctx, detail, "BuyButton", "Buy venue", 21f, CityMapButtonKind.Green);
            PlaceFixed(buyButton.gameObject, 20f, 196f, 224f, 52f);
            CityMapAddShadow(buyButton.gameObject, 0.28f, -3f);

            // ------------------------------------------------------------
            // 5) Sag sutun: CITY LEADERBOARD (navy + altin cerceve)
            // HCI18-R4: baslik/ikon 9-slice altin cizgisinin (ust ~26..29 px) altinda,
            // 32 px guvenli ust paydan baslar; satirlar ve alt yazi kart icine sigar.
            // ------------------------------------------------------------
            float leaderboardHeight = CityMapPanel.LeaderboardHeight;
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
                PlaceFixed(iconObj, 18f, CityMapPanel.CardIconTop, CityMapPanel.CardIconSize, CityMapPanel.CardIconSize);
                cardTitleX = 54f;
            }
            TextMeshProUGUI leaderboardTitle = CityMapText(ctx, leaderboard, "LeaderboardTitleText",
                "CITY LEADERBOARD", 24f, TextAlignmentOptions.MidlineLeft, Color.white, true);
            CityMapPlace(leaderboardTitle, cardTitleX, CityMapPanel.CardTitleTop, 460f - cardTitleX - 16f,
                CityMapPanel.CardTitleHeight, true, true, false);

            var leaderboardRows = Child(leaderboard, "LeaderboardRows", typeof(RectTransform));
            RectTransform lrRect = leaderboardRows.GetComponent<RectTransform>();
            lrRect.anchorMin = Vector2.zero;
            lrRect.anchorMax = Vector2.one;
            lrRect.offsetMin = Vector2.zero;
            lrRect.offsetMax = Vector2.zero;
            for (int i = 0; i < 5; i++)
            {
                float rowY = CityMapPanel.LeaderboardRowTop + i * CityMapPanel.LeaderboardRowPitch;
                float rowH = CityMapPanel.LeaderboardRowHeight;
                GameObject row = Child(leaderboardRows.transform, "LeaderboardRow" + (i + 1), typeof(RectTransform));
                PlaceFixed(row, 16f, rowY, 428f, rowH);

                Image rowBorder = CityMapRoundedImage(ctx, row.transform, "RowBorder",
                    "ui_card_cream_a", "ui_pill_bg_a");
                rowBorder.color = CityMapAlpha(UiTheme.AccentGold, 0.8f);
                PlaceFixed(rowBorder.gameObject, 0f, 0f, 428f, rowH);
                CityMapAddShadow(rowBorder.gameObject, 0.25f, -2f);

                Image rowFill = CityMapRoundedImage(ctx, row.transform, "RowFill",
                    "ui_card_cream_a", "ui_pill_bg_a");
                rowFill.color = UiTheme.ModalDimColor;
                PlaceFixed(rowFill.gameObject, 2f, 2f, 424f, rowH - 4f);

                TextMeshProUGUI rankText = CityMapText(ctx, row.transform, "RankText", "#" + (i + 1),
                    22f, TextAlignmentOptions.MidlineLeft, UiTheme.AccentGold, true);
                CityMapPlace(rankText, 12f, 6f, 42f, 44f, true, false, true, 17f);

                TextMeshProUGUI nameText = CityMapText(ctx, row.transform, "NameText", "",
                    20f, TextAlignmentOptions.MidlineLeft, Color.white, true);
                CityMapPlace(nameText, 56f, 4f, 180f, 27f, true, true, true, 15f);

                TextMeshProUGUI weeklyText = CityMapText(ctx, row.transform, "WeeklyText", "",
                    17f, TextAlignmentOptions.MidlineRight, Color.white, true);
                CityMapPlace(weeklyText, 244f, 4f, 172f, 27f, true, true, true, 13f);

                TextMeshProUGUI metaText = CityMapText(ctx, row.transform, "MetaText", "",
                    16f, TextAlignmentOptions.MidlineLeft, CityMapAlpha(Color.white, 0.94f), false);
                CityMapPlace(metaText, 56f, 29f, 356f, 21f, true, true, true, 12.5f);

                CityMapProgressBar(ctx, row.transform, "ProgressBg", 56f, 51f, 356f, 5f,
                    CityMapAlpha(Color.white, 0.20f), UiTheme.AccentGold);
            }
            TextMeshProUGUI leaderboardFooter = CityMapText(ctx, leaderboard, "LeaderboardFooterText", "",
                17f, TextAlignmentOptions.Center, CityMapAlpha(Color.white, 0.88f), false);
            CityMapPlace(leaderboardFooter, 16f, CityMapPanel.LeaderboardFooterTop, 428f,
                CityMapPanel.LeaderboardFooterHeight, false, true, false);
            leaderboardFooter.lineSpacing = -2f;

            // ------------------------------------------------------------
            // 6) Sag sutun: CITY MILESTONES (navy kart + 3 krem satir)
            // ------------------------------------------------------------
            float milestonesTop = CityMapTopY + leaderboardHeight + CityMapPanel.LeaderboardCardGap;
            // HCI18-R4: baslik altin cizginin altinda (33..63); 3 satir 63..349,
            // kart 360 px (alt kenar 970, aksiyon cubuguna 14 px = LeaderboardCardGap).
            float milestoneRowHeight = CityMapPanel.MilestoneRowHeight;
            float milestoneRowStep = CityMapPanel.MilestoneRowPitch;
            float milestonesHeight = CityMapPanel.MilestonesHeight;
            Image milestonesCard = CityMapCard(ctx, canvasRoot, "CityMilestonesCard", true,
                CityMapRightX, milestonesTop, CityMapRightWidth, milestonesHeight);
            Transform milestones = milestonesCard.transform;
            Sprite milestoneIconSprite = FindSprite(ctx, "map_pin_iso_milestone_a",
                "icon_ai_event_badge_a", "icon_ai_star_a");
            if (milestoneIconSprite != null)
            {
                GameObject iconObj = Child(milestones, "MilestonesIcon", typeof(RectTransform), typeof(Image));
                Image icon = iconObj.GetComponent<Image>();
                icon.sprite = milestoneIconSprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                PlaceFixed(iconObj, 18f, CityMapPanel.CardIconTop, CityMapPanel.CardIconSize, CityMapPanel.CardIconSize);
            }
            float milestonesTitleX = milestoneIconSprite != null ? 54f : 20f;
            TextMeshProUGUI milestonesTitle = CityMapText(ctx, milestones, "MilestonesTitleText",
                "CITY MILESTONES", 24f, TextAlignmentOptions.MidlineLeft, Color.white, true);
            CityMapPlace(milestonesTitle, milestonesTitleX, CityMapPanel.CardTitleTop, 460f - milestonesTitleX - 16f,
                CityMapPanel.CardTitleHeight, true, true, false);

            var milestonesRoot = Child(milestones, "MilestonesRoot", typeof(RectTransform));
            RectTransform msRect = milestonesRoot.GetComponent<RectTransform>();
            msRect.anchorMin = Vector2.zero;
            msRect.anchorMax = Vector2.one;
            msRect.offsetMin = Vector2.zero;
            msRect.offsetMax = Vector2.zero;
            Color milestoneInk = UiTheme.Hex("2D3E50");
            Color milestoneMutedInk = UiTheme.Hex("34465A");
            for (int i = 0; i < 3; i++)
            {
                float rowY = CityMapPanel.MilestoneRowTop + i * milestoneRowStep;
                Image row = CityMapRoundedImage(ctx, milestonesRoot.transform, "MilestoneRow" + (i + 1),
                    "ui_card_cream_a", "ui_panel_frame_ai_a");
                if (row.sprite == null) row.color = UiTheme.PanelColor;
                PlaceFixed(row.gameObject, 16f, rowY, 428f, milestoneRowHeight);
                CityMapAddShadow(row.gameObject, 0.26f, -3f);

                TextMeshProUGUI tickText = CityMapText(ctx, row.transform, "TickText", "•",
                    15f, TextAlignmentOptions.Center, UiTheme.InkGold, true);
                CityMapPlace(tickText, 8f, 6f, 30f, 22f, true, false, true, 12f);

                TextMeshProUGUI nameText = CityMapText(ctx, row.transform, "NameText", "",
                    18f, TextAlignmentOptions.MidlineLeft, UiTheme.Ink900, true);
                CityMapPlace(nameText, 46f, 4f, 226f, 24f, true, true, true, 14f);

                // R7: 13px soluk aciklama/odul yerine 16px koyu lacivert-gri (~8.9:1).
                TextMeshProUGUI descText = CityMapText(ctx, row.transform, "DescText", "",
                    16f, TextAlignmentOptions.TopLeft, milestoneInk, false);
                CityMapPlace(descText, 46f, 26f, 226f, 36f, false, true, true, 14f);
                descText.lineSpacing = -6f;

                TextMeshProUGUI rewardText = CityMapText(ctx, row.transform, "RewardText", "",
                    16f, TextAlignmentOptions.MidlineLeft, milestoneMutedInk, false);
                CityMapPlace(rewardText, 46f, 63f, 220f, 19f, true, true, true, 13f);
                rewardText.lineSpacing = -6f;

                // HCI18-R4: satır 94 px; ilerleme çubuğu alt bombe (7 px) üstünde kalır (83+4=87).
                CityMapProgressBar(ctx, row.transform, "ProgressBg", 46f, 83f, 224f, 4f,
                    CityMapAlpha(UiTheme.DimTextColor, 0.28f), UiTheme.Green700);

                Image badgeBg = CityMapRoundedImage(ctx, row.transform, "BadgeBg",
                    "ui_pill_bg_a", "ui_card_cream_a");
                badgeBg.color = CityMapAlpha(UiTheme.AccentGold, 0.72f);
                PlaceFixed(badgeBg.gameObject, 280f, 24f, 136f, 40f);
                TextMeshProUGUI badgeText = CityMapText(ctx, badgeBg.transform, "BadgeText", "",
                    15f, TextAlignmentOptions.Center, UiTheme.Ink900, true);
                RectTransform badgeTextRect = badgeText.GetComponent<RectTransform>();
                badgeTextRect.anchorMin = Vector2.zero;
                badgeTextRect.anchorMax = Vector2.one;
                badgeTextRect.offsetMin = new Vector2(5f, 1f);
                badgeTextRect.offsetMax = new Vector2(-5f, -1f);
                badgeText.alignment = TextAlignmentOptions.Center;
                badgeText.verticalAlignment = VerticalAlignmentOptions.Middle;
                badgeText.textWrappingMode = TextWrappingModes.NoWrap;
                badgeText.overflowMode = TextOverflowModes.Ellipsis;
                badgeText.enableAutoSizing = true;
                badgeText.fontSizeMax = 15f;
                badgeText.fontSizeMin = 11f;
            }

            // ------------------------------------------------------------
            // 7) Sag alt: krem aksiyon cubugu icinde altin RETURN TO CASINO
            //    + krem WORLD STATS (referans R-04 alt sag panel)
            // ------------------------------------------------------------
            float actionBarY = 984f;
            Image actionBar = CityMapRoundedImage(ctx, canvasRoot, "ActionBar",
                "ui_pill_bg_a", "ui_card_cream_a", "ui_panel_frame_ai_a");
            if (actionBar.sprite == null) actionBar.color = UiTheme.PanelColor;
            PlaceFixed(actionBar.gameObject, CityMapRightX, actionBarY, CityMapRightWidth, 72f);
            CityMapAddShadow(actionBar.gameObject, 0.4f, -4f);

            Button leaveButton = CityMapButton(ctx, actionBar.transform, "LeaveButton", "RETURN TO CASINO", 22f,
                CityMapButtonKind.Gold);
            PlaceFixed(leaveButton.gameObject, 12f, 10f, 250f, 52f);
            CityMapAddShadow(leaveButton.gameObject, 0.24f, -3f);
            Button rankingsButton = CityMapButton(ctx, actionBar.transform, "RankingsButton", "WORLD STATS", 20f,
                CityMapButtonKind.Cream);
            PlaceFixed(rankingsButton.gameObject, 272f, 10f, 176f, 52f);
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
            // 8) W2c tasinma onay penceresi (FIX-9 / VP8-16)
            //    Tek ozet karti (5 satir; Items ve Old venue secilebilir satir),
            //    yari saydam lacivert backdrop, yesil Confirm + krem Cancel.
            // ------------------------------------------------------------
            float confirmX = CityMapPanel.ConfirmPanelX;
            float confirmY = CityMapPanel.ConfirmPanelY;
            float confirmW = CityMapPanel.ConfirmPanelWidth;
            float confirmH = CityMapPanel.ConfirmPanelHeight;
            var confirm = Child(canvasRoot, "RelocationConfirmPanel", typeof(RectTransform), typeof(Image));
            Image confirmHit = confirm.GetComponent<Image>();
            confirmHit.color = Color.clear;
            PlaceFixed(confirm, confirmX, confirmY, confirmW, confirmH);

            GameObject confirmDimObj = Child(confirm.transform, "ConfirmDim", typeof(RectTransform), typeof(Image));
            Image confirmDim = confirmDimObj.GetComponent<Image>();
            confirmDim.color = CityMapPanel.ConfirmDimColor;
            RectTransform confirmDimRect = confirmDimObj.GetComponent<RectTransform>();
            confirmDimRect.anchorMin = Vector2.zero;
            confirmDimRect.anchorMax = Vector2.one;
            confirmDimRect.offsetMin = new Vector2(-confirmX, -confirmY);
            confirmDimRect.offsetMax = new Vector2(1920f - confirmX - confirmW, 1080f - confirmY - confirmH);

            Image dialogBg = CityMapRoundedImage(ctx, confirm.transform, "DialogBg",
                "ui_panel_frame_ai_dark");
            if (dialogBg.sprite == null) dialogBg.color = UiTheme.Navy800;
            PlaceFixed(dialogBg.gameObject, 0f, 0f, confirmW, confirmH);
            CityMapAddShadow(dialogBg.gameObject, 0.46f, -8f);

            var confirmHeader = Child(confirm.transform, "HeaderStrip", typeof(RectTransform), typeof(Image));
            var confirmHeaderImage = confirmHeader.GetComponent<Image>();
            confirmHeaderImage.color = UiTheme.ModalHeaderColor;
            confirmHeaderImage.raycastTarget = false;
            PlaceFixed(confirmHeader, 14f, CityMapPanel.ConfirmHeaderTop,
                confirmW - 28f, CityMapPanel.ConfirmHeaderHeight);

            TextMeshProUGUI confirmTitle = CityMapText(ctx, confirm.transform, "TitleText", "Relocate?",
                CityMapPanel.ConfirmTitleFontSize, TextAlignmentOptions.MidlineLeft, UiTheme.Light100, true);
            CityMapPlace(confirmTitle, 32f, 20f, confirmW - 64f, 44f, true, true, true,
                CityMapPanel.ConfirmTitleMinFontSize);

            Image confirmRule = CityMapRoundedImage(ctx, confirm.transform, "TitleRule");
            confirmRule.sprite = null;
            confirmRule.color = CityMapAlpha(UiTheme.GoldBorder, 0.55f);
            PlaceFixed(confirmRule.gameObject, 32f, 76f, confirmW - 64f, 2f);

            Image summaryCard = CityMapRoundedImage(ctx, confirm.transform, "SummaryCard",
                "ui_card_cream_a", "ui_pill_bg_a");
            summaryCard.color = CityMapPanel.ConfirmSummaryColor;
            summaryCard.raycastTarget = false;
            PlaceFixed(summaryCard.gameObject, CityMapPanel.ConfirmSummaryX, CityMapPanel.ConfirmSummaryTop,
                CityMapPanel.ConfirmSummaryWidth, CityMapPanel.ConfirmSummaryHeight);

            string[] infoLabels = { "New venue", "", "Transport", "", "Cash after" };
            string[] infoNames = { "NewVenueRow", null, "TransportRow", null, "CashRow" };
            for (int rowIndex = 0; rowIndex < CityMapPanel.ConfirmRowCount; rowIndex++)
            {
                if (rowIndex == 1 || rowIndex == 3) continue;
                float rowTop = CityMapPanel.ConfirmRowTop + rowIndex * CityMapPanel.ConfirmRowPitch;
                var rowObj = Child(summaryCard.transform, infoNames[rowIndex], typeof(RectTransform));
                PlaceFixed(rowObj, CityMapPanel.ConfirmRowX, rowTop, CityMapPanel.ConfirmRowWidth,
                    CityMapPanel.ConfirmRowHeight);
                var rowLabel = CityMapText(ctx, rowObj.transform, "RowLabel", infoLabels[rowIndex], 17f,
                    TextAlignmentOptions.MidlineLeft, CityMapPanel.ConfirmRowLabelColor, true);
                CityMapPlace(rowLabel, 14f, 0f, 130f, CityMapPanel.ConfirmRowHeight, true, true, false);
                bool isCash = rowIndex == 4;
                var rowValue = CityMapText(ctx, rowObj.transform, "ValueText", "", isCash ? 22f : CityMapPanel.ConfirmValueFontSize,
                    TextAlignmentOptions.MidlineRight,
                    isCash ? CityMapPanel.ConfirmCashValueColor : CityMapPanel.ConfirmRowValueColor, isCash);
                CityMapPlace(rowValue, 140f, 0f, CityMapPanel.ConfirmRowWidth - 154f,
                    CityMapPanel.ConfirmRowHeight, true, true, true, CityMapPanel.ConfirmValueMinFontSize);
            }

            var confirmDivider = Child(summaryCard.transform, "CashDivider", typeof(RectTransform), typeof(Image));
            confirmDivider.GetComponent<Image>().color = UiTheme.Hex("33455A");
            confirmDivider.GetComponent<Image>().raycastTarget = false;
            PlaceFixed(confirmDivider, CityMapPanel.ConfirmRowX, 220f, CityMapPanel.ConfirmRowWidth, 1f);

            BuildRelocOptionRow(ctx, summaryCard.transform, "ItemsModeButton", "Items", 1);
            BuildRelocOptionRow(ctx, summaryCard.transform, "OldVenueButton", "Old venue", 3);

            TextMeshProUGUI confirmFailure = CityMapText(ctx, confirm.transform, "FailureText", "",
                18f, TextAlignmentOptions.MidlineLeft, UiTheme.ModalDanger, false);
            CityMapPlace(confirmFailure, 32f, CityMapPanel.ConfirmFailureTop, confirmW - 64f, 28f,
                true, true, true, 15f);
            confirmFailure.gameObject.SetActive(false);

            Button confirmButton = CityMapButton(ctx, confirm.transform, "ConfirmButton",
                CityMapPanel.ConfirmButtonLabel, CityMapPanel.ConfirmButtonFontSize, CityMapButtonKind.Green);
            PlaceFixed(confirmButton.gameObject, CityMapPanel.ConfirmButtonX, CityMapPanel.ConfirmButtonTop,
                CityMapPanel.ConfirmButtonWidth, CityMapPanel.ConfirmButtonHeight);
            CityMapAddShadow(confirmButton.gameObject, 0.3f, -3f);
            Button cancelButton = CityMapButton(ctx, confirm.transform, "CancelButton",
                "Cancel", CityMapPanel.ConfirmButtonFontSize, CityMapButtonKind.Cream);
            PlaceFixed(cancelButton.gameObject, CityMapPanel.CancelButtonX, CityMapPanel.ConfirmButtonTop,
                CityMapPanel.CancelButtonWidth, CityMapPanel.ConfirmButtonHeight);
            CityMapAddShadow(cancelButton.gameObject, 0.24f, -3f);
            confirm.SetActive(false);

            // Pin gorselleri prefab'a seri referans olarak baglanir (runtime sprite yuklemesi yok).
            SetSerializedRef(panelComponent, "pinCasinoSprite", FindSprite(ctx, "ui_pin_casino_a"));
            SetSerializedRef(panelComponent, "pinClubSprite", FindSprite(ctx, "ui_pin_club_a"));
            SetSerializedRef(panelComponent, "pinDiceSprite", FindSprite(ctx, "ui_pin_dice_a"));
            SetSerializedRef(panelComponent, "pinBreezeSprite", FindSprite(ctx, "ui_pin_breeze_a"));
            SetSerializedRef(panelComponent, "pinYouSprite", FindSprite(ctx, "ui_pin_you_a"));
            // INT-STREET: P11B izometrik pin seti (map_pin_iso_*); eski duz damlalar
            // yedek olarak korunur (secilen pin ipucu noktasinda kalir).
            SetSerializedRef(panelComponent, "pinIsoYouSprite", FindSprite(ctx, "map_pin_iso_you_a"));
            SetSerializedRef(panelComponent, "pinIsoRivalSprite", FindSprite(ctx, "map_pin_iso_rival_a"));
            SetSerializedRef(panelComponent, "pinIsoVenueSprite", FindSprite(ctx, "map_pin_iso_venue_a"));
            SetSerializedRef(panelComponent, "pinIsoEventSprite", FindSprite(ctx, "map_pin_iso_event_a"));
            SetSerializedRef(panelComponent, "pinIsoMilestoneSprite", FindSprite(ctx, "map_pin_iso_milestone_a"));
            // Yuvarlak etiket kapsulu: yalniz kapsul/kart sprite'i (buyuk 9-slice
            // cerceve 34-40px kapsulde bozulmasin); yoksa duz krem renk yedegi.
            SetSerializedRef(panelComponent, "pinLabelSprite",
                FindSprite(ctx, "ui_pill_bg_a", "ui_card_cream_a"));
            SetSerializedRef(panelComponent, "pinGlowSprite", FindSprite(ctx, "ui_glow_radial_a"));
        }

        // FIX-9: tasinma onayindaki secilebilir ozet satiri (Items / Old venue):
        // solda sabit etiket, sagda guncel deger ve SWITCH kapsulu. Ayni bilgi
        // govdede ikinci kez yazilmaz.
        private static void BuildRelocOptionRow(BuilderContext ctx, Transform summaryCard,
            string name, string labelText, int rowIndex)
        {
            float rowTop = CityMapPanel.ConfirmRowTop + rowIndex * CityMapPanel.ConfirmRowPitch;
            var obj = Child(summaryCard, name, typeof(RectTransform), typeof(Image), typeof(Button));
            Image bg = obj.GetComponent<Image>();
            bg.color = CityMapPanel.ConfirmRowButtonColor;
            PlaceFixed(obj, CityMapPanel.ConfirmRowX, rowTop, CityMapPanel.ConfirmRowWidth,
                CityMapPanel.ConfirmRowHeight);
            Button button = obj.GetComponent<Button>();
            button.targetGraphic = bg;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = new ColorBlock
            {
                normalColor = Color.white,
                highlightedColor = new Color(1.12f, 1.10f, 1.04f, 1f),
                pressedColor = new Color(0.88f, 0.86f, 0.82f, 1f),
                selectedColor = Color.white,
                disabledColor = new Color(0.62f, 0.62f, 0.58f, 0.72f),
                colorMultiplier = 1f,
                fadeDuration = UiTheme.ButtonFadeDuration
            };
            obj.AddComponent<UiButtonHover>();

            var rowLabel = CityMapText(ctx, obj.transform, "RowLabel", labelText, 17f,
                TextAlignmentOptions.MidlineLeft, CityMapPanel.ConfirmRowLabelColor, true);
            CityMapPlace(rowLabel, 14f, 0f, 130f, CityMapPanel.ConfirmRowHeight, true, true, false);

            var valueLabel = CityMapText(ctx, obj.transform, "Label", "", CityMapPanel.ConfirmValueFontSize,
                TextAlignmentOptions.MidlineRight, CityMapPanel.ConfirmRowValueColor, false);
            CityMapPlace(valueLabel, CityMapPanel.ConfirmRowValueX, 0f, CityMapPanel.ConfirmRowValueWidth,
                CityMapPanel.ConfirmRowHeight, true, true, true,
                CityMapPanel.ConfirmValueMinFontSize);

            var switchPill = Child(obj.transform, "SwitchPill", typeof(RectTransform), typeof(Image));
            Image pillImage = switchPill.GetComponent<Image>();
            Sprite pillSprite = FindSprite(ctx, UiTheme.PillSpriteKey, UiTheme.CardSpriteKey);
            if (pillSprite != null)
            {
                pillImage.sprite = pillSprite;
                pillImage.type = Image.Type.Sliced;
            }
            pillImage.color = UiTheme.Gold400;
            pillImage.raycastTarget = false;
            PlaceFixed(switchPill, CityMapPanel.ConfirmSwitchPillX, 11f, CityMapPanel.ConfirmSwitchPillWidth,
                CityMapPanel.ConfirmSwitchPillHeight);
            string initialSwitchText = name == "ItemsModeButton"
                ? CityMapPanel.ItemsToggleSellLabel : CityMapPanel.OldVenueToggleSellLabel;
            var switchText = CityMapText(ctx, switchPill.transform, "SwitchLabel", initialSwitchText, 16f,
                TextAlignmentOptions.Center, UiTheme.Ink900, true);
            switchText.characterSpacing = 1f;
            switchText.verticalAlignment = VerticalAlignmentOptions.Middle;
            switchText.enableAutoSizing = true;
            switchText.fontSizeMax = 16f;
            switchText.fontSizeMin = 14f;
            switchText.textWrappingMode = TextWrappingModes.NoWrap;
            switchText.overflowMode = TextOverflowModes.Ellipsis;
            PlaceFixed(switchText.gameObject, CityMapPanel.ConfirmSwitchTextInsetX, 0f,
                CityMapPanel.ConfirmSwitchPillWidth - 2f * CityMapPanel.ConfirmSwitchTextInsetX,
                CityMapPanel.ConfirmSwitchPillHeight);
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
            InstantiatePanel(ctx, "SaveSlotsPanel", canvas, false);
            InstantiatePanel(ctx, "ToastView", canvas);
        }
    }
}
#endif
