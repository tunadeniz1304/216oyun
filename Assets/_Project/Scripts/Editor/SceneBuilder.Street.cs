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
            // Yerlesim (1920x1080, ekran merkezli): hedef paneli ustte 96..248;
            // Necmi balonu sol altta 24..844 x, 248 yukseklikte. Noktalar bu
            // bantlara girmesin diye: HighCard 250..490, HiLo 490..830 (ustten).
            MakeStreetSpot(ctx, spotsRoot.transform, "HiLoSpot", GameKind.HiLo, "Hi-Lo case",
                "itm_street_hilo_case_a", "chr_staff_dealer_01", new Vector2(-570f, -120f), new Vector2(370f, 340f));
            MakeStreetSpot(ctx, spotsRoot.transform, "CrapsSpot", GameKind.StreetCraps, "Barbut wall",
                "itm_street_craps_wall_a", "chr_operator_craps_01", new Vector2(650f, 185f), new Vector2(370f, 340f),
                "chr_staff_dealer_02");
            MakeStreetSpot(ctx, spotsRoot.transform, "ShellSpot", GameKind.ShellGame, "Shell box",
                "itm_street_shell_box_a", "chr_operator_shell_01", new Vector2(520f, -165f), new Vector2(350f, 330f),
                "chr_customer_cheat_01");
            MakeStreetSpot(ctx, spotsRoot.transform, "HighCardSpot", GameKind.HighCard, "High-card lamp",
                "itm_street_highcard_lamp_a", "chr_customer_gambler_01", new Vector2(-660f, 170f), new Vector2(330f, 240f));

            // Kara Necmi rehber NPC'si (UX-D öğreticisi bu noktaya balon bağlar).
            var necmi = Child(spotsRoot.transform, "NecmiNpc", typeof(RectTransform), typeof(Image));
            var necmiImage = necmi.GetComponent<Image>();
            necmiImage.raycastTarget = false;
            Sprite necmiSprite = FindPreferredSprite(ctx, "chr_kara_necmi_fullbody_teasing_a",
                "chr_kara_necmi_portrait_teasing", "chr_kara_necmi_portrait_neutral");
            if (necmiSprite != null) { necmiImage.sprite = necmiSprite; necmiImage.preserveAspect = true; }
            StretchCenter(necmi.transform, -360f, 205f, 105f, 145f);
            MakeText(ctx, spotsRoot.transform, "NecmiLabel", "Kara Necmi", 20f, TextAlignmentOptions.Center, false, DimColor);
            StretchCenter(spotsRoot.transform.Find("NecmiLabel"), -360f, 118f, 180f, 32f);

            MakeText(ctx, root, "HintText", "Pick a corner — cards, dice and cups are waiting.", 24f,
                TextAlignmentOptions.Center, false, DimColor);
            StretchTop(root.transform.Find("HintText"), 112f, 36f);

            // --- Gece paneli: sağ alt (hedef çubuğundan ayrı köşe) ---
            var nightObj = Child(root, "NightPanel", typeof(RectTransform), typeof(Image));
            nightObj.GetComponent<Image>().color = PanelColor;
            var nightRect = nightObj.GetComponent<RectTransform>();
            nightRect.anchorMin = new Vector2(1f, 0f);
            nightRect.anchorMax = new Vector2(1f, 0f);
            nightRect.pivot = new Vector2(1f, 0f);
            nightRect.anchoredPosition = new Vector2(-16f, 16f);
            nightRect.sizeDelta = new Vector2(350f, 124f);
            MakeText(ctx, nightObj.transform, "NightText", "", 24f, TextAlignmentOptions.Left, false);
            StretchTop(nightObj.transform.Find("NightText"), 10f, 36f);
            MakeText(ctx, nightObj.transform, "NightCashText", "", 22f, TextAlignmentOptions.Left, false);
            StretchTop(nightObj.transform.Find("NightCashText"), 48f, 34f);
            MakeButton(ctx, nightObj.transform, "EndNightButton", "End night", 22f);
            PlaceFixed(nightObj.transform.Find("EndNightButton").gameObject, 190f, 86f, 140f, 34f);

            // --- Mini masa (ortalanmış modal) ---
            var tableRootObj = Child(root, "MiniTableRoot", typeof(RectTransform));
            AddRect(tableRootObj, root, "MiniTableRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dimObj = Child(tableRootObj.transform, "DimImage", typeof(RectTransform), typeof(Image));
            dimObj.GetComponent<Image>().color = ModalDimColor;
            AddRect(dimObj, tableRootObj.transform, "DimImage", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            var tablePanel = PanelRoot(ctx, tableRootObj.transform, "TablePanel", new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-590f, -400f), new Vector2(590f, 400f));
            var tableView = tablePanel.gameObject.AddComponent<StreetMiniTableView>();

            MakeText(ctx, tablePanel, "TitleText", "STREET GAME", 36f, TextAlignmentOptions.Center, true);
            StretchTop(tablePanel.transform.Find("TitleText"), 12f, 48f);
            MakeButton(ctx, tablePanel, "CloseButton", "X", 26f);
            PlaceFixed(tablePanel.transform.Find("CloseButton").gameObject, 1104f, 14f, 60f, 48f);
            MakeText(ctx, tablePanel, "InfoText", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchTop(tablePanel.transform.Find("InfoText"), 64f, 34f);

            var visualRoot = Child(tablePanel, "VisualRoot", typeof(RectTransform));
            PlaceFixed(visualRoot, 40f, 106f, 1100f, 292f);
            BuildStreetVisuals(ctx, visualRoot.transform);

            MakeText(ctx, tablePanel, "ResultText", "", 25f, TextAlignmentOptions.TopLeft, false, new Color(0.65f, 1f, 0.75f));
            PlaceSectionText(tablePanel.transform.Find("ResultText"), 40f, 406f, 1100f, 38f);

            // Bahis rayı (H-08): fişler + ince adım, tavan gösterimi; sayı kutusu yok.
            MakeButton(ctx, tablePanel, "BetMinusButton", "-", 28f);
            PlaceFixed(tablePanel.transform.Find("BetMinusButton").gameObject, 40f, 452f, 56f, 56f);
            MakeText(ctx, tablePanel, "BetText", "Bet $10", 26f, TextAlignmentOptions.Center, false);
            PlaceFixed(tablePanel.transform.Find("BetText").gameObject, 104f, 452f, 180f, 56f);
            MakeButton(ctx, tablePanel, "BetPlusButton", "+", 28f);
            PlaceFixed(tablePanel.transform.Find("BetPlusButton").gameObject, 292f, 452f, 56f, 56f);
            string[] chipNames = { "Chip10Button", "Chip25Button", "Chip50Button", "Chip100Button" };
            string[] chipLabels = { "$10", "$25", "$50", "$100" };
            string[] chipSprites = { "chip_stack_10_a", "chip_stack_25_a", "chip_stack_50_a", "chip_stack_100_a" };
            for (int i = 0; i < chipNames.Length; i++)
            {
                MakeButton(ctx, tablePanel, chipNames[i], chipLabels[i], 24f);
                PlaceFixed(tablePanel.transform.Find(chipNames[i]).gameObject, 360f + i * 92f, 452f, 84f, 56f);
                Sprite chipSprite = FindSprite(ctx, chipSprites[i]);
                Image chipImage = tablePanel.transform.Find(chipNames[i]).GetComponent<Image>();
                if (chipSprite != null && chipImage != null) chipImage.sprite = chipSprite;
            }
            MakeButton(ctx, tablePanel, "StartHandButton", "Start hand", 26f);
            PlaceFixed(tablePanel.transform.Find("StartHandButton").gameObject, 830f, 452f, 310f, 56f);

            MakeText(ctx, tablePanel, "MaxBetText", "", 22f, TextAlignmentOptions.Left, false, DimColor);
            PlaceFixed(tablePanel.transform.Find("MaxBetText").gameObject, 40f, 516f, 760f, 36f);
            MakeButton(ctx, tablePanel, "CheatButton", "Cheat (keyboard)", 24f);
            PlaceFixed(tablePanel.transform.Find("CheatButton").gameObject, 830f, 516f, 310f, 56f);
            MakeText(ctx, tablePanel, "CheatHintText", "", 22f, TextAlignmentOptions.Left, false, DimColor);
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
                new Vector2(0.5f, 0.5f), new Vector2(-330f, -235f), new Vector2(330f, 195f));
            var portraitObj = Child(caughtCard, "CaughtPortrait", typeof(RectTransform), typeof(Image));
            var portraitImage = portraitObj.GetComponent<Image>();
            portraitImage.raycastTarget = false;
            Sprite necmiPortrait = FindSprite(ctx, "chr_kara_necmi_portrait_serious", "chr_kara_necmi_portrait_teasing");
            if (necmiPortrait != null) { portraitImage.sprite = necmiPortrait; portraitImage.preserveAspect = true; }
            StretchCenter(portraitObj.transform, -205f, 45f, 210f, 260f);
            MakeText(ctx, caughtCard, "CaughtTitle", "CAUGHT!", 52f, TextAlignmentOptions.Left, true, new Color(1f, 0.45f, 0.4f));
            PlaceFixed(caughtCard.transform.Find("CaughtTitle").gameObject, 120f, 24f, 380f, 64f);
            MakeText(ctx, caughtCard, "CaughtText",
                "The operator folds your cards, keeps the stake for the trouble,\nand points at the door.\nNo hard feelings — walk it off.\nThis corner is closed tonight.",
                24f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(caughtCard.transform.Find("CaughtText").gameObject, 120f, 100f, 380f, 190f);
            MakeButton(ctx, caughtCard, "CaughtContinueButton", "Walk it off", 26f);
            PlaceFixed(caughtCard.transform.Find("CaughtContinueButton").gameObject, 140f, 330f, 380f, 60f);
            caught.SetActive(false);
        }

        private static void MakeStreetSpot(BuilderContext ctx, Transform parent, string name, GameKind kind,
            string label, string propSpriteName, string npcSpriteName, Vector2 center, Vector2 size,
            string npcFallbackSpriteName = null)
        {
            var spotObj = Child(parent, name, typeof(RectTransform), typeof(Image), typeof(Button));
            var spotRect = spotObj.GetComponent<RectTransform>();
            spotRect.anchorMin = new Vector2(0.5f, 0.5f);
            spotRect.anchorMax = new Vector2(0.5f, 0.5f);
            spotRect.pivot = new Vector2(0.5f, 0.5f);
            spotRect.anchoredPosition = center;
            spotRect.sizeDelta = size;
            spotObj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0f);
            var spotView = spotObj.AddComponent<StreetSpotView>();
            spotView.SpotKind = kind;

            var propObj = Child(spotObj.transform, "PropImage", typeof(RectTransform), typeof(Image));
            var propImage = propObj.GetComponent<Image>();
            Sprite propSprite = FindSprite(ctx, propSpriteName);
            if (propSprite != null) { propImage.sprite = propSprite; propImage.preserveAspect = true; }
            StretchCenter(propObj.transform, 0f, 18f, size.x - 36f, size.y - 84f);

            var npcObj = Child(spotObj.transform, "NpcImage", typeof(RectTransform), typeof(Image));
            var npcImage = npcObj.GetComponent<Image>();
            npcImage.raycastTarget = false;
            Sprite npcSprite = npcFallbackSpriteName != null
                ? FindPreferredSprite(ctx, npcSpriteName, npcFallbackSpriteName)
                : FindSprite(ctx, npcSpriteName);
            if (npcSprite != null) { npcImage.sprite = npcSprite; npcImage.preserveAspect = true; }
            StretchCenter(npcObj.transform, size.x * 0.5f - 62f, -size.y * 0.5f + 104f, 108f, 148f);

            MakeText(ctx, spotObj.transform, "NameText", label, 26f, TextAlignmentOptions.Center, true);
            StretchCenter(spotObj.transform.Find("NameText"), 0f, -size.y * 0.5f + 26f, size.x - 20f, 42f);

            var dimObj = Child(spotObj.transform, "DimImage", typeof(RectTransform), typeof(Image));
            dimObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
            dimObj.GetComponent<Image>().raycastTarget = false;
            StretchCenter(dimObj.transform, 0f, 18f, size.x - 36f, size.y - 84f);
            dimObj.SetActive(false);

            var bandObj = Child(spotObj.transform, "ClosedBand", typeof(RectTransform), typeof(Image));
            bandObj.GetComponent<Image>().color = new Color(0.55f, 0.12f, 0.10f, 0.95f);
            bandObj.GetComponent<Image>().raycastTarget = false;
            StretchCenter(bandObj.transform, 0f, 18f, size.x - 70f, 58f);
            MakeText(ctx, bandObj.transform, "ClosedText", "Closed tonight", 28f, TextAlignmentOptions.Center, true);
            var closedTextRect = bandObj.transform.Find("ClosedText").GetComponent<RectTransform>();
            closedTextRect.anchorMin = Vector2.zero;
            closedTextRect.anchorMax = Vector2.one;
            closedTextRect.offsetMin = new Vector2(8f, 4f);
            closedTextRect.offsetMax = new Vector2(-8f, -4f);
            bandObj.SetActive(false);

            var tipObj = Child(spotObj.transform, "TooltipPanel", typeof(RectTransform), typeof(Image));
            tipObj.GetComponent<Image>().color = new Color(0.06f, 0.06f, 0.10f, 0.96f);
            tipObj.GetComponent<Image>().raycastTarget = false;
            StretchCenter(tipObj.transform, 0f, size.y * 0.5f + 64f, 340f, 112f);
            MakeText(ctx, tipObj.transform, "TooltipText", "", 21f, TextAlignmentOptions.TopLeft, false);
            var tipTextRect = tipObj.transform.Find("TooltipText").GetComponent<RectTransform>();
            tipTextRect.anchorMin = Vector2.zero;
            tipTextRect.anchorMax = Vector2.one;
            tipTextRect.offsetMin = new Vector2(14f, 8f);
            tipTextRect.offsetMax = new Vector2(-14f, -8f);
            tipObj.SetActive(false);
        }

        private static void BuildStreetVisuals(BuilderContext ctx, Transform visualRoot)
        {
            Sprite cardBack = FindSprite(ctx, "card_back_ai_a", "card_back");

            // Hi-Lo: açık kart + sıradaki kartın arkası (H-09).
            var hiloObj = Child(visualRoot, "HiLoVisual", typeof(RectTransform));
            AddRect(hiloObj, visualRoot, "HiLoVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetCardImage(hiloObj.transform, "OpenCardImage", cardBack, -230f, 12f);
            MakeStreetCardImage(hiloObj.transform, "NextCardImage", cardBack, 230f, 12f);
            MakeText(ctx, hiloObj.transform, "PotText", "", 26f, TextAlignmentOptions.Center, false);
            StretchCenter(hiloObj.transform.Find("PotText"), 0f, 128f, 840f, 40f);
            MakeText(ctx, hiloObj.transform, "OpenCardLabel", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchCenter(hiloObj.transform.Find("OpenCardLabel"), -230f, -118f, 320f, 36f);
            MakeText(ctx, hiloObj.transform, "NextCardLabel", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchCenter(hiloObj.transform.Find("NextCardLabel"), 230f, -118f, 320f, 36f);

            // Barbut: iki zar + tahmin seçimi (H-06).
            var crapsObj = Child(visualRoot, "CrapsVisual", typeof(RectTransform));
            AddRect(crapsObj, visualRoot, "CrapsVisual", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeStreetDiceImage(crapsObj.transform, "Dice1Image", -150f, 52f);
            MakeStreetDiceImage(crapsObj.transform, "Dice2Image", 150f, 52f);
            MakeText(ctx, crapsObj.transform, "DiceSumText", "", 26f, TextAlignmentOptions.Center, false);
            StretchCenter(crapsObj.transform.Find("DiceSumText"), 0f, -48f, 840f, 42f);
            MakeButton(ctx, crapsObj.transform, "UnderButton", "Under 7", 26f);
            StretchCenter(crapsObj.transform.Find("UnderButton"), -175f, -112f, 320f, 60f);
            MakeButton(ctx, crapsObj.transform, "OverButton", "Over 7", 26f);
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
            MakeText(ctx, highObj.transform, "VersusText", "vs", 40f, TextAlignmentOptions.Center, true, DimColor);
            StretchCenter(highObj.transform.Find("VersusText"), 0f, 12f, 120f, 60f);
            MakeText(ctx, highObj.transform, "PlayerCardLabel", "", 22f, TextAlignmentOptions.Center, false, DimColor);
            StretchCenter(highObj.transform.Find("PlayerCardLabel"), -200f, -118f, 320f, 36f);
            MakeText(ctx, highObj.transform, "DrawnCardLabel", "", 22f, TextAlignmentOptions.Center, false, DimColor);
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

            MakeText(ctx, trackRoot.transform, "SpaceLabel", "SPACE", 24f, TextAlignmentOptions.Center, true, TextColor);
            StretchCenter(trackRoot.transform.Find("SpaceLabel"), 0f, -52f, 320f, 34f);

            var seqObj = Child(timingObj.transform, "SequenceRoot", typeof(RectTransform));
            AddRect(seqObj, timingObj.transform, "SequenceRoot", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            MakeText(ctx, seqObj.transform, "SeqLabel", "Type the sequence:", 24f, TextAlignmentOptions.Left, false);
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
                bgObj.transform.position = new Vector3(0f, 0f, 5f);
                FitBackgroundToCamera(bgObj, bg);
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
        }
    }
}
#endif
