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
            // RP-1: çok odalı kesit — tüm dünya kökleri (0,0)'dadır; ana salon
            // (main_hall) hücre (0,0)'da olduğundan mantıksal ızgara, çizilen
            // oda zeminiyle birebir hizalıdır. Kamera basamağa göre
            // VenueRoomRenderer tarafından çerçevelenir.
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
            gridObj.transform.position = Vector3.zero;

            GameObject roomsRoot = CreateWorldRoot(scene, "RoomsRoot");
            roomsRoot.transform.position = Vector3.zero;
            var roomRenderer = roomsRoot.AddComponent<VenueRoomRenderer>();
            FillVenueRoomTiles(ctx, roomRenderer);

            CreateWorldRoot(scene, "ItemsRoot").transform.position = Vector3.zero;
            CreateWorldRoot(scene, "CustomersRoot").transform.position = Vector3.zero;

            // Kamera: tier1 kadrajı (ortho >= 6.6, diorama ekranın ~%75'i).
            VenueCameraFraming tier1Frame = VenueLayoutDefaults.ComputeCameraFraming(
                VenueTier.Tier1, 16f / 9f, panelOpen: false);
            Camera venueCamera = Camera.main;
            if (venueCamera != null)
            {
                venueCamera.orthographic = true;
                venueCamera.orthographicSize = tier1Frame.OrthoSize;
                venueCamera.transform.position = new Vector3(tier1Frame.CenterX, tier1Frame.CenterY, -10f);
                // Referans slate zemin (#2A3949).
                venueCamera.clearFlags = CameraClearFlags.SolidColor;
                venueCamera.backgroundColor = new Color(0.165f, 0.223f, 0.286f, 1f);
            }

            // bgd_* artık mekân zemini değil yalnız dış/atmosfer arka planı:
            // koyu slate tonda, kamerayı her zaman kaplayacak kadar büyük ve
            // en arkada. Zemin/duvar/eşyalar rom_* ve sprite'lardan gelir.
            Sprite bg = FindSprite(ctx, "bgd_tier1_room_ruined", "bg_venue_main", "venue_main", "bg_venue");
            if (bg != null)
            {
                var bgObj = new GameObject("VenueBackground", typeof(SpriteRenderer));
                SceneManager.MoveGameObjectToScene(bgObj, scene);
                var bgRenderer = bgObj.GetComponent<SpriteRenderer>();
                bgRenderer.sprite = bg;
                bgRenderer.sortingLayerName = "Default";
                bgRenderer.sortingOrder = VenueSorting.BackgroundOrder;
                // Cok dusuk alfa: referans slate zeminin uzerinde yalnizca
                // hafif bir doku/atmosfer izi kalir; sahne "yapistirilmis" durmaz.
                bgRenderer.color = new Color(0.32f, 0.37f, 0.45f, 0.28f);
                bgObj.transform.position = new Vector3(tier1Frame.CenterX, tier1Frame.CenterY, 5f);
                FitBackgroundToCamera(bgObj, bg, 18f);
                // W2c: basamağa göre arka plan seçimi (yalnız dış arka plan tonu).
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
                Debug.LogWarning("[SceneBuilder] Mekân dış arka plan sprite'ı bulunamadı (bgd_tier1_room_ruined).");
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

        // RP-1: rom_* oda karo seti sprite'larını VenueRoomRenderer'a bağlar
        // (zeminler, 3 basamak x 3 asinma durumu sol/sag duvarlar, kapılar,
        // pencere/kasa/gizli kapı). Dosya bulunamazsa null kalır; renderer
        // o ogeleri atlar.
        private static void FillVenueRoomTiles(BuilderContext ctx, VenueRoomRenderer renderer)
        {
            if (renderer == null) return;
            SetSerializedRef(renderer, "floorWood", FindSprite(ctx, RoomTileSet.FloorWood));
            SetSerializedRef(renderer, "floorCarpet", FindSprite(ctx, RoomTileSet.FloorCarpet));
            SetSerializedRef(renderer, "floorTile", FindSprite(ctx, RoomTileSet.FloorTile));
            SetSerializedRef(renderer, "floorConcrete", FindSprite(ctx, RoomTileSet.FloorConcrete));

            var left = new List<UnityEngine.Object>();
            var right = new List<UnityEngine.Object>();
            for (int tier = RoomTileSet.MinTier; tier <= RoomTileSet.MaxTier; tier++)
            {
                for (int state = RoomTileSet.StateDamaged; state <= RoomTileSet.StateSolid; state++)
                {
                    left.Add(FindSprite(ctx, RoomTileSet.WallFileName(true, tier, state)));
                    right.Add(FindSprite(ctx, RoomTileSet.WallFileName(false, tier, state)));
                }
            }
            SetSerializedSpriteArray(renderer, "wallLeft", left);
            SetSerializedSpriteArray(renderer, "wallRight", right);

            var doors = new List<UnityEngine.Object>();
            for (int tier = RoomTileSet.MinTier; tier <= RoomTileSet.MaxTier; tier++)
            {
                doors.Add(FindSprite(ctx, RoomTileSet.DoorFileName(tier)));
            }
            SetSerializedSpriteArray(renderer, "doors", doors);

            SetSerializedRef(renderer, "windowBoarded", FindSprite(ctx, RoomTileSet.WindowBoard));
            SetSerializedRef(renderer, "vaultDoor", FindSprite(ctx, RoomTileSet.VaultDoor));
            SetSerializedRef(renderer, "secretDoor", FindSprite(ctx, RoomTileSet.SecretDoor));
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
