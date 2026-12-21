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
            // HE-18 (M12): Venue color grading Volume'u (profil asset'i bul-ya-da-oluştur).
            CreateVenueVolume(scene);
            // HE-18 (M12): Venue Global Light 2D tabanı (yalnız bu sahne; diğer
            // sahneler CreateGlobalLight varsayılanı beyaz/1.0 ile kalır).
            ApplyVenueGlobalLight(scene);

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

            // Kamera: tier1 kadrajı - PLAN paneli Plan fazında sağda açıkken diorama
            // panelin solundaki görünür alana sığar (FIX-7). FIX-11: gece/Open fazında
            // panel kapalı başlar; VenueRoomRenderer kamerayı tam genişliğe açar ve
            // panel kullanıcı tarafından açılınca panel payıyla yeniden çerçeveler.
            // M13-C: GridKit açıkken ilk kadraj tek ana salona göre (çalışma anında
            // VenueRoomRenderer aynı hesabı sürdürür); kapalıyken eski tüm-slot kadrajı.
            VenueCameraFraming tier1Frame = VenueLayoutDefaults.ComputeCameraFraming(
                VenueTier.Tier1, 16f / 9f, panelOpen: true);
            if (VenueGridKitScene.DefaultEnabled
                && VenueLayoutDefaults.GetLayout(VenueTier.Tier1).TryGetRoom(RoomKind.MainHall, out RoomLayout gridKitHall))
            {
                tier1Frame = VenueGridKitScene.ComputeFraming(VenueTier.Tier1, gridKitHall, 16f / 9f, true);
            }
            Camera venueCamera = Camera.main;
            if (venueCamera != null)
            {
                venueCamera.orthographic = true;
                venueCamera.orthographicSize = tier1Frame.OrthoSize;
                venueCamera.transform.position = new Vector3(tier1Frame.CenterX, tier1Frame.CenterY, -10f);
                // Referans slate zemin (#2A3949).
                venueCamera.clearFlags = CameraClearFlags.SolidColor;
                venueCamera.backgroundColor = new Color(0.165f, 0.223f, 0.286f, 1f);
                // HE-18 (M12): Venue Volume color grading'i için kamera post-processing
                // açık. Canvas ScreenSpaceOverlay olduğundan UI bu efektten etkilenmez.
                var venueCameraData = venueCamera.GetComponent<UniversalAdditionalCameraData>();
                if (venueCameraData == null)
                    venueCameraData = venueCamera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                venueCameraData.renderType = CameraRenderType.Base;
                venueCameraData.renderPostProcessing = true;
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
                systems.AddComponent<VenueNightFx>();
            });

            VenuePlacementSync sync = null;
            VenueCrowdController crowd = null;
            VenueNightFx nightFx = null;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == "Systems")
                {
                    sync = roots[i].GetComponent<VenuePlacementSync>();
                    crowd = roots[i].GetComponent<VenueCrowdController>();
                    nightFx = roots[i].GetComponent<VenueNightFx>();
                }
            }
            if (sync != null) FillVenueItemAssets(sync);
            if (crowd != null) FillVenueCrowdSprites(crowd);
            if (nightFx != null) FillVenueNightFxSprites(ctx, nightFx);

            InstantiatePanel(ctx, "HudPanel", canvas);
            InstantiatePanel(ctx, "PlanPanel", canvas);
            // W2b: kiyafet magazasi + personel paneli (Plan disi, sol-alt dugmelerle).
            InstantiatePanel(ctx, "WardrobeShopPanel", canvas);
            InstantiatePanel(ctx, "StaffPanel", canvas);
            InstantiatePanel(ctx, "NightReportPanel", canvas);
            InstantiatePanel(ctx, "InstantEventBar", canvas);
            InstantiatePanel(ctx, "DecisionEventCard", canvas, false);
            InstantiatePanel(ctx, "RankingPanel", canvas);
            InstantiatePanel(ctx, "ThemeSetBadge", canvas);
            InstantiatePanel(ctx, "PauseSettingsPanel", canvas);
            InstantiatePanel(ctx, "SaveSlotsPanel", canvas, false);
            InstantiatePanel(ctx, "ToastView", canvas);
            InstantiateNarrativePanels(ctx, canvas);
            BuildVenueAtmosphere(ctx, scene, canvas); // RP-5: ışıklar, vinyet, strobe, HUD pop/coin, ses eşlemesi
            // FIX-7: toast z-sırası çalışma anında ToastView.ApplySiblingOrder ile
            // yönetilir (sol sütunda PLAN panelinin altında, modal şeridinde üstte).
        }

        // HE-18 (M12): Global Light 2D tabanı yalnız Venue sahnesine uygulanır;
        // değerler TierLightRig ile tek kaynaktan (TierLightPalette T1 profili) okunur.
        private static void ApplyVenueGlobalLight(Scene scene)
        {
            TierLightProfile tier1 = TierLightPalette.For(AtmosphereSceneKind.Tier1);
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name != "Global Light 2D") continue;
                Light2D light = roots[i].GetComponent<Light2D>();
                if (light == null) continue;
                light.lightType = Light2D.LightType.Global;
                light.color = tier1.GlobalColor;
                light.intensity = tier1.GlobalIntensity;
            }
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
            // FIX-16: Tier3 bos oda dekor onizlemesi (mevcut ItemCatalog sprite'lari).
            SetSerializedRef(renderer, "tier3StagePlatform", FindSprite(ctx, VenueLayoutDefaults.Tier3StageSprite));
            SetSerializedRef(renderer, "tier3BarCounter", FindSprite(ctx, VenueLayoutDefaults.Tier3BarCounterSprite));
            SetSerializedRef(renderer, "tier3BarStool", FindSprite(ctx, VenueLayoutDefaults.Tier3BarStoolSprite));
            SetSerializedRef(renderer, "tier3Chandelier", FindSprite(ctx, VenueLayoutDefaults.Tier3ChandelierSprite));
            SetSerializedRef(renderer, "tier3VipTable", FindSprite(ctx, VenueLayoutDefaults.Tier3VipTableSprite));
            // INT-VENUE: bar arkası şişe rafı + sahne podyumu (P11C ART-P11C-13/14).
            SetSerializedRef(renderer, "barShelfBottles", FindSprite(ctx, VenueDecorPlanner.BarShelfSpriteKey));
            SetSerializedRef(renderer, "stagePodiumDecor", FindSprite(ctx, VenueDecorPlanner.StagePodiumSpriteKey));
            FillVenueSurfaceStyles(renderer);
        }

        // M13-C: GridKit dalı. SurfaceStyleSet asset'leri (Generate All üretir:
        // SurfaceStyleAssetGenerator) renderer'a diziyle bağlanır; bayrak
        // VenueGridKitScene.DefaultEnabled ile kurulur (eski yola dönüş: sabiti
        // false yapıp Rebuild All Scenes). Set bulunamazsa renderer GridKit'i
        // kendiliğinden kapatır (eski yol) ve uyarı yazılır.
        private static void FillVenueSurfaceStyles(VenueRoomRenderer renderer)
        {
            if (renderer == null) return;
            string[] guids = AssetDatabase.FindAssets("t:SurfaceStyleSet",
                new[] { SurfaceStyleAssetGenerator.SetFolder });
            var sets = new List<UnityEngine.Object>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var set = AssetDatabase.LoadAssetAtPath<SurfaceStyleSet>(path);
                if (set != null) sets.Add(set);
            }
            sets.Sort(delegate (UnityEngine.Object a, UnityEngine.Object b)
            {
                return string.Compare(a.name, b.name, StringComparison.Ordinal);
            });
            if (sets.Count == 0)
            {
                Debug.LogWarning("[SceneBuilder] SurfaceStyleSet bulunamadı; önce Generate All çalıştırın. GridKit eski yola düşer.");
            }
            SetSerializedSpriteArray(renderer, "surfaceStyles", sets);
            SetSerializedPropertyBool(renderer, "useGridKit", VenueGridKitScene.DefaultEnabled);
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
        // denetleyicisinin seri dizilerine yazılır. VEN-V-01: aynı bağlama
        // build/Play mode sahne işlemede de koşar (VenueCrowdSpriteBinder).
        internal static void FillVenueCrowdSprites(VenueCrowdController crowd)
        {
            var customers = new List<UnityEngine.Object>();
            var staff = new List<UnityEngine.Object>();
            CollectCharacterSprites("chr_customer_", customers);
            // P11C/P12 misafir pozları (oturma/ayakta/reaksiyon) müşteri havuzuna eklenir.
            CollectCharacterSprites("chr_guest_", customers);
            CollectCharacterSprites("chr_staff_", staff);
            SetSerializedSpriteArray(crowd, "customerSprites", customers);
            SetSerializedSpriteArray(crowd, "staffSprites", staff);
            crowd.InvalidateCrowdSpriteCache();
        }

        // VEN-V-01: tam yeniden üretim (Rebuild All Scenes) olmadan yalnız
        // Venue.unity'deki kalabalık sprite dizilerini Art/Generated'a eşitler.
        [MenuItem("House Edge/Build/Refresh Venue Crowd Sprites")]
        public static void RefreshVenueCrowdSprites()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[SceneBuilder] Venue kalabalık sprite'ları Play mode'da yenilenmez.");
                return;
            }
            string path = ScenesFolder + "/Venue.unity";
            Scene scene = SceneManager.GetSceneByPath(path);
            bool openedHere = !scene.IsValid() || !scene.isLoaded;
            if (!openedHere && scene.isDirty)
            {
                Debug.LogWarning("[SceneBuilder] Venue.unity'de kaydedilmemiş değişiklik var, sprite'lar yenilenmedi.");
                return;
            }
            if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                int count = VenueCrowdSpriteBinder.BindScene(scene);
                if (count == 0)
                {
                    Debug.LogWarning("[SceneBuilder] Venue.unity içinde VenueCrowdController bulunamadı.");
                    return;
                }
                EditorSceneManager.MarkSceneDirty(scene);
                if (EditorSceneManager.SaveScene(scene))
                    Debug.Log("[SceneBuilder] Venue kalabalık sprite'ları yenilendi (" + count + " denetleyici).");
                else
                    Debug.LogError("[SceneBuilder] Venue.unity kaydedilemedi.");
            }
            finally
            {
                if (openedHere) EditorSceneManager.CloseScene(scene, true);
            }
        }

        // INT-VENUE: gece dünya VFX sayfaları (P12 fx_venue_* 4x2) — VenueNightFx
        // kareleri çalışma anında sayfadan dilimler; atama yoksa VFX sessizce atlanır.
        private static void FillVenueNightFxSprites(BuilderContext ctx, VenueNightFx fx)
        {
            SetSerializedRef(fx, "betslipSheet", FindSprite(ctx, "fx_venue_betslip_sheet_a"));
            SetSerializedRef(fx, "coinSheet", FindSprite(ctx, "fx_venue_coin_sheet_a"));
            SetSerializedRef(fx, "lightPulseSheet", FindSprite(ctx, "fx_venue_light_pulse_sheet_a"));
        }

        private static void CollectCharacterSprites(string prefix, List<UnityEngine.Object> target)
        {
            if (!AssetDatabase.IsValidFolder(ArtGeneratedFolder)) return;
            string[] guids = AssetDatabase.FindAssets("t:Sprite", new[] { ArtGeneratedFolder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                // Önek dışı dokuları hiç yükleme (Play mode sahne işlemede de koşar).
                if (!Path.GetFileName(path).StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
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

        #region RP-5 Atmosfer (ışık/FX kurulum çağrıları ve özel yardımcılar)

        private const string SpriteLitMaterialPath = "Assets/_Project/Settings/SpriteLitDefault.mat";

        private static void BuildVenueAtmosphere(BuilderContext ctx, Scene scene, Transform canvas)
        {
            ConfigureAtmosphereRig(ctx, AtmosphereSceneKind.Tier1, false);
            AddAtmosphereCanvasFx(ctx, canvas, 0.28f);
            AttachHudAtmosphereEffects(ctx, canvas);
            AttachButtonSounds(canvas);
        }

        // Canvas altındaki tüm düğmelere hover "select" tetiğini ekler (idempotent).
        private static void AttachButtonSounds(Transform canvas)
        {
            if (canvas == null) return;
            Button[] buttons = canvas.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] == null) continue;
                if (buttons[i].GetComponent<UiButtonSound>() == null) buttons[i].gameObject.AddComponent<UiButtonSound>();
            }
        }

        // "Global Light 2D" kökü Core tarafından her Rebuild'de silinip yeniden kurulur;
        // TierLightRig ve çocukları bu köke bağlanır (kök silinince kendiliğinden temizlenir).
        private static void ConfigureAtmosphereRig(BuilderContext ctx, AtmosphereSceneKind kind, bool withRain)
        {
            GameObject lightRoot = GameObject.Find("Global Light 2D");
            if (lightRoot == null)
            {
                Debug.LogWarning("[SceneBuilder] Global Light 2D bulunamadı; RP-5 atmosfer ışıkları kurulamadı.");
                return;
            }
            var rig = lightRoot.GetComponent<TierLightRig>();
            if (rig == null) rig = lightRoot.AddComponent<TierLightRig>();
            SetSerializedRef(rig, "globalLight", lightRoot.GetComponent<Light2D>());
            SetSerializedRef(rig, "glowSprite", FindSprite(ctx, "ui_glow_radial_a"));
            SetSerializedRef(rig, "dustSprite", FindSprite(ctx, "ui_glow_radial_a"));
            Material litMaterial = AssetDatabase.LoadAssetAtPath<Material>(SpriteLitMaterialPath);
            if (litMaterial != null) SetSerializedRef(rig, "litSpriteMaterial", litMaterial);
            SetSerializedPropertyInt(rig, "sceneKind", (int)kind);
            if (withRain && lightRoot.transform.Find("RainOverlay") == null)
            {
                var rainObj = new GameObject("RainOverlay");
                rainObj.transform.SetParent(lightRoot.transform, false);
                rainObj.AddComponent<RainOverlay>();
            }
        }

        private static void AddAtmosphereCanvasFx(BuilderContext ctx, Transform canvas, float vignetteStrength)
        {
            if (canvas == null) return;
            Sprite vignetteSprite = FindSprite(ctx, "ui_vignette_a");
            Sprite edgeSprite = FindSprite(ctx, "ui_glow_edge_a");

            Transform oldVignette = canvas.Find("ScreenVignette");
            if (oldVignette != null) UnityEngine.Object.DestroyImmediate(oldVignette.gameObject);
            var vigObj = Child(canvas, "ScreenVignette", typeof(RectTransform), typeof(Image));
            var vigImage = vigObj.GetComponent<Image>();
            vigImage.sprite = vignetteSprite;
            vigImage.raycastTarget = false;
            vigImage.color = new Color(0.039f, 0.055f, 0.102f, 0f);
            var vigRect = vigObj.GetComponent<RectTransform>();
            vigRect.anchorMin = Vector2.zero;
            vigRect.anchorMax = Vector2.one;
            vigRect.offsetMin = Vector2.zero;
            vigRect.offsetMax = Vector2.zero;
            var vignette = vigObj.AddComponent<ScreenVignette>();
            SetSerializedRef(vignette, "vignetteImage", vigImage);
            SetSerializedPropertyFloat(vignette, "strength", vignetteStrength);
            vigObj.transform.SetAsFirstSibling();

            Transform oldStrobe = canvas.Find("PoliceStrobeOverlay");
            if (oldStrobe != null) UnityEngine.Object.DestroyImmediate(oldStrobe.gameObject);
            var strobeObj = Child(canvas, "PoliceStrobeOverlay", typeof(RectTransform));
            var strobeRect = strobeObj.GetComponent<RectTransform>();
            strobeRect.anchorMin = Vector2.zero;
            strobeRect.anchorMax = Vector2.one;
            strobeRect.offsetMin = Vector2.zero;
            strobeRect.offsetMax = Vector2.zero;
            var strobe = strobeObj.AddComponent<PoliceStrobeOverlay>();
            Image leftGlow = edgeSprite != null ? MakeEdgeGlow(strobeObj.transform, "EdgeLeft", edgeSprite, false) : null;
            Image rightGlow = edgeSprite != null ? MakeEdgeGlow(strobeObj.transform, "EdgeRight", edgeSprite, true) : null;
            Image redVignette = null;
            if (vignetteSprite != null)
            {
                redVignette = MakeFullScreenOverlay(strobeObj.transform, "RedVignette", vignetteSprite);
                redVignette.enabled = false;
            }
            SetSerializedRef(strobe, "leftGlow", leftGlow);
            SetSerializedRef(strobe, "rightGlow", rightGlow);
            SetSerializedRef(strobe, "redVignette", redVignette);
            strobeRect.SetSiblingIndex(1); // vinyetin üstünde, HUD panellerinin altında
        }

        private static Image MakeFullScreenOverlay(Transform parent, string name, Sprite sprite)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.color = new Color(1f, 1f, 1f, 0f);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        private static Image MakeEdgeGlow(Transform parent, string name, Sprite sprite, bool rightSide)
        {
            var obj = Child(parent, name, typeof(RectTransform), typeof(Image));
            var image = obj.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            image.color = new Color(1f, 1f, 1f, 0f);
            var rect = obj.GetComponent<RectTransform>();
            if (rightSide)
            {
                rect.anchorMin = new Vector2(1f, 0f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(1f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(360f, 0f);
                rect.localScale = new Vector3(-1f, 1f, 1f); // sağ kenara aynala
            }
            else
            {
                rect.anchorMin = new Vector2(0f, 0f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 0.5f);
                rect.anchoredPosition = Vector2.zero;
                rect.sizeDelta = new Vector2(360f, 0f);
            }
            return image;
        }

        // HUD Cash metnine para değişimi popu + altın parçacık patlaması bağlar. Yol adı
        // RP-2 sonrası değişirse "cash" içeren ilk sayısal TMP metnine düşer.
        private static void AttachHudAtmosphereEffects(BuilderContext ctx, Transform canvas)
        {
            if (canvas == null) return;
            TextMeshProUGUI cashText = UiLookup.FindText(canvas, "TopBar/CashText");
            if (cashText == null)
            {
                TextMeshProUGUI[] all = canvas.GetComponentsInChildren<TextMeshProUGUI>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    string name = all[i].name.ToLowerInvariant();
                    if (!name.Contains("cash")) continue;
                    bool numeric = !string.IsNullOrEmpty(all[i].text)
                        && (all[i].text.Contains("$") || all[i].text.IndexOfAny(new[] { '0', '1', '2', '3', '4', '5', '6', '7', '8', '9' }) >= 0);
                    if (numeric) { cashText = all[i]; break; }
                    if (cashText == null) cashText = all[i];
                }
            }
            if (cashText == null) return;
            GameObject cashObj = cashText.gameObject;
            if (cashObj.GetComponent<UiPopTween>() == null) cashObj.AddComponent<UiPopTween>();
            CoinBurst burst = cashObj.GetComponent<CoinBurst>();
            if (burst == null) burst = cashObj.AddComponent<CoinBurst>();
            Sprite glow = FindSprite(ctx, "ui_glow_radial_a");
            if (glow != null) SetSerializedRef(burst, "particleSprite", glow);
            NumericPop numericPop = cashObj.GetComponent<NumericPop>();
            if (numericPop == null) numericPop = cashObj.AddComponent<NumericPop>();
            SetSerializedRef(numericPop, "targetText", cashText);
        }

        private static void ApplyAtmosphereAudioClips(AudioManager audio, Dictionary<string, AudioClip> byName)
        {
            AssignAtmosphereClip(audio, byName, SfxKind.Coin, "coin");
            AssignAtmosphereClip(audio, byName, SfxKind.WinJingle, "win_jingle");
            AssignAtmosphereClip(audio, byName, SfxKind.Error, "error_001");
            AssignAtmosphereClip(audio, byName, SfxKind.Confirm, "confirmation_001");
            AssignAtmosphereClip(audio, byName, SfxKind.Open, "open_001");
            AssignAtmosphereClip(audio, byName, SfxKind.Close, "close_001");
            AssignAtmosphereClip(audio, byName, SfxKind.Select, "select_001");
            AssignAtmosphereClip(audio, byName, SfxKind.Siren, "siren");
            AssignAtmosphereClip(audio, byName, SfxKind.CardPlace, "card-place-1");
            AssignAtmosphereClip(audio, byName, SfxKind.ChipLay, "chip-lay-1");
        }

        private static void AssignAtmosphereClip(AudioManager audio, Dictionary<string, AudioClip> byName, SfxKind kind, string clipName)
        {
            AudioClip clip;
            if (byName.TryGetValue(clipName, out clip) && clip != null) audio.SetClip(kind, clip);
        }

        private static void SetSerializedPropertyInt(UnityEngine.Object target, string propertyName, int value)
        {
            if (target == null) return;
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning("[SceneBuilder] Serialized alan bulunamadı: " + propertyName + " (" + target.GetType().Name + ")");
                return;
            }
            property.intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSerializedPropertyBool(UnityEngine.Object target, string propertyName, bool value)
        {
            if (target == null) return;
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning("[SceneBuilder] Serialized alan bulunamadı: " + propertyName + " (" + target.GetType().Name + ")");
                return;
            }
            property.boolValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSerializedPropertyFloat(UnityEngine.Object target, string propertyName, float value)
        {
            if (target == null) return;
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning("[SceneBuilder] Serialized alan bulunamadı: " + propertyName + " (" + target.GetType().Name + ")");
                return;
            }
            property.floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        #endregion
    }
}
#endif
