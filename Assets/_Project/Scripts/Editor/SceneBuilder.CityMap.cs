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

        private static void BuildCityMapPanel(BuilderContext ctx, Transform root)
        {
            root.gameObject.AddComponent<CityMapPanel>();
            // BUG-11: panel HUD cubugunun (HudBottomOffset = HUD yuksekligi
            // + 8) altinda, ust kenara capali baslar.
            // UX-E (H-18): solda map_city gorseli + mahalle bolgeleri + pinler,
            // sagda secili mekan detay karti (Buy/Relocate + kilit nedeni).
            var panel = PanelRoot(ctx, root, "CityMapPanel", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(-620f, -(HudBottomOffset + 800f)), new Vector2(620f, -HudBottomOffset));
            MakeText(ctx, panel, "TitleText", "CITY MAP", 44f, TextAlignmentOptions.Center, true);
            StretchTop(panel.transform.Find("TitleText"), 12f, 56f);
            MakeText(ctx, panel, "SummaryText", "", 24f, TextAlignmentOptions.Center, false);
            // UX-A ozet satiri ikinci satir ekler: yukseklik 68 (72..140);
            // harita/detay karti 148'de baslar, 620'de biter (asagidaki bantlar).
            StretchTop(panel.transform.Find("SummaryText"), 72f, 68f);

            var mapRoot = Child(panel, "MapRoot", typeof(RectTransform), typeof(Image));
            mapRoot.GetComponent<Image>().color = new Color(0.10f, 0.12f, 0.18f, 1f);
            PlaceFixed(mapRoot, 36f, 148f, 760f, 472f);
            var mapImageObj = Child(mapRoot.transform, "MapImage", typeof(RectTransform), typeof(Image));
            UiLookup.Stretch(mapImageObj.GetComponent<RectTransform>());
            var mapImage = mapImageObj.GetComponent<Image>();
            mapImage.color = Color.white;
            Sprite mapSprite = FindSprite(ctx, "map_city_overview", "map_city");
            if (mapSprite != null) mapImage.sprite = mapSprite;
            else Debug.LogWarning("[SceneBuilder] City map sprite bulunamadi (map_city_overview/map_city).");

            string[] hoodButtons = { "NeighborhoodHarborButton", "NeighborhoodMarketButton", "NeighborhoodSeasideButton" };
            string[] hoodLabels = { "Harbor", "Market", "Seaside" };
            for (int i = 0; i < hoodButtons.Length; i++)
            {
                MakeButton(ctx, mapRoot.transform, hoodButtons[i], hoodLabels[i], 22f);
                PlaceFixed(mapRoot.transform.Find(hoodButtons[i]).gameObject, 16f + i * 258f, 10f, 220f, 42f);
                mapRoot.transform.Find(hoodButtons[i]).GetComponent<Image>().color = new Color(0.08f, 0.09f, 0.14f, 0.72f);
            }

            var pinsRoot = Child(mapRoot.transform, "PinsRoot", typeof(RectTransform));
            UiLookup.Stretch(pinsRoot.GetComponent<RectTransform>());

            // Eski liste yolu icin gorunmez uyumluluk koku.
            var venuesRoot = Child(panel, "VenuesRoot", typeof(RectTransform));
            PlaceFixed(venuesRoot, 0f, 0f, 1f, 1f);
            venuesRoot.gameObject.SetActive(false);

            var detail = Child(panel, "DetailCard", typeof(RectTransform), typeof(Image));
            detail.GetComponent<Image>().color = new Color(0.13f, 0.12f, 0.20f, 1f);
            PlaceFixed(detail, 816f, 148f, 388f, 472f);
            MakeText(ctx, detail.transform, "DetailTitleText", "Select a pin", 27f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(detail.transform.Find("DetailTitleText").gameObject, 20f, 14f, 348f, 68f);
            MakeText(ctx, detail.transform, "DetailBodyText", "", 22f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(detail.transform.Find("DetailBodyText").gameObject, 20f, 84f, 348f, 238f);
            MakeText(ctx, detail.transform, "DetailLockText", "", 22f, TextAlignmentOptions.TopLeft, false, new Color(1f, 0.55f, 0.45f));
            PlaceFixed(detail.transform.Find("DetailLockText").gameObject, 20f, 330f, 348f, 56f);
            MakeButton(ctx, detail.transform, "BuyButton", "Buy venue", 26f);
            PlaceFixed(detail.transform.Find("BuyButton").gameObject, 60f, 396f, 268f, 60f);

            MakeText(ctx, panel, "MapHintText", "Tap a neighborhood or a pin for details.", 21f, TextAlignmentOptions.Center, false, DimColor);
            PlaceFixed(panel.transform.Find("MapHintText").gameObject, 36f, 628f, 760f, 34f);
            MakeButton(ctx, panel, "LeaveButton", "Back", 26f);
            PlaceFixed(panel.transform.Find("LeaveButton").gameObject, 980f, 700f, 220f, 60f);
            MakeButton(ctx, panel, "RankingsButton", "Rankings", 26f);
            PlaceFixed(panel.transform.Find("RankingsButton").gameObject, 736f, 700f, 220f, 60f);

            // W2c taşınma onay penceresi: yeni bedel/kira, eski mekân satışı veya
            // pasif tutma (müdür), eşya taşıma/satış ve net nakit önizlemesi.
            var confirm = Child(panel, "RelocationConfirmPanel", typeof(RectTransform), typeof(Image));
            confirm.GetComponent<Image>().color = new Color(0.13f, 0.12f, 0.20f, 1f);
            PlaceFixed(confirm, 260f, 120f, 720f, 560f);
            MakeText(ctx, confirm.transform, "TitleText", "Relocate?", 30f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(confirm.transform.Find("TitleText").gameObject, 24f, 16f, 672f, 50f);
            MakeText(ctx, confirm.transform, "BodyText", "", 23f, TextAlignmentOptions.TopLeft, false);
            PlaceFixed(confirm.transform.Find("BodyText").gameObject, 24f, 76f, 672f, 260f);
            MakeButton(ctx, confirm.transform, "ItemsModeButton", "Items: move (unfitting sold)", 24f);
            PlaceFixed(confirm.transform.Find("ItemsModeButton").gameObject, 24f, 348f, 672f, 56f);
            MakeButton(ctx, confirm.transform, "OldVenueButton", "Old venue: sold", 24f);
            PlaceFixed(confirm.transform.Find("OldVenueButton").gameObject, 24f, 412f, 672f, 56f);
            MakeButton(ctx, confirm.transform, "ConfirmButton", "Confirm relocation", 26f);
            PlaceFixed(confirm.transform.Find("ConfirmButton").gameObject, 24f, 476f, 320f, 60f);
            MakeButton(ctx, confirm.transform, "CancelButton", "Cancel", 26f);
            PlaceFixed(confirm.transform.Find("CancelButton").gameObject, 376f, 476f, 320f, 60f);
            confirm.SetActive(false);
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
