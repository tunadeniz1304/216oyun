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

        // BUG-12/13: Plan artik tam ekran karartan bir katman degil; ekranin
        // saginda, HUD'in altinda ve hiz dugmelerinin ustunde duran bir yan
        // paneldir. Oda (VenueBackground + izgara) solda gorunur kalir.
        // Icerik tek sutundur ve panel kendi icinde dikey kaydirilir; boylece
        // uzun esya/personel listeleri kenardan tasmaz, alt bolumlere
        // kaydirarak ulasilir. Tum cocuk/bolum adlari ve bulma yollari
        // (BuildSection/..., StaffSection/...) aynen korunur.
        private static void BuildPlanPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<PlanPanelController>();
            root.gameObject.AddComponent<BuildPanelController>();
            var panel = PanelRoot(ctx, root, "PlanPanel", new Vector2(1f, 0f), new Vector2(1f, 1f),
                new Vector2(-656f, 92f), new Vector2(-16f, -HudBottomOffset));

            // Liste bant yukseklikleri katalog sayimlarindan: sabit bantlar
            // yetersiz kalip (9 oyun esyasi / 9 oda / 6 tadilat) alt bolumlerin
            // ustune biniyordu; kaydirma icerigi de buna gore uzar.
            int itemCount = 0;
            int furnitureCount = 0;
            int roomCount = 0;
            int renovationCount = 0;
            if (ctx.Catalog != null)
            {
                if (ctx.Catalog.Items != null)
                {
                    for (int i = 0; i < ctx.Catalog.Items.Count; i++)
                    {
                        ItemDefinitionData item = ctx.Catalog.Items[i];
                        if (item == null || item.Category == ItemCategory.None) continue;
                        if (item.Category == ItemCategory.Game) itemCount++;
                        else furnitureCount++;
                    }
                }
                if (ctx.Catalog.Rooms != null)
                {
                    for (int i = 0; i < ctx.Catalog.Rooms.Count; i++)
                        if (ctx.Catalog.Rooms[i] != null) roomCount++;
                }
                if (ctx.Catalog.Renovations != null)
                {
                    for (int i = 0; i < ctx.Catalog.Renovations.Count; i++)
                        if (ctx.Catalog.Renovations[i] != null) renovationCount++;
                }
            }
            int candidateCount = ctx.Catalog != null && ctx.Catalog.Balance != null
                && ctx.Catalog.Balance.CandidateCountDefault > 0
                ? ctx.Catalog.Balance.CandidateCountDefault : 3;
            float itemHeight = PlanListHeight(itemCount);
            float furnitureHeight = PlanListHeight(furnitureCount);
            float roomHeight = PlanListHeight(roomCount);
            float renovationHeight = PlanListHeight(renovationCount);
            float candidateHeight = PlanListHeight(candidateCount);
            // BUG-R3-05: her bolum tek sutun, basliklar alt alta siralanir.
            // Rooms ve Renovation artik yan yana degil; hicbir liste ayni
            // dikey bantta cakismaz. Games -> Furniture -> Rooms ->
            // Renovation -> Staff -> Finance sirasiyla imlec ilerler.
            const float headingHeight = 36f;
            const float headingGap = 6f;
            // H-20/H-25: hazir-olus + tahmin + yerlestirme blogu uste eklendi;
            // Games basligi bu cursor'dan asagi kayar (icerik kaydirilir).
            float cursor = 816f;
            float gamesHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float itemsTop = cursor;
            cursor += itemHeight + 8f;
            float furnitureHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float furnitureTop = cursor;
            cursor += furnitureHeight + 8f;
            float roomsHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float roomsTop = cursor;
            cursor += roomHeight + 8f;
            float renovationHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float renovationsTop = cursor;
            cursor += renovationHeight + 8f;
            float staffHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float staffTop = cursor;
            float candidatesTop = staffTop + 66f;
            float refreshY = candidatesTop + candidateHeight + 8f;
            cursor = refreshY + 56f;
            float financeHeadingTop = cursor;
            cursor += headingHeight + headingGap;
            float creditTop = cursor;
            float loanY = creditTop + 68f;
            float loanButtonsY = loanY + 106f;
            float bribeTop = loanButtonsY + 60f;
            float bribeButtonY = bribeTop + 68f;
            float contentHeight = bribeButtonY + 60f;

            var content = AddPlanScrollContent(panel, contentHeight);

            MakeText(ctx, content, "TitleText", "PLAN", 40f, TextAlignmentOptions.Center, true);
            StretchTop(content.transform.Find("TitleText"), 12f, 52f);
            MakeText(ctx, content, "SummaryText", "", 24f, TextAlignmentOptions.Center, false);
            StretchTop(content.transform.Find("SummaryText"), 68f, 60f);
            MakeButton(ctx, content, "CleanTrashButton", "Clean trash", 24f);
            PlaceFixed(content.transform.Find("CleanTrashButton").gameObject, 24f, 136f, 186f, 52f);
            MakeButton(ctx, content, "OpenNightButton", "Open the night", 24f);
            PlaceFixed(content.transform.Find("OpenNightButton").gameObject, 222f, 136f, 186f, 52f);
            // H-14: mekândan haritaya yol (D-12/D-13 kapısı PlanPanelController'dadır).
            MakeButton(ctx, content, "CityMapButton", "City Map / Relocate", 20f);
            PlaceFixed(content.transform.Find("CityMapButton").gameObject, 420f, 136f, 186f, 52f);

            // H-20: gece acmadan once hazir-olus kontrol listesi + tahmin.
            var readinessText = MakeText(ctx, content, "ReadinessText", "", 21f, TextAlignmentOptions.TopLeft, false);
            readinessText.fontSizeMax = 21f;
            readinessText.fontSizeMin = 16f;
            readinessText.enableAutoSizing = true;
            StretchTop(content.transform.Find("ReadinessText"), 196f, 150f);
            var estimateText = MakeText(ctx, content, "TonightEstimateText", "", 21f, TextAlignmentOptions.TopLeft, false);
            estimateText.fontSizeMax = 21f;
            estimateText.fontSizeMin = 16f;
            estimateText.enableAutoSizing = true;
            StretchTop(content.transform.Find("TonightEstimateText"), 352f, 56f);

            // Insa bolumu: her liste tam genislikte tek sutun (BUG-R3-05).
            MakeText(ctx, content, "BuildSummaryText", "", 24f, TextAlignmentOptions.TopLeft, false);
            StretchTop(content.transform.Find("BuildSummaryText"), 414f, 44f);

            // H-25: kalite secimi + yerlestirme iptali + ipucu + secili esya aksiyonlari.
            MakeButton(ctx, content, "QualityButton", "Quality: Standard — tap to change", 20f);
            PlaceFixed(content.transform.Find("QualityButton").gameObject, 24f, 464f, 300f, 52f);
            MakeButton(ctx, content, "CancelPlacementButton", "Cancel placement", 20f);
            PlaceFixed(content.transform.Find("CancelPlacementButton").gameObject, 336f, 464f, 264f, 52f);
            var placementHint = MakeText(ctx, content, "PlacementHintText", "", 21f, TextAlignmentOptions.TopLeft, false);
            placementHint.fontSizeMax = 21f;
            placementHint.fontSizeMin = 16f;
            placementHint.enableAutoSizing = true;
            StretchTop(content.transform.Find("PlacementHintText"), 522f, 44f);
            MakePlanHeading(ctx, content, "PlacementHeadingText", "Placed item", 572f);
            AddVerticalList(content, "PlacementSection/SelectedItemButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(614f + PlanListHeight(4))), new Vector2(-24f, -614f));

            MakePlanHeading(ctx, content, "GamesHeadingText", "Games", gamesHeadingTop);
            AddVerticalList(content, "BuildSection/ItemButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(itemsTop + itemHeight)), new Vector2(-24f, -itemsTop));

            MakePlanHeading(ctx, content, "FurnitureHeadingText", "Furniture", furnitureHeadingTop);
            AddVerticalList(content, "BuildSection/FurnitureButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(furnitureTop + furnitureHeight)), new Vector2(-24f, -furnitureTop));

            MakePlanHeading(ctx, content, "RoomsHeadingText", "Rooms", roomsHeadingTop);
            AddVerticalList(content, "BuildSection/RoomButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(roomsTop + roomHeight)), new Vector2(-24f, -roomsTop));

            MakePlanHeading(ctx, content, "RenovationHeadingText", "Renovation", renovationHeadingTop);
            AddVerticalList(content, "BuildSection/RenovationButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(renovationsTop + renovationHeight)), new Vector2(-24f, -renovationsTop));

            // Personel bolumu
            MakePlanHeading(ctx, content, "StaffHeadingText", "Staff", staffHeadingTop);
            MakeText(ctx, content, "StaffSummaryText", "", 24f, TextAlignmentOptions.TopLeft, false);
            StretchTop(content.transform.Find("StaffSummaryText"), staffTop, 60f);
            AddVerticalList(content, "StaffSection/CandidateButtonsRoot", new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(24f, -(candidatesTop + candidateHeight)), new Vector2(-24f, -candidatesTop));
            MakeButton(ctx, content, "RefreshCandidatesButton", "New candidates (3)", 24f);
            PlaceFixed(content.transform.Find("RefreshCandidatesButton").gameObject, 24f, refreshY, 280f, 48f);

            // Borc / rusvet bolumu (kredi dugmeleri giris alaninin altindan baslar)
            MakePlanHeading(ctx, content, "FinanceHeadingText", "Finance", financeHeadingTop);
            MakeText(ctx, content, "CreditText", "", 24f, TextAlignmentOptions.TopLeft, false);
            StretchTop(content.transform.Find("CreditText"), creditTop, 60f);
            MakeIdentityRowOnPanel(ctx, content, "LoanAmountInput", "Loan amount", 24f, loanY, 576f);
            MakeButton(ctx, content, "BankLoanButton", "Bank loan", 24f);
            PlaceFixed(content.transform.Find("BankLoanButton").gameObject, 24f, loanButtonsY, 280f, 52f);
            MakeButton(ctx, content, "LoanSharkButton", "Loan shark", 24f);
            PlaceFixed(content.transform.Find("LoanSharkButton").gameObject, 320f, loanButtonsY, 280f, 52f);
            MakeText(ctx, content, "BribeText", "", 24f, TextAlignmentOptions.TopLeft, false);
            StretchTop(content.transform.Find("BribeText"), bribeTop, 60f);
            MakeButton(ctx, content, "BribeButton", "Pay bribe step", 24f);
            PlaceFixed(content.transform.Find("BribeButton").gameObject, 24f, bribeButtonY, 280f, 52f);
        }

        // Liste satiri 44px + 6px bosluk (UiLookup.CreateListButton / VerticalLayoutGroup).
        private static float PlanListHeight(int count)
        {
            return Mathf.Max(1, count) * 50f - 6f;
        }

        // BUG-R3-05: tek sutun bolum basliklari (Games/Furniture/Rooms/
        // Renovation/Staff/Finance). Sabit 36px bant, otomatik kucultme.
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

        // Yan panelin kaydirilabilir govdesi: Viewport + Mask + Content +
        // dikey ScrollRect. Content yuksekligi tum bolumleri kapsar.
        private static RectTransform AddPlanScrollContent(RectTransform panel, float contentHeight)
        {
            // BUG-R2-03: Viewport goruntusu saydam (alpha 0) oldugundan
            // stencil Mask icerigi tamamen gomuyordu (bos siyah kutu).
            // RectMask2D alfa'ya bakmadan dikdortgenle kirpar.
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
            // Icerik en ustten baslar (BUG-R2-03); yukseklik bolumlerin
            // toplamini kapsar, panel yuksekliginden uzunsa kaydirilir.
            scroll.verticalNormalizedPosition = 1f;
            content.anchoredPosition = Vector2.zero;

            var trackObj = Child(panel, "VerticalScrollbar", typeof(RectTransform), typeof(Image));
            trackObj.GetComponent<Image>().color = new Color(0.30f, 0.26f, 0.18f, 0.9f);
            var track = trackObj.GetComponent<RectTransform>();
            track.anchorMin = new Vector2(1f, 0f);
            track.anchorMax = new Vector2(1f, 1f);
            track.pivot = new Vector2(1f, 0.5f);
            track.offsetMin = new Vector2(-14f, 12f);
            track.offsetMax = new Vector2(0f, -12f);
            var scrollbar = trackObj.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            var handleObj = Child(trackObj.transform, "SlidingArea", typeof(RectTransform));
            var sliding = handleObj.GetComponent<RectTransform>();
            sliding.anchorMin = Vector2.zero;
            sliding.anchorMax = Vector2.one;
            sliding.offsetMin = Vector2.zero;
            sliding.offsetMax = Vector2.zero;
            var handle = Child(handleObj.transform, "Handle", typeof(RectTransform), typeof(Image));
            handle.GetComponent<Image>().color = new Color(0.55f, 0.42f, 0.20f, 1f);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0f);
            handleRect.anchorMax = new Vector2(1f, 0f);
            handleRect.offsetMin = Vector2.zero;
            handleRect.offsetMax = Vector2.zero;
            handleRect.sizeDelta = new Vector2(0f, 120f);
            scrollbar.handleRect = handleRect;
            scrollbar.targetGraphic = handle.GetComponent<Image>();
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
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
