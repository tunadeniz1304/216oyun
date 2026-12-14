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

        // UX-B (H-03…H-09): tam ekran sokak üstünde 4 tıklanabilir nokta + NPC'ler;
        // ekranı kaplayan menü paneli yok. Noktaya tıklayınca ortalanmış görsel
        // mini masa (StreetMiniTableView) açılır; bahis fiş rayıyla seçilir (H-08),
        // hile zamanlama çubuğu/dizisi masada çizilir (H-04/H-07). Gece paneli sağ
        // altta (UX-A hedef çubuğuyla çakışmaz). STR-* görselleri Art/Generated
        // altında aynı dosya adlarıyla gelir; bulunamazsa Image renksiz kalır.
        private static void BuildStreetPlayPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<StreetPlayPanel>();

            // --- Oyun noktaları (H-03) ---
            var spotsRoot = Child(root, "SpotsRoot", typeof(RectTransform));
            AddRect(spotsRoot, root, "SpotsRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            spotsRoot.gameObject.AddComponent<StreetSceneController>();
            // BUG-R7-06/11: tüm konumlar StreetLayout'tan gelir (1920x1080, sol-üst
            // orijin). Arka plan tam ekrana kaplandığı için noktalar dioramanın
            // kaldırım/avlu zeminine oturur; etiket, tooltip, balon ve HUD bantları
            // çakışmayacak şekilde ayrılmıştır (test: StreetLayoutTests).
            MakeStreetSpot(ctx, spotsRoot.transform, "HiLoSpot", GameKind.HiLo,
                "chr_staff_dealer_01");
            MakeStreetSpot(ctx, spotsRoot.transform, "CrapsSpot", GameKind.StreetCraps,
                "chr_operator_craps_01", "chr_staff_dealer_02");
            MakeStreetSpot(ctx, spotsRoot.transform, "ShellSpot", GameKind.ShellGame,
                "chr_operator_shell_01", "chr_customer_cheat_01");
            MakeStreetSpot(ctx, spotsRoot.transform, "HighCardSpot", GameKind.HighCard,
                "chr_customer_gambler_01");

            // Kara Necmi rehber NPC'si: ayak çizgisi avlu zemininde (y=690), temas
            // gölgesi ve krem ad piliyle; duvarın/binaların üstünde durmaz.
            MakeStreetContactShadow(ctx, spotsRoot.transform, "NecmiShadow",
                StreetLayout.NecmiShadowRect, StreetLayout.ReferenceWidth, StreetLayout.ReferenceHeight, 0.52f);
            var necmi = Child(spotsRoot.transform, "NecmiNpc", typeof(RectTransform), typeof(Image));
            var necmiImage = necmi.GetComponent<Image>();
            necmiImage.raycastTarget = false;
            Sprite necmiSprite = FindPreferredSprite(ctx, "chr_kara_necmi_fullbody_teasing_a",
                "chr_kara_necmi_portrait_teasing", "chr_kara_necmi_portrait_neutral");
            if (necmiSprite != null) { necmiImage.sprite = necmiSprite; necmiImage.preserveAspect = true; }
            PlaceAbsolute(necmi.transform, StreetLayout.NecmiNpcRect,
                StreetLayout.ReferenceWidth, StreetLayout.ReferenceHeight);

            var necmiPill = MakePill(ctx, spotsRoot.transform, "NecmiLabelPill");
            PlaceAbsolute(necmiPill.transform, StreetLayout.NecmiLabelRect,
                StreetLayout.ReferenceWidth, StreetLayout.ReferenceHeight);
            var necmiLabel = MakeTextRole(ctx, spotsRoot.transform, "NecmiLabel", "Kara Necmi",
                TextRole.BodyL, TextAlignmentOptions.Center, PanelVariant.Cream, UiTheme.Ink900);
            necmiLabel.fontSize = 22f;
            necmiLabel.textWrappingMode = TextWrappingModes.NoWrap;
            necmiLabel.overflowMode = TextOverflowModes.Ellipsis;
            necmiLabel.verticalAlignment = VerticalAlignmentOptions.Middle;
            necmiLabel.raycastTarget = false;
            Rect necmiLabelTextRect = StreetLayout.NecmiLabelRect;
            necmiLabelTextRect.x += 8f;
            necmiLabelTextRect.width -= 16f;
            PlaceAbsolute(necmiLabel.transform, necmiLabelTextRect,
                StreetLayout.ReferenceWidth, StreetLayout.ReferenceHeight);

            // R-18: sade ipucu, OBJECTIVES kartının altında tek satırlık krem kapsül
            // (üst HUD kapsülünü/çatı tepesini kapatmaz; BUG-R7-06/10).
            Rect hintLayout = StreetLayout.HintRect;
            var hintPill = MakePill(ctx, root, "HintPill");
            PlaceTopLeftFixed(hintPill.transform, hintLayout.x, hintLayout.y, hintLayout.width, hintLayout.height);
            var hintText = MakeTextRole(ctx, root, "HintText", "Pick a corner to play.",
                TextRole.BodyL, TextAlignmentOptions.Center, PanelVariant.Cream, UiTheme.Ink900);
            hintText.fontSize = 22f;
            hintText.textWrappingMode = TextWrappingModes.NoWrap;
            hintText.overflowMode = TextOverflowModes.Ellipsis;
            hintText.verticalAlignment = VerticalAlignmentOptions.Middle;
            hintText.raycastTarget = false;
            PlaceTopLeftFixed(hintText.transform, hintLayout.x + 12f, hintLayout.y,
                hintLayout.width - 24f, hintLayout.height);

            // --- Gece paneli: sağ alt krem kart (R-03/R-18) ---
            var nightObj = MakePill(ctx, root, "NightPanel").gameObject;
            var nightRect = nightObj.GetComponent<RectTransform>();
            Rect nightLayout = StreetLayout.NightPanelRect;
            nightRect.anchorMin = new Vector2(1f, 0f);
            nightRect.anchorMax = new Vector2(1f, 0f);
            nightRect.pivot = new Vector2(1f, 0f);
            nightRect.anchoredPosition = new Vector2(
                nightLayout.x + nightLayout.width - StreetLayout.ReferenceWidth,
                StreetLayout.ReferenceHeight - (nightLayout.y + nightLayout.height));
            nightRect.sizeDelta = new Vector2(nightLayout.width, nightLayout.height);
            var nightText = MakeTextRole(ctx, nightObj.transform, "NightText", "", TextRole.BodyL,
                TextAlignmentOptions.Left, PanelVariant.Cream, UiTheme.Ink900);
            nightText.fontSize = 22f;
            nightText.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(nightText.transform, 18f, 12f, 324f, 32f);
            var nightCash = MakeText(ctx, nightObj.transform, "NightCashText", "", 18f, TextAlignmentOptions.Left,
                false, UiTheme.Ink600);
            ApplyFont(nightCash, ctx.BodySemiBoldFont ?? ctx.BodyFont);
            nightCash.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceTopLeft(nightCash.transform, 18f, 46f, 324f, 28f);
            var endNight = MakeButton(ctx, nightObj.transform, "EndNightButton", "END NIGHT", 22f, ButtonVariant.Primary);
            var endNightImage = endNight.GetComponent<Image>();
            if (endNightImage != null) endNightImage.pixelsPerUnitMultiplier = 1.8f;
            PlaceTopLeft(endNight.transform, 18f, 78f, 324f, 40f);

            // --- Mini masa (ortalanmış modal) ---
            var tableRootObj = Child(root, "MiniTableRoot", typeof(RectTransform));
            AddRect(tableRootObj, root, "MiniTableRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dimObj = Child(tableRootObj.transform, "DimImage", typeof(RectTransform), typeof(Image));
            dimObj.GetComponent<Image>().color = ModalDimColor;
            AddRect(dimObj, tableRootObj.transform, "DimImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var tablePanel = PanelRoot(ctx, tableRootObj.transform, "TablePanel", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-590f, -400f), new Vector2(590f, 400f), PanelVariant.Navy);
            var tableView = tablePanel.gameObject.AddComponent<StreetMiniTableView>();

            // BUG-R7-04 / VP7-06: başlık şeridi 9-slice altın çerçevenin (36 px) altında;
            // altın üst çizgi "Hi-Lo case" glyph'lerinin üstünden geçmez.
            var streetTitle = MakeTextRole(ctx, tablePanel, "TitleText", "STREET GAME", TextRole.H1,
                TextAlignmentOptions.Center, PanelVariant.Navy, UiTheme.Light100);
            streetTitle.fontSize = 30f;
            streetTitle.characterSpacing = 3f;
            streetTitle.verticalAlignment = VerticalAlignmentOptions.Middle;
            StretchTop(streetTitle.transform, StreetLayout.TableTitleTop, StreetLayout.TableTitleHeight);
            MakeButton(ctx, tablePanel, "CloseButton", "X", 22f, ButtonVariant.Secondary);
            PlaceFixed(tablePanel.transform.Find("CloseButton").gameObject, 1104f, 22f, 56f, 48f);
            MakeText(ctx, tablePanel, "InfoText", "", 22f, TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
            StretchTop(tablePanel.transform.Find("InfoText"), StreetLayout.TableInfoTop, StreetLayout.TableInfoHeight);

            var visualRoot = Child(tablePanel, "VisualRoot", typeof(RectTransform));
            PlaceFixed(visualRoot, 40f, 106f, 1100f, 292f);
            BuildStreetVisuals(ctx, visualRoot.transform);

            MakeText(ctx, tablePanel, "ResultText", "", 24f, TextAlignmentOptions.TopLeft, false, UiTheme.ModalSuccess);
            ApplyFont(tablePanel.transform.Find("ResultText").GetComponent<TextMeshProUGUI>(), ctx.BodyBoldFont ?? ctx.BodyFont);
            PlaceSectionText(tablePanel.transform.Find("ResultText"), 40f, 406f, 1100f, 38f);

            // Bahis rayı (H-08): fişler + ince adım, tavan gösterimi; sayı kutusu yok.
            MakeButton(ctx, tablePanel, "BetMinusButton", "-", 24f, ButtonVariant.Secondary);
            PlaceFixed(tablePanel.transform.Find("BetMinusButton").gameObject, 40f, 452f, 56f, 56f);
            var betText = MakeText(ctx, tablePanel, "BetText", "Bet $10", 24f, TextAlignmentOptions.Center, false, UiTheme.Light100);
            ApplyFont(betText, ctx.BodyBoldFont ?? ctx.BodyFont);
            betText.verticalAlignment = VerticalAlignmentOptions.Middle;
            PlaceFixed(betText.gameObject, 104f, 452f, 180f, 56f);
            MakeButton(ctx, tablePanel, "BetPlusButton", "+", 24f, ButtonVariant.Secondary);
            PlaceFixed(tablePanel.transform.Find("BetPlusButton").gameObject, 292f, 452f, 56f, 56f);
            string[] chipNames = { "Chip10Button", "Chip25Button", "Chip50Button", "Chip100Button" };
            string[] chipLabels = { "$10", "$25", "$50", "$100" };
            string[] chipSprites = { "chip_stack_10_a", "chip_stack_25_a", "chip_stack_50_a", "chip_stack_100_a" };
            for (int i = 0; i < chipNames.Length; i++)
            {
                MakeButton(ctx, tablePanel, chipNames[i], chipLabels[i], 22f, ButtonVariant.Secondary);
                PlaceFixed(tablePanel.transform.Find(chipNames[i]).gameObject, 360f + i * 92f, 452f, 84f, 56f);
                Sprite chipSprite = FindSprite(ctx, chipSprites[i]);
                Transform chipBtn = tablePanel.transform.Find(chipNames[i]);
                if (chipSprite != null && chipBtn != null)
                {
                    // Cip sprite'i dugme Image'ina degil kucuk cocuk ikona koy:
                    // acik zeminli sprite dugmeyi tamamen kaplarsa yapistirilmis
                    // kart gorunumu olusur (QA r7 kapisi (a)).
                    var chipObj = Child(chipBtn, "ChipImage", typeof(RectTransform), typeof(Image));
                    var chipImage = chipObj.GetComponent<Image>();
                    chipImage.sprite = chipSprite;
                    chipImage.preserveAspect = true;
                    chipImage.raycastTarget = false;
                    StretchCenter(chipObj.transform, 0f, 0f, 44f, 44f);
                    chipObj.transform.SetSiblingIndex(0);
                }
            }
            MakeButton(ctx, tablePanel, "StartHandButton", "START HAND", 24f, ButtonVariant.Success);
            PlaceFixed(tablePanel.transform.Find("StartHandButton").gameObject, 830f, 452f, 310f, 56f);

            MakeText(ctx, tablePanel, "MaxBetText", "", 20f, TextAlignmentOptions.Left, false, UiTheme.ModalMuted);
            PlaceFixed(tablePanel.transform.Find("MaxBetText").gameObject, 40f, 516f, 760f, 36f);
            MakeButton(ctx, tablePanel, "CheatButton", "CHEAT (KEYBOARD)", 22f, ButtonVariant.Danger);
            PlaceFixed(tablePanel.transform.Find("CheatButton").gameObject, 830f, 516f, 310f, 56f);
            MakeText(ctx, tablePanel, "CheatHintText", "", 20f, TextAlignmentOptions.Left, false, UiTheme.ModalMuted);
            PlaceFixed(tablePanel.transform.Find("CheatHintText").gameObject, 40f, 556f, 1100f, 34f);

            AddVerticalList(tablePanel, "ActionsRoot", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(40f, -724f), new Vector2(1140f, -598f));

            BuildStreetTimingBar(ctx, tablePanel);
            var reflexObj = Child(tablePanel, "ReflexViewRoot", typeof(RectTransform));
            PlaceFixed(reflexObj, 40f, 730f, 1100f, 40f);
            reflexObj.AddComponent<KeyboardReflexInputAdapter>();
            reflexObj.AddComponent<ReflexKeyboardView>();

            FillStreetTableSprites(ctx, tableView);
            tableRootObj.gameObject.SetActive(false);

            // --- Yakalanma kartı (D-20: siyah bantlı, şiddetsiz/mizahi) ---
            var caught = Child(root, "CaughtPanel", typeof(RectTransform));
            AddRect(caught, root, "CaughtPanel", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeBand(caught.transform, "TopBand", true);
            MakeBand(caught.transform, "BottomBand", false);
            var caughtCard = PanelRoot(ctx, caught.transform, "CaughtCard", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-330f, -235f), new Vector2(330f, 195f), PanelVariant.Navy);
            var portraitObj = Child(caughtCard, "CaughtPortrait", typeof(RectTransform), typeof(Image));
            var portraitImage = portraitObj.GetComponent<Image>();
            portraitImage.raycastTarget = false;
            Sprite necmiPortrait = FindSprite(ctx, "chr_kara_necmi_portrait_serious", "chr_kara_necmi_portrait_teasing");
            if (necmiPortrait != null) { portraitImage.sprite = necmiPortrait; portraitImage.preserveAspect = true; }
            StretchCenter(portraitObj.transform, -205f, 45f, 210f, 260f);
            var caughtTitle = MakeTextRole(ctx, caughtCard, "CaughtTitle", "CAUGHT!", TextRole.H1,
                TextAlignmentOptions.Left, PanelVariant.Navy, UiTheme.ModalDanger);
            caughtTitle.fontSize = 46f;
            PlaceFixed(caughtTitle.gameObject, 120f, 24f, 380f, 64f);
            MakeText(ctx, caughtCard, "CaughtText",
                "The operator folds your cards, keeps the stake for the trouble,\nand points at the door.\nNo hard feelings — walk it off.\nThis corner is closed tonight.",
                20f, TextAlignmentOptions.TopLeft, false, UiTheme.ModalText);
            PlaceFixed(caughtCard.transform.Find("CaughtText").gameObject, 120f, 96f, 380f, 200f);
            MakeButton(ctx, caughtCard, "CaughtContinueButton", "WALK IT OFF", 24f, ButtonVariant.Primary);
            PlaceFixed(caughtCard.transform.Find("CaughtContinueButton").gameObject, 140f, 330f, 380f, 56f);
            caught.SetActive(false);
        }

        private static void MakeStreetSpot(BuilderContext ctx, Transform parent, string name, GameKind kind,
            string npcSpriteName, string npcFallbackSpriteName = null)
        {
            StreetSpotLayout layout = StreetLayout.For(kind);
            Rect clickRect = layout.ClickRect;
            string label = StreetSceneController.GetDisplayName(kind);
            var spotObj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            var spotRect = spotObj.GetComponent<RectTransform>();
            spotRect.anchorMin = new Vector2(0.5f, 0.5f);
            spotRect.anchorMax = new Vector2(0.5f, 0.5f);
            spotRect.pivot = new Vector2(0.5f, 0.5f);
            spotRect.anchoredPosition = new Vector2(
                clickRect.x + clickRect.width * 0.5f - StreetLayout.ReferenceWidth * 0.5f,
                StreetLayout.ReferenceHeight * 0.5f - (clickRect.y + clickRect.height * 0.5f));
            spotRect.sizeDelta = new Vector2(clickRect.width, clickRect.height);
            var spotImage = spotObj.GetComponent<Image>();
            spotImage.color = new Color(1f, 1f, 1f, 0f);
            spotImage.raycastTarget = true;
            var spotView = spotObj.AddComponent<StreetSpotView>();
            spotView.SpotKind = kind;

            // Temas gölgeleri (yumuşak koyu elips) prop ve karakterin altında; ayak
            // çizgisi zemin noktasına oturur (BUG-R7-11).
            MakeStreetContactShadowInRoot(ctx, spotObj.transform, "PropShadow",
                layout.PropShadowRect, clickRect, 0.42f);

            var propObj = Child(spotObj.transform, "PropImage", typeof(RectTransform), typeof(Image));
            var propImage = propObj.GetComponent<Image>();
            propImage.raycastTarget = false;
            Sprite propSprite = FindSprite(ctx, layout.PropSpriteKey);
            if (propSprite != null) { propImage.sprite = propSprite; propImage.preserveAspect = true; }
            PlaceAbsInRoot(propObj.transform, layout.PropRect, clickRect);

            MakeStreetContactShadowInRoot(ctx, spotObj.transform, "NpcShadow",
                layout.NpcShadowRect, clickRect, 0.52f);

            var npcObj = Child(spotObj.transform, "NpcImage", typeof(RectTransform), typeof(Image));
            var npcImage = npcObj.GetComponent<Image>();
            npcImage.raycastTarget = false;
            Sprite npcSprite = npcFallbackSpriteName != null
                ? FindPreferredSprite(ctx, npcSpriteName, npcFallbackSpriteName)
                : FindSprite(ctx, npcSpriteName);
            if (npcSprite != null) { npcImage.sprite = npcSprite; npcImage.preserveAspect = true; }
            PlaceAbsInRoot(npcObj.transform, layout.NpcRect, clickRect);

            // R-18: krem kapsül etiket (koyu mürekkep, 22 px), prop tabanının hemen
            // altında; genişlikler metne göre StreetLayout'ta ölçülmüştür.
            var namePill = MakePill(ctx, spotObj.transform, "NamePill");
            PlaceAbsInRoot(namePill.transform, layout.LabelRect, clickRect);
            var nameText = MakeTextRole(ctx, spotObj.transform, "NameText", label, TextRole.BodyL,
                TextAlignmentOptions.Center, PanelVariant.Cream, UiTheme.Ink900);
            nameText.fontSize = 22f;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.overflowMode = TextOverflowModes.Overflow;
            nameText.verticalAlignment = VerticalAlignmentOptions.Middle;
            nameText.raycastTarget = false;
            Rect labelTextRect = layout.LabelRect;
            labelTextRect.x += 8f;
            labelTextRect.width -= 16f;
            PlaceAbsInRoot(nameText.transform, labelTextRect, clickRect);

            var dimObj = Child(spotObj.transform, "DimImage", typeof(RectTransform), typeof(Image));
            dimObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            dimObj.GetComponent<Image>().raycastTarget = false;
            PlaceAbsInRoot(dimObj.transform, layout.PropRect, clickRect);
            dimObj.SetActive(false);

            var bandObj = Child(spotObj.transform, "ClosedBand", typeof(RectTransform), typeof(Image));
            bandObj.GetComponent<Image>().color = new Color(0.55f, 0.12f, 0.10f, 0.95f);
            bandObj.GetComponent<Image>().raycastTarget = false;
            Rect bandRect = new Rect(layout.PropVisibleRect.center.x - 110f,
                layout.PropVisibleRect.center.y - 24f, 220f, 48f);
            PlaceAbsInRoot(bandObj.transform, bandRect, clickRect);
            var closedText = MakeText(ctx, bandObj.transform, "ClosedText", "Closed tonight", 22f, TextAlignmentOptions.Center, true, UiTheme.Cream100);
            ApplyFont(closedText, ctx.BodyBoldFont ?? ctx.BodyFont);
            var closedTextRect = closedText.rectTransform;
            closedTextRect.anchorMin = Vector2.zero;
            closedTextRect.anchorMax = Vector2.one;
            closedTextRect.offsetMin = new Vector2(8f, 4f);
            closedTextRect.offsetMax = new Vector2(-8f, -4f);
            closedText.verticalAlignment = VerticalAlignmentOptions.Middle;
            closedText.raycastTarget = false;
            bandObj.SetActive(false);

            // VP7-10: 360×132 lacivert-altın tooltip kartı (22 px altın başlık +
            // 18 px üç satır), spot kümesinin üstünde/yanında güvenli alanda.
            var tipPanel = PanelRoot(ctx, spotObj.transform, "TooltipPanel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, PanelVariant.Navy);
            var tipImage = tipPanel.GetComponent<Image>();
            tipImage.raycastTarget = false;
            // 9-slice lacivert-altın çerçeve 360×132 kartta ince (≈2 px) kalsın:
            // 36 px kaynak kenarlık 2x küçültülür, metin altın çizgiye binmez.
            tipImage.pixelsPerUnitMultiplier = 2f;
            PlaceAbsInRoot(tipPanel, layout.TooltipRect, clickRect);
            var tipText = MakeTextRole(ctx, tipPanel, "TooltipText", "", TextRole.BodyL,
                TextAlignmentOptions.TopLeft, PanelVariant.Navy, UiTheme.Light100);
            tipText.fontSize = 18f;
            tipText.characterSpacing = 0f;
            tipText.richText = true;
            tipText.raycastTarget = false;
            tipText.textWrappingMode = TextWrappingModes.NoWrap;
            tipText.overflowMode = TextOverflowModes.Overflow;
            tipText.lineSpacing = 2f;
            var tipTextRect = tipText.rectTransform;
            tipTextRect.anchorMin = Vector2.zero;
            tipTextRect.anchorMax = Vector2.one;
            tipTextRect.offsetMin = new Vector2(18f, 14f);
            tipTextRect.offsetMax = new Vector2(-18f, -14f);
            tipPanel.gameObject.SetActive(false);
        }

        private static void PlaceTopLeftFixed(Transform child, float x, float y, float width, float height)
        {
            var rect = child.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void PlaceAbsolute(Transform child, Rect absRect, float canvasWidth, float canvasHeight)
        {
            StretchCenter(child,
                absRect.x + absRect.width * 0.5f - canvasWidth * 0.5f,
                canvasHeight * 0.5f - (absRect.y + absRect.height * 0.5f),
                absRect.width, absRect.height);
        }

        private static void PlaceAbsInRoot(Transform child, Rect absRect, Rect rootRect)
        {
            float cx = absRect.x + absRect.width * 0.5f;
            float cy = absRect.y + absRect.height * 0.5f;
            float rcx = rootRect.x + rootRect.width * 0.5f;
            float rcy = rootRect.y + rootRect.height * 0.5f;
            StretchCenter(child, cx - rcx, rcy - cy, absRect.width, absRect.height);
        }

        private static void MakeStreetContactShadowInRoot(BuilderContext ctx, Transform parent, string name,
            Rect absRect, Rect rootRect, float alpha)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            ApplyStreetShadowStyle(ctx, obj.GetComponent<Image>(), alpha);
            PlaceAbsInRoot(obj.transform, absRect, rootRect);
        }

        private static void MakeStreetContactShadow(BuilderContext ctx, Transform parent, string name,
            Rect absRect, float canvasWidth, float canvasHeight, float alpha)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            ApplyStreetShadowStyle(ctx, obj.GetComponent<Image>(), alpha);
            PlaceAbsolute(obj.transform, absRect, canvasWidth, canvasHeight);
        }

        private static void ApplyStreetShadowStyle(BuilderContext ctx, Image image, float alpha)
        {
            if (image == null) return;
            Sprite shadowSprite = FindSprite(ctx, "ui_glow_radial_a");
            if (shadowSprite != null) image.sprite = shadowSprite;
            image.color = new Color(0f, 0f, 0f, alpha);
            image.raycastTarget = false;
        }

        private static void BuildStreetVisuals(BuilderContext ctx, Transform visualRoot)
        {
            Sprite cardBack = FindSprite(ctx, "card_back_ai_a", "card_back");

            // Hi-Lo: açık kart + sıradaki kartın arkası (H-09).
            var hiloObj = Child(visualRoot, "HiLoVisual", typeof(RectTransform));
            AddRect(hiloObj, visualRoot, "HiLoVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetCardImage(hiloObj.transform, "OpenCardImage", cardBack, -230f, 12f);
            MakeStreetCardImage(hiloObj.transform, "NextCardImage", cardBack, 230f, 12f);
            var potText = MakeText(ctx, hiloObj.transform, "PotText", "", 26f, TextAlignmentOptions.Center, false, UiTheme.Gold400);
            ApplyFont(potText, ctx.BodyBoldFont ?? ctx.BodyFont);
            StretchCenter(potText.transform, 0f, 128f, 840f, 40f);
            MakeText(ctx, hiloObj.transform, "OpenCardLabel", "", 22f, TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
            StretchCenter(hiloObj.transform.Find("OpenCardLabel"), -230f, -118f, 320f, 36f);
            MakeText(ctx, hiloObj.transform, "NextCardLabel", "", 22f, TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
            StretchCenter(hiloObj.transform.Find("NextCardLabel"), 230f, -118f, 320f, 36f);

            // Barbut: iki zar + tahmin seçimi (H-06).
            var crapsObj = Child(visualRoot, "CrapsVisual", typeof(RectTransform));
            AddRect(crapsObj, visualRoot, "CrapsVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetDiceImage(crapsObj.transform, "Dice1Image", -150f, 52f);
            MakeStreetDiceImage(crapsObj.transform, "Dice2Image", 150f, 52f);
            var diceSum = MakeText(ctx, crapsObj.transform, "DiceSumText", "", 26f, TextAlignmentOptions.Center, false, UiTheme.Light100);
            ApplyFont(diceSum, ctx.BodyBoldFont ?? ctx.BodyFont);
            StretchCenter(diceSum.transform, 0f, -48f, 840f, 42f);
            MakeButton(ctx, crapsObj.transform, "UnderButton", "UNDER 7", 24f, ButtonVariant.Secondary);
            StretchCenter(crapsObj.transform.Find("UnderButton"), -175f, -112f, 320f, 60f);
            MakeButton(ctx, crapsObj.transform, "OverButton", "OVER 7", 24f, ButtonVariant.Secondary);
            StretchCenter(crapsObj.transform.Find("OverButton"), 175f, -112f, 320f, 60f);

            // Üç kâğıt: üç kupa (H-07).
            var shellObj = Child(visualRoot, "ShellVisual", typeof(RectTransform));
            AddRect(shellObj, visualRoot, "ShellVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            Sprite cupSprite = FindSprite(ctx, "itm_shell_cup_a");
            for (int i = 0; i < 3; i++)
            {
                float x = -280f + i * 280f;
                var cupObj = Child(shellObj.transform, "CupButton" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                var cupImage = cupObj.GetComponent<Image>();
                if (cupSprite != null) { cupImage.sprite = cupSprite; cupImage.preserveAspect = true; }
                cupObj.GetComponent<Button>().targetGraphic = cupImage;
                StretchCenter(cupObj.transform, x, 16f, 156f, 196f);
                var markObj = Child(shellObj.transform, "CupMark" + i, typeof(RectTransform), typeof(Image));
                markObj.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.25f, 1f);
                markObj.GetComponent<Image>().raycastTarget = false;
                StretchCenter(markObj.transform, x, -104f, 34f, 34f);
                markObj.SetActive(false);
            }

            // Yüksek kart: iki kart.
            var highObj = Child(visualRoot, "HighCardVisual", typeof(RectTransform));
            AddRect(highObj, visualRoot, "HighCardVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetCardImage(highObj.transform, "PlayerCardImage", cardBack, -200f, 12f);
            MakeStreetCardImage(highObj.transform, "DrawnCardImage", cardBack, 200f, 12f);
            MakeText(ctx, highObj.transform, "VersusText", "VS", 32f, TextAlignmentOptions.Center, true, UiTheme.ModalMuted);
            StretchCenter(highObj.transform.Find("VersusText"), 0f, 12f, 120f, 60f);
            MakeText(ctx, highObj.transform, "PlayerCardLabel", "", 22f, TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
            StretchCenter(highObj.transform.Find("PlayerCardLabel"), -200f, -118f, 320f, 36f);
            MakeText(ctx, highObj.transform, "DrawnCardLabel", "", 22f, TextAlignmentOptions.Center, false, UiTheme.ModalMuted);
            StretchCenter(highObj.transform.Find("DrawnCardLabel"), 200f, -118f, 320f, 36f);
        }

        private static void MakeStreetCardImage(Transform parent, string name, Sprite sprite, float x, float y)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            if (sprite != null) { image.sprite = sprite; image.preserveAspect = true; }
            image.raycastTarget = false;
            StretchCenter(obj.transform, x, y, 150f, 210f);
        }

        private static void MakeStreetDiceImage(Transform parent, string name, float x, float y)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.raycastTarget = false;
            image.enabled = false;
            StretchCenter(obj.transform, x, y, 140f, 140f);
        }

        private static void BuildStreetTimingBar(BuilderContext ctx, Transform tablePanel)
        {
            var timingObj = Child(tablePanel, "TimingBarRoot", typeof(RectTransform));
            PlaceFixed(timingObj, 40f, 598f, 1100f, 126f);
            timingObj.AddComponent<StreetTimingBarView>();

            var trackRoot = Child(timingObj.transform, "TimingTrackRoot", typeof(RectTransform));
            AddRect(trackRoot, timingObj.transform, "TimingTrackRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var trackObj = Child(trackRoot.transform, "TrackImage", typeof(RectTransform), typeof(Image));
            trackObj.GetComponent<Image>().color = new Color(0.16f, 0.16f, 0.22f, 1f);
            trackObj.GetComponent<Image>().raycastTarget = false;
            AddRect(trackObj, trackRoot.transform, "TrackImage", new Vector2(0f, 0.30f), new Vector2(1f, 0.68f), Vector2.zero, Vector2.zero);

            var goodObj = Child(trackObj.transform, "GoodZoneImage", typeof(RectTransform), typeof(Image));
            goodObj.GetComponent<Image>().color = new Color(0.25f, 0.65f, 0.35f, 0.95f);
            goodObj.GetComponent<Image>().raycastTarget = false;
            var perfectObj = Child(trackObj.transform, "PerfectZoneImage", typeof(RectTransform), typeof(Image));
            perfectObj.GetComponent<Image>().color = new Color(0.95f, 0.75f, 0.25f, 1f);
            perfectObj.GetComponent<Image>().raycastTarget = false;
            var markerObj = Child(trackObj.transform, "MarkerImage", typeof(RectTransform), typeof(Image));
            markerObj.GetComponent<Image>().color = Color.white;
            markerObj.GetComponent<Image>().raycastTarget = false;

            MakeText(ctx, trackRoot.transform, "SpaceLabel", "SPACE", 22f, TextAlignmentOptions.Center, true, UiTheme.Amber300);
            StretchCenter(trackRoot.transform.Find("SpaceLabel"), 0f, -52f, 320f, 34f);

            var seqObj = Child(timingObj.transform, "SequenceRoot", typeof(RectTransform));
            AddRect(seqObj, timingObj.transform, "SequenceRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeText(ctx, seqObj.transform, "SeqLabel", "Type the sequence:", 24f, TextAlignmentOptions.Left, false, UiTheme.Light100);
            StretchCenter(seqObj.transform.Find("SeqLabel"), -430f, 0f, 340f, 48f);
            for (int i = 0; i < 4; i++)
            {
                var keyObj = Child(seqObj.transform, "SeqKey" + i, typeof(RectTransform), typeof(Image));
                keyObj.GetComponent<Image>().color = new Color(0.20f, 0.20f, 0.28f, 1f);
                keyObj.GetComponent<Image>().raycastTarget = false;
                StretchCenter(keyObj.transform, -150f + i * 112f, 0f, 88f, 88f);
                MakeText(ctx, keyObj.transform, "SeqKeyText", "", 40f, TextAlignmentOptions.Center, true);
                var keyRect = keyObj.transform.Find("SeqKeyText").GetComponent<RectTransform>();
                keyRect.anchorMin = Vector2.zero;
                keyRect.anchorMax = Vector2.one;
                keyRect.offsetMin = Vector2.zero;
                keyRect.offsetMax = Vector2.zero;
            }
            seqObj.SetActive(false);
            timingObj.SetActive(false);
        }

        private static void FillStreetTableSprites(BuilderContext ctx, StreetMiniTableView view)
        {
            if (view == null) return;
            var serialized = new SerializedObject(view);
            string[] suits = { "spades", "hearts", "diamonds", "clubs" };
            SerializedProperty cards = serialized.FindProperty("_cardSprites");
            if (cards != null)
            {
                cards.arraySize = 52;
                int index = 0;
                for (int s = 0; s < suits.Length; s++)
                {
                    for (int rank = 1; rank <= 13; rank++)
                    {
                        string fileName = "card_" + suits[s] + "_" + StreetMiniTableView.CardRankToken(rank);
                        cards.GetArrayElementAtIndex(index).objectReferenceValue = FindSprite(ctx, fileName);
                        index++;
                    }
                }
            }
            SerializedProperty back = serialized.FindProperty("_cardBackSprite");
            if (back != null) back.objectReferenceValue = FindSprite(ctx, "card_back_ai_a", "card_back");
            SerializedProperty dice = serialized.FindProperty("_diceFaceSprites");
            if (dice != null)
            {
                dice.arraySize = 7;
                dice.GetArrayElementAtIndex(0).objectReferenceValue = null;
                for (int face = 1; face <= 6; face++)
                    dice.GetArrayElementAtIndex(face).objectReferenceValue = FindSprite(ctx, "dice_face_" + face);
            }
            SerializedProperty cup = serialized.FindProperty("_cupSprite");
            if (cup != null) cup.objectReferenceValue = FindSprite(ctx, "itm_shell_cup_a");
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void MakeBand(Transform parent, string name, bool top)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            obj.GetComponent<Image>().color = Color.black;
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, top ? 1f : 0f);
            rect.anchorMax = new Vector2(1f, top ? 1f : 0f);
            rect.pivot = new Vector2(0.5f, top ? 1f : 0f);
            rect.sizeDelta = new Vector2(0f, 140f);
        }

        private static void BuildStreetScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            CreateSystems(scene, ctx, delegate (GameObject systems)
            {
                systems.AddComponent<StreetNightController>();
                systems.AddComponent<NightController>();
                systems.AddComponent<MilestoneManager>();
                systems.AddComponent<WardrobeManager>();
            });
            Sprite bg = FindSprite(ctx, "bgd_street_corner", "bg_street_night", "street_night", "bg_street");
            if (bg != null)
            {
                var bgObj = new GameObject("StreetBackground", typeof(SpriteRenderer));
                SceneManager.MoveGameObjectToScene(bgObj, scene);
                var bgRenderer = bgObj.GetComponent<SpriteRenderer>();
                bgRenderer.sprite = bg;
                // BUG-R4-01 şeması (UX-C): dünya sprite'ı UI Canvas'ının
                // (UiCanvasOrder) çok altında; nokta/NPC görselleri Canvas
                // altındaki UI Image'larıdır, böylece her zaman üstte çizilir.
                bgRenderer.sortingLayerName = "Default";
                bgRenderer.sortingOrder = VenueSorting.BackgroundOrder;
                // BUG-R7-10 / VP7-07: sokak dioraması tam kanamalı — arka plan
                // sprite'ı kamerayı tamamen kaplar (16:9'da 1920x1080 bire bir),
                // böylece sağ/üst kenarda koyu dikdörtgen çerçeve kalmaz; diorama
                // ekranı doldurur, yağmur tüm ekrana yayılır, kenarlar vinyetle erir.
                Camera streetCamera = Camera.main;
                if (streetCamera != null)
                {
                    streetCamera.orthographic = true;
                    streetCamera.orthographicSize = VenueLayoutDefaults.BaseOrthoSize;
                    streetCamera.transform.position = new Vector3(0f, 0f, -10f);
                    streetCamera.clearFlags = CameraClearFlags.SolidColor;
                    streetCamera.backgroundColor = StreetLayout.BackgroundClearColor;
                }
                bgObj.transform.position = new Vector3(0f, 0f, 5f);
                FitStreetBackgroundToCover(streetCamera, bgObj, bg);
            }
            else
            {
                Debug.LogWarning("[SceneBuilder] Sokak arka plan sprite'ı bulunamadı (bgd_street_corner).");
            }
            InstantiatePanel(ctx, "HudPanel", canvas);
            InstantiatePanel(ctx, "StreetPlayPanel", canvas);
            InstantiatePanel(ctx, "NightReportPanel", canvas);
            // W2b: sokakta yalnizca kiyafet magazasi (personel mekanda); sol-alt dugmesiyle acilir.
            InstantiatePanel(ctx, "WardrobeShopPanel", canvas);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "ToastView", canvas);
            InstantiateNarrativePanels(ctx, canvas);
            BuildStreetAtmosphere(ctx, scene, canvas); // RP-5: sokak lambası, yağmur, vinyet, strobe, HUD pop/coin
        }

        #region RP-5 Sokak atmosferi (ışık/FX kurulum çağrıları)

        private static void BuildStreetAtmosphere(BuilderContext ctx, Scene scene, Transform canvas)
        {
            ConfigureAtmosphereRig(ctx, AtmosphereSceneKind.Street, true);
            // Tam kanamalı diorama kenarları yumuşak vinyetle karartılır (sert çerçeve yok).
            AddAtmosphereCanvasFx(ctx, canvas, 0.30f);
            AttachHudAtmosphereEffects(ctx, canvas);
            AttachButtonSounds(canvas);
            ApplyAtmosphereAudioClips(scene);
        }

        // Arka planı kameranın görünür alanını kaplayacak şekilde ölçekler; en-boy
        // oranı 16:9 dışına çıkarsa boş bant kalmaması için büyük oran seçilir.
        private static void FitStreetBackgroundToCover(Camera cam, GameObject bgObj, Sprite bg)
        {
            if (bg == null || bgObj == null) return;
            float spriteWidth = bg.rect.width / Mathf.Max(1f, bg.pixelsPerUnit);
            float spriteHeight = bg.rect.height / Mathf.Max(1f, bg.pixelsPerUnit);
            if (spriteWidth <= 0f || spriteHeight <= 0f) return;
            float viewHeight = cam != null ? cam.orthographicSize * 2f : VenueLayoutDefaults.BaseOrthoSize * 2f;
            float aspect = cam != null && cam.aspect > 0.01f ? cam.aspect : 16f / 9f;
            float viewWidth = viewHeight * aspect;
            float scale = StreetLayout.CoverScale(spriteWidth, spriteHeight, viewWidth, viewHeight);
            bgObj.transform.localScale = new Vector3(scale, scale, 1f);
            if (cam != null)
                bgObj.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 5f);
        }

        #endregion
    }
}
#endif
