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

        private static void BuildVenueScene(BuilderContext ctx, Scene scene, Transform canvas)
        {
            var gridObj = new GameObject("Grid", typeof(Grid), typeof(Tilemap), typeof(TilemapRenderer));
            SceneManager.MoveGameObjectToScene(gridObj, scene);
            var grid = gridObj.GetComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Isometric;
            grid.cellSize = new Vector3(1f, 0.5f, 0f);
            grid.cellGap = Vector3.zero;
            // BUG-R4-01: zemin/Yerleşim katmanı UI altında, eşyaların altında.
            var tilemapRenderer = gridObj.GetComponent<TilemapRenderer>();
            if (tilemapRenderer != null)
            {
                tilemapRenderer.sortingLayerName = "Default";
                tilemapRenderer.sortingOrder = VenueSorting.FloorOrder;
            }

            // PlanPanel odanin sagini ortuyordu: oda icerigi (izgara + kokler)
            // panelin solundaki gorunur alana ortalanir. ItemsRoot altindaki
            // esyalar panelin altinda kalmaz (VenueContentOffsetX turetilisi
            // sabit tanimindaki yorumda).
            gridObj.transform.position = new Vector3(VenueContentOffsetX, 0f, 0f);
            CreateWorldRoot(scene, "RoomsRoot").transform.position = new Vector3(VenueContentOffsetX, 0f, 0f);
            CreateWorldRoot(scene, "ItemsRoot").transform.position = new Vector3(VenueContentOffsetX, 0f, 0f);
            CreateWorldRoot(scene, "CustomersRoot").transform.position = new Vector3(VenueContentOffsetX, 0f, 0f);

            Sprite bg = FindSprite(ctx, "bgd_tier1_room_ruined", "bg_venue_main", "venue_main", "bg_venue");
            if (bg != null)
            {
                var bgObj = new GameObject("VenueBackground", typeof(SpriteRenderer));
                SceneManager.MoveGameObjectToScene(bgObj, scene);
                var bgRenderer = bgObj.GetComponent<SpriteRenderer>();
                bgRenderer.sprite = bg;
                bgRenderer.sortingLayerName = "Default";
                bgRenderer.sortingOrder = VenueSorting.BackgroundOrder;
                bgObj.transform.position = new Vector3(VenueContentOffsetX, 0f, 5f);
                // Kaydirilmis merkez tum gorunumu kaplasin diye hedef yukseklik
                // genisletilir: (17.78 + 2*3.04) / 1.78 = 13.42 birim.
                FitBackgroundToCamera(bgObj, bg, 13.42f);
                // W2c: basamağa göre arka plan seçimi (yalnız sprite; tier2 worn/renovated, tier3 luxury).
                var bgView = bgObj.AddComponent<VenueBackgroundView>();
                SetSerializedRef(bgView, "tier1Ruined", FindSprite(ctx, "bgd_tier1_room_ruined"));
                SetSerializedRef(bgView, "tier1Renovated", FindSprite(ctx, "bgd_tier1_room_renovated"));
                SetSerializedRef(bgView, "tier2Worn", FindSprite(ctx, "bgd_tier2_room_worn"));
                SetSerializedRef(bgView, "tier2Renovated", FindSprite(ctx, "bgd_tier2_room_renovated"));
                SetSerializedRef(bgView, "tier3Luxury", FindSprite(ctx, "bgd_tier3_room_luxury"));
                SetSerializedRef(bgView, "themeCoffeehouse", FindSprite(ctx, "bgd_theme_wall_coffeehouse"));
                SetSerializedRef(bgView, "themeNeonClub", FindSprite(ctx, "bgd_theme_wall_neonclub"));
                SetSerializedRef(bgView, "themeRetroLasVegas", FindSprite(ctx, "bgd_theme_wall_vegas"));
                SetSerializedRef(bgView, "themePalaceLuxury", FindSprite(ctx, "bgd_theme_wall_palace"));
                SetSerializedRef(bgView, "targetRenderer", bgRenderer);
            }
            else
            {
                Debug.LogWarning("[SceneBuilder] Mekân arka plan sprite'ı bulunamadı (bgd_tier1_room_ruined).");
            }

            CreateSystems(scene, ctx, delegate (GameObject systems)
            {
                systems.AddComponent<BuildManager>();
                systems.AddComponent<StaffManager>();
                systems.AddComponent<WardrobeManager>();
                var events = systems.AddComponent<EventManager>();
                // Dalga 2a: karar olaylari aktif (tier/onboarding EventManager'da).
                events.DecisionEventsEnabled = true;
                events.CurrentWave = 2;
                AssignEventCards(events);
                systems.AddComponent<DebtManager>();
                systems.AddComponent<MilestoneManager>();
                systems.AddComponent<RivalManager>();
                systems.AddComponent<RelocationManager>();
                systems.AddComponent<NightController>();
                systems.AddComponent<VenuePlacementSync>();
                // H-25: hayalet yerlestirme/seçim denetleyicisi (dünya giridi).
                systems.AddComponent<PlacementModeController>();
                systems.AddComponent<VenueCrowdController>();
            });

            VenuePlacementSync sync = null;
            VenueCrowdController crowd = null;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == "Systems")
                {
                    sync = roots[i].GetComponent<VenuePlacementSync>();
                    crowd = roots[i].GetComponent<VenueCrowdController>();
                }
            }
            if (sync != null) FillVenueItemAssets(sync);
            if (crowd != null) FillVenueCrowdSprites(crowd);

            InstantiatePanel(ctx, "HudPanel", canvas);
            InstantiatePanel(ctx, "PlanPanel", canvas);
            // W2b: kiyafet magazasi + personel paneli (Plan disi, sol-alt dugmelerle).
            InstantiatePanel(ctx, "WardrobeShopPanel", canvas);
            InstantiatePanel(ctx, "StaffPanel", canvas);
            InstantiatePanel(ctx, "NightReportPanel", canvas);
            InstantiatePanel(ctx, "InstantEventBar", canvas);
            InstantiatePanel(ctx, "DecisionEventCard", canvas, false);
            InstantiatePanel(ctx, "MiniGameHostPanel", canvas);
            InstantiatePanel(ctx, "RankingPanel", canvas);
            InstantiatePanel(ctx, "ThemeSetBadge", canvas);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "ToastView", canvas);
            InstantiateNarrativePanels(ctx, canvas);
        }

        private static void FillVenueItemAssets(VenuePlacementSync sync)
        {
            string[] guids = AssetDatabase.FindAssets("t:Item", new[] { "Assets/_Project/ScriptableObjects/Items" });
            var assets = new List<UnityEngine.Object>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var item = AssetDatabase.LoadAssetAtPath<HouseEdge.Data.Item>(path);
                if (item != null) assets.Add(item);
            }
            assets.Sort(delegate (UnityEngine.Object a, UnityEngine.Object b)
            {
                return string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
            var serialized = new SerializedObject(sync);
            SerializedProperty property = serialized.FindProperty("itemAssets");
            if (property == null)
            {
                Debug.LogWarning("[SceneBuilder] VenuePlacementSync.itemAssets alanı bulunamadı.");
                return;
            }
            property.arraySize = assets.Count;
            for (int i = 0; i < assets.Count; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // UX-C: chibi müşteri/personel sprite'ları Art/Generated'dan kalabalık
        // denetleyicisinin seri dizilerine yazılır (yoksa çalışma anı yer tutucu).
        private static void FillVenueCrowdSprites(VenueCrowdController crowd)
        {
            var customers = new List<UnityEngine.Object>();
            var staff = new List<UnityEngine.Object>();
            CollectCharacterSprites("chr_customer_", customers);
            CollectCharacterSprites("chr_staff_", staff);
            SetSerializedSpriteArray(crowd, "customerSprites", customers);
            SetSerializedSpriteArray(crowd, "staffSprites", staff);
        }

        private static void CollectCharacterSprites(string prefix, List<UnityEngine.Object> target)
        {
            if (!AssetDatabase.IsValidFolder(ArtGeneratedFolder)) return;
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { ArtGeneratedFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite != null && sprite.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    target.Add(sprite);
                }
            }
            target.Sort(delegate (UnityEngine.Object a, UnityEngine.Object b)
            {
                return string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
        }

        private static void AssignEventCards(EventManager eventManager)
        {
            string[] guids = AssetDatabase.FindAssets("t:EventCard", new[] { "Assets/_Project/ScriptableObjects" });
            if (guids.Length == 0)
            {
                Debug.LogWarning("[SceneBuilder] EventCard asset'i bulunamadı; anlık olay listesi boş kurulur.");
                return;
            }
            var cards = new List<EventCard>();
            for (int i = 0; i < guids.Length; i++)
            {
                var card = AssetDatabase.LoadAssetAtPath<EventCard>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (card != null) cards.Add(card);
            }
            var serialized = new SerializedObject(eventManager);
            SerializedProperty list = serialized.FindProperty("EventCards");
            if (list == null || !list.isArray) return;
            list.arraySize = cards.Count;
            for (int i = 0; i < cards.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
