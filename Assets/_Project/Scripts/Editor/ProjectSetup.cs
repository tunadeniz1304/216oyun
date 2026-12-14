using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HouseEdge.Editor
{
    /// <summary>
    /// House Edge proje iskeletini kurar: URP 2D asset'leri, sahneler ve Player ayarları.
    /// Tüm dosya/asset oluşturma işleri AssetDatabase üzerinden yapılır (elle YAML yazılmaz).
    /// </summary>
    public static class ProjectSetup
    {
        private const string SettingsFolder = "Assets/_Project/Settings";
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string RpAssetPath = SettingsFolder + "/HouseEdgeURP2D.asset";
        private const string RendererDataPath = SettingsFolder + "/HouseEdge2DRenderer.asset";
        private const string PackagePath = "Packages/com.unity.render-pipelines.universal";

        private static readonly string[] SceneNames =
        {
            "MainMenu",
            "Street",
            "CityMap",
            "Venue",
            "CareerSummary"
        };

        [MenuItem("House Edge/Setup/Hepsini Kur")]
        public static void SetupAll()
        {
            SetupUrp2D();
            ApplyPlayerSettings();
            CreateScenes();
            Debug.Log("[HouseEdge] Proje iskeleti kurulumu tamamlandı.");
        }

        [MenuItem("House Edge/Setup/URP 2D Kur")]
        public static void SetupUrp2D()
        {
            EnsureFolder(SettingsFolder);

            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RpAssetPath);
            if (rpAsset == null)
            {
                var rendererDataPath = RendererDataPath;
                var rendererData = AssetDatabase.LoadAssetAtPath<Renderer2DData>(rendererDataPath);
                if (rendererData == null)
                {
                    rendererData = ScriptableObject.CreateInstance<Renderer2DData>();

                    AssetDatabase.CreateAsset(rendererData, rendererDataPath);
                    ResourceReloader.ReloadAllNullIn(rendererData, PackagePath);
                    EditorUtility.SetDirty(rendererData);
                }

                rpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(rpAsset, RpAssetPath);
                EditorUtility.SetDirty(rpAsset);
            }

            GraphicsSettings.defaultRenderPipeline = rpAsset;

            int currentLevel = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, true);
                QualitySettings.renderPipeline = rpAsset;
            }

            QualitySettings.SetQualityLevel(currentLevel, true);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HouseEdge] URP 2D asset oluşturuldu ve Graphics/Quality ayarlarına atandı: " + RpAssetPath);
        }

        [MenuItem("House Edge/Setup/Player Ayarlarını Uygula")]
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "216oyun";
            PlayerSettings.productName = "House Edge";
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(
                NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard_2_0);

            EditorUserBuildSettings.selectedBuildTargetGroup = BuildTargetGroup.Standalone;
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            Debug.Log("[HouseEdge] StandaloneWindows64 hedefi etkinleştirildi: " + switched);

            AssetDatabase.SaveAssets();
            Debug.Log("[HouseEdge] Player ayarları uygulandı (216oyun / House Edge, 1920x1080, Windowed, Linear, Mono, .NET Standard 2.1).");
        }

        [MenuItem("House Edge/Setup/Sahneleri Kur")]
        public static void CreateScenes()
        {
            EnsureFolder(ScenesFolder);

            // Varsayılan SampleScene varsa sil.
            foreach (var guid in AssetDatabase.FindAssets("t:Scene SampleScene"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(path))
                    AssetDatabase.DeleteAsset(path);
            }

            var buildScenes = new EditorBuildSettingsScene[SceneNames.Length];

            for (int i = 0; i < SceneNames.Length; i++)
            {
                string path = ScenesFolder + "/" + SceneNames[i] + ".unity";
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                scene.name = SceneNames[i];

                CreateCamera();
                CreateGlobalLight();
                new GameObject("Systems");
                new GameObject("UI");

                EditorSceneManager.SaveScene(scene, path);
                buildScenes[i] = new EditorBuildSettingsScene(path, true);
            }

            EditorBuildSettings.scenes = buildScenes;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HouseEdge] Sahneler oluşturuldu ve Build Settings'e eklendi: " + string.Join(", ", SceneNames));
        }

        private static void CreateCamera()
        {
            var camObject = new GameObject("Main Camera");
            camObject.tag = "MainCamera";
            camObject.transform.position = new Vector3(0f, 0f, -10f);

            var camera = camObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.08f, 0.12f, 1f);

            camObject.AddComponent<AudioListener>();

            var camData = camObject.AddComponent<UniversalAdditionalCameraData>();
            camData.renderType = CameraRenderType.Base;
        }

        private static void CreateGlobalLight()
        {
            var lightObject = new GameObject("Global Light 2D");
            var light2d = lightObject.AddComponent<Light2D>();
            light2d.lightType = Light2D.LightType.Global;
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
                return;

            string parent = Path.GetDirectoryName(folderPath)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && parent != "Assets" && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);

            if (!AssetDatabase.IsValidFolder(folderPath))
                AssetDatabase.CreateFolder(parent ?? "Assets", leaf);
        }
    }
}
